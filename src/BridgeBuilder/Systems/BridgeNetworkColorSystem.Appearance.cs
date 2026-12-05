using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Infrastructure;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Systems;

public partial class BridgeNetworkColorSystem
{
    private EntityQuery _appearanceObjects, _appearanceChanged;
    private readonly Dictionary<string, (BridgeAppearanceProfile Profile, NetGeometryPrefab Root)?> _appearanceProfiles = new();
    private bool _restoreObjects = true;

    private void CreateAppearanceQueries()
    {
        _appearanceObjects = GetEntityQuery(new EntityQueryDesc {
            All = new[] { ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Game.Objects.Object>() },
            None = new[] { ComponentType.ReadOnly<Deleted>() } });
        _appearanceChanged = GetEntityQuery(new EntityQueryDesc {
            All = new[] { ComponentType.ReadOnly<PrefabRef>(), ComponentType.ReadOnly<Game.Objects.Object>() },
            Any = new[] { ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadOnly<BatchesUpdated>() },
            None = new[] { ComponentType.ReadOnly<Deleted>() } });
    }

    private void ClearAppearanceProfiles() { _appearanceProfiles.Clear(); _restoreObjects = true; }

    private (BridgeAppearanceProfile Profile, NetGeometryPrefab Root)? Appearance(string owner)
    {
        if (_appearanceProfiles.TryGetValue(owner, out var result)) return result;
        var root = PrefabCatalog.GetAll(_prefabs).OfType<NetGeometryPrefab>().FirstOrDefault(item => item.name == owner);
        if (root != null && BridgeAppearanceProfile.Read(root, BridgeAppearanceProfile.Style(root)) is { } profile)
            result = (profile, root);
        _appearanceProfiles.Add(owner, result);
        return result;
    }

    // Called from PrefabUpdate, before native MeshColorSystem/PreCulling. Only
    // this generated owner loses stale instance overrides on an asset commit.
    internal void AssetCommitted(string owner)
    {
        Dependency.Complete();
        Palettes.Clear(); ClearAppearanceProfiles(); _restore = true;
        using var query = EntityManager.CreateEntityQuery(new EntityQueryDesc {
            All = new[] { ComponentType.ReadOnly<PrefabRef>() },
            Any = new[] { ComponentType.ReadOnly<Edge>(), ComponentType.ReadOnly<Node>(), ComponentType.ReadOnly<Game.Objects.Object>() },
            None = new[] { ComponentType.ReadOnly<Deleted>() } });
        using var entities = query.ToEntityArray(Allocator.Temp);
        foreach (var entity in entities)
        {
            var prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
            if (!_prefabs.TryGetPrefab<PrefabBase>(prefab, out var definition) ||
                !BridgeAssetInfo.TryFileOwner(definition.name, out var actual) || actual != owner) continue;
            if (EntityManager.HasComponent<Game.Objects.Object>(entity))
            {
                if (Appearance(owner) is not { } appearance || !EditableObject(prefab, appearance.Profile)) continue;
            }
            else if (Defaults(entity) == null) continue;
            if (EntityManager.HasBuffer<CustomMeshColor>(entity))
                EntityManager.SetComponentEnabled<CustomMeshColor>(entity, false);
            if (!EntityManager.HasComponent<BatchesUpdated>(entity)) EntityManager.AddComponent<BatchesUpdated>(entity);
            if (EntityManager.HasComponent<Aggregated>(entity))
            {
                var aggregate = EntityManager.GetComponentData<Aggregated>(entity).m_Aggregate;
                if (aggregate != Entity.Null && EntityManager.HasBuffer<AggregateElement>(aggregate))
                {
                    var edges = EntityManager.GetBuffer<AggregateElement>(aggregate, true);
                    bool sameOwner = true;
                    for (int i = 0; i < edges.Length; i++)
                    {
                        var edge = edges[i].m_Edge;
                        if (!EntityManager.HasComponent<PrefabRef>(edge) ||
                            !_prefabs.TryGetPrefab<PrefabBase>(EntityManager.GetComponentData<PrefabRef>(edge).m_Prefab, out var edgePrefab) ||
                            !BridgeAssetInfo.TryFileOwner(edgePrefab.name, out var edgeOwner) || edgeOwner != owner)
                        { sameOwner = false; break; }
                    }
                    if (sameOwner)
                    {
                        if (EntityManager.HasBuffer<CustomMeshColor>(aggregate)) EntityManager.SetComponentEnabled<CustomMeshColor>(aggregate, false);
                        if (!EntityManager.HasComponent<BatchesUpdated>(aggregate)) EntityManager.AddComponent<BatchesUpdated>(aggregate);
                    }
                    else if (Defaults(entity) is { } defaults)
                    {
                        // A mixed road-name aggregate is not owned by this asset.
                        // Override only this edge, preserving its other elements.
                        if (!EntityManager.HasBuffer<CustomMeshColor>(entity)) EntityManager.AddBuffer<CustomMeshColor>(entity);
                        var custom = EntityManager.GetBuffer<CustomMeshColor>(entity);
                        custom.ResizeUninitialized(1); custom[0] = new CustomMeshColor { m_ColorSet = defaults.Colors };
                        EntityManager.SetComponentEnabled<CustomMeshColor>(entity, true);
                    }
                }
            }
        }
    }

    private void UpdateObjectPalettes()
    {
        Dependency.Complete();
        using var objects = (_restoreObjects ? _appearanceObjects : _appearanceChanged).ToEntityArray(Allocator.Temp);
        _restoreObjects = false;
        foreach (var entity in objects)
        {
            if (!EntityManager.HasBuffer<MeshColor>(entity) ||
                EntityManager.HasBuffer<CustomMeshColor>(entity) && EntityManager.IsComponentEnabled<CustomMeshColor>(entity)) continue;
            var prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
            if (!_prefabs.TryGetPrefab<PrefabBase>(prefab, out var definition) ||
                !BridgeAssetInfo.TryFileOwner(definition.name, out var owner) || Appearance(owner) is not { } appearance ||
                !EntityManager.HasBuffer<SubMesh>(prefab)) continue;
            var palette = BridgeAssetPalette.Read(appearance.Root, appearance.Profile.Principal);
            var meshes = EntityManager.GetBuffer<SubMesh>(prefab, true);
            var colors = EntityManager.GetBuffer<MeshColor>(entity);
            void Apply(int mesh, int color)
            {
                if ((uint)color >= colors.Length || (uint)mesh >= meshes.Length ||
                    !_prefabs.TryGetPrefab<RenderPrefab>(meshes[mesh].m_SubMesh, out var render) ||
                    !appearance.Profile.Renders.Contains(render)) return;
                var value = colors[color];
                for (int channel = 0; channel < 3; channel++)
                {
                    var replacement = palette[channel]; replacement.a = value.m_ColorSet[channel].a;
                    value.m_ColorSet[channel] = replacement;
                }
                colors[color] = value;
            }
            if (EntityManager.HasBuffer<SubMeshGroup>(prefab))
            {
                var groups = EntityManager.GetBuffer<SubMeshGroup>(prefab, true);
                int colorIndex = 0;
                void Group(Unity.Mathematics.int2 range)
                {
                    // Match MeshColorSystem's buffer layout, before native batch
                    // allocation assigns per-batch MeshGroup offsets.
                    for (int mesh = range.x; mesh < range.y; mesh++) Apply(mesh, colorIndex++);
                    for (int mesh = range.x; mesh < range.y; mesh++)
                        if (EntityManager.HasBuffer<OverlayElement>(meshes[mesh].m_SubMesh))
                        { colorIndex += 8; break; }
                }
                if (EntityManager.HasBuffer<MeshGroup>(entity))
                {
                    var instances = EntityManager.GetBuffer<MeshGroup>(entity, true);
                    for (int group = 0; group < instances.Length; group++)
                    {
                        var instance = instances[group];
                        Group(groups[instance.m_SubMeshGroup].m_SubMeshRange);
                    }
                }
                else if (groups.Length != 0)
                {
                    Group(groups[0].m_SubMeshRange);
                }
            }
            else for (int mesh = 0; mesh < meshes.Length; mesh++) Apply(mesh, mesh);
        }
    }

    private bool EditableObject(Entity prefab, BridgeAppearanceProfile profile)
    {
        if (!EntityManager.HasBuffer<SubMesh>(prefab)) return false;
        var meshes = EntityManager.GetBuffer<SubMesh>(prefab, true);
        for (int index = 0; index < meshes.Length; index++)
            if (_prefabs.TryGetPrefab<RenderPrefab>(meshes[index].m_SubMesh, out var render) && profile.Renders.Contains(render)) return true;
        return false;
    }
}
