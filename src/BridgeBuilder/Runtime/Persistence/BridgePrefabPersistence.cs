using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Export;
using Game.AssetPipeline;

namespace BridgeBuilder.Runtime;

// Keep the natural mapping separate from collision handling for newly created Prefabs.
// The same path function is used by creation and file-only layout migration.
internal static class BridgePrefabPersistence
{
    internal static AssetDataPath PathFor(string name)
    {
        if (BridgeAssetInfo.TryFileOwner(name, out var owner))
            return AssetDataPath.Create(BridgeAssetInfo.OwnedDirectory(owner, "Prefabs"),
                name.Equals(owner, StringComparison.OrdinalIgnoreCase) ? "Bridge" : BridgeAssetInfo.FileStem(name, owner), EscapeStrategy.None);
        return AssetImportPipeline.GetPath(null, name, name, DataType.Prefab, AssetDatabase.user, false);
    }

    internal static AssetDataPath ResourcePath(string name, string category) =>
        BridgeAssetInfo.TryFileOwner(name, out var owner)
            ? AssetDataPath.Create(BridgeAssetInfo.OwnedDirectory(owner, category),
                BridgeAssetInfo.FileStem(name, owner), EscapeStrategy.None)
            : AssetDataPath.Create("BridgeBuilder", BridgeAssetInfo.FileStem(name, ""), EscapeStrategy.None);

    internal static string RelativePathFor(string name) =>
        PathFor(name).ToPath(new FileSystemDataSource.PathEscapePolicy()) + ".Prefab";

    // Only freshly generated resources, before publication. Native MoveTo targets another
    // database and deletes the source registration; it must not be used within one database.
    internal static void RelocateGenerated(AssetData asset, string owner, string category)
    {
        var database = asset.database;
        var original = asset.GetMeta();
        var oldId = asset.id;
        bool midMips = original.extension.Equals(".MidMips", StringComparison.OrdinalIgnoreCase);
        var folder = BridgeAssetInfo.OwnedDirectory(owner, category);
        // Native caches share a tag basename; distinguish them by unchanged asset identity.
        if (midMips) folder = Path.Combine(folder, oldId.guid.ToString());
        var path = AssetDataPath.Create(folder,
            midMips ? Path.GetFileNameWithoutExtension(original.path) : BridgeAssetInfo.FileStem(asset.name, owner), EscapeStrategy.None);
        var target = Path.Combine(database.rootPath,
            path.ToPath(new FileSystemDataSource.PathEscapePolicy()) + original.extension);
        if (Path.GetFullPath(original.path).Equals(Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase)) return;
        if (BridgeFileAccess.Exists(target) || BridgeFileAccess.Exists(target + ".cid"))
            throw new InvalidOperationException("Generated resource destination already exists: " + target);
        Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(target)!));
        File.Copy(BridgeFileAccess.Native(original.path), BridgeFileAccess.Native(target), false);
        try
        {
            File.Copy(BridgeFileAccess.Native(original.path + ".cid"), BridgeFileAccess.Native(target + ".cid"), false);
            database.dataSource.DeleteEntryFromDatabase(oldId);
            if (database.dataSource.Contains(oldId)) throw new InvalidOperationException("Could not detach generated resource: " + original.path);
            asset.id = database.dataSource.AddEntryFromDatabase(path, asset.GetType(), oldId);
            database.dataSource.SetTimestamp(asset.id, original.creationTime, original.lastAccessTime, original.lastWriteTime);
        }
        catch
        {
            // Preserve the only remaining payload if registration failed after detachment.
            if (!database.dataSource.Contains(oldId))
            {
                File.Copy(BridgeFileAccess.Native(target), BridgeFileAccess.Native(original.path), true);
                File.Copy(BridgeFileAccess.Native(target + ".cid"), BridgeFileAccess.Native(original.path + ".cid"), true);
                asset.id = database.dataSource.AddEntryFromDatabase(
                    AssetDataPath.Create(original.subPath, original.fileName, EscapeStrategy.None), asset.GetType(), oldId);
            }
            throw;
        }
    }

    internal sealed class CreationPlan
    {
        private readonly IReadOnlyList<PrefabCloneNode> _nodes;
        private readonly List<(PrefabBase Target, string Name, AssetDataPath Path)> _entries;

        internal CreationPlan(IReadOnlyList<PrefabCloneNode> nodes,
            List<(PrefabBase Target, string Name, AssetDataPath Path)> entries)
        {
            _nodes = nodes;
            _entries = entries;
        }

        internal int Save(PrefabSystem registry)
        {
            var ids = new HashSet<PrefabID>();
            foreach (var entry in _entries)
            {
                if (entry.Target.name != entry.Name) entry.Target.name = entry.Name;
                if (!ids.Add(entry.Target.GetPrefabID()))
                    throw new InvalidOperationException("Duplicate planned PrefabID: " + entry.Target.GetPrefabID());
            }
            foreach (var entry in _entries)
            {
                // The shared writer otherwise falls back to a path derived from the name.
                var asset = PrefabAssetExtensions.AddAsset(AssetDatabase.user, entry.Path, entry.Target);
                if (asset == null || !ReferenceEquals(entry.Target.asset, asset) || entry.Target.name != entry.Name)
                    throw new InvalidOperationException("Prefab did not retain its planned binding: " + entry.Name);
            }
            // Binding supplies the native hash. Re-read the complete IDs before serialization.
            ids.Clear();
            foreach (var entry in _entries)
            {
                var id = entry.Target.GetPrefabID();
                if (!ids.Add(id))
                    throw new InvalidOperationException("Duplicate registered PrefabID: " + id);
                if (registry.TryGetPrefab(id, out var existing) && !ReferenceEquals(existing, entry.Target))
                    throw new InvalidOperationException("PrefabID already registered to another object: " + id);
            }
            return new PrefabAssetWriter().Save(_nodes);
        }
    }

    internal static CreationPlan PlanNew(List<PrefabCloneNode> nodes, BridgeDeckProducts products,
        string gameRoot, string owner)
    {
        BridgeDeckProducts.RequireBoundNetworks(nodes, products);
        var seen = new HashSet<PrefabBase>(ReferenceEqualityComparer<PrefabBase>.Instance);
        bool Fresh(PrefabCloneNode n) => n.NeedsSave && n.ReplacementAsset == null && n.Target.asset == null;
        nodes.RemoveAll(n => Fresh(n) && !seen.Add(n.Target));

        var escape = new FileSystemDataSource.PathEscapePolicy();
        string Physical(AssetDataPath path) => Path.GetFullPath(Path.Combine(gameRoot, path.ToPath(escape) + ".Prefab"));
        var folder = BridgeAssetInfo.OwnedDirectory(owner, "Prefabs");
        var files = new HashSet<string>(BridgeFileAccess.PathComparer);
        var entries = new List<(PrefabBase Target, string Name, AssetDataPath Path)>();
        var children = new List<(PrefabBase Target, AssetDataPath Path, string File)>();
        var assignedNames = new HashSet<string>(StringComparer.Ordinal);

        void Reserve(PrefabBase target, string name, AssetDataPath path, string file)
        {
            if (!files.Add(file) || !files.Add(file + ".cid"))
                throw new BridgePathConflictException("Duplicate planned Prefab path: " + file);
            assignedNames.Add(name);
            entries.Add((target, name, path));
        }

        foreach (var node in nodes)
        {
            if (!Fresh(node)) continue;
            var target = node.Target;
            var path = PathFor(target.name);
            var file = Physical(path);
            if (ReferenceEquals(target, products.Main) || ReferenceEquals(target, products.Carried))
                Reserve(target, target.name, path, file);
            else
                children.Add((target, path, file));
        }

        // A generated X_0 takes priority over a natural X_0. Process the shorter
        // parent group first so a displaced group can allocate its own ranks.
        foreach (var group in children.GroupBy(c => c.File, BridgeFileAccess.PathComparer)
                     .OrderBy(g => g.Key.Length))
        {
            var first = group.First();
            if (group.Count() == 1 && !files.Contains(group.Key) && !assignedNames.Contains(first.Target.name))
            {
                Reserve(first.Target, first.Target.name, first.Path, first.File);
                continue;
            }

            // PrefabID has no native ordering. For equal type and name the URL segment
            // differs only by the optional hash. Stable ordering preserves exact ties.
            var ranked = group.Select(c => (c.Target, Id: c.Target.GetPrefabID()))
                .OrderBy(c => c.Target.GetType().Name, StringComparer.Ordinal)
                .ThenBy(c => c.Id.GetName(), StringComparer.Ordinal)
                .ThenBy(c => c.Id.ToUrlSegment(), StringComparer.Ordinal);
            int index = 0;
            foreach (var item in ranked)
            {
                var original = item.Id.GetName();
                if (!BridgeAssetInfo.TryFileOwner(original, out var token) ||
                    !token.Equals(owner, StringComparison.OrdinalIgnoreCase))
                    throw new BridgePathConflictException("Unexpected Prefab owner: " + original);
                string suffix = "_" + (index++).ToString(CultureInfo.InvariantCulture);
                // ShortName consumes a separator after an owner. Append the physical
                // suffix independently so a trailing owner cannot swallow its underscore.
                var stem = original.Equals(owner, StringComparison.OrdinalIgnoreCase)
                    ? "Bridge" : BridgeAssetInfo.FileStem(original, owner);
                var path = AssetDataPath.Create(folder, stem + suffix, EscapeStrategy.None);
                Reserve(item.Target, original + suffix, path, Physical(path));
            }
        }

        BridgeFileAccess.RequireOwnerWrite(gameRoot, owner, files);
        foreach (var file in files)
            if (BridgeFileAccess.Exists(file))
                throw new IOException("Prefab destination already exists: " + file);
        return new CreationPlan(nodes, entries);
    }

    // Existing owner edits, migration and the shared pack do not allocate new bridge roles.
    internal static int Save(IReadOnlyList<PrefabCloneNode> nodes)
    {
        BridgeDeckProducts.RequireBoundNetworks(nodes, null);
        foreach (var node in nodes)
            if (node.NeedsSave && node.ReplacementAsset == null && node.Target.asset == null)
                PrefabAssetExtensions.AddAsset(AssetDatabase.user, PathFor(node.Target.name), node.Target);
        // Existing assets retain identity/path until the backed-up file-only migration.
        return new PrefabAssetWriter().Save(nodes);
    }
}
