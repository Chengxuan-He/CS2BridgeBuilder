using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Colossal.Entities;
using Colossal.Serialization.Entities;
using CS2Mods.Shared.Infrastructure;
using Game;
using Game.Prefabs;
using Game.Tools;
using Game.UI.InGame;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Entities;

namespace BridgeBuilder.Systems;

/// <summary>Apply the optional placement permission to the native toolbar, including while paused.</summary>
public partial class BridgeUnlockSystem : GameSystemBase
{
    private const string HarmonyId = "BridgeBuilder.ToolbarUnlock";
    private static bool _toolbarPatched;
    private bool _overrideEnabled;
    private bool _gameplay;
    private readonly BridgePlacementWatch _selection = new();

    internal static void Start()
    {
        if (_toolbarPatched) return;
        try
        {
            // These three toolbar decisions read Locked directly, bypassing UnlockSystem.IsLocked.
            // Never patch the ECS accessor itself, the simulation, or the serialization path.
            var harmony = new Harmony(HarmonyId);
            _toolbarPatched = true;
            var patch = new HarmonyMethod(typeof(BridgeUnlockSystem), nameof(ReplaceToolbarCheck));
            foreach (var name in new[] { nameof(ToolbarUISystem.BindAsset), "ActivatePrefabTool", "GetFirstUnlockedItem" })
                harmony.Patch(AccessTools.DeclaredMethod(typeof(ToolbarUISystem), name), transpiler: patch);
            if (!_toolbarPatched) Stop();
        }
        catch (Exception exception)
        {
            Stop();
            Mod.Log.Warn(exception, "Cannot apply the optional bridge placement setting to the native toolbar.");
        }
    }

    internal static void Stop()
    {
        _toolbarPatched = false;
        try
        {
            var harmony = new Harmony(HarmonyId);
            foreach (var target in harmony.GetPatchedMethods().ToArray())
                harmony.Unpatch(target, HarmonyPatchType.Transpiler, HarmonyId);
        }
        catch (Exception exception)
        {
            Mod.Log.Warn(exception, "Could not remove the bridge toolbar patch.");
        }
    }

    private static IEnumerable<CodeInstruction> ReplaceToolbarCheck(IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        Func<EntityManager, Entity, bool> original = EntitiesExtensions.HasEnabledComponent<Locked>;
        // Binding and browsing can inspect the same unavailable row many times.
        // Only the actual activation attempt owns a placement failure diagnostic.
        Func<EntityManager, Entity, bool> replacement = __originalMethod.Name == "ActivatePrefabTool"
            ? ActivationLocked : ToolbarLocked;
        var calls = code.Where(i => i.Calls(original.Method)).ToArray();
        if (calls.Length == 1) calls[0].operand = replacement.Method;
        else
        {
            // Harmony can run this again when another mod changes its own toolbar patches.
            if (_toolbarPatched)
            {
                _toolbarPatched = false;
                Mod.Log.Warn($"Native toolbar lock check changed in {__originalMethod.Name}. Bridge placement override disabled in the toolbar.");
            }
        }
        return code;
    }

    private static bool ToolbarLocked(EntityManager manager, Entity entity)
        => CheckLock(manager, entity, false);

    private static bool ActivationLocked(EntityManager manager, Entity entity)
        => CheckLock(manager, entity, true);

    private static bool CheckLock(EntityManager manager, Entity entity, bool activation)
    {
        bool nativeLocked = manager.HasEnabledComponent<Locked>(entity);
        var prefabs = manager.World.GetExistingSystemManaged<PrefabSystem>();
        if (prefabs == null) return nativeLocked;
        NetGeometryPrefab bridge;
        try
        {
            if (!prefabs.TryGetPrefab<NetGeometryPrefab>(entity, out bridge) || bridge == null) return nativeLocked;
        }
        // Native lookup accepts a nonnegative index before indexing the live list.
        // Keep the existing lock when a toolbar row outlives its registration.
        catch (ArgumentOutOfRangeException) { return true; }
        return BridgeUnlockPolicy.ToolbarLocked(bridge, prefabs, manager, nativeLocked, _toolbarPatched, activation);
    }

    protected override void OnGamePreload(Purpose purpose, GameMode mode)
    {
        base.OnGamePreload(purpose, mode);
        _selection.Attach(null);
        Enabled = false;
    }

    protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
    {
        base.OnGameLoadingComplete(purpose, mode);
        _gameplay = (mode & GameMode.Game) != 0;
        Enabled = _gameplay || (mode & GameMode.Editor) != 0;
        _overrideEnabled = Mod.Setting?.RemoveDevelopmentRestrictions == true;
    }

    protected override void OnDestroy()
    {
        _selection.Attach(null);
        base.OnDestroy();
    }

    protected override void OnStopRunning()
    {
        _selection.Attach(null);
        base.OnStopRunning();
    }

    protected override void OnUpdate()
    {
        if (!_selection.Attached) _selection.Attach(World.GetExistingSystemManaged<ToolSystem>());
        if (_selection.Dirty)
        {
            try { _selection.Check(World.GetExistingSystemManaged<ToolbarUISystem>()); }
            catch (Exception error) { Mod.Log.Warn(error, "Could not clear a retired bridge from the active tool."); }
        }
        if (!_gameplay) return;
        var enabled = Mod.Setting?.RemoveDevelopmentRestrictions == true;
        if (enabled == _overrideEnabled) return;
        _overrideEnabled = enabled;
        if (!enabled && World.GetExistingSystemManaged<ToolSystem>()?.activePrefab is NetGeometryPrefab bridge
            && BridgeUnlockPolicy.IsManagedBridge(bridge))
        {
            var prefabs = World.GetExistingSystemManaged<PrefabSystem>();
            if (!BridgeUnlockPolicy.TryPrepareBuild(bridge, prefabs, EntityManager, out var locked) || locked)
                World.GetExistingSystemManaged<ToolbarUISystem>()?.ClearAssetSelection();
        }
        World.GetExistingSystemManaged<BridgePublicationSystem>()?.RefreshMenus(new ExportReport());
    }
}
