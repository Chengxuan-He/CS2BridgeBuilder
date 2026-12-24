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
            colors.m_ColorVariations?.Count != (original.HasValue ? 2 : 1) ||
            colors.m_ChannelsBinding?.Count != 3 ||
            !BridgeAppearanceState.Complete(colors.m_ColorVariations[0]?.m_Colors) ||
            original.HasValue && !BridgeAppearanceState.Complete(colors.m_ColorVariations[1]?.m_Colors)) return false;
        for (int i = 0; i < 3; i++)
        {
            if (colors.m_ChannelsBinding[i]?.m_ChannelId != i || !colors.GetColor(0, (sbyte)i).Equals(palette[i])) return false;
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

    private static void RequireOwnedColors(PrefabBase target)
    {
        if (target.TryGet<ColorProperties>(out var colors) && (colors == null || colors.prefab != target))
            throw new InvalidDataException("Unowned palette component on " + target.name);
    }

    internal static void Prepare(NetGeometryPrefab root, string style, ColorSet? requested,
        IEnumerable<PrefabCloneNode> nodes, Func<SurfaceAsset, bool> ownsSurface)
    {
        if (BridgeAppearanceProfile.AuditedChannels(style) is not > 0) return;
        var generated = new HashSet<PrefabBase>(nodes.Where(n => n.NeedsSave).Select(n => n.Target),
            CS2Mods.Shared.Infrastructure.ReferenceEqualityComparer<PrefabBase>.Instance);
        if (!generated.Contains(root)) throw new InvalidOperationException("Unowned bridge palette root.");
        if (BridgeAppearanceProfile.Read(root, style, generated) is not { } profile) return;
        RequireOwnedColors(root);
        foreach (var render in profile.Renders) RequireOwnedColors(render);
        var palette = requested ?? profile.Principal;
        var renders = profile.Renders.Select(render => (Render: render, Palette: RenderPalette(render, palette))).ToArray();
        var surfaces = Surfaces(root, profile, ownsSurface).ToArray();
        var paths = surfaces.Select(surface => surface.GetMeta().path).ToArray();
        if (paths.Length > 0) RequireOwner(root, paths);
        var edits = new BridgeAssetEdits();
        try
        {
            // Prepare every patch before changing the first generated descriptor.
            var patches = surfaces.Select((surface, index) =>
            {
                var bytes = BridgeFileAccess.ReadBytes(paths[index]);
                return (Surface: surface, Path: paths[index], Original: bytes,
                    Updated: BridgeAssetPaletteSurface.Apply(bytes, palette), Previous: CaptureVectors(surface));
            }).ToArray();
            // These are unpublished owner clones. Source prefabs must stay untouched.
            edits.OnRollback(BridgeAssetPalette.Capture(root));
            BridgeAssetPalette.Set(root, palette, profile.Principal);
            foreach (var item in renders)
            {
                edits.OnRollback(BridgeAssetPalette.Capture(item.Render));
                BridgeAssetPalette.Set(item.Render, item.Palette);
            }
            foreach (var patch in patches)
            {
                if (!ReferenceEquals(patch.Original, patch.Updated))
                {
                    edits.Protect(patch.Path, patch.Original);
                    BridgeAssetEdits.Replace(patch.Path, patch.Updated);
                }
                Refresh(edits, patch.Surface, patch.Previous, palette);
            }
        }
        catch (Exception failure) { edits.Rollback(failure); throw; }
    }

    private static void RequireOwner(NetGeometryPrefab root, IEnumerable<string> paths)
    {
        var game = Application.persistentDataPath;
        var destinations = paths.Select(path => BridgeFileAccess.LogicalUnder(path, game));
        BridgeFileAccess.RequireOwnerWrite(game, root.name, destinations.SelectMany(path =>
        {
            if (BridgeAssetInfo.IsDependencyPath(path, root.name))
                throw new BridgePathConflictException("A shared dependency cannot be recolored: " + path);
            return new[] { path, path + ".cid" };
        }));
    }

    private static IEnumerable<SurfaceAsset> Surfaces(NetGeometryPrefab root, BridgeAppearanceProfile profile,
        Func<SurfaceAsset, bool>? ownsSurface = null)
        => profile.Renders.SelectMany(p => p.surfaceAssets ??
            throw new InvalidDataException("Unavailable palette Surface slots on " + p.name))
            .Select(s => s ?? throw new InvalidDataException("Unavailable palette Surface on " + root.name))
            .Where(s => ownsSurface == null || ownsSurface(s))
            .Distinct().Where(s => BridgeNativeMaterialProgram.TryIdentify(s.materialTemplateHash,
                BridgeNativeMaterialProgram.DefaultQueue(BridgeNativeMaterialProgram.NetworkPalette), out var family) &&
                family == BridgeNativeMaterialProgram.NetworkPalette);

    internal static bool Save(NetGeometryPrefab root, BridgeAppearanceProfile profile, ColorSet palette,
        string backup, bool refresh, PrefabSystem? system = null)
    {
        if (refresh && system == null) throw new InvalidOperationException("Missing live palette refresh system.");
        var nodes = new List<PrefabCloneNode>();
        var replacements = new Dictionary<string, byte[]>(BridgeFileAccess.PathComparer);
        var originals = new Dictionary<string, byte[]>(BridgeFileAccess.PathComparer);
        var surfaces = Surfaces(root, profile).ToArray();
        var swap = typeof(PrefabAsset).GetMethod("SetUninitializedInstance", BindingFlags.Instance | BindingFlags.NonPublic);
        var edits = new BridgeAssetEdits();
        void Add(PrefabBase source, ColorSet colors, ColorSet? reset = null)
        {
            if (Matches(source, colors, reset)) return;
            RequireOwnedColors(source);
            if (source.asset == null || string.IsNullOrEmpty(source.asset.path))
                throw new BridgePathConflictException("Unowned palette target: " + source.name);
            var clone = PrefabGraphCloner.CopyProviderForEdit(source) ?? source.Clone(source.name);
            clone.asset = source.asset;
            if (source.TryGet<UIObject>(out var ui))
            {
                if (!clone.TryGet<UIObject>(out var copy)) throw new InvalidDataException("Missing cloned bridge metadata.");
                copy.name = ui.name;
            }
            BridgeAssetPalette.Set(clone, colors, reset);
            nodes.Add(new PrefabCloneNode(source, clone, source == root, true, source.asset));
        }
        try
        {
            Add(root, palette, profile.Principal);
            foreach (var render in profile.Renders) Add(render, RenderPalette(render, palette));
            if (nodes.Count != 0 && swap == null) throw new MissingMethodException("PrefabAsset.SetUninitializedInstance");
            if (nodes.Count != 0 || surfaces.Length != 0)
                RequireOwner(root, nodes.Select(n => n.ReplacementAsset!.path).Concat(surfaces.Select(s => s.GetMeta().path)));
            foreach (var surface in surfaces)
            {
                var path = surface.GetMeta().path;
                var bytes = BridgeFileAccess.ReadBytes(path);
                var updated = BridgeAssetPaletteSurface.Apply(bytes, palette);
                if (!ReferenceEquals(bytes, updated)) replacements.Add(path, updated);
            }
            if (nodes.Count == 0 && replacements.Count == 0) return false;
            // Finish every backup before arming rollback. A failed backup has not
            // modified any live file, so it must never trigger a source rewrite.
            foreach (var path in nodes.Select(n => n.ReplacementAsset!.path).Concat(replacements.Keys).Distinct(BridgeFileAccess.PathComparer))
                foreach (var file in new[] { path, path + ".cid" })
                    originals.Add(file, BridgeAssetEdits.BackupAppearance(file, Application.persistentDataPath, backup));
            var previous = new Dictionary<SurfaceAsset, Dictionary<string, Vector4>>();
            if (refresh)
                foreach (var surface in surfaces)
                    previous.Add(surface, CaptureVectors(surface));

            BridgeZipExport.Invalidate(root.name);
            var detach = new List<Action>();
            foreach (var node in nodes)
            {
                var path = node.ReplacementAsset!.path;
                edits.Protect(path, originals[path]);
                edits.Protect(path + ".cid", originals[path + ".cid"]);
                bool restored = false;
                void RestoreSource()
                {
                    if (restored) return;
                    swap!.Invoke(node.ReplacementAsset, new object[] { node.Source });
                    restored = true;
                }
                edits.OnRollback(RestoreSource);
                detach.Add(RestoreSource);
            }
            BridgePrefabPersistence.Save(nodes);
            foreach (var restore in detach) restore();
            foreach (var pair in replacements)
            {
                edits.Protect(pair.Key, originals[pair.Key]);
                BridgeAssetEdits.Replace(pair.Key, pair.Value);
            }
            if (refresh)
            {
                foreach (var node in nodes)
                {
                    edits.OnRollback(BridgeAssetPalette.Capture(node.Source));
                    edits.AfterRollback(() => system!.UpdatePrefab(node.Source));
                    var colors = node.Target.GetComponent<ColorProperties>();
                    // Set above always writes the three channels in native order.
                    var value = BridgeAppearanceState.From(colors.m_ColorVariations[0].m_Colors);
                    BridgeAssetPalette.Set(node.Source, value, node.Source == root ? profile.Principal : null);
                    system!.UpdatePrefab(node.Source);
                }
                foreach (var surface in surfaces) Refresh(edits, surface, previous[surface], palette);
            }
        }
        catch (Exception failure)
        {
            edits.Rollback(failure);
            throw;
        }
        return true;
    }

    private static Dictionary<string, Vector4> CaptureVectors(SurfaceAsset surface)
    {
        using (new BridgeSurfaceLease(surface))
        {
            for (int i = 0; i < 3; i++)
                if (!surface.vectors.ContainsKey("_BridgeBuilderPalette" + i))
                    throw new InvalidDataException("Missing native palette vector on " + surface.name);
            return new Dictionary<string, Vector4>(surface.vectors);
        }
    }

    private static void Refresh(BridgeAssetEdits edits, SurfaceAsset surface,
        Dictionary<string, Vector4> previous, ColorSet palette)
    {
        edits.AfterRollback(() =>
        {
            using (new BridgeSurfaceLease(surface)) ApplyVectors(surface, previous);
        });
        using (new BridgeSurfaceLease(surface))
        {
            var vectors = new Dictionary<string, Vector4>(previous);
            for (int i = 0; i < 3; i++)
            {
                string key = "_BridgeBuilderPalette" + i;
                var value = palette[i].linear; value.a = vectors[key].w;
                vectors[key] = value;
            }
            ApplyVectors(surface, vectors);
        }
    }

    private static void ApplyVectors(SurfaceAsset surface, Dictionary<string, Vector4> vectors)
    {
        surface.UpdateVectors(vectors);
        if (!surface.isObjectLoaded) return;
        // Refresh the native material belonging to this persisted Surface.
        var material = BridgePreviewSurfaceLease.AcquireMaterial(surface);
        try
        {
            if (material == null) throw new InvalidOperationException("Native palette material is unavailable.");
            foreach (var pair in vectors) material.SetVector(pair.Key, pair.Value);
        }
        finally { BridgePreviewSurfaceLease.ReleaseMaterial(surface); }
    }
}
