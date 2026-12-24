# Burrard main-span endpoint correction

## Observed defect and measured cause

The user supplied the intended source view `codex-clipboard-7617f61e-8651-447d-b0cc-52f9300c4637.png` and generated view `codex-clipboard-95fec9cc-58d2-4551-a38e-6bee5e228678.png`, reporting misplaced terminal towers and an appearance difference. This record covers the endpoint correction only. Original authored palettes remain unchanged; the shared material investigation owns actual native consumer comparison.

The old recipe placed the original off-centre portal mesh at phase0/1 with local offsets0.64990234375 and8.599998474121094 m. Those offsets reproduced the completed static root's object pivots, not the visible portal centres at the truss endpoints. The previous finite-span fixture checked the pivot relation and therefore did not establish the requested visible-axis placement.

The LOD0 portal's road-height column front/back planes are $\mathrm{sourceZ}=-8.97998046875$ and-1.10003662109375 m. Their midpoint is-5.040008544921875 m. The correction records that measured origin in the producer and translates the complete portal at every LOD; it changes neither column shape, width mapping, Y datum nor rotation. Both native piece-object endpoint rules now use zero local offset. The user's explicit endpoint requirement supersedes the earlier completed-root pivot-offset arrangement.

## Native and geometry scope

`Game.Objects.SecondaryObjectSystem.CreateSecondaryEdgeObjects`, retained in `artifacts/native-bridge-lengths/native/Game.Objects.SecondaryObjectSystem.cs`, consumes the edge-only phase ranges0 and1 on the actual composed edge curves. Its offset is a local translation under the sampled curve transform; object rotation is a separate transform field. The implementation retains upright supports through curve-rotationX=0 and yaw following throughY=1. The selected 59.64990234375 m continuous steel reference span and one native positive finite course remain unchanged.

The generated road-height column midpoint is exactly0 m in LOD0 and LOD1 local longitudinal space. LOD2's original simplification leaves0.000030517578125 m of midpoint difference; it receives the same highest-detail-derived origin instead of a separate correction. Thus the measured portal axis follows the actual steel endpoint, without a guessed node reservation or extra network node. Raw untrimmed network nodes and the composed steel endpoints remain different concepts.

## Verification and limits

[Endpoint source measurements](endpoint-source-measurements.json) retain the regenerated source identities and all six render representations. The paired [geometry verification](../DIYTrussApproach/geometry-verification.json) checks all three portal LODs over four lengths, three slopes and four headings. It computes each visible axis from the actual generated vertex positions and compares its transformed position with the steel endpoint. Maximum residual is the retained far-LOD simplification difference above.

Original source faces, palettes and textures are preserved. This is an offline coordinate/frame result, not native placed-rendering acceptance. Near/far visual inspection, connected roads, sloping contact and saved-owner cold loading remain human checks. The old pivot-only evidence under `artifacts/diy-truss-20261121` remains historical and does not certify this correction. Existing healthy saved bridges are preserved rather than automatically modified or removed.
