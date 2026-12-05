# Self-check idempotence verification, 2026-12-06

## Candidate and scope

This record covers the tested candidate and fixtures only, not every bridge or external road.
The user manually launched and exited the game. Agent operations inspected production files
read-only and ran mutation tests exclusively on isolated copies.

- Candidate DLL SHA-256: `0CD6B11425A972C455C320B5F965190AE49900E45B416713923656EDC2FBD5CE`.
- Candidate MVID: `ad729ed1-e581-4b28-aa88-cbcaee06fdea`.
- Fixed-generation fixture: `b3fcbb8ce-d9b9-44d7-83e9-90c992a9a2d4`, style `Lift05`,
  selected source `BXP Quad Train Track`, created `2026-12-05T17:45:39.5535742Z`.
- Its material-footprint `GeneratorBuild` matches the candidate MVID. All three generated
  MidMips directories match their cache CID sidecars before inspection.
- Artifact root: [self-check verification artifacts](../../../work/selfcheck-idempotence-20261206/).

## Observed initial failure and correction

The earlier fixture `b66c7506c-e243-4e6a-994f-65a8a30fff0e`, also `Lift05` with
`BXP Quad Train Track`, was created by MVID `9cd1c2cf-39e3-400b-9b46-b83b909fcc84`.
Its first native inspection reported one migration. The file manifests showed three MidMips
payloads and their sidecars moving from Surface-CID directories to cache-CID directories.
The resolver wrote no different payload bytes. Root-agent evidence is retained in
`before-native-first.json` and `after-native-first.json`.

`MovableLaneMidMips.TryComplete` now calls the existing `RelocateGenerated` after closing
the native write stream and before recording dependencies or refreshing streaming.
Generation and layout migration therefore use the same cache-CID directory convention.

The historical first-run layout was reconstructed from the original manifest and matching
payload hashes in an isolated fixture. Production name/layout processing reproduced the
change (`generated-first-repro.log`). The corrected canonical layout passed two name/layout
passes with 214 identical files (`generated-canonical-repeat.log` and its three manifests).
These are real filesystem/production migration tests, not native asset-registration tests.
The earlier 16-owner layout run examined already-migrated files; it does not establish
first-inspection idempotence for their original generation output.

## Fixed candidate: first native inspection

At local time `2026-12-06 01:57:24`, the root agent recorded native inspection counts:
`owners=17`, `migrated=0`, `copiedAwaitingRestart=0`, `removalErrors=0`, `migrationErrors=0`.
The full log was cleared by the subsequent user restart before it was archived. The source
for these counts is the root-agent tool output, not a retained complete log file.

The independently compared manifests
[before-first.json](../../../work/selfcheck-idempotence-20261206/fixed-native/before-first.json)
and [after-first.json](../../../work/selfcheck-idempotence-20261206/fixed-native/after-first.json)
contain 2,882 files each: the complete ImportedData inventory plus 36 RoadBuilder source
JSON files. Comparison of exact path, length and SHA-256 found zero added, removed or changed
files. This covers the fixed fixture's full owner payload/CID/dependency closure, the other
included owners, and those source JSON files. Logs and diagnostic reports outside these
roots are not owner-asset changes and were not treated as such.

## Fixed candidate: second cold native inspection

The retained [second-selfcheck.log](../../../work/selfcheck-idempotence-20261206/fixed-native/second-selfcheck.log)
records completion at `2026-12-06 02:05:10,834`: `owners=17`, `removed=0`, `migrated=0`,
`copiedAwaitingRestart=0`, `removalErrors=0`, `migrationErrors=0`, `results=0`,
`restartRecommended=False`. The user performed the intervening cold restart.

Comparing [after-second.json](../../../work/selfcheck-idempotence-20261206/fixed-native/after-second.json)
directly against the original `before-first.json` again found 2,882 files, zero added,
zero removed and zero byte changes. Thus both native inspections preserve the complete
captured inventory for this candidate and fixture. Custom-road generation is covered separately below.

## Other executed checks and limits

Production portable migration tests passed 164 assertions, with native serialization adapters.
Receiver migration tested a real isolated owner copy and an unchanged second pass. Dependency
and cache tests passed, including owner snapshot precedence and source preservation. The full
`RunInspection` lifecycle harness passed, but its stage adapters remain test doubles; that result
does not independently prove full native filesystem idempotence.

Notification tests cover pending results until UI bindings exist, single delivery, migration
messages with and without restart, and zero-outcome silence. The product now requests restart
only on native dialog confirmation, preserving a result that could previously be lost when
same-frame automatic exit preceded UI rendering. Native dialog visibility remains a separate
user-observation check. Release build and localization checks passed.

## RoadBuilder fixture: first native inspection

A current RoadBuilder fixture has now been created: `b5839f96f-eafc-4a33-9655-b28ee32401a4`,
style `ClarkStreet`, source ID `r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`,
created `2026-12-05T18:10:32.8123729Z`, with pending state false. Its `GeneratorBuild` matches
candidate MVID `ad729ed1-e581-4b28-aa88-cbcaee06fdea`. The root agent captured 3,010 files
before its first inspection in `roadbuilder-native/before-first.json`.

The retained [first-selfcheck.log](../../../work/selfcheck-idempotence-20261206/roadbuilder-native/first-selfcheck.log)
records completion at `2026-12-06 02:22:58,980`: `owners=18`, `removed=0`, `migrated=0`,
`copiedAwaitingRestart=0`, `removalErrors=0`, `migrationErrors=0`, `results=0`,
`restartRecommended=False`. Independent comparison of
[before-first.json](../../../work/selfcheck-idempotence-20261206/roadbuilder-native/before-first.json)
and [after-first.json](../../../work/selfcheck-idempotence-20261206/roadbuilder-native/after-first.json)
found 3,010 files in each, zero added, zero removed and zero byte changes. The requested
first-inspection exact-file preservation test passes for this custom-road fixture, including
the captured source RoadBuilder JSON inventory.

The preserved [creation material footprint](../../../work/selfcheck-idempotence-20261206/roadbuilder-native/creation-material-footprint.tsv)
reports `CompleteMaterialGraph=False` because six external `.VTTexture` nodes have no expanded
reference edges in that report. `BridgeMaterialFootprint.Write` explicitly flags this condition.
It is not an unknown-material-property warning and does not itself establish missing payloads;
the corresponding owner payloads and CID sidecars are listed. Native inspection and exact-file
preservation are separate evidence, and this report must not be described as a complete material
dependency audit.

The unexpanded VT internals limit a separate exhaustive material-dependency audit; they do not
invalidate the observed native inspection result or the complete captured file-byte comparison.

## RoadBuilder fixture: second cold native inspection

The retained [second-selfcheck.log](../../../work/selfcheck-idempotence-20261206/roadbuilder-native/second-selfcheck.log)
records completion at `2026-12-06 02:32:24,224`: `owners=18`, `removed=0`, `migrated=0`,
`copiedAwaitingRestart=0`, `removalErrors=0`, `migrationErrors=0`, followed by `results=0`
and `restartRecommended=False`. Independent comparison of
[after-second.json](../../../work/selfcheck-idempotence-20261206/roadbuilder-native/after-second.json)
against the original `before-first.json` found 3,010 files, zero added, zero removed and zero
byte changes, including the captured RoadBuilder source JSON inventory.

## Final result and evidence boundaries

The fixed candidate passed the first native inspection and a second cold inspection for both
the new Lift05 railway fixture and the new ClarkStreet RoadBuilder-road fixture. Each captured
inventory remained exactly unchanged by path, length and SHA-256 across both passes. The selected
RoadBuilder source has literal saved name `2+2快速路` (source quotation, a four-lane expressway)
and ID `r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`.

This establishes the requested byte-preservation and repeated-inspection behavior for these
fixtures, this candidate and the included existing owners. It is not a universal guarantee for
every bridge, external mod or environment, and does not complete the separate VT internal-graph
audit described above. Native visibility of the changed migration dialog remains outside these
zero-migration runs; its automated lifecycle tests are identified separately.
