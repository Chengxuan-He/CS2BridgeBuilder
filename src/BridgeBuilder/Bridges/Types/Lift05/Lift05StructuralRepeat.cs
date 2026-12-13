using System;
using System.Collections.Generic;
using System.Linq;
using Colossal.IO.AssetDatabase;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// Continuous coordinates on existing faces; never creates a period boundary.
internal static class Lift05StructuralRepeat
{
    private static class Bounds
    {
        static Bounds()
        {
        }

        internal static double[] Values => GenerationParameters.Get<double[]>("BridgeBuilder.Bridges.Lift05StructuralRepeat.Bounds.Values", () => HardcodedNumbers.Load("Types_Lift05_ProfileRegion").F64);
    }

    internal static MovableStructureModel.Plan? Apply(int lod, MovableStructureModel.Plan plan,
        SurfaceAsset? finishedSurface, Vector2 contentMin, Vector2 contentMax, out string? error)
    {
        error = null;
        if (lod == Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[0])
            return plan;
        var data = Lift05StructuralWrapData.For(lod);
        int count = plan.SourcePositions.Length;
        double Displacement(int v) => (double)plan.Positions[v].x - plan.SourcePositions[v].x;
        if (data.Faces.All(f => f.Indices.All(v => Displacement(v) == Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[4])))
            return plan;
        var offsets = new double[data.Profiles.Length];
        for (int i = Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[9]; i < offsets.Length; i++)
        {
            var p = data.Profiles[i];
            offsets[i] = p.Parent < Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[10] ? -p.Rate * Displacement(p.Anchor) : offsets[p.Parent] + data.Profiles[p.Parent].Rate * Displacement(p.ParentVertex) - p.Rate * Displacement(p.Vertex);
        }

        var recipe = MovableUvDomains.For(lod == Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[11] ? "LiftBridge05 Mesh" : "LiftBridge05_LOD1 Mesh", Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[12]);
        if (recipe == null)
        { error = $"Lift05 LOD{lod} source domain metadata is missing."; return null; }
        var faces = data.Faces.ToDictionary(f => f.Triangle);
        var fragments = plan.Fragments.ToDictionary(f => f.Triangle);
        var prepared = new List<MovableStructureModel.PreparedDomain>();
        var bounds = Bounds.Values;
        foreach (int domain in data.Domains)
        {
            var values = new Dictionary<int, Vector2>();
            foreach (int triangle in recipe.Items[domain].Faces)
            {
                if (!faces.TryGetValue(triangle, out var face))
                { error = $"Lift05 LOD{lod} domain {domain} extends beyond measured repeating profiles."; return null; }
                var profile = data.Profiles[face.Profile];
                var ids = fragments.TryGetValue(triangle, out var fragment) ? fragment.Indices : plan.RemoveTriangles[Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[19]][triangle] ? Array.Empty<int>() : face.Indices;
                foreach (int vertex in ids)
                {
                    var weights = new double[Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[20]];
                    void Add(int source, double weight)
                    {
                        if (weight == Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[21])
                            return;
                        int local = Array.IndexOf(face.Indices, source);
                        weights[local] += weight;
                    }

                    if (vertex < count)
                        Add(vertex, Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[23]);
                    else
                    {
                        var c = plan.Construction(vertex - count);
                        Add(c.A, Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.F64[0] - c.WeightB - c.WeightC);
                        Add(c.B, c.WeightB);
                        Add(c.C, c.WeightC);
                    }

                    double u = Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[24], v = Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[25], x = Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[26];
                    for (int k = Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[27]; k < Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[28]; k++)
                    {
                        u += weights[k] * face.UV[k].x;
                        v += weights[k] * face.UV[k].y;
                        x += weights[k] * plan.SourcePositions[face.Indices[k]].x;
                    }

                    var uv = new Vector2((float)((u - profile.MinU) / (profile.MaxU - profile.MinU) + profile.Rate * (plan.Positions[vertex].x - x) + offsets[face.Profile]), (float)(contentMin.y + (v - bounds[Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[29]]) / (bounds[Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[30]] - bounds[Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[31]]) * (contentMax.y - contentMin.y)));
                    values[vertex] = uv;
                }
            }

            if (values.Count != Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values.I32[32])
            {
                // No surface is needed for unchanged or fully removed domains.
                if (finishedSurface == null)
                { error = $"Lift05 LOD{lod} domain {domain} is missing its prepared structural surface."; return null; }
                prepared.Add(new MovableStructureModel.PreparedDomain(domain, finishedSurface, values.OrderBy(p => p.Key).ToArray()));
            }
        }

        return new MovableStructureModel.Plan(plan.SourcePositions, plan.Positions.Take(count).ToArray(), plan.SourceIndices, plan.RemoveTriangles, plan.AddedVertices, plan.Fragments, plan.InteriorVertices, plan.Positions.Skip(count).Select(p => p.x).ToArray(), plan.ReconstructsAuthoredPositions, plan.UvCorrections, preparedDomains: prepared.ToArray());
    }
}

// Embedded numerical arrays: Types_Lift05_Lift05StructuralRepeat_cs
internal static class Numeric_Types_Lift05_Lift05StructuralRepeat_cs
{
    static Numeric_Types_Lift05_Lift05StructuralRepeat_cs()
    {
    }

    internal static HardcodedNumbers Values => GenerationParameters.Get<HardcodedNumbers>("BridgeBuilder.Bridges.Numeric_Types_Lift05_Lift05StructuralRepeat_cs.Values", () => HardcodedNumbers.Load("Types_Lift05_Lift05StructuralRepeat_cs"));
}
