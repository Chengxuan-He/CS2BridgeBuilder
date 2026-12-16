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
            var style = string.IsNullOrEmpty(request.PrefabName) ? BridgeStyleCatalog.Find(request.StyleId, request.VariantName) : null;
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
                if (existing == null)
                {
                    FailPreview(revision, "PreviewInvalid");
                    return;
                }
                // Borrow the existing prefab graph; do not rebuild its original recipe.
                _previewSession = new BridgePreviewSession(existing);
            }
            else
            {
                var upper = DeckCatalog.Find(request.UpperDeckId);
                var lower = string.IsNullOrEmpty(request.LowerDeckId) ? null : DeckCatalog.Find(request.LowerDeckId);
                var style = BridgeStyleCatalog.Find(request.StyleId, request.VariantName);
                var doubleDeck = !string.IsNullOrEmpty(request.LowerDeckId);
                // DeckCatalog validates network types; both tracks and roads can be
                // primary decks. IsRoad only guides archetype selection in the composer.
                if (upper == null || style == null || !style.IsInstalled ||
                    (doubleDeck && lower == null) || !style.Variants.Any(v => v.IsDoubleDeck == doubleDeck))
                {
                    FailPreview(revision, "PreviewInvalid");
                    return;
                }
                _previewSession = new BridgePreviewSession();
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
            _previewAppearance = BridgeAppearanceProfile.Read(root,
                _previewSession.IsBorrowed ? BridgeAppearanceProfile.Style(root) : request.StyleId);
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

    private void ResizePreviewIfNeeded()
    {
        if (_previewWork != null || _previewRenderer == null || _previewDraws == null || _previewSession == null ||
            BridgePreviewState.Selection == null || _previewRevision != BridgePreviewState.Revision ||
            _previewRenderer.OutputWidth == BridgePreviewState.ViewportWidth) return;
        int revision = _previewRevision;
        var work = new GenerationWork("preview resize/" + revision,
            () => World.IsCreated && revision == BridgePreviewState.Revision && BridgePreviewState.Selection != null);
        _previewWork = work;
        work.Start(() => RenderPreviewAsync(revision));
    }

    private async System.Threading.Tasks.Task RenderPreviewAsync(int revision)
    {
            // Own the renderer before native allocation starts, so ClearPreview
            // also releases a partially initialized scene/camera after an error.
            await GenerationWork.Next("preview renderer initialization");
            var previous = _previewRenderer;
            _previewRenderer = null;
            BridgePreviewCleanup.Dispose(previous);
            var renderer = new BridgePreviewRenderer(BridgePreviewState.ViewportWidth);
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
        if (_previewWork != null || _previewRenderer == null || _previewDraws == null ||
            _previewAppearance == null || _previewRenderer.Rendering ||
            _previewRevision != BridgePreviewState.Revision ||
            _renderedAppearanceRevision == BridgeAppearanceState.Revision) return;
        ApplyPreviewPalette();
        _previewRenderer.RefreshProperties(_previewDraws);
        StartPreviewRender(_previewRevision, _previewRenderer);
    }

    private void StartPreviewRender(int revision, BridgePreviewRenderer renderer)
    {
            if (renderer != _previewRenderer || !CurrentPreview(revision)) return;
            int renderWidth = renderer.OutputWidth;
            int appearance = _renderedAppearanceRevision;
            renderer.Start((image, error) =>
            {
                if (renderer != _previewRenderer || !CurrentPreview(revision) || renderWidth != BridgePreviewState.ViewportWidth ||
                    appearance < _publishedAppearanceRevision) return;
                if (error.Length != 0)
                    FailPreview(revision, error);
                else
                {
                    // A completed frame remains useful while the player drags.
                    // Publish in order, then render the latest coalesced palette;
                    // requiring equality with the pending edit starves the UI.
                    _publishedAppearanceRevision = appearance;
                    BridgePreviewState.Publish(revision, image, "PreviewReady");
                }
            });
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
