using BridgeBuilder.Runtime;
using Game.Buildings;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Unity.Entities;

internal static class AttachmentRemovalChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var m = new EntityManager();
        Entity Prefab() => m.Create(new PrefabData());
        PrefabRef Ref(Entity prefab) => new() { m_Prefab = prefab };
        Owner Owned(Entity owner) => new() { m_Owner = owner };
        var network = Prefab();
        var auxiliary = Prefab();
        var privateObjects = new HashSet<Entity>();
        BridgeInstanceRemoval Plan() => BridgeInstanceRemoval.Collect(m, new() { network },
            (root, entity) => (root == Entity.Null || root == network) && privateObjects.Contains(entity));
        var host = m.Create(Ref(Prefab()), new Building());
        var start = m.Create(Ref(network), new Node());
        var end = m.Create(Ref(network), new Node());
        var edge = m.Create(Ref(network), new Edge { m_Start = start, m_End = end }, Owned(host));
        var links = new List<SubNet> { new() { m_SubNet = edge } };
        m.Set(host, links);
        Entity Upgrade(Entity parent)
        {
            var child = m.Create(Ref(Prefab()), new ServiceUpgrade(), Owned(parent), new Game.Objects.Static());
            m.Set(parent, new List<InstalledUpgrade> { new() { m_Upgrade = child } });
            return child;
        }
        var extension = Upgrade(host);
        var nested = Upgrade(extension);
        var interrupted = BridgeInstanceRemoval.Collect(m, new() { network },
            (_, _) => throw new InvalidOperationException("stale ECS view"));
        check(!interrupted.CanApply(m, out _) && !interrupted.Apply(m) && m.Exists(edge),
            "ownership lookup cannot throw or apply a partial plan");
        var external = Plan();
        check(external.CanApply(m, out _) && !external.DeletedEntities.Contains(host)
            && !external.DeletedEntities.Contains(extension), "external host and its upgrades survive");
        m.Set(edge, Owned(m.Create(Ref(Prefab()), new Building())));
        check(!external.CanApply(m, out _), "changed external owner invalidates snapshot");
        m.Set(edge, Owned(host));
        privateObjects.Add(host);
        check(!external.CanApply(m, out _) && !Plan().CanApply(m, out _), "reject foreign upgrade on private host");
        privateObjects.UnionWith(new[] { extension, nested });
        links.Clear();
        check(!Plan().CanApply(m, out _), "reverse owner requires matching SubNet");
        links.Add(new SubNet { m_SubNet = edge });
        var plan = Plan();
        check(plan.CanApply(m, out _) && plan.DeletedEntities.IsSupersetOf(new[] { host, extension, nested }),
            "private owner and nested upgrades without a service-specific component or placement slots");
        m.Set(nested, new List<InstalledUpgrade> { new() { m_Upgrade = extension } });
        check(!Plan().CanApply(m, out _), "repeated upgrade cannot form a cycle");
        m.RemoveComponent<List<InstalledUpgrade>>(nested);
        m.Set(nested, Ref(Prefab()));
        check(!plan.CanApply(m, out _), "changed upgrade identity invalidates snapshot");

        var a = m.Create(new Node(), Ref(auxiliary), Owned(edge));
        var b = m.Create(new Node(), Ref(auxiliary), Owned(edge));
        var channel = m.Create(Ref(auxiliary), new Edge { m_Start = a, m_End = b }, Owned(edge));
        m.Set(edge, new List<SubNet> { new() { m_SubNet = a }, new() { m_SubNet = b }, new() { m_SubNet = channel } });
        var remote = m.Create(new Node(), Ref(auxiliary));
        var neighbour = m.Create(Ref(auxiliary), new Edge { m_Start = b, m_End = remote });
        check(!Plan().CanApply(m, out _), "missing shared auxiliary connection blocks unsafe cascade");
        m.GetBuffer<ConnectedEdge>(b).Add(new ConnectedEdge { m_Edge = neighbour });
        var prop = m.Create(Ref(Prefab()), Owned(channel), new Game.Objects.Static());
        m.Set(channel, new List<Game.Objects.SubObject> { new() { m_SubObject = prop } });
        m.Set(channel, Owned(host));
        check(!Plan().CanApply(m, out _), "reject auxiliary edge listed by the wrong parent");
        m.Set(channel, Owned(edge));
        var removal = Plan();
        check(removal.CanApply(m, out var error), "native auxiliary edge and shared connection " + error);
        removal.Apply(m);
        check(!m.HasComponent<Deleted>(channel) && !m.HasComponent<Deleted>(neighbour),
            "only native cleanup may retire the auxiliary edge");
        foreach (var entity in removal.DeletedEntities) m.Destroy(entity);
        m.RemoveComponent<Owner>(b);
        m.Destroy(a);
        check(!removal.IsComplete(m), "wait for owned auxiliary edge");
        m.Destroy(channel);
        check(!removal.IsComplete(m), "wait for auxiliary descendant");
        m.Destroy(prop);
        check(removal.IsComplete(m) && m.Exists(neighbour) && m.Exists(b), "shared waterway remains intact");
    }
}
