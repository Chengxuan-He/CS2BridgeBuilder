import { readGenerationSource } from './ReadGenerationSource.mjs';
// Non-visual localization/selection regression checks. Does not load the game or generate geometry.
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import vm from "node:vm";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const read = file => readFileSync(resolve(root, file), "utf8");
const catalog = read("src/BridgeBuilder/Settings/RuntimeUiText.cs");
const strings = value => [...value.matchAll(/"(?:[^"\\]|\\.)*"/g)].map(match => JSON.parse(match[0]));
const locales = strings(catalog.match(/string\[\] LocaleIds\s*=\s*\{([^}]+)\}/)[1]);
const entries = new Map();
for (const match of catalog.matchAll(/\["(\w+)"\]\s*=\s*new\[\]\s*\{([\s\S]*?)\n\s*\},/g)) {
    assert(!entries.has(match[1]), `Duplicate key: ${match[1]}`);
    const row = strings(match[2]);
    assert.equal(row.length, locales.length, `Missing locale: ${match[1]}`);
    const placeholders = value => [...value.matchAll(/\{\d+\}/g)].map(x => x[0]).sort();
    row.forEach((value, index) => {
        assert(value.trim(), `${match[1]} empty in ${locales[index]}`);
        assert.deepEqual(placeholders(value), placeholders(row[0]), `${match[1]} arguments in ${locales[index]}`);
        assert(!/[{}]/.test(value.replace(/\{\d+\}/g, "")), `Invalid format: ${match[1]}`);
    });
    entries.set(match[1], row);
}
assert(entries.size >= 78);
const known = key => assert(entries.has(key), `Untranslated key: ${key}`);
const uiSource = read("src/BridgeBuilder/UI/BridgeBuilder.mjs");
for (const match of uiSource.matchAll(/\bt\("(\w+)"\)/g)) known(match[1]);
const consumers = [
    "UI/BridgeBuilderUISystem.cs", "UI/BridgeBuilderUISystem.Export.cs", "Systems/BridgeGenerationSystem.cs",
    "Runtime/Preview/BridgePreviewRenderer.cs", "Runtime/Preview/BridgePreviewState.cs", "Bridges/BridgePrototypeSource.cs",
    "Systems/BridgeStartupAssetSystem.cs", "Runtime/Inspection/BridgeSelfCheckReport.cs", "Mod.cs"
].map(path => path === "Systems/BridgeGenerationSystem.cs" ? readGenerationSource() : read(`src/BridgeBuilder/${path}`));
for (const source of [uiSource, ...consumers.slice(0, 4)])
    assert(!/\p{Script=Han}/u.test(source), "Hardcoded Chinese remains in runtime UI");
for (const source of consumers) {
    for (const match of source.matchAll(/(?:RuntimeUiText\.Get|BridgeRuntimeRequests\.Complete)\("(\w+)"/g)) known(match[1]);
    for (const match of source.matchAll(/BridgePreviewState\.Publish\([^\n]*, "(\w+)"\)/g)) known(match[1]);
    for (const match of source.matchAll(/Notice\("(\w+)"/g)) known(match[1]);
}
const outcomeKeys = ["BridgeSelfCheckMigrated", "BridgeSelfCheckRemoved", "BridgeSelfCheckRemovedWithoutBackup", "BridgeSelfCheckIncomplete"];
assert.equal(locales.length, 12);
assert.equal(entries.get("BridgeSelfCheckMigrated")[1], "已迁移 {0} 座桥梁至最新格式。");
for (let locale = 0; locale < locales.length; locale++) {
    for (let mask = 0; mask < 16; mask++) {
        const lines = outcomeKeys.filter((key, index) => mask & (1 << index)).map(key => {
            known(key);
            assert.equal((entries.get(key)[locale].match(/\{0\}/g) || []).length, 1);
            return entries.get(key)[locale].replace("{0}", "7");
        });
        if (lines.length) lines.push(entries.get("BridgeSelfCheckRestart")[locale]);
        assert.equal(lines.length, mask.toString(2).replaceAll("0", "").length + (mask ? 1 : 0));
        assert(!/[{}]/.test(lines.join("\n\n")), "Unresolved count placeholder");
    }
}
for (const obsolete of ["BridgeSelfCheckSuccess", "BridgeSelfCheckMigratedAndRemoved", "BridgeSelfCheckMigrationIncomplete"])
    assert(!entries.has(obsolete), `Obsolete self-check notice: ${obsolete}`);
known("OK");
assert(read("src/BridgeBuilder/Mod.cs").includes('LocalizedString.Value(RuntimeUiText.Get("OK"))'));

// Run the actual UI functions with an in-memory binding adapter. This checks
// strings/handlers only, not Cohtml layout, game loading, or rendered geometry.
let state = [], cursor = 0, activeTexts, triggers = [];
const bindings = { PanelOpen: true, Title: "Bridge Builder", Decks: [], Styles: [], Bridges: [], Status: "" };
const context = vm.createContext({ window: {
    React: {
        createElement: (type, props, ...children) => ({ type, props: props || {}, children }),
        useState: initial => {
            const index = cursor++;
            if (state[index] === undefined) state[index] = initial;
            return [state[index], value => { state[index] = typeof value === "function" ? value(state[index]) : value; }];
        },
        useEffect: () => {}, useLayoutEffect: () => {}, useRef: () => ({ current: null })
    },
    "cs2/ui": {},
    "cs2/input": { FOCUS_DISABLED: "focus-disabled" },
    "cs2/modding": { getModule: (path, name) => {
        if (path === "game-ui/common/panel/panel-backdrop.tsx" && name === "PanelBackdrop") return "native-backdrop";
        if (path === "game-ui/common/focus/focus-root.tsx" && name === "FocusRoot") return "native-focus-root";
        if (path === "game-ui/common/focus/auto-navigation-scope.tsx" && name === "AutoNavigationScope") return "native-navigation";
        if (path === "game-ui/common/input-events/input-action-consumer.tsx" && name === "BackConsumer") return "native-back";
        if (path === "game-ui/menu/widgets/directory-picker/bound-directory-picker.module.scss" && name === "classes") return { panel: "native-picker-panel", backdrop: "native-picker-backdrop", header: "native-picker-header" };
        if (path === "game-ui/editor/widgets/editor-widget-renderer.tsx" && name === "EditorWidgetListRenderer") return "native-widget-list";
        if (path === "game-ui/menu/widgets/directory-picker/bound-directory-picker.tsx" && name === "DirectoryPickerDialogContext") return {};
        if (path === "game-ui/common/input/text/text-input.tsx" && name === "TextInput") return "input";
        if (path === "game-ui/common/input/toggle/checkbox/checkbox.tsx" && name === "Checkbox") return "native-checkbox";
        if (path === "game-ui/editor/widgets/item/editor-item.module.scss" && name === "classes") return { input: "native-input-theme" };
        if (path === "game-ui/game/components/selected-info-panel/selected-info-sections/visual-customize-section/visual-customize-section.module.scss" && name === "classes") return {};
        if (path === "game-ui/common/panel/themes/panel-transition.module.scss" && name === "classes") return {};
        if (path === "game-ui/common/panel/panel.module.scss" && name === "classes") return {};
        if (path === "game-ui/common/panel/themes/dark-opaque.module.scss" && name === "classes") return { content: "dark" };
        const appearance = {
            "game-ui/common/panel/dialog/dialog.tsx": "Dialog",
            "game-ui/common/panel/panel.tsx": "Panel",
            "game-ui/common/animations/transition-coordinator.tsx": "TransitionCoordinator",
            "game-ui/common/animations/class-name-transition.tsx": "ClassNameTransition",
            "game-ui/common/focus/focus-disabled.tsx": "FocusDisabled",
            "game-ui/common/input/button/labeled-icon-button.tsx": "LabeledIconButton",
            "game-ui/common/input/color-picker/color-field/color-field.tsx": "ColorCustomizeField",
            "game-ui/game/components/selected-info-panel/shared-components/info-section/info-section-foldout.tsx": "InfoSectionFoldout",
            "game-ui/game/components/selected-info-panel/shared-components/info-row/info-row.tsx": "InfoRow",
            "game-ui/common/input/button/icon-button.tsx": "IconButton",
            "game-ui/common/tooltip/tooltip.tsx": "Tooltip"
        };
        if (appearance[path] === name) return "native-" + name;
        assert.fail(`Unexpected native module: ${path} / ${name}`);
    } },
    "cs2/api": {
        bindValue: (group, key, fallback) => ({ key, fallback }),
        useValue: binding => binding.key === "Texts" ? activeTexts : bindings[binding.key] ?? binding.fallback,
        trigger: (...args) => triggers.push(args)
    }
} });
vm.runInContext(uiSource.replace("export { hasCSS, register as default };", ""), context);
const fallback = vm.runInContext("defaultText", context);
for (const [key, value] of Object.entries(fallback)) { known(key); assert.equal(value, entries.get(key)[0]); }
const collect = tree => {
    const nodes = [];
    const walk = node => {
        if (!node || typeof node !== "object") return;
        if (Array.isArray(node)) { node.forEach(walk); return; }
        nodes.push(node); (node.children || []).forEach(walk);
    };
    walk(tree); return nodes;
};
const render = expression => { cursor = 0; return collect(vm.runInContext(expression, context)); };
context.decks = ["Road", "Highway", "PublicTransport", "Pedestrian", "Train", "Subway", "Tram"]
    .map(kind => ({ id: kind, name: `asset-${kind}`, kind, networkType: kind }));
context.styles = [{ id: "style", name: "translated style", supportsSingle: true, supportsDouble: true }];
const custom = "My bridge 我的桥 {0}";
const prefabId = "r11111111-2222-3333-4444-555555555555";
context.bridges = [{ prefabName: prefabId, displayName: custom, upperDeckId: "Train", lowerDeckId: "", styleId: "style", available: true }];

for (let column = 0; column < locales.length; column++) {
    activeTexts = Object.fromEntries([...entries].map(([key, row]) => [key, row[column]]));
    state = [];
    assert.equal(render("UpdateNotice()").length, 0);
    bindings.UpdateNoticeVersion = "26.12.24";
    const [dialog] = render("UpdateNotice()");
    const news = collect(dialog.props.content);
    assert.equal(dialog.props.buttons, undefined);
    assert.equal(dialog.type, "native-Dialog");
    assert.match(dialog.props.theme.panel, /\bbb-news-panel\b/);
    assert.equal(dialog.props.theme.content, "dark bb-news-content");
    assert(dialog.props.title.children.includes("Bridge Builder 26.12.24"));
    const [cover, details] = news.find(n => n.props.className === "bb-news").children;
    assert.equal(cover.type, "img");
    assert.equal(cover.props.src, "coui://bridgebuilderui/Thumbnail.png");
    const [release, features, actions] = details.children;
    assert.equal(actions.props.className, "bb-news-actions");
    assert.equal(release.children[0].props.className, "bb-news-summary");
    assert.equal(release.children.length, 1);
    assert.equal(features.type, vm.runInContext("ScrollArea", context));
    assert.equal(collect(features).filter(n => n.props.className === "bb-news-section").length, 3);
    const newsText = cls => news.filter(n => n.props.className === cls).map(n => n.children[0]);
    assert.deepEqual(newsText("bb-news-summary"), [activeTexts.UpdateNoticeTitle]);
    assert.deepEqual(newsText("bb-news-stage"), []);
    assert.deepEqual(newsText("bb-news-heading"), [activeTexts.UpdateBxpHeading, activeTexts.UpdateWaterfrontHeading, activeTexts.UpdatePreviewHeading]);
    assert.deepEqual(newsText("bb-news-body"), [activeTexts.UpdateBxpText,
        activeTexts.UpdateWaterfrontText.replace("{0}", activeTexts.FamilyPier).replace("{1}", activeTexts.FamilyQuay).replace("{2}", activeTexts.FamilyDam),
        activeTexts.UpdatePreviewText]);
    assert(activeTexts.UpdateBxpHeading.includes("Bridge Expansion Pack"));
    assert(activeTexts.UpdateBxpText.includes("Bridge Expansion Pack Updated"));
    assert(activeTexts.UpdateBxpText.replace("Bridge Expansion Pack Updated", "").includes("Bridge Expansion Pack"));
    assert.doesNotMatch([...newsText("bb-news-heading"), ...newsText("bb-news-body")].join(" "), /BXP/i);
    const ok = actions.children[0];
    assert.equal(ok.children[0], activeTexts.OK);
    for (const dismiss of [ok.props.onSelect, dialog.props.onClose]) {
        triggers = [];
        dismiss();
        assert.deepEqual(triggers, [["BridgeBuilder", "DismissUpdateNotice"]]);
    }
    delete bindings.UpdateNoticeVersion;
    triggers = [];
    const search = render('SearchBox({ value: "query", onChange: () => {}, label: "Search networks" })');
    const searchInput = search.find(n => n.type === "input");
    assert.equal(searchInput.props.placeholder, activeTexts.SearchPlaceholder);
    assert.equal(searchInput.props["aria-label"], "Search networks");
    assert(searchInput.props.className.includes("native-input-theme"));
    assert.equal(searchInput.props.multiline, 1);
    assert.equal(searchInput.props.focusKey, "focus-disabled");
    assert(search.findIndex(n => n.props.className === "bb-field-icon bb-search-icon") < search.indexOf(searchInput));
    state = ["create"];
    const panel = render("Panel()");
    for (const key of ["CreateTab", "ManageTab"])
        assert(panel.some(n => n.type === "button" && n.children.includes(activeTexts[key])), `${key}: ${locales[column]}`);
    assert(!panel.some(n => n.type === "button" && n.children.includes(activeTexts.Refresh)), "No manual refresh button");
    assert(panel.some(n => n.props["aria-label"] === activeTexts.Close));
    state = [];
    assert.equal(activeTexts.PreviewTitle, activeTexts.SettingsPreview + " - {0}");
    const preview = render('ModelPreview({ upperId: "", lowerId: "", styleId: "", ready: false })');
    assert(!preview.some(n => n.children.some(child => typeof child === "string" && child.length)), "Preview must have no visible text");
    assert(!preview.some(n => n.props.className === "bb-spinner"), "Idle preview must not spin");
    for (const double of [false, true]) for (const kind of ["Train", "Subway", "Tram"]) {
        state = [double, kind, double ? "Road" : "", "style", custom, true];
        const create = render('CreateView({ decks, styles, status: "" })');
        assert(create.some(n => n.type?.name === "ModelPreview" && n.props.ready && n.props.upperId === kind && n.props.bridgeName === custom));
        assert(create.some(n => n.type === "input" && n.props.value === custom));
        for (const [label, action] of [["Create", "CreateBridge"], ["CreateBuild", "CreateAndBuildBridge"]]) {
            const button = create.find(n => n.type === "button" && n.children.includes(activeTexts[label]));
            assert(button && !button.props.disabled);
            triggers = []; button.props.onClick();
            assert.deepEqual(JSON.parse(JSON.stringify(triggers)), [["BridgeBuilder", action, {
                upperDeckId: kind, lowerDeckId: double ? "Road" : "", styleId: "style",
                lowerDeckOpposite: true, displayName: custom, appearance: "{}"
            }]],
                "Only enqueue the chosen action; closing/activation must wait for backend success");
        }
    }
    context.waterfront = ["Pier", "FerryPier"].map(id => ({ id, name: id, supportsSingle: true, supportsDouble: false }));
    state = [false, "Road", "", "FerryPier", "", false];
    const pierView = 'CreateView({ decks, styles: waterfront })';
    const selected = render(pierView);
    assert(selected.some(n => n.type?.name === "ModelPreview" && n.props.styleId === "FerryPier"));
    assert(!selected.some(n => n.type?.name === "FilterBox" && n.props.label === "FerryPier"));
    triggers = [];
    selected.find(n => n.type === "button" && n.children.includes(activeTexts.Create)).props.onClick();
    assert.equal(triggers[0][2].styleId, "FerryPier");
    context.waterfront.pop();
    assert(render(pierView).find(n => n.type === "button" && n.children.includes(activeTexts.Create)).props.disabled,
        "Do not silently substitute another service after DLC loss");
    for (const lower of ["Road", "Train"]) {
        state = [true, "Train", lower, "style", "", false];
        const create = render('CreateView({ decks, styles, status: "" })');
        const baseName = `translated style·asset-Train·asset-${lower}`;
        const expected = `${baseName}·${activeTexts.OppositeDirection}`;
        assert.equal(create.find(n => n.type === "input").props.value, expected,
            "Default name must include both decks, even when they use the same network");
        const checkbox = create.find(n => n.type === "native-checkbox");
        assert(checkbox && checkbox.props.checked);
        assert.equal(checkbox.props.debugName, activeTexts.LowerDeckOpposite);
        for (const key of ["Create", "CreateBuild"]) {
            triggers = [];
            create.find(n => n.type === "button" && n.children.includes(activeTexts[key])).props.onClick();
            assert.equal(triggers[0][2].displayName, expected);
        }
        state[4] = "   "; state[5] = true;
        triggers = [];
        render('CreateView({ decks, styles, status: "" })')
            .find(n => n.type === "button" && n.children.includes(activeTexts.Create)).props.onClick();
        assert.equal(triggers[0][2].displayName, expected, "Blank custom name uses the full default");
        state[5] = false;
        checkbox.props.onChange(false);
        const sameDirection = render('CreateView({ decks, styles, status: "" })');
        assert.equal(sameDirection.find(n => n.type === "input").props.value,
            `${baseName}·${activeTexts.SameDirection}`, "Default direction suffix must follow the checkbox and locale");
        triggers = [];
        sameDirection.find(n => n.type === "button" && n.children.includes(activeTexts.Create)).props.onClick();
        assert.equal(triggers[0][2].displayName, `${baseName}·${activeTexts.SameDirection}`);
        assert.equal(triggers[0][2].lowerDeckOpposite, false);
        state[4] = custom; state[5] = true;
        checkbox.props.onChange(true);
        assert.equal(render('CreateView({ decks, styles, status: "" })')
            .find(n => n.type === "input").props.value, custom, "Direction changes must not overwrite a custom name");
    }
    state = [false, "Road", "", "style", "", false];
    assert.equal(render('CreateView({ decks, styles, status: "" })')
        .find(n => n.type === "input").props.value, "translated style·asset-Road", "Single decks have no direction suffix");
    state = [prefabId, custom];
    const manage = render('ManageView({ bridges, status: "" })');
    assert(!manage.some(n => n.children.includes(prefabId)), "UUID must not be visible");
    assert(!manage.some(n => n.type === "button" && n.children.includes(activeTexts.Rename)));
    for (const key of ["Build", "Delete"])
        assert(manage.some(n => n.type === "button" && n.children.includes(activeTexts[key])));
    assert(manage.some(n => n.type === "input" && n.props.value === custom));
    const nameField = manage.find(n => n.type === "input" && n.props.value === custom);
    triggers = [];
    nameField.props.onChange({ target: { value: "Changed bridge" } });
    assert.deepEqual(triggers, [["BridgeBuilder", "RenameBridge", prefabId, "Changed bridge"]]);
    triggers = [];
    nameField.props.onChange({ target: { value: "   " } });
    assert.equal(triggers.length, 0, "Empty typing must not erase the persisted bridge name");
    triggers = [];
    manage.find(n => n.type === "button" && n.children.includes(activeTexts.Build)).props.onClick();
    assert.deepEqual(triggers, [["BridgeBuilder", "ActivateBridge", prefabId]], "Build reuses the existing prefab");
    const detailScroll = manage.find(n => n.props.className === "bb-detail-scroll");
    assert(!collect(detailScroll).some(n => n.props.className === "bb-actions"), "Build actions must stay outside the scroller");
    console.log(`PASS ${locales[column]}: ${entries.size} keys, format arguments, create/manage labels, track selections, custom name/UUID`);
}
activeTexts = {};
state = ["create"];
assert(render("Panel()").some(n => n.children.includes(entries.get("CreateTab")[0])), "English UI fallback");
console.log("PASS English UI fallback; no game or bridge geometry was created.");
state = [];
const filter = render('FilterBox({ value: "", onChange: () => {}, options: [{ id: "", name: "All" }], label: "Filter" })');
const filterButton = filter.find(n => n.type === "button");
assert.deepEqual(filterButton.children.map(n => n.props.className),
    ["bb-field-icon bb-filter-icon", "bb-field-icon bb-filter-arrow", "bb-filter-label"]);
assert(!uiSource.includes("▾"), "Dropdown arrow must not depend on a font glyph");
assert(!uiSource.includes('h("input"'), "Every editable field must use the native TextInput");
for (const icon of ["Search", "Filter", "ArrowDown"]) {
    assert(read(`assets/BridgeBuilder${icon}.svg`).includes('<svg '));
    assert(read("src/BridgeBuilder/UI/BridgeBuilder.css").includes(`coui://bridgebuilderui/BridgeBuilder${icon}.svg`));
}
console.log("PASS native input theme, localized placeholder, left-hand SVG search/filter/arrow icons");
for (const count of [1, 3, 7, 8, 15]) {
    context.rowOptions=Array.from({length:count},(_,i)=>({id:i ? String(i) : "",name:i ? "Option "+i : "All"}));
    state=[true];
    const popup=render('FilterBox({ value:"", onChange:()=>{}, options:rowOptions, label:"Filter" })');
    const viewport=popup.find(n=>n.type?.name==="ScrollArea");
    const options=popup.filter(n=>n.props.role==="option");
    assert.equal(options.length,count);
    assert.equal(options[0].props["aria-selected"],true);
    assert.equal(Boolean(viewport),count>7);
    assert(options.every(n=>n.props.style.height==="36rem"));
    if(viewport) assert.equal(viewport.props.style.height,"252rem");
}
state=[];
const dropdownCss = read("src/BridgeBuilder/UI/BridgeBuilder.css");
for (const selector of [".bb-filter > button", ".bb-filter-menu"]) {
    const rule = dropdownCss.slice(dropdownCss.indexOf(`${selector} {`)).split("}")[0];
    assert(rule.includes("box-sizing: border-box;"), `${selector} must include borders in its width`);
    assert(rule.includes("width: 100%;"), `${selector} must fill the same dropdown container`);
    assert(!rule.includes("width: 220rem"), "Dropdowns must not use a fixed width");
}
assert.equal(entries.get("BaseGame")[locales.indexOf("zh-HANS")], "基础版游戏");
assert.equal(entries.get("BaseGame")[locales.indexOf("zh-HANT")], "基礎版遊戲");

for (const selection of [[false, "", "", "style"], [false, "Road", "", ""], [true, "Road", "", "style"],
    [false, "deleted", "", "style"], [true, "Road", "deleted", "style"], [false, "Road", "", "removed-style"]]) {
    state = selection;
    const nodes = render('CreateView({ decks, styles, status: "" })');
    assert.equal(nodes.find(n => n.type?.name === "ModelPreview").props.ready, false);
    for (const label of ["Create", "Create and build"]) {
        const button = nodes.find(n => n.type === "button" && n.children.includes(label));
        assert(button.props.disabled, "Incomplete selection must disable both creation actions");
        triggers = []; button.props.onClick();
        assert.equal(triggers.length, 0);
    }
}
context.bridges[0].available = false;
state = [prefabId, custom];
assert(render('ManageView({ bridges, status: "" })')
    .find(n => n.type === "button" && n.children.includes("Build")).props.disabled);
context.bridges[0].available = true;
console.log("PASS separate create/create-and-build actions, existing-prefab placement and unavailable selections");

for (const view of ['CreateView({ decks, styles, status })', 'ManageView({ bridges, status })']) {
    state = [];
    context.status = "";
    assert(!render(view).some(n => n.props.className === "bb-status"), "No empty footer after routine actions");
    context.status = "Action failed";
    assert(!render(view).some(n => n.props.className === "bb-status"), "Failures must not recreate the removed footer");
}
const generation = readGenerationSource();
const activation = generation.split("private bool ActivatePrefab(string prefabName)")[1]
    .split("private void RenameRuntimeBridge")[0];
const lockCheck = activation.indexOf("BridgeUnlockPolicy.TryPrepareBuild(prefab");
const popup = activation.indexOf('Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("ActivateLocked"))');
const tool = activation.indexOf(".ActivatePrefabTool(prefab)");
const close = activation.indexOf("?.CloseForBuild()");
assert(lockCheck >= 0 && popup > lockCheck && tool > popup && close > tool,
    "Locked activation must show the localized dialog before any tool change; close only after activation");
assert(activation.slice(popup, tool).includes("return false;"));
assert(activation.slice(tool, close).includes("return false;"));
console.log("PASS permanently removed error footer and shared lock-dialog/tool-activation guard ordering (source check)");

// Pure UI filtering/state checks: no geometry, renderer or game is loaded.
activeTexts = Object.fromEntries([...entries].map(([key, row]) => [key, row[0]]));
for (const kind of ["Road", "Highway", "PublicTransport", "Pedestrian", "Train", "Subway", "Tram"]) {
    known(`Type${kind}`);
    state = ["ASSET", kind];
    const nodes = render('NetworkPicker({ decks, selectedId: "Road", onSelect: () => {}, title: "Networks" })');
    const grid = nodes.find(n => n.type?.name === "CardGrid");
    assert.equal(grid.props.items.length, 1);
    assert.equal(grid.props.items[0].id, kind);
    assert.equal(grid.props.selectedId, "Road", "Filtering must not change selection");
}
state = ["not-found", ""];
assert.equal(render('NetworkPicker({ decks, selectedId: "Road", onSelect: () => {}, title: "Networks" })')
    .find(n => n.type?.name === "CardGrid").props.items.length, 0);
state = [false, "Road", "", "style", custom, true, "TRANSLATED", ""];
assert.equal(render('CreateView({ decks, styles, status: "" })').find(n => n.type?.name === "CardGrid").props.items.length, 1);
context.bridges.push({ prefabName: "r222", displayName: "Unavailable double", isDoubleDeck: true, available: false, styleId: "other" });
state = [prefabId, custom, "R222", "double", "unavailable", "other", ""];
const filteredManage = render('ManageView({ bridges, styles, status: "" })');
assert.equal(filteredManage.find(n => n.type?.name === "CardGrid").props.items[0].prefabName, "r222");
assert(!filteredManage.some(n => n.type?.name === "ModelPreview" || n.type?.name === "BridgeAppearance" ||
    n.props.className === "bb-actions" || n.type === "input"),
    "Actions for a hidden bridge must not stay active");
assert.equal(state[0], prefabId, "A filter cannot silently change the preferred UUID");
state = [prefabId, custom];
assert.equal(render("ManageView({ bridges, styles })").find(n => n.type?.name === "ModelPreview").props.prefabName, prefabId);
{
    const previousEffect = context.window.React.useEffect;
    context.window.React.useEffect = fn => fn();
    state = ["r222", "Unavailable double", "", "", "", "other"];
    const afterRemoval = render("ManageView({ bridges: bridges.slice(0, 1), styles })");
    assert.equal(afterRemoval.filter(n => n.type?.name === "FilterBox").at(-1).props.value, "");
    assert.equal(afterRemoval.find(n => n.type?.name === "CardGrid").props.items.length, 1);
    assert.equal(afterRemoval.find(n => n.type?.name === "ModelPreview").props.prefabName, prefabId);
    assert.equal(afterRemoval.find(n => n.type === "input").props.value, custom);
    assert.equal(state[5], "", "Deleted style must not silently reappear on the next catalogue refresh");
    state = ["deleted", "Removed", "R222"];
    const fallback = render("ManageView({ bridges, styles })");
    assert.equal(fallback.find(n => n.type?.name === "ModelPreview").props.prefabName, "r222");
    state[2] = "no such card";
    const empty = render("ManageView({ bridges, styles })");
    assert(!empty.some(n => n.props.className === "bb-actions" || n.type?.name === "ModelPreview"));
    context.window.React.useEffect = previousEffect;
    console.log("PASS visible-only single selection, empty results and deleted style reset");
}
{
    // Re-render after changed effect dependencies, retaining hook state across catalogue updates.
    const react = context.window.React;
    const { useEffect, useRef } = react;
    function mount(expression) {
        state = []; triggers = [];
        const effects = [], refs = [];
        return () => {
            for (let pass = 0; pass < 8; pass++) {
                const pending = [];
                let index = 0, ref = 0;
                react.useRef = value => refs[ref++] ??= { current: value };
                react.useEffect = (effect, deps) => {
                    const previous = effects[index];
                    if (!previous || !deps || deps.some((value, i) => !Object.is(previous[i], value)))
                        pending.push(effect);
                    effects[index++] = deps;
                };
                const nodes = render(expression);
                if (!pending.length) return nodes;
                pending.forEach(effect => effect());
            }
            assert.fail("UI did not settle");
        };
    }
    context.renameRows = [{ ...context.bridges[0], displayName: "Harbor" }, context.bridges[1]];
    const manager = mount("ManageView({ bridges: renameRows, styles })");
    const field = () => manager().find(node => node.type === "input")?.props;
    const previewName = () => manager().find(node => node.type?.name === "ModelPreview").props.bridgeName;
    assert.equal(previewName(), "Harbor");
    manager().find(node => node.type?.name === "SearchBox").props.onChange("Harbor");
    field().onChange({ target: { value: "N" } });
    context.renameRows = [{ ...context.renameRows[0], displayName: "N" }, context.bridges[1]];
    assert.equal(field().value, "N", "Matching card and active field must remain while typing");
    field().onChange({ target: { value: "New" } });
    bindings.RenameFailure = { revision: "1", owner: prefabId, attempted: "Ne", saved: "N" };
    assert.equal(previewName(), "New");
    assert.equal(field().value, "New", "Earlier failed rename overwrote later typing");
    bindings.RenameFailure = { revision: "2", owner: "r222", attempted: "New", saved: "Other" };
    assert.equal(field().value, "New", "Other bridge failure changed this draft");
    bindings.RenameFailure = { revision: "3", owner: prefabId, attempted: "New", saved: "N" };
    assert.equal(previewName(), "N");
    assert.equal(field().value, "N", "Rejected name must revert to the saved value");
    field().onBlur();
    assert(!field(), "Search must apply again when editing ends");
    context.renameRows = [{ ...context.renameRows[0], displayName: "Harbor" }, context.bridges[1]];
    manager().find(node => node.type?.name === "SearchBox").props.onChange("Harbor");
    field().onChange({ target: { value: "Port" } });
    context.renameRows = [{ ...context.renameRows[0], displayName: "Port" }, context.bridges[1]];
    assert.equal(field().value, "Port");
    manager().filter(node => node.type?.name === "FilterBox")[1].props.onChange("available");
    assert(!field(), "Changing any filter must release the edited card");
    delete bindings.RenameFailure;
    const backend = read("src/BridgeBuilder/UI/BridgeBuilderUISystem.Export.cs");
    assert(backend.includes("Path.IsPathFullyQualified(path)"));
    assert(backend.indexOf("_exportPath.Update(destination)") >= 0 &&
        backend.indexOf("_exportPath.Update(destination)") < backend.indexOf("_exportBrowserOpen.Update(true)"));
    const dialog = mount("ExportDialog()");
    const inputs = () => dialog().filter(node => node.type === "input").map(node => node.props);
    const proposed = bindings.ExportPath = resolve("default", "Bridge.zip");
    const edited = resolve("other", "Bridge.zip");
    bindings.ExportFolder = "Initial";
    inputs()[0].onChange({ target: { value: edited } });
    inputs()[1].onChange({ target: { value: "Custom" } });
    dialog().find(node => node.props.className === "bb-export-browse").props.onSelect();
    assert.deepEqual(triggers.at(-1), ["BridgeBuilder", "BrowseExportDirectory", edited]);
    bindings.ExportPath = edited;
    bindings.ExportBrowserOpen = true; dialog();
    bindings.ExportBrowserOpen = false;
    assert.deepEqual(inputs().map(input => input.value), [edited, "Custom"], "Cancel must retain both drafts");
    bindings.ExportBrowserOpen = true; dialog();
    bindings.ExportPath = proposed;
    bindings.ExportBrowserOpen = false;
    dialog()[0].props.onConfirm();
    assert.deepEqual(triggers.at(-1), ["BridgeBuilder", "ConfirmExport", proposed, "Custom"]);
    react.useEffect = useEffect; react.useRef = useRef;
    delete bindings.ExportFolder; delete bindings.ExportPath; delete bindings.ExportBrowserOpen;
    console.log("PASS search during rename, failure rollback, stale drafts, picker cancellation and original path reselection");
}
{
    state = []; triggers = [];
    const manager = () => render("ManageView({ bridges, styles })");
    const toggle = () => manager().find(n => n.props.className?.includes("bb-batch-toggle"));
    const grid = () => manager().find(n => n.type?.name === "CardGrid").props;
    const actions = () => manager().filter(n => n.type === "button" && n.props.className !== toggle().props.className);
    assert.equal(toggle().props["aria-pressed"], false);
    toggle().props.onClick();
    assert.equal(toggle().props["aria-pressed"], true);
    assert(!manager().some(n => n.type?.name === "ModelPreview" || n.type?.name === "BridgeAppearance" || n.props.className === "bb-manage-right"));
    assert.equal(actions().length, 2);
    assert(actions().every(n => n.props.disabled));
    const boxes = () => collect(context.gridElement(grid())).filter(n => n.type === "native-checkbox");
    context.gridElement = vm.runInContext("CardGrid",context);
    assert.equal(boxes().length, 2);
    boxes()[0].props.onChange(true);
    grid().onSelect(grid().items[1]);
    assert(boxes().every(n => n.props.checked));
    state[2] = "R222";
    assert.equal(boxes().length,1);
    assert(boxes()[0].props.checked);
    for (const button of actions()) button.props.onClick();
    assert.deepEqual(triggers, ["PrepareBatchExport","DeleteSelectedBridges"].map(key =>
        ["BridgeBuilder", key, prefabId + "\nr222"]));
    toggle().props.onClick();
    assert(manager().some(n => n.type?.name === "ModelPreview"));
    toggle().props.onClick();
    assert(actions().every(n => n.props.disabled));
    console.log("PASS batch selection, checkboxes, filter retention, exact action payloads and reset");
}
bindings.PreviewKey = "Road\n\nstyle\nopposite";
bindings.PreviewLoading = true;
bindings.PreviewStatus = "Loading";
state = [];
assert(render('ModelPreview({ upperId: "Road", styleId: "style", ready: true })').some(n => n.props.className === "bb-spinner"));
bindings.PreviewLoading = false;
bindings.PreviewStatus = "Failed";
state = [];
const failedPreview = render('ModelPreview({ upperId: "Road", styleId: "style", ready: true })');
assert(!failedPreview.some(n => n.props.className === "bb-spinner"));
assert(!failedPreview.some(n => n.children.some(child => typeof child === "string" && child.length)));
bindings.PreviewImage = "data:image/png;base64,test";
state = [false, 0, [{key: bindings.PreviewKey, image: bindings.PreviewImage}, {key:"",image:""}], { width: 1024, height: 512 }, false, "1024x512", true];
const readyPreview = render('ModelPreview({ upperId: "Road", styleId: "style", ready: true })');
assert(readyPreview.some(n => n.type === "img" && n.props.alt === ""));
assert(!readyPreview.some(n => n.props.className === "bb-spinner"));
assert(!readyPreview.some(n => n.children.some(child => typeof child === "string" && child.length)));
console.log("PASS network/style/management filtering, selection retention, text-free preview and loading/failure state");

for (const double of [false, true]) {
    state = [double, "Road", double ? "Train" : "", "style", custom, true, "", true];
    const create = render('CreateView({ decks, styles, status: "" })');
    const toggle = create.find(n => n.type === "native-checkbox");
    assert.equal(!!toggle, double, "Direction option is only available with two decks");
    if (!double) continue;
    assert.equal(toggle.props.checked, true);
    toggle.props.onChange(false);
    const changed = render('CreateView({ decks, styles, status: "" })');
    assert.equal(changed.find(n => n.type === "native-checkbox").props.checked, false);
    assert.equal(changed.find(n => n.type?.name === "ModelPreview").props.lowerDeckOpposite, false);
    for (const label of ["Create", "Create and build"]) {
        triggers = [];
        changed.find(n => n.type === "button" && n.children.includes(label)).props.onClick();
        assert.equal(triggers[0][2].lowerDeckOpposite, false);
        assert.equal(triggers[0][2].lowerDeckId, "Train");
    }
    changed.find(n => n.props.className?.split(" ").includes("bb-direction-label")).props.onClick();
    assert.equal(render('CreateView({ decks, styles, status: "" })')
        .find(n => n.type === "native-checkbox").props.checked, true, "Clicking the label must also toggle the checkbox");
}
assert(uiSource.includes('[upperId, lowerId, styleId, prefabName, lowerDeckOpposite, ready, panelVisit, open]'));
console.log("PASS direction toggle, preview selection invalidation and immutable creation recipes");

// Optional Road Builder handoff must preserve both decks and the player's name.
context.savedDraft = null;
state = [true, "Road", "Train", "style", custom, true, "filter", false];
triggers = [];
const handoff = render('CreateView({ decks, styles, status: "", onSaveDraft: value => { savedDraft = value; } })');
const pickers = handoff.filter(n => n.type?.name === "NetworkPicker");
assert.equal(pickers.length, 2);
pickers[1].props.onOpenRoadBuilder();
assert.deepEqual(triggers[0], ["BridgeBuilder", "OpenRoadBuilder"]);
assert.equal(context.savedDraft.name, custom);
assert.equal(context.savedDraft.lowerId, "Train");
state = [];
const restored = render('CreateView({ decks, styles, status: "", draft: savedDraft })');
assert.equal(restored.find(n => n.type?.name === "ModelPreview").props.upperId, "Road");
assert.equal(restored.find(n => n.type?.name === "ModelPreview").props.lowerId, "Train");
assert.equal(restored.find(n => n.type === "native-checkbox").props.checked, false);
assert.equal(restored.find(n => n.type === "input").props.value, custom);
{
    const previousEffect = context.window.React.useEffect;
    context.window.React.useEffect = fn => fn();
    state = [];
    bindings.CatalogLoading = true;
    const draftView = () => render("CreateView({ decks, styles, draft: savedDraft })");
    draftView();
    bindings.CatalogLoading = false;
    draftView();
    assert.equal(draftView().find(n => n.type?.name === "ModelPreview").props.ready, true,
        "Valid Road Builder drafts must resume when the catalogue settles");
    for (const [deleted, index] of [["Road", 1], ["Train", 2]]) {
        state = []; triggers = [];
        bindings.CatalogLoading = true;
        const waiting = render('CreateView({ decks, styles, draft: savedDraft })');
        assert.equal(waiting.find(n => n.type?.name === "ModelPreview").props.ready, false);
        assert.equal(state[index], deleted, "A pending refresh must retain the handoff draft");
        bindings.CatalogLoading = false;
        context.remainingDecks = context.decks.filter(deck => deck.id !== deleted);
        const view = () => render('CreateView({ decks: remainingDecks, styles, draft: savedDraft })');
        view();
        assert.equal(state[index], "", "An unavailable deck ID must be dropped after refresh");
        const missing = view();
        assert.equal(missing.find(n => n.type?.name === "ModelPreview").props.ready, false);
        for (const button of missing.filter(n => n.type === "button").slice(-2)) {
            assert(button.props.disabled);
            button.props.onClick();
        }
        assert.equal(triggers.length, 0, "A missing network must not be submitted");
        assert.equal(missing.find(n => n.type === "input").props.value, custom);
    }
    context.window.React.useEffect = previousEffect;
}
state = [];
triggers = [];
const emptyPicker = render('NetworkPicker({ decks: [], title: "Networks", onOpenRoadBuilder: () => trigger("OpenRoadBuilder") })');
emptyPicker.find(n => n.props.className?.split(" ").includes("bb-custom-road")).props.onClick();
assert.deepEqual(triggers[0], ["BridgeBuilder", "OpenRoadBuilder"]);
console.log("PASS Road Builder entry with empty catalogue and single/double-deck draft handoff");

// Creating a bridge combines eligibility, search and native family while keeping the draft selection.
context.filterStyles = [
    {id:"first",name:"Alpine truss",family:"Lift",supportsSingle:true,supportsDouble:false},
    {id:"second",name:"Alpine arch",family:"Arch",supportsSingle:true,supportsDouble:true},
    {id:"third",name:"Port truss",family:"Lift",supportsSingle:true,supportsDouble:true}];
state=[false,"Road","","second",custom,true,"Alpine",true,"Lift"];
const shownStyles=()=>render('CreateView({ decks, styles:filterStyles, status:"" })').find(n=>n.type?.name==="CardGrid");
assert.deepEqual(Array.from(shownStyles().props.items,i=>i.id),["first"]);
assert.equal(shownStyles().props.selectedId,"second");
const familyFilter=()=>render('CreateView({ decks, styles:filterStyles, status:"" })').find(n=>n.type?.name==="FilterBox");
const familyIds=()=>Array.from(familyFilter().props.options,o=>o.id);
assert.deepEqual(familyIds(),["","Lift","Arch"],"selected family must not hide alternative families");
state[0]=true;
assert.deepEqual(familyIds(),["","Arch"]);
assert.equal(familyFilter().props.value,"","removed family immediately falls back to All");
assert.deepEqual(Array.from(shownStyles().props.items,i=>i.id),["second"]);
const oldEffect=context.window.React.useEffect;
context.window.React.useEffect=fn=>fn();familyFilter();context.window.React.useEffect=oldEffect;
assert.equal(state[8],"","fallback persisted after React effects");
state[0]=false;assert.equal(familyFilter().props.value,"","previous family does not silently reactivate");
state[6]="no matching style";assert.deepEqual(familyIds(),[""]);assert.equal(shownStyles().props.items.length,0);
state[6]="Alpine";state[0]=true;
context.filterStyles=context.filterStyles.filter(s=>s.family!=="Arch");
assert.deepEqual(familyIds(),[""],"double-deck arch absent until a matching style exists");
context.filterStyles.push({id:"second",name:"Alpine arch",family:"Arch",supportsSingle:true,supportsDouble:true});
assert.deepEqual(familyIds(),["","Arch"],"new double-deck arch appears without a menu change");
state[8]="Arch"; assert.deepEqual(Array.from(shownStyles().props.items,i=>i.id),["second"]);
state=[];activeTexts=Object.fromEntries([...entries].map(([key,row])=>[key,row[locales.indexOf("zh-HANS")]]));
bindings.CatalogLoading=false;
context.importedHighway={id:"builder-guid",name:"My highway",kind:"Road Builder",networkType:"Highway"};
const importedCard=render('CardGrid({items:[importedHighway],selectedId:"",onSelect:()=>{},emptyText:""})').find(n=>n.type?.name==="Card");
assert.equal(importedCard.props.subtitle,activeTexts.TypeHighway);
console.log("PASS combined bridge family, search, deck mode and Road Builder native road category");

// Exercise production marquee timing without a browser layout substitute.
const cardFrames=new Map(), cardEvents=new Map();let nextFrame=0;
context.requestAnimationFrame=fn=>{cardFrames.set(++nextFrame,fn);return nextFrame;};
context.cancelAnimationFrame=id=>cardFrames.delete(id);
context.window.addEventListener=(event,fn)=>cardEvents.set(event,fn);
context.window.removeEventListener=event=>cardEvents.delete(event);
function cardTick(time){const pending=[...cardFrames.values()];cardFrames.clear();pending.forEach(fn=>fn(time));}
const masks=new Set();let available=100,nameWidth=300;
const view={get clientWidth(){return available/0.84;},classList:{toggle:(k,on)=>on?masks.add(k):masks.delete(k),remove:(...keys)=>keys.forEach(k=>masks.delete(k))}};
const area={style:{},get clientWidth(){return available;}};
const text={style:{},parentElement:area,get offsetWidth(){return nameWidth;},get scrollWidth(){return nameWidth;},offsetHeight:20};
const bindName=vm.runInContext("bindCardName",context);
const offset=()=>-parseFloat((text.style.transform||"").slice(11))||0;
let stop=bindName(view,text,false);
assert.equal(cardFrames.size,0);assert.equal(cardEvents.size,0);assert.equal(text.style.transform,"");assert.deepEqual(area.style,{});
stop();stop=bindName(view,text,true);cardTick(0);
let last=0;
for(let now=100;now<=2000;now+=100){cardEvents.get("resize")();cardTick(now);assert(offset()>last);last=offset();}
const travel=200,leg=1000*travel/23;
cardTick(leg);assert.equal(offset(),travel);
cardTick(leg+2999);assert.equal(offset(),travel);
cardTick(3000+1.5*leg);assert(Math.abs(offset()-travel/2)<.01);
cardTick(2*leg+5999);assert.equal(offset(),0);
stop();assert.equal(cardFrames.size,0);assert.equal(cardEvents.size,0);assert.equal(text.style.transform,"");assert.equal(masks.size,0);
// Missing initial layout and absent ResizeObserver: bounded settlement observes
// a late font, but a fitting active name does not leave a permanent polling loop.
available=0;nameWidth=0;stop=bindName(view,text,true);cardTick(0);cardTick(16);
available=100;nameWidth=300;cardTick(32);cardTick(48);cardTick(64);assert(offset()>0);
stop();available=100;nameWidth=90;stop=bindName(view,text,true);
for(let t=0;t<20;t++)cardTick(t*16);
assert.equal(cardFrames.size,0);assert.equal(text.style.transform,"");assert.deepEqual(area.style,{});
stop();nameWidth=300;stop=bindName(view,text,false);
assert.equal(text.style.transform,"");assert.equal(cardFrames.size,0);assert.deepEqual(area.style,{});stop();
console.log("PASS CSS-owned static title baseline; active endpoint timing, unchanged refresh, late layout, bounded retry and cleanup");
