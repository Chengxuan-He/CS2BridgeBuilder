using BridgeBuilder.Runtime;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Buildings;
using Unity.Entities;

internal static class DamRemovalChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var m = new EntityManager();
        Entity Prefab() => m.Create(new PrefabData());
        PrefabRef Ref(Entity prefab) => new() { m_Prefab = prefab };
        Owner Owned(Entity owner) => new() { m_Owner = owner };
        var power = Prefab();
        var remote = m.Create(new Node(), Ref(power));
        var targets = new HashSet<Entity>();
        var privateAssets = new Dictionary<Entity, Entity>();
        bool Match(Entity network, Entity child) => privateAssets.TryGetValue(child, out var root) && root == network;
        BridgeInstanceRemoval Plan() => BridgeInstanceRemoval.Collect(m, targets, Match);
        (Entity root, Entity plant, Entity end, Entity edge, Entity grid, Entity isolated, Entity prop) Dam()
        {
            var root = Prefab();
            var start = Prefab();
            var tail = Prefab();
            m.Set(root, new List<SubObject> {
                new() { m_Prefab=start, m_Flags=SubObjectFlags.StartPlacement | SubObjectFlags.MakeOwner },
                new() { m_Prefab=tail, m_Flags=SubObjectFlags.EndPlacement }
            });
            var plant = m.Create(new Building(), new WaterPowered(), Ref(start), new Game.Objects.Static());
            var end = m.Create(new ServiceUpgrade(), Ref(tail), Owned(plant), new Game.Objects.Static());
            privateAssets[plant] = privateAssets[end] = root;
            m.Set(plant, new List<InstalledUpgrade> { new() { m_Upgrade=end } });
            var a = m.Create(new Node(), Ref(root), Owned(plant));
            var b = m.Create(new Node(), Ref(root), Owned(plant));
            var edge = m.Create(new Edge { m_Start=a, m_End=b }, Ref(root), Owned(plant));
            var grid = m.Create(new Node(), Ref(power), Owned(plant));
            var cable = m.Create(new Edge { m_Start=grid, m_End=remote }, Ref(power));
            m.GetBuffer<ConnectedEdge>(grid).Add(new ConnectedEdge { m_Edge=cable });
            var isolated = m.Create(new Node(), Ref(power), Owned(end));
            m.Set(plant, new List<SubNet> { new() { m_SubNet=edge }, new() { m_SubNet=grid } });
            m.Set(end, new List<SubNet> { new() { m_SubNet=isolated } });
            var prop = m.Create(new Game.Objects.Static(), Ref(Prefab()), Owned(end));
            m.Set(end, new List<Game.Objects.SubObject> { new() { m_SubObject=prop } });
            m.Create(new Building(), new WaterPowered(), Ref(start), new Game.Tools.Temp());
            return (root,plant,end,edge,grid,isolated,prop);
        }

        var first = Dam();
        var second = Dam();
        targets.Add(first.root);
        var plan = Plan();
        check(plan.CanApply(m, out var error), "valid hydroelectric topology " + error);
        check(plan.DeletedEntities.Contains(first.plant) && plan.DeletedEntities.Contains(first.end)
            && !plan.DeletedEntities.Contains(first.grid) && !plan.DeletedEntities.Contains(second.plant),
            "dam deletion includes both banks, preserves grid and neighbouring dam");
        m.Set(first.end, Owned(second.plant));
        check(!plan.CanApply(m, out _) && !Plan().CanApply(m, out _) && !m.HasComponent<Deleted>(first.edge),
            "changed upgrade host rejects before map mutation");
        m.Set(first.end, Owned(first.plant));
        m.Set(first.edge, Owned(second.plant));
        check(!Plan().CanApply(m, out _), "foreign course owner rejects dam removal");
        m.Set(first.edge, Owned(first.plant));
        var upgrades = m.GetBuffer<InstalledUpgrade>(first.plant);
        upgrades.Clear();
        check(!Plan().CanApply(m, out _) && !plan.CanApply(m, out _), "missing bank blocks partial dam removal");
        upgrades.Add(new InstalledUpgrade { m_Upgrade = first.end });
        targets.Add(second.root);
        var bulk = Plan();
        check(bulk.CanApply(m,out _) && bulk.DeletedEntities.Contains(second.end)
            && bulk.DeletedEntities.Contains(first.end), "bulk dam removal keeps individual owner pairs");
        plan.Apply(m);
        check(m.HasComponent<Deleted>(first.plant) && m.HasComponent<Deleted>(first.end)
            && !m.HasComponent<Deleted>(first.prop) && !m.HasComponent<Deleted>(first.grid),
            "mark both banks, leave cascade and grid handoff to native systems");
        foreach (var entity in plan.DeletedEntities) m.Destroy(entity);
        check(!plan.IsComplete(m), "wait for native bank object cleanup");
        m.Destroy(first.prop);
        check(!plan.IsComplete(m), "wait for isolated power node cleanup");
        m.Destroy(first.isolated);
        check(!plan.IsComplete(m), "wait for detachment of the shared grid node");
        m.RemoveComponent<Owner>(first.grid);
        check(plan.IsComplete(m), "finish without deleting externally connected grid");
    }
}
