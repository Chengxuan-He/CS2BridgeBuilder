using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace BridgeBuilder.Runtime;

internal static class BridgePresentationIcons
{
    private const string Host = "coui://bridgebuilderui/";
    private static readonly string[] Packaged = { "BridgeNanpu.svg", "BridgeLupu.svg", "BridgeDIYArtDecoOlympic.svg", "BridgeDIYParisian.svg", "BridgeDIYTruss.svg", "BridgeDIYTrussApproach.svg", "BridgeDIYArtDecoFourthStreet.svg", "BridgeArchedTruss.svg", "BridgeArchedTrussDouble.svg", "BridgeArchedTrussHollow.svg" };
    private static readonly HashSet<string> Available = new(StringComparer.Ordinal);
    private static readonly Regex References = new("coui://bridgebuilder[^\"\\s\\\\]*", RegexOptions.IgnoreCase);

    // Called once at the same IO boundary that registers the packaged UI host.
    internal static void Register(string directory)
    {
        Available.Clear();
        foreach (var name in Packaged)
            if (File.Exists(Path.Combine(directory, name)))
                Available.Add(Host + name);
    }

    internal static bool MissingPackaged(string? icon) => icon != null && icon.StartsWith(Host, StringComparison.Ordinal)
        && Array.IndexOf(Packaged, icon.Substring(Host.Length)) >= 0 && !Available.Contains(icon);

    internal static void Clear() => Available.Clear();

    internal static string? ForStyle(string styleId)
    {
        var icon = Host + "Bridge" + styleId + ".svg";
        return Available.Contains(icon) ? icon : null;
    }

    internal static bool Unavailable(string? icon) => string.IsNullOrWhiteSpace(icon)
        || (icon!.IndexOf("coui://bridgebuilder", StringComparison.OrdinalIgnoreCase) >= 0
            && !Available.Contains(icon));

    internal static bool HasUnavailableReference(string text)
    {
        foreach (Match match in References.Matches(text))
            if (Unavailable(match.Value)) return true;
        return false;
    }
}
