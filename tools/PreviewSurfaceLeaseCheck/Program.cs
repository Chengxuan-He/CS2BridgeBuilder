using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;

int checks = 0;
void Check(bool condition, string label) { if (!condition) throw new Exception(label); checks++; }
var reservation = new[] { 163840, -1 };
// Reproduce the inspected native last-data-ref behavior without the fix.
var broken = new SurfaceAsset(1, 1, reservation);
broken.Unload();
Check(broken.VTAtlassingInfos == null && broken.PreReservedAtlassingInfos == null, "cold unguarded release loses lookup");

var cold = new SurfaceAsset(1, 1, reservation);
BridgePreviewSurfaceLease.ReleaseMaterial(cold);
Check(cold.DataRefs == 0 && cold.ObjectRefs == 0, "cold balanced refs");
Check(cold.VTAtlassingInfos == null, "native last-ref data cleanup unchanged");
Check(ReferenceEquals(cold.PreReservedAtlassingInfos, reservation), "same reservation retained, no allocation");
Check(ReferenceEquals(cold.VTAtlassingInfos ?? cold.PreReservedAtlassingInfos, reservation), "native batch fallback lookup survives");
cold.AcquireMaterial();
Check(ReferenceEquals(cold.VTAtlassingInfos ?? cold.PreReservedAtlassingInfos, reservation), "next preview same lookup");
BridgePreviewSurfaceLease.ReleaseMaterial(cold);
Check(cold.PreRegistrations == 1, "repeat release without active atlas does not replace reservation");

var warm = new SurfaceAsset(2, 1, reservation);
BridgePreviewSurfaceLease.ReleaseMaterial(warm);
Check(warm.DataRefs == 1 && warm.ObjectRefs == 0, "map-owned data lease remains");
Check(ReferenceEquals(warm.VTAtlassingInfos, reservation), "warm active reservation unchanged");
Check(ReferenceEquals(warm.PreReservedAtlassingInfos, reservation), "warm same native reservation");

var failed = new SurfaceAsset(1, 0, reservation);
BridgeSurfaceLease.ReleaseProperties(failed);
Check(failed.DataRefs == 0 && failed.ObjectRefs == 0, "failed properties acquisition balanced");
Check(ReferenceEquals(failed.PreReservedAtlassingInfos, reservation), "failed/cancel cleanup retains reservation");

var ordinary = new SurfaceAsset(1, 1, null);
BridgePreviewSurfaceLease.ReleaseMaterial(ordinary);
Check(ordinary.PreRegistrations == 0 && ordinary.DataRefs == 0, "non-VT has no registration side effect");
cold.ClearVTAtlassingInfos();
Check(cold.VTAtlassingInfos == null && cold.PreReservedAtlassingInfos == null, "native reset removes both slots");
var replacement = new[] { 327680, -1 };
cold.VTAtlassingInfos = replacement;
cold.AcquireMaterial();
BridgePreviewSurfaceLease.ReleaseMaterial(cold);
Check(ReferenceEquals(cold.PreReservedAtlassingInfos, replacement), "post-reset release uses current native reservation");
Check(!ReferenceEquals(cold.PreReservedAtlassingInfos, reservation), "no stale private cache");
void Expect<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { checks++; return; }
    throw new Exception("Expected " + typeof(T).Name);
}

var retry = new SurfaceAsset(0, 0, reservation) { FailRead = true };
Expect<IOException>(() => BridgeSurfaceLease.AcquireProperties(retry));
Check(retry.DataRefs == 0 && retry.Reads == 1, "failed first I/O releases the increment");
retry.FailRead = false;
using (new BridgeSurfaceLease(retry))
    Check(retry.DataRefs == 1 && retry.Reads == 2, "second attempt actually reads");
Check(retry.DataRefs == 0 && ReferenceEquals(retry.PreReservedAtlassingInfos, reservation), "retry preserves VT");

var partial = new SurfaceAsset(1, 0, null) { keywords = null };
Expect<InvalidDataException>(() => BridgeSurfaceLease.AcquireProperties(partial));
Check(partial.DataRefs == 1 && partial.Reads == 0, "reject incomplete cache without taking another user's lease");
var both = new SurfaceAsset(0, 0, null) { FailRead = true, FailRelease = true };
Expect<AggregateException>(() => BridgeSurfaceLease.AcquireProperties(both));
Check(both.DataRefs == 0, "failed release is not retried after decrement");
var borrowed = new SurfaceAsset(1, 1, reservation);
BridgePreviewSurfaceLease.AcquireMaterial(borrowed);
Check(borrowed.DataRefs == 2 && borrowed.ObjectRefs == 2, "cached load acquires exactly one extra data reference");
BridgePreviewSurfaceLease.ReleaseMaterial(borrowed);
borrowed.FailMaterial = true;
Expect<IOException>(() => BridgePreviewSurfaceLease.AcquireMaterial(borrowed));
Check(borrowed.DataRefs == 1 && borrowed.ObjectRefs == 1, "failed cached load preserves existing users");
var first = new SurfaceAsset(0, 0, null) { FailRead = true };
Expect<IOException>(() => BridgePreviewSurfaceLease.AcquireMaterial(first));
Check(first.DataRefs == 0 && first.ObjectRefs == 0, "failed cold load releases both native references");

var registry = AssetDatabase.global;
foreach (var fault in new[] { "before add", "after add", "after add and rollback" })
{
    var owner = new BridgePreparedDatabase();
    var candidate = new FixtureDatabase();
    registry.Fault = fault;
    Expect<Exception>(() => owner.Open(() => candidate));
    Check(candidate.Disposals == (fault.EndsWith("rollback") ? 0 : 1), "dispose only after detachment: " + fault);
    registry.Fault = "";
    var fresh = new FixtureDatabase();
    Check(ReferenceEquals(owner.Open(() => fresh), fresh) && candidate.Disposals == 1, "retry uses a new registration");
    Check(ReferenceEquals(owner.Open(() => throw new Exception("duplicate registration")), fresh), "reuse active database");
    owner.Close();
    Check(fresh.Disposals == 1 && registry.databases.Count == 0, "close registration after retry");
}
foreach (var fault in new[] { "before remove", "after remove", "decline" })
{
    var owner = new BridgePreparedDatabase();
    var candidate = new FixtureDatabase();
    owner.Open(() => candidate);
    registry.Fault = fault;
    Expect<Exception>(owner.Close);
    Check(candidate.Disposals == 0, "defer disposal on uncertain removal: " + fault);
    registry.Fault = "";
    owner.Close();
    owner.Close();
    Check(candidate.Disposals == 1 && registry.databases.Count == 0, "close retry is idempotent");
}
var delayed = new BridgePreparedDatabase();
var waiting = new FixtureDatabase();
var registered = new TaskCompletionSource<bool>();
registry.RegisterGate = registered.Task;
Expect<InvalidOperationException>(() => delayed.Open(() => waiting));
Expect<InvalidOperationException>(() => delayed.Open(() => throw new Exception("duplicate opening")));
Check(waiting.Disposals == 0 && registry.databases.Contains(waiting), "incomplete registration remains quarantined");
registered.SetResult(true);
Check(ReferenceEquals(delayed.Open(() => throw new Exception("duplicate registration")), waiting), "publish only when ready");
delayed.Close();
Check(waiting.Disposals == 1, "successful delayed registration disposed once");
registry.RegisterGate = null;

var retiring = new FixtureDatabase();
var removed = new TaskCompletionSource<bool>();
registry.RemoveGate = removed.Task;
registry.Fault = "after add";
Expect<AggregateException>(() => delayed.Open(() => retiring));
registry.Fault = "";
Expect<InvalidOperationException>(() => delayed.Open(() => throw new Exception("duplicate during rollback")));
Check(retiring.Disposals == 0 && !registry.databases.Contains(retiring), "wait for native removal callbacks before disposal");
removed.SetResult(true);
registry.RemoveGate = null;
delayed.Open(() => new FixtureDatabase());
Check(retiring.Disposals == 1, "resumed rollback disposed exactly once");
delayed.Close();

Check(BridgeBuilder.Mod.Log.Warnings.Count == 0, "normal and resumed operations remain silent");
var stopping = new FixtureDatabase();
registry.RegisterGate = Task.Delay(160);
Expect<InvalidOperationException>(() => delayed.Open(() => stopping));
delayed.Close();
registry.RegisterGate = null;
Check(stopping.Disposals == 1 && registry.databases.Count == 0, "final shutdown drains incomplete registration");
Check(BridgeBuilder.Mod.Log.Warnings.Count == 1 &&
    BridgeBuilder.Mod.Log.Warnings[0].Contains("registration still pending at shutdown"),
    "only the pending shutdown operation warns, never its completion");
Console.WriteLine($"PASS {checks} production-source Surface and database lifecycle assertions (offline native lifecycle fixtures)");

namespace BridgeBuilder
{
    internal static class Mod
    {
        internal static class Log
        {
            public static readonly List<string> Warnings = new();
            public static void Warn(string message) => Warnings.Add(message);
        }
    }
}

namespace UnityEngine { public sealed class Material { } }

namespace Colossal.IO.AssetDatabase
{
    // Native contract fixture: SurfaceAsset.Unload always releases data; the last
    // data reference clears active VT info but not the pre-reserved slot. See the
    // separately recorded current native IL evidence; no GPU/resource loading here.
    public sealed class SurfaceAsset
    {
        public int DataRefs, ObjectRefs, PreRegistrations;
        public int Reads;
        public bool FailRead, FailRelease, FailMaterial;
        public object? floats = new(), ints = new(), vectors = new(), colors = new(), textures = new(), keywords = new();
        public bool isObjectLoaded => ObjectRefs > 0;
        public void LoadProperties(bool useVT)
        {
            if (++DataRefs != 1) return;
            Reads++;
            if (FailRead) throw new IOException("read after increment");
        }
        public UnityEngine.Material Load(bool useVT)
        {
            if (++ObjectRefs == 1) LoadProperties(useVT);
            if (FailMaterial) throw new IOException("material");
            return new();
        }
        public int[]? VTAtlassingInfos, PreReservedAtlassingInfos;
        public SurfaceAsset(int data, int objects, int[]? atlas) { DataRefs = data; ObjectRefs = objects; VTAtlassingInfos = atlas; }
        public void PreRegisterToVT(int[] reservation) { PreRegistrations++; PreReservedAtlassingInfos = reservation; }
        public void AcquireMaterial() { DataRefs++; ObjectRefs++; }
        public void Unload() { UnloadProperties(); if (--ObjectRefs < 0) throw new Exception("object underflow"); }
        public void UnloadProperties() { if (--DataRefs == 0) VTAtlassingInfos = null; if (DataRefs < 0) throw new Exception("data underflow"); if(FailRelease) throw new IOException("release"); }
        public void ClearVTAtlassingInfos() { VTAtlassingInfos = null; PreReservedAtlassingInfos = null; }
    }

    internal interface ILocalAssetDatabase : IDisposable { }
    internal sealed class FixtureDatabase : ILocalAssetDatabase
    {
        public int Disposals;
        public void Dispose()
        {
            if (AssetDatabase.global.databases.Contains(this)) throw new Exception("disposed registered database");
            Disposals++;
        }
    }
    internal sealed class AssetDatabase
    {
        public static readonly AssetDatabase global = new();
        public static bool exists => true;
        public readonly HashSet<ILocalAssetDatabase> databases = new();
        public string Fault = "";
        public Task? RegisterGate;
        public Task<bool>? RemoveGate;
        public Task RegisterDatabase(ILocalAssetDatabase database)
        {
            if (Fault == "before add") throw new IOException("before add");
            databases.Add(database);
            return Fault.StartsWith("after add") ? Task.FromException(new IOException("after add")) : RegisterGate ?? Task.CompletedTask;
        }
        public Task<bool> UnregisterDatabase(ILocalAssetDatabase database)
        {
            if (Fault is "before remove" or "after add and rollback") throw new IOException("before remove");
            if (Fault == "decline") return Task.FromResult(false);
            bool removed = databases.Remove(database);
            return Fault == "after remove" ? Task.FromException<bool>(new IOException("after remove")) : RemoveGate ?? Task.FromResult(removed);
        }
    }
}
