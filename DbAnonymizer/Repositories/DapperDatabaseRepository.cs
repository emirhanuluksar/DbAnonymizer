using System.Data;
using Dapper;
using Npgsql;
using DbAnonymizer.Config;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DbAnonymizer.Repositories;

/// <summary>
/// A Dapper implementation of <see cref="IDatabaseRepository"/>.
/// Handles the core database interactions using Npgsql for PostgreSQL.
/// </summary>
public class DapperDatabaseRepository : IDatabaseRepository
{
    private readonly string _connectionString;
    private readonly string _databaseType;

    public DapperDatabaseRepository(MaskingConfig config)
    {
        _connectionString = config.ConnectionString;
        _databaseType = config.DatabaseType;
    }

    /// <summary>
    /// Creates a new IDbConnection instance.
    /// Defaulting to Npgsql (PostgreSQL), but extensible to MSSQL/others if referenced in config.
    /// </summary>
    private IDbConnection CreateConnection()
    {
        // NOTE: In a production scenario, check _databaseType. If "SQLServer", return new SqlConnection(_connectionString).
        // For this demo context, we strictly use Npgsql.
        return new NpgsqlConnection(_connectionString);
    }

    /// <inheritdoc/>
    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            using var connection = CreateConnection();
            connection.Open();
            // Perform a lightweight query to validate connectivity.
            await connection.ExecuteScalarAsync<int>("SELECT 1");
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> GetTableDataAsync(string schema, string tableName, IEnumerable<string> columns, string pkColumnName)
    {
        using var connection = CreateConnection();
        
        // SECURITY NOTE: While we sanitize inputs here, in a real-world application,
        // table names and schemas should be strictly validated against an approved allowlist
        // or information_schema to prevent SQL Injection via configuration.
        var safeSchema = schema.Replace("\"", "").Replace("'", ""); 
        var safeTable = tableName.Replace("\"", "").Replace("'", "");
        var safePk = pkColumnName.Replace("\"", "").Replace("'", "");
        
        // Quote column names to handle case sensitivity and reserved keywords in Postgres.
        var cols = string.Join(", ", columns.Select(c => $"\"{c}\""));

        var sql = $"SELECT \"{safePk}\" as Id, {cols} FROM \"{safeSchema}\".\"{safeTable}\"";
        
        return await connection.QueryAsync(sql);
    }

    /// <inheritdoc/>
    public async Task ExecuteAsync(string sql, object? param = null)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(sql, param);
    }

    /// <inheritdoc/>
    public async Task ExecuteBatchAsync(string sql, IEnumerable<object> parameters)
    {
        using var connection = CreateConnection();
        connection.Open();
        
        // A transaction ensures atomicity: either all updates apply, or none do (e.g., if connection drops halfway).
        using var transaction = connection.BeginTransaction();
        try
        {
            // Dapper automatically iterates over IEnumerable<object> and executes the command for each item.
            // This is efficient and idiomatic for batch operations in Dapper.
            await connection.ExecuteAsync(sql, parameters, transaction: transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task EnsureDatabaseAndTablesExistAsync(List<TableConfig> tables)
    {
        // 1. Database Provisioning
        // We parse the connection string to identify the target database name.
        var builder = new NpgsqlConnectionStringBuilder(_connectionString);
        var targetDb = builder.Database;
        
        // Temporarily connect to the 'postgres' maintenance database to check/create the target database.
        builder.Database = "postgres";
        var maintenanceConnString = builder.ToString();

        using (var connection = new NpgsqlConnection(maintenanceConnString))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteScalarAsync<int?>("SELECT 1 FROM pg_database WHERE datname = @name", new { name = targetDb });
            var exists = result == 1;
            
            if (!exists)
            {
                // Create the database if it doesn't exist.
                // Note: CREATE DATABASE cannot run inside a transaction block.
                await connection.ExecuteAsync($"CREATE DATABASE \"{targetDb}\"");
            }
        }

        // 2. Schema Provisioning
        // Reconnect to the now-guaranteed target database.
        using (var connection = CreateConnection())
        {
            connection.Open();
            foreach (var table in tables)
            {
                var tableName = table.TableName;
                var schema = table.Schema;

                // Check for table existence in information_schema.
                var result = await connection.ExecuteScalarAsync<int?>(
                    "SELECT 1 FROM information_schema.tables WHERE table_schema = @schema AND table_name = @table", 
                    new { schema, table = tableName });
                var tableExists = result == 1;

                if (!tableExists)
                {
                    // Create Table dynamically based on config.
                    // Since configuration lacks strict types, we default to VARCHAR(255) for flexibility in this demo.
                    var columnsSql = new List<string>();
                    
                    // Assume integer auto-increment PK for simplicity in demo scenarios.
                    columnsSql.Add($"\"{table.PrimaryKeyColumn}\" SERIAL PRIMARY KEY"); 
                    
                    foreach (var col in table.Columns)
                    {
                        columnsSql.Add($"\"{col.ColumnName}\" VARCHAR(255)");
                    }

                    var createTableSql = $"CREATE TABLE \"{schema}\".\"{tableName}\" ({string.Join(", ", columnsSql)});";
                    await connection.ExecuteAsync(createTableSql);

                    // Seed Table with Initial PII Data (using generic Faker).
                    await SeedTableAsync(connection, table);
                }
            }
        }
    }

    /// <summary>
    /// Helper method to seed newly created tables with dummy data.
    /// This allows the user to immediately test the anonymization process.
    /// </summary>
    private async Task SeedTableAsync(IDbConnection connection, TableConfig table)
    {
        var columns = table.Columns.Select(c => $"\"{c.ColumnName}\"");
        var verifyParams = table.Columns.Select(c => "@" + c.ColumnName);
        
        var insertSql = $"INSERT INTO \"{table.Schema}\".\"{table.TableName}\" ({string.Join(", ", columns)}) VALUES ({string.Join(", ", verifyParams)})";
        
        // Generate 10 dummy rows
        var dummyRows = new List<object>();
        var faker = new Bogus.Faker();
        
        for(int i=0; i<10; i++) 
        {
                var row = new Dictionary<string, object>();
                foreach(var col in table.Columns)
                {
                    // Heuristic to generate meaningful dummy data based on column name.
                    if(col.ColumnName.Contains("Email", StringComparison.OrdinalIgnoreCase)) row[col.ColumnName] = faker.Internet.Email();
                    else if(col.ColumnName.Contains("Name", StringComparison.OrdinalIgnoreCase)) row[col.ColumnName] = faker.Name.FullName();
                    else if(col.ColumnName.Contains("Phone", StringComparison.OrdinalIgnoreCase)) row[col.ColumnName] = faker.Phone.PhoneNumber();
                    else row[col.ColumnName] = faker.Lorem.Word();
                }
                dummyRows.Add(new DynamicParameters(row));
        }
        
        await connection.ExecuteAsync(insertSql, dummyRows);
    }
}
