using Game.Common;
using Game.Prefabs;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

// The native installed mechanism supplies the fixed node envelope. The sample
// always evaluates the user's selected road, including its lanes and upgrades.
internal static class ClarkStreetRoadSampling
{
    internal static MovableStraightSample Create(string owner, Entity selectedRoad,
        RenderPrefab[] roots, float halfDelta, RandomSeed seed) =>
        GenerationWork.Synchronous(() => CreateAsync(owner, selectedRoad, roots, halfDelta, seed));

    internal static System.Threading.Tasks.Task<MovableStraightSample> CreateAsync(
        string owner, Entity selectedRoad, RenderPrefab[] roots, float halfDelta, RandomSeed seed) =>
        MovableStraightSample.CreateAsync(owner, selectedRoad, roots, null, halfDelta, seed,
            new[] { "ChicagoDrawBridge Mesh" }, ClarkStreetSourceRenders.Meshes,
            ClarkStreetSourceRenders.ApplyComponents, ClarkStreetNetworkData.MechanismPlacement,
            ClarkStreetNetworkData.SamplingApproachLength, ClarkStreetNetworkData.SamplingElevation,
            NetPieceLayerMask.Bottom | NetPieceLayerMask.Side);
}
