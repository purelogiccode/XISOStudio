using XISOStudio.Interfaces;
using XISOStudio.Models;
using Serilog;
using XISOSharp;
using XISOSharp.Models;
using ZArchiveSharp.Pipeline;

namespace XISOStudio.Services;

/// <summary>
/// Converts Xbox ISO images to optimized XISO, ZAR (ZArchive/zstd), or CSO (compressed ISO)
/// using the XISOSharp library. All encoding/decoding work is delegated to the library;
/// no external conversion binaries are used.
/// </summary>
public class XisoSharpService : IXisoSharpService
{
    /// <summary>
    /// CISO compression level 9: LZ4 acceleration 1 — byte-identical output to
    /// <c>xdvdfs compress</c> and the smallest CISO the library can produce.
    /// </summary>
    private const int CsoCompressionLevel = 9;

    /// <summary>
    /// CCI compression level 9: fast LZ4 with acceleration 1, matching the CISO default.
    /// Levels 10-12 select the slower high-compression encoder.
    /// </summary>
    private const int CciCompressionLevel = 9;

    /// <summary>Logger used for diagnostics.</summary>
    private readonly ILogger _logger;

    /// <summary>Resolves temporary directories based on free disk space.</summary>
    private readonly IDiskMonitorService _diskMonitorService;

    /// <summary>Compares each converted output against its source image.</summary>
    private readonly IConversionValidationService _conversionValidationService;

    /// <summary>
    /// Initializes a new instance of the <see cref="XisoSharpService"/> class.
    /// </summary>
    /// <param name="logger">Logger used for diagnostics.</param>
    /// <param name="diskMonitorService">Resolves temporary directories based on free disk space.</param>
    /// <param name="conversionValidationService">Compares each converted output against its source image.</param>
    public XisoSharpService(ILogger logger, IDiskMonitorService diskMonitorService,
        IConversionValidationService conversionValidationService)
    {
        _logger = logger.ForContext<XisoSharpService>();
        _diskMonitorService = diskMonitorService;
        _conversionValidationService = conversionValidationService;
    }

    /// <summary>
    /// Converts <paramref name="inputFile"/> and writes the result into <paramref name="outputFolder"/>
    /// using <paramref name="outputFileName"/> in the requested <paramref name="outputFormat"/>. The
    /// caller supplies the name explicitly so the result always matches the user-visible original
    /// file name, even when the input is a temporary working copy.
    /// </summary>
    /// <param name="inputFile">Path of the source image to convert.</param>
    /// <param name="outputFolder">Folder where the converted file is written.</param>
    /// <param name="outputFileName">File name to use for the converted output.</param>
    /// <param name="outputFormat">The format to convert to.</param>
    /// <param name="skipSystemUpdate">Whether to remove the $SystemUpdate folder from the output image.</param>
    /// <param name="checkIntegrity">Whether to validate the source or output image structure.</param>
    /// <param name="progress">Receives progress updates during the conversion.</param>
    /// <param name="token">Token used to cancel the conversion.</param>
    /// <param name="applyMediaPatch">
    /// Whether to apply the deterministic <c>.xbe</c> media-enable patch (extract-xiso compatible).
    /// </param>
    /// <returns>The outcome of the conversion.</returns>
    public async Task<FileProcessingStatus> ConvertIsoAsync(string inputFile, string outputFolder,
        string outputFileName, OutputFormat outputFormat, bool skipSystemUpdate, bool checkIntegrity,
        IProgress<BatchOperationProgress> progress, CancellationToken token, bool applyMediaPatch = false)
    {
        var fileName = Path.GetFileName(inputFile);
        _logger.Information(
            "Converting '{FileName}' to {OutputFormat} using XISOSharp (XBE media-enable patch: {MediaPatch})...",
            fileName, outputFormat, applyMediaPatch ? "enabled" : "disabled");

        if (!File.Exists(inputFile))
        {
            _logger.Information("Input file not found: {InputFile}", inputFile);
            return FileProcessingStatus.Failed;
        }

        outputFileName = Path.GetFileName(outputFileName);
        bool isStfsPackage = StfsSupport.IsStfsPackageShareAware(inputFile);

        string outputPath;
        try
        {
            outputPath = Path.Combine(outputFolder, outputFileName);

            // XISOSharp reads the source and writes the output directly; converting a file
            // onto itself would destroy the source.
            if (XisoPaths.AreSamePath(inputFile, outputPath))
            {
                _logger.Information("The output file would overwrite the source file for '{FileName}'. " +
                                    "Please choose a different output folder.", fileName);
                return FileProcessingStatus.Failed;
            }

            // XISO output skips images that are already optimized - unless $SystemUpdate must be
            // stripped or the XBE media-enable patch must be applied, both of which require a
            // rewrite. Compressed formats still have to pack those images (the container is what
            // changes).
            if (outputFormat == OutputFormat.Xiso && !isStfsPackage && !skipSystemUpdate &&
                !applyMediaPatch && XisoReader.IsOptimizedImage(inputFile))
            {
                _logger.Information("'{FileName}' is already an optimized XISO. Skipping conversion.", fileName);
                return FileProcessingStatus.AlreadyOptimized;
            }

            var inputFileSize = new FileInfo(inputFile).Length;
            var outputCheck = CheckOutputDrive(inputFile, inputFileSize, outputFolder, outputFormat);
            if (outputCheck != null)
            {
                _logger.Information("{Message:l}", outputCheck);
                return FileProcessingStatus.Failed;
            }
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException
                                       or UnauthorizedAccessException)
        {
            // The source vanished or cannot be accessed between the existence check and
            // the size/probe queries. That is an input/environmental condition, not an
            // application defect, so it must stay below the bug-report threshold.
            _logger.Information(ex, "Could not prepare the conversion of '{FileName}': {Reason}", fileName,
                ex.Message);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsEnvironmentalIoError(ex) || PathHelper.IsFileInUseError(ex))
        {
            _logger.Information(ex, "Could not prepare the conversion of '{FileName}' due to a file-system condition: {Reason}",
                fileName, ex.Message);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to prepare the conversion of '{FileName}'", fileName);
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

        // Remove any pre-existing output so the conversion starts from a clean file. This runs
        // only after the already-optimized check above, so skipping a file never deletes an
        // existing result in the output folder. A file locked by another process (an emulator
        // playing the previous result, antivirus, Explorer preview) is environmental and must
        // not generate an automatic bug report.
        if (File.Exists(outputPath) &&
            !await PathHelper.TryDeleteExistingFileWithRetryAsync(outputPath, _logger, token))
        {
            return FileProcessingStatus.Failed;
        }

        return await Task.Run(
            () => outputFormat switch
            {
                OutputFormat.Zar => ConvertToCompressedCore(OutputFormat.Zar, inputFile, outputPath,
                    skipSystemUpdate, checkIntegrity, applyMediaPatch, progress, token),
                OutputFormat.Cso => ConvertToCompressedCore(OutputFormat.Cso, inputFile, outputPath,
                    skipSystemUpdate, checkIntegrity, applyMediaPatch, progress, token),
                OutputFormat.Cci => ConvertToCompressedCore(OutputFormat.Cci, inputFile, outputPath,
                    skipSystemUpdate, checkIntegrity, applyMediaPatch, progress, token),
                OutputFormat.Xiso => ConvertToXisoCore(inputFile, outputFolder, outputPath, skipSystemUpdate,
                    checkIntegrity, applyMediaPatch, progress, token),
                // CHD encoding lives in IChdService; failing loudly prevents a mis-routed
                // call from silently producing an XISO file under a .chd name.
                _ => throw new ArgumentOutOfRangeException(nameof(outputFormat), outputFormat,
                    "Only XISO, ZAR, CSO, and CCI are handled by IXisoSharpService; CHD is handled by IChdService.")
            }, token);
    }

    /// <summary>
    /// Rewrites an image to an optimized XISO, optionally removing the $SystemUpdate folder
    /// and validating the output structure.
    /// </summary>
    /// <param name="inputFile">Path of the source image to convert.</param>
    /// <param name="outputFolder">Folder passed to the library as the output location.</param>
    /// <param name="outputPath">Full path of the converted output file.</param>
    /// <param name="skipSystemUpdate">Whether to remove the $SystemUpdate folder from the output image.</param>
    /// <param name="checkIntegrity">Whether to validate the output image structure.</param>
    /// <param name="applyMediaPatch">Whether to apply the <c>.xbe</c> media-enable patch.</param>
    /// <param name="progress">Receives progress updates during the conversion.</param>
    /// <param name="token">Token used to cancel the conversion.</param>
    /// <returns>The outcome of the conversion.</returns>
    private FileProcessingStatus ConvertToXisoCore(string inputFile, string outputFolder,
        string outputPath, bool skipSystemUpdate, bool checkIntegrity, bool applyMediaPatch,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        var fileName = Path.GetFileName(inputFile);
        bool isStfsPackage = StfsSupport.IsStfsPackageShareAware(inputFile);
        string? outIsoPath = null;

        using var libraryScope = XisoLibraryScope.Enter(_logger, skipSystemUpdate, applyMediaPatch);
        try
        {
            var progressAdapter = CreateRewriteProgressAdapter(progress);

            if (skipSystemUpdate && !isStfsPackage)
            {
                // Rewrite applies the filter to the folder's contents but leaves the folder
                // entry behind in XISOSharp 1.4.1, so use extract+repack for the filter.
                return RepackWithoutSystemUpdate(inputFile, outputPath, checkIntegrity, applyMediaPatch,
                    progress, token);
            }

            // An STFS package is not a sector image; Rewrite converts its file table to an
            // ISO and applies the $SystemUpdate filter itself, so the extract+repack path
            // above cannot be used for it.

            // Pass the computed output name explicitly so the result always matches
            // the path checked above and shown in progress output.
            var result = XisoReader.Rewrite(inputFile, outputFolder, out outIsoPath, token,
                outputName: Path.GetFileName(outputPath), progress: progressAdapter);

            var resultPath = string.IsNullOrEmpty(outIsoPath) ? outputPath : outIsoPath;

            if (result != 0 || !File.Exists(resultPath))
            {
                _logger.Information("XISOSharp could not convert '{FileName}' (result code {ResultCode}).", fileName,
                    result);
                DeletePartialOutput(resultPath);
                return FileProcessingStatus.Failed;
            }

            if (checkIntegrity)
            {
                _logger.Information("Verifying output XISO integrity...");
                var audit = XisoReader.AuditXiso(resultPath);
                if (!audit.IsValid)
                {
                    _logger.Information("Output XISO failed structural validation: {Issues}",
                        string.Join("; ", audit.Issues));
                    DeletePartialOutput(resultPath);
                    return FileProcessingStatus.Failed;
                }

                _logger.Information("Output XISO passed validation ({FilesChecked} files, {DirsChecked} directories).",
                    audit.FilesChecked, audit.DirsChecked);
            }

            // The validator compares two sector images; an STFS source is not one. The
            // output XISO was already audited above, so skip the source-tree comparison.
            if (checkIntegrity && !isStfsPackage &&
                !ValidateConversionOutput(inputFile, resultPath, fileName, systemUpdateRemoved: false,
                    applyMediaPatch))
            {
                DeletePartialOutput(resultPath);
                return FileProcessingStatus.Failed;
            }

            _logger.Information("Successfully converted '{FileName}' to XISO format.", fileName);
            return FileProcessingStatus.Converted;
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Conversion of '{FileName}' was canceled. Cleaning up partial output...", fileName);
            DeletePartialOutput(outIsoPath ?? outputPath);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsFileTooLargeError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex,
                "The output XISO is too large for the destination filesystem while converting '{FileName}'.\n\n" +
                "The destination cannot store a single file of this size (FAT32, for example, is limited to 4 GB). " +
                "Please choose an output folder on a filesystem that supports large files, then try again.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (PathHelper.IsDiskSpaceError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex, "Not enough disk space to convert '{FileName}'", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDeviceNotReadyError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex,
                "The drive or device is not ready while converting '{FileName}'.\n\n" +
                "Reconnect the drive or insert the media, then try again.", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDeviceIoError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex,
                "The drive reported a hardware I/O error while converting '{FileName}'.\n\n" +
                "This usually means the source or output drive is failing, was disconnected, or has a hardware problem.\n" +
                "Please check the drive connection and health (e.g. run chkdsk), then try again.", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsNetworkError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex, "Network error while converting '{FileName}'.\n\n" +
                                    "Please try:\n" +
                                    "1. Check that the network drive is still connected and accessible\n" +
                                    "2. Copy the file to a local drive before processing\n" +
                                    "3. Check your network connection stability", fileName);
            throw;
        }
        catch (DirectoryNotFoundException ex)
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex, "Drive or path not found for '{FileName}'.\n\n" +
                                    "Please check that the drive is connected and the path exists.", fileName);
            throw;
        }
        catch (UnauthorizedAccessException ex)
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            // Permission problems are environmental, not application defects; Warning or
            // higher would auto-upload the failure as a bug report.
            _logger.Information(ex, "Access denied while converting '{FileName}'.\n\n" +
                                    "The output folder may be write-protected or require administrator rights.\n" +
                                    "Please choose a different output folder or run the application as administrator.",
                fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsMissingApplicationComponentError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            // A missing or damaged application assembly is an installation problem, not an
            // image-input problem or an application defect.
            _logger.Information(ex,
                "A required image engine component could not be loaded while converting '{FileName}'. " +
                "The application files may be incomplete or damaged; please reinstall XISO Studio.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsInvalidImageError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex,
                "Failed to convert '{FileName}'. The file may not be a valid Xbox/Xbox 360 ISO image, " +
                "may be corrupt, or contains a file too large for XISO.", fileName);
            return FileProcessingStatus.InvalidInput;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsEnvironmentalIoError(ex) || PathHelper.IsFileInUseError(ex))
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Information(ex, "Could not convert '{FileName}' due to a file-system condition: {Reason}",
                fileName, ex.Message);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex)
        {
            DeletePartialOutput(outIsoPath ?? outputPath);
            _logger.Error(ex, "Failed to convert '{FileName}'", fileName);
            return FileProcessingStatus.Failed;
        }
    }

    /// <summary>
    ///     Repacks an image with the <c>$SystemUpdate</c> folder removed. XISOSharp's own filter
    ///     matches <c>$SystemUpdate</c> as a substring (so it can remove unrelated folders such
    ///     as <c>$SystemUpdateBackup</c>) and Rewrite leaves the folder entry behind. Extract
    ///     without the library filter, remove only directories named exactly <c>$SystemUpdate</c>,
    ///     then repack so only the intended folder is omitted.
    /// </summary>
    /// <param name="inputFile">Path of the source image to repack.</param>
    /// <param name="outputPath">Full path of the converted output file.</param>
    /// <param name="checkIntegrity">Whether to validate the output image structure.</param>
    /// <param name="applyMediaPatch">Whether to apply the <c>.xbe</c> media-enable patch.</param>
    /// <param name="progress">Receives progress updates during the conversion.</param>
    /// <param name="token">Token used to cancel the conversion.</param>
    /// <returns>The outcome of the conversion.</returns>
    private FileProcessingStatus RepackWithoutSystemUpdate(string inputFile, string outputPath,
        bool checkIntegrity, bool applyMediaPatch, IProgress<BatchOperationProgress> progress,
        CancellationToken token)
    {
        var fileName = Path.GetFileName(inputFile);
        string? tempDir = null;

        using var libraryScope = XisoLibraryScope.Enter(removeSystemUpdate: false, mediaEnable: applyMediaPatch);
        try
        {
            // No fallback to the default temp path: ResolveTempDirectory only throws when no
            // local drive has enough space, and the default drive is one of those checked.
            tempDir = PathHelper.ResolveTempDirectory(new FileInfo(inputFile).Length, "XISOStudio_Filter",
                _diskMonitorService);

            Directory.CreateDirectory(tempDir);

            progress.Report(new BatchOperationProgress { StatusText = "Removing $SystemUpdate folder..." });

            var extractResult = XisoReader.UnpackImage(inputFile, tempDir, token,
                progress: CreateRewriteProgressAdapter(progress));
            if (extractResult != 0)
            {
                _logger.Information(
                    "XISOSharp could not unpack '{FileName}' for the $SystemUpdate filter (result code {ResultCode}).",
                    fileName, extractResult);
                return FileProcessingStatus.Failed;
            }

            RemoveExactSystemUpdateDirectories(tempDir);

            var packResult = XisoWriter.PackFromDirectory(tempDir, outputPath, excludePatterns: null,
                progressCallback: null, token, CreateRewriteProgressAdapter(progress));
            if (packResult != 0 || !File.Exists(outputPath))
            {
                _logger.Information(
                    "XISOSharp could not repack '{FileName}' without $SystemUpdate (result code {ResultCode}).",
                    fileName, packResult);
                DeletePartialOutput(outputPath);
                return FileProcessingStatus.Failed;
            }
        }
        finally
        {
            if (tempDir != null)
            {
                try
                {
                    if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Could not delete temporary filter folder '{TempDir}'", tempDir);
                }
            }
        }

        if (checkIntegrity)
        {
            _logger.Information("Verifying output XISO integrity...");
            var audit = XisoReader.AuditXiso(outputPath);
            if (!audit.IsValid)
            {
                _logger.Information("Output XISO failed structural validation: {Issues}",
                    string.Join("; ", audit.Issues));
                DeletePartialOutput(outputPath);
                return FileProcessingStatus.Failed;
            }

            _logger.Information("Output XISO passed validation ({FilesChecked} files, {DirsChecked} directories).",
                audit.FilesChecked, audit.DirsChecked);
        }

        if (checkIntegrity && !ValidateConversionOutput(inputFile, outputPath, fileName, systemUpdateRemoved: true,
                applyMediaPatch))
        {
            DeletePartialOutput(outputPath);
            return FileProcessingStatus.Failed;
        }

        _logger.Information("Successfully converted '{FileName}' to XISO format.", fileName);
        return FileProcessingStatus.Converted;
    }

    /// <summary>
    /// Removes every extracted directory whose name is exactly <c>$SystemUpdate</c> (any depth,
    /// case-insensitive) before repacking. Unlike XISOSharp's substring filter, this leaves
    /// sibling folders such as <c>$SystemUpdateBackup</c> untouched.
    /// </summary>
    /// <param name="extractionRoot">Directory containing the unpacked image tree.</param>
    private void RemoveExactSystemUpdateDirectories(string extractionRoot)
    {
        var directories = Directory
            .EnumerateDirectories(extractionRoot, "*", SearchOption.AllDirectories)
            .Where(static directory => Path.GetFileName(directory)
                .Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(static directory => directory.Length)
            .ToList();

        foreach (var directory in directories)
        {
            if (!Directory.Exists(directory)) continue;

            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Could not remove extracted $SystemUpdate folder '{Directory}'", directory);
            }
        }
    }

    /// <summary>
    /// Produces a ZAR or CSO file. ZAR streams the game-partition file tree straight into
    /// the archive; CSO first rewrites the image to a temporary optimized XISO (CISO has no
    /// partition-aware writer) and compresses that.
    /// </summary>
    /// <param name="outputFormat">The compressed format to produce (ZAR or CSO).</param>
    /// <param name="inputFile">Path of the source image to convert.</param>
    /// <param name="outputPath">Full path of the converted output file.</param>
    /// <param name="skipSystemUpdate">Whether to remove the $SystemUpdate folder from the output image.</param>
    /// <param name="checkIntegrity">Whether to validate the source image structure.</param>
    /// <param name="applyMediaPatch">Whether to apply the <c>.xbe</c> media-enable patch.</param>
    /// <param name="progress">Receives progress updates during the conversion.</param>
    /// <param name="token">Token used to cancel the conversion.</param>
    /// <returns>The outcome of the conversion.</returns>
    private FileProcessingStatus ConvertToCompressedCore(OutputFormat outputFormat, string inputFile,
        string outputPath, bool skipSystemUpdate, bool checkIntegrity, bool applyMediaPatch,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        var fileName = Path.GetFileName(inputFile);
        bool isStfsPackage = StfsSupport.IsStfsPackageShareAware(inputFile);
        var formatName = outputFormat switch
        {
            OutputFormat.Zar => "ZAR",
            OutputFormat.Cso => "CSO",
            OutputFormat.Cci => "CCI",
            _ => outputFormat.ToString()
        };
        string? tempDir = null;
        bool sourceRewritten = false;

        using var libraryScope = XisoLibraryScope.Enter(_logger, skipSystemUpdate, applyMediaPatch);
        try
        {
            if (isStfsPackage)
            {
                // STFS is a file table, not a sector image. Convert it to a temporary
                // optimized ISO first; the rest of the pipeline (CSO/CCI/ZAR) then
                // works on a normal image. Rewrite applies the $SystemUpdate filter.
                tempDir = PathHelper.ResolveTempDirectory(new FileInfo(inputFile).Length,
                    "XISOStudio_Stfs", _diskMonitorService);
                Directory.CreateDirectory(tempDir);

                progress.Report(new BatchOperationProgress
                    { StatusText = "Converting STFS package to ISO..." });

                var stfsResult = XisoReader.Rewrite(inputFile, tempDir, out var rewrittenStfs, token,
                    outputName: "source.iso", progress: CreateRewriteProgressAdapter(progress));
                if (stfsResult != 0 || string.IsNullOrEmpty(rewrittenStfs) || !File.Exists(rewrittenStfs))
                {
                    _logger.Information(
                        "XISOSharp could not convert the STFS package '{FileName}' to ISO (result code {ResultCode}).",
                        fileName, stfsResult);
                    return FileProcessingStatus.Failed;
                }

                inputFile = rewrittenStfs;
                skipSystemUpdate = false; // Rewrite already applied the filter.
                sourceRewritten = true;
            }

            if (outputFormat is OutputFormat.Cso or OutputFormat.Cci)
            {
                // CISO and CCI both compress a plain image stream; rewrite Redump/non-optimized
                // inputs to a temporary optimized XISO first so the archive contains the game
                // partition only and the $SystemUpdate filter applies. Already-optimized inputs
                // are also rewritten when $SystemUpdate must be stripped or the XBE media-enable
                // patch must be applied (neither container has a filter or patch step of its own).
                var sourceForCompression = inputFile;
                if (!XisoReader.IsOptimizedImage(inputFile) || skipSystemUpdate ||
                    (applyMediaPatch && !sourceRewritten))
                {
                    // No fallback to the default temp path: ResolveTempDirectory only throws
                    // when no local drive has enough space, and the default drive is one of
                    // those checked.
                    tempDir = PathHelper.ResolveTempDirectory(new FileInfo(inputFile).Length,
                        outputFormat == OutputFormat.Cso ? "XISOStudio_Cso" : "XISOStudio_Cci",
                        _diskMonitorService);

                    Directory.CreateDirectory(tempDir);

                    progress.Report(new BatchOperationProgress
                        { StatusText = "Preparing XISO for compression..." });

                    var tempXiso = Path.Combine(tempDir, "source.iso");
                    if (skipSystemUpdate)
                    {
                        // Rewrite leaves the $SystemUpdate folder entry behind; extract+repack
                        // removes it completely.
                        var filterStatus = RepackWithoutSystemUpdate(inputFile, tempXiso, checkIntegrity: false,
                            applyMediaPatch: applyMediaPatch, progress, token);
                        if (filterStatus != FileProcessingStatus.Converted)
                            return FileProcessingStatus.Failed;
                    }
                    else
                    {
                        var rewriteResult = XisoReader.Rewrite(inputFile, tempDir, out var rewrittenXiso, token,
                            outputName: "source.iso", progress: CreateRewriteProgressAdapter(progress));
                        if (rewriteResult != 0 || string.IsNullOrEmpty(rewrittenXiso) || !File.Exists(rewrittenXiso))
                        {
                            _logger.Information(
                                "XISOSharp could not prepare '{FileName}' for {Format} compression (result code {ResultCode}).",
                                fileName, formatName, rewriteResult);
                            return FileProcessingStatus.Failed;
                        }

                        tempXiso = rewrittenXiso;
                    }

                    sourceForCompression = tempXiso;
                }

                if (checkIntegrity && !AuditSourceImage(sourceForCompression, fileName))
                    return FileProcessingStatus.Failed;

                var isCso = outputFormat == OutputFormat.Cso;
                progress.Report(new BatchOperationProgress
                    { StatusText = isCso ? "Compressing to CSO..." : "Compressing to CCI..." });

                var compressionResult = isCso
                    ? CisoWriter.CompressToCso(sourceForCompression, outputPath, CsoCompressionLevel,
                        null, CisoWriter.VersionLz4, CreateCisoProgressAdapter(progress), token)
                    : XisoCci.CompressToCci(sourceForCompression, outputPath, CciCompressionLevel,
                        splitBytes: 0, overwrite: true, CreateCciProgressAdapter(progress), token);

                if (compressionResult != 0 || !File.Exists(outputPath))
                {
                    _logger.Information(
                        "XISOSharp could not compress '{FileName}' to {Format} (result code {ResultCode}).",
                        fileName, formatName, compressionResult);
                    DeletePartialOutput(outputPath);
                    return FileProcessingStatus.Failed;
                }

                if (checkIntegrity &&
                    !ValidateConversionOutput(inputFile, outputPath, fileName, skipSystemUpdate,
                        applyMediaPatch))
                {
                    DeletePartialOutput(outputPath);
                    return FileProcessingStatus.Failed;
                }

                _logger.Information("Successfully compressed '{FileName}' to {Format} format.", fileName, formatName);
                return FileProcessingStatus.Converted;
            }

            // ZAR streams the game-partition tree straight from the source image, which does
            // not apply the XBE media-enable patch and removes only a root-level $SystemUpdate
            // folder. When patching or exact $SystemUpdate filtering is requested, prepare a
            // temporary optimized XISO first so the result is independent of the patch option.
            var sourceForZar = inputFile;
            if ((applyMediaPatch || skipSystemUpdate) && !sourceRewritten)
            {
                tempDir = PathHelper.ResolveTempDirectory(new FileInfo(inputFile).Length,
                    "XISOStudio_Zar", _diskMonitorService);
                Directory.CreateDirectory(tempDir);

                progress.Report(new BatchOperationProgress
                    { StatusText = "Preparing XISO for ZAR packing..." });

                var tempXiso = Path.Combine(tempDir, "source.iso");
                if (skipSystemUpdate)
                {
                    var filterStatus = RepackWithoutSystemUpdate(inputFile, tempXiso, checkIntegrity: false,
                        applyMediaPatch: applyMediaPatch, progress, token);
                    if (filterStatus != FileProcessingStatus.Converted)
                        return FileProcessingStatus.Failed;
                }
                else
                {
                    var rewriteResult = XisoReader.Rewrite(inputFile, tempDir, out var rewrittenXiso, token,
                        outputName: "source.iso", progress: CreateRewriteProgressAdapter(progress));
                    if (rewriteResult != 0 || string.IsNullOrEmpty(rewrittenXiso) || !File.Exists(rewrittenXiso))
                    {
                        _logger.Information(
                            "XISOSharp could not prepare '{FileName}' for ZAR packing (result code {ResultCode}).",
                            fileName, rewriteResult);
                        return FileProcessingStatus.Failed;
                    }

                    tempXiso = rewrittenXiso;
                }

                sourceForZar = tempXiso;
            }

            if (checkIntegrity && !AuditSourceImage(sourceForZar, fileName)) return FileProcessingStatus.Failed;

            var partitionOffset = GetGamePartitionOffset(sourceForZar);
            progress.Report(new BatchOperationProgress { StatusText = "Packing to ZAR..." });

            bool zarResult;
            using (var isoStream = new FileStream(sourceForZar, FileMode.Open, FileAccess.Read, FileShare.Read,
                65536))
            {
                zarResult = XisoZarchive.CreateZar(isoStream, partitionOffset, outputPath, removeUpdate: false,
                    true, token, null, CreateZarProgressAdapter(progress));
            }

            if (!zarResult || !File.Exists(outputPath))
            {
                DeletePartialOutput(outputPath);

                // XISOSharp 1.4.2 maps a structurally invalid image to the documented
                // false result instead of throwing, so audit the source to keep invalid
                // inputs classified as such rather than as a generic failure.
                if (IsKnownInvalidImage(sourceForZar, fileName))
                {
                    _logger.Information(
                        "Failed to convert '{FileName}' to {Format}. The file may not be a valid Xbox/Xbox 360 ISO image, " +
                        "may be corrupt, or contains a file too large for XISO.", fileName, formatName);
                    return FileProcessingStatus.InvalidInput;
                }

                _logger.Information("XISOSharp could not pack '{FileName}' to ZAR.", fileName);
                return FileProcessingStatus.Failed;
            }

            if (checkIntegrity && !ValidateConversionOutput(inputFile, outputPath, fileName, skipSystemUpdate,
                    applyMediaPatch))
            {
                DeletePartialOutput(outputPath);
                return FileProcessingStatus.Failed;
            }

            _logger.Information("Successfully packed '{FileName}' to ZAR format.", fileName);
            return FileProcessingStatus.Converted;
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Conversion of '{FileName}' to {Format} was canceled. Cleaning up partial output...",
                fileName, formatName);
            DeletePartialOutput(outputPath);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDiskSpaceError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Not enough disk space to convert '{FileName}' to {Format}", fileName, formatName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsFileTooLargeError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The output {Format} is too large for the destination filesystem while converting '{FileName}'.\n\n" +
                "The destination cannot store a single file of this size (FAT32, for example, is limited to 4 GB). " +
                "Please choose an output folder on a filesystem that supports large files, then try again.",
                formatName, fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (PathHelper.IsDeviceNotReadyError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The drive or device is not ready while converting '{FileName}' to {Format}.\n\n" +
                "Reconnect the drive or insert the media, then try again.", fileName, formatName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDeviceIoError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The drive reported a hardware I/O error while converting '{FileName}' to {Format}.\n\n" +
                "This usually means the source or output drive is failing, was disconnected, or has a hardware problem.\n" +
                "Please check the drive connection and health (e.g. run chkdsk), then try again.", fileName,
                formatName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsNetworkError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Network error while converting '{FileName}' to {Format}.\n\n" +
                                    "Please try:\n" +
                                    "1. Check that the network drive is still connected and accessible\n" +
                                    "2. Copy the file to a local drive before processing\n" +
                                    "3. Check your network connection stability", fileName, formatName);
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
            // Permission problems are environmental, not application defects; Warning or
            // higher would auto-upload the failure as a bug report.
            _logger.Information(ex, "Access denied while converting '{FileName}' to {Format}.\n\n" +
                                    "The output folder may be write-protected or require administrator rights.\n" +
                                    "Please choose a different output folder or run the application as administrator.",
                fileName, formatName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsMissingApplicationComponentError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "A required image engine component could not be loaded while converting '{FileName}' to {Format}. " +
                "The application files may be incomplete or damaged; please reinstall XISO Studio.", fileName, formatName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsInvalidImageError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "Failed to convert '{FileName}' to {Format}. The file may not be a valid Xbox/Xbox 360 ISO image, " +
                "may be corrupt, or contains a file too large for XISO.", fileName, formatName);
            return FileProcessingStatus.InvalidInput;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsCciIoError(ex))
        {
            DeletePartialOutput(outputPath);
            // Host I/O failures are environmental, not application defects; Warning or higher
            // would auto-upload the failure as a bug report.
            _logger.Information(ex,
                "The source or output drive reported an I/O error while compressing '{FileName}' to CCI.\n\n" +
                "This usually means the drive is disconnected, full, or failing. Check the drive connection " +
                "and health (for example, run chkdsk), then try again.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsEnvironmentalIoError(ex) || PathHelper.IsFileInUseError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "Could not convert '{FileName}' to {Format} due to a file-system condition: {Reason}",
                fileName, formatName, ex.Message);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex)
        {
            DeletePartialOutput(outputPath);
            _logger.Error(ex, "Failed to convert '{FileName}' to {Format}", fileName, formatName);
            return FileProcessingStatus.Failed;
        }
        finally
        {
            if (tempDir != null)
            {
                try
                {
                    if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Could not delete temporary CSO working folder '{TempDir}'", tempDir);
                }
            }
        }
    }

    /// <summary>
    /// Resolves the byte offset of the game partition for Redump full-disc images, mirroring the
    /// XISOSharp CLI. Returns 0 for XISO/plain images whose partition starts at the file start.
    /// </summary>
    /// <param name="inputFile">Path of the source image.</param>
    /// <returns>The byte offset of the game partition, or 0 when the partition starts at the beginning of the file.</returns>
    private long GetGamePartitionOffset(string inputFile)
    {
        var redumpType = XgdTables.GetRedumpIsoTypeBySize(new FileInfo(inputFile).Length);
        if (redumpType < 0) return 0;

        var videoType = -1;
        try
        {
            using var stream = new FileStream(inputFile, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
            videoType = XgdTables.GetVideoType(stream, redumpType);
        }
        catch (Exception ex)
        {
            // Fall back to the redump-type mapping below.
            _logger.Debug(ex, "Could not read the video type for '{InputFile}'", inputFile);
        }

        // XgdTables.GetXisoTypeFromVideo never returns a negative value (its default arm
        // returns 0), so an unknown or unreadable video PVD (videoType < 0) must fall back
        // to the Redump type mapping directly; passing 0 would select the XGD1 offset.
        var xisoType = videoType >= 0
            ? XgdTables.GetXisoTypeFromVideo(videoType)
            : XgdTables.GetXgdType(redumpType);
        if (xisoType < 0 || xisoType >= XgdTables.XisoOffset.Length) return 0;

        return XgdTables.XisoOffset[xisoType];
    }

    /// <summary>
    /// Compares the converted output against the source image (paths, sizes and per-file
    /// SHA-256 hashes) and reports every difference. A deliberate <c>$SystemUpdate</c>
    /// removal is not counted as a mismatch.
    /// </summary>
    /// <param name="sourcePath">Path of the original image.</param>
    /// <param name="outputPath">Path of the converted image.</param>
    /// <param name="fileName">File name used in log messages.</param>
    /// <param name="systemUpdateRemoved">Whether the output intentionally omits <c>$SystemUpdate</c>.</param>
    /// <param name="applyMediaPatch">Whether the exact <c>.xbe</c> media-enable patch is expected.</param>
    /// <returns><c>true</c> when the output matches the source; otherwise <c>false</c>.</returns>
    private bool ValidateConversionOutput(string sourcePath, string outputPath, string fileName,
        bool systemUpdateRemoved, bool applyMediaPatch)
    {
        _logger.Information("Validating the converted file against the source...");

        ValidationResult result;
        try
        {
            result = _conversionValidationService.ValidateConversion(sourcePath, outputPath,
                verifyChecksums: true, ignoreSystemUpdate: systemUpdateRemoved,
                allowMediaPatch: applyMediaPatch);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or NotSupportedException
                                       or UnauthorizedAccessException or ArgumentException)
        {
            // A container the validator cannot read is a validation failure, not a defect:
            // the output has already been produced and the caller deletes it.
            _logger.Information(ex, "Could not validate the converted file for '{FileName}': {Reason}",
                fileName, ex.Message);
            return false;
        }

        if (result.Passed)
        {
            _logger.Information("Conversion validation passed ({FilesValidated} files, {TotalBytes}).",
                result.OutputFileCount, Formatter.FormatBytes(result.OutputTotalBytes));
            return true;
        }

        _logger.Information("Conversion validation failed for '{FileName}': {IssueCount} difference(s).",
            fileName, result.Issues.Count);
        foreach (var issue in result.Issues.Take(20))
        {
            _logger.Information("  - {IssueType}: {Path} (source {SourceSize} bytes, output {OutputSize} bytes)",
                issue.Type, issue.Path, issue.SourceSize, issue.OutputSize);
        }

        return false;
    }

    /// <summary>
    /// Validates the image that is about to be packed/compressed. Compressed outputs cannot be
    /// audited with the XISO reader, so the structural check runs on the source image instead.
    /// </summary>
    /// <param name="sourcePath">Path of the image to validate.</param>
    /// <param name="fileName">File name used in log messages.</param>
    /// <returns><c>true</c> when the image passes the structural audit; otherwise <c>false</c>.</returns>
    private bool AuditSourceImage(string sourcePath, string fileName)
    {
        _logger.Information("Verifying source image integrity for '{FileName}'...", fileName);
        // Source images may be raw (non-optimized) dumps; only the filesystem structure
        // is validated, not the optimized tag (which is written during conversion).
        var audit = XisoReader.AuditXiso(sourcePath, requireOptimizedTag: false);
        if (!audit.IsValid)
        {
            _logger.Information("Source image failed structural validation: {Issues}",
                string.Join("; ", audit.Issues));
            return false;
        }

        if (!audit.IsOptimized)
        {
            _logger.Information("Source image is not optimized (raw ISO); the tag is written during conversion.");
        }

        _logger.Information("Source image passed validation ({FilesChecked} files, {DirsChecked} directories).",
            audit.FilesChecked, audit.DirsChecked);
        return true;
    }

    /// <summary>
    /// Adapts XISOSharp rewrite progress to batch progress status text.
    /// </summary>
    /// <param name="progress">Receives the converted progress updates.</param>
    /// <returns>An adapter that reports rewrite progress to the batch.</returns>
    private static IProgress<ProgressInfo> CreateRewriteProgressAdapter(IProgress<BatchOperationProgress> progress)
    {
        return new SynchronousProgress<ProgressInfo>(info =>
        {
            switch (info.Type)
            {
                case ProgressInfoType.FileCount:
                    progress.Report(new BatchOperationProgress { StatusText = $"Packing {info.Count} files..." });
                    break;
                case ProgressInfoType.FileAdded:
                    progress.Report(new BatchOperationProgress { StatusText = $"Packing: {info.Path}" });
                    break;
                case ProgressInfoType.FileProgress:
                    progress.Report(new BatchOperationProgress { StatusText = $"Writing: {info.Path}" });
                    break;
                case ProgressInfoType.FinishedPacking:
                    progress.Report(new BatchOperationProgress { StatusText = "Finalizing output..." });
                    break;
            }
        });
    }

    /// <summary>
    /// CISO progress arrives once per 2048-byte sector; report only at 5% steps so the UI is
    /// not flooded for multi-gigabyte images.
    /// </summary>
    /// <param name="progress">Receives the converted progress updates.</param>
    /// <returns>An adapter that reports CISO compression progress to the batch.</returns>
    private static IProgress<ProgressInfo> CreateCisoProgressAdapter(IProgress<BatchOperationProgress> progress)
    {
        var totalBlocks = 0L;
        var lastPercent = -1;

        return new SynchronousProgress<ProgressInfo>(info =>
        {
            switch (info.Type)
            {
                case ProgressInfoType.FileCount:
                    totalBlocks = info.Count;
                    progress.Report(new BatchOperationProgress
                        { StatusText = $"Compressing {info.Count:N0} sectors..." });
                    break;
                case ProgressInfoType.FileAdded:
                    if (totalBlocks <= 0) break;
                    var percent = (int)(info.Sector * 100 / totalBlocks);
                    if (percent < lastPercent + 5 && percent < 100) break;
                    lastPercent = percent;
                    progress.Report(new BatchOperationProgress { StatusText = $"Compressing: {percent}%" });
                    break;
                case ProgressInfoType.FinishedPacking:
                    progress.Report(new BatchOperationProgress { StatusText = "Finalizing output..." });
                    break;
            }
        });
    }

    /// <summary>
    /// CCI progress arrives per sector as a single <see cref="ProgressInfoType.FileProgress"/>
    /// stream (total bytes in <c>Count</c>, bytes processed in <c>Size</c>); report only at
    /// 5% steps so the UI is not flooded for multi-gigabyte images.
    /// </summary>
    /// <param name="progress">Receives the converted progress updates.</param>
    /// <returns>An adapter that reports CCI compression progress to the batch.</returns>
    private static IProgress<ProgressInfo> CreateCciProgressAdapter(IProgress<BatchOperationProgress> progress)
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
                    progress.Report(new BatchOperationProgress { StatusText = $"Compressing: {percent}%" });
                    break;
                case ProgressInfoType.FinishedPacking:
                    progress.Report(new BatchOperationProgress { StatusText = "Finalizing output..." });
                    break;
            }
        });
    }

    /// <summary>
    /// ZAR progress reports per packed file; report at 5% steps (or the current file name).
    /// </summary>
    /// <param name="progress">Receives the converted progress updates.</param>
    /// <returns>An adapter that reports ZAR packing progress to the batch.</returns>
    private static IProgress<ZarProgress> CreateZarProgressAdapter(IProgress<BatchOperationProgress> progress)
    {
        var lastPercent = -1;

        return new SynchronousProgress<ZarProgress>(zarProgress =>
        {
            if (zarProgress.BytesTotal <= 0) return;

            var percent = (int)(zarProgress.BytesCompleted * 100 / zarProgress.BytesTotal);
            if (percent < lastPercent + 5 && percent < 100) return;

            lastPercent = percent;
            var text = string.IsNullOrEmpty(zarProgress.CurrentFile)
                ? $"Packing: {percent}%"
                : $"Packing: {zarProgress.CurrentFile}";
            progress.Report(new BatchOperationProgress { StatusText = text });
        });
    }

    /// <summary>
    /// Checks whether the source image is structurally invalid. XISOSharp 1.4.2 maps a
    /// corrupt image to a <c>false</c> pack result instead of throwing, so a failed pack
    /// audits the source to tell an invalid image apart from a transient failure. When the
    /// audit itself cannot run (I/O error, file removed), the image is treated as
    /// unverified so an environmental failure is not misreported as invalid input.
    /// </summary>
    /// <param name="sourcePath">Path of the source image to audit.</param>
    /// <param name="fileName">File name used in log messages.</param>
    /// <returns><c>true</c> when the audit proves the image invalid; otherwise <c>false</c>.</returns>
    private bool IsKnownInvalidImage(string sourcePath, string fileName)
    {
        try
        {
            var audit = XisoReader.AuditXiso(sourcePath, requireOptimizedTag: false);
            if (audit.IsValid) return false;

            _logger.Information("'{FileName}' failed structural validation: {Issues}", fileName,
                string.Join("; ", audit.Issues));
            return true;
        }
        catch (Exception ex)
        {
            _logger.Debug(ex, "Could not audit '{FileName}' after a failed pack", fileName);
            return false;
        }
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

    /// <summary>
    /// Validates that the output drive can hold the converted file before the conversion
    /// starts. Returns an error message when the output drive is full or uses a file system
    /// that cannot store files of this size (FAT32 4 GB limit); otherwise returns null.
    /// </summary>
    /// <param name="inputFile">Path of the source image.</param>
    /// <param name="inputFileSize">Size of the source image in bytes.</param>
    /// <param name="outputFolder">Folder that receives the converted file.</param>
    /// <param name="outputFormat">The format to convert to.</param>
    /// <returns>An error message when the output drive cannot hold the file; otherwise <c>null</c>.</returns>
    private string? CheckOutputDrive(string inputFile, long inputFileSize, string outputFolder,
        OutputFormat outputFormat)
    {
        try
        {
            // Compressed outputs (CSO/ZAR/CHD) are smaller than the source; requiring the
            // full raw size would reject conversions that fit. A conservative 50% estimate
            // is used for them, and for both the free-space and the FAT32 check.
            var estimatedOutputSize = outputFormat == OutputFormat.Xiso ? inputFileSize : inputFileSize / 2;
            var availableSpace = _diskMonitorService.GetAvailableFreeSpace(outputFolder);
            var requiredWithBuffer = estimatedOutputSize + Math.Max(estimatedOutputSize / 10, 200L * 1024 * 1024);

            if (availableSpace > 0 && availableSpace < requiredWithBuffer)
            {
                return $"Not enough disk space on the output drive for '{Path.GetFileName(inputFile)}'. " +
                       $"Estimated required: {Formatter.FormatBytes(estimatedOutputSize)}, Available: {Formatter.FormatBytes(availableSpace)}. " +
                       "Please free up disk space or select a different output folder.";
            }

            var fullPath = Path.GetFullPath(outputFolder);
            if (PathHelper.IsUncPath(fullPath)) return null;

            var root = Path.GetPathRoot(fullPath);
            if (string.IsNullOrEmpty(root)) return null;

            var drive = new DriveInfo(root);
            if (drive.IsReady &&
                drive.DriveFormat.Equals("FAT32", StringComparison.OrdinalIgnoreCase) &&
                estimatedOutputSize > (4L * 1024 * 1024 * 1024) - 1)
            {
                return $"The output drive '{drive.Name}' uses FAT32, which cannot store files larger than 4 GB. " +
                       $"'{Path.GetFileName(inputFile)}' is {Formatter.FormatBytes(inputFileSize)} (estimated output: {Formatter.FormatBytes(estimatedOutputSize)}). " +
                       "Please use an NTFS or exFAT formatted output drive.";
            }
        }
        catch (Exception ex)
        {
            // Pre-check failures are non-fatal; the conversion will surface real errors if they occur
            _logger.Debug(ex, "Could not check the output drive for '{OutputFolder}'", outputFolder);
        }

        return null;
    }
}