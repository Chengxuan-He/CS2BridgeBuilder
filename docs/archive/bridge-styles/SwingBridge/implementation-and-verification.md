# SwingBridge implementation and verification record

## Applicability

This record concerns installed mod 153832 revision 1, officially titled **Functioning
Swing Draw Bridge**, and the immutable generator under
`src/BridgeBuilder/Bridges/Types/SwingBridge`. It records implementation and offline
checks; it does not certify an in-game generated bridge or saved-world round trip.
The source requires Bridges & Ports. The inspected Game.dll SHA-256 is
`f076df4b70aa0f21a80345e03a052ca2273bc6754f41dab7e63d837837a43745`.
Its file version does not identify the game release. The older native GUID index was reused, then all 13 referenced root path IDs were
checked against current resources.assets names and types. All 95 recorded native
resource providers matched current archive entry size and CRC; see
[current native verification](current-native-map-verification.json). This checks the
recorded providers, not an independent re-extraction of every recursive node payload.

## Source and measured mechanism

[Native components](native-components.json) retain the decoded five source prefabs;
[geometry summary](geometry-summary.json) and [source closure](source-resource-closure.json)
identify their native resource inputs. [Native GUID resolutions](native-guid-resolutions.json)
and [recursive native closure](native-recursive-closure.json) record the built-in dependencies.
The two unresolved recursive nodes were verified in current resources.assets as
EditorAssetCategoryOverride (path IDs 131419 and 32140). Their editor-only payloads
were not decoded; every runtime resource CID in the recorded closure resolves.

The source is a horizontal swinging truss. Its four original procedural bones are
preserved, including connection 100, the movement driver and the movement-to-rotation
consumer. The closed signal target produces render-space Y 16.6 because the native
object mesh is mounted at Y -16.6. The native rotation rate 0.026 yields a closed
authoring-frame angle of 155.376 degrees; the source lift offset 9.5 adds 88.92 degrees.
These measured authoring frames explain why widening raw X would be incorrect.
[Closed matrices](closed-pose-matrices.json) retain the full measured transforms.

Road width is 10; structure width is 13.705278110159528 including the maintenance
catwalk. The source bridge segment length is 168 and water clearance is 10.
[Catalogue measurements](catalogue-measurement.json) delimit the structural measurement.
The native ordinary pillar uses the actual shared LiftBridge02NetPillar source;
the swing mechanism is not replaced by a lift or bascule mechanism.

## Geometry and native ownership

All three native LOD meshes are retained. The near/middle/far source triangle counts
are 32562/26365/1365. Immutable source membership removes 10976/8756/0 rail, sleeper
and fastener faces, leaving 21586/17609/1365 structural faces. Original finite atlas
UVs, source material references and original skin attributes remain attached to those
retained faces. No new structural atlas or structural texture was baked.

[Parts](parts.json) and [width evidence](width-evidence.json) record the offline
classification. Source-topology constrained transverse coordinates widen structural
frames and end piers while preserving the pivot assembly. Runtime execution uses
immutable coordinates and Jacobians, with no component inference or narrow-road branch.
Position mapping is performed in the measured closed pose and encoded back into the
authoring frame. Normal and tangent transport uses the corresponding Jacobian.

Selected-road lanes, surfaces and paint occupy original moving bone 3. A derived
identity child bone 4 under bone 3 provides unused connection 101 for native child
objects and lights, without changing the original four bones. Direct-road mesh
preparation and final child binding both use bone 4 so their parent-sensitive
provenance keys suppress the same already-merged children. Bone 4 has the same skin
transform as bone 3. Road/lanes/paint continue to use bone 3.

[Attachment evidence](attachment-evidence.json) and
[attachment round trips](attachment-roundtrip.json) document the distinct attachment
correction. With render mount M, authored bone frame A and closed bone frame C,
the project-derived correction is M A inverse(C) inverse(M). This is separate from
inverse closed skin. Native child and effect consumers both apply the bone-history
matrix followed by the render mount. The numerical attachment check covers closed,
half-open and open samples; its maximum error is approximately 1.075e-6 metres.
[Native consumer excerpts](native-consumer-evidence.json) identify the inspected code.

Native unlock requirements, source effects, network placements, section branches and
content prerequisite are emitted as source-specific immutable data. Selected-road
effects and road inputs continue through the common movable pipeline. The common
road compatibility conversion additionally uses
`assets/Materials/SwingBridge/Road/NativeAsphalt.Surface`, copied from the existing
canonical descriptor, and native neutral control resource
`09426c88de2bf8983a7e1943ea8a21ad`. This is selected-road compatibility input, not a
prototype texture bake; no texture was duplicated for it.

## Reproducibility and completed checks

The producer accepts the installed archive, native geometry decoder and archived
native map as explicit inputs. Run from the repository root with Python, NumPy and
SciPy available, choosing a fresh authoring output directory:

```powershell
python -B tools/GeometryMetaprogram/SwingBridgeReproduce.py <SwingBridge.cok> <PipelinePlugin.dll> docs/archive/bridge-styles/SwingBridge/native-guid-resolutions.json <output>
python -B tools/GeometryMetaprogram/SwingBridgeVerify.py <output> assets/HardcodedNumbers/SwingBridge <verification.json>
```

The producer writes only its supplied output directory. Its emitted C# is unpacked
authoring output; promotion must preserve the repository numeric-packing convention.
The common decoder reads original bone indices through `include_bones=True`.
[Reproduction identity](reproduction.json) and [evidence manifest](evidence-manifest.json)
record inputs and hashes. Two independent output directories produced identical
13 native/geometry recipe binaries. The near and middle coordinate payloads were
promoted after binary32 solver stabilization, preserving original bytes under E:/unused.

[Production coordinate verification](production-coordinate-verification.json) checks
the exact promoted binary payloads, rather than an earlier float64 candidate. All
27 LOD/width cases passed at widths 0.1, 2, 3, 6, 10, 16, 32, 48 and 96. Checks include
finite frames, positive Jacobians, no retained-face orientation reversals, source
identity at width 10 and interpreted position/frame payload agreement.

## Remaining acceptance

The integrated project build and isolated Unity inverse-skin probe are coordinated
by the shared implementation task; their results are separate from these Python
geometry checks. This record does not claim a full native generator execution,
in-game animation/traffic acceptance, visual atlas inspection, save/reload validation,
missing-mod environment validation or publication. Those require actual selected-road
entities, game material/resource databases and the native renderer. No game was
started or stopped by this source-specific implementation task.
