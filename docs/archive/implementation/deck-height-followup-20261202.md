# Additional deck-height adjustment and Parisian node reconstruction

## Implemented scope

Olympic, Parisian, Burrard Approach and Fourth Street receive a second offline
0.5 m structure-origin rise. The road is consequently 1 m lower relative to the
original structure. Native road elevation and connections are unchanged; no
runtime correction offset was added. Final height ranges are Olympic
[-11.000045776367188, 1], Parisian [-6.891249179840088, 1], Approach [-6.5, 1]
and Fourth Street [-13.000244140625, 1].

The user confirmed that Parisian roads were connected and explicitly requested
removal of the fixed road-node region. The former 2.23291015625 m reservation
on each side explained the separated edge handles; captured adjacent half-piers
did not demonstrate a geometric gap. The new representation removes the empty
FixedNodeSize carrier and edge-attached half-piers. One ordinary native Node
subobject now carries both asymmetric source halves with all three LODs.
The six actual exposed source cuts are closed offline using source-derived UVs.
The arch remains an edge piece, with no structural arch mesh in the node.

Native SubObjectSystem creates one ordinary Node subobject per definition, not
per connected edge. The existing preview uses distinct node positions and the
same generated objects. No shared road, preview or geometry API change was
needed. Ordinary node objects use node rotation; the extra dead-end rotation
applies only to RequireDeadEnd objects, which this new object is not.

## Verification and limits

Evidence is in `artifacts/deck-height-followup-20261202`, including independent
integration results under `shared`.

- Olympic: 15 origin arrays move only Y by the additional 0.5 m; 138 unrelated
  resources remain unchanged and all 155 binary checksums pass.
- Fourth Street: 48,204 vertices in 12 origin arrays retain X/Z; 111 other
  arrays are unchanged, with 125 checked resources.
- Approach: 30 geometry cases and 144 endpoint cases pass.
- Parisian: the final independent source check passes nine outputs, all original
  source faces, six closed cut boundaries and 54 length/grade/LOD overlap cases.
  Maximum measured relative cap UV-density error is 0.001723.
- Release build, 2218-resource coverage, typed-array checks, production numeric
  initializers, 12-language checks, native payload preservation and portable
  paths pass. Every final embedded numerical payload matches its source binary.
  Existing conversion inventory counts and byte lengths match their binaries;
  original-source hashes remain provenance rather than current payload hashes.

These are offline source/native-data and build checks. The independent Unity
2022 zero-fixed native probe was blocked by editor licensing; new native-game
placement and rendering are not claimed as passed. The complete terminal pier
extends approximately 2.23291 m beyond the node center. Its rectangular outer
corners may remain visible beside a rounded road cap; complete concealment by
the road cap has not been established. The actual exposed structural cuts are
closed, which is distinct from hiding the entire pier top.

Existing saved owners were not regenerated or modified. Native acceptance must
use newly generated Parisian bridges, including adjoining spans and terminal
nodes, and check all four styles' new relative heights.

## Deployment

Installed on 2026-12-02 at 12:09 after explicitly confirming zero Cities2
processes. Original DLL/PDB files were copied and hash-verified in
`backups/deck-height-followup-20261202-installed`; only those original files are
in that backup. Installed hashes match the Release candidate:

- DLL: `98A7D0B656E9B2FB817F68D880DA1907FFCDD4BF37D4866E7C38142910269900`
- PDB: `AEDC5B1406E7A9E71A709C2197F4E56FFDA1FB7F6DC62D747E61238DE089CE36`

The destination remains the existing `160320_24` directory. Exact paths and
original hashes are in `shared/deployment.json`. No game process was started or
closed. Shared integration created no temporary work environment to remove;
the artifacts and original-file backup are retained.
