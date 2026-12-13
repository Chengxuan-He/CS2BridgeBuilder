using Game.Prefabs;

namespace BridgeBuilder.Bridges;
internal static class Lift03SectionRoles
{
    internal static Lift03NetworkData.MainRole[] ResolveMain(NetSectionInfo[] sections, BridgeRoadContext context)
    {
        var sides = SideSections(sections, context);
        var result = new Lift03NetworkData.MainRole[sections.Length];
        for (var i = Numeric_Types_Lift03_Lift03SectionRoles_cs.Values.I32[0]; i < result.Length; i++)
            result[i] = sides[i] ? Lift03NetworkData.MainRole.Side : Lift03NetworkData.MainRole.Deck;
        return result;
    }

    internal static Lift03NetworkData.AuxiliaryRole[] ResolveAuxiliary(NetSectionInfo[] sections, BridgeRoadContext context)
    {
        var sides = SideSections(sections, context);
        var result = new Lift03NetworkData.AuxiliaryRole[sections.Length];
        for (var i = Numeric_Types_Lift03_Lift03SectionRoles_cs.Values.I32[1]; i < result.Length; i++)
            result[i] = sections[i].m_Median ? Lift03NetworkData.AuxiliaryRole.Median : sides[i] ? Lift03NetworkData.AuxiliaryRole.Side : Lift03NetworkData.AuxiliaryRole.TrackOrShoulder;
        return result;
    }

    // Both recorded Side sections contain only native Side-layer pieces. Shoulders,
    // lanes and medians also contain Surface/Bottom/Top. Names and widths are irrelevant.
    private static bool[] SideSections(NetSectionInfo[] sections, BridgeRoadContext context)
    {
        var selection = new MovableSectionGraph.SideSelection(sections, context);
        var result = new bool[sections.Length];
        for (var i = Numeric_Types_Lift03_Lift03SectionRoles_cs.Values.I32[2]; i < sections.Length; i++)
            result[i] = selection.IsSide(i);

        return result;
    }
}

// Embedded numerical arrays: Types_Lift03_Lift03SectionRoles_cs
internal static class Numeric_Types_Lift03_Lift03SectionRoles_cs
{
    static Numeric_Types_Lift03_Lift03SectionRoles_cs() {}
    internal static HardcodedNumbers Values => GenerationParameters.Get<HardcodedNumbers>("BridgeBuilder.Bridges.Numeric_Types_Lift03_Lift03SectionRoles_cs.Values", () => HardcodedNumbers.Load("Types_Lift03_Lift03SectionRoles_cs"));
}
