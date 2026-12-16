global using math = Unity.Mathematics.MathFunctions;
using BridgeBuilder.Runtime;
using Game.Prefabs;
using UnityEngine;

namespace UnityEngine
{
    internal class Object
    {
        public string name = "";
        public static void DestroyImmediate(Object value) { }
    }
    internal class ScriptableObject : Object { public static T CreateInstance<T>() where T : new() => new(); }
    internal class Mesh : Object { public HideFlags hideFlags; }
    internal enum HideFlags { HideAndDontSave }
}

namespace Unity.Mathematics
{
    internal static class MathFunctions { public static float max(float a, float b) => Math.Max(a, b); }
}

namespace Colossal.IO.AssetDatabase
{
    // Exercise the actual private reader and its reflection binding with a real file open.
    internal sealed class GeometryAsset
    {
        public string? Path;
        public bool Reject;
        public GeometryAsset database => this;
        public int id => 1;
        public GeometryAsset GetAsyncReadDescriptor(int id) => this;
        public enum Attribute { All }
        public struct Data { public void Dispose() { } }
        public struct Loading { public void Dispose() { } }
        public static void LoadSync(GeometryAsset asset, Attribute flags, ref Data data, ref Loading loading)
        {
            if (asset.Path != null) File.OpenRead(asset.Path).Dispose();
            if (asset.Reject) throw new InvalidOperationException("Rejected native conversion.");
        }
        private static Mesh[] CreateMeshes(string name, ref Data data) => [new Mesh { name = name }];
    }
}

namespace Game.Prefabs
{
    internal class PrefabSystem { public PrefabBase[] Items = []; }
    internal class PrefabBase : ScriptableObject
    {
        private readonly Dictionary<Type, object> _components = new();
        public bool Has<T>() => _components.ContainsKey(typeof(T));
        public bool TryGet<T>(out T value)
        {
            value = (T)_components.GetValueOrDefault(typeof(T))!;
            return value != null;
        }
        public T AddOrGetComponent<T>() where T : new()
        {
            if (TryGet<T>(out var value)) return value;
            _components[typeof(T)] = value = new T();
            return value;
        }
        public void AddComponentFrom(object value)
        {
            if (value is ObjectSubObjects props)
                AddOrGetComponent<ObjectSubObjects>().m_SubObjects = props.m_SubObjects
                    .Select(p => new ObjectSubObjectInfo { m_Object = p.m_Object, m_ParentMesh = p.m_ParentMesh,
                        m_Position = p.m_Position }).ToArray();
        }
    }
    internal struct Position { public float x, y; public Position(float x, float y) { this.x = x; this.y = y; } }
    internal class NetSectionPrefab : PrefabBase { }
    internal class RenderPrefabBase : PrefabBase { }
    internal class RenderPrefab : RenderPrefabBase
    {
        public (Position min, Position max) bounds = (new(-5, 0), new(5, 10));
        public Colossal.IO.AssetDatabase.GeometryAsset geometryAsset = new();
        public bool FailWiden;
        public Exception? Failure;
    }
    internal class ObjectMeshInfo
    {
        public RenderPrefabBase? m_Mesh;
        public Position m_Position;
        public int m_Rotation, m_RequireState;
        public bool m_IsPlaceholder;
    }
    internal class ObjectPrefab : PrefabBase { }
    internal class ObjectGeometryPrefab : ObjectPrefab
    {
        public ObjectMeshInfo[] m_Meshes = [];
        public bool m_Circular;
    }
    internal class StaticObjectPrefab : ObjectGeometryPrefab { }
    internal class ObjectSubObjects { public ObjectSubObjectInfo[] m_SubObjects = []; }
    internal class ObjectSubObjectInfo { public ObjectPrefab? m_Object; public int m_ParentMesh; public Position m_Position; }
    internal class PlaceholderObject { }
    internal class SpawnableObject { public ObjectPrefab[] m_Placeholders = []; }
    internal class BuildingTerraformOverride { }
    internal class PillarObject { public int m_Type, m_AnchorOffset, m_VerticalPillarOffsetRange; public bool active; }
}

namespace CS2Mods.Shared.Infrastructure
{
    internal static class PrefabCatalog { public static IEnumerable<PrefabBase> GetAll(PrefabSystem system) => system.Items; }
}

namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static class Log
        {
            public static Exception? LastReadFailure;
            public static void Warn(Exception error, string message) => LastReadFailure = error;
            public static void Info(string message) { }
        }
    }
}

namespace BridgeBuilder.Bridges
{
    internal class PreviewGeometry { }
    internal struct RoadEdge { }
    internal static class TowerWidening { public const float CentreEpsilon = 0.001f; }
    internal static class TowerPrefabNaming
    { public static string ForBridge(string style, float width, string owner, string name, bool primary) => owner + name; }
    internal static class BridgeTowerSpec { public const int SpawnProbability = 1; }
    internal static class BridgeTowerTemplate
    {
        public static void ApplyToPlaceholder(ObjectGeometryPrefab p) => p.AddOrGetComponent<PlaceholderObject>();
        public static void ApplyToReplacement(ObjectGeometryPrefab p, ObjectPrefab stand) =>
            p.AddOrGetComponent<SpawnableObject>().m_Placeholders = [stand];
        public static void ApplyToWhole(ObjectGeometryPrefab p) { }
    }
    internal static class BridgeTowers
    {
        internal static class WhiteTrussArchWidths
        { public static float TowerPartExtra(string? style, string name, float inner, float extra) => extra; }
    }
    internal static class GoldenOrnamentGeometry { public static Position Position(Position p, float extra) => p; }
    internal static class TrussArch02Geometry
    {
        public const float PrototypeSectionInnerLeft = 0, PrototypeSectionInnerRight = 0;
        public static bool IsRecorded(string? style, string name) => false;
    }

    // Use real group assembly. Replace GPU conversion and registration only.
    internal sealed partial class TowerFactory
    {
        private struct KerbPlan { }
        private string? _styleId, _towerKey;
        public bool Cached => _thisRun.Count > 0;
        internal TowerFactory Init() { _bridgeName = "test-"; _kerbPlans = null; return this; }
        private float ExtraFor(ObjectMeshInfo[] parts, float authored, float deck) => deck - authored;
        private float ExtraForPart(ObjectMeshInfo info, float extra) => extra;
        private RenderPrefab? Widen(RenderPrefab source, string name, int index, float extra)
        {
            var target = new RenderPrefab { name = source.name };
            if (_previewGeometry != null) _created.Add(target);
            var meshes = PrivateGeometryReader.Read(source);
            try
            {
                if (source.Failure != null) throw source.Failure;
                if (meshes.Length == 0 || source.FailWiden) return null;
                if (_previewGeometry == null) _created.Add(target);
                return target;
            }
            finally { PrivateGeometryReader.Release(meshes); }
        }
    }
}
