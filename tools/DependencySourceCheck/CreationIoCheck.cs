using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Infrastructure;

internal static class CreationIoCheck
{
    internal static void Run(string imported)
    {
        CheckClassifier();
        var owner = "b" + Guid.NewGuid();
        string cid = Guid.NewGuid().ToString("N");
        string absent = Guid.NewGuid().ToString("N");
        var assets = AssetDatabase.global.Assets;
        assets.Clear();
        string path = Path.Combine(imported, cid + ".Texture");
        File.WriteAllBytes(path, FixturePersistence.Texture());
        File.WriteAllText(path + ".cid", cid);
        var texture = new AssetData(cid, () => File.OpenRead(path));
        texture.Metadata.path = path;
        texture.Metadata.packaged = false;
        texture.Metadata.extension = ".Texture";
        assets.Add(texture);
        bool Save(out string error, bool creating = true, string[]? seeds = null) =>
            BridgeDependencyPersistence.Save(owner, seeds ?? new[] { cid },
                new BridgeCreationDependencies(_ => Array.Empty<AssetData>()), out _, out error, out _,
                throwOnFileError: creating);

        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            if (Save(out var detail, creating: false) || !detail.Contains(cid))
                throw new Exception("Inspection lost the locked source diagnostic");
            ExpectIo(() => Save(out _), path);
            var fallback = new AssetData(cid, () => new MemoryStream(FixturePersistence.Texture()));
            fallback.Metadata.extension = ".Texture";
            assets.Add(fallback);
            if (!Save(out detail)) throw new Exception("Readable fallback rejected " + detail);
            if (Save(out detail, seeds: new[] { absent, cid }) || !detail.Contains(absent))
                throw new Exception("Recovered candidate contaminated another CID");
            assets.Remove(fallback);
        }
        string destination = Path.Combine(imported, owner, "Dependencies", cid + ".Texture");
        using (File.Open(destination, FileMode.Open, FileAccess.Read, FileShare.None))
            ExpectIo(() => Save(out _), destination);
        File.WriteAllText(destination + ".cid", absent);
        if (Save(out var conflict) || !conflict.Contains("sidecar mismatch") || File.ReadAllText(destination + ".cid") != absent)
            throw new Exception("A conflicting identity must fail without a file warning or overwrite");

        owner = "b" + Guid.NewGuid();
        string blocked = Path.Combine(imported, owner, "Dependencies");
        Directory.CreateDirectory(Path.GetDirectoryName(blocked)!);
        File.WriteAllText(blocked, "occupied");
        try { Save(out _); throw new Exception("Failed destination creation was silent"); }
        catch (IOException error) when (error.StackTrace?.Contains("Directory.CreateDirectory") == true) { }
        if (File.ReadAllText(blocked) != "occupied") throw new Exception("Blocked destination overwritten");

        assets.Clear();
        var actual = new IOException("packaged asset");
        assets.Add(new AssetData(cid, () => throw new AggregateException(new InvalidOperationException(),
            new InvalidDataException("reader", actual))));
        try { Save(out _); throw new Exception("Nested file error lost"); }
        catch (IOException error) when (ReferenceEquals(actual, error)) { }
        assets.Clear();
        assets.Add(new AssetData(cid, () => throw new InvalidDataException("IOException text is not a file failure")));
        if (Save(out var malformed) || !malformed.Contains("IOException text"))
            throw new Exception("Invalid payload misclassified");
        assets.Clear();
        var surface = new AssetData(cid, () => new MemoryStream(MidMipSnapshotCheck.Surface()));
        surface.Metadata.extension = ".Surface";
        assets.Add(surface);
        var nonFileSecurity = new BridgeCreationDependencies(_ => throw new System.Security.SecurityException("provider policy"));
        if (BridgeDependencyPersistence.Save(owner, new[] { cid }, nonFileSecurity, out _, out _, out _, throwOnFileError: true))
            throw new Exception("A failed provider lookup must not publish");
        var denied = new UnauthorizedAccessException("native cache read");
        var context = new BridgeCreationDependencies(_ => throw denied);
        try
        {
            BridgeDependencyPersistence.Save(owner, new[] { cid }, context, out _, out _, out _, throwOnFileError: true);
            throw new Exception("Native cache access error lost");
        }
        catch (UnauthorizedAccessException error) when (ReferenceEquals(error, denied)) { }
        assets.Clear();
        var refused = new System.Security.SecurityException("stream access");
        assets.Add(new AssetData(cid, () => throw refused));
        try { Save(out _); throw new Exception("Explicit package access refusal was silent"); }
        catch (System.Security.SecurityException error) when (ReferenceEquals(error, refused) && BridgeFileAccess.IsPermission(error)) { }
        assets.Clear();
        assets.Add(texture);
        var fresh = "b" + Guid.NewGuid();
        var footprint = Path.Combine(UnityEngine.Application.persistentDataPath, "ModsData", "BridgeBuilder",
            "material-footprints", fresh + ".tsv");
        Directory.CreateDirectory(Path.GetDirectoryName(footprint)!);
        using (File.Open(footprint, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            if (!BridgeDependencyPersistence.Save(fresh, new[] { cid }, new BridgeCreationDependencies(_ => Array.Empty<AssetData>()),
                out var copies, out var issue, out var writes, throwOnFileError: true)
                || copies != 1 || writes != 2 || issue.Length != 0)
                throw new Exception("A locked legacy report must have no effect on saved dependencies: " + issue);
        }
        assets.Clear();
        Console.WriteLine("PASS creation I/O: locked source and destination, alternate CID, diagnostic, identity, nested cause, invalid payload");
    }

    private static void CheckClassifier()
    {
        var locked = new IOException("sharing violation");
        var denied = new UnauthorizedAccessException("access denied");
        var security = new System.Security.SecurityException("permission denied");
        var invalid = new InvalidDataException("truncated asset");
        var end = new EndOfStreamException("incomplete header");
        var nested = new InvalidOperationException("reader", new InvalidOperationException("source", locked));
        var aggregate = new AggregateException(invalid, end, new AggregateException(new InvalidOperationException(), denied));
        if (!ReferenceEquals(ExportReport.FileFailure(nested), locked) ||
            !ReferenceEquals(ExportReport.FileFailure(aggregate), denied) ||
            !ReferenceEquals(ExportReport.FileFailure(denied), denied) ||
            ExportReport.FileFailure(security) != null ||
            ExportReport.FileFailure(new UnauthorizedAccessException("wrapper", new InvalidOperationException())) != null ||
            ExportReport.FileFailure(new FileLoadException("assembly")) != null ||
            !ReferenceEquals(ExportReport.FileFailure(new InvalidDataException("decode", locked)), locked) ||
            !ReferenceEquals(ExportReport.FileFailure(new EndOfStreamException("stream", denied)), denied) ||
            !ReferenceEquals(ExportReport.FileFailure(new AggregateException(new FileLoadException(), new InvalidDataException("decode", locked))), locked) ||
            ExportReport.FileFailure(invalid) != null || ExportReport.FileFailure(end) != null ||
            ExportReport.FileFailure(new IOException("conversion wrapper", new InvalidOperationException())) != null ||
            ExportReport.FileFailure(new AggregateException(invalid, end)) != null)
            throw new Exception("The creation warning classifier lost the original or classified a data error as file I/O");
        Console.WriteLine("PASS creation warning classifier: wrapped and aggregate causes, access, security, malformed and short data");
    }

    private static void ExpectIo(Action action, string file)
    {
        try { action(); }
        catch (IOException error) when (error.Message.Contains(Path.GetFileName(file))
            && error.StackTrace?.Contains("BridgeFileAccess.OpenRead") == true) { return; }
        throw new Exception("Missing original file failure for " + file);
    }
}
