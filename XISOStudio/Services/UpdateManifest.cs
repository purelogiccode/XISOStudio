namespace XISOStudio.Services;

/// <summary>
/// Instructions passed to the detached updater helper process.
/// </summary>
internal sealed class UpdateManifest
{
    /// <summary>Gets or sets the package layout and installation strategy.</summary>
    public UpdatePackageKind Kind { get; init; }

    /// <summary>Gets or sets the process identifier that must exit before files are replaced.</summary>
    public int ParentProcessId { get; init; }

    /// <summary>Gets or sets the target application version.</summary>
    public string Version { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the staged payload path (extracted folder, downloaded installer, new
    /// AppImage file or DMG) consumed by the helper.
    /// </summary>
    public string PayloadPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the expected lowercase SHA-256 of a file-based payload (MSI, AppImage and
    /// DMG) so the helper can re-verify it immediately before applying the update.
    /// </summary>
    public string PayloadSha256 { get; init; } = string.Empty;

    /// <summary>Gets or sets the path replaced by the update.</summary>
    public string TargetPath { get; init; } = string.Empty;

    /// <summary>Gets or sets the executable or bundle launched after the update is applied.</summary>
    public string ExecutablePath { get; init; } = string.Empty;

    /// <summary>Gets or sets the update working directory that can be cleaned up after installation.</summary>
    public string UpdateDirectory { get; init; } = string.Empty;
}
