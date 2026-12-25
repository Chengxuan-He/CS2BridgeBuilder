# Bridge self-check contract

Required companion: [Self Check Spec](../specs/self-check-spec.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="self-check-1-scope-authority-and-implementation-status"></a>

## Scope, authority and implementation status

All migration-first and supplementation obligations below apply after the explicit obsolete custom-program classification; positively classified legacy custom-program owners enter retirement instead.

This contract and its [paired specification](../specs/self-check-spec.md) together are the single topic authority for automatic and manual bridge self-check, historical
conversion, inspection recovery and its result UI. Generation, native persistence and the shared
file-layout transactions remain in the [generation contract](reading-map.md#bridge-generation-contract) and
[persistence policy](../specs/persistence-spec.md#persistence-6-approved-owner-directory-layout). Explicit player
deletion remains governed by [bridge deletion](reading-map.md#bridge-deletion).

Historical tests establish only the behavior of the inspected version. Follow the
[trusted internal execution rule](../constitution.md#repository-trusted-internal-execution).
Exception boundaries do not authorize internal result validators.

<a id="self-check-startup-filesystem-permission-prerequisite"></a>

## Startup filesystem permission prerequisite

Before the main inspection flow, perform one external-IO permission probe per required bridge
working root at mod startup. Derive those roots from the existing persistence/output configuration,
not a single assumed player path. Use only uniquely named temporary files created by this probe:
write, read, rename/move and delete them. Clean up probe-owned leftovers; do not edit player bridge
contents, source mods or ACLs. Permission denial raises the explicit required-filesystem-permission
exception. Diagnose other IO failures as their actual causes, never as invented permission denial
or successful access. This external IO prerequisite does not authorize internal-result validators.

The probe may run before native assets are ready; it does not advance inspection before native
readiness. Run it once per startup, not each frame or owner. A root probe cannot establish access to
every child file with different ACLs: actual owner/source read/write/move/delete operations still
must propagate required permission failures. The optional recovery backup destination is excluded
from the startup gate because its denied access has the separately authorized deletion fallback.

<a id="self-check-post-load-inspection-and-recovery-prerequisites"></a>

## Post-load inspection and recovery prerequisites

Run self-check only after native loading, mod initialization, PDX database caching and active asset
batches complete at a ready main menu. Observe current state as well as completion events so late
mod loading cannot miss inspection. Include cached user PrefabAssets that failed registration,
not only PrefabSystem's registered list. Do not force-load, republish, repair live references,
reject registration or quarantine assets to perform inspection.

At the start of the ready-menu inspection, run [owner directory recovery](../specs/self-check-spec.md#owner-directory-mappings)
before bridge file edits, failed-creation discovery, inspection of pending deletion or
collection of owner dependencies. Preserve mappings outside the UUID trees and leave
the original targets untouched. Isolate an unresolved UUID from ordinary use for the
session. Keep its physical paths protected even when the owner is excluded. Check the
[legacy recovery directory](../specs/self-check-spec.md#owner-directory-mappings)
before moving any old backups. An incomplete or conflicting mapping supplies no
evidence for asset retirement. Keep required permission failures visible under the
existing startup policy.

Inspect required live references read-only. When no cached prefab instance exists, a targeted
serialized inspection is permitted. Inspect the original serialized CID for a required null
slot. Supplement missing owner copies from permitted sources without changing live references.
Never serialize a still-null live reference over recovered disk data. Apply the
[reload criteria](../specs/self-check-spec.md#self-check-completion-and-restart)
to confirmed live failures separately from successful file repairs.

Follow [section 3](self-check-contract.md#self-check-3-additive-migration-and-owner-scoped-recovery) below to complete missing fields and dependencies while preserving UUID/CID and valid
values. Do not invent historical recipe data. Healthy current assets remain unchanged. Attempt
repair for unavailable or unresolved required content. Distinguish a missing cached instance from
an explicit null in the required serialized graph. Recovery requires positive evidence that the
owner cannot be repaired, such as a required reference with no recoverable CID, a confirmed
registration failure of a loaded private network, or an unreadable format confirmed from
successfully read bytes.
Process each bridge independently. Determine local file ownership under
[section 18](persistence-contract.md#generation-18-bridge-asset-file-ownership-is-determined-only-by-buuid-text).
Verifying a redirected input before copying it cannot establish ownership of its
external target. Report actual filesystem failures.

<a id="self-check-post-load-self-check-requirements"></a>

## Post-load self-check requirements

Apply the [post-load prerequisites](#self-check-post-load-inspection-and-recovery-prerequisites)
and [owner recovery rules](#self-check-3-additive-migration-and-owner-scoped-recovery).
Keep live-reference inspection separate from [dependency persistence](persistence-contract.md#generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge).
Preserve healthy current assets and keep live Prefabs registered throughout repair and recovery.

Source reads may use other bridges' valid ImportedData copies. Output ownership remains
path-string-only; supplement the current owner's independent snapshots before acceptance.

Self-check must supplement missing copies of other mods' materials and their required non-built-in
dependencies for every inspected owner, including bridges with valid live references and current
metadata. Run the creation dependency traversal before live-reference validation; do not wait for
missing materials or a version change. Keep existing complete copies unchanged, preserve UUID/CID
and geometry. Report new copies as migration and reserve restart for confirmed live load failure.
Resolve original, packaged, current-owner or other-owner source files. An existing owner's
cache path must remain authoritative through the final payload read, even if the native
database exposes only another owner's same-CID handle. Never attribute a foreign copy's
condition to the local owner. Complete shared cache preparation before dependency migration
or structural inspection and retain independent usable entries on partial failure.
A blocked lookup leaves the affected owner unfinished. A short sidecar alone cannot
establish an identity conflict. Require [independent proof](../specs/self-check-spec.md#self-check-each-confirmed-owner)
before restoring a missing or incomplete dependency identity. Confirmed missing sources
or conflicts in the owner's own required data still follow the repair and recovery policy.

<a id="self-check-unavailable-optional-content"></a>

## Unavailable optional content

Inspect every confirmed owner even if optional content is unavailable or a cached Prefab is
unresolved. Try existing owner snapshots and permitted alternate sources first. When a completed
lookup confirms a required dependency is missing and no repair is possible, recover that owner under [section 3](self-check-contract.md#self-check-3-additive-migration-and-owner-scoped-recovery). This supersedes
the former optional-content deferral. Material availability rules still apply to actual material
loading and generation; they do not exempt saved owners from self-check.

<a id="self-check-obsolete-custom-program-retirement"></a>

## Obsolete custom-program bridge retirement

Legacy bridges with owner-persisted custom shader programs are outside backward compatibility,
including published versions. Only self-check may identify this obsolete protocol from concrete
owned program payloads or serialized legacy program or template references and retire the
affected owner. Do not migrate, restore or reinterpret these programs. Age, style, a missing
mod program or an unrelated shader error cannot establish this classification. Preserve
the ordinary additive migration policy for healthy noncustom bridges. This exception grants
no deletion authority to generation, preview, loading, export or UI operations.

Classify after native readiness and owner discovery, before dependency supplementation.
Use the established UUID path rule for ownership. Inspect the confirmed owner's serialized
graph and program references at the file IO boundary. A filename extension, folder name,
source shader name or arbitrary template hash alone cannot establish the old protocol.
Exclude current stable program identities and record the concrete marker or reference
that established the classification.

A positive classification directly enters the existing owner-scoped backup/move path; no shader migration is attempted. Preserve sources, other owners and shared unowned dependencies. Backup-directory permission denial alone permits the existing deletion fallback; other IO/permission failures retain their established handling. No live Prefab unregister or normal-runtime deletion is added. Report backed-up removal, removal without complete backup or unfinished truthfully, then assess the actual live-reference failure under the result-notice rule. A second cold inspection finds removed owners absent and does not repeat the notice.

<a id="self-check-3-additive-migration-and-owner-scoped-recovery"></a>

## Additive migration and owner-scoped recovery

Self-check exclusively owns Bridge Builder old-version compatibility. Apply the
[migration eligibility rule](../specs/self-check-spec.md#migration-eligibility) to each
feature before adding a migration. Maintain only adapters
needed to migrate formats from previously published releases into the current format. Discovery
and native deserialization needed to reach that migration boundary may retain passive historical
schema types; they must not provide old-format behavior to normal runtime consumers. Reusable
current-format writers remain shared, but historical interpretation and adapter dispatch belong
to this inspection flow. Do not invent support for unpublished intermediate formats.
Where an existing material setting no longer satisfies the current generated representation,
self-check owns its backed-up persistent correction, including native decal-receiver properties
and keywords. Share the current material settings with generation; do not preserve a separate
old-material rendering branch. Preserve descriptor identity, references and unrelated appearance
settings. An explicit diagnostic read-only session may defer writes, but its completion must not
be treated as completed migration or permanently prevent the ordinary inspection workflow.

Legacy migration during post-load self-check is **additive**: preserve bridge and carried-deck UUID,
CID, native prefab version, name and geometry. Save into the existing asset, never a new bridge identity.
Add private dependencies and native payloads; retain original component files. Back up existing files,
verify identities and CID sidecars after saving. On conversion failure, roll back the incomplete phase,
log the actual error and use the recovery policy below only for confirmed unrepairable damage.
Only backup-directory permission denial permits deleting remaining confirmed owner files.
If inspection cannot finish, retain the owner for retry. Required read permission denial propagates
under section 4. Successful migration alone does not require restart. Do not replace live
network registrations. Healthy already converted assets need no rewrite. The explicitly
authorized shared legacy-name cleanup still requires reference checks before retiring old files.

Only self-check may upgrade the [published prototype icon format](../specs/self-check-spec.md#published-prototype-icons)
on an existing bridge. Reuse the current icon generator and the verified owner
identity. Give the icon phase its own backup and rollback boundary after other
required owner work. It may replace only the root's serialized icon value.
Failure to reconstruct or persist a thumbnail never authorizes owner removal
or a restart by itself. Preserve completed repairs and continue unrelated owners.

<a id="self-check-self-check-order-migrate-back-upmove-delete"></a>

## Self-check order: migrate, back up/move, delete

**Self-check must finish normally except for the required-filesystem-permission exception in
section 4. Retire explicitly classified obsolete custom-program owners. Attempt repair of other
non-current or unresolved owners. Move only confirmed unrepairable bridges to backup. Only
backup-directory permission denial permits deleting that failed bridge's confirmed owned files.**

An incomplete inspection is a separate outcome. A lock, transient read or write failure, incomplete
source lookup, unavailable cached instance, failed localization update or unexpected inspection
exception cannot establish permanent damage. Keep the available serialized identity as a dependency
seed. Preserve an unresolved owner in place, log the specific stage and classify it as unfinished.
Do not clear pending creation, run later migration stages on uncertain data, schedule retirement or
request restart solely for that condition. Continue unrelated owners. Ordinary read-only
failures allow immediate manual retry. For unresolved directory mappings, retain the
session exclusion described in [owner directory mappings](../specs/self-check-spec.md#owner-directory-mappings).
Protect earlier writes or incomplete rollback from stale cached access until the next native load.

For each eligible owner with a safe local tree and no pending deletion, apply
[obsolete custom-program retirement](#self-check-obsolete-custom-program-retirement)
first. Other owners attempt migration using the shared generation format. Complete
missing fields and dependencies, preserve bridge UUID/CID and valid values,
and normalize file layout/naming. Already valid current assets remain unchanged. Successful
migration is reported as migration and must not fall through to removal. If the evidence confirms
missing information or another unrepairable condition, record the reason, roll back the
incomplete migration phase, and proceed to recursive backup/move. Do not skip possible migration
merely because an asset is old or has missing fields. A backup copy alone does not complete removal;
the failed asset must also leave the active asset directories.

For a bridge positively classified for obsolete custom-program retirement or confirmed unrepairable,
move only its confirmed UUID-owned files and owner-local snapshots to the backup directory. Unknown
discovery scope cannot identify failed owners. Required read/write/move/delete permission denial
instead follows section 4.
Never move/delete a source mod, another bridge's copies, shared unowned dependencies or paths
whose ownership cannot be established. A copied backup with the source still active is not a
completed move. Keep a truthful account of each successful move and every remaining source.

If creating the backup directory or opening its write probe fails for lack of permission,
delete only the remaining confirmed files of that selected owner under the explicit fallback
policy. Do not generalize this authorization to disk-full errors, locks, missing volumes, path errors, source
read failures or arbitrary backup exceptions. For non-permission backup failure, retain unmoved
files and record them as unprocessed; preserve successful partial backups. If deletion also lacks required owner permissions, retain the remaining paths and raise the
explicit exception in section 4. Other deletion failures remain unprocessed while independent work continues. Never pretend to override OS permissions or report successful deletion without it.

Use the existing `b{uuid}` string-only ownership rule and intended asset roots. This fallback applies
only to bridges selected for removal, not healthy bridges or unrelated assets. Process all selected
paths and bridges even when one operation fails. Verify that selected sources are absent before
reporting removal success. Record backup failure separately from deletion failure: backup-directory
permission denial followed by verified deletion is removal without a complete backup. If permissions or
another filesystem error also prevent deletion, report removal failure and the remaining paths;
never claim success or imply that the mod can override operating-system permissions.

Self-check still does not unregister live prefabs or promise to repair the current game session.
Removal alone does not mandate restart; confirmed unusable live references do; if removal fails, restarting alone does not resolve retained assets.

<a id="self-check-migration-failure-falls-back-to-removal"></a>

## Migration failure falls back to removal

After failed dependency, native-conversion or legacy naming migration leaves an unusable bridge,
restore incomplete changes from that phase, then retire only the affected owner through recursive
backup/move. Process owners independently; do not unregister live Prefabs, and assess confirmed live load failure separately.
Only backup-directory permission denial permits deleting remaining confirmed owner paths; other backup failures retain unmoved files. Report removal
as removal, not migration success; verify absence and report actual failures. A layout collision must never overwrite another owner; if it prevents completing the selected owner migration, recover only the selected owner. Never claim files were removed while they remain.

<a id="self-check-operational-meaning-of-noexcept"></a>

## Operational meaning of noexcept

Self-check must normally complete; merely catching a top-level exception and returning with a
half-repaired bridge does not satisfy the requirement. Attempt permitted repair after owner read
failures. Roll back incomplete work and distinguish blocked inspection from confirmed unrepairable
damage before any owner-scoped backup or removal. Continue
independent work, preserve completed results and normally finalize. Do not invent success, silently
leave partial changes unexplained, or emit the old global `Interrupted` result for controlled failures.

The user authorizes one explicit exception: when any required read, write, move or delete operation lacks filesystem permission, throw a
specific required-filesystem-permission exception. Required owner/source reads must not be treated
as ordinary read skips; required writes and source moves must not be hidden as repair outcomes. Preserve the original permission error, owner and remaining paths.
All outer entry/callback/report boundaries must let this exception propagate. Do not swallow it,
continue silently, or automatically restart to retry unchanged permissions. Backup-directory denial
with successful owner deletion is normal fallback. Treat incomplete reads as unfinished after
attempting available repair sources. Locks, full disks,
missing volumes and other IO failures are not automatically permission failures.

Contain other ordinary managed exceptions at automatic/manual entries, readiness/load callbacks,
queued completion, reporting, logging and cleanup. These catches are the last safeguard, not the
main expected-failure flow. Keep transactions and rollback, real partial outcomes and a guarded,
nonrecursive diagnostic path. Global unowned resource errors cannot authorize deleting all bridges.
This does not promise prevention of native crashes, OOM, process termination or uncatchable failures.
The trusted-internal-execution rule remains unchanged.

<a id="self-check-display-triggered-automatic-restart"></a>

## Visible result notice and confirmed restart

Always display actual migration outcomes, independently of whether they require a restart. Healthy migration, copying, naming, layout and palette updates do not require restart merely because files changed. Require restart only when confirmed failed live loading or native registration prevents normal continuation. Do not manufacture an exception or critical diagnostic to justify restart. The session stale-write guard does not imply an unusable live graph.
When a restart is required, invoke the existing restart mechanism only from the native result
dialog's confirmation callback, so the player can read the result before exit. Otherwise show
an ordinary localized OK message. Preserve a pending result until UI bindings are ready and
presentation succeeds; missing bindings or formatting/display failure must not silently consume
the notice or immediately exit the game. Prevent duplicate restart requests per process.

The product may use its existing normal-exit and relaunch helper after confirmation.
Agents must never start or close the player's game. Keep inspection at the ready main
menu and preserve unsaved city and editor progress. Do not introduce a global Harmony
load gate, world-transition lock or generation-isolation subsystem.

<a id="self-check-ordinary-runtime-behavior-after-inspection"></a>

## Ordinary runtime behavior after inspection

After inspection, do not latch a global
`RestartRequired` flag that rejects preview, creation, regeneration, activation, unlock evaluation,
loading, deletion or pack management merely because inspection ran or changed files. Do not emit
`BridgeRestartRequired` as a synthetic runtime error or silently fail those operations for that reason.
Retain actual filesystem-permission exceptions, IO/native failures, native unlock rules, in-flight
inspection scheduling and normal lifecycle/disposal behavior. Restart helper failures remain truthful
logs; external process launch is not guaranteed.

Preserve the narrower write protection that prevents a stale loaded owner from overwriting that
same owner's newly migrated disk files. Select changed/retired owners individually; this is not a
global operation blocker or a reason to reject unrelated healthy bridges. Session stale-reference
bookkeeping for inspection retries also remains distinct from ordinary runtime errors.

<a id="repository-post-load-self-check"></a>

## Post-load self-check

Related requirements: [Material Contract](material-contract.md#repository-post-load-self-check-part-2).

Follow the [self-check contract](reading-map.md#bridge-self-check-contract) for inspection,
migration, recovery, normal completion, result UI and confirmation of required restarts.


## Failed creation tombstones

Failed creation is a scoped exception to the repair/backup path above. If creation has already
created its UUID-owned directory, persist `.bridgebuilderdeleted` inside that directory and queue
silent retirement through the existing tombstone lifecycle. Do not create an empty directory or
an external deletion record when no output directory exists. Do not delete or unregister directly
from the failure handler.

Session hiding must survive a failed marker write. When the saved root is known, recheck the
original root bytes, CIDs and pending metadata for all generated decks before retrying
a busy file. A conflict or missing proof preserves the output without granting cleanup or map authority. A failure before the writer
returns its root identity cannot be retried by UUID alone. Leave unresolved cases for inspection.

After [owner directory recovery](../specs/self-check-spec.md#owner-directory-mappings),
enumerate eligible UUID directories independently of cached PrefabAssets. An unresolved
mapping cannot qualify as an empty owner. A complete inventory includes the
[same-UUID historical locations](../specs/self-check-spec.md#failed-creation-discovery)
when the standard directory contains no Prefab. Count a restored main, carried or historical
root sidecar as evidence even if its payload has yet to arrive. Without current or historical Prefab
evidence, a geometry-only or material-only remnant is an incomplete creation. Silently mark it and resume the common tombstone queue. Existing Prefab-bearing owners
retain ordinary repair/migration rules; absence from a runtime catalog alone is not failure evidence.
Actual IO failures remain diagnostics. Marking alone is not completed removal and does not request
a recovery dialog or restart. Common retirement hides the owner and releases tool selection
while keeping native registrations and resident assets intact. Only the [verified normal
shutdown callback](deletion-contract.md#deletion-normal-shutdown-physical-cleanup) may
delete the tombstoned directory.
