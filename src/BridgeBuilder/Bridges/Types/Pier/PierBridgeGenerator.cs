using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Colossal.Mathematics;
using Colossal.PSI.Common;
using CS2Mods.Shared.Infrastructure;
using Game.Economy;
using Game.Prefabs;
using Unity.Mathematics;

namespace BridgeBuilder.Bridges;

internal sealed class PierBridgeGenerator : BridgeGeneratorBase
{
    internal PierBridgeGenerator(string styleId, ExportReport report, TowerFactory? towers)
        : base(report, towers) => StyleId = styleId;
    internal override string StyleId { get; }
    protected override bool HasRecordedConstruction => true;

    // Embedded numerical arrays: Types_Pier_PierBridgeGenerator_cs
    private static HardcodedNumbers Data => HardcodedNumbers.Load("Types_Pier_PierBridgeGenerator_cs");

    internal static string Prototype(string name) => name switch
    {
        "Ferry Pier" => "FerryPier",
        "Fishing Pier" => "FishingPier",
        "Oil Pier" => "OilPier",
        _ when name.StartsWith("LeisurePier01", StringComparison.Ordinal) => "Pier",
        _ when name.StartsWith("LeisurePier02", StringComparison.Ordinal) => "LeisurePier02",
        _ when name.StartsWith("LeisurePier03", StringComparison.Ordinal) => "LeisurePier03",
        _ when name.StartsWith("LeisurePier04", StringComparison.Ordinal) => "LeisurePier04",
        _ => throw new ArgumentException("Unknown pier prototype: " + name, nameof(name))
    };

    // Translate the complete assembly once. The centre strip excludes both
    // pavements and both edges. Rigid service equipment needs its native footprint.
    internal static float StructureShift(BridgeStyleVariant variant, float width, bool functional)
    {
        var delta = (width - variant.StructureWidth) / 2f;
        return functional ? Math.Max(0f, delta) : delta;
    }
    internal static string? BottomSource(string name) => Prototype(name) switch
    {
        "LeisurePier04" => null,
        "Pier" or "FishingPier" => "LeisurePier01Pavement01 Section 3",
        _ => "LeisurePier02Pavement01 Section 3"
    };

    internal static (int Pairs, float Width) BottomLayout(BridgeStyleVariant variant, float packedWidth)
    {
        var inside = packedWidth - (variant.StructureWidth - variant.RoadWidth);
        var pairs = Math.Max(1, (int)Math.Round(inside / (2f * Data.F32[9])));
        return (pairs, inside / (2 * pairs));
    }

    internal static float SupportShift(float width, float extent) => width / 2f - extent;
    internal static float PipeTranslation(float centre, float bias) => centre + 2f * bias;

    internal static float ServiceCentre(BridgeStyleVariant variant, float shift) =>
        (variant.RoadWidth - Data.F32[9]) / 2f + shift;

    internal static IEnumerable<BridgeStyleVariant> Variants(bool includeDlc)
    {
        var f = Data.F32;
        foreach (var family in new[] { "LeisurePier01", "LeisurePier02", "LeisurePier03", "LeisurePier04" })
        {
            var builtin = family == "LeisurePier01";
            if (!builtin && !includeDlc) yield break;
            foreach (var size in new[] { "Small", "Medium", "Large" })
            {
                var width = size == "Small" ? f[9] : size == "Medium" ? f[23] : f[24];
                var edge = family switch
                {
                    "LeisurePier04" => size == "Large" ? f[9] : f[4],
                    "LeisurePier01" => size == "Large" ? f[25] : f[26],
                    _ => size == "Large" ? f[25] : f[27]
                };
                yield return new BridgeStyleVariant(family + size + "01", false,
                    "Media/Game/Icons/" + family + size + ".svg",
                    builtin ? BridgePrototypeSource.RecordedBaseGame : BridgePrototypeSource.RecordedPorts,
                    width, width + 2f * edge);
            }
        }
        yield return new BridgeStyleVariant("Ferry Pier", false, "Media/Game/Icons/LeisurePier02Large.svg", BridgePrototypeSource.RecordedPorts, f[24], f[28]);
        yield return new BridgeStyleVariant("Fishing Pier", false, "Media/Game/Icons/FishingPier.svg", BridgePrototypeSource.RecordedPorts, f[24], f[29]);
        yield return new BridgeStyleVariant("Oil Pier", false, "Media/Game/Icons/OilPier.svg", BridgePrototypeSource.RecordedPorts, f[24], f[30]);
    }

    internal override bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant, List<PrefabBase> created)
    {
        var dependencies = new List<PrefabID>
        {
            new("ServicePrefab", "Landscaping"),
            new("AggregateNetPrefab", "Pathway")
        };
        var industry = variant.Name is "Fishing Pier" or "Oil Pier";
        if (!industry) dependencies.Add(new PrefabID("UIAssetCategoryPrefab",
            variant.Name == "Ferry Pier" ? "Pathways" : "PiersAndQuays"));
        var parts = Parts(variant.Name);
        dependencies.Add(new PrefabID("NetSectionPrefab", parts.Side));
        dependencies.Add(new PrefabID("BuildingExtensionPrefab", parts.Head));
        if (parts.Pillar != null) dependencies.Add(new PrefabID("StaticObjectPrefab", parts.Pillar));
        if (parts.Host != null)
        {
            dependencies.Add(new PrefabID("BuildingPrefab", parts.Host));
            dependencies.Add(new PrefabID("WaterwayPrefab", variant.Name == "Oil Pier" ? "Pier Seaway" : "Pier Boatway"));
        }
        return MovableUnlockInputs.Apply(target, _report, created, dependencies.ToArray(),
            industry ? new[] { new PrefabID("FeaturePrefab", "IntroListCompleted") } : Array.Empty<PrefabID>(),
            Array.Empty<PrefabID>(), false);
    }

    private static (string Side, string Head, string? Pillar, string? Host, string? Berth) Parts(string name)
    {
        switch (name)
        {
            case "Ferry Pier": return ("Ferry Pier Side Section", "Ferry Pier Head", "Pier02Pillar02", "FerryTerminal01", "Ferry Pier Berth");
            case "Fishing Pier": return ("Fishing Pier Side Section 0", "FishingPierHeadLarge", "Pier01Pillar02", "Aquaculture Area Placeholder -Water", "Fishing Berth");
            case "Oil Pier": return ("Oil Pier Side Section 0", "IndustrialOilOffshorePierHead01", "Pier02Pillar02", "Offshore Oil Industry Placeholder", "IndustrialOilOffshorePierBerth01");
        }
        var family = name.Substring(0, "LeisurePier01".Length);
        var size = name.Substring(family.Length, name.Length - family.Length - "01".Length);
        var widePillar = size == "Large" || (family == "LeisurePier01" && size == "Medium");
        return (family + (size == "Large" ? "Side02" : "Side01") + " Section 0", family + "Head" + size,
            family == "LeisurePier04" ? null : family.Substring("Leisure".Length) + (widePillar ? "Pillar02" : "Pillar01"), null, null);
    }

    protected override float? PrepareRecordedDeck(NetGeometryPrefab target, BridgeStyleVariant variant,
        TowerFactory factory)
    {
        var parts = Parts(variant.Name);
        // Filter only the transport deck. Native sides carry their own fence or curb.
        RemoveDeckRailings(target, StyleId);
        target.m_Sections = WithNativeSides(target.m_Sections,
            SideSection(factory, parts.Side, target.name), BridgeRoadGeneration.Find(target)?.SurfaceHeight ?? 0f);
        return variant.StructureWidth;
    }

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant,
        TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        var n = Data;
        var f = n.F32;
        var surface = BridgeRoadGeneration.Find(target)?.SurfaceHeight ?? 0f;
        var parts = Parts(variant.Name);
        var functional = parts.Host != null;
        var existing = target.GetComponent<Bridge>();
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.active = true;
        bridge.m_BuildStyle = BridgeBuildStyle.Elevated;
        bridge.m_SegmentLength = functional ? f[0] : 0f;
        bridge.m_CanCurve = true;
        bridge.m_Hanging = 0f;
        bridge.m_AllowMinimalLength = functional;
        bridge.m_FixedSegments = Array.Empty<FixedNetSegmentInfo>();
        bridge.m_WaterFlow = BridgeWaterFlow.Any;
        if (existing == null) bridge.m_ElevationOnWater = f[22];
        var placeable = target.AddOrGetComponent<PlaceableNet>();
        placeable.m_ElevationRange = new Bounds1(0f, f[1]);
        placeable.m_AllowParallelMode = true;
        placeable.m_AllowMirror = false;
        placeable.m_DisableZoneOverlay = false;
        placeable.m_UndergroundPrefab = null;
        placeable.m_XPReward = n.I32[0];
        target.AddOrGetComponent<ServiceObject>().m_Service = factory.ResolveOriginal<ServicePrefab>("Landscaping");
        target.AddOrGetComponent<ObjectAchievementComponent>().m_Achievements = new[]
        {
            new ObjectAchievementComponent.ObjectAchievementSetup { m_ID = new AchievementId(n.I32[1]), m_AbsoluteCounter = true }
        };
        if (!variant.Source.IsBaseGame)
        {
            target.AddOrGetComponent<ContentPrerequisite>().m_ContentPrerequisite = factory.ResolveOriginal<ContentPrefab>("BridgesAndPorts");
            target.AddOrGetComponent<AssetPackItem>().m_Packs = new[] { factory.ResolveOriginal<AssetPackPrefab>("BridgesAndPorts_AssetPack") };
        }
        if (target is PathwayPrefab) target.m_AggregateType = factory.ResolveOriginal<AggregateNetPrefab>("Pathway");
        var halfDelta = StructureShift(variant, targetWidth, functional);
        if (functional)
            await AddServiceLayersAsync(target, factory, variant, ServiceCentre(variant, halfDelta), surface);

        var bottom = BottomSource(variant.Name);
        if (bottom != null)
            await AddBottomAsync(target, factory, bottom, variant, targetWidth, surface);

        var attachments = target.AddOrGetComponent<NetSubObjects>();
        var objects = (attachments.m_SubObjects ?? Array.Empty<NetSubObjectInfo>())
            .Where(item => item != null && !item.m_RequireElevated).ToList();
        if (parts.Pillar != null)
        {
            // The wide assemblies cannot contract through their centre braces.
            var narrowRound = parts.Pillar == "Pier03Pillar02" && targetWidth < f[24];
            var support = narrowRound ? "Pier03Pillar01"
                : functional && targetWidth < f[23]
                    ? (parts.Pillar == "Pier01Pillar02" ? "Pier01Pillar01" : "Pier02Pillar01")
                    : parts.Pillar;
            var pillar = factory.ResolveOriginal<StaticObjectPrefab>(support);
            var y = support.StartsWith("Pier01", StringComparison.Ordinal) ? f[2] : f[3];
            var pair = narrowRound || variant.Name is "LeisurePier02Medium01" or "LeisurePier03Medium01";
            var extent = pillar.m_Meshes.Max(slot =>
            {
                var bounds = ((RenderPrefab)slot.m_Mesh).bounds;
                return math.max(math.abs(bounds.min.x), math.abs(bounds.max.x)) + math.abs(slot.m_Position.x);
            });
            var shift = SupportShift(targetWidth, extent);
            if (!pair)
                pillar = await FitObjectAsync(factory, pillar, target.name, targetWidth, shift);
            foreach (var placement in new[] { NetObjectPlacement.Node, NetObjectPlacement.EdgeMiddle })
            {
                void Support(float x) => objects.Add(new NetSubObjectInfo
                {
                    m_Object = pillar, m_Position = new float3(x, y + surface, 0f), m_Placement = placement,
                    m_Spacing = placement == NetObjectPlacement.Node ? 0f : f[6], m_RequireElevated = true
                });
                if (pair)
                {
                    Support(shift);
                    Support(-shift);
                }
                else Support(0f);
            }
        }
        bool oil = variant.Name == "Oil Pier";
        var head = factory.ResolveOriginal<BuildingExtensionPrefab>(parts.Head);
        head = await FitObjectAsync(factory, head, target.name, targetWidth,
            oil ? halfDelta : StructureShift(variant, targetWidth, false), oil);
        objects.Add(new NetSubObjectInfo
        {
            m_Object = head,
            m_Position = new float3(0f, surface + (oil ? f[7] : functional || parts.Pillar == null ? f[8] : 0f), 0f),
            m_Placement = NetObjectPlacement.Node, m_RequireElevated = true, m_RequireDeadEnd = true
        });
        if (parts.Host != null)
        {
            var berth = factory.ResolveOriginal<StaticObjectPrefab>(parts.Berth!);
            if (oil) berth = await FitObjectAsync(factory, berth, target.name, targetWidth, halfDelta, true);
            AddService(target, factory, objects, parts.Host, berth, variant.Name, halfDelta, f, surface);
        }
        attachments.m_SubObjects = objects.ToArray();
    }

    private static float[] ObjectWeights(string name) => name switch
    {
        "Pier01Bottom300cm Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01Bottom300cm").F32,
        "Pier01BottomEnding300cm Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01BottomEnding300cm").F32,
        "Pier01BottomIntersectionMiddle300cm Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01BottomIntersectionMiddle300cm").F32,
        "Pier02Bottom300cm Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02Bottom300cm").F32,
        "Pier02BottomEnding300cm Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02BottomEnding300cm").F32,
        "Pier02BottomIntersectionMiddle300cm Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02BottomIntersectionMiddle300cm").F32,
        "LeisurePier01HeadLarge01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadLarge01").F32,
        "LeisurePier01HeadLarge01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadLarge01_LOD1").F32,
        "LeisurePier01HeadLargeFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadLargeFence01").F32,
        "LeisurePier01HeadLargeFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadLargeFence01_LOD1").F32,
        "LeisurePier01HeadLargePavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadLargePavement01").F32,
        "LeisurePier01HeadLargePavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadLargePavement01_LOD1").F32,
        "LeisurePier01HeadMediumFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadMediumFence01").F32,
        "LeisurePier01HeadMediumFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadMediumFence01_LOD1").F32,
        "LeisurePier01HeadMediumPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadMediumPavement01").F32,
        "LeisurePier01HeadMediumPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadMediumPavement01_LOD1").F32,
        "LeisurePier01HeadSmallFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadSmallFence01").F32,
        "LeisurePier01HeadSmallFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadSmallFence01_LOD1").F32,
        "LeisurePier01HeadSmallPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadSmallPavement01").F32,
        "LeisurePier01HeadSmallPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier01HeadSmallPavement01_LOD1").F32,
        "LeisurePier02HeadLarge01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadLarge01").F32,
        "LeisurePier02HeadLarge01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadLarge01_LOD1").F32,
        "LeisurePier02HeadLargeFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadLargeFence01").F32,
        "LeisurePier02HeadLargeFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadLargeFence01_LOD1").F32,
        "LeisurePier02HeadLargeFence01_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadLargeFence01_LOD2").F32,
        "LeisurePier02HeadLargePavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadLargePavement01").F32,
        "LeisurePier02HeadLargePavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadLargePavement01_LOD1").F32,
        "LeisurePier02HeadMediumFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadMediumFence01").F32,
        "LeisurePier02HeadMediumFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadMediumFence01_LOD1").F32,
        "LeisurePier02HeadMediumPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadMediumPavement01").F32,
        "LeisurePier02HeadMediumPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadMediumPavement01_LOD1").F32,
        "LeisurePier02HeadSmallFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadSmallFence01").F32,
        "LeisurePier02HeadSmallFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadSmallFence01_LOD1").F32,
        "LeisurePier02HeadSmallPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadSmallPavement01").F32,
        "LeisurePier02HeadSmallPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier02HeadSmallPavement01_LOD1").F32,
        "LeisurePier03HeadLargeFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadLargeFence01").F32,
        "LeisurePier03HeadLargeFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadLargeFence01_LOD1").F32,
        "LeisurePier03HeadLargeFence01_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadLargeFence01_LOD2").F32,
        "LeisurePier03HeadLargePavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadLargePavement01").F32,
        "LeisurePier03HeadLargePavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadLargePavement01_LOD1").F32,
        "LeisurePier03HeadMediumFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadMediumFence01").F32,
        "LeisurePier03HeadMediumFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadMediumFence01_LOD1").F32,
        "LeisurePier03HeadMediumFence01_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadMediumFence01_LOD2").F32,
        "LeisurePier03HeadMediumPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadMediumPavement01").F32,
        "LeisurePier03HeadMediumPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadMediumPavement01_LOD1").F32,
        "LeisurePier03HeadSmallFence01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadSmallFence01").F32,
        "LeisurePier03HeadSmallFence01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadSmallFence01_LOD1").F32,
        "LeisurePier03HeadSmallFence01_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadSmallFence01_LOD2").F32,
        "LeisurePier03HeadSmallPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadSmallPavement01").F32,
        "LeisurePier03HeadSmallPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier03HeadSmallPavement01_LOD1").F32,
        "LeisurePier04HeadLarge01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadLarge01").F32,
        "LeisurePier04HeadLarge01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadLarge01_LOD1").F32,
        "LeisurePier04HeadLargePavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadLargePavement01").F32,
        "LeisurePier04HeadLargePavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadLargePavement01_LOD1").F32,
        "LeisurePier04HeadMedium01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadMedium01").F32,
        "LeisurePier04HeadMedium01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadMedium01_LOD1").F32,
        "LeisurePier04HeadMediumPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadMediumPavement01").F32,
        "LeisurePier04HeadMediumPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadMediumPavement01_LOD1").F32,
        "LeisurePier04HeadSmall01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadSmall01").F32,
        "LeisurePier04HeadSmall01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadSmall01_LOD1").F32,
        "LeisurePier04HeadSmallPavement01 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadSmallPavement01").F32,
        "LeisurePier04HeadSmallPavement01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_LeisurePier04HeadSmallPavement01_LOD1").F32,
        "IndustrialOilOffshorePierPipes300cm Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierPipes300cm").F32,
        "IndustrialOilOffshorePierPipes300cm_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierPipes300cm_LOD1").F32,
        "IndustrialOilOffshorePierPipes300cm_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierPipes300cm_LOD2").F32,
        "IndustrialOilOffshorePierPipesIntersection300cm Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierPipesIntersection300cm").F32,
        "IndustrialOilOffshorePierPipesIntersection300cm_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierPipesIntersection300cm_LOD1").F32,
        "IndustrialOilOffshorePierPipesIntersection300cm_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierPipesIntersection300cm_LOD2").F32,
        "IndustrialOilOffshorePierHead01 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierHead01").F32,
        "IndustrialOilOffshorePierHead01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierHead01_LOD1").F32,
        "IndustrialOilOffshorePierHead01_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierHead01_LOD2").F32,
        "IndustrialOilOffshorePierBerth01 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierBerth01").F32,
        "IndustrialOilOffshorePierBerth01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierBerth01_LOD1").F32,
        "IndustrialOilOffshorePierBerth01_LOD2 Mesh" => HardcodedNumbers.Load("Types_Pier_IndustrialOilOffshorePierBerth01_LOD2").F32,
        "Pier01Pillar01 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01Pillar01").F32,
        "Pier01Pillar01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01Pillar01_LOD1").F32,
        "Pier01Pillar02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01Pillar02").F32,
        "Pier01Pillar02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01Pillar02_LOD1").F32,
        "Pier01PillarBase01 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarBase01").F32,
        "Pier01PillarBase01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarBase01_LOD1").F32,
        "Pier01PillarBase02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarBase02").F32,
        "Pier01PillarBase02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarBase02_LOD1").F32,
        "Pier01PillarTop01 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarTop01").F32,
        "Pier01PillarTop01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarTop01_LOD1").F32,
        "Pier01PillarTop02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarTop02").F32,
        "Pier01PillarTop02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier01PillarTop02_LOD1").F32,
        "Pier02Pillar02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02Pillar02").F32,
        "Pier02Pillar02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02Pillar02_LOD1").F32,
        "Pier02PillarBase02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02PillarBase02").F32,
        "Pier02PillarBase02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02PillarBase02_LOD1").F32,
        "Pier02PillarTop01 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02PillarTop01").F32,
        "Pier02PillarTop01_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02PillarTop01_LOD1").F32,
        "Pier02PillarTop02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02PillarTop02").F32,
        "Pier02PillarTop02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier02PillarTop02_LOD1").F32,
        "Pier03Pillar02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier03Pillar02").F32,
        "Pier03Pillar02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier03Pillar02_LOD1").F32,
        "Pier03PillarBase02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier03PillarBase02").F32,
        "Pier03PillarBase02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier03PillarBase02_LOD1").F32,
        "Pier03PillarTop02 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier03PillarTop02").F32,
        "Pier03PillarTop02_LOD1 Mesh" => HardcodedNumbers.Load("Types_Pier_Pier03PillarTop02_LOD1").F32,
        _ => throw new InvalidOperationException("Unknown pier object mesh: " + name)
    };

    private async Task<T> FitObjectAsync<T>(TowerFactory factory, T source,
        string owner, float targetWidth, float halfDelta, bool oil = false) where T : ObjectGeometryPrefab
    {
        if (halfDelta == 0f || source.name == "Pier03Pillar01") return source;
        var name = TowerPrefabNaming.ForBridge(StyleId, targetWidth, owner, source.name, true);
        var fitted = (T)source.Clone(name);
        factory.AdoptMovableSections(new[] { fitted });
        var slots = source.m_Meshes;
        fitted.m_Meshes = new ObjectMeshInfo[slots.Length];
        for (var index = 0; index < slots.Length; index++)
        {
            var slot = slots[index];
            var root = (RenderPrefab)slot.m_Mesh;
            var copy = fitted.m_Meshes[index] = new ObjectMeshInfo
            {
                m_Position = slot.m_Position, m_Rotation = slot.m_Rotation,
                m_IsPlaceholder = slot.m_IsPlaceholder, m_RequireState = slot.m_RequireState,
                m_Mesh = root
            };
            // The small square post and footing stay centred under the extending cap.
            if (source.name == "Pier02Pillar01" && root.name != "Pier02PillarTop01 Mesh") continue;
            var levels = BridgeLodSources.Levels(root, requiredChildren: oil ? 2 : 1);
            var renders = new RenderPrefab[levels.Length];
            for (var i = 0; i < levels.Length; i++)
            {
                var level = levels[i];
                var weights = ObjectWeights(level.name);
                if (level.meshCount != 1 || level.vertexCount != weights.Length)
                    throw new InvalidOperationException("Unexpected pier object layout: " + level.name);
                var renderName = name + "_Mesh" + index + (i == 0 ? "" : "_LOD" + i);
                var bounds = level.bounds;
                bounds.min.x -= halfDelta;
                bounds.max.x += halfDelta;
                // The berth origin moves outward with its host. Only the inboard
                // crossover ends travel relative to it, by -2d in mesh space.
                if (oil && source is not BuildingExtensionPrefab)
                {
                    bounds.min.x -= halfDelta;
                    bounds.max.x -= halfDelta;
                }
                renders[i] = await factory.CreateRecordedRenderAsync(level, renderName, halfDelta,
                    new[] { weights }, placementBounds: bounds);
            }
            BindLevels(root, renders);
            copy.m_Mesh = renders[0];
        }
        return fitted;
    }

    // Native vertex matching has three non-median slots per side. A highway
    // shoulder already uses all three. Packing a second triple on opposite
    // sides in reverse order gives different anchors at the two bend halves.
    // Leave the road in charge of matching and deform the full side with it.
    private static NetSectionPrefab SideSection(TowerFactory factory, string id, string owner)
    {
        var source = factory.ResolveOriginal<NetSectionPrefab>(id);
        var section = (NetSectionPrefab)source.Clone(owner + "_PierSide");
        factory.AdoptMovableSections(new[] { section });
        section.m_Pieces = source.m_Pieces.Select((slot, index) =>
        {
            var original = slot.m_Piece;
            if (!slot.m_RequireAll.Contains(NetPieceRequirements.Elevated) ||
                !original.TryGet<MatchPieceVertices>(out _)) return slot;
            var piece = (NetPiecePrefab)original.Clone(owner + "_PierSidePiece" + index);
            factory.AdoptMovableSections(new[] { piece });
            piece.Remove<MatchPieceVertices>();
            return new NetPieceInfo
            {
                m_Piece = piece, m_Offset = slot.m_Offset, m_RequireAll = slot.m_RequireAll,
                m_RequireAny = slot.m_RequireAny, m_RequireNone = slot.m_RequireNone
            };
        }).ToArray();
        return section;
    }

    // Match the outer occurrences of the native pier. Native composition
    // packs them around the selected deck and switches pieces at transitions.
    internal static NetSectionInfo[] WithNativeSides(NetSectionInfo[] deck, NetSectionPrefab side, float surface)
    {
        NetSectionInfo Edge(bool invert) => new NetSectionInfo
        {
            m_Section = side, m_Invert = invert, m_Offset = new float3(0f, surface, 0f),
            m_RequireAll = Array.Empty<NetPieceRequirements>(),
            m_RequireAny = Array.Empty<NetPieceRequirements>(),
            m_RequireNone = new[] { NetPieceRequirements.DeadEnd }
        };
        var sections = new NetSectionInfo[deck.Length + 2];
        sections[0] = Edge(true);
        // The road clone owns these occurrences. Keep its lanes and width but
        // never render the highway slab behind a pier bottom or continuous slope.
        foreach (var slot in deck)
        {
            if (slot == null) continue;
            slot.m_HiddenLayers |= NetPieceLayerMask.Bottom;
            // As on the native pier, only the head supplies pavement at a dead end.
            // Keep any existing exclusions, including those on custom roads.
            var excluded = slot.m_RequireNone ?? Array.Empty<NetPieceRequirements>();
            if (!excluded.Contains(NetPieceRequirements.DeadEnd))
                slot.m_RequireNone = excluded.Append(NetPieceRequirements.DeadEnd).ToArray();
        }
        Array.Copy(deck, 0, sections, 1, deck.Length);
        sections[sections.Length - 1] = Edge(false);
        return sections;
    }

    // Keep both banks equal so the existing service origins stay on the centreline.
    private static async Task AddBottomAsync(NetGeometryPrefab target, TowerFactory factory,
        string sourceName, BridgeStyleVariant variant, float packedWidth, float surface)
    {
        var (pairs, width) = BottomLayout(variant, packedWidth);
        var owner = target.name + "_PierBottom";
        var source = factory.ResolveOriginal<NetSectionPrefab>(sourceName);
        var bottom = UnityEngine.ScriptableObject.CreateInstance<NetSectionPrefab>();
        bottom.name = owner;
        factory.AdoptMovableSections(new[] { bottom });
        var pieces = new Dictionary<NetPiecePrefab, NetPiecePrefab>();
        var slots = new List<NetPieceInfo>();
        foreach (var slot in source.m_Pieces)
        {
            var original = slot.m_Piece;
            if (original.m_Layer != NetPieceLayer.Bottom) continue;
            if (!pieces.TryGetValue(original, out var piece))
            {
                var weights = ObjectWeights(original.name);
                var scale = Enumerable.Repeat(1f / original.m_Width, weights.Length).ToArray();
                piece = await factory.CreateRecordedRenderAsync(original, owner + "Piece" + pieces.Count,
                    width - original.m_Width, new[] { weights }, new[] { scale });
                piece.m_Layer = NetPieceLayer.Bottom;
                piece.m_Width = width;
                piece.m_WidthOffset = original.m_WidthOffset;
                piece.m_Length = original.m_Length;
                piece.m_HeightRange = original.m_HeightRange;
                piece.m_SurfaceHeights = original.m_SurfaceHeights;
                piece.m_NodeOffset = original.m_NodeOffset;
                piece.m_SideConnectionOffset = original.m_SideConnectionOffset;
                pieces.Add(original, piece);
            }
            slots.Add(new NetPieceInfo
            {
                m_Piece = piece, m_Offset = slot.m_Offset, m_RequireAll = slot.m_RequireAll,
                m_RequireAny = slot.m_RequireAny, m_RequireNone = slot.m_RequireNone
            });
        }
        bottom.m_Pieces = slots.ToArray();
        var overhead = target.AddOrGetComponent<OverheadNetSections>();
        var sections = new List<NetSectionInfo>(overhead.m_Sections ?? Array.Empty<NetSectionInfo>());
        NetSectionInfo Strip(bool invert) => new NetSectionInfo
        {
            m_Section = bottom, m_Invert = invert, m_Offset = new float3(0f, surface, 0f),
            m_RequireAll = Array.Empty<NetPieceRequirements>(), m_RequireAny = Array.Empty<NetPieceRequirements>(),
            m_RequireNone = new[] { NetPieceRequirements.DeadEnd }
        };
        for (var i = 0; i < pairs; i++)
        {
            sections.Insert(0, Strip(true));
            sections.Add(Strip(false));
        }
        overhead.m_Sections = sections.ToArray();
        overhead.active = true;
    }

    // Only service fittings use zero-width layers. The main network owns both sides.
    private static async Task AddServiceLayersAsync(NetGeometryPrefab target, TowerFactory factory,
        BridgeStyleVariant variant, float centre, float surface)
    {
        var overhead = target.AddOrGetComponent<OverheadNetSections>();
        var sections = new List<NetSectionInfo>(overhead.m_Sections ?? Array.Empty<NetSectionInfo>());
        var pieces = new Dictionary<NetPiecePrefab, NetPiecePrefab>();
        var owner = target.name + "_Pier";

        async Task<NetSectionPrefab> Layer(string id, string role, bool pipes = false)
        {
            var source = factory.ResolveOriginal<NetSectionPrefab>(id);
            var layer = (NetSectionPrefab)source.Clone(owner + role);
            factory.AdoptMovableSections(new[] { layer });
            var slots = new List<NetPieceInfo>();
            foreach (var slot in source.m_Pieces)
            {
                var original = slot.m_Piece;
                if (original.m_Layer == NetPieceLayer.Bottom) continue;
                var pipe = original.name is "IndustrialOilOffshorePierPipes300cm Mesh"
                    or "IndustrialOilOffshorePierPipesIntersection300cm Mesh";
                if (pipes != pipe) continue;
                if (!pieces.TryGetValue(original, out var piece))
                {
                    var name = owner + "Piece" + pieces.Count;
                    if (pipe) piece = await PositionPipeAsync(factory, original, name, centre);
                    else
                    {
                        piece = (NetPiecePrefab)original.Clone(name);
                        factory.AdoptMovableSections(new[] { piece });
                    }
                    piece.m_Width = 0f;
                    piece.m_WidthOffset = 0f;
                    piece.m_NodeOffset = 0f;
                    piece.m_SideConnectionOffset = default;
                    pieces.Add(original, piece);
                }
                slots.Add(new NetPieceInfo
                {
                    m_Piece = piece, m_Offset = slot.m_Offset, m_RequireAll = slot.m_RequireAll,
                    m_RequireAny = slot.m_RequireAny,
                    // The mirrored runs are always outboard. A donor's overhead
                    // median index must not suppress either of them.
                    m_RequireNone = pipes
                        ? slot.m_RequireNone.Where(r => r != NetPieceRequirements.Median).ToArray()
                        : slot.m_RequireNone
                });
            }
            if (pipes && slots.Count != 2) throw new InvalidOperationException("Unexpected oil pier pipe layers.");
            layer.m_Pieces = slots.ToArray();
            return layer;
        }

        void Place(NetSectionPrefab layer, float x, bool pipes = false, bool median = false)
        {
            void Add(bool end) => sections.Add(new NetSectionInfo
            {
                m_Section = layer, m_Invert = x < 0f, m_Median = median,
                m_Offset = new float3(pipes ? 0f : x, surface, 0f),
                m_RequireAll = end ? new[] { NetPieceRequirements.DeadEnd } : Array.Empty<NetPieceRequirements>(),
                m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = new[] { end ? NetPieceRequirements.AbruptEnd : NetPieceRequirements.DeadEnd },
                // The head owns all visible terminal geometry. Keep the private
                // service lane without overlaying the elevated road.
                m_HiddenLayers = end ? (NetPieceLayerMask)(-1)
                    : pipes ? default : NetPieceLayerMask.Surface
            });
            Add(false);
            Add(true);
        }

        var suffix = variant.Name == "Ferry Pier" ? "" : " 3";
        var pavement = variant.Name + " Pavement Section" + suffix;
        var walkway = await Layer(pavement, "Pavement");
        var service = await Layer(variant.Name + " Median Section" + suffix, "Service");
        Place(walkway, -centre);
        if (variant.Name == "Ferry Pier")
        {
            // Lamps and lifebuoys belong to both walks. The benches and bin
            // belong to a single median, independent of the fitted width.
            Place(service, 0f, median: true);
            Place(walkway, centre);
        }
        else Place(service, centre);
        if (variant.Name == "Oil Pier")
        {
            var pipes = await Layer(pavement, "Pipes", true);
            // Keep both network origins on the deck. Mirror the complete displaced
            // mesh, including its bounds, instead of moving a zero-width origin off it.
            Place(pipes, -centre, true);
            Place(pipes, centre, true);
        }
        overhead.m_Sections = sections.ToArray();
        overhead.active = true;
    }

    private static async Task<NetPiecePrefab> PositionPipeAsync(TowerFactory factory, NetPiecePrefab source, string name, float centre)
    {
        var levels = BridgeLodSources.Levels(source, requiredChildren: 2);
        var renders = new RenderPrefab[levels.Length];
        for (var i = 0; i < levels.Length; i++)
        {
            var level = levels[i];
            var weights = ObjectWeights(level.name);
            if (level.meshCount != 1 || level.vertexCount != weights.Length)
                throw new InvalidOperationException("Unexpected oil pipe layout: " + level.name);
            renders[i] = await factory.CreateRecordedRenderAsync(level, i == 0 ? name : name + "_LOD" + i,
                1f, new[] { weights.Select(bias => PipeTranslation(centre, bias)).ToArray() },
                renderType: i == 0 ? typeof(NetPiecePrefab) : typeof(RenderPrefab));
        }
        var piece = (NetPiecePrefab)renders[0];
        piece.AddOrGetComponent<AsymmetricPieceMesh>().m_Sideways = true;
        piece.m_Layer = source.m_Layer;
        piece.m_Length = source.m_Length;
        piece.m_HeightRange = source.m_HeightRange;
        piece.m_SurfaceHeights = source.m_SurfaceHeights;
        BindLevels(source, renders);
        return piece;
    }

    private static void BindLevels(RenderPrefab root, RenderPrefab[] renders)
    {
        var profile = root.GetComponent<LodProperties>();
        var lod = renders[0].AddComponent<LodProperties>();
        lod.m_LodMeshes = renders.Skip(1).ToArray();
        lod.m_Bias = profile.m_Bias;
        lod.m_ShadowBias = profile.m_ShadowBias;
    }

    private static void AddService(NetGeometryPrefab target, TowerFactory factory, List<NetSubObjectInfo> objects,
        string host, StaticObjectPrefab berthPrefab, string name, float halfDelta, float[] f, float surface)
    {
        var oil = name == "Oil Pier";
        var upgrade = target.AddOrGetComponent<ServiceUpgrade>();
        upgrade.m_Buildings = new[] { factory.ResolveOriginal<BuildingPrefab>(host) };
        upgrade.m_UpgradeCost = 0;
        upgrade.m_XPReward = 0;
        upgrade.m_MaxPlacementOffset = -1;
        upgrade.m_MaxPlacementDistance = 0f;
        upgrade.m_ForbidMultiple = false;

        var waterway = factory.ResolveOriginal<WaterwayPrefab>(oil ? "Pier Seaway" : "Pier Boatway");
        var auxiliary = target.AddOrGetComponent<AuxiliaryNets>();
        auxiliary.m_LinkEndOffsets = false;
        var ways = new List<AuxiliaryNetInfo>();
        foreach (var sign in new[] { -1f, 1f })
        {
            objects.Add(new NetSubObjectInfo
            {
                m_Object = berthPrefab,
                m_Position = new float3(sign * ((oil ? f[10] : f[11]) + halfDelta), surface + (oil ? f[12] : 0f), 0f),
                m_Rotation = new quaternion(0f, sign * f[13], 0f, sign < 0f ? f[13] : f[14]),
                m_Placement = NetObjectPlacement.EdgeMiddle, m_Spacing = oil ? f[15] : f[16]
            });
            ways.Add(new AuxiliaryNetInfo
            {
                m_Prefab = waterway, m_InvertWhen = sign < 0f ? NetInvertMode.RighthandTraffic : NetInvertMode.LefthandTraffic,
                m_Position = new float3(sign * ((oil ? f[17] : f[18]) + halfDelta), f[19], oil ? f[20] : f[18])
            });
        }
        auxiliary.m_AuxiliaryNets = ways.ToArray();

        if (name == "Ferry Pier") return;
        var connection = target.AddOrGetComponent<ResourceConnection>();
        connection.m_Resource = oil ? ResourceInEditor.Oil : ResourceInEditor.Fish;
        connection.m_ConnectionWarningNotification = factory.ResolveOriginal<NotificationIconPrefab>(
            oil ? "Oil Pipe Not Connected" : "Fishing Pier Not Connected");
        if (!oil) return;
        var underground = target.AddOrGetComponent<UndergroundNetSections>();
        var pipe = factory.ResolveOriginal<NetSectionPrefab>("Oil Pipe Section");
        underground.m_Sections = (underground.m_Sections ?? Array.Empty<NetSectionInfo>())
            .Where(section => section.m_Section != pipe).Append(new NetSectionInfo
            {
                m_Section = pipe, m_Offset = new float3(0f, f[21], 0f),
                m_RequireAll = Array.Empty<NetPieceRequirements>(), m_RequireAny = Array.Empty<NetPieceRequirements>(),
                m_RequireNone = new[] { NetPieceRequirements.DeadEnd }
            }).ToArray();
    }
}
