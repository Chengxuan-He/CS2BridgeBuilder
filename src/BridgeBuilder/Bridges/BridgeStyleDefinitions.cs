using System;
using System.Collections.Generic;
using System.Linq;

namespace BridgeBuilder.Bridges;
/// <summary>
/// What the measured archetype does with the ordinary road's white elevated-edge railing on a
/// continuous bridge span. This is immutable metaprogram output from the prefab anatomy dump; it is
/// not inferred from the selected road or from geometry while the game is running.
/// </summary>
internal enum RoadRailingPolicy
{
    /// <summary>The archetype carries the ordinary road/path side railing along its span.</summary>
    KeepOnRun,
    /// <summary>The archetype carries no ordinary road railing on the run; retain it only at joins.</summary>
    EndsAndNodesOnly,
    /// <summary>The prototype supplies the run, bends and terminal. Keep only separate transition pieces.</summary>
    TransitionsOnly,
}

/// <summary>
/// One named bridge style the player can pick, and how to recognise the prefabs that provide it.
/// </summary>
internal sealed class BridgeStyleDefinition
{
    internal BridgeStyleDefinition(string id, string nameSuffix, int clearance, params string[] patterns) : this(id, nameSuffix, clearance, Numeric_BridgeStyleDefinitions_cs.Values.F32[0], patterns)
    {
    }

    internal BridgeStyleDefinition(string id, string nameSuffix, int clearance, float archetypeStructureAllowance, params string[] patterns)
    {
        Id = id;
        NameSuffix = nameSuffix;
        Clearance = clearance;
        ArchetypeStructureAllowance = archetypeStructureAllowance;
        Patterns = patterns;
    }

    /// <summary>Stored in the settings file and never translated.</summary>
    internal string Id { get; }
    internal string[][] Dependencies => BridgeStyleSources.For(Id);
    /// <summary>
    /// What an exported asset is called after the road name. Deliberately not the translated name:
    /// an asset that renamed itself when the player switched language would stop matching its own
    /// export record, and would look like a different asset to anyone it was shared with.
    /// </summary>
    internal string NameSuffix { get; }
    /// <summary>
    /// How much wider than the road this kind of bridge is built, in whole metres.
    ///
    /// A measured number, not a guess: it is the mean margin between tower and road across every
    /// variant of this style that could be measured, taken from a real scan. Zero means the style has
    /// no structure that straddles the road at all - a bascule or lift bridge raises its deck rather
    /// than standing over it, and a covered footbridge is a roof - so demanding a margin of them would
    /// rule out every variant they have.
    /// </summary>
    internal int Clearance { get; }
    /// <summary>
    /// The archetype's authored structural allowance beyond its target-minus-prototype-road delta.
    /// This is final immutable source metadata emitted by offline metaprogramming, not a runtime
    /// audit result or a post-generation correction.
    /// </summary>
    internal float ArchetypeStructureAllowance { get; }
    /// <summary>Normalised fragments; a prefab belongs to this style if its name contains any of them.</summary>
    internal IReadOnlyList<string> Patterns { get; }
}

/// <summary>
/// The fixed list of bridge styles.
///
/// These are the styles the base game ships - suspension, extradosed, truss arch, the bascule and
/// lift bridges, the pedestrian ones - named once here rather than inferred from whatever happens to
/// be registered. Two reasons it is a fixed list and not a discovered one:
///
/// The options page is built when the mod loads, long before any world exists, and discovery needs a
/// world. A discovered list is therefore empty exactly when the player first opens the page, which is
/// the worst possible moment to show nothing.
///
/// And prefab names are identifiers, not labels. "TrussArchBridge02" is not what the style is called
/// in any language; naming it here lets every entry be translated properly.
///
/// Discovery binds installed variants only to implemented, localized styles.
/// A Bridge component on an unknown prefab is not a generation implementation.
/// </summary>
internal static class BridgeStyleDefinitions
{
    /// <summary>
    /// What a fresh install starts on. Suspension is the one style every player who has the bridge
    /// content will have, and starting on a concrete style keeps the dropdown from opening on a value
    /// that matches none of its entries.
    /// </summary>
    internal const string Default = "Suspension";
    // Independent native mechanisms, not aliases. Admission does not imply a connected generator.
    internal static bool IsMovable(string? id) => id is "ClarkStreet" or "SwingBridge" or "Draw01" or "Draw02" or "Draw03" or "Lift01" or "Lift02" or "Lift03" or "Lift04" or "Lift05" or "PedestrianDraw01" or "PedestrianDraw02";
    internal static bool IsQuasi(string? id) => id is "Quay" or "QuayShallow" or "QuayDeep" or "Dam" or "Pier" or "LeisurePier02" or "LeisurePier03" or "LeisurePier04" or "FerryPier" or "FishingPier" or "OilPier";
    internal static string Family(string id) => id switch
    {
        "Quay" or "QuayShallow" or "QuayDeep" => "Quay",
        "Dam" => "Dam",
        "Pier" or "LeisurePier02" or "LeisurePier03" or "LeisurePier04" or "FerryPier" or "FishingPier" or "OilPier" => "Pier",
        "Suspension" or "SuspensionDouble" or "Suspension01" or "Suspension02" or "SuspensionGolden"
            or "GoldenGate" or "GoldenGateDouble" or "Grand" => "Suspension",
        "CableStayed" or "Extradosed01" or "Extradosed02" or "Extradosed03" or "ExtradosedLarge" or "Nanpu" => "CableStayed",
        "TrussArch" or "TrussArch01" or "TrussArch02" or "TrussArch03" or "TiedArch" or "GOViaduct" or "Lupu" => "Arch",
        "WoodenCovered" or "CoveredWood" or "CoveredPedestrian" => "Covered",
        "DIYArtDecoOlympic" or "DIYArtDecoFourthStreet" or "ArcPedestrian" or "DIYParisian" or "ArchedTruss" or "ArchedTrussDouble" or "DIYTruss" => "Arch",
        "ArchedTrussHollow" or "DIYTrussApproach" => "Viaduct",
        "ArtDecoViaduct" or "TrussViaduct" => "Viaduct",
        "ClarkStreet" or "Draw01" or "Draw02" or "Draw03" or "PedestrianDraw01" or "PedestrianDraw02" => "Bascule",
        "Lift01" or "Lift02" or "Lift03" or "Lift04" or "Lift05" => "Lift",
        "SwingBridge" => "Swing",
    };

    internal static bool CanList(string? id) => IsMovable(id) || CanGenerate(id);
    // Explicit generator coverage, not a list inferred from installed Bridge
    // components. These families have recorded TowerFactory/section generation
    // paths. TiedArch is generated through its overhead sections; CoveredWood and
    // ExtradosedLarge deliberately retain their recorded non-portal supports.
    // Adding a definition, translation or donor alone must not enable generation.
    private static readonly HashSet<string> ImplementedStyles = new(StringComparer.Ordinal)
    {
        "DIYArtDecoOlympic", "DIYArtDecoFourthStreet", "DIYParisian", "ArchedTruss", "ArchedTrussDouble", "ArchedTrussHollow", "DIYTruss", "DIYTrussApproach",
        "GOViaduct",
        "Nanpu", "Lupu",
        "ArtDecoViaduct",
        "TrussViaduct",
        "ArcPedestrian",
        "CoveredPedestrian",
        "WoodenCovered",
        "CoveredWood",
        "Suspension",
        "SuspensionDouble",
        "Suspension01",
        "Suspension02",
        "SuspensionGolden",
        "GoldenGate",
        "GoldenGateDouble",
        "Extradosed01",
        "Extradosed02",
        "Extradosed03",
        "ExtradosedLarge",
        "CableStayed",
        "TrussArch",
        "TrussArch01",
        "TrussArch02",
        "TrussArch03",
        "TiedArch",
        "Grand",
        "Quay", "QuayShallow", "QuayDeep", "Pier", "LeisurePier02", "LeisurePier03", "LeisurePier04", "FerryPier", "FishingPier", "OilPier", "Dam",
    };
    /// <summary>The common catalogue, preview and generation admission rule.</summary>
    internal static string? GenerationUnsupportedReason(string? styleId, bool doubleDeck = false)
    {
        if (string.IsNullOrEmpty(styleId))
            return "no bridge style was selected";
        if (!SupportsDeckMode(styleId, doubleDeck))
            return "the selected bridge style does not support this deck count";
        if (IsMovable(styleId))
            return null;
        if (!ImplementedStyles.Contains(styleId!) || !All.Any(item => item.Id == styleId))
            return "no bridge generator is implemented for this style";
        // Check the Chinese translation independently of the active UI locale.
        // Switching the game to English must not remove implemented bridges.
        var chineseName = Settings.UiStringCatalog.ForLocale("zh-HANS").StyleName(styleId!);
        if (!chineseName.Any(character => character >= '\u3400' && character <= '\u9fff'))
            return "the bridge style has no Chinese display name";
        return null;
    }

    internal static bool CanGenerate(string? styleId) => GenerationUnsupportedReason(styleId) == null || GenerationUnsupportedReason(styleId, true) == null;
    // The DLC landmark and BXP's genuine auxiliary-net archetypes are separate products.
    internal static bool SupportsDeckMode(string? styleId, bool doubleDeck) => styleId switch
    {
        "ArtDecoViaduct" or "TrussViaduct" or "ArcPedestrian" or "CoveredPedestrian" or "GOViaduct" or "Nanpu" or "Lupu" => !doubleDeck,
        "DIYArtDecoOlympic" or "DIYArtDecoFourthStreet" or "DIYParisian" or "DIYTruss" or "DIYTrussApproach" or "ArchedTruss" => !doubleDeck,
        "ArchedTrussDouble" or "ArchedTrussHollow" => doubleDeck,
        _ when IsQuasi(styleId) => !doubleDeck,
        "GoldenGate" => !doubleDeck,
        "GoldenGateDouble" => doubleDeck,
        "Lift03" => doubleDeck,
        var id when IsMovable(id) => !doubleDeck,
        _ => true,
    };
    internal static bool AcceptsSource(string styleId, bool isBaseGame) => styleId != "Extradosed01" || isBaseGame;
    /// <summary>
    /// Recorded central cable sheet, not a frame straddling the road. Its source geometry
    /// 28ab220c7162571f5effdf1fd5de7c6a spans x=-0.299219..+0.299219 although the
    /// NetPiece's composition width is 21. The single-column pylon is unchanged too.
    /// This exact archetype identity is resolved offline, never from runtime mesh bounds
    /// or m_Median (other median sections contain full-width, paired cable assemblies).
    /// </summary>
    internal static bool PreservesOverheadGeometry(string? styleId, string sectionName) => styleId == "ExtradosedLarge" && sectionName == "6-Lane Extradosed Bridge";
    /// <summary>
    /// The ordinary white road-railing policy measured on every generated bridge family.
    ///
    /// The absent group has one of two measured forms in the archetype: its parent side section is
    /// node-only, or it is a track prototype with no ordinary road-side section. Both mean the same
    /// thing when that design is applied to a road: the target road's white elevated-edge railing must
    /// not be introduced along the span. The railing remains at nodes and dead ends so adjacent nets
    /// and turnarounds still have an edge barrier.
    ///
    /// Draw and lift mechanisms are refused before composition and therefore never reach this policy.
    /// An unrecognised third-party family keeps its road railing because no archetype measurement
    /// exists that authorises removing it.
    /// </summary>
    internal static RoadRailingPolicy RoadRailingsOf(string? styleId) => styleId switch
    {
        // Native pier sides supply the fence or raised curb.
        "Pier" or "LeisurePier02" or "LeisurePier03" or "LeisurePier04" or
        "FerryPier" or "FishingPier" or "OilPier" => RoadRailingPolicy.TransitionsOnly,
        // Road Side 0 is node-only in these road prototypes. TrussArchBridge01/03 are track
        // prototypes, and TrussArchBridge02 has its own structural outer railing instead.
        "Suspension01" or "SuspensionGolden" or "GoldenGate" or "GoldenGateDouble" or "Extradosed01" or "Extradosed02" or "Extradosed03" or "ExtradosedBridge" or // the separately discovered ExtradosedBridge04 family
 "TrussArch01" or "TrussArch02" or "TrussArch03" or "Grand" or "GOViaduct" => RoadRailingPolicy.EndsAndNodesOnly,
        // Suspension, Suspension02, ExtradosedLarge, CableStayed, TrussArch, TiedArch and CoveredWood expose
        // an ordinary span-side section in their measured archetypes. Deferred mechanism styles and
        // unknown third-party styles also take the non-destructive default.
        _ => RoadRailingPolicy.KeepOnRun,
    };
    /// <summary>
    /// Whether a style's overhead section is an open, member-built truss.
    ///
    /// The blue, white and green bridges are different prototypes and keep their own measured road
    /// widths, materials and donors. They nevertheless require the same mesh rule: side members
    /// translate as rigid bodies and members crossing the centre use one affine transform for their
    /// whole connected component. Keeping this classification here prevents one colour silently
    /// falling back to the height-band portal rule.
    /// </summary>
    internal static bool UsesOpenTrussTopology(string? styleId) => styleId is "TrussArch01" or "TrussArch02" or "TrussArch03";
    /// <summary>
    /// Whether an open-truss prototype authors its inner railing and outer arch as one side assembly.
    /// Such an assembly must be carried rigidly; scaling across its x extent changes the authored
    /// railing-to-arch clearance. TrussArchBridge03 is built this way, while the blue prototype's
    /// inward rods and centre pivots need the shared transverse scale instead.
    /// </summary>
    internal static bool PreservesOpenTrussSideAssembly(string? styleId) => styleId == "TrussArch03";
    /// <summary>
    /// Whether the carried deck must use the bridge aggregate rather than the selected network's
    /// ordinary road or track aggregate. ExtradosedBridge01 and Lift03's lower networks are part of
    /// the same named bridge, so leaving its original aggregate in place gives it an unrelated street,
    /// road or track name.
    /// </summary>
    internal static bool CarriedDeckUsesBridgeAggregate(string? styleId, bool carriedIsRoad) => styleId is "Extradosed01" or "Lift03" or "ArchedTrussDouble" or "ArchedTrussHollow" || (styleId == "GoldenGateDouble" && carriedIsRoad);
    /// <summary>
    /// Order matters: the first matching entry wins, so the narrower patterns come first. Without
    /// that, "PedestrianDrawBridge01" would be filed under the road-carrying bascule bridges.
    ///
    /// The number after the name is the style's clearance in whole metres - how much wider than the
    /// road its towers are built.
    ///
    /// Each is measured against that style's own deck sections, not against the whole net. The net
    /// counts railings and edges the tower stands inside of, and measuring that way gave the golden
    /// suspension bridges the same 8 m margin as the pale ones - so a 42 m road was told a 50 m golden
    /// tower would span it, when that tower was built around a 34 m deck and needs 17 m of margin.
    /// A style whose towers do not straddle the road at all takes 0: a bascule or lift bridge raises
    /// its deck rather than standing over it, so demanding a margin would rule out every variant.
    /// The comment on each line is the measurement and how many samples agreed.
    /// </summary>
    internal static IReadOnlyList<BridgeStyleDefinition> All => GenerationParameters.Get<IReadOnlyList<BridgeStyleDefinition>>("BridgeBuilder.Bridges.BridgeStyleDefinitions.All", () => new[]
    {
        new BridgeStyleDefinition("ClarkStreet", "Clark Street Bascule Bridge", 0),
        new BridgeStyleDefinition("SwingBridge", "Swing Draw Bridge", 0),
        new BridgeStyleDefinition("DIYArtDecoOlympic", "Olympic Art Deco Bridge", 0),
        new BridgeStyleDefinition("DIYArtDecoFourthStreet", "Fourth Street Art Deco Bridge", 0),
        new BridgeStyleDefinition("DIYTruss", "Burrard Street Truss Arch Bridge", 0),
        new BridgeStyleDefinition("DIYTrussApproach", "Burrard Street Approach Bridge", 0),
        new BridgeStyleDefinition("DIYParisian", "Parisian Arch Bridge", 0),
        new BridgeStyleDefinition("ArchedTruss", "Generic Arched Truss Bridge", 0),
        new BridgeStyleDefinition("ArchedTrussDouble", "Generic Double-Deck Arched Truss Bridge", 0),
        new BridgeStyleDefinition("ArchedTrussHollow", "Generic Through Truss Bridge", 0),
        // These recorded constructions do not select a portal tower by clearance.
        new BridgeStyleDefinition("ArtDecoViaduct", "Art Deco Viaduct", 0, "artdecoviaduct"),
        new BridgeStyleDefinition("TrussViaduct", "Truss Viaduct", 0, "trussviaduct"),
        new BridgeStyleDefinition("ArcPedestrian", "Arched Pedestrian Bridge", 0, "arcpedestrianbridge", "arcbikebridge"),
        new BridgeStyleDefinition("CoveredPedestrian", "Covered Pedestrian Bridge", 0, "coveredpedestrianbridge", "coveredbikebridge"),
        new BridgeStyleDefinition("GOViaduct", "GO 224m Viaduct Bridge", 0, "go224mviaductbridge"),
        new BridgeStyleDefinition("Nanpu", "Nanpu Bridge", 0, "nanpudaqiao", "上海南浦大桥"),
        new BridgeStyleDefinition("Lupu", "Lupu Bridge", 0, "lupudaqiao", "卢浦大桥"),
        new BridgeStyleDefinition("PedestrianDraw01", "Fan-Cable Pedestrian Bascule Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[0], "pedestriandrawbridge01"),
        new BridgeStyleDefinition("PedestrianDraw02", "Overhead-Beam Pedestrian Bascule Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[1], "pedestriandrawbridge02"),
        new BridgeStyleDefinition("Draw01", "Curved-Soffit Girder Bascule Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[2], "drawbridge01"),
        new BridgeStyleDefinition("Draw02", "Solid-Web Girder Bascule Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[3], "drawbridge02"),
        new BridgeStyleDefinition("Draw03", "Deck-Truss Bascule Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[4], "drawbridge03"),
        new BridgeStyleDefinition("Lift01", "Portal-Frame Lift Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[5], "liftbridge01"),
        new BridgeStyleDefinition("Lift02", "Curved-Chord Truss Lift Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[6], "liftbridge02"),
        new BridgeStyleDefinition("Lift03", "Double-Deck Lift Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[7], "liftbridge03"),
        new BridgeStyleDefinition("Lift04", "Straight-Tower Truss Lift Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[8], "liftbridge04"),
        new BridgeStyleDefinition("Lift05", "Curved-Brace Tower Lift Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[9], "liftbridge05"),
        new BridgeStyleDefinition("WoodenCovered", "Wooden Covered Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[11], "woodencoveredbridge"),
        new BridgeStyleDefinition("CoveredWood", "Covered Wooden Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[12], -Numeric_BridgeStyleDefinitions_cs.Values.F32[1], // 0xC0000000
 "pedestrianbridgecoveredwood", "coveredwood"),
        // SuspensionBridge01 and 02 are the pale-grey designs. They are separate because 01 is a
        // single-deck bridge while 02 owns an auxiliary upper road and is therefore a double-deck
        // bridge. Exact numbered patterns must precede the pack-family patterns below.
        new BridgeStyleDefinition("Suspension01", "Gray Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[13], "suspensionbridge01"),
        new BridgeStyleDefinition("Suspension02", "Gray Double-Deck Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[14], "suspensionbridge02"),
        // Golden Gate is its own design, tower family and exported name. It previously matched the
        // generic golden entry, which hid it behind the same label and made its generation use the
        // SuspensionBridge03 tower metadata.
        new BridgeStyleDefinition("GoldenGateDouble", "Golden Gate Double-Deck Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[15], "bxpgoldengatebridgesubway", "bxpgoldengatebridgetrain"),
        new BridgeStyleDefinition("GoldenGate", "Golden Gate Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[16], "goldengate"),
        // 03 and 04 are the gold-painted pair. The number is an identity rather than a size, so asking
        // for a suspension bridge must not decide the colour by whichever donor happens to fit.
        new BridgeStyleDefinition("SuspensionGolden", "Golden Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[17], -Numeric_BridgeStyleDefinitions_cs.Values.F32[2], // 0xBF800000
 "suspensionbridge03", "suspensionbridge04"),
        // The expansion-pack double-deck suspension family shares the blue structure but not the
        // single-deck arrangement. Declare it first so the more general highway pattern below cannot
        // absorb it and leave both deck counts under one indistinguishable name.
        new BridgeStyleDefinition("SuspensionDouble", "Blue Double-Deck Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[18], -Numeric_BridgeStyleDefinitions_cs.Values.F32[3], "doubledecksuspensionbridge"),
        // Only the remaining blue highway suspension bridges. The numbered vanilla designs above are
        // separate designs that happen to share the suspension principle.
        new BridgeStyleDefinition("Suspension", "Blue Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[19], -Numeric_BridgeStyleDefinitions_cs.Values.F32[4], // 0xB6800000
 "suspensionbridgehighway", "suspensionhighway"),
        // The cable-stayed family, one style per pylon. They were one entry and are five bridges: the
        // pylon is what a cable-stayed design is, and a road fitted to one of them cannot wear
        // another's. Declared before the general patterns, so the specific name wins - the same
        // ordering that keeps SuspensionBridge03 out of the blue suspension family.
        //
        // 01 and 02 carry a second deck of their own - AuxiliaryNets, confirmed in the dump - and 03
        // does not. That is not recorded here: BridgeStyle.Select reads it off the variant, so asking
        // for a single deck bridge from a double deck archetype refuses on what the prefab is rather
        // than on what a table remembers about it.
        new BridgeStyleDefinition("Extradosed01", "Extradosed Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[20], Numeric_BridgeStyleDefinitions_cs.Values.F32[5], "extradosedbridge01"),
        new BridgeStyleDefinition("Extradosed02", "Extradosed Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[21], "extradosedbridge02"),
        new BridgeStyleDefinition("Extradosed03", "Extradosed Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[22], Numeric_BridgeStyleDefinitions_cs.Values.F32[6], // 0x4197FFFC
 "extradosedbridge03"),
        new BridgeStyleDefinition("ExtradosedLarge", "Extradosed Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[23], "extradosedbridgelargeroaddivided"),
        // No catch-all "Extradosed" style. It offered a choice between designs rather than between
        // sizes of one - the pylon is what a cable-stayed bridge is - and every design that has been
        // looked at now has a style of its own above. A prefab matching none of the implemented styles
        // is excluded rather than offered without a corresponding generator.
        new BridgeStyleDefinition("CableStayed", "Cable-Stayed Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[24], // 3.1 over 4
 "cablestayed", "cablestay"),
        // Before the general truss arch pattern, so the specific name wins - the same ordering that
        // keeps SuspensionBridge03 out of the blue suspension family.
        //
        // Two designs share the name and they are not the same bridge. The road runs over the arch on
        // one and under it on the other, so a road fitted to one of them cannot wear the other's
        // structure. The data says the same thing twice: the arch-below bridges carry a portal wider
        // than their road, while TrussArchBridge01 carries a pillar narrower than its road - already
        // recorded as a support - and puts the arch itself overhead, one section down each side.
        //
        // 01, 02 and 03 are separately selectable arch-above prototypes. Keep every exact pattern before
        // the general truss-arch pattern: each generated bridge must copy the complete section, tower
        // and material family of the prototype the player selected, rather than sharing a donor with
        // another colour.
        new BridgeStyleDefinition("TrussArch01", "Truss Arch Bridge 01", Numeric_BridgeStyleDefinitions_cs.Values.I32[25], Numeric_BridgeStyleDefinitions_cs.Values.F32[7], // 0x41304F68
 "trussarchbridge01"),
        new BridgeStyleDefinition("TrussArch02", "Truss Arch Bridge 02", Numeric_BridgeStyleDefinitions_cs.Values.I32[26], "trussarchbridge02"),
        new BridgeStyleDefinition("TrussArch03", "Truss Arch Bridge 03", Numeric_BridgeStyleDefinitions_cs.Values.I32[27], Numeric_BridgeStyleDefinitions_cs.Values.F32[8], // 0x41400008
 "trussarchbridge03"),
        new BridgeStyleDefinition("TrussArch", "Truss Arch Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[28], Numeric_BridgeStyleDefinitions_cs.Values.F32[9], // 0x36800000
 "trussarchbridge", "trussarch"),
        new BridgeStyleDefinition("TiedArch", "Tied Arch Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[29], Numeric_BridgeStyleDefinitions_cs.Values.F32[10], // 0x40000000; retained skipped span
 "tiedarch"),
        new BridgeStyleDefinition("Grand", "Extra-Large Suspension Bridge", Numeric_BridgeStyleDefinitions_cs.Values.I32[30], // 23.2 over 2
 "grandbridge"),
        new BridgeStyleDefinition("Quay", "Quay", 0),
        new BridgeStyleDefinition("QuayShallow", "Shallow Rib Quay", 0),
        new BridgeStyleDefinition("QuayDeep", "Deep Rib Quay", 0),
        new BridgeStyleDefinition("Pier", "Pier", 0),
        new BridgeStyleDefinition("LeisurePier02", "Leisure Pier 02", 0),
        new BridgeStyleDefinition("LeisurePier03", "Leisure Pier 03", 0),
        new BridgeStyleDefinition("LeisurePier04", "Leisure Pier 04", 0),
        new BridgeStyleDefinition("FerryPier", "Ferry Pier", 0),
        new BridgeStyleDefinition("FishingPier", "Fishing Pier", 0),
        new BridgeStyleDefinition("OilPier", "Oil Pier", 0),
        new BridgeStyleDefinition("Dam", "Dam", 0),
    });
    /// <summary>The style a prefab belongs to, or null when it is not one of the named styles.</summary>
    internal static BridgeStyleDefinition? Match(string prefabName)
    {
        var normalised = Normalise(prefabName);
        if (normalised.Length == Numeric_BridgeStyleDefinitions_cs.Values.I32[33])
            return null;
        return All.FirstOrDefault(definition => definition.Patterns.Any(pattern => normalised.Contains(pattern)));
    }

    /// <summary>
    /// Folds away everything the two naming conventions disagree about, so one pattern matches both.
    /// The game writes "SuspensionBridge01" and packs write "BXP Suspension Bridge - 6 Lanes"; lower
    /// cased and stripped of spaces and punctuation, both contain "suspensionbridge", while a pattern
    /// that names a design by number still finds it.
    /// </summary>
    private static string Normalise(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return string.Empty;
        var builder = new System.Text.StringBuilder(name!.Length);
        foreach (var character in name)
        {
            // Digits are kept. Dropping them turned "SuspensionBridge03" into "suspensionbridge", so a
            // pattern naming the third design could never match one - which is why the golden bridges
            // stayed filed under the plain suspension style no matter how the rule was written.
            if (char.IsLetterOrDigit(character))
                builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    /// <summary>
    /// The prefix of a pack whose bridges the base game now ships itself.
    ///
    /// Bridge Expansion Pack. Its content was folded into the game, so every BXP bridge has a vanilla
    /// twin of the same design. Keeping both offers the player the same bridge twice, and deriving from
    /// the pack's copy binds a generated bridge to an asset that can be uninstalled while the identical
    /// vanilla one cannot.
    /// </summary>
    internal const string SupersededPackPrefix = "BXP ";
    /// <summary>
    /// Whether a prefab belongs to a pack the base game has absorbed - by name alone.
    ///
    /// Being pack content is not on its own a reason to skip it. The reason is duplication, so the
    /// caller pairs this with what the prefab can do: a pack bridge offering something the base game
    /// has no archetype for - a second deck - is kept, because skipping it removes the capability
    /// rather than a duplicate of it.
    /// </summary>
    internal static bool IsSupersededPack(string? name) => name != null && name.StartsWith(SupersededPackPrefix, StringComparison.Ordinal);

}

// Embedded numerical arrays: BridgeStyleDefinitions_cs
internal static class Numeric_BridgeStyleDefinitions_cs
{
    static Numeric_BridgeStyleDefinitions_cs() {}
    internal static HardcodedNumbers Values => GenerationParameters.Get<HardcodedNumbers>("BridgeBuilder.Bridges.Numeric_BridgeStyleDefinitions_cs.Values", () => HardcodedNumbers.Load("BridgeStyleDefinitions_cs"));
}
