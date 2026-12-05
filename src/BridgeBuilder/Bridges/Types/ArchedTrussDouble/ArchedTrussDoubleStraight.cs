using CS2Mods.Shared.Infrastructure;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal static class ArchedTrussDoubleStraight
{
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_ArchedTrussDouble_Straight_Parameters");

    internal static HardcodedNumbers Data(int lod, string kind) => HardcodedNumbers.Load((lod, kind) switch
    {
        (0, "Origins") => "Types_ArchedTrussDouble_Straight_0_Origins",
        (0, "Displacement") => "Types_ArchedTrussDouble_Straight_0_Displacement",
        (0, "Frames") => "Types_ArchedTrussDouble_Straight_0_Frames",
        (0, "ShearY") => "Types_ArchedTrussDouble_Straight_0_ShearY",
        (0, "ShearZ") => "Types_ArchedTrussDouble_Straight_0_ShearZ",
        (0, "Transform") => "Types_ArchedTrussDouble_Straight_0_Transform",
        (0, "Weights") => "Types_ArchedTrussDouble_Straight_0_Weights",
        (0, "SourceTriangles") => "Types_ArchedTrussDouble_Straight_0_SourceTriangles",
        (0, "Corners") => "Types_ArchedTrussDouble_Straight_0_Corners",
        (0, "SourceFaces") => "Types_ArchedTrussDouble_Straight_0_SourceFaces",
        (1, "Origins") => "Types_ArchedTrussDouble_Straight_1_Origins",
        (1, "Displacement") => "Types_ArchedTrussDouble_Straight_1_Displacement",
        (1, "Frames") => "Types_ArchedTrussDouble_Straight_1_Frames",
        (1, "ShearY") => "Types_ArchedTrussDouble_Straight_1_ShearY",
        (1, "ShearZ") => "Types_ArchedTrussDouble_Straight_1_ShearZ",
        (1, "Transform") => "Types_ArchedTrussDouble_Straight_1_Transform",
        (1, "Weights") => "Types_ArchedTrussDouble_Straight_1_Weights",
        (1, "SourceTriangles") => "Types_ArchedTrussDouble_Straight_1_SourceTriangles",
        (1, "Corners") => "Types_ArchedTrussDouble_Straight_1_Corners",
        (1, "SourceFaces") => "Types_ArchedTrussDouble_Straight_1_SourceFaces",
        (2, "Origins") => "Types_ArchedTrussDouble_Straight_2_Origins",
        (2, "Displacement") => "Types_ArchedTrussDouble_Straight_2_Displacement",
        (2, "Frames") => "Types_ArchedTrussDouble_Straight_2_Frames",
        (2, "ShearY") => "Types_ArchedTrussDouble_Straight_2_ShearY",
        (2, "ShearZ") => "Types_ArchedTrussDouble_Straight_2_ShearZ",
        (2, "Transform") => "Types_ArchedTrussDouble_Straight_2_Transform",
        (2, "Weights") => "Types_ArchedTrussDouble_Straight_2_Weights",
        (2, "SourceTriangles") => "Types_ArchedTrussDouble_Straight_2_SourceTriangles",
        (2, "Corners") => "Types_ArchedTrussDouble_Straight_2_Corners",
        (2, "SourceFaces") => "Types_ArchedTrussDouble_Straight_2_SourceFaces",
    });
    internal static float3[] Origins(int lod) => GenerationParameters.Get("ArchedTrussDoubleStraight.Origins." + lod, () =>
    {
        var a = Data(lod, "Origins").F32;
        var result = new float3[a.Length / Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[0]];
        for (var i = Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[1]; i < result.Length; i++)
            result[i] = new float3(a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[2] * i], a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[3] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[4]], a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[5] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[6]]);
        return result;
    });
    internal static Matrix4x4[] FrameTransforms(int lod) => GenerationParameters.Get("ArchedTrussDoubleStraight.Frames." + lod, () =>
    {
        var a = Data(lod, "Transform").F32;
        var result = new Matrix4x4[a.Length / Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[7]];
        for (var i = Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[8]; i < result.Length; i++)
        {
            var m = Matrix4x4.identity;
            m.m00 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[9] * i];
            m.m01 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[10] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[11]];
            m.m02 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[12] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[13]];
            m.m10 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[14] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[15]];
            m.m11 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[16] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[17]];
            m.m12 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[18] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[19]];
            m.m20 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[20] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[21]];
            m.m21 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[22] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[23]];
            m.m22 = a[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[24] * i + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs.Values.I32[25]];
            result[i] = m;
        }

        return result;
    });
}

// Embedded numerical arrays: Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs
internal static class Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs
{
    static Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ArchedTrussDouble_ArchedTrussDoubleStraight_cs");
}
