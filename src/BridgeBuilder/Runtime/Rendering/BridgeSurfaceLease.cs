using System;
using System.IO;
using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Runtime;

// A property read increments the native data reference BEFORE opening the stream.
// A failed read therefore owns exactly one release, even when no maps were read.
internal readonly struct BridgeSurfaceLease : IDisposable
{
    private readonly SurfaceAsset _surface;

    internal BridgeSurfaceLease(SurfaceAsset surface)
    {
        AcquireProperties(surface);
        _surface = surface;
    }

    public void Dispose() => ReleaseProperties(_surface);

    // Longer-lived owners publish the reference only after this call succeeds.
    internal static void AcquireProperties(SurfaceAsset surface)
    {
        if (surface == null) throw new InvalidDataException("Missing native Surface.");
        try
        {
            surface.LoadProperties(useVT: true);
            // A prior failed read held by another native user can leave this cached
            // descriptor incomplete. Never force-unload that user's reference.
            if (surface.floats == null || surface.ints == null || surface.vectors == null ||
                surface.colors == null || surface.textures == null || surface.keywords == null)
                throw new InvalidDataException("Incomplete native Surface properties.");
        }
        catch (Exception read)
        {
            try { ReleaseProperties(surface); }
            catch (Exception cleanup) { throw new AggregateException(read, cleanup); }
            throw;
        }
    }

    // Last-data-reference cleanup drops the active VT lookup. Preserve the same
    // native reservation without allocating another region or keeping a private copy.
    internal static void PreserveReservation(SurfaceAsset surface)
    {
        if (surface.VTAtlassingInfos is { } reservation)
            surface.PreRegisterToVT(reservation);
    }

    internal static void ReleaseProperties(SurfaceAsset surface)
    {
        try { PreserveReservation(surface); }
        finally { surface.UnloadProperties(); }
    }
}
