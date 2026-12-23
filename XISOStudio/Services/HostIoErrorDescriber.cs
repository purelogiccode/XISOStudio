using XISOSharp;

namespace XISOStudio.Services;

/// <summary>
///     Produces actionable descriptions for host filesystem failures (permissions, long
///     paths, sharing violations, illegal names, full disks) through XISOSharp's
///     <see cref="HostIoDiagnostics" /> mapper. Image-format and decompression exceptions are
///     deliberately excluded: they describe the input, not the host.
/// </summary>
internal static class HostIoErrorDescriber
{
    /// <summary>
    ///     Describes a host filesystem failure, or returns <c>null</c> when the exception is
    ///     not one (for example a corrupt-image or decompression error).
    /// </summary>
    /// <param name="exception">Caught exception.</param>
    /// <param name="operation">Short verb phrase describing the failed work.</param>
    /// <param name="path">Host path involved, when known.</param>
    /// <returns>An actionable message, or <c>null</c> when the exception is not host I/O.</returns>
    public static string? TryDescribe(Exception exception, string operation, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        // Missing application assemblies surface as FileNotFoundException but are an
        // installation problem rather than a host file-system issue.
        if (ImageErrorClassifier.IsMissingApplicationComponentError(exception)) return null;

        var hostException = FindHostIoFailure(exception);
        if (hostException is null) return null;

        var message = HostIoDiagnostics.Describe(hostException, operation, path);
        return string.IsNullOrWhiteSpace(message) ? null : message;
    }

    /// <summary>
    /// Finds a host filesystem exception in the wrapper chain, or returns <c>null</c> when the
    /// failure is a library/image-format error.
    /// </summary>
    /// <param name="exception">Caught exception.</param>
    /// <returns>The host I/O exception, or <c>null</c>.</returns>
    private static Exception? FindHostIoFailure(Exception exception)
    {
        foreach (var current in ImageErrorClassifier.EnumerateExceptionChain(exception))
        {
            if (IsHostIoFailure(current)) return current;
        }

        return null;
    }

    /// <summary>
    ///     Returns true for the plain host-I/O exception types. The exact-type check for
    ///     <see cref="IOException" /> keeps library format exceptions (which derive from it)
    ///     classified as image problems.
    /// </summary>
    /// <param name="exception">Exception to classify.</param>
    /// <returns><c>true</c> when the exception describes a host filesystem failure.</returns>
    private static bool IsHostIoFailure(Exception exception)
    {
        return exception.GetType() == typeof(IOException)
               || exception is DriveNotFoundException
                   or UnauthorizedAccessException
                   or PathTooLongException
                   or DirectoryNotFoundException
                   or FileNotFoundException
                   or NotSupportedException
                   or ArgumentException and not ArgumentNullException;
    }
}
