using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using BridgeBuilder.Settings;
using BridgeBuilder.UI;
using Colossal.Serialization.Entities;
using CS2Mods.Shared;

using CS2Mods.Shared.Discovery;

using CS2Mods.Shared.Infrastructure;
using Game;



using Game.Prefabs;

using System;
using System.Collections.Generic;
using System.Globalization;

using System.Linq;

using Unity.Entities;

namespace BridgeBuilder.Systems;

/// <summary>
/// Owns everything that needs a loaded world: it discovers what can serve as a deck and which bridge
/// styles are available, publishes both to the options page, and builds the one bridge the page asks
/// for.
///
/// One bridge per run, deliberately. A bridge is a pairing - this deck on top, that one underneath,
/// in this style - and a pairing does not distribute over a list.
/// </summary>
public partial class BridgeGenerationSystem : GameSystemBase
{
    private const int PageRefreshCooldownFrames = 60;
#if DEBUG
    private bool _readCaptureRequests;
#endif
    private bool _reportedDiscoveryFailure;
    private const int PageOnScreenGraceFrames = 30;

    private PrefabSystem _prefabSystem = null!;
    private ExportSettings _settings = null!;
    private GameMode _gameMode;
    private int _waitFrames;
    private int _quietFrames;
    private int _lastCandidateCount = -1;
    private bool _settling;
    private int _pageRefreshCooldown;
    private int _framesSincePageView = int.MaxValue;
    private int _previewRevision = -1;
    private int _previewFailedRevision = -1;
    private BridgePreviewSession? _previewSession;
    private BridgePreviewDrawList? _previewDraws;
    private BridgePreviewRenderer? _previewRenderer;
    private bool _previewReleasePending;
    private BridgeInstanceRemoval? _pendingRemoval;
    private BridgeAssetInfo? _removingAsset;
    private DateTime _removalStartedUtc;
    private bool _batchRefreshPending;
    private bool _activationLocked;
    private string _activationFailure = "ActivateFailed";

    protected override void OnCreate()
    {
        base.OnCreate();
        _prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
        InitializeNativeNames();
        Enabled = false;
    }

    protected override void OnGamePreload(Purpose purpose, GameMode mode)
    {
        base.OnGamePreload(purpose,mode);
        Enabled = false;
        BridgeZipExport.InvalidateAll();
#if DEBUG
        CancelRoadBufferDiagnostics();
        CancelPlacementDiagnostics();
#endif
        BridgeBulkRemoval.WorldChanging();
        _batchRefreshPending = false;
        BridgeRuntimeRequests.WorldChanging();
        RoadSelectionModel.TakeRequest();
        BridgePreviewState.Clear();
        CancelMaterialPreparation();
        BridgeAssetCatalog.ResetSession();
        ClearPreview();
        _pendingRemoval=null;
        _removingAsset=null;
    }

    protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
    {
        CancelMaterialPreparation();
        base.OnGameLoadingComplete(purpose, mode);
        QueueNativeNames();
        _reportedDiscoveryFailure = false;
#if DEBUG
        _readCaptureRequests = true;
        CancelPlacementDiagnostics();
#endif
        _settings = ExportSettings.Load();
        _gameMode = mode;
        _waitFrames = 0;
        _quietFrames = 0;
        _lastCandidateCount = -1;
        _settling = false;
        _pageRefreshCooldown = 0;

        UiStrings text = UiStringCatalog.Current;
        var isEditor = (mode & GameMode.Editor) != 0;
        var isGame = (mode & GameMode.Game) != 0;
        if (!isEditor && !isGame)
        {
            RoadSelectionModel.PublishMessage(this, text.StateNoWorld);
            Enabled = false;
            return;
        }

        RoadSelectionModel.PublishMessage(this, RuntimeUiText.Get("Scanning"));
        _settling = true;
        // UI callbacks can still arrive between preload and completion. Discard
        // selections made against the outgoing catalogue before accepting requests.
        RoadSelectionModel.TakeRequest();
        BridgePreviewState.Clear();
        BridgeRuntimeRequests.BeginCatalogLoad(worldLoaded: true);
        Enabled = true;
    }

    protected override void OnDestroy()
    {
        ReleaseNativeNames();
        CancelMaterialPreparation();
#if DEBUG
        CancelRoadBufferDiagnostics();
        CancelPlacementDiagnostics();
#endif
        ClearPreview();
        BridgePreviewState.Clear();
        RoadSelectionModel.ReleaseIfOwner(this, UiStringCatalog.Current.StateNoWorld);
        MovableRoadGpu.RetryCleanup(wait: false);
        base.OnDestroy();
    }

    protected override void OnStopRunning()
    {
#if DEBUG
        CancelRoadBufferDiagnostics();
        CancelPlacementDiagnostics();
#endif
        CancelMaterialPreparation();
        BridgeRuntimeRequests.BeginCatalogLoad();
        _pendingRemoval = null;
        _removingAsset = null;
        ClearPreview();
        BridgePreviewState.Clear();
        base.OnStopRunning();
    }

    protected override void OnUpdate()
    {
        // Track the map phase too. A partially failed batch may never finish an individual owner.
        if (BridgeBulkRemoval.ActiveBatch != 0) _batchRefreshPending = true;
        MovableRoadGpu.RetryCleanup(wait: false);
        RefreshNativeNames();
        if (YieldPreviewToCreation() || UpdatePreviewWork()) return;
#if DEBUG
        // Only load and explicit refresh events admit new developer requests.
        // Existing requests can finish without polling for other files.
        var requested = !_settling && _readCaptureRequests;
        if (requested)
        {
            _readCaptureRequests = false;
            BridgeCatalogCapture.TryWrite(_prefabSystem, refresh: false);
        }
        InspectPlacedRoadMaterials(requested);
        if (!_settling) CaptureRequestedPlacement(requested);
#endif
        // A queued update may need the next outer PrefabSystem pass. Do not process another
        // create/delete request until its scheduled publication callback has finished.
        if (World.GetOrCreateSystemManaged<BridgePublicationSystem>().IsPending) return;
        if (_pendingRemoval != null)
        {
            if (_removingAsset == null || !BridgeDeferredRemoval.CanContinue(_removingAsset.PrefabName))
            {
                _pendingRemoval = null;
                _removingAsset = null;
                return;
            }
            if (!BridgePrefabRetirement.ContextReady) { _removalStartedUtc = DateTime.UtcNow; return; }
            if (!BridgePrefabRetirement.Ready(EntityManager,_prefabSystem)) return;
            try
            {
                if (_pendingRemoval.IsComplete(EntityManager)) CompleteRuntimeDeletion();
                else if (DateTime.UtcNow - _removalStartedUtc > TimeSpan.FromSeconds(90))
                    FailDeletion(_removingAsset?.PrefabName ?? "", "DeleteIncomplete",
                        "Native network cleanup did not complete within 90 seconds; assets retained.");
            }
            catch (Exception exception)
            {
                FailDeletion(_removingAsset?.PrefabName ?? "", "DeleteIncomplete",
                    "Could not finish native network cleanup safely.", exception);
            }
            return;
        }
        if (_previewReleasePending) ClearPreview();
        if (UpdateMaterialPreparation()) return;
        if (!_settling)
        {
            if (_batchRefreshPending && BridgeBulkRemoval.ActiveBatch == 0 && !BridgeDeferredRemoval.Saving)
            {
                _pageRefreshCooldown = PageRefreshCooldownFrames;
                Refresh();
                return;
            }
            if (BridgeRuntimeRequests.TryTake(out var runtimeRequest, !BridgeDeferredRemoval.Saving) && runtimeRequest != null)
            {
                HandleRuntimeRequest(runtimeRequest);
                return;
            }

            if (BridgeDeferredRemoval.Saving) return;
            switch (RoadSelectionModel.TakeRequest())
            {
                case ExporterRequest.Refresh:
#if DEBUG
                    _readCaptureRequests = true;
#endif
                    _pageRefreshCooldown = PageRefreshCooldownFrames;
                    Refresh();
                    return;
                case ExporterRequest.ExportSelected:
                    _pageRefreshCooldown = PageRefreshCooldownFrames;
                    ExportOne();
                    return;
                case ExporterRequest.RemoveSelected:
                    _pageRefreshCooldown = PageRefreshCooldownFrames;
                    try { RemoveOne(); }
                    catch (Exception error)
                    {
                        Mod.Log.Error(error, "Could not prepare bridge removal from settings.");
                        BridgeRuntimeRequests.CompleteReportedFailure(error is System.IO.IOException or System.IO.InvalidDataException
                            or UnauthorizedAccessException or System.Text.DecoderFallbackException
                            ? "ExportStateUnavailable" : "DeleteDialogFailed");
                    }
                    return;
            }
        }

        if (_previewRevision != BridgePreviewState.Revision)
        {
            ClearPreview();
            if (!_settling)
            {
                _previewRevision = BridgePreviewState.Revision;
                if (BridgePreviewState.Selection != null) BuildPreview(BridgePreviewState.Selection, _previewRevision);
            }
        }
        if (_materialRead != null) return;
        try
        {
            ResizePreviewIfNeeded();
            RecolorPreviewIfNeeded();
            if (_previewWork == null) _previewRenderer?.Tick();
        }
        catch (Exception error)
        {
            if (CurrentPreview(_previewRevision))
            {
                BridgePreviewCleanup.Warn(error, $"Preview update failed for {BridgePreviewState.Key}, revision {_previewRevision}.");
                FailPreview(_previewRevision, "RenderFailed");
            }
        }
        if (_settling)
        {
            UpdateSettling();
            return;
        }

        if (_pageRefreshCooldown > 0) _pageRefreshCooldown--;

        var viewed = RoadSelectionModel.TakePageViewed();
        if (viewed) _framesSincePageView = 0;
        else if (_framesSincePageView < int.MaxValue) _framesSincePageView++;
        if (_framesSincePageView > PageOnScreenGraceFrames) RoadSelectionModel.SetPageOnScreen(false);

        if (viewed && _pageRefreshCooldown == 0 && !_batchRefreshPending)
        {
            _pageRefreshCooldown = PageRefreshCooldownFrames;
            Refresh();
        }
    }

    private void UpdateSettling()
    {
        _waitFrames++;
        int count;
        try
        {
            count = RoadBuilderCompatibility.IsAvailable ? RoadBuilderDiscovery.CountRoads(_prefabSystem) : 0;
        }
        catch (Exception exception)
        {
            count = 0;
            if (!_reportedDiscoveryFailure)
            {
                _reportedDiscoveryFailure = true;
                ModHost.Log.Warn(exception, "Optional Road Builder discovery failed; other networks remain available.");
            }
        }

        if (count != _lastCandidateCount)
        {
            _lastCandidateCount = count;
            _quietFrames = 0;
        }
        else
        {
            _quietFrames++;
        }

        // Road Builder roads are optional - every
        // registered road and track is a usable deck - so a count of zero still settles.
        var settled = _quietFrames >= _settings.QuietFrames;
        if (!settled && _waitFrames < _settings.MaxWaitFrames) return;

        _settling = false;
        _pageRefreshCooldown = 0;
        Refresh();
    }

    /// <summary>Re-reads the decks and styles, then republishes the status text.</summary>
    private void Refresh()
    {
        if (BridgeBulkRemoval.ActiveBatch == 0) _batchRefreshPending = false;
        BridgeRuntimeRequests.BeginCatalogLoad();
        try
        {
            RefreshCatalogs();
        }
        finally
        {
            BridgeRuntimeRequests.EndCatalogLoad();
        }
    }

    private void RefreshCatalogs()
    {
        IReadOnlyList<RoadBuilderRoad> roads = Array.Empty<RoadBuilderRoad>();
        var generated = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            generated.UnionWith(ExportStateStore.Load().ExportNames());
        }
        catch (Exception exception)
        {
            ModHost.Log.Warn(exception, "Export state unavailable. Using registered bridge identities for this refresh.");
        }
        try
        {
            roads = RoadBuilderCompatibility.FindRoads(_prefabSystem);
        }
        catch (Exception exception)
        {
            // Road Builder being unreadable is not fatal here: every other road is still a valid deck.
            ModHost.Log.Warn(exception, "Could not read the Road Builder roads; other decks are unaffected.");
        }

        try
        {
            generated.UnionWith(BridgeAssetCatalog.Load().Select(entry => entry.PrefabName));
            BridgeAssetPack.RefreshExisting(_prefabSystem, EntityManager, generated);
            BridgeStyleCatalog.Rebuild(_prefabSystem, generated);
            DeckCatalog.Rebuild(_prefabSystem, roads);
        }
        catch (Exception exception)
        {
            ModHost.Log.Warn(exception, "Could not read the available bridge styles and decks");
            return;
        }

        RoadSelectionModel.PublishMessage(this, Describe(UiStringCatalog.Current));
        BridgeBuilderUISystem.RequestRefresh();
    }

    /// <summary>
    /// The whole status panel: what will be built, from what, in which style, and what the result will
    /// depend on. This page has no road list, so this text is the only place the player can check the
    /// pairing before pressing export.
    /// </summary>
    private static string Describe(UiStrings text)
    {
        var setting = Mod.Setting;
        var lines = new List<string>();

        var upper = DeckCatalog.Find(setting?.UpperDeckId);
        lines.Add(upper == null
            ? text.StateNoUpperDeck
            : string.Format(text.StateUpperDeck, upper.DisplayName, Metres(upper.Width)));

        var style = BridgeStyleCatalog.Resolve(setting?.BridgeStyleId);
        if (BridgeStyleCatalog.Styles.All(candidate => !candidate.IsInstalled) || style == null)
        {
            lines.Add(text.StateNoStyles);
        }
        else if (!style.IsInstalled)
        {
            lines.Add(string.Format(text.StateStyleNotInstalled, style.DisplayName));
        }
        else
        {
            lines.Add(string.Format(text.StateStyleSource, style.DisplayName, style.Source));
            if (upper != null) lines.Add(DescribeFit(text, style, upper));
        }

        var lower = DeckCatalog.Find(setting?.LowerDeckId);
        if (lower != null)
        {
            lines.Add(string.Format(
                text.StateLowerDeck,
                lower.DisplayName,
                Metres(setting?.DeckSpacing ?? 0f),
                (setting?.LowerDeckOpposite ?? false) ? text.StateDirectionOpposite : text.StateDirectionSame));
            lines.Add(text.StateDoubleDeckExperimental);
        }

        if (upper != null)
        {
            lines.Add(string.Format(
                text.StateExportName,
                BridgeNaming.BaseName(upper, lower, BridgeStyleCatalog.Resolve(setting?.BridgeStyleId))));
        }
        return string.Join("\n", lines.Where(line => line.Length > 0));
    }

    /// <summary>
    /// Which variant of the style will actually be used and how far it has to stretch. Said before the
    /// export rather than after, because this is the number that decides whether the towers will line
    /// up with the deck edges.
    /// </summary>
    private static string DescribeFit(UiStrings text, BridgeStyle style, Deck upper)
    {
        var variant = style.Nearest(upper.Width, upper.IsRoad);
        if (variant == null) return string.Empty;
        return string.Format(
            text.StateStyleFit,
            variant.Name,
            Metres(variant.StructureWidth > 0f ? variant.StructureWidth : variant.Width),
            Metres(upper.Width));
    }

    private static string Metres(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private void HandleRuntimeRequest(BridgeRuntimeRequest request)
    {
        switch (request.Action)
        {
            case BridgeRuntimeAction.Appearance:
                CommitAppearance(request);
                return;
            case BridgeRuntimeAction.Refresh:
#if DEBUG
                _readCaptureRequests = true;
#endif
                Refresh();
                BridgeRuntimeRequests.Complete(string.Empty);
                return;
            case BridgeRuntimeAction.Create:
                CreateRuntimeBridge(request);
                return;
            case BridgeRuntimeAction.Activate:
                ActivateRuntimeBridge(request.PrefabName);
                return;
            case BridgeRuntimeAction.Rename:
                RenameRuntimeBridge(request.PrefabName, request.DisplayName);
                return;
            case BridgeRuntimeAction.Delete:
                if (!BridgeBulkRemoval.Authorizes(request.RemovalBatch,request.PrefabName)) break;
                DeleteRuntimeBridge(request.PrefabName);
                return;
        }
    }

    internal static void WarnCreationIO(ExportReport report)
    {
        if (report.FileWarningShown) return;
        try { RequireCreated(report); }
        catch (System.IO.IOException failure)
        {
            report.FileWarningShown = true;
            if (report.FileError != null) ShowFileWarning(report.FileError);
            else Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("CreationNotCommitted", failure.Message));
            return;
        }
        WarnFileOnly(report);
    }

    // The durable commit, not the presence or severity of diagnostics, decides success.
    internal static void RequireCreated(ExportReport report)
    {
        if (report.ExportedRoads > 0) return;
        if ((report.FileError ?? report.FailureCause) is System.IO.IOException original)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(original).Throw();
        var reason = report.FailureCause is { } cause ? ExportReport.Reason(cause) : report.FailureDetails;
        throw new System.IO.IOException(string.IsNullOrWhiteSpace(reason)
            ? "No bridge was committed." : reason);
    }

    private static void WarnFileOnly(ExportReport report)
    {
        if (report.FileError == null || report.FileWarningShown) return;
        report.FileWarningShown = true;
        ShowFileWarning(report.FileError);
    }

    private static void ShowFileWarning(Exception file)
    {
        Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("CreationFileWarning", file.Message));
    }

    private void Finish(
        ExportReport report, ExportStateStore? state, string operation, bool showMessage = true, bool refreshBindings = true)
    {
        bool creating = operation == "Create runtime bridge";
        void WarnOrError(Exception error, string message)
        {
            if (!creating) { Mod.Log.Error(error, message); return; }
            report.Observe(error);
            report.Defect(message + " " + ExportReport.Reason(error));
        }
        if (creating) report.Stage("save-state");
        try { state?.Save(); }
        catch (Exception exception)
        {
            WarnOrError(exception, $"{operation}: could not save the bridge export state.");
        }
        if (creating) report.EndCreation();
        report.Save(_gameMode.ToString(), operation);

        if (creating)
        {
            if (report.DiagnosticContext.Length != 0 || report.FailureDetails.Length != 0)
            {
                var message = $"{operation}: {report.DiagnosticContext} {report.FailureDetails}";
                if (report.FailureCause is { } cause) Mod.Log.Warn(cause, message);
                else Mod.Log.Warn(message);
            }
            WarnCreationIO(report);
            if (refreshBindings) BridgeBuilderUISystem.RequestRefresh();
            return;
        }

        UiStrings text = UiStringCatalog.Current;
        var summary = string.Format(
            text.OperationSummary,
            report.ExportedRoads,
            report.RemovedRoads,
            report.SkippedRoads,
            report.FailedRoads);
        RoadSelectionModel.PublishOperationResult(summary);

        if (showMessage && report.FailedRoads == 0)
            Mod.ShowMessage(text.Title, summary + "\n" + text.StateReportHint);
        if (refreshBindings) BridgeBuilderUISystem.RequestRefresh();
    }
}
