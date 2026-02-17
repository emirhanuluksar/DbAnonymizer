using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Spectre.Console;

namespace DbAnonymizer.Services;

/// <summary>
/// A concrete implementation of <see cref="IUserInterface"/> using the Spectre.Console library.
/// Provides rich CLI features such as colors, progress bars, and tables.
/// </summary>
public class ConsoleUserInterface : IUserInterface
{
    /// <inheritdoc/>
    public void ShowHeader()
    {
        AnsiConsole.Write(
            new FigletText("DbAnonymizer")
                .LeftJustified()
                .Color(Color.Green));
    }

    /// <inheritdoc/>
    public void ShowMessage(string message, string color = "white")
    {
        AnsiConsole.MarkupLine($"[{color}]{message}[/]");
    }

    /// <inheritdoc/>
    public void ShowError(string message)
    {
        AnsiConsole.MarkupLine($"[red]Error: {message}[/]");
    }

    /// <inheritdoc/>
    public void ShowTable(List<string> columns, List<List<string>> rows, string title)
    {
        var table = new Table().Border(TableBorder.Rounded).Title(title);
        foreach (var col in columns)
        {
            table.AddColumn(col);
        }

        foreach (var row in rows)
        {
            // Convert list of strings to array for Spectre.Console API compatibility.
            table.AddRow(row.ToArray());
        }

        AnsiConsole.Write(table);
    }

    /// <inheritdoc/>
    public bool Confirm(string message, bool defaultValue = false)
    {
        return AnsiConsole.Confirm(message, defaultValue);
    }

    /// <inheritdoc/>
    public async Task ShowProgressAsync(string description, int total, Func<Action<int>, Task> action)
    {
        await AnsiConsole.Progress()
            .StartAsync(async ctx =>
            {
                // Ensure async context switch to avoid blocking the UI thread immediately.
                await Task.Yield();
                
                var task = ctx.AddTask($"[green]{description}[/]");
                task.MaxValue = total;

                // Create a thread-safe incrementer delegate to pass down to the worker.
                Action<int> increment = (n) => task.Increment(n);

                await action(increment);
            });
    }

    /// <inheritdoc/>
    public async Task ShowStatusAsync(string message, Func<Task> action)
    {
        await AnsiConsole.Status()
            .StartAsync(message, async ctx => 
            {
                await action();
            });
    }
}
