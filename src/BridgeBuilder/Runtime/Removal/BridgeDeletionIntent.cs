using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace BridgeBuilder.Runtime;

// Durable consent, independent of native registrations and process-local removal queues.
internal static class BridgeDeletionIntent
{
    internal const string Marker = ".bridgebuilderdeleted";
    internal static string Ledger(string root) => Path.Combine(root, "ModsData", "BridgeBuilder", "DeletionPending");
    internal static string Record(string root, string owner) => Path.Combine(Ledger(root), owner + ".pending");
    internal static string Identity(string root, string owner) => Path.Combine(Ledger(root), owner + ".identity.bin");

    // Preload and the terminal quit callback can both run without a completed
    // first self-check. Neither may follow a still-unexamined owner mapping.
    internal static bool AwaitingMappings { get; set; }
    internal static bool Unavailable(string owner) => AwaitingMappings || BridgeFileAccess.BlockedOwner(owner);

    private static void RequireAvailable(string owner)
    {
        if (Unavailable(owner))
            throw new BridgePathConflictException("Unconfirmed bridge owner mapping: " + owner);
    }

    internal static bool Contains(string root, string owner)
    {
        if (!BridgeAssetInfo.IsPrefabName(owner) || Unavailable(owner)) return false;
        // Even malformed intent is excluded, but cannot authorize map/file mutation.
        return BridgeFileAccess.Exists(Path.Combine(root, "ImportedData", owner, Marker))
            || BridgeFileAccess.Exists(Record(root, owner));
    }

    internal static IEnumerable<string> Owners(string root)
    {
        if (AwaitingMappings) return Array.Empty<string>();
        var owners = new HashSet<string>(StringComparer.Ordinal);
        foreach (var owner in BridgeOwnedDirectoryRemoval.Owners(root))
            if (Contains(root, owner)) owners.Add(owner);
        var ledger = Ledger(root);
        if (Directory.Exists(ledger))
        {
            foreach (var path in Directory.GetFileSystemEntries(ledger, "*.pending"))
            {
                var owner = Path.GetFileNameWithoutExtension(path);
                if (BridgeAssetInfo.IsPrefabName(owner) && !Unavailable(owner)) owners.Add(owner);
            }
        }
        return owners;
    }

    // A refresh receipt restores the original timestamp on cancellation. An older
    // record is never removed as a side effect of a rejected reconfirmation.
    internal readonly struct Receipt
    {
        private readonly string _logical, _physical, _owner;
        private readonly DateTime _created, _written;
        private readonly DateTime? _previous;
        private readonly IdentityChange? _identity;
        internal Receipt(string path, string owner, DateTime? previous = null, IdentityChange? identity = null)
        {
            _owner = owner;
            _identity = identity;
            _previous = previous;
            _logical = path;
            _physical = BridgeFileAccess.Physical(path);
            var native = BridgeFileAccess.Native(path);
            _created = File.GetCreationTimeUtc(native);
            _written = File.GetLastWriteTimeUtc(native);
        }

        internal void VerifyUnchanged()
        {
            RequireAvailable(_owner);
            VerifyRecord(_logical);
            var native = BridgeFileAccess.Native(_logical);
            if (!BridgeFileAccess.Physical(_logical).Equals(_physical, BridgeFileAccess.PathComparison)
                || File.GetCreationTimeUtc(native) != _created || File.GetLastWriteTimeUtc(native) != _written)
                throw new IOException("Deletion record changed during confirmation: " + _logical);
            _identity?.VerifyUnchanged();
        }

        internal void Cancel()
        {
            RequireAvailable(_owner);
            if (!BridgeFileAccess.Exists(_logical)) return;
            VerifyUnchanged();
            var native = BridgeFileAccess.Native(_logical);
            ClockSkew.Remove(_logical);
            _identity?.Undo();
            if (_previous.HasValue) File.SetLastWriteTimeUtc(native, _previous.Value);
            else File.Delete(native);
        }
    }

    // A digest is only a constraint on an existing marker. It cannot confirm
    // deletion by itself. Keep it outside the payload through partial cleanup.
    internal sealed class IdentityChange
    {
        private readonly string _path, _physical;
        private readonly byte[]? _before;
        private readonly byte[] _after;
        private readonly DateTime _created, _written;
        internal IdentityChange(string path, byte[]? before, byte[] after)
        {
            _path = path;
            _physical = BridgeFileAccess.Physical(path);
            _before = before;
            _after = after;
            var native = BridgeFileAccess.Native(path);
            _created = File.GetCreationTimeUtc(native);
            _written = File.GetLastWriteTimeUtc(native);
        }
        internal void VerifyUnchanged()
        {
            var native = BridgeFileAccess.Native(_path);
            if (File.GetCreationTimeUtc(native) != _created || File.GetLastWriteTimeUtc(native) != _written
                || !BridgeFileAccess.Physical(_path).Equals(_physical, BridgeFileAccess.PathComparison)
                || ReadIdentity(_path)?.SequenceEqual(_after) != true)
                throw new IOException("Deletion identity changed during confirmation: " + _path);
        }
        internal void Undo()
        {
            if (_before == null) File.Delete(BridgeFileAccess.Native(_path));
            else WriteIdentity(_path, _before, _after);
        }
    }

    private static byte[]? ReadIdentity(string path)
    {
        if (!BridgeFileAccess.Exists(path)) return null;
        var native = BridgeFileAccess.Native(path);
        if ((File.GetAttributes(native) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0
            || new FileInfo(native).Length != 100)
            throw new IOException("Invalid bridge deletion identity: " + path);
        var data = BridgeFileAccess.ReadBytes(path);
        if (data.Length != 100 || Encoding.ASCII.GetString(data, 0, 4) != "BBI1")
            throw new IOException("Unknown bridge deletion identity: " + path);
        return data;
    }

    private static void WriteIdentity(string path, byte[] data, byte[]? previous)
    {
        Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(path)!));
        var staged = BridgeFileAccess.Native(path + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                output.Write(data, 0, data.Length);
                output.Flush(flushToDisk: true);
            }
            if (previous == null) File.Move(staged, BridgeFileAccess.Native(path));
            else
            {
                if (ReadIdentity(path)?.SequenceEqual(previous) != true)
                    throw new IOException("Bridge deletion identity changed before replacement: " + path);
                File.Replace(staged, BridgeFileAccess.Native(path), null);
            }
        }
        finally { if (File.Exists(staged)) File.Delete(staged); }
    }

    internal static bool IsPrefabEvidence(string path) =>
        path.EndsWith(".Prefab", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".Prefab.cid", StringComparison.OrdinalIgnoreCase);

    // A partially migrated bridge can already own Geometry and Locales in its
    // current folder while the Prefabs still live in UUID-bearing legacy entries.
    // Probe only those siblings, without following any link inside an entry.
    internal static bool HasLegacyPrefab(string root, string owner)
    {
        var imported = Path.Combine(root, "ImportedData");
        var pending = new Stack<string>();
        foreach (var folder in new[] { imported, Path.Combine(root, "BridgeBuilder"),
            Path.Combine(root, "StreamingData~", "VT") })
        {
            if (!BridgeFileAccess.Exists(folder)) continue;
            foreach (string entry in Directory.EnumerateFileSystemEntries(BridgeFileAccess.Native(folder)))
            {
                var name = Path.GetFileName(entry);
                if (!BridgeAssetInfo.MatchesOwner(name, owner)
                    || (folder == imported && name.Equals(owner, BridgeFileAccess.PathComparison))) continue;
                pending.Push(entry);
            }
            while (pending.Count != 0)
            {
                var path = pending.Pop();
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new BridgePathConflictException("Unconfirmed legacy bridge mapping: " + path);
                if ((attributes & FileAttributes.Directory) != 0)
                {
                    foreach (var child in Directory.EnumerateFileSystemEntries(path)) pending.Push(child);
                }
                else if (IsPrefabEvidence(path)) return true;
            }
        }
        return false;
    }

    // An interrupted restore can supply either half of a root pair first.
    // The current carried-deck filenames are Lower/Upper after UUID removal.
    private static IEnumerable<(string? Payload, string? Sidecar)> LocalRoots(string directory, string owner)
    {
        var pairs = new SortedDictionary<string, (string? Payload, string? Sidecar)>(BridgeFileAccess.PathComparer);
        foreach (var path in BridgeFileAccess.EnumerateFiles(directory))
        {
            if (!IsPrefabEvidence(path) || BridgeAssetInfo.IsDependencyPath(path, owner)) continue;
            bool sidecar = path.EndsWith(".cid", StringComparison.OrdinalIgnoreCase);
            var payload = sidecar ? path.Substring(0, path.Length - 4) : path;
            var name = Path.GetFileNameWithoutExtension(payload);
            if (!name.Equals("Bridge", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("Lower", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("Upper", StringComparison.OrdinalIgnoreCase)
                && !BridgeAssetInfo.MatchesOwner(name, owner)) continue;
            pairs.TryGetValue(payload, out var pair);
            if (sidecar) pair.Sidecar = path; else pair.Payload = path;
            pairs[payload] = pair;
        }
        return pairs.Values;
    }

    internal static bool HasRestoredRoot(string root, string owner, string directory, string? partialRoot) =>
        LocalRoots(directory, owner).Any(pair => partialRoot == null
            || !string.Equals(pair.Payload, partialRoot, BridgeFileAccess.PathComparison))
        || HasLegacyPrefab(root, owner);

    private static string LegacyScope(string root, string owner, string directory, string[] evidence,
        bool interruptedWithRoot = false)
    {
        if (evidence[3].Length != 0) return ""; // Ordinary root has its own signature.
        string scope = HasLegacyPrefab(root, owner) ? "\nconfirmed-legacy-sibling" : "";
        // Recovery can also put the old root back under the UUID directory
        // before its filename and location have been normalized. Confirmation
        // for the sibling alone cannot authorize deleting that restored file.
        var originalCid = Path.Combine(directory, "Prefabs", "Bridge.Prefab.cid");
        foreach (var pair in LocalRoots(directory, owner))
        {
            // A previously confirmed full root may already have been unlinked.
            // Its original CID remains separately bound by the third digest.
            bool canonical = string.Equals(pair.Sidecar, originalCid, BridgeFileAccess.PathComparison);
            if (interruptedWithRoot && canonical) continue;
            scope += "\nconfirmed-legacy-root\n" + (pair.Payload == null ? "" : Signature(pair.Payload))
                + "\n" + (canonical ? evidence[4] : pair.Sidecar == null ? "" : Signature(pair.Sidecar));
        }
        return scope;
    }

    // Bind the original physical directory and marker, root prefab and CID
    // separately. A copy over an existing file can preserve its creation time
    // and move its write time backwards, even when all contents have changed.
    private static byte[] Fingerprint(string[] evidence, string legacyScope)
    {
        using var sha = SHA256.Create();
        byte[] Hash(string text) => sha.ComputeHash(Encoding.UTF8.GetBytes(text));
        // An old automatic marker (even one with an orphan CID) must not
        // authorize cleanup of the standard half of a live legacy bridge.
        var binding = string.Join("\n", evidence.Take(3)) + legacyScope;
        return Encoding.ASCII.GetBytes("BBI1").Concat(Hash(binding))
            .Concat(Hash(evidence[3])).Concat(Hash(evidence[4])).ToArray();
    }

    private static bool SameIdentity(byte[]? prior, string[] evidence, bool interrupted, string legacyScope)
    {
        if (prior == null) return legacyScope.Length == 0 && evidence[3].Length == 0 && evidence[4].Length == 0;
        var current = Fingerprint(evidence, legacyScope);
        // An interrupted recursive deletion may already have removed one of
        // the files. Never waive a comparison on a surviving or restored file.
        if (interrupted)
        {
            if (evidence[3].Length == 0) Array.Copy(prior, 36, current, 36, 32);
            if (evidence[4].Length == 0) Array.Copy(prior, 68, current, 68, 32);
        }
        return prior.SequenceEqual(current);
    }

    internal static Receipt? Accept(string root, string owner, bool reconfirm = false, bool requireMissingRoot = false)
    {
        string directory = BridgeRemovalFiles.Match(root, owner);
        RequireAvailable(owner);
        BridgeFileAccess.RequireLedgerLocation(root, Ledger(root));
        if (BridgeFileAccess.Exists(Record(root, owner))) VerifyRecord(Record(root, owner));
        if (BridgeFileAccess.Exists(directory))
        {
            if (!Directory.Exists(BridgeFileAccess.Native(directory)))
                throw new IOException("Invalid bridge owner directory: " + owner);
            BridgeRemovalFiles.RequireExclusive(root, directory, owner);
            var marker = Path.Combine(directory, Marker);
            var identity = Identity(root, owner);
            var prior = ReadIdentity(identity);
            var receipt = CreateRecord(marker, owner);
            // Re-affirm only the current, verified zero-byte marker, and only from
            // an explicit confirmation. Automatic discovery never advances consent.
            try
            {
                if (!receipt.HasValue && !reconfirm) return null;
                var evidence = Evidence(directory, marker);
                // Discovery saw no canonical pair. Never let a restoration
                // between enumeration and this write acquire automatic consent.
                if (requireMissingRoot && (evidence[3].Length != 0 || evidence[4].Length != 0))
                    throw new InvalidDataException("Bridge root restored before retirement: " + owner);
                // Only a player confirmation can authorize this narrower scope.
                string legacyScope = reconfirm ? LegacyScope(root, owner, directory, evidence) : "";
                DateTime? previous = null;
                if (!receipt.HasValue)
                {
                    if (SameIdentity(prior, evidence, interrupted: false, legacyScope) &&
                        (ClockSkew.TryGetValue(marker, out var current)
                            ? current.SequenceEqual(evidence) : !Restored(directory, marker))) return null;
                    var native = BridgeFileAccess.Native(marker);
                    previous = File.GetLastWriteTimeUtc(native);
                    VerifyRecord(marker);
                    File.SetLastWriteTimeUtc(native, DateTime.UtcNow);
                    receipt = new Receipt(marker, owner, previous);
                    evidence = Evidence(directory, marker);
                }
                VerifyRecord(marker);
                if (legacyScope.Length != 0 || prior != null || evidence[3].Length != 0 || evidence[4].Length != 0)
                {
                    var fingerprint = Fingerprint(evidence, legacyScope);
                    WriteIdentity(identity, fingerprint, prior);
                    var change = new IdentityChange(identity, prior, fingerprint);
                    receipt = new Receipt(marker, owner, previous, change);
                    change.VerifyUnchanged();
                }
                if (reconfirm && Restored(directory, marker)) ClockSkew[marker] = evidence;
                else ClockSkew.Remove(marker);
                return receipt;
            }
            catch
            {
                receipt?.Cancel();
                throw;
            }
        }
        if (requireMissingRoot) throw new DirectoryNotFoundException("Incomplete bridge directory disappeared: " + owner);
        return CommitLedger(root, owner); // Map-only intent must not manufacture a bridge folder.
    }

    internal static void Verify(string root, string owner)
    {
        var directory = BridgeRemovalFiles.Match(root, owner);
        RequireAvailable(owner);
        BridgeFileAccess.RequireLedgerLocation(root, Ledger(root));
        var marker = Path.Combine(directory, Marker);
        var record = Record(root, owner);
        bool marked = BridgeFileAccess.Exists(marker);
        bool recorded = BridgeFileAccess.Exists(record);
        if (!marked && !recorded) throw new IOException("No valid durable bridge deletion intent: " + owner);
        if (marked) VerifyRecord(marker);
        if (recorded) VerifyRecord(record);
        var identity = ReadIdentity(Identity(root, owner));
        if (!BridgeFileAccess.Exists(directory)) return;
        if (!Directory.Exists(BridgeFileAccess.Native(directory)))
            throw new IOException("Invalid bridge owner directory: " + owner);
        BridgeRemovalFiles.RequireExclusive(root, directory, owner);
        if (marked)
        {
            var evidence = Evidence(directory, marker);
            bool interruptedWithRoot = recorded && identity != null && evidence[3].Length == 0 &&
                !identity.Skip(36).Take(32).SequenceEqual(EmptyRootHash);
            if (!SameIdentity(identity, evidence, recorded,
                    LegacyScope(root, owner, directory, evidence, interruptedWithRoot))
                || (ClockSkew.TryGetValue(marker, out var current)
                    ? !current.SequenceEqual(evidence) : Restored(directory, marker)))
                throw new IOException("Bridge owner changed after deletion was confirmed: " + owner);
            return;
        }
        // With the marker gone, even a valid BBI1 cannot bind the directory.
        // Only older residual files can belong to an interrupted cleanup. An
        // unpaired CID can be the first file restored from a bridge backup.
        var committed = File.GetLastWriteTimeUtc(BridgeFileAccess.Native(record));
        if (Directory.GetCreationTimeUtc(BridgeFileAccess.Native(directory)) > committed
            || HasLegacyPrefab(root, owner)
            || BridgeFileAccess.EnumerateFiles(directory).Any(path => IsPrefabEvidence(path) || Newer(path, committed)))
            throw new IOException("Unmarked bridge files conflict with an earlier deletion record: " + owner);
    }

    private static readonly byte[] EmptyRootHash = EmptySignature();
    private static byte[] EmptySignature()
    {
        using var sha = SHA256.Create();
        return sha.ComputeHash(Array.Empty<byte>());
    }

    private static bool Restored(string directory, string marker)
    {
        var confirmed = File.GetLastWriteTimeUtc(BridgeFileAccess.Native(marker));
        var prefab = Path.Combine(directory, "Prefabs", "Bridge.Prefab");
        return Directory.GetCreationTimeUtc(BridgeFileAccess.Native(directory)) > confirmed
            || Newer(prefab, confirmed) || Newer(prefab + ".cid", confirmed);
    }

    // A restored file can be future-dated. Never set a future permission horizon.
    // Authorize only these exact files for this session and fail closed after restart.
    private static readonly Dictionary<string, string[]> ClockSkew = new(BridgeFileAccess.PathComparer);
    internal static void ResetConfirmations() => ClockSkew.Clear();
    private static string Signature(string path)
    {
        if (!BridgeFileAccess.Exists(path)) return "";
        var native = BridgeFileAccess.Native(path);
        using var input = BridgeFileAccess.OpenRead(path);
        using var sha = SHA256.Create();
        return BridgeFileAccess.Physical(path) + "|" + File.GetCreationTimeUtc(native).Ticks + "|"
            + File.GetLastWriteTimeUtc(native).Ticks + "|" + Convert.ToBase64String(sha.ComputeHash(input));
    }
    private static string[] Evidence(string directory, string marker)
    {
        var prefab = Path.Combine(directory, "Prefabs", "Bridge.Prefab");
        return new[] { BridgeFileAccess.Physical(directory), Directory.GetCreationTimeUtc(BridgeFileAccess.Native(directory)).Ticks.ToString(),
            Signature(marker), Signature(prefab), Signature(prefab + ".cid") };
    }

    private static bool Newer(string path, DateTime confirmed)
    {
        if (!BridgeFileAccess.Exists(path)) return false;
        var native = BridgeFileAccess.Native(path);
        return File.GetCreationTimeUtc(native) > confirmed || File.GetLastWriteTimeUtc(native) > confirmed;
    }

    internal static Receipt? CommitLedger(string root, string owner)
    {
        BridgeRemovalFiles.Match(root, owner);
        RequireAvailable(owner);
        string ledger = Ledger(root);
        BridgeFileAccess.RequireLedgerLocation(root, ledger);
        Directory.CreateDirectory(BridgeFileAccess.Native(ledger));
        return CreateRecord(Record(root, owner), owner);
    }

    // Only the verified normal-shutdown caller may invoke this primitive. Tests use isolated roots.
    internal static void Cleanup(string root,string owner)
    {
        Verify(root,owner);
        string directory = BridgeRemovalFiles.Match(root,owner);
        CommitLedger(root,owner); // Survives deletion of the in-directory marker.
        Verify(root, owner);
        var identity = Identity(root, owner);
        var prior = ReadIdentity(identity);
        BridgeRemovalFiles.Clear(root,owner);
        if(BridgeFileAccess.Exists(directory)) throw new IOException("Bridge directory remains: "+owner);
        ClockSkew.Remove(Path.Combine(directory, Marker));
        if (prior != null)
        {
            if (ReadIdentity(identity)?.SequenceEqual(prior) != true)
                throw new IOException("Deletion identity changed during cleanup: " + owner);
            File.Delete(BridgeFileAccess.Native(identity));
        }
        File.Delete(BridgeFileAccess.Native(Record(root,owner)));
        if(BridgeFileAccess.Exists(Record(root,owner))) throw new IOException("Cleanup record remains: "+owner);
    }

    private static Receipt? CreateRecord(string path, string owner)
    {
        if (BridgeFileAccess.Exists(path)) { VerifyRecord(path); return null; }
        bool created = false;
        try
        {
            using (var file = new FileStream(BridgeFileAccess.Native(path), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.WriteThrough))
            {
                created = true;
                file.Flush(flushToDisk: true);
            }
            VerifyRecord(path);
            return new Receipt(path, owner);
        }
        catch
        {
            if (created) File.Delete(BridgeFileAccess.Native(path));
            throw;
        }
    }

    private static void VerifyRecord(string path)
    {
        path = BridgeFileAccess.Native(path);
        if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0
            || new FileInfo(path).Length != 0)
            throw new IOException("Invalid bridge deletion intent record: " + path);
    }
}
