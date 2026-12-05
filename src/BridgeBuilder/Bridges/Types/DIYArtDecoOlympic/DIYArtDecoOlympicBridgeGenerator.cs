using System;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class DIYArtDecoOlympicBridgeGenerator : BridgeGeneratorBase
{
    internal DIYArtDecoOlympicBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "DIYArtDecoOlympic";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        // The offline construction datum places the structure above this native
        // road envelope; the road and its endpoint connections remain unchanged.
        var bearingHeight = BridgeRoadGeneration.Find(target)!.LowerHeight;
        var half = (targetWidth - DIYArtDecoOlympicConstruction.RoadWidth) / Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[0];
        var arch = await DIYArtDecoOlympicConstruction.CreatePartAsync(factory, target.name, half, Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.I32[0]);
        var piece = (NetPiecePrefab)arch[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.I32[1]];
        piece.m_Layer = NetPieceLayer.Bottom;
        piece.m_Width = targetWidth + DIYArtDecoOlympicConstruction.StructureWidth - DIYArtDecoOlympicConstruction.RoadWidth;
        piece.m_Length = DIYArtDecoOlympicConstruction.Length;
        piece.m_NodeOffset = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[1];
        // Authored network judgment range starts at the road-bottom datum;
        // the submerged arch retains its full indexed render bounds. This also
        // narrows native network collision/clearance and LOD envelopes.
        piece.m_HeightRange = new Bounds1(0f, Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[2]);
        piece.AddComponent<NetPieceTiling>().m_DisableTextureTiling = true;
        // One shared solid combines the measured inward halves of both original
        // ends. Each LOD retains its own authored arch-contact surfaces.
        var placements = new NetSubObjectInfo[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.I32[4]];
        for (var part = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.I32[5]; part <= placements.Length; part++)
        {
            var renders = await DIYArtDecoOlympicConstruction.CreatePartAsync(factory, target.name, half, part);
            var support = ScriptableObject.CreateInstance<StaticObjectPrefab>();
            support.name = target.name + " OlympicSupport-" + part;
            DIYArtDecoOlympicConstruction.AddTerrainRules(support);
            support.AddComponent<UnderwaterObject>().m_AllowDryland = true;
            support.AddComponent<PillarObject>().m_Type = PillarType.None;
            if (part == Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.I32[6])
            {
                var node = support.AddComponent<NetObject>();
                node.m_SetCompositionState = new[]
                {
                    NetPieceRequirements.FixedNodeSize
                };
                node.m_NodeOffset = DIYArtDecoOlympicConstruction.NodeHalfLength;
                node.m_Attached = false;
            }

            support.m_Meshes = new[]
            {
                new ObjectMeshInfo
                {
                    m_Mesh = renders[Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.I32[7]],
                    m_Rotation = quaternion.identity
                }
            };
            factory.AdoptMovableSections(new PrefabBase[] { support });
            placements[part - Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.I32[8]] = new NetSubObjectInfo
            {
                m_Object = support,
                m_Position = new float3(Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[3], bearingHeight, Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[4]),
                m_Rotation = new quaternion(Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[5], Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[6], Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[7], Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[8]),
                m_Placement = NetObjectPlacement.Node,
                m_RequireElevated = true
            };
        }

        var section = ScriptableObject.CreateInstance<NetSectionPrefab>();
        section.name = target.name + " OlympicArch";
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
        factory.AdoptMovableSections(new PrefabBase[] { section });
        target.AddOrGetComponent<OverheadNetSections>().m_Sections = new[]
        {
            new NetSectionInfo
            {
                m_Section = section,
                m_Offset = new float3(Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[9], bearingHeight, Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[10]),
                m_Median = true,
                m_RequireAll = new[]
                {
                    NetPieceRequirements.Elevated
                },
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = Array.Empty<NetPieceRequirements>()
            }
        };
        var objects = target.AddOrGetComponent<NetSubObjects>();
        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(item => item?.m_Object == null || !item.m_Object.Has<PillarObject>()).Concat(placements).ToArray();
        target.m_AggregateType = factory.ResolveOriginal<AggregateNetPrefab>("Bridge");
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.m_SegmentLength = DIYArtDecoOlympicConstruction.RepeatLength;
        bridge.m_Hanging = Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs.Values.F32[11];
        bridge.m_CanCurve = false;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        // A shared native node owns one pier rather than two edge endpoints.
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
    }
}

// Embedded numerical arrays: Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs
internal static class Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs
{
    static Numeric_Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_DIYArtDecoOlympic_DIYArtDecoOlympicBridgeGenerator_cs");
}
