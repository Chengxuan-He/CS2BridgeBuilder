# Bridge Builder — publishing information entry

## Release inputs

Read the complete [metadata specification](../specs/metadata-spec.md) and follow the
[release procedure](../guides/development-release-procedures.md#repository-release-workflow)
for an authorized release. Use the user-selected version and the release owner's officially
postprocessed candidate. Record its exact DLL and package hashes and retain the SDK receipts.
Use the verified published download for the installation step.

The [26.12.16 record](release-26-12-16.md) documents revision 29 and its
[English changelog](Changelog-26.12.16.txt). That release used the game range `1.7.*` based on
the native log version `1.7.0f1 (1452.d68f) [6384.36357]`. Check the game version again
when preparing a release. An existing candidate directory or version in the
[SDK draft](PublishConfiguration.draft.xml) cannot establish the next release inputs.

## Listing fields

- Update the existing Paradox Mods listing `160320`. Keep its name and description heading
  exactly `Bridge Builder`.
- Apply incremental edits to the [maintained description](mod-description.md) and synchronize
  the draft's `LongDescription`. Compare all three languages, required source content,
  official link titles and warnings against the verified published template.
- Prepare the English changelog for the selected version separately. The
  [staging script](../../tools/StageRelease.ps1) copies the description, draft and
  [cover](Thumbnail.png) beside the content directory. It leaves changelog selection to
  the release owner. Retain the established cover unless the user requests a replacement.
- Keep Road Builder and other optional integrations optional. Each style checks its own
  registered source content.
- Preserve the [source repository](https://github.com/Chengxuan-He/CS2BridgeBuilder) link.
- Warn players that deleting a generated bridge also removes its placed instances.
  Advise backing up the city first. Missing-bridge repair must never automatically
  overwrite the original save.

## Verification

Authenticate through official tools and keep credentials outside the repository.
Verify the version against the final assembly and package. Check visibility in the official
publishing configuration and verify the published fields, including the game range,
by readback. Record completion only after verifying all release steps.
