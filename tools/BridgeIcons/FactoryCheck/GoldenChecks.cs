using System.Text.Json;
using System.Xml.Linq;
using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    internal static void CheckGolden(string hash,byte[] svg,JsonElement binding)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        const string style="SuspensionGolden";
        var profile=BridgeIconProfiles.Load(style,hash);
        var paths=XDocument.Load(new MemoryStream(svg)).Descendants().Where(e=>e.Name.LocalName=="path").ToArray();
        var order=binding.GetProperty("paintOrder").EnumerateArray().Select(i=>i.GetInt32()).ToList();
        foreach(var (rear,front) in new[]{(17,7),(18,7),(15,14),(24,20),(7,19),(7,22),(7,23)})
            RequireGeometry(order.IndexOf(rear)<order.IndexOf(front),$"Golden source order {rear} / {front}");
        int checkedPoints=0;
        foreach(double width in WidthMatrix)
        {
            var frame=new StructureFactory(style,profile,new[]{new Strip(width,0x666363,false)},null,null);
            var layers=frame.Build(svg);
            var deck=frame.Decks.Single();
            double dx=deck.Corners[0]-deck.Original[0],dy=deck.Corners[1]-deck.Original[1];
            // Check the coordinates recovered from emitted SVG transforms,
            // independently of the vertex displacements used to fit its bounds.
            foreach(int id in new[]{0,1,2,3,4,5,6,14,15,16,17,18,19,20,21,22,23,24})
            {
                var original=new Shape(paths[id],null).Points;
                var element=XElement.Parse(layers[id]);
                var actual=new Shape(element,null).Points;
                RequireGeometry(original.Count==actual.Count,"Golden source geometry changed");
                if(id is 15 or 24)
                    RequireGeometry(paths[id].Attribute("d")!.Value==element.Attribute("d")!.Value,
                        $"Arch {id} edited an endpoint without transforming its arc");
                for(int i=0;i<original.Count;i++)
                {
                    var p=original[i];
                    // Both tower planes carry the complete main and end cables.
                    // The two cap polygons straddle them. Each arch interpolates
                    // in source X, including overhang beyond the anchor pair.
                    double k=id switch
                    {
                        0 or 1 or 2 or 17 or 18 => -1,
                        3 or 4 => i>=5&&i<=12 ? -1:1,
                        15 => 1-2*(p.X-original[6].X)/(original[1].X-original[6].X),
                        24 => 1-2*(p.X-original[0].X)/(original[1].X-original[0].X),
                        _ => 1
                    };
                    string label=$"Golden {width}m path {id} vertex {i}";
                    Close(actual[i].X,p.X+k*dx,label+" X");
                    Close(actual[i].Y,p.Y+k*dy,label+" Y");
                    checkedPoints++;
                }
            }
        }
        Console.Error.WriteLine($"Checked {checkedPoints} golden suspension arch, cable, tower and cap points.");
    }
}
