using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BridgeBuilder.Runtime;

// Manual deletion only. Startup inspection retains its legacy-aware disk audit.
internal static class BridgeOwnedDirectoryRemoval
{
    // Only these network roots are registered for construction. Dependency snapshots,
    // sections, render prefabs and source packages may be consumed by other owners.
    internal static bool RootName(string owner, string name) =>
        BridgeAssetInfo.IsPrefabName(owner)
        && (name == owner || BridgeAssetInfo.IsCarriedDeckName(owner, name));

    internal static bool NetworkRoot(string gameRoot, string owner, string name, string? path)
    {
        if (!RootName(owner, name) || string.IsNullOrWhiteSpace(path)) return false;
        var owned = AssetPath(gameRoot, owner, path);
        return owned != null && !BridgeAssetInfo.IsDependencyPath(owned, owner);
    }

    internal static string? AssetPath(string gameRoot, string owner, string? path)
    {
        // The native database also contains transient/dummy entries without files.
        // They have no physical owner and must not enter filesystem normalization.
        if (string.IsNullOrWhiteSpace(path) || !BridgeAssetInfo.IsPrefabName(owner)) return null;
        // ECS classification uses only the registered logical path. Physical mapping
        // and write authority are verified separately by the deletion journal.
        if (string.IsNullOrWhiteSpace(gameRoot)) return null;
        try
        {
            var directory = Path.GetFullPath(Path.Combine(BridgeFileAccess.Logical(gameRoot), "ImportedData", owner))
                + Path.DirectorySeparatorChar;
            path = BridgeFileAccess.Logical(path);
            if (path.StartsWith("ImportedData/", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("ImportedData\\", StringComparison.OrdinalIgnoreCase))
                path = Path.Combine(gameRoot, path);
            else if (!Path.IsPathRooted(path)) return null;
            var full = Path.GetFullPath(path);
            return full.StartsWith(directory, BridgeFileAccess.PathComparison) ? full : null;
        }
        catch (Exception) { return null; }
    }

    internal static IEnumerable<string> Owners(string gameRoot)
    {
        var root = Path.Combine(Path.GetFullPath(gameRoot), "ImportedData");
        if (!BridgeFileAccess.Exists(root)) return Array.Empty<string>();
        return Directory.GetDirectories(BridgeFileAccess.Native(root))
            .Select(Path.GetFileName).Where(BridgeAssetInfo.IsPrefabName).ToArray()!;
    }

}
