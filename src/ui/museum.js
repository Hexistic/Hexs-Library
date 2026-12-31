'use strict';
// The Gaming Museum. The server hands over a game's article; this file sorts it into exhibits.
// Sentences are shown word for word with the citations they carry. Nothing here writes history.
const MUSEUM=(()=>{

// ---------- reading an article ----------
const MONTH='January|February|March|April|May|June|July|August|September|October|November|December',MON=MONTH.split('|');
const DATES=[new RegExp(`\\b(${MONTH}) (\\d{1,2}),? (\\d{4})\\b`),new RegExp(`\\b(\\d{1,2}) (${MONTH}),? (\\d{4})\\b`),new RegExp(`\\b(${MONTH}),? (\\d{4})\\b`),/\b((?:19[5-9]|20[0-4])\d)\b(?!\s*(?:games|copies|units|people|%))/];
const two=n=>String(n).padStart(2,'0');
/// The first date written in a piece of text, as precise as the text makes it.
function dateIn(t){
  let best=null;
  DATES.forEach((re,k)=>{const m=re.exec(t);if(!m||best&&best.i<=m.index)return;best={i:m.index,iso:k==0?`${m[3]}-${two(MON.indexOf(m[1])+1)}-${two(m[2])}`:k==1?`${m[3]}-${two(MON.indexOf(m[2])+1)}-${two(m[1])}`:k==2?`${m[2]}-${two(MON.indexOf(m[1])+1)}`:m[1]}});
  return best&&+best.iso.slice(0,4)>1949?best.iso:'';
}
const REGION={JP:'Japan',NA:'North America',US:'United States',EU:'Europe',PAL:'Europe and Australia',AU:'Australia',AUS:'Australia',UK:'United Kingdom',GB:'United Kingdom',WW:'Worldwide',KOR:'South Korea',KO:'South Korea',KR:'South Korea',CHN:'China',CN:'China',TW:'Taiwan',HK:'Hong Kong',BR:'Brazil',FR:'France',DE:'Germany',GER:'Germany',IE:'Ireland',EUR:'Europe',ITA:'Italy',ESP:'Spain',CAN:'Canada'};
const region=t=>{const l=t.split(/\s*[\/,]\s*/).map(x=>REGION[x.trim()]||x.trim());return[...new Set(l)].join(', ')};
const REF=/\uE000\d+\uE001|\uE002/g,clean=t=>t.replace(REF,'').replace(/\u200b|\ufeff/g,'').replace(/[ \u00a0\t]+/g,' ').replace(/ ([,.;:)])/g,'$1').trim();
// Element text with citation marks kept as tokens and pictures replaced by what they say.
function words(el,refs,lines){
  const c=el.cloneNode(true);
  c.querySelectorAll('style,script,.mw-editsection,.vgr-edit-on-wikidata,.noprint:not(.Inline-Template)').forEach(x=>x.remove());
  c.querySelectorAll('sup').forEach(s=>{const a=s.querySelector('a[href^="#cite_note"]');s.replaceWith(a?refs.token(a.getAttribute('href').slice(1)):/citation needed|unreliable|dubious|better source|failed verification|disputed/i.test(s.textContent)?'\uE002':s.classList.contains('reference')||s.classList.contains('Inline-Template')?'':s.textContent)});
  c.querySelectorAll('[role=img],img').forEach(i=>{if(!c.contains(i))return;const t=i.getAttribute('aria-label')||i.getAttribute('title')||i.getAttribute('alt')||'';i.replaceWith(/\d|star/i.test(t)?t:'')});
  if(lines)c.querySelectorAll('br,li,div,p,tr').forEach(x=>x.tagName=='BR'?x.replaceWith('\n'):x.prepend('\n'));
  return c.textContent;
}
const SHORT=/(?:\b(?:Dr|Mr|Mrs|Ms|Bros|vs|Jr|Sr|St|No|Vol|Inc|Ltd|Co|Corp|Lt|Sgt|Prof|approx|ca|etc|e\.g|i\.e|U\.S|U\.K|a\.k\.a|feat)|\b[A-Z])\.$/;
function sentences(raw,refs){
  const out=[];let from=0;
  const cut=(end)=>{const s=raw.slice(from,end),t=clean(s).replace(/\n+/g,' ');from=end;if(t.length<12)return;out.push({t,r:[...s.matchAll(/\uE000(\d+)\uE001/g)].map(m=>refs.list[m[1]]),need:s.includes('\uE002'),unsure:/\b(reportedly|rumou?r|allegedly|purported|supposedly|speculat|unconfirmed|disputed|is said to|are said to|believed to|urban legend)/i.test(t)})};
  const re=/[.!?]["”’')\]]*(?:\uE000\d+\uE001|\uE002|\s*:\s*\d+(?:[–,-]\d+)*)*\s+(?=["“‘'(\[]?[A-Z0-9À-Ý])/g;
  for(let m;m=re.exec(raw);){if(SHORT.test(raw.slice(from,m.index+1))&&!/[\uE000\uE002]/.test(m[0]))continue;cut(m.index+m[0].length)}
  cut(raw.length);
  // A citation at the end of a passage covers the sentences before it.
  for(let i=out.length-2;i>=0;i--)if(!out[i].r.length&&!out[i].need)out[i].r=out[i+1].need?[]:out[i+1].r;
  return out;
}
const MAKERS=/(^|\.)(nintendo|sega|sony|playstation|capcom|konami|square-enix|bandainamcoent|bandainamcogames|atari|microsoft|xbox|ubisoft|ea|pokemon|smashbros|iwataasks\.nintendo)\.(com|co\.jp|jp|net|co\.uk|eu)$/;
function references(doc){
  const list=[],at={};
  doc.querySelectorAll('li[id^="cite_note"]').forEach(li=>{
    let el=li.querySelector('.reference-text')||li;const full=clean(el.textContent.replace(/\s+/g,' ')),deep=el.querySelector('a[href^="#CITEREF"]');
    if(deep){const t=doc.getElementById(decodeURIComponent(deep.getAttribute('href').slice(1)));if(t)el=t}
    const urls=[...el.querySelectorAll('a.external[href]')].map(a=>a.getAttribute('href').replace(/^\/\//,'https://')).filter(u=>/^https?:/.test(u)),kept=urls.find(u=>/web\.archive\.org|archive\.(today|is|ph)/.test(u)),url=kept||urls[0]||'';
    let host='';try{host=new URL((/\/web\/\d+\w*\/(https?:\/\/.+)/.exec(urls[0]||url)||[0,urls[0]||url])[1]).hostname.replace(/^www\./,'')}catch{}
    const text=clean(el.textContent.replace(/\s+/g,' ')),dated=text.replace(/Archived (from the original )?on [^.]*\.?|Retrieved [^.]*\.?/g,''),year=(/\b(19[5-9]\d|20[0-4]\d)\b/.exec(dated)||[])[1]||'',its=[...el.querySelectorAll('i')].filter(i=>!i.closest('a.external')&&!i.parentElement.closest('i')),name=clean((its.at(-1)?.textContent||'').replace(/\s+/g,' ')); // the title in quotes comes first, the publication last
    const kind=/interview|iwata asks|developer roundtable|post-?mortem/i.test(text)?'interview':/instruction (manual|booklet)|\bmanual\b/i.test(text)?'manual':MAKERS.test(host)?'official':'';
    at[li.id]=list.length;list.push({text:text==full||!full?text:full+' '+text,url,year:year?+year:0,name:((name&&name.length<48?name:host)||(/[“"]([^”"]{4,44})[”"]/.exec(text)||[])[1]||text.replace(/\s*\(.*/,'').slice(0,40).trim()||'Print source').replace(/^www\./,''),kind,note:!el.querySelector('cite,a.external')&&!deep});
  });
  return{list,token:id=>{const k=at[id]??at[decodeURIComponent(id)];return k===undefined||list[k].note?'':`\uE000${k}\uE001`}};
}
const SKIP=/^(plot|characters?|synopsis|story|setting|premise|references|notes|external|further|see also|bibliography|cast|citations|sources|explanatory|footnotes|gallery)/i;

function parse(page){
  const doc=new DOMParser().parseFromString(page.html,'text/html'),refs=references(doc),x={title:bare(page.title),article:page.title,at:page.at,old:page.old,item:page.item,refs:refs.list,lead:[],parts:[],rel:[],reviews:[],awards:[],images:page.images,facts:{}};
  // the box of facts beside the article
  const box=doc.querySelector('table.infobox');
  const top=box?.querySelector('.infobox-above,caption.infobox-title');x.official=top?words(top,refs,true).split('\n').map(clean).filter(Boolean).join(' / '):'';
  box?.querySelectorAll('tr').forEach(tr=>{const l=tr.querySelector('.infobox-label'),d=tr.querySelector('.infobox-data');if(!l||!d)return;const label=clean(l.textContent.replace(/\s+/g,' ')),raw=words(d,refs,true);
    x.facts[label]={v:raw.split('\n').map(clean).filter(Boolean),r:[...raw.matchAll(/\uE000(\d+)\uE001/g)].map(m=>refs.list[m[1]])};
    if(/^releas/i.test(label)){let on='';for(const line of raw.split('\n')){const t=clean(line),d=dateIn(t);if(!t)continue;if(!d){if(t.length<70)on=t;continue}const m=/^([^:\d]{2,40}):/.exec(t);x.rel.push({date:d,place:m?region(m[1]):'',on,need:line.includes('\uE002'),r:[...line.matchAll(/\uE000(\d+)\uE001/g)].map(m=>refs.list[m[1]])})}}});
  if(!x.rel.length)x.rel=page.dates.map(d=>({date:d.date,place:d.place,on:d.on,r:[],wd:true}));
  x.rel=x.rel.filter((r,i,l)=>(r.place||r.on||!l.some(o=>o!=r&&o.date==r.date&&(o.place||o.on)))&&l.findIndex(o=>o.date==r.date&&o.place==r.place&&o.on==r.on)==i);
  // the running text
  let h2='',h3='';
  const root=doc.querySelector('.mw-parser-output')||doc.body;
  root.querySelectorAll('h2,h3,p').forEach(e=>{
    if(e.closest('table,figure,blockquote,.thumb,.references,.hatnote,.reflist,.mw-references-wrap,.quotebox'))return;
    if(e.tagName=='H2'){h2=clean(e.textContent);h3='';return}if(e.tagName=='H3'){h3=clean(e.textContent);return}
    const s=sentences(words(e,refs).replace(/\s+/g,' '),refs);if(!s.length)return;
    if(!h2){s.forEach(q=>q.lead=!q.r.length);x.lead.push(s)}else if(!SKIP.test(h2))x.parts.push({h2,h3,s});
  });
  const first=[...x.rel].sort((a,b)=>late(a.date).localeCompare(late(b.date)))[0];x.first=first;x.year=first?+first.date.slice(0,4):0;
  // review scores
  doc.querySelectorAll('table.vgr-aggregators,table.vgr-reviews').forEach(t=>{let heads=[],under=false;const agg=t.classList.contains('vgr-aggregators');
    t.querySelectorAll('tr').forEach(tr=>{const c=[...tr.children];if(c.every(d=>d.tagName=='TH')){
        // "Publication" can span two heading rows; then the second row holds only the platforms
        const l=(under?c:c.slice(1)).flatMap(d=>Array(+d.getAttribute('colspan')||1).fill(clean(d.textContent)));if(l.length)heads=l;under=+(c[0].getAttribute('rowspan')||1)>1;return}if(c.length<2)return;let col=0;
      const raw=c.map(d=>words(d,refs,true).replace(/\s*\n\s*/g,', ').replace(/^[, ]+|[, ]+$/g,''));raw.slice(1).forEach((v,i)=>{const n=+c[i+1].getAttribute('colspan')||1,own=[...new Set(heads.slice(col,col+n))].join(', ');col+=n;const score=clean(v).replace(/, *(?=,|$)/g,'');if(!score||/^n\/?a$/i.test(score))return;const r=[...(raw[0]+v).matchAll(/\uE000(\d+)\uE001/g)].map(m=>refs.list[m[1]]),y=r.map(q=>q.year).filter(Boolean).sort()[0]||0;
        x.reviews.push({who:clean(raw[0]),on:new Set(heads).size>1&&n<heads.length?own:'',score,r,y,when:agg?'agg':!y||!x.year?'?':y<=x.year+2?'then':'later'})})})});
  // awards: the list beside the reviews, tables in an awards section, and Wikidata
  doc.querySelectorAll('table.vgr-awards tr').forEach(tr=>{const c=[...tr.children].filter(d=>d.tagName=='TD');if(c.length<2)return;const raw=c.map(d=>words(d,refs,true).replace(/\s*,?\s*\n[\s,]*/g,', ').replace(/^[, ]+|[, ]+$/g,'')),r=[...raw.join('').matchAll(/\uE000(\d+)\uE001/g)].map(m=>refs.list[m[1]]);x.awards.push({what:clean(raw[1]),by:clean(raw[0]),year:r.map(q=>q.year).find(Boolean)||'',r})});
  doc.querySelectorAll('table.wikitable').forEach(t=>{if(t.closest('.video-game-reviews'))return;const rows=[...t.querySelectorAll('tr')],head=[...(rows[0]?.children||[])].map(d=>clean(d.textContent).toLowerCase()),at=re=>head.findIndex(h=>re.test(h)),k={by:at(/award|ceremony|publication|organi/),what:at(/category|honou?r/),res:at(/result/),year:at(/year|date/)};
    if(k.what<0||k.res<0)return;const carry=[];
    rows.slice(1).forEach(tr=>{const c=[...tr.children],line=[];for(let i=0;i<head.length;i++){if(carry[i]?.n>0){carry[i].n--;line[i]=carry[i].v;continue}const d=c.shift();if(!d)continue;const v=words(d,refs).replace(/\s+/g,' ');line[i]=v;const n=+(d.getAttribute('rowspan')||1);if(n>1)carry[i]={n:n-1,v}}
      const all=line.join(' '),what=clean(line[k.what]||'');if(what)x.awards.push({what,by:clean(line[k.by]||''),year:clean(line[k.year]||'').match(/\d{4}/)?.[0]||'',res:clean(line[k.res]||''),r:[...all.matchAll(/\uE000(\d+)\uE001/g)].map(m=>refs.list[m[1]])})})});
  if(!x.awards.length)x.awards=page.awards.map(a=>({what:a.name,by:'',year:a.year,r:[],wd:true}));
  curate(x);
  return x;
}
const late=d=>(d+'-99-99').slice(0,10); // a bare year sorts after the exact days in it
const bare=t=>t.replace(/ \([^)]*\)$/,'');
const VAGUE=/^["“(]?(He|She|They|It|Its|This|These|That|Those|However|Additionally|Also|But|Then|His|Her|Their|As a result|In addition|Another|Both|Similarly|Meanwhile|Others?|Such|Instead|Therefore|Thus|Consequently|Nevertheless|Despite this|Due to this|There|Here|Likewise|Conversely|Furthermore|Moreover|According to him|Yet|So|Once|One|Some|Neither|Despite|Because of|For this|Each|All (three|four|five)|The (two|three|four|former|latter|team|other|remaining)|When (he|she|they|asked)|After (this|that)|Later|During (this|that)|At (this|that|the same))\b/;
const whole=s=>s.t.length>45&&s.t.length<330&&!VAGUE.test(s.t)&&/[.!?]["”’')]*$/.test(s.t)&&(s.t.match(/"/g)||[]).length%2==0&&(s.t.match(/“/g)||[]).length==(s.t.match(/”/g)||[]).length;

const FACTS=[
  ['Left out',/\b(cut from|were cut|was cut|scrapped|unused|abandoned|discarded|left out|removed from|dropped from|never released)\b/i],
  ['Where the idea came from',/\b(inspired|inspiration|influenced by|(loosely|partly|originally) based on|based on (a|an) |modell?ed (on|after)|homage)\b/i],
  ['A first',/\b(the first (game|video game|time|title|entry|installment|console|to )|first game to|first-ever|pioneer)/i],
  ['Behind the name',/\b(named after|its name|working title|codenamed?|the title |titled|pun on|renamed)\b/i],
  ['Secrets and tricks',/\b(secret (ending|level|room|area|character|message)s?|hidden|easter egg|glitch|unlock(ed|able)|sequence.break|speedrun|cheat code|password)/i],
  ['Around the world',/\b(Japanese (version|release|edition)|North American (version|release)|European (version|release)|PAL (version|region)|locali[sz]|censor|translat|banned in)/i],
  ['How it was made',/\b(megabits?|cartridge space|memory|a team of|staff of|programmers?|prototype|motion capture|sprites?|recorded|engine)\b/i],
  ['How it plays',/\b(unlike (previous|earlier|other|its)|unusual|unique|mechanic|for the first time|ability to|allows? (the )?players? to)\b/i],
  ['When it came out',/\b(sold (out|over|more|approximately|nearly|\d)|copies|best-selling|launch title|advertis|marketing campaign|commercial)\b/i]];
/// Chooses which sentences hang on which wall. A sentence is used once.
function curate(x){
  const used=new Set(),flat=(re,not)=>x.parts.filter(p=>re.test(p.h2)&&!(not&&not.test(p.h2+' '+p.h3))).flatMap(p=>p.s);
  const take=(list,re,n)=>{const seen=new Set(),hit=list.filter(s=>re.test(s.t)&&whole(s)&&!used.has(s.t)&&!seen.has(s.t)&&seen.add(s.t)).map((s,i)=>({s,w:(s.r.length?0:3)+(s.need?4:0)+(s.t.length>260?1:0)+i/100})).sort((a,b)=>a.w-b.w).slice(0,n).map(o=>o.s);hit.forEach(s=>used.add(s.t));return[...new Set(list.filter(s=>hit.includes(s)))]};
  const DEV=/^(develop|production|conception|history|background|design|creation|making|concept|origin)/i,REC=/^(recept|release|sales|critical|commercial|accolade|awards|legacy|impact|influence|promotion|marketing|launch)/i;
  const dev=flat(DEV),rec=flat(REC),leg=[...flat(/^(legacy|impact|influence|cultural)/i),...x.parts.filter(p=>/legacy|impact|influence|retrospective/i.test(p.h3)).flatMap(p=>p.s)],lead=x.lead.flat();
  x.devParts=x.parts.filter(p=>DEV.test(p.h2));
  const y=x.year;
  // timeline first: dated moments
  const line=[],add=(s,k,label)=>{const d=dateIn(s.t);if(!d||line.some(l=>l.s==s))return;line.push({date:d,label,text:s.t,s,k})},yr=s=>+dateIn(s.t).slice(0,4);
  const all=[...dev,...rec].filter(s=>s.t.length<360);
  all.filter(s=>/\b(began|started|commenced)\b.{0,60}\b(development|work|production|project)|\b(development|work|production)\b.{0,40}\b(began|started|commenced)/i.test(s.t)&&yr(s)<=y).slice(0,2).forEach(s=>add(s,1,'Work begins'));
  all.filter(s=>/\b(announced|unveiled|revealed|confirmed)\b/i.test(s.t)&&yr(s)<=y&&yr(s)>y-9).slice(0,2).forEach(s=>add(s,2,'Announced'));
  all.filter(s=>/\b(first shown|shown at|debuted|demonstrated|demo at|playable at|exhibited|showcased|presented at|E3|Space ?World|Shoshinkai|Consumer Electronics Show|Tokyo Game Show)\b/i.test(s.t)&&yr(s)<=y&&yr(s)>y-9).slice(0,2).forEach(s=>add(s,3,'Shown to the public'));
  [...leg,...rec].filter(s=>/\b(re-?released?|remaster|remake|remade|Virtual Console|Switch Online|ported|port of|compilation|collection|reissued)\b/i.test(s.t)&&yr(s)>y).slice(0,6).forEach(s=>add(s,5,'Comes back'));
  x.rel.slice(0,14).forEach(r=>line.push({date:r.date,label:r==x.first?'Original release':+r.date.slice(0,4)>y+2?'Released again':'Release',text:[r.place,r.on].filter(Boolean).join(', '),r:r.r,main:r==x.first,wd:r.wd,need:r.need}));
  const spot=l=>l.k<4?(l.date+'-00-00').slice(0,10):late(l.date);x.line=line.sort((a,b)=>spot(a).localeCompare(spot(b)));
  // development
  x.period=dev.filter(s=>/\b(took|spent|lasted|after)\b.{0,40}\b(months?|years?)\b/i.test(s.t)&&/develop|work|creat|mak|production|project/i.test(s.t)&&s.t.length<330).slice(0,1);
  x.choices=take(dev,/\b(decided|chose|opted|wanted|intended|aimed|insisted|deliberate|designed to|goal was)\b/i,4);
  x.trouble=take(dev,/\b(difficult|challeng|problem|delay|struggl|limitation|crunch|pressure|trouble|conflict|unable|constraint|postpone|overtime|criticiz|deadline)/i,4);
  x.changed=take(dev,/\b(originally|initially|early (version|build|concept|plan)|earlier version|was to (be|have)|(was|were) (replaced|changed|redesigned|planned))\b/i,4);
  // reception
  x.critics=take(rec,/\b(prais|review|critici[sz]|acclaim|called|described|noted|complain|enjoyed|wrote|felt|lauded)/i,6);
  x.sales=take([...rec,...lead],/\b(sold|sales|best-selling|copies|units|chart|commercial (success|failure))\b/i,4);
  x.honors=take([...rec,...leg,...lead],/\b(award|Game of the Year|won |nominated|hall of fame|greatest|best (video )?games|ranked|named (it|the)|listed|permanent collection)\b/i,6);
  x.legacy=take([...lead,...leg,...rec],/\b(influen(ce|ced|cing|tial)|(considered|regarded|cited|recogni[sz]ed) (as|to be|one of)|legacy|landmark|popular(ized|ised|ity)|pioneer(ed|ing)?|credited (with|as|for)|inspired|defin(ed|ing) (the|a)|revolutioni[sz]ed|milestone|innovat(ive|ion|ions)|cult (classic|following)|first (game|video game|title) (to|in)|spawned|franchise)\b/i,5);
  // facts, from everywhere but the plot
  x.cards=[];line.forEach(l=>used.add(l.text));const body=x.parts.filter(p=>!REC.test(p.h2)||/^(release|promotion|marketing|launch|legacy)/i.test(p.h2)).flatMap(p=>p.s);
  for(const [name,re] of FACTS)for(const s of take(body.filter(s=>s.t.length<290),re,2))x.cards.push({name,s});
}

// ---------- what we have ----------
let hall=null,hallBusy=false,loading='';
const kept=new Map(),drafts={};
const artOf=url=>{const m=/\/wiki\/([^?#]+)/.exec(url||'');try{return m?decodeURIComponent(m[1]).replace(/_/g,' '):''}catch{return''}};
const enc=s=>encodeURIComponent(s),splitNames=s=>(s||'').split(/, (?!Inc|Ltd|LLC|Co\b|Corp)/).filter(Boolean);
const con=id=>hall?.consoles.find(c=>c.sys==id),conName=c=>bare(c.article);
async function needHall(){if(hall||hallBusy)return;hallBusy=true;const r=await ask('museumhall');hallBusy=false;if(r){hall=r;memo=null;for(const g of r.games){g.cover=g.covers.find(Boolean)||'';g.ord={};g.known=g.known.map(k=>{const p=k.split(':');g.ord[p[0]]=+p[1];return p[0]})}for(const [a,date,place,on] of r.releases){const k=date.slice(5);if(!r.later)r.later={};(r.later[k]=r.later[k]||[]).push({a:a.toLowerCase(),date,place,on})}if(mine(route().page)||['secrets','secret'].includes(route().page)||HAND.on()&&route().id=='secrets')draw(true)}}
const mine=p=>['museum','archive','hall','exhibit','article'].includes(p);
/// Every game with a page: the person's own first, then the well-known ones. One entry per game.
let memo=null,memoFor='';
function catalog(){
  const l=visible(),key=l.length+'|'+(l[0]?.id||'')+'|'+sum(l,g=>g.wiki?1:0)+'|'+sample+'|'+S.print;if(memo&&memoFor==key)return memo;
  const known=new Map((hall?.games||[]).map(g=>[g.article.toLowerCase(),g])),seen=new Set(),out=[];
  for(const g of l){const a=artOf(g.wiki),k=known.get(a.toLowerCase()),id=a?a.toLowerCase()+'|'+plain(g.title):g.id;if(seen.has(id))continue;seen.add(id);if(k)seen.add(a.toLowerCase());out.push({title:g.title,article:a,date:k?.date||g.date||'',sys:[...new Set([g.sys,...(k?.sys||[])])],dev:g.dev||k?.dev||'',pub:g.pub||k?.pub||'',rank:(k?.rank||8),known:k?.known||[],ord:k?.ord,g,cover:''})}
  for(const k of hall?.games||[])if(!seen.has(k.article.toLowerCase()))out.push(k);
  memoFor=key;return memo=out;
}
const owned=title=>catalog().find(i=>i.g&&i.article.toLowerCase()==title.toLowerCase());
const linkTo=i=>i.g?`#/exhibit/${i.g.id}`:`#/article/${enc(i.article)}`;

// ---------- pictures: a few at a time, so the window never waits on them ----------
const good=new Set(),bad=new Set(),going=new Set();
const hung=(u,cls)=>`<img src="${esc(u)}" alt="" class="${cls||''}">`;
const hang=(u,empty,cls)=>!u||bad.has(u)?empty:`<span class="hang" data-hang="${esc(u)}" data-cls="${cls||''}">${good.has(u)?hung(u,cls):empty}</span>`;
function lookUp(){
  for(const e of $$('[data-hang]')){
    if(going.size>2)return;const u=e.dataset.hang;if(good.has(u)||bad.has(u)||going.has(u))continue;
    if(later.get(u)>Date.now())continue;
    let b=e.getBoundingClientRect();if(!b.width&&!b.height)b=e.parentElement.getBoundingClientRect(); // the wrapper itself often has no box of its own
    if(b.top>innerHeight+400||b.bottom<-300||b.left>innerWidth+500||!b.width&&!b.height)continue;
    going.add(u);const i=new Image(),end=ok=>{going.delete(u);(ok?good:bad).add(u);$$(`[data-hang="${CSS.escape(u)}"]`).forEach(x=>{const cls=x.dataset.cls;if(ok)x.innerHTML=hung(u,cls);else{x.querySelector('.seek')?.classList.remove('seek');x.closest('[data-drop]')?.remove()}});lookUp()};
    i.onload=()=>end(true);i.onerror=()=>end(false);
    // 503 means the site asked for a pause: leave the place empty and come back for it
    fetch(u).then(r=>{if(r.status!=503)return void(i.src=u);going.delete(u);later.set(u,Date.now()+5000);clearTimeout(lookAgain);lookAgain=setTimeout(lookUp,5200)},()=>end(false));
  }
}
const later=new Map();let lookAgain=0;
const boxOn=i=>i.sys[Math.max(0,(i.covers||[]).findIndex(Boolean))]; // the console whose cover is shown when none is asked for
const blank=(i,on,seek)=>noArt({title:i.title,sys:on||boxOn(i)||'other',sysName:i.date?.slice(0,4)||'Game'},'',seek);
const face2=(i,on)=>{if(i.g)return cover(i.g);const c=on?i.covers?.[i.sys.indexOf(on)]:i.cover,u='/museum/cover/'+c;return c&&!bad.has(u)?hang(u,blank(i,on,true),'boxed'):blank(i,on)}; // on: the console being looked at
const plate=(i,more,on)=>`<article class="card"><a href="${linkTo(i)}" data-k="p${esc(i.g?.id||i.article)}">${KIT.frame(face2(i,on),on||boxOn(i)||'other',{glow:i.g?.art=='box'?`/cover/${i.g.id}?v=${i.g.artV}`:''})}<span class="cap"><b>${esc(i.title)}</b><span class="soft">${esc(more??[i.date.slice(0,4),i.sys.length?(SYS[on||boxOn(i)]||SYS.other)[0]:''].filter(Boolean).join(', '))}</span>${i.g?'<span class="own">In your library</span>':''}</span></a></article>`;

// ---------- small pieces ----------
const cite=r=>r.url?`<button class="cite" data-do="source" data-url="${esc(r.url)}" data-tip="${esc(r.text.slice(0,260))}">${esc(r.name)}${r.year&&!r.name.includes(r.year)?', '+r.year:''}${r.kind?` (${r.kind=='official'?'official site':r.kind})`:''}</button>`:`<span class="cite" data-tip="${esc(r.text.slice(0,260))}">${esc(r.name)}${r.year?', '+r.year:''}</span>`;
const flag=s=>s.need?'<span class="flag">The article asks for a source here</span>':s.unsure?'<span class="flag">An account, not confirmed</span>':'';
const cites=s=>`<span class="cites">${flag(s)}${s.r.length?[...new Set(s.r)].slice(0,3).map(cite).join(''):s.need?'':`<span class="cite none">${s.lead?'Summed up in the article\'s introduction':'No source given in the article'}</span>`}</span>`;
const says=s=>`<li><p>${esc(s.t)}</p>${cites(s)}</li>`;
const list=(title,l)=>l.length?`<div class="wall"><h3>${title}</h3><ul class="says">${l.map(says).join('')}</ul></div>`:'';
const missing=t=>`<p class="missing">${t}</p>`;
const NAMES=[['gbc',/game boy color/i],['gba',/game boy advance/i],['gb',/game boy/i],['3ds',/3ds/i],['nds',/nintendo ds|dsi/i],['wiiu',/wii u/i],['wii',/\bwii\b/i],['gc',/gamecube/i],['snes',/super (nes|famicom|nintendo)|snes/i],['nes',/\bnes\b|nintendo entertainment|famicom|family computer/i],['n64',/nintendo 64/i],['md',/genesis|mega drive/i],['sms',/master system|mark iii/i],['gg',/game gear/i],['saturn',/saturn/i],['dc',/dreamcast/i],['psp',/playstation portable|\bpsp\b/i],['ps2',/playstation 2/i],['ps1',/playstation(?! [2-9v])/i],['pce',/turbografx|pc engine/i],['a26',/atari (2600|vcs)/i],['a78',/atari 7800/i],['ws',/wonderswan/i],['vb',/virtual boy/i],['zx',/zx spectrum/i],['cpc',/amstrad/i],['c64',/commodore 64/i],['msx',/\bmsx/i],['sg1000',/sg-?1000/i],['arcade',/arcade/i]];
const sysFrom=t=>(NAMES.find(n=>n[1].test(t))||[''])[0];
const GEN=['','First','Second','Third','Fourth','Fifth','Sixth','Seventh','Eighth'];
function platform(x){ // only when the article settles it
  const p=Object.entries(x.facts).find(([k])=>/^platform/i.test(k))?.[1].v||[],l=p.flatMap(v=>v.split(/, /)).filter(v=>v&&!/^\W*(list|show|hide)\W*$/i.test(v)),on=x.first?.on||''; // a heading can also be an edition's name
  if(on&&(sysFrom(on)||l.some(v=>v.toLowerCase()==on.toLowerCase())||/windows|dos\b|amiga|msx|commodore|apple|mac|linux|xbox|switch|playstation|\bios\b|android|spectrum|neo ?geo|fm towns|pc-\d|x68000|\bpc\b|sega cd|32x|mobile/i.test(on)))return on;
  if(l.length==1)return l[0];
  const m=/\b(?:for|on) (?:the )?((?:Super |Sega |Nintendo |Sony |Atari |Game |Play|Master|Turbo|Dream|Wii)[^,.;(]{2,44}?)(?= (?:in|by|and|as|handheld|home|video|console|system)\b|[,.;(])/.exec(x.lead[0]?.map(s=>s.t).join(' ')||'');
  return m?m[1]:/\barcade (video )?game\b/i.test(x.lead[0]?.[0]?.t||'')?'Arcade':'';
}
const val=(x,re)=>{const e=Object.entries(x?.facts||{}).find(([k])=>re.test(k));return e?e[1].v.filter(v=>!/^\W*$/.test(v)).slice(0,5).join(', '):''};
const PEOPLE=[/^director/i,/^producer/i,/^designer/i,/^programmer/i,/^artist/i,/^writer/i,/^composer/i];

// ---------- one game ----------
const shown=()=>{const r=route();return r.page=='exhibit'?r.id:'w:'+decodeURIComponent(r.id)};
async function load(key,opts){
  if(loading==key)return;loading=key;
  const body=key.startsWith('w:')?{title:key.slice(2)}:{id:key},r=await ask('museum',{...body,...opts});
  loading='';if(!r)return;
  let e={state:r.state};if(r.state=='ok')try{e.x=parse(r.page)}catch{e.state='broken'}
  e.again=e.state=='busy'&&(tries.get(key)||0)<3;kept.delete(key);kept.set(key,e);while(kept.size>8)kept.delete(kept.keys().next().value);
  if(mine(route().page)&&(route().page=='hall'||shown()==key))draw(true);
  if(e.state=='ok'){tries.delete(key);if(!opts?.hall)visit(key)}
  if(e.state=='busy'&&(tries.get(key)||0)<3){tries.set(key,(tries.get(key)||0)+1);setTimeout(()=>{if(mine(route().page)&&kept.get(key)?.state=='busy'&&here2()==key)load(key,opts)},15000)}
}
const tries=new Map(); // how often a page has tried again by itself
async function visit(key){
  if(sample||S.visits?.[0]?.key==key)return;const g=byId(key),x=kept.get(key)?.x;
  const r=await ask('museumvisit',{key,title:g?g.title:x?.title||key.slice(2),sys:g?.sys||''});if(r)S=r;
}
// An article's photos show people, machines and fairs as often as the game, and nothing in them says which.
// So they never hang with the game's artwork. They go below it, under a heading that says what they are, those named after the game first.
const letters=t=>plain(t||'').replace(/[^a-z0-9]+/g,'');
const ofGame=(i,names)=>{const f=letters(i.raw||i.file);return names.some(n=>f.includes(n))};
/// Pictures for the gallery, in the order they hang.
function pictures(g,item,x){
  const l=[];
  if(g){const t=esc(g.title);if(g.art=='box')l.push({src:`/cover/${g.id}?v=${g.artV}`,cap:g.customArt?'The cover you chose':'Box art, front',by:g.customArt?'':'From the libretro collection',mine:g.customArt});if(g.titleShot)l.push({src:`/cover/${g.id}-title?v=${g.titleShot}`,cap:'Title screen',by:'From the libretro collection',px:1});if(g.shot)l.push({src:`/cover/${g.id}-shot?v=${g.shot}`,cap:'In the game',by:'From the libretro collection',px:1})}
  else if(item?.cover)for(const [p,c] of [['','Box art, front'],['-title','Title screen'],['-shot','In the game']])l.push({src:`/museum/cover/${item.cover}${p}`,cap:c,by:'From the libretro collection',px:!!p,web:1});
  const names=[...new Set([g?.title,x?.title,item?.title].map(letters).filter(n=>n.length>2))];
  for(const i of [...(x?.images||[])].sort((a,b)=>ofGame(b,names)-ofGame(a,names)))if(i.img)l.push({aside:true,src:'/museum/img/'+i.img,cap:(i.about||'').replace(/^\S+\.(jpe?g|png)\s*:\s*/i,'')||i.file,by:[(i.by||'').replace(/^\S+\.(jpe?g|png)\s*:\s*/i,'').replace(/ ?\( ?talk ?\)/,''),i.license].filter(Boolean).join(', '),page:i.page,web:1});
  for(const p of g?.pics||[])l.push({src:'/museum/mine/'+p.id,cap:p.caption||PICKIND[p.kind],by:'Added by you',mine:1,id:p.id,kind:p.kind});
  return l.filter(p=>!bad.has(p.src)).sort((a,b)=>!!a.aside-!!b.aside);
}
const PICKIND={screenshot:'Screenshot',front:'Front cover',back:'Back cover',media:'Cartridge or disc',manual:'Manual',promo:'Promotional art',other:'Something else'};
let wallNow=[];
const frame=(p,n)=>`<figure class="frame" data-drop><button data-do="view" data-n="${n}" data-src="${esc(p.src)}" data-k="v${n}" aria-label="View: ${esc(p.cap)}">${p.web?hang(p.src,'<span class="wait"></span>',p.px?'px':''):hung(p.src,p.px?'px':'')}</button><figcaption>${esc(p.cap.length>90?p.cap.slice(0,88)+'...':p.cap)}<small>${esc(p.by)}</small></figcaption></figure>`;

const exhibit=id=>page(id,byId(id)),article=id=>{let t='';try{t=decodeURIComponent(id)}catch{}const o=t&&owned(t);return page('w:'+t,o?.g&&null,t)};
function page(key,g,title){
  needHall();
  if(!title&&!g)return `<section class="empty"><h1>That game isn't here any more</h1><a class="btn go" href="#/museum">Back to the museum</a></section>`;
  if(!kept.has(key)){if(sample&&g)kept.set(key,{state:'sample'});else load(key)}
  const e=kept.get(key),x=e?.x,item=catalog().find(i=>g?i.g==g:i.article.toLowerCase()==title.toLowerCase()),name=g?g.title:x?.title||item?.title||bare(title);
  const pics=wallNow=pictures(g,item,x),origin=x?platform(x):'',sys=g?.sys||sysFrom(origin)||item?.sys[0]||'',c=con(sys);
  const lib='<small>From your library\'s details</small>',v=(a,b)=>a?esc(a):b?esc(b)+lib:'<span class="soft">Not confirmed</span>',d=(t,h)=>`<dt>${t}</dt><dd>${h}</dd>`;
  const plaque=e?`<dl class="plaque">${d('Official title',v(x?.official||x?.title,g?.official))}${d('First released',v(x?.first&&when(x.first.date),g?.date&&when(g.date)))}${d('Original platform',v(origin))}${d('Developer',v(val(x,/^developer/i),g?.dev))}${d('Publisher',v(val(x,/^publisher/i),g?.pub))}${d('Genre',v(val(x,/^genre/i),g?.genre))}${d('First region',v(x?.first?.place))}</dl>`:'';
  const s0=x?.lead[0]?.slice(0,2).map(s=>s.t).join(' ')||'';
  const jump=x?[['pictures','Gallery'],['story','Story'],['making','Development'],['line','Timeline'],['reviews','Reception'],['facts','Facts'],['machine','Console'],['yours','Yours'],['sources','Sources']]:[];
  return `<div class="museum"><section class="hero"><div class="lit">${g?cover(g):item?face2(item):blank({title:name,sys:[],date:''})}</div><div class="say"><h1>${esc(name)}</h1>${s0?`<p class="lede">${esc(s0)}</p>`:''}${plaque}<div class="set">${pics.some(p=>!p.aside)?'<button class="btn go big" data-do="view" data-n="0" data-k="fullview">Open the gallery</button>':''}${g?`<a class="btn big" href="#/game/${g.id}">Back to your copy</a>`:owned(title||'')?`<a class="btn big" href="#/exhibit/${owned(title).g.id}">See your own copy's page</a>`:WISHLIST.button(name,sys,title)}</div></div></section>
  ${e?notice(e,g):'<p class="soft fetch" role="status">Fetching this game\'s history...</p>'}
  ${jump.length?`<nav class="jump" aria-label="On this page">${jump.map(j=>`<button class="chip" data-do="jump" data-to="${j[0]}">${j[1]}</button>`).join('')}</nav>`:''}
  ${e?gallery(pics,g):''}
  ${x?story(x)+making(x)+timeline(x)+reception(x,g)+cards(x,g):''}
  ${e?machine(sys,c,item):''}${e?yours(g):''}${x?sources(x,g):''}</div>`;
}
function notice(e,g){
  const fix=g&&e.state!='sample'?'<button class="btn" data-do="fixpage" data-k="fixpage">Point me to its article</button>':'';
  return {ok:e.x?.old?'<p class="hint">Couldn\'t get online, so this is the copy kept from last time.</p>':'',
  sample:'<p class="hint">This is a sample game, so there is no history to show. <a class="link" href="#/museum">The museum has plenty of others.</a></p>',
  none:`<div class="hint"><p>I couldn't find an article about this game, so its history is empty. I won't guess at it.</p><div class="set" style="margin-top:10px">${fix}</div></div>`,
  off:'<div class="hint"><p>Looking things up is turned off, so nothing has been fetched. Press the button to ask Wikipedia about this one game.</p><div class="set" style="margin-top:10px"><button class="btn go" data-do="lookup" data-k="lookup">Look up its history</button></div></div>',
  offline:'<div class="hint"><p>Couldn\'t reach Wikipedia just now. Your own notes and pictures are still here.</p><div class="set" style="margin-top:10px"><button class="btn go" data-do="retry" data-k="retry">Try again</button></div></div>',
  busy:'<div class="hint"><p>Wikipedia asked me to slow down for a moment. '+(e.again?'I\'ll try again by myself in a few seconds.':'Give it a minute, then try again.')+'</p><div class="set" style="margin-top:10px"><button class="btn go" data-do="retry" data-k="retry">Try again</button></div></div>',
  broken:'<div class="hint"><p>This article came back in a shape I couldn\'t read.</p><div class="set" style="margin-top:10px"><button class="btn go" data-do="refresh">Fetch it again</button></div></div>'}[e.state]||'';
}
function gallery(pics,g){
  const need=['back cover','cartridge or disc','promotional art','character art'],have=(g?.pics||[]).map(p=>p.kind),gone=need.filter((n,i)=>!have.includes(['back','media','promo','other'][i]));
  return `<section class="stack" id="pictures"><div class="head"><h2>Gallery</h2>${g&&!sample?'<button class="btn" data-do="addpic" data-k="addpic">Add a picture</button>':''}</div>${pics.some(p=>!p.aside)?`<div class="frames">${pics.map((p,n)=>p.aside?'':frame(p,n)).join('')}</div>`:missing('No pictures of this game yet.')}
  ${gone.length?`<p class="soft">Usually missing: ${gone.join(', ')}. They are shown when a freely licensed copy exists.${g&&!sample?' You can add your own scans.':''}</p>`:''}
  ${pics.some(p=>p.aside)?`<details><summary>Photos from its Wikipedia article (${pics.filter(p=>p.aside).length})</summary><p class="soft" style="margin:10px 0">These came with the article and may show people, places or hardware. They aren't the game's artwork.</p><div class="frames">${pics.map((p,n)=>p.aside?frame(p,n):'').join('')}</div></details>`:''}</section>`;
}
const story=x=>`<section class="stack" id="story"><h2>The story</h2><div class="prose">${x.lead.map(p=>`<p>${esc(p.map(s=>s.t).join(' '))}</p>`).join('')||missing('The article has no introduction.')}</div>${list('Why it matters',x.legacy)||'<div class="wall"><h3>Why it matters</h3>'+missing('The article has nothing on its lasting influence.')+'</div>'}</section>`;
function making(x){
  const crew=PEOPLE.map(re=>Object.entries(x.facts).find(([k])=>re.test(k))).filter(Boolean),any=x.choices.length+x.trouble.length+x.changed.length;
  return `<section class="stack" id="making"><h2>Development</h2>${crew.length?`<dl class="crew">${crew.map(([k,f])=>`<div><dt>${esc(k)}</dt><dd>${f.v.slice(0,6).map(esc).join('<br>')}</dd></div>`).join('')}</dl>`:missing('The article doesn\'t name the people behind it.')}
  <div class="walls">${list('How long it took',x.period)}${list('Decisions',x.choices)}${list('Trouble along the way',x.trouble)}${list('What changed before release',x.changed)}</div>
  ${any||x.period.length?'':missing('Little about its development has been written down with sources.')}
  ${x.devParts.length?`<details><summary>Read the whole development history</summary><div class="prose">${x.devParts.map((p,i)=>`${p.h3&&p.h3!=x.devParts[i-1]?.h3?`<h3>${esc(p.h3)}</h3>`:''}<p>${esc(p.s.map(s=>s.t).join(' '))}</p>${cites({r:p.s.flatMap(s=>s.r),need:p.s.some(s=>s.need),unsure:p.s.some(s=>s.unsure)})}`).join('')}</div></details>`:''}</section>`;
}
function timeline(x){
  const l=[...x.line];
  if(x.first?.date.length==10){const y=x.year,now=new Date().getFullYear(),age=now-y;const marks=[10,20,25,30,40,50,60,75].filter(n=>n<=age+10),past=marks.filter(n=>n<=age).at(-1),next=marks.find(n=>n>age);for(const n of [past,next])if(n)l.push({date:(y+n)+x.first.date.slice(4),label:`${n}th anniversary`,text:n<=age&&!(n==age&&x.first.date.slice(5)>dayKey(new Date()).slice(5))?'':'Still to come',sum:1})}
  const spot=t=>t.k<4?(t.date+'-00-00').slice(0,10):late(t.date);l.sort((a,b)=>spot(a).localeCompare(spot(b)));
  return `<section class="stack" id="line"><div class="head"><h2>Timeline</h2>${l.length>3?'<button class="btn" data-do="slide" data-by="-1" aria-label="Earlier">Earlier</button><button class="btn" data-do="slide" data-by="1" aria-label="Later">Later</button>':''}</div>${l.length?`<ol class="line" tabindex="0" aria-label="Timeline">${l.map((t,i)=>`<li class="${t.main?'main':''}">${i&&l[i-1].date.slice(0,4)==t.date.slice(0,4)?'<b class="yr same"></b>':`<b class="yr">${t.date.slice(0,4)}</b>`}<span class="dot"></span><h3>${t.label}</h3><time>${when(t.date)}</time>${t.text?`<p>${esc(t.text)}</p>`:''}${t.sum?'<span class="cites"><span class="cite none">Counted from the release date</span></span>':t.s?cites(t.s):t.need?`<span class="cites">${flag(t)}</span>`:t.wd?'<span class="cites"><span class="cite none">Wikidata</span></span>':t.r?.length?`<span class="cites">${t.r.slice(0,2).map(cite).join('')}</span>`:'<span class="cites"><span class="cite none">Article\'s fact box</span></span>'}</li>`).join('')}</ol>`:missing('No dated events could be confirmed.')}</section>`;
}
function meter(s){ // one bar for each score given, never an average
  const m=[...s.matchAll(/(\d+(?:\.\d+)?) ?(?:\/|out of) ?(\d+)|(\d+(?:\.\d+)?)%/g)].map(m=>m[3]?+m[3]:m[1]/m[2]*100).filter(v=>v<=100);
  return m.length?`<span class="meters${m.length>1?' many':''}">${m.map(v=>`<i style="--v:${v}%"></i>`).join('')}</span>`:'';
}
function reception(x,g){
  const box=(t,k,sub)=>{const l=x.reviews.filter(r=>r.when==k);return l.length?`<div class="wall"><h3>${t}</h3><p class="soft">${sub}</p><div class="scores">${l.map(r=>`<div><span>${esc(r.who)}${r.on?`<small>${esc(r.on)}</small>`:''}</span>${meter(r.score)||'<span class="meters no"></span>'}<b class="num">${esc(r.score)}</b><span class="cites">${r.r.slice(0,2).map(cite).join('')||'<span class="cite none">No source given</span>'}</span></div>`).join('')}</div></div>`:''};
  const sc=box('Scores from its own time','then',`Reviews dated ${x.year?'no later than '+(x.year+2):'around its release'}.`)+box('Scores given later','later','Reviews of re-releases, or looks back years afterward.')+box('Scores without a clear date','?','The source doesn\'t say when these were written.')+box('Averages of many critics','agg','Worked out by review-collecting sites, often long after release.');
  return `<section class="stack" id="reviews"><h2>Reception</h2>${sc||missing('No review scores could be confirmed.')}<div class="walls">${list('What critics said',x.critics)}${list('How it sold',x.sales)}${list('Recognition',x.honors)}</div>
  ${x.awards.length?`<div class="wall"><h3>Awards</h3><ul class="awards">${x.awards.slice(0,16).map(a=>`<li><b>${esc(a.what)}</b><span>${esc([a.by,a.year,a.res].filter(Boolean).join(', '))}</span>${a.r.length?`<span class="cites">${a.r.slice(0,1).map(cite).join('')}</span>`:a.wd?'<span class="cites"><span class="cite none">Wikidata</span></span>':''}</li>`).join('')}</ul></div>`:missing('No awards could be confirmed.').repeat(x.honors.length?0:1)}
  ${g&&!sample?`<p class="soft">${g.rating?`Your own rating is ${g.rating} out of 10. It isn't part of the scores above.`:'You haven\'t rated this one. Your rating would be kept apart from these scores.'}</p>`:''}</section>`;
}
const favOf=(g,t)=>g?.memos?.find(m=>m.kind=='fact'&&m.text==t);
function cards(x,g){
  return `<section class="stack" id="facts"><h2>Worth knowing</h2>${x.cards.length?`<div class="cards">${x.cards.map((c,i)=>`<article><h3>${c.name}</h3><p>${esc(c.s.t)}</p>${cites(c.s)}${g&&!sample?`<button class="link" data-do="favfact" data-i="${i}" data-k="ff${i}" aria-pressed="${!!favOf(g,c.s.t)}">${favOf(g,c.s.t)?'Remove from my favorites':'Save as a favorite'}</button>`:''}</article>`).join('')}</div>`:missing('Nothing here that a source backs up.')}</section>`;
}
const photo=(c,cls)=>c?.img?`<figure class="photo ${cls||''}" data-drop>${hang('/museum/img/'+c.img,'<span class="wait"></span>')}<figcaption>Photo: ${esc(c.credit)}</figcaption></figure>`:'';
function machine(sys,c,item){
  if(!c)return'';
  const more=catalog().filter(i=>i!=item&&i.known?.includes(sys)).sort((a,b)=>a.ord[sys]-b.ord[sys]).slice(0,8);
  return `<section class="stack" id="machine"><h2>The machine it ran on</h2><div class="machine">${photo(c)}<div class="stack"><h3>${esc(conName(c))}</h3>${c.launch?`<p>${esc(c.maker)} launched it on ${when(c.launch)}. It belongs to the ${GEN[c.gen].toLowerCase()} generation of consoles.</p>`:'<p>Coin-operated machines, each built around its own game.</p>'}<div><a class="btn go" href="#/hall/${sys}">Visit its hall</a></div></div></div>${more.length?`<h3>Other well-known games for it</h3><div class="row">${more.map(i=>plate(i,i.date.slice(0,4),sys)).join('')}</div>`:''}</section>`;
}
const KIND={memory:'Memory',discovery:'Discovery',note:'Note',fact:'Favorite fact'};
function yours(g){
  if(!g)return `<section class="yours stack" id="yours"><h2>Your corner</h2><p>Memories, notes and your own pictures go with games in your library. Add this one and its page gets a corner for them.</p></section>`;
  if(sample)return'';
  const d=drafts[g.id]||{kind:'memory',text:''};
  return `<section class="yours stack" id="yours"><div><h2>Your corner</h2><p>Only you see this. It's kept apart from the history above.</p></div>
  <form data-form="memo"><label class="f" for="mtext">Write something</label><textarea id="mtext" maxlength="3000" rows="3" placeholder="Who you played it with, what you found, where you got stuck">${esc(d.text)}</textarea><div class="set"><label class="set">It's a <select id="mkind">${['memory','discovery','note'].map(k=>opt(k,KIND[k].toLowerCase(),d.kind)).join('')}</select></label><button class="btn go">Keep it</button><button type="button" class="btn" data-do="addpic">Add a picture</button></div></form>
  ${g.memos.length?`<ul class="memos">${g.memos.map(m=>`<li><small>${KIND[m.kind]}, ${ago(m.at).toLowerCase()}</small><p>${esc(m.text)}</p>${m.src?`<small>${m.url?`<button class="link" data-do="source" data-url="${esc(m.url)}">${esc(m.src)}</button>`:esc(m.src)}</small>`:''}<div class="set">${m.kind=='fact'?'':`<button class="link" data-do="editmemo" data-id="${m.id}" data-k="em${m.id}">Edit</button>`}<button class="link" data-do="dropmemo" data-id="${m.id}">Remove</button></div></li>`).join('')}</ul>`:''}
  ${g.pics.length?`<div class="frames">${g.pics.map(p=>`<figure class="frame"><button data-do="view" data-src="/museum/mine/${p.id}" aria-label="View ${esc(p.caption||PICKIND[p.kind])}"><img src="/museum/mine/${p.id}" alt="${esc(p.caption||PICKIND[p.kind])}"></button><figcaption>${esc(p.caption||PICKIND[p.kind])}<small>${p.caption?PICKIND[p.kind]:''}</small><span class="set"><button class="link" data-do="editpic" data-id="${p.id}">Edit</button><button class="link" data-do="droppic" data-id="${p.id}">Remove</button></span></figcaption></figure>`).join('')}</div>`:''}</section>`;
}
function sources(x,g){
  const l=x.refs.filter(r=>r.url||r.year).filter((r,i,a)=>a.findIndex(o=>o.text==r.text)==i);
  return `<section class="stack" id="sources"><h2>Sources</h2><p>The text on this page is quoted from the Wikipedia article <button class="link" data-do="source" data-url="https://en.wikipedia.org/wiki/${enc(x.article.replace(/ /g,'_'))}">${esc(x.article)}</button>, shared under CC BY-SA 4.0. Each passage carries the source the article gives for it. Extra dates and awards come from Wikidata, photos from Wikimedia Commons, and covers and screenshots from the libretro collection. All artwork belongs to its owners.</p>
  <p class="soft">Fetched ${ago(x.at).toLowerCase()}. An article can be wrong: check its sources if it matters.</p><div class="set"><button class="btn" data-do="refresh" data-k="refresh">Fetch it again</button>${g?'<button class="btn" data-do="fixpage" data-k="fixpage">Wrong game?</button>':''}</div>
  ${l.length?`<details><summary>All ${l.length} sources cited</summary><ol class="refs">${l.map(r=>`<li>${esc(r.text.slice(0,320))} ${r.url?`<button class="link" data-do="source" data-url="${esc(r.url)}">Open</button>`:''}</li>`).join('')}</ol></details>`:''}</section>`;
}

// ---------- on this day ----------
// The chosen day stays put until the app closes. '' means today, so the page moves on by itself at midnight.
let day='',calOpen=false,calAt='',calOn=''; // calAt: the month on view. calOn: the day the keyboard is on.
const toDate=k=>new Date(+k.slice(0,4),k.slice(5,7)-1,+k.slice(8,10)),today=()=>dayKey(new Date()),chosen=()=>day||today();
const YEAR0=1970,yearEnd=()=>new Date().getFullYear()+1,inRange=k=>+k.slice(0,4)>=YEAR0&&+k.slice(0,4)<=yearEnd();
const plus=(k,n)=>{const d=toDate(k);d.setDate(d.getDate()+n);return dayKey(d)};
/// The same day some months on, or the last day of a shorter month: 31 January leads to 28 or 29 February.
const plusMonths=(k,n)=>{const d=new Date(+k.slice(0,4),k.slice(5,7)-1+n,1),last=new Date(d.getFullYear(),d.getMonth()+1,0).getDate();d.setDate(Math.min(+k.slice(8,10),last));return dayKey(d)};
const isLeap=y=>new Date(y,1,29).getMonth()==1,sayDay=(k,o)=>toDate(k).toLocaleDateString(undefined,o||{day:'numeric',month:'long'});
const best=(a,b)=>(b.g?50:0)+b.rank-(a.g?50:0)-a.rank;
/// Everything that came out on a month and day: first releases, and those that reached a region or system later.
function released(k){
  const md=k.slice(5),y=k.slice(0,4),l=catalog(),by=new Map(),places=new Map(),after=[];for(const i of l)if(i.article&&!by.has(i.article.toLowerCase()))by.set(i.article.toLowerCase(),i);
  for(const r of hall.later?.[md]||[]){const i=by.get(r.a);if(!i)continue;if(i.date==r.date)places.set(i,r.place);else after.push({i,...r})}
  const near=(a,b)=>(b==y)-(a==y);
  return{first:l.filter(i=>i.date.length==10&&i.date.slice(5)==md).sort((a,b)=>near(a.date.slice(0,4),b.date.slice(0,4))||best(a,b)).map(i=>({i,place:places.get(i)||''})),after:after.sort((a,b)=>near(a.date.slice(0,4),b.date.slice(0,4))||best(a.i,b.i))};
}
const dated=r=>`Released ${r.date.slice(0,4)}, ${r.place}${r.on&&r.on.split(', ').length<3?', on '+r.on.replace(', ',' and '):''}`;
const CALICON='<svg class="calicon" viewBox="0 0 20 20" aria-hidden="true"><path d="M2 5h16v13H2zM2 9h16M6 2v5M14 2v5"/><path d="M6 12.500h2M12 12.500h2M6 15.500h2M12 15.500h2"/></svg>';
function calendar(){
  const y=+calAt.slice(0,4),m=+calAt.slice(5,7)-1,days=new Date(y,m+1,0).getDate(),sel=chosen(),now=today();
  let start=7;try{const l=new Intl.Locale(navigator.language);start=(l.getWeekInfo?.()||l.weekInfo)?.firstDay||7}catch{}
  const lead=(new Date(y,m,1).getDay()-start+7)%7,name=(i,o)=>new Date(2024,0,7+(start+i)%7).toLocaleDateString(undefined,{weekday:o});
  const out=new Set();for(const i of catalog())if(i.date.startsWith(calAt)&&i.date.length==10)out.add(i.date);for(const k in hall.later||{})if(k.startsWith(calAt.slice(5)))for(const r of hall.later[k])if(r.date.startsWith(calAt))out.add(r.date);
  const month=new Date(y,m,1).toLocaleDateString(undefined,{month:'long',year:'numeric'}),go=(by,t,p)=>`<button class="icon" data-do="calgo" data-by="${by}" data-k="calgo${by}" aria-label="${t}" title="${t}"${inRange(plusMonths(calAt+'-01',by))?'':' disabled'}><svg viewBox="0 0 20 20" aria-hidden="true"><path d="${p}"/></svg></button>`;
  const cell=n=>{const k=`${calAt}-${String(n).padStart(2,'0')}`;return `<button data-do="calday" data-day="${k}" data-k="cd${k}" tabindex="${k==calOn?0:-1}" aria-pressed="${k==sel}"${k==now?' aria-current="date"':''} aria-label="${esc(sayDay(k,{weekday:'long',day:'numeric',month:'long',year:'numeric'}))}${k==now?', today':''}${out.has(k)?', a game came out on this date':''}" class="num${out.has(k)?' out':''}"${n==1?` style="grid-column:${lead+1}"`:''}>${n}</button>`};
  const leap=m==1&&!isLeap(y);
  return `<div class="cal" id="cal" role="dialog" aria-label="Choose a date"><div class="calhead">${go(-1,'Previous month','M12 4l-6 6 6 6')}<select data-cal="m" data-k="calm" aria-label="Month">${Array.from({length:12},(_,i)=>opt(i+1,new Date(2024,i,1).toLocaleDateString(undefined,{month:'long'}),m+1)).join('')}</select><select data-cal="y" data-k="caly" aria-label="Year" class="num">${Array.from({length:yearEnd()-YEAR0+1},(_,i)=>opt(yearEnd()-i,yearEnd()-i,y)).join('')}</select>${go(1,'Next month','M8 4l6 6-6 6')}</div>
  <div class="calweek" aria-hidden="true">${[0,1,2,3,4,5,6].map(i=>`<span>${esc(name(i,'short'))}</span>`).join('')}</div>
  <div class="caldays" role="group" aria-label="${esc(month)}">${Array.from({length:days},(_,i)=>cell(i+1)).join('')}</div>
  <div class="calfoot"><span class="soft"><i></i>Something came out that very day in ${y}</span><div class="set"><button class="btn" data-do="caltoday" data-k="caltoday">Today</button>${leap?`<button class="btn" data-do="calleap" data-k="calleap">${esc(sayDay('2024-02-29'))}</button>`:''}</div></div></div>`;
}
/// Draws the calendar again in place and puts the keyboard on the part named.
function recal(k){const c=$('#cal');if(!c)return;c.outerHTML=calendar();$(`#cal [data-k="${CSS.escape(k)}"]`)?.focus({preventScroll:true})}
const look=k=>{if(!inRange(k))return;calOn=k;calAt=k.slice(0,7);recal('cd'+k)};
function shut(focus){if(!calOpen)return false;calOpen=false;$('#cal')?.remove();const b=$('[data-k=cal]');b?.setAttribute('aria-expanded','false');if(focus)b?.focus({preventScroll:true});return true}
function setDay(k,close){
  if(!inRange(k))return;day=k==today()?'':k;calOn=k;calAt=k.slice(0,7);if(close)calOpen=false;draw(true);if(close||!document.activeElement?.closest('.today'))$('[data-k=cal]')?.focus({preventScroll:true});
}
function onThisDay(){
  const k=chosen(),{first,after}=released(k),ev=hall.events.filter(e=>e.date.slice(5)==k.slice(5)).sort((a,b)=>a.date.localeCompare(b.date)),name=esc(sayDay(k)),y=k.slice(0,4),same=day&&[...first.map(f=>f.i.date),...after.map(r=>r.date)].some(x=>x.startsWith(y));
  return `<section class="today stack"><div class="head"><div><h2>On this day in gaming</h2><p class="big">${name}</p></div><button class="btn" data-do="day" data-by="-1" data-k="dayb"${inRange(plus(k,-1))?'':' disabled'}>Day before</button>${day?'<button class="btn" data-do="day" data-by="0" data-k="day0">Today</button>':''}<button class="btn" data-do="day" data-by="1" data-k="dayn"${inRange(plus(k,1))?'':' disabled'}>Day after</button><button class="btn go" data-do="cal" data-k="cal" aria-haspopup="dialog" aria-expanded="${calOpen}" aria-label="Choose a date. ${name} is showing.">${CALICON}Choose a date</button>${calOpen?calendar():''}</div>
  ${ev.length?`<ul class="events">${ev.map(e=>`<li><b class="num">${e.date.slice(0,4)}</b><span>${e.kind=='console'?`${esc(e.title)} is released${e.place?' in '+esc(e.place):''}`:`${esc(e.title)} is founded`} <button class="link" data-do="source" data-url="https://en.wikipedia.org/wiki/${enc(e.article.replace(/ /g,'_'))}">Read more</button></span></li>`).join('')}</ul>`:''}
  ${first.length||after.length?`<p class="soft">${[first.length&&n1(first.length,'game')+' first came out on this day',after.length&&n1(after.length,'later release')].filter(Boolean).join(', and ')}.${same?` Those from ${y} are shown first.`:''}</p>`:missing(`I don't know of any games released on ${name}. Try the day before or after, or choose another date.`)}
  ${first.length?`<div class="grid">${first.map(({i,place})=>plate(i,'Released '+i.date.slice(0,4)+(place?', '+place:''))).join('')}</div>`:''}
  ${after.length?`<h3>Later releases on this day</h3><p class="soft">These first came out on another date, then reached the region or system named here.</p><div class="row">${after.map(r=>plate(r.i,dated(r))).join('')}</div>`:''}
  <p class="soft">Dates from Wikidata. A region is named when Wikidata gives one, and not every regional release is recorded there.</p></section>`;
}

// ---------- the entrance ----------
const searchBox=q=>`<form class="one" data-form="find"><input id="aq" data-k="aq" type="search" value="${esc(q||'')}" placeholder="Search ${catalog().length.toLocaleString()} games in the museum" aria-label="Search the museum" autocomplete="off"><button class="btn go">Search</button></form>`;
const to=o=>'#/archive/'+new URLSearchParams(Object.entries(o).filter(e=>e[1])).toString();
const count=(l,f)=>{const m=new Map();for(const i of l)for(const k of f(i))if(k)m.set(k,(m.get(k)||0)+1);return[...m].sort((a,b)=>b[1]-a[1]||abc.compare(a[0],b[0]))};
const fan=l=>[...l].sort((a,b)=>(b.g?50:0)+b.rank-(a.g?50:0)-a.rank).filter(i=>i.g||i.cover).slice(0,4);
const room=(href,name,l)=>`<a class="tile" href="${href}"><div class="fan">${fan(l).map(i=>face2(i)).join('')}</div><div><b>${esc(name)}</b><span class="soft">${n1(l.length,'game')}</span></div></a>`;
function museum(){
  needHall();if(!hall)return '<div class="museum"><h1>The Gaming Museum</h1><p class="soft" role="status">Turning the lights on...</p></div>';
  const l=catalog();
  const week=Math.floor((Date.now()/864e5+3)/7),pool=l.filter(i=>i.article&&(i.g||i.known?.length&&i.rank>=24)),own=pool.filter(i=>i.g),pick=(own.length>5?own:pool).map(i=>[hash(week+'m'+i.article),i]).sort((a,b)=>b[0]-a[0]).slice(0,7).map(p=>p[1]),f=pick[0];
  const seen=(sample?[]:S.visits||[]).map(v=>v.key.startsWith('w:')?l.find(i=>i.article.toLowerCase()==v.key.slice(2).toLowerCase())||{title:v.title,article:v.key.slice(2),date:'',sys:v.sys?[v.sys]:[],rank:0}:l.find(i=>i.g?.id==v.key)).filter((i,n,a)=>i&&a.indexOf(i)==n).slice(0,12);
  const decades=[...new Set(l.map(i=>i.date.slice(0,3)).filter(x=>x.length==3))].sort(),gens=[2,3,4,5,6,7,8],devs=count(l,i=>splitNames(i.dev)).slice(0,16),pubs=count(l,i=>splitNames(i.pub)).slice(0,16);
  const chips=(k,a)=>`<div class="chips">${a.map(([n,c])=>`<a class="chip" href="${to({[k]:n})}">${esc(n)} <span class="num soft">${c}</span></a>`).join('')}</div>`;
  return `<div class="museum"><section class="entry"><div><h1>The Gaming Museum</h1><p>Who made the games, how they did it, and what the world thought when they arrived.</p></div>${searchBox()}</section>
  ${onThisDay()}
  ${f?`<section class="hero feat"><div class="lit">${face2(f)}</div><div class="say"><p class="soft">Featured this week</p><h2>${esc(f.title)}</h2><p>${esc([f.date&&'First released '+when(f.date),f.dev&&'Made by '+f.dev].filter(Boolean).join('. '))}${f.date||f.dev?'.':''}</p><div><a class="btn go big" href="${linkTo(f)}">See the exhibit</a></div></div></section><section class="stack"><h2>Also on show</h2><div class="row">${pick.slice(1).map(i=>plate(i)).join('')}</div></section>`:''}
  ${seen.length?`<section class="stack"><h2>Recently explored</h2><div class="row">${seen.map(i=>plate(i)).join('')}</div></section>`:''}
  <section class="stack"><h2>Consoles by generation</h2><div class="gens">${gens.map(n=>`<div><h3><a href="${to({gen:n})}">${GEN[n]} generation</a></h3><div class="hw">${hall.consoles.filter(c=>c.gen==n).sort((a,b)=>a.launch.localeCompare(b.launch)).map(c=>`<a href="#/hall/${c.sys}"><span class="pic">${hang('/museum/img/'+c.img,'<span class="wait"></span>')}</span><b>${esc(conName(c))}</b><span class="soft">${c.launch.slice(0,4)}</span></a>`).join('')}</div></div>`).join('')}<div><h3>Arcade</h3><div class="hw">${hall.consoles.filter(c=>!c.gen).map(c=>`<a href="#/hall/${c.sys}"><span class="pic">${hang('/museum/img/'+c.img,'<span class="wait"></span>')}</span><b>Arcade games</b></a>`).join('')}</div></div></div></section>
  <section class="stack"><h2>By decade</h2><div class="tiles">${decades.map(x=>room(to({decade:x+'0'}),x+'0s',l.filter(i=>i.date.startsWith(x)))).join('')}</div></section>
  <section class="stack"><h2>By developer</h2>${chips('dev',devs)}</section><section class="stack"><h2>By publisher</h2>${chips('pub',pubs)}</section></div>`;
}

// ---------- every game, with filters ----------
const params=()=>{let r='';try{r=route().id}catch{}return Object.fromEntries(new URLSearchParams(r))};
function find(f){
  const q=plain(f.q||'').trim(),gens=f.gen?hall.consoles.filter(c=>c.gen==f.gen).map(c=>c.sys):null;
  return catalog().filter(i=>(!q||plain(i.title+' '+i.dev+' '+i.pub).includes(q))&&(!f.sys||i.sys.includes(f.sys))&&(!f.year||i.date.slice(0,4)==f.year)&&(!f.decade||i.date.slice(0,3)==f.decade.slice(0,3))&&(!gens||i.sys.some(s=>gens.includes(s)))&&(!f.dev||splitNames(i.dev).includes(f.dev))&&(!f.pub||splitNames(i.pub).includes(f.pub))&&(!f.mine||i.g))
    .sort(f.sort=='title'?(a,b)=>abc.compare(a.title,b.title):f.sort=='date'?(a,b)=>(a.date||'9').localeCompare(b.date||'9'):(a,b)=>(q?(plain(b.title).startsWith(q)?90:0)-(plain(a.title).startsWith(q)?90:0):0)+(b.g?50:0)+b.rank-(a.g?50:0)-a.rank);
}
function found(f){const l=find(f);return l.length?`<p class="soft" role="status">${n1(l.length,'game')}</p><div class="grid">${l.slice(0,limit).map(i=>plate(i,undefined,f.sys)).join('')}</div>${l.length>limit?'<div class="more"></div>':''}`:`<div class="empty"><h2>Nothing matches.</h2><button class="btn" data-do="wipe">Clear filters</button></div>`}
function archive(){
  needHall();if(!hall)return '<p class="soft" role="status">Opening the archive...</p>';
  const f=params(),l=catalog(),years=[...new Set(l.map(i=>i.date.slice(0,4)).filter(Boolean))].sort().reverse(),top=(k,fn)=>{const a=count(l,fn).slice(0,150).map(x=>x[0]);if(f[k]&&!a.includes(f[k]))a.push(f[k]);return a.sort(abc.compare).map(n=>[n,n])};
  const sel=(k,t,o)=>`<select data-a="${k}" data-k="a${k}" aria-label="${t}" class="${f[k]?'on':''}">${opt('',t,f[k]||'')}${o.map(x=>opt(x[0],x[1],f[k])).join('')}</select>`;
  const name=f.dev||f.pub||(f.sys&&con(f.sys)?conName(con(f.sys)):'')||f.year||(f.decade?f.decade+'s':'')||(f.gen?GEN[f.gen]+' generation':'')||'The archive';
  return `<div class="museum close"><div class="head"><div><h1>${esc(name)}</h1><p>Your games, and ${hall.games.length.toLocaleString()} of the best-documented ones ever made.</p></div>${f.sys?`<a class="btn" href="#/hall/${f.sys}">About this console</a>`:''}</div>
  ${searchBox(f.q)}<div class="filters">${sel('sys','Any console',hall.consoles.map(c=>[c.sys,conName(c)]))}${sel('year','Any year',years.map(y=>[y,y]))}${sel('decade','Any decade',[...new Set(years.map(y=>y.slice(0,3)+'0'))].map(y=>[y,y+'s']))}${sel('gen','Any generation',[2,3,4,5,6,7,8].map(n=>[n,GEN[n]+' generation']))}${sel('dev','Any developer',top('dev',i=>splitNames(i.dev)))}${sel('pub','Any publisher',top('pub',i=>splitNames(i.pub)))}
  <label class="check"><input type="checkbox" data-a="mine" ${f.mine?'checked':''}> In my library</label>${Object.keys(f).some(k=>k!='sort')?'<button class="link" data-do="wipe">Clear filters</button>':''}<span class="end"><label class="set">Sort by <select data-a="sort" data-k="asort">${opt('','Best known',f.sort)}${opt('title','Title',f.sort)}${opt('date','Release date',f.sort)}</select></label></span></div>
  <section id="found">${found(f)}</section></div>`;
}
const refilter=(k,v)=>{const f=params();if(v)f[k]=v;else delete f[k];limit=120;history.replaceState(null,'',to(f));at=location.hash;draw(true)};

// ---------- one console ----------
const HARD=[/^(cpu|processor)/i,/^memory/i,/^storage/i,/^media/i,/^display/i,/^graphics/i,/^sound/i,/^controller/i,/^connect/i,/^online/i,/^power/i,/^dimension/i],TRADE=[/^introductory/i,/^releas/i,/^discontinued/i,/^units.sold/i,/^best-selling/i,/^predecessor/i,/^successor/i,/^also known/i];
function hallPage(sys){
  needHall();if(!hall)return '<p class="soft" role="status">Opening the hall...</p>';
  const c=con(sys);if(!c)return `<section class="empty"><h1>There is no hall for that console</h1><a class="btn go" href="#/museum">Back to the museum</a></section>`;
  const key='w:'+c.article;if(!kept.has(key))load(key,{hall:1});const e=kept.get(key),x=e?.x,l=catalog(),known=l.filter(i=>i.known?.includes(sys)).sort((a,b)=>a.ord[sys]-b.ord[sys]),own=l.filter(i=>i.g?.sys==sys);
  const rows=res=>res.map(re=>Object.entries(x.facts).find(([k])=>re.test(k))).filter(Boolean).map(([k,f])=>`<dt>${esc(k)}</dt><dd>${f.v.slice(0,6).map(esc).join('<br>')}</dd>`).join('');
  let hist=[],leg=[],hw=[];if(x){const s=re=>x.parts.filter(p=>re.test(p.h2+' '+p.h3)).flatMap(p=>p.s).filter(whole),u=new Set(),t=(a,re,n)=>a.filter(q=>re.test(q.t)&&!u.has(q.t)&&u.add(q.t)).slice(0,n);hist=t(s(/history|develop|background|launch|release/i),/\b(19|20)\d\d\b/,6);hw=t(s(/hardware|technical|specification|design/i),/./,5);leg=t([...s(/legacy|reception|impact/i),...x.lead.flat().filter(whole)],/influen|success|legacy|best-selling|popular|first|sold|regarded|considered|compet/i,6)}
  const era=hall.consoles.filter(o=>o.gen==c.gen&&o!=c&&c.gen);
  return `<div class="museum"><section class="hero hall"><div class="lit">${photo(c,'wide')}</div><div class="say"><h1>${esc(sys=='arcade'?'Arcade games':conName(c))}</h1>${x?.lead[0]?`<p class="lede">${esc(x.lead[0].slice(0,3).map(s=>s.t).join(' '))}</p>`:''}${c.launch?`<dl class="plaque"><dt>First released</dt><dd>${when(c.launch)}</dd><dt>Generation</dt><dd><a class="link" href="${to({gen:c.gen})}">${GEN[c.gen]}</a></dd><dt>Made by</dt><dd>${esc(c.maker)}</dd></dl>`:''}</div></section>
  ${e?notice(e):'<p class="soft fetch" role="status">Fetching its history...</p>'}
  ${x?`<div class="walls">${list('How it came about',hist)}${list('Its influence',leg)}</div>${rows(HARD)||rows(TRADE)?`<div class="half">${rows(HARD)?`<section class="wall"><h3>Hardware</h3><dl>${rows(HARD)}</dl></section>`:''}${rows(TRADE)?`<section class="wall"><h3>On sale</h3><dl>${rows(TRADE)}</dl></section>`:''}</div>`:''}${list('Inside the machine',hw)}`:''}
  <section class="stack"><div class="head"><div><h2>Notable games</h2><p>Chosen by how many languages have a Wikipedia article about them.</p></div><a class="btn" href="${to({sys})}">All ${l.filter(i=>i.sys.includes(sys)).length} in the archive</a></div><div class="grid">${known.map(i=>plate(i,i.date.slice(0,4),sys)).join('')}</div></section>
  ${own.length?`<section class="stack"><h2>From your library</h2><div class="row">${own.slice(0,30).map(i=>plate(i)).join('')}</div></section>`:''}
  ${era.length?`<section class="stack"><h2>From the same generation</h2><div class="hw">${era.map(o=>`<a href="#/hall/${o.sys}"><span class="pic">${hang('/museum/img/'+o.img,'<span class="wait"></span>')}</span><b>${esc(conName(o))}</b><span class="soft">${o.launch.slice(0,4)}</span></a>`).join('')}</div></section>`:''}
  ${x?sources(x):''}</div>`;
}

// ---------- full-screen gallery ----------
let at2=0;
function view(n){
  if(!wallNow.length)return;at2=(n+wallNow.length)%wallNow.length;const p=wallNow[at2],d=$('#show'),many=wallNow.length>1,f=d.contains(document.activeElement)&&document.activeElement.dataset.do+(document.activeElement.dataset.by||'');
  d.innerHTML=`<div class="screen">${p.clip?`<iframe src="https://www.youtube-nocookie.com/embed/${esc(p.clip)}?autoplay=1&rel=0" title="${esc(p.cap)}" allow="autoplay; encrypted-media; fullscreen; picture-in-picture" allowfullscreen referrerpolicy="strict-origin-when-cross-origin"></iframe>`:`<img src="${esc(p.src)}" alt="${esc(p.cap)}" class="${p.px?'px':''}">`}</div><div class="bar"><div><b>${esc(p.cap)}</b><span>${esc(p.by)}${p.page?` <button class="link" data-do="source" data-url="${esc(p.page)}">${p.clip?'Watch on YouTube':'Where it\'s from'}</button>`:''}</span></div>${many?`<span class="num">${at2+1} of ${wallNow.length}</span><button class="btn" data-do="step" data-by="-1">Previous</button><button class="btn" data-do="step" data-by="1">Next</button>`:''}<button class="btn" data-do="fill">${document.fullscreenElement?'Leave full screen':'Full screen'}</button><button class="btn go" data-do="leave">Close</button></div>`;
  const i=d.querySelector('img');if(i)i.onerror=async()=>{if(p.web&&(await fetch(p.src).catch(()=>0)).status==503)return void setTimeout(()=>{if(i.isConnected)i.src=p.src+'?again='+Date.now()},5000);if(!i.isConnected)return;bad.add(p.src);wallNow.splice(at2,1);wallNow.length?view(at2):leave()};
  if(!d.open)d.showModal();if(f)[...d.querySelectorAll('button')].find(b=>b.dataset.do+(b.dataset.by||'')==f)?.focus();
}
const leave=()=>{const d=$('#show');if(d.open)d.close()};
document.getElementById('show').addEventListener('close',e=>{e.target.innerHTML=''}); // a trailer stops with its window
const step=k=>view(at2+k);

// ---------- actions ----------
const here2=()=>{const r=route();return r.page=='hall'?'w:'+con(r.id)?.article:r.page=='exhibit'||r.page=='article'?shown():''};
const again=async o=>{const k=here2();if(loading)return;say('Fetching it again...');bad.clear();await load(k,{...o,...(route().page=='hall'?{hall:1}:{})})};
function picForm(p){
  pop(p?'Edit picture':'Add a picture',`<label class="f">What is it?<select name="kind">${Object.entries(PICKIND).map(k=>opt(k[0],k[1],p?.kind||'screenshot')).join('')}</select></label>${field('caption','Caption (optional)',p?.caption||'','maxlength="200"')}${p?'':'<p class="soft">You pick the file next. It gets the same adult-content check as your other pictures, on this PC, and is copied into the library. The original stays where it is.</p>'}`,p?'Save':'Choose a file',f=>{if(p)return api('editpic',{id:route().id,pic:p.id,...f});setTimeout(()=>choose('museum',f),60);return true});
}
const acts={
  source:b=>ask('help',{site:'source',url:b.dataset.url}),
  view:b=>{const i=b.dataset.src?wallNow.findIndex(p=>p.src==b.dataset.src):+b.dataset.n;view(i<0?0:i)},step:b=>step(+b.dataset.by),leave,
  fill:async()=>{try{document.fullscreenElement?await document.exitFullscreen():await document.documentElement.requestFullscreen()}catch{say('This window can\'t go full screen.')}if($('#show').open)view(at2)},
  jump:b=>{const e=document.getElementById(b.dataset.to);if(e){e.scrollIntoView({behavior:matchMedia('(prefers-reduced-motion:reduce)').matches?'auto':'smooth',block:'start'})}},
  slide:b=>$('.line').scrollBy({left:b.dataset.by*$('.line').clientWidth*.8,behavior:'smooth'}),
  day:b=>setDay(+b.dataset.by?plus(chosen(),+b.dataset.by):today()),
  cal:()=>{if(shut(true))return;calOpen=true;calOn=chosen();calAt=calOn.slice(0,7);draw(true);$(`[data-k="cd${calOn}"]`)?.focus({preventScroll:true});$('#cal')?.scrollIntoView({block:'nearest'})},
  calgo:b=>{const k=plusMonths(calOn,+b.dataset.by);if(!inRange(k))return;calOn=k;calAt=k.slice(0,7);recal('calgo'+b.dataset.by)},
  calday:b=>setDay(b.dataset.day,true),caltoday:()=>setDay(today(),true),
  calleap:()=>{let y=+calAt.slice(0,4);while(!isLeap(y))y--;setDay(y+'-02-29',true)},
  wipe:()=>{limit=120;history.replaceState(null,'','#/archive');at=location.hash;draw(true)},
  lookup:()=>again({go:true}),retry:()=>again(),refresh:()=>again({again:true}),
  fixpage:()=>{const g=byId(route().id);pop('Which article is this game\'s?',field('url','Address of its English Wikipedia article',g.wiki||'','placeholder="https://en.wikipedia.org/wiki/..." inputmode="url"')+'<p class="soft">Leave it empty to forget the match and look again.</p>','Use it',async f=>{const r=await api('museumpage',{id:g.id,url:f.url});if(r){kept.delete(g.id);draw(true)}return r})},
  favfact:async b=>{const g=byId(route().id),s=kept.get(g.id).x.cards[+b.dataset.i].s,m=favOf(g,s.t),r=s.r.find(q=>q.url)||s.r[0];if(m)return api('dropmemo',{id:g.id,memo:m.id});if(await api('savememo',{id:g.id,kind:'fact',text:s.t,src:r?r.name+(r.year?', '+r.year:''):'Wikipedia',url:r?.url||g.wiki}))say('Saved to your corner.')},
  editmemo:b=>{const g=byId(route().id),m=g.memos.find(q=>q.id==b.dataset.id);pop('Edit',`<label class="f">What it says<textarea name="text" rows="6" maxlength="3000" required>${esc(m.text)}</textarea></label><label class="f">Kind<select name="kind">${['memory','discovery','note'].map(k=>opt(k,KIND[k],m.kind)).join('')}</select></label>`,'Save',f=>api('savememo',{id:g.id,memo:m.id,...f}))},
  dropmemo:b=>pop('Remove this?','<p>It can\'t be brought back.</p>','Remove',()=>api('dropmemo',{id:route().id,memo:b.dataset.id})),
  addpic:()=>picForm(),editpic:b=>picForm(byId(route().id).pics.find(p=>p.id==b.dataset.id)),
  droppic:b=>pop('Remove this picture?','<p>The library\'s copy is deleted. Your original file stays where it is.</p>','Remove',()=>api('droppic',{id:route().id,pic:b.dataset.id})),
};
document.addEventListener('submit',async e=>{
  const k=e.target.dataset.form;if(!k)return;e.preventDefault();
  if(k=='find'){const q=$('#aq').value.trim();if(route().page=='archive')refilter('q',q);else location.hash=to({q})||'#/archive'}
  if(k=='memo'){const id=route().id,t=$('#mtext'),text=t.value.trim();if(!text)return say('Write something first.');const d={kind:$('#mkind').value,text};delete drafts[id];t.blur();if(!await api('savememo',{id,...d})){drafts[id]=d;draw(true)}}
});
document.addEventListener('input',e=>{
  if(e.target.id=='mtext'||e.target.id=='mkind')drafts[route().id]={kind:$('#mkind').value,text:$('#mtext').value};
  if(e.target.id=='aq'&&route().page=='archive'){const f=params();if(e.target.value.trim())f.q=e.target.value.trim();else delete f.q;limit=120;history.replaceState(null,'',to(f));at=location.hash;$('#found').innerHTML=found(f);lookUp()}
});
document.addEventListener('change',e=>{const k=e.target.dataset?.a;if(k)refilter(k,e.target.type=='checkbox'?(e.target.checked?'1':''):e.target.value)});
document.addEventListener('change',e=>{
  const w=e.target.dataset?.cal;if(!w)return;const v=+e.target.value,k=w=='m'?plusMonths(calOn,v-calOn.slice(5,7)):plusMonths(calOn,(v-calOn.slice(0,4))*12);calOn=k;calAt=k.slice(0,7);recal('cal'+w);
});
const inCal=e=>e.target.closest?.('.today .head');
document.addEventListener('click',e=>{if(calOpen&&!inCal(e))shut()},true);
document.addEventListener('focusin',e=>{if(calOpen&&!inCal(e))shut()});
document.addEventListener('keydown',e=>{
  if(!calOpen||e.altKey||e.ctrlKey||e.metaKey)return;const k=e.target.dataset?.day,at=k&&toDate(k).getDate();
  const go=e.key=='Escape'?()=>shut(true):!e.target.closest?.('#cal')||e.target.tagName=='SELECT'?null:e.key=='PageUp'||e.key=='PageDown'?()=>look(plusMonths(calOn,(e.key=='PageUp'?-1:1)*(e.shiftKey?12:1))):!k?null:{ArrowLeft:()=>look(plus(k,-1)),ArrowRight:()=>look(plus(k,1)),ArrowUp:()=>look(plus(k,-7)),ArrowDown:()=>look(plus(k,7)),Home:()=>look(plus(k,1-at)),End:()=>look(plus(plusMonths(plus(k,1-at),1),-1))}[e.key];
  if(go){e.preventDefault();e.stopImmediatePropagation();go()}
},true);
document.addEventListener('keydown',e=>{if($('#show').open&&(e.key=='ArrowLeft'||e.key=='ArrowRight')){e.preventDefault();e.stopImmediatePropagation();step(e.key=='ArrowRight'?1:-1)}},true);
addEventListener('scroll',()=>lookUp(),{passive:true,capture:true});addEventListener('resize',()=>lookUp());
addEventListener('hashchange',()=>{bad.clear();calOpen=false;const r=route();if((r.page=='exhibit'||r.page=='article')&&kept.get(shown())?.state=='ok')visit(shown())});

/// The box of a game that isn't in the library: the hall's cover when it has one, a plain card until then.
const box=(a,title,sys)=>{needHall();const i=hall?.games.find(g=>a.includes(g.article.toLowerCase()));if(i?.sys.includes(sys))return face2(i,sys);const u='/museum/cover/'+i?.cover,e={title,date:''};return i?.cover?hang(u,blank(e,sys,true),'boxed'):blank(e,sys)};
return{hang,artOf,box,show:(l,n)=>{wallNow=l;view(n)},shut:()=>shut(true),pages:{museum,archive,hall:hallPage,exhibit,article},acts,mine,step,after:()=>lookUp(),parse,
  title:()=>{const r=route();return r.page=='hall'?con(r.id)?conName(con(r.id)):'Museum':r.page=='exhibit'?(byId(r.id)?.title||'Game')+', in the museum':r.page=='article'?bare(decodeURIComponent(r.id)):r.page=='archive'?'Archive':'Museum'}};
})();
