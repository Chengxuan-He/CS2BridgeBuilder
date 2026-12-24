using System;
using System.Collections.Generic;
using CS2Mods.Shared.Infrastructure;

namespace BridgeBuilder.Bridges;

/// <summary>Explicit routing by persisted style ID, never by localized text or a fallback family.</summary>
internal static class BridgeGeneratorRouter
{
    private static readonly IReadOnlyDictionary<string, Func<ExportReport, TowerFactory?, BridgeGeneratorBase>>
        Routes = new Dictionary<string, Func<ExportReport, TowerFactory?, BridgeGeneratorBase>>(StringComparer.Ordinal)
    {
        ["ClarkStreet"] = (report, towers) => new ClarkStreetBridgeGenerator(report, towers),
        ["SwingBridge"] = (report, towers) => new SwingBridgeGenerator(report, towers),
        ["DIYArtDecoOlympic"] = (report, towers) => new DIYArtDecoOlympicBridgeGenerator(report, towers),
        ["DIYArtDecoFourthStreet"] = (report, towers) => new DIYArtDecoFourthStreetBridgeGenerator(report, towers),
        ["DIYTruss"] = (report, towers) => new DIYTrussBridgeGenerator(report, towers),
        ["DIYTrussApproach"] = (report, towers) => new DIYTrussApproachBridgeGenerator(report, towers),
        ["DIYParisian"] = (report, towers) => new DIYParisianBridgeGenerator(report, towers),
        ["ArchedTruss"] = (report, towers) => new ArchedTrussBridgeGenerator(report, towers),
        ["ArchedTrussDouble"] = (report, towers) => new ArchedTrussDoubleBridgeGenerator(report, towers),
        ["ArchedTrussHollow"] = (report, towers) => new ArchedTrussHollowBridgeGenerator(report, towers),
        ["GOViaduct"] = (report, towers) => new GOViaductBridgeGenerator(report, towers),
        ["Nanpu"] = (report, towers) => new NanpuBridgeGenerator(report, towers),
        ["Lupu"] = (report, towers) => new LupuBridgeGenerator(report, towers),
        ["ArtDecoViaduct"] = (report, towers) => new ArtDecoViaductBridgeGenerator(report, towers),
        ["TrussViaduct"] = (report, towers) => new TrussViaductBridgeGenerator(report, towers),
        ["ArcPedestrian"] = (report, towers) => new ArcPedestrianBridgeGenerator(report, towers),
        ["CoveredPedestrian"] = (report, towers) => new CoveredPedestrianBridgeGenerator(report, towers),
        ["WoodenCovered"] = (report, towers) => new WoodenCoveredBridgeGenerator(report, towers),
        ["CoveredWood"] = (report, towers) => new CoveredWoodBridgeGenerator(report, towers),
        ["Suspension"] = (report, towers) => new SuspensionBridgeGenerator(report, towers),
        ["SuspensionDouble"] = (report, towers) => new SuspensionDoubleBridgeGenerator(report, towers),
        ["Suspension01"] = (report, towers) => new Suspension01BridgeGenerator(report, towers),
        ["Suspension02"] = (report, towers) => new Suspension02BridgeGenerator(report, towers),
        ["SuspensionGolden"] = (report, towers) => new SuspensionGoldenBridgeGenerator(report, towers),
        ["GoldenGate"] = (report, towers) => new GoldenGateBridgeGenerator(report, towers),
        ["GoldenGateDouble"] = (report, towers) => new GoldenGateDoubleBridgeGenerator(report, towers),
        ["Extradosed01"] = (report, towers) => new Extradosed01BridgeGenerator(report, towers),
        ["Extradosed02"] = (report, towers) => new Extradosed02BridgeGenerator(report, towers),
        ["Extradosed03"] = (report, towers) => new Extradosed03BridgeGenerator(report, towers),
        ["ExtradosedLarge"] = (report, towers) => new ExtradosedLargeBridgeGenerator(report, towers),
        ["CableStayed"] = (report, towers) => new CableStayedBridgeGenerator(report, towers),
        ["TrussArch"] = (report, towers) => new TrussArchBridgeGenerator(report, towers),
        ["TrussArch01"] = (report, towers) => new TrussArch01BridgeGenerator(report, towers),
        ["TrussArch02"] = (report, towers) => new TrussArch02BridgeGenerator(report, towers),
        ["TrussArch03"] = (report, towers) => new TrussArch03BridgeGenerator(report, towers),
        ["TiedArch"] = (report, towers) => new TiedArchBridgeGenerator(report, towers),
        ["Draw01"] = (report, towers) => new Draw01BridgeGenerator(report, towers),
        ["Draw02"] = (report, towers) => new Draw02BridgeGenerator(report, towers),
        ["Draw03"] = (report, towers) => new Draw03BridgeGenerator(report, towers),
        ["Lift01"] = (report, towers) => new Lift01BridgeGenerator(report, towers),
        ["Lift02"] = (report, towers) => new Lift02BridgeGenerator(report, towers),
        ["Lift05"] = (report, towers) => new Lift05BridgeGenerator(report, towers),
        ["Lift03"] = (report, towers) => new Lift03BridgeGenerator(report, towers),
        ["Lift04"] = (report, towers) => new Lift04BridgeGenerator(report, towers),
        ["PedestrianDraw01"] = (report, towers) => new PedestrianDraw01BridgeGenerator(report, towers),
        ["PedestrianDraw02"] = (report, towers) => new PedestrianDraw02BridgeGenerator(report, towers),
        ["Quay"] = (report, towers) => new QuayBridgeGenerator("Quay", report, towers),
        ["QuayShallow"] = (report, towers) => new QuayBridgeGenerator("QuayShallow", report, towers),
        ["QuayDeep"] = (report, towers) => new QuayBridgeGenerator("QuayDeep", report, towers),
        ["Pier"] = (report, towers) => new PierBridgeGenerator("Pier", report, towers),
        ["LeisurePier02"] = (report, towers) => new PierBridgeGenerator("LeisurePier02", report, towers),
        ["LeisurePier03"] = (report, towers) => new PierBridgeGenerator("LeisurePier03", report, towers),
        ["LeisurePier04"] = (report, towers) => new PierBridgeGenerator("LeisurePier04", report, towers),
        ["FerryPier"] = (report, towers) => new PierBridgeGenerator("FerryPier", report, towers),
        ["FishingPier"] = (report, towers) => new PierBridgeGenerator("FishingPier", report, towers),
        ["OilPier"] = (report, towers) => new PierBridgeGenerator("OilPier", report, towers),
        ["Dam"] = (report, towers) => new DamBridgeGenerator(report, towers),
        ["Grand"] = (report, towers) => new GrandBridgeGenerator(report, towers),
    };

    internal static BridgeGeneratorBase? Create(string? styleId, ExportReport report, TowerFactory? towers)
    {
        if (styleId != null && Routes.TryGetValue(styleId, out var create)) return create(report, towers);
        report.Failed(styleId ?? "<none>", new NotSupportedException(
            $"No bridge generator is registered for selected style '{styleId}'."));
        return null;
    }
}

