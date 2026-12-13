using Colossal.IO.AssetDatabase;
using Game.Prefabs;
using System;
using System.Collections.Generic;
using System.IO;

namespace BridgeBuilder.Runtime;

/// <summary>Includes cached objects rejected before PrefabSystem registered them; never calls Load.</summary>
internal static class BridgeInspectionAssets
{
    internal sealed class Entry
    {
        internal string Owner = "", Path = "", Cid = "";
        internal PrefabBase? Prefab;
        internal string? InstanceError;
        internal PrefabAsset Asset = null!;
    }

    internal static IEnumerable<Entry> Read(Func<string, bool>? includeOwner = null)
    {
        var entries = new List<Entry>();

        var root = Path.GetFullPath(BridgeAssetCatalog.Root).TrimEnd(Path.DirectorySeparatorChar);
        // A partial native inventory cannot identify missing roots. Propagate enumeration and
        // metadata errors to the inspection boundary. Only known entries qualify for owner repair.
        foreach (var asset in AssetDatabase.user.GetAssets<PrefabAsset>())
        {
            var meta = asset.GetMeta();
            var nativePath = AssetDataPath.Create(meta.subPath, meta.fileName, EscapeStrategy.None);
            var path = Path.GetFullPath(Path.Combine(asset.database.rootPath,
                nativePath.ToPath(new FileSystemDataSource.PathEscapePolicy()) + meta.extension));
            if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
            if (!BridgeAssetInfo.TryFileOwner(path.Substring(root.Length + 1), out var owner)
                || BridgeStartupRecovery.Retired.Contains(owner) || (includeOwner != null && !includeOwner(owner))) continue;
            var entry = new Entry { Owner = owner, Path = path, Cid = asset.id.guid.ToString(), Asset = asset };
            entries.Add(entry);
            try { entry.Prefab = asset.GetInstance<PrefabBase>(); }
            catch (Exception error) when (error is not UnauthorizedAccessException)
            {
                // The cached handle still seeds serialized dependency repair. A failed instance
                // read by itself says nothing about the bytes owned by this bridge.
                entry.InstanceError = error.Message;
                BridgeInspectionLog.Warn("Cached instance unavailable UUID=" + owner + ", path=" + path + ": " + error);
            }
        }

        return entries;
    }
}
