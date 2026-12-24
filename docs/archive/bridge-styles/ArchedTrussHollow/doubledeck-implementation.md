# Straight hollow truss two-deck implementation evidence

The geometry described here is retained, with its construction frame subsequently rebased to upper-primary Y 0 and lower-auxiliary Y -10. See the [shared upper-primary rebase record](../ArchedTruss/upper-primary-implementation.md) for current coordinates and checks.

## Scope and source

Inspected mod 142603 version 3 again on 2026-11-21. The unchanged archive and exact three source Geometry identities are recorded in [the initial evidence](implementation.md). `ArchedTrussHollow` is the straight box truss; the package's central curved `PittTrussBridge` is already the separate `ArchedTruss` style. No duplicate arch or invented combined approach style was added.

The user requests two independently traversable levels, with the default 10 m separation. The original implementation supplied only the lower selected network and could not satisfy that request. Structural preparation below is integrated with the shared auxiliary-network path; actual native two-level connectivity and traffic remain separate acceptance work.

## Measured vertical adaptation

Source lower chord occupies Y 0 to 0.5 m; upper chord occupies Y 7 to 7.5 m. Their top interfaces are 7 m apart. Source X opening remains -9 to +9 m, outer width 19.2001953125 m and module length 57.5 m. The new lower network reference is Y 0 and upper reference is Y 10. Source lower chord top maps to -0.5 m; upper chord top maps to 9.5 m, retaining the original half-metre structural setback below each network datum.

Offline preparation leaves the lower chord unchanged and translates the upper chord upward by 3 m. The connecting web receives the continuous measured interface map between source Y 0.5 and 7. Its vertical displacement is $\frac{3(\mathrm{sourceY}-0.5)}{6.5}$. Chord thickness stays 0.5 m. This is the user-requested structural-height exception, not preservation of the source's 7 m separation. Web slopes and vertical sections change with the new interface spacing; no source faces are removed or added. Coarse vertices inherit their chord/web role from the highest-detail mesh. Runtime consumes only immutable origins and frame arrays.

Each source triangle has a recorded source-to-construction differential. Attribute vertices split when adjacent faces require different differentials; original ordered faces, original vertex-channel provenance and UVs remain. Shared geometry processing composes the width differential after this vertical differential, then transforms normals and tangents. There is no runtime height classification or per-style coordinate executor.

| LOD | Source and generated triangles | Generated attribute vertices | Maximum vertical differential edge residual |
| --- | ---: | ---: | ---: |
| 0 | 3356 | 9298 | 4.766461643157527e-7 m |
| 1 | 2150 | 6190 | 4.795639831911558e-7 m |
| 2 | 1078 | 3190 | 9.545671559862967e-7 m |

[Untextured side/end views](doubledeck-all-lod.png) show all three generated levels with blue network-reference planes. They establish geometric inspection, not material rendering or native traffic. Source authored LOD and shadow biases remain unchanged.

## Original color retained

The user explicitly stopped stylistic color changes and requested original colors. Hollow retains its exact authored `(1,1,1,0)` followed by two `(0,0,0,0)` channels. Pitt retains its different native gold palette. No Hollow recoloring remains in production data, and no texture pixels are modified or baked. [Source Surface inspection](source-surface-properties.json) confirms no explicit scalar/vector/color overrides in any of the six source descriptors: Hollow uses native Default, Pitt DefaultCutout, both with VT. Shared consumer conversion must preserve each source palette and its alpha smoothness/coating semantics.

## Verification and limits

`tools/GeometryMetaprogram/ArchedTruss.py` reproduces the recipe from the installed archive and native decoder. `ArchedTrussCheck.py` now checks both styles' six LODs at reference and 8/16/32/48 m widths, complete ordered face coverage, coincident seam coefficients, exact requested reference geometry, preserved chord positions/thickness and source-to-generated vertical differentials. [Results](doubledeck-offline-check.json) passed. The original archive remains unchanged; prior implementation files and replaced data were backed up under `E:/unused`.

No game was started or controlled. Actual two-road native placement, both end connections, lane traffic, surface datums for selected networks, asymmetric sidewalk coverage, material appearance, near/far transitions, independent persistence and cold loading remain pending actual samples. A passing geometric test is not a completed traffic or visual fix. Shared catalogue, auxiliary-network integration, numeric packing, build and deployment are recorded by their respective integration owner.
