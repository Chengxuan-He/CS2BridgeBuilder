using System;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class DIYArtDecoFourthStreetBridgeGenerator : BridgeGeneratorBase
{
    internal DIYArtDecoFourthStreetBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "DIYArtDecoFourthStreet";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        // Immutable construction origins define the structure-to-road datum.
        var bearingHeight = BridgeRoadGeneration.Find(target)!.LowerHeight;
        var half = (targetWidth - DIYArtDecoFourthStreetConstruction.RoadWidth) / Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[0];
        var deck = await DIYArtDecoFourthStreetConstruction.CreatePartAsync(factory, target.name, half, true, Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.I32[0]);
        var piece = (NetPiecePrefab)deck[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.I32[1]];
        piece.m_Layer = NetPieceLayer.Bottom;
        piece.m_Width = targetWidth + DIYArtDecoFourthStreetConstruction.StructureWidth - DIYArtDecoFourthStreetConstruction.RoadWidth;
        piece.m_Length = DIYArtDecoFourthStreetConstruction.Length;
        piece.m_NodeOffset = Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[1];
        piece.m_HeightRange = new Bounds1(-DIYArtDecoFourthStreetConstruction.Parameters.F32[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.I32[2]], Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[2]);
        piece.AddComponent<NetPieceTiling>().m_DisableTextureTiling = true;
        var placements = new NetSubObjectInfo[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.I32[3]];
        for (var part = Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.I32[4]; part < placements.Length; part++)
        {
            var renders = await DIYArtDecoFourthStreetConstruction.CreatePartAsync(factory, target.name, half, false, part);
            var support = ScriptableObject.CreateInstance<StaticObjectPrefab>();
            support.name = target.name + " FourthStreetPortal-" + part;
            DIYArtDecoFourthStreetConstruction.AddTerrainRules(support);
            support.AddComponent<UnderwaterObject>().m_AllowDryland = true;
            support.AddComponent<PillarObject>().m_Type = PillarType.None;
            if (part == Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.I32[5])
            {
                var node = support.AddComponent<NetObject>();
                node.m_SetCompositionState = new[]
                {
                    NetPieceRequirements.FixedNodeSize
                };
                node.m_NodeOffset = DIYArtDecoFourthStreetConstruction.NodeHalfLength;
                node.m_Attached = false;
            }

            support.m_Meshes = new[]
            {
                new ObjectMeshInfo
                {
                    m_Mesh = renders[Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.I32[6]],
                    m_Rotation = quaternion.identity
                }
            };
            factory.AdoptMovableSections(new PrefabBase[] { support });
            // The two original inward portal halves share their measured base
            // centre. Native reservation retains both original arch contacts.
            // Native nodes retain one common heading, including the terminal.
            placements[part] = new NetSubObjectInfo
            {
                m_Object = support,
                m_Position = new float3(Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[3], bearingHeight, Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[4]),
                m_Rotation = new quaternion(Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[5], Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[6], Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[7], Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[8]),
                m_Placement = NetObjectPlacement.Node,
                m_RequireElevated = true
            };
        }

        var section = ScriptableObject.CreateInstance<NetSectionPrefab>();
        section.name = target.name + " FourthStreetArches";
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
                m_Offset = new float3(Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[9], bearingHeight, Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[10]),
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
        bridge.m_SegmentLength = DIYArtDecoFourthStreetConstruction.RepeatLength;
        bridge.m_Hanging = Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs.Values.F32[11];
        bridge.m_CanCurve = false;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        // Native nodes own shared portals; ordinary bridge courses can repeat
        // the authored arch without a second endpoint object at each join.
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
    }
}

// Embedded numerical arrays: Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs
internal static class Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs
{
    static Numeric_Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_DIYArtDecoFourthStreet_DIYArtDecoFourthStreetBridgeGenerator_cs");
}
