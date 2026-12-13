using System;
using System.Collections.Generic;
using UnityEngine;

namespace BridgeBuilder.Bridges;

/// <summary>
/// Cuts already evaluated road triangles at recorded seam frames. This is construction of a new
/// road surface, not classification or widening of the mechanism's authored structure.
/// </summary>
internal static class MovableRoadGeometry
{
    internal readonly struct Vertex
    {
        internal readonly Vector3 Position, Normal;
        internal readonly Vector4 Tangent, UV;
        internal readonly Color Color;
        internal Vertex(Vector3 position, Vector3 normal, Vector4 tangent, Vector4 uv, Color color)
        { Position = position; Normal = normal; Tangent = tangent; UV = uv; Color = color; }

        internal static Vertex Interpolate(Vertex a, Vertex b, float t)
        {
            var normal = Vector3.LerpUnclamped(a.Normal, b.Normal, t).normalized;
            var tangent = Vector4.LerpUnclamped(a.Tangent, b.Tangent, t);
            var direction = ((Vector3)tangent - normal * Vector3.Dot(normal, tangent)).normalized;
            return new Vertex(Vector3.LerpUnclamped(a.Position, b.Position, t), normal,
                new Vector4(direction.x, direction.y, direction.z, a.Tangent.w),
                Vector4.LerpUnclamped(a.UV, b.UV, t), Color.LerpUnclamped(a.Color, b.Color, t));
        }
    }

    /// <summary>
    /// A complete binary partition avoids overlapping independently specified regions.
    /// Internal nodes split at seam-local z=0. Leaves carry native bone ARRAY indices
    /// or explicitly exclude a measured expansion/leaf gap from generated geometry.
    /// Matrix and tree membership come from immutable offline archetype measurements.
    /// </summary>
    internal sealed class Partition
    {
        internal static readonly Partition Gap = new();
        internal readonly Matrix4x4 ObjectToSeam;
        internal readonly Partition? Negative, Positive;
        internal readonly int Bone;
        internal readonly bool IsGap;
        private Partition() { IsGap = true; Bone = -1; ObjectToSeam = Matrix4x4.identity; }
        internal Partition(int bone) { Bone = bone; ObjectToSeam = Matrix4x4.identity; }
        internal Partition(Matrix4x4 objectToSeam, Partition negative, Partition positive)
        { Bone = -1; ObjectToSeam = objectToSeam; Negative = negative; Positive = positive; }
    }

    internal readonly struct Triangle
    {
        internal readonly Vertex A, B, C;
        internal readonly int Material, Occurrence, SourceTriangle;
        internal Triangle(Vertex a, Vertex b, Vertex c, int material, int occurrence, int sourceTriangle)
        { A = a; B = b; C = c; Material = material; Occurrence = occurrence; SourceTriangle = sourceTriangle; }
    }

    internal readonly struct BoundTriangle
    {
        internal readonly Triangle Geometry;
        internal readonly uint Bone;
        internal BoundTriangle(Triangle geometry, uint bone) { Geometry = geometry; Bone = bone; }
    }

    // Clip and choose the native bone in the physical closed frame first. The
    // selected road then enters the source mechanism's authored skin space.
    internal static BoundTriangle InBindPose(BoundTriangle bound, Matrix4x4[] inverse)
    {
        var t = bound.Geometry;
        var matrix = inverse[bound.Bone];
        var normalMatrix = matrix.inverse.transpose;
        Vertex Move(Vertex v)
        {
            var normal = normalMatrix.MultiplyVector(v.Normal).normalized;
            var tangent = matrix.MultiplyVector((Vector3)v.Tangent).normalized;
            return new Vertex(matrix.MultiplyPoint3x4(v.Position), normal,
                new Vector4(tangent.x, tangent.y, tangent.z, v.Tangent.w), v.UV, v.Color);
        }
        return new BoundTriangle(new Triangle(Move(t.A), Move(t.B), Move(t.C),
            t.Material, t.Occurrence, t.SourceTriangle), bound.Bone);
    }

    // A repeating UV projection must stay invertible over the interpolated normal
    // field, not merely at its endpoints. Opposite signs cross a singular frame.
    internal static bool CanRepeatProjection(Vector4 u, Vector4 v, Vector3 plane,
        Vector3 a, Vector3 b, Vector3 c)
    {
        var gradientNormal = Vector3.Cross((Vector3)u, (Vector3)v);
        var determinant = Vector3.Dot(gradientNormal, plane);
        if (Mathf.Abs(determinant) <= 1e-10f) return false;
        var sign = determinant > 0f ? 1f : -1f;
        bool Compatible(Vector3 normal)
        {
            var value = Vector3.Dot(gradientNormal, normal) * sign;
            return value > 1e-10f;
        }
        return Compatible(a) && Compatible(b) && Compatible(c);
    }

    // The selected road and the native mechanism have different local origins. A measured
    // rigid pose aligns newly evaluated road/lane vertices; authored structure stays untouched.
    // Texture coordinates and source provenance are preserved after appearance evaluation.
    internal static Triangle[] InFrame(IReadOnlyList<Triangle> source, Pose pose)
    {
        var q = pose.rotation.normalized;
        var result = new Triangle[source.Count];
        for (var i = 0; i < result.Length; i++) result[i] = Transform(source[i], q, pose.position);
        return result;
    }

    internal static Triangle Transform(Triangle t, Quaternion q, Vector3 offset)
    {
        Vertex Move(Vertex v)
        {
            var tangent = q * new Vector3(v.Tangent.x, v.Tangent.y, v.Tangent.z);
            return new Vertex(q * v.Position + offset, q * v.Normal,
                new Vector4(tangent.x, tangent.y, tangent.z, v.Tangent.w), v.UV, v.Color);
        }
        return new Triangle(Move(t.A), Move(t.B), Move(t.C),
            t.Material, t.Occurrence, t.SourceTriangle);
    }

    // Compose measured trees before clipping. Intermediate physical polygons are
    // not triangulated and therefore cannot seed artificial appearance diagonals.
    // Labels [0,count) are fixed; [count,2*count) retain the moving-domain marker.
    internal static Partition CombinePartitions(Partition physical,Partition appearance,
        Matrix4x4 sourceToPhysical,IReadOnlyList<bool> movingBones,int appearanceCount)
    {
        var clones=new Dictionary<(Partition,bool),Partition>();
        Partition Appearance(Partition node,bool moving)
        {
            if(node.IsGap)return Partition.Gap;
            if(clones.TryGetValue((node,moving),out var known))return known;
            var result=node.Bone>=0?new Partition(node.Bone+(moving?appearanceCount:0)):
                new Partition(node.ObjectToSeam,Appearance(node.Negative!,moving),Appearance(node.Positive!,moving));
            clones.Add((node,moving),result);return result;
        }
        Partition Physical(Partition node)
        {
            if(node.IsGap)return Partition.Gap;
            if(node.Bone>=0)return Appearance(appearance,movingBones[node.Bone]);
            return new Partition(node.ObjectToSeam*sourceToPhysical,Physical(node.Negative!),Physical(node.Positive!));
        }
        var combined=Physical(physical);
        return combined;
    }

    internal static bool TryBind(IReadOnlyList<Triangle> source, Partition partition, int boneCount,
        int materialCount, out BoundTriangle[] result, out string? error, bool allowEmpty = false,
        IReadOnlyList<Partition>? occurrencePartitions = null,
        IReadOnlyDictionary<(int Occurrence, int SourceTriangle), Partition>? trianglePartitions = null)
    {
        result = Array.Empty<BoundTriangle>(); error = null;
        if (source.Count == 0) return true;
        var count = 0;
        // These callers need a flat array. Count first so a geometric List growth and
        // a final ToArray never coexist with another full set of bound triangles.
        void Visit(Action<BoundTriangle> emit)
        {
            for (var i = 0; i < source.Count; i++)
                Emit(source[i], partition, occurrencePartitions, trianglePartitions, emit);
        }
        Visit(_ => count = checked(count + 1));
        var output = new BoundTriangle[count];
        int index = 0;
        Visit(t => output[index++] = t);
        result = output;
        return true;
    }

    internal static void Emit(Triangle triangle, Partition partition,
        IReadOnlyList<Partition>? occurrences,
        IReadOnlyDictionary<(int Occurrence, int SourceTriangle), Partition>? faces,
        Action<BoundTriangle> emit)
    {
        var selected = faces != null ? faces[(triangle.Occurrence, triangle.SourceTriangle)]
            : occurrences != null ? occurrences[triangle.Occurrence] : partition;
        if (selected.IsGap) return;
        if (selected.Bone >= 0) emit(new BoundTriangle(triangle, (uint)selected.Bone));
        else Split(new List<ClipVertex>(3) { new(triangle.A), new(triangle.B), new(triangle.C) },
            selected, triangle, emit);
    }

    // Keep construction positions in double precision through every partition node.
    // Native Float32 rounding belongs at the final leaf, not on an intermediate edge
    // which a later plane will intersect again. Attribute interpolation is unchanged.
    private readonly struct ClipVertex
    {
        internal readonly Vertex Attributes;
        internal readonly double X, Y, Z;
        internal ClipVertex(Vertex value) : this(value, value.Position.x, value.Position.y, value.Position.z) { }
        internal ClipVertex(Vertex value, double x, double y, double z)
        { Attributes = value; X = x; Y = y; Z = z; }
        internal double Coordinate(int axis) => axis == 0 ? X : axis == 1 ? Y : Z;
        internal Vertex Finish() => new(new Vector3((float)X, (float)Y, (float)Z),
            Attributes.Normal, Attributes.Tangent, Attributes.UV, Attributes.Color);
    }

    private static void Split(List<ClipVertex> polygon, Partition partition, Triangle source,
        Action<BoundTriangle> output)
    {
        if (polygon.Count < 3 || partition.IsGap) return;
        if (partition.Bone >= 0)
        {
            for (var i = 1; i + 1 < polygon.Count; i++)
            {
                var a = polygon[0].Finish(); var b = polygon[i].Finish(); var c = polygon[i + 1].Finish();
                output(new BoundTriangle(new Triangle(a, b, c, source.Material,
                    source.Occurrence, source.SourceTriangle), (uint)partition.Bone));
            }
            return;
        }

        var negative = new List<ClipVertex>(); var positive = new List<ClipVertex>();
        var hasNegative = false; var hasPositive = false;
        var distances=SeamDistances(partition.ObjectToSeam,polygon);
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i]; var b = polygon[(i + 1) % polygon.Count];
            var da = distances[i];
            var db = distances[(i+1)%polygon.Count];
            if (da <= 0f) negative.Add(a);
            if (da >= 0f) positive.Add(a);
            hasNegative |= da < 0f; hasPositive |= da > 0f;
            if ((da < 0f && db > 0f) || (da > 0f && db < 0f))
            {
                // Opposite triangle edge directions must create the same Float32 point.
                var start=a;var end=b;double ds=da,de=db;
                for(int axis=0;axis<3;axis++)
                {
                    int order=a.Coordinate(axis).CompareTo(b.Coordinate(axis));
                    if(order==0)continue;
                    if(order>0){start=b;end=a;ds=db;de=da;}
                    break;
                }
                double t=ds/(ds-de);
                var value=Vertex.Interpolate(start.Attributes,end.Attributes,(float)t);
                var vertex=new ClipVertex(value, start.X+(end.X-start.X)*t,
                    start.Y+(end.Y-start.Y)*t, start.Z+(end.Z-start.Z)*t);
                negative.Add(vertex); positive.Add(vertex);
            }
        }
        // A coplanar triangle is assigned once. Border vertices may be duplicated on two leaves;
        // this is deliberate: their bone indices must remain independent when the bridge opens.
        if (!hasNegative && !hasPositive) Split(polygon, partition.Positive!, source, output);
        else
        {
            if (hasNegative) Split(negative, partition.Negative!, source, output);
            if (hasPositive) Split(positive, partition.Positive!, source, output);
        }
    }

    private static double[] SeamDistances(Matrix4x4 frame,IReadOnlyList<ClipVertex> polygon)
    {
        var values=new double[polygon.Count];var errors=new double[polygon.Count];
        bool reliable=false;
        for(int i=0;i<values.Length;i++)
        {
            var p=polygon[i];
            values[i]=PlaneValue(frame,p.X,p.Y,p.Z,out errors[i]);
            reliable|=Math.Abs(values[i])>errors[i];
        }
        if(reliable)
            for(int i=0;i<values.Length;i++)
                if(Math.Abs(values[i])<=errors[i])values[i]=0;
        return values;
    }

    private static double PlaneValue(Matrix4x4 frame,Vector3 position,out double error)
        => PlaneValue(frame,position.x,position.y,position.z,out error);

    private static double PlaneValue(Matrix4x4 frame,double px,double py,double pz,out double error)
    {
        double x=(double)frame[2,0]*px,y=(double)frame[2,1]*py,
            z=(double)frame[2,2]*pz,w=frame[2,3];
        const double unitRoundoff=1.0/16777216.0;
        const double gamma6=6*unitRoundoff/(1-6*unitRoundoff);
        error=gamma6*(Math.Abs(x)+Math.Abs(y)+Math.Abs(z)+Math.Abs(w));
        return x+y+z+w;
    }

    internal static double SeamDistance(Matrix4x4 frame,Vector3 position)
    {
        double value=PlaneValue(frame,position,out var error);
        return Math.Abs(value)<=error?0:value;
    }

    internal static double[] SeamDistances(Matrix4x4 frame,IReadOnlyList<Vertex> polygon)
    {
        var values=new double[polygon.Count];var errors=new double[polygon.Count];
        bool reliable=false;
        for(int i=0;i<values.Length;i++)
        {
            values[i]=PlaneValue(frame,polygon[i].Position,out errors[i]);
            reliable|=Math.Abs(values[i])>errors[i];
        }
        // Rounding uncertainty alone does not prove that a complete thin polygon
        // is coplanar. Preserve its exact double-side classification, especially
        // at a gap boundary; otherwise a genuine narrow wrap cell can disappear.
        if(reliable)
            for(int i=0;i<values.Length;i++)
                if(Math.Abs(values[i])<=errors[i])values[i]=0;
        return values;
    }

}
