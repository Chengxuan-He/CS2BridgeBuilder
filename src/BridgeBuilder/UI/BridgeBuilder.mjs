/*!
 * Cities: Skylines II UI Module
 * Id: BridgeBuilder
 * Author: BridgeBuilder
 * Version: 26.12.24
 * Dependencies:
 */
const React = window.React;
const ui = window["cs2/ui"];
const api = window["cs2/api"];
const modding = window["cs2/modding"];
const NativeTransitionCoordinator = modding.getModule("game-ui/common/animations/transition-coordinator.tsx", "TransitionCoordinator");
const NativeClassNameTransition = modding.getModule("game-ui/common/animations/class-name-transition.tsx", "ClassNameTransition");
const nativePanelTransition = modding.getModule("game-ui/common/panel/themes/panel-transition.module.scss", "classes");
const nativePanelTheme = modding.getModule("game-ui/common/panel/panel.module.scss", "classes");
const NativePickerBackdrop = modding.getModule("game-ui/common/panel/panel-backdrop.tsx", "PanelBackdrop");
const NativePickerFocusRoot = modding.getModule("game-ui/common/focus/focus-root.tsx", "FocusRoot");
const NativePickerNavigation = modding.getModule("game-ui/common/focus/auto-navigation-scope.tsx", "AutoNavigationScope");
const NativePickerBack = modding.getModule("game-ui/common/input-events/input-action-consumer.tsx", "BackConsumer");
const nativePickerTheme = modding.getModule("game-ui/menu/widgets/directory-picker/bound-directory-picker.module.scss", "classes");
const NativeWidgetList = modding.getModule("game-ui/editor/widgets/editor-widget-renderer.tsx", "EditorWidgetListRenderer");
const NativeDirectoryTitleContext = modding.getModule("game-ui/menu/widgets/directory-picker/bound-directory-picker.tsx", "DirectoryPickerDialogContext");
const NativeTextInput = modding.getModule("game-ui/common/input/text/text-input.tsx", "TextInput");
const NativeCheckbox = modding.getModule("game-ui/common/input/toggle/checkbox/checkbox.tsx", "Checkbox");
const inputTheme = modding.getModule("game-ui/editor/widgets/item/editor-item.module.scss", "classes");
const textInputProps = { multiline: 1, type: "text", focusKey: window["cs2/input"].FOCUS_DISABLED,
    className: `${inputTheme.input} bb-text-input` };
const MOD = "BridgeBuilder";
const scrollSensitivityBinding = api.bindValue("input", "scrollSensitivity", 1);
const NativeUpdateDialog = modding.getModule("game-ui/common/panel/dialog/dialog.tsx", "Dialog");
const noticeBaseTheme = modding.getModule("game-ui/common/panel/themes/dark-opaque.module.scss", "classes");
const noticeTheme = {
    ...noticeBaseTheme,
    panel: `${nativePanelTheme.panel || ""} bb-news-panel`,
    content: `${noticeBaseTheme.content || ""} bb-news-content`
};
const updateVersionBinding = api.bindValue(MOD, "UpdateNoticeVersion", "");
const exportSuccessPathBinding = api.bindValue(MOD, "ExportSuccessPath", "");
const exportBrowserBinding = api.bindValue("BridgeBuilderExportBrowser", "children", []);
const exportBrowserOpenBinding = api.bindValue(MOD, "ExportBrowserOpen", false);
const exportFolderBinding = api.bindValue(MOD, "ExportFolder", "");
const exportPathBinding = api.bindValue(MOD, "ExportPath", "");
const exportBusyBinding = api.bindValue(MOD, "ExportBusy", false);

const titleBinding = api.bindValue(MOD, "Title", "BridgeBuilder");
const panelVisitBinding = api.bindValue(MOD, "PanelVisit", "");
const panelOpenBinding = api.bindValue(MOD, "PanelOpen", false);
const decksBinding = api.bindValue(MOD, "Decks", []);
const stylesBinding = api.bindValue(MOD, "Styles", []);
const bridgesBinding = api.bindValue(MOD, "Bridges", []);
const renameFailureBinding = api.bindValue(MOD, "RenameFailure", {});
const catalogLoadingBinding = api.bindValue(MOD, "CatalogLoading", true);
const previewReadyBinding = api.bindValue(MOD, "PreviewReadyToken", "");
const detailTokenBinding = api.bindValue(MOD, "PreviewDetailToken", "");
const previewModelBinding = api.bindValue(MOD, "PreviewModel", "");
const previewRotationBinding = api.bindValue(MOD, "PreviewRotation", [0,0,0,1]);
const previewCameraStateBinding = api.bindValue(MOD, "PreviewCameraState", "parallel");
const detailImageBinding = api.bindValue(MOD, "PreviewDetailImage", "");
const previewImageBinding = api.bindValue(MOD, "PreviewImage", "");
const previewStatusBinding = api.bindValue(MOD, "PreviewStatus", "");
const previewKeyBinding = api.bindValue(MOD, "PreviewKey", "");
const previewLoadingBinding = api.bindValue(MOD, "PreviewLoading", false);

// English fallback is kept in sync with RuntimeUiText by the localization check.
const defaultText = {
    "OK": "OK",
    "UpdateNoticeTitle": "What’s new",
    "UpdateBxpHeading": "Bridge Expansion Pack migration",
    "UpdateBxpText": "If you still use Bridge Expansion Pack, please switch to Bridge Expansion Pack Updated. The original pack is still supported. Some bridge styles require DLC.",
    "UpdateWaterfrontHeading": "Piers, quays and dams",
    "UpdateWaterfrontText": "Bridge Builder can now generate piers, quays and dams. Filter bridge styles by “{0}”, “{1}” or “{2}”.",
    "UpdatePreviewHeading": "Bridge preview",
    "UpdatePreviewText": "Click the bridge preview to inspect the deck, piers and attachments up close. Drag with the middle mouse button to rotate. Use the arrow keys to pan or click the cube in the upper right to change views.",
    "Cancel": "Cancel",
    "Export": "Export",
    "OpenExportDirectory": "Open folder",
    "ExportSuccess": "Bridge exported to:\n{0}",
    "BrowseDirectory": "Choose folder…",
    "ExportTab": "Export bridge",
    "ExportFolder": "Top-level folder name",
    "ExportFolderInvalid": "Enter a folder name of 1\u2013255 characters. Do not use control characters, < > : \" / \\ | ? *, reserved device names, or a trailing space or period.",
    "ExportPath": "Save location and filename",
    "ExportBusy": "Exporting…",

    "CustomRoad": "+ Custom road",
    "Scanning": "Reading networks and bridge prototypes…",
    "SameDirection": "Same direction",
    "OppositeDirection": "Opposite directions",
    "LowerDeckOpposite": "Opposite directions on upper and lower decks",
    "SearchPlaceholder": "Search...",
    "CubeFront": "Front", "CubeBack": "Back", "CubeLeft": "Left", "CubeRight": "Right",
    "CubeTop": "Top", "CubeBottom": "Bottom",
    "PreviewTitle": "Preview - {0}",
    "PreviewAlt": "Isometric 3D model of the generated bridge",
    "PreviewSelect": "Select a road or track and a bridge style for a 3D preview",
    "PreviewImageFailed": "Preview image failed to load. Select the bridge style again.",
    "PreviewDisplaying": "Displaying preview…",
    "PreviewPreparing": "Preparing temporary bridge model…",
    "Bridge": "Bridge",
    "Network": "Network",
    "UpperPicker": "Upper road or track",
    "NetworkPicker": "Road or track selection",
    "NoNetworks": "No roads or tracks available",
    "LowerPicker": "Lower road or track",
    "NoLowerNetworks": "No lower networks available",
    "SingleDeck": "Single deck",
    "DoubleDeck": "Double deck",
    "NoStyles": "No bridge prototypes available",
    "DisplayName": "Bridge name",
    "Create": "Create",
    "CreateBuild": "Create and build",
    "DoubleBridge": "Double-deck bridge",
    "SingleBridge": "Single-deck bridge",
    "NoBridges": "No bridges created yet",
    "PrefabId": "Prefab unique identifier",
    "RenameNote": "Renaming changes only the display name; the UUID and bridge structure stay unchanged.",
    "Build": "Build",
    "Rename": "Rename",
    "Delete": "Delete",
    "SelectBridge": "Select a created bridge",
    "CreateTab": "Create bridge",
    "ManageTab": "Manage bridges",
    "BatchSelect": "Multi-select",
    "BatchCount": "{0} selected",
    "BatchExport": "Export selected",
    "BatchDelete": "Delete selected",
    "Refresh": "Refresh",
    "Close": "Close",
    "SearchNetworks": "Search roads or tracks…",
    "SearchStyles": "Search bridge styles…",
    "SearchBridges": "Search bridges by name…",
    "AllBridgeTypes": "All bridge types",
    "FamilySuspension": "Suspension bridges",
    "FamilyCableStayed": "Cable-stayed bridges",
    "FamilyArch": "Arch bridges",
    "FamilyViaduct": "Viaducts",
    "FamilyCovered": "Covered bridges",
    "FamilyBascule": "Bascule bridges",
    "FamilyQuay": "Quays",
    "FamilyPier": "Piers",
    "FamilyDam": "Dams",
    "FamilyLift": "Lift bridges",
    "AllTypes": "All network types",
    "TypeRoad": "Roads",
    "TypeHighway": "Highways",
    "TypePublicTransport": "Public transport roads",
    "TypePedestrian": "Pedestrian paths",
    "TypeTrain": "Railways",
    "TypeSubway": "Subway tracks",
    "TypeTram": "Tram tracks",
    "NoMatches": "No matching results",
    "AllModes": "Single and double deck",
    "AllStatuses": "All availability",
    "Available": "Available",
    "Unavailable": "Unavailable",
    "AllStyles": "All bridge styles"
};
const textsBinding = api.bindValue(MOD, "Texts", defaultText);
function useText() {
    const text = api.useValue(textsBinding) || defaultText;
    return key => text[key] || defaultText[key] || "";
}

const trigger = (name, ...args) => api.trigger(MOD, name, ...args);
// Style only Bridge Builder's own DOM buttons. Native fields, pickers and
// toolbars keep the game's button dimensions, interaction states and themes.
const h = (type, props, ...children) => React.createElement(type, type === "button"
    ? { ...props, className: `bb-button ${props?.className || ""}` } : props, ...children);
const fallbackIcon = "coui://bridgebuilderui/BridgeBuilder.svg";

// Cohtml needs the game's scrollbar, not only browser overflow styling.
function ScrollArea({ className = "", style, children, filterKey }) {
    const viewport = React.useRef(null);
    const sensitivity = api.useValue(scrollSensitivityBinding);
    React.useEffect(() => {
        if (viewport.current) viewport.current.scrollTop = 0;
    }, [filterKey]);
    React.useEffect(() => {
        const element = viewport.current;
        if (!element) return;
        // Native Scrollable applies one delta * sensitivity and refreshes its thumb.
        // Add one identical delta before that handler, only inside our own lists.
        const extraWheelStep = event => { element.scrollTop += event.deltaY * sensitivity; };
        element.addEventListener("wheel", extraWheelStep, true);
        return () => element.removeEventListener("wheel", extraWheelStep, true);
    }, [sensitivity]);
    return h("div", { className: `bb-scroll-slot ${className}`, style },
        h(ui.Scrollable, { ref: viewport, className: "bb-scroll", vertical: true,
            horizontal: false, trackVisibility: "reserve" }, children));
}

// Measure the same glyph run the player sees, including custom names and the current locale.
function bindCardName(view, text, active) {
    let frame = 0, settleFrame = 0, disposed = false, started = null, travel = 0, leg = 0;
    let measuredWidth = -1, measuredTextWidth = -1, measuredTextHeight = -1;
    const pause = 3000;
    const position = x => {
        text.style.transform = x ? `translateX(-${x}px)` : "";
        view.classList.toggle("bb-fade-left", x > 0.5);
        view.classList.toggle("bb-fade-right", travel - x > 0.5);
    };
    const clear = () => {
        text.style.transform = "";
        view.classList.remove("bb-fade-left");
        view.classList.remove("bb-fade-right");
        view.classList.remove("bb-name-overflow");
    };
    clear();
    // Static placement is entirely CSS-owned, including newly inserted items and
    // late fonts. A non-active card never measures or writes a text position.
    if (!active) return clear;
    const measure = () => {
        // The viewport owns the clipping width. Do not infer it from a
        // flex/inline text ancestor which may grow to the text width in Cohtml.
        const width = view.clientWidth * 0.84;
        const textWidth = Math.max(text.offsetWidth, text.scrollWidth), textHeight = text.offsetHeight;
        if (width === measuredWidth && textWidth === measuredTextWidth && textHeight === measuredTextHeight) return;
        measuredWidth = width;
        measuredTextWidth = textWidth;
        measuredTextHeight = textHeight;
        travel = width > 0 && textWidth > 0 ? Math.max(0, textWidth - width) : 0;
        leg = Math.max(700, 1000 * travel / Math.max(1, textHeight * 1.15));
        started = null;
        position(0);
    };
    const animate = now => {
        frame = 0;
        measure();
        if (started === null) started = now;
        if (travel) {
            const phase = (now - started) % (2 * (pause + leg));
            const distance = phase < leg ? phase / leg : phase < leg + pause ? 1 :
                phase < 2 * leg + pause ? 1 - (phase - leg - pause) / leg : 0;
            position(travel * distance);
        }
        if (travel) frame = requestAnimationFrame(animate);
    };
    const refresh = () => {
        if (disposed) return;
        measure();
        if (travel && !frame) frame = requestAnimationFrame(animate);
    };
    const observer = typeof window.ResizeObserver === "function" ? new window.ResizeObserver(refresh) : null;
    observer?.observe(view);
    observer?.observe(text);
    window.addEventListener("resize", refresh);
    const fonts = window.document?.fonts;
    fonts?.addEventListener?.("loadingdone", refresh);
    fonts?.ready?.then(refresh);
    // Cohtml can defer the inserted text's first layout. Retry a bounded number
    // of frames; static titles never need a polling loop to remain readable.
    let settling = 8;
    const settle = () => {
        settleFrame = 0;
        refresh();
        if (--settling > 0) settleFrame = requestAnimationFrame(settle);
    };
    refresh();
    settleFrame = requestAnimationFrame(settle);
    return () => {
        disposed = true;
        if (frame) cancelAnimationFrame(frame);
        if (settleFrame) cancelAnimationFrame(settleFrame);
        observer?.disconnect();
        window.removeEventListener("resize", refresh);
        fonts?.removeEventListener?.("loadingdone", refresh);
        clear();
    };
}

function CardIcon({ source, ratio }) {
    const [failed, setFailed] = React.useState(false);
    const valid = !failed && source && ratio > 0;
    const src = valid ? source : fallbackIcon;
    return h("img", { key: src, src, alt: "", style: { height: "62rem", width: `${62 * (valid ? ratio : 1)}rem` },
        onError: () => setFailed(true) });
}

function Card({ item, selected, onSelect, subtitle }) {
    const viewport = React.useRef(null), title = React.useRef(null);
    const [hovered, setHovered] = React.useState(false);
    const active = hovered || selected;
    // Newly inserted cards must get their text baseline before the first paint.
    React.useLayoutEffect(() => {
        if (viewport.current && title.current) return bindCardName(viewport.current, title.current, active);
    }, [item.name, active]);
    return h("button", {
        className: `bb-card${selected ? " bb-selected" : ""}`,
        onMouseEnter: () => setHovered(true),
        onMouseLeave: () => setHovered(false),
        onClick: () => onSelect(item),
        type: "button",
        title: subtitle ? `${item.name}\n${subtitle}` : item.name,
        "aria-pressed": selected
    },
    h(CardIcon, { key: item.icon || fallbackIcon, source: item.icon, ratio: item.iconRatio }),
    h("span", { ref: viewport, className: "bb-card-name" },
        h("span", { className: "bb-card-name-area" },
            h("span", { ref: title, className: "bb-card-name-run" }, item.name))),
    subtitle ? h("small", { title: subtitle }, subtitle) : null);
}

function sizeCardGrid(grid) {
    // Read the engine-resolved CSS unit instead of interpreting computed font
    // size strings. Keep all placement in the same local pixel coordinates.
    const marker = grid.querySelector(".bb-grid-measure");
    const gap = marker.offsetWidth;
    const rowGap = marker.offsetHeight;
    const slotWidth = Math.max(0, Math.floor(grid.clientWidth / 3));
    const margin = gap / 2;
    const width = Math.max(0, slotWidth - 2 * margin);
    const cells = Array.from(grid.children).filter(cell => cell.classList.contains("bb-card-cell"));
    let rowHeight = 0;
    for (const cell of cells) {
        if (cell.style.width !== `${slotWidth}px`) grid.style.visibility = "hidden";
        cell.style.width = `${slotWidth}px`;
        const button = cell.firstElementChild;
        if (!button) continue;
        button.style.width = `${width}px`;
        button.style.marginLeft = `${margin}px`;
        button.style.marginRight = `${margin}px`;
        const viewport = button.querySelector(".bb-card-name");
        viewport.style.width = `${width}px`;
        const area = viewport.firstElementChild;
        area.style.width = `${width * .84}px`;
        area.style.marginLeft = `${width * .08}px`;
        area.style.marginRight = "0px";
        rowHeight = Math.max(rowHeight, button.offsetHeight);
    }
    cells.forEach((cell, index) => {
        cell.style.left = `${index % 3 * slotWidth}px`;
        cell.style.top = `${Math.floor(index / 3) * (rowHeight + rowGap)}px`;
        cell.style.height = `${rowHeight}px`;
    });
    grid.style.height = `${Math.ceil(cells.length / 3) * (rowHeight + rowGap)}px`;
    // Readiness is a UI layout phase: native layout may trail style writes.
    return width > 0 && cells.every((cell, index) =>
        Math.abs(cell.offsetLeft - index % 3 * slotWidth) <= 1 &&
        Math.abs(cell.offsetWidth - slotWidth) <= 1 &&
        (!cell.firstElementChild || (Math.abs(cell.firstElementChild.offsetWidth - width) <= 1 &&
            Math.abs(cell.firstElementChild.offsetLeft - margin) <= 1)));
}

function CardGrid({ items, selectedId, checked, onSelect, emptyText }) {
    const gridRef = React.useRef(null);
    const scheduleLayout = React.useRef(null);
    React.useLayoutEffect(() => { scheduleLayout.current?.(); });
    React.useLayoutEffect(() => {
        const grid = gridRef.current;
        if (!grid) return;
        let frame = 0, settling = 0, stable = 0;
        const settle = () => {
            if (sizeCardGrid(grid)) stable++; else stable = 0;
            if (stable >= 2) grid.style.visibility = "visible";
            else if (--settling > 0) frame = requestAnimationFrame(settle);
        };
        const schedule = () => {
            cancelAnimationFrame(frame); settling = 8; stable = 0;
            sizeCardGrid(grid); frame = requestAnimationFrame(settle);
        };
        scheduleLayout.current = schedule;
        const observer = typeof window.ResizeObserver === "function" ? new window.ResizeObserver(schedule) : null;
        observer?.observe(grid); observer?.observe(grid.querySelector(".bb-grid-measure"));
        window.addEventListener("resize", schedule); schedule();
        return () => { scheduleLayout.current = null; cancelAnimationFrame(frame); observer?.disconnect(); window.removeEventListener("resize", schedule); };
    }, [!!items.length]);
    const loading = api.useValue(catalogLoadingBinding);
    const t = useText();
    // Only a cold catalogue replaces content with a spinner. A background refresh
    // retains the current binding; genuine empty/filter/delete results remain empty.
    const published = React.useRef(false);
    if (!loading || items.length) published.current = true;
    if (!published.current) return h("div", { className: "bb-list-loading", role: "status", "aria-label": t("Scanning"), "aria-busy": true },
        h("div", { className: "bb-spinner", "aria-hidden": true }));
    if (!items.length) return h("div", { className: "bb-empty" }, emptyText);
    // Stable sibling keys preserve card/image/focus across row changes. Native
    // virtual lists also place cells explicitly rather than relying on flex gaps.
    const cells = [h("div", { className: "bb-grid-measure", key: "measure", "aria-hidden": true })];
    for (let index = 0; index < Math.ceil(items.length / 3) * 3; index++) {
        const item = items[index];
        cells.push(h("div", { className: "bb-card-cell", key: item ? `item:${item.id || item.prefabName}` : `empty:${index}`,
            "aria-hidden": item ? undefined : true }, item ?
            h(Card, { item, selected: checked ? checked.has(item.id) : (item.id || item.prefabName) === selectedId,
                onSelect, subtitle: item.networkType ? t("Type" + item.networkType) : item.source || "" }) : null,
            item && checked ? h("div", { className: "bb-card-check" },
                h(NativeCheckbox, { checked: checked.has(item.id), debugName: item.name,
                    "aria-label": item.name, onChange: () => onSelect(item) })) : null));
    }
    return h("div", { ref: gridRef, className: "bb-grid", "aria-busy": loading }, cells);
}

function matchesSearch(query, ...values) {
    const terms = query.trim().toLocaleLowerCase().split(/\s+/).filter(Boolean);
    const text = values.filter(Boolean).join(" ").toLocaleLowerCase();
    return terms.every(term => text.includes(term));
}

function SearchBox({ value, onChange, label }) {
    const t = useText();
    return h("div", { className: "bb-search" },
        h("span", { className: "bb-field-icon bb-search-icon", "aria-hidden": true }),
        h(NativeTextInput, { ...textInputProps, value, placeholder: t("SearchPlaceholder"), "aria-label": label,
        onChange: event => onChange(event.target.value),
        onKeyDown: event => { if (event.key === "Escape") { onChange(""); event.stopPropagation(); } } }));
}

// Cohtml-compatible dropdown: native HTML select popups are not used by the game.
const dropdownRowRem = 36;
const dropdownMaxRows = 7;

function FilterBox({ value, onChange, options, label }) {
    const [open, setOpen] = React.useState(false);
    const popup = React.useRef(null);
    React.useLayoutEffect(() => {
        const element = popup.current;
        if (!open || !element) return;
        const place = () => {
            element.style.top = "100%";
            const box = element.getBoundingClientRect();
            const trigger = element.parentElement.getBoundingClientRect();
            const scale = element.offsetHeight ? box.height / element.offsetHeight : 1;
            if (box.bottom > window.innerHeight) {
                const top = trigger.top >= box.height ? trigger.top - box.height :
                    Math.max(0, window.innerHeight - box.height);
                element.style.top = `${(top - trigger.top) / scale}px`;
            }
        };
        place();
        window.addEventListener("resize", place);
        const observer = typeof window.ResizeObserver === "function" ? new window.ResizeObserver(place) : null;
        observer?.observe(element);
        return () => { window.removeEventListener("resize", place); observer?.disconnect(); };
    }, [open, options.length]);
    let menu = null;
    if (open) {
        const list = h("div", { role: "listbox", "aria-label": label }, options.map(option => h("button", {
            key: option.id, type: "button", role: "option", title: option.name, "aria-selected": value === option.id,
            className: value === option.id ? "bb-active" : "", style: { height: `${dropdownRowRem}rem` },
            onClick: () => { onChange(option.id); setOpen(false); }
        }, option.name)));
        menu = h("div", { ref: popup, className: "bb-filter-menu" }, options.length <= dropdownMaxRows ? list :
            h(ScrollArea, { className: "bb-dropdown-viewport", style: { height: `${dropdownMaxRows * dropdownRowRem}rem` } }, list));
    }
    return h("div", { className: "bb-filter", onBlur: event => {
        if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false);
    }, onKeyDown: event => { if (event.key === "Escape") { setOpen(false); event.stopPropagation(); } } },
        h("button", { type: "button", "aria-label": label, "aria-haspopup": "listbox", "aria-expanded": open,
            onClick: () => setOpen(!open) },
            h("span", { className: "bb-field-icon bb-filter-icon", "aria-hidden": true }),
            h("span", { className: "bb-field-icon bb-filter-arrow", "aria-hidden": true }),
            h("span", { className: "bb-filter-label" }, options.find(option => option.id === value)?.name || label)),
        menu);
}

function NetworkPicker({ decks, selectedId, onSelect, title, onOpenRoadBuilder }) {
    const t = useText();
    const [query, setQuery] = React.useState("");
    const [type, setType] = React.useState("");
    const options = [{ id: "", name: t("AllTypes") },
        ...["Road", "Highway", "PublicTransport", "Pedestrian", "Train", "Subway", "Tram"]
            .map(id => ({ id, name: t(`Type${id}`) }))];
    const filtered = decks.filter(deck => (!type || deck.networkType === type) &&
        matchesSearch(query, deck.name, deck.id));
    return h("section", { className: "bb-network-picker" },
        h("div", { className: "bb-network-heading" }, h("h2", null, title),
            h("button", { type: "button", className: "bb-custom-road", onClick: onOpenRoadBuilder,
                title: "Road Builder", "aria-label": t("CustomRoad") }, t("CustomRoad"))),
        h("div", { className: "bb-filters" },
            h(SearchBox, { value: query, onChange: setQuery, label: t("SearchNetworks") }),
            h(FilterBox, { value: type, onChange: setType, options, label: t("AllTypes") })),
        h(ScrollArea, { filterKey: `${query}\n${type}` }, h(CardGrid, { items: filtered, selectedId, onSelect,
            emptyText: t(decks.length ? "NoMatches" : "NoNetworks") })));
}

const mainAspect = 2;
const detailAspect = 16 / 9;

function physicalPreviewSize(rect) {
    if (!rect || !(rect.width > 0 && rect.height > 0)) return "";
    const ratio = window.devicePixelRatio || 1;
    const pixels = size => Math.max(1, Math.round(size * ratio));
    return pixels(rect.width) + "x" + pixels(rect.height);
}

function ModelPreview({ bridgeName = "", upperId = "", lowerId = "", styleId = "", prefabName = "", lowerDeckOpposite = true, ready }) {
    const t = useText();
    const open = api.useValue(panelOpenBinding);
    const panelVisit = api.useValue(panelVisitBinding);
    const image = api.useValue(previewImageBinding);
    const token = api.useValue(previewReadyBinding);
    const status = api.useValue(previewStatusBinding);
    const loading = api.useValue(previewLoadingBinding);
    const resultKey = api.useValue(previewKeyBinding);
    const [imageError, setImageError] = React.useState("");
    const [front, setFront] = React.useState(0);
    const [frames, setFrames] = React.useState([{ key: "", image: "" }, { key: "", image: "" }]);
    const pendingFrame = React.useRef(null);
    const nextFrameId = React.useRef(0);
    const [imageSize, setImageSize] = React.useState({ width: 0, height: 0 });
    const frameRef = React.useRef(null);
    const [overFrame, setOverFrame] = React.useState(false);
    const [physicalSize, setPhysicalSize] = React.useState("");
    const [viewportReady, setViewportReady] = React.useState(false);
    React.useEffect(() => {
        let frame = null, previous = "", remaining = 0;
        const measure = () => {
            const element = frameRef.current;
            const rect = element?.getBoundingClientRect();
            setPhysicalSize(physicalPreviewSize(rect));
            if (!(rect?.width > 0)) return;
            const width = rect.width;
            // Cohtml resolves absolute percentage heights against the content
            // box, not the padding box. Give both frame and image a REAL height;
            // do not reserve space with height:0 + padding-top and a 100% image.
            setImageSize(previous => previous.width === width ? previous :
                { width, height: width / mainAspect });
            const geometry = [element.offsetLeft, element.offsetTop, element.offsetWidth, element.offsetHeight].join("/");
            if (geometry === previous && element.offsetHeight > 0) setViewportReady(true);
            previous = geometry;
        };
        const scheduleMeasure = () => {
            if (frame !== null) cancelAnimationFrame(frame);
            remaining = 8; previous = "";
            const settle = () => {
                measure();
                frame = --remaining > 0 ? requestAnimationFrame(settle) : null;
            };
            frame = requestAnimationFrame(settle);
        };
        const observer = typeof window.ResizeObserver === "function"
            ? new window.ResizeObserver(scheduleMeasure) : null;
        if (observer && frameRef.current) observer.observe(frameRef.current);
        window.addEventListener("resize", scheduleMeasure);
        scheduleMeasure();
        return () => {
            if (frame !== null) cancelAnimationFrame(frame);
            window.removeEventListener("resize", scheduleMeasure);
            observer?.disconnect();
        };
    }, [ready]);
    React.useEffect(() => {
        if (!open || !physicalSize) return;
        const timer = setTimeout(() => trigger("PreviewViewport", "", physicalSize), 150);
        return () => clearTimeout(timer);
    }, [physicalSize, open]);
    const key = prefabName ? `existing\n${prefabName}` : `${upperId}\n${lowerId}\n${styleId}\n${lowerDeckOpposite ? "opposite" : "same"}`;
    React.useEffect(() => {
        // Publish selection/palette immediately. The backend owns asynchronous
        // geometry; measured viewport updates can resize its retained renderer.
        if (!open || !panelVisit) return;
        trigger("ClearPreview", panelVisit);
        if (ready) prefabName
            ? trigger("PreviewExistingBridge", prefabName)
            : trigger("PreviewBridge", { upperDeckId: upperId, lowerDeckId: lowerId, styleId,
                displayName: "", lowerDeckOpposite, appearance: "" });
        return () => {
            trigger("ClearPreview", panelVisit);
        };
    }, [upperId, lowerId, styleId, prefabName, lowerDeckOpposite, ready, panelVisit, open]);
    const selectionRef = React.useRef(key);
    selectionRef.current = key;
    const current = ready && resultKey === key;
    const imageReady = ready && frames[front].key === key && !!frames[front].image && imageSize.width > 0 && viewportReady;
    React.useLayoutEffect(() => {
        // A reset can return to the displayed image before the intermediate
        // binding finishes. Keep the displayed node and revoke that old callback.
        if (current && frames[front].key === key && frames[front].image === image)
            pendingFrame.current = null;
    }, [current, key, image, front, frames]);
    React.useEffect(() => {
        pendingFrame.current = null;
        setFrames([{ key: "", image: "" }, { key: "", image: "" }]);
    }, [key, token]);
    React.useEffect(() => setImageError(""), [image, key]);
    React.useEffect(() => {
        if (!current || !image || image === imageError || pendingFrame.current !== null ||
            (frames[front].key === key && frames[front].image === image)) return;
        const back = 1 - front;
        // Cohtml updates stable live URLs in place. A replacement texture needs
        // its own binding event before it can become the visible front.
        const frame = { key, token, image, id: ++nextFrameId.current };
        pendingFrame.current = frame;
        setFrames(previous => previous.map((value, index) => index === back ? frame : value));
    }, [image, current, key, token, front, frames, imageError]);
    // No text (including a broken image's alt text) is drawn in the frame.
    // Failures stop the spinner; error dialogs and logging are handled by the backend.
    const failure = !current ? "" : imageError && imageError === image ? t("PreviewImageFailed") : !loading && !image ? status : "";
    const spinning = open && ready && !failure && !imageReady;
    const clickable = open && current && imageReady && !loading && !failure && !!token && frames[front].token === token;
    return h("div", { className: "bb-preview bb-model-preview" },
        h("div", { className: "bb-preview-image", ref: frameRef,
            onMouseEnter: () => setOverFrame(true),
            onMouseMove: () => { if (!overFrame) setOverFrame(true); },
            onMouseLeave: () => setOverFrame(false),
            onClick: clickable ? () => {
                const { left, top, width, height } = frameRef.current.getBoundingClientRect();
                previewEntry = { token, bridgeName, rect: width > 0 && height > 0 ? { left, top, width, height } : null };
                const anchor = frameRef.current.ownerDocument.querySelector(".bb-detail-anchor");
                const size = anchor ? physicalPreviewSize(detailBounds(anchor.getBoundingClientRect())) : "";
                previewEntry.size = size;
                setOverFrame(false);
                trigger("EnterPreview", key, size ? token + "|" + size : token);
            } : undefined,
            "aria-label": t("PreviewAlt"), "aria-busy": spinning,
            style: imageSize.width > 0 ? { cursor: clickable ? "pointer" : "default", height: `${imageSize.height}px` } : undefined },
            frames.map((frame, index) => frame.image && frame.key === key && imageSize.width > 0 ? h("img", {
                key: frame.id, src: frame.image, width: 1024, height: 512, alt: "",
                style: { width: `${imageSize.width}px`, height: `${imageSize.height}px`,
                    position: "absolute", top: 0, left: 0, opacity: imageReady && index === front ? 1 : 0 },
                onLoad: () => {
                    if (selectionRef.current !== frame.key || pendingFrame.current !== frame) return;
                    pendingFrame.current = null; setFront(index);
                },
                onError: () => {
                    if (selectionRef.current !== frame.key || pendingFrame.current !== frame) return;
                    pendingFrame.current = null; setImageError(frame.image);
                    trigger("PreviewImageFailed", frame.key, frame.image);
                } }) : null),
            clickable ? h("div", { className: "bb-preview-highlight" + (overFrame ? " bb-highlight-on" : ""), "aria-hidden": true }) : null,
            spinning ? h("div", { className: "bb-preview-loading", role: "status", "aria-label": t("PreviewDisplaying") },
                h("div", { className: "bb-spinner", "aria-hidden": true })) : null));
}

const NativeColorField = modding.getModule("game-ui/common/input/color-picker/color-field/color-field.tsx", "ColorCustomizeField");
const NativeAppearanceSection = modding.getModule("game-ui/game/components/selected-info-panel/shared-components/info-section/info-section-foldout.tsx", "InfoSectionFoldout");
const NativeAppearanceRow = modding.getModule("game-ui/game/components/selected-info-panel/shared-components/info-row/info-row.tsx", "InfoRow");
const NativeAppearanceButton = modding.getModule("game-ui/common/input/button/icon-button.tsx", "IconButton");
const NativeAppearanceFocusDisabled = modding.getModule("game-ui/common/focus/focus-disabled.tsx", "FocusDisabled");
const NativeAppearanceLabeledButton = modding.getModule("game-ui/common/input/button/labeled-icon-button.tsx", "LabeledIconButton");
const NativeAppearanceTooltip = modding.getModule("game-ui/common/tooltip/tooltip.tsx", "Tooltip");
const nativeAppearanceTheme = modding.getModule("game-ui/game/components/selected-info-panel/selected-info-sections/visual-customize-section/visual-customize-section.module.scss", "classes");
const appearanceBinding = api.bindValue(MOD, "Appearance", "{}");
const appearancePresetsBinding = api.bindValue(MOD, "AppearancePresets", "{\"palettes\":[]}");
let appearanceClipboard = null;

function BridgeAppearance(props) {
    const encoded = api.useValue(appearanceBinding);
    const open = api.useValue(panelOpenBinding);
    const snapshot = React.useMemo(() => JSON.parse(encoded), [encoded]);
    const visible = open && !!snapshot.channels && snapshot.key === props.selectionKey;
    const retained = React.useRef(null);
    // Management is an in-flow editor: no transition or retained exit snapshot.
    if (!props.attached) return visible ? h(BridgeAppearanceContent, { ...props, snapshot }) : null;
    if (visible) retained.current = snapshot;
    return h(NativeTransitionCoordinator, { in: visible, skipInitial: false },
        retained.current ? h(BridgeAppearanceContent, { ...props, active: visible, snapshot: retained.current }) : null);
}

function mainPanelFor(element) {
    while (element && !element.classList.contains("bb-panel")) element = element.parentElement;
    return element;
}

function positionAppearancePanel(panel) {
    const parent = panel.parentElement;
    const main = mainPanelFor(parent);
    if (!main || !parent.offsetWidth) return;
    const pane = parent.getBoundingClientRect();
    if (!pane.width) return;
    const center = (main.getBoundingClientRect().left + pane.right) / 2;
    // Convert the screen midpoint to the parent's untransformed padding box.
    const scale = Math.abs(pane.width - parent.offsetWidth) < 1 ? 1 : pane.width / parent.offsetWidth;
    const left = (center - pane.left) / scale - parent.clientLeft - panel.offsetWidth / 2;
    panel.style.left = `${left}px`;
    panel.style.top = `${-parent.clientTop}px`;
}

function BridgeAppearanceContent({ selectionKey, attached = false, active = true, onDraft = () => {}, snapshot }) {
    const encoded = JSON.stringify(snapshot);
    const presetsEncoded = api.useValue(appearancePresetsBinding);
    const presets = React.useMemo(() => JSON.parse(presetsEncoded).palettes || [], [presetsEncoded]);
    const { translate } = window["cs2/l10n"].useLocalization();
    const [colors, setColors] = React.useState(snapshot.colors || []);
    const [clipboard, setClipboard] = React.useState(appearanceClipboard);
    const appearanceRef = React.useRef(null);
    const contentRef = React.useRef(null);
    const [contentHeight, setContentHeight] = React.useState(0);
    const [positioned, setPositioned] = React.useState(false);
    const [positionedKey, setPositionedKey] = React.useState(null);
    const ready = positioned && positionedKey === snapshot.key && snapshot.key === selectionKey;
    const [placement, setPlacement] = React.useState({ left: "0px", top: "0px" });
    const [foldoutRevision, setFoldoutRevision] = React.useState(0);
    React.useLayoutEffect(() => {
        setPositioned(false);
        setPositionedKey(null);
        if (!attached || !active || !appearanceRef.current || !contentRef.current) return;
        let frame = null, previous = "", remaining = 8, cancelled = false;
        const measure = () => {
            if (cancelled) return;
            const panel = appearanceRef.current;
            const padding = window.getComputedStyle(panel);
            positionAppearancePanel(panel);
            const left = panel.style.left, top = panel.style.top;
            setPlacement(value => value.left === left && value.top === top ? value : { left, top });
            const available = panel.parentElement.clientHeight - parseFloat(padding.paddingTop) - parseFloat(padding.paddingBottom);
            setContentHeight(Math.min(contentRef.current.offsetHeight, available));
            const geometry = [panel.offsetLeft, panel.offsetTop, panel.offsetWidth, panel.offsetHeight,
                contentRef.current.offsetHeight].join("/");
            if (geometry === previous && panel.offsetWidth > 0 && contentRef.current.offsetHeight > 0) {
                setPositionedKey(snapshot.key);
                setPositioned(true);
            }
            previous = geometry;
        };
        const settle = () => { measure(); if (--remaining > 0) frame = requestAnimationFrame(settle); else frame = null; };
        const schedule = () => { if (cancelled) return; if (frame !== null) cancelAnimationFrame(frame); previous = ""; remaining = 8; frame = requestAnimationFrame(settle); };
        const observer = typeof window.ResizeObserver === "function" ? new window.ResizeObserver(schedule) : null;
        observer?.observe(contentRef.current); observer?.observe(appearanceRef.current.parentElement);
        const main = mainPanelFor(appearanceRef.current);
        if (main) observer?.observe(main);
        window.addEventListener("resize", schedule); measure(); schedule();
        return () => { cancelled = true; if (frame !== null) cancelAnimationFrame(frame); observer?.disconnect(); window.removeEventListener("resize", schedule); };
    }, [attached, active, selectionKey, snapshot.key, presets.length, foldoutRevision]);
    const sequence = React.useRef(0);
    const dirty = React.useRef(false);
    const latest = React.useRef(colors);
    React.useLayoutEffect(() => {
        sequence.current = 0; dirty.current = false;
        latest.current = snapshot.colors || []; setColors(latest.current);
    }, [snapshot.key, snapshot.selection]);
    React.useLayoutEffect(() => {
        if (!dirty.current && snapshot.sequence >= sequence.current) {
            latest.current = snapshot.colors || []; setColors(latest.current); onDraft(snapshot);
        }
    }, [encoded]);
    const text = key => translate(`SelectedInfoPanel.${key}`);
    const send = (palette, commit, reset = false) => {
        // An empty appearance asks generation for the principal palette. Record
        // Reset synchronously, even when Create precedes the binding reply.
        onDraft(reset ? {} : { ...snapshot, colors: palette });
        trigger("EditAppearance", JSON.stringify({ key: snapshot.key, selection: snapshot.selection,
            sequence: ++sequence.current, colors: palette, commit, reset }));
    };
    const change = (index, value) => {
        const palette = latest.current.map((color, at) => at === index ? { ...value, a: color.a } : color);
        latest.current = palette; dirty.current = true; setColors(palette); send(palette, false);
    };
    const finish = () => {
        if (!dirty.current) return;
        dirty.current = false; send(latest.current, true);
    };
    const reset = () => {
        dirty.current = false;
        // Subsequent edits and Copy must see Reset even before its binding reply.
        latest.current = snapshot.principal;
        setColors(latest.current);
        send(latest.current, true, true);
    };
    const icon = (name, action, tooltip, disabled = false) => h(NativeAppearanceTooltip, { tooltip },
        h(NativeAppearanceButton, { src: `Media/Game/Icons/NewUI/${name}.svg`, tinted: true,
            className: nativeAppearanceTheme.actionButton, theme: nativeAppearanceTheme,
            onSelect: action, disabled }));
    const content = h("div", { ref: attached ? appearanceRef : null,
        className: attached ? "bb-appearance bb-appearance-attached" : "bb-appearance bb-appearance-embedded",
        style: attached ? { ...placement, visibility: ready ? "visible" : "hidden" } : undefined },
        h(ScrollArea, { className: "bb-appearance-scroll", filterKey: selectionKey,
            style: attached ? { height: `${contentHeight}px`, flex: "0 0 auto" } : undefined },
        h("div", { ref: attached ? contentRef : null, className: `bb-appearance-content ${nativePanelTheme.content}` },
        h(NativeAppearanceSection, { initialExpanded: true, expandFromContent: true, disableFocus: true,
            onToggleExpanded: () => setFoldoutRevision(value => value + 1),
            header: h(NativeAppearanceFocusDisabled, null, h(NativeAppearanceRow, { uppercase: true, left: text("VISUAL_CUSTOMIZATION") })) },
            h(NativePickerNavigation, null, h("div", { className: "bb-appearance-colors" }, colors.map((color, index) =>
                h(NativeAppearanceTooltip, {
                    key: index, tooltip: text(["COLOR_PRIMARY", "COLOR_SECONDARY", "COLOR_TERTIARY"][index]) }, h("div", { className: nativeAppearanceTheme.meshColorContainer },
                    h("img", { src: `Media/Game/Icons/NewUI/Building_${["Primary", "Secondary", "Tertiary"][index]}Color.svg` }), h(NativeColorField, {
                    className: nativeAppearanceTheme.meshColorField,
                    value: color, onChange: value => change(index, value),
                    onOpenPicker: () => { dirty.current = false; }, onClosePicker: finish
                })))))),
            h(NativePickerNavigation, null, h("div", { className: `bb-appearance-tools ${nativeAppearanceTheme.globalPaletteContainer}` },
                h(NativeAppearanceLabeledButton, { src: "Media/Game/Icons/NewUI/Palette_Button.svg", tinted: true,
                    theme: nativeAppearanceTheme, className: nativeAppearanceTheme.addButton, disabled: presets.length >= 10,
                    onSelect: () => trigger("SaveAppearancePreset", JSON.stringify({
                    key: snapshot.key, selection: snapshot.selection, colors: latest.current
                })) }, text("COLOR_NEW_PALETTE")),
                icon("Copy_Button2", () => {
                    appearanceClipboard = latest.current.map(color => ({ ...color }));
                    setClipboard(appearanceClipboard);
                }, text("COLOR_COPY")),
                icon("Paste_Button2", () => {
                    const palette = clipboard.map((color, index) => ({ ...color, a: latest.current[index].a }));
                    latest.current = palette; setColors(palette); dirty.current = false; send(palette, true);
                }, text("COLOR_PASTE"), !clipboard),
                icon("Reset_Button", reset,
                    text("COLOR_RESET_TOOLTIP"), !snapshot.overridden))),
            presets.map((preset, index) => h("div", { key: index, className: "bb-appearance-preset" },
                h("div", { className: "bb-appearance-colors" }, preset.colors.map((color, channel) =>
                    h(NativeColorField, {
                        key: channel, className: nativeAppearanceTheme.colorField, value: color,
                        onOpenPicker: () => {}, onClosePicker: () => {},
                        onChange: value => trigger("EditAppearancePreset", JSON.stringify({
                            key: snapshot.key, selection: snapshot.selection, index, channel,
                            color: { ...value, a: color.a } }))
                    }))),
                h("div", { className: "bb-appearance-tools" },
                    icon("Palette_Button", () => {
                        const palette = preset.colors.map((color, channel) => ({ ...color, a: latest.current[channel].a }));
                        latest.current = palette; dirty.current = false; setColors(palette); send(palette, true);
                    }, translate("Common.SELECT")),
                    icon("Delete_Button", () => trigger("DeleteAppearancePreset", JSON.stringify({
                        key: snapshot.key, selection: snapshot.selection, index
                    })), text("DELETE")))))))));
    // The measurement mount remains invisible. Start a fresh native entrance
    // only after actual geometry settles, retaining its measured coordinates in
    // props so the transition mount cannot return to a default position. This
    // key changes once, never for a palette sample or same-window selection.
    return attached ? h(NativeClassNameTransition, {
        key: ready ? "positioned" : "measuring",
        styles: ready ? nativePanelTransition : undefined
    }, content) : content;
}

function CreateView({ decks, styles, draft, onSaveDraft = () => {} }) {
    const appearance = api.useValue(appearanceBinding);
    const loading = api.useValue(catalogLoadingBinding);
    const appearanceDraft = React.useRef(null);
    const submitted = React.useRef(null);
    const t = useText();
    const [doubleDeck, setDoubleDeck] = React.useState(draft?.doubleDeck ?? false);
    const [upperId, setUpperId] = React.useState(draft?.upperId ?? "");
    const [lowerId, setLowerId] = React.useState(draft?.lowerId ?? "");
    const [styleId, setStyleId] = React.useState(draft?.styleId ?? "");
    const [name, setName] = React.useState(draft?.name ?? "");
    const [customName, setCustomName] = React.useState(draft?.customName ?? false);
    const [styleQuery, setStyleQuery] = React.useState(draft?.styleQuery ?? "");
    const [lowerDeckOpposite, setLowerDeckOpposite] = React.useState(draft?.lowerDeckOpposite ?? true);
    const [styleFamily, setStyleFamily] = React.useState(draft?.styleFamily ?? "");
    const [awaitingDraft, setAwaitingDraft] = React.useState(!!draft && loading);

    const openRoadBuilder = () => {
        onSaveDraft({ doubleDeck, upperId, lowerId, styleId, name, customName, styleQuery, lowerDeckOpposite, styleFamily: activeFamily });
        trigger("OpenRoadBuilder");
    };

    // The catalogue already contains usable deck networks. Tracks can occupy
    // either deck, including a single-deck bridge; IsRoad is not eligibility.
    const availableStyles = styles.filter(style => doubleDeck ? style.supportsDouble : style.supportsSingle);
    const matchingStyles = availableStyles.filter(style => matchesSearch(styleQuery, style.name, style.id));
    const families = [...new Set(matchingStyles.map(style => style.family).filter(Boolean))];
    const activeFamily = families.includes(styleFamily) ? styleFamily : "";
    const visibleStyles = activeFamily ? matchingStyles.filter(style => style.family === activeFamily) : matchingStyles;
    React.useEffect(() => {
        if (activeFamily !== styleFamily) setStyleFamily("");
    }, [activeFamily, styleFamily]);
    const selectedStyle = availableStyles.find(style => style.id === styleId);
    const selectedUpper = decks.find(deck => deck.id === upperId);
    const selectedLower = doubleDeck ? decks.find(deck => deck.id === lowerId) : null;
    const ready = !awaitingDraft && !!selectedStyle && !!selectedUpper && (!doubleDeck || !!selectedLower);

    React.useEffect(() => {
        if (!doubleDeck) setLowerId("");
        // A retained draft may outlive a Road Builder network. Wait for a
        // committed catalogue before forgetting IDs from the previous one.
        if (loading) return;
        if (awaitingDraft) setAwaitingDraft(false);
        if (styleId && !selectedStyle) setStyleId("");
        if (upperId && !selectedUpper) setUpperId("");
        if (doubleDeck && lowerId && !selectedLower) setLowerId("");
    }, [loading, awaitingDraft, doubleDeck, styleId, upperId, lowerId, selectedStyle, selectedUpper, selectedLower]);

    // Default labels follow the selection/language. Text typed by the player is
    // never translated, and is not used as the prefab's UUID identity.
    const defaultName = ready
        ? [selectedStyle.name, selectedUpper.name, ...(doubleDeck ? [selectedLower.name,
            t(lowerDeckOpposite ? "OppositeDirection" : "SameDirection")] : [])].join("·") : "";
    const displayName = customName ? name : defaultName;

    const create = (buildAfterCreate, event) => {
        if (!ready || event?.detail > 1) return;
        const request = {
            upperDeckId: upperId, lowerDeckId: doubleDeck ? lowerId : "", styleId, lowerDeckOpposite,
            displayName: displayName.trim() || defaultName,
            appearance: JSON.stringify(appearanceDraft.current || JSON.parse(appearance))
        };
        // Keyboard and programmatic clicks may not report a click count. Limit
        // same-turn repeats here; the backend owns admission until publication.
        const identity = JSON.stringify([buildAfterCreate, request]);
        if (submitted.current === identity) return;
        submitted.current = identity;
        Promise.resolve().then(() => { if (submitted.current === identity) submitted.current = null; });
        trigger(buildAfterCreate ? "CreateAndBuildBridge" : "CreateBridge", request);
    };

    return h("div", { className: "bb-workspace" },
        h("section", { className: "bb-road-column" },
            h(NetworkPicker, { key: "upper", decks, selectedId: upperId, onOpenRoadBuilder: openRoadBuilder,
                onSelect: item => setUpperId(item.id), title: doubleDeck ? t("UpperPicker") : t("NetworkPicker") }),
            doubleDeck ? h(NetworkPicker, { key: "lower", decks, selectedId: lowerId, onOpenRoadBuilder: openRoadBuilder,
                onSelect: item => setLowerId(item.id), title: t("LowerPicker") }) : null),
        h("section", { className: "bb-right" },
            h(BridgeAppearance, { attached: true, onDraft: value => { appearanceDraft.current = value; }, selectionKey: upperId + '\n' + (doubleDeck ? lowerId : '') + '\n' + styleId + '\n' + (lowerDeckOpposite ? 'opposite' : 'same') }),
            h(ModelPreview, { bridgeName: displayName.trim() || defaultName, upperId, lowerId: doubleDeck ? lowerId : "", styleId, lowerDeckOpposite, ready }),
            h("div", { className: "bb-mode-tabs" },
                h("button", { className: !doubleDeck ? "bb-active" : "", onClick: () => setDoubleDeck(false) }, t("SingleDeck")),
                h("button", { className: doubleDeck ? "bb-active" : "", onClick: () => setDoubleDeck(true) }, t("DoubleDeck"))),
            doubleDeck ? h("div", { className: "bb-direction-option" },
                h(NativeCheckbox, { className: "bb-direction-checkbox", checked: lowerDeckOpposite,
                    debugName: t("LowerDeckOpposite"), onChange: setLowerDeckOpposite }),
                h("button", { type: "button", className: "bb-direction-label",
                    "aria-pressed": lowerDeckOpposite, onClick: () => setLowerDeckOpposite(value => !value) },
                    t("LowerDeckOpposite"))) : null,
            h("div", { className: "bb-filters" },
                h(SearchBox, { value: styleQuery, onChange: setStyleQuery, label: t("SearchStyles") }),
                h(FilterBox, { value: activeFamily, onChange: setStyleFamily, label: t("AllBridgeTypes"),
                    options: [{ id: "", name: t("AllBridgeTypes") }, ...families.map(id => ({ id, name: t("Family" + id) }))] })),
            h(ScrollArea, { className: "bb-style-list", filterKey: `${doubleDeck}\n${styleQuery}\n${activeFamily}` },
                h(CardGrid, { items: visibleStyles, selectedId: styleId,
                    onSelect: item => setStyleId(item.id), emptyText: t(availableStyles.length ? "NoMatches" : "NoStyles") })),
            h("div", { className: "bb-create-bar" },
                h(NativeTextInput, { ...textInputProps, value: displayName, maxLength: 250, placeholder: t("DisplayName"),
                    onChange: event => { setCustomName(true); setName(event.target.value); } }),
                h("div", { className: "bb-create-actions" },
                    h("button", { disabled: !ready, onClick: event => create(false, event) }, t("Create")),
                    h("button", { className: "bb-primary", disabled: !ready, onClick: event => create(true, event) }, t("CreateBuild"))))));
}

function ManageView({ bridges, styles = [] }) {
    const busy = api.useValue(exportBusyBinding);
    const t = useText();
    const [selectedId, setSelectedId] = React.useState("");
    const preferred = bridges.find(bridge => bridge.prefabName === selectedId);
    const [name, setName] = React.useState(preferred?.displayName || "");
    const [query, setQuery] = React.useState("");
    const [mode, setMode] = React.useState("");
    const [availability, setAvailability] = React.useState("");
    const [style, setStyle] = React.useState("");
    const [batch, setBatch] = React.useState(false);
    const [marked, setMarked] = React.useState([]);
    const [editing, setEditing] = React.useState("");
    const renameFailure = api.useValue(renameFailureBinding);
    const seenFailure = React.useRef(renameFailure.revision);
    React.useEffect(() => {
        if (seenFailure.current === renameFailure.revision) return;
        seenFailure.current = renameFailure.revision;
        if (preferred && preferred.prefabName === renameFailure.owner)
            setName(current => current.trim() === renameFailure.attempted
                ? renameFailure.saved || preferred.displayName : current);
    }, [renameFailure.revision]);
    const checked = new Set(marked);
    const targets = bridges.filter(b => checked.has(b.prefabName)).map(b => b.prefabName);
    const changeFilter = update => value => { setEditing(""); update(value); };
    const select = item => {
        const id = item.prefabName;
        if (!batch) {
            setEditing("");
            if (id !== selectedId) setName(item.displayName);
            setSelectedId(id);
            return;
        }
        setMarked(previous => previous.includes(id) ? previous.filter(key => key !== id) : [...previous, id]);
    };
    React.useEffect(() => {
        if (batch && targets.length !== marked.length) setMarked(targets);
    }, [bridges, batch, marked]);

    const cards = bridges.map(bridge => ({ ...bridge, id: bridge.prefabName,
        name: bridge.displayName, source: bridge.isDoubleDeck ? t("DoubleBridge") : t("SingleBridge") }));
    const styleName = id => styles.find(item => item.id === id)?.name || id;
    const styleIds = new Set(bridges.map(item => item.styleId));
    const activeStyle = styleIds.has(style) ? style : "";
    React.useEffect(() => {
        if (style !== activeStyle) setStyle("");
    }, [style, activeStyle]);
    // A saved keystroke may stop matching the original search. Keep that card
    // visible until editing ends, without changing the search or other filters.
    const filtered = cards.filter(bridge => (!mode || bridge.isDoubleDeck === (mode === "double")) &&
        (!availability || bridge.available === (availability === "available")) && (!activeStyle || bridge.styleId === activeStyle) &&
        ((editing === bridge.prefabName && editing === selectedId && !batch) ||
            matchesSearch(query, bridge.name, bridge.prefabName, styleName(bridge.styleId))));
    // Keep the preferred UUID across filters, but never expose actions for a
    // hidden card. Only a missing UUID may fall back to the first visible card.
    const selected = preferred ? filtered.find(bridge => bridge.prefabName === selectedId) : filtered[0];
    React.useEffect(() => {
        if (preferred && !selected) return;
        if ((selected?.prefabName || "") !== selectedId) setSelectedId(selected?.prefabName || "");
        setName(selected?.displayName || "");
    // Only switching bridges resets the draft: stale save acknowledgements must
    // not overwrite newer typing.
    }, [selected?.prefabName, preferred?.prefabName]);

    const rename = event => {
        if (!selected) return;
        const value = event.target.value;
        setEditing(selected.prefabName);
        setName(value);
        if (value.trim())
            trigger("RenameBridge", selected.prefabName, value.trim());
    };

    return h("div", { className: "bb-manage" },
        h("section", { className: "bb-manage-list" },
            h("div", { className: "bb-filters" }, h(SearchBox, { value: query,
                onChange: changeFilter(setQuery), label: t("SearchBridges") }),
                h("button", { type: "button", className: "bb-batch-toggle" + (batch ? " bb-active" : ""),
                    title: t("BatchSelect"), "aria-pressed": batch,
                    onClick: () => { setEditing(""); setMarked([]); setBatch(!batch); } }, t("BatchSelect"))),
            h("div", { className: "bb-filters" },
                h(FilterBox, { value: mode, onChange: changeFilter(setMode), label: t("AllModes"), options: [
                    { id: "", name: t("AllModes") }, { id: "single", name: t("SingleDeck") }, { id: "double", name: t("DoubleDeck") }] }),
                h(FilterBox, { value: availability, onChange: changeFilter(setAvailability), label: t("AllStatuses"), options: [
                    { id: "", name: t("AllStatuses") }, { id: "available", name: t("Available") }, { id: "unavailable", name: t("Unavailable") }] }),
                h(FilterBox, { value: activeStyle, onChange: changeFilter(setStyle), label: t("AllStyles"), options: [
                    { id: "", name: t("AllStyles") }, ...Array.from(styleIds)
                        .map(id => ({ id, name: styleName(id) }))] })),
            h(ScrollArea, { filterKey: `${query}\n${mode}\n${availability}\n${activeStyle}` },
                h(CardGrid, { items: filtered, selectedId: selected?.prefabName, checked: batch ? checked : null,
                    onSelect: select, emptyText: t(bridges.length ? "NoMatches" : "NoBridges") })),
            batch ? h("div", { className: "bb-actions bb-batch-actions" },
                h("span", { "aria-live": "polite" }, t("BatchCount").replace("{0}", String(targets.length))),
                h("button", { className: "bb-primary", disabled: busy || !targets.length,
                    onClick: () => trigger("PrepareBatchExport", targets.join("\n")) },
                    t(busy ? "ExportBusy" : "BatchExport")),
                h("button", { className: "bb-danger", disabled: busy || !targets.length,
                    onClick: () => trigger("DeleteSelectedBridges", targets.join("\n")) }, t("BatchDelete"))) : null),
        batch ? null : h("section", { className: "bb-manage-right" },
        h("section", { className: "bb-manage-detail" }, selected ? h(React.Fragment, null,
            h(ModelPreview, { bridgeName: (preferred && name.trim()) || selected.displayName, prefabName: selected.prefabName, ready: !!selected.prefabName }),
            h("label", null, t("DisplayName")),
            h(NativeTextInput, { ...textInputProps, value: preferred ? name : selected.displayName, maxLength: 250,
                placeholder: t("DisplayName"), onChange: rename, onBlur: () => setEditing("") }),
            h(BridgeAppearance, { selectionKey: 'existing\n' + selected.prefabName })) :
            h("div", { className: "bb-empty" }, t("SelectBridge"))),
            selected ? h("div", { className: "bb-actions" },
                h("button", { className: "bb-primary", disabled: !selected.available,
                    onClick: () => trigger("ActivateBridge", selected.prefabName) }, t("Build")),
                h("button", { disabled: busy, onClick: () => trigger("PrepareExport", selected.prefabName) }, t(busy ? "ExportBusy" : "Export")),
                h("button", { className: "bb-danger",
                    onClick: () => trigger("DeleteBridge", selected.prefabName) }, t("Delete"))) : null));
}

function UpdateNotice() {
    const version = api.useValue(updateVersionBinding);
    const t = useText();
    if (!version) return null;

    const dismiss = () => trigger("DismissUpdateNotice");
    const section = (heading, text) => h("div", { className: "bb-news-section" },
        h("div", { className: "bb-news-heading" }, t(heading)),
        h("div", { className: "bb-news-body" }, text));
    const content = h("div", { className: "bb-news" },
        h("img", { className: "bb-news-cover", src: "coui://bridgebuilderui/Thumbnail.png", alt: "" }),
        h("div", { className: "bb-news-details" },
            h("div", { className: "bb-news-release" },
                h("div", { className: "bb-news-summary" }, t("UpdateNoticeTitle"))),
            h(ScrollArea, { className: "bb-news-scroll", filterKey: version },
                h("div", { className: "bb-news-copy" },
                    section("UpdateBxpHeading", t("UpdateBxpText")),
                    section("UpdateWaterfrontHeading", t("UpdateWaterfrontText")
                        .replace("{0}", () => t("FamilyPier")).replace("{1}", () => t("FamilyQuay"))
                        .replace("{2}", () => t("FamilyDam"))),
                    section("UpdatePreviewHeading", t("UpdatePreviewText")))),
            h("div", { className: "bb-news-actions" },
                h(ui.Button, { variant: "flat", className: "bb-news-ok", onSelect: dismiss,
                    shortcut: "Confirm" }, t("OK")))));
    return h(NativeUpdateDialog, {
        theme: noticeTheme, onClose: dismiss, content,
        title: h("div", { className: "bb-news-title" },
            h("span", { className: "bb-white-icon", "aria-hidden": true }),
            "Bridge Builder " + version)
    });
}

function ExportSuccessDialog() {
    const t = useText();
    const path = api.useValue(exportSuccessPathBinding);
    if (!path) return null;
    return h(ui.ConfirmationDialog, {
        title: t("ExportTab"), confirm: t("OpenExportDirectory"), cancel: t("Close"),
        onConfirm: () => trigger("OpenExportDirectory"),
        onCancel: () => trigger("DismissExportSuccess")
    }, h("div", { className: "bb-export-success-path" }, t("ExportSuccess").replace("{0}", () => path)));
}

function isValidExportFolder(folder) {
    return !!folder.trim() && folder.length <= 255
        && !/[<>:"/\\|?*\x00-\x1f]/.test(folder)
        && !/[ .]$/.test(folder)
        && !/^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?:\.|$)/i.test(folder);
}

// Only the native control panel fades. The independent view is laid out at
// final resolution before any transform and never samples the main texture.
const NativePreviewPanel = modding.getModule("game-ui/common/panel/panel.tsx", "Panel");
const noPanelTransition = {};
const previewTransitionMs = 260;
let previewEntry = null;

// Project positive world axes onto the camera's right, screen down and
// viewer-facing axes. The cube is orthographic even in perspective mode.
function cubeAxes([x,y,z,w]) {
    return [
        [1-2*(y*y+z*z), -2*(x*y-z*w), -2*(x*z+y*w)],
        [2*(x*y+z*w), 2*(x*x+z*z)-1, -2*(y*z-x*w)],
        [2*(x*z-y*w), -2*(y*z+x*w), 2*(x*x+y*y)-1]
    ];
}

// Intersect the same convex model as the Navigator kernel. The third
// component of each projected axis points toward the viewer.
function cubePick(axes, event) {
    const box = event.currentTarget.getBoundingClientRect();
    if (!box.width || !box.height) return "";
    const x = (event.clientX-box.left)/box.width*156-78;
    const y = (event.clientY-box.top)/box.height*136;
    const u=x/36, v=(y-68)/36;
    const origin = axes.map(([dx,dy]) => dx*u+dy*v);
    let front = Infinity, back = -Infinity, key = "";
    for (let i=0; i<27; i++) {
        if (i===13) continue;
        const n = [Math.floor(i/9)-1, Math.floor(i/3)%3-1, i%3-1];
        let d=0, h=.32;
        for (let j=0; j<3; j++) {
            d += n[j]*axes[j][2];
            h += .68*n[j]*n[j]-n[j]*origin[j];
        }
        if (Math.abs(d)<1e-5) { if (h<0) return ""; }
        else if (d<0) back = Math.max(back,h/d);
        else if (h/d<front) {
            front = h/d;
            key = "view:"+n.map(x=>x+1).join("");
        }
    }
    return front>=back ? key : "";
}

function detailBounds(box) {
    const width = Math.min(box.width, box.height * detailAspect);
    return { width, height: width / detailAspect };
}

function ViewCube({ visit, pointerEvents, model, onBound }) {
    const hover = React.useRef("");
    const rotation = api.useValue(previewRotationBinding);
    const state = api.useValue(previewCameraStateBinding);
    const t = useText();
    const locked = state !== "parallel" && state !== "perspective";
    const axes = cubeAxes(rotation);
    const names = [[t("CubeLeft"), t("CubeRight")], [t("CubeBottom"), t("CubeTop")],
        [t("CubeFront"), t("CubeBack")]];
    const highlight = key => {
        if (hover.current === key) return;
        hover.current = key;
        trigger("PreviewHover", visit, key);
    };
    React.useEffect(() => { highlight(""); }, [visit, locked, ...rotation]);
    return h("div", { className: "bb-view-cube", ...pointerEvents },
        model && h("img", { src: model, alt: "", onLoad: onBound, onError: onBound }),
        model && h("div", { className: "bb-cube-model",
            onMouseMove: e => {
                const key = locked || (e.buttons & 4) ? "" : cubePick(axes,e);
                if (hover.current === key) return;
                e.currentTarget.title = key.slice(5).split("").map((digit,i)=>
                    digit==="1" ? "" : names[i][digit==="2" ? 1 : 0]).filter(Boolean).join(" · ");
                highlight(key);
            },
            onMouseLeave: () => highlight(""),
            onClick: e => {
                if (locked || e.button !== 0) return;
                const key = cubePick(axes,e);
                if (key) {
                    highlight("");
                    trigger("PreviewCamera", visit, key);
                }
            }
        }));
}

function PreviewDetail({ visit, shown, onReady, exit }) {
    const entry = previewEntry && visit && visit.startsWith(previewEntry.token + "/") ? previewEntry : null;
    const image = api.useValue(detailImageBinding);
    const state = api.useValue(previewCameraStateBinding);
    const t = useText();
    const controls = React.useRef(null);
    const title = entry?.bridgeName ? t("PreviewTitle").replace("{0}", () => entry.bridgeName) : t("SettingsPreview");
    const parallel = state.endsWith("parallel");
    const blocked = action => state.startsWith("view-") || state.startsWith("reset-") ||
        (action === "reset" && state.startsWith("dolly-"));
    const command = action => {
        if (!shown || blocked(action)) return;
        trigger("PreviewCamera", visit, action);
    };
    const button = (label, action, selected) => h(ui.Button, {
        disabled: blocked(action),
        variant: "flat", className: "bb-camera-button" + (blocked(action) ? "" : " bb-camera-enabled") + (selected ? " bb-camera-selected" : ""),
        "aria-pressed": selected, onSelect: () => command(action)
    }, h("span", { className: "bb-camera-label" }, t(label)));
    return h("div", { className: "bb-detail-anchor" }, h("div", { className: "bb-detail-box" },
        shown ? h(NativePreviewPanel, { ref: controls, allowFocusExit: true, transition: noPanelTransition,
                className: "bb-detail-controls",
                contentClassName: "bb-detail-header", onClose: exit },
                h("div", { className: "bb-white-icon", "aria-hidden": true }),
                h("span", { title }, title),
                button("PreviewParallel", "parallel", parallel),
                button("PreviewPerspective", "perspective", !parallel),
                button("PreviewReset", "reset"),
                h(ui.Button, { variant: "floating", className: "bb-detail-close", onSelect: shown ? exit : undefined,
                    title: t("Close"), "aria-label": t("Close") }, "×")) : null,
        visit ? h(PreviewWindow, { key: visit, origin: entry?.rect, initialSize: entry?.size, visit, image, shown, onReady, exit, controls }) : null));
}

function PreviewWindow({ origin, initialSize, visit, image, shown, onReady, exit, controls }) {
    const motion = React.useRef(null);
    const floating = React.useRef(null);
    const triad = React.useRef(null);
    const model = api.useValue(previewModelBinding);
    const [displayed, setDisplayed] = React.useState("");
    const [cubeBound, setCubeBound] = React.useState("");
    const [axesBound, setAxesBound] = React.useState("");
    // Keep the original DOM images mounted when the fade begins. A delayed
    // native binding must not make either crop pop in halfway through.
    React.useLayoutEffect(() => {
        if (shown || !displayed || displayed !== image) return;
        if (model && cubeBound === model && axesBound === model) {
            onReady(visit);
            return;
        }
        // A lost native load notification must not strand a usable bridge view.
        const fallback = setTimeout(() => onReady(visit), 150);
        return () => clearTimeout(fallback);
    }, [shown, displayed, image, model, cubeBound, axesBound, visit, onReady]);
    // Keep the last loaded detail texture mounted through window/DPI resizes.
    // Key by URL so promotion never mounts a second, undecoded image.
    const images = displayed && displayed !== image ? [displayed] : [];
    if (image) images.push(image);
    const inside = React.useRef(false);
    const pointer = value => {
        if (inside.current === value || (value && !shown)) return;
        inside.current = value;
        trigger(value ? "PreviewPointerEnter" : "PreviewPointerLeave", visit);
    };
    const pointerEvents = {
        onMouseEnter: () => pointer(true),
        onMouseMove: () => pointer(true),
        onMouseLeave: event => {
            const next = event.relatedTarget;
            if (next?.nodeType && (motion.current?.contains(next) || floating.current?.contains(next))) return;
            pointer(false);
        }
    };
    React.useLayoutEffect(() => {
        const element = motion.current.parentElement;
        const anchor = element.parentElement;
        let timer, frame, lastSize = initialSize || "";
        const measure = () => {
            const box = anchor.getBoundingClientRect();
            if (!(box.width > 0 && box.height > 0)) {
                frame = requestAnimationFrame(measure);
                return;
            }
            // The anchor reserves the control row and gap above the view.
            const { width, height } = detailBounds(box);
            element.style.width = width + "px";
            element.style.height = height + "px";
            element.style.left = (box.width - width) / 2 + "px";
            element.style.top = (box.height - height) / 2 + "px";
            const size = physicalPreviewSize({ width, height });
            if (size === lastSize) return;
            lastSize = size;
            trigger("PreviewViewport", visit, size);
        };
        const resize = () => {
            clearTimeout(timer);
            cancelAnimationFrame(frame);
            timer = setTimeout(measure, 150);
        };
        const release = () => pointer(false);
        const observer = typeof window.ResizeObserver === "function" ? new window.ResizeObserver(resize) : null;
        observer?.observe(anchor);
        window.addEventListener("resize", resize);
        window.addEventListener("blur", release);
        measure();
        return () => {
            observer?.disconnect();
            clearTimeout(timer);
            cancelAnimationFrame(frame);
            window.removeEventListener("resize", resize);
            window.removeEventListener("blur", release);
            release();
        };
    }, [visit]);
    React.useLayoutEffect(() => {
        if (!shown) return;
        const node = motion.current, bar = controls.current;
        // The parent box is never transformed. It remains a stable destination
        // even when close interrupts the entrance or the viewport was resized.
        const target = node.parentElement.getBoundingClientRect();
        const source = origin && target.width > 0 && target.height > 0 ? origin : target;
        // Fit the detail frame inside the wider thumbnail without stretching it.
        const scale = target.width > 0 && target.height > 0
            ? Math.min(source.width / target.width, source.height / target.height) : 1;
        const dx = source.left + (source.width - target.width * scale) / 2 - target.left;
        const dy = source.top + (source.height - target.height * scale) / 2 - target.top;
        let frame, start;
        const place = amount => {
            const remaining = 1 - amount;
            const y = dy * remaining;
            node.style.transform = remaining === 0 ? "none" :
                "translate(" + dx * remaining + "px," + y + "px) scale(" + (1 + (scale - 1) * remaining) + ")";
            triad.current.style.opacity = floating.current.style.opacity = bar.style.opacity = String(amount);
        };
        const advance = time => {
            if (start === undefined) start = time;
            const fraction = Math.min(1, (time - start) / previewTransitionMs);
            const eased = 1 - Math.pow(1 - fraction, 3);
            place(eased);
            if (fraction < 1) frame = requestAnimationFrame(advance);
        };
        place(0);
        frame = requestAnimationFrame(advance);
        return () => cancelAnimationFrame(frame);
    }, [shown, origin, visit, controls]);
    const motionClass = !shown ? "bb-detail-pending" : "";
    const view = h("div", { ref: motion, className: "bb-detail-motion " + motionClass },
        h(NativePreviewPanel, { allowFocusExit: true, transition: noPanelTransition,
            className: "bb-detail-panel", contentClassName: "bb-detail-content" },
            h("div", { className: "bb-detail-viewport", ...pointerEvents },
                images.map(url => h("img", { key: url, src: url, alt: "",
                    style: { position: "absolute", top: 0, left: 0, opacity: displayed === url ? 1 : 0 },
                    onLoad: () => {
                        if (url !== image) return;
                        setDisplayed(url);
                    },
                    onError: () => { if (url === image) exit(); }
                })))));
    // A sibling of the moving panel keeps the navigator at its final screen position.
    return h(React.Fragment, null, view,
        h("div", { ref: floating, className: "bb-detail-navigator " + motionClass },
            h(ViewCube, { visit, pointerEvents, model, onBound: () => setCubeBound(model) })),
        h("div", { ref: triad, className: "bb-detail-axes", "aria-hidden": true },
            model && h("img", { src: model, alt: "", onLoad: () => setAxesBound(model),
                onError: () => setAxesBound(model) })));
}

function ExportDialog() {
    const t = useText();
    const browserOpen = api.useValue(exportBrowserOpenBinding);
    const browserWidgets = api.useValue(exportBrowserBinding);
    const requested = api.useValue(exportPathBinding);
    const defaultFolder = api.useValue(exportFolderBinding);
    const [folder, setFolder] = React.useState("");
    React.useEffect(() => setFolder(defaultFolder || ""), [!!requested, defaultFolder]);
    const [path, setPath] = React.useState("");
    React.useEffect(() => setPath(requested || ""), [requested]);
    if (!requested) return null;
    // Match the native DirectoryPickerDialog container/focus hierarchy. A message
    // dialog's centered text slot cannot lay out the directory picker's page view.
    if (browserOpen) return h(NativePickerBackdrop, { className: `${nativePickerTheme.backdrop} bb-export-browser-layer`, onMouseDown: () => trigger("CloseExportBrowser") },
        h("div", { className: nativePickerTheme.panel },
            h(NativePickerBack, { onAction: () => trigger("CloseExportBrowser") },
                h(NativePickerFocusRoot, null,
                    h(NativePickerNavigation, null,
                        h("div", { className: nativePickerTheme.header }, t("BrowseDirectory")),
                        h(NativeWidgetList, { parent: { group: "BridgeBuilderExportBrowser", path: [] }, data: browserWidgets }))))));
    return h(ui.ConfirmationDialog, {
            title: t("ExportTab"), confirm: t("Export"), cancel: t("Cancel"),
            disableContinue: !path.trim() || !isValidExportFolder(folder),
            onConfirm: () => { if (path.trim() && isValidExportFolder(folder)) trigger("ConfirmExport", path.trim(), folder); },
            onCancel: () => trigger("CancelExport")
        }, h("div", { className: "bb-export-fields" },
            h("label", null, t("ExportPath")),
            h("div", { className: "bb-export-path-row" },
                h(NativeTextInput, { ...textInputProps, multiline: undefined, value: path, maxLength: 4096, onChange: event => setPath(event.target.value) }),
                h(ui.Tooltip, { tooltip: t("BrowseDirectory") },
                    h(ui.Button, { className: "bb-export-browse", src: "Media/Editor/Folder.svg", tinted: true,
                        "aria-label": t("BrowseDirectory"), onSelect: () => trigger("BrowseExportDirectory", path) }))),
            h("label", null, t("ExportFolder")),
            h(NativeTextInput, { ...textInputProps, multiline: undefined, value: folder, maxLength: 255, onChange: event => setFolder(event.target.value) }),
            !isValidExportFolder(folder) ? h("div", { className: "bb-export-folder-error", role: "alert" }, t("ExportFolderInvalid")) : null));
}

// Only the transition child unmounts at the end of exit. Panel itself retains the draft.
function PanelLifetime() {
    const visit = api.useValue(panelVisitBinding);
    React.useEffect(() => () => {
        if (visit) trigger("PanelHidden", visit);
    }, [visit]);
    return null;
}

function Panel() {
    const t = useText();
    const title = api.useValue(titleBinding) || "BridgeBuilder";
    const open = api.useValue(panelOpenBinding);
    const decks = api.useValue(decksBinding) || [];
    const styles = api.useValue(stylesBinding) || [];
    const bridges = api.useValue(bridgesBinding) || [];
    const [view, setView] = React.useState("create");
    // Panel stays mounted when closed; retain the handoff draft while Road Builder is open.
    const [draft, setDraft] = React.useState(null);
    const detailToken = api.useValue(detailTokenBinding);
    // Do not remount a dismissed visit while waiting for the runtime binding to clear.
    const [dismissed, setDismissed] = React.useState("");
    const visit = open && detailToken !== dismissed ? detailToken : "";
    const exit = () => {
        setDismissed(visit);
        trigger("ExitPreview", visit);
    };
    const [loaded, setLoaded] = React.useState("");
    const shown = !!visit && loaded === visit;
    // One React commit hides every main window and reveals the loaded detail.
    return h(React.Fragment, null,
        h(NativeTransitionCoordinator, { in: open },
        h(NativeClassNameTransition, { enterDuration: 0, exitDuration: view === "create" ? 150 : 0 },
        h("div", { className: shown ? "bb-panel bb-main-hidden" : open ? "bb-panel" : "bb-panel bb-panel-closing" },
        h(PanelLifetime),
        h("header", { className: "bb-header" },
            h("div", { className: "bb-title" }, h("span", { className: "bb-white-icon", "aria-hidden": true }), h("span", null, title)),
            h("nav", null,
                h("button", { title: t("CreateTab"), className: view === "create" ? "bb-active" : "", onClick: () => setView("create") }, t("CreateTab")),
                h("button", { title: t("ManageTab"), className: view === "manage" ? "bb-active" : "", onClick: () => setView("manage") }, t("ManageTab"))),
            h("button", { className: "bb-close", title: t("Close"), "aria-label": t("Close"), onClick: () => trigger("TogglePanel") }, "×")),
        view === "create" ? h(CreateView, { decks, styles, draft, onSaveDraft: setDraft }) : open ? h(ManageView, { bridges, styles }) : null))),
        h(PreviewDetail, { visit, shown, onReady: setLoaded, exit }));
}

function ToolbarButton() {
    const open = api.useValue(panelOpenBinding);
    const title = api.useValue(titleBinding) || "BridgeBuilder";
    return h(ui.Tooltip, { tooltip: title },
        h(ui.Button, { variant: "floating", className: `bb-toolbar${open ? " bb-open" : ""}`,
            onSelect: () => trigger("TogglePanel") }, h("span", { className: "bb-white-icon", "aria-hidden": true })));
}

// Native directory fields eagerly share one title. Scope the correction to our
// two settings fields, and publish their title when the player interacts with them.
function withDirectoryTitle(Original) {
    return function BridgeDirectoryField(props) {
        const context = React.useContext(NativeDirectoryTitleContext);
        const quietContext = React.useMemo(() => ({ setHeader: () => {} }), []);
        const owned = typeof props.path === "string" &&
            /(?:^|\.)BridgeSetting\.(DefaultExportDirectory|RecoveryCopyLocation)$/.test(props.path);
        if (!owned) return h(Original, props);
        const activate = () => context.setHeader(props.props.displayName);
        return h("div", { className: "bb-directory-option-host", onMouseDownCapture: activate,
            onClickCapture: activate, onFocusCapture: activate },
            h(NativeDirectoryTitleContext.Provider, { value: quietContext }, h(Original, props)));
    };
}

const register = uiSlots => {
    uiSlots.extend("game-ui/menu/widgets/option-widget-renderer.tsx", "optionsWidgetComponents", components => ({
        ...components,
        "Game.UI.Widgets.DirectoryPickerField": withDirectoryTitle(components["Game.UI.Widgets.DirectoryPickerField"])
    }));
    uiSlots.append("GameTopLeft", ToolbarButton);
    uiSlots.append("Game", Panel);
    uiSlots.append("Game", ExportDialog);
    uiSlots.append("Game", ExportSuccessDialog);
    uiSlots.append("Game", UpdateNotice);
};

const hasCSS = true;
export { hasCSS, register as default };
