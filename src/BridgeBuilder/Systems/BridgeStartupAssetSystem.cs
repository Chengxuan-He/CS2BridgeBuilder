using BridgeBuilder.Runtime;
using BridgeBuilder.Bridges;
using Game.Prefabs;
using BridgeBuilder.Settings;
using Colossal.Serialization.Entities;
using Game;
using Game.SceneFlow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace BridgeBuilder.Systems;

/// <summary>Inspect loaded references once both the mod and main menu have finished loading.</summary>
public partial class BridgeStartupAssetSystem : GameSystemBase
{
    private static BridgeStartupAssetSystem? _active;
    private bool _startupPending;
    private static bool _modLoaded;
    private bool _manualRequested;
    private BridgeSelfCheckReport? _pendingNotice;
    private readonly HashSet<string> _copiedOwners = new(StringComparer.Ordinal);

    internal static bool IsStartupInspection { get; private set; }
    internal static bool HasChangedOwnerFiles(string owner)
        => BridgeFileAccess.BlockedOwner(owner) || BridgeStartupRecovery.Retired.Contains(owner)
            || (_active?._copiedOwners.Contains(owner) ?? false);

    protected override void OnCreate()
    {
        try
        {
        base.OnCreate();
        Enabled = false;

        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection OnCreate: " + exception); }
    }

    internal static bool CanCheck
    {
        get
        {
            try { return  _modLoaded && GameManager.instance != null
        && GameManager.instance.gameMode == GameMode.MainMenu
        && GameManager.instance.state == GameManager.State.WorldReady
        && !GameManager.instance.isGameLoading && !IsStartupInspection && BridgeAssetLoading.Ready; }
            catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection readiness: " + exception); return false; }
        }
    }

    internal void ScheduleInspectionAfterLoad()
    {
        try
        {
        if (!BridgeInspectionPermissions.Ready) return;
        BridgeAssetLoading.Start(() => { _startupPending = true; Enabled = true; });
        _modLoaded = true;
        _active = this;
        _startupPending = true;
        Enabled = true;
        BridgeInspectionLog.Info("Bridge self-check waiting for mod initialization + native prefab loading + PDX asset batches.");

        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection ScheduleInspectionAfterLoad: " + exception); }
    }

    internal static void StopInspection()
    {
        try
        {
        if (_active != null)
        {
            _active.Enabled = false;
            _active._startupPending = false;
        }
        BridgeAssetLoading.Stop();
        _active = null;
        _modLoaded = false;

        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection StopInspection: " + exception); }
    }

    internal void RequestManualCheck()
    {
        try
        {
        if (!CanCheck) return;
        _manualRequested = true;
        Enabled = true;

        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection RequestManualCheck: " + exception); }
    }

    protected override void OnGamePreload(Purpose purpose, GameMode mode)
    {
        try
        {
        base.OnGamePreload(purpose, mode);
        _manualRequested = false;
        Enabled = false;

        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection OnGamePreload: " + exception); }
    }

    protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
    {
        try
        {
        base.OnGameLoadingComplete(purpose, mode);
        // Native loading may finish after Mod.OnLoad. Register current mod-owned variants here,
        // before GameManager transitions to WorldReady and starts MeshSystem updates.
        if (_modLoaded && !BridgeCustomShaderRestoration.TryRestore(out _, out var materialError))
            BridgeInspectionLog.Error("Generated material program loading: " + materialError);
        // GameManager sets WorldReady only AFTER returning from this event.
        // Wake the next UI update; never move files inside the loading callback.
        Enabled = _modLoaded && mode == GameMode.MainMenu;

        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection OnGameLoadingComplete: " + exception); }
    }

    protected override void OnUpdate()
    {
        try
        {
        if (!CanCheck) return;
        BridgeCatalogCapture.TryWrite(World.GetOrCreateSystemManaged<PrefabSystem>(), refresh: true);
        if (_startupPending || _manualRequested)
        {
            var manual = _manualRequested;
            _manualRequested = false;
            _startupPending = false;
            RunInspection(manual);
        }
        if (_pendingNotice == null) { Enabled = _startupPending; return; }
        if (GameManager.instance.userInterface?.appBindings == null)
        {
            Enabled = true;
            return;
        }
        var key = _pendingNotice;
        try
        {
            if (Mod.ShowRecoveryMessage(key.Message(), key.RequiresRestart))
            { _pendingNotice = null; Enabled = _startupPending; }
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            BridgeInspectionLog.Error("Inspection result formatting: " + exception);
        }

        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException) { BridgeInspectionLog.Error("Inspection OnUpdate: " + exception); }
    }

    private void RunInspection(bool manual)
    {
        if (BridgeRenderDiagnosticSession.ReadOnlyAssets)
        {
            BridgeInspectionLog.Info("Bridge self-check migration/recovery deferred for explicit read-only render diagnostics.");
            return;
        }
        var timer = System.Diagnostics.Stopwatch.StartNew();
        IsStartupInspection = true;
        var report = new BridgeSelfCheckReport();
        var permissionFailed = false;
        _pendingNotice = null;
        BridgeInspectionLog.Info($"Bridge self-check started: {(manual ? "manual" : "mod initialized + all native asset batches complete")}");
        try
        {
            // Configuration migration is part of self-check; normal readers accept JSON only.
            // No bridge files change here. Generation reloads settings on the next world load.
            if (!BridgeExportSettingsMigration.Run(out _, out var settingsError))
                BridgeInspectionLog.Warn(settingsError);
            // Do this before tombstone handling, owner enumeration or any asset
            // edits. A failed detach excludes only that UUID for this session.
            var detached = BridgeOwnerMappings.Run(UnityEngine.Application.persistentDataPath,
                BridgeZipExport.Invalidate, BridgeInspectionLog.Error);
            BridgeDeferredRemoval.MappingsReady();
            BridgeInspectionRecoveryCopies.Run();
            BridgeDeferredRemoval.DiscoverIncompleteCreations();
            BridgeInspectionLog.Run("pending player deletion", BridgeDeferredRemoval.Resume);
            var failures = new Dictionary<string, string>(StringComparer.Ordinal);
            var system = World.GetOrCreateSystemManaged<PrefabSystem>();
            var assets = BridgeInspectionAssets.Read(owner => !BridgeFileAccess.BlockedOwner(owner)
                && !_copiedOwners.Contains(owner)
                && !BridgeAssetCatalog.CreatingOrRetiring(owner)).ToArray();
            if (assets.Length == 0) return;
            var owners = new HashSet<string>(assets.Select(a => a.Owner), StringComparer.Ordinal);
            foreach (var owner in detached.Where(owners.Contains))
            {
                report.Changed();
                report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
            }
            var scope = new BridgeInspectionScope(UnityEngine.Application.persistentDataPath, owners);
            if (!scope.Complete) return; // Unavailable shared discovery is never an owner failure.
            foreach (var owner in scope.UnreadableOwners)
            {
                report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                owners.Remove(owner);
            }
            if (owners.Count == 0) return;
            var byOwner = assets.Where(a => owners.Contains(a.Owner))
                .GroupBy(a => a.Owner).ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
            // A lock on any identical-CID pack snapshot affects the whole dependency traversal.
            // Prepare it once, before any owner is selected for migration or retirement.
            var pack = GameManager.instance.localizationManager == null
                ? null : BridgeAssetPack.Ensure(system, owners.SelectMany(scope.Paths));
            if (pack == null)
            {
                BridgeInspectionLog.Error("Shared bridge pack or localization unavailable. Existing bridges retained for retry.");
                return;
            }
            var dependencies = new Dictionary<string, BridgeCreationDependencies>(StringComparer.Ordinal);
            var deferredOwners = new HashSet<string>(StringComparer.Ordinal);
            var migrationCandidates = new HashSet<string>(StringComparer.Ordinal);
            void Preserve(string owner, string reason)
            {
                // A blocked repair must never fall through to the retirement loop.
                deferredOwners.Add(owner);
                if (migrationCandidates.Contains(owner)) _copiedOwners.Add(owner);
                report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                BridgeInspectionLog.Error($"Bridge retained for retry UUID={owner}: {reason}");
            }
            foreach (var owner in owners)
            {
                foreach (var asset in byOwner[owner]) { scope.Paths(owner).Add(asset.Path); scope.Paths(owner).Add(asset.Path + ".cid"); }
                try
                {
                    if (BridgeLegacyShaderOwners.Identify(owner, scope.Paths(owner), out var obsoleteProgram))
                    {
                        failures[owner] = "Obsolete owner-persisted custom material program cannot be migrated: " + obsoleteProgram;
                        report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                        continue;
                    }
                    dependencies.Add(owner, scope.Dependencies(owner, byOwner[owner]));
                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                { Preserve(owner, "Dependency inputs unavailable: " + exception); }
            }
            if (!scope.PrepareCaches(out var cachePreparationError))
            {
                BridgeInspectionLog.Warn("Bridge self-check cache inputs partially unavailable; dependent reads skipped: " + cachePreparationError);
            }
            var discoveryMs = timer.ElapsedMilliseconds;
            var stageStart = timer.ElapsedMilliseconds;
            var recoveredDiskOwners = new HashSet<string>(StringComparer.Ordinal);
            var awaitingReload = new HashSet<string>(StringComparer.Ordinal);
            var migrationErrors = 0;
            // Missing material snapshots can be hidden by a currently installed source mod.
            // Traverse every owner's disk graph, even when its live references are healthy.
            foreach (var owner in owners)
            {
                try
                {
                if (failures.ContainsKey(owner) || deferredOwners.Contains(owner)) continue;
                if (!BridgeDependencyPersistence.Save(owner, byOwner[owner].Select(a => a.Cid), dependencies[owner],
                    out _, out var migrationError, out var writtenFiles))
                {
                    migrationErrors++;
                    if (writtenFiles != 0) { report.Changed(); _copiedOwners.Add(owner); }
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    if (dependencies[owner].Unconfirmed)
                    {
                        Preserve(owner, "Dependency migration unconfirmed: " + migrationError);
                        continue;
                    }
                    failures[owner] = "Dependency migration failed: " + migrationError;
                    BridgeInspectionLog.Error($"Bridge dependency migration failed UUID={owner}; scheduling removal: {migrationError}");
                }
                else if (writtenFiles != 0)
                {
                    report.Changed();
                    recoveredDiskOwners.Add(owner);
                    // Files alone are not an unusable live graph. Require restart only for observed load/registration failure.
                    migrationCandidates.Add(owner);
                    // Registration of a root does not imply that all children were
                    // resolved when it was deserialized. Disk repair cannot fix the
                    // existing instance. Inspect only networks of this repaired owner.
                    var fields = new BridgeNetworkFields();
                    foreach (var asset in byOwner[owner])
                    {
                        if (asset.Prefab is not NetGeometryPrefab net
                            || BridgeInspectionPaths.IsDependencyPath(asset.Path, owner)) continue;
                        if (system.TryGetEntity(net, out _))
                        {
                            try { fields.RequirePrefab(net); continue; }
                            catch (BridgeNetworkFields.MissingRequiredException missing)
                            {
                                BridgeInspectionLog.Warn($"Bridge requires reload after dependency repair UUID={owner}: {missing.Message}");
                            }
                        }
                        awaitingReload.Add(owner);
                        report.RequireRestart();
                        break;
                    }
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Info($"Bridge dependency snapshots supplemented UUID={owner}; writtenFiles={writtenFiles}; external material dependencies included; live references unchanged.");
                }

                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    Preserve(owner, "Owner repair could not complete: " + exception);
                }
            }
            foreach (var pair in dependencies) scope.Paths(pair.Key).UnionWith(pair.Value.Files);
            var dependencyMs = timer.ElapsedMilliseconds - stageStart;
            stageStart = timer.ElapsedMilliseconds;
            foreach (var owner in owners)
            {
                if (failures.ContainsKey(owner) || deferredOwners.Contains(owner)) continue;
                try
                {
                    // A missing cached instance may only reflect a rejected or delayed native read.
                    // The serialized graph above still gets a chance to report actual missing inputs.
                    var unresolved = byOwner[owner].FirstOrDefault(a => a.Prefab == null);
                    if (unresolved != null)
                    {
                        Preserve(owner, "Cached prefab unavailable: " + unresolved.Path + " " + unresolved.InstanceError);
                        continue;
                    }
                    if (recoveredDiskOwners.Contains(owner)) continue;
                    var rejected = byOwner[owner].FirstOrDefault(a =>
                        !BridgeInspectionPaths.IsDependencyPath(a.Path, owner)
                        && a.Prefab is NetGeometryPrefab network && !system.TryGetEntity(network, out _));
                    if (rejected == null) continue;
                    report.RequireRestart();
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    failures[owner] = "Loaded bridge network failed registration: " + rejected.Path;
                    BridgeInspectionLog.Warn($"Bridge self-check invalid UUID={owner}: {failures[owner]}");
                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                { Preserve(owner, "Owner registration inspection unavailable: " + exception); }
            }
            var validationMs = timer.ElapsedMilliseconds - stageStart;
            stageStart = timer.ElapsedMilliseconds;
            var backup = Path.Combine(BridgeRecoveryLocation.Path,
                DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff", System.Globalization.CultureInfo.InvariantCulture));
            foreach (var pair in dependencies) scope.Paths(pair.Key).UnionWith(pair.Value.Files);
            var pendingCreations = new Dictionary<string, string>(StringComparer.Ordinal);
            // Recovered disk references are still null in memory until restart; never serialize them back.
            foreach (var owner in owners.Where(o => !failures.ContainsKey(o) && !deferredOwners.Contains(o) && !_copiedOwners.Contains(o)))
            {
                try
                {
                try
                {
                var colorRoot = byOwner[owner].Select(a => a.Prefab).OfType<NetGeometryPrefab>().FirstOrDefault(p => p.name == owner);
                if (!recoveredDiskOwners.Contains(owner) && colorRoot != null &&
                    BridgeAppearanceProfile.Read(colorRoot, BridgeAppearanceProfile.Style(colorRoot)) is { } colorProfile &&
                    BridgeAssetAppearance.Save(colorRoot, colorProfile, BridgeAssetPalette.Read(colorRoot, colorProfile.Principal), backup, false))
                {
                    _copiedOwners.Add(owner); report.Changed(); migrationCandidates.Add(owner);
                    BridgeInspectionLog.Info($"Asset palette migrated UUID={owner}; native render colors and Surface constants persisted.");
                    continue;
                }
                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    migrationErrors++;
                    Preserve(owner, "Asset palette migration rolled back: " + exception);
                    continue;
                }
                var readFailures = BridgeFileAccess.ReadFailures;
                if (!BridgePortableMigration.Run(owner, system, pack, backup, out var converted, out var conversionError,
                    out var followUp, byOwner[owner], dependencies[owner], scope.Paths(owner), recoveredDiskOwners.Contains(owner)))
                {
                    migrationErrors++;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    if (followUp is BridgePortableMigration.FollowUp.RetryAfterReload or BridgePortableMigration.FollowUp.Retry
                        || dependencies[owner].Unconfirmed || BridgeFileAccess.ReadFailures != readFailures)
                    {
                        if (followUp == BridgePortableMigration.FollowUp.RetryAfterReload) _copiedOwners.Add(owner);
                        Preserve(owner, "Independent migration incomplete: " + conversionError);
                        continue;
                    }
                    failures[owner] = "Independent migration failed: " + conversionError;
                    BridgeInspectionLog.Error($"Independent bridge migration failed UUID={owner}; scheduling removal after rollback: {conversionError}");
                    continue;
                }
                if (followUp == BridgePortableMigration.FollowUp.CommitPending)
                {
                    if (awaitingReload.Contains(owner))
                    {
                        // Repaired disk dependencies become live only on a subsequent native load.
                        _copiedOwners.Add(owner);
                        deferredOwners.Add(owner);
                        BridgeInspectionLog.Warn($"Pending creation awaiting native reload after dependency recovery UUID={owner}");
                        continue;
                    }
                    pendingCreations[owner] = byOwner[owner].First(a => a.Prefab is NetGeometryPrefab root && root.name == owner
                        && !BridgeInspectionPaths.IsDependencyPath(a.Path, owner)).Cid;
                }
                if (converted)
                {
                    _copiedOwners.Add(owner);
                    report.Changed();
                    migrationCandidates.Add(owner);
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Info($"Independent bridge migration completed UUID={owner}; native unlocks and presentation persisted; original native fees retained.");
                }

                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    Preserve(owner, "Owner repair could not complete: " + exception);
                }
            }
            var portableMs = timer.ElapsedMilliseconds - stageStart;
            long namesMs = 0, layoutMs = 0;
            // Conversion writes the current disk graph. Normalize that graph in this SAME pass,
            // including previously converted assets, before any next-session validation.
            foreach (var owner in owners.Where(o => !failures.ContainsKey(o) && !deferredOwners.Contains(o)).ToArray())
            {
                try
                {
                var selected = new[] { owner };
                scope.Paths(owner).UnionWith(dependencies[owner].Files);
                if (!BridgeReceiverMigration.Run(owner, scope.Paths(owner), backup, out var receiversChanged, out var receiverError))
                {
                    migrationErrors++;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    if (migrationCandidates.Contains(owner)) _copiedOwners.Add(owner);
                    BridgeInspectionLog.Error(receiverError);
                    // This material correction has rolled back its own writes.
                    // Retain the bridge for retry; it is not an owner retirement reason.
                    continue;
                }
                if (receiversChanged)
                {
                    report.Changed(); _copiedOwners.Add(owner); migrationCandidates.Add(owner);
                    BridgeInspectionLog.Info($"Movable receiver materials migrated UUID={owner}; identity and unrelated appearance preserved.");
                }
                stageStart = timer.ElapsedMilliseconds;
                var unconfirmed = false;
                if (!BridgeLegacyNames.Run(UnityEngine.Application.persistentDataPath,
                    selected, backup, out var renamed, out var renameError, BridgePrefabPersistence.RelativePathFor,
                    byOwner[owner].Where(a => (a.Prefab?.name == owner || (a.Prefab == null && Path.GetFileName(a.Path) == "Bridge.Prefab")) && !BridgeInspectionPaths.IsDependencyPath(a.Path, owner)).Select(a => a.Path),
                    cid => scope.Find(cid, owner), scope.Paths(owner), () => unconfirmed = true))
                {
                    migrationErrors++;
                    namesMs += timer.ElapsedMilliseconds - stageStart;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    if (unconfirmed)
                    {
                        Preserve(owner, "Legacy component migration blocked: " + renameError);
                        continue;
                    }
                    failures[owner] = "Legacy component migration failed: " + renameError;
                    BridgeInspectionLog.Error($"Legacy bridge component migration failed UUID={owner}; scheduling removal: {renameError}");
                    continue;
                }
                namesMs += timer.ElapsedMilliseconds - stageStart;
                stageStart = timer.ElapsedMilliseconds;
                if (renamed.Count != 0) report.Changed();
                _copiedOwners.UnionWith(renamed);
                migrationCandidates.UnionWith(renamed);
                if (!BridgeAssetLayout.Run(UnityEngine.Application.persistentDataPath, selected, backup,
                    BridgePrefabPersistence.RelativePathFor, out var relocated, out var layoutError, scope.Paths(owner),
                    dependencies[owner].Relocate, () => unconfirmed = true, dependencies[owner].MatchesObservedIdentity))
                {
                    migrationErrors++;
                    layoutMs += timer.ElapsedMilliseconds - stageStart;
                    if (unconfirmed)
                    {
                        if (relocated.Count != 0) { report.Changed(); _copiedOwners.Add(owner); }
                        Preserve(owner, "Bridge file layout migration failed: " + layoutError);
                        continue;
                    }
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    failures[owner] = "Owner layout conflict: " + layoutError;
                    BridgeInspectionLog.Error($"Confirmed file layout conflict UUID={owner}; scheduling recovery: {layoutError}");
                    continue;
                }
                if (relocated.Count != 0) report.Changed();
                _copiedOwners.UnionWith(relocated);
                migrationCandidates.UnionWith(relocated);
                if (!BridgeCreationDependencies.RemoveObsoleteRelations(owner, backup, out var relationsRemoved, out var relationError))
                {
                    migrationErrors++;
                    Preserve(owner, "Obsolete cache metadata cleanup failed: " + relationError);
                    continue;
                }
                if (relationsRemoved) { migrationCandidates.Add(owner); report.Changed(); }
                layoutMs += timer.ElapsedMilliseconds - stageStart;
                if (pendingCreations.TryGetValue(owner, out var pendingCid))
                {
                    try
                    {
                        if (BridgeInspectionMetadata.CommitPending(UnityEngine.Application.persistentDataPath, owner, pendingCid, backup))
                        {
                            report.Changed();
                            migrationCandidates.Add(owner);
                        }
                    }
                    catch (Exception exception) when (exception is not UnauthorizedAccessException)
                    {
                        migrationErrors++;
                        report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                        if (migrationCandidates.Contains(owner)) _copiedOwners.Add(owner);
                        BridgeInspectionLog.Error($"Pending creation retained for retry UUID={owner}: {exception}");
                        continue;
                    }
                }
                if (migrationCandidates.Contains(owner))
                {
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Migrated);
                    _copiedOwners.Add(owner);
                }
                else if (detached.Contains(owner))
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Migrated);
                else report.Healthy(owner);

                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    Preserve(owner, "Owner repair could not complete: " + exception);
                }
            }
            stageStart = timer.ElapsedMilliseconds;
            var removed = 0;
            var removalErrors = 0;
            // One failed filesystem operation must not prevent retiring other damaged bridges.
            foreach (var failure in failures)
            {
                try
                {
                    if (migrationCandidates.Contains(failure.Key)) _copiedOwners.Add(failure.Key);
                    var verdict = new Dictionary<string, string>(StringComparer.Ordinal) { [failure.Key] = failure.Value };
                    var audit = BridgeDiskAudit.ForMemoryFailures(UnityEngine.Application.persistentDataPath, verdict, scope.Paths(failure.Key));
                    if (!audit.Complete)
                    {
                        removalErrors++;
                        BridgeInspectionLog.Error($"Bridge removal failed UUID={failure.Key}: {audit.Error}");
                        continue;
                    }
                    BridgeInspectionLog.Warn($"Bridge self-check retiring '{failure.Key}': {failure.Value}");
                    // Retirement may move/delete some files before reporting failure. Cached assets
                    // for this owner are unsafe to read again until restart, even when it is not retired.
                    _copiedOwners.Add(failure.Key);
                    var retired = audit.RetireFiles(new HashSet<string>(verdict.Keys, StringComparer.Ordinal), backup, out var error);
                    if (audit.Changed) report.Changed();
                    if (!retired)
                    {
                        removalErrors++;
                        BridgeInspectionLog.Error($"Bridge removal failed UUID={failure.Key}: {error}");
                        continue;
                    }
                    BridgeStartupRecovery.Retired.Add(failure.Key);
                    report.Set(failure.Key, error.Length == 0
                        ? BridgeSelfCheckReport.Outcome.RemovedBackedUp : BridgeSelfCheckReport.Outcome.RemovedWithoutBackup);
                    removed++;
                    BridgeInspectionLog.Info($"Bridge retired UUID={failure.Key}; backup={backup}; backupComplete={error.Length == 0}");
                    if (error.Length != 0) BridgeInspectionLog.Warn(error);
                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    removalErrors++;
                    BridgeInspectionLog.Error($"Bridge removal failed UUID={failure.Key}: {exception}");
                }
            }
            var retirementMs = timer.ElapsedMilliseconds - stageStart;
            var elapsedMs = timer.ElapsedMilliseconds;
            var otherMs = elapsedMs - discoveryMs - dependencyMs - validationMs - portableMs - namesMs - layoutMs - retirementMs;
            BridgeInspectionLog.Info($"Bridge self-check result: elapsedMs={elapsedMs}, validationMs={validationMs}, retirementMs={retirementMs}, discoveryMs={discoveryMs}, dependencyMs={dependencyMs}, portableMs={portableMs}, namesMs={namesMs}, layoutMs={layoutMs}, otherMs={otherMs}, owners={owners.Count}, cacheTraversals={scope.CacheTraversals}, cacheHeaders={scope.CacheHeaders}, removed={removed}, migrated={report.Count(BridgeSelfCheckReport.Outcome.Migrated)}, protectedChangedOwners={_copiedOwners.Count}, removalErrors={removalErrors}, migrationErrors={migrationErrors}; cached assets include registration failures; live-reference mutation disabled.");
        }
        catch (UnauthorizedAccessException)
        {
            permissionFailed = true;
            throw;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            BridgeInspectionLog.Error("Bridge inspection unavailable scope; retaining completed outcomes: " + exception);
        }
        finally
        {
            // Keep completed owner outcomes; unresolved known owners remain unfinished.

            if (!permissionFailed && report.HasNotice)
            {
                _pendingNotice = report;
            }
            // Finalize the normal outcome summary; never propagate to the game loop.
            IsStartupInspection = false;
            Enabled = _pendingNotice != null || _startupPending;
            BridgeInspectionLog.Info($"Bridge self-check finished: results={report.Total}, restartRequired={report.RequiresRestart}");
        }
    }
}

