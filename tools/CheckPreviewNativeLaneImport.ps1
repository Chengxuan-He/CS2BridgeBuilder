param([Parameter(Mandatory)][string]$OutputDirectory, [string]$NuGetConfig)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$out = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force $out | Out-Null
function Block($file, $start, $end) {
    $s = [IO.File]::ReadAllText((Join-Path $repo $file))
    $a = $s.IndexOf($start); $b = $s.IndexOf($end, $a)
    if ($a -lt 0 -or $b -lt 0) { throw 'Production extraction boundary changed' }
    $s.Substring($a, $b - $a)
}
$course = Block 'src/BridgeBuilder/Runtime/Preview/BridgePreviewObjectCourse.cs' '            if (registry.TryGetEntity(entry.Prefab' '            else'
$lanes = Block 'src/BridgeBuilder/Runtime/Preview/BridgePreviewLanes.cs' '                if (_prefabs.TryGetEntity(entry.Prefab' '                else if'
$program = @'
using System; using System.Collections.Generic; using BridgeBuilder.Bridges; using Unity.Entities; using Game.Prefabs;
class Prefab {public string name="test piece";} // Authoring lane lookup deliberately unavailable.
class Registry { public Dictionary<Prefab,Entity> Values=new(); public bool TryGetEntity(Prefab p,out Entity e)=>Values.TryGetValue(p,out e); }
class Piece {public Prefab Prefab=new();public Entity m_Piece;public float offset;}
enum Allocator {Temp}
class Snapshot<T>:List<T>,IDisposable {public Snapshot(IEnumerable<T> x):base(x){}public void Dispose(){}}
class Buffer<T>:List<T> {public int Length=>Count;public Snapshot<T> ToNativeArray(Allocator a)=>new(this);}
class Imports(EntityManager source) {
 public Entity Import(Entity e)=>new(e.Id+1000);
 public Entity ImportLane(Entity e,string piece){NetworkLaneInputs.RequireLane(source,e,piece);return Import(e);}
}
class Test {
 public Registry registry=new();public EntityManager _source=new();public Imports _imports;
 public Test(){_imports=new Imports(_source);}
 Registry _prefabs=>registry;Imports imports=>_imports;
 public List<Piece> Course(Piece[] pieces){var input=new List<Piece>();foreach(var entry in pieces){var piece=new Piece{offset=entry.offset};
'@ + $course + @'
 throw new Exception("unregistered fixture");}return input;}
 public List<NetPieceLane> Lanes(Piece entry){var lanes=new List<NetPieceLane>();
'@ + $lanes + @'
 return lanes;}
}
class Program {static void Check(bool ok,string text){if(!ok)throw new Exception(text);}static void Main(){int cases=0;
 foreach(int count in new[]{0,1,2,5})foreach(float offset in new[]{-1.5f,1.5f}) {
 var t=new Test();var e=new Entity(52518);var p=new Piece{offset=offset};t.registry.Values[p.Prefab]=e;
 t._source.Add(e,new NetPieceData());
 var buffer=count==0?new Buffer<NetPieceLane>():t._source.Buffer<NetPieceLane>(e);
 for(int i=0;i<count;i++){var lane=new Entity(100+i);t._source.Add(lane,new NetLaneData());
 buffer.Add(new NetPieceLane{m_Lane=lane,m_Position=i+.25f,m_ExtraFlags=(LaneFlags)(i%2)});}
 var course=t.Course(new[]{p});Check(course.Count==1&&course[0].m_Piece.Id==53518&&course[0].offset==offset,"course identity/placement");
 var lanes=t.Lanes(p);Check(lanes.Count==count&&buffer.Count==count,"lane preservation");
 for(int i=0;i<count;i++)Check(lanes[i].m_Lane.Id==1100+i&&lanes[i].m_Position==buffer[i].m_Position&&lanes[i].m_ExtraFlags==buffer[i].m_ExtraFlags&&buffer[i].m_Lane.Id==100+i,"lane remap/fields/source isolation");
 cases++;}
 Console.WriteLine($"PASS {cases} extracted production registered-piece cases: missing authoring lookup, zero/native multiple lanes, both offsets, native identity remap and source isolation. Managed API fakes; not live native acceptance.");
 NativeLaneFixtures.Run();
}}
'@
[IO.File]::WriteAllText((Join-Path $out 'Program.cs'), $program)
[IO.File]::Copy((Join-Path $repo 'src/BridgeBuilder/Bridges/Common/Movable/NetworkLaneInputs.cs'), (Join-Path $out 'NetworkLaneInputs.cs'), $true)
[IO.File]::Copy((Join-Path $repo 'tools/PreviewNativeLaneCheck/NativeLaneFixtures.cs'), (Join-Path $out 'NativeLaneFixtures.cs'), $true)
[IO.File]::WriteAllText((Join-Path $out 'Check.csproj'), '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><NoWarn>0649</NoWarn></PropertyGroup></Project>')
$restore = @('restore', (Join-Path $out 'Check.csproj'))
if ($NuGetConfig) { $restore += @('--configfile', $NuGetConfig) }
dotnet @restore
if ($LASTEXITCODE -ne 0) { throw 'Native lane test restore failed' }
dotnet run --project (Join-Path $out 'Check.csproj') --no-restore -c Release
if ($LASTEXITCODE -ne 0) { throw 'Native lane import regression failed' }
