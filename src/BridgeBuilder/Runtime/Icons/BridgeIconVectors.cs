using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    private readonly struct Matrix
    {
        private readonly double a,b,c,d,x,y;
        internal Matrix(double a,double b,double c,double d,double x,double y)
        {
            this.a=a; this.b=b; this.c=c; this.d=d; this.x=x; this.y=y;
        }

        internal (double,double) Map(double u,double v) => (a*u+c*v+x,b*u+d*v+y);
        internal (double,double) Local(double u,double v) =>
            ((d*(u-x)-c*(v-y))/(a*d-b*c),(a*(v-y)-b*(u-x))/(a*d-b*c));

        internal string Attribute => "matrix("+string.Join(" ",new[]{a,b,c,d,x,y}.Select(Number))+")";
        internal string PreciseAttribute => "matrix("+string.Join(" ",new[]{a,b,c,d,x,y}
            .Select(value=>value.ToString("0.###############",CultureInfo.InvariantCulture)))+")";
        internal Matrix Then(Matrix t) => new(a*t.a+c*t.b,b*t.a+d*t.b,a*t.c+c*t.d,b*t.c+d*t.d,
            a*t.x+c*t.y+x,b*t.x+d*t.y+y);

        internal static Matrix Read(IEnumerable<XElement> ancestors)
        {
            var result=new Matrix(1,0,0,1,0,0);
            foreach(var tag in ancestors)
            foreach(Match m in Regex.Matches((string?)tag.Attribute("transform") ?? "",@"(\w+)\s*\(([^)]*)\)"))
            {
                var v=Numbers(m.Groups[2].Value);
                var t=m.Groups[1].Value switch
                {
                    "translate"=>new Matrix(1,0,0,1,v[0],v.Length>1?v[1]:0),
                    "scale"=>new Matrix(v[0],0,0,v.Length>1?v[1]:v[0],0,0),
                    "matrix"=>new Matrix(v[0],v[1],v[2],v[3],v[4],v[5]),
                    "rotate"=>Rotate(v),
                    _=>throw new InvalidDataException("Unsupported source transform: "+m.Value)
                };
                result=result.Then(t);
            }
            return result;
        }

        private static Matrix Rotate(double[] values)
        {
            double r=values[0]*Math.PI/180, cos=Math.Cos(r), sin=Math.Sin(r);
            double x=values.Length>1?values[1]:0,y=values.Length>2?values[2]:0;
            return new Matrix(cos,sin,-sin,cos,x-x*cos+y*sin,y-x*sin-y*cos);
        }
    }

    private const string Numeric = @"[-+]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][-+]?\d+)?";
    private static double Parse(string text) => double.Parse(text,CultureInfo.InvariantCulture);
    private static double[] Numbers(string text) => Regex.Matches(text,Numeric).Cast<Match>()
        .Select(m=>Parse(m.Value)).ToArray();

    // Normalize source primitives in memory. Preserve curves, winding, closed and
    // open subpaths. Every stored endpoint/control is in the original viewBox.
    private sealed class Shape
    {
        internal readonly List<(double X,double Y)> Points=new();
        private readonly List<(string Prefix,int Count)> commands=new();
        private readonly Matrix matrix;
        private readonly XElement geometry=new("path");
        private bool preservePath;

        internal Shape(XElement element, Matrix? pose)
        {
            var ancestors=element.AncestorsAndSelf().Reverse().ToArray();
            var source=Matrix.Read(ancestors);
            matrix=pose?.Then(source)??source;
            geometry.SetAttributeValue("transform",matrix.Attribute);
            void Paint(string key,string value)
            {
                if (key is "fill" or "fill-rule" or "fill-opacity" or "stroke" or "stroke-width"
                    or "stroke-linecap" or "stroke-linejoin" or "stroke-dasharray" or "stroke-opacity" or "opacity")
                {
                    if (value.IndexOf("url",StringComparison.OrdinalIgnoreCase)>=0)
                        throw new InvalidDataException("Unresolved SVG paint server.");
                    geometry.SetAttributeValue(key,value);
                }
            }
            foreach(var tag in ancestors)
            {
                foreach(var attr in tag.Attributes()) Paint(attr.Name.LocalName,attr.Value);
                foreach(var item in ((string?)tag.Attribute("style") ?? "").Split(';'))
                {
                    var pair=item.Split(':');
                    if(pair.Length==2) Paint(pair[0].Trim(),pair[1].Trim());
                }
            }
            double Get(string name)=>Parse((string?)element.Attribute(name)??"0");
            void Vertex(string op,double x,double y)
            {
                commands.Add((op,1));
                Points.Add(matrix.Map(x,y));
            }
            string type=element.Name.LocalName;
            switch(type)
            {
                case "path":
                    ReadPath((string?)element.Attribute("d")??"");
                    break;
                case "polygon":
                case "polyline":
                    var pts=Numbers((string)element.Attribute("points")!);
                    for(int i=0;i<pts.Length;i+=2) Vertex(i==0?"M":"L",pts[i],pts[i+1]);
                    if(type=="polygon") commands.Add(("Z",0));
                    break;
                case "line":
                    Vertex("M",Get("x1"),Get("y1"));
                    Vertex("L",Get("x2"),Get("y2"));
                    break;
                case "rect":
                    double x=Get("x"),y=Get("y"),w=Get("width"),h=Get("height");
                    Vertex("M",x,y); Vertex("L",x+w,y); Vertex("L",x+w,y+h); Vertex("L",x,y+h);
                    commands.Add(("Z",0));
                    break;
                case "circle":
                case "ellipse":
                    double cx=Get("cx"),cy=Get("cy");
                    double rx=Get(type=="circle"?"r":"rx"),ry=Get(type=="circle"?"r":"ry");
                    var arc="A"+Number(rx)+" "+Number(ry)+" 0 0 1 ";
                    Vertex("M",cx-rx,cy); Vertex(arc,cx+rx,cy); Vertex(arc,cx-rx,cy);
                    commands.Add(("Z",0));
                    break;
                default: throw new InvalidDataException("Unsupported source primitive: "+type);
            }
        }

        private void ReadPath(string data)
        {
            var tokens=Regex.Matches(data,@"[a-zA-Z]|"+Numeric);
            int p=0;
            double Next()=>Parse(tokens[p++].Value);
            double x=0,y=0,startX=0,startY=0;
            char command=' ';
            while(p<tokens.Count)
            {
                if(char.IsLetter(tokens[p].Value[0])) command=tokens[p++].Value[0];
                bool relative=char.IsLower(command);
                char op=char.ToUpperInvariant(command);
                if(op=='Z')
                {
                    commands.Add(("Z",0));
                    command=' '; x=startX; y=startY;
                    continue;
                }
                if("MLHVCSQTA".IndexOf(op)<0) throw new InvalidDataException("Unknown SVG path command "+command);
                int count=op=='C'?3:op=='S'||op=='Q'?2:1;
                string prefix=op=='V'||op=='H'?"L":op.ToString();
                if(op=='A')
                    for(int k=0;k<5;k++) prefix+=Number(Next())+" ";
                commands.Add((prefix,count));
                double ox=relative?x:0,oy=relative?y:0;
                for(int i=0;i<count;i++)
                {
                    if(op!='V') x=ox+Next();
                    if(op!='H') y=oy+Next();
                    Points.Add(matrix.Map(x,y));
                }
                if(op=='M')
                {
                    startX=x;startY=y;
                    command=relative?'l':'L';
                }
            }
        }

        internal IEnumerable<(int A,int B)> VerticalEdges()
        {
            int point=0,previous=-1,start=-1;
            foreach(var (command,count) in commands)
            {
                point+=count;
                int end=command=="Z"?start:point-1;
                if(command=="M") start=end;
                if((command=="L"||command=="Z") && previous>=0 && end>=0 &&
                    Math.Abs(Points[previous].X-Points[end].X)<1e-7 &&
                    Math.Abs(Points[previous].Y-Points[end].Y)>1e-6)
                    yield return (previous,end);
                previous=end;
            }
        }

        // Moving only the endpoints of an SVG A command would make the
        // renderer rescale its radii. Keep the original path and deform its
        // entire plane, including the arc interiors and implicit controls.
        internal Matrix BindAffine(XElement original,Deck deck,int near,int far)
        {
            if(original.Name.LocalName!="path" || (uint)near>=Points.Count || (uint)far>=Points.Count)
                throw new InvalidDataException("Missing affine path anchor.");
            var a=Points[near];
            var b=Points[far];
            double span=b.X-a.X;
            if(Math.Abs(span)<1e-8)throw new InvalidDataException("Coincident affine path anchors.");
            var first=deck.Shift(a.X,a.Y,1);
            var last=deck.Shift(b.X,b.Y,-1);
            double sx=(last.X-first.X)/span,sy=(last.Y-first.Y)/span;
            if(1+sx<=0)throw new InvalidDataException("Reversed affine path.");
            var movement=new Matrix(1+sx,sy,0,1,first.X-a.X*sx,first.Y-a.X*sy);
            geometry.SetAttributeValue("transform",movement.Then(matrix).PreciseAttribute);
            geometry.SetAttributeValue("d",original.Attribute("d")!.Value);
            preservePath=true;
            return movement;
        }

        internal string Paint(double[] displaced,int index)
        {
            if(preservePath)return geometry.ToString(SaveOptions.DisableFormatting);
            var data=new StringBuilder();
            foreach(var (prefix,count) in commands)
            {
                data.Append(prefix);
                for(int i=0;i<count;i++,index+=3)
                {
                    var (u,v)=matrix.Local(displaced[index],displaced[index+1]);
                    data.Append(Number(u)).Append(' ').Append(Number(v)).Append(' ');
                }
            }
            geometry.SetAttributeValue("d",data.ToString());
            return geometry.ToString(SaveOptions.DisableFormatting);
        }
    }

    private sealed partial class StructureFactory
    {
        internal (Shape?[] Shapes,double[] Packed) PrepareVectors(byte[] source)
        {
            using var input=new MemoryStream(source,false);
            using var reader=XmlReader.Create(input,new XmlReaderSettings
            {
                DtdProcessing=DtdProcessing.Ignore, XmlResolver=null
            });
            var svg=XDocument.Load(reader).Root!;
            var box=Numbers((string)svg.Attribute("viewBox")!);
            left=box[0];top=box[1];right=left+box[2];bottom=top+box[3];
            inset=Math.Max(box[2],box[3])/64;
            var elements=svg.Descendants().Where(e=>
                (e.Name.LocalName is "path" or "polygon" or "polyline" or "rect" or "circle" or "ellipse" or "line" or "use")
                && !e.Ancestors().Any(a=>a.Name.LocalName is "defs" or "clipPath" or "mask" or "symbol")).ToArray();
            var shapes=elements.Select((e,i)=>omit.Contains(i)?null:
                new Shape(e,pose.TryGetValue(i,out var p)?p:null)).ToArray();
            int size=3*shapes.Sum(s=>s?.Points.Count??0),offset=0;
            var packed=new double[2*size];
            for(int i=0;i<shapes.Length;i++)
            {
                var shape=shapes[i];
                if(shape==null) continue;
                if(affinePaths!=null && affinePaths.TryGetValue(i,out var ends))
                {
                    var move=shape.BindAffine(elements[i],Decks[0],ends.Near,ends.Far);
                    foreach(var (x,y) in shape.Points)
                    {
                        var (u,v)=move.Map(x,y);
                        packed[offset]=x;
                        packed[offset+1]=y;
                        packed[offset+2]=i;
                        packed[size+offset]=u-x;
                        packed[size+offset+1]=v-y;
                        offset+=3;
                    }
                    continue;
                }
                bool uniform=rigid.TryGetValue(i,out double side);
                var weights=i<lateral.Length?lateral[i]:Array.Empty<double>();
                var rows=i<vertexDecks.Length?vertexDecks[i]:Array.Empty<int>();
                bindings.TryGetValue(i,out var bound);
                bool rigidPart=uniform && weights.Length==0 && rows.Length==0 && shape.Points.Count>0;
                double cx=0,cy=0;
                if (rigidPart)
                {
                    cx=shape.Points.Average(p=>p.X);
                    cy=shape.Points.Average(p=>p.Y);
                    bound??=Nearest(cx,cy);
                }
                int ordinal=0;
                int first=size+offset;
                foreach(var (x,y) in shape.Points)
                {
                    var deck=rows.Length>0 ? Decks[rows[ordinal]] : bound??Nearest(x,y);
                    double k=weights.Length>0?weights[ordinal]:uniform?side:deck.Lateral(x,y);
                    packed[offset]=x;
                    packed[offset+1]=y;
                    packed[offset+2]=i;
                    (packed[size+offset],packed[size+offset+1])=rigidPart ? deck.Shift(cx,cy,k) : deck.Shift(x,y,k);
                    offset+=3;
                    ordinal++;
                }
                if(!rigidPart) BindVerticals(shape,first,packed,weights,rows);
            }
            return (shapes,packed);
        }

        private string[] BuildVectors(byte[] source)
        {
            if(source[0]==137) return BuildPng(source);
            var (shapes,packed)=PrepareVectors(source);
            int size=packed.Length/2;
            var output=new double[size];
            // Spatial ordering for this view comes from the source's reviewed
            // paint sequence. A rasterized scene or a global stretch would lose it.
            ProjectedIcon.Displace(packed,0,size,1,output);
            var layers=new string[shapes.Length];
            int offset=0;
            for(int i=0;i<layers.Length;i++)
            {
                var s=shapes[i];
                if(s==null) continue;
                layers[i]=s.Paint(output,offset);
                for(int k=0;k<s.Points.Count;k++,offset+=3)
                    Include(output[offset],output[offset+1]);
            }
            return layers;
        }

        // A free point above or below the pavement can project onto a different
        // lane. Carry the transverse displacement along a vertical member from
        // its seat. Never merge nearby unrelated posts or override opposite sides.
        private void BindVerticals(Shape shape,int first,double[] data,double[] weights,int[] levels)
        {
            var points=shape.Points;
            Dictionary<(double,double),int>? component=null;
            int[]? parents=null;
            int Root(int index)
            {
                while(parents![index]!=index)
                    index=parents[index]=parents[parents[index]];
                return index;
            }
            double Distance(int index)
            {
                var (x,y)=points[index];
                return Nearest(x,y).DistanceSquared(x,y);
            }
            foreach(var (a,b) in shape.VerticalEdges())
            {
                if(weights.Length>0 && Math.Abs(weights[a]-weights[b])>1e-7) continue;
                if(levels.Length>0 && levels[a]!=levels[b])continue;
                component??=new Dictionary<(double,double),int>();
                parents??=Enumerable.Range(0,points.Count).ToArray();
                int left=component.TryGetValue(points[a],out int l)?Root(l):a;
                int right=component.TryGetValue(points[b],out int r)?Root(r):b;
                if(left==right)continue;
                component[points[a]]=left;
                component[points[b]]=right;
                if(Distance(right)<Distance(left)) (left,right)=(right,left);
                parents[right]=left;
            }
            if(component==null)return;
            for(int i=0;i<points.Count;i++)
                if(component.TryGetValue(points[i],out int anchor))
                {
                    int from=first+3*Root(anchor),to=first+3*i;
                    data[to]=data[from];
                    data[to+1]=data[from+1];
                }
        }

        private Deck Nearest(double x,double y)
        {
            if(Decks.Length==1) return Decks[0];
            var result=Decks[0];
            double best=double.PositiveInfinity;
            foreach(var d in Decks)
            {
                double distance=d.DistanceSquared(x,y);
                if (distance<best) {best=distance;result=d;}
            }
            return result;
        }
    }
}
