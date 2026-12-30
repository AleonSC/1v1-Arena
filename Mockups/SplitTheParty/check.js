// node check.js [matches]: two bots play whole matches, the rules are checked after everything anybody does, and the odds are printed.
const assert=require('assert'),{Game,HEROES,DO,W,H,dist}=require('./rules.js'),ROOMS=require('./rooms.js'),{think}=require('./bot.js');
const N=+(process.argv[2]||160),cp=require('child_process'),PART=process.env.PART?+process.env.PART:-1,PARTS=4;
const keys=Object.keys(HEROES),trio=[];for(let a=0;a<5;a++)for(let b=a+1;b<5;b++)for(let c=b+1;c<5;c++)trio.push([keys[a],keys[b],keys[c]]);
const sum=(a,f)=>a.reduce((t,x)=>t+f(x),0),stat={turns:0,win:[0,0,0],gold:0,close:0,down:0,wake:0,pit:0,kills:0,left:[0,0,0,0],got:[0,0,0,0],used:{},hero:{},events:{},turnsA:0};for(const k of keys)stat.hero[k]=[0,0];
const play=m=>{const picks=[trio[m%10],trio[(m*7+3)%10]],g=new Game({seed:m*7919+5,picks});let n=0,room=0,seen=0;
  while(!g.over){assert(n++<4000,'a match that never ends, seed '+m);const u=g.now,w=think(g);if(w)stat.used[w]=(stat.used[w]||0)+1;
    if(!g.over){for(const t of g.units){assert(t.hp>=0&&t.hp<=t.max);assert.equal(t.carry,sum(t.bag,b=>b.value));if(t.hp&&!t.out){assert(t.x>=0&&t.y>=0&&t.x<=W&&t.y<=H,'outside');assert(!g.solid(t.x,t.y),t.name+' in a wall');assert(g.cell(t.x,t.y)!==' ',t.name+' floats');for(const o of g.units)if(o!==t&&o.hp&&!o.out&&o.side!==t.side)assert(dist(o,t)>.35,t.name+' inside '+o.name)}assert(t.left>=-.01)}
      for(const l of g.loot)assert(!g.solid(l.x,l.y)&&g.cell(l.x,l.y)!==' ','loot nobody can reach')}
    if(!w&&!g.over&&g.now===u)g.end()}
  for(const e of g.log){stat.events[e.t]=(stat.events[e.t]||0)+1;if(e.t==='leave'){stat.got[e.n]+=e.got[0]+e.got[1];stat.left[e.n]+=Math.abs(e.got[0]-e.got[1])}if(e.t==='turn'&&g.heroes.some(h=>h.id===e.id))stat.turnsA++}stat.margin=(stat.margin||0)+Math.abs(g.bank[0]-g.bank[1]);let lead=0,flip=0,b=[0,0];for(const e of g.log)if(e.t==='leave'){b[0]+=e.got[0];b[1]+=e.got[1];const l=Math.sign(b[0]-b[1]);if(l&&lead&&l!==lead)flip=1;lead=l||lead}stat.flip=(stat.flip||0)+flip;
  const v=g.winner();stat.win[v<0?2:v]++;stat.gold+=g.bank[0]+g.bank[1];stat.close+=Math.abs(g.bank[0]-g.bank[1])<60;if(v>=0){for(const k of picks[v])stat.hero[k][0]++;for(const p of picks)for(const k of p)stat.hero[k][1]++}
  for(let s=0;s<2;s++)assert.equal(g.bank[s],sum(g.items[s],i=>i.value))};
const add=(a,b)=>{for(const k in b)if(typeof b[k]==='object'){a[k]=a[k]||(Array.isArray(b[k])?[]:{});add(a[k],b[k])}else a[k]=(a[k]||0)+b[k]};
if(PART>=0){for(let m=PART;m<N;m+=PARTS)play(m);process.stdout.write(JSON.stringify(stat));process.exit()}
Promise.all([...Array(PARTS).keys()].map(i=>new Promise((y,n)=>cp.execFile(process.execPath,[__filename,N],{env:{...process.env,PART:i}},(e,o,er)=>e?n(er):y(JSON.parse(o)))))).then(all=>{for(const a of all)add(stat,a);
const per=k=>((stat.events[k]||0)/N).toFixed(1);
console.log(`${N} matches: red ${stat.win[0]}, blue ${stat.win[1]}, level ${stat.win[2]}. Won by ${Math.round(stat.margin/N)} gold on average, by less than 60 in ${Math.round(stat.close/N*100)}%; the lead changed hands in ${Math.round(stat.flip/N*100)}%`);
console.log('gold taken out, room by room:',stat.got.map(v=>Math.round(v/N)).join(' '),' in total',Math.round(stat.gold/N),' apart by',stat.left.map(v=>Math.round(v/N)).join(' '));
console.log('per match: turns',per('turn'),' of them heroes’',(stat.turnsA/N).toFixed(1),' rolls',per('roll'),' heroes down',per('down'),' into the hole',per('gone'),' mimics',per('mimic'),' the dragon wakes',per('wake'),' booms',per('boom'),' chance attacks',per('chance'));
console.log('wins with each hero:',keys.map(k=>k+' '+Math.round(stat.hero[k][0]/stat.hero[k][1]*100)+'%').join('  '));
console.log('what the bot does:',Object.entries(stat.used).sort((a,b)=>b[1]-a[1]).map(([k,v])=>k+' '+(v/N).toFixed(1)).join(', '));
for(const R of ROOMS){assert(R.ground.length===14&&R.things.length===14&&[...R.ground,...R.things].every(r=>r.length===11),R.name+' has a crooked row')}
}).catch(e=>{console.error(String(e));process.exit(1)});
