using BridgeBuilder.Runtime;
using BridgeBuilder.Systems;
using Game;
using Game.SceneFlow;
static void Check(bool ok, string text) { if (!ok) throw new Exception(text); }
static Probe Fresh()
{
    BridgeAppearanceProfile.Applicable = false; BridgeAssetAppearance.Changed = false; BridgeAssetAppearance.Fail = false; BridgeAssetAppearance.Calls = 0;
    BridgeReceiverMigration.Changed = false;
    BridgeLegacyShaderOwners.Legacy = false;
    BridgeInspectionScope.Incomplete = false; BridgeInspectionScope.Unreadable = null; BridgeAssetCatalog.Creating = false;
    BridgeAssetPack.Unavailable = false; BridgeAssetPack.Denied = false; BridgeAssetPack.Calls = 0;
    BridgeInspectionMetadata.Fail = false; BridgeInspectionMetadata.Calls = 0; BridgePortableMigration.Pending = false;
    BridgePreparedMaterials.Available = true;
    BridgeDeferredRemoval.Hidden.Clear(); BridgeStartupAssetSystem.StopInspection();
    BridgeOwnerMappings.Blocked.Clear();
    GameManager.instance = new() { state = GameManager.State.Booting, isGameLoading = true };
    BridgeDiskAudit.Calls = 0; BridgeDiskAudit.Incomplete = false; BridgeDiskAudit.Raise = false; BridgeDiskAudit.BackupFailed = false; BridgeDiskAudit.DeleteFailed = false; BridgeDiskAudit.Retirement = null;
    Colossal.IO.AssetDatabase.PrefabAsset.Reads = 0;
    BridgeStartupRecovery.Retired.Clear(); BridgeBuilder.Mod.Messages.Clear(); BridgeBuilder.Mod.Restarts.Clear();
    BridgeInspectionLog.Events.Clear();
    BridgeCatalogCapture.Requests = 0;
    BridgeBuilder.Mod.RejectNotice = BridgeBuilder.Mod.ThrowNotice = false;
    BridgeBuilder.Mod.Attempts = 0;
    Game.Prefabs.PrefabSystem.Loaded = new() { new Game.Prefabs.NetGeometryPrefab { name = "bridge", asset = new() } };
    Colossal.IO.AssetDatabase.AssetDatabase.user.Assets = new() { new() {
        path = Path.Combine(BridgeAssetCatalog.Root,"bridge","bridge.Prefab"), Instance = Game.Prefabs.PrefabSystem.Loaded[0] } };
    BridgeDependencyPersistence.MigrationChanged = false; BridgeDependencyPersistence.MigrationCalls = 0; BridgeDependencyPersistence.MigrationFail = false;
    BridgeLegacyNames.Changed = false; BridgeLegacyNames.Fail = false;
    BridgeAssetLayout.Changed = false; BridgeAssetLayout.Fail = false; BridgeAssetLayout.Owners = 0;
    BridgePortableMigration.Changed = false; BridgePortableMigration.Fail = false; BridgePortableMigration.Retry = false;
    BridgeLegacyIconMigration.Calls = 0;
    BridgeLegacyIconMigration.Changed = BridgeLegacyIconMigration.Fail = BridgeLegacyIconMigration.Protected = false;
    BridgeAssetLayout.Blocked = BridgeLegacyNames.Blocked = false;
    BridgeCreationDependencies.Shadowed = BridgeCreationDependencies.ObsoleteBlocked = false;
    BridgeDependencyPersistence.Raise = false;
    ((Colossal.IO.AssetDatabase.ParadoxModsDataSource)Colossal.IO.AssetDatabase.AssetDatabase<Colossal.IO.AssetDatabase.ParadoxMods>.instance.dataSource).Cached = true;
    var p = new Probe(); p.Create(); return p;
}
static void Menu(Probe p)
{
    GameManager.instance.gameMode = GameMode.MainMenu;
    GameManager.instance.state = GameManager.State.WorldReady;
    GameManager.instance.isGameLoading = false; p.Complete(); p.Tick();
}
var p = Fresh(); p.ScheduleInspectionAfterLoad(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 0, "Mod alone cannot inspect");
Menu(p); Check(BridgeDiskAudit.Calls == 0 && BridgeDependencyPersistence.MigrationCalls == 1 && BridgeBuilder.Mod.Messages.Count == 0, "Ready menu inspects dependency files");
Menu(p); Check(BridgeDependencyPersistence.MigrationCalls == 1, "Automatic check runs once");
p.RequestManualCheck(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 2 && BridgeBuilder.Mod.Messages.Count == 0, "Manual read-only success");
p = Fresh(); BridgeStartupRecovery.Retired.Add("bridge"); p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Count == 0, "User-requested removal is not reported as repaired damage by self-check");
p = Fresh(); Menu(p); Check(BridgeDependencyPersistence.MigrationCalls == 0, "Game alone cannot inspect");
p.ScheduleInspectionAfterLoad(); p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 1, "Late mod starts from already completed game state");
p = Fresh(); p.ScheduleInspectionAfterLoad(); GameManager.instance.gameMode = GameMode.MainMenu;
p.Complete(); p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 0, "Completion callback still waits for loading state transition");
Menu(p); Check(BridgeDependencyPersistence.MigrationCalls == 1, "State transition releases check");
p = Fresh(); BridgeLegacyShaderOwners.Legacy = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Contains("bridge") && BridgeDependencyPersistence.MigrationCalls == 0
    && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckRemoved(1)",
    "Obsolete custom owner enters existing retirement before supplementation, with existing restart notice");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Contains("bridge") && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckRemoved(1)", "Dependency file failure retires only owned files with restart notice");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; BridgeDiskAudit.Incomplete = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Count == 0 && BridgeBuilder.Mod.Messages.Count == 0, "Incomplete enumeration reports removal failure");
p = Fresh(); p.ScheduleInspectionAfterLoad(); GameManager.instance.gameMode = GameMode.Game;
GameManager.instance.state = GameManager.State.WorldReady; GameManager.instance.isGameLoading = false; p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 0, "No retirement while city loaded");
Menu(p); Check(BridgeDependencyPersistence.MigrationCalls == 1, "Pending check resumes at menu");
BridgeStartupAssetSystem.StopInspection(); p.RequestManualCheck(); p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 1, "Disposed mod cannot inspect");
p = Fresh(); p.ScheduleInspectionAfterLoad(); Menu(p);
p.RequestManualCheck(); p.Preload(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 1, "Game preload cancels queued manual inspection before dependency IO");
Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 1, "Cancelled manual inspection does not revive after menu loading");
p = Fresh(); BridgeDependencyPersistence.Raise = true; p.ScheduleInspectionAfterLoad(); var propagated = false;
try { Menu(p); } catch (InvalidOperationException) { propagated = true; }
Check(!propagated && !BridgeStartupAssetSystem.IsStartupInspection, "Ordinary exception completes with lifecycle released");
p = Fresh(); Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Clear(); p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 0 && BridgeDiskAudit.Calls == 0 && BridgeStartupRecovery.Retired.Count == 0,
    "Unloaded prefab is not corruption and does not trigger disk scan");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; p.ScheduleInspectionAfterLoad(); Menu(p);
p.RequestManualCheck(); p.Tick();
Check(BridgeDiskAudit.Calls == 1 && BridgeDependencyPersistence.MigrationCalls == 1, "Retired owners are not reprocessed");
p = Fresh(); Game.Prefabs.PrefabSystem.Loaded[0].Registered = false;
Game.Prefabs.PrefabSystem.Loaded.Clear(); p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Contains("bridge") && BridgeDependencyPersistence.MigrationCalls == 1,
    "Dependency migration is attempted before retiring an unregistered cached prefab (case 03)");
p = Fresh(); Game.Prefabs.PrefabSystem.Loaded[0].Available = false;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Count == 0 && BridgeDependencyPersistence.MigrationCalls == 1, "Unavailable content does not bypass dependency inspection; complete owner stays unchanged");
p = Fresh(); Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0].Instance = null;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDiskAudit.Calls == 0 && BridgeBuilder.Mod.Messages.Count == 0 && !BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge"),
    "A missing cached root alone does not authorize recovery");
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0].Instance = Game.Prefabs.PrefabSystem.Loaded[0];
p.RequestManualCheck(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls==2 && BridgeAssetLayout.Owners==1, "Read-only cache miss permits immediate manual retry");
p = Fresh(); Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0].Instance = null;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDiskAudit.Calls==0 && BridgeAssetLayout.Owners==0, "An unresolved owner cannot reach migration or retirement");
BridgeDependencyPersistence.MigrationFail=true; p.RequestManualCheck(); p.Tick();
Check(BridgeStartupRecovery.Retired.Contains("bridge"), "A separately confirmed missing dependency still reaches recovery");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Count == 1 && BridgeDiskAudit.Calls == 1 && BridgeDependencyPersistence.MigrationCalls == 1
    && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckRemoved(1)",
    "Dependency migration failure falls back to removal");
p = Fresh(); p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 1 && BridgeDiskAudit.Calls == 0, "Healthy bridge migrates without disk integrity audit");
p = Fresh(); Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0].path = Path.GetFullPath("unused/elsewhere/bridge/bridge.Prefab");
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 0, "Assets outside exact imported root excluded");
p = Fresh(); var pdx = (Colossal.IO.AssetDatabase.ParadoxModsDataSource)Colossal.IO.AssetDatabase.AssetDatabase<Colossal.IO.AssetDatabase.ParadoxMods>.instance.dataSource;
pdx.Cached = false; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 0, "Main menu alone cannot inspect before PDX assets are cached");
pdx.Cached = true; var caching = new System.Threading.Tasks.TaskCompletionSource<bool>(); GameManager.instance.SetCachingTask(caching.Task); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 0, "Wait for PDX registration task");
caching.SetResult(true); p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 1, "State polling catches completion without event");
pdx.Begin(); p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 1, "A new asset batch blocks pending inspection");
pdx.Complete(); p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 2, "Batch completion wakes inspection");
p = Fresh(); GameManager.instance.modManager.isInitialized = false; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 0, "Wait for all mod initialization");
GameManager.instance.modManager.isInitialized = true; p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 1, "Initialization gate releases late check");
p = Fresh(); BridgeDependencyPersistence.MigrationChanged = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 1 && BridgeDiskAudit.Calls == 0 && BridgeStartupRecovery.Retired.Count == 0
    && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)", "Dependency file supplementation reports migration, never damage repair");
p.RequestManualCheck(); p.Tick(); Check(BridgeDependencyPersistence.MigrationCalls == 1, "Same-session supplemented bridge remains idempotent");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Contains("bridge") && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckRemoved(1)", "Unsuccessful dependency file copy retires bridge");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Contains("bridge") && BridgeDependencyPersistence.MigrationCalls == 1,
    "Required dependency IO failure retires owner");
p = Fresh(); BridgeDependencyPersistence.MigrationChanged = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Count == 0 && BridgeDependencyPersistence.MigrationCalls == 1
    && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)", "Healthy dependency-only migration is not reported as damage");
Check(BridgeDependencyPersistence.MigrationCalls == 1,
    "Healthy live references do not bypass external material snapshot supplementation");
BridgeDependencyPersistence.MigrationChanged = false;
p.RequestManualCheck(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 1 && BridgeDiskAudit.Calls == 0
    && BridgeBuilder.Mod.Messages.Last() == "BridgeSelfCheckMigrated(1)",
    "Migrated snapshot owners skip stale references without repeating the notice");
p = Fresh(); BridgeLegacyNames.Changed = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)", "Legacy rename requests restart as migration");
p.RequestManualCheck(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 1, "Renamed bridge skips stale in-memory asset index until restart");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true;
BridgeCreationDependencies.Shadowed = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDiskAudit.Calls == 0 && BridgeDependencyPersistence.MigrationCalls == 1 && BridgeBuilder.Mod.Messages.Count==0, "Unconfirmed dependency cannot enter recovery");
BridgeCreationDependencies.Shadowed = false; BridgeDependencyPersistence.MigrationFail=false;
p.RequestManualCheck(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 2 && BridgeAssetLayout.Owners==1,"Unconfirmed inputs can be retried without restarting");
p = Fresh(); BridgeLegacyNames.Fail = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckRemoved(1)" && BridgeStartupRecovery.Retired.Count == 1,
    "Rename failure falls back to removal");
p = Fresh(); BridgePortableMigration.Changed = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)" && BridgeStartupRecovery.Retired.Count == 0,
    "Additive native conversion requests restart without removing bridge");
p.RequestManualCheck(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 1, "Converted bridge skips stale cached objects until restart");
p = Fresh(); BridgeLegacyIconMigration.Changed=true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single()=="BridgeSelfCheckMigrated(1)"&&!BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge")
    &&BridgeBuilder.Mod.Restarts.All(x=>!x),"Icon-only refresh retains live availability without restart");
p = Fresh(); BridgeLegacyIconMigration.Fail=true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Count==0&&BridgeStartupRecovery.Retired.Count==0&&BridgeDiskAudit.Calls==0,"Icon failure does not classify damage");
p.RequestManualCheck(); p.Tick();
Check(BridgeLegacyIconMigration.Calls==2,"Rolled-back icon can retry manually");
p = Fresh(); BridgeLegacyIconMigration.Fail=BridgeLegacyIconMigration.Protected=true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge")&&BridgeStartupRecovery.Retired.Count==0,
    "Incomplete icon rollback blocks stale owner until reload");
p = Fresh(); BridgePortableMigration.Fail = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckRemoved(1)" && BridgeStartupRecovery.Retired.Count == 1,
    "Conversion failure falls back to removal");
p = Fresh(); BridgePortableMigration.Changed = true; BridgeAssetLayout.Changed = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeAssetLayout.Owners == 1 && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)",
    "Native conversion and file layout run in the same inspection");
p = Fresh(); BridgeAssetLayout.Changed = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeAssetLayout.Owners == 1 && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)",
    "Already native bridge still receives file layout migration");
p.RequestManualCheck(); p.Tick();
Check(BridgeAssetLayout.Owners == 1 && BridgeDependencyPersistence.MigrationCalls == 1, "Moved files never reenter stale asset streams");
p = Fresh(); BridgeAssetLayout.Fail = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Count == 1 && BridgeStartupRecovery.Retired.Count == 1,
    "Failed layout migration recovers only selected owner");
p = Fresh(); BridgePortableMigration.Changed = true; BridgeAssetLayout.Fail = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Count == 1 && !BridgeBuilder.Mod.Messages.Single().Contains("BridgeSelfCheckMigrated") && BridgeStartupRecovery.Retired.Count == 1, "Partial conversion plus layout failure is recovered");
p.RequestManualCheck(); p.Tick();
Check(BridgeBuilder.Mod.Messages.Last().Contains("BridgeSelfCheckRemoved"), "Recovered owner is not recounted");
p = Fresh(); BridgeDependencyPersistence.MigrationChanged = true;
BridgeAssetLayout.Changed = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeAssetLayout.Owners == 1 && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)",
    "Dependency supplementation and layout are both migration, not damage repair");
p = Fresh(); BridgePortableMigration.Fail = true; BridgeDiskAudit.Incomplete = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Count == 0
    && BridgeBuilder.Mod.Messages.Count == 0,
    "Failed removal is not reported as retired");
// Every subset of the four final categories, with repeated writes to the same owner.
foreach (var mask in Enumerable.Range(0, 16))
{
    var report = new BridgeSelfCheckReport();
    for (var i = 0; i < 4; i++) if ((mask & (1 << i)) != 0)
    {
        report.Set("owner" + i, BridgeSelfCheckReport.Outcome.Unfinished);
        report.Set("owner" + i, (BridgeSelfCheckReport.Outcome)i);
        report.Set("owner" + i, (BridgeSelfCheckReport.Outcome)i);
    }
    Check(report.Total == System.Numerics.BitOperations.PopCount((uint)mask), "UUID results are mutually exclusive");
    Check(report.HasNotice == ((mask & 7) != 0), "Empty run stays silent");
    Check(!report.RequiresRestart && !report.Message().Contains("BridgeSelfCheckRestart"), "Outcome-only migration notice does not require restart");
    if(mask!=0){report.Changed();report.RequireRestart();}
    Check(report.Message().Contains("BridgeSelfCheckUnfinishedWarning") == ((mask & 8) != 0), "Only actual unfinished outcomes receive the warning");
    Check(report.Message().Split("BridgeSelfCheckRestart").Length - 1 == (mask == 0 ? 0 : 1), "One shared restart reminder");
    for (var i = 0; i < 4; i++) Check(report.Count((BridgeSelfCheckReport.Outcome)i) == ((mask >> i) & 1), "Only selected nonzero outcomes");
    for (var i = 0; i < 4; i++)
    {
        report.Healthy("owner" + i);
        report.Healthy("owner" + i);
        Check(report.Count((BridgeSelfCheckReport.Outcome)i) == 0, "Healthy owners leave no stale count");
    }
    Check(report.Total == 0 && report.HasNotice == (mask != 0), "Clearing all owner results preserves recorded file changes");
}
var interruptedOnly = new BridgeSelfCheckReport();
Check(!interruptedOnly.HasNotice, "Unknown failure invents no changed owner");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; BridgeDiskAudit.BackupFailed = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Contains("bridge") && BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckRemovedWithoutBackup(1)", "Backup failure with completed deletion has its own final category");
Check(BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge") && !BridgeStartupAssetSystem.HasChangedOwnerFiles("unrelated"), "Stale-file write protection is owner-scoped, never global");
p.RequestManualCheck(); p.Tick(); Check(BridgeBuilder.Mod.Messages.Count == 1, "Removed result does not accumulate or repeat");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; BridgeDiskAudit.BackupFailed = true; BridgeDiskAudit.DeleteFailed = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeStartupRecovery.Retired.Count == 0 && BridgeBuilder.Mod.Messages.Count == 0, "Deletion failure is unfinished, not removed");
BridgeDiskAudit.DeleteFailed = false; p.RequestManualCheck(); p.Tick();
Check(BridgeBuilder.Mod.Messages.Count == 0 && BridgeDiskAudit.Calls == 1 && Colossal.IO.AssetDatabase.PrefabAsset.Reads == 1 && BridgeStartupRecovery.Retired.Count == 0, "Partial removal failure protects stale assets without claiming retired or repeating notices");
p = Fresh(); BridgeDependencyPersistence.Raise = true; p.ScheduleInspectionAfterLoad();
try { Menu(p); } catch (InvalidOperationException) { }
BridgeDependencyPersistence.Raise = false; p.Tick();
Check(BridgeBuilder.Mod.Messages.Count == 0 && BridgeDiskAudit.Calls == 0, "Ordinary owner exception preserves assets and releases gate");
p.RequestManualCheck(); p.Tick();
Check(BridgeDependencyPersistence.MigrationCalls == 2 && BridgeAssetLayout.Owners == 1, "Interrupted repair retries on request");
p = Fresh(); BridgeDependencyPersistence.MigrationChanged = true;
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Add(Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0]);
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)", "Multiple Prefabs count one owner");
p.RequestManualCheck(); p.Tick(); Check(BridgeBuilder.Mod.Messages.Count == 1, "Migrated owner not notified twice");
p = Fresh(); BridgePortableMigration.Changed = true; BridgeAssetLayout.Fail = true;
p.ScheduleInspectionAfterLoad(); Menu(p); p.RequestManualCheck(); p.Tick();
Check(BridgeBuilder.Mod.Messages.Count == 1, "Session-protected partial migration not recounted");
p = Fresh(); BridgeAssetLayout.Changed = true;
var assets = Colossal.IO.AssetDatabase.AssetDatabase.user.Assets;
assets.Clear();
foreach (var i in Enumerable.Range(0, 4))
{
    var owner = "bridge-" + i;
    assets.Add(new() { path = Path.Combine(BridgeAssetCatalog.Root, owner, owner + ".Prefab"),
        Instance = new Game.Prefabs.NetGeometryPrefab { name = owner, Registered = i == 0 } });
    assets.Add(assets.Last()); // Multiple cached assets never multiply UUID counts.
}
BridgeDiskAudit.Retirement = owner => owner == "bridge-1" ? (true, true) : owner == "bridge-2" ? (true, false) : (false, false);
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single() == "BridgeSelfCheckMigrated(1)\n\nBridgeSelfCheckRemoved(1)\n\nBridgeSelfCheckRemovedWithoutBackup(1)\n\nBridgeSelfCheckIncomplete(1)\n\nBridgeSelfCheckRestart BridgeSelfCheckUnfinishedWarning", "Actual lifecycle combines all four mutually exclusive final categories");
p.RequestManualCheck(); p.Tick();
Check(BridgeBuilder.Mod.Messages.Count == 1, "Next run skips all session-protected owners without repeating old outcomes");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; BridgeDiskAudit.Incomplete = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
BridgeDiskAudit.Incomplete = false; p.RequestManualCheck(); p.Tick();
Check(BridgeBuilder.Mod.Messages.Last() == "BridgeSelfCheckRemoved(1)", "Read-only enumeration failure may retry, without accumulating prior unfinished result");
var unknown = new BridgeSelfCheckReport();
Check(unknown.Total == 0 && !unknown.HasNotice, "Global unknown failure invents no UUID or count");
foreach (var kind in Enumerable.Range(0, 4))
{
    p = Fresh();
    BridgeDependencyPersistence.MigrationChanged = kind == 0;
    BridgePortableMigration.Changed = kind == 1;
    BridgeLegacyNames.Changed = kind == 2;
    BridgeAssetLayout.Changed = kind == 3;
    p.ScheduleInspectionAfterLoad(); Menu(p); p.RequestManualCheck(); p.Tick();
    Check(Colossal.IO.AssetDatabase.PrefabAsset.Reads == 1 && BridgeBuilder.Mod.Messages.Count == 1,
        "Every migration path filters copied owners before cached GetInstance");
    Check(BridgeBuilder.Mod.Restarts.Single()==false && !BridgeBuilder.Mod.Messages.Single().Contains("BridgeSelfCheckRestart"), "Healthy migration uses OK only");
}
p = Fresh();
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Add(new() { path = Path.Combine(BridgeAssetCatalog.Root, "bridge-other", "bridge-other.Prefab"), Instance = new() });
Check(BridgeInspectionAssets.Read(owner => owner == "bridge").Count() == 1 && Colossal.IO.AssetDatabase.PrefabAsset.Reads == 1,
    "Migration owner predicate excludes unrelated cached instances before reading");
Console.WriteLine("PASS dependency IO lifecycle, native conversion, repair-or-remove, both load orders and idempotence");
p=Fresh();BridgeDeferredRemoval.Hidden.Add("bridge");p.ScheduleInspectionAfterLoad();Menu(p);
Check(BridgeDeferredRemoval.Resumes>0 && BridgeDependencyPersistence.MigrationCalls==0 && BridgeDependencyPersistence.MigrationCalls==0 && BridgeBuilder.Mod.Messages.Count==0,"Tombstoned owners resume silently and never enter structural inspection or its result counts");
Console.WriteLine("PASS tombstoned startup exclusion and silent inspection result");
p=Fresh();BridgeOwnerMappings.Blocked.Add("bridge");p.ScheduleInspectionAfterLoad();Menu(p);
BridgeStartupAssetSystem.StopInspection();
Check(BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge") && BridgeAssetLayout.Owners==0
    && BridgeDependencyPersistence.MigrationCalls==0 && Colossal.IO.AssetDatabase.PrefabAsset.Reads==0
    && BridgeDiskAudit.Calls==0 && BridgeStartupRecovery.Retired.Count==0 && BridgeBuilder.Mod.Messages.Count==0,
    "Unresolved owner mappings skip cached instances, migration and retirement through shutdown");
Console.WriteLine("PASS unresolved mapping excluded through shutdown");

p = Fresh(); Game.Prefabs.PrefabSystem.Loaded[0].Available = false;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 1 && BridgeDiskAudit.Calls == 0 && BridgeStartupRecovery.Retired.Count == 0, "Unavailable content still inspects complete owner");
p = Fresh(); BridgePreparedMaterials.Available = false;
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0].Instance = null;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls == 1 && BridgeDiskAudit.Calls == 0 && BridgeBuilder.Mod.Messages.Count == 0,
    "Missing optional content with an unavailable cache handle still attempts serialized repair and preserves the owner");
p=Fresh();BridgeDependencyPersistence.MigrationChanged=true;
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0].Instance=null;
p.ScheduleInspectionAfterLoad();Menu(p);
Check(BridgeDiskAudit.Calls==0 && BridgeBuilder.Mod.Messages.Single().Contains("BridgeSelfCheckIncomplete")
    && !BridgeBuilder.Mod.Restarts.Single() && BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge"),
    "A supplemented root missing from cache remains unfinished and protected");
// Native test fixture evidence: valid root text explicitly references the one omitted owned Section.
var fixtureManifest = Path.Combine("artifacts", "selfcheck-damaged-bridge", "manifest.json");
if (File.Exists(fixtureManifest))
{
    using var fixture = System.Text.Json.JsonDocument.Parse(File.ReadAllText(fixtureManifest));
    var fixtureRoot = fixture.RootElement;
    var installed = Path.Combine("artifacts", "selfcheck-damaged-bridge", "deployed", fixtureRoot.GetProperty("owner").GetString()!);
    var missingCid = fixtureRoot.GetProperty("missing_cid").GetString()!;
    Check(File.ReadAllText(Path.Combine(installed,"Prefabs","Bridge.Prefab")).Contains("CID:"+missingCid)
        && !File.Exists(Path.Combine(installed,fixtureRoot.GetProperty("omitted_dependency").GetString()!)),
        "Real deployed fixture remains a readable root with one missing required owned Section");
    p=Fresh(); BridgePreparedMaterials.Available=false;
    Game.Prefabs.PrefabSystem.Loaded[0].Available=false;
    BridgeDependencyPersistence.MigrationFail=true;
    p.ScheduleInspectionAfterLoad();Menu(p);
    Check(BridgeDependencyPersistence.MigrationCalls==1 && BridgeStartupRecovery.Retired.Contains("bridge")
        && BridgeBuilder.Mod.Messages.Count==1,"Missing required Section is repaired/recovered despite unavailable content");
    // A wholly new lifecycle with no cached retired-owner guard represents removal observed on cold load.
    p=Fresh();Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Clear();p.ScheduleInspectionAfterLoad();Menu(p);
    Check(BridgeStartupRecovery.Retired.Count==0&&BridgeBuilder.Mod.Messages.Count==0&&BridgeDiskAudit.Calls==0,
        "Fresh second session with removed owner absent has no notice or restart");
    Console.WriteLine("PASS real missing-section fixture evidence and unavailable-content recovery branch; native loading remains manual");
}
p = Fresh(); BridgeDependencyPersistence.MigrationChanged = true;
p.ScheduleInspectionAfterLoad(); GameManager.instance.userInterface.appBindings = null!;
Menu(p);
Check(p.Enabled && BridgeBuilder.Mod.Messages.Count == 0, "Migration result remains pending until UI bindings exist");
GameManager.instance.userInterface.appBindings = new(); p.Tick();
Check(BridgeBuilder.Mod.Messages.Count == 1 && !p.Enabled, "Ready UI receives pending migration exactly once");
p.Tick(); Check(BridgeBuilder.Mod.Messages.Count == 1, "Delivered result is not repeated");
p = Fresh(); BridgeDependencyPersistence.MigrationChanged = true;
BridgeBuilder.Mod.RejectNotice = true;
p.ScheduleInspectionAfterLoad(); Menu(p);
for (var i = 0; i < 64; i++) p.Tick();
Check(p.Enabled && BridgeBuilder.Mod.Attempts == 65 && BridgeBuilder.Mod.Messages.Count == 0 &&
    BridgeInspectionLog.Events.Count(s => s.Contains("fixture dialog failed")) == 1,
    "A rejected notice keeps retrying without repeated failure logs");
BridgeBuilder.Mod.ThrowNotice = true;
for (var i = 0; i < 64; i++) p.Tick();
Check(BridgeCatalogCapture.Requests == 1, "Retrying a notice never polls capture files");
Check(BridgeInspectionLog.Events.Count(s => s.Contains("fixture dialog threw")) == 1,
    "A distinct presentation failure is reported once");
p.RequestManualCheck();
p.Tick();
Check(BridgeBuilder.Mod.Messages.Count == 0 && BridgeInspectionLog.Events.Count(s => s.StartsWith("Bridge self-check result:")) == 1,
    "A pending notice survives a new request");
Check(!BridgeInspectionLog.Events.Any(s => s.Contains("cacheTraversals=") || s.Contains("cacheHeaders=")),
    "Self-check summaries omit cache statistics");
BridgeBuilder.Mod.ThrowNotice = BridgeBuilder.Mod.RejectNotice = false;
p.Tick();
Check(BridgeBuilder.Mod.Messages.Count == 1 && p.Enabled, "The original notice is delivered before queued work");
p.Tick();
Check(!p.Enabled && BridgeBuilder.Mod.Messages.Count == 1 && BridgeCatalogCapture.Requests == 2,
    "Queued work handles capture once without repeating the notice");
var deliveredEvents = BridgeInspectionLog.Events.Count;
for (var i = 0; i < 64; i++) p.Tick();
Check(BridgeInspectionLog.Events.Count == deliveredEvents, "No idle inspection logs after delivery");
p = Fresh(); BridgeDependencyPersistence.MigrationFail = true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeInspectionLog.Events.Count(s => s.Contains("dependency copy IO failure")) == 1 &&
    BridgeInspectionLog.Events.Any(s => s.Contains("UUID=bridge") && s.Contains("dependency copy IO failure") && s.Contains("backupComplete=true")),
    "Retirement reports the owner, cause and backup outcome together");
Console.WriteLine("PASS notice retry, failure deduplication, retirement evidence and idle silence");
var noRestart = new BridgeSelfCheckReport(); noRestart.Set("current", BridgeSelfCheckReport.Outcome.Migrated);
Check(noRestart.HasNotice && !noRestart.RequiresRestart && noRestart.Message()=="BridgeSelfCheckMigrated(1)", "Actual migration without restart retains visible outcome text");
noRestart.Changed();
Check(!noRestart.RequiresRestart && !noRestart.Message().Contains("BridgeSelfCheckRestart"), "Persistent migration alone does not require restart");
noRestart.RequireRestart(); Check(noRestart.RequiresRestart && noRestart.Message().Contains("BridgeSelfCheckRestart"), "Explicit unusable live graph requires restart");
Console.WriteLine("PASS migration notification independent of restart and late UI readiness");
p=Fresh(); BridgeAppearanceProfile.Applicable=true; BridgeAssetAppearance.Changed=true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeAssetAppearance.Calls==1 && BridgeBuilder.Mod.Messages.Count==1, "Asset palette migration is reached and announces persisted change");
Check(!BridgeBuilder.Mod.Restarts.Single() && !BridgeBuilder.Mod.Messages.Single().Contains("BridgeSelfCheckRestart"), "Successful palette migration never forces restart");
p=Fresh(); BridgeAppearanceProfile.Applicable=true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeAssetAppearance.Calls==1 && BridgeBuilder.Mod.Messages.Count==0, "Current asset palette no-op retains silent inspection");
Console.WriteLine("PASS asset palette migration startup wiring (writer boundary doubled)");
p=Fresh(); BridgeAppearanceProfile.Applicable=true; BridgeAssetAppearance.Fail=true; bool retiredPalette=false; BridgeDiskAudit.Retirement=_=>{retiredPalette=true;return (true,true);}; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(!retiredPalette && BridgeAssetAppearance.Calls==1, "Palette migration failure does not retire owner");
Console.WriteLine("PASS palette failure preserves owner for retry");
p=Fresh(); BridgeReceiverMigration.Changed=true; p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeBuilder.Mod.Messages.Single()=="BridgeSelfCheckMigrated(1)" && !BridgeBuilder.Mod.Restarts.Single(), "Receiver migration reports success with ordinary OK");
Console.WriteLine("PASS healthy dependency/portable/name/layout/palette/receiver migrations never request restart; observed failed loading still does");
foreach (var unavailable in new[] { "shared inventory", "native inventory", "pack", "localization" })
{
    p = Fresh();
    for (int i=1;i<20;i++)
    {
        var owner = "bridge-" + i;
        Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Add(new() {
            path=Path.Combine(BridgeAssetCatalog.Root,owner,"Bridge.Prefab"),
            Instance=new Game.Prefabs.NetGeometryPrefab { name=owner, Registered=true } });
    }
    Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Last().FailMeta = unavailable == "native inventory";
    BridgeInspectionScope.Incomplete = unavailable == "shared inventory";
    BridgeAssetPack.Unavailable = unavailable == "pack";
    if (unavailable == "localization") GameManager.instance.localizationManager = null;
    BridgeDependencyPersistence.MigrationFail = true;
    p.ScheduleInspectionAfterLoad(); Menu(p);
    Check(BridgeDiskAudit.Calls == 0 && BridgeStartupRecovery.Retired.Count == 0
        && BridgeDependencyPersistence.MigrationCalls == 0 && BridgeBuilder.Mod.Messages.Count == 0,
        unavailable + " never leads to owner failure plans");
    Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Last().FailMeta = false;
    BridgeInspectionScope.Incomplete = false;
    BridgeAssetPack.Unavailable = false;
    GameManager.instance.localizationManager = new();
    BridgeDependencyPersistence.MigrationFail = false;
    var calls = BridgeAssetPack.Calls;
    p.RequestManualCheck(); p.Tick();
    Check(BridgeDependencyPersistence.MigrationCalls == 20 && BridgeAssetPack.Calls == calls + 1,
        unavailable + " retries all owners with one pack preparation");
}
p=Fresh(); BridgeAssetPack.Denied=true; p.ScheduleInspectionAfterLoad();
bool deniedPack=false;
try { Menu(p); } catch (UnauthorizedAccessException) { deniedPack=true; }
Check(deniedPack && BridgeDiskAudit.Calls == 0 && !BridgeStartupAssetSystem.IsStartupInspection, "required pack permission denial propagates safely");
p=Fresh(); BridgeInspectionScope.Unreadable = "bridge";
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Add(new() {
    path=Path.Combine(BridgeAssetCatalog.Root,"bridge-other","Bridge.Prefab"),
    Instance=new Game.Prefabs.NetGeometryPrefab { name="bridge-other", Registered=false } });
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDependencyPersistence.MigrationCalls==1 && BridgeStartupRecovery.Retired.SetEquals(new[]{"bridge-other"})
    && BridgeDiskAudit.Calls==1, "incomplete local inventory protected while separate confirmed damage still reaches recovery");
p=Fresh(); BridgePortableMigration.Pending=true; BridgeAssetCatalog.Creating=true;
p.ScheduleInspectionAfterLoad();Menu(p);
Check(BridgeInspectionMetadata.Calls==0 && BridgeDiskAudit.Calls==0 && Colossal.IO.AssetDatabase.PrefabAsset.Reads==0,
    "in-flight creation stays outside inspection and recovery");
p=Fresh(); BridgePortableMigration.Pending=true; BridgeInspectionMetadata.Fail=true;
p.ScheduleInspectionAfterLoad(); Menu(p);
Check(BridgeDiskAudit.Calls==0 && BridgeInspectionMetadata.Calls==1 && BridgeBuilder.Mod.Messages.Count==0, "pending commit failure remains retryable");
BridgeInspectionMetadata.Fail=false; p.RequestManualCheck();p.Tick();
Check(BridgeInspectionMetadata.Calls==2 && BridgeBuilder.Mod.Messages.Single()=="BridgeSelfCheckMigrated(1)", "pending commit completes once on retry");
p=Fresh(); BridgePortableMigration.Pending=true; BridgeDependencyPersistence.MigrationChanged=true;
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets[0].Instance!.Registered=false;
p.ScheduleInspectionAfterLoad();Menu(p);
Check(BridgeInspectionMetadata.Calls==0 && BridgeDiskAudit.Calls==0 && BridgeBuilder.Mod.Restarts.Single(),
    "recovered but unavailable pending root remains pending until native reload");
foreach (var failure in new[] { "none", "section", "piece", "lane", "pending" })
{
    p = Fresh();
    var root = (Game.Prefabs.NetGeometryPrefab)Game.Prefabs.PrefabSystem.Loaded.Single();
    var piece = new Game.Prefabs.NetPiecePrefab();
    var lanes = new Game.Prefabs.NetPieceLanes { m_Lanes = [new() { m_Lane = new() }] };
    piece.components.Add(lanes);
    var section = new Game.Prefabs.NetSectionPrefab { m_Pieces = [new() { m_Piece = piece }] };
    root.m_Sections = [new() { m_Section = section }];
    if (failure is "section" or "pending") root.m_Sections[0].m_Section = null!;
    if (failure == "piece") section.m_Pieces[0].m_Piece = null!;
    if (failure == "lane") lanes.m_Lanes[0].m_Lane = null!;
    BridgeDependencyPersistence.MigrationChanged = true;
    BridgePortableMigration.Pending = failure == "pending";
    p.ScheduleInspectionAfterLoad(); Menu(p);
    Check(BridgeBuilder.Mod.Restarts.Single() == (failure != "none")
        && BridgeInspectionMetadata.Calls == 0 && BridgeDiskAudit.Calls == 0
        && BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge"),
        "Only a confirmed live failure after disk repair requires reload: " + failure);
    Check((root.m_Sections[0].m_Section == null) == (failure is "section" or "pending")
        && (section.m_Pieces[0].m_Piece == null) == (failure == "piece")
        && (lanes.m_Lanes[0].m_Lane == null) == (failure == "lane"), "Inspection changed live targets");
    p.RequestManualCheck(); p.Tick();
    Check(BridgeBuilder.Mod.Restarts.Count == 1 && BridgeDependencyPersistence.MigrationCalls == 1,
        "Same-process inspection repeated a guarded repair");
}
Console.WriteLine("PASS post-copy live network checks, pending publication and no repeated restart.");
p=Fresh(); BridgePortableMigration.Pending=true; BridgeAssetLayout.Fail=true;
p.ScheduleInspectionAfterLoad();Menu(p);
Check(BridgeInspectionMetadata.Calls==0,"failed layout cannot finalize a pending creation");
p=Fresh(); BridgeDependencyPersistence.MigrationChanged=true; BridgePortableMigration.Fail=true;
p.ScheduleInspectionAfterLoad();Menu(p);
Check(BridgeDiskAudit.Calls==0 && BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge"), "repaired disk graph protected from stale native conversion failure");
Console.WriteLine("PASS isolated shared discovery, pack and localization outages, permission, local inventory and pending creation");
foreach(var stage in new[]{"null dependency","throwing dependency","conversion","naming","layout","metadata"})
{
    p=Fresh();
    var section=new Colossal.IO.AssetDatabase.PrefabAsset { path=Path.Combine(BridgeAssetCatalog.Root,"bridge","Dependencies","section.Prefab") };
    if(stage.EndsWith("dependency"))
    {
        section.FailInstance=stage.StartsWith("throwing");
        Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Add(section);
    }
    BridgePortableMigration.Fail=BridgePortableMigration.Retry=stage=="conversion";
    BridgeLegacyNames.Fail=BridgeLegacyNames.Blocked=stage=="naming";
    BridgeAssetLayout.Fail=BridgeAssetLayout.Blocked=stage=="layout";
    BridgeCreationDependencies.ObsoleteBlocked=stage=="metadata";
    p.ScheduleInspectionAfterLoad();Menu(p);
    Check(BridgeDependencyPersistence.MigrationCalls==1 && BridgeDiskAudit.Calls==0 && BridgeBuilder.Mod.Messages.Count==0
        && !BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge"),stage+" preserves owner without false migration or restart");
    section.FailInstance=false;section.Instance=new Game.Prefabs.PrefabBase();
    BridgePortableMigration.Fail=BridgePortableMigration.Retry=BridgeLegacyNames.Fail=BridgeLegacyNames.Blocked=false;
    BridgeAssetLayout.Fail=BridgeAssetLayout.Blocked=BridgeCreationDependencies.ObsoleteBlocked=false;
    int attempts=BridgeAssetLayout.Owners;
    p.RequestManualCheck();p.Tick();
    Check(BridgeDependencyPersistence.MigrationCalls==2 && BridgeAssetLayout.Owners==attempts+1 && BridgeDiskAudit.Calls==0,stage+" unblocked retry");
}
p=Fresh();BridgePortableMigration.Changed=true;BridgeAssetLayout.Blocked=BridgeAssetLayout.Fail=true;
p.ScheduleInspectionAfterLoad();Menu(p);p.RequestManualCheck();p.Tick();
Check(BridgeDiskAudit.Calls==0 && BridgeBuilder.Mod.Messages.Single()=="BridgeSelfCheckIncomplete(1)"
    && BridgeAssetLayout.Owners==1 && BridgeStartupAssetSystem.HasChangedOwnerFiles("bridge"),"Earlier conversion plus blocked layout protects stale writes");
p=Fresh();BridgeDependencyPersistence.MigrationChanged=BridgeDependencyPersistence.MigrationFail=BridgeCreationDependencies.Shadowed=true;
p.ScheduleInspectionAfterLoad();Menu(p);p.RequestManualCheck();p.Tick();
Check(BridgeDiskAudit.Calls==0 && BridgeBuilder.Mod.Messages.Single()=="BridgeSelfCheckIncomplete(1)"
    && BridgeDependencyPersistence.MigrationCalls==1,"Unconfirmed dependency after a partial write is protected");
p=Fresh();
Colossal.IO.AssetDatabase.AssetDatabase.user.Assets.Add(new() {
    path=Path.Combine(BridgeAssetCatalog.Root,"bridge","Dependencies","foreign.Prefab"),
    Instance=new Game.Prefabs.NetGeometryPrefab { name="external", Registered=false } });
p.ScheduleInspectionAfterLoad();Menu(p);
Check(BridgeDiskAudit.Calls==0 && BridgeAssetLayout.Owners==1,"Foreign network registration does not select the bridge");
Console.WriteLine("PASS unavailable cache instances, transient faults, retries, stale write protection and confirmed damage");
class Probe : BridgeStartupAssetSystem
{
    public void Create() => OnCreate();
    public void Preload() => OnGamePreload(default, GameMode.Game);
    public void Complete() => OnGameLoadingComplete(default, GameMode.MainMenu);
    public void Tick() { if (Enabled) OnUpdate(); }
}
