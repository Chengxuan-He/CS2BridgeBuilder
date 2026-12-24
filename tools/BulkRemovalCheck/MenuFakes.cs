using Unity.Entities;
namespace Unity.Entities
{
    public readonly record struct Entity(int Index) { public static readonly Entity Null = default; }
    public sealed class Buffer<T> : List<T> { public int Length => Count; }
    public sealed class EntityManager
    {
        public readonly Dictionary<Entity, Game.Prefabs.UIObjectData> Rows = new();
        public readonly Dictionary<Entity, Buffer<Game.Prefabs.UIGroupElement>> Groups = new();
        public readonly Dictionary<Entity, Buffer<Game.Prefabs.ServiceUpgradeBuilding>> Hosts = new();
        public readonly Dictionary<Entity, Buffer<Game.Prefabs.BuildingUpgradeElement>> Upgrades = new();
        public bool HasComponent<T>(Entity e) => Rows.ContainsKey(e);
        public T GetComponentData<T>(Entity e) => (T)(object)Rows[e];
        public void SetComponentData(Entity e, Game.Prefabs.UIObjectData data) => Rows[e] = data;
        public bool Exists(Entity e) => Groups.ContainsKey(e) || Rows.ContainsKey(e) || Upgrades.ContainsKey(e);
        private Dictionary<Entity, Buffer<T>> Buffers<T>() => (Dictionary<Entity, Buffer<T>>)
            (typeof(T) == typeof(Game.Prefabs.ServiceUpgradeBuilding) ? (object)Hosts :
             typeof(T) == typeof(Game.Prefabs.BuildingUpgradeElement) ? (object)Upgrades : Groups);
        public bool HasBuffer<T>(Entity e) => Buffers<T>().ContainsKey(e);
        public Buffer<T> GetBuffer<T>(Entity e, bool readOnly = false) => Buffers<T>()[e];
    }
}
namespace Game.Prefabs
{
    public struct UIObjectData { public Entity m_Group; }
    public struct ServiceUpgradeBuilding { public Entity m_Building; }
    public struct BuildingUpgradeElement { public Entity m_Upgrade; }
    public struct UIGroupElement { public Entity m_Prefab; }
    public partial class PrefabSystem
    {
        public readonly Dictionary<PrefabBase, Entity> Registered = new();
        public bool TryGetEntity(PrefabBase prefab, out Entity entity) => Registered.TryGetValue(prefab, out entity);
        public bool TryGetPrefab<T>(Entity entity, out T prefab) where T : PrefabBase
        {
            prefab = (T)Registered.Single(p => p.Value == entity).Key;
            return true;
        }
    }
}
