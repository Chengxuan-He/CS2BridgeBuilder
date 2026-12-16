using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeBuilder.Bridges;

// One pending channel. All methods are called on the main thread; GPU work is async.
internal sealed class MovableAtlasChannel : IDisposable
{
    internal int Channel { get; private set; }
    internal Texture2D Texture { get; private set; } = null!;
    private readonly List<RenderTexture> _mips = new();
    private readonly List<ComputeBuffer> _buffers = new();
    private readonly List<AsyncGPUReadbackRequest> _requests = new();
    private static readonly List<MovableAtlasChannel> PendingCleanup = new();
    private readonly HashSet<RenderTexture> _released = new();
    private ComputeShader? _program;
    private bool _closing, _disposed, _deferred;
    private int _pending;
    private string? _readFailure;
    internal bool Ready => _pending == 0;

    private MovableAtlasChannel() { }
    internal static bool TryCreate(ComputeShader program,RenderTexture source,int channel,bool tiled,
        out MovableAtlasChannel result,out string? error,bool deferred=false)
    {
        result=null!;error=null;var candidate=new MovableAtlasChannel{Channel=channel,_deferred=deferred};
        try
        {
            candidate.Texture=new Texture2D(source.width,source.height,TextureFormat.BC7,true,channel!=0);
            candidate.Texture.wrapMode=tiled?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            candidate.Texture.anisoLevel=8;
            if(!candidate.Submit(program,source,out error))return false;
            result=candidate;return true;
        }
        catch(Exception exception){BridgeCreationDiagnostics.Capture(exception); error="Atlas channel creation: "+exception.Message;return false;}
        finally{if(result==null && !candidate.TryDispose(out var cleanup))error=(error??"Atlas creation failed")+"; cleanup: "+cleanup;}
    }

    private bool Submit(ComputeShader program,RenderTexture source,out string? error)
    {
        error=null;
        try
        {
            var previous = source;
            _mips.Capacity = _buffers.Capacity = Texture.mipmapCount;
            if (!_deferred) _requests.Capacity = Texture.mipmapCount;
            int kernel = program.FindKernel("AtlasMip");
            program.SetInt("MipChannel", Channel);
            for (int mip = 1; mip < Texture.mipmapCount; mip++)
            {
                int width = Math.Max(1, source.width >> mip), height = Math.Max(1, source.height >> mip);
                var target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                { enableRandomWrite = true };
                _mips.Add(target);
                if (!target.Create()) { error = "Atlas mip allocation failed at mip " + mip; return false; }
                program.SetTexture(kernel, "MipSource", previous);
                program.SetTexture(kernel, "MipTarget", target);
                program.SetInts("MipExtent", width, height);
                program.Dispatch(kernel, (width + 7) / 8, (height + 7) / 8, 1);
                previous = target;
            }
            kernel = program.FindKernel("CompressAtlas");
            for (int mip = 0; mip < Texture.mipmapCount; mip++)
            {
                int x = (Math.Max(1, source.width >> mip) + 3) / 4;
                int y = (Math.Max(1, source.height >> mip) + 3) / 4;
                var buffer = new ComputeBuffer(x * y, 16);
                _buffers.Add(buffer);
                program.SetTexture(kernel, "MipSource", mip == 0 ? source : _mips[mip - 1]);
                program.SetBuffer(kernel, "CompressedAtlas", buffer);
                program.Dispatch(kernel, (x + 7) / 8, (y + 7) / 8, 1);
                if (!_deferred) _requests.Add(AsyncGPUReadback.Request(buffer));
                else
                {
                    int level = mip;
                    _pending++;
                    try { AsyncGPUReadback.Request(buffer, request => Complete(request, level)); }
                    catch { _pending--; throw; }
                }
            }
        }
        catch(Exception exception){BridgeCreationDiagnostics.Capture(exception); error="Atlas channel submission: "+exception.Message;return false;}
        return true;
    }

    // Unity only guarantees the returned data during the callback. The texture is private
    // until every mip has succeeded, even if requests finish out of order.
    private void Complete(AsyncGPUReadbackRequest request, int level)
    {
        try
        {
            if (_closing || _readFailure != null) return;
            if (request.hasError) _readFailure = "Moving-road GPU atlas readback failed at mip " + level;
            else Texture.SetPixelData(request.GetData<byte>(), level);
        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  _readFailure = "Atlas channel readback: " + exception.Message; }
        finally
        {
            _pending--;
            if (_closing && Ready) TryDispose(out _);
        }
    }

    internal bool TryRead(out string? error)
    {
        error=null;
        if(_closing){error="Atlas channel is already closing.";return false;}
        if(_deferred)
        {
            error = Ready ? _readFailure : "Atlas channel readback is still pending.";
            return error == null;
        }
        try
        {
            // Await every request and report actual API errors before copying mip data.
            for(int mip=0;mip<_requests.Count;mip++)
            {
                var request=_requests[mip];request.WaitForCompletion();
                if(!request.done || request.hasError){error="Moving-road GPU atlas readback failed at mip "+mip;return false;}
            }
            for(int mip=0;mip<_requests.Count;mip++)Texture.SetPixelData(_requests[mip].GetData<byte>(),mip);
            return true;
        }
        catch(Exception exception){BridgeCreationDiagnostics.Capture(exception); error="Atlas channel readback: "+exception.Message;return false;}
    }

    internal bool TryDispose(out string? error)
    {
        _closing = true;
        error = null;
        // Deferred requests retain this object through their callbacks. The last callback
        // completes cleanup without a live world or generation pump.
        if (!Ready || _disposed) return true;
        if (Release(wait: true, out error))
        {
            PendingCleanup.Remove(this);
            return true;
        }
        // Includes failed submission before TryCreate could hand a channel to its owner.
        if (!PendingCleanup.Contains(this)) PendingCleanup.Add(this);
        return false;
    }

    internal static void RetryCleanup(bool wait)
    {
        for (int i = PendingCleanup.Count - 1; i >= 0; i--)
            if (PendingCleanup[i].Release(wait, out _)) PendingCleanup.RemoveAt(i);
    }

    // Transfer page resources before attempting release. A failed page must not be
    // released a second time by the enclosing composition's finally block.
    internal static bool ReleasePage(RenderTexture[] targets, ComputeShader? program, out string? error)
    {
        var page = new MovableAtlasChannel { _program = program };
        foreach (var target in targets) if (target != null) page._mips.Add(target);
        Array.Clear(targets, 0, targets.Length);
        return page.TryDispose(out error);
    }

    private bool Release(bool wait, out string? error)
    {
        error = null;
        List<string>? failures = null;
        void Failed(string message) => (failures ??= new List<string>()).Add(message);
        for(int i=_requests.Count-1;i>=0;i--)
        {
            try
            {
                var request = _requests[i];
                if (!request.done && wait) request.WaitForCompletion();
                if (request.done) _requests.RemoveAt(i);
                else if (wait) Failed("readback wait: completion unconfirmed");
            }
            catch(Exception exception){BridgeCreationDiagnostics.Capture(exception); Failed("readback wait: "+exception.Message);}
        }
        // A request whose completion could not be established can still read these buffers.
        // Retain ownership for retry instead of releasing GPU inputs under an active request.
        if(_requests.Count==0)
        {
            for(int i=_buffers.Count-1;i>=0;i--)
                try{_buffers[i].Dispose();_buffers.RemoveAt(i);}catch(Exception exception){BridgeCreationDiagnostics.Capture(exception); Failed("buffer release: "+exception.Message);}
            for(int i=_mips.Count-1;i>=0;i--)
            {
                var mip = _mips[i];
                if (!_released.Contains(mip))
                {
                    try { mip.Release(); _released.Add(mip); }
                    catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  Failed("mip release: " + exception.Message); continue; }
                }
                try { UnityEngine.Object.Destroy(mip); _mips.RemoveAt(i); _released.Remove(mip); }
                catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  Failed("mip destruction: " + exception.Message); }
            }
            if(Texture!=null)try{UnityEngine.Object.Destroy(Texture);Texture=null!;}catch(Exception exception){BridgeCreationDiagnostics.Capture(exception); Failed("texture destruction: "+exception.Message);}
            if(_program!=null)try{UnityEngine.Object.Destroy(_program);_program=null;}catch(Exception exception){BridgeCreationDiagnostics.Capture(exception); Failed("program destruction: "+exception.Message);}
        }
        _disposed=_requests.Count==0&&_buffers.Count==0&&_mips.Count==0&&Texture==null&&_program==null;
        if(failures!=null)error=string.Join("; ",failures);
        return _disposed&&error==null;
    }

    public void Dispose()=>TryDispose(out _);
}
