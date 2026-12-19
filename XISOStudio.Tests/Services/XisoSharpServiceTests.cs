using System.Globalization;
using System.Security.AccessControl;
using System.Security.Cryptography;
using CCISharp;
using System.Security.Principal;
using XISOStudio.Interfaces;
using XISOStudio.Models;
using XISOStudio.Services;
using XISOStudio.Tests.Fixtures;
using Moq;
using Serilog.Events;
using XISOSharp;
using Xunit;
using ZArchiveSharp;

namespace XISOStudio.Tests.Services;

/// <summary>Tests image conversion to XISO, CSO, and ZAR formats, including optimization and space checks, in <c>XisoSharpService</c>.</summary>
public sealed class XisoSharpServiceTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"XisoSharpServiceTests_{Guid.NewGuid():N}");
    private readonly TestLogger _logger = new();

    public XisoSharpServiceTests()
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

    private string CreateOptimizedXiso(string name = "game.iso")
    {
        var sourceDir = Path.Combine(_tempRoot, "source");
        Directory.CreateDirectory(sourceDir);
        File.WriteAllText(Path.Combine(sourceDir, "default.xbe"), "fake xbe content");
        var mediaDir = Path.Combine(sourceDir, "media");
        Directory.CreateDirectory(mediaDir);
        File.WriteAllBytes(Path.Combine(mediaDir, "data.bin"), new byte[4096]);

        var isoPath = Path.Combine(_tempRoot, name);
        var result = XisoWriter.PackFromDirectory(sourceDir, isoPath);
        Assert.Equal(0, result);
        return isoPath;
    }

    private XisoSharpService CreateService()
    {
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(long.MaxValue);
        return new XisoSharpService(_logger.Logger, diskMonitor.Object,
            new ConversionValidationService(_logger.Logger));
    }

    [Fact]
    public async Task AlreadyOptimizedImageReturnsAlreadyOptimized()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.iso", OutputFormat.Xiso, false, false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.AlreadyOptimized, status);
        Assert.True(File.Exists(isoPath));
    }

    [Fact]
    public async Task AlreadyOptimizedImageKeepsExistingOutput()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");
        Directory.CreateDirectory(outputFolder);
        var existingOutput = Path.Combine(outputFolder, "game.iso");
        await File.WriteAllTextAsync(existingOutput, "existing output should survive");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.iso", OutputFormat.Xiso, false, false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.AlreadyOptimized, status);
        Assert.True(File.Exists(existingOutput));
        Assert.Equal("existing output should survive", await File.ReadAllTextAsync(existingOutput));
    }

    [Fact]
    public async Task OutputOverwritingSourceReturnsFailedAndKeepsSource()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, _tempRoot, "game.iso", OutputFormat.Xiso, false, false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(File.Exists(isoPath));
    }

    [Fact]
    public async Task InvalidImageReturnsFailedWithoutBugReport()
    {
        var badIso = Path.Combine(_tempRoot, "bad.iso");
        await File.WriteAllTextAsync(badIso, "this is not an xiso image");
        var service = CreateService();

        var status = await service.ConvertIsoAsync(badIso, Path.Combine(_tempRoot, "out"), "bad.iso", OutputFormat.Xiso,
            false,
            false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.InvalidInput, status);
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task NonOptimizedImageIsConvertedToOutputFolder()
    {
        var isoPath = CreateOptimizedXiso();

        // Clear the optimized tag so the image is treated as a standard (non-optimized) XISO
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        Assert.False(XisoReader.IsOptimizedImage(isoPath));

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.iso", OutputFormat.Xiso, false, true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "game.iso");
        Assert.True(File.Exists(outputPath));
        Assert.True(XisoReader.AuditXiso(outputPath).IsValid);
    }

    [Fact]
    public async Task ExplicitOutputNameIsUsedForTemporaryInput()
    {
        var isoPath = CreateOptimizedXiso("iso_000001.iso");

        // Clear the optimized tag so the image is treated as a standard (non-optimized) XISO
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "My Game.iso", OutputFormat.Xiso, false, true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(Path.Combine(outputFolder, "My Game.iso")));
        Assert.False(File.Exists(Path.Combine(outputFolder, "iso_000001.iso")));
    }

    [Fact]
    public async Task ExistingOutputIsReplacedWhenConversionProceeds()
    {
        var isoPath = CreateOptimizedXiso();

        // Clear the optimized tag so the image is treated as a standard (non-optimized) XISO
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");
        Directory.CreateDirectory(outputFolder);
        var outputPath = Path.Combine(outputFolder, "game.iso");
        await File.WriteAllTextAsync(outputPath, "stale output");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.iso", OutputFormat.Xiso, false, true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(XisoReader.AuditXiso(outputPath).IsValid);
    }

    [Fact]
    public async Task LockedExistingOutputReturnsFailedWithoutBugReport()
    {
        if (!OperatingSystem.IsWindows()) return;

        var isoPath = CreateOptimizedXiso();

        // Clear the optimized tag so the image is treated as a standard (non-optimized) XISO
        // and the conversion reaches the pre-existing-output deletion.
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");
        Directory.CreateDirectory(outputFolder);
        var outputPath = Path.Combine(outputFolder, "game.iso");

        // Keep the stale output locked for the whole conversion attempt, as an emulator would.
        await using var lockedOutput = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.iso", OutputFormat.Xiso, false,
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "in use by another process"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task MissingInputReturnsFailed()
    {
        var service = CreateService();

        var status = await service.ConvertIsoAsync(Path.Combine(_tempRoot, "missing.iso"),
            Path.Combine(_tempRoot, "out"), "missing.iso", OutputFormat.Xiso, false, false,
            new Progress<BatchOperationProgress>(),
            CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
    }

    [Fact]
    public async Task ZarOutputPacksAlreadyOptimizedImage()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.zar", OutputFormat.Zar, false, false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "game.zar");
        Assert.True(File.Exists(outputPath));

        // The archive must open and contain the game files.
        var extractDir = Path.Combine(_tempRoot, "zar-out");
        ZArchiveTool.Extract(outputPath, extractDir);
        Assert.True(File.Exists(Path.Combine(extractDir, "default.xbe")));
    }

    [Fact]
    public async Task ZarOutputWithIntegrityCheckAcceptsRawNonOptimizedImage()
    {
        var isoPath = CreateOptimizedXiso();

        // Clear the optimized tag so the image is treated as a standard (non-optimized) XISO
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        // The source audit must not require the optimized tag: raw dumps are packed as-is.
        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.zar", OutputFormat.Zar, false, true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(Path.Combine(outputFolder, "game.zar")));
    }

    [Fact]
    public async Task ZarOutputWithSkipSystemUpdateExcludesUpdateFolder()
    {
        var isoPath = CreateXisoWithSystemUpdate("game-su.iso");
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game-su.zar", OutputFormat.Zar, true,
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var extractDir = Path.Combine(_tempRoot, "zar-su-out");
        ZArchiveTool.Extract(Path.Combine(outputFolder, "game-su.zar"), extractDir);
        Assert.True(File.Exists(Path.Combine(extractDir, "default.xbe")));
        Assert.False(Directory.Exists(Path.Combine(extractDir, "$SystemUpdate")));
    }

    [Fact]
    public async Task CsoOutputCompressesAlreadyOptimizedImage()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.cso", OutputFormat.Cso, false, false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "game.cso");
        Assert.True(File.Exists(outputPath));
        Assert.True(CisoReader.IsCso(outputPath));

        // Round-trip: the CISO must decompress back to a valid XISO.
        var decompressed = Path.Combine(_tempRoot, "decompressed.iso");
        Assert.Equal(0, await CisoReader.DecompressToIsoAsync(outputPath, decompressed));
        Assert.True(XisoReader.AuditXiso(decompressed).IsValid);
    }

    [Fact]
    public async Task CsoOutputFromNonOptimizedImageRewritesBeforeCompressing()
    {
        var isoPath = CreateOptimizedXiso();

        // Clear the optimized tag so the CSO path exercises the temporary XISO rewrite.
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.cso", OutputFormat.Cso, false, true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "game.cso");
        Assert.True(File.Exists(outputPath));
        Assert.True(CisoReader.IsCso(outputPath));

        var decompressed = Path.Combine(_tempRoot, "decompressed2.iso");
        Assert.Equal(0, await CisoReader.DecompressToIsoAsync(outputPath, decompressed));
        Assert.True(XisoReader.AuditXiso(decompressed).IsValid);
    }

    [Fact]
    public async Task CsoOutputWithSkipSystemUpdateStripsUpdateFolderFromOptimizedImage()
    {
        var isoPath = CreateXisoWithSystemUpdate("game-su-cso.iso");
        Assert.True(XisoReader.IsOptimizedImage(isoPath));
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game-su.cso", OutputFormat.Cso, true,
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);

        using var explorer = ImageExplorerFactory.Open(Path.Combine(outputFolder, "game-su.cso"));
        var names = explorer.ListChildren("/").Select(static e => e.Name).ToList();
        Assert.Contains(names, name => name.Equals("default.xbe", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(names, name => name.Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CciOutputCompressesAlreadyOptimizedImage()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.cci", OutputFormat.Cci, false, true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "game.cci");
        Assert.True(File.Exists(outputPath));

        // Round-trip: the CCI must open, validate deeply and expose the same files.
        Assert.Equal(CciError.None, CciFile.Open(outputPath, out var cci));
        using (cci)
        {
            Assert.NotNull(cci);
            Assert.Equal(CciError.None, cci.Validate(true, out var report));
            Assert.NotNull(report);
            Assert.True(report.IsValid);
        }
    }

    [Fact]
    public async Task CciOutputFromNonOptimizedImageRewritesBeforeCompressing()
    {
        var isoPath = CreateOptimizedXiso();

        // Clear the optimized tag so the CCI path exercises the temporary XISO rewrite.
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.cci", OutputFormat.Cci, false, true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "game.cci");
        Assert.True(File.Exists(outputPath));
        Assert.Equal(CciError.None, CciFile.Open(outputPath, out var cci));
        using (cci)
        {
            Assert.NotNull(cci);
            Assert.Equal(CciError.None, cci.Validate(true, out var report));
            Assert.NotNull(report);
            Assert.True(report.IsValid);
        }
    }

    [Fact]
    public async Task CciOutputWithSkipSystemUpdateStripsUpdateFolder()
    {
        var isoPath = CreateXisoWithSystemUpdate("game-su-cci.iso");
        Assert.True(XisoReader.IsOptimizedImage(isoPath));
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game-su.cci", OutputFormat.Cci, true,
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);

        using var explorer = ImageExplorerFactory.Open(Path.Combine(outputFolder, "game-su.cci"));
        var names = explorer.ListChildren("/").Select(static e => e.Name).ToList();
        Assert.Contains(names, name => name.Equals("default.xbe", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(names, name => name.Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task XisoOutputWithSkipSystemUpdateRewritesOptimizedImage()
    {
        var isoPath = CreateXisoWithSystemUpdate("game-su-xiso.iso");
        Assert.True(XisoReader.IsOptimizedImage(isoPath));
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game-su.iso", OutputFormat.Xiso, true,
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);

        using var explorer = ImageExplorerFactory.Open(Path.Combine(outputFolder, "game-su.iso"));
        var names = explorer.ListChildren("/").Select(static e => e.Name).ToList();
        Assert.Contains(names, name => name.Equals("default.xbe", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(names, name => name.Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CsoOutputSpaceCheckUsesCompressedEstimate()
    {
        var isoPath = CreateOptimizedXiso();
        var inputSize = new FileInfo(isoPath).Length;
        var halfSize = inputSize / 2;
        var csoRequired = halfSize + Math.Max(halfSize / 10, 200L * 1024 * 1024);
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(csoRequired + 1);
        var service = new XisoSharpService(_logger.Logger, diskMonitor.Object,
            new ConversionValidationService(_logger.Logger));

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "space.cso",
            OutputFormat.Cso, false, false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.False(_logger.HasMessage("Not enough disk space"));
    }

    [Fact]
    public async Task XisoOutputSpaceCheckUsesRawSize()
    {
        var isoPath = CreateOptimizedXiso();

        // Clear the optimized tag so the raw-size pre-check runs instead of the skip path.
        await using (var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
            stream.Write(new byte[Constants.OptimizedTagLength]);
        }

        var inputSize = new FileInfo(isoPath).Length;
        var halfSize = inputSize / 2;
        var csoRequired = halfSize + Math.Max(halfSize / 10, 200L * 1024 * 1024);
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(csoRequired + 1);
        var service = new XisoSharpService(_logger.Logger, diskMonitor.Object,
            new ConversionValidationService(_logger.Logger));

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "space.iso",
            OutputFormat.Xiso, false, false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(_logger.HasMessage("Not enough disk space"));
    }

    [Fact]
    public async Task InvalidImageZarOutputReturnsFailed()
    {
        var badIso = Path.Combine(_tempRoot, "bad-zar.iso");
        await File.WriteAllTextAsync(badIso, "this is not an xiso image");
        var service = CreateService();

        var status = await service.ConvertIsoAsync(badIso, Path.Combine(_tempRoot, "out"), "bad-zar.zar",
            OutputFormat.Zar, false, false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.InvalidInput, status);
    }

    private static void RemoveOptimizedTag(string isoPath)
    {
        using var stream = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None);
        stream.Seek(Constants.OptimizedTagOffset, SeekOrigin.Begin);
        stream.Write(new byte[Constants.OptimizedTagLength]);
    }

    private static void CorruptRootDirectoryPointer(string isoPath)
    {
        using var fs = new FileStream(isoPath, FileMode.Open, FileAccess.Write, FileShare.None);
        fs.Seek(Constants.HeaderOffset + 20, SeekOrigin.Begin);
        fs.Write(BitConverter.GetBytes(0xFFFFFFF0u));
    }

    private string CreateXisoWithSystemUpdate(string name, bool optimized = true)
    {
        var sourceDir = Path.Combine(_tempRoot, "source-su");
        Directory.CreateDirectory(sourceDir);
        File.WriteAllText(Path.Combine(sourceDir, "default.xbe"), "fake xbe content");
        var updateDir = Path.Combine(sourceDir, "$SystemUpdate");
        Directory.CreateDirectory(updateDir);
        File.WriteAllText(Path.Combine(updateDir, "su.bin"), "system update payload");

        var isoPath = Path.Combine(_tempRoot, name);
        Assert.Equal(0, XisoWriter.PackFromDirectory(sourceDir, isoPath));
        if (!optimized) RemoveOptimizedTag(isoPath);
        return isoPath;
    }

    private string CreateXisoWithUnpatchedMediaEnableXbe(string name, bool includeSystemUpdate = false,
        bool optimized = false)
    {
        var sourceDir = Path.Combine(_tempRoot, "source-media-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourceDir);
        File.WriteAllBytes(Path.Combine(sourceDir, "default.xbe"), CreateXbeWithMediaEnablePattern());
        if (includeSystemUpdate)
        {
            var updateDir = Directory.CreateDirectory(Path.Combine(sourceDir, "$SystemUpdate")).FullName;
            File.WriteAllText(Path.Combine(updateDir, "su.bin"), "system update payload");
        }

        var isoPath = Path.Combine(_tempRoot, name);
        using (XisoLibraryScope.Enter())
        {
            Assert.Equal(0, XisoWriter.PackFromDirectory(sourceDir, isoPath));
        }

        if (!optimized) RemoveOptimizedTag(isoPath);
        return isoPath;
    }

    private static byte[] CreateXbeWithMediaEnablePattern()
    {
        // The 8-byte pattern XISOSharp rewrites by default when packing .xbe files.
        byte[] pattern = [0xE8, 0xCA, 0xFD, 0xFF, 0xFF, 0x85, 0xC0, 0x7D];
        var xbe = new byte[8192];
        "XBEH"u8.CopyTo(xbe);
        pattern.CopyTo(xbe, 0x100);
        return xbe;
    }

    private static byte[] CreatePatchedXbeWithMediaEnablePattern()
    {
        var xbe = CreateXbeWithMediaEnablePattern();
        xbe[0x100 + 7] = 0xEB;
        return xbe;
    }

    private static List<int> ParsePercents(IReadOnlyList<BatchOperationProgress> reports, string prefix)
    {
        var percents = new List<int>();
        foreach (var report in reports)
        {
            if (report.StatusText?.StartsWith(prefix, StringComparison.Ordinal) != true)
                continue;

            var token = report.StatusText[prefix.Length..].Trim().TrimEnd('%');
            if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var percent))
                percents.Add(percent);
        }

        return percents;
    }

    private static bool WaitForStatus(CollectingProgress progress, Func<string?, bool> predicate,
        int timeoutMs = 10000)
    {
        return SpinWait.SpinUntil(() => progress.Reports.Any(report => predicate(report.StatusText)), timeoutMs);
    }

    [Fact]
    public async Task MissingInputZarReturnsFailed()
    {
        var service = CreateService();

        var status = await service.ConvertIsoAsync(Path.Combine(_tempRoot, "missing.iso"),
            Path.Combine(_tempRoot, "out"), "missing.zar", OutputFormat.Zar, false, false,
            new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(_logger.HasMessage("Input file not found"));
    }

    [Fact]
    public async Task MissingInputCsoReturnsFailed()
    {
        var service = CreateService();

        var status = await service.ConvertIsoAsync(Path.Combine(_tempRoot, "missing.iso"),
            Path.Combine(_tempRoot, "out"), "missing.cso", OutputFormat.Cso, false, false,
            new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
    }

    [Fact]
    public async Task NullOutputFolderReturnsFailed()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, null!, "game.iso", OutputFormat.Xiso, false, false,
            new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
    }

    [Fact]
    public async Task EmptyOutputFolderReturnsFailed()
    {
        var isoPath = CreateOptimizedXiso();
        RemoveOptimizedTag(isoPath);
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, "", "game.iso", OutputFormat.Xiso, false, false,
            new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
    }

    [Fact]
    public async Task NullOutputNameReturnsFailed()
    {
        var isoPath = CreateOptimizedXiso();
        RemoveOptimizedTag(isoPath);
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), null!,
            OutputFormat.Xiso, false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
    }

    [Fact]
    public async Task OutputNameWithDirectorySegmentsIsSanitized()
    {
        var isoPath = CreateOptimizedXiso();
        RemoveOptimizedTag(isoPath);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "nested/game.iso", OutputFormat.Xiso,
            false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(Path.Combine(outputFolder, "game.iso")));
        Assert.False(Directory.Exists(Path.Combine(outputFolder, "nested")));
    }

    [Fact]
    public async Task UnsupportedExtensionWithGarbageReturnsInvalidInput()
    {
        var badFile = Path.Combine(_tempRoot, "not-an-image.zip");
        await File.WriteAllTextAsync(badFile, "this is not an xiso image");
        var service = CreateService();

        var status = await service.ConvertIsoAsync(badFile, Path.Combine(_tempRoot, "out"), "bad.iso",
            OutputFormat.Xiso, false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.InvalidInput, status);
    }

    [Theory]
    [InlineData(OutputFormat.Zar)]
    [InlineData(OutputFormat.Cso)]
    public async Task OutputOverwritingSourceReturnsFailedForCompressedFormats(OutputFormat format)
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, _tempRoot, "game.iso", format, false, false,
            new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(File.Exists(isoPath));
    }

    [Fact]
    public async Task ZarOutputAccessDeniedReturnsFailedWithoutBugReport()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");
        Directory.CreateDirectory(outputFolder);

        FileSystemAccessRule? denyRule = null;
        if (OperatingSystem.IsWindows())
        {
            // Deny creating files in the output folder so the ZAR writer fails with
            // UnauthorizedAccessException ("access denied").
            var directory = new DirectoryInfo(outputFolder);
            denyRule = new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                FileSystemRights.CreateFiles, AccessControlType.Deny);
            var security = directory.GetAccessControl();
            security.AddAccessRule(denyRule);
            directory.SetAccessControl(security);
        }
        else
        {
            // Removing write permission from the output folder makes the ZAR writer
            // fail with UnauthorizedAccessException on Unix.
            File.SetUnixFileMode(outputFolder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }

        try
        {
            if (!OperatingSystem.IsWindows())
            {
                // Root bypasses permission checks, so skip when the OS does not enforce them.
                try
                {
                    await File.WriteAllTextAsync(Path.Combine(outputFolder, "probe.tmp"), "probe");
                    return;
                }
                catch (UnauthorizedAccessException)
                {
                    // Expected: the output folder is not writable now.
                }
            }

            var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.zar", OutputFormat.Zar, false,
                false, new CollectingProgress(), CancellationToken.None);

            Assert.Equal(FileProcessingStatus.Failed, status);
            Assert.True(_logger.HasMessage("Access denied while converting"));
            Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
        }
        finally
        {
            if (OperatingSystem.IsWindows())
            {
                if (denyRule != null)
                {
                    var directory = new DirectoryInfo(outputFolder);
                    var security = directory.GetAccessControl();
                    security.RemoveAccessRule(denyRule);
                    directory.SetAccessControl(security);
                }
            }
            else
            {
                File.SetUnixFileMode(outputFolder,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                var probePath = Path.Combine(outputFolder, "probe.tmp");
                if (File.Exists(probePath)) File.Delete(probePath);
            }
        }
    }

    [Theory]
    [InlineData(OutputFormat.Xiso)]
    [InlineData(OutputFormat.Zar)]
    [InlineData(OutputFormat.Cso)]
    public async Task CancellationBeforeStartThrowsForAllFormats(OutputFormat format)
    {
        var isoPath = CreateOptimizedXiso();
        RemoveOptimizedTag(isoPath);
        var service = CreateService();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ConvertIsoAsync(isoPath,
            Path.Combine(_tempRoot, "out"), "game.iso", format, false, false, new CollectingProgress(),
            new CancellationToken(true)));
    }

    [Fact]
    public async Task CancellationDoesNotOverrideAlreadyOptimizedResult()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "game.iso",
            OutputFormat.Xiso, false, false, new CollectingProgress(), new CancellationToken(true));

        Assert.Equal(FileProcessingStatus.AlreadyOptimized, status);
    }

    [Fact]
    public async Task InsufficientSpaceForZarReturnsFailed()
    {
        var isoPath = CreateOptimizedXiso();
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(1);
        var service = new XisoSharpService(_logger.Logger, diskMonitor.Object,
            new ConversionValidationService(_logger.Logger));

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "space.zar",
            OutputFormat.Zar, false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(_logger.HasMessage("Not enough disk space"));
    }

    [Fact]
    public async Task InsufficientSpaceForCsoReturnsFailed()
    {
        var isoPath = CreateOptimizedXiso();
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(1);
        var service = new XisoSharpService(_logger.Logger, diskMonitor.Object,
            new ConversionValidationService(_logger.Logger));

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "space.cso",
            OutputFormat.Cso, false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(_logger.HasMessage("Not enough disk space"));
    }

    [Fact]
    public async Task ZeroAvailableSpaceIsTreatedAsUnknownAndConversionProceeds()
    {
        var isoPath = CreateOptimizedXiso();
        RemoveOptimizedTag(isoPath);
        var diskMonitor = new Mock<IDiskMonitorService>();
        diskMonitor.Setup(static d => d.GetAvailableFreeSpace(It.IsAny<string>())).Returns(0);
        var service = new XisoSharpService(_logger.Logger, diskMonitor.Object,
            new ConversionValidationService(_logger.Logger));

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "game.iso",
            OutputFormat.Xiso, false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
    }

    [Fact]
    public async Task CsoProgressReportsAreThrottledToFivePercentSteps()
    {
        var isoPath = CreateOptimizedXiso();
        var progress = new CollectingProgress();
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "game.cso",
            OutputFormat.Cso, false, false, progress, CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(WaitForStatus(progress,
            static text => string.Equals(text, "Finalizing output...", StringComparison.Ordinal)));
        Assert.Contains(progress.Reports,
            static p => p.StatusText?.StartsWith("Compressing ", StringComparison.Ordinal) == true &&
                        p.StatusText.EndsWith("sectors...", StringComparison.Ordinal));

        var percents = ParsePercents(progress.Reports, "Compressing: ");
        Assert.NotEmpty(percents);
        Assert.Equal(percents.Order().ToList(), percents);
        Assert.True(percents[^1] >= 90, $"Expected near-complete progress, got {percents[^1]}%");
        Assert.True(percents.Count <= 25, $"Expected throttled progress, got {percents.Count} reports");
    }

    [Fact]
    public async Task XisoRewriteProgressReportsFileCountAndFinalization()
    {
        var isoPath = CreateOptimizedXiso();
        RemoveOptimizedTag(isoPath);
        var progress = new CollectingProgress();
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "game.iso",
            OutputFormat.Xiso, false, false, progress, CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(WaitForStatus(progress,
            static text => string.Equals(text, "Finalizing output...", StringComparison.Ordinal)));
        Assert.Contains(progress.Reports,
            static p => p.StatusText?.StartsWith("Packing", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task InvalidImageCsoOutputReturnsInvalidInput()
    {
        var badIso = Path.Combine(_tempRoot, "bad-cso.iso");
        await File.WriteAllTextAsync(badIso, "this is not an xiso image");
        var service = CreateService();

        var status = await service.ConvertIsoAsync(badIso, Path.Combine(_tempRoot, "out"), "bad-cso.cso",
            OutputFormat.Cso, false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.InvalidInput, status);
    }

    [Theory]
    [InlineData(OutputFormat.Zar)]
    [InlineData(OutputFormat.Cso)]
    public async Task CorruptSourceWithIntegrityCheckReturnsFailedForCompressedFormats(OutputFormat format)
    {
        var isoPath = CreateOptimizedXiso();
        CorruptRootDirectoryPointer(isoPath);
        var service = CreateService();
        var extension = format == OutputFormat.Zar ? "zar" : "cso";

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), $"corrupt.{extension}",
            format, false, true, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.True(_logger.HasMessage("Source image failed structural validation"));
    }

    [Fact]
    public async Task AuditSourceImageLogsRawImageNotice()
    {
        var isoPath = CreateOptimizedXiso();
        RemoveOptimizedTag(isoPath);
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "game.zar",
            OutputFormat.Zar, false, true, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(_logger.HasMessage("not optimized (raw ISO)"));
    }

    [Fact]
    public async Task XisoOutputWithSkipSystemUpdateOnNonOptimizedImageStripsUpdateFolder()
    {
        var isoPath = CreateXisoWithSystemUpdate("raw-su.iso", optimized: false);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "raw-su.iso", OutputFormat.Xiso, true,
            false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        using var explorer = ImageExplorerFactory.Open(Path.Combine(outputFolder, "raw-su.iso"));
        var names = explorer.ListChildren("/").Select(static e => e.Name).ToList();
        Assert.Contains(names, static n => n.Equals("default.xbe", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(names, static n => n.Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CsoOutputWithSkipSystemUpdateOnNonOptimizedImageStripsUpdateFolder()
    {
        var isoPath = CreateXisoWithSystemUpdate("raw-su-cso.iso", optimized: false);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "raw-su.cso", OutputFormat.Cso, true,
            false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        using var explorer = ImageExplorerFactory.Open(Path.Combine(outputFolder, "raw-su.cso"));
        var names = explorer.ListChildren("/").Select(static e => e.Name).ToList();
        Assert.Contains(names, static n => n.Equals("default.xbe", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(names, static n => n.Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ZarOutputWithSkipSystemUpdateOnNonOptimizedImageStripsUpdateFolder()
    {
        var isoPath = CreateXisoWithSystemUpdate("raw-su-zar.iso", optimized: false);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "raw-su.zar", OutputFormat.Zar, true,
            false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var extractDir = Path.Combine(_tempRoot, "raw-su-zar-out");
        ZArchiveTool.Extract(Path.Combine(outputFolder, "raw-su.zar"), extractDir);
        Assert.True(File.Exists(Path.Combine(extractDir, "default.xbe")));
        Assert.False(Directory.Exists(Path.Combine(extractDir, "$SystemUpdate")));
    }

    [Fact]
    public async Task XisoSkipSystemUpdateWithIntegrityCheckAuditsOutput()
    {
        var isoPath = CreateXisoWithSystemUpdate("su-opt.iso");
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "su-opt.iso",
            OutputFormat.Xiso, true, true, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(_logger.HasMessage("Output XISO passed validation"));
    }

    [Fact]
    public async Task LockedInputReturnsFailedInsteadOfInvalidInput()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();

        await using (new FileStream(isoPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "game.iso",
                OutputFormat.Xiso, false, false, new CollectingProgress(), CancellationToken.None);

            Assert.Equal(FileProcessingStatus.Failed, status);
        }
    }

    [Fact]
    public async Task ChdFormatIsRejectedInsteadOfProducingAnXiso()
    {
        var isoPath = CreateOptimizedXiso();
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.ConvertIsoAsync(isoPath, outputFolder,
            "game.chd", OutputFormat.Chd, false, false, new CollectingProgress(), CancellationToken.None));

        // CHD encoding is owned by IChdService: no mislabeled XISO may be written.
        Assert.False(File.Exists(Path.Combine(outputFolder, "game.chd")));
    }

    [Fact]
    public async Task StfsPackageConvertsToXiso()
    {
        // XISOSharp 2.1.0 converts STFS packages by extracting their file table and
        // packing an optimized XISO; the package is commonly misnamed `.iso`.
        var packagePath = Path.Combine(_tempRoot, "xbla-game.iso");
        SyntheticStfsPackage.Create(packagePath, [
            new SyntheticStfsFile("default.xex", [1, 2, 3]),
            new SyntheticStfsFile("data/payload.bin", new byte[5000]),
        ], xblig: true);

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(packagePath, outputFolder, "xbla-game.iso", OutputFormat.Xiso,
            false, true, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var output = Path.Combine(outputFolder, "xbla-game.iso");
        Assert.True(File.Exists(output));
        Assert.True(XisoReader.AuditXiso(output).IsValid);
        Assert.True(File.Exists(packagePath));
    }

    [Fact]
    public async Task StfsPackageWithSkipSystemUpdateConvertsToXiso()
    {
        var packagePath = Path.Combine(_tempRoot, "xbla-su.iso");
        SyntheticStfsPackage.Create(packagePath, [
            new SyntheticStfsFile("default.xex", [1, 2, 3]),
        ], xblig: true);

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(packagePath, outputFolder, "xbla-su.iso", OutputFormat.Xiso,
            true, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(Path.Combine(outputFolder, "xbla-su.iso")));
    }

    [Fact]
    public async Task StfsPackageConvertsToCso()
    {
        var packagePath = Path.Combine(_tempRoot, "xbla-cso.iso");
        SyntheticStfsPackage.Create(packagePath, [
            new SyntheticStfsFile("default.xex", [1, 2, 3]),
            new SyntheticStfsFile("data/payload.bin", new byte[5000]),
        ], xblig: true);

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(packagePath, outputFolder, "xbla-cso.cso", OutputFormat.Cso,
            false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(Path.Combine(outputFolder, "xbla-cso.cso")));
    }

    [Fact]
    public async Task StfsPackageConvertsToZar()
    {
        var packagePath = Path.Combine(_tempRoot, "xbla-zar.iso");
        SyntheticStfsPackage.Create(packagePath, [
            new SyntheticStfsFile("default.xex", [1, 2, 3]),
            new SyntheticStfsFile("data/payload.bin", new byte[5000]),
        ], xblig: true);

        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out");

        var status = await service.ConvertIsoAsync(packagePath, outputFolder, "xbla-zar.zar", OutputFormat.Zar,
            false, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(Path.Combine(outputFolder, "xbla-zar.zar")));
    }

    [Theory]
    [InlineData(OutputFormat.Xiso)]
    [InlineData(OutputFormat.Cso)]
    [InlineData(OutputFormat.Cci)]
    public async Task ConversionDoesNotApplyXbeMediaEnablePatch(OutputFormat format)
    {
        // Real Redump images contain .xbe files matching XISOSharp's media-enable pattern.
        // With the option disabled (the engine default), conversion must preserve those bytes
        // so strict archival output and checksum validation stay exact.
        var isoPath = CreateXisoWithUnpatchedMediaEnableXbe($"media-{format}.iso");
        var sourceHash = XisoReader.ComputeFileHash(isoPath, "/default.xbe", HashAlgorithmName.SHA256);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out-" + format);
        var extension = format switch
        {
            OutputFormat.Xiso => "iso",
            OutputFormat.Cso => "cso",
            OutputFormat.Cci => "cci",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
        };
        var outputPath = Path.Combine(outputFolder, "game." + extension);

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game." + extension, format, false, true,
            new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(outputPath));
        Assert.Equal(sourceHash, XisoReader.ComputeFileHash(outputPath, "/default.xbe", HashAlgorithmName.SHA256));
    }

    [Fact]
    public async Task XisoSkipSystemUpdateWithIntegrityCheckDoesNotApplyXbeMediaEnablePatch()
    {
        var isoPath = CreateXisoWithUnpatchedMediaEnableXbe("media-su.iso", includeSystemUpdate: true);
        var sourceHash = XisoReader.ComputeFileHash(isoPath, "/default.xbe", HashAlgorithmName.SHA256);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out-media-su");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "media-su.iso", OutputFormat.Xiso, true, true,
            new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "media-su.iso");
        Assert.Equal(sourceHash, XisoReader.ComputeFileHash(outputPath, "/default.xbe", HashAlgorithmName.SHA256));
    }

    [Theory]
    [InlineData(OutputFormat.Xiso)]
    [InlineData(OutputFormat.Cso)]
    [InlineData(OutputFormat.Cci)]
    [InlineData(OutputFormat.Zar)]
    public async Task ConversionAppliesXbeMediaEnablePatchWhenRequested(OutputFormat format)
    {
        // Use an already-optimized source so XISO output cannot skip conversion and
        // CSO/CCI/ZAR must prepare a patched temporary XISO before encoding/streaming.
        var isoPath = CreateXisoWithUnpatchedMediaEnableXbe($"patch-{format}.iso", optimized: true);
        Assert.True(XisoReader.IsOptimizedImage(isoPath));
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "patch-out-" + format);
        var extension = format switch
        {
            OutputFormat.Xiso => "iso",
            OutputFormat.Cso => "cso",
            OutputFormat.Cci => "cci",
            OutputFormat.Zar => "zar",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
        };
        var outputPath = Path.Combine(outputFolder, "game." + extension);

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game." + extension, format, false, true,
            new CollectingProgress(), CancellationToken.None, applyMediaPatch: true);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.True(File.Exists(outputPath));

        var extractedPath = Path.Combine(_tempRoot, "patch-out-" + format + ".xbe");
        using (var explorer = ImageExplorerFactory.Open(outputPath))
        {
            explorer.CopyOut("/default.xbe", extractedPath);
        }

        Assert.Equal(CreatePatchedXbeWithMediaEnablePattern(), await File.ReadAllBytesAsync(extractedPath));
    }

    [Fact]
    public async Task XisoSkipSystemUpdateWithIntegrityCheckAppliesXbeMediaEnablePatch()
    {
        var isoPath = CreateXisoWithUnpatchedMediaEnableXbe("media-su-patch.iso", includeSystemUpdate: true);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out-media-su-patch");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "media-su-patch.iso", OutputFormat.Xiso,
            true, true, new CollectingProgress(), CancellationToken.None, applyMediaPatch: true);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "media-su-patch.iso");
        var extractedPath = Path.Combine(_tempRoot, "media-su-patch.xbe");
        using (var explorer = ImageExplorerFactory.Open(outputPath))
        {
            explorer.CopyOut("/default.xbe", extractedPath);
            Assert.Contains(explorer.ListChildren("/"), static e =>
                e.Name.Equals("default.xbe", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(explorer.ListChildren("/"), static e =>
                e.Name.Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase));
        }

        Assert.Equal(CreatePatchedXbeWithMediaEnablePattern(), await File.ReadAllBytesAsync(extractedPath));
    }

    private string CreateExactSystemUpdateXiso(string name, bool includeNested)
    {
        var sourceDir = Path.Combine(_tempRoot, "source-exact-" + name);
        Directory.CreateDirectory(sourceDir);
        File.WriteAllText(Path.Combine(sourceDir, "default.xbe"), "fake xbe content");
        var updateDir = Directory.CreateDirectory(Path.Combine(sourceDir, "$SystemUpdate")).FullName;
        File.WriteAllText(Path.Combine(updateDir, "su.bin"), "system update payload");
        var backupDir = Directory.CreateDirectory(Path.Combine(sourceDir, "$SystemUpdateBackup")).FullName;
        File.WriteAllText(Path.Combine(backupDir, "keep.bin"), "game data");
        if (includeNested)
        {
            var nestedUpdate = Directory.CreateDirectory(Path.Combine(sourceDir, "media", "$SystemUpdate")).FullName;
            File.WriteAllText(Path.Combine(nestedUpdate, "nested.bin"), "nested update");
        }

        var isoPath = Path.Combine(_tempRoot, name + ".iso");
        using (XisoLibraryScope.Enter())
        {
            Assert.Equal(0, XisoWriter.PackFromDirectory(sourceDir, isoPath));
        }

        return isoPath;
    }

    [Fact]
    public async Task SkipSystemUpdateRemovesOnlyExactFolderNameAndPreservesSimilarFolders()
    {
        var isoPath = CreateExactSystemUpdateXiso("exact-su", includeNested: true);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out-exact-su");
        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "exact-su.iso", OutputFormat.Xiso,
            true, true, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        using var explorer = ImageExplorerFactory.Open(Path.Combine(outputFolder, "exact-su.iso"));
        Assert.Contains(explorer.ListChildren("/"),
            static e => string.Equals(e.Name, "$SystemUpdateBackup", StringComparison.Ordinal));
        Assert.Contains(explorer.ListChildren("/$SystemUpdateBackup"),
            static e => string.Equals(e.Name, "keep.bin", StringComparison.Ordinal));
        Assert.DoesNotContain(explorer.ListChildren("/"),
            static e => string.Equals(e.Name, "$SystemUpdate", StringComparison.Ordinal));
        Assert.DoesNotContain(explorer.ListChildren("/media"),
            static e => string.Equals(e.Name, "$SystemUpdate", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZarSkipSystemUpdateHasSameExactFolderSemanticsWithOrWithoutMediaPatch(bool applyMediaPatch)
    {
        var isoPath = CreateExactSystemUpdateXiso("zar-exact-" + applyMediaPatch, includeNested: false);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out-zar-exact-" + applyMediaPatch);
        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "game.zar", OutputFormat.Zar,
            true, true, new CollectingProgress(), CancellationToken.None, applyMediaPatch);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var extractDir = Path.Combine(_tempRoot, "extract-zar-exact-" + applyMediaPatch);
        ZArchiveTool.Extract(Path.Combine(outputFolder, "game.zar"), extractDir);
        Assert.False(Directory.Exists(Path.Combine(extractDir, "$SystemUpdate")));
        Assert.True(Directory.Exists(Path.Combine(extractDir, "$SystemUpdateBackup")));
        Assert.Equal("game data",
            await File.ReadAllTextAsync(Path.Combine(extractDir, "$SystemUpdateBackup", "keep.bin")));
    }

    [Fact]
    public async Task ZarOutputWithSkipSystemUpdateAndMediaPatchStripsUpdateAndPatchesXbe()
    {
        var isoPath = CreateXisoWithUnpatchedMediaEnableXbe("media-su-zar-patch.iso", includeSystemUpdate: true);
        var service = CreateService();
        var outputFolder = Path.Combine(_tempRoot, "out-media-su-zar-patch");

        var status = await service.ConvertIsoAsync(isoPath, outputFolder, "media-su-zar-patch.zar", OutputFormat.Zar,
            true, true, new CollectingProgress(), CancellationToken.None, applyMediaPatch: true);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var extractDir = Path.Combine(_tempRoot, "media-su-zar-patch-out");
        ZArchiveTool.Extract(Path.Combine(outputFolder, "media-su-zar-patch.zar"), extractDir);
        Assert.Equal(CreatePatchedXbeWithMediaEnablePattern(),
            await File.ReadAllBytesAsync(Path.Combine(extractDir, "default.xbe")));
        Assert.False(Directory.Exists(Path.Combine(extractDir, "$SystemUpdate")));
    }

    [Fact]
    public async Task ConversionDoesNotForwardControlCharactersOrEmptyLibraryLines()
    {
        // The rewrite/repack path is where XISOSharp emits its per-character backspace
        // progress animation; every forwarded line must be a complete, sanitized line.
        var isoPath = CreateXisoWithSystemUpdate("control-chars.iso", optimized: true);
        var service = CreateService();

        var status = await service.ConvertIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "control-chars.iso",
            OutputFormat.Xiso, true, false, new CollectingProgress(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        Assert.DoesNotContain(_logger.Events, e =>
        {
            var message = e.RenderMessage(CultureInfo.InvariantCulture);
            return message.Contains('\b') || message.Contains('\r') || message.Trim() is "  [xiso]";
        });
    }
}