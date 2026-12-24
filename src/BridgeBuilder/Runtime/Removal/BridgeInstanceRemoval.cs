using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using SubNet = Game.Net.SubNet;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;

namespace BridgeBuilder.Runtime;

/// <summary>Collect placed networks and their private attachments, never composition caches.</summary>
internal sealed class BridgeInstanceRemoval
{
    internal readonly HashSet<Entity> DeletedEntities = new();
    internal readonly HashSet<Entity> UpdatedEntities = new();
    private readonly Dictionary<Entity, List<Entity>> _survivingEdges = new();
    private readonly Dictionary<Entity, Entity> _survivingNodePrefabs = new();
    private readonly List<(Entity Node, ComponentType Type, bool Add)> _nodeChanges = new();
    // Native SubObjectSystem owns child deletion. These entities are observations,
    // never additional deletion targets, and only live for the confirmed plan.
    private readonly HashSet<Entity> _children = new();
    private readonly HashSet<Entity> _retainedAnchors = new();
    private readonly HashSet<Entity> _transferred = new();
    // Capture per-instance provenance before the original edge disappears and a
    // junction changes prefab. Updated neighbouring roads never enter this map.
    private readonly Dictionary<Entity, Entity> _instanceNetworks = new();
    private readonly Dictionary<Entity, HashSet<Entity>> _junctionOrigins = new();
    private System.Func<Entity, Entity, bool>? _privateObject;
    private readonly Dictionary<Entity, (Entity Network, Entity Host, Entity Prefab)> _attachments = new();
    private readonly Dictionary<Entity, Entity> _edgeOwners = new();
    private readonly HashSet<Entity> _nativeNetworks = new();
    private readonly HashSet<Entity> _sharedConnections = new();
    private string? _attachmentError;
    private bool _applied;
    private readonly HashSet<Entity> _targetPrefabs = new();
    private readonly HashSet<Entity> _appliedUpdates = new();

    internal static bool HasPlacedReferences(EntityManager manager, HashSet<Entity> prefabs)
        => CountPlacedReferences(manager, prefabs) != 0;

    internal static int CountPlacedReferences(EntityManager manager, HashSet<Entity> prefabs)
    {
        var count = 0;
        using var query = manager.CreateEntityQuery(NetworkQuery());
        using var entities = query.ToEntityArray(Allocator.Temp);
        foreach (var entity in entities)
            if (prefabs.Contains(manager.GetComponentData<PrefabRef>(entity).m_Prefab)) count++;
        return count;
    }

    internal static HashSet<Entity> PlacedPrefabs(EntityManager manager, bool includeDeleted = false)
    {
        using var query = manager.CreateEntityQuery(NetworkQuery());
        using var entities = query.ToEntityArray(Allocator.Temp);
        var placed = new HashSet<Entity>();
        foreach (var entity in entities)
            if (includeDeleted || !manager.HasComponent<Deleted>(entity))
                placed.Add(manager.GetComponentData<PrefabRef>(entity).m_Prefab);
        return placed;
    }

    private static EntityQueryDesc NetworkQuery() => new()
    {
        All = new[] { ComponentType.ReadOnly<PrefabRef>() },
        Any = new[] { ComponentType.ReadOnly<Edge>(), ComponentType.ReadOnly<Node>() },
        None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<PrefabData>(),
            ComponentType.ReadOnly<NetCompositionData>() },
    };

    internal static BridgeInstanceRemoval Collect(EntityManager manager, HashSet<Entity> prefabs,
        System.Func<Entity, Entity, bool>? privateObject = null)
    {
        try { return CollectCore(manager, prefabs, privateObject); }
        catch (System.Exception error)
        {
            // Never authorize a partially collected graph.
            return new BridgeInstanceRemoval { _attachmentError = error.ToString() };
        }
    }

    private static BridgeInstanceRemoval CollectCore(EntityManager manager, HashSet<Entity> prefabs,
        System.Func<Entity, Entity, bool>? privateObject)
    {
        var plan = new BridgeInstanceRemoval { _privateObject = privateObject };
        plan._targetPrefabs.UnionWith(prefabs);
        var nodes = new HashSet<Entity>();
        // CompositionSelectSystem.CreateComposition also writes PrefabRef(roadPrefab).
        // A query for PrefabRef alone includes those shared render/composition entities!
        using var query = manager.CreateEntityQuery(NetworkQuery());
        using var entities = query.ToEntityArray(Allocator.Temp);
        foreach (var entity in entities)
        {
            if (!prefabs.Contains(manager.GetComponentData<PrefabRef>(entity).m_Prefab)) continue;
            if (manager.HasComponent<Edge>(entity))
            {
                plan.DeletedEntities.Add(entity);
                var edge = manager.GetComponentData<Edge>(entity);
                nodes.Add(edge.m_Start);
                nodes.Add(edge.m_End);
            }
            else nodes.Add(entity);
        }

        // ConnectedEdge can lag a just-placed edge. Also index real endpoints so a
        // missing/stale buffer cannot turn a shared junction into an orphan.
        if (nodes.Count == 0) return plan;
        void Connect(Entity node, Entity edge)
        {
            if (!nodes.Contains(node) || plan.DeletedEntities.Contains(edge) || !manager.Exists(edge)
                || manager.HasComponent<Deleted>(edge) || manager.HasComponent<Temp>(edge)
                || manager.HasComponent<PrefabData>(edge) || manager.HasComponent<NetCompositionData>(edge)
                || !Connects(manager, edge, node)) return;
            if (!plan._survivingEdges.TryGetValue(node, out var list))
                plan._survivingEdges[node] = list = new List<Entity>();
            if (!list.Contains(edge)) list.Add(edge);
        }
        // GenerateNodesSystem.FindNodePrefab keeps the first connected edge on a priority tie.
        foreach (var node in nodes)
            if (manager.Exists(node) && manager.HasBuffer<ConnectedEdge>(node))
                foreach (var connection in manager.GetBuffer<ConnectedEdge>(node, true))
                    Connect(node, connection.m_Edge);
        foreach (var entity in entities)
        {
            if (!manager.HasComponent<Edge>(entity)) continue;
            var edge = manager.GetComponentData<Edge>(entity);
            Connect(edge.m_Start, entity);
            Connect(edge.m_End, entity);
        }
        foreach (var node in nodes)
        {
            if (!manager.Exists(node) || !manager.HasComponent<Node>(node)
                || manager.HasComponent<Temp>(node) || manager.HasComponent<PrefabData>(node)
                || manager.HasComponent<NetCompositionData>(node)) continue;
            if (plan._survivingEdges.TryGetValue(node, out var connections))
            {
                plan.UpdatedEntities.Add(node);
                plan.UpdatedEntities.UnionWith(connections);
            }
            else if (manager.HasComponent<PrefabRef>(node)
                && prefabs.Contains(manager.GetComponentData<PrefabRef>(node).m_Prefab))
                plan.DeletedEntities.Add(node);
            else plan.UpdatedEntities.Add(node);
        }
        if (plan.ReadAttachments(manager, plan._attachments, plan._edgeOwners, out var error))
            plan.DeletedEntities.UnionWith(plan._attachments.Keys);
        else plan._attachmentError = error;
        return plan;
    }

    // Follow only reciprocal ownership from confirmed instances. Rebuild this
    // snapshot before mutation so a changed host cannot inherit earlier consent.
    private bool ReadAttachments(EntityManager manager,
        Dictionary<Entity, (Entity Network, Entity Host, Entity Prefab)> links,
        Dictionary<Entity, Entity> edgeOwners, out string reason)
    {
        reason = string.Empty;
        if (_privateObject == null) return true;
        var pending = new Queue<(Entity Entity, Entity Network, Entity RequiredEnd)>();
        var courses = new Dictionary<Entity, (Entity Owner, Entity End)>();
        var checkedOwners = new Dictionary<Entity, HashSet<Entity>>();
        foreach (var target in DeletedEntities)
        {
            if (_attachments.ContainsKey(target) || !HasInitializedPrefab(manager, target)) continue;
            var network = manager.GetComponentData<PrefabRef>(target).m_Prefab;
            if (manager.HasBuffer<Game.Buildings.InstalledUpgrade>(target))
                pending.Enqueue((target, network, Entity.Null));
            if (!manager.HasComponent<Edge>(target)) continue;
            if (!courses.TryGetValue(network, out var course))
            {
                if (manager.HasBuffer<Game.Prefabs.SubObject>(network))
                    foreach (var slot in manager.GetBuffer<Game.Prefabs.SubObject>(network, true))
                    {
                        if ((slot.m_Flags & SubObjectFlags.MakeOwner) != 0)
                            course.Owner = slot.m_Prefab;
                        else if ((slot.m_Flags & SubObjectFlags.EndPlacement) != 0)
                            course.End = slot.m_Prefab;
                    }
                courses.Add(network, course);
            }
            var owner = manager.HasComponent<Owner>(target)
                ? manager.GetComponentData<Owner>(target).m_Owner : Entity.Null;
            if (owner != Entity.Null) edgeOwners.Add(target, owner);
            if (course.Owner != Entity.Null && (!manager.Exists(owner) || !HasInitializedPrefab(manager, owner)
                || manager.GetComponentData<PrefabRef>(owner).m_Prefab != course.Owner))
            {
                reason = $"Missing or conflicting course owner for {target}.";
                return false;
            }
            // An external host can own the selected network without belonging to it.
            if (owner == Entity.Null || (DeletedEntities.Contains(owner) && !_attachments.ContainsKey(owner))) continue;
            if (!manager.Exists(owner))
            {
                reason = $"Missing owner of edge {target}.";
                return false;
            }
            if (!_privateObject(network, owner))
            {
                if (!_privateObject(Entity.Null, owner)) continue;
                reason = $"Conflicting private owner of edge {target}.";
                return false;
            }
            if (!checkedOwners.TryGetValue(owner, out var members))
            {
                if (!LiveAttachment(manager, owner) || !manager.HasBuffer<SubNet>(owner))
                {
                    reason = $"Missing reciprocal network owner for {target}.";
                    return false;
                }
                members = new HashSet<Entity>();
                foreach (var entry in manager.GetBuffer<SubNet>(owner, true)) members.Add(entry.m_SubNet);
                checkedOwners.Add(owner, members);
                links.Add(owner, (network, Entity.Null, manager.GetComponentData<PrefabRef>(owner).m_Prefab));
                pending.Enqueue((owner, network, course.Owner == Entity.Null ? Entity.Null : course.End));
            }
            if (!members.Contains(target) || links[owner].Network != network)
            {
                reason = $"Unconfirmed owner {owner} for network edge {target}.";
                return false;
            }
        }
        while (pending.Count != 0)
        {
            var (host, network, requiredEnd) = pending.Dequeue();
            if (manager.HasBuffer<Game.Buildings.InstalledUpgrade>(host))
            {
                foreach (var entry in manager.GetBuffer<Game.Buildings.InstalledUpgrade>(host, true))
                {
                    var child = entry.m_Upgrade;
                    if (!LiveAttachment(manager, child) || !manager.HasComponent<Game.Buildings.ServiceUpgrade>(child)
                        || !manager.HasComponent<Owner>(child) || manager.GetComponentData<Owner>(child).m_Owner != host
                        || !_privateObject(network, child) || links.ContainsKey(child))
                    {
                        reason = $"Unconfirmed installed upgrade {child} on {host}.";
                        return false;
                    }
                    var prefab = manager.GetComponentData<PrefabRef>(child).m_Prefab;
                    if (prefab == requiredEnd) requiredEnd = Entity.Null;
                    links.Add(child, (network, host, prefab));
                    pending.Enqueue((child, network, Entity.Null));
                }
            }
            if (requiredEnd != Entity.Null)
            {
                reason = $"Missing required endpoint on {host}.";
                return false;
            }
        }
        return true;
    }

    private static bool LiveAttachment(EntityManager manager, Entity entity) =>
        manager.Exists(entity) && HasInitializedPrefab(manager, entity)
        && !manager.HasComponent<Temp>(entity) && !manager.HasComponent<PrefabData>(entity)
        && !manager.HasComponent<NetCompositionData>(entity)
        && !manager.HasComponent<Edge>(entity) && !manager.HasComponent<Node>(entity);

    private bool ConfirmAttachments(EntityManager manager, out string reason)
    {
        var current = new Dictionary<Entity, (Entity Network, Entity Host, Entity Prefab)>();
        var owners = new Dictionary<Entity, Entity>();
        if (!ReadAttachments(manager, current, owners, out reason)) return false;
        reason = "Attachment ownership changed during removal.";
        if (current.Count != _attachments.Count || owners.Count != _edgeOwners.Count) return false;
        foreach (var edge in owners)
            if (!_edgeOwners.TryGetValue(edge.Key, out var owner) || owner != edge.Value) return false;
        foreach (var pair in current)
            if (!_attachments.TryGetValue(pair.Key, out var existing) || !existing.Equals(pair.Value)) return false;
        reason = string.Empty;
        return true;
    }

    private static bool Initialized(EntityManager manager, Entity prefab) =>
        manager.Exists(prefab) && manager.HasComponent<PrefabData>(prefab)
        && !manager.HasComponent<Deleted>(prefab) && !manager.HasComponent<Created>(prefab)
        && !manager.HasComponent<Updated>(prefab) && manager.GetComponentData<PrefabData>(prefab).m_Index >= 0;

    private static bool TryNodeData(EntityManager manager, Entity prefab, out NetData data)
    {
        data = default;
        if (!Initialized(manager, prefab) || !manager.IsComponentEnabled<PrefabData>(prefab)
            || !manager.HasComponent<NetData>(prefab)) return false;
        data = manager.GetComponentData<NetData>(prefab);
        return data.m_NodeArchetype.Valid;
    }

    // ApplyNetSystem synchronizes node kinds while applying a Temp network. Marking an
    // existing node Updated alone does not do that. Keep the live entity and its buffers,
    // custom components, utility connections and any state shared by the two node kinds.
    private static readonly ComponentType[] NodeTypes =
    {
        ComponentType.ReadWrite<Road>(), ComponentType.ReadWrite<Waterway>(),
        ComponentType.ReadWrite<TrainTrack>(), ComponentType.ReadWrite<TramTrack>(),
        ComponentType.ReadWrite<SubwayTrack>(), ComponentType.ReadWrite<Game.Net.Marker>(),
        ComponentType.ReadWrite<LandValue>(), ComponentType.ReadWrite<Game.Net.Pollution>(),
        ComponentType.ReadWrite<NetCondition>(), ComponentType.ReadWrite<Game.Objects.Surface>()
    };

    private bool TryPlanNodeChange(EntityManager manager, Entity node)
    {
        if (!_survivingEdges.TryGetValue(node, out var edges)) return false;
        Entity replacement = Entity.Null;
        NetData target = default;
        float priority = float.MinValue;
        foreach (var edge in edges)
        {
            if (!manager.Exists(edge) || manager.HasComponent<Deleted>(edge)
                || manager.HasComponent<Temp>(edge) || !Connects(manager, edge, node)
                || !manager.HasComponent<PrefabRef>(edge) || RetiringOwner(manager, edge)) return false;
            var prefab = manager.GetComponentData<PrefabRef>(edge).m_Prefab;
            if (_targetPrefabs.Contains(prefab) || !TryNodeData(manager, prefab, out var data)) return false;
            if (data.m_NodePriority > priority)
            {
                replacement = prefab;
                target = data;
                priority = data.m_NodePriority;
            }
        }
        if (replacement == Entity.Null) return false;
        using var types = target.m_NodeArchetype.GetComponentTypes(Allocator.Temp);
        if (!types.Contains(ComponentType.ReadWrite<Node>())) return false;
        _survivingNodePrefabs[node] = replacement;
        bool keepRoad = manager.HasComponent<Road>(node) && types.Contains(ComponentType.ReadWrite<Road>());
        foreach (var type in NodeTypes)
        {
            var required = types.Contains(type);
            // Road junctions can also carry lane-derived rail tags absent from the prefab.
            // LaneReferencesSystem updates those once the surviving lanes are rebuilt.
            if (keepRoad && !required && (type == ComponentType.ReadWrite<TrainTrack>()
                || type == ComponentType.ReadWrite<TramTrack>())) continue;
            if (required != manager.HasComponent(node, type))
                _nodeChanges.Add((node, type, required));
        }
        return true;
    }

    internal bool CanApply(EntityManager manager, out string reason)
    {
        try { return CheckGraph(manager, out reason); }
        catch (System.Exception error) { reason = error.ToString(); return false; }
    }

    private bool CheckGraph(EntityManager manager, out string reason)
    {
        if (_applied) { reason = string.Empty; return true; }
        if (_attachmentError != null) { reason = _attachmentError; return false; }
        if (!ConfirmAttachments(manager, out reason)) return false;
        _nativeNetworks.Clear();
        _sharedConnections.Clear();
        _survivingNodePrefabs.Clear();
        _nodeChanges.Clear();
        _children.Clear();
        _retainedAnchors.Clear();
        _transferred.Clear();
        _instanceNetworks.Clear();
        _junctionOrigins.Clear();
        foreach (var target in DeletedEntities)
            if (!_attachments.ContainsKey(target) && (!ReadableNetwork(manager, target)
                || !_targetPrefabs.Contains(manager.GetComponentData<PrefabRef>(target).m_Prefab)))
            {
                reason = $"Cannot delete {target} with incomplete native network references.";
                return false;
            }
        foreach (var node in UpdatedEntities)
        {
            if (!ReadableNetwork(manager, node) || manager.HasComponent<Deleted>(node))
            {
                reason = $"Cannot update {node} with incomplete native network references.";
                return false;
            }
            _retainedAnchors.Add(node);
            if (!manager.HasComponent<Node>(node))
            {
                if (!RetiringOwner(manager, node)) continue;
                reason = $"A surviving edge {node} is still owned by a retiring network.";
                return false;
            }
            if (!manager.HasComponent<PrefabRef>(node)
                || !_targetPrefabs.Contains(manager.GetComponentData<PrefabRef>(node).m_Prefab)) continue;
            // A missing neighbouring road cannot take over this shared junction. Do not
            // delete half a bridge and then wait forever for this protected reference.
            if (TryPlanNodeChange(manager, node)) continue;
            reason = $"Shared junction {node} cannot transfer to an initialized surviving network. "
                + "Restore missing network dependencies first.";
            return false;
        }
        return ConfirmSubNetworks(manager, out reason) && CheckObjectLinks(manager, out reason);
    }

    // Native SubElementDeleteSystem consumes the parent's buffer. Observe its
    // exclusive children, but leave shared nodes to native ownership handoff.
    private bool ConfirmSubNetworks(EntityManager manager, out string reason)
    {
        reason = string.Empty;
        var nodes = new HashSet<Entity>();
        foreach (var parent in DeletedEntities)
        {
            if (!manager.HasBuffer<SubNet>(parent)) continue;
            foreach (var entry in manager.GetBuffer<SubNet>(parent, true))
            {
                var child = entry.m_SubNet;
                if (_attachments.ContainsKey(parent) && manager.HasComponent<Edge>(child)
                    && (!manager.HasComponent<Owner>(child) || manager.GetComponentData<Owner>(child).m_Owner != parent))
                {
                    reason = $"Subnetwork {child} does not belong to {parent}.";
                    return false;
                }
                bool retiring = DeletedEntities.Contains(child) || manager.HasComponent<Deleted>(child);
                if ((retiring || _retainedAnchors.Contains(child))
                    && SafeSubNetConnections(manager, child, retiring)) continue;
                if (!retiring && !_retainedAnchors.Contains(child)
                    && manager.Exists(child) && !manager.HasComponent<Temp>(child)
                    && !manager.HasComponent<PrefabData>(child) && !manager.HasComponent<NetCompositionData>(child)
                    && manager.HasComponent<Owner>(child) && manager.GetComponentData<Owner>(child).m_Owner == parent
                    && ReadableNetwork(manager, child))
                {
                    if (manager.HasComponent<Edge>(child))
                    {
                        var origin = _attachments.TryGetValue(parent, out var link)
                            ? link.Network : manager.GetComponentData<PrefabRef>(parent).m_Prefab;
                        if (_privateObject?.Invoke(Entity.Null, child) == true && !_privateObject(origin, child))
                        {
                            reason = $"Conflicting private subnetwork {child} on {parent}.";
                            return false;
                        }
                        _nativeNetworks.Add(child);
                        continue;
                    }
                    nodes.Add(child);
                    if (SafeSubNetConnections(manager, child, true))
                    {
                        _nativeNetworks.Add(child);
                        continue;
                    }
                    if (SafeSubNetConnections(manager, child, false))
                    {
                        _sharedConnections.Add(child);
                        continue;
                    }
                }
                reason = $"Retiring parent {parent} still lists an unprotected subnetwork {child}.";
                return false;
            }
        }
        if (nodes.Count == 0) return true;
        using var query = manager.CreateEntityQuery(NetworkQuery());
        using var entities = query.ToEntityArray(Allocator.Temp);
        foreach (var edge in entities)
        {
            if (!manager.HasComponent<Edge>(edge) || manager.HasComponent<Deleted>(edge)
                || DeletedEntities.Contains(edge) || _nativeNetworks.Contains(edge)) continue;
            var endpoints = manager.GetComponentData<Edge>(edge);
            if (MissingConnection(endpoints.m_Start, edge) || MissingConnection(endpoints.m_End, edge))
            {
                reason = $"Unconfirmed auxiliary network connection on {edge}.";
                return false;
            }
        }
        return true;

        bool MissingConnection(Entity node, Entity edge)
        {
            if (!nodes.Contains(node)) return false;
            if (_nativeNetworks.Contains(node)) return true;
            foreach (var link in manager.GetBuffer<ConnectedEdge>(node, true))
                if (link.m_Edge == edge) return false;
            return true;
        }
    }

    // ReferencesSystem indexes these buffers on Updated/Deleted edges and deleted
    // nodes. Composition selection also reads the retained node's remaining edges.
    private static bool ReadableNode(EntityManager manager, Entity node) =>
        manager.Exists(node) && manager.HasComponent<Node>(node) && manager.HasBuffer<ConnectedEdge>(node);

    private static bool ReadableNetwork(EntityManager manager, Entity target)
    {
        if (!manager.Exists(target) || !HasInitializedPrefab(manager, target)) return false;
        if (manager.HasComponent<Edge>(target))
        {
            if (!manager.HasBuffer<Game.Net.ConnectedNode>(target)) return false;
            var edge = manager.GetComponentData<Edge>(target);
            if (!ReadableNode(manager, edge.m_Start) || !ReadableNode(manager, edge.m_End)) return false;
            foreach (var entry in manager.GetBuffer<Game.Net.ConnectedNode>(target, true))
                if (!ReadableNode(manager, entry.m_Node)) return false;
            return true;
        }
        if (!ReadableNode(manager, target)) return false;
        foreach (var entry in manager.GetBuffer<ConnectedEdge>(target, true))
            if (!manager.Exists(entry.m_Edge) || !manager.HasComponent<Edge>(entry.m_Edge)
                || !manager.HasBuffer<Game.Net.ConnectedNode>(entry.m_Edge)) return false;
        return true;
    }

    private bool RetiringOwner(EntityManager manager, Entity entity)
    {
        if (!manager.HasComponent<Owner>(entity)) return false;
        var owner = manager.GetComponentData<Owner>(entity).m_Owner;
        return DeletedEntities.Contains(owner) || manager.HasComponent<Deleted>(owner);
    }

    private bool SafeSubNetConnections(EntityManager manager, Entity node, bool retiring)
    {
        if (!manager.Exists(node)) return false;
        if (!manager.HasBuffer<ConnectedEdge>(node)) return retiring;
        bool survives = false;
        foreach (var item in manager.GetBuffer<ConnectedEdge>(node, true))
        {
            var edge = item.m_Edge;
            if (!manager.Exists(edge)) return false;
            if (DeletedEntities.Contains(edge) || manager.HasComponent<Deleted>(edge)) continue;
            if (!manager.HasComponent<Edge>(edge)) return false;
            if (!manager.HasComponent<Temp>(edge) && !RetiringOwner(manager, edge)
                && Connects(manager, edge, node)) survives = true;
        }
        return retiring ? !survives : survives;
    }

    private bool Observed(Entity entity) =>
        DeletedEntities.Contains(entity) || _nativeNetworks.Contains(entity) || _children.Contains(entity) || _retainedAnchors.Contains(entity);

    private static bool StructuralObject(EntityManager manager, Entity entity) =>
        manager.Exists(entity) && !manager.HasComponent<Temp>(entity)
        && !manager.HasComponent<PrefabData>(entity) && !manager.HasComponent<NetCompositionData>(entity)
        && (manager.HasComponent<Game.Objects.Static>(entity) || manager.HasComponent<Game.Objects.Pillar>(entity)
            || manager.HasComponent<Game.Objects.NetObject>(entity));

    private void CaptureNetworkRoots(EntityManager manager)
    {
        foreach (var entity in DeletedEntities)
        {
            var prefab = manager.GetComponentData<PrefabRef>(entity).m_Prefab;
            _instanceNetworks[entity] = _attachments.TryGetValue(entity, out var link) ? link.Network : prefab;
            if (manager.HasComponent<Node>(entity)) CaptureJunction(entity);
        }
        foreach (var node in _survivingNodePrefabs.Keys) CaptureJunction(node);

        void CaptureJunction(Entity node)
        {
            var original = manager.GetComponentData<PrefabRef>(node).m_Prefab;
            // A retiring node can outlive its last bridge edge. Preserve its own
            // origin before collecting additional reciprocal incident origins.
            if (_targetPrefabs.Contains(original)) _instanceNetworks[node] = original;
            var owner = manager.HasComponent<Owner>(node) ? manager.GetComponentData<Owner>(node).m_Owner : Entity.Null;
            if (owner != Entity.Null && (!DeletedEntities.Contains(owner) || !Connects(manager, owner, node))) return;
            // A node has one PrefabRef but every retiring incident edge can
            // contribute a support. Index reciprocal connections once per node.
            foreach (var link in manager.GetBuffer<ConnectedEdge>(node, true))
            {
                var edge = link.m_Edge;
                if (!DeletedEntities.Contains(edge) || !Connects(manager, edge, node)) continue;
                var origin = manager.GetComponentData<PrefabRef>(edge).m_Prefab;
                if (original != origin)
                {
                    if (!_junctionOrigins.TryGetValue(node, out var origins))
                        _junctionOrigins[node] = origins = new HashSet<Entity>();
                    origins.Add(origin);
                }
            }
        }
    }

    private Entity MatchingOrigin(Entity parent, Entity child)
    {
        if (_privateObject == null) return Entity.Null;
        if (_instanceNetworks.TryGetValue(parent, out var prefab) && _privateObject(prefab, child)) return prefab;
        if (_junctionOrigins.TryGetValue(parent, out var origins))
            foreach (var origin in origins)
                if (_privateObject(origin, child)) return origin;
        return Entity.Null;
    }

    private bool MatchesNetwork(Entity parent, Entity child) => MatchingOrigin(parent, child) != Entity.Null;

    private static bool ListsChild(EntityManager manager, Entity parent, Entity child)
    {
        if (!manager.HasBuffer<Game.Objects.SubObject>(parent)) return false;
        foreach (var entry in manager.GetBuffer<Game.Objects.SubObject>(parent, true))
            if (entry.m_SubObject == child) return true;
        return false;
    }

    private bool WatchChild(Entity parent, Entity child) =>
        DeletedEntities.Contains(parent) || _nativeNetworks.Contains(parent) || _children.Contains(parent) || MatchesNetwork(parent, child);

    private void RecordOrigin(EntityManager manager, Entity parent, Entity child, bool owned)
    {
        if (owned && _junctionOrigins.ContainsKey(parent))
        {
            var origin = MatchingOrigin(parent, child);
            if (origin != Entity.Null)
            {
                _instanceNetworks[child] = origin;
                return;
            }
        }
        if (!_instanceNetworks.TryGetValue(parent, out var prefab)) return;
        // A foreign support is a separate structure, even at a shared junction.
        // An ordinary intermediate anchor can still hold a private bridge part.
        if (owned || (!manager.HasComponent<Game.Objects.Pillar>(child)
            && !manager.HasComponent<Game.Objects.Attached>(child)))
            _instanceNetworks[child] = prefab;
    }

    private static bool HasInitializedPrefab(EntityManager manager, Entity entity) =>
        manager.HasComponent<PrefabRef>(entity)
        && Initialized(manager, manager.GetComponentData<PrefabRef>(entity).m_Prefab);

    // Attached objects enqueue a second owner for native SubObject processing.
    // A stale or cyclic owner chain must not reach the native job.
    private static bool ReadableAttachment(EntityManager manager, Entity owner)
    {
        var visited = new HashSet<Entity>();
        while (manager.HasComponent<Game.Objects.Object>(owner) && manager.HasComponent<Owner>(owner)
            && !manager.HasComponent<Game.Buildings.Building>(owner)
            && !manager.HasComponent<Game.Buildings.ServiceUpgrade>(owner))
        {
            if (!visited.Add(owner)) return false;
            owner = manager.GetComponentData<Owner>(owner).m_Owner;
        }
        return manager.Exists(owner) && manager.HasBuffer<Game.Objects.SubObject>(owner)
            && HasInitializedPrefab(manager, owner);
    }

    private bool MissingSupportOrigin(EntityManager manager, Entity node, Entity child)
    {
        if (_privateObject == null || !manager.HasComponent<Node>(node)) return false;
        // Only reached for mismatched private supports after reciprocal lookup.
        foreach (var edge in DeletedEntities)
            if (Connects(manager, edge, node)
                && _privateObject(manager.GetComponentData<PrefabRef>(edge).m_Prefab, child)) return true;
        return false;
    }

    private bool CheckObjectLinks(EntityManager manager, out string reason)
    {
        reason = string.Empty;
        if (DeletedEntities.Count == 0 && _retainedAnchors.Count == 0) return true;
        CaptureNetworkRoots(manager);
        var pending = new Stack<Entity>(DeletedEntities);
        foreach (var network in _nativeNetworks)
        {
            var owner = manager.GetComponentData<Owner>(network).m_Owner;
            _instanceNetworks[network] = _instanceNetworks[owner];
            pending.Push(network);
        }
        var otherConsumers = new HashSet<Entity>();
        foreach (var node in _retainedAnchors) pending.Push(node);
        while (pending.Count != 0)
        {
            var parent = pending.Pop();
            if (!manager.Exists(parent) || !manager.HasBuffer<Game.Objects.SubObject>(parent)) continue;
            foreach (var entry in manager.GetBuffer<Game.Objects.SubObject>(parent, true))
            {
                var child = entry.m_SubObject;
                if (_attachments.ContainsKey(child) || !StructuralObject(manager, child)) continue;
                var owner = manager.HasComponent<Owner>(child)
                    ? manager.GetComponentData<Owner>(child).m_Owner : Entity.Null;
                // Native jobs also read children of Updated, surviving networks.
                if (!manager.HasComponent<Game.Objects.Secondary>(child))
                {
                    if (owner == parent && !HasInitializedPrefab(manager, child))
                    {
                        reason = $"Subobject {child} lacks an initialized prefab.";
                        return false;
                    }
                    if (owner != parent && manager.HasComponent<Owner>(child)
                        && manager.HasComponent<Game.Objects.Attached>(child)
                        && manager.GetComponentData<Game.Objects.Attached>(child).m_Parent == parent
                        && !ReadableAttachment(manager, owner))
                    {
                        reason = $"Attached subobject {child} has an unreadable external owner.";
                        return false;
                    }
                }
                if (owner != parent)
                {
                    // An Attached object also appears in the parent's buffer. Its
                    // actual owner is authoritative and must keep its own object.
                    if (manager.Exists(owner))
                    {
                        if (manager.HasComponent<Game.Objects.Attached>(child)
                            && manager.GetComponentData<Game.Objects.Attached>(child).m_Parent == parent
                            && MatchesNetwork(parent, child)) otherConsumers.Add(child);
                        continue;
                    }
                    if (_retainedAnchors.Contains(parent)) continue;
                    if (owner == Entity.Null && manager.HasComponent<Game.Objects.Attached>(child)
                        && !manager.HasComponent<Game.Objects.Pillar>(child) && !MatchesNetwork(parent, child)) continue;
                    reason = $"Static subobject {child} of {parent} has no valid owner.";
                    return false;
                }
                // Reciprocal instance links on exclusive parents also cover
                // borrowed prefabs. Only retained anchors need an origin match.
                if (_instanceNetworks.ContainsKey(parent) && manager.HasComponent<Game.Objects.Pillar>(child)
                    && _privateObject?.Invoke(Entity.Null, child) == true && !MatchesNetwork(parent, child))
                {
                    if (DeletedEntities.Contains(parent) || _nativeNetworks.Contains(parent) || _children.Contains(parent))
                    {
                        if (MissingSupportOrigin(manager, parent, child))
                        {
                            reason = $"Missing reciprocal edge link for support {child} on {parent}.";
                            return false;
                        }
                    }
                    else
                    {
                        var support = manager.GetComponentData<PrefabRef>(child).m_Prefab;
                        reason = $"Private support {child} (prefab {support}) on retained anchor {parent} "
                            + $"does not match retiring prefab {_instanceNetworks[parent]} or its incident origins.";
                        return false;
                    }
                }
                var owned = WatchChild(parent, child);
                RecordOrigin(manager, parent, child, owned);
                if ((owned ? _children : _retainedAnchors).Add(child)) pending.Push(child);
            }
        }
        foreach (var child in otherConsumers)
        {
            var owner = manager.GetComponentData<Owner>(child).m_Owner;
            if (_children.Contains(child) && !(UpdatedEntities.Contains(owner) && manager.HasComponent<Edge>(owner)))
                continue;
            reason = $"A surviving owner still needs private subobject {child}.";
            return false;
        }
        var missing = InspectChildOwners(manager, preflight: true);
        if (missing == Entity.Null) return true;
        reason = $"Static subobject {missing} lacks its native owner's SubObject entry.";
        return false;
    }

    // Check forward links during the confirmed operation. A parent and several
    // siblings can all disappear in a single native pass. Capture every observed
    // branch before that happens, even when children precede parents in the query.
    private Entity InspectChildOwners(EntityManager manager, bool preflight)
    {
        if (DeletedEntities.Count == 0 && _retainedAnchors.Count == 0) return Entity.Null;
        using var query = manager.CreateEntityQuery(new EntityQueryDesc {
            All = new[] { ComponentType.ReadOnly<Owner>() },
            Any = new[] { ComponentType.ReadOnly<Game.Objects.Static>(), ComponentType.ReadOnly<Game.Objects.Pillar>(),
                ComponentType.ReadOnly<Game.Objects.NetObject>() },
            None = new[] { ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<PrefabData>(),
                ComponentType.ReadOnly<NetCompositionData>() }
        });
        using var entities = query.ToEntityArray(Allocator.Temp);
        using var owners = query.ToComponentDataArray<Owner>(Allocator.Temp);
        var chain = new Stack<Entity>();
        var visited = new HashSet<Entity>();
        var unrelated = new HashSet<Entity>();
        for (int i = 0; i < entities.Length; i++)
        {
            var child = entities[i];
            if (Observed(child)) continue;
            var parent = owners[i].m_Owner;
            chain.Clear();
            visited.Clear();
            while (!Observed(parent))
            {
                if (unrelated.Contains(parent) || !StructuralObject(manager, parent)
                    || !manager.HasComponent<Owner>(parent) || !visited.Add(parent)) break;
                chain.Push(child);
                child = parent;
                parent = manager.GetComponentData<Owner>(child).m_Owner;
            }
            if (!Observed(parent))
            {
                foreach (var item in visited) unrelated.Add(item);
                continue;
            }
            while (true)
            {
                // Never extend an instance's reach through an unconfirmed link on
                // a living shared anchor. A later pass can see its rebuilt buffer.
                if (!preflight && _retainedAnchors.Contains(parent)
                    && (_instanceNetworks.ContainsKey(parent) || _junctionOrigins.ContainsKey(parent))
                    && manager.Exists(parent) && !ListsChild(manager, parent, child)) break;
                var owned = WatchChild(parent, child);
                if (owned)
                {
                    if (preflight) return child;
                    _children.Add(child);
                }
                else _retainedAnchors.Add(child);
                RecordOrigin(manager, parent, child, owned);
                if (chain.Count == 0) break;
                parent = child;
                child = chain.Pop();
            }
        }
        return Entity.Null;
    }

    internal bool Apply(EntityManager manager, System.Action? beginMutation = null)
    {
        if (_applied) return true;
        if (!CanApply(manager, out _)) return false;
        if (UpdatedEntities.Count != 0 || DeletedEntities.Count != 0) beginMutation?.Invoke();
        _applied = true;
        // Collect first, mutate second: AddComponent invalidates DynamicBuffer enumerators.
        // Native sub-element/object/lane systems own cascading cleanup of these real edges/nodes.
        foreach (var change in _nodeChanges)
        {
            if (change.Add) manager.AddComponent(change.Node, change.Type);
            else manager.RemoveComponent(change.Node, change.Type);
        }
        foreach (var item in _survivingNodePrefabs)
            if (manager.Exists(item.Key) && !manager.HasComponent<Deleted>(item.Key)
                && manager.HasComponent<PrefabRef>(item.Key)
                && _targetPrefabs.Contains(manager.GetComponentData<PrefabRef>(item.Key).m_Prefab))
                manager.SetComponentData(item.Key, new PrefabRef { m_Prefab = item.Value });
        foreach (var entity in UpdatedEntities)
            if (manager.Exists(entity) && !manager.HasComponent<Deleted>(entity))
            {
                if (manager.HasComponent<Node>(entity) && manager.HasComponent<Owner>(entity)
                    && DeletedEntities.Contains(manager.GetComponentData<Owner>(entity).m_Owner))
                    manager.RemoveComponent<Owner>(entity);
                // Native cleanup consumes Updated. Re-adding it every frame continually
                // rebuilds surviving roads and their children while we wait for retirement.
                if (_appliedUpdates.Add(entity) && !manager.HasComponent<Updated>(entity))
                    manager.AddComponent<Updated>(entity);
            }
        foreach (var entity in DeletedEntities)
            if (manager.Exists(entity))
            {
                // Match SubElementDeleteSystem: deleted entities must not also be processed
                // as applied/created/updated geometry while awaiting native destruction.
                manager.RemoveComponent<Applied>(entity);
                manager.RemoveComponent<Created>(entity);
                manager.RemoveComponent<Updated>(entity);
                if (!manager.HasComponent<Deleted>(entity))
                    manager.AddComponent<Deleted>(entity);
            }
        return true;
    }

    private static bool Connects(EntityManager manager, Entity edge, Entity node)
    {
        if (!manager.HasComponent<Edge>(edge)) return false;
        var connection = manager.GetComponentData<Edge>(edge);
        return connection.m_Start == node || connection.m_End == node;
    }

    internal bool IsComplete(EntityManager manager, System.Predicate<Entity>? retiringAsset = null)
    {
        if (RemainingEntityCount(manager) != 0) return false;
        // A previous single-owner plan can join a later batch. Observed supports
        // may change prefab during a native handoff. Only these known instances
        // must now be independent of *all* owners in the current request.
        if (retiringAsset != null)
            foreach (var child in _transferred)
                if (retiringAsset(child)) return false;
        return true;
    }

    // Keep only versioned identities with a confirmed network origin, never a
    // second executable removal plan. One merged observation serves the world,
    // so native shutdown needs only a single walk of structural owner links.
    internal sealed class RetiredStructures
    {
        private readonly BridgeInstanceRemoval _links = new() { _applied = true };
        private readonly HashSet<(Entity Anchor, Entity Origin)> _previousAnchors = new();

        internal void Remember(BridgeInstanceRemoval completed)
        {
            foreach (var junction in completed._junctionOrigins)
                foreach (var origin in junction.Value)
                    _previousAnchors.Add((junction.Key, origin));
            foreach (var item in completed._instanceNetworks)
            {
                var entity = item.Key;
                // A surviving junction can be handed from A to B and then
                // to an ordinary road in two independent deletions.
                if (_links._retainedAnchors.Contains(entity)
                    && _links._instanceNetworks.TryGetValue(entity, out var previous) && previous != item.Value)
                    _previousAnchors.Add((entity, previous));
                _links._instanceNetworks[entity] = item.Value;
                if (completed.DeletedEntities.Contains(entity) || completed._nativeNetworks.Contains(entity)) _links.DeletedEntities.Add(entity);
                else if (completed._children.Contains(entity)) _links._children.Add(entity);
                else if (completed._retainedAnchors.Contains(entity)) _links._retainedAnchors.Add(entity);
            }
            _links._transferred.UnionWith(completed._transferred);
        }

        internal void Recheck(EntityManager manager, System.Func<Entity, Entity, bool> matchesNetwork,
            System.Action<Entity> retainNetwork, System.Action<Entity> checkTransferred)
        {
            if (_links._instanceNetworks.Count == 0 && _previousAnchors.Count == 0) return;
            _links._privateObject = matchesNetwork;
            _links.RemainingEntityCount(manager);
            foreach (var child in _links._children)
                if (manager.Exists(child) && _links._instanceNetworks.TryGetValue(child, out var network))
                    retainNetwork(network);
            foreach (var child in _links._transferred) checkTransferred(child);
            foreach (var (anchor, origin) in _previousAnchors)
            {
                if (!manager.Exists(anchor) || !manager.HasBuffer<Game.Objects.SubObject>(anchor)) continue;
                foreach (var entry in manager.GetBuffer<Game.Objects.SubObject>(anchor, true))
                {
                    var child = entry.m_SubObject;
                    if (StructuralObject(manager, child) && manager.HasComponent<Owner>(child)
                        && manager.GetComponentData<Owner>(child).m_Owner == anchor && matchesNetwork(origin, child))
                        retainNetwork(origin);
                }
            }
        }
    }

    // A native rebuild may reuse an entity for a different road. Require a
    // live receiver, its reverse link and an independent initialized prefab.
    private bool Transferred(EntityManager manager, Entity child)
    {
        if (_privateObject == null || manager.HasComponent<Deleted>(child)
            || !manager.HasComponent<Owner>(child)) return false;
        var owner = manager.GetComponentData<Owner>(child).m_Owner;
        if (DeletedEntities.Contains(owner) || _children.Contains(owner) || !manager.Exists(owner)
            || manager.HasComponent<Deleted>(owner) || manager.HasComponent<Temp>(owner)
            || !HasInitializedPrefab(manager, owner) || !HasInitializedPrefab(manager, child)
            || _targetPrefabs.Contains(manager.GetComponentData<PrefabRef>(owner).m_Prefab)
            || !_instanceNetworks.TryGetValue(child, out var network) || _privateObject(network, child)) return false;
        if (manager.HasComponent<Game.Objects.Attached>(child)
            && DeletedEntities.Contains(manager.GetComponentData<Game.Objects.Attached>(child).m_Parent)) return false;
        return ListsChild(manager, owner, child);
    }

    internal int RemainingEntityCount(EntityManager manager)
    {
        // A handoff during native rebuilding is provisional. Recheck it even
        // after an earlier poll drained, before classifying any late children.
        if (_transferred.Count != 0)
            _transferred.RemoveWhere(child =>
            {
                if (!manager.Exists(child)) return true;
                if (Transferred(manager, child)) return false;
                _retainedAnchors.Remove(child);
                _children.Add(child);
                return true;
            });
        if (_applied) InspectChildOwners(manager, preflight: false);
        var count = 0;
        foreach (var entity in DeletedEntities)
            if (manager.Exists(entity)) count++;
        foreach (var network in _nativeNetworks)
            if (manager.Exists(network)) count++;
        foreach (var node in _sharedConnections)
            if (manager.Exists(node) && RetiringOwner(manager, node)) count++;
        List<Entity>? transferred = null;
        foreach (var child in _children)
        {
            if (!manager.Exists(child)) continue;
            if (Transferred(manager, child)) (transferred ??= new List<Entity>()).Add(child);
            else count++;
        }
        if (transferred != null)
            foreach (var child in transferred)
            {
                _children.Remove(child);
                _retainedAnchors.Add(child);
                _transferred.Add(child);
            }
        return count;
    }
}
