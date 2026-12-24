> Historical evidence only: the Bridge Builder instance palette uploader, shader overrides and later instance-prevention or saved-instance cleanup experiments are retired. Current behavior is asset-only; see [material specification](../../specs/material-spec.md#native-bridge-instance-colors).

# Native network recolor scheduling audit

## Scope and evidence tier

This read-only inspection supports the network recolor work on 2026-11-21. It is native
decompiled-source evidence, not an executed rendering, allocator or save/load acceptance test.
The installed Game.dll identity used by this investigation is SHA-256
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
Existing ILSpy 9.1 extracts were reused. No game process was started or stopped and no
production code was changed by this investigation.

## Subsequent isolated native instance-storage test

The later isolated Unity 2022.3.62f2 test exercised the actual installed Colossal.Core.dll
registration and CPU instance-storage methods. Its SHA-256 is
`22D6DF2294BE9CFC262EA7C23C14B5393BA6D95CD3305181E1A2662BD5405E4C`.
Retained inputs/results are in `artifacts/network-recolor-20261121/native/`:
`NativeBatchProbe.cs`, `BatchFixture.shader`, `native-batch-report.txt`,
`native-batch-unity.log`, and the supporting `UnsafeBatches.cs` extract.

Actual calls covered RegisterMaterialPropertyType, GetBatchProperties, SetBatchProperties,
AllocatePropertyBuffers, AllocateInstanceBuffers, AsParallelInstanceWriter and generic
SetPropertyValue/GetPropertyValue. Two instances retained distinct three-channel values
and identical source alpha, with independent default/reset override flags. Adding a fifth
property changed the native property layout; explicit reupload restored independent
values. Adding 300 instances and allocating their increased capacity retained the two
existing instances' colors and override flags. All final checks passed; the editor exited
with code zero and the fixture disposed its owned native allocations.

The test used ManagedBatches' private constructor to initialize its native registration
tables without constructing GPU resources. It used the actual Game.Rendering generic
data types, but no GameWorld. This proves the bounded registration/layout/storage cases,
not public Create, GPU metadata consumption, draw output, native UI scheduling, or
save/load. Earlier fixture failures were corrected reflection setup and a mistaken
interpretation of GetPropertyValue's boolean; the final fixture uses tolerance for the
computed floating-point channel input and logs the exact readback vectors.

UnsafeBatches.GetPropertyValue at 1126–1133 always copies the property into its out
parameter. Its boolean tests the WorldToObject update-mask state for native smoothing;
it is not a read-success flag. The fixture registers the native transform builtins and
compares returned values rather than asserting that boolean.

The subsequent production-shader binding fixture also passed with editor exit zero.
The input graph bundle SHA-256 was
`508a5a80a48d08df76f765176e770e4b1aeffa1a90bd93a68f60fd8d2827470a`.
Its container exports AssetDatabaseResources, which cannot be treated as a direct
Shader asset in the isolated project. The fixture changed only its own copy's container
and preload entry to expose the existing Shader. The entire 588816-byte Shader object
remained identical, SHA-256
`740ef850ffed744b1b4020d599636edb98373d802c7a0a5db640097e16333730`.
This is recorded by `shader-container-proof.json` and `expose_fixture_shader.py` beside
the retained fixture bundle.

`NativeRealBatchProbe.cs` loaded that exact shader (95 properties) and registered the
actual production properties `_BridgeBuilderInstanceColor0`, `1`, and `2` as float4.
Native group property indices were 0, 1 and 2. Independent instance RGB values, each
channel's default $w=0$, enabled $w=1$, reset $w=0$, and retention after instance-capacity growth
all passed. See `real-native-batch-report.txt` and `real-native-batch-unity.log` in the same
artifact directory. Here w is an override flag, not source alpha; preservation of source
alpha belongs to the shader's appearance logic and was not tested by this CPU fixture.
The production AssetDatabaseResources graph loading path and GPU rendering remain
outside this specialist fixture's verified scope.

## Native customization entry and binary payload fixture

The later `NativeColorUiProbe.cs` fixture executes actual private methods of
VisualCustomizeSection using an isolated ECS World. A generated subclass suppresses UI
creation/destruction and supplies a controlled selectedEntity getter; the command-buffer
barrier and UI methods are native. RequestUpdate uses an isolated native UIUpdateState
object. This deliberately avoids constructing the full UI/game system graph.

The final `native-color-ui-report.txt` records passing functional checks for an existing
edge becoming eligible after adding MeshColor and a disabled CustomMeshColor buffer,
without replacing the edge or its prefab. Actual OnUpdateMeshColor changes only the
requested channel, retaining the two other baseline colors, and the native EndFrameBarrier
enables the custom buffer. Actual CustomMeshColor.Serialize with native BinaryWriter
produces 48 bytes, and native BinaryReader/Deserialize restores all three RGBA colors.
The reader uses an independently allocated native byte array populated with those
serialized bytes. A reconstructed entity containing this deserialized buffer is read
correctly by native GetCurrentColorSet. Native ResetToDefault disables and clears the
custom buffer. Between simulated frames the fixture calls native AllowUsage on the
SafeCommandBufferSystem, as the game scheduler does.

These functional assertions completed and were flushed before a known isolated-world
editor shutdown failure. Process exit was 1073741845, not zero. The fixture is not a
successful whole-process run or full city-save reload test. Source, report, shutdown log,
and supporting native extracts are retained in the same artifact directory under
`NativeColorUiProbe.cs`, `native-color-ui-report.txt`, and `native-color-ui-unity.log`.
The native EnableableBufferElementDataSerializer source additionally records enable bits
at 46–59, writes enabled buffer contents at 75–123, and restores disabled states in its
reader. That enabled-state persistence evidence is static inspection; the fixture only
executes the individual CustomMeshColor binary payload methods.

## Selection and explicit-channel semantics risks

An actual aggregate entity with AggregateElement pointing to the eligible edge remains
ineligible when only the edge has color buffers. Native HasMeshColors does not traverse
the aggregate. DefaultToolSystem.InitializeRaycast 776–815 normally selects objects,
labels and icons, with netLayerMask None; direct Net selection is added for debugSelect.
SelectedInfoUISystem.FilterSelection 418–454 does not turn Aggregate into Edge.
Supporting direct edge customization alone therefore does not establish ordinary road
label selection-panel availability. The production integration must handle the selected
aggregate or provide a verified native selection path for the eligible edge.

Native CustomMeshColor stores three complete colors, not per-channel touched flags.
An implementation comparing colors to an initial baseline can preserve untouched part
defaults after single-channel edits, but cannot distinguish an untouched channel from a
player explicitly choosing that same initial RGB. This matters when a composite bridge's
parts have different defaults. The native updateMeshColor trigger carries the edited
channel index; paste/apply palette actions carry a complete color set. Preserving explicit
intent requires additional persisted per-channel state or another verified mechanism.
The fixture reports this limitation rather than claiming baseline equality solves it.

## Existing structural material batch replacement review

The compatibility sequence SetMaterial, SetBatchProperties,
NativeSubBatches.RecreateRenderers, SetDefaults, and
BatchDataSystem.InstancePropertiesUpdated belongs in the pre-BatchManager Rendering
callback. It matches native RefreshProperties 1391–1410. Complete both group and
sub-batch write dependencies before mutation. With the whole sequence before allocation
and the color writer after BatchDataSystem, no extra frame delay is necessary.

UnsafeBatches.SetBatchProperties 314–328 immediately resizes the CPU defaults array and
marks the group dirty. AllocatePropertyBuffers 396 onward reads this array when building
group defaults. SetDefaults therefore belongs after SetBatchProperties and before the
allocator. NativeBatchGroups.AllocatePropertyBuffers 327 releases instance buffers;
BatchManagerSystem.AllocateBuffersJob 176–205 rebuilds property indices and allocates
instance buffers. A post-BatchData shader swap cannot immediately write new properties
using the old layout. Native InstancePropertiesUpdated and affected-group color reupload
provide the same-frame complete refresh.

A separate future-refresh risk was reported to the implementation owner: native
RefreshProperties repopulates defaults from the retained sourceSurface template and
dictionaries plus customProps, even when the batch material was replaced. Palette values
set only on the replacement Material may not survive if the original surface lacks those
fields. Native DefaultValueFromMaterial prioritizes customProps. Preserving required
values in an independent per-batch property block, including its existing properties,
is one source-backed option. This does not authorize changing shared Surface assets.
The shared agent owns the final remedy and actual compatibility fixture. This review
did not repeat an already-passed functional test.

## Global-default flag with instance override

The shared native fixture subsequently disproved the suggested property-block fallback:
the 16-byte default branch can query the original shader's property type before reading
customProps. A missing new property can therefore fail despite a supplied property block.
This supersedes the earlier suggested remedy, not the pre-allocation ordering result.

The actual native consumers permit globalVariable=true together with
overridenInBatch=true. NativeBatchProperties.AddProperty 16–30 stores both flags without
excluding either. UnsafeBatches.AllocatePropertyBuffers first handles
m_OverriddenInBatch (417 onward), creates an ordinary group instance property, and
continues before the m_GlobalValue branch (466). Only a property that did not take the
instance branch receives shared-global index -3. NativeBatchPropertyAccessor.GetMetaData
uses the resulting index: a nonnegative group index produces the high-bit instance
metadata address; -3 produces a shared-global address. It does not independently force
all globally flagged properties into shared storage.

Meanwhile ManagedBatches.SetDefaults uses the registered default whenever IsGlobal is
true, bypassing the source template lookup. GenerateBatchProperties does not automatically
append globally flagged 16-byte properties to unrelated shaders; its extra registration
loop includes builtin properties or types larger than 16 bytes. These premises support
testing a non-builtin, global-default, instance-overridden float4 registration for the
three color properties. The independent read-only review establishes the branch semantics;
the shared agent owns the executed fixture for this exact registration combination.
The three supporting native extracts are retained in the artifact directory as
NativeBatchProperties.cs, NativeBatchPropertyAccessor.cs and UnsafeBatchProperty.cs.

## Native update order and dependencies

`Game.Common.SystemOrder` registers MeshColorSystem in PreCulling (line 649),
BatchInstanceSystem in Rendering (651), BatchManagerSystem in Rendering (658),
BatchDataSystem in Rendering (685), and BatchUploadSystem in Cleanup (53).
Source: `artifacts/activate-not-ready/native/Game.Common.SystemOrder.decompiled.cs`.
`Game.UpdateSystem.UpdateAfter<T, Other>(phase)` is a real public API (173–180 in
`artifacts/activate-not-ready/native/Game.UpdateSystem.decompiled.cs`). Thus registering a
mod uploader after BatchDataSystem in Rendering places it after native allocation/data
preparation and before Cleanup upload.

BatchManagerSystem exposes GetNativeBatchGroups(true, out groupDependencies) and
GetNativeBatchInstances(false, out instanceDependencies), plus AddNativeBatchGroupsReader
and AddNativeBatchInstancesWriter. A custom writer must combine these dependencies with
its own ECS/input dependencies, then publish the resulting job to both native trackers.
Synchronous writes must first complete both dependencies. EntityManager completion alone
does not synchronize the separate native container trackers.
See `work/network-recolor-20261121/shared/Game.Rendering.BatchManagerSystem.cs`, 1153–1210,
and the native pattern in BatchDataSystem 2545–2555 in the same directory.
BatchUploadSystem completes the instance writer dependencies before StartUpload
(`artifacts/material-remap/shared/native-attachment/Game.Rendering.BatchUploadSystem.cs`,
33–47).

## Event-driven updates and allocation boundaries

PreCullingSystem.GetUpdatedData(true, out dependencies) exposes its native dirty entity
list; AddCullingDataReader publishes reader dependencies. See
`work/lupu-lod-integration-20261117/PreCullingSystem.cs`, 2509–2523.
Its entries include NearCameraUpdated, Updated, BatchesUpdated, FadeContainer and
ColorsUpdated (2017–2019). BatchInstanceSystem itself consumes this list at line 1563 of
`artifacts/material-remap/shared/native-attachment/Game.Rendering.BatchInstanceSystem.cs`.
Consequently this list is a better ordinary upload input than an ECS BatchesUpdated-only
query: it includes camera-driven creation/replacement of instances. After native
BatchDataSystem, a mod can inspect only these entries and restrict writes to its own
network MeshBatch instances. This is an implementation recommendation derived from the
native producers and consumers, not an executed mod-system result.

BatchManagerSystem.AllocateBuffersJob consumes and clears GetUpdatedProperties and
GetUpdatedInstances (176–205 in `work/manage110/BatchManagerSystem.cs`). A writer running
after this allocator must not expect those enumerations to retain their prior entries.
If allocation dirty-group tracking is used, capture it before allocation and write after
allocation. Property layout refresh can originate inside the manager itself.
RefreshProperties 1383–1409 recreates property layouts/renderers and calls
BatchDataSystem.InstancePropertiesUpdated when existing instances are affected. That
method sets the native full-update flag; GetDataQuery consumes it at 2575–2580.
The mod needs equivalent rare refresh invalidation, rather than assuming ordinary
BatchesUpdated covers every global property-layout rebuild. No per-frame scan of all
network entities is justified by this evidence. Buffer growth retention and actual
first-load behavior remain for the isolated/native integration test to verify.

## Public property registration and fixed native cache

BatchManagerSystem.GetManagedBatches is public (1171). Its native registration pattern
is InitializeInstanceProperties 1017–1035: RegisterMaterialPropertyType with
overridenInBatch true and MeshType-specific OptionalProperties. Independently registered
network attributes can be located with GroupPropertyAccessor.PropertyCount,
GetPropertyName and GetDataIndex, then written using NativeBatchInstances.SetPropertyValue
and MeshBatch group/instance indices. Native color writes use that API in
BatchDataSystem 879–902. Actual shader instancing declarations and native registration
success require separate execution evidence.

Do not append custom entries to the native NetProperty cache: GroupData contains exactly
16 fixed property-index slots and NetProperty already uses all 16. SetPropertyIndices
loops the property list without expanding that storage. Sources:
`work/network-recolor-20261121/shared/Game.Rendering.GroupData.cs` and
`artifacts/material-remap/shared/native-attachment/Game.Rendering.NetProperty.cs`.
Independent attribute-index lookup avoids modifying this native cache.

## Direct customization versus parent inheritance

`work/go-color-integration-20261118/ColorProperties.cs` implements
CanBeModifiedByExternal and Initialize. A false channel binding creates an external
channel index of -1. It does not prohibit direct UI customization.
MeshColorSystem.Execute 390–405 resolves enabled CustomMeshColor before its default
variation/external-source logic. ApplyCustomMeshColors 501–518 copies all three channels
of custom entry zero directly. Thus a source whose external bindings are all false can
still support the native direct customization UI.

Parent inheritance is a different branch: MeshColorSystem 768–811 requires external
channels, a parent source and nonnegative channel indices. FindExternalSource 960–980
walks Owner ancestry to an ancestor with MeshColor. It does not automatically select a
color from ConnectedEdge. Keep source external-binding settings unchanged merely to
enable direct UI editing. The current user requirement changes RGB only; source alpha
must remain intact in the mod's UI/upload treatment.

## Reset and shared-material limitations

VisualCustomizeSection enables CustomMeshColor and adds BatchesUpdated on editing
(101–107); resetting disables and clears the buffer and adds BatchesUpdated (255–265).
MeshColorSystem's default path clears MeshColor when the prefab has no SubMesh entries
(406–443). Network-root default restoration therefore needs an explicit owned-network
path after the native color system; NetCustomColorData is not such a fallback.
The native network BatchDataSystem branch has no three-color upload. Static shared
Surface palette edits cannot implement per-instance recolor. Registration, shader
instance access, first allocation, allocator rebuild, save/load and reset must be
verified together before claiming completion.

