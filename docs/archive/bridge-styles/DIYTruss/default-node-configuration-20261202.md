# Burrard arch default node configuration

## Observed fault and native cause

This record covers the December 2 candidate after the separate rounded-terminal change.
The player's subsequent capture still reported InvalidShape at the arch/approach connection.
The captured shared node 113427:15 used compositions 105433:5 and 105431:5: both carried
FixedNodeSize and Intersection, neither carried StraightNodeEnd. All nine captured geometry
checks returned false from the original Game.dll CheckGeometryShape, and the measured direction
dot product 0.99999994 passed the native 0.99999 threshold. The remaining rejection is the
native FixedNodeSize plus Intersection rule. A mixed-prefab two-edge node is legitimately
classified as Intersection; removing or overriding that classification is not the repair.

Native evidence is retained in `artifacts/burrard-connection-20261202/shared/current-capture`
and `artifacts/burrard-connection-20261202/shared/CompositionSelectSystem.cs`, especially
GetNodeFlags lines 720–729 and 774. The prior straight-cut terminal defect has a different
native branch, as described in [the rounded-terminal record](rounded-dead-end-20261202.md).

## Comparison and implementation

The user explicitly requested the generic bridge family's default configuration. The reference
is `RecordedSteelSpan` as used by ArchedTruss, plus its independent Node-owned pier.
The steel recipe remains Burrard's own measured geometry, frame, palette and native LODs.

| Field or ownership | Previous Burrard arch | Candidate, following generic configuration |
| --- | --- | --- |
| Structural edge span | Cropped 50.529373 m body plus conditional terminal pieces | Complete original 59.64990234375 m span |
| Edge selection | Separate normal/inverted body alternatives excluding Node | One piece requiring Edge |
| Structural overhead selection | Unconditional | Elevated |
| Portal node flags | One portal's NetObject sets FixedNodeSize | No NetObject override |
| Fixed node reservation | 4.56026459 m | None |
| Terminal steel pieces | Two Node + FixedNodeSize alternatives | Included in complete edge mesh |
| FixedSegments | One explicit source-length element | Empty |
| Supports | Four Node-owned collision solids | Same four independent solids |
| Piece node offset | Zero | Zero |
| Piece layer and height | Top, 0 to 11.04638671875 m | Unchanged |
| Default placement height | Selected network/native Bridge state | Unchanged; no ElevationOnWater assignment |
| Span length and Bridge flags | Source span, zero hanging, no curves/minimal length, Any water flow, Elevated | Unchanged |

The old reserved-domain split is removed as a whole. Merely deleting FixedNodeSize while
retaining cropped edge geometry would lose the two end domains; retaining a NetObject offset
would not restore them because CalculateFixedOffsets is entered only for fixed nodes.
The original full-span corner and source-vertex maps now enter the existing recorded-render
path directly. There is no runtime union, clipping, new validation patch or substitute geometry.

The four portal groups preserve their existing collision identity, water permission, terraform
fields, transforms, width coefficients and all three authored LODs. The selected road's two
non-pillar test attachments remain intact. Original native source materials, steel palette
conversion and source-frame normal/tangent transforms are unchanged.

## Evidence and limits

`artifacts/burrard-connection-20261202/arch/configuration-comparison.json` records the before/after
configuration. `check_full_span.py` and `full-span-source-comparison.json` compare every restored
source record with the previously active terminal recipe. All 15 full-span resources are byte
identical to the retained original authoring stage. All three LODs have Z bounds
[-29.824951171875, 29.824951171875]. The source triangle counts are 3164, 2030 and 1138.
The old terminal partition omitted 11 exactly zero-area original LOD1 triangles; the direct full
source representation retains them, along with all nondegenerate original faces.

The former partitions' original source-vertex identities match exactly. Maximum coordinate
reconstruction residual is 8.718453e-7 m, maximum width-coefficient residual is 2.980233e-8,
and frame-coefficient residual is zero; these bounded residuals result from the old clipped
vertices' float storage. This confirms that restoring the full resource does not restore an
obsolete transverse transform. Full source data, not interpolated old partition output, is used.

The source-linked managed graph test passes for two independently generated owners: one complete
edge piece, four Node portals, three LODs for each part, 15 render requests per owner, no NetObject
or fixed sequence, and retained selected non-pillar attachments. Its factory uses API fakes;
it is not a native placement or rendered acceptance test. The test entry is
`artifacts/burrard-connection-20261202/arch/graph-check/Check.csproj`.

`tools/GeometryMetaprogram/DIYTruss.py` now emits the complete part-0 data directly and no longer
invokes the fixed-terminal partition authoring stage. Existing terminal measurements remain
historical evidence. New UI text, style identifiers, default height, persistence policy,
existing saved owners and source assets are unchanged. Build, deployment, newly generated native
placement, near/far view and saved reload acceptance remain coordinated by the main/shared agent;
this record does not claim those checks passed.
