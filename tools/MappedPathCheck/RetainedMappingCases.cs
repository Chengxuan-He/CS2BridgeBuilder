using BridgeBuilder.Runtime;
using static System.IO.Path;

internal static class RetainedMappingCases
{
    internal static void Run(string root, Action<string,string> link, Action<bool,string> check, Action<Action,string> reject)
    {
        static string Dir(string path) => Directory.CreateDirectory(path).FullName;
        static bool Mapped(string path) => File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
        static string Pair(string directory)
        {
            var name = Combine(Dir(directory), "mesh.Geometry");
            File.WriteAllText(name, "original");
            File.WriteAllText(name + ".cid", Guid.NewGuid().ToString("N"));
            return name;
        }

        var owner = "b" + Guid.NewGuid();
        var blocked = "b" + Guid.NewGuid();
        foreach (var mode in new[] { "geometry", "stage", "ledger", "staged-target", "legacy-entry", "sidecar-folder" })
        {
            BridgeFileAccess.ResetBlockedOwners();
            var area = Combine(root, "retained-" + mode);
            var game = Combine(area, "game");
            var imported = Combine(game, "ImportedData");
            var mine = Dir(Combine(imported, owner));
            var other = Dir(Combine(imported, blocked));
            var stage = Combine(imported, ".bridgebuilder-local-" + blocked.Substring(1) + "~", "old-0");
            var store = Dir(Combine(area, "external"));
            var local = Pair(Combine(mine, "Geometry"));
            var active = Combine(mine, "Appearance");

            switch (mode)
            {
                case "geometry":
                    link(Combine(other, "Geometry"), GetDirectoryName(local)!);
                    reject(() => BridgeDeletionIntent.Accept(game, owner), "shared geometry refused before inspection");
                    break;
                case "stage": link(stage, mine); break;
                case "ledger":
                    link(stage, store);
                    link(BridgeDeletionIntent.Ledger(game), store);
                    break;
                case "staged-target":
                    Pair(store);
                    link(stage, store);
                    link(active, store);
                    break;
                case "legacy-entry":
                    Pair(store);
                    link(Combine(imported, owner + "_Dependencies"), store);
                    break;
                case "sidecar-folder":
                    var mesh = Pair(store);
                    File.Delete(mesh + ".cid");
                    Dir(mesh + ".cid");
                    link(active, store);
                    break;
            }
            var changed = BridgeOwnerMappings.Run(game, _ => { }, _ => { });
            check(changed.Count == 0, mode + " does not install an unsafe tree");
            if (mode is "sidecar-folder" or "staged-target")
            {
                check(BridgeFileAccess.BlockedOwner(owner) && Mapped(active), mode + " retains original links and blocks this owner");
                continue;
            }
            if (mode == "legacy-entry")
            {
                var path = Combine(imported, owner + "_Dependencies", "mesh.Geometry");
                var audit = BridgeDiskAudit.ForMemoryFailures(game, new Dictionary<string,string>{{owner,"fixture"}}, new[]{path,path+".cid"});
                check(!audit.RetireFiles(new HashSet<string>{owner}, Combine(area,"backup"),out _) && !audit.Changed
                    && File.ReadAllText(path) == "original" && !Directory.Exists(Combine(area,"backup")),
                    "legacy owner names do not grant permission to move an external target");
                continue;
            }

            check(BridgeFileAccess.BlockedOwner(blocked) && !BridgeFileAccess.BlockedOwner(owner),
                mode + " keeps a usable local owner distinct from the blocked alias");
            reject(() => BridgeDeletionIntent.Accept(game, owner), mode + " still refuses consent after inspection");
            check(!File.Exists(Combine(mine, BridgeDeletionIntent.Marker)) && !Directory.EnumerateFiles(store).Any(),
                mode + " created no marker or ledger");
            if (mode == "ledger") continue;
            reject(() => BridgeFileAccess.RequireOwnerWrite(game,owner,new[]{local}), mode + " blocks writes");
            reject(() => BridgeFileAccess.DeletePayload(mine), mode + " blocks direct deletion");
            reject(() => BridgeFileAccess.MovePayload(mine,Combine(area,"backup")), mode + " blocks direct retirement");
            check(File.ReadAllText(local) == "original", mode + " preserves original geometry");
            var unrelated = "b" + Guid.NewGuid();
            var safe = Pair(Combine(imported,unrelated,"Geometry"));
            BridgeFileAccess.RequireOwnerWrite(game,unrelated,new[]{safe});
            check(File.Exists(safe), mode + " unrelated bridges are still writable");
        }
        BridgeFileAccess.ResetBlockedOwners();
    }
}
