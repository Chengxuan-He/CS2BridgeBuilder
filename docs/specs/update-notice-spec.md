# Bridge Builder update notice

## Scope

Follow the [native window rules](ui-spec.md#project-native-game-ui-windows).
This notice is independent of inspection, recovery, bridge creation and the preview camera.
It does not start a scan, change simulation speed, open the builder or modify a save.

## Once per announcement

- The announcement has its own numeric version, independent of the package version. Compare it with
  LastAcknowledgedNoticeVersion in the local player's hidden mod settings. An absent or
  invalid value means there is no previous acknowledgement. Compare components numerically.
- After loading an existing save in gameplay (Purpose.LoadGame and GameMode.Game), wait
  for the world, settings and UI bindings. Show the announcement only if its version is
  strictly newer than the saved value. Do not open it for new cities, editor or menus.
- OK, the close button and Back acknowledge the visible version and save it immediately.
  Ignore duplicate or stale dismissals. Never lower the saved version. The acknowledgement
  applies across saves and restarts. Never write it to city data.
- Preload clears pending and visible state without acknowledging. A cancelled or failed
  display can be retried on a later load. Do not retry every frame or block gameplay.
  If saving fails, log the error and keep the acknowledgement in memory for this session.
- Keep the UI localized during language changes and allow the dialog while paused.

## Presentation

Present only the current announcement. No history selector, external links or preference
checkbox. Use the game's centered Dialog with its own backdrop, title bar, focus and close action.
Size the whole panel, including its header and actions, to 50vw by 50vh. At 3840 by 2160
the panel measures 1920 by 1080 with its top-left corner at (960, 540).
Pair the white icon with `Bridge Builder` followed by the announcement version in every locale.
Show only the [mod thumbnail](../publishing/Thumbnail.png) in the left column.
Fill the entire body height from below the header to the bottom inset, aligned with the bottom of the confirmation button. Preserve the square
image without cropping or stretching, fitting it within 52% of the body width on narrow screens.
Ship the thumbnail with the runtime UI. Show the localized What’s new heading above the right column without repeating the version.
Keep the sections in this order: Bridge Expansion Pack migration, piers/quays/dams, bridge preview with camera controls.
Use full mod names in every locale. Ask players using the original pack to switch to Bridge Expansion Pack Updated.
The migration note describes provider compatibility and must not imply an automatic save conversion.
Allow native vertical scrolling for long translations. Keep the single localized acknowledgement button below the scroller inside the right column. Never reserve a shared footer below the thumbnail.

## Player copy

Use the same three sections in all twelve supported languages. The Simplified Chinese reference follows.

> Bridge Builder 26.12.24
>
> 更新内容
>
> **Bridge Expansion Pack 迁移提醒**
>
> 如果你仍在使用 Bridge Expansion Pack，请切换到新版 Bridge Expansion Pack Updated。旧版目前仍受支持，部分桥型仍需相应的 DLC。
>
> **码头、埠头与水坝**
>
> Bridge Builder 现已支持生成码头、埠头和水坝。可在桥型列表中按类别筛选。
>
> **桥梁预览**
>
> 点击桥梁预览图，放大查看桥面、桥墩和附属设施。按住鼠标中键拖动可旋转视角，方向键可平移。点击右上角的导航立方体可快速切换视角。

State explicitly that Bridge Builder can now generate all three asset types. Use the translated family labels in the second section. Do not promise access to content
that requires additional assets or DLC.

## Release checks

Keep the announcement version unchanged for minor builds without news. For a new
announcement, update the localized copy and advance UpdateNoticeVersion together.
Verify first load, dismissal, reload, another save, restart, minor build, rollback,
and a higher announcement version. A player who skipped releases sees only the latest notice.
