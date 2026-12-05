# Invisible-network preview lane import

## Report and evidence

The reported selection was `Placemaker Slow Invisible Car Path - 2xTwoway`,
`TrussViaduct`, opposite direction. The saved full log is
`artifacts/invisible-preview-20261125/BridgeBuilder.before.log`.
At 2026-11-25 15:40:45 it reports `InvalidOperationException: Preview object course
has an unavailable lane prefab.` in `BridgePreviewObjectCourse.Composition`, before
native course initialization. The later generator frames are asynchronous continuation
context, not evidence of a structural construction failure.

The road-width record identifies initialized native pieces: the invisible edge piece is
`Entity(52508:1)` and the two carriageway occurrences use `Entity(52518:1)`, with
widths 3 m and offsets -1.5/+1.5 m. The measured elevated width is 6 m, with no sidewalks.
The old exception did not record the failing lane identity or whether its authoring
reference was null versus unregistered. That finer distinction remains unobserved.
No missing-surface diagnosis is established by this log.

The installed source assembly's MVID is `99447ecd-aa9d-48b3-a821-fcd8dd145dd3`,
matching the logged build `99447ecdaa9d`; its SHA-256 is recorded in deployment.json.
The current Placemaker `SlowPathPrefabSystem` extract is retained beside the log.
Its DLL SHA-256 is `5A334176085484A940B53336B9E533AA9F8537E973A81A4788A0C53DD8476CC0`.
The inspected Game.dll SHA-256 is
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
Native implementation locators are `artifacts/native-bridge-lengths/native/NetInitializeSystem.cs`
lines 1359–1382 and `artifacts/recorded-runtime-failure/clark/native/PrefabSystem.cs`
lines 705–713.
It recursively copies and registers the slow network's sections, pieces and lanes.
The native PrefabSystem dictionary resolves object instances; it is not a semantic
lookup by display name. The native NetInitializeSystem produces NetPieceLane records
from registered lane entities, including positions and FindAnchor flags.

## Change

For an already registered piece, the object-course builder now retains the native
lane buffer and crosswalk data already imported by `MovableNetworkPrefabs.Import`.
That importer remaps every Entity into the disposable world before publishing the
buffer. The former code discarded that authoritative buffer and required a second
successful registration lookup of each authoring object.

Unregistered generated pieces still initialize their own authoring metadata and report
actual unavailable required lane references. Only active authoring lane/crosswalk
components participate. Their failure diagnostic now includes piece and lane names.
There is no invisible-road name check, synthetic deck, skipped functional lane or
change to fees, source requirements, persisted topology or geometry.

`BridgePreviewLanes.Build` had the same redundant authoring lookup. It now snapshots
the registered piece's native buffer and remaps every lane while retaining all other
fields. A native piece with no lane buffer has no lanes. This shared helper is also
used by movable selected-road visual extraction; it is not exclusively preview code.
The reported TrussViaduct formal creation does not execute the failed preview scene
step. This incident does not establish a separate failure of formal creation.

## Checks and deployment

- `CheckPreviewNativeLaneImport.ps1`: eight cases execute extracted production
  registered-piece branches with managed native-API fakes. They cover unavailable
  authoring lookup, zero/one/two/five native lanes, both lateral offsets, reference
  remapping, complete lane fields and source-buffer isolation. This is not a captured
  live lane-buffer replay or native game acceptance.
- Release build passed with zero compiler errors and 248 warnings. The build also completed embedded
  numerical-resource, material-payload and portable-output checks.
- All twelve supported language tables and runtime UI localization checks passed.
  No player-visible text or localization keys were added.
- After the user exited and Cities2 was confirmed absent, DLL/PDB were backed up to
  `backups/invisible-preview-20261125-installed`, installed in active `160320_24`,
  and both hashes matched the candidate. Exact records are in
  `artifacts/invisible-preview-20261125/deployment.json`.
- Source originals are retained in `backups/invisible-preview-20261125-source`.
- The test's generated source/project and logs are retained for replay. Automatic approval
  review rejected removal of its temporary `check/bin` and `check/obj` directories
  with `blocked by policy`; no alternate deletion method was attempted. Those two
  build directories remain under `artifacts/invisible-preview-20261125`.

Installed DLL SHA-256:
`12F02A99B2636C68DCFD3623F514D13F58EA6DCA7E3287653624781F6478BD97`.

This first repair was incomplete: the subsequent report below still failed. Its managed
registered-piece tests did not exercise the private dependency-clone branch.

Native acceptance remains pending: manually reselect the reported input, confirm the
complete centered structural preview with its intentionally invisible selected network,
and check ordinary visible-road/track selections. No game or launcher was started or
closed by the agent. Saved owners were not altered or removed.

## Follow-up: private runtime lane clones

The 2026-11-25 16:17:27 report selects the same Placemaker network with
`DIYTrussApproach`, opposite direction, on build `1171e5749f3f`. The full exception
now identifies both an unregistered `tmpc65731b8-aa6d-4438-b5e9-2f4d153b1757`
private piece and its private `RBBridgeDep_NetLaneGeometryPrefab` dependency,
ending in `Invisible_Car_Oneway_Lane_3`. These identities originate in
`PrefabGraphCloner.CloneRuntimePrefab`; the lane is not a missing visible surface.
The prior registered-piece repair cannot resolve this branch.

Preview graph cloning now borrows an already registered `NetLanePrefab` by its exact
object identity, before generating any clone or ownership node. The selected
Placemaker slow lane remains the source; no name lookup or replacement with a vanilla
lane occurs. Private pieces still carry their own positions, requirements and components.
The initialized native lane remains available to object-course import, crosswalk import
and the earlier movable selected-road visual sampler. A same-name unregistered lane
is not borrowed. Actual unavailable dependencies still fail through the existing path.

Only preview construction enables this option. Formal creation and export continue
deep cloning external dependencies for independent ownership. The borrowed lane never
enters the cloner's target list, so preview Adopt/cleanup cannot rename or destroy it.
`MovableSectionObjects.WithoutTrackEndObject` creates a separate lane clone before
modifying TrackLane; this change does not alias that modified clone back to its source.
Both reported fixed styles use the common construction entry. No road-name or
bridge-name exception, synthetic surface, lane omission or saved-owner migration was added.

Evidence for this increment is under `artifacts/invisible-clone-lanes-20261125`:

- The complete production cloner, serialized-field traversal and ownership nodes passed
  64 managed-fixture assertions: preview borrowing versus persistent deep copying,
  repeated/crosswalk references, placement/anchor fields, original source lifetime,
  and same-name unregistered identity. Unity/registry APIs and input values are fakes;
  route labels exercise the shared graph branch, not the two actual bridge generators.
- The separate real-Game.dll Unity test was prepared but did not execute. The installed
  Unity Editor exited with `No valid Unity Editor license found` and `No ULF license found`.
  This is blocked native evidence, not a passed native test or captured city replay.
- Release build and embedded-resource/material/portable checks passed. All twelve
  locale tables and runtime UI localization checks passed; no UI strings changed.
- Cities2 was absent before installation. Previous DLL/PDB are retained in
  `backups/invisible-clone-lanes-20261125-installed`; both installed candidate hashes
  match `deployment.json`. Source originals are in the corresponding `-source` backup.
- Automatic approval review rejected cleanup of this increment's verified temporary
  `unity-env`, `check/bin` and `check/obj` paths with `blocked by policy`. No alternate
  removal method was attempted; these directories and the Unity test source remain.

Installed DLL SHA-256:
`65C8988AD46FA762E2618EEB4100ACFED40FAA48B4299F4891964991373DE11D`.
Installed PDB SHA-256:
`64D1B35B90C6D639007FCF39E56E224DF18D30D1B8566CD26731CCB7678A884D`.

Post-install native preview remains unverified. A human must reselect the reported
Placemaker network in opposite direction with both TrussViaduct and DIYTrussApproach,
then check an ordinary road and track. The agent did not start or close the game.
This repair concerns transient graph identity; it does not establish a separate
formal-generation failure or claim complete native rendering acceptance.
