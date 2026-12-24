# Preview beam cross-section investigation

## Scope and current state

The requested display-only beam closure is specified in the preview specification. The common
preview draw path now constructs temporary end faces at the two outer presentation stations.
Deployment status is recorded separately below. Existing generated owners remain unchanged.

## Inspected native alternatives

The inspected Game.Net.GeometrySystem.CalculateEdgeGeometryJob uses StraightNodeEnd to select
CalculateStraightSegment for node curves; this flag is not a beam cap mesh selector. The local
extract is artifacts/burrard-node-shape-20261121/native/NcGeometrySystem.cs, lines 1949 onward.
The inspected native Elevated Bottom Piece 2 - Edge Ending has actual bounds $Y=-10$ to -1 metres,
five vertices and nine indices in selected-native-sections.json in that audit's shared directory.
It is a transition wall and cannot be substituted for the thin selected-road presentation cut.

## Captured input and remaining work

The retained Olympic request capture in artifacts/olympic-preview-course-20261123 contains the
actual packed endpoint mesh and bindings. Mesh 1 has 1,606 vertices. Its Side pieces combine the
beam edge with independent railing profiles; a blanket Side-layer cap would include those rails.
The running surface is approximately $Y=-0.200001$ metres and its central Bottom is $Y=-2$ metres;
the outer bottom has a stepped bevel. These are this selected input's measurements, not universal
runtime constants. The two rail loops per side are separate from the beam outline.

Direct use of the packed coordinates would be incorrect. The executable replay calls the actual
production MovableCompositionDeformation with the capture's matrices, synchronization groups and
selectors. In evaluated coordinates, the left and right beam chains end at $X=-1.25$ and +1.25 m.
The median's horizontal top and bottom extend from -1.5 to +1.5 m, overlapping each neighbor by
0.25 m. Merging coincident cut lines at their existing endpoints closes the beam without inventing
a connection across a void. The standalone inspection produced a 26-point beam outline and four
separate rail contours, all closed. Source coordinate quantization is handled by a 0.0001 m weld
tolerance at the presentation plane; this is not a part-selection height or size threshold.

## Implemented boundary and rendering

BridgePreviewScene requests caps only on the first and last existing native node draw. No nodes
or edges are added. BridgePreviewDrawList.BeamCaps excludes Overhead sections using native piece
provenance, evaluates actual road vertices, and passes cut edges to BridgePreviewBeamProfile.
That helper splits coincident edges at existing endpoints, selects closed contours owning both
road Surface and Bottom contributions, retains contained void contours, and triangulates only
their interior vertical intervals. Independent railing loops are excluded. Open sheets have no
solid interior. The implementation does not cap arbitrary bridge structure or fill arch openings.

Each interval uses its actual lower boundary's material and transverse atlas coordinates. Its
native longitudinal texture rate is redirected onto cut height through composition matrices;
the new face starts its own longitudinal phase at its lowest point. The inspected road's rate
is 0.03125 per metre. The original network Material, textures and keywords are reused directly.
The cap keeps native packed normal/tangent inputs: the captured downward normal is (0,-32767)
and the positive-X tangent bit pattern is 0x3fff. No shader or texture is generated. The cap is
still rendered through native composition deformation, not an object mesh bound to an incompatible
network material. Ordinary material refresh retains the same material identity.

Meshes are private draw resources, disposed before the existing resource owner. Bounds include
actual cap vertices in the camera basis. No cap enters the generated prefab, owner dependencies,
save or export. The current preview uses its existing highest-detail mesh path; persisted LOD
resources are unchanged. Other native road/material protocols and in-game pixels are not certified
by this captured-input replay.

## Automated evidence and limits

tools/PreviewBeamCapCheck reads the real captured raw streams and compiles production deformation
and profile code. Both endpoint captures produce 21 strips and 42 triangles; measured areas are
38.06239 and 38.062386 square metres. Each run passes 674 checks covering cut coordinates, endpoint
station, both outward-normal orientations, native vertical UV density, an asymmetric synthetic
beam with an internal void, a separate railing contour and an open median fixture. The latter
fixtures are synthetic topology tests, not additional captured-road acceptance.

The retained artifacts are preview-beam-cap-contour-20261123.json,
preview-beam-cap-end-20261123.json and preview-beam-cap-union-20261123.json under artifacts/.
The production build log is preview-beam-cap-build-20261123.log. Native GPU rendering, other
selected-road appearances, repeated UI selection and human visual acceptance remain pending.

## Build and installation

The Release build completed successfully with existing compiler warnings. Embedded numerical
resource verification covered 2,206 resources; prepared-material and portable-path checks passed.
LocalizationCheck passed all 12 supported languages, formatting, identity and preview-state cases.
No user-visible strings or UI controls were added. Focused diff whitespace checks passed; the
whole working tree retains unrelated pre-existing trailing-blank-line findings.

After confirming Cities2 was absent, the DLL and PDB were backed up and installed to the active
cached mod directory 160320_24. Backup originals are in
backups/preview-beam-caps-20261123-installed. The installed DLL SHA-256 is
C8C55B4F1CC7DB02952AC1E19F027E9EB82AFC066EE6538EDB78CFA90E4F4367.
The verified deployment record is artifacts/preview-beam-cap-deployment-20261123.json.
No game or launcher was started or closed, and no generated owner was rewritten or removed.
Installation is not native-rendering or human visual acceptance.
