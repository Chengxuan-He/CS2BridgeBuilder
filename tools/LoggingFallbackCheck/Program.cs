using CS2Mods.Shared.Infrastructure;
using BridgeBuilder.Runtime;
using Colossal.Logging;
using UnityEngine;

static void Check(bool value, string why) { if (!value) throw new Exception(why); }
var root = Path.Combine(Path.GetTempPath(), "BBLogging-" + Guid.NewGuid());
var writer = new BridgeLoggingFallback(root);
var supplied = new InvalidOperationException("original");
const string message = "message {0} 日本";
Exception? Write(UnityLogger log) {
    try { writer.Write(log, Level.Warn, message, supplied); return null; }
    catch (Exception e) { return e; }
}
void Foreign() {
    foreach (var name in new[] { "SceneFlow", "ChangeInternalRoads", "BridgeBuilder.Other" }) {
        var log = new UnityLogger(name) { Mode = 1 };
        var count = DebugLogHandler.Records.Count;
        try { log.Internal_WriteStream(null, Level.Warn, message, null, null); throw new Exception("foreign exception lost"); }
        catch (NullReferenceException) {}
        Check(Write(log) is NullReferenceException && DebugLogHandler.Records.Count == count, "foreign sink intercepted");
    }
}
try {
    Foreign();
    var logger = new UnityLogger("BridgeBuilder");
    Check(Write(logger) == null && DebugLogHandler.Records.IsEmpty, "healthy write unchanged");
    logger.Mode = 2;
    Check(Write(logger) is NullReferenceException, "unrelated null reference retained");
    logger.Mode = 3;
    Check(Write(logger) is IOException, "unrelated exception retained");

    var startup = new TaskCompletionSource();
    QueuedLog.Start(startup.Task, writer.Write);
    Foreign();
    var normal = new QueuedLog("BridgeBuilder", true);
    var inspection = new QueuedLog("BridgeBuilder.SelfCheck", false);
    var removal = new QueuedLog("BridgeBuilder.Deletion", false);
    foreach (var channel in new[] { normal, inspection, removal }) ((UnityLogger)channel.Native!).Mode = 1;
    normal.Info("loaded");
    inspection.Warn(supplied, message);
    removal.Error(supplied, "cleanup");
    Check(DebugLogHandler.Records.IsEmpty, "queue delivered before startup rotation");
    startup.SetResult();
    Check(SpinWait.SpinUntil(() => DebugLogHandler.Records.Count >= 3, 5000), "missing queue deliveries");
    var lines = DebugLogHandler.Records.ToArray();
    Check(lines[0].Contains("[BridgeBuilder] [Info]") && lines[0].Contains("loaded"), "info category");
    Check(lines[1].Contains("[BridgeBuilder.SelfCheck] [Warn]") && lines[1].Contains(message) &&
        lines[1].Contains("original") && lines[1].Contains("NullReferenceException"), "warning metadata");
    Check(lines[2].Contains("[BridgeBuilder.Deletion] [Error]") && lines[2].Contains("cleanup") &&
        lines[2].Contains("original"), "error detail preserved");
    ((UnityLogger)normal.Native!).Enabled = false;
    normal.Info("filtered"); normal.Warn("filtered"); normal.Error("filtered");
    inspection.Info("sentinel");
    Check(SpinWait.SpinUntil(() => DebugLogHandler.Records.Count >= 4, 5000)
        && DebugLogHandler.Records.Last().Contains("sentinel"), "level filtering");
    QueuedLog.Stop();
    Foreign();

    logger.Mode = 1;
    DebugLogHandler.Fail = true;
    Check(Write(logger) == null, "file fallback succeeds");
    var file = Path.Combine(root, "Logs", "BridgeBuilder.LoggingFallback.log");
    Check(File.ReadAllText(file).Contains("Default sink failure"), "file records sink failure");
    File.Move(file, Path.Combine(root, "saved.log"));
    Directory.Delete(Path.GetDirectoryName(file)!);
    File.WriteAllText(Path.GetDirectoryName(file)!, "block directory");
    Check(Write(logger) is NullReferenceException, "both sinks fail: original retained");
    DebugLogHandler.Fail = false;
    Exception? recursive = null;
    DebugLogHandler.Callback = () => recursive = Write(logger);
    Check(Write(logger) == null && recursive is NullReferenceException, "recursive recovery bounded");
    DebugLogHandler.Callback = null;
    Parallel.For(0, 32, _ => Check(Write(new UnityLogger("BridgeBuilder") { Mode = 1 }) == null, "parallel recovery"));
    Console.WriteLine("PASS local queue, filtering, three categories, foreign isolation, Unicode, both sinks, recursion and concurrency.");
}
finally {
    QueuedLog.Stop();
    if (Directory.Exists(root)) Directory.Delete(root, true);
}

namespace UnityEngine {
    public static class Debug { }
    public interface ILogHandler { void LogFormat(LogType type, Object? context, string format, params object[] args); }
    public class Object { }
    public enum LogType { Warning }
    public static class Application { public static string persistentDataPath = ""; }
    public class DebugLogHandler : ILogHandler {
        public static readonly System.Collections.Concurrent.ConcurrentQueue<string> Records = new();
        public static bool Fail;
        public static Action? Callback;
        public void LogFormat(LogType type, Object? context, string format, params object[] args) {
            if (Fail) throw new IOException("sink unavailable");
            Callback?.Invoke();
            Records.Enqueue(string.Format(format, args));
        }
    }
}
namespace Colossal.Core {
    static class MainThreadDispatcher {
        public static void RegisterUpdater(Action action) => action();
    }
}
namespace Colossal.Logging {
    public enum Level { Info, Warn, Error }
    public interface ILog {
        string name { get; }
        ILog SetShowsErrorsInUI(bool enabled);
        bool isLevelEnabled(Level level);
        void Info(object message);
        void Warn(object message);
        void Warn(Exception cause, object message);
        void Internal_WriteStream(object? context, Level level, string format, Exception? exception, TextWriter? output);
    }
    static class LogManager {
        public static ILog GetLogger(string name) => new UnityLogger(name);
    }
    public sealed class UnityLogger(string category) : ILog {
        public string name => category;
        public bool isOpen { get; private set; }
        public bool Enabled = true;
        public int Mode;
        public ILog SetShowsErrorsInUI(bool enabled) => this;
        public bool isLevelEnabled(Level level) => Enabled;
        public void Info(object message) => throw new Exception("global handler");
        public void Warn(object message) => throw new Exception("global handler");
        public void Warn(Exception cause, object message) => throw new Exception("global handler");
        public void Internal_WriteStream(object? context, Level level, string format, Exception? exception, TextWriter? output) {
            isOpen = Mode == 0 || Mode == 2;
            if (Mode == 3) throw new IOException("unrelated");
            if (Mode != 0) throw new NullReferenceException("write failed");
        }
    }
}
