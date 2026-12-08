# Imported Prefab color authority and original-object investigation

> Historical investigation: the network instance cache, uploader, material adapter and CustomMeshColor diagnostic described below are retired. Recorded checks apply only to that inspected implementation; current behavior follows [asset-only color persistence](../../specs/material-spec.md#native-bridge-instance-colors). This record is not an active operator procedure.

## Report and limits

The reported screenshot shows the original VancouverTrussBridgeComplete object with different-looking portals and a cyan span. It is not a generated-owner palette observation. Neither the screenshot nor the available log distinguishes native custom colors, per-mesh variation, lighting and selection highlighting. The screenshot's cause remains unresolved; this increment does not claim its visual repair.

The source COK SHA-256 remains `C25192CF278662E3471EDEB27D95C054A84430723EEEBE0F608E14814E78F9C7`, equal to the [complete source audit](../../../artifacts/appearance-channels-20261122/catalog/complete-bridge-channel-map.json). No source asset or player color was rewritten during investigation. Two actual generated root Prefabs were captured read-only with hashes in [saved-owner-colors.json](../../../artifacts/imported-prefab-colors-20261122/shared/saved-owner-colors.json).

## Authority correction

`BridgeAssetPalette` already saved the asset palette in native ColorProperties within ImportedData/<owner>/Prefabs/Bridge.Prefab. There was no separate durable palette JSON. However, its reader required the component name BridgeBuilder.Appearance. The native-type component remains valid when the project's graph cloner renames it to ColorProperties, so that name requirement could discard a legitimate saved palette. The reader now follows the native type and active state; new writes do not assign a proprietary component name. Existing named components remain readable without conversion or file rewrite.

The network eligibility cache previously retained an RGB snapshot. It now retains the loaded native root and source fallback, reading committed colors from the root. UI drafts remain transient. The commit continues to select the exact registered bUUID root admitted by the owner catalogue; no same-name collision was observed. Its backup/rollback now follows root.asset.GetMeta().path, the identity used by the native writer, rather than constructing a separate destination. No new registry or source-clone scheme was introduced.

## Source-write review

Object coloring requires a generated bUUID prefab name and membership in that owner's structural render graph. The original VancouverTrussBridgeComplete name does not satisfy that boundary. Network instance upload requires eligible owned network defaults. Legacy material adaptation only replaces a native network batch's private material; original object batches do not enter that branch. Preview uses private materials/property blocks and returns before permanent palette writes. Management writes only the selected native root through the explicit one-node save plan; source Surfaces, original ColorProperties and unrelated owners are not saved. Reset reads the original structural palette. Native map custom colors remain city-instance data, distinct from the ImportedData asset palette.

The graph cloner creates component instances and recursively copies lists/arrays/bindings. A copied source component reference alone is therefore not evidence of shared mutation. Native ColorProperties.Initialize fills ECS ColorVariation, and MeshColorSystem consumes it without writing source components. Existing evidence does not establish source ECS/material corruption, nor authorize resetting an original object's custom palette.

## Bounded capture for the unresolved original object

After the player loads the affected city and leaves the original object visible, write a fresh UUID request to `ModsData/BridgeBuilder/RenderDiagnostics/source-colors.json`:

```json
{"requestId":"<fresh UUID>","prefab":"VancouverTrussBridgeComplete"}
```

The existing fifteen-second diagnostic pump consumes that request once, scans matching native Object/PrefabRef entities, and writes `<requestId>-source-colors.txt` in the same directory. It records at most sixteen matching objects, thirty-two mesh/color entries per object, sixteen variations per mesh and eight owner links. Output includes source component activity, resolved channel values, external binding permission, native ColorVariation, MeshColor and enabled CustomMeshColor. A zero-match report is not a clean-color result; issue another fresh request after the scene is ready. There is no repeated entity scan without a new request, no validation gate and no color, asset or selection mutation. The source material/GPU pixel state remains outside this snapshot.

## Verification

Production `BridgeAppearanceProfile`, `BridgeAssetPalette` and `BridgeNetworkColors` sources pass the [bounded graph fixture](../../../artifacts/imported-prefab-colors-20261122/shared/graph-check.log): native component renaming, active-state handling, existing saved custom colors, immediate root-data reads without cache invalidation, two-owner isolation, unchanged source defaults, three-channel binding, reset/rollback and detached draft isolation. The fixture uses managed stand-ins, not a Unity world. Actual source and captured saved-owner files remain unchanged.

The earlier [native save/unload/load fixture](../../../artifacts/asset-recolor-20261121/native/palette-report.txt) proves the unchanged native representation can preserve three RGBA values and identity through PrefabAssetWriter. It is reused evidence, not a new run of this candidate or a city cold-load test. The new reader's component-name behavior is covered separately above.

Release build and the current runtime localization checker pass. The older LocalizationCheck project fails because its stand-in model lacks Game.Rendering required by an already existing runtime request field; that failure is retained, not represented as a pass. At that delivery the read-only capture had not yet executed in the player's scene; the later observation is recorded below. No new GPU or Cohtml visual acceptance is claimed. Deployment hashes and process/backup records are retained with the artifacts.

## Installed increment

That increment's installed DLL SHA-256 was `AC85F310F72AFA2F63FA7EB5B4C34BFD37D866097FD63036A816265E51EC0654`. Two immediate Cities2 absence checks preceded replacement; the game was not launched or closed. Only DLL/PDB contents changed; MJS/CSS were verified identical. The [deployment record](../../../artifacts/imported-prefab-colors-20261122/shared/deployment.json) contains all hashes and the originals-only E:/unused backup. Generated owners and original source files were not modified.

## Live source observation

The explicitly armed [native color snapshot](../../../artifacts/parisian-appearance-20261122/shared/original-object-live-colors.txt)
at 2026-11-22T07:09:32Z found one VancouverTrussBridgeComplete, Entity(111765:51), outside BB owner
filtering. CustomMeshColor was disabled with zero entries. Both portal MeshColor entries were
identical in all three RGBA channels; their native ColorVariation and source ColorProperties
retained the authored gold/blue-gray/light-blue palette. The steel entry retained its own gray-blue
palette and native randomized RGB, with its other two channels zero. The source's authored RGB
variation range was (5,5,5), alpha range (0,0,0).

This snapshot does not show different portal palette data, a cyan steel palette write, or source
component corruption. It does not capture source material instance properties, highlighting,
lighting or final GPU pixels, so the earlier screenshot's visual cause remains unresolved. No
player palette, source file or scene selection was changed to obtain this observation.
