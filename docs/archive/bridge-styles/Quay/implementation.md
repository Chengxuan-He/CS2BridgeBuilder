# Quay source and implementation evidence

## Scope

Inspected the local Windows Steam game 1.7.0f1 resources.assets and its Managed
assemblies. Game.dll SHA-256 was
`7E90CBAFECCCA140F70E91FD7F57C5C4BDA5C1A7797187EB01BC05F6593B2760`.
The read-only inspection used UnityPy and TypeTreeGenerator on local assemblies,
following the root selection in the [native network audit](../../audits/native-bridge-length-handling-audit.md).
Filter Bridge-bearing network roots to names containing Quay, read m_Sections in
order, resolve each m_Section and inspect m_Pieces, m_Width and state predicates.
ILSpy inspected Game.Prefabs.NetPieceRequirements, NetSectionInfo, PlaceableNet,
ElectricityConnection, WaterPipeConnection and UndergroundNetSections.

## Source records

| Native network | Interior span in metres | Side family | Source |
| --- | ---: | --- | --- |
| QuayMedium01 | 16 | Road 01 | Game |
| QuayMedium02, QuayMedium03 | 16 | Road 02, 03 | BridgesAndPorts |
| QuayLarge01 | 24 | Road 01 | Game |
| QuayLarge02, QuayLarge03 | 24 | Road 02, 03 | BridgesAndPorts |
| QuaySmall01, QuaySmall02 | 3 | Path 01, 02 | Game |
| QuaySmall03 | 3 | Path 03 | BridgesAndPorts |
| QuaySmallWide01, QuaySmallWide02 | 8 | Path 01, 02 | Game |
| QuaySmallWide03 | 8 | Path 03 | BridgesAndPorts |
| QuaySmallWithBikeLanes01, QuaySmallWithBikeLanes02 | 8 | Path 01, 02 | Game |
| HarborQuay01 | 24 | Harbor | BridgesAndPorts |

All 15 records matched source names, direct prerequisites, icons, unlock dependency
flags, path/road root types, summed interior widths, side references, inversion,
raised wall widths and water elevations in offline comparison. Each first section
is inverted and the final section uses the same reference without inversion.
Series 01, 02, 03 and Harbor have raised piece widths 1, 0.5, 2 and 1.5 metres
respectively. The catalogue envelope describes both raised sides. Actual side
states are independent. Flat edges have zero width and transition pieces differ.
No in-game width invariant decision has been made.

Walking local serialized references found BridgesAndPorts on all seven expansion
roots and no other ContentPrefab in the traversed subset. The walk stopped at
UI categories, services, feature and development nodes, asset packs and zone
blocks. EditorAssetCategoryOverride failed to decode on road roots. Full external
geometry, texture and cache provider closure remains unverified.

## Composition and limits

The original side sections use Raised and LowTransition requirements. In the
generated root the same sections replace existing terrain extensions, retaining
the selected transport layout between them. A static survey of 74 non-Bridge
road, 24 path and 16 track roots found four networks with extra side slots after
removal of only the first and last. Removing all matching side slots avoids that
duplication. Custom section naming outside the shared side classifier requires
in-game inspection.

Same-series medium and large roots share road sides. Narrow, wide and cycle
roots share path sides. Interior width, paths and lane types come from the
selected deck. Selecting the cycle variant retains its bike category unlock
inputs and icon without adding lanes absent from the selected deck. Harbor
uses HarborRoadStyle, HarborQuaySide01, Transportation and its two native
unlock requirements. Native crane, stop and vessel interactions with substituted
transport layouts remain unverified.

Road variants have water elevation 5 m, path variants 2.5 m, all with placement
range 0 to 10 m. Native road utility records have low voltage bidirectional
capacity 400000 and fresh/sewage capacities 1073741823. The selected deck keeps
existing active services. Missing ones use the recorded native utility inputs.
Sewage, cable, water and storm section vertical offsets are -1.25, -0.65,
-0.85 and -1.45 m respectively. Large networks include spacing sections when
constructing the complete utility layout. Storm sections exclude Node and Edge.
The source comparison covered all seven road roots including Harbor.

The style resource is `assets/HardcodedNumbers/Quay/Types_Quay_Network.bin`.
No native placement, terrain, utility flow, unlock, rendering, upgrade or
cold-load acceptance follows from these source checks.


## Native appearance groups and preview diagnosis

A second inspection on 2026-12-17 paired the English and Simplified Chinese
`Assets.NAME` entries in the installed Game and BridgesAndPorts Locale.cok files
with each root's `m_StyleType`, first and last section and raised piece references.
The pedestrian names identify the patterns. The medium and large road labels
omit those suffixes, but their GroupPrefab and wall references identify the same
patterns independently of the current locale.

| English pattern | Native group | Raised wall mesh | Network roots |
| --- | --- | --- | ---: |
| Concrete Block Pattern | QuayStyle01 | Quay01Side100cm Mesh | 5 |
| Shallow Rib Pattern | QuayStyle02 | Quay02Side50cm Mesh | 5 |
| Deep Rib Pattern | QuayStyle03 | Quay03Side80cm Mesh | 4 |

The remaining network, `HarborQuay01`, has the English name Port Quay.
It uses `HarborRoadStyle` and `HarborQuaySide01`. Its raised wall is
`HarborQuay01Side150cm Mesh` and its raised ship-stop edge uses
`HarborQuay01SideCrane150cm Mesh`. Its numeric suffix alone provides no
evidence for assigning it the Concrete Block Pattern. The ordinary series
have no equivalent crane condition.

Each of the 15 Bridge records has a zero segment length with an empty fixed
segment list. In the inspected pre-change `BridgePreviewScene.BuildSceneAsync`,
the no-fixed-segments branch passed this literal zero as the only preview span
length. This gives the course no longitudinal extent. The ordinary quay wall
pieces also require Raised and exclude LowTransition, so the original Edge and
Elevated flags alone do not select a wall. `BridgeRoadContext.ApplyLevel` sets
general flags while preserving side flags. This identifies two presentation
issues by static inspection. It does not establish live rendering acceptance
or warrant replacing the persisted native segment length.

## Preview course

In game build 1.7.0f1, NetInitializeSystem only overrides the network length
range for an explicit bridge length above 0.1 m. Otherwise it retains the
network maximum for the elevated length. For an ordinary preview, resolving
this maximum before creating the span separates its endpoint nodes. Both side
flags are raised to select continuous walls on the inverted first section
and the non-inverted last section, independent of camera orientation. Native
batching marks lower vertices for terrain sampling. The isolated preview
keeps the original bottom vertices on asymmetric walls by clearing this
flag on the packed draw copy only.
The saved network retains its authored length and independent side conditions.
