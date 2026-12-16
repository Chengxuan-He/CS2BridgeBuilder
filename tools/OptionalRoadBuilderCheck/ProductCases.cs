using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;

internal static class ProductCases
{
    internal static void Run(Action<bool, string> check)
    {
        int cases = 0;
        foreach (var two in new[] { false, true })
        foreach (var above in new[] { false, true })
        foreach (var backed in new[] { false, true })
        {
            string id = BridgeAssetInfo.NewPrefabName();
            var road = new RoadPrefab { name = "selected", m_SpeedLimit = 40, asset = backed ? new() : null };
            var original = new UIObject { prefab = road, m_Icon = "source" };
            road.components.Add(original);
            var reader = road;
            var deck = new Deck(road, DeckKind.Road, road.name, 10, null);
            var report = new ExportReport();
            var cloner = new BridgeDeckCloner(new PrefabGraphCloner(new PrefabSystem { Items = [road] },
                new ExportSettings(), report, overwriteExisting: false, dependencyOwner: id));
            var (main, other) = cloner.CloneDecks(deck, two ? deck : null, id,
                two ? BridgeAssetInfo.CarriedDeckName(id, above) : null, report);
            var nodes = cloner.Nodes.ToList();
            var external = new RoadPrefab { isBuiltin = true, name = "existing" };
            var keep = new AuxiliaryNetInfo { m_Prefab = external };
            var link = new AuxiliaryNetInfo { m_Prefab = other!, Offset = 3 };
            main.components.Add(new AuxiliaryNets { prefab = main, m_AuxiliaryNets = two ? [keep, link] : [keep] });
            main.components.Add(new Bridge { prefab = main });
            var work = new[] { main, other };
            void Reject(Action action)
            {
                try { action(); }
                catch (InvalidOperationException) { return; }
                throw new Exception("unsafe network accepted");
            }
            Reject(() => BridgeDeckProducts.Create(nodes, "tmp", main, other));
            var bad = nodes.ToList();
            bad[0] = new PrefabCloneNode(main, main, true, true, null);
            Reject(() => BridgeDeckProducts.Create(bad, id, main, other));
            main.components.Add(original);
            Reject(() => BridgeDeckProducts.Create(nodes, id, main, other));
            main.components.Remove(original);
            // An unrelated root flag cannot appoint a third product. Leave the
            // borrowed road untouched and reject its registration at the writer.
            var unrelated = new PrefabCloneNode(reader, reader, true, true, null);
            nodes.Insert(0, unrelated);
            var plan = BridgeDeckProducts.Create(nodes, id, main, other);
            check(nodes[0] == unrelated && original.prefab == reader && reader.components.Single() == original,
                "adopted an unrelated network while transferring the selected decks");
            Reject(() => BridgeDeckProducts.RequireBoundNetworks(nodes, plan));
            nodes.RemoveAt(0);
            var result = plan.Main;
            var products = nodes.Where(n => n.NeedsSave).Select(n => n.Target).ToList();
            check(products.Count == (two ? 2 : 1) && products.Contains(result) && result.name == id &&
                products.All(p => p != road && !work.Contains(p) && p.components.All(c => c.prefab == p)),
                "non-product in save plan");
            var aux = result.GetComponent<AuxiliaryNets>()!.m_AuxiliaryNets;
            check(aux[0].m_Prefab == external && (!two || (aux[1].m_Prefab == products[1] &&
                aux[1].Offset == 3 && link.m_Prefab == other)), "incorrect carried or inherited link");
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            Reject(() => BridgeDeckProducts.RequireBoundNetworks(nodes.Append(nodes[0]).ToArray(), plan));
            Reject(() => BridgeDeckProducts.RequireBoundNetworks(nodes, null));
            Reject(() => BridgeDeckProducts.RequireBoundNetworks(cloner.Nodes, plan));
            Reject(() => BridgeDeckProducts.RequireBoundNetworks(nodes.Skip(1).ToArray(), plan));
            var imposter = new RoadPrefab { name = id };
            Reject(() => BridgeDeckProducts.RequireBoundNetworks([new(imposter, imposter, true, true, null)], plan));
            if (backed)
            {
                var edit = new RoadPrefab { asset = road.asset };
                Reject(() => BridgeDeckProducts.RequireBoundNetworks([new(road, road, true, true, road.asset)], null));
                var edits = new[] { new PrefabCloneNode(road, edit, true, true, road.asset) };
                BridgeDeckProducts.RequireBoundNetworks(edits, null);
                edit.components.Add(new LinkRecords { prefab = edit, Items = [new RoadPrefab()] });
                Reject(() => BridgeDeckProducts.RequireBoundNetworks(edits, null));
            }
            var nested = new LinkRecords { prefab = result };
            result.components.Add(nested);
            nested.Items.Add(nested);
            foreach (var foreign in new[] { main, other, new RoadPrefab(), reader }.OfType<NetGeometryPrefab>())
            {
                nested.Items.Add(new AuxiliaryNetInfo { m_Prefab = foreign });
                if (foreign.asset == null) Reject(() => BridgeDeckProducts.RequireBoundNetworks(nodes, plan));
                else BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
                nested.Items.RemoveAt(1);
            }
            result.GetComponent<UIObject>()!.m_Icon = "bridge";
            ((RoadPrefab)result).m_SpeedLimit = 50;
            check(reader.m_SpeedLimit == 40 && original.prefab == reader && reader.components.Single() == original &&
                original.m_Icon == "source" && (reader.asset != null) == backed && work.All(w => w?.asset == null),
                "a reader observed changes to the original road or registration of a working deck");
            cases++;
        }
        Console.WriteLine($"Passed {cases} product identity and implicit registration cases.");
    }

    private sealed class LinkRecords : ComponentBase { public List<object> Items = new(); }
}

namespace Game.Prefabs
{
    public class AuxiliaryNets : ComponentBase { public AuxiliaryNetInfo[] m_AuxiliaryNets = []; }
    public class AuxiliaryNetInfo { public NetPrefab m_Prefab = null!; public int Offset; }
}
namespace BridgeBuilder.Bridges { internal sealed class BridgeStyle { internal string Id = ""; } }
namespace BridgeBuilder.Runtime
{
    internal static class BridgeFileAccess { internal static string LogicalUnder(string path, string root) => path; }
}
