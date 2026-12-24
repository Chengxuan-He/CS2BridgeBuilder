using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using BridgeBuilder.Settings;





using CS2Mods.Shared.Export;
using CS2Mods.Shared.Infrastructure;




using Game.Prefabs;
using Game.Tools;
using System;
using System.Collections.Generic;
using Colossal.IO.AssetDatabase;


using System.Linq;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{

    private IReadOnlyList<string> RemoveByName(string exportName, ExportStateStore state, ExportReport report)
    {
        if (!BridgeDeferredRemoval.Verify(exportName)) return Array.Empty<string>();
        var removed = new List<string>();
        var loaded = PrefabCatalog.GetAll(_prefabSystem).Distinct().ToArray();
        var roots = RemovalRoots(exportName, loaded).ToArray();
        var rootEntities = new HashSet<Entity>();
        foreach (var root in roots)
            if (_prefabSystem.TryGetEntity(root, out var entity)) rootEntities.Add(entity);
        // Also protects the settings-page remover and a shared junction that has not yet been
        // reassigned by the native network update. Never delete its backing asset prematurely.
        if (BridgeInstanceRemoval.HasPlacedReferences(EntityManager, rootEntities))
        {
            report.Warning($"Kept '{exportName}': a placed network entity still references it.");
            return removed;
        }
        var tools = World.GetOrCreateSystemManaged<ToolSystem>();
        if (!BridgeToolRetirement.Release(tools, World.GetExistingSystemManaged<NetToolSystem>(),
            p => roots.Contains(p),
            () => loaded.OfType<RoadPrefab>().FirstOrDefault(p => p.isBuiltin
                && _prefabSystem.TryGetEntity(p, out _))))
        {
            report.Warning("No registered road is available to release the selected tool.");
            return removed;
        }
        // Native serialization and streaming may still read these prefabs after ECS deletion.
        // Keep their instances and files intact until the verified late normal-shutdown boundary.
        if (BridgePreviewState.ClearExisting(exportName) || BridgePreviewState.Selection == null) ClearPreview();
        if (roots.Length != 0) BridgeDeferredRemoval.BeginMutation(exportName);
        foreach (var root in roots)
            if (!BridgeRemovalMenu.TryHide(EntityManager, _prefabSystem, root, out _))
            {
                report.Warning("Inconsistent network registration: " + root.name);
                return removed;
            }
        if (!BridgeDeferredRemoval.Schedule(exportName)) return removed;
        foreach (var root in roots)
        {
            state.Remove(root.name);
            report.Removed(root.name);
            removed.Add(root.name);
        }
        if (!removed.Contains(exportName)) removed.Add(exportName);
        if (removed.Count > 0)
            World.GetOrCreateSystemManaged<BridgePublicationSystem>().RefreshMenus(report);
        return removed;
    }

    private static IEnumerable<PrefabBase> RemovalRoots(string exportName, IEnumerable<PrefabBase> loaded)
    {
        // The generator may place the carried deck above or below the main network.
        foreach (var name in new[]
                 {
                     exportName,
                     BridgeAssetInfo.CarriedDeckName(exportName, above: false),
                     BridgeAssetInfo.CarriedDeckName(exportName, above: true),
                 })
        {
            var prefab = loaded
                .OfType<NetGeometryPrefab>()
                .FirstOrDefault(candidate => candidate != null && string.Equals(candidate.name, name, StringComparison.Ordinal)
                    && BridgeRemovalNetwork.Owns(exportName, candidate));
            if (prefab == null)
            {
                continue;
            }

            yield return prefab;
        }

    }


}
