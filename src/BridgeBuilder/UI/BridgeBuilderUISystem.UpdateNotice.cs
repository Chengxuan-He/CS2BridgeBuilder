using Colossal.UI.Binding;
using Colossal.Serialization.Entities;
using Game;
using Game.SceneFlow;
using System;
using Version = System.Version;

namespace BridgeBuilder.UI;

public partial class BridgeBuilderUISystem
{
    // Advance only when publishing new notice copy. Minor builds keep this version.
    private static readonly Version UpdateNoticeVersion = new(26, 12, 24);
    private bool _updateNoticePending;
    private ValueBinding<string> _updateNoticeVersion = null!;

    private void BindUpdateNotice()
    {
        _updateNoticeVersion = AddValue("UpdateNoticeVersion", "", new BridgeStringWriter());
        AddBinding(new TriggerBinding(Group, "DismissUpdateNotice", DismissUpdateNotice));
    }

    private static bool HasNewNotice(string acknowledged) =>
        !Version.TryParse(acknowledged, out var last) || UpdateNoticeVersion > last;

    private void DismissUpdateNotice()
    {
        var shown = _updateNoticeVersion.value;
        if (string.IsNullOrEmpty(shown)) return;
        _updateNoticeVersion.Update("");

        var setting = Mod.Setting;
        if (setting == null || !HasNewNotice(setting.LastAcknowledgedNoticeVersion)) return;
        setting.LastAcknowledgedNoticeVersion = shown;
        try
        {
            setting.ApplyAndSave();
        }
        catch (Exception exception)
        {
            Mod.Log.Warn(exception, "Could not save the bridge update acknowledgement.");
        }
    }

    protected override void OnGamePreload(Purpose purpose, GameMode mode)
    {
        _updateNoticePending = false;
        _updateNoticeVersion.Update("");
        base.OnGamePreload(purpose, mode);
    }

    protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
    {
        base.OnGameLoadingComplete(purpose, mode);
        _updateNoticePending = purpose == Purpose.LoadGame && mode == GameMode.Game;
    }

    private void ShowUpdateNoticeWhenReady()
    {
        var manager = GameManager.instance;
        var setting = Mod.Setting;
        if (setting == null || manager == null || manager.state != GameManager.State.WorldReady ||
            manager.gameMode != GameMode.Game || manager.userInterface?.appBindings == null)
            return;

        // Consume before invoking native UI so an error cannot trigger a per-frame retry.
        _updateNoticePending = false;
        if (!HasNewNotice(setting.LastAcknowledgedNoticeVersion)) return;
        try
        {
            _updateNoticeVersion.Update(UpdateNoticeVersion.ToString());
        }
        catch (Exception exception)
        {
            Mod.Log.Warn(exception, "Could not prepare the bridge update notice.");
        }
    }
}
