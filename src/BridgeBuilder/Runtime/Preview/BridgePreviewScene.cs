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
    // Encoded by tools/CheckPreviewCourses.mjs from the preview specification.
    private enum CourseKind { Ordinary = 0, Fixed = 1, Approach = 2 }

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
        await draws.CompleteGeometryAsync();
        if (draws.Draws.Count == 0) return false;
        await draws.CompleteFramingAsync();
        return true;
    }

    private static async System.Threading.Tasks.Task<bool> BuildSceneAsync(BridgePreviewSession session, BridgePreviewDrawList draws)
    {
        if (session.Root == null || !session.Root.TryGet<Bridge>(out var bridge))
            return false;
        var course = PreviewCourses.Load(session.StyleId);
        var lengths = course.F32;
        if (course.I32.Length != 6 || course.I32[0] < 0 || course.I32[0] > (int)CourseKind.Approach ||
            lengths.Length == 0 || lengths.Any(length => !(length > 0f && length <= float.MaxValue)))
            throw new InvalidOperationException($"Invalid preview course for {session.StyleId}.");
        var kind = (CourseKind)course.I32[0];
        // A waterway mechanism is placed at a fixed-size crossing NODE, not on an
        // ordinary elevated edge. Its object already contains the converted deck.
        // Drawing the ordinary edge instead hides the entire mechanism and inserts
        // stationary road and intermediate piers across the opening.
        var mechanisms = session.Root.GetComponent<NetSubObjects>()?.m_SubObjects?
            .Where(item => item?.m_Object is ObjectGeometryPrefab geometry &&
                geometry.TryGet<MoveableBridge>(out var movable) && movable.active).ToArray()
            ?? Array.Empty<NetSubObjectInfo>();
        if ((kind == CourseKind.Approach) != (mechanisms.Length != 0) ||
            (kind == CourseKind.Approach && lengths.Length != 2))
            throw new InvalidOperationException($"Preview crossing mismatch for {session.StyleId}.");
        var ends = new BridgePreviewEnds(course.I32);
        // The opening is a gap in the same span plan. The crossing object is collected
        // once by the ordinary object pass, with motion restricted to its animated members.
        float extent = mechanisms.Length == 0 ? 0 : mechanisms.Max(item =>
            ((ObjectGeometryPrefab)item.m_Object).GetComponent<NetObject>().m_NodeOffset);
        var crossingEnds = mechanisms.Length == 0 ? null : new HashSet<float> { -extent, extent };
        // This scene consists of ordinary elevated EDGES. Elevated alone does
        // not match pieces requiring Edge (including the road surface and many
        // cable spans); native composition would then leave only the towers.
        NetCompositionHelpers.GetRequirementFlags(
            new[] { NetPieceRequirements.Edge, NetPieceRequirements.Elevated }, out var baseFlags, out _);
        // Preview both walls while keeping placement terrain-dependent.
        if (ends.Section == PreviewSection.RaisedSides)
        {
            baseFlags.m_Left |= CompositionFlags.Side.Raised;
            baseFlags.m_Right |= CompositionFlags.Side.Raised;
        }
        var spans = new List<Span>(lengths.Length);
        var cursor = crossingEnds == null ? 0f : -extent - lengths[0];
        for (var index = 0; index < lengths.Length; index++)
        {
            if (crossingEnds != null && index == 1) cursor = extent;
            var flags = baseFlags;
            var fixedIndex = -1;
            if (kind == CourseKind.Fixed)
            {
                // Only state and object placement come from the generated network.
                var segments = bridge.m_FixedSegments;
                if (segments == null || index >= segments.Length || segments[index] == null)
                    throw new InvalidOperationException($"Missing fixed state {index} for {session.StyleId}.");
                var segment = segments[index];
                fixedIndex = index;
                NetCompositionHelpers.GetRequirementFlags(segment.m_SetState, out var set, out _);
                NetCompositionHelpers.GetRequirementFlags(segment.m_UnsetState, out var unset, out _);
                flags.m_General = (baseFlags.m_General & ~unset.m_General) | set.m_General;
                flags.m_Left = (baseFlags.m_Left & ~unset.m_Left) | set.m_Left;
                flags.m_Right = (baseFlags.m_Right & ~unset.m_Right) | set.m_Right;
            }
            spans.Add(new Span(cursor, lengths[index], fixedIndex, flags));
            cursor += lengths[index];
        }
        using var composition = new BridgePreviewComposition();
        var path = new HashSet<NetGeometryPrefab>();
        // Main deck height is identical for every preview. Auxiliary decks
        // retain their authored offset relative to that main deck.
        return await AddDeckAsync(session.Root, Matrix4x4.identity, spans, session, draws, composition, path, PreviewElevation, ends, crossingEnds);
    }

    private static async System.Threading.Tasks.Task<bool> AddDeckAsync(NetGeometryPrefab deck, Matrix4x4 transform, List<Span> spans,
        BridgePreviewSession session, BridgePreviewDrawList draws,
        BridgePreviewComposition composition, HashSet<NetGeometryPrefab> path, float elevation,
        BridgePreviewEnds ends, HashSet<float>? crossingEnds)
    {
        if (!path.Add(deck)) return false;
        var previousReceiver = draws.Receiver;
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
                    span.Start, span.Length, elevation, ends.Section));
            }
            var start = spans[0].Start;
            var endStation = spans[spans.Count-1].Start + spans[spans.Count-1].Length;
            if (deck.TryGet<NetSubObjects>(out var nodeObjects))
                foreach (var item in nodeObjects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>())
                {
                    if (item?.m_Object is not StaticObjectPrefab prefab || !prefab.TryGet<NetObject>(out var netObject)
                        || item.m_RequireOutsideConnection || item.m_RequireOrphan || (item.m_RequireDeadEnd && !ends.HasHead)
                        || !HasNodePlacement(item.m_Placement)) continue;
                    if (crossingEnds != null && prefab.Has<MoveableBridge>()) continue;
                    NetCompositionHelpers.GetRequirementFlags(netObject.m_SetCompositionState, out var flags, out _);
                    if ((flags & CompositionFlags.nodeMask) == default(CompositionFlags)) continue;
                    foreach (var position in Positions(item, spans, ends)) objectCourse.StageNodeObject(position, prefab);
                }
            await objectCourse.CalculateAsync(deck, ends);
            var receiver = new BridgePreviewDrawList.DeckSurfaces(start, endStation, ends.Section)
            {
                Deck = transform,
                Intervals = spans.Select(s => (s.Start, s.Start+s.Length)).ToArray()
            };
            draws.Receiver = receiver;
            var waterfront = ends.Start.Solid || ends.End.Solid ? receiver : null;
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
                var left = spanIndex == 0 ? ends.Start : PreviewEnd.Join;
                var right = spanIndex == spans.Count-1 ? ends.End : PreviewEnd.Join;
                if (!draws.AddNativeComposition(pieces, data, edgeParameters, course.Edge.m_Bounds, transform, elevation,
                    waterfront: left.Solid || right.Solid ? waterfront : null, first: left.Solid, last: right.Solid)) return false;
                Game.Rendering.BatchDataHelpers.CalculateNodeParameters(course.Start, course.StartData, out var startParameters);
                if (!draws.AddNativeComposition(course.StartPieces, course.StartData, startParameters, course.Start.m_Bounds, transform, elevation,
                    left.Closure == PreviewClosure.Beam ? start : (float?)null, reverseCap: true,
                    waterfront: left.Solid ? waterfront : null, first: true, nodeCut: true)) return false;
                Game.Rendering.BatchDataHelpers.CalculateNodeParameters(course.End, course.EndData, out var endParameters);
                if (!draws.AddNativeComposition(course.EndPieces, course.EndData, endParameters, course.End.m_Bounds, transform, elevation,
                    right.Closure == PreviewClosure.Beam ? endStation : (float?)null,
                    waterfront: right.Solid ? waterfront : null, last: true, nodeCut: true)) return false;
            }
            await GenerationWork.Next("preview native course lanes");
            if (!await draws.AddLanesAsync(objectCourse.Lanes(leftHandTraffic), leftHandTraffic, transform, elevation,
                new Unity.Mathematics.float2(spans.Min(s=>s.Start),spans.Max(s=>s.Start+s.Length)))) return false;
            if (!await AddPieceObjectsAsync(objectCourse, transform, elevation, draws)) return false;
            var headPlaced = false;
            if (deck.TryGet<NetSubObjects>(out var objects))
            {
                foreach (var item in objects.m_SubObjects ?? Array.Empty<NetSubObjectInfo>())
                {
                    if (item?.m_Object is not ObjectGeometryPrefab geometry) continue;
                    if (item.m_RequireOutsideConnection || item.m_RequireOrphan || (item.m_RequireDeadEnd && !ends.HasHead)) continue;
                    bool crossing = crossingEnds != null && geometry.TryGet<MoveableBridge>(out var motion) && motion.active;
                    if (crossing && deck != session.Root) continue;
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
                        var stations = crossing ? new[] { 0f } : Positions(item, spans, ends)
                            .Where(z => crossingEnds == null || !crossingEnds.Contains(z));
                        foreach (var z in stations)
                        {
                            var position = (Vector3)item.m_Position;
                            position.x += replacement.Offset;
                            var stack = layout.Align(ref position, anchorTop, item.m_AnchorCenter, onGround, -elevation);
                            if (deck == session.Root && item.m_RequireDeadEnd &&
                                (z == start ? ends.Start : ends.End).Closure == PreviewClosure.Native)
                                position.y = roadContext?.SurfaceHeight ?? SavedHeadSurface(deck);
                            var objectElevation = onGround ? 0f :
                                BridgePreviewObjectLayout.ChildElevation(elevation, position.y);
                            position.z += z;
                            Quaternion rotation = item.m_Rotation;
                            if (item.m_RequireDeadEnd && z != start)
                                rotation = Quaternion.Euler(0f, 180f, 0f) * rotation;
                            var placement = transform * Matrix4x4.TRS(position, rotation, Vector3.one);
                            var before = draws.Draws.Count;
                            if (!await draws.AddObjectAsync(concrete, placement, stack, objectElevation))
                                return false;
                            if (item.m_RequireDeadEnd && draws.Draws.Count > before) headPlaced = true;
                        }
                    }
                }
            }
            if (deck == session.Root && ends.HasHead && !headPlaced) return false;
            if (deck.TryGet<AuxiliaryNets>(out var auxiliary))
                foreach (var item in auxiliary.m_AuxiliaryNets ?? Array.Empty<AuxiliaryNetInfo>())
                {
                    // A pier berth's service waterway carries vessels, not a second deck.
                    if (item?.m_Prefab is not NetGeometryPrefab other || other is WaterwayPrefab) continue;
                    var local = Matrix4x4.Translate(item.m_Position);
                    var childSpans = spans;
                    var childEnds = ends;
                    var childCrossingEnds = crossingEnds;
                    if (Game.Net.NetUtils.ShouldInvert(item.m_InvertWhen, leftHandTraffic))
                    {
                        // CourseSplitSystem.GetAuxCourse reverses endpoints and
                        // rotates their frames by PI; its upgrade flags swap sides.
                        // For this straight course, reverse about its midpoint.
                        var end = spans.Min(span => span.Start) + spans.Max(span => span.Start + span.Length);
                        local *= Matrix4x4.Translate(new Vector3(0f, 0f, end)) *
                            Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f));
                        childEnds = ends.Reverse();
                        childSpans = spans.AsEnumerable().Reverse().Select(span => new Span(
                            end - span.Start - span.Length, span.Length, span.FixedIndex,
                            NetCompositionHelpers.InvertCompositionFlags(span.Flags))).ToList();
                        childCrossingEnds = crossingEnds == null ? null :
                            new HashSet<float>(crossingEnds.Select(z => end - z));
                    }
                    if (!await AddDeckAsync(other, transform * local, childSpans,
                            session, draws, composition, path, elevation + item.m_Position.y, childEnds, childCrossingEnds)) return false;
                }
            return true;
        }
        finally { draws.Receiver = previousReceiver; path.Remove(deck); }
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

    private static float SavedHeadSurface(NetGeometryPrefab deck)
    {
        // WithNativeSides stores the road datum on both outer sections. Head pavement
        // and pipe sockets already use this datum, without construction anchor offsets.
        var sides = deck.m_Sections;
        if (sides == null || sides.Length < 2 || sides[0] == null || sides[sides.Length - 1] == null ||
            sides[0].m_Offset.y != sides[sides.Length - 1].m_Offset.y)
            throw new InvalidOperationException("Missing matching terminal side heights for the saved deck.");
        return sides[0].m_Offset.y;
    }

    private static IEnumerable<float> Positions(NetSubObjectInfo item, List<Span> spans, BridgePreviewEnds ends)
    {
        var end = spans[spans.Count - 1].Start + spans[spans.Count - 1].Length;
        if (item.m_RequireDeadEnd)
        {
            var terminals = new List<float>(2);
            if (ends.Start.Free) terminals.Add(spans[0].Start);
            if (ends.End.Free) terminals.Add(end);
            return terminals;
        }
        // A large berth occupies several display edges. Centre its repeats on the
        // whole pier so that adding an internal node cannot duplicate the berth.
        if (spans.Count > 1 && spans.All(s => s.FixedIndex < 0) && spans.All(s => s.Length == spans[0].Length) &&
            end - spans[0].Start == spans.Count * spans[0].Length &&
            item.m_Placement == NetObjectPlacement.EdgeMiddle && item.m_Spacing > spans[0].Length)
        {
            var count = Math.Max(1, (int)((end - spans[0].Start) / item.m_Spacing));
            var first = (spans[0].Start + end - (count - 1) * item.m_Spacing) * 0.5f;
            return Enumerable.Range(0, count).Select(i => first + i * item.m_Spacing);
        }
        var positions = new HashSet<float>();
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
