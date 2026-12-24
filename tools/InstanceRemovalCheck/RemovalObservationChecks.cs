using BridgeBuilder.Runtime;
using Game.Common;
using Game.Net;
using Game.Objects;
using SubObject = Game.Objects.SubObject;
using Game.Prefabs;
using Unity.Entities;

internal static class RemovalObservationChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var m = new EntityManager();
        var pending = new BridgeRemovalObservations();
        var single = new[] { "A" };
        var batch = new[] { "A", "B" };
        var roots = new HashSet<Entity>();
        var support = m.Create(new PrefabData());
        Entity Pillar(Entity owner) => m.Create(new Pillar(), new Owner { m_Owner = owner },
            new PrefabRef { m_Prefab = support });
        Entity Place()
        {
            var prefab = m.Create(new PrefabData());
            roots.Add(prefab);
            var road = new PrefabRef { m_Prefab = prefab };
            return m.Create(new Edge { m_Start = m.Create(new Node(), road), m_End = m.Create(new Node(), road) }, road);
        }
        void ApplyAndDestroyNetwork(string[] owners)
        {
            var plan = BridgeInstanceRemoval.Collect(m, roots);
            pending.Apply(m, plan, owners, () => { });
            foreach (var target in plan.DeletedEntities) m.Destroy(target);
        }

        var first = Place();
        ApplyAndDestroyNetwork(single);
        check(pending.IsComplete(m, single), "network drained before single retirement");
        var late = Pillar(first);
        ApplyAndDestroyNetwork(batch);
        check(!pending.IsComplete(m, batch) && !pending.IsComplete(m, single),
            "an empty batch cannot supersede a single removal with a late pillar");
        check(pending.IsComplete(m, new[] { "B" }), "unrelated retirement stays independent");

        var second = Place();
        var original = Pillar(second);
        m.Set(second, new List<SubObject> { new() { m_SubObject = original } });
        ApplyAndDestroyNetwork(batch);
        var nested = Pillar(original);
        check(!pending.IsComplete(m, batch), "all branches polled even when the first is waiting");
        m.Destroy(original);
        m.Destroy(late);
        ApplyAndDestroyNetwork(batch);
        check(!pending.IsComplete(m, batch) && pending.Owners.Contains("B"),
            "retry retains an earlier nested support even without surviving map-only roots");
        m.Destroy(nested);
        check(pending.IsComplete(m, batch), "all earlier descendants drained");
        pending.Completed("A");
        var last = Pillar(second);
        check(!pending.IsComplete(m, new[] { "B" }) && pending.IsComplete(m, single),
            "finishing one owner preserves the other owner's batch observation");
        m.Destroy(last);
        check(pending.IsComplete(m, batch), "second owner can finish after late cleanup");
        pending.Completed("B");
        check(!pending.Owners.Any(), "successful completion releases all observations");

        var next = Place();
        ApplyAndDestroyNetwork(single);
        var orphan = Pillar(next);
        check(!pending.IsComplete(m, single), "unfinished owner before world change");
        pending.WorldChanging();
        check(!pending.Owners.Any() && pending.IsComplete(m, single) && m.Exists(orphan)
            && !m.HasComponent<Deleted>(orphan), "world change discards observations without touching objects");
    }
}
