using System.Buffers;
using CHDSharp;
using CHDSharp.Models;
using Serilog;
using XISOSharp;
using XISOSharp.Models;
using XISOStudio.Interfaces;
using XISOStudio.Models;
using ZArchiveSharp;

namespace XISOStudio.Services;

/// <summary>
/// Decompresses CISO/CSO, CCI, ZAR, Xbox DVD CHD and GOD/SVOD images back into plain ISO
/// sector images with the XISOSharp and CHDSharp libraries.
/// </summary>
public sealed class ImageConversionService : IImageConversionService
{
    /// <summary>Buffer size used when copying a decompressed stream to the output ISO.</summary>
    private const int CopyBufferSize = 1 << 20;

    /// <summary>Decompressed hunks kept by the CHD reader while copying.</summary>
    private const int HunkCacheSize = 32;

    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageConversionService"/> class.
    /// </summary>
    /// <param name="logger">Logger used for diagnostics.</param>
    public ImageConversionService(ILogger logger)
    {
        _logger = logger.ForContext<ImageConversionService>();
    }

    /// <inheritdoc/>
    public async Task<FileProcessingStatus> DecompressToIsoAsync(string inputFile, string outputFolder,
        string outputFileName, bool checkIntegrity, IProgress<BatchOperationProgress> progress,
        CancellationToken token)
    {
        var fileName = Path.GetFileName(inputFile);
        _logger.Information("Decompressing '{FileName}' to ISO...", fileName);

        if (!File.Exists(inputFile))
        {
            _logger.Information("Input file not found: {InputFile}", inputFile);
            return FileProcessingStatus.Failed;
        }

        // A misnamed STFS package must not be mistaken for a plain ISO: it is a
        // file table, not a sector image, and belongs in the Convert view.
        if (StfsSupport.IsStfsPackageShareAware(inputFile))
        {
            _logger.Information(
                "'{FileName}' is an XBLA/XBLIG STFS package, not a compressed sector image. " +
                "Use the Convert tab to convert it to ISO.", fileName);
            return FileProcessingStatus.Failed;
        }

        // Plain images are already the target format. Split ISO sets (.1.iso + .2.iso...)
        // are logical images and must go through the copy path instead of being skipped.
        if (SupportedFiles.IsIso(inputFile) &&
            !inputFile.EndsWith(".1.iso", StringComparison.OrdinalIgnoreCase))
        {
            _logger.Information("'{FileName}' is already a plain ISO image; skipping decompression.", fileName);
            return FileProcessingStatus.Skipped;
        }

        outputFileName = Path.GetFileName(outputFileName);
        string outputPath;
        try
        {
            outputPath = Path.Combine(outputFolder, outputFileName);
            if (XisoPaths.AreSamePath(inputFile, outputPath))
            {
                _logger.Information("The output file would overwrite the source file for '{FileName}'. " +
                                    "Please choose a different output folder.", fileName);
                return FileProcessingStatus.Failed;
            }
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException
                                       or UnauthorizedAccessException)
        {
            _logger.Information(ex, "Could not prepare the decompression of '{FileName}': {Reason}", fileName,
                ex.Message);
            return FileProcessingStatus.Failed;
        }

        try
        {
            Directory.CreateDirectory(outputFolder);
        }
        catch (Exception ex)
        {
            _logger.Information(ex, "Could not create the output folder '{OutputFolder}'", outputFolder);
            return FileProcessingStatus.Failed;
        }

        // Refuse a FAT32 destination before writing gigabytes: the library would
        // only surface the OS file-too-large error after the copy reached 4 GB.
        string? sizeLimitError = CheckOutputFileSizeLimit(inputFile, outputPath, fileName);
        if (sizeLimitError != null)
        {
            _logger.Information("{Message:l}", sizeLimitError);
            return FileProcessingStatus.Failed;
        }

        if (File.Exists(outputPath) &&
            !await PathHelper.TryDeleteExistingFileWithRetryAsync(outputPath, _logger, token))
        {
            return FileProcessingStatus.Failed;
        }

        return await Task.Run(
            () => DecompressCore(inputFile, outputPath, checkIntegrity, progress, token), token);
    }

    /// <summary>
    /// Returns an actionable message when the output folder is on a FAT32 volume
    /// that cannot store the decompressed image; otherwise <c>null</c>.
    /// </summary>
    /// <param name="inputFile">Path of the compressed or container image.</param>
    /// <param name="outputPath">Full path of the ISO to produce.</param>
    /// <param name="fileName">Display name used in the message.</param>
    /// <returns>An actionable message, or <c>null</c> when the output can hold the image.</returns>
    private string? CheckOutputFileSizeLimit(string inputFile, string outputPath, string fileName)
    {
        // A CHD's decompressed size is not known until it is read; the host error
        // catch below still covers that case.
        if (Path.GetExtension(inputFile).Equals(".chd", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        XisoImageSourceInfo? sourceInfo;
        try
        {
            sourceInfo = XisoImageSource.TryDetect(inputFile, FileShare.ReadWrite, out var detected)
                ? detected
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                                       or ArgumentException)
        {
            _logger.Debug(ex, "Could not inspect the source size for '{InputFile}'", inputFile);
            return null;
        }

        if (sourceInfo is null)
        {
            return null;
        }

        try
        {
            var fullPath = Path.GetFullPath(outputPath);
            if (PathHelper.IsUncPath(fullPath)) return null;

            var root = PathHelper.GetVolumeRoot(fullPath);
            if (string.IsNullOrEmpty(root)) return null;

            var drive = new DriveInfo(root);
            if (drive.IsReady &&
                (drive.DriveFormat.Equals("FAT32", StringComparison.OrdinalIgnoreCase) ||
                 drive.DriveFormat.Equals("vfat", StringComparison.OrdinalIgnoreCase)) &&
                sourceInfo.Length > (4L * 1024 * 1024 * 1024) - 1)
            {
                return $"The output drive '{drive.Name}' uses FAT32, which cannot store files larger than 4 GB. " +
                       $"'{fileName}' decompresses to {Formatter.FormatBytes(sourceInfo.Length)}. " +
                       "Please choose an NTFS or exFAT formatted output drive.";
            }
        }
        catch (Exception ex)
        {
            // Pre-check failures are non-fatal; the decompressor surfaces real
            // errors if the write still fails.
            _logger.Debug(ex, "Could not check the output drive for '{OutputPath}'", outputPath);
        }

        return null;
    }

    /// <summary>
    /// Dispatches on the detected container and decompresses it to <paramref name="outputPath"/>.
    /// </summary>
    /// <param name="inputFile">Path of the compressed or container image.</param>
    /// <param name="outputPath">Full path of the ISO to produce.</param>
    /// <param name="checkIntegrity">Whether to audit the produced ISO.</param>
    /// <param name="progress">Receives progress updates.</param>
    /// <param name="token">Token that cancels the operation.</param>
    /// <returns>The outcome of the decompression.</returns>
    private FileProcessingStatus DecompressCore(string inputFile, string outputPath, bool checkIntegrity,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        var fileName = Path.GetFileName(inputFile);

        try
        {
            var extension = Path.GetExtension(inputFile);
            if (extension.Equals(".chd", StringComparison.OrdinalIgnoreCase))
            {
                progress.Report(new BatchOperationProgress { StatusText = "Decompressing CHD to ISO..." });
                CopyChdToIso(inputFile, outputPath, progress, token);
            }
            else if (extension.Equals(".zar", StringComparison.OrdinalIgnoreCase))
            {
                progress.Report(new BatchOperationProgress { StatusText = "Unpacking ZAR to ISO..." });
                using var libraryScope = XisoLibraryScope.Enter();
                if (!ConvertZarToIsoShared(inputFile, outputPath, fileName, progress, token))
                {
                    DeletePartialOutput(outputPath);
                    return FileProcessingStatus.Failed;
                }
            }
            else
            {
                var source = XisoImageSource.TryDetect(inputFile, FileShare.ReadWrite, out var info) ? info : null;
                if (source is null)
                {
                    throw new InvalidDataException($"Not a supported Xbox image: {inputFile}");
                }

                progress.Report(new BatchOperationProgress
                {
                    StatusText = source.Format switch
                    {
                        XisoImageFormat.Ciso or XisoImageFormat.SplitCiso => "Decompressing CSO to ISO...",
                        XisoImageFormat.Cci or XisoImageFormat.SplitCci => "Decompressing CCI to ISO...",
                        _ => "Copying image to ISO..."
                    }
                });

                // XisoImageSource covers plain/split ISO, CISO, CCI and GOD/SVOD through
                // one shared read-only decompressed stream, so a writer holding the source
                // does not make decompression fail.
                using var sourceStream = XisoImageSource.OpenRead(inputFile, FileShare.ReadWrite);
                CopyStreamToIso(sourceStream, outputPath, progress, token);
            }

            if (!File.Exists(outputPath))
            {
                _logger.Information("No ISO output was produced for '{FileName}'.", fileName);
                return FileProcessingStatus.Failed;
            }

            if (checkIntegrity)
            {
                _logger.Information("Verifying output ISO integrity...");
                var audit = XisoReader.AuditXiso(outputPath, requireOptimizedTag: false);
                if (!audit.IsValid)
                {
                    _logger.Information("Output ISO failed structural validation: {Issues}",
                        string.Join("; ", audit.Issues));
                    DeletePartialOutput(outputPath);
                    return FileProcessingStatus.Failed;
                }

                _logger.Information("Output ISO passed validation ({FilesChecked} files, {DirsChecked} directories).",
                    audit.FilesChecked, audit.DirsChecked);
            }

            _logger.Information("Successfully converted '{FileName}' to ISO format.", fileName);
            return FileProcessingStatus.Converted;
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Decompression of '{FileName}' was canceled. Cleaning up partial output...", fileName);
            DeletePartialOutput(outputPath);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsFileTooLargeError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The output ISO is too large for the destination filesystem while decompressing '{FileName}'.\n\n" +
                "The destination cannot store a single file of this size (FAT32, for example, is limited to 4 GB). " +
                "Please choose an output folder on a filesystem that supports large files, then try again.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (PathHelper.IsDiskSpaceError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Not enough disk space to decompress '{FileName}'", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDeviceNotReadyError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The drive or device is not ready while decompressing '{FileName}'.\n\n" +
                "Reconnect the drive or insert the media, then try again.", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDeviceIoError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The drive reported a hardware I/O error while decompressing '{FileName}'.\n\n" +
                "This usually means the source or output drive is failing, was disconnected, or has a hardware problem.\n" +
                "Please check the drive connection and health (e.g. run chkdsk), then try again.", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsNetworkError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Network error while decompressing '{FileName}'.\n\n" +
                                    "Please try:\n" +
                                    "1. Check that the network drive is still connected and accessible\n" +
                                    "2. Copy the file to a local drive before processing\n" +
                                    "3. Check your network connection stability", fileName);
            throw;
        }
        catch (DirectoryNotFoundException ex)
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Drive or path not found for '{FileName}'.\n\n" +
                                    "Please check that the drive is connected and the path exists.", fileName);
            throw;
        }
        catch (UnauthorizedAccessException ex)
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Access denied while decompressing '{FileName}'.\n\n" +
                                    "The output folder may be write-protected or require administrator rights.\n" +
                                    "Please choose a different output folder or run the application as administrator.",
                fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsMissingApplicationComponentError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "A required image engine component could not be loaded while decompressing '{FileName}'. " +
                "The application files may be incomplete or damaged; please reinstall XISO Studio.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsInvalidImageError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "Failed to decompress '{FileName}'. The file may not be a valid Xbox/Xbox 360 image or may be corrupt.",
                fileName);
            return FileProcessingStatus.InvalidInput;
        }
        catch (Exception ex) when (PathHelper.IsFileInUseError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "Could not decompress '{FileName}' because the file is in use by another process. " +
                "Close any program that has the image open and try again.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ex is IOException or PathTooLongException or NotSupportedException
                                       or ArgumentException)
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "Could not decompress '{FileName}' due to a host file-system condition: {Reason}",
                fileName, ex.Message);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex)
        {
            DeletePartialOutput(outputPath);
            _logger.Error(ex, "Failed to decompress '{FileName}'", fileName);
            return FileProcessingStatus.Failed;
        }
    }

    /// <summary>
    /// Unpacks a ZAR archive (opened with write sharing) into a temporary tree and packs it as
    /// an optimized XISO, mirroring <c>XisoZarchive.ConvertZarToIso</c> without the library's
    /// default non-shared file open. The scope disables media-enable patching for decompression.
    /// </summary>
    /// <param name="inputFile">Path of the ZAR archive.</param>
    /// <param name="outputPath">Full path of the ISO to produce.</param>
    /// <param name="fileName">Display name used in log messages.</param>
    /// <param name="progress">Receives progress updates.</param>
    /// <param name="token">Token that cancels the operation.</param>
    /// <returns><c>true</c> when the ISO was produced; otherwise <c>false</c>.</returns>
    private bool ConvertZarToIsoShared(string inputFile, string outputPath, string fileName,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"xiso_zar_{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(tempDir);
            using (var reader = ZarSupport.OpenSharedOrThrow(inputFile))
            {
                ExtractZarNode(reader, ZArchiveReader.RootNode, tempDir, token, 0);
            }

            var packResult = XisoWriter.PackFromDirectory(tempDir, outputPath, excludePatterns: null,
                progressCallback: null, token, CreateProgressAdapter(progress));
            if (packResult != 0 || !File.Exists(outputPath))
            {
                _logger.Information("XISOSharp could not pack '{FileName}' from ZAR to ISO (result code {ResultCode}).",
                    fileName, packResult);
                return false;
            }

            return true;
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Could not delete temporary ZAR extraction folder '{TempDir}'", tempDir);
            }
        }
    }

    /// <summary>
    /// Recursively copies a ZAR directory tree into a temporary folder, skipping unsafe names
    /// and bounding recursion depth like the library extractor.
    /// </summary>
    /// <param name="reader">Open ZAR reader.</param>
    /// <param name="node">Node handle to extract.</param>
    /// <param name="destinationDirectory">Destination directory on disk.</param>
    /// <param name="token">Token that cancels extraction.</param>
    /// <param name="depth">Current recursion depth.</param>
    private static void ExtractZarNode(ZArchiveReader reader, uint node, string destinationDirectory,
        CancellationToken token,
        // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
        int depth)
    {
        if (depth > 64)
        {
            throw new InvalidDataException($"ZArchive directory depth exceeds 64 at '{destinationDirectory}'.");
        }

        var count = reader.GetDirEntryCount(node);
        for (uint i = 0; i < count; i++)
        {
            token.ThrowIfCancellationRequested();
            if (!reader.TryGetDirEntry(node, i, out var childNode, out var entry))
            {
                throw new InvalidDataException($"Invalid ZArchive directory entry in '{destinationDirectory}'.");
            }

            if (!PathHelper.IsSafeFileNameComponent(entry.Name))
            {
                continue;
            }

            var childPath = Path.Combine(destinationDirectory, entry.Name);
            if (entry.IsDirectory)
            {
                Directory.CreateDirectory(childPath);
                ExtractZarNode(reader, childNode, childPath, token, depth + 1);
                continue;
            }

            if (entry.Size > long.MaxValue)
            {
                throw new InvalidDataException($"ZArchive entry '{entry.Name}' is too large to extract.");
            }

            using var source = reader.OpenRead(childNode);
            using var destination = new FileStream(childPath, FileMode.Create, FileAccess.Write, FileShare.None,
                1 << 20, FileOptions.SequentialScan);
            CopyStreamToFile(source, destination, entry.Size, entry.Name, token);
        }
    }

    /// <summary>Copies a decompressed file stream to a destination directory/file stream.</summary>
    /// <param name="source">Source stream.</param>
    /// <param name="destination">Destination stream.</param>
    /// <param name="expectedSize">Declared uncompressed size of the archive entry.</param>
    /// <param name="entryName">Entry name used in corruption diagnostics.</param>
    /// <param name="token">Token that cancels the copy.</param>
    private static void CopyStreamToFile(Stream source, Stream destination, ulong expectedSize,
        string entryName, CancellationToken token)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(CopyBufferSize);
        try
        {
            ulong copied = 0;
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                token.ThrowIfCancellationRequested();
                copied += (ulong)read;
                if (copied > expectedSize)
                {
                    throw new InvalidDataException(
                        $"ZArchive entry '{entryName}' produced more data than its declared size ({expectedSize} bytes).");
                }

                destination.Write(buffer, 0, read);
            }

            if (copied != expectedSize)
            {
                // ZArchiveReader reports corrupt/unreadable blocks as a short read rather than
                // throwing; refuse to pack silently truncated file data into the output ISO.
                throw new InvalidDataException(
                    $"ZArchive entry '{entryName}' is truncated: expected {expectedSize} bytes, got {copied}.");
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// Copies a decompressed logical image stream to the destination ISO, reporting 1% steps.
    /// </summary>
    /// <param name="source">Decompressed logical image stream.</param>
    /// <param name="outputPath">Full path of the ISO to produce.</param>
    /// <param name="progress">Receives progress updates.</param>
    /// <param name="token">Token that cancels the copy.</param>
    private static void CopyStreamToIso(Stream source, string outputPath,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        using var destination = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None,
            CopyBufferSize, FileOptions.SequentialScan);

        var buffer = ArrayPool<byte>.Shared.Rent(CopyBufferSize);
        try
        {
            var total = source.Length;
            long copied = 0;
            var lastPercent = -1;

            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                token.ThrowIfCancellationRequested();
                destination.Write(buffer, 0, read);
                copied += read;

                if (total <= 0) continue;

                var percent = (int)Math.Clamp(copied * 100 / total, 0, 100);
                if (percent <= lastPercent) continue;

                lastPercent = percent;
                progress.Report(new BatchOperationProgress { StatusText = $"Decompressing: {percent}%" });
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// Copies a CHD's decompressed image to the destination ISO with read-ahead enabled.
    /// </summary>
    /// <param name="inputFile">Path of the CHD image.</param>
    /// <param name="outputPath">Full path of the ISO to produce.</param>
    /// <param name="progress">Receives progress updates.</param>
    /// <param name="token">Token that cancels the copy.</param>
    private static void CopyChdToIso(string inputFile, string outputPath,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        // Only Xbox DVD images are supported, matching the explorer and integrity test. Open
        // the CHD with read/write sharing so a writer holding it does not block decompression.
        var openError = ChdSupport.OpenShared(inputFile, token, out var chd);
        if (openError != ChdError.Chderrnone || chd is null)
        {
            throw new InvalidDataException($"Not a valid CHD image ({openError.GetMessage()}): {inputFile}");
        }

        var classification = ChdSupport.Classify(chd);
        if (!string.Equals(classification, "dvd", StringComparison.Ordinal))
        {
            chd.Dispose();
            var reason = classification ?? "unknown media type";
            throw new InvalidDataException($"CHD image is not an Xbox DVD image ({reason}): {inputFile}");
        }

        chd.ConfigureCache(HunkCacheSize);
        // CHDSharp 1.7.3's background read-ahead intermittently returns corrupt hunks under
        // concurrent load (Chderrinvaliddata/Chderrdecompressionerror), so it stays disabled;
        // the multi-hunk cache still avoids re-decompressing revisited hunks.
        chd.ConfigureReadAhead(0);

        var streamError = ChdFile.OpenAsStream(chd, ownsChd: true, out var stream);
        if (streamError != ChdError.Chderrnone)
        {
            chd.Dispose();
            throw new InvalidDataException($"Not a valid CHD image ({streamError.GetMessage()}): {inputFile}");
        }

        using (stream)
        using (var destination = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None,
                   CopyBufferSize, FileOptions.SequentialScan))
        {
            var buffer = ArrayPool<byte>.Shared.Rent(CopyBufferSize);
            try
            {
                var total = stream.Length;
                long copied = 0;
                var lastPercent = -1;

                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    token.ThrowIfCancellationRequested();
                    destination.Write(buffer, 0, read);
                    copied += read;

                    if (total <= 0) continue;

                    var percent = (int)Math.Clamp(copied * 100 / total, 0, 100);
                    if (percent <= lastPercent) continue;

                    lastPercent = percent;
                    progress.Report(new BatchOperationProgress { StatusText = $"Decompressing CHD: {percent}%" });
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
    }

    /// <summary>
    /// Adapts XISOSharp decompression progress to batch status text, reporting at 5% steps.
    /// </summary>
    /// <param name="progress">Receives the converted progress updates.</param>
    /// <returns>An adapter that reports decompression progress to the batch.</returns>
    private static IProgress<ProgressInfo> CreateProgressAdapter(IProgress<BatchOperationProgress> progress)
    {
        var lastPercent = -1;

        return new SynchronousProgress<ProgressInfo>(info =>
        {
            switch (info.Type)
            {
                case ProgressInfoType.FileProgress:
                    if (info.Count <= 0) break;
                    var percent = (int)Math.Clamp(info.Size * 100 / info.Count, 0, 100);
                    if (percent < lastPercent + 5 && percent < 100) break;
                    lastPercent = percent;
                    progress.Report(new BatchOperationProgress { StatusText = $"Decompressing: {percent}%" });
                    break;
                case ProgressInfoType.FileCount:
                    progress.Report(new BatchOperationProgress
                        { StatusText = $"Decompressing {info.Count:N0} file(s)..." });
                    break;
                case ProgressInfoType.FinishedPacking:
                    progress.Report(new BatchOperationProgress { StatusText = "Finalizing output..." });
                    break;
            }
        });
    }

    /// <summary>
    /// Deletes a partially written output file, ignoring failures because the error has
    /// already been reported to the user.
    /// </summary>
    /// <param name="path">Path of the partial output file; ignored when null or empty.</param>
    private void DeletePartialOutput(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex)
        {
            // Cleanup failure is non-fatal; the error is already reported to the user
            _logger.Debug(ex, "Could not delete partial output file '{Path}'", path);
        }
    }
}
