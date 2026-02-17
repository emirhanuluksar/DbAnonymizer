using System.Collections.Generic;
using System.Threading.Tasks;
using DbAnonymizer.Config;

namespace DbAnonymizer.Repositories;

/// <summary>
/// Defines the contract for database operations required by the anonymization process.
/// </summary>
public interface IDatabaseRepository
{
    /// <summary>
    /// Retrieves data dynamically from the specified table.
    /// </summary>
    /// <param name="schema">The database schema (e.g., "public").</param>
    /// <param name="tableName">The name of the table to query.</param>
    /// <param name="columns">The list of column names to retrieve.</param>
    /// <param name="pkColumnName"> The primary key column name (required for row identification).</param>
    /// <returns>A collection of dynamic objects representing the table rows.</returns>
    Task<IEnumerable<dynamic>> GetTableDataAsync(string schema, string tableName, IEnumerable<string> columns, string pkColumnName);

    /// <summary>
    /// Executes a single SQL command asynchronously.
    /// </summary>
    /// <param name="sql">The SQL command to execute.</param>
    /// <param name="param">Optional parameters for the command.</param>
    Task ExecuteAsync(string sql, object? param = null);

    /// <summary>
    /// Executes a bulk update operation using a transaction for atomicity.
    /// </summary>
    /// <param name="sql">The SQL update command.</param>
    /// <param name="parameters">A collection of parameter objects matching the SQL command placeholders.</param>
    Task ExecuteBatchAsync(string sql, IEnumerable<object> parameters);
    
    /// <summary>
    /// Verifies connectivity to the database.
    /// </summary>
    /// <returns>True if the connection is successful; otherwise, false.</returns>
    Task<bool> TestConnectionAsync();

    /// <summary>
    /// Ensures that the target database and required tables exist.
    /// If they do not, they are created and seeded with dummy data for demonstration purposes.
    /// </summary>
    /// <param name="tables">The configuration definitions of the tables to check/create.</param>
    Task EnsureDatabaseAndTablesExistAsync(List<TableConfig> tables);
}
