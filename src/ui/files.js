'use strict';
// Game files: which are where they should be, and what to do about the ones that aren't. What is wrong with a file is found out in Lost.cs.
const FILES=(()=>{
const WHY={gone:['File not found','Game file not found. This game may have been moved or deleted.'],drive:['Drive not connected','The drive this game is on isn\'t connected. Plug it in and the game is ready again.'],folder:['Folder not found','The folder this game is in can\'t be reached right now. It may be on a drive that is switched off, or it was moved.'],locked:['File can\'t be opened','The file is there, but it can\'t be opened. Check who may read it, in its properties.'],damaged:['Damaged file','The file is there, but there is something wrong with it.']};
const SIGN='<svg viewBox="0 0 14 14" aria-hidden="true"><path d="M7 2.500 12.500 12h-11zM7 6v2.700M7 10.300h.01"/></svg>';
let past=null,busy='',open=new Set(),known=null;
const all=()=>sample?[]:S.games.filter(g=>g.lost),of=k=>all().filter(g=>g.lost==k).sort(T);
const mark=g=>g.lost?`<span class="adrift ${g.lost}" title="${WHY[g.lost][0]}">${SIGN}<span>${WHY[g.lost][0]}</span></span>`:'';
const why=g=>g.lost=='damaged'&&g.lostWhy?g.lostWhy:WHY[g.lost][1];

// ---------- finding a file again ----------
const done=async r=>{if(r?.say)setTimeout(()=>say(r.say),80);past=null;await api('state');if(HEALTH.state())HEALTH.load();if(r?.id&&route().page=='game'&&route().id!=r.id)location.replace('#/game/'+r.id);else if(route().page=='hand'&&r?.id)HAND.moved(r.id);else if(BIG.own()&&r?.id)BIG.moved(r.id);else draw(true)};
/// Hands the game over to a file. When there is doubt about it, the library says so and the person decides.
async function use(id,path,yes){
  const r=await ask('lostuse',{id,...path!=null?{path}:{},...yes?{yes:true}:{}});if(!r||r.cancelled)return r;
  if(r.ask){setTimeout(()=>pop('Is this the right file?',`<p class="path">${esc(r.path)}</p><p>${esc(r.ask)}</p><p class="soft">Play time, rating, notes and pictures go with the game. The files themselves are not touched.</p>`,'Use this file',async()=>{const k=await ask('lostuse',{id,path:r.path,yes:true});if(k?.say){setTimeout(()=>done(k),30);return true}}),60);return r}
  await done(r);return r;
}
const nameOf=id=>(byId(id)||past?.find(p=>p.id==id)||{title:'this game'}).title;
async function look(id){
  if(busy)return;busy=id;draw(true);say('Looking in your game folders, Downloads, Desktop and Documents...');
  const r=await ask('lostlook',{id});busy='';draw(true);if(!r)return;const l=r.list,t=nameOf(id);
  if(!l.length)return pop('It didn\'t turn up',`<p>${esc(t)} isn't in your game folders, Downloads, Desktop or Documents, and nothing there looks like it.</p><p class="soft">If you know where the file is, show me. If the game is gone for good, you can take it off the shelf.</p>`,'Choose the file',async()=>{setTimeout(()=>use(id),60);return true});
  pop(l.length==1?'Found it':'Which one is it?',`<p>${l.length==1?`${esc(t)} seems to be here now:`:`These could be ${esc(t)}. Pick the right one.`}</p><div class="spots">${l.map((s,i)=>`<label class="spot"><input type="radio" name="spot" value="${i}" ${i==0&&(s.same||l.length==1)?'checked':''} required><span><b>${esc(s.name)}</b><span class="path">${esc(s.path)}</span><small class="${s.same?'good':'soft'}">${s.same?'The same file':'Not certain'}, ${size(s.size)}</small></span></label>`).join('')}</div><p class="soft">If its folder isn't one of your game folders yet, it is added.</p>`,'Use this file',async f=>{const s=l[+f.spot];setTimeout(()=>use(id,s.path),60);return true});
}
/// Looks for every missing game and offers the certain finds together.
async function lookAll(){
  const l=of('gone'),hits=[];if(busy||!l.length)return;busy='all';
  for(const [i,g] of l.entries()){if(busy!='all')break;const e=$('#lookall');if(e)e.textContent=`Looking, ${i+1} of ${l.length}`;else draw(true);const r=await ask('lostlook',{id:g.id});if(!r)break;const s=r.list.filter(x=>x.same);if(s.length==1)hits.push([g,s[0]])}
  busy='';draw(true);if(!hits.length)return say('None of them turned up for certain. Look for one at a time to see what is only similar.');
  pop(`Found ${n1(hits.length,'game')}`,`<p>${hits.length==1?'This is':'These are'} certainly the same ${hits.length==1?'file':'files'}, in a new place:</p><div class="spots">${hits.map(([g,s])=>`<label class="spot"><input type="checkbox" name="${g.id}" checked><span><b>${esc(g.title)}</b><span class="path">${esc(s.path)}</span></span></label>`).join('')}</div>`,'Use them',async f=>{const pick=hits.filter(([g])=>f[g.id]);setTimeout(async()=>{let n=0;for(const [g,s] of pick){const r=await ask('lostuse',{id:g.id,path:s.path});if(r?.say||r===undefined)n+=r?1:0}await done({say:`${n1(n,'game')} connected again.`})},60);return true});
}

// ---------- the page ----------
const since=g=>g.lostAt?', since '+ago(g.lostAt).toLowerCase():'';
const line=(g,btns)=>`<li class="issue"><a class="thumb" href="#/game/${g.id}" tabindex="-1" aria-hidden="true">${cover(g)}</a><div><b><a href="#/game/${g.id}">${esc(g.title)}</a></b><p class="soft">${esc(sysOf(g)[0])}${g.seconds>=30?', '+hours(g.seconds)+' played':''}${since(g)}</p>${g.lost=='damaged'||g.lost=='locked'?`<p>${esc(why(g))}</p>`:''}<p class="path">${esc(g.path)}</p>${btns?`<div class="set">${btns}</div>`:''}</div></li>`;
const list=(k,l,btns)=>{const some=open.has(k)||l.length<=8?l:l.slice(0,6);return `<ul class="issues">${some.map(g=>line(g,btns&&btns(g))).join('')}</ul>${l.length>8?`<button class="btn" data-do="lostopen" data-g="${k}" data-k="lo${k}" style="justify-self:start">${open.has(k)?'Show fewer':`Show all ${l.length}`}</button>`:''}`};
const b=(d,id,t,off,x='')=>`<button class="btn" data-do="${d}" data-id="${id}" data-k="${d+id}" ${off?'disabled':''}${x}>${t}</button>`;
/// The numbers: every game is counted once.
function counts(){const l=all(),n=k=>l.filter(g=>g.lost==k).length;return{all:sample?0:S.games.length,ok:sample?0:S.games.length-l.length,gone:n('gone'),away:n('drive')+n('folder'),bad:n('locked')+n('damaged'),places:new Set([...l.map(g=>g.lostIn).filter(Boolean),...(sample?[]:S.folders.filter(f=>f.missing).map(f=>f.path))]).size}}
function board(short){
  const c=counts(),R=HEALTH.state(),deep=R?.at?.files,f=(n,t,cls)=>`<div class="fact ${cls||''}"><span class="num">${n.toLocaleString()}</span><span>${t}</span></div>`;
  return `<section class="facts files" aria-label="How your game files are doing">${f(c.all,c.all==1?'game checked':'games checked')}${f(c.ok,'where they should be',c.ok==c.all&&c.all?'good':'')}${f(c.gone,c.gone==1?'missing file':'missing files',c.gone?'bad':'')}${f(c.places,c.places==1?'drive or folder away':'drives or folders away',c.places?'bad':'')}${f(c.bad,c.bad==1?'file needs attention':'files need attention',c.bad?'bad':'')}</section>${short?'':`<p class="soft small">${S.filesAt?`Looked at ${ago(S.filesAt).toLowerCase()}, ${new Date(S.filesAt).toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'})}. This happens by itself while the library is open.`:'Your files are looked at shortly after the library opens.'}${deep?` The contents were last checked ${ago(deep).toLowerCase()}.`:' The contents haven\'t been checked for damage yet.'}</p>`}`;
}
function page(){
  if(sample)return '<div class="head"><div><h1>Game Files</h1><p>These are sample games, so there are no files to look after.</p></div></div>';
  if(!HEALTH.state())HEALTH.load();
  if(past==null&&!busy){past=[];ask('lostpast').then(r=>{if(r){past=r.list;if(route().page=='files')draw(true)}})}
  const R=HEALTH.state(),run=R?.running&&R.cat=='files',off=!!busy||!!S.busy||run,gone=of('gone'),places=new Map();
  for(const f of S.folders)if(f.missing)places.set(f.path,[]);for(const g of [...of('drive'),...of('folder')]){if(!places.has(g.lostIn))places.set(g.lostIn,[]);places.get(g.lostIn).push(g)}
  const bad=[...of('locked'),...of('damaged')],was=(past||[]).filter(p=>!p.back);
  return `<div class="head"><div><h1>Game Files</h1><p>Notices when a game's file is moved, renamed or gone, or when its drive isn't connected. Games stay in your library until you say otherwise, and files are only ever read.</p></div><button class="btn go" data-do="filecheck" data-k="filecheck" ${off?'disabled':''}>${ic('refresh')}Check the whole library</button></div>
  ${run?`<section class="panel stack" role="status"><div class="head"><h2>Checking every file</h2><span class="num soft">${R.total?`${Math.min(R.done+1,R.total).toLocaleString()} of ${R.total.toLocaleString()}`:''}</span></div><span class="meter"><i style="--v:${R.total?R.done/R.total*100:0}%"></i></span><p class="soft what">${esc(R.what||'Getting started')}</p></section>`:''}
  ${board()}
  ${[...places].map(([p,l],i)=>{const own=S.folders.some(f=>f.path==p),drive=l.some(g=>g.lost=='drive');return `<section class="panel stack"><div class="head"><div><h2>${drive?'A drive isn\'t connected':'A game folder can\'t be reached'}</h2><p class="path">${esc(p)}</p></div></div><p>${l.length?`${n1(l.length,'game')} ${l.length==1?'is':'are'} waiting for it. Nothing is lost: plug the drive in, and ${l.length==1?'it is':'they are'} ready again by ${l.length==1?'itself':'themselves'}.`:'None of your games are in it.'}</p><div class="set">${b('rescan','p'+i,'Look again',off)}${own?b('lostfolder',i,'Choose where it is now',off,` data-p="${esc(p)}"`)+b('lostleave',i,'Stop using this folder',off,` data-p="${esc(p)}"`):''}</div>${l.length?list('p'+p,l):''}</section>`}).join('')}
  ${gone.length?`<section class="panel stack"><div class="head"><div><h2>Missing files <span class="soft num">${gone.length}</span></h2><p>These may have been moved, renamed or deleted. Everything you have for them is safe.</p></div>${gone.length>1?`<button class="btn" id="lookall" data-do="lostlookall" data-k="lookall" ${off?'disabled':''}>Look for them all</button>`:''}</div>${list('gone',gone,g=>b('lostlook',g.id,busy==g.id?'Looking...':'Look for it',off)+b('lostpick',g.id,'Choose the file',off)+`<button class="link quiet" data-do="lostdrop" data-id="${g.id}">Take off the shelf</button>`)}</section>`:''}
  ${bad.length?`<section class="panel stack"><h2>Files that need attention <span class="soft num">${bad.length}</span></h2>${list('bad',bad,g=>b('lostshow',g.id,'Show file')+`${g.from?`<a class="btn" href="#/storegame/${encodeURIComponent(g.from)}">Game Store page</a>`:''}`)}<p class="soft">Replace a damaged file with a good copy in the same place, and it is noticed by itself.</p></section>`:''}
  ${!all().length&&!places.size&&S.games.length?`<section class="panel uphead">${ic('shield')}<div><h2>Every file is where it should be</h2><p>${HEALTH.state()?.at?.files?'Their contents were checked as well.':'Check the whole library to find out whether what is in them is sound, too.'}</p></div></section>`:''}
  ${!S.games.length&&!places.size?'<section class="empty"><h2>There are no games to look after yet</h2><a class="btn go" href="#/emulators">Emulators and folders</a></section>':''}
  ${was.length?`<section class="panel stack"><details ${open.has('past')?'open':''} data-g="past"><summary>${n1(was.length,'game')} off the shelf, but remembered</summary><ul class="issues">${was.slice(0,60).map(g=>`<li class="issue"><span class="thumb">${noArt({title:g.title,sys:g.sys,sysName:g.sysName})}</span><div><b>${esc(g.title)}</b><p class="soft">${esc(g.sysName)}${g.seconds>=30?', '+hours(g.seconds)+' played':''}</p><p class="path">${esc(g.path)}</p><div class="set">${b('lostlook',g.id,busy==g.id?'Looking...':'Look for it',off)}${b('lostpick',g.id,'Choose the file',off)}</div></div></li>`).join('')}</ul></details></section>`:''}`;
}
document.addEventListener('toggle',e=>{const k=e.target.dataset?.g;if(k=='past')e.target.open?open.add(k):open.delete(k)},true);

/// What the page of a game says when something is wrong with its file.
const tell=g=>g.lost?`<div class="hint adrift-note ${g.lost}" role="status">${SIGN}<div><b>${WHY[g.lost][0]}</b><p>${esc(why(g))}</p>${g.lost=='drive'||g.lost=='folder'?`<p class="soft">Waiting for ${esc(g.lostIn)}</p>`:g.lost=='gone'?`<p class="soft">It was at ${esc(g.path)}</p>`:''}</div></div>`:'';
const button=(g,big)=>g.lost=='gone'?`<button class="btn go${big?' big':''}" data-do="lostlook" data-id="${g.id}" data-k="play" ${busy?'disabled':''}>${busy==g.id?'Looking...':'Look for the file'}</button>${big?`<button class="btn big" data-do="lostpick" data-id="${g.id}" data-k="lostpick">Choose the file</button>`:''}`
  :g.lost=='locked'?`<a class="btn go${big?' big':''}" href="#/files" data-k="play">See what is wrong</a>`:`<button class="btn go${big?' big':''}" data-do="rescan" data-k="play" ${S.busy?'disabled':''}>${S.busy?'Looking...':'Look again'}</button>${big?`<button class="btn big" data-do="lostpick" data-id="${g.id}" data-k="lostpick">Choose the file</button>`:''}`;
/// Says it once when files go missing while the window is open.
function news(){
  if(sample)return;const now=new Set(S.games.filter(g=>g.lost&&g.lost!='damaged').map(g=>g.id)),l=known?[...now].filter(i=>!known.has(i)&&!S.playing.includes(i)):[];
  if(known&&l.length)say(l.length==1?`${byId(l[0]).title}: ${WHY[byId(l[0]).lost][0].toLowerCase()}. Game Files, under Tools, helps.`:`${l.length} games can't be reached right now. Game Files, under Tools, helps.`);
  if(known&&(l.length||now.size!=known.size))past=null;known=now;
}
return{pages:{files:page},mark,tell,button,board,news,count:()=>sample?0:all().length,why:WHY,acts:{
  filecheck:async()=>{if(!await api('filecheck'))return;await quiet();await HEALTH.load();for(let i=0;i<20&&!HEALTH.state()?.running&&!HEALTH.state()?.at?.files;i++){await new Promise(r=>setTimeout(r,200));await HEALTH.load()}while(HEALTH.state()?.running){await new Promise(r=>setTimeout(r,500));await HEALTH.load()}await api('state');draw(true);const n=all().length;say(n?`${n1(n,'game')} ${n==1?'needs':'need'} your attention.`:'Every file is where it should be, and in order.')},
  lostlook:x=>look(x.dataset.id),lostpick:x=>use(x.dataset.id),lostlookall:()=>lookAll(),lostshow:x=>ask('reveal',{id:x.dataset.id}),
  lostopen:x=>{const k=x.dataset.g;open.has(k)?open.delete(k):open.add(k);draw(true)},
  lostfolder:async x=>{const r=await ask('lostfolder',{from:x.dataset.p});if(r&&!r.cancelled)await done(r)},
  lostleave:x=>{const p=x.dataset.p;pop('Stop using this folder?',`<p class="path">${esc(p)}</p><p>Its games leave the shelf. Their play time and notes are remembered, and the files are not touched.</p>`,'Stop using it',async()=>{const r=await api('removefolder',{path:p});past=null;return r})},
  lostdrop:x=>{const g=byId(x.dataset.id);pop('Take it off the shelf?',`<p><b>${esc(g.title)}</b></p><p>${g.seconds>=30||g.rating||g.note?'What you had for it is remembered, and comes back if the file does.':'It comes back by itself if the file does.'}</p>`,'Take it off',async()=>{const r=await api('lostdrop',{ids:[g.id]});past=null;if(r&&route().page=='game')location.replace('#/files');else setTimeout(()=>draw(true),30);return r})},
}};
})();
