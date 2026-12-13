namespace Game.Prefabs
{
    public class ComponentBase : UnityEngine.ScriptableObject
    {
        public bool active = true;
        public PrefabBase prefab = null!;
    }
    public class PrefabBase : ComponentBase
    {
        public List<ComponentBase> components = [];
        public bool isBuiltin, isReadOnly, isDirty;
        public Colossal.IO.AssetDatabase.PrefabAsset? asset;
        public T? GetComponent<T>() where T : ComponentBase => components.OfType<T>().FirstOrDefault();
        public bool Has<T>() where T : ComponentBase => GetComponent<T>() != null;
        public void AddComponentFrom(Bridge bridge) =>
            AddOrGetComponent<Bridge>().m_FixedSegments = bridge.m_FixedSegments?.ToArray();
        public T AddOrGetComponent<T>() where T : ComponentBase, new()
        {
            var part = components.OfType<T>().FirstOrDefault();
            if (part == null) components.Add(part = new T { prefab = this });
            return part;
        }
    }
    public class PrefabSystem
    {
        public PrefabBase[] Items = [];
        public bool TryGetEntity(PrefabBase source, out int entity) { entity = 1; return true; }
    }
    public class UIObject : ComponentBase { public string m_Icon = ""; }
    public class AssetPackItem : ComponentBase { public PrefabBase[]? m_Packs; }
}

namespace UnityEngine
{
    public class Object { public string name = ""; public static void DestroyImmediate(Object instance) { } }
    public class ScriptableObject : Object
    {
        public static ScriptableObject CreateInstance(Type type) => (ScriptableObject)Activator.CreateInstance(type)!;
    }
    public class SerializeField : Attribute { }
    public class SerializeReference : Attribute { }
}

namespace Colossal.IO.AssetDatabase { public class PrefabAsset { } }
