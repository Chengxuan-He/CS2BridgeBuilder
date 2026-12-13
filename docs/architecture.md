# Current implementation architecture

This is a descriptive guide to the current source tree, not an additional normative authority.
The [constitution](constitution.md), [contracts](contracts/README.md) and
[specifications](specs/README.md) define requirements. The routes below were checked against source;
this document does not certify a successful game run, visual result, cold load, GPU/driver combination
or cloud session. Historical evidence records describe only their inspected implementations.

## Modules and responsibilities

| Area | Current entry points | Responsibility |
| --- | --- | --- |
| Mod lifecycle | [Mod.cs](../src/BridgeBuilder/Mod.cs) | Startup permission prerequisite, host/settings/localization, mod program registration, scheduled systems, disposal and recovery presentation |
| UI and requests | [BridgeBuilderUISystem](../src/BridgeBuilder/UI/BridgeBuilderUISystem.cs), [BridgeRuntimeRequests](../src/BridgeBuilder/Runtime/Infrastructure/BridgeRuntimeRequests.cs) | Selection and management bindings, request delivery and completion messages |
| Generation | [BridgeGenerationSystem](../src/BridgeBuilder/Systems/BridgeGenerationSystem.cs), [composition](../src/BridgeBuilder/Systems/BridgeGenerationSystem.Composition.cs), [router](../src/BridgeBuilder/Bridges/BridgeGeneratorRouter.cs) | Selected road/style composition, private owned graph, style-specific transformation |
| Preview | [preview orchestration](../src/BridgeBuilder/Systems/BridgeGenerationSystem.Preview.cs), [renderer](../src/BridgeBuilder/Runtime/Preview/BridgePreviewRenderer.cs) | Revision-bound generation work, temporary graph rendering and cleanup |
| Publication | [BridgePublicationSystem](../src/BridgeBuilder/Systems/BridgePublicationSystem.cs), [management](../src/BridgeBuilder/Systems/BridgeGenerationSystem.Management.cs) | Native registration and scheduled readiness before creation completion and activation |
| Deletion | [BridgeOwnerCleanupSystem](../src/BridgeBuilder/Systems/BridgeOwnerCleanupSystem.cs), [BridgeShutdownCleanup](../src/BridgeBuilder/Runtime/Removal/BridgeShutdownCleanup.cs) | Placed instances, catalogue exclusion, final world checks and deferred file cleanup |
| Persistence | [BridgePrefabPersistence](../src/BridgeBuilder/Runtime/Persistence/BridgePrefabPersistence.cs), [BridgeDependencyPersistence](../src/BridgeBuilder/Runtime/Persistence/BridgeDependencyPersistence.cs) | Owned native files and persisted external dependency copies with their identities |
| Asset colors | [BridgeAssetAppearance](../src/BridgeBuilder/Runtime/Appearance/BridgeAssetAppearance.cs), [BridgeAssetPaletteSurface](../src/BridgeBuilder/Runtime/Appearance/BridgeAssetPaletteSurface.cs) | One persisted owner palette used by creation, management edits and self-check; native resource refresh after commit |
| Inspection and recovery | [BridgeStartupAssetSystem](../src/BridgeBuilder/Systems/BridgeStartupAssetSystem.cs), [BridgeDiskAudit](../src/BridgeBuilder/Runtime/Inspection/BridgeDiskAudit.cs) | Existing owner discovery, dependency repair, migration, disk audit and scoped recovery results |
| Material programs | [restoration](../src/BridgeBuilder/Runtime/Rendering/BridgeCustomShaderRestoration.cs), [registry](../src/BridgeBuilder/Runtime/Rendering/BridgeCustomShaderRegistry.cs) | Register embedded mod-owned native material graphs and queue variants |

The `Runtime` directory contains persistence, ownership, rendering and integration helpers as well as
runtime state; its name does not mean all its operations run on every frame. Tools under `tools` are
offline development/build utilities, not the player's startup pipeline.

## Runtime source layout

Runtime files are grouped by responsibility below. These directories are navigation boundaries,
not separate assemblies or namespaces: all moved types retain `BridgeBuilder.Runtime` and their
existing names. Related partial files stay together.

| Directory | Responsibility |
| --- | --- |
| `Runtime/Appearance` | Asset palette, profile, edit state and persistent appearance transactions |
| `Runtime/Catalog` | Asset identity/catalogue metadata, native presentation, icons and unlock descriptions |
| `Runtime/Persistence` | Owned files, dependencies, serialization references, identity allocation and export |
| `Runtime/Inspection` | Startup inspection, migration, recovery and inspection-scoped services |
| `Runtime/Rendering` | Material programs and generated layouts, prepared inputs, native geometry/render resources and diagnostics |
| `Runtime/Preview` | Temporary scene, geometry sampling, drawing, rendering and preview state |
| `Runtime/Removal` | Confirmed deletion, native retirement and deferred cleanup lifecycles |
| `Runtime/Integration` | Scoped native/third-party railway seam integration |
| `Runtime/Infrastructure` | Request delivery, logging fallback and restart process entry |

The shader graph authoring tools accept an explicit output directory. Their generated
`BridgeNativeProgramLayout.g.cs` and `BridgeNativePaletteLayout.g.cs` are retained under
`Runtime/Rendering`; changing that source location does not change embedded program identity.

## Startup and lifetime

[BridgeInspectionPermissions](../src/BridgeBuilder/Runtime/Inspection/BridgeInspectionPermissions.cs) probes
isolated temporary files once per startup across the configured asset root and profile working
locations, including virtual-texture storage. It performs write/read/move/delete IO. A successful root
probe is not proof that every child file has the same ACL. `Ready == false` returns from `OnLoad`;
required permission denial throws the dedicated exception. Mod program registration failure is logged by
`OnLoad` and does not itself take that early-return path.

Generation is scheduled before `PrefabUpdate`; publication is scheduled after the native
`UnlockSystem` in `MainLoop`. UI and startup inspection run in UI update phases. Publication clears
its pending completion before invoking the callback, and does not recursively drive native systems.
Disposal removes hosts/settings and stops owned work/hooks. The shader registry intentionally retains
native registrations that meshes may still reference, rather than unloading them with the panel/mod
cleanup. These are source-level lifetime decisions, not a promise that every third-party API call
cannot fail.

## Preview and permanent creation

Preview and creation share composition, not asset identity or publication. A create request generates
a fresh graph; it does not promote the preview objects. Preview work uses selection revisions and
cancellation so obsolete continuations can release their temporary objects. Permanent creation saves
owned nodes and dependency snapshots before publication. The publication callback reports native
readiness before management completes the request. Failures are reported by the relevant stage;
a successful preview does not establish persistence or activation success.

See the [generation reading scope](contracts/reading-map.md#bridge-generation-contract),
[preview contract](contracts/preview-contract.md) and [preview specification](specs/preview-spec.md).

## Persistence, existing bridges and recovery

The generated graph has owner-scoped names and paths and native asset identities.
[BridgeDeckProducts](../src/BridgeBuilder/Runtime/Persistence/BridgeDeckProducts.cs)
checks outgoing references using the same serialized fields and containers as the
private graph cloner. Palette edits and portable migration share the cloner's
copy path for existing assets with provider types. The dependency saver copies
needed external inputs with their original CIDs. The file reader checks loose
assets against the current sidecar.
Persistence and native registration are separate steps.

The generation system reads export settings on world load and uses in-memory
defaults if the file cannot be read. Catalogue refresh combines readable export
history with registered bridge identities and discovers Road Builder roads
independently. Permanent creation reads the history before allocating a UUID.

[Deferred removal](../src/BridgeBuilder/Runtime/Removal/BridgeDeferredRemoval.cs)
observes save notifications and the task returned by the corresponding native save.
The native serializer's enabled state also covers editor writes.
[Deletion intents](../src/BridgeBuilder/Runtime/Removal/BridgeDeletionIntent.cs) keep a
marker in the owner directory and the cleanup ledger and root identity evidence outside
it. Management and deferred removal share map and catalogue checks. During normal
shutdown the cleanup system rechecks placed references and observed structures before
world disposal. Only the final Unity quit callback can remove eligible directories.

Startup inspection waits for asset loading and main-menu readiness.
[BridgeOwnerMappings](../src/BridgeBuilder/Runtime/Inspection/BridgeOwnerMappings.cs)
uses [BridgeMappingTarget](../src/BridgeBuilder/Runtime/Inspection/BridgeMappingTarget.cs)
to resolve links inside UUID trees. It stages ordinary local copies, preserves external
targets and reports unresolved UUIDs to the shared file-access layer. Catalogue,
dependency, export and deletion paths consult this exclusion. Physical overlap checks
retain paths occupied by excluded owners. Inspection checks the legacy backup location,
resumes pending player deletion and reads the remaining owners and their persisted
dependencies.
The cache inventory keeps owner paths alongside native registrations. The dependency
reader checks declared resource bodies before supplementation. Inspection then handles
portable migration, legacy naming, layout and disk audit. Availability of an optional
source or registration of every non-network dependency provides no blanket exemption.
Recovered disk references remain distinct from stale live references so later writes
cannot serialize nulls back into repaired files. Shared program restoration errors are
logged separately from owner failures.

Inspection retains owners for retry when it cannot verify a source or complete a
transaction. Confirmed irreparable damage and obsolete owner programs enter the
owner-scoped backup and removal path. The deletion fallback applies only if creating
or testing the backup destination fails for lack of permission. Required source and
working-file permissions retain their separate exception policy.

Changed outcomes remain pending until the native notification UI is ready. Healthy migrations
show an informational result without requesting a restart. The report tracks observed failed native
loading separately from changed files; only the recovery path that requires a restart passes that
condition to `Mod.ShowRecoveryMessage`. That dialog invokes
[BridgeGameRestart.Run](../src/BridgeBuilder/Runtime/Infrastructure/BridgeGameRestart.cs) only after confirmation.
The helper's process launch and relaunch remain external failure boundaries, not universal restart
acceptance. Agents do not start or close the player's game.

The authoritative owner outcomes, permission exceptions and subsequent unchanged-run requirements
are in the [self-check contract](contracts/self-check-contract.md) and
[specification](specs/self-check-spec.md); persistence details are in the
[persistence contract](contracts/persistence-contract.md) and [specification](specs/persistence-spec.md).

## Version migration boundary

Self-check owns published Bridge Builder old-format migration into the current representation.
Ordinary runtime consumers must not interpret older Bridge Builder representations. Native
source formats and passive historical schema types needed for deserialization are separate:
the latter expose migration input without activating old runtime behavior. This is the required
responsibility boundary; source audits and cold migration tests establish its implementation.

## Asset appearance

Creation, management and self-check share [BridgeAssetAppearance](../src/BridgeBuilder/Runtime/Appearance/BridgeAssetAppearance.cs).
The owner Prefab stores current and Reset palettes; eligible render Prefabs and owned NetworkPalette
Surfaces store the derived values. A management commit backs up changed payloads and CID sidecars,
writes the owned graph, then refreshes those native resources. Preview keeps separate temporary
materials. There is no map-instance palette system, shader override, prefab-archetype prevention or
saved-instance cleanup. Native placement behavior remains native, and the mod stores no palette in
city entities. See [asset-color requirements](specs/material-spec.md#native-bridge-instance-colors).

## Material build and runtime boundary

[BuildNativePalette.py](../tools/MaterialShaders/BuildNativePalette.py),
[BuildNativeLayered.py](../tools/MaterialShaders/BuildNativeLayered.py) and
[BuildNativeDecal.py](../tools/MaterialShaders/BuildNativeDecal.py) compile the programs offline.
[BuildNativeMaterialGraph.py](../tools/MaterialShaders/BuildNativeMaterialGraph.py) and
[BuildNativePaletteGraph.py](../tools/MaterialShaders/BuildNativePaletteGraph.py) produce the
native Shader/Material/AssetDatabaseResources graphs embedded in the mod. Runtime imports their
serialized material descriptions into the active MaterialLibrary; it does not rebuild a Material
from a separate recipe or compile HLSL.

[MovableCustomShaderAsset](../src/BridgeBuilder/Bridges/Common/Movable/MovableCustomShaderAsset.cs)
loads the embedded BoneDecal, WorldLayeredPbr and NetworkPalette graphs. The
[program identity helper](../src/BridgeBuilder/Runtime/Rendering/BridgeNativeMaterialProgram.cs) hashes the
logical family and full signed-int render queue independently of bundle bytes. Queue identity is
also stored as the Surface integer property `BridgeBuilder_RenderQueue`. Runtime configuration
changes the recorded native identity/queue fields, not compiled shader bytecode.

[Startup registration](../src/BridgeBuilder/Runtime/Rendering/BridgeCustomShaderRestoration.cs) runs from
`Mod.OnLoad` and game-load completion. Each pass registers default programs, reads currently
discovered owned current Surface headers and registers their explicit queue/template variants.
Generation and preview prepare the required family/queue on demand through the same registry
before creating dependent consumers. The [loading workflow](specs/custom-shader-spec.md#custom-shader-loading-workflow) defines this ordering. The registry retains the
owning native bundles while published descriptions remain in use. New bridges and exports contain
Surface references but no owner-local program payload; Bridge Builder remains required.

Legacy custom-program evidence is classified only during self-check by
[BridgeLegacyShaderOwners](../src/BridgeBuilder/Runtime/Inspection/BridgeLegacyShaderOwners.cs).
A retired owner alone does not trigger restart. Ordinary generation, preview and UI
do not delete legacy owners. Unrelated shader failures provide no evidence of the old protocol.
Historical prototype and integration results remain in the
[material graph evidence](archive/audits/native-material-graph-authoring-prototype.md) and
[production integration record](archive/audits/production-native-material-graph-integration.md);
they do not certify the current game, graphics driver or cold-load result.

See the [material contract](contracts/material-contract.md) and
[specification](specs/material-spec.md) for required ownership, binding and program compatibility.
Precompilation does not eliminate Unity/container compatibility or driver execution differences.

## External boundaries and evidence limits

Files and asset databases, Unity/native prefab and rendering APIs, UI bindings and the restart helper
are separate integration boundaries. Windows path mappings and filesystem permissions are relevant
to persistence/recovery; GPU/driver and Unity versions are relevant to native realization. Compiler
and architecture variation must not be inferred away from one successful local build. GeForce NOW
is a cloud-host scenario, not a local GPU test or a guarantee of mod availability.

The [compatibility principles](constitution.md#backward-and-cross-environment-compatibility) and
[development review](contracts/development-contract.md#project-compatibility-review) govern changes.
The [cross-environment contract](contracts/cross-environment-contract.md) and
[specification](specs/cross-environment-spec.md) define manual/pre-release evidence. This source review
performed no game launch, GPU/cloud execution, build, deployment or automatic-restart test.
