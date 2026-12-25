using System.Text.Json;
using System.Xml.Linq;
using BridgeBuilder.Runtime;
using static BridgeBuilder.Bridges.RoadIconFactory;
using UtilityTypes = Game.Net.UtilityTypes;

namespace BridgeBuilder.Bridges;

// Test-only inspection of source ordinals using the production shape decoder.
internal static partial class BridgeSvgFactory
{
    // A read-only simulation of the native global database, populated from
    // real ZIP entries and their adjacent .cid members before any renders.
    internal static readonly Dictionary<string,byte[]> NativeIcons = new();
    internal static byte[] ReadNativeIcon(string style,string uri) =>
        NativeIcons.TryGetValue(uri,out var bytes)?bytes:throw new FileNotFoundException(style+" / "+uri);
    internal static UtilityTypes Utilities(int mask)=>
        ((mask&1)!=0?UtilityTypes.WaterPipe:0) |
        ((mask&2)!=0?UtilityTypes.LowVoltageLine:0) |
        ((mask&4)!=0?UtilityTypes.SewagePipe:0);

    internal static int CheckUtilities(string style,string hash,byte[] bytes,Strip[] strips,JsonElement groups)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var profile=BridgeIconProfiles.Load(style,hash);
        string[] Build(UtilityTypes flags)=>new StructureFactory(style,profile,strips,null,null,flags).Build(bytes);
        var all=Build(Utilities(7));
        var flags=new int[all.Length];
        for(int i=0;i<3;i++)
            foreach(var index in groups[i].EnumerateArray())flags[index.GetInt32()]|=1<<i;
        for(int mask=0;mask<8;mask++)
        {
            var layers=Build(Utilities(mask));
            for(int i=0;i<layers.Length;i++)
            {
                if(flags[i]!=0&&string.IsNullOrEmpty(all[i]))throw new Exception("Missing utility drawable "+i);
                if(flags[i]==0 ? layers[i]!=all[i] : !string.IsNullOrEmpty(layers[i])!=((mask&flags[i])!=0))
                    throw new Exception("Utility mask "+mask+" changed drawable "+i);
            }
        }
        if(!Build(UtilityTypes.HighVoltageLine).SequenceEqual(Build(UtilityTypes.LowVoltageLine)) ||
           !Build(Utilities(7)|UtilityTypes.HighVoltageLine).SequenceEqual(all) ||
           !Build(UtilityTypes.StormwaterPipe|UtilityTypes.Catenary).SequenceEqual(Build(UtilityTypes.None)))
            throw new Exception("Unrelated utility types changed quay indicators");
        return 8;
    }
    internal static int CheckVertical(string style,string hash,byte[] bytes,bool dual)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var profile=BridgeIconProfiles.Load(style,hash);
        var skewed=new Dictionary<int,double>();
        int edges=0;
        foreach(double width in WidthMatrix.Append(profile.F64[0]).Distinct())
        {
            var road=new[]{new Strip(width,0x333333,false)};
            var frame=new StructureFactory(style,profile,road,dual?road:null,dual?DeckArrangement.For(-10):null,Utilities(7));
            var (shapes,packed)=frame.PrepareVectors(bytes);
            if(!packed.All(double.IsFinite)) throw new Exception("Nonfinite source point or displacement");
            int start=packed.Length/2;
            for(int i=0;i<shapes.Length;i++)
            {
                var source=shapes[i];
                if(source==null)continue;
                foreach(var (a,b) in source.VerticalEdges())
                {
                    edges++;
                    double drift=Math.Abs(packed[start+3*a]-packed[start+3*b]);
                    if(drift>1e-6)skewed[i]=Math.Max(drift,skewed.GetValueOrDefault(i));
                }
                start+=3*source.Points.Count;
            }
        }
        if(skewed.Count>0)throw new InvalidDataException("Vertical "+style+": "+string.Join(" ",skewed.Select(pair=>$"{pair.Key}={pair.Value:G6}")));
        return edges;
    }
    // A rectangular patch makes the longitudinal coordinates directly observable.
    internal static void CheckDividers()
    {
        double[] patch={0,0,0,0,100,0,12,100,0,12,0,0};
        foreach(var direction in new[]{Flow.Forward,Flow.Reverse,Flow.Both})
        {
            var strips=new[]{
                new Strip(4,0x333333,false,direction),
                new Strip(4,0x333333,true,direction),
                new Strip(4,0x333333,true,direction==Flow.Forward?Flow.Reverse:Flow.Forward)};
            var svg=RoadIconFactory.Prepare(patch,12,12,strips,marking:0x123456)(100);
            var paths=XElement.Parse("<svg>"+svg+"</svg>").Elements("path").ToArray();
            foreach(string color in new[]{"#e5ded0","#123456"})
            {
                var band=paths.Single(p=>(string?)p.Attribute("fill")==color);
                var points=band.Attribute("d")!.Value.Trim('M','Z').Replace('L',' ')
                    .Split(' ',StringSplitOptions.RemoveEmptyEntries);
                if(points.Length!=8||points[1]!="0"||points[3]!="100"||points[5]!="100"||points[7]!="0")
                    throw new Exception("Lane divider does not cover the complete span");
            }
        }
    }

    internal static void CheckTrackArtwork(Dictionary<string,Strip[]> layouts)
    {
        foreach(var (name,strips) in layouts)
        {
            double width=strips.Sum(strip=>strip.Width);
            int tracks=name=="single"?1:2;
            bool shared=name=="shared";
            bool paired=name=="subway"||name=="tram";
            if(strips.Length!=tracks||strips.Any(s=>!s.Track)||
                shared&&(strips[0].Direction!=Flow.Reverse||strips[1].Direction!=Flow.Forward))
                throw new Exception("Shared pavement changed the native lane order");
            foreach(double length in new[]{12d,25d,50d})
            {
                double[] deck={0,0,0,0,length,0,width,length,0,width,0,0};
                var svg=RoadIconFactory.Prepare(deck,width,width,strips)(64);
                var paths=XElement.Parse("<svg>"+svg+"</svg>").Elements("path").ToArray();
                double[][] Bands(string color)=>paths.Where(p=>(string?)p.Attribute("fill")==color)
                    .Select(p=>Numbers((string)p.Attribute("d")!)).ToArray();
                var ties=Bands("#a1886c");
                var rails=Bands("#dcdcdc");
                int stations=(int)(length/2.7);
                if(rails.Length!=tracks*2||ties.Length!=(shared?0:paired?stations:tracks*stations))
                    throw new Exception("Rail or sleeper count differs from the measured pitch");
                double lane=width/tracks;
                for(int i=0;i<tracks;i++)
                {
                    double Center(int j)=>(rails[j][0]+rails[j][4])/2;
                    Close(Center(2*i+1)-Center(2*i),lane*(paired ? .48 : tracks==1||shared ? .44 : .36),"Rail gauge");
                    Close((Center(2*i)+Center(2*i+1))/2,(i+.5)*lane,"Track center");
                }
                foreach(var tie in ties)
                {
                    Close(tie[3]-tie[1],.45*length/stations,"Sleeper length");
                    Close(tie[4]-tie[0],paired||tracks==1 ? .81*width : .87*lane,"Sleeper reach");
                }
            }
        }
    }

    internal static async Task<int> CheckDoubleDeck(string style,string source,string hash,
        byte[] bytes,Strip[] narrow,Strip[] wide,bool hidden,string content)
    {
        static void Equal(double a,double b)
        {
            if (!(Math.Abs(a-b)<1e-9)) throw new Exception($"Deck fit: {a} differs from {b}");
        }
        int cases=0;
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var profile=BridgeIconProfiles.Load(style,hash);
        foreach(var arrangement in new[]{DeckArrangement.For(-10),DeckArrangement.For(10)})
        foreach(var main in new[]{narrow,wide})
        {
            string? baseline=null;
            double mainWidth=main.Sum(s=>s.Width);
            double target=profile.F64[0]+profile.F64[1]*(Math.Min(13,mainWidth)-profile.F64[0])
                +profile.F64[2]*Math.Max(0,mainWidth-13);
            foreach(double width in new[]{mainWidth/4,mainWidth,mainWidth*2})
            {
                var secondary=new[]{new Strip(width/4,0x819085,false),new Strip(3*width/4,0x333333,true,Flow.Reverse)};
                var upper=arrangement.SecondNetAbove?secondary:main;
                var lower=arrangement.SecondNetAbove?main:secondary;
                var frame=new StructureFactory(style,profile,upper,lower,arrangement);
                var decks=frame.Decks;
                if(decks.Length!=(hidden?1:2)) throw new Exception("Unexpected surface count");
                foreach(var d in decks)
                {
                    Equal(d.IconWidth,ExpectedWidth(style,frame,mainWidth,target,arrangement.SecondNetAbove));
                    if(BridgeIconProfiles.Projection(style) is { } template)
                    {
                        var surface=new ProjectedIcon.StructureFactory(template,d.IconWidth).Deck();
                        for(int i=0;i<surface.Length;i++)Equal(d.Corners[i],surface[i]);
                        continue;
                    }
                    for(int j=0;j<2;j++)
                    for(int axis=0;axis<2;axis++)
                    {
                        int a=3*j+axis,b=3*(3-j)+axis;
                        var other=decks[0].Corners;
                        Equal(d.Corners[a]-d.Corners[b],other[a]-other[b]);
                        Equal(d.Corners[a]+d.Corners[b],d.Original[2*j+axis]+d.Original[2*(3-j)+axis]);
                    }
                    foreach(double k in new[]{-1d,1d})
                    foreach(double t in new[]{0d,.5,1d})
                    {
                        int a=k>0?0:3,b=k>0?1:2;
                        double Ref(int axis)=>d.Original[2*a+axis]*(1-t)+d.Original[2*b+axis]*t;
                        var delta=d.Shift(Ref(0),Ref(1),k);
                        for(int axis=0;axis<2;axis++)
                            Equal(Ref(axis)+(axis==0?delta.X:delta.Y),
                                d.Corners[3*a+axis]*(1-t)+d.Corners[3*b+axis]*t);
                    }
                }
                string svg=await GenerateAsync(style,source,bytes,upper,lower,arrangement,contentRoot:content,readAsset:ReadNativeIcon);
                if(baseline!=null && svg!=baseline) throw new Exception("Changing only secondary scale moved the icon");
                baseline=svg;
                cases++;
            }
        }
        return cases;
    }

    internal static async Task CheckGOViaduct(string hash,byte[] native,byte[] artwork)
    {
        using var scope=GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        var profile=BridgeIconProfiles.Load("GOViaduct",hash);
        string recorded=NativeIcons.First(pair=>pair.Value.SequenceEqual(native)).Key;
        var generator=File.ReadAllText("src/BridgeBuilder/Bridges/Types/GOViaduct/GOViaductBridgeGenerator.cs");
        RequireGeometry(generator.Contains("const string Icon = \""+recorded+"\";"),
            "The selected GO variant cannot reach the catalogue artwork binding");
        try
        {
            PermanentDataUri("GOViaduct", null, (_,_)=>throw new Exception("Read without an identity"),
                (_,_)=>throw new Exception("Missing GO identity reached generation"));
            throw new Exception("Missing GO identity accepted");
        }
        catch(InvalidDataException) { }
        RequireGeometry(artwork.SequenceEqual(File.ReadAllBytes("assets/BridgeGOViaduct.svg")),
            "Embedded GO structure differs from the catalogue SVG");
        var original=XDocument.Load(new MemoryStream(artwork)).Descendants()
            .Where(e=>e.Name.LocalName=="path").ToArray();
        RequireGeometry(original.Length==38,"GO catalogue path mapping changed");
        string[]? previous=null;
        foreach(double width in new[]{4d,13d,33d,64d})
        {
            var strips=new[]{new Strip(width/2,0x333333,false,Flow.Forward,Use.Car),
                new Strip(width/2,0x333333,true,Flow.Reverse,Use.Car)};
            var frame=new StructureFactory("GOViaduct",profile,strips,null,null);
            var deck=frame.Decks.Single();
            var p=deck.Corners;
            if(!(Math.Abs((p[4]-p[1])/(p[3]-p[0])-29122d/44767)<1e-12 &&
                Math.Abs((p[7]-p[10])/(p[6]-p[9])-27949d/44469)<1e-12))
                throw new Exception("GO longitudinal projection differs from the reference slopes");
            var layers=frame.Build(artwork);
            RequireGeometry(layers.Length==original.Length,"GO structure path count");
            for(int i=0;i<layers.Length;i++)
            {
                if(i is 16 or 17 or 18)
                {
                    RequireGeometry(string.IsNullOrEmpty(layers[i]),"GO catalogue road leaked into output");
                    continue;
                }
                var actual=XElement.Parse(layers[i]);
                RequireGeometry((string?)actual.Attribute("fill")==original[i].Attribute("fill")!.Value,
                    "GO structural paint changed at "+i);
                var reference=new Shape(original[i],null);
                var path=new Shape(actual,null);
                RequireGeometry(reference.Points.Count==path.Points.Count,"GO structural point count");
                if(width==13)
                {
                    foreach(var pair in reference.Points.Zip(path.Points))
                    {
                        Close(pair.First.X,pair.Second.X,"GO reference X");
                        Close(pair.First.Y,pair.Second.Y,"GO reference Y");
                    }
                }
            }
            string road=frame.FinishRoads(frame.PaintRoads(frame.Rails(artwork))).Single();
            var markings=XElement.Parse("<svg>"+road+"</svg>").Elements().ToArray();
            var surface=new Shape(markings[0],null).Points;
            var a=new Shape(XElement.Parse(layers[19]),null).Points;
            var b=new Shape(XElement.Parse(layers[20]),null).Points;
            // The authored catalogue rounds edge coordinates to four decimals.
            var inside=new[]{a[3],a[2],b[1],b[0]};
            for(int corner=0;corner<4;corner++)
                RequireGeometry(Math.Abs(surface[corner].X-inside[corner].X)<.00015 &&
                    Math.Abs(surface[corner].Y-inside[corner].Y)<.00015,"GO road detached from the rim");
            RequireGeometry(markings.Count(x=>(string?)x.Attribute("fill")=="#fff8df")==2 &&
                markings.Count(x=>(string?)x.Attribute("fill")=="#e7b657")==1,"GO traffic marking count");
            foreach(var arrow in markings.Where(x=>(string?)x.Attribute("fill")=="#fff8df"))
            foreach(var point in new Shape(arrow,null).Points)
            for(int i=0;i<4;i++)
            {
                var u=surface[i];
                var v=surface[(i+1)%4];
                RequireGeometry((v.X-u.X)*(point.Y-u.Y)-(v.Y-u.Y)*(point.X-u.X)<0,
                    "GO arrow crosses a rim");
            }
            string svg=frame.Merge(layers,new[]{road});
            RequireGeometry(svg==await GenerateAsync("GOViaduct","native GO",native,strips) &&
                svg.Contains(string.Concat(layers.Take(16))+road+string.Concat(layers.Skip(19)),StringComparison.Ordinal),
                "GO path order or dispatch mismatch");
            CheckPermanent("GOViaduct", recorded, native, strips, null,
                null, UtilityTypes.None, null, svg);
            if(width==13) RequireGeometry(svg.Contains("translate(128 128) scale(4) translate(-32 -32)"),
                "GO reference viewport differs from the catalogue");
            if(previous!=null)
                foreach(int i in new[]{0,11,19,20,21,36})
                    RequireGeometry(previous[i]!=layers[i],"GO attachment did not follow width at "+i);
            previous=layers;
        }
        var rail=await GenerateAsync("GOViaduct","native GO",native,
            new[]{new Strip(13,0x333333,false,Flow.None,Use.Rail,true)});
        var paint=DepthChecks.Paths(XDocument.Parse(rail));
        int Count(string color)=>paint.Count(e=>(string?)e.Attribute("fill")==color);
        RequireGeometry(Count("#dcdcdc")==2 && Count("#a1886c")==19 && Count("#fff8df")==0,
            "GO track spacing must use the 64-unit SVG viewport");
    }

    internal static void CheckPermanent(string style,string source,byte[] original, Strip[] upper,Strip[]? lower,
        DeckArrangement? arrangement, UtilityTypes utilities,string? content,string expected,bool opposite=false)
    {
        var current=SynchronizationContext.Current;
        var host=new IconHost();
        try
        {
            SynchronizationContext.SetSynchronizationContext(host);
            int owner=Environment.CurrentManagedThreadId;
            var identity=BridgeIconProfiles.ArtworkHash(style)!=null
                ? NativeIcons.First(pair=>pair.Value.SequenceEqual(original)).Key : source;
            var uri=PermanentDataUri(style,identity,
                (name,id)=>
                {
                    RequireGeometry(name==style && Environment.CurrentManagedThreadId==owner,"Prototype read left the owner");
                    return BridgeIconProfiles.RecordedArtwork(name,id)?CatalogueArtwork(name):original;
                },
                (id,bytes)=>
                {
                    RequireGeometry(Environment.CurrentManagedThreadId==owner,"Road capture left the owner");
                    return GenerateAsync(style,id,bytes,upper,lower,arrangement,utilities,content,opposite,ReadNativeIcon);
                });
            const string prefix="data:image/svg+xml;base64,";
            var encoded="{\"$type\":\"Game.Prefabs.RoadPrefab, Game\",\"components\":{\"$rcontent\":["+
                "{\"$type\":\"Game.Prefabs.UIObject, Game\",\"m_Icon\":"+JsonSerializer.Serialize(uri)+"}]}}";
            RequireGeometry(BridgeSerializedReferences.TryRead(encoded,out var document) &&
                document.Component("Game.Prefabs.UIObject, Game")?.Fields["m_Icon"].Text==uri,
                "Offline component index could not recover the inline icon");
            var payload=Convert.FromBase64String(uri[prefix.Length..]);
            using var stream=new MemoryStream(payload);
            RequireGeometry(BridgeBuilder.UI.BridgeIconDimensions.TryRead(stream,out float ratio) && ratio>0,
                "Card cannot measure the generated canvas");
            RequireGeometry(uri.StartsWith(prefix,StringComparison.Ordinal) &&
                System.Text.Encoding.UTF8.GetString(payload)==expected &&
                host.Posts==0,"Permanent data URI differs or requires an owner continuation");
            RequireGeometry(BridgePresentationIcons.ForCard(style,uri)==uri &&
                !BridgePresentationIcons.Unavailable(uri) && !BridgePresentationIcons.HasUnavailableReference(uri),
                "Saved thumbnail hidden by a static card or marked for migration");
        }
        finally { SynchronizationContext.SetSynchronizationContext(current); }
    }

    internal static async Task<int> CheckDirection(string style,string source,byte[] bytes,string content)
    {
        // A shared tram lane with a divided neighbour and an offset footway
        // makes misplaced dividers, direction-only flips and double flips observable.
        var road=new[]{
            new Strip(3,0x777777,false,Flow.Forward,Use.Car,true,Game.Net.TrackTypes.Tram),
            new Strip(4,0x333333,true,Flow.Forward,Use.Car),
            new Strip(5,0xaaaaaa,false,Flow.None,Use.Walk)};
        var reversed=new[]{
            new Strip(5,0xaaaaaa,false,Flow.None,Use.Walk),
            new Strip(4,0x333333,false,Flow.Reverse,Use.Car),
            new Strip(3,0x777777,true,Flow.Reverse,Use.Car,true,Game.Net.TrackTypes.Tram)};
        RequireGeometry(ReverseAuxiliary(road).SequenceEqual(reversed) &&
            ReverseAuxiliary(reversed).SequenceEqual(road),"Auxiliary lane order, markings or tracks changed");
        foreach(float offset in new[]{-10f,10f})
        {
            var arrangement=DeckArrangement.For(offset);
            var expected=await GenerateAsync(style,source,bytes,offset>0?reversed:road,offset>0?road:reversed,
                arrangement,contentRoot:content,readAsset:ReadNativeIcon);
            CheckPermanent(style,source,bytes,road,road,arrangement,UtilityTypes.None,content,expected,true);
        }
        return 2;
    }

    private sealed class IconHost : SynchronizationContext
    {
        internal int Posts;
        public override void Post(SendOrPostCallback callback,object? state)
        {
            Interlocked.Increment(ref Posts);
            base.Post(callback,state);
        }
    }

    internal static async Task CheckDeckSlopes(string style,byte[] source,JsonElement variant)
    {
        void Check(XElement face,bool prototype,string label)
        {
            var v=new Shape(face,null).Points;
            RequireGeometry(v.Count==4,label+" deck corners");
            double Slope(int a,int b)=>(v[b].Y-v[a].Y)/(v[b].X-v[a].X);
            // Construction polygons start on the far edge. Road bands
            // start on the near edge, in the final scaled SVG coordinates.
            Close(prototype?Slope(3,2):Slope(0,1),29122d/44767,label+" A");
            Close(prototype?Slope(0,1):Slope(3,2),27949d/44469,label+" B");
        }
        var original=XDocument.Load(new MemoryStream(source)).Descendants()
            .Single(e=>e.Name.LocalName=="polygon"&&(string?)e.Attribute("fill")=="#686868");
        Check(original,true,style+" original");
        foreach(double width in WidthMatrix)
        {
            var road=new[]{new Strip(width,0x12ab45,false)};
            var svg=await GenerateAsync(style,variant.GetProperty("source").GetString()!,source,road);
            var face=DepthChecks.Paths(XDocument.Parse(svg)).Single(p=>(string?)p.Attribute("fill")=="#12ab45");
            Check(face,false,$"{style} {width}m");
        }
        Console.Error.WriteLine($"Checked {style} slopes on prototype and {WidthMatrix.Length} final decks.");
    }

    internal static void CheckBindings(JsonElement variant, byte[] bytes)
    {
        // PNG profiles describe native landmarks. Their emitted layer indices
        // are checked against the actual structure when the road is inserted.
        if(bytes[0]==137)return;
        var elements=XDocument.Load(new MemoryStream(bytes)).Descendants()
            .Where(e=>(e.Name.LocalName is "path" or "polygon" or "polyline" or "rect" or "line" or "circle" or "ellipse" or "use")
                && !e.Ancestors().Any(a=>a.Name.LocalName is "defs" or "clipPath" or "mask" or "symbol")).ToArray();
        int n=elements.Length;
        if(variant.TryGetProperty("paintOrder",out var order)&&
            !order.EnumerateArray().Select(v=>v.GetInt32()).Order().SequenceEqual(Enumerable.Range(0,n)))
            throw new InvalidDataException("Incomplete source paint order");
        void Check(int i)
        {
            if(i<0||i>=n) throw new InvalidDataException($"Drawable {i} outside 0..{n-1}");
        }
        foreach(var d in variant.GetProperty("decks").EnumerateArray())
        {
            int after=d.GetProperty("after").GetInt32();
            if(after!=-1) Check(after);
            if(d.TryGetProperty("remove",out var remove))
                foreach(var e in remove.EnumerateArray()) Check(e.GetInt32());
        }
        foreach(string name in new[]{"near","far","fixed","bindings","pose"})
            if(variant.TryGetProperty(name,out var group))
                foreach(var e in group.EnumerateArray()) Check((e.ValueKind==JsonValueKind.Array?e[0]:e).GetInt32());
        if(variant.TryGetProperty("affinePaths",out var affine))
            foreach(var row in affine.EnumerateArray())
            {
                int id=row[0].GetInt32();
                Check(id);
                var path=new Shape(elements[id],null);
                RequireGeometry(elements[id].Name.LocalName=="path" &&
                    row.EnumerateArray().Skip(1).All(e=>(uint)e.GetInt32()<path.Points.Count),
                    "Affine path anchor outside source");
            }
        if(variant.TryGetProperty("spans",out var spans))
        foreach(var row in spans.EnumerateArray())
            if(row[8].GetInt32()!=-1)Check(row[8].GetInt32());
        foreach(string groupName in new[]{"lateral","vertexDecks"})
        if(variant.TryGetProperty(groupName,out var lateral))
        for(int i=0;i<lateral.GetArrayLength();i++)
        {
            if(lateral[i].ValueKind!=JsonValueKind.Array||lateral[i].GetArrayLength()==0) continue;
            Check(i);
            int count=new Shape(elements[i],null).Points.Count;
            if(count!=lateral[i].GetArrayLength())
                throw new InvalidDataException($"Drawable {i} has {count} points and {lateral[i].GetArrayLength()} {groupName} values");
        }
    }
}
