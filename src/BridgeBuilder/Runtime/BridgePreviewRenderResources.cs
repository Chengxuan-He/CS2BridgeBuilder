using Game.Prefabs;
using Colossal.IO.AssetDatabase;
using Colossal.IO.AssetDatabase.VirtualTexturing;
using Colossal.Mathematics;
using Colossal.Rendering;
using Unity.Entities;
using Unity.Mathematics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BridgeBuilder.Runtime;

/// <summary>
/// Owns private preview meshes/materials and balances native surface leases. Source
/// geometry loading state belongs to the city's renderer and is never mutated.
/// </summary>
internal sealed class BridgePreviewRenderResources : IDisposable
{
    private delegate Mesh[] MeshCreator(string name, ref GeometryAsset.Data data);
    private static readonly MeshCreator? CreateMeshes = ResolveMeshCreator();
    private readonly BridgePreviewSession _session;
    private readonly Dictionary<RenderPrefab, Mesh[]> _sourceMeshes = new();
    private readonly Dictionary<(RenderPrefab, bool, bool), Material[]> _materials = new();
    private readonly Dictionary<RenderPrefab, MaterialPropertyBlock> _properties = new();
    private readonly Dictionary<(SurfaceAsset Surface, bool Network, bool Packed, RenderPrefab? Lane, bool NativeLane), Material> _surfaceMaterials = new();
    private readonly Dictionary<SurfaceAsset, Material> _sourceMaterials = new();
    private readonly List<Material> _ownedMaterials = new();
    private readonly HashSet<RenderPrefab> _animated = new();
    private readonly TextureStreamingSystem? _streaming = World.DefaultGameObjectInjectionWorld?
        .GetExistingSystemManaged<TextureStreamingSystem>();
    private VTTextureRequester? _textureRequests;
    private readonly List<(int Stack, int Index)> _requestedTextures = new();
    private bool _disposed;
    private readonly BridgeAppearanceProfile? _appearance;
    private readonly Dictionary<Material, Game.Rendering.ColorSet> _paletteDefaults = new();
    private Game.Rendering.ColorSet? _palette;

    internal BridgePreviewRenderResources(BridgePreviewSession session, BridgeAppearanceProfile? appearance = null)
    { _session = session; _appearance = appearance; }

    internal void WriteDiagnosticSources(System.IO.TextWriter text)
    {
        foreach (var pair in _surfaceMaterials)
        {
            var surface = pair.Key.Surface;
            text.WriteLine($"surface={surface.id} name={surface.name} template={surface.materialTemplateHash} VT={surface.isVTMaterial} privateMaterial={pair.Value.GetInstanceID()} network={pair.Key.Network} packed={pair.Key.Packed} lane={pair.Key.Lane?.name} nativeLane={pair.Key.NativeLane}");
            var atlases = surface.VTAtlassingInfos ?? surface.PreReservedAtlassingInfos;
            if (atlases == null) continue;
            for (int i = 0; i < atlases.Length; i++)
                text.WriteLine($"surfaceStack={i} global={atlases[i].stackGlobalIndex} index={atlases[i].indexInStack}");
        }
    }

    internal MaterialPropertyBlock Properties(RenderPrefab prefab)
    {
        if (_properties.TryGetValue(prefab, out var block)) return block;
        block = new MaterialPropertyBlock();
        block.SetFloat("colossal_LodFade", 1f);
        block.SetVector("colossal_BuildingState", Vector4.zero);
        // Static bridge objects receive native decals as Other. Object projectors need
        // the same size/texture-area properties as native ManagedBatchSystem supplies.
        block.SetFloat("colossal_DecalLayerMask", math.asfloat((int)Game.Rendering.DecalLayers.Other));
        if (prefab.TryGet<DecalProperties>(out var decal))
        {
            block.SetVector("colossal_MeshSize", new float4(prefab.bounds.max - prefab.bounds.min, 0f));
            block.SetVector("colossal_TextureArea", new float4(decal.m_TextureArea.min, decal.m_TextureArea.max));
            block.SetFloat("colossal_DecalLayerMask", math.asfloat((int)decal.m_LayerMask));
            block.SetFloat("colossal_LodDistanceFactor", Game.Rendering.RenderingUtils.CalculateDistanceFactor(0));
        }
        if (prefab.TryGet<ColorProperties>(out var colors) && colors.active)
            for (sbyte channel = 0; channel < 3; channel++)
                block.SetVector("colossal_ColorMask" + channel, colors.GetColor(0, channel).linear);
        _properties.Add(prefab, block);
        return block;
    }

    internal void ApplyPalette(Game.Rendering.ColorSet palette, ISet<RenderPrefab> eligible)
    {
        _palette = palette;
        // Preview uses ordinary MeshRenderers, not native DOTS instance batches.
        // The non-DOTS program consumes its existing UnityPerMaterial palette.
        foreach (var material in _paletteDefaults.Keys) ApplyPaletteDefaults(material);
        foreach (var entry in _properties)
        {
            if (!eligible.Contains(entry.Key)) continue;
            var source = entry.Key.GetComponent<ColorProperties>();
            for (sbyte channel = 0; channel < 3; channel++)
            {
                var color = palette[channel];
                color.a = source != null && source.active ? source.GetColor(0, channel).a : 1f;
                entry.Value.SetVector("colossal_ColorMask" + channel, color.linear);
            }
        }
    }

    internal Mesh[] Meshes(RenderPrefab prefab)
    {
        if (_disposed || prefab == null) return Array.Empty<Mesh>();
        if (_session.Geometry.TryGetMeshes(prefab, out var generated)) return generated;
        if (!_sourceMeshes.TryGetValue(prefab, out var meshes))
        {
            meshes = LoadPrivateMeshes(prefab);
            _sourceMeshes.Add(prefab, meshes);
        }
        return meshes;
    }

    private static MeshCreator? ResolveMeshCreator()
    {
        // Use the game's own converter to preserve packed vertex formats,
        // submeshes, normals, tangents and bounds exactly as authored.
        var method = typeof(GeometryAsset).GetMethod("CreateMeshes",
            BindingFlags.Static | BindingFlags.NonPublic, null,
            new[] { typeof(string), typeof(GeometryAsset.Data).MakeByRefType() }, null);
        return method == null ? null
            : Delegate.CreateDelegate(typeof(MeshCreator), method, false) as MeshCreator;
    }

    private Mesh[] LoadPrivateMeshes(RenderPrefab prefab)
    {
        var asset = prefab.geometryAsset;
        if (asset == null || CreateMeshes == null)
        {
            return Array.Empty<Mesh>();
        }

        var data = default(GeometryAsset.Data);
        var loading = default(GeometryAsset.Loading);
        try
        {
            // ObtainMeshes uses the asset's shared streaming buffers. A live
            // city may already have partially loaded/released those buffers.
            // Read the same asset into independent buffers instead; neither
            // reset the shared asset nor release the city's mesh references.
            var descriptor = asset.database.GetAsyncReadDescriptor(asset.id);
            GeometryAsset.LoadSync(descriptor, GeometryAsset.Attribute.All, ref data, ref loading);
            var meshes = CreateMeshes(_session.Name + "_" + prefab.name, ref data);
            foreach (var mesh in meshes)
                if (mesh != null) mesh.hideFlags = HideFlags.HideAndDontSave;
            return meshes;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"Preview geometry load failed: {prefab.name} ({asset.id}).", exception);
        }
        finally
        {
            try { loading.Dispose(); }
            finally { data.Dispose(); }
        }
    }

    internal void EnableProceduralAnimation(RenderPrefab prefab) => _animated.Add(prefab);

    internal Material[] Materials(RenderPrefab prefab, bool network = false, bool lane = false)
    {
        if (_disposed) return Array.Empty<Material>();
        if (!_materials.TryGetValue((prefab, network, lane), out var materials))
        {
            // ReleaseMaterials is a no-op. Acquire balanced surface leases here,
            // then copy the native material, including its virtual-texture bindings.
            var surfaces = _session.Geometry.TryGetSurfaces(prefab, out var captured)
                ? captured : prefab.surfaceAssets?.ToArray();
            var meshes = Meshes(prefab);
            var packed = network || (meshes.Length != 0 &&
                meshes[0].GetVertexAttributeDimension(VertexAttribute.Normal) == 2);
            materials = new Material[surfaces?.Length ?? 0];
            for (var i = 0; i < materials.Length; i++)
            {
                var material = MaterialFor(surfaces[i], network, packed,
                    lane || prefab.Has<DecalProperties>() || _animated.Contains(prefab) ? prefab : null, lane);
                if (material == null) return Array.Empty<Material>();
                if (network && _appearance?.Renders.Contains(prefab) == true &&
                    !material.HasProperty(BridgeNetworkColors.PropertyIds[0]) && !surfaces[i].hasVTSurfaceAsset &&
                    surfaces[i].materialTemplateHash == AssetDatabase.global.resources.materialLibrary.GetMaterialHash("NetCompositionMeshLit"))
                {
                    // Initial scene admission only: the old standalone conversion
                    // retained source channels but its native network shader did not.
                    // Reuse this already-private material for the compatible program.
                    if (BridgeBuilder.Bridges.MovableCustomShaderAsset.TryPrepare(BridgeNativeMaterialProgram.NetworkPalette,
                        material.renderQueue, out var template, out _))
                    {
                        material.shader = AssetDatabase.global.resources.materialLibrary.GetMaterial(template).shader;
                        _paletteDefaults[material] = prefab.TryGet<ColorProperties>(out var colors) && colors.active
                            ? BridgeAssetPalette.Read(colors) : BridgeAssetPalette.White;
                        ApplyPaletteDefaults(material);
                        ConfigurePreviewDepth(material, network, packed,
                            lane || prefab.Has<DecalProperties>() || _animated.Contains(prefab) ? prefab : null, lane);
                    }
                }
                if (network && _appearance?.Renders.Contains(prefab) == true &&
                    material.HasProperty(BridgeNetworkColors.PropertyIds[0]) && !_paletteDefaults.ContainsKey(material))
                {
                    // These Surface vectors are already linear. Keep their alpha
                    // per material slot, including slots sharing a composition mesh.
                    _paletteDefaults.Add(material, new Game.Rendering.ColorSet {
                        m_Channel0 = ((Color)material.GetVector("_BridgeBuilderPalette0")).gamma,
                        m_Channel1 = ((Color)material.GetVector("_BridgeBuilderPalette1")).gamma,
                        m_Channel2 = ((Color)material.GetVector("_BridgeBuilderPalette2")).gamma });
                }
                materials[i] = material;
            }
            _materials.Add((prefab, network, lane), materials);
        }
        return materials;
    }

    private Material? MaterialFor(SurfaceAsset surface, bool network, bool packed, RenderPrefab? lane, bool nativeLane)
    {
        var key = (surface, network, packed, lane, nativeLane);
        if (_surfaceMaterials.TryGetValue(key, out var cached)) return cached;
        var propertiesAcquired = false;
        var loadStarted = false;
        var retained = false;
        try
        {
            // SurfaceAsset.Load acquires properties only on the first object
            // reference, whereas Unload releases properties on every call. A
            // cached native material therefore needs one extra property lease
            // to keep preview cleanup from unloading the city's surface data.
            if (!_sourceMaterials.TryGetValue(surface, out var source))
            {
                if (surface.isObjectLoaded)
                {
                    propertiesAcquired = true;
                    surface.LoadProperties(useVT: true);
                }
                loadStarted = true;
                source = surface.Load(useVT: true);
                if (source == null) return null;
                _sourceMaterials.Add(surface, source);
            }
            retained = true;

            // VT-only textures are dummy TextureAssets without a database/file.
            // Native SurfaceAsset.Load deliberately skips those TextureAsset.Load
            // calls and binds their atlas parameters instead. Do not disable VT
            // or replace missing source files with blank textures in the preview.
            var material = new Material(source)
            {
                name = _session.Name + "_" + surface.name,
                hideFlags = HideFlags.HideAndDontSave,
                enableInstancing = false
            };
            _ownedMaterials.Add(material);
            HDMaterial.ValidateMaterial(material);
            ConfigurePreviewDepth(material, network, packed, lane, nativeLane);
            BindVirtualTextures(surface, material, true);
            if(surface.name.Contains(" Road Surface", StringComparison.Ordinal))
            {
                var bindings = new System.Text.StringBuilder();
                foreach(var property in new[]{"_BaseColorMap","_NormalMap","_MaskMap","_ControlMask"})
                {
                    var texture=material.GetTexture(property);
                    bindings.Append($" {property}={texture?.name}/{texture?.width}x{texture?.height}/{texture?.graphicsFormat}/wrap={texture?.wrapMode};");
                }
                foreach(var property in new[]{"_BaseColorMap_ST","_BaseColor","_DoubleSidedConstants","colossal_ColorMask0","colossal_ColorMask1","colossal_ColorMask2"})
                    if(material.HasProperty(property))bindings.Append($" {property}={material.GetVector(property)};");
                Mod.Log.Info($"Composite preview binding: surface={surface.id}; VT={surface.isVTMaterial}; shader={material.shader.name}; keywords={string.Join(",",material.shaderKeywords)};{bindings}");
            }
            _surfaceMaterials.Add(key, material);
            return material;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"Preview material load failed: {surface.name} ({surface.id}).", exception);
        }
        finally
        {
            if (!retained)
            {
                if (loadStarted) surface.Unload();
                else if (propertiesAcquired) surface.UnloadProperties();
            }
        }
    }

    internal void RefreshMaterialBindings()
    {
        // Streaming may update atlas parameters between scene assembly and the
        // render callback. Copy the latest native state onto our private material.
        foreach (var pair in _surfaceMaterials)
        {
            pair.Value.CopyPropertiesFromMaterial(_sourceMaterials[pair.Key.Surface]);
            ApplyPaletteDefaults(pair.Value);
            pair.Value.enableInstancing = false;
            ConfigurePreviewDepth(pair.Value, pair.Key.Network, pair.Key.Packed, pair.Key.Lane, pair.Key.NativeLane);
            BindVirtualTextures(pair.Key.Surface, pair.Value, false);
        }
        if (_textureRequests == null) return;
        foreach (var request in _requestedTextures)
            _textureRequests.UpdateMaxPixel(request.Stack, request.Index, 1024f);
        _textureRequests.UpdateTexturesVTRequests();
    }

    private void ApplyPaletteDefaults(Material material)
    {
        if (!_paletteDefaults.TryGetValue(material, out var colors)) return;
        for (int channel = 0; channel < 3; channel++)
        {
            var color = _palette is { } palette ? palette[channel] : colors[channel];
            color.a = colors[channel].a;
            material.SetVector("_BridgeBuilderPalette" + channel, color.linear);
        }
    }

    private void BindVirtualTextures(SurfaceAsset surface, Material material, bool register)
    {
        // Same binding path as Game.Rendering.Debug.RenderPrefabRenderer.Instance.
        // CopyPropertiesFromMaterial/SetTextureParamBlock alone do NOT bind the
        // procedural VT stack. A city batch's global bindings are not a preview's.
        if (_streaming == null) return;
        var atlases = surface.VTAtlassingInfos ?? surface.PreReservedAtlassingInfos;
        if (atlases == null) return;
        for (var stack = 0; stack < Math.Min(2, atlases.Length); stack++)
        {
            var atlas = atlases[stack];
            if (atlas.indexInStack < 0) continue;
            SetKeyword(material, "ENABLE_VT", true);
            _streaming.BindMaterial(material, atlas.stackGlobalIndex, stack,
                _streaming.GetTextureParamBlock(atlas));
            if (!register) continue;
            _textureRequests ??= new VTTextureRequester(_streaming);
            var index = _textureRequests.RegisterTexture(stack, atlas.stackGlobalIndex,
                atlas.indexInStack, MathUtils.Bounds(new float2(0f), new float2(1f)), 1024f);
            if (index >= 0) _requestedTextures.Add((stack, index));
        }
    }

    private static void SetKeyword(Material material, string name, bool enabled)
    {
        var keyword = material.shader.keywordSpace.FindKeyword(name);
        if (keyword.isValid) material.SetKeyword(keyword, enabled);
    }

    private static void ConfigurePreviewDepth(Material material, bool network, bool packed, RenderPrefab? lane, bool nativeLane)
    {
        // Native net batches retain the surface's network shader variant. The
        // generated mesh and CompositionMatrix properties supply its deformation.
        // Object meshes use either packed source normals or unpacked derived ones.
        SetKeyword(material, "_TANGENTSPACE_OCTO", packed);
        if (network)
        {
            // ManagedBatchSystem assigns Roads to all native compositions.
            // SurfaceAsset alone does not carry this per-batch receiver mask.
            material.SetFloat("colossal_DecalLayerMask", math.asfloat((int)Game.Rendering.DecalLayers.Roads));
        }
        if (lane != null)
        {
            // ManagedBatchSystem selects these from CurveProperties, not from
            // the base surface material. Keep native curve/decal deformation.
            var tiling = lane.TryGet<CurveProperties>(out var curve) && curve.m_GeometryTiling;
            // A procedural object pose is not a native lane. Match the native
            // batch distinction; preserve source curve modes on ordinary objects.
            if(nativeLane || tiling)
            {
                SetKeyword(material, "COLOSSAL_GEOMETRY_TILING", tiling);
                SetKeyword(material, "COLOSSAL_GEOMETRY_DILATED", false);
                SetKeyword(material, "COLOSSAL_GEOMETRY_DEFAULT", !tiling);
            }
            if (lane.TryGet<DecalProperties>(out var decal))
                material.renderQueue = material.shader.renderQueue + decal.m_RendererPriority;
            var animated = lane.TryGet<ProceduralAnimationProperties>(out var skeleton) && skeleton.active &&
                skeleton.m_Bones != null && skeleton.m_Bones.Length != 0;
            SetKeyword(material, "_GPU_ANIMATION_PROCEDURAL", animated);
            SetKeyword(material, "_GPU_ANIMATION_OFF", !animated);
            SetKeyword(material, "_GPU_ANIMATION_SHAPE", false);
            SetKeyword(material, "_GPU_ANIMATION_NORMAL", false);
        }
        else if (!network)
        {
            SetKeyword(material, "_GPU_ANIMATION_PROCEDURAL", false);
            SetKeyword(material, "_GPU_ANIMATION_SHAPE", false);
            SetKeyword(material, "_GPU_ANIMATION_NORMAL", false);
            SetKeyword(material, "_GPU_ANIMATION_OFF", true);
        }
        if (material.HasProperty("colossal_LodFade")) material.SetFloat("colossal_LodFade", 1f);
        // HDRP BaseUnlitAPI validates ordinary opaque Forward passes as Equal:
        // that assumes the city's opaque depth prepass already drew this mesh.
        // Our explicit offscreen draws have no such prepass. Match the native
        // ThumbnailCustomPass LessEqual test on PRIVATE materials, including after
        // each native property refresh; never alter the shared city material.
        // Decal volume meshes must retain their native depth/blend state.
        if ((lane != null && lane.Has<DecalProperties>()) ||
            (material.FindPass("DBufferMesh") >= 0 && material.GetShaderPassEnabled("DBufferMesh"))) return;
        var opaque = !material.HasProperty("_SurfaceType") || material.GetFloat("_SurfaceType") == 0f;
        if (!opaque) return;
        if (material.HasProperty("_ZTestDepthEqualForOpaque"))
            material.SetInt("_ZTestDepthEqualForOpaque", (int)CompareFunction.LessEqual);
        if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 1);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _textureRequests?.Dispose();
        _requestedTextures.Clear();
        foreach (var material in _ownedMaterials)
            if (material != null) UnityEngine.Object.DestroyImmediate(material);
        foreach (var surface in _sourceMaterials.Keys)
            try { surface.Unload(); }
            catch (Exception) {  }
        foreach (var meshes in _sourceMeshes.Values)
            foreach (var mesh in meshes)
                if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
        _materials.Clear();
        _properties.Clear();
        _surfaceMaterials.Clear();
        _ownedMaterials.Clear();
        _sourceMaterials.Clear();
        _sourceMeshes.Clear();
    }
}
