'use strict';
// Moving backgrounds: the built-in scenes, the person's own GIF and WebM files, and the page they are chosen on.
// Everything built in is drawn here, from nothing. One canvas sits behind the page; it draws at most 30 times a second at a modest size,
// gets lighter by itself on a slow PC, and stops while the window is hidden, a game is running or movement isn't wanted.
const SCENES=(()=>{
const TAU=Math.PI*2,{sin,cos,floor,abs,min,max,PI}=Math;
const dice=seed=>()=>{seed=seed+0x6D2B79F5|0;let t=Math.imul(seed^seed>>>15,1|seed);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const see=(h,a)=>h+floor(max(0,min(1,a))*255).toString(16).padStart(2,'0');
/// The same color, some way around the wheel.
function turn(h,deg){const [r,g,b]=rgb(h).map(v=>v/255),M=max(r,g,b),m=min(r,g,b),d=M-m,l=(M+m)/2;if(!d)return h;const s=d/(1-abs(2*l-1));let H=(M==r?(g-b)/d%6:M==g?(b-r)/d+2:(r-g)/d+4)*60+deg;const k=n=>(n+H/30+36)%12,a=s*min(l,1-l),f=n=>l-a*max(-1,min(k(n)-3,9-k(n),1));return hex([f(0),f(8),f(4)].map(v=>v*255))}
const sheet=(w,h)=>{const c=document.createElement('canvas');c.width=max(1,floor(w));c.height=max(1,floor(h));return c};
const down=(x,h,...stops)=>{const g=x.createLinearGradient(0,0,0,h);stops.forEach(([o,c])=>g.addColorStop(o,c));return g};
const ball=(x,cx,cy,r,c,a)=>{const g=x.createRadialGradient(cx,cy,0,cx,cy,r);g.addColorStop(0,see(c,a));g.addColorStop(1,see(c,0));x.fillStyle=g;x.fillRect(cx-r,cy-r,r*2,r*2)};
/// A soft dot, drawn once and stamped many times.
const dot=c=>{const s=sheet(32,32),x=s.getContext('2d');ball(x,16,16,16,c,1);return s};
/// Something as wide as the picture that joins up with itself, so it can slide by forever.
const slide=(x,pic,off,w,y=0)=>{const o=((off%w)+w)%w;x.drawImage(pic,-o,y);x.drawImage(pic,w-o,y)};
/// A line of hills that ends as high as it starts.
const ridge=(w,h,r,base,amp,rough,color)=>{const s=sheet(w,h),x=s.getContext('2d'),k=[1,2,3,5,8,13,21,34].map((f,i)=>[f,(i<3?1:rough)*amp/(1+i*.9),r()*TAU]);x.fillStyle=color;x.beginPath();x.moveTo(0,h);for(let i=0;i<=w+2;i+=2){let y=0;for(const[f,a,p]of k)y+=a*sin(TAU*f*i/w+p);x.lineTo(i,base*h-y*h)}x.lineTo(w,h);x.fill();return s};
const shape=(x,n,r)=>{x.beginPath();for(let i=0;i<n;i++){const a=TAU*i/n-PI/2;x[i?'lineTo':'moveTo'](cos(a)*r,sin(a)*r)}x.closePath()};

// size: how wide it is drawn at most. px: big square dots. make prepares what stays the same, draw paints one moment.
const ALL={
aurora:{t:'Slow aurora',g:'Colors',size:420,draw(x,w,h,t,s,c){x.fillStyle=c.page;x.fillRect(0,0,w,h);const l=max(w,h);[[0,.5,.35,.055,.28],[170,.28,.6,.041,.24],[-38,.74,.55,.048,.24],[205,.55,.85,.033,.2]].forEach(([d,cx,cy,v,a],i)=>ball(x,w*(cx+.3*sin(t*v*2+i*2)),h*(cy+.28*cos(t*v*2.600+i)),l*(.42+.07*sin(t*.1+i)),turn(c.accent,d),c.dark?a:a*.8))}},
tide:{t:'Color tide',g:'Colors',size:360,draw(x,w,h,t,s,c){const a=t*.07,l=Math.hypot(w,h)/2,g=x.createLinearGradient(w/2-cos(a)*l,h/2-sin(a)*l,w/2+cos(a)*l,h/2+sin(a)*l),k=.5+.14*sin(t*.11);g.addColorStop(0,mix(c.accent,c.page,c.dark?.34:.4));g.addColorStop(k,c.page);g.addColorStop(1,mix(turn(c.accent,60),c.page,.3));x.fillStyle=g;x.fillRect(0,0,w,h)}},
silk:{t:'Silk waves',g:'Patterns',size:900,draw(x,w,h,t,s,c){x.fillStyle=c.page;x.fillRect(0,0,w,h);const n=9;for(let i=0;i<n;i++){const y0=h*(.22+.78*i/n);x.fillStyle=see(mix(c.accent,c.page,.16+.05*i),.34);x.beginPath();x.moveTo(0,h);for(let k=0;k<=36;k++){const u=k/36;x.lineTo(u*w,y0+h*(.07*sin(u*5+t*.16+i*.7)+.045*sin(u*9-t*.11+i*1.300)))}x.lineTo(w,h);x.fill()}}},
threads:{t:'Woven threads',g:'Patterns',size:1100,draw(x,w,h,t,s,c){x.fillStyle=c.page;x.fillRect(0,0,w,h);x.lineWidth=max(1,w/900);for(let i=0;i<34;i++){x.strokeStyle=see(i%2?c.accent:turn(c.accent,40),.1+.2*(.5+.5*sin(i*.5+t*.2)));x.beginPath();for(let k=0;k<=30;k++){const u=k/30,y=h*(.5+.34*sin(u*3.200+t*.09+i*.055)*cos(u*2-t*.06+i*.09));x[k?'lineTo':'moveTo'](u*w,y)}x.stroke()}}},
motes:{t:'Floating dust',g:'Particles',size:900,make(w,h,c){const r=dice(7);return{l:Array.from({length:80},()=>[r(),r(),.3+r()*r()*2.600,r()*TAU,.4+r()]),d:dot(c.accent)}},draw(x,w,h,t,s,c){x.fillStyle=down(x,h,[0,mix(c.accent,c.page,.05)],[1,c.page]);x.fillRect(0,0,w,h);for(const[a,b,z,p,v]of s.l){const q=((b-t*.012*v)%1+1)%1,r=w*.006*z;x.globalAlpha=.55*sin(q*PI)*(.6+.4*sin(t*.7+p));x.drawImage(s.d,(a+.02*sin(t*.2*v+p))*w-r,q*h-r,r*2,r*2)}x.globalAlpha=1}},
stars:{t:'Star field',g:'Particles',size:1280,make(w,h,c){const r=dice(11),b=sheet(w,h),x=b.getContext('2d'),sky=c.dark?mix(c.page,'#060a1c',.45):'#0b1024';x.fillStyle=sky;x.fillRect(0,0,w,h);for(let i=0;i<7;i++)ball(x,r()*w,r()*h,w*(.16+r()*.22),i%2?c.accent:'#5b6cff',.1);return{b,l:Array.from({length:230},()=>{const z=r();return[r(),r(),.4+z*1.500,r()*TAU,.2+z*z]})}},draw(x,w,h,t,s){x.drawImage(s.b,0,0);x.fillStyle='#fff';const u=w/1000;for(const[a,b,z,p,v]of s.l){x.globalAlpha=(.35+.5*v)*(.72+.28*sin(t*(.6+v)+p));const r=z*u;x.fillRect(((a-t*.0035*v)%1+1)%1*w,b*h,r,r)}const k=t%19/1.100;if(k<1){const n=floor(t/19),q=dice(n),X=(.2+q()*.6)*w,Y=q()*.4*h,g=x.createLinearGradient(X+k*w*.24,Y+k*h*.2,X+k*w*.24-w*.07,Y+k*h*.2-h*.058);g.addColorStop(0,'#ffffff');g.addColorStop(1,'#ffffff00');x.globalAlpha=sin(k*PI);x.strokeStyle=g;x.lineWidth=1.600*u;x.beginPath();x.moveTo(X+k*w*.24,Y+k*h*.2);x.lineTo(X+k*w*.24-w*.07,Y+k*h*.2-h*.058);x.stroke()}x.globalAlpha=1}},
embers:{t:'Embers',g:'Particles',size:800,make(){const r=dice(5);return{l:Array.from({length:70},()=>[r(),r(),.5+r()*1.400,r()*TAU,.6+r()]),d:dot('#ffb45a')}},draw(x,w,h,t,s){x.fillStyle=down(x,h,[0,'#0c0807'],[.6,'#180b08'],[1,'#431508']);x.fillRect(0,0,w,h);ball(x,w*.5,h*1.100,w*(.5+.02*sin(t*1.300)),'#ff6a1f',.34);for(const[a,b,z,p,v]of s.l){const q=(b+t*.05*v)%1,r=w*.005*z*(1.200-q);x.globalAlpha=(1-q)*(.6+.4*sin(t*5*v+p));x.drawImage(s.d,(a+.05*sin(q*7+p))*w-r,(1.050-q)*h-r,r*2,r*2)}x.globalAlpha=1}},
valley:{t:'Misty mountains',g:'Landscapes',size:1100,make(w,h,c){const r=dice(23),far=c.dark?mix(c.accent,'#2a3350',.3):'#b9c6d8',near=c.dark?'#0a0e16':'#4d5b70';return{l:[.5,.6,.72,.86].map((b,i)=>ridge(w,h,r,b,.1-.012*i,.9,mix(near,far,(i+.4)/3.600))),m:ridge(w,h,r,.5,.03,.1,'#ffffff'),near,far}},draw(x,w,h,t,s,c){const top=c.dark?mix(c.page,'#101a33',.5):'#e9eef5';x.fillStyle=down(x,h,[0,top],[.75,mix(c.accent,s.far,.35)]);x.fillRect(0,0,w,h);ball(x,w*.7,h*.27,w*.17,'#fff3d8',.32);x.fillStyle='#fff6e3';x.globalAlpha=.85;x.beginPath();x.arc(w*.7,h*.27,w*.026,0,TAU);x.fill();s.l.forEach((p,i)=>{x.globalAlpha=1;slide(x,p,t*w*.0016*(i+1),w);x.globalAlpha=.07;slide(x,s.m,-t*w*.004*(i+1.500),w,h*(.12+.12*i)+h*.01*sin(t*.2+i))});x.globalAlpha=1}},
sea:{t:'Night sea',g:'Landscapes',size:1000,make(){const r=dice(31);return{l:Array.from({length:110},()=>[r(),r(),r()*TAU,.5+r()]),k:Array.from({length:70},()=>[r(),r()*.42,r()*TAU])}},draw(x,w,h,t,s,c){const z=h*.52,moon=mix('#fff2d0',c.accent,.72);x.fillStyle=down(x,h,[0,'#070c1f'],[.52,mix(c.accent,'#1d2a55',.22)],[.521,'#0c1734'],[1,'#050912']);x.fillRect(0,0,w,h);x.fillStyle='#fff';for(const[a,b,p]of s.k){x.globalAlpha=.3+.3*sin(t*.8+p);x.fillRect(a*w,b*h,w*.0016,w*.0016)}x.globalAlpha=1;ball(x,w*.62,h*.3,w*.2,moon,.35);x.fillStyle=moon;x.beginPath();x.arc(w*.62,h*.3,w*.036,0,TAU);x.fill();for(const[a,b,p,v]of s.l){const d=b*b,y=z+d*(h-z)+1,l=w*(.012+.07*d),near=1-min(1,abs((a-.5)*(.25+d*1.600))*1.300);x.globalAlpha=max(0,(.12+.5*near)*(.5+.5*sin(t*v*1.400+p)));x.fillStyle=near>.6?moon:'#4d6cb8';const X=near>.6?w*.62+(a-.5)*w*(.09+.3*d):a*w;x.fillRect(X+w*.006*sin(t*.5*v+p)-l/2,y,l,max(1,h*.0035*(.6+d*2)))}x.globalAlpha=1}},
rain:{t:'City in the rain',g:'Landscapes',size:1100,make(w,h,c){const r=dice(77),row=(b,tall,color,lit)=>{const s=sheet(w,h),x=s.getContext('2d');for(let X=0;X<w-w*.02;){const bw=min(w-X,w*(.035+r()*.05)),bh=h*(tall*(.45+r()*.55)),y=b*h-bh;x.fillStyle=color;x.fillRect(X,y,bw+1,h);const q=w*.0042;for(let i=X+q*1.500;i<X+bw-q*2;i+=q*2.300)for(let j=y+q*2;j<h;j+=q*3)if(r()<lit){x.fillStyle=see(r()<.75?'#ffcf7a':c.accent,.25+r()*.5);x.fillRect(i,j,q,q*1.400)}X+=bw+(r()<.3?w*.008:0)}return s};return{a:row(.92,.55,'#182038',.12),b:row(1,.46,'#0c1222',.2),d:Array.from({length:120},()=>[r(),r(),.6+r()*.8])}},draw(x,w,h,t,s,c){x.fillStyle=down(x,h,[0,'#0a0f20'],[.8,mix(c.accent,'#27304f',.25)]);x.fillRect(0,0,w,h);slide(x,s.a,t*w*.0012,w);x.fillStyle=see('#27304f',.35);x.fillRect(0,0,w,h);slide(x,s.b,t*w*.003,w);x.strokeStyle='#b9cdf5';x.globalAlpha=.2;x.lineWidth=max(1,w/1100);x.beginPath();for(const[a,b,v]of s.d){const y=((b+t*.9*v)%1)*1.100-.05,X=((a-y*.05)%1+1)%1*w;x.moveTo(X,y*h);x.lineTo(X-w*.003,y*h+h*.035*v)}x.stroke();x.globalAlpha=1}},
grid:{t:'Neon road',g:'Retro games',size:1100,draw(x,w,h,t,s,c){const z=h*.56,hot=c.accent,cool=turn(c.accent,170);x.fillStyle=down(x,h,[0,'#0a0618'],[.56,mix(hot,'#200a38',.32)],[.561,'#0b0618'],[1,'#05030c']);x.fillRect(0,0,w,h);const r=h*.2,g=x.createLinearGradient(0,z-r*1.700,0,z);g.addColorStop(0,'#ffe27a');g.addColorStop(1,hot);x.save();x.beginPath();x.rect(0,0,w,z);x.clip();x.fillStyle=g;x.beginPath();x.arc(w/2,z-r*.6,r,0,TAU);x.fill();x.fillStyle=mix(hot,'#200a38',.3);for(let i=0;i<6;i++){const y=z-r*.05-((i+t*.12)%6)*r*.17;x.fillRect(w/2-r,y,r*2,r*.075*(1-((i+t*.12)%6)/7))}x.restore();x.strokeStyle=see(cool,.75);x.lineWidth=max(1,w/800);x.beginPath();for(let i=-16;i<=16;i++){x.moveTo(w/2+i*w*.022,z);x.lineTo(w/2+i*w*.24,h)}for(let i=0;i<15;i++){const k=((i+t*.5)%15)/15,y=z+(h-z)*k*k*k;x.moveTo(0,y);x.lineTo(w,y)}x.stroke()}},
pixels:{t:'Pixel meadow',g:'Retro games',px:1,size:256,make(w,h){const r=dice(3),cloud=()=>{const s=sheet(46,16),x=s.getContext('2d');x.fillStyle='#fff';let X=4;for(let i=0;i<5;i++){const a=8+floor(r()*6),b=5+floor(r()*8);x.fillRect(X,15-b,a,b);X+=a-3}x.fillStyle='#cfe4f7';x.fillRect(5,14,X-5,2);return s},hills=(n,a,color,edge)=>{const s=sheet(w,h),x=s.getContext('2d'),p=r()*TAU;for(let i=0;i<w;i++){const y=floor(h*n-h*a*(sin(TAU*2*i/w+p)+.5*sin(TAU*5*i/w)));x.fillStyle=color;x.fillRect(i,y,1,h);x.fillStyle=edge;x.fillRect(i,y,1,2)}return s};return{c:Array.from({length:6},(_,i)=>[cloud(),r(),.08+r()*.34,.6+r()]),a:hills(.74,.06,'#4c9a63','#6dbb78'),b:hills(.86,.045,'#2f7a4c','#58a85e')}},draw(x,w,h,t,s){['#5aa9e6','#6fb7ea','#88c6ee','#a5d6f2','#c4e6f5'].forEach((c,i)=>{x.fillStyle=c;x.fillRect(0,floor(h*.16*i),w,h)});for(const[p,a,b,v]of s.c)x.drawImage(p,floor(((a*(w+50)-t*2.200*v)%(w+50)+w+50)%(w+50))-48,floor(b*h));slide(x,s.a,floor(t*2),w);slide(x,s.b,floor(t*5),w)}},
hexes:{t:'Hexagon shelves',g:'Shapes',size:1100,draw(x,w,h,t,s,c){x.fillStyle=c.page;x.fillRect(0,0,w,h);const r=w/26,a=r*1.732,b=r*1.500,p=new Path2D;for(let i=0;i<6;i++){const q=TAU*i/6-PI/2;p[i?'lineTo':'moveTo'](cos(q)*r*.93,sin(q)*r*.93)}p.closePath();x.fillStyle=c.accent;for(let j=-1;j*b<h+r;j++)for(let i=-1;i*a<w+a;i++){const v=sin(i*.55+t*.24)+sin(j*.7-t*.19)+sin((i+j)*.35+t*.13);x.globalAlpha=max(.018,.03+.045*v+max(0,v-2)*.18);x.save();x.translate(i*a+(j&1?a/2:0),j*b);x.fill(p);x.restore()}x.globalAlpha=1}},
drift:{t:'Drifting shapes',g:'Shapes',size:1100,make(){const r=dice(19);return Array.from({length:26},(_,i)=>[r(),r(),.02+r()*r()*.09,3+floor(r()*4),r()*TAU,(r()-.5)*.24,.3+r(),i%3])},draw(x,w,h,t,s,c){x.fillStyle=down(x,h,[0,c.page],[1,mix(c.accent,c.page,.12)]);x.fillRect(0,0,w,h);x.lineWidth=max(1.500,w/520);const col=[c.accent,turn(c.accent,35),turn(c.accent,-35)];for(const[a,b,z,n,p,v,u,k]of s){x.save();x.translate((((a+t*.004*u)%1.200)-.1)*w,(((b+1.200-t*.003*u%1.200)%1.200)-.1)*h);x.rotate(p+t*v);shape(x,n,z*w);x.globalAlpha=.16;x.fillStyle=col[k];x.fill();x.globalAlpha=.42;x.strokeStyle=col[k];x.stroke();x.restore()}x.globalAlpha=1}},
redblocks:{t:'Red cartridge',g:'Inspired by consoles',by:'Nintendo-inspired',size:1000,draw(x,w,h,t){x.fillStyle=down(x,h,[0,'#d4121f'],[1,'#8f0a16']);x.fillRect(0,0,w,h);const k=w/9,o=t*.018*w;x.save();x.translate(w/2,h/2);x.rotate(-.22);const n=7,ox=o%(k*2);for(let j=-n;j<=n;j++)for(let i=-n-2;i<=n;i++){const X=i*k+ox*(j&1?-1:1)+(j&1?k:0),Y=j*k;x.globalAlpha=.1+.045*sin(t*.4+i+j*2);x.fillStyle='#fff';if((i+j)&1){const a=k*.13;x.beginPath();x.roundRect(X-a*3,Y-a,a*6,a*2,a*.35);x.roundRect(X-a,Y-a*3,a*2,a*6,a*.35);x.fill()}else{const a=k*.15;x.beginPath();x.arc(X+a*1.300,Y-a*.6,a,0,TAU);x.arc(X-a*1.300,Y+a*.6,a,0,TAU);x.fill()}}x.restore();x.globalAlpha=1}},
blueshapes:{t:'Blue ribbons',g:'Inspired by consoles',by:'PlayStation-inspired',size:1000,make(){const r=dice(41);return Array.from({length:22},(_,i)=>[r(),r(),.012+r()*.022,i%4,r()*TAU,.4+r()])},draw(x,w,h,t,s){x.fillStyle=down(x,h,[0,'#04102e'],[.6,'#0a2f86'],[1,'#03143f']);x.fillRect(0,0,w,h);for(let i=0;i<5;i++){x.fillStyle=see('#6fb2ff',.075);x.beginPath();for(let k=0;k<=34;k++){const u=k/34;x[k?'lineTo':'moveTo'](u*w,h*(.56+.11*sin(u*4+t*.17+i*.5)+.05*sin(u*8-t*.12+i)))}for(let k=34;k>=0;k--){const u=k/34;x.lineTo(u*w,h*(.62+.12*sin(u*4.300+t*.15+i*.6+.4)+.05*sin(u*7-t*.1+i)))}x.fill()}x.lineWidth=max(1.500,w/420);x.lineJoin='round';for(const[a,b,z,k,p,v]of s){x.save();x.translate((a+.02*sin(t*.12*v+p))*w,(((b-t*.008*v)%1.100+1.100)%1.100-.05)*h);x.rotate(.3*sin(t*.2*v+p));x.globalAlpha=.18+.2*(.5+.5*sin(t*.5*v+p));x.strokeStyle=['#6ff0c8','#ff8a9c','#9ab8ff','#f2a5e6'][k];const r=z*w;x.beginPath();if(k==0)shape(x,3,r*1.150);else if(k==1)x.arc(0,0,r,0,TAU);else if(k==2){x.moveTo(-r*.8,-r*.8);x.lineTo(r*.8,r*.8);x.moveTo(r*.8,-r*.8);x.lineTo(-r*.8,r*.8)}else x.rect(-r*.85,-r*.85,r*1.700,r*1.700);x.stroke();x.restore()}x.globalAlpha=1}},
greenglow:{t:'Green core',g:'Inspired by consoles',by:'Xbox-inspired',size:900,make(){const r=dice(53);return{l:Array.from({length:60},()=>[r()*TAU,.14+r()*.4,.1+r()*.25,.5+r()*1.400,r()*TAU]),d:dot('#b6ff5c')}},draw(x,w,h,t,s){x.fillStyle=down(x,h,[0,'#060a06'],[1,'#0c1a0a']);x.fillRect(0,0,w,h);const X=w*.5,Y=h*.5;ball(x,X,Y,w*(.42+.02*sin(t*.5)),'#4fbf1f',.3);ball(x,X,Y,w*.12,'#d8ff9a',.34+.08*sin(t*.9));x.strokeStyle='#8ee63f';for(let i=0;i<5;i++){const k=(i/5+t*.025)%1;x.globalAlpha=.34*sin(k*PI);x.lineWidth=w*.0022*(1+k*3);x.beginPath();x.ellipse(X,Y,w*(.06+k*.52),w*(.06+k*.52)*(.9+.06*sin(t*.2+i)),t*.05+i,0,TAU*.82);x.stroke()}for(const[a,r,v,z,p]of s.l){const q=a+t*v*.3,R=w*.005*z;x.globalAlpha=.4+.35*sin(t*v*4+p);x.drawImage(s.d,X+cos(q)*r*w-R,Y+sin(q)*r*w*.62-R,R*2,R*2)}x.globalAlpha=1}},
arcade:{t:'Night at the arcade',g:'Inspired by consoles',by:'Arcade-inspired',px:1,size:320,make(w,h){const r=dice(1981),bugs=Array.from({length:4},(_,n)=>[0,1].map(f=>{const s=sheet(11,8),x=s.getContext('2d'),q=dice(90+n*7);x.fillStyle=['#5cf2d6','#ff5fa8','#ffd84a','#8f7bff'][n];for(let j=0;j<8;j++)for(let i=0;i<6;i++){const on=j>1&&j<6?q()<.74:q()<.4;if(j==3&&i==3)continue;if(j>5?(on!==!!f&&i>0):on){x.fillRect(i,j,1,1);x.fillRect(10-i,j,1,1)}}return s}));return{bugs,k:Array.from({length:60},()=>[r(),r(),floor(r()*4)])}},draw(x,w,h,t,s){x.fillStyle='#07060f';x.fillRect(0,0,w,h);for(const[a,b,k]of s.k){x.fillStyle=['#3a3560','#5a4a90','#274a6a','#6a2f5a'][k];x.fillRect(floor(a*w),floor((b*h+t*(3+k*3))%h),1,1)}const step=floor(t*1.200),way=step%24,ox=way<12?way:24-way,f=step&1;x.globalAlpha=.4;for(let j=0;j<4;j++)for(let i=0;i*30<w-24;i++)x.drawImage(s.bugs[j][f],6+i*30+ox-3,floor(h*.1)+j*17);x.globalAlpha=1;const y=h-14;x.fillStyle='#5cf2d6';const X=floor(w/2+w*.38*sin(t*.23));x.fillRect(X-6,y,13,4);x.fillRect(X-1,y-3,3,3);const b=t*1.100%1;x.fillStyle='#fff';x.fillRect(X,floor(y-5-b*h*.42),1,5);for(let i=0;i<w;i+=8){x.fillStyle=(floor(i/8)+floor(t*3))%3?'#3a2a10':'#ffd84a';x.fillRect(i,1,3,3);x.fillRect(i,h-4,3,3)}x.fillStyle='#00000040';for(let j=0;j<h;j+=2)x.fillRect(0,j,w,1)}},
};
const ids=Object.keys(ALL),known=k=>!!ALL[k]||k.startsWith('mine:')&&S.look.scene.files.some(f=>'mine:'+f.id==k);
const fileOf=k=>k.startsWith('mine:')?S.look.scene.files.find(f=>'mine:'+f.id==k):null;
const name=k=>k=='none'?'Plain color':ALL[k]?.t||fileOf(k)?.name||(S.look.bgOn&&bgUrl(S.look)?'Your picture':'Plain color');

// ---------- the layer behind the page ----------
let trial=null;                       // choices that are being tried and not kept yet
let run=null,frame=0;                 // run: what is on now
const less=matchMedia('(prefers-reduced-motion:reduce)');
const cfg=()=>trial||look().scene;
/// Which one belongs behind the page that is open: a console's own on its pages, otherwise the usual one.
function kindNow(){if(HAND.bare()||BIG.bare())return''; const s=cfg(),r=route(),sys=trial?.see??(r.page=='library'?F.sys:r.page=='game'?byId(r.id)?.sys:r.page=='hand'?HAND.sys():r.page=='big'?BIG.sys():''),k=sys&&s.bySys[sys]||s.kind;return k=='none'||!k||known(k)?k:''}
const moving=()=>{const m=cfg().motion;return m!='off'&&!(less.matches&&m!='on')&&!S.look.scene.calm&&!(HAND.on()&&HAND.plain())&&!(BIG.on()&&BIG.calm())};
/// Whether it may move at this moment.
const awake=()=>!document.hidden&&!S?.playing.length&&!$('#show')?.open;

function stop(){if(!run)return;cancelAnimationFrame(frame);frame=0;run.dead=true;if(run.video){run.video.pause();run.video.removeAttribute('src');run.video.load()}run.gif?.close();run=null;$('#scene').replaceChildren()}
/// Called with every change of page or look. Starts, changes or puts away the layer. True when there is one.
function sync(l,c){
  const e=$('#scene'),k=kindNow(),s=cfg();document.documentElement.toggleAttribute('data-calm',!!S.look.scene.calm);
  if(!k||k=='none'){if(run)stop();e.hidden=true;return k=='none'?'none':''}
  const small=HAND.on(),key=[k,ALL[k]?[c.page,c.accent].join():'',small].join('|');
  if(!run||run.key!=key){stop();e.hidden=false;run={key,k,c,at:0,last:0,cost:0,seen:0,scale:small?.6:1,fps:small?20:30,bad:0,looks:[]};open(run)}
  run.s=s;run.l=l;run.c=c;fit();
  e.style.opacity=s.opacity/100;
  if(run.video){run.video.playbackRate=max(.1,min(3,s.speed/100));run.video.style.objectPosition=`${s.x}% ${s.y}%`;run.video.style.filter=s.blur?`blur(${s.blur}px)`:''}
  shade();if(!moving())hold();else wake();
  return k;
}
/// The picture is a little larger than the window, so that it can be placed.
function fit(){
  const r=run;if(!r||!r.can)return;const s=r.s||cfg(),def=ALL[r.k],W=innerWidth*1.160,H=innerHeight*1.160;
  const want=def?def.px?def.size:min(def.size,W):min(1280,W,r.file?.w||1280),w=max(160,floor(want*(def?.px?1:r.scale)*(s.blur&&!def?.px?1/(1+s.blur/12):1))),h=max(90,floor(w*H/W));
  r.can.style.cssText=`left:${-16*s.x/100}%;top:${-16*s.y/100}%;width:116%;height:116%${def?.px?';image-rendering:pixelated':''}${s.blur&&def?.px?`;filter:blur(${s.blur}px)`:''}`;
  if(r.can.width!=w||r.can.height!=h){r.can.width=w;r.can.height=h;r.state=null;r.fresh=true}
}
function open(r){
  const e=$('#scene'),def=ALL[r.k];
  if(def){r.can=document.createElement('canvas');e.replaceChildren(r.can);r.x=r.can.getContext('2d');return}
  const f=r.file=fileOf(r.k),u='/look/move/'+f.id,still=()=>{const i=new Image();i.alt='';i.className='sc-still';i.src=u+'/still';return i};
  const pic=still();r.pic=pic;e.replaceChildren(pic);pic.onload=()=>{if(!r.dead)shade()}; // shown until the rest is ready, and for good where it can't be played
  if(f.type=='webm'){
    const v=document.createElement('video');Object.assign(v,{muted:true,loop:true,playsInline:true,preload:'auto',disablePictureInPicture:true});
    v.oncanplay=()=>{if(r.dead||r.video)return;r.video=v;e.append(v);sync(r.l,r.c)};v.onerror=()=>{r.broken=true};v.src=u;
  }else if(window.ImageDecoder)openGif(r,u);
}
/// A GIF is unpacked one picture at a time, so that it can go slower or faster, stand still, and never fills the memory.
async function openGif(r,u){
  try{
    const res=await fetch(u),d=new ImageDecoder({data:await res.arrayBuffer(),type:'image/gif'});await d.tracks.ready;await d.completed;const n=d.tracks.selectedTrack.frameCount;
    if(r.dead)return d.close();r.gif=d;r.n=n;r.i=0;r.can=document.createElement('canvas');r.x=r.can.getContext('2d');fit();await gifNext(r);if(r.dead)return;$('#scene').append(r.can);if(moving())wake();
  }catch{r.broken=true}
}
async function gifNext(r){
  if(r.busy||r.dead)return;r.busy=true;
  try{const {image}=await r.gif.decode({frameIndex:r.i});if(!r.dead)paint(r,image,image.displayWidth,image.displayHeight);r.wait=max(20,(image.duration||1e5)/1000);image.close();r.i=(r.i+1)%r.n}catch{r.broken=true}
  r.busy=false;
}
/// Fills the canvas with a picture, cut to its shape, as soft as was asked for.
function paint(r,src,w,h){const W=r.can.width,H=r.can.height,k=max(W/w,H/h),s=r.s||cfg(),b=s.blur*W/(innerWidth*1.160);r.x.filter=b>.3?`blur(${b.toFixed(1)}px)`:'none';r.x.drawImage(src,(W-w*k)*s.x/100,(H-h*k)*s.y/100,w*k,h*k)}
let soft=null;
function drawNow(r){
  const d=ALL[r.k],s=r.s||cfg(),w=r.can.width,h=r.can.height;if(!r.state)r.state=d.make?d.make(w,h,r.c):{};
  if(s.blur&&!d.px){ // drawn aside, then laid down softly: far cheaper than softening the whole window
    soft??=sheet(1,1);if(soft.width!=w||soft.height!=h){soft.width=w;soft.height=h}
    d.draw(soft.getContext('2d'),w,h,r.at,r.state,r.c);const b=s.blur*w/(innerWidth*1.160);r.x.filter=`blur(${max(.3,b).toFixed(1)}px)`;const p=b*2;r.x.drawImage(soft,-p,-p,w+p*2,h+p*2);r.x.filter='none';
  }else d.draw(r.x,w,h,r.at,r.state,r.c);
}
/// One moment, without going on.
function hold(){const r=run;if(!r)return;cancelAnimationFrame(frame);frame=0;if(r.video)r.video.pause();if(ALL[r.k]){if(!r.at)r.at=8;drawNow(r)}else if(r.gif&&r.fresh){r.fresh=false;gifNext(r)}}
function wake(){
  const r=run;if(!r)return;if(!moving()||!awake())return hold();
  if(r.video){if(r.video.paused)r.video.play().catch(()=>{});return}
  if(ALL[r.k]&&(!r.at||r.fresh)){r.at=r.at||8;r.fresh=false;drawNow(r)}
  if(!frame){r.last=0;frame=requestAnimationFrame(step)}
}
function step(now){
  frame=0;const r=run;if(!r||r.dead)return;if(!moving()||!awake())return hold();frame=requestAnimationFrame(step);
  const fps=document.hasFocus()?r.fps:min(10,r.fps),gap=now-(r.last||now-1000/fps);
  if(r.gif){if(gap<r.wait/(r.s.speed/100))return;r.last=now;gifNext(r);return}
  if(!r.can||!ALL[r.k]||gap<1000/fps-4)return;
  r.at+=min(.1,gap/1000)*r.s.speed/100;r.last=now;const t=performance.now();drawNow(r);
  // Drawing that takes too long, or a window that can't keep up, makes it lighter: smaller first, then less often.
  r.cost+=performance.now()-t;r.late=(r.late||0)+(gap>1000/fps+24?1:0);
  if(++r.seen==60){const slow=r.cost/60>9||r.late>24;r.cost=r.seen=r.late=0;if(document.hasFocus()&&slow&&++r.bad>1){r.bad=0;if(r.scale>.5&&!ALL[r.k].px){r.scale*=.75;fit()}else if(r.fps>12)r.fps=max(12,r.fps-8)}else if(!slow)r.bad=0}
}
const check=()=>{if(run)awake()&&moving()?wake():hold()};
document.addEventListener('visibilitychange',check);less.addEventListener('change',()=>S&&check());
addEventListener('resize',()=>{if(run){fit();check()}});
setInterval(()=>{if(run){check();if(awake()&&moving()&&(run.video||run.gif))shade()}},2500); // notices games that start and end, and keeps the words readable as a film goes on

/// Lays just enough of the page's color over it for the words to stay readable, going by its lightest or darkest moments.
const tiny=sheet(40,24),tx=tiny.getContext('2d',{willReadFrequently:true});
function shade(){
  const r=run;if(!r)return;const c=r.c,key=[r.key,r.s.opacity,c.page,c.soft].join();
  if(ALL[r.k]){if(r.shadeFor==key)return;const d=ALL[r.k],w=d.px?d.size:240,h=floor(w*.6),s=sheet(w,h),x=s.getContext('2d'),st=d.make?d.make(w,h,c):{};r.looks=[];for(const t of[0,7,23]){d.draw(x,w,h,t,st,c);tx.drawImage(s,0,0,40,24);r.looks.push(tx.getImageData(0,0,40,24).data)}}
  else{try{const src=r.video&&r.video.readyState>1?r.video:r.gif&&r.can.width?r.can:r.pic;if(src==r.pic&&!r.pic.complete){$('#veil').style.background=c.page+'cc';return}tx.drawImage(src,0,0,40,24);r.looks.push(tx.getImageData(0,0,40,24).data);if(r.looks.length>8)r.looks.splice(1,1)}catch{return}}
  r.shadeFor=key;$('#veil').style.background=c.page+floor(max(...r.looks.map(p=>veil(p,1,r.s.opacity/100,c.page,c.soft)))*255).toString(16).padStart(2,'0');
}

// ---------- small pictures of them ----------
let over=null;
function thumb(e,t=8){const d=ALL[e.dataset.scene],x=e.getContext('2d'),l=S.look,c={page:l.bgColor,accent:l.accent,dark:lum(l.bgColor)<.18,soft:'#888888'};if(!d)return;e._s??=d.make?d.make(e.width,e.height,c):{};d.draw(x,e.width,e.height,t,e._s,c)}
const near=new IntersectionObserver(l=>{for(const i of l)if(i.isIntersecting){near.unobserve(i.target);thumb(i.target)}},{rootMargin:'200px'});
function liven(e){const c=e?.querySelector('canvas');if(over?.c==c)return;if(over){cancelAnimationFrame(over.f);over=null}if(!c||less.matches||S.look.scene.calm)return;const me=over={c,t:8,last:0};const go=n=>{if(over!=me||!c.isConnected)return;me.f=requestAnimationFrame(go);if(n-me.last<33)return;me.t+=me.last?min(.1,(n-me.last)/1000):0;me.last=n;thumb(c,me.t)};go(0)}
for(const ev of['pointerover','focusin'])document.addEventListener(ev,e=>{if(S&&route().page=='backgrounds')liven(e.target.closest?.('.sc-card'))});

// ---------- the page ----------
const keep=()=>{const s=S.look.scene;return{kind:s.kind,speed:s.speed,opacity:s.opacity,blur:s.blur,x:s.x,y:s.y,motion:s.motion,bySys:{...s.bySys},bgOn:S.look.bgOn}};
const same=()=>JSON.stringify({...trial,see:0})==JSON.stringify({...keep(),see:0});
function change(x){trial={...(trial||keep()),...x};if(!('see'in x))delete trial.see;if(same())trial=null;draw(true)}
const picked=k=>{const c=cfg(),cur=c.kind||((trial?trial.bgOn:S.look.bgOn)&&bgUrl(S.look)?'picture':'');return cur==k};
const FAMILY={redblocks:['nes','snes','n64','gc','wii','wiiu','gb','gbc','gba','nds','3ds','vb'],blueshapes:['ps1','ps2','psp'],arcade:['arcade'],grid:['md','sms','gg','saturn','dc','sg1000'],pixels:['a26','a78','zx','cpc','c64','msx']};
function page(){
  const s=cfg(),l=S.look,has=bgUrl(l),plainer=!s.kind,cons=countBy(visible()),still=!moving();
  const tile_=(k,inner,t,note,x='')=>`<div class="sc-item"><button class="sc-card" data-do="bkpick" data-id="${k}" data-k="sc${k}" aria-pressed="${picked(k)}">${inner}<span><b>${esc(t)}</b>${note?`<small>${esc(note)}</small>`:''}</span></button>${x}</div>`;
  const art=k=>`<canvas data-scene="${k}" width="${ALL[k].px?160:288}" height="${ALL[k].px?90:162}" class="${ALL[k].px?'px':''}" aria-hidden="true"></canvas>`,groups=[...new Set(ids.map(k=>ALL[k].g))];
  const bar=(k,t,a,b,u,off)=>`<label class="slide">${t}<input type="range" data-bk="${k}" data-k="sc_${k}" min="${a}" max="${b}" ${k=='speed'?'step="10"':''} value="${s[k]}" ${off?'disabled':''}><span class="num">${s[k]}${u}</span></label>`;
  const choices=sys=>`${opt('','Same as everywhere',s.bySys[sys]||'')}${opt('none','Plain color',s.bySys[sys])}${groups.map(g=>`<optgroup label="${esc(g)}">${ids.filter(k=>ALL[k].g==g).map(k=>opt(k,ALL[k].t+(ALL[k].by?`, ${ALL[k].by}`:''),s.bySys[sys])).join('')}</optgroup>`).join('')}${l.scene.files.length?`<optgroup label="Your own">${l.scene.files.map(f=>opt('mine:'+f.id,f.name||'Untitled',s.bySys[sys])).join('')}</optgroup>`:''}`;
  setTimeout(()=>$$('.sc-card canvas').forEach(c=>near.observe(c)),0);
  return `<div class="head"><div><h1>Backgrounds</h1><p>What you pick shows behind the page straight away, so you can try it. It is kept when you press Use it. Each profile has its own.</p></div><button class="btn" data-do="tune" data-k="tune">${ic('look')}Colors and picture</button></div>
  <div class="sc-page"><div class="stack">
  <section class="stack"><h2>Standing still</h2><div class="sc-grid">${tile_('',`<i class="sc-flat" style="background:${l.bgColor}"></i>`,'Plain color','Your background color')}${has?tile_('picture',`<img src="${has}" alt="" loading="lazy">`,'Your picture','From Customize'):`<div class="sc-item"><button class="sc-card" data-do="tune" data-k="scnew"><i class="sc-flat sc-add">${ic('picture')}</i><span><b>Use a picture</b><small>In Customize</small></span></button></div>`}</div></section>
  ${groups.map(g=>`<section class="stack"><h2>${g}</h2><div class="sc-grid">${ids.filter(k=>ALL[k].g==g).map(k=>tile_(k,art(k),ALL[k].t,ALL[k].by)).join('')}</div></section>`).join('')}
  <section class="stack"><h2>Your own</h2><div class="sc-grid">${l.scene.files.map(f=>tile_('mine:'+f.id,`<img src="/look/move/${f.id}/still" alt="" loading="lazy">`,f.name||'Untitled',`${f.type=='gif'?'GIF':'WebM'}, ${size(f.size)}`,`<button class="link quiet" data-do="bkremove" data-id="${f.id}" aria-label="Remove ${esc(f.name)}">Remove</button>`)).join('')}<div class="sc-item"><button class="sc-card" data-do="bkadd" data-k="bkadd"><i class="sc-flat sc-add">${ic('plus')}</i><span><b>Add a GIF or WebM</b><small>Up to 80 MB</small></span></button></div></div><p class="soft small">Files are checked for adult content on this PC before they are used, by looking at moments spread over the whole of them. They are never uploaded, and your original stays as it is. Sound is left out.</p></section>
  <section class="panel stack" id="bksys"><div class="head"><div><h2>A background for each console</h2><p>Shows when you open that console in your library, and on the pages of its games.</p></div>${cons.length?`<button class="btn" data-do="bkfamily" data-k="bkfamily">Choose for me</button>${Object.keys(s.bySys).length?'<button class="btn" data-do="bknosys" data-k="bknosys">Clear them all</button>':''}`:''}</div>${cons.length?`<div class="sc-sys">${cons.map(([k,n])=>`<label><i style="--c:${SYS[k][1]}"></i><span>${esc(SYS[k][0])} <span class="num soft">${n}</span></span><select data-bksys="${k}" data-k="scs${k}">${choices(k)}</select></label>`).join('')}</div>`:'<p class="soft">Your consoles are listed here once you have games.</p>'}</section>
  </div>
  <aside class="panel stack sc-side"><h2>${esc(name(kindNow()||s.kind))}</h2>
  ${still&&s.kind?`<p class="hint">${s.motion=='off'?'It is holding still, because movement is switched off below.':S.look.scene.calm?'It is holding still, because less movement is switched on in Settings.':LINUX?'It is holding still, because your desktop is set to show less animation.':'It is holding still, because animation effects are switched off in Windows.'}</p>`:''}
  <label class="opt"><span><b>Let backgrounds move</b><span class="soft">Off keeps them as a still picture.</span></span><input type="checkbox" class="switch" role="switch" id="bkmove" data-k="bkmove" ${still?'':'checked'}></label>
  ${bar('speed','Speed',10,300,'%',plainer&&!Object.keys(s.bySys).length)}${bar('opacity','Opacity',10,100,'%')}${bar('blur','Blur',0,40,'')}
  <div><b>Position</b><div class="sc-pos" role="group" aria-label="Position">${[0,50,100].flatMap(y=>[0,50,100].map(x=>`<button data-do="bkpos" data-x="${x}" data-y="${y}" data-k="scp${x}${y}" aria-pressed="${s.x==x&&s.y==y}" aria-label="${['Top','Middle','Bottom'][y/50]} ${['left','center','right'][x/50]}"></button>`)).join('')}</div></div>
  <p class="soft small">These count for moving backgrounds. Your own picture has its brightness and blur in Customize. It all rests while a game is running or the window is out of sight.</p>
  <button class="btn" data-do="bkreset" data-k="bkreset">Back to how it came</button></aside></div>
  ${trial?`<div class="sc-bar" role="status"><span><b>Trying it out</b> ${esc(name(s.kind))}</span><button class="btn go" data-do="bkkeep" data-k="bkkeep">Use it</button><button class="btn" data-do="bkcancel" data-k="bkcancel">Don't keep it</button></div>`:''}`;
}
document.addEventListener('input',e=>{const k=e.target.dataset?.bk;if(!k)return;trial={...(trial||keep()),[k]:+e.target.value};delete trial.see;e.target.nextElementSibling.textContent=e.target.value+(k=='blur'?'':'%');dress()});
document.addEventListener('change',e=>{const d=e.target.dataset;if(d?.bk)change({});else if(d?.bksys){const by={...cfg().bySys};if(e.target.value)by[d.bksys]=e.target.value;else delete by[d.bksys];change({bySys:by,see:d.bksys})}else if(e.target.id=='calm')ask('scenesave',{calm:e.target.checked}).then(r=>{if(r){S=r;draw(true)}});else if(e.target.id=='bkmove')change({motion:e.target.checked?less.matches?'on':'':'off'})});
addEventListener('hashchange',()=>{if(trial&&route().page!='backgrounds'){trial=null;setTimeout(()=>{dress();say('The background you were trying was not kept.')},0)}});

// ---------- the person's own files ----------
const wait=(v,ev,ms=15000)=>new Promise((ok,no)=>{const t=setTimeout(()=>no(new Error('late')),ms);v.addEventListener(ev,()=>{clearTimeout(t);ok()},{once:true});v.addEventListener('error',()=>{clearTimeout(t);no(new Error('bad'))},{once:true})});
/// Pictures spread over the whole file, for the check. Each is handed over once and then forgotten.
async function* moments(u,type){
  const c=sheet(1,1),x=c.getContext('2d'),put=(src,w,h)=>{const k=min(1,1280/max(w,h));c.width=max(1,floor(w*k));c.height=max(1,floor(h*k));x.drawImage(src,0,0,c.width,c.height);return c};
  if(type=='gif'){
    const data=await(await fetch(u)).arrayBuffer();
    if(!window.ImageDecoder)throw new Error('old');
    const d=new ImageDecoder({data,type:'image/gif'});await d.tracks.ready;await d.completed;const n=d.tracks.selectedTrack.frameCount,m=min(n,24);
    try{for(let i=0;i<m;i++){const {image}=await d.decode({frameIndex:floor(i*(n-1)/max(1,m-1))});put(image,image.displayWidth,image.displayHeight);const w=image.displayWidth,h=image.displayHeight;image.close();yield{c,i,m,w,h}}}finally{d.close()}
  }else{
    const v=document.createElement('video');v.muted=true;v.preload='auto';v.src=u;await wait(v,'loadeddata');
    if(!isFinite(v.duration)){const p=wait(v,'durationchange',8000);v.currentTime=1e7;await p.catch(()=>{})}
    const len=isFinite(v.duration)?v.duration:0,m=max(8,min(24,Math.ceil(len/2)));if(!v.videoWidth)throw new Error('bad');
    try{for(let i=0;i<m;i++){const p=wait(v,'seeked');v.currentTime=len*(i+.02)/m;await p;put(v,v.videoWidth,v.videoHeight);yield{c,i,m,w:v.videoWidth,h:v.videoHeight}}}finally{v.removeAttribute('src');v.load()}
  }
}
let adding=false;
async function add(path){
  if(adding)return;const got=await ask('movingpick',path?{path}:{});if(!got?.pending)return;adding=true;
  const fail=async t=>{adding=false;await ask('movingdrop');draw(true);say(t)},b=$('[data-do=bkadd] b'),u='/look/move/pending/'+got.pending;let still='',W=1,H=1,ready=false;
  say('Checking it. This looks at moments from the whole file, so it takes a little while.');
  try{for await(const f of moments(u,got.type)){
    if(b?.isConnected)b.textContent=`Checking, ${f.i+1} of ${f.m}`;ready=true;W=f.w;H=f.h;
    let bad;try{bad=adult(await scores(f.c))}catch{return fail("The check for adult content couldn't run, so the file wasn't used. Close the library, open it and try again.")}
    if(bad)return fail("Part of that looks like adult content, so it wasn't used. The check does make mistakes: if this is one, pick another. Your file hasn't been touched.");
    if(f.i==0||f.i==floor(f.m/3))still=f.c.toDataURL('image/jpeg',.9).split(',')[1];
  }}catch(e){return fail(e.message=='old'?"This window can't take moving GIFs apart, so it can't be checked. A WebM video may work.":got.type=='webm'?"That video can't be played here. It may be damaged, or packed in a way this window doesn't know.":'That GIF looks damaged and couldn\'t be opened.')}
  if(!ready||!still)return fail('There was nothing to see in that file.');
  const r=await ask('movinguse',{id:got.pending,w:W,h:H,still});adding=false;if(!r)return draw(true);
  S=r.state;if(route().page=='backgrounds'){change({kind:'mine:'+r.id});say('Ready. Press Use it to keep it behind your library.')}else draw(true);
}

return{sync,page,add,cfg,name,known,trying:()=>!!trial,now:kindNow,state:()=>run&&{k:run.k,at:run.at,fps:run.fps,scale:run.scale,moving:!!frame||!!(run.video&&!run.video.paused),w:run.can?.width,h:run.can?.height,broken:!!run.broken,video:!!run.video,gif:!!run.gif},ids,acts:{
  bkpick:b=>{const k=b.dataset.id;change(k=='picture'?{kind:'',bgOn:true}:k==''?{kind:'',bgOn:false}:{kind:k})},
  bkpos:b=>change({x:+b.dataset.x,y:+b.dataset.y}),
  bkkeep:async()=>{const {see,...t}=trial,r=await ask('scenesave',t);if(!r)return;trial=null;S=r;draw(true);say('Saved.')},
  bkcancel:()=>{trial=null;draw(true)},
  bkreset:()=>{change({kind:'',speed:100,opacity:100,blur:0,x:50,y:50,motion:'',bySys:{},bgOn:S.look.bgOn});say(trial?'Back to how it came. Your picture and files are still here. Press Use it to keep it this way.':'It already is how it came.')},
  bkfamily:()=>{const by={};for(const[k]of countBy(visible()))for(const f in FAMILY)if(FAMILY[f].includes(k))by[k]=f;change({bySys:{...by}})},
  bknosys:()=>change({bySys:{}}),
  bkadd:()=>add(),
  bkremove:b=>{const f=S.look.scene.files.find(x=>x.id==b.dataset.id);pop('Remove this background?',`<p><b>${esc(f.name||'Untitled')}</b></p><p>The library's copy is deleted. Your original file stays where it is.</p>`,'Remove',async()=>{const r=await ask('movingremove',{id:f.id});if(r){S=r;const k='mine:'+f.id;if(trial){if(trial.kind==k)trial.kind='';for(const s in trial.bySys)if(trial.bySys[s]==k)delete trial.bySys[s]}setTimeout(()=>draw(true),30)}return r})},
}};
})();
