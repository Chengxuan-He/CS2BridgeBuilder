using BridgeBuilder.Runtime;
using Game.Prefabs;
using UnityEngine;
static void Check(bool value,string why){if(!value)throw new Exception(why);}
var cid=new string('a',32);
var root=Path.Combine(Application.persistentDataPath,"ImportedData");
var canonical=Path.Combine(root,BridgeAssetPack.PrefabName,BridgeAssetPack.PrefabName+".Prefab");
const string owner="b11111111-2222-3333-4444-555555555555";
var copy=Path.Combine(root,owner+"_Dependencies",cid+".Prefab");
var modern=Path.Combine(root,owner,"Dependencies",cid+".Prefab");
var unrelated=Path.Combine(root,"SourceRoad-"+owner,"Dependencies",cid+".Prefab");
var wrongFolder=Path.Combine(root,owner,"Prefabs",cid+".Prefab");
var other=Path.Combine(root,"Unrelated",cid+".Prefab");
var original="{\"$type\":\"Game.Prefabs.AssetPackPrefab, Game\",\"name\":\"BridgeBuilder Native Asset Pack\",\"components\":{\"$rcontent\":[{\"$type\":\"Game.Prefabs.UIObject, Game\",\"m_Icon\":\"Media/Placeholder.svg\",\"m_Priority\":0}]}}";
foreach(var p in new[]{canonical,copy,modern,other,unrelated,wrongFolder}){Directory.CreateDirectory(Path.GetDirectoryName(p)!);File.WriteAllText(p,original);File.WriteAllText(p+".cid",cid);}
using var stream=typeof(BridgeAssetPack).Assembly.GetManifestResourceStream("BridgeBuilderPack.svg")!;
using var bytes=new MemoryStream();stream.CopyTo(bytes);
var svg=bytes.ToArray();
var icon="data:image/svg+xml;base64,"+Convert.ToBase64String(svg);
// Native CID resolution may select a snapshot rather than the canonical file.
var pack=new AssetPackPrefab{asset=new Asset{path=BridgeFileAccess.Native(copy),id=(cid,0)}};
// Native data sources can supply a different slash convention or an extended path.
var mixedPath=copy.Replace('\\','/');
var canonicalPack=new AssetPackPrefab{asset=new Asset{path=canonical,id=(cid,0)}};
var foreign = new AssetPackPrefab{name=BridgeAssetPack.PrefabName,asset=new Asset{path=unrelated,id=(cid,0)}};
foreach (var candidate in new[] { pack, canonicalPack, foreign }) candidate.asset.Instance=candidate;
Check(!BridgePackIcon.Persist(foreign,icon,out _) && File.ReadAllText(canonical)==original,"foreign pack authorized a write");
Check(!BridgePackIcon.TryReplace(original.Replace("AssetPackPrefab","RoadPrefab"),icon,out _),"wrong native asset type");
canonicalPack.asset.Instance=foreign;
Check(!BridgePackIcon.Persist(canonicalPack,icon,out _),"borrowed asset reference authorized a pack write");
canonicalPack.asset.Instance=canonicalPack;
using var export=new BridgeZipExport.Export(Path.GetDirectoryName(copy)!);
foreach(var lockedPath in new[]{copy,canonical})
using(var locked=File.Open(lockedPath,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
{
    bool sharing=false;
    try { BridgePackIcon.Persist(canonicalPack,icon,out _,new[]{canonical,mixedPath}); } catch(IOException){sharing=true;}
    Check(sharing && File.ReadAllText(lockedPath==copy?canonical:copy)==original,"locked pack does not commit partial icon changes");
}
File.WriteAllText(copy+".cid",new string('b',32));
Check(!BridgePackIcon.Persist(pack,icon,out _) && File.ReadAllText(canonical)==original && File.ReadAllText(copy)==original,
    "mismatched snapshot CID must not be overwritten");
File.WriteAllText(copy+".cid",cid);
export.Check();
if(OperatingSystem.IsWindows())
{
    // Deny replacement of the last candidate but leave reads open for preparation.
    using var blocked=File.Open(canonical,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
    bool failed=false;
    try { BridgePackIcon.Persist(pack,icon,out _,new[]{copy,canonical}); } catch(IOException){failed=true;}
    Check(failed && File.ReadAllText(copy)==original && File.ReadAllText(canonical)==original,
        "later commit failure rolls back earlier copy");
}
using var committingExport=new BridgeZipExport.Export(Path.GetDirectoryName(copy)!);
Check(BridgePackIcon.Persist(pack,icon,out _),"Persistence failed");
bool cancelled=false;
try { committingExport.Check(); } catch(OperationCanceledException){cancelled=true;}
Check(cancelled,"pack icon commit blocks publication of an older export");
using var nextExport=new BridgeZipExport.Export(Path.GetDirectoryName(copy)!);
Check(File.ReadAllText(canonical)==original.Replace("Media/Placeholder.svg",icon),"Changed fields other than icon");
Check(File.ReadAllBytes(copy).SequenceEqual(File.ReadAllBytes(canonical)),"CID snapshots differ");
Check(File.ReadAllBytes(modern).SequenceEqual(File.ReadAllBytes(canonical)),"current owner snapshot omitted");
Check(File.ReadAllText(unrelated)==original && File.ReadAllText(wrongFolder)==original,"UUID substring or unrelated folder granted a pack write");
Check(File.ReadAllText(other)==original,"Touched unowned copy");
Check(File.ReadAllText(copy+".cid")==cid,"CID changed");
Check(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(icon.Split(',')[1])).Contains("<svg"),"Not standalone SVG");
var stamp=File.GetLastWriteTimeUtc(copy);
Check(BridgePackIcon.Persist(pack,icon,out _)&&File.GetLastWriteTimeUtc(copy)==stamp,"Not idempotent");
nextExport.Check();
Console.WriteLine("PASS locked pack rollback, ZIP invalidation on mutation only, embedded SVG, same-CID copies, unchanged other fields/CIDs, unowned exclusion and idempotence. Rendering requires in-game acceptance.");

var registry=new PrefabSystem();
registry.AddOrUpdatePrefab(foreign);
Check(BridgeAssetPack.Ensure(registry)==null && BridgePrefabPersistence.Saves==0 && foreign.Components.Count==0,
    "same-name foreign pack modified or replaced");
pack.name=BridgeAssetPack.PrefabName;
registry.AddOrUpdatePrefab(pack);
var entities=new Unity.Entities.EntityManager();
NetGeometryPrefab Network(string name,params string[] relative)
{
    var path=Path.Combine(root,Path.Combine(relative));
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    var network=new NetGeometryPrefab{name=name,asset=new Asset{path=path,id=(Guid.NewGuid().ToString("N"),0)}};
    network.asset.Instance=network;
    File.WriteAllText(path,name); File.WriteAllText(path+".cid",network.asset.id.guid);
    registry.AddOrUpdatePrefab(network);
    return network;
}
var next=BridgeAssetInfo.NewPrefabName();
var third=BridgeAssetInfo.NewPrefabName();
var registered=new[]{owner,next,third};
var selected=new[]{
    Network(owner,owner,"Prefabs","Bridge.Prefab"),
    Network(owner+"_Lower",owner,"Prefabs","Lower.Prefab"),
    Network(next+"_Upper",next,"Prefabs","Upper.Prefab"),
    Network(third,third,third+".Prefab"),
    Network(third+"_Lower",third+"_Lower",third+"_Lower.Prefab")};
var source=Network(owner,"external-"+owner,owner+".Prefab");
selected[1].asset.path=Path.GetRelativePath(Application.persistentDataPath,selected[1].asset.path);
selected[2].asset.path=BridgeFileAccess.Native(selected[2].asset.path);
var shared=source.AddOrGetComponent<AssetPackItem>();shared.m_Packs=[foreign];
selected[0].Components.Add(typeof(AssetPackItem),shared);
Network(owner,owner,"Dependencies","Source.Prefab");
Network(owner+"_Upper",owner+"_Dependencies","Original.Prefab");
Network(owner+"_Upper",next,"Prefabs","Lower.Prefab");
Network(owner+"_Lower",owner,"Prefabs","Upper.Prefab");
Network(owner+"-extra",owner,"Prefabs","Other.Prefab");
Network(next,next,"Prefabs","Bridge.Prefab").asset.Instance=source;
Network(next+"_Lower",next,"Prefabs","Lower.Prefab").isReadOnly=true;
Network(third+"_Upper",third,"Prefabs","Upper.Prefab").asset.id=(cid,0);
BridgeBuilder.Systems.BridgeStartupAssetSystem.Changed=owner;
BridgeAssetPack.RefreshExisting(registry,entities,registered);
Check(entities.Buffers.Count==3,"changed owner was refreshed");
BridgeBuilder.Systems.BridgeStartupAssetSystem.Changed=null;
BridgeAssetPack.RefreshExisting(registry,entities,registered);
BridgeAssetPack.RefreshExisting(registry,entities,registered);
Check(entities.Buffers.Count==selected.Length && selected.All(p=>
    entities.GetBuffer<AssetPackElement>(registry.Registered[p]).Single().m_Pack==registry.Registered[pack]),
    "only the authorized network entities should receive one pack entry");
Check(registry.Registered.Keys.All(p=>p.asset.Saves==0) && shared.m_Packs.Single()==foreign
    && foreign.Components.Count==0 && selected.Skip(1).All(p=>p.Components.Count==0),
    "catalogue refresh wrote a source, shared component or network asset");
if(!OperatingSystem.IsWindows())
{
    // Windows junctions are covered separately by the mapped-path integration fixture.
    var mapped=BridgeAssetInfo.NewPrefabName();
    var originalRoad=Path.Combine(root,"MappedSource");
    Directory.CreateDirectory(Path.Combine(originalRoad,"Prefabs"));
    Directory.CreateSymbolicLink(Path.Combine(root,mapped),originalRoad);
    var mappedNetwork=Network(mapped,mapped,"Prefabs","Bridge.Prefab");
    BridgeAssetPack.RefreshExisting(registry,entities,new[]{mapped});
    Check(!entities.Buffers.ContainsKey(registry.Registered[mappedNetwork]),"mapped source road was treated as an owner");
}
Console.WriteLine("PASS exact owners, current and historical decks, foreign names, CID and instance isolation, ECS-only refresh.");
