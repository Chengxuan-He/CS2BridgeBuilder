# Bridge Builder 26.12.13

## Publication

[Bridge Builder on Paradox Mods](https://mods.paradoxplaza.com/mods/160320/Windows) published revision 28 on 13 December 2026. The [release source](https://github.com/Chengxuan-He/CS2BridgeBuilder/commit/91589a96e414b1917cb152d0942e21001b4d31ca) was pushed atomically and verified on all 18 GitHub branches before submission. The subsequent documentation commit records the result.

The [English changelog](Changelog-26.12.13.txt) covers multi-select export and deletion, startup recovery, independent dependencies, custom road and Section references, attached supports, save timing, renaming, previews and export failures. The three-language description retains the revision 27 template with multi-select instructions added to the management feature in each language. All 18 referenced mod titles were checked against their official listings. The game log reported `1.7.0f1 (1452.d68f) [6384.36357]`, supporting the declared range `1.7.*`.

## Verification scope

The Release build and official postprocessing produced assembly `26.12.13.0` with MVID `553f13c2-66c9-49ba-9c49-2d76b4d1d91a`. All 910 source hashes, 904 PDB document hashes and 2,174 resource inputs matched. The main run passed 40 test projects and 14 scripts. The independent Windows run passed 22 partly overlapping projects, including directory junctions, with separate cross-volume, permission, locked-file and shader checks.

The player reported normal operation with the preceding local build. Its startup log showed one bridge, zero dependency writes, zero migrations and zero removals. The final postprocessed package was not tested in game. Native GPU behavior, real save reloads, double-deck rail seams, other hardware, cloud sessions, network storage and actual DLC combinations remain unverified on this package. Windows file symbolic links required unavailable privileges.

## Official package

The official latest response confirmed version `26.12.13`, revision 28, public availability, completed processing, the title, game range, description and changelog. The installed files came from the official SDK download after the previous 1,089 files were backed up and hash-verified. The original installation is retained at `E:/unused/release-26.12.13-installed-originals`.

The official package size was 93,337,737 bytes. All 1,085 downloaded payload files (333,814,532 bytes) matched the postprocessed candidate individually by SHA-256. The SDK installed revision 28 in `pdx_mods/160320_28` with the game closed. Evidence in `work/release-26.12.13` includes the submission receipt, metadata readback, independent Windows report and installed payload manifest.

- DLL SHA-256 `12ABF7799D9B8A3EF5860317F8D74B46A8F0528158A3B13645761B240F35A8CE`
- PDB SHA-256 `F35F0F4E8EEC2ECB26B7C5A780C08668EF40916E2679964935002DFE5CBC617D`
- Installed payload manifest SHA-256 `DD270F207ED48F4D211085EFF0C31C08E414195664657D8A0111FFAFBF854444`
