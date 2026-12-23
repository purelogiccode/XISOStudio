namespace XISOStudio.Services;

/// <summary>
/// Share-aware STFS package detection shared by conversion, hashing, integrity testing and
/// the image explorer. The library's path-only <c>IsStfsPackage</c> probe opens with
/// <see cref="FileShare.Read"/>, which fails when a sync client, antivirus scanner or copy
/// operation holds the package open for writing.
/// </summary>
internal static class StfsSupport
{
    /// <summary>
    /// Returns <c>true</c> when <paramref name="path"/> is an XBLA/XBLIG STFS package, including
    /// packages currently held open for writing by another process.
    /// </summary>
    /// <param name="path">Path of the file to probe.</param>
    /// <returns><c>true</c> when the file is a readable STFS package; otherwise <c>false</c>.</returns>
    public static bool IsStfsPackageShareAware(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;

        if (StfsSharp.StfsPackage.IsStfsPackage(path)) return true;
        if (!File.Exists(path)) return false;

        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is ".cso" or ".cci" or ".zar" or ".chd") return false;

        try
        {
            using var package = StfsSharp.StfsPackage.Open(path, FileShare.ReadWrite);
            return true;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException
                                       or ArgumentException or NotSupportedException)
        {
            // A missing application assembly is an installation problem, not an invalid package.
            if (ImageErrorClassifier.IsMissingApplicationComponentError(ex)) throw;
            return false;
        }
    }
}
