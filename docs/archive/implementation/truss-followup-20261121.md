# Burrard bearing placement and arched double-deck follow-up

## Observed input and changes

The player's saved Approach owner `b2670826f-28e2-4b26-a27c-82bbc8ae23e6`
uses Road Builder source `r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`,
with an elevated width of 22.5 m and no sidewalks. Its retained steel reaches Y=0.
Decoding the installed highway lane Geometry gives Y=-0.20000076293945312;
the selected elevated bottom Geometry is at Y=-2. This explains the observed
cross-brace overlap without attributing it to an incorrect source member height.

The selected-road context now captures the native composition's lower height during
its existing elevated width resolution, before bridge-owned structure is added.
The separate extension-width read cannot overwrite that value. Approach places
its complete structural section and its pier at this same native offset, preserving
all local geometry and their measured bearing contact. No highway-specific delta,
runtime mesh classification or source material change was introduced.

ArchedTruss (Pitt) now uses its measured double-deck construction and explicit
recorded +10 m auxiliary arrangement with linked end offsets. It appears in double-deck
mode, alongside the already implemented Hollow variant. Both selected networks use
the common native auxiliary assembly. Hollow geometry and original palettes remain
unchanged. Source-specific full-LOD adaptation is recorded by the bridge agent.

## Verification and limits

- Production build, embedded-resource, material and portable-path checks passed.
- All twelve locales, 112 recorded-variant checks and 25 compiled unlock routes passed.
- The production BridgeRoadContext source-linked test verifies primary width/height
  capture, independent extension reads, clone/preview retention and request disposal.
  Native width IO is substituted in that test.
- The compiled production AttachSecondDeck method passed for both ArchedTruss and
  Hollow in an isolated Unity editor using native synthetic selected-road Prefabs
  and each style's actual metadata. It verifies double-only admission, independent
  selected-network cloning, +10 m reference planes, linked ends, native placement,
  service and Bridge components, retained sections and unchanged source. This run
  exited normally.
- Two separate attempts to run the captured road through native ECS composition in
  the isolated editor failed with null native collection access: first at
  NativeArray.ToArray, then CalculateCompositionPieceOffsets. Neither is a passed
  native height test. Their source and logs are retained. The decoded installed
  Geometry and inspected native height/offset aggregation are separate evidence.

No game was launched or controlled. New generated near/far appearance, both levels'
traffic/pathfinding, placement and save/cold-load acceptance remain manual. Existing
generated owners are preserved and are not rewritten by installing this candidate.

## Retained evidence

- [Shared captures, probes, build, tests and deployment](../../../artifacts/truss-followup-20261121/shared/)
- [Approach bearing comparison](../bridge-styles/DIYTrussApproach/bearing-clearance.md)
- [Arched source and double-deck evidence](../bridge-styles/ArchedTruss/)
- [Earlier Hollow integration and native endpoint tests](truss-fixes-20261121.md)

Deployment.json records the original DLL/PDB backup, installed hashes and verified
game absence. No installed materials or generated-owner files were changed.
