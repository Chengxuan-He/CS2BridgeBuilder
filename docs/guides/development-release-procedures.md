# Development and release procedures

These procedures implement the [development contract](../contracts/development-contract.md).
Relocation preserves mandatory order and all existing prerequisites; it introduces no separate policy.

<a id="repository-release-workflow"></a>

## Release workflow

Read the complete [metadata specification](../specs/metadata-spec.md) before release preparation or metadata changes. Apply its publication-date version and same-day suffix rules within the user-authorized release scope; never increment a version merely for a build or metadata correction.
When the user requests a release, complete these four steps in order:

1. Remove redundant and dead code, then build and run the applicable checks using the user's version,
   including one round under the [cross-environment testing contract](../contracts/reading-map.md#cross-environment-testing-contract).
   Do not run this suite on every game startup. Assign one agent per concrete environment; report
   actual results and complete all locally testable cases. Unavailable external coverage does not block GitHub upload or publication or require separate approval; follow the [local coverage rule](../specs/cross-environment-spec.md#local-coverage-and-delivery). Diagnose actual product failures separately.
2. Commit and upload the release code to every existing GitHub branch; verify the remote results.
3. Upload that version to Paradox Mods with a short changelog. Verify that the corresponding version
   is available; an accepted upload that is still processing is not a completed release.
4. Download the corresponding published version from Paradox Mods and replace the local Bridge Builder
   installation with it. Back up the previous installation and verify the installed files against the
   downloaded package. A local build is not a substitute for the Paradox Mods package in this step.

<a id="repository-workflow"></a>

## Workflow

1. Inspect the branch, preserve unrelated changes and read all applicable instructions.
2. Inspect the real archetype and generated output before transformation changes. Missing samples
   leave visual acceptance pending; continue independent implementation without claiming a fix.
3. Work on a suitable branch using offline identification and immutable measured construction data.
   Apply each visual change consistently to the full-detail mesh and every LOD. Follow the
   [generation material branch](../specs/generation-spec.md#generation-core-actual-sequence-and-branches): select original or authorized custom programs through the [custom shader table](../specs/custom-shader-spec.md#custom-shader-table), including the non-Network native conversion scope without runtime material baking.
4. Follow [local installation](#local-installation) for coherent code increments. Documentation-only
   work requires no build, shutdown or deployment.
5. Report automated evidence separately from human near/far, motion and cold-load acceptance.

## Local installation

Apply [section 13](../contracts/development-contract.md#generation-13-deploy-coherent-increments-and-preserve-healthy-assets)
to an authorized local deployment. Keep publication and local installation separate.

1. From the repository root, run `.\tools\Build.ps1 -Configuration Release`. Supply `-GameDir`
   with the installation root if discovery fails. Check the exit status and the new output in
   `src/BridgeBuilder/bin/Release`. Preserve the source revision and build hashes.
2. Ask the player to save and close the game. Verify that `Cities2` is absent before replacing
   files. Follow the [manual-start rule](../constitution.md#repository-game-and-launcher-startup-is-manual).
3. Inspect [Install.ps1](../../tools/Install.ps1) and confirm its target matches the active
   profile. The script targets the current Windows user's LocalLow game directory under
   `Mods/BridgeBuilder`. Its `-GameDir` argument selects the game binaries for the build.
   The script also removes the exact legacy `Mods/BridgePrefabGenerator` directory if present.
   Back up the affected originals, including that directory if present, before installation.
   If the profile differs, resolve its active mod location before copying any files.
4. For the verified default target, use `.\tools\Install.ps1 -SkipBuild` to install the
   Release output just checked. Without `-SkipBuild` the script rebuilds. Compare installed
   DLLs, UI files, icons and prepared materials with their respective source files by hash.
   Preserve healthy bridge assets. Scope any necessary recovery to demonstrated incompatibilities.
5. Ask the player to launch the game for native acceptance. Check the loaded build identity
   and record the player's observations separately from the offline test results.

<a id="generation-current-repository-checklist"></a>

## Current repository checklist

1. Extract and hardcode construction data from the correct real prototype; generation must not
   require another player to possess the developer's original prototype files.
2. Supply the necessary resource graph through permitted sources and independent persistence.
3. Generate the selected road, native motion, attachments and all LODs with correct part transforms.
4. Preserve native attributes, [material contract section 2](../specs/material-spec.md#material-2-preserve-source-resolution-and-pattern-scale)'s mapping-specific density and original road bones; do not cut receivers for paint. Check the [custom-material boundary](../specs/material-spec.md#custom-materials-are-limited-to-movable-bridge-roads): prototype materials are retained unless the [custom shader table](../specs/custom-shader-spec.md#custom-shader-table) and scoped conversion rules require a different representation; non-Network conversion preserves appearance without runtime baking, native dependency snapshots are complete, and owners contain no shader copies.
5. Integrate routing, UI and all supported languages; preserve fees, unlocks and identities.
6. Build/deploy coherent increments and scope any necessary recovery to affected owned assets.
7. Verify actual geometry, saved references and native behavior; label pending visual/cold-load checks.

