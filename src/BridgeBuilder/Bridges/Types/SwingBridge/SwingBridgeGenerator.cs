using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CS2Mods.Shared.Infrastructure;
using Game.Common;
using Game.Prefabs;
using Unity.Entities;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class SwingBridgeGenerator : MovableBridgeGeneratorBase<MovableStraightSample>
{
    internal SwingBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "SwingBridge";
    protected override string NativeVariantName => SwingBridgeMetadata.NativeName;
    protected override string NativeAggregateName => "Bridge";
    protected override string NativeIcon => SwingBridgeMetadata.Icon;
    protected override float NativeRoadWidth => SwingBridgeMetadata.RoadWidth;

    protected override RenderSources ResolveRenderRoots(TowerFactory factory)
    {
        var sources = new SwingBridgeSourceRenders(factory.ResolveOriginal<ContentPrefab>("BridgesAndPorts"));
        SwingBridgeAttachments.AddAnchor(sources.Roots[Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[0]]);
        return new RenderSources(sources.Roots, sources);
    }

    private static void ApplyComponents(StaticObjectPrefab target, ContentPrefab? content)
    {
        SwingBridgeSourceRenders.ApplyComponents(target, content);
        target.AddComponent<ContentPrerequisite>().m_ContentPrerequisite = content!;
    }

    protected override MovableStraightSample SampleRoad(string owner, Entity selectedRoad, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, RandomSeed seed) => GenerationWork.Synchronous(() => SampleRoadAsync(owner, selectedRoad, roots, content, halfDelta, seed));
    // Sample the complete body before replacing the deep underside. The Side
    // layer also carries native railings, which the plate preparation preserves.
    protected override Task<MovableStraightSample> SampleRoadAsync(string owner, Entity selectedRoad, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, RandomSeed seed) => MovableStraightSample.CreateAsync(owner, selectedRoad, roots, content, halfDelta, seed, new[] { "SwingBridge Mesh" }, SwingBridgeSourceRenders.Meshes, ApplyComponents, SwingBridgeNetworkData.MechanismPlacement, Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.F32[1], Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.F32[2], 0);
    private static Matrix4x4 RenderToObject(RenderPrefab render)
    {
        var mesh = SwingBridgeSourceRenders.Meshes(new[] { render })[Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[1]];
        return Matrix4x4.TRS(mesh.m_Position, mesh.m_Rotation, Vector3.one);
    }

    private static Pose RoadToRender(MovableStraightSample road, RenderPrefab render)
    {
        var matrix = RenderToObject(render).inverse * Matrix4x4.TRS(road.RoadToObject.position, road.RoadToObject.rotation, Vector3.one);
        return new Pose(matrix.GetColumn(Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[2]), matrix.rotation);
    }

    // The native visible span is one continuous swinging deck on bone 3; unlike a
    // bascule source it has no fixed road caps and no central leaf split.
    private static MovableRoadGeometry.Partition Deck => new(Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[3]);

    protected override async Task<RenderPrefab?> BuildMechanismAsync(TowerFactory factory, string owner, MovableStraightSample road, RenderPrefab[] nativeLevels, float halfDelta, MovableRoadMaterial material)
    {
        var pose = RoadToRender(road, nativeLevels[Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[4]]);
        var layout = new MovableSelectedRoadLayout(road.Road, pose, StyleId);
        var partition = Deck;
        var projectionStops = new ConcurrentBag<MovableRoadGeometry.Triangle>();
        async Task<MovableClosedRoad.Result> CompilePlate(int lod)
        {
            var floor = new List<MovableRoadGeometry.Triangle>();
            var plate = SwingBridgeRoadUnderlay.Prepare(await road.CompileLodAsync(lod), floor);
            foreach (var triangle in MovableRoadGeometry.InFrame(floor, pose))
                projectionStops.Add(triangle);
            return plate;
        }
        // This prototype has individual rail/sleeper meshes, not an asphalt or
        // ballast bed atlas. Each selected road receiver retains its native type.
        var levels = await MovableRoadPreparation.PrepareAsync(road.Road, pose, CompilePlate, nativeLevels, halfDelta, RenderToObject(nativeLevels[Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[5]]), material, partition, partition, partition, partition, Array.Empty<MovableExistingRoadSurface.Patch>(), Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[6], layout, movingBoneMask: new[] { false, true, true, true, true }, closedSkinInverse: SwingBridgeAttachments.ClosedSkinInverse());
        if (levels == null)
            return null;
        var objects = road.Objects();
        var partitions = new MovableRoadGeometry.Partition[objects.Placements.Length];
        // Match final child ownership so direct-mesh provenance suppresses the same child.
        Array.Fill(partitions, new MovableRoadGeometry.Partition(Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[10]));
        levels = factory.PrepareDirectRoadMeshes(levels, objects.Placements, pose, partitions);
        // Paint projects onto the running surface, not the slab underneath it.
        var paintReceivers = road.Road.Triangles.Where(t =>
            (road.Road.Occurrences[t.Occurrence].Composition.m_PieceFlags & NetPieceFlags.Surface) != 0
            && Vector3.Cross(t.B.Position - t.A.Position, t.C.Position - t.A.Position).y > 0).ToArray();
        levels = factory.PrepareBoneDecals(levels, new MovablePaintDeck(road.Road.LaneGeometry.Decals, pose, partition,
            MovableRoadGeometry.InFrame(paintReceivers, pose), boundToReceivers: true, projectionStops: projectionStops.ToArray()));
        return await MovableRenderAssembly.CreateMechanismAsync(factory, owner + " Mechanism", levels, new[] { Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[7], Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[8], Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[9] }, (lod, mesh, vertices, indices) => SwingBridgeStructure.Create(lod, vertices, indices, halfDelta));
    }

    protected override async Task AssembleBridgeAsync(NetGeometryPrefab target, TowerFactory factory, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, MovableStraightSample road, RenderPrefab moving)
    {
        var mechanism = factory.CreateMovableObject(target.name + " Moving Object", false, SwingBridgeSourceRenders.Meshes(new[] { moving }), Array.Empty<ObjectSubObjectInfo>(), item =>
        {
            ApplyComponents(item, content);
            item.GetComponent<StandingObject>().m_LegSize.x += halfDelta * Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.F32[3];
        });
        var objects = road.Objects();
        var partitions = new MovableRoadGeometry.Partition[objects.Placements.Length];
        Array.Fill(partitions, new MovableRoadGeometry.Partition(Numeric_Types_SwingBridge_SwingBridgeGenerator_cs.Values.I32[10]));
        factory.AttachMovableRoadObjects(mechanism, objects.Placements, road.RoadToObject, partitions, attachmentPoseAdjustments: SwingBridgeAttachments.PoseAdjustments());
        using var pillarSources = new Lift02PillarSources(factory.ResolveOriginal<RenderPrefab>("Default_Base Mesh"), content!);
        var pillar = await Lift02NetPillarAssembly.CreateAsync(factory, target.name + " Pillar", pillarSources, content!, halfDelta) ?? throw new InvalidOperationException("SwingBridge native ordinary pillar creation failed.");
        SwingBridgeNetworkData.Apply(target, factory, pillar, mechanism);
        SwingBridgeNativeRules.Apply(target, factory);
    }

    internal override bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant, List<PrefabBase> created)
        => SwingBridgeNativeRules.ApplyUnlocks(target, _report, created);
}

// Embedded numerical arrays: Types_SwingBridge_SwingBridgeGenerator_cs
internal static class Numeric_Types_SwingBridge_SwingBridgeGenerator_cs
{
    static Numeric_Types_SwingBridge_SwingBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_SwingBridge_SwingBridgeGenerator_cs");
}
