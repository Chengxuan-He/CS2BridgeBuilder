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
    private sealed class Creation
    {
        internal readonly BridgeAssetInfo Pending;
        internal PrefabBase? Prefab;
        internal BridgeSavedDeck? Main;
        internal BridgeSavedDeck? Carried;
        internal IReadOnlyDictionary<string, string>? Locales;
        internal Creation(BridgeAssetInfo pending) => Pending = pending;
    }
    private static readonly ConcurrentDictionary<string, Creation> Creating = new(StringComparer.Ordinal);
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
                var entry = Read(Path.GetFileName(directory));
                if (entry != null) result.Add(entry);
            }
        }
        catch (Exception exception) { Mod.Log.Warn(exception, "Could not enumerate bridge assets"); }
        return result;
    }

    private static BridgeAssetInfo? Read(string owner)
    {
        if (!BridgeAssetInfo.IsPrefabName(owner) || BridgeFileAccess.BlockedOwner(owner)
            || BridgeStartupRecovery.Retired.Contains(owner) || BridgeDeferredRemoval.Excluded(owner)) return null;
        try
        {
            var path = PathFor(owner);
            if (!BridgeFileAccess.Exists(path)) return null;
            return BridgeAssetMetadata.TryRead(BridgeFileAccess.ReadText(path), out var entry)
                && entry.PrefabName == owner ? entry : null;
        }
        catch (Exception exception) { Mod.Log.Warn(exception, "Could not read bridge metadata: " + owner); return null; }
    }

    internal static BridgeAssetInfo? Find(string? owner) =>
        owner != null && Read(owner) is { Pending: false } entry ? entry : null;

    internal static bool CreatingOrRetiring(string owner) => BridgeFileAccess.BlockedOwner(owner) || Creating.ContainsKey(owner)
        || BridgeStartupRecovery.Retired.Contains(owner) || BridgeDeferredRemoval.Pending(owner)
        || BridgeDeferredRemoval.Verified.Contains(owner) || BridgeDeferredRemoval.Excluded(owner);

    internal static bool Begin(BridgeAssetInfo entry) => !BridgeFileAccess.BlockedOwner(entry.PrefabName)
        && Creating.TryAdd(entry.PrefabName, new Creation(entry));

    internal static void Attach(PrefabBase prefab, BridgeAssetInfo fallback)
    {
        Creating.TryGetValue(prefab.name, out var creation);
        var entry = creation?.Pending ?? fallback;
        var data = prefab.AddOrGetComponent<UIObject>();
        data.name = BridgeAssetMetadata.Encode(entry);
        if (creation != null) creation.Prefab = prefab;
    }

    // Capture the saved identity before the native update, independently of later registration changes.
    internal static void SavedRoot(string owner, string cid, string? carriedName, string? carriedCid,
        IReadOnlyDictionary<string, string>? locales = null)
    {
        if (!Creating.TryGetValue(owner, out var creation)) return;
        creation.Locales = locales;
        creation.Main = new BridgeSavedDeck(PathFor(owner), cid);
        creation.Main.Capture();
        if (!creation.Pending.IsDoubleDeck && carriedName == null) return;
        if (!creation.Pending.IsDoubleDeck || carriedName == null || string.IsNullOrEmpty(carriedCid)
            || !BridgeAssetInfo.IsCarriedDeckName(owner, carriedName))
            throw new InvalidDataException("The saved deck does not match this bridge.");
        var path = Path.Combine(Root, owner, "Prefabs", BridgeAssetInfo.FileStem(carriedName, owner) + ".Prefab");
        creation.Carried = new BridgeSavedDeck(path, carriedCid!);
        creation.Carried.Capture();
    }

    internal static bool Commit(string owner)
    {
        if (!Creating.TryGetValue(owner, out var creation) || creation.Main == null) return false;
        var pending = creation.Pending;
        var entry = new BridgeAssetInfo(owner, pending.DisplayName, pending.UpperDeckId,
            pending.LowerDeckId, pending.StyleId, pending.CreatedUtc);
        using (creation.Main.PinCid())
        using (creation.Carried?.PinCid())
        using (creation.Carried?.PinPayload())
            if (!Persist(entry, expected: pending, saved: creation.Main, locales: creation.Locales)) return false;
        // Persistent metadata is now authoritative. An optional UI refresh cannot retire it.
        try
        {
            if (creation.Prefab != null && creation.Prefab.GetComponent<UIObject>() is { } data) data.name = BridgeAssetMetadata.Encode(entry);
        }
        catch (Exception error) { Mod.Log.Warn(error, "Could not refresh committed bridge metadata: " + owner); }
        finally { Creating.TryRemove(owner, out _); }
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

    private static bool Persist(BridgeAssetInfo entry, string? previousName = null,
        BridgeAssetInfo? expected = null, BridgeSavedDeck? saved = null,
        IReadOnlyDictionary<string, string>? locales = null)
    {
        bool propagate = expected != null;
        var owner = entry.PrefabName;
        if (BridgeFileAccess.BlockedOwner(owner)) return false;
        BridgeZipExport.Invalidate(owner);
        // Commit the root last. A failed locale save must not expose a completed
        // creation or a new root name with partially updated native dictionaries.
        try
        {
            if (BridgeNativePresentation.Save(entry, out var error,
                () => BridgeAssetMetadata.Write(PathFor(owner), entry, propagate, expected, saved), previousName, propagate, locales)) return true;
            Mod.Log.Warn("Could not persist native bridge names for " + owner + ": " + error);
        }
        catch (Exception error) when (!propagate) { Mod.Log.Warn(error, "Could not persist native bridge names for " + owner); }
        return false;
    }

    internal static BridgeAssetInfo? EndFailedCreation(string owner, out BridgeSavedDeck? main, out BridgeSavedDeck? carried)
    {
        Creating.TryRemove(owner, out var creation);
        main = creation?.Main;
        carried = creation?.Carried;
        return creation?.Pending;
    }

    internal static void ResetSession() => Creating.Clear();
}
