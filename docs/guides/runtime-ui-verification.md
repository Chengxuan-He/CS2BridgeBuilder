# Runtime UI verification

## Offline and human checks

For runtime UI or localization changes, run these checks from the repository root
with Node.js, the .NET 8 SDK and the build dependencies available locally.

```powershell
node tools/CheckRuntimeLocalization.mjs
dotnet run --project tools/LocalizationCheck/LocalizationCheck.csproj -c Release
.\tools\Build.ps1 -Configuration Release
```

Check each exit status. The fixtures exercise translations, placeholders, the C# locale
resolver, status handling, track selection and UI handlers. They do not start the game.
Documentation-only changes require a localization review but no build or deployment.

After [local installation](development-release-procedures.md#local-installation), ask
the player to open Create and Manage in a disposable test city and switch languages.
Confirm that labels and newly opened dialogs use the selected language, custom names and
UUIDs survive, and long labels leave scrolling and close controls usable. Check
[search and preview](../specs/ui-spec.md#search-filters-and-text-free-preview) without
expecting an operation-status footer.

## Management and deletion

For changes to [management](../specs/ui-spec.md#creation-and-placement-actions), run
`dotnet run --project tools/AssetMetadataCheck/AssetMetadataCheck.csproj -c Release`
and `dotnet run --project tools/BulkRemovalCheck/BulkRemovalCheck.csproj -c Release`.
These tests use fixtures. Have the player perform destructive acceptance steps only
with disposable bridges in a separate test profile. Other cities can reference the
same UUIDs. Keep the player’s normal save and bridge directories out of this test.

1. Search for a saved bridge, select it and replace its name one character at a time.
   Pause after the first saved character stops matching the query. Verify the card and
   field stay available during editing. Leave the field or change a filter and check
   that filtering resumes. Exercise a failed save in the fixture and check
   [draft restoration](../specs/ui-spec.md#renaming-a-saved-bridge) against the same UUID.
2. Hide the preferred card with a filter. Check that no preview or action targets a
   hidden bridge. Clear the filter to recover that selection.
3. Enable multi-select. Verify the detail pane disappears, the card and its checkbox
   toggle the same UUID, and the count includes checked bridges hidden by a later filter.
   Only batch export and deletion should be available. With no checks or during export,
   verify both are disabled. Exit the mode, switch tabs and reopen Manage to check reset.
4. Check [deletion confirmation](../specs/deletion-spec.md#deletion-confirmation-and-durable-intent)
   first by canceling. Confirm the intended checklist separately. Inspect the placed
   bridges and only their attached supports, including a neighboring unrelated road and
   pier as controls. When the checklist removes the last bridge of a filtered style,
   confirm the style filter returns to All. Check that the manager silently hides
   the deleted bridges before [physical cleanup at normal exit](../specs/deletion-spec.md#normal-shutdown-cleanup-workflow).
   Record the post-exit files and the next session's catalogue separately.

## ZIP export and directory selection

Run `dotnet run --project tools/BridgeZipCheck/BridgeZipCheck.csproj -c Release`.
Record skipped filesystem cases. Keep malformed or locked fixtures out of live game
directories. Check the [archive layout](../specs/persistence-spec.md#persistence-bridge-zip-export)
and [native dialogs](../specs/ui-spec.md#export-and-directory-dialogs) separately.

1. Export one bridge, then repeat with one and multiple checked bridges. Inspect the
   editable outer folder. Each checked UUID must keep its own subdirectory in batch
   mode. Compare root Prefab and CID bytes and nested dependencies with the source.
2. Edit the proposed directory manually, then choose the original directory in the
   picker. Verify the final path uses the chosen directory and the edited filename.
   Repeat with cancellation and check both draft fields survive.
3. Try a drive-relative path and an overlong filename. Check for a localized failure,
   no output and an editable draft. Retry with a complete, shorter path. In the offline
   fixture, test a missing root CID, an existing destination and a changed source.
   Confirm a failed batch leaves no partial archive and preserves existing files.
4. On success, verify the displayed path and Open folder destination. Switch cities
   and confirm old picker callbacks, messages and folder actions do not carry over.

## Lists, titles and dropdown acceptance

Inventory every shared consumer before changing card or scroll behavior: upper and lower network
pickers, creation styles, management cards and all FilterBox menus. Compare frontend bindings and
backend loading publication so a refresh is not mistaken for a committed empty result.

Run `tools/CheckUiRefresh.mjs` with the task's React/ReactDOM/jsdom package manifest and
`tools/CheckUiLayout.mjs` with a permitted headless browser executable, that package's node_modules,
a task work directory and the installed game's UI stylesheet. These are offline fixtures, not native
Cohtml acceptance. Keep generated profiles and evidence in the task work directory.

Exercise insertion, reorder, deletion, search, filter, selected identity, focused controls, icon
failure/source replacement and repeated loading notifications. Check surviving DOM/image identity
and scroll offsets. Render short, exact-fit and long localized/custom titles at fractional sizes and
scales, with zero initial dimensions and delayed font/layout changes. Measure both fade boundaries,
the actual animation endpoints and three-second pauses, inactive reset and observer/frame cleanup.
Verify unchanged binding/size events do not reset animation progress.

Render dynamic short-to-long-to-empty-to-long lists with the scrollbar visible and hidden. Confirm
three cells per row, a stable content width/gutter and unchanged first-paint item/title coordinates.
For every dropdown, test fewer than seven, exactly seven and more than seven options, full rows at
both scroll boundaries, native scrolling, translated long text, fractional scaling and bottom-edge
placement. Record actual measured boxes rather than treating jsdom as a layout engine.

After build and installation under the [deployment contract](../contracts/development-contract.md#generation-13-deploy-coherent-increments-and-preserve-healthy-assets),
ask the user to perform the same interactions in game. Follow the constitution's
[manual-start boundary](../constitution.md#repository-game-and-launcher-startup-is-manual) and
[computer-use prohibition](../constitution.md#repository-computer-use-tools-are-prohibited).
Report offline results and user-observed Cohtml acceptance separately.
