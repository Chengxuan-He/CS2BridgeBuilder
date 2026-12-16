namespace Game.UI.Localization {
    public class LocalizedString { public string Text = ""; public static LocalizedString Value(string text) => new() { Text = text }; }
}
namespace Game.UI {
    public class ConfirmationDialog {
        public ConfirmationDialog(Localization.LocalizedString title, Localization.LocalizedString message,
            Localization.LocalizedString confirm, Localization.LocalizedString cancel, Localization.LocalizedString[] extra) { }
    }
    public class Bindings {
        public int Calls; public bool Fail; public Action<int>? Reply;
        public void ShowConfirmationDialog(ConfirmationDialog dialog, Action<int> reply) {
            if (Fail) throw new IOException("UI fixture failure"); Calls++; Reply = reply;
        }
    }
}
namespace Game.Serialization { public class SaveGameSystem { public bool Enabled; } }
namespace Game.SceneFlow {
    public partial class GameManager { public event Action<string,string,bool,bool>? onGameSaveLoad; public void Saving(bool start)=>onGameSaveLoad?.Invoke("fixture","",start,true); public enum State { WorldReady, Loading } public State state = State.WorldReady; public bool isGameLoading; public Game.GameMode gameMode = Game.GameMode.MainMenu; public static GameManager instance = new(); public Interface? userInterface = new(); }
    public class Interface { public Game.UI.Bindings? appBindings = new(); }
}
namespace UnityEngine { public static class Application { public static string persistentDataPath = ""; } }
namespace BridgeBuilder.Systems { public static class BridgeStartupAssetSystem { public static bool IsStartupInspection; } }
namespace BridgeBuilder.Settings {
    public static class RuntimeUiText { public static string Get(string key) => key; }
    public class UiStringCatalog { public static UiStringCatalog Current = new(); public string Title = "Bridge Builder"; }
    public static class BridgeRecoveryLocation { public static string Path = ""; }
}
namespace BridgeBuilder.Runtime {
    public static class BridgeStartupRecovery { public static HashSet<string> Retired = new(); }
}
namespace BridgeBuilder {
    public static class Mod {
        public static Logger Log = new(); public static List<string> Messages = new();
        public static void ShowMessage(string title, string message) => TryShowMessage(title, message);
        public static bool TryShowMessage(string title,string message) {
            if(Game.SceneFlow.GameManager.instance.userInterface?.appBindings==null)return false;
            Messages.Add(message);return true;
        }
        public static void ShowRecoveryMessage(string message) => Messages.Add(message);
    }
    public class Logger {
        public List<string> Lines=new();public int Errors; public void Info(string message) { }
        public void Warn(Exception exception, string message) { }
        public void Error(string message) {Errors++;Lines.Add(message);}
        public void Error(Exception exception, string message) => Error(message + " " + exception.Message);
    }
}

namespace Game { [Flags] public enum GameMode { MainMenu=1, Game=2, Editor=4 } }
namespace Unity.Entities { public class World { public bool IsCreated; public static World? DefaultGameObjectInjectionWorld; public Game.Serialization.SaveGameSystem? Save; public T? GetExistingSystemManaged<T>() where T:class => Save as T; } }
namespace Game.Prefabs { public partial class PrefabSystem {} public partial class PrefabBase { public string name=""; public FixtureAsset? asset; } public class FixtureAsset {public string path="";} }
namespace CS2Mods.Shared.Infrastructure {
 public class QueuedLog(string name, bool showsErrorsInUI) {
    readonly Colossal.Logging.ILog log = Colossal.Logging.LogManager.GetLogger(name).SetShowsErrorsInUI(showsErrorsInUI);
    public void Error(Exception exception, string message) => log.Error(message + " " + exception.Message);
    public void Error(string message) => log.Error(message); }
 public static class PrefabCatalog { public static IEnumerable<Game.Prefabs.PrefabBase> GetAll(Game.Prefabs.PrefabSystem s) => Array.Empty<Game.Prefabs.PrefabBase>(); } }
namespace BridgeBuilder.Runtime {

 public static class BridgeAssetLoading { public static bool Ready = true; }
 public static class BridgeShutdownCleanup { public static void ReportInterruptedBatch(string message) => Mod.Log.Error(message); }
 public class Entry { public string PrefabName=""; }
 public static class BridgeAssetCatalog {
  public static Entry[] Load()=>Array.Empty<Entry>();
  public static HashSet<string> Creating = new();
  public static bool CreatingOrRetiring(string owner) => Creating.Contains(owner) || BridgeDeferredRemoval.Excluded(owner);
 }
 public static class BridgeRenderDiagnosticSession { public static bool ReadOnlyAssets; }
 public static class BridgeZipExport {
  public static HashSet<string> Invalidated = new();
  public static void Invalidate(string owner) => Invalidated.Add(owner);
 }
 public enum BridgeRuntimeAction { Delete }
 public class BridgeRuntimeRequest { public long RemovalBatch;public BridgeRuntimeAction Action; public string PrefabName=""; }
 public static class BridgeRuntimeRequests { public static void Touch(){} public static Queue<BridgeRuntimeRequest> Requests=new(); public static void Enqueue(BridgeRuntimeRequest r,string s)=>Requests.Enqueue(r); }
}

namespace BridgeBuilder.UI
{
    public static class BridgeBuilderUISystem
    {
        public static string[] Residual = Array.Empty<string>();
        public static int Verifications;
        public static bool FailVerification;
        public static string[] SyncVerifiedRemoval(string[] targets)
        {
            Verifications++;
            if (FailVerification) throw new IOException("fixture UI verification unavailable");
            return Residual.Intersect(targets).ToArray();
        }
    }
}

namespace Colossal.Logging {
 public interface ILog { ILog SetShowsErrorsInUI(bool value); void Error(string message); }
 public static class LogManager { public static ILog GetLogger(string name)=>new Quiet(); }
 public class Quiet:ILog { public ILog SetShowsErrorsInUI(bool value)=>this; public void Error(string message) {} }
}
