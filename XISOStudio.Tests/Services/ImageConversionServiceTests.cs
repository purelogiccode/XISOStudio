using CCISharp;
using Serilog.Events;
using XISOSharp;
using XISOStudio.Models;
using XISOStudio.Services;
using XISOStudio.Tests.Fixtures;
using Xunit;

namespace XISOStudio.Tests.Services;

/// <summary>Tests decompression of CISO, CCI, ZAR, CHD and GOD containers back to ISO.</summary>
public sealed class ImageConversionServiceTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(),
        $"ImageConversionServiceTests_{Guid.NewGuid():N}");

    private readonly TestLogger _logger = new();

    private readonly ImageConversionService _service;

    public ImageConversionServiceTests()
    {
        Directory.CreateDirectory(_tempRoot);
        _service = new ImageConversionService(_logger.Logger);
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

    private string CreateIso()
    {
        var sourceDirectory = Path.Combine(_tempRoot, "source");
        Directory.CreateDirectory(sourceDirectory);
        File.WriteAllText(Path.Combine(sourceDirectory, "default.xbe"), "fake xbe content");
        Directory.CreateDirectory(Path.Combine(sourceDirectory, "media"));
        File.WriteAllBytes(Path.Combine(sourceDirectory, "media", "data.bin"), [1, 2, 3, 4, 5]);

        var isoPath = Path.Combine(_tempRoot, "game.iso");
        Assert.Equal(0, XisoWriter.PackFromDirectory(sourceDirectory, isoPath));
        return isoPath;
    }

    private string CreateIsoWithUnpatchedMediaEnableXbe()
    {
        var sourceDirectory = Path.Combine(_tempRoot, "source-media");
        Directory.CreateDirectory(sourceDirectory);
        byte[] pattern = [0xE8, 0xCA, 0xFD, 0xFF, 0xFF, 0x85, 0xC0, 0x7D];
        var xbe = new byte[8192];
        "XBEH"u8.CopyTo(xbe);
        pattern.CopyTo(xbe, 0x100);
        File.WriteAllBytes(Path.Combine(sourceDirectory, "default.xbe"), xbe);

        var isoPath = Path.Combine(_tempRoot, "media.iso");
        using (XisoLibraryScope.Enter())
        {
            Assert.Equal(0, XisoWriter.PackFromDirectory(sourceDirectory, isoPath));
        }

        return isoPath;
    }

    private async Task AssertDecompressedAsync(string sourcePath, string expectedIsoPath)
    {
        var outputFolder = Path.Combine(_tempRoot, "out");
        var status = await _service.DecompressToIsoAsync(sourcePath, outputFolder, "result.iso", true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "result.iso");
        Assert.True(File.Exists(outputPath));
        Assert.True(XisoReader.AuditXiso(outputPath, requireOptimizedTag: false).IsValid);

        // ZAR is a file tree, so it is repacked: compare the xdvdfs tree hash (paths plus
        // content), not the byte-identical sector layout.
        Assert.Equal(XisoChecksum.ComputeImageChecksumHex(expectedIsoPath),
            XisoChecksum.ComputeImageChecksumHex(outputPath));
    }

    [Fact]
    public async Task CisoIsDecompressedToIso()
    {
        var isoPath = CreateIso();
        var csoPath = Path.Combine(_tempRoot, "game.cso");
        Assert.Equal(0, await CisoWriter.CompressToCsoAsync(isoPath, csoPath));

        await AssertDecompressedAsync(csoPath, isoPath);
    }

    [Fact]
    public async Task CciIsDecompressedToIso()
    {
        var isoPath = CreateIso();
        var cciPath = Path.Combine(_tempRoot, "game.cci");
        Assert.Equal(CciError.None,
            await CciWriter.CompressAsync(isoPath, cciPath, new CciWriteOptions { SplitBytes = 0 }));

        await AssertDecompressedAsync(cciPath, isoPath);
    }

    [Fact]
    public async Task ZarIsDecompressedToIso()
    {
        var isoPath = CreateIso();
        var zarPath = Path.Combine(_tempRoot, "game.zar");
        Assert.True(XisoZarchive.CreateZar(isoPath, zarPath, quiet: true));

        await AssertDecompressedAsync(zarPath, isoPath);
    }

    [Fact]
    public async Task ZarIsDecompressedToIsoWithoutApplyingXbeMediaEnablePatch()
    {
        var isoPath = CreateIsoWithUnpatchedMediaEnableXbe();
        var zarPath = Path.Combine(_tempRoot, "media.zar");
        Assert.True(XisoZarchive.CreateZar(isoPath, zarPath, quiet: true));

        await AssertDecompressedAsync(zarPath, isoPath);
    }

    [Fact]
    public async Task ChdIsDecompressedToIso()
    {
        var isoPath = CreateIso();
        var chdPath = ChdTestHelper.CreateDvdChd(isoPath, Path.Combine(_tempRoot, "game.chd"));

        await AssertDecompressedAsync(chdPath, isoPath);
    }

    [Fact]
    public async Task GodIsDecompressedToIso()
    {
        var isoPath = CreateIso();
        var godDirectory = Directory.CreateDirectory(Path.Combine(_tempRoot, "god")).FullName;
        var header = SyntheticGodContainer.CreateFromIso(
            isoPath,
            Path.Combine(godDirectory, "58480813ABCDEF0123456789"),
            "GOD Decompress Test",
            0x58480813,
            discNumber: 1,
            discCount: 1);

        await AssertDecompressedAsync(header, isoPath);
    }

    [Fact]
    public async Task SplitIsoFirstPartIsDecompressedInsteadOfSkipped()
    {
        var isoPath = CreateIso();
        var partSize = Math.Max(2048, new FileInfo(isoPath).Length / 2 / 2048 * 2048);
        var parts = XisoReader.SplitXiso(isoPath, Path.Combine(_tempRoot, "split"), partSize);
        Assert.True(parts.Count >= 2);

        var outputFolder = Path.Combine(_tempRoot, "out");
        var status = await _service.DecompressToIsoAsync(parts[0], outputFolder, "result.iso", true,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Converted, status);
        var outputPath = Path.Combine(outputFolder, "result.iso");
        Assert.True(File.Exists(outputPath));
        Assert.Equal(XisoChecksum.ComputeImageChecksumHex(isoPath),
            XisoChecksum.ComputeImageChecksumHex(outputPath));
    }

    [Fact]
    public async Task PlainIsoIsSkipped()
    {
        var isoPath = CreateIso();

        var status = await _service.DecompressToIsoAsync(isoPath, Path.Combine(_tempRoot, "out"), "result.iso",
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Skipped, status);
        Assert.False(File.Exists(Path.Combine(_tempRoot, "out", "result.iso")));
    }

    [Fact]
    public async Task LockedStfsPackageNamedIsoIsRejectedInsteadOfSkippedAsPlainIso()
    {
        var packagePath = Path.Combine(_tempRoot, "locked-xbla.iso");
        SyntheticStfsPackage.Create(packagePath, [
            new SyntheticStfsFile("default.xex", [1, 2, 3]),
        ], xblig: true);
        await using var writer = new FileStream(packagePath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);

        var outputFolder = Path.Combine(_tempRoot, "locked-out");
        var status = await _service.DecompressToIsoAsync(packagePath, outputFolder, "result.iso", false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.False(File.Exists(Path.Combine(outputFolder, "result.iso")));
    }

    [Fact]
    public async Task StfsPackageNamedIsoIsRejectedInsteadOfSkippedAsPlainIso()
    {
        var packagePath = Path.Combine(_tempRoot, "xbla.iso");
        SyntheticStfsPackage.Create(packagePath, [
            new SyntheticStfsFile("default.xex", [1, 2, 3]),
        ], xblig: true);

        var outputFolder = Path.Combine(_tempRoot, "out");
        var status = await _service.DecompressToIsoAsync(packagePath, outputFolder, "result.iso", false,
            new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.Failed, status);
        Assert.False(File.Exists(Path.Combine(outputFolder, "result.iso")));
    }

    [Fact]
    public async Task InvalidInputIsRejected()
    {
        var badPath = Path.Combine(_tempRoot, "bad.cso");
        await File.WriteAllTextAsync(badPath, "not a ciso file");

        var status = await _service.DecompressToIsoAsync(badPath, Path.Combine(_tempRoot, "out"), "result.iso",
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.True(status is FileProcessingStatus.InvalidInput or FileProcessingStatus.Failed);
    }

    [Fact]
    public async Task TruncatedCciIsReportedAsInvalidInputWithoutWarning()
    {
        // Bug report #70591: a damaged CCI surfaced as "CCI read failed at sector ...: I/O
        // error" and was auto-reported as an application defect. It is an invalid input.
        var isoPath = CreateIso();
        var cciPath = Path.Combine(_tempRoot, "truncated.cci");
        Assert.Equal(CciError.None,
            await CciWriter.CompressAsync(isoPath, cciPath, new CciWriteOptions { SplitBytes = 0 }));

        var truncatedLength = new FileInfo(cciPath).Length / 2;
        await using (var stream = new FileStream(cciPath, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            stream.SetLength(truncatedLength);
        }

        var status = await _service.DecompressToIsoAsync(cciPath, Path.Combine(_tempRoot, "out"), "result.iso",
            false, new Progress<BatchOperationProgress>(), CancellationToken.None);

        Assert.Equal(FileProcessingStatus.InvalidInput, status);
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }
}
