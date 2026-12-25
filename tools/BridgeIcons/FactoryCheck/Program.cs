// From repository root: dotnet run --project tools/BridgeIcons/FactoryCheck -p:GameDir=... -- <game> [mods] [--pipe]
// --pipe --track=single|train|subway|tram|shared emits one rail composition per original.
// --pipe --width=64 emits a fixed native-width stress layout per original.
// --pipe streams a representative result per variant to a renderer. No files are written.
// --canonical restricts the stream to one template per style, while still checking every alias.
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BridgeBuilder.Bridges;
using Game.Prefabs;
using UtilityTypes = Game.Net.UtilityTypes;
using TrackTypes = Game.Net.TrackTypes;
using static BridgeBuilder.Bridges.RoadIconFactory;

const string tools = "tools/BridgeIcons";
string content=Path.Combine(args[0],"Cities2_Data","Content");
bool pipe=args.Contains("--pipe");
bool all=args.Contains("--all");
bool canonical=args.Contains("--canonical");
var templates=new Dictionary<string,string>();
var comparisons=new Dictionary<(string Style,int Layout),string>();
var recorded=new HashSet<string>();
int identical=0;
int utilityMask=int.Parse(args.FirstOrDefault(arg=>arg.StartsWith("--utilities="))?.Split('=')[1]??"0");
if(utilityMask<0||utilityMask>7)throw new ArgumentException("--utilities=0..7");
var selectedUtilities=BridgeSvgFactory.Utilities(utilityMask);
var bindings=new Dictionary<(string,string),JsonElement>();
var calibrations=new Dictionary<(string,string),(double Reference,double Factor,double WideFactor)>();
using var checksum=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
var wanted=new Dictionary<string,List<(string Style,string Source,int Upper,int Lower,bool Hidden)>>();
void Request(string digest,string style,string source,int primary,int secondary,bool hidden)
{
    if (!wanted.TryGetValue(digest,out var group)) wanted[digest]=group=new();
    group.Add((style,source,primary,secondary,hidden));
}

var styles=new HashSet<string>();
int errors=0,variants=0,cases=0;
foreach(var f in Directory.GetFiles(tools+"/Profiles","*.json").Order())
{
    using var input=JsonDocument.Parse(File.ReadAllText(f));
    var json=input.RootElement;
    string style=json.GetProperty("style").GetString()!;
    var visual=json.GetProperty("variants").EnumerateArray().Single();
    templates.Add(style,visual.GetProperty("sha256").GetString()!.ToUpperInvariant());
    IEnumerable<JsonElement> identities=new[]{visual};
    if(json.TryGetProperty("aliases",out var aliases))identities=identities.Concat(aliases.EnumerateArray());
    foreach(var v in identities)
    {
        var defaults=json;
        var levels=visual.GetProperty("decks").EnumerateArray().Select((d,i)=>d.TryGetProperty("level",out var l)?l.GetInt32():i).ToArray();
        bool hidden=(visual.TryGetProperty("hiddenLower",out var h)||defaults.TryGetProperty("hiddenLower",out h))&&h.GetBoolean();
        string digest=v.GetProperty("sha256").GetString()!.ToUpperInvariant();
        bindings[(style,digest)]=visual.Clone();
        double Effective(string key)=>visual.TryGetProperty(key,out var value)?value.GetDouble():defaults.GetProperty(key).GetDouble();
        double wide=visual.TryGetProperty("wideFactor",out var slope)||defaults.TryGetProperty("wideFactor",out slope)
            ? slope.GetDouble():Effective("factor");
        calibrations[(style,digest)]=(Effective("reference"),Effective("factor"),wide);
        Request(digest,style,v.GetProperty("source").GetString()!,
            levels.Count(l=>l==0),levels.Count(l=>l==1),hidden);
        styles.Add(style);
    }
}
foreach(Match m in Regex.Matches(File.ReadAllText("src/BridgeBuilder/Bridges/BridgeStyleDefinitions.cs"),
    "new BridgeStyleDefinition\\(\"([^\"]+)\""))
    if(!styles.Contains(m.Groups[1].Value))
    {
        Console.Error.WriteLine("Unmapped style: "+m.Groups[1].Value);
        errors++;
    }

using var roads=JsonDocument.Parse(File.ReadAllText(tools+"/SuspensionCheck/BaseGameRoads.json"));
Strip[] Snapshot(string name)
{
    var road=roads.RootElement.GetProperty("Roads").EnumerateArray().Single(d=>d.GetProperty("Name").GetString()==name);
    var w=road.GetProperty("Width").GetDouble();
    double x=-w/2;
    var surfaces=road.GetProperty("Sections").EnumerateArray().Select(s=>{
        double width=s.GetDouble();
        x+=width;
        return new Footprint(x-width/2,width);
    }).ToArray();
    return Layout(w,road.GetProperty("Lanes").EnumerateArray().Select(l=>new Lane(
        l.GetProperty("X").GetDouble(),l.GetProperty("Width").GetDouble(),
        Enum.Parse<LaneFlags>(l.GetProperty("Flags").GetString()!))),surfaces);
}
var sample=new[]{Snapshot("Small Road"),Snapshot("Highway Oneway - 5 lanes"),Snapshot("XL Road Divided"),
    Layout(18,new[]{new Lane(-5,4,LaneFlags.Road|LaneFlags.Invert),new Lane(5,4,LaneFlags.Road)},new[]{new Footprint(0,6,0x819085)}),
    Layout(4,new[]{new Lane(0,4,LaneFlags.Pedestrian)}),
    Layout(12,new[]{new Lane(-3,4,LaneFlags.Track),new Lane(3,4,LaneFlags.Track)}),
    Layout(12,new[]{new Lane(-3,6,LaneFlags.Road),new Lane(3,6,LaneFlags.Road|LaneFlags.Invert)}),
    Layout(12,new[]{new Lane(-3,6,LaneFlags.Road|LaneFlags.Invert),new Lane(3,6,LaneFlags.Road)})};
// Representative lane layouts at verified source widths. The icon artwork
// provides rail metrics, not the game's unsampled live lane buffers.
static Strip[] Pair(double width,TrackTypes type)=>Layout(width,new[]{
    new Lane(-width/4,width/2,LaneFlags.Track|LaneFlags.Invert,type),
    new Lane(width/4,width/2,LaneFlags.Track,type)});
var tracks=new Dictionary<string,Strip[]>{
    ["single"]=Layout(6,new[]{new Lane(0,6,LaneFlags.Track|LaneFlags.Twoway,TrackTypes.Train)}),
    ["train"]=Pair(10,TrackTypes.Train),
    ["subway"]=Pair(8,TrackTypes.Subway),
    ["tram"]=Pair(10,TrackTypes.Tram),
    ["shared"]=Layout(10,new[]{
        new Lane(-2.5,5,LaneFlags.Road|LaneFlags.Invert),new Lane(-2.5,4,LaneFlags.Track,TrackTypes.Tram),
        new Lane(2.5,5,LaneFlags.Road|LaneFlags.Track,TrackTypes.Tram)})};
var lower=tracks["train"];
string? review=args.FirstOrDefault(a=>a.StartsWith("--track="))?.Split('=')[1];
Strip[]? stress=null;
if(args.FirstOrDefault(a=>a.StartsWith("--width=")) is { } option)
{
    if(review!=null||all)throw new ArgumentException("Choose one output layout: --width, --track or --all.");
    double width=double.Parse(option.Split('=')[1],System.Globalization.CultureInfo.InvariantCulture);
    if(!double.IsFinite(width)||width<=0)throw new ArgumentException("Width must be positive and finite.");
    // Use actual snapshots at their exact widths. Otherwise fill the requested
    // envelope with a footpath or equal opposing lanes, without rescaling a snapshot.
    int count=Math.Max(1,(int)Math.Round(width/4));
    double step=width/count;
    stress=width switch
    {
        13=>sample[0],24=>sample[1],33=>sample[2],
        <=4=>Layout(width,new[]{new Lane(0,width,LaneFlags.Pedestrian)}),
        _=>Layout(width,Enumerable.Range(0,count).Select(i=>
            new Lane((i+.5)*step-width/2,step,LaneFlags.Road|(i<count/2?LaneFlags.Invert:0))))
    };
    BridgeSvgFactory.CheckLayout(stress,width);
}
if(review!=null&&!tracks.ContainsKey(review))throw new ArgumentException("Unknown track layout "+review);
int trackCases=0,nativeTrackChecks=0;
BridgeSvgFactory.CheckTrackArtwork(tracks);
BridgeSvgFactory.CheckDividers();
BridgeSvgFactory.CheckCrowdedMarkings();
BridgeSvgFactory.CheckArrowGroups();
BridgeSvgFactory.CheckShortSpans();
static int SymbolCount(Strip[] strips) => strips.Where((s,i)=>i==0||s.Direction!=strips[i-1].Direction)
    .Sum(s=>s.Direction==Flow.Both?2:s.Direction==Flow.None?0:1);
DepthChecks.Run();
int show=args.Contains("--wide") ? 2 : args.Contains("--pedestrian") ? 4 : 0;
int roleChecks=0,utilityChecks=0,verticalChecks=0,patchChecks=0,xyzChecks=0;
int uriChecks=0,oppositeChecks=0;
BridgeBuilder.Runtime.BridgePresentationIcons.Register("assets");
double[] sampleWidths={13,24,33,18,4,12,12,12};
for(int j=0;j<sample.Length;j++)BridgeSvgFactory.CheckLayout(sample[j],sampleWidths[j]);
BridgeSvgFactory.CheckLayout(lower,10);
xyzChecks+=BridgeSvgFactory.CheckSuspensionModel(ref verticalChecks);
async Task MustReject(string style,string source,byte[] input,Strip[]? second=null)
{
    try { await BridgeSvgFactory.GenerateAsync(style,source,input,sample[0],second); }
    catch(NotSupportedException) { return; }
    throw new Exception("Accepted incompatible source: "+style+" / "+source);
}
async Task Test(byte[] bytes)
{
    string hash=Convert.ToHexString(SHA256.HashData(bytes));
    if(!wanted.Remove(hash,out var matches)) return;
    foreach(var (style,source,primary,secondary,hidden) in matches)
    {
        try
        {
            bool representative=hash==templates[style];
            if(representative)recorded.Add(style);
            bool emit=pipe&&(!canonical||representative);
            int layoutIndex=0;
            void CompareLayout(string svg)
            {
                BridgeSvgFactory.CheckCanvas(svg);
                var id=(style,layoutIndex++);
                string digest=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(svg)));
                if(!comparisons.TryAdd(id,digest))
                {
                    if(comparisons[id]!=digest)throw new Exception("Different SVG for a shared style and layout "+id);
                    identical++;
                }
            }
            var original=bytes;
            int patches=primary;
            if(BridgeIconProfiles.Representative(style,hash) is { } template)
            {
                if(template.Hash!=templates[style]||representative)throw new Exception("Unexpected template identity");
                original=BridgeSvgFactory.ReadRepresentative(style,template,content,BridgeSvgFactory.ReadNativeIcon);
                try { BridgeSvgFactory.ReadRepresentative(style,(template.Location,hash),content,BridgeSvgFactory.ReadNativeIcon); throw new Exception("Accepted incorrect template"); }
                catch(InvalidDataException) { }
            }
            else if(BridgeIconProfiles.ArtworkHash(style)!=null)
            {
                original=BridgeSvgFactory.CatalogueArtwork(style);
                if(!original.SequenceEqual(File.ReadAllBytes("assets/Bridge"+style+".svg")))
                    throw new Exception("Embedded and packaged artwork differ");
                await MustReject(style,source,original);
            }
            else if(!representative&&!bindings[(style,hash)].TryGetProperty("projection",out _))throw new Exception("Missing alias binding");
            if(!bindings[(style,hash)].TryGetProperty("nativeMarks",out _))
            {
                var binding=bindings[(style,hash)];
                BridgeSvgFactory.CheckBindings(binding,original);
                if(style=="SuspensionGolden" && representative)BridgeSvgFactory.CheckGolden(hash,original,binding);
                if(style is "ArchedTruss" or "ArchedTrussDouble" or "ArchedTrussHollow")
                    await BridgeSvgFactory.CheckArchedSlabs(style,original,binding);
                if(style is "Nanpu" or "Lupu")
                    await BridgeSvgFactory.CheckDeckSlopes(style,original,binding);
                patchChecks+=BridgeSvgFactory.CheckSourceModel(style,hash,secondary>0||hidden,calibrations[(style,hash)]);
                if(binding.TryGetProperty("paintOrder",out _) || binding.TryGetProperty("depthSpans",out _))
                    BridgeSvgFactory.CheckPaintOrder(style,hash,binding,original,secondary>0||hidden);
                if(binding.TryGetProperty("spans",out var spans)) patches=spans.GetArrayLength();
                if(binding.TryGetProperty("utilities",out var groups))
                    utilityChecks+=BridgeSvgFactory.CheckUtilities(style,hash,original,sample[0],groups);
                if(original[0]!=137)
                    verticalChecks+=BridgeSvgFactory.CheckVertical(style,hash,original,secondary>0||hidden);
            }
            if(style=="GOViaduct")
            {
                await BridgeSvgFactory.CheckGOViaduct(hash,bytes,original);
            }
            if(style=="ArtDecoViaduct")
            {
                var deck=bindings[(style,hash)].GetProperty("decks")[0];
                if(XDocument.Load(new MemoryStream(original)).Descendants().Count(e=>e.Name.LocalName=="path")!=103 ||
                    deck.GetProperty("after").GetInt32()!=49 ||
                    !deck.GetProperty("remove").EnumerateArray().Select(e=>e.GetInt32()).SequenceEqual(Enumerable.Range(50,7)))
                    throw new Exception("Art Deco catalogue path or deck mapping changed");
            }
            await MustReject(style,source,Array.Empty<byte>());
            await MustReject("MissingStyle",source,bytes);
            await MustReject(style,source,bytes,secondary>0||hidden?null:lower);
            // The standard snapshot carries a track below the main road.
            // Exercise both auxiliary positions separately for every template.
            DeckArrangement? arrangement=null;
            if (secondary>0||hidden)
            {
                arrangement=DeckArrangement.For(-10);
                await MustReject(style,source,bytes,lower);
                roleChecks+=await BridgeSvgFactory.CheckDoubleDeck(style,source,hash,bytes,sample[0],sample[2],hidden,content);
                oppositeChecks+=await BridgeSvgFactory.CheckDirection(style,source,bytes,content);
            }
            if(stress!=null)
            {
                var svg=await BridgeSvgFactory.GenerateAsync(style,source,bytes,stress,secondary>0||hidden?lower:null,arrangement,selectedUtilities,content,readAsset:BridgeSvgFactory.ReadNativeIcon);
                CompareLayout(svg);
                if(svg.Contains("NaN")||svg.Contains("Infinity"))throw new Exception("Invalid width stress coordinates");
                var doc=XDocument.Parse(svg);
                if(DepthChecks.Paths(doc).Count(e=>(string?)e.Attribute("fill")=="#fff8df")!=SymbolCount(stress))
                    throw new Exception("Lost arrow groups at requested width");
                if(emit)Console.WriteLine(JsonSerializer.Serialize(new{style,source,svg}));
            }
            string? previous=null;
            foreach(var strips in sample)
            {
                var svg=await BridgeSvgFactory.GenerateAsync(style,source,bytes,strips,secondary>0||hidden?lower:null,arrangement,selectedUtilities,content,readAsset:BridgeSvgFactory.ReadNativeIcon);
                CompareLayout(svg);
                if(strips==sample[0])
                {
                    BridgeSvgFactory.CheckPermanent(style,source,bytes,strips,arrangement.HasValue?lower:null,
                        arrangement,selectedUtilities,content,svg);
                    uriChecks++;
                }
                if(svg==previous||svg.Contains("NaN")||svg.Contains("Infinity")||svg.Contains("data:image"))
                    throw new Exception("invalid or unchanged output");
                previous=svg;
                checksum.AppendData(System.Text.Encoding.UTF8.GetBytes(svg));
                var doc=XDocument.Parse(svg);
                var paths=DepthChecks.Paths(doc);
                int same=Enumerable.Range(1,strips.Length-1).Count(i=>strips[i].MarkBefore &&
                    strips[i].Direction!=Flow.None && strips[i].Direction==strips[i-1].Direction);
                if(paths.Count(e=>(string?)e.Attribute("fill")=="#e5ded0")!=patches*same)
                    throw new Exception("expected one light divider per same-direction boundary");
                int arrows=paths.Count(e=>(string?)e.Attribute("fill")=="#fff8df");
                if(arrows!=SymbolCount(strips)) throw new Exception("arrow count "+arrows);
                if(secondary>0&&!svg.Contains("#dcdcdc")) throw new Exception("missing lower rails");
                if(strips==sample[3]&&!svg.Contains("#819085")) throw new Exception("missing surface");
                if(strips==sample[4]&&!svg.Contains("#beb9b1")) throw new Exception("missing walkway");
                if(strips==sample[5]&&!svg.Contains("#dcdcdc")) throw new Exception("missing rails");
                if(strips==sample[0] && (secondary>0||hidden))
                {
                    var alternate=await BridgeSvgFactory.GenerateAsync(style,source,bytes,strips,sample[4],arrangement,selectedUtilities,content,readAsset:BridgeSvgFactory.ReadNativeIcon);
                    CompareLayout(alternate);
                    if ((alternate==svg)!=hidden) throw new Exception("lower level visibility mismatch");
                    checksum.AppendData(System.Text.Encoding.UTF8.GetBytes(alternate));
                    if(emit&&all&&review==null) Console.WriteLine(JsonSerializer.Serialize(new{style,source,svg=alternate}));
                    cases++;
                }
                if(emit&&review==null&&stress==null&&(all||strips==sample[show])) Console.WriteLine(JsonSerializer.Serialize(new{style,source,svg}));
                cases++;
            }
            foreach(var (name,layout) in tracks)
            {
                var svg=await BridgeSvgFactory.GenerateAsync(style,source,bytes,layout,secondary>0||hidden?lower:null,arrangement,selectedUtilities,content,readAsset:BridgeSvgFactory.ReadNativeIcon);
                CompareLayout(svg);
                if(emit&&name==review)Console.WriteLine(JsonSerializer.Serialize(new{style,source,svg}));
                var paths=DepthChecks.Paths(XDocument.Parse(svg));
                int Count(string color)=>paths.Count(p=>(string?)p.Attribute("fill")==color);
                int rails=Count("#dcdcdc"),ties=Count("#a1886c");
                if(rails!=2*(layout.Count(s=>s.Track)*patches+2*secondary))throw new Exception($"{name}: {rails} rails");
                if(Count("#fff8df")!=(name=="shared"?2:0)) throw new Exception(name+" track arrows");
                if((name=="shared"&&secondary==0)!=(ties==0))throw new Exception(name+" sleeper rows");
                string? native=source switch
                {
                    "LiftBridge01.svg"=>"single",
                    "LiftBridge02.svg"=>"train",
                    "DoubleTramTrackLiftBridge.svg"=>"tram",
                    "DoubleSubwayTrackLiftBridge.svg" or "DoubleSubwayTrackTrussArchBridge.svg"=>"subway",
                    _=>null
                };
                if(name==native)
                {
                    var sourcePaths=XDocument.Load(new MemoryStream(original)).Descendants()
                        .Where(e=>e.Name.LocalName=="path").ToArray();
                    int OriginalCount(string color)=>sourcePaths.Count(p=>(string?)p.Attribute("fill")==color);
                    string bed=style=="TrussArch03"?"#b3c2b1":"#3a3a3a";
                    if(rails!=OriginalCount("#dcdcdc")||ties!=OriginalCount("#a1886c")||
                       OriginalCount(bed)==0||Count(bed)<patches)
                        throw new Exception($"Native rail mismatch on {source}: {rails} rails, {ties} sleepers");
                    nativeTrackChecks++;
                }
                checksum.AppendData(System.Text.Encoding.UTF8.GetBytes(svg));
                trackCases++;
            }
            variants++;
        }
        catch(Exception ex) { errors++;Console.Error.WriteLine(style+" / "+source+": "+ex); }
    }
}

var names=wanted.Values.SelectMany(g=>g.Select(e=>e.Source)).ToHashSet(StringComparer.OrdinalIgnoreCase);
var originals=new Dictionary<string,byte[]>();
void Capture(byte[] bytes)
{
    var hash=Convert.ToHexString(SHA256.HashData(bytes));
    if(wanted.ContainsKey(hash)) originals.TryAdd(hash,bytes);
}
foreach(var dir in new[]{content,"assets"}.Concat(args.Skip(1).Where(Directory.Exists)))
{
    foreach(var f in Directory.EnumerateFiles(dir,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal))
    {
        if(names.Contains(Path.GetFileName(f))) Capture(File.ReadAllBytes(f));
        if(dir==content||!f.EndsWith(".cok",StringComparison.OrdinalIgnoreCase)) continue;
        using var container=File.OpenRead(f);
        if(container.ReadByte()!='P'||container.ReadByte()!='K') continue;
        container.Position=0;
        using var zip=new ZipArchive(container,ZipArchiveMode.Read);
        foreach(var entry in zip.Entries.Where(e=>names.Contains(e.Name)))
        {
            using var stream=entry.Open();
            using var tmp=new MemoryStream();
            stream.CopyTo(tmp);
            var source=tmp.ToArray();
            Capture(source);
            if(zip.GetEntry(entry.FullName+".cid") is {} cid)
            {
                using var reader=new StreamReader(cid.Open());
                var uri="assetdb://global/"+reader.ReadToEnd().Trim();
                if(!BridgeSvgFactory.NativeIcons.TryAdd(uri,source)&&!BridgeSvgFactory.NativeIcons[uri].SequenceEqual(source))
                    throw new Exception("Conflicting icon bytes at "+uri);
            }
        }
    }
}
foreach(var bytes in originals.Values)await Test(bytes);
if(errors==0 && wanted.Count==0)
    await BridgeSvgFactory.CheckQuays(templates,bindings,originals);
foreach(var missing in wanted.Values.SelectMany(g=>g))
{
    Console.Error.WriteLine($"Source unavailable: {missing.Style} / {missing.Source}");
    errors++;
}
if(nativeTrackChecks!=5)errors++;
if(!recorded.SetEquals(styles))errors++;
Console.Error.WriteLine($"{recorded.Count} representative templates, {identical} identical alternate-source layouts.");
Console.Error.WriteLine($"{styles.Count} mapped styles, {variants} verified variants, {cases} generated layouts, {errors} unresolved.");
Console.Error.WriteLine($"Checked {roleChecks} main/secondary width combinations outside the render stream.");
Console.Error.WriteLine($"Checked {uriChecks} permanent SVG data URI round trips and {oppositeChecks} opposite auxiliary layouts.");
Console.Error.WriteLine($"Checked {utilityChecks} utility combinations and {verticalChecks} vertical edge samples.");
Console.Error.WriteLine($"Model checks: {patchChecks} surface patches, {xyzChecks} XYZ/depth samples.");
Console.Error.WriteLine($"Checked {trackCases} representative track compositions and {nativeTrackChecks} native rail sources.");
Console.Error.WriteLine("SVG digest: "+Convert.ToHexString(checksum.GetHashAndReset()));
return errors==0 ? 0 : 1;
