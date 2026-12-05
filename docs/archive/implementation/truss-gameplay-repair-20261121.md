# Native truss composition and lower-bearing repair

The player's gameplay report supersedes the earlier bounded acceptance assumptions in [the previous connection record](burrard-connection-20261121.md). The installed DLL at capture was `0ED65D82F2160A5499900066D2BBA415C638A8316F2A1A5A4DC1CBC8DA6254F0`. Captured owner graphs identify combined owner `b1375df5a-802c-4945-a27d-1ee174ef01fa`, Hollow owner `b7948a027-f8e4-427c-911b-9fa8c8c7e678`, and Burrard owner `bd20e935d-fc5f-4207-9f19-03977f13fa97`.

## Corrected construction

The saved combined bridge used two independent overhead sections. Actual native `CalculateCompositionPieceOffsets` reproduced their lateral separation: section widths 28.3062744 and 23.7001953 produced total width 52.00647 and arch offset -26.00323. The common recorded-span assembler now appends co-located pieces to the same private section. The same native consumer returns width 28.30627 with both offsets zero. Ordinary single-section callers retain their existing behavior.

The combined lower truss now uses the style's measured 22-bay construction with 23 stations aligned to the arch, rather than stretching a complete 57.5 m source bridge to the arch span. Its source-face provenance and interpolation inputs are passed to the existing recorded factory. Original gold and white palettes remain independent. See [combined-style geometry evidence](../bridge-styles/ArchedTrussDouble/implementation.md).

Both double-deck styles replace the selected road's pillar objects with independently owned, three-LOD `TrussBridgePier` geometry. Non-pillar objects, including outside-connection objects, remain. The measured pier bearing is at -11 m in the upper-primary coordinate frame and contacts the lower structural underside; no additional placement translation is applied. The native owner is the primary network, while the physical bearing is the lower structure. Both styles now require source mods 142603 and 136135. The original single-deck Pitt style still requires only 142603.

Upper-primary/lower-auxiliary ordering, -10 m native reference-plane separation, linked endpoints, bridge naming, original colors, and all 47 style identities remain.

## Burrard collision remains unresolved

The actual native `ObjectIterator.Iterate` was executed against measured split-portal boxes and controlled ECS entities. All twelve parts clear an ordinary 22.5 m road with height range [-0.5,4.5]. A bridge with matching ownership is excluded. A temporary bridge with properly hidden original portal objects is also excluded. An abnormal temporary bridge facing visible original portal objects intersects both columns and the upper assembly at the bridge's larger width 23.7998047 and height 11.046. This does not establish that the player's world had the abnormal state. Native lifecycle evidence says original subobjects should be hidden during replacement.

The earlier geometry-only probe omitted actual node composition and temporary-entity lifecycle. It cannot establish connection acceptance. No collision-disabling flag, narrowed declaration, or ownership workaround is applied in this increment.

The subsequent [native node follow-up](../bridge-styles/DIYTruss/native-node-followup.md) completed 18 controlled cases with real Road connection layers. It produced junction cuts of approximately 4.56/5.34 m and terminal cuts of zero; the earlier all-zero fixture lacked these layers. This corrects the fixture interpretation, but does not supply the player's actual validation entities or justify a generator change.

A bounded read-only diagnostic observes native `OverlapExisting` notification icons whose owner or target belongs to BridgeBuilder. Native validation publishes the error's temporary/permanent pair as icon Owner/Target; the transient raw ErrorData queues are not intercepted. Once per second, at most 24 deduplicated records capture prefab identities, Temp.Original, ownership, Hidden, subobjects, edge and node geometry, all three network compositions, object elevation and bounds, and gameplay collision masks. Entity traversal is bounded to 128 entities and depth 16. It neither reruns validation nor changes ECS state. A fresh user reproduction is required to identify the remaining collision cause.

## Verification and limits

- Production build: 2,204 numerical resources; 352 serialized Surfaces, 133 Texture files, 22 non-road descriptors, 507 prepared payloads, and portable artifacts passed.
- Source availability: 110 cases, including every combination of the two required providers for each double-deck style.
- Recorded variants: 113 cases; compiled permanent unlock dispatch: 26 routes; twelve-language runtime localization passed.
- Source-linked production assembly verifies co-located pieces, six structural LOD requests, measured pier LODs, old-pillar replacement, non-pillar retention, original palettes, independent owners, and barycentric argument routing. Its geometry/material factory is substituted.
- Six actual compiled `AttachSecondDeck` calls with native road, track, and pathway Prefabs passed independent clone, selected section, placement/service, linked endpoint, naming, and -10 m offset checks. This editor probe exited cleanly.
- Native composition and full collision iterator methods completed their recorded assertions, followed by editor TypeManager teardown crashes. These are bounded method results, not clean full-world executions. Initial fixture failures and partial output remain in the evidence bundle.

Canonical logs, original owner Prefabs, decoded graphs, native decompilation excerpts, fixture sources, and reports are retained under `artifacts/truss-gameplay-repair-20261121/shared`. Actual generated geometry rendering, gameplay connection, traffic, and save/reload acceptance remain distinct from these automated checks. Existing generated owners are not silently regenerated or deleted.

## Local installation

Cities2 was absent at installation. Only DLL/PDB were replaced and verified byte-for-byte against the completed build. Originals are retained at `E:/unused/truss-gameplay-installed-0a5092224c9d4d6eacd021ead5b2c112`.

- Installed DLL SHA-256: `302D85290E1006B65E1E73C54EAD9D7A305197706C1E3D5DCB0DB1338DA74451`.
- Installed PDB SHA-256: `49205D9C8C6174401E9154579A446C53BD0E378DE8F567FF5DE134A0D4FB6BCD`.

The existing `BridgeBuilder.log` receives the literal prefix `Bridge collision observation:` on a captured native overlap; unavailable reads use `Bridge collision observation unavailable:`. Reproduce one external-road connection against the existing Burrard bridge and keep the error visible for several seconds. Local logs can then be inspected without a user upload. Structural changes apply to newly generated bridge assets; existing owners and their saved meshes remain untouched.

After all agents retained their evidence and no task processes or reparse points remained, the task-created work root was moved to `E:/unused/truss-gameplay-work-3b88fbad604f4a928f2acd63c0b35487`. Source absence and matching target inventory of 2,223 files / 136,094,385 bytes were verified. The canonical `workspace-move.json` records this move; pre-existing tools, game data, and generated owner assets were not removed.
