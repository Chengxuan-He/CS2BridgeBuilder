# Burrard native junction shape investigation

## Captured session

The 2026-11-21 local 18:01–18:48 session loaded Node Controller from mod
`138523_12`; its log records normal disposal. The game was absent during the
subsequent offline inspection. These logs precede the installed native-color
candidate, whose DLL SHA-256 is
`F30A128FBEDB2CFC2519C96E4173E80069786F6A8FE89512B47C31198F4BD6A3`.

The successful recorded main owner is `b624b10b3-5aef-4fc2-a448-438d176595e3`;
the latest successful approach owner is `b5684dcdf-8adc-4fb2-9150-938893cf1ee0`.
Both use selected road `r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`.
The captured elevated composition width is 22.5 m. Screenshot-to-entity identity
and the failed live junction's actual tangents are not established by these logs.

Saved main Prefabs contain four Node-placement portal solids. The first carries
NetObject states 80 and 89 and node offset 4.56026459 m. The approach's pier uses
EdgeEndsOrNode placement and position Y = -2 m. Both retain the native outside
connection object. This is an actual recipe difference, not proof of which
objects the failed live node instantiated.

## Diagnostic coverage

The previous observer filtered exclusively for OverlapExisting. Its absence of
InvalidShape records is therefore not evidence that the error did not occur.
The candidate includes InvalidShape and scopes a native junction-node error to
its immediate incident owned bridge edges. It keeps the existing snapshot
throttle and traversal limits, changes no native validation, and neither masks
nor repairs errors. Node rotation, raw Curve control points, composition states
and ownership are retained by the existing formatter.

The production formatter passed a compiled test using actual installed game
structs, including those node and curve fields. The diagnostic candidate built
successfully; no in-game reproduction has tested this increment yet.

## Bounded default-composition experiment

The installed NetInitializeSystem uses zero CompositionFlags for default width,
then adds that width to native node priority. An isolated native helper fixture
compared the existing Elevated-only structural section with an unconditional
section whose body excludes Node rather than requiring Edge. With the controlled
22.5 m road aggregate, old default width was 22.5 m and candidate default width
was the actual structural width 23.7998047 m. Both actual Edge/Elevated and
Node/FixedNodeSize/Elevated selections retained two pieces and width 23.7998047 m.

This executed GetCompositionPieces and CalculateCompositionData with the
production steel plan. The road was a controlled aggregate, not a full live
selected-road initialization. It proves native admission of the structural
default width, not every road's resulting winner or junction continuity.
The native report completed before Unity crashed during teardown; the process
exited and the crash is retained rather than described as a clean test exit.

## Complete saved-road composition follow-up

The subsequent fixture resolves all nine actual saved root sections, the owned
Road Builder section and its pieces, and 37 referenced native section/piece
records from the installed resources.assets. It supplies their actual widths,
layers, offsets and selection requirements to the native composition helpers.
The combined fixture input contains 66 section/piece nodes for both owners.

| Recipe | Default flags | Edge + Elevated | Node + Elevated + FixedNodeSize |
| --- | ---: | ---: | ---: |
| Saved main | 22.5 | 23.7998047 | 23.7998047 |
| Saved approach | 22.5 | 23.7001953 | 23.5 |
| Candidate main selection | 23.7998047 | 23.7998047 | 23.7998047 |

All values are native calculated widths in metres. The candidate default selects
ten pieces instead of nine, while main edge/node selections remain seventeen.
Thus the real captured road's previous equal default widths no longer tie under
the candidate. Native road and bridge priority contributions are otherwise
unchanged. This establishes the width input to node selection, not live node
orientation, structure continuity or InvalidShape resolution. The completed
report again preceded the isolated Editor teardown crash.

The inspected Game.dll SHA-256 is
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
See retained NetInitializeSystem lines 116–135, 1948 and 2316 for zero-state
composition width and the native road/bridge priority contributions.

## Evidence and status

[Captured logs, saved Prefabs, decoder, native sources and tests](../../../../artifacts/burrard-node-shape-20261121/shared/)
retain the inspection inputs and outputs. InvalidShape causality, native-only
junction acceptance, Node Controller compatibility and the approach contact
repair remain unresolved at this investigation stage. Healthy saved owners were
not removed or rewritten.

## Local diagnostic delivery

At 20:46 local time, with Cities2 absent, the diagnostic and node-placement
increment was installed. DLL SHA-256:
`806CEB8637D6AF4570F40178FB59CD7F0DA4F7DE7A69F6ABB2B35F3A5113CC8A`.
[Deployment record](../../../../artifacts/burrard-node-shape-20261121/shared/deployment.json)
contains both installed hashes and the originals-only backup path. The native
color feature and embedded programs remain in this build. Build/resource/material
checks, native localization checks and the production main-generator orchestration
fixture passed. The latter substitutes the native factory and does not establish
gameplay placement.

The approach now requests a single native Node pier; the main default composition
includes its real structural width. These recipe changes affect newly generated
owners. Existing saved owners remain unchanged. The read-only InvalidShape
observer also applies when reproducing an error with existing owners and writes
`Bridge collision observation: nativeIconError=InvalidShape` to BridgeBuilder.log.
No native error condition was bypassed. InvalidShape and mixed-node contact remain
pending live evidence; this is a diagnostic increment, not a claim of completed
connection repair.

A separate captured session at 20:25–20:37 also loaded Node Controller and exited
normally. It occurred before this diagnostic installation and therefore cannot
supply the newly added InvalidShape snapshots.
