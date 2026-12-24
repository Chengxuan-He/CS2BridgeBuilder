// Entity lifetime/topology only. No geometry, rendering, save or asset database operations.
namespace Unity.Collections { public enum Allocator { Temp } }
namespace Unity.Entities
{
    public readonly record struct Entity(int Index) { public static Entity Null => default; }
    public readonly record struct ComponentType(Type Type)
    {
        public static ComponentType ReadOnly<T>() => new(typeof(T));
        public static ComponentType ReadWrite<T>() => new(typeof(T));
    }
    public readonly struct EntityArchetype(params ComponentType[] types)
    {
        public bool Valid => types != null;
        public ComponentArray<ComponentType> GetComponentTypes(Unity.Collections.Allocator allocator) => new(types);
    }
    public sealed class EntityQueryDesc
    {
        public ComponentType[] All = [];
        public ComponentType[] Any = [];
        public ComponentType[] None = [];
    }
    public sealed class EntityArray(IEnumerable<Entity> source) : List<Entity>(source), IDisposable
    {
        public int Length => Count;
        public void Dispose() { }
    }
    public sealed class ComponentArray<T>(IEnumerable<T> source) : List<T>(source), IDisposable
    {
        public void Dispose() { }
    }
    public sealed class EntityQuery(EntityManager manager, EntityQueryDesc query) : IDisposable
    {
        public ComponentArray<T> ToComponentDataArray<T>(Unity.Collections.Allocator allocator) =>
            new(ToEntityArray(allocator).Select(manager.GetComponentData<T>));
        public EntityArray ToEntityArray(Unity.Collections.Allocator allocator) => new(manager.Items
            .Where(pair => query.All.All(c => pair.Value.ContainsKey(c.Type))
                && (query.Any.Length == 0 || query.Any.Any(c => pair.Value.ContainsKey(c.Type)))
                && query.None.All(c => !pair.Value.ContainsKey(c.Type))).Select(pair => pair.Key).ToArray());
        public void Dispose() { }
    }
    public sealed class EntityManager
    {
        private int _next;
        internal readonly Dictionary<Entity, Dictionary<Type, object>> Items = new();
        public Entity Create(params object[] components)
        {
            var entity = new Entity(++_next);
            Items[entity] = components.ToDictionary(c => c.GetType());
            // Topology-only cases use initialized network prefabs with no specific transport type.
            if (HasComponent<Game.Prefabs.PrefabData>(entity) && !HasComponent<Game.Prefabs.NetData>(entity))
                Set(entity, new Game.Prefabs.NetData { m_NodeArchetype = new(ComponentType.ReadWrite<Game.Net.Node>()) });
            if (HasComponent<Game.Net.Node>(entity) && !HasBuffer<Game.Net.ConnectedEdge>(entity))
                Set(entity, new List<Game.Net.ConnectedEdge>());
            if (HasComponent<Game.Net.Edge>(entity) && !HasBuffer<Game.Net.ConnectedNode>(entity))
                Set(entity, new List<Game.Net.ConnectedNode>());
            return entity;
        }
        public void Set<T>(Entity entity, T value) where T : notnull => Items[entity][typeof(T)] = value;
        public bool Exists(Entity entity) => Items.ContainsKey(entity);
        public bool HasComponent<T>(Entity entity) => Items.TryGetValue(entity, out var item) && item.ContainsKey(typeof(T));
        public bool IsComponentEnabled<T>(Entity entity) => typeof(T) != typeof(Game.Prefabs.PrefabData)
            || !GetComponentData<Game.Prefabs.PrefabData>(entity).Disabled;
        public bool HasComponent(Entity entity, ComponentType type) => Items[entity].ContainsKey(type.Type);
        public void AddComponent(Entity entity, ComponentType type) => Items[entity].Add(type.Type, Activator.CreateInstance(type.Type)!);
        public void RemoveComponent(Entity entity, ComponentType type) => Items[entity].Remove(type.Type);
        public T GetComponentData<T>(Entity entity) => (T)Items[entity][typeof(T)];
        public void AddComponent<T>(Entity entity) where T : notnull, new() => Set(entity, new T());
        public void SetComponentData<T>(Entity entity, T value) where T : notnull => Set(entity, value);
        public void RemoveComponent<T>(Entity entity) => Items[entity].Remove(typeof(T));
        public void CompleteAllTrackedJobs() { }
        public bool HasBuffer<T>(Entity entity) => Items[entity].ContainsKey(typeof(List<T>));
        public List<T> GetBuffer<T>(Entity entity, bool readOnly = false) => (List<T>)Items[entity][typeof(List<T>)];
        public EntityQuery CreateEntityQuery(EntityQueryDesc query) => new(this, query);
        public void Destroy(Entity entity) => Items.Remove(entity);
    }
}
namespace Game.Common
{
    public struct Deleted { } public struct Updated { } public struct Applied { } public struct Created { }
    public struct Owner { public Unity.Entities.Entity m_Owner; }
}
namespace Game.Buildings
{
    public struct Building { }
    public struct WaterPowered { }
    public struct InstalledUpgrade { public Unity.Entities.Entity m_Upgrade; }
    public struct ServiceUpgrade { }
}
namespace Game.Objects
{
    public struct Surface { }
    public struct SubObject { public Unity.Entities.Entity m_SubObject; }
    public struct Secondary { }
    public struct Static { }
    public struct Object { }
    public struct Pillar { }
    public struct NetObject { }
    public struct Attached { public Unity.Entities.Entity m_Parent; }
}
namespace Game.Tools { public struct Temp { } }
namespace Game.Prefabs
{
    [Flags] public enum SubObjectFlags { StartPlacement = 1, EndPlacement = 2, MakeOwner = 4 }
    public struct SubObject { public Unity.Entities.Entity m_Prefab; public SubObjectFlags m_Flags; }
    public struct PrefabRef { public Unity.Entities.Entity m_Prefab; }
    public struct PrefabData { public int m_Index; public bool Disabled; }
    public struct NetData { public Unity.Entities.EntityArchetype m_NodeArchetype; public float m_NodePriority; }
    public struct NetCompositionData { }
}
namespace Game.Net
{
    public struct Road { public int m_Flags; }
    public struct Waterway { }
    public struct TrainTrack { }
    public struct TramTrack { }
    public struct SubwayTrack { }
    public struct Marker { }
    public struct LandValue { public float m_LandValue; }
    public struct Pollution { }
    public struct NetCondition { }
    public struct Node { }
    public struct Edge { public Unity.Entities.Entity m_Start, m_End; }
    public struct ConnectedEdge { public Unity.Entities.Entity m_Edge; }
    public struct ConnectedNode { public Unity.Entities.Entity m_Node; }
    public struct SubLane { public Unity.Entities.Entity m_SubLane; }
    public struct SubNet { public Unity.Entities.Entity m_SubNet; }
    public struct SecondaryLane { }
}
