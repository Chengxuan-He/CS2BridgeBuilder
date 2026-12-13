using System;
using System.Collections.Generic;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Runtime;

/// <summary>
/// Runs the game's section packing in an unregistered, disposable world. No
/// entity or prefab from this world is published to the loaded city.
/// </summary>
internal sealed class BridgePreviewComposition : IDisposable
{
    internal readonly struct Piece
    {
        internal Piece(NetPiecePrefab prefab, NetCompositionPiece composition, string sourcePath = "",
            NetSectionPrefab? rootSection = null, NetCompositionPiece? unpackedComposition = null)
        { Prefab = prefab; Composition = composition; SourcePath = sourcePath; RootSection = rootSection;
          UnpackedComposition = unpackedComposition ?? composition; }
        internal NetPiecePrefab Prefab { get; }
        internal NetCompositionPiece Composition { get; }
        // Native initialization packs offsets in place; it must receive the pre-pack record.
        internal NetCompositionPiece UnpackedComposition { get; }
        internal string SourcePath { get; }
        // Original top-level section occurrence, before native subsection selection.
        // Existing preview-only callers need no section provenance.
        internal NetSectionPrefab? RootSection { get; }
    }

    private readonly World _world = new("BridgeBuilder temporary preview composition");
    private readonly Dictionary<NetSectionPrefab, Entity> _sections = new();
    private readonly Dictionary<NetPiecePrefab, Entity> _pieces = new();
    private readonly Dictionary<Entity, NetPiecePrefab> _prefabs = new();
    private readonly Dictionary<Entity, string> _occurrences = new();
    private readonly bool _trackOccurrences;
    private bool _disposed;

    // Moving road conversion needs a distinct entity for every graph occurrence. Prefab-only
    // caching remains the default for existing preview and pricing callers.
    internal BridgePreviewComposition(bool trackOccurrences = false) => _trackOccurrences = trackOccurrences;

    internal Piece[] Compose(NetGeometryPrefab prefab, CompositionFlags flags, out NetCompositionData data,
        bool priceComposition = false, bool includeOverhead = true,
        BridgeBuilder.Bridges.BridgeRoadContext? selectedRoad = null, bool nodeComposition = false)
    {
        data = default;
        if (_disposed || prefab == null) return Array.Empty<Piece>();
        selectedRoad ??= BridgeBuilder.Bridges.BridgeRoadGeneration.Find(prefab);
        if (selectedRoad != null) flags = selectedRoad.ApplyLevel(flags);
        // Auxiliary decks use the same edge composition path as the main deck.
        // A fixed segment's custom states must not turn it into a node preview.
        if (!priceComposition && !nodeComposition) flags.m_General |= CompositionFlags.General.Edge;
        var setStates = default(CompositionFlags);
        foreach (var source in priceComposition || nodeComposition ? Array.Empty<NetEdgeStateInfo>() :
            prefab.m_EdgeStates ?? Array.Empty<NetEdgeStateInfo>())
        {
            if (source == null) continue;
            var state = new NetGeometryEdgeState();
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireAll, out state.m_CompositionAll, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireAny, out state.m_CompositionAny, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireNone, out state.m_CompositionNone, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_SetState, out state.m_State, out _);
            if (NetCompositionHelpers.TestEdgeFlags(state, flags)) setStates |= state.m_State;
        }
        flags |= setStates;
        if (selectedRoad != null) flags = selectedRoad.ApplyLevel(flags);
        var geometry = new List<NetGeometrySection>();
        AddSections(geometry, prefab.m_Sections, 0, "sections");
        if (includeOverhead && prefab.TryGet<OverheadNetSections>(out var overhead))
            AddSections(geometry, overhead.m_Sections, NetSectionFlags.Overhead, "overhead");
        // The default price includes buried utilities, unlike the visible preview.
        if (priceComposition && prefab.TryGet<UndergroundNetSections>(out var underground))
            AddSections(geometry, underground.m_Sections, NetSectionFlags.Underground, "underground");
        using var input = new NativeArray<NetGeometrySection>(geometry.ToArray(), Allocator.Temp);
        using var output = new NativeList<NetCompositionPiece>(Allocator.Temp);
        var helper = _world.GetOrCreateSystemManaged<CompositionSystem>();
        data = helper.Compose(input, output, flags, out var unpacked);
        var result = new List<Piece>();
        for (var i = 0; i < output.Length; i++)
        {
            var piece = output[i];
            if (_prefabs.TryGetValue(piece.m_Piece, out var piecePrefab))
                result.Add(new Piece(piecePrefab, piece,
                    _occurrences.TryGetValue(piece.m_Piece, out var path) ? path : "",
                    unpackedComposition: unpacked[i]));
        }
        return result.ToArray();
    }

    private void AddSections(List<NetGeometrySection> geometry, NetSectionInfo[] sections,
        NetSectionFlags sectionFlags, string sourcePath)
    {
        if (sections == null) return;
        var firstMedian = int.MaxValue;
        var lastMedian = int.MinValue;
        for (var i = 0; i < sections.Length; i++)
            if (sections[i]?.m_Median == true)
            { firstMedian = Math.Min(firstMedian, i * 2); lastMedian = Math.Max(lastMedian, i * 2); }
        if (firstMedian == int.MaxValue)
        {
            firstMedian = lastMedian = sections.Length - 1;
            sectionFlags |= NetSectionFlags.AlignCenter;
        }
        for (var i = 0; i < sections.Length; i++)
        {
            var source = sections[i];
            if (source == null) continue;
            var section = new NetGeometrySection
            {
                m_Section = source.m_Section == null ? Entity.Null :
                    Section(source.m_Section, _trackOccurrences ? sourcePath + "/" + i : ""),
                m_Offset = source.m_Offset,
                m_Flags = sectionFlags
            };
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireAll, out section.m_CompositionAll, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireAny, out section.m_CompositionAny, out _);
            NetCompositionHelpers.GetRequirementFlags(source.m_RequireNone, out section.m_CompositionNone, out _);
            if (source.m_Invert) section.m_Flags |= NetSectionFlags.Invert;
            if (source.m_Flip) section.m_Flags |= NetSectionFlags.FlipLanes | NetSectionFlags.FlipMesh;
            if (source.m_HalfLength) section.m_Flags |= NetSectionFlags.HalfLength;
            var hidden = source.m_HiddenLayers;
            if ((hidden & NetPieceLayerMask.Surface) != 0) section.m_Flags |= NetSectionFlags.HiddenSurface;
            if ((hidden & NetPieceLayerMask.Bottom) != 0) section.m_Flags |= NetSectionFlags.HiddenBottom;
            if ((hidden & NetPieceLayerMask.Top) != 0) section.m_Flags |= NetSectionFlags.HiddenTop;
            if ((hidden & NetPieceLayerMask.Side) != 0) section.m_Flags |= NetSectionFlags.HiddenSide;
            const NetPieceLayerMask all = NetPieceLayerMask.Surface | NetPieceLayerMask.Bottom |
                NetPieceLayerMask.Top | NetPieceLayerMask.Side;
            if ((hidden & all) == all) section.m_Flags |= NetSectionFlags.Hidden;
            section.m_Flags |= i * 2 < firstMedian ? NetSectionFlags.Left :
                i * 2 > lastMedian ? NetSectionFlags.Right : NetSectionFlags.Median;
            geometry.Add(section);
        }
    }

    private Entity Section(NetSectionPrefab prefab, string sourcePath)
    {
        if (_sections.TryGetValue(prefab, out var existing)) return existing;
        var manager = _world.EntityManager;
        var work = new Stack<(NetSectionPrefab Source, Entity Entity, string Path, int Next)>();
        var root = Begin(prefab, sourcePath);
        while (work.Count != 0)
        {
            var frame = work.Pop();
            var children = frame.Source.m_SubSections;
            if (children != null && frame.Next < children.Length)
            {
                var index = frame.Next++;
                work.Push(frame);
                var source = children[index];
                if (source == null) continue;
                var child = new NetSubSection();
                if (source.m_Section != null)
                    child.m_SubSection = Begin(source.m_Section,
                        _trackOccurrences ? frame.Path + "/subsections/" + index : "");
                NetCompositionHelpers.GetRequirementFlags(source.m_RequireAll, out child.m_CompositionAll, out child.m_SectionAll);
                NetCompositionHelpers.GetRequirementFlags(source.m_RequireAny, out child.m_CompositionAny, out child.m_SectionAny);
                NetCompositionHelpers.GetRequirementFlags(source.m_RequireNone, out child.m_CompositionNone, out child.m_SectionNone);
                // Reacquire buffers after every possible structural change.
                manager.GetBuffer<NetSubSection>(frame.Entity).Add(child);
                continue;
            }

            var sourcePieces = frame.Source.m_Pieces ?? Array.Empty<NetPieceInfo>();
            for (var index = 0; index < sourcePieces.Length; index++)
            {
                var source = sourcePieces[index];
                if (source == null) continue;
                var piece = new NetSectionPiece { m_Offset = source.m_Offset };
                if (source.m_Piece != null)
                {
                    piece.m_Piece = RegisterPiece(source.m_Piece, _trackOccurrences ? frame.Path + "/pieces/" + index : "");
                    piece.m_Flags = PieceFlags(source.m_Piece);
                }
                NetCompositionHelpers.GetRequirementFlags(source.m_RequireAll, out piece.m_CompositionAll, out piece.m_SectionAll);
                NetCompositionHelpers.GetRequirementFlags(source.m_RequireAny, out piece.m_CompositionAny, out piece.m_SectionAny);
                NetCompositionHelpers.GetRequirementFlags(source.m_RequireNone, out piece.m_CompositionNone, out piece.m_SectionNone);
                manager.GetBuffer<NetSectionPiece>(frame.Entity).Add(piece);
            }
            if (_trackOccurrences) _sections.Remove(frame.Source);
        }
        return root;

        // Keep back edges and missing references in their original order.
        // The native selection boundary rejects only a chosen broken path.
        Entity Begin(NetSectionPrefab source, string path)
        {
            if (_sections.TryGetValue(source, out var known)) return known;
            var entity = manager.CreateEntity();
            manager.AddBuffer<NetSubSection>(entity);
            manager.AddBuffer<NetSectionPiece>(entity);
            _sections.Add(source, entity);
            work.Push((source, entity, path, 0));
            return entity;
        }
    }

    private Entity RegisterPiece(NetPiecePrefab prefab, string sourcePath)
    {
        if (!_trackOccurrences && _pieces.TryGetValue(prefab, out var existing)) return existing;
        var manager = _world.EntityManager;
        var entity = manager.CreateEntity();
        manager.AddComponentData(entity, new NetPieceData
        {
            m_Width = prefab.m_Width, m_Length = prefab.m_Length,
            m_HeightRange = prefab.m_HeightRange, m_SurfaceHeights = prefab.m_SurfaceHeights,
            m_WidthOffset = prefab.m_WidthOffset, m_NodeOffset = prefab.m_NodeOffset,
            m_SideConnectionOffset = prefab.m_SideConnectionOffset
        });
        if (prefab.TryGet<MatchPieceVertices>(out var match))
        {
            manager.AddComponentData(entity, default(NetVertexMatchData));
            match.Initialize(manager, entity);
        }
        if (!_trackOccurrences) _pieces.Add(prefab, entity);
        _prefabs.Add(entity, prefab);
        if (_trackOccurrences) _occurrences.Add(entity, sourcePath);
        return entity;
    }

    private static NetPieceFlags PieceFlags(NetPiecePrefab prefab)
    {
        var flags = prefab.m_Layer switch
        {
            NetPieceLayer.Surface => NetPieceFlags.Surface,
            NetPieceLayer.Bottom => NetPieceFlags.Bottom,
            NetPieceLayer.Top => NetPieceFlags.Top,
            NetPieceLayer.Side => NetPieceFlags.Side,
            _ => (NetPieceFlags)0
        };
        if (prefab.meshCount != 0) flags |= NetPieceFlags.HasMesh;
        if (prefab.TryGet<NetDividerPiece>(out var divider))
        {
            if (divider.m_PreserveShape) flags |= NetPieceFlags.PreserveShape | NetPieceFlags.DisableTiling;
            if (divider.m_BlockTraffic) flags |= NetPieceFlags.BlockTraffic;
            if (divider.m_BlockCrosswalk) flags |= NetPieceFlags.BlockCrosswalk;
        }
        if (prefab.TryGet<NetPieceTiling>(out var tiling) && tiling.m_DisableTextureTiling)
            flags |= NetPieceFlags.DisableTiling;
        if (prefab.TryGet<MovePieceVertices>(out var move))
        {
            if (move.m_LowerBottomToTerrain) flags |= NetPieceFlags.LowerBottomToTerrain;
            if (move.m_RaiseTopToTerrain) flags |= NetPieceFlags.RaiseTopToTerrain;
            if (move.m_SmoothTopNormal) flags |= NetPieceFlags.SmoothTopNormal;
        }
        if (prefab.TryGet<AsymmetricPieceMesh>(out var asymmetric))
        {
            if (asymmetric.m_Sideways) flags |= NetPieceFlags.AsymmetricMeshX;
            if (asymmetric.m_Lengthwise) flags |= NetPieceFlags.AsymmetricMeshZ;
        }
        return flags;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _world.Dispose();
        _sections.Clear(); _pieces.Clear(); _prefabs.Clear(); _occurrences.Clear();
    }

    [DisableAutoCreation]
    internal sealed partial class CompositionSystem : SystemBase
    {
        protected override void OnUpdate() { }
        internal NetCompositionData Compose(NativeArray<NetGeometrySection> sections,
            NativeList<NetCompositionPiece> pieces, CompositionFlags flags, out NetCompositionPiece[] unpacked)
        {
            var selection = new Bridges.BridgeSectionSelection.Source(GetBufferLookup<NetSubSection>(true),
                GetBufferLookup<NetSectionPiece>(true), GetComponentLookup<NetPieceData>(true));
            selection.GetCompositionPieces(pieces, sections, flags);
            unpacked = pieces.AsArray().ToArray();
            var data = new NetCompositionData { m_Flags = flags };
            NetCompositionHelpers.CalculateCompositionData(ref data, pieces.AsArray(),
                GetComponentLookup<NetPieceData>(true), GetComponentLookup<NetVertexMatchData>(true));
            return data;
        }
    }
}
