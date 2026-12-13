namespace Game.Prefabs
{
    public partial class PrefabBase
    {
        public bool isBuiltin, isReadOnly;
        public readonly Dictionary<Type, object> Components = new();
        public bool TryGet<T>(out T value)
        {
            value = (T)Components.GetValueOrDefault(typeof(T))!;
            return value != null;
        }
    }
    public class NetGeometryPrefab : PrefabBase { }
    public class UIObject
    {
        public string name = "";
        public PrefabBase? prefab;
        public bool m_IsDebugObject;
        public object? m_Group;
    }
    public class AssetPackItem
    {
        public PrefabBase? prefab;
        public PrefabBase[]? m_Packs;
    }
}
namespace BridgeBuilder.Bridges
{
    public class BridgeConstructionCost { public Game.Prefabs.PrefabBase? prefab; }
}
namespace BridgeBuilder.Runtime
{
    internal static class BridgeAssetPack { internal const string PrefabName = "BridgeBuilder Native Asset Pack"; }
}
