using System;
using System.Collections.Generic;
using System.Linq;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;

// One immutable hierarchy plan supplies both the skinned visuals and their native
// functional carriers. Selection-dependent branches remain native, not pre-rolled.
internal static partial class MovableNestedRoadObjects
{
    internal sealed class Node : IEquatable<Node>
    {
        internal readonly ObjectPrefab Source;
        internal readonly bool Merged;
        internal readonly ObjectSubObjectInfo[] Records;
        internal readonly Node[] Children;
        internal readonly bool NeedsGroupIdentity;
        private readonly int _hash;

        internal Node(ObjectPrefab source)
            : this(source, false, Array.Empty<ObjectSubObjectInfo>(), Array.Empty<Node>()) { }

        internal Node(ObjectPrefab source, bool merged, ObjectSubObjectInfo[] records, Node[] children)
        {
            Source = source;
            Merged = merged;
            Records = records;
            Children = children;
            NeedsGroupIdentity = merged && source.GetComponent<SpawnableObject>()?.m_RandomizationGroup == null &&
                (source.Has<UtilityObject>() || source.Has<EffectSource>() ||
                 children.Any(child => !child.Merged || child.NeedsGroupIdentity));
            _hash = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(source) * 397 ^ merged.GetHashCode();
            foreach (var child in children) _hash = unchecked(_hash * 397 ^ child._hash);
        }

        public bool Equals(Node? other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other == null || _hash != other._hash) return false;
            var pairs = new Stack<(Node Left, Node Right)>();
            pairs.Push((this, other));
            while (pairs.Count != 0)
            {
                var (left, right) = pairs.Pop();
                if (ReferenceEquals(left, right)) continue;
                if (!ReferenceEquals(left.Source, right.Source) || left.Merged != right.Merged ||
                    left.Children.Length != right.Children.Length) return false;
                for (int i = 0; i < left.Children.Length; i++) pairs.Push((left.Children[i], right.Children[i]));
            }
            return true;
        }

        public override bool Equals(object? other) => other is Node node && Equals(node);
        public override int GetHashCode() => _hash;
    }

    internal static Node Plan(ObjectPrefab source) => Build(source, null, null);

    internal static Node[] Plans(IReadOnlyList<ObjectSubObjectInfo> placements, int[]? modes = null)
    {
        // Modes: 1 direct moving root, 0 retained stationary root, -1 omitted gap.
        var plans = new Node[placements.Count];
        var native = new HashSet<ObjectPrefab>();
        var merged = new List<Node>();
        var stationary = new Stack<ObjectPrefab>();
        for (int i = 0; i < plans.Length; i++)
        {
            var source = placements[i]?.m_Object;
            if (source == null) throw new InvalidOperationException("Missing selected road attachment at index " + i + ".");
            plans[i] = modes == null || modes[i] == 1 ? Build(source, native, merged) : new Node(source);
            if (modes?[i] == 0) stationary.Push(source);
        }
        while (stationary.Count > 0)
        {
            var source = stationary.Pop();
            if (!native.Add(source)) continue;
            foreach (var child in ResolvedChildren(source)) stationary.Push(child.m_Object);
        }

        // Either retained branch already contributes its entire native closure.
        // Reuse that identity for implicit random groups, then rebuild only the
        // ancestors whose child selection changed, in child-before-parent order.
        if (native.Count == 0) return plans;
        var replacements = new Dictionary<ObjectPrefab, Node>();
        Node Replace(Node node) => node.Merged && replacements.TryGetValue(node.Source, out var replacement)
            ? replacement : node;
        foreach (var node in merged)
        {
            if (native.Contains(node.Source) && node.NeedsGroupIdentity)
                replacements[node.Source] = new Node(node.Source);
            else if (node.Children.Any(child => child.Merged && replacements.ContainsKey(child.Source)))
                replacements[node.Source] = new Node(node.Source, true, node.Records, node.Children.Select(Replace).ToArray());
        }
        for (int i = 0; i < plans.Length; i++) plans[i] = Replace(plans[i]);
        return plans;
    }

    internal static ObjectSubObjectInfo[] ResolvedChildren(ObjectPrefab source)
    {
        if (source == null) throw new InvalidOperationException("Missing attachment hierarchy root.");
        // ObjectInitializeSystem skips unresolved child objects. Use the same ordered
        // records for ancestry, visual transforms and the private carrier's child slots.
        var records = source.GetComponent<ObjectSubObjects>()?.m_SubObjects;
        if (records == null) return Array.Empty<ObjectSubObjectInfo>();
        return Array.Exists(records, child => child?.m_Object == null)
            ? Array.FindAll(records, child => child?.m_Object != null) : records;
    }

    private static bool Deterministic(ObjectSubObjectInfo entry)
        => entry.m_Probability == 100 && entry.m_ParentMesh >= 0 && entry.m_ParentMesh < 1000;

    private static bool CanMerge(ObjectPrefab source, bool selectedRoot)
        => source is StaticObjectPrefab obj && !source.Has<PlaceholderObject>() &&
            (selectedRoot || !source.Has<ThemeObject>()) &&
            (!source.Has<EffectSource>() || source.Has<StreetLightObject>()) &&
            (obj.m_Meshes ?? Array.Empty<ObjectMeshInfo>()).All(CanMergePart);

    private static bool CanMergePart(ObjectMeshInfo part)
    {
        if (part == null) throw new InvalidOperationException("Missing attachment mesh record.");
        return part.m_RequireState == 0 && part.m_Mesh is RenderPrefab render &&
            TowerFactory.CanMergeRender(render, new HashSet<RenderPrefab>());
    }

    private static Node Build(ObjectPrefab root, HashSet<ObjectPrefab>? native, List<Node>? merged)
    {
        // A conditional occurrence keeps native identity even if the same source
        // is also eligible elsewhere. Both paths participate in ancestry checks.
        var done = new Dictionary<(ObjectPrefab, bool), Node>();
        var active = new HashSet<ObjectPrefab>();
        var pending = new Stack<(ObjectPrefab Source, bool Eligible, ObjectSubObjectInfo[]? Exit, bool Merge)>();
        pending.Push((root, true, null, false));
        while (pending.Count != 0)
        {
            var (source, eligible, records, merge) = pending.Pop();
            if (records == null)
            {
                if (done.ContainsKey((source, eligible))) continue;
                if (!active.Add(source))
                    throw new InvalidOperationException("Nested attachment contains an ancestry cycle: " + source.name);
                records = ResolvedChildren(source);
                merge = eligible && CanMerge(source, source == root);
                pending.Push((source, eligible, records, merge));
                for (int i = records.Length - 1; i >= 0; i--)
                    pending.Push((records[i].m_Object, merge && Deterministic(records[i]), null, false));
                continue;
            }
            active.Remove(source);
            if (!merge)
            {
                native?.Add(source);
                done.Add((source, eligible), new Node(source));
                continue;
            }
            var children = new Node[records.Length];
            for (int i = 0; i < records.Length; i++)
                children[i] = done[(records[i].m_Object, Deterministic(records[i]))];
            var node = new Node(source, true, records.ToArray(), children);
            done.Add((source, eligible), node);
            merged?.Add(node);
        }
        return done[(root, true)];
    }

    internal static ObjectPrefab Carrier(string owner, Node root, List<PrefabBase> created,
        Dictionary<Node, ObjectPrefab> cache)
    {
        var pending = new Stack<(Node Node, ObjectSubObjectInfo[] Children, int Next)>();
        ObjectPrefab Copy(Node node)
        {
            if (!node.Merged) return node.Source;
            if (cache.TryGetValue(node, out var existing)) return existing;
            var output = MovableRoadObjectCarrier.Create(owner, (StaticObjectPrefab)node.Source, created,
                preserveSelection: true);
            cache.Add(node, output);
            if (output.TryGet<ObjectSubObjects>(out var subObjects))
            {
                // Even an entirely unresolved list may still be present on the clone.
                var children = node.Records.Length == 0 ? Array.Empty<ObjectSubObjectInfo>()
                    : new ObjectSubObjectInfo[node.Records.Length];
                subObjects.m_SubObjects = children;
                if (children.Length != 0) pending.Push((node, children, 0));
            }
            else if (node.Records.Length != 0)
                throw new InvalidOperationException("Missing attachment children on the carrier for " + node.Source.name + ".");
            return output;
        }

        var result = Copy(root);
        while (pending.Count != 0)
        {
            var (node, children, index) = pending.Pop();
            var input = node.Records[index];
            if (index + 1 < children.Length) pending.Push((node, children, index + 1));
            children[index] = new ObjectSubObjectInfo
            {
                m_Object = Copy(node.Children[index]), m_Position = input.m_Position,
                m_Rotation = input.m_Rotation, m_ParentMesh = input.m_ParentMesh,
                m_GroupIndex = input.m_GroupIndex, m_Probability = input.m_Probability
            };
        }
        return result;
    }
}
