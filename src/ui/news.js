'use strict';
// News about the games in the library, from the feeds publishers offer. Every card names its source and links to the original.
const NEWS=(()=>{
let N=null,state='',q='',kind='',scope='mine',of='';
const real=g=>N.list.filter(a=>a.games.includes(g)),about=a=>a.games.map(byId).filter(g=>g&&!g.hidden);
async function load(again){
  if(state=='busy')return;state='busy';if(again&&route().page=='news')draw(true);
  const was=N?.at,r=await ask('news',{again:!!again}).catch(()=>null);state=r?'':'bad';if(r){N=r;of=S.me+S.games.length}
  if(route().page=='news'){typing()?$('#cards').innerHTML=cards():draw(true);if(again)say(!r||N.failed.length==N.sources.length?"Couldn't reach any news site. Check that you're online.":N.at==was?'That was checked a moment ago. Try again in two minutes.':'News is up to date.')}
}
function shown(){
  const g=route().id,w=plain(q.trim()).split(/\s+/);
  return N.list.filter(a=>(g?a.games.includes(g):scope=='all'||about(a).length)&&(!kind||a.official==(kind=='official'))&&(!q.trim()||(s=>w.every(x=>s.includes(x)))(plain([a.title,a.text,a.source,...about(a).map(x=>x.title)].join(' ')))));
}
const date=a=>a.at?`<time datetime="${esc(a.at)}">${daysAgo(a.at)<7&&daysAgo(a.at)>=0?ago(a.at):new Date(a.at).toLocaleDateString(undefined,{month:'long',day:'numeric',year:'numeric'})}</time>`:'<span>Date not given</span>';
const card=a=>{const g=about(a),here=route().id,main=g.find(x=>x.id==here)||g[0];return`<article class="story${a.official?' official':''}">${main?`<a class="pic" href="#/game/${main.id}" tabindex="-1" aria-hidden="true">${cover(main)}</a>`:''}<div><p class="by"><span class="kind">${a.official?'Official announcement':'Gaming press'}</span><b>${esc(a.source)}</b>${date(a)}</p><h2><button data-do="source" data-url="${esc(a.url)}" data-k="s${a.id}">${esc(a.title)}</button></h2><p class="sum">${a.text?esc(a.text):'<span class="soft">The site gave no summary.</span>'}</p>${g.length?`<p class="chips">${g.slice(0,4).map(x=>`<a class="chip" href="#/news/${x.id}">${esc(x.title)}</a>`).join('')}</p>`:''}<button class="link" data-do="source" data-url="${esc(a.url)}">Read it on ${esc(a.source)}</button></div></article>`};
function cards(){
  const l=shown(),g=byId(route().id);
  if(l.length)return`<div class="stories">${l.slice(0,limit).map(card).join('')}</div>${l.length>limit?'<div class="more"></div>':''}`;
  const off=N.failed.length==N.sources.length;
  return`<div class="empty"><h2>${off?"The news can't be reached right now.":q.trim()||kind?'No news matches that.':g?`No news about ${esc(g.title)} right now.`:visible().length?'No news about your games right now.':'No games yet to look for news about.'}</h2><p>${off?"Check that you're online, then try again.":q.trim()||kind?'Try fewer words, or clear the filters.':'Older games make the news less often. Articles are kept as they come in, so look back now and then.'}</p><div class="set">${off?'<button class="btn go" data-do="newsagain">Try again</button>':q.trim()||kind?'<button class="btn" data-do="newsclear">Clear filters</button>':scope=='mine'||g?'<button class="btn go" data-do="newsall">See all gaming news</button>':''}</div></div>`;
}
function page(){
  const g=byId(route().id),head=(p,b='')=>`<div class="head"><div><h1>${g?'News about '+esc(g.title):'Gaming news'}</h1><p>${p}</p></div>${b}</div>`;
  if(sample)return head('Sample games have no news. Clear them to see news about your own.');
  if((!N||of!=S.me+S.games.length)&&!state)setTimeout(()=>load(),0);
  if(!N)return state=='bad'?head('Something went wrong while fetching the news.')+'<section class="empty"><h2>The news can\'t be reached right now.</h2><button class="btn go" data-do="newsagain">Try again</button></section>':head('Asking the news sites. This takes a few seconds.')+`<div class="stories" aria-busy="true">${'<div class="story ghost" aria-hidden="true"><i></i><div><i></i><i></i><i></i></div></div>'.repeat(6)}</div>`;
  const mine=[...new Map(N.list.flatMap(about).map(x=>[x.id,x])).values()].sort(T);if(g&&!mine.includes(g))mine.unshift(g);
  const some=N.failed.length&&N.failed.length<N.sources.length;
  return`${head(`${N.at?`Checked ${daysAgo(N.at)?ago(N.at).toLowerCase():'at '+new Date(N.at).toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'})}`:'Not checked yet'}, from ${N.sources.length} sites.`,`<button class="btn" data-do="newsagain" data-k="newsagain" ${state=='busy'?'disabled':''}>${state=='busy'?'Checking...':'Check again'}</button>`)}
  <div class="filters"><span class="seg" role="group" aria-label="Which news">${[['mine','Your games'],['all','All gaming news']].map(([k,t])=>`<button data-do="newsscope" data-v="${k}" data-k="ns${k}" aria-pressed="${!g&&scope==k}">${t}</button>`).join('')}</span><select id="newsgame" data-k="newsgame" aria-label="News about one game" class="${g?'on':''}">${opt('','Any game',g?.id||'')}${mine.map(x=>opt(x.id,`${x.title} (${real(x.id).length})`,g?.id)).join('')}</select><select id="newskind" data-k="newskind" aria-label="Kind of source" class="${kind?'on':''}">${opt('','Any source',kind)}${opt('official','Official announcements',kind)}${opt('press','Gaming press',kind)}</select><input id="nq" data-k="nq" type="search" value="${esc(q)}" placeholder="Search the news" aria-label="Search the news" autocomplete="off"></div>
  ${some?`<p class="hint">No answer from ${esc(N.failed.join(', '))} this time. The rest is up to date.</p>`:''}
  <section id="cards" aria-label="Articles" aria-live="polite">${cards()}</section>
  <p class="soft small">Headlines and summaries are quoted from each site's own feed. Official means PlayStation Blog or Xbox Wire, the platforms' own sites. Feeds are fetched whole and matched with your games on this PC, so no site is told what you own.</p>`;
}
document.addEventListener('input',e=>{if(e.target.id=='nq'){q=e.target.value;limit=120;$('#cards').innerHTML=cards()}});
document.addEventListener('change',e=>{if(e.target.id=='newsgame')location.hash='#/news'+(e.target.value?'/'+e.target.value:'');else if(e.target.id=='newskind'){kind=e.target.value;limit=120;draw(true)}});
return{page,acts:{newsagain:()=>load(true),newsclear:()=>{q='';kind='';draw(true)},newsall:()=>{scope='all';q='';kind='';route().id?location.hash='#/news':draw(true)},newsscope:b=>{scope=b.dataset.v;limit=120;route().id?location.hash='#/news':draw(true)}}};
})();
