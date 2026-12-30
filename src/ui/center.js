'use strict';
// The Emulator Center: every emulator, what it plays, and getting, updating and removing it.
const CENTER=(()=>{
const D1='#110f0a',W1='#fff7e0',Y1='#f7b90f';
// The machine each of the newer emulators stands in for; the first six are in app.js.
const PICS={
ppsspp:`<rect x="6" y="50" width="218" height="88" rx="42" fill="#23262d"/><rect x="58" y="58" width="114" height="70" rx="3" fill="${D1}"/><rect x="63" y="63" width="104" height="60" fill="#3f7fd6"/><path d="M63 123V98l28-20 26 18 20-12 30 22v17z" fill="${Y1}"/><path d="M29 82h8v8h8v8h-8v8h-8v-8h-8v-8h8z" fill="${W1}"/><g fill="none" stroke-width="3"><circle cx="196" cy="80" r="5" stroke="#5fd38d"/><circle cx="196" cy="108" r="5" stroke="#6aa4ff"/><circle cx="182" cy="94" r="5" stroke="#e58ac0"/><circle cx="210" cy="94" r="5" stroke="#ff7b6b"/></g>`,
mesen:`<rect x="14" y="54" width="202" height="88" rx="6" fill="${W1}"/><rect x="26" y="68" width="178" height="62" rx="3" fill="${D1}"/><path d="M46 84h12v11h11v12H58v11H46v-11H35V95h11z" fill="#b9ad8c"/><rect x="82" y="92" width="50" height="16" rx="3" fill="#b9ad8c"/><path d="M88 100h15M111 100h15" stroke="${D1}" stroke-width="6" stroke-linecap="round"/><g fill="#d6272f"><circle cx="156" cy="106" r="13"/><circle cx="187" cy="106" r="13"/></g>`,
snes9x:`<path d="M62 54h106a44 44 0 1 1-24 82q-29-10-58 0A44 44 0 1 1 62 54z" fill="#d9d6e0"/><circle cx="168" cy="98" r="35" fill="#a9a5b8"/><path d="M52 80h13v13h13v13H65v13H52v-13H39V93h13z" fill="${D1}"/><circle cx="168" cy="79" r="8" fill="#2f63d6"/><circle cx="168" cy="117" r="8" fill="${Y1}"/><circle cx="149" cy="98" r="8" fill="#2fae5a"/><circle cx="187" cy="98" r="8" fill="#d6272f"/><path d="M96 106l10-10M116 106l10-10" stroke="${D1}" stroke-width="6" stroke-linecap="round"/>`,
rmg:`<path d="M40 40q75-24 150 0 26 12 24 50l-6 48q-6 20-22 8l-18-38H142l-10 52q-17 18-34 0l-10-52H62l-18 38q-16 12-22-8l-6-48q-2-38 24-50z" fill="#8f939c"/><path d="M46 62h11v11h11v11H57v11H46V84H35V73h11z" fill="${D1}"/><circle cx="115" cy="112" r="13" fill="${D1}"/><circle cx="115" cy="112" r="8" fill="${W1}"/><circle cx="115" cy="66" r="7" fill="#d6272f"/><circle cx="160" cy="92" r="8" fill="#2f63d6"/><circle cx="146" cy="76" r="8" fill="#2fae5a"/><g fill="${Y1}"><circle cx="186" cy="58" r="6"/><circle cx="186" cy="84" r="6"/><circle cx="173" cy="71" r="6"/><circle cx="199" cy="71" r="6"/></g>`,
ares:`<path d="M20 74q0-20 24-20h142q24 0 24 20v54q0 14-16 14H36q-16 0-16-14z" fill="#1d1d20"/><circle cx="98" cy="92" r="42" fill="#2e2e33"/><circle cx="98" cy="92" r="33" fill="none" stroke="#54545c" stroke-width="3"/><rect x="66" y="84" width="64" height="16" fill="${D1}"/><path d="M40 60h20" stroke="#d6272f" stroke-width="5"/><g fill="#d9dde2"><rect x="156" y="70" width="34" height="8" rx="3"/><rect x="156" y="88" width="34" height="8" rx="3"/></g><path d="M34 128h162" stroke="${Y1}" stroke-width="4"/>`,
duckstation:`<path d="M16 62h198v72q0 10-10 10H26q-10 0-10-10z" fill="#b9bcc4"/><circle cx="115" cy="92" r="46" fill="#d7d9df"/><circle cx="115" cy="92" r="35" fill="none" stroke="#a3a7b1" stroke-width="3"/><circle cx="115" cy="92" r="9" fill="#a3a7b1"/><g fill="#8d919c"><circle cx="38" cy="82" r="10"/><circle cx="192" cy="82" r="10"/></g><g fill="${D1}"><rect x="34" y="120" width="42" height="9" rx="2"/><rect x="154" y="120" width="42" height="9" rx="2"/></g><circle cx="38" cy="82" r="4" fill="#5fd38d"/>`,
pcsx2:`<path d="M58 16h84v132H58z" fill="#17181c"/><path d="M142 16h26v132h-26z" fill="#0d0e11"/><g stroke="#33363e" stroke-width="3"><path d="M58 70h84M58 80h84M58 90h84M58 100h84M58 110h84M58 120h84M58 130h84"/></g><rect x="66" y="28" width="68" height="12" rx="2" fill="#2b2e36"/><rect x="70" y="32" width="60" height="3" fill="#6f7580"/><rect x="66" y="50" width="30" height="8" rx="2" fill="#3f6fe0"/><circle cx="127" cy="54" r="4" fill="#5fd38d"/><path d="M46 148h134v6H46z" fill="#2b2e36"/>`,
flycast:`<path d="M22 72q0-16 16-18h154q16 2 16 18v58q0 12-14 12H36q-14 0-14-12z" fill="${W1}"/><circle cx="115" cy="88" r="42" fill="#e4e0d2"/><path d="M115 88a7 7 0 0 1 14 0 16 16 0 0 1-32 0 25 25 0 0 1 50 0 33 33 0 0 1-40 32" fill="none" stroke="#e8691b" stroke-width="6" stroke-linecap="round"/><path d="M188 66l8 14h-16z" fill="#e8691b"/><g fill="${D1}"><circle cx="50" cy="130" r="5"/><circle cx="92" cy="138" r="0"/><circle cx="180" cy="130" r="5"/></g>`,
scummvm:`<rect x="34" y="20" width="162" height="116" rx="10" fill="#2b2118"/><rect x="46" y="32" width="138" height="78" fill="#5a86b8"/><path d="M46 110V88l26-18 20 14 30-30 34 30 28-14v40z" fill="#3d6b2f"/><path d="M106 110V74h18v36z" fill="#c8741a"/><path d="M102 74l13-14 13 14z" fill="#8f3b16"/><path d="M46 116h138v14H46z" fill="#c8741a"/><path d="M56 120h22v6H56zM86 120h22v6H86zM116 120h22v6h-22z" fill="#2b2118"/><path d="M150 84l12 26 5-9 10-3z" fill="#fff7e0"/>`,
stella:`<rect x="50" y="98" width="130" height="50" rx="8" fill="#1d1d20"/><rect x="58" y="140" width="114" height="14" rx="4" fill="#3a2a18"/><path d="M106 34q9-10 18 0l5 64h-28z" fill="#2e2e33"/><ellipse cx="115" cy="98" rx="30" ry="9" fill="#46464e"/><circle cx="68" cy="112" r="10" fill="#e0442e"/>`};
const pic=id=>PICS[id]||PIC[id]||PIC.custom;

// ---------- what is known ----------
let C=null,key='',busy=false,turn=0,q='',con='',only='',view='all',cores=null,coresFor='';
const sign=()=>turn+'|'+S.dl.v+'|'+S.emus.map(e=>e.id+e.path+e.missing).join();
function data(){
  const k=sign();
  if(k!=key&&!busy){busy=true;ask('center').then(r=>{busy=false;key=k;if(r)C=r;if(r?.checking)setTimeout(()=>turn++&&data(),1500);if(['emulators','emulator','storegame'].includes(route().page))typing()||$('dialog[open]')?dirty=true:draw(true)})}
  return C;
}
const one=id=>data()?.list.find(e=>e.id==id);
const here=()=>one(route().id);
const names=l=>l.map(s=>sysLong(s)),several=(l,m)=>{const n=names(l);return n.length>m?n.slice(0,m).join(', ')+` and ${n.length-m} more`:n.length>1?n.slice(0,-1).join(', ')+' and '+n.at(-1):n[0]||''};
const day=iso=>iso?new Date(iso).toLocaleDateString(undefined,{day:'numeric',month:'long',year:'numeric'}):'';
const site=(url,t)=>`<button class="link" data-do="help" data-site="source" data-url="${esc(url)}">${esc(t)}</button>`;

// Where one emulator stands on this PC, in a few words.
function standing(e){
  const ok=e.copies.filter(c=>!c.missing);
  if(e.ours?.missing)return['Its files are gone','bad'];
  if(e.copies.length&&!ok.length)return['Has moved or been removed','bad'];
  if(e.ours?.update)return[`Version ${e.latest.version} is out`,'new'];
  if(ok.length)return[e.ours?'Installed'+(e.ours.version?', version '+e.ours.version:''):'Connected'+(ok[0].version?', version '+ok[0].version:''),'good'];
  if(e.ours)return['Installed, not connected','new'];
  return['Not installed',''];
}
function mainBtn(e,big){
  const j=DOWNLOADS.of('emulator',e.id),c='btn'+(big?' big':'');
  if(j&&j.state!='failed')return`<a class="${c}" href="#/downloads">Downloading</a>`;
  if(e.ours?.missing)return`<button class="${c} go" data-do="emuget" data-id="${e.id}" data-k="get${e.id}">Repair</button>`;
  if(e.ours?.update)return`<button class="${c} go" data-do="emuget" data-id="${e.id}" data-k="get${e.id}">Update</button>`;
  if(e.ours&&!e.copies.length)return`<button class="${c} go" data-do="emulink" data-id="${e.id}" data-k="get${e.id}">Connect</button>`;
  if(e.none||e.ours||e.copies.some(x=>!x.missing))return'';
  return`<button class="${c} go" data-do="emuget" data-id="${e.id}" data-k="get${e.id}">Install</button>`;
}

// ---------- the list ----------
function card(e){
  const[t,how]=standing(e),j=DOWNLOADS.of('emulator',e.id),n=S.games.filter(g=>!g.hidden&&e.copies.some(c=>c.id==g.emu)).length;
  return`<article class="emu"><a class="pic" href="#/emulator/${e.id}" tabindex="-1" aria-hidden="true"><svg viewBox="0 0 230 172">${pic(e.id)}</svg></a><div class="txt"><h2><a href="#/emulator/${e.id}">${esc(e.name)}</a></h2><p class="soft">${e.id=='retroarch'?'Nearly everything, with a core for each console':esc(several(e.plays,4))}</p><p class="standing ${how}">${esc(t)}${n?`, opens ${n1(n,'game')}`:''}</p>${j?DOWNLOADS.strip(j):''}<div class="set">${mainBtn(e)}<a class="btn" href="#/emulator/${e.id}" data-k="more${e.id}" aria-label="${e.copies.length?'Manage':'About'} ${esc(e.name)}">${e.copies.length?'Manage':'About'}</a></div></div></article>`;
}
const own=e=>`<article class="emu"><div class="pic"><svg viewBox="0 0 230 172" aria-hidden="true">${pic(e.kind)}</svg></div><div class="txt"><h2>${esc(e.name)}</h2><p class="standing ${e.missing?'bad':'good'}">${e.missing?'Its program has moved or been removed':`Your own setup, opens ${n1(S.games.filter(g=>g.emu==e.id&&!g.hidden).length,'game')}`}</p><p class="path">${esc(e.path)}${e.args?'<br>Options: '+esc(e.args):''}</p><div class="set"><button class="link" data-do="setup" data-id="${e.id}" data-k="s${e.id}">Edit</button><button class="link" data-do="dropsetup" data-id="${e.id}" data-k="ds${e.id}">Remove</button>${e.kind!='custom'&&!e.missing?`<button class="link" data-do="readfolders" data-id="${e.id}" title="Read this emulator's own game folders again">Rescan</button>`:''}</div></div></article>`;

// Which emulator opens a console's games, with everything that could.
function consoleRow(s,l){
  const can=S.emus.filter(e=>e.plays.includes(s.id)||S.sysEmu[s.id]==e.id),gs=S.games.filter(g=>g.sys==s.id),auto=!S.sysEmu[s.id]&&S.emus.find(e=>e.id==gs.find(g=>!g.own&&g.emu)?.emu),get=l.filter(e=>e.plays.includes(s.id)&&!e.copies.length&&e.id!='retroarch').slice(0,3),first=get[0]||l.find(e=>e.id=='retroarch');
  return`<tr><td><b>${esc(s.name)}</b><br><span class="soft">${gs.length?n1(gs.length,'game'):'No games yet'}</span></td><td>${can.length?`<select data-con="${s.id}" data-k="con${s.id}" aria-label="Emulator for ${esc(s.name)}">${opt('','Automatic'+(auto?' ('+auto.name+')':''),S.sysEmu[s.id]||'')}${can.map(e=>opt(e.id,e.name+(e.missing?' (missing)':''),S.sysEmu[s.id])).join('')}</select>`:`<span class="${gs.length?'warn':'soft'}">No emulator yet</span>`}</td><td class="also">${can.length?get.map(e=>`<a class="link" href="#/emulator/${e.id}">${esc(e.name)}</a>`).join(''):`<a class="btn" href="#/emulator/${first.id}">Get ${esc(first.name)}</a>`}</td></tr>`;
}
function list(){
  const dis=S.busy?'disabled':'',c=data(),has=e=>e.copies.length||e.ours,news=c?c.list.filter(e=>e.ours?.update):[];
  const l=c?c.list.filter(e=>(!con||e.plays.includes(con))&&(!only||(only=='have'?has(e):only=='not'?!has(e):e.ours?.update))&&(!q||plain(e.name+' '+e.dev+' '+names(e.plays).join(' ')).includes(plain(q)))):[],mine=S.emus.filter(e=>e.extra&&!c?.list.some(x=>x.ours?.exe==e.path)&&(!con||e.plays.includes(con))&&only!='not'&&only!='new'&&(!q||plain(e.name).includes(plain(q))));
  const bare=S.systems.filter(s=>S.games.some(g=>g.sys==s.id&&!g.can.length));
  return`<div class="head"><div><h1>Emulator Center</h1><p>Get an emulator from its own makers, or connect one you already have.${c&&!c.checking&&!news.length&&c.list.some(e=>e.ours)?' Everything installed from here is up to date.':''}</p></div><div class="set"><button class="btn" data-do="emucheck" data-k="emucheck" ${c?.checking?'disabled':''}>${c?.checking?'Checking...':'Check for updates'}</button><button class="btn" data-do="setup" data-k="setup">Add another setup</button><button class="btn go" data-do="detect" data-k="detect" ${dis}>Find my emulators</button></div></div>
  ${c?.trouble?`<p class="hint">${esc(c.trouble)}</p>`:''}${bare.length?`<p class="hint">You have games for ${esc(several(bare.map(s=>s.id),3))}, but nothing to play them with yet.</p>`:''}
  <div class="filters"><input type="search" id="emq" data-k="emq" value="${esc(q)}" placeholder="Find an emulator" aria-label="Find an emulator" autocomplete="off"><select id="emcon" data-k="emcon" aria-label="Console" class="${con?'on':''}">${opt('','Any console',con)}${S.systems.map(s=>opt(s.id,s.name,con)).join('')}</select><select id="emonly" data-k="emonly" aria-label="Show" class="${only?'on':''}">${opt('','All emulators',only)}${opt('have','On this PC',only)}${opt('not','Not installed',only)}${opt('new','With an update',only)}</select><span class="end">${seg('emview',view,[['all','Emulators'],['con','By console']])}</span></div>
  ${!c?`<div class="ghosts" aria-label="Loading"><i></i><i></i></div>`:view=='con'?`<section class="panel stack"><div><h2>Which emulator for which console</h2><p class="soft" style="margin-top:6px">Any single game can still use a different one from its own page.</p></div><div class="scroll"><table class="cons"><tr><th>Console</th><th>Opens with</th><th>Others you can get</th></tr>${S.systems.filter(s=>(!con||s.id==con)&&(!q||plain(s.name).includes(plain(q)))).sort((a,b)=>S.games.some(g=>g.sys==b.id)-S.games.some(g=>g.sys==a.id)).map(s=>consoleRow(s,c.list)).join('')}</table></div></section>`
  :l.length||mine.length?`<div class="emus">${l.map(card).join('')}${mine.map(own).join('')}</div>`:`<section class="empty"><h2>No emulator matches that.</h2><button class="btn" data-do="emclear">Show them all</button></section>`}`;
}

// ---------- one emulator ----------
function copyRow(c,e){
  const s=S.emus.find(x=>x.id==c.id),main=s&&!s.extra;
  return`<li><div><b>${esc(c.name)}</b>${c.ours?' <span class="soft">installed from here</span>':''}<small class="${c.missing?'warn':''}">${c.missing?'Not there any more. ':''}${esc(c.path)}</small><small>${c.version?'Version '+esc(c.version):'It doesn\'t say its version'}${s?.args?', options: '+esc(s.args):''}</small></div><div class="set">${main?`<button class="link" data-do="connect" data-id="${e.id}" data-k="c${e.id}">${c.missing?'Find it again':'Use another copy'}</button><button class="link" data-do="setup" data-id="${c.id}" data-k="s${c.id}">Options</button><button class="link" data-do="disconnect" data-id="${c.id}" data-k="d${c.id}">Disconnect</button>`:`<button class="link" data-do="setup" data-id="${c.id}" data-k="s${c.id}">Edit</button><button class="link" data-do="dropsetup" data-id="${c.id}" data-k="d${c.id}">Disconnect</button>`}${c.missing?'':`<button class="link" data-do="readfolders" data-id="${c.id}" title="Read this emulator's own game folders again">Rescan its games</button>`}</div></li>`;
}
function uses(e){
  const mine=S.emus.filter(s=>e.copies.some(c=>c.id==s.id)&&!s.missing);if(!mine.length||e.id=='retroarch'&&!mine[0].plays.length)return'';
  return`<section class="panel stack"><h2>Use it for</h2><table class="cons">${mine[0].plays.map(k=>{const set=S.sysEmu[k],cur=S.emus.find(x=>x.id==(set||S.games.find(g=>g.sys==k&&!g.own)?.emu)),is=cur&&mine.some(m=>m.id==cur.id);return`<tr><td>${esc(sysLong(k))}</td><td class="soft">${is?set?'Always':'Yes, unless you choose another':cur?'Opens with '+esc(cur.name)+' now':'Yes, once you have games for it'}</td><td class="num">${is&&set?`<button class="link" data-do="emuuse" data-sys="${k}" data-id="" data-k="u${k}">Let me choose per game</button>`:!is||!set?`<button class="link" data-do="emuuse" data-sys="${k}" data-id="${mine[0].id}" data-k="u${k}" aria-label="Always use it for ${esc(sysLong(k))}">Always use it</button>`:''}</td></tr>`}).join('')}</table></section>`;
}
function coreList(e){
  if(e.id!='retroarch')return'';
  const k=sign();if(coresFor!=k){coresFor=k;ask('cores').then(r=>{cores=r||cores;if(route().page=='emulator')draw(true)})}
  if(!cores)return'';
  if(!cores.linked)return`<section class="panel stack"><h2>Cores</h2><p class="soft">Once RetroArch is installed or connected, you can get a core for each console here.</p></section>`;
  const games=k=>S.games.filter(g=>g.sys==k).length,lack=k=>S.games.filter(g=>g.sys==k&&g.need).length,l=[...cores.list].sort((a,b)=>!!games(b.sys)-!!games(a.sys));
  return`<section class="panel stack"><div><h2>Cores</h2><p class="soft" style="margin-top:6px">A core plays one or a few consoles. These come from RetroArch's own server, and cores you already have are never replaced.</p></div><div class="scroll"><table class="cons">${l.map(s=>{const j=DOWNLOADS.of('core',s.get);return`<tr><td>${esc(s.name)}</td><td class="soft">${s.core?`Has “${esc(s.core.replace(/_/g,' '))}”`:s.only||lack(s.sys)?`<span class="warn">Needed for ${n1(s.only||lack(s.sys),'game')}</span>`:'None yet'}</td><td class="num">${s.core?'':j&&j.state!='failed'?'<a class="link" href="#/downloads">Downloading</a>':`<button class="link" data-do="coreget" data-sys="${s.sys}" data-core="${s.only?s.get:''}" data-k="core${s.sys}${s.only?s.get:''}" aria-label="Get a core for ${esc(s.name)}">Get a core</button>`}</td></tr>`}).join('')}</table></div></section>`;
}
function single(id){
  const c=data(),e=c?.list.find(x=>x.id==id);
  if(!c)return`<div class="ghosts" aria-label="Loading"><i></i><i></i></div>`;
  if(!e)return`<section class="empty"><h1>There is no such emulator here</h1><a class="btn go" href="#/emulators">Emulator Center</a></section>`;
  const[t,how]=standing(e),j=DOWNLOADS.of('emulator',id),f=(a,b)=>b?`<dt>${a}</dt><dd>${b}</dd>`:'',r=e.latest,free=S.games.filter(g=>e.plays.includes(g.sys)&&g.need).length;
  return`<section class="top emutop"><div class="big"><svg viewBox="0 0 230 172" aria-hidden="true">${pic(id)}</svg></div><div class="say"><p class="standing ${how}">${esc(t)}</p><h1>${esc(e.name)}</h1><p>${esc(e.about)}</p>${e.tips?`<p class="hint">${esc(e.tips)}</p>`:''}${j?DOWNLOADS.strip(j):''}<div class="set">${mainBtn(e,1)}${e.copies.length?'':`<button class="btn big" data-do="connect" data-id="${id}" data-k="c${id}">I already have it</button>`}<button class="btn big" data-do="help" data-site="source" data-url="${esc(e.site)}">Official website</button></div>${free&&!e.copies.length?`<p class="soft">${n1(free,'game')} in your library could be played with it.</p>`:''}</div></section>
  <div class="game${e.copies.length||e.ours||id=='retroarch'?'':' solo'}"><div>
  ${e.copies.length||e.ours?`<section class="panel stack"><h2>On this PC</h2><ul class="links copies">${e.copies.map(x=>copyRow(x,e)).join('')}</ul>${e.ours?`<div class="set"><button class="btn" data-do="emuremove" data-id="${id}" data-k="rm${id}">Uninstall</button>${e.ours.missing||e.ours.update?'':`<button class="btn" data-do="emuget" data-id="${id}" data-k="again${id}">Install it again</button>`}</div>`:e.copies.length?`<p class="soft">This copy wasn't installed from here, so I leave its files alone. To update it, use ${LINUX?'your app store or the way you got it':'its own menu or its website'}.${e.none?'':` <button class="link" data-do="emuget" data-id="${id}" data-k="next${id}">Install a second copy</button> to have it kept up to date here; yours stays as it is.`}</p>`:''}</section>`:''}
  ${uses(e)}${coreList(e)}</div>
  <div><section class="panel stack"><h2>Details</h2><dl>${f('Plays',esc(id=='retroarch'?several(e.plays,30):names(e.plays).join(', ')))}${f('Made by',esc(e.dev))}${f('Newest version',r?esc(r.version)+(r.at?`<br><span class="soft">${day(r.at)}</span>`:''):e.none?'':c.checking?'<span class="soft">Checking...</span>':'<span class="soft">Unknown right now</span>')}${f('Download',r&&r.size?DOWNLOADS.bytes(r.size)+' from '+esc(r.host):'')}${f('Works on',(e.none?'Linux, from your app store or Flathub':LINUX?'Linux, 64-bit':'Windows, 64-bit')+'<br><span class="soft">There are versions for '+esc(e.also)+' too</span>')}${f('Licence',esc(e.license))}${f('Opens',e.files.length?esc(e.files.map(x=>'.'+x).join(' ')):'')}${f('Website',site(e.site,e.site.replace(/^https:\/\/(www\.)?/,'')))}${r?.page?f('Release',site(r.page,'Read about this version')):''}${e.compat?f('Compatibility',site(e.compat,'Which games work, from its makers')):''}</dl></section></div></div>`;
}

// ---------- asking first ----------
async function getForm(id){
  const p=await ask('emuplan',{id});if(!p)return;
  const f=(a,b)=>b?`<dt>${a}</dt><dd>${b}</dd>`:'',again=p.have&&!p.broken,newer=again&&p.have!=p.version;
  pop(`${p.broken?'Repair':newer?'Update':again?'Reinstall':'Install'} ${p.name}`,`<dl>${f('Version',esc(p.version)+(p.at?`, ${day(p.at)}`:'')+(newer?` <span class="soft">You have ${esc(p.have)}</span>`:''))}${f('From',esc(p.host))}${f('File',esc(p.file)+(p.size?', '+DOWNLOADS.bytes(p.size):''))}${f('Goes in',esc(p.to)+(p.have?'':' <button type="button" class="link" data-do="emuplace" data-id="'+id+'">Change</button>'))}${f('Licence',esc(p.license))}${f('Checks',(p.proof?'Compared with the checksum its makers published, ':'Its makers publish no checksum. The file comes straight from them over a secure connection, ')+(p.proof?'':'and is ')+'checked for damage and scanned by '+GUARD+' when that is available.')}</dl>
  ${p.other?`<p class="hint">You already have ${esc(p.name)} at ${esc(p.other)}. It stays exactly as it is, and this copy goes next to it.</p>`:''}<p class="soft">${p.have&&!p.broken?'Your saves and settings stay. If anything goes wrong, the version you have is put back.':(LINUX?'It goes into that folder and is connected to your library.'+(id=='retroarch'?'':' Its settings and saves go where it always keeps them, in your home folder.'):'It is unpacked into that folder, keeps its settings there, and is connected to your library.')+' Nothing is started, and no administrator rights are needed.'}</p>${p.tips?`<p class="soft">${esc(p.tips)}</p>`:''}`,p.broken?'Download and repair':newer?'Download and update':'Download and install',async()=>{sample=false;const r=await api('emuget',{id});if(r)DOWNLOADS.look();return r});
}
function removeForm(id){
  const e=one(id);if(!e?.ours)return;
  pop(`Uninstall ${e.name}?`,`<p>${esc(e.name)} is removed from ${esc(e.ours.dir)}. Your games stay where they are.</p>${LINUX&&id!='retroarch'?'<p class="soft">Its saves and settings are in your home folder, and stay there.</p>':`<label class="check"><input type="checkbox" name="saves"> Also move its saves and settings to the ${LINUX?'wastebasket':'Recycle Bin'}</label><p class="soft">Left unticked, saves and settings stay in that folder.</p>`}`,'Uninstall',async f=>{const r=await ask('emuremove',{id,saves:!!f.saves});if(!r)return;turn++;await api('state');say(r.left?`${e.name} is gone. Its saves and settings are still in ${r.left}.`:e.name+' is gone.');return true});
}
const acts={
  emuget:b=>getForm(b.dataset.id),emuremove:b=>removeForm(b.dataset.id),
  emuplace:async b=>{const r=await ask('setplace',{what:'emulators'});if(r)getForm(b.dataset.id)},
  emulink:b=>{sample=false;return api('connect',{id:b.dataset.id,path:one(b.dataset.id).ours.exe})},
  emuuse:b=>api('consoleemu',{sys:b.dataset.sys,emu:b.dataset.id}),
  emucheck:async()=>{const r=await ask('centercheck');if(r){C=r;turn++;draw(true)}},
  emclear:()=>{q=con=only='';draw(true)},
  coreget:async b=>{if(await api('coreget',{sys:b.dataset.sys,core:b.dataset.core}))DOWNLOADS.look()}};
document.addEventListener('input',e=>{if(e.target.id=='emq'){q=e.target.value.trim();draw(true);const i=$('#emq');i.setSelectionRange(i.value.length,i.value.length)}});
document.addEventListener('change',e=>{if(e.target.id=='emcon'){con=e.target.value;draw(true)}if(e.target.id=='emonly'){only=e.target.value;draw(true)}});
return{list,single,acts,one,seg:(n,v)=>{if(n=='emview')view=v},pic,title:id=>C?.list.find(e=>e.id==id)?.name};
})();
