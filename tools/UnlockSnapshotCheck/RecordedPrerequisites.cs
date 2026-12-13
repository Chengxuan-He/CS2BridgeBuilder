using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

internal static class RecordedPrerequisites
{
    internal static void Run(Action<bool, string> check)
    {
        const string trussId = "971bf1cf514571340be61c80b7c703d7";
        const string artDecoId = "0068b29c98fe44141817b4474ac3b78a";
        const string aggregateId = "832dd95516847474bb6e013c831b5f7e";
        var report = new ExportReport();
        var truss = new TrussViaductBridgeGenerator(report, null);
        var artDeco = new ArtDecoViaductBridgeGenerator(report, null);
        var target = new NetGeometryPrefab { name = "private deck" };
        var original = target.AddComponent<Unlockable>();
        var created = new List<PrefabBase>();
        var resources = AssetDatabase.global.resources;
        var map = resources.prefabsMap;
        void Missing(BridgeGeneratorBase generator, string id, string label)
        {
            int before = report.Failures;
            check(!generator.ApplyUnlocks(target, new(), created) && report.Failures == before + 1 &&
                report.LastError is InvalidOperationException error && error.Message.Contains(id) &&
                target.GetComponent<Unlockable>() == original && created.Count == 0, label);
        }
        AssetDatabase.global.resources = null!;
        Missing(truss, trussId, "uninitialized native resources");
        AssetDatabase.global.resources = resources;
        resources.prefabsMap = null!;
        Missing(truss, trussId, "uninitialized native GUID map");
        resources.prefabsMap = map;
        Missing(truss, trussId, "missing truss viaduct prerequisite");
        map[trussId] = map[artDecoId] = null;
        Missing(truss, trussId, "resolved truss viaduct key with no prefab");
        Missing(artDeco, artDecoId, "resolved Art Deco key with no prefab");
        map[trussId] = map[artDecoId] = new object();
        Missing(truss, trussId, "wrong truss resource type");
        Missing(artDeco, artDecoId, "wrong Art Deco resource type");

        var world = World.DefaultGameObjectInjectionWorld!;
        var milestone = new PrefabBase { name = "Recorded milestone" };
        map[trussId] = milestone;
        map[artDecoId] = milestone;
        Missing(artDeco, "dac41b9bc6a90d14c8594948b57efb5c", "partial Art Deco dependency list rejected before gate replacement");
        var e = new Entity(9001);
        world.Prefabs.All[e] = milestone;
        world.EntityManager.All[e] = new State { Requirements = [new() { m_Prefab = e, m_Flags = UnlockFlags.RequireAll }] };
        world.Prefabs.ClearedSlots.Add(milestone);
        Missing(truss, milestone.GetPrefabID().ToUrlSegment(), "resolved GUID with cleared registered slot");
        world.Prefabs.ClearedSlots.Clear();
        check(truss.ApplyUnlocks(target, new(), created) &&
            target.GetComponent<Unlockable>()?.m_RequireAll?.Single() == milestone,
            "valid truss prerequisite creates the original native unlock gate");

        bool rejected = false;
        map[aggregateId] = milestone;
        try { BridgeRecordedPrefabs.Require<AggregateNetPrefab>(aggregateId); }
        catch (InvalidOperationException error) { rejected = error.Message.Contains(nameof(AggregateNetPrefab)); }
        check(rejected, "unrelated native prefab cannot become an aggregate");
        var aggregate = new AggregateNetPrefab();
        map[aggregateId] = aggregate;
        check(BridgeRecordedPrefabs.Require<AggregateNetPrefab>(aggregateId) == aggregate, "native aggregate identity retained");
    }
}

// The source-linked generators exercise only their unlock path.
internal sealed class TowerFactory { }
internal readonly struct RoadEdge { }
internal abstract class BridgeGeneratorBase(ExportReport report, TowerFactory? towers)
{
    protected readonly ExportReport _report = report;
    protected readonly TowerFactory? _towers = towers;
    internal abstract string StyleId { get; }
    internal abstract bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant, List<PrefabBase> created);
    protected abstract bool HasRecordedConstruction { get; }
    protected abstract Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant,
        TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right);
}
internal static class TrussViaductConstruction
{
    internal static Task ApplyAsync(NetGeometryPrefab target, TowerFactory factory, float width) => throw new NotSupportedException();
}
internal static class ArtDecoViaductConstruction
{
    internal static Task ApplyAsync(NetGeometryPrefab target, TowerFactory factory, float width) => throw new NotSupportedException();
}
