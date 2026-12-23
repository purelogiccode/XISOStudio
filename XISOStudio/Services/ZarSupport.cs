using ZArchiveSharp;

namespace XISOStudio.Services;

/// <summary>
/// Shared helpers for opening ZAR archives with write sharing, extended-name decoding and
/// precise host-versus-archive error classification.
/// </summary>
internal static class ZarSupport
{
    /// <summary>
    /// Opens a ZAR archive with the application's shared reader options, throwing an exception
    /// that preserves host I/O failures instead of reporting them as a malformed archive.
    /// </summary>
    /// <param name="path">Path of the ZAR archive.</param>
    /// <returns>An open reader owned by the caller.</returns>
    public static ZArchiveReader OpenSharedOrThrow(string path)
    {
        var reader = ZArchiveReader.TryOpen(path, ZarImageExplorer.CreateReaderOptions(), out var failure);
        if (reader is not null) return reader;

        throw CreateOpenException(path, failure);
    }

    /// <summary>
    /// Maps a <see cref="ZArchiveOpenFailure"/> to an exception that reflects whether the
    /// archive is missing, inaccessible, unreadable due to I/O, or malformed.
    /// </summary>
    /// <param name="path">Path of the ZAR archive.</param>
    /// <param name="failure">Open failure reported by the reader.</param>
    /// <returns>The exception to throw.</returns>
    private static Exception CreateOpenException(string path, ZArchiveOpenFailure failure)
    {
        return failure switch
        {
            ZArchiveOpenFailure.FileNotFound => new FileNotFoundException(
                $"ZAR archive not found: {path}", path),
            ZArchiveOpenFailure.AccessDenied => new UnauthorizedAccessException(
                $"Access denied while reading the ZAR archive: {path}"),
            ZArchiveOpenFailure.ReadError => new IOException(
                $"I/O error while reading the ZAR archive: {path}"),
            ZArchiveOpenFailure.InvalidPath => new ArgumentException(
                $"The ZAR archive path is invalid: {path}", nameof(path)),
            _ => new InvalidDataException($"Not a valid ZAR archive ({failure}): {path}")
        };
    }
}
