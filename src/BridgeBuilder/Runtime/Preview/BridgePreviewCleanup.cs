using System;

namespace BridgeBuilder.Runtime;

// Only for tearing down an already detached preview. One failed native
// release (or its diagnostic) must not skip later, independent releases.
internal static partial class BridgePreviewCleanup
{
    internal static void Warn(Exception error, string message)
    {
        try { Mod.Log.Warn(error, message); }
        catch (Exception) { /* The preview has no UI fallback during teardown. */ }
    }

    internal static void Run(Action release, string operation)
    {
        try { release(); }
        catch (Exception error) { Warn(error, operation); }
    }

    internal static void Dispose(IDisposable? resource)
    {
        try { resource?.Dispose(); }
        catch (Exception error) { Warn(error, "Could not dispose preview " + resource!.GetType().Name + "."); }
    }
}
