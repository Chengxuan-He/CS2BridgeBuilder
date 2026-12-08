using System.Collections.Generic;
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

    internal static ColorSet Read(ColorProperties properties) => new()
    {
        m_Channel0 = properties.GetColor(0, 0),
        m_Channel1 = properties.GetColor(0, 1),
        m_Channel2 = properties.GetColor(0, 2)
    };

    internal static ColorSet Original(NetGeometryPrefab root, ColorSet source)
        => root.TryGet<ColorProperties>(out var properties) && properties.m_ColorVariations?.Count == 2
            ? new ColorSet { m_Channel0 = properties.m_ColorVariations[1].m_Colors[0],
                m_Channel1 = properties.m_ColorVariations[1].m_Colors[1],
                m_Channel2 = properties.m_ColorVariations[1].m_Colors[2] } : source;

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
