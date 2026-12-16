namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static class Log { internal static void Warn(Exception error, string message) => Console.WriteLine(message); }
    }
}
namespace UnityEngine
{
    internal static class Application
    {
        internal static string persistentDataPath = Path.Combine(Path.GetTempPath(), "BBLocale85-"+Guid.NewGuid());
    }
    public enum SystemLanguage { Unknown, English, ChineseSimplified, ChineseTraditional, German, Spanish, French, Italian, Japanese, Korean, Polish, Portuguese, Russian }
}
namespace Game.SceneFlow
{
    public class GameManager
    {
        public static GameManager? instance = new();
        public Localization localizationManager = new();
    }
    public class Localization
    {
        public string Missing = "";
        public static readonly Dictionary<string, UnityEngine.SystemLanguage> Languages = new()
        {
            ["en-US"] = UnityEngine.SystemLanguage.English, ["zh-HANS"] = UnityEngine.SystemLanguage.ChineseSimplified,
            ["zh-HANT"] = UnityEngine.SystemLanguage.ChineseTraditional, ["de-DE"] = UnityEngine.SystemLanguage.German,
            ["es-ES"] = UnityEngine.SystemLanguage.Spanish, ["fr-FR"] = UnityEngine.SystemLanguage.French,
            ["it-IT"] = UnityEngine.SystemLanguage.Italian, ["ja-JP"] = UnityEngine.SystemLanguage.Japanese,
            ["ko-KR"] = UnityEngine.SystemLanguage.Korean, ["pl-PL"] = UnityEngine.SystemLanguage.Polish,
            ["pt-BR"] = UnityEngine.SystemLanguage.Portuguese, ["ru-RU"] = UnityEngine.SystemLanguage.Russian
        };
        public UnityEngine.SystemLanguage LocaleIdToSystemLanguage(string id) => id == Missing ? UnityEngine.SystemLanguage.Unknown : Languages[id];
        public string GetLocalizedName(string id) => "Native " + id;
    }
}
namespace Colossal
{
    public struct Hash128 {
        public string Value;
        public bool isValid => Guid.TryParseExact(Value, "N", out var guid) && guid != Guid.Empty;
        public static Hash128 Parse(string value) => new(){Value=value};
        public override string ToString()=>Value;
    }
}
namespace Colossal.IO.AssetDatabase
{
    public enum ChangeType { AssetUpdated, AssetDeleted }
    public record AssetChangedEventArgs(Database database, AssetData asset, ChangeType change);
    // Native event contract: completed LocaleAsset replaces a dictionary source; Save alone does not.
    public class Broadcaster {
        public int Notifications;
        public Action<LocaleAsset>? BeforeUpdate;
        public Dictionary<string,Dictionary<string,string>> Dictionaries = new();
        public void Notify(AssetChangedEventArgs args) {
            var asset=(LocaleAsset)args.asset;
            if (args.change == ChangeType.AssetDeleted) { Dictionaries.Remove(asset.Data.localeId); return; }
            if(asset.Bytes.Length==0)throw new Exception("Locale event before completed Save");
            BeforeUpdate?.Invoke(asset);
            Notifications++;
            Dictionaries[asset.Data.localeId]=new(asset.Data.entries);
        }
    }
    public class AssetData
    {
        public Database database = null!;
        public string path = "", name = "";
        public bool isBuiltin;
        public (Colossal.Hash128 guid, int unused) id;
        public Meta GetMeta() => new();
        public Stream GetReadStream() => new MemoryStream();
    }
    public class Meta { public string extension = ".Prefab", path = ""; }
    public class PrefabAsset : AssetData { public T? GetInstance<T>() => default; }
    public class LocaleData(string locale, Dictionary<string, string> strings, Dictionary<string, int> counts)
    {
        public string localeId = locale;
        public Dictionary<string, string> entries = strings;
        public Dictionary<string, int> indexCounts = counts;
    }
    public class LocaleAsset : AssetData
    {
        public LocaleData Data = null!;
        public LocaleData data => Data;
        public void Unload(bool force)
        {
            using var reader = new BinaryReader(File.OpenRead(path));
            if (reader.ReadUInt16() != 1) throw new InvalidDataException();
            Language = Enum.Parse<UnityEngine.SystemLanguage>(reader.ReadString());
            string locale = reader.ReadString();
            LocalizedName = reader.ReadString();
            Data = new(locale, new(), new());
            for (int n = reader.ReadInt32(); n > 0; n--) Data.entries.Add(reader.ReadString(), reader.ReadString());
            for (int n = reader.ReadInt32(); n > 0; n--) Data.indexCounts.Add(reader.ReadString(), reader.ReadInt32());
            Saves++;
            if (WriteError is Exception failure) { WriteError = null; throw failure; }
        }
        public int Saves;
        public UnityEngine.SystemLanguage Language;
        public string LocalizedName = "";
        public UnityEngine.SystemLanguage systemLanguage => Language;
        public string localizedName => LocalizedName;
        public byte[] Bytes => File.ReadAllBytes(path);
        public Exception? WriteError;
        public void Delete()
        {
            database.Items.Remove(this);
            database.dataSource.DeleteEntryFromDatabase(id.guid);
            if (Data != null) database.onAssetDatabaseChanged.Notify(new(database, this, ChangeType.AssetDeleted));
        }
        public void SetData(LocaleData data, UnityEngine.SystemLanguage language, string name)
        { Data = data; Language = language; LocalizedName = name; }
        // Same binary header/body order as native LocaleAsset.Save, inspected from the game DLL.
        public void Save(bool force)
        {
            if (!File.Exists(path)) throw new Exception("Native Save would truncate a newly published locale");
            Saves++;
            using var output = new MemoryStream();
            using var writer = new BinaryWriter(output);
            writer.Write((ushort)1); writer.Write(Language.ToString()); writer.Write(Data.localeId); writer.Write(LocalizedName);
            writer.Write(Data.entries.Count);
            foreach (var pair in Data.entries) { writer.Write(pair.Key); writer.Write(pair.Value); }
            writer.Write(Data.indexCounts.Count);
            foreach (var pair in Data.indexCounts) { writer.Write(pair.Key); writer.Write(pair.Value); }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, output.ToArray());
            if (!File.Exists(path + ".cid")) { id = (Colossal.Hash128.Parse(Guid.NewGuid().ToString("N")),0); File.WriteAllText(path + ".cid", id.guid.ToString()); }
            if (WriteError != null) throw WriteError;
        }
    }
    public class SearchFilter<T> { public Func<T, bool> Predicate = _ => true; public static SearchFilter<T> ByCondition(Func<T, bool> predicate) => new() { Predicate = predicate }; }
    public class AssetDataPath { public string Name = "", Path = ""; public static AssetDataPath Create(string path, string name) => new() { Name = name, Path = path }; }
    public class Source
    {
        public Dictionary<string, string> Paths = new();
        public Action<string>? Reserved;
        public (Colossal.Hash128 guid, int unused) AddEntryFromDatabase(AssetDataPath path, Type type, Colossal.Hash128 guid = default)
        {
            if (!guid.isValid && File.Exists(path.Path + ".cid"))
                guid = Colossal.Hash128.Parse(File.ReadAllText(path.Path + ".cid").Trim());
            if (!guid.isValid)
                guid = Colossal.Hash128.Parse(Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(path.Path))));
            if (Paths.TryAdd(guid.ToString(), path.Path)) Reserved?.Invoke(path.Path);
            return (guid, 0);
        }
        public Meta GetMeta(Colossal.Hash128 guid) => new() { path = Paths[guid.ToString()] };
        public void DeleteEntryFromDatabase(Colossal.Hash128 guid)
        {
            if (!Paths.Remove(guid.ToString(), out var path) || !File.Exists(path)) return;
            File.Delete(path);
            File.Delete(path + ".cid");
        }
    }
    public class Database
    {
        public Source dataSource = new();
        public Action<LocaleAsset>? Registered;
        public List<AssetData> Items = new();
        public Broadcaster onAssetDatabaseChanged = new();
        public bool ForbidEnumeration; public IEnumerable<T> GetAssets<T>(SearchFilter<T> filter) { if(ForbidEnumeration)throw new Exception("All-assets enumeration forbidden");return Items.OfType<T>().Where(filter.Predicate); }
        public T AddAsset<T>(AssetDataPath path, Colossal.Hash128 guid = default) where T : AssetData, new()
        {
            var id = dataSource.AddEntryFromDatabase(path, typeof(T), guid);
            var a = new T { name = path.Name, path = dataSource.GetMeta(id.guid).path, id = id, database = this };
            Items.Add(a);
            if (a is LocaleAsset locale)
            {
                // Native PostCreate reads the header of persistent assets immediately.
                // Read the entire v1 body here so partially published files fail deterministically.
                if (!File.Exists(a.path) || File.ReadAllText(a.path + ".cid").Trim() != id.guid.ToString())
                    throw new InvalidDataException("Locale registered without a complete pair");
                locale.Unload(true);
                Registered?.Invoke(locale);
            }
            return a;
        }
        public bool TryGetAsset<T>(Colossal.Hash128 id, out T asset) where T:AssetData { asset=Items.OfType<T>().FirstOrDefault(a=>a.id.guid.Value==id.Value)!;return asset!=null; }
    }
    public static class AssetDatabase { public static Database user = new(), global = new(); }
}
namespace Game.Prefabs
{
    public class ComponentBase { }
    public class UIObject : ComponentBase { public string m_Icon = ""; }
    public class Localization : ComponentBase { public string m_LocalizationID = ""; }
    public class RandomLocalization : Localization { }
    public class AggregateNetPrefab : PrefabBase { }
    public class PrefabBase
    {
        public Colossal.IO.AssetDatabase.PrefabAsset? asset;
        public string uiTag = "";
        public string name = "";
        public List<ComponentBase> components = new();
        public T AddComponent<T>() where T : ComponentBase, new() { var value=new T();components.Add(value);return value; }
        public PrefabBase Clone(string name) => new AggregateNetPrefab { name=name, components=new(components) };
        public bool TryGet<T>(out T item) { item = components.OfType<T>().FirstOrDefault()!; return item != null; }
    }
    public class NetGeometryPrefab : PrefabBase { public AggregateNetPrefab? m_AggregateType; }
}
namespace BridgeBuilder.Settings
{
    internal static class UiStringCatalog
    {
        internal static string[] LocaleIds = Game.SceneFlow.Localization.Languages.Keys.ToArray();
        internal static string Resolve(string? locale) => LocaleIds.Contains(locale) ? locale! : "en-US";
        internal static UiStrings Current = new();
        internal static UiStrings ForLocale(string? locale) => new(){LocaleId=Resolve(locale)};
    }
    internal class UiStrings { internal string LocaleId = "en-US"; internal string StyleName(string style)=>LocaleId=="en-US"?style+" Bridge":LocaleId+"/"+style; }
}
namespace BridgeBuilder.Runtime
{
    internal class BridgeAssetInfo(string id, string name, string style = "")
    {
        internal string PrefabName = id, DisplayName = name;
        internal string CreatedUtc = "2026-12-13";
        internal string StyleId = style;
        internal static bool IsPrefabName(string name) => name.Length == 37 && name[0] == 'b' && Guid.TryParse(name[1..], out _);
        internal static string FileStem(string name,string owner)=>name.Replace(owner+"-", "");
        internal static bool MatchesOwner(string path, string owner) => path.Contains(owner);
    }
    internal static class BridgeDependencyCopies { internal sealed class Source { internal bool Builtin; internal string Extension=".Prefab"; internal byte[] Bytes=[]; } internal static IEnumerable<string> References(Source source) => Array.Empty<string>(); }
}
namespace BridgeBuilder.Bridges {
 internal class TowerFactory {
  internal Game.Prefabs.AggregateNetPrefab Source = new();
  internal List<Game.Prefabs.PrefabBase> Created = new();
  internal T ResolveOriginal<T>(string name) where T : Game.Prefabs.PrefabBase => (T)(object)Source;
  internal void AdoptMovableSections(Game.Prefabs.PrefabBase[] values)=>Created.AddRange(values);
 }
}
namespace CS2Mods.Shared.Conversion { public static class PrefabGraphCloner { public static bool ShouldStripComponent(Game.Prefabs.ComponentBase c, bool root) => false; } }
namespace BridgeBuilder.Runtime {
 internal static class BridgeDependencyPersistence {
 }
}

namespace BridgeBuilder.Runtime {
 internal sealed class DependencySaveTimings {}
 internal sealed class BridgeCreationDependencies { internal BridgeDependencyCopies.Source? Source; internal BridgeDependencyCopies.Source? Resolve(string id,string owner,DependencySaveTimings t)=>Source; }
 internal static class BridgePrefabPersistence {
  internal static readonly string Root = Path.Combine(UnityEngine.Application.persistentDataPath, "ImportedData");
  internal static Colossal.IO.AssetDatabase.AssetDataPath ResourcePath(string name,string category) =>
    Colossal.IO.AssetDatabase.AssetDataPath.Create(Path.Combine(Root,name[..37],category,name[38..]+".loc"),name);
 }
}
