using XISOStudio.Models;

namespace XISOStudio.Services;

/// <summary>
/// The selected package and installation target for an available update.
/// </summary>
/// <param name="Kind">Package layout and installation strategy.</param>
/// <param name="Version">Target application version.</param>
/// <param name="PackageAsset">Release asset containing the package.</param>
/// <param name="ChecksumsAsset">Release asset containing SHA-256 checksums.</param>
/// <param name="TargetPath">Path replaced by the update (app folder, AppImage or macOS app bundle).</param>
/// <param name="ExecutablePath">Executable or app bundle launched after the update is applied.</param>
internal sealed record UpdateInstallPlan(
    UpdatePackageKind Kind,
    string Version,
    GitHubReleaseAsset PackageAsset,
    GitHubReleaseAsset ChecksumsAsset,
    string TargetPath,
    string ExecutablePath);
