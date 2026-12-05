using System;
using System.Collections.Generic;
using UnityEngine;

namespace BridgeBuilder.Bridges;

// The caller supplies the constructed plate underside in the decal's object frame.
// Native decals fade near both depth boundaries: keep their original center and
// shorten depth symmetrically, leaving clearance to that actual underside.
internal static class MovableDecalReceiverDepth
{
    internal static MovableNativeDecals.Region Trim(MovableNativeDecals.Region region,
        IReadOnlyList<MovableRoadGeometry.Triangle> projectionStops)
    {
        float highest = float.NegativeInfinity;
        foreach (var face in projectionStops)
        {
            if (!region.Overlaps(face)) continue;
            Vector3 Local(Vector3 point)
            {
                var delta = point - region.Center;
                return new Vector3(Vector3.Dot(delta, region.Right), Vector3.Dot(delta, region.Up),
                    Vector3.Dot(delta, region.Forward));
            }
            var polygon = new List<Vector3> { Local(face.A.Position), Local(face.B.Position), Local(face.C.Position) };
            polygon = Clip(polygon, 0, region.Half.x, 1);
            polygon = Clip(polygon, 0, region.Half.x, -1);
            polygon = Clip(polygon, 2, region.Half.z, 1);
            polygon = Clip(polygon, 2, region.Half.z, -1);
            foreach (var point in polygon) highest = Math.Max(highest, point.y);
        }
        // Half the measured center-to-underside separation gives the underside
        // a geometric margin without putting the running surface in native fade.
        var half = Math.Min(region.Half.y, -highest * .5f);
        return new MovableNativeDecals.Region(region, -half, half);
    }

    private static List<Vector3> Clip(List<Vector3> polygon, int axis, float half, int sign)
    {
        var output = new List<Vector3>();
        if (polygon.Count == 0) return output;
        var previous = polygon[polygon.Count - 1];
        var pd = half - sign * previous[axis];
        foreach (var point in polygon)
        {
            var d = half - sign * point[axis];
            if ((d >= 0) != (pd >= 0)) output.Add(Vector3.LerpUnclamped(previous, point, pd / (pd - d)));
            if (d >= 0) output.Add(point);
            previous = point; pd = d;
        }
        return output;
    }
}
