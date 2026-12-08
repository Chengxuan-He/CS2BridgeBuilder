using BridgeBuilder.Runtime;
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
        => BridgeStartupRecovery.Retired.Contains(owner) || (_active?._copiedOwners.Contains(owner) ?? false);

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
            BridgeInspectionRecoveryCopies.Run();
            BridgeDeferredRemoval.DiscoverIncompleteCreations();
            BridgeInspectionLog.Run("pending player deletion", BridgeDeferredRemoval.Resume);
            var failures = new Dictionary<string, string>(StringComparer.Ordinal);
            var system = World.GetOrCreateSystemManaged<PrefabSystem>();
            var assets = BridgeInspectionAssets.Read(owner => !_copiedOwners.Contains(owner) && !BridgeStartupRecovery.Retired.Contains(owner) && !BridgeDeferredRemoval.Excluded(owner)).ToArray();
            if (assets.Length != 0 && BridgeAssetPack.Ensure(system) == null)
                BridgeInspectionLog.Error("Bridge pack icon could not be updated; existing bridge assets retained.");
            var owners = new HashSet<string>(assets.Select(a => a.Owner), StringComparer.Ordinal);
            var byOwner = assets.GroupBy(a => a.Owner).ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
            // Availability is not an exemption: inspect the owner's persisted dependency graph.
            var scope = new BridgeInspectionScope(UnityEngine.Application.persistentDataPath, owners);
            foreach (var owner in scope.UnreadableOwners)
                failures[owner] = "Owner files could not be read to establish current format";
            var dependencies = new Dictionary<string, BridgeCreationDependencies>(StringComparer.Ordinal);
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
                catch (Exception exception) when (exception is not UnauthorizedAccessException) { failures[owner] = "Owner dependency inputs could not be recovered: " + exception; BridgeInspectionLog.Warn(failures[owner]); }
            }
            if(owners.Count!=0 && !scope.PrepareCaches(out var cachePreparationError))
            {
                BridgeInspectionLog.Warn("Bridge self-check cache inputs partially unavailable; dependent reads skipped: " + cachePreparationError);
            }
            var discoveryMs = timer.ElapsedMilliseconds;
            var stageStart = timer.ElapsedMilliseconds;
            var migrationCandidates = new HashSet<string>(StringComparer.Ordinal);
            var recoveredDiskOwners = new HashSet<string>(StringComparer.Ordinal);
            var migrationErrors = 0;
            // Missing material snapshots can be hidden by a currently installed source mod.
            // Traverse every owner's disk graph, even when its live references are healthy.
            foreach (var owner in owners)
            {
                try
                {
                if (failures.ContainsKey(owner)) continue;
                if (!BridgeDependencyPersistence.Save(owner, byOwner[owner].Select(a => a.Cid), dependencies[owner],
                    out _, out var migrationError, out var writtenFiles))
                {
                    migrationErrors++;
                    if (writtenFiles != 0) { report.Changed(); _copiedOwners.Add(owner); }
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    failures[owner] = "Dependency migration failed: " + migrationError;
                    BridgeInspectionLog.Error($"Bridge dependency migration failed UUID={owner}; scheduling removal: {migrationError}");
                }
                else if (writtenFiles != 0)
                {
                    report.Changed();
                    recoveredDiskOwners.Add(owner);
                    // Files alone are not an unusable live graph. Require restart only for observed load/registration failure.
                    if (byOwner[owner].Any(a => a.Prefab == null || (a.Prefab is NetGeometryPrefab net && !system.TryGetEntity(net, out _))))
                        report.RequireRestart();
                    migrationCandidates.Add(owner);
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Info($"Bridge dependency snapshots supplemented UUID={owner}; writtenFiles={writtenFiles}; external material dependencies included; live references unchanged.");
                }

                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    failures[owner] = "Owner repair could not complete: " + exception;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Error(failures[owner]);
                }
            }
            foreach (var pair in dependencies) scope.Paths(pair.Key).UnionWith(pair.Value.Files);
            var dependencyMs = timer.ElapsedMilliseconds - stageStart;
            stageStart = timer.ElapsedMilliseconds;
            foreach (var asset in assets)
            {
                try
                {
                if (failures.ContainsKey(asset.Owner) || recoveredDiskOwners.Contains(asset.Owner)) continue;
                var prefab = asset.Prefab;
                string reason;
                if (prefab == null)
                {
                    report.Set(asset.Owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    report.RequireRestart();
                    failures[asset.Owner] = "Prefab did not load: " + asset.Path;
                    continue;
                }
                // Non-network dependency registration is not a damage verdict; dependency IO above is authoritative.
                if (prefab is not NetGeometryPrefab || system.TryGetEntity(prefab, out _)) continue;
                report.RequireRestart();
                reason = "Loaded available prefab failed registration";
                BridgeInspectionLog.Warn($"Bridge self-check invalid UUID={asset.Owner}, prefab={prefab.name}: {reason}");
                report.Set(asset.Owner, BridgeSelfCheckReport.Outcome.Unfinished);
                failures[asset.Owner] = reason;

                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    failures[asset.Owner] = "Owner inspection could not complete: " + exception;
                    report.Set(asset.Owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Error(failures[asset.Owner]);
                }
            }
            var validationMs = timer.ElapsedMilliseconds - stageStart;
            stageStart = timer.ElapsedMilliseconds;
            var backup = Path.Combine(BridgeRecoveryLocation.Path,
                DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff", System.Globalization.CultureInfo.InvariantCulture));
            foreach (var pair in dependencies) scope.Paths(pair.Key).UnionWith(pair.Value.Files);
            var appearanceFailures = new HashSet<string>(StringComparer.Ordinal);
            // Recovered disk references are still null in memory until restart; never serialize them back.
            foreach (var owner in owners.Where(o => !failures.ContainsKey(o) && !_copiedOwners.Contains(o)))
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
                    migrationErrors++; appearanceFailures.Add(owner);
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Error($"Asset palette migration rolled back UUID={owner}; preserving owner for retry: {exception}");
                    continue;
                }
                if (!BridgePortableMigration.Run(owner, system, backup, out var converted, out var conversionError, byOwner[owner], dependencies[owner], scope.Paths(owner), recoveredDiskOwners.Contains(owner)))
                {
                    migrationErrors++;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    failures[owner] = "Independent migration failed: " + conversionError;
                    BridgeInspectionLog.Error($"Independent bridge migration failed UUID={owner}; scheduling removal after rollback: {conversionError}");
                }
                else if (converted)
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
                    failures[owner] = "Owner repair could not complete: " + exception;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Error(failures[owner]);
                }
            }
            var portableMs = timer.ElapsedMilliseconds - stageStart;
            long namesMs = 0, layoutMs = 0;
            // Conversion writes the current disk graph. Normalize that graph in this SAME pass,
            // including previously converted assets, before any next-session validation.
            foreach (var owner in owners.Where(o => !failures.ContainsKey(o) && !appearanceFailures.Contains(o)).ToArray())
            {
                try
                {
                var selected = new[] { owner };
                scope.Paths(owner).UnionWith(dependencies[owner].Files);
                if (!BridgeReceiverMigration.Run(owner, scope.Paths(owner), backup, out var receiversChanged, out var receiverError))
                {
                    migrationErrors++;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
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
                if (!BridgeLegacyNames.Run(UnityEngine.Application.persistentDataPath,
                    selected, backup, out var renamed, out var renameError, BridgePrefabPersistence.RelativePathFor,
                    byOwner[owner].Where(a => (a.Prefab?.name == owner || (a.Prefab == null && Path.GetFileName(a.Path) == "Bridge.Prefab")) && !BridgeInspectionPaths.IsDependencyPath(a.Path, owner)).Select(a => a.Path),
                    cid => scope.Find(cid, owner), scope.Paths(owner)))
                {
                    migrationErrors++;
                    namesMs += timer.ElapsedMilliseconds - stageStart;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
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
                    BridgePrefabPersistence.RelativePathFor, out var relocated, out var layoutError, scope.Paths(owner), dependencies[owner].Relocate))
                {
                    migrationErrors++;
                    layoutMs += timer.ElapsedMilliseconds - stageStart;
                    // Earlier writes do not make an incomplete layout a completed migration.
                    _copiedOwners.Add(owner);
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    failures[owner] = "Owner layout migration failed: " + layoutError;
                    BridgeInspectionLog.Error($"Bridge file layout migration failed UUID={owner}; preserving assets for retry after restart: {layoutError}");
                    continue;
                }
                if(!BridgeCreationDependencies.RemoveObsoleteRelations(owner,backup,out var relationsRemoved,out var relationError))
                {
                    report.Set(owner,BridgeSelfCheckReport.Outcome.Unfinished);migrationErrors++;_copiedOwners.Add(owner);
                    failures[owner] = "Owner obsolete metadata migration failed: " + relationError;
                    BridgeInspectionLog.Error($"Bridge obsolete cache metadata cleanup failed UUID={owner}: {relationError}");
                    continue;
                }
                if(relationsRemoved)migrationCandidates.Add(owner);
                layoutMs += timer.ElapsedMilliseconds - stageStart;
                if (relocated.Count != 0 || relationsRemoved) report.Changed();
                _copiedOwners.UnionWith(relocated);
                migrationCandidates.UnionWith(relocated);
                if (migrationCandidates.Contains(owner))
                {
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Migrated);
                    _copiedOwners.Add(owner);
                }
                else report.Healthy(owner);

                }
                catch (Exception exception) when (exception is not UnauthorizedAccessException)
                {
                    failures[owner] = "Owner repair could not complete: " + exception;
                    report.Set(owner, BridgeSelfCheckReport.Outcome.Unfinished);
                    BridgeInspectionLog.Error(failures[owner]);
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

