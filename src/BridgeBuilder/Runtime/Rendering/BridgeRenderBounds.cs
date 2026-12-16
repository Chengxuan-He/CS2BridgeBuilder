using System;
using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using HarmonyLib;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace BridgeBuilder.Runtime;

// GeometrySystem's height interval also controls water validation. Keep it intact and
// complete the spatial envelope before the native search tree and culling consume it.
internal static class BridgeRenderBounds
{
    private const string HarmonyId = "BridgeBuilder.RenderBounds";
    internal static void Start()
    {
        new Harmony(HarmonyId).Patch(AccessTools.DeclaredMethod(typeof(SearchSystem), "OnUpdate"),
            prefix: new HarmonyMethod(typeof(BridgeRenderBounds), nameof(BeforeSearch)));
    }
    internal static void Stop() => new Harmony(HarmonyId).UnpatchAll(HarmonyId);

    private static void BeforeSearch(SearchSystem __instance, bool ___m_Loaded,
        EntityQuery ___m_AllNetsQuery, EntityQuery ___m_UpdatedNetsQuery)
    {
        var query = ___m_Loaded ? ___m_AllNetsQuery : ___m_UpdatedNetsQuery;
        if (query.IsEmptyIgnoreFilter) return;
        var manager = __instance.EntityManager;
        var prefabs = __instance.World.GetExistingSystemManaged<PrefabSystem>();
        if (prefabs == null) return;
        using var entities = query.ToEntityArray(Allocator.Temp);
        var completed = false;
        foreach (var entity in entities)
        {
            if (!manager.HasComponent<EdgeGeometry>(entity) || manager.HasComponent<Deleted>(entity)
                || !manager.HasComponent<Composition>(entity) || !manager.HasComponent<PrefabRef>(entity)) continue;
            try
            {
                if (!prefabs.TryGetPrefab<NetPrefab>(manager.GetComponentData<PrefabRef>(entity), out var prefab)
                    || prefab == null || !BridgeAssetInfo.TryFileOwner(prefab.name, out _)) continue;
            }
            catch (ArgumentOutOfRangeException)
            {
                // A native row may outlive its registration. It has no verified
                // bridge identity, so retain its native bounds without reporting it.
                continue;
            }
            if (!completed)
            {
                manager.CompleteAllTrackedJobs();
                completed = true;
            }
            var composition = manager.GetComponentData<Composition>(entity);
            // Keep all three native bounds unchanged until all inputs are available.
            if (!manager.HasComponent<StartNodeGeometry>(entity) || !manager.HasComponent<EndNodeGeometry>(entity)
                || !TryHeight(manager, composition.m_Edge, out var edgeHeight)
                || !TryHeight(manager, composition.m_StartNode, out var startHeight)
                || !TryHeight(manager, composition.m_EndNode, out var endHeight)) continue;
            var edge = manager.GetComponentData<EdgeGeometry>(entity);
            edge.m_Bounds = Include(edge.m_Bounds, CurveBounds(edge.m_Start) | CurveBounds(edge.m_End),
                edgeHeight);
            var start = manager.GetComponentData<StartNodeGeometry>(entity);
            start.m_Geometry.m_Bounds = Include(start.m_Geometry.m_Bounds,
                CurveBounds(start.m_Geometry.m_Left) | CurveBounds(start.m_Geometry.m_Right)
                    | MathUtils.TightBounds(start.m_Geometry.m_Middle), startHeight);
            var end = manager.GetComponentData<EndNodeGeometry>(entity);
            end.m_Geometry.m_Bounds = Include(end.m_Geometry.m_Bounds,
                CurveBounds(end.m_Geometry.m_Left) | CurveBounds(end.m_Geometry.m_Right)
                    | MathUtils.TightBounds(end.m_Geometry.m_Middle), endHeight);
            manager.SetComponentData(entity, edge);
            manager.SetComponentData(entity, start);
            manager.SetComponentData(entity, end);
        }
    }

    private static Bounds3 CurveBounds(Segment segment)
        => MathUtils.TightBounds(segment.m_Left) | MathUtils.TightBounds(segment.m_Right);

    internal static Bounds3 Include(Bounds3 original, Bounds3 curves, Bounds1 height)
    {
        curves.min.y += height.min;
        curves.max.y += height.max;
        return original | curves;
    }

    private static bool TryHeight(EntityManager manager, Entity composition, out Bounds1 height)
    {
        height = default;
        if (!manager.HasComponent<NetCompositionData>(composition) ||
            !manager.HasComponent<NetCompositionMeshRef>(composition)) return false;
        height = manager.GetComponentData<NetCompositionData>(composition).m_HeightRange;
        var mesh = manager.GetComponentData<NetCompositionMeshRef>(composition).m_Mesh;
        if (!Accumulate(manager, mesh, ref height)) return false;
        if (manager.HasBuffer<LodMesh>(mesh))
            foreach (var lod in manager.GetBuffer<LodMesh>(mesh, true))
                if (!Accumulate(manager, lod.m_LodMesh, ref height)) return false;
        return true;
    }

    private static bool Accumulate(EntityManager manager, Entity mesh, ref Bounds1 height)
    {
        if (!manager.HasBuffer<NetCompositionPiece>(mesh)) return true;
        foreach (var piece in manager.GetBuffer<NetCompositionPiece>(mesh, true))
        {
            if (!manager.HasComponent<MeshData>(piece.m_Piece)) return false;
            var bounds = manager.GetComponentData<MeshData>(piece.m_Piece).m_Bounds;
            height.min = math.min(height.min, bounds.min.y + piece.m_Offset.y);
            height.max = math.max(height.max, bounds.max.y + piece.m_Offset.y);
        }
        return true;
    }
}
