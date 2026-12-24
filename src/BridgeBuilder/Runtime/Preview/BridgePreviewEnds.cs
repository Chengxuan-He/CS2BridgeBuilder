namespace BridgeBuilder.Runtime;

// Ordinals are shared with CheckPreviewCourses.mjs. Inner interfaces own no exposed section.
internal enum PreviewConnection { Continue, DeadEnd, Join }
internal enum PreviewClosure { Beam, Solid, Native, None }
internal enum PreviewSection { Standard, RaisedSides, Overhead }

internal readonly struct PreviewEnd
{
    internal readonly PreviewConnection Connection;
    internal readonly PreviewClosure Closure;
    internal bool Free => Connection == PreviewConnection.DeadEnd;
    internal bool Solid => Closure == PreviewClosure.Solid;
    internal PreviewEnd(PreviewConnection connection, PreviewClosure closure)
    {
        Connection = connection;
        Closure = closure;
    }
    internal static readonly PreviewEnd Join = new(PreviewConnection.Join, PreviewClosure.None);
}

internal readonly struct BridgePreviewEnds
{
    internal readonly PreviewEnd Start, End;
    internal readonly PreviewSection Section;
    internal BridgePreviewEnds(int[] values) : this(
        new((PreviewConnection)values[1], (PreviewClosure)values[2]),
        new((PreviewConnection)values[3], (PreviewClosure)values[4]), (PreviewSection)values[5]) {}
    private BridgePreviewEnds(PreviewEnd start, PreviewEnd end, PreviewSection section)
    {
        Start = start;
        End = end;
        Section = section;
    }
    internal BridgePreviewEnds Reverse() => new(End, Start, Section);
    internal bool HasHead => Start.Free || End.Free;
}
