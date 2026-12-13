using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Colossal.IO.AssetDatabase;
using UnityEngine;

namespace BridgeBuilder.Runtime;

internal static class BridgeReceiverMigration
{
    internal static bool Run(string owner, IEnumerable<string> paths, string backup, out bool changed, out string error)
    {
        changed = false; error = "";
        var originals = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var written = new List<string>();
        try
        {
            var files = paths.Where(p => BridgeAssetInfo.MatchesOwner(p, owner)).ToArray();
            var cids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // Dependency Prefabs belong to their original providers and may use a
            // binary native format. Only private generated Prefabs define our mechanism.
            foreach (var path in files.Where(p => p.EndsWith(".Prefab", StringComparison.OrdinalIgnoreCase)
                && !BridgeInspectionPaths.IsDependencyPath(p, owner)))
            {
                if (!BridgeSerializedReferences.TryRead(BridgeFileAccess.ReadText(path), out var prefab))
                    throw new InvalidDataException("Receiver migration cannot read Prefab: " + path);
                if (prefab.Name.StartsWith(owner + " Mechanism", StringComparison.Ordinal)) cids.UnionWith(prefab.SurfaceIdentities());
            }
            if (cids.Count == 0) return true;
            var replacements = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in files.Where(p => p.EndsWith(".Surface", StringComparison.OrdinalIgnoreCase)))
            {
                string sidecar = path + ".cid";
                if (!BridgeFileAccess.Exists(sidecar) || !cids.Contains(BridgeFileAccess.ReadText(sidecar).Trim())) continue;
                var bytes = BridgeFileAccess.ReadBytes(path);
                if (!BridgeCurrentProgramSurface.TryReadSurfaceIdentity(bytes, out int template, out int? queue, out _, out var reason))
                    throw new InvalidDataException(reason);
                var material = AssetDatabase.global.resources.materialLibrary.GetMaterial(template);
                if (!BridgeMovableDecalReceiver.Supports(material) || (queue.HasValue && queue.Value > 2500)) continue;
                var current = BridgeReceiverSurfaceFormat.Upgrade(bytes);
                if (ReferenceEquals(bytes, current)) continue;
                originals.Add(path, bytes); originals.Add(sidecar, BridgeFileAccess.ReadBytes(sidecar));
                replacements.Add(path, current);
            }
            if (originals.Count != 0)
                BridgeFileAccess.RequireOwnerWrite(Application.persistentDataPath, owner, originals.Keys);
            // Complete all backups before the first write. CID sidecars are backed up but never rewritten.
            foreach (var pair in originals)
            {
                var relative = BridgeFileAccess.Logical(pair.Key).Substring(BridgeFileAccess.Logical(Application.persistentDataPath).Length).TrimStart('\\', '/');
                var saved = Path.Combine(backup, "Receivers", relative);
                if (BridgeFileAccess.WithinAssetStorage(saved, Application.persistentDataPath)) throw new IOException("Receiver backup aliases asset storage.");
                Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(saved)!));
                File.WriteAllBytes(BridgeFileAccess.Native(saved), pair.Value);
            }
            foreach (var pair in replacements)
            {
                written.Add(pair.Key);
                File.WriteAllBytes(BridgeFileAccess.Native(pair.Key), pair.Value);
            }
            changed = replacements.Count != 0;
            BridgeInspectionLog.Info($"Movable receiver inspection UUID={owner}; referencedSurfaces={cids.Count}; updatedSurfaces={replacements.Count}; current-format assets retained unchanged.");
            return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { error = "Receiver material migration: " + exception.Message; return false; }
        finally
        {
            if (!changed)
                foreach (var path in written)
                    try { File.WriteAllBytes(BridgeFileAccess.Native(path), originals[path]); }
                    catch (Exception exception) when (exception is not UnauthorizedAccessException) { error += "; receiver rollback: " + exception.Message; }
        }
    }
}
