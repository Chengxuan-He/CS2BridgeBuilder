using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Xml.Linq;
using BridgeBuilder.Bridges;
using static BridgeBuilder.Bridges.ProjectionReplay;
using StructureFactory = BridgeBuilder.Bridges.ProjectedIcon.StructureFactory;
using static BridgeBuilder.Bridges.RoadIconFactory;
using Game.Prefabs;

static void Require(bool ok, string reason)
{
    if (!ok) throw new Exception(reason);
}

// No output directory means a pure in-memory regression run.
var output = args.Length==0 ? null : Directory.CreateDirectory(args[0]).FullName;
using var scope = GenerationParameters.Begin();
static Strip[] Road(int lanes,double width) => Enumerable.Range(0,lanes)
    .Select(i => new Strip(width/lanes,0x666363,i>0)).ToArray();

// Identify the original structural paths independently of their new paint slots.
static (XElement[] Road, string Key) CheckDepth(string svg, StructureFactory factory)
{
    var frame = factory.Generate();
    var original = XElement.Parse("<svg>"+frame.Back+frame.Front+"</svg>").Elements().ToArray();
    var output = XDocument.Parse(svg).Descendants().Where(e=>e.Name.LocalName=="path").ToArray();
    var order = output.Select(e=>Array.FindIndex(original,p=>
        p.Attribute("d")!.Value==e.Attribute("d")!.Value &&
        p.Attribute("fill")!.Value==e.Attribute("fill")!.Value)).ToArray();
    int first=Array.IndexOf(order,-1),last=Array.LastIndexOf(order,-1);
    Require(original.Length==33 && order.Distinct().Count()==34,"missing source structure or road");
    Require(Array.IndexOf(order,10)<first && Array.IndexOf(order,11)>last,"fascia or foreground tower");
    Require(Array.IndexOf(order,14)<Array.IndexOf(order,11),"crossbeam must pass behind near tower");
    Require(Array.IndexOf(order,11)<Array.IndexOf(order,18),"coplanar tower highlight");
    // The canonical lower crossbeam clears the road for every accepted alias.
    Require(order.Count(i=>i==17)==1 && Array.IndexOf(order,17)>last,"canonical beam clearance");
    return (output.Where((_,i)=>order[i]<0).ToArray(),string.Join(",",order.Where(i=>i>=0)));
}
if (args.Length > 1)
{
    int variant = int.Parse(args[1]);
    var strips = args.Skip(2).Select((s,i) => {
        var parts=s.Split(':');
        double width=double.Parse(parts[0],CultureInfo.InvariantCulture);
        Require(double.IsFinite(width) && width>0, "Invalid strip width");
        var flow=parts.Length>2 ? Enum.Parse<Flow>(parts[2],true) : Flow.None;
        return new Strip(width,parts.Length>1?Convert.ToUInt32(parts[1],16):0x666363,i>0,flow);
    }).ToArray();
    Require(strips.Length>0,"Supply widths in meters, optionally width:rrggbb:Forward, Reverse, Both or None");
    File.WriteAllText(Path.Combine(output!,"Suspension.svg"),await GenerateAsync(variant,strips));
    return;
}

int tests=0;
var canonical=Template(5);
Require(canonical.U32.Length==38 && canonical.F64[0]==24,"incorrect canonical frame");
foreach (int invalid in new[]{1,6})
{
    try { Template(invalid); throw new Exception("unexpected suspension source identity"); }
    catch (NotSupportedException) { }
}
foreach (int variant in new[]{2,3,4,5})
{
    var src=Template(variant);
    Require(ReferenceEquals(src,canonical),"alias loaded a separate numerical template");
    int count=src.I32[1],start=1+5*count;
    foreach(var w in new double[]{1,4,8,10,12,13,16,20,24,32,33,48,64})
    {
        var factory=Frame(src,w);
        BaseGameRoadCheck.CheckWidth(variant,w,factory);
        double mapped=factory.IconWidth;
        var result=factory.Generate();
        var boundary=factory.Deck();
        Require(boundary.SequenceEqual(result.Points.Skip(src.I32[0]*3).Take(12)), "seam mismatch");
        for(int i=0;i<result.Points.Length;i++)
        {
            double expected=src.F64[start+i]+src.F64[start+3*count+i]*((mapped-src.F64[0])/2);
            Require(BitConverter.DoubleToInt64Bits(result.Points[i])==BitConverter.DoubleToInt64Bits(expected),"SIMD mismatch");
        }
        int lanes=Math.Max(1,(int)w/4-1);
        string svg=await GenerateAsync(variant,Road(lanes,w));
        Require(svg==await GenerateAsync(5,Road(lanes,w)), "source alias changed SVG");
        var paths=CheckDepth(svg,factory).Road;
        Require(paths.Length==lanes && (string?)paths[0].Attribute("fill")=="#666363","road paint");
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("de-DE");
        Require(svg==await GenerateAsync(variant,Road(lanes,w)), "unstable generation");
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(output!=null && variant==5 && (w==src.F64[0] || w==8 || w>=32))
            File.WriteAllText(Path.Combine(output,$"Suspension-{w:00}m.svg"),svg);
        tests++;
    }
}
// The first four-point source path is the deck. The next four are
// authored stripes, each narrowed about its own two end centers.
var originalWidth=canonical.F64[0];
var reference=new StructureFactory(canonical,originalWidth);
var stripePlan=RoadIconFactory.Prepare(reference.Deck(),originalWidth,originalWidth,Road(5,originalWidth),canonical);
foreach(double side in new[]{64d,128d})
{
    var bands=XElement.Parse("<svg>"+stripePlan(side)+"</svg>").Elements().Skip(1).ToArray();
    Require(bands.Length==4,"native stripe count");
    for(int i=0;i<bands.Length;i++)
    {
        var p=bands[i].Attribute("d")!.Value.Trim('M','Z').Split(' ',StringSplitOptions.RemoveEmptyEntries)
            .Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray();
        var data=canonical.F64;
        int start=1+3*canonical.I32[1]+2*canonical.I32[0]+8*(1+i);
        foreach(var (a,b) in new[]{(0,6),(2,4)})
        {
            for(int axis=0;axis<=1;axis++)
                Require(Math.Abs(p[a+axis]+p[b+axis]-data[start+a+axis]-data[start+b+axis])<1e-8,"native stripe center");
            double dx=p[a]-p[b],dy=p[a+1]-p[b+1];
            Require(Math.Sqrt(dx*dx+dy*dy)<=side*.01+1e-8,"native stripe cap");
        }
    }
}
var mixed=new[]{new Strip(3,0xaaaaaa,false),new Strip(3,0x488c86,false),
    new Strip(4,0x666363,false),new Strip(4,0x666363,true),
    new Strip(4,0xa56053,false),new Strip(2,0xaaaaaa,false)};
string custom=await GenerateAsync(4,mixed);
Require(custom.Contains("#488c86")&&custom.Contains("#a56053"),"strip colors");
if(output!=null)File.WriteAllText(Path.Combine(output,"Suspension-mixed.svg"),custom);
Console.WriteLine($"Passed {tests} width/variant combinations and mixed road. SIMD={Vector.IsHardwareAccelerated}, doubles={Vector<double>.Count}");

const LaneFlags car = LaneFlags.Road, reverse = car | LaneFlags.Invert;
int combinations=0;
foreach (int variant in new[]{2,3,4,5})
foreach (double width in new double[]{8,12,16,17.5,20,24,32,48,64})
{
    string? structureKey = null;
    async System.Threading.Tasks.Task CheckRoad(string name, string expected, params LaneFlags[] flags)
    {
        double step=width/flags.Length;
        var lanes=flags.Select((f,i)=>new Lane((i+0.5)*step-width/2,step,f)).Reverse().ToList();
        lanes.Add(new Lane(0,width,LaneFlags.Master | car));
        lanes.Add(new Lane(0,width,LaneFlags.Virtual | car));
        var strips=Layout(width,lanes);
        Require(strips.Length==flags.Length, $"{name} {width}m lane count {strips.Length}");
        await CheckSvg(name,expected,strips);
    }
    async System.Threading.Tasks.Task CheckSvg(string name,string expected, Strip[] strips)
    {
        Require(strips.All(s=>s.Width>0) && Math.Abs(strips.Sum(s=>s.Width)-width)<1e-9,name+" width");
        var svg=await GenerateAsync(variant,strips);
        Require(!svg.Contains("NaN") && !svg.Contains("Infinity"),name+" coordinates");
        var factory=Frame(Template(variant),width);
        var (paths,key)=CheckDepth(svg,factory);
        structureKey ??= key;
        Require(structureKey==key,name+" changed structure");
        if (name=="UnknownMedian" || name=="UnknownOverlay")
            Require(paths.Length==(name=="UnknownMedian"?5:3),name+" unexpected markings");
        if (name=="UnknownMedian") Require(svg.Contains("#829086"),"lost section color");
        if (name=="UnknownOnly") Require(paths.Length==1,"unknown surface has decoration");
        var arrows=paths.Where(x=>(string?)x.Attribute("fill")=="#fff8df").ToArray();
        Require(arrows.Length==expected.Length,name+" arrow count");
        var side=BaseGameRoadCheck.Canvas(svg);
        for(int i=0;i<arrows.Length;i++)
        {
            var points=((string)arrows[i].Attribute("d")!).Replace("M","").Replace("L","").TrimEnd('Z')
                .Split(' ',StringSplitOptions.RemoveEmptyEntries).Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray();
            double dx=points[0]-(points[6]+points[8])/2,dy=points[1]-(points[7]+points[9])/2;
            Require(dx*dy>0 && (dx>0?'+':'-')==expected[i],name+" arrow direction");
            Require(Math.Abs(Math.Sqrt(dx*dx+dy*dy)/side-.1)<1e-8,"arrow canvas length");
            double u=points[2]-points[12],v=points[3]-points[13];
            Require(Math.Sqrt(u*u+v*v)/side<=.08+1e-8,"arrow canvas width");
        }
        if (output!=null)
        {
            if (variant==4 && width==20) File.WriteAllText(Path.Combine(output,name+".svg"),svg);
            var folder=Directory.CreateDirectory(Path.Combine(output,"matrix",$"v{variant}",FormattableString.Invariant($"{width}m")));
            File.WriteAllText(Path.Combine(folder.FullName,name+".svg"),svg);
        }
        combinations++;
    }
    await CheckRoad("OneWay","+",car,car,car,car);
    await CheckRoad("Reverse","-",reverse,reverse,reverse,reverse);
    await CheckRoad("TwoWay","-+",reverse,reverse,car,car);
    await CheckRoad("Asymmetric","-+",reverse,car,car,car);
    await CheckRoad("PublicCycle","-+",LaneFlags.Pedestrian,reverse|LaneFlags.BicyclesOnly,reverse,car,car|LaneFlags.PublicOnly,LaneFlags.Pedestrian);
    await CheckRoad("Tram","-+",LaneFlags.Pedestrian,reverse|LaneFlags.Track,car|LaneFlags.Track,LaneFlags.Pedestrian);
    await CheckRoad("Rail","",LaneFlags.Pedestrian,LaneFlags.Track,LaneFlags.Track,LaneFlags.Pedestrian);
    await CheckRoad("Shared","+-",LaneFlags.Pedestrian,car|LaneFlags.Twoway,LaneFlags.Pedestrian);
    await CheckRoad("Pedestrian","",LaneFlags.Pedestrian);
    await CheckRoad("TwoLane","-+",reverse,car);
    await CheckRoad("ThreeLane","-+",reverse,car,car);
    await CheckRoad("FiveLane","-+",reverse,reverse,car,car,car);
    await CheckRoad("SixLane","-+",reverse,reverse,reverse,car,car,car);
    await CheckRoad("Parking","-+",LaneFlags.Parking,reverse,car,LaneFlags.Parking);
    double unit=width/8;
    var leftLane=new Lane(-2*unit,2*unit,reverse);
    var rightLane=new Lane(2*unit,2*unit,car);
    var outer=new[]{new Footprint(3.5*unit,unit),new Footprint(-3.5*unit,unit)};
    var gap=new Footprint(0,2*unit,0x829086);
    var mixedUnknown=Layout(width,new[]{rightLane,leftLane},outer.Append(gap).Append(gap));
    Require(mixedUnknown.Select(s=>s.Width).SequenceEqual(new[]{unit,2*unit,2*unit,2*unit,unit}) &&
        mixedUnknown[2].Surface==0x829086 && mixedUnknown.All(s=>!s.MarkBefore) &&
        mixedUnknown.Count(s=>s.Kind==Use.Surface && !s.Track && s.Direction==Flow.None)==3,"unknown boundaries");
    await CheckSvg("UnknownMedian","-+",mixedUnknown);
    var allUnknown=Layout(width,Array.Empty<Lane>(),new[]{new Footprint(0,width)});
    Require(allUnknown.Single().Kind==Use.Surface,"unknown surface without lanes");
    await CheckSvg("UnknownOnly","",allUnknown);
    var overlay=Layout(width,new[]{leftLane,rightLane,new Lane(-2*unit,width,0),new Lane(0,width,0)});
    Require(overlay[1].Width==2*unit && overlay[3].Width==2*unit,"unknown overlay moved traffic");
    await CheckSvg("UnknownOverlay","-+",overlay);
    var asymmetric=Layout(width,new[]{new Lane(unit,6*unit,car)},new[]{new Footprint(-3*unit,2*unit)});
    Require(asymmetric[0].Width==2*unit && asymmetric[1].Width==6*unit,"unknown side");
    await CheckSvg("UnknownSide","+",asymmetric);
    var native=Layout(width,new[]{new Lane(0,width,car|LaneFlags.Track)},new[]{new Footprint(0,width)});
    Require(native.Single().Track,"known traffic within unknown section");
    await CheckSvg("UnknownWithTram","+",native);
}
var merged=Layout(16,new[]{new Lane(-3,4,car),new Lane(-3,3,LaneFlags.Track|LaneFlags.Invert),new Lane(4,4,reverse)});
Require(merged.Length==5 && merged[1].Track && merged[1].Direction==Flow.Forward &&
    merged[2].Width==3 && !merged[3].MarkBefore,"co-located rail, median, asymmetric shoulders");
Require(Layout(4,new[]{new Lane(0,4,car),new Lane(0,4,reverse)}).Single().Direction==Flow.Both,
    "opposing traffic on one physical lane");
Console.WriteLine($"Passed {combinations} template/width/layout combinations including unknown sections, arrow geometry and shared track tests.");
await BaseGameRoadCheck.Run(output);
