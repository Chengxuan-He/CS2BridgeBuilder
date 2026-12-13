using System;
using System.Collections.Generic;
using Colossal.IO.AssetDatabase;
using Game.Prefabs;
using Unity.Entities;

namespace BridgeBuilder.Runtime;

internal static class BridgeUnlockSnapshot
{
    // For reconstructed archetypes: callers supply the measured native dependency
    // list as well as explicit rules. Do not substitute the selected road's graph.
    // Resource dependencies remain initialized native Prefabs; the original bridge
    // network itself need not exist. Mirrors Unlockable.LateInitialize filtering.
    internal static bool CaptureRequirements(IEnumerable<PrefabBase> dependencies,
        IEnumerable<PrefabBase> requireAll, IEnumerable<PrefabBase> requireAny,
        bool ignoreDependencies, PrefabSystem prefabs, EntityManager manager,
        out BridgeUnlockExpression rule)
    {
        rule = new();
        var children = new List<BridgeUnlockExpression>();
        var flags = new List<byte>();
        var captured = new Dictionary<Entity, BridgeUnlockExpression>();
        var completed = new HashSet<Entity>();
        bool Append(IEnumerable<PrefabBase> inputs, byte flag)
        {
            foreach (var source in inputs)
            {
                if (source == null) return false;
                if (!prefabs.IsUnlockable(source)) continue;
                if (!prefabs.TryGetEntity(source, out var entity) ||
                    !Capture(entity, prefabs, manager, captured, completed)) return false;
                children.Add(captured[entity]);
                flags.Add(flag);
            }
            return true;
        }
        if ((!ignoreDependencies && !Append(dependencies, 1)) ||
            !Append(requireAll, 1) || !Append(requireAny, 2)) return false;
        rule.Children = children.ToArray();
        rule.Flags = flags.ToArray();
        return true;
    }

    internal static bool Capture(PrefabBase source, PrefabSystem prefabs, EntityManager manager,
        out BridgeUnlockExpression rule)
    {
        rule = new();
        if (source == null || !prefabs.TryGetEntity(source, out var entity)) return false;
        var captured = new Dictionary<Entity, BridgeUnlockExpression>();
        if (!Capture(entity, prefabs, manager, captured, new HashSet<Entity>())) return false;
        rule = captured[entity];
        return true;
    }

    private static bool Capture(Entity root, PrefabSystem prefabs, EntityManager manager,
        Dictionary<Entity, BridgeUnlockExpression> captured, HashSet<Entity> completed)
    {
        Entity[]? Expand(Entity entity)
        {
            if (!manager.Exists(entity)
                || !prefabs.TryGetPrefab<PrefabBase>(entity, out var source) || source == null
                || manager.HasComponent<Game.Common.Created>(entity)) return null;
            var rule = new BridgeUnlockExpression();
            captured.Add(entity, rule);
            if (!manager.HasComponent<Locked>(entity)) return Array.Empty<Entity>();
            if (!manager.HasBuffer<UnlockRequirement>(entity)) return null;
            var requirements = manager.GetBuffer<UnlockRequirement>(entity, true);
            // Native manual/progression prefabs use a self-edge. Preserve their
            // identity, never their current state or a manually gated network.
            for (var i = 0; i < requirements.Length; i++)
                if (requirements[i].m_Prefab == entity)
                {
                    if (source is NetPrefab) return null;
                    rule.Kind = 1;
                    rule.Identity = source.GetPrefabID().ToUrlSegment();
                    return Array.Empty<Entity>();
                }
            var children = new Entity[requirements.Length];
            rule.Flags = new byte[requirements.Length];
            for (var i = 0; i < requirements.Length; i++)
            {
                var edge = requirements[i];
                rule.Flags[i] = (byte)edge.m_Flags;
                children[i] = edge.m_Prefab;
            }
            return children;
        }
        return BridgeUnlockGraph.Visit(root, Expand, (entity, children) =>
        {
            captured[entity].Children = Array.ConvertAll(children, child => captured[child]);
            return true;
        }, completed);
    }

    internal static bool? IsUnlocked(string identity, PrefabSystem prefabs, EntityManager manager)
    {
        var parts = identity.Split('/');
        if (parts.Length < 2 || parts.Length > 3) return null;
        var id = new PrefabID(Uri.UnescapeDataString(parts[0]), Uri.UnescapeDataString(parts[1]),
            parts.Length == 3 ? Colossal.Hash128.Parse(parts[2]) : default);
        if (!prefabs.TryGetPrefab(id, out var source) || source == null || source is NetPrefab
            || !prefabs.TryGetEntity(source, out var entity) || !manager.Exists(entity)
            || manager.HasComponent<Game.Common.Created>(entity)) return null;
        return !manager.HasComponent<Locked>(entity) || !manager.IsComponentEnabled<Locked>(entity);
    }

}
