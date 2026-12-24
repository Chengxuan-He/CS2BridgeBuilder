# Burrard endpoint portal collision investigation

## Native reservation and terminal reconstruction

The zero-offset node-owned candidate below failed the actual native reverse
validation path: columns and upper assembly still intersect the adjacent edge
body. Ordinary `NetPiece.m_NodeOffset` also produced no cut for the controlled
same-prefab, collinear two-span fixture. Neither change is a complete repair.

The current unpublished construction uses the native movable-bridge gate
reservation primitive on one of the four real portal solids: `NetObject`,
`SetCompositionState=[FixedNodeSize,StraightNodeEnd]`,
`NodeOffset=4.560264587402344`, and
`Attached=false`. All four solids use plain node placement. This includes terminal
nodes, unlike the conditional node ownership of `EdgeEndsOrNode`. The native
`ObjectInitializeSystem` pillar branch takes precedence over its generic net-object
branch, retaining `BaseCollision`; adding this component does not introduce
`IgnoreSecondaryCollision`.

The reservation is the measured maximum column depth about the portal axis.
In the independent native fixture it produces a 9.120529174804688 m node domain
and flat node-side endpoint tangents, including the tested nonzero road slope.
This behavior depends on the actual node subobject and `FixedNodeSize` state,
not merely a large node-offset field on the steel mesh.

`FixedNodeSize` alone does not straighten a terminal node's rounded cap. The
native `StraightNodeEnd` state is also required: `CalculateNodeGeometry` selects
`CalculateStraightSegment`, and `GetStraightNodeLength` reads the same real
RoadNode object's placement offset. This keeps both sides of a terminal half
straight from the cut to the visible portal axis. The installed FerryPierHead
object provides an independent native `NetObject` donor for this state.

The entire original steel is partitioned at both reservation boundaries. The
middle reference span is 50.52937316894531 m; each original terminal retains its
full 4.560264587402344 m domain, including the material embedded in the portal.
The two asymmetric authored ends are separate recipes. Original triangle area
is covered once across all three LODs (maximum per-face residual 2.22e-14).
New cut vertices retain source-triangle indices and barycentric weights for the
existing recorded attribute path; material palettes and source LOD settings are
unchanged. No brace is deleted or replaced with invented geometry.

The native edge basis maps original positive construction Z to the start node,
and negative Z to the end. Both node halves retain construction X. The positive
source terminal reverses local Z and triangle winding; the negative terminal
translates Z into the positive node-half domain. Native handedness changes the
node's `Inverted` selector. To preserve both asymmetric authored ends without a
saved city-specific switch, the middle span has two mutually exclusive native
piece entries: the original recipe for `Edge` without `Inverted`, and an exact
Z-reflected, reverse-winding recipe for `Edge` with `Inverted`. The terminal
selection then follows the corresponding source end automatically. Original
material channels and normal/tangent reflection are retained. The selected road
and overhead section handedness settings are not overridden.

The canonical audit directory (`artifacts/burrard-live-repro-20261121/trusskit/`)
contains the original whole-span numerical stage, source correspondence checks,
168 construction seam cases (three LODs, seven widths, four lengths, both native
handedness states), 84 source reconstruction/winding cases, and resource hashes.
These checks distinguish near-degenerate source faces from stable winding tests.
The 183 final geometry resources reproduce byte-for-byte from the installed
source archive through `tools/GeometryMetaprogram/DIYTruss.py`, which invokes
`DIYTrussTerminals.py` on an isolated intermediate source stage. The former 15
whole-span runtime resources have been moved to `E:/unused`; the retained audit
stage is not a runtime dependency.

The final source is frozen for integration. The controlled native two-edge,
three-node fixture includes carriers on the shared node and both dead ends, with
matching full composition width. All 24 LOD/handedness/endpoint seam cases use
actual native world matrices, native-basis-checked mesh encoding and the audited
CPU shader position decoder. Their maximum residual is 0.000064 m, within the
0.000101 m rounding bound of the retained seven-significant-digit matrix export;
this is not a GPU or bit-exact world-position claim. The native collision fixture
also distinguishes the failing edge-owned and zero-reservation candidates from
the node-owned fixed reservation, which clears both iterator directions while
keeping structural collision on the real solids.

These fixtures are straight and flat. They do not establish curved, sloped or
ordinary-road mixed-junction gameplay acceptance, nor replace the final generated
graph/preview checks and user reproduction. Existing saved assets are not
rewritten. Construction-frame seam checks alone do not establish rendered
continuity; the additional native world-matrix check is retained separately.

## Captured adjacent-span failure and node-owned candidate

The 2026-11-21 16:32:10–16:32:13 local native collision observations identify
owner `b5003ae4d-a875-4fce-9148-08873e6d4b5c`. These observations are not an
ordinary-road-only test: neighboring visible temporary edges use the same Burrard
prefab. The log contains 24 native `OverlapExisting` owner/target pairs.
At the latest captured joint, node `90820:5` is at
`(-18698.87109375, 84.79334259033203, 20345.3828125)`.
Edges `90821:5` and `90850:7` meet there. Each generated a complete four-part
portal at the identical position, producing eight objects instead of four.
For example, foundation `90879:5` intersects duplicate foundation `93422:5`;
upper assembly `90881:5` intersects another column `93418:5` and the neighboring
bridge edge `90850:7`. All are visible and not deleted. This actual pair evidence
supersedes the earlier unconfirmed hidden-original lifecycle hypothesis for this
reproduction.

The candidate replaces the steel piece's eight endpoint `NetPieceObjects` with
four root `NetSubObjects`, each `EdgeEndsOrNode`, zero local position, existing
quaternion `(0,1,0,0)`, and `RequireElevated=true`. It preserves the four collision
solids, all source faces and LODs, original colors, and steel dimensions. It adds
no collision suppression, geometry shrink or node-offset reservation.

`Game.Objects.SubObjectSystem.CreateSubObjects` (lines 1594, 1728 and 1736 in the
retained native extract) creates a node copy and suppresses edge copies only when
`IsContinuous` (1977–2037) accepts exactly two matching-prefab/merge-layer edges,
normalized outward tangent dot at most -0.99, and lateral separation squared at
most 0.01. The captured pair's dot is `-0.9999999999999412`, with coincident
endpoints. Different-style, angular or multi-edge junctions must not be described
as automatically deduplicated by this rule.

The native node rotation multiplied by the existing object rotation differs from
the old piece rotation by 0.0005743642030557524 radians, because native node and
piece tangent frames are distinct. Both are upright. The measured visible-column
axis stays at the node: LOD0/1 residual is zero; LOD2 retains its source residual
0.000030517578125 m. One complete portal still contains 3162/2518/916 triangles.

This is a candidate, not completed connection acceptance. The native collision
paths are asymmetric: `Game.Objects.ValidationHelpers.NetIterator.Iterate`
(943–958 in the retained extract) returns when a traversed object owner is an
endpoint node of the tested edge; `Game.Net.ValidationHelpers.ObjectIterator`
still tests the edge body. The independent native fixture must cover both
construction directions, later edits, ordinary-road connections and real-solid
positive controls. Same-prefab native node cuts must also be measured separately
from the earlier distinct-prefab probe. No terminal geometry reservation is
justified solely by that earlier probe.

## Reopened after the four-region change

The user subsequently reproduced the connection failure with the four-region
implementation. The current captured owner is
`bd20e935d-fc5f-4207-9f19-03977f13fa97`, created at
2026-11-21T07:15:31Z, with the same selected Road Builder identifier below.
Its saved steel piece references four distinct portal objects at each endpoint;
the first portal mesh CID is `8ee8ede1db707cb5ebe8378ab7ee36d3`.
The new failure is not attributed to an old unsplit asset. The partition preserves
the source geometry but does not complete native road-connection acceptance.

The saved steel piece declares width `23.7998047` m and height range
`[0, 11.0463867]` m, while the selected running composition is 22.5 m wide.
Native composition includes overhead width and height. At that road width the
column's inner boundary is $X=11.25$ m and the upper assembly begins at $Y=6.42578125$ m.
Consequently, the earlier controlled 22.5 m-wide, 4.5 m-high road-box test does not
cover the bridge's complete composition envelope. A new investigation is tracing
the actual edge/node composition, object ownership and temporary update path.
The native composition probe's separate 8 m height is a fixture input, not a
measurement of this saved steel piece or of the ordinary connecting road.

`Game.Net.ValidationHelpers.ObjectIterator.Iterate` suppresses some endpoint-node
checks for connected owners, but its edge-body collision remains. Merely changing
an attachment enum therefore is not an established repair. Its `GetOwner` helper
maps a temporary owner's original identity only while traversing an Owner chain;
the interaction between an updated bridge edge and its pre-existing portal
objects remains a hypothesis requiring actual caller/lifecycle evidence.
`BaseCollision` alone is likewise insufficient evidence: secondary objects may
have `Game.Objects.Elevation`, whose collision-mask overload differs from the
no-elevation overload.

No collision suppression, bounds shrink, source-member displacement or replacement
geometry has been applied in this follow-up. The remaining sections record the
earlier partition implementation and its limited verification, not resolution of
the reproduced gameplay failure.

The [bounded native node probe](native-node-followup.md) subsequently demonstrated
nonzero connected-boundary cuts when the native Road intersection/merge layers
are supplied. Its controlled inputs and teardown failure are recorded separately;
it does not identify the real gameplay blocker or constitute a production repair.

## Observed failure and input identities

The user reported `ObjectOverlap` while connecting an ordinary road at a terminal
portal, in `codex-clipboard-ebef6ad4-4e1e-4d09-be1b-44bcd204ad0b.png`.
The inspected saved bridge is `b7923a0cd-a267-49c2-9f55-ac83cdae517c`, style
`DIYTruss`, created on 2026-11-21. Its selected Road Builder road is
`r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`, width 22.5 m.
The similarly recent owner beginning `b77add6bc` is a different style and is not
evidence for this failure. [Input hashes](collision-input-identities.json) identify
the actual saved Prefabs and installed `136135_2` source.

The installed complete static source `VancouverTrussBridgeComplete` already has
`PillarObject` with `PillarType.None`, `UnderwaterObject`, and terraform overrides.
Its two portals and continuous span are render meshes inside one static object.
The generated portal correctly retained structural identity but used the entire
portal render mesh as one native collision object. Its saved LOD0 mesh CID is
`b3cd83b13cd70cd6dece485454f61d71` and bounds are approximately
X [-16.6098633, 16.6098633], Y [-41.0137329, 13.2460938],
Z [-5.340149, 5.3298645] m. This box contains the empty road opening.

## Native collision cause

The inspected local `Game.dll` SHA-256 is
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
[Native excerpts](native-collision-evidence.txt) preserve source-file hashes and
line locators for these consumers:

- `Game.Prefabs.ObjectInitializeSystem.InitializePrefab` unions the object's
  transformed render bounds and stores the union in `ObjectGeometryData.m_Bounds`.
- `ObjectInitializeSystem.OnUpdate` assigns `BaseCollision` to non-horizontal
  pillars, including `PillarType.None`. None suppresses anchoring, not collision.
- `Game.Objects.ObjectUtils.GetBounds` returns the actual asymmetric bounds for
  a noncircular, nonstacked object.
- `Game.Net.ValidationHelpers.ObjectIterator.CheckOverlap3D` tests one oriented
  `Box3` using those bounds when no standing-leg representation is present.
  Its caller retains ordinary collision masks and `OverlapExisting` errors.

Consequently, moving the visible portal axis to the actual endpoint exposed a
collision-envelope defect. Restoring the displaced authoring pivot would conceal
that defect while violating the requested endpoint placement.

## Measured representation change

The generator now gives four actual structural regions separate native objects:
left and right column bodies, the lower foundation, and the upper portal assembly.
All retain `PillarObject.None`, water permission, terraform settings, original
materials, and the same upright endpoint transforms. No collision flag is disabled.
No standing-leg approximation, invisible collision mesh, clipping, new triangle,
geometry shift, or extra network node is introduced.

The upper assembly includes the inward-projecting collars. Putting those collars
in a whole-height column box would incorrectly narrow the roadway opening by
approximately 0.09 m on either side. The source column bodies instead reach exactly
X ±8.9501953125 m, matching the original 17.900390625 m road span. Their ordinary
width translation preserves that interface. The upper assembly starts at source
Y 47.42578125, or generated Y 6.42578125 m; the foundation ends at generated
Y -18.81396484375 m. Their distinct collision boxes preserve the open roadway.

Offline membership follows existing authored joints and retains whole original
faces. The immutable resources contain compact source-vertex and source-face
indices, original affine coefficients and unchanged construction-frame positions.
Runtime consumes those records through the existing recorded-render path without
geometric classification. Each region retains its original three-level LOD chain
and authored bias. Collision uses the LOD0 object's bounds, independently of the
currently rendered level; the original far-level shape differences remain visible.

| Portal region | LOD0 triangles | LOD1 triangles | LOD2 triangles |
| --- | ---: | ---: | ---: |
| First column body | 522 | 396 | 204 |
| Second column body | 522 | 394 | 200 |
| Foundation | 64 | 38 | 18 |
| Upper portal assembly | 2054 | 1690 | 494 |
| Complete portal | 3162 | 2518 | 916 |

These are one portal's counts. The finite bridge places two portals. Its continuous
steel span and selected-road composition are separate and unchanged.

## Verification and reproducibility

[Partition measurements](collision-source-measurements.json) identify each source
geometry and generated region. [Geometry verification](collision-verification.json)
checks every original face exactly once and bit-exact positions, displacement and
normal/tangent Jacobians against the pre-partition recipe at seven widths, across
all three LODs: 84 region/width cases. The original steel, placement parameters,
terrain resources, colors and source assets remain unchanged.

The checker also reconstructs native LOD0 boxes at six positive road widths and
checks the road opening against a declared road-space fixture, with a positive
collision control inside every solid. These 24 cases are bounds tests, not a claim
that every possible selected-road clearance or collision mask was evaluated.
[Endpoint verification](../DIYTrussApproach/geometry-verification.json) rechecks all portal
parts together over 144 length/slope/heading cases and preserves the previous
source-authored LOD2 axis residual of 0.000030517578125 m. The unchanged Approach
style's 30 geometry cases also pass.

Reproduce with `tools/GeometryMetaprogram/DIYTruss.py` against the installed source
archive and game `Cities2_Data`, emitting into an isolated directory. The retained
original numerical baseline is
`E:/unused/DIYTruss-before-collision-partition-20261121/DIYTruss`.
`tools/GeometryMetaprogram/DIYTrussCollisionCheck.py` accepts repository root,
that baseline directory, and an output JSON path. The original producer and
generator are backed up alongside the baseline. Production has no dependency on
this audit baseline or task environment.

A second isolated producer run reproduced all 113 numerical resources byte for
byte; [resource hashes and sizes](collision-reproducibility.json) retain that check.

Native generation and placement acceptance remain distinct from these checks.
A newly generated bridge must allow the actual external road connection through
the portal while still rejecting a road/shipping route intersecting a real support.
Near/far preview, mixed regional LOD selections, placed appearance and mod-enabled
cold loading require native/human verification. Existing saved bridges are not
rewritten by this generation change; their old aggregate collision boxes remain.
