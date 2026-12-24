using BridgeBuilder.Bridges;
using BridgeBuilder.Runtime;
using Game.Prefabs;
using Unity.Entities;

internal static class NetworkOwnershipChecks
{
    internal static void Run(string root, string owner, string other, string path, Action<bool, string> check)
    {
        string Label(string id) => BridgeAssetMetadata.Encode(new BridgeAssetInfo(id, "bridge", "road", null, "style", ""));
        // Two normal builds can share a display name and road, never an owner.
        foreach (var id in new[] { owner, other })
        {
            foreach (var (name, file) in new[] { (id, "Bridge"), (BridgeAssetInfo.CarriedDeckName(id, false), "Lower"),
                         (BridgeAssetInfo.CarriedDeckName(id, true), "Upper") })
            {
                var network = new NetGeometryPrefab { name = name, asset = new()
                    { path = $"ImportedData/{id}/Prefabs/{file}.Prefab" } };
                if (name == id) network.Components[typeof(UIObject)] = new UIObject { prefab = network, name = Label(id) };
                check(BridgeRemovalNetwork.Owns(id, network) && !BridgeRemovalNetwork.Owns(id == owner ? other : owner, network),
                    "identical labels keep independent owner directories " + name);
            }
        }

        // Defensive inputs below are injected, outside the normal generator output.
        foreach (var suffix in new[] { "", "_Lower", "_Upper" })
        {
            var candidate = new NetGeometryPrefab { name = owner + suffix };
            check(!BridgeOwnedDirectoryRemoval.NetworkRoot(root, owner, candidate.name, null)
                && !BridgeRemovalNetwork.Owns(owner, candidate), "pathless name alone cannot authorize deletion");
            var item = new AssetPackItem { prefab = candidate, m_Packs = [new() { name = BridgeAssetPack.PrefabName }] };
            candidate.Components[typeof(AssetPackItem)] = item;
            check(BridgeRemovalNetwork.Owns(owner, candidate), "private pathless pack membership " + suffix);
            item.m_Packs[0].name = "BridgeBuilder Asset Pack";
            check(!BridgeRemovalNetwork.Owns(owner, candidate), "old pack alone cannot authorize deletion " + suffix);
            item.m_Packs[0].name = BridgeAssetPack.PrefabName;
            item.prefab = new PrefabBase();
            check(!BridgeRemovalNetwork.Owns(owner, candidate), "borrowed pack membership cannot prove ownership");
            var legacy = new BridgeConstructionCost { prefab = candidate };
            candidate.Components[typeof(BridgeConstructionCost)] = legacy;
            check(!BridgeRemovalNetwork.Owns(owner, candidate), "old cost component alone cannot authorize deletion " + suffix);
            candidate.asset = new() { path = path.Replace(owner, other) };
            check(!BridgeRemovalNetwork.Owns(owner, candidate), "an external source path overrides local-looking components");
        }

        foreach (var name in new[] { owner + "_upper", owner + "_lower", owner + "_Upper_Old",
                     owner + "_Lower_Upper", owner + "Upper", owner + "-Lower", "copy-" + owner, other + "_Upper" })
        {
            var candidate = new NetGeometryPrefab { name = name, asset = new() { path = path } };
            check(!BridgeRemovalNetwork.Owns(owner, candidate), "unsupported network name with owner path " + name);
            candidate.asset = null;
            candidate.Components[typeof(AssetPackItem)] = new AssetPackItem
                { prefab = candidate, m_Packs = [new() { name = BridgeAssetPack.PrefabName }] };
            check(!BridgeRemovalNetwork.Owns(owner, candidate), "unsupported network name with current pack " + name);
        }

        var source = new NetGeometryPrefab { name = owner };
        var target = new NetGeometryPrefab { name = owner, asset = new() { path = path } };
        var foreign = new UIObject { prefab = source, m_Group = new object() };
        target.Components[typeof(UIObject)] = foreign;
        var prefabs = new PrefabSystem();
        var manager = new EntityManager();
        var group = new Entity(1);
        var bridge = new Entity(2);
        var unrelated = new Entity(3);
        prefabs.Registered.Add(target, bridge);
        prefabs.Registered.Add(source, unrelated);
        manager.Rows.Add(bridge, new() { m_Group = group });
        manager.Rows.Add(unrelated, new() { m_Group = group });
        manager.Groups.Add(group, [new() { m_Prefab = bridge }, new() { m_Prefab = unrelated }, new() { m_Prefab = bridge }]);
        var asset = target.asset;
        check(BridgeRemovalMenu.TryHide(manager, prefabs, target, out var changed) && changed
            && BridgeRemovalMenu.TryHide(manager, prefabs, target, out changed) && !changed,
            "menu detachment is idempotent");
        check(manager.Groups[group].Single().m_Prefab == unrelated && manager.Rows[unrelated].m_Group == group
            && manager.Rows[bridge].m_Group == Entity.Null, "all target rows hidden, other rows retained");
        check(prefabs.Registered.Count == 2 && prefabs.Registered[target] == bridge && target.asset == asset
            && !foreign.m_IsDebugObject && foreign.m_Group != null, "registrations, source UI and asset retained");
        var first = new Entity(4);
        var second = new Entity(5);
        manager.Hosts[bridge] = [new() { m_Building = first }, new() { m_Building = second },
            new() { m_Building = first }, new() { m_Building = new Entity(6) }];
        manager.Upgrades[first] = [new() { m_Upgrade = bridge }, new() { m_Upgrade = unrelated },
            new() { m_Upgrade = bridge }];
        manager.Upgrades[second] = [new() { m_Upgrade = bridge }];
        check(BridgeRemovalMenu.HasUpgradeEntry(manager, bridge)
            && BridgeRemovalMenu.TryHide(manager, prefabs, target, out changed) && changed
            && manager.Upgrades[first].Single().m_Upgrade == unrelated
            && manager.Upgrades[second].Length == 0 && manager.Hosts[bridge].Length == 4
            && !BridgeRemovalMenu.HasUpgradeEntry(manager, bridge),
            "tombstone removes every host entry even with no construction group");
        manager.Rows.Remove(bridge);
        manager.Upgrades[first].Add(new() { m_Upgrade = bridge });
        check(BridgeRemovalMenu.HasUpgradeEntry(manager, bridge)
            && BridgeRemovalMenu.TryHide(manager, prefabs, target, out changed) && changed
            && BridgeRemovalMenu.TryHide(manager, prefabs, target, out changed) && !changed
            && manager.Upgrades[first].Single().m_Upgrade == unrelated,
            "upgrade-only rebuild without UIObjectData is retired idempotently");
        target.asset = null;
        foreign.name = Label(owner);
        check(!BridgeRemovalNetwork.Owns(owner, target), "borrowed UI metadata cannot identify a bridge");
        var ui = new UIObject { prefab = target, m_Group = new object(), name = Label(other) };
        target.Components[typeof(UIObject)] = ui;
        check(!BridgeRemovalNetwork.Owns(owner, target), "wrong metadata owner is rejected");
        ui.name = Label(owner);
        check(BridgeRemovalNetwork.Owns(owner, target), "pathless root with private owner metadata");
        manager.Rows[bridge] = new() { m_Group = group };
        manager.Groups[group].Add(new() { m_Prefab = bridge });
        check(BridgeRemovalMenu.TryHide(manager, prefabs, target, out changed) && changed && !ui.m_IsDebugObject && ui.m_Group != null
            && manager.Groups[group].Single().m_Prefab == unrelated, "rebuilt menu hidden without editing authored UI");
        BridgeDeletionIntent.Accept(root, owner);
        check(!BridgeDeferredRemoval.ExcludedPrefab(source) && BridgeDeferredRemoval.ExcludedPrefab(target),
            "catalogue exclusion distinguishes a same-name source road");
        BridgeDeletionIntent.Cleanup(root, owner);
    }
}
