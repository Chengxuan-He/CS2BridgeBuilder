using System.Linq;
using System;
using UnityEngine;

namespace BridgeBuilder.Bridges;

// Evaluated selected-road dimensions in mechanism space; never prototype dimensions.
internal sealed class MovableSelectedRoadLayout
{
    internal readonly bool[] SidewalkOccurrences;
    internal readonly string Prototype;
    internal readonly float[] CarLaneCenters;
    internal readonly MovableRoadLaneLayout.Lane[] Lanes;
    internal readonly float[] LaneStations;
    internal MovableRoadLaneLayout.Boundary[] LaneBoundariesAt(float objectZ)
        => MovableRoadLaneLayout.BoundariesAt(Lanes, objectZ);
    internal readonly Vector2 SurfaceSpan;
    internal readonly Vector2 LeftSidewalk, RightSidewalk;

    internal MovableSelectedRoadLayout(MovableClosedRoad.Result road, Pose roadToObject, string prototype)
    {
        Prototype = prototype;
        var lanes = new System.Collections.Generic.List<MovableRoadLaneLayout.Lane>();
        foreach (var lane in road.RoadLanes)
        {
            var start = roadToObject.rotation * lane.Start + roadToObject.position;
            var control1 = roadToObject.rotation * lane.Control1 + roadToObject.position;
            var control2 = roadToObject.rotation * lane.Control2 + roadToObject.position;
            var end = roadToObject.rotation * lane.End + roadToObject.position;
            var transverse = roadToObject.rotation * Vector3.right;
            lanes.Add(new MovableRoadLaneLayout.Lane(start.x,start.z,control1.x,control1.z,
                control2.x,control2.z,end.x,end.z,lane.Width,lane.StartWidth,lane.EndWidth,
                transverse.x,lane.Type,(uint)lane.Flags));
        }
        lanes.Sort((a,b) => a.Left.CompareTo(b.Left));
        Lanes = lanes.ToArray();
        var stations = new System.Collections.Generic.SortedSet<float>();
        foreach(var lane in Lanes) { stations.Add(lane.StartZ); stations.Add(lane.EndZ); }
        LaneStations = new float[stations.Count]; stations.CopyTo(LaneStations);
        var carCenters = new System.Collections.Generic.List<float>();
        foreach(var center in road.CarLaneCenters)
        {
            var x=(roadToObject.rotation*center+roadToObject.position).x;
            if(!carCenters.Exists(value => Mathf.Abs(value-x)<.01f)) carCenters.Add(x);
        }
        carCenters.Sort();
        CarLaneCenters=carCenters.ToArray();
        SidewalkOccurrences = new bool[road.Occurrences.Length];
        var total = new Vector2(float.PositiveInfinity, float.NegativeInfinity);
        var spans = Enumerable.Repeat(total, road.Occurrences.Length).ToArray();
        foreach (var face in road.Triangles)
        {
            float X(Vector3 position) => (roadToObject.rotation * position + roadToObject.position).x;
            float a = X(face.A.Position), b = X(face.B.Position), c = X(face.C.Position);
            var span = new Vector2(Math.Min(a,Math.Min(b,c)), Math.Max(a,Math.Max(b,c)));
            Extend(ref total, span);
            if (!road.Sidewalks.Walk(face)) continue;
            Extend(ref spans[face.Occurrence], span);
            SidewalkOccurrences[face.Occurrence] = true;
        }
        SurfaceSpan = total;
        var left = new Vector2(float.PositiveInfinity, float.NegativeInfinity);
        var right = left;
        foreach (var span in spans)
        {
            if (!(span.y > span.x)) continue;
            if (span.x + span.y < 0) Extend(ref left, span);
            else Extend(ref right, span);
        }
        LeftSidewalk = left.y > left.x ? left : Vector2.zero;
        RightSidewalk = right.y > right.x ? right : Vector2.zero;
    }

    private static void Extend(ref Vector2 target, Vector2 span)
    { target.x = Mathf.Min(target.x, span.x); target.y = Mathf.Max(target.y, span.y); }
}
