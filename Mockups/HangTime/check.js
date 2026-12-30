// node check.js    a hundred bot fights: how long do they last, who wins, how high do they fly?
const {Game}=require('./game.js');const T=[],c={},w=[0,0];let ys=[0,0,0],n=0,gap=0;
for(let s=1;s<=100;s++){const g=new Game(s);while(!g.over&&g.t<240){g.step(1/120);for(const p of g.p){ys[p.pos[1]<14?0:p.pos[1]<45?1:2]++;n++}gap+=Math.abs(g.p[0].pos[2]-g.p[1].pos[2]);for(const e of g.events.splice(0))c[e.k]=(c[e.k]||0)+1}T.push(g.t);if(g.over)w[g.lost]++}
T.sort((a,b)=>a-b);console.log('length',T[5]|0,T[50]|0,T[95]|0,'lost',w,'low/mid/high %',ys.map(y=>Math.round(y/n*100)),'gap',(gap/n*2).toFixed(1),c);
// swinging alone, never hit
const g=new Game(5);g.p[1].skill=0;let lo=99;g.kick=g.yank=()=>{};while(g.t<120&&!g.over){g.step(1/120);lo=Math.min(lo,g.p[0].pos[1])}console.log('alone for',g.t|0,'s, lowest',lo.toFixed(1),'speed',(g.p[0].pos[2]/g.t).toFixed(1));
