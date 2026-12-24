
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.Linq;


namespace BridgeBuilder.Bridges;

/// <summary>
/// Turns a road that has already been cloned into a standalone prefab into a bridge, by copying the
/// bridge specific parts of a donor onto it.
///
/// What is copied, and what deliberately is not:
///   <see cref="Bridge"/>              span length, sag, whether it may curve, which build style;
///   <see cref="MoveableBridge"/>      the opening mechanism of a draw or lift bridge;
///   <see cref="OverheadNetSections"/> the sections drawn above the deck - towers and cables;
///   <see cref="NetSubObjects"/>       the props anchored along the deck - pylons, portals.
///
/// Preserve the selected road sections unless the developer explicitly authorizes
/// a change. Each pier wraps the generated deck in two native side sections
/// whose widths contribute to the main network composition.
///
/// Towers, cables and their LODs are private derived geometry owned by the generated bridge.
/// Authored components are preserved and references to derived objects are remapped together.
/// Shared materials/effects retain their original references and content prerequisites.
/// </summary>
internal abstract partial class BridgeGeneratorBase
{
    protected readonly ExportReport _report;
    protected readonly TowerFactory? _towers;

    internal abstract string StyleId { get; }
    internal virtual bool SelectedRoadUnlocks => false;
    internal virtual bool ApplyUnlocks(NetGeometryPrefab target, BridgeStyleVariant variant,
        List<PrefabBase> created) => BridgeUnlockPolicy.Apply(target, variant, _report, created);
    internal virtual bool StructureFollowsUpperAuxiliary => false;
    // Some native mechanisms animate both selected networks as one object. Their
    // auxiliary clone must exist before sampling, not be attached after generation.
    internal virtual bool BuildsAuxiliaryDeck => false;
    protected sealed class AuxiliaryDeckInput
    {
        internal readonly NetGeometryPrefab Source, Target;
        internal readonly bool Opposite;
        internal AuxiliaryDeckInput(NetGeometryPrefab source, NetGeometryPrefab target, bool opposite)
        { Source = source; Target = target; Opposite = opposite; }
    }
    protected AuxiliaryDeckInput? AuxiliaryDeck { get; private set; }

    internal void SetAuxiliaryDeck(NetGeometryPrefab source, NetGeometryPrefab target, bool opposite)
    {
        AuxiliaryDeck = new AuxiliaryDeckInput(source, target, opposite);
    }

    protected virtual bool HasRecordedConstruction => false;
    // Return the full prototype width when the deck layout must be packed again.
    protected virtual float? PrepareRecordedDeck(NetGeometryPrefab target, BridgeStyleVariant variant,
        TowerFactory factory) => null;

    protected virtual System.Threading.Tasks.Task ConstructRecordedAsync(
        NetGeometryPrefab target, BridgeStyleVariant variant, TowerFactory factory,
        float targetWidth, RoadEdge left, RoadEdge right)
        => throw new InvalidOperationException("Recorded construction hook is missing for " + StyleId);

    protected virtual bool AllTowersUseReferenceDeck => false;
    protected virtual bool WidthFollowsSidewalks => false;

    protected BridgeGeneratorBase(ExportReport report, TowerFactory? towers = null)
    {
        _report = report;
        _towers = towers;
    }

    /// <summary>
    /// Applies <paramref name="style"/> to <paramref name="target"/>, sized for the road's own width.
    /// Returns the variant that was used, or null when the style had nothing usable in it.
    /// </summary>
    internal virtual BridgeStyleVariant? Apply(
        NetGeometryPrefab target, BridgeStyle style, float roadWidth, BridgeOptions options,
        NetGeometryPrefab? measure = null, Func<BridgeStyleVariant, bool>? allow = null)
        => GenerationWork.Synchronous(()=>ApplyAsync(target,style,roadWidth,options,measure,allow));

    internal virtual async System.Threading.Tasks.Task<BridgeStyleVariant?> ApplyAsync(
        NetGeometryPrefab target, BridgeStyle style, float roadWidth, BridgeOptions options,
        NetGeometryPrefab? measure = null, Func<BridgeStyleVariant, bool>? allow = null)
    {
        await GenerationWork.Next("fixed generator selection");
        // Measure first, then choose. The clone is what the towers actually have to straddle, and a
        // Road Builder road's declared width does not always match the sections it ended up with -
        // so the declared width is not what anything gets selected on.
        //
        // Selecting on one width and sizing on another is not a rounding difference, it is two
        // different bridges: the donor came back carrying the five lane pylon, its cables spaced to
        // match, while the tower was derived from the four lane one. Everything downstream takes the
        // number computed here.
        // Measured the same way a donor is: carriageway only, so the two numbers mean the same thing.
        var measuredDeck = measure ?? target;
        var measuredRoad = measuredDeck as RoadPrefab;
        var forRoad = measuredDeck is not TrackPrefab;
        var targetWidth = measuredDeck != null
            ? WidthOf(measuredDeck, roadWidth)
            : roadWidth;
        var whiteTruss = WidthFollowsSidewalks;
        // The white truss uses the sidewalk edge for its inner structural envelope. Bridges with an
        // authored inner railing need the same complete scan even when their structure has one width:
        // an empty lane outside a sidewalk is not a sidewalk, and the two sides need not match.
        // Road input is independent of bridge family. Every factory receives
        // the outermost selected elevated footway, even when an empty strip or
        // other component lies outside it. Do not gate the scan on railing policy.
        var roadEdges = RoadEdgesOf(measuredRoad, targetWidth);
        var structureEdges = BridgeTowers.StructureEdgesFor(
            style.Id, targetWidth, roadEdges.Left, roadEdges.Right);
        var structureWidth = structureEdges.Width;
        var outwardExtension = whiteTruss
            ? NetWidth.OutwardExtensionOf(measuredRoad)
            : 0f;
        var visibleRoadWidth = targetWidth + outwardExtension;
        var outerStructureWidth = BridgeTowers.WhiteTrussArchWidths.OuterTarget(
            style.Id, visibleRoadWidth);

        // Refused rather than attempted. A bridge that is not generated is a bridge the player still
        // has; a bridge generated from an arrangement nobody has measured is one that looks built and
        // behaves as something else.
        var unsupported = BridgeStyleDefinitions.GenerationUnsupportedReason(style.Id, options.DoubleDeck);
        if (unsupported != null)
        {
            _report.Failed(target.name, new NotSupportedException(
                $"'{style.DisplayName}' cannot be generated: {unsupported}."));
            return null;
        }

        var selection = style.Select(targetWidth, forRoad, doubleDeck: options.DoubleDeck, allow);
        var variant = selection.Variant;
        if (variant == null)
        {
            _report.Failed(target.name, new InvalidOperationException(
                options.DoubleDeck
                    ? $"The bridge type '{style.DisplayName}' does not support double deck bridges. "
                        + "Nothing installed provides a double deck version of it to build from. Pick "
                        + "another type, or turn the second deck off."
                    : style.Variants.Any(variant => variant.IsDoubleDeck)
                        ? $"The bridge type '{style.DisplayName}' is a double deck design and cannot "
                            + "be built with one deck. Every archetype it has carries a second deck of "
                            + "its own. Turn the second deck on, or pick a single deck type."
                        : $"The bridge style '{style.DisplayName}' has no usable donor prefab."));
            return null;
        }

        // A donor that carries no structure builds a bridge that is a road on stilts. It used to get
        // through: the lower deck of a double deck pair matches its partner's name, carries no
        // AuxiliaryNets of its own so it passed the single deck filter, and carries no towers because
        // the structure belongs to the deck above it. The catalogue drops lower decks now; this is the
        // check on that, because a bridge with no structure reported itself only as a warning that a
        // tower named '' was not installed.
        if (!HasRecordedConstruction && !HasStructure(variant))
        {
            _report.Failed(target.name, new InvalidOperationException(
                $"'{variant.Name}' carries no structure of its own, so there is nothing to build a "
                + $"'{style.DisplayName}' from. It is a deck rather than a bridge."));
            return null;
        }

        if (HasRecordedConstruction)
        {
            var factory = _towers ?? throw new InvalidOperationException("Recorded construction requires the owned geometry factory.");
            factory.BeginBridge(StyleId, bridgeName: target.name);
            var referenceWidth = PrepareRecordedDeck(target, variant, factory);
            if (referenceWidth.HasValue)
            {
                // The registered selection still describes the input. Pack the actual
                // generated sections with native edge flags before fitting any objects.
                using var composition = new Runtime.BridgePreviewComposition();
                var context = BridgeRoadGeneration.Find(target);
                Game.Prefabs.NetCompositionHelpers.GetRequirementFlags(
                    new[] { NetPieceRequirements.Edge, NetPieceRequirements.Elevated }, out var flags, out _);
                if (context != null) flags |= context.Handedness;
                var pieces = composition.Compose(target, flags, out var packed, includeOverhead: false);
                targetWidth = packed.m_Width;
                if (!(targetWidth > 0f && targetWidth <= float.MaxValue))
                    throw new InvalidOperationException("The modified elevated deck has no measurable width.");
                // Match the source reader's single contribution per lateral slot.
                var slots = pieces.GroupBy(p => p.Composition.m_SectionIndex)
                    .OrderBy(group => group.Key)
                    .Select(group => group.OrderByDescending(p => p.Prefab.m_Width)
                        .ThenByDescending(p => SectionNames.IsSidewalk(p.Prefab.name)).First().Prefab)
                    .Select(piece => (piece.name, piece.m_Width)).ToArray();
                BridgeRoadGeneration.SetPackedLayout(target, targetWidth, slots);
                roadEdges = RoadEdgesOf(target as RoadPrefab, targetWidth);
            }
            factory.MeasureFootways(roadEdges.Left, roadEdges.Right);
            factory.MeasureStructureWidths(targetWidth, targetWidth / 2f, targetWidth / 2f);
            factory.MeasureStructureExtra(targetWidth - (referenceWidth ?? variant.RoadWidth));
            await ConstructRecordedAsync(target, variant, factory, targetWidth, roadEdges.Left, roadEdges.Right);
            if (!referenceWidth.HasValue && target is RoadPrefab recordedRoadTarget) RemoveDeckRailings(recordedRoadTarget, style.Id);
            return variant;
        }

        // Most archetypes have one lateral envelope. White TrussArchBridge02 is the exception: its
        // outside frame preserves the prototype's measured bridge-minus-visible-deck relationship,
        // while its inside frame follows the outermost boundary of the two outside footways.
        var chosen = selection.Tower;
        var extra = selection.ExtraFor(structureWidth, style);

        // No complaint about how far the tower is being widened.
        //
        // There was one: past double the authored road it raised an error saying the tower would not
        // look like the style it came from. That fires on an eight lane road, which is the case this
        // mod exists for - the game has no suspension tower for a 64 m deck, and building one is the
        // point rather than a degradation of it. A widened tower is the same tower with its legs
        // further apart at any width, so there is no threshold past which it stops being one.

        CopyBridge(target, style, variant, options);
        CopyPlacement(target, style);
        CopyMoveable(target, variant);
        // Each double-deck archetype records the width of its root road/deck. The root is the upper
        // road when the auxiliary is below, and the lower road when the auxiliary is above. Using
        // that same ownership role in the generated bridge makes the normal target-minus-prototype
        // calculation preserve bridgeWidth-roadWidth without a runtime audit correction.
        var prototypeDecks = variant.LowerDeck;
        var doubleDeckReference = options.DoubleDeck && prototypeDecks != null
            ? variant.RoadWidth
            : 0f;
        var followsUpperAuxiliary = options.DoubleDeck && StructureFollowsUpperAuxiliary;
        if (followsUpperAuxiliary)
        {
            // Use the recorded upper archetype road, not the lower network owning the towers.
            // The selected upper road and this reference must describe the same deck role.
            var upperPrototype = prototypeDecks?.m_Prefab;
            if (upperPrototype == null || !BridgeMeasurements.TryGet(
                    upperPrototype.name, out doubleDeckReference, out _) || doubleDeckReference <= 0f)
            {
                _report.Failed(target.name, new InvalidOperationException(
                    "The grey double suspension upper-deck archetype width is not recorded."));
                return null;
            }
        }
        var structureAllowance = doubleDeckReference > 0f
            ? 0f
            : style.ArchetypeStructureAllowance;

        // Each bridge is sized against its own cables, so the previous bridge's are forgotten
        // before this one's are built. The factory outlives a single bridge; the measurement
        // must not.
        _towers?.BeginBridge(style.Id, structureAllowance, target.name);

        float? primarySourceRoadWidth = null;
        if (chosen.HasValue && doubleDeckReference > 0f)
        {
            extra = PrototypeBridgeSizing.ReferenceDeckExtra(
                targetWidth, doubleDeckReference, extra);
            primarySourceRoadWidth = doubleDeckReference;
        }

        var overheadExtra = BridgeTowers.WhiteTrussArchWidths.OverheadExtra(
            style.Id, outerStructureWidth, extra);

        // What the road puts at each edge, which is where the archetype's inner railing stands and
        // whether it stands at all. Measured before anything is derived, because the sections it reads
        // are the road's own and the deck railings are about to be taken off them.
        if (_towers != null)
        {
            _towers.MeasureFootways(roadEdges.Left, roadEdges.Right);
            _towers.MeasureStructureWidths(
                outerStructureWidth, structureEdges.Left, structureEdges.Right);
            _towers.MeasureStructureExtra(extra);
        }

        if (!CopyOverhead(target, variant, style.Id, overheadExtra)) return null;
        CopySubObjects(target, variant, overheadExtra);
        if (target is RoadPrefab roadTarget) RemoveDeckRailings(roadTarget, style.Id);

        // When the style has no tower wide enough, build one. Everything above still applies - the
        // span behaviour, the cables, the deck props that do fit - and only the tower is replaced,
        // because the tower is the one part whose width nothing can adjust after the fact.
        var towerWidth = WidthFollowsSidewalks
            ? outerStructureWidth
            : structureWidth;
        await GenerationWork.Next("fixed tower construction");
        FitTower(
            target, style, towerWidth, variant, chosen, primarySourceRoadWidth);

        _report.Note(FormattableString.Invariant($"{target.name}: style={style.Id}, donor={variant.Name}, deck={targetWidth:R}, tower={towerWidth:R}, overheadExtra={overheadExtra:R}."));

        return variant;
    }

}
