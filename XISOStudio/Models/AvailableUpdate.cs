namespace XISOStudio.Models;

/// <summary>
/// A newer application release together with the assets published for it.
/// </summary>
/// <param name="Version">Numeric version of the newer release.</param>
/// <param name="ReleaseUrl">URL of the release page on GitHub.</param>
/// <param name="Assets">Downloadable assets attached to the release.</param>
public sealed record AvailableUpdate(
    string Version,
    string ReleaseUrl,
    IReadOnlyList<GitHubReleaseAsset> Assets);
