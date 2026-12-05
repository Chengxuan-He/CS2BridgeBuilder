# Clark Street preview partition comparison

## Observed stall and correction

The November 21, 2026 captured session completed prepared-material file IO before its last logged road-domain preparation step. That log does not establish material generation as the stall's cause. The selected 126 road faces were not captured for replay.

Inspection found exponential repeated traversal in `MovableRoadLodCache.Tree` when comparing independently constructed appearance DAGs. The correction remembers compared node pairs within each comparison, preserving exact bone, gap and matrix semantics. Existing polygon clipping and bounded GPU planning remain unchanged. Appearance binding now logs beginning, completion and elapsed wall time to distinguish subsequent manual reproduction stages.

## Verification and limits

The actual production appearance constructor and binding method ran in an isolated Unity 2022.3.62f2 process: 18 comparisons and 36 synthetic binding cases covered all three LODs, both appearance roles, and half-width deltas -9, 0 and +5.75. They completed without reproducing the initial binding stall. These are actual source-data tests with synthetic selected triangles, not a replay of the missing 126 faces or game acceptance. A separate managed test covers independent equal DAGs, a deep unequal branch and shared versus expanded graph representations.

The apparent 1-metre width is not a selected-road width defect. The same road's earlier `extensions=False` measurement is 30.5 metres; the later `extensions=True` measurement is the two 0.5-metre edge extensions. The width consumers distinguish those quantities. The applicable half-width delta is +5.75; -9 is only a stress fixture. No width correction was applied.

## Local delivery and evidence

The build passed and the DLL/PDB were installed after confirming the game was absent and verifying independent original backups. Installed DLL SHA-256: `018e09522970125b196f544ac07836e350fa6df96c6ae9d0c9d572cfb20ec58d`. Original-only backup: `E:/unused/clark-preview-installed-a7fb016803cc46879626044120feb698`.

[Captured logs, native probe and deployment record](../../../artifacts/clark-preview-freeze-20261121/) retain the evidence. [Clark fixture and analysis](../../../artifacts/clark-preview-freeze-20261121/clark/) retain source-specific interpretation. The game was not started or closed. The concrete comparison defect is repaired; disappearance of the player's preview freeze remains pending a manual retry.
