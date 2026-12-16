using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using Colossal.OdinSerializer;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using System.Reflection;
using System.Reflection.Emit;

internal static class PersistentReferenceCases
{
    private sealed class ProviderSettings : UnityEngine.ScriptableObject { }
    private sealed class Section : NetSectionPrefab
    {
        [OdinSerialize] public RoadPrefab Parent = null!;
        [OdinSerialize] public List<RoadPrefab> Aliases = [];
        [OdinSerialize] public ProviderSettings? Settings;
        [NonSerialized] public ProviderSettings? Cache;
    }
    private sealed class Branch : NetSectionPrefab
    {
        public List<Branch> Links = [];
        public NetSectionInfo? Occurrence;
        public RoadPrefab? Parent;
        public NetLanePrefab? SharedLane;
    }

    internal static void Run(Action<bool, string> check)
    {
        foreach (string binding in new[] { "unbound", "builtin", "backed" })
        {
            var road = new RoadPrefab { name = "custom", isBuiltin = binding == "builtin" };
            if (binding == "backed") road.asset = new();
            var section = new Section { Parent = road, Aliases = [road, road] };
            road.m_Sections = [new() { m_Section = section }];
            var deck = new Deck(road, DeckKind.Road, road.name, 12, null);
            var report = new ExportReport();
            var owner = BridgeAssetInfo.NewPrefabName();
            BridgeDeckCloner Cloner() => new(new PrefabGraphCloner(new(), new(), report, false, owner));
            if (binding == "unbound")
            {
                int before = UnityEngine.Object.ViewsDestroyed;
                using (var cancelled = Cloner()) cancelled.CloneDecks(deck, null, owner, null, report);
                check(UnityEngine.Object.ViewsDestroyed == before + 1, "Cancelled composition leaked a reserved network");
            }
            using var cloner = Cloner();
            var (work, _) = cloner.CloneDecks(deck, null, owner, null, report);
            var nodes = cloner.Nodes.ToList();
            var plan = BridgeDeckProducts.Create(nodes, owner, work, null, cloner);
            var output = (Section)plan.Main.m_Sections![0].m_Section!;
            var expected = binding == "unbound" ? plan.Main : road;
            check(output.Parent == expected && output.Aliases.All(p => p == expected) &&
                output != section && section.Parent == road && section.Aliases.All(p => p == road),
                "A provider link targets a discarded network or changed a bound reference");
            output.Cache = new ProviderSettings();
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            var settings = new ProviderSettings();
            output.Settings = settings;
            var map = AssetDatabase.global.resources.unityObjectsMap;
            void Reject()
            {
                try { BridgeDeckProducts.RequireBoundNetworks(nodes, plan); }
                catch (InvalidOperationException ex) when (ex.Message.Contains("persistent asset mapping")) { return; }
                throw new Exception("Accepted a session-only Unity reference");
            }
            Reject();
            check(!map.TryGetGuid(settings, out _), "Preflight registered a borrowed object");
            const string native = "5c18a8153f49e0e489a4038d1945e0f5";
            const string overlap = "5d0c2b3e7a404774aa86d6450e488633";
            map.Links.Add(settings, native);
            Reject(); // A dynamic object cannot borrow a stable key.
            settings.Persistent = true;
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            map.Links[settings] = overlap;
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            map.Other = new ProviderSettings { Persistent = true };
            Reject(); // Forward and reverse mappings must agree.
            map.Other = null;
            foreach (var key in new[] { "", "temporary", Guid.Empty.ToString("N"),
                Guid.NewGuid().ToString("N"), overlap[..^1] + "4" })
            {
                map.Links[settings] = key;
                Reject(); // A prior save may assign a session key to a persistent object.
            }
            map.Links.Remove(settings);
            Reject();
        }
        BothDecks(check);
        SameDeck(check);
        TypedParent(check);
        Console.WriteLine("PASS dynamic and typed network back-links, role-specific cycles, reservations and stable Unity keys.");
    }

    private static void SameDeck(Action<bool,string> check)
    {
        foreach (var mode in new[] { "parent", "occurrence", "bound" })
        {
            var road = new RoadPrefab { name = "repeated" };
            if (mode == "bound") road.asset = new();
            var lane = new NetLanePrefab { name = "ordinary" };
            var parent = new Branch { name = "branch", SharedLane = lane };
            var child = new Branch { name = "child", Links = [parent] };
            parent.Links = [child, child];
            var occurrence = new NetSectionInfo { m_Section = parent };
            road.m_Sections = [occurrence];
            if (mode == "occurrence") child.Occurrence = occurrence;
            else child.Parent = road;
            var report = new ExportReport();
            var owner = BridgeAssetInfo.NewPrefabName();
            var deck = new Deck(road, DeckKind.Road, road.name, 12, null);
            using var cloner = new BridgeDeckCloner(new PrefabGraphCloner(new(), new(), report, false, owner));
            var (main, carried) = cloner.CloneDecks(deck, deck, owner, BridgeAssetInfo.CarriedDeckName(owner, true), report);
            var nodes = cloner.Nodes.ToList();
            var plan = BridgeDeckProducts.Create(nodes, owner, main, carried, cloner);
            BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
            var roots = nodes.Where(n=>n.IsRoot).Select(n=>(RoadPrefab)n.Target).ToArray();
            var a = (Branch)roots[0].m_Sections![0].m_Section!;
            var b = (Branch)roots[1].m_Sections![0].m_Section!;
            check((a == b) == (mode == "bound") && a.SharedLane == b.SharedLane && a.SharedLane != lane,
                "Lost sharing or copied the wrong branches: " + mode);
            foreach (var root in roots)
            {
                var entry = root.m_Sections![0];
                var copy = (Branch)entry.m_Section!;
                var leaf = copy.Links[0];
                check(copy != parent && leaf != child && leaf == copy.Links[1] && leaf.Links.Single() == copy,
                    "Lost a cycle or a repeated alias");
                check(mode == "occurrence" ? leaf.Occurrence == entry : leaf.Parent == (mode == "bound" ? road : root),
                    "A child points at the other deck: " + mode);
            }
            check(road.m_Sections[0] == occurrence && occurrence.m_Section == parent && parent.Links[0] == child &&
                child.Links[0] == parent && (mode == "occurrence" ? child.Occurrence == occurrence : child.Parent == road),
                "Changed a source back-link");
        }
    }

    private static void TypedParent(Action<bool,string> check)
    {
        var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("TypedRoadProvider"),
            AssemblyBuilderAccess.Run).DefineDynamicModule("Roads");
        var roadType = module.DefineType("CustomRoad", TypeAttributes.Public, typeof(RoadPrefab)).CreateType()!;
        var provider = module.DefineType("CustomSection", TypeAttributes.Public, typeof(NetSectionPrefab));
        provider.DefineField("Parent", roadType, FieldAttributes.Public);
        var type = provider.CreateType()!;
        var link = type.GetField("Parent")!;
        foreach (bool bound in new[] { false, true })
        {
            var road = (RoadPrefab)Activator.CreateInstance(roadType)!;
            road.name = "typed";
            if (bound) road.asset = new();
            var source = (NetSectionPrefab)Activator.CreateInstance(type)!;
            link.SetValue(source, road);
            road.m_Sections = [new() { m_Section = source }];
            var report = new ExportReport();
            var owner = BridgeAssetInfo.NewPrefabName();
            var deck = new Deck(road, DeckKind.Road, road.name, 12, null);
            using var cloner = new BridgeDeckCloner(new PrefabGraphCloner(new(), new(), report, false, owner));
            try
            {
                var (work, _) = cloner.CloneDecks(deck, null, owner, null, report);
                check(bound, "Accepted an unrepresentable typed network back-link");
                var nodes = cloner.Nodes.ToList();
                var plan = BridgeDeckProducts.Create(nodes, owner, work, null, cloner);
                BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
                check(ReferenceEquals(link.GetValue(plan.Main.m_Sections![0].m_Section), road), "Lost a bound provider link");
            }
            catch (InvalidOperationException error) when (!bound &&
                error.GetBaseException() is ArgumentException && error.ToString().Contains("CustomSection.Parent")) { }
            check(ReferenceEquals(link.GetValue(source), road) && source.asset == null && (road.asset != null) == bound,
                "Bound a source to a new asset or modified it after a failed copy");
        }
    }

    private static void BothDecks(Action<bool, string> check)
    {
        var first = new RoadPrefab { name = "first" };
        var second = new RoadPrefab { name = "second" };
        first.m_Sections = [new() { m_Section = new Section { Parent = first, Aliases = [second] } }];
        second.m_Sections = [new() { m_Section = new Section { Parent = second, Aliases = [first] } }];
        var report = new ExportReport();
        var owner = BridgeAssetInfo.NewPrefabName();
        using var cloner = new BridgeDeckCloner(new PrefabGraphCloner(new(), new(), report, false, owner));
        Deck Select(RoadPrefab road) => new(road, DeckKind.Road, road.name, 12, null);
        var (main, carried) = cloner.CloneDecks(Select(first), Select(second), owner,
            BridgeAssetInfo.CarriedDeckName(owner, false), report);
        var nodes = cloner.Nodes.ToList();
        var plan = BridgeDeckProducts.Create(nodes, owner, main, carried, cloner);
        var other = (RoadPrefab)nodes.Single(n => n.IsRoot && n.Target != plan.Main).Target;
        var a = (Section)plan.Main.m_Sections![0].m_Section!;
        var b = (Section)other.m_Sections![0].m_Section!;
        check(a.Parent == plan.Main && a.Aliases.Single() == other &&
            b.Parent == other && b.Aliases.Single() == plan.Main, "Lost cross-deck references");
        BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
    }
}

namespace Colossal.IO.AssetDatabase
{
    public interface IComponentBase { }
    internal sealed class AssetDatabase
    {
        public static readonly AssetDatabase global = new();
        public AssetDatabase resources => this;
        public AssetDatabase unityObjectsMap => this;
        public readonly Dictionary<UnityEngine.Object, string> Links = new();
        public UnityEngine.Object? Other;
        public bool TryGetGuid(UnityEngine.Object obj, out string key) => Links.TryGetValue(obj, out key!);
        public bool TryGetObject(string key, out UnityEngine.Object obj)
        {
            obj = Other ?? Links.FirstOrDefault(pair => pair.Value == key).Key!;
            return obj != null;
        }
    }
}
