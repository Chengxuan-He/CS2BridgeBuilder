namespace Unity.Entities
{
    public record struct Entity(int Id);
    public class State
    {
        public bool Locked, Created, HasLocked = true;
        public Game.Prefabs.UnlockRequirement[]? Requirements;
    }
    public class Buffer<T>(T[] items) { public int Length => items.Length; public T this[int i] => items[i]; }
    public class EntityManager
    {
        // Keep the activation policy read-only at compile time, including native unlock events.
        public Dictionary<Entity, State> All = new();
        public bool Exists(Entity e) => All.ContainsKey(e);
        public bool HasComponent<T>(Entity e) => typeof(T) == typeof(Game.Common.Created) ? All[e].Created : All[e].HasLocked;
        public bool HasBuffer<T>(Entity e) => All[e].Requirements != null;
        public bool IsComponentEnabled<T>(Entity e) => All[e].Locked;
        public Buffer<T> GetBuffer<T>(Entity e, bool readOnly) => new((T[])(object)All[e].Requirements!);
    }
    public class World
    {
        public static World? DefaultGameObjectInjectionWorld;
        public EntityManager EntityManager = null!;
        public Game.Prefabs.PrefabSystem Prefabs = null!;
        public T? GetExistingSystemManaged<T>() where T : class => Prefabs as T;
    }
}
namespace Game.Common { public struct Created { } }
namespace Colossal { public record struct Hash128(string Text) { public static Hash128 Parse(string text) => new(text); } }
namespace Colossal.IO.AssetDatabase
{
    public class PrefabAsset { public string path = ""; public T? GetInstance<T>() where T : class => null; }
    public class Map : Dictionary<string, object?>
    {
        public bool TryGetObject(string id, out object? value) => TryGetValue(id, out value);
    }
    public class Resources { public Map prefabsMap = new(); }
    public class Database
    {
        public Resources resources = new();
        public bool TryGetAsset(Colossal.Hash128 id, out PrefabAsset value) { value = new(); return false; }
    }
    public static class AssetDatabase { public static Database global = new(); }
}
namespace Game.Prefabs
{
    public class ComponentBase { public string name = ""; public bool active = true; }
    public class UIObject : ComponentBase { }
    public class UnlockableBase : ComponentBase { }
    public class ManualUnlockable : UnlockableBase { }
    public class Unlockable : UnlockableBase
    { public bool m_IgnoreDependencies; public PrefabBase[]? m_RequireAll, m_RequireAny; }
    public class PrefabBase : ComponentBase
    {
        public bool isBuiltin, isReadOnly;
        public Colossal.IO.AssetDatabase.PrefabAsset? asset;
        public List<ComponentBase> components = new();
        public T? GetComponent<T>() where T : ComponentBase => components.OfType<T>().FirstOrDefault();
        public T AddComponent<T>() where T : ComponentBase, new() { var c = new T(); components.Add(c); return c; }
        public PrefabID GetPrefabID() => new(GetType().Name, name);
    }
    public class NetPrefab : PrefabBase { }
    public class NetGeometryPrefab : NetPrefab { }
    public class AggregateNetPrefab : PrefabBase { }
    public class AssetPackPrefab : PrefabBase { }
    public class AuxiliaryNets : ComponentBase { public AuxiliaryNetInfo[] m_AuxiliaryNets = Array.Empty<AuxiliaryNetInfo>(); }
    public class AuxiliaryNetInfo { public NetPrefab m_Prefab = null!; }
    public record struct PrefabID(string Type, string Name, Colossal.Hash128 Hash = default)
    { public string ToUrlSegment() => Uri.EscapeDataString(Type) + "/" + Uri.EscapeDataString(Name); }
    public class PrefabSystem
    {
        public Dictionary<Unity.Entities.Entity, PrefabBase> All = new();
        // Native lookup reports index resolution separately from the value stored at the index.
        public HashSet<PrefabBase> ClearedSlots = new();
        // Tests explicitly mark non-unlockable native resources. Other fixtures
        // represent initialized progression/requirement nodes.
        public HashSet<PrefabBase> NotUnlockable = new();
        public bool IsUnlockable(PrefabBase prefab) => !NotUnlockable.Contains(prefab);
        public bool TryGetEntity(PrefabBase prefab, out Unity.Entities.Entity entity)
        {
            ArgumentNullException.ThrowIfNull(prefab);
            entity = All.FirstOrDefault(p => ReferenceEquals(p.Value, prefab)).Key;
            return entity.Id != 0;
        }
        public bool TryGetPrefab<T>(Unity.Entities.Entity e, out T? prefab) where T : PrefabBase
        {
            if (!All.TryGetValue(e, out var value)) { prefab = null; return false; }
            prefab = ClearedSlots.Contains(value) ? null : value as T;
            return true;
        }
        public bool TryGetPrefab(PrefabID id, out PrefabBase? prefab)
        {
            var value = All.Values.FirstOrDefault(p => p.GetPrefabID() == id);
            prefab = value != null && !ClearedSlots.Contains(value) ? value : null;
            return value != null;
        }
    }
    public struct Locked { }
    public enum UnlockFlags : uint { RequireAll = 1, RequireAny = 2 }
    public struct UnlockRequirement { public Unity.Entities.Entity m_Prefab; public UnlockFlags m_Flags; }
}
namespace BridgeBuilder.Runtime
{
    internal static class BridgeDeletionIntent { internal static bool Contains(string root, string owner) => false; }
    internal static class BridgeDeferredRemoval
    {
        internal static readonly HashSet<Game.Prefabs.PrefabBase> Hidden = new();
        internal static int Reads;
        internal static bool ExcludedPrefab(Game.Prefabs.PrefabBase prefab) { Reads++; return Hidden.Contains(prefab); }
    }
}
namespace Game.Tools
{
    public class ToolBaseSystem { }
    public class ToolSystem
    {
        public Action<Game.Prefabs.PrefabBase>? EventPrefabChanged;
        public Action<ToolBaseSystem>? EventToolChanged;
        public Game.Prefabs.PrefabBase? activePrefab;
        public bool ActivatePrefabTool(Game.Prefabs.PrefabBase? prefab)
        {
            if (prefab != null) EventPrefabChanged?.Invoke(prefab);
            activePrefab = prefab;
            EventToolChanged?.Invoke(new ToolBaseSystem());
            return prefab != null;
        }
    }
}
namespace Game.UI.InGame
{
    public class ToolbarUISystem
    {
        public int Clears;
        public bool Fail;
        public void ClearAssetSelection()
        {
            if (Fail) throw new InvalidOperationException("toolbar stopping");
            Clears++;
        }
    }
}
namespace BridgeBuilder
{
    internal static class Mod { internal static TestLog Log = new(); internal static TestSetting? Setting; }
    internal class TestSetting { internal bool RemoveDevelopmentRestrictions; }
    internal class TestLog
    {
        internal void Warn(string message) { }
        internal void Warn(Exception exception, string message) { }
        internal void Info(string message) { }
    }
}
namespace BridgeBuilder.Bridges { internal class BridgeStyleVariant { internal Game.Prefabs.PrefabBase Donor = null!; } }
namespace CS2Mods.Shared.Infrastructure
{
    internal class ExportReport
    {
        internal int Failures;
        internal Exception? LastError;
        internal void Failed(string name, Exception error) { Failures++; LastError = error; }
    }
}
namespace UnityEngine
{
    public static class Object { public static void DestroyImmediate(object value) {} }
    public static class ScriptableObject { public static T CreateInstance<T>() where T : new() => new T(); }
    public static class Application { public static string persistentDataPath = Path.Combine(Path.GetTempPath(), "BBStartupCheck-" + Guid.NewGuid().ToString("N")); }
}
namespace BridgeBuilder.Runtime { internal static class BridgeAssetCatalog { internal static void ResetSession() { } } }
