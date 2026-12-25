# Generated bridge SVG icons

| Task | Rules |
| --- | --- |
| Select the artwork | [Display priority](#scope-and-presentation), [source identity](#source-identity), [profile options](#compiled-profile-options), [template storage](#template-storage-and-simd-execution) |
| Upgrade an existing root | [Source selection](#self-check-icon-inputs), [self-check transaction](self-check-spec.md#published-prototype-icons) |
| Compose a new bridge | [Two factories](#two-factories-and-one-merged-icon), [workflow](#composition-workflow), [persistence and updates](#persistence-and-updates) |
| Project and order faces | [Axes and depth](#prefab-coordinates-and-depth), [projection](#base-game-longitudinal-projection), [visibility](#depth-based-visibility), [output](#projection-and-vector-format) |
| Fit a road | [Lane classification](#road-features-and-direction), [tracks](#track-artwork), [markings and arrows](#lane-markings-and-arrows), [attachments](#deck-layout-and-attachments) |
| Calibrate width | [Style mapping](#style-specific-width-mapping), [truss widths](#truss-width-calibration), [projected minimum](#projected-width-minimum), [double decks](#double-deck-width) |
| Preserve a structure | [Bridge members](#structural-identity-across-road-changes), [Nanpu and Lupu](#nanpu-and-lupu-catalogue-view), [suspension towers](#suspension-towers), [movable spans](#movable-spans), [quay services](#quay-services) |
| Verify a change | [Acceptance criteria](#acceptance-criteria), [truss width checks](#truss-width-checks), [native acceptance](#native-acceptance) |

## Scope and presentation

Each permanent custom bridge must have a vector icon that identifies its structure and the
transport layout it carries. Cover every registered style and its supported variants, including
movable bridges, double decks, quays, piers and dams. Use the same style ID, resolved variant
and deck eligibility as [bridge generation](../contracts/reading-map.md#bridge-generation-contract).
An icon cannot make a combination available, hide a style or substitute another generator.

The [composition workflow](#composition-workflow) combines each factory's paint fragments
with their available spatial bindings. The [current factories](#current-paint-order) use
measured depths for reviewed faces and retain source relationships for unbound details.

| Surface | Image |
| --- | --- |
| Style picker | The style's representative image, independent of the selected road |
| Native construction menu and management card | The committed root Prefab's icon, ahead of any packaged style image |
| Management card without a loaded root | An available representative image for display only, with availability unchanged |
| Interactive preview | The existing [preview](preview-spec.md), independent of icon creation |
| Asset pack and toolbar | Their separate existing artwork |

Preserve the [catalogue image dimensions](ui-spec.md#catalogue-image-dimensions) of each
actual image. Changing a selection or displaying a fallback must never write a Prefab.

Use the packaged illustrations below in the style picker and as the management
card fallback when the root icon is unavailable. Keep the loaded root's icon ahead
of the illustration. If the packaged file is missing, the picker uses the recorded
native image. Use the same illustration for the structure in generated icons.

| Illustration | Structural bindings |
| --- | --- |
| [GO Viaduct](../../assets/BridgeGOViaduct.svg) | [GO profile](../../tools/BridgeIcons/Profiles/GOViaduct.json) |
| [Art Deco Viaduct](../../assets/BridgeArtDecoViaduct.svg) | [Art Deco profile](../../tools/BridgeIcons/Profiles/ArtDecoViaduct.json) |

## Original SVG and permitted edits

Each style supplies one profile and one representative template to the shared
structure factory. Derive the template from a verified original for the style.
Use the original SVG whenever
available. Its artwork supplies the silhouette, perspective, component outlines,
paint order and shading. Bridge geometry may determine how the artwork moves.
A style name, screenshot, road thumbnail, similar bridge, generic family drawing
or fresh projection of a mesh cannot supply the structure.

Keep the bridge generator's variant, donor, deck arrangement, meshes and native
references unchanged. The variant identifies the input image to verify. The style
determines the template to draw. Given the same style, deck roles and road inputs,
all accepted images for that style must produce byte-identical SVGs. The selected
road determines the traffic features even if the representative shows other lanes
or transport modes.

Keep every original immutable. Record its identity and digest, and retain the
representative's element mapping in the offline authoring evidence. Recheck the
mapping when the artwork changes. A prepared template must retain its correspondence
to the original vector shapes.

### Source identity

[Permanent composition](../../src/BridgeBuilder/Systems/BridgeGenerationSystem.Composition.cs)
uses the variant returned by the structure generator. Read `RecordedIcon` when present.
Otherwise use the donor's `UIObject.m_Icon`. A style picker image or a previous root's
generated thumbnail cannot select a variant. Reject an empty reference. The
[source reader](../../src/BridgeBuilder/Bridges/BridgeIconSource.cs) takes an immutable
byte snapshot and closes the stream on the game thread. Use the
[registered resource hosts](../../src/BridgeBuilder/UI/BridgeCardIcon.cs) in their
native priority order.

| Reference | Source of bytes |
| --- | --- |
| `Media/…` or `/Media/…` | Resolve through the `gameui` database aliases. |
| `assetdb://…` | Resolve the registered database location or direct asset identity. |
| `coui://…` | Read within the registered local host roots. |
| `data:image/…` | Decode the supplied inline image. Verify its bytes like any other original. |
| Recorded GO Viaduct or Art Deco Viaduct reference | Use the matching embedded catalogue SVG after the identity check below. |

Reject unsupported schemes and missing originals. Verify the SHA-256 of the input
bytes within the selected style and check the deck count. Preserve the
[checkout rules](../../.gitattributes) for byte-sensitive packaged SVGs, including
the specified CRLF endings. Do not normalize text before hashing.

The catalogue has 58 structure templates and 94 accepted style and source pairs.
Keep the source lists and representative choices explicit.

- The 58 [profile files](../../tools/BridgeIcons/Profiles) each contain one
  representative in `variants`. The [compiled registry](../../src/BridgeBuilder/Bridges/BridgeIconProfiles.g.cs)
  accepts 36 additional identities through `aliases`. An alias records the native
  filename and SHA-256 digest. For an embedded illustration also bind the recorded
  URI. An alias cannot change geometry, paint order, width or deck bindings.
- The four blue `Suspension` inputs use a [compiled projection](#compiled-profile-options).
  Validate the selected source. An alias needs no second runtime read of
  `FiveLaneSuspension.svg` because the complete frame is already compiled.
  With `panels`, still resolve the verified representative PNG for its palette.
- For profiles that consume representative source bytes, use a verified
  representative directly. For an alias, resolve its registered artwork through
  `Representative(style, digest)`. Read a bound SVG filename from the game's
  `Game` or `BridgesAndPorts` icon directories or a bound PNG through its
  `assetdb://global/` reference. Verify its digest on the caller's thread before
  starting the workers. Reject unknown inputs and unavailable or changed
  representatives. Never choose a drawing by lane count or input order.

Use the corresponding Small Wide original for each quay. Keep these choices
available without optional content. `QuayMedium01.svg` remains an accepted
alias of the regular quay.

| Style and source binding | Representative |
| --- | --- |
| [Quay](../../tools/BridgeIcons/Profiles/Quay.json) | `QuaySmallWide01.svg` |
| [QuayShallow](../../tools/BridgeIcons/Profiles/QuayShallow.json) | `QuaySmallWide02.svg` |
| [QuayDeep](../../tools/BridgeIcons/Profiles/QuayDeep.json) | `QuaySmallWide03.svg` |

The four leisure pier styles use their medium drawings. `TrussViaduct` uses
the rail drawing and `SuspensionDouble` the highway
drawing. The latter retains its lower wall even though it shares the five-lane
upper frame with blue `Suspension`.
Likewise `GoldenGateDouble` uses the unbadged `GoldenGate.svg` with its own
two-deck bindings. Shared artwork never changes the number of decks.

GO Viaduct and Art Deco Viaduct each have a dedicated catalogue SVG. Keep the
original PNG identities for GO and for both Art Deco variants (six lanes and four
tracks). A verified native PNG digest identifies the style's drawing. Permanent
generation uses the selected variant's exact recorded asset database URI with the
matching embedded SVG. Reject an unknown URI, a mismatched style or altered artwork.

Embed the unchanged illustrations in both the runtime and offline check assemblies.
Verify each illustration against its profile's `artworkSha256` when compiling the
profile and reading the resource. All accepted inputs for that style use the same
vector paths. Do not trace a PNG, sample its palette or save a converted template.

### Source geometry

Map original elements or subpaths to fixed parts, moving parts, spanning members, deck surfaces,
markings and foreground occluders. For ungrouped or compound paths, split only where different
motions or paint layers require it. Preserve curves, holes, shared boundaries, local transforms,
clipping and overlapping faces. Do not assume semantic IDs or select parts by fill color alone.
A source with insufficient evidence for a required edit is unresolved.

When the representative needs conversion, verify its style and digest against
the [profile bindings](../../tools/BridgeIcons/Profiles) before decoding it. Normalize
SVG transforms, commands and basic shapes in memory. Only a verified representative
supplied solely as PNG may use contour conversion. Trace the boundaries and holes of
its color regions after removing mapped badges. Use reviewed visibility windows for
road paint beneath existing foreground features. Do not embed pixels in the output,
trace a screenshot or infer hidden structure. If a badge obscures native detail, restore
it from the verified, unbadged original SVG of that exact design. Check the requested
PNG identity before resolving the mapped SVG, then verify the SVG digest and bindings.
If the exact original is unavailable, report the missing source. A similar silhouette
or a badge color cannot establish this correspondence.

The normalized prototype and any intermediate images live only for the current
request. Never write them to a source asset, sidecar, temporary image, cache or
save. The [profile compiler](../../tools/BridgeIcons/CompileProfiles.cjs) stores
source identities, numerical bindings and drawing instructions. The converted prototype is
distinct from the final custom icon covered by [persistence](#persistence-and-updates).

## Template storage and SIMD execution

Compile native vector templates or, for request-time normalization, just their verified bindings offline into
[embedded typed arrays](generation-spec.md#generation-numeric-storage-in-embedded-typed-arrays).
Use the existing `HardcodedNumbers` container and request-local lifetime. Store each style
independently and share only common inputs. The following are separate contiguous ranges
within the typed arrays. Offsets and counts use elements of the corresponding array.

| Content | Layout |
| --- | --- |
| Bound positions and curve controls | F64 packed triples `x0,y0,z0,x1,y1,z1,...` in the Prefab frame |
| Original SVG points and controls | F64 packed pairs `u0,v0,u1,v1,...` with matching point indices |
| Calibration and deformation | F64 matrix rows, scale, anchors and displacement coefficients in separate ranges |
| Connectivity and presentation | I32 offsets, counts, point indices, path commands, component bindings and paint order, with U32 colors and flags |

Keep coordinates contiguous without padding or per-point metadata between triples. The
displaced XYZ and projected `u0,v0,d0,u1,v1,d1,...` buffers belong to the active operation.
Do not persist width-dependent depths or visibility splits in the source template.

Require packed binary64 SIMD for batched deformation, projection, residual application and
depth evaluation under the [shared coordinate execution rules](generation-spec.md#generation-cpu-affine-geometry-execution).
Schedule adjacent coordinates offline, including blocks crossing vertex boundaries. Preserve
interleaving through execution without axis-column transposes or a separate loop per style.
Keep source values immutable and handle incomplete blocks without reading past the span.
A single-precision vector path cannot substitute for double-precision arithmetic.
Path decoding, topology decisions, paint ordering and XML serialization are separate work.

The [projection compiler](../../tools/BridgeIcons/CompileSuspension.cjs) verifies
the two-, three-, four- and five-lane SVGs against the
[reviewed source identities](../archive/audits/bridge-icon-projection.md).
Compile geometry only from `FiveLaneSuspension.svg`. Both suspension profiles
reference the same `Types_Suspension_Icon5` data. Preserve their separate
width calibrations, road inputs and presentation options.
For the fixed view, store the projected reference triples and signed displacement per meter
alongside the original coordinates. Evaluate both deck corners and structural points with
the same SIMD operation. For reference triple $Q_i$, precomputed gain $G_i$ and
[half-width change](#structural-identity-across-road-changes) $h$, use

$$
Q'_i=Q_i+hG_i,\qquad Q_i=(u_i,v_i,d_i)^{\mathsf T}.
$$

The reference triple already includes the original artwork's residual. Do not project
the displaced triple again.

### Compiled profile options

Read [drawing options](../../src/BridgeBuilder/Runtime/Icons/BridgeIconRecipe.cs) from the representative variant. In a profile with options, `U32`
contains the start index of the extension in `F64` and the option flags.
The extension holds rail pitch (default 2.7), framing inset (default 0),
then the present values of `roadLimits`, `centerFrame`, `alternateWidth` and
the drawing instructions in that order. Omit the header and extension when
no options are set. Keep the profile separate from any referenced projection.

| Flag | Effect |
| --- | --- |
| 1 | `fitDeck` starts the square fit at the original deck bounds with the measured side margin. Extend it to include the displaced corners. |
| 2 | `panels` attaches a repeated fascia to the displaced projection. |
| 4 | `nativeMarks` permits the matching reference stripes. |
| 8 | `widthFloor: false` exempts the profile from the projected minimum. |
| 16, 32 | `rail.separate` and `rail.lightBed` independently select the track treatment. |
| 64 | `program` supplies [offline drawing instructions](#offline-drawing-instructions). |
| 128 | `roadLimits` sets pavement edges between +1 and −1 across the deck. GO Viaduct uses `[0.946,-0.946]` with `fitDeck`, leaving 2.7% on each side. |
| 256 | `centerFrame` sets the center, minimum radius and margin for the [canvas fit](#projection-and-vector-format). |
| 512 | `alternateWidth` adds a second reference and slope to the [width mapping](#style-specific-width-mapping). |

A `projection` binds one visible deck and excludes `program`. Require a projection
for panels, native marks and centered framing. The [projected template](../../src/BridgeBuilder/Runtime/Icons/ProjectedIcon.cs)
uses its own `U32` palette. The last four `I32` entries identify the pavement,
first foreground path and first and last unbound paths. Reserve the half-open
interval from pavement to foreground for road paint. Preserve source order for
unbound silhouettes.

For [SuspensionDouble](../../tools/BridgeIcons/Profiles/SuspensionDouble.json),
the [panel attachment](../../src/BridgeBuilder/Runtime/Icons/BridgeIconPanels.cs)
uses three `lateral` rows. Divide the drop, horizontal pitch and rib width in
`[4.6875,15,10.3,3]` by the first value. Sample face and rib colors at
`[40,136,35,136]` in the representative PNG. Add `[-4,-5,-6]` to the pavement
start point index to locate the displaced face endpoints and cap return.
Repeat ribs from the first endpoint and trim the last rib at the second.
Include the bottom edge in the fit. These samples supply no depth.

### Offline drawing instructions

Compile each `program` offline into palette coordinates, inset, optional
inclusion and exclusion masks and ordered layers. Each path specifies its
color index, stroke, closure, round joins, radius and points. Bind each point
to a deck. Use −1 for side displacement, 0–3 for corners, 4–5 for the two
edge stations and 6 for a rigid anchor with a local offset. Preserve cubic controls and the original layer order around
each road. The runtime reads the numeric instructions without loading scripts.

- [Clark Street](../../tools/BridgeIcons/Programs/ClarkStreet.cjs) places one
  continuous closed road between two layers. Keep each stepped tower rigid
  about its peak and bind the two trusses to their own deck edges.
- [Swing Bridge](../../tools/BridgeIcons/Programs/SwingBridge.cjs) uses three
  layers for the two approaches and the turned span. Bind fascia returns to
  the respective corners and both trusses to the turned span. Trace only
  the stationary pier and pivot inside the specified masks.

## Two factories and one merged icon

Every request uses the same structure factory and the same road factory. The
style ID selects verified data. No style name may select a separate runtime
renderer, width function, road painter or merger. The two factories share the
resolved configuration, Prefab frame, source mapping and palette. For a depth-based
merge, each must return editable primitives with spatial bindings, paint and source order.
Neither emits a standalone SVG or independently fits its output to the canvas.

| Factory | Inputs and result |
| --- | --- |
| Bridge structure factory | First supply the final surface boundaries for every deck and span. Then derive the load-bearing deck, fascia, supports, towers, cables, mechanisms and structure-mounted details from the original SVG. Apply the resolved deformation. Exclude replaced pavement and markings. |
| Road factory | Fit the selected road, track or path to those boundaries. Return the running surfaces, lane markings, rails, arrows and road-dependent attachments for all decks and spans. Preserve the resolved direction and offsets of each section. |

Assign each accessory once according to its source role. For example, an integral truss rail
belongs to the structure and a barrier supplied by the selected road belongs to the road.
Both factories use the shared SIMD operations. Decoration, projection and rendering do not
introduce additional factories.

Each surface boundary carries its deck identity, transverse limits, longitudinal stations,
elevation, orientation, mapped inner corners and depth binding. Width follows the
[style-specific width mapping](#style-specific-width-mapping) of the selected layout.
Length follows the representative span in the original icon, independent of the
length placed in a city. Use the same boundary coordinates on both sides of a joint.

| Road component | Width and length response |
| --- | --- |
| Pavement and verge | Fit both dimensions using the [deck interpolation](#deck-interpolation). |
| Continuous stripe, curb or rail | Extend along the span while retaining the section width and applicable track gauge. |
| Transverse joint or stop line | Extend across its assigned strips while retaining longitudinal thickness. |
| Arrow or road symbol | Center each arrow on its contiguous direction group. Keep other lane symbols within their own strips. Use the projected patch and final canvas for [arrow dimensions](#lane-markings-and-arrows). |
| Sleepers or trees | Repeat at the designated spacing with continuous phase across connected spans. Clip surface paint at the boundary and place whole objects only at eligible stations. |

## Composition workflow

Keep projected geometry editable through visibility resolution. A fragment can carry
complete SVG paint while its associated faces remain available for intersection and
subdivision. The compositor applies complementary clips to the original paint at a cut.

**Permanent creation and offline entry points**

```mermaid
flowchart TD
    A{Operation?} -->|Display, rename or reload| C[Read the committed image without writing]
    A -->|Interactive preview| Preview[Return the private preview before asset preparation]
    A -->|Permanent creation| Products[Use the resolved variant and final owned deck products]
    Products --> Prepare[Prepare appearance, pack membership and native presentation]
    Prepare --> Source[Read the recorded or donor icon on the game thread]
    Source --> Snapshot[Capture elevated roads and validate the owned auxiliary link]
    A -->|Offline test| T[Load a source and a road snapshot or synthetic layout]
    Snapshot --> D{Source digest, deck bindings and layout valid?}
    T --> D
    Source -->|Unavailable| J[Report failure without committing a replacement]
    Snapshot -->|Invalid| J
    D -->|No| J
    D -->|Yes| Select[Resolve the verified representative for this style]
    Select -->|Unavailable or invalid| J
    Select -->|Ready| Compose[Compose one SVG using the two factories below]
    Compose -->|Failure| J
    Compose -->|Offline| V[Check the result in memory without writing a root]
    Compose -->|Permanent| M[Encode UTF-8 as Base64 and assign the data URI to the main root]
    M -->|Failure| J
    M --> Plan[Plan and save the owned graph and dependencies]
    Plan -->|Failure| J
    Plan --> Publish{Publication and owner commit successful?}
    Publish -->|Yes| K[Refresh consumers from the committed root]
    Publish -->|No| J
```

**Composition for a verified request**

```mermaid
flowchart TD
    U[Resolve strips and gaps in Prefab coordinates] --> Roles[Resolve main and auxiliary roles and apply any auxiliary inversion]
    Roles --> W[Read the profile and evaluate the main width calibration]
    W --> Type{Apply the projected minimum?}
    Type -->|No| HasSecond{Second network?}
    Type -->|Yes| Floor[Raise the width to the projected minimum if needed]
    Floor --> HasSecond
    HasSecond -->|Yes| Fit[Fit the secondary surface to the main transverse vectors]
    HasSecond -->|No| E[Prepare shared deck corners and road limits]
    Fit --> E
    E -->|Preparation failed| J[Return failure to caller]
    E -->|Parameters ready| P[Start both branches in parallel]
    P --> Q[Read the bound vectors, contours, drawing instructions or projected points]
    Q --> S[Build structural paint, configured attachments and available depth faces]
    P --> F[Road factory prepares surfaces, rails and marking positions]
    S --> H[Wait for both branches to finish]
    F --> H
    H --> R{Both succeeded?}
    R -->|No| J
    R -->|Yes| FitCanvas[Determine the common square canvas from the displaced artwork]
    FitCanvas --> G[Size dividers and arrows on the projected patches and merge]
    G --> Depth[Compare depths on clipped overlaps and split reversals or cycles]
    Depth --> Safe{Consistent order with reviewed fallback for gaps?}
    Safe -->|No| J
    Safe -->|Yes| L[Paint far to near, fit once and serialize one SVG]
    L -->|Composition failure| J
    L -->|Success| Return[Return SVG to the permanent or offline caller]
```

[BridgeRoadWidthSystem](../../src/BridgeBuilder/Systems/BridgeRoadWidthSystem.cs) reads the
selected upper and optional lower Prefabs in the player's vertical order. Reuse the
active elevated composition and its handedness. Take the native snapshot before scheduling
workers. Copy piece centers and widths, composed
lane positions, widths, flags and selected utility types into request-owned data. Keep Unity and ECS access on the
game thread. An unclassified surface with a usable footprint is a valid input. An absent
elevated surface cannot supply the necessary deck boundaries. Preserve the upper selection's
utility flags separately from the running width for [quay services](#quay-services).
The structure and road workers consume managed request data. Keep all native object and
buffer reads outside both workers. Permanent creation waits synchronously for the result.
No worker or merge continuation may depend on the waiting game thread.

Once the bridge structure factory supplies the immutable deck parameters, both factories
use them in parallel and write to separate output buffers. Road surface and rail
preparation can proceed independently of the structure primitives. Once both branches
succeed, determine the final canvas scale and finish the [markings and arrows](#lane-markings-and-arrows)
in the shared frame. Use one scale across decks and patches. Keep the markings out
of the fit calculation so changing a symbol cannot resize the bridge.
Clip pavement and markings to their respective surfaces. Keep raised attachments at their
spatial heights. Resolve [visibility](#depth-based-visibility) across both sets of primitives
before final paint ordering. A road may cover a far support while a near
tower covers the same road. Concatenating two complete layers cannot express that ordering.
Apply the [projection and vector format](#projection-and-vector-format) to the combined
scene, with one canvas fit and one serialization. Never publish a partial result.

With `nativeMarks`, omit the original pavement and stripes from the structure
branch. Only the matching unannotated reference layout at the source width may
reuse the original stripe centers. Apply the same projected width limit to these
stripes. Resolved road features replace the original markings.

Start each derivation from the immutable source or its verified prepared template. Never
accumulate edits on a previously generated icon. Use shared road and decoration components
across compatible styles. Do not rebuild the bridge, capture a preview or traverse render meshes.
If the source is missing, unsupported, unreadable or mismatched, identify the affected variant
and reason. Do not substitute artwork or claim a successful derivation. Ordinary display and
reload of a committed icon must remain independent of the original provider.

## Prefab coordinates and depth

Use the generated bridge root Prefab's local frame for all spatial bindings. Positions are
in meters. Preserve its origin and longitudinal orientation across both decks. Apply each
child's local-to-root transform before comparing positions, including rotated or reversed
parts. Convert source artwork axes, units and offsets once at the source boundary.

| Coordinate | Meaning |
| --- | --- |
| $x$ | Transverse position, negative on the left and positive on the right in the generator's frame |
| $y$ | Vertical position, positive upwards |
| $z$ | Longitudinal station along the Prefab's local Z axis, independent of lane traffic direction |
| $u,v$ | SVG coordinates, rightwards and downwards in the source viewport |
| $d$ | View depth, increasing towards the viewer |

For a parallel view, map a column vector in the Prefab frame to the original artwork with

$$
\begin{bmatrix}u\\v\\d\end{bmatrix}
=
\begin{bmatrix}
a_x & a_y & a_z\\
b_x & b_y & b_z\\
n_x & n_y & n_z
\end{bmatrix}
\begin{bmatrix}x\\y\\z\end{bmatrix}
+
\begin{bmatrix}t_u\\t_v\\t_d\end{bmatrix}.
$$

Calibrate the first two rows to the source SVG. Use their normalized cross product for the
third row, choosing its sign from known foreground and background relationships. When changing
basis, transform the matrix columns and origin together so the same point retains its original
image position and depth order. Preserve the source view even when its image axes are skewed.
For GO Viaduct, Art Deco Viaduct, [Nanpu](../../tools/BridgeIcons/Profiles/Nanpu.json)
and [Lupu](../../tools/BridgeIcons/Profiles/Lupu.json), the catalogue SVG defines
the working view.
Keep the [exact reference slopes](#base-game-longitudinal-projection) $m_A$ and $m_B$
for the two longitudinal edges. Use the SVG's 64-unit frame for structural displacement,
road geometry and rail spacing. Measure marking limits in the final canvas.

For [Nanpu](../../assets/BridgeNanpu.svg) and [Lupu](../../assets/BridgeLupu.svg),
apply the two slopes in the [offline artwork generator](../../tools/BridgeIcons/Generate.cjs).
Use the same projection for the deck and all attached members. Keep the profile
corners and source digest synchronized with the packaged drawing. Use those
corners for the replacement road without tilting the finished SVG.

For GO Viaduct, fit the selected layout between the two retained rim strips.
The `roadLimits` values `[0.946,-0.946]` leave 2.7 percent of the transverse
span at each displaced edge. Preserve all lane fractions inside that interval.

### Current paint order

| Profile binding | Data used for placement and visibility |
| --- | --- |
| [Ordinary SVG](../../src/BridgeBuilder/Runtime/Icons/BridgeIconVectors.cs) | `PrepareVectors` packs SVG coordinates and a drawable index. In [`Deck.Prepare`](../../src/BridgeBuilder/Runtime/Icons/BridgeSvgFactory.cs) the third corner component is `±IconWidth/2`, a signed lateral position. Neither third component measures view depth. [Span bindings](../../src/BridgeBuilder/Runtime/Icons/BridgeIconDepthBindings.cs) supply separate depth fields for the reviewed draw, pedestrian draw and lift patches. |
| [Blue Suspension](../../tools/BridgeIcons/Profiles/Suspension.json) | SIMD updates $d$ alongside $u,v$ using the compiled XYZ bindings and third matrix row. Triangulated structure faces and the replacement road participate in the same depth tests. Curved footings and the compound fascia lack a measured front surface and retain their reviewed slots. |
| [SuspensionDouble](../../tools/BridgeIcons/Profiles/SuspensionDouble.json) | The verified five-lane frame supplies the visible deck and structure depth fields. Retain the PNG-derived corrugated wall in its reviewed position. The lower road remains hidden. |
| [GO Viaduct](../../tools/BridgeIcons/Profiles/GOViaduct.json) | Preserve the abutments, both arch ribs, posts, deck edges and overhead braces. Insert the selected road after zero-based path 15. Replace only paths 16–18, keeping both rim paths 19–20 ahead of the road. |
| [Art Deco Viaduct](../../tools/BridgeIcons/Profiles/ArtDecoViaduct.json) | Use the ordinary SVG path bindings. Move the near and far pairs of fluted shafts and their stepped crowns as rigid parts. Extend the transverse supports and deck faces with the `lateral` coefficients. Insert the selected road after zero-based path 49 and remove paths 50–56, including the catalogue pavement, markings and sidewalks. |
| Converted contours and drawing instructions | Traced PNGs use reviewed openings and layered contours. The [compiled layers](#offline-drawing-instructions) for Clark Street and Swing Bridge preserve source order wherever depth is unmeasured. |

For ordinary SVGs the [profile compiler](../../tools/BridgeIcons/CompileProfiles.cjs)
validates a manually authored `paintOrder` as a zero-based permutation fixed across widths.
The [merger](../../src/BridgeBuilder/Runtime/Icons/BridgeSvgFactory.cs) checks that its
length matches the complete source drawable count. Without it the merger visits slots
in source order. This sequence initializes the fallback order. Removed paths retain
their slots. A road patch follows its original `after` slot, with patches sharing a slot
emitted in reverse surface order. A value of minus one precedes all layers. Every
input for the style uses the representative's slots and paint order.

The zero-based `depthSpans` list identifies reviewed patches in `spans`. Bind each patch
and its same-slot fascia together. An optional parallel `depthFascias` array binds a
separately indexed fascia to the same patch's precedence constraints while preserving
its own paint slot. Minus one denotes the default same-slot case. The footprint applies
to the attached assembly. Never infer the thickness of a fascia from that footprint.

For example, [Lift01](../../tools/BridgeIcons/Profiles/Lift01.json) places the fascia and
road of the rear approach, raised span and near approach in relative slot order
`13 → 8 → 9`. Other layers can intervene. The rear approach and lifted surface are disjoint
at 23.79 meters and overlap at 23.80 meters. Even with the two fallback slots reversed,
the depth test puts the widened rear approach behind the lifted surface at the latter width.

### Depth-based visibility

For the [shared compositor](../../src/BridgeBuilder/Runtime/Icons/DepthScene.cs), bind
each measured point to evidenced Prefab XYZ through its source face,
attachment or measured spatial constraint. Apply the actual deformation and deck fit before
evaluating the [projection](#spatial-displacement-matrix). A two-dimensional point alone
supplies no depth. Markings inherit their supporting surface's depth and local paint order.
Raised rails, towers and cables require their own spatial bindings.

Compare only the common painted area of displaced footprints, including stroke widths,
holes and clips. Bounding boxes can reject disjoint pairs. Evaluate both depths at the
**same** $(u,v)$ throughout each connected overlap. For affine triangles interpolate the
three vertex depths with projected barycentric coordinates and test the extrema at the
overlap vertices. Subdivide curves and non-affine patches until the error is bounded.
Centroids, mean depths and whole-object depth ranges cannot decide a crossing.

Use a common depth unit and origin. The tie tolerance must cover the calibrated absolute
depth error of both bindings and interpolation, plus a relative numerical allowance scaled
by the local depth span. Translating the depth origin must leave the decision unchanged.
Where the difference exceeds tolerance, the larger $d$ is nearer. Add a precedence edge
from the farther piece to the nearer one. Where the sign reverses, split at the equal-depth
boundary and retest each piece. For a cycle, subdivide along the contributing overlap
boundaries and rebuild the constraints. Preserve fills, clips and continuous strokes at cuts.

Paint in stable topological order. Preserve authored detail order for coplanar ties.
Only ties and overlaps lacking reliable depth may use reviewed source relationships,
including `after`, visibility windows or `paintOrder`. Apply them only where consistent
with all known depth constraints. A fixed permutation must never reverse a measured
relationship. Break remaining independent choices by source index, subpath and stable
piece index. If a visible conflict lacks evidence or a cycle survives subdivision, report
the affected variant and overlap and fail composition.

The implementation accepts convex planar faces in packed $u,v,d$ triples. A patch
with distinct end sections uses the triangles A0–A1–B1 and A0–B1–B0. The compositor
clips the projected triangles against each other, evaluates affine depth differences
at every intersection vertex and moves required predecessors before their dependents.
Prefer cutting structure over cutting a road with detailed markings. Keep the source
paths and apply complementary SVG clip polygons to the split paint. Retain local window
references with distinct IDs. Reject an unresolved scene after 256 additional pieces.
Arbitrary curves, strokes and holes without a reviewed decomposition retain the
fallback order. An enclosing rectangle cannot provide their depth.

## Base-game longitudinal projection

Use the following reference for the shared base-game deck outline. Both directions describe
longitudinal edges in SVG coordinates. Orient both toward increasing $u$ for comparison and
reverse their endpoint order together if required by the Prefab's positive Z direction.
The labels $33.04^\circ$ and $32.15^\circ$ identify edges A and B respectively. Never use
these rounded labels as numerical inputs. The exact reference slopes are

$$
m_A=\frac{29122}{44767},\qquad m_B=\frac{27949}{44469}.
$$

For a horizontal advance of one SVG unit the two columns of $D$ give the respective
two-dimensional displacements. For a full reference span use $E$ in source viewBox units.

$$
D=\begin{bmatrix}
1 & 1\\
\frac{29122}{44767} & \frac{27949}{44469}
\end{bmatrix},
\qquad
E=D\begin{bmatrix}44.767&0\\0&44.469\end{bmatrix}
=\frac{1}{1000}\begin{bmatrix}44767&44469\\29122&27949\end{bmatrix}.
$$

These columns are two images of the longitudinal direction. Assigning either column to
transverse X would turn the two nearly parallel edges into a false deck basis. A single
parallel projection maps all parallel Z lines to one direction. Preserve both edge slopes
through the source artwork and use a shared spatial matrix for displacements and depth.

### Nanpu and Lupu catalogue view

Use $(X,Y,Z)$ only for the [offline generator](../../tools/BridgeIcons/Generate.cjs)
construction coordinates, ordered along the span, across the deck and up.
The runtime retains the [Prefab axes](#prefab-coordinates-and-depth).
With the exact $m_A,m_B$ above and the [transverse slope](#spatial-displacement-matrix)
$p$, project each structural vertex and deck corner as

$$
\begin{aligned}
u&=32+0.85(X-25)-0.7(Y-6),\\
v&=V+0.85(X-25)\left(m_B+(m_A-m_B)\frac{Y}{12}\right)+0.7(Y-6)p-Z.
\end{aligned}
$$

Edge A lies at $Y=12$ and edge B at $Y=0$. Center each drawing vertically by
evaluating all split vertices with $V=0$ and setting $V=32-(v_{\min}+v_{\max})/2$.
Use the normalized cross product of the two projection gradients at the deck
center for binary space partition traversal. After reordering the faces, update
the profile indices by face identity so each retained member keeps its binding.

### Spatial displacement matrix

For the base-game profile use this candidate unit orthogonal matrix for calibration.
The [suspension icon measurements](../archive/audits/bridge-icon-projection.md) supply
the fitted transverse slope $p$. The longitudinal slope $q=m_0$ bisects the two edge angles.
Use the ratios below at binary64 precision or better. Decimal entries are rounded for display.

$$
p=\frac{58655}{185565},\qquad
q=\tan\left(\frac{\arctan(m_A)+\arctan(m_B)}{2}\right)
\approx 0.6394595275922922.
$$

$$
A=\sqrt{\frac{q}{p+q}},\qquad B=\sqrt{\frac{p}{p+q}},\qquad C=\sqrt{1-pq}.
$$

$$
M=
\begin{bmatrix}
a_x&0&a_z\\
b_x&-s_y&a_zm_0\\
n_x&n_y&n_z
\end{bmatrix}
=
\begin{bmatrix}
-A&0&B\\
Ap&-C&Bq\\
BC&AB(p+q)&AC
\end{bmatrix}
\approx
\begin{bmatrix}
-0.818050708553&0&0.575146101644\\
0.258576586696&-0.893237968235&0.367782654454\\
0.513742335271&0.449584176884&0.730713952820
\end{bmatrix}.
$$

The unit basis assumes a vertical Y projection and a common image scale. Its rows satisfy
$MM^{T}=I$ and $\det(M)=1$. The third row is the positive cross product of the first two.
Confirm its foreground sign against known occlusions and calibrate the SVG units per meter
$s$ from independent spatial anchors before applying the profile. The fit does not establish
the original camera, metric scale or suitability for every source. Preserve the source mapping
where its axes differ. Keep the calibrated view and scale fixed across road widths before framing.

Let $P$ contain the first two rows of $M$ and let $\mathbf n$ be the third row. For original
SVG point $Q$ bound to Prefab point $X$ in meters, apply the spatial change to $X'$ as

$$
Q'=Q+sP(X'-X),\qquad d'=\mathbf n\cdot X'+t_d.
$$

This retains the source residual even at zero displacement. Resolve visibility in the
actual displaced SVG footprints. Retain the original endpoints for every representative,
including `GrandBridge` and `TrussArchBridge01`. Never force a different outline onto the reference span.

For measured movable spans, fit $p$ from the mean transverse rise and run across
the two ends and $q$ from the bisector of the parent deck's longitudinal edges.
Use the same matrix construction above with these fitted slopes. Divide the mean
transverse run by $A$ times the source width to obtain $s$. Every patch shares the
parent's first A corner as its image origin. With $U,V$ the origin-relative image
coordinates divided by $s$, assign the measured side coordinate $x$ at each edge.

$$
z=\frac{U+Ax}{B},\qquad
y=\frac{Apx+Bqz-V}{C},\qquad
d=n_x x+n_y y+n_z z.
$$

The compiler stores the reference depths and signed gains $+n_x$ on A and $-n_x$
on B per meter of half-width change. Orthogonality gives $n_x d=x+AU-ApV$ in this
frame. At a common image point the shared camera terms cancel. The independent
rounding allowance per span is $0.001 A(1+p)/(s n_x)$ for the measured SVG grid.
Add both allowances to $10^{-9}(1+\max(S_1,S_2))$, where each $S_i$ is the depth
range of one face in meters. Use zero source allowance for the compiled blue
frame's projected triples.

### Deck interpolation

For each mapped four-corner surface patch use the actual displaced start anchors $A_0,B_0$
and end anchors $A_1,B_1$. With normalized transverse fraction $r$ from A to B and longitudinal
fraction $t$ from start to end, use

$$
q(r,t)=(1-r)A_0+rB_0+
t\begin{bmatrix}A_1-A_0&B_1-B_0\end{bmatrix}
\begin{bmatrix}1-r\\r\end{bmatrix}.
$$

The span matrix equals $E$ only for the unmodified reference outline in its reference orientation.
Use the mapped inner road edges for pavement and markings. Preserve the distinction between
the deck outline and its inset traffic surface. Evaluate with at least binary64 precision,
retain the original coordinates for unchanged points and round only at final serialization.

## Road features and direction

Use a snapshot of the selected elevated composition in the root frame. Keep each physical
lane's center, width, travel direction and use. Exclude virtual, master, utility and transverse
connections. Keep physical slave lanes. Co-located road and track uses share a strip.
Preserve unallocated shoulders, asymmetric offsets and separators. Never infer lane count
from the bridge variant, road width, name or number of markings in the source artwork.

Order positive-width surface lanes by increasing Prefab X. Exclude underground connections.
Combine coincident uses at the widest participating lane width. Resolve direction from the
road or cycle flags so an inverted tram cannot reverse a shared car lane. Opposing traffic
on one centerline shares a two-way strip.

Preserve the authored edges of unequal-width neighbors. Split only an actual overlap.
For a current right edge $R_i$, next left edge $L_{i+1}$ and ordered centers $x_i,x_{i+1}$,
use the following right limit when $R_i>L_{i+1}$, then start the next strip no earlier
than that limit.

$$
R'_i=\min\left(R_i,\max\left(L_{i+1},\frac{x_i+x_{i+1}}{2}\right)\right).
$$

Clip strips to the deck. Fill uncovered intervals from the selected piece footprints and
unclassified surfaces, retaining available colors or using neutral pavement. Overlapping
layers contribute width only once. Leave any remaining gaps as shoulders. An unknown
section can contain recognized lanes. Preserve those lanes and leave only the unresolved
area without inferred markings, arrows or rails.

Resolve traffic handedness once in native composition. After applying any
[auxiliary inversion](#auxiliary-direction), group adjacent strips with the same resolved
direction for [arrow placement](#lane-markings-and-arrows). Point the tip toward the
corresponding longitudinal endpoint. Leave unknown directions unmarked. Distinguish
same-direction lane dividers from opposing-flow boundaries. Do not draw a divider through
an intervening median. Keep arrows inside their group and place them at readable stations
between foreground members. Preserve the road surface and lane markings beneath them.

Distinguish general traffic, public transport, cycling, walking, parking and track use with
surface treatment or geometry. Render rails along the track, including rails embedded in
a shared road lane. Do not add motor arrows to sidewalks, shoulders, parking or rail-only
surfaces. Direction changes at equal width must leave the structural drawing unchanged.

For a strip with several uses, [classify the surface](../../src/BridgeBuilder/Runtime/Icons/RoadIconFactory.cs)
in the following order. Keep track flags independently so embedded rails survive
surface selection. Traffic flags determine whether an arrow is eligible.

| First matching use | Fill | Direction |
| --- | --- | --- |
| Parking | `#49596c` | None |
| Bicycles only | `#287c74` | Forward, reverse or both |
| Public transport on a road | `#a3473d` | Forward, reverse or both |
| General road traffic | `#666363` | Forward, reverse or both |
| Dedicated track | `#3a3a3a` | See [track artwork](#track-artwork) |
| Pedestrian | `#beb9b1` | None |
| Unclassified surface | Supplied color or `#666363` | None |
| Uncovered shoulder | `#555457` | None |

### Track artwork

Read `TrackLaneData.m_TrackTypes` from each selected composition lane. Merge co-located
uses before drawing, preserving one pair of rails per physical track and any road
direction. Apply the same treatment on both decks, on open leaves and on fixed spans.
The original Bridges and Ports SVGs verified by the [icon profiles](../../tools/BridgeIcons/Profiles)
give these counts for complete icons.

| Native artwork | Sleeper rows and counts | Rail paths |
| --- | --- | --- |
| `LiftBridge01.svg` | Single track, 4 + 8 + 5 | 6 |
| `LiftBridge02.svg` | Two rows, each 5 + 9 + 5 | 12 |
| `DoubleTramTrackLiftBridge.svg` and `DoubleSubwayTrackLiftBridge.svg` | One shared row, 4 + 8 + 5 | 12 |
| `DoubleSubwayTrackTrussArchBridge.svg` | Two rows, each 15 | 4 |

Draw the bed first, then timber sleepers (`#a1886c`), then light rails (`#dcdcdc`).
Use the dark lift bed (`#3a3a3a`) or the subway truss's native deck (`#b3c2b1`).
Retain asphalt beneath embedded tracks and omit their sleepers. A pair of adjacent
dedicated tram or subway tracks may share a sleeper in the compact lift treatment.
Keep separate rows on the wide lift and subway truss. Never bridge a median or a
different lane use. Use the native proportions as illustrated dimensions, independent
of the physical gauge. Per track, center the two rails about 44% of a strip apart
on a single track, 36% on separate paired tracks and 48% on a compact pair.

Measure the mean length $L$ of the two longitudinal edges in the 64-unit reference
view. With nominal pitch $P$, use $N=\max(1,\lfloor L/P\rfloor)$ sleeper stations,
centered at $(j+0.5)/N$ for $0\le j<N$, occupying 45% of the pitch. Use $P=2.8$
on the compact lift, $2.7$ on the wide lift and general spans, and $2.53$ on the
subway truss. Use the same transverse fractions on adjoining segments. Each disconnected
patch has its own stations. Keep the original foreground, clips and openings.

Set `rail.pitch` to 2.8 for Lift01, Lift04 and Lift05. Lift02 uses
`rail.separate` with the default pitch. TrussArch03 uses pitch 2.53 with
both `rail.separate` and `rail.lightBed`.

### Lane markings and arrows

For physical strip edges $L_i,R_i$ on a centered deck, use normalized boundaries $a_i,b_i$
and illustrated strip width $w'_i$. Evaluate all vertices with [deck interpolation](#deck-interpolation).

$$
a_i=\frac{1}{2}+\frac{L_i}{W_{\mathrm{real}}},\qquad
b_i=\frac{1}{2}+\frac{R_i}{W_{\mathrm{real}}},\qquad
w'_i=(b_i-a_i)W_{\mathrm{icon}}.
$$

Use the projected Euclidean lengths in the same coordinate frame as the final
square canvas. Let $C$ be its side length in that frame. After normalization
$C=256$. Before normalization divide 256 by the uniform [output scale](#projection-and-vector-format).
In [ordinary composition](../../src/BridgeBuilder/Runtime/Icons/BridgeSvgFactory.cs),
`FinishRoads` uses the larger of the fitted width and height after including all
patch corners. In the blue Suspension working view $C=2R$. Use this shared side
length for all [road paint](../../src/BridgeBuilder/Runtime/Icons/RoadIconFactory.cs).

Define the projected transverse span $T(t)$ and longitudinal length $L(r)$ of
the current patch using the two image coordinates of $q$.

$$
T(t)=\lVert q(1,t)-q(0,t)\rVert_2,\qquad
L(r)=\lVert q(r,1)-q(r,0)\rVert_2.
$$

On each deck count physical directional strips $n$ for dividers and direction
groups $g$ for arrow widths. A two-way strip contributes one to $n$ and a
two-way group contributes one to $g$. Use the following crowding factors.

$$
c_d=\min(1,\max(0,(n-4)/4)),\qquad c_a=\min(1,\max(0,(g-4)/4)).
$$

Paint a shared boundary once. Limit the full divider width to one percent of
the canvas side at both ends. For adjacent strips use the following normalized
half-width, then apply the physical strip count adjustment.

$$
\delta_i=\min\left(\frac{0.005C}{\max(T(0),T(1))},
 0.12\frac{\min(w'_{i-1},w'_i)}{W_{\mathrm{icon}}}\right),\qquad
\delta_i^*=(1-0.45c_d)\delta_i.
$$

The larger endpoint bounds every intermediate transverse length under bilinear
interpolation. For a retained blue Suspension stripe, measure both original end
widths and multiply both by the same factor, the lesser of one and $0.01C$
divided by the larger width. Preserve each end's midpoint. The limit applies
to lane paint. Track gauge, rail width and sleepers follow their own bindings.

Draw each divider as one continuous band from $t=0$ to $t=1$ before clipping and
foreground occlusion. Use light `#e5ded0` between lanes with the same resolved direction.
Keep the source marking color between opposing directions. Apply this rule to every
template, including blue Suspension. Keep arrows and track sleepers independent of
the divider. Paint embedded rails without dedicated sleepers on shared pavement.

For arrows only, scan each deck in transverse order. A direction group is a maximal
run of adjacent strips with the same nonempty direction. A different direction starts
another group. A strip with `Flow.None` ends the run and receives no arrow. Neither
strip type, surface color, embedded track nor `MarkBefore` breaks a run. A forward or
reverse group gets one arrow. A `Flow.Both` group gets one forward and one reverse
arrow. Do not combine either one-way direction with a two-way group.

For the arrow equations, index groups by $i$. If group $i$ spans physical strips
$j$ through $k$, substitute their outer edges and summed illustrated width for the
single-strip dimensions.

$$
a_i^{\mathrm{group}}=a_j,\qquad
b_i^{\mathrm{group}}=b_k,\qquad
w_i^{\prime\mathrm{group}}=\sum_{\ell=j}^{k}w'_\ell
=(b_k-a_j)W_{\mathrm{icon}}.
$$

Use these group values for $a_i,b_i,w'_i$ in the arrow formulas. The center is the
midpoint of the combined interval, including when strip widths differ. An arrow may
straddle an internal divider. Paint the divider continuously beneath the arrow.
Retain the physical strips for all surfaces, boundaries, rails and sleepers.

Fix the projected arrow length from tip to tail midpoint at ten percent of the
canvas side. The group width and crowding affect only its transverse dimensions.
For a one-way arrow use the following center fraction, longitudinal half-length
and station. Set $\sigma=+1$ for forward and $\sigma=-1$ for reverse.

$$
r_i=\frac{a_i+b_i}{2},\qquad h_a=\frac{0.05C}{L(r_i)},\qquad
t_0^*=\min(0.912,0.99-h_a).
$$

For a two-way group, place both arrows on the same centerline when $4h_a\leq0.96$.
Use the one-way station for the forward arrow and the following station for
the reverse arrow, allowing a gap of 0.02 and end margins of 0.01.

$$
t_{\mathrm{reverse}}=\min(0.47,t_0^*-2h_a-0.02).
$$

If the two arrows cannot fit in sequence, place them side by side. Assign the
half nearer A to forward travel and the half nearer B to reverse travel.
Recompute the center, projected length, one-way station and available width
for each half. Keep the original group count.

Visit patches in reverse order within each deck. A group fits when every arrow
has $h_a\leq0.49$ at its own center. Draw each group once on its last suitable
patch. If the group does not fit, try the preceding patch on the same deck.
Omit only groups that fit nowhere. Never shorten an arrow to span a gap.

For the resulting station $t_c$, evaluate the projected span at the head corners
$t_h$. Limit their full separation to eight percent of the canvas side. The shaft
uses 39 percent of the head width. Here $a_i,b_i$ refer to the allocated interval.

$$
t_h=t_c+\frac{0.017}{0.078}h_a\sigma,\qquad
p_i=\min\left(\frac{(0.92-0.30c_a)(b_i-a_i)}{2},
\frac{0.04C}{T(t_h)}\right),\qquad s_i=0.39p_i.
$$

Join the following vertices into a closed polygon. Measure the complete symbol
before foreground clipping. A nearer member may obscure part of it.

$$
\begin{aligned}
\text{Tip}          &\quad q(r_i,t_c+h_a\sigma),\\
\text{Head corners} &\quad q(r_i\pm p_i,t_h),\\
\text{Shoulders}    &\quad q(r_i\pm s_i,t_h),\\
\text{Tail corners} &\quad q(r_i\pm s_i,t_c-h_a\sigma).
\end{aligned}
$$

Splitting a strip into adjacent strips of equal direction must leave the arrow
geometry identical to that for a single strip of their summed width, including
on a short span.

## Deck layout and attachments

Map the resolved transverse and longitudinal deck coordinates to the corresponding edges and
stations in the original SVG. Use separate mappings for upper and lower decks. Replace only
the mapped surface, markings and affected accessories. Remove obsolete painted lanes before
drawing new ones. Clip new content to its deck. Apply [depth-based visibility](#depth-based-visibility)
where rails, towers and cables overlap it. A projecting handrail, arrow or tree must never move the next lane.
Use the actual selected section, upgrades and traffic direction. Apply traffic-side conversion
once, preserving already resolved lane order.

- Preserve section boundaries, gaps, offsets and asymmetry. Use native coordinates when present.
  For a contiguous centered strip layout specified only by ordered widths $w_i$, the total
  width and the center of strip $i$ are

  $$
  W=\sum_{i=1}^{n} w_i,\qquad
  x_i=-\frac{W}{2}+\sum_{j=1}^{i-1}w_j+\frac{w_i}{2}.
  $$

- Distinguish carriageways, pedestrian surfaces, sidewalks, medians, cycle and bus lanes,
  grass, embedded tram rails and dedicated rail or subway track. Place directional arrows
  within their contiguous direction groups. Derive shared boundary markings once. Draw rails and sleepers
  along the track alignment. Do not infer traffic from width, localized names or thumbnail pixels.
- Show barriers, trees, overhead supply and other attachments only where the resolved layout
  supports them. Preserve unknown surfaces by their footprint and available appearance without
  inventing traffic, arrows or decoration. Keep [Road Builder optional](cross-environment-spec.md#dlc-and-mod-compatibility).
  Use native layout data and project-owned artwork without loading Road Builder or its thumbnails.
- For two decks, resolve the two layouts independently in the same frame. Preserve vertical
  separation, centerline offsets, orientation and support connections. Fit the secondary
  network to the [main network's illustrated width](#double-deck-width) while retaining
  each network's own strips.
- Respect the source's illustrated proportions. Apply the same mapped width change to
  connected anchors in their respective deck frames. Never feed icon coordinates back into
  bridge geometry, materials, motion or LOD.

## Style-specific width mapping

Each bridge style $b$ defines its own positive reference width $W_{0,b}$ in meters and
dimensionless width coefficient $k_b$. Resolve `reference` and `factor` independently
from the representative's calibration, using the style default for each omitted field.
Use the same pair for every accepted input, independent of road layout and lane count.
The structure factory maps the resolved Prefab width $W_{\mathrm{real}}$ once, before
publishing deck parameters to both factories. The formulas in this section give the
style calibration before the [projected width minimum](#projected-width-minimum).

$$
W_{\mathrm{icon}}=W_{0,b}+k_b\left(W_{\mathrm{real}}-W_{0,b}\right).
$$

A drawing that needs a different slope above 13 meters may specify `wideFactor`
on the representative or its style. Resolve the representative first, then the style.
If neither supplies it, use the effective $k_b$. For a supplied slope $k_w$,
the two-slope calibration in meters is

$$
W_{\mathrm{icon}}=W_{0,b}+k_b(W_{\mathrm{real}}-W_{0,b})
 +(k_w-k_b)\max(0,W_{\mathrm{real}}-13).
$$

The branches meet continuously at 13 meters. Use the selected main network's
native width for both terms. All aliases inherit the representative's slopes.

For all three quays, use the same four deck corners in $A_0,A_1,B_1,B_0$ order,
an 8-meter source and reference width, and $k_b=0.25$. Use the following
single-slope calibration in meters without the projected minimum.

$$
W_{\mathrm{icon}}=8+0.25(W_{\mathrm{real}}-8)=6+0.25W_{\mathrm{real}}.
$$

The same road must have the same width on the final canvas for all three
quays. Compare the two projected ends after the common fit using the
[projected span and canvas side](#lane-markings-and-arrows).

$$
\mathbf v_{\mathrm{out}}(t)=\frac{256}{C}\bigl(q(1,t)-q(0,t)\bigr),\qquad
T_{\mathrm{out}}(t)=\lVert\mathbf v_{\mathrm{out}}(t)\rVert_2
=\frac{256}{C}T(t),\qquad t\in\{0,1\}.
$$

Compare corresponding ends across styles. The two ends of one drawing can
differ. Preserve each wall's own construction and center its
[visible services](#quay-services) on the displaced end face.

For [Dam](../../tools/BridgeIcons/Profiles/Dam.json) retain the 15-meter source
width for displacement. Set $W_{0,b}=32\,\mathrm{m}$, $k_b=0.4$ and $k_w=0.84$.
With both widths in meters, this gives

$$
W_{\mathrm{icon}}=19.2+0.4W_{\mathrm{real}}+0.44\max(0,W_{\mathrm{real}}-13).
$$

Move the two sides and the spanning face with the wider road. Keep the native
network and dam geometry unchanged. As for other quasi-bridges, do not apply
the projected minimum.

For the single-slope formula the reference width stays unchanged. For $0<k_b<1$, narrower roads appear wider and
wider roads appear narrower. Use $k_b=1$ for true scale. For example, a style with
$W_{0,b}=20\,\mathrm{m}$ and $k_b=0.4$ maps 8 and 64 meters to 15.2 and 37.6 meters.
These values illustrate one calibration. They are not global defaults.

For $k_b>1$, widths above the reference expand to separate dense lanes. Blue Suspension
uses $W_{0,b}=2\,\mathrm{m}$ and $k_b=1.3$ across all four source variants. With widths
in meters its wide-road branch is

$$
W_{\mathrm{icon}}=2+1.3(W_{\mathrm{real}}-2)=1.3W_{\mathrm{real}}-0.6.
$$

The wide-road branch alone leaves a 5-meter road only 5.9 illustrated meters between
the cables. To keep narrow roads visible, evaluate both lines from the native width
and select the larger result once as follows.

$$
W_{\mathrm{icon}}=\max\left(2+1.3(W_{\mathrm{real}}-2),\;
17+0.5(W_{\mathrm{real}}-17)\right).
$$

Both branches give 14.1875 illustrated meters at 11.375 meters, so the calibration is
continuous. Before the projected minimum, a 4-meter path gives 10.5 illustrated meters.
The original wide-road formula gives 15 meters for a 12-meter road and 42.3 meters for a 33-meter road.
Only blue Suspension sets `alternateWidth` to `[17,0.5]`. A double-deck suspension
template receives an already illustrated width from its own calibration. Keep the
reference width distinct from each template's source width.

### Truss width calibration

Use the four profiles below with the same [two-slope formula](#style-specific-width-mapping).
Widths are in meters. The source width $W_t$ sets the original span of the
drawing. The calibration reference $W_{0,b}$ sets the intercept of the first
branch. Never use it as a replacement for the template width or as a maximum.

| Style | $W_t$ | $W_{0,b}$ | $k_b$ | $k_w$ | $W_c(13)$ |
| --- | ---: | ---: | ---: | ---: | ---: |
| [ArchedTruss](../../tools/BridgeIcons/Profiles/ArchedTruss.json) | 15.4364013671875 | 33.75 | 0.59 | 0.62 | 21.5075 |
| [ArchedTrussDouble](../../tools/BridgeIcons/Profiles/ArchedTrussDouble.json) | 15.4364013671875 | 73.5 | 0.7575 | 0.6055 | 27.67125 |
| [ArchedTrussHollow](../../tools/BridgeIcons/Profiles/ArchedTrussHollow.json) | 18 | 40 | 0.63 | 0.61 | 22.99 |
| [DIYTrussApproach](../../tools/BridgeIcons/Profiles/DIYTrussApproach.json) | 20 | 41.5 | 0.64 | 0.58 | 23.26 |

For the selected main network's width $w$, compute the illustrated width before
the projected minimum. The equivalent form below makes the transition explicit.

$$
W_c(w)=W_c(13)+
\begin{cases}
k_b(w-13),&0<w\leq13,\\
k_w(w-13),&w>13.
\end{cases}
$$

Use the same calculation above 64 meters. The [test range](#truss-width-checks)
does not clamp the input. Apply the projected minimum once, then fit the secondary
deck to the main one for both double-deck styles. Preserve the original span length,
the structural faces and the physical Prefab geometry. Other truss styles keep
their own profiles.

### Projected width minimum

Keep a bridge deck legible in the original view by setting a lower bound on its width
perpendicular to the projected centerline divided by the length of that centerline.
Measure in source coordinates before the common canvas fit. Uniform framing leaves the
ratio unchanged. Keep the existing style calibration for every pier, quay and dam
identified by [`IsQuasi`](../../src/BridgeBuilder/Bridges/BridgeStyleDefinitions.cs).
Set `widthFloor: false` in these 11 profiles and verify membership offline.

Use the main deck's original corners $A_0,A_1,B_1,B_0$ in travel-station order on
each side. For a fully hidden main deck use the visible template with the main network's
native width. Use the full parent deck for movable spans and the longest centerline
for separate same-level patches such as the open swing bridge. Never apply a new
minimum to the secondary deck, individual leaves or approach patches.

$$
L=\frac{A_1+B_1-A_0-B_0}{2},\qquad
T=\frac{A_0+A_1-B_0-B_1}{2},\qquad
r_0=\frac{|L_uT_v-L_vT_u|}{L_u^2+L_v^2}.
$$

Let $w=W_{\mathrm{real}}$ in meters. Use this continuous minimum ratio.

$$
r_{\min}(w)=
\begin{cases}
0.14+(w-4)\frac{0.08}{9} & 0<w\le13,\\
0.22+(w-13)\frac{0.14}{20} & 13<w\le33,\\
0.36+(w-33)\frac{0.12}{31} & 33<w\le64,\\
0.48+0.002(w-64) & w>64.
\end{cases}
$$

Let $W_c$ denote the style calibration above and $W_t$ the original template width.
The [shared width calculation](../../src/BridgeBuilder/Runtime/Icons/IconWidthFloor.cs)
uses the projected ratio gain $g$ per illustrated meter of full width.

$$
W_{\mathrm{icon}}=\max\left(W_c,\;W_t+\frac{r_{\min}(w)-r_0}{g}\right).
$$

For a deck displaced along its measured mean transverse vector, use $g=r_0/W_t$.
For blue Suspension and the five-lane template in SuspensionDouble, evaluate $T$
on the projected gain vectors instead of the corner positions to obtain $T_G$.
These gains apply per meter of half-width change, so use
$g=|L_uT_{G,v}-L_vT_{G,u}|/(2(L_u^2+L_v^2))$. Reject a degenerate centerline,
zero transverse extent or a gain that reverses the widening direction.

Use the transverse scale $W_{\mathrm{icon}}/W_{\mathrm{real}}$ for a single deck or the
main network's boundaries, lane offsets, gaps and section widths.
The road factory can use the original normalized positions directly on the mapped deck.
Do not scale them twice. Preserve lane count, direction and unknown section footprints.
Keep the projection matrix, span length, heights and physical Prefab geometry unchanged.

### Auxiliary direction

Require the selected lower network and `products.Carried` to be present together or absent
together. For two networks, validate exactly one entry in `products.Main`'s `AuxiliaryNets`
that references the owned carried network. Preserve unrelated auxiliary entries.
The sign of the carried link's vertical offset must agree
with the [variant arrangement](../../src/BridgeBuilder/Bridges/DeckArrangement.cs).
Do not infer the direction from the lower deck's label or the user's preference alone.

Read `m_InvertWhen` on that link. For `Never`, retain both layouts. For `Always`,
[reverse only the auxiliary layout](../../src/BridgeBuilder/Runtime/Icons/BridgeSvgFactory.cs).
This is the upper layout when `SecondNetAbove` is true and the lower layout otherwise.
Reverse strip order, swap forward and reverse travel and move every divider to the
same physical boundary. A reversed strip inherits the original following strip's
`MarkBefore`, or no mark at the outer edge. Preserve two-way and undirected strips,
widths, track types and pavement. Keep the main layout unchanged and never apply
handedness twice. Reject other inversion modes, missing links and contradictory roles.

### Double-deck width

Use the selected variant's `DeckArrangement`. When `SecondNetAbove` is true the lower
network is main. Otherwise the upper network is main. Require that arrangement for every
double deck, even when the original artwork fully hides one surface. Use the main network's
native width alone for $W_{\mathrm{real}}$. Changing the secondary width alone must leave
the main deck, structural silhouette and framing unchanged.

Both networks use the resulting $W_{\mathrm{icon}}$. For a native secondary width $W_s$,
map every transverse distance $x_s$ relative to its centerline to
$x'_s=x_s W_{\mathrm{icon}}/W_s$. This linear fit preserves normalized lane positions,
width fractions, gaps, asymmetric offsets and directions. Apply it once by passing the
secondary layout's original fractions to the fitted corners. Keep each network's native
width for computing those fractions.

Matching nominal widths alone can leave unequal projected widths. At each corresponding
end $j\in\{0,1\}$, use the displaced main surface's projected transverse vector $V_j$
and the secondary surface's original projected center $C_j$. Order both sets of edges
by the same Prefab X direction. With $m$ for main and $s$ for secondary, use

$$
V_j=B'_{m,j}-A'_{m,j},\qquad C_j=\frac{A_{s,j}+B_{s,j}}{2},
\qquad A'_{s,j}=C_j-\frac{V_j}{2},\qquad B'_{s,j}=C_j+\frac{V_j}{2}.
$$

This preserves the secondary centerline and span even for nonparallel source edges.
At station $t$, interpolate the secondary half-span correction from the two ends.
For a point bound to that surface with signed lateral coefficient $k$ from $-1$ on
edge A to $+1$ on edge B, apply the projected correction

$$
D_j=\frac{V_j-(B_{s,j}-A_{s,j})}{2},\qquad
\Delta Q_s=k\left((1-t)D_0+tD_1\right).
$$

Templates with a positive near-edge coefficient on A use the opposite sign for $D_j$,
so that a unit coefficient moves A to its fitted position. Use this correction in
place of the symmetric displacement below for secondary attachments,
control points and clipping windows. Keep fixed points fixed and move rigid groups using
their shared anchor. Retain separate depth bindings and retest changed overlaps. When the lower
surface is completely hidden, omit its paint. If that hidden network is main, use its
native width with the visible surface's source calibration to define the illustrated span.

## Structural identity across road changes

Use the bridge generator's resolved reference deck, structural allowances, side offsets and
profile bindings. For symmetric changes use
$h=(W_{\mathrm{icon}}-W_{\mathrm{source}})/2$, where $W_{\mathrm{source}}$ is the width
represented by the original SVG template. It can differ from the style's $W_{0,b}$.
The signed displacement coefficient $k$ belongs to each structural point and is independent
of $k_b$. Apply the change along local X before projection. For the unit basis use the
calibrated image scale $s$ below. For a matrix with image scale already included use $s=1$.

$$
\begin{bmatrix}x'\\y'\\z'\end{bmatrix}
=
\begin{bmatrix}x+kh\\y\\z\end{bmatrix},
\qquad
\begin{bmatrix}\Delta u\\\Delta v\\\Delta d\end{bmatrix}
=kh\begin{bmatrix}s a_x\\s b_x\\n_x\end{bmatrix}.
$$

Use zero for fixed points and opposite unit coefficients for rigid sides only where that
matches the actual generator. For asymmetric or nonuniform movement use the resolved per-part
offsets or recorded transformations. Move rigid groups intact. Reconnect spanning paths at
shared anchors, moving associated curve controls with their endpoints. Preserve fixed central
assemblies. If widening exposes an area hidden in the original, extend only a documented
continuation of its source geometry. Unresolved hidden structure requires source review.

| Component | Required response to a wider road |
| --- | --- |
| Side towers and cable planes | Move outward with their supporting edge. Preserve tower height, column section, cable gauge and longitudinal stations. |
| Crossbeams and diagonal braces | Reconnect their endpoints to the moved columns. Preserve thickness and the style's bracing pattern. |
| Suspension cables and hangers | Preserve the characteristic sag and anchor arrangement. End each hanger on its cable and supported deck. |
| Cable stays | Retain pylon shape, fan or harp pattern and the correct attachment side. |
| Beams, arches and trusses | Preserve the position above or below the road, chord profile, panel pattern and support type. |
| Piers and foundations | Follow the actual bearing arrangement. Widen spanning caps while retaining individual shaft profiles. |
| Movable spans | Preserve the original open pose, including pivot angles, raised leaves, lift height, swing orientation and gaps between approaches. Keep cables, towers and counterweights attached. |
| Quays, piers and dams | Retain the defining wall, platform, piles or dam body and the actual supported surface. |

Keep originally vertical straight members vertical. Both ends of a rigid post or pier
share the same transverse displacement. Retain intentional source slopes and curves.
On a traced color boundary use one displacement for a continuous vertical run of
at least four sampling steps. Short raster steps alone do not identify vertical members.

Keep both structural faces on the single deck of [ArchedTruss](../../tools/BridgeIcons/Profiles/ArchedTruss.json)
and on both decks of [ArchedTrussDouble](../../tools/BridgeIcons/Profiles/ArchedTrussDouble.json)
and [ArchedTrussHollow](../../tools/BridgeIcons/Profiles/ArchedTrussHollow.json).
After the original SVG transforms, each face extends two units vertically below
the road edge in the 64-unit view. Move the near fascia (`#505d5c`) rigidly with
its deck edge. Bind the front end face (`#606b68`) to both edges with `lateral`
weights. Retain these source paths when replacing the road surface.
Paint the pavement before these faces on the single deck. On both double-deck
styles paint the lower pair of faces before its pavement, then the upper pair
before its pavement. Keep the foreground truss visible over the road.

### Suspension towers

For [Suspension01](../../tools/BridgeIcons/Profiles/Suspension01.json), both footings
and both tower assemblies span the deck. Bind the two sides of each compound path
separately. Move each leg, its return, the matching cable and the bearing below it
with the same deck edge. Leave the arch crown centered. Span the tower cap and its
inset between the same moving legs so they remain joined as width changes.

For [SuspensionGolden](../../tools/BridgeIcons/Profiles/SuspensionGolden.json),
use `SuspensionBridge03.svg` for both verified inputs. Move each cable plane
and its tower legs together. Extend the foundation caps across both sides.
Paint the far cables before the deck, and each portal arch behind its near
tower. Retain the fascia and replace only the original running surface and
markings.

Bind a complete portal arch with one `affinePaths` entry. Each triple gives
the zero-based drawable, near point and far point indices. Use `[15,6,1]` and
`[24,0,1]` for these two arches. The [compiler](../../tools/BridgeIcons/CompileProfiles.cjs)
requires a single parent deck, distinct anchor indices and one entry per bound
path. Exclude removed paths and any path with a rigid side, fixed placement,
lateral weights or per-point deck assignments. Use the original SVG viewBox
coordinates after the element and ancestor transforms. Let $u_N,u_F$ denote
the two distinct horizontal anchor coordinates and $\mathbf s_N,\mathbf s_F$
their two-dimensional displacements from the corresponding deck edges.

$$
t(u)=\frac{u-u_N}{u_F-u_N},\qquad
\begin{bmatrix}u'\\v'\end{bmatrix}
=\begin{bmatrix}u\\v\end{bmatrix}
+(1-t(u))\mathbf s_N+t(u)\mathbf s_F.
$$

For symmetric displacements the signed weight is $k(u)=1-2t(u)$. Allow
extrapolation past either anchor. In the [vector renderer](../../src/BridgeBuilder/Runtime/Icons/BridgeIconVectors.cs),
reject a missing anchor, a horizontal span $|u_F-u_N|<10^{-8}$ or a collapsed
or reversed transform. Require

$$
1+\frac{s_{F,u}-s_{N,u}}{u_F-u_N}>0.
$$

Apply the affine map after the original element and ancestor transforms. Use
the same map for the coordinates that determine the canvas fit. Preserve the
entire path's `d` string, including every elliptical arc command and its
parameters. Moving only the endpoints would let the SVG renderer rescale the
arc radii independently of the rest of the arch.

### Movable spans

For a movable surface use ordered span patches. Each patch records its original A start,
A end, B end and B start, followed by the source layer after which it is painted. Apply
the parent deck's side displacements to those corners. Map the same lane fractions and
directions onto every patch in its own longitudinal orientation. Keep the space between
disconnected patches clear. Use the last suitable patch of each level for [arrows](#lane-markings-and-arrows).
Opening the bridge in its icon does not change the generated network or its motion.
Preserve Clark Street's closed native view. Fit one continuous running surface between
the original approaches. Do not rotate either leaf or introduce a gap at the center.

A uniform stretch of a finished SVG cannot satisfy these rules. At equal width, changing only
lane directions or pavement must leave structural anchors unchanged. At equal road layout,
changing from a beam to a below-deck arch must preserve the lane drawing in deck coordinates.

### Quay services

Read water, electricity and sewage independently from utility lanes on the
selected network's active pieces, including layers excluded from the running
width. Follow the native and Road Builder convention for order and color.
Use the quay's own vector paths without a Road Builder dependency.

| Order from near to far | Native utility flag | Color |
| --- | --- | --- |
| Water | `WaterPipe` | Blue `#7ac6ff` |
| Electricity | `LowVoltageLine` or `HighVoltageLine` | Orange `#e39c03` |
| Sewage | `SewagePipe` | Ochre `#9a8a39` |

Filter the ordered list before positioning it. Repeated flags and both voltage
classes together still produce only one symbol per service. Ignore catenary
and stormwater. With no matching service, omit all pipe parts. Keep the deck
and wall unchanged for every selection.

For all three quays, bind each pipe's body, opening and rim as three distinct
fixed paths in `utilities`. Exclude those paths from static `pose` and pavement
removal. Store the wall axis, pitch and source centers in `utilityLayout`.
The [structure factory](../../src/BridgeBuilder/Runtime/Icons/BridgeSvgFactory.cs)
positions the groups on the end wall (drawable 0) in the 64-unit working view.
Let $N,F$ be the midpoints of the wall's near and far vertical edges after
width displacement. Their midpoint $C_w$ is the mean of
the four wall corners. For $n$ visible pipes and zero-based index $i$ in the
filtered list, use

$$
C_w=\frac{N+F}{2},\qquad
\mathbf e=\frac{F-N}{\lVert F-N\rVert_2},\qquad
P_i=C_w+6\left(i-\frac{n-1}{2}\right)\mathbf e.
$$

Let $B_i$ be the center of the original combined bounding box of all three
parts of pipe $i$, including the rotated rim and exposed pipe body. Translate
each part by $P_i-B_i$, preserving its shape and
shading. A single pipe sits at the wall center. A pair sits three units to
either side. With all three present, electricity occupies the center and the
other two pipes sit six units to either side. Keep no slot for an absent service.

The [offline checks](../../tools/BridgeIcons/FactoryCheck/BindingChecks.cs) encode
water, electricity and sewage as bit values 1, 2 and 4. Use these masks only for test
selection. Read the selected network's actual utility flags during generation.

| `--utilities` | Water | Electricity | Sewage |
| --- | --- | --- | --- |
| 0 | No | No | No |
| 1 | Yes | No | No |
| 2 | No | Yes | No |
| 3 | Yes | Yes | No |
| 4 | No | No | Yes |
| 5 | Yes | No | Yes |
| 6 | No | Yes | Yes |
| 7 | Yes | Yes | Yes |

## Projection and vector format

Retain the original viewpoint, lighting, stroke treatment and relative shading. Match new deck
artwork to that view. Preserve unaffected occlusions and apply the
[depth rules](#depth-based-visibility) to changed overlaps. When implementing
[visual edits](#creation-and-subsequent-edits), apply asset colors only to mapped
paint regions. Preserve unaffected fills and strokes. Keep markings legible on
light and dark backgrounds.

Use the source viewBox as the working frame. Fit the combined painted extents including strokes
into a transparent square with a consistent inset. Scale uniformly and center once. Use explicit
square dimensions and `viewBox="0 0 256 256"` for output. Canvas normalization must not change
the source perspective or stretch individual features.

Blue Suspension uses `centerFrame: [32,32,32,1]`. Its road paint stays inside the structural outline. Use the displaced
structural points to fit the source frame around its center $(32,32)$. Keep at least the
original half-extent and allow one source unit around the outermost points. Apply this
transform once to all layers, including arrowheads.

$$
R=\max\left(32,1+\max_i\max\left(\lvert u'_i-32\rvert,\lvert v'_i-32\rvert\right)\right),
\qquad
\begin{bmatrix}u_{\mathrm{out}}\\v_{\mathrm{out}}\end{bmatrix}
=\begin{bmatrix}128\\128\end{bmatrix}
+\frac{128}{R}\begin{bmatrix}u'-32\\v'-32\end{bmatrix}.
$$

Emit UTF-8 SVG using basic paths, polygons, lines and groups. Exclude external resources,
scripts, DTDs, raster captures, fonts, badges and localized text. Use invariant numeric formatting,
stable element order and deterministic tie breaking. Equivalent visual inputs must produce
identical bytes across locales, names and owner UUIDs. Different owners may have identical icons.

## Persistence and updates

Every new permanent bridge uses one self-contained `data:image/svg+xml;base64,` URI
in the owned main root's `UIObject.m_Icon`. This applies to fixed, movable, single-
and double-deck styles, including quays, piers and dams. The `bridge-icon` stage of
[permanent composition](../../src/BridgeBuilder/Systems/BridgeGenerationSystem.Composition.cs)
runs after the preview return and `BridgeNativePresentation.Prepare`, before
[PlanNew](../../src/BridgeBuilder/Runtime/Persistence/BridgePrefabPersistence.cs).
[PermanentDataUri](../../src/BridgeBuilder/Runtime/Icons/BridgeSvgFactory.cs) encodes
the completed SVG as UTF-8 bytes and Base64. Store that result once on
`products.Main`. The [management card](../../src/BridgeBuilder/Runtime/Catalog/BridgePresentationIcons.cs)
uses a loaded generated SVG ahead of any packaged representative. Keep all other native
presentation and [persistence requirements](persistence-spec.md) in force.

Keep the variant or donor's original native reference intact. Follow the
[local deployment procedure](../contracts/development-contract.md#generation-13-deploy-coherent-increments-and-preserve-healthy-assets)
for code increments. Deployment and [native acceptance](#native-acceptance) are
separate. Complete the required native checks in a player-started game and
report them as pending until observed. Local installation, asset pack rendering
and offline URI checks cannot establish native network icon support.

Keep the prototype's own thumbnail intact. Apply the generated presentation only to the owned
root after style-specific assignments. Preserve source roads, shared dependencies, auxiliary
networks and pack membership. Do not introduce temporary host URLs, loose icon files, new
asset identities, city-save fields or external icon services.

### Creation and subsequent edits

The permanent creation hook uses the verified structure palette, selected layouts
and service flags. The appearance palette of a bridge asset is not an input to
this hook. Preserve committed SVGs and custom thumbnails across generator updates.
Recoloring an existing asset does not invoke the creation hook. The edit contract
below applies when adding support for icon changes on an existing owner.

| Event | Required behavior |
| --- | --- |
| Permanent creation | Compose once from final inputs before saving the root. |
| Published prototype reference | Only self-check may upgrade a [verified existing root](#self-check-icon-inputs). |
| Visual edit with icon update support | Recompose from the revised structure, deck layout or mapped colors. Commit the revised icon with the visual change and refresh both consumers together. Verify each edit path independently. |
| Rename, language change, camera movement, card refresh or ordinary load | Reuse the committed bytes without generating or rewriting them. |
| Backup, export, restore or deletion | Follow the root's existing ownership and lifecycle. No separate icon cleanup is necessary. |

Follow the [persistence contract](../contracts/persistence-contract.md) on operation failure.
Report the affected operation through existing localized error handling. Do not publish a partial
asset or report a successful icon update when assignment or persistence failed.

### Self-check icon inputs

Automatic and manual self-check may replace the exact prototype reference
written by the [published bridge writer](self-check-spec.md#published-prototype-icons).
Eligibility comes from the saved root and matching network selection. Never
infer it from a recognizable bridge image or initiate migration during ordinary
display. Preserve `data:` values, including SVGs generated during development.

The [inspection resolver](../../src/BridgeBuilder/Runtime/Inspection/BridgeLegacyIconSource.cs)
uses the [committed metadata](../../src/BridgeBuilder/Runtime/Catalog/BridgeAssetMetadata.cs).
Initialize catalogues only when needed. Reuse the inspection's owner snapshot
for the style catalogue.

1. Require a supported deck mode and an available variant with the exact
   published reference. For `Draw01` variant `DrawBridge01` compare against
   `Media/Game/Icons/DrawBridge01.svg`, the released movable generator's
   `NativeIcon`. For other variants use `RecordedIcon` or the donor's native
   icon. Do not infer identity from a filename or picker fallback.
2. Resolve the saved upper and optional lower IDs through the
   [deck catalogue](../../src/BridgeBuilder/Bridges/DeckCatalog.cs). Require
   the saved deck count. Start with the upper selection's width and type to
   establish main and carried roles. Repeat structural variant selection with
   the main network's width and type. For `Suspension02` use the upper network
   for this selection even when carried. Require the selected variant's own
   released URI to match again before resolving the [representative](#source-identity).
3. Require each selected source to be an instance of its corresponding
   owned network's type. This allows [deck cloning](../../src/BridgeBuilder/Bridges/BridgeDeckCloner.cs)
   to persist a native base type for a Road Builder or other provider subclass.
   Match the root to the main selection and any carried asset to the auxiliary
   selection.
4. Filter auxiliary links by the owner's carried-deck names. Preserve unrelated
   links. A single deck must have no matching link or owned carried asset.
   For a double deck require one owned carried asset outside dependency snapshots
   and exactly one matching link. Check the asset identity, expected name, link
   target and elevation sign against the selected arrangement. Use the link's
   `Always` or `Never` for [inversion](#auxiliary-direction). Never substitute
   the current UI choice.
5. Leave the saved icon untouched if selection, ownership or orientation is
   ambiguous. A missing source file or directory or an unsupported input during
   composition also skips the upgrade. Other failures follow the
   [self-check transaction](self-check-spec.md#published-prototype-icons).

Use the same source reader, road capture, service flags, parallel factories,
depth merge and [data URI encoding](#persistence-and-updates) as permanent
creation. The self-check transaction owns publication. Preserve the UUID, CID,
saved networks and all geometry. An unchanged second inspection must not
generate another SVG, rewrite the root or repeat the migration notice.

## Acceptance criteria

Exercise every registered style with applicable deck modes. Use paired inputs that vary one
property at a time. Record unsupported combinations separately from failures.

### Sources and composition

| Comparison | Required observation |
| --- | --- |
| [One template per style](../../tools/BridgeIcons/FactoryCheck/Program.cs) | Check all 94 source identities against 58 templates. For fixed deck inputs compare each alias's SVG bytes with direct use of its representative. Reject unregistered style and digest pairs and invalid representatives. In `--canonical` mode verify every source while emitting only the representative results. |
| [Permanent icon round trip](../../tools/BridgeIcons/FactoryCheck/BindingChecks.cs) | Exercise every registered source through the permanent entry. Decode the URI, compare the SVG bytes with direct generation, recover the UI component from the offline serialized fixture and read the card dimensions. Check card priority, migration eligibility and completion without a game-thread continuation. Test registered host lookup separately in the game. |
| Shared drawing path | Exercise all 58 profiles through the same pair of factories and merger. Verify default options without a header, optional data offsets, projected path ranges, panel anchors, program layers and road insertion points. Check that style names only select data in the drawing pipeline. |
| Two-factory merge | Verify that each attachment occurs once, the road obscures far supports, foreground members obscure markings and either factory's failure prevents partial publication. |
| Original layout, mapped width equal to source width and original colors | Overlay the derived icon on the representative in source coordinates. Unedited structure, contours, shading and occlusions coincide. Allow the specified secondary fit where the original transverse vectors differ. |
| Missing, unsupported or changed source with stale mapping | Derivation reports the source issue. No substitute is committed and existing icons still display. |
| Verified native source requiring conversion | Exercise the [factory checks](../../tools/BridgeIcons/FactoryCheck/Program.cs) against the original bytes. Check paint order, restored badge-obscured details, outline holes and visibility windows. Reject mismatched originals and incompatible deck selections. Verify that no converted image is saved. |

### Road and deck layout

| Comparison | Required observation |
| --- | --- |
| Auxiliary inversion | Exercise both height signs, asymmetric traffic, dividers and rail strips. Invert only the carried network. Verify that the main network and width are unchanged. Reject missing, duplicate and inconsistent links before persistence. |
| Road features | Compare equal-width one-way, two-way and asymmetric layouts, reversed lanes, bus and cycle lanes, pedestrian strips and shared tracks. Count visible arrows, check tip direction, verify gaps and exclude duplicate or nonphysical lanes. |
| Base-game road snapshots | Replay representative elevated alleys, highways, asymmetric and divided roads, pedestrian streets and transit lanes through all four source identities for the same Suspension template. Check actual lane centers, widths and uses, including a 3-meter lane beside a 1-meter walkway. |
| Unknown sections | Exercise an unknown median, outer strip, overlapping layer, entirely unclassified surface and a recognized shared tram lane inside an unknown section. Verify total width, neighboring offsets and absence of invented symbols. |
| Grouped arrows | Compare unequal adjacent widths with one strip of their summed width. Require identical arrow vertices, even when types, colors, embedded tracks or markings differ. Check runs of eight lanes, alternating directions, a neutral gap and adjacent two-way strips. For groups that fit, verify one arrow per one-way group and two per two-way group before clipping. Repeat after auxiliary inversion and on short terminal spans. |
| Arrow dimensions | In the 256-unit output measure 25.6 units from tip to tail midpoint and at most 20.48 units between head corners. Check wide and narrow groups, both directions, different source canvas sizes and both decks. Exercise short patches, paired arrows in sequence and side by side, and insufficient space. |
| Lane dividers | For each template verify one full-length light band per marked same-direction boundary, including reversed lanes. Verify that divider thickness follows the physical strip count even under a grouped arrow. Verify a maximum full width of 2.56 units at both ends in the 256-unit output, including retained reference stripes. Check the opposing color, uninterrupted span, median gaps, arrow count and rail sleepers. |
| Prototype comparison and legibility | Compare the five-lane Suspension original with the same template carrying different highway layouts. Inspect narrow, seven-lane, eight-lane and extra-wide cases at 32, 64, 128 and 256 pixels. Measure adjacent arrow spacing perpendicular to travel in the fitted image. Check occlusion and divider contrast visually. |
| Independent width and length changes | Vary one dimension at a time. Check shared seams, arrow proportions, track gauge and repeat phase across spans. |
| Native track artwork | Compare all five reference SVGs with the corresponding track layouts. Check rail and sleeper counts, colors, paired rows, spacing, shared pavement and one or both visible decks. |
| Same beam or arch bridge with equal-width one-way and two-way roads | Arrows and divider patterns change while support locations stay fixed. |
| Asymmetric and left-hand layouts, with and without optional content | Offsets and directions remain correct without double mirroring or a mandatory external provider. |
| Pedestrian, rail, tram and mixed double decks | Correct surface, track count, deck order and visible lower structure. |
| Main and secondary networks | Test both variant arrangements with the secondary narrower, equal and wider. Hold the main width fixed and verify identical framing, structural anchors and transverse vectors at both ends. Reverse roles and check the selected main controls the result. |
| Unequal source widths and nonparallel edges | Check Extradosed01 and Suspension02 at both ends and intermediate stations. Verify common projected spans, each original centerline, attached members, clip windows and normalized lane fractions. Include a hidden lower main, a hidden secondary and single-deck regression cases. |

### Geometry and visibility

| Comparison | Required observation |
| --- | --- |
| [Projected width minimum](../../tools/BridgeIcons/FactoryCheck/WidthChecks.cs) | Independently divide the fitted quadrilateral area by the squared centerline length. Require at least 0.14, 0.22, 0.36 and 0.48 at 4, 13, 33 and 64 meters respectively. Check both sides of the slope changes, unchanged broader calibrations, quasi-bridge exemptions, secondary fits and the new onset of movable-span overlaps. |
| Base-game edge projection | Recover both reference vectors from the exact ratios. Verify all four corners, shared lane boundaries and zero-displacement overlays for the reference and distinct source outlines. |
| Prefab basis and signed width change | Verify the three axis projections against source anchors. Widening moves the left side towards negative X and the right towards positive X without height or station drift. Confirm depth order against overlapping source faces. |
| Style-specific width mapping | Test below, at and above the effective reference width. Verify representative overrides, missing-field fallback, identical calibration for aliases, shared seams and section proportions. Check both sides of the blue suspension transition. |
| Current layer regression | Verify an exact permutation and actual serialized order of fascia and road paint at 33 and 64 meters in the [paint checks](../../tools/BridgeIcons/FactoryCheck/PaintChecks.cs). Reject duplicate, missing and out-of-range slots. Inspect dense markings on full and short patches at 32, 64 and 128 pixels. |
| [Depth-based merge](../../tools/BridgeIcons/FactoryCheck/DepthChecks.cs) | At 1, 4, 10, 13, 24, 33, 48 and 64 meters, the reference width and either side of a crossing, check the visible face at shared projected locations. Test each lift approach independently against the raised span and foreground towers. Exercise reversed depth within one overlap, a three-face cycle, coplanar markings, missing bindings and a permutation contradicting known depth. Verify complementary clip coverage and stable output across repeated runs and depth-origin shifts. |
| Vertical members | Compare originally vertical straight edges across narrow, reference and wide layouts after all source transforms. Check shared endpoints and intentional slopes. |
| Geometry before rendering | At 1, 4, 10, 13, 24, 33, 48 and 64 meters and the effective reference width check positive finite mapped widths, strip sums, signed side coordinates, nonfolding patches, attachments and hinge offsets. For blue Suspension verify XYZ membership, projection and depth bounds. For source-only drawings verify measured landmarks and side displacements without claiming unobserved depth. |
| Widen, narrow and restore the original configuration | Each result matches direct derivation from the original SVG without cumulative drift. |
| Same road on beam and below-deck truss or arch variants | Road composition stays recognizable and each underside is distinct. |

### Style checks

| Comparison | Required observation |
| --- | --- |
| [Nanpu and Lupu](../../tools/BridgeIcons/FactoryCheck/BindingChecks.cs) | Check both longitudinal slopes against the exact reference ratios in the packaged drawing and the profile. Inspect the generated decks at narrow, reference and wide widths. Check Nanpu's stay anchors, Lupu's arch and hangers, vertical supports and frame clearance. |
| GO Viaduct catalogue match | Verify that the embedded SVG matches the packaged illustration byte for byte. At 13 meters compare all 35 retained paths, control points, fills and framing. Check attachment movement on narrower and wider decks, the two reference slopes, direction markings and 19 sleeper stations on one dedicated track. |
| Dam deck | Check that 4, 13, 24, 33 and 64 meters map to 20.8, 24.4, 33.64, 41.2 and 67.24 illustrated meters. Verify continuity at 13 meters, unchanged section fractions and contact with both displaced sides. |
| Art Deco Viaduct catalogue match | Verify the embedded illustration against the packaged SVG. Check both native inputs, the shared road replacement, the two original longitudinal slopes and attachment of both pier pairs at narrow, reference and wide widths. Verify that a rail selection leaves no catalogue road stripes or sidewalks. |
| Open movable spans | Check the original posture, longitudinal orientation, clear openings, order of foreground members and one occurrence per direction group on its last suitable patch on narrow and wide layouts. |
| Clark Street | Check the original closed deck and one continuous road or track surface at all widths. |
| [Quay widths](../../tools/BridgeIcons/FactoryCheck/QuayChecks.cs) | For the same road on all three styles compare all four final SVG corners relative to the first in the 256-unit view. Require matching longitudinal and transverse vectors within 0.000001 unit per coordinate and verify each corner meets the rim. Cross 1, 4, 8, 10, 13, 24, 33, 48 and 64 meters with all eight service masks. Confirm native aliases match their representative. |
| [Quay services](#quay-services) | Compare all eight masks for each style and width. Check colors, near-to-far order, complete three-path symbols, rigid translation, centering and spacing. In particular, water and sewage together must occupy adjacent positions. Changing the mask may move the other symbols but must preserve the wall and deck. Verify each voltage separately and together, and test stormwater and catenary alone. |
| Suspension01 towers | Check both towers before the canvas fit at narrow, reference and wide widths. Verify continuous legs and returns, centered arch crowns, matching cap and inset spans, cable attachments and footing alignment. |
| [SuspensionGolden portals](../../tools/BridgeIcons/FactoryCheck/GoldenChecks.cs) | At narrow, reference and wide widths, check both arch anchors, the original arc commands under the composed transform, footing joins and cable alignment. Confirm far cables remain behind the deck and each near tower remains in front of its arch. Verify both source identities. |
| Same suspension bridge with narrow, medium and wide roads | Deck width and tower spacing change together. Braces meet columns, hangers meet the deck and tower sections remain consistent. |
| [Arched truss deck thickness](../../tools/BridgeIcons/FactoryCheck/SlabChecks.cs) | Compare all five decks in the packaged and generated icons. Before the final canvas fit, verify the two-unit vertical thickness, continuous corners and attached faces at narrow, reference and wide widths. Test both main-deck arrangements. |

### Truss width checks

Exercise the [four calibrations](#truss-width-calibration) at 1, 4, 6, 8, 10,
13, 16, 20, 24, 33, 48 and 64 meters. Include both main-deck arrangements on
each double deck. Verify the projected minimum and compare the final painted
road in a 64-unit square. Measure perpendicular to the centerline using the
four transformed pavement corners, excluding fascia, markings and truss members.
Divide the quadrilateral area by the centerline length. For measurements in the
256-unit output, divide that result by four.

Use these reference targets in 64-unit canvas coordinates with a tolerance of
0.1 unit. Use full precision for geometry. These checks do not define additional
runtime width limits.

| Style | 6 m | 10 m | 13 m | 33 m | 64 m |
| --- | ---: | ---: | ---: | ---: | ---: |
| ArchedTruss | 12.6 | 14.3 | 15.6 | 22.1 | 28.9 |
| ArchedTrussDouble | 13.3 | 15.1 | 16.5 | 21.6 | 27.5 |
| ArchedTrussHollow | 12.4 | 14.1 | 15.3 | 21.6 | 28.1 |
| DIYTrussApproach | 11.0 | 12.4 | 13.6 | 20.3 | 28.0 |

### Owner lifecycle

| Comparison | Required observation |
| --- | --- |
| [Published prototype migration](self-check-spec.md#published-prototype-icons) | Compare the decoded result with direct creation for the same source, decks, orientation and utilities. Include a fixed bridge, a movable bridge, a quay and a double deck with the main network below. Preserve unknown and custom images. |
| Rename, locale switch, existing owners and repeated generation | Preserve committed bytes across nonvisual operations and ordinary loading. Repeat inputs produce byte-identical SVG. Test any icon-aware visual edit separately for atomic updates. |
| Failed save, cold reload, export and restore | No stale successful update, lost icon, changed identity or temporary host dependency. |

### Offline evidence

Keep [offline road replay](../../tools/BridgeIcons/SuspensionCheck/Program.cs) separate from
live composition and UI validation. Record the resource identity and selection conditions
with each [snapshot set](../../tools/BridgeIcons/SuspensionCheck/BaseGameRoads.json).
Successful rasterization alone does not establish that lanes are legible.

Compare SIMD results against an offline scalar binary64 reference for zero displacement,
asymmetric changes, curves, sparse bindings and counts around SIMD block boundaries.
Check coordinate and depth results, original paint order at ties and serialized output.
Confirm packed double instructions on the actual game runtime and report scalar paths and
measured timings separately. A vector API call alone does not establish SIMD execution.

Inspect offline contact sheets at 32, 48, 64, 96 and 128 pixels on light and dark backgrounds.
Check clipping, contrast, occlusion and identification at small sizes. Measure generation time,
SVG bytes, encoded bytes and complete asset impact. Keep offline checks out of the runtime path.

### Native acceptance

Verify native menu rendering, asset serialization and loading in the game.
Record native construction-menu and management-card display separately, including a player-started
cold load and an exported asset round trip. Verify that pack and toolbar artwork remains unchanged.
Offline rendering and XML checks cannot establish native acceptance. Follow the
[cross-environment evidence limits](cross-environment-spec.md#cross-environment-3-required-matrix-and-evidence-limits).
