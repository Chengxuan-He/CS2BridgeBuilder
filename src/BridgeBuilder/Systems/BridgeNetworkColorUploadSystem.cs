using System.Collections.Generic;
using BridgeBuilder.Runtime;
using Colossal.Rendering;
using Game;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using BridgeBuilder.Bridges;
using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Systems;

// Snapshot only native property invalidations before the allocator consumes them.
public partial class BridgeNetworkColorAllocationSystem : GameSystemBase
{
    protected override void OnUpdate()
        => World.GetOrCreateSystemManaged<BridgeNetworkColorUploadSystem>().BeforeAllocation();
}

// Adds independent properties to native network batches. Native transforms, the
// fixed NetProperty table and selected-road batches remain untouched. Legacy
// structural batches receive an independent compatible material when needed.
public partial class BridgeNetworkColorUploadSystem : GameSystemBase
{
    private BatchManagerSystem _batches = null!;
    private PreCullingSystem _culling = null!;
    private BridgeNetworkColorSystem _colors = null!;
    private readonly HashSet<int> _reallocated = new();
    private readonly HashSet<Entity> _updated = new();
    private bool _refreshAll;
    private readonly Dictionary<Material, Material> _legacyMaterials = new();
    private bool _firstMaterials = true;

    protected override void OnCreate()
    {
        base.OnCreate();
        _batches = World.GetOrCreateSystemManaged<BatchManagerSystem>();
        _culling = World.GetOrCreateSystemManaged<PreCullingSystem>();
        _colors = World.GetOrCreateSystemManaged<BridgeNetworkColorSystem>();
        var managed = _batches.GetManagedBatches();
        // Native SetDefaults uses the registered zero for Global properties;
        // UnsafeBatches allocates OverriddenInBatch before its global branch.
        // Thus these remain per-instance, while old Surface templates need not
        // declare new fields when native refreshes their batch defaults.
        for (int channel = 0; channel < 3; channel++)
            managed.RegisterMaterialPropertyType(BridgeNetworkColors.PropertyPrefix + channel, typeof(float4),
                overridenInBatch: true, new MaterialPropertyDefaultValue(float4.zero), globalVariable: true, isBuiltin: false,
                new OptionalProperties(0, MeshType.Net), new OptionalProperties(0, MeshType.Net));
    }

    internal void BeforeAllocation()
    {
        _refreshAll = _batches.CheckPropertyUpdates();
        var groups = _batches.GetNativeBatchGroups(false, out var dependency);
        dependency.Complete();
        var changes = groups.GetUpdatedProperties();
        while (changes.GetNextUpdatedGroup(out var group)) _reallocated.Add(group);
        if (_firstMaterials)
        {
            for (int group = 0; group < groups.GetGroupCount(); group++)
                if (groups.IsValidGroup(group)) _reallocated.Add(group);
            _firstMaterials = false;
        }
        var managed = _batches.GetManagedBatches();
        var subBatches = _batches.GetNativeSubBatches(false, out var subBatchDependency);
        subBatchDependency.Complete();
        bool materialsChanged = false;
        foreach (int group in _reallocated)
        {
            if (!groups.IsValidGroup(group)) continue;
            for (int index = 0; index < groups.GetBatchCount(group); index++)
            {
                int id = groups.GetManagedBatchIndex(group, index);
                if (id < 0 || managed.GetBatch(id) is not CustomBatch batch || batch.sourceType != MeshType.Net ||
                    batch.sourceSurface == null || !_colors.Palettes.LegacySurfaces.TryGetValue(batch.sourceSurface, out var defaults) ||
                    batch.material == null || batch.material.HasProperty(BridgeNetworkColors.PropertyIds[0])) continue;
                if (!_legacyMaterials.TryGetValue(batch.material, out var replacement))
                {
                    if (!MovableCustomShaderAsset.TryPrepare(BridgeNativeMaterialProgram.NetworkPalette,
                        batch.material.renderQueue, out int template, out _)) continue;
                    var program = AssetDatabase.global.resources.materialLibrary.GetMaterial(template);
                    replacement = new Material(batch.material) { shader = program.shader, name = batch.material.name + " Instance colors" };
                    for (int channel = 0; channel < 3; channel++)
                        replacement.SetVector("_BridgeBuilderPalette" + channel, defaults[channel].linear);
                    _legacyMaterials.Add(batch.material, replacement);
                }
                managed.SetMaterial(id, replacement, groups);
                var flags = batch.sourceFlags;
                if (!_batches.IsMotionVectorsEnabled()) flags &= ~BatchFlags.MotionVectors;
                if (!_batches.IsLodFadeEnabled()) flags &= ~BatchFlags.LodFade;
                var properties = managed.GetBatchProperties(replacement.shader, new OptionalProperties(flags, batch.sourceType));
                groups.SetBatchProperties(group, index, properties);
                subBatches.RecreateRenderers(group, index);
                managed.SetDefaults(replacement, batch.customProps, properties, groups.GetBatchDefaultsAccessor(group, index));
                materialsChanged = true;
            }
        }
        if (materialsChanged) World.GetOrCreateSystemManaged<BatchDataSystem>().InstancePropertiesUpdated();
    }

    protected override void OnDestroy()
    {
        foreach (var material in _legacyMaterials.Values) Object.Destroy(material);
        _legacyMaterials.Clear();
        base.OnDestroy();
    }

    protected override void OnUpdate()
    {
        var updated = _culling.GetUpdatedData(true, out var cullingDependency);
        var groups = _batches.GetNativeBatchGroups(true, out var groupsDependency);
        var instances = _batches.GetNativeBatchInstances(false, out var instancesDependency);
        cullingDependency.Complete(); groupsDependency.Complete(); instancesDependency.Complete();
        _updated.Clear();
        foreach (var entry in updated) _updated.Add(entry.m_Entity);
        foreach (var entity in _colors.ChangedInstances)
        {
            _updated.Add(entity);
            if (EntityManager.HasBuffer<AggregateElement>(entity))
            {
                var elements = EntityManager.GetBuffer<AggregateElement>(entity, true);
                for (int index = 0; index < elements.Length; index++)
                    _updated.Add(elements[index].m_Edge);
            }
        }
        if (_refreshAll)
            for (int group = 0; group < groups.GetGroupCount(); group++)
                if (groups.IsValidGroup(group)) _reallocated.Add(group);
        foreach (int group in _reallocated)
        {
            if (!groups.IsValidGroup(group) || !HasPalette(groups.GetGroupPropertyAccessor(group))) continue;
            for (int i = 0; i < instances.GetInstanceCount(group); i++)
                _updated.Add(instances.GetInstanceData(group, i).m_Entity);
        }
        _reallocated.Clear(); _refreshAll = false;
        var writer = instances.AsParallelInstanceWriter();
        foreach (var entity in _updated)
        {
            if (!EntityManager.Exists(entity) || _colors.Defaults(entity) == null) continue;
            Upload(entity, Entity.Null, groups, writer);
            // Junction pieces are stored in the incident edge's MeshBatch buffer,
            // while their selection and color ownership belong to the node.
            if (EntityManager.HasComponent<Node>(entity) && EntityManager.HasBuffer<ConnectedEdge>(entity))
            {
                var edges = EntityManager.GetBuffer<ConnectedEdge>(entity, true);
                for (int index = 0; index < edges.Length; index++)
                    Upload(edges[index].m_Edge, entity, groups, writer);
            }
        }
    }

    private static bool HasPalette(NativeGroupPropertyAccessor properties)
    {
        for (int i = 0; i < properties.PropertyCount; i++)
            if (properties.GetPropertyName(i) == BridgeNetworkColors.PropertyIds[0] && properties.GetDataIndex(i) == 0) return true;
        return false;
    }

    private void Upload(Entity entity, Entity onlyNode,
        NativeBatchGroups<CullingData, GroupData, BatchData, InstanceData> groups,
        NativeBatchInstances<CullingData, GroupData, BatchData, InstanceData>.ParallelInstanceWriter writer)
    {
        if (!EntityManager.HasBuffer<MeshBatch>(entity)) return;
        var batches = EntityManager.GetBuffer<MeshBatch>(entity, true);
        for (int batchIndex = 0; batchIndex < batches.Length; batchIndex++)
        {
            var batch = batches[batchIndex];
            var subject = entity;
            if (EntityManager.HasComponent<Edge>(entity))
            {
                var edge = EntityManager.GetComponentData<Edge>(entity);
                switch ((NetSubMesh)batch.m_MeshIndex)
                {
                    case NetSubMesh.StartNode: case NetSubMesh.SubStartNode: subject = edge.m_Start; break;
                    case NetSubMesh.EndNode: case NetSubMesh.SubEndNode: subject = edge.m_End; break;
                }
            }
            if (onlyNode != Entity.Null && subject != onlyNode) continue;
            var defaults = _colors.Defaults(subject);
            bool ownNodeColor = subject != entity && EntityManager.HasBuffer<CustomMeshColor>(subject) &&
                EntityManager.IsComponentEnabled<CustomMeshColor>(subject);
            // A node's explicitly selected palette wins. Otherwise each native
            // half follows its own edge/aggregate, without writing to the node.
            if (!ownNodeColor) { subject = entity; defaults = _colors.Defaults(entity); }
            if (defaults == null) continue;
            var colors = _colors.Colors(subject, defaults, out var enabled);
            var properties = groups.GetGroupPropertyAccessor(batch.m_GroupIndex);
            for (int property = 0; property < properties.PropertyCount; property++)
            {
                if (properties.GetDataIndex(property) != 0) continue;
                int name = properties.GetPropertyName(property);
                for (int channel = 0; channel < 3; channel++)
                    if (name == BridgeNetworkColors.PropertyIds[channel])
                        writer.SetPropertyValue(BridgeNetworkColors.Override(colors[channel], enabled),
                            batch.m_GroupIndex, property, batch.m_InstanceIndex);
            }
        }
    }
}
