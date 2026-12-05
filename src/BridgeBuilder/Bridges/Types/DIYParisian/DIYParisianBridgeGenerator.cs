using System;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class DIYParisianBridgeGenerator : BridgeGeneratorBase
{
    internal DIYParisianBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "DIYParisian";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        // Source slab Y=20 uses the recorded construction datum Y=19: the
        // selected road is 1 m lower relative to the structure. Keep its native
        // connection height; every structural LOD already contains that relation.
        var bearingHeight = BridgeRoadGeneration.Find(target)!.LowerHeight;
        var half = (targetWidth - DIYParisianConstruction.RoadWidth) / Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[0];
        var parts = new RenderPrefab[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[0]][];
        for (var part = Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[1]; part < parts.Length; part++)
        {
            var renders = parts[part] = new RenderPrefab[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[2]];
            for (var lod = Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[3]; lod < renders.Length; lod++)
            {
                var source = factory.ResolveOriginal<RenderPrefab>(DIYParisianConstruction.RenderName(lod));
                var name = target.name + " Parisian-" + part + "-LOD" + lod;
                // The actual source palette is three RGBA-white entries. Its native
                // identity palette requires no synthesized palette program.
                var surfaces = part == Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[4] ? await factory.CreateRecordedNetworkSurfacesAsync(source, name, new[] { Color.white, Color.white, Color.white }) : null;
                renders[lod] = await factory.CreateRecordedRenderAsync(source, name, half, new[] { DIYParisianConstruction.Data(lod, part, "Displacement").F32 }, new[] { DIYParisianConstruction.Data(lod, part, "Frames").F32 }, xShearYCoefficients: new[] { DIYParisianConstruction.Data(lod, part, "ShearY").F32 }, xShearZCoefficients: new[] { DIYParisianConstruction.Data(lod, part, "ShearZ").F32 }, recordedOrigins: new[] { DIYParisianConstruction.Origins(lod, part) }, sourceTriangleVertices: new[] { DIYParisianConstruction.Data(lod, part, "SourceTriangles").I32 }, sourceTriangleWeights: new[] { DIYParisianConstruction.Data(lod, part, "Weights").F32 }, explicitTriangleIndices: new[] { DIYParisianConstruction.Data(lod, part, "Triangles").I32 }, sourceFaceIndices: new[] { DIYParisianConstruction.Data(lod, part, "SourceFaces").I32 }, renderType: part == Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[5] && lod == Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[6] ? typeof(NetPiecePrefab) : typeof(RenderPrefab), receivingSurfaces: surfaces);
            }

            // All three authored levels are retained, including the source's identical
            // first two Geometry payloads. Native LOD selection owns their transition.
            var levels = renders[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[7]].AddComponent<LodProperties>();
            levels.m_Bias = levels.m_ShadowBias = Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[1];
            levels.m_LodMeshes = new[]
            {
                renders[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[8]],
                renders[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[9]]
            };
        }

        var piece = (NetPiecePrefab)parts[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[10]][Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[11]];
        piece.m_Layer = NetPieceLayer.Top;
        piece.m_Width = targetWidth + DIYParisianConstruction.StructureWidth - DIYParisianConstruction.RoadWidth;
        piece.m_Length = DIYParisianConstruction.Span;
        // Preserve the measured source ends and lateral detail when native
        // composition meshes are compared for rotated cache reuse.
        var asymmetric = piece.AddOrGetComponent<AsymmetricPieceMesh>();
        asymmetric.m_Sideways = true;
        asymmetric.m_Lengthwise = true;
        piece.m_NodeOffset = Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[2];
        piece.m_HeightRange = new Bounds1(DIYParisianConstruction.MinimumArchHeight, DIYParisianConstruction.MaximumArchHeight);
        piece.AddComponent<NetPieceTiling>().m_DisableTextureTiling = true;
        // A real native node owns one complete rigid pier. Its two authored halves
        // are recorded about their shared repeat plane; measured cut closures keep
        // terminal piers complete as well. Neither the roadway nor the edge domain
        // is shortened by a meshless FixedNodeSize reservation.
        var support = ScriptableObject.CreateInstance<StaticObjectPrefab>();
        support.name = target.name + " ParisianNode";
        support.AddComponent<UnderwaterObject>().m_AllowDryland = true;
        support.AddComponent<PillarObject>().m_Type = PillarType.None;
        support.m_Meshes = new[]
        {
            new ObjectMeshInfo { m_Mesh = parts[1][0], m_Rotation = quaternion.identity },
            new ObjectMeshInfo { m_Mesh = parts[2][0], m_Rotation = quaternion.identity }
        };
        factory.AdoptMovableSections(new PrefabBase[] { support });
        var section = ScriptableObject.CreateInstance<NetSectionPrefab>();
        section.name = target.name + " ParisianSection";
        section.m_SubSections = Array.Empty<NetSubSectionInfo>();
        section.m_Pieces = new[]
        {
            new NetPieceInfo
            {
                m_Piece = piece,
                m_Offset = new float3(Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[8], bearingHeight, Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[9]),
                // Include the real structural width in native default composition
                // priority, but never render the deforming arch inside the node.
                m_RequireAll = Array.Empty<NetPieceRequirements>(),
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = new[]
                {
                    NetPieceRequirements.Node
                }
            }
        };
        factory.AdoptMovableSections(new PrefabBase[] { section });
        target.AddOrGetComponent<OverheadNetSections>().m_Sections = new[]
        {
            new NetSectionInfo
            {
                m_Section = section,
                m_Median = true,
                // BridgeBuildStyle.Elevated already selects elevated construction.
                // Native zero-state width also needs this actual structural section.
                m_RequireAll = Array.Empty<NetPieceRequirements>(),
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = Array.Empty<NetPieceRequirements>()
            }
        };
        var objects = target.AddOrGetComponent<NetSubObjects>();
        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(item => item?.m_Object == null || !item.m_Object.Has<PillarObject>()).Concat(new[] { new NetSubObjectInfo { m_Object = support, m_Position = new float3(Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[10], bearingHeight, Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[11]), m_Rotation = new quaternion(Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[12], Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[13], Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[14], Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[15]), m_Placement = NetObjectPlacement.Node, m_RequireElevated = true } }).ToArray();
        target.m_AggregateType = factory.ResolveOriginal<AggregateNetPrefab>("Bridge");
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.m_SegmentLength = DIYParisianConstruction.Length;
        bridge.m_Hanging = Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.F32[16];
        bridge.m_CanCurve = false;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
    }
}

internal static class DIYParisianConstruction
{
    internal const string NativeName = "EuroArchBridgeLong";
    internal const string ResourceAnchorName = "EuroArchBridgeLong Mesh";
    internal const string Icon = "coui://bridgebuilderui/BridgeDIYParisian.svg";
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_DIYParisian_Parameters");
    internal static float MinimumArchHeight => Parameters.F32[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[16]];
    internal static float MaximumArchHeight => Parameters.F32[8];
    internal static float RoadWidth => Parameters.F32[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[17]];
    internal static float StructureWidth => Parameters.F32[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[18]];
    internal static float Span => Parameters.F32[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[19]];
    internal static float Length => Parameters.F32[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[20]];
    internal static float EndAllowance => Parameters.F32[Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[21]];

    internal static string RenderName(int lod) => lod == Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[22] ? ResourceAnchorName : "EuroArchBridgeLong_LOD" + lod + " Mesh";
    internal static HardcodedNumbers Data(int lod, int part, string kind) => HardcodedNumbers.Load((lod, part, kind) switch
    {
        (0, 0, "Origins") => "Types_DIYParisian_0_0_Origins",
        (0, 0, "Displacement") => "Types_DIYParisian_0_0_Displacement",
        (0, 0, "Frames") => "Types_DIYParisian_0_0_Frames",
        (0, 0, "ShearY") => "Types_DIYParisian_0_0_ShearY",
        (0, 0, "ShearZ") => "Types_DIYParisian_0_0_ShearZ",
        (0, 0, "SourceTriangles") => "Types_DIYParisian_0_0_SourceTriangles",
        (0, 0, "Weights") => "Types_DIYParisian_0_0_Weights",
        (0, 0, "Triangles") => "Types_DIYParisian_0_0_Triangles",
        (0, 0, "SourceFaces") => "Types_DIYParisian_0_0_SourceFaces",
        (0, 1, "Origins") => "Types_DIYParisian_0_1_Origins",
        (0, 1, "Displacement") => "Types_DIYParisian_0_1_Displacement",
        (0, 1, "Frames") => "Types_DIYParisian_0_1_Frames",
        (0, 1, "ShearY") => "Types_DIYParisian_0_1_ShearY",
        (0, 1, "ShearZ") => "Types_DIYParisian_0_1_ShearZ",
        (0, 1, "SourceTriangles") => "Types_DIYParisian_0_1_SourceTriangles",
        (0, 1, "Weights") => "Types_DIYParisian_0_1_Weights",
        (0, 1, "Triangles") => "Types_DIYParisian_0_1_Triangles",
        (0, 1, "SourceFaces") => "Types_DIYParisian_0_1_SourceFaces",
        (0, 2, "Origins") => "Types_DIYParisian_0_2_Origins",
        (0, 2, "Displacement") => "Types_DIYParisian_0_2_Displacement",
        (0, 2, "Frames") => "Types_DIYParisian_0_2_Frames",
        (0, 2, "ShearY") => "Types_DIYParisian_0_2_ShearY",
        (0, 2, "ShearZ") => "Types_DIYParisian_0_2_ShearZ",
        (0, 2, "SourceTriangles") => "Types_DIYParisian_0_2_SourceTriangles",
        (0, 2, "Weights") => "Types_DIYParisian_0_2_Weights",
        (0, 2, "Triangles") => "Types_DIYParisian_0_2_Triangles",
        (0, 2, "SourceFaces") => "Types_DIYParisian_0_2_SourceFaces",
        (1, 0, "Origins") => "Types_DIYParisian_1_0_Origins",
        (1, 0, "Displacement") => "Types_DIYParisian_1_0_Displacement",
        (1, 0, "Frames") => "Types_DIYParisian_1_0_Frames",
        (1, 0, "ShearY") => "Types_DIYParisian_1_0_ShearY",
        (1, 0, "ShearZ") => "Types_DIYParisian_1_0_ShearZ",
        (1, 0, "SourceTriangles") => "Types_DIYParisian_1_0_SourceTriangles",
        (1, 0, "Weights") => "Types_DIYParisian_1_0_Weights",
        (1, 0, "Triangles") => "Types_DIYParisian_1_0_Triangles",
        (1, 0, "SourceFaces") => "Types_DIYParisian_1_0_SourceFaces",
        (1, 1, "Origins") => "Types_DIYParisian_1_1_Origins",
        (1, 1, "Displacement") => "Types_DIYParisian_1_1_Displacement",
        (1, 1, "Frames") => "Types_DIYParisian_1_1_Frames",
        (1, 1, "ShearY") => "Types_DIYParisian_1_1_ShearY",
        (1, 1, "ShearZ") => "Types_DIYParisian_1_1_ShearZ",
        (1, 1, "SourceTriangles") => "Types_DIYParisian_1_1_SourceTriangles",
        (1, 1, "Weights") => "Types_DIYParisian_1_1_Weights",
        (1, 1, "Triangles") => "Types_DIYParisian_1_1_Triangles",
        (1, 1, "SourceFaces") => "Types_DIYParisian_1_1_SourceFaces",
        (1, 2, "Origins") => "Types_DIYParisian_1_2_Origins",
        (1, 2, "Displacement") => "Types_DIYParisian_1_2_Displacement",
        (1, 2, "Frames") => "Types_DIYParisian_1_2_Frames",
        (1, 2, "ShearY") => "Types_DIYParisian_1_2_ShearY",
        (1, 2, "ShearZ") => "Types_DIYParisian_1_2_ShearZ",
        (1, 2, "SourceTriangles") => "Types_DIYParisian_1_2_SourceTriangles",
        (1, 2, "Weights") => "Types_DIYParisian_1_2_Weights",
        (1, 2, "Triangles") => "Types_DIYParisian_1_2_Triangles",
        (1, 2, "SourceFaces") => "Types_DIYParisian_1_2_SourceFaces",
        (2, 0, "Origins") => "Types_DIYParisian_2_0_Origins",
        (2, 0, "Displacement") => "Types_DIYParisian_2_0_Displacement",
        (2, 0, "Frames") => "Types_DIYParisian_2_0_Frames",
        (2, 0, "ShearY") => "Types_DIYParisian_2_0_ShearY",
        (2, 0, "ShearZ") => "Types_DIYParisian_2_0_ShearZ",
        (2, 0, "SourceTriangles") => "Types_DIYParisian_2_0_SourceTriangles",
        (2, 0, "Weights") => "Types_DIYParisian_2_0_Weights",
        (2, 0, "Triangles") => "Types_DIYParisian_2_0_Triangles",
        (2, 0, "SourceFaces") => "Types_DIYParisian_2_0_SourceFaces",
        (2, 1, "Origins") => "Types_DIYParisian_2_1_Origins",
        (2, 1, "Displacement") => "Types_DIYParisian_2_1_Displacement",
        (2, 1, "Frames") => "Types_DIYParisian_2_1_Frames",
        (2, 1, "ShearY") => "Types_DIYParisian_2_1_ShearY",
        (2, 1, "ShearZ") => "Types_DIYParisian_2_1_ShearZ",
        (2, 1, "SourceTriangles") => "Types_DIYParisian_2_1_SourceTriangles",
        (2, 1, "Weights") => "Types_DIYParisian_2_1_Weights",
        (2, 1, "Triangles") => "Types_DIYParisian_2_1_Triangles",
        (2, 1, "SourceFaces") => "Types_DIYParisian_2_1_SourceFaces",
        (2, 2, "Origins") => "Types_DIYParisian_2_2_Origins",
        (2, 2, "Displacement") => "Types_DIYParisian_2_2_Displacement",
        (2, 2, "Frames") => "Types_DIYParisian_2_2_Frames",
        (2, 2, "ShearY") => "Types_DIYParisian_2_2_ShearY",
        (2, 2, "ShearZ") => "Types_DIYParisian_2_2_ShearZ",
        (2, 2, "SourceTriangles") => "Types_DIYParisian_2_2_SourceTriangles",
        (2, 2, "Weights") => "Types_DIYParisian_2_2_Weights",
        (2, 2, "Triangles") => "Types_DIYParisian_2_2_Triangles",
        (2, 2, "SourceFaces") => "Types_DIYParisian_2_2_SourceFaces",
    });
    internal static float3[] Origins(int lod, int part) => GenerationParameters.Get("DIYParisian.Origins." + lod + "." + part, () =>
    {
        var values = Data(lod, part, "Origins").F32;
        var result = new float3[values.Length / Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[23]];
        for (var i = Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[24]; i < result.Length; i++)
            result[i] = new float3(values[i * Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[25]], values[i * Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[26] + Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[27]], values[i * Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[28] + Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs.Values.I32[29]]);
        return result;
    });
}

// Embedded numerical arrays: Types_DIYParisian_DIYParisianBridgeGenerator_cs
internal static class Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs
{
    static Numeric_Types_DIYParisian_DIYParisianBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_DIYParisian_DIYParisianBridgeGenerator_cs");
}

