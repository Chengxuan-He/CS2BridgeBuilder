using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace BridgeBuilder.Runtime;

// Detached, world-space boundary extraction. A lower rim has one incident
// rising wall per edge. A cap, a tile seam or another support cancels it.
internal static class BridgePreviewBottom
{
    internal const float Weld = .0001f;
    internal readonly struct Face
    {
        internal readonly float3 A, B, C;
        internal readonly int Part, Vertex, Next, Third;
        internal Face(float3 a, float3 b, float3 c, int part, int vertex, int next, int third)
        { A=a; B=b; C=c; Part=part; Vertex=vertex; Next=next; Third=third; }
    }

    // Sweep strips span a nonvertical X interval. Preserve their rim coordinates
    // and fold depth into the incident wall triangle, including after seat clipping.
    internal static float3 Weights(float3 point, float3 a, float3 b, float3 third)
    {
        float t = math.saturate((point.x - a.x) / (b.x - a.x));
        float depth = math.abs(point.z - math.lerp(a.z, b.z, t));
        float rise = math.max(Weld, third.y - a.y);
        float v = 0.5f * (depth / (rise + depth));
        return new float3((1f - v) * (1f - t), (1f - v) * t, v);
    }

    private sealed class Rim
    {
        internal readonly int A, B, Part, Vertex, Next, Third;
        internal bool Open;
        internal Rim(int a, int b, int part, int vertex, int next, int third, bool open)
        { A=a; B=b; Part=part; Vertex=vertex; Next=next; Third=third; Open=open; }
    }

    internal sealed class Builder
    {
        private readonly Dictionary<int3,int> _ids = new();
        private readonly List<float3> _points = new();
        private readonly Dictionary<(int,int),Rim> _edges = new();

        // Subtract coplanar seats even when their tessellation does not match
        // the lower loop. A large slab may cover only part of a smaller foot.
        private readonly Dictionary<int,List<(float3 A,float3 B,float3 C)>> _seats = new();

        internal void Seat(float3 a,float3 b,float3 c)
        {
            if (Math.Abs(b.y-a.y)>Weld || Math.Abs(c.y-a.y)>Weld) return;
            var level=(int)math.round(a.y/Weld);
            if (!_seats.TryGetValue(level,out var list)) _seats.Add(level,list=new());
            if (math.cross(b-a,c-a).y>0) (b,c)=(c,b);
            list.Add((a,b,c));
        }

        private void Uncovered(Face face,List<Face> output)
        {
            if (!_seats.TryGetValue((int)math.round(face.A.y/Weld),out var seats))
            { output.Add(face); return; }
            var lo=math.min(face.A,math.min(face.B,face.C)).xz;
            var hi=math.max(face.A,math.max(face.B,face.C)).xz;
            var parts=new List<Face>{face};
            foreach(var (a,b,c) in seats)
            {
                if(parts.Count==0) break;
                if(math.any(math.min(a,math.min(b,c)).xz>=hi) || math.any(math.max(a,math.max(b,c)).xz<=lo)) continue;
                var remaining=new List<Face>();
                foreach(var part in parts)
                {
                    var polygon=new List<float3>{part.A,part.B,part.C};
                    Cut(a,b);
                    Cut(b,c);
                    Cut(c,a);
                    void Cut(float3 start,float3 end)
                    {
                        if(polygon.Count<3) return;
                        var inside=new List<float3>();
                        var outside=new List<float3>();
                        float Side(float3 point) => math.cross(point-start,end-start).y;
                        var p=polygon[polygon.Count-1];
                        float u=Side(p);
                        foreach(var q in polygon)
                        {
                            float v=Side(q);
                            if((u<0)!=(v<0))
                            {
                                var cross=math.lerp(p,q,u/(u-v));
                                inside.Add(cross);
                                outside.Add(cross);
                            }
                            (v<0 ? outside : inside).Add(q);
                            p=q;
                            u=v;
                        }
                        for(int i=2;i<outside.Count;i++)
                        {
                            var x=outside[0];var y=outside[i-1];var z=outside[i];
                            if(math.cross(y-x,z-x).y < -Weld*Weld)
                                remaining.Add(new Face(x,y,z,face.Part,face.Vertex,face.Next,face.Third));
                        }
                        polygon=inside;
                    }
                }
                parts=remaining;
            }
            output.AddRange(parts);
        }

        private int Id(float3 point)
        {
            var key = (int3)math.round(point / Weld);
            if (!_ids.TryGetValue(key, out int id))
            {
                id = _points.Count;
                _ids.Add(key,id);
                _points.Add(point);
            }
            return id;
        }

        internal void Add(float3[] points, int[] triangles, int part)
        {
            for (int i=0; i<triangles.Length; i+=3)
            for (int j=0; j<3; j++)
            {
                int v=triangles[i+j], w=triangles[i+(j+1)%3];
                var a=points[v]; var b=points[w];
                if (Math.Abs(a.y-b.y)>Weld) continue;
                if (j==0) Seat(a,b,points[triangles[i+2]]);
                int x=Id(a), y=Id(b);
                if (x==y) continue;
                var key=x<y ? (x,y) : (y,x);
                if (_edges.TryGetValue(key,out var existing)) existing.Open=false;
                else _edges.Add(key,new Rim(x,y,part,v,w,triangles[i+(j+2)%3],points[triangles[i+(j+2)%3]].y>a.y+Weld));
            }
        }

        internal List<Face> Finish()
        {
            var result = new List<Face>();
            var adjacency = new Dictionary<int,List<Rim>>();
            foreach (var edge in _edges.Values)
            {
                if (!edge.Open) continue;
                Link(edge.A,edge);
                Link(edge.B,edge);
            }
            void Link(int key,Rim edge)
            {
                if (!adjacency.TryGetValue(key,out var neighbors)) adjacency.Add(key,neighbors=new List<Rim>());
                neighbors.Add(edge);
            }
            var visited = new HashSet<int>();
            var loops = new Dictionary<int,List<Rim>>();
            foreach (var root in adjacency.Keys)
            {
                if (!visited.Add(root)) continue;
                var pending=new Stack<int>();
                pending.Push(root);
                var loop=new List<Rim>();
                bool valid=true;
                int level=(int)math.round(_points[root].y/Weld);
                while (pending.Count>0)
                {
                    int id=pending.Pop();
                    var edges=adjacency[id];
                    if (edges.Count!=2 || (int)math.round(_points[id].y/Weld)!=level) valid=false;
                    foreach (var edge in edges)
                    {
                        if (edge.A==id) loop.Add(edge);
                        int other=edge.A==id ? edge.B : edge.A;
                        if (visited.Add(other)) pending.Push(other);
                    }
                }
                if (!valid || loop.Count<3) continue;
                if (!loops.TryGetValue(level,out var rims)) loops.Add(level,rims=new List<Rim>());
                rims.AddRange(loop);
            }
            foreach (var rims in loops.Values) Slice(rims,result);
            var uncovered=new List<Face>();
            foreach(var f in result) Uncovered(f,uncovered);
            return uncovered;
        }

        // Even/odd intervals retain nested holes. Only active edges are paired,
        // so disconnected columns never acquire a slab between their feet.
        private void Slice(List<Rim> rims,List<Face> output)
        {
            float X(int id) => _points[id].x;
            float3 At(Rim edge,float x)
            {
                var a=_points[edge.A]; var b=_points[edge.B];
                return math.lerp(a,b,(x-a.x)/(b.x-a.x));
            }
            var sorted=rims.Where(e=>X(e.A)!=X(e.B)).OrderBy(e=>Math.Min(X(e.A),X(e.B))).ToArray();
            var cuts=rims.SelectMany(e=>new[]{X(e.A),X(e.B)}).Distinct().OrderBy(x=>x).ToArray();
            var active=new List<Rim>();
            int next=0;
            for (int i=1;i<cuts.Length;i++)
            {
                float x=cuts[i-1], y=cuts[i], mid=(x+y)*.5f;
                active.RemoveAll(e=>Math.Max(X(e.A),X(e.B))<=x);
                while (next<sorted.Length && Math.Min(X(sorted[next].A),X(sorted[next].B))<=x)
                    active.Add(sorted[next++]);
                if ((active.Count&1)!=0) continue;
                active.Sort((a,b)=>At(a,mid).z.CompareTo(At(b,mid).z));
                for(int k=0;k<active.Count;k+=2)
                {
                    var lower=active[k]; var upper=active[k+1];
                    var a=At(lower,x); var b=At(lower,y);
                    var c=At(upper,y); var d=At(upper,x);
                    if (c.z<b.z-Weld || d.z<a.z-Weld) continue;
                    if (c.z>b.z+Weld) output.Add(new Face(a,b,c,lower.Part,lower.Vertex,lower.Next,lower.Third));
                    if (d.z>a.z+Weld) output.Add(new Face(a,c,d,lower.Part,lower.Vertex,lower.Next,lower.Third));
                }
            }
        }
    }
}
