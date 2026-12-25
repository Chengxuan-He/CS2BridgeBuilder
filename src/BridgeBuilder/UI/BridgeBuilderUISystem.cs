using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using BridgeBuilder.Settings;
using Colossal.UI.Binding;

using CS2Mods.Shared.Infrastructure;
using Game;
using Game.Input;
using Game.Prefabs;
using Game.SceneFlow;
using Game.UI;
using Game.UI.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using UnityEngine.Scripting;

namespace BridgeBuilder.UI;

public partial class BridgeBuilderUISystem : UISystemBase
{
    private const string Group = "BridgeBuilder";
    private ProxyAction? _toggleAction;
    private PrefabSystem _prefabSystem = null!;
    private ValueBinding<string> _title = null!;
    private ValueBinding<string> _panelVisit = null!;
    private ValueBinding<bool> _panelOpen = null!;
    private ValueBinding<BridgeDeckUiItem[]> _decks = null!;
    private ValueBinding<BridgeStyleUiItem[]> _styles = null!;
    private ValueBinding<BridgeAssetInfoUiItem[]> _bridges = null!;
    private ValueBinding<IReadOnlyDictionary<string, string>> _renameFailure = null!;
    private int _renameFailureRevision;
    private ValueBinding<string> _status = null!;
    private ValueBinding<IReadOnlyDictionary<string, string>> _texts = null!;
    private string? _seenLocaleId;
    private int _seenRevision = -1;
    private int _seenCatalogRevision = -1;
    private long _seenRemovalBatch;
    private int _seenPreviewRevision = -1;
    private float _nextSourceCheck;
    private ValueBinding<string> _previewReady = null!;
    private ValueBinding<string> _previewModel = null!;
    private ValueBinding<UnityEngine.Quaternion> _previewRotation = null!;
    private ValueBinding<string> _previewCameraState = null!;
    private ValueBinding<string> _detailToken = null!;
    private ValueBinding<string> _detailImage = null!;
    private ValueBinding<string> _previewImage = null!;
    private ValueBinding<string> _previewStatus = null!;
    private ValueBinding<string> _previewKey = null!;
    private ValueBinding<bool> _previewLoading = null!;
    private ValueBinding<bool> _catalogLoading = null!;
    private ValueBinding<string> _appearance = null!;
    private int _seenAppearanceRevision = -1;

    // The runtime builder owns loaded-save prefabs and resolves icons from a settled gameplay
    // PrefabSystem. UISystemBase applies this mask during OnGamePreload, so the editor never runs
    // RefreshBindings while its prefab database is still being constructed.
    public override GameMode gameMode => GameMode.Game;

    [Preserve]
    protected override void OnCreate()
    {
        base.OnCreate();
        _prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
        _toggleAction = Mod.Setting?.GetAction(nameof(BridgeSetting.TogglePanel));

        _title = AddValue("Title", BridgeBuilder.Settings.UiStringCatalog.Current.Title, new BridgeStringWriter());
        _panelVisit = AddValue("PanelVisit", string.Empty, new BridgeStringWriter());
        _panelOpen = AddValue("PanelOpen", false, new BridgeBoolWriter());
        _decks = AddValue("Decks", Array.Empty<BridgeDeckUiItem>(), new BridgeWritableArrayWriter<BridgeDeckUiItem>());
        _styles = AddValue("Styles", Array.Empty<BridgeStyleUiItem>(), new BridgeWritableArrayWriter<BridgeStyleUiItem>());
        _bridges = AddValue("Bridges", Array.Empty<BridgeAssetInfoUiItem>(), new BridgeWritableArrayWriter<BridgeAssetInfoUiItem>());
        _renameFailure = AddValue<IReadOnlyDictionary<string, string>>("RenameFailure",
            new Dictionary<string, string>(), new BridgeTextWriter());
        _status = AddValue("Status", string.Empty, new BridgeStringWriter());
        _texts = AddValue("Texts", RuntimeUiText.ForLocale(UiStringCatalog.Current.LocaleId), new BridgeTextWriter());
        _previewReady = AddValue("PreviewReadyToken", string.Empty, new BridgeStringWriter());
        _previewModel = AddValue("PreviewModel", string.Empty, new BridgeStringWriter());
        AddBinding(new TriggerBinding<string, string>(Group, "PreviewHover", BridgePreviewNavigation.HoverPatch,
            new BridgeStringReader(), new BridgeStringReader()));
        _previewRotation = AddValue("PreviewRotation", BridgePreviewCamera.ViewRotation, new BridgeRotationWriter());
        _previewCameraState = AddValue("PreviewCameraState", "parallel", new BridgeStringWriter());
        _detailToken = AddValue("PreviewDetailToken", string.Empty, new BridgeStringWriter());
        _detailImage = AddValue("PreviewDetailImage", string.Empty, new BridgeStringWriter());
        AddBinding(new TriggerBinding<string, string>(Group, "EnterPreview", EnterPreview,
            new BridgeStringReader(), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string, string>(Group, "PreviewViewport",
            (token, size) => { if (_panelOpen.value) BridgePreviewState.SetViewport(token, size, UnityEngine.SystemInfo.maxTextureSize); },
            new BridgeStringReader(), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string, string>(Group, "PreviewCamera", BridgePreviewNavigation.Control,
            new BridgeStringReader(), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "PreviewPointerEnter",
            token => BridgePreviewState.SetCameraInput(token, true), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "PreviewPointerLeave",
            token => BridgePreviewState.SetCameraInput(token, false), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "ExitPreview", BridgePreviewState.Exit, new BridgeStringReader()));
        _previewImage = AddValue("PreviewImage", string.Empty, new BridgeStringWriter());
        _previewStatus = AddValue("PreviewStatus", string.Empty, new BridgeStringWriter());
        _previewKey = AddValue("PreviewKey", string.Empty, new BridgeStringWriter());
        _previewLoading = AddValue("PreviewLoading", false, new BridgeBoolWriter());
        _catalogLoading = AddValue("CatalogLoading", true, new BridgeBoolWriter());
        _appearance = AddValue("Appearance", BridgeAppearanceState.Json, new BridgeStringWriter());
        AddBinding(new TriggerBinding<string>(Group, "EditAppearance",
            json => EditAppearance(() => BridgeAppearanceState.Apply(json)), new BridgeStringReader()));
        BindAppearancePresets();
        AddBinding(new TriggerBinding<BridgeRuntimeRequest>(Group, "PreviewBridge", PreviewBridge,
            new BridgeRecipeReader()));
        AddBinding(new TriggerBinding<string>(Group, "PreviewExistingBridge", PreviewExistingBridge,
            new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "ClearPreview", visit =>
        {
            if (_panelOpen.value && visit == _panelVisit.value) BridgePreviewState.Clear();
        }, new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "PanelHidden", visit =>
        {
            if (_panelOpen.value || visit != _panelVisit.value || visit.Length == 0) return;
            _panelVisit.Update(string.Empty);
            BridgePreviewState.Clear();
        }, new BridgeStringReader()));
        AddBinding(new TriggerBinding<string, string>(Group, "PreviewImageFailed", BridgePreviewState.ImageFailed,
            new BridgeStringReader(), new BridgeStringReader()));

        AddBinding(new TriggerBinding(Group, "TogglePanel", TogglePanel));
        AddBinding(new TriggerBinding(Group, "OpenRoadBuilder", OpenRoadBuilder));
        AddBinding(new TriggerBinding<BridgeRuntimeRequest>(Group, "CreateBridge",
            request => QueueCreate(request, false), new BridgeRecipeReader()));
        AddBinding(new TriggerBinding<BridgeRuntimeRequest>(Group, "CreateAndBuildBridge",
            request => QueueCreate(request, true), new BridgeRecipeReader()));
        AddBinding(new TriggerBinding<string>(Group, "ActivateBridge", QueueActivate, new BridgeStringReader()));
        AddBinding(new TriggerBinding<string, string>(
            Group, "RenameBridge", QueueRename, new BridgeStringReader(), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "DeleteBridge", ConfirmDelete, new BridgeStringReader()));

        AddBinding(new TriggerBinding<string>(Group, "DeleteSelectedBridges", ConfirmSelection, new BridgeStringReader()));
        BindExport();
        BindUpdateNotice();

        // OnGamePreload enables the system only when the GameMode.Game mask above matches. Keeping
        // it disabled until that callback also closes the short startup window before a mode exists.
        Enabled = false;
    }

    [Preserve]
    protected override void OnUpdate()
    {
        if (_updateNoticePending) ShowUpdateNoticeWhenReady();
        PollExport();
        var batch = BridgeBulkRemoval.ActiveBatch;
        var batchChanged = batch != _seenRemovalBatch;
        if (batchChanged && batch != 0)
        {
            // Prepare has accepted every UUID before the next UI tick. Suppress
            // the rows immediately, even while a catalogue refresh is pending.
            HideRemovedRows(new HashSet<string>(BridgeBulkRemoval.Targets, StringComparer.Ordinal));
        }
        if (BridgePreviewState.InDetail)
        {
            var rotation = BridgePreviewNavigation.ViewRotation;
            if (!_previewRotation.value.Equals(rotation)) _previewRotation.Update(rotation);
        }
        var model = BridgePreviewResolve.ModelUrl;
        if (_previewModel.value != model) _previewModel.Update(model);
        string cameraState = BridgePreviewNavigation.CameraState;
        if (_previewCameraState.value != cameraState) _previewCameraState.Update(cameraState);
        if (_panelOpen.value) RefreshAppearancePresets();
        else if (_presetReadFailure.HasValue) _presetReadFailure = null;
        if (_seenAppearanceRevision != BridgeAppearanceState.Revision)
        {
            _seenAppearanceRevision = BridgeAppearanceState.Revision;
            _appearance.Update(BridgeAppearanceState.Json);
        }
        if (_panelOpen.value && UnityEngine.Time.realtimeSinceStartup >= _nextSourceCheck)
        {
            _nextSourceCheck = UnityEngine.Time.realtimeSinceStartup + 1f;
            // Only prune the small source list; do not rerun prefab/material/startup audits.
            if (DeckCatalog.PruneDeletedSources())
            {
                BridgePreviewState.ClearMissingSource(id => DeckCatalog.Find(id) != null);
                RequestRefresh();
            }
        }
        if (_toggleAction != null)
        {
            _toggleAction.shouldBeEnabled = true;
            if (_toggleAction.WasPerformedThisFrame()) TogglePanel();
        }
        var localeId = GameManager.instance?.localizationManager?.activeLocaleId ?? "en-US";
        var localeChanged = !string.Equals(_seenLocaleId, localeId, StringComparison.Ordinal);
        if (localeChanged)
        {
            _seenLocaleId = localeId;
            _texts.Update(RuntimeUiText.ForLocale(localeId));
        }
        // Translate existing results without recreating their temporary geometry.
        if (localeChanged || _seenPreviewRevision != BridgePreviewState.ResultRevision)
        {
            _seenPreviewRevision = BridgePreviewState.ResultRevision;
            // Patch once while the main preview is becoming ready, outside the click path.
            if (BridgePreviewState.ReadyToken.Length != 0 && _previewReady.value != BridgePreviewState.ReadyToken)
            {
                try { BridgePreviewNavigation.Install(); }
                catch (Exception error) { BridgePreviewCleanup.Warn(error, "Preview input warmup failed."); }
            }
            _previewReady.Update(BridgePreviewState.ReadyToken);
            _detailImage.Update(BridgePreviewState.DetailImage);
            _detailToken.Update(BridgePreviewState.DetailToken);
            _previewImage.Update(BridgePreviewState.Image);
            _previewStatus.Update(BridgePreviewState.Status);
            _previewKey.Update(BridgePreviewState.Key);
            _previewLoading.Update(BridgePreviewState.Loading);
        }
        var revision = BridgeRuntimeRequests.Revision;
        if (localeChanged || batchChanged || _seenRevision != revision)
        {
            var catalogRevision = BridgeRuntimeRequests.CatalogRevision;
            bool refresh = batch == 0 || localeChanged || _seenCatalogRevision != catalogRevision ||
                _catalogLoading.value != BridgeRuntimeRequests.CatalogLoading;
            _seenRevision = revision;
            _seenRemovalBatch = batch;
            _seenCatalogRevision = catalogRevision;
            if (refresh) RefreshBindings();
            else _status.Update(BridgeRuntimeRequests.Status);
        }
        base.OnUpdate();
    }

    private void HideRemovedRows(HashSet<string> hidden)
    {
        var current = _bridges.value;
        var kept = current.Where(row => !hidden.Contains(row.PrefabName)).ToArray();
        if (kept.Length != current.Length) _bridges.Update(kept);
        if (BridgePreviewState.Selection?.PrefabName is { } owner && hidden.Contains(owner))
            BridgePreviewState.ClearExisting(owner);
    }

    internal static string[] SyncVerifiedRemoval(string[] targets)
    {
        var ui=World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<BridgeBuilderUISystem>();
        if(ui==null || ui._bridges==null) return Array.Empty<string>();
        var ids=new HashSet<string>(targets,StringComparer.Ordinal);
        ui.HideRemovedRows(new HashSet<string>(ids.Where(owner =>
            BridgeDeferredRemoval.Verified.Contains(owner) && BridgeDeferredRemoval.Excluded(owner)), StringComparer.Ordinal));
        return ui._bridges.value.Where(row=>ids.Contains(row.PrefabName)).Select(row=>row.PrefabName).ToArray();
    }

    internal static void RequestRefresh() => BridgeRuntimeRequests.Touch(catalogChanged: true);

    protected override void OnStopRunning()
    {
        BridgePreviewState.Exit(BridgePreviewState.DetailToken);
        if (_toggleAction != null) _toggleAction.shouldBeEnabled = false;
        base.OnStopRunning();
    }

    internal void CloseForBuild()
    {
        // Called only after the native tool accepted the formal prefab. Never toggle:
        // an asynchronous publication may finish after the player already closed the panel.
        if (!_panelOpen.value) return;
        _panelOpen.Update(false);
        BridgePreviewState.Exit(BridgePreviewState.DetailToken);
        // Keep the main texture alive until the native transition unmounts.
    }

    private ValueBinding<T> AddValue<T>(string key, T initial, IWriter<T> writer)
    {
        var binding = new ValueBinding<T>(Group, key, initial, writer, null);
        AddBinding(binding);
        return binding;
    }

    private void OpenRoadBuilder()
    {
        if (!_panelOpen.value) return;
        if (!RoadBuilderCompatibility.IsAvailable)
        {
            Mod.ShowMessage(_title.value, RuntimeUiText.Get("RoadBuilderRequired"));
            return;
        }
        if (RoadBuilderCompatibility.TryOpen(World)) CloseForBuild();
        else Mod.ShowMessage(_title.value, RuntimeUiText.Get("RoadBuilderOpenFailed"));
    }

    private void EnterPreview(string key, string request)
    {
        int split = request.IndexOf('|');
        string token = split < 0 ? request : request.Substring(0, split);
        if (BridgePreviewState.InDetail || !_panelOpen.value || token.Length == 0 || token != BridgePreviewState.ReadyToken || key != BridgePreviewState.Key) return;
        try
        {
            BridgePreviewNavigation.Install();
            BridgePreviewState.Enter(key, token);
            if (split >= 0 && BridgePreviewState.InDetail)
                BridgePreviewState.SetViewport(BridgePreviewState.DetailToken, request.Substring(split + 1),
                    UnityEngine.SystemInfo.maxTextureSize);
        }
        catch (Exception error) { BridgePreviewCleanup.Warn(error, "Preview camera input failed."); }
    }

    private void TogglePanel()
    {
        if (_panelOpen.value)
        {
            CloseForBuild();
            return;
        }
        _catalogLoading.Update(true);
        _panelVisit.Update(System.Guid.NewGuid().ToString("N"));
        _panelOpen.Update(true);
        BridgeRuntimeRequests.Enqueue(
            new BridgeRuntimeRequest { Action = BridgeRuntimeAction.Refresh },
            "Scanning");
    }

    private void PreviewBridge(BridgeRuntimeRequest request)
    {
        if (!_panelOpen.value) return;
        BridgePreviewState.Select(request.UpperDeckId, request.LowerDeckId, request.StyleId,
            request.LowerDeckOpposite);
        SelectAppearance(request);
    }

    private void PreviewExistingBridge(string prefabName)
    {
        if (!_panelOpen.value || BridgeAssetCatalog.CreatingOrRetiring(prefabName)) return;
        BridgePreviewState.SelectExisting(prefabName ?? string.Empty);
        SelectAppearance(new BridgeRuntimeRequest { PrefabName = prefabName ?? string.Empty });
    }

    private static void QueueCreate(BridgeRuntimeRequest request, bool buildAfterCreate)
    {
        request.Action = BridgeRuntimeAction.Create;
        request.BuildAfterCreate = buildAfterCreate;
        BridgeRuntimeRequests.Enqueue(request, "Creating");
    }

    private static void QueueActivate(string prefabName)
    {
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest
        {
            Action = BridgeRuntimeAction.Activate,
            PrefabName = prefabName ?? string.Empty,
        }, "Activating");
    }

    private static void QueueRename(string prefabName, string displayName)
    {
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest
        {
            Action = BridgeRuntimeAction.Rename,
            PrefabName = prefabName ?? string.Empty,
            DisplayName = displayName ?? string.Empty,
        }, "Renaming");
    }

    internal void ReportRenameFailure(string owner, string attempted)
    {
        var saved = BridgeAssetCatalog.Find(owner)?.DisplayName
            ?? _bridges.value.FirstOrDefault(bridge => bridge.PrefabName == owner)?.DisplayName;
        _renameFailure.Update(new Dictionary<string, string>
        {
            ["revision"] = (++_renameFailureRevision).ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["owner"] = owner,
            ["attempted"] = attempted,
            ["saved"] = saved ?? string.Empty,
        });
        Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("RenameFailed"));
    }

    private static BridgeAssetInfo[] Selection(string value, bool forExport = false)
    {
        var ids = value.Split('\n').Distinct(StringComparer.Ordinal).ToArray();
        if (ids.Length == 0 || ids.Any(id => !BridgeAssetInfo.IsPrefabName(id)))
            throw new InvalidOperationException("Invalid bridge selection.");
        var selection = new BridgeAssetInfo[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            var id = ids[i];
            try
            {
                selection[i] = BridgeAssetCatalog.Find(id) is { } bridge && bridge.PrefabName == id
                    && !BridgeAssetCatalog.CreatingOrRetiring(id) && !BridgeBulkRemoval.IncludesMapOwner(id)
                    ? bridge : throw new InvalidOperationException("Bridge selection changed.");
            }
            catch (Exception error) when (forExport)
            {
                BridgeZipExport.Describe(error, "select", ids.Length, id);
                throw;
            }
        }
        return selection;
    }

    private static bool SameSelection(BridgeAssetInfo[] snapshot) => SameSelection(snapshot, out _);

    private static bool SameSelection(BridgeAssetInfo[] snapshot, out string? changedOwner)
    {
        foreach (var bridge in snapshot)
        {
            changedOwner = bridge.PrefabName;
            if (BridgeAssetCatalog.Find(changedOwner) is not { } current ||
                current.PrefabName != changedOwner || current.CreatedUtc != bridge.CreatedUtc ||
                current.DisplayName != bridge.DisplayName || BridgeAssetCatalog.CreatingOrRetiring(changedOwner) ||
                BridgeBulkRemoval.IncludesMapOwner(changedOwner)) return false;
        }
        changedOwner = null;
        return true;
    }

    private void ConfirmSelection(string value)
    {
        if (_exportTask != null || _exportSelection != null) return;
        try
        {
            var selection = Selection(value);
            var names = selection.Take(6).Select(item => item.DisplayName.Replace('\n', ' ').Replace('\r', ' '))
                .Select(name => name.Length > 52 ? name.Substring(0, 51) + "…" : name);
            var message = RuntimeUiText.Get("ConfirmBatchDelete", selection.Length) + "\n\n" +
                string.Join("\n", names) + (selection.Length > 6 ? "\n…" : "");
            if (!BridgeBulkRemoval.RequestSelection(selection.Select(item => item.PrefabName).ToArray(), message,
                () => _exportTask == null && _exportSelection == null && SameSelection(selection)))
                Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("DeleteSelectionBusy"));
        }
        catch (Exception exception)
        {
            Mod.Log.Warn(exception, "Could not prepare selected bridge removal");
            Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("DeleteMissing"));
        }
    }

    internal static void ConfirmDelete(string prefabName)
    {
        int removalContext=BridgeBulkRemoval.Context;
        var assetInfo = BridgeAssetCatalog.Find(prefabName);
        if (assetInfo == null)
        {
            BridgeRuntimeRequests.Complete("DeleteMissing");
            return;
        }

        try
        {
            var dialog = new ConfirmationDialog(
                LocalizedString.Value(UiStringCatalog.Current.Title),
                LocalizedString.Value(RuntimeUiText.Get("ConfirmDelete", assetInfo.DisplayName)),
                LocalizedString.Value(RuntimeUiText.Get("Delete")),
                LocalizedString.Value(RuntimeUiText.Get("Cancel")),
                Array.Empty<LocalizedString>());
            bool answered = false;
            GameManager.instance.userInterface.appBindings.ShowConfirmationDialog(dialog, result =>
            {
                if (answered) return;
                answered = true;
                if (result != 0 || removalContext != BridgeBulkRemoval.Context
                    || BridgeBulkRemoval.IncludesMapOwner(prefabName)) return;
                bool accepted = false;
                try
                {
                    var current = BridgeAssetCatalog.Find(prefabName);
                    if (current == null || current.CreatedUtc != assetInfo.CreatedUtc)
                    {
                        BridgeRuntimeRequests.Complete("DeleteMissing");
                        return;
                    }
                    accepted = BridgeDeferredRemoval.Prepare(prefabName, !GameManager.instance.isGameLoading
                        && GameManager.instance.state == GameManager.State.WorldReady);
                    if (!accepted)
                    {
                        BridgeRuntimeRequests.CompleteReportedFailure(BridgeDeferredRemoval.FailureStatus(prefabName, "DeleteIncomplete"));
                        return;
                    }
                    BridgeDeferredRemoval.Remember(prefabName,assetInfo.DisplayName,0);
                    BridgePreviewState.ClearExisting(prefabName);
                    RequestRefresh();
                    if (!BridgeDeferredRemoval.CanEditMap(prefabName))
                    {
                        if (!BridgeDeferredRemoval.Schedule(prefabName))
                        {
                            BridgeDeferredRemoval.Complete(prefabName, false);
                            BridgeRuntimeRequests.CompleteReportedFailure(BridgeDeferredRemoval.FailureStatus(prefabName, "DeleteIncomplete"));
                        }
                        return;
                    }
                    BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest
                    {
                        Action = BridgeRuntimeAction.Delete,
                        PrefabName = assetInfo.PrefabName,
                    }, "Deleting");
                }
                catch(Exception exception)
                {
                    if (accepted) BridgeDeferredRemoval.Complete(prefabName, false);
                    Mod.Log.Error(exception,"Could not start confirmed deletion: "+prefabName);
                    BridgeRuntimeRequests.CompleteReportedFailure(BridgeDeferredRemoval.FailureStatus(prefabName, "DeleteIncomplete"));
                }
            });
        }
        catch (Exception exception)
        {
            Mod.Log.Error(exception, "Could not display the bridge deletion confirmation for " + prefabName);
            BridgeRuntimeRequests.CompleteReportedFailure("DeleteDialogFailed");
        }
    }

    private void RefreshBindings()
    {
        if (BridgeRuntimeRequests.CatalogLoading)
        {
            _catalogLoading.Update(true);
            return;
        }
        try
        {
            BridgeCardIcon.BeginRefresh();
            var order = UiStringCatalog.NameOrder(GameManager.instance?.localizationManager?.activeLocaleId);
            var decks = DeckCatalog.Decks.Select(deck => new BridgeDeckUiItem
            {
                Id = deck.Id,
                // Built-in asset names follow the current dictionary, not the
                // language cached at catalogue scan time. Custom names stay intact.
                Name = deck.Road?.Name ?? DeckCatalog.DisplayNameOf(deck.Prefab),
                Icon = ImageSystem.GetIcon(deck.Prefab) ?? string.Empty,
                NetworkType = BridgeDeckUiItem.TypeOf(deck),
                Width = deck.Width,
            }).OrderBy(deck => deck.Name,order).ThenBy(deck => deck.Id,StringComparer.Ordinal).ToArray();

            var styles = BridgeStyleCatalog.Styles
                .Where(style => style.IsInstalled &&
                    BridgeStyleDefinitions.CanList(style.Id) &&
                    style.Variants.Any(variant => variant.IsAvailable))
                .Select(style =>
                {
                    var preview = style.Variants.FirstOrDefault(variant => variant.IsAvailable);
                    return new BridgeStyleUiItem
                    {
                        Id = style.Id,
                        Name = style.DisplayName,
                        IsMovable = BridgeStyleDefinitions.IsMovable(style.Id),
                        Family = BridgeStyleDefinitions.Family(style.Id),
                        Icon = preview == null ? string.Empty : BridgePresentationIcons.ForPicker(style.Id, preview.RecordedIcon)
                            ?? ImageSystem.GetIcon(preview.Donor) ?? string.Empty,
                        Source = style.Source,
                        SupportsSingle = style.Variants.Any(variant => variant.IsAvailable && !variant.IsDoubleDeck),
                        SupportsDouble = style.Variants.Any(variant => variant.IsAvailable && variant.IsDoubleDeck),
                    };
                }).OrderBy(style => style.Name,order).ThenBy(style => style.Id,StringComparer.Ordinal).ToArray();

            var loaded = PrefabCatalog.GetAll(_prefabSystem)
                .OfType<NetGeometryPrefab>()
                .GroupBy(prefab => prefab.name, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            var bridges = BridgeAssetCatalog.Load().Select(assetInfo =>
            {
                loaded.TryGetValue(assetInfo.PrefabName, out var prefab);
                return new BridgeAssetInfoUiItem
                {
                    PrefabName = assetInfo.PrefabName,
                    DisplayName = assetInfo.DisplayName,
                    UpperDeckId = assetInfo.UpperDeckId,
                    LowerDeckId = assetInfo.LowerDeckId ?? string.Empty,
                    StyleId = assetInfo.StyleId,
                    IsDoubleDeck = assetInfo.IsDoubleDeck,
                    Available = prefab != null,
                    Icon = BridgePresentationIcons.ForCard(assetInfo.StyleId, prefab?.GetComponent<UIObject>()?.m_Icon)
                        ?? (prefab == null ? string.Empty : ImageSystem.GetIcon(prefab) ?? string.Empty),
                };
            }).ToArray();

            _decks.Update(decks);
            _styles.Update(styles);
            _bridges.Update(bridges);
            _title.Update(BridgeBuilder.Settings.UiStringCatalog.Current.Title);
            _status.Update(BridgeRuntimeRequests.Status);
        }
        catch (Exception exception)
        {
            Mod.Log.Error(exception, "Bridge panel error: stage='UiRefreshFailed'. Could not update the BridgeBuilder runtime UI.");
            _status.Update(RuntimeUiText.Get("UiRefreshFailed"));
        }
        finally
        {
            // Publish completion only after all three list bindings have been written.
            _catalogLoading.Update(false);
        }
    }
}

internal sealed class BridgeDeckUiItem : IJsonWritable
{
    internal static string TypeOf(Deck deck) => deck.Prefab is RoadPrefab road
        ? (road.m_HighwayRules ? "Highway" : road.m_RoadType == RoadType.PublicTransport ? "PublicTransport" : "Road")
        : deck.Kind.ToString();


    internal string Id { get; set; } = string.Empty;
    internal string Name { get; set; } = string.Empty;
    internal string Icon { get; set; } = string.Empty;
    internal string NetworkType { get; set; } = string.Empty;
    internal float Width { get; set; }

    public void Write(IJsonWriter writer)
    {
        writer.TypeBegin(nameof(BridgeDeckUiItem));
        Property(writer, "id", Id);
        Property(writer, "name", Name);
        Property(writer, "icon", Icon);
        writer.PropertyName("iconRatio"); writer.Write(BridgeCardIcon.Ratio(Icon, Id));
        Property(writer, "networkType", NetworkType);
        writer.PropertyName("width"); writer.Write(Width);
        writer.TypeEnd();
    }

    private static void Property(IJsonWriter writer, string name, string value)
    {
        writer.PropertyName(name); writer.Write(value);
    }
}

internal sealed class BridgeStyleUiItem : IJsonWritable
{
    internal string Id { get; set; } = string.Empty;
    internal string Name { get; set; } = string.Empty;
    internal string Icon { get; set; } = string.Empty;
    internal string Family { get; set; } = string.Empty;
    internal string Source { get; set; } = string.Empty;
    internal bool SupportsSingle { get; set; }
    internal bool SupportsDouble { get; set; }
    internal bool IsMovable { get; set; }

    public void Write(IJsonWriter writer)
    {
        writer.TypeBegin(nameof(BridgeStyleUiItem));
        Property(writer, "id", Id);
        Property(writer, "name", Name);
        Property(writer, "icon", Icon);
        writer.PropertyName("iconRatio"); writer.Write(BridgeCardIcon.Ratio(Icon, Id));
        Property(writer, "family", Family);
        Property(writer, "source", Source);
        writer.PropertyName("supportsSingle"); writer.Write(SupportsSingle);
        writer.PropertyName("supportsDouble"); writer.Write(SupportsDouble);
        writer.PropertyName("isMovable"); writer.Write(IsMovable);
        writer.TypeEnd();
    }

    private static void Property(IJsonWriter writer, string name, string value)
    {
        writer.PropertyName(name); writer.Write(value);
    }
}

internal sealed class BridgeAssetInfoUiItem : IJsonWritable
{
    internal string PrefabName { get; set; } = string.Empty;
    internal string DisplayName { get; set; } = string.Empty;
    internal string UpperDeckId { get; set; } = string.Empty;
    internal string LowerDeckId { get; set; } = string.Empty;
    internal string StyleId { get; set; } = string.Empty;
    internal string Icon { get; set; } = string.Empty;
    internal bool IsDoubleDeck { get; set; }
    internal bool Available { get; set; }

    public void Write(IJsonWriter writer)
    {
        writer.TypeBegin(nameof(BridgeAssetInfoUiItem));
        Property(writer, "prefabName", PrefabName);
        Property(writer, "displayName", DisplayName);
        Property(writer, "upperDeckId", UpperDeckId);
        Property(writer, "lowerDeckId", LowerDeckId);
        Property(writer, "styleId", StyleId);
        Property(writer, "icon", Icon);
        writer.PropertyName("iconRatio"); writer.Write(BridgeCardIcon.Ratio(Icon, PrefabName));
        writer.PropertyName("isDoubleDeck"); writer.Write(IsDoubleDeck);
        writer.PropertyName("available"); writer.Write(Available);
        writer.TypeEnd();
    }

    private static void Property(IJsonWriter writer, string name, string value)
    {
        writer.PropertyName(name); writer.Write(value);
    }
}

internal sealed class BridgeWritableArrayWriter<T> : IWriter<T[]> where T : IJsonWritable
{
    public void Write(IJsonWriter writer, T[] value)
    {
        JsonWriterExtensions.ArrayBegin(writer, value?.Length ?? 0);
        if (value != null)
            foreach (var item in value) item.Write(writer);
        writer.ArrayEnd();
    }
}

internal sealed class BridgeStringWriter : IWriter<string>
{
    public void Write(IJsonWriter writer, string value) => writer.Write(value ?? string.Empty);
}

internal sealed class BridgeTextWriter : IWriter<IReadOnlyDictionary<string, string>>
{
    public void Write(IJsonWriter writer, IReadOnlyDictionary<string, string> value)
    {
        writer.TypeBegin("BridgeUiTexts");
        foreach (var entry in value)
        {
            writer.PropertyName(entry.Key);
            writer.Write(entry.Value);
        }
        writer.TypeEnd();
    }
}

internal sealed class BridgeRotationWriter : IWriter<UnityEngine.Quaternion>
{
    public void Write(IJsonWriter writer, UnityEngine.Quaternion value)
    {
        writer.ArrayBegin(4);
        writer.Write(value.x);
        writer.Write(value.y);
        writer.Write(value.z);
        writer.Write(value.w);
        writer.ArrayEnd();
    }
}

internal sealed class BridgeBoolWriter : IWriter<bool>
{
    public void Write(IJsonWriter writer, bool value) => writer.Write(value);
}

internal sealed class BridgeStringReader : IReader<string>
{
    public void Read(IJsonReader reader, out string value)
    {
        value = string.Empty;
        reader.Read(out value);
        value ??= string.Empty;
    }
}

// One recipe snapshot is used for both preview and creation. Direction is not
// mutable global UI state that could change while a queued creation is pending.
internal sealed class BridgeRecipeReader : IReader<BridgeRuntimeRequest>
{
    public void Read(IJsonReader reader, out BridgeRuntimeRequest value)
    {
        reader.ReadMapBegin();
        reader.ReadProperty("upperDeckId");
        reader.Read(out string upper);
        reader.ReadProperty("lowerDeckId");
        reader.Read(out string lower);
        reader.ReadProperty("styleId");
        reader.Read(out string style);
        reader.ReadProperty("displayName");
        reader.Read(out string name);
        reader.ReadProperty("lowerDeckOpposite");
        reader.Read(out bool opposite);
        reader.ReadProperty("appearance");
        reader.Read(out string appearance);
        reader.ReadMapEnd();
        value = new BridgeRuntimeRequest
        {
            UpperDeckId = upper ?? string.Empty, LowerDeckId = lower ?? string.Empty,
            StyleId = style ?? string.Empty, DisplayName = name ?? string.Empty,
            LowerDeckOpposite = opposite
        };
        if (!string.IsNullOrEmpty(appearance))
        {
            var snapshot = UnityEngine.JsonUtility.FromJson<BridgeAppearanceState.Snapshot>(appearance);
            var key = value.UpperDeckId + "\n" + value.LowerDeckId + "\n" + value.StyleId + "\n" + (opposite ? "opposite" : "same");
            if (snapshot != null && snapshot.channels != 0 && snapshot.key == key && snapshot.selection == BridgePreviewState.Revision)
            {
                if (!BridgeAppearanceState.Complete(snapshot.colors))
                    throw new System.IO.InvalidDataException("Incomplete bridge creation palette.");
                value.Palette = BridgeAppearanceState.From(snapshot.colors);
            }
        }
    }
}
