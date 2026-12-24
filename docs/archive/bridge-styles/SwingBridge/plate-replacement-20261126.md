# SwingBridge plate replacement

## Scope and source

The user requested a plate with thickness instead of the deep selected-road beams added
by the preceding underside repair. This implementation changes SwingBridge only and
retains the operator-house signed vertex displacement from that repair. Existing saved
owners are not rewritten.

The inspected real owner is `b84d3f011-20d3-4880-802c-b9cb5e3add8a`, exported on
2026-11-26 at 12:50:19 UTC with selected-road identifier
`266a780e1fba364ff0f2338a893f91f4`. Its three native Geometry files were decoded with
the installed game's PipelinePlugin. The road body has 2,852 triangles per LOD,
including a combined Bottom/Side material batch. The outer fascia reaches $X=\pm 11.75$ m;
the running surface reaches ±11.25 m. The previous underside reaches $Y=-1.74$ m.

The plate datum, -0.4411215186 m, comes from the lowest original Swing sleeper in the
closed road frame. It is not a Lift02 dimension. At the inspected running-surface
height of approximately 0.06 m, the plate is approximately 0.5011 m thick.

## Implementation

`SwingBridgeRoadUnderlay.Prepare` replaces the deep underside before the existing
`MovableRoadPreparation` material conversion and bone binding. The straight moving
span's interior native body section supplies the new plate footprint and its two
terminal sections. Original upper surfaces remain the top. Bottom/Side faces above
the plate datum remain, including the native fascia and independent railings. Original
terminal faces covered by the new closure are clipped away to avoid overlapping caps.

New faces retain their corresponding selected-road structural Surface and occurrence.
The original cross-section and longitudinal UV gradients supply the new horizontal and
vertical coordinates. Tangent handedness follows those gradients and the outward face
normal. No source atlas is enlarged, no texture is baked, and no new shader or separate
preview-only mesh path is introduced. The existing conversion, native moving-deck bone 3,
LOD assembly and owner persistence path consume the resulting triangles.

The section uses the existing 0.1 mm weld precision before interval subdivision.
The construction preserves source-coordinate precision elsewhere. An input with no
solid native body footprint retains its input geometry; it does not acquire a fabricated slab.

## Verification and limits

The managed replay executes the production plate helper and profile builder against
the decoded real owner's three LOD road meshes. Lightweight metadata holders replace
Unity prefab allocation; this is not a native generation, shader upload or game test.
The combined material batch is represented as the body layer in this replay. Both
native Bottom and Side follow the same retained-above-datum clipping branch; independent
rail-only profile loops remain outside the selected body contour.

| Result | Each of LOD0, LOD1 and LOD2 |
| --- | --- |
| Input / resulting road triangles | 2,852 / 2,970 |
| New floor triangles | 58 |
| Floor width / length | 23.097758 m / 160.80002 m |
| Floor area | 3,714.119948 m² |
| New terminal closure area, each end | 10.58830963 m² |
| Lowest resulting road-body Y | -0.44112152 m |
| Finite channels and positive triangle areas | Passed |
| Floor outward winding and full rectangular coverage | Passed |
| Maximum managed four-channel UV-gradient discrepancy | 0.0008784 per metre |

The UV discrepancy includes float reconstruction and small source seams; it is not
a claim of bit-identical derivatives or final GPU sampling equivalence. The evidence
covers this one real selected width at three LODs, not every road or width. New native
creation, visual appearance, moving poses and cold loading remain human acceptance
items. Updating the DLL does not replace the previous owner's stored geometry.

## Rejected candidates and delivery

Directly copying Lift02's sleeper-provenance construction was rejected: Swing has no
corresponding measured UV-domain resources, so that route would retain stretched atlas
coordinates. The measured source has 126 actual sleepers at each of LOD0/1; an earlier
count of 127 included the rotating bearing and was corrected. LOD2 has no sleeper mesh.
Those unused candidates are retained only in this round's backup directory.

The first terminal-contour candidate also failed actual-owner replay because native
connection ends contain open and overlapping boundaries. It was not installed. The
final plate uses the interior uniform section rather than trying to close that endpoint
graph. A later replay found microscopic duplicate strips at quantized section seams;
canonicalizing the existing weld precision removed them before final construction.

Evidence is under `artifacts/swing-slab-20261126/`, including `plate-replay.json`,
build/localization logs and the replay archive. Source backups are under
`backups/swing-slab-20261126/`. Final installation identity is recorded in the delivery
manifest in that evidence directory. No healthy owner is deleted or migrated.

Release compilation completed with no errors. The embedded-resource, 21 pinned shared
source, prepared-material, 12-language and runtime-localization checks passed. Installation
at 22:21:43 +08:00 followed an explicit zero Cities2 process count. Original DLL/PDB files
were backed up in `backups/swing-slab-20261126-installed/`; both installed hashes matched
the Release output:

- DLL SHA-256: `058C4D4A6906D4C884DA49A156757879EAAD4382EA34E5064C39E8640F8EE6F9`
- PDB SHA-256: `221F430C9F6C4077B8FFBEA55C1E19AA260836FD2C36A974A3D20279F6299E6B`

No game was started or closed by the agent. The installation does not establish the
pending native acceptance above.

Replay source snapshots, input/output geometry and the managed harness are retained in
`plate-replay-evidence.zip`. Automatic approval review rejected removal of this round's
`artifacts/swing-slab-20261126/work` directory with `blocked by policy`. No retry or
alternate deletion method was attempted; the directory remains. This does not affect
the completed installation or the retained source and installed-file backups.

## Road-surface appearance correction, 2026-11-28

The preceding implementation and delivery are historical results. A subsequent
inspection found that the profile's lower-contour source also supplied the new
plate and terminal faces' material and UV provenance. That could select the native
structural underside instead of the selected road's running surface.

`SwingBridgeRoadUnderlay` now retains the same contour geometry but selects an
appearance donor from nonvertical Surface edges: nearest transverse interval first,
then highest edge. Material, occurrence, source-triangle identity and UV origin and
gradients follow that donor. Where no Surface edge exists, the original contour
source remains the fallback. This changes neither plate thickness nor closure
positions and introduces no separate material slot.

The captured-geometry replay in
`artifacts/swing-slab-20261126/road-surface-replay.json` produced 2,970 triangles
at each of three LODs, including 58 floor triangles, with no changed position
components relative to the previous replay output. All floor donors passed the
replay's non-bottom-slot check. Its slot-to-role metadata is a lightweight stub,
not captured native composition flags; these results establish geometry preservation
and donor selection under that mapping, not native material or texture acceptance.
In particular, the additional 36 triangles in the 260-triangle paint fixture were
decal-volume faces incorrectly classified as Surface by that stub. That fixture is
a misclassification negative control, not evidence of low running-surface paving.

`SwingBridgeGenerator` separately supplies the original road's upward Surface
triangles, before adding the plate, to `MovablePaintDeck` with
`boundToReceivers: true`. The original occurrence flags select these receivers;
new plate faces and separately stored lane decals are not receiver candidates.
See the [decal-depth investigation](decal-depth-20261128.md) for the shared
projection correction, production verification and delivery identity. Native visual
acceptance of the new owner's underside material, intact markings and closures
remains pending; these offline results do not establish the screenshot defect as
missing geometry or modify existing owners.

The initial depth clipping subsequently caused a confirmed top-marking regression.
The corrected generator also collects each LOD's actual emitted floor triangles
and transforms them by the same pose into `projectionStops`. Their purpose is to
exclude the underside while retaining native top-marking depth-fade strength,
not to preserve the initial projection upper boundary. The replay collected all
58 emitted floor triangles at each LOD; exporting this collection left the replay's
geometry, materials and UV output byte-identical. The linked investigation records
the native fade diagnosis, replacement algorithm and pending visual acceptance.
