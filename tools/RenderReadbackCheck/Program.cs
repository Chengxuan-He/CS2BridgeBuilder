using BridgeBuilder;
using BridgeBuilder.Runtime;

// Production request tracking with controlled callbacks and real marker files.
// No game world, GPU, player diagnostics or asset database is touched.
var root = Path.Combine(args.Length == 0 ? Path.GetTempPath() : args[0],
    "BridgeReadbacks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
const string metadata = "{\"owner\":\"owner\",\"resourcesOnly\":true}";
string Complete() => Path.Combine(root, "complete.json");
string Failed() => Path.Combine(root, "failed.json");
BridgeRenderReadbacks Start() => new(root, metadata);
var checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    ++checks;
}
void Pending(string name) => Check(!File.Exists(Complete()) && !File.Exists(Failed()), name);
void Verify(bool success)
{
    string path = success ? Complete() : Failed();
    Check(File.ReadAllText(path) == metadata, "terminal payload");
    File.Delete(path);
    Check(!Directory.EnumerateFileSystemEntries(root).Any(), "no conflicting or temporary markers");
}

var group = Start();
var callbacks = new List<Action<int>>();
int captured = 0, released = 0;
for (var i = 0; i < 16; i++)
    group.Request<int>("mesh", callbacks.Add, _ => Interlocked.Increment(ref captured),
        () => Interlocked.Increment(ref released));
callbacks[0](0);
group.Close();
Parallel.For(1, 15, index => callbacks[index](1));
Pending("last callback still outstanding");
Parallel.For(0, 16, _ => callbacks[15](2));
group.Close();
Check(captured == 16 && released == 16, "duplicate callback and repeated close");
Verify(true);

group = Start();
Check(group.Request<int>("inline", f => f(0), _ => { }), "synchronous submission");
Pending("producer still active");
group.Close();
Verify(true);

group = Start();
Action<int>? late = null;
int previous = released;
Check(!group.Request<int>("submission", f => { late = f; throw new IOException("submit"); },
    _ => captured++, () => released++), "submission reports failure");
late!(0);
Check(released == previous + 1 && captured == 16, "rejected work releases once");
group.Close();
Verify(false);

group = Start();
callbacks.Clear();
group.Request<int>("cancel", callbacks.Add, _ => { }, () => released++);
group.Close(cancelled: true);
Pending("cancelled capture still owns a buffer");
callbacks.Single()(0);
Verify(false);

group = Start();
group.Fail(new IOException("earlier observation failed"), "resource");
group.Close();
Verify(false);

Mod.Log.Throw = true;
int warnings = Mod.Log.Warnings;
group = Start();
callbacks.Clear();
group.Request<int>("mesh", callbacks.Add, _ => File.WriteAllText(root, "cannot write to a directory"),
    () => throw new InvalidOperationException("release"));
group.Close();
callbacks.Single()(0);
Check(Mod.Log.Warnings == warnings + 2, "write and disposal failures independently reported");
Verify(false);

group = Start();
Check(!group.Request<int>("inline with late error", f => { f(1); throw new IOException("after"); },
    _ => { }, () => released++), "reentrant callback followed by a failed submission");
Check(released == previous + 3, "no duplicate disposal after synchronous callback");
group.Close();
Verify(false);

File.WriteAllText(Complete(), "older");
Start().Close();
Check(File.ReadAllText(Complete()) == "older", "failed marker rename must preserve previous completion");
File.Delete(Complete());
Check(!Directory.EnumerateFileSystemEntries(root).Any(), "temporary marker removed");
Directory.Delete(root);
warnings = Mod.Log.Warnings;
Start().Close();
Check(Mod.Log.Warnings == warnings + 1 && !Directory.Exists(root), "marker write errors are contained");
Console.WriteLine($"PASS {checks} render readback checks");

namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static class Log
        {
            internal static bool Throw;
            internal static int Warnings;
            internal static void Warn(Exception error, string label)
            {
                Interlocked.Increment(ref Warnings);
                if (Throw) throw new IOException(label, error);
            }
        }
    }
}
