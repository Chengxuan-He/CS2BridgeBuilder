using System.Globalization;
using System.Xml.Linq;

namespace BridgeBuilder.Bridges;

internal static class DepthChecks
{
    // A clipped copy is one part of the same logical contribution. Count it
    // once only after verifying its paths, the partition and every reference.
    internal static XElement[] Paths(XDocument xml)
    {
        var ns=xml.Root!.Name.Namespace;
        var groups=xml.Descendants(ns+"g").Where(g=>
            ((string?)g.Attribute("clip-path"))?.StartsWith("url(#depth",StringComparison.Ordinal)==true).ToArray();
        if(groups.Length==0) return xml.Descendants(ns+"path").ToArray();
        var clips=xml.Descendants(ns+"clipPath").ToDictionary(c=>c.Attribute("id")!.Value);
        string Id(XElement g)=>g.Attribute("clip-path")!.Value[5..^1];
        foreach(var copies in groups.GroupBy(g=>Id(g).Split('-')[0]))
        {
            string? paint=null;
            var masks=new List<double[]>();
            double total=0,extent=0;
            foreach(var g in copies)
            {
                string id=Id(g);
                string paths=string.Concat(g.Elements()).Replace(id+"-","");
                paint??=paths;
                Verify(paint==paths,"split paint changed");
                var vertices=clips[id].Element(ns+"polygon")!.Attribute("points")!.Value
                    .Split(new[]{' ',','},StringSplitOptions.RemoveEmptyEntries)
                    .Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray();
                Verify(vertices.Length>=6&&vertices.Length%2==0,"empty split mask");
                extent=Math.Max(extent,vertices.Max(Math.Abs));
                double area=0;
                for(int i=0,j=vertices.Length-2;i<vertices.Length;j=i,i+=2)
                    area+=vertices[j]*vertices[i+1]-vertices[i]*vertices[j+1];
                Verify(area>0,"invalid clip winding");
                total+=area/2;
                foreach(var p in masks) Verify(Separate(p,vertices)||Separate(vertices,p),"duplicate visible paint");
                masks.Add(vertices);
                if(masks.Count>1) g.Remove();
            }
            Verify(masks.Count>1 && Math.Abs(4*extent*extent-total)<1e-4,"gap in clip partition");
        }
        return xml.Descendants(ns+"path").ToArray();
    }

    private static bool Separate(double[] p,double[] q)
    {
        for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2)
        {
            double x=p[i]-p[j],y=p[i+1]-p[j+1];
            if(x*x+y*y<1e-14)continue;
            bool outside=true;
            for(int k=0;k<q.Length;k+=2)
                if(x*(q[k+1]-p[j+1])-y*(q[k]-p[j])>1e-5){outside=false;break;}
            if(outside)return true;
        }
        return false;
    }

    private static double[] Rect(double x0,double x1,double start,double end,double y0=0,double y1=2) =>
        new[]{x0,y0,start,x1,y0,end,x1,y1,end,x0,y1,start};

    // Read the actual clip polygons emitted by the compositor. The caller chooses
    // a sample strictly inside the original faces named in the query.
    internal static string Layers(string svg,double x,double y,string included)
    {
        var root=XElement.Parse("<svg>"+svg+"</svg>");
        var clips=root.Descendants("clipPath").ToDictionary(p=>(string)p.Attribute("id")!);
        string result="";
        foreach(var item in root.Elements())
        {
            if(item.Name=="defs") continue;
            if(item.Attribute("clip-path") is {} attr)
            {
                var clip=clips[attr.Value[5..^1]];
                string points=(string)clip.Element("polygon")!.Attribute("points")!;
                var p=points.Split(new[]{' ',',','\n'},StringSplitOptions.RemoveEmptyEntries)
                    .Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray();
                bool inside=false;
                for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2)
                    if((p[i+1]>y)!=(p[j+1]>y) && x<(p[j]-p[i])*(y-p[i+1])/(p[j+1]-p[i+1])+p[i])
                        inside=!inside;
                if(!inside) continue;
            }
            foreach(var shape in item.DescendantsAndSelf("path"))
            {
                string name=(string)shape.Attribute("fill")!;
                if(included.Contains(name)) result+=name;
            }
        }
        return result;
    }

    private static void Verify(bool ok,string label)
    {
        if(!ok) throw new InvalidDataException("Depth solver: "+label);
    }

    internal static void Run()
    {
        const string a="<path fill=\"A\"/>", b="<path fill=\"B\"/>", c="<path fill=\"C\"/>";
        var scene=new DepthScene();
        scene.Add(a,Rect(0,10,10,0));
        scene.Add(b,Rect(0,1,7,7));
        Verify(scene.Compose()==b+a,"local overlap takes precedence over centroid and source order");

        scene=new DepthScene();
        scene.Add(a,new double[]{0,0,4, 0,4,4, 4,0,4});
        scene.Add(b,new double[]{1,4,1, 4,1,1, 4,4,1});
        scene.Add(c,Rect(4,5,-2,-2));
        Verify(scene.Compose()==a+b+c,"disjoint triangles and edge-only contact");

        scene=new DepthScene();
        scene.AddCalibrated(a,0.05,Rect(0,2,0.04,0.04));
        scene.Add(b,Rect(0,2,0,0));
        scene.Add(c);
        Verify(scene.Compose()==a+b+c,"calibrated tie and unknown foreground");
        scene=new DepthScene();
        scene.Add(a,Rect(0,2,0,0));
        scene.Add(b,Rect(0,2,0,0));
        scene.Add(c,Rect(0,2,1,1));
        Verify(scene.Compose()==a+b+c,"coplanar markings retain local order");
        scene=new DepthScene();
        scene.Add(a,Rect(0,8,4,-4));
        scene.AddRoad(b,Rect(0,8,0,0));
        scene.Add(c);
        string protectedRoad=scene.Compose();
        Verify(protectedRoad.Split(b).Length==2 && Layers(protectedRoad,1,1,"ABC")=="BAC" &&
            Layers(protectedRoad,7,1,"ABC")=="ABC","split beam preserves road and unknown foreground");

        string? baseline=null;
        foreach(double origin in new[]{0d,1e7,-1e7})
        {
            scene=new DepthScene();
            scene.Add(a,Rect(0,8,origin,origin));
            scene.Add("<defs><clipPath id=\"window\"><rect width=\"8\" height=\"2\"/></clipPath></defs>"+
                      "<g clip-path=\"url(#window)\">"+b+c+"</g>",Rect(0,8,origin-4,origin+4));
            string svg=scene.Compose();
            baseline??=svg;
            Verify(baseline==svg && svg==scene.Compose(),"stable depth-origin and repeated order");
            Verify(Layers(svg,1,1,"ABC")=="BCA" && Layers(svg,7,1,"ABC")=="ABC","reversal with details");
            var root=XElement.Parse("<svg>"+svg+"</svg>");
            var ids=root.Descendants("clipPath").Select(x=>(string)x.Attribute("id")!).ToArray();
            Verify(ids.Distinct().Count()==ids.Length &&
                root.Descendants("g").All(x=>ids.Contains(x.Attribute("clip-path")!.Value[5..^1])),
                "split window references");
        }

        scene=new DepthScene();
        scene.Add(a,Rect(0,10,0,0));
        scene.Add(b,Rect(0,3,1,1),Rect(7,10,-1,-1));
        string separated=scene.Compose();
        Verify(Layers(separated,1,1,"AB")=="AB" && Layers(separated,9,1,"AB")=="BA","disconnected crossings");

        scene=new DepthScene();
        scene.Add(a,Rect(0,12,.5,.5,-1,1));
        scene.Add(b,new[]{.25,0,1, 1.75,0,1, 6.75,10,1, 5.25,10,1});
        scene.Add(c,new[]{10.25,0,0, 11.75,0,0, 6.75,10,2, 5.25,10,2});
        string cycle=scene.Compose();
        Verify(Layers(cycle,1,.4,"AB")=="AB" && Layers(cycle,11,.4,"AC")=="CA" &&
            Layers(cycle,6,9.6,"BC")=="BC","three-way cycle");
    }
}
