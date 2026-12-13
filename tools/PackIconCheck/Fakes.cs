using Game.Prefabs;
using Unity.Entities;

namespace Game.Prefabs {
 public class PrefabBase {
  public string name="";
  public Asset asset=new();
  public bool isReadOnly;
  public readonly Dictionary<Type, Component> Components=new();
  public T? GetComponent<T>() where T: Component => Components.GetValueOrDefault(typeof(T)) as T;
  public T AddOrGetComponent<T>() where T: Component,new(){
   if(GetComponent<T>() is {} existing)return existing;
   var result=new T{prefab=this};Components.Add(typeof(T),result);return result;
  }
 }
 public class Component { public PrefabBase prefab=null!; }
 public class AssetPackPrefab:PrefabBase {}
 public class NetGeometryPrefab:PrefabBase {}
 public class UIObject:Component { public string m_Icon=""; }
 public class AssetPackItem:Component { public AssetPackPrefab[] m_Packs=[]; }
 public struct AssetPackElement { public Entity m_Pack; }
 public class Asset {
  public string path=""; public (string guid,int unused) id;
  public PrefabBase? Instance;
  public T? GetInstance<T>() where T:PrefabBase => Instance as T;
  public int Saves;
  public void Save(bool force) => Saves++;
 }
 public class PrefabSystem {
  public readonly Dictionary<PrefabBase,Entity> Registered=new();
  public void AddOrUpdatePrefab(PrefabBase p)=>Registered.Add(p,new Entity(Registered.Count+1));
  public bool TryGetEntity(PrefabBase p,out Entity e)=>Registered.TryGetValue(p,out e);
 }
}
namespace Unity.Entities {
 public readonly record struct Entity(int Index){public static Entity Null=>default;}
 public class Buffer<T>:List<T> {public int Length=>Count;}
 public class EntityManager {
  public readonly Dictionary<Entity,object> Buffers=new();
  public bool Exists(Entity e)=>e!=Entity.Null;
  public bool HasBuffer<T>(Entity e)=>Buffers.ContainsKey(e);
  public Buffer<T> GetBuffer<T>(Entity e)=>(Buffer<T>)Buffers[e];
  public Buffer<T> AddBuffer<T>(Entity e){var b=new Buffer<T>();Buffers.Add(e,b);return b;}
 }
}
namespace UnityEngine { public static class ScriptableObject {public static T CreateInstance<T>() where T:new()=>new T();} }
namespace CS2Mods.Shared.Infrastructure {
 internal static class PrefabCatalog {public static IEnumerable<PrefabBase> GetAll(PrefabSystem p)=>p.Registered.Keys;}
 internal static class NameSanitizer {public static string MakeFileSystemSafe(string? name)=>name??"";}
}
namespace CS2Mods.Shared.Conversion { internal record PrefabCloneNode(PrefabBase Source,PrefabBase Target,bool Root,bool Save,Asset? Asset); }
namespace CS2Mods.Shared.Export { }
namespace BridgeBuilder.Bridges {internal record Deck(string AssetName); internal record BridgeStyle(string Id);}
namespace BridgeBuilder.Systems { internal static class BridgeStartupAssetSystem {
 internal static string? Changed;
 internal static bool HasChangedOwnerFiles(string owner)=>owner==Changed;
} }
namespace BridgeBuilder { internal static class Mod {internal static class Log {
 public static void Error(string message){}
 public static void Error(Exception cause,string message){}
} } }
namespace UnityEngine { public static class Application { public static string persistentDataPath=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"BBPackIcon-"+Guid.NewGuid().ToString("N")); } }
namespace BridgeBuilder.Settings { internal static class BridgeRecoveryLocation { public static string Path=UnityEngine.Application.persistentDataPath+"-backup"; } }
namespace BridgeBuilder.Runtime {
 internal static class BridgePrefabPersistence {
  internal static int Saves;
  internal static void Save(CS2Mods.Shared.Conversion.PrefabCloneNode[] nodes)=>Saves++;
 }
}
