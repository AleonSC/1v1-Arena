// Plays the monsters, and the rival's three heroes. think(game) does one thing and returns; it says false once it has nothing better to do.
(root=>{
const{DO,NX,C,dist}=root.Rules||require('./rules.js');
const mean=d=>d[0]*(d[1]+1)/2+(d[2]||0);
function monster(g,u){if(u.done){u.done=0;return false}const F=g.field(u),seen=g.foes(u).filter(f=>f.hero);if(!seen.length)return false;
  if(u.kind==='dragon'&&u.act&&(u.fire=(u.fire??1))>0){let best=null;for(const t of seen){const p=g.stand(F,{range:8,far:1},t,u.left);if(!p||p.far)continue;const e=p.pts[p.pts.length-1],a=Math.atan2(t.y-e.y,t.x-e.x);let s=-p.cost*.2;for(const f of seen){const b=Math.atan2(f.y-e.y,f.x-e.x)-a;if(dist(e,f)<10&&Math.abs(Math.atan2(Math.sin(b),Math.cos(b)))<.6)s+=8+f.carry*.1}if(!best||s>best.s)best={s,p,t}}
    if(best){if(best.p.cost>.1)g.go(best.p.pts);if(g.now===u&&u.act&&g.up(u)){g.use('breath',{x:best.t.x,y:best.t.y});u.fire=-1}return true}}
  const id=u.kit[0],d=DO[id];let best=null;if(u.act)for(const t of seen){const p=g.stand(F,d,t);if(!p)continue;const s=t.carry*.22-p.cost*(p.far?1.6:.7)-(p.far?14:0)+(t.max-t.hp)*.15+(t.kind==='wizard'?1:0);if(!best||s>best.s)best={s,p,t}}
  if(best){if(!best.p.far){if(best.p.cost>.1)g.go(best.p.pts);if(g.now===u&&g.up(u)&&u.act&&g.reaches(u,d,best.t)){g.use(id,best.t);if(u.kind==='dragon')u.fire=(u.fire||0)+1;return true}}else step(g,u,F,best.p)}
  if(u.kind==='dragon')u.fire=1;return false}
const step=(g,u,F,p)=>{const q=g.clip(u,p);return!!q&&g.go(q.pts)};
function hero(g,u){const F=g.field(u),foes=g.foes(u).filter(f=>!f.asleep),opts=[],add=(s,f,why)=>{if(s>0)opts.push({s,f,why})},risk=p=>g.threats(u,p.pts).length*(u.hp<9?9:4),nap=g.units.some(t=>t.asleep)?Math.min(12,g.doze*.8+u.carry*.03):0;
  const need=u.hp/u.max;
  // things lying around
  for(const l of g.loot){const p=g.walk(F,l.x,l.y);if(p){if(!p.far)add(l.value+9-p.cost*.6-risk(p)-nap,()=>g.go(p.pts),'grab');else if(u.act&&p.cost<u.left+u.speed)add(l.value*.7-p.cost*.4-risk(p)-nap,()=>g.use('dash'),'dash for it');else if(u.left>1&&!u.act)add(l.value*.1-p.cost*.05,()=>step(g,u,F,p),'towards')}
    if(u.kit.includes('fetch')&&g.can(u,'fetch')&&g.reaches(u,DO.fetch,l))add(l.value*.8-nap+(p&&!p.far?-12:6),()=>g.use('fetch',l),'fetch')}
  for(const c of g.chests){if(c.open||c.gone)continue;const twin=g.chests.some(o=>o.gone&&Math.abs(o.y-c.y)<.1);if(twin)continue;const p=g.stand(F,{range:1.8},c),o=g.lock(u).pct/100;if(!p)continue;if(!p.far&&u.act)add(c.value*o*.95+5-p.cost*.4-risk(p),()=>{if(p.cost>.1)g.go(p.pts);if(g.now===u&&g.up(u))g.open(c)},'open');else if(p.far&&u.left>1)add(c.value*.3-p.cost*.3-risk(p),()=>step(g,u,F,p),'to chest')}
  const worth=(t,n)=>t.barrel?0:Math.min(n,t.hp)*1.1+(n>=t.hp?9+(t.carry+(t.purse||0))*.6:0)+t.carry*.12+(t.hero?1:2)-(t.kind==='dragon'?9:0);
  for(const id of[...u.kit,'shove']){if(!g.can(u,id))continue;const d=DO[id];
    if(d.dice&&d.at==='foe')for(const t of foes){const p=g.stand(F,d,t);if(!p||p.far)continue;const e=p.pts[p.pts.length-1],o=g.odds(u,id,t,e);let n=mean(d.dice);if(d.sneak&&(o.adv>0||g.units.some(f=>f!==u&&f.side===u.side&&g.up(f)&&dist(f,t)<2.2)))n+=7;add(o.pct/100*worth(t,n)+(d.hold?3+t.carry*.1:0)-(d.uses?2:0)-p.cost*.2-risk(p),()=>{if(p.cost>.1)g.go(p.pts);if(g.now===u&&g.up(u))g.use(id,t)},id)}
    if(d.dice&&d.at==='foe'&&d.fire)for(const b of g.barrels)if(g.reaches(u,d,b)){let s=-3;for(const t of g.units)if(g.up(t)&&dist(t,b)<3)s+=(t.side===u.side?-1.6:1)*worth(t,9);add(s*.9,()=>g.use(id,b),'barrel')}
    if(id==='swing'){const n=g.units.filter(t=>t!==u&&g.up(t)&&g.reaches(u,d,t));let s=0;for(const t of n)s+=(t.side===u.side?-1.5:.7)*worth(t,9);if(n.length>1)add(s,()=>g.use(id),'swing')}
    if(id==='fireball')for(const c of foes){if(dist(u,c)>d.range||!g.spot(u,id,c.x,c.y))continue;let s=g.units.some(t=>t.asleep)?-14:-5;for(const t of g.units)if(g.up(t)&&dist(t,c)<3)s+=(t.side===u.side?-1.8:.85)*worth(t,11);add(s,()=>g.use(id,{x:c.x,y:c.y}),'fireball')}
    if(id==='pocket'||id==='command')for(const t of g.targets(u,id)){const p=g.stand(F,d,t);if(!p||p.far)continue;add(g.odds(u,id,t).pct/100*t.carry*(id==='pocket'?.9:.55)-p.cost*.2-risk(p),()=>{if(p.cost>.1)g.go(p.pts);if(g.now===u&&g.up(u))g.use(id,t)},id)}
    if(id==='word')for(const t of g.targets(u,id))if(g.reaches(u,d,t))add(t.hp?(1-t.hp/t.max)*16-6:26,()=>g.use(id,t),id);
    if(id==='wind')add((1-need)*16-6,()=>g.use(id),id);
    if(id==='shove')for(const t of foes){if(t.brawn>=30||!g.reaches(u,d,t))continue;const a=Math.atan2(t.y-u.y,t.x-u.x);let s=.6;for(let k=.4;k<=3.4;k+=.4){const x=t.x+Math.cos(a)*k,y=t.y+Math.sin(a)*k;if(g.solid(x,y))break;if(g.cell(x,y)===' '){s=16+t.carry*.8;break}if(g.height(x,y)<g.height(t.x,t.y)-.9){s=6;break}}add(s*g.odds(u,id,t).pct/100,()=>g.use(id,t),id)}
    if(id==='blink'||id==='slip'){}}
  if(g.can(u,'jump'))for(const l of g.loot){if(dist(u,l)>4.4||l.value<20)continue;const p=g.walk(F,l.x,l.y);if(p&&!p.far)continue;if(g.spot(u,'jump',l.x,l.y))add(l.value-nap,()=>g.use('jump',{x:l.x,y:l.y}),'jump')}
  if(g.can(u,'blink')&&u.kit.includes('blink'))for(const l of g.loot){if(l.value<20)continue;const p=g.walk(F,l.x,l.y);if(p&&!p.far)continue;if(g.spot(u,'blink',l.x,l.y))add(l.value*.9-nap,()=>g.use('blink',{x:l.x,y:l.y}),'blink')}
  if(u.act)for(const t of g.units)if(t.side===u.side&&!t.hp&&!t.out){const p=g.stand(F,{range:1.8},t);if(p&&!p.far)add(13-p.cost*.3-risk(p),()=>{if(p.cost>.1)g.go(p.pts);if(g.now===u&&g.up(u))g.help(t)},'help')}
  if(!opts.length){if(u.left>2&&!u.idle){u.idle=1;let b=null;for(const t of[...g.chests.filter(c=>!c.open&&!c.gone),...foes]){const p=g.stand(F,{range:t.r?2:1.8},t);if(p&&p.far&&(!b||p.cost<b.cost))b=p}if(b&&need>.3)return step(g,u,F,b)&&'on the way'}u.idle=0;return false}
  opts.sort((a,b)=>b.s-a.s);const o=opts[0];if(o.s<1){u.idle=0;return false}const was=g.log.length;o.f();if(g.log.length===was){u.idle=0;return false}return o.why}
const think=g=>{const u=g.now;if(!u||g.over)return false;return u.side===2?monster(g,u):hero(g,u)};
root.Bot={think};if(typeof module!=='undefined')module.exports={think};
})(typeof window!=='undefined'?window:globalThis);
