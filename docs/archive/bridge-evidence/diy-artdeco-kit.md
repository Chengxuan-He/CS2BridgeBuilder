# DIY Artdeco kit source and implementation evidence

## Scope and provenance

This record covers the 2026-11-21 implementation of `DIYArtDecoFourthStreet` and
`DIYArtDecoOlympic`. It records offline source and recipe checks, not completed
in-game acceptance. Both designs come from joergeske's
[DIY Artdeco Bridge Kit / LA River Bridges](https://mods.paradoxplaza.com/mods/136168/Windows),
installed mod 136168 version 1. The retained [official SDK response](diy-artdeco-kit/official-details.json)
identifies the kit as non-network objects intended to have roads or rails placed
over them. It does not publish dimensions. Every dimension below is measured
from the installed geometry, not attributed to the author as a published value.

The source archive is `4thStBridgePillarDeck_b840766546f2f20275c5e60acaba9c21.cok`;
SHA-256 is `af848dd9ab0a9c93327008d5f4ae0aeb42b0e64a55adfa5731e69d12d46389a1`.
The [source closure](diy-artdeco-kit/source-closure.json) records 50 nodes and 74
edges for both designs. Geometry, Surface, VT and MidMips payloads resolve inside
this package; the external UI group `7284210a233d52947afe9dd82d4402bd` is native.
VT header/provenance identities are not external payload dependencies. The kit
was installed but not enabled in the inspected active playset; installation alone
does not prove game resource availability.

## Measured designs

| Property | Fourth Street | Olympic |
| --- | --- | --- |
| Source root | `4thStBridgeComplete` | `OlympicBridge` |
| Render anchor | `4thStBridgeDeck Mesh` | `OlympicBridge Mesh` |
| Reference road width | 17.9599609375 m | 10 m |
| Structural width | 22.5400390625 m | 10 m |
| Continuous arch reference length | 80 m | 29.5 m |
| Full source longitudinal extent | 92.626708984375 m | 33.25 m |
| Source deck datum | 23.7001953125 m | mesh-local 12.85986328125 m |
| Generated triangles at LOD 0 / 1 / 2 | 8700 / 8700 / 1358 | 2420 / 2064 / 724 |

Fourth Street contains four longitudinal arches, at transverse body stations
-9, -3, 3 and 9 m, and two endpoint portals. Its reference width is the measured
inner front wall edge, not a source road-type declaration. The upper cornice
intrudes further inward and is preserved. Portal centres are at longitudinal
stations +/-42 m; the arch ends are +/-40 m. The generator preserves this 2 m
relationship independently of the full outer structural envelope.

Each Fourth Street portal is partitioned into two rigid side towers and the
actual transverse wall. The wall occupies source Y 8.723876953125 through
23.7060546875 m. Separate native collision objects avoid treating the full portal
opening as one solid box. Every source triangle has one role; the two source
portal instances are both retained. The wall top is 0.005859375 m above the arch
datum in the source and remains so.

Olympic has two side arch frames and transverse connectors. Its inner rigid pier
faces are at source X +/-14.75 m; the full outer source extent is +/-16.625 m.
The construction frame is $(Z_{\mathrm{source}},Y_{\mathrm{source}}-12.85986328125,-X_{\mathrm{source}})$.
The root's 10 m mesh translation is accounted for by the global deck datum.
Offline barycentric cuts produce nine roles: continuous arch plus each end's
lower footing, two upper side columns and transverse connector. The lower/upper
boundary is source Y 0.8598175048828125 m; the upper central opening boundary is
source Z +/-1.850006103515625 m. The original face-area coverage residual is at
most 2.220446049250313e-16. Additional triangles are interface subdivisions, not
extra source surfaces or substitute geometry.

The complete source hashes and per-role bounds are retained for
[Fourth Street](diy-artdeco-kit/FourthStreet-source-identities.json),
[its measurements](diy-artdeco-kit/FourthStreet-measurements.json),
[Olympic](diy-artdeco-kit/Olympic-source-identities.json), and
[its measurements](diy-artdeco-kit/Olympic-measurements.json).

## Runtime ownership and placement

Both styles consume immutable BBN face maps through the shared recorded-render
factory. They do not infer structure at runtime or require the original authored
StaticObjectPrefab to copy behavior. Measured source terraform settings are
recorded in each style's `Terraform.bin`: level minimum offset 1600 m on both
axes, maximum offset zero, four corner levels one, zero smoothing offsets and
height offset, no additional smooth areas, and both DontRaise and DontLower true.

The continuous structure belongs to an elevated edge composition. Endpoint
supports use edge-only NetPieceObjects at phases zero and one, zero spacing and
zero longitudinal Position. Fourth Street's measured 2 m is a local Offset,
which is applied after curve sampling; it is not an arc-distance Position.
Supports use upright curve rotation `(0,1)`. Source Y remains vertical in the
inspected native network vertex consumer; using full slope rotation would change
the arch/support seam. Olympic end roles retain their independently measured
local origins and orientation. The native collider uses object bounds, motivating
the split solid roles rather than a single whole-portal collider.

Each complete finite authored assembly now has one positive native fixed segment,
count one through one, with preferred length equal to its measured continuous
arch reference. This owns the whole authored span without introducing internal
nodes and repeated whole endpoint piers. It is not a length lock: native allocation
accepts its own variable-length interval. No singleton authored example was found
among the inspected installed bridge roots; this choice relies on the inspected
consumer's count-one branch and the finite source assembly. Independently drawn
adjacent bridge owners are not claimed to deduplicate their terminal structures.

Native placement evidence is extracted from Game.dll SHA-256
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`:
`Game.Objects.SecondaryObjectSystem.CreateSecondaryEdgeObjects`, decompiled lines
2516-2670; `Game.Prefabs.NetCompositionSystem`, lines 440-471; and
`Game.Net.GeometrySystem.CalculateCornerOffset`, lines 816-1139, in
`artifacts/native-bridge-lengths/native`. NodeOffset is not an unconditional fixed
reservation, especially at a single-edge terminal. Node phase folding belongs to
the separate secondary-node consumer and is not applied to these edge-only rules.
The native shader extraction `NativeNetCompositionMeshLit 581-106.asm`, lines
544-545, records vertical source-Y addition. These references describe inspected
semantics, not a completed placed-bridge test.

## Materials and LOD

All three authored LOD geometries remain distinct inputs, including Fourth Street's
identical near/middle topology. Source biases and other supported render components
are retained. Derived surface area is calculated from emitted geometry by the
shared recorded-render factory. No project-derived LOD formula is introduced.

Source structural materials and UV coordinates are retained. Olympic's emissive
component is preserved. Neither design contains a source road-running cap or
source railing to replace the selected native elevated road. Selected-road
railings remain on the run. Structural UV $V=1$ occurs in the source; no general
UV clamp is authorized here. An attempted GO-specific clamp was reverted and its
six numerical artifacts moved to `E:/unused/artdeco-uv-scope-20261121-023939`.
Actual native network sampling at these endpoint coordinates remains an explicit
appearance check, not a claimed equivalent conversion.

## Reproducibility and verification limits

The source-specific extractors are
`tools/GeometryMetaprogram/DIYArtDecoFourthStreet.py` and
`tools/GeometryMetaprogram/DIYArtDecoOlympic.py`. Each accepts archive, game-data,
output and `--scratch` paths; it verifies the archive hash, decodes native Geometry
and emits only immutable numerical recipes. `DIYArtDecoCheck.py` accepts both
output directories, the production HardcodedNumbers directory and a report path.

The [verification report](diy-artdeco-kit/recipe-verification.json) passed after
the singleton-count and terraform additions: 99 Fourth Street recipe resources
(1,698,720 bytes) and 246 Olympic resources (909,592 bytes), excluding separately
packed runtime scalar holders. Every regenerated recipe is byte-identical to its
production resource. All LODs retain Y/Z bit identity at half-width deltas -12,
zero and +12 m. Maximum nondegenerate affine-frame residual is
2.384185791015625e-7. Original degenerate source triangles remain zero-area;
Olympic LOD1's collinear face is not treated as a visible fitting failure.

The [Fourth Street plot](diy-artdeco-kit/FourthStreet-recipe.png) and
[Olympic plot](diy-artdeco-kit/Olympic-recipe.png) show source-station geometry at
reference and wider widths for all LODs. They are offline orthographic plots,
not native game screenshots. Actual native course allocation, endpoint contacts
on sloped/curved placements, near/far material appearance, preview, traffic,
collision, fees and cold-load acceptance are separate checks. No screenshot,
compile result or numerical report here certifies those pending observations.
