using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using System.Text;
static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
var owner="b"+Guid.NewGuid();
UnityEngine.Application.persistentDataPath=Path.Combine(Path.GetTempPath(),"BridgeSourceCheck-"+Guid.NewGuid());
var a=new string('a',32); var b=new string('b',32);
var stale=new AssetData(a,()=>throw new DirectoryNotFoundException("deleted bridge directory"));
var missing=new AssetData(a,()=>throw new FileNotFoundException("missing copy"));
var parentText = "{\"$type\":\"0|Test, Game\",\"child\":\"CID:" + b + "\"}";
var childText = "{\"$type\":\"0|Child, Game\",\"name\":\"child\"}";
var original=new AssetData(a,()=>new MemoryStream(Encoding.UTF8.GetBytes(parentText)));
var second=new AssetData(b,()=>new MemoryStream(Encoding.UTF8.GetBytes(childText)));
AssetDatabase.global.Assets.AddRange(new[]{stale,missing,original,new AssetData(b,()=>throw new FileNotFoundException()),second});
Check(FixturePersistence.Save(owner,new[]{a},out var count,out var error,out var written)&&count==2&&written==4,error);
TimingCheck.CheckSummary(true, resolves:2, globalBuilds:0, mipBuilds:0, preflight:2, verify:2, payloadBytes:parentText.Length + childText.Length);
Check(File.ReadAllText(Path.Combine(BridgeDependencyCopies.Folder(UnityEngine.Application.persistentDataPath,owner),a+".Prefab"))==parentText,"alternate original bytes persisted");
Check(AssetDatabase.global.Scans==0,"exact database lookup for multiple missing CIDs");
AssetDatabase.global.Assets.Clear();AssetDatabase.global.Assets.Add(stale);
Check(!FixturePersistence.Save("b"+Guid.NewGuid(),new[]{a},out _,out error)&&error.Contains(a),"all sources missing remains failure with CID");
AssetDatabase.global.Assets.Clear();AssetDatabase.global.Assets.Add(new AssetData(a,()=>throw new UnauthorizedAccessException("denied")));AssetDatabase.global.Assets.Add(original);
var permissionPropagated=false;
try { FixturePersistence.Save(owner,new[]{a},out _,out error); }
catch (UnauthorizedAccessException denied) { permissionPropagated=denied.Message=="denied"; }
Check(permissionPropagated,"permission errors propagate without falling back to another source");
AssetDatabase.global.Assets.Clear();AssetDatabase.global.Assets.Add(original);AssetDatabase.global.Assets.Add(second);AssetDatabase.global.Scans=0;
Check(FixturePersistence.Save(owner,new[]{a},out _,out error)&&AssetDatabase.global.Scans==0,"readable first match avoids scanning");
var imported=Path.Combine(UnityEngine.Application.persistentDataPath,"ImportedData");
var dataRoot = UnityEngine.Application.persistentDataPath;
try
{
    UnityEngine.Application.persistentDataPath = Path.Combine(dataRoot,"b"+Guid.NewGuid(),"Data");
    var actual = Path.Combine(UnityEngine.Application.persistentDataPath,"ImportedData",owner,"Prefabs","Bridge.Prefab");
    Check(BridgeDependencyPersistence.BelongsTo(actual,owner),"ancestor UUID outside game data is ignored");
}
finally { UnityEngine.Application.persistentDataPath=dataRoot; }
foreach (var extension in new[]{".Prefab", ".Surface", ".Material", ".Texture", ".VTSurface", ".VTTexture", ".Geometry", ".MidMips"}) {
 var isolatedOwner="b"+Guid.NewGuid();var sourceOwner="b"+Guid.NewGuid();
 byte[] payload=extension is ".Surface" or ".Material"?MidMipSnapshotCheck.Surface():extension==".MidMips"?MidMipSnapshotCheck.Cache(b):extension==".Prefab"?Encoding.UTF8.GetBytes(childText):
     extension==".VTTexture"?NativePayloadCheck.VTTexture():extension==".VTSurface"?NativePayloadCheck.VTSurface():
     extension==".Geometry"?NativePayloadCheck.Geometry():FixturePersistence.Texture();
 var sourcePath=Path.Combine(imported,sourceOwner,"Dependencies",extension==".MidMips"?a+"/TS512_MB3.MidMips":a+extension);
 Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);File.WriteAllBytes(sourcePath,payload);File.WriteAllText(sourcePath+".cid",a);
 var other=new AssetData(a,()=>File.OpenRead(sourcePath));other.Metadata.path=sourcePath;other.Metadata.subPath=isolatedOwner;other.Metadata.extension=extension;other.Metadata.packaged=false;other.Metadata.fileName=extension==".MidMips"?"TS512_MB3":a;
 AssetDatabase.global.Assets.Clear();AssetDatabase.global.Assets.Add(other);
 var creation=new BridgeCreationDependencies(_=>Array.Empty<AssetData>());
 Check(FixturePersistence.Save(isolatedOwner,new[]{a},creation,out count,out error,out written)&&count==1&&written==2,"other-owner source independently copied "+extension+": "+error);
 var copy=Path.Combine(BridgeDependencyCopies.Folder(UnityEngine.Application.persistentDataPath,isolatedOwner),extension==".MidMips"?a+"/TS512_MB3.MidMips":a+extension);
 Check(File.ReadAllBytes(copy).SequenceEqual(payload)&&File.ReadAllText(copy+".cid")==a&&File.ReadAllBytes(sourcePath).SequenceEqual(payload),"source unchanged, output bytes/CID retained "+extension);
 File.Delete(sourcePath);File.Delete(sourcePath+".cid");
 var local=new AssetData(a,()=>File.OpenRead(copy));local.Metadata.path=copy;local.Metadata.extension=extension;local.Metadata.packaged=false;local.Metadata.fileName=other.Metadata.fileName;
 AssetDatabase.global.Assets.Add(local);
 Check(FixturePersistence.Save(isolatedOwner,new[]{a},new BridgeCreationDependencies(_=>Array.Empty<AssetData>()),out count,out error,out written)&&written==0,"local snapshot survives deleted original "+extension+": "+error);
}
var cutTexture = FixturePersistence.Texture()[..40];
NativePayloadCheck.Run();
Check(!BridgeDependencyPersistence.CompletePayload(".Texture",cutTexture,out _),"reject truncated declared texture body");
var missingMetadata = new AssetData(new string('9',32),()=>throw new Exception("Missing metadata source must not be read"));
missingMetadata.Metadata.extension=null!;AssetDatabase.global.Assets.Clear();AssetDatabase.global.Assets.Add(missingMetadata);
Check(!FixturePersistence.Save("b"+Guid.NewGuid(),new[]{new string('9',32)},out _,out error)
 && error.Contains("no native file metadata") && error.Contains(new string('9',32)),"required metadata absence remains a contextual failure");
Exception? diagnostic=null;
Check(!BridgeDependencyCopies.Save(UnityEngine.Application.persistentDataPath,"b"+Guid.NewGuid(),new[]{a},
 _=>throw new NullReferenceException("original inner failure"),out _,out error,out _,null,e=>diagnostic=e)
 && error.Contains(a) && error.Contains("resolve source") && diagnostic is not IOException && diagnostic?.InnerException is NullReferenceException
 && diagnostic.ToString().Contains("original inner failure"),"failure callback retains inner type/stack and current CID/phase");
if(args.Length==2 && args[0]=="--retired-owner-replay"){OwnerSnapshotReplay.Run(args[1]);return;}
if(args.Length==3 && args[0]=="--saved-materials"){SavedMaterialReplay.Run(args[1],args[2]);return;}
CreationIoCheck.Run(imported);
MaterialSnapshotCheck.Run(imported);
MidMipSnapshotCheck.Run(imported);
SelfCheckForwardCheck.Run();
foreach(var fixture in args) {
 var payload=File.ReadAllBytes(fixture);
 var refs=(BridgeSurfaceReferences.TryRead(payload,(_,_)=>false,out var surfaceRefs1,out var surfaceRefsError1)?surfaceRefs1:throw new System.IO.InvalidDataException(surfaceRefsError1));
 foreach(var extension in new[]{".Surface",".Material"}) {
  var materialOwner="b"+Guid.NewGuid();
  AssetDatabase.global.Assets.Clear();
  var material=new AssetData(a,()=>new MemoryStream(payload));
  material.Metadata.extension=extension;material.Metadata.packaged=false;
  material.Metadata.path=Path.Combine(imported,materialOwner+extension);
  File.WriteAllBytes(material.Metadata.path,payload);
  File.WriteAllText(material.Metadata.path+".cid",a);
  AssetDatabase.global.Assets.Add(material);
  foreach(var cid in refs) {
   var texture=new AssetData(cid,()=>new MemoryStream(FixturePersistence.Texture()));
   texture.Metadata.extension=".Texture";AssetDatabase.global.Assets.Add(texture);
  }
  Check(FixturePersistence.Save(materialOwner,new[]{a},out count,out error,out written)&&count==refs.Length&&written==refs.Length*2,
   "owned native material traverses original texture CIDs: "+extension+" "+Path.GetFileName(fixture)+" "+error);
 }
}
namespace UnityEngine {static class Application {public static string persistentDataPath="";}}
namespace Colossal {record Hash128(string Value){public static Hash128 Parse(string s)=>new(s);public override string ToString()=>Value;}}
namespace Colossal.IO.AssetDatabase {
 class AssetData {
  public sealed class Identifier{public Colossal.Hash128 guid=null!;}
  public sealed class Meta{public bool packaged=true;public string path="",subPath="",fileName="",extension=".Prefab";}
  public Identifier id=new();public bool isBuiltin;readonly Func<Stream> open;
  public AssetData(string cid,Func<Stream> read){id.guid=Colossal.Hash128.Parse(cid);open=read;}
  public Meta Metadata=new(); public Meta GetMeta()=>Metadata;public Stream GetReadStream()=>open();
 }
 class MidMipCacheAsset : AssetData {public MidMipCacheAsset(string cid,Func<Stream> read):base(cid,read){} }
 struct SearchFilter<T> {}
 class AssetDatabase {
  public Resources resources=new();
  public class Resources { public Library materialLibrary=new(); }
  public class Library { public Description GetMaterialDescription(int template)=>new(); }
  public class Description { public int GetStackConfigIndex(string property)=>property=="_BaseColorMap" || (SavedMaterialReplay.Active && property is ("_NormalMap" or "_MaskMap" or "_ControlMask" or "_EmissiveColorMap")) ? 0 : -1; }
  public static AssetDatabase global=new(); public List<AssetData> Assets=new();public int Scans;public IEnumerable<AssetDatabase> databases => Assets.Select(asset => new AssetDatabase { Assets = new List<AssetData>{asset} });
  public bool TryGetAsset(Colossal.Hash128 cid,out AssetData asset){asset=Assets.FirstOrDefault(a=>a.id.guid==cid)!;return asset!=null;}
  public IEnumerable<T> GetAssets<T>(SearchFilter<T> filter){Scans++;return Assets.OfType<T>();}
  public bool ForbidEnumeration = true; public IEnumerable<T> GetAssets<T>(){if(ForbidEnumeration)throw new Exception("Global asset enumeration forbidden");Scans++;return Assets.Cast<T>();}
 }
}
namespace BridgeBuilder {static class Mod{public static Logger Log=new();} class Logger{public string LastSave=""; public void Info(string s){if(s.StartsWith("Bridge dependency persistence UUID=")) LastSave=s;} public void Warn(string s){} public void Error(Exception e){} public void Error(string e){}}}
namespace BridgeBuilder.Runtime {
 static class BridgePreparedMaterials {
  internal static readonly Dictionary<string,AssetData> Assets=new();
  internal static readonly Dictionary<string,string[]> MidMips=new();
  internal static bool TryMidMipDependencies(string cid,out string[] caches)=>MidMips.TryGetValue(cid,out caches!);
  internal static string[] MidMipDependencies(string cid)=>MidMips.TryGetValue(cid,out var found)?found:Array.Empty<string>();
  internal static bool TryGet(string cid,out AssetData asset)=>Assets.TryGetValue(cid,out asset!);
 }
}

internal static class TimingCheck
{
    internal static void CheckSummary(bool success, int resolves, int globalBuilds, int mipBuilds, int preflight, int verify, long payloadBytes)
    {
        string line = BridgeBuilder.Mod.Log.LastSave;
        BridgeBuilder.Mod.Log.LastSave = "";
        var fields = line.Substring(line.IndexOf(": ") + 2).Split(", ").Select(p => p.Split('='))
            .ToDictionary(pair => pair[0], pair => pair[1]);
        double Value(string key) => double.Parse(fields[key], System.Globalization.CultureInfo.InvariantCulture);
        var stages = new[] { "traversalMs", "resolveMs", "sourceReadMs", "globalIndexMs", "midMipIndexMs", "preflightMs", "writeMs", "verifyMs", "otherMs" };
        var sum = stages.Sum(Value);
        double elapsed = Value("elapsedMs");
        if (sum < elapsed - 0.006 || sum > elapsed + 1.006 || stages.Any(stage => Value(stage) < 0)
            || bool.Parse(fields["success"]) != success || Value("resolveCalls") != resolves
            || Value("globalIndexBuilds") != globalBuilds || Value("midMipIndexBuilds") != mipBuilds
            || Value("preflightCopies") != preflight || Value("postWriteChecks") != verify
            || Value("payloadBytesWritten") != payloadBytes || fields.ContainsKey("footprintMs"))
            throw new Exception("Unexpected dependency timing summary: " + line);
        Console.WriteLine("PASS exclusive stages and counters: " + line);
    }
}
