using BridgeBuilder;
using BridgeBuilder.Runtime;
using Game.SceneFlow;

int checks=0;
void Check(bool value,string message) { if(!value) throw new Exception(message); checks++; }
void StartCheckedSession()
{
    BridgeDeferredRemoval.Initialize();
    BridgeDeferredRemoval.MappingsReady();
    BridgeDeferredRemoval.Resume();
}
var root=Path.GetFullPath(Path.Combine("work","deletion149-test-"+Guid.NewGuid().ToString("N")));
Directory.CreateDirectory(Path.Combine(root,"ImportedData"));
UnityEngine.Application.persistentDataPath=root;
var one="b11111111-2222-3333-4444-555555555555";
var two="b22222222-2222-3333-4444-555555555555";
var mapOnly="b33333333-2222-3333-4444-555555555555";
var later="b44444444-2222-3333-4444-555555555555";
string Dir(string id)=>Path.Combine(root,"ImportedData",id);
var obstructed = Path.Combine(root, "blocked-ledger");
var protectedOwner = Directory.CreateDirectory(Path.Combine(obstructed, "ImportedData", one)).FullName;
var ledgerBlocker = BridgeDeletionIntent.Ledger(obstructed);
Directory.CreateDirectory(Path.GetDirectoryName(ledgerBlocker)!);
File.WriteAllText(ledgerBlocker, "unrelated");
foreach (var requested in new[]{one, mapOnly})
{
    try { BridgeDeletionIntent.Accept(obstructed, requested); throw new Exception("accepted an unusable ledger"); }
    catch (BridgePathConflictException) { checks++; }
}
Check(!File.Exists(Path.Combine(protectedOwner, BridgeDeletionIntent.Marker))
    && File.ReadAllText(ledgerBlocker) == "unrelated", "ledger preflight protects existing and map-only owners");
File.Delete(ledgerBlocker);
BridgeDeletionIntent.Accept(obstructed, one);
File.WriteAllText(ledgerBlocker, "replaced");
try { BridgeDeletionIntent.Cleanup(obstructed, one); throw new Exception("cleanup ignored a substituted ledger path"); }
catch (BridgePathConflictException) { checks++; }
Check(File.Exists(Path.Combine(protectedOwner, BridgeDeletionIntent.Marker))
    && File.ReadAllText(ledgerBlocker) == "replaced", "changed ledger location retains earlier consent without deleting the owner");
foreach(var id in new[]{one,two}) { Directory.CreateDirectory(Dir(id)); File.WriteAllText(Path.Combine(Dir(id),"payload"),"unaltered"); }
StartCheckedSession();
var manager=new Unity.Entities.EntityManager();
var prefabs=new Game.Prefabs.PrefabSystem();
BridgeBulkRemoval.NativeReady=()=>BridgePrefabRetirement.Ready(manager,prefabs);
var ui=GameManager.instance.userInterface!.appBindings!;
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(1);
Check(!BridgeDeletionIntent.Contains(root,one)&&!BridgeDeletionIntent.Contains(root,two),"cancel writes nothing");
BridgeBulkRemoval.PlacedOwners=()=>new[]{mapOnly};
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
Check(new[]{one,two,mapOnly}.All(o=>BridgeDeletionIntent.Contains(root,o)),"all durable before map");
Check(BridgeZipExport.Invalidated.SetEquals(new[]{one, two, mapOnly}), "confirmed removal cancels concurrent exports");
Check(new FileInfo(Path.Combine(Dir(one),BridgeDeletionIntent.Marker)).Length==0,"zero byte marker");
Check(!Directory.Exists(Dir(mapOnly))&&File.Exists(BridgeDeletionIntent.Record(root,mapOnly)),"map-only outside intent");
Directory.CreateDirectory(Dir(later));
Check(!BridgeBulkRemoval.IncludesMapOwner(later),"subsequent owner not captured");
GameManager.instance.gameMode=Game.GameMode.Editor;
manager.Created=true;int mapCalls=0;
BridgeBulkRemoval.Update(()=>{mapCalls++;return 0;});
Check(mapCalls==0 && BridgeDeferredRemoval.ReadyOwners.Count==0,"confirmed bulk intent cannot run map phase while native Created prefabs remain");
manager.Created=false;
Check(!BridgeBulkRemoval.Update(()=>-1)&&BridgeDeferredRemoval.ReadyOwners.Count==0,"whole batch map barrier");
Check(new[]{one,two}.All(o=>File.ReadAllText(Path.Combine(Dir(o),"payload"))=="unaltered"),"no payload mutation");
GameManager.instance.gameMode=Game.GameMode.MainMenu;
for(int i=0;i<4;i++)BridgeBulkRemoval.Update(()=>0);
foreach(var owner in new[]{one,two,mapOnly}) { BridgeDeferredRemoval.Complete(owner,true); BridgeBulkRemoval.Completed(owner,true); }
Check(Mod.Messages.Count==1&&Mod.Messages[0]=="RemoveAllBridgesDone","verified batch shows only concise success");
BridgeBulkRemoval.Completed(one,true);BridgeBulkRemoval.Update(()=>0);
Check(Mod.Messages.Count==1,"late duplicate completion cannot repeat success");
Check(Directory.Exists(Dir(one))&&Directory.Exists(Dir(two)),"logical completion retains directories");
Game.Prefabs.NetGeometryPrefab Row(string id, string folder, string category = "Prefabs") =>
    new() { name = id, asset = new() { path = Path.Combine(Dir(folder), category, "Bridge.Prefab") } };
foreach (string id in new[] {one, one + "_Lower", one + "_Upper"})
    Check(BridgeDeferredRemoval.ExcludedPrefab(Row(id, one)), "durable marker hides each registered construction network");
Check(!BridgeDeferredRemoval.ExcludedPrefab(Row(one, later)) &&
    !BridgeDeferredRemoval.ExcludedPrefab(Row(one, one, "Dependencies")) &&
    !BridgeDeferredRemoval.ExcludedPrefab(Row("unrelated " + one, one)),
    "same-name source, dependency copy and embedded UUID stay selectable");
var originalRoot=UnityEngine.Application.persistentDataPath;
UnityEngine.Application.persistentDataPath=Path.Combine(root,"empty-batch");
Directory.CreateDirectory(Path.Combine(UnityEngine.Application.persistentDataPath,"ImportedData"));
BridgeBulkRemoval.PlacedOwners=()=>Array.Empty<string>();
int confirmations=ui.Calls;
BridgeBulkRemoval.RequestConfirmation();Check(ui.Calls==confirmations+1,"pre-deletion confirmation remains visible");ui.Reply!(0);
BridgeBulkRemoval.Update(()=>0);
Check(Mod.Messages.Count==2&&Mod.Messages[1]=="RemoveAllBridgesDone","confirmed empty batch shows same concise success");
ui.Fail=true;BridgeBulkRemoval.RequestConfirmation();ui.Fail=false;
Check(Mod.Messages.Count==3&&Mod.Messages[2]=="RemoveAllBridgesFailed","genuine confirmation error never becomes success");
UnityEngine.Application.persistentDataPath=Path.Combine(root,"residual-batch");
Directory.CreateDirectory(Path.Combine(UnityEngine.Application.persistentDataPath,"ImportedData",one));
BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);
BridgeDeferredRemoval.Complete(one,true);
BridgeBuilder.UI.BridgeBuilderUISystem.Residual=new[]{one};
BridgeBulkRemoval.Completed(one,true);
Check(Mod.Messages.Count==4&&Mod.Messages.Last()=="RemoveAllBridgesFailed","remaining management entry blocks success popup");
BridgeBuilder.UI.BridgeBuilderUISystem.Residual=Array.Empty<string>();
UnityEngine.Application.persistentDataPath=originalRoot;
int messages=Mod.Messages.Count;
BridgeDeferredRemoval.Stop();StartCheckedSession();
Check(BridgeDeferredRemoval.ReadyOwners.SetEquals(new[]{one,two,mapOnly}),"restart resumes exact intents");
Check(new[]{one,two,mapOnly}.All(o=>BridgeDeferredRemoval.IsSilent(o)),"restart is silent");
Check(Mod.Messages.Count==messages,"no startup popup");
BridgeDeferredRemoval.Complete(one,false);
Check(BridgeDeferredRemoval.Excluded(one),"failure never resurrects owner");
BridgeDeletionIntent.CommitLedger(root,two);
File.Delete(Path.Combine(Dir(two),BridgeDeletionIntent.Marker));
Check(BridgeDeletionIntent.Contains(root,two),"ledger survives partial removal of marker");
Check(BridgeDeferredRemoval.ExcludedPrefab(Row(two, two)), "startup ledger alone keeps the retained toolbar prefab unavailable");
BridgeDeletionIntent.Verify(root,two);
Check(File.ReadAllText(Path.Combine(Dir(two),"payload"))=="unaltered","ledger commit does not mutate assets");
BridgeDeletionIntent.Accept(root,one);
Check(new FileInfo(Path.Combine(Dir(one),BridgeDeletionIntent.Marker)).Length==0,"idempotent existing marker");
File.WriteAllText(Path.Combine(Dir(later),BridgeDeletionIntent.Marker),"invalid");
try { BridgeDeletionIntent.Accept(root,later); throw new Exception("bad marker accepted"); } catch(IOException) { checks++; }
Check(File.ReadAllText(Path.Combine(Dir(later),BridgeDeletionIntent.Marker))=="invalid","bad marker never truncated");
try { BridgeDeletionIntent.Accept(root,"../outside"); throw new Exception("traversal accepted"); } catch(InvalidDataException) { checks++; }
Check(!Directory.GetFiles(root,"*",SearchOption.AllDirectories).Any(p=>p.EndsWith(".ps1")||p.EndsWith(".exe")),"no external executors");
using(var held=new FileStream(Path.Combine(Dir(two),"payload"),FileMode.Open,FileAccess.Read,FileShare.None))
{
    try { BridgeDeletionIntent.Cleanup(root,two); throw new Exception("locked payload removed"); } catch(IOException) { checks++; }
    Check(File.Exists(BridgeDeletionIntent.Record(root,two)),"failed recursive cleanup retains outside ledger");
}
BridgeDeletionIntent.Cleanup(root,two);
Check(!Directory.Exists(Dir(two))&&!File.Exists(BridgeDeletionIntent.Record(root,two)),"physical absence precedes clearing ledger");
BridgeDeletionIntent.Cleanup(root,one);
Check(!Directory.Exists(Dir(one)),"whole-directory primitive removes confirmed owner");
BridgeDeletionIntent.Cleanup(root,mapOnly);
Check(!File.Exists(BridgeDeletionIntent.Record(root,mapOnly)),"map-only absent directory completes after logical caller gate");
Check(Directory.Exists(Dir(later)),"unconfirmed/corrupt marker owner preserved");
BridgeDeferredRemoval.WorldChanging();
BridgeDeletionIntent.Accept(root, mapOnly);
Directory.CreateDirectory(Path.Combine(Dir(mapOnly), "Prefabs"));
var restored = Path.Combine(Dir(mapOnly), "Prefabs", "Bridge.Prefab");
File.WriteAllText(restored, "restored original owner");
try { BridgeDeletionIntent.Cleanup(root, mapOnly); throw new Exception("stale ledger deleted restored UUID"); }
catch (IOException) { checks++; }
Check(File.ReadAllText(restored) == "restored original owner" && BridgeDeletionIntent.Contains(root, mapOnly)
    && !File.Exists(Path.Combine(Dir(mapOnly),BridgeDeletionIntent.Marker)), "ledger preserves unmarked reinstallation for review");
try { BridgeDeferredRemoval.Schedule(mapOnly); throw new Exception("schedule reauthorized stale intent"); }
catch (IOException) { checks++; }
Check(!BridgeDeferredRemoval.Pending(mapOnly), "failed rescheduling stays out of the retirement queue");
BridgeDeletionIntent.Accept(root, mapOnly);
using (var held = new FileStream(restored, FileMode.Open, FileAccess.Read, FileShare.None))
{
    try { BridgeDeletionIntent.Cleanup(root, mapOnly); throw new Exception("locked restored owner removed"); }
    catch (IOException) { checks++; }
    Check(File.Exists(Path.Combine(Dir(mapOnly), BridgeDeletionIntent.Marker)), "marker survives interrupted payload cleanup");
}
BridgeDeletionIntent.Cleanup(root, mapOnly);
Check(!Directory.Exists(Dir(mapOnly)), "fresh confirmation can retire a restored owner");
UnityEngine.Application.persistentDataPath=Path.Combine(root, "transition");
Directory.CreateDirectory(Path.Combine(UnityEngine.Application.persistentDataPath, "ImportedData", one));
Directory.CreateDirectory(Path.Combine(UnityEngine.Application.persistentDataPath, "ImportedData", two));
GameManager.instance.gameMode = Game.GameMode.Game;
BridgeDeferredRemoval.WorldChanging();
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
Check(BridgeDeferredRemoval.CanEditMap(one), "active confirmation applies to the current world");
BridgeBulkRemoval.WorldChanging(); BridgeDeferredRemoval.WorldChanging(); BridgeDeferredRemoval.Resume();
Check(!BridgeDeferredRemoval.CanEditMap(one) && !BridgeDeferredRemoval.Pending(one),
    "transition revokes map consent and prevents silent work bypassing the batch barrier");
int transitions = Mod.Messages.Count;
BridgeBulkRemoval.Update(() => -1);
Check(BridgeRuntimeRequests.Requests.Count == 0, "new world must pass its own barrier");
for (int i=0; i<2; i++)
{
    BridgeBulkRemoval.Update(() => 0);
    var request = BridgeRuntimeRequests.Requests.Dequeue();
    Check(BridgeBulkRemoval.Authorizes(request.RemovalBatch,request.PrefabName), "current batch owns its request");
    BridgeDeferredRemoval.Schedule(request.PrefabName);
    Check(BridgeDeferredRemoval.IsSilent(request.PrefabName), "old-world completion stays silent per owner");
    BridgeDeferredRemoval.Complete(request.PrefabName, true);
    BridgeBulkRemoval.Completed(request.PrefabName, true);
}
Check(Mod.Messages.Count == transitions + 1 && Mod.Messages.Last()=="RemoveAllBridgesDone", "silent completions close the batch once");
BridgeBulkRemoval.Update(()=>0);
Check(BridgeDeferredRemoval.ReadyOwners.Count == 0 && BridgeRuntimeRequests.Requests.Count == 0,"no completed owner replay");
BridgeDeferredRemoval.WorldChanging();
BridgeDeferredRemoval.Prepare(one);
BridgeDeferredRemoval.Schedule(one);
BridgeDeferredRemoval.Complete(one, false);
BridgeDeferredRemoval.WorldChanging(); BridgeDeferredRemoval.Resume();
Check(!BridgeDeferredRemoval.Pending(one) && BridgeDeferredRemoval.Pending(two)
    && !BridgeDeferredRemoval.CanEditMap(two), "failed owner stays stopped while independent intent resumes without map permission");
var rollbackRoot = UnityEngine.Application.persistentDataPath = Path.Combine(root, "rollback");
var restoredDir = Directory.CreateDirectory(Path.Combine(rollbackRoot, "ImportedData", one, "Prefabs"));
var originalPrefab = Path.Combine(restoredDir.FullName, "Bridge.Prefab");
File.WriteAllText(originalPrefab, "original");
BridgeDeferredRemoval.Prepare(one);
BridgeDeferredRemoval.Schedule(one);
BridgeDeferredRemoval.Complete(one, false);
BridgeDeferredRemoval.Prepare(mapOnly);
BridgeDeferredRemoval.Complete(mapOnly, false);
Check(!BridgeDeletionIntent.Contains(rollbackRoot,one) && !BridgeDeletionIntent.Contains(rollbackRoot,mapOnly),
    "preflight refusal rolls back only fresh marker and map-only record");
Check(BridgeDeferredRemoval.FailureStatus(one, "DeleteUnsafe") == "DeleteUnsafe", "rolled back refusal reports failure");
BridgeDeferredRemoval.Prepare(one);
Check(!BridgeDeferredRemoval.PendingMenuHides.Contains(one), "earlier cancellation cannot hide a retry before preflight");
BridgeDeferredRemoval.Complete(one, false);
BridgeDeferredRemoval.Stop(); StartCheckedSession();
Check(!BridgeDeferredRemoval.Pending(one) && !BridgeDeferredRemoval.Pending(mapOnly)
    && File.ReadAllText(originalPrefab) == "original", "a refused preflight cannot delete the bridge on restart");
BridgeDeferredRemoval.Prepare(one);
BridgeDeferredRemoval.BeginMutation(one);
BridgeDeferredRemoval.Complete(one, false);
Check(BridgeDeletionIntent.Contains(rollbackRoot,one)
    && BridgeDeferredRemoval.FailureStatus(one, "DeleteUnsafe") == "DeletePending",
    "post-mutation failure retains durable intent and reports pending cleanup");
BridgeDeferredRemoval.Prepare(one);
BridgeDeferredRemoval.Complete(one, false);
Check(BridgeDeletionIntent.Contains(rollbackRoot,one), "refused retry never revokes pre-existing consent");
BridgeDeferredRemoval.Stop(); StartCheckedSession();
Check(BridgeDeferredRemoval.Pending(one) && !BridgeDeferredRemoval.CanEditMap(one),
    "restart resumes durable intent without permission to edit the new world");
Check(BridgeDeferredRemoval.PendingMenuHides.Contains(one), "resume also schedules hiding without map permission");
var retainedMarker = Path.Combine(restoredDir.Parent!.FullName,BridgeDeletionIntent.Marker);
File.WriteAllText(originalPrefab,"newly restored");
File.SetLastWriteTimeUtc(originalPrefab,File.GetLastWriteTimeUtc(retainedMarker).AddMinutes(1));
try { BridgeDeletionIntent.Cleanup(rollbackRoot,one); throw new Exception("stale marker deleted a changed owner"); }
catch (IOException) { checks++; }
Check(File.Exists(retainedMarker) && File.ReadAllText(originalPrefab) == "newly restored",
    "newer root prefab blocks cleanup even when the old marker remains");
var oldTime = File.GetLastWriteTimeUtc(retainedMarker);
BridgeDeletionIntent.Accept(rollbackRoot, one);
Check(File.GetLastWriteTimeUtc(retainedMarker) == oldTime, "automatic rediscovery cannot refresh stale consent");
BridgeDeferredRemoval.Prepare(one);
BridgeDeferredRemoval.Verify(one);
File.WriteAllText(originalPrefab, "another restored owner");
File.SetLastWriteTimeUtc(originalPrefab, oldTime.AddMinutes(1));
try { BridgeDeferredRemoval.Verify(one); throw new Exception("clock-skew exception accepted another restore"); }
catch (IOException) { checks++; }
BridgeDeferredRemoval.Complete(one, false);
Check(File.GetLastWriteTimeUtc(retainedMarker) == oldTime, "failed confirmation restores the previous stale timestamp");
File.SetLastWriteTimeUtc(originalPrefab, DateTime.UtcNow);
File.SetLastWriteTimeUtc(retainedMarker, DateTime.UtcNow.AddMinutes(-3));
BridgeDeferredRemoval.Prepare(one);
BridgeDeferredRemoval.Verify(one);
BridgeDeferredRemoval.BeginMutation(one);
BridgeDeferredRemoval.Complete(one, true);
BridgeShutdownCleanup.LogicallyCompleted(one);
Check(BridgeShutdownCleanup.CurrentCompletion(one), "completed explicit retry authorizes its own shutdown record");
BridgeDeletionIntent.ResetConfirmations();
BridgeDeletionIntent.Verify(rollbackRoot, one);
var cid = originalPrefab + ".cid";
File.WriteAllText(cid, "restored");
File.SetLastWriteTimeUtc(retainedMarker, DateTime.UtcNow.AddMinutes(-2));
try { BridgeDeletionIntent.Cleanup(rollbackRoot, one); throw new Exception("restored CID used old consent"); }
catch (IOException) { checks++; }
BridgeDeferredRemoval.Prepare(one);
Check(!BridgeShutdownCleanup.CurrentCompletion(one), "an earlier completion cannot authorize a newly confirmed owner");
BridgeDeferredRemoval.Verify(one);
BridgeDeferredRemoval.Complete(one, true);
BridgeShutdownCleanup.LogicallyCompleted(one);
Check(BridgeShutdownCleanup.CurrentCompletion(one), "fresh verified retirement permits cleanup");
BridgeDeletionIntent.Cleanup(rollbackRoot, one);
Check(!Directory.Exists(restoredDir.Parent!.FullName), "explicit renewal permits physical cleanup after logical completion");
BridgeDeferredRemoval.Prepare(mapOnly);
var replaced = BridgeDeletionIntent.Record(rollbackRoot,mapOnly);
File.SetLastWriteTimeUtc(replaced, File.GetLastWriteTimeUtc(replaced).AddMinutes(1));
BridgeDeferredRemoval.Complete(mapOnly, false);
Check(File.Exists(replaced), "rollback cannot delete a substituted receipt");
BridgeDeferredRemoval.Stop();
var requestsRoot = UnityEngine.Application.persistentDataPath = Path.Combine(root, "overlapping-requests");
var firstDirectory = Directory.CreateDirectory(Path.Combine(requestsRoot, "ImportedData", one)).FullName;
var secondDirectory = Directory.CreateDirectory(Path.Combine(requestsRoot, "ImportedData", two)).FullName;
var badMarker = Path.Combine(secondDirectory, BridgeDeletionIntent.Marker);
StartCheckedSession();
GameManager.instance.gameMode = Game.GameMode.Game;
BridgeRuntimeRequests.Requests.Clear();
BridgeDeferredRemoval.Prepare(one);
BridgeDeferredRemoval.Remember(one, "prior single", 4);
File.WriteAllText(badMarker, "malformed");
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
Check(BridgeBulkRemoval.ActiveBatch == 0 && BridgeDeferredRemoval.Excluded(one)
    && BridgeDeferredRemoval.CanContinue(one) && BridgeBulkRemoval.Authorizes(0,one)
    && BridgeDeferredRemoval.Result(one).Name == "prior single" && File.ReadAllText(badMarker) == "malformed",
    "a failed bulk admission cannot revoke the earlier queued single or change malformed records");
BridgeDeferredRemoval.Complete(one, false);
Check(!BridgeDeferredRemoval.Excluded(one), "the earlier single retains its own right to cancel");
File.Delete(badMarker);
BridgeDeferredRemoval.Prepare(one);
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
var dismissedBatch = BridgeBulkRemoval.ActiveBatch;
Check(!BridgeBulkRemoval.Authorizes(0, one), "a dequeued single waits for the active bulk barrier");
BridgeBulkRemoval.Update(() => throw new IOException("batch preflight"));
BridgeDeferredRemoval.CompleteBatch(one, dismissedBatch);
Check(BridgeRuntimeRequests.Requests.Count == 1 && BridgeRuntimeRequests.Requests.Dequeue().RemovalBatch == 0
    && BridgeBulkRemoval.Authorizes(0, one) && BridgeDeferredRemoval.Excluded(one)
    && !BridgeDeferredRemoval.Excluded(two), "failed batch resumes one displaced request and cancels only its own marker");
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
BridgeBulkRemoval.Update(() => 0);
Check(BridgeRuntimeRequests.Requests.Dequeue().PrefabName == one && !BridgeBulkRemoval.Authorizes(0, one),
    "a displaced single cannot cross the running batch barrier");
BridgeDeferredRemoval.Complete(one, false);
BridgeBulkRemoval.Completed(one, false);
Check(BridgeRuntimeRequests.Requests.Count == 0 && BridgeBulkRemoval.ActiveBatch != 0,
    "first owner callback cannot resume a single before the remaining batch finishes");
BridgeBulkRemoval.Update(() => 0);
Check(BridgeRuntimeRequests.Requests.Dequeue().PrefabName == two, "second owner remains eligible after the first refusal");
BridgeBulkRemoval.Completed(two, false);
Check(BridgeRuntimeRequests.Requests.Count == 1 && BridgeRuntimeRequests.Requests.Dequeue().RemovalBatch == 0
    && BridgeBulkRemoval.Authorizes(0, one), "duplicate failure paths leave exactly one original single after the barrier");
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
BridgeBulkRemoval.WorldChanging(); BridgeDeferredRemoval.WorldChanging();
BridgeBulkRemoval.Update(() => throw new IOException("other city still has a placed bridge"));
Check(!BridgeBulkRemoval.Authorizes(0,one) && !BridgeDeferredRemoval.CanEditMap(one)
    && BridgeRuntimeRequests.Requests.Count == 0 && BridgeDeferredRemoval.Excluded(one) && BridgeDeferredRemoval.Excluded(two),
    "cross-world failure never revives old map permission or revokes old intent");
var restoredRoot = Path.Combine(Directory.CreateDirectory(Path.Combine(firstDirectory, "Prefabs")).FullName, "Bridge.Prefab");
File.WriteAllText(restoredRoot, "restored");
var previousIntent = Path.Combine(firstDirectory, BridgeDeletionIntent.Marker);
File.SetLastWriteTimeUtc(previousIntent, DateTime.UtcNow.AddMinutes(-1));
var previousTime = File.GetLastWriteTimeUtc(previousIntent);
File.WriteAllText(badMarker, "bad");
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
Check(File.GetLastWriteTimeUtc(previousIntent) == previousTime && !BridgeDeferredRemoval.CanEditMap(one),
    "second owner refusal restores the previous stale timestamp on the first owner");
try { BridgeDeletionIntent.Verify(requestsRoot, one); throw new Exception("failed batch authorized a restored owner"); }
catch (IOException) { checks++; }
File.Delete(badMarker);
BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
BridgeDeferredRemoval.Verify(one);
Check(BridgeDeferredRemoval.CanEditMap(one) && File.GetLastWriteTimeUtc(previousIntent) > previousTime,
    "new explicit batch renews the restored owner only after fresh confirmation");
BridgeBulkRemoval.Update(() => throw new IOException("refuse before mutation"));
BridgeDeferredRemoval.Stop();
RestorationChecks.Run(Path.Combine(root, "restore-evidence"), one, Check);
SaveNotificationChecks.Run(Check);
UnityEngine.Application.persistentDataPath=originalRoot;
GameManager.instance.gameMode=Game.GameMode.Other;
Check(!BridgePrefabRetirement.Ready(manager,prefabs),"WorldReady before first native boot passes is not a loaded context");
GameManager.instance.gameMode=Game.GameMode.MainMenu;manager.Created=true;
Check(!BridgePrefabRetirement.Ready(manager,prefabs),"Created prefab blocks retirement in a menu too");
manager.Created=false;manager.Updated=true;
Check(!BridgePrefabRetirement.Ready(manager,prefabs),"Updated prefab blocks retirement");
manager.Updated=false;prefabs.Queue();
Check(!BridgePrefabRetirement.Ready(manager,prefabs),"queued replacement blocks retirement before it creates an entity");
prefabs.Drain();
foreach(var mode in new[]{Game.GameMode.MainMenu,Game.GameMode.Game,Game.GameMode.Editor}) {
 GameManager.instance.gameMode=mode;
 Check(BridgePrefabRetirement.Ready(manager,prefabs),"initialized native context admits retirement: "+mode);
}
// Minimal reproduction of native RemovePrefab's sentinel and Created initializer lookup.
var table=new List<string>{"bridge","Ground Cable Section1"};int index=0;manager.Created=true;
void Remove(){index=-1000000000;table.RemoveAt(table.Count-1);}
void Initialize(){_ = table[index];manager.Created=false;}
try{Remove();Initialize();throw new Exception("Old ordering did not reproduce invalid prefab index");}catch(ArgumentOutOfRangeException){checks++;}
table=new List<string>{"bridge","Ground Cable Section1"};index=0;
Initialize();Check(table[index]=="bridge"&&table.Contains("Ground Cable Section1"),"catalogue hiding preserves native indices");
Check(BridgePrefabRetirement.Ready(manager,prefabs),"native completion releases pending work without a timed delay");
// Exercise the production event observer against native lifecycle doubles.
UnityEngine.Application.dataPath=Path.Combine(root,"PlayerData");
Directory.CreateDirectory(UnityEngine.Application.dataPath);
File.WriteAllText(Path.Combine(UnityEngine.Application.dataPath,"boot.config"),"single-instance=\n");
var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
var hook=typeof(BridgeShutdownCleanup);
HashSet<string> Done()=>(HashSet<string>)hook.GetField("Completed",flags)!.GetValue(null)!;
string ShutdownLog()=>File.ReadAllText(Path.Combine(root,"Logs","BridgeBuilder.Deletion.Shutdown.log"));
void BeginShutdown(Action? checkMap = null){
 GameManager.instance=new(); Colossal.IO.AssetDatabase.AssetDatabase.global=new();Colossal.IO.AssetDatabase.AssetDatabase.exists=true;
 Colossal.TaskManager.instance=new();Unity.Entities.World.All.Clear();
 BridgeShutdownCleanup.Start();BridgeShutdownCleanup.LogicallyCompleted(later, checkMap);
 GameManager.instance.state=GameManager.State.Quitting;BridgeShutdownCleanup.DisposingMod();
}
BridgeShutdownCleanup.Start();BridgeShutdownCleanup.Start();
Check(UnityEngine.Application.Subscribers==1,"initialization subscribes once without Harmony");
BridgeShutdownCleanup.LogicallyCompleted(later);BridgeShutdownCleanup.WorldChanging();
Check(Done().Count==0,"world transition invalidates prior completion");
BridgeShutdownCleanup.DisposingMod();
Check(UnityEngine.Application.Subscribers==0,"non-shutdown mod unload removes event and never deletes");
int mapChecks=0;
BeginShutdown(() => { mapChecks++; BridgeShutdownCleanup.Rechecking(later); });
Check(mapChecks==1 && !BridgeShutdownCleanup.CurrentCompletion(later) && Directory.Exists(Dir(later)),
    "a late map reference revokes eligibility while the world is readable, without touching files");
BridgeShutdownCleanup.DisposingMod();
Check(mapChecks==1, "the map callback is not retained into subsequent teardown stages");
BeginShutdown(() => throw new IOException("unreadable world"));
Check(!BridgeShutdownCleanup.CurrentCompletion(later) && Directory.Exists(Dir(later)),
    "loss of the last readable-world observation cannot authorize cleanup");
Check(ShutdownLog().Contains("unreadable world"), "shutdown diagnostics keep the original map observation failure");
using (File.Open(Path.Combine(root, "Logs", "BridgeBuilder.Deletion.Shutdown.log"),
    FileMode.Open, FileAccess.ReadWrite, FileShare.None))
{
    BeginShutdown(() => BridgeShutdownCleanup.Rechecking(later));
    Check(!BridgeShutdownCleanup.CurrentCompletion(later), "locked diagnostics cannot bypass the map recheck");
    GameManager.instance.state = GameManager.State.Terminated;
    UnityEngine.Application.QuitEvent();
    Check(Directory.Exists(Dir(later)) && Done().Count == 0 && UnityEngine.Application.Subscribers == 0,
        "locked shutdown journal neither escapes the callback nor releases pending files");
}
BeginShutdown();BridgeShutdownCleanup.WorldChanging();
Check(Done().Contains(later),"committed shutdown retains logical completion");
BridgeDeferredRemoval.Stop();
Check(BridgeShutdownCleanup.CurrentCompletion(later), "normal disposal preserves a completed owner's cleanup gate");
Check(UnityEngine.Application.Subscribers==1,"event retained after mod disposal");
GameManager.instance.state=GameManager.State.Terminated;
UnityEngine.Application.QuitEvent();
Check(ShutdownLog().Contains("databaseDisposed=False"),"terminal state alone cannot authorize cleanup with live database");
Check(Directory.Exists(Dir(later))&&Done().Count==0,"failed shutdown keeps files and consumes observer once");
var once=ShutdownLog().Length;UnityEngine.Application.QuitEvent();
Check(ShutdownLog().Length==once,"repeated event cannot retry cleanup");
BeginShutdown();Colossal.IO.AssetDatabase.AssetDatabase.global.Dispose();
GameManager.instance.state=GameManager.State.Terminated;
UnityEngine.Application.QuitEvent();
Check(ShutdownLog().Contains("terminal=True; databaseDisposed=True; nativeDrain=True; worldsDisposed=True"),"complete native release admitted up to process exclusion");
Check(Directory.Exists(Dir(later)),"non-game test host cannot authorize production cleanup");
foreach(var pending in new[]{new TaskCompletionSource<bool>().Task,Task.FromException(new IOException("native task failure"))}){
 BeginShutdown();Colossal.TaskManager.instance.taskQueue.Completion=pending;
 Colossal.IO.AssetDatabase.AssetDatabase.global.Dispose();GameManager.instance.state=GameManager.State.Terminated;
 UnityEngine.Application.QuitEvent();Check(ShutdownLog().Split('\n').Last(l=>l.Contains("Final Unity quit event;")).Contains("nativeDrain=False"),"incomplete/faulted queue remains pending without blocking event");
 Check(Directory.Exists(Dir(later)),"failed native drain cannot delete files");
}
BeginShutdown();Unity.Entities.World.All.Add(new(){IsCreated=true});
Colossal.IO.AssetDatabase.AssetDatabase.global.Dispose();GameManager.instance.state=GameManager.State.Terminated;
UnityEngine.Application.QuitEvent();Check(ShutdownLog().Contains("worldsDisposed=False"),"live ECS world blocks cleanup");
BeginShutdown();Colossal.TaskManager.instance.taskRegistry["late"]=Task.CompletedTask;
Colossal.IO.AssetDatabase.AssetDatabase.global.Dispose();GameManager.instance.state=GameManager.State.Terminated;
UnityEngine.Application.QuitEvent();Check(Directory.Exists(Dir(later)),"uncleared native registry keeps files");
BeginShutdown();
var unfinished=new TaskCompletionSource<bool>();Colossal.TaskManager.instance.taskRegistry["captured"]=unfinished.Task;
BridgeShutdownCleanup.DisposingMod();Colossal.TaskManager.instance.taskRegistry.Clear();
Colossal.IO.AssetDatabase.AssetDatabase.global.Dispose();GameManager.instance.state=GameManager.State.Terminated;
UnityEngine.Application.QuitEvent();
Check(ShutdownLog().Split('\n').Last(l=>l.Contains("Final Unity quit event;")).Contains("nativeDrain=False"),"clearing registry cannot hide unfinished captured task");
BeginShutdown();Colossal.IO.AssetDatabase.AssetDatabase.global.Dispose();
UnityEngine.Application.QuitEvent();
Check(ShutdownLog().Split('\n').Last(l=>l.Contains("Final Unity quit event;")).Contains("terminal=False"),"event before captured manager termination cannot authorize deletion");
Check(BridgeShutdownCleanup.Eligible(true,true,true,true,false),"all verified lifecycle conditions admit cleanup");
Check(!BridgeShutdownCleanup.Eligible(false,true,true,true,false),"missing logical completion blocks cleanup");
Check(!BridgeShutdownCleanup.Eligible(true,false,true,true,false),"failed native release blocks cleanup");
Check(!BridgeShutdownCleanup.Eligible(true,true,false,true,false),"live worlds block cleanup");
Check(!BridgeShutdownCleanup.Eligible(true,true,true,false,false),"missing native single-instance restriction blocks cleanup");
Check(!BridgeShutdownCleanup.Eligible(true,true,true,true,true),"observable competing player blocks cleanup");
MixedLayoutChecks.Run(Path.Combine(root, "mixed-layout"), Check);
// Check production disposal order. A normal empty exit needs no journal. An
// interrupted batch must survive disposal of the native logger until final quit.
foreach (string scenario in new[] { "empty-exit", "interrupted-exit", "interrupted-save" })
{
    bool interrupted = scenario != "empty-exit";
    string path = Path.Combine(root, scenario);
    UnityEngine.Application.persistentDataPath = path;
    GameManager.instance = new();
    Colossal.IO.AssetDatabase.AssetDatabase.global = new();
    Colossal.IO.AssetDatabase.AssetDatabase.exists = true;
    Colossal.TaskManager.instance = new();
    Unity.Entities.World.All.Clear();
    StartCheckedSession();
    BridgeShutdownCleanup.Start();
    if (interrupted)
    {
        BridgeBulkRemoval.NativeReady = () => true;
        Check(BridgeBulkRemoval.RequestSelection(new[] {one, two}, "selection", () => true),
            "select interrupted map-only owners");
        GameManager.instance.userInterface!.appBindings!.Reply!(0);
        Check(BridgeBulkRemoval.ActiveBatch != 0, "batch admitted before normal exit");
        if (scenario == "interrupted-save") GameManager.instance.Saving(true);
    }
    GameManager.instance.state = GameManager.State.Quitting;
    BridgeShutdownCleanup.DisposingMod();
    BridgeBulkRemoval.Stop();
    BridgeDeferredRemoval.Stop();
    GameManager.instance.state = GameManager.State.Terminated;
    UnityEngine.Application.QuitEvent();
    string log = Path.Combine(path, "Logs", "BridgeBuilder.Deletion.Shutdown.log");
    if (!interrupted)
        Check(!File.Exists(log), "an empty exit does not create a shutdown journal");
    else
    {
        var line = File.ReadAllLines(log).Single(l => l.Contains("session ended before verification"));
        Check(line.Contains("remainingCount=2") && line.Contains(one) && line.Contains(two)
            && BridgeDeletionIntent.Contains(path, one) && BridgeDeletionIntent.Contains(path, two),
            "interrupted batch retains both pending intents and records both owners exactly once");
        if (scenario == "interrupted-save")
            Check(File.ReadAllText(log).Contains("Serialization still active"),
                "a failed shutdown gate retains its reason and the interruption record");
    }
}
Console.WriteLine($"PASS {checks} checks; production intent/deferred/bulk/shutdown sources with native lifecycle doubles. Fixture retained: {root}");
