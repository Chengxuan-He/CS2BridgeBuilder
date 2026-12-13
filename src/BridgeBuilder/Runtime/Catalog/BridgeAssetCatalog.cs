using BridgeBuilder.Bridges;
using Game.Prefabs;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;

namespace BridgeBuilder.Runtime;

/// <summary>Asset-derived catalogue. Reads metadata directly from each prefab.</summary>
internal static class BridgeAssetCatalog
{
    private static readonly ConcurrentDictionary<string, BridgeAssetInfo> Creating = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, PrefabBase> CreatingPrefabs = new(StringComparer.Ordinal);
    internal static string Root => Path.Combine(UnityEngine.Application.persistentDataPath, "ImportedData");
    private static string PathFor(string owner) => Path.Combine(Root, owner, "Prefabs", "Bridge.Prefab");

    internal static IReadOnlyList<BridgeAssetInfo> Load() => ReadAll().Where(e => !e.Pending)
        .OrderBy(e => e.DisplayName, StringComparer.OrdinalIgnoreCase).ToArray();

    internal static List<BridgeAssetInfo> ReadAll()
    {
        var result = new List<BridgeAssetInfo>();
        try
        {
            if (!BridgeFileAccess.Exists(Root))
                return result;
            foreach (var directory in Directory.GetDirectories(BridgeFileAccess.Native(Root)))
            {
                var owner = Path.GetFileName(directory);
                if (!BridgeAssetInfo.IsPrefabName(owner) || BridgeFileAccess.BlockedOwner(owner)
                    || BridgeStartupRecovery.Retired.Contains(owner) || BridgeDeferredRemoval.Excluded(owner)) continue;
                var entry = Read(owner);
                if (entry != null) result.Add(entry);
            }
        }
        catch (Exception exception) { Mod.Log.Warn(exception, "Could not enumerate bridge assets"); }
        return result;
    }

    private static BridgeAssetInfo? Read(string owner)
    {
        if (!BridgeAssetInfo.IsPrefabName(owner)) return null;
        try
        {
            var path = PathFor(owner);
            if (!BridgeFileAccess.Exists(path)) return null;
            return BridgeAssetMetadata.TryRead(BridgeFileAccess.ReadText(path), out var entry)
                && entry.PrefabName == owner ? entry : null;
        }
        catch (Exception exception) { Mod.Log.Warn(exception, "Could not read bridge metadata: " + owner); return null; }
    }

    internal static BridgeAssetInfo? Find(string? owner) => owner == null || BridgeFileAccess.BlockedOwner(owner)
        || BridgeStartupRecovery.Retired.Contains(owner) || BridgeDeferredRemoval.Excluded(owner)
        ? null : Read(owner) is { Pending: false } entry ? entry : null;

    internal static bool CreatingOrRetiring(string owner) => BridgeFileAccess.BlockedOwner(owner) || Creating.ContainsKey(owner)
        || BridgeStartupRecovery.Retired.Contains(owner) || BridgeDeferredRemoval.Pending(owner)
        || BridgeDeferredRemoval.Verified.Contains(owner) || BridgeDeferredRemoval.Excluded(owner);

    internal static bool Begin(BridgeAssetInfo entry) => !BridgeFileAccess.BlockedOwner(entry.PrefabName)
        && Creating.TryAdd(entry.PrefabName, entry);

    internal static void Attach(PrefabBase prefab, BridgeAssetInfo fallback)
    {
        var entry = Creating.TryGetValue(prefab.name, out var pending) ? pending : fallback;
        var data = prefab.AddOrGetComponent<UIObject>();
        data.name = BridgeAssetMetadata.Encode(entry);
        if (Creating.ContainsKey(prefab.name)) CreatingPrefabs[prefab.name] = prefab;
    }

    internal static bool Commit(string owner)
    {
        if (!Creating.TryGetValue(owner, out var pending)) return false;
        var entry = new BridgeAssetInfo(owner, pending.DisplayName, pending.UpperDeckId,
            pending.LowerDeckId, pending.StyleId, pending.CreatedUtc);
        if (!Persist(entry)) return false;
        if (CreatingPrefabs.TryGetValue(owner, out var prefab)
            && prefab.GetComponent<UIObject>() is { } data) data.name = BridgeAssetMetadata.Encode(entry);
        EndCreation(owner);
        return true;
    }

    internal static bool Rename(string owner, string label)
    {
        var entry = Find(owner);
        if (entry == null || string.IsNullOrWhiteSpace(label)) return false;
        var previousName = entry.DisplayName;
        entry.DisplayName = label.Trim();
        return Persist(entry, previousName);
    }

    private static bool Persist(BridgeAssetInfo entry, string? previousName = null)
    {
        var owner = entry.PrefabName;
        if (BridgeFileAccess.BlockedOwner(owner)) return false;
        BridgeZipExport.Invalidate(owner);
        // Commit the root last. A failed locale save must not expose a completed
        // creation or a new root name with partially updated native dictionaries.
        try
        {
            if (BridgeNativePresentation.Save(entry, out var error,
                () => BridgeAssetMetadata.Write(PathFor(owner), entry), previousName)) return true;
            Mod.Log.Warn("Could not persist native bridge names for " + owner + ": " + error);
        }
        catch (Exception error) { Mod.Log.Warn(error, "Could not persist native bridge names for " + owner); }
        return false;
    }
    internal static bool EndCreation(string owner)
    {
        CreatingPrefabs.TryRemove(owner, out _);
        return Creating.TryRemove(owner, out _);
    }
    internal static void ResetSession() { Creating.Clear(); CreatingPrefabs.Clear(); }
}
