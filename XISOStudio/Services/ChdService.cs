using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using CHDSharp;
using CHDSharp.Encoder;
using CHDSharp.Encoder.Models;
using CHDSharp.Models;
using XISOStudio.Interfaces;
using XISOStudio.Models;
using Serilog;
using XISOSharp;

namespace XISOStudio.Services;

/// <summary>
/// Converts Xbox ISO images to CHD v5 (Compressed Hunks of Data). The source is first rewritten
/// to an optimized XISO (game partition only, honoring the $SystemUpdate filter) and then encoded
/// as a DVD CHD with the chdman <c>createdvd</c> preset: 4096-byte hunks, 2048-byte units and the
/// <c>lzma,zlib,huff,flac</c> codec list. Windows uses the bundled <c>chdman</c> executable as the
/// primary encoder (with the CHDSharp encoder as fallback); Linux and macOS always use CHDSharp.
/// </summary>
public class ChdService : IChdService
{
    /// <summary>chdman <c>createdvd</c> defaults: 4096-byte hunks, 2048-byte units.</summary>
    private const uint DvdHunkBytes = 4096;

    /// <summary>chdman <c>createdvd</c> default unit size in bytes.</summary>
    private const uint DvdUnitBytes = 2048;

    /// <summary>chdman <c>createdvd</c> default codec list (best ratio).</summary>
    private const string DvdCodecList = "lzma,zlib,huff,flac";

    /// <summary>Subfolder under the system temp directory used for temporary CHD working files.</summary>
    private const string TempSubfolder = "XISOStudio_Chd";

    /// <summary>Logger used to report conversion progress and failures.</summary>
    private readonly ILogger _logger;

    /// <summary>XISO service used to prepare optimized source images.</summary>
    private readonly IXisoSharpService _xisoSharpService;

    /// <summary>Bundled Windows chdman executable, or <c>null</c> when CHDSharp is used directly.</summary>
    private readonly string? _chdManExePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChdService"/> class.
    /// </summary>
    /// <param name="logger">Logger used to report conversion progress and failures.</param>
    /// <param name="xisoSharpService">XISO service used to prepare optimized source images.</param>
    public ChdService(ILogger logger, IXisoSharpService xisoSharpService)
        : this(logger, xisoSharpService, FindChdManExe())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ChdService"/> class with an explicit
    /// <c>chdman</c> executable path so tests can exercise the primary and fallback encoders.
    /// </summary>
    /// <param name="logger">Logger used to report conversion progress and failures.</param>
    /// <param name="xisoSharpService">XISO service used to prepare optimized source images.</param>
    /// <param name="chdManExePath">Path of the <c>chdman</c> executable, or <c>null</c> to use CHDSharp only.</param>
    internal ChdService(ILogger logger, IXisoSharpService xisoSharpService, string? chdManExePath)
    {
        _logger = logger.ForContext<ChdService>();
        _xisoSharpService = xisoSharpService;
        _chdManExePath = string.IsNullOrWhiteSpace(chdManExePath) ? null : chdManExePath;
    }

    /// <summary>
    /// Locates the bundled chdman executable on Windows. Linux and macOS always use the
    /// managed CHDSharp encoder.
    /// </summary>
    /// <returns>Full path of the chdman executable, or <c>null</c> when it is unavailable.</returns>
    private static string? FindChdManExe()
    {
        if (!OperatingSystem.IsWindows()) return null;

        var exeName = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "chdman.exe",
            Architecture.Arm64 => "chdman_arm64.exe",
            _ => null
        };
        if (exeName is null) return null;

        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, exeName);
        return File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Converts an Xbox ISO image to a DVD CHD v5 file, rewriting non-optimized inputs through
    /// the XISO pipeline first and optionally verifying the encoded output.
    /// </summary>
    /// <param name="inputFile">Path of the ISO image to convert.</param>
    /// <param name="outputFolder">Folder that receives the generated CHD file.</param>
    /// <param name="outputFileName">File name for the generated CHD file.</param>
    /// <param name="skipSystemUpdate">Whether to strip the $SystemUpdate folder while preparing the source.</param>
    /// <param name="checkIntegrity">Whether to perform a full deep verification of the encoded CHD.</param>
    /// <param name="progress">Progress sink that receives status updates.</param>
    /// <param name="token">Cancellation token for the conversion.</param>
    /// <param name="applyMediaPatch">Whether to apply the <c>.xbe</c> media-enable patch while preparing the source.</param>
    /// <returns>The conversion status, or a failure status when the input is invalid or conversion fails.</returns>
    public async Task<FileProcessingStatus> ConvertIsoToChdAsync(string inputFile, string outputFolder,
        string outputFileName, bool skipSystemUpdate, bool checkIntegrity,
        IProgress<BatchOperationProgress> progress, CancellationToken token, bool applyMediaPatch = false)
    {
        var fileName = Path.GetFileName(inputFile);
        _logger.Information("Converting '{FileName}' to CHD...", fileName);

        if (!File.Exists(inputFile))
        {
            _logger.Information("Input file not found: {InputFile}", inputFile);
            return FileProcessingStatus.Failed;
        }

        outputFileName = Path.GetFileName(outputFileName);

        string outputPath;
        try
        {
            outputPath = Path.Combine(outputFolder, outputFileName);

            // CHDSharp writes the output directly; converting a file onto itself would destroy the source.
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
            // The source vanished or cannot be accessed between the existence check and
            // the output-path preparation. That is an input/environmental condition, not
            // an application defect, so it must stay below the bug-report threshold.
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

        // Remove any pre-existing output so the conversion starts from a clean file. A file
        // locked by another process (an emulator playing the previous result, antivirus,
        // Explorer preview) is environmental and must not generate an automatic bug report.
        if (File.Exists(outputPath) &&
            !await PathHelper.TryDeleteExistingFileWithRetryAsync(outputPath, _logger, token))
        {
            return FileProcessingStatus.Failed;
        }

        string? tempDir = null;
        try
        {
            var sourceForChd = inputFile;
            var isStfsPackage = StfsSupport.IsStfsPackageShareAware(inputFile);

            // CHD holds the optimized game partition, so non-optimized (Redump) inputs and
            // STFS packages are first rewritten through the existing XISO pipeline into a
            // temporary file. Already-optimized inputs are rewritten too when $SystemUpdate
            // must be stripped or the XBE media-enable patch must be applied (CHD encoding
            // has no filter or patch step of its own).
            if (isStfsPackage || !XisoReader.IsOptimizedImage(inputFile) || skipSystemUpdate || applyMediaPatch)
            {
                tempDir = Path.Combine(Path.GetTempPath(), TempSubfolder, Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);

                progress.Report(new BatchOperationProgress { StatusText = "Preparing XISO for CHD compression..." });
                _logger.Information("Preparing an optimized XISO for CHD compression...");

                var rewriteStatus = await _xisoSharpService.ConvertIsoAsync(inputFile, tempDir, "source.iso",
                    OutputFormat.Xiso, skipSystemUpdate, checkIntegrity: false, progress, token, applyMediaPatch);
                if (rewriteStatus != FileProcessingStatus.Converted)
                {
                    _logger.Information("Could not prepare '{FileName}' for CHD compression.", fileName);
                    // Keep invalid inputs distinguishable for the caller's reporting.
                    return rewriteStatus == FileProcessingStatus.InvalidInput
                        ? FileProcessingStatus.InvalidInput
                        : FileProcessingStatus.Failed;
                }

                sourceForChd = Path.Combine(tempDir, "source.iso");
            }
            else
            {
                _logger.Information("'{FileName}' is already an optimized XISO; packing it directly.", fileName);
            }

            return await Task.Run(
                () => EncodeAndVerifyAsync(sourceForChd, outputPath, checkIntegrity, progress, token), token);
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Conversion of '{FileName}' to CHD was canceled. Cleaning up partial output...",
                fileName);
            DeletePartialOutput(outputPath);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDiskSpaceError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Not enough disk space to convert '{FileName}' to CHD", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDeviceNotReadyError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The drive or device is not ready while converting '{FileName}' to CHD.\n\n" +
                "Reconnect the drive or insert the media, then try again.", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsDeviceIoError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The drive reported a hardware I/O error while converting '{FileName}' to CHD.\n\n" +
                "This usually means the source or output drive is failing, was disconnected, or has a hardware problem.\n" +
                "Please check the drive connection and health (e.g. run chkdsk), then try again.", fileName);
            throw;
        }
        catch (Exception ex) when (PathHelper.IsNetworkError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Network error while converting '{FileName}' to CHD.\n\n" +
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
            // Permission problems are environmental, not application defects; Warning or
            // higher would auto-upload the failure as a bug report.
            _logger.Information(ex, "Access denied while converting '{FileName}' to CHD.\n\n" +
                                    "The output folder may be write-protected or require administrator rights.\n" +
                                    "Please choose a different output folder or run the application as administrator.",
                fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (PathHelper.IsFileTooLargeError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "The output CHD is too large for the destination filesystem while converting '{FileName}'.\n\n" +
                "The destination cannot store a single file of this size (FAT32, for example, is limited to 4 GB). " +
                "Please choose an output folder on a filesystem that supports large files, then try again.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsMissingApplicationComponentError(ex))
        {
            DeletePartialOutput(outputPath);
            // A missing or damaged application assembly is an installation problem, not an
            // image-input problem or an application defect.
            _logger.Information(ex,
                "A required image engine component could not be loaded while converting '{FileName}' to CHD. " +
                "The application files may be incomplete or damaged; please reinstall XISO Studio.", fileName);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsInvalidImageError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex,
                "Failed to convert '{FileName}' to CHD. The file may not be a valid Xbox/Xbox 360 ISO image " +
                "or may be corrupt.", fileName);
            return FileProcessingStatus.InvalidInput;
        }
        catch (Exception ex) when (ImageErrorClassifier.IsEnvironmentalIoError(ex) || PathHelper.IsFileInUseError(ex))
        {
            DeletePartialOutput(outputPath);
            _logger.Information(ex, "Could not convert '{FileName}' to CHD due to a file-system condition: {Reason}",
                fileName, ex.Message);
            return FileProcessingStatus.Failed;
        }
        catch (Exception ex)
        {
            DeletePartialOutput(outputPath);
            _logger.Error(ex, "Failed to convert '{FileName}' to CHD", fileName);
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
                    _logger.Debug(ex, "Could not delete temporary CHD working folder '{TempDir}'", tempDir);
                }
            }
        }
    }

    /// <summary>
    /// Encodes the prepared XISO into a DVD CHD and verifies the result: a header check
    /// always, and a full deep verification (all hunks and hashes) when requested. On
    /// Windows the bundled chdman executable is tried first; if it fails or produces an
    /// invalid CHD, the managed CHDSharp encoder is used as the fallback.
    /// </summary>
    /// <param name="sourcePath">Path of the prepared XISO to encode.</param>
    /// <param name="outputPath">Full path of the CHD file to produce.</param>
    /// <param name="checkIntegrity">Whether to perform a full deep verification of the encoded CHD.</param>
    /// <param name="progress">Receives progress updates during encoding and verification.</param>
    /// <param name="token">Token used to cancel the operation.</param>
    /// <returns>The outcome of the conversion.</returns>
    private async Task<FileProcessingStatus> EncodeAndVerifyAsync(string sourcePath, string outputPath,
        bool checkIntegrity, IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        var fileName = Path.GetFileName(sourcePath);

        _logger.Information("Encoding '{FileName}' to CHD v5 (createdvd preset)...", fileName);
        progress.Report(new BatchOperationProgress { StatusText = "Compressing to CHD..." });

        if (_chdManExePath is { } chdManPath)
        {
            if (await TryEncodeWithChdManAsync(chdManPath, sourcePath, outputPath, fileName, progress, token))
            {
                _logger.Information("CHD encoding completed ({OutputSize}).",
                    Formatter.FormatBytes(new FileInfo(outputPath).Length));

                if (VerifyOutput(outputPath, fileName, checkIntegrity, progress, token))
                {
                    return FileProcessingStatus.Converted;
                }

                DeletePartialOutput(outputPath);
                _logger.Information(
                    "chdman produced an invalid CHD for '{FileName}'; trying the CHDSharp encoder fallback...",
                    fileName);
            }
            else
            {
                DeletePartialOutput(outputPath);
                _logger.Information(
                    "chdman could not encode '{FileName}'; trying the CHDSharp encoder fallback...", fileName);
            }
        }

        EncodeWithChdSharp(sourcePath, outputPath, progress, token);

        if (!File.Exists(outputPath))
        {
            _logger.Information("CHDSharp did not produce an output file for '{FileName}'.", fileName);
            return FileProcessingStatus.Failed;
        }

        _logger.Information("CHD encoding completed ({OutputSize}).",
            Formatter.FormatBytes(new FileInfo(outputPath).Length));

        return VerifyOutput(outputPath, fileName, checkIntegrity, progress, token)
            ? FileProcessingStatus.Converted
            : FileProcessingStatus.Failed;
    }

    /// <summary>
    /// Encodes an XISO with the managed CHDSharp encoder using the chdman <c>createdvd</c>
    /// preset.
    /// </summary>
    /// <param name="sourcePath">Path of the prepared XISO to encode.</param>
    /// <param name="outputPath">Full path of the CHD file to produce.</param>
    /// <param name="progress">Receives progress updates during encoding.</param>
    /// <param name="token">Token used to cancel the operation.</param>
    private void EncodeWithChdSharp(string sourcePath, string outputPath,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        var codecTags = ChdCodecs.ParseCodecTags(DvdCodecList);
        var options = new ChdEncodeOptions
        {
            // The image is an Xbox DVD filesystem; the tag makes CHDSharp report it as
            // a DVD image (unit size 2048) for the test and explorer paths.
            Metadata = [MetadataWriter.BuildDvdMetadata()],
            HunkCompleted = CreateEncodeProgressCallback(progress)
        };

        using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024);
        ChdEncoder.EncodeRaw(source, outputPath, DvdHunkBytes, DvdUnitBytes, codecTags, options, token);
    }

    /// <summary>
    /// Runs the bundled Windows <c>chdman</c> executable to encode an XISO into a DVD CHD.
    /// </summary>
    /// <param name="chdManPath">Path of the chdman executable.</param>
    /// <param name="sourcePath">Path of the prepared XISO to encode.</param>
    /// <param name="outputPath">Full path of the CHD file to produce.</param>
    /// <param name="fileName">Display name of the source used in log messages.</param>
    /// <param name="progress">Receives progress updates parsed from chdman output.</param>
    /// <param name="token">Token used to cancel the process.</param>
    /// <returns><c>true</c> when chdman produced an output file; otherwise <c>false</c>.</returns>
    private async Task<bool> TryEncodeWithChdManAsync(string chdManPath, string sourcePath, string outputPath,
        string fileName, IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        _logger.Information("Encoding with chdman: {ChdManPath}", chdManPath);

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = chdManPath,
                WorkingDirectory = Path.GetDirectoryName(chdManPath) ?? AppDomain.CurrentDomain.BaseDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("createdvd");
            startInfo.ArgumentList.Add("--input");
            startInfo.ArgumentList.Add(Path.GetFullPath(sourcePath));
            startInfo.ArgumentList.Add("--output");
            startInfo.ArgumentList.Add(Path.GetFullPath(outputPath));
            startInfo.ArgumentList.Add("--hunksize");
            startInfo.ArgumentList.Add(DvdHunkBytes.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add("--compression");
            startInfo.ArgumentList.Add(DvdCodecList);
            startInfo.ArgumentList.Add("--force");

            using var process = new Process();
            process.StartInfo = startInfo;
            if (!process.Start())
            {
                _logger.Information("Could not start chdman for '{FileName}'.", fileName);
                return false;
            }

            var progressReporter = new EncodeProgressReporter(progress, _logger);
            var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var stderrTask = ReadChdManErrorsAsync(process.StandardError, token, progressReporter.Report);

            await using (token.Register(static state =>
                   {
                       var running = (Process?)state;
                       if (running is { HasExited: false })
                       {
                           try
                           {
                               running.Kill(entireProcessTree: true);
                           }
                           catch (InvalidOperationException)
                           {
                               // The process exited between the check and Kill.
                           }
                           catch (Win32Exception)
                           {
                               // The process could not be killed; WaitForExitAsync observes the exit.
                           }
                       }
                   }, process))
            {
                try
                {
                    await process.WaitForExitAsync(token);
                }
                catch (OperationCanceledException)
                {
                    try
                    {
                        if (!process.HasExited) process.Kill(entireProcessTree: true);
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
                    {
                        _logger.Debug(ex, "Failed to kill chdman after cancellation");
                    }

                    try
                    {
                        await process.WaitForExitAsync(CancellationToken.None);
                    }
                    catch (InvalidOperationException)
                    {
                        // The process object was already released.
                    }

                    try
                    {
                        await Task.WhenAll(stdoutTask, stderrTask);
                    }
                    catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
                    {
                        _logger.Debug(ex, "Failed to drain chdman output after cancellation");
                    }

                    throw;
                }
            }

            var stderr = await stderrTask;
            var stdout = await stdoutTask;

            if (process.ExitCode == 0 && File.Exists(outputPath) && new FileInfo(outputPath).Length > 0)
            {
                progressReporter.Report(100);
                _logger.Debug("chdman output for '{FileName}': {Output}", fileName, stdout);
                return true;
            }

            _logger.Information("chdman exited with code {ExitCode} for '{FileName}': {Errors}",
                process.ExitCode, fileName, stderr.Trim());
            _logger.Debug("chdman output for '{FileName}': {Output}", fileName, stdout);
            DeletePartialOutput(outputPath);
            return false;
        }
        catch (OperationCanceledException)
        {
            DeletePartialOutput(outputPath);
            throw;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException
                                       or NotSupportedException)
        {
            _logger.Information(ex, "Could not run chdman for '{FileName}': {Message}", fileName, ex.Message);
            DeletePartialOutput(outputPath);
            return false;
        }
    }

    /// <summary>
    /// Reads chdman's standard-error stream, collecting diagnostics and parsing progress
    /// percentages separated by carriage returns.
    /// </summary>
    /// <param name="reader">Standard-error reader of the chdman process.</param>
    /// <param name="token">Token used to cancel reading.</param>
    /// <param name="reportPercent">Callback invoked with each parsed compression percentage.</param>
    /// <returns>All collected error/diagnostic text.</returns>
    private static async Task<string> ReadChdManErrorsAsync(StreamReader reader, CancellationToken token,
        Action<int> reportPercent)
    {
        var errorText = new StringBuilder();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var line = await reader.ReadLineAsync(token);
            if (line is null) break;
            if (line.Length > 0) errorText.AppendLine(line);

            if (TryParseChdManProgress(line, out var percent))
            {
                reportPercent(percent);
            }
        }

        return errorText.ToString();
    }

    /// <summary>
    /// Parses a chdman "Compressing, 12.3% complete..." progress line.
    /// </summary>
    /// <param name="line">Output line emitted by chdman.</param>
    /// <param name="percent">Receives the whole compression percentage from 0 to 100.</param>
    /// <returns><c>true</c> when the line contains a progress percentage; otherwise <c>false</c>.</returns>
    private static bool TryParseChdManProgress(string line, out int percent)
    {
        percent = 0;
        const string marker = "Compressing,";
        var markerIndex = line.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerIndex < 0) return false;

        var rest = line.AsSpan(markerIndex + marker.Length).TrimStart();
        var completeIndex = rest.IndexOf("% complete".AsSpan(), StringComparison.OrdinalIgnoreCase);
        if (completeIndex <= 0) return false;

        var number = rest[..completeIndex].Trim();
        if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return false;

        percent = Math.Clamp((int)Math.Floor(value), 0, 100);
        return true;
    }

    /// <summary>
    /// Logs and reports encoding progress, throttling updates to roughly 5% steps.
    /// </summary>
    private sealed class EncodeProgressReporter
    {
        private readonly IProgress<BatchOperationProgress> _progress;
        private readonly ILogger _logger;
        private int _lastPercent = -1;

        /// <summary>Initializes a new progress reporter.</summary>
        /// <param name="progress">Receives the converted progress updates.</param>
        /// <param name="logger">Logger used to record progress steps.</param>
        public EncodeProgressReporter(IProgress<BatchOperationProgress> progress, ILogger logger)
        {
            _progress = progress;
            _logger = logger;
        }

        /// <summary>Reports a compression percentage, throttling updates to roughly 5% steps.</summary>
        /// <param name="percent">Current percentage from 0 to 100.</param>
        public void Report(int percent)
        {
            if (percent <= _lastPercent) return;
            if (percent < _lastPercent + 5 && percent < 100) return;

            _lastPercent = percent;
            _logger.Information("Compressing to CHD: {Percent}%", percent);
            _progress.Report(new BatchOperationProgress { StatusText = $"Compressing to CHD: {percent}%" });
        }
    }

    /// <summary>
    /// Verifies an encoded CHD with a header check, or a deep hunk/checksum verification when
    /// requested, and logs the resulting version and SHA-1.
    /// </summary>
    /// <param name="outputPath">Full path of the CHD file to verify.</param>
    /// <param name="fileName">Display name of the source used in log messages.</param>
    /// <param name="checkIntegrity">Whether to perform a full deep verification.</param>
    /// <param name="progress">Receives progress updates during verification.</param>
    /// <param name="token">Token used to cancel verification.</param>
    /// <returns><c>true</c> when the CHD is valid; otherwise <c>false</c>.</returns>
    private bool VerifyOutput(string outputPath, string fileName, bool checkIntegrity,
        IProgress<BatchOperationProgress> progress, CancellationToken token)
    {
        progress.Report(new BatchOperationProgress
            { StatusText = checkIntegrity ? "Verifying CHD output..." : "Checking CHD output..." });
        _logger.Information(checkIntegrity
            ? "Verifying CHD output (every hunk and checksum)..."
            : "Checking CHD output...");

        bool verified;
        ChdError verifyError;
        uint? version;
        string? sha1Hex;
        using (var stream = new FileStream(outputPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024))
        {
            var result = Chd.CheckFile(stream, Path.GetFileName(outputPath), checkIntegrity,
                checkIntegrity ? CreateVerifyProgressAdapter(progress) : null, token);
            verified = result.IsSuccess;
            verifyError = result.Error;
            version = result.Version;
            sha1Hex = result.Sha1Hex;
        }

        if (!verified)
        {
            _logger.Information("CHD verification failed for '{FileName}': {Error}", fileName,
                verifyError.GetMessage());
            DeletePartialOutput(outputPath);
            return false;
        }

        _logger.Information("Successfully converted '{FileName}' to CHD (V{Version}, SHA1: {Sha1}).",
            fileName, version, sha1Hex);
        return true;
    }

    /// <summary>
    /// Reports encoding progress at 5% steps and writes each step to the log as well, so the
    /// on-screen log shows activity during the (CPU-heavy, minutes-long) CHD encoding.
    /// CHDSharp invokes the callback once per compressed hunk (in hunk order).
    /// </summary>
    /// <param name="progress">Receives the converted progress updates.</param>
    /// <returns>A callback that reports encoding progress to the batch and the log.</returns>
    private Action<HunkProgress> CreateEncodeProgressCallback(IProgress<BatchOperationProgress> progress)
    {
        var lastPercent = -1;
        return hunk =>
        {
            if (hunk.HunkCount == 0) return;

            var percent = (int)((hunk.HunkIndex + 1) * 100 / hunk.HunkCount);
            if (percent < lastPercent + 5 && percent < 100) return;

            lastPercent = percent;
            _logger.Information("Compressing to CHD: {Percent}%", percent);
            progress.Report(new BatchOperationProgress { StatusText = $"Compressing to CHD: {percent}%" });
        };
    }

    /// <summary>Reports deep-verification progress at 5% steps and writes each step to the log.</summary>
    /// <param name="progress">Receives the converted progress updates.</param>
    /// <returns>An adapter that reports deep-verification progress to the batch and the log.</returns>
    private IProgress<ChdProgress> CreateVerifyProgressAdapter(IProgress<BatchOperationProgress> progress)
    {
        var lastPercent = -1;
        return new SynchronousProgress<ChdProgress>(chdProgress =>
        {
            var percent = (int)chdProgress.Percent;
            if (percent < lastPercent + 5 && percent < 100) return;

            lastPercent = percent;
            _logger.Information("Verifying CHD: {Percent}%", percent);
            progress.Report(new BatchOperationProgress { StatusText = $"Verifying CHD: {percent}%" });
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