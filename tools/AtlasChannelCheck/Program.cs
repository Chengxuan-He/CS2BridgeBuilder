using BridgeBuilder.Bridges;
using UnityEngine;
using UnityEngine.Rendering;
var source=new RenderTexture(16,8,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
var shader=new ComputeShader();
void Check(bool value,string text){if(!value)throw new Exception(text);}
MovableAtlasChannel Create(int kind=0,bool tiled=false)
{Check(MovableAtlasChannel.TryCreate(shader,source,kind,tiled,out var channel,out var error),error??"Creation failed");return channel;}
using(var a=Create())using(var b=Create(1,true))
{
 Check(ComputeBuffer.Live==10,"Expected two mip chains");
 Check(a.TryRead(out _)&&b.TryRead(out _),"Successful read rejected");
 Check(a.Texture.Writes==5&&b.Texture.Writes==5,"Missing mip copy");
 Check(!a.Texture.Linear&&b.Texture.Linear&&b.Texture.wrapMode==TextureWrapMode.Repeat,"Settings changed");
}
Check(ComputeBuffer.Live==0&&!source.Released,"Ownership changed");
AsyncGPUReadback.FailRequestAt=AsyncGPUReadback.Count+2;
Check(!MovableAtlasChannel.TryCreate(shader,source,2,false,out var failed,out var cause)&&failed==null&&cause!=null,"Submission must return failure");
Check(ComputeBuffer.Live==0,"Partial submission leaked");AsyncGPUReadback.FailRequestAt=-1;
using(var read=Create())
{
 AsyncGPUReadback.Error=true;Check(!read.TryRead(out cause)&&cause!=null&&read.Texture.Writes==0,"Failed mip exposed copied texture");AsyncGPUReadback.Error=false;
}
using(var read=Create())
{
 Texture2D.FailWrite=2;Check(!read.TryRead(out cause)&&cause!=null,"SetPixelData fault escaped or became success");Texture2D.FailWrite=-1;
}
var retry=Create();AsyncGPUReadback.FailWaitOnce=true;
Check(!retry.TryDispose(out cause)&&cause!=null&&ComputeBuffer.Live==5,"Unconfirmed GPU request input released");
Check(retry.TryDispose(out cause)&&cause==null&&ComputeBuffer.Live==0,"Wait retry lost ownership");
retry=Create();ComputeBuffer.FailDisposeOnce=true;RenderTexture.FailReleaseOnce=true;UnityEngine.Object.FailDestroyOnce=true;
Check(!retry.TryDispose(out cause)&&cause!=null&&cause.Contains("buffer release")&&cause.Contains("mip release")&&cause.Contains("destruction"),"Independent cleanup failures were masked");
Check(ComputeBuffer.Live==1,"One release failure prevented all other buffer cleanup");
Check(retry.TryDispose(out cause)&&cause==null&&ComputeBuffer.Live==0,"Cleanup retry failed");
Check(retry.TryDispose(out _)&&!retry.TryRead(out _),"Disposed state is inconsistent");
Check(!MovableAtlasChannel.TryCreate(null!,source,0,false,out failed,out cause)&&failed==null&&cause!=null,"Invalid source accepted");
Check(!source.Released,"Borrowed source destroyed");
// TryCreate cannot hand a half-submitted channel back to the caller.
AsyncGPUReadback.FailRequestAt=AsyncGPUReadback.Count+2;
AsyncGPUReadback.FailWaitOnce=true;
Check(!MovableAtlasChannel.TryCreate(shader,source,0,false,out failed,out cause)
    && failed==null && cause!=null && cause.Contains("cleanup") && ComputeBuffer.Live==2,"Orphaned channel was released too early");
MovableAtlasChannel.RetryCleanup(false);
Check(ComputeBuffer.Live==2,"Update blocked or released a pending request");
MovableAtlasChannel.RetryCleanup(true);
Check(ComputeBuffer.Live==0,"Lost failed submission");
AsyncGPUReadback.FailRequestAt=-1;
retry=Create();
ComputeBuffer.FailDisposeOnce=true;
UnityEngine.Object.FailDestroyOnce=true;
retry.Dispose();
Check(ComputeBuffer.Live==1,"Dispose lost buffer retry");
MovableAtlasChannel.RetryCleanup(false);
Check(ComputeBuffer.Live==0 && retry.TryDispose(out _),"Frame retry failed");

MovableAtlasChannel Deferred()
{
 Check(MovableAtlasChannel.TryCreate(shader,source,0,false,out var channel,out var reason,true),reason??"Deferred submission failed");
 return channel;
}
using(var deferred=Deferred())
{
 Check(!deferred.Ready && !deferred.TryRead(out _),"Pending read exposed");
 AsyncGPUReadback.CompleteAll();
 Check(deferred.Ready && deferred.TryRead(out _) && deferred.Texture.Writes==5,"Incomplete deferred mips");
}
using(var deferred=Deferred())
{
 AsyncGPUReadback.Error=true;AsyncGPUReadback.CompleteAll();AsyncGPUReadback.Error=false;
 Check(deferred.Ready&&!deferred.TryRead(out cause)&&cause!=null&&deferred.Texture.Writes==0,"Deferred read error reported success");
}
var cancelled=Deferred();var cancelledTexture=cancelled.Texture;
cancelled.Dispose();Check(ComputeBuffer.Live==5,"Cancellation freed active buffers");
AsyncGPUReadback.CompleteAll();
Check(ComputeBuffer.Live==0 && cancelledTexture.Writes==0,"Callbacks leaked or published a cancelled channel");
AsyncGPUReadback.FailRequestAt=AsyncGPUReadback.Count+3;
Check(!MovableAtlasChannel.TryCreate(shader,source,0,false,out failed,out cause,true)&&failed==null&&ComputeBuffer.Live==3,"Deferred partial submit release");
AsyncGPUReadback.CompleteAll();
Check(ComputeBuffer.Live==0 && !source.Released,"Lost partial asynchronous channel");
var target=new RenderTexture(16,8,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
var targets=new[]{target};
RenderTexture.FailReleaseOnce=true;
Check(!MovableAtlasChannel.ReleasePage(targets,shader,out cause) && !target.Released && targets[0]==null,
    "Page cleanup lost ownership or kept duplicate resources");
MovableAtlasChannel.RetryCleanup(false);
Check(target.Released && !source.Released,"Page target cleanup was not retried");
var lease = new GenerationGpuLease();
var leasedBuffer = new ComputeBuffer(4,4);
lease.Buffers.Add(leasedBuffer);
int shaderAttempts=0;
lease.ReleaseShaders=()=>{if(++shaderAttempts==1)throw new InjectedFailure();};
var work=new GenerationWork("cancel GPU lease",()=>true);
work.Start(async()=>{using(lease)await lease.Read(leasedBuffer,new byte[16]);});
work.Cancel();
Check(work.Completion!.IsCanceled,"GPU read did not cancel");
Check(ComputeBuffer.Live==1&&shaderAttempts==0,"Cancelled lease released before callback");
ComputeBuffer.FailDisposeOnce=true;
AsyncGPUReadback.CompleteAll();
Check(ComputeBuffer.Live==1&&shaderAttempts==1,"First release failure lost resources");
GenerationGpuLease.RetryCleanup();
lease.Dispose();GenerationGpuLease.RetryCleanup();
Check(ComputeBuffer.Live==0&&shaderAttempts==2,"Lease retry missed a resource or released twice");
var batch = new GenerationGpuLease();
batch.Buffers.Add(new ComputeBuffer(1,4)); batch.Buffers.Add(new ComputeBuffer(1,4));
ComputeBuffer.FailuresRemaining = 2;
BridgeBuilder.Mod.Log.Calls = 0;
batch.Dispose();
Check(ComputeBuffer.Live == 2 && BridgeBuilder.Mod.Log.Calls == 1 && BridgeBuilder.Mod.Log.First is InjectedFailure && BridgeBuilder.Mod.Log.Text.Contains("2 buffer"), "Expected one warning with the first buffer failure and count");
GenerationGpuLease.RetryCleanup();
Check(ComputeBuffer.Live == 0 && BridgeBuilder.Mod.Log.Calls == 1, "Failed log delivery must preserve silent retry");
SkinBoundsCheck.Run();
Console.WriteLine("PASS deferred callback cancellation, out-of-order mips, partial submission and automatic cleanup retry.");
Console.WriteLine("PASS channel submission, readback and mip copy failures, independent cleanup, ownership and retry. Managed fault injection only.");
public class InjectedFailure : Exception { }

namespace BridgeBuilder
{
 internal static class Mod { internal static class Log { internal static int Calls; internal static Exception? First; internal static string Text = ""; internal static void Warn(Exception cause, string message) { Calls++; First = cause; Text = message; throw new Exception("Offline sink"); } internal static void Warn(string message) { } internal static void Info(string message) { } } }
}

namespace UnityEngine
{
 public class Object
 {
  public static bool FailDestroyOnce; public static int DestroyedShaders;
  public static void Destroy(object o) {if(FailDestroyOnce){FailDestroyOnce=false;throw new InjectedFailure();}}
  public static void DestroyImmediate(ComputeShader shader) { Destroy(shader); DestroyedShaders++; }
 }
 public enum TextureFormat { BC7 }
 public enum TextureWrapMode { Repeat, Clamp }
 public enum RenderTextureFormat { ARGB32 }
 public enum RenderTextureReadWrite { Linear }
 public class Texture2D
 {
  public static int FailWrite=-1; public int mipmapCount = 5, anisoLevel, Writes; public bool Linear; public TextureWrapMode wrapMode;
  public Texture2D(int w,int h,TextureFormat f,bool mip,bool linear) { Linear=linear; }
  private readonly HashSet<int> _written=new();
  public void SetPixelData<T>(T[] data,int mip) { if(mip==FailWrite)throw new InjectedFailure(); if(!_written.Add(mip)) throw new Exception("Duplicate mip."); Writes++; }
 }
 public class RenderTexture
 {
  public static bool FailReleaseOnce; public int width,height; public bool enableRandomWrite,Released;
  public RenderTexture(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite r) {width=w;height=h;}
  public bool Create()=>true;
  public void Release() {if(FailReleaseOnce){FailReleaseOnce=false;throw new InjectedFailure();}if(Released)throw new Exception("Double release");Released=true;}
 }
 public class ComputeBuffer : IDisposable
 {
  public static int Live, FailuresRemaining; public static bool FailDisposeOnce; public UnityEngine.Rendering.RequestState? State;
  public ComputeBuffer(int n,int stride) {Live++;}
  public object? Data;
  public void SetData(object data) => Data=data;
  public void GetData(Array data)
  {
   if(GenerationWork.Current!=null)throw new InvalidOperationException("Unexpected blocking read");
   ((Array)Data!).CopyTo(data,0);
  }
  public void Dispose() {if(FailuresRemaining > 0){FailuresRemaining--;throw new InjectedFailure();} if(FailDisposeOnce){FailDisposeOnce=false;throw new InjectedFailure();} if(State!=null && !State.Done) throw new Exception("Buffer released before readback."); Live--; }
 }
 public partial class ComputeShader
 {
  public int FindKernel(string s)=>0;
  public void SetInt(string s,int v) { }
  public void SetInts(string s,params int[] v) { }
  public void SetTexture(int k,string s,RenderTexture t) { }
  public void SetBuffer(int k,string s,ComputeBuffer b) { BindPreview(s,b); }
  public void Dispatch(int k,int x,int y,int z) { if(x<1 || y<1) throw new Exception("Empty dispatch."); }
 }
}
namespace UnityEngine.Rendering
{
 public static class DataCopy { public static void CopyTo<T>(this T[] source,T[] target)=>source.CopyTo(target,0); }
 public class RequestState { public bool Done; public object? Data; }
 public struct AsyncGPUReadbackRequest
 {
  public RequestState State; public bool done=>State.Done; public bool hasError=>AsyncGPUReadback.Error;
  public void WaitForCompletion() {if(AsyncGPUReadback.FailWaitOnce){AsyncGPUReadback.FailWaitOnce=false;throw new InjectedFailure();}State.Done=true;}
  public T[] GetData<T>() { if(!done)throw new Exception("Early read.");return State.Data as T[]??Array.Empty<T>(); }
 }
 public static class AsyncGPUReadback
 {
  public static int Count,FailRequestAt=-1; public static bool Error,FailWaitOnce;
  public static AsyncGPUReadbackRequest Request(UnityEngine.ComputeBuffer b)
  { if(++Count==FailRequestAt)throw new InjectedFailure();b.State=new(){Data=b.Data};return new(){State=b.State}; }
  private static readonly Stack<Action> Callbacks=new();
  public static AsyncGPUReadbackRequest Request(UnityEngine.ComputeBuffer b,Action<AsyncGPUReadbackRequest> callback)
  { var request=Request(b);Callbacks.Push(()=>{request.State.Done=true;callback(request);});return request; }
  public static void CompleteAll(){while(Callbacks.Count!=0)Callbacks.Pop()();}
 }
}
