using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.UI.InGame;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Entities;

namespace BridgeBuilder.Systems;

/// <summary>
/// Registers a bridge without driving any game system recursively. Scheduled after the native
/// PrefabUpdate pipeline and native UnlockSystem pass; only then may the bridge be offered to the placement tool.
/// </summary>
public partial class BridgePublicationSystem : GameSystemBase
{
    private PrefabSystem _prefabs = null!;
    private PrefabBase[] _targets = Array.Empty<PrefabBase>();
    private readonly Dictionary<PrefabBase, Entity> _replaced =
        new(ReferenceEqualityComparer<PrefabBase>.Instance);
    private ExportReport? _report;
    private Action<bool>? _completed;
    private bool _awaitedReplacementPass;
    private bool _registrationUnavailable;

    internal bool IsPending => _completed != null;

    protected override void OnCreate()
    {
        base.OnCreate();
        _prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
        Enabled = false;
    }

    protected override void OnGamePreload(Colossal.Serialization.Entities.Purpose purpose, GameMode mode)
    {
        base.OnGamePreload(purpose, mode);
        // Neither activate placement nor invoke failed-creation cleanup in the next
        // city. Persisted pending owners remain for the normal inspection process.
        ResetPublication();
    }

    private void ResetPublication()
    {
        _completed = null;
        _registrationUnavailable = false;
        _report = null;
        _targets = Array.Empty<PrefabBase>();
        _replaced.Clear();
        _awaitedReplacementPass = false;
        Enabled = false;
    }

    internal bool Publish(IReadOnlyList<PrefabCloneNode> nodes, ExportReport report, Action<bool> completed)
    {
        if (IsPending)
        {
            report.Failed("Bridge publication", new InvalidOperationException(
                "The previous bridge is still being initialized."));
            return false;
        }

        var pending = nodes.Where(node => node.NeedsSave).ToArray();
        var targets = pending.Where(node => !node.IsRoot).Reverse()
            .Concat(pending.Where(node => node.IsRoot))
            .Select(node => node.Target)
            .Distinct(ReferenceEqualityComparer<PrefabBase>.Instance).ToArray();
        _replaced.Clear();
        try
        {
            foreach (var target in targets)
            {
                if (_prefabs.TryGetEntity(target, out var oldEntity))
                    _replaced[target] = oldEntity;
                _prefabs.AddOrUpdatePrefab(target);
                // AddOrUpdatePrefab returns void and AddPrefab may reject without throwing.
                if (!_prefabs.TryGetEntity(target, out _))
                {
                    report.Warning("Saved prefab is unavailable for immediate placement: " + target.name);
                    _registrationUnavailable = true;
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            report.Observe(exception);
            report.Warning("Could not register the saved bridge for immediate placement: " + exception.Message);
            _registrationUnavailable = true;
        }

        _targets = targets;
        _report = report;
        _completed = completed;
        _awaitedReplacementPass = false;
        Enabled = true;
        return true;
    }

    protected override void OnUpdate()
    {
        var completed = _completed;
        var report = _report;
        if (completed == null || report == null) { Enabled = false; return; }

        // Metadata needs the native language mapping. Keep the saved graph pending
        // through transient startup gaps rather than discarding its owned files.
        if (Game.SceneFlow.GameManager.instance?.localizationManager == null) return;

        // UpdatePrefab is applied by the outer PrefabSystem at the start of the NEXT main loop.
        // Never force it here: a newly added prefab has already run the native pipeline once.
        var ready = false;
        try
        {
            var waiting = _replaced.Keys.FirstOrDefault(target =>
                _prefabs.TryGetEntity(target, out var entity) && entity == _replaced[target]);
            if (waiting != null && !_awaitedReplacementPass)
            {
                _awaitedReplacementPass = true;
                return;
            }
            ready = !_registrationUnavailable && (waiting == null
                ? RegistrationAvailable(report)
                : NotReady(waiting, "the native prefab update did not replace its old entity", report));
        }
        catch (Exception exception)
        {
            report.Observe(exception);
            report.Warning("Immediate placement unavailable: " + exception.Message);
        }

        // Clear before calling user code. Success, failure and UI refresh each happen only once.
        ResetPublication();
        try
        {
            completed(ready);
        }
        catch (Exception exception)
        {
            report.Failed("Bridge publication completion", exception);
            BridgeBuilder.Runtime.BridgeRuntimeRequests.Complete(string.Empty);
            BridgeGenerationSystem.WarnCreationIO(report);
            Mod.Log.Warn(exception, "Could not finish bridge publication.");
            return;
        }
        if (ready && report.FailedRoads == 0) RefreshMenus(report);
    }

    private bool RegistrationAvailable(ExportReport report)
    {
        foreach (var target in _targets)
        {
            if (!_prefabs.TryGetEntity(target, out var entity)
                || !EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity))
                return NotReady(target, "its live prefab entity is missing", report);

        }
        return true;
    }

    private static bool NotReady(PrefabBase target, string reason, ExportReport report)
    {
        report.Warning($"Immediate placement unavailable for {target.name}: {reason}.");
        return false;
    }

    internal void RefreshMenus(ExportReport report)
    {
        // Toolbar bindings cache category contents. Refresh the data, not the prefab initializer,
        // so creating another bridge in the already-open road category also updates its list.
        try
        {
            var toolbar = World.GetExistingSystemManaged<ToolbarUISystem>();
            if (toolbar != null)
            {
                RefreshBinding(toolbar, "m_ToolbarGroupsBinding", "Update");
                RefreshBinding(toolbar, "m_AssetMenuCategoriesBinding", "UpdateAll");
                RefreshBinding(toolbar, "m_AssetsBinding", "UpdateAll");
            }
            var panelType = Type.GetType("Game.UI.Editor.PrefabToolPanelSystem, Game", false);
            var panel = panelType == null ? null : World.GetExistingSystemManaged(panelType);
            if (panel != null)
                panelType!.GetMethod("UpdatePrefabs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null)?.Invoke(panel, null);
        }
        catch (Exception)
        {
            report.Warning("The bridge is initialized, but the open menu could not be refreshed.");
        }
    }

    private static void RefreshBinding(ToolbarUISystem toolbar, string fieldName, string methodName)
    {
        var binding = typeof(ToolbarUISystem).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(toolbar);
        binding?.GetType().GetMethod(methodName, Type.EmptyTypes)?.Invoke(binding, null);
    }
}
