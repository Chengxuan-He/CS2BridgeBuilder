using System.Collections.Generic;
using BridgeBuilder.Settings;

namespace BridgeBuilder.Runtime;

internal enum BridgeRuntimeAction
{
    Refresh,
    Create,
    Activate,
    Rename,
    Delete,
    Appearance,
}

internal sealed class BridgeRuntimeRequest
{
    internal BridgeRuntimeAction Action { get; set; }
    internal long RemovalBatch { get; set; }
    internal bool BuildAfterCreate { get; set; }
    internal bool LowerDeckOpposite { get; set; } = true;
    internal string PrefabName { get; set; } = string.Empty;
    internal string DisplayName { get; set; } = string.Empty;
    internal string UpperDeckId { get; set; } = string.Empty;
    internal string LowerDeckId { get; set; } = string.Empty;
    internal string StyleId { get; set; } = string.Empty;
    internal Game.Rendering.ColorSet? Palette { get; set; }
    internal int AppearanceRevision { get; set; }
}

/// <summary>Moves UI requests onto the PrefabUpdate system without exposing mutable prefab state to JS.</summary>
internal static class BridgeRuntimeRequests
{
    private static readonly object Gate = new();
    private static readonly Queue<BridgeRuntimeRequest> Requests = new();
    private static RuntimeUiMessage _status = new(string.Empty);
    private static int _revision;
    private static int _catalogRevision;
    private static bool _catalogLoading = true;
    private static bool _worldChanging;

    internal static bool CatalogLoading
    {
        get { lock (Gate) return _catalogLoading; }
    }

    internal static void BeginCatalogLoad(bool worldLoaded = false)
    {
        lock (Gate)
        {
            if (worldLoaded) _worldChanging = false;
            _catalogLoading = true;
            _revision++;
        }
    }

    internal static void EndCatalogLoad()
    {
        lock (Gate)
        {
            _catalogLoading = false;
            foreach (var request in Requests)
                if (request.Action == BridgeRuntimeAction.Refresh) _catalogLoading = true;
            _revision++;
        }
    }

    internal static int Revision
    {
        get { lock (Gate) return _revision; }
    }

    // A deletion batch publishes progress for every owner. Actual catalogue
    // changes (including unrelated edits) may still require a full rebind.
    internal static int CatalogRevision
    {
        get { lock (Gate) return _catalogRevision; }
    }

    internal static string Status
    {
        get { lock (Gate) return _status.Text; }
    }

    internal static void Enqueue(BridgeRuntimeRequest request, string statusKey)
    {
        lock (Gate)
        {
            // A binding from the old panel can still fire while the world is loading.
            if (_worldChanging) return;
            // Coalesce adjacent typing events only; other actions are ordering barriers.
            if (request.Action == BridgeRuntimeAction.Refresh) _catalogLoading = true;
            BridgeRuntimeRequest? last = null;
            foreach (var queued in Requests) last = queued;
            if (request.Action == BridgeRuntimeAction.Rename && last?.Action == BridgeRuntimeAction.Rename
                && last.PrefabName == request.PrefabName)
                last.DisplayName = request.DisplayName;
            else
                Requests.Enqueue(request);
            // Routine progress/success is not a persistent footer notification.
            _status = new RuntimeUiMessage(string.Empty);
            _revision++;
        }
    }

    internal static void WorldChanging()
    {
        lock (Gate)
        {
            // Requests name a selection in the outgoing world. Durable deletion
            // intent has its own owner and must never depend on this UI queue.
            _worldChanging = true;
            Requests.Clear();
            _catalogLoading = true;
            _status = new RuntimeUiMessage(string.Empty);
            _revision++;
        }
    }

    internal static bool TryTake(out BridgeRuntimeRequest? request, bool allowDelete = true)
    {
        lock (Gate)
        {
            request = Requests.Count > 0 && (allowDelete || Requests.Peek().Action != BridgeRuntimeAction.Delete) ? Requests.Dequeue() : null;
            return request != null;
        }
    }

    internal static void Complete(string statusKey, params object[] arguments)
    {
        lock (Gate)
        {
            _status = new RuntimeUiMessage(statusKey is "CreatedActive" or "CreatedManage"
                or "CreatedLocked" or "Activated" or "ActivateLocked" or "Renamed" or "Deleted"
                ? string.Empty : statusKey, arguments);
            _revision++;
            // Log at publication, never from bindings/getters refreshed every frame or locale change.
            if (_status.Text.Length != 0)
                Mod.Log.Error($"Bridge panel error: stage='{statusKey}'; context=[{string.Join(", ", arguments)}]. {_status.Text}");
        }
    }

    internal static void Touch(bool catalogChanged = false)
    {
        lock (Gate)
        {
            if (catalogChanged) _catalogRevision++;
            _revision++;
        }
    }
}
