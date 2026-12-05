# Preview lane worker allocation failure

## Report and diagnosis

The reported selection was `Double Subway Track - Station Middle / DIYTruss /
opposite`, on installed DLL SHA-256
`36E2396A02C787AD2DD8E1C6147146453695918BA755009E3B3C75EFD0A20E05`.
The retained game log at `artifacts/preview-lane-worker-20261123/before.log`
records `ArgumentNullException: destination` in UnsafeUtility.MemCpy, reached
from NativeArray<byte> construction in RecordedVertexChannels.Interpolate and
the preview lane-cut Task.Run worker.

The initial empty-output hypothesis was rejected: that constructor copies dense
**source** frame data, not the clipped output. The new preview caller exposed
the previously main-thread interpolation helper to a managed worker. Its
Allocator.Temp allocation requires Unity's thread-local temporary allocator.
An isolated Unity 2022.3.62f2 experiment with the same four-byte input passes on
the main thread and throws on Task.Run, explicitly requiring Persistent or
TempJob for a managed thread outside a job. This is retained in `allocator.txt`;
the Editor diagnoses allocation earlier than the game's MemCpy failure.

## Change and ownership

RecordedVertexChannels now reuses MovablePackedFrame's existing pinned managed
buffer decoder and stateless NativeMath operations. It makes no Unity native
allocation and reads no Mesh, Prefab or ECS state on the worker. Exact source
attributes still copy their original bytes; interpolated frames use the same
native decode and octahedral encode semantics. Both callers were reviewed:
preview lane clipping and TowerFactory.MeshIO. No persisted format changes.

An empty clipping result is also handled as a normal geometry result: the
private clone becomes an empty mesh with the original material-slot count;
empty submeshes consume their slots but emit no draws. The clone remains under
the existing preview disposal owner. The original mesh and shared materials are
not destroyed or modified. This is not exception suppression and does not skip
clipping of surviving triangles.

## Evidence and remaining acceptance

The real retained DIYTruss/BXP Quad Train Track capture is replayed through
production clipping, native lane deformation and all captured vertex formats.
Both main-thread and Task.Run calls use the actual game PipelinePlugin library.
Unchanged bytes, mixed frame interpolation and empty output pass for every
captured channel. The checks include packed normals/tangents and half UVs,
not merely enum enumeration. The Approach capture also covers reverse-directed
lane curves. Results are `frame-check.json` and `approach-frame-check.json`.
The existing source-channel/provenance regression passes 44 assertions.

The station-subway selection is established by the real failure log, but its
mesh was not captured before preview failed. No claim of station-specific
geometry replay or native game visual acceptance is made. After installation,
the user must repeat that same selection and direction and check that preview
completes, retaining end caps and bounded rails. No game was started or closed
by the agent. The independent allocator/empty-mesh experiment is an Editor test,
not a running-game acceptance result.

Release compilation and embedded resource/material checks pass; all 12 language
catalogs and runtime UI localization checks pass. After checking the game process
was absent, DLL/PDB originals were backed up to
`backups/preview-lane-worker-20261123-installed` and the new build installed.
Both installed hashes match the build; DLL SHA-256 is
`1A11470F72D325FEC5A5EFD1A2D9E85A5F928BB90222C52CC5B30CC5FA83FD28`.
`deployment.json` records the full paths and old/new hashes. The isolated native
empty-mesh check also passes: zero vertices, two material slots, zero draws.

After the independent Editor process exited, deletion of this task's
`artifacts/preview-lane-worker-20261123/unity-env` was rejected by automatic
approval policy. The environment remains; cleanup was not retried through another
method. The experiment source and results are retained outside it.
