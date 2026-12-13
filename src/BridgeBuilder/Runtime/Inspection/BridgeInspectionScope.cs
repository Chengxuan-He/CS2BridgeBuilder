using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Colossal.IO.AssetDatabase;
using BridgeBuilder.Bridges;

namespace BridgeBuilder.Runtime;

// One inspection owns one narrow path inventory. No CID/content index is constructed.
internal sealed class BridgeInspectionScope
{
    private readonly string _root;
    private readonly BridgeInspectionCaches _caches;
    private readonly Dictionary<string, HashSet<string>> _paths;
    internal BridgeInspectionScope(string root, IEnumerable<string> owners)
    {
        _root = root;
        _paths = owners.ToDictionary(o => o, _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase), StringComparer.Ordinal);
        _caches=new BridgeInspectionCaches(()=>AssetDatabase.global.GetAssets(default(SearchFilter<MidMipCacheAsset>)),()=>_paths.Values.SelectMany(x=>x));
        foreach (string category in new[] { "ImportedData", "BridgeBuilder", "StreamingData~/VT" })
        {
            string folder = Path.Combine(root, category);
            try
            {
                if (!BridgeFileAccess.Exists(folder)) continue;
                foreach (string native in Directory.GetFileSystemEntries(BridgeFileAccess.Native(folder)))
                {
                    string path = BridgeFileAccess.Logical(native);
                    if (!BridgeAssetInfo.TryFileOwner(Path.GetFileName(path), out var owner)
                        || !_paths.TryGetValue(owner, out var files)) continue;
                    try
                    {
                        if ((File.GetAttributes(native) & FileAttributes.Directory) != 0)
                            files.UnionWith(BridgeFileAccess.EnumerateFiles(path));
                        else files.Add(path);
                    }
                    catch (Exception error) when (error is not UnauthorizedAccessException)
                    {
                        UnreadableOwners.Add(owner);
                        BridgeInspectionLog.Error("Incomplete owner inventory, preserving for retry: " + path + ": " + error);
                    }
                }
            }
            catch (UnauthorizedAccessException error) when (error is not BridgeRequiredFilePermissionException)
            { throw new BridgeRequiredFilePermissionException("enumerate", folder, error); }
            catch (Exception error) when (error is not UnauthorizedAccessException)
            {
                // Cached Prefab paths cannot establish a complete inventory for this storage root.
                Complete = false;
                BridgeInspectionLog.Error("Inspection root inventory unavailable, preserving owners: " + folder + ": " + error);
                return;
            }
        }
    }

    internal bool Complete { get; } = true;
    internal readonly HashSet<string> UnreadableOwners = new(StringComparer.Ordinal);
    internal bool PrepareCaches(out string? error) => _caches.Prepare(out error);

    internal int CacheTraversals => _caches.Traversals;
    internal int CacheHeaders => _caches.Headers;

    internal HashSet<string> Paths(string owner) => _paths[owner];

    internal string? Find(string cid, string owner)
    {
        string? blocked = null;
        foreach (var database in AssetDatabase.global.databases)
        {
            if (!database.TryGetAsset(Colossal.Hash128.Parse(cid), out AssetData asset) || asset.isBuiltin) continue;
            var meta = asset.GetMeta();
            if (meta.packaged || string.IsNullOrEmpty(meta.path)) continue;
            string path = BridgeFileAccess.Logical(meta.path);
            if (BridgeDependencyPersistence.TryPathOwner(path, out var sourceOwner) && BridgeFileAccess.BlockedOwner(sourceOwner))
            { blocked = sourceOwner; continue; }
            if (!BridgeDependencyPersistence.MatchesRegistration(path, cid))
            { blocked ??= path; continue; }
            if (BridgeDependencyPersistence.BelongsTo(path, owner)) _paths[owner].Add(path);
            return path;
        }
        if (blocked != null) throw new IOException("Unconfirmed dependency source: " + blocked);
        return null;
    }

    internal BridgeCreationDependencies Dependencies(string owner, IEnumerable<BridgeInspectionAssets.Entry> assets)
    {
        var result = new BridgeCreationDependencies((AssetData asset, out IEnumerable<AssetData> caches, out string? error) => MovableLaneMidMips.TryRequiredCaches(asset, owner, out caches, out error),
            BridgePreparedMaterialFiles.CacheFor, (AssetData asset,out string? path,out string? error) => MovableLaneMidMips.TryOwnedCachePath(asset, owner,out path,out error), BridgeInspectionPaths.IsDependencyPath);
        result.Inspect(_caches,MovableLaneMidMips.TryCachesByIdentity,
            _paths.Where(pair => pair.Key != owner && !UnreadableOwners.Contains(pair.Key)), _paths[owner]);
        foreach (var entry in assets) result.Record(entry.Asset);
        return result;
    }
}
