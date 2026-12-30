'use strict';
// The rules, with no drawing in them. Distances in metres, times in seconds. Both fighters are driven through the same `in`.
const STAGE={x:6.2,z:3.3};
// h: high/mid = duck or weave it, low = hop it. at: when it lands. next: when the next press may take over. gap: how close it lands. adv: how far it steps in.
const MOVES={
 jab:   {n:'Straight',h:'high',at:.17,end:.46,next:.27,dmg:5,st:8,gap:.98,adv:.75,stun:.4,push:1.2,re:'high',side:1,limb:'L'},
 cross: {n:'Cross',h:'high',at:.17,end:.48,next:.28,dmg:6,st:9,gap:.98,adv:.7,stun:.42,push:1.4,re:'high',side:-1,limb:'R'},
 elbow: {n:'Elbow',h:'high',at:.19,end:.52,next:.32,dmg:7,st:11,gap:.8,adv:.8,stun:.46,push:1.4,re:'high',side:1,limb:'EL'},
 front: {n:'Front kick',h:'mid',at:.27,end:.68,next:9,dmg:9,st:16,gap:1.08,adv:.8,stun:.7,push:6.4,re:'mid',limb:'FR',heavy:1},
 round: {n:'Roundhouse',h:'mid',at:.34,end:.78,next:.5,dmg:10,st:17,gap:1.02,adv:.9,stun:.56,push:2.6,re:'mid',side:1,limb:'FR',heavy:1},
 heel:  {n:'Spinning heel',h:'high',at:.4,end:.86,next:9,dmg:14,st:22,gap:1.02,adv:.9,stun:.8,push:5,re:'down',side:-1,limb:'FL',heavy:1},
 low:   {n:'Low kick',h:'low',at:.25,end:.62,next:.42,dmg:7,st:14,gap:1.0,adv:.7,stun:.55,push:1.2,re:'low',limb:'FR',heavy:1},
 twin:  {n:'Double palm',h:'mid',at:.26,end:.7,next:9,dmg:11,st:20,gap:.95,adv:.9,stun:.75,push:6,re:'mid',limb:'LR',heavy:1},
 palm:  {n:'Palm strike',h:'mid',at:.3,end:.72,next:9,dmg:10,st:24,gap:1.05,adv:1.5,stun:.8,push:8.4,re:'mid',limb:'R',heavy:1},
 sweep: {n:'Sweep',h:'low',at:.36,end:.95,next:9,dmg:8,st:14,gap:1.12,adv:.9,stun:1,push:1.4,re:'down',limb:'FR',heavy:1},
 back:  {n:'Charged backfist',h:'high',at:.3,end:.8,next:9,dmg:15,st:34,gap:1.0,adv:1.2,stun:.9,push:5,re:'down',side:-1,limb:'R',heavy:1,crush:1},
 fly:   {n:'Flying kick',h:'high',at:.3,end:.82,next:9,dmg:11,st:20,gap:1.05,adv:2.4,stun:.8,push:6,re:'down',limb:'FR',heavy:1},
 eyes:  {n:'Eye strike',h:'focus',at:.2,end:.55,next:.36,dmg:6,st:12,gap:.98,adv:2,stun:1.7,push:.8,re:'blind',limb:'L'},
 chin:  {n:'Rising palm',h:'focus',at:.26,end:.8,next:9,dmg:12,st:26,gap:.88,adv:2,stun:1,push:3.4,re:'down',limb:'R',heavy:1},
};
const CHAIN={L:'jab',H:'round','L,L':'cross','L,L,L':'elbow','L,L,L,L':'front','H,H':'heel','L,H':'low','L,L,H':'twin','L,L,L,H':'heel','L,H,H':'heel','L,H,L':'cross'};
const TAKE=[{hits:[.42,1.0,1.72],end:2.5,gap:.82},{hits:[.36,1.05],end:2.1,gap:.95}];
const AGES=[20,45,70],WINS=2;
const cl=(x,a,b)=>x<a?a:x>b?b:x,near=a=>{while(a>Math.PI)a-=2*Math.PI;while(a<-Math.PI)a+=2*Math.PI;return a};
const FREE=new Set(['idle','guard','blockstun']);
class Game{
 constructor(seed=1){this.seed=seed;this.events=[];this.reset()}
 rnd(){this.seed=(this.seed*1664525+1013904223)>>>0;return this.seed/4294967296}
 reset(){this.best=0;this.p=[0,1].map(i=>({i,x:i?1.5:-1.5,z:0,f:i?-Math.PI/2:Math.PI/2,vx:0,vz:0,mx:0,mz:0,st:'idle',t:0,mv:null,hp:100,max:100,str:0,rest:9,focus:.6,downs:0,seq:'',buf:null,bufT:0,gT:9,gSpam:0,backT:9,fwdT:9,bot:null,charge:0,run:0,flow:0,in:Game.none(),n:0}));
  this.stop=0;this.slow=0;this.time=0;this.over=false;this.winner=-1;this.focusBy=-1;this.focusT=0;this.overT=0;this.intro=1.1}
 static none(){return{x:0,z:0,L:0,H:0,G:0,D:0,F:0,T:0,hG:0,hH:0,hD:0,hF:0}}
 ev(k,i,o={}){this.events.push({k,i,...o})}
 set(p,st,o={}){p.st=st;p.t=0;p.n++;p.mv=null;p.dur=0;p.charge=0;Object.assign(p,o)}
 dist(){const[a,b]=this.p;return Math.hypot(a.x-b.x,a.z-b.z)}
 to(p){const o=this.p[1-p.i];return Math.atan2(o.x-p.x,o.z-p.z)}
 // how fast the fight runs just now: hit-stop, a beat of slow motion, focus
 rate(){return this.stop>0?0:this.focusBy>=0?.1:this.slow>0?.28:1}
 step(dt){const r=this.rate();this.stop=Math.max(0,this.stop-dt);this.slow=Math.max(0,this.slow-dt);this.time+=dt;this.intro=Math.max(0,this.intro-dt);if(this.over)this.overT+=dt;
  for(const p of this.flip?this.p:[...this.p].reverse()){if(p.bot)think(this,p,dt);this.press(p,dt)}
  this.focus(dt);if(!r)return;const s=dt*r;
  this.flip=!this.flip;const q=this.flip?[...this.p].reverse():this.p;for(const p of q)this.act(p,s);for(const p of q)this.body(p,s);this.apart();for(const p of this.p)this.edge(p)}
 press(p,dt){const n=p.in,b=p.last||{x:0,z:0};p.bufT-=dt;if(p.bufT<=0)p.buf=null;p.gT+=dt;p.gSpam=Math.max(0,p.gSpam-dt);p.backT+=dt;p.fwdT+=dt;
  const a=this.to(p),fw=n.x*Math.sin(a)+n.z*Math.cos(a),was=p.fw||0;if(fw<-.5)p.backT=0;if(fw>.5&&was<=.5&&p.backT<.32)p.fwdT=0;p.fw=fw;p.sd=n.x*Math.cos(a)-n.z*Math.sin(a);
  if(this.over||this.intro>0){n.L=n.H=n.G=n.D=n.F=n.T=0;return}
  for(const k of['L','H','D','T'])if(n[k]){p.buf=k;p.bufT=.24;p.bufG=p.fwdT<.4&&(k==='L'||k==='H');n[k]=0}
  if(n.G){n.G=0;p.win=p.gSpam>0?.07:.18;p.gSpam=.36;p.gT=0;if(FREE.has(p.st)||p.st==='attack'&&p.t>p.mv.at+.12)this.set(p,'guard')}}
 focus(dt){if(this.focusBy>=0){const p=this.p[this.focusBy],o=this.p[1-p.i];this.focusT+=dt;p.focus=Math.max(0,p.focus-dt*.12);
   const k=p.buf==='L'?'eyes':p.buf==='H'?'chin':0;if(k){p.focus=Math.max(0,p.focus-.86);p.buf=null;this.focusBy=-1;p.f=this.to(p);this.attack(p,k);return}
   if(!p.in.hF||this.focusT>2.4||o.st==='down')this.focusBy=-1;return}
  for(const p of this.p)if(p.in.F){p.in.F=0;const o=this.p[1-p.i];if(p.focus>=1&&FREE.has(p.st)&&!['down','taken','dead','rise'].includes(o.st)&&this.dist()<3.2){this.focusBy=p.i;this.focusT=0;p.buf=null;this.ev('focus',p.i)}}}
 attack(p,k){const m=MOVES[k],d=this.dist();this.set(p,'attack',{mv:m,k,hit:false,go:cl(d-m.gap,-.15,m.adv),moved:0});this.ev('swing',p.i,{mv:k,heavy:m.heavy})}
 // what a press turns into, given what you were doing
 begin(p){const b=p.buf,o=this.p[1-p.i];if(!b)return false;
  if(b==='T'){if(o.st==='broken'&&this.dist()<2.3){p.buf=null;this.take(p,o);return true}return false}
  if(b==='D'){p.buf=null;const n=p.in,l=Math.hypot(n.x,n.z);const a=l>.3?Math.atan2(n.x,n.z):p.f+Math.PI;this.set(p,'dodge',{da:a});p.seq='';this.ev('dodge',p.i);return true}
  if(p.bufG){p.buf=null;p.bufG=false;p.fwdT=9;p.seq='';this.attack(p,b==='L'?'palm':'sweep');return true}
  if(p.run>.35){p.buf=null;p.seq='';this.attack(p,'fly');return true}
  if(b==='H'&&!p.seq&&p.in.hH){p.buf=null;this.set(p,'charge');return true}
  let s=p.seq?p.seq+','+b:b;if(!CHAIN[s])s=b;p.buf=null;this.attack(p,CHAIN[s]);p.seq=s;return true}
 dir(p){const f=p.fw,s=p.sd;return Math.abs(f)>=Math.abs(s)?(f>0?'hop':'duck'):(s>0?'weaveL':'weaveR')}
 avoid(p){p.gDir=1;p.gRe=0;this.set(p,'avoid',{av:this.dir(p),ok:false,late:false,alt:!p.alt});this.ev('move',p.i)}
 act(p,dt){p.t+=dt;p.rest+=dt;const o=this.p[1-p.i],n=p.in,t=p.t;let mv=0;
  const heal=p.rest>1.1&&p.st!=='broken'?(p.st==='guard'?7:15)*(.45+.55*p.hp/p.max):0;p.str=Math.max(0,p.str-heal*dt);
  switch(p.st){
  case'idle':p.seq='';p.gDir=0;if(this.begin(p))break;if(n.hG&&!this.over){this.set(p,'guard');break}mv=1;break;
  case'guard':{if(this.begin(p))break;const l=Math.hypot(n.x,n.z);if(l>.5&&!p.gDir){this.avoid(p);break}if(l<.3)p.gDir=0;if(!n.hG&&t>.12)this.set(p,'idle');break}
  case'blockstun':if(t>.13&&this.begin(p))break;if(t>.26)this.set(p,n.hG?'guard':'idle');break;
  case'parry':if(t>.1&&this.begin(p))break;if(t>.32)this.set(p,n.hG?'guard':'idle');break;
  case'avoid':{const l=Math.hypot(n.x,n.z);if(l<.3||p.av!==this.dir(p))p.gRe=1;if(p.ok&&t>.16&&this.begin(p))break;if(t>(p.ok?.14:.32)&&n.hG&&l>.5&&p.gRe){this.avoid(p);break}if(t>.46){if(Math.hypot(n.x,n.z)<.3)p.gDir=0;this.set(p,n.hG?'guard':'idle')}break}
  case'dodge':{const v=t<.24?6.4:1.2;p.x+=Math.sin(p.da)*v*dt;p.z+=Math.cos(p.da)*v*dt;if(t>.24){if(n.hD&&Math.hypot(n.x,n.z)>.3){this.set(p,'idle');p.run=.3;break}if(this.begin(p))break}if(t>.38)this.set(p,'idle');break}
  case'charge':p.charge=Math.min(1,t/.55);if(p.buf==='D'){this.begin(p);break}if(!n.hH||t>1.4){if(p.charge>=1){this.attack(p,'back');p.seq=''}else if(t>.08||!n.hH){this.attack(p,'round');p.seq='H'}}break;
  case'attack':{const m=p.mv,k=cl(t/m.at,0,1),e=k*k*(3-2*k),d=p.go*e-p.moved;p.moved+=d;p.x+=Math.sin(p.f)*d;p.z+=Math.cos(p.f)*d;
   if(t<m.at*.7)p.f+=near(this.to(p)-p.f)*Math.min(1,dt*14);if(!p.hit&&t>=m.at){p.hit=true;this.land(p,o,m)}
   if(t>m.next&&p.buf&&(p.buf==='L'||p.buf==='H'||p.buf==='D')){if(this.begin(p))break}else if(p.hit&&t>m.at+.14&&p.buf==='D'){this.begin(p);break}
   if(p.hit&&t>m.at+.1&&p.buf==='T'&&this.begin(p))break;if(t>=m.end)this.set(p,'idle');break}
  case'hurt':case'parried':if(t>=p.dur)this.set(p,n.hG?'guard':'idle');break;
  case'down':if(t>=1.75)this.set(p,'idle');break;
  case'broken':if(t>=p.dur){if(p.hp<=0){this.fall(p,o);break}p.str=45;this.set(p,'idle')}break;
  case'take':{const T=TAKE[p.v];const a=p.f,k=Math.min(1,t/.18),G=T.gap+(p.v?.75*cl((t-1.05)/.4,0,1):0);o.x+=(p.x+Math.sin(a)*G-o.x)*k;o.z+=(p.z+Math.cos(a)*G-o.z)*k;o.f=a+Math.PI;
   while(p.h<T.hits.length&&t>=T.hits[p.h]){const last=++p.h===T.hits.length;this.stop=last?.16:.1;if(last)this.slow=.5;this.ev('hit',o.i,{by:p.i,big:last?2:1,y:[1.0,1.15,.5][p.h-1]*(p.v?1.5:1),take:1})}
   if(t>=T.end){this.set(p,'idle');p.hp=Math.min(p.max,p.hp+22);this.fall(o,p)}break}
  case'dead':if(!this.over&&t>1.1){p.max=85;p.hp=85;p.str=0;p.focus=Math.max(1,p.focus);this.set(p,'rise');this.ev('rise',p.i)}break;
  case'rise':if(t>1.15&&!p.wave){p.wave=1;this.ev('wave',p.i);if(this.dist()<2.6&&!this.over){const a=this.to(p);o.vx+=Math.sin(a)*7;o.vz+=Math.cos(a)*7}}if(t>1.9){p.wave=0;this.set(p,'idle')}break;
  case'win':break}
  const l=Math.hypot(n.x,n.z);let tx=0,tz=0;if(mv&&!this.over&&this.intro<=0&&l>.15){p.run=n.hD?p.run+dt:0;const v=(n.hD?5.2:2.5)*Math.min(1,l);tx=n.x/l*v;tz=n.z/l*v}else if(!mv||l<.15)p.run=Math.max(0,p.run-dt*4);
  const q=1-Math.exp(-12*dt);p.mx+=(tx-p.mx)*q;p.mz+=(tz-p.mz)*q;p.x+=p.mx*dt;p.z+=p.mz*dt;
  if(['idle','guard','avoid','blockstun','parry','charge','win','hurt'].includes(p.st))p.f+=near((p.run>.2?Math.atan2(p.mx,p.mz):this.to(p))-p.f)*(1-Math.exp(-(p.st==='hurt'?3:14)*dt))}
 // where a move meets the other fighter
 land(p,o,m){const d=this.dist(),off=Math.abs(near(this.to(p)-p.f)),at={x:p.x+Math.sin(p.f)*(d-.16),z:p.z+Math.cos(p.f)*(d-.16),y:{high:1.52,mid:1.18,low:.3,focus:1.55}[m.h]};
  if(d>m.gap+.42||off>1||['down','taken','dead','rise','take'].includes(o.st)||this.over)return;
  if(o.st==='dodge'&&o.t<.26){o.flow=(o.flow||0)+1;o.focus=Math.min(2,o.focus+.12);this.ev('slip',o.i,at);return}
  if(o.st==='avoid'&&o.t<.42&&m.h!=='focus'&&(m.h==='low')===(o.av==='hop')){const late=o.t<.16;o.ok=true;o.late=late;o.flow=(o.flow||0)+1;o.str=Math.max(0,o.str-(late?22:14));o.focus=Math.min(2,o.focus+(late?.42:.28));this.slow=late?.3:.1;this.ev('avoid',o.i,{...at,late,flow:o.flow,av:o.av});return}
  const facing=Math.abs(near(this.to(o)-o.f))<1.2,can=FREE.has(o.st)||o.st==='parry'||o.st==='avoid'&&o.t<.12;
  if(can&&facing&&m.h!=='focus'&&o.gT<(o.win||.18)){o.focus=Math.min(2,o.focus+.26);o.gT=9;o.gSpam=0;this.set(o,'parry',{side:m.side||(this.rnd()<.5?1:-1)});o.str=Math.max(0,o.str-5);this.set(p,'parried',{dur:.62});p.seq='';p.vx-=Math.sin(p.f)*1.6;p.vz-=Math.cos(p.f)*1.6;this.stop=.09;this.ev('parry',o.i,at);this.press_(p,o,m.st*.9+9);return}
  const pow=(p.downs?1.25:1);
  if(can&&facing&&m.h!=='focus'&&(o.st!=='idle')&&o.in.hG){o.vx+=Math.sin(p.f)*m.push*.45;o.vz+=Math.cos(p.f)*m.push*.45;this.stop=m.heavy?.07:.045;o.rest=0;if(m.crush){this.ev('crush',o.i,at);o.str=Math.min(99,o.str);this.press_(o,p,m.st*1.5);if(o.st!=='broken')this.set(o,'parried',{dur:.8})}else{this.set(o,'blockstun');this.ev('block',o.i,{...at,heavy:m.heavy});this.press_(o,p,m.st*1.05)}return}
  o.flow=0;if(this.drill){this.stop=.05;this.ev('hit',o.i,{...at,by:p.i,big:m.heavy?1:0});if(m.re==='down')this.set(o,'down');else this.set(o,'hurt',{dur:m.stun,re:m.re,side:m.side||0});return}const br=o.st==='broken';o.hp-=m.dmg*pow*(br?.6:1);o.rest=0;p.focus=Math.min(2,p.focus+.05);const push=m.push;o.vx+=Math.sin(p.f)*push;o.vz+=Math.cos(p.f)*push;this.stop=m.heavy?.11:.06;this.ev('hit',o.i,{...at,by:p.i,big:m.heavy?1:0,k:'hit',mv:p.k});
  if(o.hp<=0){o.hp=0;this.ev('break',o.i);this.set(o,'broken',{dur:2.6});this.slow=.35;return}
  if(br)return;o.str=Math.min(100,o.str+m.st*.75);if(o.str>=100){this.break_(o);return}
  o.seq='';if(m.re==='down'){this.set(o,'down');this.ev('fly',o.i)}else this.set(o,'hurt',{dur:m.stun,re:m.re,side:m.side||0})}
 press_(p,o,n){if(this.drill)return;p.str=Math.min(100,p.str+n);p.rest=0;if(p.str>=100)this.break_(p)}
 break_(p){p.str=100;this.set(p,'broken',{dur:2.3});this.slow=.45;this.ev('break',p.i)}
 take(p,o){const v=this.rnd()<.5?0:1;p.f=this.to(p);this.set(p,'take',{v,h:0});this.set(o,'taken',{v});o.vx=o.vz=p.vx=p.vz=0;p.seq='';this.ev('take',p.i)}
 fall(o,p){this.set(o,'dead');o.str=0;o.downs++;this.ev('fall',o.i);if(o.downs>=WINS){this.over=true;this.winner=p.i;this.overT=0;this.set(p,'win');this.ev('over',p.i)}}
 body(p,dt){p.x+=p.vx*dt;p.z+=p.vz*dt;const k=Math.exp(-5.5*dt);p.vx*=k;p.vz*=k}
 apart(){const[a,b]=this.p;if([a.st,b.st].some(s=>['take','taken','dead','down'].includes(s)))return;const d=this.dist()||1e-4,m=.74;if(d<m){const k=(m-d)/2/d,x=(b.x-a.x)*k,z=(b.z-a.z)*k;a.x-=x;a.z-=z;b.x+=x;b.z+=z}}
 edge(p){const X=STAGE.x,Z=STAGE.z,sp=Math.hypot(p.vx,p.vz),x=cl(p.x,-X,X),z=cl(p.z,-Z,Z);if((x!==p.x||z!==p.z)&&sp>2.4&&['hurt','blockstun','down'].includes(p.st)){this.ev('edge',p.i,{x,z,y:1.1});p.vx*=-.25;p.vz*=-.25;this.press_(p,this.p[1-p.i],12)}p.x=x;p.z=z}
}
// The computer: same buttons, slower eyes. skill 0..1
const PLANS=[['L','L','L','L'],['L','L','H'],['L','H'],['H','H'],['L','L'],['L','L','L','H'],['palm'],['sweep'],['charge']];
function think(g,p,dt){const o=g.p[1-p.i],b=p.bot,n=p.in,s=b.skill,d=g.dist(),a=g.to(p),R=()=>g.rnd();n.L=n.H=n.G=n.D=n.F=n.T=0;n.x=n.z=0;n.hD=0;b.t=(b.t||0)-dt*(g.focusBy>=0&&g.focusBy!==p.i?.1:1);if(g.over||g.intro>0){n.hG=n.hH=n.hF=0;return}
 const go=(f,sd)=>{n.x+=Math.sin(a)*f+Math.cos(a)*sd;n.z+=Math.cos(a)*f-Math.sin(a)*sd};
 if(g.focusBy===p.i){n.hF=1;if(g.focusT>.5)n[b.pick?'L':'H']=1;return}n.hF=0;
 if(o.st==='broken'&&!['take'].includes(p.st)){if(d>2.1)go(1,0);else if(o.t>.25+(1-s)*.5)n.T=1;b.plan=null;n.hG=n.hH=0;return}
 // see an attack coming
 if(o.st==='attack'&&!o.hit&&b.seen!==o.n&&o.t>.04+.05*(1-s)&&d<o.mv.gap+o.mv.adv+.4){b.seen=o.n;const m=o.mv,r=R();b.do=null;const parry=.04+.2*s,avoid=parry+.14+.32*s,guard=avoid+.16+.16*s;
  if(!['attack','hurt','down'].includes(p.st)||p.st==='attack'&&p.hit){const w=Math.max(0,m.at-o.t);if(r<parry)b.do={k:'G',in:Math.max(0,w-.05-R()*.08)};else if(r<avoid&&!g.drill)b.do={k:'A',in:Math.max(0,w-.16-R()*.06),dir:m.h==='low'?[1,0]:R()<.4?[-1,0]:[0,R()<.5?1:-1]};else if(r<guard)b.do={k:'B',in:0}}}
 if(b.do){b.do.in-=dt;const D=b.do;if(D.in<=0){if(D.k==='G'){n.G=1;n.hG=1;b.hold=.14;b.do=null}else if(D.k==='B'){n.hG=1;b.hold=.3+R()*.35;b.do=null}else{n.hG=1;b.hold=.1;b.dir=D.dir;b.dirT=.2;b.do=null}b.plan=null}}
 if(b.hold>0){b.hold-=dt;n.hG=1;if(b.dirT>0&&b.dir){b.dirT-=dt;if(p.st==='guard'||p.st==='idle')go(...b.dir)}return}n.hG=0;
 if(p.st==='parry'||p.st==='avoid'&&p.ok){if(!b.plan){b.plan=PLANS[Math.floor(R()*4)].slice();b.gap=.02}}
 if(p.focus>=1&&d<2.6&&FREE.has(p.st)&&!g.drill&&R()<dt*(.25+s*.5)){n.F=1;n.hF=1;b.pick=R()<.5;return}
 if(b.plan){b.gap-=dt;const k=b.plan[0];if(!k){b.plan=null;b.t=.35+R()*(1.5-s);n.hH=0;return}
  if(k==='charge'){n.hH=1;if(!b.ch){n.H=1;b.ch=1}if(p.st==='charge'&&p.charge>=1&&d<2.1||p.st==='hurt'||p.st==='idle'&&b.ch++>30){n.hH=0;b.ch=0;b.plan.shift()}return}
  if(k==='palm'||k==='sweep'){b.g=(b.g||0)+dt;if(b.g<.1)go(-1,0);else if(b.g<.17)go(1,0);else{go(1,0);n[k==='palm'?'L':'H']=1;n.hH=0;b.g=0;b.plan.shift()}return}
  n.hH=0;if(b.gap<=0&&(FREE.has(p.st)||p.st==='parry'||p.st==='avoid'||p.st==='attack'&&p.t>p.mv.next-.1)){n[k]=1;b.plan.shift();b.gap=.2;if(p.st==='attack'&&!p.hit)b.plan=null}if(p.st==='hurt'||p.st==='parried')b.plan=null;return}
 if(!FREE.has(p.st))return;b.turn=(b.turn||0)-dt;if(b.turn<=0){b.turn=.7+R()*1.2;b.sd=R()<.3?0:R()<.5?1:-1}
 if(['down','dead','rise'].includes(o.st)){go(d<2?-.7:0,(b.sd||0)*.6);b.t=Math.max(b.t,.3);return}
 if(b.t>0)go(d>2.1?.8:d<1.6?-.7:0,(b.sd||0)*.55);else if(d>1.75){go(1,0)}else{b.plan=PLANS[Math.floor(R()*PLANS.length)].slice();b.gap=0;b.ch=0}
}
if(typeof module!=='undefined')module.exports={Game,MOVES,CHAIN,TAKE,STAGE,AGES,WINS};
