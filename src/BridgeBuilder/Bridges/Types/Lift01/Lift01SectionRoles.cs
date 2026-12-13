using Game.Prefabs;

namespace BridgeBuilder.Bridges;
// Native Train/Highway/Alley Side sections contain only Side-layer pieces.
// Shoulders contain Surface (plus Bottom/Top) pieces. Resolve selected-network
// semantics through its native layer fields, including subsection wrappers.
internal static class Lift01SectionRoles
{
    internal static Lift01NetworkData.Role[] Resolve(NetSectionInfo[] occurrences, BridgeRoadContext context)
    {
        var selection = new MovableSectionGraph.SideSelection(occurrences, context);
        var roles = new Lift01NetworkData.Role[occurrences.Length];
        for (var i = Numeric_Types_Lift01_Lift01SectionRoles_cs.Values.I32[0]; i < occurrences.Length; i++)
            roles[i] = selection.IsSide(i) ? Lift01NetworkData.Role.Side : Lift01NetworkData.Role.Deck;

        return roles;
    }
}

// Embedded numerical arrays: Types_Lift01_Lift01SectionRoles_cs
internal static class Numeric_Types_Lift01_Lift01SectionRoles_cs
{
    static Numeric_Types_Lift01_Lift01SectionRoles_cs() {}
    internal static HardcodedNumbers Values => GenerationParameters.Get<HardcodedNumbers>("BridgeBuilder.Bridges.Numeric_Types_Lift01_Lift01SectionRoles_cs.Values", () => HardcodedNumbers.Load("Types_Lift01_Lift01SectionRoles_cs"));
}
