# Burrard approach bearing-plane incident

## Report and observed cause

The 2026-11-21 player capture showed top crossframes passing through the driving surface in both preview and a placed Burrard Street Approach Bridge. The actual saved owner was `b2670826f-28e2-4b26-a27c-82bbc8ae23e6`, using Road Builder prefab `r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251`: elevated width 22.5 m, no sidewalks.

The installed DIY Truss Bridge Kit version 2 source, `TrussBridgeLower`, has top transverse-member faces at $Y=7.0$ and 7.5 m. The upper face is 7.5 m, not a member centre. All three generated LODs retained those members at $Y=-0.5\ldots 0$ after the recorded -7.5 m translation. Actual saved geometry confirms 3756/2478/1314 triangles and upper $Y=0$ at every LOD. This excludes missing member thickness, an unexpected geometry-writer lift and a far-only discrepancy. [Source/owner measurements](bearing-source-owner.json) retain those observations.

The selected native Highway Drive Piece 4 running plane decodes to $Y=-0.20000076293945312$ m. Its shoulder ranges from -0.20000457763671875 to -0.19999313354492188 m. The saved section offsets are zero. Consequently the steel top genuinely protrudes about 0.2 m through the road. The original recipe incorrectly equated a structural bearing plane with the native network reference plane; its previous width/face tests did not compare the selected roadway's vertical frame.

The same selected composition contains Elevated Bottom Piece 4 with a horizontal underside at $Y=-2$ m; its edge piece occupies $Y=-2\ldots -1$ m. [Clearance evidence](clearance-verification.json) records exact native resource GUIDs, archive entries, hashes and measured bounds. These are measurements of this selected road, not universal road-height constants.

## Construction change

The captured elevated source context now exposes its native composed lower height before any bridge structure is added. The shared width resolver obtains this value from `NetCompositionData.m_HeightRange.min` after the existing native `NetCompositionHelpers.CalculateCompositionData` call. It selects the same road-only elevated composition used for width, with authored section/piece offsets; it does not inspect meshes or infer parts.

The approach generator reads that context once before asynchronous construction. The overhead structural `NetSectionInfo.m_Offset.y` and the pier `NetSubObjectInfo.m_Position.y` both receive that lower height. For the reported road each is -2 m. Native composition adds the section offset to the piece-local height range, so the steel now occupies $Y=-9.5\ldots -2$ m and its top meets the road underside. The whole pier moves by the same amount; its source bearing remains aligned to the lower steel. No brace is deleted, rescaled vertically or displaced independently.

The source-derived numerical origins, width coefficients, frames, indices and all LOD resources remain unchanged. The producer report now names the 7.5 m measurement `sourceBearingPlane` instead of `roadDatum`. Materials, original palette, source assets, selected-road geometry, native LOD biases, source identities and UI/localization are unchanged. The placement is a selected-road construction-frame relation, not a style-specific runtime correction table or an epsilon clearance.

## Verification and limits

`tools/GeometryMetaprogram/DIYTrussApproachClearance.py` compares original source corners, recorded coordinates, the actual faulty saved geometry and decoded native road measurements. All 18 cases passed: three LODs at widths 0, 8, 18, 22.5, 32 and 64 m. Every source face remains, source Y/Z and existing width mappings are preserved, steel top meets the -2 m support plane, and minimum running-surface clearance is 1.7999954223632812 m. All three old LODs reproduce the reported overlap as a negative control. The original far-pier simplification overlap is preserved rather than hidden by a new deformation.

The existing approach check separately passed 30 width/face/contact cases and 144 main-bridge endpoint frame cases. The change introduces no numerical payload changes and no user-visible strings. Shared integration owns compilation and the native composition-field harness.

Reproduction inputs are the repository, source Geometry arrays decoded through the existing native `UvDensityAudit.NativeGeometry` reader, the saved owner's `Geometry` directory, the recorded native-road measurement JSON and the actual game data directory. The clearance script takes those five paths followed by its output JSON path. Native road measurement records are embedded in the retained clearance evidence; source archive and Geometry identities remain in [source measurements](source-measurements.json).

These checks reconstruct the new native placement fields offline; they are not a new human-created saved owner or a native rendered result. Preview, placed near/far appearance, sloping-bearing contact and cold loading require separate game acceptance. Existing owners retain their old geometry/placement until explicitly regenerated; no saved owner is silently rewritten or removed. No agent started or closed the game.
