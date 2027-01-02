// The rules, without anything to look at: node check.js plays them. Everything that happens is also written down in game.log, which the picture plays back.
(root=>{
const ROOMS=root.ROOMS||require('./rooms.js');
const RULES={reach:1.9,high:2,jump:4.5,shove:3.5,help:6,rest:.5,boom:3,doze:1,dozier:2,noise:4};
const HEROES={
fighter:{name:'Hilda',job:'Fighter',line:'Hits things. Then hits the thing next to it.',hp:30,ac:16,speed:9,hit:6,brawn:5,nimble:0,wits:0,locks:1,kit:['sword','swing','wind']},
rogue:{name:'Pim',job:'Rogue',line:'Your loot is their loot. They just haven’t told you yet.',hp:21,ac:15,speed:10.5,hit:6,brawn:0,nimble:5,wits:1,locks:8,kit:['dagger','pocket','slip']},
wizard:{name:'Quill',job:'Wizard',line:'Read about fire once. Never got over it.',hp:18,ac:13,speed:9,hit:6,brawn:-1,nimble:2,wits:4,locks:3,kit:['bolt','fireball','blink']},
cleric:{name:'Odile',job:'Cleric',line:'Puts you back on your feet and takes what the others are carrying off theirs.',hp:25,ac:16,speed:9,hit:5,brawn:2,nimble:0,wits:5,locks:0,kit:['mace','command','word']},
ranger:{name:'Fenn',job:'Ranger',line:'Shoots from the ledge. The ferret does the rest.',hp:21,ac:14,speed:9,hit:6,brawn:1,nimble:3,wits:2,locks:3,kit:['bow','snare','fetch']}};
const MONSTERS={
goblin:{name:'Goblin',hp:9,ac:13,speed:9,hit:4,brawn:0,nimble:2,wits:-1,kit:['chop'],purse:10,r:.42},
skeleton:{name:'Skeleton',hp:14,ac:13,speed:9,hit:4,brawn:1,nimble:1,wits:0,kit:['rusty'],purse:14,r:.42},
archer:{name:'Bone Archer',hp:11,ac:12,speed:7.5,hit:4,brawn:0,nimble:2,wits:0,kit:['bonebow'],purse:16,r:.42},
mimic:{name:'Not a Chest',hp:22,ac:12,speed:6,hit:5,brawn:4,nimble:0,wits:0,kit:['bite'],purse:50,r:.55},
cube:{name:'Gelatinous Cube',hp:32,ac:7,speed:4.5,hit:5,brawn:30,nimble:-3,wits:-5,kit:['engulf'],purse:70,r:1.05},
dragon:{name:'Dragon',hp:60,ac:16,speed:7.5,hit:7,brawn:30,nimble:0,wits:5,kit:['maw','breath'],purse:150,r:1.9}};
// cost: a = action, b = bonus action. at: who or what it's aimed at. uses: per room
const DO={
sword:{name:'Greatsword',cost:'a',at:'foe',range:1.9,dice:[2,6,3],text:'2d6+3'},
swing:{name:'Big Swing',cost:'a',at:'self',range:2.7,dice:[2,6,2],uses:1,text:'2d6+2 to everyone around you, friends included',all:1},
wind:{name:'Second Wind',cost:'b',at:'self',uses:1,heal:[1,10,5],text:'Get back 1d10+5'},
dagger:{name:'Daggers',cost:'a',at:'foe',range:1.9,dice:[1,6,4],sneak:[2,6],text:'1d6+4, and 2d6 more with a friend next to them or an advantage'},
pocket:{name:'Pickpocket',cost:'a',at:'rival',range:1.9,skill:'locks',dc:13,text:'Half of what a rival carries'},
slip:{name:'Slip Away',cost:'b',at:'self',text:'4 m more, and nobody gets to hit you for leaving'},
bolt:{name:'Fire Bolt',cost:'a',at:'foe',range:18,far:1,fire:1,dice:[1,10,2],text:'1d10+2. Lights barrels'},
fireball:{name:'Fireball',cost:'a',at:'point',range:15,area:3,fire:1,dice:[4,6,0],save:14,uses:1,text:'4d6 to everyone in it, half if they dodge'},
blink:{name:'Misty Step',cost:'b',at:'point',range:9,uses:1,text:'Be somewhere else, up to 9 m away'},
mace:{name:'Mace',cost:'a',at:'foe',range:1.9,dice:[1,8,3],text:'1d8+3'},
command:{name:'Command: Drop!',cost:'a',at:'rival',range:12,skill:'wits',dc:12,uses:1,text:'A rival puts down everything they carry'},
word:{name:'Healing Word',cost:'b',at:'friend',range:12,uses:2,heal:[1,8,4],text:'1d8+4, and the fallen get up'},
bow:{name:'Longbow',cost:'a',at:'foe',range:18,far:1,dice:[1,8,4],text:'1d8+4'},
snare:{name:'Snare Shot',cost:'a',at:'foe',range:18,far:1,dice:[1,6,3],hold:1,uses:1,text:'1d6+3, and they can’t move on their next turn'},
fetch:{name:'Fetch!',cost:'b',at:'loot',range:9,uses:2,text:'The ferret brings you something that’s lying around'},
shove:{name:'Shove',cost:'b',at:'foe',range:1.9,skill:'brawn',text:'Push them 3.5 m. Holes and ledges welcome'},
jump:{name:'Jump',cost:'b',at:'point',range:4.5,text:'Over holes, onto ledges, away from trouble'},
dash:{name:'Dash',cost:'a',at:'self',text:'Move as far again'},
chop:{cost:'a',at:'foe',range:1.9,dice:[1,6,2],name:'Cleaver'},rusty:{cost:'a',at:'foe',range:1.9,dice:[1,8,2],name:'Rusty Sword'},bonebow:{cost:'a',at:'foe',range:14,far:1,dice:[1,6,2],name:'Bone Bow'},
bite:{cost:'a',at:'foe',range:2.1,dice:[2,6,3],name:'Bite'},engulf:{cost:'a',at:'foe',range:2.2,dice:[1,8,2],hold:1,name:'Engulf'},maw:{cost:'a',at:'foe',range:3.6,dice:[2,8,3],name:'Bite'},breath:{cost:'a',at:'point',range:9,cone:.62,fire:1,dice:[4,6,0],save:14,name:'Fire Breath'}};
const EXTRA=['shove','jump','dash'];
const THINGS={c:{type:'coins',v:8,names:['Loose change','Coins, some of them chocolate','A tip jar']},v:{type:'goblet',v:20,names:['A goblet, unwashed','A goblet with somebody’s name on it']},g:{type:'gem',v:25,names:['A ruby, possibly glass','A very red stone']},h:{type:'hoard',v:35,names:['An armful of dragon money','Gold, still warm']},R:{type:'crown',v:90,names:['The crown it was sleeping next to']}};
const TREASURE=['A silver ladle','The deed to a swamp','Gilded false teeth','A crown for a small dog','A portrait of a rich potato','Eleven left earrings','A solid gold sock','The good cutlery','A map to this chest','A tiny, expensive horse'];
const W=22,H=14,C=.5,NX=W/C,NY=H/C,TALL={'#':1,P:1,S:1},SOLID={'#':1,P:1,S:1,F:1};
const dist=(a,b)=>Math.hypot(a.x-b.x,a.y-b.y);

class Game{
constructor(o={}){this.seed=(o.seed??Date.now())>>>0;this.log=[];this.bank=[0,0];this.items=[[],[]];this.n=-1;this.next=1;this.over=false;this.names=o.names||['Red','Blue'];
  this.heroes=(o.picks||[['fighter','rogue','cleric'],['wizard','ranger','fighter']]).flatMap((p,s)=>p.map(k=>({...HEROES[k],id:this.next++,side:s,kind:k,max:HEROES[k].hp,r:.42,carry:0,bag:[],hero:true})));this.enter()}
rnd(){let t=this.seed=this.seed+0x6D2B79F5|0;t=Math.imul(t^t>>>15,1|t);t^=t+Math.imul(t^t>>>7,61|t);return((t^t>>>14)>>>0)/4294967296}
die(n){return 1+Math.floor(this.rnd()*n)}dice([n,s,p=0],twice){let t=p;for(let i=0;i<n*(twice?2:1);i++)t+=this.die(s);return t}
tell(t,o={}){const hp={},carry={};for(const u of this.units){hp[u.id]=u.hp;carry[u.id]=u.carry}const c=this.units[this.order?.[this.at]]??this.now;this.log.push({t,...o,snap:{hp,carry,bank:[...this.bank],round:this.round}})}
unit(id){return this.units.find(u=>u.id===id)}
get now(){return this.order&&this.unit(this.order[this.at])}
// ---- the room
enter(){this.n++;const R=this.room=ROOMS[this.n],full=r=>r+[...r].reverse().join('');this.ground=R.ground.map(full);this.floor=null;this.round=1;this.doze=RULES.doze;this.loot=[];this.chests=[];this.barrels=[];this.units=[];this.order=null;this.at=0;
  const bad=Math.floor(this.rnd()*3);let pair=0;const names={};
  const put=(ch,x,y,side)=>{const at={x,y};if('123'.includes(ch)){const h=this.heroes.filter(h=>h.side===side)[this.seat[side]++];Object.assign(h,at);return}
    if(THINGS[ch]){const T=THINGS[ch];this.loot.push({id:this.next++,type:T.type,...at,value:T.v,name:names[ch+y+side%2]||T.names[Math.floor(this.rnd()*T.names.length)]})}
    else if('CXM'.includes(ch))this.chests.push({id:this.next++,...at,value:ch==='X'?R.big:R.chest,big:ch==='X',mimic:ch==='M'&&y===this.mim,name:TREASURE[Math.floor(this.rnd()*TREASURE.length)],open:false});
    else if(ch==='b')this.barrels.push({id:this.next++,...at,barrel:true,ac:8,hp:1,r:.35});
    else{const k={G:'goblin',K:'skeleton',A:'archer',Q:'cube',D:'dragon'}[ch];this.spawn(k,x,y)}};
  this.seat=[0,0];const ms=R.things.map((r,y)=>r.includes('M')?y+.5:0).filter(Boolean);this.mim=ms[bad%Math.max(1,ms.length)];
  R.things.forEach((r,y)=>[...r].forEach((ch,x)=>{if(ch!=='.'&&ch!==' '){put(ch,x+.5,y+.5,0);put(ch,W-x-.5,y+.5,1)}}));for(const[ch,y]of R.mid)put(ch,W/2,y,2);
  for(const h of this.heroes){h.hp=this.n?Math.min(h.max,Math.max(0,h.hp)+Math.ceil(h.max*RULES.rest)):h.max;Object.assign(h,{carry:0,bag:[],out:false,held:0,prone:false,uses:{}});this.fresh(h)}
  this.units.unshift(...this.heroes);this.worth=[...this.loot,...this.chests].reduce((a,l)=>a+l.value,0);
  const roll=this.units.filter(u=>!u.asleep).map(u=>({id:u.id,v:this.die(20)+u.nimble+this.rnd()*.5}));
  // the parties take turns with each other, monsters come in where they rolled
  roll.sort((a,b)=>b.v-a.v);const by=s=>roll.filter(r=>this.unit(r.id).side===s),a=by(0),b=by(1),first=a.reduce((t,r)=>t+r.v,0)+(this.bank[1]-this.bank[0])*.05>=b.reduce((t,r)=>t+r.v,0)?0:1,heroes=[];for(let i=0;i<3;i++)heroes.push((first?b:a)[i],(first?a:b)[i]);
  let h=0;this.order=roll.map(r=>this.unit(r.id).side===2?r.id:heroes[h++].id);this.tell('room',{n:this.n});this.tell('order',{order:[...this.order]});this.start()}
spawn(k,x,y){const M=MONSTERS[k],u={...M,id:this.next++,side:2,kind:k,max:M.hp,x,y,carry:0,bag:[],uses:{},asleep:k==='dragon',held:0};this.fresh(u);this.units.push(u);return u}
fresh(u){u.left=u.held?0:u.speed;u.act=1;u.bonus=1;u.react=1;u.slip=false}
cell(x,y){const r=this.ground[Math.floor(y)];return r&&r[Math.floor(x)]||'#'}
height(x,y){const c=this.cell(x,y);return c==='^'?1.2:c==='/'?.6:c===' '?-4:0}
solid(x,y){return!!SOLID[this.cell(x,y)]}
up(u){return u.hp>0&&!u.out}
foes(u){return this.units.filter(t=>t.side!==u.side&&this.up(t))}
grid(u){// what stands in the way of this one: 0 free, 1 can pass but not stop, 2 blocked, 3 a hole
  const r=Math.min(u.r,.8);if(!this.floor){const g=this.floor=new Uint8Array(NX*NY);this.high=new Float32Array(NX*NY);for(let j=0;j<NY;j++)for(let i=0;i<NX;i++){const x=(i+.5)*C,y=(j+.5)*C;let v=0;for(const[a,b]of[[0,0],[.2,0],[-.2,0],[0,.2],[0,-.2]])if(this.solid(x+a,y+b))v=2;if(v<2&&this.cell(x,y)===' ')v=3;if(!v&&(x<.4||y<.4||x>W-.4||y>H-.4))v=1;g[j*NX+i]=v;this.high[j*NX+i]=this.height(x,y)}}const g=this.floor.slice();
  const block=(o,R,v)=>{for(let j=Math.max(0,Math.floor((o.y-R)/C));j<Math.min(NY,(o.y+R)/C+1);j++)for(let i=Math.max(0,Math.floor((o.x-R)/C));i<Math.min(NX,(o.x+R)/C+1);i++){const k=j*NX+i;if(Math.hypot((i+.5)*C-o.x,(j+.5)*C-o.y)<R&&g[k]<v)g[k]=v}};
  for(const c of this.chests)if(!c.gone)block(c,.45+r*.8,2);for(const b of this.barrels)block(b,.3+r*.8,2);for(const t of this.units)if(t!==u&&this.up(t))block(t,t.r+r*.85,t.side===u.side?1:2);return g}
field(u){const g=this.grid(u),cost=new Float32Array(NX*NY).fill(1e9),prev=new Int16Array(NX*NY).fill(-1),i0=Math.min(NX-1,Math.floor(u.x/C)),j0=Math.min(NY-1,Math.floor(u.y/C)),s=j0*NX+i0,q=[[0,s]];cost[s]=Math.hypot((i0+.5)*C-u.x,(j0+.5)*C-u.y)*.5;q[0][0]=cost[s];
  const hh=k=>this.high[k];
  while(q.length){let b=0;const[c,k]=q[0],last=q.pop();if(q.length){let i=0;for(;;){let l=2*i+1;if(l>=q.length)break;if(l+1<q.length&&q[l+1][0]<q[l][0])l++;if(q[l][0]>=last[0])break;q[i]=q[l];i=l}q[i]=last}
    if(c>cost[k]+1e-4||c>42)continue;const i=k%NX,j=Math.floor(k/NX),h=hh(k);for(let dj=-1;dj<2;dj++)for(let di=-1;di<2;di++){if(!di&&!dj)continue;const a=i+di,e=j+dj;if(a<0||e<0||a>=NX||e>=NY)continue;const n=e*NX+a;if(g[n]>1||Math.abs(hh(n)-h)>.7)continue;if(di&&dj&&(g[j*NX+a]>1||g[e*NX+i]>1||Math.abs(hh(j*NX+a)-h)>.7||Math.abs(hh(e*NX+i)-h)>.7))continue;
      const d=c+(di&&dj?C*1.4142:C)*(this.cell((a+.5)*C,(e+.5)*C)==='~'?2:1);if(d<cost[n]-1e-4){cost[n]=d;prev[n]=k;let p=q.length;q.push([d,n]);while(p){const o=p-1>>1;if(q[o][0]<=d)break;q[p]=q[o];p=o}q[p]=[d,n]}}}
  return{cost,prev,g,s,u}}
clear(F,a,b){const n=Math.ceil(dist(a,b)/.12);let h=this.height(a.x,a.y),slow=this.cell(a.x,a.y)==='~';for(let i=1;i<=n;i++){const x=a.x+(b.x-a.x)*i/n,y=a.y+(b.y-a.y)*i/n,k=Math.floor(y/C)*NX+Math.floor(x/C),e=this.height(x,y);if(F.g[k]>1&&k!==F.s||Math.abs(e-h)>.7||(this.cell(x,y)==='~')!==slow)return false;h=e}return true}
length(pts){let c=0;for(let i=1;i<pts.length;i++){const m={x:(pts[i].x+pts[i-1].x)/2,y:(pts[i].y+pts[i-1].y)/2};c+=dist(pts[i],pts[i-1])*(this.cell(m.x,m.y)==='~'?2:1)}return c}
route(F,k,end){if(F.cost[k]>=1e9)return null;const raw=[];for(let i=k;i>=0;i=F.prev[i])raw.unshift({x:(i%NX+.5)*C,y:(Math.floor(i/NX)+.5)*C});raw[0]={x:F.u.x,y:F.u.y};if(end){if(raw.length>1&&this.clear(F,raw[raw.length-1],end))raw[raw.length-1]=end}if(raw.length===1)return end?{pts:[raw[0],end],cost:dist(raw[0],end)}:{pts:raw,cost:0};
  const pts=[raw[0]];let i=0;while(i<raw.length-1){let j=raw.length-1;while(j>i+1&&!this.clear(F,raw[i],raw[j]))j--;pts.push(raw[j]);i=j}return{pts,cost:this.length(pts)}}
index(x,y){return Math.min(NY-1,Math.max(0,Math.floor(y/C)))*NX+Math.min(NX-1,Math.max(0,Math.floor(x/C)))}
// the way to a spot, as far as the legs carry
walk(F,x,y,left=F.u.left){let k=this.index(x,y),end={x,y};if(F.g[k]||F.cost[k]>=1e9){let b=1e9,n=-1;for(let i=0;i<F.g.length;i++)if(!F.g[i]&&F.cost[i]<1e9){const d=Math.hypot((i%NX+.5)*C-x,(Math.floor(i/NX)+.5)*C-y)+F.cost[i]*.02;if(d<b){b=d;n=i}}if(n<0||b>2)return null;k=n;end=null}const p=this.route(F,k,end);if(!p)return null;p.far=p.cost>left+.05;return p}
// the part of a way that the legs still manage
clip(u,p){let left=u.left-.05;const out=[p.pts[0]];for(let i=1;i<p.pts.length;i++){const a=p.pts[i-1],b=p.pts[i],c=this.length([a,b]);if(c<=left){out.push(b);left-=c;continue}const t=left/c;out.push({x:a.x+(b.x-a.x)*t,y:a.y+(b.y-a.y)*t});break}const e=out[out.length-1],q=this.walk(this.field(u),e.x,e.y);return!q||q.far||q.cost<.4?null:q}
sees(a,b){const n=Math.ceil(dist(a,b)/.2);for(let i=1;i<n;i++)if(TALL[this.cell(a.x+(b.x-a.x)*i/n,a.y+(b.y-a.y)*i/n)])return false;return true}
gap(u,t){return dist(u,t)-(t.r?t.r-.42:0)}
reaches(u,d,t,from=u){return this.gap(from,t)<=d.range+.05&&(d.range<3||this.sees(from,t))&&(d.range>3||Math.abs(this.height(from.x,from.y)-this.height(t.x,t.y))<1)}
// nearest place from which it works
stand(F,d,t,left=F.u.left){if(this.reaches(F.u,d,t))return{pts:[{x:F.u.x,y:F.u.y}],cost:0};let b=1e9,n=-1;for(let k=0;k<F.g.length;k++){if(F.g[k]||F.cost[k]>=b+6||F.cost[k]>=1e9)continue;const p={x:(k%NX+.5)*C,y:(Math.floor(k/NX)+.5)*C};if(Math.abs(p.x-t.x)>d.range+2||Math.abs(p.y-t.y)>d.range+2)continue;if(!this.reaches(F.u,d,t,p))continue;let s=F.cost[k];if(d.far){if(this.height(p.x,p.y)>.9)s-=2;if(this.foes(F.u).some(f=>!f.asleep&&dist(f,p)<2))s+=4}if(s<b){b=s;n=k}}if(n<0)return null;const p=this.route(F,n);p.far=p.cost>left+.05;return p}
threats(u,pts){if(u.slip)return[];const out=[];for(const f of this.foes(u)){if(!f.react||f.asleep||f.held&&f.kind!=='cube'||f.kit.every(k=>DO[k].far)&&f.side===2)continue;const R=RULES.reach+(f.r-.42);let was=dist(pts[0],f)<=R;for(let i=1;i<pts.length;i++){const n=Math.max(1,Math.ceil(dist(pts[i-1],pts[i])/.15));let hit=false;for(let s=1;s<=n;s++){const p={x:pts[i-1].x+(pts[i].x-pts[i-1].x)*s/n,y:pts[i-1].y+(pts[i].y-pts[i-1].y)*s/n},is=dist(p,f)<=R;if(was&&!is){out.push({foe:f,seg:i,...p});hit=true;break}was=is}if(hit)break}}return out.sort((a,b)=>a.seg-b.seg||dist(pts[a.seg-1],a)-dist(pts[b.seg-1],b))}
// ---- chances
odds(u,id,t,from=u){const d=DO[id],why=[];let need,mod,adv=0;
  if(d.skill||id==='open'){mod=id==='open'?u.locks:u[d.skill];need=id==='shove'?9+t.brawn:d.dc??13;if(id==='shove'&&u.kind==='fighter'){adv++;why.push('Hilda shoves for a living')}}
  else{mod=u.hit;need=t.ac;if(d.far){const h=this.height(from.x,from.y)-this.height(t.x,t.y);if(h>.9){mod+=RULES.high;why.push('+2 from up here')}else if(h<-.9){mod-=RULES.high;why.push('−2 from down there')}if(this.foes(u).some(f=>!f.asleep&&dist(f,from)<1.9)){adv--;why.push('Someone’s in your face')}}
    if(t.asleep||t.held||t.prone){adv++;why.push(t.asleep?'It’s asleep':t.held?'They’re stuck':'They’re on the floor')}}
  adv=Math.sign(adv);const p=Math.min(.95,Math.max(.05,(21+mod-need)/20)),pct=adv>0?1-(1-p)**2:adv<0?p*p:p;return{need,mod,adv,pct:Math.round(pct*100),why}}
roll(u,o,label,to){const a=this.die(20),b=this.die(20),die=o.adv>0?Math.max(a,b):o.adv<0?Math.min(a,b):a,ok=die===20||die!==1&&die+o.mod>=o.need;this.tell('roll',{id:u.id,to:to?.id,label,die,other:o.adv?(die===a?b:a):0,mod:o.mod,total:die+o.mod,need:o.need,ok,crit:die===20});return{ok,crit:die===20,die}}
// ---- what can be done
can(u,id){const d=DO[id];return!!(d&&(d.cost==='a'?u.act:u.bonus)&&!(d.uses&&(u.uses[id]||0)>=d.uses)&&!(u.held&&(id==='jump'||id==='slip'||id==='dash')))}
left(u,id){const d=DO[id];return d.uses?d.uses-(u.uses[id]||0):null}
targets(u,id){const d=DO[id];return d.at==='foe'?[...this.foes(u).filter(f=>id!=='shove'||f.brawn<30),...(id==='shove'?[]:this.barrels)]:d.at==='rival'?this.foes(u).filter(f=>f.hero&&f.carry>0):d.at==='friend'?this.units.filter(f=>f.side===u.side&&!f.out&&f.hp<f.max):d.at==='loot'?this.loot:[]}
spot(u,id,x,y){// is this a place to land?
  const d=DO[id];if(Math.hypot(x-u.x,y-u.y)>d.range+.05)return false;if(id==='fireball')return this.sees(u,{x,y})&&!TALL[this.cell(x,y)];const g=this.grid(u);return!g[this.index(x,y)]&&this.sees(u,{x,y})}
// off somebody else's toes: the nearest free place
settle(u){const g=this.grid(u);if(!g[this.index(u.x,u.y)])return;let b=1e9,n=-1;for(let i=0;i<g.length;i++)if(!g[i]){const x=(i%NX+.5)*C,y=(Math.floor(i/NX)+.5)*C,d=Math.hypot(x-u.x,y-u.y)+Math.abs(this.height(x,y)-this.height(u.x,u.y))*3;if(d<b){b=d;n=i}}if(n<0)return;u.x=(n%NX+.5)*C;u.y=(Math.floor(n/NX)+.5)*C;this.tell('shuffle',{id:u.id,x:u.x,y:u.y})}
spend(u,id){const d=DO[id];if(d.cost==='a')u.act=0;else u.bonus=0;if(d.uses)u.uses[id]=(u.uses[id]||0)+1}
go(pts){const u=this.now;if(!u||u.held||pts.length<2||this.length(pts)>u.left+.1)return false;return this.stroll(u,pts)}
stroll(u,pts){pts=pts.map(p=>({x:p.x,y:p.y}));const walked=(a)=>{u.left=Math.max(0,u.left-this.length(a));const end=a[a.length-1];this.tell('walk',{id:u.id,pts:a});this.collect(u,a);u.x=end.x;u.y=end.y};
  let guard=0;while(pts.length>1&&this.up(u)&&guard++<9){const t=this.threats(u,pts)[0];if(!t){walked(pts);break}const a=[...pts.slice(0,t.seg),{x:t.x,y:t.y}];walked(a);pts=[{x:t.x,y:t.y},...pts.slice(t.seg)];t.foe.react=0;this.tell('chance',{id:t.foe.id,to:u.id});this.strike(t.foe,t.foe.kit.find(k=>DO[k].at==='foe'&&!DO[k].far)||(t.foe.hero?'fist':t.foe.kit[0]),u);if(this.over||!this.order)return true}return true}
collect(u,pts){if(!u.hero)return;for(let i=1;i<pts.length;i++){const n=Math.max(1,Math.ceil(dist(pts[i-1],pts[i])/.25));for(let s=0;s<=n;s++){const p={x:pts[i-1].x+(pts[i].x-pts[i-1].x)*s/n,y:pts[i-1].y+(pts[i].y-pts[i-1].y)*s/n};for(const l of[...this.loot])if(dist(l,p)<(l.type==='hoard'?1.25:.85)&&Math.abs(this.height(l.x,l.y)-this.height(p.x,p.y))<.7)this.take(u,l)}}}
take(u,l){const i=this.loot.indexOf(l);if(i>=0)this.loot.splice(i,1);u.carry+=l.value;u.bag.push({name:l.name,value:l.value,type:l.type});this.tell('loot',{id:u.id,loot:l.id,value:l.value,name:l.name,type:l.type,x:l.x,y:l.y});this.creak(u,0)}
creak(u,extra){const d=this.units.find(t=>t.kind==='dragon'&&t.asleep);if(!d)return;const die=this.die(20),wake=die<=this.doze+extra;this.tell('creak',{id:u.id,die,need:this.doze+extra,wake});this.doze+=RULES.dozier;if(wake)this.wake(d)}
wake(d){if(!d.asleep)return;d.asleep=false;this.fresh(d);this.order.splice(this.at+1,0,d.id);this.tell('wake',{id:d.id});this.tell('order',{order:[...this.order]})}
// half: whoever falls keeps every other thing, stuffed down their boots
drop(u,half,at=u){if(!u.bag.length)return;let out=u.bag;if(half){out=[...u.bag].sort((a,b)=>b.value-a.value).filter((b,i)=>i%2===0)}const got=out.map((b,i)=>{const a=i*2.4+1,r=u.bag.length>1?.45:.1;let x=at.x+Math.cos(a)*r,y=at.y+Math.sin(a)*r;if(this.solid(x,y)||this.cell(x,y)===' '||Math.abs(this.height(x,y)-this.height(at.x,at.y))>.5){x=at.x;y=at.y}return{id:this.next++,type:b.type,name:b.name,value:b.value,x,y}});u.bag=u.bag.filter(b=>!out.includes(b));u.carry=u.bag.reduce((t,b)=>t+b.value,0);this.loot.push(...got);this.tell('drop',{id:u.id,loot:got.map(g=>({...g}))})}
hurt(t,n,kind,by){if(t.barrel){this.boom(t);return}if(!this.up(t))return;if(t.asleep)this.wake(t);t.hp=Math.max(0,t.hp-n);this.tell('hurt',{id:t.id,n,kind,by:by?.id});if(!t.hp)this.fall(t)}
fall(t){if(t.hero){this.tell('down',{id:t.id});this.drop(t,true)}else{this.tell('dead',{id:t.id});if(t.purse){t.bag=[{name:{cube:'What the cube had for lunch',dragon:'A dragon’s tooth, gold-capped',mimic:'What the chest was pretending to hold'}[t.kind]||'A '+t.name.toLowerCase()+'’s savings',value:t.purse,type:t.purse>60?'hoard':'coins'}];this.drop(t)}}}
boom(b){const i=this.barrels.indexOf(b);if(i<0)return;this.barrels.splice(i,1);this.tell('boom',{x:b.x,y:b.y,r:RULES.boom,barrel:b.id});const D=this.dice([3,6]);for(const t of[...this.units])if(this.up(t)&&dist(t,b)<RULES.boom+t.r-.4)this.hurt(t,this.die(20)+t.nimble>=13?Math.floor(D/2):D,'fire');for(const o of[...this.barrels])if(dist(o,b)<RULES.boom)this.boom(o);this.creak(this.now||this.heroes[0],RULES.noise)}
strike(u,id,t){const d=DO[id],o=this.odds(u,id,t),helped=d.sneak&&(o.adv>0||this.units.some(f=>f!==u&&f!==t&&f.side===u.side&&this.up(f)&&dist(f,t)<2.2)),r=this.roll(u,o,d.name,t);this.tell('strike',{id:u.id,to:t.id,with:id,x:t.x,y:t.y,ok:r.ok,sneak:!!(helped&&r.ok)});if(!r.ok){this.tell('miss',{id:t.id,by:u.id});if(t.asleep)this.creak(u,RULES.noise);return false}
  const n=this.dice(d.dice,r.crit)+(helped?this.dice(d.sneak,r.crit):0);this.hurt(t,n,d.fire?'fire':'hit',u);if(d.hold&&this.up(t)&&!t.barrel){t.held=1;this.tell('held',{id:t.id})}return true}
blast(u,id,x,y){const d=DO[id];this.tell('blast',{id:u.id,with:id,x,y,r:d.area||d.range});const D=this.dice(d.dice),ang=Math.atan2(y-u.y,x-u.x),inside=t=>{if(d.area)return dist(t,{x,y})<d.area+(t.r||.4)-.35;const a=Math.atan2(t.y-u.y,t.x-u.x)-ang;return t!==u&&this.gap(u,t)<d.range&&Math.abs(Math.atan2(Math.sin(a),Math.cos(a)))<d.cone&&this.sees(u,t)};
  for(const t of[...this.units])if(this.up(t)&&inside(t)){const v=this.die(20)+t.nimble>=d.save;this.hurt(t,v?Math.floor(D/2):D,'fire',u)}for(const b of[...this.barrels])if(inside(b))this.boom(b);if(d.area)this.creak(u,RULES.noise)}
// where a shove would send them
slide(u,t){const a=Math.atan2(t.y-u.y,t.x-u.x),far=RULES.shove+(u.kind==='fighter'?1:0),h0=this.height(t.x,t.y),from={x:t.x,y:t.y};let x=t.x,y=t.y,last=from,pit=false,ledge=false;for(let s=.2;s<=far;s+=.2){const nx=t.x+Math.cos(a)*s,ny=t.y+Math.sin(a)*s;if(nx<.4||ny<.4||nx>W-.4||ny>H-.4||this.solid(nx,ny)||this.height(nx,ny)>this.height(x,y)+.7||[...this.units.filter(o=>o!==t&&this.up(o)),...this.barrels,...this.chests.filter(c=>!c.gone)].some(o=>dist(o,{x:nx,y:ny})<(o.r||.45)+.3))break;x=nx;y=ny;if(this.cell(x,y)===' '){pit=true;break}last={x,y};if(this.height(x,y)<h0-.9)ledge=true}
  return{from,x,y,last,pit,ledge}}
push(u,t){const{from,x,y,last,pit,ledge}=this.slide(u,t);
  t.x=x;t.y=y;this.tell('push',{id:t.id,by:u.id,from,x,y,pit,ledge});if(pit){t.x=last.x;t.y=last.y;this.drop(t,true);if(!t.hero&&t.purse)t.bag=[{name:'A '+t.name.toLowerCase()+'’s savings, caught on the edge',value:t.purse,type:'coins'}],this.drop(t);t.out=true;if(!t.hero)t.hp=0;this.tell('gone',{id:t.id})}else{this.collect(t,[from,{x,y}]);if(ledge&&this.up(t)){t.prone=true;this.hurt(t,this.dice([1,6]),'fall',u)}}}
use(id,t){const u=this.now,d=DO[id];if(!u||!this.can(u,id))return false;
  if(d.at==='foe'||d.at==='rival'||d.at==='friend'||d.at==='loot'){if(!t||!this.reaches(u,d,t))return false}else if(d.at==='point'&&id!=='breath'&&!this.spot(u,id,t.x,t.y))return false;this.spend(u,id);
  if(id==='dash'){u.left+=u.speed;this.tell('cry',{id:u.id,text:'Dash'})}else if(id==='slip'){u.left+=4;u.slip=true;this.tell('cry',{id:u.id,text:'Slip Away'})}
  else if(d.heal){const w=d.at==='self'?u:t,was=w.hp;w.hp=Math.min(w.max,w.hp+this.dice(d.heal));this.tell('heal',{id:w.id,by:u.id,n:w.hp-was,rise:!was});if(!was&&!w.out){w.prone=false;this.settle(w);if(!this.order.includes(w.id))this.order.push(w.id)}}
  else if(id==='shove'){if(this.roll(u,this.odds(u,id,t),d.name,t).ok)this.push(u,t);else this.tell('miss',{id:t.id,by:u.id,shove:1})}
  else if(id==='pocket'){if(this.roll(u,this.odds(u,id,t),d.name,t).ok){const by=[...t.bag].sort((a,b)=>b.value-a.value),got=[];let v=0;for(const b of by)if(v+b.value<=t.carry/2||!got.length){got.push(b);v+=b.value}t.bag=t.bag.filter(b=>!got.includes(b));t.carry-=v;u.bag.push(...got);u.carry+=v;this.tell('steal',{id:u.id,from:t.id,value:v})}else this.tell('miss',{id:t.id,by:u.id,shove:1})}
  else if(id==='command'){if(this.roll(u,this.odds(u,id,t),d.name,t).ok){this.tell('cry',{id:u.id,text:'Drop!',big:1});this.drop(t)}else this.tell('miss',{id:t.id,by:u.id,shove:1})}
  else if(id==='fetch'){this.tell('fetch',{id:u.id,x:t.x,y:t.y,loot:t.id});this.take(u,t)}
  else if(id==='swing'){this.tell('swing',{id:u.id,r:d.range});for(const f of this.units.filter(f=>f!==u&&this.up(f)&&this.reaches(u,d,f)))this.strikeAll(u,id,f)}
  else if(id==='jump'||id==='blink'){const from={x:u.x,y:u.y};u.x=t.x;u.y=t.y;this.tell('leap',{id:u.id,from,x:t.x,y:t.y,blink:id==='blink'});this.collect(u,[t,t])}
  else if(d.area||d.cone)this.blast(u,id,t.x,t.y);else this.strike(u,id,t);this.check();return true}
strikeAll(u,id,f){const o=this.odds(u,id,f),r=this.die(20);if(r===20||r!==1&&r+o.mod>=o.need)this.hurt(f,this.dice(DO[id].dice),'hit',u);else this.tell('miss',{id:f.id,by:u.id})}
open(c){const u=this.now;if(!u?.act||c.open||c.gone||dist(u,c)>1.95)return false;u.act=0;const r=this.roll(u,this.lock(u),c.mimic?'Lock':'Lock',c);if(c.mimic){c.gone=true;const m=this.spawn('mimic',c.x,c.y);this.order.splice(this.at+1,0,m.id);this.tell('mimic',{id:m.id,chest:c.id});this.tell('order',{order:[...this.order]});if(this.up(u))this.strike(m,'bite',u)}else if(r.ok){c.open=true;const l={id:-c.id,x:c.x,y:c.y,value:c.value,name:c.name,type:'chest'};this.tell('open',{id:u.id,chest:c.id});this.take(u,l)}else this.tell('cry',{id:u.id,text:'Stuck'});this.check();return true}
lock(u){const adv=u.kind==='rogue'?1:0,mod=u.locks,need=12,p=Math.min(.95,Math.max(.05,(21+mod-need)/20));return{need,mod,adv,pct:Math.round((adv?1-(1-p)**2:p)*100),why:adv?['Pim does this blindfolded']:[]}}
help(t){const u=this.now;if(!u?.act||t.hp||t.out||t.side!==u.side||dist(u,t)>1.95)return false;u.act=0;t.hp=RULES.help;t.prone=false;this.settle(t);this.tell('heal',{id:t.id,by:u.id,n:RULES.help,rise:true});return true}
// ---- turns
start(){const u=this.now;if(!u||!this.up(u)||u.asleep){this.pass();return}this.fresh(u);if(u.held){u.left=0;u.held=2}if(u.prone){u.prone=false;u.left/=2}this.tell('turn',{id:u.id})}
end(){const u=this.now;if(!u)return;if(u.held===2){u.held=0;this.tell('free',{id:u.id})}this.pass()}
pass(){if(this.over)return;for(let n=0;n<40;n++){this.at++;if(this.at>=this.order.length){this.at=0;this.round++;if(this.round>this.room.rounds){this.leave();return}this.tell('round',{n:this.round})}const u=this.now;if(u&&this.up(u)&&!u.asleep){this.start();return}}this.leave()}
get bare(){return!this.loot.length&&!this.chests.some(c=>!c.open&&!c.gone)&&!this.units.some(u=>u.side===2&&this.up(u)&&u.purse)}
check(){if(!this.over&&this.order&&(this.bare||!this.heroes.some(h=>this.up(h))))this.leave()}
leave(){const got=[0,0];for(const h of this.heroes){got[h.side]+=h.carry;this.bank[h.side]+=h.carry;this.items[h.side].push(...h.bag.map(b=>({...b,by:h.name})));h.carry=0;h.bag=[]}const last=this.n===ROOMS.length-1;this.order=null;this.tell('leave',{n:this.n,got,last});if(last){this.over=true;this.tell('done',{bank:[...this.bank]})}else this.enter()}
winner(){return this.bank[0]===this.bank[1]?-1:this.bank[0]>this.bank[1]?0:1}}
DO.fist={cost:'a',at:'foe',range:1.9,dice:[1,4,1],name:'Elbow'};
const api={Game,HEROES,MONSTERS,DO,EXTRA,RULES,W,H,C,NX,NY,dist};root.Rules=api;if(typeof module!=='undefined')module.exports=api;
})(typeof window!=='undefined'?window:globalThis);
