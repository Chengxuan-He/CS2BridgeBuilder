using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Runtime;

internal static class BridgePreviewSurfaceLease
{
    // A cached material Load acquires only an object reference. Its Unload
    // releases both references, so supply the missing property reference first.
    internal static UnityEngine.Material AcquireMaterial(SurfaceAsset surface)
    {
        if (surface == null) throw new System.IO.InvalidDataException("Missing native Surface.");
        if (surface.isObjectLoaded) BridgeSurfaceLease.AcquireProperties(surface);
        try { return surface.Load(useVT: true); }
        catch (System.Exception read)
        {
            try { ReleaseMaterial(surface); }
            catch (System.Exception cleanup) { throw new System.AggregateException(read, cleanup); }
            throw;
        }
    }

    internal static void ReleaseMaterial(SurfaceAsset surface)
    {
        try { BridgeSurfaceLease.PreserveReservation(surface); }
        finally { surface.Unload(); }
    }
}
