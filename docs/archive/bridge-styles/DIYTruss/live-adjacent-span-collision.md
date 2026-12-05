# Live adjacent-span portal collision

## Captured reproduction

The user reproduced the failure on 2026-11-21 with installed DLL SHA-256 `302D85290E1006B65E1E73C54EAD9D7A305197706C1E3D5DCB0DB1338DA74451`. The native validation notifications identify generated bridge `b5003ae4d-a875-4fce-9148-08873e6d4b5c`. Twenty-four observations at 16:32:10–16:32:13 include both portal/object and portal/network collisions. The captured participants use this same bridge Prefab; they do not establish an ordinary selected-road connection failure.

Portal entities `90875:5` and `93418:5` are two instances of `DIYTrussPortal-1`. Both have exactly the position `(-18683.568359375, 85.7425308227539, 20363.52734375)`, almost identical rotations, Temp Create state, Hidden false and Overground collision masks. Their corresponding portal parts also collide, including `90881:5` and `93424:5` for part 4. This is actual duplicate endpoint population at a shared span boundary, not an inferred whole-portal bounding-box obstruction.

Bridge edge `90821:5` ends at that exact point and edge `90850:7` begins there. Their realized curve lengths are approximately 76.003 m and 76.001 m. Part 4 at the shared point also collides with the adjacent edge. Both edge compositions have width 23.7998046875 and height range [-2,11.04638671875]; the captured node compositions have width 23.5 and height range [-2,5]. The same native generated Prefab and temporary creation state distinguish this from the previously considered visible-original/Hidden replacement hypothesis.

## Diagnostic coverage correction

The first diagnostic used Unity JsonUtility. It preserves transforms, curves, bounds and scalar composition dimensions, but silently omits Entity fields, Segment/node geometry and CompositionFlags. Empty records in the captured log do not mean absent, null or zero data. The entity traversal order is retained, but missing explicit links must not be invented from it.

The revised diagnostic formats unmanaged ECS public fields directly, including Entity index/version, nested native curves and flags. A standalone check using actual Game.dll and Unity.Entities types verifies Owner, Temp.Original, StartNodeGeometry and CompositionFlags against known values. It exercises the exact formatter extracted from production source, not an ECS world. Explicit SubObject and ConnectedEdge links and traversal-limit markers are included. Detailed capture is limited to four distinct records per native error/owner-Prefab/target-Prefab subject with at least five seconds between reads; the inexpensive icon scan remains throttled to once per second. One subject no longer exhausts a global allowance for other bridges.

This instrumentation never reruns validation or changes native entities, flags, collision geometry or ownership. It is supporting evidence, not the bridge repair itself.

## Evidence and acceptance boundary

Original logs, all 34 saved owner Prefabs, decoded records, the observation parser, compact JSON and formatter checks are retained under `artifacts/burrard-live-repro-20261121/shared`. `live-summary.json` records the exact log and installed binary identity. The prior [native node follow-up](native-node-followup.md) remains a controlled fixture, separate from this gameplay capture.

The source-specific repair must remove duplicate shared-boundary supports while retaining their physical geometry and collision identity. Verification must cover adjacent bridge spans and ordinary-road connections separately, with actual node/edge composition and native support ownership. The captured gameplay failure is not resolved merely by a formatter change or a passing geometry-only test.

## Implemented candidate and local delivery

The subsequent recipe uses four native Node-owned portal solids, a measured FixedNodeSize/StraightNodeEnd carrier and complete all-LOD terminal/body partitions. Native orientation selects two alternative body directions and two terminal halves dynamically; no generation-city handedness compensation is frozen into the section. The common preview now supplies real node object metadata and native edge handedness. Hollow/Double support ownership is independently changed to one native winning node's measured pier.

The [final verification record](../../../../artifacts/burrard-live-repro-20261121/shared/final/README.md) separates production source-linked checks, actual native method fixtures, source-specific world/seam evidence and human acceptance. The native composition test confirms both node and edge envelopes now use width 23.7998047. Native Editor teardown failures are retained rather than reported as clean runs.

After the user confirmed game exit and the Cities2 process was observed absent, DLL/PDB installation completed at 2026-11-21 17:53:53 Asia/Shanghai. DLL SHA-256 is `6D77DA687676E7CFED92B5895D94A732CD614725E45B6023D811F9A7B89854D2`. Original installed files are in `E:/unused/burrard-live-installed-aa4e9152f1c841fcb7e3a0f86a938667`; exact before/after hashes are in the [deployment record](../../../../artifacts/burrard-live-repro-20261121/shared/final/deployment.json).

Existing generated owners were not changed or removed. Their serialized geometry and placement rules do not automatically regenerate when this DLL changes. Gameplay retry must use newly generated Burrard, Hollow and Double bridge assets to exercise the repaired recipes. Adjacent Burrard spans, ordinary-road connections, the Hollow/Double boundary, slopes/LODs and save/reload still require in-game acceptance; no automated fixture establishes those observations.
