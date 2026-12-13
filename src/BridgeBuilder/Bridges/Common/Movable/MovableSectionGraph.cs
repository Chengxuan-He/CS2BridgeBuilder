using System;
using System.Collections.Generic;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;

internal static class MovableSectionGraph
{
    // Resolve an occurrence in its own orientation. Two occurrences of the same
    // prefab can select different children because of their local section flags.
    internal sealed class SideSelection
    {
        private readonly NetSectionInfo[] _roots;
        private readonly CompositionFlags _flags;
        private readonly int _firstMedian, _lastMedian;
        private readonly bool _centered;
        private readonly Dictionary<(NetSectionPrefab, CompositionFlags, NetSectionFlags), bool> _roles = new();

        internal SideSelection(NetSectionInfo[] roots, BridgeRoadContext context)
        {
            _roots = roots ?? throw new InvalidOperationException("Missing road sections.");
            _flags = context.Flags;
            // NetInitializeSystem.AddSections uses doubled ordinals, including the
            // half-slot centre of a road with no declared median.
            _firstMedian = int.MaxValue;
            _lastMedian = int.MinValue;
            for (int i = 0; i < roots.Length; ++i)
            {
                var entry = roots[i] ?? throw new InvalidOperationException("Missing road section entry.");
                if (!entry.m_Median) continue;
                _firstMedian = Math.Min(_firstMedian, i * 2);
                _lastMedian = i * 2;
            }
            _centered = _firstMedian == int.MaxValue;
            if (_centered) _firstMedian = _lastMedian = roots.Length - 1;
        }

        internal bool IsSide(int index)
        {
            var entry = _roots[index];
            var flags = index * 2 < _firstMedian ? NetSectionFlags.Left :
                index * 2 > _lastMedian ? NetSectionFlags.Right : NetSectionFlags.Median;
            if (_centered) flags |= NetSectionFlags.AlignCenter;
            if (entry.m_Invert) flags |= NetSectionFlags.Invert;
            if (entry.m_Flip) flags |= NetSectionFlags.FlipMesh | NetSectionFlags.FlipLanes;
            if (entry.m_HalfLength) flags |= NetSectionFlags.HalfLength;
            const NetPieceLayerMask all = NetPieceLayerMask.Surface | NetPieceLayerMask.Bottom |
                NetPieceLayerMask.Top | NetPieceLayerMask.Side;
            if ((entry.m_HiddenLayers & all) == all) flags |= NetSectionFlags.Hidden;
            var root = new NetGeometrySection { m_Flags = flags };
            NetCompositionHelpers.GetRequirementFlags(entry.m_RequireAll, out root.m_CompositionAll, out _);
            NetCompositionHelpers.GetRequirementFlags(entry.m_RequireAny, out root.m_CompositionAny, out _);
            NetCompositionHelpers.GetRequirementFlags(entry.m_RequireNone, out root.m_CompositionNone, out _);
            // A root excluded from this composition supplies no evidence for the
            // Side-only exception. Keep its normal node/edge branches and conditions.
            if (!BridgeSectionSelection.TrySection(root, _flags, out var occurrence, out var local)) return false;

            bool side;
            var section = entry.m_Section;
            var path = new HashSet<NetSectionPrefab>();
            while (true)
            {
                if (section == null) throw new InvalidOperationException("Missing selected road section.");
                if (_roles.TryGetValue((section, occurrence, local), out side)) break;
                if (!path.Add(section)) throw new InvalidOperationException("Cyclic road subsection dependency.");
                var selected = FirstMatch(section, occurrence, local);
                if (selected == null)
                {
                    side = OnlySidePieces(section, occurrence, local);
                    break;
                }
                section = selected.m_Section;
            }
            foreach (var visited in path) _roles.Add((visited, occurrence, local), side);
            return side;
        }

        private static NetSubSectionInfo? FirstMatch(NetSectionPrefab section, CompositionFlags flags, NetSectionFlags local)
        {
            foreach (var child in section.m_SubSections ?? Array.Empty<NetSubSectionInfo>())
            {
                if (child == null) throw new InvalidOperationException("Missing road subsection entry.");
                var branch = new NetSubSection();
                NetCompositionHelpers.GetRequirementFlags(child.m_RequireAll, out branch.m_CompositionAll, out branch.m_SectionAll);
                NetCompositionHelpers.GetRequirementFlags(child.m_RequireAny, out branch.m_CompositionAny, out branch.m_SectionAny);
                NetCompositionHelpers.GetRequirementFlags(child.m_RequireNone, out branch.m_CompositionNone, out branch.m_SectionNone);
                if (NetCompositionHelpers.TestSubSectionFlags(branch, flags, local)) return child;
            }
            return null;
        }

        private static bool OnlySidePieces(NetSectionPrefab section, CompositionFlags flags, NetSectionFlags local)
        {
            bool any = false, side = true;
            foreach (var entry in section.m_Pieces ?? Array.Empty<NetPieceInfo>())
            {
                if (entry == null || entry.m_Piece == null)
                    throw new InvalidOperationException("Missing selected road piece.");
                var piece = new NetSectionPiece();
                NetCompositionHelpers.GetRequirementFlags(entry.m_RequireAll, out piece.m_CompositionAll, out piece.m_SectionAll);
                NetCompositionHelpers.GetRequirementFlags(entry.m_RequireAny, out piece.m_CompositionAny, out piece.m_SectionAny);
                NetCompositionHelpers.GetRequirementFlags(entry.m_RequireNone, out piece.m_CompositionNone, out piece.m_SectionNone);
                bool isSide = entry.m_Piece.m_Layer == NetPieceLayer.Side;
                if (isSide) piece.m_Flags |= NetPieceFlags.Side;
                if (!NetCompositionHelpers.TestPieceFlags(piece, flags, local) &&
                    !NetCompositionHelpers.TestPieceFlags2(piece, flags, local)) continue;
                any = true;
                side &= isSide;
            }
            return any && side;
        }
    }

    // Rewriting must retain every authored occurrence, including inactive alternatives.
    // Convert pieces on entry and finish the owner only after all its children.
    internal static NetSectionPrefab Rewrite(NetSectionPrefab root,
        Dictionary<NetSectionPrefab, NetSectionPrefab> cache,
        Func<NetPiecePrefab, NetPiecePrefab> mapPiece,
        Func<NetSectionPrefab, NetSectionPrefab> writable)
    {
        if (root == null) throw new InvalidOperationException("Missing road section.");
        if (cache.TryGetValue(root, out var known)) return known;
        var pending = new Stack<(NetSectionPrefab Section, int Next, bool Changed,
            NetPieceInfo[]? Pieces, NetSubSectionInfo[]? Children)>();
        var active = new HashSet<NetSectionPrefab>();
        Push(root);
        while (pending.Count != 0)
        {
            var frame = pending.Pop();
            var children = frame.Section.m_SubSections;
            if (children == null || frame.Next == children.Length)
            {
                var output = frame.Section;
                if (frame.Changed)
                {
                    output = writable(frame.Section);
                    output.m_Pieces = frame.Pieces;
                    output.m_SubSections = frame.Children;
                }
                cache.Add(frame.Section, output);
                active.Remove(frame.Section);
                continue;
            }

            var child = children[frame.Next];
            if (child == null || child.m_Section == null)
                throw new InvalidOperationException("Missing road subsection.");
            if (!cache.TryGetValue(child.m_Section, out var result))
            {
                pending.Push(frame);
                Push(child.m_Section);
                continue;
            }
            frame.Changed |= result != child.m_Section;
            frame.Children![frame.Next++] = new NetSubSectionInfo { m_Section = result,
                m_RequireAll = child.m_RequireAll, m_RequireAny = child.m_RequireAny,
                m_RequireNone = child.m_RequireNone };
            pending.Push(frame);
        }
        return cache[root];

        void Push(NetSectionPrefab section)
        {
            if (!active.Add(section)) throw new InvalidOperationException("Cyclic road subsection dependency.");
            var changed = false;
            var pieces = section.m_Pieces == null ? null : new NetPieceInfo[section.m_Pieces.Length];
            for (int i = 0; pieces != null && i < pieces.Length; i++)
            {
                var entry = section.m_Pieces![i];
                if (entry == null || entry.m_Piece == null)
                    throw new InvalidOperationException("Missing road piece.");
                var piece = mapPiece(entry.m_Piece);
                changed |= piece != entry.m_Piece;
                pieces[i] = new NetPieceInfo { m_Piece = piece, m_Offset = entry.m_Offset,
                    m_RequireAll = entry.m_RequireAll, m_RequireAny = entry.m_RequireAny,
                    m_RequireNone = entry.m_RequireNone };
            }
            pending.Push((section, 0, changed, pieces,
                section.m_SubSections == null ? null : new NetSubSectionInfo[section.m_SubSections.Length]));
        }
    }
}
