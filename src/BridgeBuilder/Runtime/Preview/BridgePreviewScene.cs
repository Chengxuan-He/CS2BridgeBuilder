using BridgeBuilder.Bridges;
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Runtime;

/// <summary>A straight, isolated illustrative span assembled from the generated recipe.</summary>
internal static partial class BridgePreviewScene
{
    // Presentation-only test course: deck at y=0, flat ground at y=-30.
    // Do not clamp this to a selected road's construction-tool elevation range.
    private const float PreviewElevation = 30f;
    private readonly struct Span
    {
        internal Span(float start, float length, int fixedIndex, CompositionFlags flags)
        { Start = start; Length = length; FixedIndex = fixedIndex; Flags = flags; }
        internal float Start { get; }
        internal float Length { get; }
        internal int FixedIndex { get; }
        internal CompositionFlags Flags { get; }
    }

    internal static bool Build(BridgePreviewSession session, BridgePreviewDrawList draws) =>
        GenerationWork.Synchronous(() => BuildAsync(session, draws));

    internal static async System.Threading.Tasks.Task<bool> BuildAsync(BridgePreviewSession session, BridgePreviewDrawList draws)
    {
        if (!await BuildSceneAsync(session, draws)) return false;
        await draws.CompleteFramingAsync();
        return true;
    }

    private static async System.Threading.Tasks.Task<bool> BuildSceneAsync(BridgePreviewSession session, BridgePreviewDrawList draws)
    {
        if (session.Root == null || !session.Root.TryGet<Bridge>(out var bridge))
            return false;
        // A waterway mechanism is placed at a fixed-size crossing NODE, not on an
        // ordinary elevated edge. Its object already contains the converted deck.
        // Drawing the ordinary edge instead hides the entire mechanism and inserts
        // stationary road and intermediate piers across the opening.
        var mechanisms = session.Root.GetComponent<NetSubObjects>()?.m_SubObjects?
            .Where(item => item?.m_Object is ObjectGeometryPrefab geometry &&
                geometry.TryGet<MoveableBridge>(out var movable) && movable.active).ToArray()
            ?? Array.Empty<NetSubObjectInfo>();
        if (mechanisms.Length != 0)
        {
            foreach (var item in mechanisms)
            {
                await GenerationWork.Next("preview mechanism object");
                var geometry = (ObjectGeometryPrefab)item.m_Object;
                if (!draws.TryObjectLayout(geometry, out var layout)) return false;
                var position = (Vector3)item.m_Position;
                var pillar = geometry.GetComponent<PillarObject>();
                var onGround = pillar != null && (pillar.m_Type == PillarType.Standalone ||
                    pillar.m_Type == PillarType.Vertical || pillar.m_Type == PillarType.Base);
                var anchorTop = item.m_AnchorTop || pillar != null &&
                    (pillar.m_Type == PillarType.Standalone || pillar.m_Type == PillarType.Vertical);
                var stack = layout.Align(ref position, anchorTop, item.m_AnchorCenter, onGround, -PreviewElevation);
                if (!await draws.AddObjectAsync(geometry, Matrix4x4.TRS(position, item.m_Rotation, Vector3.one),
                    stack, onGround ? 0f : BridgePreviewObjectLayout.ChildElevation(PreviewElevation, position.y)))
                    return false;
            }
            // The mechanism occupies a fixed-size crossing node. Its two adjacent
            // ordinary edges are separate from the opened object and retain native
            // road composition and supports. NodeOffset is the native endpoint extent.
            var extent = mechanisms.Max(item =>
                ((ObjectGeometryPrefab)item.m_Object).GetComponent<NetObject>().m_NodeOffset);
            NetCompositionHelpers.GetRequirementFlags(
                new[] { NetPieceRequirements.Edge, NetPieceRequirements.Elevated }, out var approachFlags, out _);
            var approaches = new List<Span>
            {
                new(-extent - bridge.m_SegmentLength, bridge.m_SegmentLength, -1, approachFlags),
                new(extent, bridge.m_SegmentLength, -1, approachFlags)
            };
            using var approachComposition = new BridgePreviewComposition();
            return await AddDeckAsync(session.Root, Matrix4x4.identity, approaches, session, draws,
                approachComposition, new HashSet<NetGeometryPrefab>(), PreviewElevation,
                new HashSet<float> { -extent, extent }) && draws.Draws.Count != 0;
        }
        // This scene consists of ordinary elevated EDGES. Elevated alone does
        // not match pieces requiring Edge (including the road surface and many
        // cable spans); native composition would then leave only the towers.
        NetCompositionHelpers.GetRequirementFlags(
            new[] { NetPieceRequirements.Edge, NetPieceRequirements.Elevated }, out var baseFlags, out _);
        var spans = new List<Span>();
        var cursor = 0f;
        var fixedSegments = bridge.m_FixedSegments ?? Array.Empty<FixedNetSegmentInfo>();
        for (var index = 0; index < fixedSegments.Length; index++)
        {
            var segment = fixedSegments[index];
            if (segment == null) continue;
            // Native NetInitializeSystem gives <= 0.1 m entries the ordinary
            // bridge edge range. Show its nominal length, not an omitted span.
            var length = segment.m_Length > 0.1f ? segment.m_Length : bridge.m_SegmentLength;
            NetCompositionHelpers.GetRequirementFlags(segment.m_SetState, out var set, out _);
            NetCompositionHelpers.GetRequirementFlags(segment.m_UnsetState, out var unset, out _);
            // CompositionSelectSystem.GetEdgeFlags starts fresh for EACH edge.
            // Fixed-segment states are not a running course state. In particular,
            // carrying Front/Opening into a Back segment selects both mirrored
            // cable sections and leaves middle cables on the final approach.
            var flags = new CompositionFlags
            {
                m_General = (baseFlags.m_General & ~unset.m_General) | set.m_General,
                m_Left = (baseFlags.m_Left & ~unset.m_Left) | set.m_Left,
                m_Right = (baseFlags.m_Right & ~unset.m_Right) | set.m_Right
            };
            // A preview has no user-drawn course length: show one occurrence of
            // optional span kinds, and every mandatory occurrence of each kind.
            var count = Math.Max(1, segment.m_CountRange.x);
            for (var i = 0; i < count; i++)
            {
                spans.Add(new Span(cursor, length, index, flags));
                cursor += length;
            }
        }
        if (spans.Count == 0)
        {
            spans.Add(new Span(0f, bridge.m_SegmentLength, -1, baseFlags));
        }
        using var composition = new BridgePreviewComposition();
        var path = new HashSet<NetGeometryPrefab>();
        // Main deck height is identical for every preview. Auxiliary decks
        // retain their authored offset relative to that main deck.
        return await AddDeckAsync(session.Root, Matrix4x4.identity, spans, session, draws, composition, path, PreviewElevation)
            && draws.Draws.Count != 0;
    }

    private static async System.Threading.Tasks.Task<bool> AddDeckAsync(NetGeometryPrefab deck, Matrix4x4 transform, List<Span> spans,
        BridgePreviewSession session, BridgePreviewDrawList draws,
        BridgePreviewComposition composition, HashSet<NetGeometryPrefab> path, float elevation,
        HashSet<float>? crossingEnds = null)
    {
        if (!path.Add(deck)) return false;
        try
        {
            var deckWidth = 0f;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            var leftHandTraffic = world.GetExistingSystemManaged<Game.City.CityConfigurationSystem>().leftHandTraffic;
            var roadContext = session.RoadContext(deck);
            var handedness = roadContext?.Handedness ?? BridgeRoadContext.CompositionHandedness(
                world.EntityManager.GetComponentData<NetGeometryData>(
                    world.GetExistingSystemManaged<PrefabSystem>().GetEntity(deck)).m_Flags, leftHandTraffic);
            using var objectCourse = new BridgePreviewObjectCourse();
            var courseSpans = new List<BridgePreviewObjectCourse.Snapshot>();
            foreach (var span in spans)
            {
                var packed = composition.Compose(deck, span.Flags | handedness, out var packedData,
                    selectedRoad: roadContext);
                courseSpans.Add(objectCourse.Add(deck, roadContext, packed, packedData,
                    span.Start, span.Length, elevation));
            }
            if (deck.TryGet<NetSubObjects>(out var nodeObjects))
                foreach (var item in nodeObjects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>())
                {
                    if (item?.m_Object is not StaticObjectPrefab prefab || !prefab.TryGet<NetObject>(out var netObject)
                        || item.m_RequireOutsideConnection || item.m_RequireOrphan || item.m_RequireDeadEnd
                        || !HasNodePlacement(item.m_Placement)) continue;
                    NetCompositionHelpers.GetRequirementFlags(netObject.m_SetCompositionState, out var flags, out _);
                    if ((flags & CompositionFlags.nodeMask) == default(CompositionFlags)) continue;
                    foreach (var position in Positions(item, spans)) objectCourse.StageNodeObject(position, prefab);
                }
            await objectCourse.CalculateAsync(deck);
            for (var spanIndex = 0; spanIndex < spans.Count; spanIndex++)
            {
                await GenerationWork.Next("preview approach composition");
                var course = courseSpans[spanIndex];
                var pieces = course.Pieces;
                var data = course.EdgeData;
                // Native pillar ranking uses the elevated roadway, not the wider overhead envelope.
                deckWidth = course.Network.m_ElevatedWidth;
                // The visible network and its piece objects share the same native trimmed course.
                Game.Rendering.BatchDataHelpers.CalculateEdgeParameters(course.Edge, false, out var edgeParameters);
                if (!await draws.AddNativeCompositionAsync(pieces, data, edgeParameters, course.Edge.m_Bounds, transform, elevation)) return false;
                Game.Rendering.BatchDataHelpers.CalculateNodeParameters(course.Start, course.StartData, out var startParameters);
                if (!await draws.AddNativeCompositionAsync(course.StartPieces, course.StartData, startParameters, course.Start.m_Bounds, transform, elevation,
                    spanIndex == 0 ? spans[spanIndex].Start : (float?)null, reverseCap: true)) return false;
                Game.Rendering.BatchDataHelpers.CalculateNodeParameters(course.End, course.EndData, out var endParameters);
                if (!await draws.AddNativeCompositionAsync(course.EndPieces, course.EndData, endParameters, course.End.m_Bounds, transform, elevation,
                    spanIndex == spans.Count-1 ? spans[spanIndex].Start+spans[spanIndex].Length : (float?)null)) return false;
            }
            await GenerationWork.Next("preview native course lanes");
            if (!await draws.AddLanesAsync(objectCourse.Lanes(leftHandTraffic), leftHandTraffic, transform, elevation,
                new Unity.Mathematics.float2(spans.Min(s=>s.Start),spans.Max(s=>s.Start+s.Length)))) return false;
            if (!await AddPieceObjectsAsync(objectCourse, transform, elevation, draws)) return false;
            if (deck.TryGet<NetSubObjects>(out var objects))
            {
                foreach (var item in objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>())
                {
                    if (item?.m_Object is not ObjectGeometryPrefab geometry) continue;
                    // All presentation boundaries have connected continuation context.
                    // Native SubObjectSystem excludes dead-end-only objects here too.
                    if (item.m_RequireOutsideConnection || item.m_RequireOrphan || item.m_RequireDeadEnd) continue;
                    if (crossingEnds != null && geometry.Has<MoveableBridge>()) continue;
                    if (IsNodeMetadataOnly(geometry)) continue;
                    var replacements = Resolve(geometry, session, draws, deckWidth, elevation + item.m_Position.y);
                    if (replacements.Count == 0)
                        return false;
                    foreach (var replacement in replacements)
                    {
                        await GenerationWork.Checkpoint("preview support object");
                        var concrete = replacement.Prefab;
                        var anchorTop = item.m_AnchorTop;
                        var onGround = false;
                        if (concrete.TryGet<PillarObject>(out var pillar))
                        {
                            anchorTop |= pillar.m_Type == PillarType.Standalone || pillar.m_Type == PillarType.Vertical;
                            onGround = pillar.m_Type == PillarType.Standalone || pillar.m_Type == PillarType.Vertical ||
                                pillar.m_Type == PillarType.Base;
                        }
                        if (!draws.TryObjectLayout(concrete, out var layout))
                            return false;
                        foreach (var z in Positions(item, spans).Where(z => crossingEnds == null || !crossingEnds.Contains(z)))
                        {
                            var position = (Vector3)item.m_Position;
                            position.x += replacement.Offset;
                            var stack = layout.Align(ref position, anchorTop, item.m_AnchorCenter, onGround, -elevation);
                            var objectElevation = onGround ? 0f :
                                BridgePreviewObjectLayout.ChildElevation(elevation, position.y);
                            position.z += z;
                            if (!await draws.AddObjectAsync(concrete, transform * Matrix4x4.TRS(position, item.m_Rotation, Vector3.one),
                                    stack, objectElevation))
                                return false;
                        }
                    }
                }
            }
            if (deck.TryGet<AuxiliaryNets>(out var auxiliary))
                foreach (var item in auxiliary.m_AuxiliaryNets ?? Array.Empty<AuxiliaryNetInfo>())
                {
                    // A pier berth's service waterway carries vessels, not a second deck.
                    if (item?.m_Prefab is not NetGeometryPrefab other || other is WaterwayPrefab) continue;
                    var local = Matrix4x4.Translate(item.m_Position);
                    var childSpans = spans;
                    var childCrossingEnds = crossingEnds;
                    if (Game.Net.NetUtils.ShouldInvert(item.m_InvertWhen, leftHandTraffic))
                    {
                        // CourseSplitSystem.GetAuxCourse reverses endpoints and
                        // rotates their frames by PI; its upgrade flags swap sides.
                        // For this straight course, reverse about its midpoint.
                        var end = spans.Min(span => span.Start) + spans.Max(span => span.Start + span.Length);
                        local *= Matrix4x4.Translate(new Vector3(0f, 0f, end)) *
                            Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f));
                        childSpans = spans.AsEnumerable().Reverse().Select(span => new Span(
                            end - span.Start - span.Length, span.Length, span.FixedIndex,
                            NetCompositionHelpers.InvertCompositionFlags(span.Flags))).ToList();
                        childCrossingEnds = crossingEnds == null ? null :
                            new HashSet<float>(crossingEnds.Select(z => end - z));
                    }
                    if (!await AddDeckAsync(other, transform * local, childSpans,
                            session, draws, composition, path, elevation + item.m_Position.y, childCrossingEnds)) return false;
                }
            return true;
        }
        finally { path.Remove(deck); }
    }

    private static bool IsNodeMetadataOnly(ObjectGeometryPrefab prefab)
    {
        // A native node-offset carrier has no visual payload. Do not ask for
        // renderer bounds, but keep broken mesh slots and visible children on
        // the ordinary assembly/error path.
        return prefab.m_Meshes != null && prefab.m_Meshes.Length == 0 &&
            !prefab.Has<PlaceholderObject>() && !prefab.Has<MoveableBridge>() &&
            !prefab.Has<PillarObject>() &&
            (!prefab.TryGet<ObjectSubObjects>(out var children) ||
                children.m_SubObjects != null && children.m_SubObjects.Length == 0) &&
            prefab.TryGet<NetObject>(out var net) && net.active;
    }

    private static List<(ObjectGeometryPrefab Prefab, float Offset)> Resolve(ObjectGeometryPrefab prefab,
        BridgePreviewSession session, BridgePreviewDrawList draws, float width, float elevation)
    {
        var result = new List<(ObjectGeometryPrefab, float)>();
        if (!prefab.Has<PlaceholderObject>()) { result.Add((prefab, 0f)); return result; }
        // SubObjectSystem.CreateSubObject selects THREE independent groups, not
        // a single alphabetical winner. Reproduce its pillar scoring for the
        // flat preview course; this does not alter any source mesh or width.
        var selected = new ObjectGeometryPrefab?[3];
        var scores = new[] { -1f, -1f, -1f };
        var offsets = new float[3];
        var weights = new int[3];
        var random = new System.Random(0);
        foreach (var candidate in session.ObjectCandidates)
        {
            if (!candidate.TryGet<SpawnableObject>(out var spawn) || spawn.m_Probability <= 0 ||
                spawn.m_Placeholders == null || !spawn.m_Placeholders.Any(p => ReferenceEquals(p, prefab))) continue;
            if (!draws.TryObjectLayout(candidate, out var layout)) continue;
            var group = 0;
            var score = 0f;
            var offset = 0f;
            if (candidate.TryGet<PillarObject>(out var pillar))
            {
                group = pillar.m_Type == PillarType.Horizontal ? 1 : pillar.m_Type == PillarType.Base ? 2 : 0;
                if (pillar.m_Type == PillarType.Horizontal)
                    score = 1f / (1f + Mathf.Abs(layout.Size.x - (width - 1f))) +
                        .01f / (1f + Mathf.Max(0f, pillar.m_VerticalPillarOffsetRange.max));
                else
                {
                    var difference = layout.Size.y - layout.PlacementOffset - elevation;
                    score = 1f / (1f + (difference < 0f ? -difference : 2f * difference));
                    if (pillar.m_Type == PillarType.Vertical)
                        offset = Mathf.Max(0f, (width - layout.Size.x) * .5f);
                }
            }
            if (score < scores[group]) continue;
            if (score > scores[group]) weights[group] = 0;
            weights[group] += spawn.m_Probability;
            if (score == scores[group] && random.Next(weights[group]) >= spawn.m_Probability) continue;
            scores[group] = score;
            offsets[group] = offset;
            selected[group] = candidate;
        }
        // Final flat-course alignment of a paired horizontal/vertical pillar
        // uses the horizontal prefab's authored support range, not the initial
        // width-based placement guess (AlignDoubleVerticalPillars).
        if (selected[0] != null && selected[1] != null &&
            selected[0]!.TryGet<PillarObject>(out var vertical) && vertical.m_Type == PillarType.Vertical &&
            selected[1]!.TryGet<PillarObject>(out var horizontal) &&
            draws.TryObjectLayout(selected[0]!, out var verticalLayout))
        {
            var range = horizontal.m_VerticalPillarOffsetRange;
            offsets[0] = range.min <= 0f || offsets[0] == 0f ? 0f :
                Mathf.Max((range.min + range.max) * .5f, verticalLayout.Size.x * .5f);
        }
        for (var group = 0; group < selected.Length; group++)
        {
            var candidate = selected[group];
            if (candidate == null) continue;
            result.Add((candidate, offsets[group]));
            if (offsets[group] != 0f) result.Add((candidate, -offsets[group]));
        }
        return result;
    }

    private static IEnumerable<float> Positions(NetSubObjectInfo item, List<Span> spans)
    {
        var positions = new HashSet<float>();
        var end = spans[spans.Count - 1].Start + spans[spans.Count - 1].Length;
        foreach (var span in spans)
        {
            var fixedMatch = item.m_FixedIndex == span.FixedIndex;
            switch (item.m_Placement)
            {
                case NetObjectPlacement.CourseStart: positions.Add(spans[0].Start); break;
                case NetObjectPlacement.CourseEnd: positions.Add(end); break;
                case NetObjectPlacement.EdgeMiddle:
                case NetObjectPlacement.NotWaterwayCrossingEdgeMiddle:
                    positions.Add(span.Start + span.Length * 0.5f); break;
                case NetObjectPlacement.EdgeMiddleFixedSegment:
                    if (fixedMatch) positions.Add(span.Start + span.Length * 0.5f); break;
                case NetObjectPlacement.EdgeStartFixedSegment:
                case NetObjectPlacement.EdgeStartOrNodeFixedSegment:
                    if (fixedMatch) positions.Add(span.Start); break;
                case NetObjectPlacement.NodeBeforeFixedSegment:
                    if (fixedMatch && !spans.Any(previous => previous.Start + previous.Length == span.Start &&
                        previous.FixedIndex == span.FixedIndex)) positions.Add(span.Start); break;
                case NetObjectPlacement.EdgeEndFixedSegment:
                case NetObjectPlacement.EdgeEndOrNodeFixedSegment:
                    if (fixedMatch) positions.Add(span.Start + span.Length); break;
                case NetObjectPlacement.NodeAfterFixedSegment:
                    if (fixedMatch && !spans.Any(next => next.Start == span.Start + span.Length &&
                        next.FixedIndex == span.FixedIndex)) positions.Add(span.Start + span.Length); break;
                case NetObjectPlacement.NodeBetweenFixedSegment:
                    if (fixedMatch && spans.Any(previous => previous.Start + previous.Length == span.Start &&
                        previous.FixedIndex == span.FixedIndex)) positions.Add(span.Start); break;
                case NetObjectPlacement.EdgeEndsFixedSegment:
                case NetObjectPlacement.EdgeEndsOrNodeFixedSegment:
                    if (fixedMatch) { positions.Add(span.Start); positions.Add(span.Start + span.Length); } break;
                case NetObjectPlacement.Node:
                case NetObjectPlacement.EdgeEnds:
                case NetObjectPlacement.EdgeEndsOrNode:
                case NetObjectPlacement.NotWaterwayCrossingNode:
                case NetObjectPlacement.NotWaterwayCrossingEdgeEndsOrNode:
                    positions.Add(span.Start); positions.Add(span.Start + span.Length); break;
            }
        }
        return positions.OrderBy(value => value);
    }

    private static bool HasNodePlacement(NetObjectPlacement placement) => placement is
        NetObjectPlacement.Node or NetObjectPlacement.EdgeEndsOrNode or
        NetObjectPlacement.NotWaterwayCrossingNode or NetObjectPlacement.NotWaterwayCrossingEdgeEndsOrNode or
        NetObjectPlacement.NodeBeforeFixedSegment or NetObjectPlacement.NodeBetweenFixedSegment or
        NetObjectPlacement.NodeAfterFixedSegment or NetObjectPlacement.EdgeStartOrNodeFixedSegment or
        NetObjectPlacement.EdgeEndOrNodeFixedSegment or NetObjectPlacement.EdgeEndsOrNodeFixedSegment;
}
