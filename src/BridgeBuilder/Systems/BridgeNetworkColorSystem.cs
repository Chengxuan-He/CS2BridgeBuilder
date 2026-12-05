using BridgeBuilder.Runtime;
using Colossal.Serialization.Entities;
using Game;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using System.Collections.Generic;

namespace BridgeBuilder.Systems;

// Ordinary map labels select Aggregate. Runs after native MeshColorSystem,
// whose object-only default path clears that aggregate's MeshColor. Edge-owned
// object defaults remain untouched: no synthetic parent MeshColor is added there.
public partial class BridgeNetworkColorSystem : GameSystemBase
{
    internal readonly BridgeNetworkColors Palettes = new();
    internal readonly HashSet<Entity> ChangedInstances = new();
    private PrefabSystem _prefabs = null!;
    private EntityQuery _changed, _all;
    private bool _restore = true;

    protected override void OnCreate()
    {
        base.OnCreate();
        _prefabs = World.GetOrCreateSystemManaged<PrefabSystem>();
        _all = GetEntityQuery(new EntityQueryDesc {
            All = new[] { ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Aggregate>() },
            None = new[] { ComponentType.ReadOnly<Deleted>() } });
        _changed = GetEntityQuery(Changed(ComponentType.ReadOnly<Aggregate>()));
        CreateAppearanceQueries();
    }

    private static EntityQueryDesc Changed(ComponentType network) => new() {
        All = new[] { ComponentType.ReadOnly<PrefabRef>(), network },
        Any = new[] { ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadOnly<BatchesUpdated>() },
        None = new[] { ComponentType.ReadOnly<Deleted>() } };

    protected override void OnGamePreload(Purpose purpose, GameMode mode)
    {
        base.OnGamePreload(purpose, mode);
        Palettes.Clear(); _restore = true;
        ClearAppearanceProfiles();
    }

    protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
    {
        base.OnGameLoadingComplete(purpose, mode);
        Palettes.Clear(); _restore = true;
        ClearAppearanceProfiles();
    }

    internal BridgeNetworkColors.Defaults? Defaults(Entity entity)
    {
        // Ordinary map labels select the aggregate, not a debug-raycast Edge.
        // Only its actual eligible owned bridge elements participate.
        if (EntityManager.HasBuffer<AggregateElement>(entity))
        {
            var elements = EntityManager.GetBuffer<AggregateElement>(entity, true);
            for (int index = 0; index < elements.Length; index++)
                if (Defaults(elements[index].m_Edge) is { } palette) return palette;
            return null;
        }
        if ((!EntityManager.HasComponent<Edge>(entity) && !EntityManager.HasComponent<Node>(entity)) ||
            !EntityManager.HasComponent<PrefabRef>(entity)) return null;
        return Palettes.Get(EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab, _prefabs);
    }

    internal ColorSet Colors(Entity entity, BridgeNetworkColors.Defaults defaults, out bool customized)
    {
        if (EntityManager.HasComponent<Temp>(entity))
        {
            var original = EntityManager.GetComponentData<Temp>(entity).m_Original;
            if (original != Entity.Null && EntityManager.HasBuffer<CustomMeshColor>(original)) entity = original;
        }
        if ((!EntityManager.HasBuffer<CustomMeshColor>(entity) ||
             !EntityManager.IsComponentEnabled<CustomMeshColor>(entity)) && EntityManager.HasComponent<Aggregated>(entity))
        {
            var aggregate = EntityManager.GetComponentData<Aggregated>(entity).m_Aggregate;
            if (aggregate != Entity.Null && EntityManager.HasBuffer<CustomMeshColor>(aggregate) &&
                EntityManager.IsComponentEnabled<CustomMeshColor>(aggregate)) entity = aggregate;
        }
        customized = EntityManager.HasBuffer<CustomMeshColor>(entity) &&
            EntityManager.IsComponentEnabled<CustomMeshColor>(entity);
        if (customized)
        {
            var colors = EntityManager.GetBuffer<CustomMeshColor>(entity, true);
            if (colors.Length != 0) return colors[0].m_ColorSet;
            customized = false;
        }
        customized = defaults.Uniform;
        return defaults.Colors;
    }

    protected override void OnUpdate()
    {
        ChangedInstances.Clear();
        UpdateObjectPalettes();
        using var entities = (_restore ? _all : _changed).ToEntityArray(Allocator.Temp);
        _restore = false;
        foreach (var entity in entities)
        {
            var defaults = Defaults(entity);
            if (defaults == null) continue;
            ChangedInstances.Add(entity);
            if (!EntityManager.HasBuffer<CustomMeshColor>(entity))
            {
                EntityManager.AddBuffer<CustomMeshColor>(entity);
                EntityManager.SetComponentEnabled<CustomMeshColor>(entity, false);
            }
            var colors = Colors(entity, defaults, out _);
            if (!EntityManager.HasBuffer<MeshColor>(entity)) EntityManager.AddBuffer<MeshColor>(entity);
            var meshColors = EntityManager.GetBuffer<MeshColor>(entity);
            meshColors.ResizeUninitialized(1);
            meshColors[0] = new MeshColor { m_ColorSet = colors };
        }
    }
}

