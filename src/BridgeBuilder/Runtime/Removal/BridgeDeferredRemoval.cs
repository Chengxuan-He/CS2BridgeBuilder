using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;
using System.IO;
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
    internal static readonly CS2Mods.Shared.Infrastructure.QueuedLog SilentLog = new("BridgeBuilder.Deletion", false);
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
        catch (Exception e) { SilentLog.Error(e, "Cannot verify rollback for " + owner); return "DeletePending"; }
    }
    internal static bool IsSilent(string owner) => Silent.Contains(owner);
    internal static bool CanEditMap(string owner) => MapConsent.Contains(owner);
    internal static bool CanContinue(string owner) => !Failed.Contains(owner);
    internal static void RevokeMapAuthority(Action<string,long>? revoking = null)
    {
        // No callback in the incoming world may revoke old durable intent or
        // revive an outgoing single request's permission to edit the map.
        foreach (var pair in Attempts)
        {
            var attempt = pair.Value;
            attempt.Receipt = null;
            attempt.Previous = null;
            revoking?.Invoke(pair.Key, attempt.Batch);
        }
        MapConsent.Clear();
    }
    internal static void WorldChanging()
    {
        RevokeMapAuthority();
        Silent.Clear();
        PendingMenuHides.Clear();
        PendingMenuHides.UnionWith(HiddenCreations);
        ReadyOwners.Clear();
        Verified.Clear();
        Results.Clear();
    }
    internal static bool Excluded(string owner) => HiddenCreations.Contains(owner) || BridgeDeletionIntent.Unavailable(owner)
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
            SilentLog.Error(error, "Save task observation unavailable; waiting for paired native notifications.");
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
        if (BridgeDeletionIntent.AwaitingMappings) return;
#if DEBUG
        if (BridgeRenderDiagnosticSession.ReadOnlyAssets) return;
#endif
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
        catch(Exception e) { SilentLog.Error(e, "Tombstone discovery failed; pending files retained."); }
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
            catch (Exception error) { SilentLog.Error(error, "Could not detach the save observer."); }
            _saveMethod = null;
        }
        lock (Saves) Saves.Clear();
        HiddenCreations.Clear();
        RetirementRetries.Clear();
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
                    SilentLog.Error(e, "Deletion cancellation pending for " + owner);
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
    // Session visibility is independent of permission to delete. Neither of these
    // collections authorizes a map edit, file removal, or removal of a new root.
    private static readonly HashSet<string> HiddenCreations = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, (BridgeAssetInfo Pending, BridgeSavedDeck Main, BridgeSavedDeck? Carried)> RetirementRetries = new(StringComparer.Ordinal);
    private static DateTime _nextRetirementRetry;

    internal static void RetireCreation(BridgeAssetInfo pending, BridgeSavedDeck? main, BridgeSavedDeck? carried = null)
    {
        var owner = pending.PrefabName;
        HiddenCreations.Add(owner);
        PendingMenuHides.Add(owner);
        try
        {
            if (main == null)
            {
                // Creation stopped before the native writer returned the root identity.
                // Only this immediate call owns the reservation. Never retry it by name.
                MarkUnsavedCreation(pending);
            }
            else MarkSavedCreation(pending, main, carried);
            if (Pending(owner)) HiddenCreations.Remove(owner);
        }
        catch (IOException) when (main != null)
        {
            RetirementRetries[owner] = (pending, main, carried);
            _nextRetirementRetry = DateTime.UtcNow.AddSeconds(2);
            throw;
        }
    }

    private static void MarkSavedCreation(BridgeAssetInfo pending, BridgeSavedDeck main, BridgeSavedDeck? carried)
    {
        var owner = pending.PrefabName;
        if (BridgeDeletionIntent.Unavailable(owner) || !CanContinue(owner) || CanEditMap(owner)
            || Pending(owner) || Verified.Contains(owner)) return;
        if (pending.IsDoubleDeck != (carried != null))
            throw new InvalidDataException("Incomplete bridge creation identity: " + owner);
        using var identity = main.PinCid();
        using var deckIdentity = carried?.PinCid();
        using var deck = carried?.PinPayload();
        using var root = main.PinPayload();
        using var reader = new StreamReader(root);
        if (!BridgeAssetMetadata.TryRead(reader.ReadToEnd(), out var actual)
            || !actual.Pending || BridgeAssetMetadata.Encode(actual) != BridgeAssetMetadata.Encode(pending))
            throw new InvalidDataException("Refusing to retire a changed bridge root: " + owner);
        MarkFailedCreation(owner);
    }

    internal static void RetryFailedCreations(DateTime now)
    {
        if (RetirementRetries.Count == 0 || now < _nextRetirementRetry
            || BridgeDeletionIntent.AwaitingMappings || Saving) return;
        _nextRetirementRetry = now.AddSeconds(5);
        foreach (var item in RetirementRetries.ToArray())
        {
            try
            {
                MarkSavedCreation(item.Value.Pending, item.Value.Main, item.Value.Carried);
                if (Pending(item.Key)) HiddenCreations.Remove(item.Key);
            }
            catch (IOException error) when (error is not FileNotFoundException and not DirectoryNotFoundException)
            { continue; } // Still busy. The initiating operation already reported the error.
            catch (Exception error)
            {
                SilentLog.Error(error, "Failed creation retained without deletion authority: " + item.Key);
            }
            RetirementRetries.Remove(item.Key);
        }
    }

    private static void MarkUnsavedCreation(BridgeAssetInfo pending)
    {
        var owner = pending.PrefabName;
        if (BridgeDeletionIntent.Unavailable(owner) || !CanContinue(owner) || CanEditMap(owner)
            || Pending(owner) || Verified.Contains(owner)) return;
        var root = UnityEngine.Application.persistentDataPath;
        var directory = BridgeRemovalFiles.Match(root, owner);
        if (!BridgeFileAccess.Exists(directory)) return;
        var path = Path.Combine(directory, "Prefabs", "Bridge.Prefab");
        // Keep a present root pinned until the marker and its evidence have
        // been written. A missing CID must never downgrade a completed root
        // or another creation to anonymous, abandoned output.
        using var stream = BridgeFileAccess.Exists(path) ? BridgeFileAccess.OpenRead(path) : null;
        if (stream != null)
        {
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8, true, 1024, leaveOpen: true);
            var text = reader.ReadToEnd();
            if (BridgeAssetMetadata.TryRead(text, out var actual))
            {
                if (!actual.Pending || BridgeAssetMetadata.Encode(actual) != BridgeAssetMetadata.Encode(pending))
                    throw new InvalidDataException("Refusing to retire a changed bridge root: " + owner);
                MarkFailedCreation(owner);
                return;
            }
            // A failed native text write may have left only its prefix.
            // Do not infer ownership from a complete or unknown document.
            if (!string.IsNullOrWhiteSpace(text) && (!text.TrimStart().StartsWith("{", StringComparison.Ordinal)
                || text.TrimEnd().EndsWith("}", StringComparison.Ordinal)))
                throw new InvalidDataException("Unverified bridge creation output: " + owner);
        }
        if (BridgeDeletionIntent.HasRestoredRoot(root, owner, directory, stream == null ? null : path))
            throw new InvalidDataException("Unverified additional bridge root: " + owner);
        MarkFailedCreation(owner, requireMissingRoot: stream == null);
    }

    internal static void MarkFailedCreation(string owner, bool requireMissingRoot = false)
    {
        if (BridgeDeletionIntent.Unavailable(owner)) return;
        var root = UnityEngine.Application.persistentDataPath;
        var directory = BridgeRemovalFiles.Match(root, owner);
        if (!BridgeFileAccess.Exists(directory)) return;
        if (!Prepare(owner, allowMap: false, batch: 0, reconfirm: false, requireMissingRoot: requireMissingRoot)) return;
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
                if (!BridgeFileAccess.EnumerateFiles(directory).Any(BridgeDeletionIntent.IsPrefabEvidence)
                    && !BridgeDeletionIntent.HasLegacyPrefab(root, owner))
                    MarkFailedCreation(owner, requireMissingRoot: true);
            }
            catch (Exception error) when (error is not UnauthorizedAccessException)
            { SilentLog.Error(error, "Incomplete creation discovery failed: " + owner); }
        }
    }
    internal static bool Prepare(string owner, bool allowMap = true, long batch = 0, bool reconfirm = true,
        bool requireMissingRoot = false)
    {
#if DEBUG
        if (BridgeRenderDiagnosticSession.ReadOnlyAssets)
            return false;
#endif
        if (!BridgeAssetInfo.IsPrefabName(owner) || BridgeDeletionIntent.Unavailable(owner)) return false;
        BridgeDeletionIntent.Receipt? created;
        try
        {
            BridgeZipExport.Invalidate(owner);
            created = BridgeDeletionIntent.Accept(UnityEngine.Application.persistentDataPath, owner, reconfirm, requireMissingRoot);
        }
        catch (Exception failure) when (failure is not IOException)
        {
            SilentLog.Error(failure, "Cannot prepare bridge deletion: " + owner);
            return false;
        }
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
        return true;
    }
    internal static bool Verify(string owner)
    {
        if (!CanContinue(owner) || BridgeDeletionIntent.Unavailable(owner)) return false;
        try
        {
            BridgeDeletionIntent.Verify(UnityEngine.Application.persistentDataPath, owner);
            return true;
        }
        catch (Exception failure) when (failure is not IOException)
        {
            SilentLog.Error(failure, "Cannot verify bridge deletion: " + owner);
            return false;
        }
    }
    internal static bool Schedule(string owner)
    {
        if (!Verify(owner)) return false;
        if (!CanEditMap(owner)) Silent.Add(owner);
        Verified.Remove(owner);
        ReadyOwners.Add(owner);
        BridgeRuntimeRequests.Touch();
        return true;
    }
}
