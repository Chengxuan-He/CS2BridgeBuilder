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
