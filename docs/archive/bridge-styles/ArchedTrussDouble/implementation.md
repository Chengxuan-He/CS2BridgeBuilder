# Combined arched and straight truss implementation evidence

The first assembly recorded below was superseded after native gameplay exposed lateral section packing and the user required matching upper/lower bay density and actual lower-bearing piers. See [the gameplay repair record](gameplay-repair.md) for the current implementation. Earlier geometry-only results did not detect native section packing and are not acceptance evidence for the reported fault.

## Source and requested assembly

The user's final 2026-11-21 asset inspection distinguishes original single-deck `ArchedTruss` from a new combined two-deck style, `ArchedTrussDouble`. This assembly uses both complete original modules from installed mod 142603 version 3: PittTrussBridge above, TrussBridgeHollow below. Their independent source identities, complete six-LOD resource closure and material provenance remain in the [source inspection](../ArchedTruss/implementation.md). The assembly is user-requested; no serialized source-parent relationship is asserted.

Pitt's single-deck recipe is restored byte-for-byte across all 21 geometry resources. Its original arch, hangers and portal shape receive no extra vertical extension or displacement. Hollow retains its independently measured two-interface adaptation and upper-primary coordinates described in the [rebase record](../ArchedTruss/upper-primary-implementation.md). Original gold Pitt and white Hollow palettes remain separate, including their original alpha and three color channels. No recoloring or texture baking occurs.

## Placement and ownership

The upper primary selected network reference is Y 0; the lower auxiliary selected network reference is Y -10. Hollow's upper and lower chord surfaces are Y -0.5 and -10.5. Pitt's original hanger attachment is Y -0.5, meeting the upper Hollow chord. The original Pitt reference opening is 15.4364013671875 m and outer envelope is 21.24267578125 m. Hollow adapts to that same selected width using its existing independently measured width recipe, preserving whole side members.

Each full source piece occupies the same native edge, normalized using its own recorded source extent: Pitt 141.3125 m and Hollow 57.5 m. No repeats, overlapping end modules, invented approach or intermediate nodes are introduced. Pitt owns the preferred bridge span length. The source's slight LOD2 arch endpoint overhang remains, rather than truncating source faces to an arbitrary common box. Separate owned overhead sections and separate complete render/LOD/material chains prevent one part from replacing the other.

The style wrapper reuses immutable source recipes. It appends Hollow after Pitt with distinct owned names, then restores Pitt's measured preferred span in Bridge metadata. Shared integration supplies two native selected-network compositions, lower auxiliary end connections and bridge naming. This record does not establish traffic acceptance from geometry alone.

## Offline verification and limits

[Checks](composite-check.json) record both parts' bounds, original palettes and triangle counts at each LOD after the common reference-width mapping and native longitudinal normalization preview. Combined triangles are 29804, 16166 and 4117. [All-LOD views](composite-all-lod.png) are untextured geometric evidence. [Restored recipe verification](../ArchedTruss/restored-single-offline-check.json) preserves every original ordered face and coincident seam, verifies vertical frame transport and checks reference/8/16/32/48 m widths. Hollow's 25 regenerated resources are unchanged from its accepted offline upper-primary recipe.

The original far Pitt representation shortens/removes hanger portions; this inherited LOD difference is retained. Offline views do not prove selected-road surface fit, native rendering, clearance for arbitrary vehicles, two usable end-to-end routes, preview, saved-load independence or cold loading. Native placement and both levels' traffic remain pending actual game samples. No game was launched or controlled for these checks. Shared integration records packing, compilation and deployment separately.
