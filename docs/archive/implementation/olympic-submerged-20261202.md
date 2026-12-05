# Olympic structural water placement, 2026-12-02

## Withdrawal after native failure

This implementation was withdrawn at the user's request. At 15:54:50 on 2026-12-02,
native `ValidationSystem` failed because the adapter applied the original game's `m_Chunks`
FieldInfo to a `MapExtPDX.ModeA.ValidationJob` instance. The previous offline checks did not
exercise the installed replacement job. The [preserved native log](../../../artifacts/mapext-water-20261202/shared/SceneFlow-observed.log)
records the actual exception. This is a Bridge Builder adapter compatibility defect.

An actual-type adaptation was built and checked against the installed MapExt A/B/C/D types,
but was not installed: the user instead directed removal of the entire adapter. Its source
and the new test tool were moved to `E:/unused/mapext-water-20261202-withdrawn`, with
[hash-verified move records](../../../artifacts/mapext-water-20261202/shared/withdrawal.json).
Both Mod lifecycle calls were removed. The remainder below records the withdrawn build,
not the current intended implementation or a successful native placement result.

## Scope and correction

The user requires the original default placement height. The authoritative
[generation rule](../../specs/generation-spec.md#generation-preserve-default-bridge-placement-height)
was added before implementation. This increment supersedes the elevation workaround in
[the earlier water record](olympic-water-20261202.md). The Olympic generator no longer adds
the arch depth to `Bridge.m_ElevationOnWater`.

The arch remains a deforming network piece with its complete real height range, meshes,
LOD chain and collision geometry. `BridgeStructuralWaterPatch` identifies the generated
Olympic root through its persisted UI metadata and the exact owned `OlympicArch` section.
For each affected edge/start/end composition, it computes a separate water minimum from
the actual remaining native pieces, preserving native elevated underground exclusion.
Only the value argument passed into native `CheckSurface` receives this minimum.
No ECS composition, collision bounds, render bounds or saved asset is rewritten.

## Native execution

Inspected Game.dll SHA-256:
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
Native `ValidationJob` is Burst compiled; a managed Harmony patch alone cannot affect it.
Following the existing rail-seam scheduling pattern, chunks containing affected Olympic
edges execute the original job through its managed interface. Unaffected chunks retain
Burst. Unrelated entities in an affected chunk receive no water scope. Input dependencies
are completed before partitioning, and both partitions finish before native result handling.
This introduces synchronous work for affected chunks; gameplay performance is not measured.

All six native water sampling calls remain, including road flooding, terrain, lot, tunnel,
shoreline and floating rules. Native collision and error-publication code remains intact.
Thread-local scope is restored in finalizers and scheduling cleanup. A first-use log records
actual adapter execution; installation or offline checks alone are not a game repair hit.

## Verification and installation

[Production reflection check](../../../artifacts/olympic-submerged-20261202/shared/check.json)
uses the actual candidate method and native Game.dll IL. It confirms six water calls,
copy isolation, native collision minimum preservation, dry-road/submerged-arch and flooded-road
controls, unrelated-entity isolation and nested scope restoration. It does not execute Unity
job scheduling or native placement. Full Release build, 12-language checks and 2,218 embedded
typed-resource checks passed. No geometry resources were changed by this repair.

[Deployment record](../../../artifacts/olympic-submerged-20261202/shared/deployment.json)
records process count zero, original DLL/PDB backup and installed hash equality.
Installed DLL: `D451C4F9E0D4AE666302E106219F58427D1D96B41C68FF7C604935654FFF543A`.
Backup: `backups/olympic-submerged-20261202-installed`.

Existing saved assets are unchanged. Existing Olympic roots with the persisted identity and
owned arch participate in the water adapter, but an asset created with the previous increased
default elevation retains that serialized elevation; generate a new bridge for the restored
default. Native placement, road-flood rejection, shipping collision and cold loading require
manual game acceptance. The agent did not start or stop the game.
