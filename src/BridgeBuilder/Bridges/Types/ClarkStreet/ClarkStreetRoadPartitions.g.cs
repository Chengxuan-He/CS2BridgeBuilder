// Generated physical seams from installed Clark Street main-LOD geometry.
// The native far simplification does not redefine the traffic skeleton.
using UnityEngine;
using Partition = BridgeBuilder.Bridges.MovableRoadGeometry.Partition;

namespace BridgeBuilder.Bridges;
internal static class ClarkStreetRoadPartitions
{
    private static HardcodedNumbers N => HardcodedNumbers.Load("Types_ClarkStreet_Motion");
    internal static Partition Carriageway => GenerationParameters.Get<Partition>("ClarkStreet.Carriageway", () => Create(N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[0]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[1]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[2]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[3]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[4]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[5]]));
    internal static Partition Sidewalk => GenerationParameters.Get<Partition>("ClarkStreet.Sidewalk", () => Create(N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[6]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[7]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[8]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[9]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[10]], N.F32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[11]]));

    private static Partition Create(float fixedNegative, float negativeStart, float negativeEnd, float positiveStart, float positiveEnd, float fixedPositive)
    {
        var fixedRoad = new Partition(N.I32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[12]]);
        return Cut(fixedNegative, fixedRoad, Cut(negativeStart, Partition.Gap, Cut(negativeEnd, new Partition(N.I32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[13]]), Cut(positiveStart, Partition.Gap, Cut(positiveEnd, new Partition(N.I32[Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs.Values.I32[14]]), Cut(fixedPositive, Partition.Gap, fixedRoad))))));
    }

    private static Partition Cut(float station, Partition negative, Partition positive)
    {
        var frame = Matrix4x4.identity;
        frame.m23 = -station;
        return new Partition(frame, negative, positive);
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetRoadPartitions_g_cs");
}
