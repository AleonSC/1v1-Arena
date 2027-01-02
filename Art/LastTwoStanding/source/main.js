{
const $=id=>document.getElementById(id),q=matchMedia('(pointer:coarse)'),touch=q.matches,calm=matchMedia('(prefers-reduced-motion: reduce)').matches,PAR=['ar','smg','sniper'],SID=['pistol','shotgun','crossbow'],GAD=['flash','smoke','frag','hook','decoy','shield'];
document.body.classList.toggle('touch',touch);
const save={load(){try{return JSON.parse(localStorage.getItem('last-two')||'{}')}catch{return{}}},put(){try{localStorage.setItem('last-two',JSON.stringify(set))}catch{}}};
const set=Object.assign({p:'ar',s:'pistol',g:['frag','hook'],level:'normal',sens:1,vol:.8},save.load());if(!PAR.includes(set.p))set.p='ar';if(!SID.includes(set.s))set.s='pistol';if(!Array.isArray(set.g)||set.g.length!==2||set.g.some(g=>!GAD.includes(g)))set.g=['frag','hook'];if(!LEVELS[set.level])set.level='normal';
const art=new Art(),snd=new Snd();let view,S={mode:'load'},clock=0,last=0,acc=0;snd.setVol(+set.vol||0);
const inp={x:0,z:0,yaw:0,pitch:0,held:{},tap:{},slot:-1,aim:false};
const cam={d:3,h:1.62,x:.55,fov:72,punch:0,punchV:0,roll:0,shake:0,scope:0,yaw:0,pitch:0,sway:[0,0]};
const F={you:$('score-you'),them:$('score-them')};

// ---- loading, then the menu
(async()=>{try{await art.load(f=>{const n=min(99,Math.round(f*100));$('bar').style.width=n+'%';$('pc').textContent=n+'%'});view=new View($('c'),art,touch);const ic=view.icons([...PAR,...SID,...GAD]);build(ic);menu();requestAnimationFrame(frame);app.ready=true}
  catch(e){console.error(e);$('load-say').textContent='This needs WebGL, and this browser did not give it. Try Chrome or Safari on another device.';$('pc').textContent='';$('bar').parentNode.hidden=true}})();
function build(ic){
  const card=(grp,id,name,sub,on)=>`<button class="pick" data-g="${grp}" data-id="${id}" id="pick-${id}" aria-pressed="${on}"><img src="${ic[id]}" alt=""><b>${name}</b><span>${sub}</span></button>`;
  $('list-p').innerHTML=PAR.map(k=>card('p',k,GUNS[k].name,`${GUNS[k].say}. ${GUNS[k].mag+GUNS[k].spare} rounds`)).join('');
  $('list-s').innerHTML=SID.map(k=>card('s',k,GUNS[k].name,`${GUNS[k].say}. ${GUNS[k].mag+GUNS[k].spare} ${k==='crossbow'?'bolts':k==='shotgun'?'shells':'rounds'}`)).join('');
  $('list-g').innerHTML=GAD.map(k=>card('g',k,GADGETS[k].name,`${GADGETS[k].say}. ${k==='shield'?'About eight hits':GADGETS[k].n+(k==='hook'||k==='decoy'?' uses':' to throw')}`)).join('');
  for(const b of document.querySelectorAll('.pick'))b.onclick=()=>{const{g,id}=b.dataset;if(g==='g'){if(set.g.includes(id))return shown(id);set.g=[set.g[1],id]}else set[g]=id;save.put();marks();shown(id);snd.tick(null,1500,.25)};
  for(const b of document.querySelectorAll('[data-level]'))b.onclick=()=>{set.level=b.dataset.level;save.put();marks()};
  for(const i of document.querySelectorAll('[data-set]')){i.value=set[i.dataset.set];i.oninput=()=>{set[i.dataset.set]=+i.value;snd.setVol(set.vol);save.put()}}
  marks()}
function marks(){for(const b of document.querySelectorAll('.pick')){const{g,id}=b.dataset;b.setAttribute('aria-pressed',g==='g'?set.g.includes(id):set[g]===id)}for(const b of document.querySelectorAll('[data-level]'))b.setAttribute('aria-pressed',b.dataset.level===set.level)}
const kit=()=>({guns:[set.p,set.s],gadgets:[...set.g]}),pickOf=(a,n)=>a.map(v=>[Math.random(),v]).sort((x,y)=>x[0]-y[0]).slice(0,n).map(v=>v[1]),anyKit=()=>({guns:[pickOf(PAR,1)[0],pickOf(SID,1)[0]],gadgets:pickOf(GAD,2)});
let doll=null;
function shown(id){if(!doll)return;const g=GUNS[id];doll.guns[0].id=set.p;doll.guns[1].id=set.s;doll.gad=set.g.map(k=>({id:k,n:2,hp:100,cool:0}));doll.shield=id==='shield';doll.ready=g||!GADGETS[id].lob?-1:set.g.indexOf(id);doll.slot=g?g.slot:id==='shield'?1:0;doll.back=g?.slot===0?0:4;view.men[0].key=view.men[0].key+'~'}
function screen(n){for(const s of['load','menu','pause','end'])$(s).hidden=s!==n;$('hud').hidden=n==='menu'||n==='load';document.body.classList.toggle('playing',!n)}
function menu(){S={mode:'menu'};view.clear();const g=new Game([kit(),anyKit()],1);doll=g.p[0];Object.assign(doll,{x:-1.6,z:15.5,yaw:-.5,aim:false});S.game={decoys:[],lobs:[],bolts:[],smokes:[],p:g.p};Object.assign(g.p[1],{x:-1.1,z:-7,yaw:PI});shown(set.p);doll.back=0;screen('menu');unlock();snd.dull(0)}
function start(watch){snd.start();S={mode:'play',watch,me:0,kits:[watch?anyKit():kit(),anyKit()],tot:[0,0].map(()=>({shots:0,hits:0,heads:0,dealt:0})),slow:1};view.me=0;S.game=new Game(S.kits,Math.random()*1e9|0);S.bots=[new Bot(0,set.level,Math.random),new Bot(1,set.level,Math.random)];S.prev=S.game.p.map(p=>({x:p.x,y:p.y,z:p.z}));acc=0;inp.held={};inp.tap={};inp.aim=false;inp.slot=-1;screen(null);$('watching').hidden=!watch;$('pads').hidden=!touch||!!watch;$('names').textContent=watch?'Olive':'You';$('names2').textContent=watch?'Grey':'Rival';for(const s of[0,1])gadButton(s);if(!watch)lock();events()}
$('go').onclick=()=>start(false);$('watch').onclick=()=>start(true);$('again').onclick=()=>start(!!S.watch);$('kit').onclick=menu;$('leave').onclick=menu;$('resume').onclick=()=>{snd.start();S.mode='play';screen(null);if(!S.watch)lock()};$('pausebtn').onclick=pause;
function pause(){if(S.mode!=='play'||S.game.winner!==null&&S.done)return;S.mode='pause';inp.held={};inp.x=inp.z=0;stick=null;screen('pause');unlock();$('resume').focus({preventScroll:true})}

// ---- mouse and keys
let locked=false,free=false;
function lock(){if(touch||app.freeze)return;const c=$('c');try{const r=c.requestPointerLock?.();if(!r&&!c.requestPointerLock)free=true;r?.catch?.(()=>{free=true;document.body.classList.add('free')})}catch{free=true}}
function unlock(){if(document.pointerLockElement)document.exitPointerLock()}
document.addEventListener('pointerlockchange',()=>{const w=locked;locked=!!document.pointerLockElement;if(locked)free=false;if(w&&!locked&&S.mode==='play'&&!S.watch)pause()});document.addEventListener('pointerlockerror',()=>{free=true});
addEventListener('blur',()=>pause());document.addEventListener('visibilitychange',()=>{if(document.hidden)pause()});
const turn=(x,y,k=1)=>{const p=me(),z=p?.aim?(cam.scope?.16:.62):1;inp.yaw=wrap(inp.yaw-x*.0022*set.sens*z*k);inp.pitch=clamp(inp.pitch-y*.0022*set.sens*z*k,-1.35,1.35)},me=()=>S.game?.p[S.me||0];
const live=()=>S.mode==='play'&&!S.watch;
addEventListener('mousemove',e=>{if(live()&&(locked||free)&&!touch)turn(clamp(e.movementX,-250,250),clamp(e.movementY,-250,250))});
const press=(k,v)=>{if(v){if(!inp.held[k])inp.tap[k]=true;inp.held[k]=true}else inp.held[k]=false};
addEventListener('mousedown',e=>{if(touch||S.mode!=='play'||e.target.closest('button'))return;if(S.watch){swapView();return}if(!locked&&!free){lock();return}e.preventDefault();if(e.button===0)press('fire',true);if(e.button===2)inp.aim=true});
addEventListener('mouseup',e=>{if(e.button===0)press('fire',false);if(e.button===2)inp.aim=false});addEventListener('contextmenu',e=>{if(S.mode==='play')e.preventDefault()});
addEventListener('wheel',e=>{if(live())cycle(e.deltaY>0?1:-1)},{passive:true});
let wheelT=0;function cycle(d){if(clock-wheelT<.16)return;wheelT=clock;const p=me();for(let i=1;i<3;i++){const s=(p.slot+d*i+6)%3;if(S.game.loaded(p,s)&&!(p.shield&&s===0)){inp.slot=s;return}}}
const KEYS={ShiftLeft:'sprint',ShiftRight:'sprint',Space:'jump',KeyC:'crouch',KeyV:'dive',KeyR:'reload',KeyF:'melee',KeyQ:'g0',KeyE:'g1',KeyW:'up',KeyS:'down',KeyA:'left',KeyD:'right',ArrowUp:'up',ArrowDown:'down',ArrowLeft:'left',ArrowRight:'right'};
addEventListener('keydown',e=>{if(S.mode==='pause'&&(e.code==='KeyP')){$('resume').click();return}if(S.mode!=='play'||e.metaKey||e.ctrlKey||e.altKey)return;if(e.code==='Escape'||e.code==='KeyP'){pause();return}if(S.watch){if(e.code==='Space'){e.preventDefault();swapView()}return}const k=KEYS[e.code];if(k){e.preventDefault();press(k,true)}if(e.code==='Digit1')inp.slot=0;if(e.code==='Digit2')inp.slot=1;if(e.code==='Digit3')inp.slot=2;if(e.code==='Tab')e.preventDefault()});
addEventListener('keyup',e=>{const k=KEYS[e.code];if(k)press(k,false)});
function swapView(){S.me=1-S.me;view.me=S.me;cam.snap=true}

// ---- thumbs: left moves, right looks, and every button on the right can be dragged to look as well
let stick=null;const look=new Map();
$('pads').addEventListener('pointerdown',e=>{if(!live())return;e.preventDefault();const b=e.target.closest('[data-k]');try{$('pads').setPointerCapture(e.pointerId)}catch{}
  if(b){const k=b.dataset.k;b.classList.add('on');look.set(e.pointerId,{x:e.clientX,y:e.clientY,b,k});if(k==='aim'){inp.aim=!inp.aim;b.classList.toggle('held',inp.aim)}else if(k==='swap')cycle(1);else press(k,true);return}
  if(e.clientX<innerWidth*.45&&!stick){stick={id:e.pointerId,x:e.clientX,y:e.clientY};const s=$('stick');s.style.left=e.clientX+'px';s.style.top=e.clientY+'px';s.classList.add('on')}else look.set(e.pointerId,{x:e.clientX,y:e.clientY})});
$('pads').addEventListener('pointermove',e=>{if(stick?.id===e.pointerId){let x=e.clientX-stick.x,y=e.clientY-stick.y;const l=hypot(x,y),m=54;if(l>m){x*=m/l;y*=m/l;if(l>m*1.7){stick.x+=(e.clientX-stick.x)*(1-m*1.7/l);stick.y+=(e.clientY-stick.y)*(1-m*1.7/l);$('stick').style.left=stick.x+'px';$('stick').style.top=stick.y+'px'}}$('knob').style.transform=`translate(${x}px,${y}px)`;const k=l<8?0:1;stick.vx=x/m*k;stick.vz=-y/m*k;stick.full=l>m*.86&&-y>abs(x)*.75;$('stick').classList.toggle('run',stick.full)}
  const o=look.get(e.pointerId);if(o){const dx=e.clientX-o.x,dy=e.clientY-o.y;o.x=e.clientX;o.y=e.clientY;if(live())turn(dx*(1+min(1.4,abs(dx)*.045)),dy,2.5*assist.slow)}});
const lift=e=>{if(stick?.id===e.pointerId){stick=null;$('stick').classList.remove('on','run');$('knob').style.transform=''}const o=look.get(e.pointerId);if(o){look.delete(e.pointerId);if(o.b){o.b.classList.remove('on');if(o.k!=='aim'&&o.k!=='swap')press(o.k,false)}}};$('pads').addEventListener('pointerup',lift);$('pads').addEventListener('pointercancel',lift);
$('hud').addEventListener('click',e=>{if(S.watch&&touch&&!e.target.closest('button'))swapView()});

// ---- gamepad
const pad={was:[],on:false,v:{}};
function pads(dt){let g=null;try{g=[...navigator.getGamepads?.()||[]].find(p=>p&&p.connected&&p.buttons.length>9)}catch{}if(!g){pad.v={};return}const b=i=>(g.buttons[i]?.value||0)>.4,hit=i=>b(i)&&!pad.was[i],dz=v=>abs(v)<.16?0:(v-Math.sign(v)*.16)/.84,v=pad.v;
  v.x=dz(g.axes[0]);v.z=-dz(g.axes[1]);if(live()){const x=dz(g.axes[2]),y=dz(g.axes[3]);if(x||y){pad.on=true;turn(x*(.4+.6*abs(x))*1500*dt,y*(.4+.6*abs(y))*950*dt,assist.slow)}}if(v.x||v.z)pad.on=true;
  for(const[k,i]of[['jump',0],['crouch',1],['reload',2],['g0',4],['g1',5],['aim',6],['fire',7],['dive',11],['melee',12]]){v[k]=b(i);if(hit(i)&&live())inp.tap[k]=true}if(hit(10))pad.run=!pad.run;if(v.z<.3)pad.run=false;v.sprint=pad.run;if(hit(3)&&live())cycle(1);
  if(hit(9))S.mode==='play'?pause():S.mode==='pause'?$('resume').click():0;if(hit(0)&&S.mode==='menu')$('go').click();else if(hit(0)&&S.mode==='end')$('again').click();pad.was=g.buttons.map((_,i)=>b(i))}
const assist={slow:1};
function assisting(dt){assist.slow=1;if(!touch&&!pad.on||!live())return;const p=me(),r=S.game.p[1];if(p.dead||r.dead||p.slot===2||S.game.phase!=='live')return;const c=view.cam.position,a=toward(c,chestOf(r)),dy=wrap(Math.atan2(-a.x,-a.z)-inp.yaw),dp=Math.asin(a.y)-inp.pitch,near=hypot(dy*a.l,dp*a.l);if(near>2.4||a.l>55||!S.game.sees(p,r))return;assist.slow=.55;const pull=(p.aim||inp.held.fire?3.4:1.3)*dt*(near<.18?.2:1);inp.yaw=wrap(inp.yaw+dy*min(1,pull));inp.pitch+=dp*min(1,pull)}

function controls(){const h=inp.held,t=inp.tap,v=pad.v,c={yaw:wrap(inp.yaw+cam.sway[0]),pitch:clamp(inp.pitch+cam.sway[1],-1.45,1.45),slot:inp.slot};for(const k of['jump','crouch','dive','fire','reload','melee','g0','g1'])c[k]=!!(h[k]||t[k]||v[k]);c.aim=inp.aim||!!v.aim;
  c.x=(h.right?1:0)-(h.left?1:0)+(stick?.vx||0)+(v.x||0);c.z=(h.up?1:0)-(h.down?1:0)+(stick?.vz||0)+(v.z||0);const l=hypot(c.x,c.z);if(l>1){c.x/=l;c.z/=l}c.sprint=!!(h.sprint||stick?.full||v.sprint);c.at=aimPoint(c);return c}
// What the middle of the screen is on: a wall, or the other one.
function aimPoint(c){const g=S.game,p=me(),d=dirOf(c.yaw,c.pitch),o=view.cam.position,b=chestOf(p),k=max(0,(b.x-o.x)*d.x+(b.y-o.y)*d.y+(b.z-o.z)*d.z)+.35,s={x:o.x+d.x*k,y:o.y+d.y*k,z:o.z+d.z*k},h=ray(s,d,150);let t=h.t;for(const q of g.others(p)){if(q.dead)continue;for(const[a,e,r]of parts(q)){const u=graze(s,d,t,a,e,r);if(u>=0&&u<t)t=u}}return S.at={x:s.x+d.x*t,y:s.y+d.y*t,z:s.z+d.z*t}}

// ---- what happens, heard and seen
const say=(t,big)=>{const e=$('say');e.textContent=t;e.className=big?'big show':'show';clearTimeout(say.t);say.t=setTimeout(()=>e.className=big?'big':'',big?1500:1700)};
function arc(from,kind){const p=me();if(!p||!from)return;const e=document.createElement('i');e.className=kind;e.style.setProperty('--a',-wrap(Math.atan2(-(from.x-p.x),-(from.z-p.z))-inp.yaw)+'rad');$('arcs').append(e);setTimeout(()=>e.remove(),kind==='pain'?1100:650);while($('arcs').children.length>7)$('arcs').firstChild.remove()}
function manOf(p){return p.decoy?view.fakes.find(f=>f.d===p)?.m:view.men[p.i]}
function events(){const g=S.game,I=S.me,mine=e=>e.i===I&&!e.p?.decoy,spot=e=>mine(e)?null:e.p||e.at;
  for(const e of g.events.splice(0)){const m=e.p&&manOf(e.p);switch(e.type){
    case'round':S.bots.forEach(b=>b.reset());view.clear();for(const f of view.fakes)f.d=null;S.prev=g.p.map(p=>({x:p.x,y:p.y,z:p.z}));inp.yaw=g.p[0].yaw;inp.pitch=0;inp.aim=false;for(const b of document.querySelectorAll('.held'))b.classList.remove('held');cam.snap=true;S.slow=1;say('Round '+e.n,1);pips();break;
    case'go':say('Fight',1);snd.tick(null,900,.5);break;
    case'flare':say('Flare up. You can both be seen');snd.flare();break;
    case'end':{pips();say(e.i===null?'Both down':S.watch?(e.i?'Grey takes it':'Olive takes it'):e.i===0?'Round won':'Round lost',1);snd.bell(e.i===I);g.p.forEach((p,i)=>{for(const k of['shots','hits','heads'])S.tot[i][k]+=p.stats[k]});break}
    case'match':over(e.i);break;
    case'shot':if(m)view.shot(e,m);snd.gun(e.gun,spot(e));if(e.loud&&!e.blank||e.blank)S.bots[1-e.i].hear(e.p,e.loud);if(mine(e)){cam.punchV+=e.kick*(cam.scope?5:9);inp.pitch=min(1.35,inp.pitch+e.kick*.42);inp.yaw+=(Math.random()-.5)*e.kick*.5;cam.shake=min(1,cam.shake+e.kick*5)}else if(e.i!==I&&e.loud&&!onScreen(e.p))arc(e.p,'heard');break;
    case'crack':if(e.i===I){snd.crack(e.at,e.k);cam.shake=min(1.2,cam.shake+.22*e.k+(e.gun==='sniper'?.5:0))}break;
    case'hurt':{const v=view.men[e.i];v.hurt=1;view.blood(e.at,toward(e.from,e.at),e.head?2:1);S.tot[e.by].dealt+=e.dm;if(e.i===I){snd.hurt();arc(e.from,'pain');cam.shake=min(1.4,cam.shake+.5);$('pain').style.opacity=1;S.pain=1;if(touch)try{navigator.vibrate?.(35)}catch{}}else if(e.by===I){snd.hit(e.head);hitMark(e.head,g.p[e.i].hp<=0)}break}
    case'down':snd.thud(e.i===I?null:e.p,1.2);cam.shake+=.4;if(max(...g.score)>=RULES.wins-1||true)S.slow=.32,S.slowT=.75;break;
    case'thunk':snd.thud(e.at,.5);if(e.n)view.dust(e.at,e.n);break;
    case'pick':if(e.i===I){snd.tick(null,1200,.3);say('Bolt back')}break;
    case'clink':snd.metal(e.at,1500,.13);break;
    case'smoke':snd.puff(e.at);break;
    case'flash':snd.bang(e.at);view.boom.position.set(e.at.x,e.at.y+.4,e.at.z);view.boom.intensity=900;break;
    case'frag':{snd.boom(e.at);view.explode(e.at);const p=me(),d=hypot(p.x-e.at.x,p.z-e.at.z);cam.shake=min(2.4,cam.shake+max(0,2.4-d*.12));break}
    case'dazed':if(e.i===I){snd.ring(e.k);S.white=e.k;S.white0=e.k}break;
    case'throw':snd.cloth(spot(e));if(m)m.lobbed=.34;break;
    case'hook':snd.zip(spot(e));break;
    case'nohook':if(e.i===I){snd.tick(null,500,.3);say(e.far?'Too far for the hook':'Nothing to hook there')}break;
    case'decoy':snd.cloth(spot(e));break;
    case'pop':view.pop(e.p);snd.puff(e.p);if(!e.own&&e.i===I)say('Decoy shot. They are marked');if(!e.own&&e.i!==I)say('A decoy. You are marked');break;
    case'shield':snd.metal(e.i===I?null:g.p[e.i],240,.3);break;
    case'block':snd.metal(e.at,620,.42);view.dust(e.at,{x:0,y:.4,z:0});if(e.i===I)cam.shake+=.2;break;
    case'broke':snd.metal(e.p,170,.7);view.pop(e.p);if(e.i===I)say('Shield broken');break;
    case'dry':if(e.i===I)say('Out of ammo. Use your fists');break;
    case'swap':if(e.i===I)snd.tick(null,1300,.22);break;
    case'load':snd.reload(spot(e),e.len);break;
    case'swing':snd.cloth(spot(e));break;
    case'punch':snd.punch(spot(e));if(mine(e))cam.shake+=.35;break;
    case'jump':case'vault':case'climb':snd.cloth(spot(e));break;
    case'slide':snd.slide(spot(e));break;
    case'dive':snd.cloth(spot(e));break;
    case'land':snd.thud(spot(e),e.hard?.8:.4);if(e.hard)for(let i=0;i<4;i++)view.skid(e.p);if(mine(e))cam.punchV-=e.hard?.5:.22;break;
    case'foot':snd.step(spot(e),e.loud);if(e.p.fast&&!e.p.decoy)view.skid(e.p)}}}
const V=new THREE.Vector3();
function onScreen(p){V.set(p.x,p.y+1.2,p.z).project(view.cam);return V.z<1&&abs(V.x)<1&&abs(V.y)<1}
let hm;function hitMark(head,kill){const e=$('hit');e.className='';void e.offsetWidth;e.className='show'+(head?' head':'')+(kill?' kill':'')}
function pips(){const g=S.game;for(const[e,n]of[[F.you,g.score[0]],[F.them,g.score[1]]])e.innerHTML=[0,1].map(i=>`<i class="${i<n?'on':''}"></i>`).join('')}
function over(i){S.done=true;S.mode='end';unlock();const w=S.watch;$('end-title').textContent=w?(i?'Grey is the last one standing':'Olive is the last one standing'):i===0?'You are the last one standing':'You fell. They did not';$('end-title').className=!w&&i===0?'won':'';const g=S.game,k=S.kits,nm=a=>[...a.guns.map(x=>GUNS[x].name),...a.gadgets.map(x=>GADGETS[x].name)].join(', '),row=(n,f)=>`<tr><th scope="row">${n}</th><td>${f(S.tot[0],0)}</td><td>${f(S.tot[1],1)}</td></tr>`;
  $('stats').innerHTML=`<tr><td></td><th scope="col">${w?'Olive':'You'}</th><th scope="col">${w?'Grey':'Rival'}</th></tr>`+row('Rounds',(_,j)=>g.score[j])+row('Damage',t=>Math.round(t.dealt))+row('Shots',t=>t.shots)+row('On target',t=>t.shots?Math.round(100*t.hits/t.shots)+'%':'none')+row('Head shots',t=>t.heads)+`<tr class="kits"><th scope="row">Kit</th><td>${nm(k[0])}</td><td>${nm(k[1])}</td></tr>`;screen('end');$('again').focus({preventScroll:true})}

// ---- the HUD, written only when something changed
const put=(id,v)=>{const e=$(id);if(e._v!==v){e._v=v;e.textContent=v}},wide=(id,v)=>{const e=$(id);v=Math.round(v*200)/2;if(e._w!==v){e._w=v;e.style.width=v+'%'}};
function gadButton(s){const p=me(),k=p.gad[s].id;put('gn'+s,GADGETS[k].name);$('tg'+s).firstChild.textContent={flash:'Flash',smoke:'Smoke',frag:'Frag',hook:'Hook',decoy:'Decoy',shield:'Shield'}[k]}
function hud(dt){const g=S.game,p=me(),G=p.guns[p.slot],W=GUNS[G.id];put('hp',Math.ceil(p.hp));wide('hpbar',p.hp/100);$('vit').classList.toggle('low',p.hp<35);put('wname',W.name);put('mag',p.slot===2?'':G.mag);put('spare',p.slot===2?'':G.spare);$('ammo').classList.toggle('low',p.slot<2&&G.mag<=W.mag*.25);wide('loadbar',p.load>0?1-p.load/W.reload:0);$('loadbar').parentNode.classList.toggle('on',p.load>0);
  for(const s of[0,1,2]){const e=$('w'+s);e.classList.toggle('on',p.slot===s);if(s<2){put('wn'+s,GUNS[p.guns[s].id].name);put('wa'+s,p.guns[s].mag+p.guns[s].spare);e.classList.toggle('out',p.guns[s].mag+p.guns[s].spare===0||s===0&&p.shield)}
    if(s<2){const q=p.gad[s],n=q.id==='shield'?q.n?Math.ceil(q.hp/1.3)+'%':'0':q.n;put('gc'+s,n);put('tgc'+s,n);if(S.watch)put('gn'+s,GADGETS[q.id].name);for(const i of['g','tg'])$(i+s).classList.toggle('out',q.n===0),$(i+s).classList.toggle('on',p.ready===s||q.id==='shield'&&p.shield)}}
  const left=max(0,RULES.flare-g.time);put('time',g.phase==='count'?String(max(1,Math.ceil(g.t))):left>0?String(Math.ceil(left)):'Marked');
  const c=$('cross'),H=innerHeight,spr=((p.aim?W.aim:W.spread)||0)+(W.scope?0:p.bloom)+p.supp*.011,px=p.slot===2?7:max(3,Math.tan(spr*(p.ground||p.act||p.aim?1:1.5))/Math.tan(view.cam.fov*PI/360)*H/2);S.gap=mix(S.gap||10,px,min(1,dt*18));c.style.setProperty('--g',S.gap.toFixed(1)+'px');c.className=(p.dead||cam.scope||S.watch?'off ':'')+(W.pellets?'ring':'')+(p.act&&!/slide|dive|prone|hook/.test(p.act.k)?' dim':'');
  // the barrel is behind something
  let bl=false;if(!p.dead&&!(p.act&&/vault|mantle|climb/.test(p.act.k))&&S.at&&p.slot<2&&!cam.scope&&!S.watch){const e=eyeOf(p),d=toward(e,S.at),h=ray(e,d,d.l);if(h.t<d.l-.5){V.set(h.x,h.y,h.z).project(view.cam);if(V.z<1){bl=true;$('block').style.transform=`translate(${(V.x+1)/2*innerWidth}px,${(1-V.y)/2*H}px)`}}}$('block').hidden=!bl;
  $('scope').hidden=!cam.scope;
  const r=g.p[1-S.me],mk=r.mark>0&&!r.dead&&!p.dead;$('mark').hidden=!mk;if(mk){V.set(r.x,r.y+2.15,r.z).project(view.cam);let x=V.x,y=V.y;if(V.z>1){x=-x;y=-.9}const k=max(abs(x)/.9,abs(y)/.8,1);x/=k;y/=k;$('mark').style.transform=`translate(${(x+1)/2*innerWidth}px,${(1-y)/2*H}px)`;put('markd',Math.round(hypot(r.x-p.x,r.z-p.z))+' m')}
  S.pain=max(0,(S.pain||0)-dt*1.7);$('pain').style.opacity=max(S.pain,p.dead?.8:p.hp<35?.4+.12*sin(clock*6):0);if(S.white>0)S.white-=dt;$('white').style.opacity=S.white>0?min(1,S.white/max(.6,S.white0*.55)):0;
  // under fire: the edges close in and blur
  S.sup=mix(S.sup||0,p.dead?0:p.supp,min(1,dt*(p.supp>(S.sup||0)?22:7)));const u=S.sup;$('supp').hidden=u<.04;$('supp').style.opacity=min(1,u*1.25);$('supp').style.setProperty('--in',(46-u*30).toFixed(0)+'%');snd.dull(max(u*.8,S.white>0?min(1,S.white*.7):0));
  if(p.hp<35&&!p.dead&&(S.beat=(S.beat||0)-dt)<0){S.beat=.85;snd.beat()}}

// ---- the camera
const n1=(t,s)=>sin(t*7.3+s)*.5+sin(t*13.7+s*2.1)*.3+sin(t*23.9+s*3.7)*.2;
function shoot(at,dt){const p=at[S.me],W=GUNS[p.guns[p.slot].id],c=view.cam,sn=cam.snap;cam.snap=false;const k=r=>sn?1:1-Math.exp(-r*dt);
  if(S.watch){const y=p.yaw;cam.wy=sn?y:wrap(cam.wy+wrap(y-cam.wy)*k(6));cam.wp=sn?0:mix(cam.wp,p.pitch*.7-.08,k(5));inp.yaw=cam.wy;inp.pitch=cam.wp}
  if(p.dead&&!S.watch){const r=at[1-S.me],y=Math.atan2(-(r.x-p.x),-(r.z-p.z));inp.yaw=wrap(inp.yaw+wrap(y-inp.yaw)*k(2.2));inp.pitch=mix(inp.pitch,-.12,k(2))}
  const amp=(calm?.25:1)*(cam.scope?.0075:.011),su=p.dead?0:p.supp;cam.sway[0]=n1(clock,1)*su*amp;cam.sway[1]=n1(clock,5)*su*amp;cam.shake=max(0,cam.shake-dt*(2+cam.shake*3));cam.punchV+=(-cam.punch*190-cam.punchV*22)*dt;cam.punch+=cam.punchV*dt;
  const yaw=inp.yaw+cam.sway[0],pit=clamp(inp.pitch+cam.sway[1],-1.45,1.45),d=dirOf(yaw,pit),aim=p.aim&&p.slot<2;cam.t=aim&&W.scope&&!S.watch&&!p.dead?(cam.t||0)+dt:0;cam.scope=cam.t>.17;
  const h=p.dead?.7:p.h<1.05?.98:p.h<1.4?1.22:1.62;cam.h=mix(cam.h,h,k(11));const lift=view.men[S.me].liftY||0,o={x:p.x,y:p.y-lift+cam.h,z:p.z};
  if(cam.scope){const e=eyeOf(p);c.position.set(e.x+d.x*.15,e.y-lift,e.z+d.z*.15)}
  else{const rx=cos(yaw),rz=-sin(yaw),want=p.dead?0:aim?.5:.56,pad=(o,d,l)=>{const h=ray(o,d,l+.24);return max(0,min(l,h.t-.24))},s=pad(o,{x:rx,y:0,z:rz},want);cam.x=mix(cam.x,s,k(s<cam.x?30:8));const e={x:o.x+rx*cam.x,y:o.y+.1,z:o.z+rz*cam.x};let l=p.dead?4.4:aim?1.55:2.75;if(p.act?.k==='slide'||p.act?.k==='dive')l+=.25;const b={x:-d.x,y:-d.y,z:-d.z};let f=pad(e,b,l);for(const q of[-.2,.2])f=min(f,pad({x:e.x+rx*q,y:e.y,z:e.z+rz*q},b,l)+.05);cam.d=mix(cam.d,f,k(f<cam.d?28:7));if(cam.d>f+.35)cam.d=f+.35;c.position.set(e.x-d.x*cam.d,max(.22,e.y-d.y*cam.d),e.z-d.z*cam.d)}
  const sp=hypot(p.vx,p.vz),tv=cam.scope?14:aim?54:72+(calm?0:clamp(sp-6,0,7)*1.5);cam.fov=mix(cam.fov,tv,cam.scope?1:k(12));if(!cam.scope&&cam.fov<40)cam.fov=60;const a=innerWidth/innerHeight,vt=Math.tan(cam.fov*PI/360),fv=2*Math.atan(max(vt,a<1&&!cam.scope?vt*.62/a:0))*180/PI;c.fov=fv;c.aspect=a;c.clearViewOffset();c.updateProjectionMatrix();
  const lat=(p.vx*cos(yaw)-p.vz*sin(yaw));cam.roll=mix(cam.roll,calm?0:p.act?.k==='slide'?.05:-lat*.0022,k(8));const j=(calm?.2:1)*cam.shake*cam.shake*.02*(cam.scope?.25:1);c.rotation.set(pit+cam.punch*.03+n1(clock*3.1,9)*j,yaw+n1(clock*3.3,3)*j,cam.roll+n1(clock*2.7,7)*j*.8,'YXZ');
  return cam.scope||!p.dead&&cam.d<.75?S.me:-1}
function menuShot(at){const c=view.cam,w=innerWidth,h=innerHeight,tall=w/h<.9,p=at[0];doll.t=(doll.t||0)+1/60;const y=-.5+PI+.55+(calm?0:sin(clock*.16)*.16),dist=tall?4.1:3.5,cy=1.12;c.position.set(p.x-sin(y)*dist*-1,1.35,p.z-cos(y)*dist*-1);c.lookAt(p.x,cy,p.z);c.fov=tall?76:38;c.aspect=w/h;const r=$('menu-panel').getBoundingClientRect();if(tall)c.setViewOffset(w,h,0,h/2-r.top/2-h*.02,w,h);else c.setViewOffset(w,h,-(r.right/2),0,w,h);c.updateProjectionMatrix()}

// ---- the loop
const perf={n:0,t:0};
function frame(now){requestAnimationFrame(frame);let dt=min(.05,(now-last)/1000||.016);last=now;if(document.hidden||app.freeze)return;pads(dt);
  if(!app.hold&&dt>0){perf.t+=dt;if(++perf.n>=50){const a=perf.t/perf.n;if(a>.0235&&view.scale>.62){view.scale=max(.6,view.scale*.86);view.size();document.body.classList.add('lean')}perf.n=perf.t=0}}
  step(dt)}
function step(dt){
  if(S.mode==='menu'){clock+=dt;const at=S.game.p;if(doll.back>0&&(doll.back-=dt)<=0){doll.slot=0;doll.shield=false;doll.ready=-1}snd.ear=null;view.sync(S.game,at,dt,clock,{hide:-1,alone:false});menuShot(at);view.draw(dt);return}
  if(S.mode==='pause')return;clock+=dt;const g=S.game;
  if(S.slowT>0){S.slowT-=dt;if(S.slowT<=0)S.slow=1}const sd=dt*(calm?1:S.slow);
  if(S.mode==='play'){assisting(dt);acc+=sd;const c=S.watch?null:controls();let n=0;while(acc>=1/120&&n<14){acc-=1/120;n++;S.prev=g.p.map(p=>({x:p.x,y:p.y,z:p.z}));const a=app.drive?app.drive(g):c||S.bots[0].control(g,1/120);if(app.drive){inp.yaw=a.yaw;inp.pitch=a.pitch}g.tick(1/120,[a,app.still?{x:0,z:0,yaw:g.p[1].yaw,pitch:0,slot:-1}:S.bots[1].control(g,1/120)]);if(c)c.slot=-1;events();if(S.mode!=='play')break}if(n){inp.slot=-1;inp.tap={}}}
  const u=acc*120,at=g.p.map((p,i)=>{const o=Object.create(p),q=S.prev[i];o.x=mix(q.x,p.x,u);o.y=mix(q.y,p.y,u);o.z=mix(q.z,p.z,u);const m=view.men[i];m.liftY=((m.liftY||0)+(p.lift||0))*Math.exp(-15*dt);p.lift=0;return o});
  for(const f of view.fakes)if(f.d){f.m.liftY=((f.m.liftY||0)+(f.d.lift||0))*Math.exp(-15*dt);f.d.lift=0}
  const hide=shoot(at,dt);snd.ear={x:at[S.me].x,y:at[S.me].y,z:at[S.me].z,yaw:inp.yaw};if((S.art=(S.art??6)-dt)<0){S.art=7+Math.random()*12;snd.far()}
  view.sync(g,at,sd,clock,{hide,me:S.me,arc:!S.watch});view.draw(sd);hud(dt)}
addEventListener('resize',()=>view?.size());
const app=self.app={get S(){return S},inp,cam,set,step,start,menu,shown,get view(){return view},over,hold:false,ready:false};
}
