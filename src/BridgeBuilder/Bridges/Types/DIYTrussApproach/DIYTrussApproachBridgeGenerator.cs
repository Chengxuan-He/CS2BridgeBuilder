using System;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class DIYTrussApproachBridgeGenerator : BridgeGeneratorBase
{
    internal DIYTrussApproachBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "DIYTrussApproach";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        var p = DIYTrussApproachConstruction.Parameters.F32;
        // The recorded steel top is its bearing plane, not the road's running
        // surface. Place the whole assembly under the captured elevated road.
        var bearingHeight = BridgeRoadGeneration.Find(target)!.LowerHeight;
        var delta = (targetWidth - DIYTrussApproachConstruction.RoadWidth) / Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.F32[0];
        var parts = new RenderPrefab[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[0]][];
        var palette = new[]
        {
            new Color(p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[1]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[2]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[3]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[4]]),
            new Color(p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[5]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[6]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[7]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[8]]),
            new Color(p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[9]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[10]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[11]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[12]])
        };
        for (var part = Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[13]; part < parts.Length; part++)
        {
            var family = part == Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[14] ? "TrussBridgeLower" : "TrussBridgePier";
            var renders = parts[part] = new RenderPrefab[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[15]];
            for (var lod = Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[16]; lod < renders.Length; lod++)
            {
                var source = factory.ResolveOriginal<RenderPrefab>(family + (lod == Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[17] ? "" : "_LOD" + lod) + " Mesh");
                var name = target.name + " DIYTrussApproach-" + part + "-LOD" + lod;
                var surfaces = part == Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[18] ? await factory.CreateRecordedNetworkSurfacesAsync(source, name, palette) : null;
                renders[lod] = await factory.CreateRecordedRenderAsync(source, name, delta, new[] { DIYTrussApproachConstruction.Data(part, lod, "Displacement").F32 }, new[] { DIYTrussApproachConstruction.Data(part, lod, "Frames").F32 }, xShearYCoefficients: new[] { DIYTrussApproachConstruction.Data(part, lod, "ShearY").F32 }, xShearZCoefficients: new[] { DIYTrussApproachConstruction.Data(part, lod, "ShearZ").F32 }, recordedOrigins: new[] { DIYTrussApproachConstruction.Origins(part, lod) }, sourceVertexIndices: new[] { DIYTrussApproachConstruction.Data(part, lod, "Vertices").I32 }, recordedCornerIndices: new[] { DIYTrussApproachConstruction.Data(part, lod, "Corners").I32 }, renderType: part == Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[19] && lod == Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[20] ? typeof(NetPiecePrefab) : typeof(RenderPrefab), receivingSurfaces: surfaces);
                if (part == Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[31])
                    ArchedTrussPier.ConfigureBearingColors(renders[lod], palette);
            }

            var original = factory.ResolveOriginal<RenderPrefab>(family + " Mesh").GetComponent<LodProperties>();
            var levels = renders[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[21]].AddComponent<LodProperties>();
            levels.m_Bias = original.m_Bias;
            levels.m_ShadowBias = original.m_ShadowBias;
            levels.m_LodMeshes = new[]
            {
                renders[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[22]],
                renders[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[23]]
            };
        }

        var piece = (NetPiecePrefab)parts[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[24]][Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[25]];
        piece.m_Layer = NetPieceLayer.Bottom;
        piece.m_Width = targetWidth + p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[26]] - p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[27]];
        piece.m_Length = p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[28]];
        piece.m_NodeOffset = Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.F32[1];
        piece.m_HeightRange = new Bounds1(p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[29]], p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[30]]);
        piece.AddComponent<NetPieceTiling>().m_DisableTextureTiling = true;
        var pier = ScriptableObject.CreateInstance<StaticObjectPrefab>();
        pier.name = target.name + " DIYTrussApproachPier";
        pier.m_Meshes = new[]
        {
            new ObjectMeshInfo
            {
                m_Mesh = parts[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[31]][Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[32]],
                m_Rotation = quaternion.identity
            }
        };
        // The measured bearing pads meet the original lower truss underside. Keep the
        // complete columns upright and road-relative, independent of terrain height.
        pier.AddComponent<PillarObject>().m_Type = PillarType.None;
        pier.AddComponent<UnderwaterObject>().m_AllowDryland = true;
        var terrain = pier.AddComponent<BuildingTerraformOverride>();
        var t = DIYTrussApproachConstruction.Terrain.F32;
        terrain.m_LevelMinOffset = new float2(t[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[33]]);
        terrain.m_LevelMaxOffset = new float2(t[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[34]]);
        terrain.m_LevelFrontLeft = terrain.m_LevelFrontRight = terrain.m_LevelBackLeft = terrain.m_LevelBackRight = new float2(t[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[35]]);
        terrain.m_SmoothMinOffset = terrain.m_SmoothMaxOffset = new float2(t[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[36]]);
        terrain.m_HeightOffset = t[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[37]];
        terrain.m_AdditionalSmoothAreas = null;
        terrain.m_DontRaise = terrain.m_DontLower = true;
        // An object-only node piece lets the native composition exclude the
        // approach support at a main-bridge style boundary. Its own median
        // section supplies OnMedian; no traffic-divider behavior is needed.
        var supportPiece = ScriptableObject.CreateInstance<NetPiecePrefab>();
        supportPiece.name = target.name + " DIYTrussApproachSupportPiece";
        supportPiece.m_Layer = NetPieceLayer.Bottom;
        supportPiece.m_Width = 0f;
        supportPiece.m_Length = 0f;
        supportPiece.m_HeightRange = new Bounds1(0f, 0f);
        supportPiece.m_NodeOffset = 0f;
        supportPiece.AddComponent<NetPieceObjects>().m_PieceObjects = new[]
        {
            new NetPieceObjectInfo
            {
                m_Object = pier,
                // Only the object applies bearingHeight. Native node
                // objects use twice the half-node curve length: 0.5 reaches its
                // endpoint (middle.d), whereas zero selects the span-side cut.
                m_Position = new float3(0f, bearingHeight, 0f),
                m_Rotation = quaternion.identity,
                m_CurveOffsetRange = new float2(0.5f),
                // Keep the columns upright and aligned with the span-side
                // tangent, not the turning tangent at the rounded node end.
                m_UseCurveRotation = float2.zero,
                m_RequireAll = new[] { NetPieceRequirements.Node, NetPieceRequirements.Elevated },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = new[] { NetPieceRequirements.StyleBreak }
            }
        };
        var section = ScriptableObject.CreateInstance<NetSectionPrefab>();
        section.name = target.name + " DIYTrussApproachSection";
        section.m_SubSections = Array.Empty<NetSubSectionInfo>();
        section.m_Pieces = new[]
        {
            new NetPieceInfo
            {
                m_Piece = piece,
                m_RequireAll = new[]
                {
                    NetPieceRequirements.Edge
                },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = Array.Empty<NetPieceRequirements>()
            }
        };
        var supportSection = ScriptableObject.CreateInstance<NetSectionPrefab>();
        supportSection.name = target.name + " DIYTrussApproachSupportSection";
        supportSection.m_SubSections = Array.Empty<NetSubSectionInfo>();
        supportSection.m_Pieces = new[]
        {
            new NetPieceInfo
            {
                m_Piece = supportPiece,
                m_RequireAll = new[] { NetPieceRequirements.Node, NetPieceRequirements.Elevated },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = new[] { NetPieceRequirements.StyleBreak }
            }
        };
        factory.AdoptMovableSections(new PrefabBase[] { pier, supportPiece, section, supportSection });
        target.AddOrGetComponent<OverheadNetSections>().m_Sections = new[]
        {
            new NetSectionInfo
            {
                m_Section = section,
                m_Offset = new float3(0f, bearingHeight, 0f),
                m_Median = true,
                m_RequireAll = new[]
                {
                    NetPieceRequirements.Elevated
                },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = Array.Empty<NetPieceRequirements>()
            },
            new NetSectionInfo
            {
                m_Section = supportSection,
                m_Median = true,
                m_RequireAll = new[] { NetPieceRequirements.Node, NetPieceRequirements.Elevated },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = new[] { NetPieceRequirements.StyleBreak }
            }
        };
        var objects = target.AddOrGetComponent<NetSubObjects>();
        // Native Node subobjects cannot filter a neighboring style. Keep only
        // non-pillar attachments; the conditional piece now owns the support.
        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(item => item?.m_Object == null || !item.m_Object.Has<PillarObject>()).ToArray();
        target.m_AggregateType = factory.ResolveOriginal<AggregateNetPrefab>("Bridge");
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.m_SegmentLength = p[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[39]];
        bridge.m_Hanging = Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.F32[2];
        bridge.m_CanCurve = false;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
    }
}

internal static class DIYTrussApproachConstruction
{
    internal const string NativeName = "TrussBridgeLower";
    internal const string ResourceAnchorName = "TrussBridgeLower Mesh";
    internal const string Icon = "coui://bridgebuilderui/BridgeDIYTrussApproach.svg";
    internal static HardcodedNumbers Terrain => HardcodedNumbers.Load("Types_DIYTrussApproach_Terrain");
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_DIYTrussApproach_Parameters");
    internal static float RoadWidth => Parameters.F32[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[40]];
    internal static float StructureWidth => Parameters.F32[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[41]];
    internal static float Length => Parameters.F32[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[42]];

    internal static float3[] Origins(int part, int lod) => GenerationParameters.Get("DIYTrussApproach.Origins." + part + "." + lod, () =>
    {
        var data = Data(part, lod, "Origins").F32;
        var result = new float3[data.Length / Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[43]];
        for (var i = Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[44]; i < result.Length; i++)
            result[i] = new float3(data[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[45] * i], data[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[46] * i + Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[47]], data[Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[48] * i + Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs.Values.I32[49]]);
        return result;
    });
    internal static HardcodedNumbers Data(int part, int lod, string kind)
    {
        var key = (part, lod, kind) switch
        {
            (0, 0, "Origins") => "Types_DIYTrussApproach_0_0_Origins",
            (0, 0, "Displacement") => "Types_DIYTrussApproach_0_0_Displacement",
            (0, 0, "Frames") => "Types_DIYTrussApproach_0_0_Frames",
            (0, 0, "ShearY") => "Types_DIYTrussApproach_0_0_ShearY",
            (0, 0, "ShearZ") => "Types_DIYTrussApproach_0_0_ShearZ",
            (0, 0, "Vertices") => "Types_DIYTrussApproach_0_0_Vertices",
            (0, 0, "Corners") => "Types_DIYTrussApproach_0_0_Corners",
            (0, 1, "Origins") => "Types_DIYTrussApproach_0_1_Origins",
            (0, 1, "Displacement") => "Types_DIYTrussApproach_0_1_Displacement",
            (0, 1, "Frames") => "Types_DIYTrussApproach_0_1_Frames",
            (0, 1, "ShearY") => "Types_DIYTrussApproach_0_1_ShearY",
            (0, 1, "ShearZ") => "Types_DIYTrussApproach_0_1_ShearZ",
            (0, 1, "Vertices") => "Types_DIYTrussApproach_0_1_Vertices",
            (0, 1, "Corners") => "Types_DIYTrussApproach_0_1_Corners",
            (0, 2, "Origins") => "Types_DIYTrussApproach_0_2_Origins",
            (0, 2, "Displacement") => "Types_DIYTrussApproach_0_2_Displacement",
            (0, 2, "Frames") => "Types_DIYTrussApproach_0_2_Frames",
            (0, 2, "ShearY") => "Types_DIYTrussApproach_0_2_ShearY",
            (0, 2, "ShearZ") => "Types_DIYTrussApproach_0_2_ShearZ",
            (0, 2, "Vertices") => "Types_DIYTrussApproach_0_2_Vertices",
            (0, 2, "Corners") => "Types_DIYTrussApproach_0_2_Corners",
            (1, 0, "Origins") => "Types_DIYTrussApproach_1_0_Origins",
            (1, 0, "Displacement") => "Types_DIYTrussApproach_1_0_Displacement",
            (1, 0, "Frames") => "Types_DIYTrussApproach_1_0_Frames",
            (1, 0, "ShearY") => "Types_DIYTrussApproach_1_0_ShearY",
            (1, 0, "ShearZ") => "Types_DIYTrussApproach_1_0_ShearZ",
            (1, 0, "Vertices") => "Types_DIYTrussApproach_1_0_Vertices",
            (1, 0, "Corners") => "Types_DIYTrussApproach_1_0_Corners",
            (1, 1, "Origins") => "Types_DIYTrussApproach_1_1_Origins",
            (1, 1, "Displacement") => "Types_DIYTrussApproach_1_1_Displacement",
            (1, 1, "Frames") => "Types_DIYTrussApproach_1_1_Frames",
            (1, 1, "ShearY") => "Types_DIYTrussApproach_1_1_ShearY",
            (1, 1, "ShearZ") => "Types_DIYTrussApproach_1_1_ShearZ",
            (1, 1, "Vertices") => "Types_DIYTrussApproach_1_1_Vertices",
            (1, 1, "Corners") => "Types_DIYTrussApproach_1_1_Corners",
            (1, 2, "Origins") => "Types_DIYTrussApproach_1_2_Origins",
            (1, 2, "Displacement") => "Types_DIYTrussApproach_1_2_Displacement",
            (1, 2, "Frames") => "Types_DIYTrussApproach_1_2_Frames",
            (1, 2, "ShearY") => "Types_DIYTrussApproach_1_2_ShearY",
            (1, 2, "ShearZ") => "Types_DIYTrussApproach_1_2_ShearZ",
            (1, 2, "Vertices") => "Types_DIYTrussApproach_1_2_Vertices",
            (1, 2, "Corners") => "Types_DIYTrussApproach_1_2_Corners",
        };
        return HardcodedNumbers.Load(key);
    }
}

// Embedded numerical arrays: Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs
internal static class Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs
{
    static Numeric_Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_DIYTrussApproach_DIYTrussApproachBridgeGenerator_cs");
}
