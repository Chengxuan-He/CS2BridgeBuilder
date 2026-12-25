using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Game.Prefabs;
using Entry = BridgeBuilder.Runtime.BridgeInspectionAssets.Entry;

var system = new PrefabSystem();
var owner = "owner";
NetGeometryPrefab root = new RoadPrefab(owner);
var donor = new RoadPrefab("prototype");
donor.components.Add(new UIObject("/Media/Game/Icons/Bridge.svg"));
var fixedBridge = new BridgeStyleVariant("prototype", null, donor);
BridgeStyleCatalog.Current = new("Fixed", fixedBridge, fixedBridge with { RecordedIcon = "other" });
Entry[] assets = [];
int checks = 0;
void Check(bool ok, string test)
{
    if (!ok) throw new Exception(test);
    checks++;
}
string? Resolve(string current, string? lower = null, string upper = "road")
{
    var metadata = new BridgeAssetInfo(owner, "Bridge", upper, lower, BridgeStyleCatalog.Current!.Id, "");
    return BridgeLegacyIconSource.Generate(system, root, metadata, current, assets, [owner, "other"]);
}

Check(Resolve("DATA:image/png;base64,AA==") == null && !BridgeStyleCatalog.Scanned, "player artwork");
Check(Resolve("coui://user/custom.svg") == null && !DeckCatalog.Scanned, "custom URI");
Check(Resolve("other") == null, "different variant of same style");
const string native = "/Media/Game/Icons/Bridge.svg";
Check(Resolve(native, upper: "deleted") == null, "missing road");
Check(Resolve(native) == "data:" + native + "|road|||", "donor with custom road subclass");
var reads = BridgeIconSource.Reads;
Check(Resolve(Resolve(native)!) == null && BridgeIconSource.Reads == reads + 1, "idempotent");
BridgeStyleCatalog.Current = new("Draw01", fixedBridge with { Name = "DrawBridge01" });
const string draw = "Media/Game/Icons/DrawBridge01.svg";
Check(Resolve(draw) != null && Resolve("/" + draw) == null && Resolve(native) == null, "movable NativeIcon");
foreach (var (style, icon) in new[] { ("Quay", "Media/Game/Icons/QuaySmall01.svg"),
    ("Lift02", "Media/Game/Icons/LiftBridge02.svg"), ("SwingBridge", "assetdb://swing") })
{
    BridgeStyleCatalog.Current = new(style, fixedBridge with { RecordedIcon = icon });
    Check(Resolve(icon) != null && Resolve(native) == null, style);
}
BridgeStyleCatalog.Current = new("Fixed", fixedBridge with { IsAvailable = false });
Check(Resolve(native) == null, "uninstalled");
BridgeStyleCatalog.Current = new("Fixed", fixedBridge);
BridgeIconSource.Failure = new FileNotFoundException();
Check(Resolve(native) == null, "missing source");
BridgeIconSource.Failure = new NotSupportedException();
Check(Resolve(native) == null, "unrecognized variant");
BridgeIconSource.Failure = new IOException("busy");
try { Resolve(native); throw new Exception("transient I/O swallowed"); }
catch (IOException error) { Check(error.Message == "busy", "propagate transient errors"); }
BridgeIconSource.Failure = null;

foreach (var (style, above) in new[] { ("Lift03", false), ("Extradosed", true), ("Suspension02", true) })
{
    root = above ? new TrackPrefab(owner) : new RoadPrefab(owner);
    NetGeometryPrefab carried = above ? new RoadPrefab("owner_Upper") : new TrackPrefab("owner_Lower");
    var expected = new Entry(owner, "private", carried, carried.asset);
    var link = new AuxiliaryNetInfo(carried, new Position(above ? 9 : -9), NetInvertMode.Never);
    var unrelated = link with { m_Prefab = donor };
    var nets = new AuxiliaryNets { m_AuxiliaryNets = [link, unrelated] };
    root.components.Add(nets);
    BridgeStyleCatalog.Current = new(style, fixedBridge with { LowerDeck = link });
    assets = [expected];
    Check(Resolve(native, "rail") == $"data:{native}|road|rail|{carried.name}|Never", style + " order");
    Check(BridgeStyleCatalog.Current.Measured.Last() == (above && style != "Suspension02"
        ? (7f, false) : (19f, true)), style + " structural measurement");
    nets.m_AuxiliaryNets = [link with { m_InvertWhen = NetInvertMode.Always }];
    Check(Resolve(native, "rail")!.EndsWith("|Always"), "opposite");
    nets.m_AuxiliaryNets = [link with { m_InvertWhen = NetInvertMode.Conditional }];
    Check(Resolve(native, "rail") == null, "ambiguous inversion");
    nets.m_AuxiliaryNets = [link with { m_Position = new Position(-link.m_Position.y) }];
    Check(Resolve(native, "rail") == null, "wrong side");
    nets.m_AuxiliaryNets = [link, link];
    Check(Resolve(native, "rail") == null, "duplicated link");
    nets.m_AuxiliaryNets = [link with { m_Prefab = new RoadPrefab(carried.name) }];
    Check(Resolve(native, "rail") == null, "different instance");
    nets.m_AuxiliaryNets = [link];
    foreach (var wrong in new Entry[][] { [], [expected, expected], [expected with { Owner = "other" }],
        [expected with { Path = "owner/Dependencies/copied" }], [expected with { Asset = new() }] })
    {
        assets = wrong;
        Check(Resolve(native, "rail") == null, "ownership");
    }
}
Check(DeckCatalog.Scans == 1 && BridgeStyleCatalog.Scans == 1, "single catalogue scans");
Check(GenerationParameters.Capture() == null, "released generation session");
Console.WriteLine($"Legacy icon source checks passed ({checks}).");
