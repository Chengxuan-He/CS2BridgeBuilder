# Four-bridge relative deck-height adjustment

## Implemented scope

The requested 0.5 m reduction of the road relative to the surrounding bridge
structure is implemented by raising the four styles' recorded structure origins
by 0.5 m during offline authoring. Native selected-road elevation, lanes and
connection endpoints remain unchanged. No runtime correction offset was added.
This follows generation specification section 14: the construction datum and
height bounds are folded into immutable data.

| Style | Offline change | Height bounds |
| --- | --- | --- |
| DIYArtDecoOlympic | 15 origins, all three LODs; construction datum 12.35986328125 | Existing collar-derived minimum updated; maximum 0.5 |
| DIYParisian | Nine origins, all three LODs | Minimum raised by 0.5; explicit maximum 0.5 |
| DIYTrussApproach | Six origins, all three LODs | -7 to 0.5 |
| DIYArtDecoFourthStreet | 12 origins, all three LODs; construction datum 23.2001953125 | -13.500244140625 to 0.5 |

All four retain their native `LowerHeight` placement path. Preview and formal
generation consume the same origins and placement data. Recorded geometry bounds
are derived from the resulting vertices. Preview beam caps continue to follow
the actual road profile; structural overhead sections do not enter cap extraction.
The Approach data is private to that style and does not move the shared Generic
Arched Truss pier. Shared road context, preview placement, shared pier resources
and all eight SVGs remain unchanged against the integration baseline.

## Verification

Evidence is under `artifacts/deck-height-20261201`, with integration results in
`shared` and bridge-specific results in `olympic`, `parisian`,
`burrard-approach` and `fourth-street`.

- Olympic's independent recipe check passed for all 15 origin arrays, preserving
  X/Z and applying only the requested Y translation.
- Parisian's independent recipe comparison passed. Its source reconstruction
  retains 1652/1652/696 faces with maximum residual 1.91e-6 m; 144 native-matrix
  endpoint cases retain maximum residual 2.18e-6 m.
- Approach's existing source check passed 30 geometry cases and 144 endpoint
  cases. An independent old/new array comparison verified its six origins.
- Fourth Street's 48,204 recorded vertices across 12 origins retain X/Z while Y
  increases by 0.5 m. Its 111 other arrays remain unchanged. Existing unrelated
  X mapping differences from a fresh authoring run were not imported.
- Release build succeeded. The hardcoded-data check passed 2218 resources; all
  2218 embedded resource payloads match the final source binaries byte for byte.
  Native payload, portable-path and 12-language/156-key checks passed.

These are offline source/native-data and build checks, not native-game visual
acceptance. Existing saved bridge owners were neither changed nor regenerated.
Manual verification should use newly generated bridges and inspect near/far LODs,
endpoints and preview framing.

The inventory's original-source SHA values remain conversion provenance rather
than being repurposed as current binary hashes. Final payload verification is
recorded in `shared/embedded-bytes.json`.

## Deployment

Installed on 2026-12-02 after confirming zero Cities2 processes. Original DLL/PDB
files were copied to `backups/deck-height-20261202-installed` and verified before
replacement. The installed files match the Release candidate:

- DLL SHA-256: `8E58CC2BDD19FEBC6F56501A545607673B681EDB07D4DBD1B1856DFEB2945C32`
- PDB SHA-256: `62710FA4453D20896629476536B089F9AFD1FBDFD981D30B6AE0980576B7F67F`

The installation remains in the existing `160320_24` mod directory. Exact paths,
original hashes and installation time are in `shared/deployment.json`. No game
process was launched or closed. The shared integration created no temporary work
environment; retained artifacts contain the verification and deployment records.
