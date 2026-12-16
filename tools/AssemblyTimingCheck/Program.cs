using System.Globalization;
using System.Text.RegularExpressions;
using BridgeBuilder.Bridges;
static double Value(string line,string key)=>double.Parse(Regex.Match(line,@"(?:^|; )"+key+@"=(-?[0-9]+(?:\.[0-9]+)?)").Groups[1].Value,CultureInfo.InvariantCulture);
void Need(bool yes,string message){if(!yes)throw new Exception(message);}
foreach(bool success in new[]{true,false})
{
 Mod.Log.Rows.Clear();var t=new MovableAssemblyTiming("test", "Draw01");
 try
 {
  t.Stage("laneMaterials",0);t.Current.LaneMisses++;
  t.Current.LaneIn=42;t.Stage("laneBindAndEncode");Thread.SpinWait(10000);
  t.Current.LaneOut=45;t.Stage("laneMeshes");t.Current.Encoding+=100;
  t.Stage("laneMaterials",1);t.Current.LaneHits++;
  Need(Mod.Log.Rows.Count==1 && Mod.Log.Rows[0].Contains("lod=0;"),"Did not flush the completed level inline");
  if(!success)throw new InvalidOperationException("simulated pipeline failure");
 }
 catch(InvalidOperationException){}
 finally{t.Stage("dispose",-1);t.Finish(success);t.Finish(success);}
 var rows=Mod.Log.Rows.Where(x=>x.StartsWith("Assembly detail:")).ToArray();var total=Mod.Log.Rows.Single(x=>x.StartsWith("Assembly detail total:"));
 Need(rows.Length==2 && Mod.Log.Rows.Count==3,"Expected two LODs and one graph summary");
 Need(Math.Abs(Value(total,"totalMs")-Value(total,"stageSumMs"))<.001,"Exclusive total mismatch");
 Need(Value(total,"unaccountedMs")==0,"Unaccounted ticks");
 Need(Math.Abs(rows.Sum(x=>Value(x,"rowTotalMs"))-Value(total,"levelsMs"))<.004,"Row sum mismatch");
 Need(rows.Any(x=>x.Contains("lane=42/45;")&&x.Contains("laneHitsMisses=0/1;")),"Lost counts");
 Need(rows.Any(x=>x.Contains("laneHitsMisses=1/0;")&&x.Contains("lane=0/0;")),"Lost cache hit");
 Need(total.Contains("success="+success),"Wrong success");
 Need(total.Contains("processGc="),"Missing process collection counters");
 Console.WriteLine("PASS exclusive timings, LOD counts, cache counts, encoding subset, duplicate finish, fixed counters and "+(success?"success":"failure/finally"));
}
Mod.Log.Throw=true;
var throwing=new MovableAssemblyTiming("test", "Draw01");
throwing.Stage("laneMaterials",0);throwing.Stage("dispose",-1);throwing.Finish(false);
Console.WriteLine("PASS diagnostic sink cannot change construction outcome");
internal static class Mod {internal static readonly Sink Log=new();internal sealed class Sink {internal readonly List<string> Rows=new();internal bool Throw;internal void Info(string s){if(Throw)throw new Exception("sink");Rows.Add(s);}}}
