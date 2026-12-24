using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game;
using BridgeBuilder.Settings;
using BridgeBuilder.Systems;
using Game.SceneFlow;
using Game.UI.Localization;
using Game.UI;

namespace BridgeBuilder.Runtime;

internal static class BridgeBulkRemoval
{
    internal static int Context { get; private set; }
    private static object? _pending;
    private static readonly Queue<string> _remaining = new();
    private static string? _current;
    private static readonly HashSet<string> _outstanding = new(StringComparer.Ordinal);
    private static readonly HashSet<string> DisplacedSingles = new(StringComparer.Ordinal);
    internal static bool Authorizes(long batch,string owner)
    {
        if (!BridgeDeferredRemoval.CanContinue(owner)) return false;
        if (batch != 0) return _batch == batch && _running && _mapReady && _outstanding.Contains(owner);
        if (!IncludesMapOwner(owner)) return BridgeDeferredRemoval.CanEditMap(owner);
        // A queued single can be dequeued during the batch. Wait until the whole
        // barrier closes before re-enqueuing a still-authorized single on refusal.
        DisplacedSingles.Add(owner);
        return false;
    }
    private static long _sequence, _batch;
    private static string[] _targets = Array.Empty<string>();
    internal static IReadOnlyList<string> Targets => _targets;
    internal static long ActiveBatch => _batch;
    internal static void BeginMapMutation()
    {
        foreach (var owner in _targets) BridgeDeferredRemoval.BeginMutation(owner);
    }
    internal static bool MapWasClearedFor(string owner) => _running && _mapReady && _outstanding.Contains(owner);
    private static bool _ask, _confirmed, _running, _mapReady, _capturePlaced, _selection;
    private static RemainingOwners _failed;
    internal static Func<bool>? NativeReady;
    private static bool Ready => NativeReady?.Invoke()==true && GameManager.instance != null
        && GameManager.instance.state == GameManager.State.WorldReady
        && !GameManager.instance.isGameLoading && BridgeAssetLoading.Ready
        && !BridgeStartupAssetSystem.IsStartupInspection && !BridgeDeferredRemoval.Saving
        && (GameManager.instance.gameMode == GameMode.MainMenu || (GameManager.instance.gameMode & (GameMode.Game | GameMode.Editor)) != 0);
    // Include confirmed map-only owners and exclude newly created owners.
    internal static bool IncludesMapOwner(string owner) => Array.IndexOf(_targets,owner)>=0;
    internal static Func<IEnumerable<string>>? PlacedOwners;

    internal static void Stop()
    {
        DisplacedSingles.Clear();
        if (_batch == 0) BridgeDeferredRemoval.RevokeMapAuthority();
        else
        {
            // Never refresh UI bindings or inspect files from a teardown diagnostic.
            BridgeDeferredRemoval.RevokeMapAuthority((owner, batch) =>
            {
                if (batch == _batch) _failed.Add(owner);
            });
            BridgeShutdownCleanup.ReportInterruptedBatch(FailureMessage("session ended before verification", _failed));
        }
        Context++;
        _pending = null;
        _current = null;
        _remaining.Clear();
        _targets = Array.Empty<string>();
        _batch = 0;
        _outstanding.Clear();
        _failed = default;
        _ask = _confirmed = _running = _mapReady = _capturePlaced = _selection = false;
    }

    internal static void WorldChanging()
    {
        Context++;
        DisplacedSingles.Clear();
        BridgeDeferredRemoval.RevokeMapAuthority();
        _mapReady = false;
        // Only the settings command can be offered again. A selection is world-local.
        if (_pending != null) { _ask = _pending is not string[]; _pending = null; }
        if (_batch == 0) return;
        // Rebuild the entire barrier, even when the first owner has already completed.
        // Neither queued handles nor permission to edit placed instances can cross worlds.
        _capturePlaced = false;
        _current = null;
        _remaining.Clear();
        _outstanding.Clear();
        _running = false;
        _confirmed = true;
    }

    internal static void RequestConfirmation()
    {
        if (_pending != null || _batch != 0) return;
        _ask = true;
        ShowConfirmation();
    }

    internal static int RejectMap(string reason)
    {
        _confirmed = _running = false;
        _remaining.Clear();
        Failed("map cleanup (" + reason + ")");
        return -1;
    }

    internal static bool Update(Func<int> finishMap)
    {
        if (_ask) ShowConfirmation();
        if (_batch == 0) return true;
        if (GameManager.instance?.userInterface?.appBindings == null || !Ready) return false;
        if (_current!=null && BridgeDeferredRemoval.Pending(_current))
        {
            _current=null;
        }
        if (_current != null || (!_running && !_confirmed)) return true;
        int removed = 0;
        if (!_mapReady)
        {
            try
            {
                if (_capturePlaced)
                {
                    _capturePlaced = false;
                    var root = UnityEngine.Application.persistentDataPath;
                    var placed = (PlacedOwners?.Invoke() ?? Array.Empty<string>()).Distinct()
                        .Where(o => !IncludesMapOwner(o) && !BridgeFileAccess.Exists(BridgeRemovalFiles.Match(root, o))).ToArray();
                    _targets = _targets.Concat(placed).ToArray();
                    foreach (var owner in placed)
                        if (!BridgeDeferredRemoval.Prepare(owner, batch: _batch))
                        {
                            RejectMap("Cannot prepare removal: " + owner);
                            return false;
                        }
                }
                foreach (var owner in _targets)
                    if (!BridgeDeferredRemoval.Verify(owner))
                    {
                        RejectMap("Removal no longer authorized: " + owner);
                        return false;
                    }
                if (GameManager.instance.gameMode != GameMode.MainMenu) removed = finishMap();
                if (removed < 0) return false;
            }
            catch (Exception e)
            {
                _confirmed = _running = false;
                _remaining.Clear();
                Failed("map cleanup", e);
                return false;
            }
        }
        _mapReady = true;
        if (_running) { if (_remaining.Count != 0) Next(); }
        else
        {
            _confirmed = false;
            RemoveConfirmed(removed);
        }
        return true;
    }

    internal static bool RequestSelection(string[] owners, string prompt, Func<bool> stillCurrent)
    {
        if (_pending != null || _ask || _batch != 0 || !Ready || owners.Length == 0 ||
            GameManager.instance?.userInterface?.appBindings == null) return false;
        var selected = owners.Distinct(StringComparer.Ordinal).ToArray();
        foreach (var owner in selected) BridgeRemovalFiles.Match(UnityEngine.Application.persistentDataPath, owner);
        ShowConfirmation(selected, prompt, stillCurrent);
        return true;
    }

    private static void ShowConfirmation(string[]? selected = null, string? prompt = null, Func<bool>? stillCurrent = null)
    {
        var bindings = GameManager.instance?.userInterface?.appBindings;
        if (bindings == null) return;
        var confirmation = _pending = (object?)selected ?? new object();
        _ask = false;
        try
        {
            var dialog = new ConfirmationDialog(
                LocalizedString.Value(RuntimeUiText.Get("Warning")),
                LocalizedString.Value(prompt ?? RuntimeUiText.Get("RemoveAllBridgesConfirm")),
                LocalizedString.Value(RuntimeUiText.Get(selected == null ? "ContinueRemoval" : "BatchDelete")),
                LocalizedString.Value(RuntimeUiText.Get("Cancel")), Array.Empty<LocalizedString>());
            bindings.ShowConfirmationDialog(dialog, result =>
            {
                if (!ReferenceEquals(_pending, confirmation)) return;
                _pending = null;
                if (result == 0)
                {
                    if (selected != null)
                    {
                        try
                        {
                            if (!Ready)
                            {
                                Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("DeleteSelectionBusy"));
                                return;
                            }
                            if (stillCurrent?.Invoke() != true)
                            {
                                Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("DeleteMissing"));
                                return;
                            }
                        }
                        catch (Exception e)
                        {
                            Mod.Log.Warn(e, "Could not revalidate selected bridges");
                            Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("RemoveAllBridgesFailed"));
                            return;
                        }
                    }
                    _selection = selected != null;
                    _batch = ++_sequence;
                    try
                    {
                        var game = GameManager.instance;
                        if (game == null) { Failed("No active game context."); return; }
                        bool allowMap = !game.isGameLoading && game.state == GameManager.State.WorldReady;
                        _capturePlaced = selected == null && allowMap && !Ready;
                        _targets = selected ?? BridgeOwnedDirectoryRemoval.Owners(UnityEngine.Application.persistentDataPath)
                            .Concat(allowMap && !_capturePlaced ? PlacedOwners?.Invoke() ?? Array.Empty<string>() : Array.Empty<string>())
                            .Distinct(StringComparer.Ordinal).OrderBy(owner=>owner,StringComparer.Ordinal).ToArray();
                        foreach (var owner in _targets)
                            if (!BridgeDeferredRemoval.Prepare(owner, allowMap, _batch))
                            {
                                Failed("Cannot prepare removal: " + owner);
                                return;
                            }
                    }
                    catch(Exception e){ Failed("target discovery", e); return; }
                    _confirmed = true;
                }
            });
        }
        catch (Exception exception)
        {
            _pending = null;
            Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("RemoveAllBridgesFailed"));
            Mod.Log.Warn(exception, "Could not display remove-all-bridges confirmation");
        }
    }

    private static void RemoveConfirmed(int removedFromMap)
    {
        try
        {
            if (_targets.Length == 0)
            {
                FinishBatch(removedFromMap == 0 ? "RemoveAllBridgesEmpty" : "RemoveAllBridgesDone");
                return;
            }
            _running = true;
            _outstanding.UnionWith(_targets);
            foreach (var owner in _targets) _remaining.Enqueue(owner);
            Next();
        }
        catch (Exception exception) { _mapReady = false; Failed("batch scheduling", exception); }
    }

    internal static void Completed(string owner, bool success, Func<IReadOnlyList<string>, string?>? commit = null)
    {
        if (!_running || !_outstanding.Remove(owner)) return;
        if (_current==owner) _current=null;
        if (!success)
        {
            _failed.Add(owner);
            BridgeDeferredRemoval.CompleteBatch(owner, _batch);
        }
        if (_outstanding.Count!=0) return;
        try
        {
            var remaining = VerifyTargets();
            if (_failed.Count != 0 || remaining.Count != 0)
            {
                Failed("final logical/index/management verification", remaining: remaining.Count == 0 ? _failed : remaining);
                return;
            }
            // Per-owner visibility alone never authorizes shutdown cleanup.
            // The owning world rechecks the complete map snapshot before committing.
            if (commit?.Invoke(_targets) is { } reason)
            {
                Failed("terminal verification (" + reason + ")", terminalCheckFailed: true);
                return;
            }
            FinishBatch("RemoveAllBridgesDone");
        }
        catch(Exception e){ Failed("terminal verification", e, terminalCheckFailed: true); }
    }

    // Capture unresolved identities during verification, rollback or revocation.
    // A normal successful operation needs no diagnostic buffer.
    private struct RemainingOwners
    {
        private StringBuilder? _ids;
        internal int Count { get; private set; }
        internal void Add(string owner)
        {
            _ids ??= new StringBuilder();
            if (Count++ != 0) _ids.Append(", ");
            _ids.Append(owner);
        }
        public override string ToString() => _ids?.ToString() ?? string.Empty;
    }

    private static RemainingOwners VerifyTargets()
    {
        var rows = BridgeBuilder.UI.BridgeBuilderUISystem.SyncVerifiedRemoval(_targets);
        var visible = rows.Length == 0 ? null : new HashSet<string>(rows, StringComparer.Ordinal);
        var remaining = new RemainingOwners();
        foreach (var owner in _targets)
            if (!BridgeDeferredRemoval.Verified.Contains(owner) || !BridgeDeferredRemoval.Excluded(owner)
                || visible?.Contains(owner) == true) remaining.Add(owner);
        return remaining;
    }

    private static string FailureMessage(string stage, RemainingOwners remaining) =>
        $"Bridge removal batch {_batch} failed: stage={stage}; remainingCount={remaining.Count}; remainingUUIDs=[{remaining}].";

    private static void Next()
    {
        while (_remaining.Count != 0 && !_outstanding.Contains(_remaining.Peek())) _remaining.Dequeue();
        if (_remaining.Count == 0) return;
        _current = _remaining.Dequeue();
        if(GameManager.instance.gameMode==GameMode.MainMenu || BridgeDeferredRemoval.Pending(_current))
        {
            try { if (!BridgeDeferredRemoval.Schedule(_current)) Completed(_current, false); }
            catch(Exception e)
            {
                Mod.Log.Error(e, $"Could not schedule bridge removal: batch={_batch}, UUID={_current}.");
                Completed(_current,false);
            }
            return;
        }
        BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest { Action = BridgeRuntimeAction.Delete,
            PrefabName = _current, RemovalBatch = _batch }, "");
    }

    private static void FinishBatch(string key)
    {
        long batch = _batch;
        bool quietSuccess = _selection && key == "RemoveAllBridgesDone";
        _batch = 0;
        _failed = default;
        _confirmed = _running = _mapReady = _capturePlaced = _selection = false;
        _targets = Array.Empty<string>();
        _remaining.Clear();
        _outstanding.Clear();
        _current = null;
        if (batch == 0) return;
        foreach (var owner in DisplacedSingles)
            if (BridgeDeferredRemoval.ResumeSingle(owner))
                BridgeRuntimeRequests.Enqueue(new BridgeRuntimeRequest { Action = BridgeRuntimeAction.Delete, PrefabName = owner }, "");
        DisplacedSingles.Clear();
        string messageKey = key == "RemoveAllBridgesEmpty" ? "RemoveAllBridgesDone" : key;
        if (!quietSuccess) Mod.TryShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get(messageKey));
        // An unavailable UI cannot receive this event. Never replay a terminal result.
    }

    private static void Failed(string stage, Exception? cause = null, bool terminalCheckFailed = false,
        RemainingOwners remaining = default)
    {
        bool verifiedList = remaining.Count != 0;
        bool pending = false;
        foreach (var owner in _targets)
        {
            bool verified = BridgeDeferredRemoval.Verified.Contains(owner);
            // A failed map barrier invalidates all provisional completions.
            if (!verifiedList && (terminalCheckFailed || !_running || !verified)) remaining.Add(owner);
            if (verified)
            {
                // A provisional success in this batch still has live map
                // observations. Only a fresh confirmation can retry it.
                if (_running && !_outstanding.Contains(owner))
                {
                    BridgeDeferredRemoval.Complete(owner, false);
                    if (terminalCheckFailed)
                        pending |= BridgeDeferredRemoval.FailureStatus(owner, "") == "DeletePending";
                }
                continue;
            }
            BridgeDeferredRemoval.CompleteBatch(owner, _batch);
            pending |= BridgeDeferredRemoval.FailureStatus(owner, "") == "DeletePending";
        }
        var message = FailureMessage(stage, remaining);
        if (cause == null) Mod.Log.Error(message);
        else Mod.Log.Error(cause, message);
        FinishBatch(pending ? "DeletePending" : "RemoveAllBridgesFailed");
    }
}
