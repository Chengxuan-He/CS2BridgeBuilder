using System;
using System.Collections.Generic;
using System.Reflection;
using Colossal.Mathematics;
using Game.Net;
using Game.Prefabs;
using HarmonyLib;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace BridgeBuilder.Runtime;

// Only the private straight presentation course uses this scope. Native curve/line
// intersection rejects an exact axis-aligned cut when its interpolated point rounds
// outside the zero-thickness line bounds. Its fallback parameter (1) invents a
// half-span reservation. Project the same native cut onto our straight segments.
internal sealed class BridgePreviewFixedOffsets : IDisposable
{
    [ThreadStatic] private static Dictionary<Entity, (float3 Position, float Offset)>? _nodes;
    private readonly Dictionary<Entity, (float3 Position, float Offset)>? _previous;
    private static bool _installed;

    internal BridgePreviewFixedOffsets(EntityManager manager)
    {
        _previous = _nodes;
        var nodes = new Dictionary<Entity, (float3, float)>();
        using var query = manager.CreateEntityQuery(ComponentType.ReadOnly<Node>());
        using var entities = query.ToEntityArray(Allocator.Temp);
        foreach (var node in entities)
        {
            var offset = 0f;
            if (manager.HasBuffer<Game.Objects.SubObject>(node))
                foreach (var item in manager.GetBuffer<Game.Objects.SubObject>(node))
                {
                    var prefab = manager.GetComponentData<PrefabRef>(item.m_SubObject).m_Prefab;
                    if (!manager.HasComponent<PlaceableObjectData>(prefab)) continue;
                    var placement = manager.GetComponentData<PlaceableObjectData>(prefab);
                    if ((placement.m_Flags & Game.Objects.PlacementFlags.RoadNode) != 0)
                        offset = math.max(offset, placement.m_PlacementOffset.z);
                }
            nodes.Add(node, (manager.GetComponentData<Node>(node).m_Position, offset));
        }
        if (!_installed)
        {
            var job = typeof(GeometrySystem).GetNestedType("CalculateEdgeGeometryJob", BindingFlags.NonPublic)!;
            new Harmony("BridgeBuilder.PrivatePreviewFixedOffsets").Patch(
                job.GetMethod("CalculateFixedOffsets", BindingFlags.NonPublic | BindingFlags.Instance)!,
                prefix: new HarmonyMethod(typeof(BridgePreviewFixedOffsets), nameof(Project)));
            _installed = true;
        }
        _nodes = nodes;
    }

    private static bool Project(Entity node, float3 startTangent,
        Bezier4x3 leftStartCurve, Bezier4x3 rightStartCurve,
        Bezier4x3 leftEndCurve, Bezier4x3 rightEndCurve,
        ref float3 leftSnapPos, ref float3 rightSnapPos, ref float2 __result)
    {
        if (_nodes == null || !_nodes.TryGetValue(node, out var placement)) return true;
        var shift = placement.Position - (leftStartCurve.a + rightStartCurve.a) * .5f;
        leftSnapPos = leftStartCurve.a + shift;
        rightSnapPos = rightStartCurve.a + shift;
        leftSnapPos.xz += startTangent.xz * placement.Offset;
        rightSnapPos.xz += startTangent.xz * placement.Offset;
        __result = new float2(BridgePreviewStraightCut.Parameter(leftStartCurve, leftEndCurve, leftSnapPos),
            BridgePreviewStraightCut.Parameter(rightStartCurve, rightEndCurve, rightSnapPos));
        return false;
    }

    public void Dispose() => _nodes = _previous;
}
