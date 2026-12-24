using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace BridgeBuilder.Runtime;

// Keep logical paths unprefixed for ownership comparisons; use extended paths only at the IO boundary.
// File.Exists/Directory.Exists hide access errors, which must never authorize asset retirement.
internal static class BridgeFileAccess
{
    internal static void MarkPermission(Exception error, string operation, string path)
    {
        if (!error.Data.Contains("CS2Mods.Shared.FilePermission"))
            error.Data["CS2Mods.Shared.FilePermission"] = operation + ": " + path;
    }

    internal static bool IsPermission(Exception error) =>
        error is UnauthorizedAccessException || (error is System.Security.SecurityException &&
            error.Data.Contains("CS2Mods.Shared.FilePermission"));

    internal static bool RequiredPermission(Exception error) =>
        error is BridgeRequiredFilePermissionException || error.Data.Contains("CS2Mods.Shared.FilePermission");

    internal static StringComparison PathComparison => Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    internal static StringComparer PathComparer => Path.DirectorySeparatorChar == '\\' ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    internal static string Logical(string path) => path.StartsWith(@"\\?\UNC\", PathComparison)
        ? @"\\" + path.Substring(8) : path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path.Substring(4) : path;
    internal static string Native(string path)
    {
        var full = Path.GetFullPath(path);
        if (Path.DirectorySeparatorChar != '\\' || full.StartsWith(@"\\?\", StringComparison.Ordinal)) return full;
        return full.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + full.Substring(2) : @"\\?\" + full;
    }

    [ThreadStatic] internal static int ReadFailures;

    // A mapping that could not be detached remains read-only for this mod session.
    // This is never deletion consent, and survives changes of world.
    private static readonly HashSet<string> Blocked = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> BlockedPaths = new(PathComparer);
    // A failed owner is no longer traversable. Its known physical targets must
    // still prevent another owner, the ledger or a backup from changing them.
    private static readonly HashSet<string> Retained = new(PathComparer);
    internal static bool BlockedOwner(string owner) { lock (Blocked) return Blocked.Contains(owner); }
    internal static void BlockOwner(string owner, params string[] paths)
    {
        lock (Blocked)
        {
            Blocked.Add(owner);
            BlockedPaths.UnionWith(paths);
        }
    }
    internal static void ResetBlockedOwners() { lock (Blocked) { Blocked.Clear(); BlockedPaths.Clear(); Retained.Clear(); } }

    internal static void BlockMappedOwner(string game, string owner, string[] paths, Func<string,string> localMapping)
    {
        var retained = new HashSet<string>(PathComparer);
        try
        {
            // A link to a whole namespace cannot claim or inventory every
            // unrelated owner on that drive. Retain specific targets only.
            var roots = paths.Select(p => Path.GetDirectoryName(p)!).Concat(new[] { game })
                .Distinct(PathComparer).Where(Exists).Select(Physical).ToArray();
            foreach (var path in paths)
                retained.UnionWith(PhysicalBoundaries(path, localMapping, roots));
        }
        finally
        {
            lock (Blocked)
            {
                Retained.UnionWith(retained);
                BlockOwner(owner, paths);
            }
        }
    }

    private static bool OverlapsRetained(string physical)
    {
        lock (Blocked)
        {
            if (Retained.Count == 0) return false;
            var full = physical.TrimEnd('\\', '/');
            foreach (var target in Retained)
                if (Inside(full, target) || Inside(target, full)) return true;
            return false;
        }
    }

    private static void RequireIndependent(string path)
    {
        lock (Blocked) if (Retained.Count == 0) return;
        if (OverlapsRetained(Physical(path)))
            throw new BridgePathConflictException("Payload overlaps an unresolved owner mapping: " + path);
    }

    private static bool AssetRoot(string root)
    {
        var name = Path.GetFileName(root);
        return name.Equals("ImportedData", PathComparison) || name.Equals("BridgeBuilder", PathComparison)
            || (name.Equals("VT", PathComparison) && string.Equals(Path.GetFileName(Path.GetDirectoryName(root)), "StreamingData~", PathComparison));
    }

    private static bool BlockedDirectory(string path)
    {
        lock (Blocked) return BlockedPaths.Contains(path);
    }

    // Only self-check can detach an owner mapping. Refuse late replacements
    // before any write, move or removal. Ancestors of an owner may stay mapped.
    internal static void RequireOrdinaryOwner(string path, bool tree, string? selected = null, HashSet<string>? checkedPaths = null)
    {
        var directories = new Stack<string>();
        for (string? current = Path.GetFullPath(Logical(path)); current != null; current = Path.GetDirectoryName(current))
        {
            directories.Push(current);
            var name = Path.GetFileName(current);
            if (selected != null ? !current.Equals(selected, PathComparison)
                : name.Length != 37 || name[0] != 'b' || !Guid.TryParseExact(name.Substring(1), "D", out _)) continue;
            var parent = Path.GetDirectoryName(current);
            if (parent == null || !AssetRoot(parent)) continue;
            if (BlockedOwner(name)) throw new BridgePathConflictException("Unresolved bridge directory mapping: " + name);
            while (directories.Count != 0)
            {
                var folder = directories.Pop();
                if (checkedPaths != null && !checkedPaths.Add(folder)) continue;
                if (!Exists(folder)) return;
                if ((File.GetAttributes(Native(folder)) & FileAttributes.ReparsePoint) != 0)
                    throw new BridgePathConflictException("Bridge mapping requires self-check: " + folder);
            }
            if (tree && Directory.Exists(Native(path)) && HasNestedLinks(path, new HashSet<string>(PathComparer)))
                throw new BridgePathConflictException("Bridge mapping requires self-check: " + path);
            return;
        }
    }

    internal static bool Exists(string path)
    {
        try { File.GetAttributes(Native(path)); return true; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
        catch (Exception error) when (error is UnauthorizedAccessException or System.Security.SecurityException)
        { MarkPermission(error, "read", path); throw; }
        catch { ReadFailures++; throw; }
    }
    internal static string ReadText(string path)
    {
        try { return File.ReadAllText(Native(path)); }
        catch (Exception error) when (error is UnauthorizedAccessException or System.Security.SecurityException)
        { MarkPermission(error, "read", path); throw; }
        catch { ReadFailures++; throw; }
    }
    internal static byte[] ReadBytes(string path)
    {
        try { return File.ReadAllBytes(Native(path)); }
        catch (Exception error) when (error is UnauthorizedAccessException or System.Security.SecurityException)
        { MarkPermission(error, "read", path); throw; }
        catch { ReadFailures++; throw; }
    }
    internal static FileStream OpenRead(string path)
    {
        try { return File.OpenRead(Native(path)); }
        catch (Exception error) when (error is UnauthorizedAccessException or System.Security.SecurityException)
        { MarkPermission(error, "read", path); throw; }
        catch { ReadFailures++; throw; }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, StringBuilder name, uint size, uint flags);
    [DllImport("libc", SetLastError = true)] private static extern IntPtr realpath(string path, IntPtr buffer);
    [DllImport("libc")] private static extern void free(IntPtr pointer);

    // Resolve existing ancestors too, so destinations below a mapped parent compare correctly.
    internal static string Physical(string path)
    {
        var full = Path.GetFullPath(Logical(path));
        if (!Exists(full))
        {
            var parent = Path.GetDirectoryName(full);
            if (parent == null) return full;
            return Path.Combine(Physical(parent), Path.GetFileName(full));
        }
        if (Path.DirectorySeparatorChar == '\\')
        {
            using var handle = CreateFileW(Native(full), 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero);
            if (handle.IsInvalid) ThrowNativePathError(full);
            var buffer = new StringBuilder(512);
            uint size = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, 0);
            if (size == 0) ThrowNativePathError(full);
            if (size >= buffer.Capacity)
            {
                buffer = new StringBuilder(checked((int)size + 1));
                if (GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, 0) == 0) ThrowNativePathError(full);
            }
            return Logical(buffer.ToString());
        }
        var resolved = realpath(full, IntPtr.Zero);
        if (resolved == IntPtr.Zero) throw new IOException("Cannot resolve mapped path: " + full, new Win32Exception(Marshal.GetLastWin32Error()));
        try { return Marshal.PtrToStringAnsi(resolved)!; } finally { free(resolved); }
    }

    internal static void ThrowNativePathError(string path)
    {
        int code = Marshal.GetLastWin32Error(); var cause = new Win32Exception(code);
        if (code == 5) throw new BridgeRequiredFilePermissionException("read", path, cause);
        throw new IOException("Cannot resolve mapped path: " + path, cause);
    }
    internal static bool SamePath(string a, string b) => string.Equals(Physical(a).TrimEnd('\\','/'), Physical(b).TrimEnd('\\','/'), PathComparison);
    internal static bool WithinPhysical(string path, string root)
    {
        string a = Physical(path).TrimEnd('\\','/'), b = Physical(root).TrimEnd('\\','/');
        return Inside(a, b);
    }
    private static bool Inside(string path, string root) => path.Equals(root, PathComparison)
        || path.StartsWith(root + Path.DirectorySeparatorChar, PathComparison);

    // Validate the entire write set before taking a backup or changing the native database.
    // Mappings outside an owner remain supported.
    internal static void RequireOwnerWrite(string gameRoot, string owner, IEnumerable<string> paths) =>
        RequireOwnerPaths(gameRoot, owner, paths, false);

    internal static void RequireOwnerRemoval(string gameRoot, string owner, IEnumerable<string> paths) =>
        RequireOwnerPaths(gameRoot, owner, paths, true);

    private static void RequireOwnerPaths(string gameRoot, string owner, IEnumerable<string> paths, bool remove)
    {
        if (BlockedOwner(owner)) throw new BridgePathConflictException("Unresolved bridge directory mapping: " + owner);
        if (string.IsNullOrEmpty(owner) || owner.Length != 37 || owner[0] != 'b' || !Guid.TryParseExact(owner.Substring(1), "D", out _))
            throw new BridgePathConflictException("Invalid bridge owner.");
        string game = Path.GetFullPath(Logical(gameRoot)).TrimEnd('\\', '/');
        var roots = new[] { Path.Combine(game, "ImportedData"), Path.Combine(game, "BridgeBuilder"),
            Path.Combine(game, "StreamingData~", "VT") };
        var selected = new HashSet<string>(PathComparer);
        var scopes = new HashSet<string>(PathComparer);
        var checkedParents = new HashSet<string>(PathComparer);
        foreach (string path in paths)
        {
            string full = Path.GetFullPath(Logical(path)).TrimEnd('\\', '/');
            if (!Inside(full, game)) full = LogicalUnder(full, game);
            string? root = roots.FirstOrDefault(r => full.StartsWith(r + Path.DirectorySeparatorChar, PathComparison));
            if (root == null) throw new BridgePathConflictException("Asset is outside bridge storage: " + path);
            // Historical layouts use UUID-bearing top-level filenames or directories.
            // A matching filename inside another road's directory never grants ownership.
            string entry = full.Substring(root.Length + 1).Split(Path.DirectorySeparatorChar)[0];
            if (entry.IndexOf(owner, StringComparison.OrdinalIgnoreCase) < 0)
                throw new BridgePathConflictException("Asset is outside the selected owner: " + path);
            // A legacy name may include an embedded UUID. Two different owner
            // tokens in that same top-level entry do not grant either one a write.
            for (int i = 0; i <= entry.Length - owner.Length; i++)
                if ((entry[i] == 'b' || entry[i] == 'B')
                    && Guid.TryParseExact(entry.Substring(i + 1, 36), "D", out _)
                    && string.Compare(entry, i, owner, 0, owner.Length, StringComparison.OrdinalIgnoreCase) != 0)
                    throw new BridgePathConflictException("Conflicting bridge owners in asset name: " + entry);
            string first = Path.Combine(root, entry);
            // UUID-bearing legacy entries are not self-check conversion roots.
            // Their links likewise confer no ownership of the external payload.
            RequireOrdinaryOwner(full, remove, first, checkedParents);
            if (selected.Add(first)) scopes.Add(Physical(first));
            if (!remove && Directory.Exists(Native(full)))
                throw new BridgePathConflictException("Asset write target is a directory: " + path);
        }
        if (selected.Count != 0) RequireIsolated(game, selected, scopes);
    }

    internal static void RequirePackWrite(string gameRoot, string packName)
    {
        if (string.IsNullOrEmpty(packName) || Path.GetFileName(packName) != packName || packName == "." || packName == "..")
            throw new BridgePathConflictException("Invalid asset pack name.");
        var game = Path.GetFullPath(Logical(gameRoot)).TrimEnd('\\', '/');
        var folder = Path.Combine(game, "ImportedData", packName);
        var payload = Path.Combine(folder, packName + ".Prefab");
        foreach (var file in new[] { payload, payload + ".cid" })
            if (Exists(file) && (File.GetAttributes(Native(file)) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                throw new BridgePathConflictException("Pack asset is not a regular file: " + file);
        RequireIsolated(game, new HashSet<string>(PathComparer) { folder }, new[] { Physical(folder) });
    }

    internal static void RequireLedgerLocation(string gameRoot, string ledger)
    {
        string game = Path.GetFullPath(Logical(gameRoot)).TrimEnd('\\', '/');
        string folder = Path.GetFullPath(Logical(ledger));
        for (string? dir = folder; dir != null && Inside(dir, game); dir = Path.GetDirectoryName(dir))
            if (Exists(dir) && !Directory.Exists(Native(dir)))
                throw new BridgePathConflictException("Deletion ledger path is blocked by a file: " + dir);
        RequireIsolated(game, new HashSet<string>(PathComparer) { folder }, new[] { Physical(folder) });
    }

    private static readonly string[] ProtectedStorage =
        { "ImportedData", "BridgeBuilder", "StreamingData~", "Saves", "ModsSettings", "ModsData", "Mods" };

    // Only the selected logical entries grant access. Check other namespaces in both
    // directions: Saves itself can map into an otherwise ordinary owner directory.
    internal static void RequireIsolated(string game, HashSet<string> selected, IEnumerable<string> physicalPaths,
        Func<string, string>? localMapping = null)
    {
        var scopes = physicalPaths.Select(p => p.TrimEnd('\\', '/')).Distinct(PathComparer).ToArray();
        if (scopes.Any(OverlapsRetained))
            throw new BridgePathConflictException("Bridge payload overlaps an unresolved owner mapping.");
        void RejectOverlap(string boundary, bool ancestor)
        {
            string other = boundary.TrimEnd('\\', '/');
            if (scopes.Any(p => Inside(other, p) || (!ancestor && Inside(p, other))))
                throw new BridgePathConflictException("Bridge payload overlaps protected storage: " + boundary);
        }
        void Check(string parent)
        {
            RejectOverlap(Physical(parent), true);
            if (!Directory.Exists(Native(parent))) return;
            foreach (string child in Directory.GetDirectories(Native(parent)))
            {
                string directory = Logical(child);
                if (selected.Contains(directory)) continue;
                if (selected.Any(entry => Inside(entry, directory)))
                {
                    Check(directory);
                    continue;
                }
                // Only inspect nested mappings in game storage namespaces, never
                // traverse unrelated caches and logs when checking a mutation.
                if (parent.Equals(game, PathComparison) && !ProtectedStorage.Contains(Path.GetFileName(directory), PathComparer))
                {
                    RejectOverlap(Physical(directory), false);
                    continue;
                }
                foreach (string boundary in PhysicalBoundaries(directory, localMapping)) RejectOverlap(boundary, false);
            }
        }
        Check(game);
    }
    internal static string ImportedPath(string gameRoot, string path)
    {
        if (path.StartsWith("ImportedData/", PathComparison) || path.StartsWith("ImportedData\\", PathComparison))
            path = Path.Combine(gameRoot, path);
        return LogicalUnder(path, Path.Combine(gameRoot, "ImportedData"));
    }

    internal static string LogicalUnder(string path, string root)
    {
        string full = Path.GetFullPath(Logical(path)), logicalRoot = Path.GetFullPath(Logical(root)).TrimEnd('\\','/');
        if (full.Equals(logicalRoot, PathComparison) || full.StartsWith(logicalRoot + Path.DirectorySeparatorChar, PathComparison)) return full;
        string physical = Physical(full), physicalRoot = Physical(logicalRoot).TrimEnd('\\','/');
        if (physical.Equals(physicalRoot, PathComparison)) return logicalRoot;
        if (physical.StartsWith(physicalRoot + Path.DirectorySeparatorChar, PathComparison)) return logicalRoot + physical.Substring(physicalRoot.Length);
        if (Directory.Exists(Native(logicalRoot)))
        {
            string? match = null;
            // Resolve only asset namespaces when the caller supplies the game root.
            var roots = Directory.Exists(Native(Path.Combine(logicalRoot, "ImportedData")))
                ? new[] { Path.Combine(logicalRoot, "ImportedData"), Path.Combine(logicalRoot, "BridgeBuilder"), Path.Combine(logicalRoot, "StreamingData~", "VT") }.Where(p => Directory.Exists(Native(p)))
                : new[] { logicalRoot }.AsEnumerable();
            foreach (string directory in roots.SelectMany(Directories))
            {
                string target = Physical(directory).TrimEnd('\\','/');
                if (!physical.Equals(target, PathComparison) && !physical.StartsWith(target + Path.DirectorySeparatorChar, PathComparison)) continue;
                string candidate = directory + physical.Substring(target.Length);
                if (match != null && !match.Equals(candidate, PathComparison))
                    throw new BridgePathConflictException("Ambiguous mapped asset path: " + path);
                match = candidate;
            }
            if (match != null) return match;
        }
        return full;
    }
    internal static IEnumerable<string> Directories(string root) => Directories(root, new HashSet<string>(PathComparer));
    private static IEnumerable<string> Directories(string root, HashSet<string> ancestors)
    {
        if (BlockedDirectory(root)) yield break;
        if (!Directory.Exists(Native(root))) yield break;
        string physical;
        try { physical = Physical(root); }
        catch (IOException error) when (MissingTarget(error) && (File.GetAttributes(Native(root)) & FileAttributes.ReparsePoint) != 0) { yield break; }
        Enter(root, ancestors);
        try
        {
            yield return root;
            foreach (string child in Directory.GetDirectories(Native(root)))
                foreach (string directory in Directories(Logical(child), ancestors)) yield return directory;
        }
        finally { ancestors.Remove(physical); }
    }
    // Inventory only directory mapping boundaries, not payload files. Unrelated inaccessible
    // descendants are not evidence against a selected owner; its own traversal remains strict.
    private static IEnumerable<string> PhysicalBoundaries(string root, Func<string, string>? localMapping = null,
        string[]? sharedRoots = null)
    {
        root = Path.GetFullPath(Logical(root)).TrimEnd('\\', '/');
        var boundaries = new HashSet<string>(PathComparer);
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(Native(root)));
        while (pending.Count != 0)
        {
            var current = pending.Pop();
            string path = Logical(current.FullName);
            if (BlockedDirectory(path)) continue;
            string? boundary = null;
            try
            {
                var attributes = current.Attributes;
                if (attributes == (FileAttributes)(-1)) continue;
                // Use directory enumeration attributes. Resolve only mapping
                // boundaries, avoiding a native handle per ordinary directory.
                bool mapped = (attributes & FileAttributes.ReparsePoint) != 0;
                if (path.Equals(root, PathComparison) || mapped)
                {
                    var target = mapped && localMapping != null ? localMapping(path) : Physical(path);
                    target = target.TrimEnd('\\', '/');
                    if (!boundaries.Add(target) || (sharedRoots != null && sharedRoots.Any(p => Inside(p, target)))) continue;
                    boundary = target;
                }
                foreach (var child in current.GetDirectories()) pending.Push(child);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            if (boundary != null) yield return boundary;
        }
    }
    internal static bool WithinAssetStorage(string path, string gameRoot)
    {
        string full = Physical(path).TrimEnd('\\', '/');
        if (Inside(full, Physical(gameRoot).TrimEnd('\\', '/')) || OverlapsRetained(full)) return true;
        foreach (string name in ProtectedStorage)
        {
            string root = Path.Combine(gameRoot, name);
            if (!Directory.Exists(Native(root))) continue;
            foreach (string boundary in PhysicalBoundaries(root))
                if (Inside(full, boundary)) return true;
        }
        return false;
    }
    internal static bool WithinTree(string path, string root) => Directory.Exists(Native(root))
        ? Directories(root).Any(directory => WithinPhysical(path, directory)) : WithinPhysical(path, root);
    private static bool MissingTarget(IOException error) => error.InnerException is Win32Exception native && (native.NativeErrorCode == 2 || native.NativeErrorCode == 3);
    private static void Enter(string directory, HashSet<string> ancestors)
    {
        if (!ancestors.Add(Physical(directory))) throw new BridgePathConflictException("Directory mapping cycle: " + directory);
    }
    // Optional roots can be absent. Once enumeration starts, propagate access errors
    // and disappearing descendants instead of silently building a partial snapshot.
    internal static IEnumerable<string> EnumerateFiles(string directory) =>
        Exists(directory) ? EnumerateFiles(directory, new HashSet<string>(PathComparer)) : Enumerable.Empty<string>();
    private static IEnumerable<string> EnumerateFiles(string directory, HashSet<string> ancestors)
    {
        if (BlockedDirectory(directory)) yield break;
        string physical = Physical(directory);
        if (!ancestors.Add(physical)) throw new BridgePathConflictException("Directory mapping cycle: " + directory);
        try
        {
            foreach (var child in Directory.EnumerateFileSystemEntries(Native(directory)))
            {
                if ((File.GetAttributes(child) & FileAttributes.Directory) == 0) yield return Logical(child);
                else foreach (var file in EnumerateFiles(Logical(child), ancestors)) yield return file;
            }
        }
        finally { ancestors.Remove(physical); }
    }

    internal static void DeletePayload(string path, Action? changed = null, string? lastEntry = null)
    {
        RequireOrdinaryOwner(path, true);
        RequireIndependent(path);
        if (Directory.Exists(Native(path))) _ = Directories(path).ToArray(); // Validate cycles before mutation.
        DeletePayload(path, new HashSet<string>(PathComparer), changed, lastEntry);
    }
    private static void DeletePayload(string path, HashSet<string> ancestors, Action? changed, string? lastEntry = null)
    {
        if (!Exists(path)) return;
        var attributes = File.GetAttributes(Native(path));
        bool link = (attributes & FileAttributes.ReparsePoint) != 0;
        if (link) RequireOrdinaryOwner(path, false); // A link may have appeared since preflight.
        // A sibling logical route can point at a payload already removed by this operation.
        if (link && !Directory.Exists(Native(path)) && !File.Exists(Native(path)))
        {
            if ((attributes & FileAttributes.Directory) != 0) Directory.Delete(Native(path), false); else File.Delete(Native(path));
            changed?.Invoke(); return;
        }
        string physical;
        try { physical = Physical(path); }
        catch (IOException error) when (link && MissingTarget(error))
        {
            if ((attributes & FileAttributes.Directory) != 0) Directory.Delete(Native(path), false); else File.Delete(Native(path));
            changed?.Invoke(); return;
        }
        if (Directory.Exists(Native(path)))
        {
            Enter(path, ancestors);
            try
            {
                var children = Directory.GetFileSystemEntries(Native(path));
                if (lastEntry != null)
                    children = children.OrderBy(p => Path.GetFileName(p).Equals(lastEntry, PathComparison)).ToArray();
                foreach (string child in children) DeletePayload(Logical(child), ancestors, changed);
                Directory.Delete(Native(physical), false); changed?.Invoke();
            }
            finally { ancestors.Remove(physical); }
            if (link) Directory.Delete(Native(path), false);
        }
        else
        {
            // Directory mappings relocate the owned tree. A file symlink can instead
            // name another owner's file. Remove only the selected directory entry.
            File.Delete(Native(path)); changed?.Invoke();
        }
    }

    // Copy a complete independent payload before any source deletion. No links enter a backup.
    internal static void MovePayload(string source, string destination, Action? changed = null)
    {
        RequireOrdinaryOwner(source, true);
        RequireOrdinaryOwner(destination, false);
        RequireIndependent(source);
        RequireIndependent(destination);
        if (SamePath(source, destination)) return;
        if (Directory.Exists(Native(source)) && WithinTree(destination, source))
            throw new BridgePathConflictException("Move destination is inside the source payload: " + destination);
        if (Exists(destination)) throw new BridgePathConflictException("Move destination already exists: " + destination);
        Directory.CreateDirectory(Native(Path.GetDirectoryName(destination)!));
        string from = Physical(source), to = Physical(destination);
        bool directory = Directory.Exists(Native(source));
        bool linked = (File.GetAttributes(Native(source)) & FileAttributes.ReparsePoint) != 0;
        if (linked) RequireOrdinaryOwner(source, false);
        // Native rename is retained for trees without nested mappings on the same resolved volume.
        bool nested = directory && HasNestedLinks(source, new HashSet<string>(PathComparer));
        if (!nested && (!linked || directory) && string.Equals(Path.GetPathRoot(from), Path.GetPathRoot(to), PathComparison))
        {
            try
            {
                if (directory) Directory.Move(Native(from), Native(to)); else File.Move(Native(from), Native(to));
                changed?.Invoke();
                if (linked) { if (directory) Directory.Delete(Native(source), false); else File.Delete(Native(source)); }
                return;
            }
            catch (IOException error) when ((error.HResult & 0xffff) == (Path.DirectorySeparatorChar == '\\' ? 17 : 18)) { } // ERROR_NOT_SAME_DEVICE (mounted volume).

        }
        CopyPayload(source, destination, new HashSet<string>(PathComparer));
        DeletePayload(source, changed);
    }
    internal static bool HasNestedLinks(string directory, HashSet<string> ancestors)
    {
        string physical = Physical(directory); Enter(directory, ancestors);
        try
        {
            foreach (string child in Directory.GetFileSystemEntries(Native(directory)))
            {
                if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0) return true;
                if (Directory.Exists(child) && HasNestedLinks(Logical(child), ancestors)) return true;
            }
            return false;
        }
        finally { ancestors.Remove(physical); }
    }
    private static void CopyPayload(string source, string destination, HashSet<string> ancestors)
    {
        if (!Directory.Exists(Native(source))) { File.Copy(Native(source), Native(destination), false); return; }
        string physical = Physical(source); Enter(source, ancestors);
        try
        {
            Directory.CreateDirectory(Native(destination));
            foreach (string child in Directory.GetFileSystemEntries(Native(source)))
                CopyPayload(Logical(child), Path.Combine(destination, Path.GetFileName(child)), ancestors);
            Directory.SetLastWriteTimeUtc(Native(destination), Directory.GetLastWriteTimeUtc(Native(source)));
        }
        finally { ancestors.Remove(physical); }
    }

}

// A rejected path cannot authorize a mutation or prove that its contents are corrupt.
// Keep these checks distinct from system I/O failures and malformed asset data.
internal sealed class BridgePathConflictException : InvalidOperationException
{
    internal BridgePathConflictException(string message) : base(message) { }
}

internal sealed class BridgeRequiredFilePermissionException : UnauthorizedAccessException
{
    internal BridgeRequiredFilePermissionException(string operation, string path, Exception cause)
        : base("Bridge Builder requires " + operation + " permission: " + path + "; " + cause.Message, cause) { }
}
