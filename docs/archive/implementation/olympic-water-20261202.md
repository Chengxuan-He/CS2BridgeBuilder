# Olympic native water-placement clearance

## Diagnosis and change

The actual generated owner `ba94f2175-1320-4967-84a0-02ab48a0686b` uses a
22.5 m selected road, bearing offset -2 m, arch minimum -11.000045776367188 m,
and default Bridge water elevation 10 m. Its effective arch bottom is therefore
-13.000045776367188 m relative to the road course. Native automatic placement
at 10 m above water leaves that bottom below water.

Native `Game.Net.ValidationHelpers.CheckSurface` compares water height with
the course sample plus composition minimum height. `NetCompositionHelpers`
includes overhead structures in this minimum. Underwater-enabled pier objects
do not exempt the separate network check. The inspected Game.dll SHA-256 is
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`.
The native 2-lane Truss Arch Bridge provides a relevant comparison: its piece
range is [-15, 0] and water elevation is 20 m, rather than the default 10 m.

Olympic now adds its recorded downward arch extension to the cloned bridge's
existing water elevation. This project-derived adjustment preserves the prior
clearance below the selected road instead of placing the arch exactly at water
level. For this owner the new elevation is 21.000045776367188 m and the prior
8 m road-bottom clearance is retained beneath the arch. Native placement and
InWater validation remain active. Geometry, relative road/structure datums,
source materials, all LODs and other bridge styles are unchanged.

Construction is invoked once on each independent cloned road, for both preview
and formal creation, so the addition does not accumulate between requests.
Existing saved bridges are not rewritten; new generation is required to obtain
the updated placement field.

## Verification

Evidence is in `artifacts/olympic-water-20261202`, with native and integration
records under `shared` and the style-specific check under `olympic`.

- Independent float32 reconstruction passes 36 water-level/road-bottom cases.
  Manually supplied low courses still fail the native predicate; sufficiently
  high courses pass. A rejected equality-only candidate demonstrates floating
  point failure at water levels 0.2 and 1024, avoiding an unsupported claim that
  touching the water boundary is robust.
- All 408 numerical resources across the four previously adjusted styles match
  the installed 98A7 baseline. The cumulative 1 m relative deck adjustment and
  Parisian node reconstruction remain intact.
- Release build, 2218 typed numerical resources and production initializers,
  12-language checks, native material payloads and portable paths pass. All 2218
  final embedded numerical payloads match source binaries byte for byte.

These are native-code/data and offline numerical checks, not native-game
placement acceptance. Water variation, slopes and snapping to existing low
endpoints remain subject to normal native validation. No global water-check
bypass or invented water epsilon was introduced.

## Deployment

Installed at 2026-12-02 14:44 after confirming zero Cities2 processes. Original
DLL/PDB files were backed up and hash-verified in
`backups/olympic-water-20261202-installed`. The installed files in `160320_24`
match the Release candidate:

- DLL: `58A9A5F17BB20910E9F095BD53F90EF163238DB3B6F12BE254FC6EB3203EF8CA`
- PDB: `182B5FBD4EAA31A3857C640C11CCAEA424F3954699FE7FA5654972BBDF6B085D`

Exact paths and original hashes are in `shared/deployment.json`. No game was
started or stopped and no saved owner was modified. Shared integration created
no temporary work environment requiring removal; retained evidence and backups
remain in the repository.
