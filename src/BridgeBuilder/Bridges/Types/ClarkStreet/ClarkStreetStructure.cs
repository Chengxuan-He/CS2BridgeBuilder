using System;
using System.Collections.Generic;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// Source-specific immutable memberships and affine coefficients. Runtime never
// reclassifies native triangles by UV, normal, position, material or bone.
internal static class ClarkStreetStructure
{
    internal static MovableStructureModel.Plan Create(int lod, Vector3[] source, int[] indices, float delta, MovableSelectedRoadLayout layout, Colossal.IO.AssetDatabase.SurfaceAsset grating)
    {
        var data = HardcodedNumbers.Load("Types_ClarkStreet_Structure");
        var h = lod * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[0];
        var positions = (Vector3[])source.Clone();
        var weights = StructureRows.Slice(data.F32, data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[1]], data.I32[h]);
        AffineGeometry.Execute(StructurePrograms.Data, StructurePrograms.DenseDelta, new[] { source, positions }, new[] { weights }, new[] { delta }, count: source.Length);
        var removed = new bool[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[2]]];
        foreach (var face in StructureRows.Slice(data.I32, data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[3]], data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[4]]))
            removed[face] = true;
        var edges = new MovableStructureModel.EdgeVertex[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[5]]];
        for (var i = Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[6]; i < edges.Length; i++)
            edges[i] = new MovableStructureModel.EdgeVertex(data.I32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[7]] + i * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[8]], data.I32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[9]] + i * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[10] + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[11]], data.F32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[12]] + i]);
        var fragments = new MovableStructureModel.Fragment[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[13]]];
        var cursor = data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[14]];
        for (var i = Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[15]; i < fragments.Length; i++)
        {
            var face = data.I32[cursor++];
            var count = data.I32[cursor++];
            fragments[i] = new MovableStructureModel.Fragment(Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[16], face, StructureRows.Slice(data.I32, cursor, count));
            cursor += count;
        }

        var copies = StructureRows.Slice(data.I32, data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[17]], data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[18]]);
        var dx = new float[copies.Length];
        var dy = new float[copies.Length];
        var dz = new float[copies.Length];
        var deltas = new float[copies.Length];
        var ones = new float[copies.Length];
        var add = new int[copies.Length];
        var product = new int[copies.Length];
        for (var i = Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[19]; i < copies.Length; i++)
        {
            dx[i] = data.F32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[20]] + i * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[21]];
            dy[i] = data.F32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[22]] + i * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[23] + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[24]];
            dz[i] = data.F32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[25]] + i * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[26] + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[27]];
            deltas[i] = delta;
            ones[i] = Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.F32[0];
            add[i] = StructurePrograms.AddProductScalar;
            product[i] = StructurePrograms.ProductScalar;
        }

        var xx = StructureRows.Evaluate(add, ones, dx, deltas);
        var xy = StructureRows.Evaluate(product, dy, deltas, new float[copies.Length]);
        var xz = StructureRows.Evaluate(product, dz, deltas, new float[copies.Length]);
        var frames = new KeyValuePair<int, Matrix4x4>[copies.Length];
        for (var i = Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[28]; i < copies.Length; i++)
        {
            var matrix = Matrix4x4.identity;
            matrix.m00 = xx[i];
            matrix.m01 = xy[i];
            matrix.m02 = xz[i];
            frames[i] = new KeyValuePair<int, Matrix4x4>(source.Length + edges.Length + i, matrix);
        }

        var skin = new KeyValuePair<int, int>[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[29]]];
        for (var i = Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[30]; i < skin.Length; i++)
            skin[i] = new KeyValuePair<int, int>(data.I32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[31]] + i * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[32]], data.I32[data.I32[h + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[33]] + i * Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[34] + Numeric_Types_ClarkStreet_ClarkStreetStructure_cs.Values.I32[35]]);
        var plan = new MovableStructureModel.Plan(source, positions, new[] { indices }, new[] { removed }, edges, fragments, frameTransforms: frames, sourceCopies: copies, constructedSkinSources: skin);
        plan = ClarkStreetWalkClosures.Apply(lod, plan, layout);
        plan = ClarkStreetStringers.Apply(lod, plan, layout);
        return ClarkStreetDeckCompletion.Apply(lod, plan, layout, delta, grating);
    }
}

// Embedded numerical arrays: Types_ClarkStreet_ClarkStreetStructure_cs
internal static class Numeric_Types_ClarkStreet_ClarkStreetStructure_cs
{
    static Numeric_Types_ClarkStreet_ClarkStreetStructure_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ClarkStreet_ClarkStreetStructure_cs");
}
