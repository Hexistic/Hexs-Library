'use strict';
// Controllers: reading them, what each button does and is called, the keyboard on the screen, and the pages to set all that up.
// The browser gives the buttons. How a controller is connected and how full it is comes from the program (Pads.cs), which asks the system.
const PADS=(()=>{
const set=()=>S.look.pads;

// ---------- buttons ----------
// What can be done, and the button that usually does it, in the numbering browsers share for every known controller.
const DOES={select:['Select',0],back:['Back',1],play:['Play the game in focus',2],fav:['Favorite',3],prev:['Section before',4],next:['Section after',5],less:['Console or game before',6],more:['Console or game after',7],menu:['Menu',9],search:['Search',8],home:['Home',16],up:['Up',12],down:['Down',13],left:['Left',14],right:['Right',15]};
const NAMES={xbox:['A','B','X','Y','LB','RB','LT','RT','View','Menu','Left stick','Right stick','Up','Down','Left','Right','Xbox'],ps:['Cross','Circle','Square','Triangle','L1','R1','L2','R2','Create','Options','L3','R3','Up','Down','Left','Right','PS','Touchpad'],nin:['B','A','Y','X','L','R','ZL','ZR','\u2212','+','Left stick','Right stick','Up','Down','Left','Right','Home']};
const MAKE={ps:'PlayStation',xbox:'Xbox',nin:'Nintendo'},KEYS={select:'Enter',back:'Esc',play:'P',fav:'F',menu:'M',more:'Page Down',prev:'Q',next:'E',less:'Page Up',search:'/',home:'Home'};
const SHAPE=['<path d="M4 4l12 12M16 4 4 16"/>','<circle cx="10" cy="10" r="6.500"/>','<path d="M4 4h12v12H4z"/>','<path d="M10 3.500 17 16H3z"/>'];
const kindOf=id=>/054c|playstation|dualsense|dualshock|wireless controller/i.test(id)&&!/045e|xbox/i.test(id)?'ps':/057e|nintendo|joy-con|pro controller/i.test(id)?'nin':'xbox';
let kind='xbox',seen=false,by='keys';           // the make used last; whether there was one at all; what was touched last, a controller or the keyboard
const make=()=>S?.look.hand.pad||kind;
const layout=k=>set().maps.find(m=>m.id==set().use[k])||null,mapOf=k=>S?layout(k)?.map||{}:{};
const btn=(does,k=kind)=>mapOf(k)[does]??DOES[does][1];
const nameOf=(n,k=make())=>NAMES[k][n]||'Button '+(n+1);
/// A button the way it looks on the controller: shapes for PlayStation, colored letters for Xbox.
const face_=(n,k=make())=>k=='ps'&&n<4?`<svg class="pp-b pp-s${n}" viewBox="0 0 20 20" role="img" aria-label="${NAMES.ps[n]}">${SHAPE[n]}</svg>`:n<4?`<span class="pp-b pp-${k=='xbox'?'x'+n:'n'}">${esc(nameOf(n,k))}</span>`:`<span class="pp-b pp-w">${esc(nameOf(n,k))}</span>`;
const prompt_=does=>by=='pad'?face_(btn(does)):`<kbd>${esc(KEYS[does]||'')}</kbd>`,word=does=>by=='pad'?nameOf(btn(does)):KEYS[does];
const down=(p,n)=>{const b=p.buttons[n];return!!b&&(b.pressed||b.value>.5)};

// ---------- which controllers there are ----------
let native=[],asked=0;
const raw=()=>[...navigator.getGamepads()].filter(p=>p&&p.connected!==false);
const idOf=p=>{const m=/vendor: ?([0-9a-f]{4}) product: ?([0-9a-f]{4})/i.exec(p.id)||/^([0-9a-f]{1,4})-([0-9a-f]{1,4})-/i.exec(p.id);return m?(m[1].padStart(4,'0')+':'+m[2].padStart(4,'0')).toLowerCase():''};
const family=n=>['dualsense','edge','dualshock','playstation'].includes(n.kind)?'ps':n.kind=='nintendo'?'nin':'xbox';
/// Every controller once: what the browser reads, together with what the system says about it.
function all(){
  const left=[...native],out=raw().map(p=>{
    const id=idOf(p),k=kindOf(p.id);let i=left.findIndex(n=>n.key==id);if(i<0&&k=='xbox'&&/xbox|xinput/i.test(p.id))i=left.findIndex(n=>n.kind=='xbox');
    const n=i<0?null:left.splice(i,1)[0];return{pad:p,sys:n,key:n?.key||id||(/xbox|xinput/i.test(p.id)?'045e:0000':''),make:k,name:n?.name||p.id.replace(/\s*\((standard|vendor|xinput)[^)]*\)/i,'').trim()||'Game controller'}});
  for(const n of left)out.push({pad:null,sys:n,key:n.key,make:family(n),name:n.name});
  return out;
}
/// The ones that are listened to.
function heard(){
  const s=set(),l=all().filter(x=>x.pad&&!s.skip.includes(x.key));if(s.auto||!s.pref)return l.map(x=>x.pad);
  const mine=l.filter(x=>x.key==s.pref);return(mine.length?mine:l).map(x=>x.pad);   // nobody is left without a way to steer
}
async function look_(){asked=Date.now();const r=await fetch('/api/padlist',{method:'POST',headers:{'X-Hex':TOKEN},body:'{}'}).then(r=>r.json()).catch(()=>null);if(r?.list){const was=JSON.stringify(native);native=r.list;if(was!=JSON.stringify(native)&&S){BIG.top();show_()}}}
const show_=()=>{if(route().page=='controllers'&&route().id!='test'&&!$('dialog[open]')&&!$('main select:focus'))draw(true)};
const mine=()=>all().find(x=>x.pad&&x.pad.index==at)||all().find(x=>x.pad)||all()[0]||null;
let at=-1;
addEventListener('gamepadconnected',e=>{start();setTimeout(look_,400);if(!S)return;const k=kindOf(e.gamepad.id),x=all().find(x=>x.pad?.index==e.gamepad.index);if(at<0)kind=k;if(x&&set().skip.includes(x.key))return;say(`${x?.name||'Controller'} connected.${BIG.on()||HAND.on()||e.gamepad.mapping!='standard'?'':` Hold ${nameOf(btn('menu',k),S.look.hand.pad||k)} for Big Screen Mode.`}`);BIG.top();fx();show_()});
addEventListener('gamepaddisconnected',e=>{held={};setTimeout(look_,400);if(at==e.gamepad.index)at=-1;if(!S)return;const rest=raw();if(!rest.length)by='keys';hints();say(rest.length?'A controller was disconnected.':'The controller was disconnected. Connect it again, or carry on with the keyboard.');if(route().page=='controllers')draw(true)});

// ---------- reading them ----------
const THR={low:.75,'':.55,high:.35},PACE={slow:190,'':115,fast:65},DIRS=['up','down','left','right'];
let stick='';
/// What is being held now, on any of the controllers that are listened to.
function read(pads){
  const now={},thr=THR[set().sens]??.55;let used=null,way='';
  for(const p of pads){
    const k=kindOf(p.id);for(const d in DOES)if(down(p,btn(d,k))){now[d]=true;used=p}
    // Only the stronger direction of the stick counts, and it has to come back a little before it lets go.
    const[x=0,y=0,,v=0]=p.axes,ax=Math.abs(x),ay=Math.abs(y),w=ax>ay?x<0?'left':'right':y<0?'up':'down';if(Math.max(ax,ay)>(stick==w?thr-.15:thr)){way=w;now[w]=true;used=p}
    if(p.mapping=='standard'&&Math.abs(v)>.25){scroller().scrollBy(0,v*Math.abs(v)*innerHeight*.028);used=p}
  }
  stick=way;
  if(used){const k=kindOf(used.id),fresh=!seen||k!=kind||by!='pad'||at!=used.index;seen=true;kind=k;by='pad';at=used.index;if(fresh)hints()}
  return now;
}
const scroller=()=>{for(let e=$('dialog[open]')?document.activeElement:document.activeElement?.closest('main')||null;e&&e!=document.body;e=e.parentElement)if(e.scrollHeight>e.clientHeight+4&&/auto|scroll/.test(getComputedStyle(e).overflowY))return e;return $('dialog[open]')||window};
/// Tells every place that shows buttons that they are other ones now.
function hints(){document.documentElement.dataset.by=by;if(!S)return;HAND.hints();BIG.foot();$$('[data-hint]').forEach(e=>e.innerHTML=prompt_(e.dataset.hint))}
for(const t of['keydown','pointerdown'])document.addEventListener(t,e=>{if(e.isTrusted&&by!='keys'&&!['Shift','Control','Alt','Meta'].includes(e.key)){by='keys';hints()}},true);

let held={},gone=true,timer=0,listen=null,test=null;
const start=()=>{if(!timer)timer=setInterval(tick,16)},stop=()=>{clearInterval(timer);timer=0;held={}};
/// Holding these does something else than pressing them, so what they do has to wait until they are let go.
const LONG={select:()=>BIG.can()&&550,menu:()=>!$('dialog[open]')&&900};
function tick(){
  if(!S)return;const l=raw();if(!l.length)return stop();
  if(document.hidden||!document.hasFocus()){gone=true;return}          // a game has the screen: its buttons are none of our business
  if(Date.now()-asked>60000)look_();
  if(test&&route().page=='controllers'){test(l);return}
  const pads=heard(),t=performance.now();if(!pads.length)return;
  if(hears(pads)){gone=true;return}
  const now=read(pads);
  if(gone){gone=false;held={};for(const k in now)held[k]={dead:true};return}   // what is still held from a game that just closed counts for nothing here
  for(const k in held)if(!now[k]){const h=held[k];delete held[k];if(h.wait&&!h.done)fire(k)}
  for(const k in now){
    const h=held[k];
    if(!h){const w=LONG[k]?.()||0;held[k]={at:t,next:t+380,wait:w};if(!w)fire(k)}
    else if(h.dead);
    else if(h.wait){if(!h.done&&t-h.at>h.wait){h.done=true;pulse(2);if(k=='menu')BIG.on()?BIG.leave():BIG.enter();else BIG.options()}}
    else if(DIRS.includes(k)&&t>=h.next){h.next=t+(PACE[set().speed]??115);fire(k,true)}
  }
}
function fire(k,again){
  
  if($('#osk').open&&keys(k))return;
  if(HAND.press(k)||BIG.press(k)||($('dialog[open]')||draft)&&!DIR[k]&&k!='select'&&k!='back')return;
  if(k=='select'){pulse(1);use(document.activeElement)}else if(k=='back')goBack();
  else if(k=='prev'||k=='next'){const t=Object.keys(TITLES),i=t.indexOf(route().page),n=t[(i+(k=='next'?1:t.length-1))%t.length];location.hash='#/'+(n=='home'?'':n)}
  else if(k=='home')location.hash='#/';
  else if(DIR[k]&&!nudge(k)){const was=document.activeElement;move(...DIR[k]);if(!again&&was==document.activeElement)pulse(1)}
}
/// Presses what is in focus. Things a controller can't fill in by itself get a keyboard or a list.
function use(e){
  if(!e||e==document.body)return move(0,1);
  if(e.matches('textarea,input:not([type=checkbox]):not([type=radio]):not([type=range]):not([type=button]):not([type=submit]):not([type=file])')){if(!e.readOnly&&!e.disabled)board(e);return}
  if(e.tagName=='SELECT')return options(e);
  e.click();
}
/// Left and right on a slider move the slider.
function nudge(k){const e=document.activeElement;if(e?.type!='range'||k!='left'&&k!='right')return false;const was=e.value;k=='left'?e.stepDown(Math.max(1,Math.round((e.max-e.min)/(e.step||1)/25))):e.stepUp(Math.max(1,Math.round((e.max-e.min)/(e.step||1)/25)));if(e.value!=was){e.dispatchEvent(new Event('input',{bubbles:true}));e.dispatchEvent(new Event('change',{bubbles:true}))}return true}

// ---------- shaking, light and triggers ----------
let busy=false;
/// much: 1 for a tick, 2 for a bump. Nothing happens unless it was asked for in the settings.
function pulse(much,sure){
  const w=sure||set().buzz;if(!w||by!='pad'&&!sure)return false;const x=all().find(x=>x.pad?.index==at);if(!x)return false;const ms=sure?350:much==2?60:18,k=(w==2?1:.45)*(much==2?.8:.5);
  if(x.sys?.fx){if(!busy){busy=true;fetch('/api/padbuzz',{method:'POST',headers:{'X-Hex':TOKEN},body:JSON.stringify({much:w,ms})}).catch(()=>{}).then(()=>busy=false)}return true}
  if(!x.pad.vibrationActuator?.playEffect)return false;x.pad.vibrationActuator.playEffect('dual-rumble',{duration:ms,strongMagnitude:k,weakMagnitude:k}).catch(()=>{});return true;
}
/// The DualSense's own things, while the library is steered with one.
function fx(){if(!S||LINUX)return;const s=set();if(s.light||s.trig||fx.was){fx.was=!!(s.light||s.trig);fetch('/api/padfx',{method:'POST',headers:{'X-Hex':TOKEN},body:JSON.stringify({on:BIG.on()||HAND.on()})}).catch(()=>{})}}

// ---------- choosing a button ----------
/// While a button is being chosen, the next one pressed is the answer. True as long as that lasts.
function hears(pads){
  if(!listen)return false;const any=pads.flatMap(p=>p.buttons.map((b,i)=>down(p,i)?i:-1)).filter(i=>i>=0),l=listen;
  if(l.over){if(!any.length)listen=null;return true}                     // the press that chose it shouldn't do anything else
  if(!l.ready){if(!any.length)l.ready=true;return true}
  if(l.until&&Date.now()>l.until){listen=null;l.done(-1);return true}
  if(any.length){by='pad';l.over=true;l.done(any[0])}
  return true;
}
const hear=(done,until)=>{listen={done,until,ready:false}};
/// Gives a button something to do. What it did before goes to the button that is free now, so nothing is ever lost.
async function assign(k,does,n){
  const map={},was=btn(does,k);if(was==n)return say(`That is {nameOf(n,k)} already.`);for(const d in DOES)map[d]=btn(d,k);const other=Object.keys(map).find(d=>d!=does&&map[d]==n);map[does]=n;if(other)map[other]=was;for(const d in map)if(map[d]==DOES[d][1])delete map[d];
  const l=layout(k);let name=`My ${MAKE[k]} buttons`;for(let i=2;!l&&set().maps.some(m=>m.name.toLowerCase()==name.toLowerCase());i++)name=`My ${MAKE[k]} buttons ${i}`;
  const r=await ask('padsave',l?{map:l.id,buttons:map}:{map:'',name,make:k,buttons:map});if(!r)return;S=r;draw(true);
  say(other?`${nameOf(n,k)}: ${DOES[does][0].toLowerCase()}. ${DOES[other][0]} is on ${nameOf(was,k)} now.`:`${nameOf(n,k)}: ${DOES[does][0].toLowerCase()}.`);
}
const usual=k=>save({make:k,use:''});
const save=async b=>{const r=await ask('padsave',b);if(r){S=r;draw(true)}return r};

// ---------- the keyboard on the screen, and lists ----------
const PLATE=[['1234567890','qwertyuiop',"asdfghjkl'",'zxcvbnm,.-'],['1234567890','!?@#$%&*()','/\\:;"+=_~^','[]{}<>|`\u20ac\u00a3'],['\u00e0\u00e1\u00e2\u00e3\u00e4\u00e5\u00e6\u00e7\u00e8\u00e9','\u00ea\u00eb\u00ec\u00ed\u00ee\u00ef\u00f1\u00f2\u00f3\u00f4','\u00f5\u00f6\u00f8\u00f9\u00fa\u00fb\u00fc\u00fd\u00ff\u0153','\u00df\u0142\u015f\u011f\u0131\u017e\u0161\u010d\u015b\u017c']];
let kb=null;
const again=e=>e.isConnected?e:e.id&&document.getElementById(e.id)||e.dataset.k&&$(`[data-k="${CSS.escape(e.dataset.k)}"]`)||null; // the page may have been drawn again meanwhile
function board(e){
  const t=e.closest('label')?.firstChild?.textContent?.trim()||e.getAttribute('aria-label')||e.placeholder||'Write something';
  kb={e,t,v:e.value,c:e.value.length,up:!e.value&&e.type!='search'&&e.inputMode!='url',page:0,long:e.tagName=='TEXTAREA',max:e.maxLength>0?e.maxLength:1e5};
  const d=$('#osk');paintBoard();if(!d.open)d.showModal();d.querySelector('[data-c=q],[data-c=Q]')?.focus();
}
function paintBoard(){
  const d=$('#osk'),f=document.activeElement?.closest?.('#osk')&&document.activeElement.dataset.n,cap=c=>kb.up?c.toUpperCase()==c.toLowerCase()||c=='\u00df'?c:c.toLocaleUpperCase():c;
  const key=(a,t,h,w=2)=>`<button type="button" class="wide" style="grid-column:span ${w}" data-ok="${a}" data-n="${a}">${t}${h?`<span data-hint="${h}">${prompt_(h)}</span>`:''}</button>`;
  d.innerHTML=`<div class="ok-in"><p>${esc(kb.t)}</p><output class="ok-text${kb.long?' long':''}">${esc(kb.v.slice(0,kb.c))}<i></i>${esc(kb.v.slice(kb.c))}</output><div class="ok-keys">${PLATE[kb.page].map((r,y)=>[...r].map((c,x)=>`<button type="button" data-c="${esc(cap(c))}" data-n="${y}.${x}">${esc(cap(c))}</button>`).join('')).join('')}
  ${key('up',kb.up?'ABC':'abc','less')}${key('page',['#+=','\u00e9\u00f1\u00fc','abc'][kb.page],'more')}${key('space','Space','play',kb.long?2:3)}${kb.long?key('line','New line','',1):''}${key('del','Delete','fav',kb.long?3:3)}
  ${key('left','\u2190','prev')}${key('right','\u2192','next')}${key('clear','Clear','')}${key('stop','Cancel','')}${key('done','Done','menu')}</div></div>`;
  const o=d.querySelector('output');o.scrollTop=1e6;if(f)d.querySelector(`[data-n="${CSS.escape(f)}"]`)?.focus();
}
const put=s=>{if(kb.v.length+s.length>kb.max)return pulse(2);kb.v=kb.v.slice(0,kb.c)+s+kb.v.slice(kb.c);kb.c+=s.length;if(kb.up&&s!=' ')kb.up=false;paintBoard()};
const ACT={up:()=>{kb.up=!kb.up;paintBoard()},page:()=>{kb.page=(kb.page+1)%3;paintBoard()},space:()=>put(' '),line:()=>put('\n'),del:()=>{if(kb.c){const n=[...kb.v.slice(0,kb.c)].at(-1).length;kb.v=kb.v.slice(0,kb.c-n)+kb.v.slice(kb.c);kb.c-=n;paintBoard()}},left:()=>{kb.c=Math.max(0,kb.c-1);paintBoard()},right:()=>{kb.c=Math.min(kb.v.length,kb.c+1);paintBoard()},clear:()=>{kb.v='';kb.c=0;paintBoard()},stop:()=>$('#osk').close(),
  done:()=>{const{v,e}=kb,d=$('#osk');d.close();const f=again(e);if(!f)return;f.focus();if(f.value==v)return;f.value=v;f.dispatchEvent(new Event('input',{bubbles:true}));const g=again(f);if(g){g.dispatchEvent(new Event('change',{bubbles:true}));(again(g)||g).focus()}}};
/// The buttons that have a use of their own while the keyboard is open.
function keys(k){
  if(!kb)return k=='menu'||!['select','back',...DIRS].includes(k);
  const a={play:'space',fav:'del',less:'up',more:'page',prev:'left',next:'right',menu:'done',search:'clear'}[k];if(a){ACT[a]();return true}return k=='home';
}
document.getElementById('osk').addEventListener('click',e=>{const b=e.target.closest('button');if(!b)return;e.stopPropagation();if(b.dataset.c)put(b.dataset.c);else if(b.dataset.ok)ACT[b.dataset.ok]();else if(b.dataset.pick!=null){const p=pick;pick=null;$('#osk').close();p?.(b.dataset.pick)}});
document.getElementById('osk').addEventListener('keydown',e=>{if(!kb||e.ctrlKey||e.altKey||e.metaKey)return;if(e.key=='Enter'&&!document.activeElement.dataset.n){e.preventDefault();ACT.done()}else if(e.key=='Backspace'){e.preventDefault();ACT.del()}else if(e.key.length==1&&!(e.key==' '&&document.activeElement.dataset.n)){e.preventDefault();e.stopPropagation();put(e.key)}});
document.getElementById('osk').addEventListener('close',()=>{if(document.getElementById('osk').open)return;const f=kb&&again(kb.e);kb=null;f?.focus();const p=pick;pick=null;p?.(null)});
let pick=null;
/// A list to choose from. l: [value, words, a second line]. Gives the value, or null when nothing was chosen.
function list(title,l,cur){
  const d=$('#osk');kb=null;if(d.open)d.close();
  d.innerHTML=`<div class="ok-in ok-list"><p>${esc(title)}</p><div>${l.map(x=>`<button type="button" data-pick="${esc(x[0])}" ${x[0]==cur?'aria-current="true"':''}><b>${esc(x[1])}</b>${x[2]?`<small>${esc(x[2])}</small>`:''}</button>`).join('')}</div></div>`;
  d.showModal();const b=d.querySelector('[aria-current]')||d.querySelector('button');b?.focus();b?.scrollIntoView({block:'center'});
  return new Promise(r=>pick=r);
}
async function options(e){
  const l=[...e.options].map((o,i)=>[i,o.textContent]).filter((x,i)=>!e.options[i].disabled),v=await list(e.getAttribute('aria-label')||e.closest('label')?.firstChild?.textContent?.trim()||'Choose one',l,e.selectedIndex),f=again(e);if(!f)return;f.focus();
  if(v==null||f.selectedIndex==v)return;f.selectedIndex=+v;f.dispatchEvent(new Event('input',{bubbles:true}));(again(f)||f).dispatchEvent(new Event('change',{bubbles:true}));again(f)?.focus();
}

// ---------- the controller, drawn ----------
function drawing(k){
  const sticks=k=='ps'?[[228,235],[372,235]]:[[150,150],[372,235]],pad=k=='ps'?[150,150]:[228,235],o=[450,150],r=34,b=(n,x)=>`<g data-b="${n}">${x}</g>`,t=(x,y,s,c='')=>`<text x="${x}" y="${y}" class="${c}">${esc(s)}</text>`,N=NAMES[k];
  const at4=[[o[0],o[1]+r],[o[0]+r,o[1]],[o[0]-r,o[1]],[o[0],o[1]-r]];
  return `<svg class="pp-draw" viewBox="0 0 600 400" role="img" aria-label="${MAKE[k]} controller"><path class="shell" d="${k=='ps'?'M120 88Q300 66 480 88Q528 96 548 190Q574 330 530 356Q486 376 440 290Q430 276 408 276H192Q170 276 160 290Q114 376 70 356Q26 330 52 190Q72 96 120 88z':'M150 82Q300 62 450 82Q520 92 546 196Q576 330 534 354Q494 372 432 296Q420 284 402 284H198Q180 284 168 296Q106 372 66 354Q24 330 54 196Q80 92 150 82z'}"/>
  ${[6,7].map((n,i)=>`<g data-t="${n}"><rect x="${i?424:96}" y="14" width="80" height="30" rx="9"/><rect class="fill" x="${i?424:96}" y="14" width="80" height="30" rx="9"/>${t(i?464:136,35,N[n])}</g>`).join('')}
  ${[4,5].map((n,i)=>b(n,`<rect x="${i?410:90}" y="52" width="100" height="24" rx="10"/>${t(i?460:140,70,N[n])}`)).join('')}
  ${[[12,0,-1],[13,0,1],[14,-1,0],[15,1,0]].map(([n,x,y])=>b(n,`<rect x="${pad[0]+x*25-13}" y="${pad[1]+y*25-13}" width="26" height="26" rx="6"/>`)).join('')}
  ${at4.map(([x,y],n)=>b(n,`<circle cx="${x}" cy="${y}" r="18"/>${k=='ps'?`<svg x="${x-10}" y="${y-10}" width="20" height="20" viewBox="0 0 20 20" class="pp-s${n} sh">${SHAPE[n]}</svg>`:t(x,y+6,N[n],k=='xbox'?'x'+n:'')}`)).join('')}
  ${sticks.map(([x,y],i)=>`<circle class="well" cx="${x}" cy="${y}" r="38"/><g data-s="${i}" data-b="${10+i}"><circle cx="${x}" cy="${y}" r="25"/></g>`).join('')}
  ${k=='ps'?b(17,'<rect x="232" y="96" width="136" height="74" rx="10"/>')+b(8,`<rect x="204" y="96" width="14" height="28" rx="7"/>`)+b(9,`<rect x="382" y="96" width="14" height="28" rx="7"/>`)+b(16,`<circle cx="300" cy="222" r="13"/>`)+t(211,90,N[8],'sm')+t(389,90,N[9],'sm'):b(16,'<circle cx="300" cy="108" r="19"/>')+b(8,'<circle cx="262" cy="150" r="12"/>')+b(9,'<circle cx="338" cy="150" r="12"/>')+t(262,180,N[8],'sm')+t(338,180,N[9],'sm')}</svg>`;
}
/// Shows on the drawing what the controller does at this moment.
function show(box,p){
  if(!box)return;const said=box.querySelector('.pp-now');
  for(const g of box.querySelectorAll('[data-b]'))g.classList.toggle('on',!!p&&down(p,+g.dataset.b));
  for(const g of box.querySelectorAll('[data-t]')){const v=p?.buttons[+g.dataset.t]?.value||0;g.classList.toggle('on',v>.5);g.querySelector('.fill').style.width=80*v+'px'}
  for(const g of box.querySelectorAll('[data-s]')){const i=+g.dataset.s*2,x=p?.axes[i]||0,y=p?.axes[i+1]||0;g.setAttribute('transform',`translate(${(x*16).toFixed(1)} ${(y*16).toFixed(1)})`)}
  if(said){const k=box.dataset.make,l=p?p.buttons.map((b,i)=>down(p,i)?nameOf(i,k):'').filter(Boolean):[],f=n=>(p?.axes[n]||0).toFixed(2),t=n=>Math.round((p?.buttons[n]?.value||0)*100)+'%';said.innerHTML=p?`<dl><div><dt>Pressed</dt><dd>${esc(l.join(', '))||'Nothing'}</dd></div><div><dt>Left stick</dt><dd class="num">${f(0)}, ${f(1)}</dd></div><div><dt>Right stick</dt><dd class="num">${f(2)}, ${f(3)}</dd></div><div><dt>${esc(nameOf(6,k))} and ${esc(nameOf(7,k))}</dt><dd class="num">${t(6)}, ${t(7)}</dd></div></dl>`:'<p>No controller is sending anything. Connect one, then press any button on it.</p>'}
}
let trying=-1,outAt=0;
function testPage(){
  const l=all().filter(x=>x.pad),x=l.find(x=>x.pad.index==trying)||l.find(x=>x.pad.index==at)||l[0];trying=x?x.pad.index:-1;const k=x?S.look.hand.pad||x.make:make();
  return `<div class="head"><div><h1>Test the controller</h1><p>Press anything on it. While this page is open, the buttons only light up here.</p></div><button class="btn" data-do="padtestend" data-k="padtestend">Done</button></div>
  <section class="panel stack pp-test" data-make="${k}"><div class="set">${l.length>1?l.map(y=>`<button class="btn" data-do="padtry" data-n="${y.pad.index}" data-k="pt${y.pad.index}" aria-pressed="${y==x}">${esc(y.name)}</button>`).join(''):`<b>${x?esc(x.name):'No controller yet'}</b>`}<span class="soft">${x?'Connected':'Waiting for one'}${x&&x.pad.mapping!='standard'?'. The browser doesn\'t know this one, so its buttons may light up in other places':''}</span></div>${drawing(k)}<div class="pp-now" role="status"></div>
  <p class="soft">To leave without a mouse, hold ${face_(btn('back',x?.make||kind),k)} for a second.</p></section>`;
}
function testing(l){
  const p=l.find(p=>p.index==trying)||l[0];if(p.index!=trying){trying=p.index;draw(true)}
  show($('.pp-test'),p);const n=btn('back',kindOf(p.id));if(!down(p,n))outAt=0;else if(!outAt)outAt=performance.now();else if(performance.now()-outAt>1000){outAt=0;seen=true;by='pad';kind=kindOf(p.id);at=p.index;endTest()}
}
const endTest=()=>{test=null;gone=true;location.replace('#/controllers')};

// ---------- the page ----------
const LINK={usb:'USB cable',bluetooth:'Bluetooth',wireless:'Xbox wireless (adapter or Bluetooth)'},LEVEL={full:'Full',medium:'Medium',low:'Low',empty:'Almost empty'};
const power=n=>!n?'':n.battery>=0?n.battery+'%'+(n.charging?', charging':''):LEVEL[n.level]||'';
let tab='',chose=false;
const row_=(t,p,c)=>`<div class="opt"><div><b>${t}</b>${p?`<p>${p}</p>`:''}</div><div class="set">${c}</div></div>`;
const choice=(k,label,v,l)=>`<select data-pad="${k}" data-k="pad${k}" aria-label="${label}">${l.map(x=>opt(x[0],x[1],v)).join('')}</select>`;
const flip=(k,t,p,v)=>`<label class="opt"><span><b>${t}</b>${p?`<span class="soft">${p}</span>`:''}</span><input type="checkbox" class="switch" role="switch" data-padon="${k}" data-k="pad${k}" ${v?'checked':''}></label>`;
function page(){
  if(route().id=='test'){test=testing;return testPage()}
  test=null;if(Date.now()-asked>5000)look_();
  const s=set(),l=all(),big=S.look.big;if(!chose)tab=mine()?.make||tab||'xbox';
  const d=(t,v)=>`<div><dt>${t}</dt><dd>${v}</dd></div>`,off=s.pref&&!l.some(x=>x.key==s.pref);
  const one=x=>{const n=x.sys,skip=s.skip.includes(x.key),now=x.pad&&x.pad.index==at&&!skip,p=power(n);return `<article class="pp-one${now?' now':''}"><div class="pp-pic">${ic('emulators')}</div><div><h3>${esc(x.name)}</h3><p class="standing ${skip?'':x.pad?'good':'new'}">${skip?'Ignored':now?'Connected, and in use':x.pad?'Connected':'Connected. Press any button on it to wake it up here'}</p>
  <dl>${d('Maker',esc(n?.maker||{'054c':'Sony Interactive Entertainment','045e':'Microsoft','057e':'Nintendo'}[x.key.slice(0,4)]||'Unknown'))}${d('Type',n?{dualsense:'PlayStation 5 DualSense',edge:'PlayStation 5 DualSense Edge',dualshock:'PlayStation 4 DualShock',xbox:'Xbox',nintendo:'Nintendo'}[n.kind]||'Game controller':/^(054c|045e|057e)/.test(x.key)?MAKE[x.make]:'Game controller')}${d('Connection',n&&LINK[n.link]||'Can\'t be told')}${d('Battery',p?esc(p):n?.link=='usb'&&n.kind=='xbox'?'Powered by the cable':'Not reported')}${d('Buttons',!x.pad?'Known once it is awake':x.pad.mapping=='standard'?'All recognized':'An unusual layout. Set it up under Buttons')}${d('Vibration',n?.fx||x.pad?.vibrationActuator?'Yes':'Not from here')}</dl></div>
  <div class="set">${skip?`<button class="btn" data-do="padskip" data-id="${x.key}" data-v="" data-k="ps${x.key}">Use it again</button>`:`${s.pref==x.key?`<button class="btn" data-do="padpref" data-id="" data-k="pp${x.key}" aria-pressed="true">Preferred</button>`:x.key?`<button class="btn" data-do="padpref" data-id="${x.key}" data-name="${esc(x.name)}" data-k="pp${x.key}">Make it the preferred one</button>`:''}${x.key?`<button class="btn" data-do="padskip" data-id="${x.key}" data-v="1" data-k="ps${x.key}">Ignore it</button>`:''}`}</div></article>`};
  const lay=layout(tab),known=Object.entries(DOES);
  return `<div class="head"><div><h1>Controllers</h1><p>PlayStation and Xbox controllers work as soon as they are connected, by cable or wirelessly.</p></div><a class="btn go" href="#/controllers/test" data-k="padtest">Test the buttons</a>${LINUX?'':'<button class="btn" data-do="padblue" data-k="padblue">Bluetooth settings</button>'}</div>
  <section class="panel stack"><h2>Connected</h2>${l.map(one).join('')||'<p class="soft">None right now. Connect one with its cable, or pair it in the Bluetooth settings of your PC, and press any button on it.</p>'}${off?row_(esc(s.prefName||'Your preferred controller'),'Your preferred controller. It isn\'t connected.','<button class="btn" data-do="padpref" data-id="" data-k="padforget">Forget it</button>'):''}
  <div>${flip('auto','Listen to every controller','The one you touch is the one in use. Switched off, only your preferred controller counts while it is connected.',s.auto)}</div>${LINUX?'':'<p class="soft small">Pairing and removing a wireless controller is done in the Bluetooth settings.</p>'}</section>
  <section class="panel stack"><div class="head"><div><h2>Buttons</h2><p>What each one does in Big Screen Mode, Handheld Mode and the full library. Games aren't affected.</p></div></div>
  <span class="seg" role="group" aria-label="Make of controller">${Object.keys(MAKE).map(k=>`<button data-do="padtab" data-id="${k}" data-k="ptab${k}" aria-pressed="${tab==k}">${MAKE[k]}</button>`).join('')}</span>
  <div class="set"><select data-pad="use" data-k="paduse" aria-label="Layout for ${MAKE[tab]} controllers">${opt('',`The usual ${MAKE[tab]} layout`,lay?.id||'')}${s.maps.map(m=>opt(m.id,m.name,lay?.id)).join('')}</select><button class="btn" data-do="padnew" data-k="padnew">New layout</button>${lay?'<button class="btn" data-do="padname" data-k="padname">Rename</button><button class="btn" data-do="padreset" data-k="padreset">Reset its buttons</button><button class="btn" data-do="paddrop" data-k="paddrop">Delete</button>':''}</div>
  <div class="pp-map">${known.map(([k,x])=>`<button data-do="padset" data-id="${k}" data-k="pm${k}"><span>${x[0]}</span>${face_(btn(k,tab),tab)}</button>`).join('')}</div>
  <p class="soft">The left stick always moves around and the right one scrolls. Hold ${face_(btn('menu',tab),tab)} to open or leave Big Screen Mode, and hold ${face_(btn('select',tab),tab)} on a game there for more choices.</p></section>
  <section class="panel stack"><h2>Feel</h2><div>${row_('Stick','How far it has to be moved before it counts.',choice('sens','Stick',s.sens,[['low','Less sensitive'],['','Normal'],['high','More sensitive']]))}${row_('Speed','How fast the selection runs on while a direction is held.',choice('speed','Speed',s.speed,[['slow','Slow'],['','Normal'],['fast','Fast']]))}
  ${row_('Vibration','A small tick when you choose something. Works with Xbox controllers, and with a DualSense on its cable.',`${choice('buzz','Vibration',s.buzz,[[0,'Off'],[1,'Light'],[2,'Strong']])}<button class="btn" data-do="padbuzz" data-k="padbuzz">Try it</button>`)}
  ${row_('Button names','What they are called on the screen.',choice('names','Button names',S.look.hand.pad,[['','Go by the controller'],['xbox','Xbox'],['ps','PlayStation'],['nin','Nintendo']]))}</div></section>
  ${LINUX?'':`<section class="panel stack"><h2>DualSense extras</h2><p class="soft">These work while the controller is connected by cable. Over Bluetooth they would switch it to a mode in which many games can't read its buttons, so there it is left alone. Everything else works both ways.</p><div>${row_('Light bar','',choice('light','Light bar',s.light,[['','Leave it alone'],['accent','Your accent color'],['off','Off']]))}${row_('Triggers','Lets L2 and R2 push back a little in Big Screen and Handheld Mode. They are let go before a game starts.',choice('trig','Triggers',s.trig,[['','No resistance'],['light','Light'],['firm','Firm']]))}</div></section>`}
  <section class="panel stack"><h2>In games</h2><p>Each emulator reads your controllers by itself, and the library never touches its settings. It also stops listening while a game has the screen. Which controller is player one, two and so on is chosen in the emulator's own controller settings.</p><div class="set"><a class="btn" href="#/emulators" data-k="pademus">Emulator Center</a></div></section>
  <section class="panel stack"><h2>Big Screen Mode</h2><div>${row_('For a TV and the couch','Your whole library, made for a large screen and a controller. Ctrl+Shift+B opens and closes it as well.',`<button class="btn go" data-do="bigon" data-k="padbig">${BIG.on()?'Its settings':'Open it'}</button>`)}</div></section>`;
}
document.addEventListener('change',e=>{
  const d=e.target.dataset,v=e.target.value;if(d.padon)save({[d.padon]:e.target.checked});
  else if(d.pad=='use')save({make:tab,use:v});else if(d.pad=='names')ask('handsave',{pad:v}).then(r=>{if(r){S=r;draw(true);hints()}});
  else if(d.pad)save({[d.pad]:d.pad=='buzz'?+v:v}).then(r=>{if(r&&(d.pad=='light'||d.pad=='trig')){fx.was=true;fx()}});
});
/// A button can be chosen by pressing it, or from the list for whoever has no controller at hand.
function choose(does){
  const k=tab,d=$('#dlg');let done=false;const end=n=>{if(done)return;done=true;if(listen&&!listen.over)listen=null;if(d.open)d.close();if(n>=0)assign(k,does,n)};
  pop(DOES[does][0],`<p>Press the button you want on your controller, or pick it here.</p><div class="pp-pick">${NAMES[k].map((x,i)=>`<button type="button" data-n="${i}" ${btn(does,k)==i?'aria-current="true"':''}>${face_(i,k)}</button>`).join('')}</div>`,'Close',()=>true);
  d.querySelector('[data-do=shut]').remove();d.querySelector('.pp-pick').onclick=e=>{const b=e.target.closest('button');if(b){e.stopPropagation();end(+b.dataset.n)}};d.addEventListener('close',()=>end(-1),{once:true});hear(end,0);
}
const nameForm=(t,v,go)=>pop(t,field('name','Name',v,'required maxlength="30"'),'Save',go);

/// Called once, when the library has loaded for the first time.
function begin(){look_();if(raw().length)start();setInterval(()=>{if(!timer&&raw().length)start()},1000);hints()}
return{page,begin,btn,nameOf,prompt:prompt_,word,face:face_,hear,assign,list,all,power,mine,fx,hints,does:DOES,make:()=>kind,seen:()=>seen,by:()=>by,leave:()=>{if(test&&route().page!='controllers')test=null},listening:()=>!!listen,usual,
acts:{
  padtab:b=>{tab=b.dataset.id;chose=true;draw(true)},padset:b=>choose(b.dataset.id),padblue:()=>ask('padblue'),
  padpref:b=>save({pref:b.dataset.id,prefName:b.dataset.name||''}),padskip:b=>save({skip:b.dataset.id,on:!!b.dataset.v}),
  padnew:()=>nameForm('New layout','',f=>save({map:'',name:f.name,make:tab,buttons:layout(tab)?.map||{}})),padname:()=>{const l=layout(tab);nameForm('Rename the layout',l.name,f=>save({map:l.id,name:f.name}))},
  padreset:()=>save({map:layout(tab).id,buttons:{}}).then(r=>r&&say('Back to the usual buttons.')),paddrop:()=>{const l=layout(tab);pop(`Delete \u201c${l.name}\u201d?`,'<p>Controllers that use it go back to the usual buttons.</p>','Delete',()=>save({dropmap:l.id}))},
  padbuzz:()=>{const x=mine();if(!x?.pad)return say('Connect a controller and press any button on it first.');if(at<0)at=x.pad.index;if(!pulse(2,set().buzz||1))say('This controller can\'t vibrate from here.')},
  padtry:b=>{trying=+b.dataset.n;draw(true)},padtestend:()=>endTest(),
}};
})();
