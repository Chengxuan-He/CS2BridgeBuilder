using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using BridgeBuilder.Settings;
using BridgeBuilder.UI;





using CS2Mods.Shared.Infrastructure;
using Game;



using Game.Prefabs;
using Game.Tools;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private void CreateRuntimeBridge(BridgeRuntimeRequest request, BridgeOptions? exportOptions = null)
    {
        ExportStateStore state;
        try { state = ExportStateStore.Load(); }
        catch (Exception error)
        {
            // No UUID, material work or native publication has been started.
            Mod.Log.Error(error, "Could not read the bridge export state before creation.");
            BridgeRuntimeRequests.Complete("ExportStateUnavailable");
            return;
        }
        var report = new ExportReport(logIssues: false);
        var upper = DeckCatalog.Find(request.UpperDeckId);
        var lower = string.IsNullOrEmpty(request.LowerDeckId)
            ? null
            : DeckCatalog.Find(request.LowerDeckId);
        var style = BridgeStyleCatalog.Find(request.StyleId);

        if (upper == null)
        {
            report.Failed("(runtime bridge)", new InvalidOperationException(
                "The selected upper network is no longer registered."));
            Finish(report, state, "Create runtime bridge", showMessage: false);
            BridgeRuntimeRequests.Complete("UpperUnavailable");
            return;
        }

        if (style == null || !style.IsInstalled)
        {
            report.Failed("(runtime bridge)", new InvalidOperationException(
                "The selected bridge prototype is no longer installed."));
            Finish(report, state, "Create runtime bridge", showMessage: false);
            BridgeRuntimeRequests.Complete("StyleUnavailable");
            return;
        }

        // Fixed generators use their selected source directly. Only the current movable
        // routes consume packaged materials; their native content guard is not global.
        // This source check also runs again when asynchronous preparation resumes.
        if (BridgeStyleDefinitions.IsMovable(style.Id) && BridgePreparedMaterials.RequestFiles == null)
        {
            PrepareMaterialFiles(style.Id, () => CreateRuntimeBridge(request, exportOptions), FailMaterialCreation);
            return;
        }

        var doubleDeck = !string.IsNullOrEmpty(request.LowerDeckId);
        if (doubleDeck && lower == null)
        {
            report.Failed("(runtime bridge)", new InvalidOperationException(
                "The selected lower network is no longer registered."));
            Finish(report, state, "Create runtime bridge", showMessage: false);
            BridgeRuntimeRequests.Complete("LowerUnavailable");
            return;
        }

        if (!style.Variants.Any(variant => variant.IsDoubleDeck == doubleDeck))
        {
            report.Failed("(runtime bridge)", new InvalidOperationException(
                doubleDeck
                    ? "The selected bridge style has no double-deck prototype."
                    : "The selected bridge style has no single-deck prototype."));
            Finish(report, state, "Create runtime bridge", showMessage: false);
            BridgeRuntimeRequests.Complete(doubleDeck
                ? "NoDoublePrototype"
                : "NoSinglePrototype");
            return;
        }

        string DefaultLabel()
        {
            string RoadName(Deck deck) => deck.Road?.Name ?? DeckCatalog.DisplayNameOf(deck.Prefab);
            string name = style.DisplayName + "·" + RoadName(upper);
            return lower == null ? name : name + "·" + RoadName(lower) + "·"
                + RuntimeUiText.Get(request.LowerDeckOpposite ? "OppositeDirection" : "SameDirection");
        }
        var displayName = string.IsNullOrWhiteSpace(request.DisplayName) ? DefaultLabel() : request.DisplayName.Trim();
        var options = exportOptions ?? new BridgeOptions
        {
            DoubleDeck = doubleDeck,
            LowerDeckId = lower?.Id,
            LowerDeckOpposite = request.LowerDeckOpposite,
        };

        string prefabName;
        try
        {
            var loaded = LoadedExportNames();
            prefabName = BridgeUuidReservation.Reserve(UnityEngine.Application.persistentDataPath, owner =>
                loaded.Contains(owner) || state.Contains(owner) || BridgeAssetCatalog.CreatingOrRetiring(owner)
                || Colossal.IO.AssetDatabase.AssetDatabase.user.TryGetAsset(
                    "ImportedData/" + owner + "/Prefabs/Bridge.Prefab", out _), BridgeAssetInfo.NewPrefabName);
        }
        catch (Exception e)
        {
            report.Failed("(runtime bridge)", e);
            Finish(report, state, "Create runtime bridge", showMessage: false);
            BridgeRuntimeRequests.Complete("UuidFailed");
            return;
        }

        // Keep pending metadata until publication or failure. The claimed directory fences concurrent writers.
        if (!BridgeAssetCatalog.Begin(new BridgeAssetInfo(prefabName,
            displayName,
            upper.Id, lower?.Id, style.Id, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), pending: true)))
        {
            report.Failed(prefabName, new InvalidOperationException("Could not reserve the bridge UUID for creation."));
            Finish(report, state, "Create runtime bridge", showMessage: false);
            BridgeRuntimeRequests.Complete("AssetMetadataFailed", displayName);
            return;
        }

        bool queued;
        try
        {
            queued = TryBuildBridge(
                upper, lower, style, prefabName, options, overwrite: false, report,
                onPublished: ready =>
                {
                    var committed = false;
                    try
                    {
                        if (ready)
                            committed = CompleteRuntimeBridge(upper, lower, style, prefabName, displayName, state, report,
                                request.BuildAfterCreate);
                    }
                    catch (Exception exception) { report.Failed(prefabName, exception); }
                    if (!committed) DeferFailedCreation(prefabName, report);
                    Finish(report, state, "Create runtime bridge", showMessage: false);
                    // Refresh only after publication and export-state persistence, so the
                    // new bridge cannot re-enter the selectable source-road catalogue.
                    if (committed) Refresh();
                }, palette: request.Palette);
        }
        catch (Exception e)
        {
            report.Failed(prefabName, e);
            queued = false;
        }
        if (!queued)
        {
            DeferFailedCreation(prefabName, report);
            Finish(report, state, "Create runtime bridge", showMessage: false);
        }
    }

    private bool CompleteRuntimeBridge(
        Deck upper, Deck? lower, BridgeStyle style, string prefabName, string displayName,
        ExportStateStore state, ExportReport report, bool buildAfterCreate)
    {
        var recorded = BridgeAssetCatalog.Commit(prefabName);

        if (recorded)
        {
            try
            {
                state.Record(prefabName, RuntimeFingerprint(upper, lower, style));
                Mod.ReloadActiveLocale();
                var activated = buildAfterCreate && ActivatePrefab(prefabName);
                BridgeRuntimeRequests.Complete(activated
                    ? "CreatedActive"
                    : !buildAfterCreate ? "CreatedManage"
                    : _activationLocked ? "CreatedLocked" : _activationFailure,
                    displayName, prefabName);
                // Create-only confirms successful publication/assetInfo without entering the tool.
                // Create-and-build keeps its existing activation and locked-bridge dialog behavior.
                if (!buildAfterCreate)
                    Mod.ShowMessage(UiStringCatalog.Current.Title,
                        RuntimeUiText.Get("CreatedManage", displayName));
            }
            catch (Exception exception)
            {
                // The asset metadata is the commit point. UI/cache failures cannot undo it.
                report.Warning("Bridge committed, but its UI/cache refresh failed: " + exception.Message);
                BridgeRuntimeRequests.Complete("CreatedManage", displayName, prefabName);
            }
            return true;
        }
        else
        {
            report.Failed(prefabName, new IOException(
                "The prefab was created, but its completion metadata could not be saved."));
            BridgeRuntimeRequests.Complete("AssetMetadataFailed", displayName);
            return false;
        }
    }

    private void DeferFailedCreation(string prefabName, ExportReport report)
    {
        if (report.FailedRoads == 0)
            report.Failed(prefabName, new InvalidOperationException("Bridge creation stopped before publication completed."));
        if (!BridgeAssetCatalog.EndCreation(prefabName)) return;
        BridgeDeferredRemoval.MarkFailedCreation(prefabName);
        // Keep live native indices and geometry allocated; retire audited disk files at boot.
        foreach (var prefab in PrefabCatalog.GetAll(_prefabSystem).OfType<NetGeometryPrefab>())
            if (BridgeRemovalNetwork.Owns(prefabName, prefab))
                HideRemovedBridge(prefab);
        report.Warning($"Creation '{prefabName}' did not commit; existing output is queued for tombstone retirement.");
        BridgeRuntimeRequests.Complete("CreateFailed");
    }

    private static string RuntimeFingerprint(Deck upper, Deck? lower, BridgeStyle style)
    {
        return string.Join("|", new[]
        {
            "runtime-v1",
            upper.Road?.Fingerprint ?? upper.Id,
            style.Id,
            lower?.Id ?? string.Empty,
            lower == null ? "single" : "opp",
        });
    }

    private void ActivateRuntimeBridge(string prefabName)
    {
        if (!BridgeAssetInfo.IsPrefabName(prefabName)
            || BridgeAssetCatalog.Find(prefabName) == null)
        {
            BridgeRuntimeRequests.Complete("ActivateInvalid");
            return;
        }

        BridgeRuntimeRequests.Complete(ActivatePrefab(prefabName)
            ? "Activated"
            : _activationLocked ? "ActivateLocked" : _activationFailure, prefabName);
    }

    private bool ActivatePrefab(string prefabName)
    {
        _activationLocked = false;
        _activationFailure = "ActivateFailed";
        try
        {
            var prefab = PrefabCatalog.GetAll(_prefabSystem)
                .OfType<NetGeometryPrefab>()
                .FirstOrDefault(candidate =>
                    string.Equals(candidate.name, prefabName, StringComparison.Ordinal));
            if (prefab == null || BridgeUnlockPolicy.PlacementBlocked(prefab))
            { _activationFailure = "ActivateUnloaded"; return false; }
            if ((_gameMode & GameMode.Game) != 0)
            {
                if (!BridgeAssetInfo.IsPrefabName(prefabName)
                    || !BridgeUnlockPolicy.TryPrepareBuild(prefab, _prefabSystem, EntityManager,
                        out var locked)) { _activationFailure = "ActivateNotReady"; return false; }
                if (locked)
                {
                    _activationLocked = true;
                    // Both Create-and-build and management Build enter here. Only the original
                    // prototype's actual lock state may produce the not-unlocked dialog.
                    Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("ActivateLocked"));
                    return false;
                }
            }
            if (!World.GetOrCreateSystemManaged<ToolSystem>().ActivatePrefabTool(prefab))
            { _activationFailure = "ActivateToolFailed"; return false; }
            World.GetExistingSystemManaged<BridgeBuilderUISystem>()?.CloseForBuild();
            return true;
        }
        catch (Exception exception)
        {
            Mod.Log.Error(exception, $"Could not activate runtime bridge '{prefabName}'");
            return false;
        }
    }

    private void RenameRuntimeBridge(string prefabName, string displayName)
    {
        if (!BridgeAssetInfo.IsPrefabName(prefabName))
        {
            BridgeRuntimeRequests.Complete("RenameInvalid");
            return;
        }
        if (string.IsNullOrWhiteSpace(displayName))
        {
            BridgeRuntimeRequests.Complete("NameRequired");
            return;
        }

        // Same-label retries still reconcile all native locales after an interrupted edit.
        if (!BridgeAssetCatalog.Rename(prefabName, displayName))
        {
            BridgeRuntimeRequests.Complete("RenameFailed");
            World.GetExistingSystemManaged<BridgeBuilderUISystem>()?.ReportRenameFailure(prefabName, displayName);
            return;
        }

        // Keep the live object consistent so a later native save cannot restore the old label.
        foreach (var prefab in PrefabCatalog.GetAll(_prefabSystem).Where(p => p.name == prefabName))
        {
            var metadata = prefab.GetComponent<UIObject>();
            if (metadata != null && BridgeAssetCatalog.Find(prefabName) is { } entry) metadata.name = BridgeAssetMetadata.Encode(entry);
        }

        // A label edit must not run asset-pack maintenance or rebuild the deck/preview
        // catalogues. Keep the persistent UUID and the live network graph untouched.
        Mod.ReloadActiveLocale();
        BridgeBuilderUISystem.RequestRefresh();
        World.GetExistingSystemManaged<BridgeRailSeamAuditSystem>()?.Restart("bridge renamed: " + prefabName);
        Mod.Log.Info($"Bridge renamed: prefab={prefabName}; display name persisted; network identity unchanged.");
        BridgeRuntimeRequests.Complete(
            "Renamed", displayName.Trim(), prefabName);
    }

    private void DeleteRuntimeBridge(string prefabName)
    {
        if (!BridgeAssetInfo.IsPrefabName(prefabName))
        {
            FailDeletion(prefabName, "DeleteMissing", "Bridge UUID assetInfo is missing or invalid.");
            return;
        }

        try
        {
            BridgeDeferredRemoval.Verify(prefabName);
            if (BridgeDeferredRemoval.Pending(prefabName) || !BridgeDeferredRemoval.CanEditMap(prefabName)
                || !BridgePrefabRetirement.Ready(EntityManager, _prefabSystem))
            {
                BridgeDeferredRemoval.Schedule(prefabName);
                return;
            }
            var assetInfo = new BridgeAssetInfo(prefabName, BridgeDeferredRemoval.Result(prefabName).Name, "", null, "", "");
            EntityManager.CompleteAllTrackedJobs();
            var roots = RemovalRoots(prefabName, PrefabCatalog.GetAll(_prefabSystem)).ToArray();
            var ids = new HashSet<Entity>();
            foreach (var root in roots)
                if (_prefabSystem.TryGetEntity(root, out var id)) ids.Add(id);
            var plan = BridgeInstanceRemoval.Collect(EntityManager, ids,
                (networkPrefab, child) => BridgeOwnerCleanupSystem.IsPrivateObject(
                    EntityManager, _prefabSystem, child, prefabName, networkPrefab: networkPrefab));
            // The batch map phase has already finished. A new placement must not start
            // another map mutation interleaved with the batch directory removals.
            if (BridgeBulkRemoval.MapWasClearedFor(prefabName) && (plan.DeletedEntities.Count != 0 || plan.UpdatedEntities.Count != 0))
            {
                FailDeletion(prefabName, "DeleteUnsafe", "A bridge was placed after batch map cleanup.");
                return;
            }
            if (!plan.CanApply(EntityManager, out var blocked))
            {
                FailDeletion(prefabName, "DeleteUnsafe", blocked);
                return;
            }
            BridgeDeferredRemoval.Verify(prefabName);
            // Stop placement before marking any entity. A temporary tool preview is not a
            // placed bridge, and must be released by its owning tool, not by our PrefabRef query.
            var tools = World.GetOrCreateSystemManaged<ToolSystem>();
            if (roots.Contains(tools.activePrefab)) tools.ActivatePrefabTool(null);
            if (plan.DeletedEntities.Contains(tools.selected)) tools.selected = Entity.Null;
            if (BridgePreviewState.ClearExisting(prefabName) || BridgePreviewState.Selection == null) ClearPreview();
            World.GetOrCreateSystemManaged<BridgeOwnerCleanupSystem>().ApplyMap(prefabName, plan);
            _pendingRemoval = plan;
            _removingAsset = assetInfo;
            _removalStartedUtc = DateTime.UtcNow;
            Mod.Log.Info($"Removing '{prefabName}': {plan.DeletedEntities.Count} network entities; "
                + "waiting for catalogue exclusion; prefabs remain registered until shutdown.");
            if (plan.IsComplete(EntityManager)) CompleteRuntimeDeletion();
        }
        catch (Exception exception)
        {
            FailDeletion(prefabName, "DeleteUnsafe", "Could not safely begin deletion.", exception);
        }
    }

    private void CompleteRuntimeDeletion()
    {
        var assetInfo = _removingAsset;
        var placed = _pendingRemoval?.DeletedEntities.Count ?? 0;
        _pendingRemoval = null;
        if (assetInfo == null) return;
        var prefabName = assetInfo.PrefabName;
        var state = ExportStateStore.Load();
        var report = new ExportReport();
        var removed = RemoveByName(prefabName, state, report);
        // Scheduling succeeded only after native instance cleanup and durable consent.
        if (removed.Contains(prefabName))
        {
            BridgeDeferredRemoval.Remember(prefabName,assetInfo.DisplayName,placed);
            Mod.Log.Info("Waiting for verified logical deletion: "+prefabName);
        }
        else
        {
            FailDeletion(prefabName, "DeleteIncomplete",
                "Bridge removal could not be scheduled. "
                + "See ModsData/BridgeBuilder/last-export-report.txt for the operation failure.");
        }

        var batchOwner = BridgeBulkRemoval.IncludesMapOwner(prefabName);
        Finish(report, state, "Delete runtime bridge", showMessage: false, refreshBindings: !batchOwner);
        // The batch already excludes all targets. Rebuild once after terminal verification.
        if (batchOwner) _batchRefreshPending = true;
        else Refresh();
        _removingAsset = null;
    }

    private void FailDeletion(string prefabName, string stage, string reason, Exception? exception = null)
    {
        var message = $"Bridge deletion failed: stage='{stage}', prefab='{prefabName}'. {reason}";
        if (exception == null) Mod.Log.Error(message);
        else Mod.Log.Error(exception, message);
        _pendingRemoval = null;
        _removingAsset = null;
        BridgeDeferredRemoval.Complete(prefabName, false);
        BridgeRuntimeRequests.Complete(BridgeDeferredRemoval.FailureStatus(prefabName, stage));
        BridgeBulkRemoval.Completed(prefabName, false);
    }

    private HashSet<string> LoadedExportNames()
    {
        var owners = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var prefab in PrefabCatalog.GetAll(_prefabSystem))
        {
            if (BridgeAssetInfo.TryFileOwner(prefab.name, out var owner)) owners.Add(owner);
            if (BridgeAssetInfo.TryFileOwner(prefab.asset?.path, out owner)) owners.Add(owner);
        }
        return owners;
    }

    private void RemoveOne()
    {
        var state = ExportStateStore.Load();
        var report = new ExportReport();
        var upper = DeckCatalog.Find(Mod.Setting?.UpperDeckId);
        if (upper == null)
        {
            report.Failed("(no deck)", new InvalidOperationException(
                "No upper deck is selected, so there is no exported bridge to remove."));
            Finish(report, state, "Remove bridge");
            return;
        }

        // A deck/style combination can match multiple UUIDs. Never guess which
        // owner to remove or let this legacy settings entry bypass confirmation.
        var lower = Mod.Setting?.LowerDeckId ?? "";
        var style = BridgeStyleCatalog.Resolve(Mod.Setting?.BridgeStyleId);
        var targets = BridgeAssetCatalog.Load().Where(a => a.UpperDeckId == upper.Id
            && (a.LowerDeckId ?? "") == lower && a.StyleId == style?.Id).Take(2).ToArray();
        if (targets.Length == 1) BridgeBuilderUISystem.ConfirmDelete(targets[0].PrefabName);
        else BridgeRuntimeRequests.Complete("DeleteMissing");
    }

}
