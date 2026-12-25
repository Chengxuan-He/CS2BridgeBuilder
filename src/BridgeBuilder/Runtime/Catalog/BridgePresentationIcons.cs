using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace BridgeBuilder.Runtime;

internal static class BridgePresentationIcons
{
    private const string Host = "coui://bridgebuilderui/";
    private static readonly string[] Packaged = { "BridgeNanpu.svg", "BridgeLupu.svg", "BridgeGOViaduct.svg", "BridgeArtDecoViaduct.svg", "BridgeDIYArtDecoOlympic.svg", "BridgeDIYParisian.svg", "BridgeDIYTruss.svg", "BridgeDIYTrussApproach.svg", "BridgeDIYArtDecoFourthStreet.svg", "BridgeArchedTruss.svg", "BridgeArchedTrussDouble.svg", "BridgeArchedTrussHollow.svg" };
    private static readonly HashSet<string> Available = new(StringComparer.Ordinal);
    private static readonly Regex References = new("coui://bridgebuilder(?:ui)?/[^\"\\s\\\\]*", RegexOptions.IgnoreCase);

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

    // Both viaducts retain the native PNG identities of their recorded variants.
    internal static string? ForPicker(string styleId, string? recorded) =>
        styleId is "GOViaduct" or "ArtDecoViaduct" ? ForStyle(styleId) ?? recorded : recorded;

    internal static string? ForCard(string styleId, string? committed)
    {
        if (!string.IsNullOrWhiteSpace(committed) && (styleId is "GOViaduct" or "ArtDecoViaduct" ||
            committed!.StartsWith("data:image/svg+xml", StringComparison.OrdinalIgnoreCase)))
            return committed;
        return ForStyle(styleId);
    }

    internal static bool Unavailable(string? icon) => string.IsNullOrWhiteSpace(icon)
        || ((icon!.StartsWith("coui://bridgebuilder/", StringComparison.OrdinalIgnoreCase)
                || icon.StartsWith(Host, StringComparison.OrdinalIgnoreCase))
            && !Available.Contains(icon));

    internal static bool HasUnavailableReference(string text)
    {
        foreach (Match match in References.Matches(text))
            if (Unavailable(match.Value)) return true;
        return false;
    }
}
