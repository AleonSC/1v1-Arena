// The rival. It plays with the same controls as you: it only decides which ones to press.
const LEVELS={easy:{react:.62,err:.075,turn:4.2,settle:.9,trick:.35,fire:.55},normal:{react:.36,err:.045,turn:7,settle:1.5,trick:.65,fire:.78},hard:{react:.2,err:.024,turn:11,settle:2.4,trick:1,fire:1}};
const NAV=(()=>{ // every spot one can stand, a metre apart, and how to get from one to the next
  const at=new Map(),all=[],key=(i,j)=>i*100+j;
  for(let i=0;i<48;i++)for(let j=0;j<60;j++){const x=i-23.5,z=j-29.5,ys=[0];for(const s of cells.get(cellKey(Math.floor(x/2),Math.floor(z/2)))||[])if(!s.edge&&x>s.x0&&x<s.x1&&z>s.z0&&z<s.z1&&s.y1<6.6)ys.push(s.y1);
    const l=[];for(const y of new Set(ys))if(inside(x,y+.01,z,1.7,.3)<0){const n={x,y,z,i,j,id:all.length,to:[]};all.push(n);l.push(n)}at.set(key(i,j),l)}
  const walk=(a,b)=>{let y=a.y;const d=hypot(b.x-a.x,b.z-a.z),n=Math.ceil(d/.12);for(let k=1;k<=n;k++){const x=a.x+(b.x-a.x)*k/n,z=a.z+(b.z-a.z)*k/n;let t=inside(x,y+.01,z,1.7);if(t>=0){if(t-y>STEP||inside(x,t+.01,z,1.7)>=0)return false;y=t}else{const q=inside(x,y-STEP,z,.3);if(q>=0&&q<=y)y=q;else if(y<=STEP)y=0;else return false}}return abs(y-b.y)<.1};
  const low=(a,b)=>{let t=0;for(let k=0;k<=8;k++){const x=a.x+(b.x-a.x)*k/8,z=a.z+(b.z-a.z)*k/8;let y=a.y+.05;for(let n=0;n<5;n++){const q=inside(x,y,z,1,.3,true);if(q<0)break;y=q}if(inside(x,y,z,1,.3)>=0)return 99;t=max(t,y-a.y)}return t};
  for(const a of all)for(let u=-1;u<=1;u++)for(let v=-1;v<=1;v++){if(!u&&!v)continue;const diag=u&&v;for(const b of at.get(key(a.i+u,a.j+v))||[]){const d=b.y-a.y,l=diag?1.414:1;
    if(walk(a,b)){a.to.push([b,l,0]);continue}if(diag)continue;
    if(abs(d)<=STEP){if(low(a,b)<=1.35)a.to.push([b,2,1])}
    else if(d>0&&d<=4.2){if(inside(a.x,a.y+.05,a.z,b.y-a.y+1,.3)<0)a.to.push([b,2.4+d*1.2,2])}
    else if(d<0&&d>-6){if(inside(b.x,b.y+.05,b.z,a.y-b.y+1.2,.3)<0)a.to.push([b,1.4,0]);else if(low(a,b)<=1.35)a.to.push([b,2.6,1])}}}
  // over a thin wall two steps away: windows and low walls
  for(const a of all)for(const[u,v]of[[1,0],[-1,0],[0,1],[0,-1]])if(!(at.get(key(a.i+u,a.j+v))||[]).some(b=>abs(b.y-a.y)<.1))for(const b of at.get(key(a.i+2*u,a.j+2*v))||[])if(abs(b.y-a.y)<=STEP&&low(a,b)<=1.35)a.to.push([b,2.8,1]);
  const nearest=p=>{let best=null,m=1e9;const i=Math.floor(p.x+24),j=Math.floor(p.z+30);for(let r=0;r<4&&!best;r++)for(let u=-r;u<=r;u++)for(let v=-r;v<=r;v++)for(const n of at.get(key(i+u,j+v))||[]){const d=hypot(n.x-p.x,(n.y-p.y)*2.5,n.z-p.z);if(d<m&&n.to.length){m=d;best=n}}return best};
  const path=(p,q,fear)=>{const s=nearest(p),e=nearest(q);if(!s||!e)return[];const g=new Map([[s,0]]),from=new Map(),open=[[0,s]],done=new Set();
    const up=n=>{open.push(n);let i=open.length-1;while(i){const k=i-1>>1;if(open[k][0]<=open[i][0])break;[open[k],open[i]]=[open[i],open[k]];i=k}},pop=()=>{const r=open[0],l=open.pop();if(open.length){open[0]=l;let i=0;for(;;){let k=2*i+1;if(k>=open.length)break;if(k+1<open.length&&open[k+1][0]<open[k][0])k++;if(open[i][0]<=open[k][0])break;[open[k],open[i]]=[open[i],open[k]];i=k}}return r};
    while(open.length){const[,n]=pop();if(n===e)break;if(done.has(n))continue;done.add(n);for(const[b,c,how]of n.to){const v=g.get(n)+c+(fear?fear(b):0);if(v<(g.get(b)??1e9)){g.set(b,v);from.set(b,[n,how]);up([v+hypot(b.x-e.x,b.z-e.z),b])}}}
    if(!from.has(e))return[];const r=[];for(let n=e;n!==s;){const[f,how]=from.get(n);r.unshift({n,how});n=f}return r};
  return{all,path,nearest,walk}})();

class Bot{
  constructor(i,level,rand){this.i=i;this.L=LEVELS[level];this.r=rand;this.reset()}
  reset(){this.path=[];this.plan=0;this.look=0;this.see=null;this.seen=0;this.mem=null;this.memT=99;this.yaw=null;this.pitch=0;this.err=[0,0];this.side=1;this.sideT=0;this.move='';this.stuck=0;this.last=null;this.job=null;this.jobT=2+this.r()*3;this.taps={};this.roam=0;this.bias=null;this.unstick=0;this.pin=0}
  hear(at,sure=1){if(this.see)return;this.mem={x:at.x+(this.r()-.5)*5/sure,y:at.y,z:at.z+(this.r()-.5)*5/sure};this.memT=0;this.plan=0}
  has(p,id){const s=p.gad.findIndex(g=>g.id===id);return s>=0&&p.gad[s].n>0&&p.gad[s].cool<=0?s:-1}
  control(g,dt){
    const p=g.p[this.i],q=g.p[1-this.i],L=this.L,c={x:0,z:0,yaw:p.yaw,pitch:p.pitch,slot:-1};if(this.yaw===null)this.yaw=p.yaw;c.yaw=this.yaw;c.pitch=this.pitch;
    if(g.phase!=='live'||p.dead||q.dead)return c;
    for(const k in this.taps)if((this.taps[k]-=dt)>0)c[k]=true;else delete this.taps[k];
    const tap=(k,t=.06)=>{if(!(k in this.taps)){this.taps[k]=t;c[k]=true}};
    this.memT+=dt;this.jobT-=dt;this.sideT-=dt;this.plan-=dt;
    // eyes
    if((this.look-=dt)<=0){this.look=.07;let best=null,bd=1e9;if(p.blind<.7)for(const f of[q,...g.decoys.filter(d=>d.i!==this.i)]){if(f.dead)continue;const d=toward(p,f),a=abs(wrap(Math.atan2(-d.x,-d.z)-this.yaw));if((a<1.15||d.l<4||f.mark>0)&&g.sees(p,f)){const v=d.l*(f===this.see?.7:1);if(v<bd){bd=v;best=f}}}
      if(best!==this.see){this.see=best;if(best&&this.memT>1.2)this.seen=0;this.err=[(this.r()-.5)*L.err*5,(this.r()-.5)*L.err*3]}}
    const T=this.see;if(T){this.seen+=dt;this.mem={x:T.x,y:T.y,z:T.z,vx:T.vx,vz:T.vz};this.memT=0;this.pin=-1}else{if(this.pin<0)this.pin=GUNS[p.guns[p.slot].id].auto&&p.guns[p.slot].mag>9&&this.seen>.25&&this.r()<L.trick*.6?.5+this.r()*.5:0;this.pin=max(0,this.pin-dt);if(this.memT>1.5)this.seen=0}
    if(q.mark>0&&!T&&this.memT>.6)this.hear(q,8);
    const goal=T||this.mem,d=goal?toward(p,goal):null,dist=d?d.l:99,G=p.guns[p.slot],W0=GUNS[p.guns[0].id],best=g.loaded(p,0)?W0:g.loaded(p,1)?GUNS[p.guns[1].id]:GUNS.fists;
    // which gun
    if(!p.shield&&p.swap<=0&&p.cool<=0){const near=dist<9,side=p.guns[1],empty=p.slot===0&&G.mag===0;if(p.slot===1&&g.loaded(p,0)&&(p.guns[0].mag>0||side.mag===0)&&!(near&&side.id==='shotgun'&&side.mag>0)&&!(near&&W0.scope&&side.mag>0))c.slot=0;else if(p.slot===0&&T&&(side.mag>0)&&(empty||near&&(W0.scope||side.id==='shotgun'&&dist<5.5)))c.slot=1}
    if(!T&&p.slot<2&&G.mag<GUNS[G.id].mag*.45&&G.spare>0&&p.load<=0&&this.memT>.7)tap('reload');
    // aim
    let ty=this.yaw,tp=0;
    if(this.job){const j=this.job;j.t-=dt;ty=j.yaw;tp=j.pitch;c.x=c.z=0;if(j.t<=0&&!j.go){j.go=true;j.t=.12;this.taps['g'+j.slot]=.1;c['g'+j.slot]=true}else if(j.go&&j.t<=0)this.job=null}
    else if(T){const e=eyeOf(p),b=GUNS[G.id].bolt,lead=b?dist/b:.02,h=parts(T)[W0.scope&&p.slot===0&&this.r?0:1],m={x:(h[0].x+h[1].x)/2+T.vx*lead,y:h[0].y*.35+h[1].y*.65+(b?3*lead*lead:0),z:(h[0].z+h[1].z)/2+T.vz*lead},a=toward(e,m),k=Math.exp(-dt*L.settle);
      this.err[0]=this.err[0]*k+(this.r()-.5)*L.err*dt*14*(1+hypot(T.vx,T.vz)*.13);this.err[1]=this.err[1]*k+(this.r()-.5)*L.err*dt*7;const blind=(p.blind>0?6:1)*(1+p.supp*2.6);ty=Math.atan2(-a.x,-a.z)+this.err[0]*blind;tp=Math.asin(a.y)+this.err[1]*blind}
    else if(this.pin>0&&goal){const a=toward(eyeOf(p),{x:goal.x,y:goal.y+1.25,z:goal.z});ty=Math.atan2(-a.x,-a.z)+sin(g.time*9)*.02;tp=Math.asin(a.y)} // keep their head down
    else if(this.path.length){const n=this.path[min(3,this.path.length-1)].n;ty=Math.atan2(-(n.x-p.x),-(n.z-p.z));if(this.memT<2.5&&d&&dist<22)ty=Math.atan2(-d.x,-d.z)}
    const turn=(L.turn*(this.job?1.6:1))*dt;this.yaw+=clamp(wrap(ty-this.yaw)*min(1,dt*16),-turn,turn);this.pitch+=clamp((tp-this.pitch)*min(1,dt*16),-turn,turn);c.yaw=this.yaw;c.pitch=this.pitch;
    // fire
    const off=T?abs(wrap(ty-this.yaw))*dist:9;
    if(T&&!this.job&&this.seen>L.react&&p.ready<0){
      if(p.slot===2){if(dist<2.1&&p.cool<=0&&this.r()<L.fire*dt*14)tap('fire',.04);c.aim=dist<3&&sin(g.time*2.3)>.55}
      else{const gun=GUNS[G.id];c.aim=dist>7&&!(p.act&&p.act.k==='slide')&&(!!gun.scope||this.seen>.3);const steady=gun.scope?this.seen>L.react+.45+p.supp*.7&&p.aim:true;if(off<(gun.pellets?1:gun.scope?.3:.55)&&steady&&dist<(gun.pellets?12:70)&&(gun.auto?sin(g.time*5+this.i)>-.3-L.fire*.6:p.cool<=0&&this.r()<dt*9*L.fire))gun.auto?c.fire=true:tap('fire',.04);
        if(dist<1.9&&p.cool<=0&&this.r()<dt*6*L.fire)tap('melee')}}
    else if(this.pin>0&&!this.job&&p.slot<2&&GUNS[G.id].auto&&p.ready<0&&abs(wrap(ty-this.yaw))<.06&&dist>5&&sin(g.time*5+this.i)>-.2)c.fire=true;
    // gadgets
    if(!this.job&&this.jobT<=0&&!p.act&&p.ground&&p.busy<=0){const hot=this.memT>.35&&this.memT<3.5&&goal&&dist>5&&dist<23;let s;this.jobT=.5;
      const lob=()=>{const v=LOB*LOB,x=dist,dy=(goal.y+.3)-(p.y+1.6),m=v*v-LOBG*(LOBG*x*x+2*dy*v),e=m>0?Math.atan((v-Math.sqrt(m))/(LOBG*x)):.6;return clamp(e-.16,-.6,.8)};
      if(this.r()<L.trick){
        if(hot&&(s=this.has(p,'frag'))>=0||hot&&dist<18&&(s=this.has(p,'flash'))>=0){this.job={slot:s,t:.34,yaw:Math.atan2(-d.x,-d.z),pitch:lob()};this.jobT=5+this.r()*4}
        else if(p.hp<55&&this.memT<2&&dist>6&&(s=this.has(p,'smoke'))>=0){this.job={slot:s,t:.2,yaw:Math.atan2(-d.x,-d.z),pitch:-.55};this.jobT=9}
        else if((p.hp<70||dist>14)&&this.memT<3&&(s=this.has(p,'decoy'))>=0){tap('g'+s);this.jobT=8}
        else if((s=this.has(p,'shield'))>=0){const want=T&&dist<13&&(g.loaded(p,1)||dist<5)&&(p.hp<80||p.guns[0].mag===0);if(want!==p.shield){tap('g'+s);this.jobT=2.5}}
        else if(!T&&(s=this.has(p,'hook'))>=0&&dist>13&&this.r()<.6){const e=eyeOf(p);let b=null,bs=0;for(let k=0;k<26;k++){const a=(goal?Math.atan2(-d.x,-d.z):this.yaw)+(this.r()-.5)*1.5,v=dirOf(a,.1+this.r()*.32),h=ray(e,v,26);if(!h.s||h.s.edge||h.t<9||h.y<2.2||h.n.y)continue;const w=h.t-(h.s.y1-h.y)*2-(goal?hypot(goal.x-h.x,goal.z-h.z)*.5:0);if(!b||w>bs){b={a,p:Math.asin(v.y)};bs=w}}if(b){this.job={slot:s,t:.26,yaw:b.a,pitch:b.p};this.jobT=7}}}}
    // feet
    let wx=0,wz=0,way=null;const range=best===GUNS.fists?1.3:best.scope?26:best===GUNS.smg||best===GUNS.shotgun?6.5:14,inFight=T&&dist<range*1.35&&abs(T.y-p.y)<4;
    if(inFight&&p.slot<2||inFight&&dist<1.5){this.path=[];if(this.sideT<=0){this.side=this.r()<.5?-1:1;this.sideT=.45+this.r()*.9;const u=this.r();if(this.seen>L.react&&u<.2*L.trick+.04)this.taps.dive=.05;else if(u<.42*L.trick+.05)this.move='slide';else if(u<.55*L.trick)tap('jump',.05)}
      const fx=d.x,fz=d.z,n=dist<range*.55?-.7:dist>range?.8:0;wx=-fz*this.side+fx*n;wz=fx*this.side+fz*n;if(p.wall&&p.wall.t<.05&&this.sideT<.4)this.side*=-1,this.sideT=.6;
      if(this.move==='slide'){c.sprint=true;if(hypot(p.vx,p.vz)>5.4){tap('crouch',.3);this.move=''}}}
    else{
      if(this.plan<=0&&p.ground&&!p.act){this.plan=T||this.memT<4?.7:1.4;let to=goal;if(!goal||this.memT>5||!T&&dist<2.5){if((this.roam-=1)<=0||!this.spot||hypot(this.spot.x-p.x,this.spot.z-p.z)<3){this.roam=3;const w=g.time>30?5:11;this.spot={x:clamp(q.x+(this.r()-.5)*w*2,-23,23),y:q.y,z:clamp(q.z+(this.r()-.5)*w*2,-29,29)}}to=this.spot}
        if(!this.bias)this.bias=[this.r()*6,this.r()*6];const b=this.bias;this.path=NAV.path(p,to,n=>.5+.5*sin(n.x*.3+b[0])*cos(n.z*.25+b[1]))}
      while(this.path.length){const n=this.path[0].n;if(hypot(n.x-p.x,n.z-p.z)<(this.path[0].how?.42:.55)&&abs(n.y-p.y)<.8)this.path.shift();else break}
      if(p.ground&&!p.act&&(this.cutT=(this.cutT||0)-dt)<=0){this.cutT=.2;for(let k=min(6,this.path.length-1);k>0;k--)if(this.path.slice(0,k+1).every(s=>!s.how)&&NAV.walk(p,this.path[k].n)){this.path.splice(0,k);break}}
      way=this.path[0];if(way){wx=way.n.x-p.x;wz=way.n.z-p.z;c.sprint=!(T&&dist<range*1.6);const close=hypot(wx,wz);if(way.how&&close<1.7||way.n.y>p.y+STEP&&close<1.3){c.jump=true}
        if(!T&&c.sprint&&p.fast&&this.path.length>5&&this.path.slice(0,5).every(s=>!s.how)&&this.r()<dt*.45)tap('crouch',.3)}}
    const l=hypot(wx,wz);if(l>.05&&!this.job){wx/=l;wz/=l;if(this.unstick>0){this.unstick-=dt;const a=wx;wx=-wz*this.side;wz=a*this.side}const f={x:-sin(c.yaw),z:-cos(c.yaw)};c.z=wx*f.x+wz*f.z;c.x=-wx*f.z+wz*f.x;
      if(p.act?.k==='climb')c.jump=true;
      if((this.stuck+=dt)>.7){this.stuck=0;if(this.last&&hypot(p.x-this.last.x,p.y-this.last.y,p.z-this.last.z)<.45&&!inFight){tap('jump',.5);this.plan=0;if((this.fails=(this.fails||0)+1)%2===0){this.unstick=.45;this.side*=-1}}else this.fails=0;this.last={x:p.x,y:p.y,z:p.z}}}
    return c}
}
