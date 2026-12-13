using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using Game.Prefabs;
using System.Text.Json;
using System.Text;
var sandbox=Path.Combine(Path.GetTempPath(),"BBPortable-"+Guid.NewGuid());
var scratch=Path.Combine(sandbox,"game");
UnityEngine.Application.persistentDataPath=scratch;
var count=0;
void Check(bool value,string label){if(!value)throw new Exception(label);count++;}
var packaged=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../assets"));
BridgePresentationIcons.Register(packaged);
foreach(var cause in new[]{"unlock","icon","pack","cleanup","metadata","legacy-component","short-v2-1","short-v2-2","short-v2-3","short-v2-4","short-v2-5","short-v2-6"}) {
 var owner="b"+Guid.NewGuid();
 var path=Path.Combine(scratch,"ImportedData",owner,"Prefabs","Bridge.Prefab");
 Directory.CreateDirectory(Path.GetDirectoryName(path)!);
 var metadata=new BridgeAssetInfo(owner,"Original bridge name","selected-road",null,"TrussArch01","2026-11-13T13:38:26Z");
 var source=new RoadPrefab{name=owner,asset=new PrefabAsset{path=path}};
 source.asset.id=(new FakeHash{value=Guid.NewGuid().ToString("N")},0);
 source.AddOrGetComponent<UIObject>().name=cause=="metadata"?"UIObject":BridgeAssetMetadata.Encode(metadata);
 source.GetComponent<UIObject>()!.m_Icon=cause=="icon"?"coui://bridgebuilder/old":"assetdb://global/original";
 source.AddOrGetComponent<Unlockable>().m_IgnoreDependencies=cause!="unlock";
 source.AddOrGetComponent<AssetPackItem>().m_Packs=cause=="pack"?[]:[BridgeAssetPack.Pack];
 source.components.Add(new PlaceableNetPiece{m_ConstructionCost=713,m_ElevationCost=11,m_UpkeepCost=29.25f});
 if(cause=="cleanup")source.components.Add(new BridgeBuilder.Bridges.BridgeConstructionCost());
 BridgePrefabPersistence.Write(source);File.WriteAllText(path+".cid",source.asset.id.guid.ToString());
 if(cause=="legacy-component") {
  source.components.Add(new BridgeBuilder.Bridges.BridgeConstructionCost());
  source.GetComponent<UIObject>()!.name="UIObject";
  File.WriteAllText(path,JsonSerializer.Serialize(new {name=owner,components=new Dictionary<string,object?>{{"$rcontent",new[]{new Dictionary<string,object?>{
   {"$type","1|BridgeBuilder.Bridges.BridgeConstructionCost, BridgeBuilder"},
   {"m_BridgeDisplayName",metadata.DisplayName},{"m_BridgeUpperDeckId",metadata.UpperDeckId},
   {"m_BridgeLowerDeckId",metadata.LowerDeckId},{"m_BridgeStyleId",metadata.StyleId},
   {"m_BridgeCreatedUtc",metadata.CreatedUtc},{"m_BridgeCreationPending",false}}}}}}));
 }
 if(cause.StartsWith("short-v2-")) {
  var fields=int.Parse(cause.Substring("short-v2-".Length));
  var values=new[]{owner,metadata.DisplayName,metadata.UpperDeckId,metadata.LowerDeckId??"",metadata.StyleId,metadata.CreatedUtc}.Take(fields);
  source.GetComponent<UIObject>()!.name=BridgeAssetMetadata.Prefix+Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n",values.Select(v=>Convert.ToBase64String(Encoding.UTF8.GetBytes(v))))));
  BridgePrefabPersistence.Write(source);
 }
 var baseline=File.ReadAllText(path);
 var historical=cause=="legacy-component"||cause.StartsWith("short-v2-");
 BridgeAssetInfo? recovered=null;
 if(historical) {
  Check(!BridgeAssetMetadata.TryRead(baseline,out _),cause+" normal reader rejects historical payload");
  Check(BridgeInspectionMetadata.TryReadHistorical(baseline,out recovered),cause+" inspection reads historical values");
 }
 var dependencies=new BridgeCreationDependencies();
 var paths=new HashSet<string>{path,path+".cid"};
 bool Run(NetGeometryPrefab input,out bool changed,out string error)=>BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,Path.Combine(sandbox,"backup",owner),out changed,out error,out _,[new(input,path)],dependencies,paths);
 var beforeRecoveryCheck=BridgePrefabPersistence.Saves;
 Check(!BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,Path.Combine(sandbox,"backup",owner),out _,out var recoveryError,out var followUp,[new(source,path)],dependencies,paths,true)
  && followUp==BridgePortableMigration.FollowUp.RetryAfterReload && recoveryError.Contains("cannot safely serialize") && BridgePrefabPersistence.Saves==beforeRecoveryCheck && File.ReadAllText(path)==baseline,
  cause+" recovered disk references are not overwritten by stale live conversion");
 if(cause=="cleanup")
 {
  using(var held=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None))
   Check(!BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,Path.Combine(sandbox,"read-lock"),out _,out _,out var blocked,[new(source,path)],dependencies,paths)
     && blocked==BridgePortableMigration.FollowUp.Retry, "root read lock preserves the owner");
  BridgeNativePresentation.FailDescriptions=true;
  Check(!BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,Path.Combine(sandbox,"write-lock"),out _,out _,out var deferred,[new(source,path)],dependencies,paths)
     && deferred==BridgePortableMigration.FollowUp.RetryAfterReload && File.ReadAllText(path)==baseline,
     "blocked locale after prefab conversion rolls back and preserves owner");
  BridgeNativePresentation.FailDescriptions=false;
 }
 Check(Run(source,out var changed,out var error)&&changed,cause+" first migration: "+error);
 var migrated=File.ReadAllText(path);
 Check(BridgeAssetMetadata.TryRead(migrated,out var saved),cause+" metadata saved");
 if(historical) Check(BridgeAssetMetadata.Encode(saved)==BridgeAssetMetadata.Encode(recovered!),cause+" historical known values preserved without inventing missing values");
 else if(cause!="metadata") Check(BridgeAssetMetadata.Encode(saved)==BridgeAssetMetadata.Encode(metadata),cause+" complete metadata preserved");
 Check(saved.PrefabName==owner,cause+" UUID preserved");
 Check(BridgePrefabPersistence.LastSaved?.GetComponent<PlaceableNetPiece>() is {m_ConstructionCost:713,m_ElevationCost:11,m_UpkeepCost:29.25f},
  cause+" native fees unchanged on converted clone");
 Check(BridgePrefabPersistence.LastSaved!.GetComponent<BridgeBuilder.Bridges.BridgeConstructionCost>()==null && !migrated.Contains("BridgeConstructionCost"),cause+" migration output has no legacy component");
 Check(File.ReadAllText(path+".cid")==source.asset.id.guid.ToString(),cause+" CID preserved");
 Check(File.ReadAllText(Path.Combine(sandbox,"backup",owner,"Portable","ImportedData",owner,"Prefabs","Bridge.Prefab"))==baseline,cause+" original backed up");
 // Simulate the next native load from the just-written file, not the restored cached source.
 var next=BridgePrefabPersistence.Reload(source.asset);
 var saves=BridgePrefabPersistence.Saves;
 BridgeBuilder.Bridges.BridgeStyleCatalog.Absent=true;
 Check(Run(next,out changed,out error)&&!changed,cause+" second run no migration: "+error);
 BridgeBuilder.Bridges.BridgeStyleCatalog.Absent=false;
 Check(BridgePrefabPersistence.Saves==saves&&File.ReadAllText(path)==migrated,cause+" second run no writes");
 Check(next.GetComponent<Unlockable>()!.m_IgnoreDependencies,cause+" native unlock retained");
}
// Fresh generation already persists the independent unlock representation. Its first
// cold inspection must not require a repair merely to reach the current format.
foreach(var style in new[]{"GOViaduct","Nanpu","Lupu"}) {
 var owner="b"+Guid.NewGuid();
 var path=Path.Combine(scratch,"ImportedData",owner,"Prefabs","Bridge.Prefab");
 Directory.CreateDirectory(Path.GetDirectoryName(path)!);
 var current=new RoadPrefab{name=owner,asset=new PrefabAsset{path=path}};
 current.asset.id=(new FakeHash{value=Guid.NewGuid().ToString("N")},0);
 current.AddOrGetComponent<UIObject>().name=BridgeAssetMetadata.Encode(new(owner,"Selected road","selected-road",null,style,"2026-11-16T15:00:00Z"));
 current.GetComponent<UIObject>()!.m_Icon=style=="GOViaduct"?"assetdb://global/original":"coui://bridgebuilderui/Bridge"+style+".svg";
 current.AddOrGetComponent<Unlockable>().m_IgnoreDependencies=true;
 current.AddOrGetComponent<AssetPackItem>().m_Packs=[BridgeAssetPack.Pack];
 BridgePrefabPersistence.Write(current);File.WriteAllText(path+".cid",current.asset.id.guid.ToString());
 var baseline=File.ReadAllBytes(path);var saves=BridgePrefabPersistence.Saves;
 for(var cold=0;cold<2;cold++) {
  var loaded=BridgePrefabPersistence.Reload(current.asset);
  Check(BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,Path.Combine(sandbox,"backup",owner),out var changed,out var error,out _,
   [new(loaded,path)],new BridgeCreationDependencies(),new HashSet<string>{path,path+".cid"})&&!changed,
   style+" fresh cold inspection has no migration/restart change: "+error);
  Check(BridgePrefabPersistence.Saves==saves&&File.ReadAllBytes(path).SequenceEqual(baseline),style+" fresh cold inspection writes no prefab");
 }
 Check(!Directory.Exists(Path.Combine(sandbox,"backup",owner)),style+" fresh current owner needs no migration backup");
 if(style!="GOViaduct") {
  BridgeBuilder.Bridges.BridgeStyleCatalog.NextIcon=current.GetComponent<UIObject>()!.m_Icon;
  BridgePresentationIcons.Register(Path.Combine(sandbox,"missing-package"));
  Check(!BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,Path.Combine(sandbox,"backup",owner),out var changed,out var error,out var retry,
   [new(current,path)],new BridgeCreationDependencies(),new HashSet<string>{path,path+".cid"})&&!changed&&error.Contains("icon unavailable")
    && retry==BridgePortableMigration.FollowUp.Retry,style+" missing known package icon preserves the existing root");
  Check(BridgePrefabPersistence.Saves==saves&&File.ReadAllBytes(path).SequenceEqual(baseline),style+" failed missing icon repair changes no original");
  BridgePresentationIcons.Register(packaged);
  BridgeBuilder.Bridges.BridgeStyleCatalog.NextIcon="assetdb://global/repaired";
 }
}
// A ready native root may still have a pending bit if publication never reached its callback.
{
 var owner="b"+Guid.NewGuid();
 var path=Path.Combine(scratch,"ImportedData",owner,"Prefabs","Bridge.Prefab");
 var cid=Guid.NewGuid().ToString("N");
 var current=new RoadPrefab{name=owner,asset=new PrefabAsset{path=path,id=(new FakeHash{value=cid},0)}};
 Directory.CreateDirectory(Path.GetDirectoryName(path)!);
 var original=new BridgeAssetInfo(owner,"Interrupted creation","upper","lower","Lupu","2026-11-16T15:00:00Z",true);
 current.AddOrGetComponent<UIObject>().name=BridgeAssetMetadata.Encode(original);
 current.GetComponent<UIObject>()!.m_Icon="assetdb://global/original";
 current.AddOrGetComponent<Unlockable>().m_IgnoreDependencies=true;
 current.AddOrGetComponent<AssetPackItem>().m_Packs=[BridgeAssetPack.Pack];
 BridgePrefabPersistence.Write(current);File.WriteAllText(path+".cid",cid);
 var baseline=File.ReadAllText(path);
 var backup=Path.Combine(sandbox,"backup",owner);
 Check(BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,backup,out var changed,out var error,out var followUp,
    [new(current,path)],new BridgeCreationDependencies(),new HashSet<string>{path,path+".cid"}) && !changed && followUp==BridgePortableMigration.FollowUp.CommitPending,
    "portable inspection identifies pending publication without committing early: "+error);
 Check(File.ReadAllText(path)==baseline,"pending root unchanged until final inspection stage");
 BridgeNativePresentation.FailDescriptions=true;
 Check(!BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,backup,out changed,out error,out followUp,
    [new(current,path)],new BridgeCreationDependencies(),new HashSet<string>{path,path+".cid"})
    && followUp==BridgePortableMigration.FollowUp.Retry && File.ReadAllText(path)==baseline,"blocked locale without prefab changes retries in place");
 BridgeNativePresentation.FailDescriptions=false;
 bool blocked=false;
 try {BridgeInspectionMetadata.CommitPending(scratch,owner,Guid.NewGuid().ToString("N"),backup);}
 catch(InvalidDataException){blocked=true;}
 Check(blocked && File.ReadAllText(path)==baseline,"changed root CID blocks pending publication");
 Check(BridgeInspectionMetadata.CommitPending(scratch,owner,cid,backup),"completed pending root committed");
 var restored=File.ReadAllText(path);
 Check(restored==baseline.Replace(BridgeAssetMetadata.Encode(original),BridgeAssetMetadata.Encode(new(owner,original.DisplayName,original.UpperDeckId,original.LowerDeckId,original.StyleId,original.CreatedUtc)))
    && File.ReadAllText(path+".cid")==cid,"commit changes only pending bit");
 Check(File.ReadAllText(Path.Combine(backup,"Pending","ImportedData",owner,"Prefabs","Bridge.Prefab"))==baseline,"backup retains pending root");
 Check(!BridgeInspectionMetadata.CommitPending(scratch,owner,cid,backup)&&File.ReadAllText(path)==restored,"second cold pass is unchanged");
}
Console.WriteLine($"PASS {count} production portable migration assertions: current repairs, legacy component and short Data.v2 migration, current-reader rejection before migration, UUID/CID preservation and unchanged second cold reread. Native API/serialization test doubles; scratch={scratch}");
Directory.Delete(sandbox,true);
