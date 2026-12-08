# Preview last-reference VT reservation loss

## Outcome and applicability

The user confirmed that the cold-map material failure was fixed after installation of the
candidate identified below. This is acceptance of the reported reproduction, not certification
of every bridge, GPU, LOD or content combination. The repair changes temporary preview resource
ownership, not shader parameters, geometry, source textures or saved-asset formats.

The current requirements are the [surface lease lifecycle](../../specs/preview-spec.md#surface-lease-lifecycle)
and [preview resource ownership](../../contracts/preview-contract.md#preview-6-materials-and-temporary-resource-ownership).
The [resource-only diagnostic guide](../../guides/resource-only-diagnostics.md) describes the
retained explicit observation tool; this incident is not a second specification.

## Reproduction and observed difference

The user established that creation failed when the map had no object using the source material,
but worked when a native material user already existed. The faulty new CableStayed owner was
`b0a56d9b1-843b-4019-940e-3fb3d972ed04`; the earlier healthy owner was
`bbebad278-729e-4017-8471-c9ab6eeb67ce`. They must not be treated as the same capture subject.

Both referenced RoadBridgesPillars Surface CID `86a917bab89f63958ad1b923878754fe`.
The healthy resource capture had two active VT records, including stack 0 / global 0 / index
163840. The faulty capture had zero active and zero pre-reserved records. The native template
still resolved to `Default` / `BH/SG_DefaultShader`. That template is distinct from the native
`FallbackMaterial` / `BH/SG_FallbackShader`; its name did not prove fallback substitution.

Healthy request `a0cd1995-9216-4606-a805-b4e97d5c33c7` produced two identical resource-state
reports apart from their timing headers. Faulty request `be46119b-8db8-43a7-b432-69fcc66be264`
targeted the newly created owner. Both were bounded resources-only observations, with no
resource Load/Unload or material-property/pixel inspection by that observer. The user explicitly
restricted the final diagnosis to loading, registration and reference lifetime.

## Native evidence and cause

The inspected current `Colossal.IO.AssetDatabase.dll` SHA256 was
`7E8C43752200E411D6BCD2879CB653113869D3A3197C3840E7F1BD8E126C7FB8`.
Current decompiled evidence established:

- `SurfaceAsset.Unload` releases a data reference on every material release.
- `SurfaceAsset.UnloadProperties` clears `m_VTAtlassingInfos` on the last data reference;
  it does not free the streaming reservation or clear `m_PreReservedAtlassingInfos`.
- `SurfaceAsset.LoadProperties` rereads the descriptor without recreating the VT reservation.
- Public `SurfaceAsset.PreRegisterToVT` stores the supplied existing reservation array.
  Native `AtlasMaterialsDatabase.SetPreReservedIndex` uses that API for cache reservations.
- Native `TextureStreamingSystem.Initialize` and `RefreshVT` call
  `ClearVTAtlassingInfos`, which clears both slots before native re-registration.
- Native `ManagedBatchSystem` consumes the active atlas records or the pre-reserved records.

The temporary preview was the last data owner on a cold map. Its balanced native release erased
the active lookup, leaving streaming resources unreachable through that descriptor. A map batch
kept another reference alive on a warm map and masked the defect. This explains the user's
reproduction without changing colors or assuming that the normal `Default` template was a fallback.

## Implementation and verification

[BridgePreviewSurfaceLease](../../../src/BridgeBuilder/Runtime/Preview/BridgePreviewSurfaceLease.cs)
preserves the existing reservation using the public native API before release.
[BridgePreviewRenderResources](../../../src/BridgeBuilder/Runtime/Preview/BridgePreviewRenderResources.cs)
uses it at normal disposal and both acquisition-failure cleanup branches. It allocates no second
reservation, retains no permanent lease or private atlas cache, and performs no forced load/reset.
Native reset invalidates both native lookup slots. Cancellation and selection replacement use
the same disposal owner. Existing saved references require no migration.

The [source-linked regression](../../../tools/PreviewSurfaceLeaseCheck/Program.cs) passed 16
assertions: pre-fix cold loss, corrected cold/warm behavior, repeated preview, failed cleanup,
non-VT release, reset and replacement reservation. Its native lifecycle fixture is not an in-game
GPU test. Separate checks inspected current native methods and all preview release callsites.
Real Release compilation exited 0, the full log contained no compiler errors, and direct PE
inspection confirmed the new helper and its method. All runtime-localization checks passed.

Installed candidate:

- MVID: `0034c1fe-c9eb-4742-a187-9cd09dd2a112`.
- DLL SHA256: `113428BC6DF80D7D61A531183BD8591AABF6F042DF93CF38397AD361ED2D4B18`.
- PDB SHA256: `B6E7F1C6230C396F4D030CCE8AF7819E1B3834FD0EEA77C998D664B9FFC5D84B`.

Installation verified the same hashes and PE identity after backing up installed originals, with
the game absent. The user subsequently reported success for the cold-map reproduction. No
player bridge files or city saves were rewritten by the repair or development tests.

## Superseded hypotheses and diagnostic deployment error

Initial normal-session captures were healthy baselines and did not disprove a failure in another
session. Color-channel or appearance-property hypotheses did not establish this defect. The
later cold/warm resource difference superseded those unproven explanations.

The first resources-only diagnostic deployment was invalid. Compilation had failed because
unqualified `Time` resolved to inherited ECS time. An outer command continued to display log
tail warnings, and the agent incorrectly reported success and installed an older output DLL.
Its MVID `7e133dfc-f8fc-4eae-abb9-13204b2509e2` lacked the new JSON field and capture method.
It ignored `resourcesOnly` and generated ordinary GPU files for request
`6de336e3-d36b-4e9b-a499-90a7cad84539`. Those files were archived without property or pixel
analysis and are not resource-only evidence. There was no evidence of a launcher overwrite.

The diagnostic was corrected with qualified Unity time, a real compiler exit check, complete-log
error review and PE field/method/MVID verification. Build script failure propagation itself was
already correct. The corrected diagnostic MVID was `1dfb9daa-6240-4f51-9c8c-207bdc25b81d`;
its actual startup identity and resource-only output format were verified before the cold-map
investigation. The later repair candidate above includes that diagnostic.

## Retained evidence and cleanup scope

Local raw evidence remains under `work/cablestayed-colors-20261208`: healthy-resource-baseline,
cold-start/failed-resource-capture, current native decompilations, build/identity/localization
records and installation manifests. Earlier work reports retain explicitly superseded statements
to preserve the chronological investigation; this record distinguishes the accepted result.

The focused cleanup found no dead production method in the lease or resources-only paths.
Both release interfaces, the VT requester and its registered-texture list have active consumers;
the resources-only mode remains a useful bounded opt-in diagnostic. Existing native/serialized
entry points were not removed merely because text search could not prove all callers. Temporary
test build outputs were moved outside the active workspace; source tests and unique evidence
were retained. This was not an exhaustive dead-code proof for the whole repository.
