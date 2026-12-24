// Runs the actual CardGrid/CSS in an offline Chromium CLI, without controlling game UI.
// node tools/CheckUiLayout.mjs <browser.exe> <node_modules> <output-directory> <native-index.css>
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
const [browser,modules,out,nativeCssPath]=process.argv.slice(2);
fs.mkdirSync(out,{recursive:true});
const read=p=>fs.readFileSync(p,'utf8');
const source=read('src/BridgeBuilder/UI/BridgeBuilder.mjs').replace('export { hasCSS, register as default };','');
const css=read('src/BridgeBuilder/UI/BridgeBuilder.css');
const harness=`
let trackVisible=false;
window['cs2/ui']={Scrollable:window.React.forwardRef(({children,className,trackVisibility},ref)=>React.createElement('div',{className:'scrollable_DXr y_SMM '+(trackVisible?'track-visible-y_RCA':'track-reserve-x_KAJ')+' '+className},React.createElement('div',{ref,className:'content_gqa'},children),React.createElement('div',{className:'track_e3O y_SMM'})))};window['cs2/input']={FOCUS_DISABLED:0};window['cs2/modding']={getModule:()=>({})};
let loading=false;
window['cs2/api']={bindValue:(group,key,value)=>({key,value}),useValue:b=>b.key==='CatalogLoading'?loading:b.value,trigger:()=>{}};
`;
const test=`
window.addEventListener("error",event=>{document.getElementById("result").textContent=JSON.stringify({cases:0,failures:[{reason:event.message}]});});
const root=ReactDOM.createRoot(document.getElementById('fixture'));
const items=Array.from({length:8},(_,i)=>({id:'item'+i,name:['带顶棚人行桥','桁架高架桥','Truss viaduct','Passerelle couverte','Überdachte Fußgängerbrücke','歩道橋','보행교','Пешеходный мост'][i],icon:'data:image/svg+xml,<svg xmlns="http://www.w3.org/2000/svg"/>',iconRatio:1}));
const cases=[], failures=[];
for(const width of [240,320.25,480.75,600,987.5]) for(const scale of [.75,1,1.25,1.5,2]) for(const rem of [1,1.25,2]) {
 document.documentElement.style.fontSize=rem+'px';
 const fixture=document.getElementById('fixture');fixture.style.width=width+'px';fixture.style.transform='scale('+scale+')';
 let initialWidth=null, initialContent=null;
 for(const count of [2,8,0,8]) for(const visible of [false,true]) for(const busy of [false,true]) {
  trackVisible=visible;loading=busy;
  ReactDOM.flushSync(()=>root.render(h(ScrollArea,{key:width+"/"+scale+"/"+rem,filterKey:String(count)},h(CardGrid,{items:items.slice(0,count),selectedId:'',onSelect:()=>{},emptyText:'empty'}))));
  for(const card of fixture.querySelectorAll('.bb-card')) {
   // Explicit local dimensions reserve both button margins inside each slot.
   card.style.boxSizing=busy?'content-box':'border-box';
   card.parentElement.style.boxSizing=busy?'content-box':'border-box';
   const view=card.querySelector('.bb-card-name'), text=card.querySelector('.bb-card-name-run');
   if(!text.parentElement.style.width || !text.parentElement.style.marginLeft)throw Error('Measured title geometry missing');
   if(text.style.transform)throw Error('Inactive name was translated');
   const vb=view.getBoundingClientRect(),tb=text.getBoundingClientRect();
   if(tb.left<vb.left-1)throw Error('Name start clipped at scale '+scale);
   if(text.offsetWidth<=view.clientWidth*.84 && tb.right>vb.right+1)throw Error('Fitting name clipped at scale '+scale);
   // Font size changes stand in for a late font's changed glyph metrics. The
   // static baseline must remain correct without any observer or JS remeasure.
   for(const size of [8,24,48]) {
    text.style.fontSize=size+'px';
    const ar=text.parentElement.getBoundingClientRect(),tr=text.getBoundingClientRect();
    if(tr.left<ar.left-1)throw Error('Late font caused left clipping');
    const overflow=text.scrollWidth>text.clientWidth+1;
    if(overflow ? Math.abs(tr.left-ar.left)>1 : Math.abs((tr.left+tr.right)-(ar.left+ar.right))>1)throw Error('Static title alignment incorrect');
   }
   text.style.fontSize='';
  }
  const content=fixture.querySelector('.content_gqa');
  const contentWidth=content.clientWidth;
  if(initialContent && initialContent!==content) throw Error('Scroll content remounted');
  initialContent=content;
  if(initialWidth!==null && initialWidth!==contentWidth) failures.push({width,scale,rem,count,visible,busy,reason:'content width changed',initialWidth,contentWidth});
  initialWidth=contentWidth;
  const cells=[...fixture.querySelectorAll('.bb-card-cell')].map(e=>e.getBoundingClientRect());
  const cards=[...fixture.querySelectorAll('.bb-card')].map(e=>e.getBoundingClientRect());
  for(let i=0;i<cards.length;i++) {
   if(Math.abs(cards[i].width-(cells[i].width-8*rem*scale))>.1)throw Error('Button did not reserve facing margins');
   if(i%3 && Math.abs(cards[i].left-cards[i-1].right-8*rem*scale)>.1)throw Error('Card background gutter is incorrect '+JSON.stringify({width,scale,rem,i,cards,cells}));
  }
  const rows=[];for(const b of cells){let r=rows.find(r=>Math.abs(r.top-b.top)<.1);if(!r)rows.push(r={top:b.top,count:0});r.count++;}
  if([...fixture.querySelectorAll('.bb-card-break')].some(e=>e.getBoundingClientRect().height!==0))throw Error('Break added vertical space');
  const counts=rows.map(r=>r.count);const result={width,scale,rem,count,visible,busy,counts,contentWidth};cases.push(result);
  if(counts.some(n=>n!==3) || counts.length!==Math.ceil(count/3))failures.push(result);
 }
}
// Drive actual rendered text through both endpoints with a controlled frame clock.
const activeView=document.querySelector('.bb-card-name'), activeText=activeView.querySelector('.bb-card-name-run');
activeText.style.fontSize='96px';
const realRAF=window.requestAnimationFrame, realCancel=window.cancelAnimationFrame;
const queued=new Map();let next=0;
window.requestAnimationFrame=fn=>{queued.set(++next,fn);return next;};window.cancelAnimationFrame=id=>queued.delete(id);
const advance=t=>{const batch=[...queued.values()];queued.clear();batch.forEach(fn=>fn(t));};
const originalX=activeText.getBoundingClientRect().left;
const stopActive=bindCardName(activeView,activeText,true);
const travel=Math.max(activeText.offsetWidth,activeText.scrollWidth)-activeView.clientWidth*.84;
if(!(travel>0))throw Error('Long-title animation fixture did not overflow');
const leg=Math.max(700,1000*travel/Math.max(1,activeText.offsetHeight*1.15));
advance(0);advance(leg);
if(Math.abs(activeText.getBoundingClientRect().left-(originalX-travel*2))>1)throw Error('Right endpoint did not reach the rendered target');
advance(leg+2999);
if(Math.abs(activeText.getBoundingClientRect().left-(originalX-travel*2))>1)throw Error('Right endpoint did not pause');
advance(2*leg+3000);
if(Math.abs(activeText.getBoundingClientRect().left-originalX)>1)throw Error('Return did not reach left origin');
stopActive();if(queued.size)throw Error('Animation callbacks leaked');
// Exercise selected-state text replacement through real React layout effects.
activeText.style.fontSize='';
const renderSelected=name=>ReactDOM.flushSync(()=>root.render(h(ScrollArea,{filterKey:'selected-title'},h(CardGrid,{items:[{...items[0],name}],selectedId:items[0].id,onSelect:()=>{},emptyText:'empty'}))));
renderSelected('A');
const selectedText=document.querySelector('.bb-card-name-run');
const selectedView=document.querySelector('.bb-card-name');
for(let i=0;i<10;i++)advance(i*16);
if(selectedText.style.transform || queued.size)throw Error('Selected short title animates');
const centered=()=>{const a=selectedText.parentElement.getBoundingClientRect(),b=selectedText.getBoundingClientRect();return Math.abs(a.left+a.right-b.left-b.right)<1;};
if(!centered())throw Error('Selected short title is not centered');
renderSelected('A very long bridge title with many characters to exercise the actual final glyph');
if(document.querySelector('.bb-card-name-run')!==selectedText)throw Error('Title replacement remounted selected card');
const range=document.createRange();range.selectNodeContents(selectedText);
const fullWidth=range.getBoundingClientRect().width/2;
if(selectedText.scrollWidth<=selectedText.offsetWidth || Math.abs(selectedText.scrollWidth-fullWidth)>1)throw Error('Constrained long text lost intrinsic width');
const selectedTravel=Math.max(selectedText.offsetWidth,selectedText.scrollWidth)-selectedView.clientWidth*.84;
const selectedLeg=Math.max(700,1000*selectedTravel/Math.max(1,selectedText.offsetHeight*1.15));
advance(1000);advance(1000+selectedLeg);
const region=selectedText.parentElement.getBoundingClientRect(),glyphs=range.getBoundingClientRect();
if(Math.abs(glyphs.right-region.right)>2 || glyphs.right>selectedView.getBoundingClientRect().right)throw Error('Actual final glyph missed normal-region endpoint');
advance(1000+selectedLeg+2999);
if(Math.abs(range.getBoundingClientRect().right-region.right)>2)throw Error('Selected long title endpoint pause lost');
advance(1000+2*selectedLeg+3000);
if(Math.abs(range.getBoundingClientRect().left-region.left)>2)throw Error('Selected long title did not return to left fade boundary');
renderSelected('A');
if(selectedText.style.transform || !centered())throw Error('Long to short replacement retained displacement');
for(let i=0;i<10;i++)advance(20000+i*16);
if(queued.size)throw Error('Selected short replacement retained animation');
ReactDOM.flushSync(()=>root.render(h(ScrollArea,{filterKey:'selected-title'},h(CardGrid,{items:[{...items[0],name:'A'}],selectedId:'',onSelect:()=>{},emptyText:'empty'}))));
// CardGrid schedules bounded layout checks on every render, including deselection.
if(selectedText.style.transform || !centered())throw Error('Deselect displaced title');
for(let i=0;i<10;i++)advance(21000+i*16);
if(selectedText.style.transform || queued.size || !centered())throw Error('Deselect did not preserve static centered baseline');
window.requestAnimationFrame=realRAF;window.cancelAnimationFrame=realCancel;
const beforeFrame=[...document.querySelectorAll('.bb-card')].map(e=>{const r=e.getBoundingClientRect();return [r.x,r.y,r.width,r.height];});
requestAnimationFrame(()=>{
 const afterFrame=[...document.querySelectorAll('.bb-card')].map(e=>{const r=e.getBoundingClientRect();return [r.x,r.y,r.width,r.height];});
 if(JSON.stringify(beforeFrame)!==JSON.stringify(afterFrame))failures.push({reason:'new card moved after first frame',beforeFrame,afterFrame});
 ReactDOM.flushSync(()=>root.unmount());
 const menuHost=document.createElement('div');menuHost.className='bb-panel';
 menuHost.style.cssText='position:fixed;display:block;left:20px;right:auto;bottom:auto;width:300px;pointer-events:auto';document.body.appendChild(menuHost);
 const menuRoot=ReactDOM.createRoot(menuHost);let dropdownCases=0;
 for(const rem of [1,1.25,2]) for(const y of [10,window.innerHeight-50]) for(const count of [2,7,12]) {
  document.documentElement.style.fontSize=rem+'px';menuHost.style.top=y+'px';
  const options=Array.from({length:count},(_,i)=>({id:String(i),name:items[i%items.length].name}));
  ReactDOM.flushSync(()=>menuRoot.render(h(FilterBox,{key:rem+'/'+y+'/'+count,value:'0',onChange:()=>{},options,label:'Filter'})));
  ReactDOM.flushSync(()=>menuHost.querySelector('.bb-filter > button').click());
  const popup=menuHost.querySelector('.bb-filter-menu');const box=popup.getBoundingClientRect();
  if(box.top<-.5 || box.bottom>window.innerHeight+.5)throw Error('Dropdown leaves screen '+JSON.stringify({rem,y,count,box}));
  const rows=[...popup.querySelectorAll('[role=option]')];
  if(rows.some(row=>Math.abs(row.getBoundingClientRect().height-36*rem)>.01))throw Error('Dropdown row height mismatch');
  const viewport=popup.querySelector('.content_gqa');
  if(viewport) {
   if(Math.abs(viewport.getBoundingClientRect().height-7*36*rem)>.01)throw Error('Not exactly seven row viewport');
   for(const end of [0,1]) {
    viewport.scrollTop=end?viewport.scrollHeight:0;
    const vb=viewport.getBoundingClientRect();
    const fully=rows.filter(row=>{const b=row.getBoundingClientRect();return b.top>=vb.top-1&&b.bottom<=vb.bottom+1;});
    if(fully.length!==7 || fully[0]!==rows[end?count-7:0] || fully[6]!==rows[end?count-1:6])throw Error('Dropdown endpoint lost complete rows');
   }
  } else {
   const style=getComputedStyle(popup);
   const outer=['paddingTop','paddingBottom','borderTopWidth','borderBottomWidth'].reduce((n,k)=>n+parseFloat(style[k]),0);
   if(Math.abs(box.height-count*36*rem-outer)>.01)throw Error('Short dropdown has extra or clipped space');
  }
  if(rows.some(row=>row.title!==row.textContent))throw Error('Dropdown loses full localized label');
  dropdownCases++;
 }
 ReactDOM.flushSync(()=>menuRoot.unmount());menuHost.remove();
 // Measure the real CSS in the same coordinate space as the two main panes.
 const mainPanel=document.createElement('div');mainPanel.className='bb-panel';
 mainPanel.innerHTML='<div class="bb-header"></div><section class="bb-right"></section>';
 const detail=document.createElement('div');detail.className='bb-detail-anchor';
 detail.innerHTML='<div class="bb-detail-box" style="top:0;width:100%;height:100%"><div class="bb-detail-controls"></div></div>';
 document.body.append(mainPanel,detail);
 const l=mainPanel.firstChild.getBoundingClientRect(),r=mainPanel.lastChild.getBoundingClientRect();
 const v=detail.getBoundingClientRect(),c=detail.firstChild.firstChild.getBoundingClientRect();
 if(Math.abs(c.top-l.top)>1 || Math.abs(r.bottom-v.bottom)>1 ||
    Math.abs(c.left+c.right-l.left-r.right)>1 || Math.abs(v.left+v.right-l.left-r.right)>1 ||
    Math.abs(v.top-c.bottom-10*parseFloat(getComputedStyle(document.documentElement).fontSize))>1)
    throw Error('Preview bounds incorrect '+JSON.stringify({l,r,v,c}));
 const preview=document.createElement('div');
 preview.className='bb-model-preview';
 preview.innerHTML='<div class="bb-preview-image" style="width:400px;height:200px"><img><div class="bb-preview-highlight"></div></div>';
 mainPanel.appendChild(preview);
 const ring=preview.querySelector('.bb-preview-highlight');
 if(getComputedStyle(ring).opacity!=='0')throw Error('Preview highlight visible at rest');
 ring.classList.add('bb-highlight-on');
 const ringStyle=getComputedStyle(ring), bounds=ring.getBoundingClientRect();
 if(ringStyle.opacity!=='1'||ringStyle.pointerEvents!=='none'||ringStyle.backgroundColor==='rgba(0, 0, 0, 0)'||
    ['Top','Right','Bottom','Left'].some(side=>parseFloat(ringStyle['border'+side+'Width'])!==0)||
    bounds.width!==400||bounds.height!==200)throw Error('Preview hover does not cover the full frame');
 preview.remove();
 const nav=document.createElement('div');
 nav.className='bb-detail-navigator';
 detail.firstChild.appendChild(nav);
 const navStyle=getComputedStyle(nav);
 if(navStyle.backgroundColor!=='rgba(0, 0, 0, 0)' || navStyle.boxShadow!=='none' || navStyle.backgroundImage!=='none')
    throw Error('Unexpected navigator backdrop');
 const n=nav.getBoundingClientRect(),rem=parseFloat(getComputedStyle(document.documentElement).fontSize);
 if(Math.abs(n.top-v.top-12*rem)>1 || Math.abs(v.right-n.right-12*rem)>1 ||
    Math.abs(n.width-156*rem)>1 || Math.abs(n.height-136*rem)>1)
    throw Error('Floating navigator bounds incorrect '+JSON.stringify({n,v,rem}));
 const axes=document.createElement('div');
 axes.className='bb-detail-axes';
 detail.firstChild.appendChild(axes);
 const a=axes.getBoundingClientRect();
 if(Math.abs(v.bottom-a.bottom-12*rem)>1 || Math.abs(v.right-a.right-12*rem)>1 ||
    Math.abs(a.width-156*rem)>1 || Math.abs(a.height-156*rem)>1 || getComputedStyle(axes).pointerEvents!=='none')
    throw Error('Axis overlay bounds incorrect');
 const header=document.createElement('div');
 header.className='bb-detail-header';
 header.style.cssText='--selectedColor:#0088cc;--hoverColorBright:#aaaaaa;--sectionBackgroundColor:#111111';
 header.innerHTML='<div class="bb-white-icon"></div><span>Preview - '+'Long bridge name '.repeat(30)+'</span>'+['Parallel','Perspective','Reset camera'].map(label=>
  '<button class="bb-camera-button bb-camera-enabled"><span class="bb-camera-label">'+label+'</span></button>').join('');
 detail.firstChild.firstChild.appendChild(header);
 const buttons=[...header.querySelectorAll('button')];
 const logo=header.firstElementChild.getBoundingClientRect();
 const caption=header.querySelector('span').getBoundingClientRect();
 if(!logo.width || logo.width!==logo.height || logo.right>=caption.left || caption.right>buttons[0].getBoundingClientRect().left+0.1)
  throw Error('Preview icon or title overlaps controls');
 const widths=buttons.map(b=>b.getBoundingClientRect().width);
 if(!widths[0] || new Set(widths).size!==1)throw Error('Unequal preview buttons '+widths);
 // Exercise the same cascade with a simulated pointer in the offline DOM.
 const hover=document.createElement('style');
 hover.textContent=[...document.querySelector('style').sheet.cssRules]
  .filter(rule=>rule.selectorText?.includes('.bb-detail-header'))
  .map(rule=>rule.cssText.replaceAll(':hover','.test-hover')).join(' ');
 document.head.appendChild(hover);
 for(const selected of buttons.slice(0,2)){
  selected.classList.add('bb-camera-selected');
  for(const b of buttons){
   b.classList.add('test-hover');
   const color=getComputedStyle(b).backgroundColor;
   if(color!==(b===selected?'rgb(40, 165, 206)':'rgb(70, 101, 130)'))throw Error('Preview hover '+color);
   b.classList.remove('test-hover');
  }
  selected.classList.remove('bb-camera-selected');
 }
 hover.remove();
 mainPanel.remove();detail.remove();
 let appearanceCases=0;
 const host=document.createElement('div');host.className='bb-panel';document.body.appendChild(host);
 for(const kind of ['bb-right','bb-manage-right'])for(const width of [320,480.5,600])for(const padding of [0,12,24])for(const border of [0,3])for(const scale of [.75,1,1.5]) {
  const parent=document.createElement('section');parent.className=kind;
  parent.style.cssText='position:absolute;left:700px;top:40px;right:auto;width:'+width+'px;height:400px;padding:'+padding+'px;border:'+border+'px solid;transform:scale('+scale+');transform-origin:top left';
  const panel=document.createElement('div');panel.className='bb-appearance bb-appearance-attached';panel.style.height='100px';
  parent.appendChild(panel);host.appendChild(parent);positionAppearancePanel(panel);
  for(const entering of [false,true]) {
   panel.style.transform=entering?'scale(.95)':'';
   const p=parent.getBoundingClientRect(),a=panel.getBoundingClientRect();
   if(Math.abs((a.left+a.right-host.getBoundingClientRect().left-p.right)/2)>scale || Math.abs(p.top-a.top)>scale)throw Error('Appearance outer anchor incorrect '+JSON.stringify({kind,width,padding,border,scale,p,a}));
   appearanceCases++;
  }
  parent.remove();
 }
 host.remove();
 document.getElementById('result').textContent=JSON.stringify({cases:cases.length,dropdownCases,appearanceCases,failures});
});
`;
for(const [name,code] of [['after',source]]){
 const html='<!doctype html><html><head><link rel="stylesheet" href="'+new URL('file:///'+nativeCssPath.replaceAll('\\','/')).href+'"><style>html{font-size:1px}.bordered .bb-grid{border:3.25px solid;padding:5.25px}.scroll{height:180px!important;overflow-y:scroll!important}'+css+'</style></head><body><div id="fixture" class="bb-panel" style="position:relative;display:flex;height:200px;top:0;left:0;transform-origin:top left"></div><pre id="result"></pre><script>'+read(path.join(modules,'react/umd/react.development.js'))+'</script><script>'+read(path.join(modules,'react-dom/umd/react-dom.development.js'))+'</script><script>'+harness+code+test+'</script></body></html>';
 const file=path.resolve(out,name+'.html');fs.writeFileSync(file,html);
 const run=spawnSync(browser,['--headless','--window-size=1280,1000','--virtual-time-budget=2000','--disable-gpu','--no-first-run','--no-default-browser-check','--user-data-dir='+path.resolve(out,'profile-'+name),'--dump-dom','file:///'+file.replaceAll('\\','/')],{encoding:'utf8',timeout:60000,maxBuffer:8*1024*1024});
 if(run.error)throw run.error;
 fs.writeFileSync(path.join(out,name+'-browser.log'),run.stderr||'');
 const match=run.stdout?.match(/<pre id="result">(.*?)<\/pre>/s);if(!match)throw Error('Missing result: '+run.status);
 const result=JSON.parse(match[1].replaceAll('&quot;','"').replaceAll('&amp;','&'));
 fs.writeFileSync(path.join(out,name+'.json'),JSON.stringify(result,null,2));console.log(name,JSON.stringify({cases:result.cases,dropdownCases:result.dropdownCases,appearanceCases:result.appearanceCases,failures:result.failures.length,firstFailure:result.failures[0]}));
 if(name==='after'&&result.failures.length)process.exitCode=1;

}
