# Shared node pier at the Hollow and Double boundary

## Actual reported sample

The 2026-11-21 player screenshot shows two longitudinally separated piers at the transition from `ArchedTrussDouble` to `ArchedTrussHollow`. These remain legitimately distinct road edges/styles. Removing the network boundary is not required to remove the duplicate support.

Read-only inspection used actual generated owners `bb20cdc0a-0aa9-4a86-aecd-53e5f06035f0` (Double) and `b8df778ae-7e01-46a1-8411-f87cb26288e0` (Hollow). Both selected the same Road Builder source and have actual width 22.5 m. Their main roots each carry one private TrussBridgePier at local position (0,0,0), require elevated placement and use the old placement value 1. Both auxiliaries have position (0,-10,0), LinkEndOffsets true and inversion value 3. The shared auxiliary preparation removes pillar objects. The unrelated outside-connection object at Y 5 remains unchanged.

[Actual pier equality](actual-pier-equality.json) records byte-identical generated Geometry payloads at all three LODs, not merely source arithmetic. LOD0/1 SHA-256 is `08f186866084b70bd8a2230fa32df72f40edaa3c0d928c1d431769624c0462aa`; LOD2 is `73c34de602914c711f5afaca43b6b6eb60377351d35b701e937a2a084c6dd3c6`. The native decoder independently confirms identical positions, faces and UV0. Triangle counts remain 328/328/108. Excluding identity fields and corresponding owned render references, the native object and three render-prefab components match, including original Surfaces, ColorProperties, EmissiveProperties and LOD biases.

## Native cause and scoped change

`Game.Prefabs.NetInitializeSystem` maps EdgeEndsOrNode to EdgePlacement plus AllowCombine. `Game.Objects.SubObjectSystem.IsContinuous` requires adjacent compatible-layer edges to have the exact same network prefab as the node, two qualifying edges, near-opposite tangents and a small perpendicular endpoint displacement. Different style prefabs fail the identity test even when their generated pier geometry is identical. The native consumer consequently creates each edge's own end support.

`ArchedTrussPier.AttachAsync`, used only by Hollow and Double, now selects native Node placement. Node placement omits EdgePlacement, so the native node owner supplies one complete support and edge owners do not instantiate additional copies. The game's `GenerateNodesSystem.FindNodePrefab` chooses the highest native node priority; equal priorities retain the first encountered candidate. This does not merge road edges, share persisted assets between owners, alter source geometry or add a runtime deduplication controller.

The inspected native extracts are `artifacts/native-bridge-lengths/native/NetInitializeSystem.cs` (placement branch near line 1047) and `artifacts/material-remap/shared/lift03-static78/SubObjectSystem.native.cs` (node/edge consumer near lines 1590–1608 and continuity predicate near 1977–2035). Shared integration separately records the current binary identity and node-selection fixtures. This record does not turn historical extracts into evidence of a later uninspected game version.

For the actual same-width pair, either node winner supplies the same measured support. Native node selection does not fuse widths from multiple incident edges. Different-width connections, sharp bends, branches and transitions to unrelated bridge families retain their native winner/placement behavior; no general shape-compatibility promise or new generation gate is introduced. Original single `ArchedTruss` and other support families are untouched.

## Bearing and acceptance limits

The retained high-detail bearing pads occupy X +/-[11.25,12] m at the sample width, Z [-0.375,+0.375] m and Y -11 m. These actual top pads are narrower longitudinally than the entire pier's 2.8468 m half-depth; whole-object bounds are not a contact measurement. Relative to the upper-primary plane, the lower truss underside remains at Y -11. The new node placement changes ownership/station selection, not that vertical datum.

Double's existing source terminal ends at +/-70.447265625 m inside its 141.3125 m normalization interval: the reference-end shortfall is 0.208984375 m. Hollow reaches its own normalized endpoint. At straight reference length that terminal lies over the high-detail pad with 0.166015625 m longitudinal overlap margin. This is a measured support-contact statement, not a claim of literal steel-surface continuity at every realized span or slope. The original coarse pier has its documented simplified top; it is retained unchanged. No speculative steel extension is included in the support-ownership repair.

Existing owners were read only. Their saved placement values are not rewritten by this source change; regenerated samples are needed to exercise Node placement. Shared integration owns compilation and native fixtures. Actual placed-node support count, bearing contact on both sides, lower-road continuity, slope/branch behavior, near/far appearance and save/reload still require game acceptance. No game was launched or closed, and no deployment was performed by this bridge agent.
