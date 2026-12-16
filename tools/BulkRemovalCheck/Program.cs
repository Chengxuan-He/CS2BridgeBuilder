using BridgeBuilder;
using BridgeBuilder.Runtime;
using BridgeBuilder.UI;
using Game.SceneFlow;
void Check(bool ok,string why){if(!ok)throw new Exception(why);}
var sandbox=args.Length==2?Path.GetFullPath(args[0]):Path.Combine(Path.GetTempPath(),"BBBulk-"+Guid.NewGuid());
if(Directory.Exists(sandbox)) throw new Exception("Use a new test directory");
UnityEngine.Application.persistentDataPath=sandbox;
var owner="b11111111-2222-3333-4444-555555555555";
var second="b22222222-2222-3333-4444-555555555555";
var imported=Path.Combine(sandbox,"ImportedData");
var ui=GameManager.instance.userInterface!.appBindings!;
try {
 BridgeBulkRemoval.NativeReady=()=>true;
 BridgeBulkRemoval.PlacedOwners=()=>Array.Empty<string>();
 BridgeDeferredRemoval.Initialize();
 BridgeDeferredRemoval.MappingsReady();
 BridgeDeferredRemoval.Resume();
 for (int i = 0; i < 500; i++)
     BridgeBulkRemoval.Update(() => throw new Exception("idle map query"));
 Check(BridgeBuilderUISystem.Verifications == 0 && Mod.Log.Lines.Count == 0 && ui.Calls == 0,
     "idle removal has no UI verification or error output");
 GameManager.instance.Saving(true); Check(BridgeDeferredRemoval.Saving,"Native save start observed");
 GameManager.instance.Saving(false); Check(!BridgeDeferredRemoval.Saving,"Native save end observed");
 var serializer = new Game.Serialization.SaveGameSystem { Enabled = true };
 Unity.Entities.World.DefaultGameObjectInjectionWorld = new Unity.Entities.World { IsCreated = true, Save = serializer };
 Check(BridgeDeferredRemoval.Saving, "editor serialization without a save UI notification blocks mutation");
 GameManager.instance.Saving(false); GameManager.instance.Saving(true); GameManager.instance.Saving(true);
 serializer.Enabled = false;
 GameManager.instance.Saving(false); Check(BridgeDeferredRemoval.Saving, "overlapping saves keep the gate closed");
 GameManager.instance.Saving(false); Check(!BridgeDeferredRemoval.Saving, "completion releases the gate");
 foreach(var path in new string?[]{null,""," ",Path.Combine(imported,second,"Road.Surface"),Path.Combine(imported,owner+"-suffix","Road.Surface")})
  Check(BridgeOwnedDirectoryRemoval.AssetPath(sandbox,owner,path)==null,"pathless and foreign assets excluded before normalization");
 var ownedSurface=Path.Combine(imported,owner,"Appearance","Road.Surface");
 Check(BridgeOwnedDirectoryRemoval.AssetPath(sandbox,owner,ownedSurface)==Path.GetFullPath(ownedSurface),"owned nested surface selected even before file exists");
 Check(BridgeOwnedDirectoryRemoval.AssetPath(sandbox,owner,@"\\?\"+ownedSurface)==Path.GetFullPath(ownedSurface),"extended native path ownership preserved");
 var relative = "ImportedData/" + owner + "/Prefabs/Bridge.Prefab";
 NetworkOwnershipChecks.Run(sandbox, owner, second, relative, Check);
 foreach (var name in new[]{owner, owner + "_Lower", owner + "_Upper"})
     Check(BridgeOwnedDirectoryRemoval.NetworkRoot(sandbox, owner, name, relative), "exact network root " + name);
 Check(!BridgeOwnedDirectoryRemoval.NetworkRoot(sandbox, owner, owner + "_Section", relative)
     && !BridgeOwnedDirectoryRemoval.NetworkRoot(sandbox, owner, owner, relative.Replace("/Prefabs/", "/Dependencies/"))
     && !BridgeOwnedDirectoryRemoval.NetworkRoot(sandbox, owner, owner, relative.Replace(owner, second)),
     "shared sections, dependency snapshots and foreign owners are preserved");
 foreach(var id in new[]{owner,second}) {var dir=Path.Combine(imported,id);Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"bad.Prefab"),"no metadata");}
 foreach (var name in new[]{"prefix-"+owner,owner+"_Dependencies",owner+"-suffix","nested",
              owner+"_Upper",owner+"_Lower","b+1234567-1234-5678-1111-222222222222",
              "b0x012345-1234-5678-1111-222222222222"}) {
  var dir=Path.Combine(imported,name);Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"keep"),"keep");
  try { BridgeRemovalFiles.Match(sandbox,name); throw new Exception("Invalid owner accepted: "+name); }
  catch (InvalidDataException) { }
 }
 Directory.CreateDirectory(Path.Combine(imported,"nested",owner));
 Check(BridgeOwnedDirectoryRemoval.Owners(sandbox).Order().SequenceEqual(new[]{owner,second}.Order()),"only exact immediate owner directories selected");
 try { BridgeDeferredRemoval.Prepare("../outside"); throw new Exception("Traversal accepted"); } catch(InvalidDataException) { }
 var unrelated=Path.Combine(imported,"other.txt");File.WriteAllText(unrelated,"keep");
 GameManager.instance.isGameLoading=true;
 GameManager.instance.userInterface!.appBindings=null;
 BridgeBulkRemoval.RequestConfirmation();Check(ui.Calls==0,"request retained before bindings exist");
 GameManager.instance.userInterface.appBindings=ui; BridgeBulkRemoval.Update(()=>0);
 Check(ui.Calls==1,"confirmation available during loading"); ui.Reply!(1);
 GameManager.instance.isGameLoading=false; int mapCalls=0; BridgeBulkRemoval.Update(()=>++mapCalls);
 Check(mapCalls==0 && Directory.Exists(Path.Combine(imported,owner)) && Directory.Exists(Path.Combine(imported,second)),"cancel changes neither map nor files");
 GameManager.instance.gameMode=Game.GameMode.Editor;
 bool Choose(bool current=true) => BridgeBulkRemoval.RequestSelection([owner,owner],"selected",()=>current);
 Check(!BridgeBulkRemoval.RequestSelection([],"empty",()=>true),"empty cannot mean all");
 Check(Choose() && !Choose() && !BridgeDeletionIntent.Contains(sandbox,owner),"no intent before confirmation");
 var cancel=ui.Reply!; cancel(1); cancel(0);
 Check(BridgeBulkRemoval.ActiveBatch==0 && !BridgeDeletionIntent.Contains(sandbox,owner),"cancel and late reply ignored");
 Check(Choose(false),"open stale selection"); ui.Reply!(0);
 Check(BridgeBulkRemoval.ActiveBatch==0 && !BridgeDeletionIntent.Contains(sandbox,owner),"stale selection aborted");
 Check(Choose(),"open selection before saving");
 GameManager.instance.Saving(true);ui.Reply!(0);GameManager.instance.Saving(false);
 Check(Mod.Messages.Last()=="DeleteSelectionBusy" && BridgeBulkRemoval.ActiveBatch==0 &&
     !BridgeDeletionIntent.Contains(sandbox,owner),"saving during approval does not report a missing bridge or record intent");
 Check(Choose(),"open before world change");
 var oldApproval=ui.Reply!;var initialCalls=ui.Calls;BridgeBulkRemoval.WorldChanging();oldApproval(0);
 BridgeBulkRemoval.Update(()=>throw new Exception("old selection reached another world"));
 Check(ui.Calls==initialCalls && BridgeBulkRemoval.ActiveBatch==0,"no conversion into remove-all after world switch");
 BridgeBulkRemoval.PlacedOwners=()=>throw new Exception("must not enumerate all placed owners");
 Check(Choose(),"open selected deletion");ui.Reply!(0);
 Check(BridgeBulkRemoval.Targets.SequenceEqual(new[]{owner}) && BridgeDeletionIntent.Contains(sandbox,owner)
    && !BridgeDeletionIntent.Contains(sandbox,second),"exact consent and no additional owners");
 int beforeCheck = BridgeBuilderUISystem.Verifications;
 BridgeBulkRemoval.Update(()=>throw new IOException("selected preflight refused"));
 Check(BridgeBuilderUISystem.Verifications == beforeCheck && Mod.Log.Lines.Last().Contains(owner)
     && Mod.Log.Lines.Last().Contains("selected preflight refused"),
     "preflight diagnostics use the rollback result without a UI query");
 Check(!BridgeDeletionIntent.Contains(sandbox,owner) && !BridgeDeletionIntent.Contains(sandbox,second),"selected preflight rollback");
 Check(Mod.Messages.Last()=="RemoveAllBridgesFailed","selected failure retains its notice");
 GameManager.instance.gameMode=Game.GameMode.MainMenu;
 foreach (bool lateNetwork in new[]{true,false})
 {
     var committed = new List<string>();
     void Commit(IReadOnlyList<string> ids)
     {
         if (lateNetwork) throw new IOException("late network");
         committed.AddRange(ids);
     }
     Check(BridgeBulkRemoval.RequestSelection([owner,second],"selected",()=>true),"reconfirm selected owners");
     ui.Reply!(0);
     BridgeBulkRemoval.Update(()=>0); BridgeBulkRemoval.Update(()=>0);
     int before=Mod.Messages.Count;
     BridgeDeferredRemoval.Complete(owner,true); BridgeBulkRemoval.Completed(owner,true,Commit);
     Check(committed.Count==0 && Mod.Messages.Count==before,"first owner cannot authorize shutdown on its own");
     beforeCheck = BridgeBuilderUISystem.Verifications;
     BridgeDeferredRemoval.Complete(second,true); BridgeBulkRemoval.Completed(second,true,Commit);
     Check(BridgeBuilderUISystem.Verifications == beforeCheck + 1,
         "terminal map result never triggers another management pass");
     if (lateNetwork)
         Check(committed.Count==0 && Mod.Messages.Count==before+1 && Mod.Messages.Last()=="DeletePending"
             && Mod.Log.Lines.Last().Contains("remainingCount=2") && !BridgeDeferredRemoval.CanContinue(owner)
             && !BridgeDeferredRemoval.CanContinue(second),"late map references retain all work for explicit retry");
     else
         Check(committed.SequenceEqual(new[]{owner,second}) && Mod.Messages.Count==before,
             "a verified management selection commits once without a success popup");
 }
 foreach (var id in new[]{owner,second})
 {
     BridgeDeletionIntent.Cleanup(sandbox,id);
     Directory.CreateDirectory(Path.Combine(imported,id));
 }
 GameManager.instance.gameMode=Game.GameMode.Editor;
 BridgeBulkRemoval.PlacedOwners=()=>Array.Empty<string>();
 Console.WriteLine("PASS selected deletion, cancellation, double reply, world change, stale target and exact UUID consent");
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);
 BridgeBulkRemoval.Update(()=>throw new IOException("fixture map failure"));
 Check(Mod.Messages.Last()=="RemoveAllBridgesFailed" && BridgeRuntimeRequests.Requests.Count==0 && Directory.Exists(Path.Combine(imported,owner)) && Directory.Exists(Path.Combine(imported,second)),"batch map failure keeps every directory");
 Check(!BridgeDeletionIntent.Contains(sandbox, owner) && !BridgeDeletionIntent.Contains(sandbox, second),
     "rejected batch preflight leaves no new durable consent for silent restart");
 BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
 BridgeBulkRemoval.Update(() => { BridgeBulkRemoval.BeginMapMutation(); throw new IOException("partial map application"); });
 Check(Mod.Messages.Last() == "DeletePending" && BridgeDeletionIntent.Contains(sandbox,owner)
     && BridgeDeletionIntent.Contains(sandbox,second), "failure after map mutation explicitly reports pending intent");
 BridgeDeletionIntent.Cleanup(sandbox,owner); BridgeDeletionIntent.Cleanup(sandbox,second);
 foreach (var id in new[]{owner, second}) Directory.CreateDirectory(Path.Combine(imported,id));
 GameManager.instance.isGameLoading=true; BridgeBulkRemoval.RequestConfirmation(); ui.Reply!(0);
 BridgeBulkRemoval.WorldChanging();GameManager.instance.isGameLoading=false;
 BridgeBuilder.Systems.BridgeStartupAssetSystem.IsStartupInspection=true;BridgeBulkRemoval.Update(()=>0);
 Check(BridgeRuntimeRequests.Requests.Count==0 && !BridgeDeferredRemoval.Pending(owner),"confirmed request waits for inspection");
 BridgeBuilder.Systems.BridgeStartupAssetSystem.IsStartupInspection=false;GameManager.instance.Saving(true);
 BridgeBulkRemoval.Update(()=>0);Check(!BridgeDeferredRemoval.Pending(owner),"storage waits for save");
 GameManager.instance.Saving(false);GameManager.instance.gameMode=Game.GameMode.Editor;
 Check(!BridgeBulkRemoval.Update(()=>-1) && BridgeRuntimeRequests.Requests.Count==0 && Directory.Exists(Path.Combine(imported,owner)) && Directory.Exists(Path.Combine(imported,second)),"editor aggregate map drain precedes first and second directory");
 BridgeBulkRemoval.Update(()=>2);Check(BridgeRuntimeRequests.Requests.Count==1,"confirmed request survives loading in editor");
 BridgeRuntimeRequests.Requests.Clear();BridgeBulkRemoval.WorldChanging();BridgeBulkRemoval.Update(()=>0);
 beforeCheck = BridgeBuilderUISystem.Verifications;
 Check(BridgeRuntimeRequests.Requests.Count==1,"interrupted owner resumes in new world");BridgeRuntimeRequests.Requests.Clear();BridgeBulkRemoval.Stop();
 Check(BridgeBuilderUISystem.Verifications == beforeCheck && Mod.Log.Lines.Last().Contains("remainingCount=2")
     && Mod.Log.Lines.Last().Contains(owner) && Mod.Log.Lines.Last().Contains(second),
     "interrupted batch logs the owners being revoked without a UI pass");
 GameManager.instance.isGameLoading=false; GameManager.instance.gameMode=Game.GameMode.Game;
 BridgeBulkRemoval.RequestConfirmation();var stale=ui.Reply!;stale(1);Check(BridgeRuntimeRequests.Requests.Count==0,"cancel has no effect");
 BridgeBulkRemoval.RequestConfirmation();stale(0);Check(BridgeRuntimeRequests.Requests.Count==0,"stale callback blocked");
 ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);Check(BridgeRuntimeRequests.Requests.Count==1 && Directory.Exists(Path.Combine(imported,owner)),"confirmation queues first individual deletion, no direct moves");
 beforeCheck = BridgeBuilderUISystem.Verifications;
 int beforeErrors = Mod.Log.Errors;
 var first=BridgeRuntimeRequests.Requests.Dequeue();BridgeBulkRemoval.Completed(first.PrefabName,false);BridgeBulkRemoval.Update(()=>0);
 Check(BridgeBuilderUISystem.Verifications == beforeCheck && Mod.Log.Errors == beforeErrors,
     "owner failure does not rescan or report the entire unfinished batch");
 Check(BridgeRuntimeRequests.Requests.Count==1,"failure does not skip remaining bridge");
 var last=BridgeRuntimeRequests.Requests.Dequeue();BridgeBulkRemoval.Completed(last.PrefabName,true);BridgeBulkRemoval.Update(()=>0);
 Check(BridgeBuilderUISystem.Verifications == beforeCheck + 1 && Mod.Log.Errors == beforeErrors + 1,
     "one management verification and one terminal failure record per failed batch");
 Check(Mod.Messages.Last()=="DeletePending" && BridgeDeletionIntent.Contains(sandbox, owner)
     && BridgeDeletionIntent.Contains(sandbox, second), "partial failure preserves earlier confirmed requests and reports pending cleanup");
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);
 void FinishOwner(string id,bool last) {
   string p=Path.Combine(imported,id);
   Check(BridgeDeferredRemoval.Pending(id) && Directory.Exists(p),"persist intent before cleanup");
   Check(!File.Exists(Path.Combine(p,"BridgeRemoval.pending")) && !Directory.Exists(Path.Combine(sandbox,"ModsData","BridgeBuilder","PendingRemoval")),"no ticket or proof in normal path");
   Check(Directory.Exists(p) && BridgeDeletionIntent.Contains(sandbox,id),"logical completion retains durable intent until shutdown");
   BridgeDeferredRemoval.Complete(id,true);
   int before=Mod.Messages.Count;
   BridgeBulkRemoval.Completed(id,true);

   Check(Mod.Messages.Count == before+(last?1:0),"one immediate final native message, no intermediate one");
   BridgeBulkRemoval.Completed(id,true);
   BridgeBulkRemoval.Update(()=>0);
   Check(Mod.Messages.Count==before+(last?1:0),"duplicate callback and next update do not replay");
 }
 int calls=ui.Calls;
 BridgeBulkRemoval.RequestConfirmation();Check(ui.Calls==calls,"second click cannot queue another batch");
 int completedOwners=0;
 while(BridgeRuntimeRequests.Requests.Count>0){var r=BridgeRuntimeRequests.Requests.Dequeue();BridgeDeferredRemoval.Schedule(r.PrefabName);BridgeDeferredRemoval.Schedule(r.PrefabName);FinishOwner(r.PrefabName,++completedOwners==2);}
 Check(Mod.Messages.Last()=="RemoveAllBridgesDone","logical completion before shutdown cleanup");
 int beforeShutdown=Mod.Messages.Count;
 BridgeDeletionIntent.Cleanup(sandbox,owner); BridgeDeletionIntent.Cleanup(sandbox,second);
 Check(!Directory.Exists(Path.Combine(imported,owner)) && !Directory.Exists(Path.Combine(imported,second)) && File.ReadAllText(unrelated)=="keep" && Mod.Messages.Count==beforeShutdown,"shutdown physical cleanup preserves unrelated files and emits no duplicate result");
 Check(Directory.Exists(Path.Combine(imported,"prefix-"+owner)) && Directory.Exists(Path.Combine(imported,owner+"_Dependencies"))
  && Directory.Exists(Path.Combine(imported,owner+"-suffix")) && Directory.Exists(Path.Combine(imported,"nested",owner)),"partial-name and nested directories preserved");
 Check(Mod.Messages.Last()=="RemoveAllBridgesDone","completion after final verification");
 string third="b33333333-2222-3333-4444-555555555555"; Directory.CreateDirectory(Path.Combine(imported,third));GameManager.instance.gameMode=Game.GameMode.MainMenu;
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);
 Check(BridgeRuntimeRequests.Requests.Count==0 && BridgeDeferredRemoval.Pending(third) ,"no early main-menu success");
 FinishOwner(third,true);
 BridgeDeletionIntent.Cleanup(sandbox,third);
 Check(!Directory.Exists(Path.Combine(imported,third)),"main-menu files physically gone at shutdown");
 int shown=Mod.Messages.Count;BridgeBulkRemoval.WorldChanging();BridgeBulkRemoval.Update(()=>0);
 Check(shown==Mod.Messages.Count,"next world does not receive prior success");
 Directory.CreateDirectory(Path.Combine(imported,third));
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);
 BridgeDeferredRemoval.Complete(third,false);BridgeBulkRemoval.Completed(third,true);
 Check(Mod.Messages.Last()=="RemoveAllBridgesFailed","unverified target cannot produce success");
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);
 GameManager.instance.userInterface!.appBindings=null;
 Check(!BridgeBulkRemoval.Update(()=>throw new Exception("map ran without result UI")) && Directory.Exists(Path.Combine(imported,third)),"pause before commit when there is no UI");
 GameManager.instance.userInterface.appBindings=ui;
 BridgeDeferredRemoval.Complete(third,true);
 GameManager.instance.userInterface!.appBindings=null;int missingUi=Mod.Messages.Count;
 BridgeBulkRemoval.Completed(third,true);
 GameManager.instance.userInterface.appBindings=ui;BridgeBulkRemoval.WorldChanging();BridgeBulkRemoval.Update(()=>0);
 Check(Mod.Messages.Count==missingUi,"unavailable UI result never leaks into next context");
 BridgeDeletionIntent.Cleanup(sandbox,third);
 owner="b44444444-2222-3333-4444-555555555555";second="b55555555-2222-3333-4444-555555555555";
 // Both retirements may start without waiting for the first owner's reader.
 Directory.CreateDirectory(Path.Combine(imported,owner)); Directory.CreateDirectory(Path.Combine(imported,second));
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);
 Directory.CreateDirectory(Path.Combine(imported,third));
 Check(!BridgeBulkRemoval.IncludesMapOwner(third),"later bridge excluded from map and disk phases");
 BridgeBulkRemoval.Update(()=>0);BridgeBulkRemoval.Update(()=>0);
 Check(BridgeDeferredRemoval.Pending(owner)&&BridgeDeferredRemoval.Pending(second),"second schedules while first waits");
 BridgeDeferredRemoval.Complete(second,true);BridgeBulkRemoval.Completed(second,true);
 GameManager.instance.Saving(true);
 typeof(BridgeBulkRemoval).GetField("_progress",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.SetValue(null,DateTime.UtcNow.AddMinutes(-4));
 beforeCheck = BridgeBuilderUISystem.Verifications;
 int beforePause = Mod.Messages.Count;
 BridgeBulkRemoval.Update(()=>0);GameManager.instance.Saving(false);
 Check(Mod.Messages.Count == beforePause && BridgeDeferredRemoval.Pending(owner), "save suspends timeout and preserves work");
 typeof(BridgeBulkRemoval).GetField("_progress",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.SetValue(null,DateTime.UtcNow.AddMinutes(-4));
 BridgeBulkRemoval.Update(()=>0);
 Check(Mod.Messages.Last()=="RemoveAllBridgesFailed" && Mod.Log.Lines.Last().Contains("remainingCount=1")
   && Mod.Log.Lines.Last().Contains(owner) && !Mod.Log.Lines.Last().Contains(second) && !Mod.Log.Lines.Last().Contains(third)
   && !BridgeStartupRecovery.Retired.Contains(owner) && Directory.Exists(Path.Combine(imported,third)),"timeout after resumption logs precise remaining owner");
 Check(BridgeBuilderUISystem.Verifications == beforeCheck, "timeout reporting must not invoke the UI");
 BridgeDeferredRemoval.Resume();
 Check(!BridgeDeferredRemoval.Pending(owner) && !BridgeDeferredRemoval.CanContinue(owner), "terminal failure cannot retry on the next inspection");
 BridgeRemovalFiles.Clear(sandbox,third);
 BridgeDeletionIntent.Cleanup(sandbox,second);
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);
 BridgeDeferredRemoval.Complete(owner,true);
 BridgeBuilder.UI.BridgeBuilderUISystem.Residual=new[]{owner};
 beforeCheck = BridgeBuilderUISystem.Verifications;
 BridgeBulkRemoval.Completed(owner,true);
 Check(BridgeBuilderUISystem.Verifications == beforeCheck+1, "residual management entries do not trigger a second query");
 Check(Mod.Messages.Last()=="RemoveAllBridgesFailed" && Mod.Log.Lines.Last().Contains("final logical/index/management verification")
   && Mod.Log.Lines.Last().Contains("remainingCount=1") && Mod.Log.Lines.Last().Contains(owner),"management binding residue must emit ERROR");
 BridgeBuilder.UI.BridgeBuilderUISystem.Residual=Array.Empty<string>();
 BridgeBulkRemoval.RequestConfirmation();ui.Reply!(0);BridgeBulkRemoval.Update(()=>0);
 BridgeDeferredRemoval.Complete(owner,true);
 beforeCheck = BridgeBuilderUISystem.Verifications;
 BridgeBuilderUISystem.FailVerification = true;
 BridgeBulkRemoval.Completed(owner,true);
 BridgeBuilderUISystem.FailVerification = false;
 Check(BridgeBuilderUISystem.Verifications == beforeCheck+1 && Mod.Messages.Last()=="DeletePending"
     && Mod.Log.Lines.Last().Contains("fixture UI verification unavailable") && Mod.Log.Lines.Last().Contains(owner)
     && !BridgeDeferredRemoval.CanContinue(owner), "verification failure retains the original cause without retrying for diagnostics");
 BridgeDeletionIntent.Cleanup(sandbox,owner);
 var legacyDir=Directory.CreateDirectory(Path.Combine(imported,owner));
 var legacyInbox=Directory.CreateDirectory(Path.Combine(sandbox,"ModsData","BridgeBuilder","PendingRemoval"));
 var token=Guid.NewGuid().ToString("N");File.WriteAllText(Path.Combine(legacyDir.FullName,"BridgeRemoval.pending"),token);
 File.WriteAllText(Path.Combine(legacyInbox.FullName,owner+".ticket"),token);
 BridgeDeferredRemoval.Stop();BridgeDeferredRemoval.Initialize();
 BridgeDeferredRemoval.MappingsReady();
 BridgeDeferredRemoval.Resume();
 Check(!BridgeDeferredRemoval.Pending(owner),"normal initialization does not interpret old tickets");
 Check(Directory.Exists(legacyDir.FullName)&&File.Exists(Path.Combine(legacyInbox.FullName,owner+".ticket")),"uninterpreted historical files remain unchanged");
 var failed="b66666666-2222-3333-4444-555555555555";
 var absent="b77777777-2222-3333-4444-555555555555";
 var healthy="b88888888-2222-3333-4444-555555555555";
 var failedDir=Path.Combine(imported,failed);
 Directory.CreateDirectory(failedDir);
 File.WriteAllText(Path.Combine(failedDir,"Mechanism.Geometry"),"partial");
 Directory.CreateDirectory(Path.Combine(imported,healthy,"Prefabs"));
 File.WriteAllText(Path.Combine(imported,healthy,"Prefabs","Bridge.Prefab"),"keep");
 BridgeDeferredRemoval.MarkFailedCreation(absent);
 Check(!Directory.Exists(Path.Combine(imported,absent)) && !BridgeDeletionIntent.Contains(sandbox,absent),"absent output untouched");
 BridgeAssetCatalog.Creating.Add(failed);
 BridgeDeferredRemoval.DiscoverIncompleteCreations();
 Check(!BridgeDeletionIntent.Contains(sandbox, failed), "active creation is never discovered as abandoned");
 BridgeAssetCatalog.Creating.Clear();
 BridgeDeferredRemoval.DiscoverIncompleteCreations();
 Check(File.Exists(Path.Combine(failedDir,BridgeDeletionIntent.Marker)) && BridgeDeferredRemoval.Pending(failed) && BridgeDeferredRemoval.IsSilent(failed),"geometry-only output silently queued");
 Check(!BridgeDeletionIntent.Contains(sandbox,healthy),"healthy prefab preserved");
 BridgeDeferredRemoval.DiscoverIncompleteCreations();
 Check(File.Exists(Path.Combine(failedDir,"Mechanism.Geometry")),"discovery does not delete payloads");
 BridgeDeferredRemoval.MarkFailedCreation(healthy);
 Check(BridgeDeletionIntent.Contains(sandbox,healthy) && BridgeDeferredRemoval.IsSilent(healthy),"explicit creation failure queued even with prefab output");
 foreach (var kind in new[] { "root", "cid", "replaced", "committed", "other-pending", "missing",
     "deck", "deck-cid", "deck-changed", "deck-cid-changed", "main-reference" })
 {
     var id = BridgeAssetInfo.NewPrefabName();
     var folder = Directory.CreateDirectory(Path.Combine(imported, id, "Prefabs")).FullName;
     var file = Path.Combine(folder, "Bridge.Prefab");
     var cid = Guid.NewGuid().ToString("N");
     var aux = Path.Combine(folder, "Lower.Prefab");
     BridgeSavedDeck? carried = null;
     if (kind.StartsWith("deck"))
     {
         var deckCid = Guid.NewGuid().ToString("N");
         File.WriteAllText(aux, "original");
         File.WriteAllText(aux + ".cid", deckCid);
         carried = new BridgeSavedDeck(aux, deckCid);
         carried.Capture();
     }
     var entry = new BridgeAssetInfo(id, "Test", "Road", carried == null ? null : "Track", "Test", "now", true);
     string Document(BridgeAssetInfo metadata) => "{\"name\":\"" + id + "\",\"components\":{\"$rcontent\":[{\"$type\":\"1|Game.Prefabs.UIObject, Game\",\"name\":\"" + BridgeAssetMetadata.Encode(metadata) + "\"}]}}";
     File.WriteAllText(file, Document(entry));
     File.WriteAllText(file + ".cid", cid);
     var saved = new BridgeSavedDeck(file, cid);
     saved.Capture();
     var busy = carried == null ? file : aux;
     if (kind.Contains("cid")) busy += ".cid";
     using (var held = File.Open(busy, FileMode.Open, FileAccess.Read, FileShare.None))
     {
         try { BridgeDeferredRemoval.RetireCreation(entry, saved, carried); throw new Exception("lock ignored"); }
         catch (IOException) { }
         Check(BridgeDeferredRemoval.Excluded(id) && BridgeDeferredRemoval.PendingMenuHides.Contains(id)
             && !BridgeDeletionIntent.Contains(sandbox, id), "lock hides failed creation without removal evidence");
     }
     if (kind == "main-reference") File.WriteAllText(file, Document(entry) + " ");
     if (kind == "deck-changed") File.WriteAllText(aux, "replaced");
     if (kind == "deck-cid-changed") File.WriteAllText(aux + ".cid", Guid.NewGuid().ToString("N"));
     if (kind == "missing") File.Delete(file + ".cid");
     if (kind == "replaced") File.WriteAllText(file + ".cid", Guid.NewGuid().ToString("N"));
     if (kind is "committed" or "other-pending")
         File.WriteAllText(file, Document(new BridgeAssetInfo(id, "Test", "Road", null, "Test", "later", kind == "other-pending")));
     BridgeDeferredRemoval.RetryFailedCreations(DateTime.UtcNow.AddMinutes(1));
     bool owned = kind is "root" or "cid" or "deck" or "deck-cid";
     Check(BridgeDeletionIntent.Contains(sandbox, id) == owned && BridgeDeferredRemoval.Pending(id) == owned
         && BridgeDeferredRemoval.Excluded(id) && !BridgeDeferredRemoval.CanEditMap(id),
         "failed creation retry requires original pending metadata and CID: " + kind);
 }
 Console.WriteLine("PASS failed creation retries, changed root protection, session exclusion and map isolation.");
 Console.WriteLine("PASS same-process city/menu, confirmation, partial failure, index barrier, save notification, duplicate request, prior ticket, actual files and indices verified.");
} finally {BridgeBulkRemoval.Stop();BridgeDeferredRemoval.Stop();}
