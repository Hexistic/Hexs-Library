'use strict';
const TOKEN=document.documentElement.dataset.token,$=s=>document.querySelector(s),$$=s=>[...document.querySelectorAll(s)];
// What the program calls things on the system it runs on.
const LINUX=document.documentElement.dataset.os=='linux',GUARD=LINUX?'ClamAV':'Microsoft Defender';
const esc=s=>String(s??'').replace(/[&<>"']/g,c=>'&#'+c.charCodeAt(0)+';');

// id: [short label, strip colour, case width/height, strip text colour]
const SYS={gb:['Game Boy','#7d8a2e',1],gbc:['GB Color','#8a2fb8',1],gba:['GBA','#4b3fd6',1],nds:['DS','#d9dde2',1.1,'#15120b'],'3ds':['3DS','#e0202b',1.1],
gc:['GameCube','#5a3fb0',.71],wii:['Wii','#f2f4f5',.71,'#0b5a75'],wiiu:['Wii U','#0095c8',.71],nes:['NES','#c4262e',.71],snes:['SNES','#7a5cc7',1.37],n64:['N64','#12813f',1.37],
md:['Mega Drive','#1c1c1c',.71],sms:['Master System','#d02c2c',.71],gg:['Game Gear','#27508f',.71],saturn:['Saturn','#3a4a8c',.71],dc:['Dreamcast','#e8691b',1],ps1:['PlayStation','#23262b',1],ps2:['PlayStation 2','#1b2a6b',.71],
psp:['PSP','#31353d',.58],pce:['PC Engine','#e85a1a',1],a26:['Atari 2600','#a63a1e',.71],a78:['Atari 7800','#7a3b2a',.71],ws:['WonderSwan','#2f7f86',.71],vb:['Virtual Boy','#b3121d',.71],zx:['ZX Spectrum','#1f2326',.71],cpc:['Amstrad CPC','#2c6e49',.71],c64:['C64','#7b6a4f',.71],msx:['MSX','#1c4fa8',.71],sg1000:['SG-1000','#b5402a',.71],arduboy:['Arduboy','#e9e4d8',1.1,'#15120b'],wasm4:['WASM-4','#86c06c',1,'#0f2417'],scummvm:['ScummVM','#c8741a',.71],arcade:['Arcade','#d4188a',.71],other:['Other','#5b5038',.71]},ORDER=Object.keys(SYS);
const CASES=['#c9302a','#0a7f7a','#2b4be0','#b3164f','#17804a','#6a2bd9','#1577b0','#c2551a','#7a4a1e','#40207e'];
const STATUS={'':'Not started',playing:'In progress',done:'Completed',full:'100% completed'};
const MARK={'':'<circle cx="7" cy="7" r="5"/>',playing:'<circle cx="7" cy="7" r="5"/><path d="M7 2a5 5 0 0 1 0 10z" fill="currentColor"/>',done:'<path d="M2 7.500l3.500 3.500L12 3.500" stroke-width="2.600"/>',full:'<path d="M7 1l1.800 4 4.200.500-3.100 2.900.900 4.300L7 10.500 3.200 12.700l.900-4.300L1 5.500 5.200 5z"/>'};
const status=g=>`<span class="st ${g.status}"><svg viewBox="0 0 14 14" aria-hidden="true">${MARK[g.status]}</svg>${STATUS[g.status]}</span>`;
const PLAY='<svg viewBox="0 0 12 14" aria-hidden="true"><path d="M0 0l12 7-12 7z"/></svg>';
const HEART='<svg class="heart" viewBox="0 0 24 22" role="img" aria-label="Favorite"><path d="M12 21S1 14 1 7a5.500 5.500 0 0 1 11-2 5.500 5.500 0 0 1 11 2c0 7-11 14-11 14z"/></svg>';
const CAT='<svg class="cat" viewBox="0 0 150 104" aria-hidden="true"><path class="fur" d="M24 88C10 62 28 34 62 31c16-1 26 4 35 11l3-19 14 11c5-1 10-1 14 0l13-12 3 25c7 14 1 32-14 36l-3 5z"/><path class="tail" d="M30 84c-14 6-15 14 0 14h22"/><path class="ink" d="M106 58q5 5 10 0M126 58q5 5 9 0M119 66l3 3 3-3M122 69q-3 6-8 3M122 69q3 6 8 3M98 66l-15-3M98 71l-15 3M40 50q-9 12-4 28M56 88q2-9 14-9"/><path class="ear" d="M103 31l8 7-9 4zM138 31l-7 6 9 5z"/></svg>';

// The machine each emulator stands in for.
const D0='#110f0a',I0='#fff7e0',G0='#f7b90f';
const PIC={
retroarch:`<path d="M30 118h170l14 52H16z" fill="${D0}"/><path d="M30 118h170l3 10H27z" fill="#4a3f28"/><path d="M78 60h10v62H78z" fill="${I0}"/><circle cx="83" cy="48" r="23" fill="#e0442e"/><ellipse cx="83" cy="122" rx="18" ry="5" fill="#4a3f28"/><g fill="${G0}"><ellipse cx="134" cy="138" rx="12" ry="7"/><ellipse cx="168" cy="138" rx="12" ry="7"/></g><g fill="${I0}"><ellipse cx="138" cy="156" rx="12" ry="7"/><ellipse cx="174" cy="156" rx="12" ry="7"/></g>`,
dolphin:`<circle cx="115" cy="88" r="68" fill="${I0}"/><path d="M115 88L138.300 24.100A68 68 0 0 1 167.100 44.300z" fill="${G0}"/><path d="M115 88L91.700 151.900A68 68 0 0 1 62.900 131.700z" fill="${G0}"/><circle cx="115" cy="88" r="46" fill="none" stroke="#c9d6dd" stroke-width="2"/><circle cx="115" cy="88" r="24" fill="#c9d6dd"/><circle cx="115" cy="88" r="10" fill="#1b8fd6"/>`,
melonds:`<rect x="48" y="8" width="134" height="76" rx="9" fill="${I0}"/><rect x="76" y="18" width="78" height="56" fill="${D0}"/><rect x="58" y="82" width="114" height="8" fill="#b9ad8c"/><rect x="48" y="88" width="134" height="78" rx="9" fill="${I0}"/><rect x="76" y="98" width="78" height="56" fill="${D0}"/><path d="M76 74l26-30 18 18 14-12 20 24z" fill="${G0}"/><path d="M76 154v-20h78v20z" fill="#2fae5a"/><path d="M53 110h6v-6h5v6h6v5h-6v6h-5v-6h-6z" fill="${D0}"/><g fill="#d63a62"><circle cx="168" cy="106" r="4"/><circle cx="168" cy="120" r="4"/><circle cx="161" cy="113" r="4"/><circle cx="175" cy="113" r="4"/></g>`,
mgba:`<path d="M22 62q0-20 20-22l30-8h86l30 8q20 2 20 22v34q0 30-28 34H50q-28-4-28-34z" fill="#6a3fd0"/><rect x="66" y="42" width="98" height="72" rx="5" fill="${D0}"/><rect x="76" y="50" width="78" height="54" fill="#a7d64a"/><path d="M76 104V88h14v-8h14v8h20V72h16v32z" fill="#23622f"/><path d="M38 66h9v9h9v9h-9v9h-9v-9h-9v-9h9z" fill="${D0}"/><g fill="#e0344e"><circle cx="194" cy="70" r="8"/><circle cx="176" cy="84" r="8"/></g>`,
azahar:`<rect x="38" y="6" width="154" height="80" rx="9" fill="#e07b12"/><rect x="58" y="16" width="114" height="60" fill="#7ad0f0"/><path d="M58 76l34-38 22 22 18-14 40 30z" fill="#e0344e"/><rect x="50" y="84" width="130" height="8" fill="#4a3f28"/><rect x="38" y="90" width="154" height="78" rx="9" fill="#e07b12"/><rect x="80" y="100" width="70" height="52" fill="${I0}"/><circle cx="60" cy="112" r="11" fill="${D0}"/><path d="M57 130h6v6h6v6h-6v6h-6v-6h-6v-6h6z" fill="${I0}"/><g fill="${D0}"><circle cx="171" cy="106" r="5"/><circle cx="171" cy="124" r="5"/><circle cx="162" cy="115" r="5"/><circle cx="180" cy="115" r="5"/></g>`,
cemu:`<rect x="8" y="36" width="214" height="104" rx="24" fill="${I0}"/><rect x="58" y="48" width="114" height="72" rx="3" fill="${D0}"/><rect x="64" y="54" width="102" height="60" fill="#2f7fe0"/><circle cx="142" cy="70" r="8" fill="${G0}"/><path d="M64 114V98q26-18 50-2t52-6v24z" fill="#35b05a"/><circle cx="34" cy="64" r="12" fill="${D0}"/><circle cx="196" cy="64" r="12" fill="${D0}"/><path d="M31 88h7v7h7v7h-7v7h-7v-7h-7v-7h7z" fill="${D0}"/><g fill="#0f9f8f"><circle cx="196" cy="90" r="4.500"/><circle cx="196" cy="106" r="4.500"/><circle cx="188" cy="98" r="4.500"/><circle cx="204" cy="98" r="4.500"/></g>`,
custom:`<rect x="25" y="46" width="180" height="100" rx="46" fill="#5b6470"/><path d="M62 78h12v14h14v12H74v14H62v-14H48V92h14z" fill="${I0}"/><g fill="${G0}"><circle cx="166" cy="82" r="8"/><circle cx="166" cy="114" r="8"/><circle cx="150" cy="98" r="8"/><circle cx="182" cy="98" r="8"/></g>`};
const PLAYS={retroarch:'Plays nearly everything, with a core for each console',dolphin:'GameCube and Wii',melonds:'Nintendo DS',mgba:'Game Boy, Color and Advance',azahar:'Nintendo 3DS',cemu:'Wii U'};

// ---------- themes ----------
const THEMES={hex:["Hex's gold",'#13100a','#f7b90f'],playstation:['PlayStation','#0c1226','#4d8dff'],nintendo:['Nintendo','#f6f1ea','#cf0a1c'],xbox:['Xbox','#0d120d','#7fd13b'],gameboy:['Game Boy','#b9c58a','#7a1746'],retro:['Classic Retro','#14233f','#ff9148'],minimal:['Minimal Dark','#121214','#e6e6e8']};
const FRESH={theme:'hex',bgColor:'#13100a',accent:'#f7b90f',bgBright:35,bgBlur:0,bgOpacity:100};

// ---------- small helpers ----------
const hash=s=>{let h=2166136261;for(const c of s)h=Math.imul(h^c.charCodeAt(0),16777619);h^=h>>>13;h=Math.imul(h,0x5bd1e995);return(h^h>>>15)>>>0};
const plain=s=>s.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'');
const abc=new Intl.Collator(undefined,{numeric:true}),T=(a,b)=>abc.compare(a.title,b.title);
const n1=(n,one,many)=>`${n.toLocaleString()} ${n==1?one:many||one+'s'}`;
const time=s=>s<30?'':s<3570?n1(Math.round(s/60),'minute'):`${(s/3600).toFixed(s<36000?1:0).replace('.0','')} ${Math.abs(s-3600)<180?'hour':'hours'}`;
const hours=s=>s<3570?Math.round(s/60)+' min':(s/3600).toFixed(s<36000?1:0).replace('.0','')+' h';
const day0=d=>new Date(d.getFullYear(),d.getMonth(),d.getDate()),dayKey=d=>`${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`;
const daysAgo=iso=>Math.round((day0(new Date())-day0(new Date(iso)))/864e5);
const ago=iso=>{if(!iso)return'Never';const k=daysAgo(iso);return k<1?'Today':k==1?'Yesterday':k<30?k+' days ago':new Date(iso).toLocaleDateString(undefined,{month:'short',day:'numeric',year:'numeric'})};
const size=b=>b>1e9?(b/1073741824).toFixed(1)+' GB':b>1e6?(b/1048576).toFixed(0)+' MB':Math.max(1,Math.round(b/1024))+' KB';
const when=d=>{const p=d.split('-');return p.length==1?d:new Date(+p[0],p[1]-1,+(p[2]||1)).toLocaleDateString(undefined,p[2]?{day:'numeric',month:'long',year:'numeric'}:{month:'long',year:'numeric'})};
const pct=(a,b)=>b?Math.round(a/b*100):0,isDone=g=>g.status=='done'||g.status=='full',sum=(l,f)=>l.reduce((n,x)=>n+f(x),0);
const store=(k,v)=>{try{if(v===undefined)return JSON.parse(localStorage['hex-'+k]??'null');localStorage['hex-'+k]=JSON.stringify(v)}catch{return null}};

// Shown only when someone asks to look around before connecting anything. All free homebrew; the play time is made up.
const SAMPLE=[['Celeste Classic','gba','Platform',2015],['Apotris','gba','Puzzle',2021],['Anguna: Warriors of Virtue','gba','Adventure',2008],['Tobu Tobu Girl','gb','Platform',2017],['Libbet and the Magic Floor','gb','Puzzle',2018],['µCity','gbc','Simulation',2017],['Micro Mages','nes','Platform',2019],['Nova the Squirrel','nes','Platform',2018],['Lawn Mower','nes','Action',2011],['Xeno Crisis','md','Shooter',2019],['Old Towers','md','Puzzle',2019],['Everlasting Guilty','nds','',''],['Blocks DS','nds','Puzzle',''],['Craftus Reloaded','3ds','',''],['Newo Shooter','wii','Shooter',''],['WiiSweeper','wii','Puzzle',''],['Swiss','gc','',''],['Space Game','wiiu','Shooter','']]
.map(([title,s,genre,y],i)=>{const st=['playing','full','playing','done','','','done','playing'][i]||'',secs=[8040,30600,5400,12600,0,0,9900,2700][i]||0;
return{id:'s'+i,guide:'',note:i==0?'Stuck at 2100 m. Dash up, THEN right.':'',need:null,title,sys:s,sysName:SYS[s][0],art:'',artV:0,shot:0,titleShot:0,region:'',fav:i==1||i==6,hidden:false,last:secs?new Date(Date.now()-(i*2+1)*864e5).toISOString():'',added:new Date(Date.now()-(i*17%200)*864e5).toISOString(),seconds:secs,plays:secs?Math.ceil(secs/2700):0,path:'Sample game',size:0,emu:'x',own:'',can:['x'],status:st,rating:[9,10,7,8,0,0,8,7][i]||0,official:'',dev:'',pub:'',genre,date:String(y),edited:[],links:[],manual:false,looked:true}});
const SAMPLEH={spins:[],sessions:SAMPLE.flatMap((g,i)=>Array.from({length:g.plays},(_,k)=>({id:g.id+k,game:g.id,title:g.title,sys:g.sys,sysName:g.sysName,start:new Date(new Date(g.last)-k*(3+i%3)*864e5-k*36e5).toISOString(),seconds:g.seconds/g.plays}))),
events:SAMPLE.filter(isDone).map(g=>({at:g.last,kind:g.status,game:g.id,title:g.title,sys:g.sys,sysName:g.sysName}))};

// ---------- what we know ----------
var at=location.hash;
let S=null,H={v:0,sessions:[],events:[],spins:[]},sample=false,limit=120,dirty=false,draft=null,dupes=null,histKind='all',histShow=30,range='day',grow='each',abouts={};
let F=Object.assign({sys:'',genre:'',year:'',status:'',aim:'',fav:false,hidden:false,rate:'',sort:'sys',view:'grid',w:164,more:false},store('filters'),{q:''});if(!(F.w>=120&&F.w<=260))F.w=164;
const games=()=>sample?SAMPLE:S.games,hist=()=>sample?SAMPLEH:H,visible=()=>games().filter(g=>!g.hidden),byId=id=>games().find(g=>g.id==id),on=g=>!sample&&S.playing.includes(g.id);
const sysOf=g=>SYS[g.sys]||SYS.other,sysLong=id=>(S.systems.find(s=>s.id==id)||{name:'Other'}).name;
const collections=()=>sample?[{id:'c1',name:'Games to finish',games:['s0','s2','s7']}]:S.collections;
const recent=l=>l.filter(g=>g.last).sort((a,b)=>b.last.localeCompare(a.last));
// Collections that fill themselves.
const AUTO={
  added:['Recently added',l=>[...l].sort((a,b)=>b.added.localeCompare(a.added)||T(a,b)).slice(0,50)],
  played:['Recently played',l=>recent(l).slice(0,50)],
  most:['Most played',l=>l.filter(g=>g.seconds>=30).sort((a,b)=>b.seconds-a.seconds).slice(0,50)],
  never:['Never played',l=>l.filter(g=>!g.plays&&!g.last).sort(T)],
  done:['Completed games',l=>l.filter(isDone).sort(T)],
  best:['Highest rated',l=>l.filter(g=>g.rating).sort((a,b)=>b.rating-a.rating||T(a,b)).slice(0,50)]};
const collected=id=>AUTO[id]?{id,name:AUTO[id][0],auto:true,list:AUTO[id][1](visible())}:(c=>c&&{...c,list:c.games.map(byId).filter(g=>g&&!g.hidden).sort(T)})(collections().find(c=>c.id==id));

// ---------- talking to the library ----------
async function ask(name,body){
  try{
    const res=await fetch('/api/'+name,{method:'POST',headers:{'X-Hex':TOKEN},body:JSON.stringify(body||{})});
    if(res.status==403){location.reload();return}   // the library was restarted behind this window
    const r=await res.json();if(r.error){say(r.error);return}
    if($('#note').dataset.gone){delete $('#note').dataset.gone;note('')}
    return r;
  }catch{note("Hex's Library has closed. Open it again from its icon.");$('#note').dataset.gone=1}
}
const READS=['state','history','about','detect','connect','addfolder','settings','savelook','pickpicture','droppicture','usepicture','droplook','help','museumhall','museum','achievements','feed','music','news','known','blurbs','castbio'];
async function api(name,body){
  if(sample&&!READS.includes(name)){say('These are sample games. Connect an emulator to use your own.');return}
  const poll=name=='state',r=await ask(name,poll?{have:S?.print}:body);
  if(!r||!r.games)return r;
  const was=S;S=r;if(!was)HAND.first();
  if(!sample&&r.histV!=H.v)H=await ask('history')||H;
  if(poll&&was&&typing())dirty=true;else draw(!!was);
  if(was&&r.launchNoteAt!=was.launchNoteAt)say(r.launchNote);
  if(r.fresh.length&&!sample)PEOPLE.cheer();
  FILES.news();
  return r;
}
const typing=()=>{const e=document.activeElement;return e&&e.closest('main')&&/INPUT|TEXTAREA|SELECT/.test(e.tagName)};
async function quiet(){for(let i=0;i<8000&&S.busy;i++){await new Promise(r=>setTimeout(r,500));if(!await api('state'))return}}
let toastT;
function say(t){
  if(!t)return;
  const p=$('dialog[open] [role=alert]')||(draft&&$('#tune [role=alert]'));if(p){p.textContent=t;p.hidden=false;p.scrollIntoView({block:'nearest'});return}
  const e=$('#toast');e.textContent=t;e.hidden=false;clearTimeout(toastT);toastT=setTimeout(()=>e.hidden=true,3500+t.length*35);
}
function note(t,btn){const n=$('#note');n.hidden=!t;n.innerHTML=t?`<span>${esc(t)}</span>${btn||''}`:''}

// ---------- colors ----------
const rgb=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16)),hex=a=>'#'+a.map(v=>Math.round(Math.max(0,Math.min(255,v))).toString(16).padStart(2,'0')).join('');
const lumA=c=>{const [r,g,b]=c.map(v=>(v/=255)<=.04045?v/12.92:((v+.055)/1.055)**2.4);return .2126*r+.7152*g+.0722*b},lum=h=>lumA(rgb(h));
const ratio=(x,y)=>(Math.max(x,y)+.05)/(Math.min(x,y)+.05),contrast=(a,b)=>ratio(lum(a),lum(b));
const mix=(a,b,k)=>hex(rgb(a).map((v,i)=>v*k+rgb(b)[i]*(1-k)));
const toward=(c,ink,need,...on)=>{for(let k=1;k>=0;k-=.05){const m=mix(c,ink,k);if(on.every(b=>contrast(m,b)>=need))return m}return ink};
const bgUrl=l=>l.bgDraft?'/look/bg-draft?v='+l.bgDraft:l.bgV?'/look/bg?v='+l.bgV:'',meUrl=l=>l.meDraft?'/look/me-draft?v='+l.meDraft:l.meV?'/look/me?v='+l.meV:'';
const MAN='<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="8" r="5"/><path d="M2 24q0-10 10-10t10 10z"/></svg>';
const face=(s,l)=>`<span class="hex" style="--s:${s}px">${meUrl(l)?`<img src="${meUrl(l)}" alt="">`:l.name?esc([...l.name][0].toUpperCase()):MAN}</span>`;
const look=()=>draft||S.look;
let veilFor='';
function dress(){
  const l=look(),r=document.documentElement,s=r.style,page=l.bgColor,cream=contrast('#fff4d6',page)>=contrast('#1d160a',page),wish=cream?(l.theme=='hex'?'#fff4d6':'#f4f6fa'):'#1b1712',ink=contrast(wish,page)<7?cream?'#ffffff':'#000000':wish;
  // Panels stand out toward the ink, or away from it when a mid-tone page leaves no room.
  const lift=contrast(ink,page)<9?cream?'#000000':'#ffffff':ink,panel=mix(page,lift,cream?.94:.93),panel2=mix(page,lift,cream?.87:.86),soft=toward(mix(ink,page,.74),ink,4.5,page,panel2);
  r.dataset.theme=l.theme;s.colorScheme=cream?'dark':'light';
  const set={page,ink,panel,panel2,line:mix(page,ink,.76),soft,field:mix(page,ink,cream?.97:.99),accent:l.accent,on:contrast('#ffffff',l.accent)>=contrast('#14100a',l.accent)?'#ffffff':'#14100a',mark:toward(l.accent,ink,4.5,page,panel2),good:toward('#5fd38d',ink,4.5,page,panel),bad:toward(cream?'#ff8a75':'#c22b12',ink,4.5,page,panel)};
  set.accent2=mix(l.accent,set.on=='#ffffff'?'#000000':'#ffffff',.86);
  const scene=SCENES.sync(l,{page,accent:l.accent,ink,soft,dark:cream}),img=!scene&&(SCENES.trying()?SCENES.cfg().bgOn:l.bgOn)&&bgUrl(l),behind=img||scene&&scene!='none';
  set.side=behind?panel+'eb':panel;set.top=behind?page+'e6':page;
  if(contrast(set.on,l.accent)<4.5)set.on='#000000';
  for(const k in set)s.setProperty('--'+k,set[k]);
  const wall=$('#wall'),veil=$('#veil');wall.hidden=!img;veil.hidden=!behind;
  if(img){
    const u=`url("${img}")`;if(wall.dataset.u!=u){wall.style.backgroundImage=u;wall.dataset.u=u}
    wall.style.filter=`brightness(${l.bgBright/100}) blur(${l.bgBlur}px)`;wall.style.opacity=l.bgOpacity/100;
    guard(img,l,page,soft);
  }
  const me=face(38,l)+`<span>${esc(l.name||'You')}</span>`;if($('#me').innerHTML!=me)$('#me').innerHTML=me;
}
// Works out how strong the veil must be for the words to stay readable over the brightest (or darkest) part of the picture.
const pixels={};
async function guard(img,l,page,soft){
  const key=[img,l.bgBright,l.bgOpacity,page,soft].join();veilFor=key;
  if(!pixels[img]){
    $('#veil').style.background=page+'cc';
    try{const i=new Image();i.src=img;await i.decode();const c=document.createElement('canvas');c.width=40;c.height=24;const x=c.getContext('2d',{willReadFrequently:true});x.drawImage(i,0,0,40,24);pixels[img]=x.getImageData(0,0,40,24).data}catch{return}
    if(veilFor!=key)return;
  }
  $('#veil').style.background=page+Math.round(veil(pixels[img],l.bgBright/100,l.bgOpacity/100,page,soft)*255).toString(16).padStart(2,'0');
}
/// p: the picture's dots. b and o: how bright and how solid it is shown.
function veil(p,b,o,page,soft){
  const bg=rgb(page),dark=lum(soft)>lum(page),seen=[];
  for(let i=0;i<p.length;i+=4)seen.push([0,1,2].map(k=>p[i+k]*b*o+bg[k]*(1-o)));
  seen.sort((x,y)=>lumA(x)-lumA(y));
  const worst=seen[Math.floor((seen.length-1)*(dark?.98:.02))],want=lum(soft);let a=0;
  while(a<.95&&ratio(want,lumA(worst.map((v,k)=>v*(1-a)+bg[k]*a)))<4.6)a+=.05;
  return a;
}

// ---------- building blocks ----------
function cover(g){
  const url=`/cover/${g.id}?v=${g.artV}`;
  if(g.art=='box')return `<span class="case box" data-cov="${g.id}"><img src="${url}" alt="" loading="lazy"></span>`;
  return noArt(g,g.art=='icon'?`<img class="ico" src="${url}" alt="" loading="lazy">`:'',g.seek);
}
// The plain card, for a game without a cover that is certainly its own: title, console and the kind of machine it ran on.
const MACHINE={gb:'hand',gbc:'hand',gba:'wide',gg:'wide',psp:'wide',nds:'fold','3ds':'fold',nes:'cart',snes:'cart',n64:'cart',md:'cart',sms:'cart',a26:'cart',pce:'cart',gc:'disc',wii:'disc',wiiu:'disc',ps1:'disc',ps2:'disc',a78:'cart',ws:'wide',vb:'cart',saturn:'disc',dc:'disc',sg1000:'cart',msx:'cart',arduboy:'hand',arcade:'cab'};
const DRAWN={hand:'<path d="M13 4h22v36q0 4-4 4H13z"/><path d="M17 9h14v13H17z"/><path d="M17 31h7M20.500 27.500v7M29 29h.1M30 34h.1"/>',wide:'<path d="M9 13h30q5 0 5 11t-5 11H9q-5 0-5-11t5-11z"/><path d="M15 18h18v12H15z"/><path d="M9.500 21v6M6.800 24h5.400M38 22h.1M39 27h.1"/>',fold:'<path d="M9 4h30v18H9zM9 25h30v18H9z"/><path d="M15 8h18v10H15zM17 29h14v10H17z"/><path d="M12.500 32v4M35.500 32h.1M35.500 36h.1"/>',cart:'<path d="M8 8h32v26h-4v6H12v-6H8z"/><path d="M14 13h20v13H14z"/><path d="M17 36v4M22 36v4M26 36v4M31 36v4"/>',disc:'<circle cx="24" cy="24" r="19"/><circle cx="24" cy="24" r="6"/><circle cx="24" cy="24" r="1.500"/><path d="M12 19a13 13 0 0 1 7-7"/>',cab:'<path d="M13 4h22v14l4 9v17H9V27l4-9z"/><path d="M17 9h14v10H17z"/><path d="M12 27h24M19 27v-4M28 24h.1M32 24h.1M20 36h8"/>',pad:'<path d="M14 14h20q8 0 9 12t-6 10q-3 0-7-6H18q-4 6-7 6-7 2-6-10t9-12z"/><path d="M15 19v7M11.500 22.500h7M31 20h.1M35 24h.1"/>'};
function noArt(g,icon,seek){
  const s=sysOf(g),label=s[0]=='Other'?g.sysName||'Game':s[0];
  return `<span class="case plain${seek?' seek':''}" style="--r:${s[2]};--c:${s[1]};--t:${s[3]||'#fff'}"><span class="strip">${esc(label)}</span><span class="face">${icon||`<svg class="kit" viewBox="0 0 48 48" aria-hidden="true">${DRAWN[MACHINE[g.sys]||'pad']}</svg>`}<span class="name${g.title.length>20?' long':''}">${esc(g.title)}</span></span></span>`;
}
// A picture that won't load gives way to the plain card rather than a broken image.
document.addEventListener('error',e=>{
  const box=e.target.closest?.('[data-cov]'),alt=e.target.closest?.('.alt');if(alt)return alt.remove();if(!box)return;
  const g=byId(box.dataset.cov)||S.wishes.find(w=>w.id==box.dataset.cov);if(g)box.outerHTML=noArt(g);
},true);
// even: the frame takes the shape of the console's boxes, for shelves that hold one console only.
const card=(g,more,even)=>`<article class="card${g.need?' off':''}${g.lost?' lost':''}"><a href="#/game/${g.id}" data-k="g${g.id}">${KIT.frame(cover(g),g.sys,{own:even,glow:g.art=='box'?`/cover/${g.id}?v=${g.artV}`:'',more:(g.status?`<span class="stamp ${g.status}" title="${STATUS[g.status]}"><svg viewBox="0 0 14 14" aria-hidden="true">${MARK[g.status]}</svg></span>`:'')+FILES.mark(g)})}<span class="cap"><b>${esc(g.title)}</b><span class="soft">${more||esc(g.need?g.need[0]:[sysOf(g)[0],g.date.slice(0,4)].filter(Boolean).join(', '))}</span>${g.status?`<span class="vh">${STATUS[g.status]}</span>`:''}</span></a>${g.fav?HEART:''}${g.need||on(g)?'':`<button class="quick" data-do="launch" data-id="${g.id}" aria-label="Play ${esc(g.title)}" title="Play">${PLAY}</button>`}</article>`;
window.HEX_CARD=card; // the encyclopedia has a card of its own by that name
const row=(l,f)=>`<div class="row">${l.map(g=>card(g,f&&f(g))).join('')}</div>`;
const lastly=g=>ago(g.last)+(g.seconds>=30?', '+hours(g.seconds):'');
const playBtn=(g,big)=>on(g)?`<button class="btn go${big?' big':''}" disabled>Running now</button>`:g.lost&&g.lost!='damaged'?FILES.button(g,big):g.need?`<a class="btn go${big?' big':''}" href="#/${g.need[2]||'emulators'}">Get an emulator</a>`:`<button class="btn go${big?' big':''}" data-do="launch" data-id="${g.id}" data-k="play">${PLAY}Play</button>`;
const shotOf=g=>g.shot?`/cover/${g.id}-shot?v=${g.shot}`:g.titleShot?`/cover/${g.id}-title?v=${g.titleShot}`:'';
const opt=(v,t,cur)=>`<option value="${esc(v)}"${v==cur?' selected':''}>${esc(t)}</option>`;
const seg=(name,cur,list)=>`<span class="seg" role="group">${list.map(([v,t])=>`<button data-seg="${name}" data-v="${v}" data-k="${name+v}" aria-pressed="${v==cur}">${t}</button>`).join('')}</span>`;
const fact=(n,t,href,word)=>`<${href?`a href="${href}"`:'div'} class="fact"><span class="num${word?' word':''}">${n}</span><span>${t}</span></${href?'a':'div'}>`;
// Charts: one color each, values written beside the marks, and a table behind anything only shown on hover.
const bars=list=>{const top=Math.max(...list.map(x=>x.v),1);return `<div class="bars">${list.map(x=>`<${x.href?`a href="${x.href}"`:'div'} data-tip="${esc(x.tip||x.t+'\n'+x.n)}"><span>${esc(x.t)}</span><i style="--v:${x.v/top*100}%"></i><span class="num">${esc(x.n)}</span></${x.href?'a':'div'}>`).join('')}</div>`};
const cols=(list,fmt,head)=>{const top=Math.max(...list.map(x=>x.v)),step=Math.ceil(list.length/8);return top<=0?'<p class="soft">Nothing in this period yet.</p>':`<div class="cols" role="img" aria-label="${esc(head)} chart, table below"><em>${fmt(top)}</em>${list.map(x=>`<div data-tip="${esc(x.long+'\n'+fmt(x.v))}"><i style="--v:${x.v/top*100}%${x.v?';min-height:3px':''}"></i></div>`).join('')}</div><div class="axis" aria-hidden="true">${list.map((x,i)=>`<span>${i%step==0?esc(x.t):''}</span>`).join('')}</div><details><summary>Show as a table</summary><table><tr><th>When</th><th class="num">${esc(head)}</th></tr>${list.filter(x=>x.v).map(x=>`<tr><td>${esc(x.long)}</td><td class="num">${fmt(x.v)}</td></tr>`).join('')}</table></details>`};
function group(list,key,val){const m=new Map();for(const x of list){const k=key(x);if(k)m.set(k,(m.get(k)||0)+val(x))}return[...m].sort((a,b)=>b[1]-a[1])}
function statusSplit(l){
  const c=k=>l.filter(g=>g.status==k).length,b={full:'var(--mark)',done:'color-mix(in srgb,var(--mark) 68%,var(--panel))',playing:'color-mix(in srgb,var(--mark) 38%,var(--panel))','':'var(--line)'},keys=['full','done','playing',''];
  return `<div class="split" role="img" aria-label="Completion">${keys.filter(c).map(k=>`<i style="--n:${c(k)};--b:${b[k]}" data-tip="${STATUS[k]}\n${n1(c(k),'game')}"></i>`).join('')}</div><div class="key">${keys.map(k=>`<span><i style="--b:${b[k]}"></i>${STATUS[k]} <b class="num">${c(k)}</b></span>`).join('')}</div>`;
}
function heat(ses,weeks=26){
  const m=new Map();for(const s of ses){const k=dayKey(new Date(s.start));m.set(k,(m.get(k)||0)+s.seconds)}
  const t=day0(new Date()),first=new Date(t);first.setDate(t.getDate()-t.getDay()-(weeks-1)*7);let h='',n=0;
  for(const d=new Date(first);d<=t;d.setDate(d.getDate()+1)){const v=m.get(dayKey(d))||0;if(v)n++;h+=`<i style="--v:${v?v<900?30:v<3600?52:v<7200?76:100:0}%" data-tip="${d.toLocaleDateString(undefined,{weekday:'long',month:'long',day:'numeric'})}\n${v?hours(v)+' played':'Nothing played'}"></i>`}
  return `<div class="heat" role="img" aria-label="Played on ${n} days in the last ${weeks} weeks">${h}</div><p class="soft" style="margin-top:12px">Played on ${n1(n,'day')} in the last ${weeks} weeks. Brighter means longer.</p>`;
}

// ---------- pages ----------
const route=()=>{const p=location.hash.replace(/^#\/?/,'').split('/');const d=s=>{try{return decodeURIComponent(s||'')}catch{return s}};return{page:p[0]||'home',id:p[1]||'',id2:d(p[2])}};
const PAGES={home,library,game:CINEMA.page,...CAST.pages,collections:collectionsPage,collection:collectionPage,stats,history:historyPage,profile,emulators,duplicates,roulette:ROULETTE.page,...WISHLIST.pages,...MUSEUM.pages,...PEOPLE.pages,compare:COMPARE.page,soundtracks:MUSIC.page,news:NEWS.page,store:STORE.page,storegame:STORE.one,sources:STORE.sources,emulator:CENTER.single,downloads:DOWNLOADS.page,...AIMS.pages,...HEALTH.pages,...FILES.pages,...FORYOU.pages,settings:SETTINGS.page,backgrounds:SCENES.page,hand:HAND.page,...SECRETS.pages};
const TITLES=KIT.titles;
function draw(still){
  dirty=false;
  const r=route(),key=document.activeElement?.closest?.('main,#side')&&document.activeElement.dataset.k;
  dress();
  const b=$('#busy');b.hidden=!S.busy;b.lastElementChild.textContent=S.busy;
  document.documentElement.style.setProperty('--w',F.w+'px');
  const vis=visible(),cur=on=>on?' aria-current="page"':'',cons=countBy(vis),mine=collections(),p=r.page;
  const here=MUSEUM.mine(p)?'museum':p=='library'?F.sys?'':'library':{wish:'wishlist',activity:'history',compare:'library',duplicates:'library',character:'characters',castset:'characters',secret:'secrets',storegame:'store',sources:'store',emulator:'emulators',collection:AUTO[r.id]?'collections':''}[p]??p;
  KIT.menu(here,cons.map(([k,n])=>`<a class="sub" href="#/library" data-sys="${k}" data-k="c${k}"${cur(p=='library'&&F.sys==k)}><i style="--c:${SYS[k][1]}"></i><span>${SYS[k][0]}</span><span class="num">${n}</span></a>`).join(''),
    mine.map(c=>`<a class="sub" href="#/collection/${c.id}" data-k="o${c.id}"${cur(p=='collection'&&r.id==c.id)}><span>${esc(c.name)}</span><span class="num">${c.games.filter(byId).length}</span></a>`).join(''),{downloads:DOWNLOADS.count(),files:FILES.count()});
  SETTINGS.after();  if(!$('#note').dataset.gone)sample?note('You are looking at sample games with made-up play time.','<button data-do="unsample">Clear them</button>'):note(...WISHLIST.news()||['']);
  $('#back').hidden=r.page=='home';
  const m=$('#main');m.classList.toggle('still',!!still);
  m.innerHTML=(PAGES[r.page]||home)(r.id);
  document.title=(MUSEUM.mine(r.page)?MUSEUM.title():r.page=='game'&&byId(r.id)?.title||r.page=='wish'&&WISHLIST.title(r.id)||r.page=='emulator'&&CENTER.title(r.id)||r.page=='storegame'&&STORE.title(r.id)||CAST.title(r)||SECRETS.title(r)||TITLES[r.page]||({profile:'Profile',duplicates:'Duplicates',activity:'Activity',compare:'Compare games',backgrounds:'Backgrounds',hand:'Handheld Mode',sources:'Sources',collection:collected(r.id)?.name}[r.page]||'Library'))+" - Hex's Library";
  if(key)$(`[data-k="${CSS.escape(key)}"]`)?.focus({preventScroll:true});
  if(!still)KIT.seen();KIT.ends();MUSEUM.after();ROULETTE.after();MUSIC.after();DOWNLOADS.top();STORE.greet();FORYOU.after();CINEMA.after();CAST.after();SECRETS.after();HAND.after();
  if(r.page=='hand'){if(r.id=='game')about(r.id2)}else if(r.page=='game'||r.page=='home')about(r.page=='game'?r.id:$('[data-about]')?.dataset.about);
}
// Descriptions are fetched when needed, so a big library stays quick.
async function about(id){
  if(!id||sample)return;const g=byId(id);if(!g)return;
  if(!abouts[id]||abouts[id].at!=g.looked+g.edited.join()+g.date+g.dev){const a=await ask('about',{id});if(!a)return;abouts[id]={...a,at:g.looked+g.edited.join()+g.date+g.dev}}
  const a=abouts[id];for(const el of $$(`[data-about="${id}"]`)){const short=el.dataset.short;
  let t=a.desc;if(short&&t){const s=t.split('\n')[0].match(/[^.!?]+[.!?]+(?=\s|$)/g)||[t];t='';for(const x of s){if(t&&(t+x).length>260)break;t+=x}}
  el.textContent=t||(short?'':S.busy?'Looking for a description...':'No description yet. You can write one with Edit details.');el.classList.toggle('soft',!a.desc);const h=el.closest('.h-about');if(h)h.hidden=!t&&!h.querySelector('.h-note')}
  const w=$('#wikiby');if(w)w.hidden=!(a.wiki&&a.desc&&!g.edited.includes('desc'));
}
function firstRun(){
  const linked=S.emus.length||S.folders.length;
  return `<section class="empty">${linked?`<h1>${S.busy?'Putting your games out':'No games found yet'}</h1><p>${S.busy?'Give it a moment.':"Your emulators didn't point to any. Where do you keep your games?"}</p>${S.busy?'':'<div class="set"><button class="btn go big" data-do="addfolder">Add a game folder</button><a class="btn big" href="#/store">Get a free game</a><a class="btn big" href="#/emulators">Emulators and folders</a></div>'}`
  :`<h1>Let's fill these shelves</h1><p>Connect an emulator and every game you have for it shows up here with its box, its story and your play time. Press Play and it starts in the right emulator.</p><div class="set"><button class="btn go big" data-do="detect" ${S.busy?'disabled':''}>Find my emulators</button><button class="btn big" data-do="sample">Look around with sample games</button></div><p style="font-size:16px">No emulator yet? <a class="link" href="#/emulators">Get one from the Emulator Center</a>, then pick a free game in the <a class="link" href="#/store">Game Store</a>.</p>`}</section>`;
}

// How many games each console has, in the order consoles are always shown.
const countBy=l=>{const m=new Map();for(const g of l){const k=SYS[g.sys]?g.sys:'other';m.set(k,(m.get(k)||0)+1)}return ORDER.filter(k=>m.has(k)).map(k=>[k,m.get(k)])};
let lead=0;
/// What the top of the home page can show: the game to carry on with, the pick of the week, the one of the day and the newest.
function leads(l){
  const week=Math.floor((Date.now()/864e5+3)/7),today=dayKey(new Date()),ready=l.filter(g=>!g.need),pool=ready.length?ready:l,out=[],add=(t,g)=>{if(g&&!out.some(x=>x.g==g))out.push({t,g})};
  const rank=g=>(g.shot?4:0)+(g.art=='box'?4:0)+(g.rating>=8||g.fav?2:0)+(isDone(g)?0:1)+hash(week+g.id)%1000/250,best=(p,f)=>p.length?p.reduce((a,b)=>f(b)>f(a)?b:a):null;
  add('Jump back in',recent(l).find(g=>!isDone(g)));
  const free=()=>pool.filter(g=>!out.some(x=>x.g==g));
  add('Featured this week',best(free(),rank));add('Game of the day',best(free(),g=>hash(today+g.id)));add('New on your shelf',AUTO.added[1](free()).find(g=>g.art=='box')||free()[0]);
  return out;
}
function home(){
  const l=visible();if(!l.length)return firstRun();
  const tops=leads(l),now=tops[lead]||tops[0],g=now.g,played=recent(l),cont=played.filter(x=>(x.status=='playing'||x.status=='')&&x!=g).slice(0,3),added=AUTO.added[1](l).slice(0,16),favs=l.filter(x=>x.fav).sort((a,b)=>b.last.localeCompare(a.last)||T(a,b)).slice(0,16),cons=countBy(l),mine=collections().map(c=>collected(c.id)).filter(c=>c.list.length).slice(0,4);
  const ses=hist().sessions.filter(s=>daysAgo(s.start)<7),done=l.filter(isDone).length;
  return `<section class="cine spot" aria-label="${now.t}" style="--sys:${sysOf(g)[1]}">${CINEMA.back(g)}
  <div class="front">${cover(g)}<div class="say"><p class="kick">${now.t}</p><h1><a href="#/game/${g.id}">${esc(g.title)}</a></h1><p class="soft">${esc([g.sysName,g.genre,g.date.slice(0,4),g.seconds>=30?hours(g.seconds)+' played':''].filter(Boolean).join(', '))}</p><p class="lede" data-about="${g.id}" data-short="1"></p><div class="set">${playBtn(g,1)}<a class="btn big" href="#/game/${g.id}">See the game</a></div></div></div>
  ${tops.length>1?`<div class="picks4" role="group" aria-label="Show at the top">${tops.map((x,i)=>`<button data-do="lead" data-n="${i}" data-k="lead${i}" aria-pressed="${x==now}"><span class="thumb">${cover(x.g)}</span><span><small>${x.t}</small><b>${esc(x.g.title)}</b></span></button>`).join('')}</div>`:''}</section>
  ${cont.length?`<section class="stack"><div class="head"><h2>Continue playing</h2><a class="link" href="#/history">Full history</a></div><div class="resume">${cont.map(x=>`<article>${shotOf(x)?`<img class="behind" src="${shotOf(x)}" alt="" loading="lazy">`:''}<a class="pic" href="#/game/${x.id}" tabindex="-1" aria-hidden="true">${cover(x)}</a><div><a href="#/game/${x.id}"><b>${esc(x.title)}</b></a><p>${esc(sysOf(x)[0])}</p><p>${[time(x.seconds),ago(x.last).toLowerCase()].filter(Boolean).join(', ')}</p>${x.note?`<p>“${esc(x.note.length>58?x.note.slice(0,56)+'...':x.note)}”</p>`:''}</div>${on(x)?'<span class="soft">Running</span>':x.need?'<span></span>':`<button class="btn go" data-do="launch" data-id="${x.id}" aria-label="Continue ${esc(x.title)}">${PLAY}</button>`}</article>`).join('')}</div></section>`:''}
  ${KIT.shelf('Recently added',row(added),{key:'added',href:'#/collection/added'})}
  ${played.length>3?KIT.shelf('Recently played',row(played.slice(0,16),lastly),{key:'played',href:'#/collection/played'}):''}
  ${favs.length?KIT.shelf('Favorites',row(favs),{key:'favs'}):''}
  ${cons.length>1?`<section class="stack"><h2>Browse by console</h2><div class="shelves">${cons.map(([k,n])=>`<a href="#/library" data-sys="${k}" data-k="b${k}" style="--c:${SYS[k][1]}"><svg class="kit" viewBox="0 0 48 48" aria-hidden="true">${DRAWN[MACHINE[k]||'pad']}</svg><b>${esc(SYS[k][0])}</b><span>${n1(n,'game')}</span></a>`).join('')}</div></section>`:''}
  ${mine.length?`<section class="stack"><div class="head"><h2>Your collections</h2><a class="link" href="#/collections">See all</a></div><div class="tiles">${mine.map(c=>tile('#/collection/'+c.id,c.name,c.list)).join('')}</div></section>`:''}
  <div class="duo"><section class="panel stack"><h2>Can't decide?</h2><div class="pick">${CAT}<div><p>Let the cat put a paw on one.</p><div class="set"><button class="btn go" data-do="random" data-k="random">Pick a random game</button><a class="btn" href="#/roulette">Spin the wheel</a></div><label class="check"><input type="checkbox" id="skipdone" ${store('skipdone')?'checked':''}> Skip games I've completed</label></div></div></section>
  <section class="panel stack"><div class="head"><h2>Your last seven days</h2><a class="link" href="#/stats">Statistics</a></div><dl class="glance"><div><dt>Played</dt><dd class="num">${hours(sum(ses,s=>s.seconds))}</dd></div><div><dt>Sessions</dt><dd class="num">${ses.length}</dd></div><div><dt>Different games</dt><dd class="num">${new Set(ses.map(s=>s.game)).size}</dd></div><div><dt>Completed so far</dt><dd class="num">${done} of ${l.length.toLocaleString()}</dd></div></dl></section></div>`;
}
const AIMED={open:['With active goals',g=>g.aims?.some(a=>!a.done)],done:['With completed goals',g=>g.aims?.some(a=>a.done)]},SORTS={sys:'Console',title:'Title',time:'Play time',added:'Recently added',last:'Recently played',rating:'Your rating',year:'Release date'},RATES={'9':[9,10,'Rated 9-10'],'7':[7,8,'Rated 7-8'],'5':[5,6,'Rated 5-6'],'1':[1,4,'Below 5'],'0':[0,0,'Not rated']};
function filtered(){
  const q=plain(F.q.trim());
  const l=games().filter(g=>(F.hidden?g.hidden:!g.hidden)&&(!F.fav||g.fav)&&(!F.sys||(SYS[g.sys]?g.sys:'other')==F.sys)&&(!F.genre||(F.genre=='?'?!g.genre:g.genre==F.genre))&&(!F.year||(F.year=='?'?!g.date:g.date.slice(0,4)==F.year))&&(!F.status||g.status==(F.status=='new'?'':F.status))&&(!F.aim||AIMED[F.aim][1](g))&&(!F.rate||g.rating>=RATES[F.rate][0]&&g.rating<=RATES[F.rate][1])&&(!q||plain(g.title+' '+g.official+' '+g.sysName).includes(q)));
  const o=g=>{const i=ORDER.indexOf(g.sys);return i<0?99:i};
  return l.sort({sys:(a,b)=>o(a)-o(b)||T(a,b),title:T,time:(a,b)=>b.seconds-a.seconds||T(a,b),added:(a,b)=>b.added.localeCompare(a.added)||T(a,b),last:(a,b)=>b.last.localeCompare(a.last)||T(a,b),rating:(a,b)=>b.rating-a.rating||T(a,b),year:(a,b)=>(a.date||'9').localeCompare(b.date||'9')||T(a,b)}[F.sort]||T);
}
const table=l=>`<div class="scroll panel"><table class="list"><tr><th></th><th>Title</th><th>Console</th><th>Genre</th><th>Released</th><th>Status</th><th class="num">Rating</th><th class="num">Played</th><th>Last played</th></tr>${l.map(g=>`<tr><td><span class="thumb">${cover(g)}</span></td><td><a href="#/game/${g.id}" data-k="g${g.id}">${esc(g.title)}</a></td><td>${esc(sysOf(g)[0])}</td><td>${esc(g.genre)}</td><td class="soft">${esc(g.date.slice(0,4))}</td><td>${status(g)}</td><td class="num">${g.rating||''}</td><td class="num">${g.seconds>=30?hours(g.seconds):''}</td><td class="soft">${g.last?ago(g.last):''}</td></tr>`).join('')}</table></div>`;
function shelves(l){
  const some=l.slice(0,limit),bySys=F.sort=='sys'&&!F.sys,even=bySys||!!F.sys&&F.sys!='other';
  return (F.view=='list'?table(some):`<div class="grid">${some.map((g,i)=>(bySys&&(!i||some[i-1].sys!=g.sys)?`<div class="label"><h2>${esc(g.sysName)}</h2><span class="num">${l.filter(x=>x.sys==g.sys).length}</span></div>`:'')+card(g,F.sort=='time'&&g.seconds>=30?hours(g.seconds):F.sort=='rating'&&g.rating?g.rating+' out of 10':F.sort=='last'&&g.last?ago(g.last):'',even)).join('')}</div>`)+(l.length>limit?'<div class="more"></div>':'');
}
function library(){
  if(!games().length)return firstRun();
  const all=games(),l=filtered(),genres=[...new Set(all.map(g=>g.genre).filter(Boolean))].sort(abc.compare),years=[...new Set(all.map(g=>g.date.slice(0,4)).filter(Boolean))].sort().reverse(),cons=countBy(all.filter(g=>F.hidden?g.hidden:!g.hidden)),any=F.sys||F.genre||F.year||F.status||F.rate||F.aim||F.fav||F.hidden||F.q;
  const pick=(id,label,opts)=>`<select data-f="${id}" data-k="f${id}" aria-label="${label}" class="${F[id]?'on':''}">${opt('',label,F[id])}${opts.map(o=>opt(o[0],o[1],F[id])).join('')}</select>`;
  const words={genre:F.genre=='?'?'No genre yet':F.genre,year:F.year=='?'?'No date yet':F.year,status:F.status&&STATUS[F.status=='new'?'':F.status],rate:F.rate&&RATES[F.rate][2],aim:F.aim&&AIMED[F.aim][0],q:F.q&&`“${F.q}”`},set=Object.entries(words).filter(x=>x[1]),more=['year','rate','aim'].filter(k=>F[k]).length,wide=F.more||more>0;
  const total=cons.reduce((n,x)=>n+x[1],0),dis=S.busy?'disabled':'';
  return `<div class="head"><div><h1>${F.hidden?'Hidden games':F.fav?'Favorites':F.sys?esc(sysLong(F.sys)):'My Library'}</h1><p role="status">${any?`${n1(l.length,'game')} of ${all.filter(g=>!g.hidden).length.toLocaleString()}`:n1(l.length,'game')}</p></div><a class="btn" href="#/compare">${ic('compare')}Compare</a><a class="btn" href="#/duplicates">${ic('twins')}Duplicates</a><button class="btn" data-do="rescan" data-k="rescan" ${dis}>${ic('refresh')}Rescan</button></div>
  <div class="stack"><div class="strips" role="group" aria-label="Console"><button class="chip" data-do="con" data-v="" data-k="con" aria-pressed="${!F.sys}">All <span class="num">${total.toLocaleString()}</span></button>${cons.map(([k,n])=>`<button class="chip" data-do="con" data-v="${k}" data-k="con${k}" aria-pressed="${F.sys==k}"><i style="--c:${SYS[k][1]}"></i>${SYS[k][0]} <span class="num">${n}</span></button>`).join('')}</div>
  <div class="filters">${pick('genre','Any genre',[...genres.map(x=>[x,x]),['?','No genre yet']])}${pick('status','Any status',[['new',STATUS['']],['playing',STATUS.playing],['done',STATUS.done],['full',STATUS.full]])}
  ${wide?pick('year','Any year',[...years.map(x=>[x,x]),['?','No date yet']])+pick('rate','Any rating',['9','7','5','1','0'].map(k=>[k,RATES[k][2]]))+pick('aim','Any goals',Object.entries(AIMED).map(([k,a])=>[k,a[0]])):''}${more?'':`<button class="btn" data-do="morefilters" data-k="morefilters" aria-expanded="${wide}">${ic('filter')}${wide?'Fewer filters':'More filters'}</button>`}
  <button class="btn" data-do="favs" data-k="favs" aria-pressed="${F.fav}">${ic('heart')}Favorites</button>${all.some(g=>g.hidden)?`<button class="btn" data-do="hiddens" data-k="hiddens" aria-pressed="${F.hidden}">Hidden</button>`:''}
  <span class="end">${F.view=='list'?'':`<label class="sizer" title="Size of the covers">${ic('picture')}<input type="range" id="size" data-k="size" min="120" max="260" step="4" value="${F.w}" aria-label="Size of the covers"></label>`}<select data-f="sort" data-k="fsort" aria-label="Sort by">${Object.entries(SORTS).map(o=>opt(o[0],'Sort: '+o[1].toLowerCase(),F.sort)).join('')}</select>${seg('view',F.view,[['grid',ic('grid')+'Grid'],['list',ic('list')+'List']])}</span></div>
  ${set.length||any?`<div class="fresh">${set.map(([k,t])=>`<button class="chip" data-do="unfilter" data-f="${k}" data-k="u${k}" aria-label="Remove the filter ${esc(t)}">${esc(t)}${ic('close')}</button>`).join('')}<button class="link" data-do="clear">Clear filters</button></div>`:''}</div>
  ${l.length?`<section aria-label="Games">${shelves(l)}</section>`:`<section class="empty"><h2>${F.q?`No game here called “${esc(F.q)}”.`:'No games match these filters.'}</h2><p>${F.q?'Check the spelling, or look for it in the Game Store.':'Take one away to see more.'}</p><div class="set"><button class="btn go" data-do="clear">Clear filters</button>${F.q?'<a class="btn" href="#/store">Game Store</a>':''}</div></section>`}`;
}
const KINDS={walkthrough:'Walkthrough',guide:'Strategy guide',manual:'Manual',wiki:'Wiki',other:'Other'};
// How sure it is that this game runs: what happened here before, and what the emulator says it opens.
function fitting(g){
  const end=g.path.replace(/(\.(zip|7z|apk))#.*/i,'$1').split('.').pop().toLowerCase(),l=S.emus.filter(e=>g.can.includes(e.id)),tell=e=>g.ran[e.id]=='ok'?['It has run here before','good']:g.ran[e.id]=='closed'?['It closed straight away last time','bad']:g.runs==e.kind?['Tried with this game, and it runs','good']:e.id==g.emu&&g.fails?['Known to stop working with this game','bad']:e.files.length&&!e.files.includes(end)&&!g.path.includes('#')?['It may not open .'+end+' files','bad']:['Plays this console, not tried with this game yet',''],no=S.emus.filter(e=>!l.includes(e)&&e.plays.includes(g.sys));
  return `<section class="panel stack"><h2>Compatibility</h2>${l.length||no.length?`<table class="cons">${l.map(e=>{const[t,k]=tell(e);return `<tr><td>${esc(e.name)}${e.id==g.emu?' <span class="soft">in use</span>':''}</td><td class="${k=='bad'?'warn':k=='good'?'standing good':'soft'}">${esc(e.missing?'Its program is missing':t)}</td></tr>`}).join('')}${no.map(e=>`<tr><td>${esc(e.name)}</td><td class="warn">Plays this console, but doesn't open .${esc(end)} files</td></tr>`).join('')}</table>`:`<p class="soft">Nothing on this PC plays it yet.</p>`}${g.fails?`<p class="hint">This game is known to stop working in the emulator in use. ${esc(CENTER.one(g.runs)?.name||'Another one')} runs it.</p>`:''}<div class="set"><a class="link" href="#/${g.need?g.need[2]:'emulators'}">${g.need?'Get one that does':'Emulator Center'}</a></div></section>`;
}

const tile=(href,name,l,empty)=>`<a class="tile" href="${href}"><div class="fan">${l.slice(0,5).map(cover).join('')||`<span class="none soft">${empty||'Nothing in here yet.'}</span>`}</div><div><b>${esc(name)}</b><span class="soft">${n1(l.length,'game')}</span></div></a>`;
function collectionsPage(){
  const mine=collections().map(c=>collected(c.id));
  return `<div class="head"><div><h1>Collections</h1><p>Group games any way you like. A game can be in as many as you want.</p></div><button class="btn go" data-do="newcoll" data-k="newcoll">New collection</button></div>
  ${mine.length?`<section class="stack"><h2>Yours</h2><div class="tiles">${mine.map(c=>tile('#/collection/'+c.id,c.name,c.list)).join('')}</div></section>`:`<section class="stack"><h2>Yours</h2><p class="soft">None yet. Here are a few to start from:</p><div class="chips">${['Favorite Games','Childhood Games','Games to Finish','Best Games Ever','All-Time Classics'].map(n=>`<button class="chip" data-do="newcoll" data-name="${n}">${n}</button>`).join('')}</div></section>`}
  <section class="stack"><h2>Kept up to date for you</h2><div class="tiles">${Object.keys(AUTO).map(k=>tile('#/collection/'+k,AUTO[k][0],collected(k).list,EMPTY[k])).join('')}</div></section>`;
}
const EMPTY={played:'Games you play show up here.',most:'Games you play show up here, longest first.',done:'Mark a game completed on its page and it lands here.',best:'Rate games on their pages to rank them here.',never:"You've tried every game you own.",added:'New games show up here.'};
function collectionPage(id){
  const c=collected(id);if(!c)return `<section class="empty"><h1>That collection is gone</h1><a class="btn go" href="#/collections">All collections</a></section>`;
  return `<div class="head"><div><h1>${esc(c.name)}</h1><p>${n1(c.list.length,'game')}${c.list.length?`, ${pct(c.list.filter(isDone).length,c.list.length)}% completed`:''}</p></div>${c.auto?'':`<button class="btn go" data-do="addgames" data-id="${c.id}">Add or remove games</button><button class="btn" data-do="renamecoll" data-id="${c.id}">Rename</button><button class="btn" data-do="dropcoll" data-id="${c.id}">Delete</button>`}</div>
  ${c.list.length?`<div class="grid">${c.list.slice(0,limit).map(g=>card(g,id=='most'?hours(g.seconds):id=='best'?g.rating+' out of 10':id=='played'?ago(g.last):'')).join('')}</div>${c.list.length>limit?'<div class="more"></div>':''}`:`<p class="soft">${EMPTY[id]||'Nothing in here yet. Add some games to get it going.'}</p>`}`;
}

function periods(){
  const now=new Date(),out=[];
  if(range=='day')for(let i=29;i>=0;i--){const d=day0(now);d.setDate(d.getDate()-i);const e=new Date(d);e.setDate(e.getDate()+1);out.push([d,e,d.toLocaleDateString(undefined,{month:'short',day:'numeric'}),d.toLocaleDateString(undefined,{weekday:'long',month:'long',day:'numeric'})])}
  else for(let i=11;i>=0;i--){const d=range=='week'?day0(now):new Date(now.getFullYear(),now.getMonth()-i,1);if(range=='week')d.setDate(d.getDate()-d.getDay()-i*7);const e=new Date(d);range=='week'?e.setDate(e.getDate()+7):e.setMonth(e.getMonth()+1);out.push([d,e,range=='week'?d.toLocaleDateString(undefined,{month:'short',day:'numeric'}):d.toLocaleDateString(undefined,{month:'short'}),range=='week'?'Week of '+d.toLocaleDateString(undefined,{month:'long',day:'numeric'}):d.toLocaleDateString(undefined,{month:'long',year:'numeric'})])}
  return out;
}
function growth(l){
  const at=l.map(g=>new Date(g.added)).filter(d=>!isNaN(d)).sort((a,b)=>a-b);if(!at.length)return[];
  const now=new Date();let first=new Date(at[0].getFullYear(),at[0].getMonth(),1);const floor=new Date(now.getFullYear(),now.getMonth()-23,1),least=new Date(now.getFullYear(),now.getMonth()-5,1);if(first<floor)first=floor;if(first>least)first=least;
  const out=[];for(const d=new Date(first);d<=now;d.setMonth(d.getMonth()+1)){const e=new Date(d);e.setMonth(e.getMonth()+1);out.push({t:d.toLocaleDateString(undefined,{month:'short'}),long:d.toLocaleDateString(undefined,{month:'long',year:'numeric'}),v:at.filter(x=>x<e&&(grow=='total'||x>=d)).length})}
  return out;
}
function stats(){
  const l=visible();if(!l.length)return firstRun();
  const total=sum(l,g=>g.seconds),rated=l.filter(g=>g.rating),done=l.filter(isDone).length,ses=hist().sessions,most=AUTO.most[1](l).slice(0,8),consT=group(l,g=>g.sysName,g=>g.seconds).filter(x=>x[1]>=30),genT=group(l,g=>g.genre||'No genre yet',g=>g.seconds).filter(x=>x[1]>=30),consN=group(l,g=>g.sysName,()=>1),rates=Array.from({length:10},(_,i)=>({t:String(i+1),long:i+1+' out of 10',v:rated.filter(g=>g.rating==i+1).length}));
  const none='<p class="soft">Play something and it shows up here.</p>';
  return `<div class="head"><div><h1>Statistics</h1><p>${ses.length?`${n1(ses.length,'session')} so far, ${hours(sum(ses,s=>s.seconds)/ses.length)} long on average.`:'Your play time is counted from the moment a game starts to the moment it closes.'}</p></div></div>
  <div class="facts">${fact(total>=30?hours(total):'0 h','played in total','#/history')}${fact(l.length.toLocaleString(),l.length==1?'game':'games','#/library')}${fact(done,'completed','#/collection/done')}${fact(pct(done,l.length)+'%','of the collection completed')}${fact(rated.length?(sum(rated,g=>g.rating)/rated.length).toFixed(1):'None','average rating','#/collection/best')}</div>
  <section class="panel"><div class="head"><h2>Play time</h2>${seg('range',range,[['day','30 days'],['week','12 weeks'],['month','12 months']])}</div>${cols(periods().map(([a,b,t,long])=>({t,long,v:sum(ses.filter(s=>{const d=new Date(s.start);return d>=a&&d<b}),s=>s.seconds)})),hours,'Play time')}</section>
  <div class="half"><section class="panel stack"><h2>Most played games</h2>${most.length?bars(most.map(g=>({t:g.title,v:g.seconds,n:hours(g.seconds),href:'#/game/'+g.id,tip:`${g.title}\n${hours(g.seconds)} over ${n1(g.plays,'session')}`}))):none}</section>
  <section class="panel stack"><h2>Play time by console</h2>${consT.length?bars(consT.map(([t,v])=>({t,v,n:hours(v),tip:`${t}\n${hours(v)}, ${pct(v,total)}% of your time`}))):none}</section>
  <section class="panel stack"><h2>Play time by genre</h2>${genT.length?bars(genT.slice(0,10).map(([t,v])=>({t,v,n:hours(v),tip:`${t}\n${hours(v)}, ${pct(v,total)}% of your time`}))):none}</section>
  <section class="panel stack"><h2>Games by console</h2>${bars(consN.map(([t,v])=>({t,v,n:String(v)})))}</section></div>
  <section class="panel stack"><h2>Completion</h2>${statusSplit(l)}</section>
  <div class="half"><section class="panel"><div class="head"><h2>Games added</h2>${seg('grow',grow,[['each','Each month'],['total','Running total']])}</div>${cols(growth(l),v=>v.toLocaleString(),'Games')}</section>
  <section class="panel"><h2>Your ratings</h2>${rated.length?cols(rates,v=>String(v),'Games'):'<p class="soft" style="margin-top:16px">Rate a few games and the spread shows up here.</p>'}</section></div>`;
}

function historyPage(){
  const h=hist(),all=[],known=new Set(games().map(g=>g.id));
  if(histKind=='all'||histKind=='play')h.sessions.forEach(s=>all.push({at:s.start,k:'play',...s}));
  if(histKind=='all'||histKind=='done')h.events.forEach(e=>all.push({...e,k:e.kind}));
  if(histKind=='all'||histKind=='add')games().forEach(g=>g.added&&all.push({at:g.added,k:'add',game:g.id,title:g.title,sysName:g.sysName}));
  const days=new Map();for(const x of all.sort((a,b)=>b.at.localeCompare(a.at))){const k=dayKey(new Date(x.at));days.has(k)?days.get(k).push(x):days.set(k,[x])}
  const list=[...days].slice(0,histShow),name=x=>known.has(x.game)?`<a href="#/game/${x.game}"><b>${esc(x.title)}</b></a>`:`<b>${esc(x.title)}</b>`,pic=x=>`<span class="thumb">${byId(x.game)?cover(byId(x.game)):''}</span>`,clock=x=>new Date(x.at).toLocaleTimeString(undefined,{hour:'numeric',minute:'2-digit'});
  return `<div class="head"><div><h1>History</h1><p>${h.sessions.length?`${time(sum(h.sessions,s=>s.seconds))||'A few seconds'} across ${n1(h.sessions.length,'session')}.`:'Every session, finished game and new arrival, newest first.'}</p></div>${seg('hist',histKind,[['all','Everything'],['play','Played'],['done','Completed'],['add','Added']])}<a class="btn" href="#/activity">Activity feed</a></div>
  ${h.sessions.length?`<section class="panel">${heat(h.sessions)}</section>`:''}
  ${list.length?`<section class="stack" style="gap:26px">${list.map(([k,l])=>{const plays=l.filter(x=>x.k=='play'),adds=l.filter(x=>x.k=='add'),t=sum(plays,x=>x.seconds);
    return `<div class="day"><h3>${ago(l[0].at)}${t?`<br><span class="soft num">${hours(t)}</span>`:''}</h3><ul>${l.filter(x=>x.k!='add').map(x=>`<li>${pic(x)}<div>${name(x)}<br><span class="soft">${x.k=='play'?'Played on '+esc(x.sysName):x.k=='full'?'Completed 100%':'Completed'}</span></div><span class="num">${x.k=='play'?hours(x.seconds)+', ':''}${clock(x)}</span></li>`).join('')}${adds.length?adds.length<4?adds.map(x=>`<li>${pic(x)}<div>${name(x)}<br><span class="soft">Added to the library</span></div></li>`).join(''):`<li><span class="thumb">${cover(byId(adds[0].game))}</span><div><b>${adds.length} games added</b><br><span class="soft">${esc(adds.slice(0,3).map(x=>x.title).join(', '))} and ${adds.length-3} more</span></div></li>`:''}</ul></div>`}).join('')}</section>${days.size>histShow?'<button class="btn" data-do="morehist" style="justify-self:start">Show earlier days</button>':''}`:'<p class="soft">Nothing here yet. Play a game and it will be.</p>'}`;
}

function profile(){
  const l=visible(),k=look(),best=AUTO.best[1](l).slice(0,10),last=recent(l).slice(0,10);
  const art=[...new Set([...best,...last,...l.filter(g=>g.fav),...l])].filter(g=>g.art=='box').slice(0,14),pic=bgUrl(k),first=l.map(g=>g.added).filter(Boolean).sort()[0];
  return `<section class="banner"><div class="art"${pic?` style="background-image:url('${pic}')"`:''}>${pic?'':art.map(g=>`<img src="/cover/${g.id}?v=${g.artV}" alt="">`).join('')}</div><div class="who">${face(124,k)}<div><h1>${esc(k.name||'Your profile')}</h1><p class="soft">${first?'Collecting here since '+new Date(first).toLocaleDateString(undefined,{month:'long',year:'numeric'}):'No games yet'}</p></div><div class="set" style="flex:none"><button class="btn" data-do="profiles" data-k="profiles">Switch profile</button><button class="btn go" data-do="tune" data-k="tune">Customize</button></div></div></section>
  ${l.length?SHOWCASE.wall():firstRun()}`;
}

function emulators(){
  return `${CENTER.list()}
  ${SETTINGS.folders()}
  <section class="panel"><div class="head"><div><h2>Pictures, details and playing in full screen</h2><p>These are on the settings page now, together with updates and the desktop shortcut.</p></div><a class="btn" href="#/settings" data-k="tosettings">${ic('settings')}Settings</a></div></section>`;
}
function duplicates(){
  if(!dupes){if(!sample)ask('duplicates').then(r=>{if(r){dupes=r;if(route().page=='duplicates')draw(true)}});if(sample)dupes={same:[],alike:[]}}
  const list=(l,why)=>l.map(ids=>ids.map(byId).filter(g=>g&&!g.hidden)).filter(x=>x.length>1).map(x=>`<section class="panel stack"><div><h3>${esc(x[0].title)}</h3><p class="soft">${why}</p></div><table>${x.map(g=>`<tr><td><a class="link" href="#/game/${g.id}">${esc(g.path)}</a></td><td class="num">${size(g.size)}</td><td class="num">${g.seconds>=30?hours(g.seconds):'Not played'}</td><td class="num"><button class="link" data-do="hideone" data-id="${g.id}">Hide this one</button></td></tr>`).join('')}</table></section>`).join('');
  const a=dupes&&list(dupes.same,'Identical files'),b=dupes&&list(dupes.alike,'Same game, but a different version or region');
  return `<div class="head"><div><h1>Duplicates</h1><p>Hiding one only takes it off the shelf. I never delete game files; use its page to find the file if you want to.</p></div></div>${!dupes?'<p class="soft">Comparing your games...</p>':a||b?`<div class="stack">${a}${b}</div>`:'<section class="empty"><h2>No duplicates found.</h2><a class="btn" href="#/library">Back to the library</a></section>'}`;
}

// ---------- customize ----------
const PAGECOLORS=['#13100a','#3d0f16','#2c1240','#10234f','#0b4544','#17402a','#8c2f14','#f4e6bd'],ACCENTS=['#f7b90f','#ff6b4a','#e0457b','#a06bff','#4d8dff','#2fc3b2','#7fd13b','#f2f2f2'];
function tune(){
  const d=draft,p=$('#tune'),k=p.contains(document.activeElement)&&document.activeElement.dataset.k,top=p.querySelector('.in')?.scrollTop||0;
  if(!d){p.hidden=true;dress();return}
  const sw=(key,list)=>`<div class="set">${list.map(c=>`<button class="sw" style="--c:${c}" data-tint="${key}" data-c="${c}" data-k="${key+c}" aria-label="${c}" aria-pressed="${d[key]==c}"></button>`).join('')}<label class="sw any" title="Any color"${list.includes(d[key])?'':' style="outline:3px solid var(--mark);outline-offset:2px"'}><input type="color" data-any="${key}" data-k="any${key}" value="${d[key]}" aria-label="Any color"></label></div>`;
  const slide=(key,t,a,b,u)=>`<label class="slide">${t}<input type="range" data-slide="${key}" data-k="sl${key}" min="${a}" max="${b}" value="${d[key]}"><span class="num">${d[key]}${u}</span></label>`,has=bgUrl(d);
  p.innerHTML=`<div class="in"><div><h1 style="font-size:28px">Customize</h1><p style="margin-top:8px">Changes show straight away, but nothing is kept until you press Save.</p></div><p role="alert" hidden></p>
  <section><h2>You</h2><div class="pick">${face(84,d)}<div><input id="myname" data-k="name" maxlength="24" value="${esc(d.name)}" placeholder="Your name" aria-label="Your name" autocomplete="off" style="width:100%"><div class="set"><button class="btn" data-do="pickme" data-k="pickme">${meUrl(d)?'Change picture':'Choose a picture'}</button>${meUrl(d)?'<button class="link" data-do="dropme">Remove</button>':''}</div></div></div></section>
  ${route().page=='profile'?SHOWCASE.editor():''}
  <section><h2>Theme</h2><div class="themes">${Object.entries(THEMES).map(([id,t])=>`<button data-theme-id="${id}" data-k="t${id}" style="--p:${t[1]};--q:${t[2]};--i:${contrast('#ffffff',t[1])>4.5?'#fff':'#1b1712'}" aria-pressed="${d.theme==id}">${t[0]}</button>`).join('')}</div></section>
  <section><h2>Accent color</h2>${sw('accent',ACCENTS)}</section>
  <section><h2>Background color</h2>${sw('bgColor',PAGECOLORS)}</section>
  <section><h2>Moving background</h2><p>${d.scene.kind?`${esc(SCENES.name(d.scene.kind))} is in use, in front of your picture and color.`:'Scenes, particles, landscapes, or a GIF or WebM of your own.'}</p><div class="set" style="margin-top:10px"><button class="btn" data-do="toscenes" data-k="toscenes">Backgrounds</button>${d.scene.kind?'<button class="link" data-do="sceneoff">Turn it off</button>':''}</div></section>
  <section><h2>Background picture</h2><div class="set"><button class="btn" data-do="pickbg" data-k="pickbg">${has?'Change picture':'Choose a picture'}</button>${has?'<button class="link" data-do="dropbg">Remove</button>':''}</div>${has?`<label class="check"><input type="checkbox" id="bgon" data-k="bgon" ${d.bgOn?'checked':''}> Show the picture</label>`:''}${has&&d.bgOn?slide('bgBright','Brightness',10,100,'%')+slide('bgBlur','Blur',0,40,'')+slide('bgOpacity','Opacity',10,100,'%')+'<p>If a picture is too bright or busy to read over, it is toned down just enough behind the text.</p>':''}
  <p style="margin-top:10px">Pictures are checked for adult content on this PC before they are used. They are never uploaded, and your original file is never changed.</p></section>
  ${route().page=='profile'?'':SHOWCASE.editor()}
  <section><button class="btn" data-do="resetlook" data-k="reset">Reset to the original look</button></section></div><div class="end"><button class="btn go" data-do="savelook" data-k="save">Save</button><button class="btn" data-do="cancellook" data-k="cancel">Cancel</button></div>`;
  p.hidden=false;p.querySelector('.in').scrollTop=top;if(k)p.querySelector(`[data-k="${CSS.escape(k)}"]`)?.focus({preventScroll:true});
  dress();
}
// Choose, check, then use. Nothing is shown or kept until the check has passed.
async function choose(what,extra){
  const game=['cover','museum','wish','cast'].includes(what)?route().id:'';if(game&&sample){say('These are sample games. Connect an emulator to use your own.');return}
  const got=await ask('pickpicture',{});if(!got?.pending)return;
  const lock=v=>$$('#tune button,#main button').forEach(b=>b.disabled=v),stop=async t=>{await ask('droppicture');lock(false);if(!game)tune();say(t)};
  lock(true);say('Checking the picture. The first time takes a few seconds.');
  let c;
  try{
    const res=await fetch('/pending/'+got.pending),bmp=await createImageBitmap(await res.blob()),max={me:640,cover:1280,wish:1280,bg:2560,museum:extra?.back?2560:1920,cast:1280}[what],k=Math.min(1,max/Math.max(bmp.width,bmp.height));
    c=document.createElement('canvas');c.width=Math.max(1,Math.round(bmp.width*k));c.height=Math.max(1,Math.round(bmp.height*k));
    const x=c.getContext('2d');x.fillStyle='#13100a';x.fillRect(0,0,c.width,c.height);x.imageSmoothingQuality='high';x.drawImage(bmp,0,0,c.width,c.height);bmp.close();
  }catch{return stop("That picture looks damaged and couldn't be opened. Try another copy of it, or save it again as a PNG or JPEG.")}
  let bad;
  try{bad=adult(await scores(c))}catch{return stop("The picture check couldn't run, so the picture wasn't used. Close the library, open it and try again.")}
  if(bad)return stop(bad=='part'?"Part of that picture looks like adult content, so it wasn't used. The check does make mistakes: if this is one, crop that part out or pick another. Your file hasn't been touched.":"That picture looks like adult content, so it wasn't used. The check does make mistakes: if this is one, try a different crop or another picture. Your file hasn't been touched.");
  const body={id:got.pending,what,game,...extra,data:c.toDataURL(Math.max(c.width,c.height)>400?'image/jpeg':'image/png',.92).split(',')[1]};
  if(game){await api('usepicture',body);lock(false);return}
  const r=await ask('usepicture',body);
  if(r&&draft){if(what=='me')draft.meDraft=r.draft;else{draft.bgDraft=r.draft;draft.bgOn=true;draft.scene={...draft.scene,kind:''}}tune();if(route().page=='profile')draw(true)}else lock(false);
}

// ---------- pop-ups ----------
function pop(title,inner,save,go){
  const d=$('#dlg');d.innerHTML=`<form method="dialog"><h2 id="dt">${esc(title)}</h2><p role="alert" hidden></p>${inner}<div class="end"><button type="button" class="btn" data-do="shut">Cancel</button><button class="btn go">${save}</button></div></form>`;
  d.querySelector('form').onsubmit=async e=>{e.preventDefault();const f=Object.fromEntries(new FormData(e.target));if(await go(f,e.target)&&d.open)d.close()};
  if(!d.open)d.showModal();
}
const field=(n,t,v,x='')=>`<label class="f">${t}<input name="${n}" value="${esc(v)}" autocomplete="off" ${x}></label>`;
function setupForm(id,b){
  const e=S.emus.find(x=>x.id==id);
  if(e&&!e.extra)return pop(e.name+' options',field('args','Extra launch options',e.args,'maxlength="500"')+'<p class="soft">Added every time a game starts in it. Leave empty if you are not sure.</p>','Save',f=>api('savesetup',{id,args:f.args}));
  const v=b||{name:e?.name||'',kind:e?.kind||'custom',path:e?.path||'',args:e?.args||'',core:e?.core||'',systems:e?.systems||[]};
  pop(e?'Edit setup':'Add another setup',`<p class="soft">Use this for a second copy of an emulator with different options, or for any emulator not listed here.</p>${field('name','Name',v.name,'required maxlength="40"')}
  <label class="f">Type<select name="kind">${opt('custom','Another emulator',v.kind)}${S.known.map(k=>opt(k.id,k.name,v.kind)).join('')}</select></label><label class="f">Program<span class="set" style="flex-wrap:nowrap"><input name="path" value="${esc(v.path)}" required style="flex:1"><button type="button" class="btn" data-do="pickprogram">Browse</button></span></label>
  <label class="f" id="corebox" ${v.kind=='retroarch'?'':'hidden'}>Core (leave empty to choose by console)<span class="set" style="flex-wrap:nowrap"><input name="core" value="${esc(v.core)}" style="flex:1"><button type="button" class="btn" data-do="pickcore">Browse</button></span></label>
  ${field('args','Launch options',v.args,'maxlength="500" placeholder="{game}"')}<p class="soft" style="font-size:14px">Write {game} where the game file goes, or leave it out to put it last.</p>
  <div><b>Consoles it plays</b><p class="soft" style="font-size:14px">For a listed emulator, leave these empty to use everything it can play.</p><div class="ticks">${S.systems.map(s=>`<label class="check"><input type="checkbox" name="sys-${s.id}" ${v.systems.includes(s.id)?'checked':''}> ${esc(s.name)}</label>`).join('')}</div></div>`,'Save',f=>api('savesetup',{id:id||'',name:f.name,kind:f.kind,path:f.path.trim(),core:f.core.trim(),args:f.args,systems:Object.keys(f).filter(k=>k.startsWith('sys-')).map(k=>k.slice(4))}));
}
// ---------- changing a cover, for a game or a wish ----------
let altTurn=0,altWait=0;
const covered=()=>{const id=route().id;return route().page=='wish'?S.wishes.find(w=>w.id==id):byId(id)};
function coverForm(){
  const g=covered();if(!g)return;if(sample)return say('These are sample games. Connect an emulator to use your own.');
  pop('Change the cover',`<div class="set"><button type="button" class="btn go" data-do="coverown">Use my own picture</button><button type="button" class="btn" data-do="coverplain">Use a plain card</button>${g.customArt?'<button type="button" class="btn" data-do="coverauto">Go back to the automatic one</button>':''}</div>
  <p class="soft">Whatever you pick stays, even after a rescan.</p><label class="f">Or choose another from the collection<input type="search" id="altq" autocomplete="off" placeholder="${esc(g.title)}"></label><div id="alts" class="alts" aria-live="polite"><p class="soft">Looking...</p></div>`,'Close',()=>true);
  $('#dlg [data-do=shut]').remove();alts('');
}
async function alts(q){
  const g=covered(),me=++altTurn,r=await ask('covers',{id:g.id,what:route().page,q}),box=$('#alts');if(me!=altTurn||!box)return;
  if(!r){box.innerHTML='<p class="soft">The collection can\'t be reached right now.</p>';return}
  box.innerHTML=r.list.length?r.list.map(x=>`<button type="button" class="alt" data-do="coverpick" data-id="${x.id}" aria-pressed="${x.name==r.now}"><img src="/boxart/${r.sys}/${x.id}" alt="" loading="lazy"><span>${esc(x.name)}</span></button>`).join(''):`<p class="soft">${r.sys?q?'Nothing by that name for this console.':'The collection has no cover for this game. You can search for another title, or use your own picture.':'There is no collection for this console. You can use your own picture.'}</p>`;
}
document.addEventListener('input',e=>{if(e.target.id=='altq'){clearTimeout(altWait);altWait=setTimeout(()=>alts(e.target.value.trim()),300)}});
async function setCover(how,x){const g=covered(),r=await api('setcover',{id:g.id,what:route().page,how,...x});if(r){const d=$('#dlg');if(d.open)d.close()}return r}

const here=()=>route().id,edit=body=>api('game',{id:here(),...body});

const acts={...MUSEUM.acts,...ROULETTE.acts,...WISHLIST.acts,...PEOPLE.acts,...COMPARE.acts,...MUSIC.acts,...NEWS.acts,...DOWNLOADS.acts,...CENTER.acts,...STORE.acts,...AIMS.acts,...HEALTH.acts,...FILES.acts,...SCENES.acts,...HAND.acts,...SECRETS.acts,...FORYOU.acts,...SHOWCASE.acts,...CINEMA.acts,...CAST.acts,...KIT.acts,...SETTINGS.acts,
  back:()=>history.length>1?history.back():location.hash='#/',
  launch:async b=>{const g=byId(b.dataset.id);await saveMemo();if(await api('launch',{id:g.id})){MUSIC.pause();say('Starting '+g.title)}},
  random:()=>{const skip=$('#skipdone')?.checked,l=visible().filter(g=>!skip||!isDone(g)),r=l.filter(g=>!g.need),p=r.length?r:l;if(!p.length)return say(skip&&visible().length?'You have completed them all. Untick the box to pick from everything.':'There are no games to pick from yet.');const g=p[Math.random()*p.length|0];location.hash='#/game/'+g.id;say('The cat put its paw on this one.')},
  sample:()=>{sample=true;draw();scrollTo(0,0)},unsample:()=>{sample=false;dupes=null;F.sys='';location.hash='#/';draw()},
  // library
  lead:b=>{lead=+b.dataset.n;draw(true)},con:b=>setF({sys:b.dataset.v}),morefilters:()=>setF({more:!F.more}),unfilter:b=>{const k=b.dataset.f;if(k=='q')$('#q').value='';setF({[k]:''})},
  rescan:async()=>{dupes=null;const n=S.games.length;if(!await api('rescan'))return;await quiet();const k=S.games.length-n;say(k?`${n1(Math.abs(k),'game')} ${k>0?'added':'gone'}.`:'Everything is up to date.')},
  favs:()=>setF({fav:!F.fav}),hiddens:()=>setF({hidden:!F.hidden}),clear:()=>{$('#q').value='';setF({sys:'',genre:'',year:'',status:'',rate:'',aim:'',fav:false,hidden:false,q:''})},
  genre:b=>{setF({sys:'',genre:b.dataset.g,year:'',status:'',rate:'',aim:'',fav:false,hidden:false,q:''},1);location.hash='#/library'},
  hideone:async b=>{if(await api('game',{id:b.dataset.id,hidden:true})){dupes=null;draw(true);say('Hidden. Library, then Hidden, brings it back.')}},
  // one game
  fav:()=>edit({fav:!byId(here()).fav}),hide:()=>edit({hidden:!byId(here()).hidden}),rate:b=>edit({rating:+b.dataset.n}),reveal:()=>api('reveal',{id:here()}),
  covers:()=>coverForm(),coverown:()=>{$('#dlg').close();return choose(route().page=='wish'?'wish':'cover')},coverpick:async b=>{const n=b.textContent;if(await setCover('pick',{pick:b.dataset.id}))setTimeout(()=>say('Cover changed to '+n+'.'),80)},coverplain:()=>setCover('plain'),coverauto:()=>{$('#dlg').close();return route().page=='wish'?api('wishuncover',{id:here()}):api('clearcover',{id:here()})},
  clearcover:()=>api('clearcover',{id:here()}),
  help:b=>{const g=byId(here());return ask('help',{id:g.id,site:b.dataset.site,url:b.dataset.url,title:g.title,system:g.sysName,part:$('#part')?.value||''})},
  dropguide:()=>edit({guide:''}),droplink:b=>api('droplink',{id:here(),url:b.dataset.url}),pickmanual:()=>api('pickmanual',{id:here()}),dropmanual:()=>api('dropmanual',{id:here()}),openmanual:()=>api('openmanual',{id:here()}),
  linkform:()=>pop('Save a link',field('url','Web address','','required placeholder="https://" inputmode="url"')+field('title','Name (optional)','','maxlength="80"')+`<label class="f">What is it?<select name="kind">${Object.entries(KINDS).map(k=>opt(k[0],k[1],'walkthrough')).join('')}</select></label>`,'Save link',f=>api('addlink',{id:here(),...f})),
  edit:async()=>{const g=byId(here());if(sample)return say('These are sample games. Connect an emulator to use your own.');await saveMemo();const a=await ask('about',{id:g.id});if(!a)return;
    pop('Edit details',field('title','Title',g.title,'required maxlength="200"')+field('dev','Developer',g.dev,'maxlength="120"')+field('pub','Publisher',g.pub,'maxlength="120"')+field('genre','Genre',g.genre,'maxlength="60" list="genres"')+`<datalist id="genres">${[...new Set(games().map(x=>x.genre).filter(Boolean))].map(x=>`<option value="${esc(x)}">`).join('')}</datalist>`+field('date','Release date',g.date,'maxlength="10" placeholder="2004-11-18, or just 2004"')+`<label class="f">Description<textarea name="desc" rows="7" maxlength="4000">${esc(a.desc)}</textarea></label><p class="soft">Anything you change here stays as you wrote it, even after a rescan.</p>${g.edited.length||g.customTitle?'<button type="button" class="link" data-do="resetinfo">Undo my changes and look it all up again</button>':''}`,'Save',f=>{delete abouts[g.id];return api('game',{id:g.id,...f})})},
  resetinfo:async()=>{const id=here();$('#dlg').close();delete abouts[id];if(await api('resetinfo',{id})){await quiet();delete abouts[id];about(id)}},
  collect:()=>{const g=byId(here()),cs=collections();pop('Collections',`${cs.map(c=>`<label class="check"><input type="checkbox" name="${c.id}" ${c.games.includes(g.id)?'checked':''}> ${esc(c.name)}</label>`).join('')}${field('+new',cs.length?'Or start a new one':'Name your first collection','','maxlength="40"')}`,'Save',async f=>{for(const c of cs)if(!!f[c.id]!=c.games.includes(g.id)&&!await api('collect',{id:c.id,games:[g.id],on:!!f[c.id]}))return;return f['+new'].trim()?api('newcollection',{name:f['+new'],games:[g.id]}):true})},
  // collections
  newcoll:b=>pop('New collection',field('name','Name',b.dataset.name||'','required maxlength="40"'),'Create',async f=>{const r=await api('newcollection',f);if(r)location.hash='#/collection/'+r.collections.at(-1).id;return r}),
  renamecoll:b=>pop('Rename collection',field('name','Name',collected(b.dataset.id).name,'required maxlength="40"'),'Rename',f=>api('renamecollection',{id:b.dataset.id,name:f.name})),
  dropcoll:b=>pop(`Delete “${collected(b.dataset.id).name}”?`,'<p>Only the collection goes. Your games stay where they are.</p>','Delete',async()=>{const r=await api('dropcollection',{id:b.dataset.id});if(r)location.replace('#/collections');return r}),
  addgames:b=>{const c=collections().find(x=>x.id==b.dataset.id);pop(c.name,`<input id="pickq" type="search" placeholder="Find a game" aria-label="Find a game" autocomplete="off"><div class="pickgames">${visible().sort(T).map(g=>`<label class="check" data-t="${esc(plain(g.title))}"><input type="checkbox" name="${g.id}" ${c.games.includes(g.id)?'checked':''}> <span>${esc(g.title)} <span class="soft">${esc(sysOf(g)[0])}</span></span></label>`).join('')}</div>`,'Save',async f=>{const now=visible().map(g=>g.id),add=now.filter(i=>f[i]&&!c.games.includes(i)),drop=now.filter(i=>!f[i]&&c.games.includes(i));if(drop.length&&!await api('collect',{id:c.id,games:drop,on:false}))return;return add.length?api('collect',{id:c.id,games:add,on:true}):true})},
  morehist:()=>{histShow+=60;draw(true)},
  // emulators
  detect:async()=>{sample=false;const n0=S.emus.length;if(!await api('detect'))return;await quiet();const n=S.emus.length;say(n>n0?`Connected ${n1(n-n0,'emulator')}.`:n?'No other emulators were found.':'No emulators were found in the usual places. Press Connect under one to show me where it is.')},
  connect:b=>{sample=false;return api('connect',{id:b.dataset.id})},disconnect:b=>api('disconnect',{id:b.dataset.id}),readfolders:async b=>{if(await api('readfolders',{id:b.dataset.id})){await quiet();say('Done. '+n1(S.games.length,'game')+' in the library.')}},
  setup:b=>{sample=false;setupForm(b.dataset.id)},dropsetup:b=>pop('Remove this setup?','<p>The emulator itself stays on your PC. Games that used it go back to the default.</p>','Remove',()=>api('dropsetup',{id:b.dataset.id})),
  pickprogram:async b=>{const r=await ask('pickprogram');if(r?.path)b.form.path.value=r.path},pickcore:async b=>{const r=await ask('pickcore',{near:b.form.path.value});if(r?.path)b.form.core.value=r.path},
  addfolder:()=>{sample=false;return api('addfolder')},removefolder:b=>api('removefolder',{path:S.folders[+b.dataset.i].path}),
  art:async()=>{const c=()=>sum(S.games,g=>(g.art=='box')+(g.shot>0)+(g.titleShot>0)),a=c();if(!await api('art'))return;await quiet();const n=c()-a;say(S.artNote||(n?`Found ${n1(n,'new picture')}.`:'Nothing new turned up.'))},
  info:async()=>{const c=()=>sum(S.games,g=>!!g.dev+!!g.genre+!!g.date),a=c();if(!await api('info'))return;await quiet();abouts={};say(S.infoNote||(c()>a?'Found new details.':'Nothing new turned up.'))},
  shortcut:async()=>{if(await api('shortcut'))say(LINUX?"Done. Look for Hex's Library in your apps menu.":"Done. Look for Hex's Library on your desktop.")},
  // customize
  tune:()=>{draft={...S.look,shows:SHOWCASE.copy()};tune();$('#myname').focus()},pickme:()=>choose('me'),pickbg:()=>choose('bg'),
  dropme:()=>{draft.meDraft=draft.meV=0;tune();redo()},dropbg:()=>{draft.bgDraft=draft.bgV=0;draft.bgOn=false;tune();redo()},
  resetlook:()=>{Object.assign(draft,FRESH,{bgOn:false,scene:{...draft.scene,kind:''}});tune();redo();say('Back to the original look. Your name and pictures are still here. Press Save to keep it.')},
  savelook:async()=>{const d=draft,pick=w=>d[w+'Draft']?'draft':d[w+'V']?'keep':'none',body={name:d.name,theme:d.theme,accent:d.accent,bgColor:d.bgColor,bgOn:!!d.bgOn,bgBright:d.bgBright,bgBlur:d.bgBlur,bgOpacity:d.bgOpacity,bg:pick('bg'),me:pick('me'),shows:d.shows,scene:d.scene.kind?'':'off'};const r=await ask('savelook',body);if(!r)return;S=r;draft=null;tune();draw(true);say('Saved.')},
  toscenes:()=>{acts.cancellook();location.hash='#/backgrounds'},sceneoff:()=>{draft.scene={...draft.scene,kind:''};tune()},
  cancellook:()=>{draft=null;ask('droplook');tune();draw(true)},
  shut:()=>$('#dlg').close(),
};
const redo=()=>{if(route().page=='profile')draw(true)};
function setF(x,noDraw){Object.assign(F,x);const {q,...keep}=F;store('filters',keep);limit=120;if(!noDraw)draw(true)}
async function saveMemo(){const m=$('#memo'),g=m&&byId(route().id);if(!g||m.value.trim()==g.note)return;if(sample){g.note=m.value.trim();return}g.note=m.value.trim();await ask('game',{id:g.id,note:m.value})}

// ---------- listening ----------
document.addEventListener('click',e=>{
  if(e.target.tagName=='DIALOG'){e.target.close();return}
  const a=e.target.closest('a[data-sys]');if(a){$('#q').value='';setF({sys:a.dataset.sys,genre:'',year:'',status:'',rate:'',aim:'',fav:false,hidden:false,q:''},1);if(route().page=='library'){draw();scrollTo(0,0)}return}
  if(e.target.closest('a[data-k=nlibrary]')){$('#q').value='';setF({sys:'',genre:'',year:'',status:'',rate:'',aim:'',fav:false,hidden:false,q:''},1);if(route().page=='library')draw();return}
  const b=e.target.closest('button');if(!b)return;const d=b.dataset;
  if(d.do)acts[d.do](b);
  else if(d.seg){const v=d.v;if(d.seg=='view')setF({view:v});else if(d.seg=='status')edit({status:v=='new'?'':v});else{PEOPLE.seg(d.seg,v);CENTER.seg(d.seg,v);AIMS.seg(d.seg,v);CAST.seg(d.seg,v);if(d.seg=='range')range=v;if(d.seg=='grow')grow=v;if(d.seg=='hist'){histKind=v;histShow=30}draw(true)}}
  else if(d.tint){draft[d.tint]=d.c;tune()}
  else if(d.themeId){const t=THEMES[d.themeId];Object.assign(draft,{theme:d.themeId,bgColor:t[1],accent:t[2]});tune()}
});
document.addEventListener('change',e=>{
  const t=e.target,d=t.dataset;
  if(d.f)setF({[d.f]:t.value});
  else if(d.set)api('settings',{[d.set]:t.checked});
  else if(d.con)api('consoleemu',{sys:d.con,emu:t.value});
  else if(d.any||d.slide)tune();
  else if(t.id=='memo')saveMemo();
  else if(t.id=='em')edit({emu:t.value});
  else if(t.id=='skipdone')store('skipdone',t.checked);
  else if(t.id=='bgon'){draft.bgOn=t.checked;if(t.checked)draft.scene={...draft.scene,kind:''};tune()}
  else if(t.name=='kind'&&$('#corebox'))$('#corebox').hidden=t.value!='retroarch';
});
document.addEventListener('input',e=>{
  const t=e.target,d=t.dataset;
  if(t.id=='q'){F.q=t.value;limit=120;if(route().page!='library'){if(t.value)location.hash='#/library'}else draw(true)}
  else if(t.id=='size'){document.documentElement.style.setProperty('--w',t.value+'px');setF({w:+t.value},1)}
  else if(t.id=='pickq'){const q=plain(t.value.trim());$$('.pickgames label').forEach(l=>l.hidden=!l.dataset.t.includes(q))}
  else if(t.id=='myname'){draft.name=t.value.trim().slice(0,24);dress();redo()}
  else if(d.slide){draft[d.slide]=+t.value;t.nextElementSibling.textContent=t.value+(d.slide=='bgBlur'?'':'%');dress()}
  else if(d.any){draft[d.any]=t.value;dress()}
});
document.addEventListener('focusout',()=>setTimeout(()=>{if(dirty&&!typing()&&!$('dialog[open]'))draw(true)},150));
const tip=$('#tip');
document.addEventListener('pointermove',e=>{const t=e.target.closest?.('[data-tip]');tip.hidden=!t;if(!t)return;tip.textContent=t.dataset.tip;tip.style.left=Math.min(innerWidth-tip.offsetWidth-8,e.clientX+14)+'px';tip.style.top=Math.max(8,e.clientY-tip.offsetHeight-12)+'px'});
// Remember where each page was scrolled to, so going back lands in the same place.
const spots={};
history.scrollRestoration='manual';
addEventListener('scroll',()=>{
  spots[at]=scrollY;tip.hidden=true;CINEMA.reading();
  const m=$('.more');if(m&&m.getBoundingClientRect().top<innerHeight+900){limit+=120;draw(true)}   // big libraries are drawn a stretch at a time
},{passive:true});
addEventListener('hashchange',async()=>{
  const m=$('#memo');if(m){const g=byId(at.split('/')[2]);if(g&&m.value.trim()!=g.note){g.note=m.value.trim();if(!sample)ask('game',{id:g.id,note:g.note})}}
  at=location.hash;tip.hidden=true;if(route().page!='library'&&route().page!='game'){F.q='';$('#q').value=''}if(route().page=='duplicates')dupes=null;MUSIC.leave();
  if($('dialog[open]'))$('dialog[open]').close();
  const y=spots[at]||0;if(!['hand','library','game','store','storegame'].includes(route().page))limit=120;draw();if(HAND.on())return;const jump=['library','wishlist','secrets','collection','history','activity','soundtracks','news','store','emulators'].includes(route().page)&&y;scrollTo(0,jump||0);
});

// Arrow keys and a controller both move to whatever is nearest in that direction.
function move(dx,dy){
  if($('#show').open&&dx){MUSEUM.step(dx);return}
  const root=$('dialog[open]')||(draft?$('#tune'):document),me=document.activeElement,l=[...root.querySelectorAll('a[href]:not([tabindex="-1"]),button:not(:disabled),select,input,textarea,summary')].filter(e=>e.offsetParent&&!e.classList.contains('quick'));
  if(!l.length)return;if(!me||me==document.body||!root.contains(me)){(root==document?$('main a[href]:not([tabindex="-1"]),main button'):l[0])?.focus();return}
  const a=me.getBoundingClientRect(),side=me.closest('#side'),ax=a.left+a.width/2,ay=a.top+a.height/2;let best,bs=1e9;
  for(const e of l){if(e==me||dy&&!!e.closest('#side')!=!!side||dy<0&&e.closest('#top')&&scrollY>40&&!me.closest('#top'))continue;const b=e.getBoundingClientRect(),x=b.left+b.width/2-ax,y=b.top+b.height/2-ay,f=dx?dx>0?b.left-a.right+8:a.left-b.right+8:dy>0?b.top-a.bottom+8:a.top-b.bottom+8;if(f<0)continue;
    const off=dx?Math.max(0,Math.abs(y)-(a.height+b.height)/2+6):Math.max(0,Math.abs(x)-(a.width+b.width)/2+6),s=f+off*3+Math.abs(dx?y:x)*.12;if(s<bs){bs=s;best=e}}
  if(best){best.focus({preventScroll:true});best.scrollIntoView({block:best.closest('#top,#side')?'nearest':'center',inline:'nearest'})}
}
const goBack=()=>{if($('dialog[open]'))$('dialog[open]').close();else if(KIT.isOpen())KIT.close();else if(draft)acts.cancellook();else if(MUSEUM.shut());else if(HAND.on())HAND.back();else if(route().page!='home')acts.back()};
document.addEventListener('keydown',e=>{
  const field=/INPUT|SELECT|TEXTAREA/.test(e.target.tagName),m={ArrowLeft:[-1,0],ArrowRight:[1,0],ArrowUp:[0,-1],ArrowDown:[0,1]}[e.key];
  if(m&&!e.altKey&&!e.ctrlKey&&!e.metaKey&&(!field||e.target.type=='checkbox'||e.target.id=='q'&&e.key=='ArrowDown'||e.target.tagName=='SELECT'&&m[0])){e.preventDefault();move(...m)}
  else if(e.key=='/'&&!field&&!$('dialog[open]')){e.preventDefault();$('#q').focus()}
  else if(e.key=='Escape'&&!$('dialog[open]')){if(field)e.target.blur();else goBack()}
});
// What each button does can be changed, see hand.js.
const DIR={left:[-1,0],right:[1,0],up:[0,-1],down:[0,1]};
let held={},gone=true;
setInterval(()=>{
  const pads=[...navigator.getGamepads()].filter(Boolean);if(!pads.length||!S)return;
  if(!document.hasFocus()){gone=true;return}
  if(HAND.hears(pads)){gone=true;return}
  const now=HAND.read(pads);
  if(gone){gone=false;held={};for(const k in now)held[k]=1;return} // what is still held from a game that just closed counts for nothing here
  for(const k in held)if(!now[k])held[k]=0;
  for(const k in now){
    held[k]=(held[k]||0)+1;if(held[k]!=1&&!(DIR[k]&&held[k]>6&&held[k]%2==0))continue;
    if(HAND.press(k));else if(k=='select')document.activeElement.click();else if(k=='back')goBack();
    else if(k=='prev'||k=='next'){const t=Object.keys(TITLES),i=t.indexOf(route().page),n=t[(i+(k=='next'?1:t.length-1))%t.length];location.hash='#/'+(n=='home'?'':n)}
    else if(DIR[k])move(...DIR[k]);
  }
},60);

api('state');
(async function poll(){for(;;){await new Promise(r=>setTimeout(r,S?.busy?1200:S?.playing.length?3000:10000));if(!$('dialog[open]')||S?.busy)await api('state')}})();
