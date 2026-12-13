using CS2Mods.Shared.Discovery;
using CS2Mods.Shared.Infrastructure;
using Game.Modding;
using Game.Prefabs;
using Game.SceneFlow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

/// <summary>Optional integration only; never loads or references RoadBuilder.dll.</summary>
internal static class RoadBuilderCompatibility
{
    internal static IReadOnlyList<RoadBuilderRoad> FindRoads(PrefabSystem prefabs)
    {
        if (!IsAvailable) return Array.Empty<RoadBuilderRoad>();
        try
        {
            return RoadBuilderDiscovery.Find(prefabs).Roads;
        }
        catch (Exception error)
        {
            Mod.Log.Warn(error, "Retrying Road Builder discovery one registered road at a time.");
        }

        // The pinned discovery code exposes only its all-or-nothing list. Reuse
        // that same assembly's readers so a failed fingerprint on one road
        // cannot change the speed, name or identity of the remaining roads.
        var candidate = Reader<bool>("IsRoadBuilderRoad");
        var describe = Reader<RoadBuilderRoad>("Describe");
        var roads = new Dictionary<string, RoadBuilderRoad>(StringComparer.Ordinal);
        foreach (var prefab in PrefabCatalog.GetAll(prefabs).OfType<RoadPrefab>())
        {
            if (prefab == null || !candidate(prefab) || IsDeleted(prefab)) continue;
            try
            {
                var id = prefab.name;
                if (!roads.ContainsKey(id)) roads.Add(id, describe(prefab));
            }
            catch (Exception error)
            {
                Mod.Log.Warn(error, "Skipping an unreadable Road Builder road during this refresh.");
            }
        }
        return roads.Values.OrderBy(road => road.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(road => road.Id, StringComparer.Ordinal).ToArray();

        static Func<RoadPrefab, T> Reader<T>(string name)
        {
            var type = typeof(RoadBuilderDiscovery);
            var method = type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new MissingMethodException(type.FullName, name);
            return (Func<RoadPrefab, T>)method.CreateDelegate(typeof(Func<RoadPrefab, T>));
        }
    }

    internal static bool TryOpen(World world)
    {
        try
        {
            var assembly = LoadedAssembly();
            if (assembly == null) return false;
            var type = assembly.GetType("RoadBuilder.Systems.UI.RoadBuilderUISystem", false);
            var system = type == null ? null : world.GetExistingSystemManaged(type);
            var method = type?.GetMethod("ToggleTool", new[] { typeof(bool?) });
            if (system == null || method == null) return false;
            // Match Road Builder's toolbar entry. Never create a foreign ECS system or load a DLL.
            method.Invoke(system, new object[] { true });
            return true;
        }
        catch (Exception exception)
        {
            Mod.Log.Warn(exception, "Could not open the optional Road Builder interface");
            return false;
        }
    }

    private static Assembly? LoadedAssembly()
    {
        // An assembly can survive failed initialization or disposal.
        var mods = GameManager.instance?.modManager;
        if (mods == null) return null;
        foreach (var mod in mods)
        {
            if (mod?.state != ModManager.ModInfo.State.Loaded) continue;
            var assembly = mod.asset?.assembly;
            if (string.Equals(assembly?.GetName().Name, "RoadBuilder", StringComparison.OrdinalIgnoreCase))
                return assembly;
        }
        return null;
    }

    internal static bool IsAvailable
    {
        get
        {
            try
            {
                return LoadedAssembly() != null;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    internal static bool OwnsPrefab(PrefabBase prefab)
    {
        // Check ownership, never the user-editable asset name. Include derived track/path types
        // before DeckCatalog's ordinary-network branches can admit them.
        for (var type = prefab.GetType(); type != null; type = type.BaseType)
            if (string.Equals(type.Assembly.GetName().Name, "RoadBuilder", StringComparison.OrdinalIgnoreCase)
                || (type.Namespace?.StartsWith("RoadBuilder.", StringComparison.Ordinal) ?? false))
                return true;
        return false;
    }

    internal static bool IsDeleted(PrefabBase prefab)
    {
        if (prefab == null) return true;
        if (!OwnsPrefab(prefab)) return false;
        try
        {
            // Road Builder retains discarded prefabs in PrefabSystem. Its own configuration
            // list excludes INetworkBuilderPrefab.Deleted, not merely missing Config values.
            var contract = prefab.GetType().GetInterface("RoadBuilder.Domain.Prefabs.INetworkBuilderPrefab");
            return contract?.GetProperty("Deleted")?.GetValue(prefab) is true;
        }
        catch (Exception)
        {
            // An unreadable optional integration is not a usable source for new bridges.
            return true;
        }
    }
}
