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
    private DateTime _mapStarted;
    private long _mapBatch;
    private bool? _batchDrained;
    private readonly BridgeRemovalObservations _observations = new();
    private BridgeInstanceRemoval.RetiredStructures _retired = new();
    private readonly Dictionary<Entity, string> _retiredNetworks = new();
    private EntityQuery _menuChanges;
    private readonly Dictionary<Entity,string> _hiddenMenus = new();
    private bool _checkMenus;

    internal void ApplyMap(string owner, BridgeInstanceRemoval plan) =>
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
        internal DateTime Began = DateTime.UtcNow;
        internal readonly HashSet<Entity> Prefabs = new();
        internal bool Hidden;
    }
    private readonly Dictionary<string,Retirement> _retirements = new(StringComparer.Ordinal);

    protected override void OnCreate()
    {
        base.OnCreate();
        _menuChanges = GetEntityQuery(ComponentType.ReadOnly<PrefabData>(), ComponentType.ReadOnly<UIObjectData>());
        _menuChanges.SetChangedVersionFilter(ComponentType.ReadOnly<UIObjectData>());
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
        if (BridgeRenderDiagnosticSession.ReadOnlyAssets) return;
        if (!BridgePrefabRetirement.ContextReady)
        {
            _mapStarted = DateTime.UtcNow;
            foreach (var active in _retirements.Values) active.Began = _mapStarted;
        }
        if (_mapBatch != BridgeBulkRemoval.ActiveBatch) _mapRemoval = null;
        _batchDrained = null;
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

    // Native UIObject.LateInitialize can restore a group without a catalogue
    // event. Only inspect previously hidden entities when UI data changed.
    private void CheckRebuiltMenus()
    {
        if (_hiddenMenus.Count == 0) return;
        _checkMenus |= !_menuChanges.IsEmpty;
        if (!_checkMenus || !BridgePrefabRetirement.ContextReady) return;
        _checkMenus = false;
        List<Entity>? stale = null;
        foreach (var pair in _hiddenMenus)
        {
            if (!EntityManager.Exists(pair.Key))
                (stale ??= new()).Add(pair.Key);
            else if (!EntityManager.HasComponent<UIObjectData>(pair.Key)
                     || EntityManager.GetComponentData<UIObjectData>(pair.Key).m_Group == Entity.Null)
                continue;
            BridgeDeferredRemoval.PendingMenuHides.Add(pair.Value);
        }
        if (stale != null) foreach (var entity in stale) _hiddenMenus.Remove(entity);
    }

    private void HideMenu(string owner, PrefabSystem system, PrefabBase root)
    {
        _menusChanged |= BridgeRemovalMenu.Hide(EntityManager, system, root);
        if (system.TryGetEntity(root, out var entity)) _hiddenMenus[entity] = owner;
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
                    if (OwnsPrefab(id, root)) HideMenu(id, system, root);
                }
                catch (Exception error) { BridgeDeferredRemoval.SilentLog.Error("Cannot hide tombstoned bridge " + id + ": " + error); }
            }
            RefreshHiddenMenus();
        }
        catch (Exception error) { BridgeDeferredRemoval.SilentLog.Error("Bridge catalogue exclusion failed: " + error); }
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
        try
        {
            BridgeDeferredRemoval.Verify(owner);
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
                    throw new IOException("Existing placed references require confirmation in this world.");
                }
                if(!plan.CanApply(EntityManager,out var error)) throw new IOException(error);
                ReleaseOwnerTools(owner, system);
                var tools = World.GetOrCreateSystemManaged<Game.Tools.ToolSystem>();
                if(plan.DeletedEntities.Contains(tools.selected)) tools.selected = Entity.Null;
                ApplyMap(owner, plan);
            }
            if(!OriginalMapComplete(owner)
                || BridgeInstanceRemoval.HasPlacedReferences(EntityManager,retirement.Prefabs))
            {
                if(DateTime.UtcNow-retirement.Began>TimeSpan.FromMinutes(2))
                    throw new IOException("Map removal did not complete; durable intent and files retained.");
                return;
            }
            var prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
            if (!BridgePrefabRetirement.Ready(EntityManager, prefabs)) return;
            HideOwner(owner, prefabs);
            // Keep the original instance observations for another native update.
            // A delayed support can still appear after its parent edge disappeared.
            if (!retirement.Hidden)
            {
                retirement.Hidden = true;
                return;
            }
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
            if(!silent)
            {
                Mod.Log.Info("Bridge logical deletion complete; files pending verified shutdown: "+owner);
                BridgeRuntimeRequests.Complete("Deleted",result.Name,result.Count);
            }
            BridgeBuilder.UI.BridgeBuilderUISystem.RequestRefresh();
        }
        catch(Exception e)
        {
            _retirements.Remove(owner);
            BridgeDeferredRemoval.Complete(owner,false);
            BridgeBulkRemoval.Completed(owner,false);
            if(!silent) BridgeRuntimeRequests.Complete(BridgeDeferredRemoval.FailureStatus(owner, "DeleteIncomplete"));
            (silent ? BridgeDeferredRemoval.SilentLog : Mod.Log).Error("Bridge logical deletion incomplete; UUID="+owner+"; stage=map-or-hide; remainingCount=1; "+e);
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
            throw new IOException("Cannot observe retiring networks after world disposal.");
        string Origin(Entity network) => _retiredNetworks.TryGetValue(network, out var owner) ? owner
            : throw new IOException("Cannot identify the original network for a retired structure: " + network);
        EntityManager.CompleteAllTrackedJobs();
        foreach (var entity in BridgeInstanceRemoval.PlacedPrefabs(EntityManager, includeDeleted: true))
        {
            if (_retiredNetworks.TryGetValue(entity, out var owner)) BridgeShutdownCleanup.Rechecking(owner);
            else if (system.TryGetPrefab<PrefabBase>(entity, out var root) && root != null
                && BridgeAssetInfo.TryFileOwner(root.name, out var id) && BridgeShutdownCleanup.CurrentCompletion(id)
                && OwnsPrefab(id, root)) BridgeShutdownCleanup.Rechecking(id);
        }
        _retired.Recheck(EntityManager,
            (network, child) => PrivateAsset(EntityManager, system, child, out _) == Origin(network),
            network => BridgeShutdownCleanup.Rechecking(Origin(network)),
            child =>
            {
                if (PrivateAsset(EntityManager, system, child, out _) is { } id) BridgeShutdownCleanup.Rechecking(id);
            });
    }

    // All provisional owners stay observed until the last owner clears both
    // catalogues. Native updates can recreate an edge or a private support
    // while another owner is still waiting for its menu and tools to drain.
    private void CommitBatch(IReadOnlyList<string> owners)
    {
        var system = World.GetOrCreateSystemManaged<PrefabSystem>();
        if (!BridgePrefabRetirement.Ready(EntityManager, system))
            throw new IOException("Native prefab updates resumed before batch completion.");
        EntityManager.CompleteAllTrackedJobs();
        foreach (var owner in owners) BridgeDeferredRemoval.Verify(owner);
        if (!_observations.IsComplete(EntityManager, owners, BatchPrivate))
            throw new IOException("Retiring bridge structures remain at batch completion.");
        var targets = new HashSet<string>(owners, StringComparer.Ordinal);
        var networks = new HashSet<Entity>(_mapPrefabs);
        foreach (var root in PrefabCatalog.GetAll(system).OfType<NetGeometryPrefab>())
        {
            if (root == null || !BridgeAssetInfo.TryFileOwner(root.name, out var id)
                || !targets.Contains(id) || !OwnsPrefab(id, root) || !system.TryGetEntity(root, out var entity)) continue;
            if (EntityManager.HasComponent<UIObjectData>(entity)
                && EntityManager.GetComponentData<UIObjectData>(entity).m_Group != Entity.Null)
                throw new IOException("Retiring bridge is still in the construction menu: " + id);
            networks.Add(entity);
        }
        if (BridgeInstanceRemoval.HasPlacedReferences(EntityManager, networks))
            throw new IOException("A retiring bridge network was placed before batch completion.");
        foreach (var owner in owners) CommitOwner(owner);
    }

    private bool _menusChanged;
    private void HideOwner(string owner, PrefabSystem prefabs)
    {
        ReleaseOwnerTools(owner, prefabs);
        foreach (var root in PrefabCatalog.GetAll(prefabs).Where(p => OwnsPrefab(owner, p)))
        {
            BridgeDeferredRemoval.BeginMutation(owner);
            HideMenu(owner, prefabs, root);
        }
        BridgeDeferredRemoval.PendingMenuHides.Remove(owner);
    }

    private void ReleaseOwnerTools(string owner, PrefabSystem prefabs) =>
        BridgeToolRetirement.Release(World.GetOrCreateSystemManaged<Game.Tools.ToolSystem>(),
            World.GetExistingSystemManaged<Game.Tools.NetToolSystem>(), p => OwnsPrefab(owner, p),
            () => PrefabCatalog.GetAll(prefabs).OfType<RoadPrefab>()
                .FirstOrDefault(p => p.isBuiltin && prefabs.TryGetEntity(p, out _))
                ?? throw new IOException("No registered built-in road can replace the retained tool selection."));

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
                Mod.Log.Info("Beginning confirmed bridge map removal before the native prefab update.");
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
                            throw new IOException("A different world still uses " + owner + ". Confirm removal in this world.");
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
                if (!plan.CanApply(EntityManager, out var error)) throw new IOException(error);
                if (stopPlacement) tools.ActivatePrefabTool(null);
                if (plan.DeletedEntities.Contains(tools.selected)) tools.selected = Entity.Null;
                _mapRemoval = plan;
                _mapStarted = DateTime.UtcNow;
                Mod.Log.Info($"Applying bridge map removal: {plan.DeletedEntities.Count} retiring entities, {plan.UpdatedEntities.Count} surviving updates.");
                _observations.Apply(EntityManager, plan, BridgeBulkRemoval.Targets, BridgeBulkRemoval.BeginMapMutation);
            }
            if (!_observations.IsComplete(EntityManager, BridgeBulkRemoval.Targets, BatchPrivate))
            {
                if (DateTime.UtcNow - _mapStarted > TimeSpan.FromMinutes(2))
                    throw new IOException("The map still contains retiring bridge entities.");
                return -1;
            }
            if (BridgeInstanceRemoval.HasPlacedReferences(EntityManager, _mapPrefabs))
                throw new IOException("A bridge network still references a retiring map prefab.");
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
