# Parisian and Artdeco assembly investigation

## Captured game evidence

This record concerns the 22 November 2026 gameplay report, not an acceptance result.
The installed geometry assembly was `DE9C652858D9CDB17930A0DC25B898043145ABE327CB52B6A76F2D7A29E21F97`.
The separate card-layout candidate was subsequently installed without changing that DLL.

[Captured logs and decoded observations](../../../artifacts/arch-assembly-20261122/shared/)
retain 24 actual `OverlapExisting` events, parsed by `parse_log.py` into
`native-collision-records.json`. The raw log is retained; the JSON does not invent
unobserved entity state. Saved Prefab and Geometry snapshots are under `owners/`.

| Style | Actual generated owner |
| --- | --- |
| Parisian | `b32f5a0eb-bfb7-4550-b460-51f623ef4862` |
| Olympic | `ba5a48c37-7c06-4584-b63c-0b8eef42622c` |
| Fourth Street | `b3370d08a-43f2-4d49-99cd-4c54a6059720` |

All three used selected road `r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`,
with measured elevated road width 22.5 m and no side-footway width. The user had already
marked Parisian and Olympic for deletion before capture finished. Their captured snapshots
are evidence only; no deleted owner was restored or healthy owner removed.

## Road surface and bearing are different references

The 15 captured native compositions in
[actual-composition-heights.json](../../../artifacts/arch-assembly-20261122/shared/actual-composition-heights.json)
have `m_SurfaceHeight = [-0.2,-0.2]` and road height range `[-2,5]`.
The surface is therefore not at the network origin. The road bottom is a separate
reference from its running surface and upper collision allowance.

The source-linked native piece evidence in
[selected-native-heights.json](../../../artifacts/truss-followup-20261121/shared/selected-native-heights.json)
identifies the actual Highway drive and shoulder meshes near Y=-0.2 and the elevated
bottom mesh at Y=-2. This agrees with the live compositions for the selected road.
It is not a universal road-height constant.

`BridgeRoadContext.LowerHeight` captures the selected road-only elevated composition's
native minimum height before structural assembly. The separate extension-width read
does not overwrite it. A structure that bears beneath the road can consume that reference;
it must not also receive an independently added running-surface correction. Each style's
measured bearing and placement recipe determines the appropriate use.

## Actual overlap scope

Parisian events include an end object owned by one edge against an adjacent edge of the
same generated bridge. Olympic includes both support-to-edge and support-to-support
pairs. Fourth Street includes portal-to-adjacent-edge and portal-to-portal pairs.
These are not evidence that unrelated ordinary-road connections all fail in the same way.

For example, Fourth Street portal `Entity(74612:31)` and adjacent portal
`Entity(112183:57)` have different edge owners and opposing yaw frames. Their positions
are approximately four metres apart. The first portal's local indexed bounds span only
X=[-13.5400391,-11], while its native `m_Size.x` is 27.0800781. The separate indexed
bounds, native symmetric size, transform and actual collision consumer must not be
conflated. Native `ObjectUtils.CalculateBounds` uses the actual `m_Bounds` for the non-circular branch; the symmetric size is not evidence of a shifted mesh. The inspected consumer is retained in [ObjectUtils.cs](../../../artifacts/arch-assembly-20261122/native/ObjectUtils.cs).

The observed Fourth Street supports have an Elevation component and native Overground
collision mask. This specific capture does not support explaining their failure as an
ExclusiveGround mask alone. Splitting meshes or moving a support vertically does not,
by itself, establish adjacent-span collision acceptance.

## Native placement evidence and remaining work

[Native consumer inspection](../../../artifacts/arch-assembly-20261122/native/findings.json)
records edge piece-object placement on composed curves, root sub-object endpoint frames,
conditional native node deduplication, and network source-axis conversion. Source inspection
is distinct from final generated placement. NodeOffset cannot be assumed to reserve a
constant endpoint inset at every straight matching node.

The Parisian and Artdeco style investigations own their source-faithful orientation,
bearing, and repeated-span recipes. Their final checks must use the actual generated
composition and preserve all LODs, structural collision identity and source materials.
This initial evidence record does not claim the reported geometry or overlap is fixed.
Near/far gameplay, repeated spans, ordinary-road endpoints and cold loading remain
human acceptance work after a coherent candidate is available.

## Actual native calculation replay

A bounded .NET process loaded the current Game.dll and called
`BatchDataHelpers.CalculateNodeParameters`, `CalculateEdgeParameters`, and
`ObjectUtils.LocalToWorld`/`WorldToLocal` directly on the captured structs.
[Runner and native assembly provenance](../../../artifacts/arch-assembly-20261122/shared/node-matrix/)
are retained. The process completed with exit code zero; it did not launch the game or Unity.

For the proposed Parisian PreserveShape node representation, both observed nodes have one
zero start tangent. The other tangent is approximately `(0.001953125,0.0000076293945,0)`
or its negative. The actual native matrices 6/7 therefore contain one collapsed side and
one side directed along world X. The
[matrix output](../../../artifacts/arch-assembly-20261122/shared/parisian-native-node-matrices.json)
and [six endpoint/LOD boundary cases](../../../artifacts/arch-assembly-20261122/shared/parisian-node-contact.json)
do not support accepting this candidate. The boundary assessment also includes transverse
frame and original-width effects; its maximum error is not attributed solely to the zero tangent.
It replays the captured original composition, not a newly initialized candidate graph.

For Fourth Street, the three actual node headings are nearly equal, including both terminal
nodes. A node's opposite-terminal rotation cannot be assumed from its position in a course.
With the proposed local Y=-2 and 180-degree yaw, the actual cut endpoints transform to the
support's local Z=0 plane within 0.000365 m at the tested transverse samples. The source
wall contains that plane. See [actual node pose output](../../../artifacts/arch-assembly-20261122/shared/fourth-native-node-poses.json).
This verifies those native transformations on captured data only. It does not execute
SubObjectSystem object creation, establish a new support count or test an ordinary-road
mixed junction. Those distinctions prevent promoting a conditional pose calculation to
full repeated-span acceptance.

## Safe implementation increment

The accepted generation increment aligns Parisian, Fourth Street and Olympic structural
bearing with the selected road-only `LowerHeight`, applied once. Artdeco also declares
the resulting structure below its bearing plane and removes only the replaced native
pillar roles. The original Artdeco endpoint objects and finite span definitions remain.
The nine experimental Fourth Street origin shifts were restored byte-for-byte;
unverified node placement is not included. The
[safe production snapshot](../../../artifacts/arch-assembly-20261122/artdeco/safe-production-snapshot.json)
records those restored resources and generator hashes.

The same build includes the separately verified [central connector correction](../bridge-styles/ArchedTruss/central-connectors.md)
for ArchedTruss and ArchedTrussDouble. It changes connector transverse mapping, not
source materials, road selection or lower-deck geometry.

These changes do not establish a repair for reversed Parisian end ornaments or repeated-span
object overlaps. Those issues remain open. Existing saved generated geometry is not rewritten;
new generation is required to exercise these recipe changes. No game was launched for
acceptance, and near/far placement, ordinary-road connections and cold loading remain unverified.
