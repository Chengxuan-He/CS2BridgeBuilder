using System;
using System.IO;
using System.Linq;
using BridgeBuilder.Bridges;
using BridgeBuilder.Systems;
using Game.Prefabs;

namespace BridgeBuilder.Runtime;

internal static class BridgeLegacyIconSource
{
    internal static string? Generate(PrefabSystem system, NetGeometryPrefab root, BridgeAssetInfo metadata,
        string current, BridgeInspectionAssets.Entry[] assets, string[] owners)
    {
        if (metadata.PrefabName != root.name || string.IsNullOrWhiteSpace(current) ||
            current.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return null;

        using var scope = GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        if (!BridgeStyleCatalog.Scanned) BridgeStyleCatalog.Rebuild(system, owners);
        var style = BridgeStyleCatalog.Find(metadata.StyleId);
        if (style == null || !BridgeStyleDefinitions.SupportsDeckMode(style.Id, metadata.IsDoubleDeck) ||
            !style.Variants.Any(v => v.IsDoubleDeck == metadata.IsDoubleDeck && v.IsAvailable &&
                ReleasedIcon(style.Id, v) == current)) return null;

        if (!DeckCatalog.Scanned) DeckCatalog.Rebuild(system, RoadBuilderCompatibility.FindRoads(system));
        var upper = DeckCatalog.Find(metadata.UpperDeckId);
        var lower = DeckCatalog.Find(metadata.LowerDeckId);
        if (upper == null || (lower != null) != metadata.IsDoubleDeck) return null;

        // Replay composition's first selection for ownership, then its structural
        // measurement. Suspension02 follows the upper road even when carried.
        var width = Measure(upper);
        var main = upper;
        NetGeometryPrefab? carried = null;
        var owned = assets.Where(a => a.Owner == root.name && a.Prefab is NetGeometryPrefab p &&
            BridgeAssetInfo.IsCarriedDeckName(root.name, p.name) &&
            !BridgeInspectionPaths.IsDependencyPath(a.Path, root.name)).ToArray();
        if (owned.Length != (lower == null ? 0 : 1)) return null;
        if (lower != null)
        {
            var stated = style.Select(width, upper.IsRoad, doubleDeck: true).Variant?.LowerDeck;
            if (stated == null) return null;
            var arrangement = DeckArrangement.For(stated.m_Position.y);
            var roles = arrangement.Arrange(upper, lower);
            main = roles.Main;
            carried = (NetGeometryPrefab)owned[0].Prefab!;
            if (carried.name != BridgeAssetInfo.CarriedDeckName(root.name, arrangement.CarriedIsAbove) ||
                carried.asset == null || carried.asset != owned[0].Asset ||
                !carried.GetType().IsInstanceOfType(roles.Auxiliary.Prefab)) return null;
        }
        // BridgeDeckCloner converts third-party subclasses to their native base.
        if (!root.GetType().IsInstanceOfType(main.Prefab)) return null;
        var measure = style.Id == "Suspension02" ? upper : main;
        if (measure != upper) width = Measure(measure);
        var variant = style.Select(width, measure.Prefab is not TrackPrefab, metadata.IsDoubleDeck).Variant;
        if (variant == null || ReleasedIcon(style.Id, variant) != current) return null;

        // Resolve inversion from the saved link, never from road names or the
        // current UI default. BridgeSvg reads the validated link on this thread.
        var links = root.GetComponent<AuxiliaryNets>()?.m_AuxiliaryNets?
            .Where(l => l?.m_Prefab != null && BridgeAssetInfo.IsCarriedDeckName(root.name, l.m_Prefab.name))
            .ToArray();
        if (carried != null)
        {
            var link = links?.Length == 1 ? links[0] : null;
            var prototype = variant.LowerDeck;
            if (link == null || link.m_Prefab != carried || prototype == null ||
                carried.name != BridgeAssetInfo.CarriedDeckName(root.name, link.m_Position.y > 0) ||
                link.m_InvertWhen is not (NetInvertMode.Always or NetInvertMode.Never) ||
                (link.m_Position.y > 0) != (prototype.m_Position.y > 0) ||
                (link.m_Position.y < 0) != (prototype.m_Position.y < 0)) return null;
        }
        else if (links?.Length > 0) return null;

        var widths = system.World.GetOrCreateSystemManaged<BridgeRoadWidthSystem>();
        try
        {
            return BridgeSvgFactory.PermanentDataUri(style.Id, current, BridgeIconSource.Read,
                (uri, artwork) => widths.BridgeSvg(style.Id, uri, artwork, upper.Prefab, lower?.Prefab,
                    variant, root, carried));
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException or NotSupportedException)
        {
            return null;
        }
    }

    private static float Measure(Deck deck)
    {
        var width = BridgeGeneratorBase.WidthOf(deck.Prefab, deck.Width);
        if (!(width > 0 && width <= float.MaxValue))
            throw new InvalidOperationException("Bridge icon road width unavailable: " + deck.Prefab.name);
        return width;
    }

    // The released Draw01 generator wrote NativeIcon, independent of the
    // donor's URI spelling. Other movable variants already record NativeIcon.
    private static string? ReleasedIcon(string style, BridgeStyleVariant variant)
    {
        if (style == "Draw01")
            return variant.Name == "DrawBridge01" ? "Media/Game/Icons/DrawBridge01.svg" : null;
        return variant.RecordedIcon ?? variant.Donor.components.OfType<UIObject>().FirstOrDefault()?.m_Icon;
    }
}
