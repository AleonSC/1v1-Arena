// The rules: moving, shooting, gadgets, fists and rounds. Nothing here draws.
const {sin,cos,hypot,abs,min,max,PI}=Math,clamp=(v,a,b)=>v<a?a:v>b?b:v,wrap=a=>a-2*PI*Math.round(a/2/PI);
const RULES={hp:100,wins:2,flare:80,sprint:8.8,run:5.6,climb:.8};
const GUNS={
  ar:{name:'Assault rifle',slot:0,mag:24,spare:24,dmg:16,rate:.095,auto:1,spread:.022,aim:.0035,kick:.0095,reload:1.6,fall:[24,48,.6],speed:1,loud:1,say:'Good at any range'},
  smg:{name:'SMG',slot:0,mag:30,spare:30,dmg:11.5,rate:.063,auto:1,spread:.03,aim:.013,kick:.0065,reload:1.3,fall:[11,26,.4],speed:1.08,loud:.8,say:'Close up, and you run faster'},
  sniper:{name:'Sniper rifle',slot:0,mag:4,spare:4,dmg:80,rate:1.15,spread:.055,aim:0,kick:.05,reload:2.2,fall:[99,100,1],speed:.95,loud:1.3,head:2,scope:1,say:'One head shot is enough'},
  pistol:{name:'Pistol',slot:1,mag:10,spare:10,dmg:24,rate:.15,spread:.014,aim:.004,kick:.016,reload:1.1,fall:[15,32,.55],speed:1.06,loud:.8,say:'Quick and accurate'},
  shotgun:{name:'Shotgun',slot:1,mag:2,spare:6,dmg:12,pellets:8,rate:.32,spread:.062,aim:.048,kick:.045,reload:1.35,fall:[5,13,.15],speed:1.03,loud:1.2,say:'Two shells, very close'},
  crossbow:{name:'Crossbow',slot:1,mag:1,spare:4,dmg:72,rate:.3,spread:.008,aim:0,kick:.012,reload:.95,bolt:62,fall:[99,100,1],speed:1.04,loud:0,say:'Silent. Pick your bolts back up'},
  fists:{name:'Fists',slot:2,rate:.36,speed:1.12}};
const GADGETS={
  flash:{name:'Flashbang',n:2,say:'Blinds anyone looking at it',lob:1},
  smoke:{name:'Smoke',n:2,say:'Nine seconds of cover',lob:1},
  frag:{name:'Frag grenade',n:2,say:'Goes off after two seconds',lob:1},
  hook:{name:'Grappling hook',n:3,say:'Pulls you to a wall or roof'},
  decoy:{name:'Decoy clone',n:2,say:'Runs, shoots blanks, shows who hits it'},
  shield:{name:'Arm shield',n:1,hp:130,say:'Stops bullets in front. Sidearm only'}};
// how hard each gun keeps heads down, per bullet that passes close
const PIN={ar:.13,smg:.085,sniper:.6,pistol:.17,shotgun:.07,crossbow:.22};
const W=.34,STEP=.46,GRAV=19,LOB=17,LOBG=15;

// ---- the solid world, sorted into squares of 2 m
const cells=new Map(),cellKey=(i,j)=>i*1000+j;
for(const s of solids)for(let i=Math.floor(s.x0/2);i<=Math.floor(s.x1/2);i++)for(let j=Math.floor(s.z0/2);j<=Math.floor(s.z1/2);j++){const k=cellKey(i,j);cells.has(k)?cells.get(k).push(s):cells.set(k,[s])}
// The top of whatever a body standing here would be inside: the highest one, or the lowest one. -1 when free.
function inside(x,y,z,h,w=W,low=false){let t=-1;
  for(let i=Math.floor((x-w)/2);i<=Math.floor((x+w)/2);i++)for(let j=Math.floor((z-w)/2);j<=Math.floor((z+w)/2);j++){const c=cells.get(cellKey(i,j));if(!c)continue;
    for(const s of c)if(x+w>s.x0&&x-w<s.x1&&z+w>s.z0&&z-w<s.z1&&y+h>s.y0&&y<s.y1-1e-4)t=t<0?s.y1:low?min(t,s.y1):max(t,s.y1)}
  return t}
function ray(o,d,far=200){let t=far,n=null,s=null;
  if(d.y<0){const g=-o.y/d.y;if(g>=0&&g<t){t=g;n={x:0,y:1,z:0}}}
  for(const b of solids){let a=0,e=t,m=null;
    for(const k of['x','y','z']){const lo=b[k+'0'],hi=b[k+'1'],q=o[k],v=d[k];if(abs(v)<1e-9){if(q<lo||q>hi){a=1;e=0;break}continue}
      let u=(lo-q)/v,w=(hi-q)/v,g=-1;if(u>w){const r=u;u=w;w=r;g=1}if(u>a){a=u;m={x:0,y:0,z:0};m[k]=g}if(w<e)e=w;if(a>e)break}
    if(a<e&&a<t&&m){t=a;n=m;s=b}}
  return{t,n,s,x:o.x+d.x*t,y:o.y+d.y*t,z:o.z+d.z*t}}
function toward(a,b){const x=b.x-a.x,y=b.y-a.y,z=b.z-a.z,l=hypot(x,y,z)||1e-6;return{x:x/l,y:y/l,z:z/l,l}}
const clear=(a,b)=>{const d=toward(a,b);return ray(a,d,d.l).t>=d.l-.02};
const dirOf=(yaw,pitch)=>({x:-sin(yaw)*cos(pitch),y:sin(pitch),z:-cos(yaw)*cos(pitch)});
// Where along a ray it passes within r of the line a-b. -1 when it does not.
function graze(o,d,far,a,b,r){const ux=d.x,uy=d.y,uz=d.z,vx=b.x-a.x,vy=b.y-a.y,vz=b.z-a.z,wx=o.x-a.x,wy=o.y-a.y,wz=o.z-a.z;
  const B=ux*vx+uy*vy+uz*vz,C=vx*vx+vy*vy+vz*vz,D=ux*wx+uy*wy+uz*wz,E=vx*wx+vy*wy+vz*wz,den=C-B*B;
  let s=C<1e-9?0:den<1e-9?0:(E-B*D)/den;s=clamp(s,0,1);const t=clamp(B*s-D,0,far);if(C>1e-9)s=clamp((E+B*t)/C,0,1);
  const q=hypot(wx+ux*t-vx*s,wy+uy*t-vy*s,wz+uz*t-vz*s);return q<r?max(0,t-Math.sqrt(r*r-q*q)):-1}

function parts(p){const{x,y,z,h}=p,a=p.act,v=(q,w,e)=>({x:q,y:w,z:e});
  if(a&&(a.k==='dive'||a.k==='prone'))return[[v(x+a.dx*.7,y+.42,z+a.dz*.7),v(x+a.dx*.74,y+.42,z+a.dz*.74),.2,1],[v(x-a.dx*.7,y+.3,z-a.dz*.7),v(x+a.dx*.45,y+.35,z+a.dz*.45),.27,0]];
  if(a&&a.k==='slide')return[[v(x-a.dx*.42,y+1,z-a.dz*.42),v(x-a.dx*.44,y+1.02,z-a.dz*.44),.2,1],[v(x+a.dx*.6,y+.2,z+a.dz*.6),v(x,y+.3,z),.25,0],[v(x,y+.3,z),v(x-a.dx*.3,y+.75,z-a.dz*.3),.28,0]];
  return[[v(x,y+h-.19,z),v(x,y+h-.15,z),.19,1],[v(x,y+.3,z),v(x,y+h-.5,z),.29,0]]}
const eyeOf=p=>({x:p.x,y:p.y+max(.45,p.h-.18),z:p.z}),chestOf=p=>({x:p.x,y:p.y+max(.35,p.h*.68),z:p.z});

class Game{
  constructor(kits,seed=1){this.rand=rng(seed);this.kits=kits;this.score=[0,0];this.round=0;this.winner=null;this.events=[];this.next()}
  next(){this.round++;this.phase='count';this.t=2.4;this.time=0;this.lobs=[];this.bolts=[];this.smokes=[];this.decoys=[];const n=this.rand()*3|0;this.p=[0,1].map(i=>this.soldier(i,...SPAWN[i][n]));this.events.push({type:'round',n:this.round})}
  soldier(i,x,z){const k=this.kits[i],gun=g=>({id:g,mag:GUNS[g].mag,spare:GUNS[g].spare});
    return{i,x,y:0,z,vx:0,vy:0,vz:0,h:1.8,yaw:i?PI:0,pitch:0,hp:RULES.hp,ground:true,act:null,wall:null,climb:RULES.climb,step:0,slot:0,guns:[gun(k.guns[0]),gun(k.guns[1]),{id:'fists'}],
      gad:k.gadgets.map(g=>({id:g,n:GADGETS[g].n,hp:GADGETS[g].hp||0,cool:0})),cool:0,load:0,swap:0,bloom:0,kick:0,aim:false,was:{},shield:false,punch:null,combo:0,comboT:0,blind:0,mark:0,supp:0,suppT:9,busy:0,ready:-1,slideCool:0,diveCool:0,dead:false,deadT:0,stats:{shots:0,hits:0,heads:0}}}
  gun(p){return GUNS[p.guns[p.slot].id]}
  foe(p){return this.p[1-p.i]}
  loaded(p,s){const g=p.guns[s];return s===2||g.mag+g.spare>0}

  tick(dt,cs){
    this.t-=dt;
    if(this.phase==='count'){if(this.t<=0){this.phase='live';this.events.push({type:'go'})}else{this.p.forEach((p,i)=>{p.yaw=cs[i].yaw;p.pitch=cs[i].pitch});return}}
    if(this.phase==='over'&&this.t<=0){if(max(...this.score)>=RULES.wins){if(this.winner===null){this.winner=this.score[0]>this.score[1]?0:1;this.events.push({type:'match',i:this.winner})}}else this.next();return}
    if(this.phase==='live'){const w=this.time;this.time+=dt;if(w<RULES.flare&&this.time>=RULES.flare)this.events.push({type:'flare'});if(this.time>=RULES.flare)this.p.forEach(p=>p.mark=.5)}
    for(const p of this.p)p.dead?this.fallen(p,dt):this.act(p,cs[p.i],dt);
    this.gadgets(dt);
    if(this.phase==='live'){const d=this.p.filter(p=>p.dead);if(d.length){this.phase='over';this.t=3.4;const w=d.length===2?null:1-d[0].i;if(w!==null)this.score[w]++;this.events.push({type:'end',i:w})}}
  }
  fallen(p,dt){p.deadT+=dt;p.act=null;p.h=.5;p.vx*=1-4*dt;p.vz*=1-4*dt;this.move(p,dt)}

  act(p,c,dt){
    const hit=k=>c[k]&&!p.was[k],live=this.phase==='live'||p.decoy;
    p.yaw=c.yaw;p.pitch=c.pitch;for(const k of['cool','swap','busy','blind','mark','slideCool','diveCool','kick'])p[k]=max(0,p[k]-dt*(k==='kick'?7:1));p.bloom=max(0,p.bloom-dt*.05);if((p.suppT+=dt)>.45)p.supp=max(0,p.supp-dt*.5);
    const g=this.gun(p),f={x:-sin(p.yaw),z:-cos(p.yaw)};let wx=f.x*c.z-f.z*c.x,wz=f.z*c.z+f.x*c.x;const wl=hypot(wx,wz);if(wl>1){wx/=wl;wz/=wl}
    const sp=hypot(p.vx,p.vz),free=!p.act||p.act.k==='slide'||p.act.k==='dive'||p.act.k==='prone'||p.act.k==='hook';
    p.aim=!!c.aim&&free&&p.swap<=0&&!(p.load>0&&g.scope);
    p.fast=c.sprint&&c.z>.25&&!p.aim&&!p.shield&&p.cool<=0&&p.ready<0&&!p.act;
    let jump=hit('jump');
    // moves
    const a=p.act;
    if(a){a.t+=dt;
      if(a.k==='vault'||a.k==='mantle'){const u=min(1,a.t/a.len),e=u*u*(3-2*u),q=a.k==='mantle'?max(0,(u-.55)/.45):e;p.x=a.x0+(a.x1-a.x0)*q;p.z=a.z0+(a.z1-a.z0)*q;
        p.y=a.over?(u<.5?a.y0+(a.top-a.y0)*sin(u*PI):a.top+(a.y1-a.top)*((u-.5)*2)**2):a.y0+(a.top-a.y0)*(a.k==='mantle'?min(1,u/.6):sin(min(1,u*1.4)*PI/2));p.h=1;
        if(u>=1){p.act=null;p.vx=a.dx*a.speed;p.vz=a.dz*a.speed;p.vy=0;p.ground=!a.over;p.climb=RULES.climb}}
      else if(a.k==='climb'){p.vx=p.vz=0;p.vy=5.8;p.climb-=dt;p.step+=dt*5;const y=p.y;if(this.ledge(p,a.dx,a.dz,2.35)){}else if(inside(p.x,p.y+.06,p.z,1.75)>=0||p.climb<=0||!c.jump||inside(p.x+a.dx*.3,p.y+1,p.z+a.dz*.3,.5)<0){p.act=null;p.vy=2;p.off=a}else this.move(p,dt,true)}
      else if(a.k==='slide'){a.v-=dt*(a.t<.25?2:11);p.vx=a.dx*a.v;p.vz=a.dz*a.v;if(jump&&this.leap(p,a.dx,a.dz)){}else if(jump&&p.ground){p.act=null;p.vy=7;p.ground=false;this.events.push({type:'jump',i:p.i,p})}else if(a.v<4||a.t>.95||hypot(p.vx,p.vz)<2||p.wall)p.act=null}
      else if(a.k==='dive'){if(p.ground&&a.t>.12){p.act={k:'prone',t:0,dx:a.dx,dz:a.dz,v:hypot(p.vx,p.vz)};this.events.push({type:'land',i:p.i,p,hard:1})}}
      else if(a.k==='prone'){a.v=max(0,a.v-26*dt);p.vx=a.dx*a.v;p.vz=a.dz*a.v;if(a.t>.42)p.act=null}
      else if(a.k==='hook'){const d=toward({x:p.x,y:p.y+1.3,z:p.z},a.to);if(a.t<.12)a.out=a.t/.12;else{a.out=1;const v=min(21,9+(a.t-.12)*60);p.vx=d.x*v;p.vy=d.y*v;p.vz=d.z*v;p.ground=false;
          const stuck=a.t>.4&&hypot(p.x-a.lx,p.y-a.ly,p.z-a.lz)<v*dt*.25;a.lx=p.x;a.ly=p.y;a.lz=p.z;
          if(d.l<1.5||stuck||jump||a.t>2){const n=hypot(d.x,d.z)||1;p.act=null;p.climb=RULES.climb;p.hooked=.5;if(!this.ledge(p,d.x/n,d.z/n,2.6)){p.vx*=.55;p.vz*=.55;p.vy=max(p.vy*.4,0)+4.2}jump=false}}}
    }
    if(p.hooked>0)p.hooked-=dt;
    if(!p.act){
      const crouch=c.crouch,top=(p.aim?3.4:p.fast?RULES.sprint:p.shield?4.6:RULES.run)*(crouch&&p.ground?.5:1)*g.speed*(p.load>0&&!p.fast?.92:1),k=p.ground?(wl>.05?58:46):13,tx=wx*top,tz=wz*top,dx=tx-p.vx,dz=tz-p.vz,l=hypot(dx,dz);
      if((p.ground||wl>.05)&&l>1e-4&&!(!p.ground&&sp>top&&dx*p.vx+dz*p.vz>0)){const q=min(1,k*dt/l);p.vx+=dx*q;p.vz+=dz*q}
      const push=wl>.3?[wx/max(wl,1e-6),wz/max(wl,1e-6)]:[f.x,f.z],touch=p.wall&&p.wall.t<.12&&-(p.wall.x*push[0]+p.wall.z*push[1])>.45;
      if(p.ground&&(hit('crouch')||crouch&&p.landed)&&sp>5.4&&p.slideCool<=0){const n=hypot(p.vx,p.vz);p.act={k:'slide',t:0,dx:p.vx/n,dz:p.vz/n,v:max(n,min(n+3.6,12.6))};p.slideCool=1.15;this.events.push({type:'slide',i:p.i,p})}
      else if(hit('dive')&&p.diveCool<=0){const d=wl>.2?[wx/min(1,wl),wz/min(1,wl)]:[f.x,f.z],n=hypot(...d)||1;p.act={k:'dive',t:0,dx:d[0]/n,dz:d[1]/n};p.vx=p.act.dx*10.4;p.vz=p.act.dz*10.4;p.vy=p.ground?4.3:max(p.vy,2.6);p.ground=false;p.diveCool=1.1;this.events.push({type:'dive',i:p.i,p})}
      else if(jump){if(this.leap(p,...push)){}
        else if(p.ground){p.vy=7.2;p.ground=false;this.events.push({type:'jump',i:p.i,p})}
        else if(p.wall&&p.wall.t<.2&&p.air>.15){p.vx=p.wall.x*6.6+wx*2;p.vz=p.wall.z*6.6+wz*2;p.vy=6.8;p.climb=max(p.climb,.25);p.wall=null;this.events.push({type:'jump',i:p.i,p})}}
      else if(touch&&(p.fast&&p.ground&&this.ledge(p,...push,1.4))){}
      else if(touch&&c.jump){if(!this.ledge(p,...push,2.35)&&p.climb>.1&&(!p.ground||p.wall.tall))this.scale(p)}
    }
    p.landed=false;
    if(p.act?.k!=='vault'&&p.act?.k!=='mantle'&&p.act?.k!=='climb'){
      const want=p.act?{slide:.95,dive:.75,prone:.7,hook:1.6}[p.act.k]:c.crouch&&p.ground?1.2:1.8;if(want<p.h)p.h=max(want,p.h-9*dt);else if(want>p.h){const n=min(want,p.h+7*dt);if(inside(p.x,p.y+.01,p.z,n)<0)p.h=n}
      if(p.act?.k!=='hook'||p.act.t<.12)p.vy-=GRAV*dt;this.move(p,dt)}
    if(live&&this.phase==='live')this.hands(p,c,dt,hit);
    for(const k of['jump','crouch','dive','fire','melee','reload','g0','g1'])p.was[k]=c[k]}
  leap(p,x,z){if(this.ledge(p,x,z,p.ground?1.4:2.35))return true;
    if(p.climb>.15){const s=abs(x)>abs(z)?[Math.sign(x),0]:[0,Math.sign(z)];if(inside(p.x+s[0]*.4,p.y+.5,p.z+s[1]*.4,1.6)>=0&&inside(p.x+s[0]*.4,p.y+1.5,p.z+s[1]*.4,.3)>=0&&inside(p.x,p.y+.3,p.z,1.9)<0){p.wall={x:-s[0],z:-s[1],t:0};this.scale(p);return true}}return false}
  scale(p){p.act={k:'climb',t:0,dx:-p.wall.x,dz:-p.wall.z};p.step=0;p.ground=false;this.events.push({type:'climb',i:p.i,p})}
  // Is there an edge ahead to get over or on to, at most `up` above the feet? Then start doing it.
  ledge(p,x,z,up){
    const axes=[[Math.sign(x),0,abs(x)],[0,Math.sign(z),abs(z)]].filter(a=>a[2]>.38).sort((a,b)=>b[2]-a[2]);
    for(const[dx,dz]of axes){const X=p.x+dx*(W+.3),Z=p.z+dz*(W+.3);if(inside(X,p.y+STEP,Z,1.2,.3)<0)continue;
      let y=p.y+.05,ok=false;for(let n=0;n<8;n++){const t=inside(X,y,Z,1,.3,true);if(t<0){ok=true;break}y=t}
      const d=y-p.y;if(!ok||d<=STEP||d>up||y>8.5||inside(p.x,y,p.z,1,.3)>=0)continue;
      let over=null;if(d<=1.4)for(const r of[.95,1.3,1.65,2]){const u=p.x+dx*r,v=p.z+dz*r;if(inside(u,y,v,1)>=0)break;if(inside(u,p.y+.02,v,1)<0){over=[u,v];break}}
      let to=over;if(!to){for(const r of[.78,.62,.9]){if(inside(p.x+dx*r,y,p.z+dz*r,1)<0){to=[p.x+dx*r,p.z+dz*r];break}}if(!to)continue}
      const s=hypot(p.vx,p.vz),tall=d>1.4;p.act={k:tall?'mantle':'vault',t:0,len:tall?.44:over?.3:.26,x0:p.x,y0:p.y,z0:p.z,x1:to[0],z1:to[1],top:y,y1:over?p.y:y,over:!!over,dx,dz,speed:tall?3:max(5.2,s)};p.wall=null;this.events.push({type:'vault',i:p.i,p,tall});return true}
    return false}

  move(p,dt,pin){
    if(p.wall)p.wall.t+=dt;const was=p.ground;
    for(const k of['x','z']){const d=p['v'+k]*dt;if(!d)continue;const n={x:p.x,z:p.z};n[k]+=d;const t=inside(n.x,p.y+.001,n.z,p.h);
      if(t<0)p[k]=n[k];
      else if(p.ground&&t>p.y&&t-p.y<=STEP&&inside(n.x,t,n.z,p.h)<0){p.lift=(p.lift||0)+t-p.y;p.y=t;p[k]=n[k]}
      else{const s=Math.sign(d);p.wall={x:0,z:0,t:0,tall:t-p.y>1.4};p.wall[k]=-s;p['v'+k]=0}}
    const ny=p.y+p.vy*dt;
    if(p.vy>0){if(inside(p.x,ny,p.z,p.h)>=0)p.vy=0;else p.y=ny;p.ground=false}
    else{const t=inside(p.x,ny,p.z,p.h);let on=null;if(t>=0&&t<=p.y+.06)on=t;else if(ny<=0)on=0;else if(was&&p.act?.k!=='hook'){const q=inside(p.x,p.y-STEP,p.z,.2);if(q>=0&&q<=p.y)on=q;else if(p.y<=STEP)on=0}
      if(on!==null){if(!was){p.landed=true;if(p.vy<-3)this.events.push({type:'land',i:p.i,p,hard:p.vy<-11})}if(was&&on!==p.y)p.lift=(p.lift||0)+on-p.y;p.y=on;p.vy=0;p.ground=true;p.climb=RULES.climb;p.air=0}
      else if(t<0){p.y=ny;p.ground=false}else p.vy=0}
    if(!p.ground)p.air=(p.air||0)+dt;
    else if(!p.act){const s=hypot(p.vx,p.vz),o=Math.floor(p.step);p.step+=s*dt/(1.5+s*.09);if(Math.floor(p.step)!==o&&s>2)this.events.push({type:'foot',i:p.i,p,loud:p.fast?1:.4})}}

  // ---- hands: guns, fists and gadgets
  hands(p,c,dt,hit){
    const on=!p.act||p.act.k==='slide'||p.act.k==='dive'||p.act.k==='prone'||p.act.k==='hook';
    if(p.comboT>0&&(p.comboT-=dt)<=0)p.combo=0;
    if(p.punch){p.punch.t+=dt;if(p.punch.t>=.11&&!p.punch.done){p.punch.done=true;this.land(p)}if(p.punch.t>.32)p.punch=null}
    const set=s=>{if(s===p.slot||!p.guns[s]||p.shield&&s===0)return;p.slot=s;p.swap=.26;p.load=0;this.events.push({type:'swap',i:p.i})};
    if(c.slot>=0)set(c.slot);
    let G=p.guns[p.slot],g=GUNS[G.id];
    if(p.slot<2&&!this.loaded(p,p.slot)&&p.cool<=0){const o=1-p.slot;set(this.loaded(p,o)&&!(p.shield&&o===0)?o:2);if(p.slot===2)this.events.push({type:'dry',i:p.i});G=p.guns[p.slot];g=GUNS[G.id]}
    if(p.load>0){p.load-=dt;if(p.load<=0){const n=min(g.mag-G.mag,G.spare);G.mag+=n;G.spare-=n;p.load=0}}
    else if(p.slot<2&&G.spare>0&&p.swap<=0&&p.cool<=0&&(hit('reload')&&G.mag<g.mag||G.mag===0)){p.load=g.reload;this.events.push({type:'load',i:p.i,p,len:g.reload})}
    // gadgets: hold to see the throw, let go to throw
    for(const s of[0,1]){const k='g'+s,q=p.gad[s];q.cool=max(0,q.cool-dt);if(!on||p.busy>0)continue;
      if(GADGETS[q.id].lob){if(c[k]&&q.n>0&&p.ready<0&&hit(k))p.ready=s;if(p.ready===s&&!c[k]){p.ready=-1;q.n--;p.busy=.34;p.threw=this.time;this.lob(p,q.id)}}
      else if(hit(k))this.use(p,q,c)}
    if(p.ready>=0||p.busy>0||!on||p.swap>0)return;
    if(hit('melee')||p.slot===2&&(hit('fire')||c.fire&&p.cool<=0)){if(!p.punch&&p.cool<=0&&!(p.slot===2&&p.aim&&!hit('melee'))){p.combo=p.combo%3+1;p.comboT=1;p.punch={t:0,n:p.combo};p.cool=GUNS.fists.rate;p.load=0;const f=dirOf(p.yaw,0),v=p.act?0:3.4;p.vx+=f.x*v;p.vz+=f.z*v;this.events.push({type:'swing',i:p.i,p})}return}
    if(p.slot===2||p.load>0||p.cool>0||p.punch)return;
    if(G.mag>0&&(g.auto?c.fire:hit('fire')))this.shoot(p,G,g,c)}
  shoot(p,G,g,c){
    G.mag--;p.cool=g.rate;p.stats.shots++;const o=eyeOf(p),at=c.at||(()=>{const d=dirOf(p.yaw,p.pitch);return{x:o.x+d.x*90,y:o.y+d.y*90,z:o.z+d.z*90}})(),D=toward(o,at),wide=((p.aim?g.aim:g.spread)+(g.scope?0:p.bloom)+p.supp*.011)*(p.ground||p.act||p.aim?1:1.5);p.bloom=min(.03,p.bloom+(g.auto?.0022:.004));p.kick=1;
    const ends=[];let got=0,head=false;
    for(let n=0;n<(g.pellets||1);n++){const r=wide*Math.sqrt(this.rand()),a=this.rand()*2*PI,yaw=Math.atan2(-D.x,-D.z)+r*cos(a),pitch=Math.asin(clamp(D.y,-1,1))+r*sin(a),d=dirOf(yaw,pitch);
      if(g.bolt){this.bolts.push({x:o.x,y:o.y,z:o.z,vx:d.x*g.bolt,vy:d.y*g.bolt,vz:d.z*g.bolt,i:p.i,t:0});break}
      const h=this.hitscan(o,d,p,120);this.pass(o,d,h,p,G.id);ends.push({x:h.x,y:h.y,z:h.z,n:h.n,who:h.who});
      if(h.who){const k=clamp((h.t-g.fall[0])/(g.fall[1]-g.fall[0]),0,1),dm=g.dmg*(1-(1-g.fall[2])*k)*(h.head?g.head||1.7:1);if(this.wound(h.who,dm,p,{x:o.x,y:o.y,z:o.z},h.head,d,h)){got+=dm;head=head||h.head}}}
    if(got){p.stats.hits++;if(head)p.stats.heads++}
    this.events.push({type:'shot',i:p.i,p,gun:G.id,ends,loud:g.loud,kick:g.kick})}
  // A bullet that snaps past, or strikes the cover in front, unsettles whoever it was meant for.
  pass(o,d,h,p,id){const q=this.p[1-p.i];if(q.dead||this.phase!=='live')return;const e=eyeOf(q),t=clamp((e.x-o.x)*d.x+(e.y-.25-o.y)*d.y+(e.z-o.z)*d.z,0,h.t);if(t<2)return;const at={x:o.x+d.x*t,y:o.y+d.y*t,z:o.z+d.z*t},m=hypot(at.x-e.x,at.y-e.y+.25,at.z-e.z),k=h.who===q?.6:clamp((2.1-m)/1.4,0,1);if(k<=0)return;
    q.supp=min(1,q.supp+PIN[id]*k*(q.shield?.5:1));q.suppT=0;if(h.who!==q)this.events.push({type:'crack',i:q.i,at,k,gun:id})}
  others(p){return[this.p[1-p.i],...this.decoys.filter(d=>d.i!==p.i)]}
  hitscan(o,d,p,far){const w=ray(o,d,far);let best={t:w.t,n:w.n,who:null};
    for(const q of this.others(p)){if(q.dead)continue;for(const[a,b,r,head]of parts(q)){const t=graze(o,d,best.t,a,b,r);if(t>=0&&t<best.t)best={t,who:q,head:!!head}}}
    return{...best,x:o.x+d.x*best.t,y:o.y+d.y*best.t,z:o.z+d.z*best.t}}
  // True when it did harm.
  wound(q,dm,by,from,head,d,at,how='gun'){
    if(q.dead||this.phase!=='live')return false;
    if(q.decoy){q.gone=true;by.i!==q.i&&(by.mark=3);this.events.push({type:'pop',p:q,i:q.i});return false}
    if(q.shield&&how==='gun'&&d){const f=dirOf(q.yaw,0),S=q.gad.find(g=>g.id==='shield');if(-(d.x*f.x+d.z*f.z)>.3*hypot(d.x,d.z)){S.hp-=dm;this.events.push({type:'block',i:q.i,at});if(S.hp<=0){S.hp=0;S.n=0;q.shield=false;this.events.push({type:'broke',i:q.i,p:q})}return false}}
    if(how==='fist'&&q.slot===2&&q.aim){const f=dirOf(q.yaw,0);if(-(d.x*f.x+d.z*f.z)>.2)dm*=.25}
    q.hp-=dm;this.events.push({type:'hurt',i:q.i,by:by.i,from,dm,head,how,at:at||chestOf(q)});
    if(q.hp<=0){q.hp=0;q.dead=true;q.shield=false;q.act=null;q.ready=-1;q.fall={x:d?.x||0,z:d?.z||1};q.vx+=(d?.x||0)*3;q.vz+=(d?.z||0)*3;this.events.push({type:'down',i:q.i,by:by.i,head,how,p:q})}
    return true}
  land(p){const f=dirOf(p.yaw,0),n=p.punch.n;for(const q of this.others(p)){if(q.dead)continue;const d=toward(p,q);if(d.l>2.15||abs(p.y-q.y)>1.3||(d.x*f.x+d.z*f.z)<.45||!clear(chestOf(p),chestOf(q)))continue;
      const k=n===3?8:2.5;if(!q.decoy&&!q.act){q.vx+=f.x*k;q.vz+=f.z*k}this.wound(q,n===3?36:21,p,{x:p.x,y:p.y+1.3,z:p.z},false,f,chestOf(q),'fist');this.events.push({type:'punch',i:p.i,p,n});return}}
  use(p,q,c){
    if(q.id==='shield'){if(q.n<=0)return;p.shield=!p.shield;p.busy=.2;if(p.shield&&p.slot===0){p.slot=this.loaded(p,1)?1:2;p.load=0;p.swap=.2}this.events.push({type:'shield',i:p.i,up:p.shield})}
    if(q.id==='decoy'&&q.n>0){q.n--;p.busy=.2;const f=dirOf(p.yaw,0),d=Object.assign(this.soldier(p.i,p.x,p.z),{y:p.y,yaw:p.yaw,vx:p.vx,vz:p.vz,ground:p.ground,decoy:true,life:9,slot:p.slot,guns:p.guns.map(g=>({...g})),was:{}});this.decoys.push(d);this.events.push({type:'decoy',i:p.i,p:d})}
    if(q.id==='hook'&&q.n>0&&q.cool<=0){const o=eyeOf(p),d=c.at?toward(o,c.at):dirOf(p.yaw,p.pitch),h=ray(o,d,27);if(h.t>=27||!h.s||h.t<2.5||h.y>9){this.events.push({type:'nohook',i:p.i,far:h.t>=27});return}
      q.n--;q.cool=2;p.shield=false;p.act={k:'hook',t:0,out:0,to:{x:h.x,y:min(h.y,8),z:h.z},dx:d.x,dz:d.z,lx:0,ly:0,lz:0};this.events.push({type:'hook',i:p.i,p,to:p.act.to})}}
  aimLob(p){const o=eyeOf(p),d=dirOf(p.yaw,clamp(p.pitch+.16,-1.4,1.4));return{x:o.x+d.x*.4,y:o.y,z:o.z+d.z*.4,vx:d.x*LOB+p.vx*.3,vy:d.y*LOB,vz:d.z*LOB+p.vz*.3}}
  lob(p,k){this.lobs.push({...this.aimLob(p),k,i:p.i,t:0});this.events.push({type:'throw',i:p.i,p,k})}
  static fly(g,dt){g.vy-=LOBG*dt;let hit=0;for(const k of['x','y','z']){const n={x:g.x,y:g.y,z:g.z},d=g['v'+k]*dt;n[k]+=d;if(n.y<.07||inside(n.x,n.y-.06,n.z,.12,.07)>=0){if(abs(g['v'+k])>1.5)hit=max(hit,abs(g['v'+k]));g['v'+k]*=-.42;for(const o of['x','y','z'])if(o!==k)g['v'+o]*=k==='y'?.72:.85}else g[k]=n[k]}return hit}

  gadgets(dt){
    for(const g of this.lobs){g.t+=dt;const h=Game.fly(g,dt);if(h>2)this.events.push({type:'clink',at:{...g}});
      if(g.t>=(g.k==='frag'?2:g.k==='flash'?1.25:1)){g.gone=true;this.burst(g)}}
    this.lobs=this.lobs.filter(g=>!g.gone);
    for(const b of this.bolts){b.t+=dt;if(b.stuck){const p=this.p[b.i];if(!p.dead&&p.guns[1].id==='crossbow'&&hypot(p.x-b.x,p.z-b.z)<1.1&&b.y>p.y-.6&&b.y<p.y+2.4){b.gone=true;p.guns[1].spare++;this.events.push({type:'pick',i:b.i})}continue}
      b.vy-=6*dt;const v=hypot(b.vx,b.vy,b.vz),d={x:b.vx/v,y:b.vy/v,z:b.vz/v},p=this.p[b.i],h=this.hitscan(b,d,p,v*dt);if(!b.near){const e=eyeOf(this.p[1-b.i]);if(hypot(b.x-e.x,b.y-e.y,b.z-e.z)<1.7&&b.t>.05){b.near=true;const o={x:b.x-d.x*3,y:b.y-d.y*3,z:b.z-d.z*3};this.pass(o,d,{t:3,who:h.who},p,'crossbow')}}
      if(h.who){const ok=this.wound(h.who,GUNS.crossbow.dmg*(h.head?1.7:1),p,{x:p.x,y:p.y+1.5,z:p.z},h.head,d,h);if(ok){p.stats.hits++;if(h.head)p.stats.heads++}b.gone=true;this.events.push({type:'thunk',at:h,body:1})}
      else if(h.t<v*dt-1e-6){Object.assign(b,{x:h.x-d.x*.12,y:h.y-d.y*.12,z:h.z-d.z*.12,stuck:true,d});this.events.push({type:'thunk',at:h,n:h.n})}else{b.x=h.x;b.y=h.y;b.z=h.z}if(b.t>40)b.gone=true}
    this.bolts=this.bolts.filter(b=>!b.gone);
    for(const s of this.smokes)s.t+=dt;this.smokes=this.smokes.filter(s=>s.t<9);
    for(const d of this.decoys){d.life-=dt;const q=this.p[1-d.i],run=d.life>6.6&&!(d.wall&&d.life<8.2&&d.wall.t<.05);if(!run)d.stay=true;const a=toward(eyeOf(d),chestOf(q)),see=d.stay&&this.sees(d,q),yaw=see?d.yaw+wrap(Math.atan2(-a.x,-a.z)-d.yaw)*min(1,8*dt):d.yaw;
      this.act(d,{x:d.stay?(sin(d.life*3)>0?.7:-.7):0,z:d.stay?0:1,sprint:!d.stay,yaw,pitch:see?Math.asin(a.y):0,slot:-1},dt);
      if(see&&d.slot<2&&(d.bang=(d.bang||.5)-dt)<=0){const g=GUNS[d.guns[d.slot].id];d.bang=g.auto?.13:.9;if(this.rand()<.1)d.bang=1;d.kick=1;const o=eyeOf(d),f=dirOf(yaw+(this.rand()-.5)*.09,d.pitch+(this.rand()-.5)*.06),h=ray(o,f,80);this.events.push({type:'shot',i:d.i,p:d,gun:d.guns[d.slot].id,blank:1,loud:g.loud*.9,ends:[h]})}
      if(d.life<=0){d.gone=true;this.events.push({type:'pop',p:d,i:d.i,own:1})}}
    this.decoys=this.decoys.filter(d=>!d.gone)}
  burst(g){const at={x:g.x,y:g.y+.15,z:g.z},p=this.p[g.i];this.events.push({type:g.k,i:g.i,at});
    if(g.k==='smoke'){this.smokes.push({x:g.x,y:g.y+1.1,z:g.z,t:0,r:3.6});return}
    for(const q of[...this.p,...this.decoys]){if(q.dead)continue;const e=eyeOf(q),c=chestOf(q),d=toward(at,c);
      if(g.k==='flash'){if(q.decoy||d.l>26||!clear(at,e)||this.fogged(at,e))continue;const v=toward(e,at),f=dirOf(q.yaw,q.pitch),k=v.x*f.x+v.y*f.y+v.z*f.z;q.blind=max(q.blind,(k>.35?2.8:k>-.2?1.3:.5)*(d.l<14?1:1-(d.l-14)/16));this.events.push({type:'dazed',i:q.i,k:q.blind})}
      else if(d.l<6.6&&(clear(at,c)||clear(at,e))){const k=1-d.l/6.6;if(!q.decoy){q.vx+=d.x*k*9;q.vz+=d.z*k*9;q.vy+=k*4}this.wound(q,min(125,150*k),p,at,false,{x:d.x,y:d.y,z:d.z},c,'frag')}}}
  fogged(a,b){const d=toward(a,b);return this.smokes.some(s=>s.t>.35&&graze(a,d,d.l,s,s,s.r*.86)>=0)}
  sees(p,q){const e=eyeOf(p);if(this.fogged(e,chestOf(q)))return false;const h=parts(q)[0][0];return clear(e,h)||clear(e,chestOf(q))}
}
