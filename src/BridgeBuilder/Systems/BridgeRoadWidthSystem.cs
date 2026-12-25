using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Prefabs;
using UtilityTypes = Game.Net.UtilityTypes;
using Unity.Collections;
using Unity.Entities;
using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;

namespace BridgeBuilder.Systems;

/// <summary>Read-only source-road measurement using initialized native piece data.</summary>
[DisableAutoCreation]
internal sealed partial class BridgeRoadWidthSystem : SystemBase
{
    protected override void OnUpdate() { }

    // Snapshot the selected roads and final auxiliary link on the game thread.
    // Callers pass the player's vertical order even when the main net is below.
    internal System.Threading.Tasks.Task<string> BridgeSvg(string style, string sourceIcon,
        byte[] original, NetGeometryPrefab upper, NetGeometryPrefab? lower,
        BridgeStyleVariant selectedVariant, BridgeDeckProducts products) =>
        BridgeSvg(style, sourceIcon, original, upper, lower, selectedVariant, products.Main, products.Carried);

    internal System.Threading.Tasks.Task<string> BridgeSvg(string style, string sourceIcon,
        byte[] original, NetGeometryPrefab upper, NetGeometryPrefab? lower,
        BridgeStyleVariant selectedVariant, NetGeometryPrefab main, NetGeometryPrefab? carried)
    {
        DeckArrangement? arrangement = null;
        bool opposite = false;
        if ((carried != null) != (lower != null))
            throw new System.InvalidOperationException("Bridge icon selection does not match the owned networks.");
        if (lower != null)
        {
            var auxiliary = selectedVariant.LowerDeck ??
                throw new System.InvalidOperationException("Double-deck icons require the selected variant's auxiliary network.");
            arrangement = DeckArrangement.For(auxiliary.m_Position.y);
            var link = main.GetComponent<AuxiliaryNets>()?.m_AuxiliaryNets?
                .SingleOrDefault(item => item != null && item.m_Prefab == carried);
            if (link == null || (link.m_Position.y > 0) != arrangement.Value.SecondNetAbove)
                throw new System.InvalidOperationException("Generated auxiliary link disagrees with the bridge variant.");
            opposite = link.m_InvertWhen switch
            {
                NetInvertMode.Always => true,
                NetInvertMode.Never => false,
                _ => throw new System.InvalidOperationException("Unexpected generated auxiliary direction.")
            };
        }
        var upperRoad = CaptureIconRoad(upper, out var utilities);
        return BridgeSvgFactory.GenerateAsync(style, sourceIcon, original, upperRoad,
            lower == null ? null : CaptureIconRoad(lower, out _), arrangement, utilities,
            System.IO.Path.Combine(UnityEngine.Application.dataPath, "Content"), opposite, BridgeIconSource.Read);
    }

    private RoadIconFactory.Strip[] CaptureIconRoad(NetGeometryPrefab road, out UtilityTypes utilities)
    {
        var lanes = new List<RoadIconFactory.Lane>();
        var surfaces = new List<RoadIconFactory.Footprint>();
        var services = UtilityTypes.None;
        var width = Read(road, null, selectedFlags: BridgeRoadGeneration.Find(road)?.Flags,
            iconLanes: lanes, iconSurfaces: surfaces, iconUtilities: flags => services |= flags);
        utilities = services;
        if (width == 0) throw new System.InvalidOperationException("No elevated road surface for " + road.name);
        return RoadIconFactory.Layout(width, lanes, surfaces);
    }

    internal float Read(NetGeometryPrefab road, ICollection<string>? breakdown,
        List<(string Name, float Width)>? allocations = null, bool extensions = false,
        CompositionFlags? selectedFlags = null, System.Action<float>? lowerHeight = null,
        System.Action<NetPiecePrefab>? observeSelectedPiece = null, System.Action<float>? surfaceHeight = null,
        List<RoadIconFactory.Lane>? iconLanes = null, List<RoadIconFactory.Footprint>? iconSurfaces = null,
        System.Action<UtilityTypes>? iconUtilities = null)
    {
        var prefabs = World.GetExistingSystemManaged<PrefabSystem>();
        if (prefabs == null || !prefabs.TryGetEntity(road, out var entity)
            || !EntityManager.HasComponent<NetGeometryData>(entity)
            || !EntityManager.HasBuffer<NetGeometrySection>(entity))
        {
            Mod.Log.Warn($"RoadWidth unavailable: road='{road.name}', native section buffer not ready.");
            return 0f;
        }
        // These lookups read native buffers directly. Wait only for their writers.
        EntityManager.CompleteDependencyBeforeRO<NetSubSection>();
        EntityManager.CompleteDependencyBeforeRO<NetSectionPiece>();
        EntityManager.CompleteDependencyBeforeRO<NetPieceData>();
        EntityManager.CompleteDependencyBeforeRO<NetVertexMatchData>();
        if (iconUtilities != null)
        {
            EntityManager.CompleteDependencyBeforeRO<NetPieceLane>();
            EntityManager.CompleteDependencyBeforeRO<UtilityLaneData>();
        }
        // Publish an explicit report only after selection completes, so a failed
        // source cannot leave a partial measurement in the caller's collection.
        var details = breakdown == null ? null : new List<string>();
        details?.Add($"RoadWidth road='{road.name}', entity={entity}, extensions={extensions}");
        var flags = selectedFlags ?? ElevatedFlags(road, BridgeRoadContext.CompositionHandedness(
            EntityManager.GetComponentData<NetGeometryData>(entity).m_Flags,
            World.GetExistingSystemManaged<Game.City.CityConfigurationSystem>()?.leftHandTraffic ?? false));
        var allocationStart = allocations?.Count ?? 0;

        using var sections = new NativeList<NetGeometrySection>(Allocator.Temp);
        var widths = GetComponentLookup<NetPieceData>(true);
        var selection = new BridgeSectionSelection.Source(GetBufferLookup<NetSubSection>(true),
            GetBufferLookup<NetSectionPiece>(true), widths);
        var componentTotal = 0f;
        var sectionIndex = 0;
        var slots = new Dictionary<int, (string Name, float Width)>();
        var order = new List<int>();
        foreach (var section in EntityManager.GetBuffer<NetGeometrySection>(entity, true))
        {
            if (!BridgeSectionSelection.TrySection(section, flags, out _, out _))
            {
                details?.Add($"Input section[{sectionIndex++}]={section.m_Section}, inactive, flags={section.m_Flags}");
                continue;
            }
            var sourceSection = RequireSource<NetSectionPrefab>(section.m_Section);
            var excludedLayer = (section.m_Flags & (NetSectionFlags.Underground | NetSectionFlags.Overhead)) != 0;
            var excludedSide = SectionNames.IsSide(sourceSection.name) != extensions;
            using var probeSections = new NativeArray<NetGeometrySection>(new[] { section }, Allocator.Temp);
            using var probePieces = new NativeList<NetCompositionPiece>(Allocator.Temp);
            selection.GetCompositionPieces(probePieces, probeSections, flags);
            details?.Add($"Input section[{sectionIndex++}]='{sourceSection.name}', flags={section.m_Flags}, "
                + $"all={FlagText(section.m_CompositionAll)}, any={FlagText(section.m_CompositionAny)}, "
                + $"none={FlagText(section.m_CompositionNone)}, selectedPieces={probePieces.Length}, "
                + $"excludedLayer={excludedLayer}, excludedSide={excludedSide}");
            // Observe all selected pieces for an explicit catalogue capture, including
            // extensions and other layers. Measure only this pass's lateral slots.
            var excluded = excludedLayer || excludedSide;
            slots.Clear();
            foreach (var selected in probePieces.AsArray())
            {
                var selectedPrefab = RequireSource<NetPiecePrefab>(selected.m_Piece);
                observeSelectedPiece?.Invoke(selectedPrefab);
                // Selected service layers can lie outside the running surface.
                // Observe them here before excluding side or underground widths.
                if (iconUtilities != null && EntityManager.HasBuffer<NetPieceLane>(selected.m_Piece))
                    foreach (var lane in EntityManager.GetBuffer<NetPieceLane>(selected.m_Piece,true))
                        if (EntityManager.HasComponent<UtilityLaneData>(lane.m_Lane))
                            iconUtilities(EntityManager.GetComponentData<UtilityLaneData>(lane.m_Lane).m_UtilityTypes);
                var width = widths[selected.m_Piece].m_Width;
                details?.Add(string.Format(CultureInfo.InvariantCulture,
                    "  selected='{0}', entity={1}, serializedWidth={2:R}, nativeWidth={3:R}",
                    selectedPrefab.name, selected.m_Piece, selectedPrefab.m_Width, width));
                if (excluded) continue;
                // Overlapping render layers share a slot and contribute only its widest piece.
                var pieceName = selectedPrefab.name;
                // Prefer the sidewalk identity when render layers have equal widths.
                if (!slots.TryGetValue(selected.m_SectionIndex, out var previous)
                    || width > previous.Width || (width == previous.Width && SectionNames.IsSidewalk(pieceName)))
                    slots[selected.m_SectionIndex] = (pieceName, width);
            }
            if (excluded) continue;
            sections.Add(section);
            var sectionWidth = 0f;
            order.Clear();
            order.AddRange(slots.Keys);
            order.Sort();
            foreach (var slot in order)
            {
                var contribution = slots[slot];
                sectionWidth += contribution.Width;
                // The parent section may contain several selected subsections.
                // Keep their real elevated widths and identities separately for
                // outermost-footway lookup rather than labelling the entire
                // parent's summed width as one sidewalk.
                allocations?.Add(contribution);
            }
            componentTotal += sectionWidth;
            details?.Add(string.Format(CultureInfo.InvariantCulture,
                "Component sum section='{0}', contribution={1:R}, cumulative={2:R}",
                sourceSection.name, sectionWidth, componentTotal));
        }
        // Each probe contains only one root. Restore native root order for
        // asymmetric sidewalks without reversing the batch sent to the game.
        if (allocations != null && (flags.m_General & CompositionFlags.General.Invert) != 0)
            allocations.Reverse(allocationStart, allocations.Count - allocationStart);
        using var pieces = new NativeList<NetCompositionPiece>(Allocator.Temp);
        selection.GetCompositionPieces(pieces, sections.AsArray(), flags);
        if (pieces.Length == 0)
        {
            details?.Add("RESULT unavailable: no selected surface pieces.");
            PublishDetails();
            return 0f;
        }
        var data = new NetCompositionData { m_Flags = flags };
        NetCompositionHelpers.CalculateCompositionData(ref data, pieces.AsArray(), widths,
            GetComponentLookup<NetVertexMatchData>(true));
        if (iconSurfaces != null)
            foreach (var piece in pieces.AsArray())
                iconSurfaces.Add(new RoadIconFactory.Footprint(piece.m_Offset.x, piece.m_Size.x));
        if (iconLanes != null)
        {
            EntityManager.CompleteDependencyBeforeRO<NetLaneData>();
            EntityManager.CompleteDependencyBeforeRO<TrackLaneData>();
            EntityManager.CompleteDependencyBeforeRO<NetPieceLane>();
            var laneData = GetComponentLookup<NetLaneData>(true);
            var trackData = GetComponentLookup<TrackLaneData>(true);
            using var composed = new NativeList<NetCompositionLane>(Allocator.Temp);
            NetCompositionHelpers.AddCompositionLanes(Entity.Null, ref data, pieces, composed, default,
                laneData, GetBufferLookup<NetPieceLane>(true));
            foreach (var lane in composed.AsArray())
                iconLanes.Add(new RoadIconFactory.Lane(lane.m_Position.x, laneData[lane.m_Lane].m_Width,
                    lane.m_Flags, trackData.HasComponent(lane.m_Lane)
                        ? trackData[lane.m_Lane].m_TrackTypes : Game.Net.TrackTypes.None));
        }
        // Native selected-road envelope, including its authored section/piece offsets.
        // This read precedes bridge-owned overhead/support generation.
        lowerHeight?.Invoke(data.m_HeightRange.min);
        if (surfaceHeight != null)
        {
            // Use the outer surfaces, not a raised median or the bridge underside.
            var left = float.MaxValue;
            var right = float.MinValue;
            float leftY = 0f, rightY = 0f;
            foreach (var piece in pieces.AsArray())
            {
                if ((piece.m_PieceFlags & NetPieceFlags.Surface) == 0 || piece.m_Size.x <= 0f) continue;
                var h = widths[piece.m_Piece].m_SurfaceHeights;
                var inverted = (piece.m_SectionFlags & NetSectionFlags.Invert) != 0;
                var start = piece.m_Offset.x - piece.m_Size.x / 2f;
                var end = piece.m_Offset.x + piece.m_Size.x / 2f;
                if (start < left)
                {
                    left = start;
                    leftY = piece.m_Offset.y + (inverted ? h.y : h.x);
                }
                if (end > right)
                {
                    right = end;
                    rightY = piece.m_Offset.y + (inverted ? h.x : h.y);
                }
            }
            // Both sides meet a single rigid head. Seat it at the lower lip.
            surfaceHeight(System.Math.Min(leftY, rightY));
        }
        if (details == null) return componentTotal;
        foreach (var piece in pieces.AsArray())
        {
            var source = RequireSource<NetPiecePrefab>(piece.m_Piece);
            details.Add(string.Format(CultureInfo.InvariantCulture,
                "Native road section={0}, piece='{1}', width={2:R}, size={3}, offset={4}, flags={5}",
                piece.m_SectionIndex, source.name, widths[piece.m_Piece].m_Width,
                piece.m_Size, piece.m_Offset, piece.m_SectionFlags));
        }
        details.Add(string.Format(CultureInfo.InvariantCulture,
            "Native elevated edge composition flags={0}, width={1:R}", FlagText(flags), data.m_Width));
        details.Add(string.Format(CultureInfo.InvariantCulture,
            "RESULT selected component width sum={0:R}; native composition is diagnostic only.", componentTotal));
        if (EntityManager.HasComponent<NetGeometryData>(entity))
            details.Add(string.Format(CultureInfo.InvariantCulture,
                "Initialized ground default width={0:R}; elevated surface-only width={1:R}; extensions={2}",
                EntityManager.GetComponentData<NetGeometryData>(entity).m_DefaultWidth,
                data.m_Width, extensions));
        PublishDetails();
        return componentTotal;

        void PublishDetails()
        {
            if (details != null)
                foreach (var line in details) breakdown!.Add(line);
        }

        T RequireSource<T>(Entity source) where T : PrefabBase
        {
            if (source != Entity.Null && EntityManager.HasComponent<PrefabData>(source)
                && prefabs.TryGetPrefab<T>(source, out var value) && value != null)
                return value;
            throw new System.InvalidOperationException($"Road '{road.name}' is missing {typeof(T).Name} for {source}.");
        }
    }

    internal static CompositionFlags ElevatedFlags(NetGeometryPrefab road, CompositionFlags handedness)
    {
        NetCompositionHelpers.GetRequirementFlags(
            new[] { NetPieceRequirements.Edge, NetPieceRequirements.Elevated }, out var flags, out _);
        return ApplyEdgeStates(road, flags | handedness);
    }

    // Evaluate every rule against the same input. Applying a match immediately
    // would let later rules depend on the declaration order.
    internal static CompositionFlags ApplyEdgeStates(NetGeometryPrefab road, CompositionFlags flags)
    {
        var setStates = default(CompositionFlags);
        foreach (var source in road.m_EdgeStates ?? System.Array.Empty<NetEdgeStateInfo>())
        {
            if (source == null) continue;
            var state = new NetGeometryEdgeState();
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireAll, out state.m_CompositionAll, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireAny, out state.m_CompositionAny, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireNone, out state.m_CompositionNone, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_SetState, out state.m_State, out _);
            if (NetCompositionHelpers.TestEdgeFlags(state, flags)) setStates |= state.m_State;
        }
        return flags | setStates;
    }

    private static string FlagText(CompositionFlags flags) =>
        $"general={flags.m_General};left={flags.m_Left};right={flags.m_Right}";
}
