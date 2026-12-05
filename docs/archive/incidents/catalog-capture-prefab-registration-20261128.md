# Catalogue capture imported as a native prefab

## Observed failure

On 2026-11-28 the user reported `PrefabUpdate->NetInitializeSystem` failing at the
main menu with `ArgumentNullException`, parameter `key`, through
`PrefabSystem.GetEntity(PrefabBase)`. This is distinct from earlier write-stream
failures. No new bridge creation was involved.

Evidence is retained in `artifacts/netinitialize-null-20261128/shared/`.
The inspected local Game.dll MVID is
`46198354-d4f9-4d23-bf32-7e3c085d8b92`, exactly matching the exception.
`NetInitializeSystem.OnUpdate.il.txt` records its hash and complete method IL.
Offset `0x4cbd` is the common catch/rethrow, not the original GetEntity call.
The NetSubObjects path reads `NetSubObjectInfo.m_Object` at `0x0bb3`, then passes it
without a null guard to GetEntity at `0x0bcc`. The offset alone cannot identify
which network failed; the following logs and serialized references supply that evidence.

## Same-run timeline

All times are local, from the preserved FileSystem, SceneFlow and BridgeBuilder logs.

| Time | Observation |
| --- | --- |
| 22:53:07.744–.746 | Four missing ObjectPrefab references to `b397cf957072dac7289081ecb4a91178` |
| 22:53:08.628 onward | Duplicate BXP prefabs explicitly registered from `assetdb://user/ModsData/BridgeBuilder/CatalogCaptures/eaa21304e4c94141942722cfafbcc6dc/Sources/` |
| 22:53:08.965 | ParadoxMods database registered |
| 22:53:18.070–.071 | Four null-prefab warnings in `BXP Pavement Path Illuminated/NetSubObjects` |
| 22:53:19.043 | NetInitializeSystem critical exception |
| 22:54:33.025 | BridgeBuilder loaded, logged build `a870ea99a52b` |
| 22:55:52.085 | Bridge self-check completed without migration/removal |

## Source comparison and cause

The diagnostic producer `BridgeCatalogCapture.ReadAsset` wrote raw `.Prefab`
payloads below ModsData. The native User asset database scans this directory;
an explicit request and lack of explicit registration calls do not isolate these files.
The capture followed Section/Piece/Render identities for investigation, not a
complete independently loadable network graph, and emitted no CID sidecars.

Captured `c35f87555f485bae7a7dfd8b0cfa135b.Prefab` is byte-identical to
`Pavement Path Illuminated/Pavement Path Illuminated.Prefab` in BXP revision 36:
9,827 bytes, SHA-256
`17a650f76369f686c34eab635e066e39407d64ac8f51eef393276ff96869bf30`.
It contains four UTF-16 CID references to the missing lamp at offsets
2372, 2990, 3608 and 4226. That lamp exists in the same source archive as
`PedestrianGroundLight/PedestrianGroundLight.Prefab`, 7,727 bytes, SHA-256
`637d9a5d508db3eb75a208fd4ab829a1d085949d7ea6f30885ee15e33c9cdf32`.
It was not part of the partial capture. See `source-identity.json` for the archive hash.

Thus the evidence identifies a Bridge Builder diagnostic-output defect: partial
snapshots were exposed as native assets before their provider was registered.
It does not establish a damaged source BXP package, defective bridge snapshot,
ClarkStreet material regression or self-check mutation. Existing intentional
owner-local dependency copies were not changed.

## Repair and recovery

New raw source captures use `Sources/<CID>.bin`; `assets.tsv` records that same
relative path. Payload bytes and the actual source extension used for reading
remain unchanged. Neither startup nor ordinary generation adds a graph audit,
exception suppression, replacement light or dynamic repair.

The inspected native `DefaultAssetFactory.RegisterSupportedTypes` explicitly
registers `.Prefab`, not `.bin`. `GetAssetType` uses exact extension dictionary
lookup. Its IL and the candidate IL check are retained with the evidence.
All runtime capture callers share this writer; no other maintained consumer
hardcodes the old snapshot suffix.

With Cities2 absent, the sole affected capture directory was backed up to
`backups/netinitialize-null-20261128-catalog-original` and relocated intact to
`E:/unused/netinitialize-null-20261128-catalog-original`, the user's explicitly
requested removal destination outside the game scan root. This literal path
records this recovery only and is not a runtime default. All 30 files (3,188,869 bytes)
match the pre-move manifest in both retained copies;
the old path is absent. Backups contain originals only. No ImportedData owner,
source archive, installed asset pack or player save was removed or edited.

## Verification and limits

The retained `Check-CaptureIsolation.ps1` checks the native extension registration
premise, the compiled capture writer's `.bin` suffix and unchanged bytes for all
19 source payloads through real filesystem writes. This is static native/candidate
IL plus real IO evidence, not a native game cold-load test.
The full release build, material packaging checks and 12-language checks passed;
build/localization logs and final installation hashes are recorded alongside the
evidence. The installed DLL SHA-256 is
`07CAB866E19783D67DB09A3A50802BC5A3667AFD77DBE74DD172D7256D8FBB19`;
PDB SHA-256 is `49CCFE3645277A0AFD23DCFA12E4A9BD80B2C8C739D3EF2AFAC38E6C5F5732BE`.
Original installed DLL/PDB are retained in
`backups/netinitialize-null-20261128-installed`. The isolated 19-file raw-byte replay
environment was relocated to the user's requested
`E:/unused/netinitialize-null-20261128-shared-work`; the task work path is absent.
No process remained from these offline checks.
The user must manually start the game and reach the main menu to verify
that the four missing-lamp/null warnings and this critical exception no longer
occur. No bridge creation is required for that acceptance step.
