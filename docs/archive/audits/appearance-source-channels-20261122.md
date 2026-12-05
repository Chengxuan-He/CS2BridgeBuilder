# Source appearance channels and native panel transitions

## Scope and finding

This 2026-11-22 repair addresses Burrard's initial three-color source, the selector row inset,
and native appearance-panel entrance/exit behavior. It does not repair the separate pending
Burrard InvalidShape report or modify bridge geometry, masks, textures or selected roads.

The retained [source assembly](../../../artifacts/diy-truss-20261121/assembly.json) names the
complete source `VancouverTrussBridgeComplete`. Its file is
`VancouverTrussBridgePillar_dd33ae1f4c4c03b9056d31627662bf4c.Prefab`. Mesh order is:

1. `VancouverTrussBridgePillar Mesh`, CID `b1602d6793c89f776a133fa6f6b6dcec`.
2. The same pillar/portal mesh at the other end.
3. `VancouverTrussBridge Mesh`, CID `e3c6c57b878600f8231267ace110b64d`.

The old generated default role selected the steel span. Its secondary and tertiary values
are authored zeros; applying those RGB values uniformly made the portal's corresponding
regions black. For the complete original asset, native appearance begins with the first
portal mesh. Its bindings are identity `[0,1,2]` and its complete palette is:

| Native selector | Original resolved RGBA |
| --- | --- |
| Primary | `(0.94, 0.860100031, 0.6204, 1)` |
| Secondary | `(0.326600015, 0.40664, 0.46, 1)` |
| Tertiary | `(0.52, 0.79552, 1, 0)` |

The latest user requirement selects that original complete-asset appearance entry. Therefore
the uniform initial primary changes from the child steel's blue-gray to the source portal's
pale gold. This is an explicit source-role correction, not a color estimate or a palette
assembled from unrelated parts. The role is `DIYTruss-1-LOD0`; split portal solids retain the
same original ColorProperties. [Extracted role evidence](../../../artifacts/appearance-channel-motion-20261122/shared/source-role.json)
includes the assembly hash.

## Channel consumption and ownership

The fresh installed-package [complete source channel map](../../../artifacts/appearance-channels-20261122/catalog/complete-bridge-channel-map.json)
records package SHA-256 `c25192cf278662e3471edeb27d95c054a84430723eeebe0f608e14814e78f9c7`,
original mesh order, bindings, palettes and all-LOD membership. Its
[channel-location image](../../../artifacts/appearance-channels-20261122/catalog/portal-channel-locations.png)
identifies R on portal crossbeam decoration/upper bands and steel; G on the central long roof
and tower caps; B on the central infill/window area below the roof. Foundations have no tint mask.
The tertiary source alpha remains zero without removing that real B-channel coverage.

[Original UV mask coverage](../../../artifacts/network-recolor-20261121/trusskit/portal-part-mask-coverage.json)
shows portal columns use R, foundations use no RGB tint mask, and the upper portal assembly
uses R/G/B. [Whole-source coverage](../../../artifacts/network-recolor-20261121/trusskit/whole-source-mask-coverage.json)
shows the steel span uses R. These observations cover all three source LODs; they are pixel-center
UV coverage evidence, not new GPU sampling proof. The repair does not change those masks or
rebind their channels.

Production `BridgeAssetPalette.Read` calls native `ColorProperties.GetColor` once per resolved
channel. Generated root storage uses identity bindings. UI edits, preview vectors and committed
palettes keep the three indices separate. Preview object writes restore each render's authored
alpha; network material writes retain each slot's alpha. Placed-object writes retain each native
MeshColor entry's alpha. The principal's tertiary alpha zero therefore does not replace another
part's authored alpha or disable a different part's effective channel.

Existing explicitly saved palettes remain authoritative. Reset uses the corrected complete
source palette; new creation uses it initially. This change neither deletes existing assets nor
silently overwrites player colors. Same-owner commit, new-placement and persistence paths remain
the shared paths; another generated owner is unaffected.

## UI change

Both main and preset fields now pass the original RGBA to the native ColorCustomizeField instead
of forcing opaque swatches. RGB callbacks still preserve alpha. The selector row uses the native
toolbar's 15rem horizontal inset. Always-three-fields, horizontal toolbar, retained decoded preview
front buffer and color-only redraw behavior remain in place.

Both views use public native TransitionCoordinator and ClassNameTransition with the native panel
transition theme and public panel-content opacity class. The coordinator retains the last valid
appearance snapshot while exiting. The parent remains mounted for the native 150ms exit and
becomes noninteractive; it does not receive an additional whole-window scaling effect. Palette
revisions do not key/remount the transition. Management keeps the appearance wrapper mounted when
selection disappears so its exit can finish. Native installed export identities and the UI bundle
hash are in [native-ui-exports.json](../../../artifacts/appearance-channel-motion-20261122/shared/native-ui-exports.json).

## Verification and limits

- Release build and existing resource/material/path guards passed.
- All 12 runtime localization checks passed.
- The bounded fixture compiles the production profile/palette source against minimal managed
  graph stand-ins. It checks steel-first traversal and reverse portal order, all 24 structural
  render/LOD entries, unrelated-render exclusion, complete portal defaults, saved custom
  precedence, Reset, failed-commit restoration and a nonidentity binding resolved once.
- The JavaScript harness tests all three real source values independently through draft/commit,
  source alpha, preset behavior, retained exit/reopen content and stable transition identity.
- The retained-front preview harness passed. These are source/function tests, not Cohtml paint.
- Earlier actual native [PrefabAssetWriter roundtrip evidence](../../../artifacts/asset-recolor-20261121/native/palette-report.txt)
  proves three distinct RGBA values survive Save/Unload/Load/Read. This repair changes no serializer;
  that prior result is reused, not presented as a fresh city-load test.

The [shared evidence directory](../../../artifacts/appearance-channel-motion-20261122/shared/)
contains logs, runnable bounded fixtures and the task-only diff. No new Unity/GPU fixture or game
session was run. Actual in-game selector-region effects, near/far appearance, motion and animation
layout remain human acceptance checks. Existing saved palettes may need Reset to display the
corrected original default; no geometry regeneration is needed.

## Local delivery

[Deployment record](../../../artifacts/appearance-channel-motion-20261122/shared/deployment.json)
records two absent-process checks, original-file backup and all four installed hashes. Installed DLL:
`FD9ED3EB4F574424C07F204413368403C91C1E7AB3624F3243F5BBEFA3EE8167`.
Only DLL/PDB/MJS/CSS were installed. Original files are retained at
`E:/unused/appearance-channel-motion-installed-308de1b92b374741a2c749edf247b3b4`.
The game was not launched or terminated.

The [environment move record](../../../artifacts/appearance-channel-motion-20261122/shared/environment-move.json)
confirms the shared task directory was moved to `E:/unused` after process/reparse checks:
66 files, 2,253,803 bytes, with identical archived count/bytes and the original path absent.
