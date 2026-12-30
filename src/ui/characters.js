'use strict';
// The character encyclopedia. The table comes with the program (from Wikidata); corrections, pictures and characters added by hand are laid over it.
const CAST=(()=>{
const gameCard=(g,t)=>window.HEX_CARD(g,t);
const ROLE={P:'Protagonist',A:'Antagonist',S:'Supporting',Y:'Playable',B:'Boss'};
let base=null,busy=false,failed=false; // {games, chars}
const enc=encodeURIComponent,letters=t=>plain(t||'').replace(/[^a-z0-9]+/g,''),bare=t=>t.replace(/ \([^)]*\)$/,''),artOf=u=>MUSEUM.artOf(u);

async function load(){
  if(base||busy)return;busy=true;
  try{
    const res=await fetch('/characters.tsv');if(!res.ok)throw 0;const games=[],series=[],chars=[];
    for(const line of (await res.text()).split('\n')){const p=line.replace(/\r$/,'').split('\t');
      if(p[0]=='G')games.push({a:p[1],t:bare(p[1]),date:p[2],sys:p[3]?p[3].split(','):[],dev:p[4]||'',pub:p[5]||''});
      else if(p[0]=='F')series.push(p[1]);
      else if(p[0]=='C')chars.push({id:p[1],name:p[2],wiki:p[3]=='='?p[2]:p[3],desc:p[4],roles:p[5],series:p[6]?p[6].split(',').map(i=>series[i]).join(', '):'',debut:p[7].split('; ').map(d=>/^#\d+$/.test(d)?games[+d.slice(1)].t:d).join(', '),by:p[8],langs:+p[9],in:p[10].split(',').map(x=>{const n=parseInt(x);return[n,x.slice(String(n).length)]}),img:p[11]||''})}
    base={games,chars,at:new Map(games.map((g,i)=>[g.a.toLowerCase(),i]))};failed=false;
  }catch{failed=true}
  busy=false;if(mine(route().page)||route().page=='game'||route().page=='profile')if(!typing()&&!$('dialog[open]'))draw(true);
}
const mine=p=>['characters','character','castset'].includes(p);

// ---------- the person's games, matched with the table ----------
let lib=null,libFor='';
/// Matched by the game's article. Only a game without one is matched by title, and then the console has to agree and the title has to be the only one like it.
function library(){
  const l=visible(),key=l.length+'|'+S.print+'|'+sample;if(lib&&libFor==key)return lib;
  const by=new Map(),names=new Map();base.games.forEach((g,i)=>{const k=letters(g.t);for(const s of g.sys)names.set(k+'|'+s,names.has(k+'|'+s)?-1:i)});
  const of=new Map();for(const g of l){const a=artOf(g.wiki).toLowerCase(),i=a?base.at.get(a):names.get(letters(g.title)+'|'+g.sys);if(!(i>=0))continue;of.set(g.id,i);by.set(i,[...(by.get(i)||[]),g])}
  libFor=key;return lib={by,of};
}
const article=g=>artOf(g.wiki)||(base&&library().of.has(g.id)?base.games[library().of.get(g.id)].a:'');

// ---------- every character, corrections included ----------
let memo=null,memoFor='',more=null; // more: games that only found or added characters are in
function everyone(){
  const key=(sample?'':JSON.stringify([S.cast,S.castFound]));if(memo&&memoFor==key)return memo;
  more=new Map();const by=new Map(base.chars.map(c=>[c.id,c]));
  const at=a=>{const i=base.at.get(a.toLowerCase());if(i!==undefined)return i;const k=a.toLowerCase();if(!more.has(k))more.set(k,{a,t:bare(a),date:'',sys:[],dev:'',pub:''});return 'a:'+a};
  if(!sample){
    for(const f of S.castFound){const c=by.get(f.id)||{id:f.id,name:f.name,wiki:f.wiki,desc:f.desc,roles:f.roles,series:'',debut:'',by:'',langs:0,in:[],img:f.img};by.set(f.id,{...c,in:[...c.in,...f.games.map(at).filter(i=>!c.in.some(x=>x[0]==i)).map(i=>[i,''])]})}
    for(const f of S.cast){const c=by.get(f.id)||f.own&&{id:f.id,name:f.name,wiki:'',desc:'',roles:'',series:'',debut:'',by:'',langs:0,in:[],img:'',own:true};if(!c)continue;
      const drop=new Set(f.drop.map(d=>d.startsWith('a:')?at(d.slice(2)):d)),x={...c,was:c,fix:f,in:[...c.in.filter(i=>!drop.has(i[0])),...f.add.map(d=>[d.startsWith('a:')?at(d.slice(2)):d,'',1])]};
      for(const k of['name','desc','roles','series','debut','by'])if(f[k]!=null)x[k]=f[k];by.set(f.id,x)}
  }
  memoFor=key;return memo={by,list:[...by.values()]};
}
const one=id=>everyone().by.get(id);
const gameOf=i=>typeof i=='number'?base.games[i]:i.startsWith('a:')?more.get(i.slice(2).toLowerCase())||{a:i.slice(2),t:bare(i.slice(2)),date:'',sys:[],dev:'',pub:''}:null;
/// A character's games, oldest first: {key, t, date, sys, own (the person's copies), roles}
function gamesOf(c){
  const l=library(),out=[];
  for(const [i,roles,hand] of c.in){const g=gameOf(i);
    if(g){const own=typeof i=='number'?l.by.get(i)||[]:visible().filter(x=>artOf(x.wiki).toLowerCase()==g.a.toLowerCase());out.push({key:'a:'+g.a,a:g.a,t:g.t,date:g.date,sys:g.sys,dev:g.dev,pub:g.pub,own,roles,hand})}
    else{const o=byId(i.slice(2));if(o)out.push({key:i,a:'',t:o.title,date:o.date,sys:[o.sys],dev:o.dev,pub:o.pub,own:[o],roles,hand})}}
  return out.sort((a,b)=>(a.date||'9999').localeCompare(b.date||'9999')||abc.compare(a.t,b.t));
}
let ours=null,oursFor='';
/// Characters of the person's own games: id to how many of those games they are in.
function owned(){
  const e=everyone(),l=library(),key=libFor+memoFor;if(ours&&oursFor==key)return ours;const m=new Map();
  for(const c of e.list){let n=0;for(const [i] of c.in)if(typeof i=='number'?l.by.has(i):i.startsWith('g:')?byId(i.slice(2)):visible().some(x=>artOf(x.wiki).toLowerCase()==i.slice(2).toLowerCase()))n++;if(n)m.set(c.id,n)}
  oursFor=key;return ours=m;
}
/// Who is in one of the person's games, the best known first.
function inGame(g){
  const l=library(),i=l.of.get(g.id),a=artOf(g.wiki).toLowerCase(),order=c=>-['P','A','Y','S','B'].findIndex(r=>c.roles.includes(r));
  return everyone().list.filter(c=>c.in.some(x=>x[0]===i&&i!==undefined||x[0]=='g:'+g.id||typeof x[0]=='string'&&a&&x[0].toLowerCase()=='a:'+a)).sort((a,b)=>b.langs-a.langs||order(b)-order(a)||abc.compare(a.name,b.name));
}

// ---------- pictures and cards ----------
const TINT=['#7a3040','#2f5d7a','#4a6b34','#6b4a86','#8a5a24','#2f6f66','#5a4f9a','#86503f'];
const faceOf=c=>{const f=c.fix;if(f?.face=='none')return'';if(f?.face&&f.pics.some(p=>p.id==f.face))return'/museum/mine/'+f.face;return c.img&&S.castArt&&S.autoArt?'/portrait/'+c.id:''};
const blank=c=>`<span class="nobody" style="--t:${TINT[hash(c.name)%8]}"><b>${esc(c.name.replace(/^(The|Dr\.?|Mr\.?|Mrs\.?|King|Queen|Princess|Prince|Captain) /,'').split(/[\s-]+/).slice(0,2).map(w=>[...w][0]||'').join('').toUpperCase())}</b></span>`;
const face=c=>{const u=faceOf(c);return `<span class="mug">${!u?blank(c):u.startsWith('/museum/')?`<img src="${u}" alt="">`:MUSEUM.hang(u,blank(c))}</span>`};
const roles=(s,none)=>[...s].map(r=>ROLE[r]).join(', ')||none||'';
const card=(c,note)=>`<a class="person" href="#/character/${c.id}" data-k="p${c.id}">${face(c)}<b>${esc(c.name)}</b><span class="soft">${esc(note??(c.series.split(', ')[0]||gamesOf(c)[0]?.t||''))}</span>${c.roles?`<span class="soft">${roles(c.roles.slice(0,2))}</span>`:''}${S.castFavs.includes(c.id)?'<i class="loved" title="Favorite">'+HEART+'</i>':''}</a>`;
const people=l=>`<div class="people">${l.map(c=>card(c)).join('')}</div>`,line=(l,f)=>`<div class="people flow">${l.map(c=>card(c,f&&f(c))).join('')}</div>`;
const waiting=()=>failed?'<section class="empty"><h1>The encyclopedia couldn\'t be opened</h1><p>Its list of characters didn\'t load.</p><button class="btn go" data-do="castagain">Try again</button></section>':'<section class="empty" role="status"><h1>Characters</h1><p>Opening the encyclopedia...</p></section>';

// ---------- searching ----------
const params=()=>{let r='';try{r=route().id}catch{}return Object.fromEntries(new URLSearchParams(r))},to=o=>'#/characters/'+new URLSearchParams(Object.entries(o).filter(e=>e[1])).toString();
let limit_=60;
const words=c=>{if(c.blob&&c.blobOf==memoFor)return c.blob;const g=gamesOf(c);c.blobOf=memoFor;return c.blob=plain([c.name,c.series,roles(c.roles),c.by,...g.flatMap(x=>[x.t,x.dev,x.pub,...x.sys.map(sysLong),...x.sys.map(s=>(SYS[s]||SYS.other)[0])])].join(' '))};
const saved=c=>S.castFavs.includes(c.id)||S.castNotes[c.id]||S.castSets.some(s=>s.ids.includes(c.id));
function find(f){
  const q=plain(f.q||'').trim(),w=q.split(/\s+/).filter(Boolean),o=owned(),l=library();
  const hit=everyone().list.filter(c=>(f.all||o.has(c.id)||c.own)&&(!f.role||(f.role=='?'?!c.roles:c.roles.includes(f.role)))&&(!f.series||c.series.split(', ').includes(f.series))
    &&(!f.sys||gamesOf(c).some(g=>g.sys.includes(f.sys)))&&(!f.dev||gamesOf(c).some(g=>(g.dev+', '+g.pub).split(', ').includes(f.dev)))&&(!f.saved||(f.saved=='fav'?S.castFavs.includes(c.id):f.saved=='note'?S.castNotes[c.id]:f.saved=='mine'?c.fix:saved(c)))&&(!w.length||w.every(x=>words(c).includes(x))));
  const rank=c=>{const n=plain(c.name);return!q?0:n==q?3:n.startsWith(q)?2:w.every(x=>n.includes(x))?1:plain(c.series).includes(q)?.5:0};
  return hit.map(c=>[rank(c),c]).sort((a,b)=>b[0]-a[0]||(f.sort=='name'?0:b[1].langs-a[1].langs)||abc.compare(a[1].name,b[1].name)).map(x=>x[1]);
}
const results=f=>{const l=find(f);return l.length?`<p class="soft" role="status">${n1(l.length,'character')}</p>${people(l.slice(0,limit_))}${l.length>limit_?'<button class="btn" data-do="castrest" data-k="castrest">Show more</button>':''}`:`<section class="empty"><h2>${f.q?`No character found for “${esc(f.q)}”`:'No character matches these filters'}</h2><p>${f.all?'Try fewer words or filters.':'Only characters from your own games are searched right now.'}</p><div class="set">${f.all?'':`<a class="btn go" href="${to({...f,all:1})}">Search every game</a>`}<a class="btn" href="#/characters">Clear</a><button class="btn" data-do="castnew">Add a character</button></div></section>`};
const top=(l,f,n)=>{const m=new Map();for(const c of l)for(const k of new Set(f(c)))if(k)m.set(k,(m.get(k)||0)+1);return[...m].sort((a,b)=>b[1]-a[1]||abc.compare(a[0],b[0])).slice(0,n)};
function filters(f){
  const o=owned(),l=everyone().list.filter(c=>f.all||o.has(c.id)||c.own),sel=(k,t,list)=>{const v=list.map(x=>x[0]);if(f[k]&&!v.includes(f[k]))list=[...list,[f[k],f[k]]];return `<select data-cq="${k}" data-k="cq${k}" aria-label="${t}" class="${f[k]?'on':''}">${opt('',t,f[k]||'')}${list.map(x=>opt(x[0],x[1],f[k])).join('')}</select>`},names=x=>x.map(v=>[v[0],v[0]]).sort((a,b)=>abc.compare(a[0],b[0]));
  return `<form class="one" data-castform><input id="cq" data-k="cq" type="search" value="${esc(f.q||'')}" placeholder="Name, game, series, role, developer or console" aria-label="Search characters" autocomplete="off"></form>
  <div class="filters">${seg('castall',f.all?'1':'',[['','Your games'],['1','Every game']])}${sel('role','Any role',[...Object.entries(ROLE),['?','Role not known']])}${sel('series','Any series',names(top(l,c=>c.series.split(', '),200)))}${sel('sys','Any console',top(l,c=>c.in.flatMap(i=>gameOf(i[0])?.sys||[]),40).map(x=>[x[0],(SYS[x[0]]||SYS.other)[0]]))}${sel('dev','Any developer',names(top(l,c=>c.in.flatMap(i=>{const g=gameOf(i[0]);return g?(g.dev+', '+g.pub).split(', '):[]}),120)))}${sel('saved','Saved or not',[['any','All saved'],['fav','Favorites'],['note','With my notes'],['mine','Changed or added by me']])}${sel('sort','Sort: best documented',[['name','Sort: name']])}</div>`;
}

// ---------- pages ----------
function characters(){
  if(!base){load();return waiting()}
  if(sample||!visible().length)return `<section class="empty"><h1>Characters</h1><p>${sample?'The encyclopedia is built from your own games, so it stays empty while you look at the sample ones.':'Add some games and the characters in them show up here.'}</p><div class="set">${sample?'<button class="btn go" data-do="unsample">Clear the samples</button>':'<a class="btn go" href="#/emulators">Emulators and folders</a>'}</div></section>`;
  const f=params(),head=`<div class="head"><div><h1>Characters</h1><p>Who is in your games, where they first appeared, and everywhere else they turn up. From Wikidata and Wikipedia.</p></div><button class="btn" data-do="castnew" data-k="castnew">Add a character</button></div><section class="stack">${filters(f)}</section>`;
  if(Object.values(f).some(Boolean))return head+`<div id="castfound" class="stack">${results(f)}</div>`;
  const o=owned(),l=everyone().list.filter(c=>o.has(c.id));
  if(!l.length)return head+`<section class="empty"><h2>None of your games has a known character yet</h2><p>${S.busy?'Your games are still being looked up. Characters appear as soon as a game\'s article is known.':'Characters are matched through a game\'s Wikipedia article. Games without one, and many puzzle and homebrew games, have no characters on Wikidata.'}</p><a class="btn go" href="${to({all:1})}">Browse every game's characters</a></section>`;
  const day=Math.floor(Date.now()/864e5),pick=(k,n,from)=>[...from].map(c=>[hash(day+k+c.id),c]).sort((a,b)=>a[0]-b[0]).slice(0,n).map(x=>x[1]);
  const well=l.filter(c=>c.wiki),shown=well.filter(c=>faceOf(c)),feat=pick('f',1,shown.length?shown:well.length?well:l)[0],seen=S.castSeen.map(x=>one(x.id)).filter(Boolean),favs=S.castFavs.map(one).filter(Boolean).reverse();
  const added=[],had=new Set();for(const g of [...visible()].sort((a,b)=>b.added.localeCompare(a.added)).slice(0,150)){for(const c of inGameFast(g).slice(0,4))if(!had.has(c.id)){had.add(c.id);added.push([c,g])}if(added.length>=14)break}
  const most=[...l].filter(c=>o.get(c.id)>1).sort((a,b)=>o.get(b.id)-o.get(a.id)||b.langs-a.langs).slice(0,14),count=r=>l.filter(c=>c.roles.includes(r)).length,sets=S.castSets;
  const shelf=(t,inner,href,x)=>`<section class="stack"><div class="head"><h2>${t}</h2>${href?`<a class="link" href="${href}">${x||'See them all'}</a>`:''}</div>${inner}</section>`;
  return head+`<section class="star"><a href="#/character/${feat.id}" tabindex="-1" aria-hidden="true">${face(feat)}</a><div class="say"><p class="soft">Featured today</p><h2><a href="#/character/${feat.id}">${esc(feat.name)}</a></h2><p class="soft">${esc([roles(feat.roles),feat.series].filter(Boolean).join('. '))}</p><p data-bio="${feat.id}" data-short="1">${esc(sentence(feat.desc))}</p><a class="btn go" href="#/character/${feat.id}">Meet ${esc(feat.name)}</a></div></section>
  ${shelf('By role',`<div class="tiles">${Object.entries(ROLE).filter(([r])=>count(r)).map(([r,t])=>`<a class="tile" href="${to({role:r})}"><div class="fan">${pick(r,4,l.filter(c=>c.roles.includes(r))).map(face).join('')}</div><div><b>${{P:'Protagonists',A:'Antagonists',S:'Supporting characters',Y:'Playable characters',B:'Bosses'}[r]}</b><span class="soft">${n1(count(r),'character')}</span></div></a>`).join('')}</div><p class="soft small">A role is shown only when Wikidata or the character's article says so. <a class="link" href="${to({role:'?'})}">${n1(l.filter(c=>!c.roles).length,'character')} without one</a></p>`)}
  ${added.length?shelf('From games you added lately',line(added.map(x=>x[0]),c=>added.find(x=>x[0]==c)[1].title)):''}
  ${most.length?shelf('In the most of your games',line(most,c=>n1(o.get(c.id),'game')+' of yours')):''}
  ${favs.length?shelf('Your favorites',line(favs.slice(0,20)),to({all:1,saved:'fav'})):''}
  ${shelf('Your character collections',`${sets.length?`<div class="tiles">${sets.map(s=>`<a class="tile" href="#/castset/${s.id}"><div class="fan">${s.ids.map(one).filter(Boolean).slice(0,4).map(face).join('')||'<span class="none soft">Nobody in here yet.</span>'}</div><div><b>${esc(s.name)}</b><span class="soft">${n1(s.ids.filter(one).length,'character')}</span></div></a>`).join('')}</div>`:'<p class="soft">Group characters any way you like: favorite villains, dream party, everyone from one series.</p>'}<div><button class="btn" data-do="castsetnew" data-k="castsetnew">New collection</button></div>`)}
  ${seen.length?shelf('Looked at lately',line(seen.slice(0,14))):''}
  ${shelf('Written about in the most languages',line([...well].sort((a,b)=>b.langs-a.langs).slice(0,14),c=>n1(c.langs,'language')),to({}),'')}
  ${shelf('Series',`<div class="chips">${top(l,c=>c.series.split(', '),30).map(([s,n])=>`<a class="chip" href="${to({series:s})}">${esc(s)} <span class="num soft">${n}</span></a>`).join('')}</div>`)}`;
}
let fast=null,fastFor='';
function inGameFast(g){ // the same answer as inGame, for asking about many games in a row
  const l=library(),key=libFor+memoFor;if(!fast||fastFor!=key){fast=new Map();fastFor=key;for(const c of everyone().list)for(const [i] of c.in)if(typeof i=='number'&&l.by.has(i)){if(!fast.has(i))fast.set(i,[]);fast.get(i).push(c)}for(const v of fast.values())v.sort((a,b)=>b.langs-a.langs)}
  return fast.get(l.of.get(g.id))||[];
}
const sentence=t=>t?t[0].toUpperCase()+t.slice(1)+(/[.!?]$/.test(t)?'':'.'):'';

const bios=new Map();
/// The opening of the character's article, asked for once.
async function bio(){
  for(const el of $$('[data-bio]')){
    const id=el.dataset.bio,c=base&&one(id);if(!c?.wiki||c.fix?.desc!=null)continue;
    if(!bios.has(id)){bios.set(id,null);const hint=t=>{const w=$('#biowait');if(w&&!el.dataset.short)w.textContent=t};hint('Getting the full description...');const r=await ask('castbio',{id});hint('');if(!r||r.state=='offline'||r.state=='off'){bios.delete(id);if(r&&!el.dataset.short){const w=$('#biowait');if(w)w.textContent=r.state=='off'?'Looking up details is switched off, so only the short description is shown.':'Couldn\'t get online for the full description.'}continue}if(r.text)r.text=r.text.replace(/\( +/g,'(').replace(/ +([,;)])/g,'$1');bios.set(id,r)}
    const r=bios.get(id);if(!r?.text)continue;const now=$(`[data-bio="${id}"]`);if(!now)continue;
    now.textContent=now.dataset.short?(r.text.match(/^[\s\S]{60,260}?[.!?](?=\s|$)/)||[r.text.slice(0,240)])[0]:r.text.replace(/\n+/g,'\n\n');const w=$('#bioby');if(w)w.hidden=false;
  }
}
const src=(u,t)=>`<button class="link" data-do="source" data-url="${esc(u)}">${t}</button>`,filePage=c=>'https://en.wikipedia.org/wiki/File:'+enc(c.img.replace(/ /g,'_'));
function gallery(c){const l=[],u=c.img&&S.castArt&&S.autoArt?'/portrait/'+c.id:'';if(u)l.push({src:u,cap:c.name,by:'From the Wikipedia article. It belongs to its rights holder.',page:filePage(c),web:1});for(const p of c.fix?.pics||[])l.push({src:'/museum/mine/'+p.id,cap:p.caption||c.name,by:'Added by you',mine:1,id:p.id});return l}
function character(id){
  if(!base){load();return waiting()}
  const c=one(id);if(!c)return '<section class="empty"><h1>That character isn\'t in the encyclopedia</h1><a class="btn go" href="#/characters">All characters</a></section>';
  const gs=gamesOf(c),own=gs.filter(g=>g.own.length),rest=gs.filter(g=>!g.own.length),first=gs.find(g=>g.date)||gs[0],fav=S.castFavs.includes(id),sets=S.castSets.filter(s=>s.ids.includes(id)),pics=gallery(c),u=faceOf(c),unk='<span class="unknown">Not known</span>',cell=(t,v)=>`<dt>${t}</dt><dd>${v||unk}</dd>`;
  const isFirst=g=>c.debut&&c.debut.split(', ').some(d=>letters(d)==letters(g.t)),say=g=>[isFirst(g)?'First appearance':'',roles(g.roles)].filter(Boolean).join('. ');
  const o=owned(),keys=new Set(c.in.map(i=>i[0])),near=everyone().list.filter(x=>x!=c&&x.id!=id).map(x=>[x.in.reduce((n,i)=>n+(keys.has(i[0])?1:0),0),x]).filter(x=>x[0]).sort((a,b)=>b[0]-a[0]||b[1].langs-a[1].langs).slice(0,14);
  setTimeout(()=>visit(id),0);
  return `<section class="cine who" style="--sys:${TINT[hash(c.name)%8]}"><div class="back" aria-hidden="true">${u?`<div class="hazy">${u.startsWith('/museum/')?`<img src="${u}" alt="">`:MUSEUM.hang(u,'')}</div>`:''}</div><div class="shade"></div><div class="front">${pics.length?`<button class="portrait" data-do="castsee" data-n="${Math.max(0,pics.findIndex(p=>p.src==u))}" aria-label="View picture of ${esc(c.name)}">${face(c)}</button>`:`<span class="portrait">${face(c)}</span>`}
    <div class="say"><p class="kick">${esc(c.series||'Series not known')}</p><h1>${esc(c.name)}</h1><p class="lede">${esc(sentence(c.desc.length>240?c.desc.slice(0,238)+'...':c.desc))}</p><div class="set">${[...c.roles].map(r=>`<a class="chip" href="${to({role:r})}">${ROLE[r]}</a>`).join('')||'<span class="unknown">No source gives this character a role</span>'}</div>
    <div class="set"><button class="btn go big" data-do="castfav" data-k="castfav">${fav?'Remove favorite':'Favorite'}</button><button class="btn big" data-do="castsets" data-k="castsets">Collections</button><button class="btn big" data-do="castfix" data-k="castfix">Correct information</button></div></div></div></section>
  <div class="game"><div>
  <section class="panel stack"><h2>About ${esc(c.name)}</h2><p class="desc" data-bio="${id}">${esc(sentence(c.desc))||'<span class="soft">No source describes this character. You can write a description under Correct information.</span>'}</p><p class="soft small" id="biowait"></p>${c.wiki&&c.fix?.desc==null?`<p class="soft small" id="bioby" ${bios.get(id)?.text?'':'hidden'}>From ${src('https://en.wikipedia.org/wiki/'+enc(c.wiki.replace(/ /g,'_')),'Wikipedia')}, shared under CC BY-SA.</p>`:c.fix?.desc!=null?'<p class="soft small">Written by you.</p>':''}</section>
  <section class="stack"><div class="head"><h2>In your library <span class="soft num">${own.length}</span></h2><button class="btn" data-do="castaddgame" data-k="castaddgame">Add a game</button></div>${own.length?`<div class="grid">${own.flatMap(g=>g.own.slice(0,3).map(x=>gameCard(x,esc(say(g)||x.date.slice(0,4)||sysOf(x)[0])))).join('')}</div>`:'<p class="soft">None of your games has this character.</p>'}</section>
  <section class="panel stack"><h2>Every known game <span class="soft num">${gs.length}</span></h2>${gs.length?`<ul class="tight flat">${gs.map(g=>`<li><span class="num soft">${g.date.slice(0,4)||'?'}</span><div>${g.own.length?`<a href="#/game/${g.own[0].id}"><b>${esc(g.t)}</b></a>`:g.a?`<a href="#/article/${enc(g.a)}"><b>${esc(g.t)}</b></a>`:`<b>${esc(g.t)}</b>`}<span class="soft">${esc([say(g),g.sys.map(s=>(SYS[s]||SYS.other)[0]).slice(0,4).join(', '),g.own.length?'In your library':'',g.hand?'Added by you':''].filter(Boolean).join('. '))}</span></div><button class="link quiet" data-do="castnot" data-g="${esc(g.key)}" aria-label="${esc(c.name)} is not in ${esc(g.t)}">Not in it</button></li>`).join('')}</ul><p class="soft small">Oldest first. Whether a game is a sequel or a spin-off isn't recorded, so it isn't guessed here. Appearances outside games aren't listed.</p>`:'<p class="soft">No games yet.</p>'}</section>
  <section class="stack"><div class="head"><h2>Pictures</h2><button class="btn" data-do="castpic" data-k="castpic">Add a picture</button></div>${pics.length?`<div class="reel tall">${pics.map((p,n)=>`<figure data-drop><button data-do="castsee" data-n="${n}" aria-label="View ${esc(p.cap)}">${p.web?MUSEUM.hang(p.src,'<span class="wait"></span>'):`<img src="${esc(p.src)}" alt="">`}</button><figcaption>${p.mine?`Added by you <button class="link" data-do="castpicdrop" data-id="${p.id}">Remove</button>`:'From its Wikipedia article'} ${p.src==u?'<b>Portrait</b>':`<button class="link" data-do="castface" data-f="${p.mine?p.id:''}">Use as portrait</button>`}</figcaption></figure>`).join('')}</div>${u?'<button class="link" data-do="castface" data-f="none">Show no portrait</button>':''}`:`<p class="soft">${c.img&&!S.castArt?'Pictures from Wikipedia articles are switched off under Emulators.':'No verified picture is available for this character. You can add your own.'}</p>`}${c.img&&S.castArt&&S.autoArt?`<p class="soft small">The article's picture is usually promotional art that belongs to the game's publisher. It is loaded for you to look at and kept only on this PC. ${src(filePage(c),'Its source and rights')}</p>`:''}</section>
  ${near.length?`<section class="stack"><h2>Appears alongside</h2>${line(near.map(x=>x[1]),x=>n1(near.find(y=>y[1]==x)[0],'game')+' together')}</section>`:''}
  </div><div>
  <section class="panel stack"><h2>Facts</h2><dl>${cell('Role',roles(c.roles))}${cell('First appearance',esc(c.debut))}${cell('Series',c.series&&c.series.split(', ').map(s=>`<a class="link" href="${to({series:s,all:1})}">${esc(s)}</a>`).join(', '))}${cell('Created by',esc(c.by))}${cell('Earliest game here',first&&esc(first.t+(first.date?' ('+first.date.slice(0,4)+')':'')))}${cell('Its developer',esc(first?.dev))}${cell('Its publisher',esc(first?.pub))}${cell('Games on record',gs.length)}</dl>
    <p class="soft small">${c.own?'You added this character.':`From ${src('https://www.wikidata.org/wiki/'+id,'Wikidata')}${c.fix&&(c.fix.add.length||c.fix.drop.length||['name','desc','roles','series','debut','by'].some(k=>c.fix[k]!=null))?', with your corrections':''}.`}</p></section>
  <section class="stack"><h2><label for="castnote">Private notes</label></h2><textarea class="memo" id="castnote" data-id="${id}" maxlength="3000" placeholder="Only this profile sees these">${esc(S.castNotes[id]||'')}</textarea></section>
  ${sets.length?`<section class="panel stack"><h2>In your collections</h2><div class="chips">${sets.map(s=>`<a class="chip" href="#/castset/${s.id}">${esc(s.name)}</a>`).join('')}</div></section>`:''}
  ${c.own?'<section class="stack"><button class="btn" data-do="castdrop">Remove this character</button></section>':''}</div></div>`;
}
let last='';
async function visit(id){if(last==id||sample||!byId&&!S)return;last=id;if(S.castSeen[0]?.id==id)return;const r=await ask('castseen',{id});if(r?.games)S=r}
function castset(id){
  if(!base){load();return waiting()}
  const s=S.castSets.find(x=>x.id==id);if(!s)return '<section class="empty"><h1>That collection isn\'t here any more</h1><a class="btn go" href="#/characters">All characters</a></section>';
  const l=s.ids.map(one).filter(Boolean);
  return `<div class="head"><div><h1>${esc(s.name)}</h1><p>${n1(l.length,'character')}</p></div><div class="set"><button class="btn" data-do="castsetname" data-id="${id}">Rename</button><button class="btn" data-do="castsetdrop" data-id="${id}">Delete</button></div></div>${l.length?people(l):'<p class="soft">Nobody in here yet. Open a character and press Collections.</p>'}`;
}
/// The characters of one game, for its page.
function panel(g){
  if(sample)return'';if(!base){load();return failed?'':'<section class="stack"><h2>Characters</h2><p class="soft">Opening the encyclopedia...</p></section>'}
  const l=inGame(g),n=big[g.id]?200:10,a=artOf(g.wiki);
  return `<section class="stack" id="cast"><div class="head"><h2>Characters${l.length?` <span class="soft num">${l.length}</span>`:''}</h2>${a?'<button class="link" data-do="castmore" data-k="castmore">Look for more</button>':''}</div>${l.length?people(l.slice(0,n)):`<p class="soft">${a?'No characters are recorded for this game.':'This game isn\'t matched with an article yet, so its characters aren\'t known.'} You can add one yourself.</p>`}<div class="set">${l.length>10?`<button class="btn" data-do="castbig" data-k="castbig">${big[g.id]?'Show fewer':`Show all ${l.length}`}</button>`:''}<button class="link" data-do="castnew">Add a character</button></div></section>`;
}
const big={};
/// Favorite characters, for the profile.
function shelf(n,asList){
  if(!S.castFavs.length)return'';if(!base){load();return''}
  const l=S.castFavs.map(one).filter(Boolean).reverse().slice(0,n);if(!l.length)return'';
  return `<section class="stack"><div class="head"><h2>Favorite characters</h2><a class="link" href="${to({all:1,saved:'fav'})}">See them all</a></div>${asList?`<ul class="tight panel">${l.map(c=>`<li><span class="thumb">${face(c)}</span><div><a href="#/character/${c.id}"><b>${esc(c.name)}</b></a><span class="soft">${esc(c.series)}</span></div><span class="soft">${roles(c.roles.slice(0,1))}</span></li>`).join('')}</ul>`:line(l)}</section>`;
}

// ---------- changing things ----------
const here_=()=>route().id,put=(name,b)=>api(name,{id:here_(),...b});
const form=c=>`${field('name','Name',c?.name||'','required maxlength="100"')}<label class="f">Description<textarea name="desc" rows="4" maxlength="3000">${esc(c?.desc||'')}</textarea></label><div><b>Role</b><div class="ticks">${Object.entries(ROLE).map(([r,t])=>`<label class="check"><input type="checkbox" name="role${r}" ${c?.roles.includes(r)?'checked':''}> ${t}</label>`).join('')}</div></div>${field('series','Series',c?.series||'','maxlength="100"')}${field('debut','First appearance',c?.debut||'','maxlength="200"')}${field('by','Created by',c?.by||'','maxlength="200"')}`;
const read=f=>({name:f.name.trim(),desc:f.desc.trim(),series:f.series.trim(),debut:f.debut.trim(),by:f.by.trim(),roles:Object.keys(ROLE).filter(r=>f['role'+r]).join('')});
const pickGame=(t,go)=>{pop(t,`<input id="pickq" type="search" placeholder="Find a game" aria-label="Find a game" autocomplete="off"><div class="pickgames">${visible().sort(T).map(g=>`<label class="check" data-t="${esc(plain(g.title))}"><input type="checkbox" name="${g.id}"> <span>${esc(g.title)} <span class="soft">${esc(sysOf(g)[0])}</span></span></label>`).join('')}</div>`,'Add',go)};
document.addEventListener('submit',e=>{if(e.target.matches('[data-castform]')){e.preventDefault();$('#cq').blur()}});
const refilter=(k,v)=>{const f=params();if(v)f[k]=v;else delete f[k];limit_=60;history.replaceState(null,'',to(f));at=location.hash;return f};
let wait=0;
document.addEventListener('input',e=>{if(e.target.id!='cq')return;const was=Object.values(params()).some(Boolean),f=refilter('q',e.target.value.trim());clearTimeout(wait);wait=setTimeout(()=>{const box=$('#castfound');if(box&&Object.values(f).some(Boolean)){box.innerHTML=results(f);MUSEUM.after()}else{const p=$('#cq')?.selectionStart;draw(true);const i=$('#cq');i?.focus();i?.setSelectionRange(p,p)}},was?120:200)});
document.addEventListener('change',e=>{const k=e.target.dataset?.cq;if(k){refilter(k,e.target.value);draw(true)}else if(e.target.id=='castnote')api('castnote',{id:e.target.dataset.id,text:e.target.value})});
addEventListener('hashchange',()=>{last='';limit_=60});

return{pages:{characters,character,castset},panel,shelf,article,load,after:()=>bio(),everyone,owned,find,inGame,gamesOf,ready:()=>!!base,
  title:r=>r.page=='character'?base&&one(r.id)?.name||'Character':r.page=='castset'?S.castSets.find(x=>x.id==r.id)?.name||'Collection':'',
  seg:(k,v)=>{if(k=='castall')refilter('all',v)},
  acts:{
    castagain:()=>{failed=false;load();draw(true)},castrest:()=>{limit_+=120;draw(true)},castbig:()=>{big[here_()]=!big[here_()];draw(true)},
    castmore:async b=>{b.disabled=true;b.textContent='Looking...';const r=await api('castmore',{id:here_()});if(r){if(r.state)S=r.state;draw(true);say(r.found?`Found ${n1(r.found,'more character')}.`:'Wikidata has no others for this game.')}else draw(true)},
    castfav:()=>put('castfav',{on:!S.castFavs.includes(here_())}),
    castsee:b=>MUSEUM.show(gallery(one(here_())),+b.dataset.n),
    castsets:()=>{const id=here_();pop('Character collections',`${S.castSets.map(s=>`<label class="check"><input type="checkbox" name="${s.id}" ${s.ids.includes(id)?'checked':''}> ${esc(s.name)}</label>`).join('')}${field('+new',S.castSets.length?'Or start a new one':'Name your first collection','','maxlength="40"')}`,'Save',async f=>{for(const s of [...S.castSets])if(!!f[s.id]!=s.ids.includes(id)&&!await api('castsetput',{id,set:s.id,on:!!f[s.id]}))return;return f['+new'].trim()?api('castsetnew',{name:f['+new'],ids:[id]}):true})},
    castsetnew:()=>pop('New character collection',field('name','Name','','required maxlength="40"'),'Create',f=>api('castsetnew',{name:f.name,ids:[]})),
    castsetname:b=>pop('Rename collection',field('name','Name',S.castSets.find(s=>s.id==b.dataset.id).name,'required maxlength="40"'),'Rename',f=>api('castsetname',{set:b.dataset.id,name:f.name})),
    castsetdrop:b=>pop('Delete this collection?','<p>Only the collection goes. The characters stay in the encyclopedia.</p>','Delete',async()=>{const r=await api('castsetdrop',{set:b.dataset.id});if(r)location.replace('#/characters');return r}),
    castfix:()=>{const c=one(here_()),w=c.was||c;pop('Correct information',form(c)+`<p class="soft">What you write here stays, for every profile on this PC. Leave a field empty if it isn't known.</p>${c.fix&&!c.own?'<button type="button" class="link" data-do="castreset">Undo my corrections</button>':''}`,'Save',async f=>{const v=read(f),d={};for(const k in v)d[k]=!c.own&&v[k]==(w[k]||'')?null:v[k];const r=await put('castfix',d);bios.delete(c.id);return r})},
    castreset:()=>{$('#dlg').close();return put('castreset',{})},
    castnew:()=>{const g=route().page=='game'&&byId(here_());if(sample)return say('These are sample games. Connect an emulator to use your own.');pop('Add a character',form()+(g?`<p class="soft">They will be listed in ${esc(g.title)}.</p>`:'<p class="soft">You can add their games on their page.</p>'),'Add',async f=>{const r=await api('castnew',{...read(f),games:g?['g:'+g.id]:[]});if(r?.id){S=r.state;setTimeout(()=>location.hash='#/character/'+r.id,30)}return r})},
    castdrop:()=>pop('Remove this character?','<p>The character, its pictures here and everyone\'s notes about it are deleted. This can\'t be undone.</p>','Remove',async()=>{const id=here_(),r=await api('castdrop',{id});if(r)location.replace('#/characters');return r}),
    castaddgame:()=>pickGame('Which games is '+one(here_()).name+' in?',async f=>{for(const g of Object.keys(f)){const a=artOf(byId(g)?.wiki);if(!await put('castlink',{game:a?'a:'+a:'g:'+g,on:true}))return}return true}),
    castnot:b=>{const c=one(here_()),g=b.dataset.g;pop('Take this game off the list?',`<p>${esc(c.name)} will no longer be shown in this game. Undo my corrections, under Correct information, brings it back.</p>`,'Take it off',()=>put('castlink',{game:g,on:false}))},
    castpic:()=>{if(sample)return;choose('cast',{face:!faceOf(one(here_()))})},
    castface:b=>put('castface',{face:b.dataset.f}),
    castpicdrop:b=>pop('Remove this picture?','<p>The library\'s copy is deleted. Your original file stays where it is.</p>','Remove',()=>put('castpicdrop',{pic:b.dataset.id})),
  }};
})();
