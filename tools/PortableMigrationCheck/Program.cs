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
if(!Directory.Exists(packaged))packaged=Path.GetFullPath("assets");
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
 if(cause=="icon"){
  BridgeBuilder.Bridges.BridgeStyleCatalog.Absent=true;
  Check(!BridgePortableMigration.Run(owner,new PrefabSystem(),BridgeAssetPack.Pack,Path.Combine(sandbox,"unavailable"),out _,out _,out var result,[new(source,path)],dependencies,paths)
    && result==BridgePortableMigration.FollowUp.Retry && File.ReadAllText(path)==baseline,"unavailable fallback icon is not evidence of owner damage");
  BridgeBuilder.Bridges.BridgeStyleCatalog.Absent=false;
 }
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
foreach(string scenario in new[]{"prototype","portable","custom","pending","data","foreign","ambiguous","insufficient","cid","conflict","cache","rollback-conflict","registration","backup","capacity"})
{
 var owner=BridgeAssetInfo.NewPrefabName();
 var cid=Guid.NewGuid().ToString("N");
 string relative=Path.Combine("ImportedData",owner,"Prefabs","Bridge.Prefab");
 string path=Path.Combine(scratch,relative);
 string backup=Path.Combine(sandbox,"inspect",owner);
 Directory.CreateDirectory(Path.GetDirectoryName(path)!);
 var root=new RoadPrefab{name=owner,asset=new PrefabAsset{path=path,id=(new FakeHash{value=cid},0)}};
 var ui=root.AddOrGetComponent<UIObject>();
 ui.prefab=root;
 var metadata=new BridgeAssetInfo(owner,"桥梁 🎨","road-id",null,scenario=="insufficient"?"":"Nanpu","26.12.24",scenario=="pending");
 ui.name=BridgeAssetMetadata.Encode(metadata);
 string old=ui.m_Icon=scenario switch{
  "custom"=>"coui://bridgebuildercustom/Other.svg",
  "data"=>"data:image/svg+xml;base64,PHN2ZyB3aWR0aD0iMjU2IiBoZWlnaHQ9IjI1NiIvPg==",
  _=>"coui://bridgebuilderui/BridgeNanpu.svg"};
 root.AddOrGetComponent<Unlockable>().m_IgnoreDependencies=true;
 root.AddOrGetComponent<AssetPackItem>().m_Packs=[BridgeAssetPack.Pack];
 BridgePrefabPersistence.Write(root);
 var text=File.ReadAllText(path).Insert(1,"\"extra\":\""+old+"\",");
 if(scenario=="capacity")text=text.PadRight(BridgeSerializedReferences.MaxCharacters);
 File.WriteAllText(path,text,new UTF8Encoding(true));
 File.WriteAllText(path+".cid",scenario=="cid"?Guid.NewGuid().ToString("N"):cid);
 var original=File.ReadAllBytes(path);
 var sidecar=File.ReadAllBytes(path+".cid");
 var entry=new BridgeInspectionAssets.Entry(root,path);
 if(scenario=="portable")ui.m_Icon="coui://bridgebuilder/old";
 if(scenario=="foreign")entry.Owner=BridgeAssetInfo.NewPrefabName();
 BridgeLegacyIconSource.BeforeWrite=scenario=="conflict"?()=>File.AppendAllText(path," "):null;
 if(scenario=="custom")Check(!BridgePresentationIcons.Unavailable(old)&&!BridgePresentationIcons.HasUnavailableReference(text),"foreign UI host sharing prefix");
 BridgeBuilder.UI.BridgeBuilderUISystem.Fail=scenario is "cache" or "rollback-conflict";
 BridgeBuilder.UI.BridgeBuilderUISystem.OnFailure=scenario=="rollback-conflict"?()=>File.WriteAllText(path,"third party"):null;
 BridgeBuilder.UI.BridgeBuilderUISystem.Calls=0;
 if(scenario=="backup"){Directory.CreateDirectory(backup);File.WriteAllText(Path.Combine(backup,"Icons"),"block");}
 bool changed=false,blocked=false,protect=false;
 BridgeLegacyIconSource.Calls=0;
 BridgeZipExport.Invalidated=null;
 try{changed=BridgeLegacyIconMigration.Run(owner,new PrefabSystem{Wrong=scenario=="registration"},backup,
  scenario=="ambiguous"?[entry,entry]:[entry],[owner],out protect);}
 catch(Exception ex) when(ex is IOException or InvalidDataException){blocked=true;}
 Check(protect==(scenario=="rollback-conflict")&&File.ReadAllBytes(path+".cid").SequenceEqual(sidecar),scenario+" preserved CID");
 Check(BridgeZipExport.Invalidated==(scenario is "prototype" or "portable" or "cache" or "rollback-conflict" or "registration"?owner:null),scenario+" ZIP invalidation");
 Check(BridgeBuilder.UI.BridgeBuilderUISystem.Calls==(scenario is "cache" or "rollback-conflict"?2:changed?1:0),scenario+" refresh count");
 if(scenario=="rollback-conflict")
  Check(blocked&&File.ReadAllText(path)=="third party"&&ui.m_Icon==old,"rollback preserves competing edit and restores cache independently");
 else if(scenario is "prototype" or "portable")
 {
  var saved=Path.Combine(backup,"Icons",relative);
  Check(changed&&!blocked&&File.ReadAllBytes(saved).SequenceEqual(original)&&File.ReadAllBytes(saved+".cid").SequenceEqual(sidecar),
   scenario+" verified original backups");
  var expected=text.Replace("\"m_Icon\":\""+old+"\"","\"m_Icon\":\""+BridgeLegacyIconSource.Generated+"\"");
  Check(File.ReadAllBytes(path).SequenceEqual(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(expected)))&&
   ui.m_Icon==BridgeLegacyIconSource.Generated,scenario+" only icon scalar changed, including BOM preservation");
  var loaded=BridgePrefabPersistence.Reload(root.asset);
  Check(!BridgeLegacyIconMigration.Run(owner,new PrefabSystem(),backup,[new(loaded,path)],[owner],out protect)&&
   BridgeLegacyIconSource.Calls==1,scenario+" cold inspection skips generated URI without rendering");
 }
 else
 {
  Check(!changed&&blocked==(scenario is "cid" or "conflict" or "cache" or "registration" or "backup" or "capacity"),scenario+" outcome");
  Check(File.ReadAllBytes(path).SequenceEqual(scenario=="conflict"?original.Append((byte)' '):original)
    &&ui.m_Icon==old,scenario+" safe refusal or rollback");
 }
 Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)!,"*.tmp").Any(),scenario+" no stale temporary files");
}
Console.WriteLine($"PASS {count} production portable migration assertions including root icon rollback, cold reread and UUID/CID preservation. Native API/serialization test doubles; scratch={scratch}");
Directory.Delete(sandbox,true);
