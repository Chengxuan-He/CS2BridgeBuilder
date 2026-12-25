using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Game.Prefabs;
using TrackTypes = Game.Net.TrackTypes;

namespace BridgeBuilder.Bridges;

// Ordered in increasing Prefab X. A lane's direction is already resolved by native composition.
internal static class RoadIconFactory
{
    internal enum Flow { None, Forward, Reverse, Both }
    internal enum Use { Surface, Car, Transit, Cycle, Walk, Parking, Rail, Shoulder }
    internal readonly struct Lane
    {
        internal readonly double Center, Width;
        internal readonly LaneFlags Flags;
        internal readonly TrackTypes Tracks;
        internal Lane(double center, double width, LaneFlags flags, TrackTypes tracks = TrackTypes.None)
        { Center = center; Width = width; Flags = flags; Tracks = tracks; }
    }

    internal readonly struct Strip
    {
        internal readonly double Width;
        internal readonly uint Surface;
        internal readonly bool MarkBefore, Track;
        internal readonly Flow Direction;
        internal readonly Use Kind;
        internal readonly TrackTypes Tracks;
        internal Strip(double width, uint surface, bool markBefore, Flow direction = Flow.None,
            Use kind = Use.Surface, bool track = false, TrackTypes tracks = TrackTypes.None)
        {
            Width = width;
            Surface = surface;
            MarkBefore = markBefore;
            Direction = direction;
            Kind = kind;
            Track = track;
            Tracks = tracks;
        }
    }

    internal readonly struct Footprint
    {
        internal readonly double Left, Right;
        internal readonly uint Color;
        internal Footprint(double center, double width, uint color = 0x666363)
        { Left = center-width/2; Right = center+width/2; Color = color; }
    }

    internal static Strip[] Layout(double width, IEnumerable<Lane> lanes, IEnumerable<Footprint>? sections = null)
    {
        const LaneFlags exclude = LaneFlags.Master | LaneFlags.Virtual | LaneFlags.Utility |
            LaneFlags.CrossRoad | LaneFlags.Underground;
        const LaneFlags traffic = LaneFlags.Road | LaneFlags.BicyclesOnly | LaneFlags.Parking |
            LaneFlags.Track | LaneFlags.Pedestrian;
        var usable = lanes.Where(l => (l.Flags & exclude) == 0 && l.Width > 0).ToArray();
        // Unclassified layers supply pavement only. Never let them widen or split a known lane.
        var surfaces = (sections ?? Array.Empty<Footprint>()).Concat(usable
            .Where(l => (l.Flags & traffic) == 0).Select(l => new Footprint(l.Center,l.Width)))
            .OrderBy(s => s.Left).ToArray();
        var rows = usable.Where(l => (l.Flags & traffic) != 0)
            .GroupBy(l => l.Center).OrderBy(g => g.Key).Select(g =>
            {
                // A tram's inversion must not reverse the vehicle arrow on shared asphalt.
                var flags = g.Aggregate((LaneFlags)0, (v,l) => v | l.Flags);
                var directions = g.Where(l => (l.Flags & (LaneFlags.Road | LaneFlags.BicyclesOnly)) != 0)
                    .Select(l => l.Flags & (LaneFlags.Invert | LaneFlags.Twoway)).Distinct().ToArray();
                flags &= ~(LaneFlags.Invert | LaneFlags.Twoway);
                flags |= directions.Length > 1 ? LaneFlags.Twoway : directions.FirstOrDefault();
                var tracks = g.Aggregate(TrackTypes.None,(v,l)=>v|l.Tracks);
                return new Lane(g.Key, g.Max(l => l.Width), flags, tracks);
            }).ToArray();
        var strips = new List<Strip>();
        double edge = -width / 2;
        void FillGap(double end)
        {
            foreach (var surface in surfaces)
            {
                if (surface.Left >= end) break;
                double left = Math.Max(edge, surface.Left), right = Math.Min(end, surface.Right);
                if (right <= left) continue;
                if (left > edge) strips.Add(new Strip(left-edge,0x555457,false,kind:Use.Shoulder));
                strips.Add(new Strip(right-left,surface.Color,false));
                edge = right;
                if (edge >= end) break;
            }
            if (edge < end) strips.Add(new Strip(end-edge,0x555457,false,kind:Use.Shoulder));
            edge = end;
        }
        for (int i=0; i<rows.Length; i++)
        {
            var lane = rows[i];
            double left = Math.Max(edge, lane.Center - lane.Width/2);
            double right = Math.Min(width/2, lane.Center + lane.Width/2);
            if (i+1 < rows.Length)
            {
                // Adjacent lanes of unequal width need not meet halfway between centers.
                // Only divide the part where their authored footprints overlap.
                var next = rows[i+1];
                double nextLeft = next.Center-next.Width/2;
                if (right > nextLeft)
                    right = Math.Min(right,Math.Max(nextLeft,(lane.Center+next.Center)/2));
            }
            if (right <= left) continue;
            if (width/2-right < 1e-9) right = width/2;
            if (left > edge + 0.001) FillGap(left);
            else left = edge;
            var flags = lane.Flags;
            bool track = (flags & LaneFlags.Track) != 0;
            Use kind = (flags & LaneFlags.Parking) != 0 ? Use.Parking :
                (flags & LaneFlags.BicyclesOnly) != 0 ? Use.Cycle :
                (flags & LaneFlags.PublicOnly) != 0 && (flags & LaneFlags.Road) != 0 ? Use.Transit :
                (flags & LaneFlags.Road) != 0 ? Use.Car :
                track ? Use.Rail : (flags & LaneFlags.Pedestrian) != 0 ? Use.Walk : Use.Surface;
            uint color = kind switch {
                Use.Cycle => 0x287c74, Use.Transit => 0xa3473d, Use.Walk => 0xbeb9b1,
                Use.Rail => 0x3a3a3a, Use.Parking => 0x49596c, _ => 0x666363u };
            Flow direction = kind is not (Use.Car or Use.Transit or Use.Cycle) ? Flow.None :
                (flags & LaneFlags.Twoway) != 0 ? Flow.Both :
                (flags & LaneFlags.Invert) != 0 ? Flow.Reverse : Flow.Forward;
            bool mark = direction != Flow.None && strips.Count > 0 && strips[strips.Count-1].Direction != Flow.None;
            strips.Add(new Strip(right-left,color,mark,direction,kind,track,lane.Tracks));
            edge = right;
        }
        if (edge < width/2) FillGap(width/2);
        return strips.ToArray();
    }

    // Evaluate both endpoints of one lateral station together in packed U,V,depth order.
    private static void Boundary(double[] deck, double fraction, Span<double> result)
    {
        Span<double> b = stackalloc double[6];
        deck.AsSpan(9,3).CopyTo(b);
        deck.AsSpan(6,3).CopyTo(b.Slice(3));
        int i = 0;
        for (; i <= 6 - Vector<double>.Count; i += Vector<double>.Count)
        {
            var left = new Vector<double>(deck,i);
            var delta = new Vector<double>(b.Slice(i)) - left;
            MemoryMarshal.Cast<double,Vector<double>>(result.Slice(i))[0] =
                left + delta * new Vector<double>(fraction);
        }
        for (; i < 6; i++) result[i] = deck[i] + (b[i] - deck[i]) * fraction;
    }

    private static void Vertex(StringBuilder svg, double[] deck, double x, double t)
    {
        Span<double> ends = stackalloc double[6];
        Boundary(deck,x,ends);
        for (int j=0; j<2; j++)
            svg.Append((ends[j]+(ends[j+3]-ends[j])*t).ToString("0.#########",CultureInfo.InvariantCulture)).Append(' ');
    }

    // Native lift and truss SVGs use a 64-unit view. Other source canvases
    // scale the measured pitch, never the number of sleepers per segment.
    internal readonly struct RailArt
    {
        private readonly double pitch, extent;
        internal readonly bool SeparateRows, LightBed;
        internal RailArt(double extent,double spacing=2.7,bool separate=false,bool lightBed=false)
        {
            LightBed=lightBed;
            SeparateRows=separate;
            pitch=spacing;
            this.extent=extent;
        }

        internal double ReferenceLength(double[] deck)
        {
            double Length(int i,int j)
            {
                double x=deck[i]-deck[j],y=deck[i+1]-deck[j+1];
                return Math.Sqrt(x*x+y*y);
            }
            return (Length(0,3)+Length(9,6))*.5*(extent>0 ? 64/extent : 1);
        }

        internal int Stations(double length)=>Math.Max(1,(int)(length/(pitch>0?pitch:2.7)));
    }

    // The road worker prepares pavement, tracks and lane intervals while the
    // structure worker determines the final fitted square. Only the marking
    // dimensions need that square. Group ordinals are local to a single level.
    internal delegate string RoadPaint(double canvasSide, HashSet<int>? drawn = null);

    internal static RoadPaint Prepare(double[] deck, double width, double iconWidth, Strip[] strips,
        HardcodedNumbers? source = null, uint marking = 0xe7b657, RailArt railArt = default)
    {
        int pavement=source==null ? 0 : ProjectedIcon.Pavement(source);
        if (source != null && ProjectedIcon.FirstFront(source)>pavement+1) marking = source.U32[pavement+1];
        var surface = new StringBuilder();
        var paint = new StringBuilder();
        var dividers = new List<(int Offset,int Index,double X,double Limit,uint Color)>();
        var runs = new List<(double Center,double Span,Flow Direction)>();
        double length=railArt.ReferenceLength(deck);
        int lanes=0, groups=0;
        for(int i=0;i<strips.Length;i++)
        {
            var flow=strips[i].Direction;
            if(flow==Flow.None) continue;
            lanes++;
            if(i==0 || flow!=strips[i-1].Direction) groups++;
        }
        double dividerScale=1-.45*Math.Min(1,Math.Max(0,(lanes-4)/4.0));
        double crowd=Math.Min(1,Math.Max(0,(groups-4)/4.0));
        double headFraction=.46-.15*crowd;
        void Begin(StringBuilder layer,uint color) => layer.Append("<path fill=\"#")
            .Append(color.ToString("x6",CultureInfo.InvariantCulture)).Append("\" d=\"M");
        void Band(StringBuilder layer, double a, double b, uint color, double start=0, double end=1)
        {
            Begin(layer,color);
            Vertex(layer,deck,a,start);
            layer.Append('L');
            Vertex(layer,deck,a,end);
            Vertex(layer,deck,b,end);
            Vertex(layer,deck,b,start);
            layer.Append("Z\"/>");
        }
        static double Distance(double x,double y)=>Math.Sqrt(x*x+y*y);
        double Cross(double t) => Distance(
            (1-t)*(deck[9]-deck[0])+t*(deck[6]-deck[3]),
            (1-t)*(deck[10]-deck[1])+t*(deck[7]-deck[4]));
        double Along(double x) => Distance(
            (1-x)*(deck[3]-deck[0])+x*(deck[6]-deck[9]),
            (1-x)*(deck[4]-deck[1])+x*(deck[7]-deck[10]));
        void Arrow(StringBuilder symbols,double side,double center,double span,double halfLength,double station,int sign)
        {
            double shoulder=halfLength*(.017/.078);
            double half=Math.Min(span*headFraction,.04*side/Cross(station+sign*shoulder));
            Begin(symbols,0xfff8df);
            Vertex(symbols,deck,center,station+sign*halfLength);
            symbols.Append('L');
            Vertex(symbols,deck,center+half,station+sign*shoulder);
            Vertex(symbols,deck,center+half*0.39,station+sign*shoulder);
            Vertex(symbols,deck,center+half*0.39,station-sign*halfLength);
            Vertex(symbols,deck,center-half*0.39,station-sign*halfLength);
            Vertex(symbols,deck,center-half*0.39,station+sign*shoulder);
            Vertex(symbols,deck,center-half,station+sign*shoulder);
            symbols.Append("Z\"/>");
        }

        // Preserve the original hand-drawn stripe endpoints only for an identical
        // unannotated reference road. Resolved lane features always replace the paint.
        bool original = source != null && iconWidth == source.F64[0] && strips.Length == ProjectedIcon.FirstFront(source)-pavement &&
            strips.All(x => x.Kind == Use.Surface && x.Direction == Flow.None && !x.Track &&
                x.Surface == source.U32[pavement] && x.Width == strips[0].Width) &&
            strips.Skip(1).All(x => x.MarkBefore);
        bool Dedicated(int i) => i>=0 && i<strips.Length && strips[i].Track && strips[i].Kind==Use.Rail;
        uint Bed(int i) => railArt.LightBed && Dedicated(i) ? 0xb3c2b1u : strips[i].Surface;
        int stations=0, sharedEnd=-1;
        double offset = 0, start = 0, groupStart = 0;
        for (int i=0; i<strips.Length; i++)
        {
            var strip = strips[i];
            double a = offset/width;
            offset += strip.Width;
            double b = i == strips.Length-1 ? 1 : offset/width;
            if (i == strips.Length-1 || Bed(i+1) != Bed(i))
            {
                Band(surface,start,b,Bed(i));
                start=b;
            }
            if (i>0 && strip.MarkBefore)
            {
                double limit=.12*Math.Min(strip.Width,strips[i-1].Width)/width;
                bool same = strip.Direction != Flow.None && strip.Direction == strips[i-1].Direction;
                dividers.Add((paint.Length,i,a,limit,same ? 0xe5ded0u : marking));
            }
            if (strip.Track)
            {
                var mid=(a+b)/2;
                var span=b-a;
                bool dedicated=Dedicated(i);
                bool pair=dedicated && (Dedicated(i-1)||Dedicated(i+1));
                bool compact=i==sharedEnd;
                if(dedicated&&!compact)
                {
                    if(stations==0) stations=railArt.Stations(length);
                    compact=!railArt.SeparateRows && Dedicated(i+1) &&
                        (strip.Tracks & strips[i+1].Tracks & (TrackTypes.Tram|TrackTypes.Subway))!=0;
                    if(compact) sharedEnd=i+1;
                    double far=compact?Math.Min(1,b+strips[i+1].Width/width):b;
                    double inset=(far-a)*(pair&&!compact ? .065 : .095);
                    for(int j=0;j<stations;j++)
                        Band(paint,a+inset,far-inset,0xa1886c,(j+.275)/stations,(j+.725)/stations);
                }
                double gauge=span*(compact ? .48 : pair ? .36 : .44);
                double edge=span*(compact ? .11 : pair ? .07 : .06);
                Band(paint,mid-gauge/2-edge,mid-gauge/2+edge,0xdcdcdc);
                Band(paint,mid+gauge/2-edge,mid+gauge/2+edge,0xdcdcdc);
            }
            // Only the arrow spans the entire run. Paint and rails stay lane-local.
            if (strip.Direction==Flow.None) continue;
            if (i==0 || strips[i-1].Direction!=strip.Direction) groupStart=a;
            if (i+1<strips.Length && strips[i+1].Direction==strip.Direction) continue;
            runs.Add(((groupStart+b)/2,b-groupStart,strip.Direction));
        }

        // Preserve track/divider order, including shared tram lanes.
        var tracks=paint.ToString();
        return (side,drawn) =>
        {
            var result=new StringBuilder(surface.ToString());
            int offsetInPaint=0;
            double maxHalf=.005*side/Math.Max(Cross(0),Cross(1));
            foreach(var line in dividers)
            {
                result.Append(tracks,offsetInPaint,line.Offset-offsetInPaint);
                offsetInPaint=line.Offset;
                if (original && source!=null)
                {
                    // Retain the authored centerline at both ends of the stripe.
                    var p=source.F64;
                    int j=1+3*source.I32[1]+2*(source.I32[0]+4*line.Index);
                    double wide=Math.Max(Distance(p[j]-p[j+6],p[j+1]-p[j+7]),
                        Distance(p[j+2]-p[j+4],p[j+3]-p[j+5]));
                    double blend=.5*(1-Math.Min(1,.01*side/wide));
                    Begin(result,marking);
                    for(int k=0;k<8;k++)
                    {
                        double v=p[j+k], opposite=p[j+6-2*(k/2)+k%2];
                        result.Append((v+(opposite-v)*blend).ToString("0.#########",CultureInfo.InvariantCulture)).Append(' ');
                    }
                    result.Append("Z\"/>");
                }
                else
                {
                    double r=Math.Min(maxHalf,line.Limit)*dividerScale;
                    Band(result,line.X-r,line.X+r,line.Color);
                }
            }
            result.Append(tracks,offsetInPaint,tracks.Length-offsetInPaint);
            for(int i=0;i<runs.Count;i++)
            {
                if(drawn!=null && drawn.Contains(i))continue;
                var (x,span,flow)=runs[i];
                double h=.05*side/Along(x), station=Math.Min(.912,.99-h);
                if(flow==Flow.Both && 4*h>.96)
                {
                    double a=x-span/4,b=x+span/4;
                    double ha=.05*side/Along(a),hb=.05*side/Along(b);
                    if(Math.Max(ha,hb)>.49)continue;
                    Arrow(result,side,a,span/2,ha,Math.Min(.912,.99-ha),1);
                    Arrow(result,side,b,span/2,hb,Math.Min(.912,.99-hb),-1);
                }
                else
                {
                    if(h>.49)continue;
                    if(flow is Flow.Forward or Flow.Both)Arrow(result,side,x,span,h,station,1);
                    if(flow==Flow.Both)station=Math.Min(.47,station-2*h-.02);
                    if(flow is Flow.Reverse or Flow.Both)Arrow(result,side,x,span,h,station,-1);
                }
                drawn?.Add(i);
            }
            return result.ToString();
        };
    }
}
