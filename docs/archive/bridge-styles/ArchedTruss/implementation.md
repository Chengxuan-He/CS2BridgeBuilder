# Generic Arched Truss Bridge implementation evidence

The user's final asset inspection restores this original single-deck arrangement. All 21 geometry resources are byte-identical to the original single-deck recipe; the temporary extended-hanger double-deck experiment was removed. [Restored checks](restored-single-offline-check.json) cover every LOD. The separately requested combined design is [ArchedTrussDouble](../ArchedTrussDouble/implementation.md).

## Source and scope

Inspected installed Paradox mod **142603**, version **3**, by joergeske on 2026-11-21. The official title is **Generic Arched Truss Bridge**. [Official listing](https://mods.paradoxplaza.com/mods/142603/Windows) metadata was retrieved by the official SDK and retained in [official-metadata.json](official-metadata.json). Its description calls this a “scaled down version of my Sydney Harbor Bridge”; it publishes no dimensions. The installed archive is `142603_3/PittTrussBridge.cok`, 24,686,483 bytes, SHA-256 `7f1df1b58036fb0f48b896aaf045a717cfada8fc4c9c1e7e283248bd98025aa9`.

This is an implementation and offline inspection record, not native game acceptance. The package has two physically different steel modules: arched `PittTrussBridge` and straight `TrussBridgeHollow`. They are independent static roots with no serialized assembly relationship. They are represented by distinct styles `ArchedTruss` and [ArchedTrussHollow](../ArchedTrussHollow/implementation.md). The straight module is not an invented approach to the arch.

## Measured construction frame

Native compressed geometry was decoded through the installed PipelinePlugin. Units are metres. Mesh-local X is transverse, Y vertical and Z longitudinal. The source object's positive 90-degree Y rotation chooses its world orientation; the generation construction frame expresses the same mesh with Z along the selected network. There is no roadway, sidewalk paving or ground-support mesh in the arch root.

| Quantity | Measured value and definition |
| --- | --- |
| Structural length | 141.3125, from Z -70.65625 to +70.65625 |
| Structural width | 21.24267578125, from X -10.621337890625 to +10.621337890625 |
| Reference opening width | 15.4364013671875, between the inward side-arch extrema X -7.7181396484375 and +7.71826171875 |
| Attachment datum | Y 21.0556640625, common lower termination plane of 42 hanger groups |
| Construction datum | That attachment plane is at Y -0.5; original offsets below and above it remain |
| Ground piers | None in this source; selected network supports remain native |

The reference opening is measured structure clearance, not a published roadway or a restriction to a particular road. The selected elevated network supplies its complete lanes, sidewalks, lights and road surfaces. No sidewalk-dependent source faces are fabricated. This source has no ground-bearing span stations establishing a distinct published clear span or repeat interval; the entire structural module is the recorded normalization length.

## Width recipe and LOD correspondence

[Producer](../../../../tools/GeometryMetaprogram/ArchedTruss.py) welds coincident full-detail attribute seams offline to identify 370 structural islands. Side arch chords, hangers and side ornaments translate rigidly. Centre-crossing ties and connection plates stretch against their respective measured full-detail reach. The two end portals retain their side-post sections outside the measured X +/-8.00439453125 lintel joint while their transverse region widens. This is original-geometry part identification; no coordinate thresholds execute in the game.

LOD1 and LOD2 retain their actual reduced source geometry. Offline nearest-source-triangle transfer carries full-detail part identities into their merged representations. Maximum source-surface distances are 0.08400275144276007 m and 0.4192013908376157 m respectively; these are correspondence distances, not a claim of vertex identity or native visual equivalence. Source-index and face-order maps retain every triangle and channel. Attribute vertices may split where affine differentials differ; no triangle is subdivided. Per-face width differentials transform the original normals/tangents. Shared `TowerFactory.Recorded` and the packed XYZ executor apply the immutable arrays within the request.

| LOD | Source vertices | Source/output triangles | Derived attribute vertices |
| --- | ---: | ---: | ---: |
| 0 | 64,055 | 26,448 | 64,511 |
| 1 | 37,952 | 14,016 | 38,064 |
| 2 | 9,033 | 3,039 | 9,047 |

Original LOD bias and shadow bias are both zero and remain unchanged. [Measurements](measurements.json) retain exact geometry identities, hashes, bounds, memberships and test results. [Offline all-LOD view](generated32-all-lod.png) shows both designs at selected width 32 m. It is an untextured geometric inspection, not a game preview.

## Native longitudinal assembly

The measured steel module uses ordinary native edge composition rather than a fixed-length object. The exact reference is `Truss Arch Bridge - Small Road - 2 Lanes`, UnityGUID `99992e89ba8ba8d4abcbb5189c5aecae`, root path ID 120974, with `2-Lane Truss Arch Bridge Piece` path ID 120689. The [native inventory](../../audits/native-bridge-length-handling-audit.md) records game 1.6.4f1, Game.dll hash and `NetInitializeSystem`, `BatchMeshHelpers.GenerateCompositionMesh`, geometry and placement consumers. That reference establishes the ordinary overhead-piece protocol, not donor dimensions or supports.

The generated piece uses this source's measured length and width, edge/elevated conditions, original UVs and disabled texture tiling. No FixedSegments, extra nodes, invented approach or original donor road is introduced. NodeOffset is zero because this source supplies no reserved endpoint approach. Native curve composition determines actual span length; source length is not an exact construction lock. Bridge naming uses the native Bridge aggregate. Selected-road native supports, fees, effective unlock graph and side-specific sidewalk layout remain through the existing shared pipeline.

## Material and dependency evidence

Each LOD has its actual original native template1 DefaultCutout Surface, with VT enabled. The root's authored palette is RGBA `(0.88, 0.7721999, 0.572, 0)`, then two `(0,0,0,0)` channels. Shared native network conversion carries this palette through NetworkPalette when required, preserving source texels, alpha/PBR/VT inputs and emissive components. It performs no material baking. Original UVs remain authored; widening crossing members changes finite texture density. [UV inventory](uv-inventory.json) finds exact UV0 $V=1$ at 12/12/2 source vertices across the three arch LODs, and none in Hollow. The known GO native-packing boundary issue makes these arch vertices a specific sampling verification item. No GO-specific predecessor correction or generic clamp was applied: its currently authorized scope is GO only. Native network UV packing and near/far appearance remain pending actual sampling verification.

[Source closure](source-closure.json) follows both roots, all six render/geometry levels, complete binary Surface headers, VT carriers and implicit MidMips membership. It reaches 35 package nodes and 50 edges, totalling 24,669,470 payload bytes: 8 Prefabs, 2 icons, 6 geometries, 6 Surfaces, 10 VTTextures, 2 VTSurfaces and one MidMips cache. Sixty original texture identities are provenance fields handled by VT, not missing dependencies. Only the two native UI-group UnityGUID references terminate outside the package. Declared package dependencies and official dependencies are empty; the only non-built-in source prerequisite is mod142603. Generated owners still need independent snapshots through shared persistence.

`ArchedTrussClosure.py ARCHIVE OUTPUT` reproduces the binary closure. The recipe producer accepts `ARCHIVE GAME_DATA OUTPUT`; `ArchedTrussCheck.py ARCHIVE GAME_DATA NUMBERS EVIDENCE` verifies the committed arrays. No developer path is compiled into the generators, and construction resolves exact RenderPrefab resources rather than inspecting original StaticObjectPrefab metadata.

## Verification and outstanding native evidence

[Offline checks](offline-check.json) pass for both styles and all six LODs: complete ordered source-face coverage, source-width identity, unchanged Y/Z, identical coefficients at coincident seams, and rigid-region translation at source width and 8/16/32/48 m. All triangles remain once. The maximum recorded affine face residual for the arch is 2.286003564222483e-7. The original installed archive remains unchanged. Embedded numerical payloads total 4,095,240 bytes for ArchedTruss and 649,588 bytes for ArchedTrussHollow before any subsequent numerical packing.

Pending: actual selected-road/native composition samples at shorter/reference/longer courses and slope/intersection endpoints; ordinary preview and placed near/far color, UV, lighting and LOD transition checks; zero/one/asymmetric sidewalks; traffic and waterway behavior; native fees/unlocks and names; persisted complete-owner bytes, independent snapshots, cold start and save/load. The bridge-width allowance invariant requires a human-created generated sample and is not claimed from source arithmetic. No game was launched, no bridge creation request was issued, and no native visual or cold-load acceptance is claimed. Integration build/deployment is coordinated by the main agent and recorded separately.
