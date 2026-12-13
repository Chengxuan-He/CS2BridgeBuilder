using BridgeBuilder.Runtime;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Unity.Entities;
using Surface = Game.Objects.Surface;

internal static class SharedNodeChecks
{
    private readonly record struct CustomState(int Value);

    internal static void Run(Action<bool, string> check)
    {
        var m = new EntityManager();
        PrefabRef Ref(Entity prefab) => new() { m_Prefab = prefab };
        Entity NewPrefab(int priority, params Type[] kinds) => m.Create(new PrefabData(), new NetData
        {
            m_NodePriority = priority,
            m_NodeArchetype = new EntityArchetype(kinds.Prepend(typeof(Node)).Select(t => new ComponentType(t)).ToArray())
        });
        Entity Connect(Entity node, Entity prefab)
        {
            var end = m.Create(new Node(), Ref(prefab));
            var edge = m.Create(new Edge { m_Start = node, m_End = end }, Ref(prefab));
            foreach (var endpoint in new[] { node, end })
                m.GetBuffer<ConnectedEdge>(endpoint).Add(new ConnectedEdge { m_Edge = edge });
            return edge;
        }

        Type[] road = [typeof(Road), typeof(NetCondition), typeof(LandValue), typeof(Surface)];
        var bridge = NewPrefab(50, road);
        var seaway = NewPrefab(1, typeof(Waterway));
        var custom = NewPrefab(2, road);
        var track = NewPrefab(2, typeof(SubwayTrack));
        Entity Junction()
        {
            var node = m.Create(new Node(), Ref(bridge), new Road { m_Flags = 21 }, new LandValue { m_LandValue = 71 },
                new NetCondition(), new Surface(), new TramTrack(), new CustomState(4));
            Connect(node, bridge);
            return node;
        }
        var waterNode = Junction();
        var water1 = Connect(waterNode, seaway);
        var water2 = Connect(waterNode, seaway);
        var links = m.GetBuffer<ConnectedEdge>(waterNode);
        var roadNode = Junction();
        Connect(roadNode, seaway);
        Connect(roadNode, custom);
        var railNode = Junction();
        Connect(railNode, custom);
        Connect(railNode, track);
        m.GetBuffer<ConnectedEdge>(railNode).Reverse();

        var plan = BridgeInstanceRemoval.Collect(m, [bridge]);
        check(plan.CanApply(m, out _) && m.HasComponent<Road>(waterNode) && !m.HasComponent<Waterway>(waterNode),
            "preflight computes node changes without writing them");
        var native = m.GetComponentData<NetData>(track);
        m.Set(track, new NetData { m_NodePriority = 2, m_NodeArchetype = new(ComponentType.ReadWrite<Edge>()) });
        check(!plan.CanApply(m, out _), "an edge archetype cannot stand in for a node archetype");
        m.Set(track, new NetData { m_NodePriority = 2 });
        check(!plan.CanApply(m, out _), "an uninitialized node archetype blocks the whole plan");
        m.Set(track, native);
        m.Set(track, new PrefabData { Disabled = true });
        check(!plan.CanApply(m, out _), "a disabled candidate cannot fall back to a different network");
        m.Set(track, new PrefabData());
        m.RemoveComponent<NetData>(track);
        bool began = false;
        try { plan.Apply(m, () => began = true); throw new Exception("missing network accepted"); }
        catch (InvalidOperationException) { }
        check(!began && plan.DeletedEntities.All(e => !m.HasComponent<Deleted>(e)) && m.HasComponent<Road>(waterNode)
            && m.GetComponentData<PrefabRef>(waterNode).m_Prefab == bridge, "one incomplete network prevents partial mutation");
        m.Set(track, native);
        plan.Apply(m);
        check(m.GetComponentData<PrefabRef>(waterNode).m_Prefab == seaway && m.HasComponent<Waterway>(waterNode)
            && !m.HasComponent<Road>(waterNode) && !m.HasComponent<LandValue>(waterNode)
            && !m.HasComponent<NetCondition>(waterNode) && !m.HasComponent<Surface>(waterNode)
            && !m.HasComponent<TramTrack>(waterNode), "a movable bridge junction becomes a waterway without road state");
        check(new[] { waterNode, water1, water2 }.All(e => m.HasComponent<Updated>(e) && !m.HasComponent<Deleted>(e))
            && ReferenceEquals(links, m.GetBuffer<ConnectedEdge>(waterNode)) && links.Count == 3
            && m.GetComponentData<CustomState>(waterNode).Value == 4, "retain seaway edges, node identity, links and custom state");
        check(m.GetComponentData<PrefabRef>(roadNode).m_Prefab == custom && !m.HasComponent<Waterway>(roadNode)
            && m.GetComponentData<Road>(roadNode).m_Flags == 21 && m.GetComponentData<LandValue>(roadNode).m_LandValue == 71
            && m.HasComponent<TramTrack>(roadNode), "highest priority surviving road preserves existing data and lane-derived track");
        check(m.GetComponentData<PrefabRef>(railNode).m_Prefab == track && m.HasComponent<SubwayTrack>(railNode)
            && !m.HasComponent<Road>(railNode), "native buffer order breaks equal priorities independently of query order");

        var railBridge = NewPrefab(3, typeof(TrainTrack));
        var reverse = m.Create(new Node(), Ref(railBridge), new TrainTrack());
        Connect(reverse, railBridge);
        Connect(reverse, custom);
        BridgeInstanceRemoval.Collect(m, [railBridge]).Apply(m);
        check(road.All(type => m.HasComponent(reverse, new ComponentType(type))) && !m.HasComponent<TrainTrack>(reverse),
            "a replacement road gains the full native road component set");
    }
}
