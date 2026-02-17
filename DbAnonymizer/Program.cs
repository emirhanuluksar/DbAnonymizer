using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Spectre.Console;
using DbAnonymizer.Config;
using DbAnonymizer.Services;
using DbAnonymizer.Repositories;

using DbAnonymizer.Constants;

namespace DbAnonymizer;

class Program
{
    static async Task Main(string[] args)
    {
        var ui = new ConsoleUserInterface();
        ui.ShowHeader();

        // Parse arguments
        var dryRun = true; // Default
        var force = false;
        var configPath = AppConstants.DefaultConfigFile;

        foreach (var arg in args)
        {
            if (arg.Equals(AppConstants.ArgForce, StringComparison.OrdinalIgnoreCase))
            {
                force = true;
                dryRun = false; // Force implies execute
            }
            else if (arg.Equals(AppConstants.ArgDryRun, StringComparison.OrdinalIgnoreCase))
            {
                dryRun = true;
            }
            else if (arg.StartsWith(AppConstants.ArgConfigPrefix, StringComparison.OrdinalIgnoreCase))
            {
                configPath = arg.Substring(AppConstants.ArgConfigPrefix.Length);
            }
        }

        if (!File.Exists(configPath))
        {
            ui.ShowError($"Configuration file '{configPath}' not found.");
            return;
        }

        try
        {
            // Load Config
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile(configPath, optional: false, reloadOnChange: false);
            
            var configuration = builder.Build();
            var maskingConfig = new MaskingConfig();
            configuration.Bind(maskingConfig);

            // Setup Services
            var repo = new DapperDatabaseRepository(maskingConfig);
            
            // Ensure DB and Tables exist (User request: auto-create if missing)
            await ui.ShowStatusAsync("Checking database and tables...", async () => 
            {
                await repo.EnsureDatabaseAndTablesExistAsync(maskingConfig.Tables);
            });

            var service = new AnonymizerService(maskingConfig, repo, ui);

            // Run
            ui.ShowMessage($"Using configuration: {configPath}", "blue");
            if (dryRun)
            {
                ui.ShowMessage("DRY RUN ACTIVE: No changes will be committed.", "yellow");
            }
            else
            {
                if (!ui.Confirm("Are you sure you want to anonymize the database? This cannot be undone."))
                {
                    ui.ShowError("Operation cancelled by user.");
                    return;
                }
            }

            await service.RunAnonymizationAsync(dryRun, force);
        }
        catch (Exception ex)
        {
            ui.ShowError(ex.Message);
            AnsiConsole.WriteException(ex); // Keep showing full stack trace for debugging
        }
    }
}
