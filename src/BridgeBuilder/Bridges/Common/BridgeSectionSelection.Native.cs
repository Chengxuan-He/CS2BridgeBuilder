using System;
using System.Collections.Generic;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

internal static partial class BridgeSectionSelection
{
    // These lookups are borrowed only until the next ECS structural change.
    // Native selection indexes buffers directly and follows its first match
    // without cycle detection. Resolve that path before entering the helper.
    internal sealed class Source
    {
        private BufferLookup<NetSubSection> _children;
        private BufferLookup<NetSectionPiece> _pieces;
        private ComponentLookup<NetPieceData> _data;
        private readonly HashSet<Entity> _path = new();

        internal Source(BufferLookup<NetSubSection> children, BufferLookup<NetSectionPiece> pieces,
            ComponentLookup<NetPieceData> data)
        { _children = children; _pieces = pieces; _data = data; }

        internal void GetCompositionPieces(NativeList<NetCompositionPiece> output,
            NativeArray<NetGeometrySection> sections, CompositionFlags flags)
        {
            Require(sections, flags);
            NetCompositionHelpers.GetCompositionPieces(output, sections, flags, _children, _pieces);
        }

        internal void Require(NativeArray<NetGeometrySection> sections, CompositionFlags flags)
        {
            for (var i = 0; i < sections.Length; i++)
            {
                var root = sections[i];
                if (!TrySection(root, flags, out var occurrence, out var local)) continue;
                var current = root.m_Section;
                _path.Clear();
                while (true)
                {
                    if (!_path.Add(current))
                        throw new InvalidOperationException($"Cyclic native road subsection at {current}.");
                    if (!_children.TryGetBuffer(current, out var children))
                        throw new InvalidOperationException($"Missing native road subsection buffer on {current}.");
                    var child = 0;
                    while (child < children.Length &&
                        !NetCompositionHelpers.TestSubSectionFlags(children[child], occurrence, local))
                        child++;
                    if (child == children.Length) break;
                    current = children[child].m_SubSection;
                }

                if (!_pieces.TryGetBuffer(current, out var pieces))
                    throw new InvalidOperationException($"Missing native road piece buffer on {current}.");
                for (var j = 0; j < pieces.Length; j++)
                {
                    var item = pieces[j];
                    if (!NetCompositionHelpers.TestPieceFlags(item, occurrence, local) &&
                        !NetCompositionHelpers.TestPieceFlags2(item, occurrence, local)) continue;
                    if (!_data.TryGetComponent(item.m_Piece, out var data))
                        throw new InvalidOperationException($"Missing native road piece data on {item.m_Piece}.");
                    if (!float.IsFinite(data.m_Width))
                        throw new InvalidOperationException($"Native road piece {item.m_Piece} has no finite width.");
                }
            }
        }
    }
}
