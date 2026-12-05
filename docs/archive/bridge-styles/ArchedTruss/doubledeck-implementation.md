# Arched truss two-deck implementation evidence

Historical experiment, superseded by the user's final asset inspection: this extended-hanger Pitt-only arrangement is no longer generated. ArchedTruss restores its original single-deck geometry. The requested two-deck combination is recorded separately in [ArchedTrussDouble](../ArchedTrussDouble/implementation.md). Measurements below describe only the retired experiment.

## Requested arrangement and measured obstruction

On 2026-11-21 the user explicitly requested two functional decks for `ArchedTruss`, in addition to the already updated straight `ArchedTrussHollow`. Both selected networks use reference planes 10 m apart. Original source palettes remain unchanged: Pitt is gold and Hollow is white. This record supersedes the earlier single-deck decision for the central arch, without introducing a duplicate style or a fabricated approach module.

The unchanged mod 142603 version 3 source is identified in [the original inspection](implementation.md). Source hanger lower ends share Y 21.0556640625; construction subtracts 21.5556640625 so the structural attachment lies 0.5 m below the lower network reference. The source includes centre-crossing bracing beginning at Y 30.13671875. Merely attaching an upper network at +10 m would place that roadway through existing overhead structure. A catalogue-only change therefore cannot implement this request.

## Offline structure adaptation

The entire arch, its chord shapes, cross-bracing and connectors translate upward by 10 m. The 42 side hanger groups with the measured common lower endpoint extend vertically between their unchanged lower interface and the translated upper joint. Each group's upper endpoint uses its own measured source height, preserving transverse and longitudinal sections. Source arch geometry and its rise are not uniformly scaled.

The two end portals and their overlaid post parts retain their original lower stations. Their post mapping reaches the full +10 m displacement at the measured lintel joint Y 34.6083984375; lintels above it translate rigidly. The measured portal parts are source connected-island indices 2, 3, 29–32 and 285–288 in [the retained source measurements](measurements.json). No new supports, trusses or faces are fabricated. The selected native networks supply their actual deck structure, lanes, ordinary supports and end connections.

LOD0 determines all part memberships; corresponding LOD1/2 representations inherit that map. Recorded origin arrays and per-face vertical differentials are embedded BBN data. Shared `RecordedSteelSpan` and `TowerFactory.Recorded` apply the ordinary width transform after the recorded vertical frame; normals/tangents use the composed differential. No runtime part inference is introduced. Native longitudinal normalization, original UVs/materials, LOD bias and shadow bias remain unchanged.

## Offline geometry checks

| LOD | Original and generated triangles | Generated attribute vertices | Maximum vertical frame edge residual | Upper-reference structural clearance within reference opening |
| --- | ---: | ---: | ---: | ---: |
| 0 | 26448 | 67016 | 1.9340174342019623e-6 m | 5.328950881958008 m |
| 1 | 14016 | 38364 | 1.9340174342019623e-6 m | 5.328950881958008 m |
| 2 | 3039 | 9069 | 2.6710331439971924e-6 m | 4.843501091003418 m |

Clearance is measured from the upper reference plane Y 10 over the open transverse interval X (-7.7181396484375, +7.7181396484375), against actual generated source triangles. Boundary-only contact with the side arch is excluded; it is not an interior traffic obstruction. This source-dimension result is not a universal clearance promise for arbitrary selected networks, crowns, vehicle types or widths. Native road composition and traffic acceptance remain separate. [Raw geometry results](doubledeck-geometry-check.json) and the [retained inspection script](doubledeck-space-check.py) give the tested scope; the script records its authoring workspace and local source paths and is not a runtime input.

Every original ordered source face remains once; splitting attribute vertices transports the different frame transforms without subdividing triangles. Coincident source seams have exactly zero generated Y discrepancy. [Six-LOD checks](doubledeck-offline-check.json) also cover reference/8/16/32/48 m widths, unchanged X/Z before width mapping, rigid translation of both complete high-detail side arches, unchanged hanger feet, affine frame transport and the existing Hollow recipe. All 25 regenerated Hollow payloads were byte-identical to their existing production files.

[Side/end views at every LOD](doubledeck-all-lod.png) were inspected. They are untextured geometry views, not native rendering. The original LOD2 already shortens/removes the lower portions of most hanger representations: for example its centre station's lowest source-derived construction Y was 21.8193359375 before this change. The corresponding reduced source faces remain; no near-detail substitution or invented far hanger was added. Its inherited mapping can extrapolate a coarse representation's vertical displacement to 10.094121932983398 m. This source-representation difference remains visible rather than being concealed by deleting or replacing the LOD.

## Integration and pending native acceptance

`ArchedTrussConstruction.AuxiliaryHeight` exposes immutable +10 m data, and the generator supplies its recorded frame arrays through the shared interface. Shared integration supplies two selected network clones and native auxiliary ownership/end-offset behavior. Source gold palette values, original textures and all mip dependencies are unchanged; no material baking or stylistic recoloring occurs. Original implementation files and overwritten data are backed up under `E:/unused`.

All geometric checks passed, but no game was launched or controlled. Two independently usable end-to-end traffic routes, selected-network surface positions, arbitrary-width appearance, near/far native rendering, cold loading, source/generated width allowance and saved-owner size still require actual samples and human acceptance. Compilation and auxiliary metadata alone do not establish those outcomes. The integration owner records numeric packing, build, deployment and shared end-connectivity checks separately.
