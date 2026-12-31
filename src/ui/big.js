'use strict';
// Big Screen Mode: the library on a television, steered with a controller. The screens made for it are pages like the others ("#/big/...").
// Every other page of the library can be opened from here as well: it is shown larger, between the same two bars, so nothing needs a mouse.
const BIG=(()=>{
const root=document.documentElement,set=()=>S.look.big,own=()=>route().page=='big',on=()=>is;
let is=sessionStorage['hex-big']=='1',trail=[],spot={},pos={},last='',ring=[],q='',sort='',wantsFull=false,run=null,battery=null;
const part=()=>{const r=route();return own()?{at:SCREENS[r.id]?r.id:'home',id:r.id2}:{at:'',id:r.id}},to=(a,b)=>'#/big'+(a&&a!='home'?'/'+a:'')+(b?'/'+encodeURIComponent(b):'');
const TABS=[['home','Home','home'],['library','Library','library'],['collections','Collections','collections'],['store','Game Store','store'],['wishlist','Wishlist','wishlist'],['more','More','grid'],['settings','Settings','settings']];
let from='home';
const tabOf=()=>{const p=part().at;return p?({collection:'collections',game:from,search:''})[p]??p:({store:'store',storegame:'store',sources:'store',wishlist:'wishlist',wish:'wishlist',settings:'settings',controllers:'settings',backgrounds:'settings',game:from})[route().page]||'more'};
/// "", "less" or "off". The library's own setting for less movement and the one of the system count as well.
const less=matchMedia('(prefers-reduced-motion: reduce)'),move_=()=>S.look.scene.calm||less.matches?'off':set().move,glide=()=>move_()?'auto':'smooth';
const running=g=>!sample&&S.playing.includes(g.id),dlg=()=>$('dialog[open]');

// ---------- the bars ----------
const top_=document.createElement('header'),foot_=document.createElement('footer'),over_=document.createElement('section');
top_.id='bigtop';foot_.id='bigfoot';over_.id='bigrun';over_.setAttribute('aria-live','polite');for(const e of[top_,foot_,over_]){e.hidden=true;document.body.append(e)}
const clock=()=>new Date().toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'});
function top(){
  if(!is||!S)return;const cur=tabOf(),m=PADS.mine(),p=m?PADS.power(m.sys):'',h=`<span class="b-sh" data-hint="prev">${PADS.prompt('prev')}</span><nav aria-label="Sections">${TABS.map(([k,t,i])=>`<a href="${to(k)}" data-k="bt${k}" ${cur==k?'aria-current="page"':''}>${ic(i)}<span>${t}</span></a>`).join('')}</nav><span class="b-sh" data-hint="next">${PADS.prompt('next')}</span>
  <a class="b-find" href="${to('search')}" data-k="btsearch" aria-label="Search" ${part().at=='search'?'aria-current="page"':''}>${ic('search')}</a><span class="b-stat">${S.busy?`<span class="b-busy" role="status">${esc(S.busy)}</span>`:''}${m?`<span title="${esc(m.name)}">${ic('emulators')}${esc(p)}</span>`:''}${battery&&!battery.charging?`<span>PC ${Math.round(battery.level*100)}%</span>`:''}<b class="b-clock">${clock()}</b></span>`;
  if(top_.dataset.was==h)return;const f=top_.contains(document.activeElement)&&document.activeElement.dataset.k;top_.dataset.was=h;top_.innerHTML=h;if(f)top_.querySelector(`[data-k="${f}"]`)?.focus();
  slim();
}
/// Only the section in use keeps its name when there isn't room for all of them.
function slim(){const n=top_.querySelector('nav');if(!n)return;top_.classList.remove('slim');top_.classList.toggle('slim',n.scrollWidth>n.clientWidth+1)}
function hintsOf(){
  if(run)return[['select','Select'],['back','Use the library meanwhile']];
  const p=part().at,l=[['select',PADS.by()=='pad'&&document.activeElement?.closest?.('[data-g]')&&p?'Select, hold for more':'Select']];if(p!='home')l.push(['back','Back']);
  if(document.activeElement?.closest?.('[data-g]')||p=='game')l.push(['play','Play'],['fav','Favorite']);
  if(p=='library')l.push(['more','Next console']);if(p=='store')l.push(['more','Next console']);if(p=='game'&&ring.length>1)l.push(['more','Next game']);
  l.push(['search','Search'],['menu','Menu']);return l;
}
function foot(){if(!is||!S)return;top();const h=hintsOf().map(([k,t])=>`<span>${PADS.prompt(k)}${t}</span>`).join('');if(foot_.dataset.was!=h){foot_.dataset.was=h;foot_.innerHTML=h}}
setInterval(()=>{const e=top_.querySelector('.b-clock');if(is&&e)e.textContent=clock()},10000);navigator.getBattery?.().then(b=>{battery=b;b.onchargingchange=top},()=>{});

// ---------- in and out ----------
const full=()=>!!document.fullscreenElement||matchMedia('(display-mode: fullscreen)').matches;
/// Browsers only fill the screen right after somebody pressed something. When the mode opens by itself, the first press does it.
function fill(){wantsFull=false;if(set().full&&!full())root.requestFullscreen?.().catch(()=>wantsFull=true)}
for(const t of['keydown','pointerdown'])document.addEventListener(t,()=>{if(wantsFull&&is)fill()},true);
function turn(v){is=v;try{v?sessionStorage['hex-big']='1':delete sessionStorage['hex-big']}catch{}PADS.fx()}
function enter(quiet){
  if(is&&own())return;const fresh=!is;turn(true);if(fresh){trail=[];spot={};pos={}}
  if(quiet)wantsFull=set().full;else fill();
  if(quiet)location.replace(to());else location.hash=to();
}
function off(){turn(false);wantsFull=false;over(null)}
function leave(go){off();if(document.fullscreenElement&&set().full)document.exitFullscreen?.().catch(()=>{});const p=part(),at=go||(p.at=='game'?'#/game/'+p.id:p.at=='collection'?'#/collection/'+p.id:own()?'#/':location.hash);if(location.hash==at)draw(true);else location.hash=at}
/// Asked once, when the window has just opened.
function first(){if(is&&!set())turn(false);if(set().start&&!location.hash.replace(/^#\/?/,''))enter(true)}
/// Which screen a page is shown on is worked out from here: their sizes follow the window, whatever its shape.
function fit(){if(!is||!S)return;const s=set().scale/100;root.style.setProperty('--bs',s);const h=Math.sqrt(s)*set().text/100;root.style.setProperty('--bh',h.toFixed(3));root.dataset.bigroom=h>1.2||h>1.1&&set().edge>5?'tight':'';slim();root.style.setProperty('--be',set().edge);root.style.setProperty('--bz',Math.max(.8,Math.min(innerWidth/1240,innerHeight/700)*s*Math.sqrt(set().text/100)).toFixed(3))}
addEventListener('resize',fit);

// ---------- pieces ----------
const pic=g=>`<span class="b-pic">${cover(g)}${FILES.mark(g)}${g.fav?HEART:''}</span>`;
const card_=(g,note,k='')=>`<a class="b-card${g.need?' off':''}${g.lost?' lost':''}" href="${to('game',g.id)}" data-g="${g.id}" data-k="b${k}${g.id}">${pic(g)}<b>${esc(g.title)}</b><span>${running(g)?'Running now':esc(note||(g.need?g.need[0]:sysOf(g)[0]))}</span></a>`;
const row_=(k,t,inner,cls='')=>inner?`<section class="b-row ${cls}"><h2>${t}</h2><div class="b-line" data-scroll="${k}">${inner}</div></section>`:'';
const tile=(href,icon,t,note,x='')=>`<${href[0]=='#'?`a href="${href}"`:`button data-do="${href}"`} class="b-tile" data-k="bi${esc(t)}" ${x}>${icon.startsWith('<')?icon:ic(icon)}<b>${esc(t)}</b><span>${esc(note||'')}</span></${href[0]=='#'?'a':'button'}>`;
const all_=(href,note)=>`<a class="b-card b-all" href="${href}" data-k="ball${esc(href)}"><span class="b-pic">${ic('right')}</span><b>See all</b><span>${note||''}</span></a>`;
const con=([k,n])=>tile(to('library',k),`<svg class="kit" viewBox="0 0 48 48" aria-hidden="true" style="--c:${SYS[k][1]}">${DRAWN[MACHINE[k]||'pad']}</svg>`,SYS[k][0],n1(n,'game'));
const coll=c=>`<a class="b-coll" href="${to('collection',c.id)}" data-k="bo${c.id}"><span class="b-fan">${c.list.slice(0,3).map(cover).join('')||ic('collections')}</span><b>${esc(c.name)}</b><span>${n1(c.list.length,'game')}</span></a>`;
const wishes=()=>sample?[]:S.wishes,wcard=w=>`<a class="b-card" href="#/wish/${w.id}" data-w="${w.id}" data-k="bw${w.id}"><span class="b-pic">${cover(w)}</span><b>${esc(w.title)}</b><span>${esc(w.sys=='other'?w.sysName:sysOf(w)[0])}</span></a>`;
const free=()=>(STORE.data()?.list||[]).filter(g=>g.kind!='info'&&g.kind!='page'),scard=g=>`<a class="b-card" href="#/storegame/${encodeURIComponent(g.id)}" data-st="${esc(g.id)}" data-k="bs${esc(g.id)}"><span class="b-pic">${g.pic?`<span class="case box" data-stp="${esc(g.id)}"><img src="/store/${g.pic}" alt="" loading="lazy"></span>`:noArt(g)}</span><b>${esc(g.title)}</b><span>${esc(sysOf(g)[0])}</span></a>`;
const none=(t,p,x='')=>`<section class="b-none"><h1>${t}</h1><p>${p}</p><div class="b-set">${x}</div></section>`;
const go=(g,k='bplay')=>running(g)?`<button class="b-go" data-do="bigfront" data-id="${g.id}" data-k="${k}" data-first>Back to the game</button>`:g.lost=='gone'?`<button class="b-go" data-do="lostlook" data-id="${g.id}" data-k="${k}" data-first>Look for the file</button>`:g.lost&&g.lost!='damaged'?`<button class="b-go" data-do="rescan" data-k="${k}" data-first>Look again</button>`:g.need?`<a class="b-go" href="#/${g.need[2]||'emulators'}" data-k="${k}" data-first>Get an emulator</a>`:`<button class="b-go" data-do="launch" data-id="${g.id}" data-k="${k}" data-first>${PLAY}${g.last?'Continue':'Play'}</button>`;
const line=(g,bare)=>esc([bare?'':g.sysName||sysOf(g)[0],g.genre,(g.date||'').slice(0,4),g.seconds>=30?hours(g.seconds)+' played':'',isDone(g)?STATUS[g.status]:''].filter(Boolean).join(', '));
const SORTS={title:['Title',(a,b)=>T(a,b)],last:['Last played',(a,b)=>b.last.localeCompare(a.last)||T(a,b)],added:['Recently added',(a,b)=>b.added.localeCompare(a.added)||T(a,b)],time:['Play time',(a,b)=>b.seconds-a.seconds||T(a,b)],year:['Release year',(a,b)=>(b.date||'0').localeCompare(a.date||'0')||T(a,b)]};
const chips=(name,cur,l)=>`<div class="b-chips b-line" data-scroll="chips" role="group" aria-label="${name}">${l.map(([href,t,n,c])=>`<a class="b-chip" href="${href}" data-k="bc${esc(href)}" ${cur==href?'aria-current="true"':''}>${c?`<i style="--c:${c}"></i>`:''}${esc(t)}${n===''?'':` <span class="num">${n}</span>`}</a>`).join('')}</div>`;
const grid=(l,f)=>`<div class="b-grid">${l.slice(0,limit).map(f).join('')}</div>${l.length>limit?'<div class="b-more"></div>':''}`;
const body=(x,cls='')=>`<div class="b-body ${cls}" data-scroll="body">${x}</div>`;

// ---------- screens ----------
const SCREENS={
home(){
  const l=visible();if(!l.length)return body(none(S.busy?'Putting your games out':'No games yet',S.busy?'Give it a moment.':'Connect your emulators, or get a free game from the store.',S.busy?'':`<button class="b-go" data-do="detect" data-k="bdet" data-first>Find my emulators</button><a class="b-btn" href="${to('store')}" data-k="bst">Game Store</a><a class="b-btn" href="#/emulators" data-k="bem">Emulators and folders</a>`));
  const played=recent(l),cont=played.filter(g=>!isDone(g)),cols=collections().map(c=>collected(c.id)).filter(c=>c.list.length),w=wishes(),st=free().sort((a,b)=>b.added.localeCompare(a.added)||T(a,b)).slice(0,14),some=[...l].sort(T);
  const favs=l.filter(g=>g.fav).sort(SORTS.last[1]);
  return `<div class="b-home"><section class="b-lead" aria-live="polite"></section><div class="b-rows" data-scroll="rows">
  ${row_('cont','Continue playing',cont.slice(0,12).map(g=>card_(g,lastly(g),'c')).join(''),'wide')}
  ${row_('played','Recently played',played.length&&(played.length!=cont.length||played.length>12)?played.slice(0,20).map(g=>card_(g,lastly(g),'p')).join('')+(played.length>20?all_(to('collection','played')):''):'')}
  ${row_('added','Recently added',AUTO.added[1](l).slice(0,20).map(g=>card_(g,'','a')).join('')+all_(to('collection','added')))}
  ${row_('favs','Favorites',favs.length?favs.slice(0,30).map(g=>card_(g,'','f')).join(''):'')}
  ${row_('games','My game library',some.slice(0,20).map(g=>card_(g,'','l')).join('')+all_(to('library'),n1(l.length,'game')))}
  ${row_('cons','Consoles',countBy(l).map(con).join(''))}
  ${row_('cols','Collections',cols.slice(0,12).map(coll).join('')+tile(to('collections'),'collections','All collections',cols.length?'Yours and ready-made ones':'Ready-made ones, and your own'))}
  ${row_('store','Game Store',st.map(scard).join('')+tile(to('store'),'store','Game Store','Free games for your consoles'))}
  ${row_('wish','Wishlist',w.slice(0,14).map(wcard).join('')+tile(to('wishlist'),'wishlist','Wishlist',w.length?n1(w.length,'game'):'Games to get one day'))}
  ${row_('more','More',tile(to('search'),'search','Search','Every game you have')+tile('bigrandom','roulette','Surprise me','Any game you can play')+tile(to('more'),'grid','Everything else','Museum, news, statistics and more')+tile('#/controllers','emulators','Controllers','Connected ones and buttons')+tile(to('settings'),'settings','Settings','This mode and the library')+tile('bigoff','out','Leave Big Screen Mode','Back to the full library'))}</div></div>`;
},
library(){
  const p=part(),all=visible(),cons=countBy(all),sys=cons.some(c=>c[0]==p.id)?p.id:'';if(!all.length)return SCREENS.home();
  const how=p.id=='fav'?'fav':'',l=all.filter(g=>how?g.fav:!sys||(SYS[g.sys]?g.sys:'other')==sys).sort((SORTS[sort]||SORTS.title)[1]);ring=l.map(g=>g.id);
  return body(`<div class="b-head"><h1>${how?'Favorites':sys?esc(sysLong(sys)):'All games'} <span class="num">${l.length.toLocaleString()}</span></h1><button class="b-btn" data-do="bigsort" data-k="bsort">Sorted by ${(SORTS[sort]||SORTS.title)[0].toLowerCase()}</button></div>
  ${chips('Console',to('library',how||sys),[[to('library'),'All',all.length],...(all.some(g=>g.fav)?[[to('library','fav'),'Favorites',all.filter(g=>g.fav).length]]:[]),...cons.map(([k,n])=>[to('library',k),SYS[k][0],n,SYS[k][1]])])}${l.length?grid(l,g=>card_(g,sort=='time'&&g.seconds>=30?hours(g.seconds):sort=='last'&&g.last?ago(g.last):sort=='year'&&g.date?g.date.slice(0,4):'')):'<p class="soft">Nothing here yet.</p>'}`);
},
collections(){
  const mine=collections().map(c=>collected(c.id));
  return body(`<div class="b-head"><h1>Collections</h1><button class="b-btn" data-do="newcoll" data-k="bnew">New collection</button></div>${mine.length?`<div class="b-tiles">${mine.map(coll).join('')}</div>`:'<p class="soft">You have none of your own yet. Start one here, or from a game.</p>'}<h2>Kept up to date for you</h2><div class="b-tiles">${Object.keys(AUTO).map(k=>coll(collected(k))).join('')}</div>`);
},
collection(){const c=collected(part().id);if(!c)return body(none('That collection is gone','It was deleted.',`<a class="b-go" href="${to('collections')}" data-first>All collections</a>`));ring=c.list.map(g=>g.id);return body(`<div class="b-head"><h1>${esc(c.name)} <span class="num">${c.list.length}</span></h1>${c.auto?'':`<button class="b-btn" data-do="addgames" data-id="${c.id}" data-k="badd">Choose games</button>`}</div>${c.list.length?grid(c.list,g=>card_(g)):'<p class="soft">Nothing in here yet.</p>'}`)},
game(){
  const g=byId(part().id);if(!g)return body(none('That game isn\'t in the library any more','It may have been taken off the shelf.',`<a class="b-go" href="${to('library')}" data-first>All games</a>`));
  const cols=collections().filter(c=>c.games.includes(g.id)),d=(t,v)=>`<div><dt>${t}</dt><dd>${v||'<span class="soft">Unknown</span>'}</dd></div>`,shots=[g.shot&&`/cover/${g.id}-shot?v=${g.shot}`,g.titleShot&&`/cover/${g.id}-title?v=${g.titleShot}`].filter(Boolean);
  return body(`<section class="b-game" data-g="${g.id}"><div class="b-case" style="--c:${sysOf(g)[1]}">${cover(g)}</div><div class="b-say"><p class="kick">${esc(g.sysName)}</p><h1>${esc(g.title)}</h1>${g.lost?FILES.tell(g):g.need?`<p class="hint">${esc(g.need[1])}</p>`:''}<p class="b-text" data-about="${g.id}"></p>
  <div class="b-set">${go(g)}<button class="b-btn" data-do="bigfav" data-id="${g.id}" data-k="bfav" aria-pressed="${g.fav}">${g.fav?'Favorite':'Add to favorites'}</button><button class="b-btn" data-do="bigstatus" data-id="${g.id}" data-k="bstat">${STATUS[g.status]}</button><button class="b-btn" data-do="bigopts" data-id="${g.id}" data-k="bopts">More</button></div>
  <dl>${d('Console',esc(sysOf(g)[0]))}${d('Released',g.date&&esc(when(g.date)))}${d('Genre',esc(g.genre))}${d('Developer',esc(g.dev))}${d('Played',g.seconds>=30?hours(g.seconds):'Not yet')}${d('Last played',ago(g.last))}${d('Completion',STATUS[g.status])}${d('Your rating',g.rating?g.rating+' out of 10':'None yet')}</dl>${cols.length?`<p class="soft">In ${cols.map(c=>esc(c.name)).join(', ')}</p>`:''}${g.note?`<p class="b-note">${esc(g.note.length>300?g.note.slice(0,298)+'...':g.note)}</p>`:''}</div></section>
  ${shots.length?`<div class="b-shots">${shots.map(s=>`<img src="${s}" alt="" loading="lazy">`).join('')}</div>`:''}`,'solo');
},
search(){return body(`<div class="b-head"><h1>Search</h1></div><input id="bigq" type="search" value="${esc(q)}" placeholder="What are you looking for?" aria-label="Search your games" autocomplete="off" data-k="bigq" data-first><div id="bigres">${found()}</div>`)},
store(){
  const d=STORE.data(),l0=free(),p=part(),cons=countBy(l0),sys=cons.some(c=>c[0]==p.id)?p.id:'',l=l0.filter(g=>!sys||g.sys==sys).sort((a,b)=>b.added.localeCompare(a.added)||T(a,b));
  return body(`<div class="b-head"><h1>Game Store <span class="num">${l.length?l.length.toLocaleString():''}</span></h1><a class="b-btn" href="#/store" data-k="bstall">Search and filters</a></div><p class="soft">Free games, shared by the people who made them or with their permission.</p>
  ${l0.length?chips('Console',to('store',sys),[[to('store'),'All',l0.length],...cons.map(([k,n])=>[to('store',k),SYS[k][0],n,SYS[k][1]])])+grid(l,scard):!d||d.busy?'<div class="b-load" role="status"><i></i><p>Reading the sources...</p></div>':'<p>The store has no games to show right now. Its sources can\'t be reached, or are switched off.</p><div class="b-set"><a class="b-btn" href="#/sources" data-k="bsrc" data-first>Look at the sources</a></div>'}`);
},
wishlist(){const l=[...wishes()].sort((a,b)=>b.priority-a.priority||T(a,b));return body(`<div class="b-head"><h1>Wishlist <span class="num">${l.length||''}</span></h1>${sample?'':'<button class="b-btn" data-do="wishadd" data-k="bwadd">Add a game</button><a class="b-btn" href="#/wishlist" data-k="bwall">Sort and filter</a>'}</div>${l.length?grid(l,wcard):`<p class="soft">${sample?'These are sample games, so there is no wishlist to show.':'Nothing on it yet. Add the games you would like to get one day.'}</p>`}`)},
more(){
  const skip=['home','library','collections','wishlist','store'],l=Object.entries(KIT.titles).filter(([k])=>!skip.includes(k)&&k!='settings');
  return body(`<div class="b-head"><h1>Everything else</h1></div><div class="b-tiles">${l.map(([k,t])=>tile('#/'+k,k,t,'')).join('')}${tile('#/duplicates','twins','Duplicates','')}${tile('#/profile','look','Profile','')}${tile('#/compare','compare','Compare games','')}</div>`);
},
settings(){
  const b=set(),n=S.up?.latest,item=(go,t,note,v,x='')=>`<${go[0]=='#'?`a href="${go}"`:`button data-do="${go}"`} class="b-item" data-k="be${esc(t)}" ${x}><span><b>${t}</b>${note?`<small>${note}</small>`:''}</span>${v==null?'':v===true||v===false?'<i class="b-switch"></i>':`<em>${esc(v)}</em>`}</${go[0]=='#'?'a':'button'}>`;
  const flip=(k,t,note)=>item('bigflip',t,note,!!b[k],`data-id="${k}" role="switch" aria-checked="${!!b[k]}"`),pick=(k,t,note)=>item('bigpick',t,note,(PICKS[k].find(x=>x[0]==b[k])||[0,b[k]+(k=='edge'?'':'%')])[1],`data-id="${k}"`);
  return body(`<div class="b-head"><h1>Settings</h1></div><h2>Big Screen Mode</h2><div class="b-list">${item('bigfull',full()?'Leave full screen':'Fill the screen now','F11 on a keyboard does the same',null,'data-first')}${flip('full','Fill the screen','Whenever Big Screen Mode opens')}${flip('start','Start in Big Screen Mode',"When Hex's Library opens, for this profile")}
  ${pick('scale','Size','How large covers and buttons are')}${pick('text','Text size','')}${pick('edge','Screen edges','Room around the picture, for a TV that cuts off its edges')}${pick('move','Movement','Less is easier for a slow PC')}${pick('back','Background','What is shown behind everything')}
  <div class="b-item b-info"><span><b>This screen</b><small>The picture is always drawn at the full resolution your system is set to. That is changed in the display settings of ${LINUX?'your desktop':'Windows'}.</small></span><em class="num">${Math.round(screen.width*devicePixelRatio)} x ${Math.round(screen.height*devicePixelRatio)}</em></div></div>
  <h2>Controllers</h2><div class="b-list">${item('#/controllers','Controllers and buttons','What is connected, layouts, feel and vibration')}${item('#/controllers/test','Test the buttons','')}</div>
  <h2>The library</h2><div class="b-list">${S.people.length>1?item('bigwho','Switch profile',esc(S.look.name||'You')):''}${item('rescan','Look for new games',S.busy?esc(S.busy):'Checks your game folders')}${item('#/settings','All settings','Appearance, folders, playing and more')}${item('#/emulators','Emulators and folders','Which emulator opens which console')}${n?item('#/settings',`Version ${esc(n.version)} is available`,'Opens the updates'):''}${MUSIC.playing()?item('bigquiet','Stop the music','A soundtrack is playing'):''}${item('handon','Handheld Mode','Made for a small screen')}${item('bigoff','Leave Big Screen Mode','Back to the full library')}</div>`);
}};
const PICKS={scale:[[80,'Smaller'],[90,'Small'],[100,'Normal'],[115,'Large'],[130,'Largest']],text:[[90,'Smaller'],[100,'Normal'],[115,'Large'],[130,'Larger'],[140,'Largest']],edge:[[0,'None'],[2,'Small'],[3,'Normal'],[5,'Wide'],[8,'Widest']],move:[['','Everything moves'],['less','Less'],['off','Nothing moves']],back:[['','Pictures of the game'],['scene','Your own background'],['plain','Plain']]};
const PICKNAME={scale:'Size',text:'Text size',edge:'Screen edges',move:'Movement',back:'Background'};
function found(){
  const w=plain(q.trim()),l=w?visible().filter(g=>plain(g.title+' '+g.official+' '+g.sysName).includes(w)).sort((a,b)=>plain(b.title).startsWith(w)-plain(a.title).startsWith(w)||T(a,b)):recent(visible()).slice(0,14);ring=l.map(g=>g.id);
  return `<h2>${w?l.length?n1(l.length,'game'):'No game here is called that':l.length?'Played lately':'Every game you have is a few letters away'}</h2><div class="b-grid">${l.slice(0,60).map(g=>card_(g)).join('')}</div>`;
}
document.addEventListener('input',e=>{if(e.target.id=='bigq'){q=e.target.value;$('#bigres').innerHTML=found()}});
function page(){sort=store('bigsort')||'title';const p=part();if(['home','library','collections','collection'].includes(p.at))from=p.at=='collection'?'collections':p.at;return SCREENS[p.at]()}

// ---------- what is behind, and what is said about the thing in focus ----------
const back_=document.getElementById('bigback');let shown='',wait=0,talk=0;
function behind(url,c,soft){
  const key=url+c;if(key==shown)return;shown=key;const e=document.createElement('div');e.style.setProperty('--c',c||'var(--accent)');
  const put=()=>{if(key!=shown)return;const old=[...back_.children];back_.append(e);if(move_()=='off'){old.forEach(x=>x.remove());return}setTimeout(()=>old.forEach(x=>x.remove()),700)};
  if(!url)return put();const i=new Image();i.alt='';if(soft)i.className='soft_';i.onload=()=>{e.append(i);put()};i.onerror=put;i.src=url;
}
/// The game, wish or store game a card stands for.
function thing(e){
  const c=e?.closest?.('[data-g],[data-w],[data-st]');if(!c)return null;const d=c.dataset;
  if(d.g){const g=byId(d.g);return g&&{g,kind:'g',shot:shotOf(g),box:g.art=='box'?`/cover/${g.id}?v=${g.artV}`:''}}
  if(d.w){const g=wishes().find(w=>w.id==d.w);return g&&{g,kind:'w',shot:g.shot?`/cover/${g.id}-shot?v=${g.shot}`:'',box:g.art=='box'?`/cover/${g.id}?v=${g.artV}`:''}}
  const g=free().find(x=>x.id==d.st);return g&&{g,kind:'s',shot:'',box:g.pic?'/store/'+g.pic:''};
}
function about_(e){
  const t=thing(e),box=$('.b-lead'),p=part();
  clearTimeout(wait);wait=setTimeout(()=>{if(set().back==''&&is)t?behind(t.shot||t.box,(SYS[t.g.sys]||SYS.other)[1],!t.shot):p.at=='home'&&e?.closest('.b-tile')||behind('','')},shown?160:0);
  if(!box)return;const key=t?t.kind+t.g.id+t.g.seconds+t.g.status:e?.dataset.k||'';if(box.dataset.was==key&&box.innerHTML)return;box.dataset.was=key;
  if(!t){const b=e?.closest('.b-tile,.b-coll,.b-all');box.innerHTML=b?`<p class="kick">${esc(b.closest('.b-row').querySelector('h2').textContent)}</p><h1>${esc(b.querySelector('b').textContent)}</h1><p>${esc(b.querySelector(':scope>span:last-child')?.textContent||'')}</p>`:`<p class="kick">Hex's Library</p><h1>${S.look.name?'Hello, '+esc(S.look.name):'Welcome back'}</h1>`;return}
  const g=t.g;box.innerHTML=`<p class="kick">${t.kind=='w'?'On your wishlist':t.kind=='s'?'In the Game Store':running(g)?'Running now':esc(sysOf(g)[0])}</p><h1>${esc(g.title)}</h1><p>${line(g,t.kind=='g'&&!running(g))}</p><p class="b-text"${t.kind=='g'?` data-about="${g.id}" data-short="1"`:''}>${esc(t.kind=='g'?'':(g.desc||'').split('\n')[0].slice(0,260))}</p>`;
  if(t.kind=='g'){const me=++talk;setTimeout(()=>{if(me==talk&&is)about(g.id)},abouts[g.id]?0:350)}
}
document.addEventListener('focusin',e=>{if(!is||!S)return;foot();if(own()&&$('#main').contains(e.target)){note();about_(e.target)}});

// ---------- after every drawing ----------
/// Remembers what was in focus on a screen, for when it is opened again.
function note(){const e=document.activeElement,k=e?.dataset?.k;if(k&&last==location.hash&&$('#main').contains(e))spot[last]=k}
document.addEventListener('scroll',e=>{
  if(!is||!S)return;const k=e.target.dataset?.scroll;if(!k)return;pos[last+k]=[e.target.scrollLeft,e.target.scrollTop];
  const m=own()&&$('.b-more');if(m&&m.getBoundingClientRect().top<innerHeight*2){limit+=90;draw(true)}
},true);
function after(){
  const r=route();if(r.page=='hand'&&is)turn(false);if(own()&&!is){turn(true);trail=[]}
  for(const e of[top_,foot_])e.hidden=!is;back_.hidden=!is||set().back!='';
  if(!is){for(const k of['big','bigroom','bigat','bigmove','bigback'])delete root.dataset[k];over(null);if(shown){shown='';back_.innerHTML=''}return}
  if(r.page=='home'){location.replace(to());return}                      // the front page has a version of its own here
  root.dataset.big=own()?'own':'guest';root.dataset.bigat=own()&&part().at=='home'?'home':'other';root.dataset.bigmove=move_()||'full';root.dataset.bigback=set().back||'art';fit();
  if(trail.at(-1)!=location.hash){if(trail.at(-2)==location.hash)trail.pop();else trail.push(location.hash);if(trail.length>60)trail.shift()}
  const fresh=last!=location.hash;last=location.hash;
  if(own())for(const e of $$('#main [data-scroll]')){const p=pos[last+e.dataset.scroll];if(p){e.scrollLeft=p[0];e.scrollTop=p[1]}}
  const chip=$('.b-chips [aria-current]');if(chip&&fresh)chip.scrollIntoView({block:'nearest',inline:'center'});
  if(!dlg()&&!run&&(fresh||document.activeElement==document.body)){
    const k=spot[last],e=k&&$(`#main [data-k="${CSS.escape(k)}"]`)||$('#main [data-first]:not(:disabled)')||(own()?$('.b-rows a')||$('.b-grid a')||$('.b-tiles a')||$('#main a,#main button'):$('main [data-k=play]')||$('main a[href]:not([tabindex="-1"]),main button:not(:disabled)'));
    if(e){e.focus({preventScroll:true});if(own())see(e,'auto')}
  }
  if(own()){const f=document.activeElement;about_($('#main').contains(f)?f:$('#main [data-g]'))}else if(set().back=='')behind(r.page=='game'&&byId(r.id)?shotOf(byId(r.id)):'','');
  watch();foot();
}

// ---------- moving ----------
const wants=()=>[...top_.querySelectorAll('nav a,.b-find'),...$$('#main a[href]:not([tabindex="-1"]),#main button:not(:disabled),#main input,#main select')];
/// Brings something into view: on the home screen its whole row, elsewhere to the middle.
function see(e,how=glide()){
  const l=e.closest('.b-line'),rows=e.closest('.b-rows');
  if(l){const a=e.getBoundingClientRect(),b=l.getBoundingClientRect(),w=b.width;l.scrollTo({left:l.scrollLeft+(rows?a.left-b.left-w*.02-Math.min(a.width+20,w*.16):a.left-b.left-w/2+a.width/2),behavior:how})}
  if(rows){const r=e.closest('.b-row');rows.scrollTo({top:r.offsetTop-rows.firstElementChild.offsetTop,behavior:how})}
  else{const b=e.closest('.b-body');if(b){const a=e.getBoundingClientRect(),c=b.getBoundingClientRect(),y=b.scrollTop+a.top-c.top;b.scrollTo({top:y<c.height*.55?0:y-c.height/2+a.height/2,behavior:how})}}
}
/// True when it was handled here. Rows keep the selection inside while moving sideways, and take it back to where it was when it returns.
function move(dx,dy){
  if(!is||!own()||run||dlg())return false;
  const me=document.activeElement,m=$('#main'),a=me.getBoundingClientRect(),inTop=top_.contains(me),row=me.closest?.('.b-line');
  if(!inTop&&!m.contains(me)){const e=$('#main [data-first]')||$('#main a,#main button');e?.focus({preventScroll:true});if(e)see(e);return true}
  if(dx&&row){const l=[...row.children],e=l[l.indexOf(me)+dx];if(e){e.focus({preventScroll:true});see(e)}return true}
  let best=null,bs=1e9;
  if(dy&&!inTop&&me.closest('.b-rows')){                                   // from row to row
    const l=$$('.b-row'),r=l[l.indexOf(me.closest('.b-row'))+dy];if(!r){if(dy<0)top_.querySelector('[aria-current]')?.focus();return true}
    const x=a.left+Math.min(a.width,innerHeight*.2)/2;for(const e of r.querySelector('.b-line').children){const b=e.getBoundingClientRect(),s=x>=b.left&&x<=b.right?0:Math.min(Math.abs(b.left-x),Math.abs(b.right-x));if(s<bs){bs=s;best=e}}
    best?.focus({preventScroll:true});if(best)see(best);return true;
  }
  for(const e of wants()){
    if(e==me||!e.offsetParent&&!top_.contains(e))continue;const t=top_.contains(e);if(dx&&t!=inTop||dy<0&&t&&($('.b-body')?.scrollTop||0)>a.height)continue;
    const b=e.getBoundingClientRect(),x=b.left+b.width/2-a.left-a.width/2,y=b.top+b.height/2-a.top-a.height/2,f=dx?dx>0?b.left-a.right+a.width*.12:a.left-b.right+a.width*.12:dy>0?b.top-a.bottom+a.height*.12:a.top-b.bottom+a.height*.12;
    if(f<0||(dx?x*dx:y*dy)<=0)continue;const off=dx?Math.max(0,Math.abs(y)-(a.height+b.height)/2+8):Math.max(0,Math.abs(x)-(a.width+b.width)/2+8);if(dx&&off>0)continue;
    const s=f+off*2+Math.abs(dx?y:x)*.12;if(s<bs){bs=s;best=e}
  }
  if(inTop&&dy>0){const k=spot[last];best=k&&$(`#main [data-k="${CSS.escape(k)}"]`)||best}
  if(dy<0&&best&&top_.contains(best))best=top_.querySelector('[aria-current]')||best;
  if(best){best.focus({preventScroll:true});if(!top_.contains(best))see(best)}
  else if(dy){const b=$('.b-body');b?.scrollBy({top:dy*b.clientHeight*.4,behavior:glide()})}                 // nothing further to choose, but maybe more to read
  return true;
}
function back(){
  if(run){hide();return}
  if(own()&&part().at=='home')return menu();
  trail.pop();const was=trail.pop();location.hash=was||to();
}
function tab(d){const l=TABS.map(t=>t[0]),i=l.indexOf(tabOf());location.hash=to(l[i<0?0:(i+d+l.length)%l.length])}
/// Another page in place of this one, so that going back leaves both.
const swap=h=>{if(h==location.hash)return;trail.pop();location.replace(h)};
/// The triggers: from console to console, from game to game, or a stretch at a time.
function step(d){
  const p=part(),b=$('.b-body');
  if(p.at=='library'||p.at=='store'){const l=['',...countBy(p.at=='store'?free():visible()).map(c=>c[0])],i=Math.max(0,l.indexOf(p.id));limit=60;swap(to(p.at,l[(i+d+l.length)%l.length]))}
  else if(p.at=='game'&&ring.length>1){const i=ring.indexOf(p.id);if(i>=0)swap(to('game',ring[(i+d+ring.length)%ring.length]))}
  else if(p.at=='home'){const row=document.activeElement?.closest('.b-line');if(!row)return;const l=[...row.children],e=l[Math.max(0,Math.min(l.length-1,l.indexOf(document.activeElement.closest('.b-line>*'))+d*6))];e?.focus({preventScroll:true});if(e)see(e)}
  else if(b)b.scrollBy({top:d*b.clientHeight*.8,behavior:glide()});else scrollBy({top:d*innerHeight*.7,behavior:glide()});
}
/// Buttons that mean something of their own here. True when it was one of them.
function press(k){
  if(!is)return false;if(wantsFull)fill();
  if(dlg()||draft)return false;if(run)return!(k in DIR||['select','back'].includes(k));
  if(k=='menu')menu();else if(k=='prev'||k=='next')tab(k=='next'?1:-1);else if(k=='home')location.hash=to();else if(k=='search')location.hash=to('search');
  else if(k=='less'||k=='more')step(k=='more'?1:-1);
  else if(k=='play'||k=='fav'){const p=part(),g=byId(document.activeElement?.closest('[data-g]')?.dataset.g||(p.at=='game'||route().page=='game'?p.id:''));if(!g)return true;if(k=='fav')fav(g);else play(g)}
  else return false;
  return true;
}
const play=g=>g.need?say(g.need[1]):running(g)?acts.bigfront({dataset:{id:g.id}}):acts.launch({dataset:{id:g.id}});
async function fav(g){if(await api('game',{id:g.id,fav:!g.fav}))say(byId(g.id).fav?'Added to your favorites.':'No longer a favorite.')}
const can=()=>is&&!dlg()&&!run&&own()&&!!document.activeElement?.closest?.('[data-g]');
/// More choices for one game: what a long press opens.
async function options(id){
  const g=byId(id||document.activeElement?.closest('[data-g]')?.dataset.g);if(!g)return;const own_=part().at=='game';
  const v=await PADS.list(g.title,[...(running(g)||g.need||g.lost?[]:[['play',g.last?'Continue':'Play']]),...(own_?[]:[['see','Details']]),['fav',g.fav?'Take off your favorites':'Add to favorites'],['status','Completion',STATUS[g.status]],['rate','Your rating',g.rating?g.rating+' out of 10':'None yet'],['cols','Collections'],['all','Everything about this game','Pictures, notes, secrets, details and files']]);
  if(v=='play')play(g);else if(v=='see')location.hash=to('game',g.id);else if(v=='fav')fav(g);else if(v=='status')status_(g);else if(v=='cols')acts.handcols({dataset:{id:g.id}});else if(v=='all')location.hash='#/game/'+g.id;
  else if(v=='rate'){const r=await PADS.list('Your rating',[[0,'None'],...Array.from({length:10},(_,i)=>[10-i,`${10-i}`])],g.rating);if(r!=null)api('game',{id:g.id,rating:+r})}
}
async function status_(g){const v=await PADS.list('Completion',Object.entries(STATUS),g.status);if(v!=null&&v!=g.status)api('game',{id:g.id,status:v})}
async function menu(){
  const v=await PADS.list('Menu',[['home','Home'],['search','Search'],...(S.playing.length?[['front','Back to the game',byId(S.playing[0])?.title]]:[]),['more','Everything else','Museum, news, statistics and more'],['pads','Controllers'],...(S.people.length>1?[['who','Switch profile',S.look.name||'You']]:[]),['settings','Settings'],['off','Leave Big Screen Mode']]);
  if(v=='off')leave();else if(v=='pads')location.hash='#/controllers';else if(v=='front')acts.bigfront({dataset:{id:S.playing[0]}});else if(v=='who')acts.bigwho();else if(v)location.hash=to(v);
}

// ---------- while a game runs ----------
let hid='';
function over(g,just){
  if(!g){if(run){run=null;over_.hidden=true;over_.innerHTML=''}return}
  run={id:g.id,was:run?.id==g.id?run.was:g.seconds,at:run?.at||Date.now(),just:!!just};over_.hidden=false;
  over_.innerHTML=`<div>${cover(g)}<p class="kick" role="status">${just?'Starting':'Running now'}</p><h1>${esc(g.title)}</h1>${just?'<i class="b-bar"></i>':''}<p>The library waits here, and leaves your controller to the game. Close the game to come back.</p><div class="b-set"><button class="b-go" data-do="bigfront" data-id="${g.id}">Back to the game</button><button class="b-btn" data-do="bighide">Use the library meanwhile</button></div></div>`;
  over_.querySelector('button').focus();foot();
}
/// Called when a game is started, and without one when that didn't work.
function starting(g){if(!is)return;if(!g){run=null;over_.hidden=true;draw(true);return}hid='';over(g,true)}
function hide(){hid=run?.id||'';over(null);draw(true)}
function watch(){
  const g=S.playing.map(byId).find(g=>g&&g.id!=hid);if(!S.playing.includes(hid))hid='';
  if(g&&!sample){if(!run||run.just&&Date.now()-run.at>4000||run.id!=g.id)over(g);return}
  if(!run||run.just&&Date.now()-run.at<2500)return;
  const old=byId(run.id),n=old?old.seconds-run.was:0;over(null);const k=spot[last],e=k&&$(`#main [data-k="${CSS.escape(k)}"]`)||$('#main [data-first]')||$('#main a');e?.focus({preventScroll:true});say(n>=30?`Welcome back. You played ${old.title} for ${time(n)}.`:'Welcome back.');
}
// Coming back to the window is the moment to look again, instead of waiting for the next look.
addEventListener('focus',()=>{if(is&&S&&(S.playing.length||run)&&!dlg())api('state').then(()=>{if(is&&S)watch()})});
setInterval(()=>{if(is&&S&&run&&!document.hidden){if(!S.playing.length&&!dlg())api('state').then(watch);else watch()}},2000);

// ---------- settings ----------
const save=async b=>{const r=await ask('bigsave',b);if(r){S=r;shown='';back_.innerHTML='';draw(true)}return r};
const panel=()=>{const b=set(),r=(t,p,c)=>`<div class="opt"><div><b>${t}</b>${p?`<p>${p}</p>`:''}</div><div class="set">${c}</div></div>`,f=(k,t,p)=>`<label class="opt"><span><b>${t}</b><span class="soft">${p}</span></span><input type="checkbox" class="switch" role="switch" data-bigon="${k}" data-k="bon${k}" ${b[k]?'checked':''}></label>`,s=k=>`<select data-bigset="${k}" data-k="bset${k}" aria-label="${PICKNAME[k]}">${(PICKS[k].some(x=>x[0]==b[k])?PICKS[k]:[...PICKS[k],[b[k],b[k]+'%']]).map(x=>opt(x[0],x[1],b[k])).join('')}</select>`;
  return `<section class="panel stack" id="bigscreen"><div class="head"><div><h2>Big Screen Mode</h2><p>Your library on a TV, steered with a controller. Ctrl+Shift+B opens and closes it, and so does holding the Menu or Options button.</p></div><button class="btn go" data-do="bigon" data-k="bigset">${is?'Its first page':'Open it'}</button></div>
  <div>${f('start','Start in Big Screen Mode',"When Hex's Library opens, for this profile.")}${f('full','Fill the screen','Without a frame, whenever it opens. When it opens by itself, the first button you press does it.')}${r('Size','How large covers and buttons are.',s('scale'))}${r('Text size','',s('text'))}${r('Screen edges','Keeps this much free around the picture, for a TV that cuts off its edges.',s('edge'))}${r('Movement','Less of it is easier for a slow PC.',s('move'))}${r('Background','What is shown behind everything.',s('back'))}</div></section>`};
document.addEventListener('change',e=>{const d=e.target.dataset;if(d.bigon)save({[d.bigon]:e.target.checked});else if(d.bigset)save({[d.bigset]:e.target.value})});
document.addEventListener('fullscreenchange',()=>{if(S&&is&&part().at=='settings')draw(true)});
document.addEventListener('keydown',e=>{
  if(!S)return;const stop=()=>{e.preventDefault();e.stopImmediatePropagation()};
  if(e.ctrlKey&&e.shiftKey&&!e.altKey&&e.key.toLowerCase()=='b'){stop();dlg()?.close();is?leave():enter();return}
  if(!is||e.ctrlKey||e.altKey||e.metaKey||dlg()||draft||/INPUT|SELECT|TEXTAREA/.test(e.target.tagName))return;
  if(e.key.toLowerCase()=='o'&&can()){stop();options();return}
  const k={q:'prev',e:'next',m:'menu','/':'search',PageUp:'less',PageDown:'more',p:'play',f:'fav',Home:'home',Backspace:'back'}[e.key.length==1?e.key.toLowerCase():e.key];
  if(k=='back'){stop();back()}else if(k){stop();press(k)}
},true);

return{on,own,page,after,first,enter,leave,off,back,move,press,can,options,starting,top,foot,panel,over:()=>run?over_:null,bare:()=>is&&set().back!='scene',calm:()=>move_()!='',sys:()=>{const p=part();return p.at=='library'?p.id:p.at=='game'?byId(p.id)?.sys:''},moved:id=>part().at=='game'&&part().id!=id?swap(to('game',id)):draw(true),
acts:{
  bigon:()=>is&&!own()&&route().page=='controllers'?location.hash=to('settings'):is?location.hash=to():enter(),bigoff:()=>leave(),bighide:()=>hide(),bigquiet:()=>{MUSIC.pause();draw(true)},
  bigfront:b=>ask('gamefront',{id:b.dataset.id}),bigfav:b=>fav(byId(b.dataset.id)),bigstatus:b=>status_(byId(b.dataset.id)),bigopts:b=>options(b.dataset.id),
  bigfull:()=>{if(document.fullscreenElement)document.exitFullscreen();else if(full())say('Press F11 on a keyboard to leave this kind of full screen.');else root.requestFullscreen().catch(()=>say('Press F11 on a keyboard for full screen.'))},
  bigflip:b=>save({[b.dataset.id]:!set()[b.dataset.id]}),bigpick:async b=>{const k=b.dataset.id,v=await PADS.list(PICKNAME[k],PICKS[k],set()[k]);if(v!=null)save({[k]:v})},
  bigsort:async()=>{const v=await PADS.list('Sort by',Object.entries(SORTS).map(x=>[x[0],x[1][0]]),sort);if(v){store('bigsort',v);limit=60;draw(true)}},
  bigrandom:()=>{const l=visible().filter(g=>!g.need&&!g.lost);if(!l.length)return say('There is no game that can be played yet.');location.hash=to('game',l[Math.random()*l.length|0].id)},
  bigwho:async()=>{const v=await PADS.list('Who is playing?',S.people.map(p=>[p.id,p.name||'You']),S.me);if(v&&v!=S.me&&await api('profileuse',{id:v})){spot={};pos={};location.hash=to();draw()}},
}};
})();
