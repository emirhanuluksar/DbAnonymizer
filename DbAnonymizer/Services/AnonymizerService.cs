using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DbAnonymizer.Config;
using DbAnonymizer.Strategies;
using DbAnonymizer.Repositories;
using Dapper;

namespace DbAnonymizer.Services;

/// <summary>
/// Orchestrates the data anonymization process. 
/// Coordinates between database operations, masking strategies, and user feedback.
/// This service is designed to be purely business logic focused, unaware of the specific CLI implementation.
/// </summary>
public class AnonymizerService
{
    private readonly MaskingConfig _config;
    private readonly IDatabaseRepository _repository;
    private readonly IUserInterface _ui;
    private readonly StrategyFactory _strategyFactory;

    public AnonymizerService(MaskingConfig config, IDatabaseRepository repository, IUserInterface ui)
    {
        _config = config;
        _repository = repository;
        _ui = ui;
        _strategyFactory = new StrategyFactory();
    }

    /// <summary>
    /// Executes the full anonymization workflow based on the provided configuration.
    /// </summary>
    /// <param name="dryRun">If true, changes are previewed but not committed to the database.</param>
    /// <param name="force">If true, explicitly allows the destructive operation to proceed.</param>
    public async Task RunAnonymizationAsync(bool dryRun, bool force)
    {
        // Safety guard: Ensure destructive actions are intentional.
        if (dryRun)
        {
            _ui.ShowMessage("Running in DRY-RUN mode. No changes will be applied.", "yellow");
        }
        else if (!force)
        {
            _ui.ShowError("You must specify --force to apply changes.");
            return;
        }

        // Pre-flight check: Verify database connectivity before starting any work.
        if (!await _repository.TestConnectionAsync())
        {
            _ui.ShowError("Failed to connect to the database. Check your connection string.");
            return;
        }

        foreach (var table in _config.Tables)
        {
            await ProcessTableAsync(table, dryRun);
        }

        _ui.ShowMessage("Anonymization process completed!", "green");
    }

    /// <summary>
    /// Processes a single table: fetches data, applies masking strategies, and prepares/executes updates.
    /// </summary>
    private async Task ProcessTableAsync(TableConfig table, bool dryRun)
    {
        _ui.ShowMessage($"Processing table {table.Schema}.{table.TableName}...", "blue");
        
        var columnsToMask = table.Columns.Select(c => c.ColumnName).ToList();
        if (!columnsToMask.Any())
        {
            _ui.ShowMessage($"No columns defined for table {table.TableName}, skipping.", "grey");
            return;
        }

        // 1. Data Retrieval
        // Fetch only necessary columns + Primary Key to minimize memory footprint.
        var rows = (await _repository.GetTableDataAsync(table.Schema, table.TableName, columnsToMask, table.PrimaryKeyColumn)).ToList();
        
        if (!rows.Any())
        {
             _ui.ShowMessage($"Table {table.TableName} is empty.", "grey");
             return;
        }

        // 2. Transformation
        // Iterate through rows in memory, apply masking strategies, and build update commands.
        var updates = new List<dynamic>();
        var sampleRows = new List<List<string>>();
        var sampleColumns = new List<string> { "Column", "Original", "New (Masked)" };

        // Pre-resolve strategies to avoid lookups inside the loop (performance optimization).
        var columnStrategies = table.Columns.ToDictionary(
            c => c.ColumnName, 
            c => _strategyFactory.GetStrategy(c.Strategy, c.FixedValue)
        );

        await _ui.ShowProgressAsync($"Masking {rows.Count} rows in {table.TableName}", rows.Count, async (increment) =>
        {
             foreach (var row in rows)
             {
                 var rowData = (IDictionary<string, object>)row; 
                 // Handle case-sensitivity nuances in dynamic Dapper results.
                 var primaryKey = rowData.ContainsKey("id") ? rowData["id"] : rowData["Id"]; 
                 
                 var updateParams = new Dictionary<string, object>
                 {
                     { "Id", primaryKey }
                 };

                 foreach (var col in table.Columns)
                 {
                     var originalValue = rowData.ContainsKey(col.ColumnName) ? rowData[col.ColumnName] : null;
                     
                     // Helper: Apply the Strategy Pattern to transform the value.
                     var newValue = columnStrategies[col.ColumnName].GenerateMaskedValue(originalValue);
                     
                     updateParams[col.ColumnName] = newValue;

                     // Capture a sample of changes for the user report (on the first 5 rows).
                     if (updates.Count < 5)
                     {
                         // Provide a clear side-by-side comparison of Before vs After.
                         sampleRows.Add(new List<string> { col.ColumnName, originalValue?.ToString() ?? "NULL", newValue?.ToString() ?? "NULL" });
                     }
                 }
                 
                 updates.Add(updateParams);
                 increment(1);
             }
             await Task.CompletedTask;
        });

        // 3. User Review
        _ui.ShowTable(sampleColumns, sampleRows.Take(20).ToList(), $"Sample Changes: {table.TableName}");

        if (dryRun)
        {
            _ui.ShowMessage($"Would accept {updates.Count} updates on {table.TableName}. Skipping commit.", "yellow");
        }
        else
        {
            // 4. Execution
            // Apply updates in a batch transaction for data integrity and performance.
            await _ui.ShowStatusAsync($"Committing changes to {table.TableName}...", async () => 
            {
                var setClauses = string.Join(", ", table.Columns.Select(c => $"\"{c.ColumnName}\" = @{c.ColumnName}"));
                
                // Construct parameterized SQL for safety.
                var sql = $"UPDATE \"{table.Schema}\".\"{table.TableName}\" SET {setClauses} WHERE \"{table.PrimaryKeyColumn}\" = @Id";

                // Convert dictionary to Dapper's DynamicParameters to map correctly to SQL parameters.
                var dapperParams = updates.Select(u => new DynamicParameters(u));
                
                await _repository.ExecuteBatchAsync(sql, dapperParams);
            });
                
            _ui.ShowMessage($"Successfully updated {updates.Count} rows in {table.TableName}.", "green");
        }
    }
}
