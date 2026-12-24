# Burrard approach source and implementation record

## Source and scope

The installed source is **DIY Truss Bridge Kit**, Paradox Mods `136135`, installed version `2`, inspected on 2026-11-21. The package SHA-256, every reached resource, native Surface/VT references and implicit MidMips memberships are retained in [source-closure.json](source-closure.json). The original official-title evidence is retained in `artifacts/diy-truss-20261121/official-mod-details.json`.

`TrussBridgeLower` is a separate authored under-deck steel module. `TrussBridgeLower4PercentSlope` references the same render mesh with an authored four-percent pose; it is not a second geometry style. `TrussBridgePier` is the kit's separately authored support. The new stable style is `DIYTrussApproach`, displayed as Burrard Street Approach Bridge. The native network supplies variable longitudinal length and slope, so the two static placement presets do not create redundant styles.

## Measured assembly

The [source projections](source-projections.png) and [reproduction results](reproducibility.json) accompany this measurement record.

The unrotated render frame has transverse X, vertical Y and longitudinal Z. The steel module spans $Z=-28.75\ldots 28.75$ m, inner side-frame contacts $X=-9\ldots 9$ m, outer steel $X=-9.60009765625\ldots 9.60009765625$ m and $Y=0\ldots 7.5$ m. Construction now subtracts 6.5 m: the user-requested relative road lowering is folded offline into all three steel LODs as a cumulative 1.0 m structural rise. The selected native road and section placement datum remain unchanged; the steel top therefore lies 1.0 m above the selected elevated road lower height. The [bearing incident](bearing-clearance.md) records the original incorrect alignment and measured repair.

The pier bearing pads reach $Y=42$ m and retain their source $X=9\ldots 10$ m and mirrored positions. Aligning those pads with the lower truss underside records a pier origin of -48.5 m in the same adjusted construction frame. Its native placement receives the same selected-road lower-height offset as the steel section. Its two tapered columns and haunches translate rigidly with half the road-width change. Original central joining-panel corners on the centre axis remain centred, while their side interfaces follow those columns. Original steel side frames translate rigidly; the spanning crossframes adapt across their measured inner contact span. Each source triangle and corner attribute survives. Per-face derivative data supplies the corresponding normal/tangent frame without runtime part identification.

The native source poses and the reference-frame alignment are distinct: the independently placeable kit parts contain no operational road. This is an explicitly measured assembly recipe, not a claim that a source NetworkPrefab already exists.

| Unique render part | LOD0 triangles | LOD1 triangles | LOD2 triangles |
| --- | ---: | ---: | ---: |
| Under-deck steel | 3756 | 2478 | 1314 |
| Pier | 328 | 328 | 108 |

These counts exclude the player's selected road and support multiplicity. A single isolated course with two end piers has 4412/3134/1530 structural triangles. A repeated straight same-style chain may share internal piers through the native conditional `EdgeEndsOrNode` rule; intersections and independently constructed different styles are not unconditional deduplication cases. No source LOD, authored bias or shadow bias is removed or calibrated.

## Native generation and appearance

The ordinary bridge course uses a preferred 57.5 m segment length, no fixed sequence and no exact-length gate. The lower steel is an edge composition piece with height range -6.5..1.0 m. Piers remain upright road-relative native objects. Their structural collision identity and underwater permission follow the existing measured support route. The selected native road supplies its lanes, sidewalk layout, lights, road appearance, fees and unlock gate; this structural kit has no fabricated road sheet or sidewalk paving.

The original lower-truss palette is RGBA `(0.3283,0.45227,0.49,1)` and two zero vectors. Network conversion consumes that exact authored palette through the common native-preserving material path. The pier retains original object Surfaces, ColorProperties and EmissiveProperties. No tint or replacement pixels are introduced. All structural resources resolve within mod136135; the two external native UI category references are not dependencies of the final generated structural recipe.

## Verification and limits

[Source measurements](source-measurements.json) retain source hashes, all-LOD bounds, counts and affine residuals. [Geometry verification](geometry-verification.json) records 30 width/contact/source-corner cases and 144 main-span endpoint frame cases. Approach widths0,8,18,32,64 m preserve original coincident contacts with zero separation and retain Y/Z and rigid side sections. These are offline development assertions, not runtime rejection gates.

Reproduce the approach recipe with `tools/GeometryMetaprogram/DIYTrussApproach.py <installed-cok> <Cities2_Data> <output> --report <report.json>`. `DIYTrussApproachCheck.py <repository> <decoded-source-directory> <report.json>` verifies all original source corners and actual generated coordinates. The source-directory NPZ files are produced by the existing native PipelinePlugin reader; they are authoring evidence, not release dependencies.

Build, native placement, shipping collision, sloping bearing contact, repeated/shared support behavior, preview/placed appearance, native near/far selection, complete-owner bytes and cold-load acceptance are separate checks. No agent launched or closed the game. Existing generated owners are not rewritten by this recipe change; they require explicit regeneration to use new geometry. Original source files remain unchanged.

## Road-relative height adjustment verification

The December 2026 adjustment changes only this style's six `Origins` resources and the steel height-range parameters. The follow-up adds another 0.5 m, so every structural vertex rises exactly 1.0 m cumulatively at all LODs; X/Z, topology, width coefficients, source corner attributes and source bearing overlap remain unchanged. Preview and permanent generation consume the same resources with the original `LowerHeight` placement expression. The road is not translated.

The native `TrussBridgePier` source is shared with the generic arched-truss styles, but their construction consumes independent `Types_ArchedTrussHollow_Pier_*` resources. No shared source mesh or generic resource is changed. Evidence is retained in `artifacts/deck-height-followup-20261202/burrard-approach/geometry-verification.json`. Prior clearance/source reports describe the earlier frame; current in-game preview, native placement and cold-load acceptance remain pending.
