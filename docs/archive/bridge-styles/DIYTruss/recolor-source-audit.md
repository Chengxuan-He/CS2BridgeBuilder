# Burrard source recoloring eligibility

This source-only audit covers `DIYTruss` and `DIYTrussApproach` from installed
package 136135_2, SHA-256
`c25192cf278662e3471edeb27d95c054a84430723eeebe0f608e14814e78f9c7`.
No source textures, palettes, production generators or shared material code were
modified. This record supports the shared native recoloring work; it does not
claim that an object palette is already consumed by network rendering.

## Actual channel coverage

| Generated structural part | Source mesh family | Authored effective palette channels, all three LODs |
| --- | --- | --- |
| Main span and both terminal source regions, including the conditional reflected span | VancouverTrussBridge | 0 only |
| Main portal column solids 1 and 2 | VancouverTrussBridgePillar | 0 only |
| Main portal foundation solid 3 | VancouverTrussBridgePillar | None in its source UV coverage |
| Main portal upper assembly solid 4 | VancouverTrussBridgePillar | 0, 1 and 2 |
| Approach deck truss | TrussBridgeLower | 0 only |
| Approach plain pier | TrussBridgePier | 0 only, on its existing masked subset |

All four root render prefabs carry one three-color variation and three explicit
channel bindings. Every binding has `m_CanBeModifiedByExternal=false`, with
`m_ExternalColorSource=0`. These fields must be interpreted by the actual native
consumer; presence of ColorProperties is not evidence of an enabled user-edit UI
or external-color propagation. The two lower render prefabs have no independent
ColorProperties override; their exact CID references in the root LodProperties
were verified for all four source families.

## Original defaults

Values below are authored RGBA, before the native color-space conversion. Preserve
all defaults, including alpha, and apply the established native linearization once.
Palette alpha retains its evidenced smoothness/coating meaning, not an invented
opacity control.

| Source | Color 0 | Color 1 | Color 2 |
| --- | --- | --- | --- |
| Main steel | (0.399, 0.476583332, 0.532, 1) | (0, 0, 0, 0) | (0, 0, 0, 0) |
| Main portal | (0.94, 0.860100031, 0.6204, 1) | (0.326600015, 0.40664, 0.46, 1) | (0.52, 0.79552, 1, 0) |
| Approach steel and plain pier | (0.3283, 0.45227, 0.49, 1) | (0, 0, 0, 0) | (0, 0, 0, 0) |

The main steel and portal intentionally have different Color 0 defaults. A shared
unmodified bridge-level color must not overwrite one with the other's default.
No recoloring implementation should fabricate a ControlMask over the unmasked
foundation or recolor the entire plain pier indiscriminately. Selected native
road running materials are outside this structural source audit.

## Evidence and limits

[Source bindings and decoded mask statistics](../../../../artifacts/network-recolor-20261121/trusskit/source-palette-audit.json)
record every source Surface, control carrier, LOD reference and digest. Original
BC7 blocks were decoded without baking, changing source pixels or launching Unity.
Main steel uses 2048-square controls; Approach steel uses 1024-square controls;
plain pier uses 2048-square controls. Portal LOD0/1 use 2048-square controls and
LOD2 uses its authored 512-square control atlas. RGB channels 1/2 are exactly zero
in all decoded steel and plain-pier mip-zero atlases; portal uses all three.

[Portal region coverage](../../../../artifacts/network-recolor-20261121/trusskit/portal-part-mask-coverage.json)
uses the final four-solid source-face membership and the original UV triangles.
[Whole-source coverage](../../../../artifacts/network-recolor-20261121/trusskit/whole-source-mask-coverage.json)
checks the other three mesh families. Both rasterize pixel centers in the original
UV domain. Shared atlas charts may be counted for multiple parts. These checks
establish source channel eligibility at every LOD, not exact filtered/mip color
matching, native custom-color UI behavior, GPU consumption, preview rendering,
save/reload propagation or game visual acceptance. Those remain shared integration
responsibilities. The [audit manifest](../../../../artifacts/network-recolor-20261121/trusskit/manifest.json)
identifies retained scripts, decoded diagnostic images and reports.

To reproduce, run `audit.py` and `read_approach.py` from that audit directory,
each with the installed source COK and game `Cities2_Data` directory as its two
arguments. Then run `portal_uv.py` and `whole_uv.py`. They write a separate
`reproduction/` directory, preserving the retained observations. NumPy, Pillow
and the installed native PipelinePlugin are required; no Unity project is used.
