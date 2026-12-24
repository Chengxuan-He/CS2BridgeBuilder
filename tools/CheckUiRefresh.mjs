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
const source=fs.readFileSync(new URL('../src/BridgeBuilder/UI/BridgeBuilder.mjs',import.meta.url),'utf8').replace('export { hasCSS, register as default };','globalThis.testUI={CardGrid,ScrollArea,NetworkPicker,CreateView,ManageView,PreviewDetail,Panel};');
const frames=new Map();let nextFrame=0;
const tick=now=>{const pending=[...frames.values()];frames.clear();pending.forEach(fn=>fn(now));};
Object.defineProperty(window.HTMLElement.prototype,'offsetWidth',{get(){return this.classList.contains('bb-card-name-run')?300:100;}});
Object.defineProperty(window.HTMLElement.prototype,'scrollWidth',{get(){return this.offsetWidth;}});
Object.defineProperty(window.HTMLElement.prototype,'offsetHeight',{get(){return 20;}});
const timers=new Map();let nextTimer=0;
const quietHost={
    console:{info:()=>assert.fail('unexpected UI info'),log:()=>assert.fail('unexpected UI log')},
    requestAnimationFrame:fn=>{frames.set(++nextFrame,fn);return nextFrame;},cancelAnimationFrame:id=>frames.delete(id),
    setTimeout:(fn,delay)=>{assert.equal(delay,150,'unexpected preview timer');timers.set(++nextTimer,fn);return nextTimer;},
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
let editName;
const controls = {
    TextInput: ({onChange,maxLength})=>{if(maxLength===250)editName=onChange;return null;},
    TransitionCoordinator: ({in:show,children}) => show ? children : null,
    Panel: React.forwardRef(({children,header,className,contentClassName,transition,allowFocusExit},ref) => {
        assert.equal(allowFocusExit,true);
        assert.notEqual(transition,controls.classes);
        return React.createElement('article',{ref,className},header,React.createElement('div',{className:contentClassName},children));
    }),
    classes: {},
    ColorCustomizeField: ({onChange}) => React.createElement('button', {className:'color', onClick:()=>onChange(red)}),
    IconButton: ({src,onSelect,disabled}) => React.createElement('button', {'data-icon':src, onClick:onSelect,disabled}),
};
window['cs2/modding'].getModule = (_,name) => controls[name] || native;
window['cs2/l10n'] = {useLocalization:()=>({translate:key=>key})};
window['cs2/api'].trigger = (_,action,payload,width) => requests.push({action,payload,width});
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
assert.deepEqual(requests.at(-1),{action:'PreviewViewport',payload:'',width:'100x20'});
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
const highlight = () => document.querySelector('.bb-preview-image .bb-preview-highlight');
assert(!highlight());
const enterClicks = () => requests.filter(r=>r.action==='EnterPreview').length;
const clickPreview = () => click(document.querySelector('.bb-preview-image'));
clickPreview();
assert.equal(enterClicks(),0);
values.set('PreviewReadyToken','4');
let shown;
for (const image of ['A','B','A','C']) {
    const previous = images().find(node=>node.getAttribute('src')===image);
    show(image);
    assert.equal(front(),shown,'front disappeared before decode');
    const next = back();
    assert.equal(next.getAttribute('src'),image);
    assert.notEqual(next,previous,'an unchanged src on a retained node emits no load event');
    if (!shown) {
        clickPreview();
        assert(!highlight(), 'loading image offers hover');
        assert.equal(enterClicks(),0,'entry before first decode');
    }
    decode(next); shown=next;
    if (!previous && image==='A' && !enterClicks()) {
        document.querySelector('.bb-preview-image').getBoundingClientRect=()=>({left:1200,top:90,width:600,height:300});
        const surface = document.querySelector('.bb-preview-image');
        const move = type => act(()=>surface.dispatchEvent(new window.MouseEvent(type,{bubbles:true})));
        move('mouseover');
        assert(highlight().classList.contains('bb-highlight-on'));
        move('mouseout');
        assert(!highlight().classList.contains('bb-highlight-on'));
        const bounds = document.createElement('div');
        bounds.className='bb-detail-anchor';
        bounds.getBoundingClientRect=()=>({width:1900,height:883});
        document.body.appendChild(bounds);
        clickPreview();
        assert.equal(requests.at(-1).width,'4|1766x883');
        bounds.remove();
        assert(highlight(), 'ready image missing hover');
        assert.equal(enterClicks(),1,'ready preview did not open');
        values.set('PreviewLoading',true); view(); clickPreview();
        assert(!highlight(), 'stale image offers hover');
        assert.equal(enterClicks(),1,'loading preview opened');
        values.set('PreviewLoading',false); view();
    }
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
const live = 'live://bridgebuilder/bridgebuilder-preview-test';
show(live); decode(back());
const retained = front();
show(live);
assert.equal(front(), retained, 'stable texture URL replaced its image node');
assert.equal(front().getAttribute('src'),live);
assert.equal(vm.runInContext('previewEntry.bridgeName',previewContext),'Style·Road');
act(()=>editName({target:{value:'  New $& {0} 桥  '}}));
clickPreview();
assert.equal(vm.runInContext('previewEntry.bridgeName',previewContext),'New $& {0} 桥');
assert.equal(front(),retained);
const settledReads=boxReads;
act(()=>{for(let i=0;i<30;i++)tick(1000+i*16);});
assert.equal(boxReads,settledReads,'switching preview images must not start another presentation scan');
for (const styleId of ['Quay','QuayShallow','QuayDeep','Pier','LeisurePier02','LeisurePier03','LeisurePier04','FerryPier','FishingPier','OilPier','Dam']) {
    requests.length=0;
    const upperId='Road "A"';
    act(()=>panel.render(React.createElement(previewContext.testUI.CreateView, {
        key:styleId, decks:[{id:upperId,name:upperId}],
        styles:[{id:styleId,name:styleId,supportsSingle:true}],
        draft:{upperId,styleId}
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
        assert.equal(data.styleId,styleId);
        assert.equal(data.lowerDeckOpposite,true);
    }
}
console.log('PASS: Quay, Pier and Dam preview and creation use the published six-field recipe.');
window['cs2/ui'].Button = ({onSelect,children,disabled}) => React.createElement('button',{onClick:onSelect,disabled},children);
const detail = () => act(()=>panel.render(React.createElement(previewContext.testUI.Panel)));
detail();
const main = document.querySelector('.bb-panel');
assert(main);
assert.equal(document.querySelector('.bb-detail-content'),null);
window.HTMLElement.prototype.getBoundingClientRect=function(){
    return this.classList.contains("bb-detail-anchor") ? {width:0,height:0} : {width:100,height:20};
};
values.set('PreviewDetailToken','4/1');
values.set('PreviewDetailImage','');
detail();
assert.equal(document.querySelector('.bb-detail-content img'),null);
assert.equal(document.querySelector('.bb-detail-controls'),null);
const viewport = document.querySelector('.bb-detail-viewport');
const anchor = document.querySelector('.bb-detail-anchor');
const motion = document.querySelector('.bb-detail-motion');
anchor.getBoundingClientRect=()=>({width:0,height:0});
act(()=>tick(0));
assert(!requests.some(r=>r.action==='PreviewViewport'&&r.payload==='4/1'));
anchor.getBoundingClientRect=()=>({width:1900,height:883});
motion.parentElement.getBoundingClientRect=()=>({left:200,top:210,width:1766,height:883});
Object.defineProperty(window,'devicePixelRatio',{value:2,configurable:true});
act(()=>tick(16));
assert.equal(motion.parentElement.style.left,'67px');
assert.equal(motion.parentElement.style.top,'0px');
assert.equal(motion.parentElement.style.height,'883px');
assert(requests.some(r=>r.action==='PreviewViewport'&&r.payload==='4/1'&&r.width==='3532x1766'));
values.set('PreviewDetailImage','fresh-detail');
detail();
const fresh = document.querySelector('.bb-detail-content img');
assert.equal(fresh.getAttribute('src'),'fresh-detail');
assert(!main.classList.contains('bb-main-hidden'));
assert(motion.classList.contains('bb-detail-pending'));
decode(fresh);
assert(!main.classList.contains('bb-main-hidden'));
values.set("PreviewModel","live://bridgebuilder/model");
detail();
const decodeNav=()=>decode(document.querySelector('.bb-view-cube img'));
const decodeAxes=()=>decode(document.querySelector('.bb-detail-axes img'));
decodeNav();
assert(!main.classList.contains('bb-main-hidden'));
decodeAxes();
assert(main.classList.contains('bb-main-hidden'));
assert(!motion.classList.contains('bb-detail-pending'));
assert(document.querySelector('.bb-detail-header > span').previousElementSibling.matches('.bb-white-icon[aria-hidden="true"]'));
const previewTitle=()=>document.querySelector('.bb-detail-header > span').textContent;
assert.equal(previewTitle(),'Preview - New $& {0} 桥');
values.set('Texts',{...bindings.get('Texts'),PreviewTitle:'预览 - {0}'});
detail();
assert.equal(previewTitle(),'预览 - New $& {0} 桥');
values.delete('Texts');
assert.match(motion.style.transform,/translate\(1000px,-120px\) scale\(0\.339/);
const bar = document.querySelector('.bb-detail-controls');
const floating = document.querySelector('.bb-detail-navigator');
assert.equal(floating.parentElement,motion.parentElement);
assert.equal(floating.tagName,'DIV','native panel adds a rectangular backdrop');
assert.equal(floating.firstElementChild,document.querySelector('.bb-view-cube'));
assert.equal(floating.style.opacity,'0');
assert.equal(document.querySelector('.bb-detail-axes').style.opacity,'0');
assert.equal(bar.style.opacity,'0');
assert.equal(bar.style.transform,'');
act(()=>tick(32));
act(()=>tick(162));
assert.equal(bar.style.opacity,'0.875');
assert.equal(floating.style.opacity,bar.style.opacity);
assert.equal(floating.style.transform,'');
assert.equal(document.querySelector('.bb-detail-axes').style.opacity,bar.style.opacity);
assert.equal(bar.style.transform,'');
assert.match(motion.style.transform,/translate\(125px,-15px\)/);
act(()=>tick(292));
assert.equal(bar.style.opacity,'1');
assert.equal(document.querySelector('.bb-detail-axes').style.opacity,'1');
assert.equal(floating.style.opacity,bar.style.opacity);
assert.equal(bar.style.transform,'');
assert.equal(motion.style.transform,'none');
assert.equal(document.querySelector('.bb-detail-content img'),fresh);
const cube = () => document.querySelector('.bb-view-cube');
assert(cube());
assert(!cube().querySelector('.bb-axis-tip, .bb-cube-label'));
values.set("PreviewModel","live://bridgebuilder/model");
const targets = new Set();
const pick = (x,y,type="click") => {
    const surface = cube().querySelector(".bb-cube-model");
    surface.getBoundingClientRect=()=>({left:10,top:20,width:312,height:272});
    act(()=>surface.dispatchEvent(new window.MouseEvent(type,{bubbles:true,clientX:166+x,clientY:156+y})));
};
detail();
const beforeAxes = requests.length;
const indicator = cube().querySelector('img');
assert(indicator && !cube().querySelector('button'));
assert.equal(document.querySelector('.bb-detail-axes img').src, indicator.src);
for (const type of ["mousemove","click"]) {
    act(()=>indicator.dispatchEvent(new window.MouseEvent(type,{bubbles:true,clientX:234,clientY:392})));
}
assert.deepEqual(requests.slice(beforeAxes).map(r=>r.action),["PreviewPointerEnter"]);
const hitSurface = cube().querySelector(".bb-cube-model");
assert(floating.contains(hitSurface) && !viewport.contains(hitSurface));
for (const [from,to] of [[hitSurface,viewport],[viewport,hitSurface]]) {
    act(()=>from.dispatchEvent(new window.MouseEvent("mouseout",{bubbles:true,relatedTarget:to})));
}
assert.equal(requests.length,beforeAxes+1,"crossing floating panel retains viewport input");
for (const type of ["mousemove","click"]) {
    act(()=>hitSurface.dispatchEvent(new window.MouseEvent(type,{bubbles:true,clientX:166,clientY:156,button:1,buttons:4})));
}
assert.equal(requests.length,beforeAxes+1,"middle drag must not pick or release the camera");
pick(0,0,"mousemove");
assert.equal(requests.at(-1).action,"PreviewHover");
assert.equal(requests.at(-1).width,"view:110");
const beforeMiss = requests.length;
pick(145,120);
assert.equal(requests.length,beforeMiss);
for (const q of [[0,0,0,1],[0,1,0,0],[.5,.5,-.5,.5],[.5,-.5,.5,.5],
    [0,.707107,0,.707107],[0,-.707107,0,.707107],[.707107,0,0,.707107],[-.707107,0,0,.707107]]) {
    values.set("PreviewRotation",q);
    detail();
    for (const x of [-55,0,55]) for (const y of [-55,0,55]) {
        pick(x,y);
        assert.equal(requests.at(-1).action,'PreviewCamera');
        assert.equal(requests.at(-1).payload,'4/1');
        targets.add(requests.at(-1).width);
    }
}
assert.equal(targets.size,26);
assert(!targets.has('view:111'));
values.set('PreviewCameraState','view-parallel');
detail();
const lockedCount = requests.length;
pick(0,0);
assert.equal(requests.length,lockedCount);

assert.deepEqual([...document.querySelectorAll('.bb-detail-header button')].map(b=>b.disabled),[true,true,true,false]);
values.set('PreviewCameraState','parallel');
detail();
const buttonsDetail = document.querySelectorAll('.bb-detail-header button');
assert.equal(buttonsDetail.length,4);
values.set('PreviewCameraState', 'dolly-perspective');
detail();
assert.deepEqual([...buttonsDetail].map(b=>b.disabled), [false,false,true,false]);
const beforeReset = requests.length;
click(buttonsDetail[2]);
assert.equal(requests.length, beforeReset);
values.set('PreviewCameraState', 'reset-perspective');
detail();
assert.deepEqual([...buttonsDetail].map(b=>b.disabled), [true,true,true,false]);
for (const b of [...buttonsDetail].slice(0,3)) click(b);
assert.equal(requests.length, beforeReset);
values.set('PreviewCameraState', 'parallel');
detail();
assert(!buttonsDetail[2].disabled);
assert.equal(document.querySelectorAll('.bb-detail-header button .bb-camera-label').length,3);
for (const [i,action] of [[1,'perspective'],[2,'reset'],[0,'parallel']]) {
    click(buttonsDetail[i]);
    assert.deepEqual(requests.at(-1),{action:'PreviewCamera',payload:'4/1',width:action});
}
anchor.getBoundingClientRect=()=>({width:1660,height:850});
act(()=>window.dispatchEvent(new window.Event('resize')));
act(()=>{const pending=[...timers.values()];timers.clear();pending.forEach(fn=>fn());});
assert(requests.some(r=>r.action==='PreviewViewport'&&r.payload==='4/1'&&r.width==='3320x1700'));
values.set('PreviewDetailImage','detail-resized');
detail();
assert.equal(fresh.style.opacity,'1');
const resizedDetail = document.querySelectorAll('.bb-detail-content img')[1];
assert.equal(resizedDetail.style.opacity,'0');
decode(resizedDetail);
assert.equal(document.querySelector('.bb-detail-content img'),resizedDetail);
assert.equal(resizedDetail.style.opacity,'1');
assert.equal(motion.style.transform,'none');
assert.equal(document.querySelector('.bb-detail-layer'),null);
act(()=>hitSurface.dispatchEvent(new window.MouseEvent("mouseout",{bubbles:true})));
assert.equal(requests.at(-1).action,'PreviewPointerLeave');
const hover = type => act(()=>viewport.dispatchEvent(new window.MouseEvent(type,{bubbles:true})));
hover('mouseover');
assert.equal(requests.at(-1).action,'PreviewPointerEnter');
const entered=requests.length;
hover('mousemove');
assert.equal(requests.length,entered);
hover('mouseout');
assert.equal(requests.at(-1).action,'PreviewPointerLeave');
hover('mouseover');
act(()=>window.dispatchEvent(new window.Event('blur')));
assert.equal(requests.at(-1).action,'PreviewPointerLeave');
hover('mousemove');
values.set('PreviewCameraState', 'reset-parallel');
detail();
const closeStart = requests.length;
click(buttonsDetail[3]);
assert.deepEqual(requests.slice(closeStart).map(r=>r.action), ['ExitPreview','PreviewPointerLeave']);
assert.equal(requests[closeStart].payload,'4/1');
assert.equal(document.querySelector('.bb-detail-anchor .bb-detail-controls'),null);
assert.equal(document.querySelector('.bb-detail-navigator'),null);
assert.equal(document.querySelector('.bb-detail-content'),null);
assert(!main.classList.contains('bb-main-hidden'));
detail();
assert.equal(document.querySelector('.bb-detail-content'),null);
values.set('PreviewDetailToken','');
values.set('PreviewDetailImage','');
detail();
assert.equal(document.querySelector('.bb-detail-closing'),null);
assert.equal(document.querySelector('.bb-detail-content'),null);
assert.equal(document.querySelector('.bb-panel'),main);
assert(!main.classList.contains('bb-main-hidden'));
assert.equal(requests.length,closeStart+2);
detail();
assert.equal(document.querySelector('.bb-detail-content'),null);
values.set('PreviewDetailToken','4/2');
values.set('PreviewDetailImage','second-visit');
detail();
const late = document.querySelector('.bb-detail-content img');
assert(!main.classList.contains('bb-main-hidden'));
values.set('PreviewDetailToken','');
values.set('PreviewDetailImage','');
detail();
decode(late);
assert(!main.classList.contains('bb-main-hidden'));
assert.equal(document.querySelector('.bb-detail-content'),null);
// Closing partway must not snap to the fully open pose or close the next visit.
values.set('PreviewDetailToken','4/3');
values.set('PreviewDetailImage','third-visit');
detail();
const moving=document.querySelector('.bb-detail-motion');
moving.parentElement.getBoundingClientRect=()=>({left:200,top:210,width:1766,height:883});
decodeAxes(); decodeNav();
decode(document.querySelector('.bb-detail-content img'));
act(()=>tick(600));
act(()=>tick(730));
assert.equal(document.querySelector('.bb-detail-controls').style.opacity,'0.875');
assert.equal(document.querySelector('.bb-detail-navigator').style.opacity,'0.875');
click(document.querySelectorAll('.bb-detail-header button')[3]);
assert(!moving.isConnected);
assert(!main.classList.contains('bb-main-hidden'));
assert.equal(requests.at(-1).action,'ExitPreview');
assert.equal(requests.at(-1).payload,'4/3');
act(()=>tick(750));
values.set('PreviewDetailToken','4/4');
values.set('PreviewDetailImage','fourth-visit');
detail();
act(()=>tick(1100));
assert.equal(requests.filter(r=>r.action==='ExitPreview'&&r.payload==='4/3').length,1);
assert(!requests.some(r=>r.action==='ExitPreview'&&r.payload==='4/4'));
assert(!main.classList.contains('bb-main-hidden'));
console.log('PASS: fixed panels, synchronized 260 ms entry, immediate exit, interrupted close, projection, reset, resize and stale visits.');
act(()=>panel.unmount());
assert.equal(frames.size,0);
assert.equal(timers.size,0);
console.log('PASS: immediate Reset/Create and Reset/Create-and-build, fresh drafts, live texture reuse, delayed binding and error recovery.');
