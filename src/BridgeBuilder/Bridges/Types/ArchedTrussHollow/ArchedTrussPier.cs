using System;
using System.Linq;
using System.Threading.Tasks;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal static class ArchedTrussPier
{
    internal static async Task AttachAsync(NetGeometryPrefab target, TowerFactory factory, float targetWidth, float verticalOffset = 0f, Color[]? bearingPalette = null)
    {
        // Origins already place the source bearing against the lower structural interface
        // in the upper network's reference frame. A measured assembly datum may translate
        // the whole support without changing its geometry. Keep ownership on the main net.
        var pier = await CreateAsync(factory, target.name + " TrussBridgePier", targetWidth, bearingPalette);
        var objects = target.AddOrGetComponent<NetSubObjects>();
        // Hollow and Double share this measured support family. Native EdgeEndsOrNode
        // combines only identical network prefabs; a style transition otherwise emits
        // two separated edge supports. Let the native node winner own one complete pier.
        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(info => info?.m_Object == null || !info.m_Object.Has<PillarObject>()).Concat(new[] { new NetSubObjectInfo { m_Object = pier, m_Placement = NetObjectPlacement.Node, m_Position = new float3(0f, verticalOffset, 0f), m_Rotation = quaternion.identity, m_RequireElevated = true } }).ToArray();
    }

    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_ArchedTrussHollow_Pier_Parameters");

    internal static async Task<StaticObjectPrefab> CreateAsync(TowerFactory factory, string name, float targetWidth, Color[]? bearingPalette = null)
    {
        var renders = new RenderPrefab[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[0]];
        var delta = (targetWidth - Parameters.F32[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[1]]) / Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.F32[0];
        for (var lod = Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[2]; lod < renders.Length; lod++)
        {
            var source = factory.ResolveOriginal<RenderPrefab>("TrussBridgePier" + (lod == Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[3] ? "" : "_LOD" + lod) + " Mesh");
            renders[lod] = await factory.CreateRecordedRenderAsync(source, name + "-LOD" + lod, delta, new[] { Data(lod, "Displacement").F32 }, new[] { Data(lod, "Frames").F32 }, xShearYCoefficients: new[] { Data(lod, "ShearY").F32 }, xShearZCoefficients: new[] { Data(lod, "ShearZ").F32 }, recordedOrigins: new[] { Origins(lod) }, sourceVertexIndices: new[] { Data(lod, "Vertices").I32 }, recordedCornerIndices: new[] { Data(lod, "Corners").I32 });
        }

        if (bearingPalette != null)
            foreach (var render in renders) ConfigureBearingColors(render, bearingPalette);

        var original = factory.ResolveOriginal<RenderPrefab>("TrussBridgePier Mesh").GetComponent<LodProperties>();
        var levels = renders[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[4]].AddComponent<LodProperties>();
        levels.m_Bias = original.m_Bias;
        levels.m_ShadowBias = original.m_ShadowBias;
        levels.m_LodMeshes = new[]
        {
            renders[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[5]],
            renders[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[6]]
        };
        var pier = ScriptableObject.CreateInstance<StaticObjectPrefab>();
        pier.name = name;
        pier.m_Meshes = new[]
        {
            new ObjectMeshInfo
            {
                m_Mesh = renders[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[7]],
                m_Rotation = quaternion.identity
            }
        };
        pier.AddComponent<PillarObject>().m_Type = PillarType.None;
        pier.AddComponent<UnderwaterObject>().m_AllowDryland = true;
        var terrain = pier.AddComponent<BuildingTerraformOverride>();
        var t = HardcodedNumbers.Load("Types_ArchedTrussHollow_Pier_Terrain").F32;
        terrain.m_LevelMinOffset = terrain.m_LevelMaxOffset = new float2(t[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[8]]);
        terrain.m_LevelFrontLeft = terrain.m_LevelFrontRight = terrain.m_LevelBackLeft = terrain.m_LevelBackRight = new float2(t[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[9]]);
        terrain.m_SmoothMinOffset = terrain.m_SmoothMaxOffset = new float2(t[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[10]]);
        terrain.m_HeightOffset = t[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[11]];
        terrain.m_DontRaise = terrain.m_DontLower = true;
        factory.AdoptMovableSections(new PrefabBase[] { pier });
        return pier;
    }

    internal static void ConfigureBearingColors(RenderPrefab render, Color[] palette)
    {
        // Preserve the original object material and its authored color mask.
        var colors = render.AddOrGetComponent<ColorProperties>();
        colors.m_ExternalColorSource = Game.Rendering.ColorSourceType.Parent;
        colors.m_ColorVariations = new System.Collections.Generic.List<ColorProperties.VariationSet>
        {
            new() { m_Colors = (Color[])palette.Clone() }
        };
        colors.m_VariationRanges = int3.zero;
        colors.m_AlphaRanges = int3.zero;
        colors.m_VariationGroups = null;
        colors.m_ChannelsBinding = new System.Collections.Generic.List<ColorProperties.ColorChannelBinding>
        {
            new() { m_ChannelId = 0, m_CanBeModifiedByExternal = true },
            new() { m_ChannelId = 1 },
            new() { m_ChannelId = 2 }
        };
    }

    internal static float3[] Origins(int lod) => GenerationParameters.Get("ArchedTrussPier.Origins." + lod, () =>
    {
        var data = Data(lod, "Origins").F32;
        var result = new float3[data.Length / Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[12]];
        for (var i = Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[13]; i < result.Length; i++)
            result[i] = new float3(data[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[14] * i], data[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[15] * i + Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[16]], data[Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[17] * i + Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs.Values.I32[18]]);
        return result;
    });
    internal static HardcodedNumbers Data(int lod, string kind) => HardcodedNumbers.Load((lod, kind) switch
    {
        (0, "Origins") => "Types_ArchedTrussHollow_Pier_0_Origins",
        (0, "Displacement") => "Types_ArchedTrussHollow_Pier_0_Displacement",
        (0, "Frames") => "Types_ArchedTrussHollow_Pier_0_Frames",
        (0, "ShearY") => "Types_ArchedTrussHollow_Pier_0_ShearY",
        (0, "ShearZ") => "Types_ArchedTrussHollow_Pier_0_ShearZ",
        (0, "Vertices") => "Types_ArchedTrussHollow_Pier_0_Vertices",
        (0, "Corners") => "Types_ArchedTrussHollow_Pier_0_Corners",
        (1, "Origins") => "Types_ArchedTrussHollow_Pier_1_Origins",
        (1, "Displacement") => "Types_ArchedTrussHollow_Pier_1_Displacement",
        (1, "Frames") => "Types_ArchedTrussHollow_Pier_1_Frames",
        (1, "ShearY") => "Types_ArchedTrussHollow_Pier_1_ShearY",
        (1, "ShearZ") => "Types_ArchedTrussHollow_Pier_1_ShearZ",
        (1, "Vertices") => "Types_ArchedTrussHollow_Pier_1_Vertices",
        (1, "Corners") => "Types_ArchedTrussHollow_Pier_1_Corners",
        (2, "Origins") => "Types_ArchedTrussHollow_Pier_2_Origins",
        (2, "Displacement") => "Types_ArchedTrussHollow_Pier_2_Displacement",
        (2, "Frames") => "Types_ArchedTrussHollow_Pier_2_Frames",
        (2, "ShearY") => "Types_ArchedTrussHollow_Pier_2_ShearY",
        (2, "ShearZ") => "Types_ArchedTrussHollow_Pier_2_ShearZ",
        (2, "Vertices") => "Types_ArchedTrussHollow_Pier_2_Vertices",
        (2, "Corners") => "Types_ArchedTrussHollow_Pier_2_Corners",
    });
}

// Embedded numerical arrays: Types_ArchedTrussHollow_ArchedTrussPier_cs
internal static class Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs
{
    static Numeric_Types_ArchedTrussHollow_ArchedTrussPier_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ArchedTrussHollow_ArchedTrussPier_cs");
}
