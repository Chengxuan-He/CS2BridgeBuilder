# Preview framing and node repair evidence

## Scope and diagnosis

The 2026-11-23 user report concerns incorrect preview geometry, extra internal nodes and off-centre framing. A separate logged failure at 11:43:16 is `ArgumentException: Scene with name ... already exists`; this is not evidence that the reported Olympic model fault was a process crash.

`BridgePreviewStage` reused the saved owner name while prior scene unload was asynchronous. Each stage now receives a unique scene name, retaining normal asynchronous disposal. The original log remains in the local game Logs directory.

Framing previously projected conservative native network culling bounds and ordinary mesh axis-aligned bounds. Their empty volume can move the projected centre away from the actual visible assembly. Network framing now evaluates indexed vertices through the existing native composition deformation; ordinary objects project their indexed vertices. Skinned objects retain their indexed native-bone GPU reduction. Culling bounds, geometry, materials and saved assets are unchanged. Main-thread snapshots precede detached numerical reduction.

## Native node evidence

`artifacts/arch-assembly-20261122/native/Game.Objects.SubObjectSystem.cs`, lines 1649 onward, excludes RequireDeadEnd objects on connected nodes. The preview staged metadata with that exclusion but rendered root objects without it. Both now use the same exclusion for the continuing presentation course.

The same native extract, lines 1694 onward, requires equal adjacent fixed indices for NodeBetweenFixedSegment, and differing indices for before/after placement. Preview placement now uses adjacent continuous spans rather than a nonzero coordinate or every repeated span boundary.

A meshless active NetObject with no children, placeholder, movable component or pillar is metadata-only regardless of its composition-state spelling. Its native reservation is still staged. This allows Parisian FixedNodeSize carriers without asking for nonexistent render bounds. The inspected GetFixedNodeOffset in `artifacts/burrard-node-shape-20261121/native/NcGeometrySystem.cs`, line 700, reads RoadNode PlaceableObjectData offsets and does not require meshes.

## Verification and delivery

- Release build passed; log: `artifacts/preview-shared-20261123-build-final.log`.
- HardcodedDataPack check passed for 2206 resources. Its --refresh option restores historical source inputs, not an inventory-only update; that attempted command failed before writes because an old BridgeCables source backup was absent. The resource verification and release build subsequently passed.
- Runtime localization passed for all twelve supported languages.
- PreviewPieceObjectCheck passed 71 production placement checks on synthetic courses.
- CheckPreviewPillarSelection passed 28 recorded native candidate cases.
- Focused git diff whitespace checks passed.
- Installed DLL and PDB match build SHA-256; deployment and original identities are recorded in `artifacts/preview-shared-20261123-deployment.json`. Original installed files are in `backups/preview-repair-20261123-installed`; original changed shared source files are in `backups/preview-repair-20261123-shared`.

The active mod directory was established from Modding.log's loaded UI asset path. Cities2 was absent immediately before replacement. No game launch, source-asset deletion, bridge regeneration or publication was performed. No temporary agent environment was created. Builds reused existing project build directories.

Game near/far preview geometry, centred pixels, repeated selection and cancellation, placed bridge appearance and cold-load acceptance remain human checks. The framing implementation and offline checks are not a claim of completed visual acceptance. Olympic and Parisian geometry evidence belongs to their separate bridge records.

## Olympic follow-up: captured native course distortion

The next human screenshot still showed the Olympic fault. The preceding framing and placement changes did not resolve it. A one-shot existing preview capture, requested by a human selection change at 14:35 on 2026-11-23, recorded request `tmpd965c15a-4027-426d-aa5e-47407d149763` in capture `db568a5619274bafbabcbb88a64ab849`. Retained bindings, three network meshes and coverage are under `artifacts/olympic-preview-course-20261123/`; the original game capture retains the HDR image and all object/lane meshes.

The actual draw list contains one edge mesh (8000 vertices) and two endpoint node meshes (1606 vertices each). Indexed node matrix selectors use pairs 0/2 and 1/3; neither uses the extended 6/7 matrices. Their longitudinal domains are 0–0.625 m and 30.125–30.75 m. The saved owner's four support roles occur at each endpoint; no fifth structural role or extra internal topology node explains this capture. The edge's two halves instead meet at 22.750002 m rather than the 15.375 m midpoint, distorting the arch into a 3:1 longitudinal division.

The installed native `Game.Net.GeometrySystem.CalculateEdgeGeometryJob.CalculateFixedOffsets` intersects each lateral Bezier with a zero-thickness cross-section using `Colossal.Mathematics.MathUtils.Intersect`. On the captured axis-aligned 30.75 m course and 0.625 m reservation, that intersection returns false: rounded interpolation fails its strict bounds containment. The native default parameter 1 then reaches `ConformLengths`; its midpoint becomes 22.750002 m. Native endpoint snapping subsequently restores the first endpoint to 0.625 m without restoring the remaining controls. This is a sampling fault, not permission to remove endpoint node surfaces or supports.

`BridgePreviewFixedOffsets` now supplies the same native fixed cut by analytic projection only during the private straight preview course's synchronous geometry calculation. The native reservation metadata, endpoint targets, `ConformLengths`, node geometry, lanes and object placement remain in that same course. The scope is thread-local and disposed after calculation. Ordinary city geometry and formal movable sampling do not enter this scope. `BridgePreviewStraightCut` contains the shared production arithmetic used by the offline regression; no bounds checks or internal-result acceptance gates were added. This repair does not alter the camera or persisted assets.

`tools/PreviewCourseCheck` invokes the real installed Game.dll intersection and `ConformLengths` methods and the production projection arithmetic. Its report, `artifacts/olympic-preview-course-20261123.json`, passes 290 assertions over 72 cases: three lengths, two road widths with asymmetric lateral offsets, three slopes and both directions. It reproduces the original failed intersection and 22.750002 m midpoint, then checks the corrected equal domains, endpoint reservations and shared midpoint (15.375 m for the Olympic case). These are native managed numerical checks, not a new rendered game capture or visual acceptance. Release build and embedded-resource checks passed in `artifacts/olympic-preview-course-20261123-build.log`; all twelve runtime languages passed without changed text. The earlier unpropagated edge FixedNodeSize observation was not used as an unproven fix for this fault.

After the human exited Cities2, process absence was verified and the DLL/PDB were installed into the active cached mod directory. Original files are retained in `backups/olympic-preview-course-20261123-installed`; build and installed hashes match, recorded in `artifacts/olympic-preview-course-20261123-deployment.json`. The DLL SHA-256 is `F5C422A77B80E83EEB8A495DC3DB517511232E96070DD65ADD93ADA42BCC63A7`. A human restart and new preview capture remain required for rendered acceptance. The new regression tool's source and result are retained. Automatic approval review blocked removal of its task-created `bin` and `obj` intermediates; they remain in place, with no alternate deletion attempted.
