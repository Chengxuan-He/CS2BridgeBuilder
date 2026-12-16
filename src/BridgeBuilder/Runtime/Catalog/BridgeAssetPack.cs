using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Export;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Unity.Entities;
using UnityEngine;

namespace BridgeBuilder.Runtime;

/// <summary>Native pack membership, separate from the bridge prototype's DLC/mod dependencies.</summary>
internal static class BridgeAssetPack
{
    // New identity avoids changing same-CID snapshots of the historical custom-host pack.
    internal const string PrefabName = "BridgeBuilder Native Asset Pack";
    private static string? _icon;

    internal static AssetPackPrefab? Ensure(PrefabSystem prefabs, IEnumerable<string>? inspectionPaths = null, bool creating = false)
    {
        try
        {
            if (_icon == null)
            {
                // Mods can be loaded from bytes, leaving Assembly.Location empty.
                // Embed the source, then persist the complete icon rather than a mod URL.
                using var resource = typeof(Mod).Assembly.GetManifestResourceStream("BridgeBuilderPack.svg");
                if (resource == null)
                {
                    Mod.Log.Warn("Embedded BridgeBuilderPack.svg is missing from the mod assembly.");
                    return null;
                }
                using var bytes = new MemoryStream();
                resource.CopyTo(bytes);
                _icon = "data:image/svg+xml;base64," + Convert.ToBase64String(bytes.ToArray());
            }
            var icon = _icon;
            var registered = PrefabCatalog.GetAll(prefabs).OfType<AssetPackPrefab>()
                .Where(item => item != null && item.name == PrefabName).ToArray();
            var pack = registered.FirstOrDefault(BridgePackIcon.IsLocal);
            if (pack != null)
            {
                var ui = pack.GetComponent<UIObject>();
                if (ui != null && ui.prefab != pack) return null;
                if (!BridgePackIcon.Persist(pack, icon, out var error, inspectionPaths, creating))
                {
                    Mod.Log.Warn("Could not persist the native Bridge Builder pack icon: " + error);
                    return null;
                }
                if (ui == null || ui.m_Icon != icon)
                {
                    // ImageSystem reads UIObject directly. Update the shared pack only;
                    // do not recreate or reinitialize any bridge/network entity.
                    BridgePackIcon.RequireLocalWrite(pack);
                    if (ui == null) ui = pack.AddOrGetComponent<UIObject>();
                    ui.m_Icon = icon;
                }
                return pack;
            }
            if (registered.Length != 0)
            {
                Mod.Log.Warn("A different asset already uses the Bridge Builder pack name.");
                return null;
            }
            // Registration can be missing while a pack is still on disk. Preserve its identity.
            var original = Path.Combine(Application.persistentDataPath, "ImportedData", PrefabName, PrefabName + ".Prefab");
            if (BridgeFileAccess.Exists(original) || BridgeFileAccess.Exists(original + ".cid"))
            {
                Mod.Log.Warn("Existing Bridge Builder pack has not registered. Preserving " + original);
                return null;
            }
            BridgeFileAccess.RequirePackWrite(Application.persistentDataPath, PrefabName);
            pack = ScriptableObject.CreateInstance<AssetPackPrefab>();
            pack.name = PrefabName;
            pack.AddOrGetComponent<UIObject>().m_Icon = icon;
            // Give the shared pack a persistent asset ID before any bridge serializes its reference.
            BridgePrefabPersistence.Save(new[] { new PrefabCloneNode(pack, pack, false, true, null) });
            prefabs.AddOrUpdatePrefab(pack);
            if (prefabs.TryGetEntity(pack, out _)) return pack;

        }
        catch (UnauthorizedAccessException error) when (inspectionPaths != null)
        {
            if (error is BridgeRequiredFilePermissionException) throw;
            throw new BridgeRequiredFilePermissionException("prepare asset pack", PrefabName, error);
        }
        catch (Exception exception) when (!creating)
        {
            Mod.Log.Warn(exception, "Could not persist the native Bridge Builder pack icon.");
        }
        return null;
    }

    internal static void Assign(NetGeometryPrefab bridge, AssetPackPrefab pack)
    {
        // Deliberate metadata difference: generated networks belong to this pack, not the
        // selected road's pack. ContentPrerequisite and structural dependencies are untouched.
        bridge.AddOrGetComponent<AssetPackItem>().m_Packs = new[] { pack };
    }

    private static bool OwnsNetwork(NetGeometryPrefab bridge, string owner)
    {
        var asset = bridge.asset;
        if (asset == null || bridge.isReadOnly || asset.GetInstance<NetGeometryPrefab>() != bridge) return false;
        var root = Path.GetFullPath(BridgeFileAccess.Logical(Path.Combine(Application.persistentDataPath, "ImportedData")));
        var path = BridgeFileAccess.ImportedPath(Application.persistentDataPath, asset.path);
        // The dictionary below admits only these three exact identities per owner.
        var name = bridge.name;
        var stem = name == owner ? "Bridge" : BridgeAssetInfo.FileStem(name, owner);
        var comparison = BridgeFileAccess.PathComparison;
        if (!path.Equals(Path.Combine(root, owner, "Prefabs", stem + ".Prefab"), comparison)
            && !path.Equals(Path.Combine(root, name, name + ".Prefab"), comparison)
            && !path.Equals(Path.Combine(root, owner, name + ".Prefab"), comparison)) return false;
        return BridgeFileAccess.Exists(path) && string.Equals(BridgeFileAccess.ReadText(path + ".cid").Trim(),
            asset.id.guid.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    internal static void RefreshExisting(PrefabSystem prefabs, EntityManager entities, IEnumerable<string> roots)
    {
        // Protect only changed owners from stale cached writes; unrelated pack management continues.
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        // Only exact persisted ownership records and the generator's exact carried-deck names.
        // Never classify ownership from a UUID prefix or walk into shared prototype references.
        foreach (var root in roots)
        {
            if (!BridgeAssetInfo.IsPrefabName(root) || Systems.BridgeStartupAssetSystem.HasChangedOwnerFiles(root)) continue;
            owners[root] = root;
            owners[BridgeAssetInfo.CarriedDeckName(root, false)] = root;
            owners[BridgeAssetInfo.CarriedDeckName(root, true)] = root;
        }
        if (owners.Count == 0) return;
        var bridges = PrefabCatalog.GetAll(prefabs).OfType<NetGeometryPrefab>()
            .Where(item => item != null && owners.ContainsKey(item.name)).ToArray();
        Entity packEntity = Entity.Null;
        foreach (var bridge in bridges)
        {
            try
            {
                if (!prefabs.TryGetEntity(bridge, out var entity) || !entities.Exists(entity)
                    || !OwnsNetwork(bridge, owners[bridge.name])) continue;
                if (packEntity == Entity.Null)
                {
                    var pack = Ensure(prefabs);
                    if (pack == null || !prefabs.TryGetEntity(pack, out packEntity) || !entities.Exists(packEntity)) return;
                }
                // Only mirror AssetPackItem.LateInitialize. Native Save(false) recursively
                // serializes writable references. Creation and backed-up self-check own
                // persistent membership, including an absent AssetPackItem.
                var existing = entities.HasBuffer<AssetPackElement>(entity);
                if (existing)
                {
                    var current = entities.GetBuffer<AssetPackElement>(entity);
                    if (current.Length == 1 && current[0].m_Pack == packEntity) continue;
                }
                // A directory mapping can make an otherwise correct logical path
                // alias another road. Check isolation before even changing its ECS row.
                var path = BridgeFileAccess.ImportedPath(Application.persistentDataPath, bridge.asset.path);
                BridgeFileAccess.RequireOwnerWrite(Application.persistentDataPath, owners[bridge.name],
                    new[] { path, path + ".cid" });
                var buffer = existing ? entities.GetBuffer<AssetPackElement>(entity)
                    : entities.AddBuffer<AssetPackElement>(entity);
                buffer.Clear();
                buffer.Add(new AssetPackElement { m_Pack = packEntity });
            }
            catch (Exception)
            {
                // Generation diagnostics are silent; retain the external API exception boundary.
            }
        }
    }
}
