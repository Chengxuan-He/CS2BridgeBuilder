using BridgeBuilder.Runtime;
using System.Text;
using System.Text.RegularExpressions;

// File migration only. No game process, live prefabs or mesh generation.
var sandbox = Path.Combine(Path.GetTempPath(), "BBLegacy-" + Guid.NewGuid().ToString("N"));
var game = Path.Combine(sandbox, "game");
var backup = Path.Combine(sandbox, "backup");
var ownerA = "b8a73af23-ea53-4b61-8e0b-12bae69355e2";
var ownerB = "b22222222-2222-2222-2222-222222222222";
var sectionCid = new string('a', 32);
var pieceCid = new string('b', 32);
var geometryCid = new string('c', 32);
var materialCid = new string('d', 32);
var section = args.Length == 0 ? "5-Lane Suspension Bridge 9" : args[0];
var pieceName = args.Length > 1 ? args[1] : section + " Piece";
string Expected(string name, string owner) => name.Insert(name.IndexOf(' ') is var index && index >= 0 ? index : name.Length, "-" + owner);
string Doc(string name, string type, params string[] refs) =>
    "{\"$type\":\"0|Game.Prefabs." + type + ", Game\",\"name\":\"" + name + "\",\"refs\":["
    + string.Join(",", refs.Select(c => "$fstrref:\"CID:" + c + "\"")) + "]}";
string Save(string name, string cid, string text)
{
    var path = Path.Combine(game, "ImportedData", name, name + ".Prefab");
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, text); File.WriteAllText(path + ".cid", cid); return path;
}
void Check(bool ok, string message) { if (!ok) throw new Exception(message); Console.WriteLine("PASS " + message); }
// SDK path escaping is supplied by PrefabAssetWriter in the game.
bool Run(string root, IEnumerable<string> owners, string copies, out HashSet<string> changed, out string error) =>
    BridgeLegacyNames.Run(root, owners, copies, out changed, out error,
        name => Path.Combine("ImportedData", name, name + ".Prefab"));
try
{
    var a = Save(ownerA, new string('1', 32), Doc(ownerA, "RoadPrefab", sectionCid));
    var b = Save(ownerB, new string('2', 32), Doc(ownerB, "RoadPrefab", sectionCid));
    var old = Save(section, sectionCid, Doc(section, "NetSectionPrefab", pieceCid));
    var piece = Save(pieceName, pieceCid, Doc(pieceName, "NetPiecePrefab", geometryCid, materialCid));
    var material = Save("OtherModMaterial", materialCid, Doc("OtherModMaterial", "MaterialPrefab"));
    var g = Path.Combine(game, "BridgeBuilder", pieceName + ".Geometry");
    Directory.CreateDirectory(Path.GetDirectoryName(g)!);
    File.WriteAllBytes(g, new byte[] { 0, 255, 17, 42 }); File.WriteAllText(g + ".cid", geometryCid);
    var unrelated = Save("Unrelated Bridge 3", new string('e', 32), Doc("Unrelated Bridge 3", "NetSectionPrefab"));
    Check(Run(game, new[] { ownerA }, backup, out var changed, out var error), error);
    Check(changed.SetEquals(new[] { ownerA }) && File.Exists(old), "migrate A; preserve old components still referenced by B");
    var newA = BridgeDependencyCopies.References(File.ReadAllBytes(a)).Single();
    Check(newA != sectionCid && File.ReadAllText(b).Contains(sectionCid), "private CID and unchanged other bridge");
    var renamedPiece = Path.Combine(game, "ImportedData", Expected(pieceName, ownerA), Expected(pieceName, ownerA) + ".Prefab");
    Check(File.ReadAllText(renamedPiece).Contains(materialCid), "preserve external material reference");
    Check(File.ReadAllBytes(Path.Combine(game, "ImportedData", ownerA,"Geometry", BridgeAssetInfo.ShortName(Expected(pieceName, ownerA),ownerA) + ".Geometry")).SequenceEqual(new byte[] {0,255,17,42}), "geometry byte preservation");
    Check(Run(game, new[] { ownerB }, Path.Combine(sandbox, "backupB"), out changed, out error), error);
    Check(!File.Exists(old) && !File.Exists(piece) && !File.Exists(g), "retire old files after last bridge migrates");
    Check(File.Exists(Path.Combine(sandbox, "backupB", "LegacyNames", "ImportedData", section, section + ".Prefab")), "old files backed up");
    Check(BridgeDependencyCopies.References(File.ReadAllBytes(b)).Single() != newA, "shared legacy source gets distinct per-bridge CID");
    Check(File.Exists(unrelated) && File.Exists(material), "unrelated assets preserved");
    var before = File.ReadAllBytes(a);
    Check(Run(game, new[] { ownerA, ownerB }, Path.Combine(sandbox, "again"), out changed, out error)
        && changed.Count == 0 && before.SequenceEqual(File.ReadAllBytes(a)), "idempotent second run");
    var ownerC = "b33333333-3333-3333-3333-333333333333";
    var c = Save(ownerC, new string('3', 32), Doc(ownerC, "RoadPrefab", sectionCid));
    var deps = Path.Combine(game, "ImportedData", ownerC + "_Dependencies");
    Directory.CreateDirectory(deps);
    File.WriteAllText(Path.Combine(deps, sectionCid + ".Prefab"), Doc(section, "NetSectionPrefab", pieceCid));
    File.WriteAllText(Path.Combine(deps, sectionCid + ".Prefab.cid"), sectionCid);
    File.WriteAllText(Path.Combine(deps, pieceCid + ".Prefab"), Doc(pieceName, "NetPiecePrefab", geometryCid));
    File.WriteAllText(Path.Combine(deps, pieceCid + ".Prefab.cid"), pieceCid);
    File.WriteAllBytes(Path.Combine(deps, geometryCid + ".Geometry"), new byte[] { 0, 255, 17, 42 });
    File.WriteAllText(Path.Combine(deps, geometryCid + ".Geometry.cid"), geometryCid);
    Check(Run(game, new[] { ownerC }, Path.Combine(sandbox, "backupC"), out changed, out error)
        && changed.Contains(ownerC) && !File.ReadAllText(c).Contains(sectionCid), "migrate CID-named snapshots without original files");
    Check(File.ReadAllBytes(Path.Combine(game,"ImportedData",ownerC,"Geometry",BridgeAssetInfo.ShortName(Expected(pieceName + " Geometry", ownerC),ownerC) + ".Geometry"))
        .SequenceEqual(new byte[] { 0, 255, 17, 42 }), "snapshot-only geometry gets an owned name without changing bytes");
    var shortGeometry = Path.Combine(game,"ImportedData",ownerA,"Geometry","Piece.Geometry");
    var ownedGeometry = Path.Combine(game,"ImportedData",ownerA,"Geometry",BridgeAssetInfo.ShortName(Expected(pieceName,ownerA),ownerA)+".Geometry");
    File.Move(ownedGeometry,shortGeometry); File.Move(ownedGeometry+".cid",shortGeometry+".cid");
    var shortCid = File.ReadAllText(shortGeometry+".cid");
    Check(Run(game,new[]{ownerA},Path.Combine(sandbox,"short-geometry"),out changed,out error)
        && changed.Count==0 && File.ReadAllText(shortGeometry+".cid")==shortCid,
        "short geometry filename is already owned; no new CID or legacy reconversion");
    var ownerD = "b44444444-4444-4444-4444-444444444444";
    var goodCid = new string('8', 32); var badCid = new string('9', 32);
    var leafCid = new string('f', 32);
    Save(ownerD, new string('4', 32), Doc(ownerD, "RoadPrefab", goodCid));
    var good = Save(ownerD + "-Correct", goodCid, Doc(ownerD + "-Correct", "NetSectionPrefab", badCid, leafCid));
    var bad = Save("Cable without UUID", badCid, Doc("Cable without UUID", "NetPiecePrefab"));
    var leaf = Save(ownerD + "-Leaf", leafCid, Doc(ownerD + "-Leaf", "NetPiecePrefab"));
    var leafBefore = File.ReadAllBytes(leaf);
    Check(Run(game, new[] { ownerD }, Path.Combine(sandbox, "backupD"), out changed, out error), error);
    Check(File.ReadAllText(good).Contains(ownerD + "-Correct") && File.ReadAllText(good + ".cid") == goodCid
        && !File.ReadAllText(good).Contains(badCid) && !File.Exists(bad), "correctly named parent keeps name/CID while unnamed child migrates");
    Check(leafBefore.SequenceEqual(File.ReadAllBytes(leaf)) && File.ReadAllText(leaf + ".cid") == leafCid,
        "correctly named leaf remains byte-identical");
    // Production startup route: start at one bridge, resolve only its exact forward CIDs.
    var ownerE="b55555555-5555-5555-5555-555555555555";
    var ecid=new string('5',32); var legacyCid=new string('6',32);
    var eroot=Save(ownerE,ecid,Doc(ownerE,"RoadPrefab",legacyCid));
    var esource=Save("Shared legacy exact",legacyCid,Doc("Shared legacy exact","NetSectionPrefab"));
    var paths=new HashSet<string>{eroot,eroot+".cid"}; int lookups=0;
    Check(BridgeLegacyNames.Run(game,new[]{ownerE},Path.Combine(sandbox,"exact"),out changed,out error,
        name=>Path.Combine("ImportedData",name,name+".Prefab"),new[]{eroot},cid=>{lookups++;return cid==legacyCid?esource:null;},paths),error);
    Check(changed.Contains(ownerE)&&lookups==1&&!File.ReadAllText(eroot).Contains(legacyCid)
        &&File.Exists(esource)&&File.Exists(esource+".cid"),"exact closure migrated; shared unowned source retained without reverse consumer scan");
    Check(paths.Any(p=>p.Contains("Shared-"+ownerE)),"migration reports newly written owner paths for same-pass layout");
    // Another owner supplies a legacy component; source is read but never retired.
    var ownerF="b66666666-6666-4666-8666-666666666666";
    var fc=new string('7',32);var fr=Save(ownerF,new string('0',32),Doc(ownerF,"RoadPrefab",fc));
    var foreign=Path.Combine(game,"ImportedData",ownerB,"Dependencies",fc+".Prefab");
    Directory.CreateDirectory(Path.GetDirectoryName(foreign)!);File.WriteAllText(foreign,Doc("Old shared section","NetSectionPrefab"));File.WriteAllText(foreign+".cid",fc);
    var foreignBytes=File.ReadAllBytes(foreign);
    Check(BridgeLegacyNames.Run(game,new[]{ownerF},Path.Combine(sandbox,"foreign"),out changed,out error,
        name=>Path.Combine("ImportedData",name,name+".Prefab"),new[]{fr},cid=>cid==fc?foreign:null),error);
    Check(changed.Contains(ownerF)&&!File.ReadAllText(fr).Contains(fc)&&File.ReadAllBytes(foreign).SequenceEqual(foreignBytes),"foreign legacy source can seed private copy and remains untouched");
    var ownerG="b77777777-7777-4777-8777-777777777777";
    var gc=new string('a',31)+"1";var gr=Save(ownerG,new string('a',31)+"2",Doc(ownerG,"RoadPrefab",gc));
    var named=Save(ownerB+" Named",gc,Doc(ownerB+" Named","NetSectionPrefab"));
    Check(BridgeLegacyNames.Run(game,new[]{ownerG},Path.Combine(sandbox,"foreign-named"),out changed,out error,
        name=>Path.Combine("ImportedData",name,name+".Prefab"),new[]{gr},cid=>cid==gc?named:null)
        &&changed.Count==0&&File.ReadAllText(gr).Contains(gc)&&File.Exists(named),"UUID-named foreign input remains ordinary snapshot, not legacy rename mutation");
    // Current external dependency snapshots have original names, including names
    // without a bridge UUID. They are independent from the legacy cases above.
    var ownerH = "b" + Guid.NewGuid();
    string current = Path.Combine(game, "ImportedData", ownerH);
    string nativeRoot = Path.Combine(current, "Prefabs", "Bridge.Prefab");
    string snapshots = Path.Combine(current, "Dependencies");
    Directory.CreateDirectory(snapshots);
    Directory.CreateDirectory(Path.GetDirectoryName(nativeRoot)!);
    const string sid = "e4ae3269ca164009fd1698e5b64ae94d", pid = "1a359b4be7e83676fef1ed61f29d6e4d";
    string sidPath = Path.Combine(snapshots, sid + ".Prefab"), pidPath = Path.Combine(snapshots, pid + ".Prefab");
    File.WriteAllText(nativeRoot, Doc(ownerH, "RoadPrefab", sid));
    File.WriteAllText(nativeRoot + ".cid", new string('4', 31) + '2');
    File.WriteAllText(sidPath, Doc("BXP Train Median 2", "NetSectionPrefab", pid));
    File.WriteAllText(sidPath + ".cid", sid);
    File.WriteAllText(pidPath, Doc("BXP Train Median Middle Piece 2", "NetPiecePrefab"));
    File.WriteAllText(pidPath + ".cid", pid);
    var originals = Directory.GetFiles(current, "*", SearchOption.AllDirectories).ToDictionary(file => file, File.ReadAllBytes);
    bool Same() => originals.All(item => File.Exists(item.Key) && File.ReadAllBytes(item.Key).SequenceEqual(item.Value))
        && Directory.GetFiles(current, "*", SearchOption.AllDirectories).Length == originals.Count;
    bool uncertain = false;
    bool Migrate() => BridgeLegacyNames.Run(game, new[] { ownerH }, Path.Combine(sandbox,"native"), out changed, out error,
        name => Path.Combine("ImportedData", ownerH, "Prefabs", name + ".Prefab"), new[] { nativeRoot },
        _ => throw new Exception("Global lookup selected a shadowing section"), null, () => uncertain = true);
    Check(Migrate() && changed.Count == 0 && Migrate() && changed.Count == 0 && !uncertain && Same(),
        "current text section and piece retain source bytes, sidecars, names and references across two inspections");
    using (var hold = new FileStream(nativeRoot, FileMode.Open, FileAccess.Read, FileShare.None))
        Check(!Migrate() && uncertain, "locked legacy migration input remains retryable");
    Check(Same(), "failed name inspection leaves files untouched");
    if (OperatingSystem.IsWindows())
    {
        // The root has already been repointed when deletion of this sidecar fails.
        var blockedOwner = "b" + Guid.NewGuid();
        string blockedCid = Guid.NewGuid().ToString("N");
        var blockedRoot = Save(blockedOwner, Guid.NewGuid().ToString("N"), Doc(blockedOwner, "RoadPrefab", blockedCid));
        var blockedSection = Path.Combine(Path.GetDirectoryName(blockedRoot)!, "Historical.Prefab");
        File.WriteAllText(blockedSection, Doc("Old section", "NetSectionPrefab"));
        File.WriteAllText(blockedSection + ".cid", blockedCid);
        var rootBefore = File.ReadAllBytes(blockedRoot);
        var sectionBefore = File.ReadAllBytes(blockedSection);
        bool aliasBlocked = false;
        Check(!BridgeLegacyNames.Run(game, new[] { blockedOwner }, game, out changed, out error,
            name => Path.Combine("ImportedData", blockedOwner, name + ".Prefab"),
            new[] { blockedRoot }, cid => cid == blockedCid ? blockedSection : null, null, () => aliasBlocked = true)
            && aliasBlocked && changed.Count == 0 && rootBefore.SequenceEqual(File.ReadAllBytes(blockedRoot)),
            "unsafe backup location cannot authorize owner retirement");
        bool retry = false;
        using (var hold = new FileStream(blockedSection + ".cid", FileMode.Open, FileAccess.Read, FileShare.Read))
            Check(!BridgeLegacyNames.Run(game, new[] { blockedOwner }, Path.Combine(sandbox, "blocked-retire"),
                out changed, out error, name => Path.Combine("ImportedData", blockedOwner, name + ".Prefab"),
                new[] { blockedRoot }, cid => cid == blockedCid ? blockedSection : null, null, () => retry = true)
                && retry && changed.Count == 0, "late sidecar lock prevents legacy migration");
        Check(rootBefore.SequenceEqual(File.ReadAllBytes(blockedRoot)) && sectionBefore.SequenceEqual(File.ReadAllBytes(blockedSection))
            && File.ReadAllText(blockedSection + ".cid") == blockedCid && Directory.GetFiles(Path.GetDirectoryName(blockedRoot)!).Length == 4,
            "rollback restores deleted payload and incoming root reference, removing only newly created files");
    }
    // Destination collision must fail before touching the bridge or legacy source.
    File.WriteAllText(a, Doc(ownerA, "RoadPrefab", sectionCid));
    old = Save(section, sectionCid, Doc(section, "NetSectionPrefab"));
    before = File.ReadAllBytes(a);
    Check(!Run(game, new[] { ownerA }, Path.Combine(sandbox, "collision"), out _, out error)
        && error.Contains("destination exists") && before.SequenceEqual(File.ReadAllBytes(a)) && File.Exists(old), "collision preserves original files");
}
finally { Directory.Delete(sandbox, true); }
