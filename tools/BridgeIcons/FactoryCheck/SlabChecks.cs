using System.Text.Json;
using System.Xml.Linq;
using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    internal static async Task CheckArchedSlabs(string style,byte[] original,JsonElement binding)
    {
        bool dual=style!="ArchedTruss";
        int count=0;
        void Check(XDocument xml,bool prototype,string label)
        {
            var paths=DepthChecks.Paths(xml);
            // Keep prototype transforms. Remove only the final canvas fit on
            // generated icons so both sets use the same 64-unit coordinates.
            if(!prototype)xml.Root!.Elements().Single().Attribute("transform")!.Remove();
            XElement[] Painted(string fill)=>paths.Where(p=>(string?)p.Attribute("fill")==fill).ToArray();
            var sides=Painted("#505d5c");
            var ends=Painted("#606b68");
            RequireGeometry(sides.Length==(dual?2:1)&&ends.Length==sides.Length,label+" slab count");
            int prior=-1;
            for(int i=0;i<sides.Length;i++)
            {
                var road=prototype ? paths[binding.GetProperty("decks")[sides.Length-1-i].GetProperty("remove")[0].GetInt32()]
                    : Painted(dual&&i==0?"#34cd67":"#12ab45").Single();
                var top=new Shape(road,null).Points;
                RequireGeometry(top.Count==4,label+" pavement");
                var a=top.MinBy(p=>p.X);
                var b=top.MaxBy(p=>p.Y);
                var c=top.MaxBy(p=>p.X);
                void Face(XElement element,(double X,double Y) from,(double X,double Y) to)
                {
                    var points=new Shape(element,null).Points;
                    RequireGeometry(points.Count==4,label+" face");
                    foreach(var v in new[]{from,to})
                    foreach(double drop in new[]{0d,2d})
                        RequireGeometry(points.Any(p=>Math.Abs(p.X-v.X)<1e-6&&Math.Abs(p.Y-v.Y-drop)<1e-6),
                            $"{label} level {i} disconnected {v} + {drop}");
                }
                Face(sides[i],a,b);
                Face(ends[i],b,c);
                // The single deck paints its faces over the pavement edge.
                // Double decks insert the pavement after each slab pair.
                foreach(var element in dual?new[]{sides[i],ends[i],road}:new[]{road,sides[i],ends[i]})
                {
                    int current=Array.IndexOf(paths,element);
                    RequireGeometry(current>prior,label+" slab order");
                    prior=current;
                }
                count++;
            }
            var (attribute,color,minimum)=style switch
            {
                "ArchedTruss" => ("stroke","#d2b985",13),
                "ArchedTrussDouble" => ("stroke","#d1b773",17),
                _ => ("fill","#b4c3b7",11)
            };
            RequireGeometry(paths.Skip(prior+1).Count(p=>(string?)p.Attribute(attribute)==color)>=minimum,
                label+" truss hidden behind slab");
        }
        Check(XDocument.Load(new MemoryStream(original)),true,style+" original");
        foreach(double width in WidthMatrix)
        foreach(int offset in dual?new[]{-10,10}:new[]{0})
        foreach(bool opposite in dual?new[]{false,true}:new[]{false})
        {
            double other=width<13?64:4;
            var upper=new[]{new Strip(offset>0?other:width,0x12ab45,false)};
            var lower=dual?new[]{new Strip(offset>0?width:other,0x34cd67,false)}:null;
            var svg=await GenerateAsync(style,binding.GetProperty("source").GetString()!,original,
                upper,lower,dual?DeckArrangement.For(offset):null,auxiliaryOpposite:opposite);
            Check(XDocument.Parse(svg),false,$"{style} {width}m {offset} opposite={opposite}");
        }
        Console.Error.WriteLine($"Checked {count} {style} slab pairs including prototype.");
    }
}
