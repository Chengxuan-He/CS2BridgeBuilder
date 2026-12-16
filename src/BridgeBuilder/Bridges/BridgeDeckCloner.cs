using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BridgeBuilder.Bridges;

// The shared cloner normally treats a third-party prefab as a borrowed dependency.
// A deck root must instead be a private network, even when the same source is used twice.
internal sealed class BridgeDeckCloner : IDisposable
{
    private readonly PrefabGraphCloner _graph;
    private readonly List<PrefabCloneNode> _nodes = new();
    private readonly Dictionary<string, NetGeometryPrefab> _reserved = new(StringComparer.Ordinal);
    private ExportReport? _report;

    internal BridgeDeckCloner(PrefabGraphCloner graph) => _graph = graph;
    internal IReadOnlyList<PrefabCloneNode> Nodes => _nodes;

    internal (NetGeometryPrefab Main, NetGeometryPrefab? Auxiliary) CloneDecks(
        Deck main, Deck? auxiliary, string name, string? auxiliaryName, ExportReport report)
    {
        _report = report;
        // Allocate a final identity only if a serialized provider field actually
        // points back to an unbound selected network. Resolve by input identity,
        // with the current role taking precedence for a twice-selected road.
        var repeated = _graph.PersistentDeck && auxiliaryName != null && ReferenceEquals(main.Prefab, auxiliary?.Prefab);
        var root = CloneRoot(main.Prefab, name, auxiliary?.Prefab, auxiliaryName, repeated);
        var carried = auxiliary != null && auxiliaryName != null
            ? CloneRoot(auxiliary.Prefab, auxiliaryName, main.Prefab, name) : null;
        // Neither deck is edited until both copies have been acquired.
        Prepare(main, root, report);
        if (carried != null) Prepare(auxiliary!, carried, report);
        return (root, carried);
    }

    private static void Prepare(Deck deck, NetGeometryPrefab target, ExportReport report)
    {
        if (target is not RoadPrefab road) return;
        var ui = road.components.OfType<UIObject>().FirstOrDefault();
        if (ui != null) ui.m_Icon = string.Empty;
        if (deck.Road != null) SpeedLimitFix.Apply(road, deck.Road, report);
    }

    private static Type NativeType(NetGeometryPrefab source)
    {
        var type = source.GetType();
        while (type.Assembly != typeof(PrefabBase).Assembly) type = type.BaseType!;
        return type;
    }

    internal NetGeometryPrefab? TakeReserved(NetGeometryPrefab work)
    {
        if (!_reserved.TryGetValue(work.name, out var product)) return null;
        _reserved.Remove(work.name);
        return product;
    }

    public void Dispose()
    {
        foreach (var product in _reserved.Values)
        {
            try { UnityEngine.Object.DestroyImmediate(product); }
            catch (Exception exception) { _report?.Warning("Reserved network cleanup: " + exception); }
        }
        _reserved.Clear();
    }

    private NetGeometryPrefab CloneRoot(NetGeometryPrefab source, string name,
        NetGeometryPrefab? other, string? otherName, bool repeated = false)
    {
        NetGeometryPrefab? SelectedRoot(NetGeometryPrefab input)
        {
            var role = ReferenceEquals(input, source) ? name : ReferenceEquals(input, other) ? otherName : null;
            if (role == null) return null;
            if (_reserved.TryGetValue(role, out var product)) return product;
            product = (NetGeometryPrefab)ScriptableObject.CreateInstance(NativeType(input));
            if (product == null) throw new InvalidOperationException("Cannot reserve a bridge network.");
            _reserved.Add(role, product);
            product.name = role;
            product.prefab = product;
            return product;
        }

        if (source == null || source.components == null)
            throw new InvalidOperationException("The selected network is no longer available.");
        var first = _graph.Nodes.Count;
        NetGeometryPrefab? view = null;
        try
        {
            var native = typeof(PrefabBase).Assembly;
            var type = source.GetType();
            // Preview projects foreign records. Persistent graphs copy their serialized
            // fields too, including any additional links to dynamic road children.
            bool customSections = source.m_Sections?.Any(s => s != null && s.GetType().Assembly != native) == true;
            if (customSections || (type.Assembly != native && !RoadBuilderCompatibility.OwnsPrefab(source)))
            {
                type = NativeType(source);
                view = (NetGeometryPrefab)ScriptableObject.CreateInstance(type);
                foreach (var field in SerializedFields.Of(type))
                    if (field.Name != nameof(PrefabBase.components) && field.Name != nameof(PrefabBase.isDirty))
                        field.SetValue(view, field.GetValue(source));
                if (customSections && !_graph.PersistentDeck)
                    view.m_Sections = source.m_Sections!.Select(NativeSection).ToArray();
                // Borrow components only as inputs to the graph cloner. Never
                // attach them through an API that reassigns component.prefab.
                view.components.AddRange(source.components);
            }

            // CloneNet can return a borrowed dependency or an existing registered
            // network. Neither is an editable deck. Its copy path already owns
            // component allocation and the individual section occurrences.
            var target = (NetGeometryPrefab)_graph.CloneNet(view ?? source, name,
                _graph.PersistentDeck ? SelectedRoot : null, repeated ? source : null);
            if (target == null || target == source || target == view || target.asset != null ||
                ReferenceEquals(source.components, target.components))
                throw new InvalidOperationException($"Cannot acquire a private bridge deck '{name}'.");
            return target;
        }
        finally
        {
            // Keep the original provenance, including for cleanup of a failed
            // preview. The temporary view is never registered, adopted or saved.
            for (int i = first; i < _graph.Nodes.Count; i++)
            {
                var node = _graph.Nodes[i];
                _nodes.Add(node.IsRoot && view != null
                    ? new PrefabCloneNode(source, node.Target, true, node.NeedsSave, node.ReplacementAsset)
                    : node);
            }
            if (view != null)
            {
                view.components.Clear();
                UnityEngine.Object.DestroyImmediate(view);
            }
        }
    }

    private static NetSectionInfo NativeSection(NetSectionInfo source)
    {
        if (source == null || source.GetType() == typeof(NetSectionInfo)) return source!;
        var copy = new NetSectionInfo();
        foreach (var field in SerializedFields.Of(typeof(NetSectionInfo)))
            field.SetValue(copy, field.GetValue(source));
        return copy;
    }
}
