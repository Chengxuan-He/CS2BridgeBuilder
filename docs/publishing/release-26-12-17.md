# Bridge Builder 26.12.17

## Release candidate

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
