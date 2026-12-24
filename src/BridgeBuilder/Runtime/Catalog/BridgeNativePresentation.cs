using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Colossal.IO.AssetDatabase;
using Game.SceneFlow;
using Game.Prefabs;
using UnityEngine;
using BridgeBuilder.Bridges;

namespace BridgeBuilder.Runtime;

internal static class BridgeNativePresentation
{
    // Native PrefabUISystem reads the first MakeOwner building for a dam tooltip.
    internal static string DamPlantName(string owner) => owner + "_PowerPlant";

    internal static IEnumerable<string> DisplayTags(BridgeAssetInfo entry)
    {
        yield return entry.PrefabName;
        if (entry.StyleId == "Dam") yield return DamPlantName(entry.PrefabName);
    }

    internal static IEnumerable<(string Name, string Description)> DisplayKeys(BridgeAssetInfo entry, string tag)
    {
        yield return ($"Assets.NAME[{tag}]", $"Assets.DESCRIPTION[{tag}]");
        if (tag == entry.PrefabName && entry.StyleId is "OilPier" or "FishingPier" or "FerryPier")
            yield return ($"Assets.UPGRADE_NAME[{tag}]", $"Assets.UPGRADE_DESCRIPTION[{tag}]");
    }

    internal static bool Validate(string owner, IEnumerable<PrefabBase> roots, out string error, BridgeCreationDependencies dependencies)
    {
        error = "";
        // Let transient reads reach the migration transaction's rollback and retry path.
        var pending = new Stack<string>();
        foreach (var root in roots)
        {
            if (root == null || root.asset == null || !BridgeAssetInfo.MatchesOwner(root.asset.path, owner))
                throw new BridgePathConflictException("Persisted bridge root is unavailable or outside this owner: " + owner);
            pending.Push(root.asset.id.guid.ToString());
        }
        var timing = new DependencySaveTimings();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (pending.Count != 0)
        {
            var id = pending.Pop();
            if (!visited.Add(id)) continue;
            var source = dependencies.Resolve(id, owner, timing);
            if (source == null) { error = "Saved dependency missing or disallowed: " + id; return false; }
            if (source.Builtin) continue;
            var extension = source.Extension;
            if (!extension.Equals(".Prefab", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".Material", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".Surface", StringComparison.OrdinalIgnoreCase)) continue;
            var contents = source.Bytes;
            var text = System.Text.Encoding.UTF8.GetString(contents);
            if (text.Contains(", BridgeBuilder\"") || BridgePresentationIcons.HasUnavailableReference(text))
            { error = "Saved prefab still requires Bridge Builder: " + id; return false; }
            foreach (var cid in BridgeDependencyCopies.References(source))
            {
                pending.Push(cid);
            }
        }
        return true;
    }

    internal static bool Save(BridgeAssetInfo entry, out string error, Func<bool>? commitMetadata = null,
        string? previousName = null, bool propagate = false, IReadOnlyDictionary<string, string>? plannedLocales = null)
        => Save(entry, false, out _, out error, commitMetadata: commitMetadata, previousName: previousName, propagate: propagate,
            plannedLocales: plannedLocales);

    internal static bool EnsureDescriptions(BridgeAssetInfo entry, out bool changed, out string error,
        IEnumerable<PrefabBase>? knownPrefabs = null, ISet<string>? paths = null)
        => Save(entry, true, out changed, out error, knownPrefabs, paths);

    private static bool Save(BridgeAssetInfo entry, bool missingOnly, out bool changed, out string error,
        IEnumerable<PrefabBase>? knownPrefabs = null, ISet<string>? paths = null, Func<bool>? commitMetadata = null,
        string? previousName = null, bool propagate = false, IReadOnlyDictionary<string, string>? plannedLocales = null)
    {
        changed = false;
        error = "";
        var edits = new BridgeAssetEdits();
        var notifications = new List<LocaleAsset>();
        var saved = new List<string>();
        var writes = new List<Action>();
        BridgeRenameJournal? published = null;
        try
        {
            if (!BridgeAssetInfo.IsPrefabName(entry.PrefabName)) { error = "Invalid bridge UUID"; return false; }
            if (previousName != null && BridgeRenameJournal.Pending(entry.PrefabName))
            {
                // A failed prior rollback must not lose its undo data to a new request.
                var requested = entry.DisplayName;
                entry.DisplayName = previousName;
                try { if (!EnsureDescriptions(entry, out _, out error)) return false; }
                finally { entry.DisplayName = requested; }
            }
            var recovery = missingOnly ? BridgeRenameJournal.Read(entry) : null;
            var rename = BridgeRenameJournal.ForWrite(entry, previousName);
            // Native startup indexes SystemLanguage -> localeId before mods load.
            // Reusing Unknown for multiple locale IDs crashes that dictionary on a cold start.
            var localization = GameManager.instance?.localizationManager;
            if (localization == null) { error = "Native localization is not ready"; return false; }
            var locales = Settings.UiStringCatalog.LocaleIds.Select(locale => (
                Id: locale, Language: localization.LocaleIdToSystemLanguage(locale),
                Name: localization.GetLocalizedName(locale))).ToArray();
            var prefabs = (knownPrefabs ?? AssetDatabase.user.GetAssets(SearchFilter<PrefabAsset>.ByCondition(a =>
                BridgeAssetInfo.MatchesOwner(a.path, entry.PrefabName)))
                .Select(a => a.GetInstance<PrefabBase>())).Where(p => p is NetGeometryPrefab).ToArray();
            var game = Application.persistentDataPath;
            string owner = entry.PrefabName;
            var tags = DisplayTags(entry).Concat(new[] { owner + "_Lower", owner + "_Upper" })
                .Concat(prefabs.Select(p => p!.uiTag)).Distinct().ToArray();
            // Preflight all intended write paths together, including destinations that
            // native AddAsset may rediscover. Do not traverse the map on a healthy no-op.
            if (plannedLocales != null && (plannedLocales.Count != locales.Length ||
                locales.Any(locale => !plannedLocales.ContainsKey(locale.Id))))
            {
                error = "The planned locale set changed before publication.";
                return false;
            }
            var plans = locales.Select(locale =>
            {
                var name = owner + "-" + locale.Id;
                if (plannedLocales != null)
                {
                    var planned = plannedLocales[locale.Id];
                    if (BridgeFileAccess.Exists(planned) || BridgeFileAccess.Exists(planned + ".cid"))
                        throw new IOException("Occupied planned locale: " + locale.Id);
                    return (locale, name, asset: (LocaleAsset?)null, path: planned);
                }
                var shortName = BridgeAssetInfo.FileStem(name, owner);
                var asset = paths != null ? FindLocale(paths, owner, name, shortName, locale.Id)
                    : AssetDatabase.user.GetAssets(SearchFilter<LocaleAsset>.ByCondition(a => (a.name == name || a.name == shortName || a.name == locale.Id || a.name == "-" + locale.Id)
                    && BridgeAssetInfo.MatchesOwner(a.path, owner))).FirstOrDefault();
                var path = asset?.path ?? Path.Combine(game, "ImportedData", owner, "Locales", locale.Id + ".loc");
                return (locale, name, asset, path);
            }).ToArray();
            if (plans.Any(p => p.asset == null))
                BridgeFileAccess.RequireOwnerWrite(game, owner, plans.Where(p => p.asset == null)
                    .SelectMany(p => Pair(p.path)));
            foreach (var plan in plans)
            {
                var (locale, name, asset, path) = plan;
                if (asset == null && BridgeFileAccess.Exists(path))
                {
                    // An unregistered file is still an existing asset. Preserve its
                    // entries and never include it in deletion rollback.
                    var resource = BridgePrefabPersistence.ResourcePath(name, "Locales");
                    var guid = ReserveLocale(resource, path, out asset);
                    asset ??= RegisterLocale(resource, path, guid);
                }
                var existing = asset?.data;
                var entries = existing == null ? new Dictionary<string, string>() : new Dictionary<string, string>(existing.entries);
                var description = Settings.RuntimeUiText.Format(locale.Id, "BridgeAssetDescription");
                if (BridgeProperName.Applies(entry.StyleId) && (!missingOnly
                    || entries.ContainsKey(BridgeProperName.Key(entry.PrefabName))
                    || prefabs.OfType<NetGeometryPrefab>().Any(p => p.m_AggregateType != null
                        && p.m_AggregateType.components.OfType<Game.Prefabs.Localization>().Any(l => l.m_LocalizationID == BridgeProperName.Key(entry.PrefabName)))))
                    entries[BridgeProperName.Key(entry.PrefabName)] = BridgeProperName.Label(entry.StyleId, locale.Id);
                foreach (var tag in tags)
                foreach (var (nameKey, descriptionKey) in DisplayKeys(entry, tag))
                {
                    entries.TryGetValue(nameKey, out var label);
                    rename?.Record(locale.Id, nameKey, label, previousName!);
                    if (!missingOnly || string.IsNullOrWhiteSpace(label)) entries[nameKey] = entry.DisplayName;
                    else if (recovery != null) entries[nameKey] = recovery.Restore(locale.Id, nameKey, label!);
                    if ((!missingOnly && previousName == null) || !entries.TryGetValue(descriptionKey, out var text) || string.IsNullOrWhiteSpace(text))
                        entries[descriptionKey] = description;
                }
                if (asset != null && existing != null && entries.Count == existing.entries.Count
                    && entries.All(p => existing.entries.TryGetValue(p.Key, out var value) && value == p.Value))
                {
                    notifications.Add(asset);
                    continue;
                }
                if (asset != null)
                {
                    if (existing == null) throw new InvalidOperationException("Native locale unavailable: " + asset.path);
                    if (existing.localeId != locale.Id ||
                        !BridgeFileAccess.ReadText(asset.path + ".cid").Trim().Equals(asset.id.guid.ToString(), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Locale identity mismatch: " + asset.path);
                    edits.ProtectPair(asset.path);
                    edits.AfterRollback(() => { asset.Unload(true); _ = asset.data; Notify(asset); });
                }
                writes.Add(() =>
                {
                    var data = new LocaleData(locale.Id, entries, existing == null
                        ? new Dictionary<string, int>() : new Dictionary<string, int>(existing.indexCounts));
                    // LocaleAsset.Save truncates even a new final file. Stage the
                    // same v1 format for both creation and replacement.
                    using var buffer = new MemoryStream();
                    using (var writer = new BinaryWriter(buffer))
                    {
                        writer.Write((ushort)1);
                        writer.Write(locale.Language.ToString());
                        writer.Write(data.localeId);
                        writer.Write(locale.Name);
                        writer.Write(data.entries.Count);
                        foreach (var pair in data.entries) { writer.Write(pair.Key); writer.Write(pair.Value); }
                        writer.Write(data.indexCounts.Count);
                        foreach (var pair in data.indexCounts) { writer.Write(pair.Key); writer.Write(pair.Value); }
                    }
                    if (asset == null) asset = CreateLocale(name, path, buffer.ToArray(), edits);
                    else
                    {
                        BridgeAssetEdits.Replace(path, buffer.ToArray(), durable: true);
                        asset.Unload(true);
                    }
                    if (asset.data.localeId != locale.Id) throw new InvalidOperationException("Locale reload mismatch: " + path);
                    notifications.Add(asset);
                });
                saved.Add(path);
            }
            IEnumerable<string> Pair(string file) => new[] { file, file + ".cid" };
            var targets = saved.SelectMany(Pair);
            if (commitMetadata != null)
                targets = targets.Concat(Pair(Path.Combine(game, "ImportedData", owner, "Prefabs", "Bridge.Prefab")));
            if (saved.Count != 0 || commitMetadata != null)
                BridgeFileAccess.RequireOwnerWrite(game, owner, targets);
            if (rename != null && saved.Count != 0)
            {
                rename.Publish(entry, previousName!);
                published = rename;
            }
            foreach (var write in writes) write();
            // Publish only a complete language set. A failed metadata replace also
            // restores the old dictionaries to listeners that saw the new labels.
            foreach (var asset in notifications) Notify(asset);
            if (commitMetadata != null && !commitMetadata())
                throw new InvalidOperationException("Could not commit the bridge metadata.");
            foreach (var path in saved)
            {
                paths?.Add(path);
                paths?.Add(path + ".cid");
            }
            changed = saved.Count != 0;
            published?.Finish();
            recovery?.Finish();
            return true;
        }
        catch (Exception exception)
        {
            edits.Rollback(exception);
            published?.Finish();
            if (propagate || exception is UnauthorizedAccessException) throw;
            error = exception.Message;
            return false;
        }
    }

    private static bool SameLocalePath(string expected, string actual) =>
        BridgeFileAccess.ImportedPath(Application.persistentDataPath, actual)
            .Equals(Path.GetFullPath(expected), BridgeFileAccess.PathComparison);

    private static Colossal.Hash128 ReserveLocale(AssetDataPath resource, string path, out LocaleAsset? existing)
    {
        // Resolve native path and sidecar identity before AddAsset can replace an
        // existing registration. AddedFromDatabase does not publish a LocaleAsset.
        var database = AssetDatabase.user;
        var source = database.dataSource;
        var guid = source.AddEntryFromDatabase(resource, typeof(LocaleAsset)).guid;
        database.TryGetAsset(guid, out AssetData asset);
        existing = asset as LocaleAsset;
        if (!guid.isValid || !SameLocalePath(path, source.GetMeta(guid).path)
            || (asset != null && (existing == null || !SameLocalePath(path, existing.path))))
            throw new InvalidOperationException("Locale identity conflict: " + path);
        return guid;
    }

    private static LocaleAsset RegisterLocale(AssetDataPath resource, string path, Colossal.Hash128 guid)
    {
        // Native PostCreate reads the header immediately.
        var asset = AssetDatabase.user.AddAsset<LocaleAsset>(resource, guid);
        if (asset == null || !SameLocalePath(path, asset.path) || !asset.id.guid.Equals(guid))
            throw new InvalidOperationException("Locale registration failed: " + path);
        return asset;
    }

    private static LocaleAsset CreateLocale(string name, string path, byte[] bytes, BridgeAssetEdits edits)
    {
        var database = AssetDatabase.user;
        var resource = BridgePrefabPersistence.ResourcePath(name, "Locales");
        var cid = path + ".cid";
        var original = BridgeFileAccess.Exists(cid) ? BridgeFileAccess.ReadBytes(cid) : null;
        var guid = ReserveLocale(resource, path, out var existing);
        if (existing != null) throw new InvalidOperationException("Locale already registered: " + path);
        var identity = System.Text.Encoding.UTF8.GetBytes(guid.ToString());

        bool published = false, wroteCid = false;
        if (original != null) edits.Protect(cid, original);
        edits.OnRollback(() =>
        {
            // Native deletion also removes the sidecar, but only with a payload.
            // Fall back to explicit cleanup if native deletion failed silently.
            if (published && BridgeFileAccess.Exists(path)) File.Delete(BridgeFileAccess.Native(path));
            if (original == null && wroteCid && BridgeFileAccess.Exists(cid) && BridgeFileAccess.ReadBytes(cid).SequenceEqual(identity))
                File.Delete(BridgeFileAccess.Native(cid));
        });
        edits.OnRollback(() =>
        {
            if (!published && BridgeFileAccess.Exists(path)) return; // A competing file won the move.
            if (database.TryGetAsset(guid, out LocaleAsset registered) && SameLocalePath(path, registered.path))
                registered.Delete();
            else database.dataSource.DeleteEntryFromDatabase(guid);
        });
        Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(path)!));
        if (original == null || !original.SequenceEqual(identity))
        {
            BridgeAssetEdits.Replace(cid, identity, durable: true, createOnly: original == null);
            wroteCid = true;
        }
        BridgeAssetEdits.Replace(path, bytes, durable: true, createOnly: true);
        published = true;
        return RegisterLocale(resource, path, guid);
    }

    private static void Notify(LocaleAsset asset) =>
        asset.database.onAssetDatabaseChanged.Notify(new AssetChangedEventArgs(asset.database, asset, ChangeType.AssetUpdated));

    private static LocaleAsset? FindLocale(IEnumerable<string> paths, string owner, params string[] names)
    {
        foreach (string path in paths)
        {
            if ((!path.EndsWith(".Locale", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".loc", StringComparison.OrdinalIgnoreCase))
                || !names.Contains(Path.GetFileNameWithoutExtension(path).TrimStart('-')) || !BridgeFileAccess.Exists(path + ".cid")) continue;
            string cid = BridgeFileAccess.ReadText(path + ".cid").Trim();
            if (AssetDatabase.user.TryGetAsset(Colossal.Hash128.Parse(cid), out LocaleAsset asset)
                && BridgeAssetInfo.MatchesOwner(asset.path, owner)) return asset;
        }
        return null;
    }

    internal static void Prepare(PrefabBase prefab)
    {
        // Migration clones use PrefabBase.Clone rather than PrefabGraphCloner.
        // Apply the same native-persistence policy: Road Builder editor groups can contain
        // session-only Prefabs and must never create unsaved CID dependencies in our assets.
        prefab.components.RemoveAll(component => component != null
            && CS2Mods.Shared.Conversion.PrefabGraphCloner.ShouldStripComponent(component, false));
        // Preserve the prototype's native icon URI. An empty URI does not request a thumbnail;
        // ImageSystem falls back to a generic icon instead. Validate rejects manager-host URIs.
    }
}
