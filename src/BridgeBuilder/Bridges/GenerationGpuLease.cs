using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeBuilder.Bridges;

// A cancelled preview relinquishes publication immediately. Native resources stay leased
// until callbacks finish; cancellation/world disposal never WaitForCompletion/WaitAllRequests.
internal sealed class GenerationGpuLease : IDisposable
{
    internal readonly List<ComputeBuffer> Buffers = new();
    internal Action? ReleaseShaders;
    private static readonly List<GenerationGpuLease> PendingCleanup = new();
    private int _pending;
    private bool _dispose, _released;
    internal async Task Read<T>(ComputeBuffer buffer,T[] destination) where T:struct
    {
        if(GenerationWork.Current==null){buffer.GetData(destination);return;}
        bool complete=false;Exception? failure=null;
        _pending++;
        try
        {
            AsyncGPUReadback.Request(buffer,request=>
            {
                try
                {
                    if(!_dispose)
                    {
                        if(request.hasError)failure=new InvalidOperationException("Generation GPU readback failed.");
                        else request.GetData<T>().CopyTo(destination);
                    }
                }
                catch(Exception error){failure=error;}
                finally{_pending--;complete=true;ReleaseIfReady();}
            });
        }
        catch{_pending--;ReleaseIfReady();throw;}
        while(!complete)await GenerationWork.NextFrame("GPU readback completion");
        if(failure!=null)throw failure;
    }
    public void Dispose(){_dispose=true;ReleaseIfReady();}
    private void ReleaseIfReady()
    {
        if(!_dispose||_pending!=0||_released)return;
        _released=true;
        if (!Release(logFailure: true)) PendingCleanup.Add(this);
    }

    // Retries own only failed disposals. An in-flight readback stays exclusively
    // under its callback's lease, including after the originating world disappears.
    internal static void RetryCleanup()
    {
        for (int i = PendingCleanup.Count - 1; i >= 0; i--)
            if (PendingCleanup[i].Release(logFailure: false)) PendingCleanup.RemoveAt(i);
    }

    private bool Release(bool logFailure)
    {
        Exception? firstBufferError = null;
        for (int i = Buffers.Count - 1; i >= 0; i--)
        {
            try { Buffers[i].Dispose(); Buffers.RemoveAt(i); }
            catch (Exception error) { firstBufferError ??= error; }
        }
        if (logFailure && firstBufferError != null)
            Warn(firstBufferError, $"Generation GPU buffer release failed. Retrying {Buffers.Count} buffer(s).");
        try { ReleaseShaders?.Invoke(); ReleaseShaders = null; }
        catch (Exception error) { if (logFailure) Warn(error, "Generation shader release failed. Retrying cleanup."); }
        return Buffers.Count == 0 && ReleaseShaders == null;

        static void Warn(Exception failure, string message)
        {
            try { Mod.Log.Warn(failure, message); }
            catch (Exception) { /* Disposal and retry ownership must survive a failed sink. */ }
        }
    }
}
