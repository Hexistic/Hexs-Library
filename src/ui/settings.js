'use strict';
// The settings page, and everything about new versions of the library: the notice, the progress and the restart.
const SETTINGS=(()=>{
let U=null,busy=false,away=false,shown='',told=false; // U: what the updater said last, newer than what the last look at the whole library said
const up=()=>U||S?.up,going=u=>['downloading','verifying','waiting','installing','restarting'].includes(u.state);
const mb=b=>DOWNLOADS.bytes(b);

// ---------- release notes ----------
// Notes are written in Markdown. Only the plain parts of it are used, and everything passes through esc first.
const inline=t=>esc(t.replace(/!\[[^\]]*\]\([^)]*\)/g,'').replace(/\[([^\]]+)\]\([^)]*\)/g,'$1').replace(/`([^`]+)`/g,'$1')).replace(/\*\*(.+?)\*\*/g,'<b>$1</b>').replace(/(^|\s)\*([^*\s][^*]*)\*/g,'$1$2');
function blocks(t){
  const out=[];let li=null;
  for(const raw of(t||'').replace(/<!--[\s\S]*?-->/g,'').replace(/<[^>]+>/g,'').split(/\r?\n/)){
    const l=raw.trim(),m=/^[-*+]\s+(.*)/.exec(l)||/^\d+[.)]\s+(.*)/.exec(l),h=/^#{1,6}\s+(.*)/.exec(l);
    if(m){if(!li)out.push(li={k:'ul',l:[]});li.l.push(m[1]);continue}
    if(li&&l&&/^\s{2,}/.test(raw)){li.l[li.l.length-1]+=' '+l;continue}
    li=null;if(!l||/^([-*_]\s*){3,}$/.test(l)||/^\|/.test(l)||/^```/.test(l)){out.push({k:''});continue}
    if(h)out.push({k:'h',t:h[1]});else if(out.at(-1)?.k=='p')out.at(-1).t+=' '+l;else out.push({k:'p',t:l});
  }
  return out.filter(b=>b.k);
}
const notes=t=>blocks(t).map(b=>b.k=='ul'?`<ul>${b.l.map(x=>`<li>${inline(x)}</li>`).join('')}</ul>`:b.k=='h'?`<h3>${inline(b.t)}</h3>`:`<p>${inline(b.t)}</p>`).join('')||'<p class="soft">This version came without notes.</p>';
/// The gist: the first few words of the notes, or their first few points.
function gist(t){
  const l=blocks(t),p=l.find(b=>b.k=='p'),u=l.find(b=>b.k=='ul'),cut=(s,n)=>s.length>n?s.slice(0,s.lastIndexOf(' ',n))+'...':s;
  return (p?`<p>${inline(cut(p.t,220))}</p>`:'')+(u&&(!p||p.t.length<160)?`<ul>${u.l.slice(0,3).map(x=>`<li>${inline(cut(x,110))}</li>`).join('')}</ul>`:'')||'<p>A new version with improvements.</p>';
}
const verName=v=>v.replace('-beta',' beta ');

// ---------- the notice ----------
const STEP={downloading:'Downloading',verifying:'Checking that it is genuine',waiting:'Waiting for the library to finish what it is doing',installing:'Putting it in place',restarting:'Restarting'};
function progress(u){
  const size=u.latest?.size||0,p=u.state=='downloading'&&size?Math.min(100,u.got/size*100):100;
  return `<div class="uprun" role="status"><b data-upstep>${STEP[u.state]}${u.state=='downloading'?'':'...'}</b><span class="meter${u.state=='downloading'?'':' busybar'}"><i style="--v:${p}%"></i></span><span class="soft num" data-upgot>${u.state=='downloading'?`${mb(u.got)} of ${mb(size)}`:''}</span></div>`;
}
function notice(){
  const e=$('#newer'),u=up();if(!u||away)return;
  const n=u.latest,run=going(u),ask_=n&&!u.later&&route().page!='settings'&&u.state!='checking',fail=u.error&&!told&&route().page!='settings',done=u.just&&!n;
  const key=[u.state,n?.version,ask_,fail&&u.error,u.just,run&&route().page].join('|');
  if(key==shown){if(run)tickOver(u);return}
  shown=key;
  let h='';
  if(run&&route().page!='settings')h=`<div class="uphead">${ic('update')}<div><small>Updating to</small><b>Version ${esc(verName(n?.version||''))}</b></div></div>${progress(u)}${['downloading','verifying','waiting'].includes(u.state)?'<div class="set"><button class="btn" data-do="upcancel" data-k="upcancel">Cancel</button></div>':'<p class="soft">The library closes for a moment and comes back by itself.</p>'}`;
  else if(fail)h=`<div class="uphead bad">${ic('info')}<div><small>Update</small><b>It wasn't installed</b></div></div><p>${esc(u.error)}</p><div class="set">${n&&!u.cannot?'<button class="btn go" data-do="upnow" data-k="upnow">Try again</button>':''}<button class="btn" data-do="uppage">Download page</button><button class="btn" data-do="uplater" data-k="uplater">Not now</button></div>`;
  else if(ask_)h=`<div class="uphead">${ic('update')}<div><small>New version available</small><b>Hex's Library ${esc(verName(n.version))}</b></div></div><p class="soft">You have version ${esc(verName(u.now))}. The latest is ${esc(verName(n.version))}.</p><div class="gist">${gist(n.notes)}</div>${u.cannot?`<p class="soft">${esc(u.cannot)}</p>`:''}<div class="set">${u.cannot||!n.safe?'<button class="btn go" data-do="uppage" data-k="uppage">Open the download page</button>':'<button class="btn go" data-do="upnow" data-k="upnow">Update Now</button>'}<button class="btn" data-do="uplater" data-k="uplater">Remind Me Later</button><button class="link" data-do="upnotes">What's new</button></div>`;
  else if(done)h=`<div class="uphead">${ic('shield')}<div><small>Updated from ${esc(verName(u.just))}</small><b>You now have version ${esc(verName(u.now))}</b></div></div><p class="soft">Your games, profiles, pictures and settings are all where you left them.</p><div class="set"><button class="btn go" data-do="upseen" data-k="upseen">Good</button><button class="link" data-do="uppage">What's new</button></div>`;
  e.innerHTML=h;e.hidden=!h;
}
function tickOver(u){
  for(const box of $$('.uprun')){const size=u.latest?.size||0;box.querySelector('[data-upgot]').textContent=u.state=='downloading'?`${mb(u.got)} of ${mb(size)}`:'';if(u.state=='downloading'&&size)box.querySelector('i').style.setProperty('--v',Math.min(100,u.got/size*100)+'%')}
}
/// Called whenever a page is drawn.
function after(){if(!busy&&!away)U=null;const u=up();notice();dot(u);if(u&&going(u))follow()}
function dot(u){const a=$('#foot a');if(!a)return;const want=!!u?.latest,has=a.querySelector('.news-dot');if(want&&!has)a.insertAdjacentHTML('beforeend','<i class="news-dot" title="A new version is available"></i>');else if(!want&&has)has.remove()}
function took(u){if(!u)return;const was=up();U=u;const page=route().page=='settings',step=was?.state!=u.state||was?.error!=u.error||was?.latest?.version!=u.latest?.version||was?.at!=u.at||was?.trouble!=u.trouble;if(page&&step&&!typing())draw2();else if(page)tickOver(u);notice();dot(u)}
const draw2=()=>{const s=$('#updates');if(s){const k=document.activeElement?.dataset?.k;s.outerHTML=panel();if(k)$(`#updates [data-k="${CSS.escape(k)}"]`)?.focus({preventScroll:true})}};
/// Keeps asking while an update is under way, and waits for the new version once this one has gone.
async function follow(){
  if(busy)return;busy=true;
  try{for(;;){
    await new Promise(r=>setTimeout(r,450));
    let u;try{const res=await fetch('/api/upstate',{method:'POST',headers:{'X-Hex':TOKEN},body:'{}'});if(res.status==403){location.reload();return}u=await res.json()}catch{if(up()?.state=='restarting'||up()?.state=='installing')return comeBack();continue}
    took(u);if(u.state=='restarting')return comeBack();
    if(!going(u)){S.up=u;return}
  }}finally{busy=false}
}
async function comeBack(){
  if(away)return;away=true;const e=$('#newer');e.hidden=true;e.innerHTML='';
  const d=document.createElement('div');d.id='away';d.setAttribute('role','alert');d.innerHTML=`<div><i class="busy"><i></i></i><h2>Starting the new version</h2><p>This takes a few seconds. Your library stays as it is.</p></div>`;document.body.append(d);
  for(let i=0;i<140;i++){
    await new Promise(r=>setTimeout(r,700));
    try{const t=await(await fetch('/',{cache:'no-store'})).text(),m=/data-token="(\w+)"/.exec(t);if(m&&m[1]!=TOKEN){location.reload();return}}catch{}
  }
  d.querySelector('h2').textContent='It is taking longer than it should';d.querySelector('p').textContent="Close this window and open Hex's Library again from its icon. Your library is safe.";d.querySelector('i').remove();
}

// ---------- the page ----------
const row_=(t,p,c)=>`<div class="opt"><div><b>${t}</b>${p?`<p>${p}</p>`:''}</div><div class="set">${c}</div></div>`;
const flip=(k,t,p,on)=>`<label class="opt"><span><b>${t}</b>${p?`<span class="soft">${p}</span>`:''}</span><input type="checkbox" class="switch" role="switch" data-set="${k}" data-k="set${k}" ${on?'checked':''}></label>`;
function panel(){
  const u=up(),n=u.latest,run=going(u),chk=u.state=='checking';
  const at=u.at?ago(u.at)+', '+new Date(u.at).toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'}):'Never';
  const line=u.trouble?`<p class="warn" role="alert">${esc(u.trouble)}</p>`:u.error?`<p class="warn" role="alert">${esc(u.error)}</p>`:'';
  const say_=chk?'Looking for a new version...':n?`Version ${esc(verName(n.version))} is available`:u.at?'You have the newest version':'Not checked yet';
  return `<section class="panel stack" id="updates"><div class="uphead${n?' new':''}">${ic(n?'update':'shield')}<div><h2>Updates</h2><p role="status">${say_}</p></div>${run?'':`<button class="btn${n?'':' go'}" data-do="upcheck" data-k="upcheck" ${chk?'disabled':''}>${ic('refresh')}${chk?'Checking...':'Check for updates'}</button>`}</div>
  ${line}<dl class="versions"><div><dt>Installed version</dt><dd class="num">${esc(verName(u.now))}</dd></div><div><dt>Latest version</dt><dd class="num">${n?esc(verName(n.version)):u.at?esc(verName(u.now)):'Unknown'}</dd></div><div><dt>Last checked</dt><dd>${at}</dd></div></dl>
  ${u.elsewhere?`<p class="hint">Version ${esc(verName(u.elsewhere))} is out, but not for ${LINUX?'Linux':'Windows'} yet.</p>`:''}
  ${run?progress(u)+(['downloading','verifying','waiting'].includes(u.state)?'<div class="set"><button class="btn" data-do="upcancel" data-k="upcancel">Cancel</button></div>':''):n?`<div class="release"><h3>What's new in ${esc(verName(n.version))}${n.at?` <span class="soft">${new Date(n.at).toLocaleDateString(undefined,{month:'long',day:'numeric',year:'numeric'})}</span>`:''}</h3><div class="gist">${gist(n.notes)}</div>${u.cannot?`<p class="hint">${esc(u.cannot)}</p>`:!n.safe?'<p class="hint">GitHub hasn\'t published a checksum for this version, so it can only be downloaded by hand.</p>':''}<div class="set">${u.cannot||!n.safe?'':'<button class="btn go" data-do="upnow" data-k="upnow">Update Now</button>'}<button class="btn" data-do="upnotes" data-k="upnotes">Release notes</button><button class="btn" data-do="uppage" data-k="uppage">${ic('out')}Download page</button></div></div>`
  :`<div class="set"><button class="btn" data-do="uppage" data-k="uppage">${ic('out')}Releases and their notes</button></div>`}
  ${flip('upAuto','Check for updates automatically','Once a day. Only the list of versions is read from GitHub, and nothing about you or your games is sent.',u.auto)}
  <p class="soft small">Updates come only from this project's own page on GitHub. Each one is checked against its published checksum before it is used, and only the program itself is replaced.</p></section>`;
}
/// The folders games are looked for in. The Emulator Center shows them as well.
const folders=()=>{const dis=S.busy?'disabled':'';return `<section class="panel stack" id="folders"><div class="head"><div><h2>Game folders</h2><p>I look inside these, subfolders too, and notice when games come and go. Name folders after the console, like “PS1” or “SNES”, for discs and zip files.</p></div><a class="btn" href="#/files" data-k="tofiles">${ic('files')}${FILES.count()?n1(FILES.count(),'game')+' with a file problem':'Game Files'}</a><button class="btn" data-do="rescan" data-k="rescan" ${dis}>${ic('refresh')}Rescan library</button><button class="btn go" data-do="addfolder" data-k="addfolder">${ic('folder')}Add a folder</button></div>
  <ul class="links">${S.folders.map((f,i)=>`<li><span>${esc(f.path)}${f.missing?'<small class="warn">Not found right now. Its games are kept until it comes back.</small>':''}</span><button class="x" data-do="removefolder" data-i="${i}" aria-label="Remove ${esc(f.path)}">Remove</button></li>`).join('')||'<li><span class="soft">No folders yet.</span></li>'}</ul></section>`};
const PARTS=[['updates','Updates','update'],['looks','Appearance','look'],['folders','Game folders','folder'],['details','Pictures and details','picture'],['playing','Playing','emulators'],['bigscreen','Big Screen Mode','screen'],['controls','Controllers and keys','keys'],['about','About','info']];
function page(){
  const dis=S.busy?'disabled':'',gs=S.games,noart=gs.filter(g=>g.art!='box').length,noinfo=gs.filter(g=>!g.genre&&!g.dev&&!g.date).length,l=S.look,none=dis||(gs.length?'':'disabled');
  const key=(k,t)=>`<li><span>${t}</span><span>${k.map(x=>`<kbd>${x}</kbd>`).join(' ')}</span></li>`;
  return `<div class="head"><div><h1>Settings</h1><p>Everything here takes effect straight away.</p></div></div>
  <div class="setup"><nav class="setnav" aria-label="Settings">${PARTS.map(([id,t,i])=>`<button data-do="goto" data-to="${id}" data-k="sn${id}">${ic(i)}<span>${t}</span></button>`).join('')}</nav><div class="stack setlist">
  ${panel()}
  <section class="panel stack" id="looks"><div class="head"><div><h2>Appearance</h2><p>Your name and picture, the theme, colors and background. Each profile has its own.</p></div><button class="btn go" data-do="tune" data-k="tune">${ic('look')}Customize</button></div>
  ${row_('Profile',esc(l.name||'No name yet'),`${face(44,l)}<button class="btn" data-do="profiles" data-k="profiles">Switch profile</button>`)}
  ${row_('Theme',THEMES[l.theme][0]+(l.bgOn&&l.bgV?', with your own background picture':''),`<span class="sw" style="--c:${l.bgColor}" title="Background color"></span><span class="sw" style="--c:${l.accent}" title="Accent color"></span>`)}
  ${row_('Background',S.look.scene.kind?`${esc(SCENES.name(S.look.scene.kind))}. It moves behind every page.`:'A moving one, one for each console, or a GIF or video of your own.',`<a class="btn" href="#/backgrounds" data-k="toscenes">Backgrounds</a>`)}
  <label class="opt"><span><b>Less movement</b><span class="soft">Pages and menus change without animation, and backgrounds hold still.</span></span><input type="checkbox" class="switch" role="switch" id="calm" data-k="calm" ${S.look.scene.calm?'checked':''}></label>
   ${row_('Handheld Mode','Your library with large covers and text, for a small screen or a TV and a controller. Ctrl+Shift+H opens and closes it.',`<button class="btn" data-do="handon" data-k="handset">Open it</button>`)}
   <label class="opt"><span><b>Start in Handheld Mode</b><span class="soft">For this profile. Its own menu has the rest: full screen, performance, text size and controller buttons.</span></span><input type="checkbox" class="switch" role="switch" id="handstart" data-k="handstart" ${S.look.hand.start?'checked':''}></label>
  <div class="opt"><div><b>Size of the covers</b><p>In the library and on every shelf.</p></div><label class="sizer">${ic('picture')}<input type="range" id="size" data-k="size" min="120" max="260" step="4" value="${F.w}" aria-label="Size of the covers"></label></div></section>
  ${folders()}
  <section class="panel stack" id="details"><h2>Pictures and details</h2><p class="soft">${gs.length?[noart?`${n1(noart,'game')} without a cover`:'Every game has a cover',noinfo?`${n1(noinfo,'game')} without details`:'every game has details'].join(', ')+'.':'These arrive once you have games.'} Covers and release facts come from the public libretro collection on GitHub. Descriptions and museum pages come from Wikipedia and Wikimedia, so the names of your games are sent there to look them up.</p>
  <div class="set"><button class="btn" data-do="art" data-k="art" ${none}>Look for pictures</button><button class="btn" data-do="info" data-k="info" ${none}>Look up details</button></div>
  <div>${flip('autoArt','Get covers and screenshots for new games','',S.autoArt)}${flip('autoInfo','Look up details for new games','',S.autoInfo)}${flip('castArt',"Show characters' pictures",'From their Wikipedia articles.',S.castArt)}</div></section>
  <section class="panel stack" id="playing"><h2>Playing</h2><div>${flip('fullscreen','Start games in full screen','',S.fullscreen)}${row_('Emulators','Which emulator opens which console, and its own options.','<a class="btn" href="#/emulators" data-k="toemus">Emulator Center</a>')}${row_('Desktop','A quick way to open the library.',`<button class="btn" data-do="shortcut" data-k="shortcut">${LINUX?'Add it to my apps menu and desktop':'Put a shortcut on my desktop'}</button>`)}</div></section>
  ${BIG.panel()}
  <section class="panel stack" id="controls"><h2>Controllers and keys</h2><div>${row_('Controllers','PlayStation, Xbox and others: what is connected, what each button does, vibration and a test.','<a class="btn go" href="#/controllers" data-k="tocontrollers">Controllers</a>')}</div><ul class="keys">${key(['Arrow keys','Stick'],'Move around')}${key(['Enter','A'],'Open or press')}${key(['Escape','B'],'Go back')}${key(['/'],'Search your games')}${key(['L','R'],'Previous and next page, with a controller')}</ul></section>
  <section class="panel stack" id="about"><h2>About</h2><p>Hex's Library ${esc(verName(up().now))}, a fan-made home for your games. It is free, open source, and not connected to any console maker or game company.</p><p class="soft">Your library is kept on this PC and nowhere else.</p><div class="set"><button class="btn" data-do="uppage">${ic('out')}Project page on GitHub</button><a class="btn" href="#/health">Library Health</a></div></section>
  </div></div>`;
}

const act=(name,then)=>async()=>{const u=await ask(name);if(!u)return;if(u.state)took(u);if(then)then(u)};
return{page,after,folders,acts:{
  upcheck:async()=>{told=false;U={...up(),state:'checking',trouble:'',error:''};draw2();const u=await ask('upcheck');U=null;if(u){S.up=u;took(u);draw2();if(!u.trouble&&!u.latest)say('You have the newest version.')}},
  upnow:async()=>{told=false;const u=await ask('upnow');if(u){took(u);follow()}},
  upcancel:act('upcancel'),
  uplater:async()=>{told=true;const u=await ask('uplater');if(u){S.up=u;took(u)}},
  upseen:async()=>{const u=await ask('upseen');if(u){S.up=u;took(u)}},
  uppage:()=>ask('uppage'),
  upnotes:()=>{const n=up().latest;if(!n)return;pop(`What's new in ${verName(n.version)}`,`<div class="gist full">${notes(n.notes)}</div>`,'Close',()=>true);$('#dlg [data-do=shut]').remove()},
}};
})();
