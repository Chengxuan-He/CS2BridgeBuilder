# Double and Hollow lateral-alignment integration

## Implemented scope

The 2026-12-01 integration changes the two recorded lower-span mapping references
from 18 m to 16.7825927734375 m. This adds 0.60870361328125 m outward movement per
side through the existing coefficient mapping. The source opening remains 18 m.
See the [Hollow measurement](../bridge-styles/ArchedTrussHollow/lateral-alignment-20261201.md)
and [Double measurement](../bridge-styles/ArchedTrussDouble/lateral-alignment-20261201.md).

`RecordedSteelSpan` already consumes this reference for displacement and piece
width. No shared runtime code, pier placement, material, UV, persistence or SVG
change was required. The recent single-layer pier vertical offset is preserved.
The composer selects the upper structural deck for these two double-deck styles;
`WidthOf` supplies its measured elevated width. It does not choose the larger of
the upper and lower road widths. Equal effective upper widths therefore use the
same structural mapping, including when the independently carried lower road is
narrower or wider.

## Independent checks

Raw evidence and executable checks are in
`artifacts/truss-layer-alignment-20261201/shared`:

- `seam-check.py` / `seam-check.json`: actual recorded terminal vertex sets at both
  ends, all three LODs and widths 8, 16, 18, 22.5, 32, 48 and 64 m. All 42 Double /
  Hollow endpoint X/Y comparisons pass. Twenty-two baseline source files,
  including the shared pier, single-layer offset and SVGs, remain byte-identical.
- `contact_candidate.py` / `contact-candidate.json`: near/middle projected bearing
  overlap remains positive after the lateral correction. This is summed triangle
  projection, not a polygon union or a native placement result.
- `far-bearing.py` / `far-bearing.json`: actual coarse bottom-band and upward pier
  triangles at five widths. Both endpoints retain positive projected overlap
  after correction. The original coarse pier is not flat: its upper triangles
  span Y -11.068359375 to -10.958984375 against lower bottom approximately -11.
  Original local coarse gaps/interpenetration are retained; zero-gap contact is
  not asserted. Before correction the positive endpoint had no overlap in this
  bounded bottom-band projection.
- `pack-check.log`: all 2218 declared numerical resources pass coverage/integrity.
- `numbers-check.log`: 2218 resources, bit-exact typed decoding and production
  resource names pass; 446 numeric holders remain demand-initialized.
- `embedded-bytes.json`: every one of the 2218 final DLL resource payloads matches
  the corresponding source `.bin` byte-for-byte.
- `localization.log`: all twelve languages and 156 runtime keys pass.
- `build.log`: Release succeeds, with existing compiler warnings. Prepared native
  materials retain payload bytes and relative paths.

## Deployment

`deployment.json` records process count zero, original-file backup, installed
hashes and eight unchanged installed bridge SVGs. Original DLL/PDB files are at
`backups/truss-layer-alignment-20261201-installed`.

Installed DLL SHA-256:
`F22A57061C45EB59D4E4B4508F90C804F56CC57D61DEF27A02512CFD38FE60F1`.
PDB SHA-256 remains
`DBF697C03D7C4B5F5BF679FBEDCAC83D3D75FB8DE6BB9E99154FE63D4A8BC7A3`.
Only DLL/PDB were copied. The initial final icon audit also queried an unshipped
source wordmark and stopped after successful copies; the audit was corrected to
the eight shipped bridge icons and passed, without replacing the original backup
or repeating installation.

No shared task work directory was created. Source-specific temporary environments
are owned by their respective source investigation tasks. No player bridge, save,
source asset or generated owner was removed or rewritten.

## Acceptance boundary

These checks establish recorded geometry and packaged implementation consistency.
They do not establish actual network placement, curved/sloped seam behavior,
railway lane continuity, visual acceptance or native cold loading. Those remain
pending manual verification using newly generated bridges. Existing saved bridge
geometry is unchanged by installing this DLL.
