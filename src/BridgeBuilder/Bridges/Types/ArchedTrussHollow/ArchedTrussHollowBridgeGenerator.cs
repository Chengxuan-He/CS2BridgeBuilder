using Unity.Mathematics;
using System.Threading.Tasks;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class ArchedTrussHollowBridgeGenerator : BridgeGeneratorBase
{
    internal ArchedTrussHollowBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "ArchedTrussHollow";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        await RecordedSteelSpan.ConstructAsync(target, factory, targetWidth, StyleId, ArchedTrussHollowConstruction.NativeName, ArchedTrussHollowConstruction.Parameters.F32, ArchedTrussHollowConstruction.Data, ArchedTrussHollowConstruction.Origins, ArchedTrussHollowConstruction.FrameTransforms, minimumHeight: ArchedTrussHollowConstruction.MinimumHeight);
        var parameters = ArchedTrussHollowConstruction.Parameters.F32;
        var bearingPalette = new Color[3];
        for (var i = 0; i < bearingPalette.Length; i++)
            bearingPalette[i] = new Color(parameters[5 + 4 * i], parameters[6 + 4 * i], parameters[7 + 4 * i], parameters[8 + 4 * i]);
        await ArchedTrussPier.AttachAsync(target, factory, targetWidth, bearingPalette: bearingPalette);
    }
}

internal static class ArchedTrussHollowConstruction
{
    internal const string NativeName = "TrussBridgeHollow";
    internal const string ResourceAnchorName = "TrussBridgeHollow Mesh";
    internal const string Icon = "coui://bridgebuilderui/BridgeArchedTrussHollow.svg";
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_ArchedTrussHollow_Parameters");
    internal static float RoadWidth => Parameters.F32[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[0]];
    internal static float StructureWidth => Parameters.F32[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[1]];
    internal static float Length => Parameters.F32[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[2]];
    internal static float AuxiliaryHeight => Parameters.F32[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[3]];
    internal static float MinimumHeight => Parameters.F32[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[4]];

    internal static HardcodedNumbers Data(int lod, string kind)
    {
        var key = (lod, kind) switch
        {
            (0, "Origins") => "Types_ArchedTrussHollow_0_Origins",
            (0, "Displacement") => "Types_ArchedTrussHollow_0_Displacement",
            (0, "Frames") => "Types_ArchedTrussHollow_0_Frames",
            (0, "ShearY") => "Types_ArchedTrussHollow_0_ShearY",
            (0, "ShearZ") => "Types_ArchedTrussHollow_0_ShearZ",
            (0, "SourceVertices") => "Types_ArchedTrussHollow_0_SourceVertices",
            (0, "Corners") => "Types_ArchedTrussHollow_0_Corners",
            (0, "VerticalFrames") => "Types_ArchedTrussHollow_0_VerticalFrames",
            (1, "Origins") => "Types_ArchedTrussHollow_1_Origins",
            (1, "Displacement") => "Types_ArchedTrussHollow_1_Displacement",
            (1, "Frames") => "Types_ArchedTrussHollow_1_Frames",
            (1, "ShearY") => "Types_ArchedTrussHollow_1_ShearY",
            (1, "ShearZ") => "Types_ArchedTrussHollow_1_ShearZ",
            (1, "SourceVertices") => "Types_ArchedTrussHollow_1_SourceVertices",
            (1, "Corners") => "Types_ArchedTrussHollow_1_Corners",
            (1, "VerticalFrames") => "Types_ArchedTrussHollow_1_VerticalFrames",
            (2, "Origins") => "Types_ArchedTrussHollow_2_Origins",
            (2, "Displacement") => "Types_ArchedTrussHollow_2_Displacement",
            (2, "Frames") => "Types_ArchedTrussHollow_2_Frames",
            (2, "ShearY") => "Types_ArchedTrussHollow_2_ShearY",
            (2, "ShearZ") => "Types_ArchedTrussHollow_2_ShearZ",
            (2, "SourceVertices") => "Types_ArchedTrussHollow_2_SourceVertices",
            (2, "Corners") => "Types_ArchedTrussHollow_2_Corners",
            (2, "VerticalFrames") => "Types_ArchedTrussHollow_2_VerticalFrames",
        };
        return HardcodedNumbers.Load(key);
    }

    internal static Matrix4x4[] FrameTransforms(int lod) => GenerationParameters.Get("ArchedTrussHollow.Frames." + lod, () =>
    {
        var data = Data(lod, "VerticalFrames").F32;
        var result = new Matrix4x4[data.Length / Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[5]];
        for (var i = Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[6]; i < result.Length; i++)
        {
            var frame = Matrix4x4.identity;
            frame.m10 = data[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[7] * i];
            frame.m11 += data[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[8] * i + Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[9]];
            frame.m12 = data[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[10] * i + Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[11]];
            result[i] = frame;
        }

        return result;
    });
    internal static float3[] Origins(int lod) => GenerationParameters.Get("ArchedTrussHollow.Origins." + lod, () =>
    {
        var data = Data(lod, "Origins").F32;
        var result = new float3[data.Length / Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[12]];
        for (var i = Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[13]; i < result.Length; i++)
            result[i] = new float3(data[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[14] * i], data[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[15] * i + Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[16]], data[Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[17] * i + Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs.Values.I32[18]]);
        return result;
    });
}

// Embedded numerical arrays: Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs
internal static class Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs
{
    static Numeric_Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ArchedTrussHollow_ArchedTrussHollowBridgeGenerator_cs");
}
