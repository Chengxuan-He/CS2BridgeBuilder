using System;
using System.Collections.Generic;
using Game.Prefabs;
using Unity.Entities;

namespace BridgeBuilder.Bridges;

// Resolve third-party road dependencies at the native consumer boundary. Optional
// prefab references and sections not selected by the game are not lane records.
internal sealed class NetworkLaneInputs
{
    private readonly EntityManager _manager;
    private readonly bool _includeAuxiliary;
    private readonly HashSet<(Entity Lane, LaneFlags Extra)> _visited = new();
    private readonly HashSet<Entity> _networks = new();
    private readonly Stack<(Entity Lane, LaneFlags Extra)> _pending = new();

    internal NetworkLaneInputs(EntityManager manager, bool includeAuxiliary = true)
    {
        _manager = manager;
        _includeAuxiliary = includeAuxiliary;
    }

    internal static void RequireNetwork(EntityManager manager, Entity entity, string owner)
    {
        if (entity == Entity.Null || !manager.Exists(entity) || !manager.HasComponent<PrefabData>(entity) ||
            !manager.HasComponent<NetData>(entity) || !manager.HasComponent<NetGeometryData>(entity) ||
            !manager.HasBuffer<NetGeometrySection>(entity) || !manager.HasBuffer<NetGeometryEdgeState>(entity) ||
            !manager.HasBuffer<NetGeometryNodeState>(entity))
            throw new InvalidOperationException($"{owner}: incomplete native network prefab {entity}.");
        var net = manager.GetComponentData<NetData>(entity);
        var geometry = manager.GetComponentData<NetGeometryData>(entity);
        if (!net.m_NodeArchetype.Valid || !net.m_EdgeArchetype.Valid ||
            !geometry.m_NodeCompositionArchetype.Valid || !geometry.m_EdgeCompositionArchetype.Valid)
            throw new InvalidOperationException($"{owner}: network {entity} has no initialized native archetypes.");
    }

    internal static void RequirePiece(EntityManager manager, Entity entity)
    {
        if (entity == Entity.Null || !manager.Exists(entity) || !manager.HasComponent<NetPieceData>(entity))
            throw new InvalidOperationException($"Network piece {entity} has no native NetPieceData.");
    }

    internal static void RequireLane(EntityManager manager, Entity lane, string owner)
    {
        if (lane == Entity.Null || !manager.Exists(lane) || !manager.HasComponent<NetLaneData>(lane))
            throw new InvalidOperationException($"{owner}: lane {lane} has no native NetLaneData.");
    }

    internal void Composition(Entity composition)
    {
        Require<PrefabRef>(composition);
        var prefab = _manager.GetComponentData<PrefabRef>(composition).m_Prefab;
        if (_networks.Add(prefab))
        {
            RequireNetwork(_manager, prefab, "composition");
            if (_manager.HasBuffer<DefaultNetLane>(prefab))
                foreach (var lane in _manager.GetBuffer<DefaultNetLane>(prefab, true))
                    if ((lane.m_Flags & (LaneFlags.Utility | LaneFlags.Pedestrian)) != 0)
                        Resolve(lane.m_Lane, lane.m_Flags);
        }
        if (_manager.HasComponent<RoadComposition>(composition)) Require<RoadData>(prefab);
        if (_manager.HasComponent<TrackComposition>(composition)) Require<TrackData>(prefab);
        if (_manager.HasComponent<WaterwayComposition>(composition)) Require<WaterwayData>(prefab);
        if (_manager.HasComponent<PathwayComposition>(composition)) Require<PathwayData>(prefab);
        if (_manager.HasComponent<TaxiwayComposition>(composition)) Require<TaxiwayData>(prefab);

        bool edge = _manager.HasBuffer<NetCompositionLane>(composition);
        bool crossings = _manager.HasBuffer<NetCompositionCrosswalk>(composition);
        foreach (var piece in _manager.GetBuffer<NetCompositionPiece>(composition, true))
        {
            RequirePiece(_manager, piece.m_Piece);
            bool crosswalk = crossings && (piece.m_PieceFlags & NetPieceFlags.Surface) != 0 &&
                _manager.HasComponent<NetCrosswalkData>(piece.m_Piece);
            if (edge || crosswalk) PieceLanes(piece);
            if (crosswalk)
            {
                // Native crosswalk aggregation uses Entity.Null for an empty span.
                var lane = _manager.GetComponentData<NetCrosswalkData>(piece.m_Piece).m_Lane;
                if (lane != Entity.Null) Resolve(lane, 0);
            }
        }
    }

    internal void PieceLanes(NetCompositionPiece piece)
    {
        if (!_manager.HasBuffer<NetPieceLane>(piece.m_Piece)) return;
        var lanes = _manager.GetBuffer<NetPieceLane>(piece.m_Piece, true);
        for (int i = 0; i < lanes.Length; i++)
        {
            try { Resolve(lanes[i].m_Lane, lanes[i].m_ExtraFlags); }
            catch (InvalidOperationException error)
            {
                throw new InvalidOperationException($"Section {piece.m_SectionIndex}, piece {piece.m_Piece}, " +
                    $"NetPieceLane[{i}]: {error.Message}", error);
            }
        }
    }

    // Native AddCompositionLanes determines which groups need a master. Only
    // a combined road/track master unconditionally replaces the track prefab.
    internal void EdgeLane(NetCompositionLane lane)
    {
        const LaneFlags combined = LaneFlags.Master | LaneFlags.Road | LaneFlags.Track;
        if ((lane.m_Flags & combined) != combined) return;
        Require<CarLaneData>(lane.m_Lane);
        var replacement = _manager.GetComponentData<CarLaneData>(lane.m_Lane).m_NotTrackLanePrefab;
        RequireLane(_manager, replacement, "combined road/track master");
        Resolve(replacement, 0);
    }

    private void Require<T>(Entity entity) where T : unmanaged, IComponentData
    {
        if (entity == Entity.Null || !_manager.Exists(entity) || !_manager.HasComponent<T>(entity))
            throw new InvalidOperationException($"Native network dependency {entity} is missing {typeof(T).Name}.");
    }

    private void Resolve(Entity first, LaneFlags extra)
    {
        _pending.Push((first, extra));
        while (_pending.Count != 0)
        {
            var entry = _pending.Pop();
            if (!_visited.Add(entry)) continue;
            var lane = entry.Lane;
            RequireLane(_manager, lane, "network");
            Require<NetLaneArchetypeData>(lane);
            var archetypes = _manager.GetComponentData<NetLaneArchetypeData>(lane);
            if (!archetypes.m_LaneArchetype.Valid || !archetypes.m_EdgeLaneArchetype.Valid ||
                !archetypes.m_NodeLaneArchetype.Valid || !archetypes.m_EdgeMasterArchetype.Valid ||
                !archetypes.m_EdgeSlaveArchetype.Valid || !archetypes.m_NodeMasterArchetype.Valid ||
                !archetypes.m_NodeSlaveArchetype.Valid)
                throw new InvalidOperationException($"Lane {lane} lacks initialized native lane archetypes.");
            var flags = _manager.GetComponentData<NetLaneData>(lane).m_Flags | entry.Extra;
            if ((flags & LaneFlags.Road) != 0)
            {
                Require<CarLaneData>(lane);
                var car = _manager.GetComponentData<CarLaneData>(lane);
                if ((flags & LaneFlags.Track) != 0 && car.m_NotTrackLanePrefab != Entity.Null)
                    _pending.Push((car.m_NotTrackLanePrefab, 0));
                if ((flags & LaneFlags.PublicOnly) != 0 && car.m_NotBusLanePrefab != Entity.Null)
                    _pending.Push((car.m_NotBusLanePrefab, 0));
            }
            if ((flags & LaneFlags.Track) != 0) Require<TrackLaneData>(lane);
            if ((flags & LaneFlags.Parking) != 0) Require<ParkingLaneData>(lane);
            if ((flags & LaneFlags.Pedestrian) != 0)
            {
                Require<PedestrianLaneData>(lane);
                var road = _manager.GetComponentData<PedestrianLaneData>(lane).m_NotWalkLanePrefab;
                if (road != Entity.Null) _pending.Push((road, 0));
            }
            if ((flags & LaneFlags.Utility) != 0)
            {
                Require<UtilityLaneData>(lane);
                var utility = _manager.GetComponentData<UtilityLaneData>(lane);
                Connection(utility.m_LocalConnectionPrefab);
                Connection(utility.m_LocalConnectionPrefab2);
            }
            if (_includeAuxiliary && (flags & LaneFlags.HasAuxiliary) != 0)
            {
                if (!_manager.HasBuffer<AuxiliaryNetLane>(lane))
                    throw new InvalidOperationException($"Lane {lane} is missing its AuxiliaryNetLane buffer.");
                foreach (var auxiliary in _manager.GetBuffer<AuxiliaryNetLane>(lane, true))
                    _pending.Push((auxiliary.m_Prefab, auxiliary.m_Flags));
            }
            if (_manager.HasBuffer<SecondaryNetLane>(lane))
                foreach (var secondary in _manager.GetBuffer<SecondaryNetLane>(lane, true))
                {
                    Require<SecondaryLaneData>(secondary.m_Lane);
                    _pending.Push((secondary.m_Lane, 0));
                }
            if (_manager.HasBuffer<PlaceholderObjectElement>(lane))
                foreach (var replacement in _manager.GetBuffer<PlaceholderObjectElement>(lane, true))
                {
                    Require<SpawnableObjectData>(replacement.m_Object);
                    _pending.Push((replacement.m_Object, 0));
                }
        }
    }

    // GetConnectionLanePrefab only considers candidates with utility metadata.
    private void Connection(Entity lane)
    {
        if (lane != Entity.Null && _manager.Exists(lane) && _manager.HasComponent<UtilityLaneData>(lane))
            _pending.Push((lane, 0));
    }
}
