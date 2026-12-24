using System;
using System.Collections.Generic;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

internal static class BridgeUnlockPolicy
{
    internal static bool Apply(NetGeometryPrefab root, BridgeStyleVariant variant, ExportReport report, List<PrefabBase> created)
        => Apply(root, variant.Donor, report, created);

    internal static bool Apply(NetGeometryPrefab root, PrefabBase source, ExportReport report, List<PrefabBase> created)
    {
        var world = World.DefaultGameObjectInjectionWorld;
        var prefabs = world?.GetExistingSystemManaged<PrefabSystem>();
        if (prefabs == null || source == null || ReferenceEquals(root, source)
            || !BridgeUnlockSnapshot.Capture(source, prefabs, world!.EntityManager, out var rule))
        {
            report.Failed(root.name, new InvalidOperationException("Original bridge unlock rules are not ready for an independent snapshot."));
            return false;
        }
        if (!BridgeNativeUnlock.Apply(root, rule, prefabs, created, out var error))
        { report.Failed(root.name, new InvalidOperationException(error)); return false; }
        return true;
    }

    internal static bool IsManagedBridge(NetGeometryPrefab bridge)
    {
        if (bridge == null || !BridgeAssetInfo.IsPrefabName(bridge.name)) return false;
        var ui = bridge.GetComponent<UIObject>();
        return ui != null && ui.name is string data && BridgeAssetMetadata.Decode(data, out var entry)
            && entry.PrefabName == bridge.name && !entry.Pending;
    }

    // A retained registration can still be selected from cached toolbar rows.
    // Check deletion independently of progression, even on an unlocked network.
    internal static bool PlacementBlocked(NetGeometryPrefab bridge, bool reportFailure = true)
    {
        if (bridge == null) return true;
        var name = bridge.name;
        if (string.IsNullOrEmpty(name) || name[0] != 'b' || (name.Length != 37 && name.Length != 43)
            || bridge.isBuiltin || bridge.isReadOnly) return false;
        try { return BridgeDeferredRemoval.ExcludedPrefab(bridge); }
        catch (Exception exception)
        {
            if (reportFailure) Mod.Log.Warn(exception, "Could not verify bridge placement eligibility: " + name);
            return true;
        }
    }

    internal static bool ToolbarLocked(NetGeometryPrefab bridge, PrefabSystem prefabs, EntityManager manager,
        bool nativeLocked, bool overrideAvailable, bool activation = false)
    {
        if (PlacementBlocked(bridge, activation)) return true;
        if (!nativeLocked || !overrideAvailable || Mod.Setting?.RemoveDevelopmentRestrictions != true) return nativeLocked;
        return !TryPrepareBuild(bridge, prefabs, manager, out var locked, activation) || locked;
    }

    // Locked is serialized by the game. Only the native UnlockSystem may advance progression.
    // A temporary exception affects this placement decision, never the root or auxiliary entities.
    internal static bool TryPrepareBuild(NetGeometryPrefab bridge, PrefabSystem prefabs,
        EntityManager manager, out bool locked, bool reportFailure = true)
    {
        locked = true;
        if (bridge == null) return false;
        try
        {
            if (!IsManagedBridge(bridge)) return false;

            bool? Available(PrefabBase network)
            {
                if (!prefabs.TryGetEntity(network, out var entity) || !manager.Exists(entity)) return null;
                if (network.GetComponent<Unlockable>() == null)
                {
                    // A registered auxiliary may be a native network without a gate.
                    // PrefabSystem gives unlockable entities both Locked and an
                    // UnlockRequirement buffer. Never infer "free" from a missing
                    // component on an owned, uninitialized or stale network.
                    var path = network.asset?.path;
                    if (network == bridge || BridgeAssetInfo.MatchesOwner(network.name, bridge.name)
                        || BridgeAssetInfo.MatchesOwner(path, bridge.name)
                        || (!network.isBuiltin && string.IsNullOrWhiteSpace(path))
                        || network.GetComponent<UnlockableBase>() != null
                        || manager.HasComponent<Game.Common.Created>(entity)
                        || !prefabs.TryGetPrefab<PrefabBase>(entity, out var registered)
                        || !ReferenceEquals(network, registered)) return null;
                    // PrefabSystem also derives gates from dependencies such as
                    // ServiceObject. Native waterways inherit the transport gate.
                    bool hasLock = manager.HasComponent<Locked>(entity);
                    bool hasRules = manager.HasBuffer<UnlockRequirement>(entity);
                    if (!hasLock && !hasRules) return true;
                    if (!hasLock || !hasRules || !prefabs.IsUnlockable(network)
                        || manager.GetBuffer<UnlockRequirement>(entity, true).Length == 0) return null;
                    if (!manager.IsComponentEnabled<Locked>(entity)) return true;
                    return BridgeNativeUnlock.EvaluateInitialized(network, prefabs, manager, reportFailure);
                }
                if (!manager.HasComponent<Locked>(entity) || !manager.IsComponentEnabled<Locked>(entity)) return true;
                return BridgeNativeUnlock.Evaluate(network, prefabs, manager, reportFailure);
            }

            var available = Available(bridge);
            if (!available.HasValue) return false;
            var allowed = available.Value;
            foreach (var entry in bridge.GetComponent<AuxiliaryNets>()?.m_AuxiliaryNets ?? Array.Empty<AuxiliaryNetInfo>())
            {
                if (entry?.m_Prefab == null || Available(entry.m_Prefab) is not bool deck) return false;
                allowed &= deck;
            }
            locked = !allowed && Mod.Setting?.RemoveDevelopmentRestrictions != true;
            return true;
        }
        catch (Exception exception)
        {
            if (reportFailure) Mod.Log.Warn(exception, $"Bridge unlock evaluation deferred for '{bridge.name}'.");
            return false;
        }
    }

}
