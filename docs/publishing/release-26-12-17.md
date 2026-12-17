# Bridge Builder 26.12.17

## Publication

[Bridge Builder on Paradox Mods](https://mods.paradoxplaza.com/mods/160320/Windows)
published 26.12.17 as public revision 30 on 17 December 2026 (UTC+8).
The [release source](https://github.com/Chengxuan-He/CS2BridgeBuilder/commit/dc77cdf81b158656f1d55d4b8634225ac237ea62)
was verified on 17 GitHub branches before submission. The requested exclusion kept
`dev` at `09c91ed2`. The latest response confirmed completed processing, version,
game range, title, description and changelog.

## Changes and metadata

The [English changelog](Changelog-26.12.17.txt) covers conflicting file names, shared
road sections and logging isolation. The [directory planning specification](../specs/persistence-spec.md#road-child-destinations)
describes the tree, execution order, repeated conflict resolution and complexity.
The writer now requires the generation scope's plan. The fallback that created a
second tree and the duplicate native path conversion were removed.

The game reported 1.7.0f1 (1452.d68f) [6384.36357] Windows Steamworks in SceneFlow.log.
The game range remains 1.7.*. Revision 29 of [Bridge Builder](https://mods.paradoxplaza.com/mods/160320/Windows)
matched the maintained three-language description after service formatting.
The local template SHA-256 is 32BE3744264B7C51D2447D520E960E560A7697322C461EBAA829C8BD0F00FD5A.
Creation and management steps, available bridges, optional integrations and deletion
warnings remain applicable. No description edits were needed. The SDK returned all
18 matching official titles and the XML description matched the maintained text.

## Production logging review

Reviewed the 26.12.17.0 Release changes on 0510c0f9 against published source dabf1c35.
The official postprocessor produced MVID 1059a559-911f-4b71-b1e9-8ba401748b0a and DLL
SHA-256 A9EBF7768FA46D914DDF89A1B9B20EC44388C39B6E622C825AF4D94578273A3B.
The logging gate passed before and after processing. The fallback runs on the mod's
own queue. No global handler is required. Path allocation does no per-leaf logging.
Idle, preview, publication, removal and shutdown retain bounded reporting and actionable
file failures. No further logging changes were needed. Queue and fallback fixtures
covered isolation, filtering, overload, recursion, restart and failing or slow sinks.
Actual in-game log volume and frame times were not measured.

## Verification

Passed 80 path checks, 27 dependency copy checks, eight locale checks, 64 metadata
checks, 1,453 tower checks and the localization, publication and diagnostic fixtures.
Independent Windows checks passed 21 offline projects, 16 permission denials with
restoration, cross-volume junctions, long paths and 15 shader compiler cases. All
895 source hashes matched the postprocessed PDB. Evidence is under
`work/release-26.12.17`. Native symlinks, network shares, other hardware, cloud
sessions, in-game rendering, movement, actual DLC combinations and cold reloads
remain unverified.

## Official package

The SDK downloaded revision 30 to `pdx_mods/160320_30` with the game closed.
The service reported 93,306,251 package bytes. All 1,085 payload files
(333,709,317 bytes) matched the postprocessed candidate individually by SHA-256.
After backing up and verifying 1,084 original files under
`E:/unused/release-26.12.17/installed-originals`, the local mod directory was
synchronized from the official download and all 1,085 hashes verified again.
The publication receipt, remote readback and download manifest are retained in
`work/release-26.12.17`.

- Installed PDB SHA-256 319F64A3654A85F52F91EBB4167D7A91BBAA8C2BEA19A3BEECF6FD0916DD0FBB
- Manifest SHA-256 A9FCF1EB2C5FF4D1C4C6CCFAB1B6A182DBEE167173642D85BE23BFDD6508F641
