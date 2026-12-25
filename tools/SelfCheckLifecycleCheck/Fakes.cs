// Narrow game/disk adapters. The lifecycle under test is the actual production system.
namespace BridgeBuilder.Runtime {
 internal static class BridgeAssetPack {
    internal static bool Unavailable, Denied;
    internal static int Calls;
    internal static object? Ensure(Game.Prefabs.PrefabSystem system,IEnumerable<string> paths) {
        Calls++;
        if (Denied) throw new UnauthorizedAccessException("fixture");
        return Unavailable ? null : new object();
    }
 }
 internal static class BridgeInspectionMetadata {
    internal static bool Fail;
    internal static int Calls;
    internal static bool CommitPending(string root,string owner,string cid,string backup) {
        Calls++;
        if (Fail) throw new IOException("fixture");
        return true;
    }
 }
}
namespace Colossal.Serialization.Entities { public enum Purpose { Cleanup } }
namespace Game
{
    public enum GameMode { Other = 0, MainMenu = 1, Game = 2, Editor = 4 }
    public class GameSystemBase
    {
        public bool Enabled;
        protected readonly FakeWorld World = new();
        protected readonly FakeManager EntityManager = new();
        protected virtual void OnCreate() { }
        protected virtual void OnGamePreload(Colossal.Serialization.Entities.Purpose p, GameMode m) { }
        protected virtual void OnGameLoadingComplete(Colossal.Serialization.Entities.Purpose p, GameMode m) { }
        protected virtual void OnUpdate() { }
    }
    public class FakeWorld { public T GetOrCreateSystemManaged<T>() where T : new() => new(); }
    public class FakeManager { public void CompleteAllTrackedJobs() { } }
}
namespace Game.SceneFlow
{
    public class GameManager
    {
        public static GameManager instance = new();
        public Game.GameMode gameMode;
        public bool isGameLoading; public enum State { Booting, WorldReady } public State state;
        public FakeUI userInterface = new();
        public object? localizationManager = new();
        public FakeConfig configuration = new();
        public FakeModManager modManager = new();
        private System.Threading.Tasks.Task m_CachingPdxDatabaseTask = System.Threading.Tasks.Task.CompletedTask;
        public void SetCachingTask(System.Threading.Tasks.Task task) => m_CachingPdxDatabaseTask = task;
    }
    public class FakeConfig { public bool disablePDXSDK, disableModding; }
    public class FakeModManager { public bool isInitialized = true; }
    public class FakeUI { public object appBindings = new(); }
}
namespace Game.Prefabs
{
    public class ComponentBase { public bool active = true; }
    public class PrefabBase : ComponentBase
    {
        public List<ComponentBase> components = [];
        public string name = "";
        public bool isBuiltin, isReadOnly; public bool Registered = true, Available = true;
        public Asset? asset;
        public T? GetComponent<T>() where T : class => null;
    }
    public class Asset { public string path = ""; }
    public class Unlockable { public bool active; }
    public class PrefabSystem
    {
        public static List<PrefabBase> Loaded = new();
        public bool TryGetEntity(PrefabBase p, out int e) { e = 0; return p.Registered; }
        public bool IsAvailable(PrefabBase p) => p.Available;
        public bool AddPrefab(PrefabBase p) => true;
    }
}
namespace CS2Mods.Shared.Infrastructure
{
    public static class PrefabCatalog
    { public static IEnumerable<Game.Prefabs.PrefabBase> GetAll(Game.Prefabs.PrefabSystem p) => Game.Prefabs.PrefabSystem.Loaded; }
}
namespace UnityEngine { public static class Application { public static string persistentDataPath = "unused"; } }
namespace Colossal.IO.AssetDatabase
{
    public class PrefabAsset { public AssetDatabase database = new(); public bool FailMeta, FailInstance;
        public Meta GetMeta()=>FailMeta ? throw new IOException("failed native enumeration") : new(){subPath=System.IO.Path.GetDirectoryName(path)!,fileName=System.IO.Path.GetFileNameWithoutExtension(path),extension=System.IO.Path.GetExtension(path)}; public static int Reads; public string path = ""; public AssetId id = new(); public Game.Prefabs.PrefabBase? Instance;
        public T? GetInstance<T>() where T : class { Reads++; if (FailInstance) throw new IOException("file locked"); return Instance as T; } }
    public class Meta { public string subPath="",fileName="",extension=""; }
    public enum EscapeStrategy { None }
    public class AssetDataPath { string value=""; public static AssetDataPath Create(string p,string n,EscapeStrategy e)=>new(){value=System.IO.Path.Combine(p,n)}; public string ToPath(object p)=>value; }
    public class AssetId { public string guid = "01234567890123456789012345678901"; }
    public class ParadoxMods { }
    public class AssetDatabase<T> { public static AssetDatabase<T> instance = new(); public object dataSource = new ParadoxModsDataSource(); }
    public class FileSystemDataSource { public class PathEscapePolicy { } public bool Cached; protected bool IsDataCached(bool priorityData) => Cached; }
    public class ParadoxModsDataSource : FileSystemDataSource
    {
        public event Func<IReadOnlyCollection<Colossal.Hash128>, bool, System.Threading.Tasks.Task>? onEntryIsInActivePlaysetChanged;
        public void Begin() => onEntryIsInActivePlaysetChanged?.Invoke(Array.Empty<Colossal.Hash128>(), true);
        public event Action? onAfterActivePlaysetOrModStatusChanged;
        public void Complete() => onAfterActivePlaysetOrModStatusChanged?.Invoke();
    }
    public class GeometryAsset { public object database = new(); public string path = ""; }
    public class AssetDatabase
    {
        public string rootPath=""; public static AssetDatabase global = new(), user = new();
        public List<PrefabAsset> Assets = new();
        public IEnumerable<T> GetAssets<T>() => Assets.Cast<T>();
        public bool TryGetAsset<T>(string cid, out GeometryAsset g) { g = new(); return true; }
    }
}
namespace BridgeBuilder
{
    public static class Mod
    {
        public static List<string> Messages = new(); public static List<bool> Restarts = new(); public static Logger Log = new();
        public static void ShowMessage(string title, string message) => Messages.Add(message);
        public static bool RejectNotice, ThrowNotice;
        public static int Attempts;
        public static bool ShowRecoveryMessage(string message, bool requiresRestart, out Exception? failure)
        {
            Attempts++;
            if (ThrowNotice) throw new InvalidOperationException("fixture dialog threw");
            failure = RejectNotice ? new InvalidOperationException("fixture dialog failed") : null;
            if (failure != null) return false;
            Messages.Add(message); Restarts.Add(requiresRestart);
            return true;
        }
    }
    public class Logger { public void Info(string s) { if(!s.StartsWith("Bridge self-check result:"))return; var fields=System.Text.RegularExpressions.Regex.Matches(s,@"(\w+Ms)=(\d+)").ToDictionary(m=>m.Groups[1].Value,m=>long.Parse(m.Groups[2].Value)); if(fields.Count!=9 || fields.Where(p=>p.Key!="elapsedMs").Sum(p=>p.Value)!=fields["elapsedMs"])throw new Exception("Self-check stages do not partition total: "+s); } public void Warn(string s) { } public void Warn(Exception e, string s) { } public void Error(string s) { } }
}
namespace BridgeBuilder.Settings
{
    public static class RuntimeUiText { public static string Get(string k, params object[] a) => a.Length == 0 ? k : k + "(" + string.Join(",", a) + ")"; }
    public class UiStringCatalog { public static UiStringCatalog Current = new(); public string Title = "Bridge Builder"; }
    public static class BridgeRecoveryLocation { public static string Path => "backup"; }
}
namespace BridgeBuilder.Runtime
{
    public static class BridgeStartupRecovery { public static HashSet<string> Retired = new(); }
    public static class BridgeAssetCatalog
    { public static string Root => System.IO.Path.GetFullPath("unused/ImportedData");
      public static bool Creating;
      public static bool CreatingOrRetiring(string owner) => Creating || BridgeDeferredRemoval.Excluded(owner); }
    public static class BridgeFileAccess { public static int ReadFailures; public static string Logical(string p) => p; public static string LogicalUnder(string p,string root) => p;
        internal static bool BlockedOwner(string owner) => BridgeOwnerMappings.Blocked.Contains(owner);
    }
    internal static class BridgeZipExport { internal static void Invalidate(string owner) { } }
    internal static class BridgeOwnerMappings
    {
        internal static HashSet<string> Blocked = new();
        internal static HashSet<string> Run(string root, Action<string> invalidate, Action<string> error) => new();
    }
    public static class BridgeAssetInfo { public static bool IsDependencyPath(string p,string o)=>p.Contains("Dependencies"); public static bool TryFileOwner(string n, out string owner) { owner = n.Split(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar).FirstOrDefault(part => part == "bridge" || part.StartsWith("bridge-")) ?? ""; return owner.Length != 0; } public static bool IsPrefabName(string? n) => n?.StartsWith("b") == true; }
    public class BridgeDiskAudit
    {
        public bool Changed {get;private set;}
        public static int Calls; public static bool Incomplete, Raise, BackupFailed, DeleteFailed;
        public static Func<string, (bool Removed, bool Backup)>? Retirement;
        public bool RetireFiles(ISet<string> owners, string backup, out string error) { var result = Retirement?.Invoke(owners.Single()) ?? (!DeleteFailed, !BackupFailed && !DeleteFailed); error = result.Item2 ? "" : "fixture file failure"; Changed = result.Item1; return result.Item1; }
        public bool Complete => !Incomplete; public string Error => "fixture failure";
        public Dictionary<string, string> Failures = new();
        public static BridgeDiskAudit ForMemoryFailures(string p, IDictionary<string,string> failures, IEnumerable<string>? paths=null)
        { Calls++; if (Raise) throw new InvalidOperationException("fixture"); return new BridgeDiskAudit { Failures = new(failures) }; }

    }
}
namespace BridgeBuilder.Runtime
{
    internal static class BridgeLegacyIconMigration {
        internal static int Calls;
        internal static bool Changed, Fail, Protected;
        internal static bool Run(string owner,Game.Prefabs.PrefabSystem system,string backup,BridgeInspectionAssets.Entry[] assets,string[] owners,out bool protect){
            Calls++; protect=Protected;
            if(Fail)throw new IOException("Icon copy blocked");
            return Changed;
        }
    }
    public static class BridgePortableMigration {
        internal enum FollowUp { None, CommitPending, RetryAfterReload, Retry }
        public static bool Fail, Changed, Pending, Retry;
        internal static bool Run(string owner, Game.Prefabs.PrefabSystem system, object pack, string backup, out bool changed, out string error, out FollowUp followUp, BridgeInspectionAssets.Entry[]? assets=null, BridgeCreationDependencies? deps=null, ISet<string>? paths=null, bool diskReferencesRecovered=false) {
            followUp = Retry ? FollowUp.Retry : Fail && diskReferencesRecovered ? FollowUp.RetryAfterReload : Pending ? FollowUp.CommitPending : FollowUp.None;
            changed = Changed; error = "fixture"; return !Fail && (assets == null || assets.Any(a=>a.Prefab?.name==owner));
        }
    }
    public static class BridgeLegacyNames {
        public static bool Fail, Changed, Blocked;
        public static bool Run(string root, IEnumerable<string> owners, string backup, out HashSet<string> changed, out string error, Func<string,string>? prefabPath = null, IEnumerable<string>? roots=null, Func<string,string?>? find=null, ISet<string>? paths=null, Action? unconfirmed=null) {
            if (Blocked) unconfirmed?.Invoke();
            changed = Changed ? new(owners) : new(); error = "fixture"; return !Fail;
        }
    }
    public static class BridgeAssetLayout {
        public static bool Fail, Changed, Blocked; public static int Owners;
        public static bool Run(string root, IEnumerable<string> owners, string backup, Func<string,string> path,
            out HashSet<string> changed, out string error, ISet<string>? paths=null, Action<string,string>? moved=null, Action? unconfirmed=null,
            Func<string,string,bool>? matchesIdentity=null) {
            if (Blocked) unconfirmed?.Invoke();
            Owners += owners.Count(); changed = Changed ? new(owners) : new(); error = "fixture"; return !Fail;
        }
    }
}

namespace BridgeBuilder.Runtime {
    public static class BridgePrefabPersistence { public static string RelativePathFor(string name) => name; }
}

namespace Colossal { public class Hash128 { } }
namespace BridgeBuilder.Runtime {

 public static class BridgeDependencyPersistence {
  public static int MigrationCalls;
  public static bool MigrationFail, MigrationChanged, Raise;
  internal static bool Save(string owner,IEnumerable<string> seeds,BridgeCreationDependencies deps,out int count,out string error,out int writtenFiles) {
   MigrationCalls++;
   if(Raise) throw new InvalidOperationException("dependency IO fixture");
   count=1; writtenFiles=MigrationChanged ? 1 : 0; error=MigrationFail ? "dependency copy IO failure" : "";
   return !MigrationFail;
  }
 }

}

namespace BridgeBuilder.Runtime {
 internal sealed class BridgeCreationDependencies {
  internal static bool Shadowed, ObsoleteBlocked; internal static bool RemoveObsoleteRelations(string owner,string backup,out bool changed,out string error){changed=false;error="";return !ObsoleteBlocked;}
  internal bool Unconfirmed => Shadowed;
  internal readonly HashSet<string> Files=new(); internal void SaveRelations(string owner) {} internal void Relocate(string a,string b) {}
  internal bool MatchesObservedIdentity(string path, string identity) => true;
 }
 internal sealed class BridgeInspectionScope {
  internal static bool Incomplete;
  internal bool Complete => !Incomplete;
  internal static string? Unreadable;
  internal HashSet<string> UnreadableOwners = new(); internal int CacheTraversals=>1;internal int CacheHeaders=>0;internal bool PrepareCaches(out string error){error="";return true;} private readonly Dictionary<string,HashSet<string>> paths=new();
  internal BridgeInspectionScope(string root,IEnumerable<string> owners) {foreach(var owner in owners) paths[owner]=new(); if(Unreadable!=null) UnreadableOwners.Add(Unreadable);}
  internal HashSet<string> Paths(string owner)=>paths[owner]; internal string? Find(string cid,string owner)=>null;
  internal BridgeCreationDependencies Dependencies(string owner,IEnumerable<BridgeInspectionAssets.Entry> assets)=>new();
 }
}

namespace BridgeBuilder.Runtime { internal static class BridgeDeferredRemoval { internal static HashSet<string> Hidden=new(); internal static int Resumes; internal static void MappingsReady(){} internal static void Resume(){Resumes++;} internal static void DiscoverIncompleteCreations(){} internal static bool Excluded(string owner)=>Hidden.Contains(owner); } }

// Only lifecycle adapters: these do not establish byte-level asset idempotence.
namespace BridgeBuilder.Runtime {
 internal static class BridgeCatalogCapture
 {
     internal static int Requests;
     internal static void TryWrite(Game.Prefabs.PrefabSystem system, bool refresh) => Requests++;
 }
 internal static class BridgeRenderDiagnosticSession { internal static bool ReadOnlyAssets; }
 internal static class BridgeReceiverMigration { internal static bool Changed; internal static bool Run(string owner,IEnumerable<string> paths,string backup,out bool changed,out string error){changed=Changed;error="";return true;} }
}

namespace BridgeBuilder.Runtime { internal static class BridgePreparedMaterials { internal static bool Available=true; internal static bool RefreshContent(Game.Prefabs.PrefabSystem system)=>Available; } }

namespace BridgeBuilder.Runtime { internal static class BridgeCustomShaderRestoration { internal static bool TryRestore(out int restored,out string? error) {restored=0;error=null;return true;} } }

namespace BridgeBuilder.Runtime {
 internal static class BridgeInspectionPermissions { internal static bool Ready => true; internal static bool Check(IEnumerable<string> roots)=>true; }
 internal static class BridgeInspectionLog
 {
     internal static List<string> Events = new();
     internal static void Info(string value) { Events.Add(value); Mod.Log.Info(value); }
     internal static void Warn(string value) => Events.Add(value);
     internal static void Error(Exception cause, string message) => Events.Add(message + " " + cause.Message);
     internal static void Error(string value) => Events.Add(value);
     internal static void Run(string stage,Action action){try{action();}catch(Exception e) when(e is not UnauthorizedAccessException){}}
 }
 internal static class BridgeGameRestart { internal static int Calls; internal static void Run(){Calls++;} }
}

namespace BridgeBuilder.Runtime { internal static class BridgeInspectionPaths { internal static bool IsDependencyPath(string p,string o)=>BridgeAssetInfo.IsDependencyPath(p,o); } internal static class BridgeInspectionRecoveryCopies {internal static void Run(){} } }
namespace BridgeBuilder.Runtime { internal static class BridgeExportSettingsMigration { internal static bool Run(out bool changed,out string error){changed=false;error="";return true;} } }

namespace BridgeBuilder.Runtime { internal static class BridgeLegacyShaderOwners {
 internal static bool Legacy;
 internal static bool Identify(string owner,IEnumerable<string> paths,out string? evidence){evidence=Legacy?"old program":null;return Legacy;}
} }
namespace BridgeBuilder.Runtime {
internal sealed class BridgeAppearanceProfile { internal int Principal; internal static bool Applicable; internal static string Style(Game.Prefabs.NetGeometryPrefab p)=>"fixture"; internal static BridgeAppearanceProfile? Read(Game.Prefabs.NetGeometryPrefab p,string s)=>Applicable?new():null; }
internal static class BridgeAssetPalette { internal static int Read(Game.Prefabs.NetGeometryPrefab p,int v)=>v; }
internal static class BridgeAssetAppearance { internal static bool Changed, Fail; internal static int Calls; internal static bool Save(Game.Prefabs.NetGeometryPrefab p,BridgeAppearanceProfile profile,int palette,string backup,bool refresh){if(refresh)throw new Exception("Startup must not use runtime adapter");Calls++;if(Fail)throw new IOException("palette fixture failure");return Changed;} }
}
