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
    internal static bool Validate(string owner, IEnumerable<PrefabBase> roots, out string error, BridgeCreationDependencies dependencies)
    {
        error = "";
        // Let transient reads reach the migration transaction's rollback and retry path.
        var pending = new Stack<string>();
        foreach (var root in roots)
        {
            if (root == null || root.asset == null || !BridgeAssetInfo.MatchesOwner(root.asset.path, owner))
                throw new IOException("Persisted bridge root is unavailable or outside this owner: " + owner);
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
        string? previousName = null)
        => Save(entry, false, out _, out error, commitMetadata: commitMetadata, previousName: previousName);

    internal static bool EnsureDescriptions(BridgeAssetInfo entry, out bool changed, out string error,
        IEnumerable<PrefabBase>? knownPrefabs = null, ISet<string>? paths = null)
        => Save(entry, true, out changed, out error, knownPrefabs, paths);

    private static bool Save(BridgeAssetInfo entry, bool missingOnly, out bool changed, out string error,
        IEnumerable<PrefabBase>? knownPrefabs = null, ISet<string>? paths = null, Func<bool>? commitMetadata = null,
        string? previousName = null)
    {
        changed = false;
        error = "";
        var edits = new BridgeAssetEdits();
        var notifications = new List<LocaleAsset>();
        var saved = new List<LocaleAsset>();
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
            var tags = new[] { "", "_Lower", "_Upper" }.Select(s => owner + s)
                .Concat(prefabs.Select(p => p!.uiTag)).Distinct().ToArray();
            // Preflight all intended write paths together, including destinations that
            // native AddAsset may rediscover. Do not traverse the map on a healthy no-op.
            var plans = locales.Select(locale =>
            {
                var name = owner + "-" + locale.Id;
                var shortName = BridgeAssetInfo.FileStem(name, owner);
                var asset = paths != null ? FindLocale(paths, owner, name, shortName, locale.Id)
                    : AssetDatabase.user.GetAssets(SearchFilter<LocaleAsset>.ByCondition(a => (a.name == name || a.name == shortName || a.name == locale.Id || a.name == "-" + locale.Id)
                    && BridgeAssetInfo.MatchesOwner(a.path, owner))).FirstOrDefault();
                return (locale, name, asset);
            }).ToArray();
            if (plans.Any(p => p.asset == null))
                BridgeFileAccess.RequireOwnerWrite(game, owner, plans.Where(p => p.asset == null)
                    .SelectMany(p => Pair(Path.Combine(game, "ImportedData", owner, "Locales", p.locale.Id + ".loc"))));
            foreach (var plan in plans)
            {
                var (locale, name, asset) = plan;
                bool created = false;
                if (asset == null)
                {
                    asset = AssetDatabase.user.AddAsset<LocaleAsset>(BridgePrefabPersistence.ResourcePath(name, "Locales"));
                    if (!BridgeAssetInfo.MatchesOwner(asset.path, entry.PrefabName))
                        throw new IOException("Unowned locale destination: " + asset.path);
                    // Registering an asset can rediscover an existing physical file.
                    // Only a genuinely new resource may be deleted during rollback.
                    created = !BridgeFileAccess.Exists(asset.path);
                    if (created)
                    {
                        var cid = asset.path + ".cid";
                        if (BridgeFileAccess.Exists(cid)) edits.Protect(cid, BridgeFileAccess.ReadBytes(cid));
                        else edits.OnRollback(() => { if (BridgeFileAccess.Exists(cid)) File.Delete(BridgeFileAccess.Native(cid)); });
                        edits.OnRollback(asset.Delete);
                    }
                }
                var existing = created ? null : asset.data;
                var entries = existing == null ? new Dictionary<string, string>() : new Dictionary<string, string>(existing.entries);
                var description = Settings.RuntimeUiText.Format(locale.Id, "BridgeAssetDescription");
                if (BridgeProperName.Applies(entry.StyleId) && (!missingOnly
                    || entries.ContainsKey(BridgeProperName.Key(entry.PrefabName))
                    || prefabs.OfType<NetGeometryPrefab>().Any(p => p.m_AggregateType != null
                        && p.m_AggregateType.components.OfType<Game.Prefabs.Localization>().Any(l => l.m_LocalizationID == BridgeProperName.Key(entry.PrefabName)))))
                    entries[BridgeProperName.Key(entry.PrefabName)] = BridgeProperName.Label(entry.StyleId, locale.Id);
                foreach (var tag in tags)
                {
                    var nameKey = "Assets.NAME[" + tag + "]";
                    var descriptionKey = "Assets.DESCRIPTION[" + tag + "]";
                    entries.TryGetValue(nameKey, out var label);
                    rename?.Record(locale.Id, nameKey, label, previousName!);
                    if (!missingOnly || string.IsNullOrWhiteSpace(label)) entries[nameKey] = entry.DisplayName;
                    else if (recovery != null) entries[nameKey] = recovery.Restore(locale.Id, nameKey, label!);
                    if ((!missingOnly && previousName == null) || !entries.TryGetValue(descriptionKey, out var text) || string.IsNullOrWhiteSpace(text))
                        entries[descriptionKey] = description;
                }
                if (existing != null && entries.Count == existing.entries.Count
                    && entries.All(p => existing.entries.TryGetValue(p.Key, out var value) && value == p.Value))
                {
                    notifications.Add(asset);
                    continue;
                }
                if (!created)
                {
                    if (existing == null) throw new IOException("Native locale unavailable: " + asset.path);
                    if (existing.localeId != locale.Id ||
                        !BridgeFileAccess.ReadText(asset.path + ".cid").Trim().Equals(asset.id.guid.ToString(), StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Locale identity mismatch: " + asset.path);
                    edits.ProtectPair(asset.path);
                    edits.AfterRollback(() => { asset.Unload(true); _ = asset.data; Notify(asset); });
                }
                writes.Add(() =>
                {
                    var data = new LocaleData(locale.Id, entries, existing == null
                        ? new Dictionary<string, int>() : new Dictionary<string, int>(existing.indexCounts));
                    if (created)
                    {
                        asset.SetData(data, locale.Language, locale.Name);
                        asset.Save(true);
                        return;
                    }
                    // LocaleAsset.Save opens the final file with truncation. Stage v1
                    // completely, preserve its CID and reload through the native reader.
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
                    BridgeAssetEdits.Replace(asset.path, buffer.ToArray(), durable: true);
                    asset.Unload(true);
                    if (asset.data.localeId != locale.Id) throw new IOException("Locale reload mismatch: " + asset.path);
                });
                saved.Add(asset);
                notifications.Add(asset);
            }
            IEnumerable<string> Pair(string file) => new[] { file, file + ".cid" };
            var targets = saved.SelectMany(a => Pair(a.path));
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
                throw new IOException("Could not commit the bridge metadata.");
            foreach (var asset in saved)
            {
                paths?.Add(asset.path);
                paths?.Add(asset.path + ".cid");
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
            if (exception is UnauthorizedAccessException) throw;
            error = exception.Message;
            return false;
        }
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
