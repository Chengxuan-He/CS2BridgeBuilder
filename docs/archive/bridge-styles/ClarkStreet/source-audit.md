# Clark Street installed source audit

## Scope

This record covers installed mod `155250`, revision `2`, inspected on 2026-11-21.
The source is `ChicagoDrawBridgeRoad.cok` under the local Paradox Mods cache. Its
SHA-256 is `1466e2fbf9716e46d17a376d833a75e43d0e8cddab5329255ca5bb01ae83749b`.
It is a native RoadPrefab with an animated StaticObjectPrefab mechanism, rather
than a non-network decorative bridge. These measurements do not constitute
acceptance of an in-game test. The concrete generator is now registered and its
source-specific implementation and offline evidence are recorded below.

## Reconstructed native graph

`tools/GeometryMetaprogram/ClarkStreet.py` extracts all five authored Prefabs and
emits the private render graph and mechanism components. Runtime input identity
uses the exact native Geometry and Surface CIDs below. No original source Prefab
is needed by that reconstruction, and no unrelated DLC prerequisite is invented.

| Level | Geometry CID | Surface CID | Vertices | Triangles |
| --- | --- | --- | ---: | ---: |
| Main | `8201a6c3cdf3907f48969e922c9cf8cc` | `d5aa8e216938fd6cecdaf550bc4e851b` | 105122 | 37884 |
| LOD1 | `2bd28fb71789e941936ea5bdf15a8d5b` | `7c74f73e77749204f03b2e2e173aa843` | 105124 | 37884 |
| LOD2 | `9186dc564c7fdc0c4946ad61074029b9` | `e6fec7888fe4b238720d937662946820` | 10741 | 3631 |

The closure inspection found 19 package-owned nodes and 68 dependency edges.
Thirty original texture identities stored as virtual-texture provenance were
distinguished from payload dependencies. Eighteen native Unity GUIDs were
resolved through the installed-native GUID map. Raw closure evidence is in
`evidence/closure.json` and `evidence/native-guid-resolutions.json`.

## Native motion and road frame

All three LODs retain a single uint32 bone-index vertex channel, without a weight
channel. The three native bone-array entries are the fixed root, negative-Z leaf
(connection 100), and positive-Z leaf (connection 101). Their source bind poses,
root scale, speeds, accelerations and hierarchy are reconstructed unchanged.
The leaf pivots are at $Z=-32$ and +32 metres in mesh space. Counterweight and
truss geometry continues beyond those pivots, so it must not be classified as
road simply because it belongs to a moving bone.

The object mesh is translated +6.62 metres vertically relative to its object.
The selected-road sampler returns an anchored object frame. Geometry conversion
therefore needs an explicit object-to-mesh frame conversion; attachment placement
continues to use the object frame.

`ClarkStreetMotion.py` measures the following ordered physical seams from the
highest-detail native road charts. Every generated road LOD must use the same
logical motion, rather than the simplified far shell's displaced top vertices.

| Role | Negative fixed end | Negative leaf start | Negative leaf end | Positive leaf start | Positive leaf end | Positive fixed start |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Carriageway | -32.0751953125 | -32 | -0.009999990463256836 | 0.00999903678894043 | 32 | 32.0751953125 |
| Sidewalk | -32 | -32 | -0.009999752044677734 | 0.009998798370361328 | 32 | 32 |

## Network source details

The native bridge has segment length 120 metres, water elevation 10 metres,
fixed-node offset 44.4 metres, and moving time 18 seconds. Its native lateral
network arrangement has nominal width 19 metres. `ClarkStreetNetwork.py`
reconstructs bridge fields, edge/node states, native placements and the measured
section branches. `ClarkStreetRoadSampling.cs` evaluates the selected road using
this private native mechanism.

The source has an explicit branch asymmetry: the positive outer ordinary drive
section has `HalfLength=false` for `FixedNodeSize` without `Node`; the other eight
lateral roles have `HalfLength=true`. `Branches(bool positiveOuterDrive)` retains
that distinction. Selected-road role lowering still needs to bind the exception
correctly; silently treating every role as identical would change the source.

## Geometry and material identification

`ClarkStreetDeckIdentification.py` records exact binary16 UV-chart membership,
independently for each native LOD. It does not use a runtime height threshold.

| Native chart | Main faces | LOD1 faces | LOD2 faces |
| --- | ---: | ---: | ---: |
| Moving grating | 128 | 128 | 64 |
| Fixed asphalt | 44 | 44 | 8 |
| Moving sidewalk | 204 | 204 | 73 |
| Moving curb | 116 | 116 | 0 |

The near grating includes 64 upward faces and 64 lower faces. Native far
simplification merges curb geometry into neighbouring surfaces. Fixed control-room
platforms use separate atlas regions and remain outside this chart inventory.

The grating atlas includes baked prototype lane markings. A prepared plain road
unit must account for those marks; applying the whole marked chart indiscriminately
to a different selected-road lane arrangement would be incorrect. Fixed asphalt
and concrete paving are also present, so a blanket declaration that the prototype
has no corresponding road materials would be unsupported.

`tools/PreparedMaterials/ClarkStreet/ExtractNativeChannels.py` recovered all four
native BC7 road channels and the emissive channel with all 13 authored mip levels
for Main/LOD1, and all 10 authored mip levels for the 512-square LOD2 source.
Each recovered first mid mip
matched the independently stored trilinear-tile copy byte-for-byte. Extraction
does not filter, recompress, convert pixels or regenerate mipmaps. Full atlases
remain isolated authoring inputs in `work/six-bridges/clark/material-inputs` and
are not packaged prepared units. Main and LOD1 channels are byte-identical. Far
Mask, Control and Emissive match the near chain starting at mip 3, but far Base
Color and Normal differ at every level. A near prepared appearance therefore
cannot silently replace the independently authored far appearance.

`ClarkStreetRigidOwners.py` records 24423 of the main mesh's 37884 faces in
identified complete control towers, curved fixed railings, upper/lower trusses,
counterweights, outer railings, tower mullions, railing posts, bearing housings,
vertical/diagonal truss members and 28 longitudinal stringers. Rigid translation
preserves each owner's shape at tested half-width deltas -7.5, 0 and +7.5 metres.
The initial implementation redistributed stringer centres across the measured
carriageway while retaining their sections; the 2026-11-28 repair below supersedes
that spacing rule. The complete structure recipe also covers the
foundation/platform composites, transverse moving girders and independently
verified far-LOD owner correspondence. Original slab undersides, structural
sidewalls and end closures remain; only identified upper road surfaces are
replaced. The final upper-paving subdivisions have equal native bone indices on
both edge endpoints (2/2/55 new vertices). No mixed-bone interpolation override
is needed. Non-rigid transverse spans use exact source-attribute copies and
measured per-face direction Jacobians (2175/2175/165 copies).

## Implemented generator and native network

`ClarkStreetBridgeGenerator` samples the selected road, converts its actual
object/mesh frames, binds native three-bone motion, composes source-specific
appearance, replaces upper road geometry, retains the native structure and
assembles the selected-road network and attachments. The native positive outer
ordinary driving occurrence has a distinct `HalfLength=false` approach branch;
its selected-road counterpart is identified through evaluated native lane
components and root occurrence provenance, including combined sample prefixes.

Native `Sidewalk 3.5` (120938) references piece 120827 and `NetPieceObjects`
72460. Its LevelCrossing rule references `BasculeBridgeBarrier01 Placeholder`
(78517). The ordinary `Pillar Placeholder` (121429) retains its actual native
placeholder and pillar components, rather than borrowing another bridge's
support. See `evidence/native-network-closure.json`. Catalogue road width is
19 metres from four 3-metre car sections and two 3.5-metre sidewalks. Above-deck
structure width is 27.83984375 metres, measured at the control-tower roofs;
the wider underground foundations do not define catalogue structure width.

## Original prepared road materials (grating and fixed asphalt superseded)

Six source-owned units retain all five PBR/emissive channels. Main and LOD1
share their byte-identical source channels; LOD2 has separate authored inputs.
Grating and moving concrete sidewalk repeat only along the measured native
longitudinal period. Fixed asphalt remains finite in both axes. Curb and fixed
control-platform paving use their actual finite native atlas maps.

| Unit | Main/LOD1 pixels | Far pixels | Repeat |
| --- | ---: | ---: | --- |
| Grating | $5192\times 1648$ | $656\times 208$ | V |
| Moving sidewalk | $824\times 648$ | $104\times 84$ | V |
| Fixed asphalt | $2016\times 3936$ | $256\times 496$ | None |

Paint composition uses measured original integer-mip stripe masks and same-chart
donor columns, preserving V and leaving Control unchanged. A detected finite
guard defect was corrected: half-open masks now include the exact source Vmax
sample and one adjacent source texel of filtering support. All affected units
were regenerated, all 30 final texture pyramids decoded completely, and their
bounded previews inspected. Superseded packaged units and payloads were moved
to `E:/unused/ClarkStreet-material-before-guardfix-20261121`; the uncalled early
stringer runtime stage was moved to `E:/unused/ClarkStreet-unused-stringer-stage-20261121`.

`evidence/material-manifest.json`, `material-report.json`,
`material-verification.json`, the four paint recipes and `unit-previews.png`
preserve the final identities, complete channel/mip closure, dimensions and
actual preview. Historical authoring paths in those evidence records are
provenance; reproduction takes explicit caller-owned paths as described next.

## Portable offline reproduction

Run the following producer sequence from the repository root with a Python
environment containing NumPy, SciPy and Pillow. Supply the installed source COK,
its game's `PipelinePlugin.dll`, and a new caller-owned authoring directory.
The source COK hash above must match; no full source atlas is packaged.

1. `tools/GeometryMetaprogram/ClarkStreetDecode.py ARCHIVE PLUGIN DECODED` decodes
   native positions, UVs, indices and uint32 skin and reproduces exact-position
   connected-component ordinals without coordinate rounding.
2. Run `ClarkStreetStructure.py DECODED OUTPUT` and
   `ClarkStreetAppearance.py DECODED OUTPUT` from the same tool directory.
   Run `ClarkStreetVerify.py DECODED STRUCTURE_BIN REPORT` to verify identity,
   retained coverage, skin boundaries, source copies and width mappings.
3. Run `tools/PreparedMaterials/ClarkStreet/ExtractNativeChannels.py ARCHIVE
   GAME_DATA INPUTS/LOD0 --lod 0`, then repeat with LOD1 and LOD2. Run
   `BuildUnits.py INPUTS OUTPUT` in that directory to regenerate local manifest
   paths and paint evidence; do not execute the archived historical manifest.
4. Invoke `tools/Prepare-RepeatUnits.ps1` with style `ClarkStreet`, an independent
   Unity 2022.3.62f2 project, the regenerated manifest, and explicit isolated
   output/report/log/product-store paths. `VerifyUnits.py` accepts the resulting
   report, material root, native plugin, a texture2ddecoder package directory,
   and a verification output directory.

Runtime numerical consumers use immutable packaged recipes. Structural
materials resolve original native resources; only road-running-surface prepared
textures are shipped. Regenerating old raw source-holder C# must be followed by
the repository's numerical packing process and must not overwrite packed holders
without preserving their values.

## Verification limits

The permanent-creation unlock correction is recorded separately in
[Native unlock creation failure](unlock-creation-failure.md), with the actual
source requirements and native dependency-filtering evidence.

`evidence/geometry-verification.json` records all three LODs, unchanged source
Y/Z, exact source-width identity and positive direction Jacobians at half-width
deltas 0, 3 and 6 metres. This does not assert support for arbitrary narrow roads.
The complete integrated build and portable prepared-resource checks passed.
In-game opening, traffic stopping/resuming, all-LOD rendering and save/reload
acceptance have not been performed. The game and launcher were not started.
Native-file validity and bounded material previews do not prove full native
anisotropic sampling equivalence at every distance.

## Grating and longitudinal stringer repair, 2026-11-28

The reported stretched strip used a finite-width grating chart whose transverse
UV gradient was divided by the widened carriageway scale. Fixed carriageway caps
also retained the separate asphalt unit. That revision incorrectly replaced
both measured carriageway domains (kinds 0 and 2) with the same pure grating repeat,
at fixed physical density and phase. Geometry partitions continue to follow width;
texture gradients do not. Sidewalk, curb, control-platform and other structural
materials retain their separate routes. Independent selected-road paint is unchanged.

`PrepareGrating.py` authors bounded units from aligned source channels, removing
embedded prototype markings rather than stretching or repeating their stripe masks.
The new physical unit measures 1.2425889476757135 by 1.2427184466019416 metres;
these are authored texture-repeat extents, not mesh-hole or structural-member pitch.
Main/middle and far retain their distinct source channels. The runtime uses repeat
addressing on both axes without the old finite sampling guard. Near/middle binding
is `75a3a2e1f254663b3d86672b8131af3bd992f59df350f0a9b7f9bf0378b2c09c`;
far binding is `0f4bc29ca7d5368ddb0b4e830cbbde7d92ffa18a0d4dc31840b0cad4452b74cc`.

Native grating top-face UV fits in all four side/leaf domains have positive U/X
and V/Z gradients. The common new frame preserves those directions, including
normal-map handedness; it does not mirror one leaf. The far source has small
simplification-induced shear, not reversed texture axes. The new periodic phase
is shared across moving and fixed replacement domains, rather than preserving
the former finite chart resets at the centre.

The red longitudinal rods are geometry, not grating texture. Native main and middle
each contain 28 complete rods (336 triangles), running along Z with approximately
one-metre same-side spacing across X. The measured outer station pitch is exactly
1 metre. Their innermost centres retain the native approximately 0.35221-metre
central gap. Transverse girders at approximately four-metre Z stations are separate
members and are unchanged. `ClarkStreetSurfaceLayout.py` records native face/vertex
membership and the repeat templates. Runtime retains the original inner stations,
omits complete rods beyond the selected carriageway, and extends the outer stations
using exact source-attribute copies at the measured pitch. Sections, Y/Z, native
bones, UVs and materials are unchanged. The far mesh has no independently authored
rods and retains its native simplified representation without added near detail.

The source-linked offline harness executed production `ClarkStreetStructure.Create`
for every LOD at half-width deltas -7, -6, -3, -0.25, 0, 0.5, 3, 6 and 20 metres:
27 cases passed exact Y/Z and source-attribute provenance, rigid section, boundary,
station-pitch, original-width coverage and unchanged unrelated-plan comparisons.
Production `ClarkStreetAppearance.Create` passed 24 cases across three LODs, four
widths and origin/translated poses, covering all eight carriageway domains with
common phase, unchanged density and no finite guard. The harness substitutes small
Unity value-type/API stubs; it verifies production construction, not native drawing.
Evidence is retained under `artifacts/clarkstreet-surface-20261128/style`.
Human preview, near/far motion and freshly regenerated save/reload checks remain
pending. Existing saved bridges are not rewritten by this generation change.

## Moving carriageway and independent sidewalk regions, 2026-11-29

This correction supersedes the fixed-asphalt routing and prototype-width partition
assumptions in the 2026-11-28 revision. Real generated owner
`bb7b48502-7c84-455c-878e-21d1dc4f66d0` has a selected carriageway extending to
$X=\pm 11.25$ m, but the former grating partition stopped at +/-8.0500488 m.
The remaining outer moving strips retained the selected-road material. Longitudinal
samples at $X=0.5$ and 7 m were grating throughout both leaves; samples at $X=9$
and 11 m were original road throughout. This was a transverse allocation defect,
not an additional central longitudinal hole. The original-road output contained
236 triangles and the grating output 331; the separate lane-input count was zero.
A material's Lane label alone therefore did not identify independent lane markings.

The same output incorrectly used grating on fixed bone 0, including the measured
asphalt region $Z=32.0751953\ldots 44.3837852$ m and its negative counterpart. Native
source charts across all LODs assign grating only to moving bones 1 and 2, and
asphalt only to fixed bone 0. The final approximately 16.2 mm outside the measured
fixed chart is not expanded speculatively. Native-owner comparison and longitudinal
band evidence are in `artifacts/clarkstreet-regions-20261129/shared`.

`ClarkStreetAppearance` now routes only kind 0 through the periodic grating unit;
kind 2 again uses its native finite asphalt unit. Moving carriageway partition
bounds consume the actual selected-road SurfaceSpan independently on the left
and right. The grating UV gradient remains unchanged. Existing semantic road/walk
classification still separates selected sidewalk and curb appearances; widening
the carriageway candidate domain does not replace those roles with grating.

`ClarkStreetWalkClosures.py` identifies non-upper faces belonging specifically to
the native moving sidewalk and curb charts: 232 faces in Main, 232 in LOD1, and
17 in the simplified far source. `ClarkStreetWalkClosures` replaces those source
faces with exact source-attribute copies allocated to the actual LeftSidewalk or
RightSidewalk span. A missing side emits none of these faces; a present side maps
its walking slab independently and retains the native curb width at its inner
edge. It does not remove unrelated structural platforms, railings, or trusses.
The source's Y/Z, triangle winding, UVs and bone provenance remain intact. The
far chart retains its authored simplification rather than acquiring near-detail
curb geometry. The generator passes the same evaluated layout to appearance and
structure generation.

Reproduce the closure recipe with:
`python tools/GeometryMetaprogram/ClarkStreetWalkClosures.py DECODED OUTPUT`.
The committed producer reproduced the packaged recipe byte-for-byte, SHA-256
`fa1ee6d8f7e31da7dcd1e5959d7d2c7aa5f7ae232779bc2a545c5822fe2954ba`.

The source-linked C# harness in
`artifacts/clarkstreet-regions-20261128/style/check` passed 45 cases: all three
LODs, half-width deltas 0/1.75/6 m, and no sidewalk, left-only, right-only,
unequal bilateral, and native bilateral layouts. It traverses the actual constructed
appearance partition at lateral edges and intermediate stations on both moving
leaves, verifies fixed $Z=\pm 40$ m remains asphalt, checks closure membership and
independent mapping, exact source-copy provenance and unchanged Y/Z, and retains
unrelated fragments. Results are in that artifact directory's `production-plan.json`.
These tests execute production construction with Unity value/API stubs. They are
not native rendering or fresh save/reload acceptance. Existing player owners were
read only and were not rewritten during investigation.

## Complete lower deck and fixed sidewalk correction, 2026-11-29

The subsequent player report exposed three omissions in the preceding revision.
Its tests covered the selected moving-sidewalk membership and appearance partitions,
but did not establish complete fixed-end face removal or matching lower-deck and
stringer coverage. Those earlier passes are not acceptance of this later report.

Native decoding of owner `bbeb5321a-7954-4d69-aa58-83e78c89447e` established that
the upper grating covered $X=\pm 11.249999$ m while the retained near/middle lower
grating still ended at +/-8.0500488 m. The lower plane is at
$Y=-0.030440807342529297$ m. The source and output material templates retained the
same culling configuration; the missing outer underside was missing geometry,
not a newly introduced material-culling override. The retained longitudinal rods
also still used prototype carriageway half-width plus delta rather than the actual
selected carriageway span. Fixed paving in the composite abutment had never been
included in the moving-sidewalk-only replacement recipe.

`ClarkStreetDeckCompletion.py` now records four separate authored roles: lower
grating, the retained fixed-asphalt body, inner fixed sidewalk slab, and retained
outer lookout-platform fragments. Fixed paving crossing its measured inner/outer
boundary is split offline; unrelated platforms and railings are not discarded.
The generated closure uses each selected sidewalk independently. Absent inner
walkways emit no corresponding slab fragments, while the outer platform remains.
The fixed-asphalt body retains its source material and follows the independently
measured carriageway limits. This is not a bridge-wide conversion to grating.

`ClarkStreetStringers` and the lower deck consume the same actual carriageway
span. Each side without a sidewalk reaches the selected surface boundary; a side
with a sidewalk retains the native 0.199951171875 m curb section on the road-facing
side of that sidewalk. Native inner rod stations remain unchanged; repeated outer
stations retain the measured one-metre pitch and complete rigid sections.

The near/middle 64 lower-grating triangles are reconstructed with their source
bones and downward winding, mapped to the actual span, and bound through the existing
PreparedDomains path to the same pure grating repeat as the upper surface. Their
UVs use final physical X/Z, with an explicit tangent projection. Selected-road paint
is not part of this membership. Material resolution occurs before the detached
structural planning stage, and failures retain their diagnostic cause.

The far source lacks a separate lower grating. Its own 64-triangle simplified
upper-grating topology now supplies the corresponding downward representation,
using the same logical lower plane and near-authored edge/hinge positions. Offline
same-bone correspondence covers 186 far vertices; maximum source-to-logical distance
is 0.196868896484375 m. This adds 64 lower triangles without adding near-level rods
or lowering the selected road. The far texture remains its independent authored
unit. The packed bridge-owned AoS program assigns only the newly constructed
lower vertices' Y/Z; other geometry retains its existing coordinates.

An additional recipe check found 15 mixed-bone edge constructions in the far
fixed-platform clipping. Each newly cut point explicitly copies the complete native
skin tuple from its bone-0 endpoint, matching the existing fixed-platform clipping
policy. Original corners retain their authored skin. The production Model writer's
ConstructedSkinSources path copies BlendIndices/BlendWeight bytes before its ordinary
interpolation branch; the constructed ordinal, not the final absolute vertex index,
is recorded for this override. No runtime part or bone classifier was added.

Evidence is in `artifacts/clarkstreet-complete-20261129/style` and the accompanying
`shared` directory. The revised source-linked C# harness passed 45 cases covering
all LODs, deltas 0/1.75/6 m, and absent, left-only, right-only, unequal and native
bilateral sidewalks. It checks final lower triangle orientation, nondegeneracy,
full area and edge coverage, physical UV density, independent fixed-slab omission,
rod edge coverage/pitch, unchanged unrelated fragment construction, and actual
native uint32 source-skin assignments at the final constructed ordinals. Native
rod quantization preserves approximately one-metre original inner stations;
new outer copies use the measured exact one-metre step.

The independent full fixed-end thin-face census scans the complete generated
structure rather than only the newly selected recipe. It distinguishes retained
railing feet and outside lookout faces from the removed inner walkway. Offline
clipping preserves source area, with maximum residual 2.9802322387695312e-8 m2 in
near/middle and 3.5762786865234375e-6 m2 in far. For the no-sidewalk, delta-1.75 m
fixture, the final structural triangle counts are 37,658 / 37,658 / 3,563. These
exclude separately appended selected-road and paint batches and are not complete
placed-bridge totals or performance measurements.

The harness uses production construction and coordinate execution with Unity
value/API stubs. The native decoded owner proves the original defect, not acceptance
of the newly generated output. In-game top/bottom appearance, opening/closing,
near/far selection and fresh save/reload remain pending. No existing player owner
was modified. Reproduction uses `ClarkStreetDeckCompletion.py DECODED OUTPUT` plus
the retained source-linked `check/Check.csproj`, native input arrays and reports.

The mixed-skin finding invalidated an intermediate candidate during this correction.
Integration restored the previously installed `F8894939A3613734206B4E83D12D5F1D012134740D7677B6DA84F394472688F8`
DLL while the game was absent, then resumed final verification after the explicit
skin-source repair. The intermediate build is not an accepted candidate; final
build/deployment identities are recorded by integration in the shared artifacts.

## Independent middle-seam sidewalk caps, 2026-11-30

The next native owner, `b0ca2bde3-6a07-477c-9b34-c2abe6d30ba9`, still retained
two white middle-seam rectangles after the preceding correction. Main and LOD1
were generated with the installed D90F candidate (full hash
`D90F9623790BCB870370FEDA77585DF470372461150C04A115A31CC8DD0A2C19`).
The preceding 45 passing cases exercised the selected closure membership and
fixed ends, not a complete middle-seam census; they missed this membership omission.
Main and LOD1
output faces 8635/27324 match source faces 8661/27521 on positive X, bone 2;
output faces 12693/30667 match source 12669/30859 on negative X, bone 1.
Their source bounds are absolute $X=6.5\ldots 9.39990234375$ m, $Y=0\ldots 0.20000076293945312$ m,
and Z approximately +0.01 or -0.01 m. The generated no-sidewalk road retained them
at absolute $X=8.25\ldots 11.14990234375$ m. They occupy opposite sides on opposite
leaves, explaining the apparently one-sided fault from a single viewing direction.

The previous producer identified sidewalk closures only through the primary
moving-sidewalk atlas island. These four triangles use a second island at
$U=0.004390716552734375\ldots 0.08843994140625$ and
$V=0.392822265625\ldots 0.398681640625$, so they never entered that recipe. This was
missing authored membership, not a reversal of the road's global left/right
layout or a material-culling defect. The fixed-end correction did not cover them.

`ClarkStreetWalkClosures.py` now includes these measured source faces in Main and
LOD1, validating their physical source bounds during offline extraction. Recipe
counts become 236/236/17. The existing runtime source-copy and affine mapping
then omits each face when its own global-X side has no sidewalk, or maps it to
that side's independent walkway interval. Y/Z, original UVs, winding and native
bone provenance remain unchanged. No new runtime classifier, resource lookup,
material or public text was introduced.

The far source has no matching white rectangular caps. Its broader seam census
contains sidewalk triangles 725/925/2774 already covered by the existing recipe,
and adjacent steel triangles 1167/1244/1274 with a different structural atlas
region. The latter are retained. Matching near cap UVs alone would instead select
far vertices 3983/3984 at the hinge around $Z=-32$ m, demonstrating why atlas reuse
cannot establish physical part identity. No near-detail cap is added to the far
mesh, and its complete generated output remains identical to the predecessor.

Evidence and a reproducible production-source harness are under
`artifacts/clarkstreet-seam-20261130/style`; native source/output matching is in
the companion `shared` directory. The harness passes 45 cases over all LODs,
deltas 0/1.75/6 m and absent, left-only, right-only, unequal bilateral and native
bilateral sidewalks. It retains the preceding lower-grid, rod and fixed-platform
skin tests and adds all eight near/middle seam-cap faces independently of recipe
membership, checking exact side mapping and original source-attribute construction.

`verify-output.py` scans every triangle in fifteen exported final meshes rather
than only selected membership. Its predecessor negative control detects four
remaining triangles in each no-sidewalk near/middle model; revised models contain
none. Present-side caps remain within their own walkway, and all five far outputs
retain identical triangles, coordinates and origins. Re-run the source-linked
`check/Check.csproj` with its directory as input and `production-plan.json` as
output, then run `verify-output.py` from any working directory. Native inputs are
retained with the harness. These automated checks use Unity value/API stubs; actual
game near/far appearance, motion and cold loading still require player acceptance.
Existing generated owners and source assets were not modified.

## Fixed-asphalt grain repair, 2026-11-30

The next report concerns generated owner `b683925be-689e-4c74-b266-be6ea9417077`,
created at 17:02:39 with the installed 206DBC seam correction. Native decoding
finds fixed asphalt in Appearance Group 1, slot 1, Surface
`9175bb0811c8f7f4134defac6c5f717a`: 116 triangles with X approximately
+/-8.05005 m. Its prepared UV range is 0.25..0.75 on both axes; the measured
absolute gradients are approximately 0.06211 U/m and 0.04062 V/m. Triangle UV
areas are nonzero and gradients are constant. The narrow stretched bands are
therefore not a local UV collapse.

The old fixed-asphalt preparation removed painted source columns 2666..2714 and
3122..3160 by copying single donor columns 2740 and 3090 while retaining V.
This collapsed the transverse grain inside each removed stripe to one source
column. Decoded native BaseColor `8ee81af1...` from the 2016 by 3936 prepared
texture contains those bands before rendering. The old finite chart also scales
its transverse grain with road width; fixing its pixels alone would not satisfy
the current source-density road tiling requirement.

`PrepareAsphalt.py` now prepares a bounded pure-asphalt repeat from the original
two-dimensional unpainted source region: near/middle starts at atlas texel
(2816, 2816) with 256 by 256 samples; far starts at (352, 352) with 32 by 32.
The shared producer records aligned donors, periodic processing and complete
native readback for all five channels. This is a newly authored repeat, not a
claim that the original finite atlas was periodic. Its physical period is
1.6031933399602385 by 1.601117886178862 m, preserving the original source metric
of 1006 by 1968 texels over 6.300048828125 by 12.30859375 m. Near/middle and far
retain their distinct native source content and nine/six mip chains respectively.

`ClarkStreetAppearance` changes only kind 2's material sampling: continuous
mechanism-frame X/Z coordinates use the reciprocal physical periods, both axes
repeat, and no finite sampling guard remains. Every fixed cap shares that phase;
road width changes its physical allocation rather than its grain density. Binding
keys are `9b7750638acf826259f9e69fd7487ed433934a7f12a750d1f2d778c4de81290f`
for near/middle and
`1a63dbb239ca3da43c118dc2c5f620b140fc709802a1d42ce743d3e2079c1725` for far.
Moving grating, sidewalks, structural materials, physical partitions, bones and
independent selected-road paint keep their existing routes. Old saved owners and
original source assets are unchanged; the old finite prepared resources remain
available rather than being mutated under their existing identities.

Evidence is under `artifacts/clarkstreet-abutment-uv-20261130/style` and its
companion `shared` directory. The source-linked harness passed 180 appearance
cases: all three LODs, five independent sidewalk layouts, deltas 0/1.75/6 m,
origin/translated frames and forward/reversed directions. It verifies all four
fixed-cap domains, exact selected binding, both Repeat flags, absence of finite
guards and source-density/phase coordinates. The preceding 45 structural cases
also pass; all fifteen complete exported structural meshes are byte-identical
to the seam-corrected predecessor. These tests exercise production construction
with Unity value/API stubs, not native drawing. Shared evidence separately covers
the actual old owner and newly prepared native channel/mip payloads.

Re-run `dotnet run --project artifacts/clarkstreet-abutment-uv-20261130/style/check/Check.csproj -- artifacts/clarkstreet-abutment-uv-20261130/style/check artifacts/clarkstreet-abutment-uv-20261130/style/production-plan.json`.
The appearance report is `appearance-mapping.json`; complete mesh comparisons
are in `structure-unchanged.json`. Fresh in-game near/far appearance, motion and
cold-load acceptance remain pending; neither the previous owner nor these offline
checks establish acceptance of newly generated asphalt.
