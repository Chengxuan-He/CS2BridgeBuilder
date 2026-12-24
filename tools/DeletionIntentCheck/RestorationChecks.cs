using BridgeBuilder.Runtime;
using Game.SceneFlow;

internal static class RestorationChecks
{
    internal static void Run(string root, string owner, Action<bool, string> check)
    {
        UnityEngine.Application.persistentDataPath = root;
        var directory = Path.Combine(root, "ImportedData", owner);
        var prefab = Path.Combine(directory, "Prefabs", "Bridge.Prefab");
        var cid = prefab + ".cid";
        var marker = Path.Combine(directory, BridgeDeletionIntent.Marker);
        var identity = BridgeDeletionIntent.Identity(root, owner);
        void Reject(Action action, string message)
        {
            try { action(); }
            catch (BridgePathConflictException) when (BridgeDeletionIntent.Unavailable(owner)) { check(true, message); return; }
            catch (IOException) when (!BridgeDeletionIntent.Unavailable(owner)) { check(true, message); return; }
            throw new Exception(message);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(prefab)!);
        File.WriteAllText(prefab, "source-data");
        File.WriteAllText(cid, "source-cid");
        BridgeFileAccess.BlockOwner(owner);
        try
        {
            check(BridgeDeferredRemoval.Excluded(owner), "unconfirmed mappings remain hidden without manufacturing consent");
            var bridge = new Game.Prefabs.NetGeometryPrefab { name = owner, asset = new() { path = prefab } };
            check(BridgeDeferredRemoval.ExcludedPrefab(bridge),
                "the blocked network cannot be placed while the mapping is unconfirmed");
            bridge.name = "source " + owner;
            check(!BridgeDeferredRemoval.ExcludedPrefab(bridge), "a blocked UUID in an unrelated name cannot hide a source road");
            check(!BridgeDeferredRemoval.Prepare(owner) && !BridgeDeferredRemoval.Verify(owner) && !BridgeDeferredRemoval.Schedule(owner), "blocked removal returns failure without scheduling");
            Reject(() => BridgeDeletionIntent.Accept(root, owner, reconfirm: true), "a blocked mapping cannot receive a marker");
            Reject(() => BridgeDeletionIntent.CommitLedger(root, owner), "a blocked mapping cannot receive an outside record");
            check(!File.Exists(marker) && !File.Exists(identity) && !BridgeDeletionIntent.Contains(root, owner),
                "blocking the owner has no durable side effects");
        }
        finally { BridgeFileAccess.ResetBlockedOwners(); }
        var receipt = BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
        check(new FileInfo(marker).Length == 0 && File.Exists(identity)
            && !File.Exists(BridgeDeletionIntent.Record(root, owner)), "identity never replaces the marker or grants ledger consent");
        BridgeFileAccess.BlockOwner(owner);
        try { Reject(() => receipt!.Value.Cancel(), "unsafe storage cannot be changed through an older cancellation receipt"); }
        finally { BridgeFileAccess.ResetBlockedOwners(); }
        receipt!.Value.Cancel();
        check(!File.Exists(identity) && !File.Exists(marker), "cancel removes the new digest together with its marker");
        BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
        var proof = File.ReadAllBytes(identity);
        BridgeDeletionIntent.ResetConfirmations();
        BridgeDeletionIntent.Verify(root, owner);
        check(proof.Length == 100 && File.ReadAllBytes(identity).SequenceEqual(proof),
            "a normal restart verifies the persisted fingerprints without rewriting them");
        BridgeFileAccess.BlockOwner(owner);
        try
        {
            Reject(() => BridgeDeletionIntent.Cleanup(root, owner), "a later mapping conflict prevents physical cleanup");
            check(File.Exists(prefab) && File.Exists(marker) && File.ReadAllBytes(identity).SequenceEqual(proof),
                "new mapping uncertainty protects the payload, proof and intent");
        }
        finally { BridgeFileAccess.ResetBlockedOwners(); }
        File.WriteAllBytes(identity, proof.Take(30).ToArray());
        Reject(() => BridgeDeletionIntent.Verify(root, owner), "a truncated fingerprint cannot authorize deletion");
        Reject(() => BridgeDeletionIntent.Accept(root, owner, reconfirm: true), "a malformed proof cannot be silently overwritten");
        File.WriteAllBytes(identity, proof);
        var backup = Path.Combine(root, "old-backup");
        File.WriteAllText(backup, "backup-data");
        File.SetLastWriteTimeUtc(backup, DateTime.UtcNow.AddDays(-1));
        File.Copy(backup, prefab, true);
        BridgeDeletionIntent.ResetConfirmations();
        Reject(() => BridgeDeletionIntent.Cleanup(root, owner), "an older root copied in place is preserved after restart");
        check(File.ReadAllText(prefab) == "backup-data" && File.ReadAllBytes(identity).SequenceEqual(proof),
            "refusing restored content keeps both payload and prior proof unchanged");
        var renewal = BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
        BridgeDeletionIntent.Verify(root, owner);
        renewal!.Value.Cancel();
        check(File.ReadAllBytes(identity).SequenceEqual(proof), "rejected explicit renewal restores the exact prior digest");
        Reject(() => BridgeDeletionIntent.Verify(root, owner), "rollback cannot authorize the restored payload");
        BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
        var prior = File.GetLastWriteTimeUtc(cid);
        File.WriteAllText(cid, "backup-cid");
        File.SetLastWriteTimeUtc(cid, prior);
        BridgeDeletionIntent.ResetConfirmations();
        Reject(() => BridgeDeletionIntent.Verify(root, owner), "different CID bytes with unchanged times and length still invalidate consent");

        File.Delete(identity);
        var legacyTime = File.GetLastWriteTimeUtc(marker);
        BridgeDeletionIntent.Accept(root, owner);
        check(!File.Exists(identity) && File.GetLastWriteTimeUtc(marker) == legacyTime
            && BridgeDeletionIntent.Contains(root, owner), "automatic discovery leaves legacy consent hidden and unchanged");
        Reject(() => BridgeDeletionIntent.Cleanup(root, owner), "a surviving root without proof requires explicit confirmation");
        BridgeDeferredRemoval.Initialize();
        BridgeDeferredRemoval.MappingsReady();
        BridgeDeferredRemoval.Resume();
        BridgeBulkRemoval.RequestConfirmation();
        GameManager.instance.userInterface!.appBindings!.Reply!(0);
        check(BridgeBulkRemoval.IncludesMapOwner(owner) && File.Exists(identity),
            "the settings action includes an excluded legacy owner when explicitly reconfirmed");
        BridgeDeletionIntent.Verify(root, owner);
        BridgeBulkRemoval.Update(() => throw new IOException("preflight refused"));
        check(File.Exists(marker) && !File.Exists(identity) && File.GetLastWriteTimeUtc(marker) == legacyTime,
            "a refused reconfirmation preserves the original legacy marker");
        BridgeDeferredRemoval.Stop();

        BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
        BridgeDeletionIntent.CommitLedger(root, owner);
        File.Delete(prefab);
        BridgeDeletionIntent.ResetConfirmations();
        BridgeDeletionIntent.Verify(root, owner);
        BridgeDeletionIntent.Cleanup(root, owner);
        check(!Directory.Exists(directory) && !File.Exists(identity) && !BridgeDeletionIntent.Contains(root, owner),
            "an interrupted cleanup can resume and clears its digest only after payload removal");

        var record = BridgeDeletionIntent.Record(root, owner);
        foreach (bool mapOnly in new[] { false, true })
        {
            if (mapOnly) BridgeDeletionIntent.Accept(root, owner);
            Directory.CreateDirectory(Path.GetDirectoryName(prefab)!);
            if (!mapOnly)
            {
                File.WriteAllText(prefab, "original");
                File.WriteAllText(cid, "original-cid");
                BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
                BridgeDeletionIntent.CommitLedger(root, owner);
                File.Delete(prefab);
                File.Delete(marker);
            }
            File.WriteAllText(cid, "restored-cid");
            var older = File.GetLastWriteTimeUtc(record).AddDays(-1);
            Directory.SetCreationTimeUtc(directory, older);
            File.SetCreationTimeUtc(cid, older);
            File.SetLastWriteTimeUtc(cid, older);
            BridgeDeferredRemoval.Initialize();
            BridgeDeferredRemoval.MappingsReady();
            BridgeDeferredRemoval.DiscoverIncompleteCreations();
            BridgeDeferredRemoval.Resume();
            check(BridgeDeferredRemoval.Pending(owner) && !BridgeDeferredRemoval.CanEditMap(owner)
                && !File.Exists(marker), "CID-only restoration cannot be reclassified as abandoned creation");
            Reject(() => BridgeDeferredRemoval.Verify(owner), "unmarked restored CID blocks logical removal");
            Reject(() => BridgeDeletionIntent.Cleanup(root, owner), "the ledger alone cannot authorize a surviving CID");
            check(File.ReadAllText(cid) == "restored-cid" && File.Exists(record) && File.Exists(identity) == !mapOnly,
                "blocked CID cleanup preserves restored bytes and any earlier evidence");
            BridgeDeferredRemoval.Stop();
            var fresh = BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
            fresh!.Value.Cancel();
            Reject(() => BridgeDeletionIntent.Verify(root, owner), "cancelled renewal never grants consent to the restored CID");
            BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
            BridgeDeletionIntent.Cleanup(root, owner);
            check(!Directory.Exists(directory) && !File.Exists(record) && !File.Exists(identity),
                "explicit reconfirmation can resolve CID-only recovery");
        }

        BridgeDeletionIntent.Accept(root, owner);
        var committed = File.GetLastWriteTimeUtc(record);
        var later = committed.AddMinutes(1);
        Directory.CreateDirectory(directory);
        Directory.SetCreationTimeUtc(directory, later);
        Reject(() => BridgeDeletionIntent.Cleanup(root, owner), "a later directory cannot inherit map-only consent");
        Directory.SetCreationTimeUtc(directory, committed.AddDays(-1));
        var restoredMesh = Path.Combine(directory, "restored.Geometry");
        File.WriteAllText(restoredMesh, "new geometry");
        File.SetLastWriteTimeUtc(restoredMesh, later);
        Reject(() => BridgeDeletionIntent.Cleanup(root, owner), "newer unmarked payload cannot inherit earlier consent");
        check(File.ReadAllText(restoredMesh) == "new geometry" && File.Exists(record),
            "later restored geometry and ledger entry both survive refusal");
        BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
        BridgeDeletionIntent.Cleanup(root, owner);

        Directory.CreateDirectory(Path.GetDirectoryName(prefab)!);
        File.WriteAllText(prefab, "new confirmed bridge");
        BridgeDeletionIntent.Accept(root, owner, reconfirm: true);
        BridgeDeferredRemoval.Initialize();
        BridgeDeferredRemoval.Resume();
        check(BridgeDeferredRemoval.Excluded(owner) && !BridgeDeferredRemoval.Pending(owner)
            && !BridgeDeletionIntent.Owners(root).Any() && !BridgeDeletionIntent.Contains(root, owner),
            "loading and early preload cannot discover or expose a still-unexamined owner");
        Reject(() => BridgeDeletionIntent.Cleanup(root, owner), "initialization alone cannot authorize shutdown cleanup");
        var blocked = "b44444444-2222-3333-4444-555555555555";
        var blockedDir = Directory.CreateDirectory(Path.Combine(root, "ImportedData", blocked)).FullName;
        var blockedMarker = Path.Combine(blockedDir, BridgeDeletionIntent.Marker);
        File.WriteAllText(BridgeDeletionIntent.Record(root, blocked), "");
        BridgeFileAccess.BlockOwner(blocked);
        BridgeDeferredRemoval.MappingsReady();
        BridgeDeferredRemoval.DiscoverIncompleteCreations();
        BridgeDeferredRemoval.MarkFailedCreation(blocked);
        BridgeDeferredRemoval.Resume();
        check(BridgeDeferredRemoval.Excluded(blocked) && !BridgeDeferredRemoval.Pending(blocked)
            && !BridgeDeletionIntent.Owners(root).Contains(blocked) && !BridgeDeletionIntent.Contains(root, blocked)
            && !File.Exists(blockedMarker), "blocked owners stay out of incomplete-creation, ledger and shutdown discovery");
        BridgeFileAccess.ResetBlockedOwners();
        check(BridgeDeferredRemoval.IsSilent(owner) && BridgeDeferredRemoval.Pending(owner)
            && !BridgeDeferredRemoval.CanEditMap(owner), "restart schedules an unchanged confirmed owner without map permission");
        BridgeDeferredRemoval.Verify(owner);
        BridgeDeferredRemoval.Complete(owner, true);
        BridgeDeferredRemoval.Stop();
        BridgeDeletionIntent.Cleanup(root, owner);
        check(!File.Exists(identity) && !Directory.Exists(directory), "verified owner can finish physical cleanup after a normal restart");
    }
}
