using XISOStudio.Interfaces;
using Serilog;

namespace XISOStudio.Services;

/// <summary>
/// Provides helpers for working with filesystem paths, including drive letters, UNC shares,
/// and classification of network, disk-space, and device I/O errors.
/// </summary>
public static class PathHelper
{
    /// <summary>
    ///     Comparison to use for filesystem paths: case-insensitive on Windows and macOS,
    ///     ordinal on case-sensitive file systems (Linux).
    /// </summary>
    public static StringComparison PathComparison =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

    /// <summary>
    /// Extracts the drive letter (e.g., "C:") from a given path.
    /// </summary>
    /// <param name="path">Path to inspect; may be <c>null</c>.</param>
    /// <returns>The drive letter without a trailing separator (for example, "C:"), or <c>null</c> when the path is empty, UNC, or the drive cannot be determined.</returns>
    public static string? GetDriveLetter(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        try
        {
            // Handle UNC paths (network shares) which don't have traditional drive letters.
            if (IsUncPath(path)) return null;

            // Extended local paths (\\?\C:\...) have a normal drive letter underneath.
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
            {
                path = path[4..];
            }

            var fullPath = Path.GetFullPath(path);
            var pathRoot = Path.GetPathRoot(fullPath);
            if (string.IsNullOrEmpty(pathRoot)) return null;

            var driveInfo = new DriveInfo(pathRoot);
            var driveName = driveInfo.Name.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            // Unix roots ("/") trim to an empty string; report them as "no drive letter"
            // instead of an empty string, matching the documented contract.
            return driveName.Length == 0 ? null : driveName;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Failed to determine drive letter for path: {Path}", path);
            return null;
        }
    }

    /// <summary>
    /// Resolves the volume or mount point that contains <paramref name="path"/>. On Unix,
    /// <see cref="Path.GetPathRoot(string)"/> always returns "/", so the longest matching
    /// drive mount point is used instead; this keeps free-space and cross-volume checks
    /// accurate for separate mounts (for example /tmp and a mounted USB drive).
    /// </summary>
    /// <param name="path">Path whose containing volume or mount point is resolved.</param>
    /// <returns>The volume root or longest matching mount point, or <c>null</c> when none can be determined.</returns>
    public static string? GetVolumeRoot(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        try
        {
            var fullPath = Path.GetFullPath(path);
            if (OperatingSystem.IsWindows())
            {
                return Path.GetPathRoot(fullPath);
            }

            var bestRoot = Path.GetPathRoot(fullPath);
            var fullPathWithSeparator = fullPath.EndsWith(Path.DirectorySeparatorChar)
                ? fullPath
                : fullPath + Path.DirectorySeparatorChar;

            foreach (var drive in DriveInfo.GetDrives())
            {
                var root = drive.RootDirectory.FullName;
                if (string.IsNullOrEmpty(root)) continue;

                // Ensure the root ends with a separator so "/media/usb" cannot match "/media/usb2".
                if (!root.EndsWith(Path.DirectorySeparatorChar))
                {
                    root += Path.DirectorySeparatorChar;
                }

                if (fullPathWithSeparator.StartsWith(root, PathComparison) &&
                    root.Length > (bestRoot?.Length ?? 0))
                {
                    bestRoot = root;
                }
            }

            return bestRoot;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException
                                       or UnauthorizedAccessException)
        {
            Log.Debug(ex, "Failed to resolve the volume root for path: {Path}", path);
            return null;
        }
    }

    /// <summary>
    /// Determines if the given path is a UNC (Universal Naming Convention) network path.
    /// Examples: \\server\share, \\server\share\folder\file.txt
    /// </summary>
    /// <param name="path">Path to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> when the path starts with <c>\\</c>; otherwise <c>false</c>.</returns>
    public static bool IsUncPath(string? path)
    {
        if (string.IsNullOrEmpty(path)) return false;

        if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("//?/UNC/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Extended local/volume paths (\\?\C:\...) look like UNC paths but are local.
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal) ||
            path.StartsWith("//?/", StringComparison.Ordinal))
        {
            return false;
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) ||
               path.StartsWith("//", StringComparison.Ordinal);
    }

    /// <summary>
    /// Determines if the given path is a network path (either UNC or a mapped network drive).
    /// </summary>
    /// <param name="path">Path to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> when the path is UNC or resides on a mapped network drive; otherwise <c>false</c>.</returns>
    public static bool IsNetworkPath(string? path)
    {
        if (string.IsNullOrEmpty(path)) return false;

        // Check for UNC path first
        if (IsUncPath(path)) return true;

        // Check if it's a mapped network drive
        try
        {
            var driveLetter = GetDriveLetter(path);
            if (string.IsNullOrEmpty(driveLetter)) return false;

            var driveInfo = new DriveInfo(driveLetter);
            return driveInfo.DriveType == DriveType.Network;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Failed to determine if path is a network path: {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// Extracts the server and share name from a UNC path.
    /// Returns null if the path is not a valid UNC path.
    /// Example: \\server\share\folder -> (server: "server", share: "share")
    /// </summary>
    /// <param name="path">Path to inspect; may be <c>null</c>.</param>
    /// <returns>The server and share name of the UNC path, or <c>null</c> when the path is not a valid UNC path.</returns>
    public static (string Server, string Share)? TryGetUncShareInfo(string? path)
    {
        if (string.IsNullOrEmpty(path) || !IsUncPath(path))
            return null;

        try
        {
            var normalized = path.Replace('/', '\\').TrimStart('\\');
            if (normalized.StartsWith(@"?\UNC\", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized[6..];
            }

            // Split by backslash
            var parts = normalized.Split('\\', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 2)
            {
                return (parts[0], parts[1]);
            }
        }
        catch (Exception ex)
        {
            // Ignore parsing errors
            Log.Debug(ex, "Failed to parse UNC share info from path: {Path}", path);
        }

        return null;
    }

    /// <summary>
    /// Common network-related error messages that indicate transient network failures.
    /// These errors may be resolved by retrying the operation.
    /// </summary>
    private static readonly string[] NetworkErrorPatterns =
    [
        "network path was not found",
        "network name is no longer available",
        "the specified network name is no longer available",
        "an unexpected network error occurred",
        "the network location cannot be reached",
        "a device attached to the system is not functioning",
        "the semaphore timeout period has expired",
        "the network path was not found",
        "the specified server cannot perform the requested operation",
        "the remote procedure call failed",
        "the remote procedure call was cancelled",
        "the network bios session limit was exceeded",
        "network access is denied",
        "the network connection was aborted",
        "the network connection was reset",
        "the network is not present or not started",
        "the account is not authorized to login from this station",
        "logon failure: unknown user name or bad password",
        "the session was cancelled"
    ];

    /// <summary>
    /// Checks if an exception message contains network-related error patterns
    /// that suggest a transient network failure. Supports messages in multiple
    /// languages (English, German, French, Spanish, Italian).
    /// </summary>
    /// <param name="exception">Exception to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> when the exception or its inner exception describes a transient network failure; otherwise <c>false</c>.</returns>
    public static bool IsNetworkError(Exception? exception)
    {
        if (exception == null) return false;

        foreach (var current in ImageErrorClassifier.EnumerateExceptionChain(exception))
        {
            if (MatchesNetworkPatterns(current.Message)) return true;
        }

        return false;
    }

    /// <summary>
    /// Checks whether a message matches a known network error pattern, including localized
    /// and device-related phrases.
    /// </summary>
    /// <param name="message">Message to inspect.</param>
    /// <returns><c>true</c> when a network error pattern matches; otherwise <c>false</c>.</returns>
    private static bool MatchesNetworkPatterns(string message)
    {
        // English patterns
        if (NetworkErrorPatterns.Any(pattern => message.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
            return true;

        // "device" can appear in non-network errors like "The device is not ready" (ERROR_NOT_READY),
        // a full disk ("No space left on device" on Unix), or a hardware "I/O device error"
        // (ERROR_IO_DEVICE); none is a network failure.
        if (message.Contains("device", StringComparison.OrdinalIgnoreCase) &&
            !message.Contains("device is not ready", StringComparison.OrdinalIgnoreCase) &&
            !message.Contains("no space left on device", StringComparison.OrdinalIgnoreCase) &&
            !MatchesDeviceIoPatterns(message))
        {
            return true;
        }

        // German
        if (message.Contains("Netzwerk", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("nicht mehr verfügbar", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // French
        if (message.Contains("réseau", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("n'est plus disponible", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Spanish — use contextual phrases to avoid matching English words like "redirect"
        if (message.Contains("la red", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("de red", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Italian
        if (message.Contains("rete", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Unix errno ENOSPC: no space left on the device.
    /// </summary>
    private const int UnixErrorNoSpace = 28;

    /// <summary>
    /// Determines if an exception is related to disk space issues.
    /// Checks HResult codes for ERROR_DISK_FULL, ERROR_HANDLE_DISK_FULL and Unix ENOSPC,
    /// as well as multilingual error messages.
    /// </summary>
    /// <param name="ex">Exception to inspect.</param>
    /// <returns><c>true</c> when the exception indicates a full disk; otherwise <c>false</c>.</returns>
    public static bool IsDiskSpaceError(Exception ex)
    {
        foreach (var current in ImageErrorClassifier.EnumerateExceptionChain(ex))
        {
            if (current is IOException ioEx)
            {
                var hResult = ioEx.HResult & 0xFFFF;
                // Full Win32 HRESULTs are unambiguous on every platform (libraries and tests
                // surface them portably). Bare low-word codes are checked only on Windows
                // because on Unix they can be unrelated errno values.
                if (ioEx.HResult is unchecked((int)0x80070070) or unchecked((int)0x80070027) ||
                    (OperatingSystem.IsWindows() && hResult is 0x70 or 0x27))
                {
                    return true; // ERROR_DISK_FULL, ERROR_HANDLE_DISK_FULL
                }

                if (!OperatingSystem.IsWindows() &&
                    (ioEx.HResult == UnixErrorNoSpace || hResult == UnixErrorNoSpace))
                {
                    return true; // ENOSPC
                }
            }

            var message = current.Message;
            if (message.Contains("Not enough space", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("not enough disk space", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("insufficient disk space", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("Disk full", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("No space left on device", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("Espace insuffisant", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("disque plein", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Win32 error code ERROR_FILE_TOO_LARGE: the file exceeds the destination
    /// filesystem's per-file limit (FAT32's 4 GB limit).
    /// </summary>
    private const int ErrorFileTooLarge = 0xDF;

    /// <summary>
    /// Unix errno EFBIG: the file exceeds the destination filesystem's size limit.
    /// </summary>
    private const int UnixErrorFileTooLarge = 27;

    /// <summary>
    /// Determines whether an exception reports that the destination filesystem
    /// cannot store a file of the requested size. Windows reports
    /// <c>ERROR_FILE_TOO_LARGE</c> (223) for FAT32's 4 GB limit; Unix reports
    /// <c>EFBIG</c>, which .NET surfaces as an <see cref="ArgumentOutOfRangeException"/>
    /// with the "file length was too large for the file system" message. The check
    /// walks inner exceptions and also recognizes the common localized/raw message text.
    /// </summary>
    /// <param name="exception">Exception to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> when the destination filesystem's file-size limit was hit; otherwise <c>false</c>.</returns>
    public static bool IsFileTooLargeError(Exception? exception)
    {
        if (exception is null) return false;

        foreach (var current in ImageErrorClassifier.EnumerateExceptionChain(exception))
        {
            if (current is IOException ioException)
            {
                var hResult = ioException.HResult & 0xFFFF;
                if (hResult == ErrorFileTooLarge) return true;

                // Unix exposes EFBIG as the raw errno in HResult.
                if (!OperatingSystem.IsWindows() && ioException.HResult == UnixErrorFileTooLarge) return true;
            }

            var message = current.Message;
            if (message.Contains("file size exceeds the limit", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("file too large", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("file length was too large", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("too large for the file system", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("value too large for defined data type", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Win32 error code ERROR_IO_DEVICE: the request could not be performed because
    /// of an I/O device error (e.g. a failing or disconnected drive).
    /// </summary>
    private const int ErrorIoDevice = 0x45D;

    /// <summary>
    /// Win32 error code ERROR_DEVICE_HARDWARE_ERROR: the request failed because of a
    /// fatal device hardware error (e.g. a failing external drive or a disconnected USB disk).
    /// </summary>
    private const int ErrorDeviceHardwareError = 0x1E3;

    /// <summary>
    /// Determines if an exception was caused by a hardware I/O failure on the source or
    /// destination device (e.g. a failing, disconnected, or power-cycling drive).
    /// Windows localizes the message, so the Win32 error code is checked first, with
    /// localized message patterns as a fallback for wrapped exceptions that lost the code.
    /// </summary>
    /// <param name="exception">Exception to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> when the exception or its inner exception was caused by a hardware I/O failure; otherwise <c>false</c>.</returns>
    public static bool IsDeviceIoError(Exception? exception)
    {
        if (exception == null) return false;

        foreach (var current in ImageErrorClassifier.EnumerateExceptionChain(exception))
        {
            if (HasDeviceIoErrorCode(current) || MatchesDeviceIoPatterns(current.Message)) return true;
        }

        return false;
    }

    /// <summary>
    /// Checks whether an exception is an <see cref="IOException" /> carrying a Win32
    /// hardware failure code (ERROR_IO_DEVICE or ERROR_DEVICE_HARDWARE_ERROR).
    /// </summary>
    /// <param name="exception">Exception to inspect.</param>
    /// <returns><c>true</c> when the exception carries a device failure code; otherwise <c>false</c>.</returns>
    private static bool HasDeviceIoErrorCode(Exception exception)
    {
        if (exception is not IOException ioException) return false;

        var hResult = ioException.HResult & 0xFFFF;
        return hResult is ErrorIoDevice or ErrorDeviceHardwareError;
    }

    /// <summary>
    /// Checks whether a message contains a localized hardware device failure pattern.
    /// </summary>
    /// <param name="message">Message to inspect.</param>
    /// <returns><c>true</c> when a device failure pattern matches; otherwise <c>false</c>.</returns>
    private static bool MatchesDeviceIoPatterns(string message)
    {
        // English, Italian, German, French and Spanish variants of the Windows message.
        // "Fatal device hardware error" (ERROR_DEVICE_HARDWARE_ERROR) and its Italian
        // translation are matched as well; other locales are covered by the error code.
        return message.Contains("I/O device error", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("fatal device hardware error", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("errore hardware del dispositivo", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("dispositivo I/O", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("E/A-Gerät", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("périphérique d'E/S", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("dispositivo de E/S", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Win32 error code ERROR_NOT_READY: the drive or device exists but is not ready
    /// (removable media is not inserted, a USB drive is disconnected or still spinning up).
    /// </summary>
    private const int ErrorNotReady = 0x15;

    /// <summary>
    /// Determines if an exception reports that the drive or device is not ready. This is
    /// an environmental condition (removable media missing, USB drive disconnected, optical
    /// drive still spinning up), not a hardware failure or an application defect.
    /// </summary>
    /// <param name="exception">Exception to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> when the exception or its inner exception reports a not-ready device; otherwise <c>false</c>.</returns>
    public static bool IsDeviceNotReadyError(Exception? exception)
    {
        if (exception == null) return false;

        foreach (var current in ImageErrorClassifier.EnumerateExceptionChain(exception))
        {
            if (HasDeviceNotReadyErrorCode(current) || MatchesDeviceNotReadyPatterns(current.Message)) return true;
        }

        return false;
    }

    /// <summary>
    /// Checks whether an exception is an <see cref="IOException" /> carrying the Win32
    /// ERROR_NOT_READY code.
    /// </summary>
    /// <param name="exception">Exception to inspect.</param>
    /// <returns><c>true</c> when the exception carries the not-ready code; otherwise <c>false</c>.</returns>
    private static bool HasDeviceNotReadyErrorCode(Exception exception)
    {
        // ERROR_NOT_READY is a Win32 code. On Unix, HResult's low word can carry an
        // errno value (for example EISDIR = 0x15), so only trust the code on Windows;
        // Unix conditions are matched by the message patterns instead.
        if (!OperatingSystem.IsWindows()) return false;

        if (exception is not IOException ioException) return false;

        var hResult = ioException.HResult & 0xFFFF;
        return hResult == ErrorNotReady;
    }

    /// <summary>
    /// Checks whether a message contains a localized "device not ready" pattern.
    /// </summary>
    /// <param name="message">Message to inspect.</param>
    /// <returns><c>true</c> when a not-ready pattern matches; otherwise <c>false</c>.</returns>
    private static bool MatchesDeviceNotReadyPatterns(string message)
    {
        // English plus the common Windows translations seen in bug reports.
        return message.Contains("device is not ready", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("drive is not ready", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Gerät ist nicht bereit", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("périphérique n'est pas prêt", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("dispositivo no está listo", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("dispositivo non è pronto", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Zařízení není připraveno", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Win32 error codes ERROR_SHARING_VIOLATION (0x20) and ERROR_LOCK_VIOLATION (0x21):
    /// the file is held open by another process (antivirus scanner, emulator, Explorer preview, ...).
    /// </summary>
    private const int ErrorSharingViolation = 0x20;

    private const int ErrorLockViolation = 0x21;

    /// <summary>
    /// Determines if an exception was caused by a file being held open by another process.
    /// Windows localizes the message, so the Win32 error code is checked first, with
    /// localized message patterns as a fallback for wrapped exceptions that lost the code.
    /// </summary>
    /// <param name="exception">Exception to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> when the exception or its inner exception indicates a file-in-use error; otherwise <c>false</c>.</returns>
    public static bool IsFileInUseError(Exception? exception)
    {
        if (exception == null) return false;

        foreach (var current in ImageErrorClassifier.EnumerateExceptionChain(exception))
        {
            if (HasFileInUseErrorCode(current) || MatchesFileInUsePatterns(current.Message)) return true;
        }

        return false;
    }

    /// <summary>
    /// Checks whether an exception is an <see cref="IOException" /> carrying a Win32
    /// sharing-violation or lock-violation code.
    /// </summary>
    /// <param name="exception">Exception to inspect.</param>
    /// <returns><c>true</c> when the exception carries a file-locked error code; otherwise <c>false</c>.</returns>
    private static bool HasFileInUseErrorCode(Exception exception)
    {
        // ERROR_SHARING_VIOLATION/ERROR_LOCK_VIOLATION are Win32 codes. On Unix the low
        // HResult word can be an errno value (for example EPIPE = 32), so only trust the
        // code on Windows; Unix conditions are matched by the message patterns instead.
        if (!OperatingSystem.IsWindows()) return false;
        if (exception is not IOException ioException) return false;

        var hResult = ioException.HResult & 0xFFFF;
        return hResult is ErrorSharingViolation or ErrorLockViolation;
    }

    /// <summary>
    /// Checks whether a message contains a localized "file in use" pattern.
    /// </summary>
    /// <param name="message">Message to inspect.</param>
    /// <returns><c>true</c> when a file-in-use pattern matches; otherwise <c>false</c>.</returns>
    private static bool MatchesFileInUsePatterns(string message)
    {
        return message.Contains("being used by another process", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("used by another process", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("in use by another process", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("utilizado por otro proceso", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("utilizzato da un altro processo", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("utilisé par un autre processus", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("von einem anderen Prozess verwendet", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines whether an exception is the wrapper thrown by
    /// <see cref="ResolveTempDirectory"/> when no writable drive could host the temp folder.
    /// </summary>
    /// <param name="exception">Exception to inspect; may be <c>null</c>.</param>
    /// <returns><c>true</c> for the temp-directory creation failure wrapper; otherwise <c>false</c>.</returns>
    internal static bool IsTempDirectoryCreationError(Exception? exception) =>
        exception is IOException &&
        exception.Message.StartsWith("Unable to create temporary files.", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Adds the standard safety buffer (10% or 200 MB, whichever is larger) to a required
    /// size, saturating at <see cref="long.MaxValue" /> so extreme sizes cannot wrap around
    /// and make an undersized drive look sufficient.
    /// </summary>
    /// <param name="requiredBytes">Base size in bytes before the safety buffer is added.</param>
    /// <returns>The required size plus the safety buffer, saturated at <see cref="long.MaxValue" />.</returns>
    internal static long AddSafetyBuffer(long requiredBytes)
    {
        var buffer = Math.Max(requiredBytes / 10, 200L * 1024 * 1024);
        return requiredBytes > long.MaxValue - buffer ? long.MaxValue : requiredBytes + buffer;
    }

    /// <summary>
    /// Resolves and creates a temporary directory path with enough disk space for the data.
    /// The free space of the filesystem that actually hosts the system temp folder is
    /// checked first, then a per-user cache folder and finally other local drives. The
    /// standard safety margin is preferred; when no location can satisfy it, a location
    /// that can still hold the data is used. Each candidate is created immediately so a
    /// location that is not writable (ACL restrictions, BitLocker-locked or read-only
    /// volumes) is skipped before the caller starts extracting into it.
    /// </summary>
    /// <param name="requiredSize">Number of bytes the temporary files will need.</param>
    /// <param name="tempSubfolder">Name of the subfolder created under the selected drive.</param>
    /// <param name="diskMonitorService">Service used to locate alternative drives with sufficient free space.</param>
    /// <returns>The full path of a new unique temporary directory, already created.</returns>
    public static string ResolveTempDirectory(long requiredSize, string tempSubfolder,
        IDiskMonitorService diskMonitorService)
    {
        var defaultTempPath = Path.GetTempPath();
        var defaultTempDriveRoot = Path.GetPathRoot(defaultTempPath);
        var requiredWithBuffer = AddSafetyBuffer(requiredSize);

        // Query the filesystem that actually hosts the temp folder. On Unix /tmp is
        // commonly a separate tmpfs with its own, much smaller capacity, so inspecting
        // Path.GetPathRoot would report the free space of "/" and approve an
        // extraction that fills the temp mount almost immediately.
        var defaultAvailable = diskMonitorService.GetAvailableFreeSpace(defaultTempPath);
        var defaultHasSafetyMargin = defaultAvailable >= requiredWithBuffer;
        var defaultHasEnoughSpace = defaultAvailable >= requiredSize;

        var candidateRoots = new List<string>();
        if (defaultHasSafetyMargin)
            candidateRoots.Add(defaultTempPath);

        Exception? lastCreationError = null;
        foreach (var root in Candidates())
        {
            var candidate = Path.Combine(root, tempSubfolder, Guid.NewGuid().ToString());
            try
            {
                Directory.CreateDirectory(candidate);
                return candidate;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                // The drive has space but cannot host the folder: try the next candidate
                // instead of failing the whole operation on a drive the user cannot write.
                lastCreationError = ex;
                Log.Debug(ex, "Could not create a temporary folder under {Root}; trying the next drive", root);
            }
        }

        if (lastCreationError != null)
        {
            throw new IOException(
                $"Unable to create temporary files. No drive with sufficient free space allows writing. {lastCreationError.Message}",
                lastCreationError);
        }

        var requiredFormatted = Formatter.FormatBytes(requiredSize);
        var requiredWithBufferFormatted = Formatter.FormatBytes(requiredWithBuffer);
        var defaultAvailableFormatted = Formatter.FormatBytes(defaultAvailable);
        throw new IOException(
            $"Not enough disk space to create temporary files. Required: {requiredFormatted} ({requiredSize:N0} bytes), " +
            $"Available: {defaultAvailableFormatted} ({defaultAvailable:N0} bytes); with the safety margin the requirement is " +
            $"{requiredWithBufferFormatted}. No other local drives have sufficient free space. Please free up disk space and try again.");

        // Alternative locations are only probed when the system temp folder is not
        // usable, so the common case does not inspect every drive.
        IEnumerable<string> Candidates()
        {
            foreach (var root in candidateRoots)
                yield return root;

            // A mount root is usually owned by root and not writable by a regular user.
            // The per-user data folder is writable and generally lives on a different
            // filesystem than the system temp mount.
            var userRoot = GetUserTempFallbackRoot(requiredWithBuffer, diskMonitorService);
            if (userRoot != null)
                yield return userRoot;

            foreach (var root in DrivesOrEmpty(
                         diskMonitorService.FindDrivesWithFreeSpace(requiredSize, defaultTempDriveRoot)))
                yield return root;

            // The safety margin is a preference, not a hard requirement. A drive that can
            // hold the uncompressed data is still usable when the full margin does not fit;
            // otherwise a conversion with enough room for its files would be rejected before
            // it even starts. A real disk-full condition during extraction is handled there.
            if (!defaultHasSafetyMargin && defaultHasEnoughSpace)
            {
                Log.Information(
                    "Using the system temp folder without the full safety margin: {Available} available, {RequiredWithBuffer} recommended",
                    Formatter.FormatBytes(defaultAvailable), Formatter.FormatBytes(requiredWithBuffer));
                yield return defaultTempPath;
            }

            var userRootWithoutMargin = GetUserTempFallbackRoot(requiredSize, diskMonitorService);
            if (userRootWithoutMargin != null)
                yield return userRootWithoutMargin;

            foreach (var root in DrivesOrEmpty(
                         diskMonitorService.FindDrivesWithAtLeastFreeSpace(requiredSize, defaultTempDriveRoot)))
                yield return root;
        }
    }

    /// <summary>
    /// Returns the supplied drive list, treating a null result as an empty list so an
    /// unavailable drive search behaves like a search that found no suitable drive.
    /// </summary>
    /// <param name="drives">Drive list returned by the disk monitor.</param>
    /// <returns>The same list, or an empty list when it is <c>null</c>.</returns>
    private static IReadOnlyList<string> DrivesOrEmpty(IReadOnlyList<string>? drives) => drives ?? [];

    /// <summary>
    /// Returns a per-user folder that can host temporary files when the system temp
    /// filesystem is full, creating it when the user profile has enough space.
    /// </summary>
    /// <param name="requiredBytes">Minimum free space in bytes the user profile must have.</param>
    /// <param name="diskMonitorService">Service used to query the free space of the user profile.</param>
    /// <returns>The fallback folder, or <c>null</c> when it cannot be used.</returns>
    private static string? GetUserTempFallbackRoot(long requiredBytes,
        IDiskMonitorService diskMonitorService)
    {
        try
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localAppData)) return null;

            // Check the user profile instead of the (possibly not yet created) data
            // folder: on Unix statfs needs an existing path and both live on the same
            // filesystem.
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(userProfile)) return null;
            if (diskMonitorService.GetAvailableFreeSpace(userProfile) < requiredBytes) return null;

            var root = Path.Combine(localAppData, "XISOStudio");
            Directory.CreateDirectory(root);
            return root;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Debug(ex, "Could not prepare a per-user fallback temp folder");
            return null;
        }
    }

    /// <summary>
    /// Returns true when <paramref name="name"/> is a safe single path component: not empty,
    /// not relative (<c>.</c>/<c>..</c>), free of separators, invalid Windows filename
    /// characters and control characters, without trailing dots/spaces, and not a reserved
    /// Windows device name.
    /// </summary>
    /// <param name="name">File or directory name to validate.</param>
    /// <returns><c>true</c> when the name is safe to combine into a destination path.</returns>
    internal static bool IsSafeFileNameComponent(string? name)
    {
        if (string.IsNullOrEmpty(name) || name is "." or "..") return false;
        if (name.EndsWith('.') || name.EndsWith(' ')) return false;

        foreach (var character in name)
        {
            if (char.IsControl(character) ||
                character is '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*')
            {
                return false;
            }
        }

        return !IsReservedDeviceName(name);
    }

    /// <summary>
    /// Checks whether a name stem matches a reserved Windows device name.
    /// </summary>
    /// <param name="name">File name to check.</param>
    /// <returns><c>true</c> when the name is a reserved device name.</returns>
    private static bool IsReservedDeviceName(string name)
    {
        // Win32 strips trailing dots and spaces before resolving a name, so "CON " and
        // "NUL." still open the device.
        var trimmed = name.TrimEnd('.', ' ');
        var dot = trimmed.IndexOf('.');
        var stem = dot < 0 ? trimmed : trimmed[..dot];
        if (stem.Equals("CON", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("PRN", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("AUX", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("NUL", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("CONIN$", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("CONOUT$", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("CLOCK$", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return stem.Length == 4
               && (stem.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
                   || stem.StartsWith("LPT", StringComparison.OrdinalIgnoreCase))
               && stem[3] is >= '1' and <= '9';
    }

    /// <summary>
    /// Deletes an existing output file so it can be rewritten, retrying briefly while another
    /// process holds it (antivirus scanner, emulator, Explorer preview). Locked and
    /// environmental failures are logged at Information so they do not generate automatic bug
    /// reports; unexpected failures stay at Warning. Never throws for a failed deletion.
    /// </summary>
    /// <param name="filePath">Full path of the file to delete.</param>
    /// <param name="logger">Logger that receives the outcome.</param>
    /// <param name="token">Token used to cancel the retry delays.</param>
    /// <returns><c>true</c> when the file was deleted; otherwise <c>false</c>.</returns>
    internal static async Task<bool> TryDeleteExistingFileWithRetryAsync(string filePath, ILogger logger,
        CancellationToken token)
    {
        const int maxAttempts = 3;
        var fileName = Path.GetFileName(filePath);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                File.Delete(filePath);
                return true;
            }
            catch (IOException ex) when (IsFileInUseError(ex) && attempt < maxAttempts)
            {
                var delayMs = 250 * attempt;
                logger.Information(
                    "The existing output file '{FileName}' is in use by another process. Retrying in {DelayMs}ms... (attempt {Attempt}/{MaxAttempts})",
                    fileName, delayMs, attempt, maxAttempts);
                await Task.Delay(delayMs, token);
            }
            catch (Exception ex) when (IsFileInUseError(ex))
            {
                logger.Information(
                    "The existing output file '{FileName}' is in use by another process (for example an emulator, antivirus scanner, or Explorer preview). " +
                    "Close the application using the file and run the conversion again.", fileName);
                return false;
            }
            catch (Exception ex) when (IsDiskSpaceError(ex) || IsDeviceIoError(ex) || IsDeviceNotReadyError(ex) ||
                                       IsNetworkError(ex) ||
                                       ex is UnauthorizedAccessException or DirectoryNotFoundException
                                           or PathTooLongException or NotSupportedException or ArgumentException)
            {
                logger.Information(ex,
                    "Could not delete the existing output file '{FileName}' due to an environmental error", fileName);
                return false;
            }
            catch (Exception ex)
            {
                logger.Warning(ex, "Could not delete the existing output file '{FileName}'", fileName);
                return false;
            }
        }

        return false;
    }
}