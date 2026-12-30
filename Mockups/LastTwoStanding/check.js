// node check.js [matches]    bots fight each other with every kit: does each match end, is it fair, does anyone get stuck or leave the map?
const fs=require('fs'),vm=require('vm'),path=require('path');
vm.runInThisContext(['map','sim','bot'].map(f=>fs.readFileSync(path.join(__dirname,f+'.js'),'utf8')).join('\n')+'\n;globalThis.X={Game,Bot,NAV,GUNS,GADGETS,inside,HALF}');
const{Game,Bot,NAV,GUNS,GADGETS,inside,HALF}=X,A=['ar','smg','sniper'],B=['pistol','shotgun','crossbow'],K=Object.keys(GADGETS),M=+(process.argv[2]||18),won=[0,0],did={},len=[];let open=0,stuck=0,out=0,pinned=0,n=0;
const up=NAV.all.filter(a=>a.y>2.9),lost=up.filter(a=>!NAV.path({x:-2,y:0,z:27},a).length).length;
for(let m=0;m<M;m++){const kit=i=>({guns:[A[(m+i)%3],B[((m/3|0)+i)%3]],gadgets:[K[(m+i*2)%6],K[(m+i*2+1+m%4)%6]]}),g=new Game([kit(0),kit(1)],m+1);let s=m*77;const r=()=>(s=(s*16807+11)%2147483647)/2147483647,b=[0,1].map(i=>new Bot(i,['easy','normal','hard'][m%3],r));
  for(let k=0;g.winner===null&&k<72000;k++){g.tick(1/120,b.map(x=>x.control(g,1/120)));for(const e of g.events.splice(0)){did[e.type]=(did[e.type]||0)+1;if(e.type==='round')b.forEach(x=>x.reset());if(e.type==='end')len.push(g.time);if(e.type==='shot'&&e.loud)b[1-e.i].hear(e.p)}
    for(const p of g.p){n++;if(p.supp>.35)pinned++;if(p.dead)continue;if(!(Math.abs(p.x)<=HALF.x&&Math.abs(p.z)<=HALF.z&&p.y>-1))out++;if(!/vault|mantle|climb/.test(p.act?.k)&&inside(p.x,p.y+.02,p.z,.6,.3)>=0)stuck++}}
  g.winner===null?open++:won[g.winner]++}
len.sort((a,b)=>a-b);console.log('won',won,'rounds of',len[0].toFixed(0),'to',len[len.length-1].toFixed(0),'s, half under',len[len.length/2|0].toFixed(1),'s, pinned down',Math.round(100*pinned/n)+'% of the time\n',did);
const bad={'unfinished matches':open,'stuck in a wall':stuck,'off the map':out,'places upstairs nobody can reach':lost},f=Object.entries(bad).filter(e=>e[1]);console.log(f.length?'WRONG: '+f.map(e=>e.join(' ')).join(', '):'all fine');process.exitCode=f.length?1:0;
