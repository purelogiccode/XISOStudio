namespace XISOStudio.Services;

/// <summary>
/// A verified, staged update ready to be applied by the helper process.
/// </summary>
/// <param name="Version">Target application version.</param>
/// <param name="ManifestPath">Path of the serialized update manifest.</param>
/// <param name="HelperPath">Path of the copied application executable used as the updater helper.</param>
internal sealed record PreparedUpdate(string Version, string ManifestPath, string HelperPath);
