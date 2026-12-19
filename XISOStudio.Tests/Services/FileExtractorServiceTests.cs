using System.Buffers.Binary;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using XISOStudio.Services;
using Serilog.Events;
using Xunit;

namespace XISOStudio.Tests.Services;

/// <summary>Tests archive inspection, extraction, transient I/O detection, and zip-slip protection in <c>FileExtractorService</c>.</summary>
public class FileExtractorServiceTests : IDisposable
{
    private readonly TestLogger _logger = new();
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"FileExtractorTests_{Guid.NewGuid():N}");

    public FileExtractorServiceTests()
    {
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }
        catch
        {
            // ignored
        }

        GC.SuppressFinalize(this);
    }

    private FileExtractorService CreateService()
    {
        return new FileExtractorService(_logger.Logger);
    }

    private string CreateTestZip(string zipName, Dictionary<string, string> entries)
    {
        var zipPath = Path.Combine(_tempDir, zipName);
        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            var entry = archive.CreateEntry(name);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }

        return zipPath;
    }

    private string CreateCorruptZip(string zipName)
    {
        var zipPath = Path.Combine(_tempDir, zipName);
        File.WriteAllBytes(zipPath, [0x50, 0x4B, 0x03, 0x04, 0x00, 0x00, 0xFF, 0xFF]);
        return zipPath;
    }

    /// <summary>
    /// Creates a structurally valid ZIP with a single entry that claims the given
    /// (unsupported) compression method, mirroring game archives such as the
    /// Xbox XMem LZX zips: the archive opens and lists the entry, but SharpCompress
    /// cannot open the entry stream.
    /// </summary>
    private string CreateUnsupportedMethodZip(string zipName, ushort method)
    {
        var zipPath = Path.Combine(_tempDir, zipName);
        using var fs = File.Create(zipPath);
        using var bw = new BinaryWriter(fs);

        var nameBytes = "payload.bin"u8;
        const uint compressedSize = 16;
        const uint uncompressedSize = 32768;

        // Local file header
        bw.Write(0x04034B50);
        bw.Write((ushort)20); // version needed
        bw.Write((ushort)0); // general purpose flags
        bw.Write(method);
        bw.Write((ushort)0); // last mod time
        bw.Write((ushort)0); // last mod date
        bw.Write((uint)0); // crc32
        bw.Write(compressedSize);
        bw.Write(uncompressedSize);
        bw.Write((ushort)nameBytes.Length);
        bw.Write((ushort)0); // extra field length
        bw.Write(nameBytes);
        bw.Write(new byte[compressedSize]); // placeholder payload

        // Central directory
        var cdOffset = (uint)fs.Position;
        bw.Write(0x02014B50);
        bw.Write((ushort)20); // version made by
        bw.Write((ushort)20); // version needed
        bw.Write((ushort)0); // general purpose flags
        bw.Write(method);
        bw.Write((ushort)0); // last mod time
        bw.Write((ushort)0); // last mod date
        bw.Write((uint)0); // crc32
        bw.Write(compressedSize);
        bw.Write(uncompressedSize);
        bw.Write((ushort)nameBytes.Length);
        bw.Write((ushort)0); // extra field length
        bw.Write((ushort)0); // comment length
        bw.Write((ushort)0); // disk number start
        bw.Write((ushort)0); // internal attributes
        bw.Write((uint)0); // external attributes
        bw.Write((uint)0); // relative offset of local header
        bw.Write(nameBytes);

        var cdSize = (uint)(fs.Position - cdOffset);

        // End of central directory
        bw.Write(0x06054B50);
        bw.Write((ushort)0); // disk number
        bw.Write((ushort)0); // disk with central directory
        bw.Write((ushort)1); // entries on this disk
        bw.Write((ushort)1); // total entries
        bw.Write(cdSize);
        bw.Write(cdOffset);
        bw.Write((ushort)0); // comment length

        return zipPath;
    }

    #region GetArchiveInfoAsync Tests

    [Fact]
    public async Task GetArchiveInfoAsyncValidZipReturnsCorrectCount()
    {
        var zipPath = CreateTestZip("test.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "file1.txt", "content1" },
            { "file2.txt", "content2" },
            { "file3.txt", "content3" }
        });
        var service = CreateService();

        var (totalSize, fileCount) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(3, fileCount);
        Assert.True(totalSize > 0);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncValidZipReturnsCorrectSize()
    {
        const string content1 = "Hello, World!"; // 13 bytes
        const string content2 = "Test content for size calculation"; // 33 bytes
        var zipPath = CreateTestZip("sized.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "a.txt", content1 },
            { "b.txt", content2 }
        });
        var service = CreateService();

        var (totalSize, _) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(content1.Length + content2.Length, totalSize);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncSingleFileZipReturnsOne()
    {
        var zipPath = CreateTestZip("single.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "only.txt", "data" }
        });
        var service = CreateService();

        var (_, fileCount) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(1, fileCount);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncZipWithSubdirectoriesOnlyCountsFiles()
    {
        var zipPath = CreateTestZip("nested.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "root.txt", "root content" },
            { "sub/deep/file.txt", "deep content" }
        });
        var service = CreateService();

        var (_, fileCount) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(2, fileCount);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncEmptyZipReturnsZero()
    {
        var zipPath = Path.Combine(_tempDir, "empty.zip");
        await using (await ZipFile.OpenAsync(zipPath, ZipArchiveMode.Create))
        {
            // empty archive
        }

        var service = CreateService();
        var (totalSize, fileCount) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(0, fileCount);
        Assert.Equal(0, totalSize);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncCancellationThrowsOperationCanceled()
    {
        var zipPath = CreateTestZip("cancel.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.GetArchiveInfoAsync(zipPath, cts.Token));
    }

    #endregion

    #region Transient Error Detection Tests

    [Theory]
    [InlineData(0x20)]
    [InlineData(0x21)]
    public void IsTransientIoErrorSharingAndLockViolationsMatchOnWindowsOnly(int hresult)
    {
        // ERROR_SHARING_VIOLATION/ERROR_LOCK_VIOLATION are Win32 codes; Unix errno values
        // can share the same low word, so code-only classification is Windows-specific.
        var ex = new IOException("file failure", unchecked((int)(0x80070000u | (uint)hresult)));
        Assert.Equal(OperatingSystem.IsWindows(), FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorDiskFullReturnsFalse()
    {
        var ex = new IOException("There is not enough space on the disk.", unchecked((int)0x80070070));
        Assert.False(FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorEndOfStreamReturnsFalse()
    {
        Assert.False(FileExtractorService.IsTransientIoError(new EndOfStreamException()));
    }

    [Fact]
    public void IsTransientIoErrorNetworkMessageReturnsTrue()
    {
        var ex = new IOException("The network path was not found.");
        Assert.True(FileExtractorService.IsTransientIoError(ex));
    }

    #endregion

    #region ExtractArchiveAsync - Error Handling Tests

    [Fact]
    public async Task ExtractArchiveAsyncNonExistentFileThrows()
    {
        var service = CreateService();
        var nonExistent = Path.Combine(_tempDir, "does_not_exist.zip");

        await Assert.ThrowsAnyAsync<IOException>(() =>
            service.ExtractArchiveAsync(nonExistent, Path.Combine(_tempDir, "out"), CancellationToken.None));
    }

    [Fact]
    public async Task ExtractArchiveAsyncCorruptZipThrowsAndDoesNotLogWarningOrError()
    {
        var corruptPath = CreateCorruptZip("corrupt.zip");
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_out");
        Directory.CreateDirectory(outDir);

        try
        {
            await service.ExtractArchiveAsync(corruptPath, outDir, CancellationToken.None);
        }
        catch
        {
            // Expected to throw
        }

        // Corrupt archives are user/input errors and must not be logged as warnings or errors
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task ExtractArchiveAsyncValidZipExtractsSuccessfully()
    {
        var zipPath = CreateTestZip("valid.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "test.txt", "hello world" }
        });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_valid");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(File.Exists(Path.Combine(outDir, "test.txt")));
        Assert.Equal("hello world", await File.ReadAllTextAsync(Path.Combine(outDir, "test.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncPasswordProtectedZipReturnsFalseAndLogsError()
    {
        // Create a password-protected ZIP using System.IO.Compression
        var zipPath = Path.Combine(_tempDir, "protected.zip");
        const string entryName = "secret.txt";

        // Create a minimal encrypted zip (PKWARE encryption)
        // SharpCompress will throw CryptographicException for encrypted zips
        // We'll create a zip with the encryption flag set
        CreateEncryptedZip(zipPath, entryName, "secret content", "password123");

        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_protected");
        Directory.CreateDirectory(outDir);

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.False(result.Success);

        // Verify the error message was logged (contains "encrypted" or "password")
        Assert.True(
            _logger.HasMessage("encrypted") ||
            _logger.HasMessage("password-protected"));
    }

    [Fact]
    public async Task ExtractArchiveAsyncPasswordProtectedZipDoesNotLogWarningOrError()
    {
        var zipPath = Path.Combine(_tempDir, "protected2.zip");
        CreateEncryptedZip(zipPath, "secret.txt", "data", "pw");

        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_protected2");
        Directory.CreateDirectory(outDir);

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        // Password-protected archives are user/input errors and must not be logged as warnings or errors
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    #endregion

    #region ExtractArchiveAsync - Logging Tests

    [Fact]
    public async Task ExtractArchiveAsyncLogsExtractionStart()
    {
        var zipPath = CreateTestZip("logtest.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_log");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(_logger.HasMessage("Starting extraction"));
    }

    [Fact]
    public async Task ExtractArchiveAsyncLogsSuccess()
    {
        var zipPath = CreateTestZip("success.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_success");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(_logger.HasMessage("Successfully extracted"));
    }

    [Fact]
    public async Task ExtractArchiveAsyncCancellationLogsCancellation()
    {
        var zipPath = CreateTestZip("cancellog.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_cancel");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        try
        {
            await service.ExtractArchiveAsync(zipPath, outDir, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Expected
        }

        Assert.True(_logger.HasMessage("canceled"));
    }

    #endregion

    #region ExtractArchiveAsync - Zip Slip Prevention Tests

    [Fact]
    public async Task ExtractArchiveAsyncZipSlipAbsolutePathEntrySkipsEntry()
    {
        // Create a zip with a path traversal attempt
        var zipPath = Path.Combine(_tempDir, "zipslip.zip");
        await using (var archive = await ZipFile.OpenAsync(zipPath, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("../../../etc/passwd");
            await using var writer = new StreamWriter(await entry.OpenAsync());
            await writer.WriteAsync("malicious content");
        }

        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "extract_zipslip");

        // Should not throw, but skip the malicious entry
        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);
        Assert.True(result.Success);
        Assert.Contains(result.SkippedEntries, entry => entry.Contains("etc/passwd", StringComparison.Ordinal));
    }

    #endregion

    #region GetArchiveInfoAsync - Additional Archive Types and Failures

    [Fact]
    public async Task GetArchiveInfoAsyncTarReturnsCorrectCountAndSize()
    {
        var tarPath = CreateTestTar("info.tar", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "hello.txt", "hello tar" },
            { "sub/world.txt", "world tar" }
        });
        var service = CreateService();

        var (totalSize, fileCount) = await service.GetArchiveInfoAsync(tarPath, CancellationToken.None);

        Assert.Equal(2, fileCount);
        Assert.Equal("hello tar".Length + "world tar".Length, totalSize);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncCountsEmptyFileWithZeroSize()
    {
        var zipPath = CreateTestZip("empty-file.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "empty.txt", string.Empty },
            { "full.txt", "12345" }
        });
        var service = CreateService();

        var (totalSize, fileCount) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(2, fileCount);
        Assert.Equal(5, totalSize);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncOnlyDirectoryEntriesReturnsZero()
    {
        var zipPath = Path.Combine(_tempDir, "dirs-only.zip");
        await using (var archive = await ZipFile.OpenAsync(zipPath, ZipArchiveMode.Create))
        {
            archive.CreateEntry("folder/");
            archive.CreateEntry("folder/nested/");
        }

        var service = CreateService();
        var (totalSize, fileCount) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(0, fileCount);
        Assert.Equal(0, totalSize);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncSumsSizesAcrossNestedDirectories()
    {
        var zipPath = CreateTestZip("nested-sizes.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "a.txt", "1234567890" },
                { "sub/b.txt", "12345" },
                { "sub/deep/c.txt", "123" }
            });
        var service = CreateService();

        var (totalSize, fileCount) = await service.GetArchiveInfoAsync(zipPath, CancellationToken.None);

        Assert.Equal(3, fileCount);
        Assert.Equal(18, totalSize);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncMissingFileThrowsAndLogsInformation()
    {
        var service = CreateService();
        var missing = Path.Combine(_tempDir, "missing-info.zip");

        await Assert.ThrowsAnyAsync<Exception>(() => service.GetArchiveInfoAsync(missing, CancellationToken.None));

        Assert.True(_logger.HasMessage(LogEventLevel.Information, "Could not analyze archive"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncPlainTextFileThrowsAndLogsInformation()
    {
        var path = Path.Combine(_tempDir, "plain-info.zip");
        await File.WriteAllTextAsync(path, "this is not an archive");
        var service = CreateService();

        await Assert.ThrowsAnyAsync<Exception>(() => service.GetArchiveInfoAsync(path, CancellationToken.None));

        Assert.True(_logger.HasMessage(LogEventLevel.Information, "Could not analyze archive"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncCorruptZipThrowsAndLogsInformation()
    {
        var corruptPath = CreateCorruptZip("corrupt-info.zip");
        var service = CreateService();

        await Assert.ThrowsAnyAsync<Exception>(() =>
            service.GetArchiveInfoAsync(corruptPath, CancellationToken.None));

        Assert.True(_logger.HasMessage(LogEventLevel.Information, "Could not analyze archive"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task GetArchiveInfoAsyncCancellationLogsDebugCanceled()
    {
        var zipPath = CreateTestZip("cancel-info.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.GetArchiveInfoAsync(zipPath, cts.Token));

        Assert.True(_logger.HasMessage(LogEventLevel.Debug, "canceled"));
    }

    #endregion

    #region Transient Error Detection - Additional Tests

    [Fact]
    public void IsTransientIoErrorDiskFullMessageReturnsFalse()
    {
        var ex = new IOException("There is not enough disk space on the drive.");
        Assert.False(FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorDiskFullHResultTakesPrecedenceOverNetworkMessage()
    {
        var ex = new IOException("The network path was not found.", unchecked((int)0x80070070));
        Assert.False(FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorDeviceNotReadyReturnsFalse()
    {
        Assert.False(FileExtractorService.IsTransientIoError(new IOException("The device is not ready.")));
    }

    [Fact]
    public void IsTransientIoErrorDeviceIoErrorReturnsFalse()
    {
        var ex = new IOException("The request could not be performed because of an I/O device error.",
            unchecked((int)0x8007045D));
        Assert.False(FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorDeviceHardwareErrorReturnsFalse()
    {
        var ex = new IOException("The request failed due to a fatal device hardware error.",
            unchecked((int)0x800701E3));
        Assert.False(FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorLocalizedDeviceHardwareErrorReturnsFalse()
    {
        // The Italian message from bug reports must not fall through to the generic
        // "device" network pattern and be retried as a network glitch.
        var ex = new IOException("Richiesta non riuscita a causa di un errore hardware del dispositivo irreversibile.");
        Assert.False(FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorGenericIoReturnsFalse()
    {
        Assert.False(FileExtractorService.IsTransientIoError(new IOException("Something went wrong.")));
    }

    [Fact]
    public void IsTransientIoErrorNetworkMessageIsCaseInsensitive()
    {
        Assert.True(FileExtractorService.IsTransientIoError(new IOException("THE NETWORK PATH WAS NOT FOUND.")));
    }

    [Theory]
    [InlineData("Das Netzwerk ist nicht mehr verfügbar.")]
    [InlineData("Le réseau n'est plus disponible.")]
    [InlineData("La red no está disponible.")]
    [InlineData("La rete non è disponibile.")]
    public void IsTransientIoErrorLocalizedNetworkMessagesReturnTrue(string message)
    {
        Assert.True(FileExtractorService.IsTransientIoError(new IOException(message)));
    }

    [Fact]
    public void IsTransientIoErrorSemaphoreTimeoutReturnsTrue()
    {
        var ex = new IOException("The semaphore timeout period has expired.");
        Assert.True(FileExtractorService.IsTransientIoError(ex));
    }

    [Fact]
    public void IsTransientIoErrorWrappedNetworkErrorReturnsTrue()
    {
        var ex = new IOException("outer", new IOException("The network name is no longer available."));
        Assert.True(FileExtractorService.IsTransientIoError(ex));
    }

    #endregion

    #region ExtractArchiveAsync - Content and Structure Tests

    [Fact]
    public async Task ExtractArchiveAsyncMultipleFilesExtractsAllWithContent()
    {
        var zipPath = CreateTestZip("multi.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "one.txt", "first" },
            { "two.txt", "second" },
            { "three.txt", "third" }
        });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "multi_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("first", await File.ReadAllTextAsync(Path.Combine(outDir, "one.txt")));
        Assert.Equal("second", await File.ReadAllTextAsync(Path.Combine(outDir, "two.txt")));
        Assert.Equal("third", await File.ReadAllTextAsync(Path.Combine(outDir, "three.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncNestedDirectoriesCreatesFolderStructure()
    {
        var zipPath = CreateTestZip("nested-extract.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "sub/deep/file.txt", "deep content" }
            });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "nested_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(Directory.Exists(Path.Combine(outDir, "sub", "deep")));
        Assert.Equal("deep content", await File.ReadAllTextAsync(Path.Combine(outDir, "sub", "deep", "file.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncDeeplyNestedPathIsCreated()
    {
        var zipPath = CreateTestZipOrdered("deep-nested.zip", ("a/b/c/d/e/f.txt", "deep"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "deep_nested_out");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.Equal("deep", await File.ReadAllTextAsync(Path.Combine(outDir, "a", "b", "c", "d", "e", "f.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncEmptyZipSucceedsWithNoSkippedEntries()
    {
        var zipPath = Path.Combine(_tempDir, "empty-extract.zip");
        await using (await ZipFile.OpenAsync(zipPath, ZipArchiveMode.Create))
        {
            // empty archive
        }

        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "empty_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Empty(result.SkippedEntries);
        Assert.False(Directory.Exists(outDir));
    }

    [Fact]
    public async Task ExtractArchiveAsyncCreatesDestinationDirectoryAutomatically()
    {
        var zipPath = CreateTestZip("mkdir.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "auto_created", "nested");
        Assert.False(Directory.Exists(outDir));

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(Directory.Exists(outDir));
    }

    [Fact]
    public async Task ExtractArchiveAsyncOverwritesExistingDestinationFile()
    {
        var zipPath = CreateTestZip("overwrite.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "new content" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "overwrite_out");
        Directory.CreateDirectory(outDir);
        await File.WriteAllTextAsync(Path.Combine(outDir, "f.txt"), "old content");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.Equal("new content", await File.ReadAllTextAsync(Path.Combine(outDir, "f.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncPreservesEmptyFiles()
    {
        var zipPath = CreateTestZip("empty-files.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "empty.txt", string.Empty } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "empty_files_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(File.Exists(Path.Combine(outDir, "empty.txt")));
        Assert.Empty(await File.ReadAllBytesAsync(Path.Combine(outDir, "empty.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncExtractsUnicodeFileNames()
    {
        var zipPath = CreateTestZip("unicode.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "日本語.txt", "unicode content" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "unicode_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("unicode content", await File.ReadAllTextAsync(Path.Combine(outDir, "日本語.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncExtractsNamesWithSpaces()
    {
        var zipPath = CreateTestZip("spaces.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "my file name.txt", "spaced" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "spaces_out");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.Equal("spaced", await File.ReadAllTextAsync(Path.Combine(outDir, "my file name.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncTarExtractsFiles()
    {
        var tarPath = CreateTestTar("extract.tar", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "sub/hello.txt", "hello tar" }
        });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "tar_out");

        var result = await service.ExtractArchiveAsync(tarPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("hello tar", await File.ReadAllTextAsync(Path.Combine(outDir, "sub", "hello.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncDuplicateEntryNameKeepsLastContent()
    {
        var zipPath = Path.Combine(_tempDir, "duplicate.zip");
        await using (var archive = await ZipFile.OpenAsync(zipPath, ZipArchiveMode.Create))
        {
            foreach (var content in new[] { "first version", "second version" })
            {
                var entry = archive.CreateEntry("dup.txt");
                await using var writer = new StreamWriter(await entry.OpenAsync());
                await writer.WriteAsync(content);
            }
        }

        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "duplicate_out");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.Equal("second version", await File.ReadAllTextAsync(Path.Combine(outDir, "dup.txt")));
    }

    [Fact]
    public async Task ExtractArchiveAsyncDestinationIsExistingFileThrowsAndLogsError()
    {
        var zipPath = CreateTestZip("dest-file.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "dest_is_file");
        await File.WriteAllTextAsync(outDir, "i am a file");

        await Assert.ThrowsAnyAsync<IOException>(() =>
            service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None));

        Assert.True(_logger.HasMessage(LogEventLevel.Error, "Error extracting"));
    }

    #endregion

    #region ExtractArchiveAsync - ISO Selection Tests

    [Fact]
    public async Task ExtractArchiveAsyncExtractsEveryIsoInTheArchive()
    {
        var zipPath = CreateTestZipOrdered("multi-iso.zip",
            ("disc1.iso", "first iso"),
            ("disc2.iso", "second iso"),
            ("readme.txt", "notes"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "multi_iso_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Empty(result.SkippedEntries);
        Assert.Equal("first iso", await File.ReadAllTextAsync(Path.Combine(outDir, "disc1.iso")));
        Assert.Equal("second iso", await File.ReadAllTextAsync(Path.Combine(outDir, "disc2.iso")));
        Assert.Equal("notes", await File.ReadAllTextAsync(Path.Combine(outDir, "readme.txt")));
    }

    [Theory]
    [InlineData("GAME.ISO", "EXTRA.Iso")]
    [InlineData("game.iso", "extra.ISO")]
    public async Task ExtractArchiveAsyncIsoExtensionMatchIsCaseInsensitive(string firstName, string secondName)
    {
        var zipPath = CreateTestZipOrdered($"case-{firstName}.zip",
            (firstName, "first iso"),
            (secondName, "second iso"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, $"case_iso_{firstName}");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Empty(result.SkippedEntries);
        Assert.True(File.Exists(Path.Combine(outDir, firstName)));
        Assert.True(File.Exists(Path.Combine(outDir, secondName)));
    }

    [Fact]
    public async Task ExtractArchiveAsyncNonIsoFilesAreExtractedAlongsideIso()
    {
        var zipPath = CreateTestZipOrdered("with-iso.zip",
            ("game.iso", "iso content"),
            ("notes.txt", "readme"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "with_iso_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(File.Exists(Path.Combine(outDir, "game.iso")));
        Assert.True(File.Exists(Path.Combine(outDir, "notes.txt")));
        Assert.Empty(result.SkippedEntries);
    }

    [Fact]
    public async Task ExtractArchiveAsyncFileEndingInIsoTxtIsNotTreatedAsIso()
    {
        var zipPath = CreateTestZipOrdered("iso-txt.zip",
            ("game.iso.txt", "text"),
            ("game.iso", "iso"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "iso_txt_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(File.Exists(Path.Combine(outDir, "game.iso.txt")));
        Assert.True(File.Exists(Path.Combine(outDir, "game.iso")));
        Assert.Empty(result.SkippedEntries);
    }

    [Fact]
    public async Task ExtractArchiveAsyncIsosInSubdirectoriesAreExtracted()
    {
        var zipPath = CreateTestZipOrdered("sub-iso.zip",
            ("discs/disc1.iso", "first iso"),
            ("discs/disc2.iso", "second iso"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "sub_iso_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Empty(result.SkippedEntries);
        Assert.True(File.Exists(Path.Combine(outDir, "discs", "disc1.iso")));
        Assert.True(File.Exists(Path.Combine(outDir, "discs", "disc2.iso")));
    }

    #endregion

    #region ExtractArchiveAsync - Additional Zip Slip Tests

    [Fact]
    public async Task ExtractArchiveAsyncSkipsTraversalSegmentInMiddle()
    {
        var zipPath = CreateTestZipOrdered("traversal-mid.zip", ("sub/../evil.txt", "malicious"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "traversal_mid_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(File.Exists(Path.Combine(outDir, "evil.txt")));
        Assert.False(File.Exists(Path.Combine(_tempDir, "evil.txt")));
        Assert.Contains("sub/../evil.txt", result.SkippedEntries, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExtractArchiveAsyncSkipsAbsolutePathEntry()
    {
        var zipPath = CreateTestZipOrdered("absolute.zip", ("/tmp/evil.txt", "malicious"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "absolute_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(File.Exists(Path.Combine(outDir, "tmp", "evil.txt")));
        Assert.Contains("/tmp/evil.txt", result.SkippedEntries, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExtractArchiveAsyncDoesNotWriteOutsideExtractionDirectory()
    {
        var zipPath = CreateTestZipOrdered("outside.zip", ("../../outside.txt", "malicious"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "outside_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(File.Exists(Path.Combine(_tempDir, "outside.txt")));
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "outside.txt")));
        Assert.Single(result.SkippedEntries);
    }

    [Fact]
    public async Task ExtractArchiveAsyncSkipsEntryNamedExactlyDotDot()
    {
        var zipPath = CreateTestZipOrdered("dotdot.zip", ("..", "malicious"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "dotdot_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Contains("..", result.SkippedEntries, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExtractArchiveAsyncReportsUnsafeEntriesAlongsideIsoEntries()
    {
        var zipPath = CreateTestZipOrdered("mixed-skips.zip",
            ("first.iso", "iso"),
            ("second.iso", "iso2"),
            ("../evil.txt", "bad"));
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "mixed_skips_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.Single(result.SkippedEntries);
        Assert.Contains("../evil.txt", result.SkippedEntries, StringComparer.OrdinalIgnoreCase);
        Assert.True(File.Exists(Path.Combine(outDir, "first.iso")));
        Assert.True(File.Exists(Path.Combine(outDir, "second.iso")));
    }

    #endregion

    #region ExtractArchiveAsync - Additional Logging and Failure Tests

    [Fact]
    public async Task ExtractArchiveAsyncLogsArchiveFormatAndFileCount()
    {
        var zipPath = CreateTestZip("format-log.zip", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "a.txt", "1" },
            { "b.txt", "2" }
        });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "format_log_out");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(_logger.HasMessage("Archive format:"));
        Assert.True(_logger.HasMessage("Files to extract: 2"));
    }

    [Fact]
    public async Task ExtractArchiveAsyncLogsExtractionTargetPath()
    {
        var zipPath = CreateTestZip("target-log.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "target_log_out");

        await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(_logger.HasMessage("Extraction target:"));
        Assert.True(_logger.HasMessage(outDir));
    }

    [Fact]
    public async Task ExtractArchiveAsyncCorruptZipThrowsIoExceptionWithUnsupportedMessage()
    {
        var corruptPath = CreateCorruptZip("corrupt-strong.zip");
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "corrupt_strong_out");

        var exception = await Assert.ThrowsAnyAsync<IOException>(() =>
            service.ExtractArchiveAsync(corruptPath, outDir, CancellationToken.None));

        Assert.Contains("invalid, corrupted, or in an unsupported format", exception.Message, StringComparison.Ordinal);
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "7-Zip CLI fallback"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task ExtractArchiveAsyncPlainTextZipThrowsIoExceptionAndLogsInformation()
    {
        var path = Path.Combine(_tempDir, "plain-archive.zip");
        await File.WriteAllTextAsync(path, "definitely not a zip");
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "plain_archive_out");

        await Assert.ThrowsAnyAsync<IOException>(() =>
            service.ExtractArchiveAsync(path, outDir, CancellationToken.None));

        Assert.True(_logger.HasMessage("invalid, corrupted, or in an unsupported format"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task ExtractArchiveAsyncCancellationThrowsOperationCanceled()
    {
        var zipPath = CreateTestZip("cancel-type.zip",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "f.txt", "d" } });
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "cancel_type_out");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.ExtractArchiveAsync(zipPath, outDir, cts.Token));
    }

    [Fact]
    public async Task ExtractArchiveAsyncMissingFileThrowsAndLogsInformation()
    {
        var service = CreateService();
        var missing = Path.Combine(_tempDir, "missing-archive.zip");
        var outDir = Path.Combine(_tempDir, "missing_archive_out");

        await Assert.ThrowsAnyAsync<IOException>(() =>
            service.ExtractArchiveAsync(missing, outDir, CancellationToken.None));

        Assert.True(_logger.HasMessage(LogEventLevel.Information, "no longer exists"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task ExtractArchiveAsyncPasswordProtectedLogsPasswordProtectedMessage()
    {
        var zipPath = Path.Combine(_tempDir, "protected-msg.zip");
        CreateEncryptedZip(zipPath, "secret.txt", "data", "pw");
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "protected_msg_out");
        Directory.CreateDirectory(outDir);

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.False(result.Success);
        Assert.True(_logger.HasMessage("password-protected"));
    }

    [Fact]
    public async Task ExtractArchiveAsyncEmptyZipLogsSuccess()
    {
        var zipPath = Path.Combine(_tempDir, "empty-success.zip");
        await using (await ZipFile.OpenAsync(zipPath, ZipArchiveMode.Create))
        {
            // empty archive
        }

        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "empty_success_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(_logger.HasMessage("Successfully extracted"));
    }

    #endregion

    #region Unsupported Compression Method Tests

    [Theory]
    [InlineData("Unsupported compression method: 21", 21, true)]
    [InlineData("unsupported compression method: 93", 93, true)]
    [InlineData("Unsupported compression method:21", 21, true)]
    [InlineData("Unsupported compression method: 21 (Zstandard)", 21, true)]
    [InlineData("Unsupported compression method: abc", -1, false)]
    [InlineData("Some other failure", -1, false)]
    [InlineData("", -1, false)]
    public void TryGetUnsupportedCompressionMethodParsesMethodNumber(string message, int expected, bool expectedSuccess)
    {
        var success = FileExtractorService.TryGetUnsupportedCompressionMethod(message, out var method);

        Assert.Equal(expectedSuccess, success);
        if (expectedSuccess) Assert.Equal(expected, method);
    }

    [Fact]
    public async Task ExtractArchiveAsyncXmemLzxZipIsSkippedWithoutWarningsOrSevenZipAttempt()
    {
        // Method 21 is the Xbox XMem LZX codec used by some Xbox 360 game archives
        // (for example Forza Horizon). Neither SharpCompress nor 7-Zip can decode it,
        // so the archive must be skipped quietly instead of auto-reporting a defect
        // or starting a pointless 7-Zip fallback.
        var zipPath = CreateUnsupportedMethodZip("xmem-lzx.zip", method: 21);
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "xmem_lzx_out");

        var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);

        Assert.False(result.Success);
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "XMem LZX"));
        Assert.False(_logger.HasMessage("Extracting with 7-Zip CLI"));
    }

    [Fact]
    public async Task ExtractArchiveAsyncUnknownCompressionMethodNeverLogsWarningsOrErrors()
    {
        var zipPath = CreateUnsupportedMethodZip("unknown-method.zip", method: 25123);
        var service = CreateService();
        var outDir = Path.Combine(_tempDir, "unknown_method_out");

        try
        {
            // With the 7-Zip CLI available the archive is handed to it; the CLI fails on
            // the bogus method and the archive is skipped gracefully.
            var result = await service.ExtractArchiveAsync(zipPath, outDir, CancellationToken.None);
            Assert.False(result.Success);
        }
        catch (IOException)
        {
            // The fallback tool is not available in this environment, in which case the
            // actionable install-hint exception surfaces. Either outcome is acceptable.
        }

        // Either way this is a user-input condition, never an auto-reported defect.
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    #endregion

    #region Extraction Fallback Tests

    [Fact]
    public async Task ExtractArchiveAsyncCorruptLzmaSevenZipFallsBackAndReportsCorruption()
    {
        var service = CreateService();
        var sevenZipPath = GetSevenZipPath(service);

        // The fallback tool is not bundled for plain test builds on Linux/macOS, and a
        // system 7-Zip is optional. Without it the handoff cannot be exercised.
        if (string.IsNullOrEmpty(sevenZipPath)) return;

        var sourcePath = Path.Combine(_tempDir, "payload.bin");
        var payload = new byte[64 * 1024];
        new Random(42).NextBytes(payload);
        await File.WriteAllBytesAsync(sourcePath, payload);

        var archivePath = Path.Combine(_tempDir, "corrupt-lzma.7z");
        var createExitCode = await RunSevenZipAsync(sevenZipPath,
            ["a", "-t7z", "-y", archivePath, sourcePath]);
        Assert.Equal(0, createExitCode);

        // A 7z archive starts with a 32-byte signature header; the compressed payload
        // follows. Damaging its first byte makes SharpCompress throw the internal
        // LZMA DataErrorException reported in bug #69265, which must hand off to 7-Zip.
        var archiveBytes = await File.ReadAllBytesAsync(archivePath);
        archiveBytes[32] ^= 0xFF;
        await File.WriteAllBytesAsync(archivePath, archiveBytes);

        var outDir = Path.Combine(_tempDir, "corrupt_lzma_out");
        var exception = await Assert.ThrowsAnyAsync<IOException>(() =>
            service.ExtractArchiveAsync(archivePath, outDir, CancellationToken.None));

        Assert.Contains("appears to be corrupt or incomplete", exception.Message, StringComparison.Ordinal);
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "DataErrorException"));
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "trying the 7-Zip CLI fallback"));
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "Extracting with 7-Zip CLI"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public async Task ExtractArchiveAsyncLargeLzma2DictionarySevenZipFallsBackAndExtracts()
    {
        var service = CreateService();
        var sevenZipPath = GetSevenZipPath(service);

        // The fallback binary is not present in every test environment.
        if (string.IsNullOrEmpty(sevenZipPath)) return;

        var sourcePath = Path.Combine(_tempDir, "large-dictionary-payload.bin");
        var payload = new byte[16 * 1024];
        new Random(7).NextBytes(payload);
        await File.WriteAllBytesAsync(sourcePath, payload);

        // 7-Zip sizes the dictionary to the payload, so create a normal archive with an
        // uncompressed header and then raise the LZMA2 dictionary property to 38 (2 GB).
        // That is the exact shape of the archives reported in bugs 71068-71108, which
        // SharpCompress rejects with the internal InvalidParamException.
        var archivePath = Path.Combine(_tempDir, "large-dictionary.7z");
        var createExitCode = await RunSevenZipAsync(sevenZipPath,
            ["a", "-t7z", "-y", "-mhc=off", "-m0=lzma2", archivePath, sourcePath]);
        Assert.Equal(0, createExitCode);
        Assert.True(PatchLzma2DictionaryProperty(archivePath, 38));

        var outDir = Path.Combine(_tempDir, "large_dictionary_out");
        var result = await service.ExtractArchiveAsync(archivePath, outDir, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(payload, await File.ReadAllBytesAsync(Path.Combine(outDir, "large-dictionary-payload.bin")));
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "InvalidParamException"));
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "trying the 7-Zip CLI fallback"));
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "Extracting with 7-Zip CLI"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    #endregion

    #region Helper Methods

    private string CreateTestZipOrdered(string zipName, params (string Name, string Content)[] entries)
    {
        var zipPath = Path.Combine(_tempDir, zipName);
        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            var entry = archive.CreateEntry(name);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }

        return zipPath;
    }

    private string CreateTestTar(string tarName, Dictionary<string, string> entries)
    {
        var tarPath = Path.Combine(_tempDir, tarName);
        using var fs = File.Create(tarPath);
        using var writer = new TarWriter(fs, TarEntryFormat.Pax);
        foreach (var (name, content) in entries)
        {
            var entry = new PaxTarEntry(TarEntryType.RegularFile, name)
            {
                DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content))
            };
            writer.WriteEntry(entry);
        }

        return tarPath;
    }

    private static void CreateEncryptedZip(string zipPath, string entryName, string content, string _)
    {
        // Create a ZIP file with PKWARE traditional encryption
        // This is the simplest way to create an encrypted zip that SharpCompress will detect
        using var fs = File.Create(zipPath);
        using var bw = new BinaryWriter(fs);

        // Local file header
        bw.Write(0x04034B50); // signature
        bw.Write((ushort)20); // version needed
        bw.Write((ushort)1); // general purpose bit flag (bit 0 = encrypted)
        bw.Write((ushort)0); // compression method (stored)
        bw.Write((ushort)0); // last mod time
        bw.Write((ushort)0); // last mod date
        bw.Write((uint)0); // crc32
        bw.Write((uint)(content.Length + 12)); // compressed size (content + encryption header)
        bw.Write((uint)(content.Length + 12)); // uncompressed size
        bw.Write((ushort)entryName.Length);
        bw.Write((ushort)0); // extra field length

        var nameBytes = Encoding.UTF8.GetBytes(entryName);
        bw.Write(nameBytes);

        // Encryption header (12 bytes)
        var encHeader = new byte[12];
        new Random(42).NextBytes(encHeader);
        bw.Write(encHeader);

        // Content (encrypted - just raw bytes for testing)
        var contentBytes = Encoding.UTF8.GetBytes(content);
        bw.Write(contentBytes);

        // Central directory
        var cdOffset = (uint)fs.Position;
        bw.Write(0x02014B50); // central directory signature
        bw.Write((ushort)20); // version made by
        bw.Write((ushort)20); // version needed
        bw.Write((ushort)1); // general purpose bit flag (encrypted)
        bw.Write((ushort)0); // compression method
        bw.Write((ushort)0); // last mod time
        bw.Write((ushort)0); // last mod date
        bw.Write((uint)0); // crc32
        bw.Write((uint)(content.Length + 12)); // compressed size
        bw.Write((uint)(content.Length + 12)); // uncompressed size
        bw.Write((ushort)nameBytes.Length);
        bw.Write((ushort)0); // extra field length
        bw.Write((ushort)0); // file comment length
        bw.Write((ushort)0); // disk number start
        bw.Write((ushort)0); // internal file attributes
        bw.Write((uint)0); // external file attributes
        bw.Write((uint)0); // relative offset of local header
        bw.Write(nameBytes);

        var cdSize = (uint)(fs.Position - cdOffset);

        // End of central directory
        bw.Write(0x06054B50); // end of central directory signature
        bw.Write((ushort)0); // disk number
        bw.Write((ushort)0); // disk number with central directory
        bw.Write((ushort)1); // total entries on disk
        bw.Write((ushort)1); // total entries
        bw.Write(cdSize); // central directory size
        bw.Write(cdOffset); // central directory offset
        bw.Write((ushort)0); // comment length
    }

    private static string GetSevenZipPath(FileExtractorService service)
    {
        var field = typeof(FileExtractorService).GetField("_sevenZipExePath",
            BindingFlags.NonPublic | BindingFlags.Instance)!;
        return (string?)field.GetValue(service) ?? string.Empty;
    }

    private static async Task<int> RunSevenZipAsync(string executablePath, string[] arguments)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        process.Start();
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await Task.WhenAll(stdoutTask, stderrTask);
        return process.ExitCode;
    }

    /// <summary>
    /// Raises the single LZMA2 coder's dictionary property in an uncompressed 7z header
    /// and recomputes both header CRCs, producing an archive that 7-Zip reads but
    /// SharpCompress rejects with the internal InvalidParamException.
    /// </summary>
    private static bool PatchLzma2DictionaryProperty(string archivePath, byte property)
    {
        var bytes = File.ReadAllBytes(archivePath);
        if (bytes.Length < 32) return false;

        var nextOffset = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(0x0C));
        var nextSize = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(0x14));
        if (nextOffset > int.MaxValue || nextSize > int.MaxValue) return false;

        var headerStart = 32 + (int)nextOffset;
        if (headerStart < 32 || headerStart + (int)nextSize > bytes.Length) return false;

        // Single-coder LZMA2 folder: kUnPackInfo, kFolder, one folder, external=0,
        // one coder with the method ID and one property byte, method 0x21 (LZMA2).
        ReadOnlySpan<byte> folderMarker = [0x07, 0x0B, 0x01, 0x00, 0x01, 0x21, 0x21, 0x01];
        var header = bytes.AsSpan(headerStart, (int)nextSize);
        var markerIndex = header.IndexOf(folderMarker);
        if (markerIndex < 0) return false;

        var propertyIndex = headerStart + markerIndex + folderMarker.Length;
        if (propertyIndex >= bytes.Length) return false;
        bytes[propertyIndex] = property;

        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0x1C),
            ComputeCrc32(bytes.AsSpan(headerStart, (int)nextSize)));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0x08), ComputeCrc32(bytes.AsSpan(0x0C, 20)));

        File.WriteAllBytes(archivePath, bytes);
        return true;
    }

    private static uint ComputeCrc32(ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
            }
        }

        return ~crc;
    }

    #endregion

    #region Cloud File Hydration Tests

    [Fact]
    public void IsCloudFileProviderErrorChecksInnerExceptionChain()
    {
        var outer = new IOException("wrapper", new IOException("The cloud file provider is not running"));

        Assert.True(FileExtractorService.IsCloudFileProviderError(outer));
        Assert.False(FileExtractorService.IsCloudFileProviderError(new IOException("disk full")));
        Assert.False(FileExtractorService.IsCloudFileProviderError(null));
    }

    [Fact]
    public async Task EnsureCloudFileHydratedAsyncCanceledTokenPropagatesCancellation()
    {
        var file = Path.Combine(_tempDir, "cloud.bin");
        await File.WriteAllTextAsync(file, "data");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var service = CreateService();
        var method = typeof(FileExtractorService).GetMethod("EnsureCloudFileHydratedAsync",
            BindingFlags.NonPublic | BindingFlags.Instance)!;

        var task = (Task<bool>)method.Invoke(service, [file, cts.Token])!;

        // Cancellation must not be misreported as a hydration failure (which would surface
        // as a bogus "cloud file provider is not running" error).
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    #endregion

    #region Disk Space Check Tests

    [Fact]
    public void GetInsufficientSpaceMessageReturnsNullWhenUnbufferedDataFits()
    {
        const long totalSize = 1L * 1024 * 1024 * 1024;

        // The safety margin is preferred, not mandatory: a drive with room for the
        // uncompressed data must not be rejected because the margin does not fit too.
        Assert.Null(FileExtractorService.GetInsufficientSpaceMessage(totalSize, totalSize, "game.zip"));
        Assert.Null(FileExtractorService.GetInsufficientSpaceMessage(totalSize + 1, totalSize, "game.zip"));
    }

    [Fact]
    public void GetInsufficientSpaceMessageReportsExactSizesWhenDataDoesNotFit()
    {
        const long totalSize = 1L * 1024 * 1024 * 1024;

        var message = FileExtractorService.GetInsufficientSpaceMessage(totalSize - 1, totalSize, "game.zip");

        Assert.NotNull(message);
        Assert.Contains("Required:", message, StringComparison.Ordinal);
        Assert.Contains("Available:", message, StringComparison.Ordinal);
        Assert.Contains("safety buffer", message, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region Device Readiness Tests

    [Fact]
    public async Task ExtractArchiveAsyncNotReadyDriveLogsInformationWithoutWarning()
    {
        // ERROR_NOT_READY cannot be simulated on Unix (DriveInfo uses mount points), and
        // creating a real unready device is not possible in a unit test. Use an unused
        // Windows drive letter instead; GetDrives() does not list it, so IsReady is false.
        if (!OperatingSystem.IsWindows()) return;

        var usedDriveLetters = DriveInfo.GetDrives()
            .Select(static drive => char.ToUpperInvariant(drive.Name[0]))
            .ToHashSet();
        var freeDriveLetter = Enumerable.Range('D', 'Z' - 'D' + 1)
            .Select(static value => (char)value)
            .FirstOrDefault(letter => !usedDriveLetters.Contains(letter));
        if (freeDriveLetter == '\0') return;

        var service = CreateService();
        var archivePath = $"{freeDriveLetter}:\\missing\\archive.zip";
        var outputDirectory = Path.Combine(_tempDir, "not_ready_out");

        var exception = await Assert.ThrowsAsync<IOException>(() =>
            service.ExtractArchiveAsync(archivePath, outputDirectory, CancellationToken.None));

        Assert.Contains("not ready", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(_logger.HasMessage(LogEventLevel.Information, "not ready"));
        Assert.DoesNotContain(_logger.Events, e => e.Level >= LogEventLevel.Warning);
    }

    #endregion
}
