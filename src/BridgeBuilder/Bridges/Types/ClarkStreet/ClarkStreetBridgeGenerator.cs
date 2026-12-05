using System;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Infrastructure;
using System.Threading.Tasks;
using Game.Common;
using Game.Prefabs;
using Unity.Entities;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class ClarkStreetBridgeGenerator : MovableBridgeGeneratorBase<MovableStraightSample>
{
    internal ClarkStreetBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "ClarkStreet";
    internal override bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant, System.Collections.Generic.List<PrefabBase> created)
        => ClarkStreetUnlockData.Apply(target, _report, created);
    protected override string NativeVariantName => ClarkStreetMetadata.NativeName;
    protected override string NativeAggregateName => "Bridge";
    protected override string NativeIcon => ClarkStreetMetadata.Icon;
    protected override float NativeRoadWidth => ClarkStreetMetadata.RoadWidth;

    protected override ContentPrefab? ResolveContent(RenderPrefab main) => null;
    protected override RenderSources ResolveRenderRoots(TowerFactory factory)
    {
        var sources = new ClarkStreetSourceRenders();
        return new RenderSources(sources.Roots, sources);
    }

    protected override MovableStraightSample SampleRoad(string owner, Entity selectedRoad, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, RandomSeed seed) => ClarkStreetRoadSampling.Create(owner, selectedRoad, roots, halfDelta, seed);
    protected override Task<MovableStraightSample> SampleRoadAsync(string owner, Entity selectedRoad, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, RandomSeed seed) => ClarkStreetRoadSampling.CreateAsync(owner, selectedRoad, roots, halfDelta, seed);
    private static Matrix4x4 RenderToObject(RenderPrefab render)
    {
        var mesh = ClarkStreetSourceRenders.Meshes(new[] { render })[Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[0]];
        return Matrix4x4.TRS(mesh.m_Position, mesh.m_Rotation, Vector3.one);
    }

    private static Pose RoadToRender(MovableStraightSample road, RenderPrefab render)
    {
        var matrix = RenderToObject(render).inverse * Matrix4x4.TRS(road.RoadToObject.position, road.RoadToObject.rotation, Vector3.one);
        return new Pose(matrix.GetColumn(Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[1]), matrix.rotation);
    }

    protected override async Task<RenderPrefab?> BuildMechanismAsync(TowerFactory factory, string owner, MovableStraightSample road, RenderPrefab[] nativeLevels, float halfDelta, MovableRoadMaterial material)
    {
        var pose = RoadToRender(road, nativeLevels[Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[2]]);
        var layout = new MovableSelectedRoadLayout(road.Road, pose, StyleId);
        var car = ClarkStreetRoadPartitions.Carriageway;
        var walk = ClarkStreetRoadPartitions.Sidewalk;
        var levels = await MovableRoadPreparation.PrepareAsync(road.Road, pose, road.CompileLodAsync, nativeLevels, halfDelta, RenderToObject(nativeLevels[Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[3]]), material, car, walk, new MovableRoadGeometry.Partition(Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[4]), new MovableRoadGeometry.Partition(Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[5]), Array.Empty<MovableExistingRoadSurface.Patch>(), Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[6], layout, lod => ClarkStreetAppearance.Create(lod, nativeLevels[lod].GetSurfaceAsset(Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[7]), halfDelta, pose, layout));
        if (levels == null)
            return null;
        var objects = road.Objects();
        var partitions = new MovableRoadGeometry.Partition[objects.Placements.Length];
        Array.Fill(partitions, car);
        levels = factory.PrepareDirectRoadMeshes(levels, objects.Placements, pose, partitions);
        levels = factory.PrepareBoneDecals(levels, new MovablePaintDeck(road.Road.LaneGeometry.Decals, pose, car, MovableRoadGeometry.InFrame(road.Road.Triangles, pose)));
        var lowerSurfaces = new Colossal.IO.AssetDatabase.SurfaceAsset[nativeLevels.Length];
        for (int lod = 0; lod < lowerSurfaces.Length; lod++)
        {
            var resolved = BridgePreparedMaterials.RepeatUnit("ClarkStreet", lod == 2 ? "0f4bc29ca7d5368ddb0b4e830cbbde7d92ffa18a0d4dc31840b0cad4452b74cc" : "75a3a2e1f254663b3d86672b8131af3bd992f59df350f0a9b7f9bf0378b2c09c");
            if (!resolved.Success) throw new InvalidOperationException($"ClarkStreet lower grating material failed at LOD {lod}: {resolved.Error}");
            lowerSurfaces[lod] = resolved.Value!;
        }
        return await MovableRenderAssembly.CreateMechanismAsync(factory, owner + " Mechanism", levels, new[] { Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[8], Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[9], Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[10] }, (lod, mesh, vertices, indices) => ClarkStreetStructure.Create(lod, vertices, indices, halfDelta, layout, lowerSurfaces[lod]));
    }

    protected override Task AssembleBridgeAsync(NetGeometryPrefab target, TowerFactory factory, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, MovableStraightSample road, RenderPrefab moving)
    {
        var mechanism = factory.CreateMovableObject(target.name + " Moving Object", false, ClarkStreetSourceRenders.Meshes(new[] { moving }), Array.Empty<ObjectSubObjectInfo>(), item =>
        {
            ClarkStreetSourceRenders.ApplyComponents(item, null);
            item.GetComponent<StandingObject>().m_LegSize.x += halfDelta * Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs.Values.I32[11];
        });
        var objects = road.Objects();
        var partitions = new MovableRoadGeometry.Partition[objects.Placements.Length];
        Array.Fill(partitions, ClarkStreetRoadPartitions.Carriageway);
        factory.AttachMovableRoadObjects(mechanism, objects.Placements, road.RoadToObject, partitions);
        ClarkStreetNetworkAssembly.Apply(target, factory, mechanism, road);
        return Task.CompletedTask;
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetBridgeGenerator_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetBridgeGenerator_cs");
}
