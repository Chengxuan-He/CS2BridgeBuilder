using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Colossal.Mathematics;
using Game.Net;
using Game.Rendering;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using System.Runtime.InteropServices;

if(args.Length>3)
{
 var native=NativeLibrary.Load(Path.GetFullPath(args[3]));
 NativeLibrary.SetDllImportResolver(typeof(Colossal.AssetPipeline.Native.NativeMath).Assembly,
  (name,assembly,path)=>name=="PipelinePlugin"?native:IntPtr.Zero);
}

var folder=args[0];var lines=File.ReadAllLines(Path.Combine(folder,"bindings.txt"));
float[] Values(string s)=>s.Split(',').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray();
float4 V(string s){var a=Values(s);return new(a[0],a[1],a[2],a[3]);}
int checks=0;void Check(bool value,string text){checks++;if(!value)throw new Exception(text);}
var reports=new List<object>();float start=float.Parse(args[1],CultureInfo.InvariantCulture),end=float.Parse(args[2],CultureInfo.InvariantCulture);
for(int line=0;line<lines.Length;line++)
{
 if(!lines[line].StartsWith("draw=") || !(lines[line].EndsWith("Train Rails Mesh")||lines[line].EndsWith("Train Sleepers Mesh")))continue;
 int mesh=int.Parse(Regex.Match(lines[line],@"mesh=(\d+)").Groups[1].Value);
 int last=Array.FindIndex(lines,line+1,l=>l.StartsWith("draw="));if(last<0)last=lines.Length;var block=lines[line..last];
 var transform=block.Single(l=>l.StartsWith("drawTransform columns=")).Split('=')[1].Split(';').Select(V).ToArray();
 var center=transform[3].xyz;var bounds=V(block.Single(l=>l.StartsWith("boundsCenter=")).Split("boundsSize=")[1]);
 var parameters=V(block.Single(l=>l.StartsWith("block colossal_CurveParams Vector ")).Split(' ').Last());
 var scale=V(block.Single(l=>l.StartsWith("block colossal_CurveScale Vector ")).Split(' ').Last());
 float length=bounds.z-parameters.x;bool reverse=scale.w<scale.y;
 // This capture does not store CurveMatrix. Reconstruct the evidenced straight native
 // curve from the exact lane bounds producer, centre and directional edge fractions.
 float3 a=center+new float3(0,0,(reverse?1:-1)*length/2),d=center+new float3(0,0,(reverse?-1:1)*length/2);
 var curve=new Curve{m_Bezier=new Bezier4x3(a,math.lerp(a,d,1f/3),math.lerp(a,d,2f/3),d),m_Length=length};
 bool tiled=block.Any(l=>l.StartsWith("block colossal_DilationParams Vector "));
 var dilation=tiled?V(block.Single(l=>l.StartsWith("block colossal_DilationParams Vector ")).Split(' ').Last()):float4.zero;
 int tilingCount=tiled?(int)MathF.Round(1/dilation.x):0;
 var batch=new MovableLaneVisuals.Batch{Transform=Matrix4x4.Translate(center),Parameters=parameters,
 CurveMatrix=BatchDataHelpers.BuildCurveMatrix(curve,new float3x4(new(1,0,0),new(0,1,0),new(0,0,1),center),new float4(0,0,parameters.x,0),tilingCount),GeometryTiling=tiled,Dilation=dilation};
 var input=new MovableLaneDeformation.Input(batch);
 float Station(Vector3 p)=>MovableLaneDeformation.EvaluateInput(input,new(p,Vector3.up,new(1,0,0,1),Vector4.zero,Color.white),v=>v.y).Position.z;
 using var reader=new BinaryReader(File.OpenRead(Path.Combine(folder,$"mesh-{mesh}.bin")));
 Check(reader.ReadInt32()==0x314D5042,"capture format");int count=reader.ReadInt32(),ac=reader.ReadInt32();
 var attributes=new Dictionary<int,(int F,int D,int S,int O)>();for(int i=0;i<ac;i++)attributes.Add(reader.ReadInt32(),(reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32()));
 var buffers=new List<(int Stride,byte[] Bytes)>();for(int i=reader.ReadInt32();i>0;i--)buffers.Add((reader.ReadInt32(),reader.ReadBytes(reader.ReadInt32())));
 var pos=new Vector3[count];var pa=attributes[0];var data=buffers[pa.S];
 if(args.Length>3)
 foreach(var entry in attributes)
 {
  var attr=entry.Value;var desc=new VertexAttributeDescriptor((VertexAttribute)entry.Key,(VertexAttributeFormat)attr.F,attr.D,attr.S);
  var bytes=buffers[attr.S];var corners=new[]{0,1,2};
  var original=RecordedVertexChannels.Interpolate(desc,bytes.Bytes,bytes.Stride,attr.O,count,corners,new[]{0f,1f,0f});
  var worker=Task.Run(()=>RecordedVertexChannels.Interpolate(desc,bytes.Bytes,bytes.Stride,attr.O,count,corners,new[]{0f,1f,0f})).GetAwaiter().GetResult();
  Check(original.SequenceEqual(worker),"worker native exact channel");
  Check(worker.SequenceEqual(bytes.Bytes[(bytes.Stride+attr.O)..(bytes.Stride+attr.O+worker.Length)]),"raw native frame preserved");
  var mixed=RecordedVertexChannels.Interpolate(desc,bytes.Bytes,bytes.Stride,attr.O,count,corners,new[]{.5f,.25f,.25f});
  var workerMixed=Task.Run(()=>RecordedVertexChannels.Interpolate(desc,bytes.Bytes,bytes.Stride,attr.O,count,corners,new[]{.5f,.25f,.25f})).GetAwaiter().GetResult();
  Check(mixed.SequenceEqual(workerMixed),"worker native interpolated channel");
  Check(Task.Run(()=>RecordedVertexChannels.Interpolate(desc,bytes.Bytes,bytes.Stride,attr.O,count,Array.Empty<int>(),Array.Empty<float>())).GetAwaiter().GetResult().Length==0,"empty cut channel");
 }
 for(int i=0;i<count;i++){int p=i*data.Stride+pa.O;pos[i]=new(BitConverter.ToSingle(data.Bytes,p),BitConverter.ToSingle(data.Bytes,p+4),BitConverter.ToSingle(data.Bytes,p+8));}
 float beforeMin=pos.Min(Station),beforeMax=pos.Max(Station),afterMin=float.PositiveInfinity,afterMax=float.NegativeInfinity;int inputTriangles=0,outputTriangles=0;
 for(int sub=0,sc=reader.ReadInt32();sub<sc;sub++){
  reader.ReadInt32();int ic=reader.ReadInt32();var ids=Enumerable.Range(0,ic).Select(_=>reader.ReadInt32()).ToArray();
  for(int t=0;t<ic;t+=3){inputTriangles++;var p=pos[ids[t]];var q=pos[ids[t+1]];var r=pos[ids[t+2]];
   var poly=BridgePreviewLaneCut.ClipTriangle(p,q,r,Station,new(start,end));outputTriangles+=Math.Max(0,poly.Count-2);
   foreach(var w in poly){float z=Station(p*w.x+q*w.y+r*w.z);Check(z>=start-.0001f&&z<=end+.0001f,"presentation overrun");afterMin=Math.Min(afterMin,z);afterMax=Math.Max(afterMax,z);}
  }
 }
 reports.Add(new{mesh,reverse,tiled,length,beforeMin,beforeMax,afterMin,afterMax,inputTriangles,outputTriangles});
}
foreach(var format in new[]{VertexAttributeFormat.Float32,VertexAttributeFormat.Float16,VertexAttributeFormat.UNorm8}){
 byte[] source=format==VertexAttributeFormat.Float32?new[]{.125f,.5f,1f}.SelectMany(BitConverter.GetBytes).ToArray():format==VertexAttributeFormat.Float16?new[]{(ushort)0x3000,(ushort)0x3800,(ushort)0x3c00}.SelectMany(BitConverter.GetBytes).ToArray():new byte[]{16,64,128};
 var exact=RecordedVertexChannels.InterpolateScalars(format,1,source,new[]{0,1,2},new[]{0f,1f,0f});
 int width=source.Length/3;Check(exact.SequenceEqual(source[width..(width*2)]),"unchanged attribute bytes");
 var mixed=RecordedVertexChannels.InterpolateScalars(format,1,source,new[]{0,1,2},new[]{.5f,.5f,0f});
 if(format==VertexAttributeFormat.Float32)Check(BitConverter.ToSingle(mixed)==.3125f,"float UV interpolation");
 if(format==VertexAttributeFormat.UNorm8)Check(mixed[0]==40,"color interpolation");
}
Console.WriteLine(JsonSerializer.Serialize(new{capture=folder,curveEvidence="straight curve reconstructed from actual native bounds producer, not directly captured CurveMatrix",start,end,checks,reports},new JsonSerializerOptions{WriteIndented=true}));
namespace BridgeBuilder.Bridges{
 internal static class GenerationWork{internal static Task<T> Background<T>(string name,Func<T> f)=>Task.FromResult(f());}
 internal static class MovableRoadGeometry{internal readonly record struct Vertex(Vector3 Position,Vector3 Normal,Vector4 Tangent,Vector4 UV,Color Color);}
 internal static class MovableLaneVisuals{internal sealed class Batch{internal bool Decal,GeometryTiling,Dilated;internal Matrix4x4 Transform,CurveMatrix;internal Vector4 Parameters,Dilation;}}
}
