using System.Buffers;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Serilog;
using XISOStudio.Interfaces;
using XISOStudio.Models;

namespace XISOStudio.Services;

/// <summary>
/// Downloads, verifies and stages application updates and launches the detached helper that
/// applies them after the current process exits.
/// </summary>
public sealed class UpdateService : IUpdateService
{
    private const string ChecksumsAssetName = "SHA256SUMS.txt";
    private const string UpdateManifestFileName = "update.json";
    private const int DownloadBufferSize = 81_920;
    private const long ProgressReportIntervalBytes = 1_048_576;
    private const long MaxChecksumFileBytes = 1_048_576;

    /// <summary>How long a network send or read may stall without making progress.</summary>
    private static readonly TimeSpan NetworkIdleTimeout = TimeSpan.FromSeconds(60);

    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger _logger;
    private readonly UpdateEnvironment _environment;
    private readonly Func<ProcessStartInfo, Process?> _startProcess;
    private readonly string _updatesRoot;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateService"/> class for the running
    /// platform and installation layout.
    /// </summary>
    /// <param name="httpClient">HTTP client used to download update packages and checksums.</param>
    /// <param name="logger">Logger used for diagnostics.</param>
    public UpdateService(HttpClient httpClient, ILogger logger)
        : this(httpClient, logger, UpdateEnvironment.Detect(), static startInfo => Process.Start(startInfo),
            GetDefaultUpdatesRoot())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateService"/> class with an explicit
    /// environment, process starter and cache root so tests can simulate platforms without
    /// touching the host installation.
    /// </summary>
    /// <param name="httpClient">HTTP client used to download update packages and checksums.</param>
    /// <param name="logger">Logger used for diagnostics.</param>
    /// <param name="environment">Platform and installation snapshot.</param>
    /// <param name="startProcess">Delegate used to launch the update helper process.</param>
    /// <param name="updatesRoot">Folder that receives staged update working directories.</param>
    internal UpdateService(HttpClient httpClient, ILogger logger, UpdateEnvironment environment,
        Func<ProcessStartInfo, Process?> startProcess, string updatesRoot)
    {
        _httpClient = httpClient;
        _logger = logger.ForContext<UpdateService>();
        _environment = environment;
        _startProcess = startProcess;
        _updatesRoot = updatesRoot;
    }

    /// <summary>Gets the folder used to stage downloaded updates.</summary>
    internal string UpdatesRoot => _updatesRoot;

    /// <inheritdoc/>
    public bool CanAutoUpdate(AvailableUpdate update, out string? reason)
    {
        var plan = CreateInstallPlan(update, out reason);
        return plan is not null;
    }

    /// <inheritdoc/>
    public async Task DownloadAndLaunchInstallerAsync(AvailableUpdate update,
        IProgress<UpdateProgress>? progress, CancellationToken cancellationToken)
    {
        var plan = CreateInstallPlan(update, out var reason);
        if (plan is null)
        {
            throw new UpdateException(reason ?? "Automatic updates are not available for this installation.");
        }

        PreparedUpdate? prepared = null;
        try
        {
            prepared = await PrepareUpdateAsync(plan, progress, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            StartInstaller(prepared);
        }
        catch
        {
            if (prepared is not null)
            {
                CleanupFailedPreparation(prepared.UpdateDirectory, prepared.StagedAppImagePath);
            }

            throw;
        }
    }

    /// <summary>
    /// Selects the release asset and installation strategy for the current environment.
    /// </summary>
    /// <param name="update">Available update to inspect.</param>
    /// <param name="reason">Reason automatic updating is unsupported, or <c>null</c> when a plan exists.</param>
    /// <returns>The selected installation plan, or <c>null</c> when automatic updating is not available.</returns>
    internal UpdateInstallPlan? CreateInstallPlan(AvailableUpdate update, out string? reason)
    {
        reason = null;
        if (!_environment.IsSingleFileInstall || !UpdateEnvironment.IsAppHostProcess(_environment.ProcessPath))
        {
            reason = "Automatic updates are available only for published XISO Studio builds.";
            return null;
        }

        var checksumsAsset = FindTrustedAsset(update.Assets, ChecksumsAssetName);
        if (checksumsAsset is null)
        {
            reason = "The release does not publish a trusted SHA256SUMS.txt checksum file.";
            return null;
        }

        if (!TryGetRid(_environment.Platform, _environment.Architecture, out var rid))
        {
            reason = "Automatic updates are not available for this platform and architecture.";
            return null;
        }

        var version = SanitizeVersion(update.Version);
        if (version.Length == 0)
        {
            reason = "The release version is not valid.";
            return null;
        }

        return _environment.Platform switch
        {
            UpdatePlatform.Windows => CreateWindowsPlan(update, version, rid, checksumsAsset, out reason),
            UpdatePlatform.Linux => CreateLinuxPlan(update, version, rid, checksumsAsset, out reason),
            UpdatePlatform.MacOs => CreateMacPlan(update, version, rid, checksumsAsset, out reason),
            _ => Unsupported(out reason)
        };
    }

    /// <summary>
    /// Downloads the checksum file and package, verifies SHA-256 and size, extracts or stages the
    /// payload and copies the running executable as the detached updater helper.
    /// </summary>
    /// <param name="plan">Selected installation plan.</param>
    /// <param name="progress">Optional progress receiver.</param>
    /// <param name="cancellationToken">Token that cancels download and preparation.</param>
    /// <returns>The staged update ready for <see cref="StartInstaller"/>.</returns>
    internal async Task<PreparedUpdate> PrepareUpdateAsync(UpdateInstallPlan plan,
        IProgress<UpdateProgress>? progress, CancellationToken cancellationToken)
    {
        var workDirectory = Path.Combine(_updatesRoot,
            $"v{plan.Version}-{Guid.NewGuid():N}");
        string? appImageNewPath = null;

        try
        {
            Directory.CreateDirectory(workDirectory);
            await CleanupOldUpdateDirectoriesAsync(cancellationToken).ConfigureAwait(false);

            progress?.Report(new UpdateProgress($"Reading checksums for XISO Studio {plan.Version}..."));

            var checksumText = await DownloadStringAsync(plan.ChecksumsAsset, cancellationToken)
                .ConfigureAwait(false);
            var checksumMap = ParseChecksums(checksumText);
            if (!checksumMap.TryGetValue(plan.PackageAsset.Name!, out var expectedHash))
            {
                throw new UpdateException(
                    $"The release checksum file does not contain an entry for '{plan.PackageAsset.Name}'.");
            }

            var packageDirectory = Path.Combine(workDirectory, "package");
            Directory.CreateDirectory(packageDirectory);
            var packagePath = Path.Combine(packageDirectory, Path.GetFileName(plan.PackageAsset.Name!));

            progress?.Report(new UpdateProgress($"Downloading XISO Studio {plan.Version}...", 0,
                plan.PackageAsset.Size > 0 ? plan.PackageAsset.Size : null));
            await DownloadFileAsync(plan.PackageAsset, packagePath, expectedHash, plan.Version, progress,
                cancellationToken).ConfigureAwait(false);

            progress?.Report(new UpdateProgress($"Preparing XISO Studio {plan.Version}...",
                plan.PackageAsset.Size, plan.PackageAsset.Size > 0 ? plan.PackageAsset.Size : null));

            cancellationToken.ThrowIfCancellationRequested();
            string payloadPath;
            if (plan.Kind == UpdatePackageKind.LinuxAppImage)
            {
                appImageNewPath = GetAppImageStagingPath(plan.TargetPath);
                StageAppImage(packagePath, appImageNewPath);
                payloadPath = appImageNewPath;
            }
            else
            {
                payloadPath = plan.Kind switch
                {
                    UpdatePackageKind.WindowsPortableZip => StageWindowsZip(packagePath, workDirectory,
                        cancellationToken),
                    UpdatePackageKind.WindowsMsi => packagePath,
                    UpdatePackageKind.LinuxTarGz => StageLinuxTarGz(packagePath, workDirectory, cancellationToken),
                    UpdatePackageKind.MacOsDmg => packagePath,
                    _ => throw new UpdateException("The update package type is not supported.")
                };
            }

            cancellationToken.ThrowIfCancellationRequested();

            var manifest = new UpdateManifest
            {
                Kind = plan.Kind,
                ParentProcessId = _environment.ParentProcessId,
                Version = plan.Version,
                PayloadPath = payloadPath,
                PayloadSha256 = expectedHash,
                TargetPath = plan.TargetPath,
                ExecutablePath = plan.ExecutablePath,
                UpdateDirectory = workDirectory
            };

            var manifestPath = Path.Combine(workDirectory, UpdateManifestFileName);
            var manifestJson = JsonSerializer.Serialize(manifest, ManifestJsonOptions);
            await File.WriteAllTextAsync(manifestPath, manifestJson, Encoding.UTF8, cancellationToken)
                .ConfigureAwait(false);

            var helperPath = Path.Combine(workDirectory,
                OperatingSystem.IsWindows() ? "XISOStudio.Updater.exe" : "XISOStudio.Updater");
            File.Copy(_environment.ProcessPath, helperPath, overwrite: false);
            cancellationToken.ThrowIfCancellationRequested();
            if (!OperatingSystem.IsWindows()) MakeExecutable(helperPath);

            progress?.Report(new UpdateProgress($"Update {plan.Version} is ready to install.",
                plan.PackageAsset.Size, plan.PackageAsset.Size > 0 ? plan.PackageAsset.Size : null));

            return new PreparedUpdate(plan.Version, manifestPath, helperPath, workDirectory, appImageNewPath);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            CleanupFailedPreparation(workDirectory, appImageNewPath);
            _logger.Information(ex, "The update download timed out.");
            throw new UpdateException("The update download timed out. Please check your connection and try again.", ex);
        }
        catch (OperationCanceledException)
        {
            CleanupFailedPreparation(workDirectory, appImageNewPath);
            throw;
        }
        catch (UpdateException)
        {
            CleanupFailedPreparation(workDirectory, appImageNewPath);
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException
                                       or InvalidDataException or NotSupportedException or JsonException
                                       or ArgumentException or InvalidOperationException)
        {
            CleanupFailedPreparation(workDirectory, appImageNewPath);
            _logger.Information(ex, "Automatic update preparation failed.");
            throw new UpdateException($"The update could not be downloaded or prepared: {ex.Message}", ex);
        }
        catch
        {
            CleanupFailedPreparation(workDirectory, appImageNewPath);
            throw;
        }
    }

    /// <summary>
    /// Starts the copied update helper process in detached update mode.
    /// </summary>
    /// <param name="prepared">Verified update returned by <see cref="PrepareUpdateAsync"/>.</param>
    internal void StartInstaller(PreparedUpdate prepared)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = prepared.HelperPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(prepared.HelperPath) ?? _updatesRoot
        };
        startInfo.ArgumentList.Add(UpdateApplier.UpdateArgument);
        startInfo.ArgumentList.Add(prepared.ManifestPath);

        try
        {
            using var process = _startProcess(startInfo);
            if (process is null)
            {
                throw new UpdateException("The update helper could not be started.");
            }

            _logger.Information("Update helper started for XISO Studio {Version}.", prepared.Version);
        }
        catch (UpdateException)
        {
            throw;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException
                                       or UnauthorizedAccessException or InvalidOperationException)
        {
            _logger.Information(ex, "Could not start the update helper process.");
            throw new UpdateException("The update helper could not be started. Please try again.", ex);
        }
    }

    /// <summary>
    /// Parses a <c>sha256sum</c>-style checksum file into a file-name to hash map.
    /// </summary>
    /// <param name="content">Contents of <c>SHA256SUMS.txt</c>.</param>
    /// <returns>Map of file names to lowercase hexadecimal SHA-256 hashes.</returns>
    internal static IReadOnlyDictionary<string, string> ParseChecksums(string content)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#') continue;

            var separator = 0;
            while (separator < line.Length && !char.IsWhiteSpace(line[separator])) separator++;
            if (separator == 0 || separator == line.Length) continue;

            var hash = line[..separator].ToLowerInvariant();
            if (hash.Length != 64 || !hash.All(static character => char.IsAsciiHexDigit(character))) continue;

            var fileName = line[separator..].TrimStart();
            if (fileName.StartsWith('*')) fileName = fileName[1..];
            fileName = fileName.Trim();
            if (fileName.Length == 0) continue;

            result[fileName] = hash;
        }

        return result;
    }

    /// <summary>
    /// Returns true when a download URL is an HTTPS URL hosted on github.com.
    /// </summary>
    /// <param name="url">URL to validate.</param>
    /// <returns><c>true</c> when the URL is a trusted GitHub download URL.</returns>
    internal static bool IsTrustedDownloadUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
               uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Maps the running platform and architecture to a release RID.</summary>
    /// <param name="platform">Operating system family.</param>
    /// <param name="architecture">Process architecture.</param>
    /// <param name="rid">Receives the matching RID on success.</param>
    /// <returns><c>true</c> when a supported RID exists.</returns>
    private static bool TryGetRid(UpdatePlatform platform, Architecture architecture, out string rid)
    {
        rid = string.Empty;
        var arch = architecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            _ => null
        };
        if (arch is null) return false;

        rid = platform switch
        {
            UpdatePlatform.Windows => $"win-{arch}",
            UpdatePlatform.Linux => $"linux-{arch}",
            UpdatePlatform.MacOs when architecture == Architecture.Arm64 => "macos-arm64",
            _ => string.Empty
        };
        return rid.Length > 0;
    }

    /// <summary>Builds the plan for Windows portable ZIP or MSI installations.</summary>
    /// <param name="update">Available update.</param>
    /// <param name="version">Validated version string.</param>
    /// <param name="rid">Release RID.</param>
    /// <param name="checksumsAsset">Checksum file asset.</param>
    /// <param name="reason">Receives the unsupported reason on failure.</param>
    /// <returns>The plan, or <c>null</c> when unavailable.</returns>
    private UpdateInstallPlan? CreateWindowsPlan(AvailableUpdate update, string version, string rid,
        GitHubReleaseAsset checksumsAsset, out string? reason)
    {
        var executablePath = Path.Combine(_environment.AppDirectory, "XISOStudio.exe");
        // A per-machine Program Files installation stays MSI-managed even when the current
        // process has an elevated token (which makes the folder probe succeed); replacing it
        // with the portable ZIP payload would bypass Windows Installer's registration.
        if (_environment.IsAppDirectoryWritable && !IsUnderProgramFiles(_environment.AppDirectory))
        {
            var assetName = $"XISOStudio-{version}-{rid}.zip";
            var asset = FindTrustedAsset(update.Assets, assetName);
            if (asset is null)
            {
                return Unsupported(out reason,
                    $"The release does not contain the expected package '{assetName}'.");
            }

            reason = null;
            return new UpdateInstallPlan(UpdatePackageKind.WindowsPortableZip, version, asset, checksumsAsset,
                _environment.AppDirectory, executablePath);
        }

        var msiName = $"XISOStudio-{version}-{rid}.msi";
        var msiAsset = FindTrustedAsset(update.Assets, msiName);
        if (msiAsset is null)
        {
            return Unsupported(out reason,
                $"The application folder is not writable and the release does not contain '{msiName}'.");
        }

        // The MSI always installs under Program Files; use that executable when relaunching in
        // case the old non-writable folder was a custom portable location.
        var msiExecutablePath = executablePath;
        if (OperatingSystem.IsWindows())
        {
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrWhiteSpace(programFiles))
            {
                msiExecutablePath = Path.Combine(programFiles, "XISO Studio", "XISOStudio.exe");
            }
        }

        reason = null;
        return new UpdateInstallPlan(UpdatePackageKind.WindowsMsi, version, msiAsset, checksumsAsset,
            _environment.AppDirectory, msiExecutablePath);
    }

    /// <summary>Builds the plan for Linux AppImage or portable tar.gz installations.</summary>
    /// <param name="update">Available update.</param>
    /// <param name="version">Validated version string.</param>
    /// <param name="rid">Release RID.</param>
    /// <param name="checksumsAsset">Checksum file asset.</param>
    /// <param name="reason">Receives the unsupported reason on failure.</param>
    /// <returns>The plan, or <c>null</c> when unavailable.</returns>
    private UpdateInstallPlan? CreateLinuxPlan(AvailableUpdate update, string version, string rid,
        GitHubReleaseAsset checksumsAsset, out string? reason)
    {
        if (!string.IsNullOrEmpty(_environment.AppImagePath))
        {
            if (!_environment.IsAppImageDirectoryWritable)
            {
                return Unsupported(out reason,
                    "The folder containing the AppImage is not writable by this user.");
            }

            var assetName = $"XISOStudio-{version}-{rid}.AppImage";
            var asset = FindTrustedAsset(update.Assets, assetName);
            if (asset is null)
            {
                return Unsupported(out reason, $"The release does not contain '{assetName}'.");
            }

            reason = null;
            return new UpdateInstallPlan(UpdatePackageKind.LinuxAppImage, version, asset, checksumsAsset,
                _environment.AppImagePath, _environment.AppImagePath);
        }

        if (!_environment.IsAppDirectoryWritable)
        {
            return Unsupported(out reason,
                "The application folder is not writable by this user. Move the application to a writable folder.");
        }

        var tarName = $"XISOStudio-{version}-{rid}.tar.gz";
        var tarAsset = FindTrustedAsset(update.Assets, tarName);
        if (tarAsset is null)
        {
            return Unsupported(out reason, $"The release does not contain '{tarName}'.");
        }

        reason = null;
        return new UpdateInstallPlan(UpdatePackageKind.LinuxTarGz, version, tarAsset, checksumsAsset,
            _environment.AppDirectory, Path.Combine(_environment.AppDirectory, "XISOStudio"));
    }

    /// <summary>Builds the plan for macOS application bundles.</summary>
    /// <param name="update">Available update.</param>
    /// <param name="version">Validated version string.</param>
    /// <param name="rid">Release RID.</param>
    /// <param name="checksumsAsset">Checksum file asset.</param>
    /// <param name="reason">Receives the unsupported reason on failure.</param>
    /// <returns>The plan, or <c>null</c> when unavailable.</returns>
    private UpdateInstallPlan? CreateMacPlan(AvailableUpdate update, string version, string rid,
        GitHubReleaseAsset checksumsAsset, out string? reason)
    {
        if (string.IsNullOrEmpty(_environment.MacAppBundlePath))
        {
            return Unsupported(out reason,
                "Automatic updates require XISO Studio to run from its macOS .app bundle.");
        }

        if (!_environment.IsMacAppBundleParentWritable)
        {
            return Unsupported(out reason,
                "The folder containing XISO Studio.app is not writable by this user.");
        }

        var assetName = $"XISOStudio-{version}-{rid}.dmg";
        var asset = FindTrustedAsset(update.Assets, assetName);
        if (asset is null)
        {
            return Unsupported(out reason, $"The release does not contain '{assetName}'.");
        }

        reason = null;
        return new UpdateInstallPlan(UpdatePackageKind.MacOsDmg, version, asset, checksumsAsset,
            _environment.MacAppBundlePath, _environment.MacAppBundlePath);
    }

    /// <summary>
    /// Returns true when the application folder lies under a per-machine Program Files folder.
    /// </summary>
    /// <param name="path">Application directory to inspect.</param>
    /// <returns><c>true</c> when the path is inside Program Files or Program Files (x86).</returns>
    private static bool IsUnderProgramFiles(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        string fullPath;
        try
        {
            fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            return false;
        }

        foreach (var folder in new[]
                 {
                     Environment.SpecialFolder.ProgramFiles,
                     Environment.SpecialFolder.ProgramFilesX86
                 })
        {
            var root = Environment.GetFolderPath(folder);
            if (string.IsNullOrWhiteSpace(root)) continue;

            string fullRoot;
            try
            {
                fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
            {
                continue;
            }

            if (fullPath.Equals(fullRoot, comparison)) return true;
            if (fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, comparison)) return true;
        }

        return false;
    }

    /// <summary>Returns <c>null</c> with an unsupported reason.</summary>
    /// <param name="reason">Receives the reason.</param>
    /// <param name="message">Reason text.</param>
    /// <returns>Always <c>null</c>.</returns>
    private static UpdateInstallPlan? Unsupported(out string? reason, string message)
    {
        reason = message;
        return null;
    }

    /// <summary>Returns <c>null</c> with a generic unsupported reason.</summary>
    /// <param name="reason">Receives the reason.</param>
    /// <returns>Always <c>null</c>.</returns>
    private static UpdateInstallPlan? Unsupported(out string? reason)
    {
        reason = "Automatic updates are not supported on this platform.";
        return null;
    }

    /// <summary>Finds an asset by exact file name with a trusted HTTPS download URL.</summary>
    /// <param name="assets">Release assets.</param>
    /// <param name="fileName">Required file name.</param>
    /// <returns>The matching asset, or <c>null</c> when absent or untrusted.</returns>
    private static GitHubReleaseAsset? FindTrustedAsset(IReadOnlyList<GitHubReleaseAsset>? assets, string fileName)
    {
        if (assets is null) return null;
        foreach (var asset in assets)
        {
            if (asset.Name is null ||
                !string.Equals(asset.Name, fileName, StringComparison.OrdinalIgnoreCase)) continue;
            if (IsTrustedDownloadUrl(asset.BrowserDownloadUrl)) return asset;
        }

        return null;
    }

    /// <summary>Sanitizes a release version for use in file names.</summary>
    /// <param name="version">Release version text.</param>
    /// <returns>A version containing only digits and dots.</returns>
    private static string SanitizeVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return string.Empty;
        var builder = new StringBuilder(version.Length);
        foreach (var character in version.Trim())
        {
            if (char.IsAsciiDigit(character) || character == '.') builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>Downloads a small text asset (the checksum file).</summary>
    /// <param name="asset">Asset to download.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The response body.</returns>
    private async Task<string> DownloadStringAsync(GitHubReleaseAsset asset, CancellationToken cancellationToken)
    {
        using var request = CreateDownloadRequest(asset);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
            timeoutCts.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength > MaxChecksumFileBytes)
        {
            throw new UpdateException("The release checksum file is unexpectedly large.");
        }

        // Bound the amount of data buffered even when the server omits or lies about
        // Content-Length, rather than reading an arbitrarily large body into memory first.
        await using var stream = await response.Content.ReadAsStreamAsync(timeoutCts.Token).ConfigureAwait(false);
        using var content = new MemoryStream();
        var buffer = ArrayPool<byte>.Shared.Rent(16 * 1024);
        try
        {
            while (true)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), timeoutCts.Token)
                    .ConfigureAwait(false);
                if (read == 0) break;
                if (content.Length + read > MaxChecksumFileBytes)
                {
                    throw new UpdateException("The release checksum file is unexpectedly large.");
                }

                content.Write(buffer, 0, read);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return Encoding.UTF8.GetString(content.GetBuffer(), 0, checked((int)content.Length));
    }

    /// <summary>Downloads the update package while hashing it and reporting progress.</summary>
    /// <param name="asset">Package asset.</param>
    /// <param name="destinationPath">File that receives the downloaded package.</param>
    /// <param name="expectedHash">Expected lowercase SHA-256 hex digest.</param>
    /// <param name="version">Target version used in progress text.</param>
    /// <param name="progress">Optional progress receiver.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task DownloadFileAsync(GitHubReleaseAsset asset, string destinationPath, string expectedHash,
        string version, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken)
    {
        using var request = CreateDownloadRequest(asset);
        using var ioTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            ioTimeout.CancelAfter(NetworkIdleTimeout);
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
                ioTimeout.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var expectedSize = asset.Size > 0 ? asset.Size : (long?)null;
            var contentLength = response.Content.Headers.ContentLength;
            if (expectedSize is > 0 && contentLength is > 0 && contentLength != expectedSize)
            {
                throw new UpdateException("The update download size does not match the release metadata.");
            }

            var totalBytes = contentLength ?? expectedSize;
            await using var input = await response.Content.ReadAsStreamAsync(ioTimeout.Token).ConfigureAwait(false);
            await using var output = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, DownloadBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

            byte[] buffer = ArrayPool<byte>.Shared.Rent(DownloadBufferSize);
            using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long totalRead = 0;
            var lastPercent = -1;
            long lastReportedBytes = 0;

            try
            {
                while (true)
                {
                    // Reset the idle timeout before every read so a slow but progressing
                    // download is allowed to finish while a stalled connection times out.
                    ioTimeout.CancelAfter(NetworkIdleTimeout);
                    var read = await input.ReadAsync(buffer.AsMemory(0, DownloadBufferSize), ioTimeout.Token)
                        .ConfigureAwait(false);
                    if (read == 0) break;

                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    hasher.AppendData(buffer, 0, read);
                    totalRead += read;
                    if (expectedSize is > 0 && totalRead > expectedSize.Value)
                    {
                        throw new UpdateException("The update download is larger than the release metadata reports.");
                    }

                    var percent = totalBytes is > 0
                        ? (int)Math.Clamp(totalRead * 100 / totalBytes.Value, 0, 100)
                        : -1;
                    if (totalRead - lastReportedBytes >= ProgressReportIntervalBytes || percent != lastPercent)
                    {
                        lastPercent = percent;
                        lastReportedBytes = totalRead;
                        var status = percent >= 0
                            ? $"Downloading XISO Studio {version}... {percent}%"
                            : $"Downloading XISO Studio {version}... {Formatter.FormatBytes(totalRead)}";
                        progress?.Report(new UpdateProgress(status, totalRead, totalBytes));
                    }
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }

            var actualHash = Convert.ToHexString(hasher.GetHashAndReset()).ToLowerInvariant();
            if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                throw new UpdateException("The downloaded update failed SHA-256 verification and was discarded.");
            }

            if (expectedSize is > 0 && totalRead != expectedSize.Value)
            {
                throw new UpdateException("The downloaded update is incomplete. Please try again.");
            }

            progress?.Report(new UpdateProgress($"Downloading XISO Studio {version}... 100%", totalRead, totalBytes));
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new UpdateException("The update download timed out. Please check your connection and try again.", ex);
        }
    }

    /// <summary>Builds an HTTPS GET request with the standard application User-Agent header.</summary>
    /// <param name="asset">Asset whose download URL is requested.</param>
    /// <returns>The request message.</returns>
    private static HttpRequestMessage CreateDownloadRequest(GitHubReleaseAsset asset)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, asset.BrowserDownloadUrl);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("XISOStudio",
            GetApplicationVersion.GetProgramVersion()));
        return request;
    }

    /// <summary>Extracts a Windows portable ZIP and validates its executable.</summary>
    /// <param name="packagePath">Downloaded ZIP path.</param>
    /// <param name="workDirectory">Update working directory.</param>
    /// <param name="cancellationToken">Token that cancels extraction.</param>
    /// <returns>The extracted payload folder.</returns>
    private static string StageWindowsZip(string packagePath, string workDirectory,
        CancellationToken cancellationToken)
    {
        var payloadDirectory = Path.Combine(workDirectory, "payload");
        UpdatePackageExtractor.ExtractZip(packagePath, payloadDirectory, cancellationToken);
        if (!File.Exists(Path.Combine(payloadDirectory, "XISOStudio.exe")))
        {
            throw new UpdateException("The downloaded update package does not contain XISOStudio.exe.");
        }

        return payloadDirectory;
    }

    /// <summary>Extracts a Linux portable tar.gz and validates its executable.</summary>
    /// <param name="packagePath">Downloaded tar.gz path.</param>
    /// <param name="workDirectory">Update working directory.</param>
    /// <param name="cancellationToken">Token that cancels extraction.</param>
    /// <returns>The folder whose contents replace the application folder.</returns>
    private static string StageLinuxTarGz(string packagePath, string workDirectory,
        CancellationToken cancellationToken)
    {
        var payloadDirectory = Path.Combine(workDirectory, "payload");
        UpdatePackageExtractor.ExtractTarGz(packagePath, payloadDirectory, cancellationToken);

        var topLevelDirectories = Directory.GetDirectories(payloadDirectory);
        var topLevelFiles = Directory.GetFiles(payloadDirectory);
        if (topLevelDirectories.Length == 1 && topLevelFiles.Length == 0 &&
            File.Exists(Path.Combine(topLevelDirectories[0], "XISOStudio")))
        {
            return topLevelDirectories[0];
        }

        if (File.Exists(Path.Combine(payloadDirectory, "XISOStudio")))
        {
            return payloadDirectory;
        }

        throw new UpdateException("The downloaded update package does not contain the XISOStudio executable.");
    }

    /// <summary>Builds the staged replacement path beside the existing AppImage.</summary>
    /// <param name="targetPath">Existing AppImage path.</param>
    /// <returns>Hidden temporary path in the AppImage's folder.</returns>
    private static string GetAppImageStagingPath(string targetPath)
    {
        var directory = Path.GetDirectoryName(targetPath);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            throw new UpdateException("The AppImage folder no longer exists.");
        }

        return Path.Combine(directory, $".{Path.GetFileName(targetPath)}.new-{Guid.NewGuid():N}");
    }

    /// <summary>Copies a new AppImage beside the existing one and marks it executable.</summary>
    /// <param name="packagePath">Downloaded AppImage path.</param>
    /// <param name="newPath">Staged replacement path returned by <see cref="GetAppImageStagingPath"/>.</param>
    private static void StageAppImage(string packagePath, string newPath)
    {
        try
        {
            File.Copy(packagePath, newPath, overwrite: false);
            MakeExecutable(newPath);
        }
        catch
        {
            try
            {
                if (File.Exists(newPath)) File.Delete(newPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Best-effort cleanup; the outer handler also cleans the tracked staging path.
            }

            throw;
        }
    }

    /// <summary>Marks a file executable on Unix hosts.</summary>
    /// <param name="path">File to make executable.</param>
    private static void MakeExecutable(string path)
    {
        if (OperatingSystem.IsWindows()) return;

        const UnixFileMode executableMode = UnixFileMode.UserRead | UnixFileMode.UserWrite |
                                            UnixFileMode.UserExecute | UnixFileMode.GroupRead |
                                            UnixFileMode.GroupExecute | UnixFileMode.OtherRead |
                                            UnixFileMode.OtherExecute;
        File.SetUnixFileMode(path, executableMode);
    }

    /// <summary>Deletes a failed preparation working directory and any staged AppImage copy.</summary>
    /// <param name="workDirectory">Working directory inside the update cache.</param>
    /// <param name="appImageNewPath">Staged AppImage path, if one was created.</param>
    private void CleanupFailedPreparation(string workDirectory, string? appImageNewPath)
    {
        if (!string.IsNullOrEmpty(appImageNewPath))
        {
            try
            {
                if (File.Exists(appImageNewPath)) File.Delete(appImageNewPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Could not delete staged AppImage '{Path}'", appImageNewPath);
            }
        }

        try
        {
            if (Directory.Exists(workDirectory)) Directory.Delete(workDirectory, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.Debug(ex, "Could not delete update working directory '{Directory}'", workDirectory);
        }
    }

    /// <summary>Removes stale update working directories left by earlier runs.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    private Task CleanupOldUpdateDirectoriesAsync(CancellationToken cancellationToken) =>
        CleanupOldUpdateDirectoriesCoreAsync(_updatesRoot, _logger, cancellationToken);

    /// <summary>
    /// Removes stale staged-update working directories left by crashed or completed earlier
    /// runs (including Windows helper copies that could not delete themselves). Intended to be
    /// called at startup in the background.
    /// </summary>
    /// <param name="logger">Logger used for diagnostics.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    internal static Task CleanupStaleUpdateDirectoriesAsync(ILogger logger,
        CancellationToken cancellationToken = default) =>
        CleanupOldUpdateDirectoriesCoreAsync(GetDefaultUpdatesRoot(), logger, cancellationToken);

    private static async Task CleanupOldUpdateDirectoriesCoreAsync(string updatesRoot, ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Directory.Exists(updatesRoot)) return;
            var cutoff = DateTime.UtcNow.AddDays(-2);
            foreach (var directory in Directory.EnumerateDirectories(updatesRoot))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    if (Directory.GetLastWriteTimeUtc(directory) >= cutoff) continue;
                    await TempFolderCleanupHelper.TryDeleteDirectoryWithRetryAsync(directory, 2, 250, logger,
                        cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    logger.Debug(ex, "Could not inspect old update directory '{Directory}'", directory);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Debug(ex, "Could not scan old update directories under '{Root}'", updatesRoot);
        }
    }

    /// <summary>Returns the per-user folder used to stage downloaded updates.</summary>
    /// <returns>Full path of the updates cache folder.</returns>
    private static string GetDefaultUpdatesRoot()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData)) localAppData = Path.GetTempPath();
        return Path.Combine(localAppData, "XISOStudio", "updates");
    }
}
