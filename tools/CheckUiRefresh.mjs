import fs from 'node:fs';
import vm from 'node:vm';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
// npm install --prefix <test-directory> react@18.2.0 react-dom@18.2.0 jsdom@26.1.0
// node tools/CheckUiRefresh.mjs <absolute test-directory>/package.json
const req=createRequire(process.argv[2]);
const React=req('react'), {JSDOM}=req('jsdom');
const dom=new JSDOM('<div id="root"></div>',{pretendToBeVisual:true});
globalThis.window=dom.window; globalThis.document=window.document; Object.defineProperty(globalThis,'navigator',{value:window.navigator,configurable:true});
globalThis.IS_REACT_ACT_ENVIRONMENT=true;
const {createRoot}=req('react-dom/client'), {act}=req('react-dom/test-utils');
const values=new Map(), bindings=new Map();
const noop=()=>{};
const native=React.forwardRef(({children,...props},ref)=>React.createElement('div',{ref,'data-scroll':'',className:props.className},children));
window.React=React;
window['cs2/ui']={Scrollable:native};
window['cs2/api']={bindValue:(group,key,fallback)=>{bindings.set(key,fallback);return key;},useValue:key=>values.has(key)?values.get(key):bindings.get(key),trigger:noop};
window['cs2/modding']={getModule:()=>({})};window['cs2/input']={FOCUS_DISABLED:0};
Object.defineProperty(window.HTMLElement.prototype,'clientWidth',{get(){return this.classList.contains('bb-grid')?600:100;}});
let boxReads=0;
window.HTMLElement.prototype.getBoundingClientRect=function(){boxReads++;return {width:this.classList.contains('bb-grid')?600:100,height:20};};
const observers=[];
window.ResizeObserver=class {constructor(fn){this.fn=fn;observers.push(this);} observe(){} disconnect(){this.disconnected=true;}};
const source=fs.readFileSync(new URL('../src/BridgeBuilder/UI/BridgeBuilder.mjs',import.meta.url),'utf8').replace('export { hasCSS, register as default };','globalThis.testUI={CardGrid,ScrollArea,NetworkPicker,CreateView,ManageView};');
const frames=new Map();let nextFrame=0;
const tick=now=>{const pending=[...frames.values()];frames.clear();pending.forEach(fn=>fn(now));};
Object.defineProperty(window.HTMLElement.prototype,'offsetWidth',{get(){return this.classList.contains('bb-card-name-run')?300:100;}});
Object.defineProperty(window.HTMLElement.prototype,'scrollWidth',{get(){return this.offsetWidth;}});
Object.defineProperty(window.HTMLElement.prototype,'offsetHeight',{get(){return 20;}});
const timers=new Map();let nextTimer=0;
const quietHost={
    console:{info:()=>assert.fail('unexpected UI info'),log:()=>assert.fail('unexpected UI log')},
    requestAnimationFrame:fn=>{frames.set(++nextFrame,fn);return nextFrame;},cancelAnimationFrame:id=>frames.delete(id),
    setTimeout:(fn,delay)=>{assert.equal(delay,150,'only viewport resize debounce is expected');timers.set(++nextTimer,fn);return nextTimer;},
    clearTimeout:id=>timers.delete(id)
};
const ctx=vm.createContext({window,React,...quietHost});vm.runInContext(source,ctx);
const {CardGrid,ScrollArea}=ctx.testUI;
const root=createRoot(document.getElementById('root'));
let items=Array.from({length:8},(_,i)=>({id:`id${i}`,prefabName:`id${i}`,name:`Name ${i}`,icon:`icon${i}.svg`,iconRatio:2}));
let filterKey='';
const render=()=>act(()=>root.render(React.createElement(ScrollArea,{filterKey},React.createElement(CardGrid,{items,selectedId:'id4',onSelect:noop,emptyText:'empty'}))));
values.set('CatalogLoading',true);let saved=items;items=[];render();assert(document.querySelector('.bb-spinner'));
items=saved;values.set('CatalogLoading',false);render();
const scroll=document.querySelector('[data-scroll]'), card=document.querySelectorAll('.bb-card')[4],img=card.querySelector('img');
scroll.scrollTop=142; card.focus();
tick(0);let previousTravel=0;
for(let i=0;i<10;i++) {values.set('CatalogLoading',i%2===0);items=items.map(x=>({...x}));render();assert.equal(document.querySelectorAll('.bb-card')[4],card);assert.equal(card.querySelector('img'),img);assert.equal(document.activeElement,card);assert.equal(scroll.scrollTop,142);
observers.filter(o=>!o.disconnected).forEach(o=>o.fn());tick((i+1)*100);
const travel=-parseFloat(card.querySelector('.bb-card-name-run').style.transform.slice(11));assert(travel>previousTravel,'binding refresh and same-size observers must not restart marquee');previousTravel=travel;}
items=[items[4],...items.filter(x=>x.id!=='id4')];render();assert.equal(document.querySelector('.bb-card'),card);assert.equal(card.querySelector('img'),img);assert.equal(document.activeElement,card);
items=items.filter(x=>x.id!=='id1');render();assert.equal(document.querySelector('.bb-card'),card);assert.equal(document.querySelectorAll('.bb-card').length,7);
filterKey='searched';render();assert.equal(document.querySelector('[data-scroll]'),scroll);assert.equal(scroll.scrollTop,0);assert.equal(document.querySelector('.bb-card'),card);
items=[];render();assert.equal(document.querySelector('.bb-empty').textContent,'empty');assert.equal(document.querySelector('.bb-spinner'),null);
items=saved;values.set('CatalogLoading',false);render();
const c=document.querySelector('.bb-card'), oldImage=c.querySelector('img');
act(()=>oldImage.dispatchEvent(new window.Event('error')));assert(c.querySelector('img').src.endsWith('BridgeBuilder.svg'));
items=items.map((x,i)=>i===0?{...x,icon:'new.svg'}:x);render();assert.equal(document.querySelector('.bb-card'),c);assert(c.querySelector('img').src.endsWith('new.svg'));
act(()=>observers.filter(x=>!x.disconnected).forEach(x=>x.fn()));assert.equal(document.querySelectorAll('.bb-card-cell').length,9);
act(()=>root.unmount());assert.equal(frames.size,0,'all animation and measurement callbacks released');
assert.equal(boxReads,0,'settled cards should not be remeasured for diagnostics');
assert.equal(timers.size,0);
console.log('PASS: cold/warm loading, 10 fresh binding revisions, cross-row sort, deletion, empty results, filter scroll reset, DOM/image/focus identity, icon recovery and resize.');

// Exercise both actual creation buttons and the React front/back image nodes.
// Only the native color controls and the host's binding and decoder events are simulated.
const requests = [];
const red = {r:1, g:0, b:0, a:1}, white = {r:1, g:1, b:1, a:1};
const controls = {
    classes: {},
    ColorCustomizeField: ({onChange}) => React.createElement('button', {className:'color', onClick:()=>onChange(red)}),
    IconButton: ({src,onSelect,disabled}) => React.createElement('button', {'data-icon':src, onClick:onSelect,disabled}),
};
window['cs2/modding'].getModule = (_,name) => controls[name] || native;
window['cs2/l10n'] = {useLocalization:()=>({translate:key=>key})};
window['cs2/api'].trigger = (_,action,payload) => requests.push({action,payload});
const previewContext = vm.createContext({window,React,...quietHost});
vm.runInContext(source,previewContext);
const panel = createRoot(document.getElementById('root'));
const recipe = {upperId:'road', styleId:'style'};
const key = 'road\n\nstyle\nopposite';
const snapshot = {key,selection:4,sequence:1,channels:7,colors:[red,white,white],
    principal:[white,white,white],overridden:true};
values.set('PanelOpen',true);
values.set('PreviewKey',key);
values.set('Appearance',JSON.stringify(snapshot));
const view = () => act(()=>panel.render(React.createElement(previewContext.testUI.CreateView, {
    decks:[{id:'road',name:'Road'}],styles:[{id:'style',name:'Style',supportsSingle:true}],draft:recipe
})));
view();
act(()=>{for(let i=0;i<8;i++)tick(i*16);});
assert.equal(timers.size,1,'expected one viewport update after measurement');
act(()=>{const pending=[...timers.values()];timers.clear();pending.forEach(fn=>fn());});
assert.equal(requests.at(-1).action,'PreviewViewportWidth');
assert.equal(requests.at(-1).payload,'100');
const buttons = document.querySelectorAll('.bb-create-actions button');
const click = button => act(()=>button.click());
for (const [index, action] of ['CreateBridge','CreateAndBuildBridge'].entries()) {
    const previous = requests.length;
    click(buttons[index]); click(buttons[index]);
    assert.equal(requests.length, previous + 1, 'Repeated submission in a single turn');
    await Promise.resolve();
    act(()=>buttons[index].dispatchEvent(new window.MouseEvent('click',{bubbles:true,detail:2})));
    assert.equal(requests.length, previous + 1, 'Second click of a double-click');
    click(document.querySelector('.color'));
    click(buttons[index]);
    assert.equal(requests.at(-1).action,action);
    assert.deepEqual(JSON.parse(requests.at(-1).payload.appearance).colors[0],red);
    click(document.querySelector('[data-icon$="Reset_Button.svg"]'));
    assert.equal(JSON.parse(requests.at(-1).payload).reset,true);
    click(buttons[index]); // No binding acknowledgement yet.
    assert.equal(requests.at(-1).action,action);
    assert.deepEqual(JSON.parse(requests.at(-1).payload.appearance),{},'Reset must request the principal palette');
    click(document.querySelectorAll('.color')[1]);
    click(buttons[index]);
    assert.deepEqual(JSON.parse(requests.at(-1).payload.appearance).colors,[white,red,white],
        'Editing secondary before the reset reply must preserve principal values in both other channels');
}
values.set('Appearance',JSON.stringify({...snapshot,sequence:10,colors:[white,white,white],overridden:false}));
view(); click(buttons[0]);
assert.deepEqual(JSON.parse(requests.at(-1).payload.appearance).colors[0],white);

const show = image => {values.set('PreviewImage',image); view();};
const images = () => [...document.querySelectorAll('.bb-preview-image img')];
const front = () => images().find(node=>node.style.opacity==='1');
const back = () => images().find(node=>node.style.opacity==='0');
const decode = (node,event='load') => act(()=>node.dispatchEvent(new window.Event(event)));
let shown;
for (const image of ['A','B','A','C']) {
    const previous = images().find(node=>node.getAttribute('src')===image);
    show(image);
    assert.equal(front(),shown,'front disappeared before decode');
    const next = back();
    assert.equal(next.getAttribute('src'),image);
    assert.notEqual(next,previous,'an unchanged src on a retained node emits no load event');
    decode(next); shown=next;
    assert.equal(front(),shown);
}
show('D'); const intermediate = back();
show('C'); decode(intermediate);
assert.equal(front(),shown,'Reset to the displayed image must ignore an obsolete decoder completion');
decode(intermediate,'error');
assert.equal(front(),shown,'A late decode failure must leave the displayed image intact');
show('D'); const obsolete = back();
show('E'); decode(obsolete,'error');
assert.equal(front(),shown);
assert.equal(back().getAttribute('src'),'E','newer frame lost after previous decode failed');
decode(obsolete); assert.equal(front(),shown,'late callback replaced the current front');
decode(back()); assert.equal(front().getAttribute('src'),'E');
const settledReads=boxReads;
act(()=>{for(let i=0;i<30;i++)tick(1000+i*16);});
assert.equal(boxReads,settledReads,'switching preview images must not start another presentation scan');
for (const [styleId, variantId] of [['Quay','QuayMedium01'],['Pier','Ferry Pier'],['Dam','Hydroelectric_Power_Plant_01 Dam']]) {
    requests.length=0;
    const upperId='Road "A"';
    act(()=>panel.render(React.createElement(previewContext.testUI.CreateView, {
        key:styleId, decks:[{id:upperId,name:upperId}],
        styles:[{id:styleId,name:styleId,supportsSingle:true,variants:[{id:variantId,name:variantId}]}],
        draft:{upperId,styleId,variantId}
    })));
    for (const button of document.querySelectorAll('.bb-create-actions button')) click(button);
    const recipes=requests.filter(r=>/^(PreviewBridge|CreateBridge|CreateAndBuildBridge)/.test(r.action));
    assert.deepEqual(recipes.map(r=>r.action),['PreviewBridge','CreateBridge','CreateAndBuildBridge']);
    for(const {payload} of recipes) {
        assert.equal(typeof payload,'object');
        const data=payload;
        assert.equal(typeof data.appearance,'string');
        assert.equal(Object.keys(data).length,6);
        assert.equal(data.upperDeckId,upperId);
        assert.equal(data.styleId,styleId+'\n'+variantId);
        assert.equal(data.lowerDeckOpposite,true);
    }
}
console.log('PASS: Quay, Pier and Dam preview and creation use the published six-field recipe.');
act(()=>panel.unmount());
assert.equal(frames.size,0);
assert.equal(timers.size,0);
console.log('PASS: immediate Reset/Create and Reset/Create-and-build, fresh drafts, repeated PNG, delayed decode and error recovery.');
