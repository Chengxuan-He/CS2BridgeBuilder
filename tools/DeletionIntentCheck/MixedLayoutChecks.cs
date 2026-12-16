using BridgeBuilder.Runtime;
using static System.IO.Path;

internal static class MixedLayoutChecks
{
    internal static void Run(string root, Action<bool, string> check)
    {
        static void Write(string path, string value)
        {
            Directory.CreateDirectory(GetDirectoryName(path)!);
            File.WriteAllText(path, value);
        }
        void Refuse(Action action, string message)
        {
            try { action(); }
            catch (IOException) { check(true, message); return; }
            throw new Exception(message);
        }

        string priorRoot = UnityEngine.Application.persistentDataPath;
        UnityEngine.Application.persistentDataPath = root;
        BridgeDeferredRemoval.Initialize();
        BridgeDeferredRemoval.MappingsReady();
        try
        {
            string imported = Combine(root, "ImportedData");
            foreach (string mode in new[] { "flat", "nested", "other-root", "cache", "sidecar" })
            {
                string owner = BridgeAssetInfo.NewPrefabName();
                string mesh = Combine(imported, owner, "Geometry", "mesh.Geometry");
                string legacy = mode switch
                {
                    "flat" => Combine(imported, owner + ".Prefab"),
                    "other-root" => Combine(root, "BridgeBuilder", owner, "part.Prefab"),
                    "cache" => Combine(root, "StreamingData~", "VT", owner + "_Dependencies", "part.Prefab"),
                    "sidecar" => Combine(imported, owner + ".Prefab.cid"),
                    _ => Combine(imported, "old-" + owner, "a", "b", "Bridge.PREFAB")
                };
                Write(mesh, "geometry");
                Write(legacy, "original");
                BridgeDeferredRemoval.DiscoverIncompleteCreations();
                check(!BridgeDeletionIntent.Contains(root, owner) && !BridgeDeferredRemoval.Pending(owner)
                    && File.ReadAllText(mesh) == "geometry" && File.ReadAllText(legacy) == "original",
                    mode + " legacy files preserve a split bridge for ordinary migration");
            }

            foreach (bool orphan in new[] { false, true })
            {
                string owner = BridgeAssetInfo.NewPrefabName();
                string directory = Combine(imported, owner);
                string mesh = Combine(directory, "Geometry", "mesh.Geometry");
                string legacy = Combine(imported, "old-" + owner, "Prefabs", "Bridge.Prefab");
                string current = Combine(directory, "Prefabs", "Bridge.Prefab");
                string marker = Combine(directory, BridgeDeletionIntent.Marker);
                string identity = BridgeDeletionIntent.Identity(root, owner);
                Write(mesh, "geometry");
                if (orphan) Write(current + ".cid", Guid.NewGuid().ToString("N"));
                // An old automatic marker can also have evidence for a lone root CID.
                BridgeDeletionIntent.Accept(root, owner);
                var timestamp = File.GetLastWriteTimeUtc(marker);
                var original = orphan ? File.ReadAllBytes(identity) : null;
                Write(legacy, "original");
                BridgeDeferredRemoval.DiscoverIncompleteCreations();
                BridgeDeferredRemoval.Resume();
                Refuse(() => BridgeDeferredRemoval.Verify(owner), "automatic resumption cannot renew ambiguous consent");
                Refuse(() => BridgeDeletionIntent.Cleanup(root, owner), "terminal cleanup rechecks legacy siblings");
                check(BridgeDeferredRemoval.Excluded(owner) && File.GetLastWriteTimeUtc(marker) == timestamp
                    && File.ReadAllText(mesh) == "geometry" && !File.Exists(BridgeDeletionIntent.Record(root, owner)),
                    "ambiguous marker stays hidden without authorizing physical removal");
                var receipt = BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
                check(receipt.HasValue && File.ReadAllBytes(identity).Length == 100, "explicit consent has durable evidence");
                receipt!.Value.Cancel();
                check(File.GetLastWriteTimeUtc(marker) == timestamp && (original == null
                    ? !File.Exists(identity) : original.SequenceEqual(File.ReadAllBytes(identity))),
                    "cancel restores original consent and identity");
                Refuse(() => BridgeDeletionIntent.Cleanup(root, owner), "cancelled confirmation cannot authorize removal");
                Write(current, "restored");
                Refuse(() => BridgeDeletionIntent.Cleanup(root, owner), "old marker cannot remove a restored root");
                File.Delete(current);
                var restored = Combine(directory, owner + ".Prefab");
                File.Move(legacy, restored);
                Refuse(() => BridgeDeletionIntent.Cleanup(root, owner), "old marker cannot remove a restored legacy root");
                File.Move(restored, legacy);
                BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
                BridgeDeletionIntent.ResetConfirmations();
                File.Copy(legacy, restored);
                Refuse(() => BridgeDeletionIntent.Cleanup(root, owner), "a later local restoration requires its own confirmation");
                BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
                Write(restored, "replacement");
                Refuse(() => BridgeDeletionIntent.Cleanup(root, owner), "legacy root contents still bind explicit consent");
                BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
                BridgeDeletionIntent.ResetConfirmations();
                BridgeDeletionIntent.Cleanup(root, owner);
                check(!Directory.Exists(directory) && File.ReadAllText(legacy) == "original"
                    && !File.Exists(identity), "explicit removal is limited to the selected standard directory");
            }

            string partial = BridgeAssetInfo.NewPrefabName();
            Write(Combine(imported, partial, "part.Geometry"), "unfinished");
            Write(Combine(imported, "legacy-" + partial, "part.Geometry"), "not a prefab");
            BridgeDeferredRemoval.DiscoverIncompleteCreations();
            check(BridgeDeferredRemoval.Pending(partial) && BridgeDeferredRemoval.IsSilent(partial),
                "a genuine geometry-only remnant still retires silently");
            string unmarked = BridgeAssetInfo.NewPrefabName();
            Write(Combine(imported, unmarked, "Geometry", "mesh.Geometry"), "geometry");
            BridgeDeletionIntent.CommitLedger(root, unmarked);
            Write(Combine(imported, unmarked + ".Prefab"), "legacy");
            Refuse(() => BridgeDeletionIntent.Cleanup(root, unmarked), "outside ledger alone cannot remove split content");
            PartialRootChecks.Run(root, check);
        }
        finally
        {
            BridgeDeferredRemoval.Stop();
            UnityEngine.Application.persistentDataPath = priorRoot;
        }
    }
}
