using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Serilog.Events;
using XISOStudio.Models;
using XISOStudio.Services;
using Xunit;

namespace XISOStudio.Tests.Services;

/// <summary>Tests update asset selection, checksum verification, package staging and helper launch.</summary>
public sealed class UpdateServiceTests : IDisposable
{
    private readonly string _tempRoot =
        Path.Combine(Path.GetTempPath(), $"UpdateServiceTests_{Guid.NewGuid():N}");

    public UpdateServiceTests()
    {
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot)) Directory.Delete(_tempRoot, true);
        }
        catch
        {
            // ignored
        }
    }

    private static string AssetUrl(string version, string fileName) =>
        $"https://github.com/purelogiccode/XISOStudio/releases/download/release_{version}/{fileName}";

    private static GitHubReleaseAsset CreateAsset(string version, string fileName, long size = 0) =>
        new()
        {
            Name = fileName,
            BrowserDownloadUrl = AssetUrl(version, fileName),
            Size = size
        };

    private static AvailableUpdate CreateUpdate(string version, params string[] packageNames)
    {
        List<GitHubReleaseAsset> assets =
        [
            CreateAsset(version, "SHA256SUMS.txt", 256),
            .. packageNames.Select(name => CreateAsset(version, name, 1024))
        ];
        return new AvailableUpdate(version,
            $"https://github.com/purelogiccode/XISOStudio/releases/tag/release_{version}", assets);
    }

    private UpdateEnvironment CreateWindowsEnvironment(bool writable = true)
    {
        var appDirectory = Path.Combine(_tempRoot, $"app-{Guid.NewGuid():N}");
        Directory.CreateDirectory(appDirectory);
        var processPath = Path.Combine(appDirectory, "XISOStudio.exe");
        File.WriteAllText(processPath, "helper executable");
        return new UpdateEnvironment
        {
            Platform = UpdatePlatform.Windows,
            Architecture = Architecture.X64,
            ProcessPath = processPath,
            AppDirectory = appDirectory,
            IsAppDirectoryWritable = writable,
            ParentProcessId = 1234,
            IsSingleFileInstall = true
        };
    }

    private UpdateEnvironment CreateLinuxEnvironment(bool appImage, bool writable = true)
    {
        var appDirectory = Path.Combine(_tempRoot, $"linux-app-{Guid.NewGuid():N}");
        Directory.CreateDirectory(appDirectory);
        var processPath = Path.Combine(appDirectory, "XISOStudio");
        File.WriteAllText(processPath, "helper executable");

        string? appImagePath = null;
        if (appImage)
        {
            var imageDirectory = Path.Combine(_tempRoot, $"images-{Guid.NewGuid():N}");
            Directory.CreateDirectory(imageDirectory);
            appImagePath = Path.Combine(imageDirectory, "XISOStudio.AppImage");
            File.WriteAllText(appImagePath, "old appimage");
        }

        return new UpdateEnvironment
        {
            Platform = UpdatePlatform.Linux,
            Architecture = Architecture.X64,
            ProcessPath = processPath,
            AppDirectory = appDirectory,
            AppImagePath = appImagePath,
            IsAppDirectoryWritable = writable,
            IsAppImageDirectoryWritable = writable,
            ParentProcessId = 1234,
            IsSingleFileInstall = true
        };
    }

    private UpdateEnvironment CreateMacEnvironment(bool writable = true)
    {
        var parent = Path.Combine(_tempRoot, $"Applications-{Guid.NewGuid():N}");
        var appBundle = Path.Combine(parent, "XISO Studio.app");
        var macOs = Path.Combine(appBundle, "Contents", "MacOS");
        Directory.CreateDirectory(macOs);
        var processPath = Path.Combine(macOs, "XISOStudio");
        File.WriteAllText(processPath, "helper executable");
        return new UpdateEnvironment
        {
            Platform = UpdatePlatform.MacOs,
            Architecture = Architecture.Arm64,
            ProcessPath = processPath,
            AppDirectory = macOs,
            MacAppBundlePath = appBundle,
            IsAppDirectoryWritable = writable,
            IsMacAppBundleParentWritable = writable,
            ParentProcessId = 1234,
            IsSingleFileInstall = true
        };
    }

    private UpdateService CreateService(UpdateEnvironment environment, HttpMessageHandler handler,
        TestLogger? logger = null, Func<ProcessStartInfo, Process?>? startProcess = null)
    {
        logger ??= new TestLogger();
        var httpClient = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        return new UpdateService(httpClient, logger.Logger, environment,
            startProcess ?? (static _ => Process.GetCurrentProcess()),
            Path.Combine(_tempRoot, $"updates-{Guid.NewGuid():N}"));
    }

    private static string Sha256Hex(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static byte[] CreateZip(params (string Name, byte[] Content)[] entries)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                var entry = archive.CreateEntry(name);
                using var output = entry.Open();
                output.Write(content);
            }
        }

        return stream.ToArray();
    }

    private static string ChecksumFile(string fileName, byte[] bytes) =>
        $"{Sha256Hex(bytes)}  {fileName}\n";

    [Fact]
    public void CreateInstallPlanWindowsWritableSelectsPortableZip()
    {
        var env = CreateWindowsEnvironment(writable: true);
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip", "XISOStudio-4.0.0-win-x64.msi");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(reason);
        Assert.NotNull(plan);
        Assert.Equal(UpdatePackageKind.WindowsPortableZip, plan.Kind);
        Assert.Equal("XISOStudio-4.0.0-win-x64.zip", plan.PackageAsset.Name);
        Assert.Equal(env.AppDirectory, plan.TargetPath);
        Assert.Equal(Path.Combine(env.AppDirectory, "XISOStudio.exe"), plan.ExecutablePath);
    }

    [Fact]
    public void CreateInstallPlanWindowsProgramFilesWritableStillSelectsMsi()
    {
        if (!OperatingSystem.IsWindows()) return;

        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (string.IsNullOrWhiteSpace(programFiles)) return;

        var appDirectory = Path.Combine(programFiles, "XISO Studio");
        var env = new UpdateEnvironment
        {
            Platform = UpdatePlatform.Windows,
            Architecture = Architecture.X64,
            ProcessPath = Path.Combine(appDirectory, "XISOStudio.exe"),
            AppDirectory = appDirectory,
            IsAppDirectoryWritable = true,
            ParentProcessId = 1234,
            IsSingleFileInstall = true
        };
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip", "XISOStudio-4.0.0-win-x64.msi");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(reason);
        Assert.NotNull(plan);
        Assert.Equal(UpdatePackageKind.WindowsMsi, plan.Kind);
        Assert.Equal("XISOStudio-4.0.0-win-x64.msi", plan.PackageAsset.Name);
    }

    [Fact]
    public void CreateInstallPlanWindowsReadOnlySelectsMsi()
    {
        var env = CreateWindowsEnvironment(writable: false);
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip", "XISOStudio-4.0.0-win-x64.msi");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(reason);
        Assert.NotNull(plan);
        Assert.Equal(UpdatePackageKind.WindowsMsi, plan.Kind);
        Assert.Equal("XISOStudio-4.0.0-win-x64.msi", plan.PackageAsset.Name);
    }

    [Fact]
    public void CreateInstallPlanWindowsReadOnlyWithoutMsiIsUnsupported()
    {
        var env = CreateWindowsEnvironment(writable: false);
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(plan);
        Assert.Contains("not writable", reason, StringComparison.OrdinalIgnoreCase);
        Assert.False(service.CanAutoUpdate(update, out _));
    }

    [Fact]
    public void UpdateExceptionDefaultConstructorHasActionableMessage()
    {
        var exception = new UpdateException();

        Assert.False(string.IsNullOrWhiteSpace(exception.Message));
    }

    [Theory]
    [InlineData("XISOStudio")]
    [InlineData("XISOStudio.exe")]
    [InlineData("/Applications/XISO Studio.app/Contents/MacOS/XISOStudio")]
    [InlineData("/opt/XISOStudio/XISOStudio")]
    public void IsAppHostProcessAcceptsPublishedExecutableNames(string processPath)
    {
        Assert.True(UpdateEnvironment.IsAppHostProcess(processPath));
    }

    [Fact]
    public void IsAppHostProcessAcceptsWindowsInstallPath()
    {
        if (!OperatingSystem.IsWindows()) return;

        Assert.True(UpdateEnvironment.IsAppHostProcess(@"C:\Program Files\XISO Studio\XISOStudio.exe"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("dotnet")]
    [InlineData("/usr/bin/dotnet")]
    [InlineData("XISOStudio.dll")]
    [InlineData("other.exe")]
    public void IsAppHostProcessRejectsNonAppHostProcesses(string processPath)
    {
        Assert.False(UpdateEnvironment.IsAppHostProcess(processPath));
    }

    [Fact]
    public void FindMacAppBundleWalksUpFromExecutable()
    {
        var bundle = Path.Combine(_tempRoot, "XISO Studio.app");
        var executable = Path.Combine(bundle, "Contents", "MacOS", "XISOStudio");
        Directory.CreateDirectory(Path.GetDirectoryName(executable)!);
        File.WriteAllText(executable, "binary");

        var found = UpdateEnvironment.FindMacAppBundle(executable);

        Assert.Equal(bundle, found);
    }

    [Fact]
    public void UpdateProgressPercentFollowsDownloadedBytes()
    {
        Assert.Null(new UpdateProgress("Preparing").Percent);
        Assert.Null(new UpdateProgress("Downloading", 50, 0).Percent);
        Assert.Equal(50, new UpdateProgress("Downloading", 50, 100).Percent);
        Assert.Equal(100, new UpdateProgress("Downloading", 120, 100).Percent);
    }

    [Fact]
    public void CreateInstallPlanLinuxAppImageSelectsAppImage()
    {
        var env = CreateLinuxEnvironment(appImage: true);
        var update = CreateUpdate("4.0.0",
            "XISOStudio-4.0.0-linux-x64.AppImage", "XISOStudio-4.0.0-linux-x64.tar.gz");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(reason);
        Assert.NotNull(plan);
        Assert.Equal(UpdatePackageKind.LinuxAppImage, plan.Kind);
        Assert.Equal(env.AppImagePath, plan.TargetPath);
        Assert.Equal(env.AppImagePath, plan.ExecutablePath);
    }

    [Fact]
    public void CreateInstallPlanLinuxPortableSelectsTarGz()
    {
        var env = CreateLinuxEnvironment(appImage: false);
        var update = CreateUpdate("4.0.0",
            "XISOStudio-4.0.0-linux-x64.AppImage", "XISOStudio-4.0.0-linux-x64.tar.gz");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(reason);
        Assert.NotNull(plan);
        Assert.Equal(UpdatePackageKind.LinuxTarGz, plan.Kind);
        Assert.Equal(Path.Combine(env.AppDirectory, "XISOStudio"), plan.ExecutablePath);
    }

    [Fact]
    public void CreateInstallPlanMacOsSelectsDmg()
    {
        var env = CreateMacEnvironment();
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-macos-arm64.dmg");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(reason);
        Assert.NotNull(plan);
        Assert.Equal(UpdatePackageKind.MacOsDmg, plan.Kind);
        Assert.Equal(env.MacAppBundlePath, plan.TargetPath);
        Assert.Equal(env.MacAppBundlePath, plan.ExecutablePath);
    }

    [Fact]
    public void CreateInstallPlanRejectsNonSingleFileBuild()
    {
        var env = CreateWindowsEnvironment();
        env = new UpdateEnvironment
        {
            Platform = env.Platform,
            Architecture = env.Architecture,
            ProcessPath = env.ProcessPath,
            AppDirectory = env.AppDirectory,
            IsAppDirectoryWritable = true,
            IsSingleFileInstall = false
        };
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        Assert.Null(service.CreateInstallPlan(update, out var reason));
        Assert.Contains("published", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CreateInstallPlanRejectsUntrustedDownloadUrl()
    {
        var env = CreateWindowsEnvironment();
        var update = new AvailableUpdate("4.0.0", "https://github.com/release",
        [
            new GitHubReleaseAsset
            {
                Name = "SHA256SUMS.txt",
                BrowserDownloadUrl = "https://github.com/purelogiccode/XISOStudio/releases/download/x/SHA256SUMS.txt",
                Size = 10
            },
            new GitHubReleaseAsset
            {
                Name = "XISOStudio-4.0.0-win-x64.zip",
                BrowserDownloadUrl = "http://github.com/evil/update.zip",
                Size = 10
            }
        ]);
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        var plan = service.CreateInstallPlan(update, out var reason);

        Assert.Null(plan);
        Assert.Contains("expected package", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CreateInstallPlanRequiresChecksumAsset()
    {
        var env = CreateWindowsEnvironment();
        var update = new AvailableUpdate("4.0.0", "https://github.com/release",
            [CreateAsset("4.0.0", "XISOStudio-4.0.0-win-x64.zip", 10)]);
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));

        Assert.Null(service.CreateInstallPlan(update, out var reason));
        Assert.Contains("SHA256SUMS", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseChecksumsReadsSha256SumLines()
    {
        var hash1 = new string('a', 64);
        var hash2 = new string('B', 64);
        var content = $"# comment\n{hash1}  XISOStudio-4.0.0-win-x64.zip\n{hash2} *XISOStudio-4.0.0-linux-x64.tar.gz\ninvalid line\n";

        var checksums = UpdateService.ParseChecksums(content);

        Assert.Equal(hash1, checksums["XISOStudio-4.0.0-win-x64.zip"]);
        Assert.Equal(hash2.ToLowerInvariant(), checksums["XISOStudio-4.0.0-linux-x64.tar.gz"]);
        Assert.Equal(2, checksums.Count);
    }

    [Theory]
    [InlineData("https://github.com/purelogiccode/XISOStudio/releases/download/x/file", true)]
    [InlineData("http://github.com/purelogiccode/XISOStudio/releases/download/x/file", false)]
    [InlineData("https://example.com/file", false)]
    [InlineData("not a url", false)]
    [InlineData(null, false)]
    public void IsTrustedDownloadUrlValidatesSchemeAndHost(string? url, bool expected)
    {
        Assert.Equal(expected, UpdateService.IsTrustedDownloadUrl(url));
    }

    [Fact]
    public async Task PrepareUpdateAsyncExtractsZipVerifiesChecksumAndWritesManifest()
    {
        var env = CreateWindowsEnvironment();
        var zipBytes = CreateZip(
            ("XISOStudio.exe", "new executable"u8.ToArray()),
            ("7za.exe", "seven zip"u8.ToArray()),
            ("ReadMe.md", "readme"u8.ToArray()));
        var checksumText = ChecksumFile("XISOStudio-4.0.0-win-x64.zip", zipBytes);
        var checksumBytes = Encoding.UTF8.GetBytes(checksumText);
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip");
        update = update with
        {
            Assets =
            [
                CreateAsset("4.0.0", "SHA256SUMS.txt", checksumBytes.Length),
                CreateAsset("4.0.0", "XISOStudio-4.0.0-win-x64.zip", zipBytes.Length)
            ]
        };
        var routes = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [AssetUrl("4.0.0", "SHA256SUMS.txt")] = checksumBytes,
            [AssetUrl("4.0.0", "XISOStudio-4.0.0-win-x64.zip")] = zipBytes
        };
        var handler = new RouteHandler(routes);
        var logger = new TestLogger();
        var service = CreateService(env, handler, logger);
        var plan = service.CreateInstallPlan(update, out _);
        Assert.NotNull(plan);
        var progress = new CollectingUpdateProgress();

        var prepared = await service.PrepareUpdateAsync(plan, progress, CancellationToken.None);

        Assert.Equal("4.0.0", prepared.Version);
        Assert.True(File.Exists(prepared.ManifestPath));
        Assert.True(File.Exists(prepared.HelperPath));
        var manifest = UpdateApplier.LoadManifest(prepared.ManifestPath);
        Assert.Equal(UpdatePackageKind.WindowsPortableZip, manifest.Kind);
        Assert.Equal(1234, manifest.ParentProcessId);
        Assert.Equal("4.0.0", manifest.Version);
        Assert.Equal(env.AppDirectory, manifest.TargetPath);
        Assert.Equal("new executable", await File.ReadAllTextAsync(Path.Combine(manifest.PayloadPath, "XISOStudio.exe")));
        Assert.Equal("seven zip", await File.ReadAllTextAsync(Path.Combine(manifest.PayloadPath, "7za.exe")));
        Assert.Contains(progress.Items, static p => p.StatusText.Contains("Downloading", StringComparison.Ordinal));
        Assert.Contains(progress.Items, static p => p.Percent == 100);
        Assert.DoesNotContain(logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task PrepareUpdateAsyncRejectsChecksumMismatchAndCleansWorkingDirectory()
    {
        var env = CreateWindowsEnvironment();
        var zipBytes = CreateZip(("XISOStudio.exe", "new executable"u8.ToArray()));
        var checksumBytes = Encoding.UTF8.GetBytes(ChecksumFile("XISOStudio-4.0.0-win-x64.zip",
            "different"u8.ToArray()));
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip") with
        {
            Assets =
            [
                CreateAsset("4.0.0", "SHA256SUMS.txt", checksumBytes.Length),
                CreateAsset("4.0.0", "XISOStudio-4.0.0-win-x64.zip", zipBytes.Length)
            ]
        };
        var routes = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [AssetUrl("4.0.0", "SHA256SUMS.txt")] = checksumBytes,
            [AssetUrl("4.0.0", "XISOStudio-4.0.0-win-x64.zip")] = zipBytes
        };
        var logger = new TestLogger();
        var service = CreateService(env, new RouteHandler(routes), logger);
        var plan = service.CreateInstallPlan(update, out _)!;

        var exception = await Assert.ThrowsAsync<UpdateException>(() =>
            service.PrepareUpdateAsync(plan, null, CancellationToken.None));

        Assert.Contains("SHA-256", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(logger.Events, e => e.Level >= LogEventLevel.Warning);
        Assert.True(!Directory.Exists(service.UpdatesRoot) || !Directory.EnumerateDirectories(service.UpdatesRoot).Any());
    }

    [Fact]
    public async Task PrepareUpdateAsyncHttpFailureLogsInformationAndThrowsUpdateException()
    {
        var env = CreateWindowsEnvironment();
        var checksumBytes = Encoding.UTF8.GetBytes(
            $"{new string('a', 64)}  XISOStudio-4.0.0-win-x64.zip\n");
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip");
        var routes = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [AssetUrl("4.0.0", "SHA256SUMS.txt")] = checksumBytes
        };
        var logger = new TestLogger();
        var service = CreateService(env, new RouteHandler(routes), logger);
        var plan = service.CreateInstallPlan(update, out _)!;

        await Assert.ThrowsAsync<UpdateException>(() =>
            service.PrepareUpdateAsync(plan, null, CancellationToken.None));

        Assert.Contains(logger.Events, e => e.Level == LogEventLevel.Information &&
                                            e.RenderMessage().Contains("Automatic update preparation failed",
                                                StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task PrepareUpdateAsyncHonorsCancellation()
    {
        var env = CreateWindowsEnvironment();
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip");
        var service = CreateService(env, new RouteHandler(new Dictionary<string, byte[]>(StringComparer.Ordinal)));
        var plan = service.CreateInstallPlan(update, out _)!;
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.PrepareUpdateAsync(plan, null, cts.Token));

        Assert.True(!Directory.Exists(service.UpdatesRoot) || !Directory.EnumerateDirectories(service.UpdatesRoot).Any());
    }

    [Fact]
    public async Task DownloadAndLaunchInstallerCleansStagedAppImageWhenLaunchFails()
    {
        var env = CreateLinuxEnvironment(appImage: true);
        var appImageBytes = "new appimage"u8.ToArray();
        var checksumBytes = Encoding.UTF8.GetBytes(
            ChecksumFile("XISOStudio-4.0.0-linux-x64.AppImage", appImageBytes));
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-linux-x64.AppImage") with
        {
            Assets =
            [
                CreateAsset("4.0.0", "SHA256SUMS.txt", checksumBytes.Length),
                CreateAsset("4.0.0", "XISOStudio-4.0.0-linux-x64.AppImage", appImageBytes.Length)
            ]
        };
        var routes = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [AssetUrl("4.0.0", "SHA256SUMS.txt")] = checksumBytes,
            [AssetUrl("4.0.0", "XISOStudio-4.0.0-linux-x64.AppImage")] = appImageBytes
        };
        var service = CreateService(env, new RouteHandler(routes), startProcess: _ =>
            throw new InvalidOperationException("cannot start helper"));

        await Assert.ThrowsAsync<UpdateException>(() =>
            service.DownloadAndLaunchInstallerAsync(update, null, CancellationToken.None));

        var imageDirectory = Path.GetDirectoryName(env.AppImagePath)!;
        Assert.Empty(Directory.EnumerateFiles(imageDirectory, ".*.new-*"));
        Assert.True(!Directory.Exists(service.UpdatesRoot) ||
                    !Directory.EnumerateDirectories(service.UpdatesRoot).Any());
    }

    [Fact]
    public void ResolveAppImageTargetFollowsSymlink()
    {
        if (OperatingSystem.IsWindows()) return;

        var realPath = Path.Combine(_tempRoot, "real.AppImage");
        var linkPath = Path.Combine(_tempRoot, "link.AppImage");
        File.WriteAllText(realPath, "appimage");
        File.CreateSymbolicLink(linkPath, realPath);

        Assert.Equal(Path.GetFullPath(realPath), UpdateEnvironment.ResolveAppImageTarget(linkPath));
    }

    [Fact]
    public async Task StartInstallerLaunchesHelperWithManifestArgument()
    {
        var env = CreateWindowsEnvironment();
        var zipBytes = CreateZip(("XISOStudio.exe", "new executable"u8.ToArray()));
        var checksumBytes = Encoding.UTF8.GetBytes(ChecksumFile("XISOStudio-4.0.0-win-x64.zip", zipBytes));
        var update = CreateUpdate("4.0.0", "XISOStudio-4.0.0-win-x64.zip") with
        {
            Assets =
            [
                CreateAsset("4.0.0", "SHA256SUMS.txt", checksumBytes.Length),
                CreateAsset("4.0.0", "XISOStudio-4.0.0-win-x64.zip", zipBytes.Length)
            ]
        };
        var routes = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [AssetUrl("4.0.0", "SHA256SUMS.txt")] = checksumBytes,
            [AssetUrl("4.0.0", "XISOStudio-4.0.0-win-x64.zip")] = zipBytes
        };
        ProcessStartInfo? captured = null;
        var service = CreateService(env, new RouteHandler(routes), startProcess: psi =>
        {
            captured = psi;
            return Process.GetCurrentProcess();
        });
        var plan = service.CreateInstallPlan(update, out _)!;
        var prepared = await service.PrepareUpdateAsync(plan, null, CancellationToken.None);

        service.StartInstaller(prepared);

        Assert.NotNull(captured);
        Assert.Equal(prepared.HelperPath, captured.FileName);
        Assert.Contains(captured.ArgumentList,
            static argument => string.Equals(argument, UpdateApplier.UpdateArgument, StringComparison.Ordinal));
        Assert.Contains(captured.ArgumentList,
            argument => string.Equals(argument, prepared.ManifestPath, StringComparison.Ordinal));
        Assert.False(captured.UseShellExecute);
    }

    /// <summary>Collects update progress on the calling thread for deterministic assertions.</summary>
    private sealed class CollectingUpdateProgress : IProgress<UpdateProgress>
    {
        public List<UpdateProgress> Items { get; } = [];

        public void Report(UpdateProgress value) => Items.Add(value);
    }

    /// <summary>HTTP handler double that serves byte responses by URL.</summary>
    private sealed class RouteHandler : HttpMessageHandler
    {
        private readonly IReadOnlyDictionary<string, byte[]> _routes;

        internal RouteHandler(IReadOnlyDictionary<string, byte[]> routes)
        {
            _routes = routes;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var url = request.RequestUri?.ToString() ?? string.Empty;
            if (_routes.TryGetValue(url, out var payload))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(payload)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
