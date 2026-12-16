using System.Reflection;
using System.Reflection.Emit;
using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Colossal.OdinSerializer;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;

// Match the metadata of the game's attribute without requiring a game installation.
namespace Colossal.OdinSerializer { public sealed class OdinSerializeAttribute : Attribute { } }
namespace Colossal.IO.AssetDatabase
{
    public interface IPrefabBase { bool isBuiltin { get; } PrefabAsset? asset { get; set; } }
}

public class ProviderSection : NetSectionPrefab
{
    [OdinSerialize] private NetLanePrefab? _lane;
    [OdinSerialize, NonSerialized] private RenderPrefab? _mesh;
    [OdinSerialize] public NetLanePrefab? OtherLink { get; private set; }
    [OdinSerialize] public HashSet<object> Dependencies { get; private set; } = [];
    public (NetLanePrefab? Lane, RenderPrefab? Mesh) Links => (_lane, _mesh);
    public void Set(NetLanePrefab lane, RenderPrefab mesh) => (_lane, _mesh, OtherLink) = (lane, mesh, lane);
}

public class RenderPrefab : PrefabBase { }
public class ProviderLane : NetLanePrefab { public RenderPrefab[] Meshes = []; }

internal static class DynamicDependencyCases
{
    private sealed class ExternalAsset : UnityEngine.ScriptableObject, Colossal.IO.AssetDatabase.IPrefabBase
    {
        public bool isBuiltin { get; set; }
        public Colossal.IO.AssetDatabase.PrefabAsset? asset { get; set; }
    }

    private sealed class OpaqueSection : NetSectionPrefab
    {
        [OdinSerialize] public PrefabBase Link
        {
            get => throw new Exception("Source getter executed");
            set => throw new Exception("Source setter executed");
        }
    }

    internal static void Run(Action<bool, string> check)
    {
        var provider = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("MeshProvider"),
            AssemblyBuilderAccess.Run).DefineDynamicModule("Assets");
        Type External(Type type) => provider.DefineType("Custom" + type.Name, TypeAttributes.Public, type).CreateType()!;
        var sectionType = External(typeof(ProviderSection));
        var laneType = External(typeof(ProviderLane));
        var meshType = External(typeof(RenderPrefab));
        SerializedContainerCases.Run(External, check);
        foreach (var kind in new[] { "builtin", "bound", "native", "custom" })
        {
            var section = (ProviderSection)Activator.CreateInstance(sectionType)!;
            var lane = (ProviderLane)Activator.CreateInstance(laneType)!;
            var mesh = (RenderPrefab)Activator.CreateInstance(kind == "native" ? typeof(RenderPrefab) : meshType)!;
            mesh.isBuiltin = kind == "builtin";
            if (kind == "bound") mesh.asset = new();
            var sourceAsset = mesh.asset;
            var sourceId = BridgeAssetInfo.NewPrefabName();
            mesh.name = "mesh_" + sourceId;
            lane.Meshes = [mesh, mesh];
            section.Set(lane, mesh);
            section.Dependencies.Add(mesh);
            var road = new RoadPrefab { name = "road", m_Sections = [new() { m_Section = section }] };
            var deck = new Deck(road, DeckKind.Road, road.name, 12, null);
            var owner = BridgeAssetInfo.NewPrefabName();
            var report = new ExportReport();
            var cloner = new BridgeDeckCloner(new PrefabGraphCloner(new(), new(), report, false, owner));
            var (main, other) = cloner.CloneDecks(deck, deck, owner, BridgeAssetInfo.CarriedDeckName(owner, true), report);
            var nodes = cloner.Nodes.ToList();
            var plan = BridgeDeckProducts.Create(nodes, owner, main, other);
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            var copy = (ProviderSection)plan.Main.m_Sections![0].m_Section!;
            var otherCopy = ((NetGeometryPrefab)nodes.Single(n => n.IsRoot && n.Target != plan.Main).Target)
                .m_Sections![0].m_Section;
            var savedLane = (ProviderLane)copy.Links.Lane!;
            var savedMesh = copy.Links.Mesh!;
            var borrow = kind is "builtin" or "bound";
            check(copy != section && copy == otherCopy && savedLane != null && savedLane != lane &&
                savedLane == copy.OtherLink && savedLane.Meshes.Length == 2 && savedLane.Meshes.All(m => m == savedMesh),
                "Lost an Odin field, an automatic property, or an alias across decks");
            check(savedMesh.GetType() == mesh.GetType() && (savedMesh == mesh) == borrow &&
                nodes.Count(n => n.NeedsSave && n.Target == savedMesh) == (borrow ? 0 : 1),
                "Wrong mesh ownership or provider type");
            check(copy.Dependencies != section.Dependencies && copy.Dependencies.Single() == savedMesh,
                "Odin set did not preserve the mesh alias");
            var branch = (ProviderSection)PrefabGraphCloner.CopyProviderForBranch(copy, "movement")!;
            check(branch != copy && branch.GetType() == copy.GetType() && branch.name == "movement" &&
                branch.Links == copy.Links && branch.Dependencies != copy.Dependencies &&
                branch.Dependencies.Single() == savedMesh && branch.asset == null,
                "Moving branch lost a provider field or adopted a source asset");
            try { PrefabGraphCloner.CopyProviderForEdit(copy); throw new Exception("Edit admitted an unbound graph"); }
            catch (InvalidOperationException) { }
            foreach (var node in nodes.Where(n => n.NeedsSave))
                check(BridgeAssetInfo.TryFileOwner(node.Target.name, out var id) && id == owner &&
                    !node.Target.name.Contains(sourceId), "Source UUID claimed a private output");
            copy.Set(savedLane!, new RenderPrefab());
            try { BridgeDeckProducts.RequireBoundNetworks(nodes, plan); throw new Exception("Escaped Odin mesh accepted"); }
            catch (InvalidOperationException) { }
            copy.Set(savedLane!, savedMesh);
            var external = new ExternalAsset();
            copy.Dependencies.Add(external);
            try { BridgeDeckProducts.RequireBoundNetworks(nodes, plan); throw new Exception("Escaped IPrefabBase accepted"); }
            catch (InvalidOperationException) { }
            external.isBuiltin = true;
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            external.isBuiltin = false;
            external.asset = new();
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            foreach (var node in nodes.Where(n => n.NeedsSave)) node.Target.asset = new();
            check(section.Links == (lane, mesh) && section.Dependencies.Single() == mesh &&
                lane.Meshes.All(m => m == mesh) && mesh.asset == sourceAsset &&
                section.asset == null && lane.asset == null, "Registration leaked to provider objects");
        }
        var opaque = new OpaqueSection { asset = new() };
        var source = new RoadPrefab { m_Sections = [new() { m_Section = opaque }] };
        RoadPrefab Clone() => (RoadPrefab)new PrefabGraphCloner(new(), new(), new(), false, "owner").CloneNet(source, "root");
        check(Clone().m_Sections![0].m_Section == opaque, "Inspected a bound provider's internal properties");
        opaque.asset = null;
        try { Clone(); throw new Exception("Unsupported serialized property accepted"); }
        catch (InvalidOperationException e) when (e.GetBaseException().Message.Contains("Cannot safely copy")) { }
        Console.WriteLine("PASS dynamic provider fields, meshes, owner names, dual-deck aliases and save preflight.");
    }
}
