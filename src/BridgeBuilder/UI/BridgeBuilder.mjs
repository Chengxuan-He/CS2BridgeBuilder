/*!
 * Cities: Skylines II UI Module
 * Id: BridgeBuilder
 * Author: BridgeBuilder
 * Version: 26.12.13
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
const exportSuccessPathBinding = api.bindValue(MOD, "ExportSuccessPath", "");
const exportBrowserBinding = api.bindValue("BridgeBuilderExportBrowser", "children", []);
const exportBrowserOpenBinding = api.bindValue(MOD, "ExportBrowserOpen", false);
const exportFolderBinding = api.bindValue(MOD, "ExportFolder", "");
const exportPathBinding = api.bindValue(MOD, "ExportPath", "");
const exportBusyBinding = api.bindValue(MOD, "ExportBusy", false);

const titleBinding = api.bindValue(MOD, "Title", "BridgeBuilder");
const panelOpenBinding = api.bindValue(MOD, "PanelOpen", false);
const decksBinding = api.bindValue(MOD, "Decks", []);
const stylesBinding = api.bindValue(MOD, "Styles", []);
const bridgesBinding = api.bindValue(MOD, "Bridges", []);
const renameFailureBinding = api.bindValue(MOD, "RenameFailure", {});
const catalogLoadingBinding = api.bindValue(MOD, "CatalogLoading", true);
const previewImageBinding = api.bindValue(MOD, "PreviewImage", "");
const previewStatusBinding = api.bindValue(MOD, "PreviewStatus", "");
const previewKeyBinding = api.bindValue(MOD, "PreviewKey", "");
const previewLoadingBinding = api.bindValue(MOD, "PreviewLoading", false);

// English fallback is kept in sync with RuntimeUiText by the localization check.
const defaultText = {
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

const layoutReports = new WeakMap();
function reportLayout(kind, element, parent) {
    // Bounded capture for the reported Cohtml-only layout fault, not a validator.
    const count = layoutReports.get(element) || 0;
    if (count >= 3) return;
    layoutReports.set(element, count + 1);
    const box = node => {
        const r = node.getBoundingClientRect();
        const css = window.getComputedStyle(node);
        return { x: r.left, y: r.top, width: r.width, height: r.height, clientWidth: node.clientWidth, offsetWidth: node.offsetWidth,
            style: node.getAttribute("style"), position: css.position, overflow: css.overflow, fontSize: css.fontSize };
    };
    console.info("[BridgeBuilder.Layout] " + JSON.stringify({ kind, parent: box(parent), element: box(element),
        cards: kind === "cards" ? Array.from(element.children).filter(cell => cell.firstElementChild).slice(0, 3)
            .map(cell => ({ cell: box(cell), button: box(cell.firstElementChild),
                title: box(cell.firstElementChild.querySelector(".bb-card-name")) })) : undefined }));
}

const presentationReports = new WeakMap();
function tracePresentation(kind, element) {
    // One bounded opening/image handoff trace per element. Observe existing UI;
    // do not validate it or change rendering based on these observations.
    if (!element || presentationReports.has(element)) return () => {};
    presentationReports.set(element, true);
    let frame = 0, tick = 0;
    const samples = [];
    let reported = false;
    const flush = reason => { if (!reported) { reported = true; console.info("[BridgeBuilder.Presentation] " + JSON.stringify({ kind, reason, samples })); } };
    const read = node => {
        const css = window.getComputedStyle(node), r = node.getBoundingClientRect();
        return { className: node.className, x: r.left, y: r.top, width: r.width, height: r.height,
            opacity: css.opacity, visibility: css.visibility, transform: css.transform,
            complete: node.tagName === "IMG" ? node.complete : undefined };
    };
    const sample = () => {
        samples.push({ tick: tick++, time: performance.now(), element: read(element),
            children: Array.from(element.children).slice(0, 3).map(read) });
        if (tick < 24) frame = requestAnimationFrame(sample);
        else flush("completed");
    };
    frame = requestAnimationFrame(sample);
    return () => { cancelAnimationFrame(frame); flush("disposed-or-replaced"); };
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
            if (stable >= 2) { grid.style.visibility = "visible"; reportLayout("cards", grid, grid.parentElement); }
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

function ModelPreview({ upperId = "", lowerId = "", styleId = "", prefabName = "", lowerDeckOpposite = true, ready }) {
    const t = useText();
    const image = api.useValue(previewImageBinding);
    const status = api.useValue(previewStatusBinding);
    const loading = api.useValue(previewLoadingBinding);
    const resultKey = api.useValue(previewKeyBinding);
    const [imageError, setImageError] = React.useState(false);
    const [front, setFront] = React.useState(0);
    const [frames, setFrames] = React.useState([{ key: "", image: "" }, { key: "", image: "" }]);
    const pendingFrame = React.useRef(null);
    const framesRef = React.useRef(frames);
    framesRef.current = frames;
    const [imageSize, setImageSize] = React.useState({ width: 0, height: 0 });
    const frameRef = React.useRef(null);
    const [physicalWidth, setPhysicalWidth] = React.useState(0);
    const [viewportReady, setViewportReady] = React.useState(false);
    React.useEffect(() => image ? tracePresentation("preview-image", frameRef.current) : undefined, [image]);
    React.useEffect(() => setImageError(false), [image]);
    React.useEffect(() => {
        let frame = null, previous = "", remaining = 0;
        const measure = () => {
            const element = frameRef.current;
            const width = element?.getBoundingClientRect().width;
            if (!(width > 0)) { setPhysicalWidth(0); return; }
            // Cohtml resolves absolute percentage heights against the content
            // box, not the padding box. Give both frame and image a REAL height;
            // do not reserve space with height:0 + padding-top and a 100% image.
            const ratio = window.devicePixelRatio;
            setPhysicalWidth(Math.max(64, Math.min(2048, Math.ceil(width * ratio / 2) * 2)));
            setImageSize(previous => previous.width === width ? previous :
                { width, height: width * 512 / 1024 });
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
        if (!physicalWidth) return;
        const timer = setTimeout(() => trigger("PreviewViewportWidth", String(physicalWidth)), 150);
        return () => clearTimeout(timer);
    }, [physicalWidth]);
    const key = prefabName ? `existing\n${prefabName}` : `${upperId}\n${lowerId}\n${styleId}\n${lowerDeckOpposite ? "opposite" : "same"}`;
    React.useEffect(() => {
        // Publish selection/palette immediately. The backend owns asynchronous
        // geometry; measured viewport updates can resize its retained renderer.
        trigger("ClearPreview");
        if (ready) prefabName
            ? trigger("PreviewExistingBridge", prefabName)
            : trigger("PreviewBridge", { upperDeckId: upperId, lowerDeckId: lowerId, styleId,
                displayName: "", lowerDeckOpposite, appearance: "" });
        return () => {
            trigger("ClearPreview");
        };
    }, [upperId, lowerId, styleId, prefabName, lowerDeckOpposite, ready]);
    const selectionRef = React.useRef(key);
    selectionRef.current = key;
    const current = ready && resultKey === key;
    const imageReady = ready && frames[front].key === key && !!frames[front].image && imageSize.width > 0 && viewportReady;
    React.useEffect(() => {
        if (!current || !image || pendingFrame.current !== null || frames[front].image === image) return;
        const back = 1 - front;
        pendingFrame.current = back;
        setFrames(previous => previous.map((value, index) => index === back ? { key, image } : value));
    }, [image, current, key, front, frames]);
    React.useEffect(() => {
        pendingFrame.current = null;
        setFrames([{ key: "", image: "" }, { key: "", image: "" }]);
    }, [key]);
    // No text (including a broken image's alt text) is drawn in the frame.
    // Failures stop the spinner; error dialogs and logging are handled by the backend.
    const failure = !current ? "" : imageError ? t("PreviewImageFailed") : !loading && !image ? status : "";
    const spinning = ready && !failure && !imageReady;
    return h("div", { className: "bb-preview bb-model-preview" },
        h("div", { className: "bb-preview-image", ref: frameRef, "aria-label": t("PreviewAlt"), "aria-busy": spinning,
            style: imageSize.width > 0 ? { height: `${imageSize.height}px` } : undefined },
            frames.map((frame, index) => frame.image && frame.key === key && imageSize.width > 0 ? h("img", {
                key: index, src: frame.image, width: 1024, height: 512, alt: "",
                style: { width: `${imageSize.width}px`, height: `${imageSize.height}px`,
                    position: "absolute", top: 0, left: 0, opacity: imageReady && index === front ? 1 : 0 },
                onLoad: () => {
                    if (selectionRef.current !== frame.key || pendingFrame.current !== index || framesRef.current[index].image !== frame.image) return;
                    pendingFrame.current = null; setFront(index);
                },
                onError: () => {
                    if (selectionRef.current !== frame.key || pendingFrame.current !== index || framesRef.current[index].image !== frame.image) return;
                    pendingFrame.current = null; setImageError(true);
                    trigger("PreviewImageFailed", frame.key, frame.image);
                } }) : null),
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

function positionAppearancePanel(panel) {
    // The containing block starts inside its border; offsetWidth includes its
    // complete outer width and ignores the child's native entrance transform.
    const parent = panel.parentElement;
    panel.style.left = `${-panel.offsetWidth - parent.offsetWidth * .05 - parent.clientLeft}px`;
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
    React.useEffect(() => tracePresentation(attached ? "appearance-create" : "appearance-manage", appearanceRef.current), []);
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
        window.addEventListener("resize", schedule); measure(); schedule();
        const report = setTimeout(() => reportLayout("appearance", appearanceRef.current, appearanceRef.current.parentElement), 350);
        return () => { cancelled = true; clearTimeout(report); if (frame !== null) cancelAnimationFrame(frame); observer?.disconnect(); window.removeEventListener("resize", schedule); };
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
        if (!reset) onDraft({ ...snapshot, colors: palette });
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
    const icon = (name, action, tooltip, disabled = false) => h(NativeAppearanceTooltip, { tooltip },
        h(NativeAppearanceButton, { src: `Media/Game/Icons/NewUI/${name}.svg`, tinted: true,
            className: nativeAppearanceTheme.actionButton, theme: nativeAppearanceTheme,
            onSelect: action, disabled }));
    const content = h("div", { ref: appearanceRef,
        className: attached ? "bb-appearance bb-appearance-attached" : "bb-appearance bb-appearance-embedded",
        style: attached ? { ...placement, visibility: ready ? "visible" : "hidden" } : undefined },
        h(ScrollArea, { className: "bb-appearance-scroll", filterKey: selectionKey,
            style: attached ? { height: `${contentHeight}px`, flex: "0 0 auto" } : undefined },
        h("div", { ref: contentRef, className: `bb-appearance-content ${nativePanelTheme.content}` },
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
                icon("Reset_Button", () => { dirty.current = false; send(latest.current, true, true); },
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

    const create = buildAfterCreate => {
        if (!ready) return;
        trigger(buildAfterCreate ? "CreateAndBuildBridge" : "CreateBridge", {
            upperDeckId: upperId, lowerDeckId: doubleDeck ? lowerId : "", styleId, lowerDeckOpposite,
            displayName: displayName.trim() || defaultName,
            appearance: JSON.stringify(appearanceDraft.current || JSON.parse(appearance))
        });
    };

    return h("div", { className: "bb-workspace" },
        h("section", { className: "bb-road-column" },
            h(NetworkPicker, { key: "upper", decks, selectedId: upperId, onOpenRoadBuilder: openRoadBuilder,
                onSelect: item => setUpperId(item.id), title: doubleDeck ? t("UpperPicker") : t("NetworkPicker") }),
            doubleDeck ? h(NetworkPicker, { key: "lower", decks, selectedId: lowerId, onOpenRoadBuilder: openRoadBuilder,
                onSelect: item => setLowerId(item.id), title: t("LowerPicker") }) : null),
        h("section", { className: "bb-right" },
            h(BridgeAppearance, { attached: true, onDraft: value => { appearanceDraft.current = value; }, selectionKey: upperId + '\n' + (doubleDeck ? lowerId : '') + '\n' + styleId + '\n' + (lowerDeckOpposite ? 'opposite' : 'same') }),
            h(ModelPreview, { upperId, lowerId: doubleDeck ? lowerId : "", styleId, lowerDeckOpposite, ready }),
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
                    h("button", { disabled: !ready, onClick: () => create(false) }, t("Create")),
                    h("button", { className: "bb-primary", disabled: !ready, onClick: () => create(true) }, t("CreateBuild"))))));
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
            h(ModelPreview, { prefabName: selected.prefabName, ready: !!selected.prefabName }),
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
    // Only creation has an appearance exit transition; management closes immediately.
    return h(NativeTransitionCoordinator, { in: open },
        h(NativeClassNameTransition, { enterDuration: 0, exitDuration: view === "create" ? 150 : 0 },
        h("div", { className: open ? "bb-panel" : "bb-panel bb-panel-closing" },
        h("header", { className: "bb-header" },
            h("div", { className: "bb-title" }, h("span", { className: "bb-white-icon", "aria-hidden": true }), h("span", null, title)),
            h("nav", null,
                h("button", { title: t("CreateTab"), className: view === "create" ? "bb-active" : "", onClick: () => setView("create") }, t("CreateTab")),
                h("button", { title: t("ManageTab"), className: view === "manage" ? "bb-active" : "", onClick: () => setView("manage") }, t("ManageTab"))),
            h("button", { className: "bb-close", title: t("Close"), "aria-label": t("Close"), onClick: () => trigger("TogglePanel") }, "×")),
        view === "create" ? h(CreateView, { decks, styles, draft, onSaveDraft: setDraft }) : open ? h(ManageView, { bridges, styles }) : null)));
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
};

const hasCSS = true;
export { hasCSS, register as default };
