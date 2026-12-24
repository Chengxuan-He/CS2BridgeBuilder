using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace BridgeBuilder.Runtime;

// Start from UUID-owned bridges and follow serialized CID edges to local legacy sections.
// Never infer legacy ownership from a section name or mutate live prefab instances.
internal static class BridgeLegacyNames
{
    private sealed class Asset
    {
        internal string Path = "", Cid = "", Name = "", Text = "", Type = "";
        internal byte[] Bytes = Array.Empty<byte>();
    }

    internal static bool Run(string gameRoot, IEnumerable<string> owners, string backup,
        out HashSet<string> changed, out string error, Func<string, string> prefabPath,
        IEnumerable<string>? roots = null, Func<string, string?>? exactPath = null, ISet<string>? paths = null,
        Action? unconfirmed = null)
    {
        changed = new(StringComparer.Ordinal);
        error = "";
        var originals = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var edits = new BridgeAssetEdits();
        try
        {
            var selected = owners.Distinct().ToArray();
            if (selected.Length == 0) return true;
            var imported = Path.Combine(gameRoot, "ImportedData");
            var geometry = Path.Combine(gameRoot, "BridgeBuilder");
            var files = (roots ?? BridgeFileAccess.EnumerateFiles(imported).Concat(BridgeFileAccess.EnumerateFiles(geometry)))
                .Where(p => p.EndsWith(".Prefab", StringComparison.OrdinalIgnoreCase)
                    || p.EndsWith(".Geometry", StringComparison.OrdinalIgnoreCase)).ToArray();
            // A modern bridge can use ordinary external sections with no bridge UUID
            // in their names. Stop at its own exact snapshots before a global lookup
            // can substitute the original or a different owner's same-CID copy.
            var current = selected.Where(owner => files.Any(path =>
                Path.GetFullPath(BridgeFileAccess.Logical(path)).Equals(
                    Path.GetFullPath(Path.Combine(imported, owner, "Prefabs", "Bridge.Prefab")),
                    BridgeFileAccess.PathComparison))).ToHashSet(StringComparer.Ordinal);
            bool Snapshot(string owner, string cid)
            {
                if (!current.Contains(owner)) return false;
                var stem = Path.Combine(BridgeDependencyCopies.Folder(gameRoot, owner), cid);
                return BridgeFileAccess.Exists(stem + ".Prefab") || BridgeFileAccess.Exists(stem + ".Geometry");
            }
            var assets = new List<Asset>();
            var pendingFiles = new Queue<string>(files);
            var readPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (pendingFiles.Count != 0)
            {
                string path = pendingFiles.Dequeue();
                if (!readPaths.Add(path) || !BridgeFileAccess.Exists(path)) continue;
                if (!BridgeFileAccess.Exists(path + ".cid")) continue;
                var cid = BridgeFileAccess.ReadText(path + ".cid").Trim();
                if (!Regex.IsMatch(cid, @"\A[a-fA-F0-9]{32}\z")) continue;
                var asset = new Asset { Path = path, Cid = cid };
                if (path.EndsWith(".Prefab", StringComparison.OrdinalIgnoreCase))
                {
                    asset.Text = BridgeFileAccess.ReadText(path);
                    asset.Bytes = Encoding.UTF8.GetBytes(asset.Text);
                    if (BridgeSerializedReferences.TryRead(asset.Text, out var doc))
                    { asset.Name = doc.Name; asset.Type = doc.TypeName; }
                }
                assets.Add(asset);
                if (exactPath != null && asset.Text.Length != 0)
                    foreach (string reference in BridgeDependencyCopies.References(asset.Bytes))
                    {
                        if (selected.Length == 1 && Snapshot(selected[0], reference)) continue;
                        string? target = exactPath(reference);
                        if (target == null || (!target.EndsWith(".Prefab", StringComparison.OrdinalIgnoreCase)
                            && !target.EndsWith(".Geometry", StringComparison.OrdinalIgnoreCase))) continue;
                        string full = Path.GetFullPath(target);
                        if (!full.StartsWith(Path.GetFullPath(imported) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                            && !full.StartsWith(Path.GetFullPath(geometry) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                        pendingFiles.Enqueue(full);
                    }
            }
            var writes = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var retire = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var owner in selected)
            {
                var byCid = assets
                    .GroupBy(a => a.Cid, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
                if (!BridgeAssetInfo.IsPrefabName(owner)) continue;
                var owned = assets.Where(a => BridgeAssetInfo.MatchesOwner(a.Path, owner)
                    && !BridgeAssetInfo.IsDependencyPath(a.Path, owner)).ToArray();
                var reachable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var pending = new Stack<string>(owned.Where(a => a.Name == owner
                    && !BridgeInspectionPaths.IsDependencyPath(a.Path, owner)).Select(a => a.Cid));
                while (pending.Count != 0)
                {
                    var cid = pending.Pop();
                    if (!byCid.TryGetValue(cid, out var asset) || Snapshot(owner, cid) || !reachable.Add(cid)) continue;
                    if (asset.Text.Length != 0)
                        foreach (var reference in BridgeDependencyCopies.References(asset.Bytes)) pending.Push(reference);
                }
                // Section -> subsection/piece -> render/LOD -> geometry. Material and road
                // dependencies are boundaries, regardless of their names.
                var components = new Dictionary<string, Asset>(StringComparer.OrdinalIgnoreCase);
                var geometryNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                pending = new Stack<string>(reachable);
                var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                while (pending.Count != 0)
                {
                    var cid = pending.Pop();
                    if (!visited.Add(cid) || !byCid.TryGetValue(cid, out var part) || Snapshot(owner, cid)) continue;
                    if (part.Type != "Game.Prefabs.NetSectionPrefab, Game"
                        && part.Type != "Game.Prefabs.NetPiecePrefab, Game"
                        && part.Type != "Game.Prefabs.RenderPrefab, Game"
                        && !part.Path.EndsWith(".Geometry", StringComparison.OrdinalIgnoreCase)) continue;
                    var partName = part.Name.Length == 0 ? Path.GetFileNameWithoutExtension(part.Path) : part.Name;
                    var ownedGeometry = part.Path.EndsWith(".Geometry", StringComparison.OrdinalIgnoreCase)
                        && BridgeAssetInfo.MatchesOwner(part.Path, owner)
                        && !BridgeInspectionPaths.IsDependencyPath(part.Path, owner);
                    // UUID-named external components are ordinary snapshots, not pre-UUID rename candidates.
                    if (!ownedGeometry && !BridgeAssetInfo.TryFileOwner(partName, out _)) components.Add(cid, part);
                    foreach (var child in BridgeDependencyCopies.References(part.Bytes))
                    {
                        pending.Push(child);
                        if (byCid.TryGetValue(child, out var target) && target.Path.EndsWith(".Geometry", StringComparison.OrdinalIgnoreCase))
                            geometryNames[child] = part.Name + " Geometry";
                    }
                }
                var legacy = components.Values.ToArray();
                if (legacy.Length == 0) continue;
                var mapping = legacy.ToDictionary(a => a.Cid, a => NewCid(owner, a.Cid), StringComparer.OrdinalIgnoreCase);
                var targets = new List<string>();
                foreach (var asset in legacy)
                {
                    var oldName = asset.Name.Length == 0 ? Path.GetFileNameWithoutExtension(asset.Path) : asset.Name;
                    if (asset.Name.Length == 0 && oldName.Equals(asset.Cid, StringComparison.OrdinalIgnoreCase))
                        oldName = geometryNames[asset.Cid];
                    var nameParts = oldName.Split(' ');
                    nameParts[0] += "-" + owner;
                    var name = string.Join(" ", nameParts);
                    var extension = Path.GetExtension(asset.Path);
                    var path = extension.Equals(".Prefab", StringComparison.OrdinalIgnoreCase)
                        ? Path.Combine(gameRoot, prefabPath(name))
                        : Path.Combine(gameRoot, BridgeAssetInfo.OwnedDirectory(owner, "Geometry"),
                            BridgeAssetInfo.FileStem(name, owner) + extension);
                    var bytes = asset.Text.Length == 0 ? BridgeFileAccess.ReadBytes(asset.Path) : asset.Bytes;
                    if (asset.Text.Length != 0)
                    {
                        if (!BridgeSerializedReferences.TryRead(asset.Text, out var doc))
                        { error = "Cannot read legacy prefab: " + asset.Path; return false; }
                        bytes = Encoding.UTF8.GetBytes(Repoint(doc.WithName(name), mapping));
                    }
                    targets.Add(path);
                    targets.Add(path + ".cid");
                    writes.Add(path, bytes);
                    writes.Add(path + ".cid", Encoding.UTF8.GetBytes(mapping[asset.Cid]));
                    destinations.Add(path);
                    destinations.Add(path + ".cid");
                    foreach (var duplicate in assets.Where(a => a.Cid.Equals(asset.Cid, StringComparison.OrdinalIgnoreCase)))
                        if (!BridgeAssetInfo.IsOtherBridgeAsset(duplicate.Path, owner, imported)
                            && (exactPath == null || BridgeAssetInfo.MatchesOwner(duplicate.Path, owner)))
                            retire.Add(duplicate.Path);
                }
                foreach (var asset in owned.Where(a => a.Text.Length != 0 && !mapping.ContainsKey(a.Cid)))
                {
                    var text = Repoint(asset.Text, mapping);
                    if (text != asset.Text)
                    {
                        targets.Add(asset.Path);
                        writes[asset.Path] = Encoding.UTF8.GetBytes(text);
                    }
                }
                BridgeFileAccess.RequireOwnerWrite(gameRoot, owner, targets);
                changed.Add(owner);
            }
            if (changed.Count == 0) return true;
            // Keep shared old components until ALL local prefab consumers have stopped referring to them.
            var oldCids = assets.Where(a => retire.Contains(a.Path)).Select(a => a.Cid).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var asset in assets.Where(a => a.Text.Length != 0 && !retire.Contains(a.Path)))
                foreach (var cid in BridgeDependencyCopies.References(writes.TryGetValue(asset.Path, out var bytes) ? bytes : asset.Bytes))
                    if (oldCids.Contains(cid)) keep.Add(cid);
            // Propagate retained references through the old graph as well.
            var retained = new Stack<string>(keep);
            while (retained.Count != 0)
            {
                var retainedCid = retained.Pop();
                var asset = assets.FirstOrDefault(a => a.Cid.Equals(retainedCid, StringComparison.OrdinalIgnoreCase));
                if (asset == null) continue;
                foreach (var cid in BridgeDependencyCopies.References(asset.Bytes))
                    if (oldCids.Contains(cid) && keep.Add(cid)) retained.Push(cid);
            }
            retire.RemoveWhere(path => assets.Any(a => a.Path == path && keep.Contains(a.Cid)));
            var retiredFiles = retire.SelectMany(p => new[] { p, p + ".cid" }).ToArray();
            var backupRoot = Path.GetFullPath(Path.Combine(backup, "LegacyNames"));
            if (BridgeFileAccess.WithinAssetStorage(backupRoot, gameRoot))
            { unconfirmed?.Invoke(); changed.Clear(); error = "Legacy migration backup must be outside game data"; return false; }
            // Save all originals before any replacement. New copies may not overwrite unrelated assets.
            foreach (var path in writes.Keys.Concat(retiredFiles).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!BridgeFileAccess.Exists(path)) continue;
                var bytes = BridgeFileAccess.ReadBytes(path);
                if (destinations.Contains(path))
                { error = "Legacy migration destination exists: " + path; return false; }
                originals[path] = bytes;
                var relative = path.Substring(Path.GetFullPath(gameRoot).TrimEnd(Path.DirectorySeparatorChar).Length + 1);
                var saved = Path.Combine(backupRoot, relative);
                if (BridgeFileAccess.WithinAssetStorage(saved, gameRoot)) throw new BridgePathConflictException("Backup aliases asset storage: " + saved);
                Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(saved)!));
                using var stream = new FileStream(BridgeFileAccess.Native(saved), FileMode.CreateNew, FileAccess.Write);
                stream.Write(bytes, 0, bytes.Length);
            }
            foreach (var pair in writes)
            {
                Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(pair.Key)!));
                if (originals.TryGetValue(pair.Key, out var original))
                {
                    edits.Protect(pair.Key, original);
                    BridgeAssetEdits.Replace(pair.Key, pair.Value);
                }
                else
                {
                    var target = BridgeFileAccess.Native(pair.Key);
                    using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    edits.OnRollback(() => File.Delete(target));
                    output.Write(pair.Value, 0, pair.Value.Length);
                }
            }
            foreach (var path in retiredFiles)
            {
                if (!originals.TryGetValue(path, out var original)) continue;
                File.Delete(BridgeFileAccess.Native(path));
                edits.Protect(path, original);
                edits.OnRollback(() => Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(path)!)));
            }
            foreach (var directory in retire.Select(Path.GetDirectoryName).Distinct())
                if (directory != null && directory != imported && directory != geometry
                    && !Directory.EnumerateFileSystemEntries(BridgeFileAccess.Native(directory)).Any())
                    Directory.Delete(BridgeFileAccess.Native(directory));
            if (paths != null)
            {
                foreach (string path in retiredFiles) paths.Remove(path);
                foreach (string path in writes.Keys) paths.Add(path);
            }
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            changed.Clear();
            try { edits.Rollback(exception); }
            catch (AggregateException rollback) { error = rollback.ToString(); }
            if (exception is UnauthorizedAccessException) throw;
            unconfirmed?.Invoke();
            return false;
        }
    }

    private static string Repoint(string text, Dictionary<string, string> mapping) =>
        Regex.Replace(text, @"CID:([a-fA-F0-9]{32})(?![a-fA-F0-9])", match =>
            mapping.TryGetValue(match.Groups[1].Value, out var cid) ? "CID:" + cid : match.Value);
    private static string NewCid(string owner, string oldCid)
    {
        using var hash = SHA256.Create();
        return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(owner + ":legacy:" + oldCid.ToLowerInvariant())))
            .Replace("-", "").Substring(0, 32).ToLowerInvariant();
    }
}
