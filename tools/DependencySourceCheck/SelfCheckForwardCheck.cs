using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;

internal static class SelfCheckForwardCheck
{
    internal static void Run()
    {
        string root=UnityEngine.Application.persistentDataPath;
        string[] owners={"b"+Guid.NewGuid(),"b"+Guid.NewGuid()};
        string surfaceCid=new string('1',32),cacheCid=new string('2',32);
        var surface=new AssetData(surfaceCid,()=>new MemoryStream(MidMipSnapshotCheck.Surface()));
        surface.Metadata.extension=".Surface";surface.Metadata.packaged=true;
        var cache=new MidMipCacheAsset(cacheCid,()=>new MemoryStream(MidMipSnapshotCheck.Cache(surfaceCid)));
        cache.Metadata.extension=".MidMips";cache.Metadata.fileName="TS512_MB3";
        AssetDatabase.global.Assets.Clear();BridgePreparedMaterials.Assets.Clear();BridgePreparedMaterials.MidMips.Clear();
        AssetDatabase.global.Assets.AddRange(new AssetData[]{surface,cache});
        foreach(string owner in owners)
        {
            var creation=new BridgeCreationDependencies(_=>new[]{cache});
            Check(BridgeDependencyPersistence.Save(owner,new[]{surfaceCid},creation,out _,out var error,out _),"create original cache snapshot: "+error);
            Check(!File.Exists(Path.Combine(root,"ImportedData",owner,"BridgeCacheEdges.txt")),"creation writes no relation ledger");
        }
        AssetDatabase.global.Assets.Remove(cache);
        int before=AssetDatabase.global.Scans;
        var scope=new BridgeInspectionScope(root,owners);
        foreach(string category in new[]{"ImportedData","BridgeBuilder",Path.Combine("StreamingData~","VT")})
        {
            var unavailable=Path.Combine(root,"unavailable-"+Guid.NewGuid());
            var invalidRoot=Path.Combine(unavailable,category);
            Directory.CreateDirectory(Path.GetDirectoryName(invalidRoot)!);
            File.WriteAllText(invalidRoot,"not a directory");
            var blocked=new BridgeInspectionScope(unavailable,owners);
            Check(!blocked.Complete && blocked.UnreadableOwners.Count==0,"shared root failure cannot classify owners: "+category);
            File.Delete(invalidRoot);
            Directory.CreateDirectory(invalidRoot);
            Check(new BridgeInspectionScope(unavailable,owners).Complete,"shared root can be retried: "+category);
        }
        Check(scope.PrepareCaches(out var preparationError),"shared preparation precedes all owner checks: "+preparationError);
        foreach(string owner in owners)
        {
            var context=scope.Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
            Check(BridgeDependencyPersistence.Save(owner,new[]{surfaceCid},context,out _,out var error,out var writes)&&writes==0,"unregistered owner caches recovered without ledger: "+error);
        }
        Check(AssetDatabase.global.Scans-before==1,"one typed cache traversal shared across owners");
        var failed=new BridgeInspectionCaches(()=>throw new IOException("not ready"),()=>Array.Empty<string>());
        Check(!failed.Prepare(out _),"unready native inventory aborts preparation");
        Check(!failed.TryFind(surfaceCid,owners[1],out _,out _)&&failed.Traversals==1,"failed traversal is not retried per owner");
        string obsolete=Path.Combine(root,"ImportedData",owners[0],"BridgeCacheEdges.txt");
        File.WriteAllText(obsolete,"invalid old ledger must never be parsed");
        var restarted=scope.Dependencies(owners[0],Array.Empty<BridgeInspectionAssets.Entry>());
        Check(BridgeDependencyPersistence.Save(owners[0],new[]{surfaceCid},restarted,out _,out var failure,out _),"obsolete ledger is ignored: "+failure);
        string backup=Path.Combine(Path.GetTempPath(),"BridgeSourceBackup-"+Guid.NewGuid());
        Check(BridgeCreationDependencies.RemoveObsoleteRelations(owners[0],backup,out var changed,out failure)&&changed&&!File.Exists(obsolete),"successful upgrade removes obsolete metadata: "+failure);
        Check(File.ReadAllText(Directory.GetFiles(backup,"BridgeCacheEdges.txt",SearchOption.AllDirectories).Single())=="invalid old ledger must never be parsed","obsolete original preserved exactly");
        Check(BridgeCreationDependencies.RemoveObsoleteRelations(owners[0],backup,out changed,out failure)&&!changed,"metadata cleanup idempotent");
        SnapshotOnly();
        SectionFallback();
    }

    private static void SectionFallback()
    {
        const string section = "e4ae3269ca164009fd1698e5b64ae94d";
        const string piece = "1a359b4be7e83676fef1ed61f29d6e4d";
        string root = UnityEngine.Application.persistentDataPath;
        string owner = "b" + Guid.NewGuid(), other = "b" + Guid.NewGuid();
        string folder = BridgeDependencyCopies.Folder(root, owner);
        string target = Path.Combine(folder, section + ".Prefab");
        // Synthetic binary CID edge and native section identity from the BXP replay.
        byte[] payload = NativePayloadCheck.Prefab("BXP Train Median 2\0CID:" + piece);
        string duplicate = Path.Combine(BridgeDependencyCopies.Folder(root, other), section + ".Prefab");
        Directory.CreateDirectory(Path.GetDirectoryName(duplicate)!);
        File.WriteAllBytes(duplicate, payload);
        File.WriteAllText(duplicate + ".cid", section);
        var assets = AssetDatabase.global.Assets;
        assets.Clear();
        int goodReads = 0;
        var locked = new AssetData(section, () => File.OpenRead(duplicate));
        var good = new AssetData(section, () => { ++goodReads; return new MemoryStream(payload); });
        var child = new AssetData(piece, () => new MemoryStream(System.Text.Encoding.UTF8.GetBytes("{\"$type\":\"0|Piece, Game\",\"name\":\"piece\"}")));
        BridgeCreationDependencies Inspect() => new BridgeInspectionScope(root, new[] { owner })
            .Dependencies(owner, Array.Empty<BridgeInspectionAssets.Entry>());
        bool Save(BridgeCreationDependencies context, out int writes) =>
            BridgeDependencyPersistence.Save(owner, new[] { section }, context, out _, out _, out writes);
        var context = Inspect();
        Check(!Save(context, out _) && !context.Unconfirmed, "absent section without a source is a confirmed missing dependency");
        assets.Add(locked);
        using (var hold = new FileStream(duplicate, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            context = Inspect();
            Check(!Save(context, out var written) && written == 0 && context.Unconfirmed,
                "exclusive lock without an alternate is retryable");
            assets.AddRange(new[] { good, child });
            context = Inspect();
            Check(Save(context, out written) && written == 4 && !context.Unconfirmed && goodReads == 1
                && File.ReadAllBytes(target).SequenceEqual(payload) && File.ReadAllText(target + ".cid") == section,
                "locked first source falls through to a readable section with the same CID and its piece");
        }
        using (var hold = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            context = Inspect();
            Check(!Save(context, out var written) && written == 0 && context.Unconfirmed,
                "readable source cannot bypass a locked destination preflight");
        }
        assets.Clear();
        context = Inspect();
        Check(Save(context, out var writes) && writes == 0 && !context.Unconfirmed,
            "saved section and piece survive removal of the source mod");
        File.Delete(target + ".cid");
        context = Inspect();
        Check(!Save(context, out writes) && context.Unconfirmed && writes == 0, "no identity proof preserves the bridge");
        assets.Add(good);
        Check(Save(Inspect(), out writes) && writes == 1 && File.ReadAllText(target + ".cid") == section,
            "only the missing identity is restored");
        assets.Clear();
        foreach (int length in new[] { 0, 8, 31 })
        {
            File.WriteAllText(target + ".cid",section[..length]);
            context = Inspect();
            Check(!Save(context,out writes) && context.Unconfirmed && writes == 0,
                "partial identity without proof is retryable, length=" + length);
            assets.Add(good);
            Check(Save(Inspect(),out writes) && writes == 1 && File.ReadAllText(target + ".cid") == section
                && File.ReadAllBytes(target).SequenceEqual(payload), "confirmed prefix repaired, length=" + length);
            assets.Clear();
            Check(Save(Inspect(),out writes) && writes == 0, "repaired pair stays independent after restart");
        }
        File.WriteAllText(target + ".cid", "not-a-cid");
        context = Inspect();
        Check(!Save(context,out writes) && context.Unconfirmed && writes == 0, "unrecognized partial identity never authorizes retirement");
        File.WriteAllText(target + ".cid",section);
        foreach (int length in new[] { 0, 16 })
        {
            File.WriteAllBytes(target, payload[..length]);
            Check(!Save(Inspect(), out writes) && writes == 0, "truncated dependency rejected");
        }
        File.WriteAllBytes(target, payload);
        File.WriteAllText(target + ".cid", section.ToUpperInvariant());
        Check(Save(Inspect(), out writes) && writes == 0 && File.ReadAllText(target + ".cid") == section.ToUpperInvariant(),
            "equivalent hex case in the original CID sidecar does not trigger a rewrite or a conflict");
        File.WriteAllText(target + ".cid", piece);
        assets.Add(good);
        context = Inspect();
        Check(!Save(context, out writes) && !context.Unconfirmed && writes == 0 && File.ReadAllText(target + ".cid") == piece,
            "alternate cannot override conflicting owner identity");
        assets.Clear();
        File.Delete(target);
        File.Delete(target + ".cid");
        var stale = new AssetData(section,()=>File.OpenRead(duplicate));
        stale.Metadata.path = duplicate;
        stale.Metadata.packaged = false;
        File.WriteAllText(duplicate+".cid",piece);
        assets.Add(stale);
        context = Inspect();
        Check(!Save(context,out writes) && context.Unconfirmed && writes == 0 && !File.Exists(target),
            "old registration cannot re-label a changed loose file");
        File.WriteAllText(duplicate+".cid",section);
        assets.Clear();
        // A cold native index assigns a different session ID when the sidecar
        // is broken. There is then no registration under the requested ID.
        var privateFile = Path.Combine(root,"ImportedData",owner,"Appearance","test.Texture");
        Directory.CreateDirectory(Path.GetDirectoryName(privateFile)!);
        File.WriteAllBytes(privateFile,FixturePersistence.Texture());
        foreach (string? partial in new string?[] { null, "", "ab12" })
        {
            if (partial != null) File.WriteAllText(privateFile+".cid",partial);
            context = Inspect();
            Check(!Save(context,out writes) && context.Unconfirmed && writes == 0 && File.Exists(privateFile),
                "cold missing registration with an unconfirmed private asset retains the owner");
        }
        File.WriteAllText(privateFile+".cid",piece);
        context = Inspect();
        Check(!Save(context,out writes) && !context.Unconfirmed && writes == 0,
            "a genuinely missing dependency remains distinguishable when all private identities are valid");
        var hidden = "b" + Guid.NewGuid();
        var alternate = Path.Combine(BridgeDependencyCopies.Folder(root, hidden), section + ".Prefab");
        Directory.CreateDirectory(Path.GetDirectoryName(alternate)!);
        File.WriteAllBytes(alternate, payload);
        File.WriteAllText(alternate + ".cid", section);
        assets.Add(locked);
        using (var hold = new FileStream(duplicate, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var inventory = new BridgeInspectionScope(root, new[] { owner, other, hidden });
            context = inventory.Dependencies(owner, Array.Empty<BridgeInspectionAssets.Entry>());
            Check(Save(context, out writes) && writes == 2 && !context.Unconfirmed
                && File.ReadAllBytes(target).SequenceEqual(payload) && File.ReadAllBytes(alternate).SequenceEqual(payload)
                && File.ReadAllText(alternate + ".cid") == section,
                "locked registration cannot hide a readable same-database snapshot owned by another bridge");
        }
        assets.Clear();
        var unavailableOwner = "b" + Guid.NewGuid();
        int reads = 0;
        var blocked = new AssetData(section, () => { reads++; return File.OpenRead(duplicate); });
        blocked.Metadata.path = duplicate; blocked.Metadata.packaged = false;
        assets.Add(blocked);
        BridgeFileAccess.BlockOwner(other);
        try
        {
            var isolated = new BridgeInspectionScope(root, new[] { unavailableOwner, other });
            context = isolated.Dependencies(unavailableOwner, Array.Empty<BridgeInspectionAssets.Entry>());
            Check(!BridgeDependencyPersistence.Save(unavailableOwner, new[] { section }, context, out _, out _, out writes)
                && context.Unconfirmed && writes == 0 && reads == 0, "unresolved mapping cannot supply a dependency or authorize removal");
            var found = new AssetData(section, () => File.OpenRead(alternate));
            found.Metadata.path = alternate; found.Metadata.packaged = false;
            assets.Add(found); assets.Add(child);
            context = isolated.Dependencies(unavailableOwner, Array.Empty<BridgeInspectionAssets.Entry>());
            Check(isolated.Find(section, unavailableOwner) == alternate &&
                BridgeDependencyPersistence.Save(unavailableOwner, new[] { section }, context, out _, out _, out writes)
                && !context.Unconfirmed && writes == 4 && reads == 0, "blocked registration does not shadow a clean donor");
        }
        finally { BridgeFileAccess.ResetBlockedOwners(); assets.Clear(); }
    }
    private static void SnapshotOnly()
    {
        AssetDatabase.global.Assets.Clear();
        string owner="b"+Guid.NewGuid(),cid=new string('a',32),texture=new string('b',32),cache=new string('c',32);
        string folder=BridgeDependencyCopies.Folder(UnityEngine.Application.persistentDataPath,owner);
        void Save(string id,string ext,byte[] bytes)
        {Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,id+ext),bytes);File.WriteAllText(Path.Combine(folder,id+ext+".cid"),id);}
        byte[] Surface()
        {
            using var output=new MemoryStream();using var w=new BinaryWriter(output);
            w.Write((ushort)1);w.Write(0);w.Write(true);w.Write(1);
            for(int stack=0;stack<2;stack++)
            {w.Write(512);w.Write(512);w.Write(new byte[64]);for(int layer=0;layer<4;layer++)w.Write(Enumerable.Repeat((byte)(stack==0&&layer==0?0xbb:0),16).ToArray());}
            for(int i=0;i<7;i++)w.Write((byte)0);return output.ToArray();
        }
        byte[] Header(int levels) => NativePayloadCheck.VTTexture(levels);
        Save(cid,".Surface",Surface());Save(texture,".VTTexture",Header(0));
        BridgeInspectionScope Scope()=>new(UnityEngine.Application.persistentDataPath,new[]{owner});
        var zero=Scope();Check(zero.PrepareCaches(out _),"zero-mip preparation");
        var request=zero.Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
        Check(BridgeDependencyPersistence.Save(owner,new[]{cid},request,out var count,out var error,out var writes)&&count==2&&writes==0,"owner-only VT zero-mip header needs no cache or ledger: "+error);
        File.Delete(Path.Combine(folder,texture+".VTTexture"));
        var blocked = new AssetData(texture, () => throw new IOException("busy VT stream"));
        var available = new AssetData(texture, () => new MemoryStream(Header(0)));
        blocked.Metadata.extension = available.Metadata.extension = ".VTTexture";
        AssetDatabase.global.Assets.Add(blocked);
        request=Scope().Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
        Check(!BridgeDependencyPersistence.Save(owner,new[]{cid},request,out _,out _,out writes) && writes == 0 && request.Unconfirmed,
            "blocked virtual texture header with no alternate remains retryable");
        var shortHeader = new AssetData(texture, () => new MemoryStream(Header(3)[..5]));
        shortHeader.Metadata.extension = ".VTTexture";
        AssetDatabase.global.Assets.Add(shortHeader);
        AssetDatabase.global.Assets.Add(available);
        request=Scope().Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
        Check(BridgeDependencyPersistence.Save(owner,new[]{cid},request,out count,out error,out writes) && count==2 && writes==1 && !request.Unconfirmed,
            "an invalid VT header cannot hide the readable zero-mip alternative: "+error);
        AssetDatabase.global.Assets.Clear();
        Save(texture,".VTTexture",Header(3));
        var missing=Scope();Check(missing.PrepareCaches(out _),"missing-cache preparation completed");
        request=missing.Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
        Check(!BridgeDependencyPersistence.Save(owner,new[]{cid},request,out _,out error,out _)&&!request.Unconfirmed&&error.Contains("Required native cache"),"required missing cache is explicit after completed preparation: "+error);
        string cachePath=Path.Combine(folder,cache,"TS512_MB3.MidMips");Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
        string second=new string('d',32);Save(second,".Surface",Surface());
        File.WriteAllBytes(cachePath,MidMipSnapshotCheck.Cache(cid,second));File.WriteAllText(cachePath+".cid",cache);
        string donor = "b" + Guid.NewGuid();
        var foreign = Path.Combine(BridgeDependencyCopies.Folder(UnityEngine.Application.persistentDataPath,donor),cache,Path.GetFileName(cachePath));
        Directory.CreateDirectory(Path.GetDirectoryName(foreign)!);
        File.Move(cachePath,foreign);
        File.Move(cachePath+".cid",foreign+".cid");
        var both = new BridgeInspectionScope(UnityEngine.Application.persistentDataPath, new[] {owner,donor});
        Check(both.PrepareCaches(out _),"foreign cache preparation");
        request=both.Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
        Check(BridgeDependencyPersistence.Save(owner,new[]{cid,second},request,out count,out error,out writes)
            && writes==2 && File.ReadAllBytes(cachePath).SequenceEqual(File.ReadAllBytes(foreign))
            && File.ReadAllText(cachePath+".cid")==cache && !request.Files.Contains(foreign),
            "cache recovery publishes a complete independent pair: "+error);
        var cachedBytes = File.ReadAllBytes(cachePath);
        var registered = new MidMipCacheAsset(cache, () => File.OpenRead(foreign));
        registered.Metadata.path = foreign; registered.Metadata.extension = ".MidMips";
        registered.Metadata.fileName = "TS512_MB3"; registered.Metadata.packaged = false;
        var different = cachedBytes.ToArray(); different[^1] ^= 1;
        AssetDatabase.global.Assets.Add(registered);
        foreach (var other in new[] { different, cachedBytes[..16] })
        {
            File.WriteAllBytes(foreign, other);
            var inventory = new BridgeInspectionScope(UnityEngine.Application.persistentDataPath, new[] { donor, owner });
            inventory.PrepareCaches(out _);
            request = inventory.Dependencies(owner, Array.Empty<BridgeInspectionAssets.Entry>());
            Check(BridgeDependencyPersistence.Save(owner, new[]{cid,second}, request, out count, out error, out writes)
                && writes == 0 && !request.Unconfirmed && request.Files.Contains(cachePath)
                && !request.Files.Contains(foreign) && File.ReadAllBytes(cachePath).SequenceEqual(cachedBytes)
                && File.ReadAllBytes(foreign).SequenceEqual(other) && inventory.CacheTraversals == 1,
                "complete cache wins over damaged sole registration, donor bytes=" + other.Length + ": " + error);
            request = inventory.Dependencies(owner, Array.Empty<BridgeInspectionAssets.Entry>());
            Check(BridgeDependencyPersistence.Save(owner, new[]{cache}, request, out count, out error, out writes)
                && writes == 0 && request.Files.Contains(cachePath), "exact cache seed also prefers owner path: " + error);
        }
        File.WriteAllBytes(foreign, cachedBytes);
        AssetDatabase.global.Assets.Clear();
        File.Delete(cachePath + ".cid");
        File.WriteAllBytes(foreign, different);
        var mismatch = new BridgeInspectionScope(UnityEngine.Application.persistentDataPath, new[] { donor, owner });
        mismatch.PrepareCaches(out _);
        request = mismatch.Dependencies(owner, Array.Empty<BridgeInspectionAssets.Entry>());
        Check(!BridgeDependencyPersistence.Save(owner, new[]{cid}, request, out _, out error, out writes)
            && writes == 0 && request.Unconfirmed && !File.Exists(cachePath+".cid"),
            "different same-CID cache cannot confirm missing identity or authorize removal: " + error);
        File.WriteAllBytes(foreign, cachedBytes);
        var firstMissing = new BridgeInspectionCaches(() => Array.Empty<MidMipCacheAsset>(),
            () => new[] {cachePath,foreign});
        Check(firstMissing.Prepare(out _), "missing cache identity is resolved after inventory");
        request = new BridgeCreationDependencies(_ => Array.Empty<AssetData>());
        var orphan = new MidMipCacheAsset(cache, () => File.OpenRead(cachePath));
        orphan.Metadata.path = cachePath; orphan.Metadata.extension = ".MidMips";
        orphan.Metadata.fileName = "TS512_MB3"; orphan.Metadata.packaged = false;
        request.Inspect(firstMissing, (string _, out IEnumerable<AssetData> found, out string? cause) =>
        { found = new[] { orphan }; cause = null; return true; });
        Check(BridgeDependencyPersistence.Save(owner,new[]{cid,second},request,out count,out error,out writes)
            && writes==1 && File.ReadAllText(cachePath+".cid")==cache, "repair cache identity only: "+error);
        File.Delete(foreign);
        File.Delete(foreign+".cid");
        var ready=Scope();Check(ready.PrepareCaches(out _),"owner-only cache preparation");
        var before=Directory.GetFiles(Path.GetDirectoryName(folder)!,"*",SearchOption.AllDirectories).OrderBy(x=>x).ToArray();
        request=ready.Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
        Check(BridgeDependencyPersistence.Save(owner,new[]{cid,second},request,out count,out error,out writes)&&count==4&&writes==0,"owner-only primary/duplicate Surface identities share one cache without native handles: "+error);
        Check(before.SequenceEqual(Directory.GetFiles(Path.GetDirectoryName(folder)!,"*",SearchOption.AllDirectories).OrderBy(x=>x)),"self-check adds no owner files or duplicate caches");
        File.WriteAllText(cachePath+".cid", texture);
        request=ready.Dependencies(owner,Array.Empty<BridgeInspectionAssets.Entry>());
        Check(!BridgeDependencyPersistence.Save(owner,new[]{cid},request,out _,out error,out writes)
            && writes == 0 && request.Unconfirmed && File.ReadAllText(cachePath+".cid") == texture,
            "a new resolution reads changed MidMips identity even with the same inventory");
        File.WriteAllText(cachePath+".cid", cache);
        // A pre-relocation generated cache lived under its Surface CID. Its
        // sidecar, not this directory name, identifies the cache.
        var historical = Path.Combine(Path.GetDirectoryName(folder)!, "Appearance", "MidMips", cid, Path.GetFileName(cachePath));
        Directory.CreateDirectory(Path.GetDirectoryName(historical)!);
        File.Copy(cachePath, historical); File.Copy(cachePath + ".cid", historical + ".cid");
        var legacy = new BridgeInspectionCaches(() => Array.Empty<MidMipCacheAsset>(), () => new[] { historical });
        Check(legacy.Prepare(out _) && legacy.OwnerPath(owner, cid) == null && legacy.OwnerPath(owner, cache) == historical,
            "historical generated cache does not shadow its Surface CID");
        File.Delete(historical); File.Delete(historical+".cid");
        File.WriteAllBytes(cachePath,new byte[8]);var corrupt=Scope();
        Check(!corrupt.PrepareCaches(out error)&&error!=null,"corrupt cache aborts shared preflight before owner mutation");
    }
    private static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
}

namespace BridgeBuilder.Runtime
{
    internal static class BridgeInspectionAssets {internal sealed class Entry {internal AssetData Asset=null!;}}
    internal static class BridgePreparedMaterialFiles {internal static string? CacheFor(string cid)=>null;}
}
namespace BridgeBuilder.Bridges
{
    internal static class MovableLaneMidMips {internal static bool TryCachesByIdentity(string cid,out IEnumerable<AssetData> caches,out string? error){caches=Array.Empty<AssetData>();error="Native index not ready";return false;}internal static bool TryOwnedCachePath(AssetData a,string owner,out string? path,out string? error){path=null;error=null;return true;}internal static bool TryRequiredCaches(AssetData a,string owner,out IEnumerable<AssetData> caches,out string? error){caches=Array.Empty<AssetData>();error="Unexpected native adapter";return false;}}
}
