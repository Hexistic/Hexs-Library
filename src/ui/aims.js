'use strict';
// Goals people set themselves for a game: on the game's page, on a page of their own and on the profile.
// In the code they are "aims", because "goals" are the achievements.
const AIMS=(()=>{
const IDEAS=[['story','Finish the main story'],['side','Complete all side missions'],['collect','Collect all collectibles'],['achieve','Complete all achievements'],['milestone','Reach a specific milestone'],['difficulty','Finish the game at a chosen difficulty']];
const date=iso=>new Date(iso).toLocaleDateString(undefined,{day:'numeric',month:'long',year:'numeric'});
let show='open';
const of=g=>g.aims||[],open=g=>of(g).filter(a=>!a.done),done=g=>of(g).filter(a=>a.done).sort((a,b)=>b.done.localeCompare(a.done));
const all=()=>visible().flatMap(g=>of(g).map(a=>({g,a})));
const game=b=>byId(b.dataset.game),find=b=>of(game(b)||{}).find(a=>a.id==b.dataset.id);

const bar=(a,g)=>{const u=a.unit?' '+esc(a.unit):'';return`<div class="far"><span class="meter" role="progressbar" aria-label="${esc(a.text)}" aria-valuemin="0" aria-valuemax="${a.want}" aria-valuenow="${a.have}"><i style="--v:${a.have/a.want*100}%"></i></span><span class="steps">${a.done||!g?'':`<button data-do="aimstep" data-game="${g.id}" data-id="${a.id}" data-by="-1" data-k="am${a.id}" aria-label="One less" ${a.have?'':'disabled'}>&minus;</button>`}<span class="num">${a.have.toLocaleString()} of ${a.want.toLocaleString()}${u}</span>${a.done||!g?'':`<button data-do="aimstep" data-game="${g.id}" data-id="${a.id}" data-by="1" data-k="ap${a.id}" aria-label="One more">+</button>`}</span></div>`};
const item=(g,a,where)=>`<li class="aim${a.done?' got':''}"><button class="tick" role="checkbox" aria-checked="${!!a.done}" data-do="aimdone" data-game="${g.id}" data-id="${a.id}" data-k="ad${a.id}" aria-label="${esc(a.text)}" title="${a.done?'Not completed after all':'Mark as completed'}"><svg viewBox="0 0 14 14" aria-hidden="true"><path d="M2 7.500l3.500 3.500L12 3.500"/></svg></button>
  <div><b>${esc(a.text)}</b>${where?` <a class="soft where" href="#/game/${g.id}">${esc(g.title)}</a>`:''}${a.want?bar(a,g):''}<p class="soft">Set ${date(a.made)}${a.done?`. Completed ${date(a.done)}`:''}</p></div>
  <span class="set"><button class="link" data-do="aimedit" data-game="${g.id}" data-id="${a.id}" data-k="ae${a.id}" aria-label="Edit: ${esc(a.text)}">Edit</button><button class="link" data-do="aimdrop" data-game="${g.id}" data-id="${a.id}" aria-label="Delete: ${esc(a.text)}">Delete</button></span></li>`;
const list=(l,where)=>`<ul class="aims">${l.map(x=>item(x.g,x.a,where)).join('')}</ul>`;

function panel(g){
  const o=open(g),d=done(g),left=IDEAS.filter(([k])=>k=='milestone'||!of(g).some(a=>a.kind==k)),wrap=l=>l.map(a=>({g,a}));
  return`<section class="panel stack" id="aims"><div class="head"><h2>Goals${of(g).length?` <span class="soft num">${d.length} of ${of(g).length} completed</span>`:''}</h2><button class="btn" data-do="aimnew" data-game="${g.id}" data-k="aimnew">Add a goal</button></div>
  ${o.length?list(wrap(o)):`<p class="soft">${d.length?'Everything you set out to do here is done.':'Set yourself something to aim for in this game.'}</p>`}
  ${left.length?`<div class="chips" role="group" aria-label="Suggested goals">${left.map(([k,t])=>`<button class="chip" data-do="aimnew" data-game="${g.id}" data-kind="${k}" data-k="ai${k}">${t}</button>`).join('')}</div>`:''}
  ${d.some(a=>a.kind=='story')&&!isDone(g)?`<p class="hint">You finished the main story. <button class="link" data-do="aimgame" data-game="${g.id}">Mark the game completed too</button></p>`:''}
  ${d.length?`<h3>Completed goals</h3>${list(wrap(d))}`:''}</section>`;
}

function page(){
  const l=all(),n=l.filter(x=>x.a.done).length,fits=l.filter(x=>show=='all'||(show=='done')==!!x.a.done).sort((a,b)=>show=='done'?b.a.done.localeCompare(a.a.done):T(a.g,b.g)||a.a.made.localeCompare(b.a.made)),by=new Map();
  for(const x of fits)by.has(x.g)?by.get(x.g).push(x):by.set(x.g,[x]);
  return`<div class="head"><div><h1>Goals</h1><p>What you've set out to do${S.look.name&&!sample?', '+esc(S.look.name):''}. Add goals on a game's own page.</p></div>${l.length?seg('aims',show,[['open','Active'],['done','Completed'],['all','All']]):''}</div>
  ${l.length?`<section class="panel tally"><b class="num">${n} of ${l.length}</b><div><span>completed</span><span class="meter" role="progressbar" aria-label="Goals completed" aria-valuemin="0" aria-valuemax="${l.length}" aria-valuenow="${n}"><i style="--v:${n/l.length*100}%"></i></span></div><span class="num">${pct(n,l.length)}%</span></section>
  ${by.size?`<div class="stack">${[...by].map(([g,x])=>`<section class="panel aimgame"><a class="pic" href="#/game/${g.id}" tabindex="-1" aria-hidden="true">${cover(g)}</a><div class="stack"><div><h2><a href="#/game/${g.id}">${esc(g.title)}</a></h2><p class="soft">${esc(sysOf(g)[0])}</p></div>${list(x)}</div></section>`).join('')}</div>`:`<p class="soft">${show=='done'?'None completed yet.':'No active goals. Everything you set out to do is done.'}</p>`}`
  :`<section class="empty"><h2>No goals yet</h2><p>Open a game and choose Add a goal: finish the story, find every star, or anything you make up.</p><a class="btn go" href="#/library">Choose a game</a></section>`}`;
}

function form(g,a,kind){
  const k=a?.kind||kind||'own',idea=IDEAS.find(x=>x[0]==k)?.[1]||'',own=k=='milestone'||k=='own'||k=='difficulty';
  pop(a?'Edit goal':'New goal for '+g.title,`${field('text','Goal',a?a.text:own?'':idea,`required maxlength="160" placeholder="${k=='milestone'?'Reach world 5, get 50,000 points...':k=='difficulty'?'Finish the game on Hard':'What do you want to do?'}"`)}
  ${k=='difficulty'&&!a?`<div class="chips" role="group" aria-label="Difficulty">${['Easy','Normal','Hard','the hardest difficulty'].map(x=>`<button type="button" class="chip" data-do="aimhard" data-t="Finish the game on ${x}">${x[0].toUpperCase()+x.slice(1)}</button>`).join('')}</div>`:''}
  <div class="trio">${field('want','How many? (optional)',a?.want||'','type="number" min="0" max="1000000" inputmode="numeric" placeholder="120"')}${field('have','So far',a?.want?a.have:'','type="number" min="0" max="1000000" inputmode="numeric" placeholder="0"')}${field('unit','Of what?',a?.unit||'','maxlength="30" placeholder="stars"')}</div>
  <p class="soft">With a number, you can count up to the goal and it completes itself. Without one, tick it off when it's done.</p>`,'Save',f=>api('aimsave',{game:g.id,id:a?.id||'',kind:k,text:f.text,want:f.want,have:f.have,unit:f.unit}));
}

return{pages:{goals:page},panel,open,done,all,list,bar,date,
  seg:(n,v)=>{if(n=='aims')show=v},
  acts:{
    aimnew:b=>{if(sample)return say('These are sample games. Connect an emulator to use your own.');form(game(b),null,b.dataset.kind)},aimedit:b=>form(game(b),find(b)),
    aimhard:b=>{b.form.text.value=b.dataset.t;b.form.text.focus()},
    aimdone:async b=>{const a=find(b),yes=!a.done;if(await api('aimset',{game:b.dataset.game,id:a.id,done:yes})&&yes)say('Goal completed: '+a.text)},
    aimstep:async b=>{const a=find(b),have=a.have+ +b.dataset.by,r=await api('aimset',{game:b.dataset.game,id:a.id,have});if(r&&have>=a.want)say('Goal completed: '+a.text)},
    aimdrop:b=>{const a=find(b),id=b.dataset.game;pop('Delete this goal?',`<p>“${esc(a.text)}” goes, with its progress. This can't be undone.</p>`,'Delete',()=>api('aimdrop',{game:id,id:a.id}))},
    aimgame:b=>api('game',{id:b.dataset.game,status:'done'}),
  }};
})();
