using System.Collections.Generic;
using System.IO;
using Game.Prefabs;
using Game.Rendering;
using Unity.Mathematics;

namespace BridgeBuilder.Runtime;

// Native variation zero is the committed palette. The root's unused second
// variation retains its principal source default for Reset; selection ranges stay zero.
internal static class BridgeAssetPalette
{
    internal static ColorSet White => new() { m_Channel0 = UnityEngine.Color.white,
        m_Channel1 = UnityEngine.Color.white, m_Channel2 = UnityEngine.Color.white };

    internal static System.Action Capture(PrefabBase root)
    {
        if (!root.TryGet<ColorProperties>(out var properties)) return () => root.Remove<ColorProperties>();
        var name = properties.name;
        var active = properties.active;
        var colors = properties.m_ColorVariations;
        var ranges = properties.m_VariationRanges;
        var alpha = properties.m_AlphaRanges;
        var groups = properties.m_VariationGroups;
        var bindings = properties.m_ChannelsBinding;
        var external = properties.m_ExternalColorSource;
        return () => {
            properties.name = name; properties.active = active;
            properties.m_ColorVariations = colors; properties.m_VariationRanges = ranges;
            properties.m_AlphaRanges = alpha; properties.m_VariationGroups = groups;
            properties.m_ChannelsBinding = bindings; properties.m_ExternalColorSource = external;
        };
    }

    internal static ColorSet Read(NetGeometryPrefab root, ColorSet principal)
        => root.TryGet<ColorProperties>(out var properties) && properties.active
            ? Read(properties) : principal;

    internal static ColorSet Read(ColorProperties properties)
    {
        var variations = properties.m_ColorVariations;
        if (variations == null) throw new InvalidDataException("Missing native color variations.");
        if (variations.Count == 0) return White;
        var colors = variations[0]?.m_Colors;
        var bindings = properties.m_ChannelsBinding;
        if (!BridgeAppearanceState.Complete(colors) || bindings == null || bindings.Count < 3)
            throw new InvalidDataException("Incomplete native color palette.");
        for (int i = 0; i < 3; i++)
            if (bindings[i] == null || (uint)bindings[i].m_ChannelId >= 3)
                throw new InvalidDataException("Invalid native color channel binding.");
        return new ColorSet { m_Channel0 = properties.GetColor(0, 0),
            m_Channel1 = properties.GetColor(0, 1), m_Channel2 = properties.GetColor(0, 2) };
    }

    internal static ColorSet Original(NetGeometryPrefab root, ColorSet source)
    {
        if (!root.TryGet<ColorProperties>(out var properties) || properties.m_ColorVariations?.Count != 2)
            return source;
        var colors = properties.m_ColorVariations[1]?.m_Colors;
        if (!BridgeAppearanceState.Complete(colors)) throw new InvalidDataException("Incomplete original bridge palette.");
        return BridgeAppearanceState.From(colors!);
    }

    internal static ColorProperties Set(PrefabBase root, ColorSet palette, ColorSet? original = null)
    {
        var properties = root.AddOrGetComponent<ColorProperties>();
        properties.active = true;
        properties.m_ColorVariations = new List<ColorProperties.VariationSet>
        {
            new() { m_Colors = new[] { palette.m_Channel0, palette.m_Channel1, palette.m_Channel2 } }
        };
        if (original is { } reset)
            properties.m_ColorVariations.Add(new() { m_Colors = new[] { reset.m_Channel0, reset.m_Channel1, reset.m_Channel2 } });
        properties.m_VariationRanges = int3.zero;
        properties.m_AlphaRanges = int3.zero;
        properties.m_VariationGroups = null;
        properties.m_ChannelsBinding = new List<ColorProperties.ColorChannelBinding>
        {
            new() { m_ChannelId = 0 }, new() { m_ChannelId = 1 }, new() { m_ChannelId = 2 }
        };
        properties.m_ExternalColorSource = default;
        return properties;
    }
}
