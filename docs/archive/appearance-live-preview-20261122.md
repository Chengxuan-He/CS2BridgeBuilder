# Appearance live-preview repair — 22 November 2026

## Delivered behavior

Create and Manage use one native appearance box with three editable selectors, including saved palettes. Inactive source-mask channels remain palette values without invented rendering coverage. New palette, Copy, Paste and Reset share one horizontal row. The creation box is top-aligned, positioned 5% of the right pane width to its left, and measured to content height within the available parent height. Shared road, style and management cards use border-box thirds, internal gutters and shrinkable content.

Every native picker change sends a scoped draft independently of the native close/commit action. The retained renderer publishes completed current-selection frames monotonically while coalescing later edits. The UI retains its decoded front image while loading a hidden back image, then swaps on load. Later selections reject earlier image callbacks. No color-update spinner replaces the retained front image.

## Material diagnosis and correction

The generated network shader reads instance-color properties in its DOTS variant, whereas the ordinary MeshRenderer used by the preview reads the existing UnityPerMaterial palette vectors. The previous preview wrote instance properties only. The repaired path updates the retained private material palette vectors for eligible network structural slots and reapplies them after source texture-binding refresh. It preserves each slot's alpha. Native object property blocks receive linear RGB through SetVector, retaining source alpha. Road slots remain outside the structural palette set. No geometry, material, texture or shader creation occurs during these color edits.

The existing explicit principal-role profiles and structural graph traversal remain unchanged. They traverse source-owned overhead pieces, their object/LOD descendants, and structural pillar objects. This repair does not fabricate eligibility for zero-mask models or recolor selected-road materials.

## Verification and limits

- Release build, twelve-language UI regression, JavaScript syntax and changed-document relative links passed.
- Executed actual BridgeAppearance and ModelPreview functions in a React/binding harness: three selectors, 25 draft updates before one close commit, native preset callbacks, retained front/back switching, intermediate publication and stale-selection rejection passed. This does not establish Cohtml layout acceptance.
- Loaded the production assembly in isolated Unity and exercised draft state, render-resource palette writes and stage property application. Two structural material slots with different source alpha, an unrelated road slot and an object property block passed 100 edits. Material, mesh and camera identities/counts remained unchanged, geometry remained unchanged, and reset restored uniform principal RGB while preserving slot alpha. The fixture uses a diagnostic shader for property transport, not the actual network shader's GPU pixel output. Native Editor teardown crashed after the complete successful functional report; it was not a clean Editor exit.
- A separate real-network-shader GPU probe produced no raster output because its synthetic composition input was insufficient. It is inconclusive, not a pixel-color success. The actual shader's DOTS/non-DOTS consumer distinction is source-backed.
- The first property fixture incorrectly passed null to a non-nullable ColorSet parameter for reset. That represented a zero-valued palette, not the production reset operation. The corrected fixture passes the principal palette, matching the real reset contract; both reports are retained.

Actual in-game dragging, image continuity, all rendered structural parts, card spacing and picker layout still require user acceptance. No game was launched or closed. The unrelated Burrard InvalidShape investigation is not resolved by this delivery.

## Evidence and deployment

[Shared evidence](../../artifacts/appearance-live-fix-20261122/shared/) contains source snapshots, build and localization logs, executable harnesses, both native fixture reports, editor logs and the deployment manifest. [Native GPU investigation](../../artifacts/appearance-live-20261122/native/) retains its bounded result.

The installed DLL SHA-256 is `F61272483459CAADC38CF681D4AFCF70D5F78AFCD4DF8C90B19FD099D2099756`. Four installed originals were backed up to `E:/unused/appearance-live-installed-bfca65438ca246fd95c58170946fde77`; DLL, PDB, MJS and CSS then matched the release output hashes. Cities2 was absent immediately before installation. No bridge assets were removed or regenerated. Existing assets receive the preview/UI changes without regeneration.
