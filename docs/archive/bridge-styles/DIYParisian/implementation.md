# DIY Parisian source and implementation evidence

## Scope and source

This record concerns installed Paradox Mods **135754, revision 4**, retrieved on
2026-11-21: [DIY Parisian / European Arch Bridge Kit](https://mods.paradoxplaza.com/mods/135754/Windows)
by joergeske. The official SDK metadata and indexed official title were checked.
The author describes two static props, a short and a long span, and explicitly says
“This is not a network!” No dimensions are published. [Source metadata](source.json)
separates those statements from the native mesh measurements below.

The installed archive has 28,567,266 bytes and SHA-256
`4023c3ac8e6350ee7aa1b0d224e07854a6c8320d70d93ae08b66f3e9b985d59f`.
Both props and every reachable mesh/LOD were inspected. The recipe selects the long
span under stable ID `DIYParisian`; the short prop remains measured evidence, not
a second selectable variant or a road-width-based substitution.

## Measured construction frame

Values below are metres decoded from the actual Geometry payload, not nominal
dimensions inferred from names or thumbnails.

| Quantity | Measurement and boundary |
| --- | --- |
| Roadway width | 20.03125, upward sheet X = -10.015625 to +10.015625 |
| Structure width | 24.49853515625, outer feet X = +/-12.249267578125 |
| Long road/repeat reference | 45.9853515625, road sheet Z = +/-22.99267578125 |
| Long complete structure | 45.994140625, Z = -22.99267578125 to +23.00146484375 |
| Short complete structure | 33.125 at LOD0/1; LOD2 spans -16.578125 to +16.576171875 |
| Road datum | Source Y = 20; generated structural Y = source Y - 20 + selected LowerHeight |
| Wall bearing planes | Source Z = +/-20.8232421875 |
| Complete rigid end interface | Source Z = +/-20.759765625 |
| Continuous piece reference length | 41.51953125 between rigid interfaces |
| Road endpoint allowance | 2.23291015625 from interface to each road endpoint |

The positive ornament extends 0.0087890625 beyond its roadway end; this extension
is retained and does not determine the preferred course length. The rigid interface
includes both complete medallions. The negative end projects 0.0634765625 inward
of the wall bearing plane, versus 0.04443359375 at the positive end. All lower LODs inherit that full-detail role boundary.

The source root has +90-degree Y rotation. The construction-frame orientation
undoes that root orientation: raw mesh X is transverse, Y is up and Z is longitudinal.
The root's render offset is zero. No scale is inferred from the source root name.

## Immutable geometry and native assembly

The [producer](../../../../tools/GeometryMetaprogram/DIYParisian.py) partitions
the continuous vault from two rigid endpoint halves offline. Barycentric tables
carry original triangle identity and attributes through the necessary cuts. All original faces, including the two upward slab triangles per LOD, are retained. There is no bridge-authored
sidewalk or railing; side masonry and ornaments remain structural. Selected-road
sidewalks and railings use the common elevated composition, including asymmetric
or absent sidewalks.

Every source vertex lies on the two side domains, with absolute X at least 10.
The longitudinal masonry translates outward by the half-width delta. Transverse
vault and wall sheets join those boundaries and widen through their recorded
triangle affine map. There are no inferred runtime part boundaries or geometry gates.
The shared packed-coordinate executor applies the recorded maps and corresponding
normal/tangent differentials. Original finite UV charts remain unchanged: translated
side detail preserves density, while widened transverse sheets and length-normalized
vaults change physical density with their geometry. No structural texture is baked.

## Edge-owned half-pier repair candidate (2026-11-23)

The follow-up missing-face report exposed a role error in the full-node recipe below:
it placed both source half-piers at every terminal as well as at shared nodes. The
additional outward half exposes its arch interface, which was authored to join a
span, rather than presenting the original outer end wall. The latest persisted
sample `b9a1c22ea-eeff-4a5b-a71c-3a28ab624356` was decoded: all nine Geometry position
arrays equal the current immutable tables evaluated at road width 22.5 m exactly.
Its triangle counts are 394/749/761 at LOD0 and LOD1, and 184/342/346 at LOD2.
This rules out repeating the earlier top-face-restoration change as the new repair.

The new candidate assigns the negative and positive source halves to the continuous
piece's two native endpoint objects, with phase 1/0, Y180 orientation and upright
curve rotation `(0,1)`. Each edge contributes its own two halves. Adjacent edges
therefore contribute the two different halves of a shared pier; an isolated
terminal receives only its authored half. The original all-LOD geometry, attributes,
materials and measured seam origins remain unchanged. One span now instantiates
1,904/1,904/872 structural triangles, excluding the selected road, rather than
adding a complete second half at each end.

The meshless `ParisianNode` retains `NetObject(FixedNodeSize)` and the measured
2.23291015625 reservation, but no structural collision component. Each actual
half-pier retains `PillarObject(None)` and dryland-compatible underwater placement.
Native `GeometrySystem.GetFixedNodeOffset` consumes the node object's placement
offset without requiring a render mesh. This differs from the earlier unreserved
piece-object recipe: it retains the native fixed-node inset and the measured
structural HeightRange, source faces and selected-road bearing.

[Endpoint replay](../../../../tools/GeometryMetaprogram/DIYParisianEndpointCheck.py)
uses the previously captured actual native edge matrices for 144 endpoint/LOD
cases, with two widths, two course lengths and three slopes. The maximum contact
residual is 0.0000021779318846171236 m. The
[result](../../../../artifacts/preview-faces-20261123/parisian/endpoint-contact.json)
also checks that each half extends towards its corresponding raw node rather
than adding the next span's half. This is a bounded straight-course matrix replay,
not execution of secondary-object creation, collision acceptance, preview rendering
or cold loading. New game creation and near/far inspection at both terminals,
adjacent spans and ordinary-road connections remain required. Existing saved
owners are not rewritten or deleted by this generator change.

## Superseded full-node repair candidate

The 2026-11-23 repair retains all source faces in the measured three-part partition and all three LODs.
One native Node-owned StaticObject contains both rigid end meshes. Their local Z
positions are +2.23291015625 for the negative-source half and -2.23291015625 for
the positive-source half. This restores the original repeat boundary as the shared
pier axis: the complete medallion and pier face inwards instead of placing each
half on the neighboring span's side. Original source assets and mesh coordinates
remain unchanged. No backing wall or other replacement faces are introduced. A complete
node contains 1,510/1,510/688 triangles at LOD0/1/2. A single span with two
complete terminal nodes contains 3,414/3,414/1,560 structural triangles; two spans
with three distinct nodes contain 5,318/5,318/2,432. These totals exclude the
selected road and count instantiated node meshes. Unlike the static source's
half-pier at each road endpoint, the native Node recipe presents a complete
shared-pier assembly at its terminal nodes as well.

The support keeps PillarObject(None) and UnderwaterObject(AllowDryland=true).
Its NetObject requests FixedNodeSize only, with the measured
NodeOffset 2.23291015625 and Attached=false. This reuses the native gate/node
reservation mechanism recorded in the [Burrard investigation](../DIYTruss/endpoint-collision.md).
Game.Net.GeometrySystem.CalculateFixedOffsets (lines 560-597) reads the real
node object's placement offset through GetFixedNodeOffset (699-715); it is
not the conditional NetPiece.NodeOffset mechanism rejected below. The source
clear-vault denominator remains 41.51953125. The ordinary source piece's
NodeOffset becomes zero, and its RequireNone(Node) selection retains its width
in native default composition without drawing the arch inside the node.

Both the overhead structural piece and the node support use the selected elevated
composition's LowerHeight. The sampled road's underside is -2 m, whereas its
running surface is -0.2 m. The source slab top at Y=20 carries the selected road
from below; adding the running-surface value again would be a second displacement.
The original transverse end closures are retained at every LOD. Only selected-road
pillar objects are replaced; unrelated elevated road attachments remain present.

The [candidate graph](../../../../artifacts/paris-artdeco-final-20261122/parisian/fixed-node-candidate.json),
[current offline checks](../../../../artifacts/paris-artdeco-final-20261122/parisian/verification.json)
and [indexed all-LOD comparison](../../../../artifacts/paris-artdeco-final-20261122/parisian/node-all-lods.png)
record this increment. Source reconstruction differs by at most 0.0000019073486328125 m;
fixed-reservation construction-frame interfaces agree at six widths and three raw
course lengths. These checks do not establish actual native node orientation,
handedness, composition selection, collision or game appearance. The [actual native matrix replay](../../../../artifacts/paris-artdeco-final-20261122/parisian/native-fixed-contact.json)
covers 144 all-LOD endpoint cases at two widths, two lengths and three slopes,
with maximum contact residual 0.000010387145967051243 m under the retained
seven-significant-digit export precision. Its nodes have controlled identity
rotation, so final generated-node orientation and both collision directions remain
separate checks. Native jobs completed, but Unity Editor teardown subsequently
failed; this is not a clean process-exit or game-acceptance result. The earlier
PreserveShape fixture used the old graph and does not validate this different
NetObject representation.

The [controlled collision replay](../../../../artifacts/paris-artdeco-final-20261122/shared/parisian-hidden-state.txt)
uses the measured indexed node bounds and the captured road composition height
range [-2, 5]. Across three LODs, three node stations and two slopes (24 adjacent
edge checks), retaining the old support as visible yields OverlapExisting at the
shared boundary. Assigning the Hidden state derived from the native replacement
lifecycle yields zero errors; the new node object's reverse validation also yields
zero errors. This is actual native iterator execution with an explicitly assigned
Hidden state, not execution of the full replacement lifecycle. Attempts to execute
the isolated native hidden-propagation job failed, so these reports do not establish
that job or a game-world placement result. Collision flags and indexed bounds
remain unchanged. Ordinary Node placement also follows native AbruptEnd suppression;
special abrupt-end and mixed-style connections remain outside this acceptance.
The [captured node orientation check](../../../../artifacts/paris-artdeco-final-20261122/parisian/captured-node-orientation.json)
confirms that the three nodes in the reported failing straight run share the raw
course direction, including antipodal quaternion representations. The native Node
attachment consumer uses that rotation directly. This corroborates the repaired
assembly's 180-degree local rotation for that run, but does not substitute for
fresh opposite-direction/Inverted gameplay coverage of the asymmetric source ends.

The final captured-heading fixture verifies the normal edge against the actual
ObjectUtils.LocalToWorld support pose: the all-LOD nearest boundary-vertex residual
is at most 0.000018935585709392026 m. A diagnostic that rotates only the edge matrix,
without the matching cached mesh encoding, swaps the asymmetric ends and fails;
it is not a valid completed native cache representation. The arch now explicitly
declares both axes in AsymmetricPieceMesh. NetCompositionMeshRefSystem.Equals
(388-390) therefore permits rotated reuse only when both section Invert and
FlipMesh differ appropriately. The [cache-condition check](../../../../artifacts/paris-artdeco-final-20261122/parisian/asymmetric-cache-validation.json)
verifies all four flag combinations and eight actual captured-heading matrix
pairs: the correctly compensated normal/rotated positions differ by at most
7.11e-15 m. No mesh, material, collider, or numerical resource was changed for
this metadata correction. This consumer check does not replace full game rendering
or cold-load acceptance.

## Rounded-terminal and face-retention repair (2026-11-23)

The failing persisted owner was `b72fa1ca6-274f-40aa-933f-34692d3880c8`.
Its nine Geometry payloads contained all recorded fragments but omitted the two
upward source slab faces in each LOD. Since the slab is now placed below the road
at its bearing datum, that deletion is unnecessary. The producer now retains every
source face, with unchanged barycentric attribute/material provenance. The all-face
partition area residual is below 6.2e-14 square metres. This closes the authored top
sheet rather than inventing a replacement face or moving the whole structure.

The same owner requested `StraightNodeEnd`. Native `CalculateNodeGeometryJob`
selects `CalculateStraightSegment` for this flag instead of the ordinary rounded
terminal curves. It is removed; `FixedNodeSize` and the measured rigid-node offset
remain. The independent [native fixture](../../../../artifacts/parisian-endcaps-20261123/parisian/fixed-only.txt)
executes both terminal ends and internal two-edge nodes at two widths, two lengths
and three slopes. The [all-LOD contact replay](../../../../artifacts/parisian-endcaps-20261123/parisian/native-fixed-contact.json)
still passes 144 cases with maximum residual 0.000010387145967051243 m.
It proves controlled native curves, not rendered selected-road terminal meshes or
mixed-road/bridge connection acceptance. Native jobs complete before a Unity
Editor teardown crash; process completion is not a successful acceptance check.

The arch's previous zero HeightRange excluded its actual vault from the native
composition bounds. Its minimum is now measured across all three indexed LODs:
-7.891249179840088, with maximum zero. `NetCompositionHelpers` merges this range
with the section offset, and `GeometrySystem` applies it to edge bounds. The
selected sample's -2 bearing datum is also supported by the actual saved elevated
bottom piece's Geometry bounds Y[-2.000025,-2.000015], rather than solely by the
composition height metadata. No vertical adjustment, material change or collision
suppression accompanies this repair. The ordinary node object's own bounds remain
unchanged by restoring the top faces.

The [terminal/bounds/payload audit](../../../../artifacts/parisian-endcaps-20261123/parisian/terminal-bounds-saved-owner.json)
checks 24 actual rounded terminal cases, four finished native edge bounds and all
nine pre-repair saved Geometry payloads. The [new collision replay](../../../../artifacts/parisian-endcaps-20261123/parisian/collision-summary.json)
uses the new height range: all 24 adjacent new-object reverse checks and the
explicitly Hidden old-object checks have zero errors. Two unrelated solid controls
still report a collision in both directions. The visible-old-object control still
reports overlap; Hidden assignment is a bounded model of the documented lifecycle,
not execution or acceptance of the whole replacement pipeline.

[Face accounting and identity](../../../../artifacts/parisian-endcaps-20261123/parisian/geometry.json)
and [six-width verification](../../../../artifacts/parisian-endcaps-20261123/parisian/verification.json)
cover every source LOD. Fresh game preview, culling, terminal mesh coverage,
ordinary-road connections, both directions and cold-load acceptance remain to be
verified; the screenshot itself is not proof of which rendering mechanism caused
every visible gap.

## Superseded endpoint representation and bounded evidence

The following endpoint recipe and numerical results describe the previous failing
implementation, retained as diagnostic history. They are not the current graph or
acceptance of the fixed-node repair candidate above.

The generator uses the existing `BridgeGeneratorBase` and recorded-render factory.
It creates one native overhead edge piece plus two `NetPieceObjects`, each with
zero spacing, position and offset, probability 100, fixed phase 1/0, no EvenSpacing,
no FlipWhenInverted and 180-degree Y rotation. Native network X/Z reversal and the
forward tangent at both object endpoints produce matching frames. Both objects
consume actual composed curve endpoints, not raw root `EdgeEnds` stations. Their
full rigid dimensions remain constant as the continuous edge changes length.

`m_UseCurveRotation=(0,1)` preserves upright piers while following the endpoint's
plan direction. The inspected NetCompositionMeshLit vertex program adds source Y
vertically, rather than rotating positions through its separate normal/tangent
frame. The initial slope-following setting was corrected on that evidence; it would
otherwise tilt the rigid endpoints away from the vertical-height vault interface.
See the [native deformation record](../../audits/movable-network-geometry-development-record.md#native-composition-vertex-deformation-and-context-surface-compilation).
Sloped native placement remains an explicit acceptance item.

The native longitudinal reference is the ordinary edge-composition family in the
[installed length audit](../../audits/native-bridge-length-handling-audit.md), including
`Tied Arch Bridge - 4 lanes`, its 128-metre overhead reference piece and end/node
support roles. This recipe records its own measured denominator and endpoint rules;
it does not borrow that source's dimensions or add a fixed sequence. Native
`Game.Prefabs.NetCompositionSystem.AddCompositionObjects` (extract lines 440–471)
and `Game.Objects.SecondaryObjectSystem.CreateSecondaryEdgeObjects` (2516–2668)
establish composed-position/offset mapping and spacing-zero endpoint placement.
The installed Game.dll SHA-256 is
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`, matching that audit.

NodeOffset records the measured endpoint allowance; it is not asserted to reserve
a constant distance under every slope, width or intersection. Shared-node support
placement and clearances require actual native course verification. Each end has
`PillarObject(None)` and `UnderwaterObject(AllowDryland=true)`. Native PillarObject
unconditionally supplies the structural Pillar archetype; None avoids imposing
source placeholder alignment. The generated aggregate uses native Bridge naming.
The static source has no fees or unlock graph; the selected network retains its
native fees and effective unlock requirements through the common creation pipeline.

Native inspection subsequently established that a single-edge terminal takes zero
corner offset in `GeometrySystem.CalculateCornerOffset` (extract lines 816–1139).
Consequently the preferred raw course length does **not** guarantee the original
complete assembly dimensions. For a straight horizontal composed curve of length C, the rigid-road-end
envelope is C + 4.4658203125; complete ornament bounds add another 0.0087890625.
Detached source identity occurs at C = 41.51953125. Under the isolated zero-cut
terminal premise, a raw course of 45.9853515625 instead gives that same composed
length, a vault length factor of 1.107559507009126, and full structure extent
50.4599609375. These values are derived endpoint algebra, not a run of the native
composition job. Internal two-edge nodes, terminal road-node surface coverage,
slopes and intersections still require actual composed-curve fixtures. No guessed
terminal correction, unconditional reservation or exact-length lock is introduced.

## LOD and resource coverage

[Source inventory](source-geometry.json), [per-face output](geometry.json) and
[complete kit dependency graph](closure.json) retain exact identities and hashes.

| LOD | Source long triangles | Removed road | Continuous vault | Negative end | Positive end | Total retained after cuts |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 1652 | 0 | 394 | 749 | 761 | 1904 |
| 1 | 1652 | 0 | 394 | 749 | 761 | 1904 |
| 2 | 696 | 0 | 184 | 342 | 346 | 872 |

These totals mean one structural span and its two endpoint halves, excluding the
selected road. The first two original Geometry payloads are byte-identical but
both authored LOD slots are retained. Required support-interface cuts explain the
increase over source triangle counts; no member was removed to reduce complexity.
For comparison, the [native inventory](../../audits/native-bridge-lod-inventory.md)
records 4,960 triangles for the single Pedestrian Arc Bridge Piece and 660 for
the 6-Lane Extradosed Bridge Piece. Those different structures are context, not
whole-bridge equivalents or performance measurements.

Authored ordinary/shadow bias is zero and is preserved. Native forward selection
owns the converted network and object groups. No bias compensation is applied.
Actual combined road/structure thresholds and near/far transitions remain untested;
use the verified formulas and provenance in the [LOD specification](../../../specs/lod-spec.md).

All six kit Surfaces use native version 1, template 0 and VT; none has explicit
float/int/vector/color overrides. The long root's authored palette contains three
RGBA-white entries. The shared white-palette Default-to-network conversion is used
only for the continuous piece. End objects retain original Surfaces. All original
compressed signals/mips and required dependencies use existing native conversion
and independent owner persistence; no new shader family or runtime pixel bake is added.
UV0 stays strictly inside the source atlas (approximately U 0.02904–0.987,
V 0.02792–0.973), so the separate GO V=1 correction is inapplicable.

The complete two-prop kit graph has 35 local resources and 50 recorded edges,
including implicit MidMips membership. Its only external references are two uses
of built-in UI group `7284210a233d52947afe9dd82d4402bd`; this category is not consumed
by the generated recipe. The inventory is a source graph, not a generated-owner
closure or proof of cold loading. Original assets remain unchanged.

## Historical verification and limits

The [reproducible checker](../../../../tools/GeometryMetaprogram/DIYParisianCheck.py)
and [results](verification.json) establish source-width reconstruction error at most
0.0000019073486328125 m, per-face partition area residual below 8e-14 square metres,
and zero split-interface mismatch at widths 0, -8, 10, 20.03125, 32 and 64 m.
Straight composed-endpoint algebra covers lengths 16, 41.51953125 and 80 m.
Vertical-height shader-rule fixtures additionally cover slopes -0.2, 0 and 0.2
at three plan headings. Upright endpoint seam residual is zero at all three LODs;
the rejected tilted-endpoint negative control differs by up to 1.555169793925324 m.
These are offline measurements, not evaluated native city curves or visual acceptance.
In particular, "source-width reconstruction" concerns detached measured recipe
coordinates before native longitudinal normalization; it does not assert original
whole-bridge dimensions at the preferred raw-course length.

The shared controlled native job produced [48 coordinate cases](native-edge-fixture.txt)
with [scope and result metadata](native-edge-verification.json): width 20.03125 m,
raw-course lengths 29.5, 41.51953125, 45.9853515625 and 80 m, slopes -0.2/0/0.2,
and NodeOffset 0/2.23291015625, on both edges of a three-node collinear fixture.
At the output precision, every start/end longitudinal cut is zero. In this fixture,
NodeOffset therefore does **not** reserve the two rigid-end allowances. The raw
preferred course 45.9853515625 m is not evidence of a 41.51953125 m composed vault.

This executes the actual `CalculateEdgeGeometryJob.Execute`, but uses empty lane,
crosswalk and piece buffers without an initialized donor registry. Later length,
bounds and secondary-object placement phases were not executed: the reported
length fields and node geometry remain zero. Consequently these results neither
place the generated support objects nor validate the complete generated graph.
After writing all cases, Unity batch teardown raised `NullReferenceException` in
`TypeManager.DisposeNative/Shutdown` and exited with code 1. The retained coordinates
are bounded native evidence, not a successful end-to-end test or game acceptance.

Reproduce from the repository root, substituting installed source/game paths and
an isolated output directory:

```powershell
python tools/GeometryMetaprogram/DIYParisian.py <archive.cok> <Cities2_Data> <numbers-output> <evidence-output>
python tools/GeometryMetaprogram/DIYParisianCheck.py <archive.cok> <Cities2_Data> <evidence-output>
python tools/GeometryMetaprogram/DIYParisianSourceClosure.py <archive.cok> <evidence-output>
```

The checker reads the repository's current numerical resources. Regenerated data
must undergo the normal shared hardcoded-data conversion/check before delivery.
The initial geometric tables occupy 804,420 bytes across 82 files; shared packed
scalar data is additional. A complete generated-owner footprint and official SDK
package size are unavailable because no actual game-created owner or release package
was produced in this bridge-specific task.

Build and integration are coordinated by the shared agent. No game was launched. The shared agent ran an isolated Unity native-job fixture
with the limitations above. Human checks remain: actual preview and native placement,
both ends/repeated spans, slope/intersection/node offsets, support collision versus
open shipping clearance, selected-road lane connectivity, zero/one/asymmetric
sidewalk cases, near/far materials and LODs, prices/unlocks, saved dependency closure,
independent owner loading and cold start. The short prop is not selectable.
