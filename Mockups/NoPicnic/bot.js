// The other child. Builds a wall with one gap, then a second with its gap at the other end, and sends whatever it can afford.
(root=>{
const R=root.Rules||require('./rules.js').Rules,{COLS,ROWS,GATE,TOWERS,BUGS}=R;
class Bot{
constructor(game,side,o={}){this.g=game;this.s=side;this.skill=o.skill??.8;this.rnd=R.random((o.seed||5)*31+side*7);this.wait=1+this.rnd();this.greed=o.greed??(.4+this.rnd()*.14);this.spentOn={build:0,send:0};this.n=0;
  const flip=this.rnd()<.5,row=r=>flip?ROWS-1-r:r,L=[];for(const[c,gap]of[[1,ROWS-1],[4,0],[6,ROWS-1]]){const rows=[...Array(ROWS).keys()].filter(r=>r!==gap).sort((a,b)=>Math.abs(a-GATE)-Math.abs(b-GATE));for(const r of rows)L.push([c,row(r)])}this.plan=L;
  this.list=['ketchup','ketchup','salt','ketchup','soda','swatter','glass','ketchup','soda','glass','salt','swatter','glass','ketchup','soda','glass','swatter']}
step(dt){const g=this.g,S=g.sides[this.s];if(g.over)return;
  // hands: put back what was dropped, slap what's nearly home with something
  if((this.hand=(this.hand??1)-dt)<0){this.hand=1.9-this.skill*1.2+this.rnd()*.5;const f=S.food.find(f=>f.at==='ground');if(f)g.putBack(this.s,f);else{const b=S.bugs.filter(b=>b.has.length||b.u>COLS-2.5)[0]||S.bugs[0];if(b&&this.rnd()<this.skill)g.slap(this.s,b.u,b.v)}}
  if((this.wait-=dt)>0)return;this.wait=.55+this.rnd()*.5;
  const all=this.spentOn.build+this.spentOn.send+1,fly=S.bugs.filter(b=>BUGS[b.kind].fly||BUGS[b.kind].hop).length,danger=S.bugs.some(b=>b.has.length)||S.bugs.length>9;
  if(!danger&&this.spentOn.build>80&&this.spentOn.send/all<this.greed){const can=Object.keys(BUGS).filter(k=>!g.canSend(this.s,k));if(g.t>110&&S.sugar>75&&this.rnd()<.5&&S.sugar<160)return;const k=can.includes('raccoon')?'raccoon':can[Math.floor(Math.pow(this.rnd(),.7)*can.length)];if(k&&g.send(this.s,k)){this.spentOn.send+=BUGS[k].cost;return}}
  const guns=S.towers.filter(t=>t.kind!=='juice');
  if(guns.length>4&&this.rnd()<.45){const t=guns.filter(t=>g.upCost(t)!==null&&g.upCost(t)<=S.sugar).sort((a,b)=>this.seen(S,b)-this.seen(S,a))[0];if(t){const p=g.upCost(t);if(g.upgrade(this.s,t)){this.spentOn.build+=p;return}}}
  let kind=this.list[this.n%this.list.length];if(fly>2&&this.rnd()<.5)kind='swatter';const walls=S.towers.filter(t=>t.kind==='juice').length;if(guns.length>1&&walls<guns.length*1.6&&this.rnd()<.75)kind='juice';
  if(S.sugar<TOWERS[kind].cost)return;
  for(const[c,r]of this.plan){if(g.canBuild(this.s,kind,c,r))continue;if(g.build(this.s,kind,c,r)){this.spentOn.build+=TOWERS[kind].cost;if(kind!=='juice')this.n++;return}}}
seen(S,t){return(TOWERS[t.kind].cost)*(3-t.lv)+((t.id*37)%11)}
}
root.Bot=Bot;
})(typeof module!=='undefined'?module.exports:window);
