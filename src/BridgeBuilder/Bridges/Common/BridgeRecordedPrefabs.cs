using System;
using Colossal.IO.AssetDatabase;
using Game.Prefabs;

namespace BridgeBuilder.Bridges;

internal static class BridgeRecordedPrefabs
{
    // The native GUID map can still contain a key after its Unity object is gone.
    internal static T Require<T>(string guid) where T : PrefabBase
    {
        var resources = AssetDatabase.global.resources;
        var map = resources == null ? null : resources.prefabsMap;
        if (map == null || !map.TryGetObject(guid, out var value) || value is not T prefab || prefab == null)
            throw new InvalidOperationException($"Recorded native {typeof(T).Name} unavailable for GUID {guid}.");
        return prefab;
    }
}
