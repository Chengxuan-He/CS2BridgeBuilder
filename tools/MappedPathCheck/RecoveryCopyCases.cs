using BridgeBuilder.Runtime;
using BridgeBuilder.Settings;
using CS2Mods.Shared.Infrastructure;
using static System.IO.Path;

internal static class RecoveryCopyCases
{
    internal static void Run(string root, Action<string,string> link, Action<bool,string> check)
    {
        static string Dir(string path) => Directory.CreateDirectory(path).FullName;
        foreach (var mode in new[] { "ordinary", "outside", "parent", "live", "child", "save", "pending", "destination", "retained" })
        {
            BridgeFileAccess.ResetBlockedOwners();
            var area = Combine(root, "recovery-" + mode);
            var game = UnityEngine.Application.persistentDataPath = Dir(Combine(area, "game"));
            var backup = BridgeRecoveryLocation.DefaultPath = Combine(area, "backup");
            var owner = "b" + Guid.NewGuid();
            var bridge = Dir(Combine(game, "ImportedData", owner));
            var live = Combine(Dir(Combine(bridge, "Prefabs")), "Bridge.Prefab");
            var source = Combine(ExportPaths.DataDirectory, "RemovedBridgeFiles");
            File.WriteAllText(live, "live");
            var target = mode switch
            {
                "outside" or "retained" => Dir(Combine(area, "archive")),
                "live" => bridge,
                "save" => Dir(Combine(game,"Saves","Account")),
                "pending" => Dir(BridgeDeletionIntent.Ledger(game)),
                _ => source
            };
            if (mode == "parent") link(Combine(game, "ModsData"), Dir(Combine(area,"profile")));
            if (mode == "destination") link(backup, bridge);
            if (mode == "retained") link(Combine(game,"ImportedData",".bridgebuilder-local-" + Guid.NewGuid() + "~","old-0"), target);
            if (target != source) link(source,target);
            else Dir(source);
            if (mode == "child") link(Combine(source,"nested"), bridge);
            if (mode != "live") File.WriteAllText(Combine(source, "legacy.dat"), "legacy");

            BridgeOwnerMappings.Run(game, _ => { }, _ => { });
            BridgeInspectionRecoveryCopies.Run();
            check(File.ReadAllText(live) == "live" && !Directory.EnumerateDirectories(bridge,"Legacy-*").Any(),
                mode + " recovery preserves live assets");
            if (mode is "ordinary" or "outside" or "parent")
                check(!Directory.Exists(source) && File.ReadAllText(Directory.GetFiles(backup,"legacy.dat",SearchOption.AllDirectories).Single()) == "legacy",
                    mode + " independent legacy backup relocated");
            else
                check(Directory.Exists(source) && (mode=="live" || File.ReadAllText(Combine(source,"legacy.dat")) == "legacy")
                    && (mode=="destination" || !Directory.Exists(backup)), mode + " overlapping backup left in place");
        }
        BridgeFileAccess.ResetBlockedOwners();
    }
}

namespace CS2Mods.Shared.Infrastructure
{
    internal static class ModHost
    {
        internal const string Id = "BridgeBuilder";
        internal static class Log
        {
            internal static void Error(Exception error, string message) => throw new NotSupportedException();
            internal static void Error(string message) => throw new NotSupportedException();
            internal static void Warn(string message) => throw new NotSupportedException();
        }
    }
}

namespace BridgeBuilder.Settings
{
    internal static class BridgeRecoveryLocation { internal static string DefaultPath = ""; }
}

namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static class Log
        {
            internal static void Info(string message) { }
            internal static void Warn(Exception error, string message) => Console.WriteLine(message + " " + error.Message);
        }
    }
}
