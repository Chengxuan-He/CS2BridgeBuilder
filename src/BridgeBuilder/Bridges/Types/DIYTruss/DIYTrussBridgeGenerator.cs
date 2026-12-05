using System;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class DIYTrussBridgeGenerator : BridgeGeneratorBase
{
    internal DIYTrussBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "DIYTruss";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        var parameters = DIYTrussConstruction.Parameters.F32;
        var delta = (targetWidth - DIYTrussConstruction.RoadWidth) / Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[0];
        var parts = new RenderPrefab[5][];
        var steelSurfaces = new Colossal.IO.AssetDatabase.SurfaceAsset[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[1]][];
        for (var part = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[2]; part < parts.Length; part++)
        {
            var renders = parts[part] = new RenderPrefab[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[3]];
            var isSteel = part == 0;
            var sourceName = isSteel ? "VancouverTrussBridge" : "VancouverTrussBridgePillar";
            var frame = Matrix4x4.identity;
            if (isSteel)
            {
                frame.m00 = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[1];
                frame.m02 = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[2];
                frame.m20 = -Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[3];
                frame.m22 = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[4];
            }
            else
            {
                frame.m00 = -Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[5];
                frame.m22 = -Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[6];
            }

            for (var lod = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[11]; lod < renders.Length; lod++)
            {
                var source = factory.ResolveOriginal<RenderPrefab>(sourceName + (lod == Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[12] ? "" : "_LOD" + lod) + " Mesh");
                var name = target.name + " DIYTruss-" + part + "-LOD" + lod;
                // The source's steel palette is not white. Preserve its complete RGBA protocol
                // on the network renderer; the rigid portals retain their original object materials.
                var materials = isSteel ? (steelSurfaces[lod] ??= await factory.CreateRecordedNetworkSurfacesAsync(source, name, new[] { new Color(parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[13]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[14]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[15]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[16]]), new Color(parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[17]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[18]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[19]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[20]]), new Color(parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[21]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[22]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[23]], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[24]]) })) : null;
                if (isSteel)
                {
                    // Restore the full authored span, including both former terminal domains.
                    // Original corner/source-vertex maps preserve every source face and channel.
                    renders[lod] = await factory.CreateRecordedRenderAsync(source, name, delta,
                        new[] { DIYTrussConstruction.Data(part, lod, "Displacement").F32 },
                        new[] { DIYTrussConstruction.Data(part, lod, "Frames").F32 },
                        recordedOrigins: new[] { DIYTrussConstruction.Origins(part, lod) }, sourceFrame: frame,
                        sourceVertexIndices: new[] { DIYTrussConstruction.Data(part, lod, "Vertices").I32 },
                        recordedCornerIndices: new[] { DIYTrussConstruction.Data(part, lod, "Corners").I32 },
                        renderType: lod == 0 ? typeof(NetPiecePrefab) : typeof(RenderPrefab), receivingSurfaces: materials);
                }
                else
                {
                    renders[lod] = await factory.CreateRecordedRenderAsync(source, name, delta, new[] { DIYTrussConstruction.Data(part, lod, "Displacement").F32 }, new[] { DIYTrussConstruction.Data(part, lod, "Frames").F32 }, xShearYCoefficients: new[] { DIYTrussConstruction.Data(part, lod, "ShearY").F32 }, xShearZCoefficients: new[] { DIYTrussConstruction.Data(part, lod, "ShearZ").F32 }, recordedOrigins: new[] { DIYTrussConstruction.Origins(part, lod) }, sourceFrame: frame, sourceVertexIndices: new[] { DIYTrussConstruction.Data(part, lod, "Vertices").I32 }, explicitTriangleIndices: new[] { DIYTrussConstruction.Data(part, lod, "Corners").I32 }, sourceFaceIndices: new[] { DIYTrussConstruction.Data(part, lod, "Faces").I32 }, renderType: typeof(RenderPrefab));
                }
            }

            var original = factory.ResolveOriginal<RenderPrefab>(sourceName + " Mesh").GetComponent<LodProperties>();
            var levels = renders[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[26]].AddComponent<LodProperties>();
            levels.m_Bias = original.m_Bias;
            levels.m_ShadowBias = original.m_ShadowBias;
            levels.m_LodMeshes = new[]
            {
                renders[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[27]],
                renders[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[28]]
            };
        }

        var piece = (NetPiecePrefab)parts[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[29]][Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[30]];
        piece.m_Layer = NetPieceLayer.Top;
        piece.m_Width = targetWidth + parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[33]] - DIYTrussConstruction.RoadWidth;
        piece.m_Length = DIYTrussConstruction.Length;
        piece.m_NodeOffset = 0f;
        piece.m_HeightRange = new Bounds1(Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[11], parameters[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[35]]);
        piece.AddComponent<NetPieceTiling>().m_DisableTextureTiling = true;

        var portals = new StaticObjectPrefab[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[36]];
        for (var part = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[37]; part <= Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[38]; part++)
        {
            var portal = ScriptableObject.CreateInstance<StaticObjectPrefab>();
            portal.name = target.name + " DIYTrussPortal-" + part;
            var origin = PortalCollisionOrigin(part, delta);
            portal.m_Meshes = new[]
            {
                new ObjectMeshInfo
                {
                    m_Mesh = parts[part][Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[39]],
                    m_Position = -origin,
                    m_Rotation = quaternion.identity
                }
            };
            // EdgeEnds owns placement. None retains native base collision, submersion
            // and optional-attachment semantics without vertical pillar repositioning.
            portal.AddComponent<PillarObject>().m_Type = PillarType.None;
            if (part == 1 || part == 2)
            {
                // Keep an outer solid collision box while clearing the native road's
                // measured curb/node envelope. Rendering retains the complete tower.
                var collision = portal.AddComponent<CollisionVolume>();
                collision.m_Circular = false;
                collision.m_Size = new float3(4.6696875f, 28.0610352f, 9.12010956f);
            }
            portal.AddComponent<UnderwaterObject>().m_AllowDryland = true;
            var terrain = portal.AddComponent<BuildingTerraformOverride>();
            var terraform = DIYTrussConstruction.Terrain.F32;
            terrain.m_LevelMinOffset = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[42]]);
            terrain.m_LevelMaxOffset = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[43]]);
            terrain.m_LevelFrontLeft = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[44]]);
            terrain.m_LevelFrontRight = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[45]]);
            terrain.m_LevelBackLeft = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[46]]);
            terrain.m_LevelBackRight = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[47]]);
            terrain.m_SmoothMinOffset = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[48]]);
            terrain.m_SmoothMaxOffset = new float2(terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[49]]);
            terrain.m_HeightOffset = terraform[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[50]];
            terrain.m_AdditionalSmoothAreas = null;
            terrain.m_DontRaise = true;
            terrain.m_DontLower = true;
            portals[part - Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[51]] = portal;
        }

        var section = ScriptableObject.CreateInstance<NetSectionPrefab>();
        section.name = target.name + " DIYTrussSection";
        section.m_SubSections = Array.Empty<NetSubSectionInfo>();
        section.m_Pieces = new[]
        {
            new NetPieceInfo
            {
                m_Piece = piece,
                m_RequireAll = new[] { NetPieceRequirements.Edge },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = Array.Empty<NetPieceRequirements>()
            }
        };
        // Persist a native style identity owned by this generated bridge. The approach
        // keeps its selected-road style, allowing native mixed-node StyleBreak rules.
        var style = ScriptableObject.CreateInstance<GroupPrefab>();
        style.name = target.name + " DIYTrussStyle";
        target.m_StyleType = style;
        factory.AdoptMovableSections(portals.Cast<PrefabBase>().Append(section).Append(style).ToArray());
        target.AddOrGetComponent<OverheadNetSections>().m_Sections = new[]
        {
            new NetSectionInfo
            {
                m_Section = section,
                m_Median = true,
                m_RequireAll = new[] { NetPieceRequirements.Elevated },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = Array.Empty<NetPieceRequirements>()
            }
        };
        var objects = target.AddOrGetComponent<NetSubObjects>();
        // Attach each complete portal to both ends of its own main span. A mixed
        // node choosing the approach prefab must not remove the main bridge tower.
        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(item => item?.m_Object == null || !item.m_Object.Has<PillarObject>()).Concat(portals.Select((portal, index) => PortalPlacement(portal, PortalCollisionOrigin(index + 1, delta)))).ToArray();
        target.m_AggregateType = factory.ResolveOriginal<AggregateNetPrefab>("Bridge");
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.m_SegmentLength = DIYTrussConstruction.Length;
        bridge.m_Hanging = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[13];
        bridge.m_CanCurve = false;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
    }

    // Recorded tower sides: x=8.9501953125..14.22998046875 before widening.
    // Reserve the measured 0.60009765625 m road envelope plus 0.01 m clearance.
    private static float3 PortalCollisionOrigin(int part, float delta) => part switch
    {
        1 => new float3(11.89513671875f + delta, -18.8139648f, -0.00020980835f),
        2 => new float3(-11.89513671875f - delta, -18.8139648f, -0.00020980835f),
        _ => float3.zero
    };

    private static NetSubObjectInfo PortalPlacement(StaticObjectPrefab portal, float3 origin) => new()
    {
        m_Object = portal,
        m_Position = math.rotate(new quaternion(Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[14], Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[15], Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[16], Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[17]), origin),
        m_Rotation = new quaternion(Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[14], Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[15], Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[16], Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.F32[17]),
        m_Placement = NetObjectPlacement.EdgeEndsOrNode,
        m_RequireElevated = true
    };
}

internal static class DIYTrussConstruction
{
    internal const string NativeName = "VancouverTrussBridgeComplete";
    internal const string ResourceAnchorName = "VancouverTrussBridge Mesh";
    internal const string Icon = "coui://bridgebuilderui/BridgeDIYTruss.svg";
    internal static HardcodedNumbers Terrain => HardcodedNumbers.Load("Types_DIYTruss_Terrain");
    internal static HardcodedNumbers Parameters => HardcodedNumbers.Load("Types_DIYTruss_Parameters");
    internal static float RoadWidth => Parameters.F32[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[65]];
    internal static float StructureWidth => Parameters.F32[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[66]];
    internal static float Length => Parameters.F32[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[67]];

    internal static HardcodedNumbers Data(int part, int lod, string kind)
    {
        var key = (part, lod, kind) switch
        {
            (0, 0, "Origins") => "Types_DIYTruss_0_0_Origins",
            (0, 0, "Displacement") => "Types_DIYTruss_0_0_Displacement",
            (0, 0, "Frames") => "Types_DIYTruss_0_0_Frames",
            (0, 0, "Vertices") => "Types_DIYTruss_0_0_Vertices",
            (0, 0, "Corners") => "Types_DIYTruss_0_0_Corners",
            (0, 1, "Origins") => "Types_DIYTruss_0_1_Origins",
            (0, 1, "Displacement") => "Types_DIYTruss_0_1_Displacement",
            (0, 1, "Frames") => "Types_DIYTruss_0_1_Frames",
            (0, 1, "Vertices") => "Types_DIYTruss_0_1_Vertices",
            (0, 1, "Corners") => "Types_DIYTruss_0_1_Corners",
            (0, 2, "Origins") => "Types_DIYTruss_0_2_Origins",
            (0, 2, "Displacement") => "Types_DIYTruss_0_2_Displacement",
            (0, 2, "Frames") => "Types_DIYTruss_0_2_Frames",
            (0, 2, "Vertices") => "Types_DIYTruss_0_2_Vertices",
            (0, 2, "Corners") => "Types_DIYTruss_0_2_Corners",
            (1, 0, "Origins") => "Types_DIYTruss_1_0_Origins",
            (1, 0, "Displacement") => "Types_DIYTruss_1_0_Displacement",
            (1, 0, "Frames") => "Types_DIYTruss_1_0_Frames",
            (1, 0, "Vertices") => "Types_DIYTruss_1_0_Vertices",
            (1, 0, "Corners") => "Types_DIYTruss_1_0_Corners",
            (1, 0, "ShearY") => "Types_DIYTruss_1_0_ShearY",
            (1, 0, "ShearZ") => "Types_DIYTruss_1_0_ShearZ",
            (1, 0, "Faces") => "Types_DIYTruss_1_0_Faces",
            (1, 1, "Origins") => "Types_DIYTruss_1_1_Origins",
            (1, 1, "Displacement") => "Types_DIYTruss_1_1_Displacement",
            (1, 1, "Frames") => "Types_DIYTruss_1_1_Frames",
            (1, 1, "Vertices") => "Types_DIYTruss_1_1_Vertices",
            (1, 1, "Corners") => "Types_DIYTruss_1_1_Corners",
            (1, 1, "ShearY") => "Types_DIYTruss_1_1_ShearY",
            (1, 1, "ShearZ") => "Types_DIYTruss_1_1_ShearZ",
            (1, 1, "Faces") => "Types_DIYTruss_1_1_Faces",
            (1, 2, "Origins") => "Types_DIYTruss_1_2_Origins",
            (1, 2, "Displacement") => "Types_DIYTruss_1_2_Displacement",
            (1, 2, "Frames") => "Types_DIYTruss_1_2_Frames",
            (1, 2, "Vertices") => "Types_DIYTruss_1_2_Vertices",
            (1, 2, "Corners") => "Types_DIYTruss_1_2_Corners",
            (1, 2, "ShearY") => "Types_DIYTruss_1_2_ShearY",
            (1, 2, "ShearZ") => "Types_DIYTruss_1_2_ShearZ",
            (1, 2, "Faces") => "Types_DIYTruss_1_2_Faces",
            (2, 0, "Origins") => "Types_DIYTruss_2_0_Origins",
            (2, 0, "Displacement") => "Types_DIYTruss_2_0_Displacement",
            (2, 0, "Frames") => "Types_DIYTruss_2_0_Frames",
            (2, 0, "Vertices") => "Types_DIYTruss_2_0_Vertices",
            (2, 0, "Corners") => "Types_DIYTruss_2_0_Corners",
            (2, 0, "ShearY") => "Types_DIYTruss_2_0_ShearY",
            (2, 0, "ShearZ") => "Types_DIYTruss_2_0_ShearZ",
            (2, 0, "Faces") => "Types_DIYTruss_2_0_Faces",
            (2, 1, "Origins") => "Types_DIYTruss_2_1_Origins",
            (2, 1, "Displacement") => "Types_DIYTruss_2_1_Displacement",
            (2, 1, "Frames") => "Types_DIYTruss_2_1_Frames",
            (2, 1, "Vertices") => "Types_DIYTruss_2_1_Vertices",
            (2, 1, "Corners") => "Types_DIYTruss_2_1_Corners",
            (2, 1, "ShearY") => "Types_DIYTruss_2_1_ShearY",
            (2, 1, "ShearZ") => "Types_DIYTruss_2_1_ShearZ",
            (2, 1, "Faces") => "Types_DIYTruss_2_1_Faces",
            (2, 2, "Origins") => "Types_DIYTruss_2_2_Origins",
            (2, 2, "Displacement") => "Types_DIYTruss_2_2_Displacement",
            (2, 2, "Frames") => "Types_DIYTruss_2_2_Frames",
            (2, 2, "Vertices") => "Types_DIYTruss_2_2_Vertices",
            (2, 2, "Corners") => "Types_DIYTruss_2_2_Corners",
            (2, 2, "ShearY") => "Types_DIYTruss_2_2_ShearY",
            (2, 2, "ShearZ") => "Types_DIYTruss_2_2_ShearZ",
            (2, 2, "Faces") => "Types_DIYTruss_2_2_Faces",
            (3, 0, "Origins") => "Types_DIYTruss_3_0_Origins",
            (3, 0, "Displacement") => "Types_DIYTruss_3_0_Displacement",
            (3, 0, "Frames") => "Types_DIYTruss_3_0_Frames",
            (3, 0, "Vertices") => "Types_DIYTruss_3_0_Vertices",
            (3, 0, "Corners") => "Types_DIYTruss_3_0_Corners",
            (3, 0, "ShearY") => "Types_DIYTruss_3_0_ShearY",
            (3, 0, "ShearZ") => "Types_DIYTruss_3_0_ShearZ",
            (3, 0, "Faces") => "Types_DIYTruss_3_0_Faces",
            (3, 1, "Origins") => "Types_DIYTruss_3_1_Origins",
            (3, 1, "Displacement") => "Types_DIYTruss_3_1_Displacement",
            (3, 1, "Frames") => "Types_DIYTruss_3_1_Frames",
            (3, 1, "Vertices") => "Types_DIYTruss_3_1_Vertices",
            (3, 1, "Corners") => "Types_DIYTruss_3_1_Corners",
            (3, 1, "ShearY") => "Types_DIYTruss_3_1_ShearY",
            (3, 1, "ShearZ") => "Types_DIYTruss_3_1_ShearZ",
            (3, 1, "Faces") => "Types_DIYTruss_3_1_Faces",
            (3, 2, "Origins") => "Types_DIYTruss_3_2_Origins",
            (3, 2, "Displacement") => "Types_DIYTruss_3_2_Displacement",
            (3, 2, "Frames") => "Types_DIYTruss_3_2_Frames",
            (3, 2, "Vertices") => "Types_DIYTruss_3_2_Vertices",
            (3, 2, "Corners") => "Types_DIYTruss_3_2_Corners",
            (3, 2, "ShearY") => "Types_DIYTruss_3_2_ShearY",
            (3, 2, "ShearZ") => "Types_DIYTruss_3_2_ShearZ",
            (3, 2, "Faces") => "Types_DIYTruss_3_2_Faces",
            (4, 0, "Origins") => "Types_DIYTruss_4_0_Origins",
            (4, 0, "Displacement") => "Types_DIYTruss_4_0_Displacement",
            (4, 0, "Frames") => "Types_DIYTruss_4_0_Frames",
            (4, 0, "Vertices") => "Types_DIYTruss_4_0_Vertices",
            (4, 0, "Corners") => "Types_DIYTruss_4_0_Corners",
            (4, 0, "ShearY") => "Types_DIYTruss_4_0_ShearY",
            (4, 0, "ShearZ") => "Types_DIYTruss_4_0_ShearZ",
            (4, 0, "Faces") => "Types_DIYTruss_4_0_Faces",
            (4, 1, "Origins") => "Types_DIYTruss_4_1_Origins",
            (4, 1, "Displacement") => "Types_DIYTruss_4_1_Displacement",
            (4, 1, "Frames") => "Types_DIYTruss_4_1_Frames",
            (4, 1, "Vertices") => "Types_DIYTruss_4_1_Vertices",
            (4, 1, "Corners") => "Types_DIYTruss_4_1_Corners",
            (4, 1, "ShearY") => "Types_DIYTruss_4_1_ShearY",
            (4, 1, "ShearZ") => "Types_DIYTruss_4_1_ShearZ",
            (4, 1, "Faces") => "Types_DIYTruss_4_1_Faces",
            (4, 2, "Origins") => "Types_DIYTruss_4_2_Origins",
            (4, 2, "Displacement") => "Types_DIYTruss_4_2_Displacement",
            (4, 2, "Frames") => "Types_DIYTruss_4_2_Frames",
            (4, 2, "Vertices") => "Types_DIYTruss_4_2_Vertices",
            (4, 2, "Corners") => "Types_DIYTruss_4_2_Corners",
            (4, 2, "ShearY") => "Types_DIYTruss_4_2_ShearY",
            (4, 2, "ShearZ") => "Types_DIYTruss_4_2_ShearZ",
            (4, 2, "Faces") => "Types_DIYTruss_4_2_Faces",
        };
        return HardcodedNumbers.Load(key);
    }

    internal static float3[] Origins(int part, int lod) => GenerationParameters.Get("DIYTruss.Origins." + part + "." + lod, () =>
    {
        var values = Data(part, lod, "Origins").F32;
        var result = new float3[values.Length / Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[68]];
        for (var i = Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[69]; i < result.Length; i++)
            result[i] = new float3(values[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[70] * i], values[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[71] * i + Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[72]], values[Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[73] * i + Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs.Values.I32[74]]);
        return result;
    });
}

// Embedded numerical arrays: Types_DIYTruss_DIYTrussBridgeGenerator_cs
internal static class Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs
{
    static Numeric_Types_DIYTruss_DIYTrussBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_DIYTruss_DIYTrussBridgeGenerator_cs");
}
