using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Mathematics;

namespace BridgeBuilder.Bridges;
internal sealed class QuayBridgeGenerator : BridgeGeneratorBase
{
    internal QuayBridgeGenerator(string styleId, ExportReport report, TowerFactory? towers) : base(report, towers)
    {
        StyleId = styleId;
    }

    internal override string StyleId { get; }
    protected override bool HasRecordedConstruction => true;
    private static HardcodedNumbers Data => HardcodedNumbers.Load("Types_Quay_Network");

    // The port network has its own crane and harbor walls. Its 01 suffix
    // does not identify an ordinary concrete-block quay.
    internal static string Prototype(string name)
    {
        if (name.StartsWith("Quay", StringComparison.Ordinal))
        {
            if (name.EndsWith("01", StringComparison.Ordinal)) return "Quay";
            if (name.EndsWith("02", StringComparison.Ordinal)) return "QuayShallow";
            if (name.EndsWith("03", StringComparison.Ordinal)) return "QuayDeep";
        }
        throw new ArgumentException("Unknown quay pattern: " + name, nameof(name));
    }

    internal static IEnumerable<BridgeStyleVariant> Variants(bool includeDlc)
    {
        var f = Data.F32;
        BridgeStyleVariant Record(string name, bool road, int width, int wall, bool dlc = false) => new(name, road, "Media/Game/Icons/" + name + ".svg", dlc ? BridgePrototypeSource.RecordedPorts : BridgePrototypeSource.RecordedBaseGame, f[width], f[width] + f[wall] + f[wall]);
        yield return Record("QuayMedium01", true, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[0], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[1]);
        yield return Record("QuayLarge01", true, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[2], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[3]);
        yield return Record("QuaySmall01", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[4], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[5]);
        yield return Record("QuaySmall02", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[6], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[7]);
        yield return Record("QuaySmallWide01", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[8], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[9]);
        yield return Record("QuaySmallWide02", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[10], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[11]);
        yield return Record("QuaySmallWithBikeLanes01", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[12], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[13]);
        yield return Record("QuaySmallWithBikeLanes02", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[14], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[15]);
        if (!includeDlc)
            yield break;
        yield return Record("QuayMedium02", true, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[16], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[17], true);
        yield return Record("QuayMedium03", true, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[18], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[19], true);
        yield return Record("QuayLarge02", true, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[20], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[21], true);
        yield return Record("QuayLarge03", true, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[22], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[23], true);
        yield return Record("QuaySmall03", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[24], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[25], true);
        yield return Record("QuaySmallWide03", false, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[26], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[27], true);
        yield return Record("HarborQuay01", true, Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[28], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[29], true);
    }

    private static string Series(BridgeStyleVariant variant) => variant.Name.Substring(variant.Name.Length - Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[30]);
    private static string SideName(BridgeStyleVariant variant) => variant.Name == "HarborQuay01" ? "HarborQuaySide01" : "QuaySide" + Series(variant) + (variant.IsRoad ? " - Road" : "");
    protected override Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        var data = Data;
        var harbor = variant.Name == "HarborQuay01";
        var side = factory.ResolveOriginal<NetSectionPrefab>(SideName(variant));
        target.m_StyleType = factory.ResolveOriginal<GroupPrefab>(harbor ? "HarborRoadStyle" : "QuayStyle" + Series(variant));
        // The native sides select flat, raised and transition pieces independently.
        // Only replace terrain extensions. A custom deck may omit either extension.
        var sections = target.m_Sections.ToList();
        sections.RemoveAll(TerrainSide);
        sections.Insert(Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[31], Boundary(side, true));
        sections.Add(Boundary(side, false));
        target.m_Sections = sections.ToArray();
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.active = true;
        bridge.m_BuildStyle = BridgeBuildStyle.Quay;
        bridge.m_Hanging = bridge.m_SegmentLength = data.F32[Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[32]];
        bridge.m_ElevationOnWater = data.F32[variant.IsRoad ? Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[33] : Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[34]];
        bridge.m_CanCurve = true;
        bridge.m_AllowMinimalLength = false;
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
        var placement = target.AddOrGetComponent<PlaceableNet>();
        placement.active = true;
        placement.m_ElevationRange = new Bounds1(data.F32[Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[35]], data.F32[Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[36]]);
        placement.m_AllowParallelMode = placement.m_AllowMirror = placement.m_DisableZoneOverlay = false;
        placement.m_UndergroundPrefab = null;
        placement.m_XPReward = data.I32[variant.IsRoad ? Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[37] : Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[38]];
        target.AddOrGetComponent<UIObject>().m_Icon = variant.RecordedIcon!;
        target.AddOrGetComponent<ServiceObject>().m_Service = factory.ResolveOriginal<ServicePrefab>(harbor ? "Transportation" : variant.IsRoad ? "Roads" : "Landscaping");
        if (variant.IsRoad)
            SupplyUtilities(target, factory, variant.Name, data);
        // Outside connections belong to the selected transport network. Harbor quays
        // have no outside connection and never substitute an ordinary road portal.
        var objects = target.GetComponent<NetSubObjects>();
        if (objects?.m_SubObjects != null)
            objects.m_SubObjects = objects.m_SubObjects.Where(item => !item.m_RequireElevated && !(harbor && item.m_RequireOutsideConnection)).ToArray();
        return Task.CompletedTask;
    }

    // Keep the selected network's authored utilities. A highway, path or track
    // can lack one or both services supplied by the native road quay.
    private static void SupplyUtilities(NetGeometryPrefab target, TowerFactory factory, string name, HardcodedNumbers data)
    {
        var electricity = target.GetComponent<ElectricityConnection>();
        var water = target.GetComponent<WaterPipeConnection>();
        var addCable = electricity == null || !electricity.active;
        var addPipes = water == null || !water.active;
        if (!addCable && !addPipes)
            return;
        if (addCable)
        {
            electricity = target.AddOrGetComponent<ElectricityConnection>();
            electricity.active = true;
            electricity.m_Voltage = ElectricityConnection.Voltage.Low;
            electricity.m_Direction = Game.Net.FlowDirection.Both;
            electricity.m_Capacity = data.I32[Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[39]];
            electricity.m_RequireAll = electricity.m_RequireAny = electricity.m_RequireNone = Array.Empty<NetPieceRequirements>();
        }

        if (addPipes)
        {
            water = target.AddOrGetComponent<WaterPipeConnection>();
            water.active = true;
            water.m_FreshCapacity = water.m_SewageCapacity = data.I32[Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[40]];
            water.m_StormCapacity = Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[41];
        }

        var underground = target.AddOrGetComponent<UndergroundNetSections>();
        underground.active = true;
        var slots = new List<NetSectionInfo>(underground.m_Sections ?? Array.Empty<NetSectionInfo>());
        bool spaced = slots.Count == Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[42] && addCable && addPipes && name.StartsWith("QuayLarge", StringComparison.Ordinal);
        void Add(string sectionName, int height, bool storm = false)
        {
            if (!spaced && slots.Any(slot => slot.m_Section.name == sectionName))
                return;
            var slot = Boundary(factory.ResolveOriginal<NetSectionPrefab>(sectionName), false);
            slot.m_Offset = new float3(Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.F32[0], data.F32[height], Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.F32[1]);
            if (storm)
                slot.m_RequireNone = new[]
                {
                    NetPieceRequirements.Node,
                    NetPieceRequirements.Edge
                };
            slots.Add(slot);
        }

        if (addPipes)
            Add("Sewage Pipe Section 1.5", Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[43]);
        if (spaced)
            Add("Pipeline Spacing Section 1", Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[44]);
        if (addCable)
            Add("Ground Cable Section 1", Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[45]);
        if (spaced)
            Add("Pipeline Spacing Section 1", Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[46]);
        if (addPipes)
            Add("Water Pipe Section 1", Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[47]);
        if (spaced)
            Add("Pipeline Spacing Section 1", Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[48], true);
        if (addPipes)
            Add("Stormwater Pipe Section 1.5", Numeric_Types_Quay_QuayBridgeGenerator_cs.Values.I32[49], true);
        underground.m_Sections = slots.ToArray();
    }

    private static bool TerrainSide(NetSectionInfo section)
    {
        var name = section.m_Section.name;
        return SectionNames.IsSide(name) || name == "BikeSideSection 0" || name == "Invisible Edge Section 0";
    }

    private static NetSectionInfo Boundary(NetSectionPrefab side, bool invert) => new()
    {
        m_Section = side,
        m_Invert = invert,
        m_Offset = float3.zero,
        m_RequireAll = Array.Empty<NetPieceRequirements>(),
        m_RequireAny = Array.Empty<NetPieceRequirements>(),
        m_RequireNone = Array.Empty<NetPieceRequirements>()
    };
    internal override bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant, List<PrefabBase> created)
    {
        var dependencies = new List<PrefabID>();
        if (!variant.IsRoad)
        {
            var bike = variant.Name.StartsWith("QuaySmallWithBikeLanes", StringComparison.Ordinal);
            var wide = variant.Name.StartsWith("QuaySmallWide", StringComparison.Ordinal);
            dependencies.Add(new PrefabID("NetSectionPrefab", SideName(variant)));
            dependencies.Add(new PrefabID("NetSectionPrefab", bike ? "PavementPathWithBikeSection 8" : wide ? "Pavement Path Section 8" : "Pavement Path Section 3"));
            if (bike)
                dependencies.Add(new PrefabID("NetSectionPrefab", "PavementPathBikeSection 0"));
            dependencies.Add(new PrefabID("AggregateNetPrefab", "Pathway"));
            dependencies.Add(new PrefabID("GroupPrefab", "QuayStyle" + Series(variant)));
            dependencies.Add(new PrefabID("ServicePrefab", "Landscaping"));
            dependencies.Add(new PrefabID("UIAssetCategoryPrefab", bike ? "BikePaths" : "PiersAndQuays"));
        }

        var requirements = variant.Name == "HarborQuay01" ? new[]
        {
            new PrefabID("FeaturePrefab", "TransportationWater"),
            new PrefabID("DevTreeNodePrefab", "HarborNode")
        }

        : new[]
        {
            new PrefabID("FeaturePrefab", "Pathways")
        };
        return MovableUnlockInputs.Apply(target, _report, created, dependencies.ToArray(), requirements, Array.Empty<PrefabID>(), variant.IsRoad);
    }
}

// Embedded numerical arrays: Types_Quay_QuayBridgeGenerator_cs
internal static class Numeric_Types_Quay_QuayBridgeGenerator_cs
{
    static Numeric_Types_Quay_QuayBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_Quay_QuayBridgeGenerator_cs");
}
