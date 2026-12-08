param([string]$OutputDirectory)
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
using System; using System.Collections.Generic;
record struct Entity(int Id);
class Prefab { } // Authoring lane lookup deliberately unavailable in this fixture.
class Registry { public Dictionary<Prefab,Entity> Values=new(); public bool TryGetEntity(Prefab p,out Entity e)=>Values.TryGetValue(p,out e); }
class Piece {public Prefab Prefab=new();public Entity m_Piece;public float offset;}
struct NetPieceLane {public Entity m_Lane;public float m_Position;public int m_ExtraFlags;}
enum Allocator {Temp}
class Snapshot<T>:List<T>,IDisposable {public Snapshot(IEnumerable<T> x):base(x){}public void Dispose(){}}
class Buffer<T>:List<T> {public Snapshot<T> ToNativeArray(Allocator a)=>new(this);}
class Source {public Dictionary<Entity,Buffer<NetPieceLane>> Buffers=new();public bool HasBuffer<T>(Entity e)=>Buffers.ContainsKey(e);public Buffer<NetPieceLane> GetBuffer<T>(Entity e,bool ro)=>Buffers[e];}
class Imports {public List<Entity> Calls=new();public Entity Import(Entity e){Calls.Add(e);return new(e.Id+1000);}}
class Test {
 public Registry registry=new();public Source _source=new();public Imports _imports=new();
 Registry _prefabs=>registry;Entity Import(Entity e)=>_imports.Import(e);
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
 var buffer=new Buffer<NetPieceLane>();if(count!=0)t._source.Buffers[e]=buffer;
 for(int i=0;i<count;i++)buffer.Add(new NetPieceLane{m_Lane=new Entity(100+i),m_Position=i+.25f,m_ExtraFlags=i%2});
 var course=t.Course(new[]{p});Check(course.Count==1&&course[0].m_Piece.Id==53518&&course[0].offset==offset,"course identity/placement");
 var lanes=t.Lanes(p);Check(lanes.Count==count&&buffer.Count==count,"lane preservation");
 for(int i=0;i<count;i++)Check(lanes[i].m_Lane.Id==1100+i&&lanes[i].m_Position==buffer[i].m_Position&&lanes[i].m_ExtraFlags==buffer[i].m_ExtraFlags&&buffer[i].m_Lane.Id==100+i,"lane remap/fields/source isolation");
 cases++;}
 Console.WriteLine($"PASS {cases} extracted production registered-piece cases: missing authoring lookup, zero/native multiple lanes, both offsets, native identity remap and source isolation. Managed API fakes; not live native acceptance.");
}}
'@
[IO.File]::WriteAllText((Join-Path $out 'Program.cs'), $program)
[IO.File]::WriteAllText((Join-Path $out 'Check.csproj'), '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><NoWarn>0649</NoWarn></PropertyGroup></Project>')
dotnet run --project (Join-Path $out 'Check.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Native lane import regression failed' }
