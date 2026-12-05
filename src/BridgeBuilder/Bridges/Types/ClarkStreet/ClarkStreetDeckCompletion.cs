using System;
using System.Collections.Generic;
using System.Linq;
using Colossal.IO.AssetDatabase;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// Exact source-face recipes: lower grating, fixed asphalt body and clipped fixed
// sidewalk slabs. Outer lookout platforms retain their original source mapping.
internal static class ClarkStreetDeckCompletion
{
    internal static Vector2 CarSpan(MovableSelectedRoadLayout layout)
    {
        var source = HardcodedNumbers.Load("Types_ClarkStreet_DeckCompletion");
        float curb = source.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[0]] - source.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[1]];
        return new Vector2(layout.LeftSidewalk.y > layout.LeftSidewalk.x ? layout.LeftSidewalk.y + curb : layout.SurfaceSpan.x, layout.RightSidewalk.y > layout.RightSidewalk.x ? layout.RightSidewalk.x - curb : layout.SurfaceSpan.y);
    }

    internal static MovableStructureModel.Plan Apply(int lod, MovableStructureModel.Plan plan, MovableSelectedRoadLayout layout, float delta, SurfaceAsset grating)
    {
        var data = HardcodedNumbers.Load("Types_ClarkStreet_DeckCompletion");
        int count = data.I32[lod * Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[2]], cursor = data.I32[lod * Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[3] + Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[4]];
        var affected = new HashSet<int>();
        for (int i = Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[5]; i < count; i++)
            affected.Add(data.I32[cursor + i * 13]);
        var edges = new List<MovableStructureModel.EdgeVertex>();
        var newFragments = new List<MovableStructureModel.Fragment>();
        var starts = new List<float>();
        var ends = new List<float>();
        var fractions = new List<float>();
        var lower = new List<int>();
        var lowerZ = new List<float>();
        var newSkin = new List<KeyValuePair<int,int>>();
        var framesNew = new List<KeyValuePair<int, Matrix4x4>>();
        var car = CarSpan(layout);
        int sourceCount = plan.SourcePositions.Length, oldEdges = plan.AddedVertices.Length;
        for (int row = Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[7]; row < count; row++)
        {
            int face = data.I32[cursor++], role = data.I32[cursor++], side = data.I32[cursor++], metric = data.I32[cursor++];
            var walk = side < Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[8] ? layout.LeftSidewalk : layout.RightSidewalk;
            if (role == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[9] && !(walk.y > walk.x))
            {
                cursor += 9;
                continue;
            }

            float start = Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[11], end = side < Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[12] ? car.x : car.y;
            float scale = end / (side * data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[13]]);
            if (role == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[14])
            {
                start = walk.x;
                end = walk.y;
                scale = (end - start) / (data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[15]] - data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[16]]);
            }

            if (role == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[17])
                scale = Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[18];
            var frame = Matrix4x4.identity;
            frame.m00 = scale;
            if (role == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[19] && lod == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[20])
                frame.m11 = -Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[21];
            var indices = new int[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[22]];
            int skinAt = cursor + 6;
            for (int corner = Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[23]; corner < Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[24]; corner++)
            {
                int a = data.I32[cursor++], b = data.I32[cursor++];
                float t = data.F32[metric + corner * Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[25]], x = data.F32[metric + corner * Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[26] + Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[27]];
                int ordinal = edges.Count;
                edges.Add(new MovableStructureModel.EdgeVertex(a, b, t));
                int skin = data.I32[skinAt + corner];
                if (skin >= 0) newSkin.Add(new KeyValuePair<int,int>(oldEdges + ordinal,skin));
                indices[corner] = sourceCount + oldEdges + ordinal;
                if (role == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[28])
                {
                    starts.Add(x);
                    ends.Add(x + side * delta);
                    fractions.Add(Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[29]);
                }
                else
                {
                    starts.Add(start);
                    ends.Add(end);
                    fractions.Add(role == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[30] ? (x - (side < Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[31] ? -data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[32]] : data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[33]])) / (data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[34]] - data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[35]]) : x / (side * data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[36]]));
                }

                framesNew.Add(new KeyValuePair<int, Matrix4x4>(indices[corner], frame));
                if (role == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[37])
                {
                    lower.Add(indices[corner]);
                    lowerZ.Add(data.F32[metric + corner * Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[38] + Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[39]]);
                }
            }

            cursor += 3;
            newFragments.Add(new MovableStructureModel.Fragment(Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[40], face, indices));
        }

        int shift = edges.Count;
        int Remap(int i) => i >= sourceCount + oldEdges ? i + shift : i;
        var fragments = plan.Fragments.Where(f => f.Slot != Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[41] || !affected.Contains(f.Triangle)).Select(f => new MovableStructureModel.Fragment(f.Slot, f.Triangle, f.Indices.Select(Remap).ToArray())).ToList();
        fragments.AddRange(newFragments);
        var removed = (bool[])plan.RemoveTriangles[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[42]].Clone();
        foreach (var face in affected)
            removed[face] = true;
        var values = new float[shift];
        AffineGeometry.Execute(StructurePrograms.Data, StructurePrograms.RowSpanScalar, Array.Empty<Vector3[]>(), new[] { starts.ToArray(), ends.ToArray(), fractions.ToArray(), values }, Array.Empty<float>(), count: shift, indices: new[] { Enumerable.Range(Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[43], shift).ToArray() });
        var xs = plan.Positions.Skip(sourceCount).Take(oldEdges).Select(p => p.x).Concat(values).Concat(plan.Positions.Skip(sourceCount + oldEdges).Select(p => p.x)).ToArray();
        var frames = plan.FrameTransforms.Select(p => new KeyValuePair<int, Matrix4x4>(Remap(p.Key), p.Value)).Concat(framesNew).ToArray();
        var metricData = HardcodedNumbers.Load("Types_ClarkStreet_Grating");
        var projection = new MovableStructureModel.ProjectedUvFrame(new Vector4(metricData.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[44]], Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[45], Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[46], Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[47]), new Vector4(Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[48], Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[49], metricData.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[50]], Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[51]));
        var domain = new MovableStructureModel.PreparedDomain(Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[52], grating, lower.Select((i, k) => new KeyValuePair<int, Vector2>(i, new Vector2(values[i - sourceCount - oldEdges] * metricData.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[53]], lowerZ[k] * metricData.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[54]]))).ToArray(), lower.Select(i => new KeyValuePair<int, MovableStructureModel.ProjectedUvFrame>(i, projection)).ToArray());
        var final = new MovableStructureModel.Plan(plan.SourcePositions, plan.Positions.Take(sourceCount).ToArray(), plan.SourceIndices, new[] { removed }, plan.AddedVertices.Concat(edges).ToArray(), fragments.ToArray(), plan.InteriorVertices, xs, uvCorrections: plan.UvCorrections.Select(p => new KeyValuePair<int, Vector2>(Remap(p.Key), p.Value)).ToArray(), preparedDomains: new[] { domain }, frameTransforms: frames, sourceCopies: plan.SourceCopies, nativeBoneFrames: plan.NativeBoneFrames, constructedSkinSources: plan.ConstructedSkinSources.Select(p => new KeyValuePair<int, int>(p.Key >= oldEdges ? p.Key + shift : p.Key, p.Value)).Concat(newSkin).ToArray());
        // The far source's own topology inherits the measured lower-plane part.
        if (lod == Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[55])
            AffineGeometry.Execute(HardcodedNumbers.Load("Types_ClarkStreet_LowerCoordinates"), Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[56], new[] { final.Positions, final.Positions }, new[] { lowerZ.ToArray() }, new[] { data.F32[Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs.Values.I32[57]] }, count: lower.Count, indices: new[] { lower.ToArray() });
        return final;
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetDeckCompletion_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetDeckCompletion_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetDeckCompletion_cs");
}
