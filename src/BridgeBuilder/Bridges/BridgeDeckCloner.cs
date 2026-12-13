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
internal sealed class BridgeDeckCloner
{
    private readonly PrefabGraphCloner _graph;
    private readonly List<PrefabCloneNode> _nodes = new();

    internal BridgeDeckCloner(PrefabGraphCloner graph) => _graph = graph;
    internal IReadOnlyList<PrefabCloneNode> Nodes => _nodes;

    internal (NetGeometryPrefab Main, NetGeometryPrefab? Auxiliary) CloneDecks(
        Deck main, Deck? auxiliary, string name, string? auxiliaryName, ExportReport report)
    {
        if (auxiliaryName != null && auxiliary == null)
            throw new InvalidOperationException("The selected second deck is unavailable.");
        var root = CloneRoot(main.Prefab, name);
        var carried = auxiliary != null && auxiliaryName != null
            ? CloneRoot(auxiliary.Prefab, auxiliaryName) : null;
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

    private NetGeometryPrefab CloneRoot(NetGeometryPrefab source, string name)
    {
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
                while (type.Assembly != native) type = type.BaseType!;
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

            // CloneNet performs the same root copy as CloneRoad without writing
            // an icon on an existing target returned by the shared name lookup.
            var target = (NetGeometryPrefab)_graph.CloneNet(view ?? source, name);
            if (target == null || target == source || target == view || target.asset != null ||
                _graph.Nodes.Count == first || !_graph.Nodes[first].IsRoot || !_graph.Nodes[first].NeedsSave ||
                ReferenceEquals(source.components, target.components) ||
                target.components.Any(c => c == null || c.prefab != target || source.components.Contains(c)))
                throw new InvalidOperationException($"Cannot acquire a private bridge deck '{name}'.");
            if (source.m_Sections != null)
            {
                if (target.m_Sections == null || target.m_Sections.Length != source.m_Sections.Length ||
                    ReferenceEquals(source.m_Sections, target.m_Sections))
                    throw new InvalidOperationException($"Cannot edit borrowed road sections on '{name}'.");
                for (int i = 0; i < target.m_Sections.Length; i++)
                    if (target.m_Sections[i] != null && ReferenceEquals(source.m_Sections[i], target.m_Sections[i]))
                        throw new InvalidOperationException($"Cannot edit a borrowed section occurrence on '{name}'.");
            }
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
