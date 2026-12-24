#if DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BridgeBuilder.Bridges;
using BridgeBuilder.Systems;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// Explicit diagnostic only. No generation, native loading, registration or source writes.
// Raw snapshots use .bin: the user asset database recursively imports .Prefab files
// even inside ModsData, before their external providers have been registered.
// A request present at ready main menu, or after a world catalogue settles, is consumed once.
internal static class BridgeCatalogCapture
{
    private static string? _pendingFolder;

    internal static void TryWrite(PrefabSystem prefabs, bool refresh)
    {
        string root = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder");
        string request = Path.Combine(root, "CatalogCapture.request");
        if (!File.Exists(request))
        {
            _pendingFolder = null;
            return;
        }
        // A locked request is still pending. Reuse its empty destination until claimed.
        string folder = _pendingFolder ?? Path.Combine(root, "CatalogCaptures", Guid.NewGuid().ToString("N"));
        bool claimed = false;
        try
        {
            Directory.CreateDirectory(folder);
            File.Move(request, Path.Combine(folder, "request.txt"));
            claimed = true;
            _pendingFolder = null;
            using var errors = Writer(folder, "errors.tsv", "subject\terror");
            if (refresh)
            {
                var roads = RoadBuilderCompatibility.FindRoads(prefabs);
                BridgeStyleCatalog.Rebuild(prefabs, BridgeAssetCatalog.Load().Select(x => x.PrefabName).ToArray());
                DeckCatalog.Rebuild(prefabs, roads);
            }
            File.WriteAllText(Path.Combine(folder, "identity.txt"),
                "utc=" + DateTime.UtcNow.ToString("O") + "\nmodule=" + typeof(BridgeCatalogCapture).Assembly.ManifestModule.ModuleVersionId
                + "\ncatalogScanned=" + DeckCatalog.Scanned + "\nmode=" + Game.SceneFlow.GameManager.instance.gameMode
                + "\nEvidence: loaded catalogue and read-only source graph; no combination was generated, migrated or cold-loaded.\n"
                + "Elevated selections use the ordinary Edge+Elevated source flags, not every upgrade/node state.\n"
                + "All-state graph edges are separately labelled; their presence does not prove a generated owner persists them.\n");
            using var decks = Writer(folder, "decks.tsv", "id\tname\tkind\twidth\tcid\tpath\tbuiltin\tsubscribed\tsource\tsourceAvailable");
            using var registered = Writer(folder, "registered-networks.tsv", "id\ttype\tcid\tpath\tadmittedDeck\tbridgeComponent");
            var admitted = new HashSet<PrefabBase>(DeckCatalog.Decks.Select(d => d.Prefab));
            foreach (var network in PrefabCatalog.GetAll(prefabs).OfType<NetGeometryPrefab>())
                Row(registered, network.name, network.GetType().FullName, Cid(network), network.asset?.path,
                    admitted.Contains(network), network.GetComponent<Bridge>() != null);
            using var styles = Writer(folder, "styles.tsv", "id\tname\tinstalled\tsingle\tdouble\trequiredSources\tvariants");
            using var nodes = Writer(folder, "nodes.tsv", "key\tname\ttype\tcid\tpath\tbuiltin\tsubscribed\tplatformId");
            using var edges = Writer(folder, "edges.tsv", "road\tfrom\tto\trelation");
            using var selected = Writer(folder, "elevated.tsv", "road\tpiece\tcid");
            using var assets = Writer(folder, "assets.tsv", "cid\ttype\tpath\tbuiltin\tpackaged\tplatformId\tserializedCopy\treferences");
            using var widths = Writer(folder, "elevated-width.tsv", "road\tdetail");
            var seenAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenNodes = new HashSet<PrefabBase>();
            var widthSystem = prefabs.World.GetOrCreateSystemManaged<BridgeRoadWidthSystem>();
            foreach (var style in BridgeStyleCatalog.Styles)
                Row(styles, style.Id, style.DisplayName, style.IsInstalled,
                    style.Variants.Any(v => v.IsAvailable && !v.IsDoubleDeck),
                    style.Variants.Any(v => v.IsAvailable && v.IsDoubleDeck), string.Join("&", style.Dependencies.Select(group => string.Join("|", group))),
                    string.Join("|", style.Variants.Select(v => v.Name + ":available=" + v.IsAvailable + ":double=" + v.IsDoubleDeck)));
            foreach (var deck in DeckCatalog.Decks)
            {
                try
                {
                    var source = BridgePrototypeSource.Inspect(deck.Prefab);
                    Row(decks, deck.Id, deck.DisplayName, deck.Kind, deck.Width, Cid(deck.Prefab), deck.Prefab.asset?.path,
                        deck.Prefab.isBuiltin, deck.Prefab.isSubscribedMod, source.Key, source.IsAvailable);
                    var detail = new List<string>();
                    try
                    {
                        widthSystem.Read(deck.Prefab, detail,
                            observeSelectedPiece: piece => Row(selected, deck.Id, Key(piece), Cid(piece)));
                    }
                    catch (Exception error) { Row(errors, deck.Id + ":elevated", error); }
                    foreach (var line in detail) Row(widths, deck.Id, line);
                    var pending = new Queue<PrefabBase>();
                    var visited = new HashSet<PrefabBase>();
                    pending.Enqueue(deck.Prefab);
                    while (pending.Count != 0)
                    {
                        var value = pending.Dequeue();
                        if (!visited.Add(value)) continue;
                        try
                        {
                            if (seenNodes.Add(value))
                            {
                                Row(nodes, Key(value), value.name, value.GetType().FullName, Cid(value), value.asset?.path,
                                    value.isBuiltin, value.isSubscribedMod, value.asset?.GetMeta().platformID);
                                if (value.asset != null) ReadAsset(value.asset);
                            }
                            var components = new List<ComponentBase>();
                            value.GetComponents(components);
                            // PrefabBase itself also carries native serialized references.
                            components.Add(value);
                            foreach (var component in components.Distinct())
                            {
                                var dependencies = new List<PrefabBase>();
                                component.GetDependencies(dependencies);
                                foreach (var child in dependencies.Where(x => x != null).Distinct())
                                {
                                    if (child is not NetSectionPrefab && child is not NetPiecePrefab && child is not RenderPrefab) continue;
                                    Row(edges, deck.Id, Key(value), Key(child), "all-state:" + component.GetType().Name);
                                    pending.Enqueue(child);
                                }
                            }
                        }
                        catch (Exception error) { Row(errors, deck.Id + ":" + Key(value), error); }
                    }
                }
                catch (Exception error) { Row(errors, deck.Id, error); }
            }
            Mod.Log.Info("Read-only catalogue capture complete: " + folder);

            void ReadAsset(AssetData asset)
            {
                string cid = asset.id.guid.ToString();
                if (!seenAssets.Add(cid)) return;
                try
                {
                    var meta = asset.GetMeta();
                    string copy = "", type = asset.GetType().FullName ?? "";
                    string[] references = Array.Empty<string>();
                    // Geometry payload bytes are not required to observe identity. Do not load meshes.
                    if (!asset.isBuiltin && meta.extension.Equals(".Prefab", StringComparison.OrdinalIgnoreCase))
                    {
                        using var stream = asset.GetReadStream();
                        using var bytes = new MemoryStream();
                        stream.CopyTo(bytes);
                        var payload = bytes.ToArray();
                        references = BridgeDependencyCopies.References(payload).Distinct().ToArray();
                        if (BridgeSerializedReferences.TryRead(Encoding.UTF8.GetString(payload), out var document)) type = document.TypeName;
                        copy = "Sources/" + cid + ".bin";
                        Directory.CreateDirectory(Path.Combine(folder, "Sources"));
                        File.WriteAllBytes(Path.Combine(folder, copy), payload);
                    }
                    Row(assets, cid, type, asset.path, asset.isBuiltin, meta.packaged, meta.platformID, copy, string.Join("|", references));
                    foreach (var reference in references)
                    {
                        if (!AssetDatabase.global.TryGetAsset(Colossal.Hash128.Parse(reference), out AssetData child))
                        { Row(errors, cid, "Unresolved serialized CID:" + reference); continue; }
                        var extension = child.GetMeta().extension;
                        if (extension.Equals(".Geometry", StringComparison.OrdinalIgnoreCase)) ReadAsset(child);
                        else if (child is PrefabAsset prefabAsset)
                        {
                            var cached = prefabAsset.GetInstance<PrefabBase>();
                            if (cached is NetSectionPrefab or NetPiecePrefab or RenderPrefab) ReadAsset(child);
                            else if (cached == null) Row(errors, cid, "Serialized Prefab reference has no cached instance: " + reference);
                        }
                    }
                }
                catch (Exception error) { Row(errors, cid, error); }
            }
        }
        catch (Exception error)
        {
            if (!claimed)
            {
                if (_pendingFolder == null)
                    Mod.Log.Warn(error, "Unable to claim catalogue capture request. Retry at the next explicit refresh.");
                _pendingFolder = folder;
                return;
            }
            Mod.Log.Warn(error, "Read-only catalogue capture failed: " + folder);
            try { if (Directory.Exists(folder)) File.WriteAllText(Path.Combine(folder, "failure.txt"), error.ToString()); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static string Cid(PrefabBase value) => value.asset?.id.guid.ToString() ?? "";
    private static string Key(PrefabBase value) => value.GetType().Name + ":" + value.name + ":" + Cid(value);
    private static StreamWriter Writer(string folder, string name, string header)
    { var result = new StreamWriter(Path.Combine(folder, name), false, Encoding.UTF8); result.WriteLine(header); return result; }
    private static void Row(StreamWriter writer, params object?[] values) => writer.WriteLine(string.Join("\t", values.Select(value =>
        Convert.ToString(value, CultureInfo.InvariantCulture)?.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n") ?? "")));
}
#endif
