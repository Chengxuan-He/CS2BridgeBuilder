using System;
using System.Linq;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;
internal static class Lift05SectionRoles
{
    internal static Lift05NetworkData.Role[] Resolve(NetSectionInfo[] occurrences)
    {
        if (occurrences == null) throw new InvalidOperationException("Missing road sections.");
        var roles = new Lift05NetworkData.Role[occurrences.Length];
        for (var i = Numeric_Types_Lift05_Lift05SectionRoles_cs.Values.I32[0]; i < occurrences.Length; i++)
        {
            var item = occurrences[i];
            if (item == null || item.m_Section == null)
                throw new InvalidOperationException("Missing road section.");
            // The native exception is the intersection-only median occurrence.
            // Ordinary medians, shoulders and side sections retain the three span branches.
            var intersectionOnly = (item.m_RequireAll ?? Array.Empty<NetPieceRequirements>()).Contains(NetPieceRequirements.Intersection) || (item.m_RequireAny?.Length == Numeric_Types_Lift05_Lift05SectionRoles_cs.Values.I32[1] && item.m_RequireAny[Numeric_Types_Lift05_Lift05SectionRoles_cs.Values.I32[2]] == NetPieceRequirements.Intersection);
            roles[i] = item.m_Median && intersectionOnly ? Lift05NetworkData.Role.IntersectionMedian : Lift05NetworkData.Role.Span;
        }

        return roles;
    }
}

// Embedded numerical arrays: Types_Lift05_Lift05SectionRoles_cs
internal static class Numeric_Types_Lift05_Lift05SectionRoles_cs
{
    static Numeric_Types_Lift05_Lift05SectionRoles_cs() {}
    internal static HardcodedNumbers Values => GenerationParameters.Get<HardcodedNumbers>("BridgeBuilder.Bridges.Numeric_Types_Lift05_Lift05SectionRoles_cs.Values", () => HardcodedNumbers.Load("Types_Lift05_Lift05SectionRoles_cs"));
}
