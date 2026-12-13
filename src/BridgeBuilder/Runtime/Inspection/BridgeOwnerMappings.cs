using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static BridgeBuilder.Runtime.BridgeFileAccess;

namespace BridgeBuilder.Runtime;

// Replace only the outermost directory links *inside* an exact owner. Nested
// links in their targets are flattened into the copy, never edited in place.
internal sealed class BridgeOwnerMappings
{
    private const string Prefix = ".bridgebuilder-local-";
    private readonly string _game, _owner, _directory, _stage;
    private readonly List<(string Path, string Source)> _links = new();
    private readonly HashSet<string> _visited = new(PathComparer);
    private readonly Stack<string> _temporary = new();
    private readonly Stack<Action> _undo = new();
    private string? _failure;
    private string _destination = "";

    private BridgeOwnerMappings(string game, string directory)
    {
        _game = game;
        _directory = directory;
        _owner = Path.GetFileName(directory);
        // A sibling stays on the owner's parent volume, even if ImportedData
        // itself is a mapping. The staging name cannot be parsed as an owner.
        _stage = Path.Combine(Path.GetDirectoryName(directory)!, Prefix + _owner.Substring(1) + "~");
    }

    internal static HashSet<string> Run(string gameRoot, Action<string> invalidate, Action<string> error)
    {
        var game = Path.GetFullPath(Logical(gameRoot)).TrimEnd('\\', '/');
        var changed = new HashSet<string>(StringComparer.Ordinal);
        var pending = new List<BridgeOwnerMappings>();
        var roots = new[] { "ImportedData", "BridgeBuilder", "StreamingData~/VT" }
            .Select(area => Path.GetFullPath(Path.Combine(game, area))).ToArray();
        foreach (var root in roots)
        {
            if (!Exists(root)) continue;
            foreach (var entry in new DirectoryInfo(Native(root)).GetFileSystemInfos())
            {
                var owner = entry.Name;
                if (owner.StartsWith(Prefix, PathComparison) && owner.EndsWith("~", StringComparison.Ordinal)
                    && Guid.TryParseExact(owner.Substring(Prefix.Length, owner.Length - Prefix.Length - 1), "D", out var id))
                {
                    // Interrupted rename: neither the stage nor its saved links
                    // authorize a deletion or a new publication on a later load.
                    Fail("b" + id.ToString("D"), "Interrupted bridge directory conversion: " + entry.FullName);
                    continue;
                }
                if (!BridgeAssetInfo.IsPrefabName(owner) || BlockedOwner(owner)) continue;
                try
                {
                    if ((entry.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0) continue;
                    var plan = new BridgeOwnerMappings(game, Path.Combine(root, owner));
                    plan.Discover(plan._directory, entry.Attributes);
                    if (plan._links.Count != 0) pending.Add(plan);
                }
                catch (Exception e) { Fail(owner, e.Message); if (e is UnauthorizedAccessException) throw; }
            }
        }

        // Verify all links before changing the first one, so two owners sharing
        // an anonymous target cannot each become its sole apparent owner.
        foreach (var plan in pending)
        {
            if (BlockedOwner(plan._owner)) continue;
            try { plan.Preflight(); }
            catch (Exception e) { plan._failure = e.Message; if (e is UnauthorizedAccessException) throw; }
        }
        foreach (var plan in pending)
            if (plan._failure != null) Fail(plan._owner, plan._failure);

        foreach (var plan in pending)
        {
            if (BlockedOwner(plan._owner)) continue;
            invalidate(plan._owner);
            try { plan.Detach(); changed.Add(plan._owner); }
            catch (Exception e) { Fail(plan._owner, e.Message); if (e is UnauthorizedAccessException) throw; }
        }
        return changed;

        void Fail(string owner, string cause)
        {
            BlockMappedOwner(game, owner, roots.SelectMany(root => new[]
                { Path.Combine(root, owner), Path.Combine(root, Prefix + owner.Substring(1) + "~") }).ToArray(),
                BridgeMappingTarget.Local);
            invalidate(owner);
            error("Bridge directory retained and locked for this session UUID=" + owner + ": " + cause);
        }
    }

    private void Discover(string path, FileAttributes attributes)
    {
        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            if ((attributes & FileAttributes.Directory) == 0)
                throw new IOException("Linked asset file: " + path);
            _links.Add((path, BridgeMappingTarget.Local(path)));
            return;
        }
        foreach (var child in new DirectoryInfo(Native(path)).EnumerateFileSystemInfos())
            if ((child.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                Discover(Path.Combine(path, child.Name), child.Attributes);
    }

    private void Preflight()
    {
        // For a linked UUID the destination is its entry in the physical parent,
        // not the target of the link. Check both against Saves and other owners.
        _destination = Path.Combine(Physical(Path.GetDirectoryName(_directory)!), _owner);
        RequireIsolated(_game, new HashSet<string>(PathComparer) { _directory },
            _links.Select(link => link.Source).Concat(new[] { _destination }), BridgeMappingTarget.Local);
    }

    private void Detach()
    {
        if (Exists(_stage)) throw new IOException("Existing bridge directory stage: " + _stage);
        try
        {
            Create(_stage);
            for (int i = 0; i < _links.Count; i++)
            {
                var link = _links[i];
                Copy(link.Path, link.Source, Path.Combine(_stage, "new-" + i));
            }

            // All payloads are complete. A failure during either rename restores
            // the previous directory entry. The original targets remain intact.
            for (int i = 0; i < _links.Count; i++)
            {
                var link = _links[i];
                string saved = Path.Combine(_stage, "old-" + i);
                string ready = Path.Combine(_stage, "new-" + i);
                if (!BridgeMappingTarget.Local(link.Path).Equals(link.Source, PathComparison))
                    throw new IOException("Bridge mapping changed: " + link.Path);
                Move(link.Path, saved);
                Move(ready, link.Path);
            }
        }
        catch (Exception failure)
        {
            try
            {
                while (_undo.Count != 0) _undo.Pop()();
                while (_temporary.Count != 0)
                {
                    var path = _temporary.Pop();
                    if (!Exists(path)) continue;
                    if (!WithinPhysical(path, _stage)) throw new IOException("Stage escaped its directory: " + path);
                    if (Directory.Exists(Native(path))) Directory.Delete(Native(path), false);
                    else File.Delete(Native(path));
                }
            }
            catch (Exception rollback)
            {
                if (failure is UnauthorizedAccessException || rollback is UnauthorizedAccessException)
                    throw new BridgeRequiredFilePermissionException("restore bridge mapping", _stage, new AggregateException(failure, rollback));
                throw new IOException("Mapping rollback incomplete, retained " + _stage + ": " + failure.Message, rollback);
            }
            throw;
        }

        // Never call MovePayload or DeletePayload on a mapping. Both follow it.
        // Removing a verified directory link non-recursively unlinks only that entry.
        for (int i = 0; i < _links.Count; i++)
        {
            var saved = Native(Path.Combine(_stage, "old-" + i));
            if ((File.GetAttributes(saved) & FileAttributes.ReparsePoint) == 0)
                throw new IOException("Original link replaced: " + saved);
            Directory.Delete(saved, false);
        }
        Directory.Delete(Native(_stage), false);
    }

    private void Move(string source, string target)
    {
        Directory.Move(Native(source), Native(target));
        _undo.Push(() => Directory.Move(Native(target), Native(source)));
    }

    private void Create(string path)
    {
        if (Exists(path)) throw new IOException("Bridge staging path in use: " + path);
        Directory.CreateDirectory(Native(path));
        _temporary.Push(path);
    }

    private void Copy(string logical, string source, string target)
    {
        if (!_visited.Add(source) || WithinPhysical(Path.GetDirectoryName(_directory)!, source)
            || source.Equals(_destination, PathComparison)
            || source.StartsWith(_destination + Path.DirectorySeparatorChar, PathComparison))
            throw new IOException("Cyclic or shared bridge mapping: " + source);
        foreach (var name in source.Split(Path.DirectorySeparatorChar))
            if (BridgeAssetInfo.TryFileOwner(name, out var owner) && !owner.Equals(_owner, PathComparison))
                throw new IOException("Bridge directory belongs to a different owner: " + source);

        Create(target);
        var directory = new DirectoryInfo(Native(source));
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            string path = Path.Combine(source, entry.Name);
            string name = Path.Combine(logical, entry.Name);
            string to = Path.Combine(target, entry.Name);
            bool link = (entry.Attributes & FileAttributes.ReparsePoint) != 0;
            if ((entry.Attributes & FileAttributes.Directory) != 0)
            {
                if (link)
                {
                    path = BridgeMappingTarget.Local(path);
                    RequireIsolated(_game, new HashSet<string>(PathComparer) { _directory }, new[] { path }, BridgeMappingTarget.Local);
                }
                Copy(name, path, to);
                continue;
            }
            if (link) throw new IOException("Linked bridge file: " + path);
            RequirePayload(name, path);
            using (var input = OpenRead(path))
            using (var output = new FileStream(Native(to), FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                _temporary.Push(to);
                input.CopyTo(output);
                output.Flush(true);
            }
            // Deletion intent compares the original marker and creation times.
            File.SetCreationTimeUtc(Native(to), entry.CreationTimeUtc);
            File.SetLastWriteTimeUtc(Native(to), entry.LastWriteTimeUtc);
        }
        Directory.SetCreationTimeUtc(Native(target), directory.CreationTimeUtc);
        Directory.SetLastWriteTimeUtc(Native(target), directory.LastWriteTimeUtc);
    }

    private void RequirePayload(string logical, string source)
    {
        var filename = Path.GetFileName(logical);
        if (filename == ".bridgebuilderdeleted" && Path.GetDirectoryName(logical) == _directory
            && new FileInfo(Native(source)).Length == 0) return;
        if (filename == "BridgeCacheEdges.txt" && Path.GetDirectoryName(logical) == _directory) return;
        bool sidecar = filename.EndsWith(".cid", PathComparison);
        var payload = sidecar ? source.Substring(0, source.Length - 4) : source;
        var extension = Path.GetExtension(payload);
        // Generated appearance names can embed the previous source road's UUID.
        // A dedicated owner directory and the Prefab data establish ownership.
        if (BridgeAssetInfo.TryFileOwner(filename, out var other) && !other.Equals(_owner, PathComparison)
            && !(BridgeAssetInfo.AssetCategory(extension) == "Appearance" && filename.Contains("ImportedData_" + other + "_Dependencies_")))
            throw new IOException("Foreign bridge file: " + source);
        if ((BridgeAssetInfo.AssetCategory(extension) == null &&
            !(extension.Equals(".json", PathComparison) && BridgeAssetInfo.IsDependencyPath(logical, _owner)))
            || !Regular(payload) || !Regular(payload + ".cid"))
            throw new IOException("Unrecognized or incomplete mapped bridge file: " + source);
        if (sidecar)
        {
            if (!Guid.TryParseExact(ReadText(source).Trim(), "N", out var cid) || cid == Guid.Empty)
                throw new IOException("Invalid mapped asset identity: " + source);
            return;
        }
        if (extension.Equals(".Prefab", PathComparison) && !BridgeAssetInfo.IsDependencyPath(logical, _owner))
        {
            if (!BridgeSerializedReferences.TryRead(ReadText(payload), out var doc)
                || !BridgeAssetInfo.MatchesOwner(doc.Name, _owner))
                throw new IOException("Unidentified mapped bridge Prefab: " + source);
        }
        static bool Regular(string path) => Exists(path)
            && (File.GetAttributes(Native(path)) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0;
    }
}
