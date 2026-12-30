'use strict';
// For You: suggestions worked out in this window from what the profile in use plays, rates, finishes and wishes for.
// Every card says why it is there, and only for reasons that are really true. Nothing about the person is sent anywhere.
const FORYOU=(()=>{
let K=null,going=false,memo=null,key='';
const texts={},asked=new Set(),open=new Set();

// Genres are written in many ways. Matching happens on these.
const FAMS=[['Fighting',/fight|beat.?em/i],['Racing',/rac|driv/i],['Sports',/sport|football|golf|tennis/i],['Music',/music|rhythm|danc/i],['Role-playing',/role|rpg|rogue/i],['Horror',/horror/i],['Puzzle',/puzzle|maze/i],['Strategy',/strateg|tactic/i],['Shooter',/shoot|run and gun/i],['Platform',/platform|metroidvania/i],['Simulation',/simulat/i],['Visual novel',/visual novel|interactive fiction/i],['Adventure',/adventure/i],['Party',/party|minigame/i],['Card game',/card|board/i],['Arcade',/arcade|pinball/i],['Action',/action/i]];
const fam=t=>t?FAMS.find(f=>f[1].test(t))?.[0]||'':'';
const tkey=t=>plain(t).replace(/&/g,'and').replace(/^(the|a|an) /,'').replace(/[^\p{L}\p{N}]+/gu,'');
const makers=(...l)=>[...new Set(l.flatMap(t=>(t||'').split(/,|;| and /)).map(x=>x.trim()).filter(x=>x.length>2))],mkey=t=>tkey(t).replace(/(inc|ltd|coltd|corporation|co|entertainment|interactive|games|software|studios?)+$/,'');
const a=w=>/^[aeiou]/i.test(w)?'an '+w:'a '+w,low=g=>g=='Role-playing'?'role-playing game':g=='Party'?'party game':g=='Shooter'?'shooter':g=='Visual novel'?'visual novel':g=='Card game'?'card or board game':g.toLowerCase()+' game',many=g=>low(g)+'s';
const and=l=>l.length<2?l.join(''):l.slice(0,-1).join(', ')+' and '+l.at(-1);

async function load(){if(K||going)return;going=true;const r=await ask('known');going=false;if(r){K=r.games;for(const g of K){g.fam=g.genre;g.ser=g.series?g.series.split('|'):[];g.tk=tkey(g.title);g.mk=makers(g.dev,g.pub).map(mkey).filter(Boolean)}memo=null;if(route().page=='foryou')draw(true)}}

// What a game says about someone's taste. Untouched games say nothing; low ratings speak against.
const weight=g=>{const aims=(g.aims||[]).filter(x=>x.done).length;return Math.log2(1+g.seconds/1800)*.8+(g.fav?3:0)+(g.rating?(g.rating-5)*.8:0)+(g.status=='full'?2.5:g.status=='done'?1.5:g.status=='playing'?1.2:0)+Math.min(1.5,aims*.5)};

function work(){
  const own=games(),day=dayKey(new Date()),shop=sample?null:STORE.data(),now=[S.me,sample,day,!!K,shop?.v,own.map(g=>[g.id,g.fav?1:0,g.rating,g.status,Math.floor(g.seconds/1800),g.genre,(g.aims||[]).filter(x=>x.done).length].join()).join('|')].join('#');
  if(memo&&key==now)return memo;key=now;
  const byT=new Map();for(const g of K)byT.has(g.tk)?byT.get(g.tk).push(g):byT.set(g.tk,[g]);
  const known=(t,sys)=>{const l=byT.get(tkey(t));return l&&(l.find(g=>g.sys.includes(sys))||l[0])};
  const have=new Set(),mine=[];
  for(const g of own){for(const t of[g.title,g.official])if(t)have.add(tkey(t));const k=known(g.title,g.sys)||g.official&&known(g.official,g.sys);if(k)have.add(k.tk);if(!g.hidden)mine.push({g,k,title:g.title,sys:g.sys,fam:fam(g.genre)||k?.fam||'',ser:k?.ser||[],mk:makers(g.dev,g.pub).map(mkey).concat(k?.mk||[]).filter(Boolean),names:makers(g.dev||k?.dev),w:weight(g),year:+(g.date||k?.date||'').slice(0,4)})}
  const wished=sample?[]:S.wishes,wish=new Set(wished.map(w=>tkey(w.title)));
  const wants=wished.map(w=>{const k=known(w.title,w.sys);return{wish:w,title:w.title,sys:w.sys,fam:fam(w.genre)||k?.fam||'',ser:k?.ser||[],mk:makers(w.dev,w.pub).map(mkey).concat(k?.mk||[]).filter(Boolean),names:makers(w.dev||k?.dev),w:1+w.priority*.5}});
  const taste=[...mine.filter(x=>x.w),...wants],tally=f=>{const m={};for(const x of taste)for(const v of new Set(f(x)))if(v)m[v]=(m[v]||0)+x.w;const top=Math.max(1,...Object.values(m));for(const v in m)m[v]/=top;return m},L={fam:tally(x=>[x.fam]),mk:tally(x=>x.mk),sys:tally(x=>[x.sys])};
  const ready=new Set(sample?[]:S.emus.flatMap(e=>e.missing?[]:e.plays)),onShelf=new Set(mine.map(x=>x.sys));

  // Everything that could be suggested: well-known games, and free ones from the Game Store.
  const pool=[],stock=new Map();
  for(const s of shop?.list||[])if(s.kind!='info'&&!s.demo){const t=tkey(s.title);stock.has(t)?stock.get(t).push(s):stock.set(t,[s])}
  const passed=t=>S.passed?.includes(t);
  const near=l=>[...l].sort((x,y)=>(L.sys[y]||0)-(L.sys[x]||0)||onShelf.has(y)-onShelf.has(x)||ready.has(y)-ready.has(x)||l.indexOf(x)-l.indexOf(y))[0];
  for(const g of K)if(!have.has(g.tk)&&!wish.has(g.tk)&&g.sys.length&&(!g.date||g.date<=day)){
    const sys=near(g.sys),i=g.sys.indexOf(sys),pic=g.covers[i]||g.covers.find(Boolean)||'';
    pool.push({key:'m:'+g.article,title:g.title,sys,year:+g.date.slice(0,4)||0,date:g.date,fam:g.fam,genre:g.fam,ser:g.ser,mk:g.mk,dev:g.dev,pic:pic&&'/museum/cover/'+pic,href:'#/article/'+encodeURIComponent(g.article),article:g.article,rank:g.rank,free:(stock.get(g.tk)||[]).find(s=>g.sys.includes(s.sys))});
  }
  for(const s of shop?.list||[]){const t=tkey(s.title);if(s.kind=='info'||s.demo||have.has(t)||wish.has(t)||byT.has(t))continue;pool.push({key:'s:'+s.id,title:s.title,sys:s.sys,year:+s.date.slice(0,4)||0,date:s.date,fam:fam(s.genre),genre:s.genre,ser:[],mk:makers(s.dev,s.pub).map(mkey).filter(Boolean),dev:s.dev,pic:s.pic&&'/store/'+s.pic,href:'#/storegame/'+encodeURIComponent(s.id),rank:0,small:true,free:s})}
  for(const c of pool){c.jit=hash(day+S.me+c.key)%1000/1000;c.fit=(L.fam[c.fam]||0)*3+Math.max(0,...c.mk.map(m=>L.mk[m]||0))*1.6+(L.sys[c.sys]||0)*1.4+(onShelf.has(c.sys)||ready.has(c.sys)?.5:0);c.fame=Math.min(1,Math.log10(1+c.rank)/1.9)}

  const used=new Set(),out=[],take=(l,n)=>{const r=[];for(const x of l){if(r.length>=n)break;if(used.has(x.c.key)||r.some(y=>y.c.title==x.c.title))continue;r.push(x)}for(const x of r)used.add(x.c.key);return r};
  const add=(id,title,text,l,n=12)=>{const r=take(l,n);if(r.length)out.push({id,title,text,list:r});return r.length};
  const likes=mine.filter(x=>x.w>0).sort((x,y)=>y.w-x.w),played=likes.filter(x=>x.g.seconds>=600||isDone(x.g)||x.g.status=='playing').sort((x,y)=>(y.w+(y.g.status=='playing'?2:0)+(y.g.last&&daysAgo(y.g.last)<30?2:0))-(x.w+(x.g.status=='playing'?2:0)+(x.g.last&&daysAgo(x.g.last)<30?2:0)));
  // What a game shares with one of yours, in words, and how much that is worth.
  const share=(c,x)=>{const m=c.mk.find(m=>x.mk.includes(m)),who=m&&(makers(c.dev).find(n=>mkey(n)==m)||x.names.find(n=>mkey(n)==m)),f=c.fam&&c.fam==x.fam,y=c.year&&x.year&&Math.abs(c.year-x.year)<=4,s=c.sys==x.sys;return{n:(f?3:0)+(m?2.5:0)+(s?1:0)+(y?.6:0),ok:f&&(m||s||y)||m&&s,why:[f?a(low(c.fam)):'',who?'by '+who:'',s&&!who?'for the '+sysOf(c)[0]:''].filter(Boolean).join(' ')||(who?'by '+who:'')}};

  // 6. Series first, so their games aren't used up elsewhere. Shown in the order people asked for further down.
  const series=[],runs=new Map();for(const x of[...likes,...mine.filter(x=>!x.w)])for(const s of x.ser)if(!runs.has(s))runs.set(s,x);
  for(const[s,x]of runs){const next=pool.filter(c=>c.ser.includes(s)).sort((p,q)=>(p.date||'9').localeCompare(q.date||'9')),after=next.filter(c=>c.year>=x.year&&x.year),best=(after.length?after:next).slice(0,3);for(const c of best)series.push({c,s:x.w*2+c.fame-(best.indexOf(c)*.6),why:`${isDone(x.g)?'You finished':x.g.seconds>=600?'You play':'You have'} ${x.title}. ${after.includes(c)?'This came later in':'This is also part of'} the ${s} series.`})}
  const six=take(series.sort((x,y)=>y.s-x.s),12);

  // 1. Because you played
  for(const x of played.slice(0,3)){const l=[];for(const c of pool){const s=share(c,x);if(s.ok)l.push({c,s:s.n+c.fit*.5+c.fame*1.4+c.jit*.5,why:`Like ${x.title}, ${s.why}.`})}add('played-'+x.g.id,'Because You Played '+x.title,`${[x.g.seconds>=600?hours(x.g.seconds)+' played':'',x.g.rating?`rated ${x.g.rating} out of 10`:'',isDone(x.g)?'completed':x.g.status=='playing'?'in progress':''].filter(Boolean).join(', ')}.`.replace(/^./,m=>m.toUpperCase()),l.sort((p,q)=>q.s-p.s),8)}
  // 2. Favourites: games marked or rated highly, and the genres and consoles they add up to
  const favs=likes.filter(x=>x.g.fav||x.g.rating>=8);
  if(favs.length){const l=[];for(const c of pool){let b=null;for(const x of favs){const s=share(c,x);if(s.ok&&(!b||s.n+x.w*.1>b.n))b={n:s.n+x.w*.1,x,why:s.why}}if(b)l.push({c,s:b.n+c.fame*1.2+c.jit*.7,why:`${b.x.g.fav?`${b.x.title} is one of your favourites`:`You rated ${b.x.title} ${b.x.g.rating} out of 10`}. This is ${/^by /.test(b.why)?'also ':'also '}${b.why}.`})}add('favs','Based on Your Favourites',`From ${and([...favs.slice(0,3).map(x=>x.title),...favs.length>3?[favs.length-3+' more']:[]])}.`,l.sort((p,q)=>q.s-p.s))}
  // 3. Hidden gems: little written about, or made by a small team and given away
  const top=Object.entries(L.fam).filter(x=>x[1]>.25).sort((x,y)=>y[1]-x[1]).map(x=>x[0]);
  const gem=l=>{const had=new Set();return l.sort((p,q)=>q.s-p.s).filter(({c})=>{const k=c.ser[0]||tkey(c.title).slice(0,9);return!had.has(k)&&had.add(k)})},liked=c=>top.length?top.includes(c.fam):c.fam,also=c=>top.length?`, and you like ${many(c.fam)}`:'',peak=Math.max(...K.map(g=>g.rank)),
    small=gem(pool.filter(c=>c.small&&c.pic&&c.free.kind!='page'&&liked(c)).map(c=>({c,s:c.fit+c.jit*1.6,why:`A small free game${c.dev?' by '+c.dev:''}${also(c)}.`}))),quiet=gem(pool.filter(c=>!c.small&&c.pic&&c.rank<=14&&liked(c)).map(c=>({c,s:c.fit+c.jit*1.6,why:`Less talked about: ${c.rank} languages of Wikipedia cover it, while the most famous game has ${peak}${also(c)}.`})));
  add('gems','Hidden Gems','Free games by small teams, and lesser-known ones, in the genres you like.',Array.from({length:Math.max(small.length,quiet.length)},(_,i)=>[quiet[i],small[i]]).flat().filter(Boolean));
  // 4. Something new: genres and consoles without any play time
  const tried=new Set(mine.filter(x=>x.g.seconds>=600||x.g.last||x.g.status).map(x=>x.fam)),triedS=new Set(mine.filter(x=>x.g.seconds>=600||x.g.last||x.g.status).map(x=>x.sys)),fresh=[];
  if(tried.size){const seen={};for(const c of pool.filter(c=>c.fam&&!tried.has(c.fam)||!triedS.has(c.sys)&&!c.small).sort((p,q)=>q.fame+q.jit*.5-p.fame-p.jit*.5)){const g=c.fam&&!tried.has(c.fam),k=g?c.fam:c.sys;if((seen[k]=(seen[k]||0)+1)>2)continue;fresh.push({c,s:0,why:g?`You haven't played ${a(low(c.fam))} here yet.${c.rank>=20?' This is one of the best known.':''}`:`You haven't played anything for the ${sysLong(c.sys)} here yet.`})}}
  add('new','Explore Something New','Outside what you usually play.',fresh);
  // 5. You might like: everything together
  add('might','You Might Like',taste.length?'Going by everything you play, rate and wish for.':'Play, rate or favourite a few games and these will be about you. Until then, some of the best known.',pool.map(c=>{const m=c.mk.filter(m=>L.mk[m]>.3).map(m=>makers(c.dev).find(n=>mkey(n)==m)).find(Boolean),bits=[L.fam[c.fam]>.2?many(c.fam):'',m?'games by '+m:'',L.sys[c.sys]>.3?`the ${sysOf(c)[0]}`:''].filter(Boolean);return{c,s:taste.length?c.fit+c.fame*1.6+c.jit*.8:c.fame+c.jit*.3+(ready.has(c.sys)||onShelf.has(c.sys)?.6:0),why:bits.length?`You like ${and(bits)}.`:`One of the better known games for the ${sysOf(c)[0]}.`}}).filter(x=>!taste.length||x.c.fit>1).sort((p,q)=>q.s-p.s));
  if(six.length)out.push({id:'series','title':'Continue Your Series',text:'More from series you already have a game of.',list:six});
  // Games you own are kept apart from the rest.
  const shelf=mine.filter(x=>!x.g.seconds&&!x.g.last&&!x.g.status&&!x.g.need).map(x=>({g:x.g,s:(L.fam[x.fam]||0)*3+Math.max(0,...x.mk.map(m=>L.mk[m]||0))*1.6+(L.sys[x.sys]||0)+hash(day+x.g.id)%1000/1000})).sort((p,q)=>q.s-p.s).slice(0,10).map(x=>x.g);
  return memo={rows:out,shelf,any:taste.length>0,passed};
}

const pict=c=>c.pic?`<span class="case box" data-fyp="${esc(c.key)}"><img src="${c.pic}" alt="" loading="lazy"></span>`:noArt(c);
document.addEventListener('error',e=>{const b=e.target.closest?.('[data-fyp]');if(!b||!memo)return;const x=memo.rows.flatMap(r=>r.list).find(x=>x.c.key==b.dataset.fyp);if(x)b.outerHTML=noArt(x.c)},true);
function tile({c,why}){
  const f=c.free,get=f&&f.kind!='page',there=f?'#/storegame/'+encodeURIComponent(f.id):'',t=texts[c.key];
  return`<article class="panel rec"><a class="pic" href="${c.href}" tabindex="-1" aria-hidden="true">${pict(c)}</a><div class="what"><h3><a href="${c.href}" data-k="fy${esc(c.key)}">${esc(c.title)}</a></h3><p class="soft">${esc([sysOf(c)[0],c.year||'',c.genre].filter(Boolean).join(', '))}</p><p class="why">${esc(why)}</p><p class="blurb" data-blurb="${esc(c.key)}">${esc(t||'')}</p><p class="standing ${get?'good':''}">${get?'Free in the Game Store':f?'Free on its maker\'s page':'Not in the Game Store'}</p></div>
  <div class="set"><a class="btn" href="${c.href}">View details</a>${f?`<a class="btn" href="${there}">${get?'Get it free':'Where to get it'}</a>`:''}${WISHLIST.button(c.title,c.sys,c.article).replace('btn big','btn').replace('data-k="wishadd"',`data-k="fw${esc(c.key)}"`)}<button class="link" data-do="fypass" data-key="${esc(c.key)}" data-t="${esc(c.title)}" aria-label="Not interested in ${esc(c.title)}">Not interested</button></div></article>`;
}
function page(){
  const head=`<div class="head"><div><h1>For You</h1><p>${sample?'Suggestions for the sample games.':`Picked from what ${S.look.name?esc(S.look.name):'you'} ${S.look.name?'plays, rates, finishes and wishes':'play, rate, finish and wish'} for. It is worked out on this PC and changes a little every day.`}</p></div>${S.passed?.length&&!sample?`<button class="btn" data-do="fyback" data-k="fyback">${n1(S.passed.length,'dismissed game')}</button>`:''}</div>`;
  if(!K){load();return head+`<div class="ghosts" aria-label="Loading"><i></i><i></i><i></i></div>`}
  const w=work(),rows=w.rows.map(r=>({...r,list:r.list.filter(x=>!w.passed(x.c.key))})).filter(r=>r.list.length);
  return head+(w.any?'':`<p class="hint">There is nothing to go by yet. Play, rate, finish or favourite some games, or put a few on your wishlist, and this page becomes yours.</p>`)+rows.map(r=>{const all=open.has(r.id),l=all?r.list:r.list.slice(0,3);return`<section class="stack"><div class="head"><div><h2>${esc(r.title)}</h2><p class="soft">${esc(r.text)}</p></div>${r.list.length>3?`<button class="btn" data-do="fymore" data-id="${esc(r.id)}" data-k="fm${esc(r.id)}">${all?'Show fewer':'Show more'}</button>`:''}</div><div class="recs">${l.map(tile).join('')}</div></section>`}).join('')
  +(w.shelf.length?`<section class="stack"><div><h2>Already on Your Shelf</h2><p class="soft">Games you have but haven't started, closest to your taste first.</p></div>${row(w.shelf)}</section>`:'')
  +`<p class="soft small">Genres and series come from Wikidata, descriptions from <button class="link" data-do="help" data-site="source" data-url="https://en.wikipedia.org">Wikipedia</button> (CC BY-SA) or the game's own makers, and covers from the libretro collection. A game marked “Not in the Game Store” has no free and legitimate download that I know of.</p>`;
}
// Descriptions follow once the page is up, only for the cards that show.
async function after(){
  if(route().page!='foryou'||!K)return;
  const l=$$('[data-blurb]').map(e=>e.dataset.blurb).filter(k=>!(k in texts)&&!asked.has(k));if(!l.length)return;l.forEach(k=>asked.add(k));
  const r=await ask('blurbs',{keys:l});if(!r)return;for(const x of r.list)texts[x.key]=x.text;
  for(const e of $$('[data-blurb]'))if(texts[e.dataset.blurb]&&!e.textContent)e.textContent=texts[e.dataset.blurb];
}
const name=k=>{const s=k.slice(2);return k[0]=='m'?K?.find(g=>g.article==s)?.title||s:STORE.data()?.list.find(g=>g.id==s)?.title||'A game from the store'};
return{pages:{foryou:page},after,
  acts:{
    fymore:b=>{open.has(b.dataset.id)?open.delete(b.dataset.id):open.add(b.dataset.id);draw(true)},
    fypass:async b=>{const t=b.dataset.t;if(await api('pass',{key:b.dataset.key}))say(`${t} won't be suggested again. “Dismissed games” at the top brings it back.`)},
    fyback:()=>pop('Dismissed games',`<p class="soft">These aren't suggested to you any more.</p><ul class="links">${[...S.passed].reverse().slice(0,200).map(k=>`<li><span>${esc(name(k))}</span><button type="button" class="x" data-do="fyundo" data-key="${esc(k)}">Bring back</button></li>`).join('')}</ul>`,'Bring them all back',()=>api('unpass',{key:''})),
    fyundo:async b=>{const li=b.closest('li');if(await api('unpass',{key:b.dataset.key}))li.remove()},
  }};
})();
