'use strict';
// Two games side by side. Everything shown is what the library already knows; what it doesn't know says so.
const COMPARE=(()=>{
let onlyDiff=false;
const ids=()=>{const r=route();return[r.id=='-'?'':r.id,r.id2=='-'?'':r.id2]},go=(a,b)=>{const h='#/compare/'+(a||'-')+'/'+(b||'-');route().page=='compare'?location.replace(h):location.hash=h};
const NONE='<span class="none">Not available</span>';
// name, value to show, value to compare, and for numbers what to say about the larger one
const ROWS=[
  ['Title',g=>esc(g.title),g=>plain(g.title)],['Console',g=>esc(g.sysName),g=>g.sysName],['Released',g=>g.date&&when(g.date),g=>g.date],['Developer',g=>esc(g.dev),g=>g.dev.toLowerCase()],['Publisher',g=>esc(g.pub),g=>g.pub.toLowerCase()],['Genre',g=>esc(g.genre),g=>g.genre.toLowerCase()],
  ['Your rating',g=>g.rating?`<b class="num">${g.rating}</b> out of 10`:'',g=>g.rating,'Higher','Not rated yet'],['Play time',g=>g.seconds>=30?time(g.seconds):'',g=>g.seconds>=30?Math.round(g.seconds/60):0,'More','None yet'],['Completion',g=>status(g),g=>g.status],['Last played',g=>g.last?ago(g.last):'',g=>g.last.slice(0,10),'','Never']];
const slot=(g,i)=>g?`<article class="side">${`<a href="#/game/${g.id}" tabindex="-1" aria-hidden="true">${cover(g)}</a>`}<h2><a href="#/game/${g.id}">${esc(g.title)}</a></h2><p class="soft">${esc(sysOf(g)[0])}</p><div class="set"><button class="btn" data-do="cmppick" data-i="${i}" data-k="cp${i}">Change</button><button class="btn" data-do="cmpdrop" data-i="${i}" data-k="cd${i}">Remove</button></div></article>`
  :`<article class="side bare"><button data-do="cmppick" data-i="${i}" data-k="cp${i}"><svg viewBox="0 0 48 48" class="kit" aria-hidden="true"><path d="M24 12v24M12 24h24"/></svg><b>Choose ${i?'the second':'the first'} game</b></button></article>`;
function page(){
  const g=ids().map(byId),[a,b]=g,full=a&&b;
  g.forEach(x=>x&&!abouts[x.id]&&!sample&&fetchAbout(x.id));
  let same=0;
  const rows=ROWS.map(([t,show,key,more,none])=>{
    const v=g.map(x=>x&&show(x)),k=g.map(x=>x&&key(x)),known=full&&k.every(x=>x||t=='Completion'),eq=full&&k[0]===k[1];if(eq)same++;if(onlyDiff&&eq)return'';
    const top=known&&more&&!eq?k[0]>k[1]?0:1:-1;
    return`<tr class="${full?eq?'same':'diff':''}"><th scope="row">${t}</th>${[0,1].map(i=>`<td>${g[i]?v[i]||(none?`<span class="none">${none}</span>`:NONE):''}${top==i?` <span class="tag">${more}</span>`:''}</td>`).join('')}</tr>`}).join('');
  const desc=x=>x?sample?NONE:abouts[x.id]?esc(abouts[x.id].desc)||NONE:'<span class="soft">Looking it up...</span>':'';
  return`<div class="head"><div><h1>Compare games</h1><p>${full?same==ROWS.length?'These two are alike in every way listed here.':`${ROWS.length-same} of ${ROWS.length} things differ. Those are marked.`:'Pick two games from your library.'}</p></div>${full?`<label class="check"><input type="checkbox" id="cmpdiff" data-k="cmpdiff" ${onlyDiff?'checked':''}> Only show differences</label><button class="btn" data-do="cmpswap" data-k="cmpswap">Swap sides</button>`:''}</div>
  <section class="versus">${slot(a,0)}<span class="vs" aria-hidden="true">vs</span>${slot(b,1)}</section>
  ${a||b?`<section class="panel scroll"><table class="cmp"><thead><tr><td></td><th scope="col">${a?esc(a.title):''}</th><th scope="col">${b?esc(b.title):''}</th></tr></thead><tbody>${rows}<tr class="long"><th scope="row">Description</th><td>${desc(a)}</td><td>${desc(b)}</td></tr></tbody></table></section>`:''}`;
}
const asked=new Set();
async function fetchAbout(id){if(asked.has(id))return;asked.add(id);const g=byId(id),r=await ask('about',{id});asked.delete(id);if(r&&g){abouts[id]={...r,at:g.looked+g.edited.join()+g.date+g.dev};if(route().page=='compare')draw(true)}}
/// A searchable list of games to choose one from.
function choose(title,not,then,none){
  const l=visible().filter(g=>g.id!=not).sort(T);
  pop(title,`<input id="pickq" type="search" placeholder="Find a game" aria-label="Find a game" autocomplete="off"><div class="pickgames one">${none?`<label data-t=""><button type="button" data-game=""><span class="thumb"></span><span>${none}</span></button></label>`:''}${l.map(g=>`<label data-t="${esc(plain(g.title+' '+sysOf(g)[0]))}"><button type="button" data-game="${g.id}"><span class="thumb">${cover(g)}</span><span>${esc(g.title)} <span class="soft">${esc(sysOf(g)[0])}</span></span></button></label>`).join('')||'<p class="soft">There is nothing else to choose yet.</p>'}</div>`,'Close',()=>true);
  $('#dlg [data-do=shut]').remove();$('#dlg .pickgames').onclick=e=>{const b=e.target.closest('[data-game]');if(b){$('#dlg').close();then(b.dataset.game)}};$('#pickq').focus();
}
document.addEventListener('change',e=>{if(e.target.id=='cmpdiff'){onlyDiff=e.target.checked;draw(true)}});
return{page,choose,acts:{
  compare:b=>go(b.dataset.id,''),cmpswap:()=>{const[a,b]=ids();go(b,a)},cmpdrop:b=>{const l=ids();l[+b.dataset.i]='';go(...l)},
  cmppick:b=>{const l=ids(),i=+b.dataset.i;choose('Choose a game',l[1-i],id=>{l[i]=id;go(...l)})}}};
})();
