'use strict';
// The pieces every page is built from: icons, the frame a cover sits in, shelves that slide, and the side menu.

// All drawn on the same 20 by 20 grid with the same line, so they sit well next to each other.
const ICON={
  home:'<path d="M3 9.300 10 3.200l7 6.100V17h-4.700v-4.700H7.700V17H3z"/>',
  library:'<path d="M3 3h5.600v8.200H3zM11.400 3H17v5.200h-5.600zM3 14h5.600v3H3zM11.400 11H17v6h-5.600z"/>',
  collections:'<path d="M3 7h14v10H3zM4.800 4.300h10.400"/>',
  wishlist:'<path d="M10 16.800S3 12.700 3 7.700A3.700 3.700 0 0 1 10 6a3.700 3.700 0 0 1 7 1.700c0 5-7 9.100-7 9.100z"/>',
  soundtracks:'<path d="M7.400 14.800V4.600L16 3v10.300"/><circle cx="5.200" cy="14.800" r="2.200"/><circle cx="13.800" cy="13.300" r="2.200"/>',
  foryou:'<path d="M9 3.500l1.700 4.800 4.800 1.700-4.800 1.700L9 16.500l-1.700-4.800L2.500 10l4.800-1.700zM16 2.800v3.400M14.300 4.500h3.400"/>',
  store:'<path d="M4 7h12l1 10H3zM7 9.300V6a3 3 0 0 1 6 0v3.300"/>',
  museum:'<path d="M3 7.600 10 3l7 4.600zM5 8v6.700M8.400 8v6.700M11.600 8v6.700M15 8v6.700M3 17h14"/>',
  characters:'<circle cx="10" cy="6.700" r="3.400"/><path d="M3.400 17a6.600 6.600 0 0 1 13.200 0"/>',
  news:'<path d="M3 4h11v11a2 2 0 0 0 2 2H5a2 2 0 0 1-2-2zM14 8h3v7a1.500 1.500 0 0 1-3 0M6 7.500h5M6 10.500h5M6 13.500h3"/>',
  roulette:'<circle cx="10" cy="10" r="7"/><circle cx="10" cy="10" r="2"/><path d="M10 3v5M10 12v5M3 10h5M12 10h5"/>',
  achievements:'<path d="M6 3h8v5a4 4 0 0 1-8 0zM6 4.500H3.200c0 3 1 4.400 3.200 4.600M14 4.500h2.800c0 3-1 4.400-3.200 4.600M10 12v5M6.800 17h6.400"/>',
  goals:'<circle cx="10" cy="10" r="7"/><circle cx="10" cy="10" r="3.500"/><path d="M10 10h.01"/>',
  stats:'<path d="M3 17h14M5.500 14V9.500M10 14V4M14.500 14V7"/>',
  history:'<circle cx="10" cy="10" r="7"/><path d="M10 6v4.300l3 1.800"/>',
  emulators:'<path d="M6 5.500h8a4 4 0 0 1 4 4.300c0 3.200-1 5.200-2.600 5.200S13.400 13 12 13H8c-1.400 0-1.800 2-3.400 2S2 13 2 9.800a4 4 0 0 1 4-4.300zM6.700 7.700v3.200M5.100 9.300h3.200M13 8.300h.01M14.700 10.300h.01"/>',
  downloads:'<path d="M10 3v9.500M6 8.800l4 4 4-4M3.500 16.700h13"/>',
  files:'<path d="M5 3h6.500L15.500 7v10H5zM11.200 3v4.300h4.300M10.200 9.500v3M10.200 14.700h.01"/>',
  health:'<path d="M2.500 10H6l2-5 3.500 10 2-5h4"/>',
  settings:'<path d="M3 6h6.700M14.300 6H17M3 14h2.700M10.300 14H17"/><circle cx="12" cy="6" r="2.200"/><circle cx="8" cy="14" r="2.200"/>',
  console:'<path d="M3 5h14v8H3zM7 16.700h6M10 13v3.700"/>',
  menu:'<path d="M3 5.500h14M3 10h14M3 14.500h14"/>',
  fold:'<path d="M3 4h14v12H3zM7.700 4v12M13.800 8l-2.200 2 2.200 2"/>',
  left:'<path d="M12.500 4.500 7 10l5.500 5.500"/>',right:'<path d="M7.500 4.500 13 10l-5.500 5.500"/>',down:'<path d="M5 7.700l5 5 5-5"/>',
  filter:'<path d="M3 4.500h14L11.700 11v5l-3.400-1.700V11z"/>',
  grid:'<path d="M3.500 3.500h5v5h-5zM11.500 3.500h5v5h-5zM3.500 11.500h5v5h-5zM11.500 11.500h5v5h-5z"/>',
  list:'<path d="M7.500 5H17M7.500 10H17M7.500 15H17M3.500 5h.5M3.500 10h.5M3.500 15h.5"/>',
  refresh:'<path d="M16.500 10a6.500 6.500 0 1 1-2-4.700M16.800 3v3.500h-3.500"/>',
  folder:'<path d="M3 5h5l1.700 2H17v9H3z"/>',
  screen:'<path d="M2.500 4h15v9.500h-15zM7 16.500h6M10 13.500v3"/>',minus:'<path d="M4 10h12"/>',hand:'<path d="M2.500 5.500h15v9h-15zM6.500 7.500h7v5h-7zM4.500 8.500v2M3.500 9.500h2M15.500 8.700h.01M15.500 11h.01"/>',secrets:'<path d="M12.300 3.300a4.300 4.300 0 1 0 0 8.600 4.300 4.300 0 0 0 0-8.600zM9.200 10.700 3 17M4.700 15.300l1.900 1.900M7 13l1.600 1.600M12.700 7.200h.01"/>',search:'<circle cx="8.500" cy="8.500" r="5"/><path d="M12.300 12.300 17 17"/>',full:'<path d="M3 7V3h4M13 3h4v4M17 13v4h-4M7 17H3v-4"/>',
  plus:'<path d="M10 4v12M4 10h12"/>',
  look:'<path d="M10 3a7 7 0 1 0 0 14c1.500 0 1.700-1 1.300-1.900-.5-1.300.3-2.400 1.700-2.400h1.600A2.400 2.400 0 0 0 17 10.200C17 6.200 14 3 10 3z"/><path d="M6.700 9h.01M9 6.300h.01M12.700 6.700h.01M6.900 12.500h.01"/>',
  keys:'<path d="M2.500 5.500h15v9h-15zM5.500 8.500h.01M8.500 8.500h.01M11.500 8.500h.01M14.500 8.500h.01M6.500 11.500h7"/>',
  info:'<circle cx="10" cy="10" r="7"/><path d="M10 9.300v4M10 6.700h.01"/>',
  shield:'<path d="M10 3l6 2.200v4.600c0 3.700-2.500 6-6 7.200-3.500-1.200-6-3.500-6-7.200V5.200zM7.300 10l2 2 3.500-3.800"/>',
  update:'<circle cx="10" cy="10" r="7"/><path d="M10 13.500V6.800M7 9.500l3-3 3 3"/>',
  out:'<path d="M8 4H4v12h12v-4M11.500 3.500h5v5M16.500 3.500 9.500 10.500"/>',
  close:'<path d="M5 5l10 10M15 5 5 15"/>',
  compare:'<path d="M3 4h5.500v12H3zM11.500 4H17v12h-5.500z"/>',
  twins:'<path d="M3 3h10v10H3zM7 16.700h9.700V7"/>',
  heart:'<path d="M10 16.800S3 12.700 3 7.700A3.700 3.700 0 0 1 10 6a3.700 3.700 0 0 1 7 1.700c0 5-7 9.100-7 9.100z"/>',
  dice:'<path d="M3.500 3.500h13v13h-13zM7 7h.01M13 7h.01M10 10h.01M7 13h.01M13 13h.01"/>',
  picture:'<path d="M3 4h14v12H3zM3 13.500l4-4 3.500 3.500 2-2 4.500 4M13 7.500h.01"/>',
};
const ic=n=>`<svg class="ic" viewBox="0 0 20 20" aria-hidden="true">${ICON[n]||''}</svg>`;

// ---------- the frame around a cover ----------
// Covers come in every shape. The frame is the same for all, and what a cover leaves open is filled with its own colors.
const KIT=(()=>{
const shape=k=>Math.max(.71,Math.min(1,(SYS[k]||SYS.other)[2]));
const frame=(inner,k,o={})=>`<span class="stand" style="--c:${(SYS[k]||SYS.other)[1]}${o.own?`;--ar:${shape(k)}`:''}">${o.glow?`<img class="glow" src="${esc(o.glow)}" alt="" loading="lazy">`:''}${inner}${o.more||''}</span>`;
document.addEventListener('error',e=>{if(e.target.classList?.contains('glow'))e.target.remove()},true);

// A heading with a shelf under it that slides sideways.
let n=0;
const shelf=(title,inner,o={})=>{const id='sh'+(o.key||++n);return `<section class="stack shelf"><div class="head"><h2>${title}</h2>${o.href?`<a class="link" href="${o.href}">${o.more||'See all'}</a>`:''}<span class="slides"><button class="icon" data-do="slide" data-to="${id}" data-by="-1" aria-label="Back along the shelf">${ic('left')}</button><button class="icon" data-do="slide" data-to="${id}" data-by="1" aria-label="Further along the shelf">${ic('right')}</button></span></div>${inner.replace('class="row"',`class="row" id="${id}"`)}</section>`};
// The arrows only show when there is something to slide to.
function ends(){for(const r of $$('.shelf .row')){const s=r.closest('.shelf').querySelector('.slides');if(!s)continue;const over=r.scrollWidth-r.clientWidth;s.hidden=over<8;s.children[0].disabled=r.scrollLeft<8;s.children[1].disabled=r.scrollLeft>over-8}}
document.addEventListener('scroll',e=>{if(e.target.classList?.contains('row'))ends()},true);

// ---------- the side menu ----------
const GROUPS=[['',{home:'Home',library:'My Library',collections:'Collections',wishlist:'Wishlist',soundtracks:'Soundtracks'}],
  ['Discover',{foryou:'For You',store:'Game Store',museum:'Gaming Museum',characters:'Character Encyclopedia',secrets:'Secrets & Easter Eggs',news:'News',roulette:'Roulette'}],
  ['Your play',{achievements:'Achievements',goals:'Goals',stats:'Statistics',history:'History'}],
  ['Tools',{emulators:'Emulator Center',downloads:'Downloads',files:'Game Files',health:'Library Health'}]];
const titles={...Object.assign({},...GROUPS.map(g=>g[1])),settings:'Settings'};
// This runs before app.js, so it reads what was kept by itself.
const root=document.documentElement,kept=k=>{try{return JSON.parse(localStorage['hex-'+k]??'null')}catch{return null}};
let shut=kept('shut')||{},wants=kept('side')||'full',open=false;
const width=()=>innerWidth<=700?'off':innerWidth<=1100?'rail':wants;
function size(){const w=width();if(w=='full')open=false;root.dataset.side=w;root.toggleAttribute('data-open',open);const b=document.getElementById('fold');if(b){const wide=w=='full'||open;b.setAttribute('aria-label',wide?'Make the menu smaller':'Make the menu bigger');b.setAttribute('aria-expanded',wide);b.dataset.tip=wide?'':'Make the menu bigger'}}
const close=()=>{if(open){open=false;size()}};
addEventListener('resize',()=>{size();ends()});
// here: which entry the page belongs to
function menu(here,cons,mine,badge){
  const a=(k,t)=>`<a href="#/${k=='home'?'':k}" data-k="n${k}" data-name="${t}"${here==k?' aria-current="page"':''}>${ic(k)}<span>${t}</span>${badge[k]?`<span class="num">${badge[k]}</span>`:''}</a>`;
  const part=(id,t,inner,extra)=>`<div class="group${extra?' extra':''}"><h2><button data-do="shutgroup" data-g="${id}" data-k="g${id}" aria-expanded="${!shut[id]}">${t}${ic('down')}</button></h2>${shut[id]?'':inner}</div>`;
  const now=GROUPS.map(([t,l])=>{const inner=Object.entries(l).map(([k,x])=>a(k,x)).join('');return t?part(t,t,inner):`<div class="group">${inner}</div>`}).join('')+(cons?part('cons','Consoles',cons,1):'')+(mine?part('mine','Your collections',mine,1):'');
  const nav=$('#nav');if(nav.dataset.was!=now.length+hash(now)+''){nav.dataset.was=now.length+hash(now)+'';nav.innerHTML=now}
  const foot=$('#foot'),f='<button id="big-in" data-do="bigon" data-k="bigon" data-name="Big Screen Mode" title="Big Screen Mode (Ctrl+Shift+B)">'+ic('screen')+'<span>Big Screen Mode</span></button><button id="hand-in" data-do="handon" data-k="handon" data-name="Handheld Mode" title="Handheld Mode (Ctrl+Shift+H)">'+ic('hand')+'<span>Handheld Mode</span></button>'+a('settings','Settings');if(foot.firstElementChild?.dataset.was!=f){foot.firstElementChild.innerHTML=f;foot.firstElementChild.dataset.was=f}
  size();
}
/// Brings the current entry into view when the page has changed.
function seen(){const c=$('#nav [aria-current]'),n=$('#nav');if(!c)return;const a=c.getBoundingClientRect(),b=n.getBoundingClientRect();if(a.top<b.top||a.bottom>b.bottom)n.scrollTop+=a.top-b.top-b.height/2}
document.addEventListener('click',e=>{if(open&&(e.target.closest('#side a')||e.target.id=='scrim'))close()});
size();
return{shape,frame,shelf,ends,menu,seen,close,titles,isOpen:()=>open,acts:{
  slide:b=>{const r=$('#'+b.dataset.to);r.scrollBy({left:+b.dataset.by*Math.max(180,r.clientWidth*.8),behavior:matchMedia('(prefers-reduced-motion:reduce)').matches?'auto':'smooth'})},
  fold:()=>{if(innerWidth<=1100){open=!open}else{wants=wants=='full'?'rail':'full';store('side',wants)}size();seen();setTimeout(ends,250)},
  shutgroup:b=>{const g=b.dataset.g;shut[g]=!shut[g];store('shut',shut);draw(true)},
}};
})();
