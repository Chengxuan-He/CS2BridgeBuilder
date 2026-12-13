using System;
using BridgeBuilder.Bridges;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using General = Game.Prefabs.CompositionFlags.General;
using Side = Game.Prefabs.CompositionFlags.Side;

internal static class SelectionCases
{
    internal static void Run()
    {
        Entity a = new(1), b = new(2), c = new(3), d = new(4), piece = new(5);
        var children = new BufferLookup<NetSubSection>();
        var pieces = new BufferLookup<NetSectionPiece>();
        var data = new ComponentLookup<NetPieceData>();
        var selection = new BridgeSectionSelection.Source(children, pieces, data);
        var flags = new CompositionFlags { m_General = General.Elevated };
        var checks = 0;
        void Run(bool allowed, params NetGeometrySection[] sections)
        {
            int before = NetCompositionHelpers.NativeCalls;
            try { selection.GetCompositionPieces(new(), new NativeArray<NetGeometrySection>(sections), flags); }
            catch (InvalidOperationException) when (!allowed && NetCompositionHelpers.NativeCalls == before)
            { checks++; return; }
            if (!allowed || NetCompositionHelpers.NativeCalls != before + 1)
                throw new Exception($"Incorrect native call boundary in check {checks + 1}.");
            checks++;
        }

        var root = new NetGeometrySection(a);
        children[a] = [new(a)];
        Run(false, root);
        children[a] = [new(b)];
        children[b] = [new(a)];
        Run(false, root);
        Run(true, new NetGeometrySection(a, Required: General.Tunnel));
        children[b] = [new(default)];
        Run(false, root);
        children[b] = [new(d)];
        Run(false, root); // Missing child buffer.
        children[d] = [];
        Run(false, root); // Missing leaf buffer.
        pieces[d] = [new(piece)];
        Run(false, root); // Missing piece data.
        foreach (var value in new[] { float.PositiveInfinity, float.NegativeInfinity, float.NaN })
        {
            data[piece] = new(value);
            Run(false, root);
        }
        data[piece] = new(12);
        children[c] = [new(d)];
        children[a] = [new(b, General.Elevated), new(c)];
        Run(true, root, new NetGeometrySection(c), root);
        children[c] = [new(a)]; // Shadowed cycle.
        Run(true, root);
        children[a] = [new(c, General.Tunnel), new(b)];
        Run(true, root);
        children[a] = [new(default), new(b)];
        Run(false, root); // A missing first choice cannot select the fallback.
        children[a] = [new(b)];
        pieces[d] = [new(default, false), new(piece)];
        Run(true, root);
        pieces[d] = [new(default, false, true)];
        Run(false, root);

        flags = new CompositionFlags { m_General = General.Invert | General.Flip, m_Left = Side.AbruptEnd, m_Right = Side.Transition };
        var left = new NetGeometrySection(a, NetSectionFlags.Left);
        if (!BridgeSectionSelection.TrySection(left, flags, out var occurrence, out var local)
            || local != (NetSectionFlags.Right | NetSectionFlags.Invert)
            || occurrence.m_Left != (Side.AbruptEnd | Side.Transition) || occurrence.m_Right != 0)
            throw new Exception("Wrong occurrence orientation.");
        children[a] = [new(a, Local: NetSectionFlags.Left), new(d, Local: NetSectionFlags.Right)];
        pieces[d] = [new(piece)];
        Run(true, left);
        Run(false, new NetGeometrySection(a, NetSectionFlags.Right));

        const int depth = 50000;
        for (var i = 1; i < depth; i++) children[new Entity(i)] = [new(new Entity(i + 1))];
        children[new Entity(depth)] = [];
        pieces[new Entity(depth)] = [new(piece)];
        Run(true, root);
        children[new Entity(depth)] = [new(a)];
        Run(false, root);
        Run(true, new NetGeometrySection(default, Required: General.Node));
        Console.WriteLine($"PASS {checks} native selection boundary cases, including a chain of {depth} and its back edge.");
    }
}
