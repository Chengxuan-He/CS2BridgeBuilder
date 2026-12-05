# Parisian relative deck-height adjustment

## Implementation scope

The requested road-to-structure change is -0.5 m. The selected native road and its
connection height remain unchanged. Offline authoring translates every structural
origin by +0.5 m, including the continuous arch and both rigid endpoints at all
three LODs. This is a relative adjustment, not a translation of the entire bridge.
The measured original slab remains source Y = 20; the requested construction datum
is Y = 19.5. The generator retains its original selected-road LowerHeight placement.
The derived arch HeightRange is [-7.391249179840088, 0.5].

The nine Origins resources and the Parameters resource contain the adjustment.
No runtime correction pass, road composition change, material conversion, icon
change or saved-owner migration was added. Existing healthy owners remain untouched.
Preview and formal creation consume the same recorded generator and resources.

## Reproduction and evidence

The source is the installed 135754 revision 4 archive identified in
[the retained source record](implementation.md). Its SHA-256 is
`4023c3ac8e6350ee7aa1b0d224e07854a6c8320d70d93ae08b66f3e9b985d59f`.

[The evidence manifest](../../../../artifacts/deck-height-20261201/parisian/evidence.json)
contains explicit replay commands, source identity and acceptance limits.
`DIYParisianDeckHeight.py` folds the datum into the preserved original recipe;
`DIYParisian.py` independently reconstructs the requested datum from native source.
The baseline numerical files are retained under the evidence directory's `before/`.
Fresh extraction with the current numerical runtime changes minor pre-existing
frame and X/Z rounding; integration retains those old bytes and changes only Y.

The [recipe comparison](../../../../artifacts/deck-height-20261201/parisian/recipe-diff.json)
verifies all nine structural meshes, unchanged X/Z and 73 byte-identical other
numerical resources. The [native-source replay](../../../../artifacts/deck-height-20261201/parisian/replay/verification.json)
retains 1652, 1652 and 696 original faces at LOD0/1/2, with maximum reconstruction
error 1.9073486328125e-6 m and zero interface residual across the tested widths
and slopes. The [captured native-matrix check](../../../../artifacts/deck-height-20261201/parisian/native-fixed-contact.json)
passes 144 endpoint/LOD cases with maximum residual 2.1779318846171236e-6 m.

## Acceptance limits

These are offline construction and captured-matrix results, not live preview,
native placement, traffic, collision or saved-load acceptance. Shared integration
owns inventory refresh, build and deployment. No game process was started or
closed and no installed source or saved bridge was modified. No user-visible
strings changed; existing localization is unaffected. The change introduces no
runtime paths, platform assumptions or persistence format.
