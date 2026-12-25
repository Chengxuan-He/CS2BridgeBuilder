using System;
using System.IO;
using System.Linq;
using System.Text;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// Published 26.12.24 roots carry the selected prototype's URI. The URI is
// evidence only when the source resolver can prove the matching selection.
internal static class BridgeLegacyIconMigration
{
    internal static bool Run(string owner, PrefabSystem system, string backup,
        BridgeInspectionAssets.Entry[] assets, string[] owners, out bool protect)
    {
        protect = false;
        if (!BridgeAssetInfo.IsPrefabName(owner)) return false;
        var roots = assets.Where(a => a.Owner == owner && a.Prefab is NetGeometryPrefab p && p.name == owner
            && !BridgeInspectionPaths.IsDependencyPath(a.Path, owner)).ToArray();
        if (roots.Length != 1) return false;
        var entry = roots[0];
        var root = (NetGeometryPrefab)entry.Prefab!;
        var ui = root.GetComponent<UIObject>();
        if (ui == null || root.asset == null || root.asset != entry.Asset ||
            !Guid.TryParse(entry.Cid, out var cid) || cid == Guid.Empty ||
            !string.Equals(root.asset.id.guid.ToString(), entry.Cid, StringComparison.OrdinalIgnoreCase)) return false;

        // No released bridge SVG revision marker exists. A data URI, even
        // one with the same size and palette, may be a player's own artwork.
        var live = ui.m_Icon;
        if (live?.StartsWith("data:", StringComparison.OrdinalIgnoreCase) == true) return false;
        var game = Application.persistentDataPath;
        var relative = Path.Combine(BridgeAssetInfo.OwnedDirectory(owner, "Prefabs"), "Bridge.Prefab");
        var path = Path.Combine(game, relative);
        var bytes = BridgeFileAccess.ReadBytes(path);
        var utf8 = new UTF8Encoding(false, true);
        var text = utf8.GetString(bytes);
        var bom = text.StartsWith("\uFEFF", StringComparison.Ordinal) ? "\uFEFF" : "";
        text = text.Substring(bom.Length);
        if (!BridgeSerializedReferences.TryRead(text, out var document) || document.Name != owner ||
            document.Component(BridgeAssetMetadata.NativeType) is not { } component ||
            !component.Fields.TryGetValue("name", out var name) ||
            !BridgeAssetMetadata.Decode(name.Text, out var metadata) || metadata.PrefabName != owner ||
            metadata.Pending || string.IsNullOrWhiteSpace(metadata.UpperDeckId) || string.IsNullOrWhiteSpace(metadata.StyleId) ||
            !component.Fields.TryGetValue("m_Icon", out var field) || text[field.Start] != '"' ||
            string.IsNullOrWhiteSpace(field.Text) || field.Text.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return false;
        // Portable conversion may just have repaired a missing manager-only
        // icon on disk, while leaving its original registered instance live.
        if (live != field.Text && !BridgePresentationIcons.Unavailable(live)) return false;
        var icon = BridgeLegacyIconSource.Generate(system, root, metadata, field.Text, assets, owners);
        if (icon == null) return false;
        // The next cold inspection must still be able to index the saved root.
        if ((long)text.Length - (field.End - field.Start) + icon.Length + 2 > BridgeSerializedReferences.MaxCharacters)
            throw new IOException("Bridge root would exceed the serialized inspection limit: " + owner);
        var updated = text.Remove(field.Start, field.End - field.Start).Insert(field.Start, "\"" + icon + "\"");
        var replacement = utf8.GetBytes(bom + updated);

        BridgeFileAccess.RequireOwnerWrite(game, owner, new[] { path, path + ".cid" });
        using var pin = BridgeAssetMetadata.PinRootCid(path, entry.Cid);
        var saved = Path.Combine(backup, "Icons", relative);
        if (BridgeFileAccess.WithinAssetStorage(saved, game))
            throw new BridgePathConflictException("Icon backup aliases asset storage: " + saved);
        Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(saved)!));
        WriteNew(saved, bytes);
        WriteNew(saved + ".cid", BridgeFileAccess.ReadBytes(path + ".cid"));
        if (ui.m_Icon != live) throw new IOException("Bridge icon changed during inspection: " + owner);
        Replace(path, bytes, replacement, owner);
        protect = true;
        try
        {
            if (!BridgeFileAccess.ReadBytes(path).SequenceEqual(replacement))
                throw new IOException("Bridge icon verification failed: " + owner);
            BridgeLegacyIconCache.Publish(system, root, owner, icon);
        }
        catch
        {
            // A concurrent disk edit can block restoration. Still restore
            // our live change, never a third party's newer presentation.
            try { Replace(path, replacement, bytes); }
            finally
            {
                if (ui.m_Icon == icon) BridgeLegacyIconCache.Publish(system, root, owner, live!);
            }
            protect = false;
            throw;
        }
        protect = false;
        return true;
    }

    private static void WriteNew(string path, byte[] bytes)
    {
        using var output = new FileStream(BridgeFileAccess.Native(path), FileMode.CreateNew, FileAccess.Write);
        output.Write(bytes, 0, bytes.Length);
        output.Flush(true);
    }

    private static void Replace(string path, byte[] expected, byte[] updated, string? invalidate = null)
    {
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        bool created = false;
        try
        {
            using (var output = new FileStream(BridgeFileAccess.Native(tmp), FileMode.CreateNew, FileAccess.Write))
            {
                created = true;
                output.Write(updated, 0, updated.Length);
                output.Flush(true);
            }
            if (!BridgeFileAccess.ReadBytes(path).SequenceEqual(expected))
                throw new IOException("Bridge root changed during icon migration: " + path);
            if (invalidate != null) BridgeZipExport.Invalidate(invalidate);
            File.Replace(BridgeFileAccess.Native(tmp), BridgeFileAccess.Native(path), null);
            created = false;
        }
        finally { if (created) File.Delete(BridgeFileAccess.Native(tmp)); }
    }
}
