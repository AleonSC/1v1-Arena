// node check.js   two computer players, many matches: is it fair, does anyone get stuck, can everything be reached?
const{Game,Bot,HALF,grid,RULES}=require('./game.js');
const g0=new Game(1),m=grid(g0);let free=0,seen=new Set(),b=new Bot(0,'hard',Math.random);b.map=m;
for(let j=0;j<m.H;j++)for(let i=0;i<m.W;i++)if(m.h[j*m.W+i]>=0){free++;if(b.route(g0.p[0],i+.5-HALF[0],j+.5-HALF[1]).length||(Math.hypot(i+.5-HALF[0]-g0.p[0].x,j+.5-HALF[1]-g0.p[0].z)<1.5))seen.add(j*m.W+i)}
console.log('squares',free,'reached',seen.size);
if(process.argv[2]==='map')for(let j=0;j<m.H;j++)console.log([...Array(m.W)].map((_,i)=>{const h=m.h[j*m.W+i];return h<0?'##':h<.05?' .':(' '+(h*10|0)).slice(-2)}).join(''));
for(const[a,c]of[['normal','normal'],['easy','normal'],['normal','hard'],['hard','hard']]){let w=[0,0,0],s=[0,0],tw=0,acc=[0,0],still=0,deck=0,ticks=0,N=24,ex=0,buried=0;
  for(let n=0;n<N;n++){const g=new Game(n+1),B=[new Bot(0,a,g.rand),new Bot(1,c,g.rand)],old=[[0,0],[0,0]];let k=0;
    while(g.over===null&&k++<120*200){g.step(1/120,[B[0].control(g,1/120),B[1].control(g,1/120)]);g.events=[];if(k%600===0)for(const p of g.p){ticks++;if(Math.hypot(p.x-old[p.i][0],p.z-old[p.i][1])<.5)still++;old[p.i]=[p.x,p.z];if(p.y>1.2)deck++;if(!(p.x*p.x<900))throw'lost'}}
    if(g.last)ex++;w[g.over]++;for(const i of[0,1]){s[i]+=g.p[i].score;tw+=g.p[i].towers;acc[i]+=g.p[i].landed/Math.max(1,g.p[i].fired)}}
  console.log(a,'v',c,'wins',w.slice(0,2).join('-'),'points a match',s.map(x=>(x/N).toFixed(1)).join('-'),'towers',(tw/N).toFixed(1),'landed',acc.map(x=>(x/N*100|0)+'%').join(' '),'standing still',(still/ticks*100).toFixed(0)+'%','on the deck',(deck/ticks*100).toFixed(0)+'%','extra time',ex)}
