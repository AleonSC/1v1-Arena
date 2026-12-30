// Puts it together: controls, camera, what is on the screen, sounds, menus.
{
const $=i=>document.getElementById(i),calm=matchMedia('(prefers-reduced-motion:reduce)').matches;
const store={get(k,d){try{return JSON.parse(localStorage.getItem('lasertag.'+k))??d}catch{return d}},set(k,v){try{localStorage.setItem('lasertag.'+k,JSON.stringify(v))}catch{}}};

// ---- letters
const wide=(s,h)=>[...s].reduce((w,c)=>w+(FONT[c]||FONT[' '])[0],0)*h/21;
function say(b,s,x,y,h,c,anchor=0,i=1,w=1.9){const k=h/21;x-=wide(s,h)*anchor;for(const q of s){const g=FONT[q]||FONT[' '];for(const p of g[1])for(let j=0;j+3<p.length;j+=2)line(b,[x+p[j]*k,y+p[j+1]*k],[x+p[j+2]*k,y+p[j+3]*k],c,i,w);x+=g[0]*k}}
for(const e of document.querySelectorAll('[data-v]'))word(e);
function word(e,s=e.dataset.v){const w=wide(s,21);let x=2,d='';for(const q of s){const g=FONT[q]||FONT[' '];for(const p of g[1]){d+='M';for(let j=0;j<p.length;j+=2)d+=(x+p[j]).toFixed(1)+' '+(p[j+1]+3)+(j+2<p.length?'L':'')}x+=g[0]}
  e.innerHTML=`<svg viewBox="0 0 ${w+4} 30" aria-hidden="true"><path d="${d}"/></svg>`;const t=document.createElement('span');t.className='sr';t.textContent=s;e.append(t)}

// ---- sound: all made here
const sound={on:store.get('sound',true),start(){try{this.c??=new(self.AudioContext||self.webkitAudioContext)();this.c.resume();if(!this.g){this.g=this.c.createGain();this.g.gain.value=.32;const k=this.c.createDynamicsCompressor();this.g.connect(k);k.connect(this.c.destination);const n=this.n=this.c.createBuffer(1,this.c.sampleRate,this.c.sampleRate),d=n.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1}}catch{}},
  to(vol,pan){const c=this.c,g=c.createGain();g.gain.value=vol;if(c.createStereoPanner){const p=c.createStereoPanner();p.pan.value=clamp(pan||0,-.9,.9);g.connect(p);p.connect(this.g)}else g.connect(this.g);return g},
  tone(f0,f1,len,{type='square',vol=.3,pan=0,at=0}={}){if(!this.on||!this.c||!this.g)return;const c=this.c,t=c.currentTime+at,o=c.createOscillator(),g=this.to(1,pan),e=c.createGain();o.type=type;o.frequency.setValueAtTime(f0,t);o.frequency.exponentialRampToValueAtTime(Math.max(20,f1),t+len);e.gain.setValueAtTime(vol,t);e.gain.exponentialRampToValueAtTime(.0008,t+len);o.connect(e);e.connect(g);o.start(t);o.stop(t+len+.02)},
  hiss(f,len,{vol=.3,pan=0,q=1,at=0}={}){if(!this.on||!this.c||!this.g)return;const c=this.c,t=c.currentTime+at,s=c.createBufferSource(),b=c.createBiquadFilter(),e=c.createGain();s.buffer=this.n;b.type='bandpass';b.frequency.value=f;b.Q.value=q;e.gain.setValueAtTime(vol,t);e.gain.exponentialRampToValueAtTime(.0008,t+len);s.connect(b);b.connect(e);e.connect(this.to(1,pan));s.start(t,Math.random()*.5,len+.05)}};

// ---- the picture
let screen;try{screen=new Screen($('view'))}catch(e){$('menu').innerHTML='<p>This game needs WebGL 2, which this browser does not offer.</p>';throw e}
const SKY=screen.batch('line',1),FLOOR=screen.batch('line',1),GROUND=screen.batch('fill',1),BODY=screen.batch('fill'),LINES=screen.batch('line'),GUNF=screen.batch('fill'),GUNL=screen.batch('line'),HUD=screen.batch('line');
{const r=rng(5),F=[.13,.33,1],S=600,round=(a,h)=>[Math.cos(a)*S,h,Math.sin(a)*S];
  for(let i=0;i<260;i++){const a=r()*6.283,e=.12+r()*1.2,c=Math.cos(e)*S,p=[Math.cos(a)*c,Math.sin(e)*S,Math.sin(a)*c];line(SKY,p,[p[0]+.01,p[1],p[2]],[.6,.72,1],.3+r()*.9,1+r()*.6)}
  let h=[],a=0;while(a<6.2){h.push([a,8+r()*46]);a+=.06+r()*.1}h.forEach((p,i)=>{const q=h[(i+1)%h.length];line(SKY,round(...p),round(q[0],q[1]),F,.8);if(i%3===0)line(SKY,round(...p),round(p[0]+.03,0),F,.35)});for(let i=0;i<64;i++)line(SKY,round(i/64*6.283,0),round((i+1)/64*6.283,0),F,.7);
  const moon=(u,v)=>{const A=-1.18+u,E=.34+v;return[Math.cos(A)*Math.cos(E)*S,Math.sin(E)*S,Math.sin(A)*Math.cos(E)*S]},ring=(u,v,R,n)=>{for(let i=0;i<n;i++){const q=i/n*6.283,w=(i+1)/n*6.283;line(SKY,moon(u+Math.cos(q)*R*1.05,v+Math.sin(q)*R),moon(u+Math.cos(w)*R*1.05,v+Math.sin(w)*R),[.8,.86,1],.75)}};ring(0,0,.095,28);ring(-.03,.024,.023,8);ring(.036,-.02,.032,8);ring(-.02,-.052,.013,7);
  for(let i=-36;i<=36;i++)for(let j=-6;j<6;j++){const x=i*2,z=j*12;line(FLOOR,[x-1,0,z],[x-1,0,z+12],F,.62,1.1);line(FLOOR,[z,0,x-1],[z+12,0,x-1],F,.62,1.1)}
  const[X,Z]=HALF,post=[];for(let i=0;i<=10;i++){post.push([-X+i*X/5,-Z],[-X+i*X/5,Z])}for(let i=1;i<12;i++){post.push([-X,-Z+i*Z/6],[X,-Z+i*Z/6])}for(const[x,z]of post)line(FLOOR,[x,0,z],[x,1.15,z],[.3,.5,1],1.1,1.3);
  for(const y of[.6,1.15])for(const[a,b]of[[[-X,-Z],[X,-Z]],[[X,-Z],[X,Z]],[[X,Z],[-X,Z]],[[-X,Z],[-X,-Z]]])for(let i=0;i<6;i++)line(FLOOR,mix([a[0],y,a[1]],[b[0],y,b[1]],i/6),mix([a[0],y,a[1]],[b[0],y,b[1]],(i+1)/6),[.3,.5,1],1.1,1.3)}

const RED={suit:[1,.2,.3],skin:[1,.84,.25],hair:[1,.52,.12],white:[1,1,1]},BLU={suit:[.25,.6,1],skin:[1,.84,.25],hair:[.13,.88,1],white:[1,1,1]},PAIR=[[.29,.66,1],[1,.22,.32]],W=[1,1,1],G=COL.green,Y=COL.yellow;
let game,bots,mode='menu',level=store.get('level','normal'),speed=store.get('speed',1),beams=[],bits=[],rings=[],notes=[],hurt=0,shake=0,from=null,clock=0,left=0,old=null,blip=null,lastFoot=0;
const key={},me={yaw:0,pitch:0,tap:-9,down:false,jump:false,crouch:false,x:0,z:0};let kind='key';
function fresh(demo){game=new Game(Math.random()*1e9|0);bots=[demo?new Bot(0,'normal',game.rand):null,new Bot(1,demo?'normal':level,game.rand)];if(demo)game.count=0;me.yaw=me.pitch=0;me.crouch=false;me.tap=-9;beams=[];bits=[];rings=[];notes=[];hurt=shake=0;from=null;old=null;blip=null;left=0}

const pan=p=>{const q=game.p[0],a=Math.atan2(-(p[0]-q.x),-(p[2]-q.z))-q.yaw;return-Math.sin(a)*.8},near=p=>1/(1+Math.hypot(p[0]-game.p[0].x,p[2]-game.p[0].z)/9);
function burst(at,c,n,v=4,n3){for(let i=0;i<n;i++){const a=Math.random()*6.283,u=Math.random()*2-1,s=Math.sqrt(1-u*u),k=v*(.35+Math.random());let d=[Math.cos(a)*s*k,u*k+1,Math.sin(a)*s*k];if(n3){const q=d[0]*n3[0]+d[1]*n3[1]+d[2]*n3[2];if(q<0)d=d.map((x,j)=>x-2*q*n3[j])}bits.push({p:at.slice(),v:d,c:Math.random()<.4?W:c,t:0,life:.25+Math.random()*.35})}}
const note=(s,c,len=1.5,h=70)=>{notes=[{s,c,t:0,len,h}]};
function events(){const live=mode==='play';for(const e of game.events.splice(0)){const q=e.at||[game.p[e.i]?.x||0,0,game.p[e.i]?.z||0],mine=e.i===0,P=live&&!mine?pan(q):0,V=live?(mine?1:near(q)):0;
  if(e.type==='shot'){const a=muzzle[e.i]||game.p[e.i].eye;beams.push({a:a.slice(),b:e.at,c:PAIR[e.i],t:0,i:e.i});if(!e.far)burst(e.at,PAIR[e.i],e.tag?26:9,e.tag?5.5:3.2,e.n);if(!mine)blip={x:game.p[1].x,z:game.p[1].z,t:1.6};
    if(live){sound.tone(mine?1900:1500,mine?170:120,.2,{vol:.34*(mine?1:.35+V),pan:mine?.15:pan([a[0],0,a[2]])});sound.tone(mine?950:700,80,.24,{type:'sawtooth',vol:.14*(mine?1:.35+V),pan:P})}if(mine&&live&&!calm)shake=Math.max(shake,.12)}
  if(!live)continue;
  if(e.type==='tag'){rings.push({p:e.at,c:PAIR[e.i],t:0});if(mine){note('TAGGED',Y);[880,1175,1760].forEach((f,i)=>sound.tone(f,f,.11,{vol:.22,at:i*.06}))}else{hurt=1;shake=calm?0:.6;from=e.from;left=RULES.out;sound.tone(420,45,.7,{type:'sawtooth',vol:.4});sound.hiss(900,.35,{vol:.35})}}
  if(e.type==='chip'){rings.push({p:e.at,c:PAIR[1-e.i],t:0});sound.tone(mine?620:300,mine?760:200,.12,{type:'triangle',vol:.35});if(!mine)note('YOUR TOWER IS UNDER FIRE',COL.red,1.4,38)}
  if(e.type==='tower'){const T=game.towers[1-e.i];for(let y=.5;y<4;y+=.7)burst([T.x,y,T.z],PAIR[1-e.i],16,7);note(mine?'TOWER DOWN  +3':'YOU LOST YOUR TOWER',mine?Y:COL.red,2,60);sound.hiss(300,.9,{vol:.6,q:.5});(mine?[523,659,784,1047]:[392,330,262,196]).forEach((f,i)=>sound.tone(f,f,.16,{vol:.22,at:i*.09}))}
  if(e.type==='far'&&mine)note(e.down?'THEIR TOWER IS DOWN':'TOO FAR: STEP INSIDE THE RED RING',COL.red,1.4,36);
  if(e.type==='empty'&&mine){note('NO POWER',COL.red,1,46);sound.tone(130,110,.09,{vol:.25})}
  if(e.type==='fill'&&mine)sound.tone(e.full?1320:520+game.p[0].power*50,e.full?1320:600+game.p[0].power*50,e.full?.2:.07,{type:'triangle',vol:.22});
  if(e.type==='back'&&mine){note('BACK ON',G,.9,56);sound.tone(300,1200,.25,{type:'triangle',vol:.3})}
  if(e.type==='tick')sound.tone(440,440,.12,{vol:.2});if(e.type==='go'){note('GO',G,.8,110);sound.tone(880,880,.35,{vol:.25})}
  if(e.type==='hurry')sound.tone(1000,1000,.05,{vol:.2});if(e.type==='last')note('NEXT POINT WINS',Y,2.4,64);
  if(e.type==='foot')sound.hiss(mine?210:320,.07,{vol:mine?.12:.5*V*V+.04,pan:P,q:.8});if(e.type==='jump'&&mine)sound.hiss(500,.09,{vol:.08});if(e.type==='land')sound.hiss(150,.12,{vol:.28*(mine?1:V),pan:P});
  if(e.type==='over'){const w=e.i===0;(w?[523,659,784,1047,1319]:[523,466,392,311]).forEach((f,i)=>sound.tone(f,f,.24,{vol:.22,at:.15+i*.13}));setTimeout(()=>mode==='play'&&show('end'),1500)}}}

let muzzle=[];
function draw(dt,mixin){
  const p=game.p[0],q=game.p[1],L=(a,b)=>a+(b-a)*mixin,at=i=>{const o=old?.[i]||game.p[i],n=game.p[i];return Object.assign(Object.create(n),{x:L(o.x,n.x),y:L(o.y,n.y),z:L(o.z,n.z),step:L(o.step,n.step),tall:n.tall})},A=at(0),B=at(1);
  for(const b of[BODY,LINES,GUNF,GUNL,HUD])b.n=0;const playing=mode!=='menu';let cam;
  shake=Math.max(0,shake-dt*2.2);const sh=shake*shake*.05,J=()=>(Math.random()-.5)*sh;
  if(playing){const go=p.ground?Math.min(1,Math.hypot(p.vx,p.vz)/6):0,b=calm?0:go;cam={at:[A.x,A.y+A.tall-.14+Math.abs(Math.sin(A.step/1.55*Math.PI))*.045*b,A.z],yaw:(game.over===null?me.yaw:p.yaw)+J(),pitch:(game.over===null?me.pitch:p.pitch)+J(),fov:1.12}}
  else{const t=calm?.6:clock*.09+.5,R=21,x=Math.sin(t)*R,z=Math.cos(t)*R*1.1,y=5.2;cam={at:[x,y,z],yaw:Math.atan2(x,z)+(innerWidth>900?.26:0),pitch:-.17,fov:.95}}
  screen.begin(cam);
  for(const s of game.solids){let c=s.col,k=.95;if(s.tower!==undefined){const T=game.towers[s.tower];k=T.down>0?.14+.08*Math.random():.95+T.flash*2.2}k+=s.flash*1.3;for(const f of s.faces)face(BODY,f,c,.010+s.flash*.03);for(const e of s.edges)line(LINES,e[0],e[1],c,k,1.5)}
  for(const T of game.towers){const n=40,c=PAIR[T.i];for(let i=0;i<n;i++)for(const[r,k]of T.i===0||!playing?[[RULES.ring,.7]]:[]){const a=i/n*6.283,b=(i+1)/n*6.283;line(LINES,[T.x+Math.cos(a)*r,.02,T.z+Math.sin(a)*r],[T.x+Math.cos(b)*r,.02,T.z+Math.sin(b)*r],c,k*(T.i===0&&p.power<3?1.1+.6*Math.sin(clock*7):1),1.3)}
    if(T.i===1&&playing)for(let i=0;i<72;i+=2){const a=i/72*6.283,b=(i+1)/72*6.283,r=RULES.reach,u=[T.x+Math.cos(a)*r,.02,T.z+Math.sin(a)*r],v=[T.x+Math.cos(b)*r,.02,T.z+Math.sin(b)*r];if(Math.abs(u[0])<HALF[0]&&Math.abs(v[0])<HALF[0]&&u[2]>-HALF[1])line(LINES,u,v,c,.75,1.3)}
    if(T.down<=0)for(let i=0;i<T.hp;i++){const a=clock*.9+i/RULES.hits*6.283,r=.62,y=2.3;line(LINES,[T.x+Math.cos(a)*r,y-.22,T.z+Math.sin(a)*r],[T.x+Math.cos(a)*r,y+.22,T.z+Math.sin(a)*r],W,1.1,1.8)}}
  const pen=new Pen(BODY,LINES);const body=(P,o,i)=>{fighter(pen,P,o,clock);const M=place([P.x,P.y,P.z],P.yaw);muzzle[i]=M([.07,1.38-(1.75-P.tall)*.72+Math.sin(P.pitch)*.45,-.78])};
  body(B,RED,1);if(!playing)body(A,BLU,0);
  if(playing){const M=place(cam.at,cam.yaw,cam.pitch),go=p.ground?Math.min(1,Math.hypot(p.vx,p.vz)/6):0,f=A.step/1.55*Math.PI,off=p.out>0?-.16:0,G0=place([.20+Math.cos(f)*.008*go,-.205+Math.abs(Math.sin(f))*.012*go+off,-.40+p.kick*.05],.045,.035+p.kick*.07-(p.out>0?.4:0));
    const g=new Pen(GUNF,GUNL);g.m=v=>M(G0(v.map(x=>x*.92)));g.w=1.7;g.k=p.out>0?.3:.95;phaser(g,COL.cyan,W,p.out>0?0:p.power/10,0);muzzle[0]=M(G0(MUZZLE))}
  beams=beams.filter(b=>(b.t+=dt)<.2);for(const b of beams){const k=1-b.t/.2;line(LINES,b.a,b.b,b.c,1.7*k,2.4+1.6*k);line(LINES,b.a,b.b,W,.9*k*k,1.3)}
  bits=bits.filter(b=>(b.t+=dt)<b.life);for(const b of bits){b.v[1]-=9*dt;const o=b.p.slice();for(let i=0;i<3;i++)b.p[i]+=b.v[i]*dt;if(b.p[1]<.02){b.p[1]=.02;b.v[1]*=-.5}line(LINES,b.p,b.p.map((v,i)=>v-b.v[i]*.03),b.c,1.6*(1-b.t/b.life),1.5)}
  rings=rings.filter(r=>(r.t+=dt)<.45);for(const r of rings){const k=r.t/.45,R=.15+k*1.1,u=screen.R;for(let i=0;i<16;i++){const e=(a,s)=>[0,1,2].map(j=>r.p[j]+(u[0][j]*Math.cos(a)+u[1][j]*Math.sin(a))*s),a=i/16*6.283;line(LINES,e(a,R*.55),e(a,R*(i%2?1.25:.9)),i%2?W:r.c,2*(1-k),1.7)}}
  screen.fills(BODY);screen.lines(SKY);screen.lines(FLOOR,{fade:1});screen.lines(LINES);screen.fills(GUNF,1);screen.lines(GUNL,{near:1});
  const VH=Math.max(1080,1180*screen.h/screen.w),VW=VH*screen.w/screen.h;if(playing)hud(VW,VH,dt);screen.lines(HUD,{hud:[VW,VH]});
  hurt=Math.max(0,hurt-dt*1.6);screen.end({keep:calm?0:Math.exp(-dt/.012),dim:playing&&p.out>0?1:0,hurt:playing?hurt:0,bulge:1})}

function hud(w,h,dt){const p=game.p[0],q=game.p[1],b=HUD,m=Math.round,B=PAIR[0],R=PAIR[1],x0=66,x1=w-66;
  say(b,'YOU',x0,56,32,B);say(b,String(p.score),x0,106,82,B,0,1.1,2.6);say(b,'RIVAL',x1,56,32,R,1);say(b,String(q.score),x1,106,82,R,1,1.1,2.6);
  for(const[T,x,s,c]of[[game.towers[0],x0+4,1,B],[game.towers[1],x1-4,-1,R]]){if(T.down>0)say(b,'TOWER '+Math.ceil(T.down),x,214,20,c,s<0?1:0,.6,1.4);else for(let i=0;i<RULES.hits;i++){const u=x+s*i*24;const on=i<T.hp;line(b,[u,212],[u,236],c,on?1+T.flash:.16,on?3:1.4)}}
  const t=Math.ceil(game.time),late=t<=10&&!game.last;say(b,game.last?'NEXT POINT':(t/60|0)+':'+String(t%60).padStart(2,'0'),w/2,52,game.last?40:62,late?COL.red:G,.5,late?1.2+.6*Math.sin(clock*12):1,2.3);
  // the little map: towers always, the rival only when they shoot, run close by or stand in the open
  const X=w/2,Y0=196,r=56,k=r/26,s=Math.sin(me.yaw),c=Math.cos(me.yaw),put=(x,z)=>{const a=x-p.x,d=z-p.z;let u=(a*c-d*s)*k,v=(a*s+d*c)*k;const l=Math.hypot(u,v);if(l>r-5){u*=(r-5)/l;v*=(r-5)/l}return[X+u,Y0+v]};
  for(let i=0;i<24;i++)line(b,[X+Math.cos(i/24*6.283)*r,Y0+Math.sin(i/24*6.283)*r],[X+Math.cos((i+1)/24*6.283)*r,Y0+Math.sin((i+1)/24*6.283)*r],G,.4,1.2);line(b,[X,Y0-7],[X-5,Y0+5],B,1);line(b,[X,Y0-7],[X+5,Y0+5],B,1);line(b,[X-5,Y0+5],[X+5,Y0+5],B,1);const sw=clock*2.4;line(b,[X,Y0],[X+Math.sin(sw)*r,Y0-Math.cos(sw)*r],G,.3,1.1);
  for(const T of game.towers){const[u,v]=put(T.x,T.z),c=PAIR[T.i],z=5;[[-z,-z,z,-z],[z,-z,z,z],[z,z,-z,z],[-z,z,-z,-z]].forEach(l=>line(b,[u+l[0],v+l[1]],[u+l[2],v+l[3]],c,T.down>0?.2:.8,1.2))}
  if(blip&&(blip.t-=dt)>0){const[u,v]=put(blip.x,blip.z);line(b,[u-.1,v],[u+.1,v],R,Math.min(1,blip.t)*2.2,5)}
  if(game.p[1].seen>0&&Math.hypot(q.x-p.x,q.z-p.z)<11||(lastFoot+=dt)>.15){if(lastFoot>.15){lastFoot=0;if(Math.hypot(q.x-p.x,q.z-p.z)<9&&Math.hypot(q.vx,q.vz)>3||game.sees(p.eye,q.chest))blip={x:q.x,z:q.z,t:.6}}}
  // power
  const y=h-126,low=p.power<3;say(b,low?game.atHome(p)?'POWER':'POWER LOW: GO TO YOUR TOWER':'POWER',x0,y,25,low?COL.red:B,0,low?1+.5*Math.sin(clock*9):1,1.7);for(let i=0;i<10;i++){const u=x0+i*31,v=y+42,c=low?COL.red:B;for(const l of[[0,0,20,0],[20,0,20,30],[20,30,0,30],[0,30,0,0]])line(b,[u+l[0],v+l[1]],[u+l[2],v+l[3]],c,i<p.power?.9:.3,1.4);if(i<p.power)for(const j of[5,10,15])line(b,[u+j,v+4],[u+j,v+26],c,.95,1.7)}
  // crosshair, filled in while you may shoot
  const cx=w/2,cy=h/2,o=p.cool>0?15:9,cc=p.out>0?[.4,.4,.4]:q.out<=0&&p.power>0?G:[.6,.7,.8];for(const[u,v]of[[1,0],[-1,0],[0,1],[0,-1]])line(b,[cx+u*o,cy+v*o],[cx+u*(o+16),cy+v*(o+16)],cc,1,1.9);line(b,[cx-.1,cy],[cx+.1,cy],W,.8,1.6);
  if(p.out>0){say(b,"YOU'RE OUT",cx,h*.31,64,COL.red,.5,1.2,2.6);say(b,'RUN FOR COVER  '+Math.ceil(p.out),cx,h*.31+88,34,W,.5,1.3,1.9);if(from){const a=Math.atan2(-(from[0]-p.x),-(from[1]-p.z))-me.yaw,u=-Math.sin(a),v=-Math.cos(a),r=170;for(const d of[-.16,.16]){const t=Math.atan2(v,u)+d;line(b,[cx+u*(r+34),cy+v*(r+34)],[cx+Math.cos(t)*r,cy+Math.sin(t)*r],COL.red,1.4,2.8)}}}
  else for(const n of notes){n.t+=dt;if(n.t<n.len){const k=Math.min(1,(n.len-n.t)*4),z=n.h*(1+Math.max(0,.12-n.t)*3),hh=Math.min(z,z*(w-160)/wide(n.s,z));say(b,n.s,cx,h*.33-hh/2,hh,n.c,.5,1.15*k,hh>50?2.6:1.9)}}
  if(game.count>0&&game.over===null){say(b,String(Math.ceil(game.count)),cx,h*.27,150,Y,.5,1.2,3.4)}
  if(game.over!==null){const s=game.over===0?'YOU WIN':'RIVAL WINS';say(b,s,cx,h*.3,110,game.over===0?G:COL.red,.5,1.2,3.2)}}

// ---- controls
const cv=$('view'),KEYS={KeyW:'f',ArrowUp:'f',KeyS:'b',ArrowDown:'b',KeyA:'l',ArrowLeft:'l',KeyD:'r',ArrowRight:'r',Space:'jump',KeyC:'crouch',ControlLeft:'crouch',ShiftLeft:'crouch'};
function used(k){if(kind!==k){kind=k;document.body.dataset.input=k}}
function lock(){if(kind==='touch'||document.pointerLockElement)return;try{const r=cv.requestPointerLock?.({unadjustedMovement:true});r?.catch?.(()=>{try{cv.requestPointerLock()?.catch?.(()=>{})}catch{}})}catch{}}
addEventListener('keydown',e=>{if(e.target.matches?.('input'))return;used('key');if(mode==='play'&&(KEYS[e.code]||e.code==='KeyF')){e.preventDefault();if(e.code==='KeyF'&&!e.repeat)me.tap=clock;key[KEYS[e.code]]=1}if((e.code==='Escape'||e.code==='KeyP')&&!e.repeat){if(mode==='play')show('pause');else if(mode==='pause')play()}});
addEventListener('keyup',e=>{if(KEYS[e.code])key[KEYS[e.code]]=0});addEventListener('blur',()=>{for(const k in key)key[k]=0;if(mode==='play'&&!self.KEEP)show('pause')});
let locked=false;document.addEventListener('pointerlockchange',()=>{const now=!!document.pointerLockElement;if(locked&&!now&&mode==='play'&&game.over===null)show('pause');locked=now});
addEventListener('mousemove',e=>{if(mode!=='play'||kind==='touch')return;used('key');look(e.movementX*.0021,e.movementY*.0021)});
function look(x,y){if(game.over!==null)return;me.yaw=wrap(me.yaw-x*speed);me.pitch=clamp(me.pitch-y*speed,-1.4,1.4)}
cv.addEventListener('mousedown',e=>{if(mode!=='play'||kind==='touch')return;if(e.button===0){if(!document.pointerLockElement)lock();me.tap=clock}});cv.addEventListener('contextmenu',e=>e.preventDefault());
const fingers=new Map();
addEventListener('pointerdown',e=>{if(e.pointerType!=='touch')return;used('touch');if(mode!=='play'||e.target.closest('button:not(.pad)'))return;const b=e.target.closest('.pad')?.id;fingers.set(e.pointerId,{b,x:e.clientX,y:e.clientY,x0:e.clientX,y0:e.clientY,left:!b&&e.clientX<innerWidth*.42});if(b==='tfire')me.tap=clock;if(b==='tjump')me.jump=true;if(b==='tduck')me.crouch=!me.crouch;stick()});
addEventListener('pointermove',e=>{const f=fingers.get(e.pointerId);if(!f)return;if(!f.left)look((e.clientX-f.x)*.0058,(e.clientY-f.y)*.0048);f.x=e.clientX;f.y=e.clientY;stick()});
for(const n of['pointerup','pointercancel'])addEventListener(n,e=>{const f=fingers.get(e.pointerId);if(!f)return;if(f.b==='tjump')me.jump=false;fingers.delete(e.pointerId);stick()});
function stick(){me.x=me.z=0;for(const f of fingers.values())if(f.left){me.x=clamp((f.x-f.x0)/52,-1,1);me.z=clamp((f.y0-f.y)/52,-1,1)}}
let padOld=[];function pad(dt){const g=[...(navigator.getGamepads?.()||[])].find(Boolean);if(!g)return null;const b=g.buttons.map(b=>b.pressed||b.value>.4),hit=i=>b[i]&&!padOld[i],dz=v=>Math.abs(v)<.16?0:(v-Math.sign(v)*.16)/.84,[x,y,u,v]=[0,1,2,3].map(i=>dz(g.axes[i]||0)),r={x,z:-y,jump:b[0]};
  if(b.some(Boolean)||x||y||u||v)used('pad');if(mode==='play'){const near=(()=>{const p=game.p[0],q=game.p[1],a=Math.abs(wrap(Math.atan2(-(q.x-p.x),-(q.z-p.z))-me.yaw));return a<.09&&game.sees(p.eye,q.chest)?.5:1})();look(u*Math.abs(u)*3.6*dt*near+u*.6*dt,v*Math.abs(v)*2.2*dt*near+v*.35*dt);if(hit(7)||hit(5))me.tap=clock;if(hit(1)||hit(11))me.crouch=!me.crouch;if(hit(9))show('pause')}
  else if(hit(9)||hit(0)){const a=document.activeElement;(a?.tagName==='BUTTON'&&a.offsetParent?a:document.querySelector('.panel:not([hidden]) .go'))?.click()}
  else if(hit(12)||hit(13)||hit(14)||hit(15)){const l=[...document.querySelectorAll('.panel:not([hidden]) button')],i=l.indexOf(document.activeElement);l[(i+(hit(12)||hit(14)?-1:1)+l.length)%l.length]?.focus()}
  padOld=b;return r}

// ---- menus
function show(m){mode=m;document.body.dataset.mode=m;if(m!=='play'&&document.pointerLockElement)document.exitPointerLock();for(const k in key)key[k]=0;fingers.clear();stick();
  for(const n of['menu','pause','end'])$(n).hidden=n!==m;
  if(m==='end'){const[p,q]=game.p,w=game.over===0;word($('result'),w?'YOU WIN':'RIVAL WINS');$('result').className=w?'big green':'big red';$('sum').textContent=`${p.score} to ${q.score}. You landed ${p.fired?Math.round(p.landed/p.fired*100):0}% of your shots and took down ${p.towers===1?'1 tower':p.towers+' towers'}.`}
  if(m!=='play')document.querySelector(`#${m} .go`)?.focus({preventScroll:true})}
function play(){sound.start();show('play');lock()}
function begin(){fresh(false);play()}
function pick(l){level=l;store.set('level',l);for(const b of document.querySelectorAll('[data-level]'))b.setAttribute('aria-pressed',b.dataset.level===l)}
for(const b of document.querySelectorAll('[data-level]'))b.onclick=()=>pick(b.dataset.level);pick(['easy','normal','hard'].includes(level)?level:'normal');
$('go').onclick=begin;$('again').onclick=begin;$('resume').onclick=play;$('restart').onclick=begin;for(const i of['quit','quit2'])$(i).onclick=()=>{fresh(true);show('menu')};
$('mute').onclick=()=>{sound.on=!sound.on;store.set('sound',sound.on);tell()};function tell(){word($('mute'),sound.on?'SOUND ON':'SOUND OFF');$('mute').setAttribute('aria-pressed',sound.on)}tell();$('speed').value=speed;$('speed').oninput=e=>{speed=+e.target.value;store.set('speed',speed)};$('tpause').onclick=()=>show('pause');
if(matchMedia('(pointer:coarse)').matches)used('touch');else document.body.dataset.input='key';

let then=0,rest=0,slow=0;const S=1/120;
function step(dt){const g=pad(dt);clock+=dt;if(mode==='pause')return 1;rest+=Math.min(dt,.1);while(rest>=S){rest-=S;old=game.p.map(p=>({x:p.x,y:p.y,z:p.z,step:p.step}));const c=[];
    if(bots[0])c[0]=bots[0].control(game,S);else{const f=clock-me.tap<.18&&game.p[0].cool<=0;if(f)me.tap=-9;c[0]={x:clamp((key.r||0)-(key.l||0)+me.x+(g?.x||0),-1,1),z:clamp((key.f||0)-(key.b||0)+me.z+(g?.z||0),-1,1),yaw:me.yaw,pitch:me.pitch,jump:!!key.jump||me.jump||!!g?.jump,crouch:!!key.crouch||me.crouch,fire:f}}
    c[1]=bots[1].control(game,S);game.step(S,c);events()}
  if(mode==='menu'&&(game.over!==null||game.time<5))fresh(true);return rest/S}
function frame(t){const dt=Math.min(.1,(t-then)/1000||.016);then=t;const m=step(dt);draw(mode==='pause'?0:dt,m);
  if(!self.KEEP){slow+=(dt>.024?1:-1);slow=clamp(slow,-60,60);if(slow>=50&&screen.scale>.5){screen.scale*=.8;slow=0}}requestAnimationFrame(frame)}
fresh(true);show('menu');self.app={step,draw,begin,show,me,key,get game(){return game},get bots(){return bots},clean(){notes=[]},notes:()=>notes};if(!self.KEEP)requestAnimationFrame(frame)
}
