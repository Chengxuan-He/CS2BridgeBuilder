using CS2Mods.Shared.Conversion;
using Game.Prefabs;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
const string owner = "b11111111-2222-3333-4444-555555555555";
void Check(bool ok,string message) { if(!ok) throw new Exception(message); Console.WriteLine("PASS "+message); }
var sandbox=Path.Combine(Path.GetTempPath(),"BBPersistence-"+Guid.NewGuid());
Directory.CreateDirectory(sandbox);
try {
    var root=BridgePrefabPersistence.RelativePathFor(owner).Replace('\\','/');
    Check(root==$"ImportedData/{owner}/Prefabs/Bridge.Prefab","new root filename");
    Check(BridgePrefabPersistence.RelativePathFor("RBBridgeDep_NetSectionPrefab_RB_Empty_Section_2.5_499b37c1e0-"+owner).Replace('\\','/')
        ==$"ImportedData/{owner}/Prefabs/RBBridgeDep_NetSectionPrefab_RB_Empty_Section_2_5_499b37c1e0.Prefab",
        "Road Builder decimal stem retains real Prefab extension");
    Check(BridgeAssetInfo.FileStem("A.<>:\"/\\|?*\u0001-"+owner,owner)=="A___________",
        "period and Windows-invalid characters replaced individually");
    Check(BridgeAssetInfo.FileStem("-Part 2.5","")=="-Part 2_5","unowned resource keeps prefix");
    Check(BridgePrefabPersistence.ResourcePath(owner+" Road 2.5","Geometry").ToPath(new()).Replace('\\','/')
        ==$"ImportedData/{owner}/Geometry/Road 2_5","generated geometry uses same safe stem");
    Check(BridgePrefabPersistence.RelativePathFor(owner+" Fixed Base 0 LOD2").Replace('\\','/')==$"ImportedData/{owner}/Prefabs/Fixed Base 0 LOD2.Prefab","flat LOD path");
    Check(BridgeAssetInfo.ShortName("Part-"+owner+" Mesh",owner)=="PartMesh","embedded owner UUID removed");
    Check(BridgePrefabPersistence.RelativePathFor("GoldenGateDouble-38_5-"+owner).Replace('\\','/')==$"ImportedData/{owner}/Prefabs/GoldenGateDouble-38_5.Prefab","requested GoldenGate filename");
    Check(BridgeAssetInfo.ShortName("Part"+owner+" LOD1-"+owner,owner)=="PartLOD1-"+owner,"only the first occurrence removed");
    Check(BridgeAssetInfo.ShortName(owner.ToUpperInvariant()+"-en-US",owner)=="en-US","following hyphen removed and case-insensitive identity");
    Check(BridgeAssetInfo.ShortName("GoldenGateDouble-38_5",owner)=="GoldenGateDouble-38_5","already short filename unchanged");
    Check(BridgeAssetInfo.ShortName("Name-"+owner+"_LOD1",owner)=="NameLOD1","greedy surrounding hyphen and underscore");
    Check(BridgeAssetInfo.ShortName("Name"+owner+"_LOD1",owner)=="NameLOD1","bare UUID with following underscore");
    Check(BridgeAssetInfo.ShortName("  Name-"+owner+"__LOD1- ",owner)=="  Name_LOD1- ","every character outside the match remains unchanged");
    Check(BridgeAssetInfo.ShortName("Name-"+owner+"-LOD1",owner)=="NameLOD1","greedy hyphens on both sides");
    Check(BridgeAssetInfo.ShortName("Name-"+owner+"--LOD1",owner)=="Name-LOD1","only one following separator consumed");
    Check(BridgeAssetInfo.ShortName(owner+" Fixed Base 0 LOD1.Prefab",owner)=="Fixed Base 0 LOD1.Prefab","following space removed");
    Check(BridgeAssetInfo.ShortName(owner+"  Mesh.Geometry",owner)==" Mesh.Geometry","only one following space consumed");
    Check(BridgeAssetInfo.ShortName(owner+"\tMesh.Geometry",owner)=="\tMesh.Geometry","tabs remain unchanged");
    Check(BridgeAssetInfo.ShortName(" Mesh.Geometry",owner)==" Mesh.Geometry","no retroactive trimming without owner match");
    PrefabCloneNode Child(PrefabBase p, string name) {
        p.name=owner+"-"+name;
        return new PrefabCloneNode { NeedsSave=true, Target=p };
    }
    var registry=new PrefabSystem();
    var written=PrefabAssetExtensions.Written;
    string Leaf(PrefabCloneNode n)=>Path.GetFileName(written[n.Target]);
    var deck=new PrefabCloneNode { NeedsSave=true,Target=new PrefabBase { name=owner } };
    var carried=Child(new PrefabBase(),"Upper");
    carried.Target.name=owner+"_Upper";
    var products=new BridgeDeckProducts { Main=deck.Target, Carried=carried.Target };
    BridgePrefabPersistence.CreationPlan Plan(List<PrefabCloneNode> nodes)
    {
        using var scope = BridgeDirectoryPlan.Current == null
            ? new BridgeDirectoryPlan(sandbox, owner, Array.Empty<string>()) : null;
        return BridgePrefabPersistence.PlanNew(nodes, products, BridgeDirectoryPlan.Current!);
    }
    void ResetBindings() {
        foreach(var target in written.Keys) target.asset=null;
        written.Clear();
        registry.Registered.Clear();
    }
    foreach(bool reverse in new[]{false,true}) {
        ResetBindings();
        var section=Child(new NetSectionPrefab(),"RB_2.5");
        var piece=Child(new NetPiecePrefab(),"RB_2_5");
        var lane=Child(new NetLanePrefab(),"RB_2:5");
        var displaced=Child(new NetLanePrefab(),"RB_2_5_0");
        var again=Child(new NetPiecePrefab(),"RB_2_5_0_0");
        var same=new PrefabCloneNode { NeedsSave=true,Target=section.Target };
        var rootCollision=Child(new NetPiecePrefab(),"Bridge");
        var carriedCollision=Child(new NetSectionPrefab(),"Upper");
        var unique=Child(new NetSectionPrefab(),"Unique");
        var entries=new List<PrefabCloneNode>{section,piece,lane,displaced,again,same,rootCollision,deck,carriedCollision,carried,unique};
        if(reverse) entries.Reverse();
        var plan=Plan(entries);
        Check(written.Count==0 && section.Target.name==owner+"-RB_2.5","planning has no registration or rename side effects");
        plan.Save(registry);
        Check(written.Count==10 && entries.Count==10 && written.Values.Distinct(BridgeFileAccess.PathComparer).Count()==10,
            "shared child registered once, distinct targets registered separately");
        Check(Leaf(deck)=="Bridge.Prefab" && Leaf(rootCollision)=="Bridge_0.Prefab" &&
              Leaf(carried)=="Upper.Prefab" && Leaf(carriedCollision)=="Upper_0.Prefab" &&
              Leaf(unique)=="Unique.Prefab" && unique.Target.name==owner+"-Unique","fixed roles and uncontested target");
        Check(Leaf(lane)=="RB_2_5_0.Prefab" && Leaf(piece)=="RB_2_5_1.Prefab" && Leaf(section)=="RB_2_5_2.Prefab" &&
              lane.Target.name==owner+"-RB_2:5_0" && piece.Target.name==owner+"-RB_2_5_1" &&
              section.Target.name==owner+"-RB_2.5_2","zero-based PrefabID order independent of input order");
        Check(Leaf(displaced)=="RB_2_5_0_0.Prefab" && Leaf(again)=="RB_2_5_0_0_0.Prefab","secondary conflicts cascade");
    }
    foreach (var reverse in new[] { false, true })
    {
        ResetBindings();
        using var tree = new BridgeDirectoryPlan(sandbox, owner, new[] { "en-US", "zh-HANS" });
        var path = Path.Combine(sandbox, "ImportedData", owner);
        var chain = new[] { "A", "A", "A_0", "A_0_0", "A_0_0_0" }
            .Select(name => Child(new NetSectionPrefab(), name)).ToArray();
        var entries = chain.Concat(new[] { deck, carried }).ToList();
        if (reverse) entries.Reverse();
        var plan = Plan(entries);
        var expected = new[] { "A_0", "A_1", "A_0_0", "A_0_0_0", "A_0_0_0_0" };
        if (reverse) (expected[0], expected[1]) = (expected[1], expected[0]);
        Check(written.Count == 0 && chain[0].Target.name == owner+"-A", "preflight");
        plan.Save(registry);
        for (int i = 0; i < expected.Length; i++)
        {
            var file = Path.Combine(path, "Prefabs", expected[i] + ".Prefab");
            var leaf = tree.Lookup(file);
            Check(leaf.Reserved && leaf.Pending == null && ReferenceEquals(leaf.Target, chain[i].Target) &&
                tree.Lookup(file + ".cid").Reserved && Leaf(chain[i]) == expected[i] + ".Prefab" &&
                chain[i].Target.name == owner + "-" + expected[i], "cascade assignment " + expected[i]);
        }
        var geometry = BridgePrefabPersistence.ResourcePath(owner+" A", "Geometry", ".Geometry");
        var surface = BridgePrefabPersistence.ResourcePath(owner+" A", "Appearance", ".Surface");
        var texture = BridgePrefabPersistence.ResourcePath(owner+" A", "Appearance", ".Texture");
        var cache = BridgePrefabPersistence.CachePath(BridgeAssetInfo.OwnedDirectory(owner,"Appearance/MidMips/cache"),"TS1_MB2");
        var vt = tree.Resource(BridgeAssetInfo.OwnedDirectory(owner,"Appearance/VT"),"A",".VTSurface");
        var dependency = Path.Combine(path,"Dependencies","cache","TS1_MB2.MidMips");
        tree.Reserve(dependency);
        foreach (var file in new[] { dependency, Path.Combine(path,"Locales","en-US.loc"),
            Path.Combine(path,"Locales","zh-HANS.loc"), Path.Combine(sandbox, geometry.ToPath(new()) + ".Geometry"),
            Path.Combine(sandbox, surface.ToPath(new()) + ".Surface"), Path.Combine(sandbox, texture.ToPath(new()) + ".Texture"),
            Path.Combine(sandbox, cache.ToPath(new()) + ".MidMips"), Path.Combine(sandbox, vt.ToPath(new()) + ".VTSurface") })
            Check(tree.Lookup(file).Reserved && tree.Lookup(file + ".cid").Reserved, "planned pair " + Path.GetFileName(file));
        foreach (var file in new[]{dependency,dependency+".cid",Path.GetDirectoryName(dependency)!,Path.Combine(dependency,"nested"),Path.Combine(sandbox,"other")})
        {
            try { tree.Reserve(file); throw new Exception("invalid destination accepted: " + file); }
            catch (BridgePathConflictException) {}
        }
        BridgePrefabPersistence.ResourcePath(owner+" A_0","Geometry",".Geometry");
        for (int i=1;i<=1000;i++)
        {
            var next = BridgePrefabPersistence.ResourcePath(owner+" A","Geometry",".Geometry");
            if (Path.GetFileName(next.ToPath(new())) != "A_"+i) throw new Exception("resource rank "+i);
        }
        Check(true, "1000 repeated geometry claims skip reserved suffixes");
        string claim = owner + " " + new string('A', 310);
        var longA = BridgePrefabPersistence.ResourcePath(claim,"Geometry",".Geometry").ToPath(new());
        var longB = BridgePrefabPersistence.ResourcePath(claim,"Geometry",".Geometry").ToPath(new());
        Check(longA != longB && Path.GetFileName(longA + ".Geometry.cid").Length <= 255
            && Path.GetFileName(longB + ".Geometry.cid").Length <= 255,"long resource names keep distinct sidecar slots");
    }
    ResetBindings();
    using (var tree = new BridgeDirectoryPlan(sandbox, owner, new[]{"en-US"}))
    {
        var path = Path.Combine(sandbox, "ImportedData", owner, "Prefabs");
        foreach (var stem in new[]{"A_0","A_0_0","A_0_0_0"}) tree.Reserve(Path.Combine(path,stem+".Prefab"));
        var a=Child(new NetLanePrefab(),"A");
        var b=Child(new NetLanePrefab(),"A");
        Plan(new(){a,b,deck,carried}).Save(registry);
        Check(Leaf(a)=="A_0_0_0_0.Prefab" && Leaf(b)=="A_1.Prefab" && a.Target.name==owner+"-A_0_0_0_0",
            "three already assigned leaves force three retries without changing rank one");
        Check(tree.LocalePaths["en-US"] == Path.Combine(sandbox,"ImportedData",owner,"Locales","en-US.loc"),
            "publication receives the reserved locale path");
    }
    Check(BridgeDirectoryPlan.Current == null, "owner scope released");
    ResetBindings();
    var wideA=Child(new NetLanePrefab(),new string('Z', 320));
    var wideB=Child(new NetLanePrefab(),new string('Z', 320));
    Plan(new(){wideA,wideB,deck,carried}).Save(registry);
    Check(Leaf(wideA) != Leaf(wideB) && Leaf(wideA).Length + 4 <= 255 && Leaf(wideB).Length + 4 <= 255,
        "ranked prefab names fit both payload and sidecar");
    ResetBindings();
    var x=Child(new NetSectionPrefab(),"x");
    var y=Child(new NetSectionPrefab(),"y");
    var z=Child(new NetSectionPrefab(),"z");
    x.Target.name=y.Target.name=z.Target.name="Part-"+owner;
    x.Target.Hash="bb"; y.Target.Hash=z.Target.Hash="aa";
    var dot=Child(new NetPiecePrefab(),"Part.2");
    var colon=Child(new NetPiecePrefab(),"Part:2");
    Plan(new(){x,y,z,colon,dot,deck,carried}).Save(registry);
    Check(Leaf(y)=="Part_0.Prefab" && Leaf(z)=="Part_1.Prefab" && Leaf(x)=="Part_2.Prefab" &&
          y.Target.name=="Part-"+owner+"_0","hash ordering, stable exact ties and trailing owner suffix");
    Check(Leaf(dot)=="Part_2_0.Prefab" && Leaf(colon)=="Part_2_1.Prefab","ordinal name ordering");
    var occupied=Path.Combine(sandbox,written[y.Target]);
    Directory.CreateDirectory(Path.GetDirectoryName(occupied)!);
    foreach (var file in new[]{occupied,occupied+".cid"}) {
        ResetBindings();
        var left=Child(new NetLanePrefab(),"Part");
        var right=Child(new NetLanePrefab(),"Part");
        File.WriteAllText(file,"original");
        try { Plan(new(){left,right,deck,carried}); throw new Exception("expected conflict"); }
        catch(IOException e) when(e.GetType()==typeof(IOException) && e.InnerException==null && e.Message.StartsWith("Prefab destination already exists:")) { }
        Check(written.Count==0 && left.Target.name==owner+"-Part" && File.ReadAllText(file)=="original","occupied file aborts before rename or registration");
        File.Delete(file);
    }
    if (BridgeFileAccess.PathComparer.Equals("A","a")) {
        ResetBindings();
        var upper=Child(new NetPiecePrefab(),"Side");
        var lower=Child(new NetPiecePrefab(),"side");
        Plan(new(){lower,upper,deck,carried}).Save(registry);
        Check(Leaf(upper)=="Side_0.Prefab" && Leaf(lower)=="side_1.Prefab","filesystem case aliases share one ordinal ranking");
    }
    ResetBindings();
    var boundA=Child(new NetPiecePrefab(),"One");
    var boundB=Child(new NetPiecePrefab(),"Two");
    var saves=CS2Mods.Shared.Export.PrefabAssetWriter.Saves;
    PrefabAssetExtensions.OnBind=t=> {
        if(t is NetPiecePrefab) t.BoundId=new PrefabID("NetPiecePrefab","duplicate","same");
    };
    try {
        Plan(new(){boundA,boundB,deck,carried}).Save(registry);
        throw new Exception("duplicate bound ID accepted");
    }
    catch(InvalidOperationException e) when(e.Message.StartsWith("Duplicate registered PrefabID:")) {}
    finally { PrefabAssetExtensions.OnBind=null; }
    Check(written.Count==4 && saves==CS2Mods.Shared.Export.PrefabAssetWriter.Saves,
        "bound IDs checked after registration and before serialization");
    ResetBindings();
    var missing=Child(new NetLanePrefab(),"Missing");
    PrefabAssetExtensions.OnBind=t=> { if(ReferenceEquals(t,missing.Target)) t.asset=null; };
    try {
        Plan(new(){missing,deck,carried}).Save(registry);
        throw new Exception("missing binding accepted");
    }
    catch(InvalidOperationException e) when(e.Message.StartsWith("Prefab did not retain its planned binding:")) {}
    finally { PrefabAssetExtensions.OnBind=null; }
    Check(saves==CS2Mods.Shared.Export.PrefabAssetWriter.Saves,"missing asset cannot fall back to a recomputed path");
    ResetBindings();
    var active=Child(new NetLanePrefab(),"Live");
    var foreign=new NetLanePrefab { name=active.Target.name,Hash="bound" };
    registry.Registered.Add(foreign.GetPrefabID(),foreign);
    PrefabAssetExtensions.OnBind=t=> { if(ReferenceEquals(t,active.Target)) t.Hash="bound"; };
    try {
        Plan(new(){active,deck,carried}).Save(registry);
        throw new Exception("occupied native ID accepted");
    }
    catch(InvalidOperationException e) when(e.Message.StartsWith("PrefabID already registered to another object:")) {}
    finally { PrefabAssetExtensions.OnBind=null; }
    Check(saves==CS2Mods.Shared.Export.PrefabAssetWriter.Saves && registry.Registered[foreign.GetPrefabID()]==foreign,
        "conflicting bound ID fails before serialization and preserves registry entry");
    ResetBindings();
    registry.Registered.Add(deck.Target.GetPrefabID(),deck.Target);
    registry.Registered.Add(foreign.GetPrefabID(),foreign);
    var different=Child(new NetLanePrefab(),"Live");
    different.Target.Hash="other";
    Plan(new(){different,deck,carried}).Save(registry);
    Check(saves+1==CS2Mods.Shared.Export.PrefabAssetWriter.Saves,
        "same registry object and equal names with different hashes remain valid");
    var db=new FakeDatabase(sandbox);
    AssetData Make(string name) {
        var source=Path.Combine(sandbox,"BridgeBuilder",name+".Surface");
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        File.WriteAllBytes(source,new byte[]{2,4,6}); File.WriteAllText(source+".cid",name);
        var a=new AssetData { database=db,id=new Identifier(Guid.NewGuid().ToString("N")) };
        db.dataSource.Entries[a.id]=source; return a;
    }
    var asset=Make(owner+" Road Surface"); var id=asset.id; var old=asset.GetMeta().path;
    BridgePrefabPersistence.RelocateGenerated(asset,owner,"Appearance");
    var final=Path.Combine(sandbox,"ImportedData",owner,"Appearance","Road Surface.Surface");
    Check(asset.id==id && asset.GetMeta().path==final && !File.Exists(old)
        && File.ReadAllBytes(final).SequenceEqual(new byte[]{2,4,6})
        && File.ReadAllText(final+".cid")==owner+" Road Surface","relocation retains CID and payload; registration uses new path");
    BridgePrefabPersistence.RelocateGenerated(asset,owner,"Appearance");
    Check(File.Exists(final),"already relocated resource is a no-op");
    var failing=Make(owner+" Failing"); var failureOld=failing.GetMeta().path;
    db.dataSource.FailNextAdd=true;
    try { BridgePrefabPersistence.RelocateGenerated(failing,owner,"Appearance"); throw new Exception("failure expected"); }
    catch(IOException) { }
    Check(failing.GetMeta().path==failureOld && File.Exists(failureOld) && File.Exists(failureOld+".cid"),"failed re-registration restores original payload and CID");
    var collision=Make(owner+" Road Surface");
    try { BridgePrefabPersistence.RelocateGenerated(collision,owner,"Appearance"); throw new Exception("collision expected"); }
    catch(InvalidOperationException e) when (e.Message.StartsWith("Generated resource destination already exists:")) { }
    Check(File.Exists(collision.GetMeta().path)&&File.ReadAllBytes(final).SequenceEqual(new byte[]{2,4,6}),"generation collision never replaces existing file");
    AssetData Cache(string cacheOwner, string cid, byte value)
    {
        var source=Path.Combine(sandbox,"ImportedData",cacheOwner,"Appearance","MidMips",Guid.NewGuid().ToString("N"),"TS512_MB3.MidMips");
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        File.WriteAllBytes(source,new[]{value});File.WriteAllText(source+".cid",cid);
        var result=new MidMipsAsset{database=db,id=new Identifier(cid)};
        db.dataSource.Entries[result.id]=source;return result;
    }
    var cacheA=Cache(owner,new string('a',32),1);var cacheB=Cache(owner,new string('b',32),2);
    foreach(var cache in new[]{cacheA,cacheB})BridgePrefabPersistence.RelocateGenerated(cache,owner,"Appearance/MidMips");
    var cacheAPath=Path.Combine(sandbox,"ImportedData",owner,"Appearance","MidMips",new string('a',32),"TS512_MB3.MidMips");
    var cacheBPath=Path.Combine(sandbox,"ImportedData",owner,"Appearance","MidMips",new string('b',32),"TS512_MB3.MidMips");
    Check(cacheA.GetMeta().path==cacheAPath && cacheB.GetMeta().path==cacheBPath
        && File.ReadAllBytes(cacheAPath).SequenceEqual(new byte[]{1}) && File.ReadAllBytes(cacheBPath).SequenceEqual(new byte[]{2})
        && File.ReadAllText(cacheAPath+".cid")==new string('a',32),"same-tag caches retain separate identities, payloads and native names");
    BridgePrefabPersistence.RelocateGenerated(cacheA,owner,"Appearance/MidMips");
    Check(cacheA.GetMeta().path==cacheAPath,"cache relocation is idempotent");
    var regenerated=Cache(owner,new string('c',32),3);
    BridgePrefabPersistence.RelocateGenerated(regenerated,owner,"Appearance/MidMips");
    Check(File.Exists(cacheAPath)&&File.Exists(cacheBPath)&&File.ReadAllBytes(regenerated.GetMeta().path)[0]==3,
        "regenerated cache identity does not overwrite retained caches");
    const string secondOwner="b66666666-7777-8888-9999-aaaaaaaaaaaa";
    var separate=Cache(secondOwner,new string('d',32),4);
    BridgePrefabPersistence.RelocateGenerated(separate,secondOwner,"Appearance/MidMips");
    Check(separate.GetMeta().path.Contains(secondOwner)&&File.ReadAllBytes(cacheAPath)[0]==1,
        "cache relocation stays inside selected owner");
}
finally { Directory.Delete(sandbox,true); }
namespace Colossal.IO.AssetDatabase {
 enum EscapeStrategy { None }
 class AssetDataPath {
  readonly string path;
  AssetDataPath(string p){path=p;}
  public static AssetDataPath Create(string folder,string name,EscapeStrategy strategy=EscapeStrategy.None)=>new(Path.Combine(folder,name));
  public string ToPath(FileSystemDataSource.PathEscapePolicy p)=>path;
 }
 class FileSystemDataSource { public class PathEscapePolicy {} }
 class Meta {
  public string path=""; public string extension=>Path.GetExtension(path);
  public string subPath=>Path.GetDirectoryName(path)!;public string fileName=>Path.GetFileNameWithoutExtension(path);
  public DateTime creationTime,lastAccessTime,lastWriteTime;
 }
 record Identifier(string guid);
 class MidMipsAsset : AssetData {}
 class AssetData {
  public FakeDatabase database=null!;public Identifier id=new("");
  public string name=>Path.GetFileNameWithoutExtension(GetMeta().path);
  public Meta GetMeta()=>new(){path=database.dataSource.Entries[id]};
 }
 class FakeDatabase {
  public string rootPath;public Source dataSource;
  public FakeDatabase(string root){rootPath=root;dataSource=new(root);}
 }
 class Source {
  readonly string root; public Dictionary<Identifier,string> Entries=new();public bool FailNextAdd;
  public Source(string r){root=r;}
  public void DeleteEntryFromDatabase(Identifier id){var p=Entries[id];Entries.Remove(id);File.Delete(p);File.Delete(p+".cid");}
  public bool Contains(Identifier id)=>Entries.ContainsKey(id);
  public Identifier AddEntryFromDatabase(AssetDataPath p,Type t,Identifier id) {
   if(FailNextAdd){FailNextAdd=false;throw new IOException("injected registration failure");}
   Entries[id]=Path.GetFullPath(Path.Combine(root,p.ToPath(new()))+(t==typeof(MidMipsAsset)?".MidMips":".Surface")); return id;
  }
  public void SetTimestamp(Identifier id,DateTime a,DateTime b,DateTime c){}
 }
 static class AssetDatabase { public static FakeDatabase user=new(Path.GetTempPath()); }
 static class PrefabAssetExtensions {
    public static Dictionary<PrefabBase,string> Written=new();
    public static Action<PrefabBase>? OnBind;
    public static object AddAsset(FakeDatabase d,AssetDataPath p,PrefabBase t) {
        Written.Add(t,p.ToPath(new())+".Prefab");
        var asset=t.asset=new object();
        OnBind?.Invoke(t);
        return asset;
    }
 }
}
namespace Game.Prefabs {
 readonly record struct PrefabID(string TypeName,string Name,string Hash) {
    public string GetName()=>Name;
    public string ToUrlSegment()=>TypeName+"/"+Uri.EscapeDataString(Name)+"/"+Hash;
 }
 class PrefabBase {
    public string name="", Hash="";public object? asset;
    public PrefabID? BoundId;
    public PrefabID GetPrefabID()=>BoundId ?? new PrefabID(GetType().Name,name,Hash);
 }
 class PrefabSystem {
    public readonly Dictionary<PrefabID,PrefabBase> Registered=new();
    public bool TryGetPrefab(PrefabID id,out PrefabBase target)=>Registered.TryGetValue(id,out target!);
 }
 class NetSectionPrefab : PrefabBase {}
 class NetPiecePrefab : PrefabBase {}
 class NetLanePrefab : PrefabBase {}
}
namespace CS2Mods.Shared.Conversion {
 class PrefabCloneNode {public bool NeedsSave;public object? ReplacementAsset;public PrefabBase Target=new();}
}
namespace CS2Mods.Shared.Export {class PrefabAssetWriter {public static int Saves; public int Save(IReadOnlyList<CS2Mods.Shared.Conversion.PrefabCloneNode> nodes)=>++Saves;}}
namespace BridgeBuilder.Runtime {
 sealed class BridgeDeckProducts {
    internal PrefabBase Main=null!; internal PrefabBase? Carried;
    internal static void RequireBoundNetworks(IReadOnlyList<CS2Mods.Shared.Conversion.PrefabCloneNode> nodes, BridgeDeckProducts? products) { }
 }
}
namespace Game.AssetPipeline {
 enum DataType {Prefab}
 static class AssetImportPipeline {
 public static Colossal.IO.AssetDatabase.AssetDataPath GetPath(object? a,string b,string c,DataType d,Colossal.IO.AssetDatabase.FakeDatabase e,bool f)=>Colossal.IO.AssetDatabase.AssetDataPath.Create("ImportedData/"+b,c);
 }
}

