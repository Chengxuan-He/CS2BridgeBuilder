using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Game.Net;
using static BridgeBuilder.Bridges.RoadIconFactory;

namespace BridgeBuilder.Bridges;

// No prototype conversion is cached or published. The registry contains measurements
// and source identities only. A new or changed source must be reviewed before use.
internal static partial class BridgeSvgFactory
{
    internal static async Task<string> GenerateAsync(string style, string sourceIcon, byte[] original,
        Strip[] upper, Strip[]? lower = null, DeckArrangement? arrangement = null,
        UtilityTypes utilities = UtilityTypes.None, string? contentRoot = null, bool auxiliaryOpposite = false,
        Func<string,string,byte[]>? readAsset = null)
    {
        if ((lower != null) != arrangement.HasValue || (auxiliaryOpposite && lower == null))
            throw new NotSupportedException($"Invalid auxiliary selection for {style} / {sourceIcon}.");
        using var scope = GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        using var hash = SHA256.Create();
        string digest = BitConverter.ToString(hash.ComputeHash(original)).Replace("-", "");
        var artworkHash=BridgeIconProfiles.ArtworkHash(style);
        if(digest==artworkHash && !BridgeIconProfiles.RecordedArtwork(style,sourceIcon))
            throw new NotSupportedException(style+" catalogue artwork requires its recorded variant identity.");
        HardcodedNumbers profile;
        try { profile = BridgeIconProfiles.Load(style, digest); }
        catch (NotSupportedException e) { throw new NotSupportedException(sourceIcon + ": " + e.Message,e); }
        if (profile.I32[1] != (lower == null ? 1 : 2))
            throw new NotSupportedException($"Deck selection does not match {style} / {sourceIcon}.");
        if (auxiliaryOpposite)
        {
            if (arrangement!.Value.SecondNetAbove) upper = ReverseAuxiliary(upper);
            else lower = ReverseAuxiliary(lower!);
        }
        // Load only after the selected source and deck mode have been verified.
        // AssetDatabase access must remain on the caller's thread.
        if (artworkHash!=null && digest!=artworkHash)
            original=CatalogueArtwork(style);
        else if (BridgeIconProfiles.Representative(style,digest) is { } template)
            original = ReadRepresentative(style, template, contentRoot, readAsset);
        var structure = new StructureFactory(style, profile, upper, lower, arrangement, utilities);
        var rails=structure.Rails(original);
        var frame=Task.Run(()=>structure.Build(original));
        var roads=Task.Run(()=>structure.PaintRoads(rails));
        await Task.WhenAll(frame, roads).ConfigureAwait(false);
        try { return structure.Merge(await frame.ConfigureAwait(false), structure.FinishRoads(await roads.ConfigureAwait(false))); }
        catch (InvalidDataException ex) { throw new InvalidDataException(style + " / " + sourceIcon + ": " + ex.Message, ex); }
    }

    // A native inverted auxiliary runs the entire cross section from the other
    // endpoint. Handedness has already been applied to each road separately.
    internal static Strip[] ReverseAuxiliary(Strip[] strips)
    {
        var reversed = new Strip[strips.Length];
        for (int i = 0; i < strips.Length; i++)
        {
            var lane = strips[i];
            var flow = lane.Direction switch
            {
                Flow.Forward => Flow.Reverse,
                Flow.Reverse => Flow.Forward,
                _ => lane.Direction
            };
            bool mark = i + 1 < strips.Length && strips[i + 1].MarkBefore;
            reversed[strips.Length - 1 - i] = new Strip(lane.Width, lane.Surface, mark,
                flow, lane.Kind, lane.Track, lane.Tracks);
        }
        return reversed;
    }

    // Permanent generation must complete synchronously. Capture the road on
    // the owning thread. Both workers use managed snapshots and the merge
    // explicitly continues without posting back to the Unity context.
    internal static string PermanentDataUri(string style, string? sourceIcon,
        Func<string, string, byte[]> readSource, Func<string, byte[], Task<string>> generate)
    {
        if (string.IsNullOrWhiteSpace(sourceIcon))
            throw new InvalidDataException($"No prototype icon for {style}.");
        if (BridgeIconProfiles.ArtworkHash(style)!=null && !BridgeIconProfiles.RecordedArtwork(style,sourceIcon))
            throw new InvalidDataException("Unexpected "+style+" variant identity.");
        var bytes = readSource(style, sourceIcon!);
        var svg = generate(sourceIcon!, bytes).GetAwaiter().GetResult();
        return "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
    }

    internal static byte[] CatalogueArtwork(string style)
    {
        using var stream=typeof(BridgeSvgFactory).Assembly.GetManifestResourceStream("BridgeBuilder."+style+".svg")
            ?? throw new InvalidDataException(style+" catalogue artwork unavailable.");
        using var buffer=new MemoryStream();
        stream.CopyTo(buffer);
        var artwork=buffer.ToArray();
        using var sha=SHA256.Create();
        if(BitConverter.ToString(sha.ComputeHash(artwork)).Replace("-","")!=BridgeIconProfiles.ArtworkHash(style))
            throw new InvalidDataException(style+" catalogue artwork does not match its bindings.");
        return artwork;
    }

    internal static byte[] ReadRepresentative(string style,(string Location,string Hash) template,
        string? root,Func<string,string,byte[]>? readAsset)
    {
        var (name,expected)=template;
        using var sha=SHA256.Create();
        bool Verified(byte[] data) => BitConverter.ToString(sha.ComputeHash(data)).Replace("-","")==expected;
        if (name.StartsWith("assetdb://global/",StringComparison.Ordinal))
        {
            if (readAsset!=null)
            {
                var bytes=readAsset(style,name);
                if (Verified(bytes)) return bytes;
            }
        }
        else if (!string.IsNullOrEmpty(root) && name==Path.GetFileName(name))
        {
            foreach (string pack in new[]{"Game","BridgesAndPorts"})
            {
                string path=Path.Combine(root,pack,"UI","Media","Game","Icons",name);
                if (!File.Exists(path)) continue;
                byte[] bytes=File.ReadAllBytes(path);
                if (Verified(bytes)) return bytes;
            }
        }
        throw new InvalidDataException($"Verified {style} icon template unavailable: {name}");
    }

    private static string Number(double n) => n.ToString("0.#########", CultureInfo.InvariantCulture);

    // Only the main network controls the illustrated span. Each surface keeps
    // its own native strip fractions, centerline, insertion order and windows.
    private sealed class Deck
    {
        internal readonly int After;
        internal readonly double[] Corners;
        internal readonly double[] Original;
        internal readonly double Width, SourceWidth;
        internal double IconWidth { get; private set; }
        private double dx, dy, endDx, endDy;
        private readonly Strip[] strips;
        private readonly double[][] windows;
        private readonly int index;

        internal Deck(int index, Strip[] strips, double sourceWidth, double[] corners,
            double[][] windows, int after)
        {
            this.index = index;
            this.strips = strips;
            this.windows = windows;
            Width = strips.Sum(s => s.Width);
            IconWidth = SourceWidth = sourceWidth;
            After = after;
            Original = corners;
            Corners = new double[12];
        }

        internal void Prepare(Deck? main,double iconWidth)
        {
            IconWidth=iconWidth;
            double sourceWidth=SourceWidth;
            var corners = Original;
            // Authored transverse span, averaged across both ends. Keep the
            // original residual at either end and displace by opposite amounts.
            if (main == null)
            {
                double change = (IconWidth - sourceWidth) / (4 * sourceWidth);
                dx = endDx = (corners[0] + corners[2] - corners[4] - corners[6]) * change;
                dy = endDy = (corners[1] + corners[3] - corners[5] - corners[7]) * change;
            }
            else
            {
                // Positive coefficients follow A (near). Match both projected
                // A-B vectors independently, keeping this surface's midpoints.
                var m = main.Corners;
                dx = (m[0]-m[9] - (corners[0]-corners[6])) / 2;
                dy = (m[1]-m[10] - (corners[1]-corners[7])) / 2;
                endDx = (m[3]-m[6] - (corners[2]-corners[4])) / 2;
                endDy = (m[4]-m[7] - (corners[3]-corners[5])) / 2;
            }
            var data = new double[24];
            for (int i=0; i<4; i++)
            {
                int k = i<2 ? 1 : -1;
                data[3*i] = corners[2*i];
                data[3*i+1] = corners[2*i+1];
                data[3*i+2] = k * sourceWidth/2;
                bool end = i == 1 || i == 2;
                data[12+3*i] = k * (end ? endDx : dx);
                data[13+3*i] = k * (end ? endDy : dy);
                data[14+3*i] = k * (IconWidth-sourceWidth)/2;
            }
            ProjectedIcon.Displace(data, 0, 12, 1, Corners);
        }

        internal (double X, double Y) Shift(double x, double y, double k)
        {
            if ((dx == endDx && dy == endDy) || k == 0) return (dx*k,dy*k);
            // Locate the station along the authored strip for this attachment.
            var p = Original;
            double r = (1-Math.Max(-1,Math.Min(1,k)))/2;
            double ax = p[0]+r*(p[6]-p[0]), ay = p[1]+r*(p[7]-p[1]);
            double ux = p[2]+r*(p[4]-p[2])-ax, uy = p[3]+r*(p[5]-p[3])-ay;
            double t = Math.Max(0,Math.Min(1,((x-ax)*ux+(y-ay)*uy)/(ux*ux+uy*uy)));
            return (k*(dx+t*(endDx-dx)),k*(dy+t*(endDy-dy)));
        }

        // Signed edge coordinate in the source patch. Evaluate the width at
        // the local longitudinal station so both nonparallel edges remain bound.
        internal double Lateral(double x,double y)
        {
            var a = Original;
            double ux = a[2]-a[0], uy = a[3]-a[1];
            double vx = a[4]-a[6], vy = a[5]-a[7];
            double near = (x-a[0])*uy-(y-a[1])*ux;
            double far = (x-a[6])*vy-(y-a[7])*vx;
            return Math.Max(-1,Math.Min(1,(far+near)/(far-near)));
        }

        internal double DistanceSquared(double x,double y)
        {
            var p=Original;
            double ax=(p[0]+p[6])/2,ay=(p[1]+p[7])/2;
            double dx=(p[2]+p[4])/2-ax,dy=(p[3]+p[5])/2-ay;
            double t=Math.Max(0,Math.Min(1,((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)));
            return (x-ax-t*dx)*(x-ax-t*dx)+(y-ay-t*dy)*(y-ay-t*dy);
        }

        internal RoadPaint Paint(RailArt rails,double[]? limits,HardcodedNumbers? marks)
        {
            var corners=Corners;
            double usable=IconWidth;
            if(limits!=null)
            {
                corners=new double[12];
                for(int i=0;i<6;i++)
                {
                    int j=(i<3?9:6)+i%3;
                    double half=(Corners[i]-Corners[j])/2;
                    corners[i]=Corners[i]-half*(1-limits[0]);
                    corners[j]=Corners[j]+half*(1+limits[1]);
                }
                usable=IconWidth*(limits[0]-limits[1])/2;
            }
            var road = RoadIconFactory.Prepare(corners,Width,usable,strips,marks,railArt:rails);
            if (windows.Length == 0) return road;
            string id = "deck" + index.ToString(CultureInfo.InvariantCulture);
            var shape = new StringBuilder("<defs><clipPath id=\"").Append(id).Append("\">");
            foreach (var window in windows)
            {
                shape.Append("<polygon points=\"");
                for (int i=0;i<window.Length;i+=2)
                {
                    double x=window[i], y=window[i+1], k=Lateral(x,y);
                    var delta=Shift(x,y,k);
                    shape.Append(Number(x+delta.X)).Append(',').Append(Number(y+delta.Y)).Append(' ');
                }
                shape.Append("\"/>");
            }
            var prefix=shape.Append("</clipPath></defs><g clip-path=\"url(#").Append(id).Append(")\">").ToString();
            return (side,drawn)=>prefix+road(side,drawn)+"</g>";
        }
    }

    private sealed partial class StructureFactory
    {
        internal readonly Deck[] Decks;
        private readonly Deck[] surfaces;
        private readonly int[] levels;
        private readonly HashSet<int> omit = new();
        private readonly Dictionary<int, double> rigid = new();
        private readonly Dictionary<int, Matrix> pose = new();
        private readonly Dictionary<int, Deck> bindings = new();
        private readonly Dictionary<int,(int Near,int Far)>? affinePaths;
        private readonly int[][] vertexDecks;
        private readonly int[] paintOrder=Array.Empty<int>();
        private readonly double[][] lateral,exclusions;
        private double left,top,right,bottom,inset;

        internal StructureFactory(string style, HardcodedNumbers profile, Strip[] upper, Strip[]? lower, DeckArrangement? arrangement,
            UtilityTypes utilities=UtilityTypes.None)
        {
            var n = profile.I32;
            var f = profile.F64;
            int j=2, pos=3;
            double[] Read(int length)
            {
                var result = new double[length];
                Array.Copy(f,pos,result,0,length);
                pos+=length;
                return result;
            }
            double[][] Groups()
            {
                var groups = new double[n[j++]][];
                for(int k=0;k<groups.Length;k++) groups[k]=Read(n[j++]);
                return groups;
            }
            int mainLevel = arrangement?.SecondNetAbove == true ? 1 : 0;
            double widthMain = (mainLevel == 1 ? lower! : upper).Sum(s=>s.Width);
            double iconWidth = f[0]+f[1]*(widthMain-f[0])+(f[2]-f[1])*Math.Max(0,widthMain-13);
            if(profile.U32.Length!=0)
            {
                options=(Options)profile.U32[1];
                int extra=(int)profile.U32[0];
                spacing=f[extra++];
                inset=f[extra++];
                if((options&Options.RoadLimits)!=0)limits=new[]{f[extra++],f[extra++]};
                if((options&Options.CenterFrame)!=0)center=new[]{f[extra++],f[extra++],f[extra++],f[extra++]};
                if((options&Options.AlternateWidth)!=0)
                {
                    double reference=f[extra++];
                    iconWidth=Math.Max(iconWidth,reference+f[extra++]*(widthMain-reference));
                }
                if((options&Options.Program)!=0){program=f;programStart=extra;}
            }
            projection=BridgeIconProfiles.Projection(style);
            Deck? main = null;
            Decks = new Deck[n[0]];
            levels = new int[Decks.Length];
            for(int k=0;k<Decks.Length;k++)
            {
                double width=f[pos++];
                var corners=Read(8);
                int level=n[j++], after=n[j++];
                levels[k]=level;
                for(int count=n[j++];count>0;count--) omit.Add(n[j++]);
                var deck=Decks[k]=new Deck(k,level==0 ? upper : lower!,width,corners,Groups(),after);
                if (level == mainLevel) main=deck;
            }
            // A hidden lower main still controls the width. The visible upper
            // supplies the calibration when no lower surface exists in the art.
            if(projection!=null)
            {
                var template=projection;
                int count=template.I32[1], start=1+5*count+3*template.I32[0];
                iconWidth=IconWidthFloor.Apply(widthMain,iconWidth,template.F64[0],template.F64,start,3,start+3*count);
            }
            else if((options&Options.NoFloor)==0)
            {
                var reference=main??Decks[0];
                // A rotated swing span and its two approaches share one level.
                // Use the longest centerline for the common calibration.
                if(lower==null && Decks.Length>1)
                {
                    static double LengthSquared(Deck deck)
                    {
                        var p=deck.Original;
                        double x=p[2]+p[4]-p[0]-p[6],y=p[3]+p[5]-p[1]-p[7];
                        return x*x+y*y;
                    }
                    foreach(var deck in Decks)
                        if(LengthSquared(deck)>LengthSquared(reference)) reference=deck;
                }
                iconWidth=IconWidthFloor.Apply(widthMain,iconWidth,reference.SourceWidth,reference.Original);
            }
            if (lower == null || main == null)
                foreach (var deck in Decks) deck.Prepare(null,iconWidth);
            else
            {
                main.Prepare(null,iconWidth);
                foreach (var deck in Decks)
                    if (deck != main) deck.Prepare(main,iconWidth);
            }
            if(projection!=null)
            {
                projected=new ProjectedIcon.StructureFactory(projection,iconWidth);
                projectedPaths=new (string,double[][])[projection.U32.Length];
                projected.Deck().CopyTo(Decks[0].Corners,0);
            }
            foreach(int side in new[]{1,-1,0})
                for(int count=n[j++];count>0;count--) rigid.Add(n[j++],side);
            lateral=Groups();
            exclusions=Groups();
            foreach (var p in Groups())
                pose.Add((int)p[0],new Matrix(p[1],p[2],p[3],p[4],p[5],p[6]));
            for(int count=n[j++];count>0;count--)
                bindings.Add(n[j++],Decks[n[j++]]);
            vertexDecks=new int[n[j++]][];
            for(int k=0;k<vertexDecks.Length;k++)
            {
                int length=n[j++];
                vertexDecks[k]=new int[length];
                Array.Copy(n,j,vertexDecks[k],0,length);
                j+=length;
            }
            if(j<n.Length && n[j]<0)
            {
                affinePaths=new Dictionary<int,(int Near,int Far)>();
                for(int count=-n[j++];count>0;count--)affinePaths.Add(n[j++],(n[j++],n[j++]));
            }
            surfaces=Decks;
            if(j<n.Length)
            {
                var spans=Groups();
                if(spans.Length!=0)
                {
                    surfaces=new Deck[spans.Length];
                    levels=new int[spans.Length];
                    var parent=Decks[0];
                    for(int s=0;s<spans.Length;s++)
                    {
                        var row=spans[s];
                        var span=surfaces[s]=new Deck(s,upper,iconWidth,row,Array.Empty<double[]>(),(int)row[8]);
                        for(int i=0;i<4;i++)
                        {
                            double x=row[2*i],y=row[2*i+1];
                            var shift=parent.Shift(x,y,i<2?1:-1);
                            span.Corners[3*i]=x+shift.X;
                            span.Corners[3*i+1]=y+shift.Y;
                            span.Corners[3*i+2]=parent.Corners[3*i+2];
                        }
                    }
                }
                if(n[j]==0) j+=3; // Three empty service groups on non-quay profiles.
                else PlaceUtilities(utilities,n,ref j,f,ref pos);
                if(j<n.Length)
                {
                    paintOrder=new int[n[j++]];
                    Array.Copy(n,j,paintOrder,0,paintOrder.Length);
                    j+=paintOrder.Length;
                    if(j<n.Length)
                    {
                        int count=n[j++];
                        double sourceWidth=f[pos++];
                        depthError=f[pos++];
                        for(int k=0;k<count;k++)
                        {
                            int s=n[j++], fascia=n[j++];
                            var faces=SpanFaces(surfaces[s],sourceWidth,f,pos);
                            pos+=8;
                            depthFaces.Add(s,faces);
                            if(fascia>=0) fasciaFaces.Add(fascia,faces);
                        }
                    }
                }
            }
        }

        internal RoadPaint[] PaintRoads(RailArt rails)=>surfaces.Select(deck=>
            deck.Paint(rails,limits,(options&Options.NativeMarks)!=0?projection:null)).ToArray();

        internal string[] FinishRoads(RoadPaint[] plans)
        {
            foreach(var d in surfaces)
                for(int k=0;k<12;k+=3) Include(d.Corners[k],d.Corners[k+1]);
            if(center!=null)
            {
                double radius=Math.Max(Math.Max(center[0]-left,right-center[0]),Math.Max(center[1]-top,bottom-center[1]));
                left=center[0]-radius; right=center[0]+radius;
                top=center[1]-radius; bottom=center[1]+radius;
            }
            double side=Math.Max(right-left,bottom-top);
            var roads=new string[plans.Length];
            var drawn=new HashSet<int>?[2];
            // Claim each symbol once per level, on its last usable span.
            for(int i=plans.Length-1;i>=0;i--)
                roads[i]=plans[i](side,drawn[levels[i]]??=new HashSet<int>());
            return roads;
        }

        private void Include(double x,double y)
        {
            left=Math.Min(left,x-inset); right=Math.Max(right,x+inset);
            top=Math.Min(top,y-inset); bottom=Math.Max(bottom,y+inset);
        }

        private void PlaceUtilities(UtilityTypes utilities,int[] n,ref int j,double[] f,ref int pos)
        {
            var flags=new[]{UtilityTypes.WaterPipe,UtilityTypes.LowVoltageLine|UtilityTypes.HighVoltageLine,UtilityTypes.SewagePipe};
            int visible=flags.Count(flag=>(utilities&flag)!=0);
            // The wall extends past the pavement. Carry the measured midpoints
            // of its two vertical edges with their respective side of the deck.
            var deck=Decks[0];
            double dx=deck.Corners[3]-deck.Original[2],dy=deck.Corners[4]-deck.Original[3];
            double ax=f[pos++]+dx,ay=f[pos++]+dy,bx=f[pos++]-dx,by=f[pos++]-dy;
            double ux=bx-ax,uy=by-ay,pitch=f[pos++]/Math.Sqrt(ux*ux+uy*uy);
            double slot=-(visible-1)*.5;
            foreach(var flag in flags)
            {
                // Each anchor is the complete artwork's bounding center.
                // Translate the body, opening and rim together, skipping gaps.
                double x=f[pos++],y=f[pos++];
                bool show=(utilities&flag)!=0;
                var move=new Matrix(1,0,0,1,(ax+bx)*.5+slot*pitch*ux-x,(ay+by)*.5+slot*pitch*uy-y);
                for(int count=n[j++];count>0;count--)
                {
                    int id=n[j++];
                    if(show)pose.Add(id,move);
                    else omit.Add(id);
                }
                if(show)slot++;
            }
        }

        internal string Merge(string[] layers, string[] roads)
        {
            foreach(var d in surfaces)
            {
                if (d.After < -1 || d.After >= layers.Length)
                    throw new InvalidDataException("Road insertion outside structure layers.");
            }
            double side=Math.Max(right-left,bottom-top);
            var result=new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"256\" height=\"256\" viewBox=\"0 0 256 256\"><g transform=\"translate(128 128) scale(");
            result.Append(Number(256/side)).Append(center==null?") translate(":" ) translate(").Append(Number(-(left+right)/2))
                .Append(' ').Append(Number(-(top+bottom)/2)).Append(")\">");
            if(paintOrder.Length!=0&&paintOrder.Length!=layers.Length)
                throw new InvalidDataException("Source layer count differs from the verified paint order.");
            var scene = new DepthScene();
            for(int slot=-1;slot<layers.Length;slot++)
            {
                int i=slot<0||paintOrder.Length==0 ? slot : paintOrder[slot];
                var indices = Array.Empty<int>();
                for (int d=surfaces.Length-1; d>=0; d--)
                {
                    if (surfaces[d].After!=i) continue;
                    Array.Resize(ref indices, indices.Length+1);
                    indices[indices.Length-1]=d;
                }
                BindDepth(scene, i, i<0 ? "" : layers[i] ?? "", indices, roads);
            }
            return result.Append(scene.Compose()).Append("</g></svg>").ToString();
        }
    }
}
