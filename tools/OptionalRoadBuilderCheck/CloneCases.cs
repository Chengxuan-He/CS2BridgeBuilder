using System.Reflection;
using System.Reflection.Emit;
using BridgeBuilder.Bridges;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Discovery;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Object = UnityEngine.Object;

internal static class CloneCases
{
    internal static void Run(Action<bool, string> check)
    {
        var provider = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ThirdParty"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("Roads");
        var rb = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("RoadBuilder"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("Networks");
        Type Derived(ModuleBuilder module, Type parent) =>
            module.DefineType("Custom." + parent.Name, TypeAttributes.Public, parent).CreateType()!;
        var customInfo = Derived(provider, typeof(NetSectionInfo));
        var types = new[] { typeof(RoadPrefab), typeof(TrackPrefab), typeof(PathwayPrefab) }
            .SelectMany(type => new[] { type, Derived(provider, type), Derived(rb, type) }).ToArray();
        int cases = 0, observations = 0;
        foreach (var preview in new[] { true, false })
        foreach (var type in types)
        foreach (var custom in new[] { false, true })
        {
            var source = (NetGeometryPrefab)Activator.CreateInstance(type)!;
            source.name = "registered";
            var section = new PrefabBase { name = "shared", isBuiltin = true };
            var info = (NetSectionInfo)Activator.CreateInstance(custom ? customInfo : typeof(NetSectionInfo))!;
            info.m_Section = section;
            info.m_RequireAll = [7];
            source.m_Sections = [info];
            var ui = new UIObject { prefab = source, m_Icon = "source" };
            source.components.Add(ui);
            var otherReader = source;
            var originalComponents = source.components;
            var originalSections = source.m_Sections;
            var sourceRoad = source as RoadPrefab;
            if (sourceRoad != null) sourceRoad.m_SpeedLimit = 35;
            var other = new RoadPrefab { name = "other", m_SpeedLimit = 45, m_Sections = [info] };
            var otherIcon = new UIObject { prefab = other, m_Icon = "other-icon" };
            other.components.Add(otherIcon);
            var otherDeck = new Deck(other, DeckKind.Road, other.name, 12, null);
            var metadata = sourceRoad == null ? null : new RoadBuilderRoad(sourceRoad, source.name, "", "", 0, 65, []);
            var deck = new Deck(source, DeckKind.Road, source.name, 12, metadata);
            var report = new ExportReport();
            var system = new PrefabSystem { Items = [source, other] };
            BridgeDeckCloner Cloner() => new(new PrefabGraphCloner(system, new ExportSettings(), report,
                overwriteExisting: false, dependencyOwner: "test", borrowRegisteredLanes: preview));
            void Observe()
            {
                observations++;
                check(otherReader.components == originalComponents && otherReader.components.Count == 1 &&
                    otherReader.components[0] == ui && ui.prefab == otherReader && ui.m_Icon == "source" &&
                    otherReader.m_Sections == originalSections && originalSections[0] == info &&
                    info.m_Section == section && info.m_RequireAll![0] == 7 &&
                    (sourceRoad == null || sourceRoad.m_SpeedLimit == 35), "registered road changed during cloning");
                check(other.components.Single() == otherIcon && otherIcon.prefab == other &&
                    otherIcon.m_Icon == "other-icon" && other.m_Sections![0] == info && other.m_SpeedLimit == 45,
                    "second registered road changed during cloning");
            }
            Object.Observe = Observe;
            try
            {
                var single = Cloner().CloneDecks(deck, null, "only", null, report);
                check(single.Main != source && single.Auxiliary == null, "single deck ownership");
                single.Main.m_Sections![0].m_Section = null;
                Observe();
                var mixed = Cloner().CloneDecks(otherDeck, deck, "first", "second", report);
                mixed.Main.m_Sections![0].m_RequireAll![0] = 999;
                check(mixed.Auxiliary!.m_Sections![0].m_RequireAll![0] == 7,
                    "separate roots share editable section conditions");
                mixed.Auxiliary.components.Clear();
                Observe();
                var cloner = Cloner();
                var (main, auxiliary) = cloner.CloneDecks(deck, deck, "main", "auxiliary", report);
                check(main != source && auxiliary != source && main != auxiliary && auxiliary != null, "shared root");
                check(cloner.Nodes.Count(n => n.IsRoot && n.NeedsSave && n.Source == source) == 2, "missing ownership");
                foreach (var target in new[] { main, auxiliary! })
                {
                    var icon = target.GetComponent<UIObject>()!;
                    check(icon.prefab == target && icon != ui && target.asset == null, "borrowed component or asset");
                    if (target is RoadPrefab road)
                        check(road.m_SpeedLimit == 65 && icon.m_Icon == "", "missing configured road edits");
                    check(target.m_Sections![0].m_Section == section, "shared builtin dependency copied");
                    target.m_Sections[0].m_Section = null;
                    target.m_Sections[0].m_RequireAll![0] = 99;
                    target.components.Add(new Bridge { prefab = target });
                    icon.m_Icon = "changed";
                    Observe();
                }
                var existing = (NetGeometryPrefab)Activator.CreateInstance(main.GetType())!;
                existing.name = "collision";
                existing.asset = new();
                existing.components.Add(new UIObject { prefab = existing, m_Icon = "existing" });
                system.Items = [source, existing];
                var rejected = Cloner();
                bool failed = false;
                try { rejected.CloneDecks(deck, deck, "new-main", existing.name, report); }
                catch (InvalidOperationException) { failed = true; }
                check(failed && existing.GetComponent<UIObject>()!.m_Icon == "existing", "modified existing deck");
                check(rejected.Nodes[0].Target.GetComponent<UIObject>()!.m_Icon == "source",
                    "main edits started before acquiring auxiliary");
                Observe();
                int views = Object.ViewsDestroyed;
                bool projected = custom || type.Assembly == provider.Assembly;
                Object.FailOnAllocation = projected ? 2 : 1;
                try
                {
                    Cloner().CloneDecks(deck, null, "interrupted", null, report);
                    throw new Exception("injected allocation failure was ignored");
                }
                catch (OperationCanceledException) { }
                check(Object.ViewsDestroyed == views + (projected ? 1 : 0), "interrupted clone leaked a view");
                Observe();
                cases++;
            }
            finally { Object.Observe = null; }
        }
        check(Object.ViewsDestroyed > 0, "third-party projection was not exercised");
        Console.WriteLine($"PASS {cases} deck clone scenarios, {observations} live source observations, " +
            $"{Object.ViewsDestroyed} temporary views released unregistered.");
    }
}

namespace UnityEngine
{
    public class Object
    {
        internal bool Persistent { get; set; }
        internal static bool IsPersistent(Object value) => value.Persistent;
        public string name { get; set; } = "";
        internal static Action? Observe;
        internal static int ViewsDestroyed;
        internal static int FailOnAllocation;
        public static void DestroyImmediate(Object view)
        {
            Observe?.Invoke();
            if (view is ComponentBase and not PrefabBase) return;
            if (view is not PrefabBase prefab || prefab.components.Count != 0 || prefab.asset != null)
                throw new Exception("released a view with borrowed components or a registered asset");
            if (view is NetGeometryPrefab) ViewsDestroyed++;
        }
    }
    public class ScriptableObject : Object
    {
        public static ScriptableObject CreateInstance(Type type)
        {
            Observe?.Invoke();
            if (FailOnAllocation > 0 && --FailOnAllocation == 0) throw new OperationCanceledException();
            return (ScriptableObject)Activator.CreateInstance(type)!;
        }
    }
    public class SerializeField : Attribute { }
    public class SerializeReference : Attribute { }
}
namespace Colossal.IO.AssetDatabase { public class PrefabAsset { } }
