using System;
using System.Collections.Generic;
using System.Linq;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Runtime;

internal static class BridgeNativeUnlock
{
    // Owned explicit groups can be evaluated from their persisted AND/OR rules. Carried native
    // gates use initialized dependency buffers and the same current-state test as UnlockSystem.
    internal static bool? Evaluate(PrefabBase root, PrefabSystem system, Unity.Entities.EntityManager manager,
        bool reportFailure = true)
    {
        var values = new Dictionary<PrefabBase, bool>();
        PrefabBase[]? Expand(PrefabBase prefab)
        {
            if (prefab == null) return null;
            var gate = prefab.GetComponent<Unlockable>();
            if (gate == null || !gate.m_IgnoreDependencies)
            {
                // Implicit gates read the initialized native buffer, including
                // Created/self/cyclic nodes kept locked by the native system.
                var value = gate == null
                    ? BridgeUnlockSnapshot.IsUnlocked(prefab.GetPrefabID().ToUrlSegment(), system, manager)
                    : EvaluateInitialized(prefab, system, manager, reportFailure);
                if (!value.HasValue) return null;
                values.Add(prefab, value.Value);
                return Array.Empty<PrefabBase>();
            }
            return (gate.m_RequireAll ?? Array.Empty<PrefabBase>())
                .Concat(gate.m_RequireAny ?? Array.Empty<PrefabBase>()).ToArray();
        }
        bool Resolve(PrefabBase prefab, PrefabBase[] children)
        {
            if (values.ContainsKey(prefab)) return true;
            var allCount = prefab.GetComponent<Unlockable>()!.m_RequireAll?.Length ?? 0;
            var all = true;
            var any = false;
            for (var i = 0; i < children.Length; i++)
                if (i < allCount) all &= values[children[i]];
                else any |= values[children[i]];
            values.Add(prefab, all && (allCount == children.Length || any));
            return true;
        }
        return BridgeUnlockGraph.Visit(root, Expand, Resolve) ? values[root] : null;
    }

    internal static bool? EvaluateInitialized(PrefabBase prefab, PrefabSystem system,
        Unity.Entities.EntityManager manager, bool reportFailure)
    {
        if (!system.TryGetEntity(prefab, out var entity) || !manager.Exists(entity)
            || !manager.HasBuffer<UnlockRequirement>(entity))
        {
            if (reportFailure) Mod.Log.Warn($"Bridge unlock requirements unavailable: '{prefab.name}' has no initialized native buffer.");
            return null;
        }
        var requirements = manager.GetBuffer<UnlockRequirement>(entity, true);
        var all = true;
        var any = false;
        var hasAny = false;
        for (var i = 0; i < requirements.Length; i++)
        {
            var requirement = requirements[i];
            if (!manager.Exists(requirement.m_Prefab))
            {
                if (reportFailure) Mod.Log.Warn($"Bridge unlock requirements unavailable: '{prefab.name}' requirement {i} has no live entity.");
                return null;
            }
            var unlocked = !manager.HasComponent<Locked>(requirement.m_Prefab)
                || !manager.IsComponentEnabled<Locked>(requirement.m_Prefab);
            if ((requirement.m_Flags & UnlockFlags.RequireAll) != 0) all &= unlocked;
            if ((requirement.m_Flags & UnlockFlags.RequireAny) != 0)
            { hasAny = true; any |= unlocked; }
        }
        // Mirrors Game.Prefabs.UnlockSystem.CheckUnlockRequirementsJob. No graph mutation,
        // guessed progression state, Created-marker bypass in snapshotting, or disk rewrite.
        return all && (!hasAny || any);
    }

    // An auxiliary link can refer to a registered source. Installing a snapshot
    // on one network never implies permission to change any other network.
    internal static bool Apply(NetGeometryPrefab root, BridgeUnlockExpression rule, PrefabSystem system,
        List<PrefabBase> created, out string error)
    {
        error = "";
        var groups = new List<(PrefabBase Prefab, Unlockable Gate, HashSet<PrefabBase> All, HashSet<PrefabBase> Any)>();
        var failure = "Invalid or cyclic unlock expression.";
        var resolved = new Dictionary<BridgeUnlockExpression, PrefabBase>();
        bool adopted = false;
        PrefabBase? ConvertRule(BridgeUnlockExpression expression)
        {
            if (expression.Kind == 1)
            {
                var parts = expression.Identity.Split('/');
                var id = new PrefabID(Uri.UnescapeDataString(parts[0]), Uri.UnescapeDataString(parts[1]),
                    parts.Length == 3 ? Colossal.Hash128.Parse(parts[2]) : default);
                if (!system.TryGetPrefab(id, out var leaf) || leaf == null || leaf is NetPrefab)
                { failure = "Unlock requirement unavailable: " + expression.Identity; return null; }
                return leaf;
            }
            var all = new List<PrefabBase>(); var any = new List<PrefabBase>();
            for (var i = 0; i < expression.Children.Length; i++)
            {
                var child = resolved[expression.Children[i]];
                if ((expression.Flags[i] & 1) != 0) all.Add(child);
                if ((expression.Flags[i] & 2) != 0) any.Add(child);
            }
            // Equal native requirement sets share one owned node within this bridge.
            // Never share private nodes across independently persisted bridge owners.
            foreach (var existing in groups)
                if (existing.All.SetEquals(all) && existing.Any.SetEquals(any)) return existing.Prefab;
            var group = ScriptableObject.CreateInstance<AssetPackPrefab>();
            group.name = root.name + " Unlock " + groups.Count;
            var gate = group.AddComponent<Unlockable>();
            gate.m_IgnoreDependencies = true;
            gate.m_RequireAll = all.Distinct().ToArray();
            gate.m_RequireAny = any.Distinct().ToArray();
            groups.Add((group, gate, new HashSet<PrefabBase>(all), new HashSet<PrefabBase>(any)));
            return group;
        }
        try
        {
            if (!rule.Visit(expression =>
            {
                var converted = ConvertRule(expression);
                if (converted == null) return false;
                resolved.Add(expression, converted);
                return true;
            })) { error = failure; return false; }
            var requirement = resolved[rule];
            var rootGroup = groups.Find(group => group.Prefab == requirement);
            var rootAll = rootGroup.Gate?.m_RequireAll ?? new[] { requirement };
            var rootAny = rootGroup.Gate?.m_RequireAny ?? Array.Empty<PrefabBase>();
            Install(root, rootAll, rootAny);
            // The outer AND/OR gate belongs on the network itself; no extra Prefab
            // is required to wrap the same native component.
            if (rootGroup.Gate != null)
            {
                groups.Remove(rootGroup);
                UnityEngine.Object.DestroyImmediate(rootGroup.Gate);
                UnityEngine.Object.DestroyImmediate(requirement);
            }
            created.AddRange(groups.Select(group => group.Prefab));
            adopted = true;
            return true;
        }
        catch (Exception exception) { error = exception.Message; return false; }
        finally
        {
            // A later unresolved or cyclic branch can invalidate a completed
            // sibling. Release only the groups allocated by this conversion.
            if (!adopted)
                foreach (var group in groups)
                {
                    UnityEngine.Object.DestroyImmediate(group.Gate);
                    UnityEngine.Object.DestroyImmediate(group.Prefab);
                }
        }
    }

    internal static void ApplyOwnedAuxiliaries(NetGeometryPrefab root, HashSet<PrefabBase> ownedNets)
    {
        if (!ownedNets.Contains(root))
            throw new InvalidOperationException("Missing private bridge root for unlock snapshot.");
        var links = root.GetComponent<AuxiliaryNets>()?.m_AuxiliaryNets;
        if (links == null || links.Length == 0) return;
        var gate = root.GetComponent<Unlockable>();
        if (gate == null || !gate.m_IgnoreDependencies || gate.m_RequireAll == null || gate.m_RequireAny == null)
            throw new InvalidOperationException("Missing bridge unlock snapshot.");
        var visited = new HashSet<PrefabBase>(ownedNets.Comparer) { root };
        foreach (var link in links)
            if (link?.m_Prefab is NetGeometryPrefab deck && deck != null &&
                ownedNets.Contains(deck) && visited.Add(deck))
                Install(deck, gate.m_RequireAll, gate.m_RequireAny);
    }

    private static void Install(NetGeometryPrefab net, PrefabBase[] all, PrefabBase[] any)
    {
        net.components.RemoveAll(c => c is UnlockableBase);
        var gate = net.AddComponent<Unlockable>();
        gate.m_IgnoreDependencies = true;
        gate.m_RequireAll = all.ToArray();
        gate.m_RequireAny = any.ToArray();
    }
}
