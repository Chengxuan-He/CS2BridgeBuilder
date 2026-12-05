using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace BridgeBuilder.Runtime;

// Presentation-cut construction on selected-road surfaces only. This does not identify or
// modify authored bridge structure. Coincident section seams are welded at the cut plane.
internal static class BridgePreviewBeamProfile
{
    internal readonly struct Edge
    {
        internal readonly float2 A, B;
        internal readonly float4 U, V;
        internal readonly int Material, Role;
        internal Edge(float2 a, float2 b, float4 u, float4 v, int material, int role)
        { A=a; B=b; U=u; V=v; Material=material; Role=role; }
        internal float Height(float x) => math.lerp(A.y,B.y,(x-A.x)/(B.x-A.x));
        internal float4 Texture(float x) => math.lerp(U,V,(x-A.x)/(B.x-A.x));
    }
    internal readonly struct Strip
    {
        internal readonly float2 A,B,C,D;
        internal readonly Edge Source;
        internal Strip(float2 a,float2 b,float2 c,float2 d,Edge source)
        { A=a;B=b;C=c;D=d;Source=source; }
        internal IEnumerable<int> Indices(bool reverse)
        {
            // A taper ending at one point is a triangle, not a two-triangle quad.
            if(C.y>B.y)foreach(int i in reverse?new[]{0,2,1}:new[]{0,1,2})yield return i;
            if(D.y>A.y)foreach(int i in reverse?new[]{0,3,2}:new[]{0,2,3})yield return i;
        }
    }
    private const float Weld = .0001f;
    private static (int,int) Key(float2 p) => ((int)Math.Round(p.x/Weld),(int)Math.Round(p.y/Weld));

    internal static Strip[] Build(IReadOnlyList<Edge> source)
    {
        var points=new Dictionary<(int,int),float2>();
        foreach(var e in source){points[Key(e.A)]=e.A;points[Key(e.B)]=e.B;}
        var vertices=points.Values.ToArray();
        var ids=vertices.Select((p,i)=>(p,i)).ToDictionary(p=>Key(p.p),p=>p.i);
        var edges=new Dictionary<(int,int),Edge>();
        // Split only at existing collinear endpoints. This resolves overlapping native lateral
        // section seams, without inventing a chord across an actual opening.
        foreach(var e in source)
        {
            var delta=e.B-e.A;var length=math.lengthsq(delta);
            var cuts=new List<(float T,int Index)>{(0f,ids[Key(e.A)]),(1f,ids[Key(e.B)])};
            for(int i=0;i<vertices.Length;i++)
            {
                var t=math.dot(vertices[i]-e.A,delta)/length;
                if(i!=ids[Key(e.A)] && i!=ids[Key(e.B)] && t>0f && t<1f && math.lengthsq(vertices[i]-e.A-t*delta)<=Weld*Weld)
                    cuts.Add((t,i));
            }
            cuts.Sort((a,b)=>a.T.CompareTo(b.T));
            for(int i=1;i<cuts.Count;i++)
            {
                var a=cuts[i-1];var b=cuts[i];
                var key=a.Index<b.Index?(a.Index,b.Index):(b.Index,a.Index);
                var part=new Edge(vertices[a.Index],vertices[b.Index],math.lerp(e.U,e.V,a.T),
                    math.lerp(e.U,e.V,b.T),e.Material,e.Role);
                if(edges.TryGetValue(key,out var old))
                    part=new Edge(part.A,part.B,part.U,part.V,part.Material,part.Role|old.Role);
                edges[key]=part;
            }
        }
        var adjacency=new Dictionary<int,List<int>>();
        foreach(var e in edges.Keys)
        {
            if(!adjacency.TryGetValue(e.Item1,out var a))adjacency[e.Item1]=a=new();
            if(!adjacency.TryGetValue(e.Item2,out var b))adjacency[e.Item2]=b=new();
            a.Add(e.Item2);b.Add(e.Item1);
        }
        // Native lateral pieces can end with open top/bottom sheets at a median.
        // Close each aligned beam boundary independently, never bridge the median gap.
        foreach(var group in adjacency.Where(p=>p.Value.Count==1).GroupBy(p=>Key(vertices[p.Key]).Item1))
        {
            var ends=group.OrderBy(p=>vertices[p.Key].y).ToArray();
            for(int i=1;i<ends.Length;i++)
            {
                int a=ends[i-1].Key,b=ends[i].Key;
                int na=adjacency[a][0],nb=adjacency[b][0];
                var lower=edges[a<na?(a,na):(na,a)];var upper=edges[b<nb?(b,nb):(nb,b)];
                if((lower.Role&2)==0 || (upper.Role&1)==0)continue;
                edges[a<b?(a,b):(b,a)]=new Edge(vertices[a],vertices[b],lower.U,lower.V,lower.Material,0);
                adjacency[a].Add(b);adjacency[b].Add(a);
            }
        }
        var contours=new List<(List<Edge> Edges,bool Beam)>();
        // Walk bounded planar faces, not entire connected components: a railing may
        // meet the curb at a cut vertex without opening the solid beam underneath.
        foreach(var pair in adjacency)
            pair.Value.Sort((a,b)=>Math.Atan2(vertices[a].y-vertices[pair.Key].y,vertices[a].x-vertices[pair.Key].x)
                .CompareTo(Math.Atan2(vertices[b].y-vertices[pair.Key].y,vertices[b].x-vertices[pair.Key].x)));
        var visited=new HashSet<(int,int)>();
        foreach(var pair in adjacency)
        foreach(int next in pair.Value)
        {
            int a=pair.Key,b=next;var loop=new List<Edge>();int role=0;double area=0;
            if(visited.Contains((a,b)))continue;
            do
            {
                visited.Add((a,b));var edge=edges[a<b?(a,b):(b,a)];loop.Add(edge);role|=edge.Role;
                area+=(double)vertices[a].x*vertices[b].y-(double)vertices[b].x*vertices[a].y;
                var around=adjacency[b];int c=around[(around.IndexOf(a)+around.Count-1)%around.Count];a=b;b=c;
            }while(a!=pair.Key || b!=next);
            // Positive winding is a bounded face. Open branches retrace themselves;
            // rail-only faces never acquire running-surface/bottom ownership.
            if(area>Weld*Weld)contours.Add((loop,(role&3)==3));
        }
        bool Contains(List<Edge> contour,float2 p)
        {
            int crossings=0;
            foreach(var e in contour)
                if((e.A.x>p.x)!=(e.B.x>p.x) && e.Height(p.x)>p.y)crossings++;
            return (crossings&1)!=0;
        }
        var selected=contours.Where(c=>c.Beam || contours.Any(outer=>outer.Beam && Contains(outer.Edges,c.Edges[0].A)))
            .SelectMany(c=>c.Edges).ToArray();
        var xs=selected.SelectMany(e=>new[]{e.A.x,e.B.x}).Distinct().OrderBy(x=>x).ToArray();
        var result=new List<Strip>();
        for(int i=1;i<xs.Length;i++)
        {
            float left=xs[i-1],right=xs[i],middle=(left+right)*.5f;
            var crossings=selected.Where(e=>(e.A.x>middle)!=(e.B.x>middle)).OrderBy(e=>e.Height(middle)).ToArray();
            for(int j=1;j<crossings.Length;j+=2)
            {
                var lower=crossings[j-1];var upper=crossings[j];
                result.Add(new Strip(new(left,lower.Height(left)),new(right,lower.Height(right)),
                    new(right,upper.Height(right)),new(left,upper.Height(left)),lower));
            }
        }
        return result.ToArray();
    }
}
