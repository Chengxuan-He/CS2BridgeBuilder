using System;
using System.Collections.Generic;
using System.Text;
using BridgeBuilder.Runtime;
using Game.Common;
using Game.Net;
using Game.Notifications;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private float _nextCollisionInspection;
    private readonly Dictionary<string, (HashSet<string> Values, float NextRead)> _collisionSnapshots = new();

    // Observe the native validation icon's owner/target pair after publication.
    // This does not rerun validation, patch native jobs or alter collision/ownership.
    private void InspectBridgeCollision()
    {
        if (_settling ||
            UnityEngine.Time.realtimeSinceStartup < _nextCollisionInspection) return;
        _nextCollisionInspection = UnityEngine.Time.realtimeSinceStartup + 1f;
        CaptureRequestedPlacement();
        try
        {
            using var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Icon>(),
                ComponentType.ReadOnly<Owner>(), ComponentType.ReadOnly<Target>(), ComponentType.ReadOnly<PrefabRef>());
            if (query.IsEmptyIgnoreFilter) return;
            EntityManager.CompleteAllTrackedJobs();
            using var icons = query.ToEntityArray(Allocator.Temp);
            foreach (var icon in icons)
            {
                var pr = EntityManager.GetComponentData<PrefabRef>(icon);
                if (!EntityManager.HasComponent<ToolErrorData>(pr.m_Prefab)) continue;
                var error = EntityManager.GetComponentData<ToolErrorData>(pr.m_Prefab).m_Error;
                if (error != ErrorType.OverlapExisting && error != ErrorType.InvalidShape) continue;
                var owner = EntityManager.GetComponentData<Owner>(icon).m_Owner;
                var target = EntityManager.GetComponentData<Target>(icon).m_Target;
                if (!CollisionBridgeSubject(owner) && !CollisionBridgeSubject(target)) continue;
                string Name(Entity entity) => EntityManager.HasComponent<PrefabRef>(entity) &&
                    _prefabSystem.TryGetPrefab<PrefabBase>(EntityManager.GetComponentData<PrefabRef>(entity), out var prefab)
                    ? prefab?.name ?? "" : entity.ToString();
                var subject = error + ":" + Name(owner) + ":" + Name(target);
                if (!_collisionSnapshots.TryGetValue(subject, out var state)) state = (new HashSet<string>(), 0f);
                if (state.Values.Count >= 4 || UnityEngine.Time.realtimeSinceStartup < state.NextRead) continue;
                _collisionSnapshots[subject] = (state.Values, UnityEngine.Time.realtimeSinceStartup + 5f);
                var text = new StringBuilder("nativeIconError=" + error + "; owner=" + owner + "; target=" + target + ";");
                var visited = new HashSet<Entity>();
                CaptureCollisionEntity(text, owner, visited, 0);
                CaptureCollisionEntity(text, target, visited, 0);
                var snapshot = text.ToString();
                if (state.Values.Add(snapshot)) Mod.Log.Info("Bridge collision observation: " + snapshot);
            }
        }
        catch (Exception e) { Mod.Log.Info("Bridge collision observation unavailable: " + e.Message); }
    }

    private bool CollisionBridgeSubject(Entity entity)
    {
        if (CollisionBridgeOwner(entity)) return true;
        // Native shape errors can belong to an ordinary-road junction node. Inspect
        // only its incident edges, not the rest of the network or unrelated errors.
        if (!EntityManager.HasBuffer<ConnectedEdge>(entity)) return false;
        var edges = EntityManager.GetBuffer<ConnectedEdge>(entity, true);
        for (var i = 0; i < edges.Length; i++)
            if (CollisionBridgeOwner(edges[i].m_Edge)) return true;
        return false;
    }

    private bool CollisionBridgeOwner(Entity entity)
    {
        var visited = new HashSet<Entity>();
        for (var i = 0; i < 16 && EntityManager.Exists(entity) && visited.Add(entity); i++)
        {
            if (EntityManager.HasComponent<PrefabRef>(entity) &&
                _prefabSystem.TryGetPrefab<PrefabBase>(EntityManager.GetComponentData<PrefabRef>(entity), out var prefab) &&
                BridgeAssetInfo.TryFileOwner(prefab?.name, out _)) return true;
            if (!EntityManager.HasComponent<Owner>(entity)) break;
            entity = EntityManager.GetComponentData<Owner>(entity).m_Owner;
        }
        return false;
    }

    private void CaptureCollisionEntity(StringBuilder text, Entity entity, HashSet<Entity> visited, int depth)
    {
        if (entity == Entity.Null || visited.Contains(entity)) return;
        if (depth > 16 || visited.Count >= 128) { text.Append(" traversalLimit=" + entity + ";"); return; }
        visited.Add(entity);
        text.Append(" entity=" + entity + "{");
        if (!EntityManager.Exists(entity)) { text.Append("missing};"); return; }
        text.Append("Hidden=" + EntityManager.HasComponent<Hidden>(entity) + "; Deleted=" + EntityManager.HasComponent<Deleted>(entity) + ";");
        void Data<T>() where T : unmanaged, IComponentData
        {
            if (EntityManager.HasComponent<T>(entity))
            {
                var value = EntityManager.GetComponentData<T>(entity);
                text.Append(typeof(T).FullName + "=" + CollisionDiagnosticValue(value) + ";");
            }
        }
        Data<Owner>(); Data<Temp>(); Data<PrefabRef>(); Data<Edge>(); Data<Node>(); Data<Curve>();
        Data<Composition>(); Data<Game.Net.Fixed>(); Data<EdgeGeometry>(); Data<StartNodeGeometry>(); Data<EndNodeGeometry>();
        Data<Game.Objects.Transform>(); Data<Game.Objects.Elevation>(); Data<Game.Objects.Attached>();
        Data<Game.Objects.Stack>();
        if (EntityManager.HasComponent<PrefabRef>(entity))
        {
            var reference = EntityManager.GetComponentData<PrefabRef>(entity);
            if (_prefabSystem.TryGetPrefab<PrefabBase>(reference, out var prefab)) text.Append("prefabName=" + prefab?.name + ";");
            if (EntityManager.HasComponent<NetGeometryData>(reference.m_Prefab))
                text.Append("NetGeometryData=" + CollisionDiagnosticValue(EntityManager.GetComponentData<NetGeometryData>(reference.m_Prefab)) + ";");
            if (EntityManager.HasComponent<ObjectGeometryData>(reference.m_Prefab))
            {
                var geometry = EntityManager.GetComponentData<ObjectGeometryData>(reference.m_Prefab);
                text.Append("ObjectGeometryData=" + CollisionDiagnosticValue(geometry) + ";");
                var mask = EntityManager.HasComponent<Game.Objects.Elevation>(entity)
                    ? Game.Objects.ObjectUtils.GetCollisionMask(geometry, EntityManager.GetComponentData<Game.Objects.Elevation>(entity), true)
                    : Game.Objects.ObjectUtils.GetCollisionMask(geometry, true);
                text.Append("gameplayObjectMask=" + mask + ";");
            }
        }
        if (EntityManager.HasComponent<Composition>(entity))
        {
            var c = EntityManager.GetComponentData<Composition>(entity);
            foreach (var part in new[] { c.m_Edge, c.m_StartNode, c.m_EndNode })
                if (EntityManager.HasComponent<NetCompositionData>(part))
                {
                    var data = EntityManager.GetComponentData<NetCompositionData>(part);
                    text.Append("compositionEntity=" + part + " data=" + CollisionDiagnosticValue(data) +
                        " gameplayNetMask=" + NetUtils.GetCollisionMask(data, true) + ";");
                }
        }
        text.Append("};");
        if (EntityManager.HasComponent<Owner>(entity)) CaptureCollisionEntity(text, EntityManager.GetComponentData<Owner>(entity).m_Owner, visited, depth + 1);
        if (EntityManager.HasComponent<Temp>(entity)) CaptureCollisionEntity(text, EntityManager.GetComponentData<Temp>(entity).m_Original, visited, depth + 1);
        if (EntityManager.HasComponent<Edge>(entity))
        {
            var edge = EntityManager.GetComponentData<Edge>(entity);
            CaptureCollisionEntity(text, edge.m_Start, visited, depth + 1);
            CaptureCollisionEntity(text, edge.m_End, visited, depth + 1);
        }
        if (EntityManager.HasBuffer<Game.Objects.SubObject>(entity))
            foreach (var child in EntityManager.GetBuffer<Game.Objects.SubObject>(entity, true))
            {
                text.Append(" SubObjectLink=" + entity + "->" + child.m_SubObject + ";");
                CaptureCollisionEntity(text, child.m_SubObject, visited, depth + 1);
            }
        if (EntityManager.HasBuffer<ConnectedEdge>(entity))
            foreach (var edge in EntityManager.GetBuffer<ConnectedEdge>(entity, true))
            {
                text.Append(" ConnectedEdgeLink=" + entity + "->" + edge.m_Edge + ";");
                CaptureCollisionEntity(text, edge.m_Edge, visited, depth + 1);
            }
    }

    // Unity's serializer omits Entity, Segment and CompositionFlags fields without
    // Serializable attributes. These unmanaged ECS records still contain the evidence.
    private static string CollisionDiagnosticValue(object value)
    {
        if (value is Entity entity) return "{\"Index\":" + entity.Index + ",\"Version\":" + entity.Version + "}";
        var type = value.GetType();
        if (type.IsEnum) return Convert.ToString(Convert.ChangeType(value, Enum.GetUnderlyingType(type)), System.Globalization.CultureInfo.InvariantCulture)!;
        if (value is bool flag) return flag ? "true" : "false";
        if (value is float single) return single.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (value is double number) return number.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (type.IsPrimitive) return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!;
        var result = new StringBuilder("{");
        foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            if (result.Length > 1) result.Append(',');
            result.Append('"').Append(field.Name).Append("\":").Append(CollisionDiagnosticValue(field.GetValue(value)!));
        }
        return result.Append('}').ToString();
    }
}
