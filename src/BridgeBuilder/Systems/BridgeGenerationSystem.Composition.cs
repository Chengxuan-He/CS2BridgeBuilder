using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using BridgeBuilder.Settings;



using CS2Mods.Shared.Conversion;

using CS2Mods.Shared.Export;
using CS2Mods.Shared.Infrastructure;
using Game;



using Game.Prefabs;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

using Unity.Entities;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private void ExportOne()
    {
        var setting = Mod.Setting;
        if ((_gameMode & GameMode.Editor) == 0
            && (_gameMode & GameMode.Game) != 0
            && !(setting?.AllowGameplayExport ?? false))
        {
            RoadSelectionModel.PublishMessage(this, UiStringCatalog.Current.StateGameplayBlocked);
            return;
        }
        // Both entry points allocate a UUID and publish through the same creation path.
        CreateRuntimeBridge(new BridgeRuntimeRequest
        {
            UpperDeckId = setting?.UpperDeckId ?? string.Empty,
            LowerDeckId = setting?.LowerDeckId ?? string.Empty,
            StyleId = BridgeStyleCatalog.Resolve(setting?.BridgeStyleId)?.Id ?? string.Empty,
            DisplayName = setting?.BridgeName ?? string.Empty,
            LowerDeckOpposite = setting?.LowerDeckOpposite ?? true,
        }, setting?.ToBridgeOptions());
    }
    /// <summary>
    /// The one bridge construction path used by both the legacy options page and the runtime UI.
    /// A true result means that publication has been queued (or a private preview was built).
    /// Permanent assetInfo and activation happen in onPublished, after native initialization.
    /// </summary>
    private bool TryBuildBridge(
        Deck upper,
        Deck? chosen,
        BridgeStyle style,
        string exportName,
        BridgeOptions options,
        bool overwrite,
        ExportReport report,
        BridgePreviewSession? preview = null,
        Action<bool>? onPublished = null,
        Game.Rendering.ColorSet? palette = null)
    {
        using var diagnostics = new BridgeCreationDiagnostics(ExportReport.FileFailure);
        bool queued = false;
        // Include setup, ownership adoption and disposal in the caller-facing result.
        // Native failures in those stages must not escape preview or creation.
        try
        {
            queued = GenerationWork.Synchronous(()=>BuildBridgeCoreAsync(upper, chosen, style, exportName, options, overwrite,
                report, preview, onPublished, palette));
            return queued;
        }
        catch (Exception exception)
        {
            report.Failed(exportName + " [generation setup/cleanup]", exception);
            return false;
        }
        finally
        {
            // A successful alternate input must not generate a spurious file warning.
            if (preview == null && !queued && report.FileError == null && diagnostics.FileError is { } file)
            {
                report.Observe(file);
                report.Defect($"{exportName} [generation file access]: {ExportReport.Reason(file)}");
            }
        }
    }

    private async System.Threading.Tasks.Task<bool> BuildBridgeCoreAsync(
        Deck upper,
        Deck? chosen,
        BridgeStyle style,
        string exportName,
        BridgeOptions options,
        bool overwrite,
        ExportReport report,
        BridgePreviewSession? preview = null,
        Action<bool>? onPublished = null,
        Game.Rendering.ColorSet? palette = null)
    {
        using var parameters = GenerationParameters.Begin();
        // Recheck the complete declared source set at the shared async construction boundary.
        if (!style.IsInstalled)
        {
            report.Failed(exportName, new InvalidOperationException("The selected bridge prototype is no longer installed."));
            return false;
        }
        var unsupported = BridgeStyleDefinitions.GenerationUnsupportedReason(style.Id, options.DoubleDeck);
        if (unsupported != null)
        {
            report.Failed(exportName, new NotSupportedException(
                $"'{style.Id}' cannot be generated: {unsupported}."));
            return false;
        }
        var failuresBefore = report.FailedRoads;
        using var cloner = new BridgeDeckCloner(new PrefabGraphCloner(_prefabSystem, _settings, report, overwrite, exportName,
            borrowRegisteredLanes: preview != null));
        var towers = new TowerFactory(_prefabSystem, report, preview?.Geometry);
        var composer = BridgeGeneratorRouter.Create(style.Id, report, towers);
        if (composer == null) return false;

        try
        {
            report.Stage("road-context");
            using var roadContext = new BridgeRoadGeneration(_prefabSystem, upper.Prefab,
                options.DoubleDeck ? chosen?.Prefab : null);
            // Which of the two decks the bridge is built on.
            //
            // An archetype states where its second net runs, and the two arrangements both exist in
            // the game: the V pylon hangs a train track ten metres below its road, and the plain A
            // pylon carries a second carriageway ten metres above it - "ExtradosedBridge02 Above
            // Road", which is the archetype saying so in its own name. Where the second net is above,
            // the archetype's own main net is the lower of the two decks, so the deck the player chose
            // goes in the main slot and the road they are converting is hung above it. That is the
            // archetype's arrangement rather than a correction to it, and the towers sit where they
            // were drawn without anything being moved.
            //
            // "Main" is an AuxiliaryNets ownership role, not a synonym for road. A track can be that
            // main network: it owns the bridge components and carries the road as its auxiliary. The
            // earlier RoadPrefab-only guard rejected the A pylon before its references could be
            // swapped, which is why a train lower deck could not be exported at all.
            // Selection is asked here as well as inside the composer. It is pure and both calls give
            // it the same width, measured from the same sections - the source road carries the
            // sections its clone will - and the same constraint, so both arrive at the same variant.
            // It has to be asked before either deck is cloned, because the answer decides which one is
            // cloned under the export name. Variants of one style disagree about this: the plain A
            // pylon hangs its second net above and its subway, train and tram variants hang theirs
            // below, so the question is about the variant and never about the style.
            var chosenWidth = BridgeGeneratorBase.WidthOf(upper.Prefab, upper.Width);
            var stated = options.DoubleDeck
                ? style.Select(chosenWidth, upper.IsRoad, doubleDeck: true).Variant?.LowerDeck
                : null;
            var arrangement = DeckArrangement.For(stated?.m_Position.y ?? 0f);
            // Creation and preview already resolved both requested decks before entering composition.
            var main = upper;
            Deck? auxiliary = null;
            if (chosen != null)
            {
                var roles = arrangement.Arrange(upper, chosen);
                main = roles.Main;
                auxiliary = roles.Auxiliary;
            }

            report.Stage("clone-decks");
            await GenerationWork.Next("clone selected deck");
            var auxiliaryName = auxiliary == null ? null
                : BridgeAssetInfo.CarriedDeckName(exportName, arrangement.MainIsChosenDeck);
            var (clone, auxiliaryClone) = cloner.CloneDecks(main, auxiliary, exportName, auxiliaryName, report);
            BridgeRoadGeneration.RegisterClone(main.Prefab, clone);
            if (auxiliary != null)
            {
                BridgeRoadGeneration.RegisterClone(auxiliary.Prefab, auxiliaryClone!);
                if (composer.BuildsAuxiliaryDeck)
                    composer.SetAuxiliaryDeck(auxiliary.Prefab, auxiliaryClone!, options.LowerDeckOpposite);
            }

            // Size from the archetype's root ownership role. For Suspension and ExtradosedBridge01
            // that is the converted upper road; for ExtradosedBridge02 the auxiliary is above, so
            // the chosen lower road/track is the root and supplies the width reference.
            // Grey double suspension owns the lower network, but its structure follows the upper
            // road. Network ownership must not choose the structural width measurement.
            var structuralDeck = options.DoubleDeck && composer.StructureFollowsUpperAuxiliary ? upper : main;
            report.Stage("generate-geometry");
            var variant = await composer.ApplyAsync(
                clone, style, structuralDeck.Width, options, measure: structuralDeck.Prefab);
            if (variant == null) return false;
            if (!variant.IsAvailable)
            {
                report.Failed(exportName, new InvalidOperationException("The selected bridge prototype is no longer installed."));
                return false;
            }

            // Movable generators apply their recorded aggregate and icon. Do not
            // replace them with another read from the original network Prefab here.
            if (!BridgeStyleDefinitions.IsMovable(style.Id))
                ApplyPrototypeIcon(clone, variant, report);
            if (BridgeProperName.Applies(style.Id))
                BridgeProperName.CreateAggregate(clone, towers);
            if (composer.BuildsAuxiliaryDeck)
            {
                var carried = auxiliaryClone!;
                // The coordinated path owns this clone before generation. Apply the
                // same native aggregate policy as the separately attached deck;
                // asset names and selected/shared networks are not renamed.
                if (BridgeStyleDefinitions.CarriedDeckUsesBridgeAggregate(style.Id, carried is RoadPrefab)
                    && clone.m_AggregateType != null)
                    carried.m_AggregateType = clone.m_AggregateType;
            }
            else if (auxiliary != null)
                AttachSecondDeck(
                    clone, auxiliaryClone!, options, style.Id, variant);
            report.Stage("network-fields");
            var nativeAssets = new List<PrefabBase>();
            if (preview == null)
            {
                if (!(composer.SelectedRoadUnlocks
                    ? BridgeUnlockPolicy.Apply(clone, main.Prefab, report, nativeAssets)
                    : composer.ApplyUnlocks(clone, variant, nativeAssets))) return false;
                // Extra auxiliary networks inherited from a road may still be shared native assets.
                var ownedNets = new HashSet<PrefabBase>(cloner.Nodes
                    .Where(node => node.NeedsSave && node.Target is NetGeometryPrefab)
                    .Select(node => node.Target), ReferenceEqualityComparer<PrefabBase>.Instance);
                BridgeNativeUnlock.ApplyOwnedAuxiliaries(clone, ownedNets);
            }
            var nodes = cloner.Nodes
                .Concat(nativeAssets.Select(p => new PrefabCloneNode(p, p, false, true, null)))
                .Concat(towers.Created.Select(prefab =>
                    new PrefabCloneNode(prefab, prefab, false, true, null)))
                .ToList();
            // Preview and native persistence consume the same network fields.
            // Resolve mandatory links before either hand-off, including private
            // dependencies serialized separately from the root.
            var fields = new BridgeNetworkFields();
            foreach (var node in nodes)
                if (node.NeedsSave) fields.RequirePrefab(node.Target);

            // A copy is not a replacement for its donor. Native PrefabID already uses
            // Target.name (including the bridge UUID) and the copy's asset GUID.
            // Do not publish inherited donor aliases for any private node in this graph.
            foreach (var node in nodes.Where(node => node.NeedsSave))
            {
                node.Target.Remove<ObsoleteIdentifiers>();
                node.Target.version = 1;
            }
            if (preview != null)
            {
                // Preview and permanent generation share composition, not identity
                // or publication. A later Create request always runs this method anew.
                if (report.FailedRoads != failuresBefore) return false;
                preview.SetResult(clone, variant, roadContext.Capture());
                return true;
            }
            if (report.FailedRoads != failuresBefore) return false;
            report.Stage("prepare-assets");
            var products = BridgeDeckProducts.Create(nodes, exportName, clone, auxiliaryClone, cloner);
            clone = products.Main;
            BridgeAssetAppearance.Prepare(clone, style.Id, palette, nodes, towers.OwnsPaletteSurface);
            var pack = BridgeAssetPack.Ensure(_prefabSystem, creating: true);
            if (pack == null)
            {
                report.Failed(exportName, new InvalidOperationException("BridgeBuilder asset pack is unavailable."));
                return false;
            }
            foreach (var node in nodes.Where(node => node.NeedsSave))
                if (node.Target is NetGeometryPrefab network) BridgeAssetPack.Assign(network, pack);
            if (BridgeAssetInfo.IsPrefabName(clone.name))
                BridgeAssetCatalog.Attach(clone, new BridgeAssetInfo(clone.name,
                    BridgeNaming.BaseName(upper, chosen, style), upper.Id, options.DoubleDeck ? chosen?.Id : null,
                    style.Id, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)));
            foreach (var node in nodes.Where(n => n.NeedsSave))
            {
                BridgeNativePresentation.Prepare(node.Target);
            }
            // Check the actual child destinations before native registration can write a CID.
            var gameRoot = UnityEngine.Application.persistentDataPath;
            var childPaths = nodes
                .Where(n => n.NeedsSave && n.Target is (NetSectionPrefab or NetPiecePrefab or NetLanePrefab))
                .Select(n => Path.Combine(gameRoot, BridgePrefabPersistence.RelativePathFor(n.Target.name)))
                .ToArray();
            if (childPaths.Distinct(BridgeFileAccess.PathComparer).Count() != childPaths.Length)
                throw new InvalidOperationException("Road children share a physical asset name.");
            BridgeFileAccess.RequireOwnerWrite(gameRoot, exportName,
                childPaths.SelectMany(path => new[] { path, path + ".cid" }));
            report.Stage("save-prefabs");
            report.SavedDependencies = BridgePrefabPersistence.Save(nodes, products);
            var savedDeck = products.Carried;
            BridgeAssetCatalog.SavedRoot(exportName, clone.asset.id.guid.ToString(),
                savedDeck?.name, savedDeck?.asset.id.guid.ToString());
            report.Stage("save-dependencies");
            if (!BridgeDependencyPersistence.Save(clone.name,
                nodes.Where(node => node.NeedsSave && node.Target.asset != null)
                    .Select(node => roadContext.Dependencies.Record(node.Target.asset)), roadContext.Dependencies,
                out var copied, out var copyError, out _, throwOnFileError: true))
            {
                report.Failed(exportName, new InvalidOperationException("External dependency persistence failed: " + copyError));
                return false;
            }
            report.SavedDependencies += copied;
            // This call's successful persistence is the dependency guarantee for
            // the newly generated native graph. Do not resolve/index it a second
            // time here; existing-asset migration/self-check validation is separate.
            report.Stage("native-publication");
            return World.GetOrCreateSystemManaged<BridgePublicationSystem>().Publish(nodes, report, ready =>
            {
                onPublished?.Invoke(ready);
            });
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception)
        {
            report.Failed(exportName, exception);
            return false;
        }
        finally
        {
            // Capture even a partial graph so failed previews can be completely
            // discarded without touching any shared archetype or source road.
            preview?.Adopt(cloner.Nodes, towers.Created);
        }
    }



    /// <summary>
    /// The generated bridge is presented as the selected bridge design, not as another copy of its
    /// carried road. The icon URI remains owned by the archetype's content; catalogue selection has
    /// already rejected that donor when its DLC or mod prerequisite is unavailable.
    /// </summary>
    private static void ApplyPrototypeIcon(
        NetGeometryPrefab target, BridgeStyleVariant variant, ExportReport report)
    {
        var targetUi = target.components.OfType<UIObject>().FirstOrDefault();
        if (targetUi == null)
        {
            report.Warning(
                $"'{target.name}' has no UIObject, so the icon from bridge prototype "
                + $"'{variant.Name}' could not be assigned.");
            return;
        }

        targetUi.m_Icon = variant.RecordedIcon
            ?? variant.Donor.components.OfType<UIObject>().FirstOrDefault()?.m_Icon
            ?? string.Empty;
        if (string.IsNullOrWhiteSpace(targetUi.m_Icon))
            report.Warning($"Bridge prototype '{variant.Name}' does not expose a UI icon.");
    }

    /// <summary>Attaches the private second deck on the side declared by the archetype.</summary>
    private static void AttachSecondDeck(
        NetGeometryPrefab main,
        NetGeometryPrefab auxiliaryClone,
        BridgeOptions options,
        string styleId,
        BridgeStyleVariant variant)
    {
        // The archetype the bridge was built from is the double deck version of its style, so it
        // already states where the second deck runs and which way. The composer refuses to build at
        // all when the style has no such version, so reaching here without one is a contradiction.
        var arrangement = variant.LowerDeck ??
            throw new InvalidOperationException($"'{variant.Name}' has no second-deck arrangement.");

        // A double-deck bridge's node-link rule belongs to the prototype component that owns the
        // auxiliary entry. ExtradosedBridge01 and the expansion pack's double-deck suspension bridge
        // both set this to true. Read it from the selected variant rather than recreating the same bit
        // from memory so the generated network follows the prototype at its nodes as well as in deck
        // position.
        var linkEndOffsets = variant.LinkEndOffsets;

        // The auxiliary is whichever pointer did not become the main network. Normally that is the
        // selected lower deck; for the A pylon the pointers were exchanged and it is the converted
        // upper road.

        var prototypeAuxiliaryDeck = arrangement.m_Prefab as NetGeometryPrefab;
        if (!variant.IsRecorded && prototypeAuxiliaryDeck == null)
        {
            throw new InvalidOperationException(
                $"'{variant.Name}' has no usable auxiliary network for the selected second deck.");
        }

        DoubleDeckComposer.PrepareDeck(
            auxiliaryClone, main, prototypeAuxiliaryDeck);

        // ExtradosedBridge01's lower network belongs to the same named bridge as its root deck. Its
        // prototype auxiliary is a train track, and blindly retaining that aggregate makes the lower
        // road receive an ordinary street/road/track name. The style table records the exception; the
        // generated deck takes the already-copied aggregate from the main bridge, without inferring
        // anything from a generated name or from geometry.
        // Golden Gate's lower road also belongs to the named bridge. In particular, a road
        // below a rail carrier retains its own seam rules, but not its Highway/Street naming
        // aggregate. Reuse the main bridge's native aggregate and its localized bridge name.
        // This changes neither the private prefab identity nor the rail auxiliary behavior.
        if (BridgeStyleDefinitions.CarriedDeckUsesBridgeAggregate(styleId, auxiliaryClone is RoadPrefab)
            && main.m_AggregateType != null)
        {
            auxiliaryClone.m_AggregateType = main.m_AggregateType;
        }

        DoubleDeckComposer.Apply(
            main, auxiliaryClone, arrangement,
            linkEndOffsets, options.LowerDeckOpposite);
    }
}
