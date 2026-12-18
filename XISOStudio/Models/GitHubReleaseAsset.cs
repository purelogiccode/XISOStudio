using System.Text.Json.Serialization;

namespace XISOStudio.Models;

/// <summary>
/// A downloadable asset attached to a GitHub release.
/// </summary>
public class GitHubReleaseAsset
{
    /// <summary>Gets or sets the file name of the asset.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Gets or sets the direct download URL of the asset.</summary>
    [JsonPropertyName("browser_download_url")]
    public string? BrowserDownloadUrl { get; init; }

    /// <summary>Gets or sets the asset size in bytes, or zero when GitHub did not report it.</summary>
    [JsonPropertyName("size")]
    public long Size { get; init; }
}
