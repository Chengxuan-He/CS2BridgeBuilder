// Generated from installed Clark Street mod 155250 revision 2.
using System;
using Game.Prefabs;
using Unity.Mathematics;

namespace BridgeBuilder.Bridges;
internal static class ClarkStreetNetworkData
{
    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_ClarkStreet_Network");

    internal static void ApplyBridge(Bridge target)
    {
        target.m_SegmentLength = N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[0]];
        target.m_Hanging = N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[1]];
        target.m_ElevationOnWater = N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[2]];
        target.m_CanCurve = false;
        target.m_AllowMinimalLength = false;
        target.m_WaterFlow = (BridgeWaterFlow)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[3]];
        target.m_BuildStyle = (BridgeBuildStyle)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[4]];
        target.m_FixedSegments = null;
        target.active = true;
    }

    internal static void AddMechanismStates(NetGeometryPrefab target)
    {
        target.m_EdgeStates = MovableNetworkStates.Append(target.m_EdgeStates, new[] { new NetEdgeStateInfo { m_RequireAll = new NetPieceRequirements[] { }, m_RequireAny = new NetPieceRequirements[] { }, m_RequireNone = new NetPieceRequirements[] { }, m_SetState = new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[5]] } } });
        target.m_NodeStates = MovableNetworkStates.Append(target.m_NodeStates, new[] { new NetNodeStateInfo { m_RequireAll = new NetPieceRequirements[] { }, m_RequireAny = new NetPieceRequirements[] { }, m_RequireNone = new NetPieceRequirements[] { }, m_SetState = new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[6]], (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[7]], (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[8]] }, m_MatchType = (NetEdgeMatchType)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[9]] } });
    }

    internal static float SamplingApproachLength => N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[10]];
    internal static float SamplingElevation => N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[11]];

    internal static NetSubObjectInfo MechanismPlacement(ObjectPrefab mechanism) => new NetSubObjectInfo
    {
        m_Object = mechanism,
        m_Position = new float3(N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[12]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[13]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[14]]),
        m_Rotation = new quaternion(N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[15]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[16]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[17]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[18]]),
        m_Placement = (NetObjectPlacement)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[19]],
        m_FixedIndex = N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[20]],
        m_Spacing = N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[21]],
        m_AnchorTop = false,
        m_AnchorCenter = false,
        m_RequireElevated = false,
        m_RequireOutsideConnection = false,
        m_RequireDeadEnd = false,
        m_RequireOrphan = false
    };
    internal static NetSubObjectInfo RepeatingPillarPlacement(ObjectPrefab pillar) => new NetSubObjectInfo
    {
        m_Object = pillar,
        m_Position = new float3(N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[22]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[23]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[24]]),
        m_Rotation = new quaternion(N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[25]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[26]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[27]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[28]]),
        m_Placement = (NetObjectPlacement)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[29]],
        m_FixedIndex = N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[30]],
        m_Spacing = N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[31]],
        m_AnchorTop = false,
        m_AnchorCenter = false,
        m_RequireElevated = true,
        m_RequireOutsideConnection = false,
        m_RequireDeadEnd = false,
        m_RequireOrphan = false
    };
    internal static NetSubObjectInfo PillarPlacement(ObjectPrefab pillar) => new NetSubObjectInfo
    {
        m_Object = pillar,
        m_Position = new float3(N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[32]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[33]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[34]]),
        m_Rotation = new quaternion(N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[35]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[36]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[37]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[38]]),
        m_Placement = (NetObjectPlacement)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[39]],
        m_FixedIndex = N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[40]],
        m_Spacing = N.F32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[41]],
        m_AnchorTop = false,
        m_AnchorCenter = false,
        m_RequireElevated = true,
        m_RequireOutsideConnection = false,
        m_RequireDeadEnd = false,
        m_RequireOrphan = false
    };
    internal static MovableSectionConversion.Branch[] Branches(bool positiveOuterDrive)
    {
        return new[]
        {
            new MovableSectionConversion.Branch(new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[42]], (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[43]] }, new NetPieceRequirements[] { }, new NetPieceRequirements[] { }, (NetPieceLayerMask)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[44]], false),
            new MovableSectionConversion.Branch(new NetPieceRequirements[] { }, new NetPieceRequirements[] { }, new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[45]] }, (NetPieceLayerMask)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[46]], false),
            new MovableSectionConversion.Branch(new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[47]] }, new NetPieceRequirements[] { }, new NetPieceRequirements[] { (NetPieceRequirements)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[48]] }, (NetPieceLayerMask)N.I32[Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs.Values.I32[49]], !positiveOuterDrive),
        };
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetNetworkData_g_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetNetworkData_g_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetNetworkData_g_cs");
}
