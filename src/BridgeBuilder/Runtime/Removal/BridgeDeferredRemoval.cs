using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Game.SceneFlow;
using HarmonyLib;

namespace BridgeBuilder.Runtime;

// Native work is session-local; consent survives in the marker/outside ledger.
internal static class BridgeDeferredRemoval
{
    internal static readonly System.Collections.Generic.HashSet<string> ReadyOwners = new(StringComparer.Ordinal);
    // Catalogue exclusion survives a failed map operation or a move to another city.
    // Do not use this queue as permission to edit the map or to remove files.
    internal static readonly HashSet<string> PendingMenuHides = new(StringComparer.Ordinal);
    private static readonly System.Collections.Generic.Dictionary<string,(string Name,int Count)> Results = new();
    internal static void Remember(string owner,string name,int count) => Results[owner]=(name,count);
    internal static (string Name,int Count) Result(string owner) => Results.TryGetValue(owner,out var info)?info:(owner,0);
    internal static readonly System.Collections.Generic.HashSet<string> Verified = new(StringComparer.Ordinal);
    private static readonly HashSet<string> Silent = new(StringComparer.Ordinal);
    internal static readonly Colossal.Logging.ILog SilentLog = Colossal.Logging.LogManager.GetLogger("BridgeBuilder.Deletion").SetShowsErrorsInUI(false);
    // Consent to retire an asset is durable. Consent to edit a map belongs only
    // to the world where the player confirmed it and is never serialized.
    private static readonly HashSet<string> MapConsent = new(StringComparer.Ordinal);
    private static readonly HashSet<string> Failed = new(StringComparer.Ordinal);
    // A bulk confirmation may temporarily take over a queued single deletion.
    // Keep the earlier receipt and map authority separate until mutation starts.
    private sealed class Attempt
    {
        internal long Batch;
        internal BridgeDeletionIntent.Receipt? Receipt;
        internal Attempt? Previous;
        internal bool PreviousMap, PreviousReady, PreviousSilent;
    }
    private static readonly Dictionary<string, Attempt> Attempts = new(StringComparer.Ordinal);
    internal static bool AwaitingCompletion(string owner) => Attempts.ContainsKey(owner);
    internal static void BeginMutation(string owner)
    {
        PendingMenuHides.Add(owner);
        if (!Attempts.TryGetValue(owner, out var attempt)) return;
        attempt.Previous = null;
        attempt.Receipt = null;
    }
    internal static bool ResumeSingle(string owner) => Attempts.TryGetValue(owner, out var attempt)
        && attempt.Batch == 0 && CanEditMap(owner) && !Pending(owner) && CanContinue(owner);
    internal static string FailureStatus(string owner, string fallback)
    {
        try { return Excluded(owner) ? "DeletePending" : fallback; }
        catch (Exception e) { SilentLog.Error("Cannot verify rollback for " + owner + ": " + e); return "DeletePending"; }
    }
    internal static bool IsSilent(string owner) => Silent.Contains(owner);
    internal static bool CanEditMap(string owner) => MapConsent.Contains(owner);
    internal static bool CanContinue(string owner) => !Failed.Contains(owner);
    internal static void RevokeMapAuthority()
    {
        // No callback in the incoming world may revoke old durable intent or
        // revive an outgoing single request's permission to edit the map.
        foreach (var attempt in Attempts.Values)
        {
            attempt.Receipt = null;
            attempt.Previous = null;
        }
        MapConsent.Clear();
    }
    internal static void WorldChanging()
    {
        RevokeMapAuthority();
        Silent.Clear();
        PendingMenuHides.Clear();
        ReadyOwners.Clear();
        Verified.Clear();
        Results.Clear();
    }
    internal static bool Excluded(string owner) => BridgeDeletionIntent.Unavailable(owner)
        || BridgeDeletionIntent.Contains(UnityEngine.Application.persistentDataPath, owner);
    internal static bool ExcludedPrefab(Game.Prefabs.PrefabBase prefab)
    {
        if (prefab == null || !BridgeAssetInfo.TryFileOwner(prefab.name, out var owner)) return false;
        // Resolving asset paths for an unexamined mapping can itself contact
        // the mapped target. Restrict only exact bridge construction names.
        if (BridgeDeletionIntent.Unavailable(owner))
            return prefab is Game.Prefabs.NetGeometryPrefab && !prefab.isBuiltin && !prefab.isReadOnly
                && BridgeOwnedDirectoryRemoval.RootName(owner, prefab.name);
        return BridgeRemovalNetwork.Owns(owner, prefab) && Excluded(owner);
    }
    // SaveLoadGame also queues loads and overwrite prompts. A recovery save
    // can run outside that queue while one of those tasks finishes.
    private const string SaveObserver = "BridgeBuilder.SaveObserver";
    private static MethodInfo? _saveMethod;
    private static long _lastStart;
    private static readonly List<(string Name, long Start, Task? Operation)> Saves = new();
    internal static bool Saving
    {
        get
        {
            lock (Saves)
            {
                if (Saves.Count > 0)
                {
                    Saves.RemoveAll(save => save.Operation?.IsCompleted == true);
                    if (Saves.Count > 0) return true;
                }
            }
            // Editor serialization also uses SaveGameSystem.RunOnce, but can bypass
            // the save-game UI event. Enabled spans Serialize through write completion.
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            return world != null && world.IsCreated
                && world.GetExistingSystemManaged<Game.Serialization.SaveGameSystem>()?.Enabled == true;
        }
    }
    private static GameManager? _game;
    internal static void Initialize()
    {
        if (_game != null) Stop();
        BridgeDeletionIntent.AwaitingMappings = true;
        WorldChanging();
        Failed.Clear();
        Attempts.Clear();
        BridgeDeletionIntent.ResetConfirmations();
        _game=GameManager.instance;
        _game.onGameSaveLoad+=SaveChanged;
        try
        {
            // The Texture overload delegates here. Observe only the method that
            // publishes the events. Do not wrap the task or change its outcome.
            _saveMethod = typeof(GameManager).GetMethod(nameof(GameManager.Save), new[]
            {
                typeof(string), typeof(Game.Assets.SaveInfo), typeof(Colossal.IO.AssetDatabase.ILocalAssetDatabase),
                typeof(Game.UI.ScreenCaptureHelper.AsyncRequest)
            }) ?? throw new MissingMethodException("GameManager.Save");
            new Harmony(SaveObserver).Patch(_saveMethod,
                prefix: new HarmonyMethod(typeof(BridgeDeferredRemoval), nameof(BeforeSave)),
                postfix: new HarmonyMethod(typeof(BridgeDeferredRemoval), nameof(ObserveSave)));
        }
        catch (Exception error)
        {
            SilentLog.Error("Save task observation unavailable; waiting for paired native notifications: " + error);
        }
    }
    internal static void MappingsReady()
    {
        if (!BridgeDeletionIntent.AwaitingMappings) return;
        BridgeDeletionIntent.AwaitingMappings = false;
        BridgeRuntimeRequests.Touch();
    }
    internal static void Resume()
    {
        if (BridgeDeletionIntent.AwaitingMappings || BridgeRenderDiagnosticSession.ReadOnlyAssets) return;
        try
        {
            foreach(var owner in BridgeDeletionIntent.Owners(UnityEngine.Application.persistentDataPath))
            {
                if (!CanEditMap(owner)) PendingMenuHides.Add(owner);
                if (ReadyOwners.Contains(owner) || Verified.Contains(owner) || Failed.Contains(owner)
                    || CanEditMap(owner) || BridgeBulkRemoval.IncludesMapOwner(owner)) continue;
                Silent.Add(owner);
                ReadyOwners.Add(owner);
            }
        }
        catch(Exception e) { SilentLog.Error("Tombstone discovery failed; pending files retained: "+e); }
    }
    // The start notification is synchronous, before Save's first await. Bound
    // the search to this invocation: an inline end may already have removed
    // its start, leaving an earlier save with the same name still pending.
    private static void BeforeSave(out long __state)
    {
        lock (Saves) __state = _lastStart;
    }
    private static void ObserveSave(string __0, Task<bool> __result, long __state)
    {
        lock (Saves)
        {
            int index = Saves.FindLastIndex(save => save.Start > __state && save.Name == __0 && save.Operation == null);
            if (index >= 0) Saves[index] = (__0, Saves[index].Start, __result);
        }
    }
    private static void SaveChanged(string name,string preview,bool start,bool success)
    {
        lock (Saves)
        {
            if (start)
            {
                Saves.RemoveAll(save => save.Operation?.IsCompleted == true);
                Saves.Add((name, ++_lastStart, null));
            }
            else
            {
                // A bound save lasts through its own finally, including faults
                // and cancellation. Only unobserved saves need the end event.
                int index = Saves.FindLastIndex(save => save.Name == name && save.Operation == null);
                if (index >= 0) Saves.RemoveAt(index);
            }
        }
    }
    internal static void Stop()
    {
        RevokeMapAuthority();
        if(_game!=null) _game.onGameSaveLoad-=SaveChanged;
        _game=null;
        if (_saveMethod != null)
        {
            try { new Harmony(SaveObserver).Unpatch(_saveMethod, HarmonyPatchType.All, SaveObserver); }
            catch (Exception error) { SilentLog.Error("Could not detach the save observer: " + error); }
            _saveMethod = null;
        }
        lock (Saves) Saves.Clear();
        ReadyOwners.Clear();
        PendingMenuHides.Clear();
    }
    internal static void CompleteBatch(string owner, long batch)
    {
        // Discovery can fail before this owner was ever admitted. Late duplicate
        // failure callbacks must not consume a restored single request either.
        if (Attempts.TryGetValue(owner, out var attempt) && attempt.Batch == batch)
            Complete(owner, false);
    }
    internal static void Complete(string owner,bool success)
    {
        if (Attempts.TryGetValue(owner, out var attempt))
        {
            Attempts.Remove(owner);
            if (!success)
            {
                try
                {
                    attempt.Receipt?.Cancel();
                    if (attempt.Previous != null)
                    {
                        attempt.Previous.Receipt?.VerifyUnchanged();
                        BridgeDeletionIntent.Verify(UnityEngine.Application.persistentDataPath, owner);
                    }
                }
                catch (Exception e)
                {
                    attempt.Previous = null;
                    SilentLog.Error("Deletion cancellation pending for " + owner + ": " + e);
                }
                if (attempt.Previous != null)
                {
                    Attempts[owner] = attempt.Previous;
                    if (attempt.PreviousMap) MapConsent.Add(owner); else MapConsent.Remove(owner);
                    if (attempt.PreviousReady) ReadyOwners.Add(owner); else ReadyOwners.Remove(owner);
                    if (attempt.PreviousSilent) Silent.Add(owner); else Silent.Remove(owner);
                    BridgeRuntimeRequests.Touch();
                    return;
                }
            }
        }
        ReadyOwners.Remove(owner); Results.Remove(owner);
        MapConsent.Remove(owner);
        if (success) Verified.Add(owner);
        else
        {
            Verified.Remove(owner);
            Failed.Add(owner);
            // The menu pass rechecks the marker after any preflight rollback.
            PendingMenuHides.Add(owner);
        }
        // Never make durable deletion intent selectable again on a failed native phase.
        BridgeRuntimeRequests.Touch();
    }
    internal static bool Pending(string owner)=>ReadyOwners.Contains(owner);
    internal static void MarkFailedCreation(string owner)
    {
        if (BridgeDeletionIntent.Unavailable(owner)) return;
        var root = UnityEngine.Application.persistentDataPath;
        var directory = BridgeRemovalFiles.Match(root, owner);
        if (!BridgeFileAccess.Exists(directory)) return;
        Prepare(owner, allowMap: false, batch: 0, reconfirm: false);
        BeginMutation(owner); // Failed creation already wrote an incomplete owner.
        Silent.Add(owner);
        Verified.Remove(owner);
        ReadyOwners.Add(owner);
    }

    internal static void DiscoverIncompleteCreations()
    {
        if (BridgeDeletionIntent.AwaitingMappings) return;
        var root = UnityEngine.Application.persistentDataPath;
        foreach (var owner in BridgeOwnedDirectoryRemoval.Owners(root))
        {
            try
            {
                if (BridgeDeletionIntent.Unavailable(owner) || BridgeAssetCatalog.CreatingOrRetiring(owner)
                    || !CanContinue(owner)) continue;
                var directory = BridgeRemovalFiles.Match(root, owner);
                if (!BridgeFileAccess.EnumerateFiles(directory)
                    .Any(path => path.EndsWith(".Prefab", StringComparison.OrdinalIgnoreCase)))
                    MarkFailedCreation(owner);
            }
            catch (Exception error) when (error is not UnauthorizedAccessException)
            { SilentLog.Error("Incomplete creation discovery failed: " + owner + ": " + error); }
        }
    }
    internal static void Prepare(string owner, bool allowMap = true, long batch = 0, bool reconfirm = true)
    {
        if (BridgeRenderDiagnosticSession.ReadOnlyAssets)
            throw new InvalidOperationException("Asset deletion is disabled in a diagnostic session.");
        BridgeRemovalFiles.Match(UnityEngine.Application.persistentDataPath, owner);
        BridgeZipExport.Invalidate(owner);
        var created = BridgeDeletionIntent.Accept(UnityEngine.Application.persistentDataPath, owner, reconfirm);
        // A canceled request can leave a queued visibility check. Its successor
        // must finish its own preflight before it may change the native menu.
        if (created.HasValue) PendingMenuHides.Remove(owner);
        Attempts.TryGetValue(owner, out var previous);
        Attempts[owner] = new Attempt
        {
            Batch = batch, Receipt = created,
            Previous = batch != 0 && previous?.Batch == 0 ? previous : null,
            PreviousMap = CanEditMap(owner), PreviousReady = Pending(owner), PreviousSilent = IsSilent(owner)
        };
        Failed.Remove(owner);
        Verified.Remove(owner);
        if (allowMap) { MapConsent.Add(owner); Silent.Remove(owner); }
        else MapConsent.Remove(owner);
    }
    internal static void Verify(string owner)
    {
        if (!CanContinue(owner)) throw new InvalidOperationException("Bridge removal was canceled: " + owner);
        BridgeDeletionIntent.Verify(UnityEngine.Application.persistentDataPath, owner);
    }
    internal static void Schedule(string owner)
    {
        Verify(owner);
        if (!CanEditMap(owner)) Silent.Add(owner);
        Verified.Remove(owner);
        ReadyOwners.Add(owner);
        BridgeRuntimeRequests.Touch();
    }
}
