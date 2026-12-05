# Olympic native judgment height range

## Scope and evidence

This records the user-authorized native-range approach on 2026-12-02. It replaces
the rejected automatic-placement elevation increase and runtime water-validation
interception. It is not evidence that game placement has passed.

The base-game reference is `2-Lane Truss Arch Bridge Piece`, Unity path ID 120689,
prefab CID `b85ead3260aa9ef47b8dcab5e2e2f764`, geometry CID
`b6eb762c23310d7649763b066b37a9d4`. Its authored HeightRange is [-15, 0] m,
while its render bounds extend to -28.44308090209961 m. Direct decoding of
the installed `Content/Game/Blob.cok` entry
`2LaneTrussArchBridgePillarArch_8ebbc1ccfcdf7a04187fb0eb7adf87a3.Geometry`
produced 8694 vertices with Y extrema [-28.44287109375, -0.5499725341796875] m.
2348 vertices lie below -15 m. The slight decoded/bounds difference reflects
the stored representation; the original authored metadata is retained separately.
The side projection shows both continuous arch ribs extending below the authored
range, so the excluded geometry is not solely an independent pillar object.

Reproduction and identities are retained in
`artifacts/olympic-native-range-20261202/olympic/inspect_native.py`,
`native-measurement.json` and `native-side.png`. The inspected Game.dll SHA-256
is `f076df4b70aa0f21a80345e03a052ca2273bc6754f41dab7e63d837837a43745`.
This reference establishes a distinct authored judgment range, not a universal
formula or permission to copy -15 m to a different bridge.

## Olympic road-datum policy

The approved Olympic structural piece range is [0, 1] m in its local construction
frame. Zero is the existing selected-road-bottom attachment datum. The upper
limit remains the existing cumulative deck-adjustment value of 1 m. This is an
explicit Olympic road-datum policy requested by the user, not the original
source object's measurement or a base-game constant.

For retained owner `ba94f2175-1320-4967-84a0-02ab48a0686b`, the section offset
is -2 m. Previously the structural range [-11.000045776367188, 1] m contributed
an effective minimum of -13.000045776367188 m; [0, 1] contributes [-2, -1] m.
The selected road still contributes its unchanged native range. The four native
UnderwaterObject/PillarObject supports keep their original placement and identity.
No default land/water placement height is changed and no water-validation patch
is required by this generation change.

## Consequences and limits

HeightRange is not a water-only permission. NetCompositionHelpers unions it into
the native composition; Game.Net.GeometrySystem uses that composition range in
node/edge bounds (retained extract lines 1762-1763 and 2961-2964 under
`artifacts/native-bridge-lengths/native/`). The reduced network envelope can
therefore change collision and navigable clearance and spatial bounds, including
potential network spatial-culling behavior. Native
network LOD sizing also consumes composition height; see the verified forward
sources in [the LOD source audit](../../audits/native-lod-formula-sources.md).
Unchanged authored bias does not establish unchanged effective LOD transitions.
No compensation, collision-disabling flag or replacement runtime controller is added.

Actual indexed mesh/submesh bounds, positions, every part and LOD remain unchanged,
including the cumulative 1 m relative deck adjustment. Keeping those render bounds
does not imply the broader native network bounds or shipping clearance are unchanged.
The selected road's water flags and ranges are retained, so immersing its network
envelope must still trigger native rejection. This requires separate game testing.

Offline checks compare all 155 numerical resources and the precise generator edit,
and reconstruct original/native range arithmetic from the retained real owner.
Native acceptance remains pending for fresh bridge creation, structural-only water
contact, submerged road rejection, both ends, sloped courses, ship paths through
the open span versus solid supports, near/far rendering and saved reload. Existing
owners are not silently modified by this generation-only change.
