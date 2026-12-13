using System;
using System.Collections.Generic;
using System.Linq;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;

// Native Sidewalk Piece 3.5 - NoTram uses BasculeBridgeBarrier01 Placeholder
// for LevelCrossing. Highway Shoulder 2 uses Traffic Sign Placeholder instead.
// Adapt the producer in the hidden mechanism node, retaining native node ownership.
internal static class MovableBarrierRules
{
    internal static void Apply(string owner, NetSectionInfo[] sections,
        ref PrefabBase[] created, ObjectPrefab barrier)
    {
        var owned = new List<PrefabBase>(created);
        var writable = new HashSet<PrefabBase>(owned);
        var converted = new Dictionary<NetSectionPrefab, NetSectionPrefab>();
        var copies = new Dictionary<NetPiecePrefab, NetPiecePrefab>();
        try
        {
            if (sections == null) throw new InvalidOperationException("Missing road sections.");
            foreach (var entry in sections)
            {
                if (entry == null) throw new InvalidOperationException("Missing road section entry.");
                if (entry.m_RequireAll?.Contains(NetPieceRequirements.FixedNodeSize) == true
                    && entry.m_RequireAll.Contains(NetPieceRequirements.Node))
                    entry.m_Section = MovableSectionGraph.Rewrite(entry.m_Section, converted, Piece,
                        source => (NetSectionPrefab)Writable(source));
            }
            created = owned.ToArray();
        }
        catch
        {
            // Private section clones have not yet been adopted by the factory.
            foreach (var prefab in owned)
            {
                foreach (var component in prefab.components) UnityEngine.Object.DestroyImmediate(component);
                UnityEngine.Object.DestroyImmediate(prefab);
            }
            throw;
        }

        PrefabBase Writable(PrefabBase source)
        {
            if (writable.Contains(source)) return source;
            var copy = source.Clone(owner + " Barrier " + source.GetType().Name + " " + owned.Count);
            owned.Add(copy);
            writable.Add(copy);
            foreach (var component in copy.components) component.prefab = copy;
            return copy;
        }

        NetPiecePrefab Piece(NetPiecePrefab source)
        {
            if (copies.TryGetValue(source, out var known)) return known;
            var result = source;
            if (source.TryGet<NetPieceObjects>(out var objects))
            {
                var rules = new List<NetPieceObjectInfo>();
                var changed = false;
                foreach (var rule in MovableSectionObjects.ObjectRules(objects))
                {
                    if (rule == null || rule.m_Object == null)
                        throw new InvalidOperationException("Missing road piece object.");
                    if (rule.m_Object.name != "Traffic Sign Placeholder"
                        || (rule.m_RequireNone ?? Array.Empty<NetPieceRequirements>()).Contains(NetPieceRequirements.LevelCrossing))
                    { rules.Add(rule); continue; }
                    // Keep ordinary signs outside crossings. Preserve all original placement,
                    // handedness and independent requirements; change only crossing identity.
                    var all = rule.m_RequireAll ?? Array.Empty<NetPieceRequirements>();
                    if (!all.Contains(NetPieceRequirements.LevelCrossing))
                        rules.Add(Copy(rule, rule.m_Object, all,
                            (rule.m_RequireNone ?? Array.Empty<NetPieceRequirements>()).Concat(new[] { NetPieceRequirements.LevelCrossing }).ToArray()));
                    rules.Add(Copy(rule, barrier, all.Concat(new[] { NetPieceRequirements.LevelCrossing }).Distinct().ToArray(), rule.m_RequireNone));
                    changed = true;
                }
                if (changed)
                {
                    result = (NetPiecePrefab)Writable(source);
                    result.GetComponent<NetPieceObjects>().m_PieceObjects = rules.ToArray();
                }
            }
            copies.Add(source, result);
            return result;
        }
    }

    private static NetPieceObjectInfo Copy(NetPieceObjectInfo rule, ObjectPrefab prefab,
        NetPieceRequirements[] all, NetPieceRequirements[]? none) => new NetPieceObjectInfo
    {
        m_Object = prefab, m_Position = rule.m_Position, m_Offset = rule.m_Offset,
        m_Rotation = rule.m_Rotation, m_RequireAll = all, m_RequireAny = rule.m_RequireAny,
        m_RequireNone = none ?? Array.Empty<NetPieceRequirements>(), m_Probability = rule.m_Probability, m_MinLength = rule.m_MinLength,
        m_CurveOffsetRange = rule.m_CurveOffsetRange, m_Spacing = rule.m_Spacing,
        m_UseCurveRotation = rule.m_UseCurveRotation, m_FlipWhenInverted = rule.m_FlipWhenInverted,
        m_EvenSpacing = rule.m_EvenSpacing, m_SpacingOverride = rule.m_SpacingOverride
    };
}
