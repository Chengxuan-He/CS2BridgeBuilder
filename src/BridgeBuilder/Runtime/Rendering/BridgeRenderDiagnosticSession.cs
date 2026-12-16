#if DEBUG
using System;
using System.IO;
using UnityEngine;

namespace BridgeBuilder.Runtime;

// Opt-in observation session. The latch deliberately lasts until mod unload:
// completing/removing a capture must not unexpectedly resume asset mutations.
internal static class BridgeRenderDiagnosticSession
{
    internal static bool ReadOnlyAssets { get; private set; }

    [Serializable]
    private sealed class Request
    {
        public string requestId = "";
        public string owner = "";
        public bool readOnlyAssets;
    }

    internal static void Start()
    {
        ReadOnlyAssets = false;
        try
        {
            var path = Path.Combine(Application.persistentDataPath, "ModsData", "BridgeBuilder", "RenderDiagnostics", "request.json");
            if (!File.Exists(path)) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(path));
            ReadOnlyAssets = request != null && request.readOnlyAssets && Guid.TryParse(request.requestId, out _)
                && request.owner != null && request.owner.Length == 37 && request.owner[0] == 'b'
                && Guid.TryParse(request.owner.Substring(1), out _);
            if (ReadOnlyAssets)
                Mod.Log.Info("Read-only render diagnostic session: bridge self-check migration, recovery and deferred deletion suspended until next mod load without this request. Native city saving is not disabled.");
        }
        catch (Exception error) { BridgeRenderReadbacks.Warn(error, "Unable to read render diagnostic session request."); }
    }
}
#endif
