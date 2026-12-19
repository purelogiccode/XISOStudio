using CHDSharp;
using CHDSharp.Models;

namespace XISOStudio.Services;

/// <summary>
/// Opens CHD files with a permissive share mode (so sync clients, antivirus scanners and other
/// readers do not block browsing, hashing, testing or decompression) and classifies their media
/// type using the open instance. CHDSharp's path-based entry points open files with an exclusive
/// share mode that conflicts with a writer.
/// </summary>
internal static class ChdSupport
{
    /// <summary>
    /// Opens a CHD from a shared read-only stream. The returned <see cref="ChdFile"/> owns the
    /// stream and closes it when disposed.
    /// </summary>
    /// <param name="path">Path of the CHD file.</param>
    /// <param name="token">Token that cancels the open.</param>
    /// <param name="chd">Receives the opened CHD on success.</param>
    /// <returns><see cref="ChdError.Chderrnone"/> on success; otherwise the CHD error.</returns>
    internal static ChdError OpenShared(string path, CancellationToken token, out ChdFile? chd)
    {
        chd = null;
        FileStream? fileStream = null;
        try
        {
            fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite,
                1024 * 1024, FileOptions.RandomAccess);
            return OpenStream(fileStream, ownsStream: true, token, out chd);
        }
        catch (FileNotFoundException)
        {
            fileStream?.Dispose();
            return ChdError.Chderrfilenotfound;
        }
        catch (UnauthorizedAccessException)
        {
            fileStream?.Dispose();
            return ChdError.Chderrcannotopenfile;
        }
        catch (IOException)
        {
            fileStream?.Dispose();
            return ChdError.Chderrreaderror;
        }
        catch
        {
            fileStream?.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Opens a CHD from an already-open stream. When <paramref name="ownsStream"/> is true, the
    /// returned <see cref="ChdFile"/> disposes <paramref name="stream"/> when it is disposed.
    /// </summary>
    /// <param name="stream">Seekable readable stream containing a CHD.</param>
    /// <param name="ownsStream">Whether the opened CHD owns the stream.</param>
    /// <param name="token">Token that cancels the open.</param>
    /// <param name="chd">Receives the opened CHD on success.</param>
    /// <returns><see cref="ChdError.Chderrnone"/> on success; otherwise the CHD error.</returns>
    internal static ChdError OpenStream(Stream stream, bool ownsStream, CancellationToken token,
        out ChdFile? chd)
    {
        var error = ChdFile.Open(stream, leaveOpen: !ownsStream, out chd, token);
        if (error != ChdError.Chderrnone && ownsStream)
        {
            stream.Dispose();
        }

        return error;
    }

    /// <summary>
    /// Classifies an open CHD as CHDSharp's media type string.
    /// </summary>
    /// <param name="chd">Open CHD handle.</param>
    /// <returns><c>"gd-rom"</c>, <c>"cd"</c>, <c>"dvd"</c>, <c>"hdd"</c>, or <c>null</c> when unknown.</returns>
    internal static string? Classify(ChdFile chd)
    {
        if (chd.IsGdRom) return "gd-rom";
        if (chd.IsCd) return "cd";
        if (chd.IsDvd) return "dvd";
        if (chd.IsHdd) return "hdd";
        return null;
    }
}
