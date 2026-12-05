using System;
using CS2Mods.Shared.Infrastructure;
using Game.Common;
using Game.Prefabs;
using Unity.Entities;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class Lift01BridgeGenerator : MovableBridgeGeneratorBase<MovableStraightSample>
{
    internal Lift01BridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "Lift01";

    internal override bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant, System.Collections.Generic.List<PrefabBase> created) => Lift01UnlockData.Apply(target, _report, created);
    protected override string NativeVariantName => "LiftBridge01";
    protected override string NativeAggregateName => "Bridge";
    protected override string NativeIcon => "Media/Game/Icons/LiftBridge01.svg";
    protected override float NativeRoadWidth => BridgeMeasurements.Lift01RoadWidth;

    protected override RenderSources ResolveRenderRoots(TowerFactory factory)
    {
        var sources = new Lift01SourceRenders(factory.ResolveOriginal<RenderPrefab>("Default_Base Mesh"), factory.ResolveOriginal<ContentPrefab>("BridgesAndPorts"));
        return new RenderSources(sources.Roots, sources);
    }

    protected override MovableStraightSample SampleRoad(string owner, Entity selectedRoad, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, RandomSeed seed) => Lift01RoadSampling.Create(owner, selectedRoad, roots, content!, halfDelta, seed, NetPieceLayerMask.Bottom | NetPieceLayerMask.Side);
    protected override System.Threading.Tasks.Task<MovableStraightSample> SampleRoadAsync(string owner, Entity selectedRoad, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, RandomSeed seed) => Lift01RoadSampling.CreateAsync(owner, selectedRoad, roots, content!, halfDelta, seed, NetPieceLayerMask.Bottom | NetPieceLayerMask.Side);
    protected override async System.Threading.Tasks.Task<RenderPrefab?> BuildMechanismAsync(TowerFactory factory, string owner, MovableStraightSample road, RenderPrefab[] nativeLevels, float halfDelta, MovableRoadMaterial material)
    {
        var levels = await Lift01RoadPreparation.PrepareRenderLevelsAsync(road, nativeLevels, halfDelta, Matrix4x4.Translate(new Vector3(Numeric_Types_Lift01_Lift01BridgeGenerator_cs.Values.F32[0], Numeric_Types_Lift01_Lift01BridgeGenerator_cs.Values.F32[1], Numeric_Types_Lift01_Lift01BridgeGenerator_cs.Values.F32[2])), material);
        if (levels == null) return null;
        var objects = road.Objects();
        var objectPartitions = new MovableRoadGeometry.Partition[objects.Placements.Length];
        Array.Fill(objectPartitions, Lift01RoadPartitions.Carriageway);
        levels = factory.PrepareDirectRoadMeshes(levels, objects.Placements, road.RoadToObject, objectPartitions);
        levels = factory.PrepareBoneDecals(levels, new MovablePaintDeck(road.Road.LaneGeometry.Decals, road.RoadToObject, Lift01RoadPartitions.Carriageway,
            MovableRoadGeometry.InFrame(road.Road.Triangles, road.RoadToObject)));
        return await Lift01RenderAssembly.CreateMechanismAsync(factory, owner + " Mechanism", levels, halfDelta);
    }

    protected override async System.Threading.Tasks.Task AssembleBridgeAsync(NetGeometryPrefab target, TowerFactory factory, RenderPrefab[] roots, ContentPrefab? content, float halfDelta, MovableStraightSample road, RenderPrefab moving)
    {
        var column = await Lift01SupportAssembly.CreateColumnAsync(factory, target.name + " Column", roots[Numeric_Types_Lift01_Lift01BridgeGenerator_cs.Values.I32[0]]) ?? throw new InvalidOperationException("Lift01 support render graph creation failed.");
        var footing = await Lift01SupportAssembly.CreateFootingAsync(factory, target.name + " Footing", roots[Numeric_Types_Lift01_Lift01BridgeGenerator_cs.Values.I32[1]], halfDelta) ?? throw new InvalidOperationException("Lift01 footing render graph creation failed.");
        var mechanism = await Lift01ObjectAssembly.CreateAsync(factory, target.name, target.name + " Moving Object", moving, column, footing, content!, halfDelta, road, Lift01RoadPartitions.Carriageway);
        if(mechanism==null)return;
        var pillar = await Lift01PillarAssembly.CreateAsync(factory, target.name + " Pillar", factory.ResolveOriginal<RenderPrefab>("Default_Base Mesh"), content!, halfDelta) ?? throw new InvalidOperationException("Lift01 ordinary pillar creation failed.");
        await Lift01ApproachAssembly.ApplyAsync(target, factory, content!, halfDelta);
        Lift01NetworkAssembly.Apply(target, factory, Lift01SectionRoles.Resolve(target.m_Sections, BridgeRoadGeneration.Find(target)
            ?? throw new InvalidOperationException("Lift01 section roles require the resolved road context.")), pillar, mechanism);
    }
}

// Embedded numerical arrays: Types_Lift01_Lift01BridgeGenerator_cs
internal static class Numeric_Types_Lift01_Lift01BridgeGenerator_cs
{
    static Numeric_Types_Lift01_Lift01BridgeGenerator_cs() {}
    internal static HardcodedNumbers Values => GenerationParameters.Get<HardcodedNumbers>("BridgeBuilder.Bridges.Numeric_Types_Lift01_Lift01BridgeGenerator_cs.Values", () => HardcodedNumbers.Load("Types_Lift01_Lift01BridgeGenerator_cs"));
}
