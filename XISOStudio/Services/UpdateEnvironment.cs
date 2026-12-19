using System.Runtime.InteropServices;

namespace XISOStudio.Services;

/// <summary>
/// Describes the running application's platform, architecture and installation layout.
/// Keeping this snapshot injectable makes update package selection unit-testable on any host.
/// </summary>
internal sealed class UpdateEnvironment
{
    /// <summary>Gets the operating system family.</summary>
    public UpdatePlatform Platform { get; init; }

    /// <summary>Gets the process architecture.</summary>
    public Architecture Architecture { get; init; }

    /// <summary>Gets the full path of the running application executable.</summary>
    public string ProcessPath { get; init; } = string.Empty;

    /// <summary>Gets the folder containing the running application executable.</summary>
    public string AppDirectory { get; init; } = string.Empty;

    /// <summary>Gets the path of the running Linux AppImage, when started from one.</summary>
    public string? AppImagePath { get; init; }

    /// <summary>Gets the path of the enclosing macOS <c>.app</c> bundle, when running from one.</summary>
    public string? MacAppBundlePath { get; init; }

    /// <summary>Gets a value indicating whether files can be created in the application directory.</summary>
    public bool IsAppDirectoryWritable { get; init; }

    /// <summary>Gets a value indicating whether files can be created beside the AppImage.</summary>
    public bool IsAppImageDirectoryWritable { get; init; }

    /// <summary>Gets a value indicating whether the folder containing the macOS app bundle is writable.</summary>
    public bool IsMacAppBundleParentWritable { get; init; }

    /// <summary>Gets the current process identifier that the update helper must wait for.</summary>
    public int ParentProcessId { get; init; } = Environment.ProcessId;

    /// <summary>
    /// Gets a value indicating whether the application is running from a single-file publish
    /// whose executable can be copied and launched independently as the update helper.
    /// </summary>
    public bool IsSingleFileInstall { get; init; } = true;

    /// <summary>Reads the current platform, architecture and installation layout.</summary>
    /// <returns>A snapshot of the running environment.</returns>
    public static UpdateEnvironment Detect()
    {
        var platform = OperatingSystem.IsWindows()
            ? UpdatePlatform.Windows
            : OperatingSystem.IsMacOS()
                ? UpdatePlatform.MacOs
                : UpdatePlatform.Linux;

        var processPath = Environment.ProcessPath ?? string.Empty;
        // TrimEndingDirectorySeparator preserves a filesystem root ("C:\" or "/"), while
        // TrimEnd would turn it into a drive-relative path or an empty string.
        var appDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory));

        string? appImagePath = null;
        if (platform == UpdatePlatform.Linux)
        {
            var envAppImage = Environment.GetEnvironmentVariable("APPIMAGE");
            if (!string.IsNullOrWhiteSpace(envAppImage) && File.Exists(envAppImage))
            {
                appImagePath = ResolveAppImageTarget(envAppImage);
            }
        }

        var macAppBundlePath = platform == UpdatePlatform.MacOs
            ? FindMacAppBundle(processPath)
            : null;

        return new UpdateEnvironment
        {
            Platform = platform,
            Architecture = RuntimeInformation.ProcessArchitecture,
            ProcessPath = processPath,
            AppDirectory = appDirectory,
            AppImagePath = appImagePath,
            MacAppBundlePath = macAppBundlePath,
            IsAppDirectoryWritable = IsDirectoryWritable(appDirectory),
            IsAppImageDirectoryWritable =
                appImagePath != null && IsDirectoryWritable(Path.GetDirectoryName(appImagePath)!),
            IsMacAppBundleParentWritable =
                macAppBundlePath != null && IsDirectoryWritable(Path.GetDirectoryName(macAppBundlePath)!),
            ParentProcessId = Environment.ProcessId,
            IsSingleFileInstall = IsSingleFileBundle()
        };
    }

    /// <summary>
    /// Detects a single-file publish: bundled assemblies report an empty <c>Location</c>,
    /// while normal builds point at the managed DLL next to the apphost.
    /// </summary>
    /// <returns><c>true</c> when the application is running from a single-file bundle.</returns>
    private static bool IsSingleFileBundle()
    {
#pragma warning disable IL3000 // Assembly.Location is intentionally used to detect single-file bundles.
        return string.IsNullOrEmpty(typeof(UpdateEnvironment).Assembly.Location);
#pragma warning restore IL3000
    }

    /// <summary>
    /// Resolves an AppImage path to its final symlink target so updating a symlinked AppImage
    /// replaces the real file instead of replacing the symlink itself.
    /// </summary>
    /// <param name="appImagePath">Path from the <c>APPIMAGE</c> environment variable.</param>
    /// <returns>The resolved path, or the full input path when it is not a symlink.</returns>
    internal static string ResolveAppImageTarget(string appImagePath)
    {
        var fullPath = Path.GetFullPath(appImagePath);
        try
        {
            var info = new FileInfo(fullPath);
            var target = info.ResolveLinkTarget(returnFinalTarget: true);
            return target?.FullName ?? fullPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or ArgumentException or NotSupportedException)
        {
            return fullPath;
        }
    }

    /// <summary>
    /// Returns true when the process executable is the published XISO Studio apphost, which can
    /// be copied and launched as the detached update helper.
    /// </summary>
    /// <param name="processPath">Full path of the running process executable.</param>
    /// <returns><c>true</c> when the process is the XISOStudio apphost.</returns>
    internal static bool IsAppHostProcess(string processPath)
    {
        if (string.IsNullOrWhiteSpace(processPath)) return false;
        var fileName = Path.GetFileName(processPath);
        return fileName.Equals("XISOStudio", StringComparison.OrdinalIgnoreCase) ||
               fileName.Equals("XISOStudio.exe", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Walks up from the running executable to locate the enclosing macOS <c>.app</c> bundle.
    /// </summary>
    /// <param name="processPath">Full path of the running process executable.</param>
    /// <returns>The bundle directory, or <c>null</c> when the process is not inside an app bundle.</returns>
    internal static string? FindMacAppBundle(string processPath)
    {
        if (string.IsNullOrWhiteSpace(processPath)) return null;

        var current = Path.GetDirectoryName(Path.GetFullPath(processPath));
        while (!string.IsNullOrEmpty(current))
        {
            if (current.EndsWith(".app", StringComparison.OrdinalIgnoreCase) && Directory.Exists(current))
            {
                return current;
            }

            var parent = Path.GetDirectoryName(current);
            if (string.Equals(parent, current, StringComparison.Ordinal)) break;
            current = parent;
        }

        return null;
    }

    /// <summary>Tests write access by creating and deleting a small probe file.</summary>
    /// <param name="directory">Directory to probe.</param>
    /// <returns><c>true</c> when the directory exists and accepts a new file.</returns>
    private static bool IsDirectoryWritable(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return false;

        var probePath = Path.Combine(directory, $".xisostudio-write-test-{Guid.NewGuid():N}");
        try
        {
            using (new FileStream(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                // Creating the file is enough to prove write access.
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
        finally
        {
            try
            {
                if (File.Exists(probePath)) File.Delete(probePath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A leftover probe is harmless; update setup will fail cleanly if the folder is read-only.
            }
        }
    }
}
