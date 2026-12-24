using Colossal;
using BridgeBuilder.Runtime;
using System.Collections.Generic;

namespace BridgeBuilder.Settings;

/// <summary>
/// Supplies the page title, tab names and group names, which the widget builder resolves through the
/// game's dictionary and which cannot be set on the widgets directly. Option labels are also included
/// so the page reads correctly in the options search, but <see cref="BridgeSetting"/> writes those
/// onto the widgets as well, so a missing dictionary never leaves raw locale ids on screen.
/// </summary>
internal sealed class BridgeLocaleSource : IDictionarySource
{
    private readonly BridgeSetting _setting;
    private readonly UiStrings _text;

    internal BridgeLocaleSource(BridgeSetting setting, UiStrings text)
    {
        _setting = setting;
        _text = text;
    }

    public IEnumerable<KeyValuePair<string, string>> ReadEntries(
        IList<IDictionaryEntryError> errors,
        Dictionary<string, int> indexCounts)
    {
        var entries = new Dictionary<string, string>
        {
            { $"Assets.NAME[{BridgeAssetPack.PrefabName}]", "BridgeBuilder" },
            { $"Assets.DESCRIPTION[{BridgeAssetPack.PrefabName}]", "BridgeBuilder" },
            { _setting.GetSettingsLocaleID(), _text.Title },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.GeneralGroup), RuntimeUiText.Format(_text.LocaleId, "SettingsGeneral") },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.PreviewGroup), RuntimeUiText.Format(_text.LocaleId, "SettingsPreview") },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.RecoveryGroup), RuntimeUiText.Format(_text.LocaleId, "SettingsRecovery") },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.DangerGroup), RuntimeUiText.Format(_text.LocaleId, "SettingsDanger") },
            { _setting.GetOptionTabLocaleID(BridgeSetting.BridgeTab), _text.TabBridge },
            { _setting.GetOptionTabLocaleID(BridgeSetting.OptionsTab), _text.TabOptions },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.StatusGroup), _text.GroupStatus },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.DeckGroup), _text.GroupDeck },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.StyleGroup), _text.GroupStyle },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.LowerDeckGroup), _text.GroupLowerDeck },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.ActionsGroup), _text.GroupActions },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.ExportGroup), _text.GroupExport },
            { _setting.GetOptionGroupLocaleID(BridgeSetting.MaintenanceGroup), _text.GroupMaintenance },
        };

        entries[_setting.GetOptionLabelLocaleID(nameof(BridgeSetting.DefaultExportDirectory))] = RuntimeUiText.Format(_text.LocaleId, "ExportDirectory");
        entries[_setting.GetOptionDescLocaleID(nameof(BridgeSetting.DefaultExportDirectory))] = RuntimeUiText.Format(_text.LocaleId, "ExportDirectoryDescription");

        foreach (string name in BridgeSetting.PreviewOptions)
        {
            entries[_setting.GetOptionLabelLocaleID(name)] = RuntimeUiText.Format(_text.LocaleId, name);
            entries[_setting.GetOptionDescLocaleID(name)] = RuntimeUiText.Format(_text.LocaleId, name + "Description");
        }

        foreach (var option in _text.Options)
        {
            entries[_setting.GetOptionLabelLocaleID(option.Key)] = option.Value.Label;
            entries[_setting.GetOptionDescLocaleID(option.Key)] = option.Value.Description;
        }

        if (_text.TryGetOption(nameof(BridgeSetting.TogglePanel), out var hotkey))
        {
            entries[_setting.GetBindingKeyLocaleID(nameof(BridgeSetting.TogglePanel))] = hotkey.Label;
            entries[_setting.GetBindingKeyHintLocaleID(nameof(BridgeSetting.TogglePanel))] = hotkey.Description;
            entries[_setting.GetBindingMapLocaleID()] = _text.Title;
        }

        foreach (var bridge in BridgeAssetCatalog.Load())
        {
            var description = RuntimeUiText.Format(_text.LocaleId, "BridgeAssetDescription");
            foreach (var tag in BridgeNativePresentation.DisplayTags(bridge))
            foreach (var (nameKey, descriptionKey) in BridgeNativePresentation.DisplayKeys(bridge, tag))
            {
                entries[nameKey] = bridge.DisplayName;
                entries[descriptionKey] = description;
            }
        }

        return entries;
    }

    public void Unload()
    {
    }
}
