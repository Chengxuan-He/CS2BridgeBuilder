# Truss repairs and non-Network double-deck integration

## Delivered implementation

This local candidate retains original source colors. No material program, palette conversion,
texture or prepared-material payload was changed. Hollow retains its authored white palette;
Pitt and Burrard retain their respective original palettes. An earlier intentional recoloring
proposal was cancelled by the user and is not part of this candidate.

DIYTruss is displayed as Burrard Street Truss Bridge; the separately measured lower approach
module is DIYTrussApproach, displayed as Burrard Street Approach Bridge. Both stable IDs bind
to source mod 136135, whose published title is unchanged. Both names cover all twelve UI languages.
The existing central arch remains ArchedTruss; no duplicate central-arch style was introduced.

ArchedTrussHollow is a double-deck-only style. Its immutable recipe positions the lower and
upper structural road interfaces at 0 m and 10 m, respectively, after normalizing the measured
lower source datum. All three source LODs use the recorded vertical frame transform as well
as the existing width transform. The ordinary native auxiliary path creates a separate clone
of the selected upper network at +10 m, retaining that selected network's section/seam data,
PlaceableNet and ServiceObject, while the lower network owns the bridge structure. End offsets
are linked using the inspected native double-deck arrangement. Recorded static variants no
longer dereference a nonexistent live donor while attaching this second deck.

The non-Network specification now requires two traversable decks and defaults to 10 m between
native network/deck reference planes when the user has not specified separation. General
section 11 links to that scoped rule. Selected roads retain their authored local cross-sections,
including crown, curbs and rails. The automated fixture verifies the native reference-plane
offset and immutable structural interfaces, not every possible road mesh or in-game appearance.

## Verification and limits

- Production build and portable-path checks passed; 2073 numerical resources verified.
- All twelve localization checks passed with 46 styles; 110 recorded-variant checks and
  103 source-prerequisite checks passed.
- Compiled permanent unlock dispatch passed for all 25 recorded catalogue routes.
- The isolated Unity fixture executed the production AttachSecondDeck method with synthetic
  native road Prefabs. It verified private cloning, one auxiliary at +10 m, linked endpoints,
  selected section retention, native placement/service and bridge behavior, and unchanged input.
  Its first run lacked the native AssetDatabase resource map; the second supplied an empty
  in-memory native map and passed, followed by normal editor shutdown.
- Separate native endpoint fixtures verified four owned-node connection cases and four endpoint
  snaps at both levels, with four owned-edge rejection controls. Their assertions completed,
  but editor teardown crashed; these are bounded method results, not a clean whole-process run.
- Source-specific portal, approach, complete LOD and frame checks are retained in the linked
  style evidence. No game was launched or controlled. Actual generated traffic/pathfinding,
  selected-road surface contact, near/far rendering and save/cold-load acceptance remain manual.

The formerly emitted blanket warning that an auxiliary cannot connect was inaccurate: inspected
native tools distinguish supported endpoint connections from owned mid-edge editing restrictions.
The change removes that warning; it does not relax native ownership or placement constraints.

## Evidence

- [Shared build, regression, native fixture and deployment records](../../../artifacts/truss-fixes-20261121/shared/)
- [Native endpoint evidence](../../../artifacts/truss-fixes-20261121/native-support/)
- [Hollow geometry and source-color evidence](../bridge-styles/ArchedTrussHollow/doubledeck-implementation.md)
- [Burrard main span](../bridge-styles/DIYTruss/)
- [Burrard approach](../bridge-styles/DIYTrussApproach/)

Deployment.json records installed hashes and the backup of the preceding local unlock-fix
DLL/PDB. Existing generated owners and installed material payloads are preserved. Deployment is
not proof of the pending native acceptance cases above.

The [subsequent bearing and arched double-deck repair](truss-followup-20261121.md) records the next local candidate and its separate evidence.
