using System;
using System.Collections.Generic;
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
        HashSet<(string Owner, Type Kind, string Reason)>? failures = null;
        foreach (var entity in entities)
        {
            RenderPrefab? prefab = null;
            string owner = string.Empty;
            try
            {
                if (!_prefabs.TryGetPrefab<RenderPrefab>(entity, out prefab) || prefab == null ||
                    !BridgeAssetInfo.TryFileOwner(prefab.name, out owner) ||
                    !prefab.name.StartsWith(owner + " Mechanism", StringComparison.Ordinal)) continue;
                var mesh = EntityManager.GetComponentData<MeshData>(entity);
                if ((mesh.m_State & (MeshFlags.Decal | MeshFlags.Impostor)) != 0) continue;
                if (!prefab.surfaceAssets.Any(IsCurrentReceiver)) continue;
                mesh.m_DecalLayer |= DecalLayers.Other | DecalLayers.Roads;
                EntityManager.SetComponentData(entity, mesh);
            }
            catch (ArgumentOutOfRangeException) when (prefab == null)
            {
                // An obsolete native slot has no identifiable bridge receiver.
            }
            catch (Exception error)
            {
                failures ??= new();
                if (failures.Add((owner, error.GetType(), error.Message)))
                    Mod.Log.Warn(error, $"Could not initialize bridge receiver {entity}, prefab {prefab?.name}. Native layers retained.");
            }
        }
    }

    private static bool IsCurrentReceiver(SurfaceAsset surface)
    {
        using (new BridgeSurfaceLease(surface))
        {
            var template = AssetDatabase.global.resources.materialLibrary.GetMaterial(surface.materialTemplateHash);
            if (template == null) throw new InvalidOperationException($"Missing native receiver template for {surface.id}.");
            return BridgeMovableDecalReceiver.Supports(template) &&
                (!surface.ints.TryGetValue(BridgeNativeMaterialProgram.QueueProperty, out var queue) || queue <= 2500) &&
                surface.floats.TryGetValue("_SupportDecals", out var enabled) && enabled == 1f &&
                !surface.keywords.Contains("_DISABLE_DECALS");
        }
    }
}
