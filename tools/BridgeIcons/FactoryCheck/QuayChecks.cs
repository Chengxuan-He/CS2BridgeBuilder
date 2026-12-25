using System.Text.Json;
using System.Xml.Linq;
using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    internal static async Task CheckQuays(Dictionary<string,string> templates,
        Dictionary<(string,string),JsonElement> bindings,Dictionary<string,byte[]> originals)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var references=new Dictionary<double,double[]>();
        int count=0;
        foreach(string style in new[]{"Quay","QuayShallow","QuayDeep"})
        {
            string hash=templates[style];
            var input=originals[hash];
            var source=bindings[(style,hash)];
            var groups=source.GetProperty("utilities").EnumerateArray().Select(g=>
                g.EnumerateArray().Select(e=>e.GetInt32()).ToArray()).ToArray();
            RequireGeometry(groups.Length==3 && groups.All(g=>g.Length==3),style+" utility groups");
            var native=DepthChecks.Paths(XDocument.Load(new MemoryStream(input)));
            string[][] colors={
                new[]{"#7ac6ff","#4a6068","#4e7989"},new[]{"#e39c03","#748991","#8d5b03"},
                new[]{"#9a8a39","#4d4324","#755902"}};
            // Full body + port outline bounds measured in the source view,
            // including the rotated elliptical rim and the exposed stub.
            (double X,double Y)[] centers={(44.490929,46.544859),(49.834436,43.448366),(54.834436,40.351374)};
            foreach(double width in WidthMatrix.Prepend(8d))
            {
                // A unique pavement color identifies the actual visible surface
                // independently of wall, rail and utility layer ordinals.
                var road=new[]{new Strip(width,0x12ab45,false)};
                for(int mask=0;mask<8;mask++)
                {
                    string svg=await GenerateAsync(style,source.GetProperty("source").GetString()!,input,
                        road,utilities:Utilities(mask));
                    string label=$"{style} {width}m utilities={mask}";
                    var paths=DepthChecks.Paths(XDocument.Parse(svg));
                    var pavement=paths.Single(e=>(string?)e.Attribute("fill")=="#12ab45");
                    var corners=new Shape(pavement,null).Points;
                    RequireGeometry(corners.Count==4,label+" malformed roadway");
                    // Compare both transverse and longitudinal vectors after the
                    // root transform. A matching width in metres alone is insufficient.
                    var projected=corners.SelectMany(p=>new[]{p.X-corners[0].X,p.Y-corners[0].Y}).ToArray();
                    if(references.TryGetValue(width,out var expected))
                    {
                        for(int j=0;j<projected.Length;j++)
                            RequireGeometry(Math.Abs(projected[j]-expected[j])<1e-6,
                                $"{label} projected corner {j}: {projected[j]} vs {expected[j]}");
                    }
                    else references.Add(width,projected);
                    var rims=paths.Where(e=>(string?)e.Attribute("fill")=="#716e6e")
                        .SelectMany(e=>new Shape(e,null).Points).ToArray();
                    foreach(var p in corners)
                        RequireGeometry(rims.Any(q=>Math.Abs(p.X-q.X)<1e-5&&Math.Abs(p.Y-q.Y)<1e-5),
                            $"{label} unbound road edge {p}");
                    // Remove only the final canvas fit. Recover the actual
                    // wall center and its transverse axis from emitted art.
                    var wall=new Shape(new XElement(paths[0]),null).Points;
                    double cx=wall.Average(p=>p.X),cy=wall.Average(p=>p.Y);
                    double ux=wall[0].X+wall[1].X-2*cx,uy=wall[0].Y+wall[1].Y-2*cy;
                    double length=Math.Sqrt(ux*ux+uy*uy);
                    int active=Enumerable.Range(0,3).Count(g=>(mask&(1<<g))!=0);
                    double slot=-(active-1)*.5;
                    for(int g=0;g<groups.Length;g++)
                    {
                        bool show=(mask&(1<<g))!=0;
                        double dx=cx+6*slot*ux/length-centers[g].X,dy=cy+6*slot*uy/length-centers[g].Y;
                        for(int k=0;k<3;k++)
                        {
                            var parts=paths.Where(p=>(string?)p.Attribute("fill")==colors[g][k]).ToArray();
                            RequireGeometry(parts.Length==(show?1:0),$"{label} wrong group {g} part {k}");
                            if(!show)continue;
                            var before=new Shape(native[groups[g][k]],null).Points;
                            var after=new Shape(new XElement(parts[0]),null).Points;
                            RequireGeometry(before.Count==after.Count,label+" altered pipe");
                            for(int j=0;j<after.Count;j++)
                                RequireGeometry(Math.Abs(after[j].X-before[j].X-dx)<2e-6&&
                                    Math.Abs(after[j].Y-before[j].Y-dy)<2e-6,$"{label} misplaced pipe {g}/{k}");
                        }
                        if(show)slot++;
                    }
                    count++;
                }
            }
        }
        Console.Error.WriteLine($"Checked {count} final quay surfaces, attached rims and independent service groups.");
    }
}
