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
    internal string VariantName { get; set; } = string.Empty;
    internal string StyleId { get; set; } = string.Empty;
    internal Game.Rendering.ColorSet? Palette { get; set; }
    internal int AppearanceRevision { get; set; }
}

/// <summary>Moves UI requests onto the PrefabUpdate system without exposing mutable prefab state to JS.</summary>
internal static class BridgeRuntimeRequests
{
    private static readonly object Gate = new();
    private static readonly Queue<BridgeRuntimeRequest> Requests = new();
    private static BridgeRuntimeRequest? _activeCreation;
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
            if (request.Action == BridgeRuntimeAction.Create && SameCreation(_activeCreation, request)) return;
            foreach (var queued in Requests)
            {
                if (request.Action == BridgeRuntimeAction.Create && SameCreation(queued, request)) return;
                last = queued;
            }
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

    // Only concurrent copies of the same command are duplicates. Changes to
    // appearance, name, direction, decks or placement intent keep their FIFO slot.
    private static bool SameCreation(BridgeRuntimeRequest? prior, BridgeRuntimeRequest next) =>
        prior != null && prior.Action == BridgeRuntimeAction.Create &&
        prior.BuildAfterCreate == next.BuildAfterCreate && prior.StyleId == next.StyleId &&
        prior.UpperDeckId == next.UpperDeckId && prior.LowerDeckId == next.LowerDeckId &&
        prior.LowerDeckOpposite == next.LowerDeckOpposite && prior.DisplayName == next.DisplayName &&
        EqualityComparer<Game.Rendering.ColorSet?>.Default.Equals(prior.Palette, next.Palette);

    internal static void EndCreation(BridgeRuntimeRequest request)
    {
        lock (Gate)
            if (ReferenceEquals(_activeCreation, request)) _activeCreation = null;
    }

    internal static BridgeRuntimeRequest? PendingAppearance(string owner)
    {
        lock (Gate)
        {
            BridgeRuntimeRequest? latest = null;
            foreach (var request in Requests)
                if (request.Action == BridgeRuntimeAction.Appearance && request.PrefabName == owner)
                    latest = request;
            return latest;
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
            _activeCreation = null;
            _catalogLoading = true;
            _status = new RuntimeUiMessage(string.Empty);
            _revision++;
        }
    }

    internal static bool TryTake(out BridgeRuntimeRequest? request, bool allowDelete = true)
    {
        lock (Gate)
        {
            request = _activeCreation == null && Requests.Count > 0 &&
                (allowDelete || Requests.Peek().Action != BridgeRuntimeAction.Delete) ? Requests.Dequeue() : null;
            if (request?.Action == BridgeRuntimeAction.Create) _activeCreation = request;
            return request != null;
        }
    }

    internal static bool HasQueuedCreation
    {
        get
        {
            lock (Gate)
            {
                foreach (var request in Requests)
                    if (request.Action == BridgeRuntimeAction.Create) return true;
                return false;
            }
        }
    }

    internal static void Complete(string statusKey, params object[] arguments)
    {
        bool failure = statusKey is not ("" or "CreatedActive" or "CreatedManage" or "CreatedLocked"
            or "Activated" or "ActivateLocked" or "Renamed" or "Deleted");
        Publish(new RuntimeUiMessage(failure ? statusKey : string.Empty, arguments));
        if (!failure) return;
        // Keep diagnostics outside the request lock. Localized text is rendered
        // only by the UI; the first two inputs carry the label and/or UUID.
        string? first = arguments.Length > 0 ? arguments[0] as string : null;
        string? second = arguments.Length > 1 ? arguments[1] as string : null;
        Mod.Log.Error($"Bridge panel error: stage='{statusKey}', input='{first}', owner='{second}'.");
    }

    // The caller already reported this operation with its original exception.
    internal static void CompleteReportedFailure(string statusKey) => Publish(new RuntimeUiMessage(statusKey));

    private static void Publish(RuntimeUiMessage status)
    {
        lock (Gate)
        {
            _status = status;
            _revision++;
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
