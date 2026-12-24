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

## LeisurePier04 side placement

The straight, fence and ending models in BridgesAndPorts/Blob.cok span
[-1, 1] m for Pier04Side 200 cm and [-1.5, 1.5] m for 300 cm. Mirror their
centres at half the elevated deck width plus the measured half-side width.
On a 22.5 m deck the large side centres are at +/-12.75 m and their inner
faces are at +/-11.25 m. The two original side sections bring the full network width to 28.5 m.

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

## Oil pipe alignment

Native 123058 orders sections 123057, 123056, 123055, 123056, 123057 with
the first two inverted. Pavement 123056 supplies both straight and intersection
pipe layers. The native network composer takes the maximum of road, overhead
and underground widths. Generated oil pier structural layers use private
zero-width overhead pieces. Their offsets do not expand the road. The native head spans
-5.5 to +5.5 m. Use $d=\max\left(0,\frac{\text{deck width}-11\,\mathrm{m}}{2}\right)$. A 22.5 m deck gives
$d=5.75$ m. The previous 3 m reference displaced each side 4 m too far,
placing the straight mesh between 11.35 and 14.85 m on a deck with 11.25 m
half-width. The corrected interval is 7.35 to 10.85 m.

At the end rings of both straight and intersection meshes, native pipe axes
are −1.5, −0.7, 0.1 and 0.9 m. The head sockets are at absolute X distances
2.1, 2.9, 3.7 and 4.5 m before widening. Translate each pipe mesh by +0.3 m
in local X, then place mirrored bundles at $\pm(3.3+d)$ m. Reversing a centred
bundle preserves all four axes. The generator combines the two translations in
mesh space and uses a centred carrier for both orientations. The runs ignore the
pavement median exclusion. The native dead-end mask stops them at the head. The service strip and pavement stay at $\pm(3+d)$ m.

[OilPier.py](../../../../tools/GeometryMetaprogram/OilPier.py) replays the
BridgesAndPorts/Blob.cok models at ten widths. The berth's ±90° placement
and −90° slot rotation give deck $x=\pm(26.5-11.2+\text{mesh }x)$.
The origin already travels outward by d. Subtract that movement from the
recorded mesh displacement, leaving zero locally on the near side and −2d
on the opposite elbows. The centred head uses sign(mesh x) directly.
Both objects have one slot and one model per level. Triangle counts are unchanged.

| Native object | Path ID | Root | LOD1 | LOD2 |
| --- | --- | --- | --- | --- |
| IndustrialOilOffshorePierPipes300cm | 82461 | 3526 | 2016 | 470 |
| IndustrialOilOffshorePierPipesIntersection300cm | See pavement 123056 | 1616 | 1072 | 268 |
| IndustrialOilOffshorePierHead01 | 123054 | 8770 | 5941 | 497 |
| IndustrialOilOffshorePierBerth01 | 123053 | 64456 | 8769 | 497 |

## Support geometry

[The offline replay](../../../../tools/GeometryMetaprogram/PierSupports.py) reads
Game/Blob_BridgesAndPorts.cok and BridgesAndPorts/Blob.cok. The rows below give
native triangle counts for one support, using root / LOD1 per mesh slot. Each
slot has one model. The displacement maps change positions only and retain
the same triangle counts and material partitions. The table excludes heads,
roads, service objects and repeated placements.

| Support | Footing | Shaft | Cap |
| --- | --- | --- | --- |
| Pier01Pillar01 | 140 / 140 | 48 / 48 | 142 / 142 |
| Pier01Pillar02 | 140 / 140 | 48 / 48 | 216 / 152 |
| Pier02Pillar01 | 16 / 16 | 8 / 8 | 24 / 24 |
| Pier02Pillar02 | 44 / 44 | 32 / 32 | 52 / 52 |
| Pier03Pillar01 | 10 / 10 | 36 / 36 | 100 / 100 |
| Pier03Pillar02 | 268 / 268 | 476 / 433 | 252 / 215 |

For a 22.5 m deck the previous 3 m reference gave the 10 m Pier02Pillar02
assembly a 29.5 m span. The measured 5 m half-span gives a 6.25 m shift
and a 22.5 m result. Pier01Pillar02 spans 8.482 m. Pier03Pillar02 has a
10.243 m footing below its 9.376 m cap. Use the widest part as the limit.
Service decks below 7 m use small native supports. Large Pier03 decks below
9 m use paired round posts to keep the base joints from crossing.

The small Pier02 cap has a transverse plate over a fixed post. The small Pier03
round post has no spanning member. Medium 02 and 03 use two complete small
supports that move apart or together. The other assemblies carry both sides
within one object. The centre joints remain in place. Run the replay with
`--write` to regenerate the embedded maps or without arguments to check them.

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
