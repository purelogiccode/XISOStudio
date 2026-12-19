using System.Runtime.CompilerServices;
using XISOStudio.Models;
using XISOStudio.Services;

namespace XISOStudio;

/// <summary>Checks for application updates at startup and installs them automatically when possible.</summary>
public partial class MainWindow
{
    /// <summary>
    /// Checks GitHub for a newer release and offers to download, install and restart
    /// automatically. Falls back to opening the release page when in-place updating is not
    /// available for this installation.
    /// </summary>
    private async Task CheckForUpdatesAsync()
    {
        try
        {
            if (_isForceClosing || _isOperationRunning) return;

            // Log the current running version
            var currentVersion = GetApplicationVersion.GetProgramVersion();
            _logger.Information("Application started. Current version: {CurrentVersion}", currentVersion);
            _logger.Information("Checking for updates...");

            var check = await _updateChecker.CheckForUpdateWithDetailsAsync();
            if (_isForceClosing) return;

            if (!check.CheckSucceeded)
            {
                // Offline, rate-limited, or the release could not be parsed: do not claim
                // the running version is up to date.
                _logger.Information(
                    "Could not check for updates. Please check your internet connection and try again later.");
                return;
            }

            if (check.Update is not { } update)
            {
                _logger.Information("You are using the most updated version ({CurrentVersion}).", currentVersion);
                return;
            }

            _logger.Information("Update available! Version {LatestVersion} is available.", update.Version);
            _logger.Information("Current version: {CurrentVersion} | Available version: {LatestVersion}",
                currentVersion, update.Version);

            // The check runs asynchronously at startup; do not interrupt an operation the
            // user started while the GitHub request was in flight.
            if (_isForceClosing || _isOperationRunning)
            {
                _logger.Information("Skipping the update prompt because another operation is running.");
                return;
            }

            if (!_updateService.CanAutoUpdate(update, out var reason))
            {
                _logger.Information("Automatic update is not available for this installation: {Reason}", reason);
                await OfferReleasePageAsync(update);
                return;
            }

            var result = await _messageBoxService.ShowAsync(
                $"A new version ({update.Version}) is available.\n\n" +
                "Download and install it now? XISO Studio will close and restart when the update is ready.",
                "Update Available", UiMessageBoxButton.YesNo, UiMessageBoxImage.Information);

            if (_isForceClosing) return;
            if (result != UiMessageBoxResult.Yes)
            {
                _logger.Information("Update to version {LatestVersion} was postponed by the user.", update.Version);
                return;
            }

            if (_isOperationRunning)
            {
                _logger.Information("Skipping the automatic update because another operation is running.");
                return;
            }

            await RunAutomaticUpdateAsync(update);
        }
        catch (Exception ex) when (ex is ObjectDisposedException or OperationCanceledException
                                       or InvalidOperationException or NotSupportedException
                                       or UnauthorizedAccessException or IOException)
        {
            // Expected shutdown/dialog/environmental failures stay out of bug reports.
            _logger.Information(ex, "Could not complete the update check");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error during update check");
        }
    }

    /// <summary>
    /// Downloads, verifies and stages the update while showing progress in the shared progress
    /// area, then closes the window so the detached helper can replace files and restart.
    /// </summary>
    /// <param name="update">Update selected by the user.</param>
    private async Task RunAutomaticUpdateAsync(AvailableUpdate update)
    {
        if (_isOperationRunning || _isForceClosing)
        {
            _logger.Information("Skipping the automatic update because another operation is running.");
            return;
        }

        var (operationCompletedTcs, updateToken) = BeginExclusiveOperation();
        SetControlsState(false);
        ProgressBar.Maximum = 100;
        ProgressBar.Value = 0;
        ProgressBar.IsIndeterminate = true;
        ProgressTextBlock.Text = $"Preparing update {update.Version}...";
        UpdateStatus($"Preparing update {update.Version}...");

        var updateInProgress = new StrongBox<bool>(true);
        var progress = new Progress<UpdateProgress>(item =>
        {
            if (!updateInProgress.Value) return;

            ProgressTextBlock.Text = item.StatusText;
            if (item.Percent is { } percent)
            {
                ProgressBar.IsIndeterminate = false;
                ProgressBar.Maximum = 100;
                ProgressBar.Value = percent;
            }
            else
            {
                ProgressBar.IsIndeterminate = true;
            }

            UpdateStatus(item.StatusText);
        });

        try
        {
            await _updateService.DownloadAndLaunchInstallerAsync(update, progress, updateToken);

            updateInProgress.Value = false;
            _logger.Information("Update {LatestVersion} is ready; restarting XISO Studio to apply it.",
                update.Version);
            EndExclusiveOperation(operationCompletedTcs);
            _isForceClosing = true;
            TryCleanupResources();
            Close();
        }
        catch (OperationCanceledException ex)
        {
            updateInProgress.Value = false;
            _logger.Information(ex, "Automatic update to version {LatestVersion} was canceled.", update.Version);
            RestoreUpdateUiAfterFailure(operationCompletedTcs, "Update canceled.");
        }
        catch (UpdateException ex)
        {
            updateInProgress.Value = false;
            _logger.Information(ex, "Automatic update to version {LatestVersion} failed: {Message}",
                update.Version, ex.Message);
            RestoreUpdateUiAfterFailure(operationCompletedTcs, "Update failed.");
            await OfferManualDownloadAsync(update, ex.Message);
        }
        catch (Exception ex)
        {
            updateInProgress.Value = false;
            _logger.Error(ex, "Automatic update to version {LatestVersion} failed", update.Version);
            RestoreUpdateUiAfterFailure(operationCompletedTcs, "Update failed.");
            await OfferManualDownloadAsync(update,
                "An unexpected error occurred while preparing the update.");
        }
    }

    /// <summary>Restores the idle UI state after a failed or canceled automatic update.</summary>
    /// <param name="operationCompletedTcs">Completion source of the update operation.</param>
    /// <param name="status">Status message to show after the controls are restored.</param>
    private void RestoreUpdateUiAfterFailure(TaskCompletionSource operationCompletedTcs, string status)
    {
        EndExclusiveOperation(operationCompletedTcs);
        SetControlsState(true);
        UpdateStatus(status);
    }

    /// <summary>Offers to open the release page when a new version was found.</summary>
    /// <param name="update">Available release.</param>
    private async Task OfferReleasePageAsync(AvailableUpdate update)
    {
        if (_isForceClosing) return;
        var result = await _messageBoxService.ShowAsync(
            $"A new version ({update.Version}) is available. Would you like to go to the download page?",
            "Update Available", UiMessageBoxButton.YesNo, UiMessageBoxImage.Information);
        if (result == UiMessageBoxResult.Yes)
        {
            OpenReleasePage(update);
        }
    }

    /// <summary>Offers to open the release page after an automatic update failure.</summary>
    /// <param name="update">Update that could not be installed.</param>
    /// <param name="errorMessage">Actionable failure description.</param>
    private async Task OfferManualDownloadAsync(AvailableUpdate update, string errorMessage)
    {
        if (_isForceClosing) return;
        var result = await _messageBoxService.ShowAsync(
            $"The automatic update could not be completed:\n\n{errorMessage}\n\n" +
            "Would you like to open the release page to download it manually?",
            "Update Failed", UiMessageBoxButton.YesNo, UiMessageBoxImage.Warning);
        if (result == UiMessageBoxResult.Yes)
        {
            OpenReleasePage(update);
        }
    }

    /// <summary>Opens the release page in the default browser.</summary>
    /// <param name="update">Release to open.</param>
    private void OpenReleasePage(AvailableUpdate update)
    {
        try
        {
            _urlOpener.OpenUrl(update.ReleaseUrl);
        }
        catch (Exception ex)
        {
            // No browser/handler configured is an environment condition, not a defect.
            _logger.Information(ex, "Could not open the download page for version {LatestVersion}",
                update.Version);
        }
    }
}
