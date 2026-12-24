# Preview Contract

Required companion: [Preview Spec](../specs/preview-spec.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="preview-1-scope-and-authority"></a>

## Scope and authority

This document consolidates the existing requirements for creation and management previews of
fixed, movable and supported double-deck bridges. It specifies required behavior, not a claim
that every implementation or visual check is complete.

Follow the [project contract](reading-map.md#project-contract) and
[bridge generation contract](reading-map.md#bridge-generation-contract), the
[movable bridge contract](reading-map.md#movable-bridges-contract), and the
[asset persistence policy](reading-map.md#bridge-asset-persistence). These contracts govern generation,
source isolation, ownership, error handling and acceptance. This specification does not authorize
new generation exceptions or changes to persisted bridge behavior. Use the
[custom shader table](../specs/custom-shader-spec.md#custom-shader-table) for program eligibility
and the [material contract](material-contract.md) for mod-enabled registration.

<a id="preview-6-materials-and-temporary-resource-ownership"></a>

## Materials and temporary resource ownership

Reuse compatible native assets. Geometry motion alone does not justify creating new textures,
materials or shaders. Necessary native network-to-object conversions follow the persistence policy
and must document the actual representation change. Material reuse, native conversions and
offline-prepared resources follow the material generation contract. Moving markings follow
the direct-skeleton rules in [movable contract sections 18–19](../specs/movable-spec.md#movable-18-marking-layout-mesh-and-native-material). Their shader consumes the same
current mechanism bones in the open pose, without a historical parent-transform follower.

Reuse original material instances when no state differs. Private Unity instances are permitted
only when preview bindings, animation or rendering state must differ from shared game materials. Never mutate the game's shared instances. Such copies do
not by themselves authorize dynamic shaders or permanent asset export. Preview must exercise
the same registered programs and binding protocols as permanent generation. This includes the
skeletal programs for moving decals and layered roads, and `NetworkPalette` for network
surfaces that require the source palette protocol.

Keep generated preview assets in their private temporary scope. Where serialized CID lookup cannot
resolve a private asset, retain its direct object references and balanced property leases for the
preview lifetime. Do not globally publish temporary assets to repair a lookup failure.

The preview draw owner also owns the temporary beam end faces authorized by the
[presentation cross-section specification](../specs/preview-spec.md#presentation-beam-cross-section-caps).
Their profile and material inputs come from the actual selected-road composition. They must not
enter generator output, network topology, saved-owner dependencies or export. This scoped display
addition does not authorize concealing a generation defect or changing shared source resources.
The same draw owner enforces the selected-network presentation boundary for lane visuals,
including rails and sleepers, under the [lane boundary specification](../specs/preview-spec.md#lane-geometry-at-presentation-boundaries).
It owns any temporary clipped mesh and its disposal; the native lane/topology owner remains
unchanged. Track and non-road network inputs share these responsibilities.

The preview session owns the [preview world](../specs/preview-spec.md#preview-world-and-navigation)
across both views. View transitions change input ownership and camera state within that session.
Finishing, failing or cancelling a capture releases its transient resources while preserving
the live world. Unwind incomplete initialization on failure or cancellation. When the bridge
changes or the mod interface closes, invalidate publication immediately and retire the world
once. Respect outstanding GPU leases. Destroy renderers and release render resources before
disposing their owning meshes, surface leases and temporary database. Borrowed game assets and existing bridges must survive preview disposal unchanged.

The temporary surface owner must preserve native VT reservation reachability while balancing
every acquired lease, including cancellation and failed acquisition cleanup. Follow the
[surface lease lifecycle](../specs/preview-spec.md#surface-lease-lifecycle) for release ordering,
native reset ownership and cold/warm acceptance. This responsibility changes no saved-asset
format, city entity or instance-rendering behavior.

<a id="preview-existing-material-selection"></a>

## Color-edit boundary

The [color-only refresh specification](../specs/preview-spec.md#color-only-preview-refresh)
governs repeated palette edits after ordinary scene assembly. Reuse the camera, geometry and
material resources; palette/render-state updates and rerendering must not invoke generation or
material creation/cloning. Preview drafts never persist borrowed assets. The UI's native edit
commit crosses the separate [asset color persistence boundary](../specs/persistence-spec.md#generated-asset-colors).
The general permission for necessary initial private material realization above does not permit
new copies on each color edit. Selection identity and monotonically ordered completed appearance revisions govern publication.
The renderer owns progress during continuous edits, coalescing pending samples without starving
intermediate completed frames. The UI owns live texture binding and must retain the
front until its replacement is ready, under the color-only refresh specification.

The preview renderer owns the GPU working targets and completed main and detail outputs
under the [GPU presentation specification](../specs/preview-spec.md#gpu-presentation-for-both-views).
The live image provider serves only its own current URLs. Retire its callbacks on replacement
or closure. Keep UI-owned textures valid until the native image manager releases its final
reference. Never release a texture still used by the UI or expose incomplete GPU work.

## Existing material selection

Preview and formal generation follow the same [material generation contract](reading-map.md#material-generation-contract).
Full reuse creates no new material; constant converted materials are copied from offline-prepared
resources. No preview-only fallback may change appearance or texel density.

<a id="preview-continuous-background-generation-and-asynchronous-native-dispatch"></a>

## Continuous background generation and asynchronous native dispatch

Preview generation runs continuously on detached background computation and asynchronously dispatched native operations. Do not split ready generation work across frames or impose a 6 ms generation pump budget. Ordinary stage boundaries check cancellation and record diagnostics without forcing a frame yield. Keep dependent pure CPU computations together on workers; native snapshots, Unity/ECS calls and publication remain on the game thread through the engine synchronization context. Worker completion wakes the native dispatcher asynchronously; do not wait for the mod generation system's next tick solely to consume a ready result. A fallback update drain may support environments without a host context. Only actual GPU/render completion that requires engine frame progress may wait for later updates. Never block or busy-wait the game thread for workers. Never run the complete mixed native generation routine through Task.Run.
Exiting interactive preview invalidates only its pending view results and retains the bridge session. The following cancellation rules apply to the entire bridge request only when its lifetime ends.

Every resumed step verifies request cancellation and world lifetime before accessing native state. A changed bridge selection, closed mod interface or host world change invalidates the old result immediately. Do not publish the invalidated bridge result, begin another request on its temporary state, or dispose resources while its GPU request still uses them. Complete required native cleanup, release its private graph and generation-parameter scope, then start the latest selection. Cancellation is not a generation error and must not display a failure for a superseded selection.

Keep formal creation behavior and independently persisted output unchanged. A synchronous compatibility entry may use the same operations without frame yields; it must never synchronously wait for a continuation scheduled to the thread it blocks. Never run Unity/ECS generation wholesale through `Task.Run`, use nested player-loop pumping, or fake responsiveness with an unrelated animation.

Record request identity, resumed-step count, total elapsed time, active main-thread time and maximum single main-thread work interval. Distinguish GPU queue waiting across frames from active work and separately identify indivisible native API calls that cause long main-thread blocking. Total generation time alone does not demonstrate responsiveness. Offline tests must exercise cancellation before and during pending work, stale completion, cleanup and progression over multiple updates; human in-game input/render responsiveness remains a separate acceptance check.

The request pump uses a private synchronization context and execution-context-local parameter, selected-road and prepared-file scopes. Restoring the outer context after each step is mandatory: another game system must not inherit the suspended request. Keep a retained prepared-file lease until request completion; the IO callback's shorter lifetime is insufficient. Pending GPU callbacks own only their buffer/shader lease and do not require the disposed ECS generation system to resume. Cancellation must unwind queued state machines without waiting for GPU completion; a callback releases the remaining native GPU lease on the main thread.

Native operations remain indivisible; measure their blocking duration rather than pretending a frame budget can preempt them. Stage elapsed times include actual worker/GPU/native dispatch waits. Report active execution and dispatch latency separately.

