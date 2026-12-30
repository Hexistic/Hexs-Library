'use strict';
// The game roulette. The game is chosen first, evenly, from everything that fits; the wheel then turns to it.
const ROULETTE=(()=>{
const MOST=14,TURN=6800; // slices on a wheel, and how long a spin takes
const BLANK={sys:[],skip:[],q:'',genre:'',from:'',to:'',status:'',fav:'',show:'cover',never:false,fresh:false,noDone:false,noRepeat:false,noNeed:true,sound:true};
let slots=[],made='',angle=0,spinning=false,won='',node=null,turn=0,rows=10,mock=null,box=null;
const W=()=>sample?(mock??={w:{...BLANK},seen:[]}).w:S.wheel,seen=()=>sample?(W(),mock.seen):S.seen;
const kind=g=>SYS[g.sys]?g.sys:'other',fresh=g=>g.added&&daysAgo(g.added)<=30;

// ---------- which games can come up ----------
/// Every condition in force: what it is called, whether a game passes, and what to change to lift it.
function rules(w){
  const s=seen(),st={new:STATUS[''],playing:STATUS.playing,done:STATUS.done,full:STATUS.full},q=plain(w.q.trim());
  return[
    w.sys.length&&['Console: '+w.sys.map(k=>SYS[k]?.[0]||k).join(', '),g=>w.sys.includes(kind(g)),{sys:[]}],
    q&&[`Title has “${w.q.trim()}”`,g=>plain(g.title+' '+g.official).includes(q),{q:''}],
    w.genre&&['Genre: '+w.genre,g=>g.genre==w.genre,{genre:''}],
    w.from&&[`From ${w.from} on`,g=>g.date&&g.date.slice(0,4)>=w.from,{from:''}],
    w.to&&[`Up to ${w.to}`,g=>g.date&&g.date.slice(0,4)<=w.to,{to:''}],
    w.status&&[st[w.status],g=>g.status==(w.status=='new'?'':w.status),{status:''}],
    w.fav=='only'&&['Favorites only',g=>g.fav,{fav:''}],
    w.fav=='no'&&['No favorites',g=>!g.fav,{fav:''}],
    w.never&&['Never played',g=>!g.plays&&!g.last,{never:false}],
    w.fresh&&['Added in the last 30 days',fresh,{fresh:false}],
    w.noDone&&['No completed games',g=>!isDone(g),{noDone:false}],
    w.noRepeat&&s.length&&['No repeats',g=>!s.includes(g.id),{noRepeat:false}],
    w.noNeed&&['Emulator ready',g=>!g.need,{noNeed:false}],
    w.skip.length&&['Left out by hand',g=>!w.skip.includes(g.id),'skip'],
  ].filter(Boolean).map(([name,ok,off])=>({name,ok,off}));
}
const pool=(w,but)=>{const r=rules(w).filter(x=>x.name!=but);return visible().filter(g=>r.every(x=>x.ok(g)))};

// ---------- chance ----------
/// A whole number from 0 to n-1, each equally likely. Values that would favor the low numbers are thrown away.
const rand=n=>{const a=new Uint32Array(1),top=Math.floor(2**32/n)*n;do crypto.getRandomValues(a);while(a[0]>=top);return a[0]%n};
const shuffle=l=>{l=[...l];for(let i=l.length-1;i>0;i--){const j=rand(i+1);[l[i],l[j]]=[l[j],l[i]]}return l};
/// Slices for these games: a sample of many, or a few repeated equally often.
function fill(l){
  if(!l.length)return[];const s=shuffle(l).slice(0,MOST).map(g=>g.id);
  return s.length<6?Array.from({length:s.length*Math.ceil(6/s.length)},(_,i)=>s[i%s.length]):s;
}

// ---------- the wheel ----------
function build(){
  const n=slots.length,step=360/n,at=(d,r)=>{const a=(d-90)*Math.PI/180;return(500+r*Math.cos(a)).toFixed(2)+' '+(500+r*Math.sin(a)).toFixed(2)},tone=i=>i==n-1&&n%2?2:i%2,show=W().show;
  node=document.createElement('div');node.className='wheel';node.style.setProperty('--w',Math.min(17,58*Math.tan(Math.PI/n))+'%');node.style.setProperty('--f',Math.min(1,9/n+.2));
  node.innerHTML=`<svg viewBox="0 0 1000 1000" aria-hidden="true"><circle class="rim" cx="500" cy="500" r="496"/>${slots.map((_,i)=>`<path class="t${tone(i)}" data-n="${i}" d="M500 500L${at(i*step-step/2,462)}A462 462 0 0 1 ${at(i*step+step/2,462)}z"/>`).join('')}${slots.map((_,i)=>{const[x,y]=at(i*step+step/2,479).split(' ');return`<circle class="peg" cx="${x}" cy="${y}" r="7.500"/>`}).join('')}</svg>`
    +slots.map((id,i)=>{const g=byId(id);return`<div class="slot t${tone(i)}" data-n="${i}" style="--a:${i*step}deg">${show=='title'?`<span class="tag"><span>${esc(g.title)}</span></span>`:`<span class="art">${cover(g).replaceAll(' loading="lazy"','')}</span>`}</div>`}).join('');
  paint();
}
let flap=0,passed=0;
function paint(){
  if(!node||!slots.length)return;node.style.transform=`rotate(${angle}deg)`;
  const step=360/slots.length,now=Math.floor((angle+step/2)/step);
  if(now!=passed){if(spinning){flap=24;tick()}passed=now}else flap*=.82;
  const f=$('.flap');if(f)f.style.transform=`rotate(${-flap}deg)`;
}
/// Keeps the wheel in step with the library and the filters, but never while it turns or shows a result.
function sync(){
  if(route().page!='roulette')return;
  if(!spinning&&won&&!byId(won))won='';
  if(!spinning&&(!won||!slots.every(byId))){const l=pool(W()),key=W().show+l.map(g=>g.id).join();if(key!=made){made=key;slots=fill(l);slots.length?build():node=null}}
  const b=$('#wheelbox');if(b&&node&&node.parentElement!=b)b.replaceChildren(node);
  if(node)node.classList.toggle('over',!!won&&!spinning);
  const f=$('.flap');if(f)f.style.transform=`rotate(${-flap}deg)`;
}
function spin(){
  if(spinning)return;const l=pool(W());if(!l.length)return draw(true);
  const g=l[rand(l.length)],ids=new Set(l.map(x=>x.id)),on=new Set(slots);
  if(!slots.length||slots.some(i=>!ids.has(i))||l.length<=MOST&&on.size!=l.length)slots=fill(l);
  if(!slots.includes(g.id)){const step=360/slots.length,far=Math.round(((180-angle)%360+360)%360/step)%slots.length;slots[far]=g.id} // a slice at the bottom, away from the pointer
  made='';build();won='';spinning=true;const me=++turn;draw(true);
  const step=360/slots.length,spots=slots.flatMap((id,i)=>id==g.id?[i]:[]),i=spots[rand(spots.length)],lean=(rand(1001)/1000-.5)*.76*step,from=angle,to=from+360*6+(((lean-i*step-from)%360)+360)%360,long=matchMedia('(prefers-reduced-motion:reduce)').matches?500:TURN,t0=performance.now();
  passed=Math.floor((angle+step/2)/step);
  const end=()=>{if(me!=turn)return;turn++;angle=to%360;flap=0;spinning=false;passed=Math.floor((angle+step/2)/step);paint();stop(g,i)};
  const go=now=>{
    if(me!=turn)return;if(route().page!='roulette'){turn++;spinning=false;made='';return} // left before it stopped: nothing was picked
    const t=Math.min(1,Math.max(0,(now-t0)/long));angle=from+(to-from)*(1-(1-t)**3.2);paint();t<1?requestAnimationFrame(go):end();
  };
  requestAnimationFrame(go);setTimeout(()=>{if(route().page=='roulette')end()},long+400); // in case the window was covered and stopped drawing
}
async function stop(g,i){
  won=g.id;node.querySelectorAll(`[data-n="${i}"]`).forEach(e=>e.classList.add('win'));
  const r0=performance.now(),show=()=>{ // straight away, and again once it is saved and the page has been redrawn
    if(route().page!='roulette')return;const r=$('.result');if(!r)return;r.classList.add('pop');if(r.firstElementChild)r.firstElementChild.style.animationDelay=(r0-performance.now())+'ms';r.querySelector('.btn')?.focus({preventScroll:true});return r};
  draw(true);const r=show();chime();if(r&&r.getBoundingClientRect().bottom>innerHeight)r.scrollIntoView({block:'center',behavior:'smooth'});
  if(sample){SAMPLEH.spins.push({id:'x'+SAMPLEH.spins.length,game:g.id,title:g.title,sys:g.sys,sysName:g.sysName,at:new Date().toISOString(),played:false});if(!mock.seen.includes(g.id))mock.seen.push(g.id);draw(true)}
  else if(!await api('spin',{id:g.id})){won='';made='';draw(true);return}
  show();
}

// ---------- sound, made on the spot ----------
let heard=0;
function wake(){if(!W().sound)return;try{box??=new AudioContext();if(box.state=='suspended')box.resume()}catch{box=null}}
function tick(){
  if(!box||!W().sound||performance.now()-heard<32)return;heard=performance.now();
  const t=box.currentTime,o=box.createOscillator(),v=box.createGain();o.type='triangle';o.frequency.setValueAtTime(1900,t);o.frequency.exponentialRampToValueAtTime(420,t+.03);v.gain.setValueAtTime(.16,t);v.gain.exponentialRampToValueAtTime(.001,t+.045);o.connect(v).connect(box.destination);o.start(t);o.stop(t+.05);
}
function chime(){
  if(!box||!W().sound)return;[523.25,659.25,783.99,1046.5].forEach((f,i)=>{const t=box.currentTime+i*.09,o=box.createOscillator(),v=box.createGain();o.type='triangle';o.frequency.value=f;v.gain.setValueAtTime(.0001,t);v.gain.exponentialRampToValueAtTime(.14,t+.015);v.gain.exponentialRampToValueAtTime(.0001,t+(i==3?.7:.25));o.connect(v).connect(box.destination);o.start(t);o.stop(t+.75)});
}

// ---------- the page ----------
function result(l){
  const g=won&&byId(won);
  if(g)return`<section class="result panel" aria-live="polite">${cover(g)}<div class="say"><p class="soft">The wheel picked</p><h2>${esc(g.title)}</h2><p class="soft">${esc([g.sysName,g.genre,g.date.slice(0,4)].filter(Boolean).join(', '))}</p>${status(g)}<div class="set">${playBtn(g,1)}<button class="btn big" data-do="spin" data-k="again">Spin again</button></div><div class="set"><a class="link" href="#/game/${g.id}">See the game</a><button class="link" data-do="wheelout" data-id="${g.id}">Leave it out from now on</button></div></div></section>`;
  if(spinning)return'<section class="result panel idle"><h2>Round it goes...</h2></section>';
  if(l.length)return`<section class="result panel idle">${CAT}<div class="say"><h2>Can't decide?</h2><p class="soft">Press Spin. ${l.length==1?'Only one game fits right now, so there is no suspense.':`Any of ${n1(l.length,'game')} can come up, each with the same chance.`}${l.length>MOST?` The wheel has room to show ${MOST}.`:''}</p></div></section>`;
  const r=rules(W()),help=r.map(x=>[x,pool(W(),x.name).length]).filter(x=>x[1]).sort((a,b)=>b[1]-a[1]).slice(0,4);
  return`<section class="result panel idle"><div class="say"><h2>No game fits all of that.</h2><p class="soft">${help.length?'Lifting one of these is enough:':'Several of your filters rule everything out together. Clear them and start again.'}</p><div class="set">${help.map(([x,n])=>`<button class="btn" data-do="wheellift" data-name="${esc(x.name)}">${esc(x.name)} <span class="num soft">${n1(n,'game')}</span></button>`).join('')}<button class="link" data-do="wheelclear">Clear everything</button></div></div></section>`;
}
function page(){
  const all=visible();if(!all.length)return firstRun();
  const w=W(),l=pool(w),cons=ORDER.filter(k=>all.some(g=>kind(g)==k)),genres=[...new Set(all.map(g=>g.genre).filter(Boolean))].sort(abc.compare),years=[...new Set(all.map(g=>g.date.slice(0,4)).filter(Boolean))].sort(),need=all.filter(g=>g.need).length,out=w.skip.map(byId).filter(Boolean),spins=[...hist().spins].reverse();
  const sel=(k,t,o)=>`<select data-w="${k}" data-k="w${k}" aria-label="${t}" class="${w[k]?'on':''}">${opt('',t,w[k])}${o.map(x=>opt(x[0],x[1],w[k])).join('')}</select>`,box=(k,t)=>`<label class="check"><input type="checkbox" data-w="${k}" data-k="w${k}" ${w[k]?'checked':''}> <span>${t}</span></label>`,pick=(k,o)=>`<span class="seg" role="group">${o.map(([v,t])=>`<button data-do="wheelset" data-w="${k}" data-v="${v}" data-k="w${k+v}" aria-pressed="${w[k]==v}">${t}</button>`).join('')}</span>`;
  return`<div class="head"><div><h1>Game Roulette</h1><p>For when you want to play something and can't settle on what.</p></div></div>
  <div class="table"><div class="stage${l.length||won||spinning?'':' bare'}"><div id="wheelbox"></div><svg class="flap" viewBox="0 0 60 92" aria-hidden="true"><path d="M8 26a22 22 0 1 1 44 0L30 90z"/><circle cx="30" cy="26" r="8"/></svg><button class="hub" data-do="spin" data-k="spin" ${spinning||!l.length?'disabled':''}>Spin</button></div>
  <div class="stack">${result(l)}
  <fieldset class="panel stack" ${spinning?'disabled':''}><legend class="none">Filters</legend><div class="head"><h2>What can come up</h2><span class="soft" id="wcount">${n1(l.length,'game')}</span></div>
  <div class="chips" role="group" aria-label="Consoles">${cons.map(k=>`<button class="chip" data-do="wheelsys" data-v="${k}" data-k="ws${k}" aria-pressed="${w.sys.includes(k)}"><i style="--c:${SYS[k][1]}"></i>${SYS[k][0]}</button>`).join('')}</div>
  <div class="filters"><input id="wq" data-k="wq" type="search" value="${esc(w.q)}" placeholder="Title has..." aria-label="Title has" autocomplete="off" maxlength="80">${sel('genre','Any genre',genres.map(x=>[x,x]))}${sel('status','Any status',[['new',STATUS['']],['playing',STATUS.playing],['done',STATUS.done],['full',STATUS.full]])}${sel('from','From any year',years.map(x=>[x,'From '+x]))}${sel('to','To any year',years.map(x=>[x,'To '+x]))}</div>
  <div class="ticks2">${box('never','Never played')}${box('fresh','Added in the last 30 days')}</div>
  <div class="set"><span>Favorites</span>${pick('fav',[['','Included'],['only','Only these'],['no','Left out']])}</div>
  <h3>Leave out</h3><div class="ticks2">${box('noDone','Completed games')}${box('noRepeat',`Games already picked this session${seen().length?` <span class="num soft">${seen().length}</span>`:''}`)}${box('noNeed',`Games without a working emulator${need?` <span class="num soft">${need}</span>`:''}`)}</div>
  ${out.length?`<div class="chips">${out.slice(0,24).map(g=>`<button class="chip" data-do="wheelin" data-id="${g.id}" aria-label="Put ${esc(g.title)} back" title="Put it back">${esc(g.title)} <span aria-hidden="true">✕</span></button>`).join('')}${out.length>24?`<span class="soft">and ${out.length-24} more</span>`:''}</div>`:''}
  <div class="set"><button class="btn" data-do="wheelpick" data-k="wheelpick">Choose games to leave out</button><button class="link" data-do="wheelreset">Reset exclusions</button><button class="link" data-do="wheelclear">Clear filters</button></div>
  <h3>The wheel</h3><div class="set">${pick('show',[['cover','Covers'],['title','Titles']])}${box('sound','Sound')}</div></fieldset></div></div>
  <section class="stack"><div class="head"><h2>Past spins</h2>${spins.length?'<button class="btn" data-do="wheelforget">Clear history</button>':''}</div>${spins.length?`<div class="scroll panel"><table class="list"><tr><th></th><th>Game</th><th>Console</th><th>Picked</th><th>Started</th><th>Completed</th></tr>${spins.slice(0,rows).map(s=>{const g=byId(s.game);return`<tr><td><span class="thumb">${g?cover(g):''}</span></td><td>${g?`<a href="#/game/${g.id}">${esc(g.title)}</a>`:esc(s.title)}</td><td>${esc(s.sysName)}</td><td>${new Date(s.at).toLocaleString(undefined,{month:'short',day:'numeric',year:'numeric',hour:'numeric',minute:'2-digit'})}</td><td>${s.played?'Yes':'<span class="soft">No</span>'}</td><td>${!g?'<span class="soft">No longer in the library</span>':isDone(g)?status(g):'<span class="soft">Not yet</span>'}</td></tr>`}).join('')}</table></div>${spins.length>rows?'<button class="btn" data-do="wheelmore" style="justify-self:start">Show more</button>':''}`:'<p class="soft">What the wheel picks is listed here.</p>'}</section>`;
}

// ---------- actions ----------
function set(x){if(spinning)return;won='';if(sample){Object.assign(W(),x);draw(true);return}Object.assign(S.wheel,x);draw(true);return api('wheelset',x)}
async function skip(ids,on){won='';if(sample){const w=W();w.skip=on?[...new Set([...w.skip,...ids])]:w.skip.filter(i=>!ids.includes(i));draw(true);return true}return api('wheelskip',{games:ids,on})}
const acts={
  spin:()=>{wake();spin()},
  wheelset:b=>set({[b.dataset.w]:b.dataset.v}),
  wheelsys:b=>{const s=W().sys,v=b.dataset.v;return set({sys:s.includes(v)?s.filter(x=>x!=v):[...s,v]})},
  wheelout:async b=>{const t=byId(b.dataset.id).title;if(await skip([b.dataset.id],true))say(t+' won\'t come up again.')},wheelin:b=>skip([b.dataset.id],false),
  wheellift:b=>{const r=rules(W()).find(x=>x.name==b.dataset.name);if(r)return r.off=='skip'?skip([...W().skip],false):set(r.off)},
  wheelreset:async()=>{won='';if(sample){Object.assign(W(),{skip:[],noDone:false,noRepeat:false,noNeed:true});mock.seen=[];draw(true)}else if(!await api('wheelreset'))return;say('Exclusions are back to the start.')},
  wheelclear:async()=>{const c={sys:[],q:'',genre:'',from:'',to:'',status:'',fav:'',never:false,fresh:false};if(!pool({...W(),...c}).length)await acts.wheelreset();return set(c)},
  wheelpick:()=>{const w=W();pop('Leave these out',`<input id="pickq" type="search" placeholder="Find a game" aria-label="Find a game" autocomplete="off"><div class="pickgames">${visible().sort(T).map(g=>`<label class="check" data-t="${esc(plain(g.title))}"><input type="checkbox" name="${g.id}" ${w.skip.includes(g.id)?'checked':''}> <span>${esc(g.title)} <span class="soft">${esc(sysOf(g)[0])}</span></span></label>`).join('')}</div>`,'Save',async f=>{const now=visible().map(g=>g.id),add=now.filter(i=>f[i]&&!w.skip.includes(i)),drop=now.filter(i=>!f[i]&&w.skip.includes(i));if(drop.length&&!await skip(drop,false))return;return add.length?skip(add,true):true})},
  wheelforget:()=>pop('Clear the roulette history?','<p>Every past spin goes. Your games, play time and exclusions stay as they are.</p>','Clear it',async()=>{if(sample){SAMPLEH.spins=[];draw(true);return true}return api('clearspins')}),
  wheelmore:()=>{rows+=30;draw(true)},
};
document.addEventListener('change',e=>{const t=e.target,k=t.dataset?.w;if(k&&/INPUT|SELECT/.test(t.tagName))set({[k]:t.type=='checkbox'?t.checked:t.value});else if(t.id=='wq')set({q:t.value})});
document.addEventListener('input',e=>{if(e.target.id!='wq')return;W().q=e.target.value;won='';const l=pool(W());$('#wcount').textContent=n1(l.length,'game');$('.result').outerHTML=result(l);$('.hub').disabled=!l.length;$('.stage').classList.toggle('bare',!l.length);if(!l.length)$('#wheelbox').replaceChildren();sync()});

return{page,acts,after:sync,rules,pool,rand,fill,state:()=>({slots:[...slots],angle,spinning,won})};
})();
