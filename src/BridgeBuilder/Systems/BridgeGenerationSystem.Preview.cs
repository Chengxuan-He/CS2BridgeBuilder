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

    private bool UpdatePreviewWork()
    {
        var work = _previewWork;
        if (work == null) return false;
        if (_previewRevision != BridgePreviewState.Revision || BridgePreviewState.Selection == null)
            work.Cancel();
        else work.Tick();
        if (work.IsComplete)
        {
            _previewWork = null;
            try { work.Completion?.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { _previewReleasePending = true; }
            catch (Exception exception)
            {
                Mod.Log.Error(exception, "Bridge preview continuation failed.");
                FailPreview(_previewRevision, "PreviewFailed");
            }
            work.Report();
            if (_previewReleasePending) ClearPreview();
        }
        // Do not admit another request into the same update as an old continuation.
        return true;
    }

    private void ClearPreview()
    {
        if (_materialPreviewRevision.HasValue) CancelMaterialPreparation();
        var work = _previewWork;
        if (work != null)
        {
            work.Cancel();
            if (!work.IsComplete) { _previewReleasePending = true; return; }
            _previewWork = null;
            try { work.Completion?.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { }
            catch (Exception exception) { Mod.Log.Error(exception, "Cancelled preview cleanup failed."); }
            work.Report();
        }
        _previewReleasePending = false;
        _previewRenderer?.Dispose();
        _previewRenderer = null;
        _previewDraws?.Dispose();
        _previewDraws = null;
        _previewSession?.Dispose();
        _previewSession = null;
        _previewAppearance = null;
        _publishedAppearanceRevision = -1;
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
                    Mod.Log.Error(exception, "Bridge preview material preparation failed.");
                    FailPreview(revision, "PreviewFailed");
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
            Mod.Log.Error(exception, "Bridge preview setup failed.");
            FailPreview(revision, "PreviewFailed");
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
                _previewSession = new BridgePreviewSession();
                var options = new BridgeOptions
                {
                    DoubleDeck = doubleDeck, LowerDeckId = lower?.Id, LowerDeckOpposite = request.LowerDeckOpposite
                };
                if (!await BuildBridgeCoreAsync(upper, lower, style, _previewSession.Name, options, false,
                        new ExportReport(), _previewSession))
                {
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
                FailPreview(revision, "PreviewAssemblyFailed");
                _previewReleasePending = true;
                return;
            }
            await RenderPreviewAsync(revision);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception)
        {
            Mod.Log.Error(exception, "Bridge preview failed.");
            FailPreview(revision, "PreviewFailed");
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
            _previewRenderer?.Dispose();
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
            if (renderer != _previewRenderer || revision != BridgePreviewState.Revision ||
                BridgePreviewState.Selection == null) return;
            int renderWidth = renderer.OutputWidth;
            int appearance = _renderedAppearanceRevision;
            renderer.Start((image, error) =>
            {
                if (renderer != _previewRenderer || revision != BridgePreviewState.Revision || BridgePreviewState.Selection == null || renderWidth != BridgePreviewState.ViewportWidth ||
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
        // Publish each failed request once; the panel publisher records ERROR.
        if (revision != BridgePreviewState.Revision || BridgePreviewState.Selection == null ||
            _previewFailedRevision == revision) return;
        _previewFailedRevision = revision;
        // Never destroy a camera inside its rendering callback. Release the
        // isolated preview on the next update; no city/saved assets are touched.
        _previewReleasePending = true;
        BridgePreviewState.Publish(revision, string.Empty, stage);
    }

}
