# Persistence Spec

Required companion: [Persistence Contract](../contracts/persistence-contract.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](../contracts/reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

## Persistent data destinations

Apply [city-save isolation](../constitution.md#city-save-isolation) to every persistent Bridge Builder
value. Store data only at its existing designated destination; no city-save entity, native component,
buffer or serialized save field may carry mod-owned state, even as a duplicate, cache or fallback.

| Data responsibility | Existing destination and governing requirements |
| --- | --- |
| Generated bridge Prefabs, geometry, appearance, locales and dependency snapshots | The [approved owner directory](#persistence-6-approved-owner-directory-layout), rooted at game-derived `ImportedData/b{uuid}/`; retain the prescribed categories, CIDs and source isolation |
| Committed asset colors and Reset state | Native owner Prefab and derived owned appearance files under [generated asset colors](#generated-asset-colors); never placed-entity palette storage |
| Operational settings and export state | Existing files in the game-derived mod data directory under [operational configuration](#operational-configuration); configuration stays JSON and export-state records keep their existing schema |
| Confirmed deletion intent | The [owner marker, external deletion ledger and root identity evidence](deletion-spec.md#deletion-confirmation-and-durable-intent). Keep the ledger and evidence outside every target directory and all records outside city saves. |
| Uncommitted locale edits | A short-lived [rename journal](#interrupted-rename) in the game-derived mod data directory, outside the bridge, ZIP and city save |
| Logs, diagnostics and backups | Their existing separate operational destinations, outside the active bridge owner directory; backup contents remain original files only |
| Precompiled material programs | The installed mod package, with the existing [reference-only owner boundary](../contracts/persistence-contract.md#native-shader-payload-and-registration-recipe) |

The rename journal is recovery data for an individual operation. It must never be used as
a catalogue of bridges. Transient preview and operation state is not serialized into city saves.
Native game placement and simulation state keeps its original meaning and does not become a
mod-state persistence mechanism. Tests distinguish native asset-file serialization from city-save
serialization and verify that mod state is absent from the latter. No automatic cleanup, conversion
or repair of existing city-save entities is authorized by this storage requirement.

## Interrupted rename

For a new native locale, reserve its identity in the user data source. Check its
owner and registration before writing. Publish its sidecar and the fully encoded v1
payload using flushed sibling temporary files. Never truncate a final locale path
or overwrite a competing payload. Register the completed file with the reserved CID,
read its language back and notify listeners only after the entire language set succeeds.
Roll back only files and registrations created by this attempt. After interruption
an isolated CID can precede its payload. Preserve existing unregistered dictionaries.

For an existing locale, verify its language ID and CID against the registered asset before
writing. Encode the complete native v1 header, strings and index counts in memory. Flush a
sibling temporary file and atomically replace the payload while retaining its sidecar.
Reload through the native reader before notifying listeners. On failure restore the original
bytes before reloading dictionaries. The journal coordinates different languages and the
metadata commit across interruptions. Atomic replacement protects each individual file.

An explicit name change prepares all locale edits and checks the physical ownership of
the files and CID sidecars before saving. Before the first write, atomically publish
`ModsData/BridgeBuilder/RenamePending/<owner>.bin` for that bridge. The record contains
the version tag, UUID, creation time, root CID, old and requested labels, and the previous
labels keyed by locale and native name key. No path is taken from the record.

The root metadata replacement commits the change. A successful commit or complete
rollback clears the record. On restart, self-check only rolls back a label if the root
identity and previous display name still match and that label still equals the interrupted
request. Keep other translations, unrelated entries and index counts. A committed or
reinstalled root must never be renamed by a stale record. A failed recovery keeps the
record for retry. Before a second rename can publish its own record, recover any
pending edits against the current root. Flush the journal before publishing it.
Renaming preserves existing nonempty descriptions. Repeating a completed recovery
writes no locale data.

## Operational configuration

```mermaid
flowchart TD
A[Startup self-check] --> B{JSON settings already exist?}
B -->|Yes| C[Preserve existing JSON]
B -->|No| D{Published INI present?}
D -->|Yes| E[Migrate values atomically while preserving INI]
D -->|No| F[Leave settings absent]
C --> G{Usable JSON object?}
E --> G
G -->|Yes| V[Apply configured values within supported ranges]
G -->|Invalid or unreadable| P[Keep the file and use defaults in memory]
F --> D2[Use defaults in memory]
```

Store `settings.json` under the game-derived mod data directory. Startup self-check
migrates published `settings.ini` values before subsequent world loading reads settings.
Preserve the original INI, existing JSON and the published parsing and range rules.
Keep the previous file on an atomic write failure. Normal loading reads only JSON.
An absent file uses defaults in memory. If the file is empty, null, malformed or
unreadable, contain the error at the reader, preserve the file and continue world
initialization with in-memory defaults. Settings changes alone do not alter bridge
assets or trigger the bridge-repair restart notice.

```mermaid
flowchart TD
A[Read export state for a request] --> B{File absent or all records valid?}
B -->|No| C{Operation}
C -->|Create| D{Actual file access failure?}
D -->|Yes| L[Issue one file warning before allocating a UUID]
D -->|No| M[Use registered bridges and reserved directories without editing invalid history]
C -->|Settings single removal| T[Report state failure before confirmation]
C -->|Refresh| E[Use registered bridge identities and scan Road Builder independently]
B -->|Yes| F[Use the validated records or start with no records for an absent file]
F -->|Refresh| G[Combine with registered identities and scan Road Builder]
F -->|State changed| H[Write and flush a temporary sibling]
H --> I{Original file unchanged or still absent?}
I -->|Yes| J[Publish atomically]
I -->|No| K[Preserve existing state and log the failure]
H -->|IO failure| K
J -->|IO failure| K
```

Keep `export-state.tsv` in its current schema. Read the whole file before accepting
any records. Reject an empty file, an invalid header, incomplete rows, duplicate names
or invalid timestamps. Never replace an unreadable history with an empty or partial
one. A refresh can still use registered bridges and discover Road Builder roads.
Malformed advisory history produces a silent warning during creation. Use loaded
identities and reserved directories without writing that history. An actual read failure
ends creation before allocation and triggers the localized file warning. The settings
action that identifies one bridge by its decks and style also reports a state read
failure before confirmation. When saving changes, compare the original bytes again
before replacement. If the file was absent, publish without overwriting a file that
appeared in the meantime. Log later state or diagnostics write failures separately.
They cannot undo a committed bridge.

<a id="persistence-safe-owned-asset-filename-stems"></a>

## Safe owned asset filename stems

After removing one owner token, replace each Windows-invalid filename character
(`<>:"/\|?*` and control characters U+0000 through U+001F), and every period in
the filename stem, with `_`. Preserve other characters and append the real native
extension separately. For example, `RB_Empty_Section_2.5` becomes
`RB_Empty_Section_2_5.Prefab`. Internal Prefab names and CIDs remain unchanged.

Creation, generated-resource relocation and backed-up file-only migration share
`BridgeAssetInfo.FileStem`. Collision checks still apply: never overwrite a
different payload or CID. External dependency snapshots remain byte-identical and use the dependency layout
in [sections 3](persistence-spec.md#persistence-3-evidence-from-the-existing-creation-path) and 7; stem sanitization does not rename their payloads. Native mid-mip tag filenames remain unchanged. Extensions
and paired `.cid` suffixes are not part of the stem replacement.

<a id="persistence-2-component-and-resource-decisions"></a>

## Component and resource decisions

| Part or data | Required saved representation | What must not be saved or duplicated |
| --- | --- | --- |
| Generated main road and modified auxiliary deck | Native Prefabs in the owned save plan, with serialized network configuration and references | Do not overwrite the selected road or depend on another owner's unsnapshotted files |
| Generated or modified sections, pieces, objects and render Prefabs | Save each owned node that actually needs saving; remap references to those nodes | Do not clone every source section, piece or lane merely because its type appears in the graph |
| Derived tower, cable, deck or other mesh geometry | Save generated `Geometry` data and reference it from the corresponding render Prefab | Do not treat a temporary Unity mesh as an exported geometry asset |
| LODs and bounds | Save required generated LOD geometry and native LOD references, counts and bounds with their owners | Do not assume a highest-detail mesh alone represents all LODs; unchanged referenced LOD resources follow provenance rules |
| Native network rules, transforms, sub-objects and lane configuration | Serialize required values and references inside their owning Prefabs | Do not invent one asset file per component, transform or scalar field |
| Unchanged original `surfaceAssets`, materials and textures | Keep built-in references; snapshot non-built-in dependencies when required | Do not create new surfaces or textures solely because their geometry has changed |
| Mod-owned precompiled shader programs | Persist stable program-family/queue references in Surfaces; the installed mod supplies programs | No owner program bundle, FileAsset, CID, registration recipe or export entry; no runtime compiler |
| Marking and decal source resources | Keep original references and required lane/decal configuration; apply external snapshot rules where applicable | Do not automatically export new marking textures or material libraries |
| New moving marking geometry or placement | Save genuinely generated geometry and native attachment/bone configuration, if that representation is needed | Do not confuse a moving representation with a requirement to duplicate its source material or texture |
| Native skeleton, skinning and animation configuration | For a movable generator, save newly generated geometry channels and required native configuration/references in their actual owning asset formats | Do not invent a standalone skeleton or animation file when the native representation is embedded; unchanged built-in animation resources remain references |
| Lights, barriers, props and attachments | Save changed placement/parenting in owned Prefabs; save a private asset only when the asset itself changes or must be materialized from runtime-only data | Do not duplicate all unchanged source props, effects or their textures |
| Native fees and unlocks | Preserve required native components and generated native nodes according to the existing economy contract | Do not add price-only copies, custom movement charges or manager callbacks |
| Display name and description | Save native locale data through the existing presentation path | Do not depend on a Bridge Builder localization callback after loading |
| Prototype thumbnail/icon | Preserve the usable native icon reference under existing presentation rules | Do not blindly export built-in icon textures or retain a manager-only UI URI |
| Unchanged external Prefab, material, geometry or texture dependency | Copy the original payload bytes and write the source CID in the owner's sidecar | Do not reserialize, rename internally, assign a new CID or rewrite references for an unchanged snapshot |
| Asset already saved under this bridge's ownership | Reuse it and traverse its supported serialized dependencies | Do not create a second redundant dependency snapshot of the owned asset |
| Native asset pack membership | Persist the generated network's `AssetPackItem` at creation or during backed-up self-check migration | A catalogue refresh must never serialize a network, its source road or any referenced Prefab |
| Preview objects, ECS staging entities, temporary meshes/materials, property blocks and texture leases | No permanent bridge asset; dispose through the existing temporary lifecycle | Do not serialize preview-only shader state or treat cached objects as cold-start dependencies |
| Logs, audit reports and manager settings | Separate operational/documentation storage when needed | Do not make them prerequisites for native bridge animation or network operation |

The decision is based on modification, provenance and native serialization, not the resource's name,
bridge style or nominal component type. A required external dependency must not be omitted merely
because the corresponding built-in resource category normally remains a reference.

#### Catalogue refresh and shared pack ownership

```mermaid
flowchart TD
    A[Exact registered bridge or carried deck] --> B{Writable owner path, CID and live instance agree?}
    B -->|No| C[Leave the network unchanged]
    B -->|Yes| D{Authorized native pack available?}
    D -->|No| C
    D -->|Yes| E[Update only the registered network entity's AssetPackElement buffer]
```

Resolve the exact bridge UUID and its `_Lower` and `_Upper` names to their own root. Accept
`Prefabs/Bridge.Prefab`, `Prefabs/Lower.Prefab` and `Prefabs/Upper.Prefab` under that owner.
Historical network files retain the full registered name as their filename under the owner
or exact network-name directory. A UUID substring, another owner's folder and a dependency
snapshot never grant network membership writes. Keep live Prefab components unchanged during
refresh so self-check can still identify missing permanent membership.

The shared icon has a separate write scope. Maintain the canonical `BridgeBuilder Native Asset Pack`
and its matching `<CID>.Prefab` copies directly under `<owner>/Dependencies` or the earlier
`<owner>_Dependencies` directory. Confirm the native pack type, serialized name and sidecar CID
before updating icons. Preserve the existing backup, rollback and export invalidation protocol.
An unrelated same-name pack cannot authorize a write or a replacement registration.

<a id="persistence-3-evidence-from-the-existing-creation-path"></a>

## Creation-path persistence requirements

Immediately after native save, capture each generated network root's role, CID
and SHA-256 of the nonempty Prefab. Retain the main root's pending metadata.
The carried network may be Lower or Upper. Establish the role when saving the deck.
Preserve the file checks across the asynchronous native pass and any later retirement
retry, since those reads can observe changed files. At commit, hold the matching main
sidecar and both matching carried files open through metadata replacement.
Check the original main payload again inside the metadata commit after locale
notifications. A changed reference can preserve both the CID and the pending
metadata. Changed bytes or identity leave the bridge unpublished. Do not rescan the dependency graph or persist
the temporary digest. A single deck has no auxiliary file requirement.
Count success and refresh the creation menu only after the metadata commit. An actual I/O failure
at this boundary follows the [creation warning policy](generation-spec.md#creation-warnings-and-defaults).

Hide an uncommitted bridge for the session even when writing its retirement marker fails.
Retry transient failures for a saved root only while the pending recipe, root CIDs
and original payloads still identify this creation. A replacement or an unverified identity grants no permission to delete.
Keep map consent separate and retain the existing normal shutdown path.

Preserve serialized extensions on selected network records, including derived section and piece
entries. Redirect private references to the final bridge roots before releasing working decks.
When both decks use one dynamic network, duplicate each private child path back to
a role-specific network or section occurrence. Share independent children. A provider
field that requires its own network subclass may retain a valid bound input reference.
If an unbound field cannot accept the native bridge type, stop safely before writing.
Preserve the input and the field's meaning.

A raw Unity object reference requires persistence and an existing two-way native
mapping to that same object. Do not allocate a key during preflight. The current
native allocator emits random v4 GUIDs. Accept a key in that range only when it
also appears in the shipped UnityObjectsMap. Check the generated overlap list
with tools/OptionalRoadBuilderCheck/UnityObjectKeys.mjs against resources.assets
when updating the SDK or game. Pass --write to regenerate it for a reviewed update.
Native Prefab and asset CID references keep their own resolution paths.

The following paths are relative to the repository root; concrete inspections are linked from each topic.

<a id="persistence-owned-prefab-graph"></a>

## Owned Prefab graph

```mermaid
flowchart TD
A[Construct selective owned graph] --> B{Preview request?}
B -->|Yes| V[Return temporary preview without permanent writes]
B -->|No| O[Map private objects and components and copy their serialized links]
O --> C{References and collection entries preserved with safe bindings?}
C -->|No| X[Stop publication and preserve the inputs]
C -->|Yes| D[Save private outputs and capture both applicable root identities]
D --> E[Complete dependency persistence and native registration]
E --> F{All saved deck identities, bytes and pending metadata match?}
F -->|Yes| G[Commit names and metadata and then report success]
F -->|No| H[Hide the failed creation and preserve changed files]
```

The [recorded creation-path inspection](../archive/audits/persistence-implementation-records.md#owned-prefab-creation-path)
describes selective graph construction. Preview returns before permanent writes. Use one
member selection rule for cloning, transferring finished decks and checking serialized
links. Walk the type hierarchy, including private fields. Include serializable public fields,
`SerializeField`, `SerializeReference` and explicit `OdinSerialize` storage. Explicit Odin
serialization takes precedence over `NonSerialized`. Read a serialized auto-property
through its compiler-generated backing field without invoking provider accessors. Stop
publication if its storage cannot be copied safely.

Allocate each private component once and record the source-to-copy association before
copying references to it. A Section field and the component list must point to the same
copy, with its owner set to the private Prefab. Before writing each Prefab, check
that each inline component refers to that owner and belongs to its component list.
Preserve both members of a `KeyValuePair`, tuple fields, dictionary key comparison,
queue order and stack order. Follow references in collection entries and comparers
under the same rules in cloning and publication checks. A render reached only through
a queue still needs a safe binding. When native serialization drops a set's custom
comparer and distinct members would collapse on reload, use default equality on the new private creation copy, preserve the first equivalent element and log a warning. Retain the original collection, aliases and cycles. Existing asset edits and preflight still reject unexpected losses.
Reject a persistent collection that cannot be copied or inspected safely.

Keep already bound, built-in and natively resolvable read-only references intact. For
unbound non-network children, preserve provider type, component ownership and reference
sharing in the bridge's private graph. Include a provider render reached through a Lane.
A provider assembly, source name or live registration alone gives no permission to save
the source. Keep selected roads and working decks out of the save plan. If a reference
would implicitly register an unowned object, stop before writing. Register required private
copies and persist independent dependencies. Trust successful persistence within this
creation call without a second graph traversal. Report actual failures and retain the
separate inspection rules for existing assets.

```mermaid
flowchart TD
A[Palette edit or current-format migration] --> B{Provider Prefab, component or Section record?}
B -->|Yes| C[Copy serialized records and remap component links]
B -->|No| D[Use native cloning]
C -->|Unsafe copy or unbound dependency| X[Stop the edit and preserve the source]
C -->|Isolated| E[Bind the copy to the existing owned asset]
D --> E
E --> F{All outgoing links and inline owners valid?}
F -->|No| X
F -->|Yes| G[Use the existing owner writer]
```

For palette edits and current-format migration, isolate a saved Prefab before
changing it. If its type, a component type or a network Section record type comes
from a provider assembly, copy its serialized records and component links under
the same rules. Redirect self-references to the edit copy. Keep built-in and
already bound dependencies as references. Refuse a new unbound dependency before
writing. Bind the isolated copy to the existing owned asset. A native Prefab with
native components and Section records retains its native cloning path.

<a id="persistence-generated-geometry-with-original-surfaces"></a>

## Generated geometry with original surfaces

See the [geometry source-reference inspection](../archive/audits/persistence-implementation-records.md#derived-geometry-source-surfaces). Geometry changes do not independently authorize replacing original surfaces; preview resources remain temporary.

<a id="persistence-external-dependency-snapshots"></a>

## External dependency snapshots

Each published UUID must remain usable with every other bridge directory unavailable.
Treat a readable foreign snapshot as a copy source only. Preserve the CID and native bytes,
including the tagged MidMips filename, and track the destination under this owner's Dependencies.
A missing asset binding on a dynamic child follows the [private clone rule](../contracts/persistence-contract.md#source-input-ownership).
Validate physical destinations together before any dependency write or legacy name migration.
Reject aliases into other bridges and protected storage even when the final file is absent.

Creation and post-load self-check pass an explicit `BridgeCreationDependencies` context to the saver. Material producers record generated cache handles and resolve selected native cache entries through exact metadata or package URI.

#### Forward dependency handoff for new bridges

```mermaid
flowchart TD
A[Generator hands off actual roots sources and implicit edges] --> B[Resolve exact referenced CID]
B --> C{Built-in provenance?}
C -->|Yes| D[Stop copying this built-in branch]
C -->|No| R{Packaged or current loose pair matches the requested CID?}
R -->|Yes| E[Traverse serialized forward references and required native cache edges]
R -->|No| S{Another permitted source?}
S -->|Yes| B
S -->|No| L
E --> F{Already copied or current-owner payload?}
F -->|Yes| G[Continue uncrawled dependencies without duplicate copy]
F -->|No| H[Preflight conflicts and copy unchanged bytes with CID]
G --> I[Deduplicate identities within this owner]
H --> I
I --> J{Unvisited required dependency?}
J -->|Yes| B
J -->|No| K[Return successful dependency-save result]
B -->|Missing or invalid required resource| L[Persistence failure]
H -->|Conflicting bytes| L
```

During permanent creation the generator supplies the saver with the bridge roots and the actual sources and implicit dependency edges established while building that bridge. Traverse serialized forward CIDs recursively. Follow each prepared Surface's declared MidMips CIDs and each generated Surface's explicitly created owner cache. An explicitly empty cache set represents a Surface with no cache requirement. For an external material, follow its serialized texture and VT references and resolve required native cache membership using the selected material's exact provenance. Missing required sources, positive-level cache memberships or conflicting bytes are persistence errors.

Resolve a requested CID through the recorded asset or an exact database lookup. Valid other-owner snapshots are permitted source streams; copy required bytes into the target owner. Normal creation, including lane conversion, must not enumerate all registered assets or MidMips caches, probe unrelated cache payloads, or scan owner directories to discover dependency edges. Keep the handoff scoped to the current generation. Self-check discovery and historical migration follow the [self-check contract](../contracts/reading-map.md#bridge-self-check-contract).

`src/BridgeBuilder/Runtime/Persistence/BridgeDependencyPersistence.cs` resolves source assets and stops at
built-in provenance. Other-owner sources remain readable external dependencies and are
snapshotted independently, including materials and textures with identical CIDs.

`src/BridgeBuilder/Runtime/Persistence/BridgeDependencyCopies.cs` traverses CIDs,
deduplicates within each owner and preflights destination conflicts. Preserve payload
bytes and the original CID value. A newly written sidecar contains the CID in UTF-8.
Leave complete matching pairs untouched. During a single resolution, reuse the identity
read from that copy's sidecar and the mip level count parsed from its VT header. Check
MidMips membership and the actual cache tag before choosing the real destination.
A different candidate, a retry or a write starts a new file observation.
Stage each new file in a temporary sibling,
flush it and publish it atomically. An interruption between publications requires the
[sidecar repair checks](self-check-spec.md#self-check-each-confirmed-owner).
Use the owner-local dependency destination shared by creation and migration:

```text
ImportedData/<bridgeUUID>/Dependencies/<CID>.<original extension>
ImportedData/<bridgeUUID>/Dependencies/<CID>.<original extension>.cid
```

For native `.MidMips` only, retain the tag-bearing original `TS*_MB*.MidMips` basename
under `Dependencies/<CID>/`, with the unchanged payload and its original CID. The native
cache records implicit Surface dependencies through primary and duplicate Surface CID memberships;
traverse these alongside serialized references. Current-owner caches remain discoverable without
the installed prepared-material map; other owners' files may supply independent dependency copies.

Prefab references are extracted from UTF-8 and UTF-16 serialized text views. Native `.Surface`
and `.Material` resources use `BridgeSurfaceReferences`, which reads binary texture references,
virtual-texture headers and the native Hash128 representation without loading or rewriting a
material. Normal creation consumes the successful dependency-save result without a second traversal.
Existing-asset migration and post-load self-check retain their separate validation responsibilities.

In VT mode, traverse the VTSurface and preprocessed VTTexture payloads and ordinary texture bindings
outside the material template's VT stacks. Original texture IDs inside those stacks are provenance
identifiers, not requests to load separate original payloads: native `IsHandledByVirtualTexturing`
uses the VT representation. The [installed-resource audit](../archive/audits/persistence-implementation-records.md#installed-surface-reference-audit) records concrete counts.

Do not treat these source IDs as missing files or recreate their textures. Non-VT texture bindings
remain ordinary required dependencies. The two VT payload formats contain their pixel data; their
texture identity fields are streaming keys, not further source-file dependencies.

At the external IO boundary, require the declared body as well as the header for each
required resource. For binary Odin Prefabs, follow the serialized entry lengths, nested
containers and closing records through the end of the root. Preserve valid binary snapshots
without instantiating provider objects. For Geometry, bound the mesh and submesh tables,
vertex and index buffers and any shape data against the stream length. A seekable owned
Geometry stream can be checked using its headers and size fields. For Texture data,
read the format name in versions 1 and 2 and its numeric value in versions 3 to 5.
Use the dimension and depth from version 4 onward. A 2D texture has depth one.
Each array slice carries the same mip chain. Halve width and height down to one,
round each mip to its format's block size and include every slice. Check the exact
raw length. For a packed version 5 texture, verify the declared length, Zstandard
frame content size and block boundaries. Treat an unsupported layout as unverified.
For VTTexture and VTSurface, check the applicable block lengths, tile tables, offsets
and trailing data within the actual file. Structural checks require no decompression or GPU
upload and cannot certify pixel or vertex contents.

Missing body data cannot establish successful persistence, even with a valid CID. During
inspection, distinguish proven damage from an unsupported or inaccessible input under
[owner recovery](self-check-spec.md#self-check-each-confirmed-owner). Keep native and
third-party formats distinct from historical Bridge Builder compatibility.
[Parser inspection scope](../archive/audits/persistence-implementation-records.md#surface-parser-inspection-scope)
records the extent of earlier evidence.

An already-owned asset is not copied again, but its supported serialized references are still
traversed. Separate bridges retain separate physical snapshots of a shared external CID. Original
source assets remain unchanged. Missing sources and byte conflicts are failures, not permission to
substitute an unrelated asset.

Other mods' materials and ordinary Bridge Builder packaged materials require these owner-local
snapshots, together with their non-built-in dependencies. Self-check supplementation follows the [self-check contract](../contracts/reading-map.md#bridge-self-check-contract).
Verify that copies remain readable without source-mod registrations; native cold-load acceptance
is separate and cannot be inferred from file equality alone.

Recorded fixture coverage and limitations are retained in the [persistence audit](../archive/audits/persistence-implementation-records.md#dependency-and-lifecycle-fixture-evidence).

<a id="persistence-4-application-to-movable-road-conversion"></a>

## Application to movable-road conversion

The selected-road geometry conversion route is mandatory. Persist the resulting new object geometry,
required skinning channels, LODs, bounds, native network configuration and attachment relationships.
Serialize native skeleton and animation configuration according to their actual containing assets.
There is no blanket requirement to create new material, texture, marking or animation resource files.

<a id="persistence-resource-decision-procedure"></a>

## Resource decision procedure

```mermaid
flowchart TD
A[Inspect native representability and required changes] --> B{Compatible unchanged reference?}
B -->|Yes| C[Reuse reference and snapshot external dependencies]
B -->|No| D{Native equivalent representation possible?}
D -->|Yes| E[Save only necessary geometry or native changes]
D -->|No| F[Use only authorized persistable compatibility output]
```

For each visual resource, apply this sequence:

1. Determine whether the existing resource and its native inputs can represent the generated object.
2. If unchanged use is valid, retain its reference. Apply provenance-based external snapshots.
3. If only geometry, UVs or native placement must change, save those changes and retain compatible
   source resources.
4. If an actual surface/material change is necessary, record the incompatible source inputs, exact
   changed fields and evidence that the native object path requires the change. Save only the
   genuinely modified resource with a private identity. Retain compatible texture/resource
   references and apply external snapshots to unchanged external dependencies.
5. Apply the material contract's [open-ended source handling](material-spec.md#material-complete-material-processing-without-propagated-exceptions-part-2)
   when exact equivalence is unavailable: produce the authorized persistable compatibility output
   with explicit differences rather than rejecting an otherwise valid source. Temporary preview
   materials are not a substitute for that saved representation or evidence of native acceptance.

Markings must follow the moving span where required. Their visual geometry or attachment can need
conversion while their original textures and material resources remain references. Preserve traffic
lanes independently and prevent duplicate stationary visuals in the hidden moving span.

These requirements do not establish implementation or native animation reload acceptance.

<a id="persistence-5-review-and-acceptance"></a>

## Review and acceptance

- Inventory newly generated assets separately from unchanged references and external snapshots.
- For each new resource, identify the changed data or runtime-only data that requires materialization.
  "The bridge moves" is insufficient justification for duplicating an unchanged source resource.
- Verify that all required owned nodes are in the save plan and their serialized references resolve.
- Verify derived geometry, LODs and configuration survive reload; unchanged surface references retain
  their intended identities.
- Verify built-in resources are not copied and external snapshots retain exact bytes and CIDs.
- Preserve existing ownership, missing-dependency failure, migration and manager-independence rules
  in [bridge generation contract sections 17](../contracts/persistence-contract.md#generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge) through 19. Other-owner input never substitutes for the target's required independent snapshot.
- Use cold-start and save/load acceptance to establish native operation. A successful build, preview
  or file scan alone does not prove animation, road connectivity or shipping compatibility.

Dependency traversal must not rewrite or remove healthy bridges. Deployment recovery requires
a concrete incompatibility and remains owner-scoped under [bridge generation contract section 13](../contracts/development-contract.md#generation-13-deploy-coherent-increments-and-preserve-healthy-assets).

<a id="persistence-movable-bridge-size-acceptance"></a>

## Movable bridge size acceptance

Bridge generation contract section 24 requires the complete movable bridge Prefab/dependency size to be
comparable to its native counterpart. Count private generated resources and external snapshots,
and include referenced built-in payloads in the logical comparison without copying them.
Report physical exported files separately. Sharing unchanged appearances across LODs and exact
constant textures within an owner is permitted; cross-owner snapshot deduplication remains
forbidden.

<a id="persistence-6-approved-owner-directory-layout"></a>

## Approved owner-directory layout

This specification applies to fixed and movable bridges. Native cold-load acceptance
requires in-game evidence.

```text
ImportedData/<UUID>/
  Prefabs/         All owned Prefabs, including every LOD
  Geometry/        Owned generated geometry
  Appearance/      Owned Surface, Material and ordinary Texture files
    VT/            Owned VTSurface and VTTexture payloads
    MidMips/       Owned native mid-mip caches, grouped by unchanged cache CID
  Locales/         Owned native locale assets
  Dependencies/    Byte-identical external non-built-in dependency snapshots
```

These are optional categories, not a mandatory pre-created tree. Do not introduce extra folders
for mechanism, supports, attachments, material types or individual LODs. Names distinguish those
assets. Keep each Prefab/geometry/texture independently identified by its CID. Do not merge payloads.

Here `<UUID>` denotes the full permanent owner identity `b{uuid}`. The root is relative to
the game-provided persistent data directory, not a hardcoded user profile. Programs are supplied by the mod and have no owner-directory category. Native mid-mip files
retain their tag-bearing basename under `Appearance/MidMips/<cacheCID>/`.

## Mod program references and startup registration

The [material program specification](material-spec.md#material-dynamically-generated-and-independently-persisted-material-shaders-part-2)
owns the stable template/full-integer-queue format, startup ordering and acceptance criteria.
The [persistence boundary](../contracts/persistence-contract.md#native-shader-payload-and-registration-recipe)
defines the reference-only exception and preservation of ordinary appearance dependencies.

<a id="persistence-filename-and-identity-rules"></a>

## Filename and identity rules

Permanent BridgeBuilder prefabs use `b{uuid}` exclusively; temporary previews keep
`tmp{uuid}`. Display names remain independent. There is no runtime `r{uuid}` alias
or legacy registry acceptance. Road Builder source-road identifiers are unchanged.

- For owned filenames, remove exactly one (the first) match of `-?b{uuid}[-_ ]?`, where
  `b{uuid}` is the escaped owning identity and comparison is case-insensitive. Both optional
  characters are greedy: consume a preceding hyphen and one following hyphen, underscore or ASCII space when present.
  Then replace invalid filename-stem characters and periods with `_` under the safe-stem rule.
  Preserve all other characters, including spaces, hyphens, underscores and further owner tokens.
  Do not trim the result. Append the native extension separately. Names without an owner match
  still undergo stem sanitization. The explicitly named root Prefab exception below
  remains `Bridge.Prefab`; an empty name for another asset is an error, not an invented name.
  New creation and migration share this rule. Migration transforms the existing disk basename,
  never substitutes the serialized Prefab name for it.
- The main Prefab whose stem equals the owner UUID becomes `Prefabs/Bridge.Prefab`.
- A `.cid` sidecar follows its payload's new path/name. Its bytes and the payload's CID do not change.
- Internal Prefab names, serialized references, versions, geometry, materials and animation remain
  unchanged during layout migration. The on-disk basename may therefore differ from the internal name;
  validators must not require equality. Retain UUID-bearing internal names for native identity.
- Flattening or UUID removal can produce a filename collision. Reuse only byte-identical
  payload/CID pairs; otherwise report the conflict without overwriting or inventing a suffix.
  Unknown types are handled under [section 7](persistence-spec.md#persistence-7-legacy-to-owner-directory-migration).
- Dependency snapshots keep their CID-based filenames and original contents; native `.MidMips`
  keeps its original tag-bearing basename inside a CID subdirectory as specified above. Never apply owned-file
  renaming or type-category routing inside `Dependencies`. Built-in assets remain references.

Example (sidecars follow the same mapping):

```text
ImportedData/<UUID> Fixed Base 0 LOD1/<UUID> Fixed Base 0 LOD1.Prefab
  -> ImportedData/<UUID>/Prefabs/Fixed Base 0 LOD1.Prefab
ImportedData/<UUID>/<UUID>.Prefab
  -> ImportedData/<UUID>/Prefabs/Bridge.Prefab
ImportedData/<old component directory>/GoldenGateDouble-38_5-<UUID>.Prefab
  -> ImportedData/<UUID>/Prefabs/GoldenGateDouble-38_5.Prefab
ImportedData/<UUID>/Locales/<UUID>-en-US.loc
  -> ImportedData/<UUID>/Locales/en-US.loc
```

<a id="persistence-7-legacy-to-owner-directory-migration"></a>

## Legacy-to-owner-directory migration

This conversion is invoked only by self-check. Normal loading, generation, export and UI consume
the resulting current layout. Historical interpretation belongs to migration, while native game
and third-party source serialization versions remain a separate input domain.

Use the owner UUID, dependency provenance and file extension. No bridge-style, bone, LOD or
component-name classification is necessary. New creation and migration must share the same path
mapping. The following table describes the implemented target layout.

Apply rules in this order:

| Priority | Source | Destination |
| --- | --- | --- |
| 1 | Files under `ImportedData/<UUID>_Dependencies/` | `ImportedData/<UUID>/Dependencies/`, preserving every relative path and filename |
| 2 | Files already under `<UUID>/Dependencies/` | Leave in place; never parse or rename an external Prefab as an owned component |
| 3 | Owned `.Prefab`, from old per-Prefab, grouped-LOD or nested directories | `<UUID>/Prefabs/<short name>.Prefab`; exact UUID root becomes `Bridge.Prefab` |
| 4 | Owned `.Geometry`, including files in the old `BridgeBuilder/` tree | `<UUID>/Geometry/<short name>.Geometry` |
| 5 | Owned `.Surface`, `.Material`, `.Texture` | `<UUID>/Appearance/<short name>.<extension>` |
| 6 | Owned `.loc` (native) or legacy `.Locale` | `<UUID>/Locales/<short name>.<original extension>` |
| 7 | `.cid` sidecar | Follow its corresponding payload; never map it independently |
| 8 | Owned `.VTSurface`, `.VTTexture`, including old `StreamingData~/VT/` files | `<UUID>/Appearance/VT/<short name>.<extension>` |
| 9 | Owned `.MidMips`, including old flat or `BridgeBuilder/<UUID> Road Surface/` caches | `<UUID>/Appearance/MidMips/<unchanged cache CID>/<original filename>`; preserve the native tag basename and payload/CID pair, with backed-up migration and conflict protection |
| 10 | Unrecognized types | Retain in place for explicit review; never delete unknown payloads |

Owner-persisted custom-program bundles and their old protocols are not layout-migration inputs. Self-check classifies them for scoped retirement under the explicit compatibility exception. An arbitrary `.bundle` extension alone is not a legacy-program signature and never authorizes deletion.

`<short name>` follows [section 6](persistence-spec.md#persistence-6-approved-owner-directory-layout)'s owner-UUID removal rule. Resolve ownership using existing approved
UUID/path rules plus the new UUID-directory context. Ambiguous or foreign ownership must not be
guessed for mutation. Reading another bridge's input is permitted; persist its required
independent snapshot without modifying that source. Legacy internal-name
conversion is a separate existing operation; this layout migration does not rename serialized objects.

<a id="persistence-filename-mapping-examples"></a>

## Filename mapping examples

Remove only one match of `-?b{uuid}[-_ ]?`, sanitize the stem as above, and preserve
other characters. For example, `Name-b{uuid}_LOD1`
becomes `NameLOD1`, while `b{uuid}-en-US.loc` becomes `en-US.loc`.
`b{uuid} Fixed Base 0 LOD1.Prefab` becomes `Fixed Base 0 LOD1.Prefab`.
Only one following separator is consumed. Additional spaces remain unchanged; tabs are
control characters and become underscores under the safe-stem rule.
Already-short names without an owner match are not trimmed retroactively.
The native locale extension is `.loc`; migration recognizes it as well as legacy `.Locale`.
Serialized names, resource contents and CID sidecars remain unchanged. Locale lookup accepts
legacy UUID-bearing names, previous short locale IDs and the exact new filename.

<a id="persistence-bridge-zip-export"></a>

## Bridge ZIP export

```mermaid
flowchart TD
A[Select a bridge or checklist and start export] --> B[Edit ZIP path and top-level folder in native dialog]
B -->|Choose folder| R{Selection accepted?}
R -->|Yes| T[Change directory and keep the filename and archive folder]
T --> B
R -->|Cancel| B
B -->|Invalid archive folder| U[Show inline error and disable confirmation]
U --> B
B --> C{Confirmed and valid?}
C -->|Cancel| D[No output]
C -->|Invalid destination| E[Export failure popup without archive]
C -->|Yes| P{Selected owner roots and CID files present?}
P -->|No| E
P -->|Yes| F[Write a short sibling temporary archive and check each root CID]
F --> G{Inputs unchanged and destination unoccupied?}
G -->|No or failure| H[Clean accessible temporary file and report export failure]
G -->|Yes| I[Move completed archive]
I --> L{Original session still active?}
L -->|Yes| J{Open folder requested in the success dialog?}
L -->|No| N[Discard the stale result and folder action]
J -->|Yes| K[Open backend-held parent path and report opening failure separately]
```

Multi-select export uses one confirmed ZIP path and one editable outer folder (default
`Bridges`). Each selected bridge retains its own `b{uuid}` subdirectory inside that folder, even
when only one item is checked. Validate all selected identities at confirmation. Reject
destinations inside the selected input directories. Limit this destination check to the
selected sources in both export modes. A source change, cancellation or read failure
invalidates the entire temporary archive. Publish only after rechecking every inventory.

In single-selection mode, export is an action button named **Export** inside **Manage bridges**, alongside Build
and Delete. There is no separate export tab or page. Select a bridge and click Export,
then confirm its editable absolute ZIP path and top-level archive folder before any output
is created. Require a fully qualified destination. Reject drive-relative paths and
paths relative to the current drive before resolving them against any working directory.
Derive the default ZIP filename from the bridge display name. Replace invalid
filename characters with underscores and trim trailing spaces and periods. If the
stem is empty, use `Bridge`. Append `.zip` in the configured export directory, which
defaults to `Documents/BridgeBuilder/Exports`.

Use each selected UUID's [independent owner tree](self-check-spec.md#owner-directory-mappings).
An unresolved owner cannot supply an archive. Require a nonempty `Prefabs/Bridge.Prefab`
and its `.cid` sidecar in every selected inventory. While copying the sidecar, require
a nonzero 32-hex-digit CID after trimming surrounding whitespace. Preserve the original
bytes, including any BOM or trailing newline. A missing or malformed root CID fails the
entire request. Reuse the archive inventory and stream for these checks. Successful export
does not certify the bridge's complete native dependency graph.

Copy all files recursively from `ImportedData/<bridge UUID>/`, including CID sidecars and
owner-local dependency, VT and mid-mip files. Exclude mod-owned program payloads.
In single-selection mode, the editable top-level folder defaults to the selected
`b{uuid}`, producing entries such as `b{uuid}/Prefabs/Bridge.Prefab`. In checklist
mode, each UUID stays beneath the editable outer folder.

In both modes, the folder name is independent of the ZIP filename. Require one
nonblank Windows directory name of at most 255 UTF-16 code units. Reject separators,
control characters, reserved device names, `.`/`..` and trailing spaces or periods.
Show an inline error and disable confirmation while the folder is invalid. Recheck
on submission and report invalid input through the native dialog. Never rewrite the
folder name or create an archive on validation failure. Omit empty directories.
Preserve source files, asset identities, references, geometry and migration rules.

Keep the proposed filename editable even when a long display name makes it invalid.
Count the extension in the final component. For each destination component, allow at
most 255 UTF-16 code units on Windows or 255 UTF-8 bytes elsewhere. A shorter platform
or filesystem limit can still fail the operation. Use a short independent temporary
filename beside the destination so a legal long final name retains its full allowance.

Compress on a file-only background worker and move the completed archive without
overwriting an existing destination. Handle path construction, browsing, validation,
writing and publication failures through the [native export dialogs](ui-spec.md#export-and-directory-dialogs).
Remove the temporary archive when accessible and log a warning. Check unchanged file
bytes, nested dependencies, root and CID failures, collision protection, exact filename
limits, multibyte names and cleanup. In-game interaction requires player acceptance.

The wrapper name does not change internal bridge ownership or asset identities.

Export interaction uses the native `cs2/ui.ConfirmationDialog`, native TextInput and
Button controls, and native `DirectoryBrowserPanel` with mod-owned `WidgetBindings`, rendered by
`EditorWidgetListRenderer` inside the native directory-picker panel/backdrop theme,
with native `FocusRoot`, `AutoNavigationScope` and `BackConsumer`. Do not put the directory
page view in a message dialog text slot; it needs the native picker layout constraints. Do not use the settings-only
`OptionsUISystem.OpenDirectoryBrowser`: it does not update outside the options screen.
Both export text inputs are single-line. The dialog mounts separately from the non-interactive bridge
panel. Each accepted folder choice replaces the directory in the current draft,
including a return to the original directory with an unchanged filename. Keep the
filename and custom archive-root name. Canceling the browser leaves the entire draft
intact. The confirmation action is **Export**.

The export-success notification uses a native confirmation dialog with **Open folder**
and **Close** actions. Render the formatted success text as a plain React text child,
not the native rich-text message property: Windows backslashes must remain literal.
Open folder uses the parent directory of the completed export path held by the backend,
not a path supplied by the click event. Failure to open that directory is reported as
an open-folder failure without changing the successful export status.

Follow [mod-owned precompiled program requirements](../contracts/material-contract.md#material-dynamically-generated-and-independently-persisted-material-shaders) for stable Surface references, mod package loading and queue-specific startup registration; geometry, texture and source ownership rules remain unchanged.

<a id="movable-native-serialization-and-reader-compatibility"></a>

## Native serialization and reader compatibility

```mermaid
flowchart TD
    A["Register complete owned graph"] --> B
    B["Save native Prefabs Geometry and locales with sidecars"] --> C
    C["Read native serialization through compatible readers"]
```

Related requirements: [Movable Contract](../contracts/movable-contract.md#movable-native-serialization-and-reader-compatibility-part-2), [Persistence Spec](persistence-spec.md#movable-native-serialization-and-reader-compatibility-part-3).

Register the complete owned graph before native Prefab serialization. Save generated Geometry,
locales and identity sidecars through the existing shared lifecycle; no parallel save registry or
custom animation format. Reader, migration, recovery and metadata paths must support the native
writer's format, including typed anonymous Vector3/quaternion values in Odin skeleton data. Valid
native text must not be classified as corruption because a helper assumes ordinary JSON syntax.
Fix shared reader compatibility rather than stripping animation or bypassing validation. Preserve
the [self-check contract](../contracts/reading-map.md#bridge-self-check-contract) for migration and identity preservation.

<a id="movable-native-serialization-and-reader-compatibility-part-3"></a>

## Cold-start native behavior

Related requirements: [Persistence Spec](persistence-spec.md#movable-native-serialization-and-reader-compatibility), [Movable Contract](../contracts/movable-contract.md#movable-native-serialization-and-reader-compatibility-part-2).

Cold-start loading with Bridge Builder enabled must retain construction, native fees/unlocks,
presentation, road connectivity, animation and ship coordination. A warm-session cache or a working
closed bridge is insufficient. Save/load during intermediate movement must recover to valid native
operation without a manager callback; the exact recovery pose is determined by native behavior.

<a id="movable-native-persistence-layout"></a>

## Native persistence layout

Follow [persistence policy sections 6–7](persistence-spec.md#persistence-6-approved-owner-directory-layout)
for UUID-contained Prefabs, Geometry, Appearance, Locales and Dependencies, safe owned filename
stems, paired CID migration and on-demand directories. All owned LOD Prefabs share `Prefabs/`
while retaining independent CIDs. VT/mid-mip resources belong below the same owner UUID.
Layout changes preserve internal references and do not establish native cold-load acceptance.

<a id="contract-index-documentation-language-and-evidence-labels-part-3"></a>

## Owner directory and migration layout

Related requirements: [Constitution](../constitution.md#contract-index-documentation-language-and-evidence-labels), [Documentation Contract](../contracts/documentation-contract.md#contract-index-documentation-language-and-evidence-labels-part-2), [Material Contract](../contracts/material-contract.md#contract-index-documentation-language-and-evidence-labels-part-4).

The [persistence directory and migration specification](persistence-spec.md#persistence-6-approved-owner-directory-layout)
places owned resources and dependency snapshots below each UUID. Creation and migration share
that layout, including VT and mid-mip resources. Native cold-load acceptance requires separate
in-game verification. Section 7 defines migration safeguards.


## Dependency persistence diagnostics

Only Debug builds with BRIDGE_PROFILING collect dependency save timings. In these builds, retain
exclusive traversal, resolution, source-read, destination
preflight, write, verification and remaining-time buckets. The historical
`globalIndexBuilds`, `midMipIndexBuilds`, `midMipCacheReads` and related time fields remain
compatible log fields; the forward path leaves them zero. Measure complete material footprints
offline, including native payloads and CID sidecars separately from packaged-resource
size. Do not revisit persisted files, collect a graph for diagnostics, or write
per-owner footprint receipts during creation.

## Missing bridge references and save isolation

```mermaid
flowchart TD
    A[Load city or editor] --> B[Native game resolves saved prefab identities]
    B --> C{Owner has a durable deletion record?}
    C -->|No| D[Leave city data and missing references to native loading]
    C -->|Yes| E[Exclude owner from construction and management]
    E --> F{Placed references in the current world?}
    F -->|Yes| G[Preserve entities and files until explicit confirmation in that world]
    G -->|Confirmed| J[Remove only this world's confirmed instances and owned piers]
    J -->|Verified clear| H
    F -->|No| H[Resume safe logical retirement]
    H --> I[Verify physical cleanup only at normal shutdown]
```

A city may reference a deleted bridge. Native missing-asset reports alone do not establish
file corruption. Never scan obsolete entities on city load to delete or rewrite networks,
descendants or missing references. Do not create a mod-owned city record, repair popup or
automatic save. Normal native loading owns missing-asset behavior.

A confirmed [bridge deletion](deletion-spec.md#deletion-confirmation-and-durable-intent)
can remove placed instances in its current world. Other saves may still require the original
asset. Explain this consequence in both confirmation dialogs. Carry only asset-level intent
across a world change. Discard old entity handles and permission to edit the outgoing map.
A resumed retirement that encounters placed references must leave them alone. A player
can confirm removal in that world separately. Keep logical completion and physical cleanup
blocked for that owner while the references remain. Keep loaded prefab registrations
intact even after confirmed map removal and catalogue exclusion.

Recovering the original asset requires a matching owner backup with its exact UUID, network
names, native dependencies and CIDs. Reinstalling the mod or recreating the same style does
not reproduce that identity. An active marker or outside ledger continues to exclude an
owner. Preserve a restored unmarked Prefab tree that conflicts with an older ledger entry,
and diagnose the conflict for review before any further deletion. Preserve an unmarked
tree even when only its Prefab CID survives. Where the marker remains, verify the
[remaining evidence for each root file](deletion-spec.md#deletion-confirmation-and-durable-intent)
even if a restore preserved the old timestamps.

## Save isolation acceptance

- Load a save missing an original bridge, lower deck or upper deck. Confirm there is no
  automatic cleanup, new save, missing-bridge repair popup or mutation of unrelated networks.
- Confirm removal in one city, switch cities before logical completion and check the second
  city's placed references and shared junctions survive without new confirmation.
- Cover an interrupted shutdown and a restored, unmarked owner with a matching UUID.
  Verify no automatic retirement can consume the restored files. Repeat with a retained
  marker and newer root Prefab, then with a replaced CID and only the ledger record
  for intent. Reject unsafe deletion before mutation and restart to verify a newly
  canceled intent does not reappear.
- Exercise overlapping saves, editor writes and pauses. Defer map edits and native UI group
  changes throughout serialization. Verify prefab registrations survive logical deletion.
  Check normal shutdown separately.

Keep offline fixture results separate from in-game acceptance.

## Native unlocking and persistence

```mermaid
flowchart TD
    A["Capture actual prototype or selected-network native requirements"] --> B
    B["Materialize equivalent AND-OR groups on owned networks"] --> C
    C["Persist current explicit unlock representation on first save"] --> D
    D["Complete scheduled native unlock pass"] --> E
    E["Evaluate game-mode readiness before tool activation"]
```

The selected bridge prototype supplies the unlock policy. `BridgeUnlockSnapshot` captures its
requirements, and `BridgeNativeUnlock` persists the nested AND/OR expression using native
`Unlockable` components and bridge-owned native group assets. Generated main and owned auxiliary
networks receive those conditions. Do not flatten them into a current unlocked flag or require the
Bridge Builder assembly to evaluate them after a cold start.

For non-Network source structures without a native network unlock graph, preserve the player's
selected network's applicable native gate. Do not invent requirements for the virtual prototype.

Every newly generated permanent bridge must save the current native unlock representation on
its first write, including non-Network source styles and each owned auxiliary network. Preserving
the selected network's gate means preserving its effective native AND/OR requirements, including
applicable implicit requirements, rather than retaining a source component layout that the current
self-check treats as needing conversion. Materialize those requirements through the shared native
unlock writer before persistence. In the current explicit representation, owned network gates use
`Unlockable.m_IgnoreDependencies = true` with the complete equivalent native conditions; setting
that flag alone without carrying the effective requirements is prohibited. Do not invent virtual
prototype requirements, flatten a rule to its current unlocked state, mutate the source network,
or alter native fees.

A successful new owner must already satisfy the same current-format criteria used by self-check.
Generation must not depend on the next startup to finish its unlock conversion, add missing owned
unlock groups or repair its first save. Verify this in offline creation-to-inspection fixtures using
fresh persisted reads, not production post-save validation or an in-memory migration guard. The first
cold inspection and a second unchanged cold inspection must require no conversion, file rewrite,
migration notice or restart for that complete current owner. Check effective locked/unlocked native
behavior separately, including nested AND/OR requirements and owned auxiliary networks. Actual
external corruption, missing dependencies and historical-owner migration retain the existing
[self-check workflow](../contracts/self-check-contract.md#self-check-3-additive-migration-and-owner-scoped-recovery).

Create-and-build and Manage/Build check readiness before activating the construction tool in game
mode. `BridgeUnlockPolicy.TryPrepareBuild` reads the persisted native rules for the UI.
Only native progression changes the generated networks' locked state. Explicit owned groups
use their persisted expression. Carried
native gates with implicit dependencies use the initialized `UnlockRequirement` buffer and native
current `Locked` bits. Do not use portable snapshot capture as a current-state query: its source
readiness and cycle rules are intentionally stricter. Native self/cyclic locked requirements remain
locked, and are not evidence of unavailable data. Publication completion follows the scheduled
native unlock pass rather than preceding it at the end of prefab initialization.
Missing or unavailable requirements are a readiness failure;
they must not silently unlock the bridge. Editor placement is outside this game-mode guard.

The optional manager setting affects only Bridge Builder's UI decision while the mod is loaded.
It must never write `Locked` or enqueue `Unlock` events to override native progression.
Persisted native requirements remain independent of this setting. Required game/DLC content
and the documented double-deck rail-seam limitation remain separate compatibility concerns.

## Native economy and unlock acceptance

Relevant existing checks include `tools/CheckNativePricing.mjs`, `tools/UnlockSnapshotCheck`,
`tools/PortableMigrationCheck`, `tools/NativeLocaleCheck` and `tools/SelfCheckLifecycleCheck`.
These checks do not establish in-game billing or unlock behavior. Human acceptance covers
single- and double-deck placement, locked/unlocked requirements, save/load, and a cold start with
Bridge Builder enabled while required native content remains installed.

## Generated asset colors

The [bridge color UI](ui-spec.md#bridge-component-color-editing) distinguishes transient preview
state, a creation draft and a committed management edit. The native ColorProperties component in
the generated owner's ImportedData Prefab is the sole persistent authority for its asset palette.
Read that component by native type and active state, independently of its editor/component name.
Do not maintain a second palette in mod JSON, UI state or runtime color snapshots. UI drafts and
preview resources may hold temporary state but must derive committed colors from the owned Prefab.
Persist the whole-bridge palette and its customization/reset state through the existing
owned serialization lifecycle; do not invent a second bridge registry or make the management
panel's lifetime a loading dependency. A creation action includes the committed draft in its first
save. A management native edit commit updates the selected asset without changing its identity,
geometry, road arrangement, source resources or unrelated assets.

For a native Surface edit, collect the three v1 palette vector offsets during the
complete descriptor parse. Reject duplicate or absent vectors and a truncated suffix
before changing any asset. Patch only RGB and leave other bytes intact. On refresh,
use the fixed channel order written to the private clone. Reading an existing native
asset still requires its actual channel bindings.

Apply a committed asset palette to all existing placements and future placements of that same
generated asset, including its owned structural parts and relevant LODs. Do not propagate by style
name or source CID to independently generated assets, and do not mutate shared source materials.
Persist the principal structure's original palette as the uniform bridge default so Reset restores
that same palette across all eligible structural parts. Palette edits are state updates, not a reason to
regenerate appearance resources or geometry.

Retain committed colors across city save/load, mod-enabled cold loading, management reopening,
new placement, and export/import of the owner's asset graph. Export includes committed state,
not a transient preview draft. A failed commit must not publish success or leave a partially
updated owner; retain the previous committed state through the existing save error handling.
Persist the derived native render ColorProperties and owned Surface palette constants in the same transaction. Keep the original principal palette in an inactive native owner variation with zero variation ranges; it is Reset data, not a random rendering choice. Creation, management and self-check use this single format. Self-check backs up and migrates older owner graphs before normal consumption; no runtime instance adapter supplies missing asset colors.

Verify two placements of one asset, a newly placed instance, and a second asset of the same style.
Exercise whole-bridge edits and Reset, cancellation before commit, commit failure, reload and export
roundtrip. Confirm unchanged identity/geometry/resource dependencies and no cross-owner changes.
A preview image or
one updated instance does not prove that all placements received the committed palette.

## Recorded persistence evidence

Bridge asset colors follow the [asset-color persistence requirements](material-spec.md#native-bridge-instance-colors).

The [one-time identity migration](../archive/audits/bridge-identity-migration.md), [dependency verification](../archive/audits/dependency-persistence-verification.md), and [resource-loading observations](../archive/audits/resource-loading-order.md) retain their original historical scope and do not establish current native acceptance.

## Legacy custom-program compatibility exception

The [constitution's scoped compatibility exception](../constitution.md#backward-and-cross-environment-compatibility)
and [self-check retirement](../contracts/self-check-contract.md#self-check-obsolete-custom-program-retirement)
govern legacy custom programs. Current writer obligations follow the
[program persistence boundary](../contracts/persistence-contract.md#native-shader-payload-and-registration-recipe).
