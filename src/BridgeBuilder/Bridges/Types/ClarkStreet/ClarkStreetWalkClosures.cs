using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// Measured sidewalk/curb slab closures only; structural platforms and railings
// retain their original recipe. Each side consumes its actual selected walkway.
internal static class ClarkStreetWalkClosures
{
    internal static MovableStructureModel.Plan Apply(int lod, MovableStructureModel.Plan plan, MovableSelectedRoadLayout layout)
    {
        var data = HardcodedNumbers.Load("Types_ClarkStreet_WalkClosures");
        var count = data.I32[lod * Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[0]];
        var cursor = data.I32[lod * Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[1] + Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[2]];
        var positions = plan.Positions.Take(plan.SourcePositions.Length).ToArray();
        var removed = (bool[])plan.RemoveTriangles[Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[3]].Clone();
        var faces = new HashSet<int>();
        for (var row = Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[4]; row < count; row++)
            faces.Add(data.I32[cursor + row * Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[5]]);
        var fragments = plan.Fragments.Where(f => f.Slot != Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[6] || !faces.Contains(f.Triangle)).ToList();
        var copies = new List<int>(plan.SourceCopies);
        var xs = plan.Positions.Skip(positions.Length).Select(p => p.x).ToList();
        var frames = new List<KeyValuePair<int, Matrix4x4>>(plan.FrameTransforms);
        var starts = new List<float>();
        var ends = new List<float>();
        var fractions = new List<float>();
        var outputs = new List<int>();
        for (var row = Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[7]; row < count; row++)
        {
            var face = data.I32[cursor++];
            var side = data.I32[cursor++];
            var kind = data.I32[cursor++];
            var metric = data.I32[cursor++];
            var span = side < Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[8] ? layout.LeftSidewalk : layout.RightSidewalk;
            removed[face] = true;
            if (!(span.y > span.x))
            {
                cursor += Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[9];
                continue;
            }

            var start = kind == Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[10] ? span.x : side < Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[11] ? span.y : span.x;
            var end = kind == Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[12] ? span.y : start + Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.F32[0];
            var frame = Matrix4x4.identity;
            frame.m00 = (end - start) * data.F32[metric + Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[13]];
            var indices = new int[Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[14]];
            for (var corner = Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[15]; corner < Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[16]; corner++)
            {
                var vertex = data.I32[cursor++];
                indices[corner] = positions.Length + plan.AddedVertices.Length + plan.InteriorVertices.Length + copies.Count;
                copies.Add(vertex);
                frames.Add(new KeyValuePair<int, Matrix4x4>(indices[corner], frame));
                starts.Add(start);
                ends.Add(end);
                fractions.Add(data.F32[metric + corner]);
                outputs.Add(xs.Count);
                xs.Add(default);
            }

            fragments.Add(new MovableStructureModel.Fragment(Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs.Values.I32[17], face, indices));
        }

        var constructed = xs.ToArray();
        AffineGeometry.Execute(StructurePrograms.Data, StructurePrograms.RowSpanScalar, Array.Empty<Vector3[]>(), new[] { starts.ToArray(), ends.ToArray(), fractions.ToArray(), constructed }, Array.Empty<float>(), count: outputs.Count, indices: new[] { outputs.ToArray() });
        return new MovableStructureModel.Plan(plan.SourcePositions, positions, plan.SourceIndices, new[] { removed }, plan.AddedVertices, fragments.ToArray(), plan.InteriorVertices, constructed, uvCorrections: plan.UvCorrections, preparedDomains: plan.PreparedDomains, frameTransforms: frames.ToArray(), sourceCopies: copies.ToArray(), nativeBoneFrames: plan.NativeBoneFrames, constructedSkinSources: plan.ConstructedSkinSources.ToArray());
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetWalkClosures_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetWalkClosures_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetWalkClosures_cs");
}
