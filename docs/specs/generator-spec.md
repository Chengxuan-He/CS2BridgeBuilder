# Generator Spec

Required companion: [Generator Contract](../contracts/generator-contract.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](../contracts/reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="generator-shared-structure-coordinate-execution"></a>

## Shared structure coordinate execution

All styles use the general contract's [common data-driven SIMD pipeline](generation-spec.md#generation-cpu-affine-geometry-execution).
Style-specific measured binary parameters, memberships and topology recipes remain data.
The shared executor owns operation dispatch, packed arithmetic, explicit rounding stages,
ordered writes and output publication. Offline producers encode interleaved XYZ stages
and activity masks; the executor must not recognize arithmetic expressions or gather
coordinates into axis columns. Native mesh construction consumes the owned packed
coordinate target directly. Do not replace scalar style loops with a growing
set of per-style SIMD wrappers or retain alternate style-owned coordinate executors.
Offline producers lower their measurements to the shared program representation; native
geometry/material realization retains its existing ownership and thread boundaries.

<a id="generator-native-network-fields"></a>

## Native network fields

Before handing a generated bridge to preview or native serialization, resolve the network
records required by native dependency enumeration and initialization. Include both decks
and all private prefabs in the export plan. Follow network sections, overhead and underground
sections, conditional children, pieces, lanes, crosswalks, auxiliary networks and placements
in memory. Visit a shared prefab once per operation. Read the original road and shared
dependencies without assigning to them. Only the private bridge receives generated records.

Each network and each attached section extension needs a section array. A section may
omit its child and piece arrays. Edge and node states, fixed segments and piece lanes may
omit their arrays. If supplied, these arrays require complete entries. A network placement,
piece object, lane or crosswalk must reference its native target. An object placement
component requires its array and entries, including when the array is empty.
`ObjectInitializeSystem` allows an absent child target. Preserve this distinction.
When every donor placement is excluded and nothing needs replacing, leave a network
without a placement component unchanged.

A missing required record stops the hand-off before saving or publishing. Report the
affected prefab, field and array index when applicable. Use the same read-only traversal
for a loaded network during self-check. Keep missing data distinct from an unrelated
exception while reading a prefab. Do not require each dependency to register as a root.
