using System;
using System.IO;

namespace BridgeBuilder.Runtime;

internal static class BridgeRemovalFiles
{
    internal static string Match(string root,string owner)
    {
        if (!BridgeAssetInfo.IsPrefabName(owner))
            throw new InvalidDataException("Invalid bridge UUID.");
        string imported=Path.GetFullPath(Path.Combine(root,"ImportedData"));
        string target=Path.GetFullPath(Path.Combine(imported,owner));
        if(!string.Equals(Path.GetDirectoryName(target),imported,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Bridge directory must be an immediate child of ImportedData.");
        return target;
    }

    internal static void Clear(string root,string owner)
    {
        string directory=Match(root,owner);
        if (!BridgeFileAccess.Exists(directory)) return;
        RequireExclusive(root, directory, owner);
        // Leave the marker until the payload is gone. Interrupted cleanup then retains
        // the distinction between an old directory and an unmarked, reinstalled bridge.
        BridgeFileAccess.DeletePayload(directory, lastEntry: ".bridgebuilderdeleted");
    }
    internal static void RequireExclusive(string root, string source, string owner)
        => BridgeFileAccess.RequireOwnerRemoval(root, owner, new[] { source });

}
