# Olympic water placement

## Superseded attempt

The elevation increase recorded below was rejected by the user and removed on
2026-12-02. It is historical arithmetic evidence, not the current implementation
or a successful repair. The required behavior permits structural water contact
while preserving default bridge placement height and the road's water checks;
see the [current placement rule](../../../specs/generation-spec.md#generation-preserve-default-bridge-placement-height).
The prior offline PASS only demonstrated the rejected higher-placement policy.

## Observed composition and cause

The retained generated owner `ba94f2175-1320-4967-84a0-02ab48a0686b`
has a 22.5 m selected road, an Olympic arch section offset of -2 m and an
arch HeightRange minimum of -11.000045776367188 m. The composed lower
extent is therefore -13.000045776367188 m. Its Bridge component still
has the native default ElevationOnWater of 10 m.

Native NetCompositionHelpers includes this Overhead section in HeightRange;
Overhead only excludes its contribution to road surface/edge heights. Native
NetInitializeSystem copies Bridge.ElevationOnWater into MinWaterElevation.
NetToolSystem uses that minimum when raising an OnGround control point over
water. ValidationHelpers.CheckSurface subsequently rejects water above the
sample position plus the composition minimum. Default automatic placement
therefore submerged the arch envelope by approximately 3 m. UnderwaterObject
on the four supports does not exempt the network composition from this test.

Existing native sources are recorded in
`artifacts/burrard-node-shape-20261121/shared/NetCompositionHelpers.cs` and
`artifacts/native-bridge-lengths/native/NetInitializeSystem.cs`. The native
bridge records in `artifacts/native-bridge-lengths/roots.json` and `graph.json`
also show the 2-lane Truss Arch Bridge using water elevation 20 m. This proves
the field varies by bridge; its value is not copied to Olympic.

## Native configuration change

Olympic construction increases the target Bridge.ElevationOnWater by
$\max(0,-\mathrm{arch.HeightRange.min})$. This preserves the pre-existing clearance
between water and the selected road bottom when adding structure below that
bottom. For this owner, the original 10 m elevation and -2 m road bottom
provided 8 m clearance. The new elevation is 21.000045776367188 m, retaining
8 m below the arch. This clearance-preservation policy is our configuration
choice based on the existing native value, not a claim that the game derives
this formula. It avoids an arbitrary epsilon and a zero-clearance float32
boundary. A nonnegative arch minimum leaves the original value unchanged.

BridgeGenerationSystem.Composition clones the selected deck, then calls the
composer once. BridgeGeneratorBase.ApplyAsync calls ConstructRecordedAsync
once in its recorded-construction branch and returns. Preview and formal
generation use that composition route with separate target clones. The
increment is not a per-frame update or a repeated application to the source.

Only this style's target Bridge field changes. Native water validation,
support UnderwaterObject/PillarObject components, all collision and height
envelopes, native road datum/connections and source assets remain unchanged.
Automatic placement is higher; manually lowering the constructed network so
its arch envelope enters water can still correctly produce InWater. Existing
saved owners retain their previous serialized field until separately regenerated.

## Verification and limits

`artifacts/olympic-water-20261202/olympic/verify.py` reads the retained actual
owner and reconstructs float32 placement/validation arithmetic at water levels
-100, 0, 0.2, 10, 100 and 1024 m. All original-height samples fail and all
corrected-height samples retain the intended clearance. The report is
`verification.json`; it records actual-owner file hashes and confirms all
155 Olympic numerical resources match the completed cumulative 1 m relative
deck-lowering baseline. Thus all five parts and three LODs are unchanged.

This is offline arithmetic and source-path verification, not native placement
or gameplay acceptance. Build integration, fresh generated preview/formal
owners, water placement, sloped courses, connections and cold save/load remain
separate native checks. No game lifecycle or existing owner mutation was used.
