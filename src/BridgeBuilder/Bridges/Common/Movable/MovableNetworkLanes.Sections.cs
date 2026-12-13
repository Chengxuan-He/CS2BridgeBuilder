using System;
using System.Reflection;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

internal sealed partial class MovableNetworkLanes
{
    private BridgeSectionSelection.Source SectionSource() => new(
        GetBufferLookup<NetSubSection>(true), GetBufferLookup<NetSectionPiece>(true),
        GetComponentLookup<NetPieceData>(true));

    // SelectCompositionJob computes the actual edge and node masks. Inspect the
    // queued requests without consuming them before CreateCompositionJob follows
    // those subsection chains internally. Cached compositions need no lookup.
    private void ResolvePendingSections<T>(NativeQueue<T> queue) where T : unmanaged
    {
        if (queue.IsEmpty()) return;
        var prefabField = Field("m_Prefab");
        var ownerField = Field("m_Entity");
        var compositionField = Field("m_CompositionData");
        var edgeFlags = Field("m_EdgeFlags");
        var startFlags = Field("m_StartFlags");
        var endFlags = Field("m_EndFlags");
        var roots = GetBufferLookup<NetGeometrySection>(true);
        var selection = SectionSource();
        foreach (object request in queue.AsReadOnly())
        {
            var prefab = (Entity)prefabField.GetValue(request);
            var owner = (Entity)ownerField.GetValue(request);
            var existing = (Game.Net.Composition)compositionField.GetValue(request);
            if (!EntityManager.HasComponent<NetGeometryData>(prefab) ||
                !roots.TryGetBuffer(prefab, out var sections))
                throw new InvalidOperationException($"Missing native road geometry for {prefab}.");
            if (existing.m_Edge == Entity.Null)
                selection.Require(sections.AsNativeArray(), (CompositionFlags)edgeFlags.GetValue(request));
            if (!EntityManager.HasComponent<Game.Net.Edge>(owner)) continue;
            if (existing.m_StartNode == Entity.Null)
                selection.Require(sections.AsNativeArray(), (CompositionFlags)startFlags.GetValue(request));
            if (existing.m_EndNode == Entity.Null)
                selection.Require(sections.AsNativeArray(), (CompositionFlags)endFlags.GetValue(request));
        }

        static FieldInfo Field(string name) => typeof(T).GetField(name, Instance)
            ?? throw new MissingFieldException(typeof(T).FullName, name);
    }

    // Native m_SectionIndex counts only selected roots that emit pieces, in composition
    // traversal order. Recover original root occurrences by replaying native selection
    // on one root at a time; do not interpret that compact index as a source array index.
    internal int[] SectionRoots(Entity composition)
    {
        RequirePrivateWorld();
        var prefab = EntityManager.GetComponentData<PrefabRef>(composition).m_Prefab;
        var flags = EntityManager.GetComponentData<NetCompositionData>(composition).m_Flags;
        if (!GetBufferLookup<NetGeometrySection>(true).TryGetBuffer(prefab, out var sections))
            throw new InvalidOperationException($"Missing native road sections on {prefab}.");
        var pieces = EntityManager.GetBuffer<NetCompositionPiece>(composition, true);
        var selection = SectionSource();
        using var selected = new NativeList<NetCompositionPiece>(Allocator.Temp);
        var result = new int[pieces.Length];
        var cursor = 0;
        for (var i = 0; i < sections.Length; i++)
        {
            var root = (flags.m_General & CompositionFlags.General.Invert) != 0
                ? sections.Length - 1 - i : i;
            using var input = new NativeArray<NetGeometrySection>(new[] { sections[root] }, Allocator.Temp);
            selected.Clear();
            // The helper itself applies Invert/Flip and selects the first matching
            // subsection chain, including the native alternate piece condition.
            selection.GetCompositionPieces(selected, input, flags);
            if (selected.Length == 0) continue;
            for (var j = 0; j < selected.Length; j++, cursor++)
            {
                result[cursor] = root;
            }
        }
        return result;
    }
}
