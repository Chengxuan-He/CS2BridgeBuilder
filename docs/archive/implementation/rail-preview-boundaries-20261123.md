# Rail preview beam closures and lane boundaries

## Scope

The shared preview path closes the actual beam contour for every network type,
including railways, and cuts private lane triangles at the same longitudinal
presentation stations as the visible deck. No bridge-name or road-name selection,
new network node, longer deck, saved-owner mutation or export change is involved.
The preview specification and contract record these requirements.

## Evidence and implementation

The first capture, `d1b8a0aa54ce4461bc28fce767ac4268`, is **DIYTrussApproach**
with BXP Quad Train Track, not the bridge in the reported main-span screenshot.
Its retained input is `artifacts/rail-preview-20261123`. Its beam contour has
railing loops attached to the curb. Requiring degree two for the entire connected
component incorrectly discarded the real closed beam. The shared profile helper
now walks bounded planar faces, retaining faces that contain actual Surface and
Bottom boundaries. Attached railing faces are excluded; existing void and median
handling remains. Both ends produce 31 strips (62 triangles), approximately
43.71275 square metres, using the original network material and UV density.

The second capture, `3098861252854cd3b71ad8bea1232d16`, is confirmed **DIYTruss**
with the same selected rail network. Its input is retained in
`artifacts/rail-preview-20261123/truss-actual`; source owner is
`tmp53737083-bdcb-434b-9440-0364793a0cc7`. Both real end contours produce
37 strips (74 triangles). Native node lane geometry extends approximately
4.56 metres outside each displayed end: rails occupy [-4.56, 4.56] at the start
and [55.09, 64.21] at the end, while the displayed deck ends at 0 and 59.649902 m.

`BridgePreviewLaneCut` intersects private lane triangles with these two actual
presentation planes. Intersection positions are evaluated through the existing
native lane deformation implementation; source vertex channels are interpolated
with `RecordedVertexChannels`. The native curve, material, tiling, UV phase and
draw bindings remain unchanged. No transverse or height clip removes legitimate
overhead lines. Decal projection volumes retain their native receiver behavior.
Private cut meshes share the existing preview-owned disposal lifetime. Expanded
shader bounds are retained on mesh and submesh descriptors.

## Verification and limits

`PreviewBeamCapCheck` uses actual captured composition matrices and packed mesh
data. DIYTruss passes 1,187 assertions per end, including actual end station,
profile coordinates, UV density and normal direction; the Olympic road regression
passes 675 assertions and retains 21 strips. Attached railing, closed void and
open median fixtures pass. These assertions are numerical, not visual acceptance.

`PreviewLaneBoundaryCheck` runs the production clipper and lane deformation over
captured rail/sleeper meshes. The capture does not contain CurveMatrix: straight
curves are reconstructed from the exact native bounds producer, native transform
and direction fractions. This limitation is explicit in the JSON reports.
DIYTruss passes 395,093 checks and removes its two measured outward lane halves.
The Approach control remains inside its displayed domain without triangle loss.
Float, half and byte-channel preservation/interpolation checks pass. The complete
runtime shader appearance still requires in-game visual confirmation after install.

Runtime localization checks pass; no UI strings were added. Full-tree diff checks
report pre-existing trailing blank lines outside this change. Build and installation
status are recorded in the task artifacts after the final build completes.

Release build passed with zero compilation errors; serialized material checks and
portable release-path checks passed. All 12 language catalogs and UI runtime checks
passed. Candidate DLL SHA-256 is
`36E2396A02C787AD2DD8E1C6147146453695918BA755009E3B3C75EFD0A20E05`.

After confirming Cities2 was no longer running, the original installed DLL/PDB
were backed up to `backups/rail-preview-20261123-installed`. The candidate DLL/PDB
were installed into `.cache/Mods/pdx_mods/160320_24` and both destination hashes
matched the build. Full paths and old/new hashes are retained in
`artifacts/rail-preview-20261123/deployment.json`. No game was started or closed
by the agent. Visual acceptance of the installed result remains outstanding.

Cleanup of the newly created lane-check `bin`/`obj` and an accidental duplicate
Approach capture directory `artifacts/rail-preview-20261123/truss` was rejected by
automatic approval policy. They remain; `truss` is not the actual main-span sample.
Use only `truss-actual` for the confirmed DIYTruss evidence.
