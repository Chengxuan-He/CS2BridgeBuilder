using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BridgeBuilder;
using BridgeBuilder.Bridges;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Infrastructure;

// Engine boundary doubles exercise production owner selection and zero-level
// dispatch. Native reservation/load is verified separately by the Unity fixture.
internal static class RuntimeBoundaryTests
{
    internal static void Run(byte[] nativeCache, string sourceCid)
    {
        foreach(var invalid in new[]{nativeCache[..^1],new byte[4]})
        {
            using var malformed=new MemoryStream(invalid,false);
            if(MovableMidMipSubset.TryCopy(malformed,sourceCid,new string('b',32),512,3,out var partial,out var error) || partial!=null || error==null)throw new Exception("Malformed cache escaped explicit failed result");
        }
        using(var missing=new MemoryStream(nativeCache,false))
            if(!MovableMidMipSubset.TryCopy(missing,new string('0',32),new string('b',32),512,3,out var partial,out var error) || partial!=null || error!=null)throw new Exception("Valid absent membership confused with malformed cache");
        const string owner = "b00000000-0000-0000-0000-000000000001";
        Unity.Entities.World.DefaultGameObjectInjectionWorld = new Unity.Entities.World();
        var db = new Database(); AssetDatabase.global = db; AssetDatabase.user = new Database();
        var source = new SurfaceAsset { id = new(sourceCid), database = db, isBuiltin = true };
        var target = new SurfaceAsset { id = new(new string('b', 32)), database = AssetDatabase.user };
        var texture = new AssetData { id = new(new string('a', 32)), database = db, isBuiltin = true };
        source.preProcessedTextureGuids = new[] { texture.id.guid }; db.Items.Add(texture);
        var forbidden = new MidMipCacheAsset { id = new(new string('c', 32)), database = db,
            Path = Path.Combine(UnityEngine.Application.persistentDataPath, "ImportedData", owner, "Appearance", "TS512_MB3.MidMips"),
            Bytes = nativeCache, ForbidRead = true };
        forbidden.tags.Add("TS512_MB3"); db.Items.Add(forbidden);
        var stale = new MidMipCacheAsset { id = new(new string('d', 32)), database = db,
            Path = Path.Combine(UnityEngine.Application.persistentDataPath, "ImportedData", "b00000000-0000-0000-0000-000000000002", "Dependencies", "TS512_MB3.MidMips"),
            ForbidRead = true };
        stale.tags.Add("TS512_MB3"); db.Items.Add(stale);
        var assets = new List<AssetData>();
        var denied = new UnauthorizedAccessException("native texture read");
        texture.OpenFailure = denied;
        ExpectDiagnostic(denied, () => MovableLaneMidMips.TryComplete(source, target, owner, null, assets, out _));
        ExpectDiagnostic(denied, () => MovableLaneMidMips.TryCompletePrepared(source, target, out _));
        ExpectDiagnostic(denied, () => MovableLaneMidMips.TryRequiredCaches(source, out _, out _));
        texture.OpenFailure = new InvalidDataException("malformed input");
        ExpectDiagnostic(null, () => MovableLaneMidMips.TryComplete(source, target, owner, null, assets, out _));
        texture.OpenFailure = null;
        texture.Bytes = new byte[1];
        ExpectDiagnostic(null, () => MovableLaneMidMips.TryComplete(source, target, owner, null, assets, out _));
        if (assets.Count != 0 || target.Reservations != 0) throw new Exception("Failed texture opened an output");
        foreach (var test in new[] { (0, 7), (3, 0) })
        {
            texture.Bytes = Header(test.Item1, test.Item2);
            Complete(source, target, owner, null, assets);
            if (target.Reservations != 1 || target.Loads != 1 || target.LastLevels != 0 ||
                !ReferenceEquals(target.PreReservedAtlassingInfos, target.VTAtlassingInfos)) throw new Exception("Zero-level VT initialization was lost or repeated.");
            if (assets.Count != 0 || forbidden.ReadCount != 0 || stale.ReadCount != 0)
                throw new Exception("Zero/empty source touched caches.");
        }
        texture.Bytes = Header(0, 7);
        var prepared = new SurfaceAsset { isVTMaterial = true };
        CompletePrepared(source, prepared);
        var reservation = prepared.PreReservedAtlassingInfos;
        prepared.VTAtlassingInfos = null; // Real native unload behavior is tested in Unity.
        CompletePrepared(source, prepared);
        if (prepared.Reservations != 1 || prepared.Loads != 1 || !ReferenceEquals(reservation, prepared.PreReservedAtlassingInfos))
            throw new Exception("Prepared zero-mid retry replaced the native reservation.");
        texture.Bytes = Header(3, 7);
        var cached = new SurfaceAsset { isVTMaterial = true, PreReservedAtlassingInfos = Array.Empty<Colossal.IO.AssetDatabase.VirtualTexturing.VTAtlassingInfo>() };
        CompletePrepared(source, cached);
        if (cached.Reservations != 0 || cached.Loads != 0) throw new Exception("Prepared positive cache was reinitialized.");
        ExpectFailure(() => Complete(source, target, owner, null, assets));
        if (forbidden.ReadCount != 0 || stale.ReadCount != 0) throw new Exception("Generated owner was opened.");
        var original = new MidMipCacheAsset { id = new(new string('e', 32)), database = db, isBuiltin = true, Bytes = nativeCache };
        source.uri = "assetdb://test/UK%20Pack.cok@Road/Real.Surface";
        original.uri = "assetdb://test/UK%20Pack.cok@StreamingData~/TS512_MB3.MidMips";
        original.tags.Add("TS512_MB3"); db.Items.Add(original);
        original.OpenFailure = denied;
        ExpectDiagnostic(denied, () => MovableLaneMidMips.TryComplete(source, target, owner, null, assets, out _));
        original.OpenFailure = null;
        var failedWrite = new IOException("native cache write");
        var cleanup = new List<AssetData>();
        AssetDatabase.user.WriteFailure = failedWrite;
        string? rollbackReason = null;
        try
        {
            ExpectDiagnostic(failedWrite,
                () => MovableLaneMidMips.TryComplete(source, target, owner, null, cleanup, out rollbackReason));
        }
        finally { AssetDatabase.user.WriteFailure = null; }
        // The conversion caller rolls back the provisional handles only when error is set.
        if (string.IsNullOrEmpty(rollbackReason) || cleanup.Count != 1 ||
            !AssetDatabase.user.Items.Remove(cleanup.Single()) || AssetDatabase.user.Items.Count != 0)
            throw new Exception("Provisional native cache lost before failed-creation cleanup");
        Console.WriteLine("PASS mip I/O: source denial, malformed data, original write cause, cleanup handle");
        Complete(source, target, owner + " Moving Road Piece 2", null, assets);
        if (assets.Count != 1 || !assets[0].Path.Contains(owner + "/Appearance/MidMips/" + assets[0].id.guid) ||
            !assets[0].Path.EndsWith("/TS512_MB3") || forbidden.ReadCount != 0 || stale.ReadCount != 0)
            throw new Exception("Owner-local native cache output mismatch.");
        var streaming = Unity.Entities.World.DefaultGameObjectInjectionWorld.Streaming;
        if (streaming.Refreshes != 1 || !ReferenceEquals(streaming.LastDatabase, AssetDatabase.user)) throw new Exception("Permanent refresh mismatch.");
        // Now use only the active tile association; neither package URI can name this cache.
        original.uri = "assetdb://test/UnrelatedPackage.cok@Custom.MidMips";
        source.PreReservedAtlassingInfos = new[]{new Colossal.IO.AssetDatabase.VirtualTexturing.VTAtlassingInfo(2,8)};
        BridgeBuilder.Runtime.BridgeFileAccess.BlockOwner(owner);
        source.preProcessedTextureGuids = new[] { forbidden.id.guid };
        ExpectFailure(() => CompletePrepared(source, prepared));
        source.preProcessedTextureGuids = new[] { texture.id.guid };
        streaming.Indexed[(2,20002)] = new Colossal.IO.AssetDatabase.VirtualTexturing.ObjectEntry(new Colossal.IO.AssetDatabase.VirtualTexturing.AtlasMaterialsGrouper{asset=forbidden});
        ExpectFailure(() => Complete(source, target, owner, null, new()));
        if (forbidden.ReadCount != 0) throw new Exception("Mapped cache was read.");
        BridgeBuilder.Runtime.BridgeFileAccess.ResetBlockedOwners();
        streaming.Indexed[(2,20002)] = new Colossal.IO.AssetDatabase.VirtualTexturing.ObjectEntry(new Colossal.IO.AssetDatabase.VirtualTexturing.AtlasMaterialsGrouper{asset=original});
        var preview = new PreviewGeometry(); var previewAssets = new List<AssetData>();
        Complete(source, target, "tmp00000000-0000-0000-0000-000000000003 Moving Road Piece 2", preview, previewAssets);
        if (previewAssets.Count != 1 || !ReferenceEquals(previewAssets[0].database, preview.NativeAssets) ||
            !ReferenceEquals(streaming.LastDatabase, preview.NativeAssets)) throw new Exception("Preview database isolation mismatch.");
        var zero = new AssetData { id = new(new string('f', 32)), database = db, isBuiltin = true, Bytes = Header(0, 7) };
        db.Items.Add(zero); source.preProcessedTextureGuids = new[] { texture.id.guid, zero.id.guid };
        int priorReads = original.ReadCount;
        ExpectFailure(() => Complete(source, target, owner, null, new()));
        if (original.ReadCount != priorReads) throw new Exception("Mixed zero/3 source reached cache loading.");
        Console.WriteLine("PASS runtime boundary: zero/empty, mixed zero/3, missing original, current/other/stale-owner exclusion before read, permanent and private-preview refresh.");
    }
    static void Complete(SurfaceAsset source,SurfaceAsset target,string owner,PreviewGeometry? preview,List<AssetData> assets)
    {if(!MovableLaneMidMips.TryComplete(source,target,owner,preview,assets,out var error))throw new InvalidDataException(error);}
    static void CompletePrepared(SurfaceAsset source,SurfaceAsset target)
    {if(!MovableLaneMidMips.TryCompletePrepared(source,target,out var error))throw new InvalidDataException(error);}
    static void ExpectFailure(Action action) { try { action(); } catch (InvalidDataException) { return; } throw new Exception("Expected native boundary failure."); }
    static void ExpectDiagnostic(Exception? original, Func<bool> action)
    {
        using var diagnostics = new BridgeCreationDiagnostics(ExportReport.FileFailure);
        if (action() || !ReferenceEquals(diagnostics.FileError, original))
            throw new Exception("Unexpected native file classification", diagnostics.FileError);
    }
    static byte[] Header(int levels, int tail)
    {
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        writer.Write((ushort)1); writer.Write((byte)0); writer.Write(new byte[8]); writer.Write((ushort)levels);
        writer.Write(new byte[5]); writer.Write(tail); return stream.ToArray();
    }
}

namespace Colossal
{
    public readonly record struct Hash128(string Value) { public static Hash128 Parse(string value)=>new(value); public bool isValid => Value != null && Value.Any(c => c != '0'); public override string ToString() => Value; }
}
namespace Colossal.IO.AssetDatabase
{
    public readonly record struct Identifier(Colossal.Hash128 guid) { public Identifier(string value) : this(new Colossal.Hash128(value)) { } }
    public enum EscapeStrategy { None }
    public record AssetDataPath(string Directory, string Name) { public static AssetDataPath Create(string d, string n, EscapeStrategy _) => new(d, n); }
    public class AssetData
    {
        public string name="fixture"; public string uri = ""; public Identifier id; public Database database = null!; public bool isBuiltin, ForbidRead; public string Path = "original";
        public byte[] Bytes = Array.Empty<byte>(); public int ReadCount; public readonly List<string> tags = new();
        public (string path, string subPath) GetMeta() => (Path, Path);
        public Exception? OpenFailure;
        public Stream GetReadStream() { ReadCount++; if (OpenFailure != null) throw OpenFailure; if (ForbidRead) throw new Exception("Forbidden source was read."); return new MemoryStream(Bytes, false); }
        public Stream GetWriteStream() => database.WriteFailure != null ? throw database.WriteFailure : new SavedStream(bytes => Bytes = bytes);
        sealed class SavedStream : MemoryStream { readonly Action<byte[]> save; internal SavedStream(Action<byte[]> save) { this.save = save; } protected override void Dispose(bool disposing) { if (disposing) save(ToArray()); base.Dispose(disposing); } }
    }
    public class MidMipCacheAsset : AssetData { }
    public class SurfaceAsset : AssetData { public bool isVTMaterial = true; public VirtualTexturing.VTAtlassingInfo[]? VTAtlassingInfos, PreReservedAtlassingInfos; public void LoadHeader(){} public int GetMipBiasOverride()=>0; public VirtualTexturing.Size GetUnbiasedStackTextureSize(int stack)=>new(1024,1024); public void PreRegisterToVT(VirtualTexturing.VTAtlassingInfo[]? reservation) => PreReservedAtlassingInfos = reservation; public int Reservations, Loads, LastLevels; public void RegisterToVT(VirtualTexturing.TextureStreamingSystem s) { Reservations++; VTAtlassingInfos = Array.Empty<VirtualTexturing.VTAtlassingInfo>(); } public void LoadVTAsync(VirtualTexturing.TextureStreamingSystem s, int bias, int tile, int levels) { if (levels == 0 && Reservations <= Loads) throw new Exception("Load before reservation"); Loads++; LastLevels = levels; } public bool hasVTSurfaceAsset; public AssetData vtSurfaceAsset = null!; public IEnumerable<Colossal.Hash128> preProcessedTextureGuids = Array.Empty<Colossal.Hash128>(); }
    public class Database
    {
        public readonly List<AssetData> Items = new();
        public Exception? WriteFailure;
        public IEnumerable<Database> databases => new[]{this};
        public bool TryGetAsset(string uri, out MidMipCacheAsset cache) { cache=Items.OfType<MidMipCacheAsset>().FirstOrDefault(c=>c.uri==uri)!;return cache!=null; }
        public IEnumerable<T> GetAssets<T>() where T : AssetData => throw new Exception("Global asset enumeration forbidden");
        public bool TryGetAsset(Colossal.Hash128 cid, out AssetData asset) { asset = Items.FirstOrDefault(a => a.id.guid == cid)!; return asset != null; }
        public T AddAsset<T>(AssetDataPath path) where T : AssetData, new() { var asset = new T { id = new(Guid.NewGuid().ToString("N")), database = this, Path = path.Directory + "/" + path.Name }; Items.Add(asset); return asset; }
    }
    public static class AssetDatabase { public static Database global = new(), user = new(); }
}
namespace Colossal.IO.AssetDatabase.VirtualTexturing
{
    public readonly record struct Size(int x,int y);
    public readonly record struct VTAtlassingInfo(int stackGlobalIndex,int indexInStack);
    public static class ZOrderer { public static Size GetCoords(int index)=>new(index,0); }
    public static class AtlassingUtils { public static Size GetBiasedSize(Size size,int bias,int tile)=>size; }
    public static class PVTTileIndexer { public static int GetUniversalTileIndex(int x,int y,int level)=>x+y*1024+level*10000; }
    public struct ObjectEntry { private AtlasMaterialsGrouper m_Grouper; public ObjectEntry(AtlasMaterialsGrouper g){m_Grouper=g;} }
    public class AtlasMaterialsGrouper { public MidMipCacheAsset? asset; public static string GetAssetName(int tile, int levels) => $"TS{tile}_MB{levels}"; }
    public class TextureStreamingSystem { public Dictionary<(int,int),ObjectEntry> Indexed = new(); public bool TryGetMidMipMask(int stack,int index,out ObjectEntry entry)=>Indexed.TryGetValue((stack,index),out entry);
        public int tileSize = 512, mipBias = 3, Refreshes; public Database? LastDatabase; public void MarkVTAssetsDirty() { } public void RefreshVT(Database db) { Refreshes++; LastDatabase = db; } }
}
namespace Unity.Entities
{
    public class World
    {
        public static World DefaultGameObjectInjectionWorld = new();
        public readonly Colossal.IO.AssetDatabase.VirtualTexturing.TextureStreamingSystem Streaming = new();
        public T GetExistingSystemManaged<T>() => (T)(object)Streaming;
    }
}
namespace UnityEngine { public static class Application { public static string persistentDataPath = System.IO.Path.GetFullPath("runtime-boundary-fixture"); } }
namespace BridgeBuilder.Bridges { internal sealed class PreviewGeometry { internal Database NativeAssets = new(); } }
namespace BridgeBuilder.Runtime { internal static class BridgePrefabPersistence {
    internal static AssetDataPath CachePath(string folder, string tag) => new(folder, tag);
    internal static void RelocateGenerated(AssetData asset, string owner, string category) =>
        asset.Path = BridgeAssetInfo.OwnedDirectory(owner, category) + "/" + asset.id.guid + "/" + Path.GetFileName(asset.Path);
} }
namespace BridgeBuilder { internal static class Mod { internal static Logger Log = new(); internal sealed class Logger { internal void Info(string _) { } } } }

namespace BridgeBuilder.Bridges { internal static class BridgeRoadGeneration { public static Dependencies? CurrentDependencies => null; internal class Dependencies {public string? ResolutionError=>null; public bool Material(SurfaceAsset s, IEnumerable<AssetData> a)=>true; } } }
