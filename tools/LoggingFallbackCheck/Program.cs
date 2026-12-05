using BridgeBuilder.Runtime;
using Colossal.Logging;
using UnityEngine;

static void Check(bool value, string why) { if (!value) throw new Exception(why); }
static Exception? Write(UnityLogger log) {
    try { log.Internal_WriteStream(null!, new Level(), "message {0} 日本", new InvalidOperationException("original"), TextWriter.Null); return null; }
    catch (Exception e) { return e; }
}
Application.persistentDataPath = Path.Combine(Path.GetTempPath(), "BBLogging-" + Guid.NewGuid());
BridgeLoggingFallback.Start();
var logger = new UnityLogger();
Check(Write(logger) == null && DebugLogHandler.Records.Count == 0, "healthy write unchanged");
logger.Mode = 1;
Check(Write(logger) == null, "missing writer recovered");
Check(DebugLogHandler.Records.Last().Contains("message {0} 日本") && DebugLogHandler.Records.Last().Contains("original"), "message and original exception preserved");
logger.Mode = 2;
Check(Write(logger) is NullReferenceException, "unrelated null reference retained");
logger.Mode = 3;
Check(Write(logger) is IOException, "unrelated exception retained");
logger.Mode = 1;
DebugLogHandler.Fail = true;
Check(Write(logger) == null, "file fallback succeeds");
var file = Path.Combine(Application.persistentDataPath, "Logs", "BridgeBuilder.LoggingFallback.log");
Check(File.ReadAllText(file).Contains("Default sink failure"), "file records sink failure");
// A file occupying the directory path creates a real, isolated IO failure.
File.Move(file, Path.Combine(Application.persistentDataPath, "saved.log"));
Directory.Delete(Path.GetDirectoryName(file)!);
File.WriteAllText(Path.GetDirectoryName(file)!, "block directory");
Check(Write(logger) is NullReferenceException, "both sinks fail: original retained");
DebugLogHandler.Fail = false;
Exception? recursive = null;
DebugLogHandler.Callback = () => recursive = Write(new UnityLogger { Mode = 1 });
Check(Write(logger) == null && recursive is NullReferenceException, "recursive recovery bounded");
DebugLogHandler.Callback = null;
Parallel.For(0, 32, _ => Check(Write(new UnityLogger { Mode = 1 }) == null, "parallel recovery"));
BridgeLoggingFallback.Stop();
Check(Write(logger) is NullReferenceException, "unpatch restores native failure");
Console.WriteLine("PASS actual Harmony fixture: healthy/null writer, unrelated faults, Unicode/braces, original exception, both sinks, recursion, concurrency, unpatch.");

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
namespace Colossal.Logging {
    public class Level { public override string ToString() => "Warn"; }
    public class UnityLogger {
        private TextWriter? m_StreamWriter = TextWriter.Null;
        public string name => "SceneFlow";
        public int Mode;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public void Internal_WriteStream(UnityEngine.Object context, Level level, string format, Exception exception, TextWriter stdStream) {
            m_StreamWriter = Mode == 1 || Mode == 3 ? null : TextWriter.Null;
            if (Mode == 3) throw new IOException("unrelated");
            if (Mode == 2) throw new NullReferenceException("unrelated");
            m_StreamWriter!.Write(format);
        }
    }
}
