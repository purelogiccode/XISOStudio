namespace XISOStudio.Services;

/// <summary>Kind of package downloaded for an automatic update.</summary>
internal enum UpdatePackageKind
{
    WindowsPortableZip,
    WindowsMsi,
    LinuxAppImage,
    LinuxTarGz,
    MacOsDmg
}
