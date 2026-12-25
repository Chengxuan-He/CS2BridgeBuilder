# Asset persistence contract

Required companion: [Persistence Spec](../specs/persistence-spec.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

## City-save isolation and writer responsibility

Every producer and writer must comply with the constitution's
[city-save isolation](../constitution.md#city-save-isolation): mod-owned data belongs only in the
[designated persistent destinations](../specs/persistence-spec.md#persistent-data-destinations),
never in city-save entities or city-save serialization. This includes identifiers, palette choices,
manager settings, feature flags, bookkeeping and recovery state, whether represented by custom
or native components, buffers or fields. Calling a native serializer does not change this boundary.

Owned native Prefab files and their embedded configuration are asset files under the approved
owner layout, not permission to copy mod-owned state into placed entities. Game-owned native
placement/simulation data remains native data; do not repurpose it to persist or reconstruct mod
state. The writer must complete the corresponding file transaction, preserve ownership and source
isolation, and propagate actual IO failures. A directory failure never permits fallback storage in
the city save. Existing owner-file self-check migration retains its scope and does not authorize
read-time cleanup or migration of city-save entities.

<a id="asset-naming-responsibilities"></a>

## Asset naming responsibilities

Apply the [naming specification](../specs/persistence-spec.md#asset-naming-and-identity)
to every bridge family. Identify the field and scope whenever a change
affects a name. Keep these responsibilities separate.

| Owner | Responsibility |
| --- | --- |
| Creation coordinator | Reserve the permanent owner UUID and assign the main and carried roles. Keep player-facing labels independent of storage and registration. |
| Prefab producer | Assign the internal `PrefabBase.name`. Distinct Prefabs intended for independent lookup must have distinct complete native `PrefabID` values at registration. Preserve shared object references and leave borrowed objects unchanged. |
| Resource producer | Supply the resource label and category for each owned output. Preserve native identity and the references to the registered asset. Distinguish the supplied label from the database-reported asset name. |
| Writer | Allocate the physical destination under the [transaction and collision rules](#persistence-transaction-and-collision-rules). Use the reserved path at registration and keep the payload paired with its CID sidecar. |
| Consumers and recovery | Follow the assigned references even when names differ. Preserve published identities. A new naming conflict grants no authority to rename or replace existing assets. |

Apply the [duplicate-name rules](../specs/persistence-spec.md#duplicate-name-rules) at each
producer, registry and file boundary. A producer using a name as its sole lookup key must
keep that name unique within the lookup scope, even when another layer permits repetition.

A display label, short hash or physical suffix cannot establish independent native identities.
Report conflicts at the layer where they occur. Preserve the original failure cause.

<a id="repository-source-input-ownership"></a>

## Source input ownership

Treat the selected road and all borrowed children as read-only, including native asset
bindings. Keep valid built-in and asset-backed references. For permanent creation,
privately clone unbound non-network prefabs by source identity, including provider-defined
Sections, Pieces, Lanes and render meshes. Preserve the [serialized graph](../specs/persistence-spec.md#persistence-owned-prefab-graph),
including references to the same component, its owning Prefab and the meaning of
collection entries. Both decks may share a private child within one bridge. Never reuse
that instance across UUIDs.
Register the private outputs before serialization. Stop publication if a required copy or
binding cannot be established. The temporary road view stays in memory. An external type
can still require its defining assembly after restart.

Follow [source input and independent output ownership](persistence-contract.md#generation-source-input-and-independent-output-ownership): accept valid other-owner copies as inputs,
without a backend provenance gate. Persist independent target-owner snapshots and preserve
all write/delete boundaries; source access never authorizes mutation of the source.

Selected networks, including the same road selected twice, are shared read-only inputs
even when they have no asset on disk. Preview and composition may edit only private
working decks. A permanent build creates fresh native bridge roots under the reserved
UUID and its optional carried-deck name. Creation, save validation, pack discovery
and manual removal share the same carried-deck naming rule in `BridgeAssetInfo`.
Transfer only private components, bind each
to its final root and redirect the carried-deck link before publishing. Neither the
selected network nor a working deck may be registered or saved. Use the same serialized
members for copying and for checking outgoing references before the first prefab write.
Native reference serialization can implicitly register any unbound prefab during a
nonrecursive save. Prevent the writer from acquiring a borrowed source, even when that
source is reachable only through a provider-defined member or render mesh.
Preserve the independent dependency snapshots described below.

At the shared prefab writer, match every new network to the exact bridge instances
created by this build. A name, a path, or a root flag alone grants no write access.
Palette edits and legacy migrations must supply distinct clones backed by the
existing owned assets. Preserve provider-defined records and aliases on these
[edit copies](../specs/persistence-spec.md#persistence-owned-prefab-graph).
An edit cannot register a new dependency. Apply the same implicit-registration
check on all paths.

<a id="runtime-materials-ownership-and-persistence"></a>

## Materials, ownership and persistence

Read the complete [material scope](reading-map.md#material-generation-contract) for appearance requirements
and program registration, [native lifecycle](#generation-native-lifecycle-and-additive-conversion)
for persisted presentation, fees and unlocks, and [source/output ownership](#generation-source-input-and-independent-output-ownership)
for independent dependency copies. [Deletion](reading-map.md#bridge-deletion) and
[self-check](reading-map.md#bridge-self-check-contract) retain their separate removal, recovery and restart responsibilities.

<a id="persistence-write-completion-before-reads"></a>

## Write completion before reads

Generated native resources must finish content initialization and synchronous native writing,
including closing the payload stream and writing the CID sidecar, before property reload,
relocation consumers or dependency traversal can read them. Asset registration alone does not
prove that a file exists. Verify the completed native path and type extension; never embed a
source URI or its extension into the generated filename stem. A failed write must stop that
owner transaction before readers/publication proceed. Do not hide ordering failures with sleeps
or retries. Tests must exercise actual native filesystem save, unload, relocation and reload,
not only an in-memory material binding.

<a id="persistence-contents"></a>

## Contents

- [Asset naming responsibilities](#asset-naming-responsibilities) and [asset naming and identity](../specs/persistence-spec.md#asset-naming-and-identity)
- [Safe owned asset filename stems](../specs/persistence-spec.md#persistence-safe-owned-asset-filename-stems)
- [Write completion before reads](persistence-contract.md#persistence-write-completion-before-reads)
- [1. Four distinct operations](persistence-contract.md#persistence-1-four-distinct-operations)
- [2. Component and resource decisions](../specs/persistence-spec.md#persistence-2-component-and-resource-decisions)
- [3. Evidence from the existing creation path](../specs/persistence-spec.md#persistence-3-evidence-from-the-existing-creation-path)
- [4. Application to movable-road conversion](../specs/persistence-spec.md#persistence-4-application-to-movable-road-conversion)
- [5. Review and acceptance](../specs/persistence-spec.md#persistence-5-review-and-acceptance)
- [Movable bridge size acceptance](../specs/persistence-spec.md#persistence-movable-bridge-size-acceptance)
- [6. Approved owner-directory layout](../specs/persistence-spec.md#persistence-6-approved-owner-directory-layout)
- [7. Legacy-to-owner-directory migration](../specs/persistence-spec.md#persistence-7-legacy-to-owner-directory-migration)
- [Bridge ZIP export](../specs/persistence-spec.md#persistence-bridge-zip-export)

This document is a normative supplement to [bridge generation contract section 17](persistence-contract.md#generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge). It defines persistence
scope for existing bridge creation and for future movable-bridge generation. It does not establish
that any unfinished movable generator has passed acceptance.

The owner-directory layout in [sections 6–7](../specs/persistence-spec.md#persistence-6-approved-owner-directory-layout) applies to creation and self-check migration.
Sibling `_Dependencies` and per-component LOD directories are legacy migration inputs.
[Section 3](../specs/persistence-spec.md#persistence-3-evidence-from-the-existing-creation-path) documents the creation and dependency paths. VT and mid-mip caches are included in the owner
folder; native cold loading and packaging with Bridge Builder enabled still require game acceptance.

<a id="persistence-1-four-distinct-operations"></a>

## Four distinct operations

A saved bridge must retain the data and references necessary for native operation. This does not
mean that every referenced resource becomes a newly generated asset.

1. **Serialize owned Prefabs.** Save generated or modified native Prefabs, their serialized component
   values and references. An embedded component is not automatically a separate asset file.
2. **Save generated resource data.** Save new or modified geometry and other genuinely changed
   resources with private identities, then reference them from owned Prefabs.
3. **Retain unchanged built-in references.** Keep original game/DLC resources as native references.
   Do not export duplicate material, texture, marking or other built-in resource files.
4. **Snapshot unchanged external dependencies.** Copy required non-built-in dependency bytes under
   the bridge owner, preserving their original CIDs and references, as required by section 17.
   These snapshots are not newly authored materials or converted resources. The mod-owned precompiled programs are the explicit reference-only exception defined below.

In this document, "do not persist a resource" means do not create a separate private copy of its
unchanged built-in contents. Its reference and any required native configuration still belong in
the saved graph. Conversely, an unchanged external material can require a dependency snapshot
without requiring material conversion or a new material identity.

<a id="persistence-self-check-routing"></a>

## Self-check routing

Follow the [self-check contract](reading-map.md#bridge-self-check-contract) for discovery, cache-relation
preparation, read failures, owner recovery, reporting and restart. No separate inspection policy
is defined here; the file layout and transaction mechanics below remain shared with generation.

<a id="native-presentation-and-manager-independence"></a>

<a id="persistence-native-presentation-and-startup-registration"></a>

## Native presentation and startup registration

Every file-only root migration must carry its persisted bridge metadata onto the replacement
root, including migrations triggered only by unlocking, icon, pack or component cleanup.
Native component cloning resets component names; an already complete source metadata field
does not remove the need to assign it on the clone. Preserve the player's name, selected-road
identities, style and creation history. A cold reread after a successful migration must require
no further metadata or missing-description writes.

The [published prototype icon upgrade](../specs/self-check-spec.md#published-prototype-icons)
is a file-only scalar edit. It does not use the shared Prefab graph writer or
create a replacement Prefab. Preserve the serialized metadata, graph, identity
sidecar and every field outside the owned root's `UIObject.m_Icon` value.
Do not generalize this write scope to other fields, dependencies or the
[shared pack icon](../specs/persistence-spec.md#catalogue-refresh-and-shared-pack-ownership).

`src/BridgeBuilder/Runtime/Catalog/BridgeNativePresentation.cs` prepares native presentation, saves native
locale data and validates existing/migrated serialized references for manager-dependent types and UI paths.
Normal creation prepares native presentation before saving and does not call that additional
existing-asset validator after successful dependency persistence.
`src/BridgeBuilder/Runtime/Catalog/BridgeAssetCatalog.cs` invokes the native presentation save path when
writing catalog metadata. These responsibilities are separate from material export.

Creation completion and explicit rename write the native language set before committing the
root metadata. A failed locale write leaves a creation pending. A failed rename must restore
the affected locale files, CID sidecars and live dictionary sources. Repeat requests for the
same label still reconcile the native entries, without rewriting matching payloads. Self-check
retains its missing-only policy for player names and descriptions, except when restoring
the exact labels affected by an [interrupted rename](../specs/persistence-spec.md#interrupted-rename).
Permission failures on
required inspection paths propagate under the [self-check contract](self-check-contract.md).

Native persisted presentation must survive mod-enabled cold loading; mod-owned programs use Bridge Builder startup registration. Required
game/DLC content remains a prerequisite. Copying an external file also does not supply a missing
runtime class or an unsupported third-party behavior.

<a id="persistence-native-material-resources"></a>

## Native material resources

The [material scope](reading-map.md#material-generation-contract) governs road/non-road routing,
prototype support, mapping, offline preparation, bounded runtime exceptions and program registration.
Persist the representation it selects under [resource decisions](../specs/persistence-spec.md#persistence-2-component-and-resource-decisions)
and [independent material ownership](#material-identity-and-independent-ownership).
The [shared MidMips source exception](../specs/material-spec.md#material-shared-immutable-midmips-source-cache)
does not relax per-owner snapshots. Report owner and complete SDK package bytes separately under
[material size reporting](material-contract.md#material-5-per-bridge-material-directory-and-mod-packaging).

<a id="persistence-empty-directories-and-ownership"></a>

## Empty directories and ownership

Create a category directory only when its first actual payload is written. No placeholder files
or empty directory skeletons. Missing optional directories are not damage; validate required
references and payloads instead. Route failed permanent creation through
[failed creation tombstones](self-check-contract.md#failed-creation-tombstones).
Keep its owner files until [verified normal shutdown](deletion-contract.md#deletion-normal-shutdown-physical-cleanup).
Successful migration may remove emptied source directories only after verification
within the confirmed owner scope. Never remove unrelated or nonempty source folders.

An asset is owned by the UUID path context even when its basename no longer contains a UUID.
Update ownership, cleanup, export, audit and source-isolation code accordingly before deployment.
Keep logs, manager state, reports, backups and preview caches outside the active bridge directory.

<a id="persistence-vt-and-packaging-boundary"></a>

## VT and packaging boundary

Generated `.VTSurface` and `.VTTexture` files use `Appearance/VT/`. Native `.MidMips`
files use `Appearance/MidMips/<cacheCID>/`. Create these directories only when needed.
The native file data source enumerates supported extensions recursively. Surface headers resolve
VT by CID; `TextureStreamingSystem` discovers mid-mip caches by the tag assigned from the cache
filename by `MidMipCacheAsset.PostCreate`. Preserve that filename, tag, payload and CID.

The native VT writer derives temporary streaming filenames from the full Surface/Texture name.
Keep owner-qualified names during that write, then relocate the generated resources before native
streaming captures file descriptors. New mid-mip caches are written directly to their final path.
Do not use native `MoveTo` within one database: it is a cross-database transfer that deletes the
source registration. The generation helper copies payload/sidecar, switches the native data-source
entry with the original CID, and restores the original on a registration failure. This is a creation
operation only; saved bridges require no manager updates or patches to resolve their resources.

The intended packaging boundary is the complete UUID directory, with required game/DLC resources
present. External non-built-in dependencies retain their byte-identical CID snapshots under
`Dependencies`. File-layout and native API inspection are not cold-load acceptance: verify loading
and packaging with Bridge Builder enabled in game before claiming that acceptance.

<a id="persistence-transaction-and-collision-rules"></a>

## Transaction and collision rules

The writer owns the complete owner-scoped transaction and its rollback outcomes.

For permanent creation in every bridge family, the shared
writer owns [permanent directory planning](../specs/persistence-spec.md#road-child-destinations).
One path tree covers the entire owner directory, both decks and every producer. Reserve payload
and sidecar together before each native resource write, the complete Prefab batch before
binding, the external closure before copying and locale destinations before publication.
Redistribute candidates until each Prefab leaf has one target and no pending claims.
Keep fixed identities and existing files protected. Preserve distinct private targets and shared
references. Plan every new Prefab destination and its sidecar before any Prefab registration.
Resolve collisions by assigning zero-based suffixes to private names and paths in original
PrefabID order. Apply the completed plan and verify asset bindings
and bound IDs against the batch and active Prefab registry before serializing the graph. A collision between
planned names alone must neither abort creation nor produce a file warning.

The writer must use the approved paths for native registration and keep each payload paired
with its own CID sidecar. An occupied planned destination or ownership conflict stops the write
before registration. Preserve existing files and report the original cause under
[creation warnings and defaults](../specs/generation-spec.md#creation-warnings-and-defaults).
This authority does not extend to renaming existing assets, replacing owner UUIDs, relocating
generated resources or resolving migration and dependency snapshot conflicts.

For palette edits, finish all backups before changing the active asset graph. A backup failure
alone must not rewrite any active file. Keep original Prefab registrations, palette data,
Surface vectors and native files available until the edit completes. If a write or refresh
fails, attempt every remaining restoration independently and report all failures together.
Keep the initial error and any required permission denial visible. Do not rewrite untouched
files during rollback.

For [ZIP export](../specs/persistence-spec.md#persistence-bridge-zip-export), register the
confirmed request before queuing its worker. An owner edit or deletion invalidates that
owner's pending archive. A world change invalidates outstanding requests. Before publishing,
compare the source inventory, file lengths and modification timestamps and serialize the
final publication with invalidation. On cancellation discard the temporary archive and
report the failed export. The inventory check can detect ordinary external edits but does
not guarantee a snapshot against third-party writers that preserve timestamps and lengths.
Use the [ordinary owner tree](../specs/self-check-spec.md#owner-directory-mappings) as
the archive source. Contain path and worker failures in the localized export result.
Stop on an inaccessible descendant or cycle. Preserve the prepared-material reader's
support for valid source mappings outside bridge owner trees.

The following rules apply to layout migrations.

1. Inventory the selected owner's files and required references; construct the full mapping before
   writing. Keep originals and CID sidecars paired. Missing required payloads/sidecars are errors.
2. Check that all resolved absolute paths remain in the intended source/target scope. Preflight
   flattened filename collisions, including two old folders mapping to the same short basename.
3. If already at the target path, do nothing. An existing destination may only be reused after
   proving identical payload bytes and identical CID sidecar bytes. Different bytes or identities
   stop this owner's layout migration and report the conflict; do not overwrite or invent suffixes.
4. Back up every affected original file and sidecar before moving anything. Backups contain originals
   only, outside the active asset tree. Retain source bytes for rollback until the transaction succeeds.
5. Move without reserializing payloads, reallocating CIDs or rewriting references. Verify target
   bytes/identity and all mapped reference resolutions. Remove old duplicates only after verified
   identity and backup. On failure restore affected paths; report any incomplete rollback explicitly.
   Self-check failure handling follows the [self-check contract](reading-map.md#bridge-self-check-contract).
6. Remove verified empty old owner directories. Re-running migration must be a no-op. Unknown
   files stay in place for review; their presence must not trigger blanket deletion.
7. Inspection lifecycle, stale cached reads, recovery outcomes and restart follow the
   [self-check contract](reading-map.md#bridge-self-check-contract). A layout transaction does not rebuild a bridge.

<a id="persistence-required-implementation-review-and-acceptance"></a>

## Required implementation review and acceptance

Whenever the layout changes, update all producers and consumers together: Prefab/geometry/
material/texture/locale writers, dependency writer and exclusions, output ownership isolation, disk audit,
legacy-name handling, file-layout migration, pending-creation cleanup, UUID deletion/backup, and
pack/export discovery. Disk filename and internal Prefab name must be allowed to differ.

Verify migrations from both the old per-Prefab layout and the grouped-LOD layout, already-migrated
inputs, identical and conflicting destinations, missing sidecars, rollback after partial IO failure,
unknown types, dependency Prefabs with unrelated internal names, and preservation of other owners.
Then verify native cold loading and packaging with Bridge Builder enabled. Keep documentation approval,
implementation, deployment and game acceptance as separate statuses.

<a id="persistence-shared-implementation-responsibilities"></a>

## Shared implementation responsibilities

- `BridgePrefabPersistence` and `BridgeAssetInfo` share category/short-name rules across Prefabs,
  geometry, paint resources, locales, movable material finalization and file-only migration.
- `BridgeAssetLayout` handles old per-component/grouped LOD folders, ordinary appearance files,
  VT, mid-mip caches and dependency directories. Complete payload/CID pairs are preflighted and
  backed up; identical pairs may be reused. Conflicts preserve healthy bridges. Partial moves
  roll back, and successful reruns do nothing. Internal names and native references are unchanged.

- Normal root lookup accepts only `Prefabs/Bridge.Prefab`. Self-check alone discovers the legacy UUID
  filename and interprets historical dependency layouts before migrating to the current layout. Legacy-name migration recognizes short-named
  owned geometry, avoiding unnecessary new identities after layout migration.
- For a current root under `<UUID>/Prefabs/Bridge.Prefab`, stop legacy name traversal at
  its exact `<UUID>/Dependencies/<CID>.Prefab` and `.Geometry` copies before a global lookup
  can select a different source. External Section, Piece and Render names can be free of
  bridge UUIDs in either binary or text serialization. Preserve their names, bytes, sidecars
  and incoming references. Historical layouts, including `<UUID>_Dependencies`, retain the
  [legacy naming exception](../specs/self-check-spec.md#self-check-legacy-naming-migration-exception).
  Finish all legacy backups before writing. If a later write or retirement fails, restore
  affected references and retired payloads, remove only newly created copies and propagate
  required permission failures after attempting all restorations.
Recorded automation and native inspection limits are retained in [layout verification evidence](../archive/audits/persistence-implementation-records.md#layout-verification-scope).

<a id="generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge"></a>

## Persist external dependencies as identical-CID copies owned by each bridge

The existing bridge persistence workflow must also preserve its external asset dependencies locally.
A bridge saved in `ImportedData` can be deserialized before a subscribed asset pack becomes available.
A nonempty CID in a valid bridge file does not make that dependency available at that earlier phase.
Persist the required external files alongside the bridge instead of relying solely on the later
registration of the subscribed source.

<a id="generation-persistence-scope-generated-data-references-and-dependency-snapshots"></a>

## Persistence scope: generated data, references and dependency snapshots

Apply the [four operations](#persistence-1-four-distinct-operations) and
[component/resource decisions](../specs/persistence-spec.md#persistence-2-component-and-resource-decisions)
to fixed and movable generation. A changed native representation requires a private identity;
unchanged external dependencies retain original bytes and CIDs under the graph-copy contract below.
The [mod program boundary](#native-shader-payload-and-registration-recipe) is the explicit reference-only exception.
These obligations do not permit saving preview-only state or omitting required native references.

<a id="generation-copy-the-serialized-dependency-graph-without-changing-asset-identity"></a>

## Copy the serialized dependency graph without changing asset identity

- Start with all persisted prefabs belonging to the bridge, including both decks and derived assets.
  Recursively follow serialized external CID references through non-built-in dependencies until each
  branch reaches a built-in asset or an asset with no further serialized dependencies. Include the
  necessary non-prefab dependencies, such as external geometry and materials; copying only the first
  external prefab is insufficient.
- Identify built-in assets from the game's asset provenance, not from names or apparent similarity.
  Built-in resource-map `UnityGUID` references are terminal. Do not copy or modify original game/DLC
  assets. Already-persisted assets owned by this bridge are traversed without making a redundant copy.
- Read original asset bytes, including entries inside source packages. Copy those bytes unchanged and
  retain the original CID in the `.cid` sidecar. Do not reserialize the prefab, change its name, replace
  its CID, or rewrite its references. Do not mutate, move or delete the source asset.
- This rule concerns unchanged dependency snapshots. Newly generated or geometrically modified
  bridge assets retain their own identities under the existing generation rules. It does not permit
  a modified asset to impersonate its donor by reusing the donor's CID. The shared references required
  by [section 15](../specs/generation-spec.md#generation-15-bridge-lighting-is-copied-from-the-archetype-as-behavior) remain unchanged; this rule supplies local copies of their non-built-in targets.

<a id="generation-deduplicate-within-a-bridge-never-across-bridges"></a>

## Deduplicate within a bridge, never across bridges

The dependency writer owns the [snapshot naming rules](../specs/persistence-spec.md#dependency-snapshot-names)
for each bridge's `Dependencies` directory. Keep the source CID, bytes and native cache
tag intact. Never fabricate empty cache data.
Traverse Surface-to-MidMips dependencies through the cache's native primary and duplicate Surface
CID memberships, including current-owner snapshots when the source package is absent. The same
resource validity and destination conflict checks apply before copying these caches.

[Shared source requirements](../specs/material-spec.md#material-shared-immutable-midmips-source-cache) permit a read-only packaged cache at
`~Materials/Shared/MidMips/<cacheCID>/TS512_MB3.MidMips` with its CID sidecar and define the separate retained paint-package boundary.
These narrow source exceptions do not allow general cross-style texture sharing. Each owner still copies only its required native cache
dependencies independently; the source exception does not permit shared generated-owner files,
general cross-style texture storage or additional runtime baking.

Use a visited-CID set for each bridge traversal. Multiple references to the same CID within one bridge
produce one copy, including when a dependency is reachable through several paths. Traversal must
terminate even if a future dependency graph contains a cycle; do not assume every source graph is a
DAG. Separate bridges must each retain their own physical copy of a shared external CID, in their own
UUID directory. A global deduplication cache must not eliminate those per-bridge copies.

The unchanged source and the per-bridge copies deliberately share a CID. Equality of CID alone is not
proof of equality of content: if an existing destination has different bytes for that CID, report the
conflict and fail persistence rather than silently overwriting it. Preserve all required references;
an unavailable dependency is an explicit persistence failure, not permission to omit a section,
sub-object, light, material or other dependency. Do not report successful bridge creation until the
required copies have been saved and verified.

A loose asset registration locates a candidate. Verify the current file and its
sidecar against the required kind and CID before relying on that identity. A stale
registration cannot authorize copying the new contents under the old CID. Preserve
native access to built-in and packaged resources. For a missing or incomplete identity
on a local dependency copy, follow the [sidecar repair rules](../specs/self-check-spec.md#self-check-each-confirmed-owner).

During inspection, read the exact owner snapshot first. When a source cannot be read,
try remaining distinct recorded, prepared and native handles for the same CID, including
virtual texture headers. If native lookup exposes only a shadowing registration, probe
exact CID filenames in the already collected path inventories of other readable owners.
Do not build an additional index or rescan directories. A lock on an earlier source must
not hide a readable later one.
Required permission denials propagate immediately. A readable alternative cannot bypass
verification of any existing destination. If source or destination IO still prevents
verification, mark the inspection unfinished and preserve the owner for retry. Confirmed
missing dependencies and conflicting bytes or identities retain the
[owner recovery rules](self-check-contract.md#self-check-3-additive-migration-and-owner-scoped-recovery).

For a newly generated bridge, successful completion of this creation call's normal native
persistence establishes its dependency guarantee. Proceed to native publication without a
second independence/dependency traversal or global cache re-indexing of that same output.
Keep required write-completion, byte/CID conflict and copy checks inside persistence; failure or
exception must prevent publication. This is not cross-owner or cross-run trust. Existing-asset
loading, migration and post-load self-check retain their independent inspection requirements.

<a id="generation-ownership-self-check-and-acceptance"></a>

## Ownership, self-check and acceptance

Ownership of these copies comes from the exact bridge UUID directory, not the copied prefab's original
name or CID. Intentional identical-CID snapshots are distinct from unintended identity collisions;
inspection follows the [self-check contract](reading-map.md#bridge-self-check-contract).

Back up and retire dependency copies with their owning bridge. For explicit player deletion, follow [the shared owner lifecycle](deletion-contract.md#deletion-normal-shutdown-physical-cleanup). Ownership-scoped maintenance and
cleanup tools must include the dependency directories, including partial files from interrupted saves.

Dependency copying is a file persistence operation. Do not add live integrity inspection,
reference repair, quarantine or registration rejection to that operation. The separate post-load
self-check follows the [self-check contract](reading-map.md#bridge-self-check-contract). Resolving an asset identifier
to its original data stream for copying is distinct from inspecting a live prefab for damage.

Verification must cover recursive text/binary references, stopping at built-in assets, byte and CID
preservation, per-bridge deduplication, independent copies across bridges, cycle termination, explicit
failure on missing/conflicting sources, and owner-scoped cleanup. Cold-start and old-save acceptance
remain required to establish that the game discovers and resolves the copies before network
initialization. File equality, a DAG check or a successful build alone does not establish that timing.

<a id="generation-18-bridge-asset-file-ownership-is-determined-only-by-buuid-text"></a>

## Asset file ownership

Determine ownership from the asset path relative to its designated asset root. Ignore
UUIDs in the root itself and in its ancestors, including a redirected parent or a user
profile directory. A bridge asset file belongs to Bridge Builder if that relative path
contains `b{uuid}`. For one bridge, use literal substring matching with the fixed bridge UUID.
For all bridge assets, use the unanchored regex
`b[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}`.
Do not require token boundaries, exact filenames, metadata, components, registration,
CID contents, hashes, dependency graphs or successful deserialization to establish ownership.
A matching ancestor directory owns its local subtree, including empty directories and
CID-named dependency copies. A redirect does not extend this rule to the external target.
Apply the [self-check boundary](../specs/self-check-spec.md#owner-directory-mappings)
before consuming redirected owner contents. Apply these rules to every bridge asset read,
write, move or deletion, including startup recovery, management, generation and maintenance.

Keep operation scope restricted to intended asset roots; paths outside those roots and
unsafe destinations are not authorized by an incidental match. Path containment and IO
errors are operational safeguards, not additional asset ownership criteria. Native SDK
asset location information may locate bytes but must not classify ownership. Reading
external source assets for dependency copying does not make those sources bridge-owned.
The shared UI asset pack and non-asset settings/logs are not individual bridge assets.

Metadata may be read or written as payload (for example, display names and creation style IDs), but
its presence, absence or values never establish or revoke file ownership. [Section 19](persistence-contract.md#generation-19-independent-native-persistence-and-additive-legacy-conversion) governs
field-by-field migration, including native payloads and file layout; [section 17](persistence-contract.md#generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge)'s dependency-copy
operation alone does not rewrite source metadata. For deployment cleanup, [section 13](development-contract.md#generation-13-deploy-coherent-increments-and-preserve-healthy-assets) selects the
affected style IDs and bridge UUIDs first; this section then determines the files owned by those
UUIDs. Move selected files/directories as whole units with collision-free backup names. Do not
inspect contents, hashes or tree snapshots to establish ownership. Report real move failures.

<a id="generation-uuid-reservation-and-mapped-directories"></a>

## UUID reservation and mapped directories

Generate a new UUID after every occupied identity or native directory-name collision, with no
attempt limit. Keep the atomic OS directory claim: an already-existing directory/file retries,
whereas real permission, IO or native errors terminate allocation with their actual diagnostics.
Do not describe collisions as allocation exhaustion. Preserve dedicated mappings outside
the bridge tree, including the game profile, `ImportedData` and deletion ledger, under
the [portability rules](../specs/cross-environment-spec.md#always-applicable-portability-requirements).
Self-check handles the UUID directory and all internal directory mappings before ordinary
consumers use that owner. Its [mapping recovery](../specs/self-check-spec.md#owner-directory-mappings)
preserves external originals and publishes independent local contents under the same UUID.
Defer unresolved owners. Writers, exporters and recovery operations must respect those
exclusions and may never claim the former targets. Deletion consent records retain their
non-link format checks. See [deletion](reading-map.md#bridge-deletion) for consent and timing.

<a id="generation-source-input-and-independent-output-ownership"></a>

## Source input and independent output ownership

Source provenance is not a backend admission gate. Generation, preview, dependency
copying and recovery may read a valid resource from another generated bridge,
including an identical-CID snapshot. Do not reject, filter or skip a source solely
because its name/path contains another bridge UUID or because it is not built-in.
Continue checking actual resource existence, native handles, schemas, content needed
by measured recipes and IO outcomes. Resolve exact references without global scans.

Reading a source does not transfer ownership. Persist every required non-built-in
dependency into the target owner's independent snapshot before reporting success;
a readable foreign copy alone does not establish target-owner independence. Do not
mutate, move, retire or delete another owner's input. Keep destination containment,
UUID claims, conflict detection and deletion boundaries. Owner-local cache metadata
must point to the target's completed copies, not permanent foreign paths. For deleted
resources follow [the shared owner lifecycle](deletion-contract.md#deletion-normal-shutdown-physical-cleanup).

<a id="generation-19-independent-native-persistence-and-additive-legacy-conversion"></a>

## Independent native persistence and additive legacy conversion

Here, independent persistence means each bridge owns its required snapshots and does not borrow another generated bridge’s private data. It does not require operation with Bridge Builder disabled or uninstalled.

<a id="manager-independence-and-additive-conversion"></a>

<a id="generation-native-lifecycle-and-additive-conversion"></a>

## Native lifecycle and additive conversion

Generated bridges must cold-load and operate with Bridge Builder enabled. Disabling, unsubscribing from or uninstalling Bridge Builder is not a supported-operation acceptance requirement. Bridge Builder may restore mod-owned precompiled program registration at startup; no per-frame transform or renderer synchronization service is authorized. Required game/DLC content remains a prerequisite, and external snapshots follow [section 17](persistence-contract.md#generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge). Verify a cold start and existing save with Bridge Builder enabled; warm-session caches are not evidence.

Persist native Unlockable AND/OR conditions, unchanged native fees, LocaleAsset names and thumbnails. Do not substitute runtime unlocking, price overrides, mod-only localization or a custom UI host for these native payloads. The double-deck railway seam remains an unresolved compatibility limitation. [Section 16](../specs/generation-spec.md#generation-16-preserve-native-construction-and-upkeep-pricing) prohibits fee rewrites and pricing-only copies; preserve donors, shared component fees and byte-identical external dependencies with original CIDs.

Normal persistence readers and writers use only the current Bridge Builder representation.
Old-version interpretation and transformation are confined to self-check migration. Current game
and third-party source serialization formats remain supported input domains; they are not old
Bridge Builder release adapters.

Self-check and legacy conversion follow the [self-check contract](reading-map.md#bridge-self-check-contract).

<a id="generation-permanent-creation-identity"></a>

## Permanent creation identity

Create, Create and Build, and the settings export action share the same allocator.
Check loaded prefab owners, export state, the canonical user asset registration,
pending creation or removal, retired session identities and the
[owner marker and outside ledger](../specs/deletion-spec.md#deletion-confirmation-and-durable-intent).
Check immediate entries in `ImportedData`, `BridgeBuilder` and `StreamingData~/VT`
for owner residue. The claimed directory remains the owner boundary during generation
and asynchronous publication. Test collisions with `dotnet run --project tools/UuidReservationCheck`.

All permanent creation entry points use [atomic UUID reservation](#generation-uuid-reservation-and-mapped-directories)
before writing bridge assets. In-flight owners, pending removal, incomplete files and older layouts
all count as occupied. Failed attempts preserve existing assets and never schedule cleanup of the colliding owner.

For confirmed player requests, follow [Bridge deletion](reading-map.md#bridge-deletion).

<a id="material-identity-and-independent-ownership"></a>

## Identity and independent ownership

Whenever a required material can be reused in full, reference it directly. Do not create a
clone, replacement identity, baked equivalent or duplicate texture. A supported-type composition plan
may resolve an unchanged region to an original material without baking only when its mapping
and all-LOD marking content satisfy [sections 2–3](../specs/material-spec.md#material-2-preserve-source-resolution-and-pattern-scale). Unsupported types bypass
prototype composition and use compatible originals or [section 4](../specs/material-spec.md#material-4-persist-constant-reusable-materials-before-runtime)'s corresponding road replacement. Sharing textures while changing a descriptor is a
conversion, not full reuse.

Keep built-in resources as original native references. Snapshot external resources, including
ordinary Bridge Builder resources but excluding its mod-owned precompiled program graphs, byte-for-byte with their original CIDs under each current bridge owner.
Copy all required non-built-in texture, VT and mip dependencies. Reuse complete
current-owner copies. A valid [foreign input](#generation-source-input-and-independent-output-ownership)
may supply the bytes for a missing snapshot. Never modify the source, rely on its
continued availability or read deleted resources.

Self-check supplementation and recovery follow the [self-check contract](reading-map.md#bridge-self-check-contract).
Copying assets does not supply a missing third-party shader or runtime class.

<a id="material-packaging-and-source-resolution-part-2"></a>

## Installed source ownership

Related requirements: [Material Contract](material-contract.md#material-packaging-and-source-resolution), [Material Contract](material-contract.md#material-packaging-and-source-resolution-part-3).

Resolve the installed source directory relative to the loaded mod's installation location, never
a developer path, current working directory or another generated bridge. Treat it as read-only.
Copy required external resources into the new bridge's independent dependency snapshot under
the existing persistence policy; deleting a bridge must never delete packaged source materials.

<a id="movable-11-persistence-failures-and-compatibility"></a>

## Persistence, failures and compatibility

Movable output follows the same [four persistence operations](#persistence-1-four-distinct-operations),
[resource decisions](../specs/persistence-spec.md#persistence-2-component-and-resource-decisions),
[selected-road conversion requirements](../specs/persistence-spec.md#persistence-4-application-to-movable-road-conversion)
and [source/output ownership](#generation-source-input-and-independent-output-ownership).
These scopes retain skinning, LOD, bounds, skeleton and attachment persistence, private identities
for changed resources, unchanged source roads/DLC assets and the exclusion of preview-only state.

<a id="movable-runtime-runtime-invariants-part-10"></a>

## Mod-enabled native lifecycle

Follow [native lifecycle and additive conversion](#generation-native-lifecycle-and-additive-conversion)
and [the self-check contract](reading-map.md#bridge-self-check-contract). Additive migration preserves
root/deck CID, UUID, version and geometry. Saved Prefabs must not require a BridgeBuilder component
or custom UI host; the mod program registrar remains the explicit runtime dependency.
Deployment recovery remains limited to demonstrated incompatibility under
[the deployment contract](development-contract.md#generation-13-deploy-coherent-increments-and-preserve-healthy-assets).

<a id="native-shader-payload-and-registration-recipe"></a>

## Mod program reference persistence boundary

The bridge writer saves the stable logical-family/full-integer-queue template hash and the ordinary integer Surface queue property referencing mod-owned precompiled variants; it must not save, copy, relocate or export a custom shader program, native graph bundle, program CID or registration recipe under an owner. This is an explicit exception to external-dependency snapshots for the mod-owned programs authorized by the [custom shader table](../specs/custom-shader-spec.md#custom-shader-table), not a waiver for ordinary source materials, textures, VT or mip dependencies.

The mod registry owns packaged program loading and in-memory lifetime. Cross-owner Surface copies preserve the stable reference and ordinary appearance dependencies without copying program bytes. Preview uses the same mod programs with private temporary drawing state, not a preview program FileAsset.

Old owner-program protocols have no compatibility adapter. Self-check alone identifies affected owners and applies [obsolete custom-program retirement](self-check-contract.md#self-check-obsolete-custom-program-retirement). Do not restore old hashes, convert old containers or substitute current program references into an old bridge. Healthy noncustom bridges retain existing compatibility and ownership guarantees.


## Native asset pack membership

- The shared persistent `AssetPackPrefab` is named `BridgeBuilder Native Asset Pack`, with
  localized asset title `BridgeBuilder` and a dedicated blue-bordered pack icon. The
  toolbar keeps its separate, tightly cropped white mask. Existing pack UIObject
  icon references are updated in place without reinitializing network entities.
  The pack is saved and
  registered before a newly created bridge references it.
- Every generated permanent NetGeometryPrefab receives exactly that AssetPackItem.
  Preview graphs never enter this persistence path. Prototype dependencies and
  ContentPrerequisite components are unchanged.
- On catalogue refresh, mirror `AssetPackItem.LateInitialize` only for loaded writable
  networks matching [the exact owner or carried-deck identity](../specs/persistence-spec.md#catalogue-refresh-and-shared-pack-ownership).
  Update only the live entity's `AssetPackElement` buffer. Creation and backed-up self-check
  persist the component. Never serialize or reinitialize networks during refresh. Preserve
  unregistered UUID-looking names, source roads, archetypes, saves and mod caches.

## Legacy custom-program compatibility exception

The [constitution's scoped compatibility exception](../constitution.md#backward-and-cross-environment-compatibility)
and [self-check retirement](../contracts/self-check-contract.md#self-check-obsolete-custom-program-retirement)
govern legacy custom programs. Current writer obligations follow the
[program persistence boundary](../contracts/persistence-contract.md#native-shader-payload-and-registration-recipe).
