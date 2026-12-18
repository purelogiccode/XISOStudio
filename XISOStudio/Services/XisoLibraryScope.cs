using Serilog;
using XISOSharp;

namespace XISOStudio.Services;

/// <summary>
/// Serializes XISOSharp operations in this process and applies the application's
/// preservation settings around them. XISOSharp exposes the <c>$SystemUpdate</c> filter,
/// diagnostics callbacks and <c>.xbe</c> media-enable patching as process-wide static
/// state. XISO Studio must keep converted images byte-identical to their source so the
/// source-vs-output validation can verify every file, so media-enable patching is always
/// disabled for the duration of the scope and restored afterwards.
/// </summary>
internal sealed class XisoLibraryScope : IDisposable
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    /// <summary>
    /// Async-flow nesting depth of holders of <see cref="Gate"/>. Using AsyncLocal instead
    /// of a thread-static counter keeps reentrancy and release correct even if a scope is
    /// used across an await or disposed on a different thread.
    /// </summary>
    private static readonly AsyncLocal<int> Depth = new();

    private readonly bool _previousMediaEnable;
    private readonly bool _previousRemoveSystemUpdate;
    private readonly Action<string>? _previousForwardInfo;
    private readonly Action<string>? _previousForwardError;
    private int _disposed;

    private XisoLibraryScope(ILogger? forwardLogger, bool removeSystemUpdate)
    {
        var depth = Depth.Value;
        if (depth == 0)
        {
            Gate.Wait();
        }

        Depth.Value = depth + 1;
        _previousMediaEnable = Logger.MediaEnable;
        _previousRemoveSystemUpdate = Logger.RemoveSystemUpdate;
        _previousForwardInfo = Logger.ForwardInfo;
        _previousForwardError = Logger.ForwardError;

        Logger.MediaEnable = false;
        Logger.RemoveSystemUpdate = removeSystemUpdate;

        if (forwardLogger != null)
        {
            // Reassemble the library's chunked console output into complete, sanitized lines:
            // its per-character backspace/space progress animation would otherwise flood the
            // log viewer with thousands of "[xiso] ?" entries.
            Logger.ForwardInfo = new LibraryOutputLineBuffer(forwardLogger, "  [xiso] ").Append;
            Logger.ForwardError = new LibraryOutputLineBuffer(forwardLogger, "  [xiso] ERROR: ").Append;
        }
    }

    /// <summary>
    /// Enters the process-wide XISOSharp scope, waiting for any other XISOSharp operation.
    /// The scope is reentrant on the same thread so nested repack operations share the gate.
    /// </summary>
    /// <param name="forwardLogger">
    /// Optional Serilog logger that receives the library's console output; <c>null</c> leaves
    /// the existing forwarding callbacks untouched.
    /// </param>
    /// <param name="removeSystemUpdate">Whether to exclude <c>$SystemUpdate</c> from the image.</param>
    /// <returns>The scope; dispose it to restore the previous library settings.</returns>
    internal static XisoLibraryScope Enter(ILogger? forwardLogger = null, bool removeSystemUpdate = false) =>
        new(forwardLogger, removeSystemUpdate);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        Logger.MediaEnable = _previousMediaEnable;
        Logger.RemoveSystemUpdate = _previousRemoveSystemUpdate;
        Logger.ForwardInfo = _previousForwardInfo;
        Logger.ForwardError = _previousForwardError;

        var depth = Depth.Value - 1;
        Depth.Value = depth;
        if (depth == 0)
        {
            Gate.Release();
        }
    }
}
