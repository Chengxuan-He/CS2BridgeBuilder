using BridgeBuilder.Runtime;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Tools;
using Unity.Entities;

internal static class OwnedObjectChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var m = new EntityManager();
        var bridge = m.Create(new PrefabData());
        var support = m.Create(new PrefabData());
        var other = m.Create(new PrefabData());
        PrefabRef Ref(Entity prefab) => new() { m_Prefab = prefab };
        var start = m.Create(new Node(), Ref(bridge));
        var junction = m.Create(new Node(), Ref(bridge));
        var end = m.Create(new Node(), Ref(other));
        var edge = m.Create(new Edge { m_Start = start, m_End = junction }, Ref(bridge));
        var road = m.Create(new Edge { m_Start = junction, m_End = end }, Ref(other));
        m.Set(junction, new Owner { m_Owner = edge });
        m.Set(edge, new List<SubNet> { new() { m_SubNet = junction } });
        m.Set(junction, new List<ConnectedEdge> { new() { m_Edge = edge } });
        BridgeInstanceRemoval Plan() => BridgeInstanceRemoval.Collect(m, new HashSet<Entity> { bridge },
            (_, child) => m.HasComponent<PrefabRef>(child) && m.GetComponentData<PrefabRef>(child).m_Prefab == support);
        void Link(Entity parent, Entity child)
        {
            if (!m.HasBuffer<SubObject>(parent)) m.Set(parent, new List<SubObject>());
            m.GetBuffer<SubObject>(parent).Add(new SubObject { m_SubObject = child });
        }
        var dead = m.Create(new Edge());
        m.Destroy(dead);
        m.GetBuffer<ConnectedEdge>(start).Add(new ConnectedEdge { m_Edge = dead });
        check(!Plan().CanApply(m, out _), "ordinary deleted node needs readable ConnectedNode buffers");
        m.GetBuffer<ConnectedEdge>(start).Clear();
        m.GetBuffer<ConnectedNode>(road).Add(new ConnectedNode { m_Node = dead });
        check(!Plan().CanApply(m, out _), "an updated edge cannot refer to a destroyed middle node");
        m.GetBuffer<ConnectedNode>(road).Clear();
        m.RemoveComponent<List<ConnectedEdge>>(end);
        check(!Plan().CanApply(m, out _), "an updated edge must have both native endpoint buffers");
        m.Set(end, new List<ConnectedEdge>());
        var stale = Plan();
        check(!stale.CanApply(m, out _) && !m.HasComponent<Deleted>(edge),
            "native SubNet cannot delete a shared junction with a lagging ConnectedEdge buffer");
        m.GetBuffer<ConnectedEdge>(junction).Add(new ConnectedEdge { m_Edge = road });
        check(Plan().CanApply(m, out _), "native SubNet sees the same surviving road");
        m.GetBuffer<ConnectedEdge>(junction).Add(new ConnectedEdge { m_Edge = dead });
        check(!Plan().CanApply(m, out _), "composition selection must not read a destroyed shared connection");
        m.GetBuffer<ConnectedEdge>(junction).RemoveAt(2);
        m.Set(junction, new List<SubObject>());
        m.RemoveComponent<PrefabRef>(junction);
        check(!Plan().CanApply(m, out _), "updated junction itself needs an initialized prefab");
        m.Set(junction, Ref(bridge));
        m.Set(road, new List<SubObject>());
        m.RemoveComponent<PrefabRef>(road);
        check(!Plan().CanApply(m, out _), "surviving road itself needs an initialized prefab");
        m.Set(road, Ref(other));
        m.RemoveComponent<List<SubObject>>(road);
        m.GetBuffer<SubNet>(edge).Add(new SubNet { m_SubNet = start });
        var staleConnection = m.Create(new Node());
        m.Set(start, new List<ConnectedEdge> { new() { m_Edge = staleConnection } });
        check(!Plan().CanApply(m, out _), "exclusive subnetwork also rejects a non-edge connection");
        m.Destroy(staleConnection);
        check(!Plan().CanApply(m, out _), "exclusive subnetwork also rejects destroyed connection handles");
        m.GetBuffer<ConnectedEdge>(start).Clear();
        check(Plan().CanApply(m, out _), "exclusive endpoint needs no surviving edge");
        m.Set(road, new Owner { m_Owner = edge });
        check(!Plan().CanApply(m, out _), "an edge owned by the retiring parent cannot protect the junction");
        m.RemoveComponent<Owner>(road);

        var pillar = m.Create(new Pillar(), Ref(support), new Owner { m_Owner = edge });
        check(!Plan().CanApply(m, out _), "Owner without reverse SubObject blocks deletion");
        Link(edge, pillar);
        m.RemoveComponent<Owner>(pillar);
        check(!Plan().CanApply(m, out _), "pillar without Owner blocks deletion");
        m.Set(pillar, new Owner { m_Owner = edge });
        m.RemoveComponent<PrefabRef>(pillar);
        check(!Plan().CanApply(m, out _), "native child processing requires PrefabRef");
        m.Set(pillar, Ref(support));
        var transferred = m.Create(new Static(), Ref(support), new Owner { m_Owner = edge });
        Link(edge, transferred);
        var nested = m.Create(new Static(), Ref(support), new Owner { m_Owner = pillar });
        check(!Plan().CanApply(m, out _), "broken nested link blocks deletion");
        Link(pillar, nested);
        var sharedPillar = m.Create(new Pillar(), Ref(support), new Owner { m_Owner = junction });
        Link(junction, sharedPillar);
        var unrelated = m.Create(new Pillar(), Ref(other), new Owner { m_Owner = junction });
        Link(junction, unrelated);
        var attached = m.Create(new Static(), Ref(other), new Owner { m_Owner = road }, new Attached { m_Parent = edge });
        Link(edge, attached);
        check(!Plan().CanApply(m, out _), "external attachment owner must expose a SubObject buffer");
        Link(road, attached);
        m.RemoveComponent<PrefabRef>(attached);
        check(!Plan().CanApply(m, out _), "updated foreign road still requires readable child prefabs");
        m.Set(attached, Ref(support));
        check(!Plan().CanApply(m, out _), "preserve a foreign consumer of the private asset");
        m.Set(attached, Ref(other));
        var sharedAnchor = m.Create(new Static(), Ref(other), new Owner { m_Owner = junction });
        Link(junction, sharedAnchor);
        var underAnchor = m.Create(new Pillar(), Ref(support), new Owner { m_Owner = sharedAnchor });
        Link(sharedAnchor, underAnchor);
        var preview = m.Create(new Pillar(), Ref(support), new Temp(), new Owner { m_Owner = edge });
        var plan = Plan();
        check(plan.CanApply(m, out _), "foreign attachment, retained support and preview are independent");
        m.GetBuffer<SubObject>(pillar).Clear();
        bool began = false;
        try { plan.Apply(m, () => began = true); throw new Exception("applied stale plan"); }
        catch (InvalidOperationException) { }
        check(!began && !m.HasComponent<Deleted>(edge), "last preflight rechecks nested links before committing");
        Link(pillar, nested);
        plan.Apply(m);
        check(m.GetComponentData<PrefabRef>(junction).m_Prefab == other && !m.HasComponent<Owner>(junction),
            "shared junction leaves its retiring owner");
        check(new[]{ pillar, nested, sharedPillar, attached, unrelated, preview }.All(e => !m.HasComponent<Deleted>(e)),
            "only native subobject systems own cascading deletion");
        foreach (var target in plan.DeletedEntities) m.Destroy(target);
        check(!plan.IsComplete(m), "network destruction alone cannot finish retirement");
        m.Destroy(pillar);
        m.Destroy(nested);
        check(!plan.IsComplete(m), "shared node must release the retiring support");
        m.Destroy(sharedPillar);
        check(!plan.IsComplete(m), "a retained anchor can still have a private support");
        m.Destroy(underAnchor);
        m.Set(transferred, new Owner { m_Owner = road });
        Link(road, transferred);
        check(!plan.IsComplete(m), "owner change alone cannot release the original private prefab");
        m.Set(transferred, Ref(other));
        check(plan.IsComplete(m) && m.Exists(sharedAnchor) && m.Exists(transferred), "native drain releases the map phase and preserves unrelated objects");
        var late = m.Create(new NetObject(), Ref(support), new Owner { m_Owner = edge });
        check(!plan.IsComplete(m), "recheck a late child before unregistering the network");
        m.Destroy(late);
        var earlyLeaf = m.Create(new Static(), Ref(support));
        var sibling = m.Create(new Pillar(), Ref(support), new Owner { m_Owner = edge });
        var transient = m.Create(new Pillar(), Ref(support), new Owner { m_Owner = edge });
        m.Set(earlyLeaf, new Owner { m_Owner = transient });
        check(!plan.IsComplete(m), "capture late siblings and nested objects even in reverse order");
        m.Destroy(transient);
        m.Destroy(sibling);
        check(!plan.IsComplete(m), "a late grandchild is still tracked after its parent disappears");
        m.Destroy(earlyLeaf);
        var delayed = m.Create(new Static(), Ref(support), new Owner { m_Owner = pillar });
        check(!plan.IsComplete(m), "late nested child still references the retired pillar");
        m.Destroy(delayed);
        check(plan.IsComplete(m) && new[]{ road, junction, attached, unrelated, preview }.All(m.Exists),
            "only the confirmed original owner chain blocks completion");
    }
}
