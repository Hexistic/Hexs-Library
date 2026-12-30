'use strict';
// The download manager: its page, the button at the top, and the progress shown on other pages.
const DOWNLOADS=(()=>{
let D={list:[]},shape='',was=null,asking=false;
const going=j=>['active','waiting','working'].includes(j.state),n=()=>S?.dl?S.dl.active+S.dl.waiting:0;
const bytes=b=>b>1e9?(b/1073741824).toFixed(2)+' GB':b>1e7?Math.round(b/1048576)+' MB':b>1e6?(b/1048576).toFixed(1)+' MB':Math.max(b?1:0,Math.round(b/1024))+' KB';
const left=s=>s<0?'':s<60?Math.max(1,Math.round(s))+' s left':s<3600?Math.round(s/60)+' min left':(s/3600).toFixed(1)+' h left';
const part=j=>j.size?Math.min(100,j.got/j.size*100):0;
const far=j=>j.state=='working'?j.note||'Checking the file':j.state=='waiting'?'Waiting for its turn':j.state=='paused'?`Paused at ${bytes(j.got)}${j.size?' of '+bytes(j.size):''}`:j.note?j.note:[`${bytes(j.got)}${j.size?' of '+bytes(j.size):''}`,j.speed?bytes(j.speed)+' a second':'',left(j.left)].filter(Boolean).join(', ');
const bar=j=>`<span class="meter${j.state=='working'||j.state=='active'&&!j.size?' busybar':''}" role="progressbar" aria-label="${esc(j.title)}" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${Math.round(part(j))}"><i style="--v:${j.state=='working'?100:part(j)}%"></i></span>`;
// Progress for one thing, to put on its own page.
const of=(kind,what)=>D.list.find(j=>j.kind==kind&&j.what==what&&j.state!='done');
const strip=j=>`<div class="strip" data-job="${j.id}">${j.state=='failed'?'':bar(j)}<p class="far"><span data-far${j.state=='failed'?' class="warn"':''}>${esc(j.state=='failed'?j.error:far(j))}</span><a class="link" href="#/downloads">Downloads</a></p></div>`;

const kindOf=j=>j.kind=='game'?'Game for '+sysLong(j.sys):j.kind=='core'?'RetroArch core':['Emulator',j.version&&'version '+j.version].filter(Boolean).join(', ');
const btn=(what,t,j,go)=>`<button class="btn${go?' go':''}" data-do="${what}" data-id="${j.id}" data-k="${what+j.id}" aria-label="${t}: ${esc(j.title)}">${t}</button>`;
function line(j){
  const done=j.state=='done',bad=j.state=='failed';
  return`<li class="job${bad?' bad':''}" data-job="${j.id}"><div class="what"><b>${esc(j.title)}</b><span class="soft">${esc(kindOf(j))}</span></div>
  <div class="how">${done?`<p>${esc(j.note||(j.kind=='game'?'In your library':'Finished'))}</p><p class="soft">${ago(j.doneAt)}, ${bytes(j.size)} from ${esc(j.host)}. ${j.proven?'Matches the checksum its makers published.':'Its makers publish no checksum.'} ${j.scan?'Microsoft Defender found nothing wrong.':'It could not be scanned.'}</p>`:bad?`<p class="warn">${esc(j.error)}</p>`:`${bar(j)}<p class="far"><span data-far>${esc(far(j))}</span><span class="num" data-pct>${j.size&&j.state!='working'?Math.floor(part(j))+'%':''}</span></p>`}</div>
  <div class="set">${done?`${j.kind=='game'&&byId(j.game)?`<a class="btn" href="#/game/${j.game}">See the game</a>`:j.kind!='game'?`<a class="btn" href="#/emulator/${j.kind=='core'?'retroarch':j.what}">See the emulator</a>`:''}${btn('dlopen','Show file',j)}${btn('dlclear','Take off the list',j)}`:bad?`${btn('dlresume','Retry',j,1)}${btn('dlcancel','Remove',j)}${j.page?`<button class="btn" data-do="help" data-site="source" data-url="${esc(j.page)}">Official page</button>`:''}`:j.state=='working'?'':`${j.state=='paused'?btn('dlresume','Resume',j,1):btn('dlpause','Pause',j)}${btn('dlcancel','Cancel',j)}`}</div></li>`;
}
function page(){
  look();
  const l=D.list,s=(t,x,more='')=>x.length?`<section class="stack"><div class="head"><h2>${t}</h2>${more}</div><ul class="jobs">${x.map(line).join('')}</ul></section>`:'',now=l.filter(going),done=l.filter(j=>j.state=='done');
  return`<div class="head"><div><h1>Downloads</h1><p>Two at a time, in order. They carry on while you look around, and pick up where they were if the library closes.</p></div></div>
  ${l.length?s('Under way',[...now].reverse())+s('Paused',l.filter(j=>j.state=='paused'))+s('Failed',l.filter(j=>j.state=='failed'))+s('Finished',done,'<button class="link" data-do="dlclear" data-k="dlclearall">Clear finished</button>')
  :`<section class="empty"><h2>Nothing here yet.</h2><p>Emulators and games you get show up here with their progress.</p><div class="set"><a class="btn go" href="#/store">Visit the Game Store</a><a class="btn" href="#/emulators">Emulator Center</a></div></section>`}`;
}

// ---------- keeping up ----------
// The list is newer than what the last look at the whole library said.
const count=()=>{const c=(...s)=>D.list.filter(j=>s.includes(j.state)).length;if(S?.dl)Object.assign(S.dl,{active:c('active','working'),waiting:c('waiting'),paused:c('paused'),failed:c('failed')})};
// Numbers change in place. The page is only drawn again when something starts, stops or fails.
function take(r){
  if(!r)return;
  const before=was;was=new Map(r.list.map(j=>[j.id,j.state]));D=r;count();
  if(before)for(const j of r.list)if(before.has(j.id)&&before.get(j.id)!=j.state){
    if(j.state=='done')say(j.kind=='game'?j.note||j.title+' is in your library.':j.title+': '+(j.note||'done').toLowerCase()+'.');
    if(j.state=='failed')say(j.title+" couldn't be finished. "+j.error);
  }
  const now=r.list.map(j=>j.id+j.state).join();
  if(now!=shape){shape=now;top();if(before&&!sample)api('state');if(['downloads','emulator','emulators','store','storegame'].includes(route().page))typing()||$('dialog[open]')?dirty=true:draw(true);return}
  for(const j of r.list)if(going(j))for(const e of $$(`[data-job="${j.id}"]`)){
    const i=e.querySelector('.meter i'),t=e.querySelector('[data-far]'),p=e.querySelector('[data-pct]');
    if(i){i.style.setProperty('--v',(j.state=='working'?100:part(j))+'%');i.parentNode.setAttribute('aria-valuenow',Math.round(part(j)))}
    if(t)t.textContent=far(j);if(p)p.textContent=j.size&&j.state!='working'?Math.floor(part(j))+'%':'';
  }
  top();
}
async function look(){if(asking)return;asking=true;try{take(await ask('downloads'))}finally{asking=false}}
// The button at the top, there on every page while something is going on.
function top(){
  const e=$('#dl'),l=D.list.filter(going),stopped=S?.dl?S.dl.paused+S.dl.failed:0;e.hidden=!(l.length||n()||stopped);if(e.hidden)return;
  const size=sum(l,j=>j.size),got=sum(l,j=>j.got),p=size?Math.floor(got/size*100):0,failed=S.dl.failed,t=l.length||n()?`${n1(l.length||n(),'download')}, ${p}%`:failed?`${n1(failed,'download')} failed`:`${n1(S.dl.paused,'download')} paused`;
  e.style.setProperty('--v',p+'%');e.classList.toggle('bad',!l.length&&failed>0);if(e.lastElementChild.textContent!=t)e.lastElementChild.textContent=t;
}
let seen=-1;
setInterval(()=>{if(!S?.dl)return;if(n()||D.list.some(going))look();else if(S.dl.v!=seen){look()}seen=S.dl.v},800);

const act=name=>async b=>{const r=await ask(name,{id:b.dataset.id});if(r)take(r)};
const acts={dlpause:act('dlpause'),dlresume:act('dlresume'),dlclear:act('dlclear'),dlopen:b=>ask('dlopen',{id:b.dataset.id}),
  dlcancel:b=>{const j=D.list.find(x=>x.id==b.dataset.id);if(!j)return;if(j.state=='failed'||j.got<5e6)return act('dlcancel')(b);pop(`Cancel ${j.title}?`,`<p>The ${bytes(j.got)} that already arrived will be thrown away. To carry on later, pause it instead.</p>`,'Cancel the download',async()=>{const r=await ask('dlcancel',{id:j.id});if(r)take(r);return r})}};
return{page,acts,of,strip,look,bytes,top,count:n};
})();
