'use strict';
// The wishlist: games to get one day. When one turns up in the library, the person decides what happens to it.
const WISHLIST=(()=>{
const PRI={3:'High',2:'Medium',1:'Low'},SORT={added:'Recently added',priority:'Priority',title:'Title',sys:'Console',genre:'Genre',year:'Release date'};
const KIND={why:'Why I want it',who:'Recommended by',where:'Where I found it',version:'Version to get',other:'Note'};
const IDEAS=['Games I Want to Play','Pokémon Games','Childhood Games','Must Play','Recommended by Friends'];
// app.js loads after this file, so its helpers can only be used once a page is drawn.
const samples=()=>[['Tanglewood','md','Platform','2018',3,'A young creature lost in the woods has to make it through the night.','Runs on a real Mega Drive too.'],['Goodboy Galaxy','gba','Platform','',2,'A space dog explores strange little planets.',''],['Dragonborne','gb','Role-Playing','',1,'A small role-playing game made for the original Game Boy.','']].map(([title,sys,genre,date,priority,desc,n],i)=>({id:'w'+i,title,sys,sysName:SYS[sys][0],art:'',artV:0,shot:0,priority,desc,genre,date,dev:'',pub:'',wiki:'',cats:i?[]:['k1'],notes:n?[{id:'n',kind:'why',text:n,at:new Date().toISOString()}]:[],edited:[],added:new Date(Date.now()-i*9*864e5).toISOString(),found:[],wait:false,looked:true}));
const V={sys:'',genre:'',priority:'',year:'',cat:'',sort:'added',q:''};let mock=null,picks=[],turn=0,wait=0;
const list=()=>{if(!mock){mock=samples();Object.assign(V,store('wishes'))}return sample?mock:S.wishes},cats=()=>sample?[{id:'k1',name:'Must Play'}]:S.wishCats,wish=id=>list().find(w=>w.id==id),con=w=>w.sys=='other'?'other:'+w.sysName:w.sys,short=w=>w.sys=='other'?w.sysName:sysOf(w)[0];
const waiting=()=>list().filter(w=>w.wait);
const prio=p=>`<span class="prio p${p}"><svg viewBox="0 0 14 12" aria-hidden="true"><path d="M0 8h3.500v4H0z"/><path d="M5.200 4h3.500v8H5.200z"/><path d="M10.400 0h3.500v12h-3.500z"/></svg>${PRI[p]} priority</span>`;
const thumb=w=>`<a class="mini" href="#/wish/${w.id}" tabindex="-1" aria-hidden="true">${cover(w)}</a>`;

// ---------- the list ----------
function shown(){
  const q=plain(V.q.trim()),o=w=>{const i=ORDER.indexOf(w.sys);return i<0||w.sys=='other'?99:i},cat=cats().some(c=>c.id==V.cat)?V.cat:'';
  return list().filter(w=>(!V.sys||con(w)==V.sys)&&(!V.genre||w.genre==V.genre)&&(!V.priority||w.priority==V.priority)&&(!V.year||w.date.slice(0,4)==V.year)&&(!cat||w.cats.includes(cat))&&(!q||plain([w.title,w.sysName,w.genre,w.dev,...w.notes.map(n=>n.text)].join(' ')).includes(q)))
    .sort({added:(a,b)=>b.added.localeCompare(a.added),priority:(a,b)=>b.priority-a.priority||T(a,b),title:T,sys:(a,b)=>o(a)-o(b)||abc.compare(a.sysName,b.sysName)||T(a,b),genre:(a,b)=>(a.genre?0:1)-(b.genre?0:1)||abc.compare(a.genre,b.genre)||T(a,b),year:(a,b)=>(a.date||'9').localeCompare(b.date||'9')||T(a,b)}[V.sort]||T);
}
const wcard=w=>`<article class="card wish"><a href="#/wish/${w.id}" data-k="w${w.id}">${KIT.frame(cover(w),w.sys,{glow:w.art=='box'?`/cover/${w.id}?v=${w.artV}`:''})}<span class="cap">${prio(w.priority)}<b>${esc(w.title)}</b><span class="soft">${esc([short(w),w.date&&when(w.date)].filter(Boolean).join(', '))}</span>${w.genre?`<span class="soft">${esc(w.genre)}</span>`:''}${w.found.length?'<span class="own">In your library</span>':''}${w.desc?`<span class="bit">${esc(w.desc.split('\n')[0])}</span>`:''}</span></a></article>`;
const grid=()=>{const l=shown();return l.length?`<div class="grid wishes">${l.slice(0,limit).map(wcard).join('')}</div>${l.length>limit?'<div class="more"></div>':''}`:`<div class="empty"><h2>${V.q?`Nothing on your wishlist matches “${esc(V.q)}”.`:'Nothing on your wishlist fits these filters.'}</h2><button class="btn" data-do="wishclear">Clear filters</button></div>`};
const offer=w=>{const g=byId(w.found[0]);return`<li>${thumb(w)}<div><b>${esc(w.title)}</b><p>${w.found.length>1?`${w.found.length} copies turned up`:'It turned up'} on your ${esc(g?sysOf(g)[0]:short(w))} shelf.</p></div><div class="set"><button class="btn go" data-do="wishmove" data-id="${w.id}">Move to library</button><button class="btn" data-do="wishkeep" data-id="${w.id}">Keep on wishlist</button></div></li>`};
function page(){
  const l=list();
  if(!l.length)return`<section class="empty"><h1>Your wishlist is empty</h1><p>Keep the games you'd like to get here, with who told you about them and how much you want them. When one lands in your library, I'll let you know.</p><button class="btn go big" data-do="wishadd" data-k="wishadd">Add your first game</button><p style="font-size:16px"><a class="link" href="#/archive">Find ideas in the museum</a></p></section>`;
  const w=waiting(),uniq=f=>[...new Set(l.map(f).filter(Boolean))],most=group(l,x=>x.sysName,()=>1)[0],sel=(k,t,o)=>`<select data-wf="${k}" data-k="wf${k}" aria-label="${t}" class="${V[k]?'on':''}">${opt('',t,V[k])}${o.map(x=>opt(x[0],x[1],V[k])).join('')}</select>`,cs=cats(),cat=cs.find(c=>c.id==V.cat),any=V.sys||V.genre||V.priority||V.year||cat||V.q,cons=[...new Map(l.map(x=>[con(x),x.sysName]))].sort((a,b)=>abc.compare(a[1],b[1]));
  return`<div class="head"><div><h1>Wishlist</h1><p>${n1(l.length,'game')} you'd like to have.${!sample&&S.wishMoved?` ${n1(S.wishMoved,'game has','games have')} made it to your library so far.`:''}</p></div><button class="btn go" data-do="wishadd" data-k="wishadd">Add a game</button></div>
  ${w.length?`<section class="panel stack arrived"><h2>${w.length==1?'This one is in your library now':'These are in your library now'}</h2><ul>${w.slice(0,20).map(offer).join('')}</ul>${w.length>20?`<p class="soft">And ${w.length-20} more after these.</p>`:''}<p class="soft">Moving takes a game off this list. Its notes and priority go along to its library page.</p></section>`:''}
  <div class="facts">${fact(l.length,l.length==1?'game wanted':'games wanted')}${fact(l.filter(x=>x.priority==3).length,'high priority')}${fact(esc(most[0]),`most wanted console, ${n1(most[1],'game')}`,'',1)}${fact(l.filter(x=>daysAgo(x.added)<=30).length,'added in the last 30 days')}${fact(l.filter(x=>x.found.length).length,'already in your library')}</div>
  <div class="stack"><div class="chips"><button class="chip" data-do="wishtab" data-id="" data-k="wtall" aria-pressed="${!cat}">Everything</button>${cs.map(c=>`<button class="chip" data-do="wishtab" data-id="${c.id}" data-k="wt${c.id}" aria-pressed="${c.id==V.cat}">${esc(c.name)} <span class="num">${l.filter(x=>x.cats.includes(c.id)).length}</span></button>`).join('')}<button class="chip" data-do="wishcat" data-k="wishcat">New category</button></div>
  ${cat?`<div class="set"><button class="link" data-do="wishcat" data-id="${cat.id}">Rename “${esc(cat.name)}”</button><button class="link" data-do="wishcatdrop" data-id="${cat.id}">Delete this category</button></div>`:''}
  <div class="filters"><input id="wishq" data-k="wishq" type="search" value="${esc(V.q)}" placeholder="Search your wishlist" aria-label="Search your wishlist" autocomplete="off">${sel('sys','Any console',cons)}${sel('genre','Any genre',uniq(x=>x.genre).sort(abc.compare).map(x=>[x,x]))}${sel('priority','Any priority',[3,2,1].map(p=>[p,PRI[p]]))}${sel('year','Any year',uniq(x=>x.date.slice(0,4)).sort().reverse().map(x=>[x,x]))}${any?'<button class="link" data-do="wishclear">Clear filters</button>':''}<span class="end"><label class="set">Sort by <select data-wf="sort" data-k="wfsort">${Object.entries(SORT).map(x=>opt(x[0],x[1],V.sort)).join('')}</select></label></span></div></div>
  <section id="wishes" aria-label="Wishlist games">${grid()}</section>`;
}

// ---------- one wish ----------
const noteList=(l,id)=>`<ul class="slips">${l.map(n=>`<li><small>${KIND[n.kind]||'Note'}</small><p>${esc(n.text)}</p>${id?`<div class="set"><button class="link" data-do="wishnote" data-note="${n.id}" data-k="wn${n.id}">Edit</button><button class="link" data-do="wishnotedrop" data-note="${n.id}">Remove</button></div>`:''}</li>`).join('')}</ul>`;
const article=w=>{const m=/\/wiki\/(.+)$/.exec(w.wiki||'');try{return m?decodeURIComponent(m[1]).replace(/_/g,' '):''}catch{return''}};
function one(id){
  const w=wish(id);if(!w)return`<section class="empty"><h1>That game isn't on your wishlist any more</h1><a class="btn go" href="#/wishlist">Back to the wishlist</a></section>`;
  const d=(t,v)=>`<dt>${t}</dt><dd>${v||'<span class="soft">Unknown</span>'}</dd>`,a=article(w),own=w.found.map(byId).filter(Boolean);
  return`<section class="top">${cover(w)}<div class="say"><p class="soft">On your wishlist since ${new Date(w.added).toLocaleDateString(undefined,{month:'long',day:'numeric',year:'numeric'})}</p><h1>${esc(w.title)}</h1><div class="set">${prio(w.priority)}<span class="soft">${esc([w.sysName,w.genre,w.date.slice(0,4)].filter(Boolean).join(', '))}</span></div><div class="set"><button class="btn big go" data-do="wishedit" data-k="wishedit">Edit</button>${a?`<a class="btn big" href="#/article/${encodeURIComponent(a)}">Museum page</a>`:''}<button class="btn big" data-do="wishdrop" data-k="wishdrop">Remove</button></div></div></section>
  ${own.length?`<section class="panel stack arrived"><h2>You have this one</h2><p>${own.map(g=>`<a class="link" href="#/game/${g.id}">${esc(g.title)}</a>`).join(', ')} is in your library.${w.wait?'':' You chose to keep the wish, so it stays here until you move it.'}</p><div class="set"><button class="btn go" data-do="wishmove" data-id="${w.id}">Move to library</button>${w.wait?`<button class="btn" data-do="wishkeep" data-id="${w.id}">Keep on wishlist</button>`:''}</div></section>`:''}
  <div class="game"><div><section class="panel stack"><h2>About</h2><p class="desc${w.desc?'':' soft'}">${esc(w.desc||(w.looked||sample?'No description yet. You can write one with Edit.':S.busy?'Looking for a description...':'Not looked up yet.'))}</p>${w.wiki&&w.desc&&!w.edited.includes('desc')?`<p class="soft" style="font-size:14px">From <button class="link" data-do="source" data-url="${esc(w.wiki)}">Wikipedia</button>, shared under CC BY-SA.</p>`:''}</section>
  <section class="panel stack"><div class="head"><h2>Notes</h2><button class="btn" data-do="wishnote" data-k="wishnote">Add a note</button></div>${w.notes.length?noteList(w.notes,w.id):'<p class="soft">Who recommended it, where you saw it, which version to look for.</p>'}</section></div>
  <div><section class="panel stack"><h2>How much do you want it?</h2><span class="seg pri" role="group" aria-label="Priority">${[1,2,3].map(p=>`<button data-do="wishpri" data-p="${p}" data-k="wp${p}" aria-pressed="${w.priority==p}">${PRI[p]}</button>`).join('')}</span><h3>Categories</h3><div class="chips">${cats().map(c=>`<button class="chip" data-do="wishin" data-id="${c.id}" data-k="wi${c.id}" aria-pressed="${w.cats.includes(c.id)}">${esc(c.name)}</button>`).join('')}<button class="chip" data-do="wishcat" data-add="1" data-k="wishcat">New category</button></div></section>
  <section class="panel stack"><h2>Details</h2><dl>${d('Released',w.date&&when(w.date))}${d('Developer',esc(w.dev))}${d('Publisher',esc(w.pub))}${d('Genre',esc(w.genre))}${d('Console',esc(w.sysName))}</dl><div class="set"><button class="btn" data-do="wishlook" data-k="wishlook" ${S.busy?'disabled':''}>Look up details</button><button class="btn" data-do="covers" data-k="covers">Change cover</button>${w.customArt?'<button class="btn" data-do="wishuncover">Reset cover</button>':''}</div></section></div></div>`;
}
/// Shown on a library game that came from the wishlist.
const past=g=>!g.wish?'':`<section class="panel stack"><div class="head"><h2>From your wishlist</h2><button class="link" data-do="wishforget">Remove this</button></div><p class="soft">Wished for on ${new Date(g.wish.added).toLocaleDateString(undefined,{month:'long',day:'numeric',year:'numeric'})}, ${PRI[g.wish.priority].toLowerCase()} priority${g.wish.cats.length?', in '+esc(g.wish.cats.join(', ')):''}.</p>${g.wish.notes.length?noteList(g.wish.notes):''}</section>`;

// ---------- adding and editing ----------
function form(w,from){
  const v=w||{title:from?.title||'',sys:from?.sys||'',sysName:'',priority:2,cats:V.cat?[V.cat]:[],date:'',dev:'',pub:'',genre:'',desc:''},cs=cats(),was=k=>`<input type="hidden" name="${k}Was" value="${esc(v[k])}">`;
  picks=[];
  pop(w?'Edit '+w.title:'Add to your wishlist',`<label class="f">Game<input name="title" id="wt" value="${esc(v.title)}" required maxlength="200" autocomplete="off" placeholder="Start typing its title"></label><div id="wpicks" class="picks" hidden></div>
  <label class="f">Console<select name="sys" id="wsys" required>${opt('','Choose a console',v.sys)}${S.systems.map(s=>opt(s.id,s.name,v.sys)).join('')}${opt('other','Another console',v.sys)}</select></label><label class="f" id="wother" ${v.sys=='other'?'':'hidden'}>Which one?<input name="sysName" value="${esc(v.sys=='other'?v.sysName:'')}" maxlength="40" autocomplete="off" placeholder="Switch, PlayStation 2..."></label>
  <fieldset class="pri3"><legend>Priority</legend>${[1,2,3].map(p=>`<label><input type="radio" name="priority" value="${p}" ${v.priority==p?'checked':''}>${prio(p).replace(' priority','')}</label>`).join('')}</fieldset>
  <div><b>Categories</b>${cs.length?`<div class="ticks">${cs.map(c=>`<label class="check"><input type="checkbox" name="cat-${c.id}" ${v.cats.includes(c.id)?'checked':''}> ${esc(c.name)}</label>`).join('')}</div>`:''}<input name="newCat" maxlength="40" autocomplete="off" list="wideas" placeholder="Start a new category" aria-label="Start a new category" style="width:100%;margin-top:6px"><datalist id="wideas">${IDEAS.filter(i=>!cs.some(c=>c.name==i)).map(i=>`<option value="${i}">`).join('')}</datalist></div>
  ${w?'':`<div class="noted"><label class="f">Note (optional)<textarea name="note" rows="2" maxlength="3000" placeholder="A friend swears by it..."></textarea></label><label class="f">What is it?<select name="noteKind">${Object.entries(KIND).map(k=>opt(k[0],k[1],'why')).join('')}</select></label></div>`}
  <details ${w?'open':''}><summary>${w?'Details':"Write the details myself"}</summary><div class="stack" style="padding-top:10px">${w?'':'<p class="soft">Leave these empty and I\'ll look them up, along with a cover.</p>'}${field('date','Release date',v.date,'maxlength="10" placeholder="2004-11-18, or just 2004"')}${field('dev','Developer',v.dev,'maxlength="120"')}${field('pub','Publisher',v.pub,'maxlength="120"')}${field('genre','Genre',v.genre,'maxlength="60"')}<label class="f">Description<textarea name="desc" rows="5" maxlength="4000">${esc(v.desc)}</textarea></label>${w?['date','dev','pub','genre','desc'].map(was).join(''):''}</div></details>`,w?'Save':'Add it',async f=>{
    const before=new Set(S.wishes.map(x=>x.id)),body={id:w?.id||'',cats:Object.keys(f).filter(k=>k.startsWith('cat-')).map(k=>k.slice(4))};for(const k in f)if(!k.startsWith('cat-'))body[k]=f[k];
    if(!w)for(const k of['date','dev','pub','genre','desc'])if(!body[k].trim())delete body[k];
    const r=await api('wishsave',body);if(!r||w)return r;
    const n=r.wishes.find(x=>!before.has(x.id));tell(n?.found.length?`${n.title} is on your wishlist. You already have it in your library, too.`:`${n?.title||'It'} is on your wishlist.`);return r;
  });
  if(!w&&!v.title)$('#wt').focus();else if(!w)$('#wsys').value?$('dialog .go').focus():$('#wsys').focus();
}
async function suggest(){
  const box=$('#wpicks'),q=$('#wt')?.value.trim();if(!box)return;const me=++turn;
  if(!q||q.length<2){box.hidden=true;return}
  const r=await ask('wishfind',{q,sys:$('#wsys').value=='other'?'':$('#wsys').value});if(me!=turn||!r||!$('#wpicks'))return;
  picks=r.list.filter(p=>plain(p.title)!=plain(q)||p.sys!=$('#wsys').value);$('#wpicks').hidden=!picks.length;
  $('#wpicks').innerHTML=picks.map((p,i)=>`<button type="button" data-do="wishpick" data-i="${i}"><b>${esc(p.title)}</b><span class="soft">${esc([p.sysName,p.year].filter(Boolean).join(', '))}${p.have?p.have=='wish'?', already on your wishlist':', already in your library':''}</span></button>`).join('');
}
const later=()=>{clearTimeout(wait);wait=setTimeout(suggest,220)};
document.addEventListener('input',e=>{if(e.target.id=='wt')later();if(e.target.id=='wishq'){V.q=e.target.value;limit=120;$('#wishes').innerHTML=grid()}});
document.addEventListener('change',e=>{const t=e.target;if(t.id=='wsys'){$('#wother').hidden=t.value!='other';if(t.value=='other')$('#wother input').focus();else if($('#wt').value)later()}else if(t.dataset?.wf)filter({[t.dataset.wf]:t.value})});
function filter(x){Object.assign(V,x);const{q,...keep}=V;store('wishes',keep);limit=120;draw(true)}

const here=()=>route().id,real=()=>{if(sample)say('This is a sample wishlist. Clear the sample games to start your own.');return!sample};
const tell=t=>setTimeout(()=>say(t),80); // once the pop-up has closed; messages go inside an open one
async function move(w,game){
  const g=byId(game);if(!await api('wishmove',{id:w.id,game}))return;
  tell(`${g.title} moved to your library.${w.notes.length?' Your notes are on its page.':''}`);if(route().page=='wish')location.replace('#/game/'+game);return true;
}
const acts={
  wishadd:b=>real()&&form(null,b.dataset.title?{title:b.dataset.title,sys:b.dataset.sys}:null),wishedit:()=>real()&&form(wish(here())),
  wishpick:b=>{const p=picks[+b.dataset.i];$('#wt').value=p.title;$('#wsys').value=p.sys;$('#wother').hidden=true;$('#wpicks').hidden=true;turn++;clearTimeout(wait)},
  wishtab:b=>filter({cat:b.dataset.id}),wishclear:()=>filter({sys:'',genre:'',priority:'',year:'',cat:'',q:''}),
  wishpri:b=>real()&&api('wishset',{id:here(),priority:+b.dataset.p}),wishin:b=>real()&&api('wishset',{id:here(),cat:b.dataset.id,on:b.getAttribute('aria-pressed')!='true'}),
  wishlook:async()=>{if(!real())return;const id=here(),was=JSON.stringify(wish(id));if(!await api('wishlook',{id}))return;await quiet();const w=wish(id),bare=o=>{const{looked,...x}=JSON.parse(o);return JSON.stringify(x)};if(w)say(!w.looked?S.infoNote||'Couldn\'t reach the sites I look things up on.':bare(JSON.stringify(w))==bare(was)?'Nothing new turned up. You can write the details yourself with Edit.':'Details updated.')},
  wishuncover:()=>api('wishuncover',{id:here()}),
  wishdrop:()=>{if(!real())return;const w=wish(here());pop(`Take ${w.title} off your wishlist?`,`<p>${w.notes.length?'Its notes go with it. ':''}This can't be undone.</p>`,'Remove it',async()=>{const r=await api('wishdrop',{id:w.id});if(r)location.replace('#/wishlist');return r})},
  wishnote:b=>{if(!real())return;const id=here(),n=wish(id).notes.find(x=>x.id==b.dataset.note);pop(n?'Edit note':'Add a note',`<label class="f">What is it?<select name="kind">${Object.entries(KIND).map(k=>opt(k[0],k[1],n?.kind||'why')).join('')}</select></label><label class="f">Note<textarea name="text" rows="5" maxlength="3000" required>${esc(n?.text||'')}</textarea></label>`,'Save',f=>api('wishnote',{id,note:n?.id||'',...f}))},
  wishnotedrop:b=>{if(!real())return;const id=here();pop('Remove this note?','<p>It can\'t be brought back.</p>','Remove',()=>api('wishnotedrop',{id,note:b.dataset.note}))},
  wishcat:b=>{if(!real())return;const c=cats().find(x=>x.id==b.dataset.id),id=b.dataset.add&&here();pop(c?'Rename category':'New category',`${field('name','Name',c?.name||'','required maxlength="40" list="wideas"')}<datalist id="wideas">${IDEAS.map(i=>`<option value="${i}">`).join('')}</datalist>`,c?'Rename':'Create',async f=>{const r=await api('wishcat',{id:c?.id||'',name:f.name});if(r&&!c){const n=r.wishCats.at(-1).id;if(id)return api('wishset',{id,cat:n,on:true})}return r})},
  wishcatdrop:b=>pop('Delete this category?','<p>Only the category goes. The games in it stay on your wishlist.</p>','Delete',async()=>{const r=await api('wishcatdrop',{id:b.dataset.id});if(r)filter({cat:''});return r}),
  wishkeep:async b=>{const t=wish(b.dataset.id).title;if(await api('wishkeep',{id:b.dataset.id}))say(`${t} stays on your wishlist.`)},
  wishmove:b=>{const w=wish(b.dataset.id),l=w.found.map(byId).filter(Boolean);if(l.length<2)return move(w,l[0]?.id||w.found[0]);
    pop('Which copy should get it?',`<p>You have more than one ${esc(w.title)}. Your notes and details go to the one you pick.</p><label class="f">Copy<select name="game">${l.map(g=>opt(g.id,`${g.title}${g.region?' ('+g.region+')':''}, ${g.path.split(LINUX?'/':'\\').pop()}`)).join('')}</select></label>`,'Move',f=>move(w,f.game))},
  wishforget:()=>{const id=here();pop('Remove this from the game\'s page?','<p>The wishlist date and notes go. The game stays in your library.</p>','Remove',()=>api('wishforget',{id}))},
};
/// For a museum page about a game that isn't in the library.
const button=(title,sys,art)=>{const w=list().find(x=>art&&article(x)==art||plain(x.title)==plain(title)&&(!sys||x.sys==sys));return w?`<a class="btn big" href="#/wish/${w.id}">On your wishlist</a>`:`<button class="btn big" data-do="wishadd" data-title="${esc(title)}" data-sys="${esc(sys||'')}" data-k="wishadd">Add to wishlist</button>`};
/// The bar across the top of every other page, until the person has answered.
function news(){
  const l=waiting(),p=route().page;if(!l.length||p=='wishlist'||p=='wish')return;
  return[l.length==1?`${l[0].title} from your wishlist is in your library now.`:`${l.length} games from your wishlist are in your library now.`,`<a href="#/${l.length==1?'wish/'+l[0].id:'wishlist'}">Move or keep</a>`];
}
return{pages:{wishlist:page,wish:one},acts,past,button,news,title:id=>wish(id)?.title||'Wishlist'};
})();
