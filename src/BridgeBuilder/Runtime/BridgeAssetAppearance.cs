using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Colossal.IO.AssetDatabase;
using CS2Mods.Shared.Conversion;
using Game.Prefabs;
using Game.Rendering;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// The current native asset representation, shared by creation, explicit edits and self-check.
// No map-instance selection, custom-color buffers or render-batch override producer.
internal static class BridgeAssetAppearance
{
    internal static bool Matches(PrefabBase prefab, ColorSet palette, ColorSet? original = null)
    {
        if (!prefab.TryGet<ColorProperties>(out var colors) || !colors.active ||
            colors.m_ColorVariations?.Count != (original.HasValue ? 2 : 1)) return false;
        for (int i = 0; i < 3; i++)
        {
            if (!colors.GetColor(0, (sbyte)i).Equals(palette[i])) return false;
            if (original is { } reset && !colors.m_ColorVariations[1].m_Colors[i].Equals(reset[i])) return false;
        }
        return colors.m_VariationRanges.Equals(Unity.Mathematics.int3.zero) &&
            colors.m_AlphaRanges.Equals(Unity.Mathematics.int3.zero);
    }

    internal static ColorSet RenderPalette(RenderPrefab render, ColorSet palette)
    {
        var source = render.TryGet<ColorProperties>(out var colors) && colors.active
            ? BridgeAssetPalette.Read(colors) : BridgeAssetPalette.White;
        for (int i = 0; i < 3; i++) { var color = palette[i]; color.a = source[i].a; palette[i] = color; }
        return palette;
    }

    internal static void Prepare(NetGeometryPrefab root, BridgeAppearanceProfile profile, ColorSet palette)
    {
        BridgeAssetPalette.Set(root, palette, profile.Principal);
        foreach (var render in profile.Renders)
            BridgeAssetPalette.Set(render, RenderPalette(render, palette));
        foreach (var surface in Surfaces(root, profile))
        {
            var path = surface.GetMeta().path;
            var bytes = BridgeFileAccess.ReadBytes(path);
            var updated = BridgeAssetPaletteSurface.Apply(bytes, palette);
            if (!ReferenceEquals(bytes, updated)) File.WriteAllBytes(BridgeFileAccess.Native(path), updated);
            Refresh(surface, palette);
        }
    }

    private static IEnumerable<SurfaceAsset> Surfaces(NetGeometryPrefab root, BridgeAppearanceProfile profile)
        => profile.Renders.SelectMany(p => p.surfaceAssets).Distinct().Where(s =>
            BridgeAssetInfo.MatchesOwner(s.GetMeta().path, root.name) &&
            BridgeNativeMaterialProgram.TryIdentify(s.materialTemplateHash,
                BridgeNativeMaterialProgram.DefaultQueue(BridgeNativeMaterialProgram.NetworkPalette), out var family) &&
            family == BridgeNativeMaterialProgram.NetworkPalette);

    internal static bool Save(NetGeometryPrefab root, BridgeAppearanceProfile profile, ColorSet palette,
        string backup, bool refresh, PrefabSystem? system = null)
    {
        var nodes = new List<PrefabCloneNode>();
        var replacements = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var originals = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var surfaces = Surfaces(root, profile).ToArray();
        var swap = typeof(PrefabAsset).GetMethod("SetUninitializedInstance", BindingFlags.Instance | BindingFlags.NonPublic)!;
        bool complete = false;
        var restoreLive = new List<Action>();
        void Add(PrefabBase source, ColorSet colors, ColorSet? reset = null)
        {
            if (Matches(source, colors, reset)) return;
            if (source.asset == null || !BridgeAssetInfo.MatchesOwner(source.asset.path, root.name))
                throw new IOException("Unowned palette target: " + source.name);
            var clone = source.Clone(source.name);
            clone.asset = source.asset;
            if (source.TryGet<UIObject>(out var ui)) clone.GetComponent<UIObject>().name = ui.name;
            BridgeAssetPalette.Set(clone, colors, reset);
            nodes.Add(new PrefabCloneNode(source, clone, source == root, true, source.asset));
        }
        try
        {
            Add(root, palette, profile.Principal);
            foreach (var render in profile.Renders) Add(render, RenderPalette(render, palette));
            foreach (var surface in surfaces)
            {
                var path = surface.GetMeta().path;
                var bytes = BridgeFileAccess.ReadBytes(path);
                var updated = BridgeAssetPaletteSurface.Apply(bytes, palette);
                if (!ReferenceEquals(bytes, updated)) replacements.Add(path, updated);
            }
            if (nodes.Count == 0 && replacements.Count == 0) return false;
            foreach (var path in nodes.Select(n => n.ReplacementAsset!.path).Concat(replacements.Keys).Distinct())
                foreach (var file in new[] { path, path + ".cid" })
                {
                    var bytes = BridgeFileAccess.ReadBytes(file);
                    originals.Add(file, bytes);
                    var relative = BridgeFileAccess.Logical(file).Substring(BridgeFileAccess.Logical(Application.persistentDataPath).Length).TrimStart('\\', '/');
                    var target = Path.Combine(backup, "Appearance", relative);
                    if (BridgeFileAccess.WithinAssetStorage(target, Application.persistentDataPath)) throw new IOException("Palette backup aliases asset storage.");
                    Directory.CreateDirectory(BridgeFileAccess.Native(Path.GetDirectoryName(target)!));
                    File.WriteAllBytes(BridgeFileAccess.Native(target), bytes);
                }
            BridgePrefabPersistence.Save(nodes);
            foreach (var pair in replacements) File.WriteAllBytes(BridgeFileAccess.Native(pair.Key), pair.Value);
        if (refresh)
        {
            foreach (var node in nodes)
            {
                restoreLive.Add(BridgeAssetPalette.Capture(node.Source));
                var colors = node.Target.GetComponent<ColorProperties>();
                var value = BridgeAssetPalette.Read(colors);
                BridgeAssetPalette.Set(node.Source, value, node.Source == root ? profile.Principal : null);
                system!.UpdatePrefab(node.Source);
            }
            foreach (var surface in surfaces) Refresh(surface, palette);
        }
            complete = true;
        }
        finally
        {
            foreach (var node in nodes) swap.Invoke(node.ReplacementAsset, new object[] { node.Source });
            if (!complete)
            {
                foreach (var restore in restoreLive) restore();
                foreach (var pair in originals) File.WriteAllBytes(BridgeFileAccess.Native(pair.Key), pair.Value);
            }
        }
        return true;
    }

    private static void Refresh(SurfaceAsset surface, ColorSet palette)
    {
        surface.LoadProperties(true);
        try
        {
            var vectors = new Dictionary<string, Vector4>(surface.vectors);
            for (int i = 0; i < 3; i++)
            {
                string key = "_BridgeBuilderPalette" + i;
                var value = palette[i].linear; value.a = vectors[key].w;
                vectors[key] = value;
            }
            surface.UpdateVectors(vectors);
            if (!surface.isObjectLoaded) return;
            // Refresh the native material belonging to this persisted Surface.
            // Load on an existing object does not acquire a property lease; balance Unload explicitly.
            surface.LoadProperties(true);
            var material = surface.Load();
            try { foreach (var pair in vectors) material.SetVector(pair.Key, pair.Value); }
            finally { surface.Unload(); }
        }
        finally { surface.UnloadProperties(); }
    }
}
