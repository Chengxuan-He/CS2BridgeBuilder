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
                name.Equals(owner, StringComparison.OrdinalIgnoreCase) ? "Bridge" : BridgeDirectoryPlan.Stem(BridgeAssetInfo.FileStem(name, owner), ".Prefab"), EscapeStrategy.None);
        return AssetImportPipeline.GetPath(null, name, name, DataType.Prefab, AssetDatabase.user, false);
    }

    internal static AssetDataPath ResourcePath(string name, string category, string? extension = null)
    {
        bool owned = BridgeAssetInfo.TryFileOwner(name, out var owner);
        var folder = owned ? BridgeAssetInfo.OwnedDirectory(owner, category) : "BridgeBuilder";
        var stem = BridgeAssetInfo.FileStem(name, owner);
        if (extension != null && BridgeDirectoryPlan.Current is { } plan)
            return plan.Resource(folder, stem, extension);
        return AssetDataPath.Create(folder, stem, EscapeStrategy.None);
    }

    internal static AssetDataPath CachePath(string folder, string tag) =>
        BridgeDirectoryPlan.Current?.Resource(folder, tag, ".MidMips", fixedName: true)
            ?? AssetDataPath.Create(folder, tag, EscapeStrategy.None);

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
        var stem = midMips ? Path.GetFileNameWithoutExtension(original.path) : BridgeAssetInfo.FileStem(asset.name, owner);
        string Destination(AssetDataPath value) => Path.Combine(database.rootPath,
            value.ToPath(new FileSystemDataSource.PathEscapePolicy()) + original.extension);
        var path = AssetDataPath.Create(folder, stem, EscapeStrategy.None);
        var target = Destination(path);
        if (Path.GetFullPath(original.path).Equals(Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase)) return;
        if (BridgeDirectoryPlan.Current is { } directory)
        {
            path = directory.Resource(folder, stem, original.extension, fixedName: midMips);
            target = Destination(path);
        }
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
        BridgeDirectoryPlan directory)
    {
        var owner = directory.Owner;
        BridgeDeckProducts.RequireBoundNetworks(nodes, products);
        var seen = new HashSet<PrefabBase>(ReferenceEqualityComparer<PrefabBase>.Instance);
        bool Fresh(PrefabCloneNode n) => n.NeedsSave && n.ReplacementAsset == null && n.Target.asset == null;
        nodes.RemoveAll(n => Fresh(n) && !seen.Add(n.Target));

        var folder = BridgeAssetInfo.OwnedDirectory(owner, "Prefabs");
        BridgeDirectoryPlan.Leaf Destination(AssetDataPath path) =>
            directory.Lookup(directory.Physical(path, ".Prefab"));
        var files = new List<string>();
        var entries = new List<(PrefabBase Target, string Name, AssetDataPath Path)>();
        var buckets = new List<BridgeDirectoryPlan.Leaf>?[BridgeDirectoryPlan.MaxLeafLength + 1];
        var assignedNames = new HashSet<string>(StringComparer.Ordinal);

        void Reserve(PrefabBase target, string name, AssetDataPath path, BridgeDirectoryPlan.Leaf leaf)
        {
            directory.Assign(leaf, target);
            files.Add(leaf.File);
            files.Add(leaf.File + ".cid");
            assignedNames.Add(name);
            entries.Add((target, name, path));
        }

        foreach (var node in nodes)
        {
            if (!Fresh(node)) continue;
            var target = node.Target;
            var path = PathFor(target.name);
            var leaf = Destination(path);
            if (ReferenceEquals(target, products.Main) || ReferenceEquals(target, products.Carried))
            {
                Reserve(target, target.name, path, leaf);
                continue;
            }
            if (leaf.Pending == null)
            {
                leaf.Pending = new List<(PrefabBase, AssetDataPath)>();
                int length = Path.GetFileName(leaf.File).Length;
                (buckets[length] ??= new List<BridgeDirectoryPlan.Leaf>()).Add(leaf);
            }
            leaf.Pending.Add((target, path));
        }

        // Suffixes only increase length. A destination's natural claimants are
        // already in a later bucket, so a cascade never needs a tree rescan.
        foreach (var bucket in buckets)
        {
            if (bucket == null) continue;
            foreach (var leaf in bucket) Resolve(leaf);
        }

        void Resolve(BridgeDirectoryPlan.Leaf leaf)
        {
            var group = leaf.Pending!;
            leaf.Pending = null;
            var first = group[0];
            if (group.Count == 1 && !leaf.Reserved && !assignedNames.Contains(first.Target.name))
            {
                Reserve(first.Target, first.Target.name, first.Path, leaf);
                return;
            }
            leaf.Prune();
            if (group.Count == 1)
            {
                AssignRank(first.Target, first.Target.GetPrefabID().GetName(), 0);
                return;
            }

            // PrefabID has no native ordering. For equal type and name the URL segment
            // differs only by the optional hash. Stable ordering preserves exact ties.
            var ranked = group.Select(c => (c.Target, Id: c.Target.GetPrefabID()))
                .OrderBy(c => c.Target.GetType().Name, StringComparer.Ordinal)
                .ThenBy(c => c.Id.GetName(), StringComparer.Ordinal)
                .ThenBy(c => c.Id.ToUrlSegment(), StringComparer.Ordinal);
            int index = 0;
            foreach (var item in ranked) AssignRank(item.Target, item.Id.GetName(), index++);
        }

        void AssignRank(PrefabBase target, string original, int rank)
        {
            if (!BridgeAssetInfo.TryFileOwner(original, out var token) ||
                !token.Equals(owner, StringComparison.OrdinalIgnoreCase))
                throw new BridgePathConflictException("Unexpected Prefab owner: " + original);
            string suffix = "_" + rank.ToString(CultureInfo.InvariantCulture);
            // ShortName consumes a separator after an owner. Append the physical
            // suffix independently so a trailing owner cannot swallow its underscore.
            var stem = original.Equals(owner, StringComparison.OrdinalIgnoreCase)
                ? "Bridge" : BridgeAssetInfo.FileStem(original, owner);
            while (true)
            {
                var path = AssetDataPath.Create(folder, BridgeDirectoryPlan.Stem(stem + suffix, ".Prefab"), EscapeStrategy.None);
                var destination = Destination(path);
                if (!destination.Reserved && !assignedNames.Contains(original + suffix))
                {
                    Reserve(target, original + suffix, path, destination);
                    break;
                }
                destination.Prune();
                suffix += "_0";
            }
        }

        BridgeFileAccess.RequireOwnerWrite(directory.GameRoot, owner, files);
        if (entries.Count != seen.Count) throw new InvalidOperationException("Incomplete Prefab directory plan.");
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
