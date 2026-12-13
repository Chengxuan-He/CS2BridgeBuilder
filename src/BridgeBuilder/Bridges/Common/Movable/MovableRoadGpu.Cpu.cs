using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Colossal.Mathematics;
using Unity.Mathematics;
using UnityEngine;
using static BridgeBuilder.Bridges.MovableRoadGeometry;

namespace BridgeBuilder.Bridges;

internal static partial class MovableRoadGpu
{
    // A generation scheduling decision. Both limits select the complete CPU route.
    internal static void RequireGpuCapacity(long triangles)
    {
        if (triangles > 2_000_000)
            throw new InvalidOperationException("GPU road working capacity exceeded.");
    }

    internal sealed partial class Prepared
    {
        internal byte[] Bytes = Array.Empty<byte>();
        internal int[] Slots = Array.Empty<int>(), Counts = Array.Empty<int>(), WordOffsets = Array.Empty<int>(), UvDimensions = Array.Empty<int>();
        internal Bounds[] Bounds = Array.Empty<Bounds>();
        internal int TriangleCount;
        internal Vector3 Minimum, Maximum;
    }

    // The CPU encoder writes the same planar streams consumed by Prepared.ModelsAsync.
    // Only replay captures keep a second, ungrouped copy of the bound triangle stream.
    internal static Prepared PrepareCpu(IReadOnlyList<Triangle> source, Partition partition,
        IReadOnlyList<Partition>? occurrences,
        IReadOnlyDictionary<(int Occurrence, int SourceTriangle), Partition>? faces,
        int[] aliases, Func<Triangle, Triangle>? transform, Matrix4x4[]? inverse, bool capture,
        CancellationToken cancellation, out BoundTriangle[] captured)
    {
        void Visit(Action<BoundTriangle> emit)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if ((i & 255) == 0) cancellation.ThrowIfCancellationRequested();
                var triangle = source[i];
                Emit(transform == null ? triangle : transform(triangle), partition, occurrences, faces, emit);
            }
        }

        // Use the first *surviving* slot for each borrowed Surface, including when an
        // earlier occurrence of that Surface lies wholly in a gap.
        var first = Enumerable.Repeat(int.MaxValue, aliases.Length).ToArray();
        var counts = new int[aliases.Length];
        var wide = new bool[aliases.Length];
        static bool Wide(Vertex v) => v.UV.z != 0 || v.UV.w != 0;
        Visit(t =>
        {
            var g = t.Geometry;
            int alias = aliases[g.Material];
            first[alias] = Math.Min(first[alias], g.Material);
            counts[alias] = checked(counts[alias] + 1);
            wide[alias] |= Wide(g.A) || Wide(g.B) || Wide(g.C);
        });
        cancellation.ThrowIfCancellationRequested();
        var slots = first.Where(slot => slot != int.MaxValue).OrderBy(slot => slot).ToArray();
        var result = new Prepared
        {
            Slots = slots, Counts = new int[slots.Length], WordOffsets = new int[slots.Length],
            UvDimensions = new int[slots.Length], Bounds = new Bounds[slots.Length]
        };
        var group = new int[aliases.Length];
        int words = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            int alias = aliases[slots[i]];
            group[alias] = i;
            result.Counts[i] = counts[alias];
            result.UvDimensions[i] = wide[alias] ? 4 : 2;
            result.WordOffsets[i] = words;
            words = checked(words + counts[alias] * 3 * (8 + result.UvDimensions[i]));
            result.TriangleCount = checked(result.TriangleCount + counts[alias]);
        }
        result.Bytes = new byte[checked(words * 4)];
        var replay = capture ? new BoundTriangle[result.TriangleCount] : Array.Empty<BoundTriangle>();
        var cursor = new int[slots.Length];
        int emitted = 0;
        Visit(bound =>
        {
            if (inverse != null) bound = InBindPose(bound, inverse);
            if (capture) replay[emitted] = bound;
            var t = bound.Geometry;
            int slot = group[aliases[t.Material]];
            if (emitted++ == 0) result.Minimum = result.Maximum = t.A.Position;
            if (cursor[slot] == 0) result.Bounds[slot] = new Bounds(t.A.Position, Vector3.zero);
            Write(t.A, bound.Bone, slot);
            Write(t.B, bound.Bone, slot);
            Write(t.C, bound.Bone, slot);
        });
        captured = replay;
        return result;

        void Write(Vertex v, uint bone, int slot)
        {
            int index = cursor[slot]++, size = result.Counts[slot] * 3, dim = result.UvDimensions[slot];
            var bytes = result.Bytes.AsSpan(result.WordOffsets[slot] * 4);
            var stream = MemoryMarshal.Cast<byte, uint>(bytes);
            stream[index * 3] = Bits(v.Position.x);
            stream[index * 3 + 1] = Bits(v.Position.y);
            stream[index * 3 + 2] = Bits(v.Position.z);
            stream[size * 3 + index] = MathUtils.NormalToOctahedral((float3)v.Normal);
            stream[size * 4 + index] = MathUtils.TangentToOctahedral((float4)v.Tangent);
            for (int k = 0; k < dim; k++) stream[size * 5 + index * dim + k] = Bits(v.UV[k]);
            int color = size * (5 + dim);
            for (int k = 0; k < 4; k++) bytes[(color + index) * 4 + k] = (byte)Mathf.RoundToInt(Mathf.Clamp01(v.Color[k]) * 255f);
            stream[color + size + index] = bone;
            stream[color + size * 2 + index] = (uint)index;
            result.Bounds[slot].Encapsulate(v.Position);
            result.Minimum = Vector3.Min(result.Minimum, v.Position);
            result.Maximum = Vector3.Max(result.Maximum, v.Position);
        }
    }

    private static uint Bits(float value) => unchecked((uint)BitConverter.SingleToInt32Bits(value));
}
