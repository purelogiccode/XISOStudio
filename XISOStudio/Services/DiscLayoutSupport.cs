using XISOSharp;
using XISOSharp.Models;

namespace XISOStudio.Services;

/// <summary>
/// Reads XISO disc-layout metadata through a write-shared image stream so an image held open
/// by another process remains inspectable.
/// </summary>
internal static class DiscLayoutSupport
{
    /// <summary>
    /// Reads the disc layout of <paramref name="imagePath"/> using shared read access.
    /// </summary>
    /// <param name="imagePath">Path of the image or GOD container.</param>
    /// <returns>The inspected disc layout.</returns>
    public static XisoDiscLayout Read(string imagePath)
    {
        using var stream = XisoReader.OpenImageStream(imagePath, FileShare.ReadWrite);
        return XisoDiscInfo.Read(stream, imagePath, quiet: true);
    }
}
