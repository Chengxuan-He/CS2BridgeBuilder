using System;
using System.IO;
using System.Linq;
using BridgeBuilder.Runtime;
using BridgeBuilder.Settings;
using CS2Mods.Shared.Infrastructure;
using Game.Prefabs;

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
        var previous = BridgeAssetPalette.Read(root, profile.Principal);
        try
        {
            var backup = Path.Combine(BridgeRecoveryLocation.Path,
                DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff", System.Globalization.CultureInfo.InvariantCulture));
            BridgeAssetAppearance.Save(root, profile, palette, backup, true, _prefabSystem);
            BridgeRuntimeRequests.Complete(string.Empty);
        }
        catch (Exception exception)
        {
            BridgeAppearanceState.RestoreFailedCommit(request.AppearanceRevision, previous);
            Mod.Log.Error(exception, "Could not commit bridge appearance: " + request.PrefabName);
            BridgeRuntimeRequests.Complete("AppearanceFailed");
        }
    }
}
