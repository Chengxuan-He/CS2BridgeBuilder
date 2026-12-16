#if DEBUG
using System;
using System.IO;
using System.Threading;

namespace BridgeBuilder.Runtime;

// One group per diagnostic request. The initial reference belongs to the producer,
// so even synchronously completed callbacks cannot publish a partial capture.
internal sealed class BridgeRenderReadbacks
{
    private readonly string? _folder;
    private readonly string _json;
    private int _pending = 1;
    private int _closed;
    private int _failed;

    internal BridgeRenderReadbacks(string? folder = null, string json = "")
    {
        _folder = folder;
        _json = json;
    }

    internal static void Warn(Exception error, string operation)
    {
        try { Mod.Log.Warn(error, operation); }
        catch (Exception) { /* A failing diagnostic sink must not re-enter the render loop. */ }
    }

    internal void Fail(Exception error, string operation)
    {
        Interlocked.Exchange(ref _failed, 1);
        Warn(error, operation);
    }

    internal bool Request<T>(string label, Action<Action<T>> submit, Action<T> capture, Action? release = null)
    {
        Interlocked.Increment(ref _pending);
        int claimed = 0;
        try
        {
            submit(result =>
            {
                if (Interlocked.Exchange(ref claimed, 1) != 0) return;
                try { capture(result); }
                catch (Exception error) { Fail(error, "Unable to save diagnostic readback " + label); }
                finally { Release(); }
            });
            return true;
        }
        catch (Exception error)
        {
            Fail(error, "Unable to request diagnostic readback " + label);
            if (Interlocked.Exchange(ref claimed, 1) == 0) Release();
            return false;
        }

        void Release()
        {
            try { release?.Invoke(); }
            catch (Exception error) { Fail(error, "Unable to release diagnostic resource " + label); }
            finally { FinishOne(); }
        }
    }

    internal void Close(bool cancelled = false)
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        if (cancelled) Interlocked.Exchange(ref _failed, 1);
        FinishOne();
    }

    private void FinishOne()
    {
        if (Interlocked.Decrement(ref _pending) != 0 || _folder == null) return;
        TryWriteMarker(_folder, Volatile.Read(ref _failed) == 0 ? "complete.json" : "failed.json", _json);
    }

    internal static bool TryWriteMarker(string folder, string name, string json)
    {
        // The next diagnostic session checks for a marker by name. Never expose
        // a short write or a failed flush as a completed observation.
        string? temporary = null;
        try
        {
            var path = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporary = path;
                using var writer = new StreamWriter(stream);
                writer.Write(json);
            }
            File.Move(temporary, Path.Combine(folder, name));
            return true;
        }
        catch (Exception error)
        {
            Warn(error, "Unable to publish diagnostic marker " + name);
            if (temporary == null) return false;
            try { File.Delete(temporary); }
            catch (Exception cleanup) { Warn(cleanup, "Unable to remove temporary diagnostic marker."); }
            return false;
        }
    }
}
#endif
