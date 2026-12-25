using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using Game.Prefabs;
using static BridgeBuilder.Bridges.RoadIconFactory;
using static BridgeBuilder.Bridges.ProjectionReplay;
using StructureFactory = BridgeBuilder.Bridges.ProjectedIcon.StructureFactory;

internal static class BaseGameRoadCheck
{
    // Reduced resources.assets snapshots. Follow the first matching elevated subsection,
    // count overlapping pieces once, and mirror NetPieceLanes X for inverted sections.
    // Only positive-width lanes are recorded. No Unity world is needed for replay.
    private record Input(double X, double Width, string Flags);
    private record Road(int PathId, string Name, double Width, double[] Sections, Input[] Lanes, string Arrows);

    internal static double Canvas(string svg)
    {
        var transform=XDocument.Parse(svg).Root!.Elements().First().Attribute("transform")!.Value;
        double scale=double.Parse(transform.Split("scale(")[1].Split(')')[0],CultureInfo.InvariantCulture);
        return 256/scale;
    }

    internal static void CheckWidth(int variant, double width, StructureFactory frame)
    {
        // Measure the actual output footprint independently of the production gain
        // calculation. Area divided by squared centerline length gives mean aspect.
        static double Aspect(double[] deck)
        {
            double twiceArea = 0;
            for (int a = 0; a < 12; a += 3)
            {
                int b = (a + 3) % 12;
                twiceArea += deck[a] * deck[b + 1] - deck[b] * deck[a + 1];
            }
            double dx = (deck[3] + deck[6] - deck[0] - deck[9]) / 2;
            double dy = (deck[4] + deck[7] - deck[1] - deck[10]) / 2;
            return Math.Abs(twiceArea) / (2 * (dx * dx + dy * dy));
        }
        double prior = Math.Max(8.5 + .5 * width, 1.3 * width - .6);
        var oldFrame = new StructureFactory(Template(variant), prior);
        double floor = width <= 13 ? .14 + .08 * (width - 4) / 9 :
            width <= 33 ? .22 + .14 * (width - 13) / 20 :
            width <= 64 ? .36 + .12 * (width - 33) / 31 : .48 + (width - 64) * .002;
        double expected = Math.Max(floor, Aspect(oldFrame.Deck()));
        if (oldFrame.IconWidth != prior || frame.IconWidth < prior - 1e-10 ||
            Math.Abs(Aspect(frame.Deck()) - expected) > 1e-10)
            throw new InvalidDataException($"Suspension variant {variant} at {width} m has incorrect projected width.");
    }

    internal static async Task Run(string? output)
    {
        using var data=typeof(BaseGameRoadCheck).Assembly.GetManifestResourceStream("BaseGameRoads.json")!;
        using var doc=JsonDocument.Parse(data);
        var roads=doc.RootElement.GetProperty("Roads").Deserialize<Road[]>()!;
        if (roads.Length!=37 || roads.Select(r=>r.PathId).Distinct().Count()!=roads.Length)
            throw new InvalidDataException("Incomplete base game road snapshots");
        int count=0;
        foreach (var road in roads)
        {
            void Check(bool ok,string reason)
            {
                if (!ok) throw new InvalidDataException($"{road.Name} ({road.PathId}) {reason}");
            }
            double x=-road.Width/2;
            var surfaces=road.Sections.Select(w=>{
                var surface=new Footprint(x+w/2,w);
                x+=w;
                return surface;
            }).ToArray();
            var lanes=road.Lanes.Select(l=>new Lane(l.X,l.Width,Enum.Parse<LaneFlags>(l.Flags))).ToArray();
            var strips=Layout(road.Width,lanes,surfaces);
            Check(x==road.Width/2 && strips.Sum(s=>s.Width)==road.Width,"deck width");
            var traffic=lanes.Where(l=>l.Flags.HasFlag(LaneFlags.Road)).OrderBy(l=>l.Center).ToArray();
            Check(traffic.Length==road.Arrows.Length,"traffic count");
            // Derive expected intervals directly from native lane snapshots,
            // independent of the renderer's strip layout and divider flags.
            var groups=new System.Collections.Generic.List<(char Flow,double Left,double Right)>();
            for(int i=0;i<traffic.Length;i++)
            {
                var lane=traffic[i];
                double left=lane.Center-lane.Width/2, right=lane.Center+lane.Width/2;
                if(groups.Count>0 && groups[^1].Right==left && groups[^1].Flow==road.Arrows[i])
                    groups[^1]=(road.Arrows[i],groups[^1].Left,right);
                else groups.Add((road.Arrows[i],left,right));
            }
            double edge=-road.Width/2;
            foreach (var strip in strips)
            {
                if (strip.Kind!=Use.Surface)
                {
                    var lane=lanes.Single(l=>l.Center==edge+strip.Width/2);
                    var kind=lane.Flags.HasFlag(LaneFlags.Pedestrian) ? Use.Walk :
                        lane.Flags.HasFlag(LaneFlags.PublicOnly) ? Use.Transit : Use.Car;
                    Check(strip.Width==lane.Width && strip.Kind==kind,"lane geometry or use");
                }
                edge+=strip.Width;
            }
            Check(strips.Count(s=>s.Kind!=Use.Surface)==lanes.Length,"lost lane");
            string? baseline=null;
            foreach (int variant in new[]{2,3,4,5})
            {
                var svg=await GenerateAsync(variant,strips);
                baseline ??= svg;
                Check(svg==baseline,"source identity changed canonical SVG");
                var paths=XDocument.Parse(svg).Descendants().Where(p=>p.Name.LocalName=="path").ToArray();
                var arrows=paths.Where(p=>(string?)p.Attribute("fill")=="#fff8df").ToArray();
                Check(arrows.Length==groups.Count,"painted arrow count");
                var factory=Frame(Template(variant),road.Width);
                var deck=factory.Deck();
                CheckWidth(variant,road.Width,factory);
                for (int i=0;i<arrows.Length;i++)
                {
                    var a=arrows[i].Attribute("d")!.Value.Trim('M','Z').Replace('L',' ')
                        .Split(' ',StringSplitOptions.RemoveEmptyEntries)
                        .Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray();
                    bool forward=groups[i].Flow=='+';
                    Check((a[0]>(a[6]+a[8])/2)==forward,"arrow direction");
                    double f=0.5+(groups[i].Left+groups[i].Right)/(2*road.Width);
                    double dx=(deck[3]-deck[0])*(1-f)+(deck[6]-deck[9])*f;
                    double dy=(deck[4]-deck[1])*(1-f)+(deck[7]-deck[10])*f;
                    double h=.05*Canvas(svg)/Math.Sqrt(dx*dx+dy*dy);
                    double t=Math.Min(.912,.99-h)+(forward ? h : -h);
                    for (int j=0;j<2;j++)
                    {
                        double left=deck[j]*(1-t)+deck[j+3]*t;
                        double right=deck[j+9]*(1-t)+deck[j+6]*t;
                        Check(Math.Abs(a[j]-(left+(right-left)*f))<1e-8,"projected arrow position");
                    }
                }
                if(output!=null)
                {
                    var folder=Directory.CreateDirectory(Path.Combine(output,"base-game",$"v{variant}"));
                    File.WriteAllText(Path.Combine(folder.FullName,road.Name+".svg"),svg);
                }
                count++;
            }
        }
        Console.WriteLine($"Passed {roads.Length} base game road snapshots across {count} suspension icons.");
    }
}
