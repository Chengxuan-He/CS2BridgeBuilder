using BridgeBuilder.Settings;
using CS2Mods.Shared;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BridgeBuilder.Bridges;

/// <summary>
/// The bridge styles the player can choose from, and the prefabs that provide them.
///
/// The list itself is fixed - see <see cref="BridgeStyleDefinitions"/> - so the dropdown always reads
/// as a set of named styles whether or not a world has been scanned yet. What discovery contributes
/// is the variants: which registered prefabs provide each style and how wide each one was authored,
/// which is what the width fitting needs. A style with no available variants remains in the internal
/// catalogue for lookup, but is not offered in the scanned UI lists.
///
/// Unknown pack prefabs never create new styles implicitly: an installed prefab
/// is not evidence that this mod implements generation for its design.
/// </summary>
internal static class BridgeStyleCatalog
{
    private static readonly object Gate = new();
    private static List<BridgeStyle> _styles = CreateNamedStyles();
    private static bool _scanned;

    internal static IReadOnlyList<BridgeStyle> Styles
    {
        get { lock (Gate) return _styles; }
    }

    /// <summary>
    /// Whether a world has been scanned yet. Before that, no style has variants, and marking them all
    /// as unavailable would be misleading rather than informative - they are unbound, not missing.
    /// </summary>
    internal static bool Scanned
    {
        get { lock (Gate) return _scanned; }
    }

    internal static BridgeStyle? Find(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        lock (Gate)
        {
            return _styles.FirstOrDefault(style => string.Equals(style.Id, id, StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// The style an export will actually use: the stored one, or the first installed one when nothing
    /// has been chosen. Falls back to the first entry so that a caller always has something to name,
    /// even before a world has been scanned.
    /// </summary>
    internal static BridgeStyle? Resolve(string? id)
    {
        // A stored unsupported/removed ID must fail, never silently build a
        // different bridge through the default style.
        if (!string.IsNullOrEmpty(id)) return Find(id);

        lock (Gate)
        {
            return _styles.FirstOrDefault(style => style.IsInstalled) ?? _styles.FirstOrDefault();
        }
    }

    /// <summary>The named styles, with no variants attached yet.</summary>
    private static List<BridgeStyle> CreateNamedStyles()
    {
        using var parameters = GenerationParameters.Attach(GenerationParameters.Capture()) ?? GenerationParameters.Begin();
        return BridgeStyleDefinitions.All
            .Where(definition => BridgeStyleDefinitions.CanList(definition.Id))
            .Select(definition =>
            {
                string id = definition.Id;
                return new BridgeStyle(id, definition.NameSuffix,
                    () => UiStringCatalog.Current.StyleName(id),
                    definition.Clearance, definition.ArchetypeStructureAllowance);
            })
            .ToList();
    }

    /// <summary>
    /// Re-binds every style to the prefabs currently registered. Cheap enough to run on every scan:
    /// one pass over the prefab catalogue plus a width measurement per donor.
    /// </summary>
    /// <param name="generated">
    /// Names this mod has written. They are excluded as donors: a generated bridge already wears a
    /// style, and letting it back in as a source for that same style closes a loop where each run
    /// copies structure onto structure.
    /// </param>
    internal static void Rebuild(PrefabSystem prefabSystem, ICollection<string> generated)
    {
        using var parameters = GenerationParameters.Begin();
        var named = CreateNamedStyles();
        var byId = named.ToDictionary(style => style.Id, StringComparer.Ordinal);
        // These routes already reconstruct their render, mechanism, network and unlock
        // inputs. Their optional original network Prefabs are not catalogue prerequisites.
        var recorded = new HashSet<string>(StringComparer.Ordinal);
        var movableContent = PrefabCatalog.GetAll(prefabSystem).OfType<ContentPrefab>()
            .FirstOrDefault(content => content.name == "BridgesAndPorts" && content.isBuiltin);
        if (movableContent != null)
        {
            var source = BridgePrototypeSource.RecordedContent(movableContent);
            AddRecorded("Draw02", "DrawBridge02", true, "Media/Game/Icons/DrawBridge02.svg");
            AddRecorded("Draw03", "DrawBridge03", true, "Media/Game/Icons/DrawBridge03.svg");
            AddRecorded("Lift01", "LiftBridge01", false, "Media/Game/Icons/LiftBridge01.svg");
            AddRecorded("Lift02", "LiftBridge02", false, "Media/Game/Icons/LiftBridge02.svg");
            AddRecorded("Lift03", "LiftBridge03", true, "Media/Game/Icons/LiftBridge03.svg", Lift03NetworkData.AuxiliaryOffset.y);
            AddRecorded("Lift04", "LiftBridge04", false, "Media/Game/Icons/DoubleTramTrackLiftBridge.svg");
            AddRecorded("Lift05", "LiftBridge05", false, "Media/Game/Icons/DoubleSubwayTrackLiftBridge.svg");
            AddRecorded("PedestrianDraw01", "PedestrianDrawBridge01", false, "Media/Game/Icons/PedestrianDrawBridge01.svg");
            AddRecorded("PedestrianDraw02", "PedestrianDrawBridge02", false, "Media/Game/Icons/PedestrianDrawBridge02.svg");
            void AddRecorded(string id, string name, bool road, string icon, float? auxiliaryHeight = null)
            {
                byId[id].Add(new BridgeStyleVariant(name, road, icon, source, auxiliaryHeight));
                recorded.Add(id);
            }
        }

        // These fixed generators reconstruct their network and geometry plans from measured data.
        // An available native resource supplies provenance; the original network is not needed.
        var resources = PrefabCatalog.GetAll(prefabSystem).ToArray();
        AddRecordedFixed("ClarkStreet", true, ClarkStreetMetadata.NativeName, ClarkStreetMetadata.AnchorName,
            ClarkStreetMetadata.Icon, ClarkStreetMetadata.RoadWidth, ClarkStreetMetadata.StructureWidth);
        AddRecordedFixed("SwingBridge", false, SwingBridgeMetadata.NativeName, SwingBridgeMetadata.AnchorName,
            SwingBridgeMetadata.Icon, SwingBridgeMetadata.RoadWidth, SwingBridgeMetadata.StructureWidth);
        AddRecordedFixed("DIYArtDecoOlympic", true, DIYArtDecoOlympicConstruction.NativeName, DIYArtDecoOlympicConstruction.ResourceAnchorName,
            DIYArtDecoOlympicConstruction.Icon, DIYArtDecoOlympicConstruction.RoadWidth, DIYArtDecoOlympicConstruction.StructureWidth);
        AddRecordedFixed("DIYArtDecoFourthStreet", true, DIYArtDecoFourthStreetConstruction.NativeName, DIYArtDecoFourthStreetConstruction.ResourceAnchorName,
            DIYArtDecoFourthStreetConstruction.Icon, DIYArtDecoFourthStreetConstruction.RoadWidth, DIYArtDecoFourthStreetConstruction.StructureWidth);
        AddRecordedFixed("DIYTruss", true, DIYTrussConstruction.NativeName, DIYTrussConstruction.ResourceAnchorName,
            DIYTrussConstruction.Icon, DIYTrussConstruction.RoadWidth, DIYTrussConstruction.StructureWidth);
        AddRecordedFixed("DIYTrussApproach", true, DIYTrussApproachConstruction.NativeName, DIYTrussApproachConstruction.ResourceAnchorName,
            DIYTrussApproachConstruction.Icon, DIYTrussApproachConstruction.RoadWidth, DIYTrussApproachConstruction.StructureWidth);
        AddRecordedFixed("DIYParisian", true, DIYParisianConstruction.NativeName, DIYParisianConstruction.ResourceAnchorName,
            DIYParisianConstruction.Icon, DIYParisianConstruction.RoadWidth, DIYParisianConstruction.StructureWidth);
        AddRecordedFixed("ArchedTruss", true, ArchedTrussConstruction.NativeName, ArchedTrussConstruction.ResourceAnchorName,
            ArchedTrussConstruction.Icon, ArchedTrussConstruction.RoadWidth, ArchedTrussConstruction.StructureWidth);
        AddRecordedFixed("ArchedTrussDouble", true, ArchedTrussDoubleConstruction.NativeName, ArchedTrussDoubleConstruction.ResourceAnchorName,
            ArchedTrussDoubleConstruction.Icon, ArchedTrussDoubleConstruction.RoadWidth, ArchedTrussDoubleConstruction.StructureWidth,
            ArchedTrussDoubleConstruction.AuxiliaryHeight, linkEndOffsets: true);
        AddRecordedFixed("ArchedTrussHollow", true, ArchedTrussHollowConstruction.NativeName, ArchedTrussHollowConstruction.ResourceAnchorName,
            ArchedTrussHollowConstruction.Icon, ArchedTrussHollowConstruction.RoadWidth, ArchedTrussHollowConstruction.StructureWidth,
            ArchedTrussHollowConstruction.AuxiliaryHeight, linkEndOffsets: true);
        AddRecordedFixed("GOViaduct", true, GOViaductConstruction.NativeName, GOViaductConstruction.ResourceAnchorName,
            GOViaductConstruction.Icon, GOViaductConstruction.RoadWidth, GOViaductConstruction.StructureWidth);
        AddRecordedFixed("Nanpu", true, NanpuConstruction.NativeName, NanpuConstruction.ResourceAnchorName,
            NanpuConstruction.Icon, NanpuConstruction.RoadWidth, NanpuConstruction.StructureWidth);
        AddRecordedFixed("Lupu", true, LupuConstruction.NativeName, LupuConstruction.ResourceAnchorName,
            LupuConstruction.Icon, LupuConstruction.RoadWidth, LupuConstruction.StructureWidth);
        AddRecordedFixed("ArtDecoViaduct", true, ArtDecoViaductConstruction.NativeName, ArtDecoViaductConstruction.ResourceAnchorName,
            ArtDecoViaductConstruction.Icon, ArtDecoViaductConstruction.RoadWidth, ArtDecoViaductConstruction.StructureWidth);
        AddRecordedFixed("TrussViaduct", false, TrussViaductConstruction.NativeName, TrussViaductConstruction.ResourceAnchorName,
            TrussViaductConstruction.Icon, TrussViaductConstruction.RoadWidth, TrussViaductConstruction.StructureWidth);
        AddRecordedFixed("ArcPedestrian", false, ArcPedestrianConstruction.NativeName, ArcPedestrianConstruction.ResourceAnchorName,
            ArcPedestrianConstruction.Icon, ArcPedestrianConstruction.RoadWidth, ArcPedestrianConstruction.StructureWidth);
        AddRecordedFixed("CoveredPedestrian", false, CoveredPedestrianConstruction.NativeName, CoveredPedestrianConstruction.ResourceAnchorName,
            CoveredPedestrianConstruction.Icon, CoveredPedestrianConstruction.RoadWidth, CoveredPedestrianConstruction.StructureWidth);
        void AddRecordedFixed(string id, bool road, string name, string anchorName, string icon, float roadWidth, float structureWidth,
            float? auxiliaryHeight = null, bool linkEndOffsets = false)
        {
            var anchor = resources.FirstOrDefault(prefab => prefab.name == anchorName);
            if (anchor == null) return;
            byId[id].Add(new BridgeStyleVariant(name, road, icon, BridgePrototypeSource.Inspect(anchor), roadWidth, structureWidth, auxiliaryHeight, linkEndOffsets));
            recorded.Add(id);
        }

        // Every net that some other prefab hangs underneath itself. Collected before anything is
        // offered, because a lower deck is not a bridge to build from - it is half of one.
        //
        // ExtradosedBridge01 Train Track is the case that named this. Its name contains
        // "extradosedbridge01", so it lands in that style; it carries no AuxiliaryNets of its own, so
        // it passed the single-deck filter; and it carries no structure at all, because the structure
        // belongs to the deck above it. Asking for a single deck bridge of that style therefore built
        // one with no towers rather than refusing, which is the opposite of the intended behaviour and
        // reported itself only as "the tower it derives from ('') is not installed".
        var lowerDecks = new HashSet<PrefabBase>(ReferenceEqualityComparer<PrefabBase>.Instance);
        foreach (var prefab in PrefabCatalog.GetAll(prefabSystem).OfType<NetGeometryPrefab>())
        {
            AuxiliaryNets? nets;
            try
            {
                nets = prefab.GetComponent<AuxiliaryNets>();
            }
            catch (Exception)
            {
                continue;
            }

            foreach (var entry in nets?.m_AuxiliaryNets ?? Array.Empty<AuxiliaryNetInfo>())
            {
                if (entry?.m_Prefab != null) lowerDecks.Add(entry.m_Prefab);
            }
        }

        var bridgeCapable = 0;
        var donors = 0;
        foreach (var prefab in PrefabCatalog.GetAll(prefabSystem).OfType<NetGeometryPrefab>())
        {
            Bridge? bridge;
            try
            {
                bridge = prefab.GetComponent<Bridge>();
            }
            catch (Exception)
            {
                // A prefab whose components fail to resolve is a broken asset, not a bridge style.
                continue;
            }

            if (bridge == null) continue;
            if (generated.Contains(prefab.name)) continue;

            // Somebody's lower deck. See above.
            if (lowerDecks.Contains(prefab)) continue;

            // Bridge Expansion Pack content is skipped where the base game covers it, which is what
            // it was folded into the game for: offering both shows the player the same bridge twice,
            // and deriving from the pack's copy binds a generated bridge to an asset that can be
            // uninstalled while the vanilla one cannot.
            //
            // Except where the base game covers no equivalent design. The blue double-deck suspension
            // bridge is supplied by the pack; the base game's numbered SuspensionBridge02 is the
            // separate grey double-deck design. Skipping the pack entry would therefore remove the
            // only blue two-level archetype rather than a duplicate.
            //
            // A different width is not a capability the game lacks: generating any width from a
            // narrower archetype is what this mod is. A second deck is, because it is a different
            // arrangement rather than the same one stretched.
            if (BridgeStyleDefinitions.IsSupersededPack(prefab.name)
                && prefab.GetComponent<AuxiliaryNets>()?.m_AuxiliaryNets?.Length is not > 0)
            {
                continue;
            }

            bridgeCapable++;

            var definition = BridgeStyleDefinitions.Match(prefab.name);
            if (definition == null || !byId.TryGetValue(definition.Id, out var style)) continue;
            if (recorded.Contains(style.Id)) continue;

            var variant = new BridgeStyleVariant(prefab, bridge, NetWidth.Of(prefab), style.Id == "GoldenGateDouble");
            if (!BridgeStyleDefinitions.SupportsDeckMode(style.Id, variant.IsDoubleDeck)) continue;
            if (!BridgeStyleDefinitions.AcceptsSource(style.Id, variant.Source.IsBaseGame)) continue;
            style.Add(variant);

            if (variant.IsAvailable)
            {
                donors++;
            }
            else
            {
                ModHost.Log.Info(
                    $"  [{style.Id}] rejected donor '{prefab.name}' from {variant.Source.Label}: "
                    + "the owning DLC/mod prerequisite is unavailable");
            }
        }

        var ordered = named;
        foreach (var style in ordered)
        {
            style.BindSources(resources);
        }
        donors = ordered.Sum(style => style.Variants.Count(variant => variant.IsAvailable));

        lock (Gate)
        {
            _styles = ordered;
            _scanned = true;
        }

        Report(ordered, bridgeCapable, donors);
    }

    /// <summary>
    /// Writes what discovery saw into the log. This is the one place that can explain a style list the
    /// player did not expect, and it distinguishes the two ways it goes wrong: a style with no
    /// variants at all, versus variants that were found but grouped under the wrong style.
    /// </summary>
    private static void Report(List<BridgeStyle> styles, int bridgeCapable, int donors)
    {
        var installed = styles.Count(style => style.IsInstalled);
        ModHost.Log.Info(
            $"Bridge styles: {installed} of {styles.Count} available, from {donors} donor prefab(s) "
            + $"out of {bridgeCapable} bridge-capable prefab(s); {BridgeMeasurements.Count} recorded widths");
        foreach (var style in styles)
        {
            if (!style.IsInstalled)
            {
                var unavailable = style.Variants
                    .Where(variant => !variant.IsAvailable)
                    .Select(variant => variant.Source.Label)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(source => source, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                ModHost.Log.Info(unavailable.Count == 0
                    ? $"  [{style.Id}] not available - nothing registered provides it"
                    : $"  [{style.Id}] not available - prerequisite unavailable: "
                        + string.Join(", ", unavailable));
                continue;
            }

            ModHost.Log.Info(
                $"  [{style.Id}] clearance {style.AuthoredClearance?.ToString() ?? "averaged"}m from {style.Source}: "
                + string.Join(", ", style.Variants.Where(variant => variant.IsAvailable).Select(variant =>
                    $"{variant.Name} road {variant.RoadWidth:0.#}m tower {variant.StructureWidth:0.#}m (+{variant.Clearance:0.#}m)")));

            // One line per donor naming its towers individually. The aggregate above says how wide the
            // widest is; this says what they are, which is what a list of towers has to be built from.
            foreach (var variant in style.Variants.Where(variant => variant.IsAvailable))
            {
                ModHost.Log.Info($"    towers of {variant.Name}: {variant.DescribeTowers()}");
            }
        }
    }
}
