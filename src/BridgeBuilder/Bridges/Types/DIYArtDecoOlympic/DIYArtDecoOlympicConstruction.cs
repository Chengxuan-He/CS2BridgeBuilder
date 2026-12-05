using System.Threading.Tasks;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal static class DIYArtDecoOlympicConstruction
{
    internal const string NativeName = "OlympicBridge";
    internal const string ResourceAnchorName = "OlympicBridge Mesh";
    internal const string Icon = "coui://bridgebuilderui/BridgeDIYArtDecoOlympic.svg";
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_DIYArtDecoOlympic_Parameters");
    internal static float RoadWidth => Parameters.F32[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[0]];
    internal static float StructureWidth => Parameters.F32[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[1]];
    internal static float Length => Parameters.F32[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[2]];
    internal static HardcodedNumbers NodeParameters => HardcodedNumbers.Load("Types_DIYArtDecoOlympic_NodeParameters");
    internal static float NodeHalfLength => NodeParameters.F32[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[3]];
    internal static float RepeatLength => NodeParameters.F32[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[4]];

    internal static void AddTerrainRules(StaticObjectPrefab support)
    {
        var data = HardcodedNumbers.Load("Types_DIYArtDecoOlympic_Terraform").F32;
        var terrain = support.AddComponent<BuildingTerraformOverride>();
        terrain.m_LevelMinOffset = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[5]]);
        terrain.m_LevelMaxOffset = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[6]]);
        terrain.m_LevelFrontLeft = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[7]]);
        terrain.m_LevelFrontRight = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[8]]);
        terrain.m_LevelBackLeft = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[9]]);
        terrain.m_LevelBackRight = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[10]]);
        terrain.m_SmoothMinOffset = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[11]]);
        terrain.m_SmoothMaxOffset = new float2(data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[12]]);
        terrain.m_HeightOffset = data[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[13]];
        terrain.m_AdditionalSmoothAreas = null;
        terrain.m_DontRaise = true;
        terrain.m_DontLower = true;
    }

    internal static async Task<RenderPrefab[]> CreatePartAsync(TowerFactory factory, string ownerName, float halfDelta, int part)
    {
        var original = factory.ResolveOriginal<RenderPrefab>(ResourceAnchorName);
        var renders = new RenderPrefab[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[14]];
        // Authored longitudinal X becomes construction -Z; authored width Z
        // becomes construction X. The same frame transforms native attributes.
        var frame = Matrix4x4.identity;
        frame.m00 = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[15];
        frame.m02 = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[16];
        frame.m20 = -Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[17];
        frame.m22 = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[18];
        for (var lod = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[19]; lod < renders.Length; lod++)
        {
            var source = lod == Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[20] ? original : factory.ResolveOriginal<RenderPrefab>("OlympicBridge_LOD" + lod + " Mesh");
            var name = ownerName + " Olympic-" + part + "-LOD" + lod;
            // No authored ColorVariations: retain the native white palette.
            var surfaces = part == Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[21] ? await factory.CreateRecordedNetworkSurfacesAsync(source, name, new[] { Color.white, Color.white, Color.white }) : null;
            renders[lod] = await factory.CreateRecordedRenderAsync(source, name, halfDelta, new[] { Data(lod, part, "Displacement").F32 }, new[] { Data(lod, part, "Frames").F32 }, xShearYCoefficients: new[] { Data(lod, part, "ShearY").F32 }, xShearZCoefficients: new[] { Data(lod, part, "ShearZ").F32 }, recordedOrigins: new[] { Origins(lod, part) }, sourceFrame: frame, sourceTriangleVertices: new[] { Data(lod, part, "SourceTriangles").I32 }, sourceTriangleWeights: new[] { Data(lod, part, "Weights").F32 }, explicitTriangleIndices: new[] { Data(lod, part, "Triangles").I32 }, sourceFaceIndices: new[] { Data(lod, part, "SourceFaces").I32 }, renderType: part == Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[22] && lod == Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[23] ? typeof(NetPiecePrefab) : typeof(RenderPrefab), receivingSurfaces: surfaces, recordedFrameTransforms: new[] { FrameMaps(lod, part) });
        }

        var authored = original.GetComponent<LodProperties>();
        var levels = renders[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[24]].AddComponent<LodProperties>();
        levels.m_Bias = authored.m_Bias;
        levels.m_ShadowBias = authored.m_ShadowBias;
        levels.m_LodMeshes = new[]
        {
            renders[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[25]],
            renders[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[26]]
        };
        return renders;
    }

    private static HardcodedNumbers Data(int lod, int part, string kind)
    {
        var resource = (lod, part, kind) switch
        {
            (0, 0, "Displacement") => "Types_DIYArtDecoOlympic_0_0_Displacement",
            (0, 0, "FrameMaps") => "Types_DIYArtDecoOlympic_0_0_FrameMaps",
            (0, 0, "Frames") => "Types_DIYArtDecoOlympic_0_0_Frames",
            (0, 0, "Origins") => "Types_DIYArtDecoOlympic_0_0_Origins",
            (0, 0, "ShearY") => "Types_DIYArtDecoOlympic_0_0_ShearY",
            (0, 0, "ShearZ") => "Types_DIYArtDecoOlympic_0_0_ShearZ",
            (0, 0, "SourceFaces") => "Types_DIYArtDecoOlympic_0_0_SourceFaces",
            (0, 0, "SourceTriangles") => "Types_DIYArtDecoOlympic_0_0_SourceTriangles",
            (0, 0, "Triangles") => "Types_DIYArtDecoOlympic_0_0_Triangles",
            (0, 0, "Weights") => "Types_DIYArtDecoOlympic_0_0_Weights",
            (0, 1, "Displacement") => "Types_DIYArtDecoOlympic_0_1_Displacement",
            (0, 1, "FrameMaps") => "Types_DIYArtDecoOlympic_0_1_FrameMaps",
            (0, 1, "Frames") => "Types_DIYArtDecoOlympic_0_1_Frames",
            (0, 1, "Origins") => "Types_DIYArtDecoOlympic_0_1_Origins",
            (0, 1, "ShearY") => "Types_DIYArtDecoOlympic_0_1_ShearY",
            (0, 1, "ShearZ") => "Types_DIYArtDecoOlympic_0_1_ShearZ",
            (0, 1, "SourceFaces") => "Types_DIYArtDecoOlympic_0_1_SourceFaces",
            (0, 1, "SourceTriangles") => "Types_DIYArtDecoOlympic_0_1_SourceTriangles",
            (0, 1, "Triangles") => "Types_DIYArtDecoOlympic_0_1_Triangles",
            (0, 1, "Weights") => "Types_DIYArtDecoOlympic_0_1_Weights",
            (0, 2, "Displacement") => "Types_DIYArtDecoOlympic_0_2_Displacement",
            (0, 2, "FrameMaps") => "Types_DIYArtDecoOlympic_0_2_FrameMaps",
            (0, 2, "Frames") => "Types_DIYArtDecoOlympic_0_2_Frames",
            (0, 2, "Origins") => "Types_DIYArtDecoOlympic_0_2_Origins",
            (0, 2, "ShearY") => "Types_DIYArtDecoOlympic_0_2_ShearY",
            (0, 2, "ShearZ") => "Types_DIYArtDecoOlympic_0_2_ShearZ",
            (0, 2, "SourceFaces") => "Types_DIYArtDecoOlympic_0_2_SourceFaces",
            (0, 2, "SourceTriangles") => "Types_DIYArtDecoOlympic_0_2_SourceTriangles",
            (0, 2, "Triangles") => "Types_DIYArtDecoOlympic_0_2_Triangles",
            (0, 2, "Weights") => "Types_DIYArtDecoOlympic_0_2_Weights",
            (0, 3, "Displacement") => "Types_DIYArtDecoOlympic_0_3_Displacement",
            (0, 3, "FrameMaps") => "Types_DIYArtDecoOlympic_0_3_FrameMaps",
            (0, 3, "Frames") => "Types_DIYArtDecoOlympic_0_3_Frames",
            (0, 3, "Origins") => "Types_DIYArtDecoOlympic_0_3_Origins",
            (0, 3, "ShearY") => "Types_DIYArtDecoOlympic_0_3_ShearY",
            (0, 3, "ShearZ") => "Types_DIYArtDecoOlympic_0_3_ShearZ",
            (0, 3, "SourceFaces") => "Types_DIYArtDecoOlympic_0_3_SourceFaces",
            (0, 3, "SourceTriangles") => "Types_DIYArtDecoOlympic_0_3_SourceTriangles",
            (0, 3, "Triangles") => "Types_DIYArtDecoOlympic_0_3_Triangles",
            (0, 3, "Weights") => "Types_DIYArtDecoOlympic_0_3_Weights",
            (0, 4, "Displacement") => "Types_DIYArtDecoOlympic_0_4_Displacement",
            (0, 4, "FrameMaps") => "Types_DIYArtDecoOlympic_0_4_FrameMaps",
            (0, 4, "Frames") => "Types_DIYArtDecoOlympic_0_4_Frames",
            (0, 4, "Origins") => "Types_DIYArtDecoOlympic_0_4_Origins",
            (0, 4, "ShearY") => "Types_DIYArtDecoOlympic_0_4_ShearY",
            (0, 4, "ShearZ") => "Types_DIYArtDecoOlympic_0_4_ShearZ",
            (0, 4, "SourceFaces") => "Types_DIYArtDecoOlympic_0_4_SourceFaces",
            (0, 4, "SourceTriangles") => "Types_DIYArtDecoOlympic_0_4_SourceTriangles",
            (0, 4, "Triangles") => "Types_DIYArtDecoOlympic_0_4_Triangles",
            (0, 4, "Weights") => "Types_DIYArtDecoOlympic_0_4_Weights",
            (1, 0, "Displacement") => "Types_DIYArtDecoOlympic_1_0_Displacement",
            (1, 0, "FrameMaps") => "Types_DIYArtDecoOlympic_1_0_FrameMaps",
            (1, 0, "Frames") => "Types_DIYArtDecoOlympic_1_0_Frames",
            (1, 0, "Origins") => "Types_DIYArtDecoOlympic_1_0_Origins",
            (1, 0, "ShearY") => "Types_DIYArtDecoOlympic_1_0_ShearY",
            (1, 0, "ShearZ") => "Types_DIYArtDecoOlympic_1_0_ShearZ",
            (1, 0, "SourceFaces") => "Types_DIYArtDecoOlympic_1_0_SourceFaces",
            (1, 0, "SourceTriangles") => "Types_DIYArtDecoOlympic_1_0_SourceTriangles",
            (1, 0, "Triangles") => "Types_DIYArtDecoOlympic_1_0_Triangles",
            (1, 0, "Weights") => "Types_DIYArtDecoOlympic_1_0_Weights",
            (1, 1, "Displacement") => "Types_DIYArtDecoOlympic_1_1_Displacement",
            (1, 1, "FrameMaps") => "Types_DIYArtDecoOlympic_1_1_FrameMaps",
            (1, 1, "Frames") => "Types_DIYArtDecoOlympic_1_1_Frames",
            (1, 1, "Origins") => "Types_DIYArtDecoOlympic_1_1_Origins",
            (1, 1, "ShearY") => "Types_DIYArtDecoOlympic_1_1_ShearY",
            (1, 1, "ShearZ") => "Types_DIYArtDecoOlympic_1_1_ShearZ",
            (1, 1, "SourceFaces") => "Types_DIYArtDecoOlympic_1_1_SourceFaces",
            (1, 1, "SourceTriangles") => "Types_DIYArtDecoOlympic_1_1_SourceTriangles",
            (1, 1, "Triangles") => "Types_DIYArtDecoOlympic_1_1_Triangles",
            (1, 1, "Weights") => "Types_DIYArtDecoOlympic_1_1_Weights",
            (1, 2, "Displacement") => "Types_DIYArtDecoOlympic_1_2_Displacement",
            (1, 2, "FrameMaps") => "Types_DIYArtDecoOlympic_1_2_FrameMaps",
            (1, 2, "Frames") => "Types_DIYArtDecoOlympic_1_2_Frames",
            (1, 2, "Origins") => "Types_DIYArtDecoOlympic_1_2_Origins",
            (1, 2, "ShearY") => "Types_DIYArtDecoOlympic_1_2_ShearY",
            (1, 2, "ShearZ") => "Types_DIYArtDecoOlympic_1_2_ShearZ",
            (1, 2, "SourceFaces") => "Types_DIYArtDecoOlympic_1_2_SourceFaces",
            (1, 2, "SourceTriangles") => "Types_DIYArtDecoOlympic_1_2_SourceTriangles",
            (1, 2, "Triangles") => "Types_DIYArtDecoOlympic_1_2_Triangles",
            (1, 2, "Weights") => "Types_DIYArtDecoOlympic_1_2_Weights",
            (1, 3, "Displacement") => "Types_DIYArtDecoOlympic_1_3_Displacement",
            (1, 3, "FrameMaps") => "Types_DIYArtDecoOlympic_1_3_FrameMaps",
            (1, 3, "Frames") => "Types_DIYArtDecoOlympic_1_3_Frames",
            (1, 3, "Origins") => "Types_DIYArtDecoOlympic_1_3_Origins",
            (1, 3, "ShearY") => "Types_DIYArtDecoOlympic_1_3_ShearY",
            (1, 3, "ShearZ") => "Types_DIYArtDecoOlympic_1_3_ShearZ",
            (1, 3, "SourceFaces") => "Types_DIYArtDecoOlympic_1_3_SourceFaces",
            (1, 3, "SourceTriangles") => "Types_DIYArtDecoOlympic_1_3_SourceTriangles",
            (1, 3, "Triangles") => "Types_DIYArtDecoOlympic_1_3_Triangles",
            (1, 3, "Weights") => "Types_DIYArtDecoOlympic_1_3_Weights",
            (1, 4, "Displacement") => "Types_DIYArtDecoOlympic_1_4_Displacement",
            (1, 4, "FrameMaps") => "Types_DIYArtDecoOlympic_1_4_FrameMaps",
            (1, 4, "Frames") => "Types_DIYArtDecoOlympic_1_4_Frames",
            (1, 4, "Origins") => "Types_DIYArtDecoOlympic_1_4_Origins",
            (1, 4, "ShearY") => "Types_DIYArtDecoOlympic_1_4_ShearY",
            (1, 4, "ShearZ") => "Types_DIYArtDecoOlympic_1_4_ShearZ",
            (1, 4, "SourceFaces") => "Types_DIYArtDecoOlympic_1_4_SourceFaces",
            (1, 4, "SourceTriangles") => "Types_DIYArtDecoOlympic_1_4_SourceTriangles",
            (1, 4, "Triangles") => "Types_DIYArtDecoOlympic_1_4_Triangles",
            (1, 4, "Weights") => "Types_DIYArtDecoOlympic_1_4_Weights",
            (2, 0, "Displacement") => "Types_DIYArtDecoOlympic_2_0_Displacement",
            (2, 0, "FrameMaps") => "Types_DIYArtDecoOlympic_2_0_FrameMaps",
            (2, 0, "Frames") => "Types_DIYArtDecoOlympic_2_0_Frames",
            (2, 0, "Origins") => "Types_DIYArtDecoOlympic_2_0_Origins",
            (2, 0, "ShearY") => "Types_DIYArtDecoOlympic_2_0_ShearY",
            (2, 0, "ShearZ") => "Types_DIYArtDecoOlympic_2_0_ShearZ",
            (2, 0, "SourceFaces") => "Types_DIYArtDecoOlympic_2_0_SourceFaces",
            (2, 0, "SourceTriangles") => "Types_DIYArtDecoOlympic_2_0_SourceTriangles",
            (2, 0, "Triangles") => "Types_DIYArtDecoOlympic_2_0_Triangles",
            (2, 0, "Weights") => "Types_DIYArtDecoOlympic_2_0_Weights",
            (2, 1, "Displacement") => "Types_DIYArtDecoOlympic_2_1_Displacement",
            (2, 1, "FrameMaps") => "Types_DIYArtDecoOlympic_2_1_FrameMaps",
            (2, 1, "Frames") => "Types_DIYArtDecoOlympic_2_1_Frames",
            (2, 1, "Origins") => "Types_DIYArtDecoOlympic_2_1_Origins",
            (2, 1, "ShearY") => "Types_DIYArtDecoOlympic_2_1_ShearY",
            (2, 1, "ShearZ") => "Types_DIYArtDecoOlympic_2_1_ShearZ",
            (2, 1, "SourceFaces") => "Types_DIYArtDecoOlympic_2_1_SourceFaces",
            (2, 1, "SourceTriangles") => "Types_DIYArtDecoOlympic_2_1_SourceTriangles",
            (2, 1, "Triangles") => "Types_DIYArtDecoOlympic_2_1_Triangles",
            (2, 1, "Weights") => "Types_DIYArtDecoOlympic_2_1_Weights",
            (2, 2, "Displacement") => "Types_DIYArtDecoOlympic_2_2_Displacement",
            (2, 2, "FrameMaps") => "Types_DIYArtDecoOlympic_2_2_FrameMaps",
            (2, 2, "Frames") => "Types_DIYArtDecoOlympic_2_2_Frames",
            (2, 2, "Origins") => "Types_DIYArtDecoOlympic_2_2_Origins",
            (2, 2, "ShearY") => "Types_DIYArtDecoOlympic_2_2_ShearY",
            (2, 2, "ShearZ") => "Types_DIYArtDecoOlympic_2_2_ShearZ",
            (2, 2, "SourceFaces") => "Types_DIYArtDecoOlympic_2_2_SourceFaces",
            (2, 2, "SourceTriangles") => "Types_DIYArtDecoOlympic_2_2_SourceTriangles",
            (2, 2, "Triangles") => "Types_DIYArtDecoOlympic_2_2_Triangles",
            (2, 2, "Weights") => "Types_DIYArtDecoOlympic_2_2_Weights",
            (2, 3, "Displacement") => "Types_DIYArtDecoOlympic_2_3_Displacement",
            (2, 3, "FrameMaps") => "Types_DIYArtDecoOlympic_2_3_FrameMaps",
            (2, 3, "Frames") => "Types_DIYArtDecoOlympic_2_3_Frames",
            (2, 3, "Origins") => "Types_DIYArtDecoOlympic_2_3_Origins",
            (2, 3, "ShearY") => "Types_DIYArtDecoOlympic_2_3_ShearY",
            (2, 3, "ShearZ") => "Types_DIYArtDecoOlympic_2_3_ShearZ",
            (2, 3, "SourceFaces") => "Types_DIYArtDecoOlympic_2_3_SourceFaces",
            (2, 3, "SourceTriangles") => "Types_DIYArtDecoOlympic_2_3_SourceTriangles",
            (2, 3, "Triangles") => "Types_DIYArtDecoOlympic_2_3_Triangles",
            (2, 3, "Weights") => "Types_DIYArtDecoOlympic_2_3_Weights",
            (2, 4, "Displacement") => "Types_DIYArtDecoOlympic_2_4_Displacement",
            (2, 4, "FrameMaps") => "Types_DIYArtDecoOlympic_2_4_FrameMaps",
            (2, 4, "Frames") => "Types_DIYArtDecoOlympic_2_4_Frames",
            (2, 4, "Origins") => "Types_DIYArtDecoOlympic_2_4_Origins",
            (2, 4, "ShearY") => "Types_DIYArtDecoOlympic_2_4_ShearY",
            (2, 4, "ShearZ") => "Types_DIYArtDecoOlympic_2_4_ShearZ",
            (2, 4, "SourceFaces") => "Types_DIYArtDecoOlympic_2_4_SourceFaces",
            (2, 4, "SourceTriangles") => "Types_DIYArtDecoOlympic_2_4_SourceTriangles",
            (2, 4, "Triangles") => "Types_DIYArtDecoOlympic_2_4_Triangles",
            (2, 4, "Weights") => "Types_DIYArtDecoOlympic_2_4_Weights",
        };
        return HardcodedNumbers.Load(resource);
    }

    private static Matrix4x4[] FrameMaps(int lod, int part) => GenerationParameters.Get("DIYArtDecoOlympic.FrameMaps." + lod + "." + part, () =>
    {
        var values = Data(lod, part, "FrameMaps").F32;
        var result = new Matrix4x4[values.Length / Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[27]];
        for (var i = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[28]; i < result.Length; i++)
            for (var entry = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[29]; entry < Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[30]; entry++)
                result[i][entry] = values[i * Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[31] + entry];
        return result;
    });
    private static float3[] Origins(int lod, int part) => GenerationParameters.Get("DIYArtDecoOlympic.Origins." + lod + "." + part, () =>
    {
        var values = Data(lod, part, "Origins").F32;
        var result = new float3[values.Length / Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[32]];
        for (var i = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[33]; i < result.Length; i++)
            result[i] = new float3(values[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[34] * i], values[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[35] * i + Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[36]], values[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[37] * i + Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs.Values.I32[38]]);
        return result;
    });
}

// Embedded numerical arrays: Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs
internal static class Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs
{
    static Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_DIYArtDecoOlympic_DIYArtDecoOlympicConstruction_cs");
}
