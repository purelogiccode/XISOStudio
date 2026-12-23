using System.Formats.Tar;
using System.IO.Compression;

namespace XISOStudio.Services;

/// <summary>
/// Safely extracts update packages (ZIP and tar.gz) while rejecting entries that would escape
/// the staging directory or introduce links/device nodes.
/// </summary>
internal static class UpdatePackageExtractor
{
    /// <summary>
    /// Extracts a ZIP package into a fresh staging directory.
    /// </summary>
    /// <param name="zipPath">Path of the downloaded ZIP archive.</param>
    /// <param name="destinationDirectory">Directory that receives the extracted files.</param>
    /// <param name="cancellationToken">Token that cancels extraction.</param>
    /// <exception cref="InvalidDataException">An entry name would escape the destination.</exception>
    public static void ExtractZip(string zipPath, string destinationDirectory,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(destinationDirectory);
        var root = GetNormalizedRoot(destinationDirectory);

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(entry.FullName)) continue;

            var destinationPath = GetSafeDestinationPath(root, entry.FullName);
            if (IsDirectoryEntry(entry.FullName))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            var parent = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            using var source = entry.Open();
            using var destination = new FileStream(destinationPath, FileMode.Create, FileAccess.Write,
                FileShare.None);
            CopyWithCancellation(source, destination, cancellationToken);
        }
    }

    /// <summary>
    /// Extracts a gzip-compressed tar package into a fresh staging directory.
    /// </summary>
    /// <param name="archivePath">Path of the downloaded <c>.tar.gz</c> archive.</param>
    /// <param name="destinationDirectory">Directory that receives the extracted files.</param>
    /// <param name="cancellationToken">Token that cancels extraction.</param>
    /// <exception cref="InvalidDataException">
    /// An entry name would escape the destination or is a link/device entry.
    /// </exception>
    public static void ExtractTarGz(string archivePath, string destinationDirectory,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(destinationDirectory);
        var root = GetNormalizedRoot(destinationDirectory);

        using var file = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new TarReader(gzip);
        while (reader.GetNextEntry() is { } entry)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(entry.Name)) continue;

            var destinationPath = GetSafeDestinationPath(root, entry.Name);
            switch (entry.EntryType)
            {
                case TarEntryType.Directory:
                    Directory.CreateDirectory(destinationPath);
                    break;

                case TarEntryType.RegularFile:
                case TarEntryType.V7RegularFile:
                case TarEntryType.ContiguousFile:
                    if (entry.DataStream is null) break;
                    var parent = Path.GetDirectoryName(destinationPath);
                    if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                    using (var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write,
                               FileShare.None))
                    {
                        CopyWithCancellation(entry.DataStream, output, cancellationToken);
                    }

                    TryApplyUnixMode(destinationPath, entry);
                    break;

                case TarEntryType.GlobalExtendedAttributes:
                case TarEntryType.ExtendedAttributes:
                    break;

                default:
                    throw new InvalidDataException(
                        $"The update archive contains an unsupported entry type '{entry.EntryType}' for '{entry.Name}'.");
            }
        }
    }

    /// <summary>Copies a stream while observing cancellation between chunks.</summary>
    /// <param name="source">Source stream.</param>
    /// <param name="destination">Destination stream.</param>
    /// <param name="cancellationToken">Token that cancels the copy.</param>
    private static void CopyWithCancellation(Stream source, Stream destination,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            destination.Write(buffer, 0, read);
        }
    }

    /// <summary>Checks whether a ZIP entry name denotes a directory.</summary>
    /// <param name="name">Entry name.</param>
    /// <returns><c>true</c> when the name ends with a directory separator.</returns>
    private static bool IsDirectoryEntry(string name) =>
        name.EndsWith('/') || name.EndsWith('\\');

    /// <summary>Builds a normalized destination root with a trailing separator for containment checks.</summary>
    /// <param name="destinationDirectory">Staging directory.</param>
    /// <returns>Normalized root ending with the platform separator.</returns>
    private static string GetNormalizedRoot(string destinationDirectory)
    {
        var root = Path.GetFullPath(destinationDirectory);
        return root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;
    }

    /// <summary>Maps an archive entry name to a destination path inside the staging root.</summary>
    /// <param name="rootWithSeparator">Normalized staging root ending with a separator.</param>
    /// <param name="entryName">Relative entry name from the archive.</param>
    /// <returns>The absolute destination path.</returns>
    /// <exception cref="InvalidDataException">The path resolves outside the staging root.</exception>
    private static string GetSafeDestinationPath(string rootWithSeparator, string entryName)
    {
        var normalized = entryName
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar)
            .TrimStart(Path.DirectorySeparatorChar);
        var candidate = Path.GetFullPath(Path.Combine(rootWithSeparator, normalized));
        var comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (!candidate.StartsWith(rootWithSeparator, comparison))
        {
            throw new InvalidDataException($"The update archive entry '{entryName}' escapes the destination folder.");
        }

        return candidate;
    }

    /// <summary>Preserves tar entry permissions on Unix hosts.</summary>
    /// <param name="path">Extracted file path.</param>
    /// <param name="entry">Source tar entry.</param>
    private static void TryApplyUnixMode(string path, TarEntry entry)
    {
        if (OperatingSystem.IsWindows()) return;

        try
        {
            File.SetUnixFileMode(path, entry.Mode);
        }
        catch (Exception ex) when (ex is PlatformNotSupportedException or UnauthorizedAccessException or IOException)
        {
            // Permissions are best-effort; the installer ensures its executable files are runnable.
        }
    }
}
