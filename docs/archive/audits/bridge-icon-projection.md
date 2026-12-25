# Base-game suspension icon projection measurements

## Inputs

The four SVGs came from `Cities2_Data/Content/Game/UI/Media/Game/Icons/` in the local game
installation. Each uses a 64 by 64 viewBox. SHA-256 identifies the exact inputs.

| SVG | SHA-256 |
| --- | --- |
| TwoLaneSuspension.svg | `9EE455E5AB892C283D6B141A1D9D1820135182F4B4054FEBB62C0F0221C2D006` |
| ThreeLaneSuspension.svg | `1388E2BA42C409C076B91A78AE45BC37D4B416CC4190AE5DEA012E7ED679D32B` |
| FourLaneSuspension.svg | `AF1DDB53F1A3280AAB98845BC74DEE5B0681836122469C3FD3D357CFCDE7AD22` |
| FiveLaneSuspension.svg | `D6D344AE83CD99FAF152BAF63317EB7C0CD968ED84F1BF7C2D74FE40EA7BC662` |

## Outline measurements

The translated deck outline path contains the relative longitudinal vectors
$(-44.767,-29.122)$ and $(44.469,27.949)$. Translation cancels in these differences.
The first relative line and the line immediately after `v-1.689` give the two transverse
edges. The final columns average the absolute components of those edges in viewBox units.

| Lanes | First edge | Second edge | Horizontal mean | Vertical mean |
| --- | --- | --- | ---: | ---: |
| 2 | $(-6.950,3.160)$ | $(7.248,-2.500)$ | 7.0990 | 2.8300 |
| 3 | $(-8.420,3.771)$ | $(8.718,-3.114)$ | 8.5690 | 3.4425 |
| 4 | $(-9.608,4.207)$ | $(9.906,-3.549)$ | 9.7570 | 3.8780 |
| 5 | $(-12.740,4.969)$ | $(13.037,-4.311)$ | 12.8885 | 4.6400 |

## Fit and limits

Separate least-squares fits with intercepts against lane count gave horizontal and vertical
increments of $1.85565$ and $0.58655$ per lane. Their ratio estimates the direction of
widening across these four illustrations. Individual increments vary. Lane count alone
does not establish physical width, camera orientation or the depth of an SVG element.

The [candidate projection](../../specs/bridge-icon-spec.md#spatial-displacement-matrix)
adds orthogonality and vertical-axis assumptions. This evidence covers source vectors
and the fitted trend only. Native rendering, depth ordering and other styles remain unverified.
