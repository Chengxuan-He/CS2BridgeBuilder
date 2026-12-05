# Burrard connection and terminal surface investigation

## Observed inputs

The reported faults are InvalidShape when directly joining DIYTrussApproach to DIYTruss,
and a straight-cut DIYTruss terminal road with retained U-turn markings. Whether the two
faults have the same cause is unresolved pending actual placement data.

The December 2 log identifies DIYTruss owner `b0f81a08b-d650-4aa7-8e11-310c9ac50b42`
and DIYTrussApproach owner `bdf4e662d-68e7-4033-9a4b-b5f3d07128ae`, both generated from
Road Builder identity `r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`,
22.5 m wide with no sidewalks. Saved originals and the current log were read without modification.
The [observation manifest](../../../artifacts/burrard-connection-20261202/shared/observations.json)
records copied evidence identities.

## Native branches and excluded hypothesis

Inspected Game.dll SHA-256 is `F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
The retained extract `artifacts/native-bridge-lengths/native/Game.Net.ValidationHelpers.cs`
has three InvalidShape branches: shape checks at line 1389, and fixed start/end node
direction or Intersection checks at lines 1517 and 1531. The latter compare the absolute
dot product of normalized curve tangent and node forward to 0.99999.

`Game.Net.GeometrySystem` lines 1945 and 2009 route StraightNodeEnd to
CalculateStraightSegment instead of the ordinary middle/terminal segment construction.
The actual saved arch Portal-1 has states 80/89 (FixedNodeSize/StraightNodeEnd),
node offset 4.56026459 and Attached=false. This establishes a source of straight terminal
geometry, but not which InvalidShape branch rejected the reported placement.

Preview lane clipping is excluded from permanent network writes: its only caller creates
an Instantiate mesh with HideAndDontSave before clipping. It neither edits the source mesh
nor processes native placed road-node surfaces. Its decal branch also skips clipping.

## Diagnostic candidate and evidence limits

The explicit one-shot PlacementDiagnostics request records Temp edges for the two requested
owners only when connected to the other requested owner. Either direction and either endpoint
are accepted, including the original node behind a Temp node. After a five-second matching
interval it copies Curve, Node rotation, Composition and composition data, Fixed,
NetGeometryData, and edge/node geometry using the existing observation serializer.
Completion is persisted; it does not rerun validation, intercept jobs or modify the world.

The initial diagnostic DLL retained both original arch flags. The source-only candidate removing
StraightNodeEnd was restored after that diagnostic compilation. This diagnostic deployment was
subsequently superseded by the terminal-surface candidate below.
The [deployment record](../../../artifacts/burrard-connection-20261202/shared/deployment.json)
contains DLL/PDB identities, original-only backup and request/output paths. Installation was
performed with Cities2 count zero. Release compilation, 531 packaged material payloads,
2218 numeric resources and 12-language checks passed.

The offline check invokes the actual Game.dll private CheckGeometryShape method. All 144
historical controlled native geometry records reproduce false; exchanging left/right curves
produces true. This validates the instrument against positive/negative controls, not the
current donor or live placement. Historical fixtures had empty lane/piece buffers and do not
prove current connection acceptance. Actual failed Temp geometry remains required to identify
the reported branch. No native visual, placement or cold-load repair acceptance is claimed.

## Terminal-surface candidate installed

The user directed installation of the round-terminal change without waiting for the previous
diagnostic capture. The final DIYTruss generator removes StraightNodeEnd and retains
FixedNodeSize, the measured node offset, terminal pieces, structural geometry and default
placement height. This lets the selected road use its native end-surface construction rather
than forcing a straight segment. The other bridge generators are unchanged by this candidate.

Final IL contains no StraightNodeEnd value in DIYTrussBridgeGenerator and still contains its
FixedNodeSize uses. All 2,224 embedded resources are byte-identical to the diagnostic DLL,
including every terminal and geometry resource. Release compilation, prepared payloads,
numeric resource/holder checks and 12-language checks passed. The
[style-specific record](../bridge-styles/DIYTruss/rounded-dead-end-20261202.md) records
the carrier, terminal selector and all-LOD checks. The
[final deployment record](../../../artifacts/burrard-connection-20261202/shared/round-cap-deployment.json)
records installation with Cities2 count zero and original DLL/PDB backup. Installed DLL SHA-256
is `C61674DEB35181BE84FF1755F1137C83648AB7A6D6A4235455ADD4F978C89933`.

Existing saved owners were not regenerated or modified; they retain their serialized old
flags. A newly generated bridge is required to exercise the new construction. The old request
targeting those saved owners was preserved and moved to
`E:/unused/burrard-connection-20261202-old-request.json`, so it cannot be mistaken for
new no-StraightNodeEnd evidence. The read-only diagnostic facility remains dormant until a
new explicit request identifies appropriate generated owners.

At this delivery the same-cause question and InvalidShape resolution remained unverified. It addressed
the forced straight terminal construction; it does not establish native visual acceptance or
claim that the independent fixed-node direction/Intersection restrictions have disappeared.

## Captured mixed connection after round-terminal delivery

The user reported that the rounded terminal returned while mixed connection still failed.
The new arch owner is `b78338ad4-3572-4123-b7f0-fe82b76b98a7`; its saved Portal-1
contains only state 80, not 89. The approach owner remains the earlier `bdf4e662d` owner.
Request `7adc0679-e2fd-4adb-b358-6e54d4f60e0e` captured the actual placement at
2026-12-02T12:30:31Z under build `f58f8ce299a8`. The
[capture](../../../artifacts/burrard-connection-20261202/shared/current-capture/placement.txt)
contains 45 distinct entities with no traversal-limit truncation.

Actual Game.dll CheckGeometryShape was invoked offline on all nine captured edge/start/end
geometry records; all returned false. The two Temp edges share node `113427:15`.
Their junction compositions `105433:5` and `105431:5` both contain FixedNodeSize and
Intersection, and neither contains StraightNodeEnd. Float32 reconstruction of each junction
tangent/forward dot yields 0.9999999403953552, above the native 0.99999 threshold;
the two outer endpoint results are 1.0. Thus the captured data establishes the independent
FixedNodeSize plus Intersection failure branch, not a folded surface or direction violation.
See [shape results](../../../artifacts/burrard-connection-20261202/shared/current-capture/shape-results.json)
and [fixed-branch arithmetic](../../../artifacts/burrard-connection-20261202/shared/current-capture/fixed-branch.json).
The latter is arithmetic replay, not execution of the full native validation job.

The freshly extracted `Game.Net.CompositionSelectSystem` source in the shared artifacts
explains this two-edge classification: at lines 725–729 the other edge's distinct prefab
sets the matching-prefab flag false; at lines 762–774 the one-other-edge case then receives
Intersection. Distinct generated bridge owners therefore cannot be made compatible merely
by assuming their equal selected-road widths make them the same prefab. Identity spoofing
and validation interception are not repair approaches. A generation-level change must
preserve the authored rigid terminal assembly without imposing this incompatible fixed-node
restriction on the mixed road connection. The generation-level delivery is recorded below.

## Generic-node construction delivery

Following the user's instruction to use the generic truss series' default connection
configuration, DIYTruss now emits one complete 59.64990234375 m Edge piece and four ordinary
Node portal objects. It no longer creates a NetObject fixed-node carrier, separate fixed-node
terminal pieces or a fixed-segment course. Its section requires Elevated, its piece NodeOffset
is zero, and the selected road retains native terminal and mixed-junction construction.
The default placement height is not overwritten. DIYTrussApproach already matched the generic
connection settings; its 57.5 m span, Bottom layer, measured bearing and height range remain
unchanged, as recorded in the
[approach comparison](../../../artifacts/burrard-connection-20261202/approach/generic-default-comparison.json).

The full steel span restores all source faces at all three LODs, including eleven zero-area
source faces formerly absent from the split representation. Fifteen restored source-resource
files replace the old split-domain consumption. The archived terminal loader and 86 unused
numeric files were moved, not deleted, to
`E:/unused/burrard-default-20261202-retired-terminals`; all 87 original file hashes were verified.
The active inventory and source-linked graph check no longer reference them.

Final source-linked graph checks passed one complete piece, four Node portals, fifteen renders
per owner, all LODs, selected non-pillar attachment preservation and owner isolation. These use
native API substitutes and are not game placement acceptance. The measured source comparison
is retained in the arch evidence directory. Final Release compilation, 531 material payloads,
2,147 embedded numeric resources (38,634,123 values), 445 demand-initialized holders and twelve
languages passed. An initial numerical check reused an old resource assembly and correctly
failed set comparison; the check project now explicitly includes its two required production
sources and current resource glob, with duplicate shared inclusion disabled. The final check
verified the actual candidate resource set, not the stale result.

The [final installation record](../../../artifacts/burrard-connection-20261202/shared/default-deployment.json)
records Cities2 count zero, original DLL/PDB backup and matching installed hashes. DLL SHA-256
is `95A94B5D08E5A09B0ACEF83B195AB93B4DF7708E78A2F7922CE757263D93EE48`.
Existing saved bridge owners remain unchanged and retain their serialized previous configuration;
new generation is required for this architecture. Actual mixed placement, appearance, preview
and saved reload with the new generated owner remain user-performed acceptance, not results
implied by the offline checks. No runtime validation patch or default-height change was made.
