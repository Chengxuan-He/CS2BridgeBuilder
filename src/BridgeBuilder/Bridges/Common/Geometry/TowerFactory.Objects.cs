






using Game.Prefabs;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Unity.Mathematics;
using UnityEngine;


namespace BridgeBuilder.Bridges;

internal sealed partial class TowerFactory
{
    /// <summary>One widened object, derived from one authored object.</summary>
    private StaticObjectPrefab? Build(
        ObjectGeometryPrefab source,
        string name,
        float sourceRoadWidth,
        float deckWidth,
        Action<ObjectGeometryPrefab> role,
        bool hasReplacements = false)
    {
        {
            var slots = source.m_Meshes ?? Array.Empty<ObjectMeshInfo>();
            var parts = slots
                .Where(info => info?.m_Mesh is RenderPrefab)
                .ToArray();
            // A meshless parent can still own a visible child or a set of pillars.
            if (!hasReplacements && !slots.Any(info => info?.m_Mesh != null) &&
                (!source.TryGet<ObjectSubObjects>(out var children) ||
                 children?.m_SubObjects?.Any(child => child?.m_Object != null) != true))
            {
                _report.Warning($"'{name}' was not generated: '{source.name}' has no readable mesh.");
                return null;
            }

            // One shift for the whole tower, measured across all of its parts together.
            //
            // Measuring each part on its own was the first version, and it took a tower apart: the
            // crossbeam is narrower than the legs it sits on, so it was told to spread by more than
            // they were, and the pieces no longer met. A tower is one object that happens to be
            // modelled in pieces, so the pieces move as one.
            // The shift is what puts the tower the archetype's distance outside the cables, which is
            // what the distance is measured to. At the tower's own width it is zero and the result is
            // that tower unchanged, which is the property the self test checks. `authored` stays the
            // road, because half the road is where the legs begin and that is a different quantity.
            var authored = sourceRoadWidth > 0f ? sourceRoadWidth : WidthOf(parts);
            // From where the cables ended up, not from the road - see ExtraFor. The two agree
            // whenever the tower and the cables came from the same bridge, and only the cables
            // are right when they did not.
            var extra = ExtraFor(parts, authored, deckWidth);

            // m_ParentMesh indexes the authored slots, including optional entries.
            // Measure renderable parts only, then keep the full slot order.
            var meshes = new ObjectMeshInfo[slots.Length];
            int renderIndex = 0;
            var partExtras = new Dictionary<ObjectMeshInfo, float>();
            for (int index = 0; index < slots.Length; index++)
            {
                var info = slots[index];
                if (info == null) return null;
                var mesh = meshes[index] = new ObjectMeshInfo
                {
                    m_Mesh = info.m_Mesh,
                    m_Position = info.m_Position,
                    m_Rotation = info.m_Rotation,
                    m_RequireState = info.m_RequireState,
                    m_IsPlaceholder = info.m_IsPlaceholder,
                };
                if (info.m_Mesh is not RenderPrefab sourceMesh) continue;
                var partExtra = ExtraForPart(info, extra);
                if (_structureWidths.HasValue)
                {
                    partExtra = BridgeTowers.WhiteTrussArchWidths.TowerPartExtra(
                        _styleId, sourceMesh.name,
                        _structureWidths.Value.Inner, partExtra);
                }
                partExtras[info] = partExtra;
                var widened = Widen(sourceMesh, name, renderIndex++, partExtra);
                if (widened == null)
                {
                    _report.Warning($"'{name}' could not derive mesh {index} ('{sourceMesh.name}') from '{source.name}'.");
                    return null;
                }

                // The part keeps where it sat, carried outward by the same shift as its vertices.
                // Zeroing these was what collapsed the base, the shaft and the top onto one another.
                var position = info.m_Position;
                if (Math.Abs(position.x) > 0.001f)
                {
                    if (TrussArch02Geometry.IsRecorded(_styleId, sourceMesh.name)
                        && _structureWidths.HasValue)
                    {
                        position.x += position.x > 0f
                            ? _structureWidths.Value.InnerRight
                                - TrussArch02Geometry.PrototypeSectionInnerRight
                            : -(_structureWidths.Value.InnerLeft
                                - TrussArch02Geometry.PrototypeSectionInnerLeft);
                    }
                    else
                    {
                        position.x += position.x > 0f
                            ? partExtra * 0.5f
                            : -partExtra * 0.5f;
                    }
                }

                mesh.m_Mesh = widened;
                mesh.m_Position = position;
            }

            var tower = ScriptableObject.CreateInstance<StaticObjectPrefab>();
            _created.Add(tower);
            tower.name = name;
            tower.m_Meshes = meshes;

            // Everything that is not geometry comes from the template.
            //
            // Not from the prefab this was derived from. The tower a bridge is built around may not be
            // installed - a road can be converted with nothing of the style present but the numbers -
            // and a generated tower still has to behave like a tower. BridgeTowerTemplate holds what
            // one is, read out of the game once and written down, so the result does not depend on the
            // archetype being there to copy from.
            role(tower);

            if (_styleId is "GoldenGate" or "GoldenGateDouble")
            {
                // The Golden Gate foundation is a Base candidate, not another standalone
                // shaft. Keep its native role after binding the generated placeholder.
                if (source.TryGet<PillarObject>(out var authoredPillar))
                {
                    var pillar = tower.AddOrGetComponent<PillarObject>();
                    pillar.m_Type = authoredPillar.m_Type;
                    pillar.m_AnchorOffset = authoredPillar.m_AnchorOffset;
                    pillar.m_VerticalPillarOffsetRange = authoredPillar.m_VerticalPillarOffsetRange;
                    pillar.active = authoredPillar.active;
                }

                // Native anchorages explicitly forbid terrain raising AND lowering. Without
                // this component their below-origin geometry excavates a hole at each end.
                if (source.TryGet<BuildingTerraformOverride>(out var terraform))
                    tower.AddComponentFrom(terraform);
                tower.m_Circular = source.m_Circular;
            }

            // Lights and other props mounted on the authored object are part of the tower, not part of
            // the selected road. Earlier generation rebuilt only the placeholder/pillar role and
            // silently discarded ObjectSubObjects, so lit archetypes produced unlit towers. Carry the
            // component whole, then translate each side-mounted child by the same delta as the mesh it
            // names through m_ParentMesh. The light prefab still owns its EffectSource, colour, range
            // and culling data; retaining that exact reference preserves the authored light effect.
            CarryAuthoredSubObjects(source, tower, partExtras, extra, name);

            return tower;
        }
    }

    /// <summary>
    /// Carries tower-mounted props, including every authored light, without classifying them by name.
    /// A child object is a rigid part: a non-zero x position follows its parent mesh's half-width
    /// displacement, while a child on x = 0 remains on the centre line. All non-positional fields and
    /// all referenced effect prefabs remain those of the archetype.
    /// </summary>
    private void CarryAuthoredSubObjects(
        ObjectGeometryPrefab source,
        ObjectGeometryPrefab target,
        IReadOnlyDictionary<ObjectMeshInfo, float> partExtras,
        float objectExtra,
        string name)
    {
        if (!source.TryGet<ObjectSubObjects>(out var authored) || authored == null) return;

        target.AddComponentFrom(authored);
        if (!target.TryGet<ObjectSubObjects>(out var carried) || carried == null)
        {
            _report.Defect(string.Format(
                CultureInfo.InvariantCulture,
                "'{0}' did not retain the archetype's ObjectSubObjects component, so its mounted "
                + "lights and props were not published.",
                name));
            return;
        }

        var entries = carried.m_SubObjects ?? Array.Empty<ObjectSubObjectInfo>();
        var sourceParts = source.m_Meshes ?? Array.Empty<ObjectMeshInfo>();

        for (var entryIndex = 0; entryIndex < entries.Length; entryIndex++)
        {
            var entry = entries[entryIndex];
            if (entry == null) continue;

            var childExtra = objectExtra;
            var parent = entry.m_ParentMesh;
            if (parent >= 0
                && parent < sourceParts.Length
                && sourceParts[parent] != null
                && partExtras.TryGetValue(sourceParts[parent], out var recordedExtra))
            {
                childExtra = recordedExtra;
            }

            var position = entry.m_Position;
            // Native ornament-mounted lamps 16..33: move their mounting points with
            // the complete fan, without scaling/rotating the light prefab itself.
            if (_styleId == "SuspensionGolden" && source.name == "SuspensionBridge03NetPillar"
                && entries.Length == 40 && parent == 0 && entryIndex >= 16 && entryIndex <= 33)
            {
                if (entryIndex == 16 || entryIndex == 25) position.x = 0f;
                entry.m_Position = GoldenOrnamentGeometry.Position(position, childExtra);
                continue;
            }
            var shift = childExtra * 0.5f;
            var movedX = position.x == 0f
                ? position.x
                : position.x + (position.x > 0f ? shift : -shift);
            position.x = movedX;
            entry.m_Position = position;
        }
    }

    /// <summary>
    /// How wide the whole tower is: the outermost reach of any of its parts, counting where each part
    /// sits as well as how wide it is.
    /// </summary>
    private static float WidthOf(ObjectMeshInfo[] parts)
    {
        var width = 0f;
        foreach (var info in parts)
        {
            if (info.m_Mesh is not RenderPrefab mesh) continue;
            var bounds = mesh.bounds;
            var reach = math.max(
                Math.Abs(info.m_Position.x + bounds.max.x),
                Math.Abs(info.m_Position.x + bounds.min.x));
            width = math.max(width, reach * 2f);
        }

        return width;
    }

    /// <summary>
    /// A generated placeholder and the generated object it turns into, mirroring the pair the bridge
    /// already had.
    ///
    /// The placeholder is what the net references and what carries the placement behaviour - including
    /// how far down the tower reaches - so it is built from the authored placeholder and keeps its
    /// components. The replacement is built from the object the game would have substituted, which is
    /// where the materials live. Neither half is invented; each is the widened form of the half it
    /// stands in for.
    /// </summary>
    private ObjectPrefab? CreatePair(
        ObjectGeometryPrefab placeholder, string name, float sourceRoadWidth, float deckWidth)
    {
        var concretes = Concretes(placeholder, name);

        // The placeholder is built from the placeholder, exactly as the game builds its own.
        //
        // It was built from the replacement's geometry for a while, on the reasoning that a placeholder
        // holding only the shaft would hang in the air if the swap ever failed. Read out of the game,
        // the reference does not do that:
        //
        //     5LaneSuspensionBridgePillar Placeholder   1 part,  y 0..86.55
        //     5LaneSuspensionBridgePillar               3 parts, y -10..86.55
        //
        // The shaft alone is what a placeholder is meant to be. Padding it out is a second difference
        // from the reference laid over whatever the first one was, and differences from the reference
        // are what every fault here has turned out to be.
        var stand = Build(
            placeholder, name, sourceRoadWidth, deckWidth, BridgeTowerTemplate.ApplyToPlaceholder,
            hasReplacements: concretes.Length != 0);
        if (stand == null) return null;

        if (concretes.Length == 0) return stand;

        // Every replacement, not the likeliest one.
        //
        // A standalone pillar is not stretched to reach the ground - SubObjectSystem compares each
        // candidate's own height against the gap between the deck and the terrain and takes one that
        // covers it. The placeholder stands for a set of them at different heights, and that set is how
        // one bridge serves a crossing of any depth. Deriving only the most probable member leaves a
        // single height: high enough for the bridge it was copied from, and short of the ground for a
        // taller one, which is a tower hanging in the air with nothing under it.
        foreach (var concrete in concretes)
        {
            var replacement = Build(
                concrete,
                string.Format(CultureInfo.InvariantCulture, "{0} {1}", name, concrete.name),
                sourceRoadWidth,
                deckWidth,
                tower => BridgeTowerTemplate.ApplyToReplacement(tower, stand));
            if (replacement == null) return null;
        }

        return stand;
    }

    /// <summary>
    /// Every object a placeholder can turn into, shortest first.
    ///
    /// All of them, not the likeliest. A standalone pillar is never stretched to reach the ground:
    /// <c>SubObjectSystem.CreateSubObject</c> reads each candidate's own <c>ObjectGeometryData.m_Size.y</c>,
    /// takes off its placement offset, and compares what is left against the gap between the deck and
    /// the terrain. The placeholder stands for a set of pillars at different heights, and that set is
    /// how one bridge serves a crossing of any depth.
    /// </summary>
    private ObjectGeometryPrefab[] Concretes(ObjectGeometryPrefab placeholder, string name)
    {
        if (!placeholder.Has<PlaceholderObject>()) return Array.Empty<ObjectGeometryPrefab>();

        var found = new List<ObjectGeometryPrefab>();
        foreach (var candidate in _prefabs.OfType<ObjectGeometryPrefab>())
        {
            if (!candidate.TryGet<SpawnableObject>(out var spawnable)) continue;
            if (spawnable?.m_Placeholders == null) continue;
            if (!spawnable.m_Placeholders.Any(entry => ReferenceEquals(entry, placeholder))) continue;

            found.Add(candidate);
        }

        if (found.Count == 0)
        {
            _report.Warning(string.Format(
                CultureInfo.InvariantCulture,
                "'{0}': nothing declares itself a replacement for the placeholder '{1}', so the tower "
                + "keeps the placeholder's stand-in surface and will render untextured.",
                name, placeholder.name));
            return Array.Empty<ObjectGeometryPrefab>();
        }

        return found.OrderBy(HeightOf).ToArray();
    }

    /// <summary>
    /// How tall an object's meshes reach, counting where each part sits as well as how tall it is.
    /// </summary>
    private static float HeightOf(ObjectGeometryPrefab prefab)
    {
        var top = float.MinValue;
        var bottom = float.MaxValue;

        foreach (var info in prefab.m_Meshes ?? Array.Empty<ObjectMeshInfo>())
        {
            if (info?.m_Mesh is not RenderPrefab mesh) continue;
            top = Math.Max(top, info.m_Position.y + mesh.bounds.max.y);
            bottom = Math.Min(bottom, info.m_Position.y + mesh.bounds.min.y);
        }

        return top > bottom ? top - bottom : 0f;
    }

    /// <summary>Whether a prefab of this name is already registered, generated or shipped.</summary>
    private bool Exists(string name)
    {
        // _created matters when one long-lived factory creates several bridges at runtime: the first
        // bridge's dependencies may not have been published to PrefabSystem yet, but their names are
        // already reserved and the next bridge must not create a second prefab under the same key.
        return _created.Any(candidate => candidate != null
                && string.Equals(candidate.name, name, StringComparison.Ordinal))
            || _prefabs
            .Any(candidate => candidate != null
                && string.Equals(candidate.name, name, StringComparison.Ordinal));
    }

    private ObjectGeometryPrefab? Find(string towerName)
    {
        return _prefabs
            .OfType<ObjectGeometryPrefab>()
            .FirstOrDefault(candidate => string.Equals(candidate.name, towerName, StringComparison.Ordinal));
    }

}
