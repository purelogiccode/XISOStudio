using System.Diagnostics;
using Serilog;

namespace XISOStudio.Services;

/// <summary>
/// Cleans up orphaned XISOStudio work folders on the system temp path and fixed drives,
/// retrying deletions of locked files.
/// </summary>
public static class TempFolderCleanupHelper
{
    /// <summary>
    /// Deletes a directory with retry logic for locked files
    /// </summary>
    /// <param name="directoryPath">Directory to delete.</param>
    /// <param name="maxRetries">Maximum number of deletion attempts.</param>
    /// <param name="delayMs">Delay between attempts, in milliseconds.</param>
    /// <param name="logger">Optional logger that receives cleanup progress; may be <c>null</c>.</param>
    /// <param name="cancellationToken">Cancellation token for the retry delays.</param>
    public static async Task TryDeleteDirectoryWithRetryAsync(string directoryPath, int maxRetries, int delayMs,
        ILogger? logger, CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                if (!Directory.Exists(directoryPath)) return;

                Directory.Delete(directoryPath, true);
                logger?.Information("Successfully deleted temp folder: {TempFolder}", Path.GetFileName(directoryPath));
                return;
            }
            catch (OperationCanceledException)
            {
                // Cleanup runs from finally blocks; cancellation must not mask the
                // original operation error.
                logger?.Debug("Deletion of '{TempFolder}' was canceled", Path.GetFileName(directoryPath));
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The last attempt must not throw: cleanup runs from finally blocks and
                // a propagation here would mask the original operation error.
                if (attempt < maxRetries)
                {
                    var reason = ex is UnauthorizedAccessException ? "access denied" : "files locked";
                    logger?.Information(ex,
                        "Deletion attempt {Attempt}/{MaxRetries} failed for '{TempFolder}' ({Reason}). Retrying...",
                        attempt, maxRetries, Path.GetFileName(directoryPath), reason);
                    try
                    {
                        await Task.Delay(delayMs, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        logger?.Debug("Deletion retry for '{TempFolder}' was canceled",
                            Path.GetFileName(directoryPath));
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                // Cleanup is best-effort and runs from finally blocks; a deletion failure is
                // an environmental condition and must not generate an automatic bug report.
                logger?.Information(ex, "Failed to delete '{TempFolder}'", Path.GetFileName(directoryPath));
                return;
            }
        }

        // A file held open by another process (antivirus, indexer, viewer) is an expected
        // environmental condition. The folder is left for the age-based startup cleanup.
        logger?.Information("Could not delete '{TempFolder}' after {MaxRetries} attempts. Manual cleanup may be needed.",
            Path.GetFileName(directoryPath), maxRetries);
    }

    /// <summary>
    ///     Work folders are always created as <c>&lt;parent&gt;/&lt;guid&gt;</c>, where the
    ///     parent is an <c>XISOStudio_*</c> folder or one of the image-explorer work
    ///     folders. Cleanup only removes those GUID-named children, and only when they are
    ///     old enough that no running instance can still be using them. Unrelated user
    ///     folders with the same name and another instance's fresh work folders are
    ///     therefore left alone.
    /// </summary>
    private static readonly TimeSpan MinimumOrphanAge = TimeSpan.FromHours(6);

    /// <summary>Names of the folders that contain GUID-named work directories.</summary>
    private static readonly string[] WorkDirectoryParentPatterns =
        ["XISOStudio_*", "ImageExplorer", "ImageExplorer_DragDrop"];

    /// <summary>
    ///     Finds stale GUID-named work folders under the given roots. Only GUID-named
    ///     children older than <see cref="MinimumOrphanAge" /> are returned; everything
    ///     else is considered user data or still in use.
    /// </summary>
    /// <param name="rootsToScan">Root folders scanned for stale work directories.</param>
    /// <param name="utcNow">Current UTC time used to compute the age of each candidate.</param>
    /// <param name="logger">Optional logger that receives scan diagnostics; may be <c>null</c>.</param>
    /// <returns>The list of stale GUID-named work directories found under the roots.</returns>
    internal static List<string> FindOrphanedWorkDirectories(IEnumerable<string> rootsToScan, DateTime utcNow,
        ILogger? logger)
    {
        var found = new List<string>();

        foreach (var root in rootsToScan)
        {
            foreach (var searchPattern in WorkDirectoryParentPatterns)
            {
                try
                {
                    foreach (var parent in Directory.EnumerateDirectories(root, searchPattern,
                                 SearchOption.TopDirectoryOnly))
                    {
                        try
                        {
                            foreach (var child in Directory.EnumerateDirectories(parent))
                            {
                                if (!Guid.TryParse(Path.GetFileName(child), out _)) continue;

                                var lastWriteUtc = Directory.GetLastWriteTimeUtc(child);
                                if (utcNow - lastWriteUtc < MinimumOrphanAge) continue;
                                if (HasRecentDescendantWrite(child, utcNow - MinimumOrphanAge)) continue;

                                found.Add(child);
                            }
                        }
                        catch (Exception ex)
                        {
                            logger?.Debug(ex, "Could not inspect temp folder '{ParentFolder}'", parent);
                        }
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    // Multi-user systems and Unix mounts expose roots the current user
                    // cannot read (/root, /.snapshots, /sys/kernel/tracing, ...). Skipping
                    // them is expected and must stay below Warning: the BugReportSink
                    // auto-reports warnings and an unreadable root is not a defect. Every
                    // pattern fails identically for such a root, so move on after the first.
                    logger?.Debug(ex, "Skipping inaccessible temp root {Root}", root);
                    break;
                }
                catch (IOException ex)
                {
                    // Removable media can disappear or report a device error between the
                    // drive scan and the directory enumeration (for example a failing USB
                    // drive on X:). That is an environmental condition, not an application
                    // defect, so keep it below the bug-report threshold. Every pattern
                    // fails identically for such a root, so move on after the first.
                    logger?.Debug(ex, "Skipping unreadable temp root {Root}", root);
                    break;
                }
                catch (Exception ex)
                {
                    logger?.Information(ex, "Error enumerating temp folders on {Root}", root);
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Returns true when any file or nested directory under <paramref name="directory"/> was
    /// written at or after <paramref name="cutoffUtc"/>. Writing file contents does not update
    /// the parent directory timestamp, so checking only the root would let a long-running
    /// operation's folder look orphaned and be deleted by another instance.
    /// </summary>
    /// <param name="directory">Work folder to inspect.</param>
    /// <param name="cutoffUtc">Oldest timestamp still considered active.</param>
    /// <returns><c>true</c> when a recent write exists or the tree cannot be inspected.</returns>
    private static bool HasRecentDescendantWrite(string directory, DateTime cutoffUtc)
    {
        try
        {
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory, "*",
                         SearchOption.AllDirectories))
            {
                DateTime lastWriteUtc;
                try
                {
                    lastWriteUtc = Directory.Exists(entry)
                        ? Directory.GetLastWriteTimeUtc(entry)
                        : File.GetLastWriteTimeUtc(entry);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    return true;
                }

                if (lastWriteUtc >= cutoffUtc) return true;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Cannot prove the folder is idle; leave it for a later pass.
            return true;
        }

        return false;
    }

    /// <summary>
    /// Cleans up orphaned XISOStudio work folders on all fixed drives
    /// </summary>
    /// <param name="logger">Logger that receives cleanup progress and failures.</param>
    /// <param name="cancellationToken">Cancellation token for the cleanup.</param>
    public static Task CleanupTempFoldersAsync(ILogger logger,
        CancellationToken cancellationToken = default)
    {
        return CleanupTempFoldersCoreAsync(logger, explicitRoots: null, cancellationToken);
    }

    /// <summary>
    /// Cleans up orphaned work folders under an explicit set of roots. Used by tests and by
    /// callers that already resolved the locations to scan.
    /// </summary>
    /// <param name="logger">Logger that receives cleanup progress and failures.</param>
    /// <param name="rootsToScan">Root folders scanned for stale GUID-named work directories.</param>
    /// <param name="cancellationToken">Cancellation token for the cleanup.</param>
    internal static Task CleanupTempFoldersAsync(ILogger logger, IReadOnlyCollection<string> rootsToScan,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rootsToScan);
        return CleanupTempFoldersCoreAsync(logger, rootsToScan, cancellationToken);
    }

    /// <summary>
    /// Performs the temporary-folder scan and deletion, logging user-visible progress so a
    /// long-running scan never looks like a frozen application.
    /// </summary>
    /// <param name="logger">Logger that receives cleanup progress and failures.</param>
    /// <param name="explicitRoots">Roots to scan, or <c>null</c> to discover the fixed drives.</param>
    /// <param name="cancellationToken">Cancellation token for the cleanup.</param>
    private static async Task CleanupTempFoldersCoreAsync(ILogger logger,
        IReadOnlyCollection<string>? explicitRoots, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            logger.Information("Scanning for leftover temporary folders...");

            var directoriesToClean = await Task.Run(() =>
            {
                // Enumerating drives and directories can block for many seconds on idle or
                // spinning drives, so always do it on a background thread — callers may be
                // on the UI thread.
                var rootsToScan = explicitRoots ?? CollectRootsToScan(logger, cancellationToken);
                logger.Debug("Temporary folder scan roots: {Roots}", string.Join(", ", rootsToScan));

                return FindOrphanedWorkDirectories(rootsToScan, DateTime.UtcNow, logger);
            }, cancellationToken);

            logger.Information(
                "Temporary folder scan finished in {ElapsedSeconds:0.0}s: {FolderCount} orphaned folder(s) found.",
                stopwatch.Elapsed.TotalSeconds, directoriesToClean.Count);

            foreach (var dir in directoriesToClean)
            {
                cancellationToken.ThrowIfCancellationRequested();
                logger.Information("Cleaning up orphaned temp folder: {TempFolder}", Path.GetFileName(dir));
                await TryDeleteDirectoryWithRetryAsync(dir, 3, 1000, logger, cancellationToken);
            }

            var removedCount = directoriesToClean.Count(static dir => !Directory.Exists(dir));
            logger.Information(
                "Temporary folder cleanup finished in {ElapsedSeconds:0.0}s ({RemovedCount} folder(s) removed).",
                stopwatch.Elapsed.TotalSeconds, removedCount);
        }
        catch (OperationCanceledException)
        {
            logger.Debug("Temp folder cleanup was canceled");
            throw;
        }
        catch (Exception ex)
        {
            logger.Warning(ex, "Error cleaning up temporary folders");
        }
    }

    /// <summary>
    /// Resolves the roots scanned for orphaned work folders: the system temp path, the
    /// per-user fallback folder, and the root of every ready fixed drive.
    /// </summary>
    /// <param name="logger">Logger that receives scan diagnostics.</param>
    /// <param name="cancellationToken">Cancellation token for the drive enumeration.</param>
    /// <returns>The roots that may contain orphaned work directories.</returns>
    private static IReadOnlyCollection<string> CollectRootsToScan(ILogger logger,
        CancellationToken cancellationToken)
    {
        var rootsToScan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            rootsToScan.Add(Path.GetTempPath());
        }
        catch (Exception ex)
        {
            logger.Debug(ex, "Could not resolve the system temp path for cleanup");
        }

        try
        {
            // PathHelper falls back to this folder when the system temp filesystem
            // is full, so orphaned work folders can live there too. Only scan it
            // when it exists: a missing root would otherwise log a warning and be
            // auto-reported by the bug-report sink.
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localAppData))
            {
                var fallbackRoot = Path.Combine(localAppData, "XISOStudio");
                if (Directory.Exists(fallbackRoot))
                    rootsToScan.Add(fallbackRoot);
            }
        }
        catch (Exception ex)
        {
            logger.Debug(ex, "Could not resolve the per-user temp fallback for cleanup");
        }

        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    // DriveType is a cheap query, while IsReady performs I/O and can block
                    // for tens of seconds on a disconnected network or optical drive.
                    // Checking the type first keeps such drives from stalling the scan even
                    // though they are never eligible.
                    if (drive.DriveType != DriveType.Fixed)
                    {
                        logger.Debug("Skipping {Drive} ({DriveType}) during temporary folder cleanup",
                            drive.Name, drive.DriveType);
                        continue;
                    }

                    if (drive.IsReady)
                        rootsToScan.Add(drive.Name);
                }
                catch (Exception ex)
                {
                    logger.Debug(ex, "Could not inspect drive for temporary folder cleanup");
                }
            }
        }
        catch (OperationCanceledException)
        {
            logger.Debug("Drive enumeration for temp folder cleanup was canceled");
            throw;
        }
        catch (Exception ex)
        {
            // Ignore drive enumeration errors
            logger.Debug(ex, "Could not enumerate drives for temp folder cleanup");
        }

        return rootsToScan;
    }
}
