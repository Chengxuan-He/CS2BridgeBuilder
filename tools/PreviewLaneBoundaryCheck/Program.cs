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
using System.Diagnostics;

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
long referenceTicks=0,optimizedTicks=0;int framingBefore=0,framingAfter=0;
var reports=new List<object>();float start=float.Parse(args[1],CultureInfo.InvariantCulture),end=float.Parse(args[2],CultureInfo.InvariantCulture);
var framingContributions=new List<BridgePreviewFraming.Contribution>();
var orderedFramingReference=new List<Bounds>();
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
 var sourceIndices=new List<int[]>();var referenceIndices=new List<int[]>();var referenceCorners=new List<int>();var referenceWeights=new List<float>();
 for(int sub=0,sc=reader.ReadInt32();sub<sc;sub++){
  reader.ReadInt32();int ic=reader.ReadInt32();var ids=Enumerable.Range(0,ic).Select(_=>reader.ReadInt32()).ToArray();
  sourceIndices.Add(ids);var referenceSub=new List<int>();
  for(int t=0;t<ic;t+=3){inputTriangles++;var p=pos[ids[t]];var q=pos[ids[t+1]];var r=pos[ids[t+2]];
   var poly=ReferenceClipTriangle(p,q,r,Station,new(start,end));outputTriangles+=Math.Max(0,poly.Count-2);
   for(int j=2;j<poly.Count;j++)foreach(var w in new[]{poly[0],poly[j-1],poly[j]})
   {referenceSub.Add(referenceCorners.Count/3);referenceCorners.AddRange(new[]{ids[t],ids[t+1],ids[t+2]});referenceWeights.AddRange(new[]{w.x,w.y,w.z});}
   foreach(var w in poly){float z=Station(p*w.x+q*w.y+r*w.z);Check(z>=start-.0001f&&z<=end+.0001f,"presentation overrun");afterMin=Math.Min(afterMin,z);afterMax=Math.Max(afterMax,z);}
  }
  referenceIndices.Add(referenceSub.ToArray());
 }
 var source=new BridgePreviewLaneCut.Source(pos,attributes.Select(a=>new VertexAttributeDescriptor((VertexAttribute)a.Key,(VertexAttributeFormat)a.Value.F,a.Value.D,a.Value.S)).ToArray(),
  attributes.Select(a=>a.Value.O).ToArray(),buffers.Select(b=>b.Stride).ToArray(),buffers.Select(b=>b.Bytes).ToArray(),sourceIndices.ToArray());
 var sourceHash=source.Streams.Select(System.Security.Cryptography.SHA256.HashData).ToArray();
 var cancelled = new CancellationToken(true);
 try
 {
  BridgePreviewLaneCut.Calculate(source,input,new(start,end),cancelled);
  throw new Exception("cancelled lane calculation ran");
 }
 catch(OperationCanceledException e){Check(e.CancellationToken == cancelled,"unexpected lane cancellation");}
 var actual=Task.Run(()=>BridgePreviewLaneCut.Calculate(source,input,new(start,end))).GetAwaiter().GetResult();
 ReferenceCalculate(source,input,new(start,end));
 long started=Stopwatch.GetTimestamp();var referenceResult=ReferenceCalculate(source,input,new(start,end));referenceTicks+=Stopwatch.GetTimestamp()-started;
 started=Stopwatch.GetTimestamp();var optimizedResult=BridgePreviewLaneCut.Calculate(source,input,new(start,end));optimizedTicks+=Stopwatch.GetTimestamp()-started;
 Check((referenceResult==null)==(optimizedResult==null),"reference cutter no-op identity");
 if(referenceResult!=null)for(int s=0;s<referenceResult.Streams.Length;s++)Check(referenceResult.Streams[s].SequenceEqual(optimizedResult!.Streams[s]),"timed original cutter stream equality");
 if(pos.All(p=>Station(p)>=start&&Station(p)<=end))Check(actual==null,"interior no-op retains original source");
 else if(args.Length>3)
 {
  Check(actual!=null,"boundary result");
  for(int sub=0;sub<referenceIndices.Count;sub++)Check(actual!.Indices[sub].SequenceEqual(referenceIndices[sub]),"exact reference index order");
  var encoded=buffers.Select(b=>new byte[referenceCorners.Count/3*b.Stride]).ToArray();
  foreach(var entry in attributes)
  {
   var attr=entry.Value;var channel=RecordedVertexChannels.Interpolate(new VertexAttributeDescriptor((VertexAttribute)entry.Key,(VertexAttributeFormat)attr.F,attr.D,attr.S),buffers[attr.S].Bytes,buffers[attr.S].Stride,attr.O,count,referenceCorners.ToArray(),referenceWeights.ToArray());
   int width=referenceCorners.Count==0?0:channel.Length/(referenceCorners.Count/3);
   for(int i=0;i<referenceCorners.Count/3;i++)Buffer.BlockCopy(channel,i*width,encoded[attr.S],i*buffers[attr.S].Stride+attr.O,width);
  }
  for(int s=0;s<encoded.Length;s++)Check(actual!.Streams[s].SequenceEqual(encoded[s]),"exact original algorithm full vertex stream");
 }
 for(int s=0;s<source.Streams.Length;s++)Check(System.Security.Cryptography.SHA256.HashData(source.Streams[s]).SequenceEqual(sourceHash[s]),"shared source immutable");
 Check(BridgePreviewLaneCut.Calculate(source,input,new(beforeMin-1,beforeMax+1))==null,"uncut instance sharing source remains unchanged");
 var framingIndices=sourceIndices.SelectMany(x=>x).ToArray();int transformed=0;
 Vector3 FramingPoint(int index)=>new(pos[index].x*.731f,Station(pos[index]),pos[index].y*.93f);
 var originalBounds=new Bounds(FramingPoint(framingIndices[0]),Vector3.zero);
 foreach(var index in framingIndices)originalBounds.Encapsulate(FramingPoint(index));
 var batchedBounds=BridgePreviewFraming.Measure(pos.Length,framingIndices,index=>{transformed++;return FramingPoint(index);});
 Check(math.all(math.asuint((float3)originalBounds.center)==math.asuint((float3)batchedBounds.center))&&math.all(math.asuint((float3)originalBounds.extents)==math.asuint((float3)batchedBounds.extents)),"framing bounds bitwise unchanged");
 Check(transformed==framingIndices.Distinct().Count(),"framing transforms each indexed vertex once");
 using(var stop = new CancellationTokenSource())
 {
  int visited = 0;
  try
  {
   BridgePreviewFraming.Measure(pos.Length,framingIndices,index=>{
    visited++;stop.Cancel();return FramingPoint(index);
   },stop.Token);
   throw new Exception("framing completed after in-mesh cancellation");
  }
  catch(OperationCanceledException e){Check(e.CancellationToken == stop.Token && visited==1,"framing continued after cancellation");}
 }
 // Interleave immediate contributions exactly as skin/beam bounds interleave with deferred meshes.
 var immediate=new Bounds(new Vector3(mesh*.137f,-.000003f,mesh*.731f),new Vector3(.001f,2.71f,.09f));
 framingContributions.Add(new BridgePreviewFraming.Contribution(immediate));orderedFramingReference.Add(immediate);
 framingContributions.Add(new BridgePreviewFraming.Contribution(token=>BridgePreviewFraming.Measure(pos.Length,framingIndices,FramingPoint,token)));
 orderedFramingReference.Add(originalBounds);
 framingBefore+=framingIndices.Length+1;framingAfter+=transformed;
 reports.Add(new{mesh,reverse,tiled,length,beforeMin,beforeMax,afterMin,afterMax,inputTriangles,outputTriangles});
}
var expectedFraming=orderedFramingReference[0];
foreach(var bounds in orderedFramingReference.Skip(1))expectedFraming.Encapsulate(bounds);
for(int replay=0;replay<2;replay++)
{
 var result=BridgePreviewFraming.MeasureBatch(framingContributions);
 Check(math.all(math.asuint((float3)expectedFraming.center)==math.asuint((float3)result.center))&&math.all(math.asuint((float3)expectedFraming.extents)==math.asuint((float3)result.extents)),"whole request framing matches original ordered bounds bitwise");
}
foreach(var format in new[]{VertexAttributeFormat.Float32,VertexAttributeFormat.Float16,VertexAttributeFormat.UNorm8}){
 byte[] source=format==VertexAttributeFormat.Float32?new[]{.125f,.5f,1f}.SelectMany(BitConverter.GetBytes).ToArray():format==VertexAttributeFormat.Float16?new[]{(ushort)0x3000,(ushort)0x3800,(ushort)0x3c00}.SelectMany(BitConverter.GetBytes).ToArray():new byte[]{16,64,128};
 var exact=RecordedVertexChannels.InterpolateScalars(format,1,source,new[]{0,1,2},new[]{0f,1f,0f});
 int width=source.Length/3;Check(exact.SequenceEqual(source[width..(width*2)]),"unchanged attribute bytes");
 var mixed=RecordedVertexChannels.InterpolateScalars(format,1,source,new[]{0,1,2},new[]{.5f,.5f,0f});
 if(format==VertexAttributeFormat.Float32)Check(BitConverter.ToSingle(mixed)==.3125f,"float UV interpolation");
 if(format==VertexAttributeFormat.UNorm8)Check(mixed[0]==40,"color interpolation");
}
int originalCalls=0,optimizedCalls=0;
foreach(var nonlinear in new[]{false,true})
foreach(var reverse in new[]{false,true})
foreach(var triangle in new[]{new[]{new Vector3(-1,.3f,-2),new Vector3(2,-.4f,.1f),new Vector3(.5f,.9f,2)},new[]{new Vector3(-0f,0,0),new Vector3(1,0,1),new Vector3(0,0,1)},new[]{new Vector3(-1,0,3),new Vector3(1,0,4),new Vector3(0,0,5)}})
{
 float Station(Vector3 p)=>(reverse?-1:1)*(nonlinear?p.z+.15f*p.x*p.x+.07f*p.z*p.z*p.z:p.z);
 var reference=ReferenceClipTriangle(triangle[0],triangle[1],triangle[2],p=>{originalCalls++;return Station(p);},new(0,1));
 var actual=new List<float3>();var scratch=new List<float3>();var values=new List<float>();var other=new List<float>();
 BridgePreviewLaneCut.ClipTriangle(triangle[0],triangle[1],triangle[2],p=>{optimizedCalls++;return Station(p);},new(0,1),actual,scratch,values,other);
 Check(reference.Count==actual.Count,"curved clip count");
 for(int i=0;i<actual.Count;i++)Check(math.all(math.asuint(reference[i])==math.asuint(actual[i])),"curved clip barycentrics bitwise unchanged");
}
Check(optimizedCalls<originalCalls,"cached polygon endpoints reduce evaluations");
Console.WriteLine(JsonSerializer.Serialize(new{capture=folder,curveEvidence="straight curve reconstructed from actual native bounds producer, not directly captured CurveMatrix",start,end,checks,originalCalls,optimizedCalls,framingBefore,framingAfter,referenceMs=referenceTicks*1000d/Stopwatch.Frequency,optimizedMs=optimizedTicks*1000d/Stopwatch.Frequency,reports},new JsonSerializerOptions{WriteIndented=true}));
static BridgePreviewLaneCut.Result? ReferenceCalculate(BridgePreviewLaneCut.Source source, MovableLaneDeformation.Input deformation, float2 domain)
    {
            var positions=source.Positions;var attributes=source.Attributes;var offsets=source.Offsets;
            var strides=source.Strides;var streams=source.Streams;var indices=source.Indices;
            float Station(Vector3 p)=>MovableLaneDeformation.EvaluateInput(deformation,
                new MovableRoadGeometry.Vertex(p,Vector3.up,new Vector4(1,0,0,1),Vector4.zero,Color.white),v=>v.y).Position.z;
            var station=positions.Select(Station).ToArray();
            if(station.All(z=>z>=domain.x && z<=domain.y))return null;
            var corners=new List<int>();var weights=new List<float>();
            var output=new int[indices.Length][];
            for(int sub=0;sub<indices.Length;sub++)
            {
                var triangles=new List<int>();var input=indices[sub];
                for(int t=0;t<input.Length;t+=3)
                {
                    int a=input[t],b=input[t+1],c=input[t+2];
                    var polygon=ReferenceClipTriangle(positions[a],positions[b],positions[c],Station,domain);
                    for(int j=2;j<polygon.Count;j++)
                        foreach(var w in new[]{polygon[0],polygon[j-1],polygon[j]})
                        {
                            triangles.Add(corners.Count/3);corners.AddRange(new[]{a,b,c});weights.AddRange(new[]{w.x,w.y,w.z});
                        }
                }
                output[sub]=triangles.ToArray();
            }
            var sourceCorners=corners.ToArray();var sourceWeights=weights.ToArray();
            var encoded=new byte[streams.Length][];
            for(int s=0;s<encoded.Length;s++)encoded[s]=new byte[corners.Count/3*strides[s]];
            for(int a=0;a<attributes.Length;a++)
            {
                var attribute=attributes[a];int s=attribute.stream;
                var channel=RecordedVertexChannels.Interpolate(attribute,streams[s],strides[s],offsets[a],positions.Length,sourceCorners,sourceWeights);
                int width=corners.Count==0?0:channel.Length/(corners.Count/3);
                for(int i=0;i<corners.Count/3;i++)Buffer.BlockCopy(channel,i*width,encoded[s],i*strides[s]+offsets[a],width);
            }
            return new BridgePreviewLaneCut.Result(encoded,output);
    }
static List<float3> ReferenceClipTriangle(Vector3 a,Vector3 b,Vector3 c,Func<Vector3,float> station,float2 domain)
    {
        Vector3 Position(float3 w)=>a*w.x+b*w.y+c*w.z;
        var polygon=new List<float3>{new(1,0,0),new(0,1,0),new(0,0,1)};
        foreach(var plane in new[]{(domain.x,1f),(domain.y,-1f)})
        {
            var clipped=new List<float3>();
            for(int j=0;j<polygon.Count;j++)
            {
                var u=polygon[j];var v=polygon[(j+1)%polygon.Count];
                float du=(station(Position(u))-plane.Item1)*plane.Item2;
                float dv=(station(Position(v))-plane.Item1)*plane.Item2;
                if(du>=0f)clipped.Add(u);
                if((du>=0f)==(dv>=0f))continue;
                float lo=0f,hi=1f;
                // Intersect the original shader position field, preserving source phase.
                for(int k=0;k<24;k++)
                {
                    float mid=(lo+hi)*.5f;
                    float d=(station(Position(math.lerp(u,v,mid)))-plane.Item1)*plane.Item2;
                    if((d>=0f)==(du>=0f))lo=mid;else hi=mid;
                }
                clipped.Add(math.lerp(u,v,(lo+hi)*.5f));
            }
            polygon=clipped;
        }
        return polygon;
    }
namespace BridgeBuilder.Bridges{
 internal static class GenerationWork{internal static Task<T> Background<T>(string name,Func<T> f)=>Task.FromResult(f());}
 internal static class MovableRoadGeometry{internal readonly record struct Vertex(Vector3 Position,Vector3 Normal,Vector4 Tangent,Vector4 UV,Color Color);}
 internal static class MovableLaneVisuals{internal sealed class Batch{internal bool Decal,GeometryTiling,Dilated;internal Matrix4x4 Transform,CurveMatrix;internal Vector4 Parameters,Dilation;}}
}
