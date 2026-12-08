# NetLane placement and bridge color lookup

> Historical incident: the instance-color scanner, uploader and lookup described here have since been retired. Current asset-only behavior is specified in [bridge asset colors](../../specs/material-spec.md#native-bridge-instance-colors). The observations below describe the superseded implementation.

## Report and inspected implementation

On 2026-12-08, the player reported a critical error while placing a NetLane through Extra Assets Importer. The reported stack reached `BridgeNetworkColors.Get` line 45 through `BridgeNetworkColorSystem.Defaults` and instance-property upload. This record establishes a Bridge Builder type-selection defect; it does not establish a defect in the importer.

The inspected checkout was the 26.12.6 publication-record commit `db972eb4d440e4f5550ac9ec7ac0f56072599454`. The installed release DLL matched revision 25 SHA-256 `ED178BBC790D4CDC93F15F1A0BB395139E861CA31C843A06DE3D23A680AFCC77` before the repair.

The inspected installed `Game.dll` SHA-256 was `7E90CBAFECCCA140F70E91FD7F57C5C4BDA5C1A7797187EB01BC05F6593B2760`. ILSpy extraction of `Game.Prefabs.PrefabSystem` showed:

- `TryGetPrefab<T>(PrefabData, out T)`, decompiled lines 663–672: when the prefab index is nonnegative, assign `m_Prefabs[index] as T` and return `true` without checking the cast result.
- `TryGetPrefab<T>(Entity, out T)`, lines 674–683: forward to that overload when `PrefabData` exists.
- `Game.Prefabs.NetLanePrefab`, decompiled line 10: direct inheritance from `PrefabBase`, not `NetGeometryPrefab`.

The original bridge color lookup treated the generic method's success flag as proof of a usable `NetGeometryPrefab`, then dereferenced `prefab.name`. A registered lane therefore admits the observed true-plus-null result and null dereference. The canonical behavior is defined by [native bridge instance colors](../../specs/material-spec.md#native-bridge-instance-colors).

## Recorded repair and verification boundary

Before this documentation-only update, the local repair retrieved `PrefabBase` and selected an actual `NetGeometryPrefab` before existing ownership and color-channel checks. It retained the cache and its preload, loading-complete and asset-commit clear points. No importer blacklist, broad exception suppression, geometry change or source asset mutation was introduced.

The source-linked retired `NetworkColorsCheck` regression fixture (original files preserved in the retirement backup) reproduced the old null dereference at line 45 when compiled against the backed-up original source. The same fixture linked to the local repair passed 15 assertions, covering incompatible registered types, eligible owned network colors, changed palette reads and cache clearing. Its native API boundary is a managed double transcribed from the inspected implementation; it is not native ECS or rendering execution.

The earlier repair's Release build and 12-language checks passed, and its DLL/PDB were backed up and locally installed. These are prior repair results, not tests performed by this documentation-only update. The installed repair DLL SHA-256 was `F79C8D8C7AE36FB038DEA9A80C7E075767396DFFA80C40DE3671605208840CA7`. Actual Extra Assets Importer placement and ordinary bridge color rendering remain pending player verification. No universal mod-compatibility result is claimed.

Local raw evidence is retained under `work/netlane-colors-20261208/`: `PrefabSystem.cs`, `NetLanePrefab.cs`, `before.log`, `after.log`, `build.log`, `localization.log`, `installation.json` and `report.md`. The native extracts are development evidence, not distributed game source. This documentation-only update did not modify, rebuild, redeploy or roll back the preceding source repair or its regression tool.
