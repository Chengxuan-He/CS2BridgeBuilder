using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace BridgeBuilder.Runtime;

internal static class BridgePreviewFraming
{
    // One detached accumulator per composition. The renderer needs coordinates
    // before the native instance transform, while camera fitting uses view space.
    internal sealed class LocalEnvelope
    {
        internal Bounds Bounds;
        internal LocalEnvelope(Bounds native) => Bounds = native;
        internal void Include(Vector3 local) => Bounds.Encapsulate(local);
    }

    // Ordered contributions preserve rounding when deferred meshes and immediate bounds interleave.
    internal readonly struct Contribution
    {
        private readonly Bounds _bounds;
        private readonly Func<CancellationToken, Bounds>? _measure;
        internal Contribution(Bounds bounds) { _bounds = bounds; _measure = null; }
        internal Contribution(Func<CancellationToken, Bounds> measure) { _bounds = default; _measure = measure; }
        internal Bounds Measure(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return _measure == null ? _bounds : _measure(token);
        }
    }

    internal static Bounds MeasureBatch(IReadOnlyList<Contribution> contributions, CancellationToken token = default)
    {
        var result = contributions[0].Measure(token);
        for (var i = 1; i < contributions.Count; i++) result.Encapsulate(contributions[i].Measure(token));
        return result;
    }

    internal static Bounds Measure(int vertexCount, IReadOnlyList<int> indices, Func<int, Vector3> transform,
        CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var points=new Vector3[vertexCount];var evaluated=new bool[vertexCount];
        Vector3 Point(int index)
        {
            if(evaluated[index])return points[index];
            evaluated[index]=true;
            return points[index]=transform(index);
        }
        var result=new Bounds(Point(indices[0]),Vector3.zero);
        // Keep native Bounds' original accumulation/rounding order, including repeated indices.
        int count = 0;
        foreach (var index in indices)
        {
            if ((count++ & 1023) == 0) token.ThrowIfCancellationRequested();
            result.Encapsulate(Point(index));
        }
        return result;
    }
}
