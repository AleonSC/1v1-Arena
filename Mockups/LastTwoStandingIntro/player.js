// Plays film.js in the street of ../../Art/LastTwoStanding/source: camera, soldiers, sound in time, and the bar to go through the shots.
{
const $=id=>document.getElementById(id),calm=matchMedia('(prefers-reduced-motion: reduce)').matches,small=matchMedia('(pointer:coarse)').matches;
let at0=0;for(const s of FILM){s.t0=at0;at0+=s.len}
const LEN=at0,WIDE=2.39,LAST=FILM[FILM.length-1];
// art_data.js holds data: links. Reading them here means no page rule about requests can stop them.
const web=self.fetch?.bind(self);self.fetch=(u,...a)=>typeof u==='string'&&u.startsWith('data:')?Promise.resolve(new Response(Uint8Array.from(atob(u.slice(u.indexOf(',')+1)),c=>c.charCodeAt(0)))):web(u,...a);

class Stage extends View{size(){const w=$('stage').clientWidth||1,h=$('stage').clientHeight||1;this.r.setPixelRatio(this.scale);this.r.setSize(w,h,false);this.W=w;this.H=h}}
const snd=new Snd(),art=new Art();let view,men,mode='load',T=0,shot=-1,clock=0,last=0,random=rng(1),shake=0,fade=0,bodies=[],aimed=[0,0];
snd.tone1=(f,len,v)=>{if(snd.on)snd.tone(snd.bus({g:1,p:0},.8),{f,len,v,rise:.05})};
const heard={};for(const k of['far','metal','cloth','tick','beat','gun','crack','slide','dull','thud','boom','bell','step','puff','ring','flare'])heard[k]=(...a)=>snd[k](...a);heard.tone=snd.tone1;
const silent=new Proxy({},{get:()=>()=>{}});
const pic={
  shot(who,gun,to,n){const i=who==='you'?0:1;view.shot({i,gun,ends:[{x:to[0],y:to[1],z:to[2],n:{x:n[0],y:n[1],z:n[2]}}]},men[i]);for(const t of view.tr)if(t.life>0)t.life=t.full=max(t.full,.11)},
  dust(at,n,k){const r=()=>Math.random()-.5;view.dust(xyz(at),xyz(n),1);for(let i=0;i<k*7;i++){const v=1+Math.random()*4;view.smoke.put({x:at[0]+r()*.3,y:at[1]+r()*.2,z:at[2]+r()*.2,vx:n[0]*v+r()*2.6,vy:n[1]*v+r(),vz:n[2]*v+r()*2.2,c:i%2?[.17,.135,.1]:[.27,.22,.165],life:.5+Math.random()*1.1,s0:.08,s1:.35+Math.random()*.7,a:.55,drag:3.4,g:1.5,w:r()})}},
  shell(at){const r=()=>Math.random()-.5;for(const d of[0,1.6,3.2])view.explode({x:at[0]+r(),y:at[1]+d,z:at[2]+r()});for(let i=0;i<26;i++)view.smoke.put({x:at[0]+r()*1.5,y:.5,z:at[2]+r()*1.5,vx:r()*3,vy:5+Math.random()*11,vz:r()*3,c:i%2?[.1,.085,.07]:[.24,.2,.155],life:2.5+Math.random()*2,s0:1,s1:4.5,a:.8,drag:1.6,w:r()})},
  glint(who){const m=men[who==='you'?0:1],g=m.guns[(who==='you'?OLIVE:GREY).gun];if(!g)return;const v=V3(0,.05,-.17).applyMatrix4(g.matrixWorld);for(const[size,k,tall]of[[.62,1.2,1],[.16,5,1],[2.6,1.6,.035]])view.glow.put({x:v.x,y:v.y,z:v.z,c:[2.4*k,2*k,1.5*k],life:.45,fade:.1,s0:size*.5,s1:size,a:.8,r:0,tall,drag:0})},
  shake(k){shake=calm?0:max(shake,k)}};

// ---- one moment further
const man=(i,o)=>({i,x:0,y:0,z:0,vx:0,vy:0,vz:0,h:1.8,yaw:0,pitch:0,ground:true,act:null,step:.5,slot:0,guns:[{id:i?GREY.gun:OLIVE.gun},{id:i?GREY.side:OLIVE.side},{id:'fists'}],gad:[],kick:0,load:0,swap:0,busy:0,ready:-1,aim:false,turn:0,shield:false,punch:null,dead:false,deadT:0,...o});
const find=t=>{let i=FILM.length-1;while(i>0&&t<FILM[i].t0)i--;return i};
const n1=(t,s)=>sin(t*1.1+s)*.55+sin(t*2.3+s*2.1)*.3+sin(t*4.7+s*3.7)*.15;
const steps=[0,0];
function cut(i){shot=i;for(const m of men){m.k=0;m.key='';m.shown={};m.last=null;m.gqS=null;m.fired=0;m.hurt=0}aimed=[0,0];steps[0]=steps[1]=NaN}
function step(dt,loud){ // moves film time by dt; loud when it may be heard
  const true_=Math.random;Math.random=random;try{
    const was=T,goes=mode!=='end';if(goes)T=min(LEN,T+dt);clock+=dt;const n=find(T),fresh=n!==shot;if(fresh)cut(n);const S=FILM[shot],t=T-S.t0;
    const at=[S.you(t),S.rival(t)].map((o,i)=>man(i,o||{x:0,y:-40,z:0,unseen:true})),seen=at.map(p=>!p.unseen);for(const p of at)p.yaw+=p.turn;
    if(fresh)men.forEach((m,i)=>{m.aimW=at[i].aim?1:0;m.portW=at[i].fast&&!at[i].aim?1:0});
    camera(S,t,at,dt);if(fresh)ashes();const c=view.cam;
    snd.ear={x:c.position.x,y:c.position.y,z:c.position.z,yaw:c.rotation.y};
    view.sync({p:at,decoys:[],lobs:[],bolts:[],smokes:[]},at,dt,clock,{hide:-1,calm:false});men.forEach((m,i)=>m.show(seen[i]));
    if(goes)for(let k=0;k<FILM.length;k++){const F=FILM[k];if(F.t0>T||F.t0+F.len<was)continue;for(const[w,f]of F.cues)if(F.t0+w>was&&F.t0+w<=T)f(pic,loud?heard:silent)}
    at.forEach((p,i)=>{const s=Math.floor(p.step+.5);if(seen[i]&&hypot(p.vx,p.vz)>1&&!p.act){if(s!==steps[i]&&steps[i]===steps[i]){if(loud)snd.step(p,p.fast?1:.75);if(p.fast)view.skid(p)}}steps[i]=s});
    view.smoke.draw(dt,c.position);view.glow.draw(dt,c.position);shake=max(0,shake-dt*(1.6+shake*2.6));
    if(loud)score(t)
  }finally{Math.random=true_}}
// ash is already falling where the camera lands after a cut
function ashes(){const c=view.cam.position,r=()=>Math.random()-.5;for(let i=0;i<70;i++)view.smoke.put({x:c.x+r()*16,y:c.y+r()*7,z:c.z+r()*16,vx:.5+r()*.4,vy:-.45,vz:.2+r()*.4,c:[.2,.19,.18],life:3.6,t:Math.random()*3,fade:.5,s0:.035,s1:.03,a:.8,drag:0})}

const mixed=(a,b,u)=>a.map((v,i)=>mix(v,b[i],u));
// the camera a round is played with: behind the right shoulder, as in main.js
const game=p=>({at:[p.x+.56,1.72,p.z+2.3],look:[p.x+.56,1.72,p.z-20],fov:72});
function camera(S,t,at,dt){
  const c=view.cam,C=S.cam,raw=clamp(t/(S.open?S.open[1]:S.len),0,1),u=calm?1:MOVE[C.move](raw),end=C.to==='game',B=end?game(at[0]):C.to,A=C.from,o=C.with?at[C.with==='you'?0:1]:null;
  let p=mixed(A.at,B.at,u),l=mixed(A.look,B.look,u);
  if(end){ // round the soldier, not through him: turn about him instead of going straight
    const m=at[0],ang=q=>Math.atan2(q[0]-m.x,q[2]-m.z),r=q=>hypot(q[0]-m.x,q[2]-m.z),a=ang(A.at),b=ang(B.at),w=a+wrap(b-a)*u,R=mix(r(A.at),r(B.at),u);p=[m.x+sin(w)*R,p[1],m.z+cos(w)*R];
    const va=toward(xyz(A.at),xyz(A.look)),vb=toward(xyz(B.at),xyz(B.look)),ya=Math.atan2(-va.x,-va.z),yb=Math.atan2(-vb.x,-vb.z),y=ya+wrap(yb-ya)*u,d=dirOf(y,mix(Math.asin(va.y),Math.asin(vb.y),u));l=[p[0]+d.x*4,p[1]+d.y*4,p[2]+d.z*4]}
  if(o){p=[p[0]+o.x,p[1],p[2]+o.z];l=[l[0]+o.x,l[1],l[2]+o.z]}
  c.position.set(...p);c.rotation.order='YXZ';c.up.set(0,1,0);c.lookAt(...l);c.rotation.reorder('YXZ');
  const h=calm?0:(C.hand||0)*(end?1-u:1)*.012,j=shake*shake*.02;c.rotation.x+=n1(clock,3)*h+n1(clock*17,9)*j;c.rotation.y+=n1(clock,7)*h+n1(clock*19,4)*j;c.rotation.z+=n1(clock,1)*h*.5+n1(clock*15,6)*j*.7;
  // the shape of the picture: wide and low, taller on a phone, whole when the round opens
  const W=view.W,H=view.H,tall=min(H,max(W/WIDE,H*.6)),k=S.open?MOVE.slow(clamp((t-S.open[0])/(S.open[1]-S.open[0]),0,1)):0,bar=(H-tall)/2*(1-k),T2=f=>Math.tan(f*PI/360);
  const film=T2(end?mix(A.fov,44,u):mix(A.fov,B.fov,u))*max(1,(WIDE/(W/tall))**.75)*H/tall,play=max(T2(72),W<H?T2(72)*.62*H/W:0);view.r.toneMappingExposure=1.75*mix(S.light||1,1,k);$('scope').hidden=!S.scope;c.fov=Math.atan(mix(film,play,k))*360/PI;c.aspect=W/H;c.updateProjectionMatrix();c.updateMatrixWorld(true);
  for(const b of['bar-a','bar-b'])$(b).style.height=bar.toFixed(1)+'px';$('stage').style.setProperty('--bar',bar.toFixed(1)+'px');$('stage').style.setProperty('--pic',(H-2*bar).toFixed(1)+'px');
  const A0=S.title,on=A0&&t>=A0[0]&&t<A0[1];$('title').hidden=!on;if(on){const e=t-A0[0];$('title').style.transform=calm?'':`scale(${(1+.16*Math.exp(-e*13)+e*.012).toFixed(4)})`}
  // black: into the first shot, after the title, and either side of a shot marked dark
  const nx=FILM[FILM.indexOf(S)+1],d=S.dark||0;fade=S===FILM[0]?1-clamp(t/.7,0,1):d?1-clamp((t-d*.35)/(d*1.4),0,1):0;if(nx?.dark)fade=max(fade,t>S.len-nx.dark*.7?1:0);$('black').style.opacity=fade}
const xyz=a=>({x:a[0],y:a[1],z:a[2]});

// ---- the low note under it, and quiet when it stops
let low=null;
function drone(){if(low||!snd.on)return;const x=snd.x,g=x.createGain(),f=x.createBiquadFilter();g.gain.value=0;f.type='lowpass';f.frequency.value=90;f.Q.value=2;for(const[t,q,v]of[['sawtooth',41.2,.32],['sawtooth',41.6,.32],['sine',61.7,.4],['triangle',82.9,.12]]){const o=x.createOscillator(),k=x.createGain();o.type=t;o.frequency.value=q;k.gain.value=v;o.connect(k);k.connect(f);o.start()}
  const hi=x.createGain(),hf=x.createBiquadFilter(),n=x.createBufferSource();n.buffer=snd.noise;n.loop=true;hf.type='bandpass';hf.frequency.value=2350;hf.Q.value=38;hi.gain.value=0;n.connect(hf);hf.connect(hi);hi.connect(snd.verb);n.start();f.connect(g);g.connect(snd.out);low={g,f,hi}}
function score(){if(!low)return;let v=SCORE[0][1];for(let i=0;i+1<SCORE.length;i++)if(T>=SCORE[i][0])v=mix(SCORE[i][1],SCORE[i+1][1],clamp((T-SCORE[i][0])/(SCORE[i+1][0]-SCORE[i][0]),0,1));const n=snd.x.currentTime;low.g.gain.setTargetAtTime(v*.42,n,.06);low.f.frequency.setTargetAtTime(80+v*v*420,n,.06);low.hi.gain.setTargetAtTime(v*v*.5,n,.08)}
const hush=()=>{if(low){const n=snd.x.currentTime;low.g.gain.setTargetAtTime(0,n,.15);low.hi.gain.setTargetAtTime(0,n,.1)}if(snd.on)snd.dull(0)};

// ---- playing, stopping, jumping
function seek(t){t=clamp(t,0,LEN);view.clear();for(const r of view.tr){r.life=0;r.visible=false}for(const l of view.flash)l.intensity=0;view.boom.intensity=0;shake=0;shot=-1;random=rng(7);const m=mode;mode='stop';
  const back=4,n=back*20;T=t-back;clock=T+20;for(const f of view.fires)f.t=.03;for(let i=0;i<n;i++)step(1/20-(i===n-1?1e-5:0),false);T=t;step(0,false);mode=m;paint();show()}
function draw(){view.r.render(view.scene,view.cam)}
function paint(){draw();marks()}
async function sound(){snd.start();try{await Promise.race([snd.x?.resume?.(),new Promise(r=>setTimeout(r,300))])}catch{}drone()}
function set(m){mode=m;document.body.dataset.mode=m;$('play').textContent=m==='play'?'Pause':'Play';$('skip').hidden=m!=='play';if(m!=='play')hush()}
function play(){sound();$('gate').hidden=true;if(T>=LEN-.01)seek(0);set('play')}
function pause(){set('stop')}
function replay(){sound();$('gate').hidden=true;hush();seek(0);set('play')}
function skip(){set('stop');$('dip').classList.remove('go');void $('dip').offsetWidth;$('dip').classList.add('go');seek(LEN);set('end')}
function jump(d){$('gate').hidden=true;let i=find(T);if(d<0&&(T-FILM[i].t0<.35||mode==='end'&&0))i--;else if(d>0)i++;if(i>=FILM.length){skip();return}const p=mode==='play';if(!p)set('stop');seek(FILM[max(0,i)].t0+(p?0:.001))}

// ---- the bar
const cells=FILM.map((s,i)=>{const e=document.createElement('div');e.className='cell';e.style.flexGrow=s.len;e.innerHTML='<b></b><span></span>';e.firstChild.textContent=i+1;e.lastChild.textContent=s.name;$('cells').append(e);return e});
function marks(){const u=T/LEN;$('head').style.left=$('done').style.width=(u*100).toFixed(2)+'%'}
function show(){const i=find(T);cells.forEach((c,k)=>c.classList.toggle('on',k===i));$('time').textContent=`${T.toFixed(1)} of ${LEN.toFixed(1)} s`;$('line').setAttribute('aria-valuenow',T.toFixed(1));$('line').setAttribute('aria-valuetext',`${T.toFixed(1)} seconds, shot ${i+1}, ${FILM[i].name}`)}
$('line').setAttribute('aria-valuemax',LEN.toFixed(1));
{let drag=false,want=null;const to=e=>{const r=$('line').getBoundingClientRect();want=clamp((e.clientX-r.left)/r.width,0,1)*LEN;if(drag===1)return;drag=1;requestAnimationFrame(()=>{drag=drag?2:false;seek(want)})};let held=false;
$('line').addEventListener('pointerdown',e=>{if(mode==='load')return;held=true;try{$('line').setPointerCapture(e.pointerId)}catch{}$('gate').hidden=true;set('stop');to(e)});$('line').addEventListener('pointermove',e=>{if(held)to(e)});for(const k of['pointerup','pointercancel'])$('line').addEventListener(k,()=>held=false)}
$('go').onclick=play;$('play').onclick=()=>mode==='play'?pause():play();$('again').onclick=replay;$('prev').onclick=()=>jump(-1);$('next').onclick=()=>jump(1);
$('mute').onclick=()=>{const off=$('mute').getAttribute('aria-pressed')!=='true';$('mute').setAttribute('aria-pressed',off);$('mute').textContent=off?'Sound off':'Sound on';snd.setVol(off?0:.8)};
$('stage').addEventListener('click',e=>{if(e.target.closest('button'))return;if(mode==='play')skip()});$('skip').onclick=skip;
addEventListener('keydown',e=>{if(mode==='load'||e.metaKey||e.ctrlKey||e.altKey||e.repeat&&!/Arrow|Comma|Period/.test(e.code))return;const b=e.target.closest?.('button');
  if(e.code==='ArrowLeft'||e.code==='ArrowRight'){e.preventDefault();jump(e.code==='ArrowLeft'?-1:1)}else if(e.code==='Comma'||e.code==='Period'){$('gate').hidden=true;set('stop');seek(T+(e.code==='Comma'?-.1:.1))}else if(e.code==='KeyR')replay();else if(e.code==='KeyP')mode==='play'?pause():play();
  else if(/^(Space|Enter|Escape)$/.test(e.code)){if(b&&e.code!=='Escape'&&b.id!=='go')return;e.preventDefault();if(mode==='play')skip();else if(e.code!=='Escape')play()}});
let resized=0;addEventListener('resize',()=>{if(!view)return;view.size();cancelAnimationFrame(resized);if(mode!=='play'&&mode!=='end')resized=requestAnimationFrame(()=>seek(T))});
document.addEventListener('visibilitychange',()=>{if(document.hidden&&mode==='play')pause()});

let pn=0,pt=0;
function frame(now){requestAnimationFrame(frame);const real=(now-last)/1000||.016;last=now;if(app.freeze||document.hidden||mode!=='play'&&mode!=='end')return;let dt=min(.12,real);
  pt+=real;if(++pn>=30){if(pt/pn>.024&&view.scale>.62){view.scale=max(.6,view.scale*.85);view.size()}pn=pt=0}
  const n=Math.ceil(dt/.034);for(let i=0;i<n;i++)step(dt/n,mode==='play');paint();if(mode==='play'){show();if(T>=LEN)set('end')}}
(async()=>{try{await art.load(f=>{$('bar').style.width=min(99,Math.round(f*100))+'%'});await document.fonts.load('40px "Saira Stencil One"');await document.fonts.ready;view=new Stage($('c'),art,small);view.cam.near=.05;men=view.men;
    for(const b of FALLEN){const m=new Soldier(art,b.look);m.pose(man(0,{x:b.x,z:b.z,yaw:b.yaw,guns:[{id:b.gun},{id:'pistol'},{id:'fists'}],dead:true,deadT:9,fall:{x:b.fall[0],z:b.fall[1]}}),1,0);m.root.updateMatrixWorld(true);view.scene.add(m.root);bodies.push(m)}
    set('stop');seek(1.6);$('load').hidden=true;$('gate').hidden=false;app.ready=true;requestAnimationFrame(frame);$('go').focus({preventScroll:true})}
  catch(e){console.error(e);$('load-say').textContent='This needs WebGL, and this browser did not give it. Try another browser or device.'}})();
const app=self.app={freeze:false,ready:false,seek,play,skip,replay,draw,LEN,snd,get T(){return T},get mode(){return mode},get view(){return view}};
}
