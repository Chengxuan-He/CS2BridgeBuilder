# Deletion Contract

Required companion: [Deletion Spec](../specs/deletion-spec.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="deletion-bridge-deletion"></a>

## Bridge deletion

**First rule: record deletion durably, make the bridge unavailable in the game, and clean its files synchronously inside a verified safe normal-shutdown callback.** Confirmed deletion has two distinct completion states: logical deletion and physical cleanup. For this explicit player-deletion lifecycle, bridge asset files must not be deleted during normal gameplay, loading or startup self-check. The only permitted physical cleanup is during normal shutdown, after native consumers have demonstrably stopped and released file access, while the callback code can still execute. Completing logical deletion never means that files have already been removed.

A preflight refusal before the first map or catalogue mutation cancels only an unchanged
record created by that request, following the [cancellation rules](../specs/deletion-spec.md#deletion-confirmation-and-durable-intent).
Earlier durable intent and any operation that started mutation remain pending on failure.

Bind each cancellation receipt to the request that obtained it. A bulk confirmation may
temporarily take over a queued single deletion. If admission or preflight fails before
mutation, restore the earlier request only after verifying its original record and current
owner. Cancel only receipts from the failed batch. An owner that never entered that batch
keeps its existing state. If a single request left the queue during the batch, resume it
once after the whole barrier closes. A world transition revokes map permission and drops
any displaced map request while preserving durable intent.

Tie a directory confirmation to the [owner, marker and root evidence](../specs/deletion-spec.md#deletion-confirmation-and-durable-intent).
An outside record without the owner marker cannot authorize removing any surviving
Prefab or Prefab CID, including a CID left behind after its Prefab disappeared.
A restored owner, a changed root or CID, or a legacy marker without evidence for a surviving
root file requires new explicit confirmation. A matching timestamp alone cannot establish
continuity. Keep these targets hidden and pending. Automatic discovery, silent resumption
and shutdown cannot create or refresh consent. A new explicit confirmation covering that
UUID, including the settings remove-all action, may renew a verified zero-byte marker
after ownership checks. On a refused preflight, restore the previous timestamp and identity
record only while the receipt still matches. Leave malformed or substituted records untouched.
For future-dated files keep the confirmation time current and require an exact match with
session-local evidence. Require fresh confirmation in a later session while the conflict
persists. A prior logical completion cannot authorize cleanup during an incomplete request.

This contract covers confirmed single and bulk player deletion, pending deletion
at startup and normal-shutdown cleanup. The [self-check contract](reading-map.md#bridge-self-check-contract)
governs backup and removal of confirmed unrepairable owners and obsolete owner
programs. That separate recovery process cannot bypass shutdown-only cleanup for
player deletion or tombstoned owners.

<a id="deletion-map-removal-and-native-visibility"></a>

## Map removal and native visibility

In a city or editor, remove the confirmed owner's placed bridge instances and their owned
piers in that world. Collect real edges, nodes, auxiliary decks and owned structures before
changing ECS buffers. Follow the [structure ownership rules](../specs/deletion-spec.md#owned-structures-and-shared-nodes).
Exclude previews, prefab entities and cached compositions from placed-instance selection.
Preserve ordinary roads, shared junctions and unrelated supports. In the main menu there
are no placed instances to remove.

When a shared node still references a retiring bridge, the map-removal plan owns its
handoff to a surviving network. Require real connected endpoints, initialized network
prefabs and a usable native node archetype before any map mutation. The receiving prefab
must match native node priority, with connected-edge order breaking ties. If the transfer
cannot be established, refuse the map operation before changing any target.

The surviving junction must retain its entity, connections, shared simulation state and
unrelated custom components. Its prefab reference and transport components must agree with
the receiving node archetype. In particular, a waterway taking over a road bridge junction
must retain its seaway edges and carry waterway data without stale road state. Native
systems retain responsibility for rebuilding lanes, lane-derived rail tags on roads,
traffic lights and utility connections. A geometry update alone cannot satisfy the handoff.

The settings remove-all action can record directory intent during a save or load. Management
selection requires a ready context at confirmation. If serialization has begun, report the
busy state and leave the selected owners unchanged. Distinguish this case from a stale target.
Execute map and native catalogue work at supported phases, including when simulation speed is zero.
Defer through save/load, transition, native job and renderer lifetime boundaries. Preserve
the target identity across transitions and resolve the current world before using any entity.

Durable intent concerns the asset. Permission to edit placed instances belongs to the
confirmation world only. Loading another save or resuming a marker must never initiate
automatic deletion of its networks. Block logical completion if placed references survive
there without new confirmation. Follow the [save isolation requirements](../specs/persistence-spec.md#missing-bridge-references-and-save-isolation)
when a save references an unavailable or restored bridge.

The game can enter `WorldReady` and finish asset-file batches before its first `PrefabUpdate`
passes. Wait for a valid menu, city or editor context, completed native prefab creation
and updates, and an empty replacement queue before changing the map or native UI groups.
Recheck these conditions for single deletion, the whole-batch map phase and startup
resumption. Durable confirmation and catalogue exclusion remain available during this wait.

**Keep loaded prefabs registered throughout deletion.** Never call `RemovePrefab`, invalidate
`PrefabData.m_Index`, delete a prefab entity or replace a registration to hide a bridge.
Do not synthesize missing registrations or suppress initialization failures. The native
registry must remain usable by tools, rendering, simulation and serialization, including
when multiple owners resolve an identical CID to the same object.

At a safe phase, [release target tool references and hide native UI entries](../specs/deletion-spec.md#tool-reference-release-and-native-visibility).
Apply this rule to single deletion, bulk deletion, failed creation and startup tombstones.
Keep intent and diagnostics pending if release or hiding cannot finish. Logical completion
requires verified removal of the confirmed map instances and their owned structures,
unavailable management and construction entries, and release of target selections.
The batch coordinator verifies observations for the entire target set, including owners
that finished early and children provisionally handed to surviving networks. A transfer
between two owners in that set cannot discharge either owner's obligation to remove the
private structure. Revoke cleanup eligibility for returning references or uncertain
ownership. A loaded registration is expected throughout this process.

The deletion workflow must not destroy, unload or dispose of resident prefabs, meshes,
geometry, materials, Surfaces, textures, VT allocations or asset readers. Keep native
registrations and file access available for their ordinary lifetime. A closed preview
may release its own temporary resources under the preview lifecycle. Native teardown
owns the release of resident resources. Never force garbage collection, use memory
pressure or wait a fixed time to establish quiescence.

See the [single-owner deletion workflow](../specs/deletion-spec.md#single-owner-deletion-workflow) for the corresponding sequence.

<a id="deletion-startup-and-interrupted-operations"></a>

## Startup and interrupted operations

Subscribe to native save notifications during initialization. Wait for the startup
[directory mapping result](../specs/self-check-spec.md#owner-directory-mappings)
before resuming any deletion. Keep an unresolved UUID excluded through the final
shutdown callback, even after mod disposal. For the remaining owners, silently recognize
either a per-owner `.bridgebuilderdeleted` marker or an external cleanup-ledger entry
before exposing bridge catalogues. An outside entry keeps a partially deleted directory
excluded even if its marker is gone. Resume catalogue exclusion, tool release and safe
native UI hiding. Keep any already loaded
prefabs registered. Never migrate a tombstoned bridge back into use, change a newly
loaded city's placed instances or delete its files at startup.

This handling produces no popup or restart request and contributes no counts or entries
to self-check results, progress or summaries. Keep the owner unavailable while logical
work remains pending. Diagnose failures without declaring success. The separate self-check
repair workflow retains its existing reporting requirements.

A crash, forced termination or power loss may skip the shutdown callback or interrupt its
work. Durable intent must survive. On the next run with Bridge Builder enabled, silently
exclude remaining marked or ledger-listed owners and resume necessary visibility and
tool cleanup. Retry physical cleanup at the next verified safe normal
shutdown. If the mod is disabled, unloaded before this boundary or uninstalled, cleanup is
not guaranteed. There is no external recovery process or automatic startup service.

<a id="deletion-normal-shutdown-physical-cleanup"></a>

## Normal-shutdown physical cleanup

**Single and bulk deletion use the same internal synchronous shutdown callback.** Its
input is confirmed, durably recorded work whose logical removal has completed. A single
request contributes one owner; a bulk request contributes its captured target set after
the whole-batch map-removal and catalogue barrier. Do not add unconfirmed owners or
owners created after the captured request.

The callback runs **before process termination**, after an evidenced native shutdown phase
has quiesced rendering, asset/VT streaming, serialization and other consumers of the target
files. An internal callback cannot execute after its own process has already exited.
`OnDispose`, `Application.quitting` and similarly named events are candidate observation
points only: their names do not prove that native readers, jobs, rendering or save operations
have completed. Mod disposal during a world transition or disabling a mod is not normal
application shutdown and must not trigger physical cleanup.

The implementation must establish and test the actual ordering before enabling deletion:

1. Normal application shutdown is committed; new generation, preview, placement, loading,
   registration and target-file reads can no longer start. Snapshot eligible durable work.
2. The confirmed map work, tool release and catalogue exclusion have completed for those
   owners. While the current city or editor world is still readable, make a final
   [read-only check of placed references](../specs/deletion-spec.md#normal-shutdown-cleanup-workflow).
   This check can only revoke cleanup eligibility. Do not force unfinished map work
   through a shutdown or save boundary.
3. Native rendering, jobs, asset/VT streaming and serialization consumers have completed
   their supported shutdown/release steps, and target file access has been released. Keep
   shared allocations valid until their native consumers are quiescent; never forcibly
   dispose an in-use shared resource just to make deletion proceed.
4. A synchronous callback still has valid access to the filesystem, durable records and
   diagnostics and is ordered after those releases. Do not enqueue asynchronous deletion
   work that may outlive the callback or mod lifetime. Do not block waiting for shutdown
   work that can only advance after this same callback returns.
5. Serialize reentrant/concurrent deletion and record updates. Ensure another game instance
   cannot concurrently load the target directories during removal. A local mutex or absence
   of an observed process alone does not establish cross-instance reader exclusion. If
   the engine lifecycle cannot provide the required exclusion, leave cleanup pending.

The supported native teardown rejects the initial Unity quit request, commits
`Quitting`, disposes mods and worlds, drains tasks, disposes the global asset database,
and finally marks the captured game manager `Terminated` before allowing Unity to quit.
Use a direct `Application.quitting` event subscription, independent of Harmony patches.
Other mods may call ownerless `UnpatchAll` during disposal; a late Harmony postfix is
not a reliable cleanup executor or the sole source of lifecycle evidence.

The event name alone is not sufficient. Retain the original manager, database and task
manager references. Require committed normal shutdown, the captured manager's terminal
state, no global database instance, an empty disposed original database, no live ECS
worlds, a successfully completed native queue and no registered tasks. Tasks captured
at mod disposal must also have completed successfully. Do not invoke a second native
drain, recreate a disposed global database through its getter, or wait inside the event.
Enumerate `World.All` through its native typed enumerator; its no-allocation collection rejects `IEnumerable`/LINQ enumeration. Verify this against the actual engine assembly, not a list-shaped test double. A failed or incomplete teardown retains intent. Unloading the mod without application
shutdown unsubscribes the event and never performs file cleanup.

Colossal logging is released before this final event, so record late callback admission,
pending conditions and per-owner results directly in
`Logs/BridgeBuilder.Deletion.Shutdown.log` under the game user-data root. Diagnostic
failure must not escape the callback or clear intent. Normal UI/localization behavior
is unchanged; this is a technical shutdown log, not a replayed success popup.

The game's native single-instance startup restriction must remain enabled. The installed
Windows player enables `single-instance` in `boot.config`; Unity's native restriction
rejects another concurrent instance of the same player before its loading begins. An
internal callback finishes before this player terminates. Validate the supported
configuration at initialization and again at cleanup, and reject an already observable
competing instance as an additional safeguard. Process enumeration alone is not the
exclusion mechanism. Unsupported/changed settings leave cleanup pending. Test global
Harmony unpatching between mod disposal and Unity's final event explicitly. Native
code/configuration evidence and isolated tests do not replace human normal-exit,
immediate-restart and cold-load acceptance.
If no safe ordered callback is available, or any required lifecycle condition cannot be
proved, delete nothing: retain markers/ledger entries and record a diagnostic while logging
is available. Do not substitute a fixed delay, garbage collection, memory pressure, a
successful file-open probe or a guessed event ordering as proof of quiescence. A shutdown
callback being invoked is not proof of physical completion.

No external executable, PowerShell process, shell, service, scheduled task, launcher or
helper handshake participates in this design. No post-process-exit execution is promised.
Directory relocation, quarantine and atomic renaming are not substitutes for removal.

Before each recursive deletion, durably commit the owner UUID to the cleanup ledger outside
**all** target directories, even when its marker already records confirmed intent. Abort that
owner's removal if the commit fails. The ledger protects against partial deletion removing
the marker before other files. Marker and ledger reads must establish current confirmed
intent, not reinterpret an ordinary directory as a deletion request.

Validate UUID syntax, canonical direct-child target paths and the outside-ledger location
when accepting the confirmed request. At shutdown establish the current path, identity,
marker and ledger status again. An earlier check cannot prevent filesystem substitution.
Match the exact immediate `ImportedData/b{UUID}` directory, where the whole name is
lowercase `b` followed by a hyphenated UUID. Delete only its verified ordinary tree.
Preserve all former targets detached by [self-check](../specs/self-check-spec.md#owner-directory-mappings).
Keep the location and timing rules for confirmation and shutdown. Never use dependency
graphs, duplicate CIDs, flat historical files or nested UUID matches to select targets.
Root identity evidence constrains existing consent and grants no authority over other files.
Keep the recursive directory removal primitive separate from lifecycle and path safety.

### Mapped storage boundaries

Before creating a marker or a map-only record, establish an outside ledger directory.
A regular file blocking it is a failure. Allow dedicated mappings above the owner and
outside it, including the game root, asset root and ledger. Compare physical paths in both
directions. Protect non-UUID siblings, shared destinations, other mods and saves, including
a save folder redirected into the selected bridge. A top-level entry containing multiple
owner UUIDs grants none of them permission to write or remove it.

A mapping at or below the UUID directory belongs to the
[owner recovery step](../specs/self-check-spec.md#owner-directory-mappings).
Defer an unresolved owner and preserve existing records. Retain its occupied paths in
overlap checks for other owners through shutdown. Recheck the boundary before mutation
and before cleanup. If an external tool adds a mapping after inspection, leave
the directory and intent pending for a subsequent self-check. The shutdown callback
must neither convert the mapping nor follow it to delete the target.
For the separate self-check recovery workflow, check every selected source and backup
subdirectory before the first move. A path conflict cannot trigger the backup permission
fallback. Never follow a file link to move its target.

Use isolated fixtures in [MappedPathCheck](../../tools/MappedPathCheck/Program.cs) and
[DeletionIntentCheck](../../tools/DeletionIntentCheck/Program.cs). Verify the original
bytes, marker, ledger and backup contents after a rejected operation. Include an unsafe
second route, a mapping changed after confirmation and a successful retry after correction.
Test dedicated ancestor mappings and ordinary directories, successful owner detachment
with unchanged external targets, and blocked owners with preserved intent.

Keep the ledger on locked files, IO failure, interruption or inability to verify absence.
Once the exact owner directory is verified absent, remove its unchanged identity evidence,
then clear only that owner's outside record and record physical completion.
An already absent directory completes the physical step idempotently only when logical
completion is also established, including map-only records. Clear only the completed entry;
preserve all other owners' intent. Existing confirmed legacy records require explicit
compatibility handling under this same scope and shutdown-only rule.

Use explicit success/pending/failure results. Catch unexpected filesystem/native exceptions
at operation and callback boundaries without propagating them into game shutdown. Diagnostic
or cleanup failures must never manufacture success or clear intent. No implementation can
promise execution through process termination or power loss; durable records are the recovery
mechanism. Resource release and diagnostic teardown must themselves respect native ordering.

See the [normal-shutdown cleanup workflow](../specs/deletion-spec.md#normal-shutdown-cleanup-workflow) for the corresponding sequence.

