# Self Check Spec

Required companion: [Self Check Contract](../contracts/self-check-contract.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](../contracts/reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

## Migration eligibility

Only features shipped to players in an official public release are eligible for
self-check migration. Add a migration only when data produced by that released
feature needs conversion. Identify the release and the affected persisted format
before adding an adapter. A published version number on a development build does
not establish that the feature shipped.

Fix unreleased features in the generator or writer. Do not add startup migrations
for intermediate assets from development branches, local builds or private tests.
This boundary applies to compatibility migrations. Existing integrity checks and
recovery of interrupted operations remain in effect.

The [published prototype icon migration](#published-prototype-icons) concerns
the root thumbnail format shipped in Bridge Builder 26.12.24. It does not
introduce a version marker or a migration for development SVG revisions.

<a id="self-check-startup-permissions-and-readiness"></a>

## Startup permissions and readiness

```mermaid
flowchart TD
    A[Mod startup: once-only temporary read/write/move/delete probes] --> B{Required permissions?}
    B -->|Denied| X[Throw required filesystem permission exception]
    B -->|Other probe error| Y[Report actual error; do not start inspection]
    B -->|Available| C[Observe native save events and wait for assets and ready main menu]
    C --> M[Recover owner directory mappings and exclude unresolved UUIDs]
    M -->|Required permission denied| X
    M --> T[Discover incomplete creations and resume pending deletion silently]
    T --> D{Complete registered Prefab and shared directory inventories?}
    D -->|No| Z[Log unavailable scope and retain bridges for retry]
    D -->|Yes| E{Localization and native asset pack ready?}
    E -->|No| Z
    E -->|Yes| F[Inspect each owner with a complete local inventory]
    D -->|Required permission denied| X
    E -->|Required permission denied| X
```

A partial native asset list, failure to enumerate a shared storage root, or an unavailable shared
service gives no evidence of damage to any bridge. End the dependent pass before owner repairs or
removals. Retry on the next manual or startup check. Keep the separate bounded cache fallback below.

Prepare the native asset pack once per inspection and pass the same instance to every migration.
If a canonical pack or its sidecar exists without a registered pack, preserve its identity until
registration succeeds. Reuse the owner inventory to locate identical-CID copies. Read the full
change set and back up each original before changing any copy. Require the matching sidecar for
each replacement. Invalidate outstanding ZIP exports before the first replacement. Replace files
atomically, restore committed copies on failure and report any restoration failures. A locked copy
or unavailable backup leaves the shared repair unfinished and cannot select owners for removal.

## Owner directory mappings

```mermaid
flowchart TD
    A[Inspect exact UUID directories under the three asset roots] --> B{Directory mappings inside the owner boundary?}
    B -->|None| C[Continue ordinary owner discovery]
    B -->|Present| D[Invalidate pending owner exports and check local targets]
    A -->|Interrupted conversion or uncertain scope| X[Preserve contents and block that UUID for the session]
    D -->|Conflict or unsupported target| X
    D -->|Isolated| E[Stage independent copies with ordinary directories]
    E -->|Incomplete| R[Reverse changes where safe and retain unresolved evidence]
    E -->|Complete| F[Recheck each mapping and exchange its entry with the staged directory]
    F -->|Exchange failed| R
    F -->|Committed| G[Remove only the saved link entries and empty stage]
    G -->|Cleanup incomplete| X
    G -->|Complete| C
    R --> X
    X --> H[Protect overlapping paths and continue independent owners]
    C --> L{Legacy recovery directory present?}
    H --> L
    L -->|No| Z[Continue inspection]
    L -->|Yes| M{Resolved source and destination isolated?}
    M -->|Yes| N[Move legacy recovery copies]
    M -->|No or uncertain| P[Leave in place and diagnose the conflict]
    N --> Z
    P --> Z
```

Apply this step during startup and manual self-check after native readiness and before
bridge recovery copies, failed-creation discovery, tombstone processing and per-owner
inspection. Start observing save events during initialization. Resume pending deletions
only after this step has established which owners can proceed.
Check immediate directories whose names exactly match `b{UUID}` under
`ImportedData`, `BridgeBuilder` and `StreamingData~/VT`. Include the owner entry itself
and its descendants. Leave every ancestor and every mapping outside that boundary in
place. An ordinary tree requires no staging or rewrite.

Resolve a directory link before reading its contents. Accept only a confirmed local,
isolated target. Check overlap in both directions, including siblings, other owners,
saves and other protected storage. Defer a remote or unsupported target, a file link,
a cycle, a shared target, a redirect back into the parent tree or any unresolved
ownership. A UUID in the logical path cannot authorize copying an unrelated file.
Require recognized bridge payloads with their valid CID sidecars and verify the owner
name of private Prefabs. Keep dependency snapshots under their original identities.
Preserve the root's zero-byte deletion marker and any existing legacy cache relationship
file for their separate handling. Defer the entire affected owner if a mapped subtree
contains unexpected or incomplete data.

Stage copies beside the UUID directory on the parent volume. Preserve relative paths,
file bytes, identities and applicable timestamps. Replace only the outermost mapped
entries. Expand nested mappings into ordinary directories in the staged copy without
editing any external tree. Complete all copies for that tree before exchanging entries.
Recheck each mapping before the exchange. Move the old link aside, install the local
copy and remove only the saved link entry without recursion. Keep every original target
intact. The independent local tree becomes the source for later operations, including
export, ordinary repair and authorized removal.

If copying or exchange fails, reverse completed exchanges and remove only temporary
objects that still belong to that operation. Retain evidence if rollback or cleanup
cannot finish. A surviving conversion stage blocks that UUID on the next inspection.
Log the cause, invalidate its pending exports, preserve deletion intent and exclude
the unresolved owner from use for the session, including the final shutdown callback.
Continue unrelated owners. An excluded owner still occupies its physical paths.
If a blocked owner's mapping points into another owner's tree, keep that overlap
protected from the other owner's writes, moves and cleanup through shutdown. Apply
the required-permission exception at the inspection boundary. Failure to recover
a mapping cannot authorize migration, failed-creation retirement or removal of the
affected tree. Only self-check may convert mappings.
If an external tool adds a mapping after inspection, defer physical cleanup until a
later self-check can handle it. Preserve the new target and any existing deletion intent.

For an eligible bridge, report a successful conversion as migration only after the rest
of its inspection succeeds. Keep tombstone handling silent. Never refresh deletion
consent during conversion. A changed physical identity remains subject to the
[confirmation rules](deletion-spec.md#deletion-confirmation-and-durable-intent).

Before moving the legacy `RemovedBridgeFiles` recovery directory, resolve both ends
of the move. Check for overlap in either direction between them and with protected
storage, including active bridge data, saves and pending records. Require a
destination outside game data. A redirect can make two different logical names
refer to the same tree. If separation cannot be established or the source contains
nested links, leave the data in place and diagnose the conflict. No deletion
fallback applies to this move.

<a id="self-check-each-confirmed-owner"></a>

## Each confirmed owner

After a cold start the native database may assign a session ID when a private
asset's CID is missing or malformed. A failed lookup by the original ID may then
have no registered candidate to check. Before classifying a failed dependency
save as permanent, use the existing owner inventory to check private pairs.
Keep the owner for retry if any such identity is missing, malformed or unreadable.
This fallback runs only on failure. It adds no directory scan on healthy startup.

For a dependency copy with an intact payload, treat a missing sidecar, an empty
value or a proper prefix of the expected 32-digit CID as incomplete. Trim whitespace
and compare hexadecimal digits without regard to case. Require an independent source
of the same kind with the expected CID and exactly matching payload bytes before
restoring the sidecar. Without proof, preserve the owner for retry. Never overwrite
a conflicting identity or relabel different bytes. Preserve malformed values that
are not valid prefixes for review. Stage the new sidecar beside its
destination, flush it and publish it atomically. Check that the payload still matches
and any prefix remains unchanged before replacement. Verify the completed pair.
Apply the [dependency body and length checks](persistence-spec.md#persistence-external-dependency-snapshots)
when reading actual files.
Check text Prefab structure, Surface references and cache membership. A complete header
with a missing required body fails the file check. Finish cache discovery before judging
a missing identity so another independent copy can supply proof regardless of traversal order.
A sidecar alone cannot establish payload completeness. Unsupported or uncertain reads must
not authorize owner removal. Skip writes for complete pairs. Verify restored pairs and test
a fresh inspection with all donor bridges absent. A recovery that still requires a donor fails.

```mermaid
flowchart TD
    A[Read owner format and required dependency graph] --> B{Current format and complete resources?}
    B -->|Yes| I{Final prototype icon check?}
    B -->|No / unreadable / unresolved / missing content| D[Attempt durable migration or repair using permitted sources]
    D --> E{Complete repair?}
    E -->|Yes| I
    I -->|No upgrade| C[Keep the icon and report any earlier changes]
    I -->|Icon committed| F[Record persistent migration]
    I -->|Icon transaction failed| H
    I -->|Required permission denied| X
    E -->|Confirmed unrepairable| G[Roll back incomplete phase and enter backup module]
    E -->|Unconfirmed or blocked| H[Roll back incomplete phase and retain owner for retry]
    A -->|Required permission denied| X[Throw permission exception]
    D -->|Required permission denied| X
```

Keep a cached Prefab's path and CID as input to dependency repair even when obtaining its
instance throws or returns null. If repair succeeds but an instance is still unavailable, preserve
the owner and skip further conversion. Only a loaded, privately owned bridge network can produce
a registration failure for that owner. Ignore registration status on borrowed snapshots.

A failed dependency save with `Unconfirmed` set has an incomplete lookup or inaccessible source.
Retain the owner, report the blocked stage and skip later writes and recovery. An independently
confirmed missing required item, a proven conflicting pair or an obsolete owner program still
uses owner-scoped recovery. Apply the same distinction after native conversion. Failed description
or locale persistence, cache exceptions and failed obsolete relationship cleanup are retryable.
On any blocked phase with earlier changes, report unfinished and protect against stale writes.
After an ordinary read-only failure, allow a manual retry. Keep the session exclusion
for an [unresolved directory mapping](#owner-directory-mappings). Keep other owners independent.

Unknown ownership never authorizes file operations. Missing optional content is not a separate
inspection exemption: try available independent snapshots and repair, then recover the confirmed
owner if it cannot reach current format with complete required resources. Native availability or
registration of an arbitrary dependency alone is not a corruption verdict; use actual owner IO and
required dependency evidence. A global unowned shader/cache error cannot select all owners for removal.

<a id="self-check-backup-and-removal"></a>

## Backup and removal

```mermaid
flowchart TD
    A[Move only confirmed failed-owner files to recovery backup] --> B{Outcome?}
    B -->|Complete| C[Record backed-up removal]
    B -->|Backup destination permission denied| D[Delete confirmed failed-owner files]
    B -->|Required source permission denied| X[Throw permission exception]
    B -->|Other IO failure| E[Record moved and remaining paths truthfully]
    D -->|Complete| F[Record removal without complete backup]
    D -->|Required permission denied| X
    D -->|Other IO failure| E
```

Only permission denial while creating or probing the backup destination permits the deletion
fallback. A failed containment check, source traversal or mapping check must preserve the source.
Propagate required permission errors through the inspection boundary.

<a id="self-check-completion-and-restart"></a>

## Completion and restart

```mermaid
flowchart TD
    A[Continue independent owners and finalize actual results] --> B{Migration, removal or persistent bridge-file changes?}
    B -->|No| C[Diagnostics only]
    B -->|Yes| D{Native result dialog available?}
    D -->|No or presentation failed| P[Keep the result pending]
    P --> D
    D -->|Yes| E{Confirmed live failure requires restart?}
    E -->|No| N[Show the localized result with OK]
    E -->|Yes| R[Show the result with restart confirmation]
    R -->|Confirmed| T[Request normal exit and relaunch once]
    T --> F[Cold next session reads disk]
    F --> G[Current owners unchanged and removed owners absent]
```

Actual migrations are reported even when no restart is required. A persistent write, migration count, or session stale-write guard alone must not select restart. Confirmed unusable loaded references or failed native registration are distinct recovery evidence; ordinary successful migration must not fabricate a critical error. A required restart follows
explicit confirmation. Failed presentation retains the pending result instead of requesting exit.
Required permission exceptions propagate without automatic retry loops.

After successfully supplementing dependencies, check each cached, non-snapshot network
of that owner. An entity can already be registered while a required Section, Piece,
lane or network attachment still has a missing target. Apply the same required-field
rules as generation, read-only, once per distinct reachable object. Do not load assets,
write cached objects back or edit a shared provider. A confirmed missing required field
or unregistered network requests reload through the existing confirmation dialog and
leaves a pending creation uncommitted. Keep the repaired files. An absent cached handle,
an optional empty field or a file copy alone does not establish that failure.

Exercise the decision in `tools/SelfCheckLifecycleCheck` with a healthy restored graph,
a missing Section, Piece and lane, an incomplete creation and a repeat in the same session.

<a id="self-check-bounded-discovery"></a>

## Bounded discovery

```mermaid
flowchart TD
    A[List immediate storage-root children once] --> B[Retain confirmed owner candidates including failed live instances]
    B --> E{Selected owner directory fully enumerated?}
    E -->|No| F[Retain unfinished owner and continue independent owners]
    E -->|Yes| C[Reuse inventory and exact dependency lookups]
    C --> D[Normalize path aliases before layout comparison]
```

An incomplete owner directory listing, including a mapped directory cycle, must never form a
whole-directory removal plan from the subset already seen. Retain confirmed owner/path entries
even when obtaining a live instance fails. List immediate children of relevant storage roots and enter only selected owner directories; reuse this inventory for backup, layout and retirement. Normalize physical path aliases before layout comparison so an already-correct destination is not deleted as a duplicate.

Startup self-check and historical migration follow each bridge's serialized dependency chain and the native cache provenance described below. Use current-owner direct paths, exact CID lookups and the selected native material's indexed cache provenance. A once-per-inspection discovery of registered bridge prefab identities and historical owner-file locations may establish roots and migration candidates. Reuse those candidates throughout the pass. Do not build a global all-asset/CID index, reread every Prefab per owner, or repeatedly scan all owner directories. The bounded inspection-only MidMips fallback below is the sole cache-index exception. Retain unowned shared legacy sources when their other consumers cannot be proven without a global reverse scan; migrate only the selected bridge closure. Preserve the separate discovery and handling of orphaned legacy components and the existing migration-first recovery and retirement semantics. Do not persist cache relations or an inspection index. Include dependency, validation, portable migration, name/layout migration and retirement costs in the self-check timings.

<a id="self-check-exact-owner-snapshot-resolution-during-inspection"></a>

## Exact owner snapshot resolution during inspection

```mermaid
flowchart TD
    A[Prepare shared cache relations] --> B[Resolve exact owner dependency]
    B --> C{Canonical owner snapshot present?}
    C -->|Yes| D[Check the actual payload and current sidecar]
    C -->|No| E[Use permitted native or prepared source]
    D -->|Agrees| V[Use the owner snapshot]
    D -->|Malformed or unreadable| H
    D -->|Absent or matching short prefix| K{Independent same-kind and same-CID source with identical bytes?}
    K -->|Yes| R[Restore sidecar atomically and verify]
    K -->|No or uncertain| H[Leave owner unfinished]
    R -->|Success| V
    R -->|Failed| H
    D -->|Other damage or conflict| F[Attempt owner repair with available evidence]
    E --> F
    F -->|Confirmed unrepairable| G[Owner-scoped recovery]
    F -->|Incomplete lookup| H
    F -->|Repaired| V
```

When resolving a registered loose source, require the current payload and match
the sidecar to the registered CID. This applies to private assets, alternate donors
and loose cache and VT inputs. A stale handle cannot supply replacement bytes.
Keep built-in resolution and native packaged reads independent of loose sidecars.
If a handle is stale or locked, try other permitted exact-CID sources using the
existing path inventory. Do not start another directory traversal or build a
reverse index. If access or identity remains uncertain, report the dependency
as unconfirmed.

During inspection, an existing canonical current-owner CID-named snapshot with its matching sidecar is authoritative over an external native handle sharing that CID. Read and validate that snapshot first, preserving durable material migrations instead of comparing them against an obsolete external descriptor. If the snapshot is absent, use the permitted native and prepared sources. Validate any alternate source against the owner destination before writing. An inaccessible snapshot remains an unresolved input until a complete comparison is possible. Parse saved Surface/VT bytes and resolve cache membership from exact native/prepared provenance or the one-per-inspection ephemeral cache fallback defined below. No cache-edge file or additional persisted self-check data is allowed. Foreign-owner handles alone cannot establish that a dependency has disappeared. Complete shared cache-relation preparation before owner dependency migration and structural inspection; shared preparation failure is not a global owner verdict; attempt each confirmed owner using available direct sources and recover an owner whose required inputs cannot be repaired. Confirmed corruption and genuinely missing dependencies retain the [section 3](../contracts/self-check-contract.md#self-check-3-additive-migration-and-owner-scoped-recovery) migration policy.

<a id="self-check-inspection-cache-relationships"></a>

## Inspection cache relationships

```mermaid
flowchart TD
    A[Native loading complete] --> B[Use exact native or prepared cache provenance]
    B --> C{Inspection fallback necessary?}
    C -->|Yes| D[Read relevant MidMips headers once into ephemeral map]
    C -->|No| E[Resolve exact cache membership]
    D --> E
    E --> H{Current owner has a path for this cache CID?}
    H -->|Yes| I[Read that owner's payload and sidecar]
    H -->|No| J[Use permitted independent sources]
    I --> K[Inspect owner closure or retain unresolved input]
    J --> K
    K --> F[Discard ephemeral map after inspection]
    K -->|Owner inspection succeeds| G[Back up then remove obsolete relationship file]
```

`BridgeCacheEdges.txt` must not be read or written by current dependency resolution.
Remove an existing obsolete file only after that owner's complete inspection and migration
succeed; preserve its original bytes in the normal backup area first. Failed or unfinished
inspection retains the file without relying on its contents. No other relationship file,
extra native payload copy, path alias, cache layout change or persisted index replaces it.

Follow root Prefab CIDs and exact required Surface/VT dependencies. Prefer the game's
already-built Surface-CID atlas index and exact native/prepared cache provenance. Reusing
that native dictionary is not permission to enumerate all assets or rebuild it.
When necessary, one inspection-scoped fallback may traverse MidMips caches **at most once
for the entire self-check across all owners**. Parse native primary/duplicate membership
headers into a shared ephemeral map; include relevant owner cache paths already discovered
for inspection, without another directory scan per owner. Read no unrelated asset types
for this fallback. Complete this shared cache-relation preparation at the inspection
entry, after native asset-batch loading and before owner dependency migration or structural
checks. Reuse the map for every owner and discard it after inspection. Partial preparation failures log a warning. Failed shared cache reads retain usable independent entries. Attribute missing required inputs during each owner repair attempt; shared preparation failure alone cannot remove all owners or emit a global failure popup.

Retain the current owner's physical cache path alongside the membership inventory, even
when its header or sidecar could not be read. Resolve that path first and use it for
the final payload read. A native handle for the same CID can point to a different owner.
Its visibility, registration order, truncation or conflicting bytes cannot invalidate a
complete local cache. If a local lookup remains uncertain, defer the affected owner.
Only use a permitted independent source to supplement a missing copy when its identity
and destination are established. Keep blocked owners out of donor selection.

Original cache payloads and CIDs remain in their existing native paths, one dependency
copy per owner. A snapshot Surface needs no live native handle to resolve its cache.
Use native VT headers to distinguish a genuine zero-mid-mip material from unavailable
cache provenance. After successful shared preparation, a required absent cache is an explicit
missing-dependency diagnostic, not a per-owner readiness deferral. Missing
required resources and corrupt payloads retain contextual failures. Creation continues
using its explicit source handoff and must not invoke the inspection-wide fallback.

<a id="self-check-external-snapshot-supplementation"></a>

## External snapshot supplementation

```mermaid
flowchart TD
    A[Inspect owner including healthy live references] --> B[Run creation dependency traversal]
    B --> C{Local copies complete?}
    C -->|Yes| D[Keep unchanged]
    C -->|No| E[Supplement missing payloads and sidecars]
    E -->|Success| F[Report migration; assess actual live-reference failure only for confirmed unusable live references]
    E -->|Confirmed missing source or conflicting bytes| G[Migration failure policy]
    E -->|Blocked read or write| H[Preserve owner for retry]
```

Startup/manual self-check runs the creation dependency
traversal for every inspected bridge before validating live references, including healthy bridges
whose installed source mod currently hides a missing local copy. Supplement missing payloads and
CID sidecars without changing geometry, identities or live objects. Complete snapshots remain
unchanged on repeated checks; new copies are reported as migration; healthy live references do not require restart. The existing
migration failure policy applies when permitted sources are unavailable or destination bytes conflict.

Intentional identical-CID owner snapshots are not collisions and must not retire healthy bridges.
Existing checks for unintended generated-asset collisions remain separate.

<a id="self-check-field-by-field-migration"></a>

## Field-by-field migration

```mermaid
flowchart TD
    A[Inspect root and owned networks field by field] --> B[Preserve valid values and identities]
    B --> C[Complete required fields and proven format upgrades]
    C -->|Success| D[Apply the final root icon rule and report the owner once]
    C -->|Required information unavailable| E[Retain for retry or recover only proven damage]
    C -->|Recovered disk references still stale in memory| G[Preserve repaired files for next native load]
    D --> F[Repeated inspection makes no changes]
```

Version migration must complete missing fields individually, because legacy bridges may originate from different versions and lack different fields.
Material migration likewise updates each evidenced obsolete setting durably, after backing up
the original descriptor and identity sidecar. Opaque and alpha-tested movable road receivers
use `_SupportDecals = 1` and omit `_DISABLE_DECALS`, matching newly generated receiver materials.
Transparent materials and unrelated appearance fields remain unchanged. Where the authored
road receiver shares a structural material, preserve that existing shared material boundary.
Do not split or rebuild bridge geometry for this correction. Preserve UUIDs, CIDs and references;
after restart the ordinary renderer consumes the persisted current settings without an old-asset
material-cloning branch. A second cold inspection makes no changes.
At native prefab initialization, the same persisted receiver setting initializes owned Mechanism
meshes, including every LOD, with `Other | Roads` decal layers. Keep `Other` for existing moving
projector matching; `Roads` enables the native receiver-layer gate. Run after native object
initialization and before batching. This is one current-format initialization path for generated
and migrated assets, not a legacy material adapter or a persisted custom component.
After migration, bridges must use the same file structure and naming conventions as bridges generated by the current version.

Inspect each persisted field/component independently on the root and its owned networks. A version
marker or one complete root must not skip checks of other fields, auxiliary networks, locales,
dependencies, names or layout. Preserve valid values, native unlock semantics, UUID/CID and geometry;
write only assets needing an upgrade. Unknown optional historical values remain empty rather than
invented. Confirmed absent required information after exhausting repair sources triggers recovery.
Use the same native persistence helpers and naming/layout rules as generation. Repeated migration
must make no changes after successful completion; report it as migration; restart only for confirmed unusable live references.

Use the [isolated edit copy](persistence-spec.md#persistence-owned-prefab-graph)
for private Prefabs with provider-defined types, components or Section records.
After dependency supplementation, a required clone with stale live references must wait for a
fresh native load. Preserve the repaired files and report the owner as unfinished. A missing
cached root alone cannot select a bridge for recovery. Preserve native construction, elevation
and upkeep fields when stripping obsolete manager components.

Preserve valid packaged references during native presentation repair. Register
availability once at the UI host boundary. A shared URI prefix cannot identify an
obsolete manager-only icon. Apply the same availability test to portable migration
and serialized presentation. Repair an obsolete manager-only or absent icon with
a supported reference. If an exact known package URI failed registration, leave
the owner unfinished for retry. Apply the ordinary repair policy to irreparable
presentation fields. Keep required repair separate from the conversion of a
usable prototype thumbnail below.

### Published prototype icons

The published 26.12.24 writer (commit `5b2d715e`) stored a prototype reference
on the bridge root. The ordinary creation path used `RecordedIcon` or the
donor's `UIObject.m_Icon`. The quay generator assigned `RecordedIcon` and the
movable base assigned `NativeIcon`. Require evidence for the exact URI used by
the selected style. A package prefix, filename, artwork similarity or version
number alone cannot authorize replacement.

On automatic and manual [owner inspection](../../src/BridgeBuilder/Systems/BridgeStartupAssetSystem.cs),
run the [icon phase](../../src/BridgeBuilder/Runtime/Inspection/BridgeLegacyIconMigration.cs)
after portable conversion, name and layout normalization, obsolete relation
cleanup and any pending creation commit. Defer owners with recovered disk
references or an outstanding native reload. Never process a pending deletion,
retired owner or unresolved directory mapping.

1. Identify exactly one loaded root network in the owner's inventory outside
   dependency snapshots. Match its asset and nonempty CID to the inventory.
   Read the final owned `Prefabs/Bridge.Prefab` as strict UTF-8. Require the
   root name and `BridgeBuilder.Data.v2:` metadata to identify the same owner,
   completed publication, a style and an upper network.
2. Inspect only the quoted `m_Icon` field of the root's native `UIObject`.
   Preserve a `data:` URI on disk or in memory, including any earlier generated
   SVG. Preserve custom or unmatched artwork. Require live and saved references
   to agree unless portable repair replaced an unavailable live reference.
3. Resolve the [published icon inputs](bridge-icon-spec.md#self-check-icon-inputs).
   Skip unproven matches without replacing the icon or claiming a migration.
   Reuse the current generator for a proven match. Do not build a bridge,
   recreate a Prefab graph or register new assets.
4. Replace only the quoted icon scalar. Preserve the original BOM if present
   and every other byte, including metadata, references, native version and
   geometry. Check ownership of the root and CID sidecar and pin the matching
   CID. Back up both originals under `Icons` outside active asset storage,
   retaining their relative paths and refusing to overwrite existing backups.
5. Recheck the live icon. Flush a new sibling file and verify the expected
   root bytes. Invalidate conflicting exports in progress before replacing the
   root atomically. Leave retained ZIP archives untouched. Verify the bytes
   read back before publishing the new icon. Never overwrite an intervening
   edit, including during rollback.
   If verification or publication fails, restore this phase's original bytes.
   Even if disk restoration is blocked, restore the live icon only while it
   still equals this transaction's replacement. Preserve earlier owner work.

After the disk write succeeds, [publish the live icon](../../src/BridgeBuilder/Runtime/Inspection/BridgeLegacyIconCache.cs)
on the game thread. Confirm the registered root and its owning `UIObject`
before updating `m_Icon`. Request a management card refresh. Keep the native
network registration, ECS group and priority unchanged. An icon-only update
leaves the live owner usable. Retain any protection required by earlier phases.

Count a successful upgrade once for the UUID even when several phases changed
it. On an ordinary icon transaction failure retain the owner, log the stage
and report unfinished. A failure without persistent changes alone does not show
a result dialog. Protect against stale writes after an incomplete rollback.
Propagate required permission exceptions. The icon phase alone never authorizes
removal or restart. An unchanged second inspection must leave the root and CID
untouched without another backup or notice.

<a id="self-check-legacy-naming-migration-exception"></a>

## Legacy naming migration exception

```mermaid
flowchart TD
    A[Follow canonical root CID graph to pre-UUID sections] --> B[Create private named copies and new private CIDs]
    B --> C[Back up originals and rewrite disk references]
    C --> D{Old files have remaining local references?}
    D -->|Yes| E[Retain old files]
    D -->|No| F[Retire old files]
    E --> G[Keep live prefabs unchanged; restart only for actual load failure]
    F --> G
```

For a canonical `<owner>/Prefabs/Bridge.Prefab` root, resolve the current owner's local CID
paths before any global lookup. Treat matching `<owner>/Dependencies/<cid>.Prefab` and
`<owner>/Dependencies/<cid>.Geometry` paths as boundaries of legacy naming traversal. Preserve opaque
external Section, Piece, Render and Geometry snapshots in `<owner>/Dependencies/<cid>.<ext>`
byte-for-byte, including non-UUID serialized names. A global CID hit or a short component name
alone cannot classify these copies as private legacy components. Keep provider files unchanged.
Historical sibling `<owner>_Dependencies` folders, explicit old-layout evidence and genuine
pre-UUID components still enter the applicable migration.

The legacy naming exception requires self-check to replace reachable
pre-UUID sections reached through the canonical bridge root's CID dependency graph, plus their
derived pieces/LODs/geometry (never use section-name regexes or child-name prefixes)
with per-bridge copies named by appending "-b{uuid}" to the first space-delimited name token. Rewrite file references to new private CIDs, back up originals,
and remove old files only after no local prefab references remain. Do not mutate live prefabs; assess confirmed live load failure separately. This exception permits graph-based source selection and changed identities only for
these pre-UUID files during explicit rename migration; ordinary snapshots remain byte-identical.

<a id="self-check-unified-file-layout-and-truthful-migration-notices"></a>

## Unified file layout and truthful migration notices

```mermaid
flowchart TD
    A[Select current shared layout] --> P{Private sidecars valid and observed identities match?}
    P -->|No or uncertain| U[Keep files for retry]
    P -->|Yes| B[Back up before relocation]
    B --> C{Collision with unrelated owner?}
    C -->|Yes| D[Preserve other owner; report failed migration]
    C -->|No| E[Persist matching naming and sidecar conventions]
    E --> F[Repeat migration unchanged]
    B -->|Lock or incomplete IO| G[Restore interrupted writes and retain owner]
```

Preflight source and destination ownership for a whole layout transaction before changes.
For recognized private assets, including pairs already at the destination, require
a readable, nonzero, 32-digit hexadecimal CID. If dependency traversal recorded an
expected CID for this path, require the sidecar to match it. Do not assume every
private file has a registered handle. An inconclusive identity check leaves the
owner unfinished. Dependency snapshots retain their separate identity rules above.
For a current pair check readability and physical aliases once. When comparing different pairs,
distinguish proven conflicting content from a blocked comparison. A lock on a CID file, an
inaccessible backup or an incomplete move cannot authorize retirement. Roll back both payload
and sidecar where necessary. Preserve remaining copies if rollback fails and log the affected
paths. Report the same decision that the recovery loop executes.

After successful self-check migration or repair, an old bridge must use the same directory layout,
file naming rules, CID sidecars and dependency-copy layout as a newly generated bridge. Generation
and migration must share the layout implementation; do not maintain an old-only naming scheme or
skip layout migration merely because native component conversion already succeeded. Identity values
may differ between distinct bridges, but their naming and directory conventions must match. Preserve
the existing bridge and deck CID, UUID and geometry. Back up before relocation, handle collisions
without overwriting unrelated files, and leave a repeated migration unchanged. Retained historical
backup files belong outside the game's active asset directories, subject to shared-reference safety.

Use [asset persistence sections 6–7](persistence-spec.md#persistence-6-approved-owner-directory-layout)
for owner-local Prefabs, Geometry, Appearance, VT/mid-mips, Locales and Dependencies. Legacy sibling
dependency directories remain migration inputs. Preserve other owners on layout collisions;
native cold-load acceptance remains separate.

<a id="self-check-cold-session-idempotence-and-no-restart-loop"></a>

## Cold-session idempotence and no restart loop

```mermaid
flowchart TD
    A[Migrate published-format fixture] --> B[Persist current representation]
    B --> C[Fresh process reads current-format files]
    C --> D{Further persistent changes?}
    D -->|No| E[No repeated notice or restart]
    D -->|Yes| F[Report actual changes; restart only for actual load failure]
```

Published-format fixtures enter self-check migration, persist the complete current representation,
and then pass current-format-only runtime readers. A fresh second process must not invoke historical
adapters or depend on an in-memory conversion flag.

Persist complete successful repairs before reporting. A second cold-session inspection must read
those files without relying on `_copiedOwners`, old report state or another in-memory guard. Already
current assets remain unchanged and removed owners are absent: no repeated notice or restart.
Do not rewrite identical files and count that as another migration.

Actual migration outcomes trigger the ordinary result notice independently of restart. Persistent
bridge-file changes alone do not require restart. Only a confirmed failed live load or native registration that cannot continue normally requires the confirmation-triggered restart. Successful palette, receiver, dependency, naming and layout migration uses the ordinary result dialog.
Unknown ownership and unchanged recovery failures remain truthful diagnostics. After a partial move,
record changed and remaining paths; if the next cold round makes no further change due to an ordinary
IO limitation, do not restart again solely for that unresolved condition. Keep inspecting other
owners; disabling inspection or pretending the unfinished owner is repaired is prohibited. Required
read/write/move/delete permission denial instead follows the explicit exception above. No new persisted
self-check ledger is needed to suppress repeat notices.

<a id="self-check-self-check-result-summary"></a>

## Self-check result summary

```mermaid
flowchart TD
    A[Fresh per-run reporting state] --> B[Finalize one mutually exclusive outcome per UUID]
    B --> C{Migration, removal or persistent bridge-file changes?}
    C -->|No| D[Diagnostics only]
    C -->|Yes| E[Display nonzero localized categories in prescribed order]
    E --> F[Offer restart confirmation only for a required reload]
```

Automatic and manual self-checks report only this run's final result per bridge UUID, exactly once
in one mutually exclusive category: migrated to the latest format; removed with a complete backup;
removed with a failed or incomplete backup; or unfinished. Migration is complete only after all
required dependency, native-format, naming, layout and applicable icon work succeeds. A layout conflict or partial
migration is unfinished, even if earlier phases wrote files. Removal supersedes earlier migration;
backup-directory permission denial followed by verified deletion belongs to removed without complete backup, not
unfinished. Remaining or inaccessible selected files, incomplete enumeration and owner-scoped
repair failures with remaining files are unprocessed. Attempt repair on unresolved inputs, retain blocked owners and recover only confirmed unrepairable owners. Record actual remaining paths. No-change recovery failures alone do not mandate restart. Use deletion fallback only for backup-directory permission denial.

Show one native localized dialog containing only nonzero categories, each with its count,
in the order above. Follow [completion and restart](#self-check-completion-and-restart).
In the restart confirmation, append the warning that restarting alone cannot resolve
unfinished work only when at least one owner is unfinished. Otherwise omit the warning.
A migration or removal without a required restart uses the ordinary OK dialog.
Normal finalization must not emit a global failure or interruption
dialog. Unknown discovery scope is logged without invented owner counts. Migration text must explicitly say migrated
to the latest format (English semantics: `Migrated {0} bridges to the latest format.`). Provide all twelve supported
languages with identical count placeholders. Do not claim incomplete backups are complete or that
restarting alone repairs unfinished operations. A run with neither actual migration outcomes nor
persistent bridge-file changes shows no dialog, whether automatic or manual. Unattributable exceptions remain diagnostic records,
not a global failure popup or a fabricated successful owner outcome.

Create fresh reporting state per run; never repeat old migration/removal/incomplete totals. Retain
session-level protection against reading copied, moved or retired resources through stale cached
references. Skipped session-protected owners are not new results. Preserve completed outcomes when
another owner fails, and report partial-file failures honestly. Human native-dialog interaction
remains separate from automated lifecycle and localization checks.

<a id="self-check-6-acceptance-and-evidence"></a>

## Acceptance and evidence

For [prototype icons](#published-prototype-icons), check the
[source resolver](../../tools/LegacyIconSourceCheck/Program.cs) with native and
provider-derived sources. Include unrelated auxiliary links, a duplicate carried
link, a wrong target, both height signs and inversion modes, and the upper-deck
measurement for `Suspension02`. Check exact URI matching, missing selections,
transient failures and catalogue reuse across owners.

Exercise the [file transaction](../../tools/PortableMigrationCheck/Program.cs) with a second
copy of the same URI outside the target field. Compare every other byte, the
BOM and the CID. Include an unavailable live reference after portable repair,
a custom URI, existing inline data, a pending owner, incomplete metadata,
foreign and ambiguous roots, changed CID, concurrent edits, failed backup
and failed publication. Verify rollback and a second inspection from disk.

Check the [inspection lifecycle](../../tools/SelfCheckLifecycleCheck/Program.cs)
separately. An icon-only success counts once and leaves the owner usable.
A clean rollback permits a manual retry. Incomplete rollback must block stale
writes. Neither outcome authorizes retirement. Verify the native menu,
management card and export behavior separately in a player-started game.

Verify readiness at both early and late initialization, failed-registration cached roots, one shared
cache preparation pass, exact-CID recovery, healthy-owner supplementation, additive field/name/layout
migration and idempotence. Cover unknown ownership, unavailable optional content, failed enumeration
and owner/program/cache reads: unresolved confirmed owners attempt repair/recovery; unowned shared failures must not select every bridge for removal or cause global interruption.

Test ordinary owners and isolated directory mappings at the UUID root and below it,
including a mapped ancestor that must remain in place. Verify unchanged external bytes
after repeated inspection, export, owner edits and authorized cleanup. Include foreign
files, another UUID, file links, conflicting routes, incomplete staging and interrupted
exchange. Check owner isolation and retained evidence on failure. With two local cache
copies sharing a CID, vary which handles the native inventory exposes. Damage only the
foreign copy and verify that no recovery plan names the healthy owner. Test truncated
binary Prefab, Geometry and VT bodies with their headers and CIDs retained.

Exercise all three shared storage roots, a partial native enumeration, unavailable localization,
an exclusively locked pack copy and a successful retry. Assert zero removal plans for shared
failures. Verify independent confirmed damage still reaches recovery when one owner directory
cannot be inventoried. Check that a no-op pack update leaves concurrent exports valid.

Exercise null and throwing cached handles, transient dependency reads, a locked root CID,
failed language writes before and after conversion, a blocked naming step and retry after unlock.
Include a separate confirmed missing dependency and a proven content conflict as recovery controls.
Compare two passes over isolated current owner copies by relative path and payload/sidecar digest.
Verify a current non-UUID external snapshot survives both passes unchanged.

Inject repair failures, partial moves, backup-directory permission denial, other backup failures and
delete denial. Confirm owner containment, retained source mods/other owners, actual remaining paths
and truthful mutually exclusive results. Exercise all exception/report/cleanup boundaries, failed
logging/dialog creation and normal exit failure. Verify fresh per-run counts and all twelve locales.

Verify visible migration results with and without restart, pending results while UI bindings are
unavailable, confirmation-triggered restart, failed formatting/display after changes, duplicate
restart requests and the specific permission exception propagating through
all entry boundaries. Run two cold-session fixtures for successful migration and removal: the second
reads persisted files, makes no change and requests no restart. Cover partial change followed by a
zero-change ordinary IO failure, and fatal required read/write/move/delete permissions without restart loops. Documentation,
offline fixtures and builds are not native game acceptance. Agents must not start or close the game.


## Failed creation discovery

```mermaid
flowchart TD
    A[Exclude unresolved mappings, active creation and player deletion] --> B{Complete inventory with no current or historical Prefab evidence?}
    B -->|Yes| C[Queue silent tombstone cleanup]
    B -->|No| D{Pending root passes ordinary inspection and final layout?}
    D -->|Yes| E[Match root UUID and CID then back up and clear pending bit]
    D -->|No| F[Keep ordinary inspection outcome]
    E -->|Write blocked| G[Keep pending for retry]
```

After [owner directory recovery](#owner-directory-mappings), apply the contract's
failed-creation exception before cached-prefab discovery. Enumerate eligible owner
directories, retain existing tombstones and inspect ordinary directory contents recursively.
For a directory without a Prefab, check top-level entries matching the same UUID in
`ImportedData`, `BridgeBuilder` and `StreamingData~/VT`, including their descendants,
before treating it as an interrupted creation. Treat a lone Prefab sidecar as evidence in the owner directory too.
If the canonical root is missing, either half of a restored main, carried or
historical root pair prevents an old automatic marker from authorizing cleanup.
Recheck absence when recording a marker for a rootless remnant.
A historical Prefab, its sidecar or an unresolved candidate defers
automatic retirement so ordinary layout recovery can proceed. Apply the same distinction to
existing automatic markers before physical cleanup. Preserve explicit player consent and never
extend deletion to legacy siblings. Only a complete inventory without Prefab evidence selects
an incomplete owner. Read errors must
not be treated as an empty directory. Queue silently, preserve healthy owners, and leave physical
cleanup to the common normal-shutdown pipeline. Cover geometry-only remnants, healthy prefabs,
existing markers, absent output directories and repeat inspection in offline tests.

For a failure before the native save returns its CID, the immediate handler
can recognize its matching pending metadata, empty output or a partial text
prefix without conflicting root evidence. Preserve an unrelated or completed
root, an unknown complete document and ambiguous restored assets. Never retry
this decision on the UUID alone.

A persisted root with `Pending=1` can survive an interrupted publication. Exclude any creation
still in flight. Once registration, dependencies, native presentation, naming and layout succeed,
reopen the final root and match its UUID and CID. Back it up and clear only the pending bit by
atomic replacement. A mismatched identity or failed final write leaves the owner unfinished for
retry. Verify unchanged identities and other metadata, an interrupted final write, recovery after
a fresh load and an unchanged second inspection.
