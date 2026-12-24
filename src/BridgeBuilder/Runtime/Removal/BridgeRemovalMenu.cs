using Game.Prefabs;
using Unity.Entities;

namespace BridgeBuilder.Runtime;

internal static class BridgeRemovalMenu
{
    // BuildingInitializeSystem registers the upgrade on every host independently
    // of UIObjectData.m_Group. Keep the reverse links for simulation and rebuilds.
    internal static bool HasUpgradeEntry(EntityManager manager, Entity entity) =>
        UpgradeEntries(manager, entity, remove: false);

    private static bool UpgradeEntries(EntityManager manager, Entity entity, bool remove)
    {
        if (!manager.HasBuffer<ServiceUpgradeBuilding>(entity)) return false;
        var hosts = manager.GetBuffer<ServiceUpgradeBuilding>(entity, true);
        var found = false;
        for (var h = 0; h < hosts.Length; h++)
        {
            var host = hosts[h].m_Building;
            if (!manager.Exists(host) || !manager.HasBuffer<BuildingUpgradeElement>(host)) continue;
            var entries = manager.GetBuffer<BuildingUpgradeElement>(host, !remove);
            for (var i = entries.Length - 1; i >= 0; i--)
            {
                if (entries[i].m_Upgrade != entity) continue;
                if (!remove) return true;
                entries.RemoveAt(i);
                found = true;
            }
        }
        return found;
    }

    // Detach only this entity's menu entry. PrefabData, the authored UIObject and
    // all resource registrations remain available to existing native consumers.
    internal static bool TryHide(EntityManager manager, PrefabSystem prefabs, PrefabBase root, out bool changed)
    {
        changed = false;
        if (!prefabs.TryGetEntity(root, out var entity)) return true;
        if (!prefabs.TryGetPrefab<PrefabBase>(entity, out var current) || current != root)
            return false;
        changed = UpgradeEntries(manager, entity, remove: true);
        if (!manager.HasComponent<UIObjectData>(entity)) return true;
        var data = manager.GetComponentData<UIObjectData>(entity);
        if (data.m_Group == Entity.Null) return true;
        if (manager.Exists(data.m_Group) && manager.HasBuffer<UIGroupElement>(data.m_Group))
        {
            var entries = manager.GetBuffer<UIGroupElement>(data.m_Group);
            for (var i = entries.Length - 1; i >= 0; i--)
                if (entries[i].m_Prefab == entity) entries.RemoveAt(i);
        }
        data.m_Group = Entity.Null;
        manager.SetComponentData(entity, data);
        changed = true;
        return true;
    }
}
