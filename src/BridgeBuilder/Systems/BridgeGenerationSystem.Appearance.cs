using System;
using System.IO;
using System.Linq;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Conversion;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;
using Game.Rendering;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private void CommitAppearance(BridgeRuntimeRequest request)
    {
        var root = PrefabCatalog.GetAll(_prefabSystem).OfType<NetGeometryPrefab>()
            .FirstOrDefault(item => item.name == request.PrefabName);
        if (root == null || request.Palette is not { } palette ||
            BridgeAssetCatalog.Find(request.PrefabName) == null ||
            BridgeAppearanceProfile.Read(root, BridgeAppearanceProfile.Style(root)) is not { } profile) return;
        var restore = BridgeAssetPalette.Capture(root);
        var previous = BridgeAssetPalette.Read(root, profile.Principal);
        string? path = null;
        byte[]? original = null;
        try
        {
            // The writer saves this registered asset. Roll back the same payload,
            // rather than reconstructing a second path independently.
            path = root.asset.GetMeta().path;
            original = File.ReadAllBytes(BridgeFileAccess.Native(path));
            BridgeAssetPalette.Set(root, palette);
            // Save the native root only. Surfaces, geometry, dependencies and
            // source components are neither recreated nor serialized again.
            BridgePrefabPersistence.Save(new[] { new PrefabCloneNode(root, root, false, true, null) });
            if (_prefabSystem.TryGetEntity(root, out var entity))
            {
                if (!EntityManager.HasBuffer<ColorVariation>(entity)) EntityManager.AddBuffer<ColorVariation>(entity);
                root.GetComponent<ColorProperties>().Initialize(EntityManager, entity);
            }
            World.GetOrCreateSystemManaged<BridgeNetworkColorSystem>().AssetCommitted(root.name);
            BridgeRuntimeRequests.Complete(string.Empty);
        }
        catch (Exception exception)
        {
            restore();
            if (original != null) File.WriteAllBytes(BridgeFileAccess.Native(path!), original);
            BridgeAppearanceState.RestoreFailedCommit(request.AppearanceRevision, previous);
            Mod.Log.Error(exception, "Could not commit bridge appearance: " + request.PrefabName);
            BridgeRuntimeRequests.Complete("AppearanceFailed");
        }
    }
}
