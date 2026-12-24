using System;

namespace BridgeBuilder.Bridges;

/// <summary>Ordered AND of ordered OR groups. Group zero lists prototype providers, preferred first.</summary>
internal static class BridgeStyleSources
{
    internal static string[][] For(string id) => id switch
    {
        "TrussViaduct" or "SuspensionDouble" => new[] { new[] { "mod:172705", "mod:92245" } },
        "ArtDecoViaduct" or "GoldenGateDouble" => new[] { new[] { "mod:172705", "mod:92245" }, new[] { "content:SanFranciscoSet" } },
        "GoldenGate" => new[] { new[] { "content:SanFranciscoSet" } },
        "DIYArtDecoFourthStreet" or "DIYArtDecoOlympic" => new[] { new[] { "mod:136168" } },
        "ClarkStreet" => new[] { new[] { "mod:155250" } },
        "SwingBridge" => new[] { new[] { "mod:153832" }, new[] { "content:BridgesAndPorts" } },
        "DIYTruss" or "DIYTrussApproach" => new[] { new[] { "mod:136135" } },
        "DIYParisian" => new[] { new[] { "mod:135754" } },
        "ArchedTruss" or "ArchedTrussDouble" or "ArchedTrussHollow" => new[] { new[] { "mod:142603" }, new[] { "mod:136135" } },
        "GOViaduct" => new[] { new[] { "mod:166012" } },
        "Nanpu" => new[] { new[] { "mod:162995" } },
        "Lupu" => new[] { new[] { "mod:151335" } },
        "PedestrianDraw01" or "PedestrianDraw02" or
        "QuayDeep" or "LeisurePier02" or "LeisurePier03" or "LeisurePier04" or "FerryPier" or "FishingPier" or "OilPier" or
        "Draw01" or "Draw02" or "Draw03" or
        "Lift01" or "Lift02" or "Lift03" or "Lift04" or "Lift05" or
        "CoveredWood" or "Suspension01" or "Suspension02" or "SuspensionGolden" or
        "Extradosed02" or "Extradosed03" or "TrussArch02" or "TrussArch03"
            => new[] { new[] { "content:BridgesAndPorts" } },
        "ArcPedestrian" or "CoveredPedestrian" or "WoodenCovered" or "Suspension" or
        "Extradosed01" or "ExtradosedLarge" or "CableStayed" or "TrussArch01" or
        "TrussArch" or "TiedArch" or "Grand" or "Quay" or "QuayShallow" or "Pier" or "Dam" => Array.Empty<string[]>(),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Style sources are not registered.")
    };
}
