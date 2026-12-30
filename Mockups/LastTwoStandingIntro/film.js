// The cutscene itself: every shot, in order. This is the file to change.
//
// len     how long the shot is, in seconds. Add, drop or swap shots freely: the times are added up from here.
// cam     where the camera starts (from) and ends (to): at = its place, look = what it looks at, fov = how wide (small is a long lens).
//         move is slow, even or settle. hand is how unsteady it is. with:'you' or 'rival' measures at and look from that soldier.
// you, rival   what each soldier does, t seconds into the shot. walk() moves them, the rest is stand().
// light   how bright the shot is, 1 when left out. scope: through the rival's scope. title: when the title shows. dark: black before it.
// cues    [seconds into the shot, what happens]. f is the picture (shot, dust, shell, glint, shake), s is the sound (see sound.js).
// The street runs along z: you start at z 27, your rival at z -27, the tank stands at 0. y is up. Metres.
const OLIVE={gun:'ar',side:'pistol'},GREY={gun:'sniper',side:'pistol'};

// Who did not make it. They lie there in every shot.
const FALLEN=[
  {look:'rival',x:-1,z:22.8,yaw:.5,fall:[-.5,-1],gun:'smg'},
  {look:'you',x:1.9,z:20.4,yaw:2.2,fall:[1,.3],gun:'ar'},
  {look:'you',x:-2.9,z:12.6,yaw:-1,fall:[-1,.5],gun:'ar'},
  {look:'rival',x:3.2,z:16.4,yaw:1,fall:[.2,-1],gun:'smg'},
  {look:'rival',x:-3.4,z:-10.9,yaw:2.6,fall:[1,-.4],gun:'ar'},
  {look:'you',x:4.6,z:-3.2,yaw:.2,fall:[.8,.7],gun:'smg'}];

const GLASS=[-3,-7.25],DOWN=[-2.5,7.6],COVER=[.05,3.86]; // the rival's window, where you are shot at, where you hide

const FILM=[
{name:'The street',len:3,
  cam:{from:{at:[2.6,8.6,27.2],look:[-4,3.4,0],fov:36},to:{at:[1.4,4.6,23.5],look:[-3.4,2.6,0],fov:36},move:'slow',hand:.3},
  you:()=>null,rival:()=>null,
  cues:[[.3,(f,s)=>s.far()],[1.35,(f,s)=>{f.shell([-1,.2,-13]);f.shake(.5);s.boom({x:2,y:0,z:18})}]]},

{name:'The fallen',len:2.2,
  cam:{from:{at:[-.15,.34,24.6],look:[-.75,.42,20],fov:34},to:{at:[-.25,.3,24.35],look:[-.7,.5,20],fov:34},move:'even',hand:.35},
  you:t=>walk(t,{from:[.05,25.2],to:[-.25,19],speed:1.55,start:-.1}),rival:()=>null,
  cues:[[.1,(f,s)=>s.metal({x:-1,y:.3,z:22},1900,.05)]]},

{name:'You',len:2.3,
  cam:{with:'you',from:{at:[.75,1.12,-2.5],look:[.05,1.42,0],fov:27},to:{at:[.5,1.2,-1.75],look:[0,1.5,0],fov:24},move:'slow',hand:.6},
  you:t=>({...walk(t,{from:[-1.7,19.4],to:[-1.75,17],speed:1.45,start:-.4}),turn:t>1.4?-.38*MOVE.settle(min(1,(t-1.4)/.3)):0}),rival:()=>null,
  cues:[[1.15,(f,s)=>s.metal({x:-3,y:1,z:-2},1300,.3)],[1.4,(f,s)=>s.cloth(null)]]},

{name:'Your rival',len:2,light:1.75,
  cam:{from:{at:[-1.75,1.32,-4.1],look:[-2.95,1.52,-7.1],fov:27},to:{at:[-2.05,1.36,-4.6],look:[-2.95,1.55,-7.1],fov:25},move:'slow',hand:.3},
  you:()=>null,rival:t=>stand({x:GLASS[0],z:GLASS[1],yaw:PI,pitch:-.02,aim:t>.5}),
  cues:[[.42,(f,s)=>s.cloth(null)],[.95,(f,s)=>{s.tick(null,1500,.4);s.tick(null,2300,.4,.16)}],[1.45,(f,s)=>{f.glint('rival');s.tone(1850,.5,.02)}]]},

{name:'The shot',len:1.5,scope:true,
  cam:{from:{at:[-3.02,1.56,-6.3],look:[-3.35,1.05,8.2],fov:15.5},to:{at:[-3.02,1.56,-6.3],look:[-2.62,1.28,7.6],fov:14.5},move:'settle',hand:.32},
  you:t=>t<1.02?walk(t,{from:[-2.75,8.6],to:DOWN,speed:1.4,start:-.15}):dash(t-1.02),
  rival:t=>stand({x:GLASS[0],z:GLASS[1],yaw:PI,pitch:-.02,aim:true,unseen:true}),
  cues:[[.3,(f,s)=>s.beat()],[1.14,(f,s)=>{f.shot('rival','sniper',[-2.2,.8,8.98],[0,1,-.4]);f.shake(1.5);s.gun('sniper')}]]},

{name:'Cover',len:1.3,
  cam:{from:{at:[2.15,.5,4.4],look:[-2.2,.85,7],fov:42},to:{at:[2.05,.62,4.75],look:[-.5,.72,4.65],fov:46},move:'settle',hand:.8},
  you:t=>dash(t+.2),rival:()=>null,
  cues:[[.02,(f,s)=>{f.dust([-2.2,.8,8.98],[0,.9,-.4],5);f.shake(1.3);s.crack({x:-2,y:1,z:8},1);s.slide({x:-1,y:0,z:6});s.dull(.5)}],[.5,(f,s)=>s.dull(0)],[.74,(f,s)=>s.thud(null,1)],[.8,(f,s)=>s.metal({x:0,y:1,z:3},210,.14)]]},

{name:'Last two standing',len:3.3,light:1.4,title:[1.15,3.15],
  cam:{from:{at:[5.6,4.6,.1],look:[-.4,1.1,0],fov:33},to:{at:[7.9,8.8,0],look:[-1.1,.5,0],fov:30},move:'settle',hand:.15},
  you:()=>hide({h:1.55}),
  rival:t=>t<.62?walk(t,{from:[-2.75,-6],to:[-.05,-3.9],speed:5.4,start:0,run:true}):stand({x:-.05,z:-3.88,yaw:0,h:1.8}),
  cues:[[.62,(f,s)=>s.metal({x:0,y:1,z:-4},230,.2)],[.75,(f,s)=>s.beat()],[1.15,(f,s)=>{f.shake(.5);s.boom({x:0,y:2,z:0});s.bell(false)}],[1.75,(f,s)=>s.boom({x:0,y:0,z:16})],[2.6,(f,s)=>s.beat()]]},

{name:'Your round',len:2.4,light:1.6,dark:.22,open:[1.1,2.2],
  cam:{from:{at:[-3.15,1.5,25.55],look:[-1.95,1.46,27.4],fov:29},to:'game',move:'slow',hand:.15},
  you:t=>stand({x:-2,z:27.4,yaw:0,load:t>.15&&t<1.05?1:0}),rival:()=>null,
  cues:[[.3,(f,s)=>s.cloth(null)],[.62,(f,s)=>{s.tick(null,1900,.4);s.tick(null,2700,.36,.13)}],[1.2,(f,s)=>s.far()]]}];

// How tense the low note under it all is: [seconds, 0 to 1].
const SCORE=[[0,.12],[3,.2],[5.2,.3],[7.5,.55],[9.5,.75],[10.4,1],[10.55,.15],[12.3,.45],[13.4,.8],[15.6,.35],[18,.08]];

// How a camera gets from one end of its move to the other.
const MOVE={slow:t=>t*t*(3-2*t),even:t=>t,settle:t=>1-(1-t)**3};

// ---- what a soldier can do
function stand(o){return{vx:0,vz:0,step:.5,...o}}
function hide(o={}){return stand({x:COVER[0],z:COVER[1],yaw:PI,h:1.35,...o})}
// Walks or runs in a straight line at so many metres a second, and stops at the end.
function walk(t,{from,to,speed,start=0,run=false}){
  const x=to[0]-from[0],z=to[1]-from[1],l=hypot(x,z),end=l/speed,u=clamp(t-start,0,end),go=min(clamp((t-start)/.2,0,1),clamp((end+.12-(t-start))/.24,0,1)),look=(run?speed:4.2)*go,stride=run?1.5+speed*.09:.72,d=u*speed;
  return{x:from[0]+x/l*d,z:from[1]+z/l*d,vx:x/l*look,vz:z/l*look,yaw:Math.atan2(-x,-z),step:d/stride,fast:run}}
// From the open to the back of the tank: two steps, a slide, then back against the armour.
function dash(t){
  const x=COVER[0]-DOWN[0],z=COVER[1]+.12-DOWN[1],l=hypot(x,z),yaw=Math.atan2(-x,-z),v=7.4,d=min(l,v*t-(t>.3?(t-.3)**2*3.2:0)),p={x:DOWN[0]+x/l*d,z:DOWN[1]+z/l*d,vx:x/l*v,vz:z/l*v,step:d/2,yaw,fast:true};
  if(t<.18)return p;
  if(d<l-.05)return{...p,h:.9,act:{k:'slide',t:t-.18,dx:x/l,dz:z/l}};
  return hide()}
