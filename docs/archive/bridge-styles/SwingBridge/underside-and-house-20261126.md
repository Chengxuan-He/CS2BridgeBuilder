# SwingBridge underside and operator-house repair

## Scope and evidence

This investigation addresses the reported absent road underside and floating operator
house. The 2026-11-26 repair affects preview and new formal generation through the
existing SwingBridge generator and immutable geometry programs. Existing saved owners
are preserved; they must be regenerated to receive changed geometry.

The real source is installed Paradox mod `153832_1/SwingBridge.cok`, decoded with the
installed game's `PipelinePlugin.dll`. All three corresponding Geometry levels were
decoded, including positions, source indices, UVs and bone indices. The saved example
is owner `bc88149f6-884d-49d8-82c9-792a27670674` under `ImportedData`, identified by
`export-state.tsv` as a SwingBridge. Its mechanism has three mesh slots at each LOD.
The previous installed DLL was SHA-256
`A0785CFE7788C29CD0C610345117D27D997AB6D619C6818D2EBE8ED4119AF9D9`.

## Diagnosis and change

The prototype is a rail-and-sleeper structure, without a continuous slab replacing a
selected road's underside. `SwingBridgeGenerator.SampleRoadAsync` nevertheless passed
`Bottom | Side` as replaced layers. `MovableNetworkContext.Surface` omitted every
matching native road occurrence before conversion. The saved owner's main road mesh
has 224 triangles and upward projected area 3698.4000669887205 square metres, but zero
downward projected area at each LOD. Its separate 72-triangle curb/median slot has
482.40150859120433 square metres facing each vertical direction; those local solid
features are not a complete road underside.

The generator now supplies no replaced structural layers for this prototype. Native
selected-road Bottom and Side geometry enters the existing surface extraction,
material conversion, road partition and bone binding path at every LOD. No guessed
plate, reversed top copy or preview-only closure was introduced. Other bridge styles'
replacement masks are unchanged. Actual post-fix native generation and rendering are
pending; source diagnosis and the caller change do not establish their visual result.

The old offline width recipe left the operator-house role at zero displacement.
Its platform and walls therefore did not follow the widened side structure. Measured
closed-frame membership now applies the user-authorized per-vertex mapping
$x'=x+\operatorname{sign}(x)d$, including the platform and associated railing/support vertices,
with unchanged Y/Z and original bone ownership. The LOD2 platform is joined to the
main frame, so its vertices are included even though it has no separate part ID.
Unrelated upper truss brackets formerly sharing the broad role label remain unchanged.
Membership counts are 2244, 1990 and 98 vertices. Source triangle-removal lists remain
byte-identical: retained structural counts are 21586, 17609 and 1365.

The offline coordinate solver now accepts a feasible SLSQP line-search stop after
checking the original construction inequalities. The installed SciPy returned that
status for one already-feasible part; its reproduced baseline position program was
bit-identical to the previous production output at all three levels. This is an
offline authoring check, not a production result-validation gate.

## Verification and limits

`tools/GeometryMetaprogram/SwingBridgeRepairCheck.py` used the real decoded source,
previous saved owner and actual candidate BBN programs. Its 24 width/LOD cases cover
3, 6, 10, 16, 22.5, 32, 48 and 96 metre roads. The maximum closed-frame sign-position
error was 0.0000019927955179355195 metres. Source-position duplicates remain exactly
coincident, including platform contacts. Vertices outside the measured assembly are
bit-identical to the previous program. Nonnegative-delta cases preserve retained-face
orientation and positive direction-frame determinants. The independent existing
program checker also passed its 27 cases with the updated scope below.

Negative delta follows the exact requested formula, without a clamp or new width gate.
It can invert thin center-crossing house/railing parts. Those negative determinants and
reversed faces are recorded explicitly; neither check certifies all narrow widths as
orientation-preserving. The preserved authored UVs and unchanged Surface references
are not a claim of constant texel density on the intentionally stretched house.

The release build completed with zero errors and 249 warnings. Build checks verified
2206 embedded typed-array resources and 21 pinned shared source files. The 12-language
localization check and runtime UI localization checks passed. No UI text changed.
Human near/far rendering, moving poses, regenerated native output and cold-load
acceptance remain pending. No game or launcher was started or closed by this task.

## Deployment and artifacts

Installation proceeded only after an explicit Cities2 process count of zero. Original
DLL/PDB files are preserved in `backups/swing-repair-20261126-installed`; source and
numerical baselines are in `backups/swing-repair-20261126`. Candidate and installed
file hashes match:

- DLL: `026D10E553A703DE8F0CC161ABA3B1ADD9565CE537D35A1E0EC90AC54684490B`
- PDB: `62A0D57D3D394C2657DB5FC2C19B249F69E19226E86AB9122EEE474EFE907368`

Build logs, `repair-check.json`, `program-check.json`, measured membership evidence
and `deployment.json` are under `artifacts/swing-repair-20261126`.
The isolated decoder/replay workspace is its `work` child; it is temporary, not a
runtime dependency or shipped source requirement.
Cleanup of that exact workspace was rejected by automatic approval review as
`blocked by policy`. It remains on disk; deletion was not retried through another tool.
