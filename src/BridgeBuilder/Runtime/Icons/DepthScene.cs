using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace BridgeBuilder.Bridges;

// Each item carries the original paint and zero or more measured convex U,V,D faces.
// Only the common area of two faces can establish precedence. Input order is the
// reviewed fallback for ties and fragments with no reliable spatial measurement.
internal sealed class DepthScene
{
    private readonly List<Piece> source = new();
    private readonly HashSet<int> roads = new();
    private const double PositionTolerance = 1e-9;
    private double extent;

    internal void Add(string svg, params double[][] faces) => AddCalibrated(svg, 0, faces);

    internal void AddRoad(string svg, params double[][] faces) => AddCalibratedRoad(svg,0,faces);

    internal void AddCalibratedRoad(string svg,double error,params double[][] faces)
    {
        if(string.IsNullOrEmpty(svg)) return;
        roads.Add(source.Count);
        AddCalibrated(svg,error,faces);
    }

    internal void AddCalibrated(string svg, double error, params double[][] faces)
    {
        if (string.IsNullOrEmpty(svg)) return;
        if (!(error >= 0 && error < double.PositiveInfinity))
            throw new InvalidDataException("Invalid icon depth tolerance.");
        var geometry = new List<Face>();
        foreach (var points in faces)
        {
            if (points.Length < 9 || points.Length % 3 != 0 || points.Any(x=>double.IsNaN(x)||double.IsInfinity(x)))
                throw new InvalidDataException("Missing or nonfinite icon face coordinates.");
            var vertices = new Point[points.Length/3];
            for(int i=0;i<vertices.Length;i++)
            {
                vertices[i]=new Point(points[i*3],points[i*3+1]);
                extent=Math.Max(extent,Math.Max(Math.Abs(vertices[i].X),Math.Abs(vertices[i].Y)));
            }
            if (HasArea(vertices)) geometry.Add(new Face(vertices, new Plane(vertices, points, error)));
        }
        source.Add(new Piece(source.Count, svg, geometry, null));
    }

    private readonly struct Point
    {
        internal readonly double X,Y;
        internal Point(double x, double y) => (X,Y)=(x,y);
        public static Point operator -(Point a,Point b) => new(a.X-b.X,a.Y-b.Y);
        internal double Cross(Point b) => X*b.Y-Y*b.X;
        internal double Dot(Point b) => X*b.X+Y*b.Y;
    }

    private readonly struct Line
    {
        private readonly Point origin, normal;
        private readonly double constant;
        internal Line(Point origin, Point gradient, double value)
        {
            double length=Math.Sqrt(gradient.Dot(gradient));
            this.origin=origin;
            normal=new Point(gradient.X/length,gradient.Y/length);
            constant=value/length;
        }
        internal double Distance(Point p) => normal.Dot(p-origin)+constant;
        internal static Line Edge(Point a,Point b) => new(a,new Point(a.Y-b.Y,b.X-a.X),0);
    }

    // Keep the intercept local. In particular, do not scale the tolerance by the
    // absolute distance to the camera, which changes under depth-origin shifts.
    private readonly struct Plane
    {
        internal readonly Point Origin, Gradient;
        internal readonly double Start, Span, Error;
        internal Plane(Point[] points,double[] data,double error)
        {
            Origin=points[0];
            Start=data[2];
            Error=error;
            double min=Start,max=Start,area=0;
            int best=0;
            for(int i=1;i<points.Length;i++)
            {
                min=Math.Min(min,data[i*3+2]);
                max=Math.Max(max,data[i*3+2]);
                if(i==1) continue;
                double a=(points[i-1]-Origin).Cross(points[i]-Origin);
                if(Math.Abs(a)>Math.Abs(area)) { area=a; best=i; }
            }
            Span=max-min;
            var u=points[best-1]-Origin;
            var v=points[best]-Origin;
            double du=data[3*best-1]-Start,dv=data[3*best+2]-Start;
            Gradient=new Point((du*v.Y-dv*u.Y)/area,(dv*u.X-du*v.X)/area);
            for (int i=1;i<points.Length;i++)
            {
                double delta=Gradient.Dot(points[i]-Origin)-(data[3*i+2]-Start);
                if(!(Math.Abs(delta)<=error+1e-8*(1+Span)))
                    throw new InvalidDataException("Nonplanar icon face requires triangulation.");
            }
        }
        internal double Difference(Plane b,Point p) =>
            (Start-b.Start)+Gradient.Dot(p-Origin)-b.Gradient.Dot(p-b.Origin);
    }

    private sealed class Face
    {
        internal readonly Point[] Vertices;
        internal readonly Plane Depth;
        private readonly double left,right,top,bottom;
        internal Face(Point[] vertices,Plane depth)
        {
            if (Area(vertices)<0) Array.Reverse(vertices);
            Vertices=vertices;
            Depth=depth;
            left=right=vertices[0].X;
            top=bottom=vertices[0].Y;
            foreach(var p in vertices)
            {
                left=Math.Min(left,p.X); right=Math.Max(right,p.X);
                top=Math.Min(top,p.Y); bottom=Math.Max(bottom,p.Y);
            }
        }

        internal IEnumerable<Line> Edges()
        {
            Point previous=Vertices[Vertices.Length-1];
            foreach(var p in Vertices)
            {
                if((p-previous).Dot(p-previous)>PositionTolerance*PositionTolerance)
                    yield return Line.Edge(previous,p);
                previous=p;
            }
        }

        internal Point[] Intersection(Face b)
        {
            if(right<=b.left || b.right<=left || bottom<=b.top || b.bottom<=top)
                return Array.Empty<Point>();
            var vertices=Vertices;
            foreach(var edge in b.Edges())
            {
                vertices=Clip(vertices,edge,1);
                if(vertices.Length==0) break;
            }
            return vertices;
        }
    }

    // Canonical winding makes the positive half-plane the interior on every edge.
    private static bool HasArea(Point[] points) => Math.Abs(Area(points))>1e-12;
    private static double Area(Point[] points)
    {
        double area=0;
        for(int i=2;i<points.Length;i++)
            area+=(points[i-1]-points[0]).Cross(points[i]-points[0]);
        return area;
    }

    private static Point[] Clip(Point[] vertices,Line cut,int side)
    {
        var result=new List<Point>(vertices.Length+1);
        Point a=vertices[vertices.Length-1];
        double da=side*cut.Distance(a);
        if(Math.Abs(da)<PositionTolerance) da=0;
        foreach(var b in vertices)
        {
            double db=side*cut.Distance(b);
            if(Math.Abs(db)<PositionTolerance) db=0;
            if((da<0 && db>0)||(da>0 && db<0))
            {
                double t=da/(da-db);
                result.Add(new Point(a.X+t*(b.X-a.X),a.Y+t*(b.Y-a.Y)));
            }
            if(db>=0) result.Add(b);
            a=b;
            da=db;
        }
        return result.ToArray();
    }

    private sealed class Piece
    {
        internal readonly int Source;
        internal readonly string Paint;
        internal readonly List<Face> Faces;
        private readonly Point[]? mask;
        internal Piece(int source,string paint,List<Face> faces,Point[]? mask)
        {
            Source=source;
            Paint=paint;
            Faces=faces;
            this.mask=mask;
        }
        internal Piece? Part(Line line,int side,double bound)
        {
            var faces=new List<Face>();
            foreach(var f in Faces)
            {
                var polygon=Clip(f.Vertices,line,side);
                if(HasArea(polygon)) faces.Add(new Face(polygon,f.Depth));
            }
            if(faces.Count==0) return null;
            var full=mask??new[]{new Point(-bound,-bound),new Point(bound,-bound),
                new Point(bound,bound),new Point(-bound,bound)};
            return new Piece(Source,Paint,faces,Clip(full,line,side));
        }

        internal void Write(StringBuilder output,int index)
        {
            if(mask==null) { output.Append(Paint); return; }
            string id="depth"+Source.ToString(CultureInfo.InvariantCulture)+"-"+index.ToString(CultureInfo.InvariantCulture);
            output.Append("<defs><clipPath id=\"").Append(id).Append("\"><polygon points=\"");
            foreach(var p in mask)
                output.Append(p.X.ToString("0.#########",CultureInfo.InvariantCulture)).Append(',')
                    .Append(p.Y.ToString("0.#########",CultureInfo.InvariantCulture)).Append(' ');
            output.Append("\"/></clipPath></defs><g clip-path=\"url(#").Append(id).Append(")\">");
            // Each clipped copy owns its local window IDs. The original paths, fills,
            // joins, markings and clipping operations remain intact across each cut.
            output.Append(Paint.Replace("id=\"","id=\""+id+"-").Replace("url(#","url(#"+id+"-"))
                .Append("</g>");
        }
    }

    private enum Relation { Disjoint, Tie, Nearer, Farther, Split }

    private static Relation Compare(Piece a,Piece b,out Line? reversal)
    {
        reversal=null;
        var relation=Relation.Disjoint;
        foreach(var x in a.Faces)
        foreach(var y in b.Faces)
        {
            var common=x.Intersection(y);
            if(!HasArea(common)) continue;
            var p=x.Depth;
            var q=y.Depth;
            double tolerance=p.Error+q.Error+1e-9*(1+Math.Max(p.Span,q.Span));
            double min=double.PositiveInfinity,max=double.NegativeInfinity;
            // On a convex intersection every affine depth extremum is at a vertex.
            foreach(var point in common)
            {
                double diff=p.Difference(q,point);
                min=Math.Min(min,diff); max=Math.Max(max,diff);
            }
            if(min < -tolerance && max > tolerance)
            {
                reversal=new Line(p.Origin,p.Gradient-q.Gradient,p.Difference(q,p.Origin));
                return Relation.Split;
            }
            if(relation==Relation.Disjoint) relation=Relation.Tie;
            if(min>=-tolerance && max<=tolerance) continue;
            var local=min < -tolerance ? Relation.Farther : Relation.Nearer;
            if(relation!=Relation.Tie && local!=relation)
            {
                // Disconnected or piecewise-affine overlaps disagree. Separate them
                // on a face boundary instead of inventing one average depth.
                return Relation.Split;
            }
            relation=local;
        }
        return relation;
    }

    private bool Split(List<Piece> pieces,int index,Line line)
    {
        var item=pieces[index];
        double bound=2*extent+1024;
        var first=item.Part(line,-1,bound);
        if(first==null) return false;
        var second=item.Part(line,1,bound);
        if(second==null) return false;
        pieces[index]=first;
        pieces.Insert(index+1,second);
        return true;
    }

    private bool Separate(List<Piece> pieces,int a,int b,Line? cut=null)
    {
        bool Try(int i,int j)
        {
            if(cut.HasValue) return Split(pieces,i,cut.Value);
            foreach(var face in pieces[j].Faces)
            foreach(var edge in face.Edges())
                if(Split(pieces,i,edge)) return true;
            return false;
        }
        if(roads.Contains(pieces[a].Source)) (a,b)=(b,a);
        return Try(a,b)||Try(b,a);
    }

    private static InvalidDataException Conflict(List<Piece> pieces,int a,int b) =>
        new($"Unresolved icon depth overlap between paint fragments {pieces[a].Source} and {pieces[b].Source}.");

    private bool Order(List<Piece> pieces,out List<int> order)
    {
        order=new List<int>(pieces.Count);
        var before=new List<int>[pieces.Count];
        var ties=new List<(int Later,int Earlier)>();
        for (int i=0;i<pieces.Count;i++)
        {
            before[i]=new List<int>();
            if(pieces[i].Faces.Count==0) continue;
            for (int j=0;j<i;j++)
            {
                if(pieces[j].Faces.Count==0 || pieces[i].Source==pieces[j].Source) continue;
                var direction=Compare(pieces[i],pieces[j],out var crossing);
                if(direction==Relation.Split)
                {
                    if(!Separate(pieces,i,j,crossing))
                        throw Conflict(pieces,i,j);
                    return false;
                }
                if(direction==Relation.Farther) before[j].Add(i);
                if(direction==Relation.Nearer) before[i].Add(j);
                if(direction==Relation.Tie) ties.Add((i,j));
            }
        }

        // Admit a coplanar preference only when no hard chain contradicts it.
        foreach(var (later,earlier) in ties)
        {
            var pending=new Stack<int>();
            pending.Push(earlier);
            var seen=new HashSet<int>();
            while(pending.Count!=0)
            {
                int next=pending.Pop();
                if(!seen.Add(next)) continue;
                if(next==later) break;
                foreach(int dependency in before[next]) pending.Push(dependency);
            }
            if(!seen.Contains(later)) before[later].Add(earlier);
        }

        // Pull only required predecessors ahead of the current slot. Unbound
        // foreground details after it must not jump in front of a blocked slot.
        var states=new byte[pieces.Count];
        var path=new List<int>();
        var sorted=order;
        bool Visit(int current)
        {
            if(states[current]==2) return true;
            if(states[current]==1)
            {
                for(int n=path.IndexOf(current);n<path.Count;n++)
                {
                    int a=path[n],b=n+1==path.Count?current:path[n+1];
                    if(Separate(pieces,a,b)) return false;
                }
                throw Conflict(pieces,current,path[path.Count-1]);
            }
            path.Add(current);
            states[current]=1;
            foreach(int predecessor in before[current])
                if(!Visit(predecessor)) return false;
            states[current]=2;
            sorted.Add(current);
            path.RemoveAt(path.Count-1);
            return true;
        }
        for(int i=0;i<pieces.Count;i++) if(!Visit(i)) return false;
        return true;
    }

    internal string Compose()
    {
        var pieces=new List<Piece>(source);
        List<int> order;
        while(!Order(pieces,out order))
        {
            // Avoid unbounded subdivision on inconsistent authored bindings.
            if(pieces.Count-source.Count>256)
                throw new InvalidDataException("Icon depth overlap subdivision limit reached.");
        }
        var output=new StringBuilder();
        foreach(int index in order) pieces[index].Write(output,index);
        return output.ToString();
    }
}
