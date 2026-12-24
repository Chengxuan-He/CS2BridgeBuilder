using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;

static class AtomicLocaleCheck
{
    static void Require(bool condition, string reason)
    {
        if (!condition) throw new Exception(reason);
    }

    internal static void Run()
    {
        var previous = AssetDatabase.user;
        var db = AssetDatabase.user = new Database();
        var owner = "b" + Guid.NewGuid();
        var entry = new BridgeAssetInfo(owner, "Initial publication", "Dam");
        var path = BridgePrefabPersistence.ResourcePath(owner + "-en-US", "Locales").Path;
        var folder = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(folder);
        var sidecar = path + ".cid";
        var original = Guid.NewGuid().ToString("N");
        File.WriteAllText(sidecar, original);
        void CheckClean()
        {
            Require(db.Items.Count == 0 && db.dataSource.Paths.Count == 0, "Stale native registration after rollback");
            Require(Directory.GetFiles(folder).Single() == sidecar && File.ReadAllText(sidecar) == original,
                "Rollback modified the original CID or leaked a payload, CID or temporary file");
            Require(db.onAssetDatabaseChanged.Dictionaries.Count == 0, "Stale dictionary after rollback");
        }

        // Executed after the database insertion, just as native PostCreate can
        // throw after AssetAdded. Propagating creation must keep the original I/O.
        var failure = new IOException("Registration failed after insertion");
        db.Registered = _ => { if (db.Items.Count == 2) throw failure; };
        try
        {
            BridgeNativePresentation.Save(entry, out _, propagate: true);
            throw new Exception("Creation hid native I/O failure");
        }
        catch (IOException caught) when (ReferenceEquals(caught, failure)) { }
        Require(db.onAssetDatabaseChanged.Notifications == 0, "Sent updates for an incomplete language set");
        CheckClean();

        db.Registered = null;
        db.onAssetDatabaseChanged.BeforeUpdate = _ =>
            Require(db.Items.Count == 12 && Directory.GetFiles(folder, "*.loc").Length == 12,
                "Sent a locale update before the complete language set was registered");
        Require(!BridgeNativePresentation.Save(entry, out _, () => false), "Metadata failure was ignored");
        Require(db.onAssetDatabaseChanged.Notifications == 12, "Metadata committed before all updates");
        CheckClean();

        // Simulate a competing file between the plan and the final move.
        db.dataSource.Reserved = file => File.WriteAllText(file, "competitor");
        Require(!BridgeNativePresentation.Save(entry, out _) && File.ReadAllText(path) == "competitor"
            && File.ReadAllText(sidecar) == original && Directory.GetFiles(folder).Length == 2,
            "Create-only publication clobbered a competing file or left a temporary file");
        db.dataSource.Reserved = null;
        File.Delete(path);

        Require(BridgeNativePresentation.Save(entry, out var error), error);
        Require(db.Items.OfType<LocaleAsset>().Single(a => a.path == path).id.guid.ToString() == original,
            "Native registration changed the orphan sidecar's identity");
        void CheckDam(string label)
        {
            foreach (var asset in db.Items.OfType<LocaleAsset>())
            {
                var text = asset.data.entries;
                Require(text[$"Assets.NAME[{owner}_PowerPlant]"] == label &&
                    text[$"Assets.NAME[{owner}]"] == label &&
                    text[$"Assets.DESCRIPTION[{owner}_PowerPlant]"] == text[$"Assets.DESCRIPTION[{owner}]"] &&
                    !text.ContainsKey("Assets.NAME[HydroelectricPowerPlant01]"),
                    "Dam tooltip must follow its owner without changing the native power plant");
            }
        }
        CheckDam(entry.DisplayName);
        var rootCid = Path.Combine(BridgePrefabPersistence.Root, owner, "Prefabs", "Bridge.Prefab.cid");
        Directory.CreateDirectory(Path.GetDirectoryName(rootCid)!);
        File.WriteAllText(rootCid, Guid.NewGuid().ToString("N"));
        var renamed = new BridgeAssetInfo(owner, "Renamed dam", "Dam");
        Require(BridgeNativePresentation.Save(renamed, out error, () => true, entry.DisplayName), error);
        CheckDam(renamed.DisplayName);
        Console.WriteLine("PASS dam root and private plant names, descriptions and rename in all 12 locales");
        var complete = Directory.GetFiles(folder).ToDictionary(file => file, File.ReadAllBytes);
        Require(complete.Count == 24 && db.Items.Count == 12 && db.dataSource.Paths.Count == 12,
            "Expected 12 complete registered locale pairs");

        // A second owner's orphan sidecar must not replace or delete this registration.
        var other = "b" + Guid.NewGuid();
        var otherPath = BridgePrefabPersistence.ResourcePath(other + "-en-US", "Locales").Path;
        Directory.CreateDirectory(Path.GetDirectoryName(otherPath)!);
        File.WriteAllText(otherPath + ".cid", original);
        Require(!BridgeNativePresentation.Save(new(other, "Conflicting identity"), out _)
            && !File.Exists(otherPath) && File.ReadAllText(otherPath + ".cid") == original
            && db.Items.Count == 12 && db.dataSource.Paths.Count == 12,
            "A reused sidecar CID replaced the original owner");
        File.Copy(path, otherPath);
        Require(!BridgeNativePresentation.Save(new(other, "Conflicting rediscovery"), out _)
            && db.Items.Count == 12 && db.dataSource.Paths.Count == 12
            && File.ReadAllBytes(otherPath).SequenceEqual(complete[path]),
            "Registering an existing file displaced a different owner's locale");

        db.Items.RemoveAll(asset => asset.path == path);
        Require(!BridgeNativePresentation.Save(new(owner, "Failed change"), out _, () => false)
            && db.Items.Count == 12 && complete.All(p => File.ReadAllBytes(p.Key).SequenceEqual(p.Value)),
            "Rediscovered physical locale lost its contents on failed commit");
        AssetDatabase.user = previous;
        Console.WriteLine("PASS native creation, registration I/O, complete notifications, CID collision, exclusive publication and rollback.");
    }
}
