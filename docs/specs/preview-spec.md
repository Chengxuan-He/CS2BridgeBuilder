# Bridge preview specification

After yielding during renderer initialization, start work only for a live renderer
and a current preview revision. Ignore completions from a replaced renderer even
if the viewport returns to its previous width during the same revision.

Required companion: [Preview Contract](../contracts/preview-contract.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](../contracts/reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="preview-contents"></a>

## Contents

- [1. Scope and authority](../contracts/preview-contract.md#preview-1-scope-and-authority)
- [2. Preview identity and entry points](preview-spec.md#preview-2-preview-identity-and-entry-points)
- [3. Complete bridge assembly](preview-spec.md#preview-3-complete-bridge-assembly)
- [4. Movable bridges](preview-spec.md#preview-4-movable-bridges)
- [5. Geometry and appearance fidelity](preview-spec.md#preview-5-geometry-and-appearance-fidelity)
- [6. Materials and temporary resource ownership](../contracts/preview-contract.md#preview-6-materials-and-temporary-resource-ownership)
- [Surface lease lifecycle](#surface-lease-lifecycle)
- [7. Rendering, framing and performance](preview-spec.md#preview-7-rendering-framing-and-performance)
- [8. UI and errors](preview-spec.md#preview-8-ui-and-errors)
- [9. Verification and change scope](preview-spec.md#preview-9-verification-and-change-scope)
- [10. Supporting records](preview-spec.md#preview-10-supporting-records)

<a id="preview-2-preview-identity-and-entry-points"></a>

## Preview identity and entry points

```mermaid
flowchart TD
    A[Preview request] --> B{Creation or management?}
    B -->|Creation| C[Selected options through formal generator route]
    B -->|Management| D[Borrow exact stored UUID graph read-only]
    C --> E[Publish only if request identity remains current]
    D --> E
    A -->|Selection changes| F[Invalidate earlier request]
    A -->|World changes| G[Clear outgoing requests and pending publication callbacks]
    G --> H[Start the new catalogue loading cycle]
```

- Creation previews use the selected road or track, bridge style, supported deck arrangement and
  direction through the same recipe and generator route as formal creation. A catalogue icon or
  generic road model is not a substitute for the requested bridge.
- Management previews show the existing bridge by its exact UUID and stored arrangement. Borrow
  its asset graph read-only; do not regenerate it from a recipe or replace its persisted data.
- Every registered style participates in preview regardless of implementation completeness.
  Do not hide or disable preview, display unfinished-style notices, or substitute another style.
  A missing generator route raises ERROR through the ordinary failure path.
- Selection changes invalidate earlier requests. A late render must not overwrite the current
  selection. Include geometry-affecting options, including lower-deck direction, in preview identity.
- On world preload, cancel preview and material preparation. Drop queued road selections,
  catalogue refreshes, creation, activation, rename, palette and removal requests. Clear the
  outgoing status, creation reservations and deferred publication callbacks. Resume the UI queue
  only when loading finishes in a game or editor world. Keep saved bridge
  assets, shared dependencies and durable removal records under their existing owners.
- Search, filters and locale changes must not regenerate an unchanged bridge. Keep identity keys
  unlocalized; use the project's localization system for visible labels and dialogs.

## Surface lease lifecycle

```mermaid
flowchart TD
    A[Acquire temporary native Surface lease] --> B[Use request-owned preview resources]
    B --> C[Dispose or unwind failure cancellation or selection change]
    C --> D{Existing active VT reservation?}
    D -->|Yes| E[Preserve same reservation through public PreRegisterToVT]
    D -->|No| F[Release only the acquired lease]
    E --> F
    F --> G[Native rendering uses active or pre-reserved lookup]
    H[Native VT reset] --> I[Native owner clears both lookup slots and re-registers]
```

Before releasing a temporary `SurfaceAsset` material or property lease, preserve any existing
`VTAtlassingInfos` through the public `PreRegisterToVT` API. Preserve the same reservation;
do not allocate another atlas region. Native last-data-reference unload clears the active lookup
without freeing its streaming reservation. The native pre-reserved slot keeps that reservation
reachable after ordinary balanced `Load`/`Unload` or `LoadProperties`/`UnloadProperties` calls.
Do not hold a permanent extra reference to prevent cleanup.

Use the same release ordering for normal disposal, failed acquisition, cancellation, panel closure
and selection replacement. Release only references actually acquired. Rendering must work both
without a map object using the source material and with an existing native user; a map object's
extra reference must not be an initialization prerequisite. Ordinary creation without a preview
continues through its native resource lifecycle, without a separate repair path.

Native VT initialization/reset owns invalidation and re-registration. It clears both active and
pre-reserved slots. Do not retain a private copy across reset or restore an old reservation afterward.
No material-property rewriting, fixed delay, load retry, forced streaming reset, per-frame repair,
saved-asset migration or city-state persistence may substitute for correct lease ownership.

Acceptance covers cold and warm maps, repeated preview creation/disposal, failure cleanup,
cancellation and native reset with a new reservation. Check balanced references, identity of the
preserved reservation, no duplicate allocation, and removal of both slots on reset. An absent
`SurfaceAsset` object instance alone is not a rendering failure: native managed batches may own
their material separately. Distinguish native template identity from an actual fallback identity.
Source-linked lifecycle fixtures and real native API inspection supplement, but do not replace,
human cold-map appearance acceptance. The [incident record](../archive/incidents/preview-vt-last-reference-20261208.md)
provides the inspected native API provenance and bounded acceptance evidence.

## Color-only preview refresh

```mermaid
flowchart TD
A[Selected bridge and retained preview scene] --> B[Native whole-bridge color edit creates draft revision]
B --> C[Update existing palette and render state]
C --> D[Rerender retained scene]
D --> E{Same selection and newer than displayed frame?}
E -->|Yes| F[Decode back image and atomically replace retained front]
E -->|No| G[Discard stale image]
F --> J{Newer color pending?}
J -->|Yes| C
B --> H[Native edit commit]
H --> I[Creation draft or management asset persistence]
```

[Bridge color controls](ui-spec.md#bridge-component-color-editing) have a color-only refresh
path separate from initial geometry assembly. Once the preview is assembled, changing a color
updates its existing palette/render state and rerenders that scene in real time. Preserve the
camera, framing, geometry, renderer and material resources. Do not call bridge generation,
rebuild meshes or topology, create or clone materials, extract textures, compile shaders or
regenerate assets for a color-only change. Initial ordinary scene assembly retains its existing
authorized resource realization; this is not a prohibition on preparing the first preview.

Publish the selected bridge's editable palette before geometry assembly completes. Appearance
selection is not an image-readiness event. Preserve current draft edits throughout pending
generation and apply the latest draft when the initial scene is rendered; neither a completed
generator nor a late previous-selection result may replace it with source defaults.

Keep geometry/selection identity separate from monotonically ordered appearance revisions.
Every native picker change requests a live redraw; closing the picker is a separate commit, not
the trigger for preview. Coalesce pending samples to the latest palette while a capture is busy,
then start that pending palette promptly. Publish completed frames during a continuous drag even
when newer samples are pending, in monotonically increasing rendered-revision order for the same
selection. Never let an older completion replace a newer displayed frame. Strict equality with
the newest pending sample must not starve intermediate display. Retain the front image unchanged
until the back image has completed GPU rendering and UI decoding, then swap atomically. A color
edit must not clear the image, replace it with a spinner or expose an undecoded replacement.
Keep a replacement image hidden until both decoding and its final viewport position/dimensions
are ready. The first visible image must not pass through a default-size or misplaced layout.
Presentation-window readiness follows the [UI first-visible-frame rule](ui-spec.md#bridge-component-color-editing).
Retain resources until outstanding draws finish.
A genuine geometry, selection or world change follows normal cancellation and disposal.
A deferred deletion callback may clear only the preview still associated with its retiring
UUID. If the player switched to a different bridge, preserve that bridge's image request,
loading state and palette even when the first frame has yet to arrive. Exercise the switch
between confirmation and late cleanup and check that the new preview finishes.

Management borrows the saved graph read-only for preview. Its preview color state is private and
must not mutate borrowed materials or persist a transient picker sample. Native edit commit is a
separate [asset persistence operation](persistence-spec.md#generated-asset-colors); it is not a
side effect of rendering. Creation keeps the draft until a creation action consumes it. Neither
path invents a custom Save control. Copy and Reset use the bridge's current and principal-structure original palettes, not an image-derived estimate.

Verify rapid edits with deliberately out-of-order completion, selection changes and closing during
a draw. Record unchanged geometry/material identities and camera state, zero generator/material
creation/clone/texture/compiler calls for repeated color edits, and the latest displayed revision.
Check native object and non-DOTS network shader consumers, all eligible structural parts,
material slots, structural nodes and LODs while unrelated parts and saved preview inputs remain
unchanged. Offline state checks do not establish native picker responsiveness or in-game pixels.

<a id="preview-3-complete-bridge-assembly"></a>

## Complete bridge assembly

```mermaid
flowchart TD
    A[Snapshot selected native graph] --> B[Establish private connected continuation context]
    B --> C[Initialize pre-pack composition and native course]
    C --> D[Evaluate segment states and selected pieces]
    D --> E[Assemble root objects and each selected piece-object occurrence]
    E --> F[Include anchored endpoint attachments; omit continuation road surfaces]
```

The preview must show a coherent bridge, including its road surface, markings, structural members,
supports and visible attachments. Assemble native conditional pieces and actual object graphs;
do not stretch source network meshes as if they were ordinary object meshes.

Preserve fixed-segment order, lengths, requirements and placement rules. Evaluate each segment's
state independently. Respect native mesh states, stacked supports and placeholder selection.
A meshless parent can legitimately have visible children; an inactive mesh is not a missing asset.
Missing required geometry or material data is an error, not permission to show a partial bridge.

Root pillar placeholder selection uses the native network's `NetGeometryData.m_ElevatedWidth`,
as native sub-object creation and alignment do. Composition width can include overhead structure;
it is not the road width for ranking horizontal replacements or spacing paired vertical pillars.
Use the actual sampled network value, preserving native candidates and requirements. Do not fix
an incorrectly selected replacement by excluding a mod/name, hiding its children, or moving the
prototype's support offset. Diagnose the selected parent and every child draw together.

Traverse `NetPieceObjects` on every selected network piece, including overhead and meshless
carrier pieces. Evaluate each occurrence's native requirements, probability, spacing, offsets,
rotation and curve alignment in the corresponding edge/node context. Include the referenced
objects and their visible descendants through the common object assembly path. A repeated
piece object is distinct from a root `NetSubObjects` placement; do not omit it or draw either
occurrence twice. Preserve selected conditional composition and authored placement semantics
instead of adding a bridge-specific preview replacement. Snapshot native inputs on the main
thread and prepare detached placement arithmetic on bounded workers before native assembly.

For double-deck bridges, show both decks with their stored separation, offsets and direction.
Use a real supported double-deck arrangement. Do not invent an extra deck or alter its height
for presentation convenience.

The current illustrative course uses a main-deck elevation of 30 m above flat presentation ground.
This is a preview setting, not a modification of the bridge's permitted construction elevations,
terrain behavior or saved geometry. The preview is not a city simulation or an audit sample.

Present fixed spans and movable approaches as continuing networks, not isolated dead-end roads.
Their visible ends must not acquire rounded road caps merely because the presentation course
stops there. Establish connected continuation context in the private native topology before
composition and endpoint geometry are calculated. Do not draw continuation road surfaces or include
those surfaces in camera bounds. Boundary object occurrences follow the visible-domain rule below.
Keep the visible span's real native node/edge transforms, structural node
pieces, supports and attachments; removing all node geometry or node objects is not a valid fix.
Do not create surplus internal nodes or duplicate their geometry merely to assemble the preview.
Internal nodes must correspond to actual required native span or mechanism boundaries; shared
boundaries retain one node identity and only their required native geometry occurrences.
This presentation topology does not modify the generated prefab, the city or saved bridge assets.

Use one longitudinal placement and visible-domain convention for the selected road surface,
lane meshes, paint, node composition and structural attachments. Derive both endpoint transforms
from the same native course. Retain pre-pack piece records for native initialization: native
composition packing mutates offsets and must not receive already packed records. Road rendering,
lane adjacency/marking selection and object placement must use the same initialized composition
and its presentation boundaries. Continuation context must not leak an extra
road panel or marking segment into only one visible end. Include native structural object occurrences
on adjacent context edges when their anchors belong to the visible course, including its endpoints;
retain each whole object, including its authored extension beyond the presentation cut. Do not clip
load-bearing members or fabricate dead-end requirements to fill a missing boundary occurrence.
Preserve genuine prototype asymmetry
and native endpoint requirements; do not mirror geometry or discard structural node pieces merely
to make an image symmetric. Test both ends, reversed direction and successive visible spans.

<a id="preview-4-movable-bridges"></a>

## Movable bridges

```mermaid
flowchart TD
    A[Resolve native mechanism and approach arrangement] --> B[Assemble both approaches and complete mechanism]
    B --> C[Evaluate native skeleton and attachment relationships]
    C --> D[Pose moving parts open; keep fixed parts stationary]
    D --> E[Expand bounds without changing persisted or city state]
```

A movable preview must simultaneously show:

1. The approach bridge section on each end, with the relevant stationary structure and supports.
2. The complete central mechanism, including its fixed parts.
3. The moving parts in their open pose, with their attached road, markings and mounted objects.

Do not return a mechanism-only scene or an ordinary closed road spanning the opening. Do not add
stationary road geometry or ordinary intermediate supports inside the shipping opening.

Derive the crossing extent, transition alignment and approach arrangement from the generated
network and its measured native mechanism data. Do not assume one bridge family's span, hinge,
opening angle, lift height or section mapping applies to another. Presentation span selection
must preserve the native placement rules and maintain continuous fixed approach joins.

Evaluate the native procedural skeleton and its parent/connection relationships. Rotate bascule
leaves around their authored hinges; translate lift spans according to their native motion data.
Fixed towers, supports and control buildings remain fixed. Attachments follow their correct
parent transforms. Expand render and camera bounds to include the open pose.

Ordinary nested attachment meshes use the same request-owned recursive placement plan and
mechanism skeleton as formal creation. Metadata-only native carriers must not draw the merged
visuals again, but traversal must retain their exceptional descendants. Conditional visibility,
actual independent animation, instance-color/emissive attachments and light effects retain their
native attachment behavior under [movable contract section 19](movable-spec.md#movable-19-common-motion-stacking-visibility-and-underside). Do not preselect probabilistic
branches permanently merely to make preview deterministic.

Opening is temporary presentation state. It must not rewrite the generated prefab, drive city
traffic signals, open placed bridges, or imply that shipping compatibility has been verified.

<a id="preview-5-geometry-and-appearance-fidelity"></a>

## Geometry and appearance fidelity

See [Scope and authority](../contracts/material-contract.md#material-scope-and-authority).

Use the generated bridge's geometry and native material behavior. Preserve source vertex formats,
material-slot semantics, normals, transparency and required LOD relationships except for the
conversions explicitly required by the generation contracts. Rigid geometry retains its original
UVs where permitted by the material contract; processed movable-road surfaces use the same
source-density tiled, unpainted materials as formal generation at every LOD. Deformed geometry
uses the same applicable measured mapping and original or prepared material as formal generation.
Preserve normal selected-road paint and lane-aligned fixed-width wear. Unchanged UV values must not be used to justify stretched
textures. Preview must not introduce additional approximations.

Fixed-network previews retain the selected road's actual marking assets, conditional lane/submesh
selection, colors, UV projection, native repeat length and phase, and decal/receiver rendering
protocol. Include the native dashed/solid lines, arrows and other markings selected by that road
and course state; do not replace them with generic lines or infer artwork from lane counts.
Trace missing or incorrect markings through sampled lanes, native flags, geometry, materials and
the isolated render path. Use the same visible course boundaries as the road surface. The movable
road appearance exceptions above remain scoped to their existing generation rules.

### Native lane inputs

Use the registered piece's native lane buffer when present. A registered piece without
a buffer contributes no lanes, even if authoring references remain. Resolve active lane
records on unregistered preview pieces through the source registry. Only private entities
and archetypes may enter composition, lane creation or catenary adjustment. Reserve each
private identity once, populate the dependency graph iteratively, then read linked records.
Traverse private render LODs without recursion and preserve stable descending index count.

Before the native composition job, resolve the network, selected pieces and the lane
records read by the edge or crossing path. Every referenced piece lane requires a live
entity with `NetLaneData`, initialized lane archetypes and the native components consumed
by its flags. Follow auxiliary, secondary and replacement lanes without recursive calls.
Preserve optional empty references, including the native empty crossing sentinel, and
allow shared descendants. Apply the same rule before the straight preview's direct
`AddCompositionLanes` call, omitting the auxiliary expansion that this path never runs.
Once native grouping has selected a combined road and track master, require its road
replacement before edge lane creation. Report the affected section, piece and lane slot on a bad
piece lane and stop that private build without publishing a partial course. Return the
reason through lane extraction to the operation report. The preview lane builder must
not log a second warning or panel error. Never repair
the source city or synthesize a replacement lane. Exercise this boundary with
`tools/CheckPreviewNativeLaneImport.ps1`; its managed fixtures do not prove game rendering.

Perforated grating in an original bridge is not inherently damaged geometry. Distinguish it from
missing triangles, stretching, overlapping surfaces and material errors using original and actual
generated data. The current selected-road conversion replaces donor road surfaces with the selected
road's surfaces. This specification does not change that rule to retain donor sidewalks. Any such
change requires a separate explicit requirement and corresponding generation work.

Do not hide a generation defect with preview-only replacement geometry, depth adjustments,
material substitution or omitted components. A correct preview must not conceal an incorrect
persisted bridge. Conversely, diagnose preview-only failures independently from saved geometry.

### Presentation beam cross-section caps

At both outer presentation ends, add temporary solid cross-section faces only within the actual
road-deck beam profile, including railway, subway, tram, pathway and mixed selected networks.
Eligibility follows their actual composed beam, not a road-name or network-type whitelist.
This is a scoped presentation exception to the geometry-fidelity rule
above, not a repair or replacement of generated bridge structure. Derive the profile from the
selected road's actual composed geometry at that cut, retaining beam thickness, sidewalk contours,
asymmetry and genuine voids. Do not substitute an envelope rectangle or fill arch openings,
railing gaps, median openings or spaces between supports. Native layer labels alone do not
establish that an arbitrary disconnected face belongs to the solid beam.
An attached railing or other boundary branch must not suppress an otherwise closed beam
cross-section. Preserve real gaps between separate track-support beams and overhead wires.
When native surface and bottom sheets terminate at the same lateral coordinate, close that
beam boundary independently at its evidenced top and bottom endpoints. Never bridge a lateral
gap between different sheet domains. Retraced open branches are not bounded faces; cross-section
acceptance must check the final indexed triangle areas, not merely a nonzero strip count.

Prefer compatible native end faces when their actual geometry and material protocol match the
presentation cut. Otherwise construct only the evidenced beam cross-section. Reuse the corresponding
beam material, source textures and physical sampling density; preserve its native vertex and
rendering protocol. No new UI control or bridge-name-specific cap recipe is required. Apply the
same common path to both ends, supported deck arrangements and corresponding rendered LODs.

Caps create no extra nodes, spans, supports or continuation road surfaces. They are private draw
resources, never added to the generated prefab, city network, saved owner or exported asset graph.
Include their actual visible geometry in the existing centred framing calculation. Dispose them
with the preview on cancellation, replacement and closure after outstanding rendering has finished.
Verify the actual selected-road cross-section, orientation, void preservation, material mapping,
both ends and isolation from permanent output; a successful build is not visual acceptance.

### Lane geometry at presentation boundaries

Rails, sleepers and other selected-network lane visuals must end within the same presentation
domain as their supporting road or track surface. Connected continuation context must not draw
the outward half of an endpoint node lane. Apply the common boundary rule independently to
both ends and both deck directions; preserve native interior lanes, track layout, materials,
sampling and supported overhead supply. Do not extend the deck, add nodes, hide entire tracks
or alter generated/saved lane topology to conceal a preview overrun. Presentation clipping is
private preview geometry and must not change the source mesh or native city rendering.

<a id="preview-7-rendering-framing-and-performance"></a>

## Rendering, framing and performance

```mermaid
flowchart TD
    A[Frame complete posed assembly] --> B[Render isolated transparent viewport]
    B --> C[Wait for actual render and GPU completion]
    C --> D[Read back current request image]
    D --> E[Reuse current preview for unchanged inputs]
```

- Frame the complete bridge with its open moving parts and both ends visible. Include attachments
  and deformed bounds; normalized network bounds are insufficient. Do not crop required geometry.
  Centre the complete visible bridge in both viewport axes. Frame actual rendered geometry in
  the camera basis; invisible continuation context and unused native bounds must not displace
  its centre. Preserve genuine asymmetry without moving individual structural parts for framing.
- Use an isolated presentation scene and camera, with a transparent background and readable colors.
  Preserve translucent and cutout surfaces; do not use color-key transparency or repaint materials.
- Preview lighting must be independent of the city. The existing independent-shadow requirement
  remains; any implementation limitation must be recorded rather than silently treated as compliant.
  Do not modify city lights, camera settings, global HDRP settings or engine shadow code.
- Submit rendering and GPU readback in the proper engine-frame order. Do not capture before the
  relevant rendering work has completed or reuse stale pixels as a successful result.
- Keep the current preview for unchanged inputs; do not cache generated bridge results for later
  creation. Choose CPU/GPU execution from measured cost and native API affinity; overlap independent work where thread affinity and resource ownership permit.
  Record measured timings when investigating stalls. This specification introduces no invented
  latency threshold and does not equate faster generation with visual correctness.

<a id="preview-ready-work-budget-and-detached-background-computation"></a>

## Ready-work budget and detached background computation

```mermaid
flowchart TD
    A[Acquire request leases and main-thread snapshots] --> Q[Await the shared detached worker slot]
    Q -->|Admitted| B[Batch bounded detached CPU stages]
    Q -->|Cancelled while waiting| G[Observe completion and dispose through reachable native cleanup]
    B --> C[Continue dependent CPU work without frame round trip]
    C --> D[Asynchronously dispatch required native work]
    D --> E[Publish current results on native thread]
    B -->|Cancelled while running| F[Reject publication immediately and signal the worker]
    F -->|Worker exits| G
```

Preview uses the same [complete three-LOD road/lane reuse contract](generation-spec.md#generation-reuse-identical-selected-road-computation-across-lods)
as formal generation, independently within each request rather than sharing mutable results
between preview and creation. This includes applicable railway/lane/cable geometry and retained
decal source/material plans, without changing their rendering protocols. Source identity resolution, extraction/unpacking, curve deformation,
appearance/mapping, clipping/binding, grouping/encoding, bounds and final road results are
shared within the request whenever their consumed inputs are identical. Reuse already-compiled
sampling output instead of recompiling LOD1/LOD2 and relying on a later cache. Genuine road
LOD, appearance or motion-domain differences remain distinct; structural LODs remain unchanged.

Keep the main-thread portion minimal: required Unity/ECS/native reads and writes, immutable
snapshots, native publication and GPU API submission. Move every separable pure CPU stage to
bounded workers, including managed decoding, curve/coordinate arithmetic, appearance-domain
calculations, clipping preparation, grouping, encoding preparation, bounds reductions and scene
transform preparation where those operations do not require native APIs. A stage name alone
is not proof of thread safety. Snapshot exact data and scalar semantics first; do not read live
Mesh/Prefab/Surface objects, ECS or native asset registries from a worker. Preserve arithmetic,
ordering and output ownership. Avoid redundant whole-array copies when an existing immutable
snapshot already supplies the required lifetime.

Bound concurrency and suppress nested fan-out so generation does not starve rendering or input.
The shared slot permits one detached job across current and superseded requests, with whole-mesh
work capped at two concurrent jobs within it. Cancel queued jobs before they start. Running lane
cuts check cancellation between instances, triangle groups and attribute channels. Framing checks
between contributions and groups of indices. Release the slot when the worker exits, even on
failure. Keep other eligible calculations off the main thread. Independent pure-data stages may overlap within a measured
bounded schedule. Dependent pure-data stages must continue on workers when their inputs become
ready, without an unnecessary main-thread/frame round trip merely to schedule the next worker.

Route decal volumes separately before decoding lane geometry. Provide the height projection
function with each lane evaluation and invoke it only for a nonzero native projection factor.
Presentation clipping keeps the supplied curve height. Formal deformation samples its receiver.

Batch request-owned lane mesh snapshots before scheduling packed-frame decoding and deformation. Keep dependent decoding and triangle expansion in one bounded worker job instead of returning to the main thread between source meshes. Native reads and releases remain on the main thread; workers receive owned arrays. Preserve source-cache reuse, cancellation leases and exact output ordering. Batch independent decal occurrence volume calculations into one worker dispatch after native source-policy and priority snapshots; apply returned parts in the original stable order on the main thread. Measure dispatch counts and live latency separately.

Private presentation clipping follows the same batching boundary. Snapshot each distinct lane
source mesh once per deck, share its immutable channels across tile occurrences, and calculate
the deck's cuts in one detached batch. Publish results on the native thread in occurrence order,
retaining each curve's culling bounds and releasing private meshes through the existing draw owner.
An unchanged interior occurrence retains its original channels; batching must not alter boundary
intersections, source sampling, material slots or empty-submesh handling.
Cache repeated endpoint evaluations within clipping while retaining the original nonlinear
station function and intersection iteration count. Reuse triangle scratch storage without
changing output ordering or attribute interpolation. For camera framing, evaluate each referenced
vertex once but preserve native bounds accumulation order; unused vertices do not affect framing.
Collect detached mesh framing snapshots during their normal native assembly, rather than delaying
all native reads into one final snapshot burst. Measure them in one request-scoped worker batch
after scene assembly. Immediate skin, beam and other view bounds must occupy their original
positions in the same ordered contribution stream, preserving the exact bounds reduction order.
The batch may retain owned arrays and immutable deformation inputs, never native mesh or resource
references. Transfer these inputs before dispatch; cancellation may dispose the draw owner while
the worker finishes, but must prevent obsolete bounds publication. Do not retain batches across requests.
Preserve request and stage identity for failures. Do not time individual continuations,
worker transitions or frames to log successful preview scheduling. Use a profiler when
investigating dispatch time or worker delays.

The asynchronous native dispatcher drains ready main-thread continuations without an artificial frame budget,
rather than delaying each logical stage by a whole frame. Completed worker results are eligible
at the next available main-thread dispatch point without an additional mandatory frame hold.
Unfinished GPU requests or workers must not busy-poll. Use asynchronous completion
or bounded later-update observation, never synchronous waits or joins on the game thread. GPU
completion/publication still obeys native thread affinity and actual engine-frame ordering.
During profiling, record maximum individual native-step and complete dispatch times; neither measurement implies preemption of native calls.

Acquire parameter/data leases before scheduling workers. Suppress unrelated execution-context
propagation and attach only explicit request data; never expose the preview pump or native
contexts to worker code. Cancellation invalidates publication immediately and does not wait for
a running worker. Retain its arrays and leases until it finishes, observe faults and discard stale
results. Native cleanup stays on a reachable main-thread path even after the original system is
destroyed; a pure-data completion must not call into destroyed Unity/ECS state. One cancelled
request must not clear another request's resources. Formal generation uses the same reusable
stage results and semantics; a synchronous compatibility entry cannot block a continuation
scheduled to its own thread.

Support/network assembly and scene construction must separate source snapshots, pure numerical
plans, bounds/transforms, native graph publication, attachments and composition. Do not classify
an entire mixed helper as an indivisible native operation. Keep remaining native calls measured
and execute their ready stages continuously through the appropriate worker or native dispatcher.

Use the [generation timing boundaries](generation-spec.md#generation-preview-background-execution-and-timing-boundaries):
report wall time, active main-thread/worker work, queue wait, continuation/frame wait and GPU
completion wait from their own observations. Label unmeasured or overlapping intervals. Do not
present elapsed-minus-active time as separately measured scheduling or GPU latency. Test worker
thread identity, bounded concurrency, continuous ready-stage progress and asynchronous host-context dispatch, no polling spin, cancellation
with pending work, repeated supersession behind a blocked worker, lifetime after system destruction
and stale-result suppression, alongside
real-input output equivalence and manual game responsiveness.

**Implementation status:** request-local source and appearance stage reuse now begins with the
sampling result. Detached lane deformation/expansion, composition evaluation, receiver roles,
coverage, appearance grouping/binding, chart projection, final UV output and bounds use worker
jobs in preview. CPU completion wakes the native engine-context dispatcher without artificial frame slicing; the update drain is explicitly logged as fallback when no host context is available. GPU
completion retains asynchronous polling. Native mesh extraction, Surface snapshots, ECS work and native publication remain on the main
thread. Packed vertex streams are copied once per native stream; channel gather and stateless
`NativeMath` array decoding use pinned owned buffers on the worker, without Mesh/ECS access.
The shared request cache does not connect a preview request to a later formal creation.
Offline scheduler and geometry checks do not establish maximum game-frame time. Full live
request stage counts and responsiveness must be checked from game diagnostics; unmeasured
native preparation/publication remains explicit, rather than claimed as background work.

<a id="preview-viewport-sized-capture"></a>

## Viewport-sized capture

```mermaid
flowchart TD
    A[Measure CSS width and pixel ratio] --> B[Debounce physical width; use bounded fallback before measurement]
    B --> C[Round and bound width; derive half-height]
    C --> D[Release old targets and camera]
    D --> E[Rerender existing draw list with supersampling]
    E --> F[Discard obsolete sizes and respect frame completion]
```

Render only the isolated preview viewport. Measure its visible CSS width and device pixel ratio in the UI and report a debounced physical-pixel width to the native renderer. The existing viewport aspect is 2:1. Round width upward to an even pixel and bound it to 64–2048 pixels; derive height as half the width. Before measurement use a bounded 768x384 fallback. Do not allocate a full-screen capture or crop away bridge geometry. Retain full posed camera framing and the existing 2x spatial supersampling plus four subpixel projections, including matching transparent coverage. Resolution changes rerender the existing request-owned draw list without regenerating the bridge. Release the old camera, render targets and stage before replacing them; discard obsolete sizes and preserve cancellation, panel closure and native frame ordering. Report output and raster sizes in render diagnostics. No global city rendering or antialiasing settings may change.

<a id="preview-posed-camera-bounds"></a>

## Posed camera bounds

For procedural moving geometry, camera framing must use indexed vertices transformed by their own native bone indices. Applying every bone to the entire mesh bounds creates nonexistent space and is forbidden. Aggregate framing bounds in the fixed camera basis, including both approaches and mounted objects. The existing bulk skin-transform and bound-reduction path uses the GPU; execution changes must follow measured cost and native API affinity.

<a id="preview-8-ui-and-errors"></a>

## UI and errors

```mermaid
flowchart TD
    A[Current request loading] --> B{Operation outcome?}
    B -->|Success| C[Display current image without frame text]
    B -->|Failure| D[Stop loading and warn in the log. Show a dialog only for file access failures]
    B -->|Superseded| E[Reject stale result without false success]
```

The preview frame contains no text in idle, loading, success or failure states. Loading uses the
explicit loading state. Stop it on failure and reject stale results. Keep the image accessibility
label without exposing broken-image fallback text.

Follow [creation warnings and defaults](generation-spec.md#creation-warnings-and-defaults) when generating previews. Obsolete revisions never show dialogs. After pending work completes, detach retired preview objects before releasing them. A failing cleanup must not block later releases, leak exceptions into the next update or cancel the next request. Permanently
omit the old inline error footer below the action buttons. Messages and controls follow the same
behavior for every registered style, regardless of completeness.

Logs must preserve the request identity, failure stage and underlying exception. Identify the
missing prefab, material slot or resource when known. Do not replace an actual operation failure
with a silent fallback, partial preview or false success. GPU pixel contents are trusted results,
not a runtime visibility or appearance acceptance gate.

<a id="preview-9-verification-and-change-scope"></a>

## Verification and change scope

Inspect the relevant original and generated geometry, component graph, native behavior and logs.
A successful build, an emitted image or valid indices alone does not establish visual acceptance.
Automated geometry, data and serialization checks are allowed; they do not establish visual
acceptance. Do not use computer-control tools. Humans perform the in-game checks.

| Area | Required human check |
| --- | --- |
| Fixed bridge | Complete connected spans, supports, markings and attachments; no clipping |
| Movable bridge | Both approaches and central mechanism visible together; moving parts open; fixed parts stationary |
| Double deck | Both decks visible with correct native separation and selected direction |
| Appearance | Correct surface coverage, grating/transparency, colors and markings; no torn or overlapping surfaces |
| Bounds and LODs | Full open envelope framed; relevant generated near/far geometry consistent |
| Lifecycle | Repeated selection, cancellation, close/reopen and create/manage switching without stale images or leaked resources |
| Isolation | City lighting, source roads, saved bridges and formal asset files remain unchanged by preview |
| Failure | Silent warning with a localized dialog only for file access failures; no inline footer, unfinished notice or partial success |

State separately what was inspected, implemented, built/deployed and visually accepted. Keep unresolved
appearance or animation findings explicit. Preview acceptance does not prove vessel coordination,
traffic clearance or cold-start persistence.

Preview-only or documentation-only changes remove no existing bridges. Code changes require the
project's build/deployment workflow; documentation-only updates require no shutdown or deployment.
Generation changes require recovery only for demonstrably incompatible UUID-owned assets;
a source change alone does not authorize deleting healthy bridges.

<a id="preview-10-supporting-records"></a>

## Supporting records

- [Runtime UI and localization](ui-spec.md) covers selection, loading and dialog behavior.
- [Precompiled material programs](../contracts/material-contract.md#material-dynamically-generated-and-independently-persisted-material-shaders)
  govern stable Surface references, package loading and queue-specific registration.
  Preserve geometry, texture and source ownership.

<a id="movable-preview-and-performance"></a>

## Preview and performance

Follow the [bridge preview specification](../contracts/reading-map.md#bridge-preview-specification). Assemble both fixed
ends and the complete central mechanism in an open pose; frame and centre the complete transformed
assembly, including skinned bounds. Preview and formal creation share geometry and material rules,
but preview does not publish permanent assets. Use the same localized style/name and normal error
handling as other bridges. A missing generator stops preview with a log warning. Do not substitute an ordinary road.

<a id="repository-performance-and-deployment-part-4"></a>

## Request-local preview execution

A queued creation can supersede unfinished preview work for the current selection. Preserve the
selection and its submitted colors. A delayed GPU callback still owns its resources until completion
and cannot replace a newer preview. An identical image in the inactive buffer must be displayable
without waiting for a second load event for the same URL. When selection returns
to the displayed image during a different decode, revoke that pending callback
immediately. A delayed success or failure from the intermediate image cannot
replace or clear the visible frame, or force the displayed image to decode again.

Related requirements: [Development Contract](../contracts/development-contract.md#repository-performance-and-deployment), [Generation Spec](generation-spec.md#repository-performance-and-deployment-part-2), [Development Contract](../contracts/development-contract.md#repository-performance-and-deployment-part-3).

[Request-local road/lane LOD reuse](generation-spec.md#generation-reuse-identical-selected-road-computation-across-lods) covers source resolution through final output. [Preview execution](../contracts/preview-contract.md#preview-continuous-background-generation-and-asynchronous-native-dispatch) uses continuous detached CPU work and asynchronous native dispatch, without artificial frame slicing or a 6 ms budget. Real GPU/render completion may await engine updates. Batch lane decoding/deformation and decal volumes, preserve cancellation and owned data, and render the measured physical viewport with supersampling. These are requirements, not claims of live acceptance.

