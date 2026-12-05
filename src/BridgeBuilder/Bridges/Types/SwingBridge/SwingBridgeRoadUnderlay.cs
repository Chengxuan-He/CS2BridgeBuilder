using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBuilder.Runtime;
using Game.Prefabs;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// User-authorized replacement of Swing's selected-road deep underside by a plate.
// Native body sections supply shape/materials; original running surfaces and rails remain.
internal static class SwingBridgeRoadUnderlay
{
    internal static MovableClosedRoad.Result Prepare(MovableClosedRoad.Result source, ICollection<MovableRoadGeometry.Triangle>? excludedReceivers = null)
    {
        if (source.Error != null)
            return source;
        float bottom = -Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[0];
        var profile = new Profile(source, Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[0], bottom);
        if (profile.Empty)
            return source; // An input without a solid road body supplies no plate footprint.
        var triangles = new List<MovableRoadGeometry.Triangle>();
        foreach (var t in source.Triangles)
        {
            var layer = source.Occurrences[t.Occurrence].Prefab.m_Layer;
            if (layer != NetPieceLayer.Bottom && layer != NetPieceLayer.Side)
            {
                triangles.Add(t);
                continue;
            }

            var input = new[]
            {
                t.A,
                t.B,
                t.C
            };
            var polygon = new List<MovableRoadGeometry.Vertex>();
            for (int i = Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[1]; i < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[2]; i++)
            {
                var a = input[i];
                var b = input[(i + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[3]) % Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[4]];
                bool insideA = a.Position.y >= bottom, insideB = b.Position.y >= bottom;
                if (insideA)
                    polygon.Add(a);
                if (insideA != insideB)
                    polygon.Add(MovableRoadGeometry.Vertex.Interpolate(a, b, (bottom - a.Position.y) / (b.Position.y - a.Position.y)));
            }

            for (int i = Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[5]; i + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[6] < polygon.Count; i++)
                triangles.Add(new(polygon[Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[7]], polygon[i], polygon[i + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[8]], t.Material, t.Occurrence, t.SourceTriangle));
        }

        var body = source.Triangles.Where(t => (source.Occurrences[t.Occurrence].Composition.m_PieceFlags & (NetPieceFlags.Surface | NetPieceFlags.Bottom)) != (Game.Prefabs.NetPieceFlags)(Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[9])).ToArray();
        if (body.Length != Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[10] && !profile.Empty)
        {
            float first = body.Min(t => Math.Min(t.A.Position.z, Math.Min(t.B.Position.z, t.C.Position.z)));
            float last = body.Max(t => Math.Max(t.A.Position.z, Math.Max(t.B.Position.z, t.C.Position.z)));
            triangles = ReplaceTerminals(triangles, profile, first, last);
            foreach (var strip in profile.Strips)
            {
                var native = source.Triangles[strip.Source.Material];
                var e1 = native.B.Position - native.A.Position;
                var e2 = native.C.Position - native.A.Position;
                float aa = Vector3.Dot(e1, e1), ab = Vector3.Dot(e1, e2), bb = Vector3.Dot(e2, e2), det = aa * bb - ab * ab;
                Vector4 Gradient(Vector3 direction)
                {
                    float da = Vector3.Dot(e1, direction), db = Vector3.Dot(e2, direction);
                    return (native.B.UV - native.A.UV) * ((da * bb - db * ab) / det) + (native.C.UV - native.A.UV) * ((db * aa - da * ab) / det);
                }

                var edge = strip.Source;
                var across = new Vector3(edge.B.x - edge.A.x, edge.B.y - edge.A.y, Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[11]);
                if (across.x < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[12])
                    across = -across;
                across.Normalize();
                var u = Gradient(across);
                var v = Gradient(Vector3.forward);
                var origin = edge.A;
                var uv = edge.U;
                MovableRoadGeometry.Vertex Vertex(Vector3 position, Vector3 normal, bool cap)
                {
                    var texture = (Vector4)uv + u * (position.x - origin.x) + v * (cap ? position.y - bottom : position.z);
                    var vertical = cap ? Vector3.up : Vector3.forward;
                    float textureArea = u.x * v.y - u.y * v.x;
                    Vector3 direction, bitangent;
                    if (textureArea != Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[13])
                    {
                        direction = (Vector3.right * v.y - vertical * u.y) / textureArea;
                        bitangent = (vertical * u.x - Vector3.right * v.x) / textureArea;
                    }
                    else
                    {
                        direction = Vector3.right;
                        bitangent = vertical;
                    }

                    direction.Normalize();
                    var tangent = new Vector4(direction.x, direction.y, direction.z, Vector3.Dot(Vector3.Cross(normal, direction), bitangent) < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[14] ? -Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[15] : Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[16]);
                    return new(position, normal, tangent, texture, native.A.Color);
                }

                void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, bool cap)
                {
                    if (Vector3.Cross(b - a, c - a).sqrMagnitude == Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[17])
                        return;
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[18])
                    {
                        var swap = b;
                        b = c;
                        c = swap;
                    }

                    var triangle = new MovableRoadGeometry.Triangle(Vertex(a, normal, cap), Vertex(b, normal, cap), Vertex(c, normal, cap), native.Material, native.Occurrence, native.SourceTriangle);
                    triangles.Add(triangle);
                    if (!cap)
                        excludedReceivers?.Add(triangle);
                }

                if (strip.A.y == bottom && strip.B.y == bottom)
                {
                    var a = new Vector3(strip.A.x, bottom, first);
                    var b = new Vector3(strip.B.x, bottom, first);
                    var c = new Vector3(strip.B.x, bottom, last);
                    var d = new Vector3(strip.A.x, bottom, last);
                    Face(a, b, c, Vector3.down, false);
                    Face(a, c, d, Vector3.down, false);
                }

                foreach (float z in new[]
                {
                    first,
                    last
                }

                )
                {
                    var a = new Vector3(strip.A.x, strip.A.y, z);
                    var b = new Vector3(strip.B.x, strip.B.y, z);
                    var c = new Vector3(strip.C.x, strip.C.y, z);
                    var d = new Vector3(strip.D.x, strip.D.y, z);
                    var normal = z == first ? Vector3.back : Vector3.forward;
                    Face(a, b, c, normal, true);
                    Face(a, c, d, normal, true);
                }
            }
        }

        return new MovableClosedRoad.Result(triangles.ToArray(), source.Surfaces, source.Occurrences, source.Compositions, source.OccurrenceStarts, source.LaneVisuals, source.ObjectRules, source.SourceFaces, deferLanes: true, receiverRoles: source.Sidewalks, resolvedFaces: true)
        {
            LaneGeometry = source.LaneGeometry,
            CarLaneCenters = source.CarLaneCenters,
            RoadLanes = source.RoadLanes,
            LaneContext = source.LaneContext
        };
    }

    private static List<MovableRoadGeometry.Triangle> ReplaceTerminals(List<MovableRoadGeometry.Triangle> source, Profile profile, float first, float last)
    {
        var result = new List<MovableRoadGeometry.Triangle>();
        foreach (var t in source)
        {
            var vertices = new[]
            {
                t.A,
                t.B,
                t.C
            };
            bool end = vertices.All(v => Math.Abs(v.Position.z - first) <= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[1]) || vertices.All(v => Math.Abs(v.Position.z - last) <= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[2]);
            if (!end)
            {
                result.Add(t);
                continue;
            }

            var pending = new List<List<MovableRoadGeometry.Vertex>>
            {
                vertices.ToList()
            };
            foreach (var strip in profile.Strips)
            {
                var boundary = new[]
                {
                    strip.A,
                    strip.B,
                    strip.C,
                    strip.D
                };
                var next = new List<List<MovableRoadGeometry.Vertex>>();
                foreach (var polygon in pending)
                {
                    var inside = polygon;
                    for (int e = Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[19]; e < boundary.Length && inside.Count >= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[20]; e++)
                    {
                        var a = boundary[e];
                        var b = boundary[(e + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[21]) % boundary.Length];
                        double Side(MovableRoadGeometry.Vertex v) => (double)(b.x - a.x) * (v.Position.y - a.y) - (double)(b.y - a.y) * (v.Position.x - a.x);
                        var retained = new List<MovableRoadGeometry.Vertex>();
                        var outside = new List<MovableRoadGeometry.Vertex>();
                        var previous = inside[inside.Count - Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[22]];
                        double before = Side(previous);
                        foreach (var current in inside)
                        {
                            double after = Side(current);
                            if (before < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[23] && after > Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[24] || before > Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[25] && after < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[26])
                            {
                                var cut = MovableRoadGeometry.Vertex.Interpolate(previous, current, (float)(before / (before - after)));
                                retained.Add(cut);
                                outside.Add(cut);
                            }

                            if (after >= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[27])
                                retained.Add(current);
                            if (after <= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[28])
                                outside.Add(current);
                            previous = current;
                            before = after;
                        }

                        if (outside.Count >= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[29])
                            next.Add(outside);
                        inside = retained;
                    }
                }

                pending = next;
            }

            foreach (var polygon in pending)
                for (int i = Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[30]; i + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[31] < polygon.Count; i++)
                    if (Vector3.Cross(polygon[i].Position - polygon[Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[32]].Position, polygon[i + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[33]].Position - polygon[Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[34]].Position).sqrMagnitude != Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[35])
                        result.Add(new(polygon[Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[36]], polygon[i], polygon[i + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[37]], t.Material, t.Occurrence, t.SourceTriangle));
        }

        return result;
    }

    private readonly struct Segment
    {
        internal readonly Vector2 A, B;
        internal Segment(Vector2 a, Vector2 b)
        {
            A = a;
            B = b;
        }

        internal float Height(float x) => x == A.x ? A.y : x == B.x ? B.y : A.y + (B.y - A.y) * ((x - A.x) / (B.x - A.x));
    }

    private sealed class Profile
    {
        internal readonly BridgePreviewBeamProfile.Strip[] Strips;
        internal readonly Segment[] Floor;
        internal bool Empty => Strips.Length == Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[38];
        internal float Left => Strips.Min(s => s.A.x);
        internal float Right => Strips.Max(s => s.B.x);

        internal Profile(MovableClosedRoad.Result road, float z, float bottom)
        {
            var edges = new List<BridgePreviewBeamProfile.Edge>();
            for (int triangle = Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[39]; triangle < road.Triangles.Length; triangle++)
            {
                var t = road.Triangles[triangle];
                var piece = road.Occurrences[t.Occurrence].Composition;
                if ((piece.m_SectionFlags & NetSectionFlags.Overhead) != (Game.Prefabs.NetSectionFlags)(Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[40]))
                    continue;
                int role = (piece.m_PieceFlags & NetPieceFlags.Surface) != (Game.Prefabs.NetPieceFlags)(Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[41]) ? Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[42] : (piece.m_PieceFlags & NetPieceFlags.Bottom) != (Game.Prefabs.NetPieceFlags)(Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[43]) ? Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[44] : Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[45];
                var v = new[]
                {
                    t.A,
                    t.B,
                    t.C
                };
                // A terminal face already lies in the section plane. Its internal
                // diagonal is not a body boundary; adjoining longitudinal faces
                // supply the contour once.
                if (v.All(vertex => Math.Abs(vertex.Position.z - z) <= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[3]))
                    continue;
                var points = new List<MovableRoadGeometry.Vertex>();
                for (int i = Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[46]; i < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[47]; i++)
                {
                    var a = v[i];
                    var b = v[(i + Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[48]) % Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[49]];
                    bool onA = Math.Abs(a.Position.z - z) <= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[4];
                    bool onB = Math.Abs(b.Position.z - z) <= Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[5];
                    if (onA)
                        points.Add(a);
                    if (!onA && !onB && (a.Position.z < z && b.Position.z > z || a.Position.z > z && b.Position.z < z))
                        points.Add(MovableRoadGeometry.Vertex.Interpolate(a, b, (z - a.Position.z) / (b.Position.z - a.Position.z)));
                }

                if (points.Count < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[50])
                    continue;
                var first = points[Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[51]];
                var last = points.OrderByDescending(v => (v.Position - first.Position).sqrMagnitude).First();
                if ((last.Position - first.Position).sqrMagnitude < Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[6])
                    continue;
                // Native composition/packing leaves coincident section columns a
                // few micrometres apart. Use the profile's existing weld precision
                // before interval subdivision, not microscopic duplicate strips.
                float2 Point(Vector3 p) => math.round(new float2(p.x, p.y) / Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[7]) * Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.F32[8];
                edges.Add(new(Point(first.Position), Point(last.Position), (float4)first.UV, (float4)last.UV, triangle, role));
            }

            var clipped = new List<BridgePreviewBeamProfile.Strip>();
            foreach (var strip in BridgePreviewBeamProfile.Build(edges))
            {
                var lower = new Segment(new(strip.A.x, strip.A.y), new(strip.B.x, strip.B.y));
                var upper = new Segment(new(strip.D.x, strip.D.y), new(strip.C.x, strip.C.y));
                var xs = new List<float>
                {
                    strip.A.x,
                    strip.B.x
                };
                foreach (var edge in new[]
                {
                    lower,
                    upper
                }

                )
                    if (edge.A.y < bottom && edge.B.y > bottom || edge.A.y > bottom && edge.B.y < bottom)
                        xs.Add(edge.A.x + (edge.B.x - edge.A.x) * (bottom - edge.A.y) / (edge.B.y - edge.A.y));
                xs.Sort();
                for (int i = Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[52]; i < xs.Count; i++)
                {
                    float a = xs[i - Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[53]], b = xs[i];
                    if (a == b || upper.Height((a + b) / Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[54]) <= bottom)
                        continue;
                    bool floor = lower.Height((a + b) / Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[55]) <= bottom;
                    // Shape follows the native solid-body contour. Appearance follows
                    // the running surface above the same transverse interval, rather
                    // than the concrete/metal lower contour selected by the cap profile.
                    float middle = (a + b) / Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[54];
                    var appearance = edges.Where(edge => edge.Role == Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[42] && edge.A.x != edge.B.x)
                        .OrderBy(edge => Math.Max(Math.Max(Math.Min(edge.A.x, edge.B.x) - middle, middle - Math.Max(edge.A.x, edge.B.x)), Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[40]))
                        .ThenByDescending(edge => edge.Height(middle)).DefaultIfEmpty(strip.Source).First();
                    clipped.Add(new(new(a, floor ? bottom : lower.Height(a)), new(b, floor ? bottom : lower.Height(b)), new(b, upper.Height(b)), new(a, upper.Height(a)), appearance));
                }
            }

            Strips = clipped.ToArray();
            var intervals = Strips.Where(s => s.A.y == bottom && s.B.y == bottom).Select(s => new Segment(new(s.A.x, bottom), new(s.B.x, bottom))).OrderBy(s => s.A.x).ToArray();
            var merged = new List<Segment>();
            foreach (var interval in intervals)
            {
                if (merged.Count != Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[56] && interval.A.x <= merged[merged.Count - Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[57]].B.x)
                {
                    var old = merged[merged.Count - Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[58]];
                    merged[merged.Count - Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs.Values.I32[59]] = new(old.A, new(Math.Max(old.B.x, interval.B.x), bottom));
                }
                else
                    merged.Add(interval);
            }

            Floor = merged.ToArray();
        }
    }
}

// Embedded numerical arrays: Types_SwingBridge_SwingBridgeRoadUnderlay_cs
internal static class Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs
{
    static Numeric_Types_SwingBridge_SwingBridgeRoadUnderlay_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_SwingBridge_SwingBridgeRoadUnderlay_cs");
}
