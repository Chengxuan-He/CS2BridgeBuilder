# Burrard native node geometry follow-up

## Scope and result

This 2026-11-21 controlled native probe follows the reopened
[endpoint collision investigation](endpoint-collision.md). It does not establish
the actual gameplay error producer and does not authorize a production change.
The installed `Game.dll` SHA-256 is
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.

Unlike the earlier edge-only fixture, this probe invokes the actual private
`Game.Net.GeometrySystem.CalculateEdgeGeometryJob`, `FinishEdgeGeometryJob`, and
both iterations of `CalculateNodeGeometryJob`, followed by
`Game.Rendering.BatchDataHelpers.CalculateNodeParameters`. Both prefab inputs
declare native Road intersection and merge layers. Omitting those layers makes
the native implementation ignore the neighboring road; that incomplete control
produced zero cuts and cannot establish that native node offsets never reserve
space at a connected bridge boundary.

The completed Road-layer run contains 18 input cases, 36 evaluated edges and 72
node parameter records. All recorded matrix values are finite. For the flat
59.64990234375 m reference case, approximate shared-boundary cut distances are:

| Requested node offset, m | Bridge edge end cut, m | Plain edge start cut, m |
| ---: | ---: | ---: |
| 0 | 0.63612 | 0.63612 |
| 4.56026459 | 4.56026 | 4.56026 |
| 5.340149 | 5.34015 | 5.34015 |

Unconnected outer endpoints remain at zero cut in these cases. The text dumper
uses the inspected Mono default numeric conversion, so displayed decimals are
rounded observations, not binary32 identity assertions. The input C# retains the
literal values used for execution.

## Inputs and evidence limits

The controlled graph has three nodes and two collinear edges of equal horizontal
length, with distinct bridge and ordinary-road prefab identities. Inputs cover
lengths 59.64990234375 and 80 m, slopes 0, 0.003 and 0.2, and the three offsets above.
The bridge edge uses the saved owner's width 23.7998046875 m and maximum height
11.04638671875 m. The ordinary edge and node composition widths are 22.5 m.
The ordinary-road height range [-2, 4.5] m is explicitly synthetic; it is not a
captured live connecting-road composition. All node compositions use Node and
Elevated flags, edge compositions use Edge and Elevated, and HasSurface is set.

NodeGeometry initialization is supplied manually. Lane, crosswalk and composition
piece buffers are empty. The fixture does not execute the complete native
registration, node alignment, terrain flattening, final intersection geometry,
object lifecycle or validation pipeline. It does not reproduce actual Hidden,
Temp or Owner identities. It therefore demonstrates a native offset mechanism,
not its sufficiency for the reported connection failure.

`NetDividerPiece.m_PreserveShape` is another investigated representation, not an
implemented repair. Native node rendering uses composition matrices 6 and 7,
constructed from node-boundary positions and tangent-directed curves. Their
origin is not generally the raw Node position. Replacing portal objects with
network pieces would additionally require measured pose/contact and meaningful
shipping-clearance checks; aggregate node bounds must not seal an actual opening.

All 18 cases completed and the report stream closed. Unity then crashed during
MonoManager teardown. Two earlier setup attempts exposed a missing Burst package
and an incorrect reflected allocator constructor; their logs are retained. This
is not a clean end-to-end harness pass. No game was launched or closed, no installed
asset changed, and no generator or numerical recipe changed as a result.

## Reproduction artifacts

[Retained artifacts](../../../../artifacts/burrard-gameplay-repair-20261121/trusskit/)
contain the exact executed `BurrardNodeProbe.cs`, input/output builder and parser,
Unity package manifest, complete report, summary JSON, zero-layer control and all
attempt logs. Run the C# editor method `BurrardNodeProbe.Run` in an isolated Unity
2022.3.62f2 project with `-gameManaged`, `-fixtureReport`, and `-slopeLimit 0.2`.
The manifest references the installed Burst 1.8.23 package. The builder records
the original task directory layout; copy it into an equivalent isolated work
directory or use the retained C# directly. Do not restore a retired whole task
environment or share writable Unity Library, logs or outputs with another agent.
