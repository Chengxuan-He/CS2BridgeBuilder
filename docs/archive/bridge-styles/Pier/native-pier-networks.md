# Pier source inspection

## Scope

Local Windows Steam build 1.7.0f1, inspected on 2026-12-17. SHA-256 identifiers follow.

| Input | SHA-256 |
| --- | --- |
| resources.assets | 4973129ECAE11DF2D45F17007FBD246F1CAF0B2D8BA43B1389A374258700370F |
| Managed/Game.dll | 7E90CBAFECCCA140F70E91FD7F57C5C4BDA5C1A7797187EB01BC05F6593B2760 |

UnityPy with the installed managed type trees read the network roots carrying the Bridge component
and their serialized component references. The scan found 15 pier PathwayPrefabs. The earlier
[longitudinal inventory](../../audits/native-bridge-length-handling-audit.md) describes a different
build. Path IDs in this table are local to the file above. The width figures are section sums
from the primary elevated pieces, excluding auxiliary waterways, expressed in metres.

| Native series | Root path IDs in small, medium, large order | Transport widths | Side width per edge |
| --- | --- | --- | --- |
| LeisurePier01 | 81068, 81064, 81061 | 3, 7, 9 | 0.25, 0.25, 0.5 |
| LeisurePier02 | 123017, 123012, 123009 | 3, 7, 9 | 0.3, 0.3, 0.5 |
| LeisurePier03 | 123032, 123028, 123025 | 3, 7, 9 | 0.3, 0.3, 0.5 |
| LeisurePier04 | 123048, 123043, 123040 | 3, 7, 9 | 2, 2, 3 |
| Ferry Pier | 122996 | 9 | 0.4 |
| Fishing Pier | 123002 | 9 | 0.5 |
| Oil Pier | 123058 | 9 | 1 |

Only LeisurePier01 lacks a BridgesAndPorts prerequisite. The other roots reference
BridgesAndPorts and BridgesAndPorts_AssetPack. A recursive local component-reference pass
found no additional providers. It stopped at host buildings, unlock and presentation metadata,
groups, aggregate and service roots. EditorAssetCategoryOverride and some SeasonColorFilter
records could not be decoded. Package-level texture and cache closure remains unverified.

## Attachments and placement

LeisurePier04 uses Raised with an elevated dead-end BuildingExtensionPrefab and no pillar.
Other series use Elevated with node and edge-middle pillars at 20 m spacing. The middle sizes
of LeisurePier02 and LeisurePier03 have paired pillars at X offsets of +/-2 m and +/-2.9 m.
The common water elevation is 2.5 m. Leisure roots have zero segment length. Functional roots
allow minimal length, use 10000 m segment length and provide alternate hidden dead-end sections.

| Service | Upgrade host | Waterway | Lateral berth offsets | Berth spacing |
| --- | --- | --- | --- | --- |
| Ferry | FerryTerminal01 | Pier Boatway | +/-4 m | 60 m |
| Fishing | Aquaculture Area Placeholder -Water | Pier Boatway | +/-4 m | 60 m |
| Oil | Offshore Oil Industry Placeholder | Pier Seaway | +/-26.5 m | 200 m |

Functional medians reference Pedestrian Fishing Lane 9. Fishing and oil roots carry
ResourceConnection and require IntroListCompleted. Oil also carries Oil Pipe Section at Y -1.5 m.
The waterway pair uses opposite traffic inversion modes. Its original lateral offsets are
+/-28.5 m for boatways and +/-108.5 m for seaways.

## Implementation and evidence limits

The [Pier generator](../../../../src/BridgeBuilder/Bridges/Types/Pier/PierBridgeGenerator.cs)
keeps native terminal building references centred. Their authored dimensions remain fixed.
For functional roots the selected deck replaces one 3 m pavement band and the retained native
pavement and service section flank the deck. Berths and waterways shift together by half the
difference from the replaced band. This is a composition decision awaiting game verification.

The static inspection does not establish end-cap fit across widths, pedestrian continuity,
host registration, stop operation, resource flow, visual quality, native placement or cold-load
acceptance. Width compliance needs actual generated samples under the
[width audit](../../../specs/generation-spec.md#generation-14-preserve-each-archetypes-width-allowance).
