using Game.Prefabs;
using System;

namespace BridgeBuilder.Runtime;

// Discovery, map edits, tool release and retirement must agree on the same roots.
internal static class BridgeRemovalNetwork
{
    internal static bool Owns(string owner, PrefabBase prefab)
    {
        try { return Matches(owner, prefab); }
        catch (Exception) { return false; }
    }

    private static bool Matches(string owner, PrefabBase prefab)
    {
        if (prefab == null || prefab is not NetGeometryPrefab network
            || !BridgeOwnedDirectoryRemoval.RootName(owner, network.name)
            || network.isBuiltin || network.isReadOnly) return false;
        var path = network.asset?.path;
        if (!string.IsNullOrWhiteSpace(path))
            return BridgeOwnedDirectoryRemoval.NetworkRoot(UnityEngine.Application.persistentDataPath,
                owner, network.name, path);

        // A transient source road can have the same name as a bridge or a carried
        // deck. An AuxiliaryNets reference alone does not make the target private.
        if (network.TryGet<UIObject>(out var ui) && ui != null && ui.prefab == network
            && ui.name != null && ui.name.StartsWith(BridgeAssetMetadata.Prefix, StringComparison.Ordinal))
            return BridgeAssetMetadata.Decode(ui.name, out var metadata) && metadata.PrefabName == owner;
        return network.TryGet<AssetPackItem>(out var item) && item != null && item.prefab == network
            && item.m_Packs is { Length: 1 } packs && packs[0] != null
            && packs[0].name == BridgeAssetPack.PrefabName;
    }
}
