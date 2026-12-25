using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using Colossal.IO.AssetDatabase;
using Colossal.UI;

namespace BridgeBuilder.UI;

internal static class BridgeCardIcon
{
    private static readonly Dictionary<string, float> Ratios = new(StringComparer.Ordinal);

    // Many cards can share an icon. Retry normally, but report each failure once
    // per catalogue refresh without keeping inline images in diagnostic state.
    private static HashSet<(string, Type, int)>? _reported;
    internal static void BeginRefresh() => _reported = null;

    internal static float Ratio(string uri, string card)
    {
        if (string.IsNullOrWhiteSpace(uri)) return 0;
        if (Ratios.TryGetValue(uri, out var cached)) return cached;
        try
        {
            using var stream = Open(uri);
            if (stream != null && BridgeIconDimensions.TryRead(stream, out var ratio))
            { Ratios.Add(uri, ratio); return ratio; }
        }
        catch (Exception exception)
        {
            var owner = string.IsNullOrEmpty(card) ? "<unknown>" : card.Length <= 128 ? card : card.Substring(0, 128);
            var key = uri.Length <= 160 && !uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                ? uri : owner;
            if ((_reported ??= new()).Add((key, exception.GetType(), exception.HResult)))
                Mod.Log.Warn(exception, $"Could not read icon dimensions for card '{owner}' ({uri.Length} characters). Using fallback.");
        }
        // Unresolved metadata is not cached: a later catalogue refresh can resolve a loaded source.
        return 0;
    }

    // Both the catalogue and permanent icon composition use the registered
    // resource host order. The caller owns the returned stream.
    internal static Stream? Open(string text)
    {
        if (text.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var comma = text.IndexOf(',');
            if (comma < 0) return null;
            var content = text.Substring(comma + 1);
            return new MemoryStream(text.Substring(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase)
                ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(Uri.UnescapeDataString(content)));
        }
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri))
            uri = new Uri("assetdb://gameui/" + text.TrimStart('/'));
        // Same registered-host resolution used by the shared Road Builder icon exporter.
        var handler = typeof(UISystem).GetProperty("resourceHandler", BindingFlags.Instance | BindingFlags.Public)
            !.GetValue(UIManager.defaultUISystem);
        if (uri.Scheme.Equals("assetdb", StringComparison.OrdinalIgnoreCase))
        {
            var databases = (IDictionary<string, List<(Uri, int)>>)typeof(DefaultResourceHandler).GetProperty("DatabaseHostLocationsMap", BindingFlags.Instance | BindingFlags.NonPublic)
                !.GetValue(handler)!;
            // Native Media/... URLs use gameui.uiHost (scheme assetdb), not a local coui host.
            // Preserve the native handler's priority order when resolving those aliases.
            if (databases.TryGetValue(uri.Host, out var roots))
            {
                foreach (var entry in roots)
                {
                    var candidate = new UriBuilder(uri) { Scheme = entry.Item1.Scheme, Host = entry.Item1.Host,
                        Path = entry.Item1.AbsolutePath + uri.AbsolutePath.TrimStart('/') };
                    if (AssetDatabase.global.TryGetAsset(candidate.Uri.AbsoluteUri, out AssetData source)) return source.GetReadStream();
                }
                return null;
            }
            return AssetDatabase.global.TryGetAsset(text, out AssetData asset) ? asset.GetReadStream() : null;
        }
        var hosts = (IDictionary<string, List<(string, int)>>)typeof(DefaultResourceHandler).GetField("m_HostLocationsMap", BindingFlags.Instance | BindingFlags.NonPublic)
            !.GetValue(handler)!;
        if (!hosts.TryGetValue(uri.Host, out var locations)) return null;
        var relative = Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        foreach (var location in locations.OrderBy(item => item.Item2))
        {
            var root = Path.GetFullPath(location.Item1).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            var candidate = Path.GetFullPath(Path.Combine(root, relative));
            if (candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(candidate))
                return File.OpenRead(candidate);
        }
        return null;
    }
}
