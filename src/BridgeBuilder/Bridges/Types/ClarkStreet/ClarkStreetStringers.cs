using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// Exact native members, not runtime geometric classification. Keep authored
// central stations and duplicate the outer native member at its measured pitch.
internal static class ClarkStreetStringers
{
    internal static MovableStructureModel.Plan Apply(int lod, MovableStructureModel.Plan plan, MovableSelectedRoadLayout layout)
    {
        var data = HardcodedNumbers.Load("Types_ClarkStreet_Stringers");
        var count = data.I32[lod * Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[0]];
        if (count == Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[1])
            return plan; // The native far mesh has no separate rods.
        var cursor = data.I32[lod * Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[2] + Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[3]];
        var span = ClarkStreetDeckCompletion.CarSpan(layout);
        var source = plan.SourcePositions;
        var positions = plan.Positions.Take(source.Length).ToArray();
        var removed = (bool[])plan.RemoveTriangles[Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[5]].Clone();
        var copies = new List<int>(plan.SourceCopies);
        var x = plan.Positions.Skip(source.Length).Select(p => p.x).ToList();
        var fragments = new List<MovableStructureModel.Fragment>(plan.Fragments);
        for (var row = Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[6]; row < count; row++)
        {
            var faceCount = data.I32[cursor++];
            var vertexCount = data.I32[cursor++];
            var side = data.I32[cursor++];
            var repeat = data.I32[cursor++] != Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[7];
            var metric = data.I32[cursor++];
            var faces = StructureRows.Slice(data.I32, cursor, faceCount);
            cursor += faceCount;
            var vertices = StructureRows.Slice(data.I32, cursor, vertexCount);
            cursor += vertexCount;
            foreach (var face in faces)
                removed[face] = true;
            var half = side < 0 ? -span.x : span.y;
            var extent = data.F32[metric];
            var pitch = data.F32[metric + Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[8]];
            // Finite target extents are construction inputs, not a source-part test.
            var last = repeat ? (int)Math.Floor((half - extent) / pitch) : (half >= extent ? Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[9] : -Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[10]);
            for (var station = Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[11]; station <= last; station++)
            {
                var map = new Dictionary<int, int>();
                var shift = side * station * pitch;
                foreach (var vertex in vertices)
                {
                    map.Add(vertex, source.Length + plan.AddedVertices.Length + plan.InteriorVertices.Length + copies.Count);
                    copies.Add(vertex);
                    x.Add(source[vertex].x + shift);
                }

                foreach (var face in faces)
                {
                    var i = face * Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[12];
                    fragments.Add(new MovableStructureModel.Fragment(Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[13], face, map[plan.SourceIndices[Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[14]][i]], map[plan.SourceIndices[Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[15]][i + Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[16]]], map[plan.SourceIndices[Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[17]][i + Numeric_Types_ClarkStreet_ClarkStreetStringers_cs.Values.I32[18]]]));
                }
            }
        }

        return new MovableStructureModel.Plan(source, positions, plan.SourceIndices, new[] { removed }, plan.AddedVertices, fragments.ToArray(), plan.InteriorVertices, x.ToArray(), uvCorrections: plan.UvCorrections, preparedDomains: plan.PreparedDomains, frameTransforms: plan.FrameTransforms, sourceCopies: copies.ToArray(), nativeBoneFrames: plan.NativeBoneFrames, constructedSkinSources: plan.ConstructedSkinSources.ToArray());
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetStringers_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetStringers_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetStringers_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetStringers_cs");
}
