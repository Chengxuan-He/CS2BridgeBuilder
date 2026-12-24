# Bridge preview specification

Required companion: [Preview Contract](../contracts/preview-contract.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](../contracts/reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="preview-contents"></a>

## Contents

- [1. Scope and authority](../contracts/preview-contract.md#preview-1-scope-and-authority)
- [2. Preview identity and entry points](preview-spec.md#preview-2-preview-identity-and-entry-points)
- [3. Complete bridge assembly](preview-spec.md#preview-3-complete-bridge-assembly)
  - [Closure and foundations](#common-closure-and-foundation-workflow)
  - [Preview courses](#per-style-preview-courses)
- [4. Movable bridges](preview-spec.md#preview-4-movable-bridges)
- [5. Geometry and appearance fidelity](preview-spec.md#preview-5-geometry-and-appearance-fidelity)
- [6. Materials and temporary resource ownership](../contracts/preview-contract.md#preview-6-materials-and-temporary-resource-ownership)
- [Surface lease lifecycle](#surface-lease-lifecycle)
- [7. Rendering, framing and performance](preview-spec.md#preview-7-rendering-framing-and-performance)
  - [Camera animation](#shared-preview-camera-animation) · [Projection math](#continuous-dolly-zoom-between-parallel-and-perspective)
  - [Viewport capture](#preview-viewport-sized-capture) · [Graphics settings](#preview-graphics-settings)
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

After yielding during renderer initialization, start work only for a live renderer
and a current preview revision. Ignore completions from a replaced renderer even
if the viewport returns to its previous width during the same revision.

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

### Preview world and navigation

```mermaid
flowchart TD
    A[Initialize preview for the current bridge] --> B[Initialize one isolated world with model, lighting and camera]
    B -->|World initialized| R[Render and bind first live GPU texture]
    R -->|Current image visible| C[Enable click on centred true-isometric model]
    R -->|Failed or superseded| D
    B -->|Failed or cancelled| D[Unwind incomplete initialization and suppress stale results]
    C -->|Single click on bridge model| M[Measure the detail viewport in the same world]
    M -->|Current visit and positive dimensions| E[Render a fresh interactive view]
    M -->|Exit before measurement| C
    M -->|Bridge changes or mod closes| F
    E -->|Game camera controls| E
    E -->|Exit preview| C
    C -->|Bridge changes or mod closes| F[Retire world and finish outstanding resource use]
    E -->|Bridge changes or mod closes| F
    F -->|New bridge selected while mod remains open| A
    F -->|No selection or mod closed| G[No active preview world]
```

Initialize the isolated preview world together with each new bridge preview. Its bridge model,
lighting and camera must be ready together for the first render. Creation and management each
use this lifecycle. Keep the world alive across completed renders, idle periods, viewport resizes,
color edits and every transition between the main interface and interactive preview.

In normal use, destroy the world only when the previewed bridge changes or the player exits
Bridge Builder. Replacing the recipe or stored bridge identity, changing geometry or clearing
the active bridge selection ends that bridge's lifetime. A host world unload ends the mod
interface session. Follow the [preview ownership contract](../contracts/preview-contract.md#preview-6-materials-and-temporary-resource-ownership)
for cancellation and safe release.

The main preview itself is the only entry point. Add no button to the main interface.
Keep it inert while empty, initializing, awaiting its first visible frame, failed or retired.
Enable entry only after the current model, lights and camera are initialized and the matching
main image is displayed. Check the selection and world revision again when accepting the
click. Revoke entry immediately on replacement or shutdown, even for a repeated selection
with the same key. A retained image from an earlier world cannot authorize entry.

A single click on the displayed bridge model opens interactive preview for that exact bridge.
In both creation and management, highlight the main frame on hover only while the displayed
image is eligible for entry. Use a borderless, pointer-transparent translucent tint without
changing layout or requesting a new render. Track the pointer on the frame and remove
the tint on pointer exit or loss of readiness.
Send the measured physical destination size with the validated entry request when
available. Recheck the actual layout after mounting, retrying any missing measurement.
Bind both navigator crops in parallel with the first detail image before starting the
shared fade. If a native load notification is lost, allow the ready bridge to open after a 150 ms quiet interval. Never use the main thumbnail as the enlarged frame.
Use two fixed native panels and a separate fixed transparent navigator without a modal backdrop.
The floating navigator overlays the view without affecting the two-row layout. Align the view directly
below the controls, separated by 10 game-scaled rem. Reserve a 56rem control row
above the view. Fit the largest 16:9 view inside the remaining width and height.
Center the complete control and view stack within the main pane margins on both axes.
Anchor controls, navigator, axes, pointer mapping and the entry animation to the fitted
rectangle. Both main panes with previews use full content width and half that width for height (2:1).
On mod close retain the last visible frame until the [panel exit](ui-spec.md#search-filters-and-text-free-preview)
finishes. Only the matching closed visit may retire its preview.
Use single-line localized
text buttons with space for their labels and a separate fixed-width close button.
Before every open, capture the clicked bridge's current display name, even on a repeat
visit to the same GPU preview. Creation uses the trimmed draft or its generated default.
Management uses the current rename field or the saved display name. Format the localized
title as "Preview - {0}" with the literal name. Place the white mod icon immediately to its left. Keep titles out of render identity.
Use equal widths (120rem each) for parallel, perspective and reset. Hover brightens every enabled control.
Use a brighter cyan for the selected projection and a separate muted blue for other
buttons. Disabled controls retain their resting colors.
All four buttons have square corners. On entry, animate the control and navigator opacity and view translation/scale on one 260 ms timeline. All three
start and finish on the same frames. Keep the controls at their final position throughout the fade.
Only the view translates and scales. Closing at any time, including during entry or dolly zoom,
immediately removes all three detail windows and restores the mounted main UI in one update.
Release camera input and cancel pending animation callbacks. Never fade out, shrink back
or wait for the runtime acknowledgement to reveal the main UI. Ignore stale callbacks
after visit replacement or panel teardown. Do not render extra camera frames for UI animation.
The controls offer
parallel and perspective projection, camera reset and a single close action for all three panels.
Keep the underlying main UI mounted but hide all of its windows and disable their hit tests
in the same visual update that places the view over the clicked main preview rectangle.
Keep unrelated game windows available.

Inherit the main camera's initial position, rotation and orthographic framing, never its
pixels. Prepare a fresh detail image at the final viewport resolution independently of
animation transforms. Keep the main image stationary at its original size until the detail
texture has loaded. In one visual update replace the main UI with the loaded detail window
at the clicked rectangle. Translate and enlarge that window to its final bounds with uniform
scaling. Never stretch the thumbnail or expose a blank frame, spinner, duplicate window or
intermediate projection. Restore the retained main view on close. Reject stale
loads, animations and controls after a visit ends. Test slow loads, immediate close and reopen.

Route native camera actions to the preview only while the pointer is inside its viewport.
Release ownership immediately on leave, loss of focus, exit or selection replacement. Ignore
late input events from old visits. Preserve normal input outside the viewport and prevent
preview navigation from moving the city camera. Use the game's active mappings, inversion,
pan, rotation, tilt and zoom settings. Apply a 4× multiplier to native preview pan input
on each axis driven by the keyboard arrow keys only. Keep pointer, edge scrolling, controller and city sensitivity unchanged.

Exiting interactive preview releases its input focus and returns directly to the originating
Bridge Builder main tab with its selection, drafts, filters and scroll position intact. Restore
the main camera state before displaying the model. Never show an interactive frame in the main
view, even briefly or after a late completion.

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
E -->|Yes| F[Publish completed GPU output to the live texture]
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
until the GPU completes the replacement and orders its copy into the live texture. A color
edit must not clear the image, replace it with a spinner or expose an unbound replacement.
Keep a replacement image hidden until both native texture binding and its final viewport position/dimensions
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
    Root["Read the temporary or borrowed graph and preview parameters"] --> Plan["Resolve spans, fixed states, deck offsets, joins and reserved openings"]
    Plan --> Ends["Resolve each boundary from its connectivity and closure parameters"]
    Ends --> Native["Compose spans and calculate private native nodes, edges and lanes"]
    Native --> Collect["Collect all decks, stationary structures, objects and attachments once"]
    Collect --> Motion{"Any moving members?"}
    Motion -->|Yes| Pose["Apply native motion only to moving members and their carried attachments"]
    Pose --> Seal["Close exposed transverse ends using the resolved parameters"]
    Motion -->|No| Seal
    Seal --> Base["Evaluate all stationary support contacts and fill missing foundations"]
    Base --> Bottom["Close missing undersides of supports, solid sections and foundations"]
    Bottom --> Frame["Frame the complete visible geometry and render the requested view"]
```

Enter from the [generation workflow](generation-spec.md#generation-workflow).
Use the same assembly stages for every deck, approach, fixed part of a mechanism and
eligible child network. Collect each occurrence with its transform and ownership before
finalizing the scene. Reserve measured crossing intervals during layout so no ordinary
road or intermediate support spans an opening. A crossing object is collected once,
including stationary parts. Only motion evaluation is a specialized operation.
Apply [UI and errors](#ui-and-errors) if required assembly fails.

### Boundary and support parameters

The [course table](#per-style-preview-courses) specifies each outer endpoint separately
in the form `connection / closure`. These are design inputs alongside the existing lengths
and states. The numerical course encoder stores kind, both endpoint pairs and the section setting before lengths.
RaisedSides sets both raised side flags and uses the asymmetric side meshes. Overhead uses
the overhead wall section. Standard preserves the ordinary section flags.
Resolve the parameters before composition. Downstream stages must never select a procedure
by style ID, prototype, family, asset name or course kind.

| Parameter | Effect |
| --- | --- |
| `Continue` | Supply hidden native continuation context at this outer cut. Exclude its surfaces from drawing and framing. |
| `DeadEnd` | Leave the outer node free. Evaluate native terminal requirements only there, respecting the endpoint orientation. |
| `Join` | A shared internal node or measured mechanism interface. Preserve native alignment and reserve the adjoining geometry. No exposed cut here. |
| `Beam` | Close only the exposed bounded deck profile. |
| `Solid` | Close the exposed wall section and retain its lower profile for the final underside pass. |
| `Native` | The terminal object supplies the end face. Preserve it without overlaying a generated face. |
| `None` | Leave a joined interface or intentional opening clear. |

Apply the table to the two **outside** ends of the complete course. Derive `Join / None`
at shared span boundaries and both inner approach interfaces. A reversed deck exchanges
the physical start and end assignments. Retain authored placement and child offsets.
A child sharing an already closed surface must not close it again. Treat missing required
parameters or terminal geometry as incomplete assembly. Never infer an end treatment from
the presence of a wall, a particular material or a prototype name.

### Common closure and foundation workflow

```mermaid
flowchart TD
    Surface["Visit each boundary and surface in course coordinates"] --> Mode{"Closure parameter"}
    Mode -->|None| Skip["Preserve the join or opening"]
    Mode -->|Native| Keep["Retain the native terminal surface once"]
    Mode -->|Beam or Solid| Profile["Extract the requested deformed profile and reuse compatible faces"]
    Profile --> Cut["Fill uncovered end areas and retain lower profiles"]
    Skip --> Done["Finish all boundary records"]
    Keep --> Done
    Cut --> Done
    Done --> Contact["Inspect each fixed object's transformed bearing contacts"]
    Contact --> Missing{"Required support missing?"}
    Missing -->|No| Retain["Keep native support or intended clearance"]
    Missing -->|Yes| Fill["Fit the uncovered footprint to its measured receiving surface"]
    Fill --> Ready["Finish all foundation placements"]
    Retain --> Ready
    Ready --> Inspect["Inspect final supports, solid sections and foundations for open bottom contours"]
    Inspect --> Eligible{"Confirmed missing underside?"}
    Eligible -->|Yes| Cap["Triangulate only uncovered solid regions and preserve holes"]
    Eligible -->|No| Leave["Keep existing faces and intentional openings"]
    Cap --> Result["Include all visible results in framing and preview disposal"]
    Leave --> Result
```

Use one transverse end closure pass across all styles. [Beam profiles](#presentation-beam-cross-section-caps)
and [solid profiles](#solid-waterfront-presentation-cuts) describe geometry inputs to that
pass. Establish native head placement during object collection, then account for its
surface in the same closure pass. Avoid coincident faces on private edge and node meshes.
Do not change shared source meshes.

Run the foundation pass even when there is no generated cap. Use stationary object and
extension placements, their ground-bearing or mounting requirements, transformed contact
patches and the receiving deck, wall or base profile. Test each disconnected footprint
separately. Retain existing slabs, piles and structural supports. Fill only unsupported
areas with an evidenced bearing requirement and receiving surface. Preserve intentional
overhangs, spaces between piles, water passages and the movement envelope. Never use
the whole building bounding box or extend every object to the preview ground plane.
Reuse the supporting structure's material and keep added geometry private to the preview.

After all foundation placements are complete and before framing, automatically inspect
the underside of every support, solid section and foundation, including newly generated
foundations. Run this step for every style even when no foundation was added or the
endpoint uses Native or None. No per-style bottom switch is required.

Use the final transformed geometry at each rendered LOD. Match coincident seam vertices
within each physical component for boundary detection without modifying source meshes.
Trace exposed lower loops and triangulate only confirmed missing solid areas. Connect
paired wall profiles only within the same continuous solid. Keep independent piles and
footings separate. Preserve holes, hollow sections, clearances and uncertain boundaries.
Exclude existing faces and shared contact patches so a supported base and its footing
never receive overlapping caps. Follow the actual contour with outward underside winding,
normals and the adjoining material. Carry the incident wall triangle through seat clipping.
Keep the material slot, property block and selector local to the contributing rim. Map the
underside within that triangle’s UV island, retaining edge scale and compressing across
the foot as needed. Never extrapolate across an atlas or seed unrelated loops from
the first edge of a draw. Never extend the support or substitute
a bounding rectangle. Keep these faces in the private preview draw list and release them
with the other presentation cuts.

The preview must show a coherent bridge, including its road surface, markings, structural members,
supports and visible attachments. Assemble native conditional pieces and actual object graphs;
do not stretch source network meshes as if they were ordinary object meshes.

### Per-style preview courses

The table below is the authoring source for preview-only segmentation. Run
`node tools/CheckPreviewCourses.mjs --write` after editing it, then run the same check
without arguments. Each style owns one embedded numerical resource. The list order and
number of entries define the visible edges, independent of the selected road, donor length
ranges, repetition limits and viewport. Never infer missing parameters. Fail the preview
if the plan or a required fixed state or mechanism is unavailable. Formal construction,
placement and saved networks keep their native data.

- Ordinary edges have no fixed index. Fixed entries use their zero-based position to select
  the corresponding generated segment's state and placement identity once. Preserve these
  boundaries even when adjacent lengths are equal. Auxiliary decks follow the main course.
- Approach entries give the left and right lengths separately. The crossing between them
  still uses the actual mechanism's node extent and native pose.
- Quays use a uniform 128 m display sample. CableStayed uses the road prototype's 128 m
  sample. Suspension02 uses the base 80 m elements across variants. Dam includes both 16 m intermediate edges.
- Every ordered length list must equal its reverse. An odd count may have one central
  edge. Symmetry applies to lengths, not directional states or the orientation of parts.
- Use four 64 m preview edges for both short viaducts, DIYArtDecoOlympic, DIYParisian,
  DIYTrussApproach and ArchedTrussHollow. GOViaduct keeps its complete 224 m arch
  and symmetric ends. All piers, including oil piers, use four 64 m edges.
  Centre large service fittings across
  the whole preview at their native spacing as specified in the [pier rules](quasi-bridge-spec.md).

| Style ID | Course | Ordered lengths (m) | Start | End | Section |
| --- | --- | --- | --- | --- | --- |
| ClarkStreet | approach | 120 + 120 | Continue / Beam | Continue / Beam | Standard |
| SwingBridge | approach | 168 + 168 | Continue / Beam | Continue / Beam | Standard |
| DIYArtDecoOlympic | ordinary | 64 + 64 + 64 + 64 | Continue / Beam | Continue / Beam | Standard |
| DIYArtDecoFourthStreet | ordinary | 85.626708984375 | Continue / Beam | Continue / Beam | Standard |
| DIYTruss | ordinary | 59.64990234375 | Continue / Beam | Continue / Beam | Standard |
| DIYTrussApproach | ordinary | 64 + 64 + 64 + 64 | Continue / Beam | Continue / Beam | Standard |
| DIYParisian | ordinary | 64 + 64 + 64 + 64 | Continue / Beam | Continue / Beam | Standard |
| ArchedTruss | ordinary | 141.3125 | Continue / Beam | Continue / Beam | Standard |
| ArchedTrussDouble | ordinary | 141.3125 | Continue / Beam | Continue / Beam | Standard |
| ArchedTrussHollow | ordinary | 64 + 64 + 64 + 64 | Continue / Beam | Continue / Beam | Standard |
| ArtDecoViaduct | ordinary | 64 + 64 + 64 + 64 | Continue / Beam | Continue / Beam | Standard |
| TrussViaduct | ordinary | 64 + 64 + 64 + 64 | Continue / Beam | Continue / Beam | Standard |
| ArcPedestrian | ordinary | 32 | Continue / Beam | Continue / Beam | Standard |
| CoveredPedestrian | ordinary | 32 | Continue / Beam | Continue / Beam | Standard |
| GOViaduct | fixed | 21 + 182 + 21 | Continue / Beam | Continue / Beam | Standard |
| Nanpu | ordinary | 400.78076171875 | Continue / Beam | Continue / Beam | Standard |
| Lupu | fixed | 540.984375 | Continue / Beam | Continue / Beam | Standard |
| PedestrianDraw01 | approach | 144 + 144 | Continue / Beam | Continue / Beam | Standard |
| PedestrianDraw02 | approach | 144 + 144 | Continue / Beam | Continue / Beam | Standard |
| Draw01 | approach | 144 + 144 | Continue / Beam | Continue / Beam | Standard |
| Draw02 | approach | 144 + 144 | Continue / Beam | Continue / Beam | Standard |
| Draw03 | approach | 152 + 152 | Continue / Beam | Continue / Beam | Standard |
| Lift01 | approach | 168 + 168 | Continue / Beam | Continue / Beam | Standard |
| Lift02 | approach | 168 + 168 | Continue / Beam | Continue / Beam | Standard |
| Lift03 | approach | 200 + 200 | Continue / Beam | Continue / Beam | Standard |
| Lift04 | approach | 168 + 168 | Continue / Beam | Continue / Beam | Standard |
| Lift05 | approach | 168 + 168 | Continue / Beam | Continue / Beam | Standard |
| WoodenCovered | ordinary | 64 | Continue / Beam | Continue / Beam | Standard |
| CoveredWood | ordinary | 64 | Continue / Beam | Continue / Beam | Standard |
| Suspension01 | fixed | 88 + 76 + 76 + 88 | Continue / Beam | Continue / Beam | Standard |
| Suspension02 | fixed | 80 + 80 + 80 + 80 | Continue / Beam | Continue / Beam | Standard |
| GoldenGateDouble | fixed | 350 + 640 + 640 + 350 | Continue / Beam | Continue / Beam | Standard |
| GoldenGate | fixed | 350 + 640 + 640 + 350 | Continue / Beam | Continue / Beam | Standard |
| SuspensionGolden | fixed | 168 + 320 + 320 + 168 | Continue / Beam | Continue / Beam | Standard |
| SuspensionDouble | fixed | 320 | Continue / Beam | Continue / Beam | Standard |
| Suspension | ordinary | 256 | Continue / Beam | Continue / Beam | Standard |
| Extradosed01 | ordinary | 128 | Continue / Beam | Continue / Beam | Standard |
| Extradosed02 | ordinary | 256 | Continue / Beam | Continue / Beam | Standard |
| Extradosed03 | ordinary | 320 | Continue / Beam | Continue / Beam | Standard |
| ExtradosedLarge | ordinary | 128 | Continue / Beam | Continue / Beam | Standard |
| CableStayed | ordinary | 128 | Continue / Beam | Continue / Beam | Standard |
| TrussArch01 | fixed | 128 + 128 | Continue / Beam | Continue / Beam | Standard |
| TrussArch02 | fixed | 128 + 128 | Continue / Beam | Continue / Beam | Standard |
| TrussArch03 | fixed | 128 + 128 | Continue / Beam | Continue / Beam | Standard |
| TrussArch | ordinary | 128 | Continue / Beam | Continue / Beam | Standard |
| TiedArch | ordinary | 128 | Continue / Beam | Continue / Beam | Standard |
| Grand | fixed | 130 + 170 + 170 + 130 | Continue / Beam | Continue / Beam | Standard |
| Quay | ordinary | 128 | Continue / Solid | Continue / Solid | RaisedSides |
| QuayShallow | ordinary | 128 | Continue / Solid | Continue / Solid | RaisedSides |
| QuayDeep | ordinary | 128 | Continue / Solid | Continue / Solid | RaisedSides |
| Pier | ordinary | 64 + 64 + 64 + 64 | DeadEnd / Native | DeadEnd / Native | Standard |
| LeisurePier02 | ordinary | 64 + 64 + 64 + 64 | DeadEnd / Native | DeadEnd / Native | Standard |
| LeisurePier03 | ordinary | 64 + 64 + 64 + 64 | DeadEnd / Native | DeadEnd / Native | Standard |
| LeisurePier04 | ordinary | 64 + 64 + 64 + 64 | DeadEnd / Native | DeadEnd / Native | Standard |
| FerryPier | ordinary | 64 + 64 + 64 + 64 | DeadEnd / Native | DeadEnd / Native | Standard |
| FishingPier | ordinary | 64 + 64 + 64 + 64 | DeadEnd / Native | DeadEnd / Native | Standard |
| OilPier | ordinary | 64 + 64 + 64 + 64 | DeadEnd / Native | DeadEnd / Native | Standard |
| Dam | fixed | 64 + 16 + 32 + 16 + 64 | Continue / Solid | Continue / Solid | Overhead |

### Composition and placement

Preserve the specified preview order and lengths and native requirements and placement rules. Evaluate each segment's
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

At a DeadEnd boundary with Native closure, seat the root terminal object once at the
selected road surface after anchoring. Keep the native half-turn at the course end,
horizontal offsets and mesh-local transforms. All seven terminal pavements use local
Y zero. The construction placement offsets (including the oil head height) do not
belong in the isolated preview. For saved decks without road context, recover the
same datum from the matching outer side section offsets written by WithNativeSides.
Check both ends on raised road surfaces and keep the oil sockets level with the pipe runs.
Leave construction data and saved objects unchanged. Preserve supports and course-wide berth spacing.
For example, the seven four-edge Pier entries retain three connected interior nodes
and two native terminal surfaces. Do not place heads on internal nodes.

For Continue boundaries, establish hidden continuation context before endpoint geometry
is calculated. Keep the visible road free of artificial rounded ends. Boundary object
occurrences follow the visible-domain rule below.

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
    A["Receive the assembled objects and reserved opening"] --> B["Resolve native skeleton and attachment relationships"]
    B --> C["Pose moving members and carried attachments only"]
    C --> D["Return the posed geometry to common closure and foundation processing"]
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
Use the same native LOD-zero distance factor for preview lane decals and object decals.
The physical eye can move far away during a dolly zoom while the road stays in frame.
Do not let that translation fade the markings. Preserve authored distance factors for
non-decal lane meshes and leave city rendering unchanged. Check solid and dashed lines
through both directions of the transition, including the frames nearest parallel.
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

### Solid waterfront presentation cuts

For Solid boundaries, close each exposed transverse end using the deformed wall
profiles at the outer spans. Quay and Dam currently use this setting at both ends.
Follow lateral changes at each wall elevation up to the deck datum. Retain the lower
edges for the [final underside pass](#common-closure-and-foundation-workflow) after
foundation generation. Join them across the continuous solid only. Keep the native wall material and draw
protocol. Do not extend a face along an intake or across the spillway. Use the
same temporary geometry for creation and management previews. Include it in
framing and release it with other preview caps. Never persist these faces or
insert them at internal network joints.

For a solid profile with a crest, the outer cut owns the filled cross-section below the crest. Remove
coincident triangles only inside that cut on the temporary outer edge and node meshes.
Keep the native gate, intake and visible side faces. The common foundation pass must, for example,
support the dam plant and extension on both banks, including the control room, transformers
and gantry feet. Derive each footprint from its transformed ground contacts. Join it to
the measured wall profile down to the dam floor. Use the wall material, framing and
temporary mesh lifetime of the end cuts. Do not create buildings or terrain in the city.

### Presentation beam cross-section caps

At each Beam boundary, add temporary solid cross-section faces only within the actual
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
    Q[Visible view requested or visual state changed] --> R{Matching frame available?}
    R -->|Yes| S[Display retained frame without rendering]
    R -->|No| A[Apply main framing or interactive camera pose]
    A --> B[Render isolated transparent viewport]
    B --> C[Wait for actual render and GPU completion]
    C --> D[Resolve HDR and coverage on GPU]
    D --> T{Still valid for this world and view?}
    T -->|Yes| E[Publish in order and retain frame]
    T -->|No| U[Discard obsolete completion]
    E --> V{Pending visible change?}
    U --> V
    V -->|Yes| Q
    V -->|No| W[Idle without rendering]
```

- The main view always uses a centred orthographic true-isometric projection with equal
  foreshortening along all three axes. Keep its orientation fixed independently of the city
  and interactive camera poses.
- Each detail visit starts in parallel (orthographic) projection matching the main camera.
  The perspective endpoint uses the configured horizontal field of view. Switch using the
  continuous dolly zoom below.
  Zoom changes orthographic size or perspective camera distance respectively. Switching
  projection preserves rotation, pan and relative zoom. Reset animates back to the initial centred
  pose and zoom in the selected projection. Main remains orthographic throughout.
  Apply the following full-fit rules to the main view and
  initial interactive framing. Once the player moves the camera, preserve the requested
  position, orientation and zoom without automatic recentering or fitting.
- For full-fit views, frame the complete bridge with its open moving parts and both ends visible. Include attachments
  and deformed bounds; normalized network bounds are insufficient. Do not crop required geometry.
  Centre the complete visible bridge in both viewport axes. Frame actual rendered geometry in
  the camera basis; invisible continuation context and unused native bounds must not displace
  its centre. Preserve genuine asymmetry without moving individual structural parts for framing.
- Use an isolated presentation scene and camera, with a transparent background and readable colors.
  Preserve translucent and cutout surfaces; do not use color-key transparency or repaint materials.
- Use the same fixed neutral daylight for main and detail views (36,000 lux key, 9,000 lux
  fill and 1,350 lux per ambient direction). Keep only the owning
  stage's lights in the preview camera's HDRP light processing, including after city ECS
  lights have been merged. Do not change global lamps, time, exposure or city light data.
  Keep local sky and indirect suppression anchored independently of camera movement.
  Validate fresh captures of the same bridge and pose by day and night, including while
  paused. City time changes alone must not request renders.
- Preview lighting must be independent of the city. The existing independent-shadow requirement
  remains; any implementation limitation must be recorded rather than silently treated as compliant.
  Do not modify city lights, camera settings, global HDRP settings or engine shadow code.
- Submit rendering, GPU resolve and UI texture updates in the proper engine-frame order. Do not capture before the
  relevant rendering work has completed or reuse stale pixels as a successful result.
- Render only on demand for the visible view. Render the first missing frame and refresh only
  when the effective camera, visible model or appearance, lighting or capture dimensions change.
  On every entry, measure the detail viewport independently of its image and render a new
  first frame at its bounded physical size, even if both views resolve to the same width.
  Animate only the independently rendered detail texture once loaded.
  On return reuse the matching main frame. Keep the main image separate from interactive
  output. A hidden view waits until needed. A static view incurs no repeated draw, readback,
  encoding or image publication. Input without a visual change does not trigger a render.
- During camera movement, combine pending changes into the latest pose while a capture is busy.
  Use one unjittered scene projection for every changed pose or appearance in both views.
  Keep renderers and lights active across successive motion frames. Publish the completed
  frame, admit the latest pending pose when due and idle immediately without a settling pass.
  Reject late results from previous view activations, worlds or superseded viewport sizes.
  Camera changes never regenerate the bridge or rebuild the world.
- Keep the current preview for unchanged inputs; do not cache generated bridge results for later
  creation. Choose CPU/GPU execution from measured cost and native API affinity; overlap independent work where thread affinity and resource ownership permit.
  Record measured timings when investigating stalls. This specification introduces no invented
  latency threshold and does not equate faster generation with visual correctness.

### Shared preview camera animation

Each detail visit has one camera timeline. Idle, dolly zoom, view navigation and reset are mutually
exclusive. All animations use the same 400 ms real-time quintic easing $s=S(u)$ defined
below. Sample only when a render is admitted by the preview frame cap. Skip missed
samples. Hold the input lock through publication of the exact endpoint for the current
visit and camera revision, even when the live texture keeps its URL. Then return to idle
without further redraws. Discard all manual camera input during any animation.
During dolly zoom, allow reversal but reject reset. During reset or view navigation, disable and reject
both projection commands and reset. Reject view navigation throughout any animation. Never queue blocked actions. Close remains
immediate. New visits start unlocked in parallel projection. Ignore stale completions.

Use the same current horizontal FOV for every sample of the dolly (including reversal),
view cube rotation and reset. Derive the intermediate vertical angle from the eased
projection strength. A settings edit in perspective blends the lens from the last
submitted angle to the new value over 400 ms with the same easing and frame cap.
This lens parameter does not restart or interrupt the camera action. Retarget from the
last sample on repeated edits. Parallel frames take the latest setting without changing
their framing. Start the 16:9 detail image centered inside the clicked 2:1 frame at
the largest uniform scale that fits. Animate to the final centered view without stretching
or changing FOV.

#### View cube

Use a transparent floating layer for the ViewCube without a rectangular background,
border, blur or shadow. Preserve the shaded solid. Anchor the layer to the untransformed
detail box, 12rem from the final top and right edges at 156rem by 136rem. Never inherit
view translation or scale. The control and navigator panels share opacity $1-(1-t)^3$
with t clamped to elapsed time divided by 260 ms. Start both at zero before first paint.
Moving between the floating panel and viewport must retain preview input ownership.
It follows the published camera orientation during manual orbit, reset and view changes.
Render a shaded 3D chamfered cube to a separate transparent GPU target. Define its
26 planar patches by $n\cdot p\le 1+0.68(k-1)$, where n is a signed target and k
counts nonzero components. For rendering and pointer picking intersect the same
orthographic ray with this solid and use the nearest visible patch. Transparent
space has no action. Highlight only the hovered patch. Cache the result until the
published rotation, visit or hover changes. Never redraw the bridge for hover.
Render the Move-style triad in the lower 156rem square of the same texture and orientation.
Show this crop 12rem from the bottom and right of the preview, with the same fade.
Each 68rem arrow uses one unlit color across its shaft and head, without highlights or shadows. Use solid red X,
green Y (vertical) and blue Z shafts with conical heads on positive axes only.
Resolve axis overlaps by depth. The triad is a passive orientation indicator with
no hit testing, hover feedback, tooltips or camera commands. Only the cube selects views.
No DOM lines, endpoints or face captions. Center a single antialiased sans-serif vector glyph
on each square using the face tangent frame. Use F (-Z), B (+Z), L (-X), R (+X),
T (+Y) and D (down, -Y). Glyphs rotate, foreshorten and disappear with their faces.
Keep localized full names for pointer hints. Use translucent styling with stronger
hover contrast. Include the entire navigator in viewport input routing. Middle drag rotates and
arrow keys pan even over the cube. Only a primary click selects a patch. Skip picking
while orbiting and preserve animation input locks. Do not allocate
a second scene or camera. Release the navigator image on exit. No idle animation loop or per-frame DOM measurements.

The target is the camera position relative to the current pivot in preview world axes.
Encode the three signed components as digits 0, 1, 2 for -1, 0, +1 after the prefix
"view:". Reject the zero vector and malformed or stale commands. One nonzero component
selects a face (front is -Z, right +X, top +Y), two select a 45-degree edge, and three
select an isometric corner. For direction $(x,y,z)$ use
$\mathrm{yaw}=\operatorname{atan2}(-x,-z)$ and
$\mathrm{pitch}=\operatorname{atan2}(y,\sqrt{x^2+z^2})$.
Retain heading for vertical views. Interpolate yaw and pitch quaternions as for reset,
preserving pivot, pan, zoom and projection. Commit exact target angles. Subsequent pan
and zoom must not snap a side or underside view back to the city tilt limits.
Test all 26 targets, input locks, vertical views and unchanged idle poses.

#### Camera reset

Keep the selected projection. Capture the starting yaw and pitch quaternions $Y_0,P_0$,
world pan offset $v_0$ and positive relative zoom $z_0$ once. The home quaternions
$Y_h,P_h$ rotate about world up by $45^\circ$ and local right by
$\arctan(\frac{1}{\sqrt{2}})$, respectively. Use shortest-arc quaternion spherical interpolation
for each component, then compose in yaw-pitch order. This keeps the horizon level
without extracting Euler angles or reconstructing up at a vertical sightline.

$$
Q(s)=\operatorname{Slerp}(Y_0,Y_h,s)\operatorname{Slerp}(P_0,P_h,s),\qquad
v(s)=(1-s)v_0,\qquad z(s)=\exp((1-s)\ln z_0).
$$

Use the same progress for all channels. At completion commit the exact home orientation,
zero offset and unit relative zoom to the manual controller. At home reset is a no-op.
Test wraparound yaw, steep pitch, zoom on either side of home, both projections,
interrupted visits and the final-frame lock.

#### Continuous dolly zoom between parallel and perspective

Use the same isolated detail camera and one projection per admitted frame. Keep the orbit
pivot, rotation, pan and relative zoom fixed throughout the transition. No crossfade,
image scaling, camera-history dependency or geometry rebuild. Start each visit at parallel.
Use unscaled real time in seconds, including during simulation pause. For start time $t_0$,
last submitted strength $p_0$ and requested endpoint $p_1$ (parallel 0, perspective 1),

$$
u=\operatorname{clamp}(\frac{t-t_0}{0.4},0,1),\qquad
S(u)=6u^5-15u^4+10u^3,\qquad p=p_0+(p_1-p_0)S(u).
$$

Both first and second derivatives vanish at either end. Reverse from the last submitted
strength. Repeated selection of the same destination does nothing. Lock all manual camera
input (rotation, tilt, pan, edge movement and zoom) and disable camera reset from switch
acceptance until the final frame for this visit and camera revision is successfully
published. Discard blocked input without forwarding it to the city camera or replaying it.
Reversing keeps the lock. Closing cancels the transition and a new visit starts unlocked.
After unlocking, reset restores the selected projection's home pose. Respect the preview frame cap, skip missed intermediate
steps, submit the exact final projection and return to idle. Ignore requests for old visits.

For aspect $a$, initial camera-basis half-extents $(X,Y,Z)$ and zoom factor $s$,
let $R=\max(Y,\frac{X}{a})$, $H_0=\max(0.01,1.1R)$ and $b=\frac{\tan\left(\frac{\mathrm{FOV}_h}{2}\right)}{a}$. The ideal
dolly zoom has constant pivot-plane half-height $H=sH_0$. At home, a deep bridge can
otherwise leave the frame. Gradually add only the extra half-height needed to keep the
nearest face inside the view with a 1% margin. Use the same reference dimensions during
navigation, without automatically fitting the player's new pose.

$$
H=s[H_0+p\max(0,1.01R+Zb-H_0)],\quad
\theta=2\arctan(pb),\quad k=\frac{pb}{H},\quad D=\frac{1}{k}\quad(p>0).
$$

Here $D$ is the virtual eye distance. Thus $D\tan(\frac{\theta}{2})=H$. With positive depth $z$
measured away from the camera relative to the pivot, the screen coordinates are

$$
(x_{ndc},y_{ndc})=\frac{1}{1+kz}\left(\frac{x}{aH},\frac{y}{H}\right).
$$

Keep the HDRP eye aligned with the projected eye in both directions. Use the native
parallel camera at $p=0$. For $p>0$ place the camera at $d=\min(D,\max(512L,D_f))$,
where $L$ bounds the distance from the panned pivot including padding and $D_f=\frac{H(1)}{b}$.
This limits floating-point loss near parallel while bounding the viewing direction error
by $\arcsin(\frac{1}{512})$. Preserve the exact projection even at the limit. During
interpolation use $n=\max(0.01,d-L)$ and $f=d+L$ for depth precision. Preserve native
endpoint clipping, lights and exposure. For positive camera-space depth $q=-z_{Unity}=d+z$, define
$w(q)=1+k(q-d)$. For near and far planes $n,f$ use $A=\frac{w(f)+w(n)}{f-n}$ and
$B=-w(n)-An$. The CPU projection in Unity's negative-forward view space is

$$
P=\begin{bmatrix}
\frac{1}{aH}&0&0&0\\
0&\frac{1}{H}&0&0\\
0&0&-A&B\\
0&0&-k&1-kd
\end{bmatrix}.
$$

This maps near and far to normalized depths -1 and +1. Leave graphics API and reversed-Z
conversion to HDRP. Use the same frustum for culling, color and coverage. Restore native
orthographic and configured perspective matrices at the exact endpoints. Test both directions,
near/far mapping, long spans, interruption, reset and idle behavior.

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

### GPU presentation for both views

```mermaid
flowchart TD
    A[Render HDR and matching coverage once] --> B[Resolve premultiplied display color]
    B --> C{SMAA enabled?}
    C -->|Yes| D[Detect edges, compute weights and blend RGBA]
    C -->|No| I[Scale to physical output on GPU]
    D --> I
    I --> E{Current request, settings and dimensions?}
    E -->|Yes| F[Publish the completed texture through the native live image manager]
    E -->|No| G[Discard obsolete output]
    F --> H[Retain without further draws until visible state changes]
```

Use GPU textures throughout preview presentation in Create, Manage and interactive detail.
Send only a native live resource URL and control state through UI bindings. Never read preview
pixels into CPU memory, encode PNG or Base64 frames, or fall back to encoded images.
Keep independent main and detail outputs. Each live identity belongs to one world, view
activation and size. Update its contents only after the complete frame is ready. A stable
URL must refresh through native texture change notification without a new image load.

Resolve nonnegative linear HDR at EV100 11 with the shared peak-channel shoulder.
Convert to display RGB and premultiply by coverage. Clear fully transparent pixels to zero.
Use linear display-byte storage and preserve native bottom-left texture orientation. Both
views use the same optional SMAA 1x GPU passes, including silhouette alpha in edge detection
and blending all premultiplied channels together. Never use temporal history or extra scene
projections for antialiasing. Initial virtual texture warmup remains world-scoped.

### Preview graphics settings

Expose a localized Preview group in the mod options. Persist render scale (50–100%, default
100%), one Antialiasing Quality dropdown and a preview frame limit
(0–120 FPS, 0 follows the game by default). Persist horizontal Field of View (FOV) as an integer
slider from 30 to 120 degrees, step 1, default 72 degrees (approximately the previous
horizontal coverage). Convert to vertical degrees using twice the arctangent of
the vertical half-angle tangent above. Apply to detail perspective and its transition
without changing parallel framing or the city camera. Redraw on change without rebuilding geometry.
Do not expose a VSync setting or status.
The dropdown offers Off, Low, Medium, High (default) and Ultra. Off bypasses all three
SMAA passes. Each enabled level uses the matching SMAA 1x preset for edge detection and
weight calculation with a shared neighborhood blend. Persist only PreviewSmaaQuality.
Use High for missing or invalid values and when restoring defaults.
Only the game owns display synchronization. Never change global VSync or the game frame cap.
Apply the limit to continuous camera input using real time, coalesce pending changes and
always submit the final pose. No idle rendering. Invalidate both cached views on quality
changes without rebuilding the model. Scale the internal raster only, then bilinearly
resample on GPU to the measured physical output. Test alpha edges, all five AA choices, odd
sizes, scale changes, returning to the main view, and frame limiting while paused.

Write the final GPU pass directly to the resident live frame and copy once to the
bound UI texture. Avoid intermediate full-size copies and keep the selected quality.
Keep the previous complete frame visible during subsequent renders. Test asymmetric orientation,
transparent edges, saturated colors, repeated motion, viewport replacement, stale callbacks,
closure during rendering and release of native UI references separately from CPU fixtures.

### Capture dimensions

```mermaid
flowchart TD
    A[Measure visible CSS width, height and device pixel ratio] --> B[Debounce the physical size pair]
    B --> C[Fit both axes to hardware limits while preserving aspect]
    C --> D{Effective capture size changed?}
    D -->|No| G[Keep current targets]
    D -->|Yes| H[Resize targets while retaining world and camera]
    H --> E[Render existing draw list on demand with preview settings]
    E --> F[Discard obsolete sizes and respect frame completion]
```

Render only the isolated preview viewport. Measure both visible dimensions of the actual
image box in CSS pixels and multiply each by the device pixel ratio. Round the main capture to the nearest
whole 2 by 1 pixel multiple and detail to the nearest whole 16 by 9 pixel multiple, reducing the multiple to respect hardware limits.
Use the same output dimensions while moving and at rest. If the output
texture would exceed the device texture limit, reduce both axes by the same factor to fit.
A change to either dimension invalidates the capture. Update the active camera aspect,
working targets and live UI texture together. Use 768x384 before main measurement and wait
for a positive detail measurement on every visit. Test odd sizes, widths above 2048 pixels,
height-only changes and stale results across view transitions.

Do not allocate a full-screen capture. Preserve the [view-specific framing rules](#preview-7-rendering-framing-and-performance) and matching transparent coverage. Use the selected render scale and SMAA policy in both views. On an effective size change, reuse the request-owned draw list, camera, lighting and stage. Release only superseded size-dependent resources after their outstanding uses finish. Never regenerate the bridge for a resize. Discard obsolete sizes and preserve cancellation, panel closure and native frame ordering. Report output and raster sizes in render diagnostics. No global city rendering or antialiasing settings may change.

<a id="preview-posed-camera-bounds"></a>

## Posed camera bounds

For each preview network edge and node, expand the native culling volume with all indexed
positions after composition deformation in mesh-local space, before the instance transform.
Publish the same conservative volume to the private mesh, submeshes and renderer after the
framing batch. Keep the camera fit based on visible vertices alone. In an oblique underside
view, moving the road deck out of frame must leave the visible portion of its deep abutment
rendered. Check both ends and both projections, including the GO 224 m viaduct.

For procedural moving geometry, camera framing must use indexed vertices transformed by their own native bone indices. Applying every bone to the entire mesh bounds creates nonexistent space and is forbidden. For full-fit views, aggregate framing bounds in the fixed true-isometric camera basis, including both approaches and mounted objects. The existing bulk skin-transform and bound-reduction path uses the GPU; execution changes must follow measured cost and native API affinity.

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
| Parameter routing | Swap the start and end settings on an asymmetric test course. Only the corresponding ends change. No prototype test controls closure. |
| Closure | Confirm one owner per exposed face, no cap at a join, no duplicate head and no sealed opening. |
| Foundations | Check supported and unsupported stationary objects with and without caps. Preserve piles and moving clearances. Verify both dam banks. |
| Bottom closure | Inspect from below with and without added foundations, including disjoint atlas islands in one draw and partial seats. Check for black or unrelated patches. Confirm exposed support and new footing bottoms close once, existing bottoms remain unchanged, and independent piles, holes and shared contacts receive no extra faces. |
| Bounds and LODs | Full open envelope framed; relevant generated near/far geometry consistent |
| Entry | Check clicks before initialization, during loading, after failure and during replacement. Only the current ready model opens. |
| Navigation | In Create and Manage, click once, move and rotate with default and remapped game controls, then exit to the original tab and unchanged edits. Check city input isolation and centred true-isometric framing before and after every visit. |
| Lifecycle | Repeated selection, cancellation, close/reopen and create/manage switching without stale images or leaked resources |
| Isolation | City lighting, source roads, saved bridges and formal asset files remain unchanged by preview |
| Failure | Silent warning with a localized dialog only for file access failures; no inline footer, unfinished notice or partial success |

Use offline tests and profiling to check that repeated entry, movement, exit, resizing and
palette edits retain the same world, model, lights and camera. Check zero redundant captures
at rest, reuse on return, final pose delivery and late completions across rapid transitions.
Replace the bridge and close the mod during pending work. Verify exactly one teardown per
retired world with outstanding resource use respected.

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
ends and the complete central mechanism in an open pose. For full-fit views, frame and centre the complete transformed
assembly, including skinned bounds. Preview and formal creation share geometry and material rules,
but preview does not publish permanent assets. Use the same localized style/name and normal error
handling as other bridges. A missing generator stops preview with a log warning. Do not substitute an ordinary road.

<a id="repository-performance-and-deployment-part-4"></a>

## Request-local preview execution

A queued creation can supersede unfinished preview work for the current selection. Preserve the
selection and its submitted colors. A delayed GPU callback still owns its resources until completion
and cannot replace a newer preview. An identical image in the inactive buffer must be displayable
without waiting for a second load event for the same URL. When selection returns
to the displayed image during a different live texture binding, revoke that pending callback
immediately. A delayed success or failure from the intermediate image cannot
replace or clear the visible frame, or force the displayed texture to bind again.

Related requirements: [Development Contract](../contracts/development-contract.md#repository-performance-and-deployment), [Generation Spec](generation-spec.md#repository-performance-and-deployment-part-2), [Development Contract](../contracts/development-contract.md#repository-performance-and-deployment-part-3).

[Request-local road/lane LOD reuse](generation-spec.md#generation-reuse-identical-selected-road-computation-across-lods) covers source resolution through final output. [Preview execution](../contracts/preview-contract.md#preview-continuous-background-generation-and-asynchronous-native-dispatch) uses continuous detached CPU work and asynchronous native dispatch, without artificial frame slicing or a 6 ms budget. Real GPU/render completion may await engine updates. Batch lane decoding/deformation and decal volumes, preserve cancellation and owned data, and render the measured physical viewport with the selected preview settings. These are requirements, not claims of live acceptance.

