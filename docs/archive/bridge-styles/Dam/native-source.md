# Dam source and geometry audit

## Scope

Inspected the installed Windows Steam game 1.7.0f1 against the local game assembly
SHA-256 `7E90CBAFECCCA140F70E91FD7F57C5C4BDA5C1A7797187EB01BC05F6593B2760`.
UnityPy read `resources.assets` with type trees generated from the installed Managed folder.
The PrefabsMap and component references identify the following inputs by local path ID.
These IDs describe this inspection only.

## Native graph

The road root `Hydroelectric_Power_Plant_01 Dam` (124616) references bridge 192463,
placements 190266, overhead 162000 and underground 38150. The overhead section 124615
uses the front-flipped variant and the ordinary orientation elsewhere. Its four records
distinguish a regular wall, wall node at the spillway, spillway edge and end pieces.
The native five segment lengths are 64, 0, 32, 0, 64. Positive lengths have count range
(1, 1), variable lengths (1, 0). All unset Elevated. The first, middle and last set
Front, Spillway and Back respectively. Flow is Left. The native water elevation is 10.

The matching road surface spans 15 m from two 3.5 m sidewalks, two 3 m drive sections and
a 2 m median. Road Side 0 contributes zero on an ordinary non-elevated run. The recorded
piece width is 34 m and its terrain offsets are 9.5 m per side. The resulting terrain span
is also 15 m. The historical 17/63 pair in the general measurement table does not describe
these boundaries. The recorded variant uses the measured surface and authored piece width.
The selected road retains its own lanes. The node sidewalk flags follow actual footways.

The two placements reference building 121099 and extension 121100 at course start and end,
with local X = 4 and Z = +44 and -44. Both use the positive side displacement. The plant
carries WaterPowered and PowerPlant. Game.Prefabs.NetInitializeSystem maps the Bridge flow
to placement flags. Game.Buildings.WaterPoweredInitializeSystem and
Game.Simulation.PowerPlantAISystem consume flow-marked subnet composition. The network
also references the electricity service, ground cable, spillway effect and
HydroelectricPowerPlantNode. No external content prerequisite was observed on this root.

## Measured geometry

The three source CIDs in `Content/Game/Blob.cok` matched the recorded native inventory.
Each root has one mesh, one surface `93e741d5d80d52f5db2cf5b7942291c5`, and no declared
lower levels. Unchanged service buildings retain their own renderer chains.

| Native piece | Geometry CID | Vertices | Triangles | Decoded X bounds in metres |
| --- | --- | ---: | ---: | --- |
| Wall | 55cb35075a771f191bde69a879fba080 | 1181 | 902 | -8 to 14.821533 |
| End | 6ba9902ffe45c5d87f44130ae9d81943 | 582 | 334 | -8 to 14.821533 |
| Spillway | d039dce706e9855e40e14558367110df | 12004 | 7064 | -8 to 19.376465 |

PipelinePlugin via UvDensityAudit.NativeGeometry supplied source-order positions and faces.
Welding positions rounded to three decimals for connectivity yielded 26, 2 and 310 islands.
Two detached eight-vertex spillway patches share the 1.2948914, -17.746582 XY edge of
their respective 340-vertex outer partitions. The centre partition includes equivalent
patches. Each detached patch therefore follows its corresponding partition. For spanning
members, each side uses its own measured axis-to-end reach because the downstream projection
is asymmetric. A single maximum reach failed the negative boundary at 8 m. Rigid side parts
use signed unit displacements. Runtime uses the common recorded render path.

## Evidence limits

Offline replay at 8, 15, 24 and 32 m preserved Y/Z and changed each complete X span by
the requested increment within 0.00001 m. Identity at 15 m was exact. These tests cover
the decoded input arrays only. The human-created sample width audit, visual transitions,
plant placement, actual water retention, electricity production and delivery, road use,
service unlocks, export and cold load remain unverified.
