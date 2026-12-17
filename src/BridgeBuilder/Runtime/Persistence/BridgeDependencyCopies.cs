using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using Stage = BridgeBuilder.Runtime.DependencySaveTimings.Stage;

using System.Text;
using System.Text.RegularExpressions;

namespace BridgeBuilder.Runtime;

/// <summary>Byte-identical, per-bridge snapshots of serialized external asset dependencies.</summary>
internal static class BridgeDependencyCopies
{
    private const string EmptyCid = "00000000000000000000000000000000";
    internal sealed class Source
    {
        internal bool Builtin;
        internal bool Owned;
        internal string Extension = "";
        internal string PhysicalPath = "";
        // Set only after a separate, verified source proves the identical payload.
        internal bool RepairIdentity;
        internal string NativeFileName = "";
        internal byte[] Bytes = Array.Empty<byte>();
        internal int MidMipLevels;
        internal string[]? SerializedReferences;
    }

    internal static bool IsPartialIdentity(string text,string cid) =>
        text.Length < 32 && cid.Length == 32 && cid.StartsWith(text,StringComparison.OrdinalIgnoreCase);

    internal static string Folder(string gameRoot, string owner) =>
        Path.Combine(gameRoot, "ImportedData", owner, "Dependencies");

    // MidMipCacheAsset.PostCreate derives its streaming tag from the basename.
    // Scope that native name by CID; ordinary snapshots retain CID.ext filenames.
    internal static bool TryDestination(string gameRoot,string owner,string cid,Source source,out string path,out string? error)
    {
        path="";error=null;
        try
        {
            var folder=Folder(gameRoot,owner);
            if(!source.Extension.Equals(".MidMips",StringComparison.OrdinalIgnoreCase)) {path=Path.Combine(folder,cid+source.Extension);return true;}
            if(!Regex.IsMatch(source.NativeFileName,@"\ATS[0-9]+_MB[0-9]+\.MidMips\z")){error="Missing native MidMips tag filename: "+cid;return false;}
            path=Path.Combine(folder,cid,source.NativeFileName);return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException){error="Dependency destination: "+exception.Message;return false;}
    }

    internal static IEnumerable<string> References(Source source) => source.SerializedReferences
        ?? (source.Extension.Equals(".Prefab", StringComparison.OrdinalIgnoreCase)
            || source.Extension.Equals(".Material", StringComparison.OrdinalIgnoreCase)
            || source.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
            ? References(source.Bytes) : Array.Empty<string>());

    // Inspect serialized identifiers only. Never load, validate or repair a prefab instance.
    internal static IEnumerable<string> References(byte[] bytes)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var text in new[] { Encoding.UTF8.GetString(bytes), Encoding.Unicode.GetString(bytes),
                     bytes.Length > 1 ? Encoding.Unicode.GetString(bytes, 1, bytes.Length - 1) : "" })
            foreach (Match match in Regex.Matches(text, @"CID:([a-fA-F0-9]{32})(?![a-fA-F0-9])"))
            {
                var cid = match.Groups[1].Value.ToLowerInvariant();
                // Native AssetReference serializes an absent optional asset as Hash128.Empty.
                // For example, lane-only NetPiecePrefabs legitimately have no geometry asset.
                // This is not a dependency edge; required prefab slots are checked separately.
                if (cid != EmptyCid) result.Add(cid);
            }
        // UnityGUID references resolve to the game's built-in resource map and are terminal.
        return result;
    }

    internal static bool Save(string gameRoot, string owner, IEnumerable<string> seeds,
        Func<string, Source?> resolve, out int count, out string error, out int writtenFiles,
        Action<string, Source>? observed = null, Action<Exception>? failed = null, DependencySaveTimings? timing = null,
        Action<string>? reserve = null)
    {
        writtenFiles = 0;
        count = 0;
        error = "";
        if (!BridgeAssetInfo.IsPrefabName(owner)) { error = "Invalid bridge owner"; return false; }
        string activeCid = "", phase = "initialize graph";
        try
        {
            var copies = new Dictionary<string, Source>(StringComparer.OrdinalIgnoreCase);
            using (timing?.Measure(Stage.Traversal))
            {
                var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var pending = new Stack<string>(seeds);
                while (pending.Count != 0)
                {
                    var cid = pending.Pop().ToLowerInvariant();
                    if (cid == EmptyCid || !Regex.IsMatch(cid, @"\A[a-f0-9]{32}\z"))
                    { error = "Invalid dependency CID"; return false; }
                    if (!visited.Add(cid)) continue;
                    activeCid = cid; phase = "resolve source";
                    Source? source;
                    using (timing?.Measure(Stage.Resolve))
                    {
                        if (timing != null) timing.ResolveCalls++;
                        source = resolve(cid);
                    }
                    if (source == null) { error = "Dependency unavailable: " + cid; return false; }
                    phase = "observe references";
                    observed?.Invoke(cid, source);
                    if (source.Builtin) continue;
                    if (!Regex.IsMatch(source.Extension, @"\A\.[A-Za-z0-9]+\z"))
                    { error = "Unsupported dependency extension: " + source.Extension; return false; }
                    if (!source.Owned) copies.Add(cid, source);
                    phase = "traverse references";
                    foreach (var dependency in References(source)) pending.Push(dependency);
                }
            }
            var folder = Folder(gameRoot, owner);
            // Preflight every destination before publishing any file. A changed same-CID asset
            // must not silently replace a snapshot on which this bridge already depends.
            var verifiedExisting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var partial = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var destinations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var targets = new List<string>();
            using (timing?.Measure(Stage.Preflight))
            {
                foreach (var copy in copies)
                {
                    activeCid = copy.Key; phase = "verify/copy destination";
                    if(!TryDestination(gameRoot,owner,copy.Key,copy.Value,out var path,out var destinationError)){error=destinationError!;return false;}
                    reserve?.Invoke(path);
                    destinations.Add(copy.Key, path);
                    targets.Add(path);
                    targets.Add(path + ".cid");
                }
                if (copies.Count == 0) return true;
                BridgeFileAccess.RequireOwnerWrite(gameRoot, owner, targets);
                foreach (var copy in copies)
                {
                    activeCid = copy.Key;
                    var path = destinations[copy.Key];
                    if (timing != null) timing.PreflightCopies++;
                    var payloadExists = BridgeFileAccess.Exists(path);
                    var sidecarExists = BridgeFileAccess.Exists(path + ".cid");
                    if (payloadExists && !Matches(path, copy.Value.Bytes))
                    { error = "Different contents for dependency CID " + copy.Key; return false; }
                    if (sidecarExists)
                    {
                        string current = BridgeFileAccess.ReadText(path + ".cid").Trim();
                        if (!current.Equals(copy.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            if (!payloadExists || !copy.Value.RepairIdentity || !IsPartialIdentity(current,copy.Key))
                                throw new InvalidDataException("Dependency sidecar mismatch: " + copy.Key);
                            partial.Add(copy.Key, current);
                            continue;
                        }
                    }
                    if (payloadExists && sidecarExists) verifiedExisting.Add(copy.Key);
                }
            }
            if (verifiedExisting.Count == copies.Count) { count = copies.Count; return true; }
            using var write = timing?.Measure(Stage.Write);
            Directory.CreateDirectory(BridgeFileAccess.Native(folder));
            foreach (var copy in copies)
            {
                // Preflight already verified these immutable destinations; no writes or second read.
                if (verifiedExisting.Contains(copy.Key)) { count++; continue; }
                activeCid = copy.Key; phase = "verify/copy destination";
                var path = destinations[copy.Key];
                Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(path)!));
                if (!BridgeFileAccess.Exists(path))
                {
                    Publish(path,copy.Value.Bytes);
                    writtenFiles++;
                    if (timing != null) timing.PayloadBytesWritten += copy.Value.Bytes.LongLength;
                }
                if (partial.TryGetValue(copy.Key, out var prefix) || !BridgeFileAccess.Exists(path + ".cid"))
                {
                    if (!Matches(path,copy.Value.Bytes)) throw new InvalidDataException("Dependency changed during repair: " + copy.Key);
                    Publish(path + ".cid",Encoding.UTF8.GetBytes(copy.Key),prefix);
                    writtenFiles++;
                }
                using (timing?.Measure(Stage.Verify))
                {
                    if (timing != null) timing.PostWriteChecks++;
                    if (!BridgeFileAccess.ReadText(path + ".cid").Trim().Equals(copy.Key, StringComparison.OrdinalIgnoreCase)
                        || !Matches(path, copy.Value.Bytes))
                        throw new InvalidDataException("Dependency copy verification failed: " + copy.Key);
                }
                count++;
            }
            return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            error = $"Dependency persistence failed: owner={owner}; CID={activeCid}; phase={phase}; {exception.GetType().Name}: {exception.Message}";
            failed?.Invoke(exception is IOException ? exception : new InvalidOperationException(error, exception));
            return false;
        }
    }
    // Stage next to the destination so a stopped write cannot publish a short
    // payload or sidecar. Only a previously confirmed short prefix is replaceable.
    private static void Publish(string path, byte[] bytes, string? prefix = null)
    {
        string target = BridgeFileAccess.Native(path);
        string temporary = BridgeFileAccess.Native(Path.Combine(Path.GetDirectoryName(path)!,
            ".bridgebuilder-" + Guid.NewGuid().ToString("N") + "~"));
        bool created = false;
        try
        {
            using (var stream = new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                created = true;
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (prefix == null) File.Move(temporary,target);
            else
            {
                if (!BridgeFileAccess.ReadText(path).Trim().Equals(prefix,StringComparison.Ordinal))
                    throw new InvalidDataException("Dependency sidecar changed during repair: " + path);
                File.Replace(temporary,target,null);
            }
            created = false;
        }
        finally { if (created) File.Delete(temporary); }
    }

    private static bool Matches(string path, byte[] expected)
    {
        using var stream = BridgeFileAccess.OpenRead(path);
        if (stream.Length != expected.Length) return false;
        var buffer = new byte[32768];
        var offset = 0;
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) != 0)
        {
            for (var i = 0; i < read; i++) if (buffer[i] != expected[offset + i]) return false;
            offset += read;
        }
        return offset == expected.Length;
    }

}

// Per-save wall time. A nested operation pauses its parent, including on early returns
// and exceptions. The hot path uses a value-type scope and never logs individual assets.
internal sealed class DependencySaveTimings
{
    internal enum Stage { Other, Traversal, Resolve, SourceRead, GlobalIndex, MidMipIndex, Preflight, Write, Verify }
    internal int ResolveCalls, PreflightCopies, PostWriteChecks;
    internal long SourceBytesRead, PayloadBytesWritten;

#if DEBUG && BRIDGE_PROFILING
    private readonly long[] _ticks = new long[(int)Stage.Verify + 1];
    private readonly long _start = Stopwatch.GetTimestamp();
    private long _last;
    private Stage _current;
    // Retained diagnostic fields for log consumers; dependency lookup no longer builds indices.
    internal const int GlobalIndexBuilds = 0, MidMipIndexBuilds = 0, MidMipCacheReads = 0;
    internal const long MidMipBytesRead = 0;

    internal DependencySaveTimings() => _last = _start;

    private Stage Switch(Stage next, long now)
    {
        var previous = _current;
        _ticks[(int)previous] += now - _last;
        _last = now;
        _current = next;
        return previous;
    }

    internal readonly struct Scope : IDisposable
    {
        private readonly DependencySaveTimings _timing;
        private readonly Stage _previous;
        internal Scope(DependencySaveTimings timing, Stage next)
        {
            _timing = timing;
            _previous = timing.Switch(next, Stopwatch.GetTimestamp());
        }
        public void Dispose() => _timing.Switch(_previous, Stopwatch.GetTimestamp());
    }

    internal Scope Measure(Stage stage) => new Scope(this, stage);

    internal string Summary(out long elapsedMs)
    {
        long end = Stopwatch.GetTimestamp();
        Switch(Stage.Other, end);
        elapsedMs = (long)((end - _start) * 1000d / Stopwatch.Frequency);
        string Milliseconds(Stage stage) => (_ticks[(int)stage] * 1000d / Stopwatch.Frequency)
            .ToString("F3", CultureInfo.InvariantCulture);
        return $"traversalMs={Milliseconds(Stage.Traversal)}, resolveMs={Milliseconds(Stage.Resolve)}, sourceReadMs={Milliseconds(Stage.SourceRead)}, " +
            $"globalIndexMs={Milliseconds(Stage.GlobalIndex)}, midMipIndexMs={Milliseconds(Stage.MidMipIndex)}, preflightMs={Milliseconds(Stage.Preflight)}, " +
            $"writeMs={Milliseconds(Stage.Write)}, verifyMs={Milliseconds(Stage.Verify)}, otherMs={Milliseconds(Stage.Other)}, " +
            $"resolveCalls={ResolveCalls}, globalIndexBuilds={GlobalIndexBuilds}, midMipIndexBuilds={MidMipIndexBuilds}, " +
            $"sourceBytesRead={SourceBytesRead}, midMipCacheReads={MidMipCacheReads}, midMipBytesRead={MidMipBytesRead}, " +
            $"preflightCopies={PreflightCopies}, postWriteChecks={PostWriteChecks}, payloadBytesWritten={PayloadBytesWritten}";
    }
#else
    internal readonly struct Scope : IDisposable { public void Dispose() { } }
    internal Scope Measure(Stage stage) => default;
#endif
}
