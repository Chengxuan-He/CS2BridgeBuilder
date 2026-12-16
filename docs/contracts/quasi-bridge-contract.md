# Quasi-bridge contract

This contract and the [quasi-bridge specification](../specs/quasi-bridge-spec.md) are normative
for Quay, Pier and Dam work under the [combined reading scope](reading-map.md#quasi-bridge-contract).

## Sources and generation

The style author owns the evidence for each native variant, its functional role and dependencies.
Record game build, source identities, component graphs, native consumers, measured geometry and
unresolved questions in the [archive](../archive/README.md). Supply immutable variant data to
the generator and retain each variant's provenance when grouping sizes.

The style generator owns structural and functional metadata, attachment positions and geometry.
Resolve conflicts with selected transport data under the [component responsibilities](../specs/quasi-bridge-spec.md#component-responsibilities).
Account for every change to the native graph. Never modify source assets in place.

Shared code retains the [generator lifecycle](reading-map.md#generator-code-contract),
[material processing](reading-map.md#material-generation-contract) and
[preview](reading-map.md#bridge-preview-specification) responsibilities. Integrate each style
with the catalogue, stable route, localized UI, creation actions and management in the same change.
Preserve existing bridge behavior and the native simulation's ownership of placed entities.

## Application of shared bridge rules

The complete [generation scope](reading-map.md#bridge-generation-contract) applies to all three
families. The following assignments identify where shared requirements affect quasi-bridges.
Specialist exceptions remain limited to their named subjects.

| Responsible party | Required handoff |
| --- | --- |
| Prototype author | Supply the complete native component and dependency graph, measured part membership, reference frames and corresponding LODs. Trace field semantics to native readers. Compare different native sizes where available and document deliberate differences at their point of use. |
| Generator author | Follow [generator organization](generator-contract.md#generator-inheritance-and-responsibilities). Derive from `BridgeGeneratorBase`, use one concrete generator file per style under `Bridges/Types/<StyleId>/` and keep variant measurements with that style. Shared bases own the lifecycle and remain independent of concrete style IDs. |
| Catalogue and UI owner | Bind the same stable ID, supported modes, ordered sources and route to search, filters, both creation actions, previews and management. Supply every supported locale and refresh names on locale changes without changing asset identity. |
| Asset writer | Classify each reference as generated, unchanged native, external snapshot or temporary. Preserve native registration, thumbnails, unlocks, locales and prices. Keep the source, another owner's files and previously committed output independent of a failed write. |
| Verification owner | Compare complete source and generated graphs, including component presence, flags and defaults. Keep the [width audit](../specs/generation-spec.md#generation-14-preserve-each-archetypes-width-allowance), rendered appearance, placement and simulation findings separate. |

Apply the [movable scope](reading-map.md#movable-bridges-contract) to an actual movable bridge
mechanism. A ferry service, flowing water or animated effect alone does not establish one.
A service subnet or utility crossing does not establish a second transport deck. A double-deck
arrangement requires a matching double-deck archetype. These native network roots do not require
virtual prototype preparation merely because they reference building or object Prefabs.

## Delivery and failures

The asset writer owns the independent output under the [persistence scope](reading-map.md#bridge-asset-persistence).
The existing [self-check](reading-map.md#bridge-self-check-contract) and
[deletion](reading-map.md#bridge-deletion) owners retain their responsibilities.
No additional city-save state, migration path or authority over unrelated assets is granted.

Report missing evidence against the affected variant and continue independent work. Preserve
registered-style behavior during development. Route actual failures through existing error handling
with style, operation and cause. Never silently substitute another provider, ordinary bridge or
decorative asset. Release temporary resources on cancellation or failure.

Apply [creation warnings and defaults](../specs/generation-spec.md#creation-warnings-and-defaults)
to the original cause across asynchronous boundaries. Only an actual file or directory I/O
failure may trigger a creation warning dialog, once and localized. Keep other failures in their
prescribed diagnostic channels. Do not publish an incomplete required assembly. Dispose of
independent resources even if one release fails and preserve the original failure.

The implementer owns [acceptance evidence](../specs/quasi-bridge-spec.md#acceptance) per style.
Report offline results, observed native behavior and pending human checks separately.
A service requires native evidence before it can be claimed as working.
