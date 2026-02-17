using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DbAnonymizer.Services;

/// <summary>
/// Abstraction for all user interaction within the application.
/// By decoupling the UI, the core business logic remains testable and independent of the console library.
/// </summary>
public interface IUserInterface
{
    /// <summary>
    /// Displays the application header/banner.
    /// </summary>
    void ShowHeader();

    /// <summary>
    /// Displays a standard informational message.
    /// </summary>
    /// <param name="message">The text to display.</param>
    /// <param name="color">The color code (e.g., "white", "green") supported by the UI implementation.</param>
    void ShowMessage(string message, string color = "white");

    /// <summary>
    /// Displays an error message, typically highlighted in red.
    /// </summary>
    /// <param name="message">The error detail to display.</param>
    void ShowError(string message);

    /// <summary>
    /// Renders a tabular data view.
    /// </summary>
    /// <param name="columns">List of column headers.</param>
    /// <param name="rows">List of row data (each row is a list of strings).</param>
    /// <param name="title">Title of the table.</param>
    void ShowTable(List<string> columns, List<List<string>> rows, string title);

    /// <summary>
    /// Prompts the user for a Yes/No confirmation.
    /// </summary>
    /// <param name="message">The question to ask the user.</param>
    /// <param name="defaultValue">The default selection if the user just presses Enter.</param>
    /// <returns>True if confirmed (Yes), False otherwise.</returns>
    bool Confirm(string message, bool defaultValue = false);

    /// <summary>
    /// Displays a progress bar while executing a long-running task.
    /// </summary>
    /// <param name="description">Description of the task being performed.</param>
    /// <param name="total">Total number of steps/items to process.</param>
    /// <param name="action">The async action to execute, which receives an increment delegate to update progress.</param>
    Task ShowProgressAsync(string description, int total, Func<Action<int>, Task> action);

    /// <summary>
    /// Displays a spinner/status indicator while executing an indeterminate task.
    /// </summary>
    /// <param name="message">Status message to display.</param>
    /// <param name="action">The async action to execute.</param>
    Task ShowStatusAsync(string message, Func<Task> action);
}
