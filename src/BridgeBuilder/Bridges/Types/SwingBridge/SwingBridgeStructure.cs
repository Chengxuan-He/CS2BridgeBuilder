using System;
using System.Collections.Generic;
using UnityEngine;

namespace BridgeBuilder.Bridges;
// Measured closed-pose coordinates are inverse-encoded into the native author frame.
// Original UVs, skin indices, native topology and all non-road material identities survive.
internal static class SwingBridgeStructure
{
    internal static MovableStructureModel.Plan Create(int lod, Vector3[] source, int[] indices, float delta)
    {
        var data = lod switch
        {
            0 => (HardcodedNumbers.Load("Types_SwingBridge_0_Coordinates"), HardcodedNumbers.Load("Types_SwingBridge_0_Frames"), HardcodedNumbers.Load("Types_SwingBridge_0_RemovedFaces")),
            1 => (HardcodedNumbers.Load("Types_SwingBridge_1_Coordinates"), HardcodedNumbers.Load("Types_SwingBridge_1_Frames"), HardcodedNumbers.Load("Types_SwingBridge_1_RemovedFaces")),
            _ => (HardcodedNumbers.Load("Types_SwingBridge_2_Coordinates"), HardcodedNumbers.Load("Types_SwingBridge_2_Frames"), HardcodedNumbers.Load("Types_SwingBridge_2_RemovedFaces"))};
        var positions = new Vector3[source.Length];
        var first = new Vector3[data.Item2.I32.Length];
        var second = new Vector3[first.Length];
        var third = new Vector3[first.Length];
        var coordinates = new[]
        {
            source,
            positions,
            first,
            second,
            third
        };
        var parameters = new[]
        {
            delta,
            Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[0],
            Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[1]
        };
        AffineGeometry.Execute(data.Item1, Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.I32[0], coordinates, Array.Empty<float[]>(), parameters);
        AffineGeometry.Execute(data.Item1, Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.I32[1], coordinates, Array.Empty<float[]>(), parameters);
        var frames = new KeyValuePair<int, Matrix4x4>[first.Length];
        for (var i = Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.I32[2]; i < frames.Length; i++)
        {
            var matrix = new Matrix4x4(new Vector4(first[i].x, first[i].y, first[i].z, Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[2]), new Vector4(second[i].x, second[i].y, second[i].z, Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[3]), new Vector4(third[i].x, third[i].y, third[i].z, Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[4]), new Vector4(Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[5], Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[6], Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[7], Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.F32[8]));
            frames[i] = new KeyValuePair<int, Matrix4x4>(data.Item2.I32[i], matrix);
        }

        var removed = new bool[indices.Length / Numeric_Types_SwingBridge_SwingBridgeStructure_cs.Values.I32[3]];
        foreach (var face in data.Item3.I32)
            removed[face] = true;
        return new MovableStructureModel.Plan(source, positions, new[] { indices }, new[] { removed }, reconstructsAuthoredPositions: true, frameTransforms: frames);
    }
}

// Embedded numerical arrays: Types_SwingBridge_SwingBridgeStructure_cs
internal static class Numeric_Types_SwingBridge_SwingBridgeStructure_cs
{
    static Numeric_Types_SwingBridge_SwingBridgeStructure_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_SwingBridge_SwingBridgeStructure_cs");
}
