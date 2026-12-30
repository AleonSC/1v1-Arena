// The rules, the arena and the computer player. No drawing in here, so that check.js can run it without a browser.
// x right, y up, -z forward at yaw 0. Player 0 is blue and starts at +z, player 1 is red and starts at -z.
const RULES={match:120,out:3,safe:1.5,shots:10,trickle:2,refill:.16,wait:.3,hits:5,prize:3,down:20,ring:4.5,reach:15,run:6.2,crouch:2.9,jump:5.6,gravity:16,step:.45,wide:.36};
const COL={green:[.18,1,.42],yellow:[1,.89,.23],orange:[1,.54,.12],magenta:[1,.24,.94],cyan:[.13,.88,1],blue:[.29,.66,1],red:[1,.18,.27]};
const HALF=[15,23];
const clamp=(v,a,b)=>v<a?a:v>b?b:v,wrap=a=>{a=(a+Math.PI)%(2*Math.PI);return a<0?a+Math.PI:a-Math.PI};
function rng(s){return()=>{s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296}}

// ---- solids: every one is convex, with a flat foot, so beams and walking share the same shape
// low, up: corner lists [x,z] in the same order. y1: one height, or one for each corner (a ramp).
function solid(col,low,up,y0,y1,o={}){
  const n=low.length,h=i=>Array.isArray(y1)?y1[i]:y1,v=[...low.map(p=>[p[0],y0,p[1]]),...up.map((p,i)=>[p[0],h(i),p[1]])];
  const F=[[...Array(n).keys()].reverse(),[...Array(n).keys()].map(i=>i+n)];
  for(let i=0;i<n;i++){const j=(i+1)%n;F.push([i,j,j+n,i+n])}
  const mid=[0,1,2].map(k=>v.reduce((s,p)=>s+p[k],0)/v.length),planes=[],faces=[],edges=new Map();
  for(const f of F){const m=[0,0,0];f.forEach((a,i)=>{const p=v[a],q=v[f[(i+1)%f.length]];m[0]+=(p[1]-q[1])*(p[2]+q[2]);m[1]+=(p[2]-q[2])*(p[0]+q[0]);m[2]+=(p[0]-q[0])*(p[1]+q[1])});
    const l=Math.hypot(...m);if(l<1e-4)continue;const c=[0,1,2].map(k=>f.reduce((s,a)=>s+v[a][k],0)/f.length);let N=m.map(x=>x/l);
    if(N[0]*(c[0]-mid[0])+N[1]*(c[1]-mid[1])+N[2]*(c[2]-mid[2])<0)N=N.map(x=>-x);
    planes.push([...N,N[0]*c[0]+N[1]*c[1]+N[2]*c[2]]);faces.push(f.map(a=>v[a]));
    f.forEach((a,i)=>{const p=v[a],q=v[f[(i+1)%f.length]];if(Math.hypot(p[0]-q[0],p[1]-q[1],p[2]-q[2])<.01)return;const k=[p,q].map(r=>r.map(x=>x.toFixed(2)).join()).sort().join('|');edges.set(k,[p,q])})}
  const area=low.reduce((s,p,i)=>{const q=low[(i+1)%n];return s+p[0]*q[1]-q[0]*p[1]},0);
  return{col,foot:area<0?[...low].reverse():low,planes,faces,edges:[...edges.values()],y0,y1:Math.max(...v.map(p=>p[1])),flash:0,x:mid[0],z:mid[2],r:Math.max(...v.map(p=>Math.hypot(p[0]-mid[0],p[2]-mid[2]))),...o}}
const quad=(x,z,w,d,turn=0)=>{const c=Math.cos(turn),s=Math.sin(turn);return[[-w,-d],[w,-d],[w,d],[-w,d]].map(([a,b])=>[x+a*c+b*s,z-a*s+b*c])};
const round=(x,z,r,n=8)=>[...Array(n)].map((_,i)=>[x+Math.cos((i+.5)/n*2*Math.PI)*r,z+Math.sin((i+.5)/n*2*Math.PI)*r]);
const box=(c,x,z,w,d,h,turn=0,y0=0,o)=>solid(c,quad(x,z,w/2,d/2,turn),quad(x,z,w/2,d/2,turn),y0,h,{walk:1,...o});
const cone=(c,x,z,w,top,h,turn=0)=>solid(c,quad(x,z,w,w,turn),quad(x,z,top,top,turn),0,h);

function arena(){
  const half=S=>{ // S turns the half round to the other side
    const c=(a,b)=>COL[S>0?a:b||a],t=S>0?0:Math.PI,B=(col,x,z,w,d,h,turn=0,y0=0)=>box(col,x*S,z*S,w,d,h,turn+t,y0),K=(col,x,z,w,top,h,turn=0)=>cone(col,x*S,z*S,w,top,h,turn+t),out=[];
    out.push(K(c('green'),-7,6,1.35,.8,1.7,.35),K(c('orange'),-2.6,11.4,1.4,.001,2.5,.5),K(c('magenta'),11.4,2.6,1.6,.9,3.2,-.2),K(c('yellow'),10.6,14,1.3,.7,1.9,.3),K(c('magenta'),-12.2,2.8,.9,.001,3.5,.2),K(c('orange'),6.8,17.2,1.1,.001,2.1,.2));
    out.push(B(c('cyan'),4.2,12.3,3.6,.6,1.02,-.12),B(c('cyan'),-10.8,12,.6,4,1.02,.1),B(c('green'),-5.6,16.6,2.8,.8,2.2,.15),B(c('cyan'),1.2,16,2.6,.5,1.02,0));
    // A wall with a window
    const wx=6.8,wz=7.4,a=-.14,C=Math.cos(a),D=Math.sin(a),at=(u,w,h,y0)=>B(c('yellow'),wx+u*C,wz-u*D,w,.7,h,a,y0);
    out.push(at(-1.25,.8,2.5,0),at(1.25,.8,2.5,0),at(0,1.7,.95,0),at(0,1.7,2.5,1.85));
    // The ramp up to the deck
    const r=quad(-1.7*S,4.3*S,1.1,2.1),y=r.map(p=>p[1]*S<4.3?1.3:.02);out.push(solid(COL.blue,r,r,0,y,{walk:1,ramp:1}));
    return out};
  const solids=[...half(1),...half(-1),box(COL.blue,0,0,6,4.4,1.3),cone(COL.cyan,0,0,.62,.4,2.6)];
  solids[solids.length-1]=solid(COL.cyan,quad(0,0,.7,.7,.78),quad(0,0,.45,.45,.78),1.3,2.75);
  const towers=[1,-1].map((s,i)=>{const x=0,z=19*s,c=i?COL.red:COL.blue,parts=[[1.15,.75,0,.7],[.75,.38,.7,1.5],[.38,.38,1.5,2.9],[.38,.95,2.9,3.5],[.95,.02,3.5,4.2]].map(([a,b,y0,y1])=>solid(c,round(x,z,a),round(x,z,b),y0,y1,{tower:i}));return{x,z,i,hp:RULES.hits,down:0,flash:0,parts}});
  for(const t of towers)solids.push(...t.parts);
  return{solids,towers}}

function topAt(s,x,z){let y=1e9;for(const p of s.planes)if(p[1]>.01)y=Math.min(y,(p[3]-p[0]*x-p[2]*z)/p[1]);return y}
function inside(f,x,z){for(let i=0;i<f.length;i++){const a=f[i],b=f[(i+1)%f.length];if((b[0]-a[0])*(z-a[1])-(b[1]-a[1])*(x-a[0])<0)return false}return true}
function nearest(f,x,z){let best=[0,0,1e9];for(let i=0;i<f.length;i++){const a=f[i],b=f[(i+1)%f.length],dx=b[0]-a[0],dz=b[1]-a[1],t=clamp(((x-a[0])*dx+(z-a[1])*dz)/(dx*dx+dz*dz),0,1),px=a[0]+dx*t,pz=a[1]+dz*t,d=Math.hypot(x-px,z-pz);if(d<best[2])best=[px,pz,d]}return best}
function rayHit(s,o,d,far){let a=0,b=far,n=null;for(const p of s.planes){const v=p[0]*d[0]+p[1]*d[1]+p[2]*d[2],h=p[3]-p[0]*o[0]-p[1]*o[1]-p[2]*o[2];if(Math.abs(v)<1e-9){if(h<0)return null;continue}const t=h/v;if(v<0){if(t>a){a=t;n=p}}else if(t<b)b=t;if(a>b)return null}return n?{t:a,n}:null}

class Player{
  constructor(i){this.i=i;this.score=0;this.towers=0;this.fired=0;this.landed=0;this.spawn()}
  spawn(){const s=this.i?-1:1;Object.assign(this,{x:3.2*s,y:0,z:20.6*s,vx:0,vy:0,vz:0,yaw:this.i?Math.PI:0,pitch:0,tall:1.75,ground:true,out:0,safe:0,power:RULES.shots,cool:0,step:0,held:false,seen:0,trickle:0,refill:0,kick:0})}
  get eye(){return[this.x,this.y+this.tall-.14,this.z]}
  get chest(){return[this.x,this.y+this.tall*.72,this.z]}
  get aim(){const c=Math.cos(this.pitch);return[-Math.sin(this.yaw)*c,Math.sin(this.pitch),-Math.cos(this.yaw)*c]}}

class Game{
  constructor(seed=1){this.rand=rng(seed);Object.assign(this,arena());this.p=[new Player(0),new Player(1)];this.time=RULES.match;this.clock=0;this.count=3;this.over=null;this.last=false;this.events=[]}
  say(type,o={}){this.events.push({type,...o})}
  trace(o,d,far=120,skip){let best={t:far,n:null,s:null};for(const s of this.solids){if(s===skip)continue;const h=rayHit(s,o,d,best.t);if(h)best={t:h.t,n:h.n,s}}if(d[1]<0){const t=-o[1]/d[1];if(t<best.t)best={t,n:[0,1,0,0],s:null}}return best}
  sees(a,b){const d=[b[0]-a[0],b[1]-a[1],b[2]-a[2]],l=Math.hypot(...d);return this.trace(a,d.map(v=>v/l),l).t>=l-.01}
  hitsPlayer(q,o,d,far){ // the shot's line against an upright capsule
    const y0=q.y+.32,y1=q.y+q.tall-.22,b=d[1],w=[o[0]-q.x,o[1]-y0,o[2]-q.z],h=y1-y0,D=d[0]*w[0]+d[1]*w[1]+d[2]*w[2],e=w[1],k=1-b*b;
    let s=k<1e-6?0:clamp((e-b*D)/k,0,h),t=b*s-D;if(t<0||t>far)return null;const g=Math.hypot(w[0]+d[0]*t,w[1]+d[1]*t-s,w[2]+d[2]*t);return g<.33?t-.25:null}
  shoot(p){const R=RULES;if(p.out>0||p.cool>0)return;if(p.power<1){p.cool=.3;this.say('empty',{i:p.i});return}
    p.power--;p.cool=R.wait;p.trickle=0;p.kick=1;p.seen=1.2;p.fired++;const o=p.eye,d=p.aim,h=this.trace(o,d),q=this.p[1-p.i];let t=h.t,tag=false;
    const u=this.hitsPlayer(q,o,d,t);if(u!==null){t=u;tag=true}
    const at=[o[0]+d[0]*t,o[1]+d[1]*t,o[2]+d[2]*t];this.say('shot',{i:p.i,at,n:tag?null:h.n,far:!tag&&!h.n,tag});
    if(tag){if(q.out<=0&&q.safe<=0){p.landed++;q.out=R.out;p.score++;this.say('tag',{i:p.i,at,from:[p.x,p.z]});if(this.last)this.finish()}else this.say('blocked',{i:p.i,at})}
    else if(h.s){h.s.flash=1;if(h.s.tower===1-p.i){const T=this.towers[1-p.i];p.landed++;
      if(T.down<=0&&Math.hypot(p.x-T.x,p.z-T.z)<R.reach){T.flash=1;if(--T.hp<=0){T.down=R.down;p.score+=R.prize;p.towers++;this.say('tower',{i:p.i,at});if(this.last)this.finish()}else this.say('chip',{i:p.i,at,hp:T.hp})}
      else this.say('far',{i:p.i,down:T.down>0})}}}
  finish(){this.over=this.p[0].score===this.p[1].score?-1:this.p[0].score>this.p[1].score?0:1;this.say('over',{i:this.over})}
  move(p,c,dt){const R=RULES;let l=Math.hypot(c.x,c.z);if(l>1){c.x/=l;c.z/=l}
    p.yaw=wrap(c.yaw);p.pitch=clamp(c.pitch,-1.4,1.4);
    const want=c.crouch?1.12:1.75;p.tall+=clamp(want-p.tall,-6*dt,5*dt);
    const v=p.tall<1.5?R.crouch:R.run,s=Math.sin(p.yaw),k=Math.cos(p.yaw),wx=(c.x*k-c.z*s)*v,wz=(-c.x*s-c.z*k)*v,g=Math.min(1,dt*(p.ground?14:4));
    p.vx+=(wx-p.vx)*g;p.vz+=(wz-p.vz)*g;
    if(c.jump&&p.ground&&!p.hop){p.vy=R.jump;p.ground=false;this.say('jump',{i:p.i})}p.hop=c.jump;
    p.x+=p.vx*dt;p.z+=p.vz*dt;p.vy-=R.gravity*dt;p.y+=p.vy*dt;
    for(let r=0;r<2;r++)for(const s of this.solids){if(Math.hypot(p.x-s.x,p.z-s.z)>s.r+R.wide+.1||s.y0>=p.y+p.tall||s.y1<=p.y+.01)continue;
      const inn=inside(s.foot,p.x,p.z),n=nearest(s.foot,p.x,p.z);if(!inn&&n[2]>=R.wide)continue;
      if(s.walk&&s.y0<=p.y+R.step){const q=inn?[p.x,p.z]:[n[0],n[1]];if(topAt(s,q[0],q[1])<=p.y+R.step)continue}
      if(!s.walk&&0)continue;const m=n[2]||1e-6,push=inn?-(m+R.wide):R.wide-m;p.x+=(p.x-n[0])/m*push;p.z+=(p.z-n[1])/m*push}
    p.x=clamp(p.x,-HALF[0]+.4,HALF[0]-.4);p.z=clamp(p.z,-HALF[1]+.4,HALF[1]-.4);
    let floor=0;for(const s of this.solids)if(s.walk&&s.y1>0&&s.y0<=p.y+R.step&&inside(s.foot,p.x,p.z)){const y=topAt(s,p.x,p.z);if(y<=p.y+R.step)floor=Math.max(floor,y)}
    for(const f of this.players(1-p.i)){const dx=p.x-f.x,dz=p.z-f.z,m=Math.hypot(dx,dz);if(m<.75&&m>0&&Math.abs(p.y-f.y)<1.5){p.x+=dx/m*(.75-m);p.z+=dz/m*(.75-m)}}
    const was=p.ground;if(p.y<=floor||(was&&p.vy<=0&&p.y-floor<R.step)){if(!was&&p.vy<-4)this.say('land',{i:p.i});p.y=p.y<floor&&floor-p.y<R.step&&was?Math.min(floor,p.y+dt*7):floor;p.vy=0;p.ground=true}else p.ground=false;
    const go=Math.hypot(p.vx,p.vz);if(p.ground&&go>.6){const b=p.step;p.step+=go*dt;if(Math.floor(p.step/1.55)!==Math.floor(b/1.55)&&p.tall>1.5){this.say('foot',{i:p.i});p.seen=Math.max(p.seen,.25)}}}
  players(i){return[this.p[i]]}
  atHome(p){const t=this.towers[p.i];return Math.hypot(p.x-t.x,p.z-t.z)<RULES.ring}
  step(dt,controls){const R=RULES;this.clock+=dt;for(const s of this.solids)s.flash=Math.max(0,s.flash-dt*3);for(const t of this.towers)t.flash=Math.max(0,t.flash-dt*2.5);
    if(this.over!==null)return;
    if(this.count>0){const c=Math.ceil(this.count);this.count-=dt;if(Math.ceil(this.count)!==c)this.say(this.count>0?'tick':'go');for(const p of this.p){p.yaw=wrap(controls[p.i].yaw);p.pitch=clamp(controls[p.i].pitch,-1.4,1.4)}return}
    const t0=this.time;this.time-=dt;if(this.time<10&&Math.ceil(this.time)!==Math.ceil(t0)&&this.time>0)this.say('hurry');
    if(this.time<=0){this.time=0;if(!this.last){if(this.p[0].score!==this.p[1].score){this.finish();return}this.last=true;this.say('last')}}
    for(const t of this.towers)if(t.down>0&&(t.down-=dt)<=0){t.hp=R.hits;this.say('up',{t:t.i})}
    for(const p of this.p){const c=controls[p.i];p.cool-=dt;p.seen-=dt;p.kick=Math.max(0,p.kick-dt*7);
      if(p.out>0){p.out-=dt;if(p.out<=0){p.safe=R.safe;p.power=Math.max(p.power,4);this.say('back',{i:p.i})}}else if(p.safe>0)p.safe-=dt;
      this.move(p,c,dt);
      if(this.atHome(p)&&p.out<=0){p.refill+=dt;if(p.refill>R.refill&&p.power<R.shots){p.refill=0;p.power++;this.say('fill',{i:p.i,full:p.power>=R.shots})}}
      else if(p.power<R.shots&&(p.trickle+=dt)>R.trickle){p.trickle=0;p.power++}
      if(c.fire&&!p.held)this.shoot(p);p.held=c.fire}}}

// ---- the computer player: walks a grid of 1 m squares, and only knows what it has seen or heard
const SKILL={easy:{turn:3.4,react:.95,wob:.13,fov:.95,pause:1.05,run:.75},normal:{turn:6.5,react:.42,wob:.058,fov:1.2,pause:.5,run:.95},hard:{turn:10,react:.22,wob:.028,fov:1.5,pause:.34,run:1}};
function grid(g){const W=HALF[0]*2,H=HALF[1]*2,h=new Float32Array(W*H).fill(-1);for(let j=0;j<H;j++)for(let i=0;i<W;i++){const x=i+.5-HALF[0],z=j+.5-HALF[1];let y=0,ok=true;
    for(const s of g.solids){if(s.y0>1.7&&!s.walk)continue;const inn=inside(s.foot,x,z);if(s.walk&&(s.ramp||s.y1===1.3)){if(inn)y=Math.max(y,topAt(s,x,z));continue}if(s.y0>0&&s.y0<1.4&&s.y0!==1.3)continue;if(inn||nearest(s.foot,x,z)[2]<.42)ok=false}
    if(ok)h[j*W+i]=y}
  return{W,H,h}}
class Bot{
  constructor(i,level,rand){this.i=i;this.k=SKILL[level];this.rand=rand;this.yaw=i?Math.PI:0;this.pitch=0;this.path=[];this.t=0;this.saw=-9;this.at=null;this.seeing=0;this.side=1;this.flip=0;this.ex=0;this.ey=0;this.next=0;this.goal=null;this.stuck=0;this.duck=0;this.hop=0;this.plan=0}
  cell(x,z){return[clamp(Math.floor(x+HALF[0]),0,this.map.W-1),clamp(Math.floor(z+HALF[1]),0,this.map.H-1)]}
  route(p,x,z){const{W,H,h}=this.map,free=(i,j)=>{if(h[j*W+i]>=0)return[i,j];let b=null,d=99;for(let a=-3;a<=3;a++)for(let c=-3;c<=3;c++){const u=i+a,v=j+c;if(u<0||v<0||u>=W||v>=H||h[v*W+u]<0)continue;const e=a*a+c*c;if(e<d){d=e;b=[u,v]}}return b||[i,j]};
    const[a,b]=free(...this.cell(p.x,p.z)),[c,d]=free(...this.cell(x,z)),from=new Int32Array(W*H).fill(-1),cost=new Float32Array(W*H).fill(1e9),open=[[0,b*W+a]];cost[b*W+a]=0;const end=d*W+c;
    while(open.length){let m=0;for(let i=1;i<open.length;i++)if(open[i][0]<open[m][0])m=i;const[,n]=open.splice(m,1)[0];if(n===end)break;const i=n%W,j=n/W|0;
      for(let u=-1;u<=1;u++)for(let v=-1;v<=1;v++){if(!u&&!v)continue;const x1=i+u,y1=j+v;if(x1<0||y1<0||x1>=W||y1>=H)continue;const q=y1*W+x1;if(h[q]<0||Math.abs(h[q]-h[n])>.55)continue;if(u&&v&&(h[j*W+x1]<0||h[y1*W+i]<0||Math.abs(h[j*W+x1]-h[n])>.55||Math.abs(h[y1*W+i]-h[n])>.55))continue;
        const e=cost[n]+Math.hypot(u,v);if(e<cost[q]){cost[q]=e;from[q]=n;open.push([e+Math.hypot(x1-c,y1-d),q])}}}
    const out=[];for(let n=end;n>=0&&out.length<200;n=from[n])out.push([n%W+.5-HALF[0],(n/W|0)+.5-HALF[1]]);out.reverse();if(cost[end]>=1e9)return[];return out.slice(1)}
  control(g,dt){const p=g.p[this.i],q=g.p[1-this.i],k=this.k,r=this.rand;this.map||=grid(g);this.t+=dt;const c={x:0,z:0,yaw:this.yaw,pitch:this.pitch,jump:false,crouch:false,fire:false};if(g.count>0||g.over!==null)return c;
    const eye=p.eye,dx=q.x-p.x,dz=q.z-p.z,far=Math.hypot(dx,dz),off=Math.abs(wrap(Math.atan2(-dx,-dz)-this.yaw));
    const see=(off<k.fov||far<3)&&g.sees(eye,q.chest);if(see){this.seeing+=dt;this.saw=this.t;this.at=[q.x,q.z]}else{this.seeing=Math.max(0,this.seeing-dt*2);if(q.seen>.2&&far<26&&this.t-(this.heard||-9)>.6){this.heard=this.t;if(r()<.75){this.saw=this.t-.8;this.at=[q.x+(r()-.5)*3,q.z+(r()-.5)*3]}}}
    const home=g.towers[this.i],away=g.towers[1-this.i];let look=null,go=null,mode;
    if(p.out>0)mode='hide';else if(p.power<2||this.mode==='home'&&p.power<RULES.shots)mode=see&&p.power>0?'fight':'home';else if(see&&q.out<=0)mode='fight';else if(q.out>.6&&away.down<=0||this.mode==='siege'&&away.down<=0&&p.power>2)mode='siege';else if(this.t-this.saw<3.5&&this.at)mode='hunt';else mode='roam';
    if(mode!==this.mode){this.mode=mode;this.goal=null;this.plan=0}
    if(this.t>this.plan||!this.goal){this.plan=this.t+(mode==='hunt'?.7:mode==='fight'?.6:9);
      if(mode==='hide'){let best=null,s=-1;for(let n=0;n<14;n++){const x=(r()*2-1)*(HALF[0]-2),z=(r()*2-1)*(HALF[1]-2),d=Math.hypot(x-p.x,z-p.z),v=(g.sees([q.x,q.y+1.5,q.z],[x,1.2,z])?0:12)-Math.abs(d-9)+Math.hypot(x-q.x,z-q.z)*.4;if(!best||v>s){s=v;best=[x,z]}}this.goal=best}
      else if(mode==='home')this.goal=[home.x+(r()-.5)*5,home.z-Math.sign(home.z)*2];
      else if(mode==='siege'){const a=Math.sign(away.z);this.goal=[away.x+(r()-.5)*12,away.z-a*(7+r()*4)]}
      else if(mode==='hunt')this.goal=this.at;
      else if(mode==='fight'){const s=far<6?-1:far>13?1:0;this.goal=[p.x+dx/far*4*s-dz/far*3*this.side,p.z+dz/far*4*s+dx/far*3*this.side]}
      else this.goal=r()<.45&&away.down<=0?[away.x+(r()-.5)*10,away.z-Math.sign(away.z)*8]:[(r()*2-1)*11,(r()*2-1)*12];
      this.path=this.route(p,...this.goal)}
    if(mode==='fight'&&this.t>this.flip){this.flip=this.t+.45+r()*.9;if(r()<.7)this.side*=-1;this.duck=r()<.22?this.t+.7:0;if(r()<.12)this.hop=this.t+.1;this.plan=0}
    while(this.path.length&&Math.hypot(this.path[0][0]-p.x,this.path[0][1]-p.z)<.55)this.path.shift();
    if(this.path.length)go=this.path[0];else if(mode==='roam'||mode==='hide'||mode==='hunt'){this.goal=null;if(mode==='hunt')this.saw=-9}
    // aim: at them if in sight, else at the tower, else where it is going
    if(this.t>this.next){this.next=this.t+.28;this.ex=(r()+r()-1)*k.wob*1.6;this.ey=(r()+r()-1)*k.wob*.8}
    const point=(x,y,z)=>{const a=x-eye[0],b=y-eye[1],d=z-eye[2];return[Math.atan2(-a,-d),Math.atan2(b,Math.hypot(a,d))]};
    let target=null,ready=false;
    if(see){target=point(q.x-q.vx*.05,q.y+q.tall*.66,q.z-q.vz*.05);ready=q.out<=0&&q.safe<=0&&this.seeing>k.react;look=[target[0]+this.ex,target[1]+this.ey]}
    else if(mode==='siege'&&Math.hypot(p.x-away.x,p.z-away.z)<RULES.reach-.5&&g.trace(eye,(()=>{const[a,b]=point(away.x,2.2,away.z),C=Math.cos(b);return[-Math.sin(a)*C,Math.sin(b),-Math.cos(a)*C]})()).s?.tower===away.i){target=point(away.x,2.2,away.z);look=target;ready=true;go=null}
    else if(go){const n=this.path[Math.min(3,this.path.length-1)];look=[Math.atan2(-(n[0]-p.x),-(n[1]-p.z))+Math.sin(this.t*1.7)*.35,0]}
    if(!look)look=[this.yaw+Math.sin(this.t*.9)*dt*3,0];
    const T=k.turn*dt*(see?1:.7);this.yaw=wrap(this.yaw+clamp(wrap(look[0]-this.yaw),-T,T));this.pitch+=clamp(look[1]-this.pitch,-T,T);
    if(ready&&p.cool<=0&&p.power>=1&&this.t>(this.hold||0)){const e=Math.abs(wrap(look[0]-this.yaw));if(e<.03){c.fire=true;this.hold=this.t+k.pause*(.7+r()*.6)}}
    if(go){const a=go[0]-p.x,b=go[1]-p.z,m=Math.hypot(a,b)||1,s=Math.sin(this.yaw),C=Math.cos(this.yaw);c.x=(a*C-b*s)/m*k.run;c.z=(-a*s-b*C)/m*k.run;
      if(Math.hypot(p.vx,p.vz)<.7){this.stuck+=dt;if(this.stuck>.5){this.stuck=0;this.goal=null;this.side*=-1;this.hop=this.t+.1}}else this.stuck=0}
    c.crouch=this.t<this.duck;c.jump=this.t<this.hop;c.yaw=this.yaw;c.pitch=this.pitch;return c}}
if(typeof module!=='undefined')module.exports={RULES,Game,Bot,SKILL,HALF,grid,rayHit,topAt};
