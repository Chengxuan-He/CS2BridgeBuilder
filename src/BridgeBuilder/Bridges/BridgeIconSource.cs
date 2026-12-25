using System;
using System.IO;
using BridgeBuilder.UI;

namespace BridgeBuilder.Bridges;

internal static class BridgeIconSource
{
    // Called on the game thread with the selected variant's recorded or donor
    // reference. Workers receive a snapshot independent of the native stream.
    internal static byte[] Read(string style, string uri)
    {
        if (BridgeIconProfiles.RecordedArtwork(style, uri)) return BridgeSvgFactory.CatalogueArtwork(style);

        // Relative native Media paths use the gameui database aliases. Only
        // local UI hosts, native databases and inline images supply originals.
        var source = uri.StartsWith("/Media/", StringComparison.OrdinalIgnoreCase) ? uri.Substring(1) : uri;
        if (!source.StartsWith("Media/", StringComparison.OrdinalIgnoreCase) &&
            !source.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) &&
            !(Uri.TryCreate(source, UriKind.Absolute, out var address) &&
                address.Scheme is "assetdb" or "coui" && address.Host.Length != 0))
            throw new NotSupportedException("Unsupported bridge icon reference for " + style);

        using var stream = BridgeCardIcon.Open(source)
            ?? throw new FileNotFoundException("Selected bridge icon unavailable for " + style, source);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }
}
