using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BridgeBuilder.Bridges;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Export;
using Colossal.IO.AssetDatabase;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Runtime;

internal static class BridgePortableMigration
{
    internal enum FollowUp { None, CommitPending, RetryAfterReload, Retry }

    internal static bool Run(string owner, PrefabSystem system, AssetPackPrefab pack, string backup,
        out bool changed, out string error, out FollowUp followUp,
        BridgeInspectionAssets.Entry[] knownAssets, BridgeCreationDependencies dependencies, ISet<string> paths, bool diskReferencesRecovered = false)
    {
        changed = false; error = ""; followUp = FollowUp.None;
        bool writing = false;
        var originals = new Dictionary<string, byte[]>();
        var newFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var instances = new Dictionary<PrefabAsset, PrefabBase>();
        var identities = new Dictionary<PrefabAsset, (string Cid, string Path, string Name, int Version)>();
        var nodes = new List<PrefabCloneNode>();
        var swap = typeof(PrefabAsset).GetMethod("SetUninitializedInstance", BindingFlags.Instance | BindingFlags.NonPublic)!;
        try
        {
            var assets = knownAssets.Where(a => a.Prefab != null).ToArray();
            var root = assets.Select(a => a.Prefab).OfType<NetGeometryPrefab>().FirstOrDefault(p => p.name == owner);
            if (root == null)
            {
                followUp = FollowUp.Retry;
                error = "Canonical bridge unavailable for independent migration";
                return false;
            }
            var rootPath = assets.First(a => ReferenceEquals(a.Prefab, root)).Path;
            var metadata = BridgeInspectionMetadata.TryReadHistorical(BridgeFileAccess.ReadText(rootPath), out var stored) && stored.PrefabName == owner
                ? stored : new BridgeAssetInfo(owner, owner, "", null, "", "");
            if (metadata.Pending) followUp = FollowUp.CommitPending;
            // Dependency snapshots are byte-identical external assets, not conversion targets.
            var privateAssets = assets.Where(a => !BridgeInspectionPaths.IsDependencyPath(a.Path, owner)).ToArray();
            var networks = privateAssets.Select(a => a.Prefab).OfType<NetGeometryPrefab>().Distinct().ToArray();
            foreach (var source in networks.OrderBy(p => p == root ? 0 : 1))
            {
                var ui = source.GetComponent<UIObject>();
                var gate = source.GetComponent<Unlockable>();
                var needsUnlock = gate == null || !gate.m_IgnoreDependencies;
                var needsIcon = source == root && BridgePresentationIcons.Unavailable(ui?.m_Icon);
                if (needsIcon && BridgePresentationIcons.MissingPackaged(ui?.m_Icon))
                {
                    followUp = FollowUp.Retry;
                    error = "Packaged bridge icon unavailable: " + ui?.m_Icon;
                    return false;
                }
                var needsMetadata = source == root && ui?.name != BridgeAssetMetadata.Encode(metadata);
                var packs = source.GetComponent<AssetPackItem>()?.m_Packs;
                var needsPack = packs == null || packs.Length != 1 || packs[0] != pack;
                var needsCleanup = source.components.Any(c => c is BridgeConstructionCost || c is ManualUnlockable
                    || (c != null && PrefabGraphCloner.ShouldStripComponent(c, false)));
                if (!needsUnlock && !needsIcon && !needsMetadata && !needsPack && !needsCleanup) continue;
                if (diskReferencesRecovered)
                {
                    followUp = FollowUp.RetryAfterReload;
                    error = "Current-format migration cannot safely serialize cached references after disk dependency recovery";
                    return false;
                }
                if (source.asset == null || !BridgeAssetInfo.MatchesOwner(source.asset.path, owner))
                    throw new BridgePathConflictException("Unowned migration target: " + source.name);
                var target = (NetGeometryPrefab)(PrefabGraphCloner.CopyProviderForEdit(source) ?? source.Clone(source.name));
                target.asset = source.asset;
                instances[source.asset] = source;
                identities[source.asset] = (source.asset.id.guid.ToString(), source.asset.path, source.name, source.version);
                nodes.Add(new PrefabCloneNode(source, target, source == root, true, source.asset));
                if (needsUnlock)
                {
                    // Each network has its own missing fields. Never rebuild a valid sibling's rule.
                    BridgeUnlockExpression rule;
                    var read = source.GetComponent<ManualUnlockable>() != null
                        ? BridgeInspectionUnlock.Read(source, system, system.EntityManager, out rule)
                        : BridgeUnlockSnapshot.Capture(source, system, system.EntityManager, out rule);
                    if (!read) { error = "Unlock conditions unavailable: " + source.name; return false; }
                    var created = new List<PrefabBase>();
                    if (!BridgeNativeUnlock.Apply(target, rule, system, created, out error)) return false;
                    nodes.AddRange(created.Select(p => new PrefabCloneNode(p, p, false, true, null)));
                }
                else target.Remove<ManualUnlockable>();
                if (needsIcon)
                {
                    if (!BridgeStyleCatalog.Scanned)
                        BridgeStyleCatalog.Rebuild(system, assets.Select(a => a.Prefab!.name).ToArray());
                    var variant = BridgeStyleCatalog.Find(metadata.StyleId)?.Select(NetWidth.RoadSurfaceOf(root),
                        forRoad: root is RoadPrefab, doubleDeck: root.GetComponent<AuxiliaryNets>() != null).Variant;
                    var icon = variant?.RecordedIcon ?? variant?.Donor.GetComponent<UIObject>()?.m_Icon;
                    if (BridgePresentationIcons.Unavailable(icon))
                    {
                        // Missing presentation input cannot establish broken geometry or ownership.
                        followUp = FollowUp.Retry;
                        error = "Original bridge icon unavailable: " + source.name;
                        return false;
                    }
                    target.AddOrGetComponent<UIObject>().m_Icon = icon!;
                }
                // Native Clone recreates components with their type names. Preserve the persisted
                // root metadata even when another field (unlock, icon, pack or cleanup) caused this clone.
                if (source == root) target.AddOrGetComponent<UIObject>().name = BridgeAssetMetadata.Encode(metadata);
                if (needsPack) BridgeAssetPack.Assign(target, pack);
            }
            // Private non-network components can also come from a different historical version.
            foreach (var source in privateAssets.Select(a => a.Prefab!).Distinct().Where(p => p is not NetGeometryPrefab))
            {
                if (!source.components.Any(c => c is BridgeConstructionCost
                    || (c != null && PrefabGraphCloner.ShouldStripComponent(c, false)))) continue;
                if (diskReferencesRecovered)
                {
                    followUp = FollowUp.RetryAfterReload;
                    error = "Current-format migration cannot safely serialize cached references after disk dependency recovery";
                    return false;
                }
                if (source.asset == null || !BridgeAssetInfo.MatchesOwner(source.asset.path, owner))
                    throw new BridgePathConflictException("Unowned migration target: " + source.name);
                var target = PrefabGraphCloner.CopyProviderForEdit(source) ?? source.Clone(source.name);
                target.asset = source.asset;
                instances[source.asset] = source;
                identities[source.asset] = (source.asset.id.guid.ToString(), source.asset.path, source.name, source.version);
                nodes.Add(new PrefabCloneNode(source, target, false, true, source.asset));
            }
            foreach (var node in nodes)
            {
                node.Target.Remove<BridgeConstructionCost>();
                BridgeNativePresentation.Prepare(node.Target);
            }
            // Complete every independent check before taking a no-Prefab-write path.
            if (nodes.Count == 0)
            {
                if (!BridgeNativePresentation.Validate(owner, assets.Select(a => a.Prefab!), out error, dependencies)) return false;
                if (BridgeNativePresentation.EnsureDescriptions(metadata, out changed, out error, assets.Select(a => a.Prefab!), paths)) return true;
                followUp = FollowUp.Retry;
                return false;
            }
            // Back up every existing file that this transaction may replace, including CID sidecars.
            foreach (var node in nodes)
            {
                var assetPath = node.ReplacementAsset?.path ?? node.Target.asset?.path
                    ?? Path.Combine(Application.persistentDataPath, BridgePrefabPersistence.RelativePathFor(node.Target.name));
                assetPath = BridgeFileAccess.LogicalUnder(assetPath, Path.Combine(Application.persistentDataPath,"ImportedData",owner));
                if (!BridgeAssetInfo.MatchesOwner(assetPath, owner)) throw new BridgePathConflictException("Unowned migration target: " + assetPath);
                foreach (var path in new[] { assetPath, assetPath + ".cid" })
                {
                    if (!BridgeFileAccess.Exists(path)) { newFiles.Add(path); continue; }
                    if (originals.ContainsKey(path)) continue;
                    var bytes = BridgeFileAccess.ReadBytes(path); originals[path] = bytes;
                    var relative = BridgeFileAccess.Logical(path).Substring(BridgeFileAccess.Logical(Application.persistentDataPath).Length).TrimStart('\\', '/');
                    var saved = Path.Combine(backup, "Portable", relative);
                    if (BridgeFileAccess.WithinAssetStorage(saved, Application.persistentDataPath)) throw new BridgePathConflictException("Backup aliases asset storage: " + saved);
                    Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(saved)!));
                    File.WriteAllBytes(BridgeFileAccess.Native(saved), bytes);
                }
            }
            BridgeFileAccess.RequireOwnerWrite(Application.persistentDataPath, owner, originals.Keys.Concat(newFiles));
            writing = true;
            BridgePrefabPersistence.Save(nodes);
            // Migration augments the existing asset. Root/deck identity and sidecar bytes are immutable.
            foreach (var pair in identities)
            {
                var expected = pair.Value;
                if (!BridgeSerializedReferences.TryRead(BridgeFileAccess.ReadText(expected.Path), out var document)
                    || document.Name != expected.Name
                    || (originals.TryGetValue(expected.Path + ".cid", out var cidBytes)
                        && !BridgeFileAccess.ReadBytes(expected.Path + ".cid").SequenceEqual(cidBytes)))
                { error = "Migration changed an existing bridge identity; restoring original files"; return false; }
            }
            var savedAssets = new List<PrefabAsset>();
            foreach (var node in nodes)
            {
                var asset = node.Target.asset;
                if (asset == null || !BridgeAssetInfo.MatchesOwner(asset.path, owner))
                    throw new IOException("Persisted bridge asset unavailable: " + node.Target.name);
                if (BridgeFileAccess.ReadText(asset.path).Contains(", BridgeBuilder\""))
                { error = "Persisted bridge still contains a Bridge Builder component"; return false; }
                savedAssets.Add(asset);
            }
            foreach (var asset in savedAssets)
            {
                dependencies.Record(asset);
                paths.Add(asset.path);
                paths.Add(asset.path + ".cid");
            }
            if (!BridgeDependencyPersistence.Save(owner, savedAssets.Select(a => a.id.guid.ToString()), dependencies, out _, out error, out _)
                || !BridgeNativePresentation.Validate(owner, assets.Select(a => a.Prefab!).Concat(nodes.Select(n => n.Target)), out error, dependencies)) return false;
            if (!BridgeNativePresentation.EnsureDescriptions(metadata, out _, out error, assets.Select(a => a.Prefab!).Concat(nodes.Select(n => n.Target)), paths))
            {
                followUp = FollowUp.RetryAfterReload;
                return false;
            }
            changed = true;
            return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            followUp = writing ? FollowUp.RetryAfterReload : FollowUp.Retry;
            error = exception.Message;
            return false;
        }
        finally
        {
            // Restore cached instances: this pass changes files, never publishes replacement live networks.
            foreach (var pair in instances)
                try { swap.Invoke(pair.Key, new object[] { pair.Value }); }
                catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error(exception, $"Could not restore cached bridge instance UUID={owner}"); }
            if (writing && !changed)
            {
                foreach (var pair in originals)
                    try { File.WriteAllBytes(BridgeFileAccess.Native(pair.Key), pair.Value); }
                    catch (Exception exception) when (exception is not UnauthorizedAccessException) { followUp = FollowUp.RetryAfterReload; error += "; original restore failed: " + pair.Key + ": " + exception.Message; }
                // A failed migration must not leave orphan sections that next startup mistakes
                // for a damaged bridge. Only remove paths absent before this transaction.
                foreach (var path in newFiles)
                    try { File.Delete(BridgeFileAccess.Native(path)); }
                    catch (Exception exception) when (exception is not UnauthorizedAccessException) { followUp = FollowUp.RetryAfterReload; error += "; new file rollback failed: " + path + ": " + exception.Message; }
                foreach (var directory in newFiles.Select(Path.GetDirectoryName).Distinct())
                    try
                    {
                        if (directory != null && Directory.Exists(BridgeFileAccess.Native(directory))
                            && !Directory.EnumerateFileSystemEntries(BridgeFileAccess.Native(directory)).Any())
                            Directory.Delete(BridgeFileAccess.Native(directory));
                    }
                    catch (Exception exception) when (exception is not UnauthorizedAccessException) { followUp = FollowUp.RetryAfterReload; error += "; empty directory cleanup failed: " + exception.Message; }
            }
        }
    }
}
