# Artdeco bearing height and shared-boundary collisions

## Delivery boundary

The current production change is the verified bearing-height repair only, plus
preservation of unrelated selected-road objects. The original edge-end object
placements and singleton native fixed sequence are restored. Fourth Street's
nine pillar-origin resources are byte-identical to the pre-candidate resources.
Both `SpanCount` references and resources remain in use. The production identity
list is [retained here](../../../artifacts/arch-assembly-20261122/artdeco/safe-production-snapshot.json).
All 345 source recipe resources and the 18 bearing cases pass again after this
separation; see [the safe recipe check](../../../artifacts/arch-assembly-20261122/artdeco/safe-recipe-verification.json).

The Node representation described below is an archived experiment, not shipping
production and not a completed overlap repair. Its complete source, numerical
resources, metaprograms and evidence were preserved before restoration. The
[archive locator](../../../artifacts/arch-assembly-20261122/artdeco/node-candidate-archive.txt)
records the unique `E:/unused` location. Native node instance, orientation and
collision investigation continues independently of the safe height repair.

## Observed inputs

The reported fault is a low roadway with original bridge members intruding through
it, together with overlapping objects when connecting spans. The inspected generated
owners are Fourth Street `b3370d08a-43f2-4d49-99cd-4c54a6059720` and Olympic
`ba5a48c37-7c06-4584-b63c-0b8eef42622c`. Their retained decoded graphs are under
`artifacts/arch-assembly-20261122/shared/owners`. Both use a Road Builder elevated
bottom piece with native height range `[-2,-2]` metres. These are actual saved
samples, not test-generated persistent assets.

The original mod 136168 version 1 identities and measurements remain in the
[source record](../bridge-evidence/diy-artdeco-kit.md). The original continuous
structure's top is its bearing face: Fourth Street Y 23.7001953125 m and Olympic
mesh-local Y 12.85986328125 m. Each immutable recipe normalizes that face to zero.
Neither source main arch has a higher railing that could justify treating this
face as the selected road's running surface.

## Height diagnosis and implementation

Both old generators placed the normalized structural bearing at network Y=0,
instead of the selected road's lower envelope. For these actual inputs this
placed the bearing 2 m above the road bottom. They also declared a positive
`NetPiecePrefab.m_HeightRange` despite their arch vertices occupying a negative
height range. This incorrect envelope must not be retained as collision metadata.

The changed generators consume the existing captured
`BridgeRoadGeneration.Find(target).LowerHeight`. That value is calculated from
the selected elevated composition before adding bridge structure, through
`NetCompositionHelpers.CalculateCompositionData`. They place the structural
overhead section at this height and classify its piece as Bottom. Original
edge-end piece objects inherit that composition height exactly once; they do not
receive a second vertical position or offset translation.
The arch ranges now match the measured coordinates:
Fourth Street `[-14.000244140625,0]` m and Olympic
`[-12.000045776367188,0]` m. No fixed road-thickness guess or runtime source
geometry classification is introduced.

The offline [bearing check](../../../artifacts/arch-assembly-20261122/artdeco/bearing-regression.json)
compares all three source LODs and the stored numerical origins, verifies the
actual saved road bottom, and checks reference bearing placement at lower
envelopes -2, -1.8 and 0 m. All 18 cases pass. These checks establish the coordinate
relationship, not repaired native placement or appearance acceptance.

The selected road's root objects are now filtered only for actual `PillarObject`
supports being replaced. The old blanket removal of every elevated-required
object could remove unrelated road attachments. This is a separate preservation
repair, not evidence that connected-span collision is solved.

The [support clearance measurement](../../../artifacts/arch-assembly-20261122/artdeco/support-road-clearance.json)
confirms that Olympic has no support vertex above its bearing. Fourth Street's
crosswall reaches only 0.005859375 m above its bearing, below the recorded road's
running surface at +1.8 m. Its decorative side towers intentionally rise higher.
Their original near-LOD ornament projects 0.139892578125 m inward from the
measured deck-edge width even above that running surface, as retained in the
[height-clipped measurement](../../../artifacts/arch-assembly-20261122/artdeco/fourth-upper-ornament-clearance.json).
The fix preserves this source contour. Native adjacency collision handling must
be checked; deduplicating supports alone is not evidence of collision acceptance.

## Boundary collision evidence and unresolved work

Fifteen actual Artdeco collision pairs are retained in
[the scoped record](../../../artifacts/arch-assembly-20261122/artdeco/source-collision-pairs.json).
Olympic support roles 1 and 5 have identical world poses but different edge owners;
their lower footings overlap. Fourth Street portals at the common boundary have
opposite headings and positions approximately 4 m apart, reflecting each edge's
2 m endpoint extension. Their solid members intersect other portal roles and the
neighboring network.

The earlier singleton fixed sequence prevented additional interior nodes in one
course; it did not deduplicate terminal piers when separate courses connect.
That earlier limitation is now an observed bug, not an acceptable final outcome.
Height alignment alone cannot repair duplicate boundary ownership. Both archived
candidates use root `NetObjectPlacement.Node` supports and an ordinary bridge
sequence. They retain the measured arch reference lengths of 80 and 29.5 m.
Native node ownership avoids one complete support per edge end, but its heading,
actual composed cut endpoints, and abrupt-end suppression still require native
acceptance. An ordinary node is not a promise of a fixed endpoint reservation.

Fourth Street moves the three rigid source roles' local origins by exactly +2 m
along Z, across all three LODs. This puts the node plane inside the original
transverse wall rather than changing its geometry. X, Y, UV and material data
are unchanged. The [contact check](../../../artifacts/arch-assembly-20261122/artdeco/node-contact-regression.json)
verifies 54 terminal pose identities at 48, 80 and 112 m under the explicitly
assumed terminal headings. Forty-eight ray intersections at all four arch stations through actual source
triangles establish that the contact plane is enclosed by wall material. This
is stronger than a bounding-box overlap but does not execute the native node job.
The later [captured-node check](../../../artifacts/arch-assembly-20261122/artdeco/captured-node-contacts.json)
shows that these assumed opposite terminal headings are not provided by ordinary
Node placement: the stored node forward vector follows the same course direction
at both ends. Therefore the 54 conditional identities are not evidence of actual
terminal source-pose identity. Ten recorded Artdeco endpoints have cut-centre
longitudinal offsets within 0.000212 m of their raw nodes (capture rounding scale).
These old native samples support the contact-plane investigation; they do not
validate a repaired candidate or establish behavior for mixed-width intersections.

The Olympic candidate uses source end roles 1–4 as its complete shared-node template.
Its upper pier begins at the arch contact plane and extends 1.25 m outward;
unlike Fourth Street, this plane is not inside a symmetric support. The original
opposite end uses a different atlas location and an independently simplified
far LOD. The [surface comparison](../../../artifacts/arch-assembly-20261122/artdeco/olympic-end-surface-comparison.json)
and [UV comparison](../../../artifacts/arch-assembly-20261122/artdeco/olympic-end-uv-comparison.json)
retain these differences. Reusing one original template preserves that template's
own UV and LOD chain, but is not proof of complete original-assembly appearance
identity. This deliberate template unification retains the selected source end's
complete LOD/UV chain; it does not claim the two original atlas locations are
interchangeable. The opposite-end resources remain intact. Native contact
behavior remains under evaluation.

The [arch-to-template contact measurement](../../../artifacts/arch-assembly-20261122/artdeco/olympic-template-contact.json)
finds zero vertex-to-support-surface distance for both source arch ends in LOD0/1.
In LOD2 the selected template's original end remains coincident, while the other
end has a maximum 0.0795831004 m surface distance in the column domain. This is
a specific far-LOD interface discrepancy, not merely a texture-atlas difference.
The [reproducible checker](../../../artifacts/arch-assembly-20261122/artdeco/check_olympic_template_contact.py)
measures surface distance only; it does not classify closed-solid containment or
prove a rendered hole. Native ownership and interface acceptance remain separate.

No source material or UV data is rewritten and no collision flag is disabled.
Connected-span ownership and seams, terminal orientation,
native placement, near/far appearance and saved reload remain pending verification.

## Isolated native node probe

After production was frozen to the height-only repair, the retained
[probe source](../../../artifacts/arch-assembly-20261122/artdeco/ArtdecoNodeProbe.cs)
executed the game's actual `UpdateSubObjectsJob.CreateSubObjects` and command-buffer
playback in a separate Unity 2022.3.62f2 project. Three node calls with three roles
created nine objects, and three node calls with four roles created twelve. Two
edge calls per role count created none. Reading the 21 resulting ECS transforms
confirmed owner Y=30 plus local Y=-2 yields Y=28 exactly once. All retained the
same yaw-pi rotation; no terminal reversal was introduced by ordinary Node flags.
The [native summary](../../../artifacts/arch-assembly-20261122/artdeco/native-node-summary.json)
records all ten calls and the limits of this result.

These are controlled native function executions, not live repaired bridges.
The probe does not include collision geometry, connected-edge/AbruptEnd cases,
actual source contact surfaces, or complete course generation. The initial empty
host crashed during Burst initialization. Supplying a separate local copy of the
same Burst 1.8.23 package used by the earlier successful probe allowed all tests
and result writes to complete. The host then crashed in native world teardown;
the log and summary explicitly retain that failure. This is not a claim that a
complete game world or clean editor shutdown passed. Production remains the
safe height-only repair.

The retained [bearing checker](../../../artifacts/arch-assembly-20261122/artdeco/check_bearing.py)
and [contact checker](../../../artifacts/arch-assembly-20261122/artdeco/check_node_contacts.py)
take explicit source and repository paths; their help lists the required inputs.
They can be rerun after scratch-directory cleanup without assuming an installation
drive or user profile.

## Resumed shared-node repair

The subsequent repair replaces the temporary height-only recipe above. Both
generators now use one complete support per native node, split only into their
measured solid roles (Fourth Street: three; Olympic: four). Edge-end placements
and the singleton fixed course were removed. Fourth Street's nine source-origin
arrays are translated by the measured two-metre contact-frame offset; all source
face and material-attribute mappings remain unchanged. The original snapshots
are identified by `artifacts/paris-artdeco-final-20261122/artdeco/original-backup.txt`.

The updated native probe includes actual Node and ConnectedEdge components with
one/two/one incident edges at the three tested nodes. Actual CreateSubObjects
and command-buffer playback produced three/four roles at each node and zero
additional roles on edge calls. All 21 poses retain the same yaw, including the
terminal node. This is function-level topology evidence; collision evaluation
is separate. The host again crashed during World.Dispose after writing the
complete result, so clean host completion is not claimed.

An earlier Olympic endpoint-distance checker reflected X at the second end;
ordinary Node placement does not do so. The corrected checker measures a maximum
LOD2 endpoint-to-template distance of 0.307843 m, with zero at LOD0/1. This is not
proof of disconnected structure: that end's arch continues into the support's
source depth. Exact segment/triangle intersections in the complete interface
find contact in all 108 combinations of three LODs, two ends, two columns,
longitudinal scales 0.6/1/1.4 and slopes -0.2/0/0.2 (at least eight distinct
non-coplanar contact points per combination). These reconstruct straight native
frames offline; they do not prove visual seam quality or native collision
acceptance. The attempted 0.625 m support recentering failed its contact test
and was never applied.

Reproduction and raw outputs are retained under
`artifacts/paris-artdeco-final-20261122/artdeco/`: `ArtdecoNodeProbe.cs`,
`native-topology.txt`, `native-editor.log`, `check_actual_contact.py`,
`actual-contact.json`, `check_overlap_contact.py`, `check_overlap_contact.json`,
`fourth-contact.json`, and `recipe-verification.json`. Native collision acceptance,
final build/deployment and game appearance/load validation remain separate gates.
