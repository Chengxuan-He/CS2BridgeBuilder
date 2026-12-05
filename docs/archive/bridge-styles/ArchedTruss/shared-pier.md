# Single arched truss shared pier

## Scope and implementation

The user requested the same support family for single `ArchedTruss` and
`ArchedTrussDouble`, in both generated assets and the vector icon. The single
generator now finishes its original Pitt span construction, then calls the existing
`ArchedTrussPier.AttachAsync` with its measured vertical placement. This deliberate
prototype difference does not change the Pitt structural recipes or selected road.

The shared producer derives the three native `TrussBridgePier` LODs from the
existing immutable recipes, retaining their original surfaces, UVs, authored LOD
biases and source dependency graph. Its Node placement replaces existing
`PillarObject` entries while retaining other selected-road subobjects. No additional
edge-end support or runtime deduplication controller is added.

The ordered source declaration is now `[142603, 136135]`; the Pitt source remains
first for presentation. The second provider supplies the actual pier. Shared
integration owns the complete source-closure and missing-content checks.

## Measured single-deck placement

The [Pitt measurements](measurements.json) identify terminal portals 2/3 and feet
29/30/285/286. Their source minimum Y is `19.83544921875` m. The existing recipe
subtracts its measured datum `21.0556640625` m plus `0.5` m, producing the actual
terminal-foot underside at `-1.72021484375` m. The hanger plane is not the foot.

The shared pier's high-detail bearing top is `-11` m in its existing double-deck
frame. The single-deck placement therefore uses the immutable translation
`9.27978515625` m. This value is stored as the first F32 in
`Types_ArchedTruss_ArchedTrussBridgeGenerator_cs.bin`, with its original integer
array unchanged. Runtime does not infer a datum from geometry.

The source terminal station reaches Z `+/-70.65625` m, matching the span's
normalization ends. The high-detail bearing pad extends Z `+/-0.375` m around
the node. The positive foot's source X interval is
`[8.00439453125, 9.1494140625]` m. After the existing side translation, it overlaps
the pad by `0.46380615234375` m at the reference arithmetic. Neither the original
pier recipe nor Double/Hollow placement is changed by the single-deck call.

## Verification and limits

The reproducible source-linked check is
`artifacts/arched-truss-pier-20261201/style/check.py`, with `checks.json` beside it.
It reads the actual embedded-number payloads and production call sites, verifies
their checksums and records nine widths from 8 to 64 m for all three pier LODs.
LOD0/1 have zero vertical residual and positive lateral pad overlap. Pier topology
remains 328/328/108 triangles. The native simplified LOD2 has a
`0.02880859375` m vertical residual against the native simplified Pitt foot; the
same placement is applied to all LODs without inventing a far-only correction.

The SVG depicts two tapered columns and a thick transverse cap at each end,
matching the selected support family. Its single complete gray deck, gold
five-bay double arch and common orthographic projection remain distinct from the
double-deck icon. PNGs are offline render previews of the SVG, not game captures.

These are offline construction and code-path checks. Actual placement on slopes,
native shared-node winner behavior at different-style junctions, near/far visual
contact, preview assembly, save and cold-load acceptance remain unverified in game.
Existing saved owners were not rewritten or removed; this generation change takes
effect on newly generated assets. Shared integration records the production build
and installation separately.
