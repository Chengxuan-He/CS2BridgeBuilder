using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace BridgeBuilder.Runtime;

internal static class BridgeZipExport
{
    internal static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BridgeBuilder", "Exports");

    internal static string DefaultFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).TrimEnd(' ', '.');
        return (safe.Length == 0 ? "Bridge" : safe) + ".zip";
    }

    internal static bool HasOverlongName(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(name => (Path.DirectorySeparatorChar == '\\' ? name.Length : Encoding.UTF8.GetByteCount(name)) > 255);

    internal sealed class InvalidRootCidException : IOException
    {
        internal InvalidRootCidException(string path) : base(path) { }
    }

    internal static bool IsValidFolderName(string folder) =>
        !(string.IsNullOrWhiteSpace(folder) || folder.Length > 255
            || folder == "." || folder == ".."
            || folder.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || folder.Contains("/") || folder.Contains("\\") || folder.EndsWith(" ") || folder.EndsWith(".")
            || Regex.IsMatch(folder, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?:\.|$)", RegexOptions.IgnoreCase));

    // Register on the confirming thread, before the worker can be delayed in the queue.
    // The short final publication and the start of any owner mutation are serialized.
    private static readonly HashSet<Export> Active = new();

    internal static void Invalidate(string owner)
    {
        lock (Active) Active.RemoveWhere(item =>
        {
            if (!item.Owners.Contains(owner)) return false;
            item.InvalidatedOwner = owner;
            return true;
        });
    }

    internal static void InvalidateAll()
    {
        lock (Active) Active.Clear();
    }

    private const string ContextKey = "BridgeBuilder.Export";
    internal static void Describe(Exception failure, string stage, int count, string? source)
    {
        try
        {
            // Attach only on failure, retaining native exception types and stack traces.
            var owner = source == null ? "(batch)" : Path.GetFileName(source);
            failure.Data[ContextKey] = $"stage={stage}; selected={count}; owner={owner}";
        }
        catch (Exception) { /* A read-only exception must still reach the original handler. */ }
    }

    internal static string FailureContext(Exception error)
    {
        try { return error.Data[ContextKey] as string ?? "stage=selection-or-path"; }
        catch (Exception) { return "stage=unknown"; }
    }

    internal sealed class Export : IDisposable
    {
        private readonly string[] _sources;
        private readonly bool _batch;
        internal string? InvalidatedOwner;
        internal string Stage = "destination";
        internal string? Source;
        internal string Track(string stage, string source)
        {
            Stage = stage;
            Source = source;
            return source;
        }
        internal void Shared(string stage)
        {
            Stage = stage;
            Source = null;
        }
        private void Cancel()
        {
            Shared("source-changed");
            Source = InvalidatedOwner;
            throw new OperationCanceledException();
        }
        internal readonly HashSet<string> Owners = new(StringComparer.OrdinalIgnoreCase);
        internal Export(string source) : this(new[] { source }, false) { }
        internal Export(string[] sources, bool batch = true)
        {
            if (sources.Length == 0 || (!batch && sources.Length != 1)) throw new ArgumentException("Invalid export selection.");
            _batch = batch;
            _sources = new string[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                try
                {
                    var source = Path.GetFullPath(sources[i]).TrimEnd(Path.DirectorySeparatorChar);
                    _sources[i] = source;
                    var id = Path.GetFileName(source);
                    if (!Owners.Add(id) || (batch && (id.Length != 37 || id[0] != 'b' || !Guid.TryParseExact(id.Substring(1), "D", out _))))
                        throw new BridgePathConflictException("Invalid bridge directory.");
                    if (BridgeFileAccess.BlockedOwner(id)) throw new OperationCanceledException();
                }
                catch (Exception error) { Describe(error, "selection", sources.Length, sources[i]); throw; }
            }
            lock (Active) Active.Add(this);
        }
        internal void Check()
        {
            lock (Active)
                if (!Active.Contains(this)) Cancel();
        }
        // A rejected filename can be shortened and resubmitted. No filesystem operation has started.
        internal string? Write(string destination, string folder)
        {
            Shared("destination");
            try { return HasOverlongName(destination) ? null : WriteArchive(this, _sources, _batch, destination, folder); }
            catch (Exception error)
            {
                Describe(error, Stage, _sources.Length, Source ?? (_sources.Length == 1 ? _sources[0] : null));
                throw;
            }
        }

        internal void Publish(string temporary, string destination)
        {
            lock (Active)
            {
                if (!Active.Remove(this)) Cancel();
                File.Move(temporary, BridgeFileAccess.Native(destination)); // Never overwrite a player file.
            }
        }
        public void Dispose() { lock (Active) Active.Remove(this); }
    }

    internal static string? Write(string source, string destination, string folder)
    {
        using var export = new Export(source);
        return export.Write(destination, folder);
    }

    // No Unity/game calls and no writes before confirmation.
    private static string WriteArchive(Export export, string[] sources, bool batch, string destination, string folder)
    {
        export.Check();
        if (!IsValidFolderName(folder))
            throw new BridgePathConflictException("Choose a valid single top-level folder name.");
        destination = Path.GetFullPath(destination);
        if (!destination.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            throw new BridgePathConflictException("The destination must have a .zip extension.");
        // The mutation hooks cover the mod's own edits, even same-size rapid changes.
        // Detect added, removed and externally modified files before publishing as well.
        var groups = sources.Select(source => (Source: source, Files: Inventory(export.Track("inventory", source)))).ToArray();
        // The inventory accepts only ordinary owner trees, so comparing their roots also
        // covers all descendants, including destinations reached through an external alias.
        if (sources.Any(source => BridgeFileAccess.WithinPhysical(destination, export.Track("destination-check", source))))
            throw new BridgePathConflictException("The destination cannot be inside the bridge directory.");
        export.Shared("destination");
        if (File.Exists(BridgeFileAccess.Native(destination))) throw new IOException("The destination already exists. Choose another filename.");
        foreach (var group in groups)
        {
            export.Track("root", group.Source);
            var root = Path.Combine(group.Source, "Prefabs", "Bridge.Prefab");
            var sidecar = root + ".cid";
            if (!group.Files.Any(item => item.Length > 0 && item.Path.Equals(root, BridgeFileAccess.PathComparison)))
                throw new OperationCanceledException();
            if (!group.Files.Any(item => item.Path.Equals(sidecar, BridgeFileAccess.PathComparison)))
                throw new InvalidRootCidException(sidecar);
        }
        export.Shared("open-archive");
        var directory = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(BridgeFileAccess.Native(directory));
        // Keep the temporary component short even when the confirmed filename is at the filesystem limit.
        var temporary = BridgeFileAccess.Native(Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp"));
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (stream)
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                foreach (var group in groups)
                {
                    export.Track("write-source", group.Source);
                    foreach (var item in group.Files)
                    {
                        var source = group.Source;
                        export.Check();
                        var file = item.Path;
                        var relative = file.Substring(source.Length + 1).Replace('\\', '/');
                        var prefix = batch ? folder + "/" + Path.GetFileName(source) : folder;
                        var entry = zip.CreateEntry(prefix + "/" + relative, CompressionLevel.Optimal);
                        using var input = new FileStream(BridgeFileAccess.Native(file), FileMode.Open, FileAccess.Read,
                            FileShare.ReadWrite | FileShare.Delete);
                        if (relative.Equals("Prefabs/Bridge.Prefab.cid", BridgeFileAccess.PathComparison))
                            RequireRootCid(input, file);
                        using var output = entry.Open();
                        input.CopyTo(output);
                    }
                }
                export.Shared("close-archive");
            }
            export.Check();
            if (groups.Any(group => !group.Files.SequenceEqual(Inventory(export.Track("verify", group.Source))))) throw new OperationCanceledException();
            export.Shared("publish");
            export.Publish(temporary, destination);
            return destination;
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static void RequireRootCid(Stream input, string file)
    {
        // Read only one token. A damaged sidecar can be much larger than a normal CID.
        using var reader = new StreamReader(input, Encoding.UTF8, true, 128, leaveOpen: true);
        void SkipWhitespace() { while (!reader.EndOfStream && char.IsWhiteSpace((char)reader.Peek())) reader.Read(); }
        SkipWhitespace();
        var token = new char[32];
        if (reader.ReadBlock(token, 0, token.Length) != token.Length ||
            !Guid.TryParseExact(new string(token), "N", out var cid) || cid == Guid.Empty)
            throw new InvalidRootCidException(file);
        SkipWhitespace();
        if (!reader.EndOfStream) throw new InvalidRootCidException(file);
        input.Position = 0; // Keep the exact bytes, including any BOM and whitespace.
    }

    private static (string Path, long Length, DateTime Modified)[] Inventory(string source)
    {
        // Only self-check may resolve owner mappings. Treat later links as source changes,
        // starting at the UUID directory, leaving any mapped ancestors alone.
        var pending = new Stack<FileSystemInfo>();
        pending.Push(new DirectoryInfo(BridgeFileAccess.Native(source)));
        var files = new List<(string Path, long Length, DateTime Modified)>();
        while (pending.Count != 0)
        {
            var entry = pending.Pop();
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) throw new OperationCanceledException();
            if (entry is DirectoryInfo directory)
            {
                foreach (var child in directory.EnumerateFileSystemInfos()) pending.Push(child);
            }
            else if (entry is FileInfo file)
                files.Add((BridgeFileAccess.Logical(file.FullName), file.Length, file.LastWriteTimeUtc));
        }
        return files.OrderBy(file => file.Path, StringComparer.Ordinal).ToArray();
    }
}
