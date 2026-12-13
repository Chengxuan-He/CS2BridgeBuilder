using System;
using System.Collections.Generic;
using BridgeBuilder.Bridges;
using Game.Prefabs;
using Unity.Entities;

// Only the game-facing accessors are faked. Reading an absent record without
// its guard throws a different exception and fails the test.
internal static class NativeLaneFixtures
{
    internal static void Run()
    {
        var manager = new EntityManager();
        Entity network = new(1), composition = new(2), piece = new(3), lane = new(4), other = new(5);
        var input = new NetCompositionPiece { m_Piece = piece, m_SectionIndex = 7, m_PieceFlags = NetPieceFlags.Surface };
        void Run() => new NetworkLaneInputs(manager).Composition(composition);
        int blocked = 0;
        void Reject(string expected)
        {
            try { Run(); }
            catch (InvalidOperationException e) when (e.Message.Contains(expected)) { blocked++; return; }
            throw new Exception("Expected rejection before native execution: " + expected);
        }
        void AddLane(Entity entity)
        {
            manager.Add(entity, new NetLaneData());
            manager.Add(entity, NetLaneArchetypeData.Ready);
        }
        manager.Add(composition, new PrefabRef { m_Prefab = network });
        manager.Buffer<NetCompositionPiece>(composition).Add(input);
        manager.Buffer<NetCompositionLane>(composition);
        Reject("network prefab");
        manager.Add(network, new PrefabData());
        manager.Add(network, new NetData { m_NodeArchetype = new(true), m_EdgeArchetype = new(true) });
        manager.Add(network, new NetGeometryData { m_EdgeCompositionArchetype = new(true), m_NodeCompositionArchetype = new(true) });
        manager.Buffer<NetGeometrySection>(network);
        manager.Buffer<NetGeometryEdgeState>(network);
        manager.Buffer<NetGeometryNodeState>(network);
        Reject("NetPieceData");
        manager.Add(piece, new NetPieceData());
        Run(); // no lane buffer
        var lanes = manager.Buffer<NetPieceLane>(piece);
        Run(); // empty lane buffer
        lanes.Add(default);
        Reject("Section 7");
        lanes[0] = new NetPieceLane { m_Lane = lane };
        Reject("NetLaneData"); // stale entity
        manager.Add(lane, new PrefabData());
        Reject("NetLaneData"); // existing identity, absent lane data
        manager.Add(lane, new NetLaneData());
        Reject("NetLaneArchetypeData");
        manager.Add(lane, new NetLaneArchetypeData());
        Reject("initialized native lane archetypes");
        AddLane(lane);
        manager.Add(lane, new NetLaneData { m_Flags = LaneFlags.Road });
        Reject("CarLaneData");
        manager.Add(lane, new CarLaneData());
        Run(); // optional alternative lanes are null
        manager.Buffer<NetCompositionCrosswalk>(composition);
        manager.Add(piece, new NetCrosswalkData { m_Lane = other });
        Reject("NetLaneData");
        manager.Add(piece, new NetCrosswalkData());
        Run(); // native empty crossing sentinel
        manager.Add(lane, new NetLaneData { m_Flags = LaneFlags.Road | LaneFlags.HasAuxiliary });
        Reject("AuxiliaryNetLane");
        new NetworkLaneInputs(manager, includeAuxiliary: false).PieceLanes(input);
        manager.Buffer<AuxiliaryNetLane>(lane).Add(new AuxiliaryNetLane { m_Prefab = other });
        Reject("NetLaneData");
        AddLane(other);
        manager.Buffer<SecondaryNetLane>(lane).Add(new SecondaryNetLane { m_Lane = other });
        Reject("SecondaryLaneData");
        manager.Add(other, new SecondaryLaneData());
        Run();
        var master = new NetCompositionLane { m_Lane = lane, m_Flags = LaneFlags.Road | LaneFlags.Track };
        var composed = new NetworkLaneInputs(manager);
        composed.EdgeLane(master);
        master.m_Flags |= LaneFlags.Master;
        try { composed.EdgeLane(master); throw new Exception("Missing master replacement was used"); }
        catch (InvalidOperationException error) when (error.Message.Contains("road/track master")) { blocked++; }
        manager.Add(lane, new CarLaneData { m_NotTrackLanePrefab = other });
        composed.EdgeLane(master);
        // An unrelated inactive piece cannot invalidate the selected composition.
        manager.Buffer<NetPieceLane>(new Entity(6)).Add(default);
        var previous = other;
        for (int i = 0; i < 20000; i++)
        {
            var next = new Entity(i + 100);
            AddLane(next);
            manager.Add(previous, new NetLaneData { m_Flags = LaneFlags.HasAuxiliary });
            manager.Buffer<AuxiliaryNetLane>(previous).Add(new AuxiliaryNetLane { m_Prefab = next });
            previous = next;
        }
        manager.Add(previous, new NetLaneData { m_Flags = LaneFlags.HasAuxiliary });
        manager.Buffer<AuxiliaryNetLane>(previous).Add(new AuxiliaryNetLane { m_Prefab = lane });
        Run();
        Console.WriteLine($"PASS {blocked} missing native dependency cases, optional references, shared and cyclic 20,000-lane graph.");
    }
}

namespace Unity.Entities
{
    internal readonly record struct Entity(int Id) { internal static Entity Null => default; }
    internal readonly record struct Archetype(bool Valid);
    internal interface IComponentData { }
    internal class EntityManager
    {
        private readonly Dictionary<Entity, Dictionary<Type, object>> _data = new();
        public bool Exists(Entity e) => _data.ContainsKey(e);
        public bool HasComponent<T>(Entity e) => _data[e].ContainsKey(typeof(T));
        public T GetComponentData<T>(Entity e) => (T)_data[e][typeof(T)];
        public bool HasBuffer<T>(Entity e) => HasComponent<Buffer<T>>(e);
        public Buffer<T> GetBuffer<T>(Entity e, bool readOnly) => GetComponentData<Buffer<T>>(e);
        public void Add<T>(Entity e, T value)
        {
            if (!Exists(e)) _data.Add(e, new());
            _data[e][typeof(T)] = value;
        }
        public Buffer<T> Buffer<T>(Entity e)
        {
            if (!Exists(e) || !HasBuffer<T>(e)) Add(e, new Buffer<T>());
            return GetBuffer<T>(e, true);
        }
    }
}
namespace Game.Prefabs
{
    enum LaneFlags { Road=1, Track=2, Parking=4, Pedestrian=8, Utility=16, PublicOnly=32, HasAuxiliary=64, Master=128 }
    enum NetPieceFlags { Surface=1 }
    struct PrefabData : IComponentData { }
    struct PrefabRef : IComponentData { public Entity m_Prefab; }
    struct NetPieceData : IComponentData { }
    struct NetData : IComponentData { public Archetype m_NodeArchetype, m_EdgeArchetype; }
    struct NetGeometryData : IComponentData { public Archetype m_NodeCompositionArchetype, m_EdgeCompositionArchetype; }
    struct NetGeometrySection { }
    struct NetGeometryEdgeState { }
    struct NetGeometryNodeState { }
    struct RoadComposition : IComponentData { }
    struct TrackComposition : IComponentData { }
    struct WaterwayComposition : IComponentData { }
    struct PathwayComposition : IComponentData { }
    struct TaxiwayComposition : IComponentData { }
    struct RoadData : IComponentData { }
    struct TrackData : IComponentData { }
    struct WaterwayData : IComponentData { }
    struct PathwayData : IComponentData { }
    struct TaxiwayData : IComponentData { }
    struct NetLaneData : IComponentData { public LaneFlags m_Flags; }
    struct NetLaneArchetypeData : IComponentData
    {
        public Archetype m_LaneArchetype, m_EdgeLaneArchetype, m_NodeLaneArchetype,
            m_EdgeMasterArchetype, m_EdgeSlaveArchetype, m_NodeMasterArchetype, m_NodeSlaveArchetype;
        public static NetLaneArchetypeData Ready => new()
        {
            m_LaneArchetype=new(true), m_EdgeLaneArchetype=new(true), m_NodeLaneArchetype=new(true),
            m_EdgeMasterArchetype=new(true), m_EdgeSlaveArchetype=new(true),
            m_NodeMasterArchetype=new(true), m_NodeSlaveArchetype=new(true)
        };
    }
    struct NetCrosswalkData : IComponentData { public Entity m_Lane; }
    struct NetCompositionPiece { public int m_SectionIndex; public NetPieceFlags m_PieceFlags; public Entity m_Piece; }
    struct NetCompositionLane { public LaneFlags m_Flags; public Entity m_Lane; }
    struct NetCompositionCrosswalk { }
    struct NetPieceLane { public Entity m_Lane; public float m_Position; public LaneFlags m_ExtraFlags; }
    struct DefaultNetLane { public LaneFlags m_Flags; public Entity m_Lane; }
    struct CarLaneData : IComponentData { public Entity m_NotTrackLanePrefab, m_NotBusLanePrefab; }
    struct TrackLaneData : IComponentData { }
    struct ParkingLaneData : IComponentData { }
    struct PedestrianLaneData : IComponentData { public Entity m_NotWalkLanePrefab; }
    struct UtilityLaneData : IComponentData { public Entity m_LocalConnectionPrefab, m_LocalConnectionPrefab2; }
    struct AuxiliaryNetLane { public Entity m_Prefab; public LaneFlags m_Flags; }
    struct SecondaryNetLane { public Entity m_Lane; }
    struct SecondaryLaneData : IComponentData { }
    struct PlaceholderObjectElement { public Entity m_Object; }
    struct SpawnableObjectData : IComponentData { }
}
