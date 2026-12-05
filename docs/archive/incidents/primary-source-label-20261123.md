# Primary source labels

## Report and change

ArtDecoViaduct displayed a concatenated source-mod and DLC label. BridgeStyle.Source
joined every bound prerequisite with ` + `, and the UI specification explicitly
required all sources. The user's corrected requirement is first-source-only UI
presentation while retaining the complete ordered dependency declaration.

The common Source property now returns the first bound source's localized label;
empty declarations retain the localized base-game label. Source IDs, order,
official titles and all-source availability checks remain unchanged. No external
title was renamed or newly claimed as verified. The UI and cross-environment
specifications now distinguish the first-source annotation from cumulative
prerequisites, including tooltips and saved-bridge source annotations.

## Consumer review and checks

Creation binding and source subtitles use this common property. Card and subtitle
tooltips retain that same full first-source text. Settings state uses it too.
Management cards currently show single/double-deck type rather than a dependency
list. Search remains name/identity-based, with no hidden-dependency search added.
Diagnostic uses of the property receive the same direct-source description;
the prerequisite arrays and native availability logic retain all entries.

The offline source-label harness compiles the actual Source property and existing
source metadata policy, using native API doubles. It tests multi-source, empty,
single-source and missing-later-source cases. Existing production-entrypoint
admission tests separately cover preview, creation and stale deferred requests.
The 12-language catalog and runtime UI checks are run without adding new strings.
Inputs and logs are retained in `artifacts/primary-source-label-20261123`.
These tests are not in-game tooltip or layout acceptance. No saved assets or
geometry are changed or removed.

The source policy/label check passed 116 cases and the entrypoint admission check
passed 65 cases. All 12 language catalogs and UI checks passed. Release compilation,
embedded-resource/material and portable-path checks passed. After the user exited
the game and its process was confirmed absent, the original installed DLL/PDB were
backed up to `backups/primary-source-label-20261123-installed`. Backup hashes match
the originals; the new installed DLL/PDB hashes match the Release build.
The installed DLL SHA-256 is
`FB1C32204B078D457CB26B9CE91ACD82D5A165FB32F7AADF35C46D741A80393E`.
Full installation paths and both file hashes are retained in
`artifacts/primary-source-label-20261123/deployment.json`. No game was started or
closed by the agent. In-game source-label and tooltip acceptance remains pending.

Automatic approval policy rejected cleanup of this task's `label-check/bin`,
`label-check/obj`, `admission/bin` and `admission/obj`. These temporary build
directories remain; no alternate deletion method was attempted.
