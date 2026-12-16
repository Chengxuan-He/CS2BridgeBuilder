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
    internal PierBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers) { }
    internal override string StyleId => "Pier";
    protected override bool HasRecordedConstruction => true;

    // Embedded numerical arrays: Types_Pier_PierBridgeGenerator_cs
    private static HardcodedNumbers Data => HardcodedNumbers.Load("Types_Pier_PierBridgeGenerator_cs");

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

    protected override Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant,
        TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        var n = Data;
        var f = n.F32;
        var parts = Parts(variant.Name);
        var functional = parts.Host != null;
        var existing = target.GetComponent<Bridge>();
        var bridge = target.AddOrGetComponent<Bridge>();
        bridge.active = true;
        bridge.m_BuildStyle = parts.Pillar == null ? BridgeBuildStyle.Raised : BridgeBuildStyle.Elevated;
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
        AddSections(target, factory, parts.Side, variant.Name, functional);

        var attachments = target.AddOrGetComponent<NetSubObjects>();
        var objects = (attachments.m_SubObjects ?? Array.Empty<NetSubObjectInfo>())
            .Where(item => item != null && !item.m_RequireElevated).ToList();
        if (parts.Pillar != null)
        {
            var pillar = factory.ResolveOriginal<StaticObjectPrefab>(parts.Pillar);
            var y = parts.Pillar.StartsWith("Pier01", StringComparison.Ordinal) ? f[2] : f[3];
            var pair = variant.Name is "LeisurePier02Medium01" or "LeisurePier03Medium01";
            var halfSpacing = variant.Name == "LeisurePier02Medium01" ? f[4] : f[5];
            foreach (var placement in new[] { NetObjectPlacement.Node, NetObjectPlacement.EdgeMiddle })
            {
                void Support(float x) => objects.Add(new NetSubObjectInfo
                {
                    m_Object = pillar, m_Position = new float3(x, y, 0f), m_Placement = placement,
                    m_Spacing = placement == NetObjectPlacement.Node ? 0f : f[6], m_RequireElevated = true
                });
                if (pair)
                {
                    var x = halfSpacing * targetWidth / variant.RoadWidth;
                    Support(x);
                    Support(-x);
                }
                else Support(0f);
            }
        }
        bool oil = variant.Name == "Oil Pier";
        objects.Add(new NetSubObjectInfo
        {
            m_Object = factory.ResolveOriginal<BuildingExtensionPrefab>(parts.Head),
            m_Position = new float3(0f, oil ? f[7] : functional || parts.Pillar == null ? f[8] : 0f, 0f),
            m_Placement = NetObjectPlacement.Node, m_RequireElevated = true, m_RequireDeadEnd = true
        });
        if (parts.Host != null)
            AddService(target, factory, objects, parts.Host, parts.Berth!, variant.Name, targetWidth, f);
        attachments.m_SubObjects = objects.ToArray();
        return Task.CompletedTask;
    }

    private static void AddSections(NetGeometryPrefab target, TowerFactory factory, string side, string name, bool functional)
    {
        var sections = new List<NetSectionInfo>();
        void Strip(string id, bool invert)
        {
            var section = factory.ResolveOriginal<NetSectionPrefab>(id);
            sections.Add(new NetSectionInfo
            {
                m_Section = section, m_Invert = invert, m_RequireAll = Array.Empty<NetPieceRequirements>(),
                m_RequireAny = Array.Empty<NetPieceRequirements>(), m_RequireNone = new[] { NetPieceRequirements.DeadEnd }
            });
            if (functional)
                sections.Add(new NetSectionInfo
                {
                    m_Section = section, m_Invert = invert, m_RequireAll = new[] { NetPieceRequirements.DeadEnd },
                    m_RequireAny = Array.Empty<NetPieceRequirements>(), m_RequireNone = new[] { NetPieceRequirements.AbruptEnd },
                    m_HiddenLayers = (NetPieceLayerMask)(-1)
                });
        }

        // Keep the selected carriageway intact. The functional pier's original pavement and
        // service lane flank it, with the outer side sections retaining the native end conditions.
        var suffix = name == "Ferry Pier" ? "" : " 3";
        Strip(side, true);
        if (functional) Strip(name + " Pavement Section" + suffix, true);
        sections.AddRange(target.m_Sections);
        if (functional) Strip(name + " Median Section" + suffix, false);
        Strip(side, false);
        target.m_Sections = sections.ToArray();
        if (target is PathwayPrefab)
            target.m_NodeStates = MovableNetworkStates.Append(target.m_NodeStates, new[]
            {
                new NetNodeStateInfo
                {
                    m_RequireAll = Array.Empty<NetPieceRequirements>(), m_RequireAny = Array.Empty<NetPieceRequirements>(),
                    m_RequireNone = Array.Empty<NetPieceRequirements>(),
                    m_SetState = new[] { NetPieceRequirements.Sidewalk, NetPieceRequirements.OppositeSidewalk }
                }
            });
    }

    private static void AddService(NetGeometryPrefab target, TowerFactory factory, List<NetSubObjectInfo> objects,
        string host, string berth, string name, float targetWidth, float[] f)
    {
        var oil = name == "Oil Pier";
        var upgrade = target.AddOrGetComponent<ServiceUpgrade>();
        upgrade.m_Buildings = new[] { factory.ResolveOriginal<BuildingPrefab>(host) };
        upgrade.m_UpgradeCost = 0;
        upgrade.m_XPReward = 0;
        upgrade.m_MaxPlacementOffset = -1;
        upgrade.m_MaxPlacementDistance = 0f;
        upgrade.m_ForbidMultiple = false;

        // One native pavement strip is replaced by the selected transport deck. Shift both
        // berth and waterway by the same half delta to preserve their lateral clearance.
        var delta = (targetWidth - f[9]) / 2f;
        var berthPrefab = factory.ResolveOriginal<StaticObjectPrefab>(berth);
        var waterway = factory.ResolveOriginal<WaterwayPrefab>(oil ? "Pier Seaway" : "Pier Boatway");
        var auxiliary = target.AddOrGetComponent<AuxiliaryNets>();
        auxiliary.m_LinkEndOffsets = false;
        var ways = new List<AuxiliaryNetInfo>();
        foreach (var sign in new[] { -1f, 1f })
        {
            objects.Add(new NetSubObjectInfo
            {
                m_Object = berthPrefab,
                m_Position = new float3(sign * ((oil ? f[10] : f[11]) + delta), oil ? f[12] : 0f, 0f),
                m_Rotation = new quaternion(0f, sign * f[13], 0f, sign < 0f ? f[13] : f[14]),
                m_Placement = NetObjectPlacement.EdgeMiddle, m_Spacing = oil ? f[15] : f[16]
            });
            ways.Add(new AuxiliaryNetInfo
            {
                m_Prefab = waterway, m_InvertWhen = sign < 0f ? NetInvertMode.RighthandTraffic : NetInvertMode.LefthandTraffic,
                m_Position = new float3(sign * ((oil ? f[17] : f[18]) + delta), f[19], oil ? f[20] : f[18])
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
