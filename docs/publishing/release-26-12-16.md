# Bridge Builder 26.12.16

## Publication

[Bridge Builder on Paradox Mods](https://mods.paradoxplaza.com/mods/160320/Windows) published revision 29 on 16 December 2026. The [release source](https://github.com/Chengxuan-He/CS2BridgeBuilder/commit/dabf1c356cca3fec3dc5ef3ddac6dbb1c6c23399) was pushed atomically and verified on all 18 GitHub branches before submission. The official latest response confirmed public availability, completed processing, title, version, game range, description and changelog.

The [English changelog](Changelog-26.12.16.txt) covers bridge creation failures with custom roads and movable bridges and the cost of repeated logging. The game reported 1.7.0f1 (1452.d68f) [6384.36357] in SceneFlow.log, supporting 1.7.*. The published revision 28 description matches the maintained three-language template (SHA-256 CAB22AC90E8CC36A6CE546B4F4D94309DE1BF79526226F799A9522292EC0964F). Management and creation instructions, compatibility entries and restrictions remain applicable. These fixes need no new operation or description changes. All 18 official mod titles were checked against the service. The changelog stays separate.

The runtime cleanup removed unused dimension accessors and retained geometry helpers exercised by tower tests. Five retired source files from the previous revision were archived under E:/unused/release-26.12.16/retired. The material footprint audit remains available in the offline tools.

## Production logging review

Reviewed the 26.12.16.0 Release candidate built from the working changes on 648e8ff7. Official postprocessing produced MVID e63ea228-e18f-450f-98dd-21bc3105a1a8 and DLL SHA-256 2D7371306BEB9657F8D21DC6E713EE6321EAF96C820C6003C4E63E2A516CD9D5. The logging gate passed before and after processing. The postprocessed DLL excludes the 12 checked developer capture symbols. The previous Debug control was rejected by the same gate.

The review covered idle updates and unrelated networks, startup, bridge creation and preview, management, removal, shutdown, shared dispatch and UI reporting. The release removes debug capture and per-item timing work, limits repeated warnings and uses bounded background delivery. Keep build identity, actual inspection and migration results, cause and fallback details, and evidence required for pending deletion. The five known channels rotate at first load without a polling worker. Queue tests covered idle behavior, overload, startup ordering, faulting and slow sinks, concurrency and session replacement. No in-game frame time or log growth was measured on the release candidate.

## Verification

The final build passed 45 offline checks, 1,453 tower checks and the additional logging, fallback, generation, topology, material, readback and lifecycle fixtures. All 894 postprocessed PDB document hashes matched. The independent Windows run passed 23 overlapping offline projects, 16 permission denials with restoration and 15 compiler cases. Evidence is under work/release-26.12.16. Native game rendering, actual save reloads, GPU and DLC combinations, cloud sessions and unavailable filesystem environments remain unverified.

## Official package

The official SDK downloaded revision 29 and installed it in pdx_mods/160320_29 with the game closed. The service reported 93,305,008 package bytes. All 1,085 downloaded payload files (333,703,715 bytes) matched the postprocessed candidate individually by SHA-256. The prior 1,089 files were backed up and verified under E:/unused/release-26.12.16/installed-originals. The receipt, remote readback, Windows report and manifest are retained under work/release-26.12.16.

- Installed DLL SHA-256 2D7371306BEB9657F8D21DC6E713EE6321EAF96C820C6003C4E63E2A516CD9D5
- Installed PDB SHA-256 D2A4313E2E65BF00FF3E1401B086309EA40B4F99DA4039BC2D2CA449A7260944
- Installed payload manifest SHA-256 FBC40415506D9D79D15A5C002CE9971FB7DBFDD26FDE941504946A5D11EBAA1B
