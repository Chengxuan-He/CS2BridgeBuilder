using System.Collections.Generic;
using Game.Prefabs;
using Game.Rendering;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Runtime;

// Native instance colors are city data. This cache only describes the already
// registered owned structural graph; it never edits a Surface or a selected road.
internal sealed class BridgeNetworkColors
{
    internal const string PropertyPrefix = "_BridgeBuilderInstanceColor";
    internal static readonly int[] PropertyIds = {
        Shader.PropertyToID(PropertyPrefix + "0"), Shader.PropertyToID(PropertyPrefix + "1"),
        Shader.PropertyToID(PropertyPrefix + "2") };
    private readonly Dictionary<Entity, Defaults?> _prefabs = new();
    internal readonly Dictionary<SurfaceAsset, ColorSet> LegacySurfaces = new();

    internal sealed class Defaults
    {
        private readonly NetGeometryPrefab? _root;
        private readonly ColorSet _source;
        // The loaded native prefab is authoritative, including edits made outside
        // this UI. Cache graph eligibility, never a second committed palette.
        internal ColorSet Colors => _root == null ? _source : BridgeAssetPalette.Read(_root, _source);
        internal readonly bool Uniform;
        internal Defaults(NetGeometryPrefab root, ColorSet principal)
        { _root = root; _source = principal; Uniform = true; }
        internal Defaults(ColorProperties source)
        {
            _source = new ColorSet { m_Channel0 = source.GetColor(0, 0),
                m_Channel1 = source.GetColor(0, 1), m_Channel2 = source.GetColor(0, 2) };
        }
        internal Defaults() { _source = new ColorSet { m_Channel0 = Color.white, m_Channel1 = Color.white, m_Channel2 = Color.white }; }
    }

    internal void Clear() { _prefabs.Clear(); LegacySurfaces.Clear(); }

    internal Defaults? Get(Entity prefabEntity, PrefabSystem prefabs)
    {
        if (_prefabs.TryGetValue(prefabEntity, out var result)) return result;
        if (prefabs.TryGetPrefab<NetGeometryPrefab>(prefabEntity, out var prefab) &&
            BridgeAssetInfo.TryFileOwner(prefab.name, out _) &&
            prefab.TryGet<OverheadNetSections>(out var overhead))
        {
            if (BridgeAppearanceProfile.AuditedChannels(BridgeAppearanceProfile.Style(prefab)) == 0)
            { _prefabs.Add(prefabEntity, null); return null; }
            var visited = new HashSet<NetSectionPrefab>();
            foreach (var section in overhead.m_Sections)
            {
                var found = Find(section.m_Section, visited);
                if (result == null) result = found;
            }
            if (BridgeAppearanceProfile.Read(prefab, BridgeAppearanceProfile.Style(prefab)) is { } profile)
                result = new Defaults(prefab, profile.Principal);
        }
        _prefabs.Add(prefabEntity, result);
        return result;
    }

    private Defaults? Find(NetSectionPrefab section, HashSet<NetSectionPrefab> visited)
    {
        if (section == null || !visited.Add(section)) return null;
        Defaults? result = null;
        foreach (var entry in section.m_Pieces)
        {
            var piece = entry.m_Piece;
            if (piece == null) continue;
            var defaults = piece.TryGet<ColorProperties>(out var colors) && colors.active ? new Defaults(colors) : new Defaults();
            foreach (var surface in piece.surfaceAssets)
            {
                var library = AssetDatabase.global.resources.materialLibrary;
                var material = library.GetMaterial(surface.materialTemplateHash);
                if (material != null && material.HasProperty(PropertyIds[0])) result ??= defaults;
                // Recorded conversion persisted standalone source channels even
                // when the old identity-palette path selected the native template.
                if (BridgeAssetInfo.TryFileOwner(piece.name, out _) && !surface.hasVTSurfaceAsset &&
                    surface.materialTemplateHash == library.GetMaterialHash("NetCompositionMeshLit"))
                {
                    surface.LoadProperties(true);
                    try
                    {
                        if (surface.textures.ContainsKey("_ControlMask"))
                        { LegacySurfaces[surface] = defaults.Colors; result ??= defaults; }
                    }
                    finally { surface.UnloadProperties(); }
                }
            }
        }
        foreach (var entry in section.m_SubSections)
        { var found = Find(entry.m_Section, visited); result ??= found; }
        return result;
    }

    // Native customization selects the complete displayed palette. Reset disables
    // all overrides and restores each part's own defaults. Alpha is shader-owned.
    internal static float4 Override(Color value, bool enabled)
    {
        if (!enabled) return float4.zero;
        var linear = value.linear;
        return new float4(linear.r, linear.g, linear.b, 1f);
    }
}
