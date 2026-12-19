using Serilog;
using XISOSharp;
using XISOSharp.Models;
using XISOStudio.Interfaces;

namespace XISOStudio.Services;

/// <summary>
/// Compares a converted image against its source through <see cref="XisoValidator"/> and
/// applies the application's deliberate transformations: a removed <c>$SystemUpdate</c>
/// folder must not count as a missing-file failure, and the exact <c>.xbe</c> media-enable
/// patch is accepted only when the caller explicitly enables it for this validation.
/// </summary>
public sealed class ConversionValidationService : IConversionValidationService
{
    /// <summary>Folder the conversion filter removes when the user enables "Skip $SystemUpdate".</summary>
    private const string SystemUpdateFolder = "$SystemUpdate";

    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConversionValidationService"/> class.
    /// </summary>
    /// <param name="logger">Logger used for diagnostics.</param>
    public ConversionValidationService(ILogger logger)
    {
        _logger = logger.ForContext<ConversionValidationService>();
    }

    /// <inheritdoc/>
    public ValidationResult ValidateConversion(string sourcePath, string outputPath, bool verifyChecksums,
        bool ignoreSystemUpdate = false, bool allowMediaPatch = false)
    {
        ValidationResult result;
        // XISOSharp reads Logger.MediaEnable as ambient static state. Enter an explicit scope so
        // validation never inherits XISOSharp's default-true setting from an unrelated caller.
        using (XisoLibraryScope.Enter(mediaEnable: allowMediaPatch))
        {
            result = XisoValidator.ValidateConversion(sourcePath, outputPath, verifyChecksums);
        }

        if (!ignoreSystemUpdate || result.Passed) return result;

        // The filter removes $SystemUpdate entries by design. Every other difference still
        // fails the conversion, so filter only those missing paths and re-derive the verdict.
        var issues = result.Issues.Where(static issue => !IsRemovedSystemUpdateEntry(issue)).ToList();
        if (issues.Count == result.Issues.Count) return result;

        _logger.Debug("Ignored {Count} expected $SystemUpdate difference(s) during validation",
            result.Issues.Count - issues.Count);

        return result with { Passed = issues.Count == 0, Issues = issues };
    }

    /// <summary>
    /// Returns true for a missing-output entry that lives inside a removed
    /// <c>$SystemUpdate</c> folder at any depth (the library filter matches the folder
    /// name in any directory, not only at the image root).
    /// </summary>
    /// <param name="issue">Validation issue to classify.</param>
    /// <returns><c>true</c> when the issue is an expected <c>$SystemUpdate</c> removal.</returns>
    private static bool IsRemovedSystemUpdateEntry(ValidationIssue issue)
    {
        if (issue.Type != ValidationIssueType.MissingInOutput) return false;

        var segments = issue.Path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Any(static segment =>
            segment.Equals(SystemUpdateFolder, StringComparison.OrdinalIgnoreCase));
    }
}
