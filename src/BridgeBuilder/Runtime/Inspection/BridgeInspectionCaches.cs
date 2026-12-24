using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Runtime;

// Prepared once before owner checks, shared for the inspection. Never persisted or used by creation.
internal sealed class BridgeInspectionCaches
{
    internal sealed class Entry
    {
        internal string Cid="", Path="";
        internal AssetData? Asset;
    }
    private readonly Func<IEnumerable<MidMipCacheAsset>> _registered;
    private readonly Func<IEnumerable<string>> _paths;
    private readonly Dictionary<string,List<Entry>> _members=new(StringComparer.OrdinalIgnoreCase);
    // A native database can expose a single registration for several copies.
    // Keep the physical owner path even if its header or sidecar was unreadable.
    private readonly Dictionary<string,string> _ownerPaths=new(StringComparer.OrdinalIgnoreCase);
    internal string? OwnerPath(string owner,string cid) =>
        _ownerPaths.TryGetValue(owner + "/" + cid, out var path) ? path : null;
    private bool _built;
    private string? _error;
#if DEBUG && BRIDGE_PROFILING
    internal int Traversals { get; private set; }
#endif
    internal BridgeInspectionCaches(Func<IEnumerable<MidMipCacheAsset>> registered,Func<IEnumerable<string>> paths)
    { _registered=registered;_paths=paths; }

    internal bool Prepare(out string? error)
    { if(!_built)Build();error=_error;return error==null; }

    internal bool TryFind(string surface,string owner,out Entry[] entries,out string? error)
    {
        entries=Array.Empty<Entry>();error=null;
        if(_members.TryGetValue(surface,out var found))
        {
            var local=found.Where(x=>BridgeDependencyPersistence.BelongsTo(x.Path,owner)).ToList();
            entries=(local.Count == 0 ? found : local).GroupBy(x=>x.Cid,StringComparer.OrdinalIgnoreCase)
                .Select(g=>g.First()).ToArray();
            return true;
        }
        error=_error;return error==null;
    }

    private void Build()
    {
        _built=true;
#if DEBUG && BRIDGE_PROFILING
        Traversals++;
#endif
        var readPaths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var missing = new List<string>();
        bool Accept(string path)
        {
            if (!readPaths.Add(Path.GetFullPath(BridgeFileAccess.Logical(path)))) return false;
            if (!BridgeDependencyPersistence.TryPathOwner(path, out var owner)) return BridgeFileAccess.Exists(path);
            if (BridgeFileAccess.BlockedOwner(owner))
            { _error ??= "Unresolved cache directory mapping: " + owner; return false; }
            // Historical generated caches used the Surface CID as their folder.
            // Only dependency snapshots may infer a lookup key from this path.
            string directory = Path.GetFileName(Path.GetDirectoryName(path)!);
            if (directory.Length == 32 && BridgeAssetInfo.IsDependencyPath(path, owner))
                _ownerPaths[owner + "/" + directory] = path;
            if (!BridgeFileAccess.Exists(path)) return false;
            if (!BridgeFileAccess.Exists(path + ".cid") ||
                (directory.Length == 32 && BridgeDependencyCopies.IsPartialIdentity(BridgeFileAccess.ReadText(path + ".cid").Trim(),directory)))
            { missing.Add(path); return false; }
            return true;
        }
        void Read(Entry entry,Func<Stream> open)
        {
            try
            {
                using var stream=open();
                if(!BridgeMidMipReferences.TryRead(stream,out var surfaces,out var failure))
                { _error??="Native cache membership unavailable: "+entry.Cid+"; "+failure;return; }
                if (BridgeDependencyPersistence.TryPathOwner(entry.Path, out var owner))
                    _ownerPaths[owner + "/" + entry.Cid] = entry.Path;
                foreach(string surface in surfaces)
                {
                    if(!_members.TryGetValue(surface,out var list))_members.Add(surface,list=new List<Entry>());
                    list.Add(entry);
                }
            }
            catch (Exception exception) when (exception is not UnauthorizedAccessException){_error??="Native cache inspection: "+entry.Cid+"; "+exception.Message;}
        }
        try
        {
            // One typed native-cache enumeration, not an all-asset index.
            foreach(var asset in _registered())
            {
                try
                {
                var meta=asset.GetMeta();string path=meta.packaged?"":meta.path;
                if(!string.IsNullOrEmpty(path))
                {
                    if(!Accept(path))continue;
                    if (!BridgeDependencyPersistence.MatchesRegistration(path,asset.id.guid.ToString()))
                    { _error ??= "Cache registration sidecar mismatch: " + path; continue; }
                }
                // A cached database stream may refer to an earlier registration.
                // For a verified loose pair use the file also consumed by LocalCache.
                Read(new Entry{Cid=asset.id.guid.ToString(),Asset=asset,Path=path},
                    string.IsNullOrEmpty(path) ? asset.GetReadStream : () => BridgeFileAccess.OpenRead(path));
                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException){_error??="Native cache metadata unavailable: "+exception.Message;}
            }
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException){_error??="Native cache registrations unavailable: "+exception.Message;}
        // Reuse the existing inspection path inventory; no extra directory enumeration.
        foreach(string path in _paths().Where(p=>p.EndsWith(".MidMips",StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (!Accept(path)) continue;
                string cid=BridgeFileAccess.ReadText(path+".cid").Trim();
                if(!System.Text.RegularExpressions.Regex.IsMatch(cid,@"\A[a-fA-F0-9]{32}\z"))
                {_error??="Invalid native cache sidecar: "+path;continue;}
                Read(new Entry{Cid=cid,Path=path},()=>BridgeFileAccess.OpenRead(path));
            }
            catch (Exception exception) when (exception is not UnauthorizedAccessException){_error??="Owner cache inspection: "+path+"; "+exception.Message;}
        }
        if (missing.Count == 0) return;
        // Inventory order is arbitrary. Only complete pairs can vouch for the
        // canonical CID directory. The writer must still compare every byte.
        var known = new HashSet<string>(_members.Values.SelectMany(list => list).Select(x => x.Cid),
            StringComparer.OrdinalIgnoreCase);
        foreach (string path in missing)
            if (!known.Contains(Path.GetFileName(Path.GetDirectoryName(path)!)))
                _error ??= "Native cache sidecar unavailable: " + path;
    }
}
