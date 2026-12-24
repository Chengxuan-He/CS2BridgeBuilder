using System.IO.Compression;
using BridgeBuilder.Runtime;
var root = Path.Combine(Path.GetTempPath(), "BridgeZipCheck-" + Guid.NewGuid().ToString("N"));
var source = Path.Combine(root, "b12345678-1234-1234-1234-123456789012");
Directory.CreateDirectory(Path.Combine(source, "Prefabs"));
Directory.CreateDirectory(Path.Combine(source, "Dependencies", "nested"));
Directory.CreateDirectory(Path.Combine(source, "Empty"));
var payload = new byte[] {0, 1, 2, 255};
File.WriteAllBytes(Path.Combine(source, "Prefabs", "Bridge.Prefab"), payload);
File.WriteAllText(Path.Combine(source, "Prefabs", "Bridge.Prefab.cid"),
    " " + Guid.NewGuid().ToString("N") + "\r\n", new System.Text.UTF8Encoding(true));
File.WriteAllBytes(Path.Combine(source, "Dependencies", "nested", "asset.Texture"), payload);
var folder = Path.GetFileName(source);
var target = Path.Combine(root, "exports", "桥梁.zip");
try {
 var other = Path.Combine(root, "b" + Guid.NewGuid());
 Directory.CreateDirectory(Path.Combine(other,"Prefabs"));
 File.WriteAllText(Path.Combine(other,"Prefabs","Bridge.Prefab"), "second");
 var sidecar = Path.Combine(other, "Prefabs", "Bridge.Prefab.cid");
 File.WriteAllText(sidecar, Guid.NewGuid().ToString("N"));
 var batchPath = Path.Combine(root, "batch.zip");
 using (var batch = new BridgeZipExport.Export(new[] {source,other}))
     batch.Write(batchPath,"Bridges");
 using (var zip = ZipFile.OpenRead(batchPath))
 {
     if(zip.Entries.Count != 5 || zip.GetEntry("Bridges/"+folder+"/Prefabs/Bridge.Prefab.cid")==null ||
        zip.GetEntry("Bridges/"+Path.GetFileName(other)+"/Prefabs/Bridge.Prefab.cid")==null ||
        zip.GetEntry("Bridges/"+Path.GetFileName(other)+"/Prefabs/Bridge.Prefab")==null)
         throw new Exception("Batch UUID isolation");
 }
 using (var batch = new BridgeZipExport.Export(new[] {source,other}))
 {
     BridgeZipExport.Invalidate(Path.GetFileName(other));
     try { batch.Write(Path.Combine(root,"cancelled.zip"),"Bridges"); throw new Exception("Cancellation lost"); }
     catch (OperationCanceledException error) {
         var context = BridgeZipExport.FailureContext(error);
         if (!context.Contains("stage=source-changed; selected=2; owner=" + Path.GetFileName(other)))
             throw new Exception("Wrong invalidation owner: " + context);
     }
 }
 using (var batch = new BridgeZipExport.Export(new[] {source,other}))
     Fails(() => batch.Write(Path.Combine(other,"invalid.zip"),"Bridges"));
 Console.WriteLine("PASS batch ZIP isolation, cancellation and destination containment");
 var rejected = Path.Combine(root, "rejected.zip");
 void RejectCid(Action action, int count = 1)
 {
     try { action(); }
     catch (BridgeZipExport.InvalidRootCidException error)
     {
         var context = BridgeZipExport.FailureContext(error);
         if (!context.Contains("selected=" + count + "; owner=" + Path.GetFileName(other)) ||
             !context.Contains("stage=") || context.Contains(Path.GetFileName(source)))
             throw new Exception("Wrong failed export owner: " + context);
         if (File.Exists(rejected) || Directory.GetFiles(root,"*.tmp").Length != 0)
             throw new Exception("Partial archive after CID failure");
         return;
     }
     throw new Exception("Invalid root sidecar accepted");
 }
 var validCid = File.ReadAllText(sidecar);
 foreach (var cid in new[] { null, "", "truncated", new string('0',32), new string('x',32), validCid + "x" })
 {
     if (cid == null) File.Delete(sidecar);
     else File.WriteAllText(sidecar, cid);
     RejectCid(() => BridgeZipExport.Write(other, rejected, "Single"));
     using var batch = new BridgeZipExport.Export(new[] { source, other });
     RejectCid(() => batch.Write(rejected, "Bridges"), 2);
 }
 File.WriteAllText(sidecar, validCid);
 var otherRoot = Path.Combine(other,"Prefabs","Bridge.Prefab");
 File.Delete(otherRoot);
 Cancelled(() => BridgeZipExport.Write(other, rejected, "Single"));
 File.WriteAllText(otherRoot, "");
 using (var batch = new BridgeZipExport.Export(new[] { source, other }))
     Cancelled(() => batch.Write(rejected, "Bridges"));
 File.WriteAllText(otherRoot, "second");
 BridgeFileAccess.BlockOwner(Path.GetFileName(other));
 Cancelled(() => BridgeZipExport.Write(other, rejected, "Single"));
 Cancelled(() => { using var batch = new BridgeZipExport.Export(new[] { source, other }); batch.Write(rejected, "Bridges"); });
 BridgeZipExport.Write(source, Path.Combine(root, "independent.zip"), folder);
 BridgeFileAccess.ResetBlockedOwners();
 Console.WriteLine("PASS missing/empty roots, missing, empty, truncated, zero and malformed root CIDs, deferred owner and independent export");
 void CheckLinks()
 {
     var link = Path.Combine(other, "External");
     try { Directory.CreateSymbolicLink(link, source); }
     catch (IOException error) when (OperatingSystem.IsWindows() && (error.HResult & 0xffff) == 1314)
     {
         Console.WriteLine("SKIP symbolic link cases without Windows symlink privilege. Junction cases use MappedPathCheck.");
         return;
     }
     Cancelled(() => BridgeZipExport.Write(other, rejected, "Single"));
     using (var batch = new BridgeZipExport.Export(new[] { source, other }))
         Cancelled(() => batch.Write(rejected, "Bridges"));
     if (File.Exists(rejected) || new DirectoryInfo(link).LinkTarget == null)
         throw new Exception("ZIP followed or changed a nested mapping");
     Directory.Delete(link);
     var ownerAlias = Path.Combine(root, "b" + Guid.NewGuid());
     Directory.CreateSymbolicLink(ownerAlias, source);
     Cancelled(() => BridgeZipExport.Write(ownerAlias, rejected, "Single"));
     Fails(() => BridgeZipExport.Write(source, Path.Combine(ownerAlias, "alias.zip"), folder));
     Directory.Delete(ownerAlias);
     File.CreateSymbolicLink(link, sidecar);
     Cancelled(() => BridgeZipExport.Write(other, rejected, "Single"));
     File.Delete(link);
     if (File.Exists(rejected) || File.ReadAllText(sidecar) != validCid)
         throw new Exception("ZIP followed a file mapping or changed the target");
     Console.WriteLine("PASS root, nested and file links abort, selected destination alias still rejected");
 }
 CheckLinks();
 foreach (var length in new[] { 215, 250, 251, 252 })
 {
     var name = BridgeZipExport.DefaultFileName(new string('a', length));
     var path = Path.Combine(root, name);
     if (BridgeZipExport.HasOverlongName(path) != (length > 251)) throw new Exception("ZIP name boundary");
     if (length > 251)
     {
         if (BridgeZipExport.Write(source, path, folder) != null || File.Exists(path))
             throw new Exception("Overlong path was published");
         using var batch = new BridgeZipExport.Export(new[] { source, other });
         if (batch.Write(path, "Bridges") != null) throw new Exception("Overlong batch path was published");
     }
     else
     {
         BridgeZipExport.Write(source, path, folder);
         using var archive = ZipFile.OpenRead(path);
         if (archive.Entries.Count != 3) throw new Exception("Long name ZIP incomplete");
     }
 }
 if (!BridgeZipExport.HasOverlongName(Path.Combine(root, new string('b',256), "a.zip")))
     throw new Exception("Overlong picker directory accepted");
 var unicode = OperatingSystem.IsWindows()
     ? string.Concat(Enumerable.Repeat("\U0001F309",125)) + "\u6865"
     : new string('\u6865',83) + "xy";
 var unicodePath = Path.Combine(root, BridgeZipExport.DefaultFileName(unicode));
 if (BridgeZipExport.HasOverlongName(unicodePath) ||
     !BridgeZipExport.HasOverlongName(Path.Combine(root, BridgeZipExport.DefaultFileName(unicode + "a"))))
     throw new Exception("Multibyte filename boundary");
 BridgeZipExport.Write(source, unicodePath, folder);
 if (!File.Exists(unicodePath)) throw new Exception("Multibyte archive name changed");
 Console.WriteLine("PASS ASCII and multibyte ZIP filename limits including extension and overlong directory rejection");
 BridgeZipExport.Write(source, target, folder);
 using (var zip = ZipFile.OpenRead(target)) {
  var expected = new[] {"Dependencies/nested/asset.Texture", "Prefabs/Bridge.Prefab", "Prefabs/Bridge.Prefab.cid"};
  if (!zip.Entries.Select(e => e.FullName).Order().SequenceEqual(expected.Select(name => folder + "/" + name))) throw new Exception("Incorrect ZIP root/entries");
  foreach (var entry in zip.Entries) {
   using var data = new MemoryStream(); using var input = entry.Open(); input.CopyTo(data);
   if (!data.ToArray().SequenceEqual(File.ReadAllBytes(Path.Combine(source,entry.FullName.Substring(folder.Length + 1))))) throw new Exception("Payload changed");
  }
 }
 void Fails(Action action) { try {action();} catch (BridgePathConflictException) {return;} throw new Exception("Expected path rejection"); }
 void FailsIO(Action action) { try {action();} catch (IOException) {return;} throw new Exception("Expected I/O failure"); }
 var custom = Path.Combine(root,"custom.zip");
 BridgeZipExport.Write(source, custom, "自定义桥梁");
 using (var zip = ZipFile.OpenRead(custom))
  if (zip.Entries.Any(e => !e.FullName.StartsWith("自定义桥梁/"))) throw new Exception("Custom folder not applied");
 foreach (var invalid in new[] {"", " ", ".", "..", "../escape", "a/b", "a\\b", "C:drive", "bad.", "bad ", "CON", "nul.txt"})
  Fails(() => BridgeZipExport.Write(source,Path.Combine(root,"invalid.zip"),invalid));
 if (File.Exists(Path.Combine(root,"invalid.zip"))) throw new Exception("Invalid folder created archive");
 var saved = File.ReadAllBytes(target);
 FailsIO(() => BridgeZipExport.Write(source,target,folder));
 if (!saved.SequenceEqual(File.ReadAllBytes(target))) throw new Exception("Replaced existing destination");
 Fails(() => BridgeZipExport.Write(source,Path.Combine(source,"bad.zip"),folder));
 Fails(() => BridgeZipExport.Write(source,Path.Combine(root,"bad.txt"),folder));
 void Cancelled(Action action) { try { action(); } catch (OperationCanceledException) {return;} throw new Exception("Expected cancellation"); }
 var interrupted = Path.Combine(root, "interrupted.zip");
 using (var pending = new BridgeZipExport.Export(source))
 {
  BridgeZipExport.Invalidate(folder);
  Cancelled(() => pending.Write(interrupted,folder));
 }
 using (var ready = new BridgeZipExport.Export(source))
 {
  var staging = Path.Combine(root, "complete-but-unpublished.tmp");
  File.Copy(target, staging);
  BridgeZipExport.Invalidate(folder);
  Cancelled(() => ready.Publish(staging, interrupted));
  File.Delete(staging);
 }
 using (var switching = new BridgeZipExport.Export(source))
 {
  BridgeZipExport.InvalidateAll();
  Cancelled(() => switching.Write(interrupted,folder));
 }
 if (File.Exists(interrupted)) throw new Exception("Published stale bridge");
 using (var unrelated = new BridgeZipExport.Export(source))
 {
  BridgeZipExport.Invalidate("b"+Guid.NewGuid());
  unrelated.Write(interrupted,folder);
 }
 if(!File.Exists(interrupted)) throw new Exception("Different owner's edit blocked export");
 Console.WriteLine("PASS owner changes before worker start and before publication, world transition and independent owner.");
 using (var locked = new FileStream(Path.Combine(source,"Prefabs","Bridge.Prefab"),FileMode.Open,FileAccess.Read,FileShare.None))
  FailsIO(() => BridgeZipExport.Write(source,Path.Combine(root,"failed.zip"),folder));
 if (File.Exists(Path.Combine(root,"failed.zip")) || Directory.GetFiles(root,"*.tmp",SearchOption.AllDirectories).Length != 0) throw new Exception("Partial export remained");
 Console.WriteLine("PASS: default UUID and custom ZIP roots, invalid folder rejection, nested dependencies, byte-identical assets/CIDs, empty directories omitted, collision protection, invalid paths and locked-file cleanup.");
} finally { Directory.Delete(root,true); }
