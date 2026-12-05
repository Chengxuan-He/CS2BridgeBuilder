# Cohtml card width and palette anchoring

## Observed failure

The 2026-11-22 user screenshots show adjoining three-column card backgrounds with nearly
no horizontal gutter, despite previous CSS-only repairs. The installed CSS and MJS exactly
matched the inspected source (CSS `57A36345DEB23C0A2624A030C96A81EB95FC1126E6BF1586E3076FB89C815A2C`,
MJS `FBD98BADCE74A02012A83B2334A888B479DA6BFE7FA0481F4BF6252C4E6073AF`). This was not
evidence of an installation still serving an older file.

The captured real `UI.log`, line 186, reports `Unsupported CSS property detected: box-sizing`
at 15:50:42. Earlier tests ran Chromium, whose border-box sizing and flex stretch behavior
could not establish Cohtml behavior. The old shared CardGrid used percentage cells and an
auto-width, stretched, horizontally padded button with margins. It did not assign the final
button width. There is no native VirtualList or virtualized wrapper in this path.
No live DOM rectangle capture existed in that installed version; the exact old computed
button rectangles were not available. The parser warning establishes the unsupported sizing
assumption, not an attribution of every screenshot pixel to one CSS declaration.

The palette used `right:105%` relative to its containing block. This did not explicitly use
the requested complete right-pane outer width. The latest instruction also moves management
appearance from embedded content to the same dependent external window as creation.

## Candidate change

All four lists use their measured local `clientWidth`, subtract two independent 8rem gaps,
and assign equal explicit pixel widths to both cells and buttons. Horizontal button padding,
border and margin are zero, so content-box and border-box arithmetic agree. One local pixel
is reserved before division because integer clientWidth can round a fractional width upward.
Existing stable keys, images, filtering, scrolling and title animation remain in place.
Measurement occurs at render/layout changes, resize and a bounded eight-frame initial settle;
there is no permanent frame polling or state-driven measurement loop.

Both appearance windows attach directly to the right-hand pane. Their left offset uses the
actual panel outer width plus 5% of the parent outer width, accounting for the parent's border.
Top outer edges align. The native transition scales about the top-right anchor, preserving
that alignment during entry. Existing color editing, preview, persistence and renderer paths
are unchanged.

A bounded `[BridgeBuilder.Layout]` console report captures actual rectangles for the first
eight list/palette layout completions in a UI session. It reads layout only, does not validate
or reject it, and performs no persistent scan. These future Cohtml reports can distinguish
native layout from the offline fixture if another screenshot shows a remaining failure.

## Verification and limits

The production CardGrid/CSS fixture passed 1200 combinations of widths, rem sizes, transforms,
empty/partial lists, loading state and scrollbar visibility. Button and cell widths and actual
background gaps are asserted with both content-box and border-box controls. Title baseline,
selection, endpoint animation and retained DOM checks passed. Eighteen dropdown cases passed.
The production palette positioning helper passed 216 cases across both views, parent padding
and borders, fractional widths/scales and entry scaling. Rectangle comparisons allow one local
pixel for integer DOM size rounding. Release build and all twelve runtime localization checks
passed. DLL/PDB contents are unchanged; MJS/CSS contain the repair.

These are offline browser and source checks, not Cohtml visual acceptance. Cities2 PID 17204
was running when the candidate finished, so installation was held for the player's exit.
No game or launcher was started or closed. Existing generated assets and the separate original
object-color investigation were not modified.

Evidence and candidate hashes: [card-width artifacts](../../../artifacts/card-width-20261122/shared/).
The canonical requirement is [list layout](../../specs/ui-spec.md#list-layout-and-refresh) and
[bridge color editing](../../specs/ui-spec.md#bridge-color-editing).
