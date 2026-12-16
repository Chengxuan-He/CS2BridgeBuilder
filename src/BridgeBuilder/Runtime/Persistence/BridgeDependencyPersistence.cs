using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using Stage = BridgeBuilder.Runtime.DependencySaveTimings.Stage;

namespace BridgeBuilder.Runtime;

internal static class BridgeDependencyPersistence
{
    internal static bool Save(string owner, IEnumerable<string> seeds, BridgeCreationDependencies creation,
        out int count, out string error, out int writtenFiles, bool throwOnFileError = false,
        Action<string>? reserve = null)
    {
        count=writtenFiles=0;error="";
        if(creation.ResolutionError!=null){error=creation.ResolutionError;return false;}
        var timing = new DependencySaveTimings();
        Exception? fileError = null;
        Action<Exception>? recordFailure = throwOnFileError ? cause => fileError ??= ExportReport.FileFailure(cause) : null;
        var result = BridgeDependencyCopies.Save(UnityEngine.Application.persistentDataPath, owner, seeds,
            cid => creation.Resolve(cid, owner, timing, recordFailure), out count, out error, out writtenFiles,
            (cid, source) => creation.ObservePath(owner, cid, source),
            exception =>
            {
                recordFailure?.Invoke(exception);
                creation.MarkUnconfirmed();
            }, timing, reserve);
        if (!result && creation.ResolutionError != null) error = creation.ResolutionError;
        if (!result && !creation.Unconfirmed && creation.CheckUnresolvedIdentity(owner) is string identityFailure)
            error += "; " + identityFailure;

#if DEBUG && BRIDGE_PROFILING
        if (result && writtenFiles != 0)
        {
            string stages = timing.Summary(out long elapsedMs);
            BridgeInspectionLog.Info($"Bridge dependency persistence UUID={owner}: elapsedMs={elapsedMs}, copies={count}, writtenFiles={writtenFiles}, success={result}, {stages}");
        }
#endif
        if (!result && fileError != null) ExceptionDispatchInfo.Capture(fileError).Throw();
        return result;
    }

    internal static string CacheFileName(string fileName, string extension, string physicalPath)
        => !string.IsNullOrEmpty(fileName) ? Path.GetFileName(fileName + extension) : Path.GetFileName(physicalPath);

    // Reject incomplete native envelopes before a registered handle or a snapshot
    // can become authoritative. Binary Prefabs have no Odin text delimiters.
    internal static bool CompletePayload(string extension, byte[] bytes, out int midMipLevels)
    {
        midMipLevels = 0;
        if (bytes.Length == 0) return false;
        switch (extension.ToLowerInvariant())
        {
            case ".prefab":
                if (bytes.Length < 32) return false;
                int i = bytes.Length >= 3 && bytes[0] == 239 && bytes[1] == 187 && bytes[2] == 191 ? 3 : 0;
                while (i < bytes.Length && char.IsWhiteSpace((char)bytes[i])) i++;
                if (i + 1 >= bytes.Length) return false;
                if (bytes[i] != '{' || bytes[i + 1] == 0) return BridgeNativePayload.BinaryPrefab(bytes);
                return BridgeSerializedReferences.TryRead(System.Text.Encoding.UTF8.GetString(bytes, i, bytes.Length-i), out var doc)
                    && doc.TypeName.Length != 0;
            case ".texture":
                return BridgeNativePayload.Texture(bytes);
            case ".geometry":
                using (var input = new MemoryStream(bytes, false))
                    return BridgeNativePayload.Geometry(input);
            case ".vtsurface":
            case ".vttexture":
                return BridgeNativePayload.VirtualTexture(bytes, extension.Equals(".VTSurface", StringComparison.OrdinalIgnoreCase), out midMipLevels);
            default: return true;
        }
    }

    // Ancestors of the game data root can themselves have bridge-shaped names.
    // Preserve the first owner within storage, including historical flat layouts.
    internal static bool TryPathOwner(string path, out string owner)
    {
        if (!string.IsNullOrEmpty(path) && Path.IsPathRooted(path))
        {
            string root = Path.GetFullPath(BridgeFileAccess.Logical(UnityEngine.Application.persistentDataPath))
                .TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            path = Path.GetFullPath(BridgeFileAccess.Logical(path));
            if (path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) path = path.Substring(root.Length);
        }
        return BridgeAssetInfo.TryFileOwner(path, out owner);
    }

    internal static bool BelongsTo(string path, string owner) =>
        TryPathOwner(path, out var actual) && actual.Equals(owner, StringComparison.OrdinalIgnoreCase);

    internal static bool BlockedSource(string path) =>
        TryPathOwner(path, out var owner) && BridgeFileAccess.BlockedOwner(owner);

    // A loose registration can outlive the pair it used to reference. Never
    // re-label the current bytes using only an old in-memory registration.
    internal static bool MatchesRegistration(string path, string cid) =>
        !string.IsNullOrEmpty(path) && BridgeFileAccess.Exists(path)
        && BridgeFileAccess.Exists(path + ".cid")
        && BridgeFileAccess.ReadText(path + ".cid").Trim().Equals(cid, StringComparison.OrdinalIgnoreCase);

    internal static bool TryRead(AssetData asset,string owner,out BridgeDependencyCopies.Source? source,out string? error,
        DependencySaveTimings? timing=null, Func<string,string,bool>? dependencyPath=null, Action<Exception>? failed=null)
    {
        source=null;error=null;
        using var measure=timing?.Measure(Stage.SourceRead);
        try
        {
            if(asset.isBuiltin){source=new BridgeDependencyCopies.Source{Builtin=true,Extension=asset.GetMeta().extension??""};return true;}
            var meta=asset.GetMeta();
            if(string.IsNullOrEmpty(meta.extension)){error="Required dependency has no native file metadata: "+asset.id.guid;return false;}
            string location = string.IsNullOrEmpty(meta.path) ? meta.subPath : meta.path;
            if (BlockedSource(location))
            { error = "Unresolved dependency directory mapping: " + location; return false; }
            if (!meta.packaged && !MatchesRegistration(meta.path, asset.id.guid.ToString()))
            { error = "Unconfirmed loose asset identity: " + location; return false; }
            var owned = !meta.packaged && !string.IsNullOrEmpty(location) && BelongsTo(location,owner)
                && !(dependencyPath ?? BridgeAssetInfo.IsDependencyPath)(location,owner);
            Stream OpenPayload()
            {
                if (!meta.packaged) return BridgeFileAccess.OpenRead(meta.path);
                try { return asset.GetReadStream(); }
                catch (System.Security.SecurityException denial)
                { throw new BridgeRequiredFilePermissionException("read packaged dependency", location, denial); }
            }
            using var stream = OpenPayload();
            bool surface=meta.extension.Equals(".Surface",StringComparison.OrdinalIgnoreCase)||meta.extension.Equals(".Material",StringComparison.OrdinalIgnoreCase);
            if (owned && stream.CanSeek && meta.extension.Equals(".Geometry", StringComparison.OrdinalIgnoreCase))
            {
                if (!BridgeNativePayload.Geometry(stream))
                { error = "Incomplete native resource: " + meta.path; return false; }
                source = new BridgeDependencyCopies.Source { Owned=true, Extension=meta.extension, PhysicalPath=meta.path };
                return true;
            }
            using var bytes=new MemoryStream();stream.CopyTo(bytes);var payload=bytes.ToArray();
            if(timing!=null)timing.SourceBytesRead+=payload.LongLength;
            if (!CompletePayload(meta.extension, payload, out var midMipLevels))
            { error = "Incomplete native resource: " + meta.path; return false; }
            string[]? references=null;
            if(surface && !TryReadSurfaceReferences(payload,out references,out error))return false;
            source=new BridgeDependencyCopies.Source{Extension=meta.extension,Owned=owned,PhysicalPath=meta.path,
                NativeFileName=meta.extension.Equals(".MidMips",StringComparison.OrdinalIgnoreCase)?CacheFileName(meta.fileName,meta.extension,meta.path):"",
                Bytes=payload,MidMipLevels=midMipLevels,SerializedReferences=references};return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            failed?.Invoke(exception);
            source = null;
            if (exception is FileNotFoundException or DirectoryNotFoundException) return true;
            error = $"Dependency source read failed: owner={owner}; {exception.Message}";
            return false;
        }
    }

    internal static bool TryReadSurfaceReferences(byte[] payload,out string[] references,out string? error)
    {
        string? missing=null;
        bool parsed=BridgeSurfaceReferences.TryRead(payload,(template,property)=>
        {
            var description=AssetDatabase.global.resources.materialLibrary.GetMaterialDescription(template);
            if(description==null){missing="Unknown native surface material template "+template;return false;}
            return description.GetStackConfigIndex(property)!=-1;
        },out references,out error);
        if(missing!=null){references=Array.Empty<string>();error=missing;return false;}
        return parsed;
    }

}

// A single generation owns these handles. Native cache edges can point backwards
// on disk, so their producers declare them in the forward direction here.
internal sealed class BridgeCreationDependencies
{
    private readonly Dictionary<string, List<AssetData>> _sources = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string[]> _cacheEdges = new(StringComparer.OrdinalIgnoreCase);
    internal delegate bool NativeCacheLookup(AssetData asset, out IEnumerable<AssetData> caches, out string? error);
    private readonly NativeCacheLookup _nativeCaches;
    internal string? ResolutionError { get; private set; }
    private readonly Func<string, string?>? _preparedCache;
    internal delegate bool LocalCacheLookup(AssetData asset,out string? path,out string? error);
    private readonly LocalCacheLookup? _localCache;
    internal readonly HashSet<string> Files = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,string> _observedIds = new(StringComparer.OrdinalIgnoreCase);
    internal bool MatchesObservedIdentity(string path, string identity) =>
        !_observedIds.TryGetValue(path,out var expected) || expected.Equals(identity,StringComparison.OrdinalIgnoreCase);
    internal void ObservePath(string owner, string cid, BridgeDependencyCopies.Source source)
    {
        if (!_inspectSnapshots || source.Builtin) return;
        string path=source.PhysicalPath;
        if(!source.Owned && !BridgeDependencyCopies.TryDestination(UnityEngine.Application.persistentDataPath,owner,cid,source,out path,out var cause))
        {ResolutionError=cause;return;}
        if (string.IsNullOrEmpty(path)) return;
        _observedIds[Path.GetFullPath(BridgeFileAccess.Logical(path))] = cid;
        Files.Add(path); Files.Add(path + ".cid");
    }
    private readonly Dictionary<string, string> _cachePaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _visitedSurfaces = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HashSet<string>> _checkedMembership = new(StringComparer.OrdinalIgnoreCase);

    private static string RelationsPath(string owner) => Path.Combine(UnityEngine.Application.persistentDataPath,
        "ImportedData", owner, "BridgeCacheEdges.txt");

    private readonly Func<string,string,bool> _dependencyPath;
    private bool _inspectSnapshots;
    internal bool Unconfirmed { get; private set; }
    internal void MarkUnconfirmed() => Unconfirmed = _inspectSnapshots;
    private static readonly string[] SnapshotExtensions =
        { ".Surface", ".Texture", ".Material", ".Prefab", ".Geometry", ".VTTexture", ".VTSurface", ".loc", ".json" };
    private IEnumerable<KeyValuePair<string, HashSet<string>>>? _otherOwners;
    private IEnumerable<string>? _ownerFiles;

    // On a cold load a broken private .cid can make the game register a
    // session-only ID. A miss for the original ID then has no candidate on
    // which to run MatchesRegistration. Inspect the existing inventory only
    // on failure, before attributing a permanent loss to the bridge.
    internal string? CheckUnresolvedIdentity(string owner)
    {
        if (!_inspectSnapshots || _ownerFiles == null) return null;
        try
        {
            foreach (string path in _ownerFiles)
            {
                if (BridgeAssetInfo.AssetCategory(Path.GetExtension(path)) == null ||
                    _dependencyPath(path,owner) || !BridgeFileAccess.Exists(path)) continue;
                if (BridgeFileAccess.Exists(path + ".cid") &&
                    Guid.TryParseExact(BridgeFileAccess.ReadText(path + ".cid").Trim(), "N", out var id) && id != Guid.Empty) continue;
                MarkUnconfirmed();
                return "Unconfirmed private asset identity: " + path;
            }
            return null;
        }
        catch (Exception error) when (error is not UnauthorizedAccessException)
        {
            MarkUnconfirmed();
            return "Private identity verification deferred: " + error.Message;
        }
    }

    private static string? ReadIdentity(string path) => BridgeFileAccess.Exists(path + ".cid")
        ? BridgeFileAccess.ReadText(path + ".cid").Trim() : null;

    private static BridgeDependencyCopies.Source? ReadSnapshotFile(string path, string cid, string extension, string? identity,
        DependencySaveTimings timing, out string? error, Action? incomplete = null)
    {
        error = null;
        if (!string.Equals(identity, cid, StringComparison.OrdinalIgnoreCase))
        { error = "Invalid dependency identity: " + path; return null; }
        using var measure = timing.Measure(Stage.SourceRead);
        var bytes = BridgeFileAccess.ReadBytes(path);
        timing.SourceBytesRead += bytes.LongLength;
        if (!BridgeDependencyPersistence.CompletePayload(extension, bytes, out var midMipLevels))
        { incomplete?.Invoke(); error = "Incomplete dependency snapshot: " + path; return null; }
        string[]? references = null;
        if ((extension == ".Surface" || extension == ".Material")
            && !BridgeDependencyPersistence.TryReadSurfaceReferences(bytes, out references, out var cause))
        { incomplete?.Invoke(); error = "Dependency snapshot: " + path + "; " + cause; return null; }
        return new BridgeDependencyCopies.Source
            { Extension = extension, PhysicalPath = path, Bytes = bytes, MidMipLevels = midMipLevels, SerializedReferences = references };
    }

    private readonly Dictionary<string, string> _missingIdentities = new(StringComparer.OrdinalIgnoreCase);

    private BridgeDependencyCopies.Source? ReadSnapshot(string cid, string owner, DependencySaveTimings timing)
    {
        if (!_inspectSnapshots || !ValidCid(cid)) return null;
        string stem = Path.Combine(BridgeDependencyCopies.Folder(UnityEngine.Application.persistentDataPath, owner), cid);
        BridgeDependencyCopies.Source? result = null;
        foreach (string extension in SnapshotExtensions)
        {
            string path = stem + extension;
            if (!BridgeFileAccess.Exists(path)) continue;
            if (result != null || (_missingIdentities.TryGetValue(cid, out var pending) && pending != path)) { ResolutionError="Ambiguous owner dependency snapshot: "+path;return null; }
            var identity = ReadIdentity(path);
            if (identity == null || BridgeDependencyCopies.IsPartialIdentity(identity,cid))
            {
                _missingIdentities[cid] = path;
                continue;
            }
            if (!Guid.TryParseExact(identity, "N", out var parsed) || parsed == Guid.Empty)
            { MarkUnconfirmed(); ResolutionError = "Malformed dependency identity: " + path; return null; }
            result = ReadSnapshotFile(path, cid, extension, identity, timing, out var error, MarkUnconfirmed);
            if (result == null) { ResolutionError = error; return null; }
        }
        return result;
    }

    // One native database can expose only the first registration for a shared CID.
    // Probe exact filenames in the existing inventory without rescanning directories.
    private BridgeDependencyCopies.Source? AlternateSnapshot(string cid, DependencySaveTimings timing,
        ref string? unavailable, string? expectedExtension = null, Func<BridgeDependencyCopies.Source, bool>? accept = null)
    {
        if (_otherOwners == null || !ValidCid(cid)) return null;
        foreach (var owner in _otherOwners)
        {
            var stem = Path.Combine(BridgeDependencyCopies.Folder(UnityEngine.Application.persistentDataPath, owner.Key), cid);
            foreach (var extension in SnapshotExtensions)
            {
                if (expectedExtension != null && extension != expectedExtension) continue;
                var path = stem + extension;
                if (!owner.Value.Contains(path)) continue;
                if (BridgeFileAccess.BlockedOwner(owner.Key))
                { unavailable ??= "Unresolved dependency directory mapping: " + owner.Key; continue; }
                try
                {
                    var source = ReadSnapshotFile(path, cid, extension, ReadIdentity(path), timing, out var error);
                    if (source != null && (accept == null || accept(source))) return source;
                    unavailable ??= error;
                }
                catch (Exception error) when (error is not UnauthorizedAccessException) { unavailable ??= error.Message; }
            }
        }
        return null;
    }

    private BridgeInspectionCaches? _inspectionCaches;
    internal delegate bool IdentityCacheLookup(string cid,out IEnumerable<AssetData> caches,out string? error);
    private IdentityCacheLookup? _identityCaches;
    internal void Inspect(BridgeInspectionCaches caches,IdentityCacheLookup? native=null,
        IEnumerable<KeyValuePair<string, HashSet<string>>>? otherOwners = null, IEnumerable<string>? ownerFiles = null)
    { _inspectSnapshots=true;_inspectionCaches=caches;_identityCaches=native;_otherOwners=otherOwners;_ownerFiles=ownerFiles; }

    private bool Fail(string message){ResolutionError??=message;return false;}
    private static bool ValidCid(string cid)=>System.Text.RegularExpressions.Regex.IsMatch(cid,@"\A[a-fA-F0-9]{32}\z");

    internal static bool RemoveObsoleteRelations(string owner,string backup,out bool changed,out string? error)
    {
        changed=false;error=null;
        try
        {
            string path=RelationsPath(owner);
            if(!BridgeFileAccess.Exists(path))return true;
            string destination=Path.Combine(backup,"ObsoleteCacheRelations",owner,"BridgeCacheEdges.txt");
            if(BridgeFileAccess.WithinAssetStorage(destination,UnityEngine.Application.persistentDataPath))
                throw new BridgePathConflictException("Obsolete relation backup aliases asset storage");
            Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(destination)!));
            if(BridgeFileAccess.Exists(destination))destination+="."+Guid.NewGuid().ToString("N");
            File.Copy(BridgeFileAccess.Native(path),BridgeFileAccess.Native(destination));
            File.Delete(BridgeFileAccess.Native(path));changed=true;return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException){error="Obsolete cache metadata cleanup: "+exception.Message;return false;}
    }

    private bool InspectCacheEdges(string cid,string owner,out string[] caches)
    {
        caches=Array.Empty<string>();
        BridgeInspectionCaches.Entry[] entries = Array.Empty<BridgeInspectionCaches.Entry>();
        string? error = null;
        _inspectionCaches?.TryFind(cid,owner,out entries,out error);
        // Keep the indexed path as an alternate even when the native lookup
        // returns a handle for a local file whose sidecar still needs proof.
        foreach(var entry in entries)
        {
            if(entry.Asset!=null)Record(entry.Asset);
            if(!string.IsNullOrEmpty(entry.Path))_cachePaths[entry.Cid]=entry.Path;
        }
        if(!entries.Any(e=>BridgeDependencyPersistence.BelongsTo(e.Path,owner)) &&
            _identityCaches!=null && _identityCaches(cid,out var native,out _) )
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var asset in native)
            {
                if (BridgeDependencyPersistence.BlockedSource(asset.GetMeta().path))
                { if (entries.Length == 0) error ??= "Unresolved native cache mapping: " + cid; continue; }
                ids.Add(Record(asset));
            }
            caches = ids.ToArray();
            if(caches.Length!=0)return true;
        }
        if(error!=null)
        {MarkUnconfirmed();ResolutionError=error;return false;}
        caches=entries.Select(x=>x.Cid).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return caches.Length!=0;
    }

    private bool SnapshotHasMidMips(BridgeDependencyCopies.Source source,string owner,DependencySaveTimings timing,out bool required)
    {
        required=false;
        (byte[] Header, int Levels)? Read(string cid,string extension)
        {
            string? unavailable = null;
            var local=TrySnapshot(cid,owner,timing,ref unavailable);
            if(ResolutionError!=null)return null;
            if(local!=null)
            {
                if(local.Extension!=extension){Fail("VT snapshot dependency kind mismatch: "+cid);return null;}
                return (local.Bytes, local.MidMipLevels);
            }
            foreach (var asset in Candidates(cid, cause => unavailable ??= cause.Message))
            {
                try
                {
                    var meta = asset.GetMeta();
                    if (BridgeDependencyPersistence.BlockedSource(string.IsNullOrEmpty(meta.path) ? meta.subPath : meta.path))
                    { unavailable ??= "Unresolved VT directory mapping: " + cid; continue; }
                    if(meta.extension!=extension){unavailable ??= "VT native dependency kind mismatch: "+cid;continue;}
                    if (!asset.isBuiltin && !meta.packaged && !BridgeDependencyPersistence.MatchesRegistration(meta.path, cid))
                    { unavailable ??= "Unconfirmed loose VT identity: " + meta.path; continue; }
                    using var measure=timing.Measure(Stage.SourceRead);
                    using var input=asset.isBuiltin || meta.packaged ? asset.GetReadStream() : BridgeFileAccess.OpenRead(meta.path);
                    using var headerReader=new BinaryReader(input);
                    var header=headerReader.ReadBytes(498);timing.SourceBytesRead+=header.Length;
                    using var prefix = new MemoryStream(header, false);
                    if (BridgeMidMipReferences.TryRequiredLevels(prefix, extension == ".VTSurface", out var levels, out var cause))
                        return (header, levels);
                    unavailable ??= cause;
                }
                catch (Exception e) when (e is not UnauthorizedAccessException) { unavailable ??= e.Message; }
            }
            var alternate = AlternateSnapshot(cid, timing, ref unavailable, extension);
            if (alternate != null) return (alternate.Bytes, alternate.MidMipLevels);
            if (unavailable != null) MarkUnconfirmed();
            Fail("VT snapshot dependency unavailable: "+cid+(unavailable == null ? "" : "; " + unavailable));return null;
        }
        using var stream=new MemoryStream(source.Bytes,false);
        using var reader=new BinaryReader(stream);
        int version=reader.ReadUInt16();reader.ReadInt32();
        if(!reader.ReadBoolean())return true;
        int stacks=reader.ReadInt32();
        var textures=new string[8];
        for(int stack=0;stack<2;stack++)
        {
            stream.Position+=72;
            for(int layer=0;layer<4;layer++)textures[stack*4+layer]=BridgeSurfaceReferences.ReadHash(reader);
        }
        string surface="";
        if(version!=1 || reader.ReadByte()!=0)surface=BridgeSurfaceReferences.ReadHash(reader);
        bool Valid(string id)=>id.Length==32 && id.Any(c=>c!='0');
        byte[]? header=null;
        if(Valid(surface))
        {
            if (Read(surface, ".VTSurface") is not { } data) return false;
            header = data.Header;
            required = data.Levels > 0;
        }
        for(int stack=0;stack<stacks;stack++)
        for(int layer=0;layer<4;layer++)
        {
            // Match the native loader: present VTSurface layers override individual VTTexture tails.
            if(header!=null && stack<BitConverter.ToInt32(header,490) && layer<BitConverter.ToInt32(header,50+stack*40)
                && header[106+(stack*4+layer)*48]!=0)continue;
            string cid=textures[stack*4+layer];if(!Valid(cid))continue;
            if (Read(cid, ".VTTexture") is not { } data) return false;
            required |= data.Levels > 0;
        }
        return true;
    }

    private BridgeDependencyCopies.Source? LocalCache(string cid, string owner, DependencySaveTimings timing, string? identity = null)
    {
        if (!_cachePaths.TryGetValue(cid, out var path)) return null;
        if (BridgeDependencyPersistence.BlockedSource(path) ||
            (identity == null && (!BridgeFileAccess.Exists(path) || (identity = ReadIdentity(path)) == null)))
        { MarkUnconfirmed(); return null; }
        if (!identity.Equals(cid, StringComparison.OrdinalIgnoreCase))
            {ResolutionError="Cache relation CID sidecar mismatch: "+cid;return null;}
        using var measure = timing.Measure(Stage.SourceRead);
        var bytes = BridgeFileAccess.ReadBytes(path); timing.SourceBytesRead += bytes.LongLength;
        var source = new BridgeDependencyCopies.Source { Bytes = bytes, Extension = ".MidMips", PhysicalPath = path,
            Owned = BridgeDependencyPersistence.BelongsTo(path, owner) && !_dependencyPath(path, owner), NativeFileName = Path.GetFileName(path) };
        return ResolveCache(cid, owner, source);
    }

    private BridgeDependencyCopies.Source? ResolveCache(string cid, string owner, BridgeDependencyCopies.Source source)
    {
        if (!BridgeMidMipReferences.TryRead(source.Bytes, out var members, out var cause))
        { MarkUnconfirmed(); ResolutionError = $"Dependency cache membership: CID={cid}; {cause}"; return null; }
        // The native reader established a positive tile size and level count.
        // Compare the exact tag with those fields before deriving a real destination.
        if (source.NativeFileName != $"TS{BitConverter.ToInt32(source.Bytes, 0)}_MB{BitConverter.ToInt32(source.Bytes, 4)}.MidMips")
        { MarkUnconfirmed(); ResolutionError = "Native MidMips filename/header mismatch: " + cid; return null; }
        var membership = new HashSet<string>(members, StringComparer.OrdinalIgnoreCase);
        _checkedMembership[cid] = membership;
        foreach (string surface in _visitedSurfaces)
            if (_cacheEdges[surface].Contains(cid, StringComparer.OrdinalIgnoreCase) && !membership.Contains(surface))
                {MarkUnconfirmed();ResolutionError="Recorded cache lacks required Surface membership: " + surface;return null;}
        var destination = source.PhysicalPath;
        if (!source.Owned && !BridgeDependencyCopies.TryDestination(UnityEngine.Application.persistentDataPath, owner, cid,
            source, out destination, out var pathError))
        { ResolutionError = pathError; return null; }
        _cachePaths[cid] = destination;
        return source;
    }

    internal BridgeCreationDependencies(Func<AssetData, IEnumerable<AssetData>> nativeCaches, Func<string, string?>? preparedCache = null,
        LocalCacheLookup? localCache = null, Func<string,string,bool>? dependencyPath = null)
    {
        _nativeCaches = (AssetData asset, out IEnumerable<AssetData> caches, out string? error) =>
        {
            caches = Array.Empty<AssetData>(); error = null;
            try { caches = nativeCaches(asset).ToArray(); return true; }
            catch (Exception exception) when (exception is not UnauthorizedAccessException && ExportReport.FileFailure(exception) == null)
            { error = exception.ToString(); return false; }
        };
        _preparedCache = preparedCache; _localCache = localCache;
        _dependencyPath = dependencyPath ?? BridgeAssetInfo.IsDependencyPath;
    }
    internal BridgeCreationDependencies(NativeCacheLookup nativeCaches, Func<string, string?>? preparedCache = null,
        LocalCacheLookup? localCache = null, Func<string,string,bool>? dependencyPath = null)
    { _nativeCaches = nativeCaches; _preparedCache = preparedCache; _localCache = localCache; _dependencyPath = dependencyPath ?? BridgeAssetInfo.IsDependencyPath; }

    internal void Relocate(string before, string after)
    {
        foreach (string cid in _cachePaths.Where(p => Path.GetFullPath(BridgeFileAccess.Logical(p.Value))
            .Equals(Path.GetFullPath(BridgeFileAccess.Logical(before)), StringComparison.OrdinalIgnoreCase)).Select(p => p.Key).ToArray())
            _cachePaths[cid] = after;
    }

    internal string Record(AssetData asset)
    {
        string cid = asset.id.guid.ToString();
        if (!_sources.TryGetValue(cid, out var handles)) _sources.Add(cid, handles = new());
        if (!handles.Any(item => ReferenceEquals(item, asset))) handles.Add(asset);
        return cid;
    }

    // A stale registration or an exclusive lock on one database must not hide a
    // readable original in another database. Do not resolve by a global asset scan.
    private IEnumerable<AssetData> Candidates(string cid, Action<Exception> unavailable)
    {
        var seen = new List<AssetData>();
        bool New(AssetData handle)
        {
            if (seen.Any(item => ReferenceEquals(item, handle))) return false;
            seen.Add(handle);
            return true;
        }
        if (_sources.TryGetValue(cid, out var recorded))
            for (int i = recorded.Count - 1; i >= 0; i--)
                if (New(recorded[i])) yield return recorded[i];
        AssetData? prepared = null;
        try { if (BridgePreparedMaterials.TryGet(cid, out var asset)) prepared = asset; }
        catch (Exception error) when (error is not UnauthorizedAccessException) { unavailable(error); }
        if (prepared != null && New(prepared)) yield return prepared;
        var hash = Colossal.Hash128.Parse(cid);
        foreach (var database in AssetDatabase.global.databases)
        {
            AssetData candidate;
            try { if (!database.TryGetAsset(hash, out candidate)) continue; }
            catch (Exception error) when (error is not UnauthorizedAccessException) { unavailable(error); continue; }
            if (New(candidate)) yield return candidate;
        }
    }

    private BridgeDependencyCopies.Source? TrySnapshot(string cid, string owner, DependencySaveTimings timing,
        ref string? unavailable)
    {
        // A readable conflicting snapshot remains a hard conflict. For a transient
        // read failure the copy preflight must still verify the existing destination.
        try { return ReadSnapshot(cid, owner, timing); }
        catch (IOException error) { unavailable = error.Message; return null; }
    }

    internal bool Material(AssetData surface, IEnumerable<AssetData> caches)
    {
        try
        {
        string cid = Record(surface);
        string[] edges = caches.Select(Record).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();
        _cacheEdges[cid] = edges;return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException && ExportReport.FileFailure(exception) == null)
        { return Fail("Material cache declaration: " + exception.Message); }
    }

    internal BridgeDependencyCopies.Source? Resolve(string cid, string owner, DependencySaveTimings timing,
        Action<Exception>? failed = null)
    {
        if(ResolutionError!=null)return null;
        try
        {
        Unconfirmed = false;
        // Inspection owns durable material corrections. A valid exact owner snapshot
        // is authoritative over an unchanged external source sharing its CID.
        string? unavailable = null;
        var snapshot = TrySnapshot(cid, owner, timing, ref unavailable);
        if (ResolutionError != null) return null;
        if (snapshot != null) return Complete(snapshot, null);
        // Check the owner cache before any native/prepared registration, even
        // if a different owner was the only one registered for this CID.
        if (_inspectSnapshots)
        {
            var path = _inspectionCaches?.OwnerPath(owner, cid);
            if (path == null && _cachePaths.TryGetValue(cid, out var known) && BridgeDependencyPersistence.BelongsTo(known, owner))
                path = known;
            if (path != null && BridgeFileAccess.Exists(path))
            {
                var identity = ReadIdentity(path);
                if (identity != null && !BridgeDependencyCopies.IsPartialIdentity(identity, cid))
                {
                    _cachePaths[cid] = path;
                    var local = LocalCache(cid, owner, timing, identity);
                    if (local == null) MarkUnconfirmed();
                    return local;
                }
                _missingIdentities[cid] = path;
            }
        }
        var retrySnapshot = unavailable != null;
        bool ConfirmsIdentity(BridgeDependencyCopies.Source candidate)
        {
            if (!_missingIdentities.TryGetValue(cid, out var path)) return true;
            if (candidate.Builtin || candidate.Owned ||
                !BridgeDependencyCopies.TryDestination(UnityEngine.Application.persistentDataPath,owner,cid,candidate,out var destination,out _) ||
                !Path.GetFullPath(BridgeFileAccess.Logical(destination)).Equals(Path.GetFullPath(BridgeFileAccess.Logical(path)),StringComparison.OrdinalIgnoreCase))
                return false;
            return candidate.RepairIdentity =
                candidate.Extension.Equals(Path.GetExtension(path), StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrEmpty(candidate.PhysicalPath) || !BridgeFileAccess.SamePath(candidate.PhysicalPath, path))
                && BridgeFileAccess.ReadBytes(path).SequenceEqual(candidate.Bytes);
        }
        // An inaccessible registration matters only if no readable source for this CID
        // survives. A recovered read must never taint an unrelated conversion failure.
        Exception? sourceFailure = null;
        Action<Exception>? remember = failed == null ? null : cause => sourceFailure ??= ExportReport.FileFailure(cause);
        foreach (var asset in Candidates(cid, cause => { unavailable ??= cause.Message; remember?.Invoke(cause); }))
        {
            if (!asset.id.guid.ToString().Equals(cid, StringComparison.OrdinalIgnoreCase))
            { unavailable ??= "Registration changed during resolution: " + cid; continue; }
            if(!BridgeDependencyPersistence.TryRead(asset,owner,out var source,out var sourceError,timing,_dependencyPath,remember))
            { unavailable ??= sourceError; continue; }
            if (source == null) { unavailable ??= "Registered source is unavailable"; continue; }
            if (retrySnapshot)
            {
                // A shadowing handle may have another extension or be marked builtin.
                // Require the original target to be verifiable before accepting it.
                snapshot = ReadSnapshot(cid, owner, timing);
                if (ResolutionError != null) return null;
                if (snapshot != null) return Complete(snapshot, null);
            }
            if (!ConfirmsIdentity(source)) continue;
            return Complete(source, asset);
        }
        var cacheSource = LocalCache(cid, owner, timing);
        if (cacheSource != null && ConfirmsIdentity(cacheSource)) return cacheSource;
        if (cacheSource == null && ResolutionError == null && !retrySnapshot)
        {
            var alternate = AlternateSnapshot(cid, timing, ref unavailable, accept: ConfirmsIdentity);
            if (alternate != null) return Complete(alternate, null);
        }
        if (_missingIdentities.ContainsKey(cid))
        {
            MarkUnconfirmed();
            ResolutionError = "Cannot confirm missing dependency identity: " + cid;
            return null;
        }
        if (cacheSource == null && unavailable != null && ResolutionError == null)
        {
            MarkUnconfirmed();
            if (sourceFailure != null) failed?.Invoke(sourceFailure);
            ResolutionError = $"Dependency unavailable: owner={owner}; CID={cid}; {unavailable}";
        }
        return cacheSource;

        BridgeDependencyCopies.Source? Complete(BridgeDependencyCopies.Source source, AssetData? asset)
        {
            if (source.Builtin) return source;
            if (source.Extension.Equals(".MidMips", StringComparison.OrdinalIgnoreCase))
                return ResolveCache(cid, owner, source);
            if (!source.Extension.Equals(".Surface", StringComparison.OrdinalIgnoreCase) &&
                !source.Extension.Equals(".Material", StringComparison.OrdinalIgnoreCase)) return source;

            if (!_cacheEdges.TryGetValue(cid, out var caches))
            {
                if (BridgePreparedMaterials.TryMidMipDependencies(cid, out var preparedCaches))
                    caches = _cacheEdges[cid] = preparedCaches;
                else if (_preparedCache?.Invoke(cid) is string knownCache)
                {
                    caches = _cacheEdges[cid] = new[] { knownCache };
                    _cachePaths[knownCache] = Path.Combine(BridgeDependencyCopies.Folder(UnityEngine.Application.persistentDataPath, owner),
                        knownCache, "TS512_MB3.MidMips");
                }
                else
                {
                    if(_inspectSnapshots && source.Bytes[6]!=0)
                    {
                        if(!SnapshotHasMidMips(source,owner,timing,out bool required))return null;
                        if(!required)_cacheEdges[cid]=Array.Empty<string>();
                        else if(InspectCacheEdges(cid,owner,out var indexed))_cacheEdges[cid]=indexed;
                        else
                        {
                            ResolutionError??="Required native cache provenance unavailable: "+cid;return null;
                        }
                    }
                    string? path=null;
                    if(asset!=null && !_cacheEdges.ContainsKey(cid) && _localCache!=null && !_localCache(asset,out path,out var localError))
                    {Unconfirmed = _inspectSnapshots; ResolutionError=$"Historical material cache resolution: owner={owner}; CID={cid}; {localError}";return null;}
                    if (path != null)
                    {
                        string cacheCid = BridgeFileAccess.ReadText(path + ".cid").Trim();
                        if(!ValidCid(cacheCid)){ResolutionError="Invalid historical cache CID.";return null;}
                        _cachePaths[cacheCid] = path;
                        _cacheEdges[cid] = new[] { cacheCid };
                    }
                    else if (asset == null) { if(!_cacheEdges.ContainsKey(cid))_cacheEdges[cid] = Array.Empty<string>(); }
                    else if(!_cacheEdges.ContainsKey(cid))
                    {
                        if (!_nativeCaches(asset, out var resolved, out var cause))
                        {
                            if(_inspectSnapshots && InspectCacheEdges(cid,owner,out var indexed))
                            { _cacheEdges[cid]=indexed;resolved=Array.Empty<AssetData>(); }
                            else
                            {
                                ResolutionError ??= $"Dependency material resolution failed: owner={owner}; CID={cid}; {cause}";
                                return null;
                            }
                        }
                        if(!_cacheEdges.ContainsKey(cid) && !Material(asset,resolved))return null;
                    }
                    caches = _cacheEdges[cid];
                }
            }
            _visitedSurfaces.Add(cid);
            foreach (string cache in caches)
                if (_checkedMembership.TryGetValue(cache, out var membership) && !membership.Contains(cid))
                    {MarkUnconfirmed();ResolutionError="Recorded cache lacks required Surface membership: "+cid;return null;}
            source.SerializedReferences = BridgeDependencyCopies.References(source).Concat(caches)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            return source;
        }
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            failed?.Invoke(exception);
            Unconfirmed = _inspectSnapshots;
            ResolutionError = $"Dependency resolution: owner={owner}; CID={cid}; {exception.GetType().Name}: {exception.Message}";
            return null;
        }
    }
}
