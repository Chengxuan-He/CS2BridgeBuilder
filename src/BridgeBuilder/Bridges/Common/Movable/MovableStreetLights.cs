using System;
using System.Collections.Generic;
using Game.Prefabs;
using Game.Prefabs.Effects;
using Unity.Mathematics;

namespace BridgeBuilder.Bridges;

// Preserve native road lighting ownership without a stationary duplicate of each moving lamp.
internal static class MovableStreetLights
{
    internal static ObjectPrefab CreateProducer(string owner, ObjectPrefab source, List<PrefabBase> created)
    {
        var result = (ObjectPrefab)Clone(owner, source, "Lighting Producer", created);
        if (result.TryGet<EffectSource>(out var effects)) RemoveEmptyEffects(effects);
        // A private placeholder has no registered replacements. Native node/edge aggregation
        // still sees StreetLightData and sets IsLit/AlwaysLit, but emits no stationary object.
        if (result.TryGet<SpawnableObject>(out var spawnable))
        {
            result.Remove<SpawnableObject>();
            UnityEngine.Object.DestroyImmediate(spawnable);
        }
        if (!result.Has<PlaceholderObject>()) result.AddComponent<PlaceholderObject>();
        return result;
    }

    internal static void Bind(string owner, StaticObjectPrefab mechanism,
        ObjectSubObjectInfo[] placements, List<PrefabBase> created)
    {
        // Preserve any existing root light conditions. An incompatible mechanism keeps
        // its authored effects and the lamp visuals without adding another controller.
        bool preserveRoot = false;
        if (mechanism.TryGet<EffectSource>(out var rootEffects) && rootEffects.m_Effects != null)
        {
            RemoveEmptyEffects(rootEffects);
            preserveRoot = rootEffects.m_Effects.Exists(effect =>
                ((effect.m_Effect.m_Conditions.m_RequiredFlags | effect.m_Effect.m_Conditions.m_ForbiddenFlags)
                    & EffectConditionFlags.LightsOff) != 0);
        }
        var defaults = new Dictionary<PrefabBase, PrefabBase>();
        var warned = new HashSet<ObjectPrefab>();
        T DefaultEffect<T>(T original) where T : PrefabBase
        {
            if (defaults.TryGetValue(original, out var existing)) return (T)existing;
            var copy = (T)Clone(owner, original, "Lamp Effect", created);
            if (copy.TryGet<EffectColor>(out var tint)) tint.m_Source = EffectColorSource.Effect;
            if (copy.TryGet<RandomTransform>(out var offset))
                offset.m_MinPosition = offset.m_MaxPosition = default;
            defaults.Add(original, copy);
            return copy;
        }
        var visuals = new Dictionary<ObjectPrefab, ObjectPrefab>();
        var effects = new List<EffectSource.EffectSettings>();
        StreetLightObject? firstLight = null;
        foreach (var placement in placements)
        {
            if (placement == null || placement.m_Object == null)
                throw new InvalidOperationException("Missing selected road attachment during lighting assembly.");
            var source = placement.m_Object;
            if (!source.TryGet<StreetLightObject>(out var light)) continue;
            firstLight ??= light;
            // The hierarchy planner omits empty child lists and creates no carrier for them.
            if (MovableNestedRoadObjects.ResolvedChildren(source).Length != 0)
                continue; // Retained hierarchy owns its native effects; do not duplicate them on the mechanism.
            if (!source.TryGet<EffectSource>(out var lighting) || lighting.m_Effects == null) continue;
            foreach (var effect in lighting.m_Effects)
            {
                // EffectSource.LateInitialize omits unresolved effects before
                // inspecting their settings. They impose no mounting constraints.
                if (effect?.m_Effect == null) continue;
                bool localColor = effect.m_Effect.TryGet<EffectColor>(out var color)
                    && color.m_Source != EffectColorSource.Effect;
                bool randomPosition = effect.m_Effect.TryGet<RandomTransform>(out var random)
                    && (math.any(random.m_MinPosition != 0f) || math.any(random.m_MaxPosition != 0f));
                if ((localColor || randomPosition || effect.m_ParentMesh != 0 || effect.m_AnimationIndex != -1)
                    && warned.Add(source))
                    Mod.Log.Warn("Using default moving lamp attachment for " + source.name);
                if (preserveRoot) continue;
                effects.Add(new EffectSource.EffectSettings
                {
                    m_Effect = localColor || randomPosition ? DefaultEffect(effect.m_Effect) : effect.m_Effect,
                    m_PositionOffset = placement.m_Position + math.rotate(placement.m_Rotation, effect.m_PositionOffset),
                    m_Rotation = math.mul(placement.m_Rotation, effect.m_Rotation),
                    m_Scale = effect.m_Scale, m_Intensity = effect.m_Intensity,
                    m_ParentMesh = placement.m_ParentMesh, m_AnimationIndex = -1
                });
            }
            if (!visuals.TryGetValue(source, out var visual))
            {
                visual = (ObjectPrefab)Clone(owner, source, "Moving Lamp", created);
                visual.TryGet<EffectSource>(out var copiedLighting);
                visual.Remove<EffectSource>();
                UnityEngine.Object.DestroyImmediate(copiedLighting);
                // This concrete lamp was already selected. Registering its copied spawn
                // membership would insert an effect-free alternative into native placeholders.
                if (visual.TryGet<SpawnableObject>(out var membership))
                {
                    visual.Remove<SpawnableObject>();
                    UnityEngine.Object.DestroyImmediate(membership);
                }
                visuals.Add(source, visual);
            }
            placement.m_Object = visual;
        }
        if (firstLight == null || preserveRoot) return;
        if (!mechanism.Has<StreetLightObject>())
            mechanism.AddComponent<StreetLightObject>().m_Layer = firstLight.m_Layer;
        if (effects.Count != 0)
        {
            rootEffects ??= mechanism.AddComponent<EffectSource>();
            var combined = rootEffects.m_Effects == null ? new List<EffectSource.EffectSettings>()
                : new List<EffectSource.EffectSettings>(rootEffects.m_Effects);
            combined.AddRange(effects);
            rootEffects.m_Effects = combined;
        }
        mechanism.isDirty = true;
    }

    private static void RemoveEmptyEffects(EffectSource owned)
    {
        // Keep source lists intact even when a clone shares a serialized list.
        if (owned.m_Effects != null && owned.m_Effects.Exists(effect => effect?.m_Effect == null))
            owned.m_Effects = owned.m_Effects.FindAll(effect => effect?.m_Effect != null);
    }

    private static PrefabBase Clone(string owner, PrefabBase source, string role, List<PrefabBase> created)
    {
        var result = MovableSectionObjects.Derive(source, owner + " " + role + " " + created.Count);
        created.Add(result);
        foreach (var component in result.components) component.prefab = result;
        if (result is ObjectPrefab lamp && lamp.TryGet<ObjectSubObjects>(out var children))
            children.m_SubObjects = MovableNestedRoadObjects.ResolvedChildren(lamp);
        result.isDirty = true;
        return result;
    }
}
