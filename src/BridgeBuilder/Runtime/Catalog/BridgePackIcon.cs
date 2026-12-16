using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Prefabs;
using UnityEngine;
using BridgeBuilder.Settings;

namespace BridgeBuilder.Runtime;

internal static class BridgePackIcon
{
    private static string Root => Path.GetFullPath(BridgeFileAccess.Logical(
        Path.Combine(Application.persistentDataPath, "ImportedData")));

    private static string Canonical(string root) =>
        Path.Combine(root, BridgeAssetPack.PrefabName, BridgeAssetPack.PrefabName + ".Prefab");

    // Same-CID pack copies have one permitted filename and two directory layouts.
    private static string? SnapshotOwner(string path, string root, string cid)
    {
        var prefix = root + Path.DirectorySeparatorChar;
        if (!path.StartsWith(prefix, BridgeFileAccess.PathComparison)) return null;
        var parts = path.Substring(prefix.Length).Split(Path.DirectorySeparatorChar);
        if (!parts[parts.Length - 1].Equals(cid + ".Prefab", BridgeFileAccess.PathComparison)) return null;
        const string legacy = "_Dependencies";
        if (parts.Length == 3 && parts[1].Equals("Dependencies", BridgeFileAccess.PathComparison)
            && BridgeAssetInfo.IsPrefabName(parts[0])) return parts[0];
        if (parts.Length != 2 || !parts[0].EndsWith(legacy, BridgeFileAccess.PathComparison)) return null;
        var owner = parts[0].Substring(0, parts[0].Length - legacy.Length);
        return BridgeAssetInfo.IsPrefabName(owner) ? owner : null;
    }

    internal static bool IsLocal(AssetPackPrefab pack)
    {
        if (pack.asset == null || pack.isReadOnly || pack.asset.GetInstance<AssetPackPrefab>() != pack) return false;
        var cid = pack.asset.id.guid.ToString();
        if (!Guid.TryParseExact(cid, "N", out var parsed) || parsed == Guid.Empty) return false;
        var root = Root;
        var path = BridgeFileAccess.ImportedPath(Application.persistentDataPath, pack.asset.path);
        return (path.Equals(Canonical(root), BridgeFileAccess.PathComparison) || SnapshotOwner(path, root, cid) != null)
            && BridgeFileAccess.Exists(path);
    }

    internal static void RequireLocalWrite(AssetPackPrefab pack) => RequireLocalWrite(
        BridgeFileAccess.ImportedPath(Application.persistentDataPath, pack.asset.path), Root, pack.asset.id.guid.ToString());

    private static void RequireLocalWrite(string path, string root, string cid)
    {
        if (path.Equals(Canonical(root), BridgeFileAccess.PathComparison))
            BridgeFileAccess.RequirePackWrite(Application.persistentDataPath, BridgeAssetPack.PrefabName);
        else if (SnapshotOwner(path, root, cid) is { } owner)
            BridgeFileAccess.RequireOwnerWrite(Application.persistentDataPath, owner, new[] { path, path + ".cid" });
        else throw new BridgePathConflictException("Unowned pack asset: " + path);
    }

    internal static bool Persist(AssetPackPrefab pack, string icon, out string error, IEnumerable<string>? inspectionPaths = null, bool creating = false)
    {
        error = string.Empty;
        if (!IsLocal(pack))
        { error = "Pack has no writable asset: " + pack.asset?.path; return false; }
        var root = Root;
        var cid = pack.asset.id.guid.ToString();
        // Identical-CID snapshots must all receive the same icon, otherwise load order wins.
        var canonical = Canonical(root);
        var prefix = root + Path.DirectorySeparatorChar;
        var filename = cid + ".Prefab";
        var copies = (inspectionPaths ?? OwnerFiles(root, cid))
            .Where(path => string.Equals(Path.GetFileName(path), filename, BridgeFileAccess.PathComparison))
            .Select(path => Path.GetFullPath(BridgeFileAccess.Logical(path)))
            .Where(path => SnapshotOwner(path, root, cid) != null);
        var paths = copies.Concat(new[] { BridgeFileAccess.ImportedPath(Application.persistentDataPath, pack.asset.path), canonical }.Where(BridgeFileAccess.Exists))
            .Distinct(BridgeFileAccess.PathComparer).ToArray();
        if (paths.Length == 0) { error = "No local pack files found: " + pack.asset.path; return false; }

        var backup = Path.Combine(BridgeRecoveryLocation.Path, "PackIcon-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff"));
        var changes = new List<(string Path, byte[] Original, byte[] Updated)>();
        // Read and back up the entire change set before touching any active copy.
        foreach (var full in paths)
        {
            if (!string.Equals(BridgeFileAccess.ReadText(full + ".cid").Trim(), cid, StringComparison.OrdinalIgnoreCase))
            { error = "Pack CID differs from selected pack: " + full; return false; }
            var bytes = BridgeFileAccess.ReadBytes(full);
            using var reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, true));
            var text = reader.ReadToEnd();
            if (!TryReplace(text, icon, out var updated))
            { error = "Pack icon field or serialized pack identity is invalid: " + full; return false; }
            if (updated == text) continue;
            RequireLocalWrite(full, root, cid);
            var saved = Path.Combine(backup, full.Substring(prefix.Length));
            if (BridgeFileAccess.WithinAssetStorage(saved, Application.persistentDataPath))
            { error = "Pack backup aliases asset storage: " + saved; return false; }
            try
            {
                Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(saved)!));
                using var stream = new FileStream(BridgeFileAccess.Native(saved), FileMode.CreateNew, FileAccess.Write);
                stream.Write(bytes, 0, bytes.Length);
            }
            catch (UnauthorizedAccessException denied) when (!creating)
            { error = "Pack icon backup unavailable: " + denied.Message; return false; }
            changes.Add((full, bytes, new UTF8Encoding(false).GetBytes(updated)));
        }

        if (changes.Count == 0) return true;
        BridgeZipExport.InvalidateAll();
        int committed = 0;
        try
        {
            foreach (var change in changes)
            {
                Replace(change.Path, change.Updated);
                committed++;
            }
            return true;
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            while (committed > 0)
            {
                var change = changes[--committed];
                try { Replace(change.Path, change.Original); }
                catch (Exception rollback) { errors.Add(rollback); }
            }
            if (errors.Count == 1) throw;
            var denied = errors.OfType<UnauthorizedAccessException>().FirstOrDefault();
            if (denied != null)
                throw new BridgeRequiredFilePermissionException("restore pack icon", root, new AggregateException(errors));
            throw new AggregateException("Could not restore all pack copies. Originals in " + backup, errors);
        }
    }

    private static IEnumerable<string> OwnerFiles(string root, string cid)
    {
        var filename = cid + ".Prefab";
        foreach (var directory in Directory.GetDirectories(BridgeFileAccess.Native(root)))
        {
            var folder = BridgeFileAccess.Logical(directory);
            string path = BridgeAssetInfo.IsPrefabName(Path.GetFileName(folder))
                ? Path.Combine(folder, "Dependencies", filename) : Path.Combine(folder, filename);
            if (SnapshotOwner(path, root, cid) != null
                && BridgeFileAccess.Exists(path)) yield return path;
        }
    }

    private static void Replace(string path, byte[] bytes)
    {
        var temporary = BridgeFileAccess.Native(path + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(temporary, bytes);
            File.Replace(temporary, BridgeFileAccess.Native(path), null);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    internal static bool TryReplace(string text, string icon, out string updated)
    {
        updated = text;
        if (!icon.StartsWith("data:image/svg+xml;base64,", StringComparison.Ordinal)
            || !BridgeSerializedReferences.TryRead(text, out var document)
            || document.TypeName != "Game.Prefabs.AssetPackPrefab, Game"
            || document.Name != BridgeAssetPack.PrefabName
            || document.Component("Game.Prefabs.UIObject, Game") is not { } ui
            || !ui.Fields.TryGetValue("m_Icon", out var field)) return false;
        if (field.Text != icon)
            updated = text.Remove(field.Start, field.End - field.Start).Insert(field.Start, "\"" + icon + "\"");
        return true;
    }
}
