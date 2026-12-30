'use strict';
// Things fetched only when a page needs them, and again when their version changes.
const NEED=(()=>{
const got={},going={};
return(name,v,body)=>{
  const c=got[name];
  if((!c||c.v!==v)&&!going[name]){going[name]=true;ask(name,body).then(r=>{going[name]=false;got[name]={v,r:r||c?.r,bad:!r};typing()||$('dialog[open]')?dirty=true:draw(true)})}
  return c?.r;
};
})();

// Profiles, achievements, the activity feed and reviews.
const PEOPLE=(()=>{
const long=iso=>new Date(iso).toLocaleDateString(undefined,{month:'long',day:'numeric',year:'numeric'});
const mock=()=>{if(sample)say('These are sample games. Clear them to use your own library.');return sample};

// ---------- achievements ----------
const CATS=['Milestones','Play time','Completion','Collection','Consoles'],TIER={1:'Bronze',2:'Silver',3:'Gold'};
let show='all';
const goals=()=>NEED('achievements',S.print)?.list;
const badge=(g,s)=>`<span class="badge t${g.tier}${g.at?'':' shut'}" style="--s:${s}px"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="${esc(g.icon)}"/></svg></span>`;
const amount=(v,g)=>g.unit=='hours'?(v>=10||v==Math.floor(v)?Math.floor(v):v.toFixed(1)):Math.floor(v).toLocaleString();
const meter=(v,top,label)=>`<span class="meter" role="progressbar" aria-label="${esc(label)}" aria-valuemin="0" aria-valuemax="${top}" aria-valuenow="${v}"><i style="--v:${top?Math.min(100,v/top*100):0}%"></i></span>`;
const goal=g=>`<li class="goal${g.at?' got':''}">${badge(g,64)}<div><b>${esc(g.name)}</b><p>${esc(g.how)}</p><p class="soft">${esc(g.about)}</p>${g.at?`<p class="when">Unlocked ${long(g.at)}</p>`:`<div class="far">${meter(g.value,g.target,g.name)}<span class="num">${amount(g.value,g)} of ${amount(g.target,g)} ${g.unit}</span></div>`}</div><small>${TIER[g.tier]}</small></li>`;
function achievements(){
  const l=goals();if(!l)return wait('Achievements','Counting everything up...');
  const n=l.filter(g=>g.at).length,cats=[...new Set([...CATS,...l.map(g=>g.cat)])],fits=g=>show=='all'||(show=='got')==!!g.at;
  const near=l.filter(g=>!g.at&&g.value>0).sort((a,b)=>b.value/b.target-a.value/a.target).slice(0,3);
  return`<div class="head"><div><h1>Achievements</h1><p>Counted from what you really play, finish and collect.</p></div>${seg('goals',show,[['all','All'],['got','Unlocked'],['shut','Locked']])}</div>
  <section class="panel tally"><b class="num">${n} of ${l.length}</b><div><span>unlocked${S.look.name?' by '+esc(S.look.name):''}</span>${meter(n,l.length,'Achievements unlocked')}</div><span class="num">${pct(n,l.length)}%</span></section>
  ${near.length&&show!='got'?`<section class="stack"><h2>Almost there</h2><ul class="goals">${near.map(goal).join('')}</ul></section>`:''}
  ${cats.map(c=>{const all=l.filter(g=>g.cat==c),x=all.filter(fits);return x.length?`<section class="stack"><h2>${esc(c)} <span class="soft num">${all.filter(g=>g.at).length} of ${all.length}</span></h2><ul class="goals">${x.map(goal).join('')}</ul></section>`:''}).join('')||''}
  ${l.some(fits)?'':`<p class="soft">${show=='got'?'None yet. Launch a game and the first one is yours.':'You have them all.'}</p>`}`;
}
const wait=(t,p)=>`<div class="head"><div><h1>${t}</h1><p>${p}</p></div></div><div class="ghosts" aria-hidden="true"><i></i><i></i><i></i></div>`;

// A card slides in for each new one. They are marked as seen only once they have been shown.
const line=[],shown=new Set();let busy=false;
async function cheer(){
  const l=S.fresh.filter(id=>!shown.has(id));if(!l.length)return;l.forEach(id=>shown.add(id));
  const r=await ask('achievements');if(!r){l.forEach(id=>shown.delete(id));return}
  const g=l.map(id=>r.list.find(x=>x.id==id)).filter(Boolean);
  if(g.length>3)line.push({t:`${g.length} achievements unlocked`,p:g.slice(0,3).map(x=>x.name).join(', ')+' and more',g:g[0]});else g.forEach(x=>line.push({t:x.name,p:x.how,g:x}));
  ask('wonseen',{ids:l});if(!busy)next();
}
function next(){
  const x=line.shift(),e=$('#cheer');busy=!!x;if(!x){e.hidden=true;return}
  e.innerHTML=`<a href="#/achievements">${badge({...x.g,at:1},56)}<span><small>Achievement unlocked</small><b>${esc(x.t)}</b><span>${esc(x.p)}</span></span></a>`;e.hidden=true;void e.offsetWidth;e.hidden=false;
  setTimeout(()=>{e.hidden=true;setTimeout(next,250)},6000);
}

// ---------- activity ----------
const KIND={play:'Played',done:'Completed',add:'New games',won:'Achievements',rate:'Ratings and reviews',collect:'Collections',aim:'Goals'},kindOf=k=>k=='full'?'done':k=='review'?'rate':k;
let kind='',most=60;
const feed=()=>sample?{hide:[],list:[]}:NEED('feed',S.feedV);
const words=x=>{switch(x.kind){
  case'play':return on({id:x.game})&&!x.seconds?'Playing now':x.seconds?`Played for ${hours(Math.max(60,x.seconds))}`:'Started';
  case'done':return'Completed';case'full':return'Completed 100%';
  case'add':return 'Added to the library';
  case'won':return'Achievement unlocked. '+x.text;
  case'rate':return`${x.text?'Changed the rating to':'Rated'} ${x.n} out of 10`;
  case'review':return`${x.link?'Rewrote the review':'Wrote a review'}${x.text?`: “${x.text}”`:''}`;
  case'aim':return'Goal completed: '+x.text;
  case'collect':return'Added to '+x.text}return''};
function entry(x,full){
  const g=byId(x.game),got=x.kind=='won'&&goals()?.find(a=>a.id==x.link),many=x.games?.map(byId).filter(Boolean)||[],href=x.kind=='won'?'#/achievements':g?'#/game/'+g.id:x.kind=='collect'?'#/collection/'+x.link:many.length?'#/collection/added':'',name=esc(x.title||n1(x.n,'game'));
  return`<li>${x.kind=='won'?badge(got?{...got,at:1}:{tier:1,at:1,icon:''},44):`<span class="thumb">${g?cover(g):many.length?cover(many[0]):''}</span>`}<div>${href?`<a href="${href}"><b>${name}</b></a>`:`<b>${name}</b>`}<br><span class="soft">${esc(words(x))}</span>${many.length>1?`<span class="minis">${many.map(cover).join('')}</span>`:''}</div><time class="num" datetime="${esc(x.at)}" title="${esc(new Date(x.at).toLocaleString())}">${new Date(x.at).toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'})}</time>${full?`<button class="x" data-do="feeddrop" data-id="${esc(x.id)}" aria-label="Remove ${name} from your activity" title="Remove this">&times;</button>`:''}</li>`;
}
function activity(){
  const f=feed();if(!f)return wait('Activity','Looking back...');
  const all=f.list.filter(x=>!f.hide.includes(kindOf(x.kind)));if(kind&&f.hide.includes(kind))kind='';
  const l=all.filter(x=>!kind||kindOf(x.kind)==kind),days=new Map();for(const x of l.slice(0,most)){const k=dayKey(new Date(x.at));days.has(k)?days.get(k).push(x):days.set(k,[x])}
  return`<div class="head"><div><h1>Activity</h1><p>${S.look.name?`What ${esc(S.look.name)} has been up to`:"What you've been up to"}, newest first.</p></div><button class="btn" data-do="feedkinds" data-k="feedkinds">Choose what shows</button>${f.list.length?'<button class="btn" data-do="feedclear" data-k="feedclear">Clear</button>':''}</div>
  <div class="chips" role="group" aria-label="Show"><button class="chip" data-do="feedkind" data-kind="" data-k="fk" aria-pressed="${!kind}">Everything <span class="num">${all.length}</span></button>${Object.entries(KIND).filter(([k])=>!f.hide.includes(k)).map(([k,t])=>`<button class="chip" data-do="feedkind" data-kind="${k}" data-k="fk${k}" aria-pressed="${kind==k}">${t} <span class="num">${all.filter(x=>kindOf(x.kind)==k).length}</span></button>`).join('')}</div>
  ${l.length?`<section class="stack feed" style="gap:26px">${[...days.values()].map(d=>`<div class="day"><h3>${ago(d[0].at)}</h3><ul>${d.map(x=>entry(x,1)).join('')}</ul></div>`).join('')}</section>${l.length>most?'<button class="btn" data-do="feedmore" style="justify-self:start">Show earlier activity</button>':''}`:`<p class="soft">${sample?'Sample games leave no activity.':kind?'Nothing of this kind yet.':'Nothing here yet. Play, finish or rate a game and it shows up.'}</p>`}
  ${f.hide.length?`<p class="soft">Hidden: ${f.hide.map(k=>KIND[k].toLowerCase()).join(', ')}.</p>`:''}`;
}

// ---------- reviews ----------
function review(g){
  const has=g.review||g.reviewTitle;
  return`<section class="panel stack" id="review"><div class="head"><h2>Your review</h2>${has?'<span class="set"><button class="link" data-do="review" data-k="review">Edit</button><button class="link" data-do="reviewdrop">Delete</button></span>':''}</div>${has?`<article class="review">${g.rating?`<span class="score" aria-label="Your rating: ${g.rating} out of 10"><b class="num">${g.rating}</b><small>out of 10</small></span>`:''}<div>${g.reviewTitle?`<h3>${esc(g.reviewTitle)}</h3>`:''}${g.review?`<p class="desc">${esc(g.review)}</p>`:''}${g.reviewAt?`<p class="soft">Written ${long(g.reviewAt)}</p>`:''}</div></article>`:`<p class="soft">What did you think of it? This is just for you and stays on this PC.</p><button class="btn" data-do="review" data-k="review" style="justify-self:start">Write a review</button>`}</section>`;
}

// ---------- on the profile ----------
const parts={
  won(n,asList){
    const l=goals(),got=(l||[]).filter(g=>g.at).sort((a,b)=>b.at.localeCompare(a.at)||b.tier-a.tier);
    return`<section class="panel stack"><div class="head"><h2>Achievements${l?` <span class="soft num">${got.length} of ${l.length}</span>`:''}</h2><a class="link" href="#/achievements">See them all</a></div>${l?meter(got.length,l.length,'Achievements unlocked'):''}${!got.length?'<p class="soft">Launch a game and the first one is yours.</p>':asList?`<ul class="goals">${got.slice(0,n).map(goal).join('')}</ul>`:`<ul class="case-row">${got.slice(0,n).map(g=>`<li data-tip="${esc(g.how+'\nUnlocked '+long(g.at))}">${badge(g,62)}<span>${esc(g.name)}</span></li>`).join('')}</ul>`}</section>`;
  },
  activity(n){
    const f=feed(),all=(f?.list||[]).filter(x=>!f.hide.includes(kindOf(x.kind))).slice(0,n);
    return`<section class="panel stack"><div class="head"><h2>Activity</h2><a class="link" href="#/activity">See it all</a></div>${all.length?`<ul class="feed short">${all.map(x=>entry(x)).join('')}</ul>`:'<p class="soft">Nothing here yet. Play, finish or rate a game and it shows up.</p>'}</section>`;
  },
  reviews(n,asList){
    const said=visible().filter(g=>g.review||g.reviewTitle).sort((a,b)=>b.reviewAt.localeCompare(a.reviewAt)).slice(0,n);
    return said.length?`<section class="stack"><h2>Latest reviews</h2><div class="${asList?'stack':'half'}">${said.map(g=>`<a class="panel said" href="#/game/${g.id}">${cover(g)}<div><b>${esc(g.reviewTitle||g.title)}</b><p class="soft">${esc(g.title)}${g.rating?`, ${g.rating} out of 10`:''}</p><p class="bit">${esc(g.review)}</p></div></a>`).join('')}</div></section>`:'';
  },
};
// ---------- switching ----------
const small=(p,s)=>p.id==S.me?face(s,S.look):`<span class="hex" style="--s:${s}px;background:${p.accent};color:${contrast('#ffffff',p.accent)>=contrast('#14100a',p.accent)?'#fff':'#14100a'}">${p.meV?`<img src="/look/face/${p.id}?v=${p.meV}" alt="">`:p.name?esc([...p.name][0].toUpperCase()):MAN}</span>`;
function chooser(){
  pop('Profiles',`<p class="soft">Everyone shares the games. Play time, ratings, reviews, notes, collections, wishlist, playlists, achievements and looks are each profile's own.</p><ul class="who-list">${S.people.map(p=>`<li><button type="button" data-do="profileuse" data-id="${p.id}" ${p.id==S.me?'aria-current="true"':''}>${small(p,46)}<b>${esc(p.name||'You')}</b>${p.id==S.me?'<span class="soft">In use</span>':''}</button>${p.id==S.me?'':`<button type="button" class="x" data-do="profiledrop" data-id="${p.id}" aria-label="Delete ${esc(p.name||'this profile')}">Delete</button>`}</li>`).join('')}</ul>${field('name','Add a profile','','maxlength="24" placeholder="Name"')}`,'Add profile',async f=>{if(!f.name.trim()){say('Write a name for the new profile.');return}return change('profilenew',{name:f.name})});
}
async function change(name,body){
  if(draft)acts.cancellook();await saveMemo();
  const r=await api(name,body);if(!r)return;
  MUSIC.stop();$('#dlg').open&&$('#dlg').close();line.length=0;draw();scrollTo(0,0);setTimeout(()=>say(`Hello${S.look.name?', '+S.look.name:''}.`),80);return r;
}

return{
  pages:{achievements,activity},review,parts,cheer,
  seg:(n,v)=>{if(n!='goals')return;show=v;return true},
  acts:{
    profiles:()=>mock()||chooser(),profileuse:b=>b.dataset.id==S.me?$('#dlg').close():change('profileuse',{id:b.dataset.id}),
    profiledrop:b=>{const p=S.people.find(x=>x.id==b.dataset.id);pop(`Delete ${p.name||'this profile'}?`,"<p>Its play time, ratings, reviews, notes, collections, wishlist, playlists and achievements go with it. This can't be undone. Your games stay where they are.</p>",'Delete profile',async()=>{const r=await api('profiledrop',{id:p.id});if(r)setTimeout(()=>say('Deleted.'),80);return r})},
    feedkind:b=>{kind=b.dataset.kind;most=60;draw(true)},feedmore:()=>{most+=100;draw(true)},feeddrop:b=>api('feeddrop',{id:b.dataset.id}),
    feedclear:()=>mock()||pop(kind?`Clear “${KIND[kind]}” from your activity?`:'Clear your activity?',"<p>Only the list goes. Play time, ratings, reviews, collections and achievements all stay. This can't be undone.</p>",'Clear',()=>api('feedclear',{kind})),
    feedkinds:()=>{if(mock())return;const f=feed();pop('Choose what shows',`<p class="soft">What you untick is still kept, so you can bring it back.</p><div>${Object.entries(KIND).map(([k,t])=>`<label class="check"><input type="checkbox" name="${k}" ${f?.hide.includes(k)?'':'checked'}> ${t}</label>`).join('')}</div>`,'Save',x=>api('feedhide',{kinds:Object.keys(KIND).filter(k=>!x[k])}))},
    review:()=>{if(mock())return;const g=byId(route().id);pop(g.review||g.reviewTitle?'Edit your review':'Review '+g.title,`<label class="f">Your rating<select name="rating">${opt(0,'No rating',g.rating)}${[10,9,8,7,6,5,4,3,2,1].map(n=>opt(n,n+' out of 10',g.rating)).join('')}</select></label>${field('reviewTitle','Title (optional)',g.reviewTitle,'maxlength="120"')}<label class="f">Review<textarea name="review" rows="9" maxlength="10000" placeholder="What stayed with you?">${esc(g.review)}</textarea></label>`,'Save',f=>{if(!f.review.trim()&&!f.reviewTitle.trim()){say('Write something first.');return}return api('game',{id:g.id,review:f.review,reviewTitle:f.reviewTitle,rating:+f.rating})})},
    reviewdrop:()=>{const g=byId(route().id);pop('Delete your review?',`<p>${g.rating?'Your rating stays. ':''}The text can't be brought back.</p>`,'Delete',()=>api('game',{id:g.id,review:'',reviewTitle:''}))},
  }};
})();
