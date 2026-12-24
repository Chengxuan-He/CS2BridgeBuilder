using BridgeBuilder.Runtime;
using CS2Mods.Shared.Infrastructure;
using System.Diagnostics;
if(!OperatingSystem.IsWindows()){Console.WriteLine("SKIP Windows junction fixtures");return;}
var root=Path.GetFullPath(Path.Combine("work","mapped-check-"+Guid.NewGuid().ToString("N")));Directory.CreateDirectory(root);
Console.WriteLine("FIXTURE "+root);
string Dir(string p){Directory.CreateDirectory(p);return p;}
void Link(string p,string target){Dir(Path.GetDirectoryName(p)!);var start=new ProcessStartInfo("powershell.exe"){UseShellExecute=false,CreateNoWindow=true};foreach(var a in new[]{"-NoProfile","-NonInteractive","-EncodedCommand",Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes("$ErrorActionPreference='Stop'; New-Item -ItemType Junction -Path '"+p.Replace("'","''")+"' -Target '"+target.Replace("'","''")+"' | Out-Null"))})start.ArgumentList.Add(a);using var child=Process.Start(start)!;child.WaitForExit();if(child.ExitCode!=0)throw new Exception("junction creation");}
void Check(bool yes,string message){if(!yes)throw new Exception(message);Console.WriteLine("PASS "+message);}
void Reject(Action action, string message)
{
    try { action(); }
    catch (BridgePathConflictException error)
    {
        Check(ExportReport.FileFailure(error) == null &&
            ExportReport.FileFailure(new InvalidOperationException("save", error)) == null, message);
        return;
    }
    throw new Exception(message);
}
void ExpectIo(Action action, string message)
{
    try { action(); }
    catch (IOException error)
    {
        Check(ReferenceEquals(ExportReport.FileFailure(error), error), message);
        return;
    }
    throw new Exception(message);
}
var owner="b"+Guid.NewGuid();var other="b"+Guid.NewGuid();var game=Dir(Path.Combine(root,"game"));var imported=Dir(Path.Combine(game,"ImportedData"));
var mixed=Dir(Path.Combine(imported,owner+"-"+other));
var mixedFile=Path.Combine(mixed,"unchanged");
File.WriteAllText(mixedFile,"original");
Reject(() => BridgeFileAccess.RequireOwnerWrite(game, "invalid", new[]{mixedFile}), "invalid UUID is not a file failure");
Reject(() => BridgeFileAccess.RequireOwnerWrite(game, owner, new[]{Path.Combine(game, "Saves", owner)}),
    "forbidden namespace is not a file failure");
Reject(() => BridgeFileAccess.RequirePackWrite(game, ".."), "invalid pack name is not a file failure");
Reject(() => BridgeFileAccess.MovePayload(mixed, Path.Combine(mixed, "inside")),
    "recursive move blocked before any write");
Reject(() => BridgeFileAccess.MovePayload(mixedFile, mixed), "occupied destination blocked before any write");
using (File.Open(mixedFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
    ExpectIo(() => BridgeFileAccess.ReadText(mixedFile), "native read lock retains original file failure");
try
{
    BridgeFileAccess.ReadBytes(mixed);
    throw new Exception("Directory opened as a regular file");
}
catch (UnauthorizedAccessException denied)
{
    Check(BridgeFileAccess.RequiredPermission(denied) && ReferenceEquals(ExportReport.FileFailure(denied), denied),
        "native file access denial preserves the original permission error");
}
var security = new System.Security.SecurityException("restricted");
var fileDenial = new System.Security.SecurityException("restricted");
BridgeFileAccess.MarkPermission(fileDenial, "read", mixedFile);
Check(ExportReport.FileFailure(security) == null && ReferenceEquals(ExportReport.FileFailure(fileDenial), fileDenial),
    "only file-specific security denials trigger a file warning");
Reject(()=>BridgeFileAccess.RequireOwnerWrite(game,owner,new[]{mixedFile}),"mixed legacy owner path cannot authorize a write");
Reject(()=>BridgeFileAccess.RequireOwnerRemoval(game,other,new[]{mixed}),"second owner in a legacy name cannot authorize removal");
Check(File.ReadAllText(mixedFile)=="original","conflicting owner tokens preserve the original payload");
var a=Dir(Path.Combine(imported,owner));var payload=Dir(Path.Combine(root,"payload"));File.WriteAllText(Path.Combine(payload,"data"),"same");Link(Path.Combine(a,"Appearance"),payload);Link(Path.Combine(a,"second"),payload);
Check(BridgeFileAccess.LogicalUnder(Path.Combine(payload,"data"),Path.Combine(a,"Appearance"))==Path.Combine(a,"Appearance","data"),"known logical scope resolves native physical path");
Reject(() => BridgeFileAccess.LogicalUnder(Path.Combine(payload, "data"), imported),
    "ambiguous reverse mapping is not a file failure");
var backup=Path.Combine(root,"backup");
Reject(()=>BridgeFileAccess.MovePayload(a,backup),"retirement refuses a late nested mapping");
Reject(()=>BridgeFileAccess.DeletePayload(a),"physical deletion refuses a late nested mapping");
Check(!Directory.Exists(backup) && File.ReadAllText(Path.Combine(payload,"data"))=="same","duplicate targets retained without any mutation");
Directory.Delete(Path.Combine(a,"Appearance"));Directory.Delete(Path.Combine(a,"second"));
a=Dir(Path.Combine(imported,owner));var b=Dir(Path.Combine(imported,other));File.WriteAllText(Path.Combine(b,"keep"),"other");Link(Path.Combine(a,"Appearance"),b);Reject(()=>BridgeRemovalFiles.Clear(game,owner),"other owner alias rejected before removal");Check(File.Exists(Path.Combine(b,"keep")),"other owner bytes preserved");Directory.Delete(Path.Combine(a,"Appearance"));
var shared=Dir(Path.Combine(root,"shared-anonymous-payload"));File.WriteAllText(Path.Combine(shared,"keep"),"shared");
Link(Path.Combine(a,"Appearance"),shared);Link(Path.Combine(b,"Appearance"),shared);
Reject(()=>BridgeRemovalFiles.Clear(game,owner),"shared anonymous mapped boundary rejected before deletion");
Check(File.ReadAllText(Path.Combine(b,"Appearance","keep"))=="shared"&&Directory.Exists(a),"shared target and both owner namespaces preserved");
Check(BridgeFileAccess.WithinAssetStorage(Path.Combine(shared,"backup"),game),"backup alias inside unselected mapped owner rejected");
var unrelatedCache=Dir(Path.Combine(game,"unrelated-cache"));Link(Path.Combine(unrelatedCache,"cycle"),unrelatedCache);
Check(!BridgeFileAccess.WithinAssetStorage(Path.Combine(root,"valid-independent-backup"),game),"unrelated game cache cycle does not reject independent backup");
Directory.Delete(Path.Combine(a,"Appearance"));Directory.Delete(Path.Combine(b,"Appearance"));
var otherPayload=Dir(Path.Combine(root,"unselected-private-payload"));File.WriteAllText(Path.Combine(otherPayload,"keep"),"other");Link(Path.Combine(b,"Appearance"),otherPayload);
File.WriteAllText(Path.Combine(a,"selected"),"selected");var direct=BridgeDiskAudit.ForMemoryFailures(game,new Dictionary<string,string>{{owner,"fixture"}},new[]{a});
Check(!direct.RetireFiles(new HashSet<string>{owner},Path.Combine(otherPayload,"direct-backup"),out _)&&!direct.Changed&&File.Exists(Path.Combine(a,"selected"))&&!Directory.Exists(Path.Combine(otherPayload,"direct-backup")),"direct retirement rejects backup in unselected mapped owner before writes");
Directory.Delete(Path.Combine(b,"Appearance"));

Link(Path.Combine(a,"cycle"),a);
Reject(()=>BridgeFileAccess.EnumerateFiles(a).ToArray(),"asset and prepared-material walkers reject ancestor cycles");
Reject(()=>BridgeRemovalFiles.Clear(game,owner),"cycle rejected before deletion");Directory.Delete(Path.Combine(a,"cycle"));
Dir(Path.Combine(a,"Prefabs"));
File.WriteAllText(Path.Combine(a,"Prefabs","Bridge.Prefab"),"fixture");
File.WriteAllText(Path.Combine(a,"Prefabs","Bridge.Prefab.cid"),Guid.NewGuid().ToString("N"));
var mapped=Dir(Path.Combine(root,"zip-payload"));File.WriteAllText(Path.Combine(mapped,"data"),"zip");Link(Path.Combine(a,"Appearance"),mapped);
foreach(var zip in new[]{Path.Combine(root,"export.zip"),Path.Combine(mapped,"bad.zip")})
{
    bool refused=false;
    try { BridgeZipExport.Write(a,zip,owner); } catch(OperationCanceledException){refused=true;}
    Check(refused && !File.Exists(zip),"ZIP rejects active owner mappings before publication");
}
var audit=BridgeDiskAudit.ForMemoryFailures(game,new Dictionary<string,string>{{owner,"fixture"}},new[]{a});Check(!audit.RetireFiles(new HashSet<string>{owner},Path.Combine(mapped,"backup"),out _)&&!audit.Changed&&File.Exists(Path.Combine(mapped,"data")),"backup alias rejected without mutation or restart");
Reject(()=>BridgeDeletionIntent.Accept(game,owner),"late nested mapping blocks confirmation before any marker");
Check(!File.Exists(Path.Combine(a,BridgeDeletionIntent.Marker))&&File.Exists(Path.Combine(mapped,"data")),"unconfirmed mapping retains all original bytes");
Directory.Delete(Path.Combine(a,"Appearance"));
BridgeDeletionIntent.Accept(game,owner);BridgeDeletionIntent.Cleanup(game,owner);
Check(Directory.Exists(mapped)&&!Directory.Exists(a)&&Directory.Exists(imported),"deletion preserves both former target and ancestor");
BridgeRemovalFiles.Clear(game,owner);Check(Directory.Exists(b),"repeated deletion preserves unrelated owner");
var lockSource=Dir(Path.Combine(root,"locked-source"));var lockPayload=Dir(Path.Combine(root,"locked-target"));var locked=Path.Combine(lockPayload,"locked");File.WriteAllText(locked,"keep");Link(Path.Combine(lockSource,"nested"),lockPayload);
using (var stream = new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
    ExpectIo(() => BridgeFileAccess.MovePayload(lockSource, Path.Combine(root,"partial-backup")),
        "copy failure preserves source before deletion");
Check(File.Exists(locked)&&Directory.Exists(lockSource),"failed copy retains all source payload");
var retry=Dir(Path.Combine(imported,owner));var gone=Dir(Path.Combine(root,"gone"));Link(Path.Combine(retry,"dangling"),gone);Directory.Delete(gone);
Reject(()=>BridgeRemovalFiles.Clear(game,owner),"dangling junction requires inspection");
Directory.Delete(Path.Combine(retry,"dangling"));BridgeRemovalFiles.Clear(game,owner);
Check(!Directory.Exists(retry),"cleanup completes after dangling mapping is removed");

// Each failure uses a fresh, disposable game root. Exercise confirmation, direct disk
// retirement, fallback deletion and the same preflight used by native file edits.
void Conflict(string name, string relative, bool reverse = false, bool external = false)
{
    var sandbox = Dir(Path.Combine(root, name));
    var storage = Dir(Path.Combine(sandbox, "game"));
    var selected = Dir(Path.Combine(storage, "ImportedData", owner));
    var route = Path.Combine(selected, "Textures");
    var otherRoute = Path.Combine(storage, relative);
    var target = Dir(reverse ? route : external ? Path.Combine(sandbox, "relocated") : otherRoute);
    if (!reverse) Link(route, target);
    if (reverse || external) Link(otherRoute, target);
    var sentinel = Path.Combine(target, "keep.Prefab");
    File.WriteAllText(sentinel, "BEFORE");
    var local = Path.Combine(selected, "first.Prefab");
    File.WriteAllText(local, "unchanged");
    var flat = Path.Combine(storage, "ImportedData", owner + "-flat.Prefab");
    File.WriteAllText(flat, "legacy");
    Reject(() => BridgeDeletionIntent.Accept(storage, owner), name + " blocks durable intent");
    Reject(() => BridgeFileAccess.RequireOwnerWrite(storage, owner, new[] { local, Path.Combine(route, "new.loc") }),
        name + " blocks writing through a mapped parent");
    var plan = BridgeDiskAudit.ForMemoryFailures(storage, new Dictionary<string,string>{{owner,"fixture"}}, new[]{flat, local});
    var owners = new HashSet<string>{owner};
    var recovery = Path.Combine(sandbox, "backup");
    Check(!plan.RetireFiles(owners, recovery, out _) && !plan.DeleteFiles(owners, out _) && !plan.Changed
        && !Directory.Exists(recovery) && !BridgeDeletionIntent.Contains(storage, owner)
        && File.ReadAllText(sentinel) == "BEFORE" && File.ReadAllText(local) == "unchanged" && File.ReadAllText(flat) == "legacy",
        name + " protects every path before the first move or deletion");
    if (external || reverse)
        Check(BridgeFileAccess.WithinAssetStorage(Path.Combine(target, "restore"), storage), name + " blocks a backup into mapped game storage");
}
Conflict("unrelated road", Path.Combine("ImportedData", "OtherRoad", "Textures"));
Conflict("other mod", Path.Combine("ModsSettings", "OtherMod"));
Conflict("other bridge", Path.Combine("ImportedData", other, "Locales"));
Conflict("ordinary save", Path.Combine("Saves", "Player"));
Conflict("reverse save", "Saves", reverse:true);
Conflict("external road", Path.Combine("ImportedData", "OtherRoad", "Textures"), external:true);
Conflict("external mod", Path.Combine("ModsSettings", "OtherMod"), external:true);
Conflict("external save", Path.Combine("Saves", "Player"), external:true);

var own = Dir(Path.Combine(imported, owner));
var localeTarget = Dir(Path.Combine(root, "private locales"));
var locales = Path.Combine(own, "Locales");
Link(locales, localeTarget);
var output = Path.Combine(locales, "en-US.loc");
Reject(() => BridgeFileAccess.RequireOwnerWrite(game, owner, new[]{output, output + ".cid"}), "late locale mapping cannot authorize a write");
Reject(() => BridgeFileAccess.RequireOwnerWrite(game, owner, new[]{Path.Combine(localeTarget,"fr-FR.loc")}), "physical alias cannot authorize a write");
Check(!File.Exists(output), "late locale mapping leaves the target alone");
Reject(() => BridgeFileAccess.RequireOwnerWrite(game, owner, new[]{Path.Combine(b, owner + ".Prefab")}),
    "UUID substring in another owner's filename is insufficient");
Directory.Delete(locales);
Link(locales, imported);
Reject(() => BridgeFileAccess.RequireOwnerWrite(game, owner, new[]{output}), "mapped parent cannot create a file directly in the shared root");
Directory.Delete(locales);
BridgeDeletionIntent.Accept(game, owner);
Link(locales, b);
Reject(() => BridgeDeletionIntent.Cleanup(game, owner), "re-check mapping changed after confirmation");
Check(File.Exists(Path.Combine(own, BridgeDeletionIntent.Marker)) && File.Exists(Path.Combine(b, "keep")),
    "failed verification retains marker and other bridge");
Directory.Delete(locales);
BridgeDeletionIntent.Cleanup(game, owner);
Check(!Directory.Exists(own), "retry after resolving the collision completes");

var stateGame = Dir(Path.Combine(root, "state"));
var records = Dir(Path.Combine(stateGame, "Saves", "account"));
Link(BridgeDeletionIntent.Ledger(stateGame), records);
Reject(() => BridgeDeletionIntent.Accept(stateGame, owner), "map-only consent ledger cannot target Saves");
Check(!Directory.EnumerateFileSystemEntries(records).Any(), "ledger check precedes map-only record creation");
var splitGame = Dir(Path.Combine(root, "mixed backup"));
var primary = Dir(Path.Combine(splitGame, "ImportedData", owner));
var legacy = Path.Combine(Dir(Path.Combine(splitGame, "BridgeBuilder")), owner + ".Geometry");
var mixedBackup = Dir(Path.Combine(root, "mixed destination"));
var saveFolder = Dir(Path.Combine(splitGame, "Saves"));
File.WriteAllText(legacy, "legacy");
File.WriteAllText(Path.Combine(primary, "primary"), "primary");
Link(Path.Combine(mixedBackup, "BridgeBuilder"), saveFolder);
var split = BridgeDiskAudit.ForMemoryFailures(splitGame, new Dictionary<string,string>{{owner,"test"}}, new[]{primary, legacy});
Check(!split.RetireFiles(new HashSet<string>{owner}, mixedBackup, out _) && !split.Changed
    && Directory.Exists(primary) && File.Exists(legacy) && !Directory.EnumerateFileSystemEntries(saveFolder).Any(),
    "unsafe legacy backup subdirectory prevents moving even the first source");
OwnerMappingCases.Run(root, Link);
RetainedMappingCases.Run(root, Link, Check, Reject);
RecoveryCopyCases.Run(root, Link, Check);
Console.WriteLine("PASS fixture retained for audit; no live assets touched");
