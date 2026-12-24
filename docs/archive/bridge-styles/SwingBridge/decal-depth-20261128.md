# SwingBridge underside decal depth investigation

## Status: initial depth clipping caused a confirmed marking regression

The first implementation described below is superseded. The user reported that
new SwingBridge road markings disappeared. Actual owner
`b9568dca7-7863-43df-9f88-df12621a9b6a` still contains six projection volumes and
216 decal vertices at every LOD. Its upper road is inside the volume; geometry
presence and depth inclusion were therefore insufficient acceptance checks.

The native DefaultDecal fragment's depth alpha is
$f=\operatorname{saturate}(4(0.5-\lvert\mathrm{normalizedY}\rvert)),\quad\alpha\gets\alpha f^2(3-2f)$.
The extracted actual shader is `BH/Decals/DefaultDecalShader`, with the inspected
instructions in `work/custom160/decal-pixel-44.asm` immediately after depth clipping.
The failed output put the top approximately 1 mm above the lower boundary, yielding
only 0.000191–0.000195 depth alpha strength. The preceding test omitted this native
fade calculation and checked underside exclusion without top visibility strength.

The replacement retains the original source Center and UV origin and symmetrically
limits projection half-depth to half the measured distance from that center to the
nearest constructed plate underside within the projection footprint, capped by the
original native half-depth. Swing's underlay constructor records its emitted floor
triangles directly; each LOD's floor is transformed through the same road-to-object
pose and supplied as optional `MovablePaintDeck.ProjectionStops`. The shared path
does not rediscover prototype parts or move the road. Empty or nonoverlapping stops
leave the native volume unchanged. Other styles remain on the default path.

The final production DLL was replayed with the failed owner's actual top/floor
Geometry and the preceding owner's retained original native source frames, not
the failed owner's displaced center. Across three LODs, six volumes and three
managed rigid poses, all sampled originally full-strength top receiver points
retain native depth alpha 1; every sampled floor point is outside the fragment
depth domain and has depth alpha 0. There are 1,364–1,370 top samples in the first
two reported pose rows, rather than only one center sample. Source Center and UV
remain unchanged; minimum half-depth is approximately 0.12056 m. Empty and distant
nonoverlapping floor controls preserve the original native volume. This is actual
production clipping plus managed evaluation of the native inverse/fade equations;
it does not establish game rendered, animation or cold-load acceptance.

Build, serialized material/package checks and 12-language checks passed. Installed
DLL SHA-256 is `738139FB55504499B9DA665E205066C08A2E4F03D06B691841A7A032F257943F`.
The original installed DLL/PDB were backed up to
`backups/swing-paint-regression-20261128-installed`, with zero Cities2 processes
observed before replacement and matching source/installed hashes. Evidence is in
`artifacts/swing-paint-regression-20261128/shared`, including the failed owner's
log, native fade measurements, final replay and deployment receipt. Existing owners
were not rewritten; the repaired generation still needs a new human-created sample.

The new replay source and actual input arrays are archived as `depth-fade-replay.zip`
(120,915 bytes), alongside the inspected native fragment assembly. The completed
test executable was no longer running. Automatic approval rejected removal of the
verified task-only `work/swing-paint-regression-20261128-shared` directory with
`blocked by policy`. It remains on disk; no alternate deletion method was attempted.
The preceding task's retained directory was not touched.

## Initial implementation evidence (superseded)

The inspected saved owner is `b3ca02370-8226-461f-97e7-ecca77b5a58b`.
Its three Geometry LODs contain the same six native marking projection frames.
The downward plate is at approximately -0.181139 m in the saved object frame,
while the native marking volume extends from approximately -0.440016 to 0.560009 m.
The upper carriageway is approximately 0.060000 m. The marking volume therefore
includes the underside; source texture identity alone does not prevent contamination.
This is projection evidence, not proof that a screenshot depicts deleted triangles.

The superseded implementation added an optional `boundToReceivers` flag, defaulting
to false. SwingBridge supplied its original upward Surface-role road receivers,
transformed into the object's frame, and enabled it. `MovableDecalReceiverDepth` clipped each
receiver to the projection footprint and raised only the lower projection plane
to the minimum overlapping receiver height minus the existing 0.001 m paint allowance.
The original upper plane, transverse/longitudinal dimensions, texture interval and
texture-plane origin remained unchanged. A planar receiver kept positive volume
thickness. Empty coverage contributed no volume. These are historical behavior
descriptions, not current requirements: preserving the upper plane did not preserve
the top's native depth-fade strength. No receiver geometry, shader or original Surface
was modified.

The modified Region feeds `MovableRigidDecalVolume.Part.Center/Size`, which feeds
the projection axes and center in `MovableBoneDecalModel` UV0/UV1/UV2. The current-bone
vertex program constructs its inverse projection from those same attributes.
Consequently the fragment's reconstructed receiver depth uses the trimmed domain,
not merely a changed rasterized silhouette. Original UV anchoring is stored separately.

## Rejected material-only alternatives

The locally extracted native Default shader declares `_DISABLE_DECALS`, but none of
its 336 GBuffer or 504 Forward fragment variants enables that keyword. A keyword
assignment alone is not a verified repair. The native ManagedBatchSystem also
overrides material `colossal_DecalLayerMask` with entity-layer data; ordinary zero
layers become Other. The inspected DBufferMesh stencil comparison is Always.
No speculative keyword, layer-mask or Surface clone workaround was installed.

## Initial verification and limits (superseded)

That initial production DLL was invoked through reflection against actual saved Geometry
inputs: three LODs, six projection frames each, and three managed rigid-pose controls
(closed, pitched, and pitched plus yaw). All 54 cases preserved source UV exactly,
retained the upper plane and positive projection thickness, and placed the underside
outside the fragment's normalized depth interval. Minimum volume thickness was
0.501003 m; minimum normalized underside exclusion distance was 0.479282.
This exercises production clipping and UV code with real input data; it is not a
native game rendering, animation or cold-load test.

An older 260-triangle pressure fixture initially appeared to contain low Surface
paving. Its extra 36 triangles were actually decal-volume faces mislabeled by the
old replay's material-slot stub. Their 108 vertices match the old native decal
geometry within 0.000021613 m at every LOD. That fixture cannot establish native
Surface role membership or legitimate low-road behavior. Its passing floor check
is not used as positive coverage evidence. The correction and raw results are retained.

That initial build, serialized material/package checks and all 12 UI languages passed.
Its installed DLL SHA-256 was `856B08A823B41EB9B46521C1B8342FFE54B25AEA1CE930B675D583086C64D0A2`.
Deployment observed zero Cities2 processes and backed up the original DLL/PDB under
`backups/swing-surface-20261128-installed`. Detailed hashes, build output, managed
replays and fixture correction are under `artifacts/swing-surface-20261128/shared`.

Existing saved owners retain their serialized geometry and materials. Management
currently exposes creation, activation, renaming, deletion and appearance changes,
not geometry regeneration. The user must create a new SwingBridge and replace the
old placed asset to observe this generation repair. No saved owner was modified or
deleted. New-owner preview, placed underside/closures, motion, LOD transitions and
cold reload remain human acceptance work.

The replay source and inputs are retained in `depth-replay.zip`. Automatic tool
approval rejected recursive removal of the verified task-only directory
`work/swing-surface-20261128-shared` with `blocked by policy`; it remains on disk.
No alternate deletion method was attempted. This did not block the completed install.
