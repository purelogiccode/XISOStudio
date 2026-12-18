using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Serilog;

namespace XISOStudio.Services;

/// <summary>
/// Detached helper entry point that waits for the running application to exit, applies a staged
/// update and relaunches the updated application. Invoked as <c>XISOStudio --apply-update manifest.json</c>.
/// </summary>
internal static class UpdateApplier
{
    /// <summary>Command-line switch that starts the updater helper instead of the UI.</summary>
    internal const string UpdateArgument = "--apply-update";

    private const int ParentExitTimeoutMilliseconds = 120_000;

    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Returns the manifest path when the process was started in update-helper mode.
    /// </summary>
    /// <param name="args">Process command-line arguments.</param>
    /// <param name="manifestPath">Receives the manifest path on success.</param>
    /// <returns><c>true</c> when the arguments request update-helper mode.</returns>
    internal static bool TryGetManifestPath(string[] args, out string manifestPath)
    {
        manifestPath = string.Empty;
        if (args.Length != 2 ||
            !string.Equals(args[0], UpdateArgument, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(args[1]))
        {
            return false;
        }

        manifestPath = args[1];
        return true;
    }

    /// <summary>
    /// Runs the update helper for the given manifest and returns a process exit code.
    /// </summary>
    /// <param name="manifestPath">Path of the staged update manifest.</param>
    /// <returns><c>0</c> when the update was applied and the new application launched; otherwise non-zero.</returns>
    internal static int Run(string manifestPath)
    {
        try
        {
            var manifest = LoadManifest(manifestPath);
            if (manifest.ParentProcessId > 0 &&
                !WaitForProcessExit(manifest.ParentProcessId, ParentExitTimeoutMilliseconds))
            {
                Log.Information("The application did not exit within the update helper timeout; update canceled.");
                return 2;
            }

            Apply(manifest, static startInfo => Process.Start(startInfo));
            return 0;
        }
        catch (Exception ex) when (IsExpectedHelperError(ex))
        {
            Log.Information(ex, "Automatic update helper could not apply the update.");
            return 1;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Automatic update helper failed unexpectedly.");
            return 1;
        }
    }

    /// <summary>
    /// Waits for the application process to exit so its files are no longer in use.
    /// </summary>
    /// <param name="processId">Process identifier from the manifest.</param>
    /// <param name="timeoutMilliseconds">Maximum wait time in milliseconds.</param>
    /// <returns><c>true</c> when the process exited or is already gone.</returns>
    internal static bool WaitForProcessExit(int processId, int timeoutMilliseconds)
    {
        if (processId <= 0) return true;

        try
        {
            using var process = Process.GetProcessById(processId);
            return process.WaitForExit(timeoutMilliseconds);
        }
        catch (ArgumentException)
        {
            // The process already exited.
            return true;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
        catch (Win32Exception ex)
        {
            Log.Information(ex, "Could not wait for process {ProcessId} before updating.", processId);
            return false;
        }
    }

    /// <summary>
    /// Applies a staged update manifest and launches the updated application.
    /// </summary>
    /// <param name="manifest">Update instructions.</param>
    /// <param name="startProcess">Delegate used to launch processes (injectable for tests).</param>
    internal static void Apply(UpdateManifest manifest, Func<ProcessStartInfo, Process?> startProcess)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(startProcess);

        switch (manifest.Kind)
        {
            case UpdatePackageKind.WindowsPortableZip:
            case UpdatePackageKind.LinuxTarGz:
                ReplaceDirectoryContents(manifest.PayloadPath, manifest.TargetPath, manifest.ExecutablePath);
                LaunchExecutable(manifest.ExecutablePath, startProcess);
                break;

            case UpdatePackageKind.WindowsMsi:
                ApplyWindowsMsi(manifest, startProcess);
                break;

            case UpdatePackageKind.LinuxAppImage:
                ApplyLinuxAppImage(manifest, startProcess);
                break;

            case UpdatePackageKind.MacOsDmg:
                ApplyMacOsDmg(manifest, startProcess);
                break;

            default:
                throw new InvalidDataException($"Unsupported update package kind: {manifest.Kind}.");
        }
    }

    /// <summary>Reads and validates an update manifest from disk.</summary>
    /// <param name="manifestPath">Path of the JSON manifest.</param>
    /// <returns>The deserialized manifest.</returns>
    internal static UpdateManifest LoadManifest(string manifestPath)
    {
        if (string.IsNullOrWhiteSpace(manifestPath) || !File.Exists(manifestPath))
        {
            throw new FileNotFoundException("The update manifest was not found.", manifestPath);
        }

        var manifest = JsonSerializer.Deserialize<UpdateManifest>(File.ReadAllText(manifestPath),
            ManifestJsonOptions);
        if (manifest is null)
        {
            throw new InvalidDataException("The update manifest is empty or invalid.");
        }

        if (string.IsNullOrWhiteSpace(manifest.PayloadPath) ||
            string.IsNullOrWhiteSpace(manifest.TargetPath) ||
            string.IsNullOrWhiteSpace(manifest.ExecutablePath))
        {
            throw new InvalidDataException("The update manifest is missing required paths.");
        }

        return manifest;
    }

    /// <summary>Replaces an application folder with the staged payload directory.</summary>
    /// <param name="payloadDirectory">Staged files to copy.</param>
    /// <param name="targetDirectory">Application folder to update.</param>
    /// <param name="executablePath">Main executable that must end up runnable.</param>
    private static void ReplaceDirectoryContents(string payloadDirectory, string targetDirectory,
        string executablePath)
    {
        if (!Directory.Exists(payloadDirectory))
        {
            throw new DirectoryNotFoundException($"Update payload not found: {payloadDirectory}");
        }

        Directory.CreateDirectory(targetDirectory);
        var targetRoot = Path.GetFullPath(targetDirectory);
        var comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        foreach (var sourceDirectory in Directory.EnumerateDirectories(payloadDirectory, "*",
                     SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(payloadDirectory, sourceDirectory);
            var destination = EnsureInsideRoot(targetRoot, Path.Combine(targetRoot, relative), comparison);
            Directory.CreateDirectory(destination);
        }

        foreach (var sourceFile in Directory.EnumerateFiles(payloadDirectory, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(payloadDirectory, sourceFile);
            var destination = EnsureInsideRoot(targetRoot, Path.Combine(targetRoot, relative), comparison);
            var parent = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            CopyFileReplacing(sourceFile, destination);
        }

        if (!OperatingSystem.IsWindows())
        {
            if (File.Exists(executablePath)) MakeExecutable(executablePath);
            foreach (var helper in Directory.EnumerateFiles(targetDirectory, "7zz_*",
                         SearchOption.TopDirectoryOnly))
            {
                MakeExecutable(helper);
            }
        }
    }

    /// <summary>Ensures a candidate path stays inside the target application folder.</summary>
    /// <param name="root">Full target root without trailing separator normalization.</param>
    /// <param name="candidate">Candidate path.</param>
    /// <param name="comparison">Path comparison for the host filesystem.</param>
    /// <returns>The full candidate path.</returns>
    private static string EnsureInsideRoot(string root, string candidate, StringComparison comparison)
    {
        var fullRoot = Path.GetFullPath(root);
        var rootWithSeparator = fullRoot.EndsWith(Path.DirectorySeparatorChar)
            ? fullRoot
            : fullRoot + Path.DirectorySeparatorChar;
        var fullCandidate = Path.GetFullPath(candidate);
        if (!fullCandidate.StartsWith(rootWithSeparator, comparison))
        {
            throw new InvalidDataException("The update payload path escapes the application folder.");
        }

        return fullCandidate;
    }

    /// <summary>Copies a file via a temporary sibling and replaces the destination atomically.</summary>
    /// <param name="sourceFile">File to copy.</param>
    /// <param name="destinationFile">Destination path.</param>
    private static void CopyFileReplacing(string sourceFile, string destinationFile)
    {
        var directory = Path.GetDirectoryName(destinationFile) ??
                        throw new InvalidDataException($"Destination has no directory: {destinationFile}");
        var tempPath = Path.Combine(directory,
            $".{Path.GetFileName(destinationFile)}.updating-{Guid.NewGuid():N}");
        try
        {
            File.Copy(sourceFile, tempPath, overwrite: false);
            if (!OperatingSystem.IsWindows())
            {
                try
                {
                    File.SetUnixFileMode(tempPath, File.GetUnixFileMode(sourceFile));
                }
                catch (Exception ex) when (ex is PlatformNotSupportedException or IOException
                                               or UnauthorizedAccessException)
                {
                    // Mode preservation is best-effort; executable files are fixed up afterwards.
                }
            }

            File.Move(tempPath, destinationFile, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Leave the temporary file for startup cleanup; report the original failure.
            }

            throw;
        }
    }

    /// <summary>Applies an MSI package through Windows Installer with elevation.</summary>
    /// <param name="manifest">Update manifest.</param>
    /// <param name="startProcess">Process launch delegate.</param>
    private static void ApplyWindowsMsi(UpdateManifest manifest,
        Func<ProcessStartInfo, Process?> startProcess)
    {
        if (!File.Exists(manifest.PayloadPath))
        {
            throw new FileNotFoundException("The downloaded MSI package was not found.", manifest.PayloadPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "msiexec.exe",
            UseShellExecute = true,
            Verb = "runas",
            Arguments = $"/i \"{manifest.PayloadPath}\" /passive /norestart"
        };

        var installed = false;
        try
        {
            using var process = startProcess(startInfo);
            if (process is not null)
            {
                process.WaitForExit();
                installed = process.ExitCode is 0 or 3010 or 1641;
            }
        }
        catch (Win32Exception ex)
        {
            // UAC cancellation or a missing installer is environmental: relaunch the old app.
            Log.Information(ex, "Windows Installer could not be started.");
        }

        if (File.Exists(manifest.ExecutablePath))
        {
            LaunchExecutable(manifest.ExecutablePath, startProcess);
        }
        else if (!installed)
        {
            throw new InvalidOperationException("The update installer did not complete and no application was found.");
        }
    }

    /// <summary>Replaces the running AppImage atomically and relaunches it.</summary>
    /// <param name="manifest">Update manifest.</param>
    /// <param name="startProcess">Process launch delegate.</param>
    private static void ApplyLinuxAppImage(UpdateManifest manifest,
        Func<ProcessStartInfo, Process?> startProcess)
    {
        if (!File.Exists(manifest.PayloadPath))
        {
            throw new FileNotFoundException("The staged AppImage was not found.", manifest.PayloadPath);
        }

        var directory = Path.GetDirectoryName(manifest.TargetPath);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"AppImage folder not found: {directory}");
        }

        File.Move(manifest.PayloadPath, manifest.TargetPath, overwrite: true);
        MakeExecutable(manifest.TargetPath);
        LaunchExecutable(manifest.ExecutablePath, startProcess);
    }

    /// <summary>Mounts a DMG, replaces the app bundle with its copy, detaches and relaunches.</summary>
    /// <param name="manifest">Update manifest.</param>
    /// <param name="startProcess">Process launch delegate.</param>
    private static void ApplyMacOsDmg(UpdateManifest manifest,
        Func<ProcessStartInfo, Process?> startProcess)
    {
        if (!OperatingSystem.IsMacOS())
        {
            throw new PlatformNotSupportedException("macOS DMG updates can only be applied on macOS.");
        }

        if (!File.Exists(manifest.PayloadPath))
        {
            throw new FileNotFoundException("The downloaded DMG was not found.", manifest.PayloadPath);
        }

        var mountDirectory = Path.Combine(Path.GetTempPath(),
            $"XISOStudioUpdateMount-{Guid.NewGuid():N}");
        Directory.CreateDirectory(mountDirectory);
        try
        {
            var attach = RunCommand("/usr/bin/hdiutil",
                ["attach", "-nobrowse", "-readonly", "-mountpoint", mountDirectory, manifest.PayloadPath],
                60_000);
            if (attach.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Could not mount the update DMG: {attach.StandardError.Trim()}");
            }

            var newApp = Directory.EnumerateDirectories(mountDirectory, "*.app",
                    SearchOption.TopDirectoryOnly)
                .FirstOrDefault(static path => Path.GetFileName(path)
                    .Equals("XISO Studio.app", StringComparison.OrdinalIgnoreCase))
                ?? Directory.EnumerateDirectories(mountDirectory, "*.app", SearchOption.TopDirectoryOnly)
                    .FirstOrDefault();
            if (newApp is null)
            {
                throw new InvalidDataException("The update DMG does not contain XISO Studio.app.");
            }

            var target = manifest.TargetPath;
            var parent = Path.GetDirectoryName(target);
            if (string.IsNullOrEmpty(parent) || !Directory.Exists(parent))
            {
                throw new DirectoryNotFoundException($"Application folder not found: {parent}");
            }

            var backup = $"{target}.old-{Guid.NewGuid():N}";
            var movedOldApplication = false;
            try
            {
                if (Directory.Exists(target))
                {
                    Directory.Move(target, backup);
                    movedOldApplication = true;
                }

                var copy = RunCommand("/usr/bin/ditto", [newApp, target], 120_000);
                if (copy.ExitCode != 0)
                {
                    TryDeleteDirectory(target);
                    if (movedOldApplication && Directory.Exists(backup)) Directory.Move(backup, target);
                    throw new InvalidOperationException(
                        $"Could not install the updated app bundle: {copy.StandardError.Trim()}");
                }

                if (movedOldApplication) TryDeleteDirectory(backup);
            }
            catch
            {
                if (movedOldApplication && !Directory.Exists(target) && Directory.Exists(backup))
                {
                    Directory.Move(backup, target);
                }

                throw;
            }
        }
        finally
        {
            try
            {
                RunCommand("/usr/bin/hdiutil", ["detach", mountDirectory, "-force"], 60_000);
            }
            catch (Exception ex) when (IsExpectedHelperError(ex))
            {
                Log.Information(ex, "Could not detach the update DMG mount.");
            }

            TryDeleteDirectory(mountDirectory);
        }

        LaunchMacApp(manifest.ExecutablePath, startProcess);
    }

    /// <summary>Launches the updated executable directly.</summary>
    /// <param name="executablePath">Executable to start.</param>
    /// <param name="startProcess">Process launch delegate.</param>
    private static void LaunchExecutable(string executablePath, Func<ProcessStartInfo, Process?> startProcess)
    {
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException("The updated application executable was not found.", executablePath);
        }

        if (!OperatingSystem.IsWindows()) MakeExecutable(executablePath);

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(executablePath) ?? string.Empty
        };
        using var process = startProcess(startInfo);
    }

    /// <summary>Launches a macOS app bundle through LaunchServices.</summary>
    /// <param name="appBundlePath">App bundle path.</param>
    /// <param name="startProcess">Process launch delegate.</param>
    private static void LaunchMacApp(string appBundlePath, Func<ProcessStartInfo, Process?> startProcess)
    {
        if (!Directory.Exists(appBundlePath))
        {
            throw new DirectoryNotFoundException($"The updated application bundle was not found: {appBundlePath}");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "/usr/bin/open",
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("-na");
        startInfo.ArgumentList.Add(appBundlePath);
        using var process = startProcess(startInfo);
    }

    /// <summary>Runs a system command and captures its exit code and output.</summary>
    /// <param name="fileName">Executable to start.</param>
    /// <param name="arguments">Arguments passed to the executable.</param>
    /// <param name="timeoutMilliseconds">Maximum run time in milliseconds.</param>
    /// <returns>Exit code, standard output and standard error.</returns>
    private static (int ExitCode, string StandardOutput, string StandardError) RunCommand(string fileName,
        IReadOnlyList<string> arguments, int timeoutMilliseconds)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException($"Could not start '{fileName}'.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeoutMilliseconds))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
                // The process is already gone or cannot be killed; report the timeout below.
            }

            throw new TimeoutException($"'{fileName}' did not finish within {timeoutMilliseconds} ms.");
        }

        process.WaitForExit();
        return (process.ExitCode, stdoutTask.GetAwaiter().GetResult(), stderrTask.GetAwaiter().GetResult());
    }

    /// <summary>Deletes a directory, ignoring failures because cleanup is best-effort.</summary>
    /// <param name="directory">Directory to delete.</param>
    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Debug(ex, "Could not delete update directory '{Directory}'", directory);
        }
    }

    /// <summary>Marks a file executable on Unix hosts.</summary>
    /// <param name="path">File to update.</param>
    private static void MakeExecutable(string path)
    {
        if (OperatingSystem.IsWindows()) return;

        try
        {
            var mode = File.GetUnixFileMode(path);
            mode |= UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
            File.SetUnixFileMode(path, mode);
        }
        catch (Exception ex) when (ex is PlatformNotSupportedException or IOException
                                       or UnauthorizedAccessException)
        {
            Log.Information(ex, "Could not mark '{Path}' executable.", path);
        }
    }

    /// <summary>Classifies helper failures that are expected environmental conditions.</summary>
    /// <param name="exception">Exception to inspect.</param>
    /// <returns><c>true</c> when the failure should be logged at Information.</returns>
    private static bool IsExpectedHelperError(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException or InvalidDataException or
            InvalidOperationException or Win32Exception or TimeoutException or NotSupportedException or
            JsonException or ArgumentException;
    }
}
