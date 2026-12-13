// UI state regression only; no bridge geometry or synthetic mesh tests.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';

const source = fs.readFileSync(new URL('../src/BridgeBuilder/UI/BridgeBuilder.mjs', import.meta.url), 'utf8');
const values = { CatalogLoading: true };
// Preserve hook state across renders of the same grid. This fixture has no DOM.
const refs = [];
let refIndex;
const context = vm.createContext({ window: {
    React: {
        createElement: (type, props, ...children) => ({ type, props, children }),
        useRef: initial => refs[refIndex++] ??= { current: initial },
        useLayoutEffect: () => {}
    },
    'cs2/ui': {},
    'cs2/api': {
        bindValue: (_group, key, fallback) => ({ key, fallback }),
        useValue: binding => values[binding.key] ?? binding.fallback
    },
    'cs2/modding': { getModule: () => ({}) },
    'cs2/input': { FOCUS_DISABLED: 0 }
} });
vm.runInContext(source.replace('export { hasCSS, register as default };', ''), context);
const render = items => {
    refIndex = 0;
    context.items = items;
    return vm.runInContext('CardGrid({ items, emptyText: "EMPTY" })', context);
};
function checkColdLoad() {
    const result = render([]);
    assert.equal(result.props.className, 'bb-list-loading');
    assert.equal(result.props['aria-busy'], true);
    assert.equal(result.children[0].props.className, 'bb-spinner');
}
checkColdLoad();
const existing = [{ id: 'existing', name: 'Existing bridge' }];
const refreshing = render(existing);
assert.equal(refreshing.props.className, 'bb-grid');
assert.equal(refreshing.props['aria-busy'], true);
assert.equal(refreshing.children[0][1].props.key, 'item:existing');
assert.equal(render([]).props.className, 'bb-empty');
values.CatalogLoading = false;
assert.equal(render([]).props.className, 'bb-empty');
assert.equal(render([]).children[0], 'EMPTY');
assert.equal(render([{ id: 'ready', name: 'Ready' }]).props.className, 'bb-grid');
values.CatalogLoading = true;
assert.equal(render([]).props.className, 'bb-empty');
refs.length = 0; // A new mount has no previous publication.
checkColdLoad();
console.log('Catalog UI checks passed: initial loading, refresh, populated, and genuinely empty states.');
