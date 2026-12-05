using System;
using System.Threading.Tasks;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// Measured render construction for mod 136168 version 1. The final generator
// supplies native placement; this helper creates no intermediate network root.
internal static class DIYArtDecoFourthStreetConstruction
{
    internal const string NativeName = "4thStBridgeComplete";
    internal const string ResourceAnchorName = "4thStBridgeDeck Mesh";
    internal const string Icon = "coui://bridgebuilderui/BridgeDIYArtDecoFourthStreet.svg";
    internal static float RoadWidth => Parameters.F32[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[0]];
    internal static float StructureWidth => Parameters.F32[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[1]];
    internal static float Length => Parameters.F32[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[2]];
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_DIYArtDecoFourthStreet_Parameters");
    internal static HardcodedNumbers NodeParameters => HardcodedNumbers.Load("Types_DIYArtDecoFourthStreet_NodeParameters");
    internal static float NodeHalfLength => NodeParameters.F32[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[3]];
    internal static float RepeatLength => NodeParameters.F32[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[4]];

    internal static void AddTerrainRules(StaticObjectPrefab support)
    {
        var data = HardcodedNumbers.Load("Types_DIYArtDecoFourthStreet_Terraform").F32;
        var terrain = support.AddComponent<BuildingTerraformOverride>();
        terrain.m_LevelMinOffset = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[5]]);
        terrain.m_LevelMaxOffset = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[6]]);
        terrain.m_LevelFrontLeft = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[7]]);
        terrain.m_LevelFrontRight = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[8]]);
        terrain.m_LevelBackLeft = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[9]]);
        terrain.m_LevelBackRight = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[10]]);
        terrain.m_SmoothMinOffset = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[11]]);
        terrain.m_SmoothMaxOffset = new float2(data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[12]]);
        terrain.m_HeightOffset = data[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[13]];
        terrain.m_AdditionalSmoothAreas = null;
        terrain.m_DontRaise = true;
        terrain.m_DontLower = true;
    }

    internal static async Task<RenderPrefab[]> CreatePartAsync(TowerFactory factory, string ownerName, float halfDelta, bool deck, int part)
    {
        var stem = deck ? "4thStBridgeDeck" : "4thStBridgePillar";
        var role = deck ? "Deck" : "Pillar";
        var renders = new RenderPrefab[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[14]];
        var original = factory.ResolveOriginal<RenderPrefab>(stem + " Mesh");
        for (var lod = Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[15]; lod < renders.Length; lod++)
        {
            var source = lod == Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[16] ? original : factory.ResolveOriginal<RenderPrefab>(stem + "_LOD" + lod + " Mesh");
            var name = ownerName + " FourthStreet-" + role + "-" + part + "-LOD" + lod;
            // The installed source contains no ColorVariations component;
            // native object palette defaults are white in all three slots.
            var surfaces = deck ? await factory.CreateRecordedNetworkSurfacesAsync(source, name, new[] { Color.white, Color.white, Color.white }) : null;
            renders[lod] = await factory.CreateRecordedRenderAsync(source, name, halfDelta, new[] { Data(role, lod, part, "Displacement").F32 }, new[] { Data(role, lod, part, "Frames").F32 }, xShearYCoefficients: new[] { Data(role, lod, part, "ShearY").F32 }, xShearZCoefficients: new[] { Data(role, lod, part, "ShearZ").F32 }, recordedOrigins: new[] { Origins(role, lod, part) }, sourceTriangleVertices: new[] { Data(role, lod, part, "SourceTriangles").I32 }, sourceTriangleWeights: new[] { Data(role, lod, part, "Weights").F32 }, explicitTriangleIndices: new[] { Data(role, lod, part, "Triangles").I32 }, sourceFaceIndices: new[] { Data(role, lod, part, "SourceFaces").I32 }, recordedFrameTransforms: new[] { FrameMaps(role, lod, part) }, renderType: deck && lod == Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[17] ? typeof(NetPiecePrefab) : typeof(RenderPrefab), receivingSurfaces: surfaces);
        }

        var authored = original.GetComponent<LodProperties>();
        var levels = renders[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[18]].AddComponent<LodProperties>();
        levels.m_Bias = authored.m_Bias;
        levels.m_ShadowBias = authored.m_ShadowBias;
        levels.m_LodMeshes = new[]
        {
            renders[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[19]],
            renders[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[20]]
        };
        return renders;
    }

    private static HardcodedNumbers Data(string role, int lod, int part, string kind)
    {
        var resource = (role, lod, part, kind) switch
        {
            ("Deck", 0, 0, "Origins") => "Types_DIYArtDecoFourthStreet_Deck_0_0_Origins",
            ("Deck", 0, 0, "Displacement") => "Types_DIYArtDecoFourthStreet_Deck_0_0_Displacement",
            ("Deck", 0, 0, "Frames") => "Types_DIYArtDecoFourthStreet_Deck_0_0_Frames",
            ("Deck", 0, 0, "ShearY") => "Types_DIYArtDecoFourthStreet_Deck_0_0_ShearY",
            ("Deck", 0, 0, "ShearZ") => "Types_DIYArtDecoFourthStreet_Deck_0_0_ShearZ",
            ("Deck", 0, 0, "Weights") => "Types_DIYArtDecoFourthStreet_Deck_0_0_Weights",
            ("Deck", 0, 0, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Deck_0_0_FrameMaps",
            ("Deck", 0, 0, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Deck_0_0_SourceTriangles",
            ("Deck", 0, 0, "Triangles") => "Types_DIYArtDecoFourthStreet_Deck_0_0_Triangles",
            ("Deck", 0, 0, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Deck_0_0_SourceFaces",
            ("Deck", 1, 0, "Origins") => "Types_DIYArtDecoFourthStreet_Deck_1_0_Origins",
            ("Deck", 1, 0, "Displacement") => "Types_DIYArtDecoFourthStreet_Deck_1_0_Displacement",
            ("Deck", 1, 0, "Frames") => "Types_DIYArtDecoFourthStreet_Deck_1_0_Frames",
            ("Deck", 1, 0, "ShearY") => "Types_DIYArtDecoFourthStreet_Deck_1_0_ShearY",
            ("Deck", 1, 0, "ShearZ") => "Types_DIYArtDecoFourthStreet_Deck_1_0_ShearZ",
            ("Deck", 1, 0, "Weights") => "Types_DIYArtDecoFourthStreet_Deck_1_0_Weights",
            ("Deck", 1, 0, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Deck_1_0_FrameMaps",
            ("Deck", 1, 0, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Deck_1_0_SourceTriangles",
            ("Deck", 1, 0, "Triangles") => "Types_DIYArtDecoFourthStreet_Deck_1_0_Triangles",
            ("Deck", 1, 0, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Deck_1_0_SourceFaces",
            ("Deck", 2, 0, "Origins") => "Types_DIYArtDecoFourthStreet_Deck_2_0_Origins",
            ("Deck", 2, 0, "Displacement") => "Types_DIYArtDecoFourthStreet_Deck_2_0_Displacement",
            ("Deck", 2, 0, "Frames") => "Types_DIYArtDecoFourthStreet_Deck_2_0_Frames",
            ("Deck", 2, 0, "ShearY") => "Types_DIYArtDecoFourthStreet_Deck_2_0_ShearY",
            ("Deck", 2, 0, "ShearZ") => "Types_DIYArtDecoFourthStreet_Deck_2_0_ShearZ",
            ("Deck", 2, 0, "Weights") => "Types_DIYArtDecoFourthStreet_Deck_2_0_Weights",
            ("Deck", 2, 0, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Deck_2_0_FrameMaps",
            ("Deck", 2, 0, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Deck_2_0_SourceTriangles",
            ("Deck", 2, 0, "Triangles") => "Types_DIYArtDecoFourthStreet_Deck_2_0_Triangles",
            ("Deck", 2, 0, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Deck_2_0_SourceFaces",
            ("Pillar", 0, 0, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_Origins",
            ("Pillar", 0, 0, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_Displacement",
            ("Pillar", 0, 0, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_Frames",
            ("Pillar", 0, 0, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_ShearY",
            ("Pillar", 0, 0, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_ShearZ",
            ("Pillar", 0, 0, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_Weights",
            ("Pillar", 0, 0, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_FrameMaps",
            ("Pillar", 0, 0, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_SourceTriangles",
            ("Pillar", 0, 0, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_Triangles",
            ("Pillar", 0, 0, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_0_0_SourceFaces",
            ("Pillar", 0, 1, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_Origins",
            ("Pillar", 0, 1, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_Displacement",
            ("Pillar", 0, 1, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_Frames",
            ("Pillar", 0, 1, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_ShearY",
            ("Pillar", 0, 1, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_ShearZ",
            ("Pillar", 0, 1, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_Weights",
            ("Pillar", 0, 1, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_FrameMaps",
            ("Pillar", 0, 1, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_SourceTriangles",
            ("Pillar", 0, 1, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_Triangles",
            ("Pillar", 0, 1, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_0_1_SourceFaces",
            ("Pillar", 0, 2, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_Origins",
            ("Pillar", 0, 2, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_Displacement",
            ("Pillar", 0, 2, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_Frames",
            ("Pillar", 0, 2, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_ShearY",
            ("Pillar", 0, 2, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_ShearZ",
            ("Pillar", 0, 2, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_Weights",
            ("Pillar", 0, 2, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_FrameMaps",
            ("Pillar", 0, 2, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_SourceTriangles",
            ("Pillar", 0, 2, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_Triangles",
            ("Pillar", 0, 2, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_0_2_SourceFaces",
            ("Pillar", 1, 0, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_Origins",
            ("Pillar", 1, 0, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_Displacement",
            ("Pillar", 1, 0, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_Frames",
            ("Pillar", 1, 0, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_ShearY",
            ("Pillar", 1, 0, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_ShearZ",
            ("Pillar", 1, 0, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_Weights",
            ("Pillar", 1, 0, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_FrameMaps",
            ("Pillar", 1, 0, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_SourceTriangles",
            ("Pillar", 1, 0, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_Triangles",
            ("Pillar", 1, 0, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_1_0_SourceFaces",
            ("Pillar", 1, 1, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_Origins",
            ("Pillar", 1, 1, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_Displacement",
            ("Pillar", 1, 1, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_Frames",
            ("Pillar", 1, 1, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_ShearY",
            ("Pillar", 1, 1, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_ShearZ",
            ("Pillar", 1, 1, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_Weights",
            ("Pillar", 1, 1, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_FrameMaps",
            ("Pillar", 1, 1, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_SourceTriangles",
            ("Pillar", 1, 1, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_Triangles",
            ("Pillar", 1, 1, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_1_1_SourceFaces",
            ("Pillar", 1, 2, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_Origins",
            ("Pillar", 1, 2, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_Displacement",
            ("Pillar", 1, 2, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_Frames",
            ("Pillar", 1, 2, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_ShearY",
            ("Pillar", 1, 2, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_ShearZ",
            ("Pillar", 1, 2, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_Weights",
            ("Pillar", 1, 2, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_FrameMaps",
            ("Pillar", 1, 2, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_SourceTriangles",
            ("Pillar", 1, 2, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_Triangles",
            ("Pillar", 1, 2, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_1_2_SourceFaces",
            ("Pillar", 2, 0, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_Origins",
            ("Pillar", 2, 0, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_Displacement",
            ("Pillar", 2, 0, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_Frames",
            ("Pillar", 2, 0, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_ShearY",
            ("Pillar", 2, 0, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_ShearZ",
            ("Pillar", 2, 0, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_Weights",
            ("Pillar", 2, 0, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_FrameMaps",
            ("Pillar", 2, 0, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_SourceTriangles",
            ("Pillar", 2, 0, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_Triangles",
            ("Pillar", 2, 0, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_2_0_SourceFaces",
            ("Pillar", 2, 1, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_Origins",
            ("Pillar", 2, 1, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_Displacement",
            ("Pillar", 2, 1, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_Frames",
            ("Pillar", 2, 1, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_ShearY",
            ("Pillar", 2, 1, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_ShearZ",
            ("Pillar", 2, 1, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_Weights",
            ("Pillar", 2, 1, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_FrameMaps",
            ("Pillar", 2, 1, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_SourceTriangles",
            ("Pillar", 2, 1, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_Triangles",
            ("Pillar", 2, 1, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_2_1_SourceFaces",
            ("Pillar", 2, 2, "Origins") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_Origins",
            ("Pillar", 2, 2, "Displacement") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_Displacement",
            ("Pillar", 2, 2, "Frames") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_Frames",
            ("Pillar", 2, 2, "ShearY") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_ShearY",
            ("Pillar", 2, 2, "ShearZ") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_ShearZ",
            ("Pillar", 2, 2, "Weights") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_Weights",
            ("Pillar", 2, 2, "FrameMaps") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_FrameMaps",
            ("Pillar", 2, 2, "SourceTriangles") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_SourceTriangles",
            ("Pillar", 2, 2, "Triangles") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_Triangles",
            ("Pillar", 2, 2, "SourceFaces") => "Types_DIYArtDecoFourthStreet_Pillar_2_2_SourceFaces",
        };
        return HardcodedNumbers.Load(resource);
    }

    private static Matrix4x4[] FrameMaps(string role, int lod, int part) => GenerationParameters.Get("DIYArtDecoFourthStreet.FrameMaps." + role + "." + lod + "." + part, () =>
    {
        var values = Data(role, lod, part, "FrameMaps").F32;
        var result = new Matrix4x4[values.Length / Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[21]];
        for (var i = Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[22]; i < result.Length; i++)
            for (var entry = Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[23]; entry < Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[24]; entry++)
                result[i][entry] = values[i * Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[25] + entry];
        return result;
    });
    private static float3[] Origins(string role, int lod, int part) => GenerationParameters.Get("DIYArtDecoFourthStreet.Origins." + role + "." + lod + "." + part, () =>
    {
        var values = Data(role, lod, part, "Origins").F32;
        var result = new float3[values.Length / Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[26]];
        for (var i = Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[27]; i < result.Length; i++)
            result[i] = new float3(values[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[28] * i], values[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[29] * i + Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[30]], values[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[31] * i + Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs.Values.I32[32]]);
        return result;
    });
}

// Embedded numerical arrays: Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs
internal static class Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs
{
    static Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetConstruction_cs");
}
