using Game.Prefabs;
using System.IO;
using Unity.Entities;

namespace BridgeBuilder.Runtime;

internal static class BridgeRemovalMenu
{
    // Detach only this entity's menu entry. PrefabData, the authored UIObject and
    // all resource registrations remain available to existing native consumers.
    internal static bool Hide(EntityManager manager, PrefabSystem prefabs, PrefabBase root)
    {
        if (!prefabs.TryGetEntity(root, out var entity)) return false;
        if (!prefabs.TryGetPrefab<PrefabBase>(entity, out var current) || current != root)
            throw new IOException("Inconsistent construction network registration: " + root.name);
        if (!manager.HasComponent<UIObjectData>(entity)) return false;
        var data = manager.GetComponentData<UIObjectData>(entity);
        if (data.m_Group == Entity.Null) return false;
        if (manager.Exists(data.m_Group) && manager.HasBuffer<UIGroupElement>(data.m_Group))
        {
            var entries = manager.GetBuffer<UIGroupElement>(data.m_Group);
            for (var i = entries.Length - 1; i >= 0; i--)
                if (entries[i].m_Prefab == entity) entries.RemoveAt(i);
        }
        data.m_Group = Entity.Null;
        manager.SetComponentData(entity, data);
        return true;
    }
}
