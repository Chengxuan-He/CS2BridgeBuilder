# Olympic authored network range, 2026-12-02

## Delivered change

At the user's direction, the entire `BridgeStructuralWaterPatch` and both Mod lifecycle
calls were removed. The intermediate MapExt adaptation was never installed. The source
and its test tool were retained in `E:/unused/mapext-water-20261202-withdrawn` with verified
hashes; [withdrawal evidence](../../../artifacts/mapext-water-20261202/shared/withdrawal.json)
identifies the exact moved files. The previous adapter's real MapExt exception remains
documented in [the withdrawn implementation record](olympic-submerged-20261202.md).

The Olympic arch now declares native `NetPiecePrefab.m_HeightRange = [0, 1]` at its existing
road-bearing placement offset. No runtime water-validation adapter remains. Default
`Bridge.m_ElevationOnWater` is not changed. The original road still supplies its native
height range and water-placement checks. Its lower height plus the arch's zero local minimum
does not extend the composition below the original road minimum.

The [generation specification](../../specs/generation-spec.md#generation-structural-parts-must-not-block-placement-in-water)
records this explicit style-scoped authored-envelope exception and its consequences.
Actual structural meshes, all LOD geometry, render/submesh bounds and support objects remain
unchanged. Native network collision/clearance, node/edge spatial bounds and culling, and
composition LOD thresholds can change because they consume this authored range. This is
not a water-only modification and does not guarantee unchanged full-depth network collision.

## Verification and limits

[Olympic verification](../../../artifacts/olympic-native-range-20261202/olympic/verification.json)
passed after standard numerical packing: 155 resources remain byte-identical, six water-level
float32 cases distinguish submerged structure from submerged road, and the cumulative relative
deck adjustment remains one metre. These are offline checks, not native gameplay acceptance.
The native reference distinguishes authored envelope from render bounds: the base-game two-lane
truss arch declares `[-15, 0]` while its actual render Y bounds extend to approximately `-28.443`.
This observation supports the distinction; it does not prescribe Olympic's numerical range.

Release build, numerical pack check, 2,218 embedded-resource decoding and 12-language checks passed.
[Candidate inspection](../../../artifacts/olympic-native-range-20261202/shared/candidate.json)
confirms that the withdrawn patch type and Mod calls are absent from the final assembly.
No saved bridge files were changed. Existing assets retain their serialized height range;
new generation is required to obtain this range. Native placement, low-road rejection,
collision/clearance, near/far culling and cold-load acceptance remain pending manual testing.

## Installation

The game process count was zero immediately before installation. Installed originals were backed
up to `backups/olympic-native-range-20261202-installed`; only original DLL/PDB files are in that
backup. [Deployment evidence](../../../artifacts/olympic-native-range-20261202/shared/deployment.json)
records candidate/installed hash equality and no asset writes.

- DLL: `7A53CF211A16017825D42FCD63D257D25CD15F78A765B2E3AD634B49485307ED`
- PDB: `D6B495F739DEAF12CD3660F57EC52CE75AF283BAA64F0F9E5A23330E22BF6FA3`

The agent did not start or stop the game. No shared work environment was created for this increment.
