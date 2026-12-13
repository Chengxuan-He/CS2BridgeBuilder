using Game.Prefabs;

namespace BridgeBuilder.Bridges;

// Resolve a single occurrence with the same orientation as GetCompositionPieces.
// The caller owns root ordering. The selected flags stay fixed down the child chain.
internal static partial class BridgeSectionSelection
{
    internal static bool TrySection(NetGeometrySection section, CompositionFlags flags,
        out CompositionFlags occurrence, out NetSectionFlags local)
    {
        local = section.m_Flags;
        if ((flags.m_General & CompositionFlags.General.Invert) != 0)
        {
            local ^= NetSectionFlags.Invert | NetSectionFlags.FlipLanes;
            if ((local & NetSectionFlags.Left) != 0)
                local = (local & ~NetSectionFlags.Left) | NetSectionFlags.Right;
            else if ((local & NetSectionFlags.Right) != 0)
                local = (local & ~NetSectionFlags.Right) | NetSectionFlags.Left;
        }
        if ((flags.m_General & CompositionFlags.General.Flip) != 0)
            local ^= NetSectionFlags.FlipLanes;
        section.m_Flags = local;
        occurrence = flags;
        if ((local & NetSectionFlags.Invert) != 0)
        {
            occurrence = NetCompositionHelpers.InvertCompositionFlags(flags);
            const CompositionFlags.Side keep = CompositionFlags.Side.AbruptEnd;
            occurrence.m_Left = (occurrence.m_Left & ~keep) | (flags.m_Left & keep);
            occurrence.m_Right = (occurrence.m_Right & ~keep) | (flags.m_Right & keep);
            local = NetCompositionHelpers.InvertSectionFlags(local);
        }
        return NetCompositionHelpers.TestSectionFlags(section, occurrence);
    }
}
