using BridgeBuilder.Bridges;
using Game.Prefabs;
using Unity.Mathematics;
using Plan = BridgeBuilder.Bridges.MovableNestedRoadObjects;

internal static class NestedCases
{
    internal static void Run(int depth, Action<bool> check, Action<Action> fails)
    {
        ObjectSubObjectInfo Occurrence(ObjectPrefab source, int probability = 100)
            => new() { m_Object = source, m_Probability = probability };
        StaticObjectPrefab Parent(params ObjectSubObjectInfo[] entries)
        {
            var parent = new StaticObjectPrefab();
            parent.Set(new ObjectSubObjects { m_SubObjects = entries });
            return parent;
        }

        var leaf = new StaticObjectPrefab();
        var child = Parent(Occurrence(leaf));
        var root = Parent(Occurrence(child), Occurrence(child, 10), Occurrence(child));
        var first = Plan.Plan(root);
        var second = Plan.Plan(root);
        check(first.Equals(second) && first.GetHashCode() == second.GetHashCode());
        check(first.Children.Length == 3 && first.Children[0].Merged && !first.Children[1].Merged);
        var carriers = new Dictionary<Plan.Node, ObjectPrefab>();
        var created = new List<PrefabBase>();
        var carrier = Plan.Carrier("sample", first, created, carriers);
        var result = carrier.GetComponent<ObjectSubObjects>().m_SubObjects;
        check(result[0].m_Object == result[2].m_Object && result[0].m_Object != child);
        check(result[1].m_Object == child && result[1].m_Probability == 10);
        check(Plan.Carrier("sample", second, created, carriers) == carrier && created.Count == 3);
        check(root.GetComponent<ObjectSubObjects>().m_SubObjects.All(x => x.m_Object == child));

        // Native initialization skips unresolved child references. Keep retained
        // transforms and conditional children aligned with their original records.
        var omitted = new ObjectSubObjectInfo();
        var conditional = Occurrence(child, 15);
        conditional.m_Position = new float3(1, 2, 3);
        conditional.m_GroupIndex = 7;
        var mixed = Parent(omitted, Occurrence(child), null!, conditional, omitted, Occurrence(child));
        var mixedPlan = Plan.Plans([Occurrence(mixed)], [1]).Single();
        check(mixedPlan.Records.Length == 3 && mixedPlan.Children.Length == 3 &&
            mixedPlan.Records[1] == conditional && !mixedPlan.Children[1].Merged);
        var mapped = Plan.Carrier("sample", mixedPlan, created, new()).GetComponent<ObjectSubObjects>().m_SubObjects;
        check(mapped.Length == 3 && mapped[0].m_Object == mapped[2].m_Object && mapped[0].m_Object != child);
        check(mapped[1].m_Object == child && mapped[1].m_Probability == 15 &&
            mapped[1].m_GroupIndex == 7 && mapped[1].m_Position.Equals(conditional.m_Position));
        check(mixed.GetComponent<ObjectSubObjects>().m_SubObjects.Length == 6);
        var unresolved = Parent(omitted);
        var alternatives = Plan.Plans([Occurrence(unresolved), Occurrence(mixed), Occurrence(unresolved)], [1, 0, -1]);
        check(alternatives[0].Merged && !alternatives[1].Merged && !alternatives[2].Merged);
        check(Plan.Carrier("sample", alternatives[0], created, new()).GetComponent<ObjectSubObjects>().m_SubObjects.Length == 0);
        check(unresolved.GetComponent<ObjectSubObjects>().m_SubObjects.Single() == omitted);
        fails(() => Plan.Plans([omitted]));
        fails(() => Plan.Plan(null!));
        fails(() => Plan.Plan(new StaticObjectPrefab { m_Meshes = [null!] }));
        check(!Plan.Plan(new StaticObjectPrefab { m_Meshes = [new()] }).Merged);
        LampCases.Run(check, fails);

        // A utility sharing its implicit random group with a retained placement stays native.
        leaf.Set(new UtilityObject());
        var placements = new[] { Occurrence(root), Occurrence(child) };
        var shared = Plan.Plans(placements, new[] { 1, 0 });
        check(!shared[0].Children[0].Merged && !shared[1].Merged);
        leaf.Set(new SpawnableObject { m_RandomizationGroup = new object() });
        check(Plan.Plans(placements, new[] { 1, 0 })[0].Children[0].Merged);
        var gap = Plan.Plans(new[] { Occurrence(child), Occurrence(child) }, new[] { 1, -1 });
        check(gap[0].Merged && !gap[1].Merged);

        var cycle = Parent(Occurrence(child, 5));
        child.GetComponent<ObjectSubObjects>().m_SubObjects[0] = Occurrence(cycle);
        fails(() => Plan.Plan(cycle));
        var deep = new StaticObjectPrefab();
        for (int i = 0; i < depth; i++) deep = Parent(Occurrence(deep));
        var plan = Plan.Plans(new[] { Occurrence(deep) })[0];
        check(plan.Equals(Plan.Plan(deep)));
        created.Clear();
        Plan.Carrier("sample", plan, created, new());
        check(created.Count == depth + 1);
    }
}

namespace Game.Prefabs
{
    public class PrefabBase
    {
        private Dictionary<Type, object> _parts = new();
        public bool isDirty;
        public Component[] components = [];
        public bool TryGet<T>(out T value) where T : class
        {
            value = GetComponent<T>();
            return value != null;
        }
        public void Remove<T>() => _parts.Remove(typeof(T));
        public T AddComponent<T>() where T : class, new()
        {
            var part = new T();
            Set(part);
            return part;
        }
        public PrefabBase Clone(string cloneName)
        {
            var copy = (PrefabBase)MemberwiseClone();
            copy.name = cloneName;
            copy._parts = new Dictionary<Type, object>(_parts);
            if (TryGet<NetPieceObjects>(out var data)) copy.Set(new NetPieceObjects { m_PieceObjects = data.m_PieceObjects });
            if (TryGet<ObjectSubObjects>(out var children)) copy.Set(new ObjectSubObjects { m_SubObjects = children.m_SubObjects });
            if (TryGet<Effects.EffectColor>(out var tint)) copy.Set(new Effects.EffectColor { m_Source = tint.m_Source });
            if (TryGet<Effects.RandomTransform>(out var shift)) copy.Set(new Effects.RandomTransform
            { m_MinPosition = shift.m_MinPosition, m_MaxPosition = shift.m_MaxPosition });
            if (TryGet<EffectSource>(out var effects)) copy.Set(new EffectSource { m_Effects = effects.m_Effects });
            if (TryGet<SpawnableObject>(out var spawn)) copy.Set(new SpawnableObject
            { m_Placeholders = spawn.m_Placeholders, m_Probability = spawn.m_Probability, m_RandomizationGroup = spawn.m_RandomizationGroup });
            return copy;
        }
        public string name = "fixture";
        public T GetComponent<T>() where T : class => (T)_parts.GetValueOrDefault(typeof(T))!;
        public bool Has<T>() => _parts.ContainsKey(typeof(T));
        public void Set<T>(T component) where T : class => _parts[typeof(T)] = component;
    }

    public class Component { public PrefabBase prefab = null!; }
    public class NetLanePrefab : PrefabBase { }
    public class TrafficLightObject { }
    public class NetPieceObjects { public NetPieceObjectInfo[] m_PieceObjects = []; }
    public class NetPieceObjectInfo : Requirements
    {
        public ObjectPrefab m_Object = null!;
        public int m_Position, m_Offset, m_Rotation, m_Probability, m_MinLength, m_CurveOffsetRange, m_Spacing,
            m_UseCurveRotation, m_FlipWhenInverted, m_EvenSpacing, m_SpacingOverride;
    }
    public class NetPieceLanes { public NetLaneInfo[] m_Lanes = []; }
    public class NetLaneInfo { public NetLanePrefab m_Lane = null!; public int m_Position, m_FindAnchor; }
    public class TrackLane { public ObjectPrefab m_EndObject = null!; }
    public class ObjectPrefab : PrefabBase { }
    public class StaticObjectPrefab : ObjectPrefab { public ObjectMeshInfo[] m_Meshes = []; }
    public class RenderPrefab : PrefabBase
    {
        public int bounds, surfaceArea, meshCount, vertexCount, indexCount;
        public object geometryAsset = null!;
        public Colossal.IO.AssetDatabase.SurfaceAsset[] surfaceAssets = [];
    }
    public class LodProperties { }
    public class ObjectMeshInfo
    {
        public int m_RequireState;
        public PrefabBase m_Mesh = null!;
        public float3 m_Position;
        public quaternion m_Rotation;
    }
    public class PlaceholderObject { }
    public class ThemeObject { }
    public class StreetLightObject { public int m_Layer; }
    public class UtilityObject { public int m_UtilityType; public float3 m_UtilityPosition; }
    public class StandingObject { public int m_LegSize, m_LegGap; public bool m_CircularLeg; }
    public class SpawnableObject
    {
        public object? m_RandomizationGroup;
        public ObjectPrefab[] m_Placeholders = [];
        public int m_Probability;
    }
    public class ObjectSubObjects { public ObjectSubObjectInfo[] m_SubObjects = []; }
    public class ObjectSubObjectInfo
    {
        public ObjectPrefab m_Object = null!;
        public int m_Probability, m_ParentMesh, m_GroupIndex;
        public float3 m_Position;
        public quaternion m_Rotation = quaternion.identity;
    }
}

namespace BridgeBuilder.Bridges
{
    internal static class TowerFactory
    {
        public static bool CanMergeRender(RenderPrefab render, HashSet<RenderPrefab> visited) => true;
    }
}

namespace Colossal.IO.AssetDatabase
{
    public class SurfaceAsset { }
}

namespace UnityEngine
{
    public static class Object { public static void DestroyImmediate(object target) { } }
}
