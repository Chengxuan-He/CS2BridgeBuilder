using System;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class ArchedTrussBridgeGenerator : BridgeGeneratorBase
{
    internal ArchedTrussBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "ArchedTruss";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        await RecordedSteelSpan.ConstructAsync(target, factory, targetWidth, StyleId, ArchedTrussConstruction.NativeName, ArchedTrussConstruction.Parameters.F32, ArchedTrussConstruction.Data, ArchedTrussConstruction.Origins, minimumHeight: ArchedTrussConstruction.MinimumHeight);
        // User-selected shared pier; its bearing meets Pitt's terminal foot, not the upper hanger datum.
        var parameters = ArchedTrussConstruction.Parameters.F32;
        var bearingPalette = new Color[3];
        for (var i = 0; i < bearingPalette.Length; i++)
            bearingPalette[i] = new Color(parameters[5 + 4 * i], parameters[6 + 4 * i], parameters[7 + 4 * i], parameters[8 + 4 * i]);
        await ArchedTrussPier.AttachAsync(target, factory, targetWidth, ArchedTrussConstruction.PierVerticalOffset, bearingPalette: bearingPalette);
    }
}

internal static class ArchedTrussConstruction
{
    internal const string NativeName = "PittTrussBridge";
    internal const string ResourceAnchorName = "PittTrussBridge Mesh";
    internal const string Icon = "coui://bridgebuilderui/BridgeArchedTruss.svg";
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_ArchedTruss_Parameters");
    internal static float RoadWidth => Parameters.F32[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[0]];
    internal static float StructureWidth => Parameters.F32[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[1]];
    internal static float Length => Parameters.F32[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[2]];
    internal static float MinimumHeight => Parameters.F32[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[3]];
    internal static float PierVerticalOffset => Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.F32[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[5]];

    internal static HardcodedNumbers Data(int lod, string kind)
    {
        var key = (lod, kind) switch
        {
            (0, "Origins") => "Types_ArchedTruss_0_Origins",
            (0, "Displacement") => "Types_ArchedTruss_0_Displacement",
            (0, "Frames") => "Types_ArchedTruss_0_Frames",
            (0, "ShearY") => "Types_ArchedTruss_0_ShearY",
            (0, "ShearZ") => "Types_ArchedTruss_0_ShearZ",
            (0, "SourceVertices") => "Types_ArchedTruss_0_SourceVertices",
            (0, "Corners") => "Types_ArchedTruss_0_Corners",
            (1, "Origins") => "Types_ArchedTruss_1_Origins",
            (1, "Displacement") => "Types_ArchedTruss_1_Displacement",
            (1, "Frames") => "Types_ArchedTruss_1_Frames",
            (1, "ShearY") => "Types_ArchedTruss_1_ShearY",
            (1, "ShearZ") => "Types_ArchedTruss_1_ShearZ",
            (1, "SourceVertices") => "Types_ArchedTruss_1_SourceVertices",
            (1, "Corners") => "Types_ArchedTruss_1_Corners",
            (2, "Origins") => "Types_ArchedTruss_2_Origins",
            (2, "Displacement") => "Types_ArchedTruss_2_Displacement",
            (2, "Frames") => "Types_ArchedTruss_2_Frames",
            (2, "ShearY") => "Types_ArchedTruss_2_ShearY",
            (2, "ShearZ") => "Types_ArchedTruss_2_ShearZ",
            (2, "SourceVertices") => "Types_ArchedTruss_2_SourceVertices",
            (2, "Corners") => "Types_ArchedTruss_2_Corners",
        };
        return HardcodedNumbers.Load(key);
    }

    internal static float3[] Origins(int lod) => GenerationParameters.Get("ArchedTruss.Origins." + lod, () =>
    {
        var data = Data(lod, "Origins").F32;
        var result = new float3[data.Length / Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[4]];
        for (var i = Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[5]; i < result.Length; i++)
            result[i] = new float3(data[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[6] * i], data[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[7] * i + Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[8]], data[Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[9] * i + Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.Values.I32[10]]);
        return result;
    });
}

// Embedded numerical arrays: Types_ArchedTruss_ArchedTrussBridgeGenerator_cs
internal static class Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs
{
    static Numeric_Types_ArchedTruss_ArchedTrussBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ArchedTruss_ArchedTrussBridgeGenerator_cs");
}
