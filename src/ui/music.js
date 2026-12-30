'use strict';
// Soundtracks from music files on this PC, and the player at the bottom of the window.
const MUSIC=(()=>{
let q='',picked=new Set();
const clock=s=>{if(!s||!isFinite(s))return'';s=Math.round(s);const h=Math.floor(s/3600),m=Math.floor(s/60)%60,x=String(s%60).padStart(2,'0');return h?`${h}:${String(m).padStart(2,'0')}:${x}`:`${m}:${x}`};
const EMPTY={folders:[],playlists:[],tracks:[]},data=()=>sample?EMPTY:NEED('music',S.musicV),all=()=>data()?.tracks||[],byT=id=>all().find(t=>t.id==id),lists=()=>data()?.playlists||[],real=()=>{if(sample)say('These are sample games. Clear them to use your own library.');return!sample};
const order=(a,b)=>abc.compare(a.album,b.album)||a.no-b.no||abc.compare(a.title,b.title),byName=(a,b)=>abc.compare(a.title,b.title)||order(a,b);
const NOTE='<svg viewBox="0 0 48 48" class="kit" aria-hidden="true"><path d="M18 34V12l20-4v22"/><circle cx="13" cy="34" r="5"/><circle cx="33" cy="30" r="5"/></svg>';
/// The album's own picture once it has passed the check, otherwise the game's cover, otherwise a note.
const art=t=>t.artOk==1?`<span class="case box"><img src="/albumart/${t.art}" alt="" loading="lazy"></span>`:byId(t.game)?cover(byId(t.game)):`<span class="disc">${NOTE}</span>`;
const I={play:'<path d="M7 4l13 8-13 8z"/>',pause:'<path d="M6 4h4v16H6zM14 4h4v16h-4z"/>',prev:'<path d="M5 4h3v16H5zM20 4v16L9 12z"/>',next:'<path d="M16 4h3v16h-3zM4 4l11 8-11 8z"/>',shuffle:'<path class="s" d="M3 7h4l9 10h4M3 17h4l2.500-2.800M13.500 9.800L16 7h4M18 4l3 3-3 3M18 14l3 3-3 3"/>',repeat:'<path class="s" d="M4 12V9q0-3 3-3h12M16 3l3 3-3 3M20 12v3q0 3-3 3H5M8 21l-3-3 3-3"/>',vol:'<path d="M4 9h4l5-5v16l-5-5H4z"/><path class="s" d="M16 9q2 3 0 6M18.500 6.500q4 5.500 0 11"/>',mute:'<path d="M4 9h4l5-5v16l-5-5H4z"/><path class="s" d="M16 9l5 6M21 9l-5 6"/>'},ico=n=>`<svg viewBox="0 0 24 24" aria-hidden="true">${I[n]}</svg>`;

// ---------- playing ----------
const P={vol:.8,shuffle:false,repeat:'off'};try{Object.assign(P,JSON.parse(localStorage.hexplayer||'{}'))}catch{}
const A=new Audio();A.preload='metadata';A.volume=P.vol;
let queue=[],way=[],i=-1,now=null,missed=0;
const keep=()=>{try{localStorage.hexplayer=JSON.stringify(P)}catch{}};
const mix=(l,first)=>{const a=l.filter(x=>x!=first);for(let k=a.length-1;k>0;k--){const j=Math.random()*(k+1)|0;[a[k],a[j]]=[a[j],a[k]]}return first?[first,...a]:a};
function start(ids,first){
  queue=ids.filter(id=>{const t=byT(id);return t&&!t.missing});if(!queue.length)return say("Those files can't be found right now.");
  if(first&&!queue.includes(first))return say("That file can't be found right now.");
  way=P.shuffle?mix(queue,first):[...queue];i=first?way.indexOf(first):0;missed=0;load(true);
}
function load(go){
  now=byT(way[i])||now;if(!now)return;A.src='/track/'+now.id;if(go)A.play().catch(()=>{});bar();marks();
  if('mediaSession'in navigator)navigator.mediaSession.metadata=new MediaMetadata({title:now.title,artist:now.artist,album:now.album||byId(now.game)?.title||''});
}
function step(d,auto){
  if(!way.length)return;
  if(auto&&P.repeat=='one'){A.currentTime=0;A.play();return}
  if(d<0&&A.currentTime>4){A.currentTime=0;return}
  let n=i+d;
  if(n>=way.length){if(P.repeat!='all'&&auto){A.pause();A.currentTime=0;bar();return}if(P.shuffle)way=mix(queue);n=0}
  if(n<0)n=P.repeat=='all'?way.length-1:0;
  i=n;load(auto||!A.paused);
}
function stop(){A.pause();A.removeAttribute('src');A.load();queue=[];way=[];i=-1;now=null;bar();marks()}
const toggle=()=>{if(!now)return;A.paused?A.play().catch(()=>{}):A.pause()};
A.addEventListener('ended',()=>step(1,true));
A.addEventListener('playing',()=>{missed=0});
for(const e of['play','pause'])A.addEventListener(e,()=>{bar();marks()});
A.addEventListener('error',()=>{if(!now||!A.getAttribute('src'))return;say(`“${now.title}” wouldn't play. The file may have moved, or be a kind this PC can't read.`);if(++missed<Math.min(way.length,5)&&i<way.length-1)step(1,true);else{A.pause();bar()}});
A.addEventListener('loadedmetadata',()=>{if(now&&!now.seconds&&isFinite(A.duration)){now.seconds=Math.round(A.duration);ask('tracktime',{id:now.id,seconds:now.seconds})}tick()});
A.addEventListener('timeupdate',()=>tick());
if('mediaSession'in navigator)for(const[k,f]of Object.entries({play:toggle,pause:toggle,nexttrack:()=>step(1),previoustrack:()=>step(-1)}))try{navigator.mediaSession.setActionHandler(k,f)}catch{}
let sliding=false;
function tick(){const s=$('#seek');if(!s||!now)return;const d=isFinite(A.duration)&&A.duration||now.seconds||0;s.max=Math.max(1,Math.round(d));if(!sliding){s.value=A.currentTime;$('#pnow').textContent=clock(A.currentTime)||'0:00'}s.style.setProperty('--v',(d?(sliding?s.value:A.currentTime)/d*100:0)+'%');s.setAttribute('aria-valuetext',`${clock(+s.value)||'0:00'} of ${clock(d)}`);$('#pend').textContent=clock(d)}
function bar(){
  const e=$('#player');document.body.classList.toggle('music',!!now);if(!now){e.hidden=true;e.innerHTML='';return}
  const g=byId(now.game),b=(k,n,t,x='')=>`<button class="pb${x}" data-do="${k}" data-k="p${k}" aria-label="${t}" title="${t}">${ico(n)}</button>`,k=e.contains(document.activeElement)&&document.activeElement.dataset.k;
  e.innerHTML=`<div class="pwhat"><span class="thumb">${art(now)}</span><div><b>${esc(now.title)}</b><span class="soft">${g?`<a href="#/soundtracks/game/${g.id}">${esc(g.title)}</a>`:esc(now.album)}${now.artist?(g||now.album?', ':'')+esc(now.artist):''}</span></div></div>
  <div class="pmid"><div class="set">${b('pshuffle','shuffle',P.shuffle?'Shuffle is on':'Shuffle is off',P.shuffle?' on':'')}${b('pprev','prev','Previous track')}${b('ptoggle',A.paused?'play':'pause',A.paused?'Play':'Pause',' main')}${b('pnext','next','Next track')}${b('prepeat','repeat',{off:'Repeat is off',all:'Repeating everything',one:'Repeating this track'}[P.repeat],P.repeat=='off'?'':' on'+(P.repeat=='one'?' one':''))}</div>
  <div class="ptime"><span class="num" id="pnow">0:00</span><input type="range" id="seek" data-k="seek" min="0" max="1" value="0" step="1" aria-label="Position in the track"><span class="num" id="pend"></span></div></div>
  <div class="pend">${b('pmute',P.vol&&!A.muted?'vol':'mute',A.muted?'Unmute':'Mute')}<input type="range" id="vol" data-k="vol" min="0" max="100" value="${A.muted?0:Math.round(P.vol*100)}" style="--v:${A.muted?0:P.vol*100}%" aria-label="Volume"><button class="x" data-do="pstop" aria-label="Close the player" title="Close the player">&times;</button></div>`;
  e.hidden=false;tick();if(k)e.querySelector(`[data-k="${CSS.escape(k)}"]`)?.focus({preventScroll:true});
}
const marks=()=>$$('[data-track]').forEach(r=>{const me=now?.id==r.dataset.track;r.classList.toggle('now',me);const b=r.querySelector('[data-do=mplay]');if(b){b.innerHTML=ico(me&&!A.paused?'pause':'play')}});
document.addEventListener('input',e=>{const t=e.target;
  if(t.id=='seek'){sliding=true;t.style.setProperty('--v',t.value/t.max*100+'%');$('#pnow').textContent=clock(+t.value)||'0:00'}
  else if(t.id=='vol'){A.muted=false;P.vol=t.value/100;A.volume=P.vol;t.style.setProperty('--v',t.value+'%');keep()}
  else if(t.id=='mq'){q=t.value;limit=120;$('#tracks').innerHTML=results()}});
document.addEventListener('change',e=>{const t=e.target;if(t.id=='seek'){sliding=false;A.currentTime=+t.value;tick()}else if(t.dataset?.pick){t.checked?picked.add(t.dataset.pick):picked.delete(t.dataset.pick);tools()}});

// ---------- the pages ----------
let listed=[]; // the tracks on the page in their order, which is also what plays next
const found=t=>{const s=plain([t.title,t.artist,t.album,byId(t.game)?.title||''].join(' '));return plain(q.trim()).split(/\s+/).every(w=>s.includes(w))};
function table(l,list){
  listed=l.map(t=>t.id);
  return`<div class="tracks" role="list">${l.slice(0,limit).map((t,n)=>{const g=byId(t.game);return`<div class="track${t.missing?' gone':''}${now?.id==t.id?' now':''}" role="listitem" data-track="${t.id}"><label class="tick"><input type="checkbox" data-pick="${t.id}" ${picked.has(t.id)?'checked':''} aria-label="Select ${esc(t.title)}"></label><button class="pb" data-do="mplay" data-id="${t.id}" data-k="mt${t.id}" aria-label="Play ${esc(t.title)}" ${t.missing?'disabled':''}>${ico(now?.id==t.id&&!A.paused?'pause':'play')}</button><span class="thumb">${art(t)}</span><div class="tt"><b>${esc(t.title)}</b><span class="soft">${t.missing?'<span class="warn">File not found</span>':t.artist?`<a href="#/soundtracks/artist/${encodeURIComponent(t.artist)}">${esc(t.artist)}</a>`:'Artist unknown'}</span></div><span class="tg soft">${g?`<a href="#/soundtracks/game/${g.id}">${esc(g.title)}</a>`:esc(t.album||'No game yet')}</span><span class="num soft">${clock(t.seconds)||'<span title="Length unknown">--:--</span>'}</span>${list?`<span class="mv"><button class="x" data-do="mup" data-id="${t.id}" data-k="mu${t.id}" aria-label="Move ${esc(t.title)} up" ${n?'':'disabled'}>&uarr;</button><button class="x" data-do="mdown" data-id="${t.id}" data-k="md${t.id}" aria-label="Move ${esc(t.title)} down" ${n<l.length-1?'':'disabled'}>&darr;</button></span>`:''}<button class="x" data-do="medit" data-id="${t.id}" data-k="me${t.id}" aria-label="Edit ${esc(t.title)}">Edit</button></div>`}).join('')}</div>${l.length>limit?'<div class="more"></div>':''}`;
}
const total=l=>{const s=sum(l,t=>t.seconds);return n1(l.length,'track')+(s>=60?', '+hours(s):'')};
const box=(href,name,l,pic)=>`<a class="tile" href="${href}"><div class="fan">${pic||[...new Map(l.map(t=>[t.artOk==1?t.art:t.game||'-',t])).values()].slice(0,4).map(art).join('')||'<span class="none soft">No tracks yet.</span>'}</div><div><b>${esc(name)}</b><span class="soft">${total(l)}</span></div></a>`;
function groups(l,key){const m=new Map();for(const t of l){const k=key(t);if(k)m.has(k)?m.get(k).push(t):m.set(k,[t])}return m}
const games0=()=>[...groups(all(),t=>byId(t.game)?.id)].sort((a,b)=>T(byId(a[0]),byId(b[0]))),artists=()=>[...groups(all(),t=>t.artist)].sort((a,b)=>abc.compare(a[0],b[0]));
function results(){
  const r=route(),view=r.id||'tracks';
  if(view=='tracks'||q.trim()){const l=all().filter(t=>!q.trim()||found(t)).sort(byName);return l.length?table(l):`<p class="soft">Nothing here matches “${esc(q)}”.</p>`}
  if(view=='games'){const g=games0(),none=all().filter(t=>!byId(t.game));return`${g.length?`<div class="tiles">${g.map(([id,l])=>box('#/soundtracks/game/'+id,byId(id).title,l)).join('')}</div>`:'<p class="soft">No soundtrack is tied to a game yet. Select some tracks and press Choose a game.</p>'}${none.length?`<section class="stack" style="margin-top:28px"><h2>Without a game</h2>${table(none.sort(order))}</section>`:''}`}
  if(view=='artists'){const a=artists();return a.length?`<div class="tiles">${a.map(([n,l])=>box('#/soundtracks/artist/'+encodeURIComponent(n),n,l)).join('')}</div>`:'<p class="soft">None of these files say who made them.</p>'}
  return lists().length?`<div class="tiles">${lists().map(p=>box('#/soundtracks/playlist/'+p.id,p.name,p.tracks.map(byT).filter(Boolean))).join('')}</div>`:'<p class="soft">No playlists yet. Make one, then select tracks and press Add to playlist.</p>';
}
function page(){
  const d=data(),r=route(),view=r.id||'tracks';
  if(!d)return`<div class="head"><div><h1>Soundtracks</h1><p>Opening your music...</p></div></div><div class="ghosts" aria-hidden="true"><i></i><i></i><i></i></div>`;
  setTimeout(()=>{tools();vet()},0);
  for(const id of picked)if(!byT(id))picked.delete(id);
  if(['game','artist','playlist'].includes(view))return one(view,r.id2);
  if(!d.tracks.length&&!d.folders.length&&!d.playlists.length)return`<section class="empty"><h1>Your soundtracks</h1><p>Point me at music files you have, and play them here while you browse. I read them where they are: nothing is copied, changed or downloaded.</p><div class="set"><button class="btn go big" data-do="mfolder" data-k="mfolder">Add a folder</button><button class="btn big" data-do="mfiles" data-k="mfiles">Add files</button></div><p style="font-size:16px">MP3, M4A, FLAC, Ogg, Opus and WAV all work. A folder or album named exactly like one of your games is tied to it by itself.</p></section>`;
  const gone=d.tracks.filter(t=>t.missing).length;
  return`<div class="head"><div><h1>Soundtracks</h1><p>${total(d.tracks)}. Played from where they are on this PC.</p></div>${view=='playlists'?'<button class="btn go" data-do="mnewlist" data-k="mnewlist">New playlist</button>':`<button class="btn" data-do="mfiles" data-k="mfiles">Add files</button><button class="btn go" data-do="mfolder" data-k="mfolder">Add a folder</button>`}</div>
  <div class="filters"><span class="seg" role="group" aria-label="Browse by">${[['tracks','Tracks'],['games','Games'],['artists','Artists'],['playlists','Playlists']].map(([k,t])=>`<a href="#/soundtracks${k=='tracks'?'':'/'+k}" data-k="mv${k}"${k==view?' aria-current="true"':''}>${t}</a>`).join('')}</span><input id="mq" data-k="mq" type="search" value="${esc(q)}" placeholder="Search tracks, artists, games" aria-label="Search your soundtracks" autocomplete="off">${view=='tracks'&&d.tracks.length?'<span class="end"><button class="btn go" data-do="mall" data-k="mall">Play all</button><button class="btn" data-do="mmix" data-k="mmix">Shuffle all</button></span>':''}</div>
  <section id="tracks" aria-label="Soundtracks">${results()}</section>
  <section class="panel stack"><div class="head"><div><h2>Music folders</h2><p>I look in these when the library opens.</p></div><button class="btn" data-do="mscan" data-k="mscan" ${S.busy?'disabled':''}>Look again</button>${gone?`<button class="btn" data-do="mgone" data-k="mgone">Remove ${n1(gone,'missing track')}</button>`:''}</div><ul class="links">${d.folders.map((f,n)=>`<li><span>${esc(f.path)}${f.missing?'<small class="warn">Not found right now. Its tracks come back when it does.</small>':''}</span><button class="x" data-do="munfolder" data-i="${n}" aria-label="Remove ${esc(f.path)}">Remove</button></li>`).join('')||'<li><span class="soft">No folders yet.</span></li>'}</ul></section>`;
}
function one(kind,id){
  let name='',sub='',l=[],pic='',btn='';
  if(kind=='game'){const g=byId(id);if(g){name=g.title;l=all().filter(t=>t.game==id).sort(order);pic=cover(g);btn=`<a class="btn big" href="#/game/${g.id}">Game page</a>`}}
  else if(kind=='artist'){name=id;l=all().filter(t=>t.artist==id).sort(order);pic=l[0]?art(l[0]):''}
  else{const p=lists().find(x=>x.id==id);if(p){name=p.name;l=p.tracks.map(byT).filter(Boolean);pic=l[0]?art(l[0]):'';btn=`<button class="btn big" data-do="mrename" data-id="${p.id}">Rename</button><button class="btn big" data-do="mdroplist" data-id="${p.id}">Delete</button>`}}
  if(!name||!l.length&&kind=='artist')return`<section class="empty"><h1>That isn't here any more</h1><a class="btn go" href="#/soundtracks">All soundtracks</a></section>`;
  return`<section class="top album">${pic||`<span class="disc">${NOTE}</span>`}<div class="say"><p class="soft">${{game:'Soundtrack',artist:'Artist',playlist:'Playlist'}[kind]}</p><h1>${esc(name)}</h1><p class="soft">${total(l)}</p><div class="set">${l.length?'<button class="btn big go" data-do="mall" data-k="mall">Play</button><button class="btn big" data-do="mmix" data-k="mmix">Shuffle</button>':''}${btn}</div></div></section>
  <section id="tracks" aria-label="Tracks">${l.length?table(l,kind=='playlist'):`<p class="soft">${kind=='playlist'?'Empty so far. In <a class="link" href="#/soundtracks">Tracks</a>, select some and press Add to playlist.':'No tracks are tied to this game yet. In <a class="link" href="#/soundtracks">Tracks</a>, select some and press Choose a game.'}</p>`}</section>`;
}
/// What can be done with the ticked tracks.
function tools(){
  const e=$('#picked');if(!e)return;const on=route().page=='soundtracks'&&picked.size;e.hidden=!on;if(!on)return;const list=route().id=='playlist';
  e.innerHTML=`<b>${n1(picked.size,'track')} selected</b><button class="btn go" data-do="mtolist">Add to playlist</button><button class="btn" data-do="mgame">Choose a game</button>${list?'<button class="btn" data-do="mcut">Take out of this playlist</button>':'<button class="btn" data-do="mdrop">Remove from library</button>'}<button class="btn" data-do="meach">${picked.size>=listed.length?'Select none':'Select all'}</button><button class="x" data-do="mnone" aria-label="Clear the selection">&times;</button>`;
}
/// On a game's own page.
function panel(g){const l=(S.tracks?all():[]).filter(t=>t.game==g.id).sort(order);return l.length?`<section class="panel stack"><div class="head"><h2>Soundtrack</h2><a class="link" href="#/soundtracks/game/${g.id}">${total(l)}</a></div><ol class="few">${l.slice(0,5).map(t=>`<li data-track="${t.id}"><button class="pb" data-do="mplay" data-id="${t.id}" data-game="${g.id}" aria-label="Play ${esc(t.title)}" ${t.missing?'disabled':''}>${ico(now?.id==t.id&&!A.paused?'pause':'play')}</button><span>${esc(t.title)}</span><span class="num soft">${clock(t.seconds)}</span></li>`).join('')}</ol></section>`:''}

// Pictures inside music files get the same check as pictures chosen by hand, on this PC, before they are shown.
let vetting=false;const refused=new Set();
async function vet(){
  if(vetting||sample)return;vetting=true;
  try{
    for(;;){
      const t=route().page=='soundtracks'&&all().find(x=>x.art&&!x.artOk&&!x.missing&&!refused.has(x.art));if(!t)break;
      let ok=false;
      try{const r=await fetch('/albumart/'+t.art);if(!r.ok)throw 0;const b=await createImageBitmap(await r.blob()),k=Math.min(1,640/Math.max(b.width,b.height)),c=document.createElement('canvas');c.width=Math.max(1,b.width*k|0);c.height=Math.max(1,b.height*k|0);c.getContext('2d').drawImage(b,0,0,c.width,c.height);b.close();
        try{ok=!adult(await scores(c))}catch{break} // the check can't run: show nothing, and try again another time
      }catch{ok=false}
      refused.add(t.art);const key=t.art;all().forEach(x=>{if(x.art==key)x.artOk=ok?1:2});await api('albumok',{key,ok});
    }
  }finally{vetting=false}
}

const sel=()=>[...picked],done=()=>{picked.clear();tools()};
const listForm=(tracks,after)=>pop('New playlist',field('name','Name','','required maxlength="60"'),'Create',async f=>{const r=await api('playlistnew',{name:f.name,tracks});if(r&&after)after();return r});
const move=async(id,d)=>{const k=listed.indexOf(id),to=d<0?listed[k-1]:listed[k+2]||'';await api('playlistmove',{id:route().id2,track:id,before:to})};
async function added(name,body){const n=S.tracks;if(!await api(name,body))return;await quiet();const k=S.tracks-n;if(S.busy)return;say(k>0?`${n1(k,'track')} added.`:'No new music was found there.')}
return{page,panel,stop,pause:()=>A.pause(),after:marks,playing:()=>now&&!A.paused,
  leave:()=>{if(route().page!='soundtracks'){q='';picked.clear()}tools()},
  acts:{
    mfolder:()=>real()&&added('musicfolder'),mfiles:()=>real()&&added('musicfiles'),mscan:async()=>{const n=S.tracks;if(!await api('musicscan'))return;await quiet();say(S.tracks>n?`${n1(S.tracks-n,'track')} added.`:'Everything is up to date.')},
    munfolder:b=>{const f=data().folders[+b.dataset.i];pop('Remove this folder?',`<p>${esc(f.path)}</p><p>Its tracks leave the library. The files stay where they are, and playlists remember them in case you add the folder again.</p>`,'Remove',()=>api('musicunfolder',{path:f.path}))},
    mgone:()=>{const l=all().filter(t=>t.missing).map(t=>t.id);pop(`Remove ${n1(l.length,'missing track')}?`,'<p>They leave the library and your playlists. If a drive is only unplugged, connect it instead.</p>','Remove',()=>api('musicdrop',{tracks:l}))},
    mplay:b=>{if(now?.id==b.dataset.id)return toggle();const g=b.dataset.game;start(g?all().filter(t=>t.game==g).sort(order).map(t=>t.id):listed,b.dataset.id)},
    mall:()=>{const s=P.shuffle;P.shuffle=false;start(listed);if(s)keep()},mmix:()=>{P.shuffle=true;keep();start(listed)},
    ptoggle:toggle,pnext:()=>step(1),pprev:()=>step(-1),pstop:stop,pmute:()=>{A.muted=!A.muted;if(!A.muted&&!P.vol){P.vol=.5;A.volume=.5;keep()}bar()},
    pshuffle:()=>{P.shuffle=!P.shuffle;way=P.shuffle?mix(queue,now?.id):[...queue];i=way.indexOf(now?.id);keep();bar()},prepeat:()=>{P.repeat={off:'all',all:'one',one:'off'}[P.repeat];keep();bar()},
    mnone:()=>{done();draw(true)},meach:()=>{if(picked.size>=listed.length)picked.clear();else listed.forEach(x=>picked.add(x));draw(true)},
    mgame:()=>COMPARE.choose('Which game is it from?','',async game=>{if(await api('trackset',{tracks:sel(),game})){done();draw(true);say(game?'Tied to '+byId(game).title+'.':'No longer tied to a game.')}},'No game'),
    mdrop:()=>pop(`Remove ${n1(picked.size,'track')} from the library?`,'<p>The files stay where they are. They also leave every playlist here.</p>','Remove',async()=>{const l=sel();if(now&&l.includes(now.id))stop();const r=await api('musicdrop',{tracks:l});if(r)done();return r}),
    mcut:async()=>{if(await api('playlistcut',{id:route().id2,tracks:sel()})){done();draw(true)}},
    mtolist:()=>{const l=lists();if(!l.length)return listForm(sel(),done);pop('Add to playlist',`<label class="f">Playlist<select name="id">${l.map(p=>opt(p.id,p.name)).join('')}${opt('+','A new playlist')}</select></label>`,'Add',async f=>{if(f.id=='+'){setTimeout(()=>listForm(sel(),()=>{done();draw(true)}),0);return true}const r=await api('playlistadd',{id:f.id,tracks:sel()});if(r){done();setTimeout(()=>{draw(true);say('Added to '+l.find(p=>p.id==f.id).name+'.')},80)}return r})},
    mnewlist:()=>real()&&listForm([],()=>{}),mrename:b=>{const p=lists().find(x=>x.id==b.dataset.id);pop('Rename playlist',field('name','Name',p.name,'required maxlength="60"'),'Rename',f=>api('playlistname',{id:p.id,name:f.name}))},
    mdroplist:b=>{const p=lists().find(x=>x.id==b.dataset.id);pop(`Delete “${p.name}”?`,'<p>Only the playlist goes. Its tracks stay.</p>','Delete',async()=>{const r=await api('playlistdrop',{id:p.id});if(r)location.replace('#/soundtracks/playlists');return r})},
    mup:b=>move(b.dataset.id,-1),mdown:b=>move(b.dataset.id,1),
    medit:b=>{const t=byT(b.dataset.id);pop('Edit track',field('title','Title',t.title,'required maxlength="200"')+field('artist','Artist or composer',t.artist,'maxlength="200"')+field('album','Album',t.album,'maxlength="200"')+`<label class="f">Game<select name="game">${opt('','No game',t.game)}${visible().sort(T).map(g=>opt(g.id,`${g.title} (${sysOf(g)[0]})`,t.game)).join('')}</select></label><p class="soft">This only changes what the library shows. The file itself is never touched.<br>${esc(t.path)}</p>`,'Save',f=>api('trackset',{tracks:[t.id],...f}))},
  }};
})();
