param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$out = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $repo 'work/source-dependency-20261116/admission' }
New-Item -ItemType Directory -Force -Path $out | Out-Null
# Compile the actual entrypoint prefixes, stopping immediately before generation.
# Native geometry is intentionally outside this managed admission test.
function Prefix($file, $start, $end) {
    $text = [IO.File]::ReadAllText((Join-Path $repo $file))
    $a = $text.IndexOf($start, [StringComparison]::Ordinal)
    $b = $text.IndexOf($end, $a, [StringComparison]::Ordinal)
    if ($a -lt 0 -or $b -lt 0) { throw "Admission boundary changed: $file" }
    return $text.Substring($a, $b - $a)
}
$create = Prefix 'src/BridgeBuilder/Systems/BridgeGenerationSystem.Management.cs' 'private void CreateRuntimeBridge(' '        var doubleDeck ='
$publication = Prefix 'src/BridgeBuilder/Systems/BridgeGenerationSystem.Composition.cs' '                onPublished?.Invoke(ready);' '            });'
$catalog = Prefix 'src/BridgeBuilder/Systems/BridgeGenerationSystem.cs' 'private void RefreshCatalogs()' '        RoadSelectionModel.PublishMessage(this, Describe(UiStringCatalog.Current));'
$preview = Prefix 'src/BridgeBuilder/Systems/BridgeGenerationSystem.Preview.cs' 'private void BuildPreview(' '            var work = new GenerationWork('
$movable = Prefix 'src/BridgeBuilder/Bridges/BridgeStyleDefinitions.cs' 'internal static bool IsMovable(' '    internal static string Family('
$rootGate = Prefix 'src/BridgeBuilder/Runtime/Rendering/BridgePreparedMaterials.cs' 'internal static bool TrySourceRoot(' '    private static readonly BridgePreparedDatabase'
$header = @'
using System;
using System.Collections.Generic;
using System.Linq;
static class Mod { public static Logger Log=new(); public class Logger { public void Error(Exception error,string text){} public void Warn(Exception error,string text){} public void Info(string text)=>throw new System.IO.IOException("timing log"); } }
static class ModHost { public static Mod.Logger Log => Mod.Log; }
class BridgeOptions {}
class BridgeRuntimeRequest { public bool LowerDeckOpposite, BuildAfterCreate; public string StyleId="", UpperDeckId="road", LowerDeckId="", PrefabName=""; }
class Style { public string Id=""; public bool IsInstalled; }
static class BridgeStyleCatalog {
 public static Style? Value; public static Style? Find(string id)=>Value;
 public static HashSet<string> Generated = new();
 public static void Rebuild(object prefabs,HashSet<string> generated)=>Generated=generated;
}
class RoadBuilderRoad {}
static class RoadBuilderCompatibility {
 public static bool Missing;
 public static RoadBuilderRoad[] FindRoads(object prefabs)=>Missing?throw new InvalidOperationException():new[]{new RoadBuilderRoad()};
}
static class DeckCatalog {
 public static int RoadCount;
 public static object Find(string id)=>new();
 public static void Rebuild(object prefabs,IReadOnlyList<RoadBuilderRoad> roads)=>RoadCount=roads.Count;
}
static class BridgeAssetCatalog { public record Entry(string PrefabName); public static Entry[] Load()=>new[]{new Entry("registered")}; }
static class BridgeAssetPack { public static void RefreshExisting(object p,object em,HashSet<string> generated){} }
static class RoadSelectionModel { public static void PublishMessage(object sender,string text)=>throw new Exception(text); }
class ExportReport { public void BeginCreation(string style,string upper,string lower,bool opposite,bool build){} public void Stage(string name){} public ExportReport(bool logIssues){} public void Failed(string label,Exception error){} public void Warning(string text){} }
class ExportStateStore {
 public static ExportStateStore Untracked()=>new();
 public static bool Locked;
 public static ExportStateStore Load()=>Locked?throw new System.IO.IOException("locked export state"):new();
 public string[] ExportNames()=>new[]{"exported"};
}
static class BridgeRuntimeRequests {
 public static string? Error; public static void Complete(string error)=>Error=error;
 public static int Released; public static void EndCreation(BridgeRuntimeRequest request)=>Released++;
}
'@
$test = @'
class SystemUnderTest {
 object _prefabSystem=new(), EntityManager=new();
 public void Refresh()=>RefreshCatalogs();
 public int Reads,Reached; public string? Error; public Action? Resume;
 void Finish(ExportReport report,object state,string operation,bool showMessage){}
 void PreviewFailure(int revision,Exception error,string message)=>FailPreview(revision,"PreviewFailed");
 void FailPreview(int revision,string key)=>Error=key;
 void FailCreation(ExportReport report,string stage,Exception error)=>Error=error.Message;
 void PrepareMaterialFiles(string id,Action ready,Action<Exception> failed,int? revision=null,Action? cancelled=null) {
   if(!BridgePreparedMaterials.TrySourceRoot(id,out _,out var error)){failed(new Exception(error));return;}
   Reads++;Resume=ready;
 }
 public void Run(bool preview,BridgeRuntimeRequest request){if(preview)BuildPreview(request,1);else CreateRuntimeBridge(request);}
 public void Publish(bool ready,Action<bool> onPublished) {
'@ + $publication + @'
 }
'@
$body = $header + "`nstatic class BridgeStyleDefinitions {`n" + $movable + "}`n" + @'
static class BridgePreparedMaterials {
 static string? _root="unused-test-root";
 public static object? RequestFiles;
 static bool SourceAvailable(string id)=>BridgeStyleCatalog.Find(id)?.IsInstalled==true;
'@ + $rootGate + "}`n" + $test + $catalog + "}`n" + $create + "Reached++; return false; }`n" + $preview + "Reached++; } catch(Exception error){Error=error.Message;} }`n}" + @'

class Program {
 static void Main(){int count=0;
 BridgeStyleCatalog.Value=new Style{Id="Draw01",IsInstalled=true};
 ExportStateStore.Locked=true;
 var blocked=new SystemUnderTest();blocked.Run(false,new BridgeRuntimeRequest{StyleId="Draw01"});
 if(BridgeRuntimeRequests.Released!=1)throw new Exception("Failed setup kept admission");
 foreach(bool ready in new[]{false,true}){
   int calls=0;
   blocked.Publish(ready,ok=>{if(ok!=ready)throw new Exception("Publication result changed");calls++;});
   if(calls!=1)throw new Exception("Timing log prevented or duplicated publication callback");
 }
 if(blocked.Reads!=0||blocked.Reached!=0||blocked.Error!="locked export state")throw new Exception("Creation admitted with unreadable export state");
 ExportStateStore.Locked=false;count++;
 foreach(bool locked in new[]{false,true})
 foreach(bool missing in new[]{false,true}){
   ExportStateStore.Locked=locked;RoadBuilderCompatibility.Missing=missing;
   DeckCatalog.RoadCount=-1;BridgeStyleCatalog.Generated.Clear();
   blocked.Refresh();
   if(DeckCatalog.RoadCount!=(missing?0:1)||!BridgeStyleCatalog.Generated.Contains("registered")||
      BridgeStyleCatalog.Generated.Contains("exported")==locked)throw new Exception("Catalogue dependency isolation");
   count++;
 }
 ExportStateStore.Locked=RoadBuilderCompatibility.Missing=false;
 foreach(bool preview in new[]{false,true})
 foreach(string style in new[]{"Suspension","GOViaduct","Nanpu","Lupu","Draw01","GoldenGate","GoldenGateDouble","ArtDecoViaduct","DIYArtDecoFourthStreet","DIYArtDecoOlympic","DIYTruss","DIYParisian","ArchedTruss","ArchedTrussHollow","ClarkStreet","SwingBridge"})
 foreach(bool available in new[]{false,true}) {
   BridgeStyleCatalog.Value=new Style{Id=style,IsInstalled=available};
   BridgePreparedMaterials.RequestFiles=null; BridgeRuntimeRequests.Error=null;
   int before=BridgeRuntimeRequests.Released;
   var system=new SystemUnderTest();system.Run(preview,new BridgeRuntimeRequest{StyleId=style});
   bool prepared=available&&BridgeStyleDefinitions.IsMovable(style);
   if(system.Reads!=(prepared?1:0)||system.Reached!=(available&&!prepared?1:0))throw new Exception("Admission "+style);
   if(!available&&system.Error==null&&BridgeRuntimeRequests.Error==null)throw new Exception("Missing failure");
   if(prepared){if(BridgeRuntimeRequests.Released!=before)throw new Exception("Released pending preparation");
     BridgeStyleCatalog.Value.IsInstalled=false;BridgePreparedMaterials.RequestFiles=new();system.Resume!();
     if(system.Reached!=0||system.Reads!=1)throw new Exception("Stale resumed request");}
   if(BridgeRuntimeRequests.Released!=before+(preview?0:1))throw new Exception("Creation admission was not released once");
   count++;
 }
 BridgeStyleCatalog.Value=null;BridgePreparedMaterials.RequestFiles=null;
 var saved=new SystemUnderTest();saved.Run(true,new BridgeRuntimeRequest{PrefabName="saved-owner"});
 if(saved.Reads!=0||saved.Reached!=1)throw new Exception("Saved preview incorrectly gated");
 Console.WriteLine($"PASS {count+1} production entrypoint admission cases; native geometry not exercised.");
 }
}
'@
Set-Content -LiteralPath (Join-Path $out 'Program.cs') -Value $body
Set-Content -LiteralPath (Join-Path $out 'Admission.csproj') -Value '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><Nullable>enable</Nullable></PropertyGroup></Project>'
dotnet run --project (Join-Path $out 'Admission.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Request admission tests failed' }
