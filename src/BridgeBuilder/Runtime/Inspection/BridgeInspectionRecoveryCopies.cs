using System;
using System.Collections.Generic;
using System.IO;
using CS2Mods.Shared.Infrastructure;
using static BridgeBuilder.Runtime.BridgeFileAccess;
namespace BridgeBuilder.Runtime;
internal static class BridgeInspectionRecoveryCopies
{
    private static string LegacyPath => Path.Combine(ExportPaths.DataDirectory, "RemovedBridgeFiles");
    internal static void Run()
    {
        try
        {
            var source = Path.GetFullPath(Logical(LegacyPath));
            if (!Exists(source)) return;
            var game = Path.GetFullPath(Logical(UnityEngine.Application.persistentDataPath)).TrimEnd('\\', '/');
            var backup = Settings.BridgeRecoveryLocation.DefaultPath;
            // This historical location can itself be a junction to live assets.
            // Validate both ends before creating the first destination directory.
            string Resolve(string path) => Exists(path) && (File.GetAttributes(Native(path)) & FileAttributes.ReparsePoint) != 0
                ? BridgeMappingTarget.Local(path) : Physical(path);
            var from = Resolve(source);
            var to = Resolve(backup);
            RequireIsolated(game, new HashSet<string>(PathComparer) { source }, new[] { from, to }, BridgeMappingTarget.Local);
            if (!Directory.Exists(Native(source)) || WithinPhysical(from, to) || WithinPhysical(to, from)
                || WithinPhysical(to, game) || HasNestedLinks(source, new HashSet<string>(PathComparer)))
                throw new BridgePathConflictException("Legacy backup directory is not isolated: " + source);
            var target = Path.Combine(backup, "Legacy-" + Guid.NewGuid().ToString("N"));
            MovePayload(source, target);
            Mod.Log.Info("Moved legacy recovery copies outside game asset discovery: " + target);
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            Mod.Log.Warn(exception, "Could not relocate legacy recovery copies; assetInfo guard excludes them.");
        }
    }

}
