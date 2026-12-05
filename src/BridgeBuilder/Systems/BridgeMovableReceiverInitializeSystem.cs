using System;
using System.Linq;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Systems;

// Interpret the current persisted receiver setting once, during native prefab initialization.
// The native object default (Other) alone is excluded by the native receiver-layer test.
public partial class BridgeMovableReceiverInitializeSystem : GameSystemBase
{
    private PrefabSystem _prefabs = null!;
    private EntityQuery _created;

    protected override void OnCreate()
    {
        base.OnCreate();
        _prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
        _created = GetEntityQuery(ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<PrefabData>(),
            ComponentType.ReadWrite<MeshData>(), ComponentType.Exclude<Deleted>());
        RequireForUpdate(_created);
    }

    protected override void OnUpdate()
    {
        using var entities = _created.ToEntityArray(Allocator.Temp);
        foreach (var entity in entities)
        {
            if (!_prefabs.TryGetPrefab<RenderPrefab>(entity, out var prefab) ||
                !BridgeAssetInfo.TryFileOwner(prefab.name, out var owner) ||
                !prefab.name.StartsWith(owner + " Mechanism", StringComparison.Ordinal)) continue;
            var mesh = EntityManager.GetComponentData<MeshData>(entity);
            if ((mesh.m_State & (MeshFlags.Decal | MeshFlags.Impostor)) != 0) continue;
            if (!prefab.surfaceAssets.Any(IsCurrentReceiver)) continue;
            mesh.m_DecalLayer |= DecalLayers.Other | DecalLayers.Roads;
            EntityManager.SetComponentData(entity, mesh);
        }
    }

    private static bool IsCurrentReceiver(SurfaceAsset surface)
    {
        surface.LoadProperties(true);
        try
        {
            var template = AssetDatabase.global.resources.materialLibrary.GetMaterial(surface.materialTemplateHash);
            return BridgeMovableDecalReceiver.Supports(template) &&
                (!surface.ints.TryGetValue(BridgeNativeMaterialProgram.QueueProperty, out var queue) || queue <= 2500) &&
                surface.floats.TryGetValue("_SupportDecals", out var enabled) && enabled == 1f &&
                !surface.keywords.Contains("_DISABLE_DECALS");
        }
        finally { surface.UnloadProperties(); }
    }
}
