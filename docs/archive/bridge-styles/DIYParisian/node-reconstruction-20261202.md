# Parisian shared-node reconstruction and second relative deck adjustment

## Scope and source

This record applies to the 2026-12-02 candidate. It supersedes the previous
fixed-reservation construction for newly generated Parisian bridges only.
Existing saved owners and installed source assets were not changed.

The installed source remains mod 135754 revision 4, `EuroArchBridgeLong`.
[The original source record](implementation.md) identifies its archive and native
LOD geometry. The original slab is source Y = 20. The construction datum is now
Y = 19, giving a cumulative 1 m road-to-structure lowering. Every structural LOD
contains that datum offline. The selected native road and its LowerHeight
placement remain unchanged. Arch HeightRange is [-6.891249179840088, 1].

## Node representation

The user clarified that the roads were connected and authorized removal of the
fixed region and reconstruction of the nodes. The previous meshless RoadNode
object reserved 2.23291015625 m on each side through FixedNodeSize. The native
GetFixedNodeOffset implementation shortens geometric domains; it does not split
or create entity nodes. The old captured three-node/two-edge fixture demonstrated
joined half-piers, but that evidence does not verify the new representation.

New output has one ordinary NetSubObjects Node definition containing both
original asymmetric rigid half-piers and their complete three-LOD ownership.
There is no NetObject, FixedNodeSize reservation or per-edge half-pier object.
Native node ownership instantiates this definition once per actual node. The
native Node position/rotation controls the complete pier. Native road sections,
rounded ends, aggregate and traffic definitions remain selected-road owned.

The measured source halves are translated about their original repeat plane.
Their Y/Z sections are not stretched. Their shared plane is Z = 0; inward cut
planes are Z = +/-2.23291015625. The positive source relief retains its original
0.0087890625 m asymmetry. The deforming arch occupies the full native edge domain
and enters the closed rigid pier. No additional entity nodes are introduced.

Each half originally had an open measured clipping contour at the arch interface.
The reconstruction closes exactly that contour, not a bounding rectangle or the
bridge opening. Each of six LOD/half contours is one closed loop. Offline ear
clipping removes only collinear boundary stations with the same width mapping.
The opposite authored end-wall face supplies its existing material, inward normal
and planar UV mapping; affine UV continuation preserves its physical density.
All pre-existing source faces remain, and the source assets are untouched.

At terminal nodes the complete pier extends 2.23291015625 m outward compared with
the former half-pier. Both outward and inward contours are closed. The rectangular pier corners can visibly extend beyond the curved road edge;
containment in the new native rounded-terminal footprint has not been executed
and is not claimed. Actual native terminal rendering,
including narrow roads, remains part of runtime acceptance.

## Recorded checks

[The final replay](../../../../artifacts/deck-height-followup-20261202/parisian/source-check-final/verification.json)
records exact regenerated numerical-resource comparison and these checks:

- All 1652 / 1652 / 696 original source faces remain at LOD0 / LOD1 / LOD2.
- Final output triangle counts are 1924 / 1924 / 930. These include original
  partition subdivisions and 20 / 20 / 58 new cut-closure triangles.
- All nine original geometry domains reconstruct the source within 4e-6 m.
- All six cut boundaries close geometrically, including collinear source splits.
- Widths -8, 0, 10, 20.03125, 32 and 64 preserve rigid pier Y/Z and repeat position.
- 54 indexed-geometry overlap cases cover lengths 16, 45.9853515625 and 80,
  slopes -0.2, 0 and +0.2, both ends and all three LODs.
- Maximum relative planar UV-density error is 0.0017229514 after float32 recipe
  quantization. No new surface, texture, shader or material lookup was introduced.

[Native decoded cap normals](../../../../artifacts/deck-height-followup-20261202/parisian/cap-native-normals.json)
confirm the selected donor corners point toward the corresponding cut exterior:
exact +/-Z at LOD0/1 and normal-dot-target >= 0.99999988 at LOD2.

The initial height-only checks and old fixed-node captures remain in the evidence
directory for diagnosis; they are not acceptance of this reconstructed node path.

## Reproduction and acceptance limits

Run `tools/GeometryMetaprogram/DIYParisianCheck.py` with the explicit installed
archive path, Cities2_Data path and an evidence directory. It regenerates every
numeric recipe, compares its bytes with the integrated resources, extracts the
original native LODs and executes DIYParisianNodeCheck. The final evidence contains
source-native files and geometry metadata, so the indexed geometry checks can be
rerun independently. DIYParisianNode.py is the reproducible cut/centering author.

The isolated ParisianFreeNodeProbe is retained with the evidence. Its Unity
2022.3.62f2 invocation failed before executing Game code because the editor had no
valid license. The retained free-node.log records that failure. No claim of a
successful zero-fixed-region native job run is made. The source/IL ownership audit
and offline overlap checks do not replace live preview, terminal connections,
placement, traffic, collision or save/cold-load acceptance. Shared integration
owns build, packaging and installation. No game was started or closed.

No UI text or localization changed, and no new persistence format or runtime
platform dependency was introduced. The original before files, diagnostic scripts
and isolated Unity project are retained under the cleanup manifest's E:/unused
path with per-file hash verification; no files were deleted.

