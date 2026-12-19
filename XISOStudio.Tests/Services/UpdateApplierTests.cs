using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using XISOStudio.Services;
using Xunit;

namespace XISOStudio.Tests.Services;

/// <summary>Tests update manifest loading, safe package extraction and in-place helper application.</summary>
public sealed class UpdateApplierTests : IDisposable
{
    private readonly string _tempRoot =
        Path.Combine(Path.GetTempPath(), $"UpdateApplierTests_{Guid.NewGuid():N}");

    public UpdateApplierTests()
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

    [Fact]
    public void TryGetManifestPathMatchesHelperInvocation()
    {
        Assert.True(UpdateApplier.TryGetManifestPath(["--apply-update", "C:\\temp\\update.json"],
            out var manifestPath));
        Assert.Equal("C:\\temp\\update.json", manifestPath);

        Assert.False(UpdateApplier.TryGetManifestPath([], out _));
        Assert.False(UpdateApplier.TryGetManifestPath(["--apply-update"], out _));
        Assert.False(UpdateApplier.TryGetManifestPath(["--apply-update", ""], out _));
        Assert.False(UpdateApplier.TryGetManifestPath(["--other", "update.json"], out _));
        Assert.False(UpdateApplier.TryGetManifestPath(["--apply-update", "a.json", "extra"], out _));
    }

    [Fact]
    public void LoadManifestReadsSerializedManifest()
    {
        var manifestPath = Path.Combine(_tempRoot, "update.json");
        var expected = new UpdateManifest
        {
            Kind = UpdatePackageKind.LinuxAppImage,
            ParentProcessId = 42,
            Version = "4.0.0",
            PayloadPath = Path.Combine(_tempRoot, "new.AppImage"),
            TargetPath = Path.Combine(_tempRoot, "old.AppImage"),
            ExecutablePath = Path.Combine(_tempRoot, "old.AppImage"),
            UpdateDirectory = _tempRoot
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(expected));

        var loaded = UpdateApplier.LoadManifest(manifestPath);

        Assert.Equal(expected.Kind, loaded.Kind);
        Assert.Equal(42, loaded.ParentProcessId);
        Assert.Equal("4.0.0", loaded.Version);
        Assert.Equal(expected.PayloadPath, loaded.PayloadPath);
        Assert.Equal(expected.TargetPath, loaded.TargetPath);
        Assert.Equal(expected.ExecutablePath, loaded.ExecutablePath);
    }

    [Fact]
    public void LoadManifestRejectsMissingRequiredPaths()
    {
        var manifestPath = Path.Combine(_tempRoot, "invalid.json");
        File.WriteAllText(manifestPath, "{\"Kind\":0,\"Version\":\"4.0.0\"}");

        Assert.Throws<InvalidDataException>(() => UpdateApplier.LoadManifest(manifestPath));
    }

    [Fact]
    public void LoadManifestMissingFileThrowsFileNotFoundException()
    {
        Assert.Throws<FileNotFoundException>(() =>
            UpdateApplier.LoadManifest(Path.Combine(_tempRoot, "missing.json")));
    }

    [Fact]
    public void ApplyPortableZipReplacesFilesAndLaunchesUpdatedExecutable()
    {
        var payloadDirectory = Path.Combine(_tempRoot, "payload");
        Directory.CreateDirectory(Path.Combine(payloadDirectory, "docs"));
        File.WriteAllText(Path.Combine(payloadDirectory, "XISOStudio.exe"), "new executable");
        File.WriteAllText(Path.Combine(payloadDirectory, "7za.exe"), "new helper");
        File.WriteAllText(Path.Combine(payloadDirectory, "docs", "ReadMe.md"), "new readme");

        var targetDirectory = Path.Combine(_tempRoot, "app");
        Directory.CreateDirectory(targetDirectory);
        File.WriteAllText(Path.Combine(targetDirectory, "XISOStudio.exe"), "old executable");
        File.WriteAllText(Path.Combine(targetDirectory, "stale.txt"), "stale");

        var manifest = new UpdateManifest
        {
            Kind = UpdatePackageKind.WindowsPortableZip,
            PayloadPath = payloadDirectory,
            TargetPath = targetDirectory,
            ExecutablePath = Path.Combine(targetDirectory, "XISOStudio.exe")
        };
        ProcessStartInfo? started = null;

        UpdateApplier.Apply(manifest, startInfo =>
        {
            started = startInfo;
            return null;
        });

        Assert.Equal("new executable",
            File.ReadAllText(Path.Combine(targetDirectory, "XISOStudio.exe")));
        Assert.Equal("new helper", File.ReadAllText(Path.Combine(targetDirectory, "7za.exe")));
        Assert.Equal("new readme",
            File.ReadAllText(Path.Combine(targetDirectory, "docs", "ReadMe.md")));
        Assert.Equal("stale", File.ReadAllText(Path.Combine(targetDirectory, "stale.txt")));
        Assert.NotNull(started);
        Assert.Equal(Path.Combine(targetDirectory, "XISOStudio.exe"), started.FileName);
        Assert.Equal(targetDirectory, started.WorkingDirectory);
        Assert.Empty(Directory.EnumerateFiles(targetDirectory, "*.updating-*"));
    }

    [Fact]
    public void ApplyAppImageReplacesTargetAndLaunchesIt()
    {
        var imageDirectory = Path.Combine(_tempRoot, "images");
        Directory.CreateDirectory(imageDirectory);
        var targetPath = Path.Combine(imageDirectory, "XISOStudio.AppImage");
        var payloadPath = Path.Combine(imageDirectory, ".XISOStudio.AppImage.new-test");
        File.WriteAllText(targetPath, "old appimage");
        File.WriteAllText(payloadPath, "new appimage");

        var manifest = new UpdateManifest
        {
            Kind = UpdatePackageKind.LinuxAppImage,
            PayloadPath = payloadPath,
            PayloadSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(payloadPath))),
            TargetPath = targetPath,
            ExecutablePath = targetPath
        };
        ProcessStartInfo? started = null;

        UpdateApplier.Apply(manifest, startInfo =>
        {
            started = startInfo;
            return null;
        });

        Assert.Equal("new appimage", File.ReadAllText(targetPath));
        Assert.False(File.Exists(payloadPath));
        Assert.NotNull(started);
        Assert.Equal(targetPath, started.FileName);
    }

    [Fact]
    public void ApplyRejectsTamperedFilePayloadHashBeforeLaunching()
    {
        var imageDirectory = Path.Combine(_tempRoot, "tampered-images");
        Directory.CreateDirectory(imageDirectory);
        var targetPath = Path.Combine(imageDirectory, "XISOStudio.AppImage");
        var payloadPath = Path.Combine(imageDirectory, ".XISOStudio.AppImage.new-test");
        File.WriteAllText(targetPath, "old appimage");
        File.WriteAllText(payloadPath, "tampered appimage");

        var manifest = new UpdateManifest
        {
            Kind = UpdatePackageKind.LinuxAppImage,
            PayloadPath = payloadPath,
            PayloadSha256 = Convert.ToHexStringLower(SHA256.HashData("expected appimage"u8)),
            TargetPath = targetPath,
            ExecutablePath = targetPath
        };
        var started = false;

        Assert.Throws<InvalidDataException>(() => UpdateApplier.Apply(manifest, _ =>
        {
            started = true;
            return null;
        }));
        Assert.False(started);
        Assert.Equal("old appimage", File.ReadAllText(targetPath));
        Assert.True(File.Exists(payloadPath));
    }

    [Fact]
    public void ApplyRejectsExecutableOutsideTargetFolder()
    {
        var payloadDirectory = Path.Combine(_tempRoot, "payload-outside");
        Directory.CreateDirectory(payloadDirectory);
        File.WriteAllText(Path.Combine(payloadDirectory, "XISOStudio.exe"), "new executable");

        var targetDirectory = Path.Combine(_tempRoot, "app-outside");
        Directory.CreateDirectory(targetDirectory);
        var manifest = new UpdateManifest
        {
            Kind = UpdatePackageKind.WindowsPortableZip,
            PayloadPath = payloadDirectory,
            TargetPath = targetDirectory,
            ExecutablePath = Path.Combine(_tempRoot, "elsewhere", "XISOStudio.exe")
        };

        Assert.Throws<InvalidDataException>(() => UpdateApplier.Apply(manifest, _ => null));
    }

    [Fact]
    public void ReplaceDirectoryContentsRollsBackOnMidCopyFailure()
    {
        var payloadDirectory = Path.Combine(_tempRoot, "payload-rollback");
        Directory.CreateDirectory(payloadDirectory);
        File.WriteAllText(Path.Combine(payloadDirectory, "a.txt"), "new a");
        File.WriteAllText(Path.Combine(payloadDirectory, "b.txt"), "new b");

        var targetDirectory = Path.Combine(_tempRoot, "app-rollback");
        Directory.CreateDirectory(targetDirectory);
        File.WriteAllText(Path.Combine(targetDirectory, "a.txt"), "old a");
        // A directory at the destination of a payload file forces a mid-copy failure
        // after earlier files have already been replaced.
        Directory.CreateDirectory(Path.Combine(targetDirectory, "b.txt"));

        var manifest = new UpdateManifest
        {
            Kind = UpdatePackageKind.WindowsPortableZip,
            PayloadPath = payloadDirectory,
            TargetPath = targetDirectory,
            ExecutablePath = Path.Combine(targetDirectory, "XISOStudio.exe")
        };

        Assert.ThrowsAny<Exception>(() => UpdateApplier.Apply(manifest, _ => null));
        Assert.Equal("old a", File.ReadAllText(Path.Combine(targetDirectory, "a.txt")));
    }

    [Fact]
    public void WaitForProcessExitReturnsTrueForUnknownProcess()
    {
        Assert.True(UpdateApplier.WaitForProcessExit(int.MaxValue, 100));
        Assert.True(UpdateApplier.WaitForProcessExit(0, 100));
    }

    [Fact]
    public void ExtractZipRejectsPathTraversalEntries()
    {
        var zipPath = Path.Combine(_tempRoot, "evil.zip");
        using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("../escaped.txt");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("escaped");
        }

        var destination = Path.Combine(_tempRoot, "extract-zip");
        Assert.Throws<InvalidDataException>(() =>
            UpdatePackageExtractor.ExtractZip(zipPath, destination));
        Assert.False(File.Exists(Path.Combine(_tempRoot, "escaped.txt")));
    }

    [Fact]
    public void ExtractTarGzExtractsFiles()
    {
        var archivePath = Path.Combine(_tempRoot, "update.tar.gz");
        var payload = "linux executable"u8.ToArray();
        using (var file = File.Create(archivePath))
        using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
        using (var writer = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: false))
        {
            writer.WriteEntry(new PaxTarEntry(TarEntryType.Directory, "XISOStudio-4.0.0-linux-x64/")
            {
                Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                       UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead |
                       UnixFileMode.OtherExecute
            });
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile,
                "XISOStudio-4.0.0-linux-x64/XISOStudio")
            {
                DataStream = new MemoryStream(payload),
                Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            });
        }

        var destination = Path.Combine(_tempRoot, "extract-tar");
        UpdatePackageExtractor.ExtractTarGz(archivePath, destination);

        var extracted = Path.Combine(destination, "XISOStudio-4.0.0-linux-x64", "XISOStudio");
        Assert.True(File.Exists(extracted));
        Assert.Equal("linux executable", File.ReadAllText(extracted));
        if (!OperatingSystem.IsWindows())
        {
            Assert.True(File.GetUnixFileMode(extracted).HasFlag(UnixFileMode.UserExecute));
        }
    }

    [Fact]
    public void ExtractTarGzRejectsPathTraversalEntries()
    {
        var archivePath = Path.Combine(_tempRoot, "evil.tar.gz");
        using (var file = File.Create(archivePath))
        using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
        using (var writer = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: false))
        {
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "../escaped.txt")
            {
                DataStream = new MemoryStream("escaped"u8.ToArray())
            });
        }

        var destination = Path.Combine(_tempRoot, "extract-evil-tar");
        Assert.Throws<InvalidDataException>(() =>
            UpdatePackageExtractor.ExtractTarGz(archivePath, destination));
        Assert.False(File.Exists(Path.Combine(_tempRoot, "escaped.txt")));
    }
}
