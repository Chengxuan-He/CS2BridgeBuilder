using BridgeBuilder.Runtime;
using static System.IO.Path;

internal static class PartialRootChecks
{
    internal static void Run(string root, Action<bool, string> check)
    {
        var imported = Combine(root, "ImportedData");
        static void Write(string path, string text)
        {
            Directory.CreateDirectory(GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
        void Preserve(string owner, string path)
        {
            var contents = File.ReadAllBytes(path);
            try { BridgeDeletionIntent.Cleanup(root, owner); throw new Exception("Removed a restored root: " + path); }
            catch (IOException) { }
            check(File.ReadAllBytes(path).SequenceEqual(contents), "a partial restoration must survive cleanup");
        }
        foreach (var name in new[] { "Prefabs/Bridge.Prefab.cid", "Legacy/Bridge.Prefab.cid",
            "{owner}.Prefab.cid", "Legacy/old-{owner}.Prefab.cid", "Prefabs/Lower.Prefab", "Prefabs/Upper.Prefab",
            "Prefabs/Lower.Prefab.cid", "{owner}_Upper.Prefab.cid", "{owner}_Lower.Prefab" })
        {
            var owner = BridgeAssetInfo.NewPrefabName();
            var directory = Combine(imported, owner);
            var file = Combine(directory, name.Replace("{owner}", owner));
            Write(Combine(directory, "Geometry", "part.Geometry"), "geometry");
            Write(file, Guid.NewGuid().ToString("N"));
            BridgeDeferredRemoval.DiscoverIncompleteCreations();
            check(!BridgeDeletionIntent.Contains(root, owner) && !BridgeDeferredRemoval.Pending(owner),
                "a partial restoration is not an abandoned creation: " + name);

            // Prior automatic markers may already have captured a lone root CID.
            BridgeDeletionIntent.Accept(root, owner);
            BridgeDeletionIntent.CommitLedger(root, owner);
            BridgeDeletionIntent.ResetConfirmations();
            Preserve(owner, file);
            var renewed = BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
            check(renewed.HasValue, "an ambiguous old marker needs new consent");
            renewed!.Value.Cancel();
            Preserve(owner, file);
            BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
            var timestamp = File.GetLastWriteTimeUtc(file);
            Write(file, Guid.NewGuid().ToString("N"));
            File.SetLastWriteTimeUtc(file, timestamp);
            Preserve(owner, file);
            BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
            BridgeDeletionIntent.ResetConfirmations();
            BridgeDeletionIntent.Cleanup(root, owner);
            check(!Directory.Exists(directory), "explicit consent must still remove the selected UUID");
        }

        foreach (var restored in new[] { "Bridge.Prefab", "Bridge.Prefab.cid" })
        {
            var owner = BridgeAssetInfo.NewPrefabName();
            string path = Combine(imported, owner, "Prefabs", restored);
            Write(path, "restored after discovery");
            try { BridgeDeferredRemoval.MarkFailedCreation(owner, requireMissingRoot: true); }
            catch (InvalidDataException) { }
            check(!BridgeDeletionIntent.Contains(root, owner) && !File.Exists(BridgeDeletionIntent.Identity(root, owner))
                && File.ReadAllText(path) == "restored after discovery", "late restoration cannot acquire a marker");
        }

        foreach (var kind in new[] { "pending", "geometry", "empty", "truncated", "complete",
            "other-pending", "unknown", "carried", "cid", "locked" })
        {
            var owner = BridgeAssetInfo.NewPrefabName();
            var directory = Combine(imported, owner);
            var file = Combine(directory, "Prefabs", "Bridge.Prefab");
            var request = new BridgeAssetInfo(owner, "Test", "Road", null, "Lift01", "first", true);
            string Document(BridgeAssetInfo info) => "{\"name\":\"" + owner +
                "\",\"components\":{\"$rcontent\":[{\"$type\":\"1|Game.Prefabs.UIObject, Game\",\"name\":\"" +
                BridgeAssetMetadata.Encode(info) + "\"}]}}";
            Write(Combine(directory, "Geometry", "part.Geometry"), "geometry");
            switch (kind)
            {
                case "geometry": break;
                case "empty": Write(file, ""); break;
                case "truncated": Write(file, "{\"name\":"); break;
                case "unknown": Write(file, "{\"name\":\"" + owner + "\"}"); break;
                case "carried": Write(Combine(directory, "Prefabs", "Lower.Prefab"), "carried"); break;
                case "cid": Write(file + ".cid", Guid.NewGuid().ToString("N")); break;
                case "complete": case "other-pending":
                    Write(file, Document(new BridgeAssetInfo(owner, "Test", "Road", null, "Lift01",
                        kind == "complete" ? "first" : "later", kind == "other-pending")));
                    Write(file + ".cid", Guid.NewGuid().ToString("N"));
                    break;
                default: Write(file, Document(request)); break;
            }
            bool expected = kind is "pending" or "geometry" or "empty" or "truncated";
            using (var held = kind == "locked" ? File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None) : null)
            {
                try { BridgeDeferredRemoval.RetireCreation(request, null); }
                catch (InvalidDataException) when (!expected) { }
                catch (IOException) when (kind == "locked") { }
            }
            BridgeDeferredRemoval.RetryFailedCreations(DateTime.UtcNow.AddMinutes(1));
            check(BridgeDeferredRemoval.Excluded(owner) && !BridgeDeferredRemoval.CanEditMap(owner)
                && BridgeDeferredRemoval.Pending(owner) == expected && BridgeDeletionIntent.Contains(root, owner) == expected,
                "a missing CID must not grant retirement by UUID alone: " + kind);
            if (!expected) continue;
            BridgeDeletionIntent.Cleanup(root, owner);
            check(!Directory.Exists(directory), "genuine failure can still be cleaned up: " + kind);
        }
    }
}
