'use strict';
// The profile's showcase: which sections it has, in what order and how they look. Changed under Customize, with the profile itself as the preview.
const SHOWCASE=(()=>{
const LOOKS={row:'One row',grid:'Grid',list:'List',chart:'Chart',numbers:'Numbers'};
// id: name, whether it shows at first, looks to choose from (the first is the usual one), most items, half width at first
const DEF={
  facts:{t:'At a glance',on:1},
  featured:{t:'Featured games',looks:['row','grid','list'],picks:1},
  time:{t:'Play time',on:1,half:1,looks:['numbers','chart','list'],n:5,max:20},
  consoles:{t:'Favorite consoles',on:1,half:1,looks:['numbers','chart'],n:5,max:15},
  goals:{t:'Personal goals',on:1,n:5,max:20},
  favs:{t:'Favorite games',looks:['row','grid','list'],n:10,max:30},
  best:{t:'Highest rated',on:1,looks:['row','grid','list'],n:10,max:30},
  recent:{t:'Recently played',on:1,looks:['row','grid','list'],n:10,max:30},
  finished:{t:'Recently completed',looks:['row','grid','list'],n:10,max:30},
  stats:{t:'Gaming statistics',looks:['chart','numbers']},
  won:{t:'Achievements',on:1,looks:['row','list'],n:8,max:30},
  milestones:{t:'Milestones',n:6,max:20},
  activity:{t:'Activity',on:1,n:6,max:20},
  reviews:{t:'Latest reviews',on:1,looks:['grid','list'],n:3,max:12},
  days:{t:'Days played',on:1},
  cast:{t:'Favorite characters',on:1,looks:['row','list'],n:10,max:30},
};
const usual=()=>Object.entries(DEF).map(([id,d])=>({id,on:!!d.on,half:!!d.half,style:'',n:d.n||10,picks:[]}));
// What was saved, with sections that came later added at the end, switched off.
const list=()=>{const l=draft?draft.shows:S.shows;if(!l?.length)return usual();return[...l.filter(s=>DEF[s.id]),...usual().filter(s=>!l.some(x=>x.id==s.id)).map(s=>({...s,on:s.id=='cast'}))]};
const styleOf=s=>s.style||DEF[s.id].looks?.[0]||'';

// ---------- the sections ----------
const sect=(t,inner,href,link,panel)=>`<section class="${panel?'panel ':''}stack"><div class="head"><h2>${t}</h2>${href?`<a class="link" href="${href}">${link}</a>`:''}</div>${inner}</section>`;
const shelf=(t,l,s,f,href,link)=>{l=l.slice(0,s.n);if(!l.length)return'';const k=styleOf(s);return sect(t,k=='list'?`<ul class="tight panel">${l.map(g=>`<li><span class="thumb">${cover(g)}</span><div><a href="#/game/${g.id}"><b>${esc(g.title)}</b></a><span class="soft">${esc(sysOf(g)[0])}</span></div><span class="soft num">${f?f(g):''}</span></li>`).join('')}</ul>`:k=='grid'?`<div class="grid">${l.map(g=>card(g,f&&f(g))).join('')}</div>`:row(l,f),href,link)};
function finished(){const at={};for(const e of hist().events)if((e.kind=='done'||e.kind=='full')&&(!at[e.game]||e.at>at[e.game]))at[e.game]=e.at;return visible().filter(isDone).sort((a,b)=>(at[b.id]||'').localeCompare(at[a.id]||'')||T(a,b)).map(g=>({...g,when:at[g.id]}))}

// Moments worked out from the dated sessions, completions and arrivals. Undated play time from old versions counts, but gets no date of its own.
function milestones(l){
  const h=hist(),out=[],ses=[...h.sessions].sort((a,b)=>a.start.localeCompare(b.start)),put=(at,t,g)=>at&&out.push({at,t,g});
  if(ses[0])put(ses[0].start,'First session on record',ses[0]);
  let run=Math.max(0,sum(l,g=>g.seconds)-sum(ses,s=>s.seconds));for(const s of ses){const a=run/3600;run+=s.seconds;for(const m of[1,10,25,50,100,250,500,1000,2500,5000])if(a<m&&run/3600>=m)put(s.start,`${n1(m,'hour')} played`,s)}
  const once=new Set(),done=[...h.events].filter(e=>e.kind=='done'||e.kind=='full').sort((a,b)=>a.at.localeCompare(b.at)).filter(e=>!once.has(e.game)&&once.add(e.game));for(const n of[1,5,10,25,50,100,250])if(done[n-1])put(done[n-1].at,n==1?'First game completed':n+' games completed',done[n-1]);
  const full=done.find(e=>e.kind=='full');if(full)put(full.at,'First game completed 100%',full);
  const added=l.map(g=>g).filter(g=>g.added).sort((a,b)=>a.added.localeCompare(b.added));for(const n of[10,50,100,250,500,1000,2500])if(added[n-1])put(added[n-1].added,n.toLocaleString()+' games in the library');
  const aims=AIMS.all().filter(x=>x.a.done).sort((a,b)=>a.a.done.localeCompare(b.a.done));for(const n of[1,10,25,50,100])if(aims[n-1])put(aims[n-1].a.done,n==1?'First personal goal completed':n+' personal goals completed',{game:aims[n-1].g.id,title:aims[n-1].g.title});
  const long=ses.reduce((a,b)=>b.seconds>(a?.seconds||0)?b:a,null);if(long&&long.seconds>=1800)put(long.start,`Longest session, ${hours(long.seconds)}`,long);
  return out.sort((a,b)=>b.at.localeCompare(a.at));
}

const MAKE={
  facts:l=>{const total=sum(l,g=>g.seconds),done=l.filter(isDone).length;return`<div class="facts">${fact(l.length.toLocaleString(),l.length==1?'game in the library':'games in the library','#/library')}${fact(total>=30?hours(total):'0 h','played','#/stats')}${fact(done,'completed','#/collection/done')}${fact(l.filter(g=>g.status=='playing').length,'in progress')}${fact(pct(done,l.length)+'%','of the collection completed')}</div>`},
  featured:(l,s)=>{const p=s.picks.map(byId).filter(g=>g&&!g.hidden);return p.length?shelf('Featured games',p,{...s,n:30}):draft?sect('Featured games','<p class="soft">Choose which games to show here, under Showcase.</p>','','',1):''},
  time:(l,s)=>{const total=sum(l,g=>g.seconds),most=AUTO.most[1](l),k=styleOf(s);
    if(k=='list')return most.length?shelf('Most played',most,s,g=>hours(g.seconds),'#/stats','Statistics'):sect('Most played','<p class="soft">Play a game and it takes this spot.</p>','','',1);
    if(k=='chart')return sect('Play time',most.length?bars(most.slice(0,s.n).map(g=>({t:g.title,v:g.seconds,n:hours(g.seconds),href:'#/game/'+g.id}))):'<p class="soft">Play something and it shows up here.</p>','#/stats','Statistics',1);
    const m=most[0];return sect('Most played',`${m?`<div class="pick">${cover(m)}<div><a href="#/game/${m.id}"><b>${esc(m.title)}</b></a><p class="soft">${time(m.seconds)}${total>m.seconds?` of ${hours(total)} in total`:''}</p>${status(m)}${playBtn(m)}</div></div>`:'<p class="soft">Play a game and it takes this spot.</p>'}`,'','',1)},
  consoles:(l,s)=>{const total=sum(l,g=>g.seconds),byTime=group(l,g=>g.sysName,g=>g.seconds).filter(x=>x[1]>=30),byN=group(l,g=>g.sysName,()=>1),t=byTime[0];
    if(styleOf(s)=='chart')return sect('Favorite consoles',bars((byTime.length?byTime:byN).slice(0,s.n).map(([t,v])=>({t,v,n:byTime.length?hours(v):n1(v,'game')}))),'','',1);
    return sect('Favorite console',`<p class="num" style="font-size:28px;line-height:1.2">${esc((t||byN[0])?.[0]||'')}</p><p class="soft">${t?`${hours(t[1])} played, ${pct(t[1],total)}% of your time.`:'Based on how many games you have for it, until you have some play time.'}</p><h3>Completion</h3>${statusSplit(l)}`,'','',1)},
  goals:(l,s)=>{const all=AIMS.all(),o=all.filter(x=>!x.a.done).sort((a,b)=>(b.g.last||'').localeCompare(a.g.last||'')||b.a.made.localeCompare(a.a.made)),d=all.filter(x=>x.a.done).sort((a,b)=>b.a.done.localeCompare(a.a.done));
    if(!all.length)return draft?sect('Personal goals','<p class="soft">Goals you set on a game\'s page show up here.</p>','','',1):'';
    return sect(`Personal goals <span class="soft num">${d.length} of ${all.length} completed</span>`,(o.length?AIMS.list(o.slice(0,s.n),1):'<p class="soft">No active goals right now.</p>')+(d.length?`<h3>Completed lately</h3>${AIMS.list(d.slice(0,3),1)}`:''),'#/goals','See them all',1)},
  favs:(l,s)=>shelf('Favorite games',l.filter(g=>g.fav).sort((a,b)=>b.rating-a.rating||b.seconds-a.seconds||T(a,b)),s,g=>g.rating?g.rating+' out of 10':''),
  best:(l,s)=>shelf('Highest rated',AUTO.best[1](l),s,g=>g.rating+' out of 10'+(g.reviewTitle&&styleOf(s)!='list'?'<br>'+esc(g.reviewTitle):''),'#/collection/best','See more'),
  recent:(l,s)=>shelf('Recently played',recent(l),s,lastly,'#/history','Full history'),
  finished:(l,s)=>shelf('Recently completed',finished(),s,g=>g.when?ago(g.when):'','#/collection/done','See them all'),
  stats:(l,s)=>{const total=sum(l,g=>g.seconds),ses=hist().sessions,rated=l.filter(g=>g.rating),gen=group(l,g=>g.genre,g=>g.seconds).filter(x=>x[1]>=30),days=new Set(ses.map(x=>dayKey(new Date(x.start)))).size;
    const nums=`<div class="facts">${fact(n1(ses.length,'session'),'played')}${fact(ses.length?hours(sum(ses,x=>x.seconds)/ses.length):'0 min','in a usual session')}${fact(days,days==1?'day with a game':'days with a game')}${fact(rated.length?(sum(rated,g=>g.rating)/rated.length).toFixed(1):'None','average rating')}${gen[0]?fact(esc(gen[0][0]),'most played genre','',1):''}</div>`;
    return sect('Gaming statistics',styleOf(s)=='numbers'?nums:`<div class="half"><div class="panel stack"><h3>Play time by genre</h3>${gen.length?bars(gen.slice(0,6).map(([t,v])=>({t,v,n:hours(v),tip:`${t}\n${hours(v)}, ${pct(v,total)}% of your time`}))):'<p class="soft">Play something and it shows up here.</p>'}</div><div class="panel stack"><h3>Your ratings</h3>${rated.length?cols(Array.from({length:10},(_,i)=>({t:String(i+1),long:i+1+' out of 10',v:rated.filter(g=>g.rating==i+1).length})),v=>String(v),'Games'):'<p class="soft">Rate a few games and the spread shows up here.</p>'}</div></div>`,'#/stats','All statistics')},
  won:(l,s)=>sample?'':PEOPLE.parts.won(s.n,styleOf(s)=='list'),
  milestones:(l,s)=>{const m=milestones(l).slice(0,s.n);return m.length?sect('Milestones',`<ol class="path">${m.map(x=>`<li><time class="soft" datetime="${esc(x.at)}">${AIMS.date(x.at)}</time><div><b>${esc(x.t)}</b>${x.g?.title?`<span class="soft">${byId(x.g.game)?`<a href="#/game/${x.g.game}">${esc(x.g.title)}</a>`:esc(x.g.title)}</span>`:''}</div></li>`).join('')}</ol>`,'','',1):''},
  activity:(l,s)=>sample?'':PEOPLE.parts.activity(s.n),
  reviews:(l,s)=>sample?'':PEOPLE.parts.reviews(s.n,styleOf(s)=='list'),
  cast:(l,s)=>sample?'':CAST.shelf(s.n,styleOf(s)=='list'),
  days:()=>sect('Days played',heat(hist().sessions),'#/history','Full history',1),
};
function wall(){
  const l=visible(),on=list().filter(s=>s.on),out=on.map(s=>[s,MAKE[s.id](l,s)]).filter(x=>x[1]);
  // Two halves share a line. One without a partner takes the whole line, so there is no hole beside it.
  for(let i=0;i<out.length;i++){const a=out[i],b=out[i+1];if(a[0].half&&b?.[0].half){a.half=b.half=1;i++}}
  return out.length?`<div class="show">${out.map(x=>`<div class="${x.half?'':'wide'}" data-part="${x[0].id}">${x[1]}</div>`).join('')}</div>`:'<p class="soft">Every section of this profile is switched off. Customize brings them back.</p>';
}

// ---------- choosing, inside the Customize panel ----------
let open='';
const real=()=>draft.shows=list(),at=id=>real().find(s=>s.id==id);
const again=()=>{tune();if(route().page=='profile')draw(true)};
function editor(){
  const l=list();
  return`<section id="parts"><h2>Showcase</h2><p>Choose what your profile shows and in which order. Drag a section, or use the arrows. ${route().page=='profile'?'The page behind this shows it straight away.':'It is on your profile page.'}</p>
  <ol class="parts">${l.map((s,i)=>{const d=DEF[s.id],o=open==s.id;return`<li draggable="true" data-part="${s.id}" class="${s.on?'':'off'}"><div class="part"><label class="check"><input type="checkbox" data-sc="on" data-id="${s.id}" data-k="sc${s.id}" ${s.on?'checked':''}> ${d.t}</label><button class="arrow" data-do="scmove" data-id="${s.id}" data-by="-1" data-k="su${s.id}" aria-label="Move ${d.t} up" ${i?'':'disabled'}><svg viewBox="0 0 14 14" aria-hidden="true"><path d="M2 9l5-5 5 5"/></svg></button><button class="arrow" data-do="scmove" data-id="${s.id}" data-by="1" data-k="sd${s.id}" aria-label="Move ${d.t} down" ${i<l.length-1?'':'disabled'}><svg viewBox="0 0 14 14" aria-hidden="true"><path d="M2 5l5 5 5-5"/></svg></button><button class="link" data-do="scopen" data-id="${s.id}" data-k="so${s.id}" aria-expanded="${o}" aria-label="Options for ${d.t}">Options</button></div>
  ${o?`<div class="opts">${d.picks?`<button class="btn" data-do="scpick" data-id="${s.id}" data-k="sp${s.id}">Choose games${s.picks.length?` (${s.picks.length})`:''}</button>`:''}${d.looks?`<label>Look<select data-sc="style" data-id="${s.id}" data-k="sl${s.id}">${d.looks.map(k=>opt(k,LOOKS[k],styleOf(s))).join('')}</select></label>`:''}${d.n&&!(s.id=='time'&&styleOf(s)=='numbers'||s.id=='consoles'&&styleOf(s)=='numbers')?`<label class="slide">How many<input type="range" data-sc="n" data-id="${s.id}" data-k="sn${s.id}" min="1" max="${d.max}" value="${Math.min(s.n,d.max)}"><span class="num">${Math.min(s.n,d.max)}</span></label>`:''}<label class="check"><input type="checkbox" data-sc="half" data-id="${s.id}" data-k="sh${s.id}" ${s.half?'checked':''}> Half width, beside another</label></div>`:''}</li>`}).join('')}</ol>
  <button class="btn" data-do="screset" data-k="screset">Reset the showcase</button></section>`;
}
function move(id,to){const l=real(),i=l.findIndex(s=>s.id==id),[s]=l.splice(i,1);l.splice(Math.max(0,Math.min(l.length,to)),0,s);again()}
document.addEventListener('change',e=>{const d=e.target.dataset;if(!d.sc||!draft||d.sc=='n')return;const s=at(d.id);if(d.sc=='style')s.style=e.target.value;else s[d.sc]=e.target.checked;again()});
document.addEventListener('input',e=>{const d=e.target.dataset;if(d.sc!='n'||!draft)return;at(d.id).n=+e.target.value;e.target.nextElementSibling.textContent=e.target.value;if(route().page=='profile')draw(true)});
let held='';
const row_=e=>e.target.closest?.('.parts>li');
document.addEventListener('dragstart',e=>{const li=row_(e);if(!li)return;held=li.dataset.part;e.dataTransfer.effectAllowed='move';e.dataTransfer.setData('text/plain',held);li.classList.add('held')});
document.addEventListener('dragover',e=>{const li=row_(e);if(!held||!li)return;e.preventDefault();$$('.parts>li').forEach(x=>x.classList.toggle('over',x==li))});
document.addEventListener('drop',e=>{const li=row_(e);if(!held||!li)return;e.preventDefault();const l=list(),to=l.findIndex(s=>s.id==li.dataset.part);if(li.dataset.part!=held)move(held,to)});
document.addEventListener('dragend',()=>{held='';$$('.parts>li').forEach(x=>x.classList.remove('held','over'))});

return{wall,editor,copy:()=>(S.shows||[]).map(s=>({...s,picks:[...s.picks]})),
  acts:{
    scmove:b=>{const l=list();move(b.dataset.id,l.findIndex(s=>s.id==b.dataset.id)+ +b.dataset.by)},
    scopen:b=>{open=open==b.dataset.id?'':b.dataset.id;tune()},
    screset:()=>{draft.shows=[];open='';again();say('Back to the original sections. Press Save to keep it.')},
    scpick:b=>{const s=at(b.dataset.id);pop('Featured games',`<p class="soft">Up to 30 games, shown in the order you add them.</p><input id="pickq" type="search" placeholder="Find a game" aria-label="Find a game" autocomplete="off"><div class="pickgames">${visible().sort((a,b)=>s.picks.includes(b.id)-s.picks.includes(a.id)||T(a,b)).map(g=>`<label class="check" data-t="${esc(plain(g.title))}"><input type="checkbox" name="${g.id}" ${s.picks.includes(g.id)?'checked':''}> <span>${esc(g.title)} <span class="soft">${esc(sysOf(g)[0])}</span></span></label>`).join('')}</div>`,'Use these',async f=>{const ids=Object.keys(f),l=[...s.picks.filter(i=>f[i]),...ids.filter(i=>!s.picks.includes(i))];if(l.length>30){say('That is more than 30. Untick a few.');return}s.picks=l;if(l.length)s.on=true;setTimeout(again,30);return true})},
  }};
})();
