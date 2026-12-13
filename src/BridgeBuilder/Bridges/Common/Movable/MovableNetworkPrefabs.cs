using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BridgeBuilder.Runtime;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace BridgeBuilder.Bridges;

// Read-only import of selected-road prefab data into the caller's disposable network world.
// This is not asset persistence: original assets and CIDs remain unchanged.
internal sealed partial class MovableNetworkPrefabs
{
    private readonly EntityManager _source;
    private readonly EntityManager _target;
    private readonly PrefabSystem _prefabs;
    private readonly string _owner;
    private readonly bool _lanesOnly;
    private readonly List<Entity> _pending = new();
    private readonly Dictionary<Entity, Entity> _imported = new();
    private readonly Dictionary<Entity, PrefabBase> _originals = new();
    private readonly Dictionary<EntityArchetype, EntityArchetype> _archetypes = new();
    private static readonly MethodInfo CreateArchetype = typeof(EntityManager).GetMethod("CreateArchetype",
        new[] { typeof(NativeArray<ComponentType>) })!;

    internal MovableNetworkPrefabs(World target, string owner, bool lanesOnly = false)
    {
        var source = World.DefaultGameObjectInjectionWorld;
        _source = source.EntityManager;
        _target = target.EntityManager;
        _prefabs = source.GetExistingSystemManaged<PrefabSystem>();
        _owner = owner;
        _lanesOnly = lanesOnly;
    }

    internal PrefabBase Original(Entity imported) => _originals[imported];

    internal BuildingConfigurationData ImportConfiguration(BuildingConfigurationData source)
    {
        var mapped = Remap(source);
        CompleteImport();
        return mapped;
    }

    internal Entity ImportNetwork(Entity source)
    {
        NetworkLaneInputs.RequireNetwork(_source, source, _owner);
        return Import(source);
    }

    internal Entity ImportLane(Entity source, string piece)
    {
        NetworkLaneInputs.RequireLane(_source, source, piece);
        return Import(source);
    }

    // Stage an already assembled mechanism without registering it in the city or resolving a
    // live DLC prototype. Native geometry is calculated from its generated render graph.
    internal Entity StageMechanism(StaticObjectPrefab prefab)
    {
        CheckGraph(prefab);
        var components = new List<ComponentBase>();
        prefab.GetComponents(components);
        if (prefab.m_Meshes != null)
            foreach (var mesh in prefab.m_Meshes) StageRender((RenderPrefab)mesh.m_Mesh);
        var types = new HashSet<ComponentType>();
        foreach (var component in components) component.GetArchetypeComponents(types);
        types.Add(ComponentType.ReadWrite<Created>());
        types.Add(ComponentType.ReadWrite<Updated>());
        var array = new ComponentType[types.Count];
        types.CopyTo(array);
        using var nativeTypes = new NativeArray<ComponentType>(array, Allocator.Temp);
        var archetype = (EntityArchetype)CreateArchetype.Invoke(_target, new object[] { nativeTypes });
        var entity = _target.CreateEntity();
        _target.AddComponentData(entity, new ObjectData { m_Archetype = archetype });
        _target.AddComponentData(entity, default(ObjectGeometryData));
        _target.AddComponentData(entity, default(PlaceableObjectData));
        _target.AddComponentData(entity, default(NetObjectData));
        _target.AddComponentData(entity, default(MoveableBridgeData));
        if (components.Exists(component => component is PillarObject))
            _target.AddComponentData(entity, default(PillarData));
        // Only the native metadata consumed by the private network calculation is initialized.
        // Native component order matters, particularly for placement offsets and flags.
        foreach (var component in components)
            if (component is PillarObject or StandingObject or NetObject or MoveableBridge or
                PlaceableObject or AttachedObject or FloatingObject or HoveringObject or
                ShorelineObject or UnderwaterObject or UniqueObject or SubObjectDefaultProbability)
                component.Initialize(_target, entity);
        InitializeMechanismGeometry(prefab, entity);
        _originals.Add(entity, prefab);
        return entity;
    }

    private void CheckGraph(PrefabBase prefab)
    {
        var visited = new HashSet<PrefabBase>();
        var pending = new Stack<PrefabBase>();
        pending.Push(prefab);
        while (pending.Count != 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current)) continue;
            var parts = new List<ComponentBase>();
            current.GetComponents(parts);
            var dependencies = new List<PrefabBase>();
            foreach (var part in parts)
            {
                // NetPieceLanes.GetDependencies reads every array element, even
                // before the authoring lane is converted to a native record.
                if (part is NetPieceLanes lanes)
                {
                    if (!lanes.active) continue;
                    if (lanes.m_Lanes != null && Array.Exists(lanes.m_Lanes, lane => lane == null))
                        throw new InvalidOperationException($"Piece '{current.name}' contains a missing lane record.");
                }
                part.GetDependencies(dependencies);
            }
            // Native dependency enumeration includes absent optional references.
            foreach (var dependency in dependencies) if (dependency != null) pending.Push(dependency);
        }
    }

    internal Entity Import(Entity source)
    {
        var target = Reserve(source);
        CompleteImport();
        return target;
    }

    // Reserve one identity per source before walking any of its references.
    // A deep dependency chain or a back-reference never grows the call stack.
    private Entity Reserve(Entity source)
    {
        if (source == Entity.Null) return Entity.Null;
        if (_imported.TryGetValue(source, out var existing)) return existing;
        if (!_source.Exists(source))
            throw new InvalidOperationException($"{_owner}: network prefab source {source} no longer exists.");
        // The isolated straight-lane preview uses theme and requirement identities
        // only. These have no lane metadata and need no private prefab registration.
        if (_lanesOnly && !_source.HasComponent<NetLaneData>(source))
        {
            var identity = _target.CreateEntity();
            _imported.Add(source, identity);
            return identity;
        }
        if (!_prefabs.TryGetPrefab<PrefabBase>(source, out var prefab) || prefab == null)
            throw new InvalidOperationException($"{_owner}: network source {source} has no registered prefab.");
        var target = _target.CreateEntity();
        _imported.Add(source, target);
        _originals.Add(target, prefab);
        _pending.Add(source);
        return target;
    }

    private void CompleteImport()
    {
        // Remap appends newly discovered records. Cross-record reads are safe
        // only after the complete private graph has been populated.
        for (int index = 0; index < _pending.Count; index++)
        {
            var source = _pending[index];
            CopyRecord(source, _imported[source]);
        }
        if (!_lanesOnly)
            foreach (var source in _pending) ConfigureCatenary(_imported[source]);
        _pending.Clear();
    }

    private void CopyRecord(Entity source, Entity target)
    {
        Copy<PrefabData>(source, target);
        Copy<NetLaneData>(source, target);
        Copy<NetLaneGeometryData>(source, target);
        Copy<NetLaneArchetypeData>(source, target);
        Copy<CarLaneData>(source, target);
        Copy<TrackLaneData>(source, target);
        Copy<PedestrianLaneData>(source, target);
        Copy<ParkingLaneData>(source, target);
        Copy<UtilityLaneData>(source, target);
        Copy<SecondaryLaneData>(source, target);
        Copy<SpawnableObjectData>(source, target);
        CopyBuffer<SecondaryNetLane>(source, target);
        CopyBuffer<PlaceholderObjectElement>(source, target);
        CopyBuffer<ObjectRequirementElement>(source, target);
        _target.SetComponentEnabled<PrefabData>(target, _source.IsComponentEnabled<PrefabData>(source));
        if (_lanesOnly) return;
        Copy<NetData>(source, target);
        Copy<NetGeometryData>(source, target);
        Copy<NetObjectData>(source, target);
        Copy<NetCustomColorData>(source, target);
        Copy<NetCompositionData>(source, target);
        Copy<RoadComposition>(source, target);
        Copy<TrackComposition>(source, target);
        Copy<PathwayComposition>(source, target);
        Copy<TaxiwayComposition>(source, target);
        Copy<WaterwayComposition>(source, target);
        Copy<ObjectGeometryData>(source, target);
        Copy<ObjectData>(source, target);
        Copy<PlaceableObjectData>(source, target);
        Copy<PlaceableNetData>(source, target);
        Copy<BuildingData>(source, target);
        Copy<MoveableBridgeData>(source, target);
        Copy<NetPieceData>(source, target);
        Copy<NetVertexMatchData>(source, target);
        Copy<StreetLightData>(source, target);
        Copy<TrafficSignData>(source, target);
        Copy<TrafficLightData>(source, target);
        Copy<LaneDirectionData>(source, target);
        Copy<UtilityObjectData>(source, target);
        Copy<RoadData>(source, target);
        Copy<TrackData>(source, target);
        Copy<WaterwayData>(source, target);
        Copy<PathwayData>(source, target);
        Copy<TaxiwayData>(source, target);
        Copy<NetTerrainData>(source, target);
        Copy<BridgeData>(source, target);
        Copy<MeshData>(source, target);
        Copy<PlaceableNetPieceData>(source, target);
        Copy<NetCrosswalkData>(source, target);
        CopyBuffer<NetGeometrySection>(source, target);
        CopyBuffer<NetGeometryEdgeState>(source, target);
        CopyBuffer<NetGeometryNodeState>(source, target);
        CopyBuffer<FixedNetElement>(source, target);
        // Native state selection owns this world's cache. Never import city composition entities.
        if (_target.HasComponent<NetGeometryData>(target))
            _target.AddBuffer<NetGeometryComposition>(target);
        CopyBuffer<NetSubSection>(source, target);
        CopyBuffer<NetSectionPiece>(source, target);
        CopyBuffer<NetPieceLane>(source, target);
        CopyBuffer<NetPieceObject>(source, target);
        CopyBuffer<NetPieceArea>(source, target);
        CopyBuffer<NetCompositionPiece>(source, target);
        CopyBuffer<NetCompositionLane>(source, target);
        CopyBuffer<NetCompositionCrosswalk>(source, target);
        CopyBuffer<AuxiliaryNetLane>(source, target);
        CopyBuffer<DefaultNetLane>(source, target);
        CopyBuffer<Game.Prefabs.SubLane>(source, target);
    }

    private void ConfigureCatenary(Entity target)
    {
        if (_target.HasComponent<TrackLaneData>(target) && _target.HasBuffer<AuxiliaryNetLane>(target))
        {
            var auxiliary = _target.GetBuffer<AuxiliaryNetLane>(target);
            for (var i = 0; i < auxiliary.Length; i++)
            {
                var lane = auxiliary[i];
                if (lane.m_Prefab != Entity.Null && _target.HasComponent<UtilityLaneData>(lane.m_Prefab) &&
                    _target.HasComponent<NetLaneData>(lane.m_Prefab) &&
                    (_target.GetComponentData<NetLaneData>(lane.m_Prefab).m_Flags & LaneFlags.Underground) == 0)
                    auxiliary[i] = MovableCatenarySampling.ForNode(lane,
                        _target.GetComponentData<UtilityLaneData>(lane.m_Prefab).m_UtilityTypes);
            }
        }
    }

    // All copied records have direct Entity/EntityArchetype fields. Numeric/nested geometric
    // fields are copied intact; no city entity, shared asset or source archetype is mutated.
    private T Remap<T>(T value) where T : struct
    {
        object boxed = value;
        foreach (var field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.FieldType == typeof(Entity))
                field.SetValue(boxed, Reserve((Entity)field.GetValue(boxed)));
            else if (field.FieldType == typeof(EntityArchetype))
            {
                var original = (EntityArchetype)field.GetValue(boxed);
                if (!original.Valid) continue;
                if (!_archetypes.TryGetValue(original, out var archetype))
                {
                    using var types = original.GetComponentTypes(Allocator.Temp);
                    archetype = (EntityArchetype)CreateArchetype.Invoke(_target, new object[] { types });
                    _archetypes.Add(original, archetype);
                }
                field.SetValue(boxed, archetype);
            }
        }
        return (T)boxed;
    }

    private void Copy<T>(Entity source, Entity target) where T : unmanaged, IComponentData
    {
        if (_source.HasComponent<T>(source))
            _target.AddComponentData(target, Remap(_source.GetComponentData<T>(source)));
    }

    private void CopyBuffer<T>(Entity source, Entity target) where T : unmanaged, IBufferElementData
    {
        if (!_source.HasBuffer<T>(source)) return;
        using var snapshot = _source.GetBuffer<T>(source, true).ToNativeArray(Allocator.Temp);
        var remapped = new T[snapshot.Length];
        for (var i = 0; i < snapshot.Length; i++) remapped[i] = Remap(snapshot[i]);
        // Reserving a new identity can move chunks. Acquire the target buffer last.
        var output = _target.AddBuffer<T>(target);
        foreach (var item in remapped) output.Add(item);
    }
}
