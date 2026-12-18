using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using XISOStudio.Interfaces;
using XISOStudio.Models;
using Serilog;

namespace XISOStudio.Services;

/// <summary>
/// Checks the GitHub releases API for a newer version of the application.
/// </summary>
public partial class UpdateChecker : IUpdateChecker
{
    private const string GitHubApiUrl =
        "https://api.github.com/repos/purelogiccode/XISOStudio/releases/latest";

    private readonly HttpClient _httpClient;
    private readonly string _currentVersion;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateChecker"/> class using the current
    /// application version.
    /// </summary>
    /// <param name="httpClient">HTTP client used to query the GitHub releases API.</param>
    /// <param name="logger">Logger used for diagnostics.</param>
    public UpdateChecker(HttpClient httpClient, ILogger logger)
        : this(httpClient, GetApplicationVersion.GetProgramVersion(), logger)
    {
    }

    internal UpdateChecker(HttpClient httpClient, string currentVersion, ILogger logger)
    {
        // The injected client is never mutated: the User-Agent header and timeout are
        // applied per request so a shared or reused client cannot be corrupted.
        _httpClient = httpClient;
        _currentVersion = currentVersion;
        _logger = logger.ForContext<UpdateChecker>();
    }

    /// <summary>
    /// Queries the latest GitHub release and compares its version with the current application
    /// version.
    /// </summary>
    /// <returns>
    /// A tuple containing whether the check succeeded, whether a newer version is available,
    /// the latest version string when one was found, and the release page URL. A failed check
    /// returns <c>false</c> for <c>CheckSucceeded</c> so the caller can distinguish "offline"
    /// from "up to date".
    /// </returns>
    public async Task<(bool CheckSucceeded, bool IsNewVersionAvailable, string? LatestVersion, string? DownloadUrl)>
        CheckForUpdateAsync()
    {
        var result = await CheckForUpdateWithDetailsAsync().ConfigureAwait(false);
        return (result.CheckSucceeded, result.Update is not null, result.Update?.Version, result.Update?.ReleaseUrl);
    }

    /// <inheritdoc/>
    public async Task<UpdateCheckResult> CheckForUpdateWithDetailsAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, GitHubApiUrl);
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("XISOStudio", _currentVersion));

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));
            using var response = await _httpClient.SendAsync(request, timeoutCts.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var responseBody = await response.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);
            var releaseInfo = JsonSerializer.Deserialize<GitHubReleaseInfo>(responseBody);

            if (releaseInfo?.TagName is null || releaseInfo.HtmlUrl is null)
            {
                return new UpdateCheckResult(false, null);
            }

            var versionMatch = MyRegex().Match(releaseInfo.TagName);
            if (!versionMatch.Success)
            {
                return new UpdateCheckResult(false, null);
            }

            var latestVersionStr = versionMatch.Value;

            if (Version.TryParse(latestVersionStr, out var latestVersion) &&
                Version.TryParse(_currentVersion, out var currentVersion))
            {
                return latestVersion > currentVersion
                    ? new UpdateCheckResult(true,
                        new AvailableUpdate(latestVersion.ToString(), releaseInfo.HtmlUrl,
                            releaseInfo.Assets ?? []))
                    : new UpdateCheckResult(true, null);
            }

            // The release or the running version could not be parsed: the check did not
            // determine anything, so it must not be reported as "up to date".
            return new UpdateCheckResult(false, null);
        }
        catch (Exception ex)
        {
            // Update checks fail whenever the machine is offline, GitHub is unreachable or
            // rate-limiting; that is environmental and must not be uploaded as a bug report.
            _logger.Information(ex, "Failed to check for updates.");
            return new UpdateCheckResult(false, null);
        }
    }

    [GeneratedRegex(@"\d+(\.\d+){1,3}", RegexOptions.None | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex MyRegex();
}