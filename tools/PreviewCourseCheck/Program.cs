using System.Reflection;
using System.Text.Json;
using Colossal.Mathematics;
using Unity.Mathematics;
using Game.Net;
using BridgeBuilder.Runtime;
var ty=typeof(GeometrySystem).GetNestedType("CalculateEdgeGeometryJob",BindingFlags.NonPublic)!;
var job=Activator.CreateInstance(ty);
var conform=ty.GetMethod("ConformLengths",BindingFlags.NonPublic|BindingFlags.Instance)!;
var results=new List<object>();int checks=0;
void Check(bool ok,string reason){checks++;if(!ok)throw new Exception(reason);}
foreach(var length in new[]{30.75f,76.0029f,128f})
foreach(var width in new[]{23.5f,32f})
foreach(var lateral in new[]{-width*.5f,width*.5f+2.25f})
foreach(var slope in new[]{0f,.02f,-.03f})
foreach(var reverse in new[]{false,true}){
 float offset=length==30.75f?.625f:4.560265f;
 float3 P(float z)=>new(0,30+z*slope,z);
 var c=new Bezier4x3(P(0),P(length/3),P(length*2/3),P(length));
 if(reverse)c=MathUtils.Invert(c);
 MathUtils.Divide(c,out var a,out var b,.5f);
 a=NetUtils.OffsetCurveLeftSmooth(a,lateral);b=NetUtils.OffsetCurveLeftSmooth(b,lateral);
 var direction=math.normalize((b.d-a.a).xz);
 var target=a.a;target.xz+=direction*offset;
 var endTarget=b.d;endTarget.xz-=direction*offset;
 var startT=BridgePreviewStraightCut.Parameter(a,b,target);
 var endT=BridgePreviewStraightCut.Parameter(MathUtils.Invert(b),MathUtils.Invert(a),endTarget);
 object[] inputs={a,b,startT,endT};conform.Invoke(job,inputs);
 var first=(Bezier4x3)inputs[0];var second=(Bezier4x3)inputs[1];
 Check(math.distance(first.a.xz,target.xz)<.00005f,"start reservation");
 Check(math.distance(second.d.xz,endTarget.xz)<.00005f,"end reservation");
 Check(math.distance(first.d.xz,(target.xz+endTarget.xz)*.5f)<.00005f,"equal native half domains");
 Check(math.distance(first.d,second.a)<.00005f,"shared midpoint");
 results.Add(new{length,width,lateral,slope,reverse,startT,endT,midpoint=first.d.z});
}
// Reproduce the captured Olympic fault with the real native intersection and conform helper.
var original=new Bezier4x3(new float3(0,30,0),new float3(0,30,10.25f),new float3(0,30,20.5f),new float3(0,30,30.75f));
MathUtils.Divide(original,out var oa,out var ob,.5f);
oa=NetUtils.OffsetCurveLeftSmooth(oa,11.75f);ob=NetUtils.OffsetCurveLeftSmooth(ob,11.75f);
var cut=new Line2.Segment(new float2(-12.374999f,.625f),new float2(12.374999f,.625f));
var hit=MathUtils.Intersect(oa.xz,cut,out var intersection,4);
Check(!hit,"captured zero-thickness cut rejection must reproduce");
var ot=BridgePreviewStraightCut.Parameter(oa,ob,new float3(oa.a.x,30,.625f));
object[] bad={oa,ob,1f,ot};conform.Invoke(job,bad);
Check(math.abs(((Bezier4x3)bad[0]).d.z-22.75f)<.00005f,"captured 3:1 midpoint must reproduce");
Console.WriteLine(JsonSerializer.Serialize(new{checks,cases=results.Count,originalIntersection=hit,originalMidpoint=((Bezier4x3)bad[0]).d.z,expectedMidpoint=15.375f,results},new JsonSerializerOptions{WriteIndented=true}));
