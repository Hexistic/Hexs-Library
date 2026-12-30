'use strict';
// The Library Health Checker: scans, the report and the repairs. The checks themselves are in Health.cs.
const HEALTH=(()=>{
const CATS={files:['Game files','Missing, damaged and doubled files, and folders that can\'t be reached'],details:['Details','Games without a developer, genre, date or description'],art:['Pictures','Missing, broken or wrong covers, screenshots and profile pictures'],emus:['Emulators','Programs that moved, games nothing can open, and newer versions'],store:['Game Store','Pages of downloaded games that no longer exist']};
const LEVEL={3:['Serious','Stops games from being played'],2:['Worth a look','Something doesn\'t work as it should'],1:['Minor','Something is missing']};
// What several issues of one kind are called together.
const KIND={missing:'Missing game files',folder:'Folders that can\'t be reached',damaged:'Damaged files',copy:'The same file twice',alike:'Several versions of one game',details:'Missing details',brokencover:'Broken covers',nocover:'Games without a cover',unchecked:'Covers that haven\'t been checked',wrongcover:'Covers that belong to another game',samecover:'Two games with one cover',shot:'Missing screenshots',ownpic:'Missing museum pictures',wishcover:'Missing wishlist covers',face:'Missing profile pictures',background:'Missing backgrounds',emugone:'Emulators that are gone',notit:'Unexpected programs',coregone:'Missing cores',old:'Newer versions',consolepick:'Choices that no longer work',gamepick:'Choices that no longer work',noemu:'Games without an emulator',format:'Formats the emulator doesn\'t open',fails:'Games known to stop working',closed:'Games that closed straight away',unlisted:'Games the store no longer lists',deadpage:'Store pages that are gone'};
const FIX={look:'Look for it',pick:'Choose the file',folder:'Choose where it is now',again:'Look again',dropfolder:'Remove the folder',reveal:'Show file',info:'Look it up',cover:'Find a cover',page:'Choose a cover',shot:'Fetch it again',picdrop:'Take the frame down',wish:'Fetch the cover',clearlook:'Go on without it',emufind:'Find it for me',emupick:'Show me where it is',emudrop:'Disconnect',core:'Choose by console',default:'Choose automatically',unlink:'Take the link off',source:'Update the source'};
let R=null,cat='',level='',open=new Set(),timer=0,asking=false,heard=null,hidden=false,doing='';
const redraw=()=>{if(route().page=='health')$('dialog[open]')?dirty=true:draw(true)};
async function load(){
  if(asking)return;asking=true;const r=await ask('health');asking=false;if(!r)return;
  take(r);if(r.running||r.busy)watch();
}
function take(r){const was=R;R=r;if(heard!=null&&r.saidNo!=heard&&r.said)say(r.said);heard=r.saidNo;if(!was||was.v!=r.v||was.busy!=r.busy||r.running)redraw()}
function watch(){clearTimeout(timer);timer=setTimeout(()=>route().page=='health'||R?.running?load():0,900)}
const seen=()=>(R?.list||[]).filter(i=>hidden==R.quiet.includes(i.id));
const count=l=>new Set(l.flatMap(i=>[i.game,...i.games]).filter(Boolean)).size;
const tag=n=>`<span class="lvl l${n}">${LEVEL[n][0]}</span>`;

function issue(i){
  const off=doing||R.running||R.busy?'disabled':'',gs=(i.games||[]).map(byId).filter(Boolean),g=byId(i.game),b=how=>how=='page'?g?`<a class="btn" href="#/game/${g.id}">Open its page</a>`:'':how=='none'||how=='hide'?'':`<button class="btn" data-do="hfix" data-how="${how}" data-id="${i.id}" data-k="hf${i.id}${how}" ${off}>${doing==i.id+how?'Working on it...':i.kind=='wrongcover'&&how=='cover'?'Use the right one':i.kind=='unchecked'&&how=='cover'?'Check it':i.kind=='brokencover'&&how=='cover'?i.own?'Use the collection\'s':'Fetch it again':FIX[how]}</button>`;
  return`<li class="issue">${g?`<a class="thumb" href="#/game/${g.id}" tabindex="-1" aria-hidden="true">${cover(g)}</a>`:'<span class="thumb"></span>'}<div><b>${g?`<a href="#/game/${g.id}">${esc(i.title)}</a>`:esc(i.title)}</b><p>${esc(i.text)}</p>${i.hint?`<p class="soft">${esc(i.hint)}</p>`:''}${i.path&&i.path.includes('\\')?`<p class="path">${esc(i.path)}</p>`:''}
  ${i.fixes.includes('hide')?`<ul class="twins">${gs.map(x=>`<li><span>${esc(x.path)}<small>${[size(x.size),x.seconds>=30?hours(x.seconds)+' played':'Not played'].join(', ')}</small></span><button class="link" data-do="hhide" data-id="${i.id}" data-game="${x.id}" ${off}>Take off the shelf</button></li>`).join('')}</ul>`:gs.length>0&&!g?`<div class="chips">${gs.slice(0,8).map(x=>`<a class="chip" href="#/game/${x.id}">${esc(x.title)}</a>`).join('')}${gs.length>8?`<span class="soft">and ${gs.length-8} more</span>`:''}</div>`:''}
  <div class="set">${i.fixes.map(b).join('')}${i.link&&i.link!='game/'+i.game?`<a class="link" href="#/${esc(i.link)}">${i.link.startsWith('storegame')?'Game Store page':i.link.startsWith('emulator')?'Emulator Center':i.link=='profile'?'Your profile':i.link.startsWith('wish/')?'Its wishlist page':'Open the page'}</a>`:i.link?`<a class="link" href="#/${esc(i.link)}">Open its page</a>`:''}<button class="link quiet" data-do="hquiet" data-id="${i.id}" data-on="${hidden?'':1}">${hidden?'Show this again':'Ignore'}</button></div></div></li>`;
}
function group([kind,l]){
  const full=open.has(kind)||l.length<=6,some=full?l:l.slice(0,4),off=doing||R.running||R.busy?'disabled':'',all=kind=='details'?['info','Look them all up']:kind=='nocover'||kind=='wrongcover'||kind=='unchecked'||kind=='brokencover'?['covers','Fix them all']:null,can=l.filter(i=>!i.own);
  return`<section class="panel stack"><div class="head"><div><h2>${KIND[kind]||kind} <span class="soft num">${l.length}</span></h2></div>${tag(l[0].level)}${all&&can.length>1?`<button class="btn" data-do="hmany" data-how="${all[0]}" data-kind="${kind}" data-k="hm${kind}" ${off}>${all[1]}</button>`:''}</div>
  <ul class="issues">${some.map(issue).join('')}</ul>${full&&l.length<=6?'':`<button class="btn" data-do="hopen" data-kind="${kind}" data-k="ho${kind}" style="justify-self:start">${full?'Show fewer':`Show all ${l.length}`}</button>`}</section>`;
}

function page(){
  if(sample)return`<div class="head"><div><h1>Library Health</h1><p>These are sample games, so there is nothing to check. Connect an emulator to use your own.</p></div></div>`;
  if(!R){load();return`<div class="head"><div><h1>Library Health</h1></div></div><div class="ghosts" aria-label="Loading"><i></i><i></i></div>`}
  const all=seen(),l=all.filter(i=>(!cat||i.cat==cat)&&(!level||i.level==level)),kinds=new Map(),ran=Object.values(R.at).sort(),off=R.running?'disabled':'';
  for(const i of l)kinds.has(i.kind)?kinds.get(i.kind).push(i):kinds.set(i.kind,[i]);
  const n=k=>all.filter(i=>i.level==k).length;
  return`<div class="head"><div><h1>Library Health</h1><p>Looks for things that are missing, broken or out of place. A scan only looks: nothing changes until you choose a repair, and your game files are never deleted.</p></div>${R.running?'<button class="btn" data-do="hstop" data-k="hstop">Stop</button>':`<button class="btn go" data-do="hscan" data-k="hscan">Scan everything</button>`}</div>
  ${R.running?`<section class="panel stack" role="status"><div class="head"><h2>Checking ${CATS[R.cat][0].toLowerCase()}</h2><span class="num soft">${R.total?`${Math.min(R.done+1,R.total).toLocaleString()} of ${R.total.toLocaleString()}`:''}</span></div><span class="meter" role="progressbar" aria-label="Scan progress" aria-valuemin="0" aria-valuemax="${R.total||1}" aria-valuenow="${R.done}"><i style="--v:${R.total?R.done/R.total*100:0}%"></i></span><p class="soft what">${esc(R.what||'Getting started')}</p></section>`:''}
  <section class="checks">${Object.entries(CATS).map(([k,[t,d]])=>{const x=all.filter(i=>i.cat==k).length,at=R.at[k];return`<div class="panel check-card"><h3>${t}</h3><p class="soft">${d}</p><p class="standing ${at?x?'new':'good':''}">${R.running&&R.cat==k?'Checking now':at?x?n1(x,'issue'):'Nothing wrong':'Not checked yet'}</p>${at?`<p class="soft small">${n1(R.looked[k]||0,k=='emus'?'thing':k=='store'?'page':'game')} checked ${ago(at).toLowerCase()}</p>`:''}${R.notes[k]?`<p class="soft small">${esc(R.notes[k])}</p>`:''}<button class="btn" data-do="hscan" data-cat="${k}" data-k="hs${k}" aria-label="Scan ${t.toLowerCase()}" ${off}>Scan this</button></div>`}).join('')}</section>
  ${ran.length?`<section class="facts">${fact(all.length,all.length==1?'issue in total':'issues in total')}${[3,2,1].map(k=>`<div class="fact" data-tip="${LEVEL[k][1]}"><span class="num">${n(k)}</span><span>${LEVEL[k][0].toLowerCase()}</span></div>`).join('')}${fact(count(all),count(all)==1?'game affected':'games affected')}</section>
  <div class="filters"><select data-h="cat" data-k="hcat" aria-label="Category">${opt('','Every category',cat)}${Object.entries(CATS).map(([k,t])=>opt(k,t[0],cat)).join('')}</select><select data-h="level" data-k="hlevel" aria-label="How serious">${opt('','Any seriousness',level)}${[3,2,1].map(k=>opt(k,LEVEL[k][0],level)).join('')}</select>${R.quiet.length?`<button class="link" data-do="hquiets">${hidden?'Back to the report':n1(R.quiet.length,'ignored issue')}</button>`:''}</div>
  ${kinds.size?[...kinds].map(group).join(''):`<section class="empty"><h2>${hidden?'Nothing is ignored here.':cat||level?'Nothing here matches.':Object.keys(CATS).every(k=>R.at[k])?'Everything looks fine.':'Nothing wrong in what was checked.'}</h2></section>`}`:R.running?'':`<section class="empty"><h2>Nothing has been checked yet</h2><p>A full scan of a small library takes a few seconds. It reads your files, and asks the emulators' and the store's own sites about versions and pages.</p></section>`}`;
}

async function fix(i,how,x){
  doing=i.id+how;redraw();const r=await ask('healthfix',{id:i.id,how,...x});doing='';
  if(r?.found){load();return pop('Found it',`<p>${esc(i.title)} seems to be here now:</p><p class="path">${esc(r.found)}</p><p class="soft">Its play time, rating and notes go with it. If the folder isn't one of your game folders yet, it is added.</p>`,'Use this file',async()=>{const k=await ask('healthfix',{id:i.id,how:'use',path:r.found});if(k?.say)setTimeout(()=>say(k.say),80);await api('state');load();return k})}
  if(r?.say)say(r.say);
  if(r&&!r.cancelled)await api('state');
  await load();if(r?.ok)watch();redraw();
}
// Repairs that take something away, or replace something the person chose, are asked about first.
const ASK={dropfolder:['Remove this folder?','Its games leave the shelf. Their play time and notes are remembered, and the files are not touched.','Remove'],emudrop:['Disconnect it?','It is taken off the list. Nothing on your PC is deleted, and you can connect it again.','Disconnect'],picdrop:['Take the empty frame down?','Its caption goes with it. This can\'t be undone.','Take it down'],unlink:['Take the link off?','The game stays. Its page no longer points to the Game Store.','Take it off'],clearlook:['Go on without it?','The profile stops looking for this picture. You can choose another at any time.','Go on without it']};
return{pages:{health:page},
  acts:{
    hscan:async b=>{const r=await ask('healthscan',{cats:b.dataset.cat?[b.dataset.cat]:[]});if(r){hidden=false;take(r);watch();draw(true)}},hstop:async()=>{await ask('healthstop');watch()},
    hopen:b=>{open.has(b.dataset.kind)?open.delete(b.dataset.kind):open.add(b.dataset.kind);draw(true)},hquiets:()=>{hidden=!hidden;draw(true)},
    hquiet:async b=>{const r=await ask('healthquiet',{id:b.dataset.id,on:!!b.dataset.on});if(r){if(!r.quiet.length)hidden=false;take(r);draw(true)}},
    hfix:b=>{const i=R.list.find(x=>x.id==b.dataset.id),how=b.dataset.how;if(!i)return load();
      if(how=='reveal')return ask('reveal',{id:i.game});
      if(ASK[how])return pop(ASK[how][0],`<p><b>${esc(i.title)}</b></p><p>${ASK[how][1]}</p>`,ASK[how][2],async()=>{setTimeout(()=>fix(i,how),30);return true});
      if(i.own&&(how=='cover'||how=='wish'))return pop('Replace the cover you chose?',`<p>You picked the cover of ${esc(i.title)} yourself. The one from the collection takes its place if there is one that is certainly right.</p>`,'Replace it',async()=>{setTimeout(()=>fix(i,how,{yes:true}),30);return true});
      return fix(i,how)},
    hhide:b=>{const i=R.list.find(x=>x.id==b.dataset.id),g=byId(b.dataset.game);if(!i||!g)return load();pop('Take it off the shelf?',`<p class="path">${esc(g.path)}</p><p>Only this entry is hidden${g.seconds>=30?', with the '+hours(g.seconds)+' you played':''}. The file stays where it is, and the Hidden filter in your library brings it back.</p>`,'Take it off',async()=>{setTimeout(()=>fix(i,'hide',{ids:[g.id]}),30);return true})},
    hmany:async b=>{const ids=R.list.filter(i=>i.kind==b.dataset.kind&&!i.own&&!R.quiet.includes(i.id)).map(i=>i.game).filter(Boolean),r=await ask('healthfix',{how:b.dataset.how,ids});if(r){say(b.dataset.how=='info'?'Looking them up. You can carry on meanwhile.':'Looking for covers. You can carry on meanwhile.');await api('state');watch()}},
  },
  leave:()=>{},change:t=>{const k=t.dataset.h;if(!k)return;if(k=='cat')cat=t.value;else level=t.value;draw(true)}};
})();
document.addEventListener('change',e=>HEALTH.change(e.target));
