param([Parameter(Mandatory)][string]$OutputDirectory, [string]$NuGetConfig)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force $out | Out-Null
$build = [IO.File]::ReadAllText((Join-Path $root 'src/BridgeBuilder/Runtime/Preview/BridgePreviewNetMesh.cs'))
$sampling = [IO.File]::ReadAllText((Join-Path $root 'src/BridgeBuilder/Bridges/Common/Movable/MovableNetworkContext.Surface.cs'))
if ($sampling -notmatch 'sampleOnly:\s*true' -or $sampling -match 'materialTemplateHash') {
    throw 'Sampling must use native mesh data independently of the preview shader and template ID.'
}
function Get-BindingBlock([string]$begin, [string]$end) {
    $first = $build.IndexOf($begin)
    $last = $build.IndexOf($end, $first)
    if ($first -lt 0 -or $last -lt 0) { throw 'Production binding boundary changed.' }
    return $build.Substring($first, $last - $first)
}
# Execute the real input and output slot loops. Native generation is represented
# by an explicitly reordered material buffer, with one omitted source submesh.
$inputs = Get-BindingBlock 'for (var pieceIndex = 0;' 'var buffer = manager.GetBuffer<NetCompositionPiece>'
$bufferStart = 'var materialBuffer = manager.GetBuffer<MeshMaterial>(target);'
$draw = (Get-BindingBlock $bufferStart 'mesh = new Mesh { name = "tmp_native_bridge_edge"').Substring($bufferStart.Length)
$output = Get-BindingBlock 'if (mesh.vertexCount != 0' 'finally'
$program = @'
record Mesh(int subMeshCount, int vertexCount = 3);
record Material(string Name);
record SurfaceAsset(int materialTemplateHash);
record Prefab(Mesh[] Meshes, SurfaceAsset[] surfaceAssets, Material[] Materials);
record Piece(Prefab Prefab) { public Part Composition => new(); }
class Part { public int m_Piece; }
class Resources {
    public bool Sampling;
    public int DrawCalls;
    public Mesh[] Meshes(Prefab prefab) => prefab.Meshes;
    public Material[] Materials(Prefab prefab, bool network) {
        if (Sampling || !network) throw new Exception("Unexpected preview shader access");
        DrawCalls++; return prefab.Materials;
    }
}
static class BridgeLodSources { public static Prefab SelectNative(Prefab prefab,int lod) => prefab; }
class Manager { public List<int> Starts = new(); public int CreateEntity() => Starts.Count; }
record Slot(int m_MaterialIndex);
class Test {
    static bool Visible(Part piece)=>true;
    static void Cache(Mesh mesh,int entity,Manager manager,int first)=>manager.Starts.Add(first);
    static bool Bind(Piece[] pieces, Resources resources, Manager manager, Slot[] materialBuffer,
        List<SurfaceAsset>? resolvedSurfaces, out Material[] materials) {
        bool sampleOnly=resources.Sampling; int lod=0;
        materials=[];
        var input=new List<Part>(); var sources=new List<int>(); var sourceMaterials=new List<Material>();
        var sourceSurfaces=new List<SurfaceAsset>(); var origins=new List<(int,int,int)>();
        object? resolvedFaces=null; var mesh=new Mesh(materialBuffer.Length);
        {
'@ + $inputs + $draw + $output + @'
    }
    static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }
    static void Main() {
        var slots=new[]{new SurfaceAsset(17),new SurfaceAsset(9000),new SurfaceAsset(33),new SurfaceAsset(9012)};
        var first=new Prefab([new(2),new(1)],slots[..3],[]);
        var last=new Prefab([new(1)],slots[3..],[]);
        Slot[] order=[new(3),new(1),new(0)];
        var sample=new Resources{Sampling=true}; var manager=new Manager(); var resolved=new List<SurfaceAsset>();
        Check(Bind([new(first),new(last)],sample,manager,order,resolved,out var empty)
            && empty.Length==0 && sample.DrawCalls==0 && manager.Starts.SequenceEqual([0,2,3])
            && resolved.SequenceEqual([slots[3],slots[1],slots[0]]),"sample lost original slots");
        Check(!Bind([new(first with {surfaceAssets=slots[..2]})],sample,new(),[new(0)],new(),out _)
            && !Bind([new(first)],sample,new(),[new(-1)],new(),out _),"missing input or invalid generated binding");
        var preview=new Resources();
        Check(!Bind([new(first)],preview,new(),[new(0)],null,out _),"preview must require a shader");
        var a=first with {Materials=[new("a"),new("b"),new("c")]};
        var b=last with {Materials=[new("d")]};
        Check(Bind([new(a),new(b)],preview,new(),order,null,out var materials) && preview.DrawCalls==3
            && materials.Select(m=>m.Name).SequenceEqual(["d","b","a"]),"native preview material order changed");
        Console.WriteLine("PASS extracted sampling and drawing loops, multi-mesh offsets, missing shaders and invalid slots.");
    }
}
'@
$project = Join-Path $out 'Sampling.csproj'
[IO.File]::WriteAllText((Join-Path $out 'Program.cs'), $program)
[IO.File]::WriteAllText($project, '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>')
$restore = @('restore', $project)
if ($NuGetConfig) { $restore += @('--configfile', $NuGetConfig) }
dotnet @restore
if ($LASTEXITCODE -ne 0) { throw 'Sampling restore failed.' }
dotnet run --project $project --no-restore -c Release
if ($LASTEXITCODE -ne 0) { throw 'Sampling regression failed.' }
