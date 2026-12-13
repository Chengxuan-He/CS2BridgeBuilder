using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Colossal.IO.AssetDatabase;
using Game.Prefabs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// A working deck is never a publication target. Only the bridge owns its
// composed components, and only the two explicit deck roles can become roots.
internal sealed class BridgeDeckProducts
{
    internal readonly NetGeometryPrefab Main;
    private readonly NetGeometryPrefab? _carried;

    private BridgeDeckProducts(NetGeometryPrefab main, NetGeometryPrefab? carried)
    {
        Main = main;
        _carried = carried;
    }

    internal static BridgeDeckProducts Create(List<PrefabCloneNode> nodes, string owner,
        NetGeometryPrefab main, NetGeometryPrefab? carried)
    {
        if (!BridgeAssetInfo.IsPrefabName(owner) || main.name != owner ||
            (carried != null && !BridgeAssetInfo.IsCarriedDeckName(owner, carried.name)))
            throw new InvalidOperationException("Invalid bridge deck identity.");

        var roots = nodes.Where(n => n.IsRoot).ToArray();
        if (roots.Length != (carried == null ? 1 : 2) || roots.Count(n => n.Target == main) != 1 ||
            (carried != null && (main == carried || roots.Count(n => n.Target == carried) != 1)))
            throw new InvalidOperationException("Unexpected bridge deck roles.");
        foreach (var root in roots)
        {
            var deck = root.Target;
            if (!root.NeedsSave || root.ReplacementAsset != null || deck.asset != null || deck.isBuiltin ||
                nodes.Any(n => n.Source == deck || (n != root && n.Target == deck)) ||
                deck.components.Any(c => c == null || c.prefab != deck || roots.Any(r => r.Source.components.Contains(c))))
                throw new InvalidOperationException($"Bridge deck '{deck.name}' is not privately owned.");
        }

        var products = new Dictionary<PrefabBase, NetGeometryPrefab>();
        try
        {
            foreach (var root in roots)
            {
                var work = root.Target;
                var bridge = (NetGeometryPrefab)ScriptableObject.CreateInstance(work.GetType());
                products.Add(work, bridge);
                foreach (var field in SerializedFields.Of(work.GetType()))
                    if (field.Name != nameof(PrefabBase.components) && field.Name != nameof(PrefabBase.isDirty))
                        field.SetValue(bridge, field.GetValue(work));
                bridge.name = work.name;
                bridge.prefab = bridge;
                bridge.isDirty = true;
            }
            foreach (var work in products.Keys)
                foreach (var nets in work.components.OfType<AuxiliaryNets>())
                {
                    if (nets.m_AuxiliaryNets == null) continue;
                    var links = (AuxiliaryNetInfo[])nets.m_AuxiliaryNets.Clone();
                    for (var i = 0; i < links.Length; i++)
                    {
                        var link = links[i];
                        if (link?.m_Prefab == null || !products.TryGetValue(link.m_Prefab, out var other)) continue;
                        var copy = new AuxiliaryNetInfo();
                        foreach (var field in SerializedFields.Of(typeof(AuxiliaryNetInfo)))
                            field.SetValue(copy, field.GetValue(link));
                        copy.m_Prefab = other;
                        links[i] = copy;
                    }
                    nets.m_AuxiliaryNets = links;
                }
        }
        catch
        {
            foreach (var product in products.Values) UnityEngine.Object.DestroyImmediate(product);
            throw;
        }

        var result = new BridgeDeckProducts(products[main], carried == null ? null : products[carried]);
        foreach (var root in roots)
        {
            var work = root.Target;
            var product = products[work];
            // A provider may also have a serialized alias to the component list.
            product.components = work.components;
            work.components = new List<ComponentBase>();
            foreach (var component in product.components) component.prefab = product;
            nodes[nodes.IndexOf(root)] = new PrefabCloneNode(product, product, true, true, null);
            UnityEngine.Object.DestroyImmediate(work);
        }
        return result;
    }

    // PrefabAsset.CanReference may add any unregistered prefab on sight.
    // Follow records by identity, stopping at every external prefab boundary.
    internal static void RequireBoundNetworks(IReadOnlyList<PrefabCloneNode> nodes, BridgeDeckProducts? products)
    {
        var planned = new HashSet<PrefabBase>(nodes.Where(n => n.NeedsSave).Select(n => n.Target),
            ReferenceEqualityComparer<PrefabBase>.Instance);
        var roots = new HashSet<PrefabBase>(ReferenceEqualityComparer<PrefabBase>.Instance);
        var fields = new Dictionary<Type, FieldInfo[]>();
        var seen = new HashSet<object>(ReferenceEqualityComparer<object>.Instance);
        var pending = new Stack<object>();
        foreach (var node in nodes)
        {
            if (!node.NeedsSave) continue;
            if (node.Target is NetGeometryPrefab network)
            {
                // New networks need proof from this composition. Existing owner
                // edits use a separate clone bound to the original asset.
                bool valid = products != null
                    ? node.IsRoot && node.ReplacementAsset == null && network.asset == null &&
                      (ReferenceEquals(network, products.Main) || ReferenceEquals(network, products._carried))
                    : node.Source != network && node.ReplacementAsset != null &&
                      node.Source.asset == node.ReplacementAsset && network.asset == node.ReplacementAsset;
                if (!valid || !roots.Add(network))
                    throw new InvalidOperationException($"Unexpected network output '{network.name}'.");
            }
        }
        if (products != null && (!roots.Contains(products.Main) ||
            (products._carried != null && !roots.Contains(products._carried))))
            throw new InvalidOperationException("A bridge deck is missing from the save plan.");
        foreach (var owner in planned)
        {
            // A component is serialized inline, so its membership must be
            // checked in the context of the particular file being written.
            seen.Clear();
            pending.Push(owner);
            while (pending.Count != 0)
            {
                var item = pending.Pop();
                if (!seen.Add(item)) continue;
                if (item is ComponentBase component && !(component is PrefabBase) &&
                    (component == null || !ReferenceEquals(component.prefab, owner) ||
                     !owner.components.Any(member => ReferenceEquals(member, component))))
                    throw new InvalidOperationException("A serialized component is not attached to its owner.");
                if (item is IEnumerable items && SerializedContainers.TryVisit(items, Visit)) continue;
                var type = item.GetType();
                if (!fields.TryGetValue(type, out var members))
                    fields[type] = members = SerializedFields.Of(type).Where(f => CanReference(f.FieldType)).ToArray();
                foreach (var field in members) Visit(field.GetValue(item));
            }
        }

        void Visit(object? item)
        {
            if (item is PrefabBase prefab)
            {
                if (prefab == null) throw new InvalidOperationException("A bridge references a discarded prefab.");
                var allowed = prefab is NetGeometryPrefab ? roots : planned;
                if (!allowed.Contains(prefab) && prefab.asset == null && !prefab.isBuiltin)
                    throw new InvalidOperationException($"Unbound bridge dependency '{prefab.name}' escaped the save plan.");
                return;
            }
            // The native resolver checks IPrefabBase, even for provider types
            // outside Game.Prefabs.PrefabBase that cannot enter our write plan.
            if (item is UnityEngine.Object obj && item is IPrefabBase external)
            {
                if (obj == null || (external.asset == null && !external.isBuiltin))
                    throw new InvalidOperationException("An external prefab has no persistent identity.");
                return;
            }
            if (item == null || (item is UnityEngine.Object && !(item is ComponentBase))) return;
            if (CanReference(item.GetType())) pending.Push(item);
        }

        static bool CanReference(Type type) => !type.IsPrimitive && !type.IsEnum && type != typeof(string) &&
            (!type.IsValueType || type.Assembly != typeof(int).Assembly || type.IsGenericType);
    }
}
