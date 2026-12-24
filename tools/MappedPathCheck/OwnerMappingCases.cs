using BridgeBuilder.Runtime;
using System.IO.Compression;

// Actual Windows directory junctions. Every source and destination is inside
// the same disposable test sandbox, including the simulated protected roots.
internal static class OwnerMappingCases
{
    internal static void Run(string sandbox, Action<string, string> link)
    {
        static string Dir(string path) => Directory.CreateDirectory(path).FullName;
        static bool Mapped(string path) => File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
            Console.WriteLine("PASS " + message);
        }
        static void Pair(string path, string data)
        {
            Dir(Path.GetDirectoryName(path)!);
            File.WriteAllText(path,data);
            File.WriteAllText(path+".cid",Guid.NewGuid().ToString("N"));
        }
        static void Root(string folder, string owner) =>
            Pair(Path.Combine(folder, "Prefabs", "Bridge.Prefab"),
                "{\"$type\":\"0|Game.Prefabs.RoadPrefab, Game\",\"name\":\""+owner+"\"}");
        static string Owner() => "b"+Guid.NewGuid();
        var messages = new List<string>();
        var canceled = new HashSet<string>();
        HashSet<string> Convert(string game) => BridgeOwnerMappings.Run(game, id =>
        {
            canceled.Add(id);
            BridgeZipExport.Invalidate(id);
        }, text => { messages.Add(text); Console.WriteLine(text); });

        string root = Dir(Path.Combine(sandbox,"startup"));
        string game = Dir(Path.Combine(root,"game"));
        string imported = Path.Combine(game,"ImportedData");
        var importedTarget = Dir(Path.Combine(root,"storage"));
        link(imported, importedTarget);
        string owner = Owner();
        string logical = Path.Combine(imported,owner);
        string physical = Dir(Path.Combine(root,"owners",owner));
        string appearance = Dir(Path.Combine(root,"surfaces"));
        Pair(Path.Combine(appearance,"Layer.Texture"),"texture");
        Pair(Path.Combine(appearance,"Parisian-0-LOD0 ImportedData_"+Owner()+"_Dependencies_"+Guid.NewGuid().ToString("N")+"_Surface.Surface"),"material");
        Root(physical,owner);
        link(Path.Combine(physical,"Appearance"),appearance);
        link(logical,physical);
        var live = Path.Combine(logical,"Appearance","Layer.Texture");
        var sidecar = File.ReadAllText(live+".cid");
        var original = File.ReadAllText(Path.Combine(physical,"Prefabs","Bridge.Prefab"));
        Check(Convert(game).SetEquals(new[]{owner}) && canceled.Contains(owner)
            && Mapped(imported) && !Mapped(logical) && !Mapped(Path.GetDirectoryName(live)!)
            && File.ReadAllText(live)=="texture" && File.ReadAllText(live+".cid")==sidecar
            && Mapped(Path.Combine(physical,"Appearance")) && File.Exists(Path.Combine(appearance,"Layer.Texture")),
            "mapped ancestor retained, owner and nested target detached without changing source mappings");
        Check(Convert(game).Count==0 && messages.Count==0, "repeated inspection leaves ordinary owners unchanged");
        var zip=Path.Combine(root,"normalized.zip");
        BridgeZipExport.Write(logical,zip,owner);
        using(var archive=ZipFile.OpenRead(zip))
            Check(archive.GetEntry(owner+"/Appearance/Layer.Texture")!=null,"ZIP accepts ordinary owner below a mapped ancestor");
        File.WriteAllText(live,"edited");
        BridgeDeletionIntent.Accept(game,owner);
        BridgeDeletionIntent.Cleanup(game,owner);
        Check(!Directory.Exists(logical) && Mapped(imported) && File.ReadAllText(Path.Combine(appearance,"Layer.Texture"))=="texture"
            && File.ReadAllText(Path.Combine(physical,"Prefabs","Bridge.Prefab"))==original,
            "edit and confirmed deletion after detachment leave both original targets intact");

        var good = Owner();
        var ordinary = Path.Combine(imported,good);
        Root(ordinary,good);
        var nested = Path.Combine(ordinary,"Geometry");
        var geometry = Dir(Path.Combine(root,"geometry"));
        Pair(Path.Combine(geometry,"mesh.Geometry"),"geometry");
        link(nested,geometry);
        var bad = Owner();
        var locked = Dir(Path.Combine(root,"locked"));
        var lockedRoot=Path.Combine(imported,bad);
        Root(locked,bad);
        link(lockedRoot,locked);
        var lockedFile=Path.Combine(locked,"Prefabs","Bridge.Prefab");
        using (var hold = File.Open(lockedFile,FileMode.Open,FileAccess.Read,FileShare.None))
            Check(Convert(game).SetEquals(new[]{good}) && !Mapped(nested) && Mapped(lockedRoot)
                && BridgeFileAccess.BlockedOwner(bad) && !BridgeFileAccess.BlockedOwner(good),
                "locked payload retained, independent nested conversion completes");
        Check(!Directory.EnumerateDirectories(imported,".bridgebuilder-local-*").Any()
            && Convert(game).Count==0 && Mapped(lockedRoot),"no partial copy, failed owner remains blocked in this session");
        Check(BridgeFileAccess.LogicalUnder(lockedFile, imported)==lockedFile,
            "reverse lookup never re-enters failed owner");
        bool refused=false;
        try { BridgeDeletionIntent.Accept(game,bad); } catch (BridgePathConflictException) { refused=true; }
        Check(refused && !File.Exists(Path.Combine(locked,BridgeDeletionIntent.Marker)),
            "blocked owner cannot authorize deletion into original target");
        BridgeFileAccess.ResetBlockedOwners();
        Check(Convert(game).SetEquals(new[]{bad}) && !Mapped(lockedRoot),"next startup retries resolved lock");

        var tombstone = Owner();
        var hidden = Dir(Path.Combine(root,"hidden"));
        Root(hidden,tombstone);
        File.WriteAllText(Path.Combine(hidden,BridgeDeletionIntent.Marker),"");
        link(Path.Combine(imported,tombstone),hidden);
        Check(Convert(game).Contains(tombstone) && BridgeDeletionIntent.Contains(game,tombstone)
            && File.Exists(Path.Combine(hidden,BridgeDeletionIntent.Marker)), "existing exclusion survives conversion without revival");
        refused=false;
        try { BridgeDeletionIntent.Cleanup(game,tombstone); } catch (IOException) { refused=true; }
        Check(refused && BridgeDeletionIntent.Contains(game,tombstone)
            && File.Exists(Path.Combine(imported,tombstone,"Prefabs","Bridge.Prefab")),
            "an old marker without matching identity remains pending after detachment");

        var shared=Dir(Path.Combine(root,"shared"));
        Pair(Path.Combine(shared,"same.Geometry"),"shared");
        var aliases=new[]{Owner(),Owner()};
        foreach(var alias in aliases)
        {
            Root(Path.Combine(imported,alias),alias);
            link(Path.Combine(imported,alias,"Geometry"),shared);
        }
        Check(Convert(game).Count==0 && aliases.All(BridgeFileAccess.BlockedOwner)
            && aliases.All(id=>Mapped(Path.Combine(imported,id,"Geometry"))),
            "anonymous shared target blocks both owners before the first change");

        var saveAlias=Dir(Path.Combine(root,"reverse-save"));
        Pair(Path.Combine(saveAlias,"private.Geometry"),"private");
        link(Path.Combine(game,"Saves",aliases[0]),saveAlias);
        var reverse=Owner();
        var route=Path.Combine(imported,reverse,"Geometry");
        link(route,saveAlias);
        Check(Convert(game).Count==0 && BridgeFileAccess.BlockedOwner(reverse) && Mapped(route),
            "blocked UUID does not hide an unrelated Saves mapping of the same name");

        var rolling=Owner();
        var rollRoot=Path.Combine(imported,rolling);
        Root(rollRoot,rolling);
        var left=Dir(Path.Combine(root,"roll-left"));
        var right=Dir(Path.Combine(root,"roll-right"));
        Pair(Path.Combine(left,"a.Texture"),"before");
        Pair(Path.Combine(right,"b.Geometry"),"after");
        link(Path.Combine(rollRoot,"Appearance"),left);
        link(Path.Combine(rollRoot,"Geometry"),right);
        var routes=Directory.GetDirectories(rollRoot).Where(Mapped).ToArray();
        using(var hold=BridgeFileAccess.CreateFileW(BridgeFileAccess.Native(routes[1]),0x80000000,3,IntPtr.Zero,3,0x02200000,IntPtr.Zero))
        {
            if(hold.IsInvalid)throw new IOException("Cannot lock the second junction");
            try { Convert(game); } catch(UnauthorizedAccessException) { }
        }
        Check(BridgeFileAccess.BlockedOwner(rolling) && routes.All(Mapped)
            && File.ReadAllText(Path.Combine(left,"a.Texture"))=="before"
            && File.ReadAllText(Path.Combine(right,"b.Geometry"))=="after"
            && !Directory.EnumerateDirectories(imported,".bridgebuilder-local-*").Any(),
            "failure while switching a second link restores the first link and removes temporary files");

        foreach (var kind in new[]{"saves", "other", "cycle", "mixed", "root", "foreign"})
        {
            var id=Owner();
            var entry=Path.Combine(imported,id);
            var target=kind switch
            {
                "saves" => Dir(Path.Combine(game,"Saves","account")),
                "other" => ordinary,
                "root" => game,
                _ => Dir(Path.Combine(root,kind))
            };
            if(kind=="foreign") Root(target,Owner());
            if(kind=="mixed")
            {
                Root(target,id);
                File.WriteAllText(Path.Combine(target,"save.cok"),"do not import");
            }
            if(kind=="cycle") link(Path.Combine(target,"Appearance"),target);
            link(entry,target);
            Check(Convert(game).Count==0 && Mapped(entry) && BridgeFileAccess.BlockedOwner(id)
                && Directory.Exists(target) && !File.Exists(Path.Combine(target,BridgeDeletionIntent.Marker)),
                kind+" target preserved without copying or marking");
        }
        string interrupted=Owner();
        Dir(Path.Combine(imported,".bridgebuilder-local-"+interrupted.Substring(1)+"~"));
        Check(Convert(game).Count==0 && BridgeFileAccess.BlockedOwner(interrupted),
            "an interrupted switch cannot silently become a fresh owner");
    }
}
