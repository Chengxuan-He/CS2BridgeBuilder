using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using BridgeBuilder.Bridges;
using Game.Rendering;
using Unity.Mathematics;
using UnityEngine;
using BridgeBuilder.Runtime;

if (args.Length == 2 && args[0] == "--culling")
{
    CullingCheck.Run(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--waterfront")
{
    WaterfrontCheck.Run(args[1]);
    return;
}
var folder=args[0];
var lines=File.ReadAllLines(Path.Combine(folder,"bindings.txt"));
int meshId=args.Length>1?int.Parse(args[1]):1;
var first=Array.FindIndex(lines,l=>l.Contains($"mesh={meshId} material="));
var end=Array.FindIndex(lines,first+1,l=>l.StartsWith("draw="));
var block=lines[first..end];
var parameters=new BatchDataHelpers.CompositionParameters();
float[] Values(string s)=>s.Split(',').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray();
float4 V(string s){var a=Values(s);return new(a[0],a[1],a[2],a[3]);}
object boxed=parameters;
for(int i=0;i<8;i++){
 var line=block.Single(l=>l.StartsWith($"colossal_CompositionMatrix{i} columns="));
 var v=line.Split('=')[1].Split(';').Select(V).ToArray();
 typeof(BatchDataHelpers.CompositionParameters).GetField("m_CompositionMatrix"+i)!.SetValue(boxed,new float4x4(v[0],v[1],v[2],v[3]));
}
for(int i=0;i<4;i++)typeof(BatchDataHelpers.CompositionParameters).GetField("m_CompositionSync"+i)!.SetValue(boxed,V(block.Single(l=>l.StartsWith($"block colossal_CompositionSync{i}=" )).Split('=')[1]));
var transform=block.Single(l=>l.StartsWith("drawTransform columns=")).Split('=')[1].Split(';').Select(V).ToArray();
typeof(BatchDataHelpers.CompositionParameters).GetField("m_TransformMatrix")!.SetValue(boxed,new float3x4(transform[0].xyz,transform[1].xyz,transform[2].xyz,transform[3].xyz));
parameters=(BatchDataHelpers.CompositionParameters)boxed;
var deformation=new MovableCompositionDeformation(parameters,float3.zero);
using var reader=new BinaryReader(File.OpenRead(Path.Combine(folder,$"mesh-{meshId}.bin")));
if(reader.ReadInt32()!=0x314D5042)throw new Exception("capture format");
int count=reader.ReadInt32(),ac=reader.ReadInt32();
var attributes=new Dictionary<int,(int format,int dimension,int stream,int offset)>();
for(int i=0;i<ac;i++)attributes.Add(reader.ReadInt32(),(reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32()));
var buffers=new List<(int stride,byte[] data)>();
for(int i=reader.ReadInt32();i>0;i--)buffers.Add((reader.ReadInt32(),reader.ReadBytes(reader.ReadInt32())));
var positions=new float3[count];var packed=new Vector3[count];var selectors=new Color32[count];var uv=new float4[count];
for(int i=0;i<count;i++){
 var a=attributes[0];var b=buffers[a.stream];int p=i*b.stride+a.offset;
 packed[i]=new(BitConverter.ToSingle(b.data,p),BitConverter.ToSingle(b.data,p+4),BitConverter.ToSingle(b.data,p+8));
 a=attributes[3];b=buffers[a.stream];p=i*b.stride+a.offset;selectors[i]=new(b.data[p],b.data[p+1],b.data[p+2],b.data[p+3]);
 a=attributes[4];b=buffers[a.stream];p=i*b.stride+a.offset;
 float H(int offset)=>(float)BitConverter.UInt16BitsToHalf(BitConverter.ToUInt16(b.data,offset));
 uv[i]=new(H(p),H(p+2),H(p+4),H(p+6));
 positions[i]=deformation.Evaluate(packed[i],new Vector3(0,1,0),new Vector4(1,0,0,1),Vector4.zero,selectors[i]).Position;
}
var segments=new List<object>();
var profile=new List<BridgePreviewBeamProfile.Edge>();
var roles=block.Single(l=>l.StartsWith("source=")).Split("pieces=")[1].Split(" | ")
 .Select(p=>p.Split(':').Last().Contains("Surface")?1:p.Split(':').Last().Contains("Bottom")?2:0).ToArray();
for(int sub=0,sc=reader.ReadInt32();sub<sc;sub++){
 reader.ReadInt32();int ic=reader.ReadInt32();var indices=Enumerable.Range(0,ic).Select(_=>reader.ReadInt32()).ToArray();
 for(int t=0;t<ic;t+=3)for(int j=0;j<3;j++){
  int a=indices[t+j],b=indices[t+(j+1)%3];
  if(packed[a].z!=1||packed[b].z!=1||math.distance(positions[a],positions[b])<1e-6f)continue;
  segments.Add(new{sub,a=new[]{positions[a].x,positions[a].y,positions[a].z},b=new[]{positions[b].x,positions[b].y,positions[b].z},alpha=selectors[a].a});
  profile.Add(new(positions[a].xy,positions[b].xy,uv[a],uv[b],sub,roles[sub]));
 }
}
float station=positions[Array.FindIndex(packed,p=>p.z==1)].z;
var strips=BridgePreviewBeamProfile.Build(profile);
if(args.Contains("--inspect")){
 Console.WriteLine(JsonSerializer.Serialize(new{capture=folder,mesh=meshId,vertices=count,segments,stripCount=strips.Length},new JsonSerializerOptions{WriteIndented=true}));return;
}
if(strips.Length==0)throw new Exception("real beam contour not closed");
float area=0;
foreach(var s in strips){area+=(s.B.x-s.A.x)*((s.D.y-s.A.y)+(s.C.y-s.B.y))*.5f;
 if(math.max(s.C.y,s.D.y)>(args.Contains("--rail")?.101f:.401f))throw new Exception("railing gap filled");
 if(!args.Contains("--rail") && s.Source.Texture((s.A.x+s.B.x)*.5f).y!=.03125f)throw new Exception("native UV rate changed");}
int checks=0;
void Check(bool value,string text){checks++;if(!value)throw new Exception(text);}
float loX=strips.Min(s=>s.A.x),hiX=strips.Max(s=>s.B.x),loY=strips.Min(s=>Math.Min(s.A.y,s.B.y)),hiY=strips.Max(s=>Math.Max(s.C.y,s.D.y));
float4x4 CapLine(float x){float h=hiY-loY;return new(new float4(x,0,loY,0),new float4(x,0,loY+h/3,h/3),new float4(x,0,loY+2*h/3,2*h/3),new float4(x,0,hiY,h));}
foreach(bool reverse in new[]{false,true}){
 var cap=new BatchDataHelpers.CompositionParameters{m_CompositionMatrix0=CapLine(loX),m_CompositionMatrix2=CapLine(hiX),
 m_TransformMatrix=new float3x4(new float3(1,0,0),new float3(0,0,-1),new float3(0,1,0),new float3(0,0,station))};
 var evaluate=new MovableCompositionDeformation(cap,float3.zero);
 foreach(var s in strips){var finalVertices=new List<float3>();foreach(var p in new[]{s.A,s.B,s.C,s.D}){
  float x=(p.x-loX)/(hiX-loX);var original=s.Source.Texture(p.x);
  var value=evaluate.Evaluate(new(x,0,(p.y-loY)/(hiY-loY)),reverse?new(0,1,0):new(0,-1,0),new(1,0,0,1),new(original.x,original.y,x,original.w),new(0,2,0,0));
  Check(math.distance(value.Position.xy,p)<.00001f,"cap profile geometry");
  Check(math.abs(value.Position.z-station)<.00001f,"end station");
  Check(math.abs(value.UV.y-(p.y-loY)*original.y)<.000001f,"native vertical UV density");
  Check(value.Normal.z==(reverse?-1:1),"outward normal");
  finalVertices.Add(value.Position);
 }
 var finalIndices=s.Indices(reverse).ToArray();
 for(int t=0;t<finalIndices.Length;t+=3){
  var a=finalVertices[finalIndices[t]];var b=finalVertices[finalIndices[t+1]];var c=finalVertices[finalIndices[t+2]];
  Check(math.cross(b-a,c-a).z*(reverse?-1:1)>0f,"final packed/deformed indexed triangle area and outward winding");
 }
 }
}
void Rect(List<BridgePreviewBeamProfile.Edge> e,float left,float right,float bottom,float top,int role){
 var a=new float2(left,bottom);var b=new float2(right,bottom);var c=new float2(right,top);var d=new float2(left,top);var uv=new float4(0,.03125f,0,0);
 e.Add(new(a,b,uv,uv,0,role==3?2:0));e.Add(new(b,c,uv,uv,0,0));e.Add(new(c,d,uv,uv,0,role==3?1:0));e.Add(new(d,a,uv,uv,0,0));}
float Area(BridgePreviewBeamProfile.Strip[] s)=>s.Sum(p=>(p.B.x-p.A.x)*((p.D.y-p.A.y)+(p.C.y-p.B.y))*.5f);
var fixture=new List<BridgePreviewBeamProfile.Edge>();Rect(fixture,-5,7,-2,0,3);Rect(fixture,-1,1,-1.5f,-.5f,0);Rect(fixture,6,6.2f,1,1.2f,0);
Check(math.abs(Area(BridgePreviewBeamProfile.Build(fixture))-22)<.00001f,"asymmetric beam preserves internal void and excludes rail");
fixture.Clear();Rect(fixture,-5,-1,-2,0,3);Rect(fixture,1,7,-2,0,3);
Check(math.abs(Area(BridgePreviewBeamProfile.Build(fixture))-20)<.00001f,"open median remains open");
fixture.Clear();Rect(fixture,-5,7,-2,0,3);Rect(fixture,6,6.2f,0,1.2f,0);
Check(math.abs(Area(BridgePreviewBeamProfile.Build(fixture))-24)<.00001f,"attached railing does not suppress beam or fill rail gap");
fixture.Clear();Rect(fixture,-5,-.5f,-2,0,3);Rect(fixture,0,7,-2,0,3);
fixture.RemoveAll(e=>e.A.x==e.B.x && (e.A.x==-.5f||e.A.x==0));
Check(math.abs(Area(BridgePreviewBeamProfile.Build(fixture))-23)<.00001f,"open paired native sheet ends preserve median gap");
Console.WriteLine(JsonSerializer.Serialize(new{capture=folder,mesh=meshId,vertices=count,segments,stripCount=strips.Length,triangleCount=strips.Sum(s=>s.Indices(false).Count()/3),area,checks},new JsonSerializerOptions{WriteIndented=true}));

namespace BridgeBuilder.Bridges{
 internal static class MovableRoadGeometry{
  internal readonly struct Vertex{
   internal readonly float3 Position,Normal; internal readonly Vector4 UV;
   internal Vertex(float3 p,float3 n,Vector4 t,Vector4 uv,Color c){Position=p;Normal=n;UV=uv;}
  }
 }
}
