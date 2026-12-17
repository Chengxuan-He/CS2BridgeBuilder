using System;
using System.Collections.Generic;
using System.IO;
using BridgeBuilder.Runtime;
using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Bridges;

// Current opaque receiver representation for moving road/steel surfaces.
// Projector and transparent shaders are excluded by their native capabilities.
internal static class MovableRoadReceiverMaterial
{
    internal static bool TryEnable(SurfaceAsset source, string owner, PreviewGeometry? preview,
        List<AssetData> assets, out SurfaceAsset result, out string? error)
        => TryEnableCore(source, owner, preview, assets, out result, out error) && error == null;

    private static bool TryEnableCore(SurfaceAsset source, string owner, PreviewGeometry? preview,
        List<AssetData> assets, out SurfaceAsset result, out string? error)
    {
        result = source; error = null;
        if (source == null) { error = "Native receiver Surface is unavailable."; return false; }
        try
        {
            source.LoadHeader();
            var template = AssetDatabase.global.resources.materialLibrary.GetMaterial(source.materialTemplateHash);
            if (template == null) { error = "Native receiver material is unavailable."; return false; }
            if (!BridgeMovableDecalReceiver.Supports(template)) return true;
            // Conversion may return a shared, already-object source. Only assets made
            // by this creation transaction may be updated without a private descriptor.
            if (!assets.Contains(source))
            {
                byte[] data;
                using (var input = source.GetReadStream())
                using (var bytes = new MemoryStream()) { input.CopyTo(bytes); data = bytes.ToArray(); }
                var database = preview?.NativeAssets ?? AssetDatabase.user;
                result = database.AddAsset<SurfaceAsset>(BridgePrefabPersistence.ResourcePath(
                    owner + " Road Receiver " + source.id, "Appearance", ".Surface"));
                assets.Add(result);
                if (!MovableMaterialConversion.TryWriteDescriptor(data, source.materialTemplateHash, result, out error)) return false;
            }
            using var properties = new BridgeSurfaceLease(result);
            var floats = new Dictionary<string, float>(result.floats) { ["_SupportDecals"] = 1f };
            var keywords = new HashSet<string>(result.keywords);
            keywords.Remove("_DISABLE_DECALS");
            result.UpdateFloats(floats); result.UpdateKeywords(keywords);
            result.SaveData(force: true);
            if (!ReferenceEquals(source, result) && result.isVTMaterial &&
                !MovableLaneMidMips.TryComplete(source, result, owner, preview, assets, out error)) return false;
            preview?.RetainSurfaceProperties(result);
            return true;
        }
        catch (Exception exception) {BridgeCreationDiagnostics.Capture(exception);  result = null!; error = "Moving road receiver material: " + exception; return false; }
    }
}
