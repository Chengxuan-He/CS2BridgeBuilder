using System.Threading.Tasks;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Bridges;
internal sealed class ArchedTrussDoubleBridgeGenerator : BridgeGeneratorBase
{
    internal ArchedTrussDoubleBridgeGenerator(ExportReport report, TowerFactory? towers) : base(report, towers)
    {
    }

    internal override string StyleId => "ArchedTrussDouble";
    protected override bool HasRecordedConstruction => true;
    internal override bool SelectedRoadUnlocks => true;

    protected override async Task ConstructRecordedAsync(NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory, float targetWidth, RoadEdge left, RoadEdge right)
    {
        await RecordedSteelSpan.ConstructAsync(target, factory, targetWidth, StyleId + "Arch", ArchedTrussConstruction.NativeName, ArchedTrussConstruction.Parameters.F32, ArchedTrussConstruction.Data, ArchedTrussConstruction.Origins, minimumHeight: ArchedTrussConstruction.MinimumHeight);
        await RecordedSteelSpan.ConstructAsync(target, factory, targetWidth, StyleId + "Straight", ArchedTrussHollowConstruction.NativeName, ArchedTrussDoubleStraight.Parameters.F32, ArchedTrussDoubleStraight.Data, ArchedTrussDoubleStraight.Origins, ArchedTrussDoubleStraight.FrameTransforms, minimumHeight: ArchedTrussHollowConstruction.MinimumHeight, appendSections: true, interpolateSourceChannels: true);
        // Both complete authored pieces span the same native edge. The arch owns its preferred span.
        target.GetComponent<Bridge>().m_SegmentLength = ArchedTrussConstruction.Length;
        // The bearings meet the lower straight truss, whose palette differs from the arch.
        var lowerParameters = ArchedTrussDoubleStraight.Parameters.F32;
        var bearingPalette = new Color[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[0]];
        for (var i = Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[1]; i < bearingPalette.Length; i++)
            bearingPalette[i] = new Color(lowerParameters[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[2] + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[3] * i], lowerParameters[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[4] + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[5] * i], lowerParameters[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[6] + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[7] * i], lowerParameters[Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[8] + Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs.Values.I32[9] * i]);
        await ArchedTrussPier.AttachAsync(target, factory, targetWidth, bearingPalette: bearingPalette);
    }
}

internal static class ArchedTrussDoubleConstruction
{
    internal const string NativeName = ArchedTrussConstruction.NativeName;
    internal const string ResourceAnchorName = ArchedTrussConstruction.ResourceAnchorName;
    internal const string Icon = "coui://bridgebuilderui/BridgeArchedTrussDouble.svg";
    internal static float RoadWidth => ArchedTrussConstruction.RoadWidth;
    internal static float StructureWidth => ArchedTrussConstruction.StructureWidth;
    internal static float Length => ArchedTrussConstruction.Length;
    internal static float AuxiliaryHeight => ArchedTrussHollowConstruction.AuxiliaryHeight;
}

// Embedded numerical arrays: Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs
internal static class Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs
{
    static Numeric_Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs()
    {
    }

    internal static HardcodedNumbers Values => HardcodedNumbers.Load("Types_ArchedTrussDouble_ArchedTrussDoubleBridgeGenerator_cs");
}
