# Bridge Builder 26.12.8

## Publication

Published as [Paradox Mods revision 26](https://mods.paradoxplaza.com/mods/160320/Windows), version 26.12.8, on 2026-12-08 at 09:49:38 UTC (17:49:38 Asia/Shanghai). Official latest readback confirms Published/Public and Updating=false. The preceding release was revision 25, version 26.12.6.

Release source commit [2035fc85ea33e4cf9beefe1dc57db6cd3d45a618](https://github.com/Chengxuan-He/CS2BridgeBuilder/commit/2035fc85ea33e4cf9beefe1dc57db6cd3d45a618) was atomically fast-forwarded to all 18 existing GitHub branches and individually verified by remote readback. The release includes the previously committed compatibility changes and the Runtime directory reorganization; all 102 relocated production source files remained byte-identical during relocation.

## Changes and metadata

The [English changelog](Changelog-26.12.8.txt) focuses on Extra Assets Importer NetLane placement and Node Controller compatibility. The retired map-instance coloring path has been removed; supported colors use saved asset palettes. Rail-seam scheduling binds fields from the actual geometry-job type, including the newer Node Controller field names.

The three-language description is preserved from the verified official revision 25 template. It contained no map-instance recoloring claim requiring removal. No release-specific fix narrative was added to the description. All 17 linked mod titles were verified against current official SDK listings; XML and canonical description match. Title remains Bridge Builder. Current Player.log reports 1.7.0f1 (1452.d68f) [6384.36357]; the supported metadata range remains 1.7.*. The English changelog and all metadata were verified by remote readback after normalizing server Markdown formatting.

## Verification

- Release build, official postprocessing with explicit current-game Managed references, publication ordering, runtime localization and portable-path checks passed.
- Independent Windows x64 verification passed nine projects, including 35 asset-color assertions on three real-format Surface LOD copies, 164 portable migration assertions, 37 rail-seam cases and self-check lifecycle behavior. Real junctions, locked-file handling, ACL denial/restoration and C/E cross-volume operations passed. All 37 copied production inputs match the frozen candidate.
- Runtime relocation validation passed 46 of 49 affected source-link builds. Three existing test-double dependency failures were reproduced against original HEAD; unrelated legacy generation-diagnostic/pricing/material-state test failures were likewise recorded rather than reported as passes.
- Documentation links passed. Existing nullable/generated-switch/serialized-field build warnings remain.
- Managed native-API stand-ins, container inspection and filesystem tests do not establish native gameplay or GPU rendering. EAI placement and Node Controller behavior on this exact published package have not been rechecked in game. AMD, GeForce NOW, alternate OS/architecture/compiler and network storage remain unverified; no unsupported universal compatibility claim is made.

## Official download and installation

The full official PublishMod workflow accepted revision 26; processing completed before installation. The official package size is 93,231,455 bytes. Native DownloadAndInstallMod downloaded and installed the available revision in the game's existing cache root, at .cache/Mods/pdx_mods/160320_26.

All 1,085 downloaded/installed payload files (333,541,656 uncompressed bytes) match the postprocessed candidate individually by SHA-256. Four additional files are only native SDK patch records and its thumbnail. The SDK does not retain a separately verified ZIP here; the verification is of the complete installed official payload, not a claim of independent ZIP-container equality.

- DLL SHA-256: `746CC62B806F95AD8B6DDFD6C08A65FA9717F8543E85D5072F2DC1AFC8A0A982`
- PDB SHA-256: `032AFDC0C9CB3481CEBD9C228F7C2C867466D8A46E83F9591F714493EC865DBE`
- Full payload manifest SHA-256: `62571C003E54623BFCCC83E03DD39B03C978B7CA8D9A03EDA6557E800A2C0655`

Previous active installation originals (1,089 files, 333,751,369 bytes) were backed up and hash-verified at E:/unused/release-26.12.8-installed-originals. Game absence was verified before installation and afterward. No game or launcher was started/stopped, and no player asset or save was modified. Test environments were archived to E:/unused. SDK receipts, metadata readbacks, manifests and test evidence are under work/release-26.12.8. The record-only follow-up does not change the published payload.
## Description-only compatibility correction

After publication, the compatibility list was amended to include [ExtraAssetsImporter](https://mods.paradoxplaza.com/mods/80529/Windows), whose exact official title was verified from listing 80529, revision 44. An asset-importing purpose category and one link were added in each of the three languages; all other description text was preserved from the current revision 26 template. The canonical description and draft XML are synchronized.

The official SDK patched only longDescription on existing revision 26. Remote readback verifies 18 official links in each language and confirms that version 26.12.8, package size/content identity, release date and changelog are unchanged. No package was uploaded, no revision was created, and no build or installation was performed for this correction. Receipts and field-by-field verification are in work/release-26.12.8/eai-metadata.
