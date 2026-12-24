# Preview caps on open native beam domains

## Observed failure and input

On 2026-11-25 the user reported missing preview beam end faces on Olympic with a
3+2 Road Builder highway, and reported the same appearance on other bridges.
The running build was `f888a67c56d4`; its installed DLL SHA-256 was
`65C8988AD46FA762E2618EEB4100ACFED40FAA48B4299F4891964991373DE11D`.
The exact road ID was `r6516d656-9755-40ba-bb76-970fa1f697d4-76561199197854251`.

The existing read-only capture produced `7686416a873b41c3a94b3a2f26158b34`,
preserved under `artifacts/preview-cap-regression-20261125/capture`.
Its 129 draws include 18 cap meshes containing 80 triangles. All 80 have zero
area in the actual uploaded mesh data (`captured-cap-areas.json`). This is
direct geometry evidence, not a hypothesis based on shader visibility. An
initial report that the capture contained no caps was incorrect and was withdrawn.

## Cause and correction

At the presentation cut, the native RB Empty Piece 2.5 surface and bottom end at
$x=0$; the opposite Highway Drive Piece 4 and bottom end at $x=-0.5$. Their respective
heights are approximately -0.20000076 and -2. The 0.5 m interval has neither
surface nor bottom cut edges. The previous face walker traversed each open beam
chain in both directions. Single-precision signed-area cancellation left a tiny
positive residual, admitting a retraced chain as a bounded face. Its duplicated
edges then paired into zero-height strips.

`BridgePreviewBeamProfile` now closes only co-located lateral endpoints of the
actual Surface and Bottom sheets. Each beam domain is closed independently;
the 0.5 m gap remains unfilled. Signed face area uses double precision and the
existing weld-area tolerance, so retraced branches are not treated as faces.
`Strip.Indices` emits one triangle for a taper terminating at a point, and two
for a trapezoid. The draw path and offline check consume these same indices.
No bridge-name case, new node, material substitution or persistent asset change
is involved. Preview lifetime, source material and native vertex protocol remain
unchanged.

## Verification and limits

The updated `PreviewBeamCapCheck` replays real native mesh buffers and captured
composition matrices through production deformation and profile code. It checks
the final packed/deformed indexed triangles for positive area and outward winding,
both endpoint orientations, native UV density, attached rails and median voids.
The game assemblies supply the captured matrix types; this is an offline .NET
replay, not an execution of the repaired renderer in Cities2.

| Actual input | Per-end area (square metres) | Per-end triangles | Assertions per captured end |
| --- | ---: | ---: | ---: |
| Current 3+2 Olympic, node meshes 1/11 | 44.362385 | 42 | 760 |
| Earlier 2+2 Olympic, node meshes 1/2 | 38.06239 | 42 | 760 |
| Earlier railway DIYTruss capture, node meshes 1/2 | 43.74276 | 72 | 1332 |

Both ends of all three actual inputs passed. Earlier 2+2 and railway profile
areas were already positive before this change and are preserved. The user-wide
report must not be represented as proof that those older inputs also failed.
The shared selected-road path explains why changing bridge style with the current
3+2 input can retain the failure.

The old check required a nonzero strip count and tested synthetic closed shapes,
but never asserted the real output triangle areas. Its UV/matrix checks could
therefore pass for degenerate real strips. The current capture is retained as
the regression input; the corrected test no longer equates strip count with
a visible face. Native GPU acceptance after installation remains pending.

Release build passed with zero errors and 248 existing warnings; all 12 locale
checks and runtime localization/UI checks passed. Pinned shared-source and
2206 embedded typed-array checks passed as part of the build. Detailed outputs
are in `artifacts/preview-cap-regression-20261125`.

## Delivery state

Installed on 2026-11-25 at 17:38 local time after the user exited and an explicit
Cities2 process count of zero was recorded. No game was started or closed by the
agent. Original installed DLL/PDB files are retained in
`backups/preview-cap-regression-20261125-installed`; source originals are in
`backups/preview-cap-regression-20261125-source`. Candidate and installed hashes
match for both files, recorded in the artifact `deployment.json`:

- DLL: `A0785CFE7788C29CD0C610345117D27D997AB6D619C6818D2EBE8ED4119AF9D9`.
- PDB: `523792A5F57EA0993A31DAF9E28A9094A9B16259B1963295FF25860896FC892B`.

The installed target is the active cache package `pdx_mods/160320_24`. User-side
visual confirmation of this candidate remains pending.

Cleanup of this round's `replay/bin` and `replay/obj` was rejected by automatic
approval policy after the command explicitly bounded both targets to the owned
replay directory. It was not retried through another tool; these temporary build
directories remain. Other existing environments and artifacts were not deleted.
