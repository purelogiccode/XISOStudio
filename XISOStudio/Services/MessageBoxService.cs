using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using XISOStudio.Dialogs;
using XISOStudio.Interfaces;
using XISOStudio.Models;
using Serilog;

namespace XISOStudio.Services;

/// <summary>
/// Shows message boxes to the user through an Avalonia dialog window, displaying them modally
/// when the main window is visible and non-modally otherwise.
/// </summary>
public class MessageBoxService : IMessageBoxService
{
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxService"/> class.
    /// </summary>
    /// <param name="logger">Logger used to record dialog failures.</param>
    public MessageBoxService(ILogger logger)
    {
        _logger = logger.ForContext<MessageBoxService>();
    }

    /// <summary>
    /// Shows a message box with the given message, title, buttons and icon.
    /// </summary>
    /// <param name="message">The message text to display.</param>
    /// <param name="title">The window title.</param>
    /// <param name="buttons">The buttons offered to the user.</param>
    /// <param name="icon">The icon shown in the message box.</param>
    /// <returns>The button that the user selected.</returns>
    public async Task<UiMessageBoxResult> ShowAsync(string message, string title, UiMessageBoxButton buttons,
        UiMessageBoxImage icon)
    {
        try
        {
            // Window creation must happen on the UI thread; marshal so background callers
            // (batch progress handlers, cloud-retry callbacks) can call this safely.
            return await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                var owner =
                    (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
                var dialog = new MessageBoxWindow(message, title, buttons, icon);

                if (owner is { IsVisible: true })
                {
                    await dialog.ShowDialog(owner);
                    return await dialog.Result;
                }

                dialog.Show();
                return await dialog.Result;
            });
        }
        catch (Exception ex)
        {
            // Dialog failures during shutdown, a closed owner, or a missing desktop are
            // environmental conditions; only unexpected failures warrant a bug report.
            if (ex is ObjectDisposedException or OperationCanceledException or InvalidOperationException
                or NotSupportedException or UnauthorizedAccessException)
            {
                _logger.Information(ex, "Could not show the message box '{Title}'", title);
            }
            else
            {
                _logger.Error(ex, "Failed to show the message box '{Title}'", title);
            }

            throw;
        }
    }

    /// <summary>
    /// Shows an error message box with an OK button.
    /// </summary>
    /// <param name="message">The error message text to display.</param>
    /// <returns>A task that completes when the message box is closed.</returns>
    public Task ShowErrorAsync(string message)
    {
        return ShowAsync(message, "Error", UiMessageBoxButton.Ok, UiMessageBoxImage.Error);
    }

    /// <summary>
    /// Shows a warning message box with an OK button and the given title.
    /// </summary>
    /// <param name="message">The warning message text to display.</param>
    /// <param name="title">The window title.</param>
    /// <returns>A task that completes when the message box is closed.</returns>
    public Task ShowWarningAsync(string message, string title)
    {
        return ShowAsync(message, title, UiMessageBoxButton.Ok, UiMessageBoxImage.Warning);
    }
}