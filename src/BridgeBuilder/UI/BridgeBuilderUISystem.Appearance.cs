using System;
using System.Linq;
using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Infrastructure;
using Colossal.UI.Binding;
using Game.Prefabs;
using Game.Rendering;
using UnityEngine;

namespace BridgeBuilder.UI;

public partial class BridgeBuilderUISystem
{
    [Serializable] private sealed class Presets { public BridgeAppearanceState.Snapshot[] palettes = Array.Empty<BridgeAppearanceState.Snapshot>(); }
    [Serializable] private sealed class PresetEdit
    {
        public string key = string.Empty;
        public int selection;
        public int index;
        public int channel;
        public Color color;
    }
    private ValueBinding<string> _appearancePresets = null!;
    private (Type, int)? _presetReadFailure;

    private void SelectAppearance(BridgeRuntimeRequest request)
    {
        try { LoadAppearance(request); }
        catch (Exception error)
        {
            // BeginSelection already discarded the previous draft. Leave the
            // editor hidden for this selection and keep the preview independent.
            Mod.Log.Warn(error, "Could not load bridge colors for " + BridgePreviewState.Key);
        }
    }

    private void LoadAppearance(BridgeRuntimeRequest request)
    {
        var prefabs = PrefabCatalog.GetAll(_prefabSystem);
        if (!string.IsNullOrEmpty(request.PrefabName))
        {
            var root = BridgeAssetCatalog.Find(request.PrefabName) == null ? null : prefabs
                .OfType<NetGeometryPrefab>().FirstOrDefault(item => item.name == request.PrefabName);
            if (root != null && BridgeAppearanceProfile.Read(root, BridgeAppearanceProfile.Style(root)) is { } profile)
                BridgeAppearanceState.Initialize(BridgePreviewState.Key, BridgePreviewState.Revision,
                    root.name, profile.Channels, profile.Principal, BridgeAssetPalette.Read(root, profile.Principal));
        }
        else if (BridgeStyleCatalog.Find(request.StyleId) is { IsInstalled: true } &&
            BridgeAppearanceProfile.SourcePalette(prefabs, request.StyleId) is { } principal)
            BridgeAppearanceState.Initialize(BridgePreviewState.Key, BridgePreviewState.Revision,
                string.Empty, BridgeAppearanceProfile.AuditedChannels(request.StyleId)!.Value, principal, principal);
    }

    private static void EditAppearance(Action edit)
    {
        try { edit(); }
        catch (Exception error)
        {
            Mod.Log.Error(error, "Could not apply the bridge color edit for " + BridgePreviewState.Key);
            BridgeRuntimeRequests.CompleteReportedFailure("AppearanceFailed");
        }
    }

    private void BindAppearancePresets()
    {
        _appearancePresets = AddValue("AppearancePresets", "{\"palettes\":[]}", new BridgeStringWriter());
        AddBinding(new TriggerBinding<string>(Group, "SaveAppearancePreset", json => EditAppearance(() => {
            var edit = JsonUtility.FromJson<BridgeAppearanceState.Edit>(json);
            if (edit == null || edit.key != BridgePreviewState.Key || edit.selection != BridgePreviewState.Revision ||
                BridgeAppearanceState.Channels == 0 || !BridgeAppearanceState.Complete(edit.colors)) return;
            var system = World.GetOrCreateSystemManaged<MeshColorPaletteSystem>();
            if (system.GetColorCount() < 10) system.AddPalette(BridgeAppearanceState.From(edit.colors));
            RefreshAppearancePresets();
        }), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "DeleteAppearancePreset", json => EditAppearance(() => {
            var edit = JsonUtility.FromJson<PresetEdit>(json);
            if (edit == null || edit.key != BridgePreviewState.Key || edit.selection != BridgePreviewState.Revision ||
                BridgeAppearanceState.Channels == 0) return;
            var system = World.GetOrCreateSystemManaged<MeshColorPaletteSystem>();
            if ((uint)edit.index < system.GetColorCount()) system.RemovePalette(edit.index);
            RefreshAppearancePresets();
        }), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "EditAppearancePreset", json => EditAppearance(() => {
            var edit = JsonUtility.FromJson<PresetEdit>(json);
            if (edit == null || edit.key != BridgePreviewState.Key || edit.selection != BridgePreviewState.Revision ||
                BridgeAppearanceState.Channels == 0 || (uint)edit.channel >= 3 || !BridgeAppearanceState.Finite(edit.color)) return;
            var system = World.GetOrCreateSystemManaged<MeshColorPaletteSystem>();
            if ((uint)edit.index < system.GetColorCount()) system.UpdatePalette(edit.color, edit.index, edit.channel);
            RefreshAppearancePresets();
        }), new BridgeStringReader()));
    }

    private void RefreshAppearancePresets()
    {
        try { ReadPresets(); _presetReadFailure = null; }
        catch (Exception error)
        {
            var failure = (error.GetType(), error.HResult);
            if (_presetReadFailure != failure) Mod.Log.Warn(error, "Native color presets are unavailable.");
            _presetReadFailure = failure;
        }
    }

    private void ReadPresets()
    {
        var system = World.GetOrCreateSystemManaged<MeshColorPaletteSystem>();
        var snapshot = new Presets();
        if (system.HasPaletteEntity())
        {
            var palettes = system.GetPaletteBuffer();
            snapshot.palettes = new BridgeAppearanceState.Snapshot[palettes.Length];
            for (int index = 0; index < palettes.Length; index++)
                snapshot.palettes[index] = new BridgeAppearanceState.Snapshot {
                    colors = BridgeAppearanceState.To(palettes[index].m_ColorSet) };
        }
        var encoded = JsonUtility.ToJson(snapshot);
        if (encoded != _appearancePresets.value) _appearancePresets.Update(encoded);
    }
}
