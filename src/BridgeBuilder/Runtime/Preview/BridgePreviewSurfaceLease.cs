using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Runtime;

internal static class BridgePreviewSurfaceLease
{
    // Native last-data-reference unload clears VTAtlassingInfos, but not the
    // streaming reservation itself. Preserve that same reservation through the
    // native pre-reserved slot before releasing a temporary preview lease.
    // Native VT reset clears both slots; no private copy survives a reset.
    private static void PreserveReservation(SurfaceAsset surface)
    {
        if (surface.VTAtlassingInfos is { } reservation)
            surface.PreRegisterToVT(reservation);
    }

    internal static void ReleaseMaterial(SurfaceAsset surface)
    {
        PreserveReservation(surface);
        surface.Unload();
    }

    internal static void ReleaseProperties(SurfaceAsset surface)
    {
        PreserveReservation(surface);
        surface.UnloadProperties();
    }
}
