using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Colossal.IO.AssetDatabase;
using Game.Prefabs;

namespace BridgeBuilder.Runtime;

// Permanent generation runs synchronously. Resource producers nested inside native
// generation share this scope. Preview and existing-asset operations never open one.
internal sealed class BridgeDirectoryPlan : IDisposable
{
    [ThreadStatic] private static BridgeDirectoryPlan? _current;
    internal static BridgeDirectoryPlan? Current => _current;
    internal readonly string GameRoot;
    internal readonly string Owner;
    private readonly string _root;
    private readonly FileSystemDataSource.PathEscapePolicy _escape = new();
    private readonly Branch _tree = new();
    private readonly Dictionary<string, string> _locales = new(StringComparer.Ordinal);
    internal IReadOnlyDictionary<string, string> LocalePaths => _locales;
    internal const int MaxLeafLength = 255;

    internal sealed class Branch
    {
        internal readonly Dictionary<string, Branch> Folders = new(BridgeFileAccess.PathComparer);
        internal readonly Dictionary<string, Leaf> Files = new(BridgeFileAccess.PathComparer);
    }

    internal sealed class Leaf
    {
        internal readonly string File;
        internal readonly Branch Parent;
        internal bool Reserved;
        internal PrefabBase? Target;
        internal List<(PrefabBase Target, AssetDataPath Path)>? Pending;
        internal int NextSuffix;

        internal Leaf(string file, Branch parent) { File = file; Parent = parent; }
        internal void Prune()
        {
            if (!Reserved && Pending == null) Parent.Files.Remove(Path.GetFileName(File));
        }
    }

    internal BridgeDirectoryPlan(string game, string owner, IEnumerable<string> locales)
    {
        if (_current != null) throw new InvalidOperationException("Nested permanent creation.");
        GameRoot = Path.GetFullPath(BridgeFileAccess.Logical(game));
        Owner = owner;
        _root = Path.Combine(GameRoot, "ImportedData", owner);
        var paths = new List<string>();
        foreach (var locale in locales)
        {
            var file = Physical(BridgePrefabPersistence.ResourcePath(owner + "-" + locale, "Locales"), ".loc");
            Reserve(file);
            _locales.Add(locale, file);
            paths.Add(file);
            paths.Add(file + ".cid");
        }
        BridgeFileAccess.RequireOwnerWrite(GameRoot, owner, paths);
        _current = this;
    }

    public void Dispose()
    {
        if (ReferenceEquals(_current, this)) _current = null;
    }

    internal string Physical(AssetDataPath path, string extension) =>
        Path.GetFullPath(Path.Combine(GameRoot, path.ToPath(_escape) + extension));

    internal Leaf Lookup(string file)
    {
        file = Path.GetFullPath(BridgeFileAccess.Logical(file));
        if (!file.StartsWith(_root + Path.DirectorySeparatorChar, BridgeFileAccess.PathComparison))
            throw new IOException("Destination outside planned bridge directory: " + file);
        var parts = file.Substring(_root.Length + 1).Split(Path.DirectorySeparatorChar);
        var branch = _tree;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            var part = parts[i];
            if (branch.Files.ContainsKey(part)) throw new IOException("File blocks planned directory: " + file);
            if (!branch.Folders.TryGetValue(part, out var next))
                branch.Folders.Add(part, next = new Branch());
            branch = next;
        }
        var name = parts[parts.Length - 1];
        if (name.Length > MaxLeafLength) throw new PathTooLongException(file);
        if (branch.Folders.ContainsKey(name)) throw new IOException("Directory blocks planned file: " + file);
        if (!branch.Files.TryGetValue(name, out var leaf))
            branch.Files.Add(name, leaf = new Leaf(file, branch));
        return leaf;
    }

    internal void Reserve(string file) => Assign(Lookup(file), null);

    internal void Assign(Leaf leaf, PrefabBase? target)
    {
        var file = leaf.File;
        var sidecar = Lookup(file + ".cid");
        if (leaf.Reserved || sidecar.Reserved) throw new IOException("Duplicate bridge destination: " + file);
        if (BridgeFileAccess.Exists(file) || BridgeFileAccess.Exists(sidecar.File))
            throw new IOException((target == null ? "Bridge" : "Prefab") + " destination already exists: " + file);
        leaf.Target = target;
        leaf.Reserved = sidecar.Reserved = true;
    }

    internal AssetDataPath Resource(string folder, string stem, string extension, bool fixedName = false)
    {
        var path = AssetDataPath.Create(folder, stem, EscapeStrategy.None);
        var natural = Lookup(Physical(path, extension));
        var leaf = natural;
        while (!fixedName && leaf.Reserved)
        {
            var suffix = (natural.NextSuffix++).ToString(CultureInfo.InvariantCulture);
            path = AssetDataPath.Create(folder, stem + "_" + suffix, EscapeStrategy.None);
            leaf = Lookup(Physical(path, extension));
        }
        // Check new parents without enumerating all sibling owners per asset.
        BridgeFileAccess.RequireOrdinaryOwner(leaf.File, false, _root);
        Assign(leaf, null);
        return path;
    }
}
