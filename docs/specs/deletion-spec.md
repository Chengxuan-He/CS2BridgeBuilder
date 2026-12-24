# Deletion Spec

Required companion: [Deletion Contract](../contracts/deletion-contract.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](../contracts/reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="deletion-confirmation-and-durable-intent"></a>

## Deletion failure contract

Only IOException from an actual I/O failure may escape bridge deletion. Preserve
original exception types and stacks. Ownership checks are noexcept. Classify registered
logical paths and ECS links in memory. Verify physical storage separately before writes.
An incomplete observation cannot authorize a partial deletion.

Map cleanup has no timeout. Keep the single and bulk requests, owner observations and
file protection active until native references clear. Neither wall time nor frame count
can revoke consent, report failure or authorize file deletion. Continue to honor explicit
cancellation, world transitions and changes to confirmed identities.

## Confirmation and durable intent

```mermaid
flowchart TD
    A[Await confirmation] --> Q{Management selection still ready and current?}
    Q -->|Busy or stale| D[Report the reason without logical changes]
    Q -->|Yes or other deletion action| B[Record marker and applicable identity evidence or outside map-only intent]
    B --> C{Durable record verified?}
    C -->|No| D
    C -->|Yes| E[Exclude target and stop its placement and preview]
    E --> F[Keep intent through deferred physical cleanup]
```

Before confirmation, preserve the map, availability and files. Single deletion identifies
one bridge UUID. Manager multi-select requires a native confirmation dialog showing the
total count, up to six display names, the irreversible map and attached-pillar effects
and the risk to other saves. Bind approval to the immutable UUID set in that world.
Cancel on dismissal, world change before approval or a stale target. Revalidate every
identity before creating any intent. If the world has become busy with a save, show the
localized busy notice and leave all selected bridges unchanged. Reserve the stale-target
notice for an actual identity or selection change. Never expand a selection by enumerating
directories or placed owners. An empty selection cannot invoke the settings remove-all
command. Apply the map verification and deferred cleanup rules to exactly these owners.

For an existing owner directory, create the zero-byte
`.bridgebuilderdeleted` marker, close its writer and verify the expected zero-byte file
before removing placed instances, releasing tool selections or hiding construction entries.
A normal owner has no marker. Accept a valid existing marker idempotently. Never truncate
an unexpected file to manufacture a valid marker. If creation, durable completion, closing
or verification fails, report the error and leave logical state unchanged.

The marker records confirmed intent. The outside ledger protects intent if recursive
deletion removes the marker. Keep zero-byte `b{uuid}.pending` records under
`ModsData/BridgeBuilder/DeletionPending/` outside **all** target directories. Commit the
entry durably before starting recursive deletion. If the write fails, defer that owner.
Normal unmarked bridges require no deletion records.

For a directory with a root Prefab or root CID, record confirmation evidence under the
same outside ledger as `b{uuid}.identity.bin`. Write and flush a temporary file and publish
it atomically. The 100-byte record starts with ASCII `BBI1` followed by three SHA-256
digests. The first binds the resolved directory, its creation time and the marker signature.
The remaining digests bind `Prefabs/Bridge.Prefab` and its `.cid` separately. Each present
file signature includes the resolved path, creation and last-write times and a SHA-256
content hash. Use an empty signature for an absent file. This evidence can restrict a
marker but never initiates deletion or excludes an owner on its own.

When the canonical root is absent, a historical sibling with a Prefab or Prefab sidecar
requires explicit confirmation. Keep a prior ambiguous marker hidden and preserve its files.
A marker or outside ledger entry alone cannot authorize cleanup of this mixed layout.
Only an explicit new confirmation can bind the additional scope. Append a newline and
`confirmed-legacy-sibling` to the first digest input for such a sibling. If the main payload is absent,
group local Bridge, Upper, Lower and same-owner Prefab names outside Dependencies
with their respective sidecars. Count either file alone and use an empty signature
for a missing counterpart. For each such pair in the owner directory,
append a newline, `confirmed-legacy-root`, a newline, the root signature, a newline and the
sidecar signature, in path order. Verify the same digest before cleanup. The record remains
100 bytes. This never authorizes removal of siblings. Ordinary root evidence is unchanged.
If a confirmed full root was already unlinked during interrupted cleanup, the
previously signed main CID alone can still resume that same deletion. An old
automatic marker cannot authorize removal of new carried or historical evidence.

For a placed, map-only owner without a directory, persist confirmation in the outside
record before map removal or catalogue changes. Never create a bridge directory solely
to hold a marker. Retain the record until logical removal is complete and normal-shutdown
cleanup has verified directory absence. Repeated requests remain idempotent. Neither
record authorizes removing another owner, a source package or unrelated files.

After recording intent, exclude the target from management and construction catalogues
and stop only its placement and preview. Check the current preview UUID when cleanup
runs. Keep any newer bridge's pending image, appearance draft and active request intact.
Catalogue rebuilds must exclude an owner while either the marker or outside ledger entry
exists. Reserve retained directories, markers and pending outside records during UUID allocation.

Asset retirement and map mutation have different scopes. The confirmation dialogs must
warn that other saves can still refer to a deleted asset. Grant map mutation only for the
current world and clear that authority on preload. Recheck references after each transition.
On encountering a placed instance without current-world consent, preserve its nodes,
edges, supports and connections. Keep the durable record, block logical completion and
diagnose the owner. A resumed tombstone still prevents new placement. At a safe phase
release the marked asset from construction tools and hide its menu entry without
editing that city's instances. A terminal failure must remove active work and prevent a queued callback or another
inspection from retrying it in that session. Only a new explicit confirmation can restart it
in the same session.

If preflight rejects a request before its first map or catalogue mutation, cancel only
records created or renewed by that request. Verify the resolved path, creation and write
times and corresponding identity evidence against its receipt. Restore earlier evidence
and timestamps when cancelling a renewal. Never discard a pre-existing or replaced record.
If identity is uncertain, cancellation fails or mutation began, keep durable intent and
report pending cleanup for interactive requests. Startup resumption stays silent.
Successful cancellation prevents that request from triggering cleanup after restart.
Failed creation has already changed its owner and retains its marker.

Leave the marker until last during normal shutdown. A ledger alone cannot distinguish
a directory containing Prefabs from a reinstallation. A marker alone cannot authorize
removal of a surviving root Prefab or its CID. Keep those bridges hidden, preserve the
files and require fresh explicit confirmation, available through Settings. Do the same
when root content changes, even if a restore preserved the original timestamps or supplied
older files. Apply the [clock and confirmation rules](../contracts/deletion-contract.md#bridge-deletion)
to newer or future-dated files. Never renew consent during automatic resumption.

A durable ledger can finish an interrupted cleanup of residual files or an absent owner.
If the marker survives with a committed ledger, allow for an already removed member
of the root pair and check every surviving member against its recorded evidence.
Without the marker, the outside evidence cannot bind the directory. Keep any tree
containing a `.Prefab` or `.Prefab.cid` pending, even if only a matching CID remains.
Also defer a directory created after the ledger entry or containing a newer file.
Recheck identity and intent before map changes and again at shutdown. Reject malformed
records or a ledger inside a bridge tree. Remove unchanged identity evidence only after
verifying absence of the owner directory, then clear the corresponding ledger entry.

## Tool-reference release

```mermaid
flowchart TD
    A[Target-owner retirement pending] --> B{Safe native phase and initialization complete?}
    B -->|No| C[Keep pending]
    B -->|Yes| D[Switch tool and release target selections and consumed caches]
    D --> E{Target references released?}
    E -->|No| C
    E -->|Yes| F[Detach construction and upgrade entries while retaining native prefab registrations]
    F --> G[Verify target unavailable through native and management placement]
```

Use the normal tool-switch lifecycle to stop active placement. Release target-owner
references retained by native tools, including inactive tools and the actual cached
prefab used by Tool UI queries. A public selection setter, switching the visible road
or disabling a tool can leave the consumed cache unchanged. Establish the relevant
setters, update paths and consumers for each tool from native implementation evidence.
Preserve unrelated selections, source roads and shared resources.

Apply this rule to single deletion, the whole-batch visibility phase and startup
resumption. Wait through pending native initialization, replacement, saving and world
transitions. Never drive an extra system update, scan the registry every frame, suppress
lookup exceptions, disable Tool UI or manufacture replacement entries. Keep work pending
if native consumers have yet to release the selection.

## Deregistration of tombstoned bridges

Apply both steps to confirmed single and bulk retirements, failed creations and
previously recorded tombstones discovered on startup or a world change. Require
the exact owner and prefab identity even when another asset has the same name,
deck, host or icon. Deregistration is logical and grants no map or file authority.

### Asset and construction catalogues

Exclude marked owners from management, deck selection and placement as soon as
durable intent is effective. At a safe native phase, detach the owned network's
construction entry. Verify the
entity resolves back to the target prefab, remove its matching `UIGroupElement` entries,
clear its `UIObjectData.m_Group` and refresh the menus. Preserve all other members and
leave the authored `UIObject` unchanged. Keep the prefab entity, native index, object registration and resident assets
intact. Never call `RemovePrefab` or issue an unload or destroy request for a registered
prefab or its resources. Retain this exclusion through catalogue rebuilds and reapply it
after a world transition if the native UI has rebuilt the group. Native initialization
can also restore a group within one city. On a change to `UIObjectData`, check previously
hidden entities and queue restored entries for a fresh ownership and tombstone check.
Defer this work through saves and native updates. Clear tracked entities on world change.
This visibility check grants no permission to edit placed instances.

Use the existing toolbar lock query and management activation checks to deny placement
of every confirmed, marked network, including its carried deck. A stale toolbar item,
the first-unlocked-item shortcut, management activation and activation after creation
must all respect this exclusion. Apply it with development restrictions enabled or
disabled and with either state of the native `Locked` component. Leave progression,
`Locked`, other roads and save data unchanged.

### Host upgrade catalogue

Independently of construction group membership, follow the verified prefab's
`ServiceUpgradeBuilding` links. Remove every `BuildingUpgradeElement` whose
`m_Upgrade` is the exact retired entity from every host. Preserve the order and
multiplicity of other assets, including same-name upgrades. Keep the authored
service definition, reverse links and installed instances intact. Locking an
entry leaves a visible tile and does not complete deregistration.

Clear a matching selection and invalidate the native upgrade list and details
for an open panel. Observe host buffer changes independently of UI group changes.
Recheck restored registrations in the next safe phase, including after reload.
Repeated passes with no matching entries must be harmless. Verify absence from
both catalogues before batch completion. Test repeated host entries, multiple
hosts, absent groups, a rebuilt list and surviving same-name upgrades.

Exercise each case during single and bulk deletion and startup resumption, in active
and paused cities and editors, and with pending initialization or replacement. Test
the active target, an unrelated replacement road and an inactive tool retaining the
target. Continue snapping-mask and underground-mode queries across subsequent updates.
Verify that tools no longer select the target, existing prefab lookups still resolve
and unrelated tool use remains functional. Distinguish isolated lifecycle tests from
human in-game acceptance.

<a id="deletion-completion-errors-and-verification"></a>

Restrict native UI changes to writable construction networks matching current generator
names. The main network uses `b{uuid}` even on a double-deck bridge. The carried network
uses `BridgeAssetInfo.CarriedDeckName`, currently `b{uuid}_Lower` or `b{uuid}_Upper` according
to its position. Match exactly, without historical aliases. Directory ownership scopes
file cleanup. Network ownership scopes map edits, tool release and native UI hiding.
Exclude external dependency snapshots, source packages, shared rendering resources and
section registrations. Identify placed map-only networks through actual non-preview edges
and nodes. Verify connected edge endpoints even when junction buffers are stale, and only
transfer a shared node to an initialized surviving prefab on a real connecting edge.

Use the same network ownership check for catalogue exclusion, failed creation, tool
release, map edits and native visibility. For a file-backed root, require a resolved path
inside the selected owner's directory and outside dependency snapshots. A matching
name or auxiliary link alone cannot identify a network without a path. Require its
own UI metadata with the matching UUID or its own exclusive membership in the
current `BridgeBuilder Native Asset Pack`. A historical pack name or a legacy
cost component cannot authorize deletion. Preserve unrelated same-name roads. When using
a component to establish ownership, require its prefab reference to point back to the target.
Exercise independent UUIDs with identical player-facing labels in `tools/BulkRemovalCheck`.
Treat an unrelated pathless road injected with a reserved bridge name as a defensive
test fixture. Normal creation claims an unused UUID and binds its own asset paths.

Single and bulk file deletion use the same exact directory name, lowercase `b`
followed by 8-4-4-4-12 hexadecimal digits separated by hyphens. The main network
and any carried deck share that directory. A deck suffix never identifies another
directory to delete. No bridge metadata or asset pack is needed to select it.
The durable intent and verified normal-exit rules still apply. After an interrupted
exit, exclude the bridge and resume pending cleanup at the next eligible exit.

### Owned structures and shared nodes

```mermaid
flowchart TD
    A[Confirm removal in this world] --> B[Collect real topology and native owner links]
    B --> C{SubNet and SubObject links consistent?}
    C -->|No| D[Reject before mutation and apply cancellation rules]
    C -->|Yes| J[Record the plan before the first map change]
    J --> E[Transfer shared nodes and mark only retiring topology]
    E --> F[Wait for native cleanup of observed children]
    F --> G{Any observed or late child still dependent on a retiring owner?}
    G -->|Yes| H[Keep observations and files pending]
    H -->|Retry in this world| B
    H -->|World change| K[Discard observations and map consent]
    G -->|No| I[Recheck before native UI hiding and at final verification]
    I --> J2{Entire request still clear?}
    J2 -->|No| H
    J2 -->|Yes| K2[Commit logical completion and retain identities for the exit check]
    K2 -->|World change| K
```

For a retiring parent, verify that native `SubNet` processing can read the
`ConnectedEdge` entries of each child, including a child already marked for deletion.
Before flagging any network as updated or deleted, verify its own prefab and the native
buffers used to read endpoints, intermediate nodes and connected edges. An attached
object can cause an external owner to be queued for native processing. Validate that
owner's chain, prefab and subobject buffer, including when the selected bridge has no
claim over the attached object.

A shared node listed by a retiring parent must have a surviving connection in its buffer as well as a real
edge with matching endpoints. Removing `Owner` alone does not change the parent's
`SubNet` entry. Reject a stale or ambiguous relationship before the first map mutation.

### Generic attachment removal

Use one relationship-based planner for all bridges and quasi-bridges. Never
dispatch deletion by style, prototype name, service, DLC or simulation specialty.
Extend a shared relationship rule when a new ownership pattern appears. Use
the same preflight, mutation and observation path for single and bulk requests.

Start with confirmed retiring instances. A private reverse owner requires a
matching network identity, an edge Owner and the owner's reciprocal SubNet.
Validate declared MakeOwner placements and required paired endpoints. Follow
InstalledUpgrade recursively only through live private upgrades with matching
Owner links. A ServiceUpgrade host list, nearby building, attachment or
auxiliary prefab reference alone grants no deletion authority. Preserve
external hosts and their unrelated upgrades. Reject conflicting, missing
required, cyclic or changed links before the first mutation.

Mark confirmed private owners and their installed extensions alongside the
retiring network. Leave ordinary SubObject descendants and reciprocally owned
auxiliary SubNet elements to native cleanup and observe them until removed.
Verify real external edge endpoints against node buffers before handing off
shared connections. Never promote a shared network, dependency or public
building to a direct target. Check each attachment against its own network
even when both owners are selected in the same batch.

For a confirmed topology change, identify piers and other structures through the retiring
instance's native `Owner` and `SubObject` relationships. Compare the forward buffers and
reverse links. Observe owned static objects, network objects, pillars and their nested
children separately from direct deletion targets. A buffer may contain an externally
owned attachment. Preserve that object and refuse retirement if its surviving owner
still needs a private asset.

On a shared junction, a matching bridge UUID or support prefab alone establishes no
relationship to the bridge instance being removed. Wait for a private support only when
the instance ownership chain is confirmed and the support's asset identity matches
an actual retiring network. Capture the retiring node's own PrefabRef before handoff,
even after its last bridge edge disappears. For an exclusively retiring parent, reciprocal
Owner and SubObject links prove instance ownership independently of the support
asset's source. Observe native release without deleting the support directly or
extending deletion authority to its source files.
A junction can carry supports from another retiring
edge besides the one matching its original `PrefabRef`. For this additional origin
require both a real endpoint and a reciprocal `ConnectedEdge` entry. A node
owned by one retiring incident edge can host supports from any number of other
retiring incident edges. Process the node once, transferring it to a surviving
network if one remains. Track each support against its own origin through shutdown.
Ownership checks are non-throwing. Return a validation result for inconsistent
links before mutation and use the normal rejection path without an I/O exception. During bulk removal,
membership in the same batch cannot replace this per-network check. Exclude built-in,
read-only and dependency assets from private support identification. Preserve ordinary
supports, supports belonging to a different bridge instance and supports without a confirmed owner link.
Exclude them from both deletion and the wait for native cleanup. If native junction rebuilding
would affect an identified private pier belonging to another bridge, reject the operation
before mutation and retain the affected resources. Exclude preview objects,
prefab entities and composition caches. Never infer ownership from proximity or appearance.

Let native systems remove the structures. A `Deleted` tag or the disappearance of network
edges alone is insufficient. Retain the original versioned entity identities through single
and batch retirement. At each native completion check, include late siblings and nested
descendants even when their parent is still waiting for destruction. When the parent has
already disappeared, use its previously confirmed versioned entity handle to trace late
children. A reused entity index alone cannot establish that link. Traverse retained
anchors without requiring them to disappear. Track a reused child until final verification.
At each check establish its live receiving owner, reverse link and independent initialized
prefab. Check the receiving network and the observed child's private prefab against
the entire set being retired. If a pier from A becomes private to B, it may survive
removal of A alone. When both retire, the same pier still prevents completion. A
temporary handoff cannot discharge a child that later depends on a retiring bridge
or loses its receiving link. Limit this check to the observed topology and preserve
unrelated supports.

Record each applied plan with its original owners before the first map write. Keep it
across handoffs, waits and failures, even after the network disappears. A new single
or batch request must check every earlier plan for its targets. Poll all matching plans
even when one is still waiting. A retry in the same world includes previously observed
map-only owners whose roots have disappeared. Recheck every captured owner at batch
completion, including those that previously passed. Require native readiness, durable
intent and clear construction menus again. A returning edge, node or private child,
a missing receiving link or an unfinished sibling prevents the batch from committing its
provisional completions. No provisional result authorizes shutdown cleanup.
After the corresponding final check, release the completed removal plan and retain
the versioned identities of observed networks, anchors and transferred children for
the [exit check](#normal-shutdown-cleanup-workflow). Keep shared plans for the
remaining owners. Discard all observations and map consent on world change.
Never use this operation to scan saves or remove orphan objects on load. Objects that
lost all links to the confirmed topology cannot be identified safely by position or appearance.

Exercise complete and broken links, delayed native cleanup, foreign attachments, private
and unrelated supports on surviving nodes, same-UUID supports with no instance link,
different owners in a single batch and stale or destroyed connections using
`tools/InstanceRemovalCheck`. Isolated tests verify the mod's decisions. Verify real native
cascades and saving after removal separately in the game.

## Completion, errors and verification

```mermaid
flowchart TD
    A[Evaluate captured logical deletion result] --> B{Failed?}
    B -->|Yes| C[Retain intent and exclusion; diagnose remaining targets]
    B -->|No| D{Confirmed settings remove-all request?}
    D -->|Yes| E[Show one localized success notice]
    D -->|No| F[Complete silently]
    E --> G[Retain deferred physical-cleanup state]
    F --> G
```

Keep the **pre-deletion confirmation** and interactive failure notices. Successful
single deletion, management multi-select deletion and startup resumption are silent,
regardless of the number of selected bridges. Only the **settings remove-all** action
shows one localized success popup after the entire confirmed batch passes map, catalogue
and management-list checks. Its entire body is "Cleanup successful" with the corresponding
concise translation in each supported language. Include no pending-exit explanation.
An empty confirmed settings batch also succeeds. Cancellation or failure never displays
success. Never replay the popup across UI or world transitions. Retain the irreversible
deletion warning in the confirmation without adding pending-exit text.

Exclude each confirmed target promptly. Coalesce full catalogue publication at batch
completion, including terminal failure, while keeping per-owner progress and exclusion
current. Keep logical completion and physical cleanup separate. Startup tombstone
handling and eventual physical cleanup add no success popup, self-check result, progress
count or restart request. Waiting for normal exit is an ordinary pending state.

After mutation begins, keep durable intent and files on logical failure, maintain catalogue exclusion, and log an ERROR with owner/batch identity, failed stage and remaining targets. Interactive requests may show their normal failure notice; startup tombstone handling retains pending state and diagnostic logs only, with no popup, restart request or self-check summary/progress contribution. A legitimate save/load pause is not failure, but work must not become an indefinitely silent retry: distinguish paused, pending and failed states and diagnose stalled logical work. Cleanup failure records the affected owner and error and remains pending; it must never be reported as successful file removal. No failure may resurrect a tombstoned bridge or destroy a surviving bridge's shared resources.

Implementation verification must cover cancellation, durable-write failure, active/paused city and editor contexts, main-menu deletion, transitions, shared junctions and native consumers, verified normal-shutdown ordering, renderer/VT/save-job release, callback reentrancy, mod unload and world-transition exclusion, crash/forced-termination/power-loss recovery, overlapping game instances, locked files, marker-write and ledger-write failures, partial cleanup after marker removal, already absent directories, map-only owners and legacy records. Verify both management and road-creation exclusion after catalogue rebuild and restart, and verify that startup tombstone handling emits no UI notice, restart request or self-check result/progress count on success or failure. Use isolated fixtures rather than deleting player bridges. Separate actual native tests from pending live-game acceptance. All user-visible status changes require complete translations in every supported language.

<a id="deletion-all-bridges"></a>

## All bridges

The settings action remains available during loading, inspection and saving. Coalesce repeated clicks into one confirmation. Cancellation has no effects. On confirmation, snapshot exact immediate `ImportedData/b{UUID}` directory names, including unplaced and unregistered owners; skip flat historical files and nested matches. In a city or editor, include the relevant placed Bridge Builder networks without a directory. Do not select filesystem targets from the current map or registry instead of the directory snapshot. Preserve owners created after confirmation.

If serialization is active, the settings action accepts directory intent immediately.
Retain overlapping saves independently. Associate a start notification with the
task returned by that invocation of `GameManager.Save`. Wait for the task to finish,
including fault or cancellation, without altering its result. When the task cannot
be observed, wait for the paired end notification by name. Idle state or completion
of unrelated work in `SaveLoadGame` cannot release a recovery save. A world change
cannot clear the wait. Also wait until the native `SaveGameSystem` is no longer
enabled before inspecting placed networks or mutating the world. Do not expire pending cleanup. On world change rebuild the barrier, discard pending placed
discovery and account for successful silent retirements exactly once.

Before changing any map or native catalogue state, verify each confirmed directory owner's
marker and applicable identity evidence. Persist outside intent for each map-only owner.
If recording fails partway, apply the preflight cancellation rules to new or renewed records,
diagnose remaining intent and stop before map removal.

Apply the single-bridge rules to every recorded target. The **whole-batch map-removal
barrier** requires verified removal of all confirmed placed bridges and their owned piers
before finalizing native group hiding or declaring any owner logically complete. Preserve
ordinary roads and shared junctions. Keep all prefab and resource registrations intact.
Defer physical cleanup of every target directory to verified normal shutdown.

```mermaid
flowchart TD
    A[Confirm and snapshot target UUIDs] --> B{All applicable markers, identities and map-only records verified?}
    B -->|No| X[Report partial recording error; do not start map removal]
    B -->|Yes| C[Exclude targets from management and road creation]
    C --> S{Save notifications resolved and native serializer idle?}
    S -->|No| W[Keep waiting for native cleanup]
    W --> S
    S -->|Yes| D[At safe phases remove confirmed bridges and owned piers]
    D --> E{Whole map batch and owned structures verified clear?}
    E -->|No| Y[Keep durable records and files; report remaining UUIDs]
    E -->|Yes or main menu| F[Release selections and hide owned UI entries while retaining registrations]
    F --> G{All targets still clear of map references, private children and catalogue entries?}
    G -->|No| Y
    G -->|Yes| H[Show settings success once and keep pending file state]
    H --> I[Check each owner's eligibility under the normal-shutdown workflow]
    I -->|Verified absent after cleanup| J[Clear only that owner's ledger entry]
    I -->|Blocked or incomplete| K[Retain intent and remaining files]
```

Verify completion against the captured batch. A remaining target in the map, management
list or road-creation catalogue prevents logical success. At terminal failure log a
stage-specific ERROR with the count and UUIDs. Canceled requests produce no success
dialog. A confirmed empty settings batch uses the same concise success popup. Keep
partial progress distinct from a verified logical result. Once a batch passes final
verification, shutdown cleanup can complete owners independently. Failed owners retain
their records without undoing completed removals or touching unrelated directories.


## Single-owner deletion workflow

The [deletion contract](../contracts/deletion-contract.md) governs confirmation and
logical removal. The [normal-shutdown workflow](#normal-shutdown-cleanup-workflow)
applies to every completed request.

```mermaid
flowchart TD
    A[Confirm one UUID] --> Q{Owner directory exists?}
    Q -->|Yes| B{Owner marker and applicable identity evidence durable and verified?}
    Q -->|No| M[For map-only owner persist outside intent instead]
    M --> N{Outside record durable?}
    N -->|No| X
    N -->|Yes| C
    B -->|No| X[Report error without applying deletion]
    B -->|Yes| C[Hide from management and road creation; stop placement and preview]
    C --> D[At safe native phases remove the confirmed bridge and its owned piers]
    D --> E{Map removal and structure cleanup verified?}
    E -->|Failure| Y[Keep marker or outside record and files; report logical-stage error]
    E -->|Yes or no placed instances| F[Release selections and hide owned UI entries while retaining registrations]
    F --> G{Map clear and target unavailable for management and placement?}
    G -->|No| Y
    G -->|Yes| H[Silently complete logical deletion; files pending safe shutdown]
    H --> I[Internal synchronous cleanup at verified shutdown boundary]
```

## Normal-shutdown cleanup workflow

The [shutdown conditions](../contracts/deletion-contract.md#deletion-normal-shutdown-physical-cleanup)
apply to single and bulk deletion, resumed intent and failed-creation tombstones.

At mod disposal during committed normal shutdown, first confirm serialization is
idle. For logical completions in the current city or editor, recheck placed network
references and the retained structural links while that world remains readable.
Include private supports that reappeared under observed anchors and children whose
receiving prefab has since changed. When successive removals reuse a junction,
retain each observed origin so a later handoff cannot hide an earlier owner's
returning support. Revoke eligibility for any affected owner.
If the check cannot run safely, keep the records and files pending. No world
mutation, new map permission or physical cleanup occurs at this stage. A main-menu
completion has no placed instances to inspect. World changes discard the old check
and require verification in the new context.

```mermaid
flowchart TD
    A[Confirmed marker or outside record; logical removal complete] --> B[Normal application shutdown begins]
    B --> R{Serialization idle and current map still clear where applicable?}
    R -->|No or uncertain| P
    R -->|Yes| C{Native consumers quiesced, files released and ordered callback available?}
    C -->|No or callback skipped| P[Keep durable intent and files pending]
    C -->|Yes| D{Unblocked ordinary owner, valid intent and competing readers excluded?}
    D -->|No| P
    D -->|Yes| L{Owner UUID durably committed to outside ledger?}
    L -->|No| P
    L -->|Yes| E[Inside callback synchronously delete exact UUID directory if present]
    E --> F{Directory verified absent?}
    F -->|No or interrupted| P
    F -->|Yes| G[Remove unchanged identity evidence and clear the completed ledger entry]
    P --> H[Next enabled startup checks owner mappings before resuming deletion silently]
    H --> I{Logical completion verified in this world?}
    I -->|No| P
    I -->|Yes| B
```
