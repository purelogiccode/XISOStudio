namespace XISOStudio.Services;

/// <summary>
/// A verified, staged update ready to be applied by the helper process.
/// </summary>
/// <param name="Version">Target application version.</param>
/// <param name="ManifestPath">Path of the serialized update manifest.</param>
/// <param name="HelperPath">Path of the copied application executable used as the updater helper.</param>
/// <param name="UpdateDirectory">Staging directory that must be removed if the helper is not started.</param>
/// <param name="StagedAppImagePath">Staged AppImage copy outside the staging directory, if one was created.</param>
internal sealed record PreparedUpdate(
    string Version,
    string ManifestPath,
    string HelperPath,
    string UpdateDirectory,
    string? StagedAppImagePath = null);
