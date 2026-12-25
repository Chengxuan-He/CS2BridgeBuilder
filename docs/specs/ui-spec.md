# Native interface specification

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="repository-native-game-ui-windows"></a>
<a id="project-native-game-ui-windows"></a>

## Native game UI windows

See the [update notice specification](update-notice-spec.md) for the save-load dialog.

All UI windows must be created through Cities: Skylines II native UI APIs and components.
This includes panels, modal dialogs, confirmation/message windows and file/directory pickers.
Do not substitute custom HTML/CSS window shells or operating-system dialogs for native game
windows. Mod-specific content, localized labels and bindings may be composed inside native
containers; styling alone does not make a custom window native.

Use the native window lifecycle, focus and input handling. Use native backdrops for modal
dialogs only. Bridge preview detail uses two fixed native panels and the
[preview window input rules](preview-spec.md#preview-2-preview-identity-and-entry-points). File or directory
selection must use the game's native picker interface rather than only a text field. Inspect
the installed game's API and existing native usage before choosing an interface; do not invent
unsupported calls. For example, the export flow uses `cs2/ui.ConfirmationDialog`, native input
and button components, and `DirectoryBrowserPanel` with mod-owned `WidgetBindings` and
`EditorWidgetListRenderer` inside the native directory-picker panel/backdrop theme,
with native `FocusRoot`, `AutoNavigationScope` and `BackConsumer`. Do not put the directory
page view in a message dialog text slot; it needs the native picker layout constraints. The options-only directory browser
does not update while the options screen is closed; do not use it for gameplay dialogs.
Keep dialogs out of non-interactive parents that suppress pointer events. Verify clicking,
text entry, selection, cancellation and confirmation in game before claiming interaction works;
compilation alone is insufficient. The computer-use prohibition still applies.

<a id="generation-creation-picker-ordering-and-categories"></a>

## Creation picker ordering and categories

Order the upper network, lower network and bridge-style cards by their displayed names using the
active game language's dictionary order. Use the stable ID as the ordinal tie-breaker. Refresh
ordering on a language change. A network card and its type filter use the same native network
category, regardless of the provider. Keep Road Builder provenance for identity, custom labels and
import. The bridge-type filter uses explicit structural families keyed by stable style ID. Combine
the selected family with search and the existing single/double-deck eligibility rules. Build the
family options from the installed styles that match deck mode and search, before applying the
selected family. Always offer All, including when no styles match. If the selected family disappears,
reset it to All. An admitted style contributes its family in every compatible mode automatically.
Extradosed styles retain their display names and share the cable-stayed filter. Filtering
the visible list must not change the selected asset or the player's custom bridge name.

## Dropdown dimensions and interaction

Every mod-owned filter dropdown, including network type, bridge family and management mode,
availability and style, shows exactly seven complete options at its maximum height when at least
seven options exist. With fewer options, it fits precisely the available count without blank rows.
All counts include All where present. No eighth partial option or clipped seventh option may be
visible at either scroll boundary. Use uniform border-box row heights; count padding, borders,
inter-row spacing and scrollbar space explicitly. Popup padding and borders belong outside the
option viewport. Row and viewport dimensions must use the same layout/scaling coordinate system.

Longer lists retain native vertical scrolling and access to every option. Both scroll limits
align to complete rows. Preserve this behavior at fractional UI scales and with translated labels.
The popup shares the trigger's width, keeps its full visible rows inside the screen and opens above
the trigger when the lower edge cannot accommodate it. Position the popup within the viewport
rather than clipping rows to resolve an edge collision. Selection updates only the corresponding
filter and closes the menu; leaving its focus scope or pressing Escape closes it. The trigger
exposes its expanded state and the list exposes its selected option. Long option text retains
access to its full localized label.

<a id="generation-full-published-source-mod-names"></a>

## Full published source mod names

Retain the style's complete [ordered required-source array](cross-environment-spec.md#dlc-and-mod-compatibility),
with both dimensions in declaration order. Every UI source annotation displays only
the primary dependency `dependencies[0][0]`, even when using an alternative donor,
including catalogue cards, tooltips, details/settings and saved-bridge source presentation.
Do not append later dependencies or move them into a source tooltip. An empty array displays
the localized base-game label. The first source retains its complete official title and localized
prefix, with full-text access when its compact label is truncated.
This presentation choice never removes, reorders or bypasses prerequisites: catalogue admission
and preview/creation eligibility require a matching donor and one active member of each group. Search and filters retain their
documented name/identity semantics; a hidden dependency is not an additional displayed source.

Every user-visible source-mod label must use the full official title published on Paradox Mods.
This applies to all bridge styles and source assets, including native-network and non-Network
prototypes, catalogue cards, details/settings, saved-bridge source presentation and alternate/error
paths. Never substitute a numeric mod ID, package/folder/prefab name, technical alias or shortened
name. Preserve an author's abbreviation when it is part of the published full title; do not invent
its expansion. Localize the surrounding Mod/source prefix in every supported language, not the
publisher's title. Preserve user-entered bridge names and existing native DLC localization.

Verify known source titles by web search on Paradox Mods and the official mod page/API. Record the
exact title, mod ID, URL and verification date as evidence; when search indexing fails, record that
fact and the successful official-page/API verification separately. Local SDK/cache metadata may
supply the published title at runtime, but is not a substitute for the required development-time
web verification. Do not claim a local name has been externally verified when it has not.

Keep IDs for ownership, prerequisites, binding and persistence; display names must never become
source-selection keys. Use the full official title from the matched native mod metadata, with
verified recorded titles when required metadata is unavailable. An unresolved title uses an explicit
localized name-unavailable label, not the ID or a guessed expansion, and does not add a generation
or availability gate. Preserve the complete title in existing tooltips or equivalent accessible
full-text presentation when the compact card truncates it. Audit all source-label producers and
consumers together; do not repair only one bridge's card or rewrite healthy assets merely to update
a display label. Follow the [UI source presentation design](ui-spec.md#generation-full-published-source-mod-names).

<a id="generation-registered-style-behavior-parity-for-testing"></a>

## Registered-style behavior parity for testing

All registered bridge styles must use identical UI and operation behavior regardless of implementation
completeness. This requirement applies to fixed and movable styles.

- Never display a notice, warning, tooltip, badge, placeholder or other message stating that a bridge
  style is unfinished, incomplete, not ready or still under development. Its messages and notification
  behavior must be identical to those of completed styles.
- Do not disable creation, create-and-build or preview for any registered style because its
  implementation is incomplete or its generator is not connected. Do not hide such styles or prevent
  their requests from reaching the generator router. Apply the same ordinary input, DLC, source and
  deck-mode requirements to every style; completion status must not introduce an additional gate.
- A creation or preview request for a registered style without a connected generator must explicitly
  fail with an **ERROR** identifying the requested style ID and the missing generator route. Surface
  it through the same operation-failure handling used for completed styles and record an ERROR-level
  diagnostic. A silent return, warning-only log, disabled control, substitute bridge or reported success
  is prohibited. The error describes the actual routing failure, not the style's completion status.
- Use the same request dispatch, progress, success and failure handling for all registered styles.
  Report success only when the requested operation actually succeeds. This rule does not authorize
  publishing invalid or partial assets, or claiming that an unverified generator is complete.

<a id="23-gpu-computation-and-parallel-bridge-generation"></a>

<a id="contract-index-style-registration-and-ui"></a>

## New style integration

Adding a bridge prototype authorizes only its entry in the existing interface.
Register its catalogue data, localized names, icon, source and route using the
existing controls. All other UI changes are prohibited unless the user explicitly
requests the additional functionality. This includes new filters, selectors,
panels, layout or styling changes, interaction changes and changes to the UI
request format. Limit any exception to the explicitly requested feature.
Resolve sizes and implementation variants in the generator or catalogue.

New bridge styles must follow bridge generation contract section 22: immediately synchronize the UI and
connect the new bridge style to the generator router. Update the creation catalogue, preview,
both creation actions and management labels in the same implementation increment, and provide
style names in every supported UI language. Stable style IDs remain unlocalized. Verify translated
names after game-language changes and preserve user-entered bridge names. Backend generation alone
does not complete a new style without its corresponding working UI entry.

For testing, all registered styles follow the same interaction and notification behavior regardless
of implementation completeness. Never show an unfinished-style message or disable creation and
preview on that basis. Dispatch requests normally; a missing generator route must produce an explicit
ERROR with the style ID through ordinary operation-failure handling. See contract section 22.

## Search, filters and text-free preview

Use the same exit sequence for the close button, toolbar, shortcuts, Road Builder handoff
and successful build. Keep the last displayed image registered throughout the native
exit (150 ms in creation, immediate in management). Disable input, new requests and
loading indicators during exit. Detail entry merely hides the main view.

```mermaid
flowchart TD
    A[Open with a fresh panel visit] --> B[Request close and stop interaction]
    B --> C[Keep the displayed frame until native exit unmounts the panel]
    C --> D{Still closed with the same visit?}
    D -->|Yes| E[Clear selection and retire preview resources]
    D -->|No| F[Ignore stale completion]
    B -->|Reopened during exit| A
```

World teardown still disposes unconditionally. Check rapid reopen, closing during
loading and closing after a successful preview. Use a full-width 2:1 preview in creation and management.
Keep the enlarged viewport centered at 16:9 as specified in [preview](preview-spec.md).


Keep the operation-status footer and its subscription out of both views. Preview
status and the backend loading flag control the spinner. A failed preview stops
the spinner without displaying inline error text.

- Each upper/lower network picker has independent name/ID search and a stable network-type filter. The backend classifies RoadPrefab by HighwayRules / PublicTransport, PathwayPrefab as pedestrian, and the existing track catalogue by train/subway/tram. It does not infer a network type from a localized name or confuse RoadBuilder provenance with a transport type.
- The creation lists sort by localized display name and use the stable ID to break ties. Bridge-style search matches the name or ID within the selected deck mode. The family filter offers only families represented in those results and returns to All if its selection disappears. Low-tower cable-stayed styles belong to the cable-stayed family. Management combines name, UUID or style search with deck count, style and availability.
- All filter menus follow [Dropdown dimensions and interaction](#dropdown-dimensions-and-interaction).
- Keep creation selections and edited names across search and filter changes. A filter alone cannot generate or delete assets. Reset only that list's scroll. Keep upper and lower picker state independent. Follow [List layout and refresh](#list-layout-and-refresh) for selection after a catalogue change.
- The preview frame contains no text in idle, loading, success or failure states. A CSS spinner uses an explicit backend loading flag rather than comparing localized strings. Decode errors or failed assembly stop it; [creation warning rules](generation-spec.md#creation-warnings-and-defaults) apply to the current generation request. The create/manage panel error footer and its preview-error callback are permanently removed; do not restore inline error text below the action buttons. Image alt text is empty to prevent a broken-image text fallback; the frame retains an accessibility label.
- Search/filter labels, options and empty results use the same 12-language dictionary and stable, nonlocalized filter IDs.

## Panel content and navigation

The toolbar opens and closes the Bridge Builder interface and indicates its open state. The header
provides Create and Manage tabs and an accessible close control. Keep the native window lifecycle
specified above. Two bounded content regions preserve access to the game toolbars and allow map
interaction through their intervening gap. They use game-scaled dimensions; long localized header
labels must not displace the tabs or close control and retain full tooltips.

Creation presents road selection on the left and preview, deck mode, bridge selection, name and
actions on the right. Single-deck mode shows one road picker; double-deck mode shows independent
upper and lower pickers and the direction control. Preserve the creation draft during
the Road Builder handoff. On catalogue publication, clear a missing road or style ID
while retaining valid choices and the player's name. Wait for the committed catalogue
before discarding IDs during loading. Preview and both creation actions require the
selected style, upper road and, in double-deck mode, lower road to resolve in the current
choices. A retained identifier alone cannot enable submission.

Management presents the searchable saved list on the left. In single-selection mode,
show the selected bridge's preview, editable name, eligible color controls and fixed
action row on the right. In checklist mode, remove the detail pane and use the
[batch actions](#creation-and-placement-actions). Select by stable identity across
sorting and language changes.

Search uses every whitespace-separated term against the documented name/identity fields, ignores
case, and Escape clears only that search. Distinguish an empty catalogue from a search/filter with
no matches using the corresponding localized empty state. Keep the preview, naming, source,
image and action rules in their dedicated sections below rather than adding separate per-list rules.

## Create and Manage layout

Preserve the following content order and selection behavior when integrating bridge colors:

- The header contains the title, Create/Manage navigation and Close. The two game-scaled
  content regions leave an interactive map gap; the right region has its own bounded height.
- Creation's left region contains the primary road picker and, in double-deck mode, the
  second picker. Its right region orders the preview, deck mode and direction, style search
  and family filters, style cards, full-width name field, then Create and Create-and-build.
  The Custom road handoff retains the creation draft.
- Management's left region contains search, the multi-select toggle, deck, availability
  and style filters, and the saved bridge cards. In single-selection mode the right
  detail region orders the selected bridge's preview, editable name and eligible color
  controls above the fixed Build, Export and Delete row. Use stable identity and
  select the first visible bridge initially when available.
- Initial preview requests identify the selected recipe or saved UUID and viewport. Color-only
  refresh follows its separate appearance revision without replacing that geometry identity.

<a id="bridge-component-color-editing"></a>

## Bridge color editing

These specification requirements alone do not establish implementation or in-game acceptance.
Material eligibility and native color semantics are owned by the
[native color specification](material-spec.md#native-bridge-instance-colors); committed asset
state follows [asset color persistence](persistence-spec.md#generated-asset-colors).

Creation keeps the palette panel as a child of the right-hand pane. Align its top with
the pane's outer top. Center it horizontally at the midpoint between the left pane's outer
left edge and the right pane's outer right edge. Keep this center during entrance and exit
scaling and recompute it after resizing. Ignore parent padding and account for borders.
Size its height to its content, capped by available parent height with native scrolling,
rather than filling the parent height. Use layout expressions supported by the game UI engine.
It opens, closes and follows selection with its parent; it is neither an independent operating
system window nor an unrelated floating tool. Management embeds its single color area inside the
right-hand bridge detail pane, immediately below the bridge name and above the fixed
Build/Export/Delete row. It must not create a separate or attached color window. Keep the preview
above the name, and give embedded color content the remaining bounded, scrollable space without
displacing the bottom actions.

Show the area only when a bridge is selected and has supported structural color channels.
Resolve and publish that selection's source or persisted palette when selection changes,
independently of preview generation and image loading. Switching to a color-capable bridge
must expose its complete editor as soon as its layout is ready, without waiting for a generated
preview. Edits made while the preview is pending remain the current draft and must be applied
to the first completed preview rather than overwritten by generation-time defaults.
Use exactly one native Custom Appearance box for the whole bridge, not separate arch, truss,
tower or pier editors. Integrate the actual native three-channel controls, color picker,
new palette, copy, paste and reset interactions rather than an approximate form. Always display all three native color selectors, including in saved-palette rows, even when a
source mask has no coverage for a channel. Such a channel remains editable palette data but does
not create a visible mask effect. Keep New palette, Copy, Paste and Reset in one horizontal row
in both Create and Manage; native theme classes must not turn that toolbar into a column.
Copy reads the displayed whole-bridge palette. Initial colors and Reset use the original palette
of the explicitly identified principal structure, applied uniformly to every eligible structural
part. Preserve each part's authored alpha and all non-colorable and selected-road appearance.
For a compound source asset, identify that role from the original asset's native appearance
entry, including its authored first mesh; do not replace it with a visually dominant child mesh.
Do not choose the initial palette from generated traversal order, splice different source palettes,
or average different parts. Existing explicitly saved palettes remain intact; Reset restores the
correctly identified original source palette.
Selectors correspond directly to the resolved native primary, secondary and tertiary channels.
Apply the source channel binding exactly once; do not reorder it again, collapse channels or invent
colors without source evidence. Native swatches retain the palette's authored
alpha, including the native transparent/checkerboard presentation. RGB edits preserve that alpha;
the controls do not introduce an opacity editor. Align the selector row's horizontal inset with
the native palette toolbar in both views.

Creation uses the native panel opacity and scale entrance/exit transitions for its attached color
window. Retain that container until the native exit completes; closing disables its interactions.
Start the visible entrance only after its actual outer position and content dimensions have
settled. Hidden layout preparation must not consume the entrance animation; its first visible
frame uses the native entrance initial state, followed by the full native fade and scale sequence.
Management has no entrance, exit, opacity or scale animation for its embedded color area, and no
retained exit copy. Palette revisions and continuous picker samples must not remount either editor
or restart a transition.

The appearance area must not flash, disappear and reappear, or show a wrong-position or empty-color
frame during opening or refresh. Management uses its final in-flow flex slot on the first visible
frame, without attached-window positioning, initial guessed pixel height or deferred layout
measurement. Publish its controls only with a complete palette belonging to the current selection;
never expose another selection's retained snapshot. Keep the mounted editor and native controls
stable during same-selection palette acknowledgements, preset updates and preview redraws. Apply
acknowledged palette state before paint, without a blank intermediate placeholder. Do not tie editor
visibility to preview image loading or rebuild the preview to make the editor appear. Creation
resolves its measured outer anchor before revealing the attached window. Every measured window or
element starts hidden before its first layout calculation; reveal it only after the engine has
settled its final position and dimensions and its native animation initial state is ready. Never
expose a default position, zero-size placeholder, intermediate measurement or unstyled frame.
Resize and selection changes must not temporarily expose an unsettled replacement. Preserve the separate
[retained preview image handoff](preview-spec.md#color-only-preview-refresh), including unchanged
geometry and material resources during color edits.

Keep appearance-panel scrollbars and their tracks hidden throughout entry, steady display and
exit in both Create and Manage. Preserve native wheel scrolling and access to all saved palettes
when content exceeds the available height; do not reserve an empty scrollbar gutter in this area.
Other catalogue and picker lists retain their own scrollbar and gutter rules.

New palette saves the current palette to the native shared palette collection, subject to its ten-palette limit; saving a preset
does not apply it or add randomized prefab color variations. Editing a stored preset changes that
preset only. Applying it copies its RGB palette into the selected bridge's scoped edit flow.

Creation edits an appearance draft alongside the immutable geometry recipe. Both creation actions
carry its committed palette into the generated asset. Management displays the selected asset's
current whole-bridge colors and permits editing them for **all instances of that generated asset**,
including future placements. The identity boundary is the generated owner UUID, not the style,
source model, selected road or shared material. A second asset of the same style is unaffected.

Use native edit/commit semantics; do not introduce a bespoke Save button or persist every
transient picker sample merely because it was previewed. Draft edits update the preview in real
time on every native picker change, including continuous dragging, through [color-only refresh](preview-spec.md#color-only-preview-refresh). Preview is isolated
from saved assets; an explicit native edit commit performs the management asset update. Selection
changes cannot apply an old draft or late result to a different bridge. Bridge Builder exposes asset-wide colors only; it does not add map-instance customization.

An absent optional native section list contributes no render targets. An unreadable
palette or an unavailable principal leaves the color controls hidden without blocking
the selected preview. Reject incomplete or non-finite picker data before changing
the draft, native presets or asset files. A queued management commit resolves its
owner and current palette again. Check every destination and CID sidecar against
that owner before writing. If the live graph or write fails, report the localized
appearance failure and restore the prior committed palette only for the same edit
revision. Clear that draft if the prior palette cannot be read. Preserve newer edits
and selections.

Acceptance must cover creation and management placement, actual native picker/copy/paste/reset,
unsupported selection hiding, uniform principal-structure defaults, same-owner instance propagation and
separate-owner isolation, load/export retention, and color-only resource reuse. Inspect actual
in-game layout and behavior separately from source inspection or documentation completion.

## List layout and refresh

Upper roads, lower roads, bridge styles and managed bridges share exactly three equal card cells
per row. A partial final row retains the same column widths and positions with empty cell space.
Keep a visible horizontal gutter between card backgrounds and hit areas. Compute the three equal
column slots from the actual available list content width. Within each slot, reduce the button
width by its explicit left and right margins; the sum of button width and both margins equals
the slot width. Adjacent button backgrounds therefore leave the sum of their facing margins
empty. Repositioning full-slot-width buttons without reducing their width is not sufficient.
Horizontal padding, borders and intrinsic content must not enlarge a card beyond its column.
Use actual engine-resolved layout dimensions for game-scaled gutters; do not infer a rem length
from a computed root font-size string. Cell placement, background width and text clipping must
share explicit local coordinates when native flex allocation does not preserve those boundaries.
A card's title viewport must clip independently of its animated glyph width. Verify actual game
rectangles for cell, background, title viewport and adjacent gutter; offline browser arithmetic
is not evidence that the game allocated those same rectangles.
Do not switch to two columns after loading, scrolling, resizing or toggling scrollbar visibility.
Reserve the same scrollbar gutter permanently: the track may hide, but its space and the content
width remain unchanged. Native wheel and thumb interaction remain available; list wheel travel is
twice the native sensitivity-scaled delta. Bound each list to its panel slot rather than allowing
content to enlarge the panel. Preserve these rules across resolution, DPI and game UI scaling.

A background catalogue refresh retains published content while its replacement is pending. It must
not replace populated lists with a loading spinner, empty data or recreated cards. The first load
may show the localized loading indicator. Real deletion, a committed empty result or a filter with
no matches takes effect immediately. When a managed style disappears, reset both its
filter value and its displayed choice to All. [While renaming](#renaming-a-saved-bridge),
keep the active card visible through name changes. Otherwise limit single-selection
details, preview and actions to a visible card. If the preferred UUID still exists but
a filter hides it, retain the preference and hide its controls until visible. If the UUID
disappeared, use the first visible bridge when available. Show no target when the filtered
list is empty. The multi-select checklist retains its independent cross-filter behavior.

Use stable asset identities for cards independently of row boundaries. Insertion, deletion,
sorting, new binding objects and unchanged periodic refreshes preserve surviving card and image
nodes, focus, selection and list scroll. Unchanged image URLs must not be cache-busted or reloaded.
A changed icon source or actual image error still takes the documented update/fallback path.
Only a user change to that list's search, filter or deck mode resets its scroll to the top; ordinary
refresh does not. Do not remount a list to implement scroll reset. Real removal may transfer focus
away from the removed element without disturbing surviving controls.

## Card names and animation

All four card lists use the same title treatment and retain a full-name tooltip, including custom
names and translated names. The label viewport has two outer fade bands, each 8% of its width,
and an unobscured central text region occupying the remaining 84%. Calculate fit against that
central region, not the entire viewport. Short and exactly fitting titles are centered in it.
Long titles begin at its left boundary, with the entire left fade band reserved before the first
glyph. The resting first glyph and the final glyph at the opposite endpoint must remain outside
the faded bands; fade only text passing through an outer band during motion.

New cards have their correct static alignment on their first visible frame. Locale, font loading,
resizing and transitions between short and long text update alignment without exposing a clipped
left prefix. Static placement must not depend on a late effect, stale measured width or a zero-size
first measurement. Keep the clipping viewport independent of the intrinsic text width; measuring
text must not enlarge its container or feed back into card/grid width. Use layout coordinates
consistently rather than applying screen-scaled rectangles as CSS pixel widths or translations.

Hovering or selecting an overflowing title starts smooth travel immediately toward the endpoint
where its last glyph meets the right boundary of the central region. Pause for three seconds at
each arrival, then reverse. Continue while either hovered or selected; short titles never animate.
When both states end, clear all animation displacement and restore the appropriate centered or
left-aligned baseline. Unchanged bindings, same-size observer events and background refresh must
not restart motion. Genuine text/font/size changes recompute overflow. Cancel animation frames,
observers and listeners on replacement or unmount; do not introduce permanent idle polling merely
to establish static alignment. Preserve access to the complete name through the tooltip even if
animation is unavailable.

## Export and directory dialogs

Export uses the selected saved bridge or confirmed checklist. Disable repeat submission
while busy. Keep the proposed destination and top-level folder editable in the native
confirmation dialog, with a native browse action and localized validation. Apply the
[archive and path rules](persistence-spec.md#persistence-bridge-zip-export). An invalid
archive folder shows the localized `ExportFolderInvalid` error inline and disables
confirmation. A destination component that is too long, including a filename derived
from the bridge name, produces a localized native failure dialog. Handle this as a
validation result without throwing.
Keep the selection and editable path available for correction before submission. Report
a missing or invalid root CID separately. Contain unexpected filesystem exceptions from
preparation through publication and report an export failure in the native UI.

Apply every accepted directory selection, even when the picker returns the original
directory after a manual path edit. Preserve both editable names. Canceling the
browser leaves all draft values unchanged. Reject a relative or drive-relative
destination with the localized `ExportPathNotAbsolute` message in the native failure
dialog and allow correction. Cancellation
creates no archive. Successful export displays the actual path with Open folder and
Close actions. Wrap long paths within the native dialog. Clear the previous world's
result and folder action on transition and ignore late results from that world.
Directory options publish the title of the interacted field without overwriting
unrelated native picker titles.

## Candidate, saved asset and map names

```mermaid
flowchart TD
A[Selected style and decks supply localized suggestion] --> B{Player edits draft?}
B -->|Yes| C[Preserve manual draft]
B -->|No| D[Use common suggested-name formula]
C --> E[Preview and creation consume current draft]
D --> E
E --> F[Save submitted asset display name through native presentation]
G[Placed map naming] --> H[Apply separate native proper-name localization and preserve player map renames]
```

All bridge styles use the same suggested Prefab display-name formula, with no fixed, movable,
landmark or prototype exceptions:

- Single deck: `{localized prototype}·{localized road}`.
- Double deck: `{localized prototype}·{localized upper road}·{localized lower road}·{localized same/opposite direction}`.

Use the selected prototype/style's localized display label, the actual selected network display
names and the existing localized direction label. Preserve Road Builder and player-authored network
display names. The middle-dot separator is `·`; do not omit the prototype, a selected deck or the
double-deck direction, and do not substitute a forced landmark-only or road-only name.

The player can edit the suggestion. Preview, Create and Create-and-build use the same current
draft, and permanent saving preserves the submitted display name through the existing native
locale/presentation path. Do not replace a manual draft with a suggested formula or map name.
Later rename and language behavior follow the common rules below; stable internal Prefab IDs
and owner UUIDs remain independent of display text.

A prototype proper name applies only to the placed bridge's native map/street name. This includes
localized landmark or bridge names such as Golden Gate Bridge or Grand Bridge, and the
[Nanpu and Lupu map-name rule](non-network-spec.md#non-network-prototype-proper-name-exception).
Do not propagate that map-name choice into candidate text, saved asset display names or internal
Prefab identities. Map naming uses the native localization lifecycle and preserves player map
renames; it does not authorize hardcoded language-specific suffixes.

Acceptance checks the complete single-deck and double-deck formulas for every style, edited-name
preservation through preview and both creation actions, saved/renamed asset names and localized
map names as separate outcomes. No named prototype may bypass the common asset-naming path.

## Renaming a saved bridge

```mermaid
flowchart TD
A[Edit a saved bridge name] --> B[Keep the selected UUID visible during editing]
B --> C{Nonblank draft?}
C -->|No| D[Keep the saved name]
C -->|Yes| E[Submit rename for that UUID]
E -->|Success| F[Refresh the saved label without replacing newer input]
E -->|Failure| G{Same UUID and draft?}
G -->|Yes| H[Restore the saved name]
G -->|No| I[Leave the current draft alone]
B -->|Blur or change search, filter or card| J[Resume normal filtering]
```

The name field submits `RenameBridge` on every nonblank change. Clearing the input
leaves the saved name intact. Coalesce adjacent pending renames for the same
identity. Other requests remain ordering barriers. Keep the active UUID visible
while editing, even if an intermediate name no longer matches the search. Resume
normal filtering on loss of focus, a search or filter change, or selection of
another card. A saved acknowledgement cannot replace a newer draft. On failure,
show the localized `RenameFailed` dialog and restore the saved name only if both
the UUID and the submitted draft still match.

## Creation and placement actions

Reset the local color draft and every displayed channel to the selected principal's
base palette immediately. Copy, the next channel edit and either creation action use
that palette even before the next binding update. On reselecting an existing bridge,
adopt its latest queued palette and commit revision. A failed write may roll back only
that revision while it remains the active draft.

Ignore repeat clicks on either creation button. While a request is queued or active,
coalesce only duplicates with the same action, name, style, decks, direction and palette.
Preserve the order of distinct requests. Release the active request on completion,
cancellation, setup failure or world change. An old callback cannot release a newer
request. A completed recipe can be submitted again.

```mermaid
flowchart TD
A[Submit current selections, name and latest color draft] --> S{Export history readable or absent?}
S -->|Invalid history| U[Use untracked history and preserve the unreadable file]
U --> B{Requested action}
S -->|File I/O failure| X[Warn once and end the request]
S -->|Yes| B
B -->|Create only| C[Create and register formal bridge; retain panel and tool]
B -->|Create and build| D[Carry BuildAfterCreate intent through queue]
D --> E[Complete native initialization and display-name registration]
E --> F[Activate formal construction prefab]
G[Manage Build existing UUID] --> F
F --> H{Activation succeeds?}
H -->|Yes| I[Request panel exit and release preview after unmount]
H -->|No| J[Keep the bridge available in management and retain the UI]
```

- Both creation actions follow the [history policy](persistence-spec.md#operational-configuration)
  and localize actual file warnings in every supported language. Keep catalogue refresh independent of this failure.
- Use prefab UUIDs as opaque selection and action keys. Keep them out of the detail
  panel and player-facing success messages.
- `CreateBridge` creates and registers the formal bridge only; the panel and current tool remain unchanged. `CreateAndBuildBridge` carries explicit `BuildAfterCreate` intent through the queue and native publication callback. Both use the same selected networks, style and custom display name.
- Create-and-build activates the formal prefab only after native initialization and
  display-name registration succeed. Successful native tool activation closes the panel
  idempotently and releases its preview after exit. Validation, publication or tool activation
  failure keeps the UI open. Create-only reports success with the localized
  `CreatedManage` dialog. Successful renames update the saved label silently.
- Management opens in single-selection mode. The multi-select toggle sits to the right of search.
  In multi-select mode, show a native checkbox in the upper right of each saved bridge card.
  Clicking the card or checkbox toggles the same UUID. Keep selections across filters and show
  the total selected count, including hidden matches. Remove stale entries on catalogue refresh.
  Unmount the entire detail pane and release the preview. Only Export selected and Delete selected
  are available below the list. Disable both with no selection or during export.
  Leaving this mode clears the checklist. Closing management or changing tabs resets the mode.
  Delete selected keeps its native confirmation and localized busy, stale-selection and failure
  notices. Complete successful management deletion silently, including a one-item checklist.
  The separate [settings remove-all action](deletion-spec.md#deletion-all-bridges) keeps its
  success notice.
- Single-selection management has a fixed Build/Export/Delete action row outside the details scroller. Rename
  is submitted from the nonblank name field without a separate Rename button. Build activates the selected existing UUID directly, without generating another bridge or temporary copy. Unavailable assets disable Build. Successful activation follows the same close/preview-cleanup path.
- Creation buttons occupy a separate row below the name field so longer translations do not squeeze the name input. The new Create label is translated into all 12 languages.
- Offline checks exercise both UI handlers, missing selections, existing-UUID activation, fixed action placement and request intent. Native tool switching and panel layout still require human verification after restarting the game.

## Catalogue image dimensions

Resolve [bridge image priority](bridge-icon-spec.md#scope-and-presentation) before
measuring the selected resource. For Art Deco Viaduct and GO Viaduct, test the
packaged illustration in the picker, its recorded fallback and a committed bridge
icon in management. Changing the card size must scale the complete SVG uniformly,
including its [lane markings and arrows](bridge-icon-spec.md#lane-markings-and-arrows).

Catalogue card images use a fixed appropriate display height and an explicit width calculated
as height multiplied by the source image's intrinsic width/height ratio. Resolve the intrinsic
dimensions from the actual native image resource or vector dimensions/viewBox in the backend,
accepting SVG files with an XML declaration, UTF-8 BOM and standard DOCTYPE such as Road Builder
thumbnails. Ignore the DTD when reading dimensions and disable external resolution; reading the
canvas must not fetch a DTD or expand declared entities. Preserve the original source URI and bytes,
and send the ratio with the icon URI. Set both numeric display dimensions; do not rely on Cohtml
`width:auto`, `object-fit`, browser `onLoad` events or `naturalWidth`/`naturalHeight` behavior.
Apply the same rule to network, bridge-style and management cards, including fallback images and
subsequent source changes. Do not gate visibility or assign
zero width while waiting for JavaScript image-load events or intrinsic-size properties;
cached images and Cohtml event differences must not leave every card blank. Do not clamp
width independently of the fixed height or stretch images into a fixed rectangular box.
Preserve original image content and transparent margins: a wide drawing inside a square image
does not authorize cropping or changing the canvas ratio. If source dimensions cannot be resolved,
show the existing fallback image at its known ratio rather than guessing the source's dimensions.
Preserve the error path. Tests must include square, wide and tall resources and rendering with no
load callback at all; offline
JavaScript checks do not establish actual Cohtml layout acceptance.

## Double-deck direction and locale behavior

The runtime create/manage panels use the same game locale as the existing settings and bridge-style translations. `Settings/RuntimeUiText.cs` supplies the runtime UI dictionary in 12 languages: English, Simplified Chinese, Traditional Chinese, German, Spanish, French, Italian, Japanese, Korean, Polish, Brazilian Portuguese and Russian.

Both creation actions and initial preview assembly pass an immutable geometry recipe through `BridgeRecipeReader`. Appearance drafts and color revisions follow [bridge color editing](#bridge-component-color-editing); recipe immutability does not prohibit committed asset color edits. `UiStringCatalog.Resolve` canonicalizes locale IDs, supports language/region fallback and distinguishes Chinese scripts. `BridgeBuilderUISystem` publishes the current dictionary. Operation status stores a translation key and original arguments; preview status stores its key. The catalogue selects and saves stable internal IDs.

Every double-deck style exposes the localized `LowerDeckOpposite` toggle, enabled by default and chosen per request. Preview identity includes direction; a late image for the previous direction must not replace the current one. Existing bridges retain their stored `AuxiliaryNets` arrangement without regeneration or editing.

Unsupported languages fall back to English. Language changes refresh asset labels and translate existing status messages without requesting another preview or rebuilding geometry. Preserve Road Builder names, custom bridge display names, deck IDs and prefab UUIDs. Translate panel labels, empty states, accessibility labels and tooltips. The JavaScript English fallback must match the C# table. Bound long header labels and expose full text in tooltips. Content-source label translation changes presentation only, not prerequisites or ownership.

## Native field and filter presentation

The implementation uses `game-ui/common/input/text/text-input.tsx` (`TextInput`), `editor-item.module.scss` and `FOCUS_DISABLED`. Explicit widths provide the full-width creation name field in Cohtml. The shared `SearchPlaceholder` expresses "Search" followed by an ellipsis in each supported language. The three packaged SVG masks replace font-dependent filter triangles and supply filter/search symbols.

Search/name fields use native game components and theme instead of browser-default borders. Keep the creation name field full-width. Search fields retain contextual accessibility labels and the shared 12-language `SearchPlaceholder`. Each filter has a white outline funnel and filled downward triangle on its left; each search has a left-side magnifier. Use the packaged independent SVG masks, with no Find It dependency or cache reference.

## Verification references

Asset-wide customization follows the [bridge asset-color specification](material-spec.md#native-bridge-instance-colors) and the [Bridge Builder color controls](#bridge-component-color-editing).

Follow the [runtime UI verification procedure](../guides/runtime-ui-verification.md). Retained [historical check results](../archive/audits/runtime-ui-verification-history.md) have limited provenance.

Management validation evidence is retained in [bridge management verification](../archive/audits/bridge-management-verification.md).
