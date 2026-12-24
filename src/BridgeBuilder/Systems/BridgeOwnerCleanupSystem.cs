using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Infrastructure;
using Colossal.IO.AssetDatabase;
using Colossal.IO.AssetDatabase.VirtualTexturing;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Game.Rendering;
using Game.SceneFlow;
using Unity.Entities;

namespace BridgeBuilder.Systems;

// Logical retirement only. Native users and physical files remain alive until shutdown.
public partial class BridgeOwnerCleanupSystem : GameSystemBase
{
    private BridgeInstanceRemoval? _mapRemoval;
    private long _mapBatch;
    private bool? _batchDrained;
    private readonly BridgeRemovalObservations _observations = new();
    private BridgeInstanceRemoval.RetiredStructures _retired = new();
    private readonly Dictionary<Entity, string> _retiredNetworks = new();
    private EntityQuery _menuChanges, _upgradeChanges;
    // UpgradeMenuUISystem normally invalidates both bindings on an unlock or
    // unique-asset change. Host buffer edits alone do not trigger that refresh.
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo UpgradeDirty = typeof(Game.UI.InGame.UpgradeMenuUISystem)
        .GetField("m_UniqueAssetStatusChanged", PrivateInstance)!;
    private static readonly FieldInfo UpgradeSelection = typeof(Game.UI.InGame.UpgradeMenuUISystem)
        .GetField("m_SelectedUpgradeBinding", PrivateInstance)!;
    private readonly Dictionary<Entity,string> _hiddenMenus = new();
    private bool _checkMenus;

    internal bool ApplyMap(string owner, BridgeInstanceRemoval plan) =>
        _observations.Apply(EntityManager, plan, new[] { owner }, () => BridgeDeferredRemoval.BeginMutation(owner));

    private bool OriginalMapComplete(string owner)
    {
        if (BridgeBulkRemoval.MapWasClearedFor(owner))
            return (_batchDrained ??= _observations.IsComplete(EntityManager, BridgeBulkRemoval.Targets, BatchPrivate));
        return _observations.IsComplete(EntityManager, new[] { owner });
    }
    private readonly HashSet<Entity> _mapPrefabs = new();
    private sealed class Retirement
    {
        internal readonly HashSet<Entity> Prefabs = new();
        internal bool Hidden;
    }
    private readonly Dictionary<string,Retirement> _retirements = new(StringComparer.Ordinal);

    protected override void OnCreate()
    {
        base.OnCreate();
        _menuChanges = GetEntityQuery(ComponentType.ReadOnly<PrefabData>(), ComponentType.ReadOnly<UIObjectData>());
        _menuChanges.SetChangedVersionFilter(ComponentType.ReadOnly<UIObjectData>());
        _upgradeChanges = GetEntityQuery(ComponentType.ReadOnly<BuildingUpgradeElement>());
        _upgradeChanges.SetChangedVersionFilter(ComponentType.ReadOnly<BuildingUpgradeElement>());
        BridgeBulkRemoval.NativeReady = () => BridgePrefabRetirement.Ready(EntityManager,World.GetOrCreateSystemManaged<PrefabSystem>());
        BridgeBulkRemoval.PlacedOwners = () =>
        {
            if (GameManager.instance.gameMode == GameMode.MainMenu) return Array.Empty<string>();
            var system = World.GetOrCreateSystemManaged<PrefabSystem>();
            EntityManager.CompleteAllTrackedJobs();
            var placed = BridgeInstanceRemoval.PlacedPrefabs(EntityManager);
            // A map-only retry may have surviving children but no edge or directory.
            var owners = new HashSet<string>(_observations.Owners, StringComparer.Ordinal);
            foreach (var prefab in PrefabCatalog.GetAll(system).OfType<NetGeometryPrefab>())
                if (prefab != null && BridgeAssetInfo.TryFileOwner(prefab.name, out var owner)
                    && OwnsPrefab(owner, prefab) && system.TryGetEntity(prefab, out var entity)
                    && placed.Contains(entity)) owners.Add(owner);
            return owners;
        };
    }

    protected override void OnDestroy()
    {
        BridgeShutdownCleanup.DetachWorld(CheckRetiredMap);
        BridgeBulkRemoval.NativeReady = null;
        BridgeBulkRemoval.PlacedOwners = null;
        base.OnDestroy();
    }

    protected override void OnGamePreload(Purpose purpose, GameMode mode)
    {
        base.OnGamePreload(purpose,mode);
        _mapRemoval = null;
        _retirements.Clear();
        _hiddenMenus.Clear();
        _checkMenus = false;
        _observations.WorldChanging();
        _retired = new();
        _retiredNetworks.Clear();
        _mapPrefabs.Clear();
        BridgeDeferredRemoval.WorldChanging();
        BridgeShutdownCleanup.WorldChanging();
        BridgeDeferredRemoval.Resume();
    }

    protected override void OnUpdate()
    {
#if DEBUG
        if (BridgeRenderDiagnosticSession.ReadOnlyAssets) return;
#endif
        if (_mapBatch != BridgeBulkRemoval.ActiveBatch) _mapRemoval = null;
        _batchDrained = null;
        BridgeDeferredRemoval.RetryFailedCreations(DateTime.UtcNow);
        CheckRebuiltMenus();
        HidePendingMenus();
        if (!BridgeBulkRemoval.Update(FinishMapRemoval)) return;
        if(_retirements.Count!=0) foreach(var finished in _retirements.Keys.Where(o=>!BridgeDeferredRemoval.Pending(o)).ToArray())
            _retirements.Remove(finished);
        if(BridgeDeferredRemoval.ReadyOwners.Count==0) return;
        if(!BridgePrefabRetirement.Ready(EntityManager,World.GetOrCreateSystemManaged<PrefabSystem>())) return;
        foreach (var owner in BridgeDeferredRemoval.ReadyOwners.ToArray())
            if (BridgeDeferredRemoval.Pending(owner)
                && (!BridgeBulkRemoval.IncludesMapOwner(owner) || BridgeBulkRemoval.MapWasClearedFor(owner)))
                ProcessOwner(owner);
        RefreshHiddenMenus();
    }

    // Native initialization can independently rebuild construction and upgrade lists.
    private void CheckRebuiltMenus()
    {
        if (_hiddenMenus.Count == 0) return;
        _checkMenus |= !_menuChanges.IsEmpty || !_upgradeChanges.IsEmpty;
        if (!_checkMenus || !BridgePrefabRetirement.ContextReady) return;
        _checkMenus = false;
        List<Entity>? stale = null;
        foreach (var pair in _hiddenMenus)
        {
            if (!EntityManager.Exists(pair.Key))
                (stale ??= new()).Add(pair.Key);
            else if ((!EntityManager.HasComponent<UIObjectData>(pair.Key)
                      || EntityManager.GetComponentData<UIObjectData>(pair.Key).m_Group == Entity.Null)
                     && !BridgeRemovalMenu.HasUpgradeEntry(EntityManager, pair.Key))
                continue;
            BridgeDeferredRemoval.PendingMenuHides.Add(pair.Value);
        }
        if (stale != null) foreach (var entity in stale) _hiddenMenus.Remove(entity);
    }

    private bool HideMenu(string owner, PrefabSystem system, PrefabBase root)
    {
        if (!BridgeRemovalMenu.TryHide(EntityManager, system, root, out var changed)) return false;
        _menusChanged |= changed;
        if (system.TryGetEntity(root, out var entity))
        {
            _hiddenMenus[entity] = owner;
            if (EntityManager.HasBuffer<ServiceUpgradeBuilding>(entity)
                && World.GetExistingSystemManaged<Game.UI.InGame.UpgradeMenuUISystem>() is { } menu)
            {
                if (UpgradeSelection.GetValue(menu) is Colossal.UI.Binding.ValueBinding<Entity> selection
                    && selection.value == entity)
                {
                    selection.Update(Entity.Null);
                    changed = true;
                }
                if (changed) UpgradeDirty.SetValue(menu, true);
            }
        }
        return true;
    }

    // One catalogue pass per batch of changed or rediscovered tombstones. It
    // runs even when a different city blocks completion of the old map request.
    private void HidePendingMenus()
    {
        var pending = BridgeDeferredRemoval.PendingMenuHides;
        if (pending.Count == 0) return;
        var system = World.GetOrCreateSystemManaged<PrefabSystem>();
        if (!BridgePrefabRetirement.Ready(EntityManager, system)) return;
        var owners = new HashSet<string>(pending, StringComparer.Ordinal);
        pending.Clear();
        try
        {
            owners.RemoveWhere(id => !BridgeDeferredRemoval.Excluded(id));
            if (owners.Count == 0) return;
            EntityManager.CompleteAllTrackedJobs();
            foreach (var root in PrefabCatalog.GetAll(system).OfType<NetGeometryPrefab>())
            {
                if (root == null || !BridgeAssetInfo.TryFileOwner(root.name, out var id) || !owners.Contains(id)) continue;
                try
                {
                    if (!OwnsPrefab(id, root)) continue;
                    if (!ReleaseOwnerTools(id, system) || !HideMenu(id, system, root)) pending.Add(id);
                }
                catch (Exception error) { BridgeDeferredRemoval.SilentLog.Error(error, "Cannot hide tombstoned bridge " + id); }
            }
            RefreshHiddenMenus();
        }
        catch (Exception error) { BridgeDeferredRemoval.SilentLog.Error(error, "Bridge catalogue exclusion failed."); }
    }

    private void RefreshHiddenMenus()
    {
        if (!_menusChanged) return;
        _menusChanged = false;
        World.GetOrCreateSystemManaged<BridgePublicationSystem>().RefreshMenus(new ExportReport());
    }

    private void ProcessOwner(string owner)
    {
        bool silent = BridgeDeferredRemoval.IsSilent(owner);
        string stage = "verify-intent";
        try
        {
            if (!BridgeDeferredRemoval.Verify(owner)) { Reject("Removal no longer authorized."); return; }
            stage = "map-preflight";
            EntityManager.CompleteAllTrackedJobs();
            if(!_retirements.TryGetValue(owner,out var retirement))
            {
                BridgeShutdownCleanup.Rechecking(owner);
                retirement = new Retirement();
                _retirements.Add(owner,retirement);
                var system = World.GetOrCreateSystemManaged<PrefabSystem>();
                foreach(var prefab in PrefabCatalog.GetAll(system).Where(p=>OwnsPrefab(owner,p)))
                    if(system.TryGetEntity(prefab,out var entity)) retirement.Prefabs.Add(entity);
                var plan = BridgeInstanceRemoval.Collect(EntityManager, retirement.Prefabs,
                    (networkPrefab, child) => IsPrivateObject(EntityManager, system, child, owner,
                        networkPrefab: networkPrefab));
                if ((plan.DeletedEntities.Count != 0 || plan.UpdatedEntities.Count != 0)
                    && (!BridgeDeferredRemoval.CanEditMap(owner) || BridgeBulkRemoval.MapWasClearedFor(owner)))
                {
                    // A tombstone still hides the catalogue entry in a different city.
                    // It never grants permission to edit that city's placed instances.
                    if (silent) HideOwner(owner, system);
                    Reject("Existing placed references require confirmation in this world.");
                    return;
                }
                if (!plan.CanApply(EntityManager, out var error)) { Reject(error); return; }
                stage = "map-application";
                if (!ReleaseOwnerTools(owner, system)) { Reject("No replacement road available."); return; }
                var tools = World.GetOrCreateSystemManaged<Game.Tools.ToolSystem>();
                if(plan.DeletedEntities.Contains(tools.selected)) tools.selected = Entity.Null;
                if (!ApplyMap(owner, plan)) { Reject("Map changed before application."); return; }
            }
            stage = "map-verification";
            if(!OriginalMapComplete(owner)
                || BridgeInstanceRemoval.HasPlacedReferences(EntityManager,retirement.Prefabs))
                return;
            stage = "catalogue-exclusion";
            var prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            if (!BridgePrefabRetirement.Ready(EntityManager, prefabs)) return;
            if (!HideOwner(owner, prefabs)) { Reject("Cannot release tools or hide the registered network."); return; }
            // Keep the original instance observations for another native update.
            // A delayed support can still appear after its parent edge disappeared.
            if (!retirement.Hidden)
            {
                retirement.Hidden = true;
                return;
            }
            stage = "logical-completion";
            var result = BridgeDeferredRemoval.Result(owner);
            foreach (var network in retirement.Prefabs) _retiredNetworks[network] = owner;
            _retirements.Remove(owner);
            bool batched = BridgeBulkRemoval.MapWasClearedFor(owner);
            BridgeDeferredRemoval.Complete(owner,true);
            if (batched)
            {
                BridgeBuilder.UI.BridgeBuilderUISystem.SyncVerifiedRemoval(new[] { owner });
                BridgeBulkRemoval.Completed(owner, true, CommitBatch);
                return;
            }
            CommitOwner(owner);
            if(!silent) BridgeRuntimeRequests.Complete("Deleted",result.Name,result.Count);
            BridgeBuilder.UI.BridgeBuilderUISystem.RequestRefresh();
        }
        catch(Exception e)
        {
            Reject(e.Message, e);
        }

        void Reject(string reason, Exception? cause = null)
        {
            _retirements.Remove(owner);
            BridgeDeferredRemoval.Complete(owner,false);
            BridgeBulkRemoval.Completed(owner,false);
            if(!silent) BridgeRuntimeRequests.CompleteReportedFailure(BridgeDeferredRemoval.FailureStatus(owner, "DeleteIncomplete"));
            var log = silent ? BridgeDeferredRemoval.SilentLog : Mod.Log;
            var message = $"Bridge logical deletion incomplete; UUID={owner}; stage={stage}; remainingCount=1. {reason}";
            if (cause == null) log.Error(message);
            else log.Error(cause, message);
        }
    }

    private void CommitOwner(string owner)
    {
        _observations.Completed(owner, _retired);
        BridgeShutdownCleanup.LogicallyCompleted(owner,
            GameManager.instance.gameMode == GameMode.MainMenu ? null : CheckRetiredMap);
    }

    private bool BatchPrivate(Entity child) =>
        PrivateAsset(EntityManager, World.GetOrCreateSystemManaged<PrefabSystem>(), child, out _) is { } id
            && BridgeBulkRemoval.IncludesMapOwner(id);

    // A later native update can return a network or rebuild a support after
    // the UI request finished. Read once, before losing the live world. Never
    // edit the city or grant a new cleanup permission from this observation.
    private void CheckRetiredMap()
    {
        if (!World.IsCreated || World.GetExistingSystemManaged<PrefabSystem>() is not { } system)
        {
            BridgeShutdownCleanup.CancelCleanup();
            return;
        }
        string? Origin(Entity network)
        {
            if (_retiredNetworks.TryGetValue(network, out var owner)) return owner;
            if (system.TryGetPrefab<PrefabBase>(network, out var root) && root != null
                && BridgeAssetInfo.TryFileOwner(root.name, out var id) && OwnsPrefab(id, root)) return id;
            foreach (var candidate in _retiredNetworks.Values) BridgeShutdownCleanup.Rechecking(candidate);
            return null;
        }
        EntityManager.CompleteAllTrackedJobs();
        foreach (var entity in BridgeInstanceRemoval.PlacedPrefabs(EntityManager, includeDeleted: true))
        {
            if (_retiredNetworks.TryGetValue(entity, out var owner)) BridgeShutdownCleanup.Rechecking(owner);
            else if (system.TryGetPrefab<PrefabBase>(entity, out var root) && root != null
                && BridgeAssetInfo.TryFileOwner(root.name, out var id) && BridgeShutdownCleanup.CurrentCompletion(id)
                && OwnsPrefab(id, root)) BridgeShutdownCleanup.Rechecking(id);
        }
        _retired.Recheck(EntityManager,
            (network, child) => Origin(network) is { } owner && PrivateAsset(EntityManager, system, child, out _) == owner,
            network => { if (Origin(network) is { } owner) BridgeShutdownCleanup.Rechecking(owner); },
            child =>
            {
                if (PrivateAsset(EntityManager, system, child, out _) is { } id) BridgeShutdownCleanup.Rechecking(id);
            });
    }

    // All provisional owners stay observed until the last owner clears both
    // catalogues. Native updates can recreate an edge or a private support
    // while another owner is still waiting for its menu and tools to drain.
    private string? CommitBatch(IReadOnlyList<string> owners)
    {
        var system = World.GetOrCreateSystemManaged<PrefabSystem>();
        if (!BridgePrefabRetirement.Ready(EntityManager, system))
            return "Native prefab updates resumed before batch completion.";
        EntityManager.CompleteAllTrackedJobs();
        foreach (var owner in owners)
            if (!BridgeDeferredRemoval.Verify(owner)) return "Removal no longer authorized: " + owner;
        if (!_observations.IsComplete(EntityManager, owners, BatchPrivate))
            return "Retiring bridge structures remain at batch completion.";
        var targets = new HashSet<string>(owners, StringComparer.Ordinal);
        var networks = new HashSet<Entity>(_mapPrefabs);
        foreach (var root in PrefabCatalog.GetAll(system).OfType<NetGeometryPrefab>())
        {
            if (root == null || !BridgeAssetInfo.TryFileOwner(root.name, out var id)
                || !targets.Contains(id) || !OwnsPrefab(id, root) || !system.TryGetEntity(root, out var entity)) continue;
            if (EntityManager.HasComponent<UIObjectData>(entity)
                && EntityManager.GetComponentData<UIObjectData>(entity).m_Group != Entity.Null)
                return "Retiring bridge is still in the construction menu: " + id;
            if (BridgeRemovalMenu.HasUpgradeEntry(EntityManager, entity))
                return "Retiring bridge is still in the upgrade menu: " + id;
            networks.Add(entity);
        }
        if (BridgeInstanceRemoval.HasPlacedReferences(EntityManager, networks))
            return "A retiring bridge network was placed before batch completion.";
        foreach (var owner in owners) CommitOwner(owner);
        return null;
    }

    private bool _menusChanged;
    private bool HideOwner(string owner, PrefabSystem prefabs)
    {
        if (!ReleaseOwnerTools(owner, prefabs)) return false;
        foreach (var root in PrefabCatalog.GetAll(prefabs).Where(p => OwnsPrefab(owner, p)))
        {
            BridgeDeferredRemoval.BeginMutation(owner);
            if (!HideMenu(owner, prefabs, root)) return false;
        }
        BridgeDeferredRemoval.PendingMenuHides.Remove(owner);
        return true;
    }

    private bool ReleaseOwnerTools(string owner, PrefabSystem prefabs) =>
        BridgeToolRetirement.Release(World.GetOrCreateSystemManaged<Game.Tools.ToolSystem>(),
            World.GetExistingSystemManaged<Game.Tools.NetToolSystem>(), p => OwnsPrefab(owner, p),
            () => PrefabCatalog.GetAll(prefabs).OfType<RoadPrefab>()
                .FirstOrDefault(p => p.isBuiltin && prefabs.TryGetEntity(p, out _)));

    // One plan lets shared junctions see all retiring bridge prefabs before choosing a surviving road.
    private int FinishMapRemoval()
    {
        if(!BridgePrefabRetirement.Ready(EntityManager,World.GetOrCreateSystemManaged<PrefabSystem>())) return -1;
        try
        {
            EntityManager.CompleteAllTrackedJobs();
            if (_mapRemoval == null || _mapBatch != BridgeBulkRemoval.ActiveBatch)
            {
                _mapBatch = BridgeBulkRemoval.ActiveBatch;
                var system = World.GetOrCreateSystemManaged<PrefabSystem>();
                _mapPrefabs.Clear();
                var tools = World.GetOrCreateSystemManaged<Game.Tools.ToolSystem>();
                bool stopPlacement = false;
                foreach (var p in PrefabCatalog.GetAll(system).OfType<NetGeometryPrefab>())
                {
                    if (p == null || !BridgeAssetInfo.TryFileOwner(p.name, out var owner)
                        || !BridgeBulkRemoval.IncludesMapOwner(owner) || !OwnsPrefab(owner, p)) continue;
                    if (system.TryGetEntity(p, out var entity))
                    {
                        if (!BridgeDeferredRemoval.CanEditMap(owner)
                            && BridgeInstanceRemoval.HasPlacedReferences(EntityManager, new HashSet<Entity> { entity }))
                            return BridgeBulkRemoval.RejectMap("A different world still uses " + owner + ". Confirm removal in this world.");
                        _mapPrefabs.Add(entity);
                    }
                    if (p == tools.activePrefab) stopPlacement = true;
                }
                // The plan can outlive this batch. Its private supports must keep
                // the original owner set even when a different batch is active.
                var owners = new HashSet<string>(BridgeBulkRemoval.Targets, StringComparer.Ordinal);
                var plan = BridgeInstanceRemoval.Collect(EntityManager, _mapPrefabs,
                    (networkPrefab, child) => IsPrivateObject(EntityManager, system, child, null, owners,
                        networkPrefab: networkPrefab));
                if (!plan.CanApply(EntityManager, out var error)) return BridgeBulkRemoval.RejectMap(error);
                if (stopPlacement) tools.ActivatePrefabTool(null);
                if (plan.DeletedEntities.Contains(tools.selected)) tools.selected = Entity.Null;
                if (!_observations.Apply(EntityManager, plan, BridgeBulkRemoval.Targets, BridgeBulkRemoval.BeginMapMutation))
                    return BridgeBulkRemoval.RejectMap("Map changed before application.");
                _mapRemoval = plan;
            }
            if (!_observations.IsComplete(EntityManager, BridgeBulkRemoval.Targets, BatchPrivate))
                return -1;
            if (BridgeInstanceRemoval.HasPlacedReferences(EntityManager, _mapPrefabs)) return -1;
            _batchDrained = true;
            return _mapRemoval.DeletedEntities.Count;
        }
        catch { _mapRemoval = null; throw; }
    }

    // A private prefab can identify the asset only after the instance's native
    // owner chain has been established. A shared node must match its own network.
    // A null network asks only whether a private asset could conflict with removal.
    internal static bool IsPrivateObject(EntityManager manager, PrefabSystem system, Entity child, string? owner,
        HashSet<string>? batchOwners = null, Entity networkPrefab = default)
    {
        var id = PrivateAsset(manager, system, child, out var fileBacked);
        if (id == null) return false;
        bool confirmed = owner == null ? batchOwners?.Contains(id) == true : owner == id;
        if (networkPrefab == Entity.Null) return confirmed || fileBacked;
        return confirmed && system.TryGetPrefab<PrefabBase>(networkPrefab, out var network)
            && network != null && BridgeOwnedDirectoryRemoval.RootName(id, network.name);
    }

    private static string? PrivateAsset(EntityManager manager, PrefabSystem system, Entity child, out bool fileBacked)
    {
        fileBacked = false;
        if (!manager.HasComponent<PrefabRef>(child)
            || !system.TryGetPrefab<PrefabBase>(manager.GetComponentData<PrefabRef>(child), out var prefab)
            || prefab == null || prefab.isBuiltin || prefab.isReadOnly) return null;
        var path = prefab.asset?.path;
        if (!BridgeAssetInfo.TryFileOwner(path, out var id) && !BridgeAssetInfo.TryFileOwner(prefab.name, out id))
            return null;
        if (string.IsNullOrWhiteSpace(path)) return id;
        var owned = BridgeOwnedDirectoryRemoval.AssetPath(UnityEngine.Application.persistentDataPath, id, path);
        fileBacked = owned != null && !BridgeAssetInfo.IsDependencyPath(owned, id);
        return fileBacked ? id : null;
    }

    private static bool OwnsPrefab(string owner, PrefabBase prefab) => BridgeRemovalNetwork.Owns(owner, prefab);

}
