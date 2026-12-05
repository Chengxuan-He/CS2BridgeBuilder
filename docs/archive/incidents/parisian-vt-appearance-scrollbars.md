# Parisian packed VT failure and appearance scrollbars

## Observed failures

On 2026-11-22 the actual preview log for DIYParisian, with selected elevated Road Builder road
r10f81fc0-7603-440d-ad80-7912c2c6e72a-76561199197854251, failed inside
NativeVtMipPyramid.Convert with `Unsupported native VT layer dimensions.` The same exception
was reproduced outside the game using the installed 135754_4 COK and production converter.
It was not a geometry failure or a failure of the color picker. The shared conversion is also
used by formal creation; preview and creation do not require separate material fixes.

The installed long and short far-LOD VTSurfaces have one allocated 2048-square stack and a
second unallocated stack with width, height and tile count -1. Its layer has no locally
preprocessed data. The converter checked dimensions before recognizing that empty native
representation. The [native reader/writer evidence](../../../artifacts/parisian-appearance-20261122/native/findings.json)
confirms that negative tile counts consume zero footer offsets. Layer byte zero means
isPreProcessed, not a universal material-enabled flag; external texture references remain
handled by the existing source resolver.

## Changes

The converter skips only the unallocated -1 stack with no locally preprocessed layers,
without consuming tile offsets. Active stacks retain their existing schema and mip checks.
No source geometry, Surface binding, texel, codec, mip resolution or source file changes.

The native Scrollable renders its track whenever overflow exists, even during an appearance
transition; it has no hidden-track option. Appearance-only CSS now suppresses the native
sibling tracks permanently and removes their reserved gutter. The native scrolling content
and wheel behavior remain available. Both Create and Manage use this same appearance class;
catalogue lists retain their existing tracks and fixed gutter.

## Verification and limits

[Retained evidence](../../../artifacts/parisian-appearance-20261122/shared) includes the original
logs, failing baseline, production converter runs and independent decoder comparison.

- All six Parisian Surfaces produce 28 complete channel textures: 12 mips each, 336 authored
  mips total. Every output byte equals the independently reconstructed source output.
- The Burrard source package also passes 55 complete channel conversions. No filtering,
  resampling or BC7 recompression occurs.
- A synthetic serialized fixture exercises an unallocated stack before and after an active
  stack, unchanged mip bytes and rejection of an invalid active stack. Actual packed and
  standalone inputs still reject a missing required MidMips cache.
- Thirty-six offline DOM/CSS cases use the installed native scrolling rules and production
  CSS: Create/Manage/ordinary lists, overflow, track state and transition scales. Appearance
  tracks remain absent, content remains scrollable and ordinary list gutters remain intact.
  This is Chromium/CSS evidence, not a Cohtml animation observation.
- Existing appearance callback/transition regression and all twelve runtime languages pass.
  Release build passes with existing warnings; no new user-facing text is introduced.

Actual game preview, creation, appearance animation and persisted cold loading need human
retesting of the installed increment. The prior original-object color report is separate:
the bounded live snapshot is retained in the [color-authority investigation](imported-prefab-color-authority.md#live-source-observation).
No healthy generated owner or original source was rewritten or removed.

## Delivery

The [deployment record](../../../artifacts/parisian-appearance-20261122/shared/deployment.json)
records immediate game-process absence, original-file backup and installed hashes. The game
was not launched or closed by this task. Scratch retention/move is recorded separately.
