# Olympic road-to-structure height implementation

## Scope and source

This record covers the user-requested cumulative 1.0 m reduction of the road height relative to DIYArtDecoOlympic structure: the initial 0.5 m adjustment and the additional 0.5 m requested on 2026-12-02. Source identity, measured mesh-local deck datum and structural roles are recorded in [the Artdeco source audit](../../bridge-evidence/diy-artdeco-kit.md). The original measured datum remains 12.85986328125 m; it is not reinterpreted as the requested construction position.

## Implementation

The offline construction datum is 11.85986328125 m, reduced from the previous revision's 12.35986328125 m. Every Origins array for five structural roles at LOD0, LOD1 and LOD2 is translated upward by another 0.5 m, cumulatively 1.0 m. The six-value Parameters resource records that construction datum, and the existing generator numerical resource records the local arch height maximum of 1.0 m. Its lower limit remains COLLAR minus construction datum, now -11.000045776367188 m, shifting by the same amount.

The native selected road retains its original height, lane composition and endpoint connections. The generator still uses the selected road LowerHeight directly for both the overhead arch section and node supports. There is no runtime correction table, extra bearing offset or all-bridge translation. The cumulative relative road-to-structure change is -1.0 m. Existing persisted owners, source meshes, triangle indices, UVs, materials and width transformations remain unchanged.

The offline Olympic metaprogram preserves both the measured and construction datums and reproduces the origin, datum and local height-range changes. Preview and formal creation use the same generator and all-LOD recipe; existing saved-owner preview continues to borrow its saved geometry.

## Verification and limits

The [current verification artifact](../../../../artifacts/deck-height-followup-20261202/olympic/verification.json) compares all 15 actual before/after origin arrays and records per-part bounds. It verifies an additional binary32 0.5 m at every Y coordinate and cumulative 1.0 m against the original first-round baseline within 0.000001 m. All bytes outside the intended Y values, construction datum, height maximum and their checksums are identical. All 155 Olympic resources passed checksum and typed-array length checks; 138 resources are entirely unchanged. The [reproducible offline patch/check](../../../../artifacts/deck-height-followup-20261202/olympic/apply_verify.py) uses preserved originals and can rerun without accumulating another offset. The [initial adjustment evidence](../../../../artifacts/deck-height-20261201/olympic/verification.json) remains historical evidence for the previous revision.

These are offline data and source-path checks. Integrated build/deployment belongs to the shared delivery record. Native preview, a newly created placed bridge at near/far distances, both road connections and saved reload require human game acceptance. No game process was started or stopped, and no existing saved bridge was changed. No localization, material, persistence-schema or platform-specific behavior changes are introduced.
