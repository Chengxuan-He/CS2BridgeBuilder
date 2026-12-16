using System;
using System.Threading;

namespace BridgeBuilder;

// Native converters return strings to preview, repair and offline callers. Preserve typed
// causes for the owning creation without changing their cleanup or retry contracts.
internal sealed class BridgeCreationDiagnostics : IDisposable
{
    private static readonly AsyncLocal<BridgeCreationDiagnostics?> Current = new();
    private readonly BridgeCreationDiagnostics? _previous = Current.Value;
    private readonly Func<Exception, Exception?> _classify;
    private Exception? _fileError;

    internal BridgeCreationDiagnostics(Func<Exception, Exception?> classify)
    {
        _classify = classify;
        Current.Value = this;
    }

    internal Exception? FileError => _fileError;

    internal static void Capture(Exception error)
    {
        var scope = Current.Value;
        if (scope != null && scope._fileError == null && scope._classify(error) is { } file)
            Interlocked.CompareExchange(ref scope._fileError, file, null);
    }

    public void Dispose() => Current.Value = _previous;
}
