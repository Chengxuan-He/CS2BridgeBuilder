using BridgeBuilder.Runtime;
using System.Text;

if (args.Length == 3 && args[0] == "--saved-owners")
{
    SavedOwnerLayoutCheck.Run(args[1], args[2]); return;
}

var sandbox = Path.Combine(Path.GetTempPath(), "BBLayout-" + Guid.NewGuid().ToString("N"));
var game = Path.Combine(sandbox, "game");
var backup = Path.Combine(sandbox, "backup");
const string owner = "b8a73af23-ea53-4b61-8e0b-12bae69355e2";
string PrefabPath(string name) => Path.Combine(BridgeAssetInfo.OwnedDirectory(owner, "Prefabs"), (name == owner ? "Bridge" : BridgeAssetInfo.ShortName(name, owner)) + ".Prefab");
string Save(string relative, byte[] bytes)
{
    var path = Path.Combine(game, relative);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllBytes(path, bytes);
    File.WriteAllBytes(path + ".cid", Encoding.UTF8.GetBytes(new string('a', 32) + "\r\n"));
    return path;
}
byte[] Doc(string name) => Encoding.UTF8.GetBytes("{\"$type\":\"0|Game.Prefabs.RoadPrefab, Game\",\"name\":\"" + name + "\",\"version\":17}");
void Check(bool ok, string message) { if (!ok) throw new Exception(message); Console.WriteLine("PASS " + message); }
try
{
    var odin = """
        {"$id":0,"$type":"0|Game.Prefabs.RenderPrefab, Game","name":"moving",
         "position":{"$type":"1|UnityEngine.Vector3, UnityEngine.CoreModule",0,6.62,-81.3},
         "rotation":{"$type":"2|UnityEngine.Quaternion, UnityEngine.CoreModule",0,0,0,1},
         "anonymous":{"$type":"3|Example", "literal", {"nested":true}},
         "reference":$fstrref:"CID:0123456789abcdef0123456789abcdef"}
        """;
    Check(BridgeSerializedReferences.TryRead(odin, out var indexed) && indexed.Name == "moving",
        "Odin typed anonymous values retain following fields and references");
    Check(!BridgeSerializedReferences.TryRead(odin[..^2], out _), "truncated Odin still fails");
    var source = Save(Path.Combine("ImportedData", "old-" + owner, owner + ".Prefab"), Doc(owner));
    var deckName = owner + " Lower Road";
    var deck = Save(Path.Combine("ImportedData", "old-" + owner, "nested", deckName + ".Prefab"), Doc(deckName));
    var geometry = Save(Path.Combine("ImportedData", "old-" + owner, owner + " Mesh.Geometry"), new byte[] { 0, 255, 17, 42 });
    var external = Save(Path.Combine("ImportedData", owner + "_Dependencies", new string('f', 32) + ".Prefab"), Doc("External original"));
    var cacheRelative = Path.Combine(new string('e', 32), "TS512_MB3.MidMips");
    var dependencyCache = Save(Path.Combine("ImportedData", owner + "_Dependencies", cacheRelative), new byte[]{1,2,3,4});
    var cacheSidecar = File.ReadAllBytes(dependencyCache + ".cid");
    var other = Save(Path.Combine("ImportedData", "Other", "Other.Prefab"), Doc("Other"));
    var before = File.ReadAllBytes(source); var cid = File.ReadAllBytes(source + ".cid");
    var target = Path.Combine(game, PrefabPath(owner));
    BridgeFileAccess.BlockOwner(owner);
    try
    {
        bool deferred = false;
        Check(!BridgeAssetLayout.Run(game, new[] { owner }, backup, PrefabPath, out var pending, out _,
                unconfirmed: () => deferred = true)
            && deferred && pending.Count == 0 && !Directory.Exists(backup) && !File.Exists(target)
            && File.ReadAllBytes(source).SequenceEqual(before) && File.ReadAllBytes(source + ".cid").SequenceEqual(cid),
            "unresolved mapping defers layout without marking data corrupt or creating a backup");
    }
    finally { BridgeFileAccess.ResetBlockedOwners(); }
    Check(BridgeAssetLayout.Run(game, new[] { owner }, backup, PrefabPath, out var changed, out var error), error);
    Check(changed.SetEquals(new[] { owner }) && File.Exists(target) && !File.Exists(source), "root uses new-generation directory and filename");
    Check(File.ReadAllBytes(target).SequenceEqual(before) && File.ReadAllBytes(target + ".cid").SequenceEqual(cid), "root name/UUID, CID sidecar, version and payload byte-identical");
    Check(File.Exists(Path.Combine(game, PrefabPath(deckName))) && !File.Exists(deck), "nested deck uses the same layout");
    Check(File.ReadAllBytes(Path.Combine(game, "ImportedData", owner, "Geometry", "Mesh.Geometry")).SequenceEqual(new byte[] {0,255,17,42}) && !File.Exists(geometry), "geometry moved without data changes");
    Check(File.Exists(Path.Combine(game,"ImportedData",owner,"Dependencies",Path.GetFileName(external))) && !File.Exists(external) && File.Exists(other), "CID snapshots moved unchanged; unrelated assets untouched");
    var migratedCache = Path.Combine(game,"ImportedData",owner,"Dependencies",cacheRelative);
    Check(File.ReadAllBytes(migratedCache).SequenceEqual(new byte[]{1,2,3,4})
        && File.ReadAllBytes(migratedCache+".cid").SequenceEqual(cacheSidecar) && !File.Exists(dependencyCache),
        "native cache CID directory and tag-bearing filename migrate unchanged");
    Check(File.ReadAllBytes(Path.Combine(backup, "Layout", "ImportedData", "old-" + owner, owner + ".Prefab")).SequenceEqual(before), "original bytes backed up outside active asset tree");
    Check(BridgeAssetLayout.Run(game, new[] { owner }, backup, PrefabPath, out changed, out error) && changed.Count == 0, "second pass is read-only and idempotent");
    bool unconfirmed=false;
    foreach (var value in new[] { "", "01234567", new string('0',32), new string('e',32) })
    {
        File.WriteAllText(target + ".cid",value);
        unconfirmed=false;
        Check(!BridgeAssetLayout.Run(game,new[]{owner},backup,PrefabPath,out changed,out error,
            unconfirmed:()=>unconfirmed=true, matchesIdentity:(file,id)=>file!=Path.GetFullPath(target) || id==new string('a',32))
            && unconfirmed && changed.Count==0 && File.ReadAllText(target+".cid")==value,
            "unconfirmed current root identity preserves every file, length=" + value.Length);
    }
    File.WriteAllBytes(target+".cid",cid);
    unconfirmed=false;
    using (File.Open(target + ".cid", FileMode.Open, FileAccess.Read, FileShare.None))
        Check(!BridgeAssetLayout.Run(game,new[]{owner},backup,PrefabPath,out changed,out error,unconfirmed:()=>unconfirmed=true)
            && unconfirmed && changed.Count==0 && File.Exists(target),"A locked current root sidecar is retryable");
    Check(BridgeAssetLayout.Run(game,new[]{owner},backup,PrefabPath,out changed,out error)
        && changed.Count==0 && File.ReadAllBytes(target).SequenceEqual(before)
        && File.ReadAllBytes(target+".cid").SequenceEqual(cid),"An unlocked pair is unchanged on retry");
    unconfirmed=false;
    var lodName = owner + " Fixed Base 0 LOD1";
    var oldLod = Save(Path.Combine("ImportedData", owner + " Fixed Base 0", lodName + ".Prefab"), Doc(lodName));
    var lodBytes = File.ReadAllBytes(oldLod);
    Check(BridgeAssetLayout.Run(game, new[] { owner }, Path.Combine(sandbox, "lod-backup"), PrefabPath, out changed, out error), error);
    Check(File.ReadAllBytes(Path.Combine(game, PrefabPath(lodName))).SequenceEqual(lodBytes)
        && !Directory.Exists(Path.GetDirectoryName(oldLod)), "grouped LOD moves to flat Prefabs unchanged");
    var duplicate = Save(Path.Combine("ImportedData", "old-" + owner, owner + ".Prefab"), Doc(owner));
    Check(BridgeAssetLayout.Run(game, new[] { owner }, Path.Combine(sandbox,"duplicate"), PrefabPath, out changed,out error)
        && !File.Exists(duplicate) && File.ReadAllBytes(target).SequenceEqual(before), "identical payload and CID deduplicate after backup");
    source = Save(Path.Combine("ImportedData", "old-" + owner, owner + ".Prefab"), Doc(owner));
    File.WriteAllText(source + ".cid", new string('b',32));
    Check(!BridgeAssetLayout.Run(game, new[] { owner }, Path.Combine(sandbox, "collision"), PrefabPath, out changed, out error,unconfirmed:()=>unconfirmed=true)
        && !unconfirmed && error.Contains("already exists") && changed.Count == 0 && File.Exists(source)
        && File.ReadAllBytes(target).SequenceEqual(before), "CID conflict preserves both assets");
    File.Delete(source); File.Delete(source + ".cid");
    var vt = Save(Path.Combine("StreamingData~","VT",owner + " Road Surface.VTSurface"), new byte[]{1,2,3});
    var mip = Save(Path.Combine("BridgeBuilder",owner + " Road Surface","MidMipMapCache_128_3.MidMips"),new byte[]{4,5,6});
    var surface = Save(Path.Combine("BridgeBuilder",owner + " Road Surface.Surface"),new byte[]{7,8,9});
    var texture = Save(Path.Combine("BridgeBuilder",owner + " Road Surface.Texture"),new byte[]{9,8,7});
    var locale = Save(Path.Combine("ImportedData",owner,owner + "-en-US.loc"),new byte[]{3,2,1});
    var unknown = Save(Path.Combine("BridgeBuilder",owner + " Unknown.data"),new byte[]{5});
    Check(BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"vt"),PrefabPath,out changed,out error),error);
    Check(File.Exists(Path.Combine(game,"ImportedData",owner,"Appearance","VT","Road Surface.VTSurface"))
        && File.Exists(Path.Combine(game,"ImportedData",owner,"Appearance","MidMips",new string('a',32),"MidMipMapCache_128_3.MidMips"))
        && File.Exists(Path.Combine(game,"ImportedData",owner,"Appearance","Road Surface.Surface"))
        && File.Exists(Path.Combine(game,"ImportedData",owner,"Appearance","Road Surface.Texture"))
        && File.Exists(Path.Combine(game,"ImportedData",owner,"Locales","en-US.loc"))
        && File.Exists(unknown), "VT, mid-mip tag filename, appearance and locales migrate; unknown files retained");
    Check(BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"vt"),PrefabPath,out changed,out error) && changed.Count==0,
        "all categories idempotent");
    var nativeA=Save(Path.Combine("ImportedData",owner,"Appearance","MidMips",new string('1',32),"TS512_MB3.MidMips"),new byte[]{1});
    var nativeB=Save(Path.Combine("ImportedData",owner,"Appearance","MidMips",new string('2',32),"TS512_MB3.MidMips"),new byte[]{2});
    File.WriteAllText(nativeA+".cid",new string('b',32));File.WriteAllText(nativeB+".cid",new string('c',32));
    Check(BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"native-caches"),PrefabPath,out changed,out error),error);
    Check(File.ReadAllBytes(Path.Combine(game,"ImportedData",owner,"Appearance","MidMips",new string('b',32),"TS512_MB3.MidMips"))[0]==1
        && File.ReadAllBytes(Path.Combine(game,"ImportedData",owner,"Appearance","MidMips",new string('c',32),"TS512_MB3.MidMips"))[0]==2,
        "migration preserves separate same-tag caches under original cache CIDs");
    Check(BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"native-caches"),PrefabPath,out changed,out error)&&changed.Count==0,
        "CID-scoped owned cache migration is idempotent");
    var conflictingCache=Save(Path.Combine("BridgeBuilder",owner+" Runtime Cache","TS512_MB3.MidMips"),new byte[]{9});
    File.WriteAllText(conflictingCache+".cid",new string('b',32));
    Check(!BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"native-cache-conflict"),PrefabPath,out changed,out error)
        && File.ReadAllBytes(conflictingCache)[0]==9
        && File.ReadAllBytes(Path.Combine(game,"ImportedData",owner,"Appearance","MidMips",new string('b',32),"TS512_MB3.MidMips"))[0]==1,
        "same-CID cache conflict preserves both original payloads");
    File.Delete(conflictingCache);File.Delete(conflictingCache+".cid");
    Check(BridgeAssetInfo.IsDependencyPath(Path.Combine("ImportedData",owner,"Dependencies","x.Prefab"),owner)
        && !BridgeAssetInfo.IsDependencyPath(Path.Combine("ImportedData",owner+"_Dependencies","x.Prefab"),owner)
        && BridgeInspectionPaths.IsDependencyPath(Path.Combine("ImportedData",owner+"_Dependencies","x.Prefab"),owner),
        "old and new dependency provenance recognized");
    var embeddedName = "GoldenGateDouble-38_5-"+owner;
    var embedded = Save(Path.Combine("ImportedData",owner,"Prefabs",embeddedName+".Prefab"),Doc(embeddedName));
    var embeddedBytes=File.ReadAllBytes(embedded);var embeddedCid=File.ReadAllBytes(embedded+".cid");
    Check(BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"embedded"),PrefabPath,out changed,out error),error);
    var embeddedTarget=Path.Combine(game,"ImportedData",owner,"Prefabs","GoldenGateDouble-38_5.Prefab");
    Check(!File.Exists(embedded)&&File.ReadAllBytes(embeddedTarget).SequenceEqual(embeddedBytes)
        &&File.ReadAllBytes(embeddedTarget+".cid").SequenceEqual(embeddedCid),"UUID suffix removed in existing new-layout folder; serialized name and CID preserved");
    Check(BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"embedded"),PrefabPath,out changed,out error)&&changed.Count==0,"suffix migration is idempotent");
    var normal = BridgeFileAccess.EnumerateFiles(Path.Combine(game,"ImportedData",owner)).ToArray();
    var aliases = new HashSet<string>(normal,StringComparer.OrdinalIgnoreCase);
    foreach(string path in normal)
    {
        aliases.Add(path.Replace('\\','/')); aliases.Add(path.ToUpperInvariant()); aliases.Add(BridgeFileAccess.Native(path));
        aliases.Add(Path.Combine(Path.GetDirectoryName(path)!,".",Path.GetFileName(path)));
    }
    Check(BridgeAssetLayout.Run(BridgeFileAccess.Native(game),new[]{owner},Path.Combine(sandbox,"aliases"),PrefabPath,
        out changed,out error,aliases)&&changed.Count==0&&aliases.Count==normal.Length
        &&!Directory.Exists(Path.Combine(sandbox,"aliases")),"slash, case, dot and long-prefix aliases are one physical no-op; path inventory normalized");
    var competing=Save(Path.Combine("ImportedData","old-"+owner,"GoldenGateDouble-38_5"+owner+".Prefab"),Doc("GoldenGateDouble-38_5"+owner));
    Check(!BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"embedded-conflict"),PrefabPath,out changed,out error)
        &&error.Contains("already exists")&&File.Exists(competing)&&File.ReadAllBytes(embeddedTarget).SequenceEqual(embeddedBytes),"UUID removal collision preserves both differing payloads");
    File.Delete(competing);File.Delete(competing+".cid");
    var diskName = "Disk-"+owner+"_LOD2";
    var diskSource=Save(Path.Combine("ImportedData","old-"+owner,diskName+".Prefab"),Doc(owner+" Different internal name"));
    Check(BridgeAssetLayout.Run(game,new[]{owner},Path.Combine(sandbox,"disk-name"),PrefabPath,out changed,out error)
        &&File.Exists(Path.Combine(game,"ImportedData",owner,"Prefabs","DiskLOD2.Prefab")),"migration transforms disk filename, not serialized object name");
    var missing = Save(Path.Combine("ImportedData", "old-" + owner, "missing.Prefab"), Doc(owner + " Missing"));
    File.Delete(missing + ".cid");
    Check(!BridgeAssetLayout.Run(game, new[] { owner }, Path.Combine(sandbox, "missing"), PrefabPath, out _, out error)
        && error.Contains("Missing CID") && File.Exists(missing), "missing sidecar cannot create a new identity");
    File.Delete(missing);
    // Lock a later file: an earlier move must be rolled back after the IO failure.
    var first = Save(Path.Combine("ImportedData", "old-" + owner, owner+" First.Prefab"), Doc(owner + " First"));
    var locked = Save(Path.Combine("ImportedData", "old-" + owner, owner+" Second.Prefab"), Doc(owner + " Second"));
    using (var stream = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
        Check(!BridgeAssetLayout.Run(game, new[] { owner }, Path.Combine(sandbox, "locked"), PrefabPath, out changed, out error,unconfirmed:()=>unconfirmed=true)
            && unconfirmed && changed.Count == 0 && File.Exists(first) && File.Exists(first + ".cid") && File.Exists(locked)
            && !File.Exists(Path.Combine(game, PrefabPath(owner + " First"))), "failed move restores earlier moves without losing payload or CID");
}
finally
{
    var full = Path.GetFullPath(sandbox);
    if (full.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
        && Path.GetFileName(full).StartsWith("BBLayout-")) Directory.Delete(full, true);
}
