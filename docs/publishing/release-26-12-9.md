# Bridge Builder 26.12.9

## Publication

Published as [Paradox Mods revision 27](https://mods.paradoxplaza.com/mods/160320/Windows), version 26.12.9, on 2026-12-08 at 16:35:37 UTC (2026-12-09 00:35:37 Asia/Shanghai). Final official latest readback confirms Published/Public and Updating=false. The preceding release was revision 26, version 26.12.8.

Release source commit [c79d17f767ddb79748f2a6e2fbf04afede1792b0](https://github.com/Chengxuan-He/CS2BridgeBuilder/commit/c79d17f767ddb79748f2a6e2fbf04afede1792b0) was atomically fast-forwarded to all 18 existing GitHub branches and individually verified before publication. The subsequent record-only commit does not change the published payload.

## Changes and metadata

The [English changelog](Changelog-26.12.9.txt) describes the cold-map bridge-tower material fix. Preview cleanup now preserves an existing native virtual-texture reservation through the public PreRegisterToVT API before releasing the last temporary Surface reference, while retaining balanced Load/Unload behavior. It does not adjust material properties, add delays/retries or require an existing map object to keep the source material registered. See the [lifecycle incident](../archive/incidents/preview-vt-last-reference-20261208.md).

The current official three-language description, including ExtraAssetsImporter compatibility, was preserved unchanged. All 18 linked official titles were verified, and canonical description/XML agree. Remote readback confirms the description and English changelog, title Bridge Builder, version 26.12.9 and game range 1.7.*. Current Player.log reports 1.7.0f1 (1452.d68f) [6384.36357].

## Verification and boundaries

- Actual Release build, official postprocessing with current-game Managed references, portable-path checks, runtime localization and frozen source/payload checks passed. PE inspection confirms the new lease helper and both release methods. MVID: `87f5bb75-3a58-4949-8bc8-ca946386937d`.
- Independent Windows verification passed seven copied projects, including 16 production-source lease assertions, 164 portable migration assertions, 112 prototype-source cases and self-check lifecycle checks. Real ACL denial/restoration, junction/locked-file handling and C/E cross-volume operations passed. All 30 tested production source hashes match the candidate; CodeView/PDB identity matches.
- The user confirmed the lifecycle fix on a cold map before this version-only release build. That confirmation is distinct from isolated native-contract tests. This exact postprocessed package was not tested in game; native GPU, AMD, GeForce NOW, alternate operating systems and network storage were not exercised. Existing build warnings remain.
- The initial SDK attempt failed during the metadata read, before uploading. A fresh no-cache read verified the unchanged baseline; the complete PublishMod workflow then accepted revision 27 once. Backend processing temporarily left the default latest response on revision 26; both explicit revision 27 and final latest readbacks now agree.

## Official download and installation

The official package is 93,234,125 bytes. Native DownloadAndInstallMod installed revision 27 in the existing game cache root at `.cache/Mods/pdx_mods/160320_27`. All 1,085 official payload files, totaling 333,547,444 uncompressed bytes, match the postprocessed candidate individually by SHA-256. This is full payload verification, not an independently retained ZIP-container hash.

- DLL SHA-256: `507CBDEEDC8C34329FD73481F38F6813AEA4EB36E19FB1FC6E63CBB59E901A1C`
- PDB SHA-256: `5E97BAB0C4FEDD797FC21FA425B4B802F77B43AB974C91D85EFC3B7BFDE7E8E0`
- Full official payload manifest SHA-256: `74540ADCBE8CE1929411FC7DCE874C60057B7CEA47AD37834B1560C030BE8FB1`

Previous installation originals (1,089 files, 333,756,638 bytes) were backed up and individually hash-verified at E:/unused/release-26.12.9-installed-originals. Game absence was verified before and after installation. No game or launcher was started/stopped; player assets and city saves were untouched. Independent test environments and publisher build intermediates were archived to E:/unused. SDK receipts, official metadata, build logs, manifests and verification evidence are retained under work/release-26.12.9.
