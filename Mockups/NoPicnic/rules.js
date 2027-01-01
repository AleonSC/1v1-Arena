// No Picnic: the rules and every number. No drawing in here, so bots can play it in node too (check.js).
// Each side has its own lawn, seen from the anthill in the middle: u goes from the hill (0) to the blanket (COLS), v from the back (0) to the front (ROWS).
(root=>{
const COLS=8,ROWS=9,GATE=4,STEP=1/30;
const TIME=240,LATE=165,FOOD=12,SPOTS=24,START=100,INCOME=18,PAY=8,SLAP={dmg:14,r:.75,cool:.9},BACK=.7;
const TOWERS={
  juice:  {name:'Juice Box',       cost:5,  says:'Only in the way. Cheap.'},
  ketchup:{name:'Ketchup',         cost:20, dmg:7,  every:.5, range:2.6, air:1, says:'Quick squirts at one bug.'},
  salt:   {name:'Salt Shaker',     cost:30, dmg:2,  every:.4, range:1.9, slow:.5, salted:9, says:'Slows everyone around it. Snails hate it.'},
  soda:   {name:'Shaken Soda',     cost:45, dmg:20, every:2,  range:3.2, splash:1.3, says:'Goes off in a whole crowd. Not at fliers.'},
  swatter:{name:'Fly Swatter',     cost:40, dmg:34, every:1.3,range:1.6, splash:.8, air:2.2, says:'Hits hard, right next to it. Made for wasps.'},
  glass:  {name:'Magnifying Glass',cost:65, dmg:12, most:75, every:0, range:3.6, air:1, sun:1, says:'Burns hotter the longer it stays on one bug. Needs sun.'}};
const BUGS={
  ant:    {name:'Ants',       n:6, cost:12, pays:1, hp:19,  speed:1.2, tip:1, says:'Six of them. They add up.'},
  beetle: {name:'Beetle',     n:1, cost:25, pays:2, hp:150, speed:.7, tip:5, armor:2, says:'Shrugs off the small stuff.'},
  hopper: {name:'Grasshoppers',n:2,cost:30, pays:2, hp:50,  speed:1.3, tip:4, hop:1, says:'Jump right over the maze.'},
  wasp:   {name:'Wasps',      n:3, cost:42, pays:3, hp:42,  speed:1.25,tip:4, fly:1, says:'Fly straight for the food.'},
  snail:  {name:'Snail',      n:1, cost:60, pays:5, hp:560, speed:.42,  tip:12, says:'Everyone behind it slides along on its slime.'},
  raccoon:{name:'The Raccoon',n:1, cost:160,pays:0, hp:1600,speed:.65,  tip:40, takes:3, from:100, says:'Takes three things, and knocks over what it passes.'}};
const KINDS=['sandwich','apple','donut','melon','cheese','cupcake','hotdog','cherry','egg','cookie','banana','pie'];
const UP=[0,1,1.7],MORE=[1,1.75,2.9];                 // what the second and third button cost, and what each level does
const grow=t=>1+.06*t+(t/75)**2;                             // everybody gets tougher as the afternoon goes on
const dist=(a,b)=>Math.hypot(a.u-b.u,a.v-b.v),cell=(c,r)=>c*ROWS+r,inside=(c,r)=>c>=0&&r>=0&&c<COLS&&r<ROWS;
const spot=i=>({u:COLS+.62+(i%3)*.92,v:.72+Math.floor(i/3)*1.04+((i%3)%2)*.26});
const DIRS=[[1,0],[-1,0],[0,1],[0,-1],[1,1],[1,-1],[-1,1],[-1,-1]];
function random(s){return()=>{s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t^=t+Math.imul(t^t>>>7,61|t);return((t^t>>>14)>>>0)/4294967296}}
// how far it is from every square to the nearest of `to`, round whatever stands there
function field(full,to){const d=new Float32Array(COLS*ROWS).fill(Infinity),open=[...to].filter(i=>!full[i]);open.forEach(i=>d[i]=0);
  for(let n=0;n<open.length;n++){const i=open[n],c=Math.floor(i/ROWS),r=i%ROWS;for(const[x,y]of DIRS){const a=c+x,b=r+y;if(!inside(a,b)||full[cell(a,b)])continue;if(x&&y&&(full[cell(a,r)]||full[cell(c,b)]))continue;const w=d[i]+(x&&y?1.414:1);if(w<d[cell(a,b)]-1e-4){d[cell(a,b)]=w;open.push(cell(a,b))}}}return d}
const EDGE=[...Array(ROWS)].map((_,r)=>cell(COLS-1,r)),DOOR=[cell(0,GATE)];
class Side{constructor(n){this.n=n;this.sugar=START;this.income=INCOME;this.full=new Uint8Array(COLS*ROWS);this.towers=[];this.bugs=[];this.slime=[];this.slapped=0;this.made={squashed:0,stolen:0,spent:0};
  this.food=KINDS.slice(0,FOOD).map((kind,i)=>({id:n*100+i,kind,spot:i*2,at:'home'}));this.plan()}
  plan(){this.toFood=field(this.full,EDGE);this.toHome=field(this.full,DOOR)}
  get left(){return this.food.filter(f=>f.at!=='taken').length}}
class Game{
constructor(seed=1){this.rnd=random(seed);this.t=0;this.sides=[new Side(0),new Side(1)];this.said=[];this.ids=1000;this.wave=0;this.nextWave=10;this.pay=PAY;this.over=null;this.queue=[];this.cloud={x:-24,z:0,r:3.6}}
say(t,e={}){this.said.push({t,...e})}
// ---- what a player can do
canBuild(s,kind,c,r){const S=this.sides[s],T=TOWERS[kind];if(!T||!inside(c,r)||S.full[cell(c,r)]||c===0&&r===GATE)return'there';if(S.sugar<T.cost)return'sugar';
  if(S.bugs.some(b=>!this.high(b)&&Math.floor(b.u)===c&&Math.floor(b.v)===r))return'bug';
  S.full[cell(c,r)]=1;const d=field(S.full,EDGE);let ok=d[DOOR[0]]<Infinity;if(ok)for(const b of S.bugs)if(!BUGS[b.kind].fly&&!BUGS[b.kind].hop&&inside(Math.floor(b.u),Math.floor(b.v))&&d[cell(Math.floor(b.u),Math.floor(b.v))]===Infinity)ok=false;S.full[cell(c,r)]=0;return ok?null:'path'}
build(s,kind,c,r){if(this.over||this.canBuild(s,kind,c,r))return null;const S=this.sides[s],T=TOWERS[kind];S.sugar-=T.cost;S.made.spent+=T.cost;const t={id:this.ids++,kind,c,r,u:c+.5,v:r+.5,lv:0,cool:.4,heat:0,aim:null,down:0,paid:T.cost};S.towers.push(t);S.full[cell(c,r)]=1;S.plan();this.say('build',{s,id:t.id,u:t.u,v:t.v});return t}
upCost(t){return t.kind==='juice'||t.lv>1?null:Math.round(TOWERS[t.kind].cost*UP[t.lv+1]/5)*5}
upgrade(s,t){const S=this.sides[s],p=this.upCost(t);if(this.over||p===null||S.sugar<p)return false;S.sugar-=p;S.made.spent+=p;t.paid+=p;t.lv++;this.say('up',{s,id:t.id,u:t.u,v:t.v});return true}
remove(s,t){const S=this.sides[s],i=S.towers.indexOf(t);if(i<0||this.over)return;S.towers.splice(i,1);S.full[cell(t.c,t.r)]=0;S.sugar+=Math.floor(t.paid*BACK);S.plan();this.say('gone',{s,id:t.id,u:t.u,v:t.v,back:Math.floor(t.paid*BACK)})}
canSend(s,kind){const B=BUGS[kind];return this.t<(B.from||0)?'later':this.sides[s].sugar<B.cost?'sugar':null}
send(s,kind){if(this.over||this.canSend(s,kind))return false;const B=BUGS[kind],S=this.sides[s];S.sugar-=B.cost;S.income+=B.pays;for(let i=0;i<B.n;i++)this.queue.push({at:this.t+i*.42,to:1-s,kind,from:s});this.say('send',{s,kind});return true}
slap(s,u,v){const S=this.sides[s];if(this.over||S.slapped>0)return false;S.slapped=SLAP.cool;let hit=0;for(const b of[...S.bugs])if(Math.hypot(b.u-u,b.v-v)<SLAP.r){this.hurt(s,b,SLAP.dmg*grow(this.t),'slap');hit++}this.say('slap',{s,u,v,hit});return true}
putBack(s,f){if(f.at!=='ground')return false;f.at='home';this.say('back',{s,id:f.id,u:f.u,v:f.v});return true}
// ---- what happens by itself
hatch(to,kind,from){const B=BUGS[kind],S=this.sides[to],hp=B.hp*grow(this.t)*(from===null?.85:1);S.bugs.push({id:this.ids++,kind,from,hp,max:hp,u:-.6,v:GATE+.5+(this.rnd()-.5)*.5,off:[(this.rnd()-.5)*.56,(this.rnd()-.5)*.56],slow:0,has:[],way:'out',hopT:this.rnd()*.4,up:0,knock:2.5,dir:[1,0],walked:0})}
high(b){return BUGS[b.kind].fly||b.up>.15}
shade(s,t){const x=(s?1:-1)*(1+t.u),z=t.v-ROWS/2;return Math.hypot(x-this.cloud.x,(z-this.cloud.z)*1.15)<this.cloud.r}
hurt(s,b,d,by){const A=BUGS[b.kind].armor;if(b.hp<=0)return;if(A&&by!=='glass'&&by!=='slap')d=Math.max(d*.35,d-A*grow(this.t));b.hp-=d;b.hit=this.t;if(b.hp>0)return;const S=this.sides[s];S.bugs.splice(S.bugs.indexOf(b),1);S.sugar+=BUGS[b.kind].tip;S.made.squashed++;
  b.has.forEach((f,i)=>{f.at='ground';f.u=Math.max(.3,Math.min(COLS+2.4,b.u+i*.3));f.v=Math.max(.3,Math.min(ROWS-.3,b.v+(i%2)*.35))});this.say('squash',{s,id:b.id,kind:b.kind,u:b.u,v:b.v,tip:BUGS[b.kind].tip,food:b.has.length,by})}
step(){const dt=STEP;if(this.over)return;this.t+=dt;
  this.cloud.x+=dt*.95;this.cloud.z=Math.sin(this.t*.05)*2.2;if(this.cloud.x>24){this.cloud.x=-30}
  if((this.pay-=dt)<=0){this.pay+=PAY;this.sides.forEach((S,s)=>{S.sugar+=S.income;this.say('pay',{s,n:S.income})})}
  if(this.t>=this.nextWave){const w=this.wave++;const late=this.t>LATE;this.nextWave+=late?10:14;if(late&&!this.smelt){this.smelt=true;this.say('late')}for(const to of[0,1]){if(late&&w%2)this.queue.push({at:this.t,to,kind:w%4===1?'raccoon':'snail',from:1-to});for(let i=0;i<5+w;i++)this.queue.push({at:this.t+i*.5,to,kind:'ant',from:null});if(w>=3)for(let i=0;i<Math.floor(w/2);i++)this.queue.push({at:this.t+1+i,to,kind:w%2?'beetle':'wasp',from:null})}this.say('wave',{n:w+1})}
  this.queue=this.queue.filter(q=>{if(q.at>this.t)return true;this.hatch(q.to,q.kind,q.from);return false});
  this.sides.forEach((S,s)=>{S.slapped=Math.max(0,S.slapped-dt);S.slime=S.slime.filter(m=>m.till>this.t);for(const b of[...S.bugs])this.move(S,s,b,dt);for(const t of S.towers)this.work(S,s,t,dt)});
  const[a,b]=this.sides.map(S=>S.left);
  if(!a||!b)this.end(a?0:b?1:-1,'empty');else if(this.t>=TIME&&(a!==b||this.t>=TIME+45))this.end(a===b?-1:a>b?0:1,'time')}
end(winner,why){this.over={winner,why};this.say('over',this.over)}
move(S,s,b,dt){const B=BUGS[b.kind];b.slow=Math.max(0,b.slow-dt);let v=B.speed*(b.slow>0?b.slowBy:1);if(b.kind!=='snail'&&!B.fly&&S.slime.some(m=>Math.hypot(m.u-b.u,m.v-b.v)<.55))v*=1.6;if(b.has.length)v*=.82;
  // nobody walks through the one in front
  if(!B.fly&&!B.hop)for(const o of S.bugs)if(o!==b&&o.way===b.way&&!BUGS[o.kind].fly&&!BUGS[o.kind].hop){const x=o.u-b.u,y=o.v-b.v;if(x*x+y*y<.2&&x*b.dir[0]+y*b.dir[1]>.12){v*=.45;break}}
  // the nearest thing to eat, lying about or on the blanket
  const room=(B.takes||1)-b.has.length;if(room>0){for(const f of S.food)if(f.at==='ground'&&Math.hypot(f.u-b.u,f.v-b.v)<.55&&b.has.length<(B.takes||1)){f.at='carried';b.has.push(f);this.say('grab',{s,id:f.id,by:b.id,u:b.u,v:b.v})}}
  let goal=null;const on=b.u>COLS-.5;
  if(b.way==='out'){let f=S.food.find(f=>f.id===b.wants&&f.at==='home');if(!f){const L=S.food.filter(f=>f.at==='home');f=L.sort((x,y)=>dist({...spot(x.spot)},b)+((x.id*7+b.id)%5)*.5-dist({...spot(y.spot)},b)-((y.id*7+b.id)%5)*.5)[0];b.wants=f?f.id:null}
    if(!f||b.has.length>=(B.takes||1)){b.way=b.has.length||!f&&on?'home':'out';if(!f&&b.way==='out')goal={u:COLS+1,v:GATE+.5}}
    if(f&&b.way==='out'){const p=spot(f.spot);goal=p;if(Math.hypot(p.u-b.u,p.v-b.v)<.3){f.at='carried';b.has.push(f);this.say('grab',{s,id:f.id,by:b.id,u:b.u,v:b.v,home:1});if(b.has.length>=(B.takes||1)||!S.food.some(f=>f.at==='home'))b.way='home'}}}
  if(b.way==='home')goal={u:-.7,v:GATE+.5};
  if(!goal)return;
  let to=goal;
  if(!B.fly&&!B.hop){const c=Math.floor(b.u),r=Math.floor(b.v),F=b.way==='home'?S.toHome:S.toFood;
    if(b.way==='home'&&b.u>=COLS){let best=null,w=Infinity;for(let q=0;q<ROWS;q++){const d=F[cell(COLS-1,q)]+Math.abs(q+.5-b.v)*1.02;if(d<w){w=d;best=q}}to={u:COLS-.5,v:best+.5+b.off[1]*.6}}
    else if(c<0)to=b.way==='home'?goal:{u:.5,v:GATE+.5};
    else if(inside(c,r)&&!(b.way==='out'&&c===COLS-1)&&!(b.way==='home'&&c===0&&r===GATE)){let w=F[cell(c,r)],n=null;for(const[x,y]of DIRS){const a=c+x,e=r+y;if(!inside(a,e)||S.full[cell(a,e)])continue;if(x&&y&&(S.full[cell(a,r)]||S.full[cell(c,e)]))continue;const q=F[cell(a,e)]+(x&&y?.414:0);if(q<w-1e-3){w=q;n=[a,e]}}
      if(n)to={u:n[0]+.5+b.off[0]*.7,v:n[1]+.5+b.off[1]*.7}}}
  const du=to.u-b.u,dv=to.v-b.v,d=Math.hypot(du,dv)||1e-6;
  if(B.hop){b.hopT-=dt;if(b.hopT<=-.5){b.hopT=.45+(b.slow>0?.5:0);b.up=0}else if(b.hopT<=0){const k=-b.hopT/.5;b.up=Math.sin(Math.PI*k)*1.25;const m=Math.min(d,v*1.9*dt);b.u+=du/d*m;b.v+=dv/d*m;b.dir=[du/d,dv/d]}}
  else{const m=Math.min(d,v*dt);b.u+=du/d*m;b.v+=dv/d*m;b.walked+=m;const k=Math.min(1,dt*9);b.dir=[b.dir[0]+(du/d-b.dir[0])*k,b.dir[1]+(dv/d-b.dir[1])*k]}
  if(b.kind==='snail'&&(b.slid=(b.slid||0)-dt)<0){b.slid=.8;S.slime.push({u:b.u,v:b.v,till:this.t+9,id:this.ids++})}
  if(b.kind==='raccoon'&&(b.knock-=dt)<0){const t=S.towers.find(t=>!t.down&&dist(t,b)<1.5);if(t){t.down=5;b.knock=3;this.say('knock',{s,id:t.id,u:t.u,v:t.v})}}
  if(b.way==='home'&&b.u<-.45){S.bugs.splice(S.bugs.indexOf(b),1);for(const f of b.has){f.at='taken';S.food.splice(S.food.indexOf(f),1);S.made.lost=(S.made.lost||0)+1;
      {const R=this.sides[1-s],used=new Set(R.food.map(f=>f.spot));let i=0;while(used.has(i)&&i<SPOTS-1)i++;f.spot=i;f.at='home';R.food.push(f);R.made.stolen++}this.say('taken',{s,id:f.id,kind:f.kind,from:1-s})}}}
along(S,b){const c=Math.max(0,Math.min(COLS-1,Math.floor(b.u))),r=Math.max(0,Math.min(ROWS-1,Math.floor(b.v))),B=BUGS[b.kind],F=b.way==='home'?S.toHome:S.toFood,d=B.fly||B.hop?(b.way==='home'?b.u:COLS-b.u):F[cell(c,r)];return(b.way==='home'&&b.has.length?100:50)-(d===Infinity?40:d)}
work(S,s,t,dt){const T=TOWERS[t.kind];if(t.down>0){t.down=Math.max(0,t.down-dt);t.aim=null;t.heat=0;return}if(!T.dmg)return;t.cool-=dt;const dmg=T.dmg*MORE[t.lv],range=T.range+t.lv*.18;
  const near=S.bugs.filter(b=>(T.air||!this.high(b))&&dist(t,b)<range);
  if(t.kind==='glass'){t.shade=this.shade(s,t);if(t.shade||!near.length){t.heat=Math.max(0,t.heat-dt*2);t.aim=null;return}let b=near.find(b=>b.id===t.aim);if(!b){b=near.sort((x,y)=>this.along(S,y)-this.along(S,x))[0];t.aim=b.id;t.heat=0}t.heat=Math.min(1,t.heat+dt/2.2);this.hurt(s,b,(dmg+(T.most*MORE[t.lv]-dmg)*t.heat**2)*dt,'glass');return}
  if(!near.length){t.aim=null;return}
  if(t.cool>0)return;t.cool=T.every;
  if(t.kind==='salt'){for(const b of near){b.slow=.7;b.slowBy=1-T.slow-t.lv*.08;this.hurt(s,b,dmg*(b.kind==='snail'?T.salted:1),'salt')}this.say('shot',{s,id:t.id,kind:'salt',range});return}
  const b=near.sort((x,y)=>this.along(S,y)-this.along(S,x))[0];t.aim=b.id;this.say('shot',{s,id:t.id,kind:t.kind,to:b.id,u:b.u,v:b.v,up:this.high(b)?1:0});
  if(T.splash){for(const o of[...S.bugs])if(dist(o,b)<T.splash&&(T.air||!this.high(o)))this.hurt(s,o,dmg*(this.high(o)?T.air:1),t.kind)}else this.hurt(s,b,dmg,t.kind)}
// the way a bug on foot would take now, for the thread on the lawn
path(s){const S=this.sides[s],P=[{u:-.5,v:GATE+.5},{u:.5,v:GATE+.5}];let c=0,r=GATE,n=0;while(c<COLS-1&&n++<200){let w=S.toFood[cell(c,r)],q=null;for(const[x,y]of DIRS){const a=c+x,e=r+y;if(!inside(a,e)||S.full[cell(a,e)]||x&&y&&(S.full[cell(a,r)]||S.full[cell(c,e)]))continue;const d=S.toFood[cell(a,e)]+(x&&y?.414:0);if(d<w-1e-3){w=d;q=[a,e]}}if(!q)break;[c,r]=q;P.push({u:c+.5,v:r+.5})}P.push({u:COLS+.35,v:r+.5});return P}
}
root.Rules={COLS,ROWS,GATE,STEP,TIME,FOOD,PAY,SLAP,SPOTS,TOWERS,BUGS,KINDS,MORE,Game,spot,cell,inside,field,EDGE,DOOR,dist,random,grow};
})(typeof module!=='undefined'?module.exports:window);
