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
BridgePreviewSurfaceLease.ReleaseProperties(failed);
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
Console.WriteLine($"PASS {checks} production-source preview Surface lease assertions (native lifecycle fixture; not GPU execution)");

namespace Colossal.IO.AssetDatabase
{
    // Native contract fixture: SurfaceAsset.Unload always releases data; the last
    // data reference clears active VT info but not the pre-reserved slot. See the
    // separately recorded current native IL evidence; no GPU/resource loading here.
    public sealed class SurfaceAsset
    {
        public int DataRefs, ObjectRefs, PreRegistrations;
        public int[]? VTAtlassingInfos, PreReservedAtlassingInfos;
        public SurfaceAsset(int data, int objects, int[]? atlas) { DataRefs = data; ObjectRefs = objects; VTAtlassingInfos = atlas; }
        public void PreRegisterToVT(int[] reservation) { PreRegistrations++; PreReservedAtlassingInfos = reservation; }
        public void AcquireMaterial() { DataRefs++; ObjectRefs++; }
        public void Unload() { UnloadProperties(); if (--ObjectRefs < 0) throw new Exception("object underflow"); }
        public void UnloadProperties() { if (--DataRefs == 0) VTAtlassingInfos = null; if (DataRefs < 0) throw new Exception("data underflow"); }
        public void ClearVTAtlassingInfos() { VTAtlassingInfos = null; PreReservedAtlassingInfos = null; }
    }
}
