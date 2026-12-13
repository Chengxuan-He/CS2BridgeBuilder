using BridgeBuilder.Runtime;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Unity.Entities;

internal static class PillarOwnershipChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var m = new EntityManager();
        var first = m.Create(new PrefabData());
        var second = m.Create(new PrefabData());
        var road = m.Create(new PrefabData());
        var privateA = m.Create(new PrefabData());
        var privateB = m.Create(new PrefabData());
        var common = m.Create(new PrefabData());
        PrefabRef Ref(Entity prefab) => new() { m_Prefab = prefab };
        Entity NodeFor(Entity prefab) => m.Create(new Node(), Ref(prefab));
        Entity EdgeFor(Entity prefab, Entity start, Entity end)
        {
            var edge = m.Create(new Edge { m_Start = start, m_End = end }, Ref(prefab));
            foreach (var node in new[] { start, end })
                m.GetBuffer<ConnectedEdge>(node).Add(new ConnectedEdge { m_Edge = edge });
            return edge;
        }
        void Link(Entity parent, Entity child)
        {
            if (!m.HasBuffer<SubObject>(parent)) m.Set(parent, new List<SubObject>());
            m.GetBuffer<SubObject>(parent).Add(new SubObject { m_SubObject = child });
        }
        Entity Support(Entity owner, Entity prefab)
        {
            var child = m.Create(new Pillar(), Ref(prefab), new Owner { m_Owner = owner });
            Link(owner, child);
            return child;
        }
        bool Private(Entity network, Entity child)
        {
            var p = m.GetComponentData<PrefabRef>(child).m_Prefab;
            return (p == privateA && (network == first || network == Entity.Null))
                || (p == privateB && (network == second || network == Entity.Null));
        }
        BridgeInstanceRemoval Plan() => BridgeInstanceRemoval.Collect(m, [first, second], Private);
        var shared = NodeFor(first);
        var edge = EdgeFor(first, NodeFor(first), shared);
        var surviving = EdgeFor(road, shared, NodeFor(road));
        var unchanged = NodeFor(road);
        EdgeFor(second, NodeFor(second), unchanged);
        EdgeFor(road, unchanged, NodeFor(road));
        var elsewhere = EdgeFor(road, NodeFor(road), NodeFor(road));

        var builtIn = Support(edge, common);
        var original = Support(shared, privateA);
        var sameAsset = Support(surviving, privateA);
        var otherInstance = Support(elsewhere, privateA);
        Link(edge, otherInstance);
        Link(shared, otherInstance);
        var ordinary = Support(shared, common);
        var unrelated = Support(unchanged, privateB);
        var orphan = m.Create(new Pillar(), Ref(privateA));
        Link(shared, orphan);
        var adjacent = Support(ordinary, privateA);
        var foreign = Support(shared, privateB);
        var plan = Plan();
        check(!plan.CanApply(m, out _) && !m.HasComponent<Deleted>(edge) && !m.HasComponent<Updated>(shared),
            "a conflicting second bridge's support stops native replacement before mutation even in a batch");
        m.Set(foreign, new Owner { m_Owner = elsewhere });
        Link(elsewhere, foreign);
        check(plan.CanApply(m, out _), "foreign buffer references do not override the actual owner");
        m.Set(edge, Ref(road));
        check(!plan.CanApply(m, out _), "a reused network cannot be deleted using an old plan");
        m.Set(edge, Ref(first));
        plan.Apply(m);
        var protectedObjects = new[] { sameAsset, otherInstance, ordinary, unrelated, orphan, adjacent, foreign };
        check(protectedObjects.Append(builtIn).Append(original).All(p => !m.HasComponent<Deleted>(p)),
            "no pillar is directly deleted by the network plan");
        foreach (var entity in plan.DeletedEntities) m.Destroy(entity);
        check(plan.RemainingEntityCount(m) == 2, "only the exclusive built-in and the bridge's own shared support are pending");
        m.Destroy(builtIn);
        check(plan.RemainingEntityCount(m) == 1, "wait for the original support on the retained node");
        m.Destroy(original);
        check(plan.IsComplete(m) && protectedObjects.All(m.Exists), "unrelated and unowned pillars cannot hold retirement");

        var lateRoad = Support(surviving, privateA);
        var lateForeign = Support(shared, privateB);
        var lateShared = m.Create(new Pillar(), Ref(privateA), new Owner { m_Owner = shared });
        check(plan.IsComplete(m), "a living shared anchor cannot claim a late support from its forward link alone");
        Link(shared, lateShared);
        check(plan.RemainingEntityCount(m) == 1, "late supports still require the original instance and its matching network");
        var nested = Support(lateShared, common);
        check(plan.RemainingEntityCount(m) == 2, "late nested native support belongs to the confirmed branch");
        m.Destroy(lateShared);
        check(!plan.IsComplete(m), "the late child survives its parent in the observation");
        m.Destroy(nested);
        check(plan.IsComplete(m) && m.Exists(lateRoad) && m.Exists(lateForeign), "late unrelated supports remain independent");
        var reused = Support(shared, privateA);
        check(!plan.IsComplete(m), "a real late support is tracked before reuse");
        m.Set(reused, new Owner { m_Owner = surviving });
        m.Set(reused, Ref(privateB));
        Link(surviving, reused);
        check(plan.IsComplete(m, child => Private(first, child)) && m.Exists(reused),
            "a transfer to B is independent when deleting only A");
        check(!plan.IsComplete(m, child => Private(first, child) || Private(second, child))
            && !m.HasComponent<Deleted>(reused),
            "the same observed support is not independent when B joins the current request");
        check(plan.IsComplete(m, child => Private(first, child)),
            "the wider batch check grants no permanent claim on a surviving B support");
        m.Set(reused, Ref(privateA));
        check(!plan.IsComplete(m) && !m.HasComponent<Deleted>(reused),
            "a reused support that returns to the retiring prefab is still observed, never directly deleted");
        m.Set(reused, Ref(common));
        check(plan.IsComplete(m), "a return to an independent support can drain again");
        m.Set(surviving, new List<SubObject>());
        check(!plan.IsComplete(m), "a transfer must still have a reverse link on the final pass");
        Link(surviving, reused);
        check(plan.IsComplete(m), "a repaired receiver link allows retirement");
        var watch = new BridgeInstanceRemoval.RetiredStructures();
        watch.Remember(plan);
        var blocked = new HashSet<Entity>();
        void CheckMap()
        {
            blocked.Clear();
            watch.Recheck(m, Private, network => blocked.Add(network), child =>
            {
                if (Private(second, child)) blocked.Add(second);
            });
        }
        CheckMap();
        check(blocked.Count == 0, "ordinary supports and unrelated private objects remain outside the shutdown check");
        m.Set(reused, Ref(privateB));
        CheckMap();
        check(blocked.SetEquals([second]), "a transferred support can still require B after the logical operation finished");
        m.Set(reused, Ref(common));
        var rebuilt = Support(shared, privateA);
        CheckMap();
        check(blocked.SetEquals([first]) && !m.HasComponent<Deleted>(rebuilt),
            "a later confirmed private support blocks only its original network without mutating it");
        m.Destroy(rebuilt);
        m.Destroy(surviving);
        check(!plan.IsComplete(m), "the receiving owner must remain alive");
        m.Destroy(reused);
        check(plan.IsComplete(m), "native destruction of the tracked support allows completion");

        // A junction can change hands twice before quitting. Keep both versioned
        // network origins without claiming a nearby or one-way-linked support.
        var joint = NodeFor(first);
        EdgeFor(first, NodeFor(first), joint);
        var edgeB = EdgeFor(second, NodeFor(second), joint);
        var outside = EdgeFor(road, NodeFor(road), joint);
        var retired = new BridgeInstanceRemoval.RetiredStructures();
        void Retire(Entity network, Entity replacement, params Entity[] remaining)
        {
            var removal = BridgeInstanceRemoval.Collect(m, [network], Private);
            removal.Apply(m);
            foreach (var entity in removal.DeletedEntities) m.Destroy(entity);
            m.Set(joint, remaining.Select(item => new ConnectedEdge { m_Edge = item }).ToList());
            check(removal.IsComplete(m) && m.GetComponentData<PrefabRef>(joint).m_Prefab == replacement,
                "independent removal transfers the surviving junction");
            retired.Remember(removal);
        }
        Retire(first, second, edgeB, outside);
        Retire(second, road, outside);
        var returned = Support(joint, privateA);
        var other = Support(outside, privateB);
        Link(joint, other);
        blocked.Clear();
        retired.Recheck(m, Private, network => blocked.Add(network), _ => { });
        check(blocked.SetEquals([first]) && !m.HasComponent<Deleted>(returned) && !m.HasComponent<Deleted>(other),
            "shutdown preserves the first origin and ignores a foreign support listed at the same junction");
    }
}
