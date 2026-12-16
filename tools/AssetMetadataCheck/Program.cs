using BridgeBuilder.Runtime;
using System.Text;

var root = Path.Combine(Path.GetTempPath(), "BridgeBuilder-Metadata-" + Guid.NewGuid());
UnityEngine.Application.persistentDataPath = root;
Directory.CreateDirectory(Path.Combine(root, "ImportedData"));
var count = 0;
void Check(bool ok, string name) { if (!ok) throw new Exception(name); count++; Console.WriteLine("PASS " + name); }
string Fixture(string id) => "{\"name\":\"" + id + "\",\"components\":{\"$rcontent\":[{\"$type\":\"1|BridgeBuilder.Bridges.BridgeConstructionCost, BridgeBuilder\",\"m_BaseConstructionCost\":368}]},\"dependency\":$fstrref:\"CID:12345678901234567890123456789012\",\"m_Sections\":null}";
string Install(string id, string text)
{
    var dir = Path.Combine(root, "ImportedData", id,"Prefabs"); Directory.CreateDirectory(dir);
    var path = Path.Combine(dir, "Bridge.Prefab"); File.WriteAllText(path, text); File.WriteAllText(path + ".cid", "unchanged"); return path;
}
var a = BridgeAssetInfo.NewPrefabName();
var native = new BridgeAssetInfo(a, "原名 🌉", "Road", "Track", "Style", "", false);
var encoded = BridgeAssetMetadata.Encode(native);
var nativeText = "{\"name\":\"" + a + "\",\"components\":{\"$rcontent\":[{\"$type\":\"1|Game.Prefabs.UIObject, Game\",\"name\":\"" + encoded + "\",\"m_Icon\":\"\"}]},\"dependency\":$fstrref:\"CID:12345678901234567890123456789012\"}";
Check(BridgeAssetMetadata.TryRead(nativeText, out var nativeRead) && nativeRead.DisplayName == native.DisplayName,
    "native UI component carries current metadata without a mod type");
native.DisplayName = "新名";
Check(BridgeAssetMetadata.Rewrite(nativeText, native, out var rewrittenNative)
    && BridgeAssetMetadata.TryRead(rewrittenNative, out nativeRead) && nativeRead.DisplayName == "新名"
    && nativeRead.PrefabName == a && rewrittenNative.Contains("CID:12345678901234567890123456789012"),
    "native rename preserves UUID and referenced CID");
var b = BridgeAssetInfo.NewPrefabName();
Check(!BridgeAssetMetadata.TryRead(nativeText.Replace(a, b), out _), "metadata must match the serialized UUID");
Check(!BridgeAssetMetadata.TryRead(nativeText.Replace(a, "invalid"), out _), "invalid serialized owner rejected");
Check(!BridgeAssetMetadata.Decode(BridgeAssetMetadata.Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(
    Convert.ToBase64String(Encoding.UTF8.GetBytes(a)))), out _), "short metadata rejected before field access");
var path = Install(a, Fixture(a));
Check(!BridgeAssetMetadata.TryRead(Fixture(a),out _) && BridgeAssetCatalog.Find(a)==null,
    "normal metadata reader and catalogue reject legacy component");
Check(!BridgeAssetMetadata.Rewrite(Fixture(a),native,out _),"normal writer never updates legacy component");
var oldDir=Path.Combine(root,"ImportedData",a,"Historical");Directory.CreateDirectory(oldDir);
File.WriteAllText(Path.Combine(oldDir,a+".Prefab"),nativeText);
File.Delete(path);
Check(BridgeAssetCatalog.Find(a)==null,"legacy filename is not a current catalogue fallback");
path=Install(a,nativeText.Replace("\"dependency\":","\"m_Sections\":null,\"dependency\":"));
var label = "桥梁\t\"名称\"\\轨道\n🌉";
Check(BridgeAssetCatalog.Rename(a, label), "unicode, quotes, slash and control characters persist");
Check(BridgeAssetCatalog.Find(a)?.DisplayName == label, "name survives disk reread");
BridgeNativePresentation.Fail = true;
Check(!BridgeAssetCatalog.Rename(a, "interrupted") && BridgeAssetCatalog.Find(a)?.DisplayName == label,
    "locale failure leaves original metadata visible");
Check(!BridgeAssetCatalog.Rename(a, label), "same-label retry cannot skip locale reconciliation");
BridgeNativePresentation.Fail = false;
Check(File.ReadAllText(path + ".cid") == "unchanged", "CID unchanged by rename");
Check(File.ReadAllText(path).Contains("\"m_Sections\":null") && File.ReadAllText(path).Contains("$fstrref:\"CID:12345678901234567890123456789012\""), "rename preserves damaged and external references verbatim");
var pending = new BridgeAssetInfo(b, "new bridge", "upper", "lower", "style", "2026-10-05T00:00:00Z", true);
Check(BridgeAssetCatalog.Begin(pending), "creation reserves only the in-memory identity");
var pendingPrefab=new Game.Prefabs.PrefabBase{name=b};BridgeAssetCatalog.Attach(pendingPrefab,pending);
var text="{\"ref\":\"CID:00000000000000000000000000000001\",\"name\":\""+b+"\",\"components\":{\"$rcontent\":[{\"$type\":\"Game.Prefabs.UIObject, Game\",\"name\":\""+pendingPrefab.GetComponent<Game.Prefabs.UIObject>()!.name+"\"}]}}";
Check(BridgeAssetMetadata.TryRead(text,out var pendingRead)&&pendingRead.Pending,"current metadata embeds before publication");
var savedPath = Install(b, text);
var savedCid = Guid.NewGuid().ToString("N");
var carriedPath = Path.Combine(Path.GetDirectoryName(savedPath)!, "Lower.Prefab");
var carriedCid = Guid.NewGuid().ToString("N");
File.WriteAllText(carriedPath, "original");
File.WriteAllText(carriedPath + ".cid", carriedCid);
BridgeAssetCatalog.SavedRoot(b, savedCid, b + "_Lower", carriedCid);
var sidecar = savedPath + ".cid";
File.Delete(sidecar);
try { BridgeAssetCatalog.Commit(b); throw new Exception("Missing CID accepted"); }
catch (FileNotFoundException) { Check(true, "missing root CID preserves file error"); }
foreach (var bad in new[] { "1234", Guid.NewGuid().ToString("N") })
{
    File.WriteAllText(sidecar, bad);
    try { BridgeAssetCatalog.Commit(b); throw new Exception("Mismatched CID accepted"); }
    catch (InvalidDataException) { Check(File.ReadAllText(savedPath) == text, "changed root CID preserves pending metadata"); }
}
File.WriteAllText(sidecar, savedCid.ToUpperInvariant());
foreach (string busy in new[] { sidecar, savedPath, carriedPath, carriedPath + ".cid" })
{
    using var locked = File.Open(busy, FileMode.Open, FileAccess.Read, FileShare.None);
    try { BridgeAssetCatalog.Commit(b); throw new Exception("Locked file accepted"); }
    catch (IOException) { Check(true, "busy root or sidecar preserves file error"); }
}
foreach (string file in new[] { carriedPath, carriedPath + ".cid" })
{
    var bytes = File.ReadAllBytes(file);
    File.Delete(file);
    try { BridgeAssetCatalog.Commit(b); throw new Exception("Missing deck file accepted"); }
    catch (FileNotFoundException) { Check(File.ReadAllText(savedPath) == text, "missing deck file leaves pending root"); }
    foreach (var damaged in new[] { "", "or", new string('f', bytes.Length) })
    {
        File.WriteAllText(file, damaged);
        try { BridgeAssetCatalog.Commit(b); throw new Exception("Changed deck accepted"); }
        catch (InvalidDataException) { Check(File.ReadAllText(savedPath) == text && BridgeAssetCatalog.Find(b) == null,
            "truncated or replaced deck leaves unpublished root"); }
    }
    File.WriteAllBytes(file, bytes);
}
var replacement = text.Replace(BridgeAssetMetadata.Encode(pending), BridgeAssetMetadata.Encode(
    new BridgeAssetInfo(b, "other", "road", "", "style", "another creation", true)));
File.WriteAllText(savedPath, replacement);
try { BridgeAssetCatalog.Commit(b); throw new Exception("Different pending root accepted"); }
catch (InvalidDataException) { Check(File.ReadAllText(savedPath) == replacement, "different pending owner snapshot is not committed"); }
File.WriteAllText(savedPath, text);
BridgeNativePresentation.BeforeCommit = () =>
{
    foreach (var file in new[] { sidecar, carriedPath, carriedPath + ".cid" })
    {
        try { using var writer = File.OpenWrite(file); throw new Exception("Released deck pin too early"); }
        catch (IOException) { Check(true, "both identities and the carried payload stay pinned until metadata commit"); }
    }
    File.WriteAllText(savedPath, text.Replace("CID:00000000000000000000000000000001", "CID:00000000000000000000000000000002"));
};
try { BridgeAssetCatalog.Commit(b); throw new Exception("Late root replacement accepted"); }
catch (InvalidDataException) { Check(BridgeAssetCatalog.Find(b) == null, "changed main payload during locale update stays hidden"); }
finally { BridgeNativePresentation.BeforeCommit = null; }
File.WriteAllText(savedPath, text);
Check(BridgeAssetCatalog.Find(b) == null, "pending asset not shown as finished bridge");
BridgeNativePresentation.Fail = true;
Check(!BridgeAssetCatalog.Commit(b) && BridgeAssetCatalog.Find(b) == null,
    "failed presentation cannot clear creation Pending");
BridgeNativePresentation.Fail = false;
Check(BridgeAssetCatalog.Commit(b), "completion saved into prefab");
BridgeAssetCatalog.ResetSession();
Check(BridgeAssetCatalog.Find(b)?.StyleId == "style", "recipe survives session reset");
Check(BridgeAssetMetadata.Write(Path.Combine(root,"ImportedData",b,"Prefabs","Bridge.Prefab"), pending), "simulate incomplete creation");
BridgeAssetCatalog.ResetSession();
Check(BridgeAssetCatalog.ReadAll().Any(e => e.PrefabName == b && e.Pending), "interrupted creation detected from asset alone");
var c = BridgeAssetInfo.NewPrefabName(); Install(c, "broken Odin");
Check(BridgeAssetCatalog.Find(a) != null && BridgeAssetCatalog.Find(c) == null, "normal catalogue rejects unreadable metadata without inventing an entry");
foreach (bool single in new[] { true, false })
{
    var owner = BridgeAssetInfo.NewPrefabName();
    var entry = new BridgeAssetInfo(owner, "bridge", "Road", single ? null : "Track", "style", "now", true);
    Check(BridgeAssetCatalog.Begin(entry), "reserve healthy bridge");
    var main = Install(owner, text.Replace(BridgeAssetMetadata.Encode(pending), BridgeAssetMetadata.Encode(entry)).Replace(b, owner));
    File.WriteAllText(main + ".cid", savedCid);
    if (!single)
    {
        var upper = Path.Combine(Path.GetDirectoryName(main)!, "Upper.Prefab");
        File.WriteAllText(upper, "upper deck");
        File.WriteAllText(upper + ".cid", carriedCid);
    }
    BridgeAssetCatalog.SavedRoot(owner, savedCid, single ? null : owner + "_Upper", single ? null : carriedCid);
    Check(BridgeAssetCatalog.Commit(owner) && BridgeAssetCatalog.Find(owner)?.IsDoubleDeck == !single,
        single ? "healthy single deck" : "healthy upper carried deck");
}
var original = File.ReadAllBytes(path);
using (var held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
    Check(!BridgeAssetCatalog.Rename(a, "lost"), "locked asset fails safely");
Check(File.ReadAllBytes(path).SequenceEqual(original), "failed rename preserves original bytes");
var backup = root + "-backup";
var stamp = File.GetLastWriteTimeUtc(path);
Check(BridgeAssetEdits.BackupAppearance(path, root, backup).SequenceEqual(original), "palette backup uses original payload");
var copied = Path.Combine(backup, "Appearance", Path.GetRelativePath(root, path));
File.WriteAllText(copied, "prior backup");
try { BridgeAssetEdits.BackupAppearance(path, root, backup); throw new Exception("backup overwritten"); }
catch (IOException) { Check(File.ReadAllText(copied) == "prior backup" && File.GetLastWriteTimeUtc(path) == stamp
    && File.ReadAllBytes(path).SequenceEqual(original), "failed backup leaves existing backup and source untouched"); }
try { BridgeAssetEdits.BackupAppearance(path, root, root); throw new Exception("backup inside game storage"); }
catch (IOException) { Check(!Directory.Exists(Path.Combine(root, "Appearance")), "backup rejects game storage"); }
Directory.Delete(backup, true);
var pair = new BridgeAssetEdits();
pair.ProtectPair(path);
File.WriteAllText(path, "truncated prefab");
File.WriteAllText(path + ".cid", "partial");
bool refreshed = false;
pair.OnRollback(() => throw new IOException("injected native restore failure"));
pair.AfterRollback(() => refreshed = true);
try { pair.Rollback(new IOException("injected write failure")); throw new Exception("Incomplete recovery not reported"); }
catch (AggregateException e) { Check(e.InnerExceptions.Count == 2, "both write and recovery errors reported"); }
Check(refreshed && File.ReadAllBytes(path).SequenceEqual(original) && File.ReadAllText(path + ".cid") == "unchanged",
    "rollback continues restoring other files, sidecars and live caches");
var denied = new BridgeAssetEdits();
denied.OnRollback(() => throw new UnauthorizedAccessException("simulated denial"));
try { denied.Rollback(new IOException()); throw new Exception("permission error swallowed"); }
catch (UnauthorizedAccessException) { Check(true, "rollback permission failure remains fatal to inspection"); }
foreach (var file in args)
{
    var source = File.ReadAllText(file);
    Check(BridgeAssetMetadata.TryRead(source, out var entry), "actual fixture read " + Path.GetFileName(file));
    entry.DisplayName = label;
    Check(BridgeAssetMetadata.Rewrite(source, entry, out var changed) && BridgeAssetMetadata.TryRead(changed, out var result) && result.DisplayName == label, "actual Odin fixture name round trip");
}


for (var fields = 1; fields <= 7; fields++)
{
    var values = new[] { a, "Existing name", "Road", "Track", "Style", "", "0" }.Take(fields);
    var partial = BridgeAssetMetadata.Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(
        string.Join("\n", values.Select(v => Convert.ToBase64String(Encoding.UTF8.GetBytes(v))))));
    var accepted=BridgeAssetMetadata.Decode(partial,out var recovered);
    Check(accepted==(fields==7), "normal reader requires exactly seven fields; fields="+fields);
    if(accepted) Check(recovered.PrefabName==a&&recovered.DisplayName=="Existing name", "complete metadata identity and value preserved");
}
Console.WriteLine($"PASS {count} asset metadata checks. Scratch: {root}");
Directory.Delete(root,true);
