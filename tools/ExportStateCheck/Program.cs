using CS2Mods.Shared.Infrastructure;
var root=Path.Combine(Path.GetTempPath(),"BBExportState-"+Guid.NewGuid().ToString("N"));
ExportPaths.Root=root;
void Check(bool condition,string message){if(!condition)throw new Exception(message);Console.WriteLine("PASS "+message);}
Check(ExportStateStore.Load().ExportNames().Count==0&&!File.Exists(ExportPaths.StateFile),"missing state is empty without writing payload");
var current="exportName\tfingerprint\tlastExportUtc\nBridge\tfp\t2026-11-15T00:00:00Z\n";
File.WriteAllText(ExportPaths.StateFile,current);
var first=ExportStateStore.Load();Check(first.IsUnchanged("Bridge","fp")&&File.ReadAllText(ExportPaths.StateFile)==current,"current state read without rewriting");
first.Record("Second","fp2");first.Save();var saved=File.ReadAllText(ExportPaths.StateFile);
Check(ExportStateStore.Load().IsUnchanged("Second","fp2")&&File.ReadAllText(ExportPaths.StateFile)==saved,"new state cold reread unchanged");
var unsupported="sourceId\tfingerprint\texportName\tlastExportUtc\nsource\tfp\tBridge\t2026-11-15\n";
File.WriteAllText(ExportPaths.StateFile,unsupported);var rejected=false;
try{ExportStateStore.Load();}catch(InvalidDataException){rejected=true;}
Check(rejected&&File.ReadAllText(ExportPaths.StateFile)==unsupported,"unsupported historical state rejected without implicit rewriting");
void Expect<T>(Action action, string message) where T : Exception
{
    try { action(); }
    catch (T) { Check(true, message); return; }
    throw new Exception(message);
}
foreach (var broken in new[] { "", "exportName\tfingerp", current + "truncated",
    current + "Other\tfp\t2026-", current + "Bridge\tfp2\t2026-11-15T00:00:00Z\n" })
{
    File.WriteAllText(ExportPaths.StateFile, broken);
    Expect<InvalidDataException>(() => ExportStateStore.Load(), "rejected incomplete or duplicate export state");
    Check(File.ReadAllText(ExportPaths.StateFile) == broken, "rejected state remains unchanged");
}
File.WriteAllText(ExportPaths.StateFile, current);
var pending = ExportStateStore.Load();
pending.Record("Another", "fp2");
using (File.Open(ExportPaths.StateFile, FileMode.Open, FileAccess.Read, FileShare.None))
{
    Expect<IOException>(() => ExportStateStore.Load(), "locked state cannot become an empty store");
    Expect<IOException>(pending.Save, "locked destination prevents a write");
}
Check(File.ReadAllText(ExportPaths.StateFile) == current, "failed save preserves original bytes");
if (OperatingSystem.IsWindows())
{
    using (File.Open(ExportPaths.StateFile, FileMode.Open, FileAccess.Read, FileShare.Read))
        Expect<IOException>(pending.Save, "Windows replacement denied after successful read");
    Check(File.ReadAllText(ExportPaths.StateFile) == current, "failed replacement preserves original bytes");
}
pending.Save();
var stale = ExportStateStore.Load();
pending.Remove("Bridge");
pending.Save();
stale.Record("Stale", "fp3");
Expect<InvalidOperationException>(stale.Save, "a stale request cannot reverse a later removal");
Check(ExportStateStore.Load().ExportNames().SequenceEqual(new[] { "Another" }), "same-store retry and removal persisted");
File.Delete(ExportPaths.StateFile);
var initial = ExportStateStore.Load();
initial.Save();
Check(!File.Exists(ExportPaths.StateFile), "unchanged snapshot does not write an empty file");
initial.Record("First", "fp");
File.WriteAllText(ExportPaths.StateFile, current);
Expect<IOException>(initial.Save, "concurrent first publication preserves winner");
Check(File.ReadAllText(ExportPaths.StateFile) == current && !Directory.EnumerateFiles(root, "*.tmp").Any(),
    "no partial or temporary state left after failure");

#if NATIVE_JSON
var config = ExportPaths.SettingsFile;
void Defaults()
{
    var settings = ExportSettings.Load();
    Check(settings.QuietFrames == 180 && settings.MaxWaitFrames == 3600 &&
          settings.NamePrefix == "RBBridge", "safe in-memory defaults");
}
Defaults();
Check(!File.Exists(config), "a missing configuration stays absent");
foreach (var invalid in new[] { "", "null", "{", "{\"QuietFrames\":" })
{
    File.WriteAllText(config, invalid);
    Defaults();
    Check(File.ReadAllText(config) == invalid, "invalid configuration not rewritten");
}
var valid = "{\"QuietFrames\":45,\"MaxWaitFrames\":900,\"NamePrefix\":\"Custom\"}";
File.WriteAllText(config, valid);
using (File.Open(config, FileMode.Open, FileAccess.Read, FileShare.None)) Defaults();
Check(File.ReadAllText(config) == valid && ExportSettings.Load().QuietFrames == 45,
    "temporarily locked configuration is retried");
Expect<IOException>(() => ExportSettings.SaveCurrent(40, 400, "ex"), "migration cannot replace a new configuration");
Check(File.ReadAllText(config) == valid, "concurrent configuration preserved");
File.Delete(config);
var ini = Path.Combine(root, "settings.ini");
File.WriteAllText(ini, "QuietFrames=51\nMaxWaitFrames=902\nNamePrefix=custom");
Check(BridgeBuilder.Runtime.BridgeExportSettingsMigration.Run(out var migrated, out _) && migrated,
    "one-time migration creates settings with the native JSON serializer");
var restored = ExportSettings.Load();
Check(restored.QuietFrames == 51 && restored.MaxWaitFrames == 902 && restored.NamePrefix == "custom" &&
    File.Exists(ini) && !Directory.EnumerateFiles(root, "*.tmp").Any(), "migrated settings cold-read and INI retained");
#else
Console.WriteLine("SKIP native JSON checks: set GameManagedDir to a local game Managed directory.");
#endif
Console.WriteLine("Retained isolated fixture: "+root);
namespace CS2Mods.Shared.Infrastructure
{
    internal static class ExportPaths
    {
        internal static string Root = "";
        internal static string DataDirectory => Root;
        internal static string StateFile => Path.Combine(Root, "export-state.tsv");
        internal static string SettingsFile => Path.Combine(Root, "settings.json");
        internal static void EnsureDataDirectory() => Directory.CreateDirectory(Root);
    }
}
namespace CS2Mods.Shared
{
    internal static class ModHost
    {
        internal const string DefaultNamePrefix = "RBBridge";
        internal static readonly Logger Log = new();
        internal sealed class Logger { internal void Warn(Exception error, string message) { } }
    }
}
