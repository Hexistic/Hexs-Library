'use strict';
// Secrets & Easter Eggs. The entries come with the program (secrets.tsv), each with the sources it was checked against.
// How sure an entry is, whether it gives something away and what a person did with it are always shown apart from each other.
const SECRETS=(()=>{
const CATS={egg:'Easter Eggs',who:'Hidden Characters',level:'Secret Levels',unlock:'Unlockable Content',item:'Hidden Items',dev:'Developer Secrets',nod:'References to Other Games',end:'Secret Endings',rare:'Rare Encounters',glitch:'Interesting Glitches and Exploits'};
const CAT1={egg:'Easter egg',who:'Hidden character',level:'Secret level',unlock:'Unlockable',item:'Hidden item',dev:'Developer secret',nod:'Reference',end:'Secret ending',rare:'Rare encounter',glitch:'Glitch'};
const SURE={C:['Confirmed','The sources below describe it as part of the game.'],R:['Unverified','People tell this one, but no source confirms it. Take it as a story.'],D:['Not true','A well-known rumor that turned out to be false.']};
const MARKS={'':'Not discovered',found:'Discovered',want:'Want to discover'};
let base=null,busy=false,failed=false,limit_=36;const open=new Set();
const letters=t=>plain(t||'').replace(/[^a-z0-9]+/g,''),enc=encodeURIComponent;

async function load(){
  if(base||busy)return;busy=true;
  try{
    const res=await fetch('/secrets.tsv');if(!res.ok)throw 0;const games=new Map(),list=[];
    for(const line of (await res.text()).split('\n')){const p=line.replace(/\r$/,'').split('\t');
      if(p[0]=='G')games.set(p[1],{key:p[1],t:p[2],arts:p[3].split('|').map(a=>a.toLowerCase()),names:[p[2],...p[4].split('|')].filter(Boolean),date:p[5],dev:p[6],pub:p[7],fame:+p[8]||0,sys:p[9].split(',')});
      else if(p[0]=='S'){const g=games.get(p[2]);list.push({id:p[1],g,cat:p[3],name:p[4],sure:p[5],spoils:p[6]=='1',odds:p[7]?{n:+p[7].split('|')[0],t:p[7].split('|')[1]}:null,sys:p[8]?p[8].split(','):null,where:p[9],since:p[10],tease:p[11],desc:p[12],found:p[13],src:p[14].split(' ;; ').map(s=>{const i=s.indexOf('|');return{t:s.slice(0,i),u:s.slice(i+1)}}),ord:list.length})}}
    base={games:[...games.values()],list,by:new Map(list.map(s=>[s.id,s]))};failed=false;
  }catch{failed=true}
  busy=false;if(['secrets','secret','game','hand'].includes(route().page)&&!typing()&&!$('dialog[open]'))draw(true);
}
const waiting=()=>failed?'<section class="empty"><h1>The secrets couldn\'t be opened</h1><button class="btn go" data-do="xagain">Try again</button></section>':'<section class="empty"><h1>Opening the encyclopedia</h1></section>';

// ---------- the person's games ----------
let lib=null,libFor='';
/// By a game's article; one without an article by its exact title, and then the console has to agree as well.
function library(){
  const l=visible(),key=l.length+'|'+S.print+'|'+sample+'|'+sumWiki(l);if(lib&&libFor==key)return lib;
  const art=new Map(),name=new Map();for(const g of base.games){g.arts.forEach(a=>art.set(a,g));for(const n of g.names)for(const s of g.sys)name.set(letters(n)+'|'+s,g)}
  const of=new Map(),by=new Map();for(const g of l){const a=MUSEUM.artOf(g.wiki).toLowerCase(),x=a?art.get(a):name.get(letters(g.title)+'|'+g.sys);if(!x)continue;of.set(g.id,x);by.set(x.key,[...(by.get(x.key)||[]),g])}
  libFor=key;return lib={of,by};
}
const sumWiki=l=>l.reduce((n,g)=>n+(g.wiki?g.wiki.length:0),0);
const own=s=>(library().by.get(s.g.key)||[]).filter(g=>!s.sys||s.sys.includes(g.sys));
/// The entries of one of the person's games. One that only one version has isn't shown for the others.
function inGame(g){if(!base)return[];const x=library().of.get(g.id);return x?base.list.filter(s=>s.g==x&&(!s.sys||s.sys.includes(g.sys))):[]}
const markOf=s=>sample?'':S.secrets[s.id]||'',shown=s=>!s.spoils||open.has(s.id)||markOf(s)=='found'||!sample&&S.secretsOpen;
function count(g){if(!base){load();return null}const l=inGame(g);return l.length?{all:l.length,found:l.filter(s=>markOf(s)=='found').length,want:l.filter(s=>markOf(s)=='want').length}:null}

// ---------- pieces ----------
const sysNames=s=>(s.sys||s.g.sys).map(k=>(SYS[k]||SYS.other)[0]);
const pic=(s,on)=>{const o=own(s)[0];return o?cover(o):MUSEUM.box(s.g.arts,s.g.t,(s.sys||s.g.sys)[0])};
const badge=(t,c,x='')=>`<span class="x-tag ${c}"${x?` title="${esc(x)}"`:''}>${t}</span>`;
const tags=(s,all)=>`${all||s.sure!='C'?badge(SURE[s.sure][0],'s'+s.sure,SURE[s.sure][1]):''}${s.spoils?badge(shown(s)?'Spoiler':'Spoiler hidden','sp'):''}${s.odds?badge(esc(s.odds.t),'od','How rare it is, by the sources'):''}${markOf(s)?badge(MARKS[markOf(s)],'m'+markOf(s)):''}`;
const card=(s,game=true)=>`<a class="x-card ${markOf(s)}" href="#/secret/${s.id}" data-k="x${s.id}"><span class="x-pic">${pic(s)}</span><span class="x-say"><span class="soft">${game?`${esc(s.g.t)}, `:''}${CAT1[s.cat]}</span><b>${esc(s.name)}</b><span class="x-tease">${esc(s.tease)}</span><span class="x-tags">${tags(s)}</span></span></a>`;
const grid=(l,game)=>`<div class="x-grid">${l.map(s=>card(s,game)).join('')}</div>`;
const src=(u,t)=>`<button class="link" data-do="source" data-url="${esc(u)}">${t}</button>`;
const bar=(n,of)=>`<span class="meter" role="img" aria-label="${n} of ${of} discovered"><i style="width:${of?n/of*100:0}%"></i></span>`;

// ---------- finding ----------
const params=()=>{let r='';try{r=route().page=='secrets'?route().id:''}catch{}return Object.fromEntries(new URLSearchParams(r))},to=o=>{const q=new URLSearchParams(Object.entries(o).filter(e=>e[1])).toString();return'#/secrets'+(q?'/?'+q:'')};
const words=s=>s.words||(s.words=plain([s.g.names.join(' '),s.name,CATS[s.cat],CAT1[s.cat],(s.sys||s.g.sys).map(k=>(SYS[k]||SYS.other)[0]+' '+k).join(' '),s.g.dev,s.g.pub].join(' '))),
  told=s=>words(s)+' '+(s.told||(s.told=plain(s.tease+' '+(s.spoils?'':s.desc)))); // a covered description isn't given away by a search
const SORTS={known:'Best-known games first',new:'Recently added',name:'Name',game:'Game title',rare:'Rarest first'};
function find(f){
  const w=plain(f.q||'').split(/\s+/).filter(Boolean),l=base.list.filter(s=>(!f.cat||s.cat==f.cat)&&(!f.sys||(s.sys||s.g.sys).includes(f.sys))&&(!f.sure||s.sure==f.sure)&&(!f.mine||own(s).length)&&(!f.game||s.g.key==f.game)&&(!f.mark||(f.mark=='none'?!markOf(s):markOf(s)==f.mark))&&w.every(x=>told(s).includes(x)));
  const by={known:(a,b)=>b.g.fame-a.g.fame||a.ord-b.ord,new:(a,b)=>b.since.localeCompare(a.since,undefined,{numeric:true})||b.ord-a.ord,name:(a,b)=>abc.compare(a.name,b.name),game:(a,b)=>abc.compare(a.g.t,b.g.t)||a.ord-b.ord,rare:(a,b)=>(b.odds?.n||0)-(a.odds?.n||0)||b.g.fame-a.g.fame}[f.sort]||null;
  l.sort(by||((a,b)=>b.g.fame-a.g.fame||a.ord-b.ord));if(!w.length||f.sort)return l;
  const near=s=>w.every(x=>words(s).includes(x));return[...l.filter(near),...l.filter(s=>!near(s))]; // named so first, only mentioned after
}
function results(f){
  const l=find(f),g=f.game&&base.games.find(x=>x.key==f.game);
  if(!l.length)return `<section class="empty"><h2>${f.q?`Nothing found for “${esc(f.q)}”`:'Nothing matches these filters'}</h2><p>${f.mine?'Only your own games are searched right now.':'Only documented discoveries are listed here, so many games have none yet.'}</p><div class="set">${f.mine?`<a class="btn go" href="${to({...f,mine:''})}">Search every game</a>`:''}<a class="btn" href="#/secrets">Clear</a></div></section>`;
  const note=f.sort=='rare'?'Only entries whose sources give a figure can be ranked. They come first, the others follow.':f.sort=='known'||!f.sort?'Ordered by how many languages of Wikipedia have an article about the game.':'';
  return `<p class="soft" role="status">${n1(l.length,'entry','entries')}${g?` for ${esc(g.t)}. <a class="link" href="${to({...f,game:''})}">Every game</a>`:''}${note?`. ${note}`:''}</p>${grid(l.slice(0,limit_))}${l.length>limit_?'<button class="btn" data-do="xmore" data-k="xmore">Show more</button>':''}`;
}
const tally=(l,f)=>{const m=new Map();for(const s of l)for(const k of new Set([f(s)].flat()))m.set(k,(m.get(k)||0)+1);return m};
function filters(f){
  const sel=(k,t,l)=>`<select data-xq="${k}" data-k="xq${k}" aria-label="${t}" class="${f[k]?'on':''}">${opt('',t,f[k]||'')}${l.map(x=>opt(x[0],x[1],f[k])).join('')}</select>`,cons=tally(base.list,s=>s.sys||s.g.sys);
  return `<form class="one" data-xform><input id="xq" data-k="xq" type="search" value="${esc(f.q||'')}" placeholder="Game, secret, console, category, developer or publisher" aria-label="Search secrets" autocomplete="off"></form>
  <div class="filters">${sel('mine','Every game',[['1','Your games']])}${sel('cat','Any category',Object.entries(CATS))}${sel('sys','Any console',ORDER.filter(k=>cons.has(k)).map(k=>[k,SYS[k][0]]))}${sel('sure','Confirmed or not',Object.entries(SURE).filter(([k])=>base.list.some(s=>s.sure==k)).map(([k,v])=>[k,v[0]]))}${sel('mark','Discovered or not',[['none','Not discovered'],['found','Discovered'],['want','Want to discover']])}${sel('sort','Sort: '+SORTS.known.toLowerCase(),Object.entries(SORTS).filter(x=>x[0]!='known').map(([k,t])=>[k,'Sort: '+t.toLowerCase()]))}</div>`;
}

// ---------- pages ----------
function secrets(){
  if(!base){load();return waiting()}
  const f=params(),head=`<div class="head"><div><h1>Secrets &amp; Easter Eggs</h1><p>What developers hid, what players found, and which stories were never true. Every entry names its sources.</p></div></div><section class="stack">${filters(f)}</section>`;
  if(Object.values(f).some(Boolean))return head+`<div id="xfound" class="stack">${results(f)}</div>`;
  const l=find({}),mine_=l.filter(s=>own(s).length),want=l.filter(s=>markOf(s)=='want'),found=l.filter(s=>markOf(s)=='found').length,rare=find({sort:'rare'}).filter(s=>s.odds),n=tally(l,s=>s.cat),day=Math.floor(Date.now()/864e5),pool=l.filter(s=>!s.spoils&&s.sure=='C'),s=pool[hash('x'+day)%pool.length];
  const part=(t,inner,href,x)=>`<section class="stack"><div class="head"><h2>${t}</h2>${href?`<a class="link" href="${href}">${x||'See them all'}</a>`:''}</div>${inner}</section>`;
  return head+`<section class="star x-star"><a href="#/secret/${s.id}" tabindex="-1" aria-hidden="true">${pic(s)}</a><div class="say"><p class="soft">Secret of the day</p><h2><a href="#/secret/${s.id}">${esc(s.name)}</a></h2><p class="soft">${esc(s.g.t)}, ${CAT1[s.cat].toLowerCase()}</p><p>${esc(s.tease)}</p><a class="btn go" href="#/secret/${s.id}" data-k="xday">Read about it</a></div></section>
  <section class="panel stack x-mine"><div class="head"><div><h2>${found?`You discovered ${found} of ${l.length}`:'Keep track of what you find'}</h2><p class="soft">Mark an entry as discovered or as one you want to find. Only this profile sees it.</p></div>${found||want.length?`<div class="set">${found?`<a class="btn" href="${to({mark:'found'})}">Discovered</a>`:''}${want.length?`<a class="btn" href="${to({mark:'want'})}">Want to discover <span class="num">${want.length}</span></a>`:''}</div>`:''}</div>${bar(found,l.length)}
  <label class="opt"><span><b>Always show spoilers</b><span class="soft">Off keeps endings and big surprises covered until you ask for them.</span></span><input type="checkbox" class="switch" role="switch" id="xopen" data-k="xopen" ${!sample&&S.secretsOpen?'checked':''}></label></section>
  ${mine_.length?part('In your games',grid(mine_.slice(0,6)),mine_.length>6?to({mine:1}):'',`See all ${mine_.length}`):''}
  ${want.length?part('You want to discover',grid(want.slice(0,6)),want.length>6?to({mark:'want'}):''):''}
  ${part('Categories',`<div class="x-cats">${Object.entries(CATS).filter(([k])=>n.get(k)).map(([k,t])=>`<a href="${to({cat:k})}" data-k="xc${k}"><b>${t}</b><span class="soft num">${n.get(k)}</span></a>`).join('')}</div>`)}
  ${rare.length?part('Rare by the numbers',grid(rare.slice(0,6)),rare.length>6?to({sort:'rare'}):''):''}
  ${part('Stories that were never true',grid(l.filter(s=>s.sure=='D').slice(0,6)),to({sure:'D'}))}
  ${part('Games with secrets here',`<div class="chips">${[...tally(l,s=>s.g.key)].map(([k,c])=>[base.games.find(g=>g.key==k),c]).sort((a,b)=>abc.compare(a[0].t,b[0].t)).map(([g,c])=>`<a class="chip" href="${to({game:g.key})}">${esc(g.t)} <span class="num soft">${c}</span></a>`).join('')}</div>`)}`;
}
const marks=(s,cls='')=>`<div class="seg ${cls}" role="group" aria-label="Your progress">${Object.entries(MARKS).map(([v,t])=>`<button data-do="xmark" data-id="${s.id}" data-v="${v}" data-k="xm${v}" aria-pressed="${markOf(s)==v}">${t}</button>`).join('')}</div>`;
const text=t=>t.split(' // ').map(p=>`<p>${esc(p)}</p>`).join('');
const veil_=(s,big)=>`<div class="x-veil"><b>This gives something away</b><p>${s.cat=='end'?'It describes how the game can end.':'It tells about a surprise in the game.'}</p><button class="btn go" data-do="xshow" data-id="${s.id}" data-k="xshow"${big?' data-first':''}>Show it</button></div>`;
function secret(id){
  if(!base){load();return waiting()}
  const s=base.by.get(id);if(!s)return '<section class="empty"><h1>That entry isn\'t here</h1><a class="btn go" href="#/secrets">All secrets</a></section>';
  const o=own(s),ok=shown(s),rest=base.list.filter(x=>x.g==s.g&&x!=s),like=find({cat:s.cat}).filter(x=>x!=s&&x.g!=s.g).slice(0,3),cell=(t,v)=>v?`<dt>${t}</dt><dd>${v}</dd>`:'';
  return `<section class="star x-star"><a href="${o.length?'#/game/'+o[0].id:to({game:s.g.key})}" tabindex="-1" aria-hidden="true">${pic(s)}</a><div class="say"><p class="soft">${CAT1[s.cat]} in <a class="link" href="${o.length?'#/game/'+o[0].id:to({game:s.g.key})}">${esc(s.g.t)}</a></p><h1>${esc(s.name)}</h1><p class="lede">${esc(s.tease)}</p><div class="x-tags">${tags(s,1)}</div>${marks(s)}</div></section>
  <div class="game"><div><section class="stack"><h2>What it is</h2>${ok?`<div class="x-text">${text(s.desc)}</div>`:veil_(s)}</section>
  <section class="stack"><h2>How it was discovered</h2>${!s.found?'<p class="soft">The sources don\'t say how it was first found.</p>':ok?`<div class="x-text">${text(s.found)}</div>`:'<p class="soft">Shown together with the description.</p>'}</section>
  <section class="stack"><h2>Sources</h2><ul class="x-src">${s.src.map(r=>`<li>${src(r.u,esc(r.t))}<span class="soft">${esc(new URL(r.u).hostname.replace(/^(www|en)\./,''))}</span></li>`).join('')}</ul><p class="soft small">Written in our own words from these pages. They open in your browser.</p></section>
  ${rest.length?`<section class="stack"><h2>More from ${esc(s.g.t)}</h2>${grid(rest,false)}</section>`:''}${like.length?`<section class="stack"><div class="head"><h2>More ${CATS[s.cat].toLowerCase()}</h2><a class="link" href="${to({cat:s.cat})}">See them all</a></div>${grid(like)}</section>`:''}</div>
  <div><section class="panel stack"><h2>Facts</h2><dl>${cell('How sure it is',`${SURE[s.sure][0]}<span class="soft x-why">${SURE[s.sure][1]}</span>`)}${cell('Category',`<a class="link" href="${to({cat:s.cat})}">${CATS[s.cat]}</a>`)}${cell('Console',sysNames(s).map((n,i)=>`<a class="link" href="${to({sys:(s.sys||s.g.sys)[i]})}">${esc(n)}</a>`).join(', '))}${cell('Which version',esc(s.where))}${cell('How rare',s.odds&&esc(s.odds.t))}${cell('Game released',esc(when(s.g.date)))}${cell('Developer',esc(s.g.dev))}${cell('Publisher',esc(s.g.pub))}</dl></section>
  <section class="panel stack"><h2>In your library</h2>${o.length?`<ul class="tight">${o.map(g=>`<li><span class="thumb">${cover(g)}</span><div><a href="#/game/${g.id}"><b>${esc(g.title)}</b></a><span class="soft">${esc(sysOf(g)[0])}</span></div></li>`).join('')}</ul>`:'<p class="soft">You don\'t have this game.</p>'}</section></div></div>`;
}
/// The secrets of one game, for its page.
function panel(g){
  if(!base){load();return''}const l=inGame(g);if(!l.length)return'';const c=count(g),x=library().of.get(g.id);
  return `<section class="stack" id="secrets"><div class="head"><div><h2>Secrets</h2><p><a class="link" href="${to({game:x.key})}">${l.length==1?'1 documented secret or discovery':`${l.length} documented secrets and discoveries`}</a>${c.found||c.want?`. ${[c.found?`${c.found} discovered`:'',c.want?`${c.want} you want to find`:''].filter(Boolean).join(', ')}`:''}</p></div></div>${c.found?bar(c.found,c.all):''}${grid(l.slice(0,big.has(g.id)?99:4),false)}${l.length>4&&!big.has(g.id)?`<button class="btn" data-do="xbig" data-id="${g.id}" data-k="xbig">Show all ${l.length}</button>`:''}</section>`;
}
const big=new Set();

// ---------- in Handheld Mode ----------
const hcard=s=>`<section class="h-secret" data-g=""><h2>${esc(s.name)}</h2><p class="soft">${CAT1[s.cat]}</p><p>${esc(s.tease)}</p><div class="x-tags">${tags(s,1)}</div>${shown(s)?`<div class="x-text">${text(s.desc)}</div>`:`<button class="h-btn" data-do="xshow" data-id="${s.id}" data-k="xs${s.id}">Show it, spoilers included</button>`}<div class="h-seg" role="group" aria-label="Your progress">${Object.entries(MARKS).map(([v,t])=>`<button data-do="xmark" data-id="${s.id}" data-v="${v}" data-k="xm${v}${s.id}" aria-pressed="${markOf(s)==v}">${t}</button>`).join('')}</div></section>`;
/// id: one of the person's games, or the key of a game in the table.
function hand(id){
  if(!base){load();return'<section class="h-none"><h1>Opening the encyclopedia</h1></section>'}
  const o=byId(id),l=o?inGame(o):base.list.filter(s=>s.g.key==id),t=o?.title||l[0]?.g.t;if(!l.length)return `<section class="h-none"><h1>No secrets here</h1><a class="h-go" href="${HAND.to('secrets')}" data-first>All secrets</a></section>`;
  return `<div class="h-head"><h1>${esc(t)}</h1><p class="soft">${l.length==1?'1 documented secret or discovery':`${l.length} documented secrets and discoveries`}</p></div><div class="h-secrets">${l.map(hcard).join('')}</div>`;
}
function handHome(){
  if(!base){load();return'<section class="h-none"><h1>Opening the encyclopedia</h1></section>'}
  const has=[...library().by].map(([k,g])=>({t:g[0].title,go:g[0].id,l:inGame(g[0]),g:g[0]})).filter(x=>x.l.length).sort((a,b)=>abc.compare(a.t,b.t)),got=new Set(library().by.keys()),rest=base.games.filter(g=>!got.has(g.key)).sort((a,b)=>b.fame-a.fame).map(g=>({t:g.t,go:g.key,l:base.list.filter(s=>s.g==g),s:1}));
  const tile=x=>`<a class="h-item" href="${HAND.to('secretsof',x.go)}" data-k="hx${x.go}"><span class="thumb">${x.g?cover(x.g):pic(x.l[0])}</span><span><b>${esc(x.t)}</b><small>${n1(x.l.length,'secret')}${x.l.some(s=>markOf(s)=='found')?`, ${x.l.filter(s=>markOf(s)=='found').length} discovered`:''}</small></span></a>`;
  return `<div class="h-head"><h1>Secrets &amp; Easter Eggs</h1></div>${has.length?`<h2>In your games</h2><div class="h-list two">${has.map(tile).join('')}</div>`:''}<h2>${has.length?'Other games':'By game'}</h2><div class="h-list two">${rest.map(tile).join('')}</div>`;
}

document.addEventListener('submit',e=>{if(e.target.matches('[data-xform]')){e.preventDefault();$('#xq').blur()}});
const refilter=(k,v)=>{const f=params();if(v)f[k]=v;else delete f[k];limit_=36;history.replaceState(null,'',to(f));at=location.hash;return f};
let wait=0;
document.addEventListener('input',e=>{if(e.target.id!='xq')return;const was=Object.values(params()).some(Boolean),f=refilter('q',e.target.value.trim());clearTimeout(wait);wait=setTimeout(()=>{const box=$('#xfound');if(box&&Object.values(f).some(Boolean)){box.innerHTML=results(f);MUSEUM.after()}else{const p=$('#xq')?.selectionStart;draw(true);const i=$('#xq');i?.focus();i?.setSelectionRange(p,p)}},was?120:200)});
document.addEventListener('change',e=>{const k=e.target.dataset?.xq;if(k){refilter(k,e.target.value);draw(true)}else if(e.target.id=='xopen')api('secretopen',{on:e.target.checked})});
addEventListener('hashchange',()=>{limit_=36});

return{pages:{secrets,secret},panel,count,hand,handHome,load,inGame,find,ready:()=>true,after(){},of:id=>base?.by.get(id),
  title:r=>r.page=='secret'?base?.by.get(r.id)?.name||'Secret':'',acts:{
  xagain:()=>{failed=false;load();draw(true)},xmore:()=>{limit_+=36;draw(true)},xbig:b=>{big.add(b.dataset.id);draw(true)},
  xshow:b=>{open.add(b.dataset.id);draw(true)},xmark:b=>api('secretmark',{id:b.dataset.id,v:b.dataset.v}),
}};
})();
