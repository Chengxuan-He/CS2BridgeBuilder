using System.Collections;
using System.Runtime.InteropServices;
using BridgeBuilder.Bridges;
using Colossal.Mathematics;
using Unity.Mathematics;
using UnityEngine;
using static BridgeBuilder.Bridges.MovableRoadGeometry;

internal static class CpuRoadCheck
{
    private sealed class Repeated(Triangle face, int count) : IReadOnlyList<Triangle>
    {
        public int Count => count;
        public Triangle this[int index] => face;
        public IEnumerator<Triangle> GetEnumerator() => Enumerable.Repeat(face, count).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    internal static void Run(bool stress)
    {
        static Vertex Point(float x, float z, bool wide) => new(new Vector3(x, 5, z), Vector3.up,
            new Vector4(1, 0, 0, -1), new Vector4(x, z, wide ? 1 : 0, 0), new Color(0, .5f, 1, .25f));
        static Triangle Face(int slot, int ordinal, bool wide = false)
            => new(Point(-1,-1,wide), Point(0,1,wide), Point(1,-1,wide), slot, ordinal, ordinal);
        var left = new Partition(3);
        var right = new Partition(7);
        var split = new Partition(Matrix4x4.identity, left, right);
        var source = new[] { Face(0,0), Face(3,1), Face(1,2), Face(2,3,true) };
        var occurrences = new[] { Partition.Gap, left, split, right };
        var aliases = new[] { 0, 1, 0, 0 };
        var prepared = MovableRoadGpu.PrepareCpu(source, split, occurrences, null, aliases,
            null, null, true, default, out var capture);
        Check(TryBind(source, split, 8, 4, out var reference, out _, occurrencePartitions: occurrences),
            "Reference construction failed");
        Check(prepared.TriangleCount == 5 && reference.Length == prepared.TriangleCount &&
            capture.SequenceEqual(reference), "Lost bone, source provenance or stable order");
        Check(prepared.Slots.SequenceEqual(new[] { 1, 2 }) && prepared.Counts.SequenceEqual(new[] { 3, 2 }) &&
            prepared.UvDimensions.SequenceEqual(new[] { 2, 4 }), "Gap or aliased material mapping changed");
        int expectedBytes = 0;
        for (int i = 0; i < prepared.Slots.Length; i++)
        {
            int alias = aliases[prepared.Slots[i]], dimension = prepared.UvDimensions[i], size = prepared.Counts[i] * 3;
            var bytes = prepared.Bytes.AsSpan(prepared.WordOffsets[i] * 4);
            var words = MemoryMarshal.Cast<byte, uint>(bytes);
            var floats = MemoryMarshal.Cast<byte, float>(bytes);
            int j = 0;
            foreach (var bound in reference.Where(x => aliases[x.Geometry.Material] == alias))
            foreach (var v in new[] { bound.Geometry.A, bound.Geometry.B, bound.Geometry.C })
            {
                for (int k = 0; k < 3; k++) Check(floats[j * 3 + k] == v.Position[k], "Position");
                Check(words[3*size+j] == MathUtils.NormalToOctahedral((float3)v.Normal), "Normal");
                Check(words[4*size+j] == MathUtils.TangentToOctahedral((float4)v.Tangent), "Tangent");
                for (int k = 0; k < dimension; k++)
                    Check(floats[5*size+j*dimension+k] == v.UV[k], "UV");
                int color = (5+dimension)*size;
                Check(words[color+j] == 0x40ff8000u && words[color+size+j] == bound.Bone &&
                    words[color+2*size+j] == j, "Color, bone or group-local index");
                j++;
            }
            expectedBytes += size * (8 + dimension) * 4;
        }
        Check(prepared.Bytes.Length == expectedBytes, "Unexpected final buffer length");
        var byFace = source.ToDictionary(t => (t.Occurrence,t.SourceTriangle), _ => Partition.Gap);
        var empty = MovableRoadGpu.PrepareCpu(source, left, occurrences, byFace, aliases, null, null,
            false, default, out var replay);
        Check(empty.Bytes.Length == 0 && empty.Slots.Length == 0 && replay.Length == 0, "Face gap precedence");
        using var stop = new CancellationTokenSource();
        int visits = 0;
        var repeated = new Repeated(source[0], 512);
        try
        {
            MovableRoadGpu.PrepareCpu(repeated,left,null,null,aliases, t => {
                if (++visits == 520) stop.Cancel();
                return t;
            }, null, false, stop.Token, out _);
            throw new Exception("Abandoned CPU output published");
        }
        catch (OperationCanceledException) { Check(visits < 1024, "Late cancellation"); }
        MovableRoadGpu.RequireGpuCapacity(2_000_000);
        try { MovableRoadGpu.RequireGpuCapacity(2_000_001); throw new Exception("Capacity routing"); }
        catch (InvalidOperationException) { }
        Console.WriteLine("PASS CPU road capture, aliases, gaps, split, UV2/4, all streams, capacity and cancellation");
        if (!stress) return;
        var large = new Repeated(source[0], 2_000_001);
        var bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        var output = MovableRoadGpu.PrepareCpu(large, left, null, null, aliases, null, null, false, default, out var noCapture);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;
        Check(output.Bytes.Length == large.Count * 120 && noCapture.Length == 0 &&
            allocated - output.Bytes.Length < 1024 * 1024, "Duplicate bulk allocation");
        Console.WriteLine($"PASS synthetic leaf triangles={large.Count} finalBytes={output.Bytes.Length} managedBytes={allocated}");
    }
}
