# Card gutter overlap follow-up — 22 November 2026

## Observed failure

The user screenshot `codex-clipboard-e1899f19-279f-45e4-b969-713e5c472ee2.png` shows the selected middle card background bleeding into its neighboring column boundaries and vertical gutter bands. The previous percentage/border-box candidate did not resolve the actual Cohtml failure. This record supersedes any inference of visual success from that candidate's arithmetic checks.

The latest captured UI log has no unsupported-CSS diagnostic for these card rules. The generic `.bb-panel .bb-button` and card selector have equal specificity; the later card rule supplies its own padding. A generic-button cascade override is therefore not the demonstrated cause. The old layout combines percentage-width padded row cells with a zero-width, horizontally growing padded button. Cohtml's treatment of that combination is the current layout hypothesis; there is no live DOM measurement establishing a unique engine defect.

## Candidate

The shared cell keeps its existing percentage width, stable same-parent asset key and empty final-row slots. It has no horizontal padding and becomes a column flex container. The card retains natural content height but no longer uses horizontal flex-grow from width zero. Cross-axis stretch and explicit left/right margins reserve the gutter outside its padded/bordered background. No row wrappers, remounts, image reloads, icon ratio changes, title animation changes or scrolling changes were introduced. Upper/lower networks, styles and management all use this shared cell.

The installed game's stylesheet uses auto-width/margin and stretch layout properties. This supports property availability, not acceptance of this particular composition. The change removes the previously unsuccessful main-axis allocation combination rather than adjusting its percentage again.

## Verification and limits

The release build and twelve-language runtime UI regression passed. Source/cascade checks and 42 viewport/UI-scale calculations preserve equal thirds, outer half-gutters and an eight-game-unit inter-card gap. Card content still uses its natural minimum height; long titles retain the bounded title viewport and selection styles. These checks do not prove Cohtml border geometry, native scrolling or selected-background paint. User in-game visual verification remains required.

Only the shared CSS changes in this increment. The preceding three-color controls, live preview scheduler/material repairs and unrelated bridge repairs are preserved. No game was launched or closed, and no bridge asset was removed or regenerated.

[Evidence](../../../artifacts/card-gutters-20261122/shared/) contains the actual screenshot/log, candidate CSS, source backup location, build/localization logs and bounded arithmetic evidence. Deployment state is recorded separately in its deployment manifest once the game is absent.
