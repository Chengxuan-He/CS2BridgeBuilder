// Generated from installed SwingBridge.cok revision 1. No original Prefab dependency.
using System;
using System.Linq;
using Game.Prefabs;
using Unity.Mathematics;

namespace BridgeBuilder.Bridges;
internal static class SwingBridgeNetworkData
{
    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_SwingBridge_Network");

    internal static void ApplyBridge(Bridge bridge)
    {
        bridge.m_SegmentLength = N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[0]];
        bridge.m_Hanging = N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[1]];
        bridge.m_ElevationOnWater = N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[2]];
        bridge.m_CanCurve = true;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = (BridgeWaterFlow)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[3]];
        bridge.m_BuildStyle = (BridgeBuildStyle)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[4]];
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
    }

    internal static NetSubObjectInfo PillarEnd(ObjectPrefab item) => new NetSubObjectInfo
    {
        m_Object = item,
        m_Position = new float3(N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[5]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[6]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[7]]),
        m_Rotation = new quaternion(N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[8]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[9]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[10]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[11]]),
        m_Placement = (NetObjectPlacement)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[12]],
        m_FixedIndex = N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[13]],
        m_Spacing = N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[14]],
        m_AnchorTop = false,
        m_AnchorCenter = false,
        m_RequireElevated = true,
        m_RequireOutsideConnection = false,
        m_RequireDeadEnd = false,
        m_RequireOrphan = false,
    };
    internal static NetSubObjectInfo PillarMiddle(ObjectPrefab item) => new NetSubObjectInfo
    {
        m_Object = item,
        m_Position = new float3(N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[15]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[16]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[17]]),
        m_Rotation = new quaternion(N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[18]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[19]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[20]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[21]]),
        m_Placement = (NetObjectPlacement)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[22]],
        m_FixedIndex = N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[23]],
        m_Spacing = N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[24]],
        m_AnchorTop = false,
        m_AnchorCenter = false,
        m_RequireElevated = true,
        m_RequireOutsideConnection = false,
        m_RequireDeadEnd = false,
        m_RequireOrphan = false,
    };
    internal static NetSubObjectInfo MechanismPlacement(ObjectPrefab item) => new NetSubObjectInfo
    {
        m_Object = item,
        m_Position = new float3(N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[25]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[26]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[27]]),
        m_Rotation = new quaternion(N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[28]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[29]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[30]], N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[31]]),
        m_Placement = (NetObjectPlacement)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[32]],
        m_FixedIndex = N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[33]],
        m_Spacing = N.F32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[34]],
        m_AnchorTop = false,
        m_AnchorCenter = false,
        m_RequireElevated = false,
        m_RequireOutsideConnection = false,
        m_RequireDeadEnd = false,
        m_RequireOrphan = false,
    };
    private static MovableSectionConversion.Branch[] SpanBranches() => new[]
    {
        new MovableSectionConversion.Branch(new NetPieceRequirements[] { }, new NetPieceRequirements[] { }, new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[35]] }, (NetPieceLayerMask)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[36]], false),
        new MovableSectionConversion.Branch(new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[37]], (NetPieceRequirements)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[38]] }, new NetPieceRequirements[] { }, new NetPieceRequirements[] { }, (NetPieceLayerMask)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[39]], false),
        new MovableSectionConversion.Branch(new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[40]] }, new NetPieceRequirements[] { }, new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[41]] }, (NetPieceLayerMask)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[42]], true),
    };
    private static MovableSectionConversion.Branch[] MedianBranches() => new[]
    {
        new MovableSectionConversion.Branch(new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[43]] }, new NetPieceRequirements[] { }, new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[44]] }, (NetPieceLayerMask)N.I32[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[45]], false),
    };
    internal static void Apply(NetGeometryPrefab target, TowerFactory factory, StaticObjectPrefab pillar, StaticObjectPrefab mechanism)
    {
        var rules = target.m_Sections.Select(item => item.m_Median && ((item.m_RequireAll ?? Array.Empty<NetPieceRequirements>()).Contains(NetPieceRequirements.Intersection) || (item.m_RequireAny?.Length == Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[46] && item.m_RequireAny[Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs.Values.I32[47]] == NetPieceRequirements.Intersection)) ? MedianBranches() : SpanBranches()).ToArray();
        if (!MovableSectionConversion.TryConvert(target.name, target.m_Sections, rules, out var sections, out var created, out _, out var error))
            throw new InvalidOperationException(error);
        factory.AdoptMovableSections(created);
        target.m_Sections = sections;
        var bridge = target.AddOrGetComponent<Bridge>();
        ApplyBridge(bridge);
        bridge.active = true;
        var objects = target.AddOrGetComponent<NetSubObjects>();
        objects.m_SubObjects = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(item => item == null || item.m_RequireOutsideConnection || !item.m_RequireElevated).Concat(new[] { PillarEnd(pillar), PillarMiddle(pillar), MechanismPlacement(mechanism) }).ToArray();
        objects.active = true;
    }
}

// Embedded numerical arrays: Types_SwingBridge_SwingBridgeNetworkData_g_cs
internal static class Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs
{
    static Numeric_Types_SwingBridge_SwingBridgeNetworkData_g_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_SwingBridge_SwingBridgeNetworkData_g_cs");
}
