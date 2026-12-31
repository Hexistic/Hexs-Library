'use strict';
// Handheld Mode: the same library, laid out for a small screen and a controller. It is a page like the others ("#/hand/..."), so it always shows
// what the library holds at that moment, and everything outside it stays as it was. This file also reads the controller, for both modes.
const HAND=(()=>{
const here_=()=>route(),on=()=>route().page=='hand',set=()=>S.look.hand;
const part=()=>{const r=here_();return{at:r.id||'home',id:r.id2}},to=(a,b)=>'#/hand'+(a&&a!='home'?'/'+a:'')+(b?'/'+encodeURIComponent(b):'');
const TABS=[['home','Home','home'],['library','Library','library'],['collections','Collections','collections'],['secrets','Secrets','secrets'],['search','Search','search'],['menu','Menu','settings']];
const tabOf=p=>({collection:'collections',game:from,controls:'menu',profiles:'menu',secretsof:'secrets'})[p]||p;
let from='home',query='',sort='title',spot={},last_='',trail=[],battery=null,listen=null;

// ---------- the controller ----------
const DOES={select:['Select',0],back:['Back',1],play:['Play the game in focus',2],fav:['Favorite',3],prev:['Section before',4],next:['Section after',5],less:['Console or game before',6],more:['Console or game after',7],menu:['Menu',9],search:['Search',8],up:['Up',12],down:['Down',13],left:['Left',14],right:['Right',15]};
const NAMES={xbox:['A','B','X','Y','LB','RB','LT','RT','View','Menu','Left stick','Right stick','Up','Down','Left','Right','Guide'],ps:['Cross','Circle','Square','Triangle','L1','R1','L2','R2','Create','Options','L3','R3','Up','Down','Left','Right','PS'],nin:['B','A','Y','X','L','R','ZL','ZR','\u2212','+','Left stick','Right stick','Up','Down','Left','Right','Home']};
let padKind='xbox',seenPad=false;
const kindOf=id=>/054c|playstation|dualsense|dualshock|wireless controller/i.test(id)&&!/045e|xbox/i.test(id)?'ps':/057e|nintendo|joy-con|pro controller/i.test(id)?'nin':'xbox';
const btn=does=>S?.look.hand.map[does]??DOES[does][1],nameOf=n=>(NAMES[S.look.hand.pad||padKind][n])||'Button '+(n+1);
const down=(p,n)=>{const b=p.buttons[n];return!!b&&(b.pressed||b.value>.5)};
/// What is being held now, on any controller that is connected.
function read(pads){
  const now={};let used=null;
  for(const p of pads){for(const k in DOES)if(down(p,btn(k))){now[k]=true;used=p}const[x=0,y=0,,v=0]=p.axes;if(x<-.6){now.left=true;used=p}if(x>.6){now.right=true;used=p}if(y<-.6){now.up=true;used=p}if(y>.6){now.down=true;used=p}if(on()&&p.mapping=='standard'&&Math.abs(v)>.25&&!$('dialog[open]'))scrollBy(0,v*46)}
  const p=used||pads[0],k=kindOf(p.id);if(!seenPad||used&&k!=padKind){seenPad=true;padKind=k;if(S&&on())hints()}
  return now;
}
/// While a button is being chosen, the next one pressed is the answer. True as long as that lasts.
function hears(pads){
  if(!listen)return false;const any=pads.flatMap(p=>p.buttons.map((b,i)=>down(p,i)?i:-1)).filter(i=>i>=0);
  if(!listen.ready){if(!any.length)listen.ready=true;return true}
  if(Date.now()>listen.until){listen=null;draw(true);return true}
  if(!any.length)return true;
  const k=listen.k,n=any[0],map={},was=btn(k);for(const d in DOES)map[d]=btn(d);const other=Object.keys(map).find(d=>d!=k&&map[d]==n);map[k]=n;if(other)map[other]=was;for(const d in map)if(map[d]==DOES[d][1])delete map[d];
  listen={drain:true,until:0,ready:false};waitUp();ask('handsave',{map}).then(r=>{if(r){S=r;draw(true);say(other?`${nameOf(n)}: ${DOES[k][0].toLowerCase()}. ${DOES[other][0]} is on ${nameOf(was)} now.`:`${nameOf(n)}: ${DOES[k][0].toLowerCase()}.`)}});
  return true;
}
/// The press that chose a button shouldn't do anything else.
function waitUp(){const t=setInterval(()=>{const l=[...navigator.getGamepads()].filter(Boolean);if(!l.some(p=>p.buttons.some((b,i)=>down(p,i)))){listen=null;clearInterval(t);if(S)draw(true)}},50)}
/// Buttons that only mean something here. True when it was one of them.
function press(k){
  if(!on())return false;note();
  if($('dialog[open]'))return!(k in DIR||['select','back'].includes(k)); // only moving, choosing and leaving
  const p=part();
  if(k=='prev'||k=='next')tab(k=='next'?1:-1);
  else if(k=='menu')location.hash=p.at=='menu'?to('home'):to('menu');
  else if(k=='search')location.hash=to('search');
  else if(k=='less'||k=='more')step(k=='more'?1:-1);
  else if(k=='play'||k=='fav'){const g=byId(document.activeElement?.closest('[data-g]')?.dataset.g||(p.at=='game'?p.id:''));if(p.at=='search'&&!g){if(k=='play')key(' ');else key('<');return true}if(!g)return true;if(k=='fav')fav(g);else if(g.need)say(g.need[1]);else if(on_(g))say(g.title+' is running.');else acts.launch({dataset:{id:g.id}})}
  else return false;
  return true;
}
const on_=g=>!sample&&S.playing.includes(g.id);
async function fav(g){const r=await api('game',{id:g.id,fav:!g.fav});if(r)say(byId(g.id).fav?'Added to your favorites.':'No longer a favorite.')}
const tabs=()=>TABS.filter(t=>t[0]!='secrets'||SECRETS.ready());
function tab(d){const l=tabs().map(t=>t[0]),i=l.indexOf(tabOf(part().at));location.hash=to(l[(i+d+l.length)%l.length])}
/// The triggers: from console to console in the library, from game to game on a game's page, and a screen at a time elsewhere.
function step(d){
  const p=part();
  if(p.at=='library'){const l=['',...countBy(visible()).map(c=>c[0])],i=Math.max(0,l.indexOf(p.id));limit=60;location.replace(to('library',l[(i+d+l.length)%l.length]))}
  else if(p.at=='game'&&ring.length>1){const i=ring.indexOf(p.id);if(i>=0)location.replace(to('game',ring[(i+d+ring.length)%ring.length]))}
  else scrollBy({top:d*innerHeight*.7,behavior:'auto'});
}
let ring=[]; // the games of the shelf a game was opened from
function back(){
  const p=part();if(p.at=='home')return say(`${seenPad?nameOf(btn('menu')):'Menu'} has the way back to the full library.`);
  trail.pop();const was=trail.pop();location.hash=p.at!='game'&&!['collection','secretsof','controls','profiles'].includes(p.at)?to('home'):was||to('home');
}
function enter(){if(on())return;spot={};trail=[];if(set().full&&!document.fullscreenElement)document.documentElement.requestFullscreen?.().catch(()=>{});location.hash=to('home')}
function leave(go){if(document.fullscreenElement&&set().full)document.exitFullscreen?.().catch(()=>{});location.hash=go||'#/'}
/// Asked once, when the window has just opened.
function first(){if(set().start&&!location.hash.replace(/^#\/?/,''))location.replace(to('home'))}

// ---------- pieces ----------
const pic=g=>`<span class="h-pic">${cover(g)}${FILES.mark(g)}${g.fav?HEART:''}</span>`;
const card_=(g,note)=>`<a class="h-card${g.need?' off':''}${g.lost?' lost':''}" href="${to('game',g.id)}" data-g="${g.id}" data-k="h${g.id}">${pic(g)}<b>${esc(g.title)}</b><span>${esc(note||(g.need?g.need[0]:sysOf(g)[0]))}</span></a>`;
const row_=(t,l,f,more)=>l.length?`<section class="h-row"><h2>${t}</h2><div class="h-line">${l.map(g=>card_(g,f&&f(g))).join('')}${more?`<a class="h-card h-all" href="${more}" data-k="all${esc(t)}"><span class="h-pic">${ic('right')}</span><b>See all</b></a>`:''}</div></section>`:'';
const grid=l=>`<div class="h-grid">${l.slice(0,limit).map(g=>card_(g,sort=='time'&&g.seconds>=30?hours(g.seconds):sort=='last'&&g.last?ago(g.last):'')).join('')}</div>${l.length>limit?'<div class="more"></div>':''}`;
const big=(go,icon,t,note,x='')=>`<${go[0]=='#'?`a href="${go}"`:`button data-do="${go}"`} class="h-item" ${x} data-k="i${esc(t)}">${icon?ic(icon):''}<span><b>${esc(t)}</b>${note?`<small>${esc(note)}</small>`:''}</span></${go[0]=='#'?'a':'button'}>`;
const flip_=(k,t,note,v)=>`<button class="h-item" data-do="handflip" data-id="${k}" data-k="f${k}" role="switch" aria-checked="${!!v}"><span><b>${t}</b><small>${note}</small></span><i class="h-switch"></i></button>`;
const pick_=(k,t,note,v,list)=>{const i=Math.max(0,list.findIndex(x=>x[0]==v));return `<button class="h-item" data-do="handnext" data-id="${k}" data-v="${list[(i+1)%list.length][0]}" data-k="n${k}"><span><b>${t}</b><small>${note}</small></span><em>${list[i][1]}</em></button>`};
const none=(t,p,x='')=>`<section class="h-none"><h1>${t}</h1><p>${p}</p>${x}</section>`;
const start=g=>on_(g)?'<button class="h-go" disabled>Running now</button>':g.lost=='gone'?`<button class="h-go" data-do="lostlook" data-id="${g.id}" data-k="hplay" data-first>Look for the file</button>`:g.lost&&g.lost!='damaged'?'<button class="h-go" data-do="rescan" data-k="hplay" data-first>Look again</button>':g.need?`<button class="h-go" data-do="handfull" data-id="#/${g.need[2]||'emulators'}" data-k="hplay" data-first>Get an emulator</button>`:`<button class="h-go" data-do="launch" data-id="${g.id}" data-k="hplay" data-first>${PLAY}${g.last?'Continue':'Play'}</button>`;

// ---------- screens ----------
const SCREENS={
home(){
  const l=visible();if(!l.length)return none(S.busy?'Putting your games out':'No games yet',S.busy?'Give it a moment.':'Connect an emulator or add a game folder in the full library, and your games show up here as well.',S.busy?'':`<div class="h-set"><button class="h-go" data-do="handfull" data-id="#/" data-k="hfull" data-first>Open the full library</button></div>`);
  const played=recent(l),cont=played.filter(g=>!isDone(g)),g=cont[0]||played[0]||AUTO.added[1](l)[0],cons=countBy(l),cols=collections().map(c=>collected(c.id)).filter(c=>c.list.length),shot=shotOf(g);
  return `<section class="h-lead" style="--c:${sysOf(g)[1]}">${shot?`<img class="h-back" src="${shot}" alt="">`:''}<a class="h-pic" href="${to('game',g.id)}" tabindex="-1" aria-hidden="true">${cover(g)}</a><div data-g="${g.id}"><p>${cont.length?'Continue playing':played.length?'Played last':'New on your shelf'}</p><h1>${esc(g.title)}</h1><p>${esc([sysOf(g)[0],g.last?ago(g.last):'',g.seconds>=30?hours(g.seconds)+' played':''].filter(Boolean).join(', '))}</p><div class="h-set">${start(g)}<a class="h-btn" href="${to('game',g.id)}" data-k="hsee">Details</a></div></div></section>
  ${row_('Continue playing',cont.slice(1,11),lastly)}
  ${row_('Recently played',played.slice(0,12),lastly,played.length>12&&to('collection','played'))}
  ${row_('Recently added',AUTO.added[1](l).slice(0,12),null,to('collection','added'))}
  ${row_('Favorites',l.filter(g=>g.fav).sort((a,b)=>b.last.localeCompare(a.last)||T(a,b)).slice(0,20))}
  <section class="h-row"><h2>Consoles</h2><div class="h-line">${cons.map(([k,n])=>`<a class="h-con" href="${to('library',k)}" data-k="hc${k}" style="--c:${SYS[k][1]}"><svg class="kit" viewBox="0 0 48 48" aria-hidden="true">${DRAWN[MACHINE[k]||'pad']}</svg><b>${esc(SYS[k][0])}</b><span>${n1(n,'game')}</span></a>`).join('')}</div></section>
  <section class="h-row"><h2>Collections</h2><div class="h-line">${cols.slice(0,12).map(tile_).join('')}<a class="h-con" href="${to('collections')}" data-k="hcols">${ic('collections')}<b>All collections</b><span>${cols.length?n1(cols.length,'of your own','of your own'):'And ready-made ones'}</span></a><a class="h-con" href="${to('search')}" data-k="hsearch">${ic('search')}<b>Search</b><span>Every game you have</span></a></div></section>`;
},
library(){
  const p=part(),all=visible(),cons=countBy(all),sys=cons.some(c=>c[0]==p.id)?p.id:'',l=all.filter(g=>!sys||(SYS[g.sys]?g.sys:'other')==sys).sort({title:T,last:(a,b)=>b.last.localeCompare(a.last)||T(a,b),added:(a,b)=>b.added.localeCompare(a.added)||T(a,b),time:(a,b)=>b.seconds-a.seconds||T(a,b)}[sort]||T);
  if(!all.length)return SCREENS.home();ring=l.map(g=>g.id);
  return `<div class="h-head"><h1>${sys?esc(sysLong(sys)):'All games'} <span class="num">${l.length.toLocaleString()}</span></h1><button class="h-btn" data-do="handsort" data-k="hsort">Sorted by ${{title:'title',last:'last played',added:'newest',time:'play time'}[sort]}</button></div>
  <div class="h-chips" role="group" aria-label="Console"><a class="h-chip" href="${to('library')}" data-k="hc" ${sys?'':'aria-current="true"'}>All</a>${cons.map(([k,n])=>`<a class="h-chip" href="${to('library',k)}" data-k="hc${k}" ${sys==k?'aria-current="true"':''}><i style="--c:${SYS[k][1]}"></i>${esc(SYS[k][0])} <span class="num">${n}</span></a>`).join('')}</div>${grid(l)}`;
},
collections(){
  const own=collections().map(c=>collected(c.id));
  return `<div class="h-head"><h1>Collections</h1></div>${own.length?`<div class="h-tiles">${own.map(tile_).join('')}</div>`:'<p class="soft">You have none of your own yet. On a game\'s page you can start one.</p>'}<h2>Kept up to date for you</h2><div class="h-tiles">${Object.keys(AUTO).map(k=>tile_(collected(k))).join('')}</div>`;
},
collection(){const c=collected(part().id);if(!c)return none('That collection is gone','It was deleted.',`<a class="h-go" href="${to('collections')}" data-first>All collections</a>`);ring=c.list.map(g=>g.id);return `<div class="h-head"><h1>${esc(c.name)} <span class="num">${c.list.length}</span></h1></div>${c.list.length?grid(c.list):'<p class="soft">Nothing in here yet.</p>'}`},
search(){
  const q=plain(query.trim()),l=q?visible().filter(g=>plain(g.title+' '+g.official+' '+g.sysName).includes(q)).sort((a,b)=>plain(b.title).startsWith(q)-plain(a.title).startsWith(q)||T(a,b)):recent(visible()).slice(0,12);ring=l.map(g=>g.id);
  const k=c=>`<button data-do="handkey" data-id="${c}" data-k="hk${c}"${c=='a'?' data-first':''}>${c.toUpperCase()}</button>`;
  return `<div class="h-search"><div class="h-keys"><output class="h-query" aria-live="polite">${query?esc(query):'<span class="soft">What are you looking for?</span>'}<i></i></output><div>${[...'abcdefghijklmnopqrstuvwxyz0123456789'].map(k).join('')}<button class="wide" data-do="handkey" data-id=" " data-k="hkspace">Space</button><button class="wide" data-do="handkey" data-id="<" data-k="hkback">Delete</button><button class="wide" data-do="handkey" data-id="" data-k="hkclear">Clear</button></div></div>
  <section><h2>${q?l.length?n1(l.length,'game'):'No game here is called that':'Played lately'}</h2><div class="h-grid small">${l.slice(0,24).map(g=>card_(g)).join('')}</div></section></div>`;
},
game(){
  const g=byId(part().id);if(!g)return none('That game isn\'t in the library any more','It may have been taken off the shelf.',`<a class="h-go" href="${to('library')}" data-first>All games</a>`);
  const shot=shotOf(g),cols=collections().filter(c=>c.games.includes(g.id)),s=SECRETS.count(g),fact_=(t,v)=>v?`<div><dt>${t}</dt><dd>${v}</dd></div>`:'';
  return `<section class="h-lead h-game" style="--c:${sysOf(g)[1]}" data-g="${g.id}">${shot?`<img class="h-back" src="${shot}" alt="">`:''}<span class="h-pic">${cover(g)}</span><div><p>${esc(g.sysName)}</p><h1>${esc(g.title)}</h1><p>${esc([g.genre,g.date.slice(0,4),g.dev].filter(Boolean).join(', '))}</p>${g.lost?FILES.tell(g):g.need?`<p class="hint">${esc(g.need[1])}</p>`:''}<div class="h-set">${start(g)}<button class="h-btn" data-do="handfav" data-id="${g.id}" data-k="hfav" aria-pressed="${g.fav}">${g.fav?'Favorite':'Add to favorites'}</button><button class="h-btn" data-do="handcols" data-id="${g.id}" data-k="hcoll">Collections${cols.length?' <span class="num">'+cols.length+'</span>':''}</button></div></div></section>
  <div class="h-duo"><section class="h-panel"><h2>Your progress</h2><div class="h-seg" role="group" aria-label="Status">${Object.entries(STATUS).map(([k,t])=>`<button data-do="handstatus" data-id="${g.id}" data-v="${k}" data-k="hs${k}" aria-pressed="${g.status==k}">${k=='full'?'100%':t}</button>`).join('')}</div>
  <div class="h-rate"><span>Your rating</span><button data-do="handrate" data-id="${g.id}" data-v="${Math.max(0,g.rating-1)}" data-k="hr-" aria-label="Lower" ${g.rating?'':'disabled'}>${ic('minus')}</button><b class="num">${g.rating||'None'}</b><button data-do="handrate" data-id="${g.id}" data-v="${Math.min(10,g.rating+1)}" data-k="hr+" aria-label="Higher" ${g.rating<10?'':'disabled'}>${ic('plus')}</button></div>
  <dl>${fact_('Played',g.seconds>=30?hours(g.seconds):'Not yet')}${fact_('Last played',ago(g.last))}${fact_('Publisher',esc(g.pub))}${fact_('Released',g.date&&esc(when(g.date)))}</dl></section>
  <section class="h-panel h-about"${g.note?'':' hidden'}><h2>About</h2><p data-about="${g.id}" data-short="1"></p>${g.note?`<h3>Your note</h3><p class="h-note">${esc(g.note.length>400?g.note.slice(0,398)+'...':g.note)}</p>`:''}</section></div>
  <div class="h-list">${s?big(to('secretsof',g.id),'secrets',`${n1(s.all,'documented secret')} and discoveries`.replace('secret and discoveries','secret or discovery'),s.found?`You found ${s.found} of them`:'Spoilers stay hidden until you ask'):''}<button class="h-item" data-do="handfull" data-id="#/game/${g.id}" data-k="hall">${ic('out')}<span><b>Everything about this game</b><small>Opens its page in the full library</small></span></button></div>`;
},
secrets:()=>SECRETS.handHome(),secretsof:()=>SECRETS.hand(part().id),
menu(){
  const h=set(),n=S.up?.latest,m=MUSIC.playing();
  return `<div class="h-head"><h1>Menu</h1></div><div class="h-list two">
  ${big('handleave','out','Leave Handheld Mode','Back to the full library',' data-first')}${big('handscreen','full',document.fullscreenElement?'Leave full screen':'Full screen','The F11 key does the same')}
  ${flip_('start','Open in Handheld Mode',"When Hex's Library starts, for this profile",h.start)}${flip_('full','Go full screen with it','When Handheld Mode is opened',h.full)}
  ${pick_('look','Performance',{light:'Nothing moves and no background is drawn. Easiest on the battery',still:'Your background is shown, but holds still',full:'Your background moves, in a lighter version'}[h.look],h.look,[['light','Light'],['still','Balanced'],['full','Full']])}
  ${pick_('size','Text and covers','How large everything is',h.size,[['normal','Normal'],['large','Large']])}
  ${big(to('controls'),'emulators','Controller buttons','See and change what each one does')}${S.people.length>1?big(to('profiles'),'characters','Switch profile',S.look.name||'You'):''}
  ${big('rescan','refresh',S.busy||'Look for new games','Checks your game folders')}${m?big('handquiet','soundtracks','Stop the music','A soundtrack is playing'):''}${FILES.count()?big('handfull','files',`${n1(FILES.count(),'game')} with a file problem`,'Opens Game Files in the full library','data-id="#/files"'):''}${n?big('handfull','update',`Version ${n.version} is available`,'Opens the updates in the full library','data-id="#/settings"'):''}</div>`;
},
controls(){
  const h=set();return `<div class="h-head"><h1>Controller buttons</h1><p class="soft">${seenPad?'Choose one, then press the button you want for it.':'Connect a controller and press any button on it. Then choose one of these.'}</p></div><div class="h-list two">${Object.entries(DOES).map(([k,d])=>`<button class="h-item" data-do="handmap" data-id="${k}" data-k="m${k}"${k=='select'?' data-first':''}><span><b>${d[0]}</b></span>${listen?.k==k?'<em class="hot">Press a button...</em>':`<kbd>${esc(nameOf(btn(k)))}</kbd>`}</button>`).join('')}
  ${pick_('pad','Button names','What the hints on screen call them',h.pad,[['','Go by the controller'],['xbox','Xbox'],['ps','PlayStation'],['nin','Nintendo']])}${big('handswap','','Swap select and back','For controllers with A on the right')}${big('handunmap','','Back to the usual buttons',Object.keys(h.map).length?n1(Object.keys(h.map).length,'button')+' changed':'Nothing is changed')}</div><p class="soft">The left stick always moves around, and the right one scrolls. These buttons count in the full library as well.</p>`;
},
profiles:()=>`<div class="h-head"><h1>Who is playing?</h1></div><div class="h-list two">${S.people.map((p,i)=>big('handprofile','characters',p.name||'You',p.id==S.me?'In use':'',`data-id="${p.id}"${p.id==S.me?' data-first':''}`)).join('')}</div>`};
const tile_=c=>`<a class="h-tile" href="${to('collection',c.id)}" data-k="ht${c.id}"><span class="h-fan">${c.list.slice(0,3).map(cover).join('')||ic('collections')}</span><b>${esc(c.name)}</b><span>${n1(c.list.length,'game')}</span></a>`;

const HINTS=()=>{const p=part().at,l=[['select','Select'],['back',p=='home'?'':'Back']];if(['home','library','collection','game'].includes(p))l.push(['play','Play'],['fav','Favorite']);if(p=='search')l.push(['play','Space'],['fav','Delete']);if(p=='library')l.push(['more','Next console']);if(p=='game'&&ring.length>1)l.push(['more','Next game']);l.push(['menu','Menu']);return l.filter(x=>x[1])};
const KEYS={select:'Enter',back:'Esc',play:'P',fav:'F',menu:'M',more:'Page Down',prev:'Q',next:'E',less:'Page Up',search:'/'};
const label=k=>seenPad?nameOf(btn(k)):KEYS[k];
function hints(){const e=$('.h-foot');if(e)e.innerHTML=HINTS().map(([k,t])=>`<span><kbd>${esc(label(k))}</kbd>${t}</span>`).join('');$$('.h-sh').forEach(e=>e.textContent=label(e.dataset.k_))}
const clock=()=>new Date().toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'})+(battery&&(!battery.charging||battery.level<1)?`, ${Math.round(battery.level*100)}%${battery.charging?' charging':''}`:'');
setInterval(()=>{const e=$('.h-clock');if(e)e.textContent=clock()},15000);navigator.getBattery?.().then(b=>battery=b,()=>{});
function page(){
  sort=store('handsort')||sort;const p=part(),h=set(),r=document.documentElement;if(!['game','secretsof'].includes(p.at))from=tabOf(p.at);
  return `<header class="h-top"><kbd class="h-sh" data-k_="prev">${esc(label('prev'))}</kbd><nav aria-label="Sections">${tabs().map(([k,t,i])=>`<a href="${to(k)}" tabindex="-1" ${tabOf(p.at)==k?'aria-current="page"':''}>${ic(i)}<span>${t}</span></a>`).join('')}</nav><kbd class="h-sh" data-k_="next">${esc(label('next'))}</kbd><span class="h-clock">${clock()}</span></header><div class="h-body">${(SCREENS[p.at]||SCREENS.home)()}</div><footer class="h-foot">${HINTS().map(([k,t])=>`<span><kbd>${esc(label(k))}</kbd>${t}</span>`).join('')}</footer>`;
}
/// After every drawing: the frame of the window, and something in focus to start from.
function after(){
  const r=document.documentElement,o=on();if(!o){if(r.dataset.hand){delete r.dataset.hand;delete r.dataset.handsize}return}
  r.dataset.hand=set().look;r.dataset.handsize=set().size;
  if(trail.at(-1)!=location.hash){if(trail.at(-2)==location.hash)trail.pop();else trail.push(location.hash);if(trail.length>40)trail.shift()}
  const cur=$('.h-chips [aria-current]');if(cur&&last_!=location.hash)cur.scrollIntoView({block:'nearest',inline:'center'});
  if(!$('dialog[open]')&&(last_!=location.hash||!$('#main').contains(document.activeElement))){const k=spot[location.hash],e=k&&$(`#main [data-k="${CSS.escape(k)}"]`)||$('#main [data-first]:not(:disabled)')||$('.h-grid a,.h-tiles a,.h-body a,.h-body button');if(e){e.focus({preventScroll:true});if(k)e.scrollIntoView({block:'center',inline:'nearest'});else if(last_!=location.hash)scrollTo(0,0)}}
  last_=location.hash;
}
/// Remembers what was in focus on a screen, for when it is opened again.
function note(){const e=document.activeElement,k=e?.dataset?.k;if(k&&S&&on()&&last_==location.hash&&$('#main').contains(e))spot[last_]=k}
document.addEventListener('click',note,true);
function key(c){query=c==''?'':c=='<'?query.slice(0,-1):query.length<40?query+c:query;draw(true)}
document.addEventListener('keydown',e=>{
  if(!S)return;
  if(e.ctrlKey&&e.shiftKey&&!e.altKey&&e.key.toLowerCase()=='h'){e.preventDefault();e.stopImmediatePropagation();if($('dialog[open]'))$('dialog[open]').close();on()?leave():enter();return}
  if(!on()||e.ctrlKey||e.altKey||e.metaKey||$('dialog[open]')||/INPUT|SELECT|TEXTAREA/.test(e.target.tagName))return;
  const stop=()=>{e.preventDefault();e.stopImmediatePropagation()};
  if(part().at=='search'){if(e.key=='Backspace'){stop();key('<');return}if(e.key.length==1&&e.key!=' '&&e.key!='<'){stop();key(e.key);return}if(e.key==' '&&query){stop();key(' ');return}}
  const k={q:'prev',e:'next',m:'menu','/':'search',PageUp:'less',PageDown:'more',p:'play',f:'fav',Backspace:'back'}[e.key.length==1?e.key.toLowerCase():e.key];
  if(k=='back'){stop();back()}else if(k){stop();press(k)}
},true);
document.addEventListener('change',e=>{if(e.target.id=='handstart')save({start:e.target.checked})});
document.addEventListener('fullscreenchange',()=>{if(S&&on()&&part().at=='menu')draw(true)});
const save=async b=>{const r=await ask('handsave',b);if(r){S=r;draw(true)}return r};

return{on,read,hears,press,back,enter,first,after,page,to,plain:()=>set().look!='full',bare:()=>on()&&set().look=='light',sys:()=>{const p=part();return p.at=='library'?p.id:p.at=='game'?byId(p.id)?.sys:''},
  moved:id=>{if(part().at=='game'&&part().id!=id)location.replace(to('game',id));else draw(true)},title:()=>'Handheld Mode',btn:k=>DOES[k][1],names:()=>nameOf,acts:{
  handon:()=>enter(),handleave:()=>leave(),handfull:b=>leave(b.dataset.id),
  handscreen:()=>{(document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen()).catch(()=>say('Press F11 on a keyboard for full screen.'))},
  handflip:b=>save({[b.dataset.id]:!set()[b.dataset.id]}),handnext:b=>save({[b.dataset.id]:b.dataset.v}),
  handsort:()=>{const l=['title','last','added','time'];sort=l[(l.indexOf(sort)+1)%4];store('handsort',sort);draw(true)},
  handkey:b=>key(b.dataset.id),handfav:b=>fav(byId(b.dataset.id)),
  handstatus:b=>api('game',{id:b.dataset.id,status:b.dataset.v}),handrate:async b=>{await api('game',{id:b.dataset.id,rating:+b.dataset.v});const e=document.activeElement;if(!e||e==document.body)$('.h-rate button:not(:disabled)')?.focus()},
  handcols:b=>{const id=b.dataset.id,cs=collections();if(sample)return say('These are sample games. Connect an emulator to use your own.');pop('Collections',cs.length?cs.map(c=>`<label class="check"><input type="checkbox" name="${c.id}" ${c.games.includes(id)?'checked':''}> ${esc(c.name)}</label>`).join(''):'<p>You have none yet. This starts one called “Games to Finish” with this game in it.</p>','Save',async f=>{if(!cs.length)return api('newcollection',{name:'Games to Finish',games:[id]});for(const c of cs)if(!!f[c.id]!=c.games.includes(id)&&!await api('collect',{id:c.id,games:[id],on:!!f[c.id]}))return;return true});$('#dlg input,#dlg .go').focus()},
  handmap:b=>{if(!seenPad)return say('Connect a controller and press any button on it first.');listen={k:b.dataset.id,ready:false,until:Date.now()+8000};draw(true)},
  handswap:()=>save({map:{...set().map,select:btn('back'),back:btn('select')}}),handunmap:()=>save({map:{},pad:''}),
  handquiet:()=>{MUSIC.pause();draw(true)},handprofile:async b=>{if(b.dataset.id==S.me)return location.hash=to('home');const r=await api('profileuse',{id:b.dataset.id});if(r){spot={};location.hash=to('home')}},
}};
})();
