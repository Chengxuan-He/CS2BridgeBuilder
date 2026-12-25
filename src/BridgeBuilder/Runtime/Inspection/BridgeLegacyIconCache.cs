using System.IO;
using BridgeBuilder.UI;
using Game.Prefabs;

namespace BridgeBuilder.Runtime;

internal static class BridgeLegacyIconCache
{
    // Publication and rollback run on the main thread during main-menu inspection.
    // ImageSystem reads UIObject directly. UIObjectData contains only group and priority.
    internal static void Publish(PrefabSystem system, NetGeometryPrefab root, string owner, string icon)
    {
        var ui = root.GetComponent<UIObject>();
        if (ui != null && ui.m_Icon == icon) return;
        if (root.name != owner || ui == null || ui.prefab != root ||
            !system.TryGetEntity(root, out var entity) ||
            !system.TryGetPrefab<PrefabBase>(entity, out var registered) || registered != root)
            throw new IOException("Registered bridge icon owner changed during inspection: " + owner);

        ui.m_Icon = icon;
        BridgeBuilderUISystem.RequestRefresh();
    }
}
