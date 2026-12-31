'use strict';
// The page of one game: a wide background with everything important on it, then sections whose order and presence the person decides.
const CINEMA=(()=>{
// id: name, in the side column at first
const DEF={about:['About'],gallery:['Screenshots and pictures'],trailers:['Trailers'],cast:['Characters'],secrets:['Secrets'],like:['Related games'],aims:['Goals'],review:['Your review'],stuck:['Stuck?'],sessions:['Play sessions'],
  progress:['Your progress',1],notes:['Notes',1],music:['Soundtrack',1],wish:['From the wishlist',1],details:['Details',1],fitting:['Compatibility',1],file:['Game file',1]};
const usual=()=>Object.entries(DEF).map(([id,d])=>({id,on:true,side:!!d[1]}));
const layout=()=>{const l=S.page||[];return l.length?[...l.filter(p=>DEF[p.id]),...usual().filter(p=>!l.some(x=>x.id==p.id))]:usual()};
const link=(u,t)=>`<button class="link" data-do="source" data-url="${esc(u)}">${t}</button>`;

// ---------- what comes from outside, fetched when a page is opened ----------
const kept=new Map(); // game: {snaps, clips, art}
const has=id=>{let k=kept.get(id);if(!k)kept.set(id,k={});return k};
const here2=g=>route().page=='game'&&route().id==g.id;
async function fetchFor(g){
  if(sample)return;const k=has(g.id),a=g.title+'|'+g.artV,c=CAST.article(g)+'|'+g.clips.length+'|'+g.clipsOff.length;
  if(k.a!=a){k.a=a;const r=await ask('gamesnaps',{id:g.id});if(r){k.snaps=r.list;k.off=r.state=='offline';if(here2(g)&&(r.list.length||k.off))soon()}else k.a=''}
  if(k.c!=c){k.c=c;const r=await ask('gameclips',{id:g.id,article:CAST.article(g)});if(r){k.clips=r.list;if(here2(g))soon()}else k.c=''}
}
const soon=()=>{if(!typing()&&!$('dialog[open]'))draw(true);else dirty=true}; // drawn once the person has finished what they are doing

// ---------- pictures ----------
const region=n=>(/\(([^)]*)\)/.exec(n)||['',''])[1];
function pictures(g){
  const k=has(g.id),l=[],own=(kind,cap,v,key)=>{const s=(k.snaps||[]).filter(x=>x.kind==kind);if(s.length)for(const x of s)l.push({src:'/snap/'+x.id,cap:cap+(region(x.name)?', '+region(x.name):''),by:'From the libretro collection',px:1,web:1,key:'snap:'+x.id});else if(v)l.push({src:`/cover/${g.id}-${key}?v=${v}`,cap,by:'From the libretro collection',px:1,key})};
  own('t','Title screen',g.titleShot,'title');own('s','In the game',g.shot,'shot');
  for(const p of g.pics||[])l.push({src:'/museum/mine/'+p.id,cap:p.caption||PIC[p.kind]||'Picture',by:'Added by you',key:'pic:'+p.id,mine:1,id:p.id});
  for(const i of k.art||[])l.push({src:'/museum/img/'+i.img,cap:(i.about||i.file).slice(0,200),by:[i.by,i.license].filter(Boolean).join(', '),page:i.page,web:1,key:'img:'+i.img});
  return l;
}
const PIC={screenshot:'Screenshot',front:'Front cover',back:'Back cover',media:'Cartridge or disc',manual:'Manual',promo:'Promotional art',other:'Picture'};
const address=(g,b)=>b=='shot'?g.shot&&`/cover/${g.id}-shot?v=${g.shot}`:b=='title'?g.titleShot&&`/cover/${g.id}-title?v=${g.titleShot}`:b=='cover'?g.art&&`/cover/${g.id}?v=${g.artV}`:b.startsWith('pic:')?'/museum/mine/'+b.slice(4):b.startsWith('img:')?'/museum/img/'+b.slice(4):b.startsWith('snap:')?'/snap/'+b.slice(5):b.startsWith('clip:')?'/clip/'+b.slice(5):'';
/// The background: the person's choice, or the game's own screenshot, title screen or cover. Never a picture of something else.
const backOf=g=>g.backdrop=='none'?'':g.backdrop&&address(g,g.backdrop)||address(g,'shot')||address(g,'title')||address(g,'cover')||'';

const fits=new Map(); // picture: big enough to fill the screen by itself, or not
const back=g=>{const src=backOf(g);return `<div class="back ${fits.get(src)||''}" aria-hidden="true">${src?`<img class="haze" src="${esc(src)}" alt=""><img class="crisp" src="${esc(src)}" alt="">`:''}</div><div class="shade"></div>`};
function hero(g){
  const names=Object.fromEntries(S.emus.map(e=>[e.id,e.name])),with_=names[g.emu],failed=S.launchNoteGame==g.id&&S.launchNote;
  const cell=(t,v)=>`<div><dt>${t}</dt><dd>${v||'<span class="unknown">Unknown</span>'}</dd></div>`;
  return `<section class="cine" style="--sys:${(SYS[g.sys]||SYS.other)[1]}">${back(g)}
  <button class="btn dress" data-do="pagetune" data-k="pagetune">Customize page</button>
  <div class="front">${cover(g)}<div class="say"><p class="kick">${esc([g.sysName,g.region].filter(Boolean).join(', '))}${g.fav?' <span>Favorite</span>':''}</p><h1>${esc(g.title)}</h1><p class="lede" data-about="${g.id}" data-short="1"></p>
  ${g.lost?FILES.tell(g):g.need?`<p class="hint">${esc(g.need[1])}</p>`:failed?`<p class="hint">${esc(S.launchNote)}</p>`:''}
  <div class="set">${playBtn(g,1)}${with_&&!g.need?`<span class="in">in ${esc(with_)}</span>`:''}<button class="btn big" data-do="fav" data-k="fav">${g.fav?'Remove favorite':'Favorite'}</button><button class="btn big" data-do="collect" data-k="collect">Collections</button></div></div></div>
  <dl class="vital">${cell('Your rating',g.rating?`<b class="num">${g.rating}</b> out of 10`:'Not rated')}${cell('Play time',time(g.seconds)||'None yet')}${cell('Completion',STATUS[g.status])}${cell('Last played',ago(g.last))}${cell('Released',g.date&&when(g.date))}${cell('Developer',esc(g.dev))}${cell('Publisher',esc(g.pub))}${cell('Genre',esc(g.genre))}</dl></section>
  <nav class="also" aria-label="More about this game"><a class="link" href="#/exhibit/${g.id}" data-k="tomuseum">Museum page</a><button class="link" data-do="compare" data-id="${g.id}" data-k="compare">Compare with another game</button><a class="link" href="#/news/${g.id}" data-k="gnews">News about it</a><a class="link" href="#/soundtracks/game/${g.id}" data-k="gmusic">Soundtrack</a>${g.from?`<a class="link" href="#/storegame/${encodeURIComponent(g.from)}" data-k="gstore">Game Store page</a>`:''}</nav>`;
}

// ---------- the sections ----------
let wide={}; // game: all pictures shown
const shot=(p,n)=>`<figure data-drop><button data-do="gsee" data-n="${n}" data-k="gs${n}" aria-label="View: ${esc(p.cap)}">${p.web?MUSEUM.hang(p.src,'<span class="wait"></span>',p.px?'px':''):`<img src="${esc(p.src)}" alt="" class="${p.px?'px':''}">`}</button><figcaption>${esc(p.cap.length>70?p.cap.slice(0,68)+'...':p.cap)}${p.mine?` <button class="link" data-do="gdrop" data-id="${p.id}" aria-label="Remove ${esc(p.cap)}">Remove</button>`:''}</figcaption></figure>`;
const fact=(t,v)=>`<dt>${t}</dt><dd>${v||'<span class="soft">Unknown</span>'}</dd>`;
const MAKE={
  about:g=>`<section class="panel stack"><div class="head"><h2>About</h2><button class="link" data-do="edit" data-k="edit">Edit details</button></div><p class="desc" data-about="${g.id}">${sample?'A sample game.':''}</p><p class="soft" id="wikiby" hidden style="font-size:14px">From <button class="link" data-do="help" data-site="wikipedia">Wikipedia</button>, shared under CC BY-SA.</p></section>`,
  gallery:g=>{const all=pictures(g),k=has(g.id),l=wide[g.id]?all:all.slice(0,6);
    return `<section class="stack" id="gallery"><div class="head"><h2>Screenshots and pictures${all.length?` <span class="soft num">${all.length}</span>`:''}</h2>${sample?'':'<button class="btn" data-do="gadd" data-k="gadd">Add a picture</button>'}</div>${all.length?`<div class="reel">${l.map(shot).join('')}</div>`:`<p class="soft">${sample?'Sample games have no pictures.':!k.snaps&&S.autoArt?'Looking for screenshots...':k.off?'Couldn\'t get online to look for screenshots.':'No verified screenshots of this game were found. You can add your own.'}</p>`}
    <div class="set">${all.length>6?`<button class="btn" data-do="gall" data-k="gall">${wide[g.id]?'Show fewer':`Show all ${all.length}`}</button>`:''}${!sample&&CAST.article(g)&&!k.art?'<button class="btn" data-do="gmore" data-k="gmore">Look for more in its article</button>':''}</div>${k.art?`<p class="soft small">${k.art.length?'Pictures from the article are freely licensed. Some show its makers or a machine rather than the game.':'Its article has no freely licensed pictures.'}</p>`:''}</section>`},
  trailers:g=>{if(sample)return'';const k=has(g.id),l=k.clips;
    return `<section class="stack" id="trailers"><div class="head"><h2>Trailers</h2><button class="btn" data-do="cadd" data-k="cadd">Add a trailer</button></div>${!l?'<p class="soft">Looking for trailers...</p>':l.length?`<div class="clips">${l.map(c=>{const dead=c.state=='gone';return `<article class="clip"><button class="poster" data-do="cplay" data-id="${c.id}" data-k="cl${c.id}" ${dead?'disabled':''} aria-label="Play ${esc(c.title)}"><img src="/clip/${c.id}" alt="">${dead?'':`<i>${PLAY}</i>`}</button><div><b>${esc(c.title)}</b><p class="soft">${dead?'YouTube doesn\'t have this video any more.':`${c.official?'Official channel':'Added by you'}: ${esc(c.by)}${c.state=='alone'?'. Only plays on YouTube itself.':''}`}</p><div class="set">${dead?'':link('https://www.youtube.com/watch?v='+c.id,'Watch on YouTube')}<button class="link" data-do="cdrop" data-id="${c.id}">Remove</button></div></div></article>`}).join('')}</div>`:'<p class="soft">No trailer on an official channel is known for this game. If you find one, add it by its address.</p>'}
    <div class="set">${link('https://www.youtube.com/results?search_query='+encodeURIComponent(g.title+' '+g.sysName.split('/')[0].trim()+' official trailer'),'Search YouTube')}${g.clipsOff.length?'<button class="link" data-do="cback">Bring back removed trailers</button>':''}</div></section>`},
  cast:g=>CAST.panel(g),secrets:g=>SECRETS.panel(g),
  like:g=>{const l=related(g);return l.length?`<div id="like">${KIT.shelf('Related games',`<div class="row">${l.map(x=>card(x.g,esc(x.why))).join('')}</div>`,{key:'like'})}</div>`:''},
  aims:g=>AIMS.panel(g),
  review:g=>PEOPLE.review(g),
  stuck:g=>`<section class="panel stack" id="stuck"><h2>Stuck?</h2><label for="part">Which part are you on?</label><input id="part" maxlength="120" autocomplete="off" placeholder="the water temple, level 3 boss..."><div class="set"><button class="btn go" data-do="help" data-site="faqs">Find a walkthrough</button><button class="btn" data-do="help" data-site="video">Watch a video</button><button class="btn" data-do="help" data-site="strategy">Strategy guide</button><button class="btn" data-do="help" data-site="wiki">Wiki</button><button class="btn" data-do="help" data-site="manual">Manual</button><button class="btn" data-do="help" data-site="web">Search the web</button></div>
  <ul class="links">${g.guide?`<li><span><button class="link" data-do="help" data-site="guide">My guide</button><small>${esc(g.guide)}</small></span><button class="x" data-do="dropguide" aria-label="Remove my guide">Remove</button></li>`:''}${g.links.map(l=>`<li><span><button class="link" data-do="help" data-site="link" data-url="${esc(l.url)}">${esc(l.title)}</button><small>${KINDS[l.kind]}</small></span><button class="x" data-do="droplink" data-url="${esc(l.url)}" aria-label="Remove ${esc(l.title)}">Remove</button></li>`).join('')}${g.manual?`<li><span><button class="link" data-do="openmanual">Manual on this PC</button><small>PDF</small></span><button class="x" data-do="dropmanual" aria-label="Remove the manual">Remove</button></li>`:''}</ul>
  <div class="set"><button class="btn" data-do="linkform" data-k="linkform">Save a link</button>${g.manual?'':'<button class="btn" data-do="pickmanual" data-k="pickmanual">Attach a PDF manual</button>'}</div></section>`,
  sessions:g=>{const ses=hist().sessions.filter(x=>x.game==g.id).sort((a,b)=>b.start.localeCompare(a.start)),dated=sum(ses,x=>x.seconds);return ses.length||g.seconds>=30?`<section class="panel stack"><h2>Play sessions</h2>${ses.length?`<table>${ses.slice(0,8).map(x=>`<tr><td>${new Date(x.start).toLocaleString(undefined,{weekday:'short',month:'short',day:'numeric',year:'numeric',hour:'numeric',minute:'2-digit'})}</td><td class="num">${hours(x.seconds)}</td></tr>`).join('')}</table>${ses.length>8?`<p class="soft">And ${ses.length-8} earlier.</p>`:''}`:''}${!sample&&g.seconds-dated>60?`<p class="soft">${time(g.seconds-dated)} more from before sessions were dated.</p>`:''}</section>`:''},
  progress:g=>`<section class="panel stack"><h2>Your progress</h2>${seg('status',g.status||'new',[['new',STATUS['']],['playing',STATUS.playing],['done',STATUS.done],['full',STATUS.full]])}<h3 id="rl">Your rating</h3><div class="rate" role="group" aria-labelledby="rl">${[1,2,3,4,5,6,7,8,9,10].map(n=>`<button data-do="rate" data-n="${n}" data-k="r${n}" class="${n<=g.rating?'on':''}" aria-label="${n} out of 10" aria-pressed="${n==g.rating}">${n}</button>`).join('')}</div>${g.rating?'<button class="link" data-do="rate" data-n="0">Clear rating</button>':''}
  <dl>${fact('Play time',time(g.seconds)||'None yet')}${fact('Last played',ago(g.last))}${g.plays?fact('Times played',g.plays):''}</dl></section>`,
  notes:g=>`<section class="stack"><h2><label for="memo">Notes</label></h2><textarea class="memo" id="memo" maxlength="5000" placeholder="Where you got to, codes, anything worth remembering">${esc(g.note)}</textarea></section>`,
  music:g=>MUSIC.panel(g),
  wish:g=>WISHLIST.past(g),
  details:g=>{const cs=collections().filter(c=>c.games.includes(g.id));return `<section class="panel stack"><h2>Details</h2><dl>${g.official&&g.official!=g.title?fact('Official title',esc(g.official)):''}${fact('Released',g.date&&when(g.date))}${fact('Developer',esc(g.dev))}${fact('Publisher',esc(g.pub))}${fact('Genre',g.genre&&`<button class="link" data-do="genre" data-g="${esc(g.genre)}">${esc(g.genre)}</button>`)}${fact('Console',esc(g.sysName))}</dl>${cs.length?`<div class="chips">${cs.map(c=>`<a class="chip" href="#/collection/${c.id}">${esc(c.name)}</a>`).join('')}</div>`:''}</section>`},
  fitting:g=>sample?'':fitting(g),
  file:g=>{const names=Object.fromEntries(S.emus.map(e=>[e.id,e.name+(e.missing?' (missing)':'')]));return `<section class="panel stack"><h2>Game file</h2>${g.lost?`<p class="warn">${FILES.why[g.lost][0]}${g.lostAt?', since '+ago(g.lostAt).toLowerCase():''}. <a class="link" href="#/files">Game Files</a></p>`:''}<dl>${g.can.length?`<dt><label for="em">Opens with</label></dt><dd><select id="em" data-k="em">${opt('',"This console's default",g.own)}${g.can.map(c=>opt(c,names[c]||'Sample emulator',g.own)).join('')}</select></dd>${g.own?'':fact('Default is',esc(names[g.emu]||'Sample emulator'))}`:fact('Opens with',"Nothing yet")}${g.size?fact('Size',size(g.size)):''}${fact('File',esc(g.path))}</dl><div class="set"><button class="btn" data-do="reveal">Show file</button><button class="btn" data-do="covers" data-k="covers">Change cover</button>${g.customArt?'<button class="btn" data-do="clearcover">Reset cover</button>':''}<button class="btn" data-do="hide">${g.hidden?'Stop hiding':'Hide'}</button></div></section>`},
};
// Other games of yours that have something certain in common: characters that appear in both, or the same maker.
let alike={};
function related(g){
  const key=[g.id,g.dev,CAST.article(g),games().length,CAST.ready()].join('|');if(alike.key==key)return alike.list.filter(x=>byId(x.g.id)).map(x=>({...x,g:byId(x.g.id)}));
  const mine=CAST.ready()?CAST.inGame(g).slice(0,40):[],found=new Map(),plainDev=s=>plain(s||'').replace(/[^a-z0-9]/g,''),dev=plainDev(g.dev);
  for(const c of mine)for(const x of CAST.gamesOf(c)){if(x.own.some(y=>y.id==g.id))continue;const o=x.own.find(y=>y.sys==g.sys&&!y.hidden)||x.own.find(y=>!y.hidden);if(!o)continue;const f=found.get(o.id)||{g:byId(o.id),who:[],n:0};if(!f.who.includes(c.name)){f.who.push(c.name);f.n+=3}found.set(o.id,f)}
  if(dev)for(const o of visible())if(o.id!=g.id&&plainDev(o.dev)==dev){const f=found.get(o.id)||{g:o,who:[],n:0};f.n+=2;f.dev=1;found.set(o.id,f)}
  const list=[...found.values()].map(f=>({g:f.g,n:f.n+(f.g.sys==g.sys?.5:0),why:f.who.length?'Also has '+f.who[0]:'Also by '+g.dev})).sort((a,b)=>b.n-a.n||T(a.g,b.g)).slice(0,14);
  alike={key,list};return list;
}
const tabs=l=>l.length>2?`<nav class="tabs" aria-label="On this page">${l.map(p=>`<button data-do="goto" data-to="sec-${p.id}" data-k="tab${p.id}">${TAB[p.id]||DEF[p.id][0]}</button>`).join('')}</nav>`:'';
const TAB={gallery:'Pictures',like:'Related',review:'Review',progress:'Progress',fitting:'Emulators',music:'Music',wish:'Wishlist',file:'File',sessions:'Sessions'};
function page(id){
  const g=byId(id);if(!g)return `<section class="empty"><h1>That game isn't here any more</h1><p>If its file comes back, so will its play time, rating and notes.</p><a class="btn go" href="#/library">Back to the library</a></section>`;
  const l=layout().filter(p=>p.on).map(p=>({...p,html:MAKE[p.id](g)})).filter(p=>p.html),col=side=>l.filter(p=>p.side==side).map(p=>`<div class="sec" id="sec-${p.id}">${p.html}</div>`).join(''),a=col(false),b=col(true);
  setTimeout(()=>fetchFor(g),0);
  return `${hero(g)}${tabs(l)}<div class="game${a&&b?'':' one'}">${a?`<div>${a}</div>`:''}${b?`<div>${b}</div>`:''}</div>`;
}
/// Small pictures, as old screenshots are, fill the screen blurred with the sharp one in front. Large ones simply fill it.
function after(){
  const b=$('.cine .back'),i=b?.querySelector('.crisp');if(!i)return;const src=i.getAttribute('src');
  const set=()=>{if(!i.naturalWidth)return;const k=i.naturalWidth>=900&&i.naturalWidth>i.naturalHeight*1.2?'wide':/^\/cover\/\w+\?/.test(src)||i.naturalWidth<i.naturalHeight?'high':'pix';fits.set(src,k);b.classList.add(k,'in')};
  i.complete?set():i.onload=set;i.onerror=()=>{b.innerHTML='';b.className='back'};
}

// ---------- making the page your own ----------
function tuner(){
  const g=byId(route().id);if(!g)return;const l=layout(),opts=[{key:'',cap:'Automatic'},{key:'none',cap:'No picture'},...(g.art?[{key:'cover',cap:'The cover',src:address(g,'cover')}]:[]),...pictures(g),...(has(g.id).clips||[]).filter(c=>c.state!='gone').map(c=>({key:'clip:'+c.id,cap:'From the trailer',src:'/clip/'+c.id}))];
  const inner=`<section class="stack"><h3>Background of this page</h3><div class="alts backs">${opts.map(o=>`<button type="button" class="alt" data-do="gback" data-b="${esc(o.key)}" data-t="gb${esc(o.key)}" aria-pressed="${g.backdrop==o.key}">${o.src?`<img src="${esc(o.src)}" alt="" loading="lazy" class="${o.px?'px':''}">`:''}<span>${esc(o.cap.slice(0,60))}</span></button>`).join('')}</div>
  <div class="set"><button type="button" class="btn" data-do="gown">Use my own picture</button><button type="button" class="btn" data-do="gcover">Change the cover</button></div></section>
  <section class="stack"><h3>Sections of every game page</h3><p class="soft">Untick what you don't need. Your notes and scores are kept, only the section is hidden.</p><ol class="parts">${l.map((p,i)=>`<li class="${p.on?'':'off'}"><div class="part"><label class="check"><input type="checkbox" data-pt="on" data-id="${p.id}" data-t="po${p.id}" ${p.on?'checked':''}> ${DEF[p.id][0]}</label><select data-pt="side" data-id="${p.id}" data-t="ps${p.id}" aria-label="Column of ${DEF[p.id][0]}">${opt('','Main column',p.side?'1':'')}${opt('1','Side column',p.side?'1':'')}</select>${[[-1,'up','M2 9l5-5 5 5',i>0],[1,'down','M2 5l5 5 5-5',i<l.length-1]].map(([by,t,d,ok])=>`<button type="button" class="arrow" data-do="pmove" data-id="${p.id}" data-by="${by}" data-t="p${t}${p.id}" aria-label="Move ${DEF[p.id][0]} ${t}" ${ok?'':'disabled'}><svg viewBox="0 0 14 14" aria-hidden="true"><path d="${d}"/></svg></button>`).join('')}</div></li>`).join('')}</ol>
  <button type="button" class="btn" data-do="preset">Reset background and sections</button></section>`;
  const d=$('#dlg'),old=d.open&&d.querySelector('.tuner'),k=document.activeElement?.dataset?.t;
  if(old){const top=d.scrollTop,t2=old.querySelector('.backs').scrollTop;old.innerHTML=inner;d.scrollTop=top;old.querySelector('.backs').scrollTop=t2;if(k!=null)d.querySelector(`[data-t="${CSS.escape(k)}"]`)?.focus({preventScroll:true})}
  else{pop('Customize page',`<div class="tuner stack">${inner}</div>`,'Done',()=>true);d.querySelector('[data-do=shut]').remove()}
}
const save=async l=>{if(await api('pagelayout',{parts:l}))tuner()};
document.addEventListener('change',e=>{const d=e.target.dataset;if(!d?.pt)return;const l=layout().map(p=>({...p})),p=l.find(x=>x.id==d.id);if(d.pt=='on')p.on=e.target.checked;else p.side=!!e.target.value;save(l)});

const me=()=>byId(route().id);
/// Marks the tab of the section that is being read.
function reading(){const t=$$('.tabs button');if(!t.length)return;let at=null;for(const b of t){const e=document.getElementById(b.dataset.to);if(e&&e.getBoundingClientRect().top<180&&(!at||e.getBoundingClientRect().top>at.y))at={b,y:e.getBoundingClientRect().top}}for(const b of t)b.classList.toggle('at',b==at?.b)}
return{page,after,back,reading,layout,pictures,acts:{
  goto:b=>{const e=document.getElementById(b.dataset.to);if(e)scrollTo({top:e.getBoundingClientRect().top+scrollY-126,behavior:matchMedia('(prefers-reduced-motion:reduce)').matches?'auto':'smooth'})},
  pagetune:()=>sample?say('These are sample games. Connect an emulator to use your own.'):tuner(),
  gback:async b=>{if(await api('backdrop',{id:me().id,back:b.dataset.b}))tuner()},
  gown:()=>{$('#dlg').close();choose('museum',{kind:'other',caption:'Background',back:true})},
  gcover:()=>{$('#dlg').close();coverForm()},
  pmove:b=>{const l=layout().map(p=>({...p})),i=l.findIndex(p=>p.id==b.dataset.id),j=i+ +b.dataset.by;[l[i],l[j]]=[l[j],l[i]];save(l)},
  preset:async()=>{if(await api('backdrop',{id:me().id,back:''})&&await api('pagelayout',{parts:[]})){tuner();say('Back to the original page. Your pictures are still in the gallery.')}},
  gsee:b=>MUSEUM.show(pictures(me()),+b.dataset.n),
  gall:()=>{const id=route().id;wide[id]=!wide[id];draw(true)},
  gadd:()=>acts.addpic(),
  gdrop:b=>acts.droppic(b),
  gmore:async b=>{const g=me();b.disabled=true;b.textContent='Looking...';const r=await ask('museum',{id:g.id,go:true});if(!r||r.state=='offline'||r.state=='busy'){say('Couldn\'t reach Wikipedia just now. Try again in a moment.');return draw(true)}has(g.id).art=(r.page?.images||[]).filter(i=>i.img);if(route().id==g.id)draw(true)},
  cplay:b=>{const c=has(me().id).clips.find(x=>x.id==b.dataset.id);if(c.state=='alone')return acts.source({dataset:{url:'https://www.youtube.com/watch?v='+c.id}});MUSIC.pause();MUSEUM.show([{clip:c.id,cap:c.title,by:c.by,page:'https://www.youtube.com/watch?v='+c.id}],0)},
  cadd:()=>pop('Add a trailer',field('url','Address of the YouTube video','','required placeholder="https://www.youtube.com/watch?v=..." inputmode="url"')+'<p class="soft">Trailers play from YouTube and are never downloaded. Pick one from the game\'s developer or publisher where you can.</p>','Add it',f=>api('clipadd',{id:me().id,url:f.url})),
  cdrop:b=>api('clipdrop',{id:me().id,clip:b.dataset.id}),
  cback:()=>api('clipsback',{id:me().id}),
}};
})();
