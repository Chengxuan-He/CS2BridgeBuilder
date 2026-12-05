# Burrard native rounded dead-end correction

## Cause and change

The DIYTruss portal carrier supplied both FixedNodeSize and StraightNodeEnd.
Native CalculateNodeGeometryJob branches on StraightNodeEnd at both endpoints,
calling CalculateStraightSegment instead of the ordinary middle-segment path.
This explains a straight road surface end while native lane markings retain their
independent U-turn layout. The correction removes only StraightNodeEnd from the
portal composition-state array; the adjacent comment now describes this distinction.

FixedNodeSize, the measured 4.56026459 m node offset, four portal solid roles,
all structural render requests and LODs, node-half selectors, and default heights
are retained. No generated asset, shared pipeline, geometry recipe, icon or
validation method is modified by this correction.

## Verification

The production-source-linked orchestration fixture runs two owners and asserts
that the carrier state is exactly FixedNodeSize and its offset is unchanged.
It verifies 48 render requests, four node-owned portal parts per owner, complete
LOD requests, owner isolation, retained selected non-pillar attachments and four
conditional structural pieces. Its native factory is substituted.

Comparison with the retained 2026-11-21 recipe confirms identical widths,
lengths and height ranges for all four pieces and identical terminal selectors.
An initial whole-record comparison also detected pre-existing changes to the
edge admission requirements; those historical differences are not attributed
to this correction and are not reverted.

Artifacts and runnable fixture:
[arch evidence](../../../../artifacts/burrard-connection-20261202/arch/).
Native consumer evidence is retained in
[GeometrySystem](../../../../artifacts/native-bridge-lengths/native/Game.Net.GeometrySystem.cs)
at lines 1945 and 2009.

## Separate unresolved placement error

This change does not establish that the reported InvalidShape connection failure
is fixed. CheckGeometryShape consumes the generated node segments and could be
indirectly affected. A separate FixedNodeSize validation branch directly tests
original curve tangents against node rotation, or Intersection, independently of
StraightNodeEnd. The actual failing branch still requires captured native evidence.
Game visual acceptance, connected placement and cold loading remain pending.
Existing saved owners retain their serialized states; this generator change alone
does not rewrite them.
