using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;
using State = Game.Prefabs.NetPieceRequirements;

namespace BridgeBuilder.Bridges;
internal sealed partial class DamBridgeGenerator : BridgeGeneratorBase
{
    internal DamBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "Dam";
    protected override bool HasRecordedConstruction => true;
    private static HardcodedNumbers Network => HardcodedNumbers.Load("Types_Dam_Network");
    private static State[] Empty => Array.Empty<State>();

    internal static IEnumerable<BridgeStyleVariant> Variants(bool includeDlc)
    {
        var data = Network.F32;
        yield return new BridgeStyleVariant("Hydroelectric_Power_Plant_01 Dam", true, "Media/Game/Icons/Dam.svg", BridgePrototypeSource.RecordedBaseGame, data[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[0]], data[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[1]]);
    }

    internal override bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant, List<PrefabBase> created)
    {
        return MovableUnlockInputs.Apply(target, _report, created, new[] { new PrefabID("NetSectionPrefab", "Road Side 0"), new PrefabID("NetSectionPrefab", "Sidewalk 3.5"), new PrefabID("NetSectionPrefab", "Car Drive Section 3 - Transport Tram Option"), new PrefabID("NetSectionPrefab", "Road Median 2"), new PrefabID("AggregateNetPrefab", "Dam"), new PrefabID("ServicePrefab", "Electricity"), new PrefabID("UIAssetCategoryPrefab", "Electricity"), new PrefabID("NetSectionPrefab", "Ground Cable Section 1"), new PrefabID("NetSectionPrefab", "Hydroelectric_Power_Plant_01 Dam Section"), new PrefabID("BuildingPrefab", "HydroelectricPowerPlant01"), new PrefabID("BuildingExtensionPrefab", "HydroelectricPowerPlant01_End") }, new[] { new PrefabID("DevTreeNodePrefab", "HydroelectricPowerPlantNode") }, Array.Empty<PrefabID>(), false);
    }

    // ServiceUpgrade.LateInitialize registers the extension on its host. The plant
    // needs that registration to receive InstalledUpgrade before placement.
    private static void BindPlant(NetSubObjectInfo[] objects, string name, List<PrefabBase> created)
    {
        var start = objects.Single(item => item.m_Placement == NetObjectPlacement.CourseStart
            && item.m_Object is BuildingPrefab && item.m_Object.name == "HydroelectricPowerPlant01");
        var end = objects.Single(item => item.m_Placement == NetObjectPlacement.CourseEnd
            && item.m_Object is BuildingExtensionPrefab && item.m_Object.name == "HydroelectricPowerPlant01_End");
        var plant = (BuildingPrefab)start.m_Object.Clone(name);
        created.Add(plant);
        var extension = (BuildingExtensionPrefab)end.m_Object.Clone(name + "_End");
        created.Add(extension);
        // Icon providers can decorate the live donor. UIObject would advertise
        // this mandatory endpoint as a separately selectable service upgrade.
        extension.Remove<UIObject>();
        var upgrade = extension.GetComponent<ServiceUpgrade>();
        if (upgrade == null || !upgrade.active || upgrade.m_Buildings == null
            || upgrade.m_Buildings.Length != 1 || upgrade.m_Buildings[0] != start.m_Object)
            throw new InvalidOperationException("Dam extension does not belong to its course-start power plant.");
        upgrade.m_Buildings = new[] { plant };
        start.m_Object = plant;
        end.m_Object = extension;
    }

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        // The dam belongs to the electricity category even when its crest came from a road.
        // Keep the selected network's priority and the generated owner's localized identity.
        var ui = target.AddOrGetComponent<UIObject>();
        ui.active = true;
        ui.m_IsDebugObject = false;
        ui.m_Group = BridgeRecordedPrefabs.Require<UIAssetCategoryPrefab>("3e272309249a8204b8f2964c1fa13ebf");
        var data = Network;
        var delta = targetWidth - variant.RoadWidth;
        using var source = new DamRenders();
        var wall = await source.Build(factory, target.name, "Dam", "55cb35075a771f191bde69a879fba080", delta, data);
        var end = await source.Build(factory, target.name, "End", "6ba9902ffe45c5d87f44130ae9d81943", delta, data);
        var spillway = await source.Build(factory, target.name, "Spillway", "d039dce706e9855e40e14558367110df", delta, data);
        var section = ScriptableObject.CreateInstance<NetSectionPrefab>();
        section.name = target.name + "-DamSection";
        factory.AdoptMovableSections(new PrefabBase[] { section });
        section.m_SubSections = Array.Empty<NetSubSectionInfo>();
        section.m_Pieces = new[]
        {
            Piece(wall, Empty, Empty, new[] { State.Intersection, State.DeadEnd, State.Spillway, State.Front, State.Back }),
            Piece(wall, new[] { State.Node, State.Spillway }, Empty, new[] { State.Intersection, State.DeadEnd, State.Front, State.Back }),
            Piece(spillway, new[] { State.Spillway }, Empty, new[] { State.Node }),
            Piece(end, Empty, new[] { State.Front, State.Back }, new[] { State.Spillway, State.Intersection, State.DeadEnd })
        };
        var upper = target.AddOrGetComponent<OverheadNetSections>();
        upper.active = true;
        upper.m_Sections = new[]
        {
            new NetSectionInfo
            {
                m_Section = section,
                m_Median = true,
                m_Flip = true,
                m_RequireAll = new[]
                {
                    State.Front
                },
                m_RequireAny = Empty,
                m_RequireNone = Empty
            },
            new NetSectionInfo
            {
                m_Section = section,
                m_Median = true,
                m_RequireAll = Empty,
                m_RequireAny = Empty,
                m_RequireNone = new[]
                {
                    State.Front
                }
            }
        };
        RestrictTerrainSides(target.m_Sections);
        ConfigureCourse(target, data.F32, left, right);
        ConfigurePlant(target, data, delta / Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[0]);
        var pair = new List<PrefabBase>();
        BindPlant(target.GetComponent<NetSubObjects>().m_SubObjects,
            Runtime.BridgeNativePresentation.DamPlantName(target.name), pair);
        factory.AdoptMovableSections(pair);
        if (delta != 0f)
        {
            await MoveBankAsync(factory, (BuildingPrefab)pair[0], delta, true);
            await MoveBankAsync(factory, (BuildingExtensionPrefab)pair[1], delta, false);
        }
    }

    private static NetPieceInfo Piece(NetPiecePrefab piece, State[] all, State[] any, State[] none) => new()
    {
        m_Piece = piece,
        m_RequireAll = all,
        m_RequireAny = any,
        m_RequireNone = none
    };
    private static FixedNetSegmentInfo Segment(float length, bool curve, params State[] flags) => new()
    {
        m_CountRange = new int2(Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[2], flags.Length == Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[3] ? Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[4] : Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[5]),
        m_Length = length,
        m_CanCurve = curve,
        m_SetState = flags,
        m_UnsetState = new[]
        {
            State.Elevated
        }
    };
    private static void ConfigureCourse(NetGeometryPrefab target, float[] f, RoadEdge left, RoadEdge right)
    {
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.active = true;
        bridge.m_SegmentLength = f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[6]];
        bridge.m_Hanging = Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[1];
        bridge.m_ElevationOnWater = f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[7]];
        bridge.m_CanCurve = bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Left;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        // The two variable runs explicitly clear Elevated just like the fixed end and spillway spans.
        bridge.m_FixedSegments = new[]
        {
            Segment(f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[8]], false, State.Front),
            Segment(Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[2], true),
            Segment(f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[9]], true, State.Spillway),
            Segment(Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[3], true),
            Segment(f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[10]], false, State.Back)
        };
        target.m_AggregateType = BridgeRecordedPrefabs.Require<AggregateNetPrefab>("daed7aca3e2a30240877e3c96d3e210c");
        target.m_InvertMode = CompositionInvertMode.FlipLefthandTraffic;
        target.m_MaxSlopeSteepness = Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[4];
        if (target is RoadPrefab road)
            road.m_ZoneBlock = null;
        var flags = new List<State>();
        if (left.IsSidewalk)
            flags.Add(State.Sidewalk);
        if (right.IsSidewalk)
            flags.Add(State.OppositeSidewalk);
        if (flags.Count > Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[11])
            target.m_NodeStates = (target.m_NodeStates ?? Array.Empty<NetNodeStateInfo>()).Append(new NetNodeStateInfo { m_RequireAll = Empty, m_RequireAny = Empty, m_RequireNone = Empty, m_SetState = flags.ToArray() }).ToArray();
        var place = target.AddOrGetComponent<PlaceableNet>();
        place.active = true;
        place.m_ElevationRange = new Bounds1(Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[5], Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[6]);
        place.m_AllowParallelMode = place.m_AllowMirror = place.m_DisableZoneOverlay = false;
        place.m_UndergroundPrefab = null;
        place.m_XPReward = Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[12];
    }

    private static void ConfigurePlant(NetGeometryPrefab target, HardcodedNumbers data, float halfDelta)
    {
        var f = data.F32;
        var objects = target.AddOrGetComponent<NetSubObjects>();
        objects.active = true;
        var existing = (objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>()).Where(o => !o.m_RequireElevated);
        objects.m_SubObjects = existing.Concat(new[] { new NetSubObjectInfo { m_Object = BridgeRecordedPrefabs.Require<BuildingPrefab>("0ff187df5960bdc4aa2bccdab86ae618"), m_Placement = NetObjectPlacement.CourseStart, m_Position = new float3(f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[13]] + halfDelta, Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[14], f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[15]]), m_Rotation = new quaternion(Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[16], Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[17], Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[18], Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[19]) }, new NetSubObjectInfo { m_Object = BridgeRecordedPrefabs.Require<BuildingExtensionPrefab>("a484accd0779b894aaa47dc5907d08c5"), m_Placement = NetObjectPlacement.CourseEnd, m_Position = new float3(f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[20]] + halfDelta, Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[21], -f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[22]]), m_Rotation = quaternion.identity } }).ToArray();
        var service = target.AddOrGetComponent<ServiceObject>();
        service.active = true;
        service.m_Service = BridgeRecordedPrefabs.Require<ServicePrefab>("a534d6be94fb0cb4eb683f62412d0b1a");
        var connection = target.AddOrGetComponent<ElectricityConnection>();
        connection.active = true;
        connection.m_Capacity = data.I32[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[23]];
        connection.m_Direction = Game.Net.FlowDirection.Both;
        connection.m_Voltage = ElectricityConnection.Voltage.Low;
        connection.m_RequireAll = connection.m_RequireAny = connection.m_RequireNone = Empty;
        var underground = target.AddOrGetComponent<UndergroundNetSections>();
        var cable = BridgeRecordedPrefabs.Require<NetSectionPrefab>("a8db8a5bd3190c1438bef98c26cbe366");
        underground.active = true;
        underground.m_Sections = (underground.m_Sections ?? Array.Empty<NetSectionInfo>()).Where(s => s.m_Section != cable).Append(new NetSectionInfo { m_Section = cable, m_Offset = new float3(Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[24], f[Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[25]], Numeric_Types_Dam_DamBridgeGenerator_cs.Values.I32[26]), m_RequireAll = Empty, m_RequireAny = Empty, m_RequireNone = Empty }).ToArray();
        var pollution = target.AddOrGetComponent<NetPollution>();
        pollution.m_AirPollutionFactor = pollution.m_NoisePollutionFactor = Numeric_Types_Dam_DamBridgeGenerator_cs.Values.F32[7];
        var effects = target.AddOrGetComponent<EffectSource>();
        effects.active = true;
        effects.m_AnimationCurves ??= new();
        effects.m_Effects ??= new();
        effects.m_Effects.Add(new EffectSource.EffectSettings { m_Effect = BridgeRecordedPrefabs.Require<EffectPrefab>("22f2779371baade42b73fb95a26523cb") });
    }
}

// Embedded numerical arrays: Types_Dam_DamBridgeGenerator_cs
internal static class Numeric_Types_Dam_DamBridgeGenerator_cs
{
    static Numeric_Types_Dam_DamBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_Dam_DamBridgeGenerator_cs");
}
