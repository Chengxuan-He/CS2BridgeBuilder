using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Colossal.OdinSerializer;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;

public class SectionPart : ComponentBase
{
    [OdinSerialize] public SectionPart Sibling = null!;
    [OdinSerialize] public KeyValuePair<string, RenderPrefab>? Reference;
}

public readonly struct ReadOnlyMesh
{
    [OdinSerialize] private readonly RenderPrefab _mesh;
    public ReadOnlyMesh(RenderPrefab mesh) => _mesh = mesh;
    public RenderPrefab Mesh => _mesh;
}

public sealed class FoldKeys : IEqualityComparer<string>
{
    [OdinSerialize] public RenderPrefab Anchor = null!;
    public bool Equals(string? x, string? y) => StringComparer.OrdinalIgnoreCase.Equals(x, y);
    public int GetHashCode(string key) => StringComparer.OrdinalIgnoreCase.GetHashCode(key);
}

public sealed class Label : IComparable<Label>
{
    public int Rank;
    public string Text = "";
    public RenderPrefab Mesh = null!;
    public int CompareTo(Label? other) => string.CompareOrdinal(Text, other?.Text);
}

public sealed class LabelOrder : IComparer<Label>
{
    public int Compare(Label? x, Label? y) => Nullable.Compare(x?.Rank, y?.Rank);
}

public class StoredSection : NetSectionPrefab
{
    [OdinSerialize] public SectionPart Local = null!;
    [OdinSerialize] public List<ComponentBase> Aliases = null!;
    [OdinSerialize] public Queue<object> Pending = new();
    [OdinSerialize] public Stack<RenderPrefab> Layers = new();
    [OdinSerialize] public LinkedList<RenderPrefab> Ordered = new();
    [OdinSerialize] public Dictionary<string, RenderPrefab> ByName = null!;
    [OdinSerialize] public Tuple<string, RenderPrefab> Pair = null!;
    [OdinSerialize] public (string Name, RenderPrefab Mesh) Slot;
    [OdinSerialize] public RenderPrefab[,] Matrix = new RenderPrefab[1, 2];
    [OdinSerialize] public ReadOnlyMesh ReadOnly;
    [OdinSerialize] public HashSet<string> Keys = new(StringComparer.OrdinalIgnoreCase);
    [OdinSerialize] public HashSet<object> Tags = new(System.Collections.Generic.ReferenceEqualityComparer.Instance);
    [OdinSerialize] public HashSet<object> TagAlias = null!;
    [OdinSerialize] public SortedSet<Label> Labels = new(new LabelOrder());
    [OdinSerialize] public Label First = null!;
}

internal static class SerializedContainerCases
{
    internal static void Run(Func<Type, Type> external, Action<bool, string> check)
    {
        var providerSection = external(typeof(StoredSection));
        var providerPart = external(typeof(SectionPart));
        var source = (StoredSection)Activator.CreateInstance(providerSection)!;
        var a = (SectionPart)Activator.CreateInstance(providerPart)!;
        var b = new SectionPart();
        var mesh = new RenderPrefab { name = "day" };
        var builtIn = new RenderPrefab { isBuiltin = true, name = "night" };
        a.prefab = b.prefab = source;
        a.Sibling = b;
        b.Sibling = a;
        a.Reference = new("Day", mesh);
        source.Local = a;
        source.components.AddRange([a, b]);
        source.Aliases = source.components;
        source.Pending.Enqueue(mesh);
        source.Pending.Enqueue(builtIn);
        source.Pending.Enqueue(source.Pending);
        source.Layers.Push(mesh);
        source.Layers.Push(builtIn);
        source.Ordered.AddLast(mesh);
        source.Ordered.AddLast(builtIn);
        source.ByName = new(new FoldKeys { Anchor = mesh }) { ["Day"] = mesh };
        source.Pair = Tuple.Create("Day", mesh);
        source.Slot = ("Day", mesh);
        source.ReadOnly = new(mesh);
        source.Keys.Add("Day");
        source.TagAlias = source.Tags;
        source.Tags.UnionWith([new string('x', 1), new string('x', 1), mesh, source.Tags]);
        source.First = new Label { Rank = 1, Text = "west", Mesh = mesh };
        source.Labels.Add(source.First);
        source.Labels.Add(new Label { Rank = 2, Text = "west", Mesh = builtIn });
        source.Labels.Add(new Label { Rank = 3, Text = "east", Mesh = builtIn });
        source.Matrix[0, 0] = mesh;
        source.Matrix[0, 1] = builtIn;
        var road = new RoadPrefab { name = "healthy", m_Sections = [new() { m_Section = source }] };
        var id = BridgeAssetInfo.NewPrefabName();
        var report = new ExportReport();
        var cloner = new BridgeDeckCloner(new PrefabGraphCloner(new(), new(), report, false, id));
        var deck = new Deck(road, DeckKind.Road, road.name, 12, null);
        var (main, _) = cloner.CloneDecks(deck, null, id, null, report);
        var nodes = cloner.Nodes.ToList();
        var plan = BridgeDeckProducts.Create(nodes, id, main, null);
        var saved = (StoredSection)plan.Main.m_Sections![0].m_Section!;
        var copy = (RenderPrefab)nodes.Single(n => n.Source == mesh).Target;
        void Preflight() => BridgeDeckProducts.RequireBoundNetworks(nodes, plan);
        void Reject(Action action)
        {
            try { action(); }
            catch (InvalidOperationException) { return; }
            throw new Exception("Unowned or unbound serialized link accepted");
        }
        void Verify(StoredSection result)
        {
            check(result.Local != a && result.Local == result.components[0] && result.Local.prefab == result &&
                result.Local.Sibling == result.components[1] && result.Local.Sibling.Sibling == result.Local &&
                result.Aliases == result.components, "component aliases or owner lost");
            check(result.Local.Reference is { Key: "Day", Value: var value } && value == copy &&
                result.Pair.Item2 == copy && result.Slot == ("Day", copy) && result.ReadOnly.Mesh == copy,
                "read-only or tuple link lost");
            check(result.Keys.Contains("day"), "the in-memory set comparer changed");
            check(result.Tags != source.Tags && result.Tags == result.TagAlias && result.Tags.Count == 3 &&
                result.Tags.Contains("x") && result.Tags.Contains(copy) && result.Tags.Contains(result.Tags) &&
                result.Tags.Comparer == EqualityComparer<object>.Default, "set fallback lost aliases or the private mesh");
            check(result.Labels.Count == 2 && result.Labels.Comparer == Comparer<Label>.Default &&
                result.Labels.Min!.Text == "east" && result.Labels.Max == result.First &&
                result.First != source.First && result.First.Mesh == copy, "sorted-set fallback lost the first occurrence");
            check(result.Pending.SequenceEqual([copy, builtIn, result.Pending]) &&
                result.Layers.SequenceEqual([builtIn, copy]) && result.Ordered.SequenceEqual([copy, builtIn]) &&
                result.Matrix[0, 0] == copy && result.Matrix[0, 1] == builtIn, "wrong container order or aliases");
            check(result.ByName["day"] == copy && result.ByName.Comparer is FoldKeys keys &&
                keys.Anchor == copy && keys != source.ByName.Comparer, "lost comparer or private comparer dependency");
        }
        Preflight();
        Verify(saved);
        check(report.Warnings.Count == 2 && report.Warnings.All(w => w.Contains("native default equality")),
            "missing or duplicate creation report warnings");
        check(source.Tags.Count == 4 && source.TagAlias == source.Tags && source.Tags.Contains(source.Tags) &&
            source.Tags.Contains(mesh) && source.Labels.Count == 3 && source.Labels.Comparer is LabelOrder &&
            source.First.Mesh == mesh, "default comparison leaked into the selected road");
        saved.Local = a; Reject(Preflight); saved.Local = (SectionPart)saved.components[0];
        saved.Local.Reference = new("day", mesh); Reject(Preflight); saved.Local.Reference = new("Day", copy);
        saved.Slot = ("day", mesh); Reject(Preflight); saved.Slot = ("Day", copy);
        saved.Pair = Tuple.Create("day", mesh); Reject(Preflight); saved.Pair = Tuple.Create("Day", copy);
        saved.ReadOnly = new(mesh); Reject(Preflight); saved.ReadOnly = new(copy);
        var keys = saved.Keys;
        saved.Keys = new(System.Collections.Generic.ReferenceEqualityComparer.Instance)
            { new string('a', 1), new string('a', 1) };
        Reject(Preflight);
        saved.Keys = keys;
        saved.Layers.Push(mesh); Reject(Preflight); saved.Layers.Pop();
        var queue = saved.Pending;
        saved.Pending = new([mesh]); Reject(Preflight); saved.Pending = queue;
        var comparer = (FoldKeys)saved.ByName.Comparer;
        comparer.Anchor = mesh; Reject(Preflight); comparer.Anchor = copy;
        Preflight();
        foreach (var node in nodes.Where(n => n.NeedsSave)) node.Target.asset = new();
        check(source.Local == a && a.prefab == source && a.Reference!.Value.Value == mesh &&
            source.ByName["day"] == mesh && mesh.asset == null && source.asset == null,
            "source component or asset was changed");
        var edit = (StoredSection)PrefabGraphCloner.CopyProviderForEdit(saved)!;
        Verify(edit);
        var validKeys = saved.Keys;
        saved.Keys = new(System.Collections.Generic.ReferenceEqualityComparer.Instance)
            { new string('b', 1), new string('b', 1) };
        var strictEdit = (StoredSection)PrefabGraphCloner.CopyProviderForEdit(saved)!;
        strictEdit.asset = saved.asset;
        check(strictEdit.Keys.Count == 2 && saved.Keys.Count == 2 && strictEdit.Keys != saved.Keys,
            "edits must not silently merge existing set entries");
        Reject(() => BridgeDeckProducts.RequireBoundNetworks([new(saved, strictEdit, false, true, saved.asset)], null));
        saved.Keys = validKeys;
        check(edit.Local != saved.Local && edit.asset == null && edit.Pending != saved.Pending,
            "edit retained mutable objects");
        saved.Layers.Push(mesh);
        Reject(() => PrefabGraphCloner.CopyProviderForEdit(saved));
        saved.Layers.Pop();
        check(PrefabGraphCloner.CopyProviderForEdit(plan.Main) == null, "ordinary native edit no longer native");
        var rootPart = (SectionPart)Activator.CreateInstance(providerPart)!;
        rootPart.prefab = plan.Main;
        rootPart.Sibling = rootPart;
        rootPart.Reference = new("Day", copy);
        plan.Main.components.Add(rootPart);
        var rootEdit = PrefabGraphCloner.CopyProviderForEdit(plan.Main)!;
        var editedPart = rootEdit.GetComponent<SectionPart>()!;
        check(editedPart != rootPart && editedPart == editedPart.Sibling && editedPart.prefab == rootEdit &&
            editedPart.Reference!.Value.Value == copy, "root edit discarded provider fields");
        Console.WriteLine("PASS component ownership, pairs, tuples, queue/stack order, aliases, comparers, edits and preflight.");
    }
}
