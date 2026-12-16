using BridgeBuilder;
using BridgeBuilder.Bridges;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;

static void Check(bool value, string scenario)
{
    if (!value) throw new Exception(scenario);
}

static ObjectGeometryPrefab Tower(string name, int parts)
{
    var tower = new ObjectGeometryPrefab { name = name };
    tower.m_Meshes = Enumerable.Range(0, parts).Select(i => new ObjectMeshInfo
    {
        m_Mesh = new RenderPrefab { name = name + i },
        m_Position = new Position(2, i), m_Rotation = 21, m_RequireState = 3
    }).ToArray();
    tower.AddOrGetComponent<ObjectSubObjects>().m_SubObjects =
        [new() { m_Object = new ObjectPrefab(), m_ParentMesh = Math.Min(parts - 1, 1), m_Position = new Position(2, 0) }];
    return tower;
}

var path = Path.GetTempFileName();
int cases = 0;
try
{
    using var held = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    foreach (var preview in new[] { false, true })
    foreach (var scenario in new[] { "complete", "optional slots", "other render type", "child only",
        "placeholder alone", "meshless with replacements", "empty replacement", "all replacements",
        "locked first of two", "locked first of three", "locked last", "locked sole",
        "locked replacements", "locked tall replacement", "rejected conversion", "failed widening",
        "exception during widening", "wrapped write failure" })
    {
        var report = new ExportReport(false);
        using var diagnostics = new BridgeCreationDiagnostics(ExportReport.FileFailure);
        Mod.Log.LastReadFailure = null;
        var source = Tower("source", scenario switch { "locked sole" => 1, "locked first of three" => 3,
            "child only" => 0, _ => 2 });
        var shortTower = Tower("short", 1);
        var tallTower = Tower("tall", 2);
        var system = new PrefabSystem { Items = [source] };
        if (scenario.Contains("replacement"))
        {
            source.AddOrGetComponent<PlaceholderObject>();
            foreach (var item in new[] { tallTower, shortTower })
                item.AddOrGetComponent<SpawnableObject>().m_Placeholders = [source];
            system.Items = [source, tallTower, shortTower];
        }
        if (scenario == "placeholder alone") source.AddOrGetComponent<PlaceholderObject>();
        static RenderPrefab Part(ObjectGeometryPrefab p, int index = 0) => (RenderPrefab)p.m_Meshes[index].m_Mesh!;
        switch (scenario)
        {
            case "meshless with replacements":
                source.m_Meshes = [];
                source.AddOrGetComponent<ObjectSubObjects>().m_SubObjects = [];
                break;
            case "empty replacement":
                tallTower.m_Meshes = [];
                tallTower.AddOrGetComponent<ObjectSubObjects>().m_SubObjects = [];
                break;
            case "other render type": source.m_Meshes[0].m_Mesh = new RenderPrefabBase(); break;
            case "optional slots":
                source.m_Meshes[0].m_Mesh = null;
                source.m_Meshes[0].m_IsPlaceholder = true;
                break;
            case "locked replacements":
                Part(shortTower).geometryAsset.Path = path;
                goto case "locked tall replacement";
            case "locked tall replacement": Part(tallTower, 1).geometryAsset.Path = path; break;
            case "locked last": Part(source, 1).geometryAsset.Path = path; break;
            case "locked first of two":
            case "locked first of three":
            case "locked sole": Part(source).geometryAsset.Path = path; break;
            case "rejected conversion": Part(source).geometryAsset.Reject = true; break;
            case "failed widening": Part(source).FailWiden = true; break;
            case "exception during widening": Part(source).Failure = new InvalidOperationException(); break;
            case "wrapped write failure":
                Part(source, 1).Failure = new InvalidOperationException("Converter", new IOException("write failed"));
                break;
        }
        var factory = new TowerFactory(system, report, preview ? new PreviewGeometry() : null).Init();
        var result = factory.Create("Example", source.name, 10, 12) as ObjectGeometryPrefab;
        var expected = scenario is "complete" or "optional slots" or "other render type" or "child only"
            or "placeholder alone" or "all replacements" or "meshless with replacements";
        var label = $"{scenario}, preview={preview}";
        Check((result != null) == expected && factory.Cached == expected, label + " result/cache");
        Check(report.FailedRoads == (expected ? 0 : 1), label + " report");
        if (scenario.StartsWith("locked"))
        {
            Check(diagnostics.FileError is IOException && diagnostics.FileError == Mod.Log.LastReadFailure,
                label + " original lock exception");
            // The permanent creation boundary forwards only terminal file failures.
            if (!preview && report.FailedRoads != 0) report.Observe(diagnostics.FileError!);
            Check((report.FileError != null) == !preview, label + " file notification");
        }
        else if (scenario == "wrapped write failure")
            Check(report.FileError == Part(source, 1).Failure!.InnerException, label + " original write error");
        else Check(diagnostics.FileError == null && report.FileError == null, label + " spurious file error");

        if (expected)
        {
            Check(result!.m_Meshes.Length == source.m_Meshes.Length &&
                ReferenceEquals(result, factory.Create("Example", source.name, 10, 12)), label + " complete cache");
            if (scenario != "meshless with replacements")
            {
                Check(result.TryGet<ObjectSubObjects>(out var objects), label + " attachments");
                var child = objects.m_SubObjects.Single();
                Check(child.m_Position.x == 3 && child.m_ParentMesh == (scenario == "child only" ? -1 : 1),
                    label + " shifted child");
                if (child.m_ParentMesh >= 0)
                    Check(result.m_Meshes[child.m_ParentMesh].m_Mesh?.name == "source1" &&
                        result.m_Meshes[1].m_Position.x == 3 && result.m_Meshes[1].m_RequireState == 3 &&
                        result.m_Meshes[1].m_Rotation == 21, label + " parent");
            }
            if (scenario == "optional slots")
                Check(result.m_Meshes[0].m_Mesh == null && result.m_Meshes[0].m_IsPlaceholder &&
                    result.m_Meshes[0] != source.m_Meshes[0], label + " optional record");
            if (scenario == "other render type")
                Check(result.m_Meshes[0].m_Mesh == source.m_Meshes[0].m_Mesh, label + " optional render");
            if (scenario is "all replacements" or "meshless with replacements")
            {
                var concrete = factory.Created.OfType<ObjectGeometryPrefab>().Where(p => p != result).ToArray();
                Check(concrete.Length == 2 && concrete.All(p => p.TryGet<SpawnableObject>(out var links) &&
                    links.m_Placeholders.Single() == result), label + " replacement ownership");
            }
        }
        Check(source.TryGet<ObjectSubObjects>(out var original) && original.m_SubObjects.All(p => p.m_Position.x == 2),
            label + " shared input");
        cases++;
    }
}
finally { File.Delete(path); }
Console.WriteLine($"PASS {cases} tower assembly cases with native stand-ins and real file locks.");
