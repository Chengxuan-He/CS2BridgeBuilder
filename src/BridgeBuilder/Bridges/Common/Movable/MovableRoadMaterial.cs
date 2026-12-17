using System;
using System.Collections.Generic;
using System.IO;
using BridgeBuilder.Runtime;
using Unity.Collections;
using Hash128 = Colossal.Hash128;
using Colossal.AssetPipeline;
using Colossal.IO.AssetDatabase;
using Colossal.IO.AssetDatabase.VirtualTexturing;
using UnityEngine;
using Unity.Entities;
using Colossal.Rendering;
using TextureAsset = Colossal.IO.AssetDatabase.TextureAsset;

namespace BridgeBuilder.Bridges;

// Borrows the prepared tiled source and owns only newly composed resources.
// Both are shared across LODs and persist without manager callbacks.
internal sealed class MovableRoadMaterial : IDisposable
{
    private const int RequestedMidMipLevels = 3;
    internal SurfaceAsset Asset { get; private set; } = null!;
    internal string StyleId { get; }
    internal float UVScale { get; private set; }
    internal TextureAsset AsphaltTexture { get; private set; } = null!;
    private bool _keep;
    private readonly PreviewGeometry? _preview;
    private readonly string _owner, _name;
    private ILocalAssetDatabase Database => _preview?.NativeAssets ?? AssetDatabase.user;
    private readonly List<AssetData> _composed = new();
    // AddAsset(path, Surface) calls SetData, which already owns one data
    // reference. Keep that reference through cache creation and VT binding.
    private readonly List<SurfaceAsset> _authored = new();

    internal string? Failure { get; private set; }
    private bool _channelFailure;
    internal bool Fail(string stage, string? cause, Exception? error = null)
    {
        if (stage == "atlas-channel-cleanup")
        {
            if (_channelFailure) return false;
            _channelFailure = true;
        }
        else if (Failure != null && stage != "surface-release" && stage != "owned-resource-cleanup") return false;
        string message = $"Material failure: owner={_owner}; style={StyleId}; stage={stage}; {cause}";
        Failure ??= error == null ? message : message + error.Message;
        if (error == null) Mod.Log.Warn(message);
        else Mod.Log.Warn(error, message);
        return false;
    }

    internal bool TrySaveTexture(UnityEngine.Texture2D texture, int channel, int page, out TextureAsset result)
    {
        result = null!;
        try
        {
        var asset = Database.AddAsset<TextureAsset>(AssetDataPath.Create("BridgeBuilder",
            _name + " Composite " + page + " " + channel, EscapeStrategy.None));
        _composed.Add(asset);
        asset.SetData(texture);
        // Preview intermediates are short-lived native database files. BC7 mip bytes
        // are identical without the second, lossless file-compression pass.
        // Persisted bridges retain the native compressed representation.
        asset.Save(compress: _preview == null);
        asset.Unload();
        result = asset; return true;

        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  return Fail("SaveTexture", null, exception); }
    }

    internal bool TrySaveRepeat(Dictionary<string, TextureAsset> textures, int page, bool grating, out SurfaceAsset result)
    {
        result = null!;
        try
        {
        // A repeat page is one distinct source rectangle/band recipe. Do not update
        // Asset in place: earlier pages and LODs would then sample the last unit's
        // textures with a different unit's UVs. The input descriptor is immutable.
        using var data = new Surface(_name + " Repeat " + page,
            grating ? "DefaultCutoutDoubleSided" : "Default");
        var asset = Database.AddAsset(AssetDataPath.Create("BridgeBuilder", data.name, EscapeStrategy.None), data);
        _authored.Add(asset);
        _composed.Add(asset);
        asset.UpdateTextures(textures);
        asset.UpdateKeywords(new HashSet<string>(asset.keywords) { "_TANGENTSPACE_OCTO" });
        asset.UpdateFloats(new Dictionary<string,float> { ["_Snow"] = 0f });
        if (!asset.Save(mipBias: 0, force: true, saveTextures: false, vt: false))
            return Fail("SaveRepeat", "Native surface save returned false.");
        _preview?.RetainSurfaceProperties(asset);
        result = asset; return true;

        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  return Fail("SaveRepeat", null, exception); }
    }

    internal bool TrySaveComposite(Dictionary<string, TextureAsset> textures, int page, out SurfaceAsset result)
    {
        result = null!;
        try
        {
        using var data = new Surface(_name + " Composite " + page, "DefaultCutoutDoubleSided");
        var asset = Database.AddAsset(AssetDataPath.Create("BridgeBuilder", data.name, EscapeStrategy.None), data);
        _authored.Add(asset);
        _composed.Add(asset);
        asset.UpdateTextures(textures);
        // MovableRoadModel stores octahedral normals and tangents. The preview
        // enables this decoder from mesh attributes, but native city batches use
        // the persisted surface keywords; the bare template does not enable it.
        var keywords = new HashSet<string>(asset.keywords) { "_TANGENTSPACE_OCTO" };
        asset.UpdateKeywords(keywords);
        // Native moving-deck and marking surfaces disable the worldspace snow layer.
        // Keep their authored setting when composing an object surface.
        asset.UpdateFloats(new Dictionary<string,float> { ["_Snow"] = 0f });
        var config = Resources.Load<VirtualTexturingConfig>("VirtualTexturingConfig");
        var references = new Dictionary<TextureAsset, List<SurfaceAsset>>();
        foreach (var texture in textures.Values) references[texture] = new List<SurfaceAsset> { asset };
        // Use the same writer and configured BC7 stack formats as the native importer.
        // Unique owner-local layers are packed into VTSurface, with native tile borders/mips.
        // Keep the native importer setting (11 in the installed game). Never override
        // the global configuration for a generated surface or its shared texture layers.
        try
        {
            if (!asset.Save(mipBias: 0, force: true, saveTextures: false, vt: true,
                virtualTexturingConfig: config, textureReferencesMap: references,
                tileSize: config.tileSize, nbMidMipLevelsRequested: RequestedMidMipLevels))
                return Fail("SaveComposite", "Native surface save returned false.");
        }
        finally
        {
            if (asset.hasVTSurfaceAsset) _composed.Add(asset.vtSurfaceAsset);
            foreach (var texture in textures.Values) texture.Unload();
        }
        // Reloading serialized CIDs through the global database cannot resolve private
        // preview textures. Retain the authored references for the renderer's lifetime.
        _preview?.RetainSurfaceProperties(asset);
        result = asset; return true;

        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  return Fail("SaveComposite", null, exception); }
    }

    // Native AssetImportPipeline.BuildMidMipsCache writes the missing 256/128/64
    // levels separately from VTSurface tiles and the <=32-pixel mip tail. Keep
    // that native format and discovery tag, but scope the file to this owner.
    internal bool TryCompleteComposites(IReadOnlyList<SurfaceAsset> surfaces)
    {
        try
        {
        if (_preview != null || surfaces.Count == 0) return true;
        // Finish relocation before native streaming captures any file descriptors.
        foreach (var asset in _composed) if (!TryMoveResource(asset)) return false;
        var config = Resources.Load<VirtualTexturingConfig>("VirtualTexturingConfig");
        var grouper = new AtlasMaterialsGrouper(config.stackDatas.Length, config.tileSize, RequestedMidMipLevels);
        var pixels = new Dictionary<Hash128, NativeArray<byte>>();
        var references = new Dictionary<Hash128, Hash128[]>[config.stackDatas.Length];
        for (var stack = 0; stack < references.Length; stack++) references[stack] = new();
        try
        {
            foreach (var surface in surfaces)
            {
                var description = AssetDatabase.global.resources.materialLibrary.GetMaterialDescription(surface.materialTemplateHash);
                if (description == null) return Fail("complete-composites", "Native composite template is unavailable.");
                var hashes = new long[description.m_Stacks.Length];
                for (var stack = 0; stack < hashes.Length; stack++)
                {
                    references[stack][surface.id] = new Hash128[4];
                    surface.AddMidMipTexturesDataToDictionary(stack, RequestedMidMipLevels,
                        config.tileSize, description, pixels);
                }
                var mask = surface.ComputeVTLayersMask(description, references, hashes);
                for (var stack = 0; stack < surface.stackCount; stack++)
                {
                    var size = surface.GetUnbiasedStackTextureSize(stack);
                    if (size.x >= 0) grouper.Add(stack, size, mask, surface, hashes, description.m_MipBiasOverride);
                }
            }
            grouper.ResolveDuplicates(references, references.Length);
            grouper.GroupEntries(config, pixels, references);
            var cache = Database.AddAsset<MidMipCacheAsset>(BridgeBuilder.Runtime.BridgePrefabPersistence.CachePath(
                BridgeBuilder.Runtime.BridgeAssetInfo.OwnedDirectory(_owner, "Appearance/MidMips"),
                AtlasMaterialsGrouper.GetAssetName(config.tileSize, RequestedMidMipLevels)));
            _composed.Add(cache);
            using (var writer = new BinaryWriter(cache.GetWriteStream())) grouper.Write(writer);
            foreach (var surface in surfaces)
                if(BridgeRoadGeneration.CurrentDependencies is {} dependencies && !dependencies.Material(surface,new[]{cache}))return Fail("cache-declaration",dependencies.ResolutionError);
            var streaming = World.DefaultGameObjectInjectionWorld.GetExistingSystemManaged<TextureStreamingSystem>();
            // Use native cache discovery/reservation before any generated render is published.
            streaming.MarkVTAssetsDirty();
            streaming.RefreshVT(Database);
            foreach (var surface in surfaces)
                surface.LoadVTAsync(streaming, streaming.mipBias, streaming.tileSize, RequestedMidMipLevels);
        }
        finally
        {
            foreach (var data in pixels.Values) if (data.IsCreated) data.Dispose();
            grouper.Dispose();
        }

        return true;
        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  return Fail("complete-composites", null, exception); }
    }

    private MovableRoadMaterial(string owner, string styleId, PreviewGeometry? preview)
    { StyleId = styleId; _preview = preview; _owner = owner; _name = owner + " Road Surface"; }

    internal static bool TryCreate(string owner, string styleId, SurfaceAsset source, PreviewGeometry? preview,
        out MovableRoadMaterial material, out string? error)
    {
        var candidate = new MovableRoadMaterial(owner, styleId, preview);
        material = null!; error = null;
        try
        {
            if (!MovableAssetOwnership.Matches(owner, owner, preview))
                error = "Moving-road material requires an owned generation identity.";
            else if (MovableRoadSurface.TryCreate(owner, styleId, source, preview, candidate._composed,
                out var asset, out var scale, out var asphalt, out error))
            {
                candidate.Asset = asset; candidate.UVScale = scale; candidate.AsphaltTexture = asphalt;
                material = candidate; return true;
            }
        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  candidate.Fail("road-setup", null, exception); }
        if (candidate.Failure == null) candidate.Fail("road-setup", error);
        error = candidate.Failure;
        candidate.Dispose(); return false;
    }

    // Transfer locally created resources only. Prepared materials remain immutable
    // source dependencies, outside preview cleanup and owner relocation.
    internal bool TryKeep()
    {
        try
        {
        // Native VT writers derive streaming filenames from the full asset name.
        // Relocate only after all VT/cache writes have completed; keep every CID/payload.
        if (_preview == null)
        {
            foreach (var asset in _composed)
                if (!TryMoveResource(asset)) return false;
        }
        if (!ReleaseAuthored()) return false;
        _keep = true;
        // The repeating asphalt descriptor is a retained render dependency.

        return true;
        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  return Fail("ownership-transfer", null, exception); }
    }
    private bool TryMoveResource(AssetData asset)
    {
        var category = BridgeBuilder.Runtime.BridgeAssetInfo.AssetCategory(asset.GetMeta().extension);
        if (category == null) return Fail("resource-relocation", "Unknown composed resource type: " + asset.GetType().Name);
        BridgeBuilder.Runtime.BridgePrefabPersistence.RelocateGenerated(asset, _owner, category);
        return true;
    }

    private bool ReleaseAuthored()
    {
        Exception? first = null;
        int failures = 0;
        foreach (var surface in _authored)
            try { BridgeSurfaceLease.ReleaseProperties(surface); }
            catch (Exception error)
            {
                BridgeCreationDiagnostics.Capture(error);
                first ??= error;
                failures++;
            }
        _authored.Clear();
        return first == null || Fail("surface-release", $"failures={failures}", first);
    }

    public void Dispose()
    {
        ReleaseAuthored();
        if (_keep) return;
        Exception? first = null;
        int failures = 0;
        for (var i = _composed.Count - 1; i >= 0; i--)
            try { _composed[i].database.DeleteAsset(_composed[i]); }
            catch (Exception exception)
            {
                BridgeCreationDiagnostics.Capture(exception);
                first ??= exception;
                failures++;
            }
        if (first != null) Fail("owned-resource-cleanup", $"failures={failures}", first);
    }
}
