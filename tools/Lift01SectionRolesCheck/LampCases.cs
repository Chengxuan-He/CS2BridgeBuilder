using BridgeBuilder.Bridges;
using Game.Prefabs;
using Unity.Mathematics;

internal static class LampCases
{
    internal static void Run(Action<bool> check, Action<Action> fails)
    {
        var source = new StaticObjectPrefab();
        source.Set(new StreetLightObject { m_Layer = 3 });
        source.Set(new SpawnableObject { m_Placeholders = [new ObjectPrefab()] });
        var missing = new EffectSource.EffectSettings { m_ParentMesh = 5, m_AnimationIndex = 2 };
        var active = new EffectSource.EffectSettings
        {
            m_Effect = new EffectPrefab(), m_PositionOffset = new float3(1, 0, 3), m_Intensity = 2
        };
        var lighting = source.AddComponent<EffectSource>();
        lighting.m_Effects = [missing, null!, active, missing];
        var created = new List<PrefabBase>();
        var producer = MovableStreetLights.CreateProducer("sample", source, created);
        check(producer.Has<PlaceholderObject>() && !producer.Has<SpawnableObject>());
        check(producer.GetComponent<EffectSource>().m_Effects.Single().m_Effect == active.m_Effect);
        var carrier = MovableRoadObjectCarrier.Create("sample", source, created, preserveSelection: true);
        var copied = carrier.GetComponent<EffectSource>().m_Effects.Single();
        check(copied != active && copied.m_Effect == active.m_Effect && copied.m_PositionOffset.Equals(active.m_PositionOffset));
        check(carrier.GetComponent<SpawnableObject>().m_Placeholders.Length == 0);
        check(source.GetComponent<SpawnableObject>().m_Placeholders.Length == 1);

        ObjectSubObjectInfo Mount(int index) => new()
        {
            m_Object = source, m_ParentMesh = index, m_Position = new float3(index, 0, 0)
        };
        var root = new StaticObjectPrefab();
        var existing = new EffectSource.EffectSettings { m_Effect = new EffectPrefab() };
        var original = new List<EffectSource.EffectSettings> { missing, existing, null! };
        var effects = root.AddComponent<EffectSource>();
        effects.m_Effects = original;
        var placements = new[] { Mount(7), Mount(8) };
        MovableStreetLights.Bind("sample", root, placements, created);
        check(root.GetComponent<StreetLightObject>().m_Layer == 3 && effects.m_Effects.Count == 3);
        check(original.Count == 3 && lighting.m_Effects.Count == 4 && effects.m_Effects[0] == existing);
        check(placements[0].m_Object == placements[1].m_Object && !placements[0].m_Object.Has<EffectSource>());
        check(effects.m_Effects[1].m_ParentMesh == 7 && effects.m_Effects[2].m_ParentMesh == 8 &&
            effects.m_Effects[2].m_PositionOffset.Equals(new float3(9, 0, 3)) && effects.m_Effects[2].m_Intensity == 2);

        // A valid setting after an unresolved one still enforces native constraints.
        void Unsupported(Action action)
        {
            try { action(); }
            catch (NotSupportedException) { check(true); return; }
            throw new Exception("Expected owner-sensitive lamp configuration to be rejected");
        }
        active.m_AnimationIndex = 0;
        Unsupported(() => MovableStreetLights.Bind("sample", root, [Mount(1)], created));
        active.m_AnimationIndex = -1;
        existing.m_Effect.m_Conditions.m_ForbiddenFlags = EffectConditionFlags.LightsOff;
        Unsupported(() => MovableStreetLights.Bind("sample", root, [Mount(1)], created));
        lighting.m_Effects = [missing];
        var unlit = new StaticObjectPrefab();
        MovableStreetLights.Bind("sample", unlit, [Mount(1)], created);
        check(unlit.Has<StreetLightObject>() && !unlit.Has<EffectSource>());
        fails(() => MovableStreetLights.Bind("sample", unlit, [new ObjectSubObjectInfo()], created));
        source.m_Meshes = [new ObjectMeshInfo()];
        fails(() => MovableRoadObjectCarrier.Create("sample", source, created));
    }
}

namespace Game.Prefabs
{
    public enum EffectConditionFlags { LightsOff = 1 }
    public struct EffectCondition { public EffectConditionFlags m_RequiredFlags, m_ForbiddenFlags; }
    public class EffectPrefab : PrefabBase { public EffectCondition m_Conditions; }
    public class EffectSource
    {
        public List<EffectSettings> m_Effects = [];
        public class EffectSettings
        {
            public EffectPrefab m_Effect = null!;
            public float3 m_PositionOffset, m_Scale;
            public quaternion m_Rotation = quaternion.identity;
            public float m_Intensity;
            public int m_ParentMesh, m_AnimationIndex = -1;
        }
    }
}

namespace Game.Prefabs.Effects
{
    public class RandomTransform { public float3 m_MinPosition, m_MaxPosition; }
    public class EffectColor { public EffectColorSource m_Source; }
    public enum EffectColorSource { Effect }
}
