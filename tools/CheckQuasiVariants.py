"""Exercise actual variant factories and selection using the existing managed API doubles."""
import json
from pathlib import Path
import subprocess
import tempfile

repo = Path(__file__).resolve().parents[1]
root = repo / "src/BridgeBuilder"
work = repo / "work"
work.mkdir(exist_ok=True)

with tempfile.TemporaryDirectory(prefix="quasi-variants-", dir=work) as folder_path:
    base=Path(folder_path)/'check'
    base.mkdir()
    out=lambda f,t:(base/f).write_text(t,encoding='utf8')
    test=repo/'tools/RecordedVariantCheck'
    out('Check.csproj',(test/'RecordedVariantCheck.csproj').read_text().replace('../../src','../../../src').replace('</Project>','<Import Project="../../../tools/Directory.Build.targets" /></Project>'))
    out('Fakes.cs',(test/'Fakes.cs').read_text().replace('internal bool IsAvailable = true;', '''internal static BridgePrototypeSource RecordedBaseGame = new() { Key = "base" };
            internal static BridgePrototypeSource RecordedPorts = new();
            internal bool IsAvailable = true;'''))
    folder=root/'Bridges'
    code='using BridgeBuilder.Bridges;\nusing Game.Prefabs;\nnamespace BridgeBuilder.Bridges;\n'
    prog='using BridgeBuilder.Bridges;\nusing Game.Prefabs;\nusing var scope = GenerationParameters.Begin();\n'
    # Frozen comparison set from the native network inventory, independent of generator declarations.
    rows=[
        {'name': 'LeisurePier01Large01', 'domain': 'pier', 'contentPrerequisite': 'Game'},
        {'name': 'LeisurePier01Medium01', 'domain': 'pier', 'contentPrerequisite': 'Game'},
        {'name': 'LeisurePier01Small01', 'domain': 'pier', 'contentPrerequisite': 'Game'},
        {'name': 'QuayLarge01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuayMedium01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmall01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmall02', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWide01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWide02', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWithBikeLanes01', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'QuaySmallWithBikeLanes02', 'domain': 'quay', 'contentPrerequisite': 'Game'},
        {'name': 'Ferry Pier', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'Fishing Pier', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier02Large01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier02Medium01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier02Small01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier03Large01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier03Medium01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier03Small01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier04Large01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier04Medium01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'LeisurePier04Small01', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'Oil Pier', 'domain': 'pier', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'HarborQuay01', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayLarge02', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayLarge03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayMedium02', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuayMedium03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuaySmall03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'QuaySmallWide03', 'domain': 'quay', 'contentPrerequisite': 'BridgesAndPorts'},
        {'name': 'Hydroelectric_Power_Plant_01 Dam', 'domain': 'dam', 'contentPrerequisite': 'Game'}
    ]
    for id in ['Quay','Pier','Dam']:
        s=(folder/'Types'/id/(id+'BridgeGenerator.cs')).read_text('utf8')
        if id == 'Pier':
            assert s.count('target.m_Sections =') == 1 and 'target.m_NodeStates' not in s
            assert 'bridge.m_BuildStyle = BridgeBuildStyle.Elevated;' in s
            prepare=s[s.index('protected override float? PrepareRecordedDeck'):s.index('protected override async Task ConstructRecordedAsync')]
            assert prepare.index('RemoveDeckRailings(')<prepare.index('target.m_Sections = WithNativeSides')<prepare.index('return variant.StructureWidth;')
            assert 'return null' not in prepare and 'Layer(side,' not in s
            assert 'StructuralNetwork' not in s
            assert 'piece.Remove<MatchPieceVertices>();' in s
            code+='''internal record struct float3(float x,float y,float z);
internal class NetSectionPrefab {}
internal enum NetPieceRequirements { DeadEnd, AbruptEnd }
internal enum NetPieceLayerMask { Surface=1, Bottom=2 }
internal class NetSectionInfo {
    internal NetSectionPrefab m_Section = null!;
    internal bool m_Invert, m_Median;
    internal NetPieceLayerMask m_HiddenLayers;
    internal float3 m_Offset;
    internal NetPieceRequirements[] m_RequireAll = [], m_RequireAny = [], m_RequireNone = [];
}
'''
            prog+='''var road = new[] { new NetSectionInfo {m_HiddenLayers=NetPieceLayerMask.Surface,m_RequireNone=[NetPieceRequirements.AbruptEnd]}, new NetSectionInfo(), new NetSectionInfo() };
var side = new NetSectionPrefab();
var wrapped = PierBridgeGenerator.WithNativeSides(road,side,-0.2f);
if(road.Any(s=>(s.m_HiddenLayers & NetPieceLayerMask.Bottom)==0) || (road[0].m_HiddenLayers & NetPieceLayerMask.Surface)==0 ||
   wrapped.Length!=5 || !wrapped.Skip(1).Take(3).SequenceEqual(road) ||
   !wrapped[0].m_Invert || wrapped[4].m_Invert || wrapped[0]==wrapped[4] ||
   new[]{wrapped[0],wrapped[4]}.Any(e=>e.m_Offset.y!=-0.2f || e.m_Section!=side || e.m_RequireAll.Length!=0 ||
      e.m_RequireAny.Length!=0 || !e.m_RequireNone.SequenceEqual(new[]{NetPieceRequirements.DeadEnd})))
    throw new Exception("native pier side layout");
if(wrapped.Any(s=>s.m_RequireNone.Count(r=>r==NetPieceRequirements.DeadEnd)!=1) ||
   !wrapped[1].m_RequireNone.Contains(NetPieceRequirements.AbruptEnd))
    throw new Exception("pier head overlaps road cap or lost original restriction");
'''
            # Exercise the actual overhead placement branch, including dead-end copies.
            placement=s[s.index('        void Place(NetSectionPrefab layer'):s.index('        var suffix = variant.Name')]
            layout=s[s.index('        Place(walkway, -centre'):s.index('        if (variant.Name == "Oil Pier")',s.index('        Place(walkway, -centre'))]
            code+='''internal static class FerryLayout {
    internal static void Check(BridgeStyleVariant variant, float centre) {
        var surface=-0.2f;
        var sections=new List<NetSectionInfo>();
        var walkway=new NetSectionPrefab();
        var service=new NetSectionPrefab();
''' + placement + layout + '''
        var run=sections.Where(s=>s.m_RequireNone.Contains(NetPieceRequirements.DeadEnd)).ToArray();
        if(variant.Name!="Ferry Pier") {
            if(run.Length!=2 || run[1].m_Offset.x!=centre || run[1].m_Median)
                throw new Exception("non-ferry service placement");
            return;
        }
        if(run.Length!=3 || sections.Count!=6 || run[0].m_Section!=walkway ||
            run[2].m_Section!=walkway || run[1].m_Section!=service ||
            !run[0].m_Invert || run[2].m_Invert || run[1].m_Invert ||
            run[0].m_Offset.x!=-centre || run[2].m_Offset.x!=centre ||
            run[1].m_Offset.x!=0 || !run[1].m_Median || run.Count(s=>s.m_Median)!=1 ||
            run.Any(s=>s.m_Offset.y!=surface || s.m_HiddenLayers!=NetPieceLayerMask.Surface) ||
            sections.Count(s=>s.m_RequireAll.Contains(NetPieceRequirements.DeadEnd) &&
                (int)s.m_HiddenLayers==-1)!=3)
            throw new Exception("ferry mirrored walks and centred seating");
    }
}
'''
            assert 'piece.m_Width = 0f;' in s and 'piece.m_WidthOffset = 0f;' in s
            assert 'target.AddOrGetComponent<OverheadNetSections>()' in s
            assert 'm_HiddenLayers = end ? (NetPieceLayerMask)(-1)' in s
            assert 'Place(pipes, -centre, true);' in s and 'Place(pipes, centre, true);' in s
        variant=s[s.index('    internal static IEnumerable<BridgeStyleVariant> Variants'):]
        variant=variant[:variant.index('\n    }')+6]
        if id in ('Pier','Quay'):
            variant=s[s.index('    internal static string Prototype'):s.index('    internal static IEnumerable<BridgeStyleVariant> Variants')]+variant
        if id=='Pier':
            variant+=s[s.index('    internal static NetSectionInfo[] WithNativeSides'):s.index('    // Keep both banks equal')]
        props='\n'.join(l for l in s.splitlines() if 'private static HardcodedNumbers' in l)
        code+=f'internal static class {id}BridgeGenerator {{\n{props}\n{variant}\n}}\n'
        if 'internal static class Numeric_' in s:
            code+=s[s.index('internal static class Numeric_'):]
        for dlc in [False,True]:
            expected=[r['name'] for r in rows if r['domain']==id.lower() and (dlc or r['contentPrerequisite']=='Game')]
            prog+='Check("'+id+'",'+id+'BridgeGenerator.Variants('+str(dlc).lower()+'),new string[]{'+','.join(map(json.dumps,expected))+'});\n'
    # Run the real policy and piece conditions with the native elevated side slot.
    defs=(folder/'BridgeStyleDefinitions.cs').read_text('utf8')
    factory=(folder/'Common/Geometry/TowerFactory.Sections.cs').read_text('utf8')
    def fragment(src,start,end):
        return src[src.index(start):src.index(end,src.index(start))]
    out('Corner.cs','''using System;
using System.Linq;
static class Corner {
    internal enum NetPieceRequirements { Edge, Node, Elevated, DeadEnd, LowTransition, HighTransition }
    internal class NetPieceInfo {
        public object m_Piece=new();
        public int m_Offset;
        public NetPieceRequirements[]? m_RequireAll, m_RequireAny, m_RequireNone;
    }
''' + fragment(defs,'internal enum RoadRailingPolicy','\n}\n') + '\n}\n' +
        fragment(defs,'    internal static RoadRailingPolicy RoadRailingsOf','    };') + '    };\n' +
        fragment(factory,'    private static NetPieceRequirements[] With(', '    // Keep the shared source intact. The caller reuses') + '''
    internal static void Run() {
        var raw=new NetPieceInfo {m_RequireAll=[NetPieceRequirements.Elevated], m_RequireAny=[],
            m_RequireNone=[NetPieceRequirements.LowTransition, NetPieceRequirements.HighTransition]};
        bool Active(NetPieceInfo p,params NetPieceRequirements[] flags) =>
            p.m_RequireAll!.All(flags.Contains) && !p.m_RequireNone!.Any(flags.Contains)
            && (p.m_RequireAny!.Length==0 || p.m_RequireAny.Any(flags.Contains));
        var elevated=NetPieceRequirements.Elevated;
        var node=NetPieceRequirements.Node;

        if(!OnTheElevatedRun(raw) || OnTheElevatedRun(new NetPieceInfo {
            m_RequireAll=[elevated,NetPieceRequirements.HighTransition]}))throw new Exception("transition");
        foreach(var id in new[]{"Pier","LeisurePier02","LeisurePier03","LeisurePier04","FerryPier","FishingPier","OilPier"}) {
            var rail=RestrictRailing(raw,RoadRailingsOf(id));
            if(rail!=null)throw new Exception("road railing retained at pier head "+id);
        }
        if(!Active(raw,elevated,node) || !Active(RestrictRailing(raw,RoadRailingsOf("TrussArch01"))!,elevated,node))
            throw new Exception("source or unrelated bridge changed");
        Console.WriteLine("PASS pier railings at bends, spans, transitions and terminals");
    }
}''')
    prog+='Corner.Run();\n'
    # Exercise the same two placements as the game. The extension registers on
    # its own host, even when two generated dams use the same original pair.
    dam=(folder/'Types/Dam/DamBridgeGenerator.cs').read_text('utf8')
    binding=dam[dam.index('    private static void BindPlant'):dam.index('    protected override async Task ConstructRecordedAsync')]
    out('Plant.cs','''
using Game.Prefabs;
static class Plant {
    enum NetObjectPlacement { CourseStart, CourseEnd }
    class NetSubObjectInfo {
        public NetObjectPlacement m_Placement;
        public Object m_Object = null!;
    }
    class Object : PrefabBase {
        public void Remove<T>() => Components.Remove(typeof(T));
        public Object Clone(string id) {
            Object copy = this is BuildingPrefab ? new BuildingPrefab() : new BuildingExtensionPrefab();
            copy.name=id;
            if(GetComponent<UIObject>() is {} ui) copy.Components[typeof(UIObject)]=ui;
            if(GetComponent<ServiceUpgrade>() is {} u)
                copy.Components[typeof(ServiceUpgrade)] = new ServiceUpgrade { m_Buildings=u.m_Buildings };
            return copy;
        }
    }
    class BuildingPrefab : Object { }
    class BuildingExtensionPrefab : Object { }
    class UIObject { }
    class ServiceUpgrade {
        public bool active=true;
        public BuildingPrefab[] m_Buildings = null!;
    }
'''+binding+'''
    internal static void Check() {
        var plant=new BuildingPrefab { name="HydroelectricPowerPlant01" };
        var end=new BuildingExtensionPrefab { name="HydroelectricPowerPlant01_End" };
        var upgrade=new ServiceUpgrade { m_Buildings=new[]{plant} };
        end.Components[typeof(ServiceUpgrade)]=upgrade;
        var icon=new UIObject();

        var saved=new HashSet<PrefabBase>();
        foreach(var name in new[]{"a_PowerPlant","b_PowerPlant","plain_PowerPlant"}) {
            if(name=="plain_PowerPlant") end.Remove<UIObject>();
            else end.Components[typeof(UIObject)]=icon;
            var originalIcon=end.GetComponent<UIObject>();
            var startSlot=new NetSubObjectInfo {m_Object=plant};
            var endSlot=new NetSubObjectInfo {m_Object=end,m_Placement=NetObjectPlacement.CourseEnd};
            var created=new List<PrefabBase>();
            BindPlant(new[]{endSlot,startSlot},name,created);
            if(created.Count!=2 || !created.Contains(startSlot.m_Object) || !created.Contains(endSlot.m_Object)
                || startSlot.m_Object.name!=name || endSlot.m_Object.name!=name+"_End"
                || !saved.Add(startSlot.m_Object) || !saved.Add(endSlot.m_Object)
                || endSlot.m_Object.GetComponent<ServiceUpgrade>()!.m_Buildings.Single()!=startSlot.m_Object
                || endSlot.m_Object.GetComponent<UIObject>()!=null || end.GetComponent<UIObject>()!=originalIcon
                || upgrade.m_Buildings.Single()!=plant) throw new Exception("broken dam pair");
        }
        Console.WriteLine("PASS independent dam pairs, hidden endpoint, original host and icon preserved");
    }
}
''')
    prog+='Plant.Check();'
    banks=(folder/'Types/Dam/DamBridgeGenerator.Banks.cs').read_text('utf8')
    sides=banks[banks.index('    private static void RestrictTerrainSides'):banks.index('    // Both anchors')]
    out('SectionNames.cs',(folder/'SectionNames.cs').read_text('utf8'))
    out('DamSides.cs','''
using BridgeBuilder.Bridges;
static class DamSides {
    enum State { Intersection, DeadEnd, Front, Spillway, Back, Edge }
    record Section(string name);
    class NetSectionInfo(string name) {
        public Section m_Section=new(name);
        public State[] m_RequireAny=Array.Empty<State>();
    }
'''+sides+'''
    internal static void Check() {
        var left=new NetSectionInfo("Highway Side 0");
        var right=new NetSectionInfo("Road Side 0");
        var lane=new NetSectionInfo("Highway Drive Section 4 - Transport Option");
        var shoulder=new NetSectionInfo("Highway Shoulder 2");
        RestrictTerrainSides(new[]{left,shoulder,lane,right});
        var expected=new[]{State.Intersection,State.DeadEnd,State.Front};
        if(!left.m_RequireAny.SequenceEqual(expected)||!right.m_RequireAny.SequenceEqual(expected)
            ||lane.m_RequireAny.Length!=0||shoulder.m_RequireAny.Length!=0)
            throw new Exception("invalid dam terrain sides");
        Console.WriteLine("PASS dam sides restricted to native states, shoulder and lane unchanged");
    }
}
''')
    prog+='DamSides.Check();'
    # Exercise the production default-length and shoreline branches without a game world.
    scene=(root/'Runtime/Preview/BridgePreviewScene.cs').read_text('utf8')
    length=scene[scene.index('        var nominalLength ='):scene.index('        // A waterway mechanism')]
    wall=scene[scene.index('        if (bridge.m_BuildStyle == BridgeBuildStyle.Quay)'):scene.index('        var spans =')]
    single=scene[scene.index('        if (spans.Count == 0)'):scene.index('        using var composition =')]
    definitions=(folder/'BridgeStyleDefinitions.cs').read_text('utf8')
    families=definitions[definitions.index('    internal static bool IsQuasi('):definitions.index('    internal static bool CanList(')]
    out('Preview.cs','''
static class BridgeStyleDefinitions {
'''+families+'''
}
namespace Unity.Entities {
    static class World { public static readonly MockWorld DefaultGameObjectInjectionWorld=new(); }
    class MockWorld {
        public MockWorld EntityManager => this;
        public MockWorld GetExistingSystemManaged<T>()=>this;
        public int GetEntity(int entity)=>entity;
        public Geometry GetComponentData<T>(int id)=>new(new(id));
    }
}
record Geometry(EdgeRange m_EdgeLengthRange);
record EdgeRange(float max);
class PrefabSystem {}
class NetGeometryData {}
enum BridgeBuildStyle { Quay, Elevated }
record Network(float m_SegmentLength,BridgeBuildStyle m_BuildStyle);
record Road(int SourceEntity);
record Session(int Root, Road? Source, string StyleId="") { public Road? RoadContext(int root)=>Source; }
struct CompositionFlags { public enum Side { Flat, Raised } public Side m_Left, m_Right; }
record Span(float Start, float Length,int Index,CompositionFlags Flags);
static class Preview {
    static Span Build(Network bridge,Session session) {
    '''+length+'''
        var baseFlags=new CompositionFlags();
    '''+wall+'''
        var spans=new List<Span>();
    '''+single+'''
        return spans.Single();
    }
    internal static void Check() {
        foreach(var id in new[]{"Pier","LeisurePier02","LeisurePier03","LeisurePier04","FerryPier","FishingPier","OilPier"}) {
            bool service=id is "FerryPier" or "FishingPier" or "OilPier";
            float original=service ? 10000 : 0;
            var pier=new Network(original,BridgeBuildStyle.Elevated);
            var creation=Build(pier,new Session(0,new Road(200),id));
            var management=Build(pier,new Session(120,null,id));
            if(creation.Length!=60 || management.Length!=60 || pier.m_SegmentLength!=original)
                throw new Exception("pier display span "+id);
        }
        var other=new Network(10000,BridgeBuildStyle.Elevated);
        if(Build(other,new Session(0,null,"Dam")).Length!=10000)throw new Exception("non-pier affected");
        Console.WriteLine("PASS seven pier styles, new and saved 60 m previews, unchanged placement lengths");
        var quay=new Network(0,BridgeBuildStyle.Quay);
        var fresh=Build(quay,new Session(0,new Road(200),"Quay"));
        var saved=Build(quay,new Session(120,null));
        var regular=Build(new Network(48,BridgeBuildStyle.Elevated),new Session(200,null));
        if(fresh.Length!=200||saved.Length!=120||regular.Length!=48||quay.m_SegmentLength!=0||
            fresh.Flags.m_Left!=CompositionFlags.Side.Raised||saved.Flags.m_Left!=CompositionFlags.Side.Raised||
            fresh.Flags.m_Right!=CompositionFlags.Side.Raised||saved.Flags.m_Right!=CompositionFlags.Side.Raised||
            regular.Flags.m_Left!=CompositionFlags.Side.Flat||
            regular.Flags.m_Right!=CompositionFlags.Side.Flat)throw new Exception("invalid preview span or shoreline");
        try { Build(quay,new Session(0,null));throw new Exception("degenerate span"); }
        catch(InvalidOperationException) {}
        Console.WriteLine("PASS new and saved quay preview lengths, both raised sides, zero rejection and fixed span");
    }
}
''')
    prog+='Preview.Check();'
    out('Variants.cs',code)
    out('Program.cs',prog+'''void Check(string id,IEnumerable<BridgeStyleVariant> data,string[] expected) {
     var all=data.ToArray();
     if(!all.Select(v=>v.Name).Order().SequenceEqual(expected.Order()))throw new Exception(id+" inventory");
     var groups=all.Where(v=>v.Name!="HarborQuay01").GroupBy(v=>id=="Pier"?PierBridgeGenerator.Prototype(v.Name)
       :id=="Quay"?QuayBridgeGenerator.Prototype(v.Name):id).ToArray();
     if(groups.Length!=(id=="Quay" ? (expected.Length==8 ? 2 : 3) : id=="Pier" && expected.Length>3?7:1))throw new Exception("card count");
     foreach(var group in groups) {
       var style=new BridgeStyle(group.Key,group.Key,()=>group.Key);
       foreach(var v in group) style.Add(v);
       style.BindSources(Array.Empty<PrefabBase>());
       if(style.Variants.Count!=group.Count()||!style.IsInstalled)throw new Exception("source binding "+group.Key);
       foreach(var v in group) {
         var selected=style.Select(v.RoadWidth,v.IsRoad).Variant!;
         if(selected.RoadWidth!=v.RoadWidth||selected.IsRoad!=v.IsRoad||!selected.IsRecorded||selected.IsDoubleDeck||
             !group.Contains(selected)||style.Select(12,true,true).Variant!=null)throw new Exception(v.Name);
         if(id=="Quay" && !v.Name.EndsWith(group.Key switch { "Quay"=>"01","QuayShallow"=>"02","QuayDeep"=>"03",_=>"invalid" }))
           throw new Exception("wrong quay pattern "+v.Name);
         if(id=="Pier") {
           var service=group.Key is "FerryPier" or "FishingPier" or "OilPier";
           var band=v.Name switch { "Oil Pier"=>11f, "Ferry Pier"=>9.8f, "Fishing Pier"=>10f, _=>v.StructureWidth };
           if(Math.Abs(v.StructureWidth-band)>0.00001)throw new Exception("native width "+v.Name);
           foreach(float width in new[]{band, 2f, 6f, 8f, 16f, 22.5f, 24f, 32f, 48f}) {
             var retained=width==22.5f ? 1f : 0f;
             var edgeWidth=(band-v.RoadWidth)/2;
             var packedWidth=width+retained+2*edgeWidth;
             var bottom=PierBridgeGenerator.BottomSource(v.Name);
             if((bottom==null)!=(group.Key=="LeisurePier04") ||
                (bottom!=null && bottom.StartsWith("LeisurePier01")!=(group.Key is "Pier" or "FishingPier")))
                 throw new Exception("wrong bottom "+v.Name);
             var (pairs,strip)=PierBridgeGenerator.BottomLayout(v,packedWidth);
             if(pairs<1 || Math.Abs(2*pairs*strip-width-retained)>0.00001)
                 throw new Exception("bottom width "+v.Name);
             foreach(float extent in new[]{1.8413391f,4.2408447f,1.2999878f,5f,5.121338f}) {
               var shift=PierBridgeGenerator.SupportShift(packedWidth,extent);
               if(Math.Abs(2*(extent+shift)-packedWidth)>0.00001)throw new Exception("pier support shift "+v.Name);
             }
             var span=service ? Math.Max(packedWidth,band) : packedWidth;
             var shiftX=PierBridgeGenerator.StructureShift(v,packedWidth,service);
             if(Math.Abs(band+2*shiftX-span)>0.00001)throw new Exception("service fitting "+v.Name);
             var centre=PierBridgeGenerator.ServiceCentre(v,shiftX);
             if(service) {
               FerryLayout.Check(v,centre);
               if(Math.Abs(centre+1.5f+edgeWidth-span/2)>0.00001)throw new Exception("service centre "+v.Name);
             }
             var headShift=PierBridgeGenerator.StructureShift(v,packedWidth,v.Name=="Oil Pier");
             var headSpan=v.Name=="Oil Pier" ? span : packedWidth;
             if(Math.Abs(band/2+headShift-headSpan/2)>0.00001 ||
                Math.Abs(v.RoadWidth/2+headShift-(headSpan/2-edgeWidth))>0.00001)
               throw new Exception("head and side seam "+v.Name);
             if(v.Name=="Oil Pier") {
               foreach(float sign in new[]{-1f,1f})
                 foreach(float axis in new[]{-1.5f,-0.7f,0.1f,0.9f}) {
                   var x=sign*(axis+PierBridgeGenerator.PipeTranslation(centre,0.3f));
                   var socket=sign*(axis+3.6f+(span-11f)/2);
                   if(Math.Abs(x)+0.411f>span/2)throw new Exception("clipped oil ring");
                   if(Math.Abs(x-socket)>0.00001)throw new Exception("oil pipe socket");
                 }
             }
           }
           var series=group.Key=="Pier"?"LeisurePier01":group.Key;
           if(!v.Name.Replace(" ","").StartsWith(series,StringComparison.Ordinal))throw new Exception("wrong pier role "+v.Name);
         }
       }
       if(group.Key=="Pier" && (style.Select(5).Variant!.RoadWidth!=3 || style.Select(8.5f).Variant!.RoadWidth!=9))
           throw new Exception("nearest transport width or tie order");
       BridgePrototypeSource.RecordedPorts.IsAvailable=false;
       bool builtin=group.Any(v=>v.Source.Key=="base");
       if(style.IsInstalled!=builtin || (style.Select(11).Variant!=null)!=builtin)
           throw new Exception("DLC loss "+group.Key);
       BridgePrototypeSource.RecordedPorts.IsAvailable=true;
       if(!style.IsInstalled)throw new Exception("DLC restoration");
     }
     Console.WriteLine($"PASS {id} {expected.Length} variants, {groups.Length} cards, width, role, deck and DLC checks");
    }''')
    subprocess.run(['dotnet','run','--project',str(base)],cwd=repo,check=True)
