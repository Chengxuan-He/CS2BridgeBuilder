# Gameplay repair: aligned truss bays and lower-bearing piers

The later [shared node pier repair](shared-node-pier.md) replaces the EdgeEndsOrNode support placement described below for Hollow and Double. Geometry, original materials and the lower bearing datum remain unchanged.

## Reported faults and native composition

The user's 2026-11-21 placed samples show the combined arch laterally displaced from its roads and both Hollow and Double using ordinary selected-road pillars attached to the upper deck. Subsequent clarification requires matching upper and lower truss bay density. Original single `ArchedTruss` remains unchanged.

Shared native inspection identified sequential overhead-section width accumulation in `CalculateCompositionPieceOffsets`: the original two independent sections were composed laterally, despite coincident offline origins. The shared repair combines both measured structural pieces into one centered section, with its maximum width rather than their sum. Offline overlay alone had not represented this native placement operation. Shared integration retains native source-section requirements, both distinct material/LOD chains and the selected road's actual composition.

## Matched bay recipe

The original Pitt arch has 21 internal hanger stations. Their measured centres, including zero, run from -63.57568359375 to +63.57568359375 m. The two actual portal centres are -70.197265625 and +70.197265625 m, obtained from their measured bounds rather than extrapolating a rounded pitch. These 23 stations define 22 corresponding bays; the slightly longer terminal bays are preserved.

The source Hollow module has eight bays on a 7.125 m post-centre pitch, with half-metre posts and terminal centres at +/-28.5 m. The former one-module stretch over the arch length produced only eight bays. The replacement uses the actual left terminal two-bay cell, nine central two-bay cells, and the actual right terminal two-bay cell. It preserves source terminal geometry. Each resulting post centre matches the corresponding Pitt hanger/portal station. Post regions retain their +/-0.25 m longitudinal half-thickness; the intervening diagonal/chord regions map between these measured post faces. No additional native network nodes or intermediate piers are introduced.

Necessary offline interface cuts retain each corner's original source triangle and barycentric weights. Source channels are interpolated through the existing recorded factory, with explicit face provenance, ordered indices and complete per-corner Y/Z frame transforms. Width coefficients are transported into this resulting frame; runtime performs no clipping or part identification. Original half-metre upper/lower chord height, transverse member sections, source palettes and VT dependencies remain unchanged. The generated lower truss ends are +/-70.447265625 m, preserving original terminal half-thickness; Pitt retains its larger original outer portal envelope. Both pieces use Pitt's measured 141.3125 m native reference span.

| Lower truss representation | Source eight-bay triangles | Generated 22-bay triangles |
| --- | ---: | ---: |
| LOD0 | 3356 | 11360 |
| LOD1 | 2150 | 10407 |
| LOD2 | 1078 | 8185 |

Counts include source-derived repetition and the interface cuts needed to keep post sections rigid, particularly in merged far representations. They exclude the unchanged arch, selected roads and piers; they are not a performance acceptance claim. No LOD is omitted or replaced with near geometry. The inherited shortened Pitt far hangers remain unchanged.

[Bay measurements](bay-measurements.json), [all-LOD frame checks](geometry-check.json) and the inspected [all-LOD overlay](aligned-bays.png) retain actual output. Maximum source-to-generated frame edge residual is 6.44288957118988e-6 m. `tools/GeometryMetaprogram/ArchedTrussDouble.py NUMBERS ARCH_MEASUREMENTS OUTPUT` reproduces the immutable arrays.

[Source-channel verification](source-frame-check.json) re-decodes the installed original geometry and verifies every output face's original triangle provenance, barycentric sums, composed frames and unchanged Y/Z at five widths. Reproduce it with `ArchedTrussDoubleCheck.py ARCHIVE GAME_DATA NUMBERS EVIDENCE`.

## Actual pier source and bearing

`TrussBridgePier` comes from **DIY Truss Bridge Kit**, mod 136135 version 2, not mod 142603. Both `ArchedTrussHollow` and `ArchedTrussDouble` therefore declare ordered sources `[142603,136135]`. Original single Pitt retains `[142603]`. The already measured support in [Burrard approach evidence](../DIYTrussApproach/implementation.md) supplies the exact pier geometry and original object appearance; no other bridge's pillar shape is substituted.

The pier source bearing top is Y 42 m. Its new immutable origin subtracts 53 m, aligning that top with the lower truss underside Y -11 relative to the upper-primary road. This is a rigid translation of the complete source pier; its tapered columns and native width mapping are unchanged. LOD0/1 have 328 triangles each and bounds Y -53..-11. LOD2 has 108 triangles and preserves its original coarse top discrepancy, reaching -10.958984375. Original object Surfaces, instance palette and LOD biases remain, without network material conversion or recoloring.

`ArchedTrussPier.CreateAsync` creates an independently owned native object/render graph, without loading the source StaticObjectPrefab. Shared integration replaces actual elevated pillar-role entries while preserving unrelated outside-connection objects, uses native shared-end placement, and suppresses duplicate auxiliary pillars. The structure remains owned by the upper primary network, while its physical support contacts the lower level; graph ownership is distinct from the contact datum.

[Verified consumed render closure and pier comparison](pier-source-closure.json) retain 31 nodes/44 edges for both 142603 structures and 16 nodes/21 edges for the 136135 pier. Every referenced archived payload hash was rechecked against the installed archives, including all LOD Surfaces, VT carriers and MidMips. Existing icon/category evidence remains in the source records; unconsumed authoring UI categories are not runtime dependencies. The pier's 18 non-origin recipe arrays are unchanged; all three origin arrays equal the measured previous pier with exactly one binary32 -3.5 m translation. `ArchedTrussPier.py APPROACH_NUMBERS OUTPUT` reproduces these arrays and the same recorded terrain fields.

## Acceptance boundary

Offline geometry, source closure and native-code review do not establish the reported placement fault is visually repaired. Shared integration owns numeric packing, compilation and deployment. Human regeneration/placement must check both styles' actual lower-bearing piers, centered arch, matched bay spacing, near/far appearance, slope/shared-node placement, independent traffic on both roads and saved-load behavior. Existing generated owners are not silently rewritten. No game was started, closed or controlled by this work.
