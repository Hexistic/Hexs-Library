'use strict';
// The Game Store: free games whose makers let them be shared, and getting them into the library.
const STORE=(()=>{
const KIND={open:'Open source',public:'Public domain',free:'Free to share',permit:'Shared with permission',page:'On its own page',info:'Information only'};
const MEAN={open:'Its licence lets anyone copy and share it, and its code is public.',public:'Its makers gave up their rights to it, so anyone may share it.',free:'Its licence lets anyone copy and share it, with a few conditions.',permit:'Its owners let this source offer it for free. It isn\'t free to be shared elsewhere.',page:'You get it from its own page. The store can\'t fetch it for you.'};
const SHOW={get:'Can be downloaded',page:KIND.page,open:KIND.open,free:KIND.free,public:KIND.public,permit:KIND.permit,demo:'Demos',mine:'In my library',info:KIND.info,all:'Everything'},ORDERS={new:'Newest here',title:'Title',year:'Release date',dev:'Developer',pop:'Most downloaded'},FRESH={show:'get',sys:'',genre:'',src:'',year:''};
let f=Object.assign({...FRESH,sort:'new'},store_()),q='',G={},want='',last='';
function store_(){try{return JSON.parse(localStorage['hex-store']||'null')}catch{return null}}
const keep=()=>{try{localStorage['hex-store']=JSON.stringify(f)}catch{}};

// ---------- the catalogue ----------
// The app answers at once with what it has. While sources are still being read, it is asked now and then whether there is more.
let D=null,R=null,seen=0,going=false,timer=0;
const here=()=>['store','storegame','sources','foryou'].includes(route().page),redraw=()=>{if(here())typing()||$('dialog[open]')?dirty=true:draw(true)};
async function load(){
  if(going)return;going=true;
  const r=await ask('store');going=false;seen=Date.now();
  if(r){if(D&&r.v!=D.v)for(const k in G)G[k].when=0;D=r;redraw()}else if(!D){D={list:[],sources:[],busy:0,bad:1};redraw()}
  if(r?.busy)watch();
}
function watch(){
  clearTimeout(timer);
  timer=setTimeout(async()=>{
    const r=await ask('sources');if(!r)return;
    const was=R?.v;R=r;
    if(D&&r.v!=D.v)load();else if(r.v!=was&&route().page=='sources')redraw();
    if(r.list.some(s=>s.busy))watch();
  },1500);
}
const all=()=>{if(!D||D.bad&&Date.now()-seen>3e4||Date.now()-seen>9e5)load();return D};
const mine=(id,same)=>S.games.find(g=>g.from&&(g.from==id||same?.includes(g.from)));
const words=g=>g.words??=plain([g.title,g.dev,g.genre,sysOf(g)[0],sysLong(g.sys)].join(' '));
const named=g=>{const w=plain(q).split(/\s+/).filter(Boolean),t=words(g);return w.every(x=>t.includes(x))};
const list_=l=>l.length>1?l.slice(0,-1).join(', ')+' and '+l[l.length-1]:l[0]||'';
const srcName=id=>D?.sources.find(s=>s.id==id)?.name||'';

const art=g=>g.pic?`<span class="case box" data-stp="${esc(g.id)}"><img src="/store/${g.pic}" alt="" loading="lazy"></span>`:noArt(g);
document.addEventListener('error',e=>{const b=e.target.closest?.('[data-stp]');if(!b)return;const g=D?.list.find(x=>x.id==b.dataset.stp)||G[b.dataset.stp];if(g?.title)b.outerHTML=noArt(g)},true);

const tile=g=>`<article class="card${g.kind=='info'?' off':''}"><a href="#/storegame/${encodeURIComponent(g.id)}" data-k="st${esc(g.id)}">${KIT.frame(art(g),g.sys,{glow:g.pic?'/store/'+g.pic:''})}<span class="cap"><b>${esc(g.title)}</b><span class="soft">${esc([sysOf(g)[0],g.date.slice(0,4)].filter(Boolean).join(', '))}</span><span class="soft tag ${g.kind}">${mine(g.id,g.same)?'In your library':g.kind=='page'||g.kind=='info'?KIND[g.kind]:'Download, '+KIND[g.kind].toLowerCase()}</span><span class="soft from">${esc(srcName(g.src))}${g.at?' and '+n1(g.at.length,'other'):''}${f.sort=='pop'&&g.pop?`, ${n1(g.pop,'download')}`:''}</span></span></a></article>`;
const shown=g=>f.show=='all'||(f.show=='get'?g.kind!='info'&&g.kind!='page':f.show=='demo'?g.demo:f.show=='mine'?!!mine(g.id,g.same):g.kind==f.show);
const fits=g=>(!f.sys||g.sys==f.sys)&&(!f.genre||g.genre==f.genre)&&(!f.src||g.src==f.src||!!g.at?.includes(f.src))&&(!f.year||(f.year=='none'?!g.date:g.date.startsWith(f.year)))&&(!q||named(g));
function page(){
  const d=all();
  const now=[q,...Object.values(f)].join('|');if(now!=last){last=now;limit=120}
  const head=`<div class="head"><div><h1>Game Store</h1><p>Free games for your consoles, gathered from the people who make them and the communities that look after them. A game is only offered for download when its own licence or its owner allows it.</p></div><div class="set"><button class="btn" data-do="strefresh" data-k="stref"${d?.busy?' disabled':''}>${d?.busy?'Refreshing...':'Refresh'}</button><a class="btn" href="#/sources" data-k="srcs">Sources</a></div></div>`;
  if(!d)return head+`<div class="ghosts" aria-label="Loading"><i></i><i></i><i></i></div>`;
  if(!d.list.length&&d.busy)return head+`<p class="soft" role="status">Reading the sources for the first time. This takes about half a minute.</p><div class="ghosts" aria-label="Loading"><i></i><i></i><i></i></div>`;
  for(const k of['src','sys','genre','year'])if(f[k]&&!d.busy&&!d.list.some(g=>k=='src'?g.src==f.src||g.at?.includes(f.src):k=='year'?f.year=='none'||g.date.startsWith(f.year):g[k]==f[k]))f[k]='';
  const some=d.list.filter(fits),l=some.filter(shown).sort({new:(a,b)=>b.added.localeCompare(a.added)||(b.date||'0').localeCompare(a.date||'0')||T(a,b),title:T,year:(a,b)=>(b.date||'0').localeCompare(a.date||'0')||T(a,b),dev:(a,b)=>!a.dev-!b.dev||abc.compare(a.dev,b.dev)||T(a,b),pop:(a,b)=>b.pop-a.pop||T(a,b)}[f.sort]||T);
  const con=ORDER.filter(k=>d.list.some(g=>g.sys==k)),gen=[...new Set(d.list.map(g=>g.genre).filter(Boolean))].sort(abc.compare),years=[...new Set(d.list.map(g=>g.date.slice(0,4)).filter(Boolean))].sort().reverse();
  const own=f.show=='get'?some.filter(g=>g.kind=='page').length:0,info=f.show=='get'?some.filter(g=>g.kind=='info').length:0,more=[own?`<button class="link" data-do="stshow" data-v="page">${n1(own,'more','more')} on ${own==1?'its':'their'} own page</button>`:'',info?`<button class="link" data-do="stshow" data-v="info">${n1(info,'more','more')} for information only</button>`:''].filter(Boolean).join(', ');
  const pick=(k,label,o)=>`<select data-st="${k}" data-k="st-${k}" aria-label="${label}" class="${f[k]&&k!='sort'&&f[k]!='get'?'on':''}">${o.map(x=>opt(x[0],x[1],f[k])).join('')}</select>`,any=q||Object.keys(FRESH).some(k=>f[k]!=FRESH[k]);
  return head+`<div class="filters store"><input type="search" id="stq" data-k="stq" value="${esc(q)}" placeholder="Title, developer, genre or console" aria-label="Search the store" autocomplete="off">${pick('show','Show',Object.entries(SHOW))}${pick('sys','Console',[['','Any console'],...con.map(k=>[k,sysLong(k)])])}${pick('genre','Genre',[['','Any genre'],...gen.map(x=>[x,x])])}${pick('year','Release year',[['','Any year'],...years.map(x=>[x,x]),['none','Year unknown']])}${pick('src','Source',[['','Any source'],...d.sources.map(s=>[s.id,s.name])])}<span class="end">${pick('sort','Sort by',Object.entries(ORDERS).map(o=>[o[0],'Sort: '+o[1].toLowerCase()]))}</span></div>
  ${f.sort=='pop'?`<p class="soft">These are the download counts that ${esc(list_(d.sources.filter(s=>['osc','hbas','mojon'].includes(s.id)).map(s=>s.name))||'the sources')} publish. Each counts in its own way, and the other sources don't say, so their games come last.</p>`:''}
  <p class="soft count" role="status">${n1(l.length,'game')}${more?`, and ${more}`:''}${any?`. <button class="link" data-do="stclear">Clear filters</button>`:''}${d.busy?` <span class="busybar"><i>Reading ${n1(d.busy,'source')} for new games...</i></span>`:''}</p>
  ${l.length?`<section class="grid" aria-label="Games">${l.slice(0,limit).map(tile).join('')}</section>${l.length>limit?`<div class="more"></div><button class="btn" data-do="stmore" data-k="stmore">Show more (${(l.length-limit).toLocaleString()} left)</button>`:''}`:`<section class="empty"><h2>${!d.sources.length?'Every source is switched off.':d.bad||!d.list.length?'The store has no games to show right now.':f.show=='mine'&&!q?'Nothing from the store is in your library yet.':'No games match these filters.'}</h2>${!d.sources.length||!d.list.length?'<a class="btn go" href="#/sources">Look at the sources</a>':`<button class="btn" data-do="stclear">Clear filters</button>`}</section>`}
  <p class="soft small">Each game names where it comes from and links to it. Games for the 3DS and DS include data from <button class="link" data-do="help" data-site="source" data-url="https://db.universal-team.net">Universal-DB</button>.</p>`;
}

// ---------- the sources ----------
const siteLink=(u,t)=>`<button class="link" data-do="help" data-site="source" data-url="${esc(u)}">${esc(t)}</button>`;
function standing(s){
  if(!s.on)return['Switched off',''];
  if(s.busy)return['Reading its list now','new'];
  if(s.error)return[s.at?'Not answering, so its earlier list is shown':'Not answering','bad'];
  return s.at?['Connected','good']:['Not read yet',''];
}
function sources(){
  if(!R&&!going){going=true;ask('sources').then(r=>{going=false;R=r||{list:[],bad:1};if(R.list.some(s=>s.busy))watch();redraw()})}
  const head=`<div class="head"><div><h1>Sources</h1><p>Where the Game Store gets its games. Each one is read once a week by itself, and one that can't be reached never holds up the others.</p></div><a class="btn" href="#/store">Back to the store</a></div>`;
  if(!R)return head+`<div class="ghosts" aria-label="Loading"><i></i><i></i></div>`;
  const on=R.list.filter(s=>s.on),sum=k=>on.reduce((n,s)=>n+s[k],0);
  return head+`<div class="set"><p class="soft count">${n1(on.length,'source')} switched on, with ${n1(sum('get'),'download')} and ${n1(sum('page'),'game')} on their own page. A few games are at more than one, and the store shows those once.</p></div>
  <div class="srcs">${R.list.map(s=>{const[t,k]=standing(s);return`<section class="panel src${s.on?'':' off'}"><div class="say"><h2>${esc(s.name)}</h2><p class="standing ${k}">${t}</p><p>${esc(s.about)}</p><p class="soft">${esc(s.rule)}</p>${s.error&&s.on?`<p class="hint">${esc(s.error)}</p>`:''}</div>
  <dl><dt>Website</dt><dd>${siteLink(s.site,s.site.replace(/^https?:\/\/(www\.)?/,'').replace(/\/$/,''))}</dd><dt>Consoles</dt><dd>${s.systems.map(x=>sysOf({sys:x})[0]).map(esc).join(', ')}</dd><dt>Games</dt><dd>${s.at?`${s.count.toLocaleString()} listed${s.get?`, ${s.get.toLocaleString()} to download`:''}${s.page?`, ${s.page.toLocaleString()} on their own page`:''}`:'Unknown until it is read'}</dd><dt>Last updated</dt><dd>${s.at?new Date(s.at).toLocaleString(undefined,{day:'numeric',month:'long',year:'numeric',hour:'numeric',minute:'2-digit'}):'Never'}</dd></dl>
  <div class="set"><label class="check"><input type="checkbox" data-src="${s.id}" data-k="src${s.id}" ${s.on?'checked':''}> Use this source</label>${s.on?`<button class="btn" data-do="srcread" data-id="${s.id}" data-k="srcr${s.id}" ${s.busy?'disabled':''}>Update now</button>`:''}</div></section>`}).join('')}</div>`;
}
// ---------- one game ----------
function plays(g){
  const have=S.emus.filter(e=>e.plays.includes(g.sys)&&!e.missing),rows=(CENTER.one('mgba'),['mgba','melonds','dolphin','azahar','cemu','ppsspp','mesen','snes9x','rmg','ares','duckstation','pcsx2','flycast','stella','scummvm'].map(CENTER.one).filter(e=>e&&e.plays.includes(g.sys))),bad=e=>g.bad&&(e.kind||e.id)==g.bad,good=e=>g.good&&(e.kind||e.id)==g.good;
  const word=e=>good(e)?'Tried here, and it runs':bad(e)?'Tried here, and it stops working':'Plays this console';
  return{ok:have.some(e=>!bad(e)),first:rows.find(good)||rows.find(e=>!bad(e)),html:`<section class="panel stack"><h2>What plays it</h2><table class="cons">${rows.map(e=>`<tr><td><a class="link" href="#/emulator/${e.id}">${esc(e.name)}</a></td><td class="${bad(e)?'warn':'soft'}">${word(e)}</td><td class="soft num">${have.some(x=>x.kind==e.id)?'On this PC':''}</td></tr>`).join('')}${have.filter(x=>x.kind=='retroarch'||x.kind=='custom').map(e=>`<tr><td>${esc(e.name)}</td><td class="soft">Plays this console</td><td class="soft num">On this PC</td></tr>`).join('')}</table>${g.core?`<p class="soft">This one runs in RetroArch with its “${esc(g.core)}” core. The Emulator Center can get that for you.</p>`:rows.some(e=>good(e)||bad(e))?'':'<p class="soft">These play the console. This game in particular hasn\'t been tried here.</p>'}</section>`};
}
function one(id){
  try{id=decodeURIComponent(id)}catch{}
  const g=G[id];
  if(!g||Date.now()-g.when>36e5){if(want!=id){want=id;ask('storegame',{id}).then(r=>{want='';G[id]=r?{...r,when:Date.now()}:{gone:1,when:Date.now()-3594e3};if(route().page=='storegame')draw(true)})}if(!g)return`<div class="ghosts" aria-label="Loading"><i></i><i></i></div>`}
  if(g.gone)return`<section class="empty"><h1>That game can't be shown right now</h1><p>It may have left the store, or its source can't be reached.</p><a class="btn go" href="#/store">Back to the store</a></section>`;
  const get=g.kind!='info'&&g.kind!='page',own=mine(id,g.same),j=DOWNLOADS.of('game',id),p=plays(g),d=(a,b)=>`<dt>${a}</dt><dd>${b||'<span class="soft">Unknown</span>'}</dd>`,some=(a,b)=>b?d(a,b):'',src=(u,t)=>u?`<button class="link" data-do="help" data-site="source" data-url="${esc(u)}">${esc(t)}</button>`:'',card={...g,pic:g.pics[0]};
  return`<section class="top">${art(card)}<div class="say"><p class="soft">${esc([g.sysName,g.demo?'Demo':''].filter(Boolean).join(', '))}</p><h1>${esc(g.title)}</h1><p class="standing ${get?'good':''}">${g.kind=='permit'?esc(g.license):KIND[g.kind]+(g.license?', '+esc(g.license):'')}</p>
  ${g.kind=='info'?`<p class="hint">No download here. ${esc(g.why)}</p>`:g.kind=='page'?`<p class="hint">${esc(g.why)}</p>`:g.trouble?`<p class="hint">${esc(g.trouble)}</p>`:''}${j?DOWNLOADS.strip(j):''}
  <div class="set">${own?`${playBtn(own,1)}<a class="btn big" href="#/game/${own.id}">See it in your library</a>`:j&&j.state!='failed'?'<a class="btn big" href="#/downloads">Downloading</a>':get?`<button class="btn big go" data-do="stget" data-id="${esc(id)}" data-k="stget">Download</button>`:''}${!get&&(g.site||g.page)?`<button class="btn big${own?'':' go'}" data-do="help" data-site="source" data-url="${esc(g.kind=='page'?g.page:g.site||g.page)}">Open its page</button>`:''}${own||j&&j.state!='failed'?'':WISHLIST.button(g.title,g.sys)}</div>
  ${g.kind=='page'&&!own?'<p class="soft">Save the game in one of your game folders, and it joins your library with the next look.</p>':''}${!own&&g.kind!='info'&&!p.ok&&p.first?`<p class="soft">You need an emulator for it. <a class="link" href="#/emulator/${p.first.id}">Get ${esc(p.first.name)}</a> first, or after.</p>`:''}</div></section>
  <div class="game"><div><section class="panel stack"><h2>About</h2>${g.desc?`<p class="desc">${esc(g.desc)}</p>`:'<p class="soft">Its makers haven\'t written a description.</p>'}</section>
  ${g.pics.length?`<section class="stack"><h2>Screenshots</h2><div class="shots">${g.pics.map((x,i)=>`<img src="/store/${x}" alt="Screenshot ${i+1} of ${esc(g.title)}" loading="lazy">`).join('')}</div></section>`:''}${p.html}</div>
  <div><section class="panel stack"><h2>Details</h2><dl>${d('Console',esc(g.sysName))}${d('Released',g.date&&when(g.date))}${d('Developer',esc(g.dev))}${some('Publisher',esc(g.pub))}${d('Genre',esc(g.genre))}${g.file?`${d('File',esc(g.file.file))}${d('Size',g.file.size?DOWNLOADS.bytes(g.file.size):'')}${some('Version',esc(g.file.version))}`:''}${g.pop?d('Downloaded',n1(g.pop,'time')+` <span class="soft">at ${esc(g.source)}</span>`):''}${d('Licence',esc(g.license)+(MEAN[g.kind]?`<br><span class="soft">${MEAN[g.kind]}</span>`:''))}${d('Source',src(g.page,g.source))}${get&&g.link?d('Download',src(g.link,g.link.split('/')[2])):''}${g.also?d('Also at',g.also.map(x=>src(x.page,x.source)).join(', ')):''}${some('Website',src(g.site,g.site.replace(/^https?:\/\/(www\.)?/,'').split('/')[0]))}${g.code&&g.code!=g.page?some('Code',src(g.code,g.code.replace(/^https?:\/\/(www\.)?/,'').split('/')[0])):''}${g.kind!='info'?d('Needs',p.first?`An emulator for ${esc(g.sysName)}`:''):''}</dl></section></div></div>`;
}

async function getForm(id){
  const g=await ask('storegame',{id});if(!g)return;G[id]={...g,when:Date.now()};
  if(!g.file)return say(g.trouble||'The file can\'t be reached right now.');
  const p=plays(g),d=(a,b)=>b?`<dt>${a}</dt><dd>${b}</dd>`:'';
  pop('Get '+g.title,`<dl>${d('From',esc(g.file.host)+` <span class="soft">${esc(g.source)}</span>`)}${d('File',esc(g.file.file)+(g.file.size?', '+DOWNLOADS.bytes(g.file.size):''))}${d('Licence',esc(g.license)+(g.kind=='permit'?'':', '+KIND[g.kind].toLowerCase()))}${d('Goes in',esc(g.to)+` <button type="button" class="link" data-do="stplace" data-id="${esc(id)}">Change</button>`)}${d('Checks',(g.file.proof?'Compared with the checksum published with it. ':'No checksum is published for it. ')+`I make sure it really is a ${esc(g.sysName)} game, and ${GUARD} scans it when that is available.`)}</dl><p class="soft">It is added to your library with its picture and details. Nothing is started until you press Play.</p>${g.agree?`<label class="check"><input type="checkbox" name="agree" required> ${esc(g.agree)}</label>`:''}${p.ok?'':`<p class="hint">You don't have an emulator that plays it yet.${p.first?` Afterwards, get ${esc(p.first.name)} from the Emulator Center.`:''}</p>`}`,'Download',async x=>{sample=false;const r=await api('storeget',{id,agree:!!x.agree});if(r)DOWNLOADS.look();return r});
}
// Said when the store is opened, until the person has gone in or doesn't want to hear it again.
let met=false;
function greet(){
  if(met||S.storeKnown||route().page!='store'||$('dialog[open]'))return;
  const d=$('#dlg');let said=false;
  d.innerHTML=`<form method="dialog"><h2 id="dt">The Game Store is a work in progress</h2><p>You can already use it, but some games may not download or run properly yet, and the list will keep changing.</p><label class="check"><input type="checkbox" name="known"> Don't show me this again</label><div class="end"><button type="button" class="btn" data-go="back">Go back</button><button type="button" class="btn go" data-go="in" autofocus>Enter the store</button></div></form>`;
  const answer=way=>{
    if(said)return;said=true;
    if(d.querySelector('[name=known]').checked){S.storeKnown=true;ask('settings',{storeKnown:true})}
    d.onclick=d.onclose=null;if(d.open)d.close();
    if(way=='in'){met=true;draw(true)}else if(route().page=='store'){if(history.length>1)history.back();else location.hash='#/'}
  };
  d.onclick=e=>{if(e.target==d)e.stopPropagation();const b=e.target.closest('[data-go]');if(b){e.stopPropagation();answer(b.dataset.go)}};   // a click beside it is no answer
  d.querySelector('form').onsubmit=e=>e.preventDefault();d.onclose=()=>answer('back');
  d.showModal();
}
const acts={strefresh:async()=>{const r=await ask('sourceread',{id:'*'});if(r){R=r;if(!r.list.some(s=>s.busy))say('Everything was read a moment ago.');seen=0;watch();load()}},stget:b=>getForm(b.dataset.id),stplace:async b=>{const r=await ask('setplace',{what:'games'});if(r)getForm(b.dataset.id)},stclear:()=>{f={...f,...FRESH};q='';keep();draw(true)},stshow:b=>{f.show=b.dataset.v;keep();draw(true)},stmore:()=>{limit+=120;draw(true)},srcread:async b=>{const r=await ask('sourceread',{id:b.dataset.id});if(r){R=r;watch();redraw()}}};
document.addEventListener('input',e=>{if(e.target.id=='stq'){q=e.target.value.trim();draw(true);const i=$('#stq');i.setSelectionRange(i.value.length,i.value.length)}});
document.addEventListener('change',async e=>{const s=e.target.dataset.src;if(s){const r=await ask('sourceset',{id:s,on:e.target.checked});if(r){R=r;seen=0;draw(true);if(r.list.some(x=>x.busy))watch()}return}const k=e.target.dataset.st;if(k){f[k]=e.target.value;keep();draw(true)}});
return{page,one,sources,acts,greet,data:()=>all(),title:id=>{try{id=decodeURIComponent(id)}catch{}return G[id]?.title}};
})();
