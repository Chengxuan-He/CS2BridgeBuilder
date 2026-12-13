# Bridge safety checks for build `20993a6c8f92`

## Build and scope

The 2026-12-13 Windows run compared local builds `56bc8ab0b3be` and `20993a6c8f92`.
It covered a Release build, 41 test projects, 13 check scripts and the installed
package. Verification matched all 1,085 package entries and preserved four
extra files. This record covers that installation and its fixtures only.

| Evidence | SHA-256 |
| --- | --- |
| Installed `BridgeBuilder.dll` | `A7C39A2585ECA1D755F565D59A4D3823E80010529D8BC28A03E7DB619076FC5A` |
| Local run log `BridgeBuilder-safety-r11-checks.txt` | `08C6D47AA1C0FFFD06E7399970064B7C323983C1ABA803A7C73E0432B4575DCC` |

## Recorded observations

| Area | Inputs and result |
| --- | --- |
| [Startup self-check](../../specs/self-check-spec.md) | Both passes accepted all 18 intact bridges. Across 688 prefabs and 3,062 files, neither pass added, removed or changed a file. All 158 exclusive-lock cases produced zero writes and zero removal plans. |
| Directory mappings | Two sets of 18 bridges covered junctions at the owner root and below it. The converted trees retained no junctions, the original targets stayed unchanged and the second pass made no changes. |
| [Dependency recovery](../../specs/persistence-spec.md) | With independent evidence of identical content, missing, empty, 8-byte and 31-byte CID fixtures each needed one file written. Eight unresolved private-asset cases deferred without writes. |
| Textures | The checks accepted 201 full packaged textures and checked headers and lengths for four large files. They rejected 365 truncations and 1,661 malformed variants, including synthetic and repeated inputs. |
| [Road and Section copies](../../contracts/persistence-contract.md) | 48 readbacks used native Odin with simulated Unity objects and asset IDs. The 32 copied cases retained references and component ownership without exposing the source objects. |
| [Deletion and saves](../../specs/deletion-spec.md) | The run covered 102 instance checks, 191 intent and shutdown checks, two batches and 25 simulated scenarios. The save observer installed and detached against the local game assembly. No real save was written. |
| [Management UI](../../specs/ui-spec.md) | The run included 28 export replays, rename replay and 168 localization keys in each of 12 languages. |

## Limits

The game was not launched. Native dialog focus, live Critical logs, loading a
player save and exit ordering still require in-game observation. Windows
privileges prevented a file symbolic-link test. Directory junctions were
tested separately. Texture structure checks did not decompress pixels, so
same-length damage can escape detection. Native set readback can lose custom
comparer semantics.

The earlier [self-check verification](self-check-idempotence-20261206.md)
covers different fixtures and includes native observations for that build.
