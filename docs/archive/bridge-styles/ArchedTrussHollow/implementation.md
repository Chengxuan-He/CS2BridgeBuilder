# Straight hollow truss implementation evidence

This records the initial single-deck recipe. Its vertical arrangement is superseded by the [two-deck implementation evidence](doubledeck-implementation.md); original source measurements remain applicable.

## Source identity

`ArchedTrussHollow` represents the physically distinct `TrussBridgeHollow` module shipped with Generic Arched Truss Bridge, Paradox mod142603 version3. The [canonical source and closure record](../ArchedTruss/implementation.md) supplies official metadata, package hash, native longitudinal consumer evidence, source dependency traversal, reproduction commands and shared acceptance limits. This is not a width variant of the curved arch and no serialized relationship establishes it as that arch's approach.

Root: `TrussBridgeHollow`; resource anchor: `TrussBridgeHollow Mesh`; native icon: `assetdb://global/7457037107510cb4f467b81df5d2485c`. Construction depends on the exact render resources and embedded numbers, not runtime inspection of the original static root.

## Measurements and transformations

Mesh-local X is transverse, Y vertical and Z longitudinal. Source object rotation is positive90 degrees about Y; construction uses Z along the network. The entire source is steel truss, with no authored road paving, sidewalks or ground piers.

| Quantity | Measured value |
| --- | --- |
| Total module length | 57.5m, Z -28.75 to +28.75 |
| Structure width | 19.2001953125m, X -9.60009765625 to +9.60009765625 |
| Reference roadway opening | 18m, between the side walls' inward vertical faces X -9 and +9 |
| Lower chord top datum | Y0.5; mapped to construction Y-0.5 |
| Roof transverse joint reach | X +/-8.4208984375 |
| Native LOD bias/shadow bias | 0/0, preserved |

The selected road supplies actual running surfaces, side-specific sidewalks, lanes, ordinary railings, lights and supports. The measured lower chord is deck-adjacent base structure and receives signed half-width displacement. Side-wall members translate, preserving their sections. Roof ties cross the centre and widen over their measured transverse span. The full-detail mesh is welded into one topology; its roof/base/side domains are recorded offline rather than treating the entire welded truss as one uniformly stretched object. Lower-detail domain membership is transferred from the original highest-detail mesh before numerical arrays are emitted. No geometric identification executes at runtime.

| LOD | Source vertices | Source/output triangles | Derived attribute vertices | Maximum distance to original source surface |
| --- | ---: | ---: | ---: | ---: |
| 0 | 8172 | 3356 | 8734 | 0m |
| 1 | 5774 | 2150 | 5980 | 0.00732421875m |
| 2 | 2968 | 1078 | 3076 | 0.15518901137170257m |

Every original triangle remains, in original order. Additional attribute vertices carry face-specific affine frame transforms without subdividing triangles. [Measurements](measurements.json) include exact native Geometry identities, SHA-256 hashes and bounds. [Shared offline verification](../ArchedTruss/offline-check.json) covers source-width identity, unchanged Y/Z, coincident seams, exact ordered source faces and rigid-region translation at five widths for all six representations. Its maximum affine face residual is1.1755667657098456e-6.

## Native realization and materials

The native ordinary edge composition maps the measured57.5m module over the actual composed curve. It is not a constant-length static prop and no FixedSegments or artificial approach nodes are added. The Bridge aggregate supplies naming; selected-road native economy and effective unlock graph remain through the shared generation path. Original road-edge railings should retain KeepOnRun because these truss members are not replacement road safety rails.

Each of its three source Surfaces uses native template0 Default with VT enabled. The authored source palette is `(1,1,1,0)` followed by two `(0,0,0,0)` colors. It is not the all-RGBA-white identity palette. Shared NetworkPalette conversion preserves the zero alpha smoothness/coating semantics, source textures, complete VT/mips and PBR fields. Emissive behavior and per-LOD source components are retained. Original finite UV mapping is preserved; crossing-member width and native longitudinal normalization can alter physical density. No source texels are baked or replaced.

## Evidence limits

This record establishes source inspection, executable immutable recipes and offline numerical/topology checks. It does not establish native collision, traffic, waterway coordination, correct near/far material rendering, LOD transitions, native pricing/unlocks, cold loading or independent owner snapshots. Those require the same actual game samples and human acceptance listed in the canonical record. No generated owner exists for a complete asset/material-size measurement. The required source-versus-generated width allowance audit remains pending a human-created sample. Integration compilation, numerical packing and deployment belong to the main agent's combined record.
