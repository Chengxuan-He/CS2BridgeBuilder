using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;







using CS2Mods.Shared.Infrastructure;




using Game.Prefabs;

using System;



using System.Linq;



namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private GenerationWork? _previewWork;
    private BridgeAppearanceProfile? _previewAppearance;
    private int _renderedAppearanceRevision = -1;
    private int _publishedAppearanceRevision = -1;

    private bool YieldPreviewToCreation()
    {
        if ((_previewWork is not { IsComplete: false } && !_materialPreviewRevision.HasValue)
            || !CurrentPreview(_previewRevision) || !BridgeRuntimeRequests.HasQueuedCreation) return false;

        // Unwind only the private preview. Outstanding GPU callbacks retain their
        // own leases. Keep the selection and draft so an open panel can resume
        // after the normal FIFO queue and native publication have finished.
        ClearPreview();
        _previewRevision = -1;
        return true;
    }

    private bool _clearingPreview;

    private bool CurrentPreview(int revision) => !_previewReleasePending && !_clearingPreview
        && revision == BridgePreviewState.Revision && BridgePreviewState.Selection != null;

    private void PreviewFailure(int revision, Exception error, string message)
    {
        BridgePreviewCleanup.Warn(error, $"{message} request={revision}");
        if (!CurrentPreview(revision)) return;
        try
        {
            if (ExportReport.FileFailure(error) is { } file) ShowFileWarning(file);
        }
        catch (Exception notification) { BridgePreviewCleanup.Warn(notification, "Preview file warning failed."); }
        FailPreview(revision, "PreviewFailed");
    }

    private bool UpdatePreviewWork()
    {
        var work = _previewWork;
        if (work == null) return false;
        if (!CurrentPreview(_previewRevision))
        {
            ClearPreview();
            return true;
        }
        try { work.Tick(); }
        catch (OperationCanceledException) { ClearPreview(); return true; }
        catch (Exception error)
        {
            PreviewFailure(_previewRevision, error, "Bridge preview continuation failed.");
            ClearPreview();
            return true;
        }
        if (work.IsComplete)
        {
            _previewWork = null;
            try { work.Completion?.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { _previewReleasePending = true; }
            catch (Exception exception)
            {
                PreviewFailure(_previewRevision, exception, "Bridge preview continuation failed.");
            }
            if (!CurrentPreview(_previewRevision)) ClearPreview();
        }
        // Do not admit another request into the same update as an old continuation.
        return true;
    }

    private void ClearPreview()
    {
        if (_clearingPreview) return;
        _clearingPreview = true;
        BridgePreviewState.Retire(_previewRevision);
        _previewReleasePending = true;
        try
        {
            if (_materialPreviewRevision.HasValue)
                BridgePreviewCleanup.Run(CancelMaterialPreparation, "Could not cancel preview material preparation.");
            var work = _previewWork;
            if (work != null)
            {
                if (!work.IsComplete) BridgePreviewCleanup.Run(work.Cancel, "Could not cancel preview generation.");
                // A suspended request still owns its graph. A later update must
                // finish unwinding it before releasing or starting a replacement.
                if (!work.IsComplete) return;
                _previewWork = null;
                try { work.Completion?.GetAwaiter().GetResult(); }
                catch (OperationCanceledException) { }
                catch (Exception exception) { BridgePreviewCleanup.Warn(exception, "Cancelled preview cleanup failed."); }
            }
            var renderer = _previewRenderer;
            var draws = _previewDraws;
            var session = _previewSession;
            _previewRenderer = null;
            _previewDraws = null;
            _previewSession = null;
            _previewAppearance = null;
            _publishedAppearanceRevision = -1;
            _mainSize = default;
            _nextPreviewFrame = 0;
            _previewReleasePending = false;
            BridgePreviewCleanup.Dispose(renderer);
            BridgePreviewCleanup.Dispose(draws);
            BridgePreviewCleanup.Dispose(session);
        }
        finally { _clearingPreview = false; }
    }

    private void BuildPreview(BridgeRuntimeRequest request, int revision)
    {
        try
        {
            var style = string.IsNullOrEmpty(request.PrefabName) ? BridgeStyleCatalog.Find(request.StyleId) : null;
            // Saved previews borrow their owner graph and do not require the original source.
            // New previews must reject an unavailable provider before any dependent file IO,
            // including when the material-preparation continuation resumes a stale request.
            if (string.IsNullOrEmpty(request.PrefabName) && (style == null || !style.IsInstalled))
            {
                FailPreview(revision, "PreviewInvalid");
                return;
            }
            if (style != null && BridgeStyleDefinitions.IsMovable(style.Id) && BridgePreparedMaterials.RequestFiles == null)
            {
                PrepareMaterialFiles(request.StyleId, () => BuildPreview(request, revision), exception =>
                {
                    PreviewFailure(revision, exception, "Bridge preview material preparation failed.");
                }, revision);
                return;
            }
            var work = new GenerationWork("preview/" + revision,
                () => World.IsCreated && revision == BridgePreviewState.Revision && BridgePreviewState.Selection != null);
            _previewWork = work;
            work.Start(() => BuildPreviewAsync(request, revision));
        }
        catch (Exception exception)
        {
            PreviewFailure(revision, exception, "Bridge preview setup failed.");
        }
    }

    private async System.Threading.Tasks.Task BuildPreviewAsync(BridgeRuntimeRequest request, int revision)
    {
        // The material preparation callback releases its own reference as soon as it returns.
        using var files = BridgePreparedMaterials.RequestFiles?.Retain();
        try
        {
            await GenerationWork.Next("preview setup");
            if (!string.IsNullOrEmpty(request.PrefabName))
            {
                var assetInfo = BridgeAssetCatalog.Find(request.PrefabName);
                var existing = assetInfo == null ? null : PrefabCatalog.GetAll(_prefabSystem)
                    .OfType<NetGeometryPrefab>()
                    .FirstOrDefault(prefab => string.Equals(prefab.name, request.PrefabName, StringComparison.Ordinal));
                if (assetInfo == null || existing == null)
                {
                    FailPreview(revision, "PreviewInvalid");
                    return;
                }
                // Borrow the existing prefab graph; do not rebuild its original recipe.
                _previewSession = new BridgePreviewSession(existing, assetInfo.StyleId);
            }
            else
            {
                var upper = DeckCatalog.Find(request.UpperDeckId);
                var lower = string.IsNullOrEmpty(request.LowerDeckId) ? null : DeckCatalog.Find(request.LowerDeckId);
                var style = BridgeStyleCatalog.Find(request.StyleId);
                var doubleDeck = !string.IsNullOrEmpty(request.LowerDeckId);
                // DeckCatalog validates network types; both tracks and roads can be
                // primary decks. IsRoad only guides archetype selection in the composer.
                if (upper == null || style == null || !style.IsInstalled ||
                    (doubleDeck && lower == null) || !style.Variants.Any(v => v.IsDoubleDeck == doubleDeck))
                {
                    FailPreview(revision, "PreviewInvalid");
                    return;
                }
                _previewSession = new BridgePreviewSession(style.Id);
                var options = new BridgeOptions
                {
                    DoubleDeck = doubleDeck, LowerDeckId = lower?.Id, LowerDeckOpposite = request.LowerDeckOpposite
                };
                var report = new ExportReport(logIssues: false);
                using var diagnostics = new BridgeCreationDiagnostics(ExportReport.FileFailure);
                if (!await BuildBridgeCoreAsync(upper, lower, style, _previewSession.Name, options, false,
                        report, _previewSession))
                {
                    if (diagnostics.FileError is { } file) report.Observe(file);
                    if (CurrentPreview(revision))
                    {
                        var context = $"Preview build failed for {request.StyleId}, request={revision}.";
                        if ((report.FileError ?? report.FailureCause) is { } error)
                            Mod.Log.Warn(error, $"{context} {report.FailureDetails}");
                        else Mod.Log.Warn($"{context} {report.FailureDetails}");
                        WarnFileOnly(report);
                    }
                    FailPreview(revision, "PreviewBuildFailed");
                    _previewReleasePending = true;
                    return;
                }
            }
            await GenerationWork.Next("preview scene expansion");
            var root = _previewSession.Root!;
            _previewAppearance = BridgeAppearanceProfile.Read(root, _previewSession.StyleId);
            // Selection publishes the draft before generation. Do not overwrite
            // edits made while this request was building its geometry.
            if (_previewAppearance != null && BridgeAppearanceState.Channels == 0)
                BridgeAppearanceState.Initialize(BridgePreviewState.Key, revision,
                    _previewSession.IsBorrowed ? root.name : string.Empty,
                    _previewAppearance.Channels, _previewAppearance.Principal,
                    BridgeAssetPalette.Read(root, _previewAppearance.Principal));
            _previewDraws = new BridgePreviewDrawList(_previewSession, _previewAppearance);
            if (!await BridgePreviewScene.BuildAsync(_previewSession, _previewDraws))
            {
                if (CurrentPreview(revision))
                    Mod.Log.Warn($"Preview assembly produced no scene for {request.StyleId}, request={revision}.");
                FailPreview(revision, "PreviewAssemblyFailed");
                _previewReleasePending = true;
                return;
            }
            await RenderPreviewAsync(revision);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception)
        {
            PreviewFailure(revision, exception, "Bridge preview failed.");
            _previewReleasePending = true;
        }
    }

    private (int Width, int Height) _mainSize;
    private int _cameraRevision;
    private string _cameraVisit = string.Empty;

    private double _nextPreviewFrame;
    private int _previewLimit;
    private (int Scale, string Smaa) _mainQuality;

    private void UpdatePreviewView()
    {
        var renderer = _previewRenderer;
        if (_previewWork != null || renderer == null || renderer.Rendering || !CurrentPreview(_previewRevision)) return;
        if (BridgePreviewState.AwaitingDetailSize) return;
        var size = BridgePreviewState.Viewport;
        string visit = BridgePreviewState.DetailToken;
        bool detail = visit.Length != 0;
        bool resized = renderer.OutputSize != size || renderer.Quality != BridgePreviewRenderer.CurrentQuality;
        bool switched = visit != _cameraVisit;
        bool moved = (detail && renderer.FovChanged) || _cameraRevision != BridgePreviewNavigation.Revision || BridgePreviewNavigation.CameraLocked;
        if (!resized && !switched && !moved) return;
        int limit = Math.Min(120, Mod.Setting?.PreviewFps ?? 0);
        double now = UnityEngine.Time.realtimeSinceStartupAsDouble;
        // Do not consume the revision until admitted: the last pose must be drawn
        // even when input stops between two allowed frames.
        if (detail && limit > 0)
        {
            if (switched || resized || _previewLimit != limit) _nextPreviewFrame = now;
            if (now < _nextPreviewFrame) return;
            // Carry frame-boundary rounding forward, without bursting after idle.
            double interval = 1.0 / limit;
            _nextPreviewFrame = now - _nextPreviewFrame >= interval ? now + interval : _nextPreviewFrame + interval;
        }
        _previewLimit = limit;
        if (resized) renderer.Resize(size);
        renderer.SetView();
        _cameraVisit = visit;
        _cameraRevision = BridgePreviewNavigation.Revision;
        // Every visit owns a fresh first capture, even at equal viewport sizes.
        // Exit restores the retained isometric frame without a redundant capture.
        bool mainStale = _mainSize != size || _mainQuality != renderer.Quality || _publishedAppearanceRevision != _renderedAppearanceRevision;
        if (BridgePreviewState.InDetail || mainStale)
            StartPreviewRender(_previewRevision, renderer, detail);
    }

    private async System.Threading.Tasks.Task RenderPreviewAsync(int revision)
    {
            // Own the renderer before native allocation starts, so ClearPreview
            // also releases a partially initialized scene/camera after an error.
            await GenerationWork.Next("preview renderer initialization");
            var previous = _previewRenderer;
            _previewRenderer = null;
            BridgePreviewCleanup.Dispose(previous);
            var renderer = new BridgePreviewRenderer(BridgePreviewState.Viewport);
            _previewRenderer = renderer;
            ApplyPreviewPalette();
            await renderer.InitializeAsync(_previewSession!.Name, _previewDraws!);
            await GenerationWork.Next("preview renderer start");
            StartPreviewRender(revision, renderer);
    }

    private void ApplyPreviewPalette()
    {
        if (_previewAppearance != null && BridgeAppearanceState.Palette is { } palette)
            _previewDraws!.ApplyPalette(palette, _previewAppearance.Renders);
        _renderedAppearanceRevision = BridgeAppearanceState.Revision;
    }

    private void RecolorPreviewIfNeeded()
    {
        if (!CurrentPreview(_previewRevision) || BridgePreviewState.AwaitingDetailSize || _previewWork != null || _previewRenderer == null || _previewDraws == null ||
            _previewAppearance == null || _previewRenderer.Rendering ||
            _previewRevision != BridgePreviewState.Revision ||
            _renderedAppearanceRevision == BridgeAppearanceState.Revision) return;
        ApplyPreviewPalette();
        _previewRenderer.RefreshProperties(_previewDraws);
        _previewRenderer.SetView();
        StartPreviewRender(_previewRevision, _previewRenderer);
    }

    private void StartPreviewRender(int revision, BridgePreviewRenderer renderer, bool motion = false)
    {
            if (renderer != _previewRenderer || !CurrentPreview(revision)) return;
            string visit = BridgePreviewState.DetailToken;
            _cameraVisit = visit;
            int pose = BridgePreviewNavigation.Revision;
            _cameraRevision = pose;
            var renderSize = renderer.OutputSize;
            int appearance = _renderedAppearanceRevision;
            renderer.Start((image, error) =>
            {
                if (renderer != _previewRenderer || !CurrentPreview(revision) || visit != BridgePreviewState.DetailToken ||
                    renderSize != BridgePreviewState.Viewport ||
                    appearance < _publishedAppearanceRevision) return;
                if (visit.Length != 0)
                {
                    if (error.Length != 0) BridgePreviewState.Exit(visit);
                    else
                    {
                        BridgePreviewState.PublishDetail(visit, image);
                        // The live texture URL can remain unchanged across the entire zoom.
                        if (image.Length != 0) BridgePreviewNavigation.Published(visit, pose);
                    }
                    return;
                }
                if (error.Length != 0)
                    FailPreview(revision, error);
                else
                {
                    // A completed frame remains useful while the player drags.
                    // Publish in order, then render the latest coalesced palette;
                    // requiring equality with the pending edit starves the UI.
                    _mainSize = renderSize;
                    _mainQuality = renderer.Quality;
                    _publishedAppearanceRevision = appearance;
                    BridgePreviewState.Publish(revision, image, "PreviewReady");
                }
            }, motion);
    }

    private void FailPreview(int revision, string stage)
    {
        // A cancelled/superseded selection is not a model generation failure.
        // Publish each failed request once. The failing stage records its cause.
        if (!CurrentPreview(revision) || _previewFailedRevision == revision) return;
        _previewFailedRevision = revision;
        // Never destroy a camera inside its rendering callback. Release the
        // isolated preview on the next update; no city/saved assets are touched.
        _previewReleasePending = true;
        try { BridgePreviewState.Publish(revision, string.Empty, stage); }
        catch (Exception error) { BridgePreviewCleanup.Warn(error, "Preview status publication failed."); }
    }

}
