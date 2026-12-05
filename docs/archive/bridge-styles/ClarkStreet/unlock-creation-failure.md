# Clark Street permanent-creation unlock failure

## Observed failure and change

After Clark generation completed, permanent creation called the inherited
`ApplyUnlocks`, which dereferenced `BridgeStyleVariant.Donor`. Clark is a recorded
variant without a live network donor, so that access threw. Preview exits before
this permanent-only stage and did not exercise the failure.

`ClarkStreetBridgeGenerator` now overrides `ApplyUnlocks` and passes its recorded
native inputs through the existing `MovableUnlockInputs`, `BridgeUnlockSnapshot`
and `BridgeNativeUnlock` path. The selected road does not replace Clark's policy.
The common writer still materializes native AND/OR groups before the first save.
No geometry, material, native fee, asset identity or existing saved owner changes.
There is no new player-facing text; existing localized failure handling remains.

## Native evidence

The installed mod remains revision 2 with the archive identity in
[the source audit](source-audit.md). [The extracted inputs](evidence/unlock-inputs.json)
record archive/root/map hashes and every ordered native identity.
`Unlockable.m_RequireAll` contains `DevTreeNodePrefab/BasicRoadServiceNode` and
`FeaturePrefab/IntroListCompleted`; `m_RequireAny` is empty and
`m_IgnoreDependencies` is false.

The 38 implicit inputs comprise 27 source section entries, the Bridge aggregate,
Zone Block, Roads service, seven underground section entries and the
RoadsMediumRoads UI group. Repeated occurrences are retained in the input recipe;
the existing native-expression writer owns equivalent-group deduplication.

Native implementation was inspected with ILSpy 9.1.0.7988 against Game.dll SHA-256
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
The retained [native extracts](../../../../artifacts/recorded-runtime-failure/clark/native)
and [extract hashes](../../../../artifacts/recorded-runtime-failure/clark/native-extract-hashes.json)
cover the following behavior:

- `NetGeometryPrefab.GetDependencies` includes sections, aggregate and non-null style;
  `RoadPrefab.GetDependencies` adds a non-null zone block.
- `PrefabInitializeSystem.LateInitializePrefab` excludes the explicit unlock
  component from implicit dependency collection and respects component
  `ignoreUnlockDependencies`. `NetSubObjects` sets that property to true.
- `ServiceObject`, `UndergroundNetSections` and `UIObject` supply the corresponding
  inputs. The null `PlaceableNet.m_UndergroundPrefab` adds no dependency. The
  remaining active root components add no references through `GetDependencies`.
- `PrefabBase.GetDependencies` can add its provider ContentPrefab. The native
  `GetOrCreateContentPrefab` creates that object with only `ModRequirement`;
  it has no unlock component or dependency and `PrefabSystem.IsUnlockable` is
  false. It therefore contributes no progression clause. Source-mod availability
  still uses the existing catalogue/request prerequisite boundary.
- `Unlockable.LateInitialize` includes unlockable implicit inputs as RequireAll,
  followed by explicit RequireAll/RequireAny inputs. The shared snapshot helper
  applies the same filtering and preserves initialized native nested conditions.

## Reproduction and verification limits

Run `tools/GeometryMetaprogram/ClarkStreetUnlockInputs.py ARCHIVE NATIVE_MAP OUTPUT`,
using the source archive and `evidence/native-guid-resolutions.json`. This emits
the immutable C# recipe and its JSON evidence without requiring the original
network Prefab at runtime. The producer accepts explicit paths; its source audit
files and native extracts are development evidence, not packaged dependencies.

Offline verification passed archive identity, 38 ordered implicit identities,
both explicit native gates, empty OR inputs and byte-identical producer/runtime
recipe output. Shared integration owns the production build and compiled route
check. Native permanent creation, locked/unlocked behavior and subsequent cold
inspection still require game acceptance. A passing preview or build does not
establish those outcomes. The running game was not closed or replaced.
