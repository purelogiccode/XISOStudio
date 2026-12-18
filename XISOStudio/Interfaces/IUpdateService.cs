using XISOStudio.Models;

namespace XISOStudio.Interfaces;

/// <summary>
/// Downloads, verifies and installs an application update in place.
/// </summary>
public interface IUpdateService
{
    /// <summary>
    /// Determines whether the given release can be installed automatically for the running
    /// platform, architecture and installation layout.
    /// </summary>
    /// <param name="update">Available release to inspect.</param>
    /// <param name="reason">Reason automatic updating is unavailable, or <c>null</c> when supported.</param>
    /// <returns><c>true</c> when the update can be downloaded and installed automatically.</returns>
    bool CanAutoUpdate(AvailableUpdate update, out string? reason);

    /// <summary>
    /// Downloads the matching release package, verifies its SHA-256 checksum, stages it and
    /// launches the detached updater helper that applies it after the current process exits.
    /// </summary>
    /// <param name="update">Available release to install.</param>
    /// <param name="progress">Optional receiver for download and preparation progress.</param>
    /// <param name="cancellationToken">Token that cancels the download or staging step.</param>
    /// <returns>A task that completes once the updater helper has been started.</returns>
    /// <exception cref="UpdateException">The update could not be downloaded, verified or started.</exception>
    Task DownloadAndLaunchInstallerAsync(AvailableUpdate update, IProgress<UpdateProgress>? progress,
        CancellationToken cancellationToken);
}
