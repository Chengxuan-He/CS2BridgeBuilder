using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSvgFactory
{
    internal static void CheckCanvas(string svg)
    {
        var xml=XDocument.Parse(svg);
        string transform=xml.Root!.Elements().First().Attribute("transform")!.Value;
        double scale=double.Parse(transform.Split("scale(")[1].Split(')')[0],System.Globalization.CultureInfo.InvariantCulture);
        foreach(var marker in DepthChecks.Paths(xml))
        {
            var fill=(string?)marker.Attribute("fill");
            if(fill is not ("#fff8df" or "#e5ded0" or "#e7b657"))continue;
            var p=Numbers((string)marker.Attribute("d")!);
            double Ratio(double x,double y)=>Math.Sqrt(x*x+y*y)*scale/256;
            if(fill=="#fff8df")
            {
                Close(Ratio(p[0]-(p[6]+p[8])/2,p[1]-(p[7]+p[9])/2),.10,"Final arrow length");
                RequireGeometry(Ratio(p[2]-p[12],p[3]-p[13])<=.08000001,"Final arrowhead too wide");
            }
            else
                RequireGeometry(Math.Max(Ratio(p[0]-p[6],p[1]-p[7]),Ratio(p[2]-p[4],p[3]-p[5]))<=.01000001,
                    "Final divider too wide");
        }
    }

    internal static void CheckShortSpans()
    {
        var shared=new[]{new Strip(10,0x666363,false,Flow.Both,Use.Car)};
        var drawn=new HashSet<int>();
        double[][] Paint(double length)
        {
            double[] deck={0,0,0,0,length,0,10,length,0,10,0,0};
            var paint=RoadIconFactory.Prepare(deck,10,10,shared)(100,drawn);
            return XElement.Parse("<svg>"+paint+"</svg>").Elements().Where(e=>(string?)e.Attribute("fill")=="#fff8df")
                .Select(e=>Numbers((string)e.Attribute("d")!)).ToArray();
        }
        RequireGeometry(Paint(9).Length==0 && drawn.Count==0,"Undersized end span claimed an arrow");
        var pair=Paint(11);
        RequireGeometry(pair.Length==2 && pair[0][0]<5 && pair[1][0]>5,"Short two-way arrows overlap");
        foreach(var p in pair)Close(Math.Abs(p[1]-p[7]),10,"Short span changed fixed length");
        RequireGeometry(Paint(50).Length==0,"Claimed arrow repeated on an earlier span");
        drawn.Clear();
        pair=Paint(22);
        RequireGeometry(pair.Length==2 && pair[0][0]==5 && pair[1][0]==5 && pair[0][7]>pair[1][7],
            "Longitudinal two-way arrows are not separated");
    }

    internal static void CheckCrowdedMarkings()
    {
        foreach(int lanes in new[]{2,4,6,8,16})
        foreach(double length in new[]{7d,15d,54d})
        {
            double width=lanes==2 ? 32 : 4*lanes;
            double lane=width/lanes;
            double[] deck={0,0,0,0,length,0,width,length,0,width,0,0};
            var strips=Enumerable.Range(0,lanes).Select(i=>
                new Strip(lane,0x666363,i>0,i%2==0?Flow.Reverse:Flow.Forward,Use.Car)).ToArray();
            double crowd=Math.Clamp((lanes-4)/4d,0,1);
            double side=Math.Max(length,width);
            double expectedWidth=Math.Min(.08*side,lane*(.92-.30*crowd));
            double expectedLength=.10*side;
            var paint=XElement.Parse("<svg>"+RoadIconFactory.Prepare(deck,width,width,strips)(side)+"</svg>");
            var arrows=paint.Elements().Where(e=>(string?)e.Attribute("fill")=="#fff8df").ToArray();
            RequireGeometry(arrows.Length==lanes,"Crowded layout lost a direction symbol");
            for(int i=0;i<lanes;i++)
            {
                var p=Numbers((string)arrows[i].Attribute("d")!);
                Close(p[2]-p[12],expectedWidth,"Arrow width");
                Close((p[1]-p[7])*(i%2==0?-1:1),expectedLength,"Arrow length or direction");
                for(int j=0;j<p.Length;j+=2)
                    RequireGeometry(p[j]>i*lane&&p[j]<(i+1)*lane&&p[j+1]>0&&p[j+1]<length,
                        "Arrow escaped the terminal strip");
            }
            var dividers=paint.Elements().Where(e=>(string?)e.Attribute("fill") is "#e5ded0" or "#e7b657").ToArray();
            RequireGeometry(dividers.Length==lanes-1,"Crowded layout lost a divider");
            foreach(var path in dividers)
            {
                var band=Numbers((string)path.Attribute("d")!);
                Close(band[4]-band[0],Math.Min(.01*side,.24*lane)*(1-.45*crowd),"Divider thickness");
                Close(band[3]-band[1],length,"Divider reach");
            }
        }
    }

    internal static void CheckArrowGroups()
    {
        static XElement[] Paint(Strip[] road,bool arrows=true)
        {
            double width=road.Sum(s=>s.Width);
            double[] deck={0,0,0,0,54,0,width,54,0,width,0,0};
            var drawn=arrows?null:new HashSet<int>(Enumerable.Range(0,road.Length));
            return XElement.Parse("<svg>"+RoadIconFactory.Prepare(deck,width,width,road)(64,drawn)+"</svg>")
                .Elements().ToArray();
        }
        static bool Symbol(XElement path)=>(string?)path.Attribute("fill")=="#fff8df";
        static string[] Symbols(Strip[] road)=>Paint(road).Where(Symbol).Select(p=>(string)p.Attribute("d")!).ToArray();
        foreach(var flow in new[]{Flow.Forward,Flow.Reverse,Flow.Both})
        foreach(int count in new[]{2,8})
        {
            var road=Enumerable.Range(0,count).Select(i=>i==0
                ?new Strip(2,0x287c74,false,flow,Use.Cycle)
                :new Strip(4,0xa3473d,true,flow,Use.Transit,true,Game.Net.TrackTypes.Tram)).ToArray();
            double width=road.Sum(s=>s.Width);
            var symbols=Symbols(road);
            RequireGeometry(symbols.Length==(flow==Flow.Both?2:1) &&
                symbols.SequenceEqual(Symbols(new[]{new Strip(width,0x666363,false,flow,Use.Car)})),
                "Grouped arrows differ from a single lane of the combined width");
            foreach(var symbol in symbols)
            {
                var points=Numbers(symbol);
                Close(points[0],width/2,"Unequal lane group center");
                Close(points[2]-points[12],Math.Min(.08*64,.92*width),"Grouped head width cap");
            }
            var paint=Paint(road);
            RequireGeometry(paint.Where(p=>!Symbol(p)).Select(p=>p.ToString()).SequenceEqual(
                Paint(road,false).Select(p=>p.ToString())),"Grouping changed surfaces, rails or dividers");
            var dividers=paint.Where(p=>(string?)p.Attribute("fill")=="#e5ded0").ToArray();
            RequireGeometry(dividers.Length==count-1 &&
                paint.Count(p=>(string?)p.Attribute("fill")=="#dcdcdc")==2*(count-1),"Lost lane-local detail");
            var band=Numbers((string)dividers[0].Attribute("d")!);
            Close(band[4]-band[0],.48*(count==8?.55:1),"Divider density must count lanes");
        }
        var split=Symbols(new[]{new Strip(2,0,false,Flow.Forward),new Strip(4,0,false,Flow.Forward),
            new Strip(1,0,false),new Strip(3,0,false,Flow.Forward),new Strip(2,0,true,Flow.Reverse)});
        RequireGeometry(split.Length==3,"Gap and direction boundaries must split unmarked runs");
        for(int i=0;i<3;i++)Close(Numbers(split[i])[0],new[]{3,8.5,11}[i],"Separated group center");
    }

    internal static void CheckPaintOrder(string style,string hash,JsonElement variant,byte[] source,bool dual)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var profile=BridgeIconProfiles.Load(style,hash);
        int[]? order=variant.TryGetProperty("paintOrder",out var paint)
            ? paint.EnumerateArray().Select(v=>v.GetInt32()).ToArray() : null;
        int[] slots=variant.TryGetProperty("spans",out var spans)
            ? spans.EnumerateArray().Select(s=>s[8].GetInt32()).ToArray()
            : variant.GetProperty("decks").EnumerateArray().Select(d=>d.GetProperty("after").GetInt32()).ToArray();
        bool measured=variant.TryGetProperty("depthSpans",out var selected);
        bool isLift=style.StartsWith("Lift",StringComparison.Ordinal);
        var threshold=style switch
        {
            "Lift01"=>new[]{23.79,23.8},
            "Lift02"=>new[]{28.17,28.18},
            "Lift03"=>new[]{11.60,11.61},
            "Lift04"=>new[]{24.50,24.51},
            "Lift05"=>new[]{21.18,21.19},
            _=>Array.Empty<double>()
        };
        var widths=WidthMatrix.Append(profile.F64[0]).Concat(threshold);
        foreach(double width in widths.Distinct())
        {
            int lanes=width==33?8:16;
            var layout=Enumerable.Range(0,lanes).Select(i=>new Strip(width/lanes,0x666363,i>0,Flow.Forward,Use.Car)).ToArray();
            var frame=new StructureFactory(style,profile,layout,dual?layout:null,dual?DeckArrangement.For(-10):null);
            var layers=frame.Build(source);
            var roads=frame.FinishRoads(frame.PaintRoads(new RailArt(64)));
            var actual=frame.Merge(layers,roads);
            var expected=new StringBuilder();
            foreach(int index in (order??Enumerable.Range(0,layers.Length)).Prepend(-1))
            {
                if(index>=0)expected.Append(layers[index]);
                for(int i=slots.Length-1;i>=0;i--)
                    if(slots[i]==index)expected.Append(roads[i]);
            }
            if(!measured)
                RequireGeometry(actual.Contains(expected.ToString(),StringComparison.Ordinal),"Merged road detached from its source layer");
            else
                frame.CheckDepthFields(selected);
            if(isLift)
            {
                bool overlap=frame.LiftOverlap();
                RequireGeometry(overlap==(width>=threshold[1]),"Lift crossing at "+width);
                if(!overlap) RequireGeometry(actual.Contains(expected.ToString(),StringComparison.Ordinal),
                    "Disjoint spans lost source order at "+width);
                int rear=slots[0],raised=slots[1];
                // Give the production merger an intentionally contradictory fallback.
                // At the first real overlap, geometry must override it for both
                // the running surface and the attached fascia.
                frame.ReverseFallback(rear,raised);
                if(variant.TryGetProperty("depthFascias",out var fascia))
                    frame.ReverseFallback(fascia[0].GetInt32(),fascia[1].GetInt32());
                var reversed=frame.Merge(layers,roads);
                void CheckOrder(string far,string near)
                {
                    int r=reversed.IndexOf(far,StringComparison.Ordinal);
                    int m=reversed.IndexOf(near,StringComparison.Ordinal);
                    RequireGeometry(r>=0&&m>=0&&(r<m)==overlap,"Lift precedence at "+width);
                }
                CheckOrder(layers[rear]+roads[0],layers[raised]+roads[1]);
                if(fascia.ValueKind==JsonValueKind.Array)
                    CheckOrder(layers[fascia[0].GetInt32()],layers[fascia[1].GetInt32()]);
            }
            if(style=="Lift01"&&width>=33)
            {
                // Test real serialized fascia/road pairs, independently of the profile order.
                int approach=actual.IndexOf(layers[13]+roads[0],StringComparison.Ordinal);
                int lift=actual.IndexOf(layers[8]+roads[1],StringComparison.Ordinal);
                int front=actual.IndexOf(layers[9]+roads[2],StringComparison.Ordinal);
                RequireGeometry(approach>=0&&approach<lift&&lift<front,"Lift01 approach covered the raised span");
            }
            if(style=="Draw03"&&width==64)
            {
                // Tag the two fascia/road pairs to read the local painter order
                // at opposite sides of the real hinge crossing in source units.
                string[] labels=new string[layers.Length];
                labels[25]="<path fill=\"A\"/>";
                labels[11]="<path fill=\"C\"/>";
                var tagged=frame.Merge(labels,new[]{"","","<path fill=\"B\"/>","<path fill=\"D\"/>"});
                string body=tagged[(tagged.IndexOf("\">",tagged.IndexOf("<g transform",StringComparison.Ordinal),
                    StringComparison.Ordinal)+2)..^10];
                string far=DepthChecks.Layers(body,40.14,35.32,"ABCD");
                string near=DepthChecks.Layers(body,34.10,37.14,"ABCD");
                RequireGeometry(far=="ABCD" && near=="CDAB","Draw03 hinge order "+far+" / "+near);
            }
        }
    }

    private sealed partial class StructureFactory
    {
        internal void CheckDepthFields(JsonElement indices)
        {
            RequireGeometry(indices.GetArrayLength()==depthFaces.Count,"Depth span count");
            foreach(var entry in indices.EnumerateArray())
            {
                int index=entry.GetInt32();
                var faces=depthFaces[index];
                var p=surfaces[index].Corners;
                int[] corners={0,1,2,0,2,3};
                for(int i=0;i<corners.Length;i++)
                {
                    var point=faces[i/3];
                    int j=3*(i%3);
                    Close(point[j],p[3*corners[i]],"Depth footprint X");
                    Close(point[j+1],p[3*corners[i]+1],"Depth footprint Y");
                    RequireGeometry(double.IsFinite(point[j+2]),"Nonfinite depth");
                }
                Close(faces[0][2],faces[1][2],"Common start depth");
                Close(faces[0][8],faces[1][5],"Common end depth");
            }
        }

        internal void ReverseFallback(int rear,int raised)
        {
            int i=Array.IndexOf(paintOrder,rear),j=Array.IndexOf(paintOrder,raised);
            RequireGeometry(i>=0&&i<j,"Expected rear before raised span");
            (paintOrder[i],paintOrder[j])=(paintOrder[j],paintOrder[i]);
        }

        internal bool LiftOverlap()
        {
            var rear=surfaces[0].Corners;
            var lift=surfaces[1].Corners;
            // Use all edge normals as separating axes for these two convex patches.
            foreach(var p in new[]{rear,lift})
            for(int i=0;i<12;i+=3)
            {
                int j=(i+3)%12;
                double x=p[j+1]-p[i+1],y=p[i]-p[j];
                double[] Project(double[] corners)=>Enumerable.Range(0,4)
                    .Select(k=>x*corners[k*3]+y*corners[k*3+1]).ToArray();
                var a=Project(rear);
                var b=Project(lift);
                if(a.Max()<=b.Min()||b.Max()<=a.Min())return false;
            }
            return true;
        }
    }
}
