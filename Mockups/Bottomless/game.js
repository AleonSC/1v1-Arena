// The rules, without a picture. Two of you fall side by side; the walls come up to meet you.
// Depth grows as you fall. x,y is where you are in the tube, 0,0 in the middle.
const RULES={hearts:3,size:.85,push:17,safe:1.7,startSpeed:27,endSpeed:74,deepAt:2600,firstWall:95};
const hard=d=>1-Math.exp(-d/RULES.deepAt);           // 0 at the top, towards 1 the deeper you are
const speedAt=d=>RULES.startSpeed+(RULES.endSpeed-RULES.startSpeed)*hard(d);
class Game{
  constructor(look,depth=0,seed=7){this.look=look;this.seed=seed;this.reset(depth)}
  rnd(){this.seed=(this.seed*16807)%2147483647;return this.seed/2147483647}
  reset(depth=0){
    this.d=depth;this.t=0;this.walls=[];this.count=0;this.next=depth+RULES.firstWall;this.over=0;this.won=-1;this.events=[];
    this.p=[0,1].map(i=>({x:i?3:-3,y:i?1:-1,vx:0,vy:0,hearts:RULES.hearts,safe:0,spin:0,out:0,aim:[0,0],think:0,bot:true}));
    this.fill()}
  setLook(l){this.look=l;const at=this.d+45;for(const w of this.walls)if(w.d>at)this.dress(w)}
  dress(w){ // gives a wall its shape: gentle at the top, quicker further down
    const ks=this.look.kinds,k=hard(w.d),r=()=>this.rnd(),n=w.n;
    const known=Math.min(ks.length,2+Math.floor(n/2));let kd;do{kd=ks[Math.floor(r()*known)]}while(known>2&&kd===this.last);this.last=kd;
    if(n<ks.length&&n>=0&&w.first)kd=ks[n];
    const dir=r()<.5?-1:1,sp=(.45+1.15*k)*(.8+.4*r())*dir;
    const A={fan:()=>[k<.25?2:3,sp*.75],iris:()=>[3+Math.floor(r()*4),sp*.9],doors:()=>[4.6,sp*1.15],morph:()=>[5,sp*.95],bars:()=>[7.6,sp*1.15],
      hand:()=>[8.6,sp*1.25],teeth:()=>[9+Math.floor(r()*3),sp],half:()=>[.9,sp*.8],keyhole:()=>[.6,sp*.95],cross:()=>[0,sp*.62]}[kd]();
    Object.assign(w,{name:kd,kind:KINDS[kd],a:A[0],b:A[1],c:r()*6.28})}
  fill(){while(this.next<this.d+300){const w={d:this.next,n:this.count,id:this.count++,holes:[],first:this.count<=6};this.dress(w);this.walls.push(w);
      this.next+=speedAt(this.next)*(1.95-.75*hard(this.next))}
    while(this.walls.length&&this.walls[0].d<this.d-25)this.walls.shift()}
  solid(w,x,y,t){let v=shape(w.kind,x,y,w.a,w.b,w.c,t);for(const h of w.holes)v=Math.max(v,2-Math.hypot(x-h[0],y-h[1]));return v}
  think(p,i,dt){ // looks at the next wall, works out what it will look like on arrival, and heads for the nearest gap
    p.think-=dt;if(p.think>0)return;p.think=.12;
    const v=speedAt(this.d),w=this.walls.find(w=>w.d>this.d-1);if(!w)return;
    const eta=(w.d-this.d)/v,T=(this.look.thick/2+.5)/v,q=this.p[1-i];let best=-1e9,bx=p.x,by=p.y;
    for(let k=0;k<150;k++){const r=9*Math.sqrt((k+.5)/150),a=k*2.39996,x=k?r*Math.cos(a):p.x,y=k?r*Math.sin(a):p.y;
      const cl=Math.min(this.solid(w,x,y,this.t+eta-T),this.solid(w,x,y,this.t+eta),this.solid(w,x,y,this.t+eta+T),9.6-Math.hypot(x,y));
      const go=Math.hypot(x-p.x,y-p.y),late=Math.max(0,go-RULES.push*.8*Math.max(eta,.02));
      const s=Math.min(cl,2)*5-go*.22-late*4-(q.out?0:Math.max(0,2.2-Math.hypot(x-q.x,y-q.y))*1.2);
      if(s>best){best=s;bx=x;by=y}}
    const slip=p.sloppy||0;if(w!==p.saw){p.saw=w;p.off=this.rnd()<slip*(.5+hard(this.d))?[(this.rnd()-.5)*7,(this.rnd()-.5)*7]:[0,0]}
    p.aim=[bx+p.off[0],by+p.off[1]]}
  step(dt){
    this.t+=dt;if(this.over){this.over+=dt}
    const v=speedAt(this.d)*(this.over?Math.max(.35,1-this.over*.5):1);this.d+=v*dt;this.fill();
    this.p.forEach((p,i)=>{
      if(p.out){p.out+=dt;p.spin+=dt*7;return}
      p.safe=Math.max(0,p.safe-dt);
      let ax=0,ay=0;
      if(p.bot)this.think(p,i,dt);
      if(p.bot||p.point){const dx=p.aim[0]-p.x,dy=p.aim[1]-p.y;ax=dx*7;ay=dy*7}
      else{ax=p.stick[0]*RULES.push;ay=p.stick[1]*RULES.push}
      const m=Math.hypot(ax,ay);if(m>RULES.push){ax*=RULES.push/m;ay*=RULES.push/m}
      const e=1-Math.exp(-dt*9);p.vx+=(ax-p.vx)*e;p.vy+=(ay-p.vy)*e;p.x+=p.vx*dt;p.y+=p.vy*dt;
      const r=Math.hypot(p.x,p.y);if(r>9){p.x*=9/r;p.y*=9/r}
      if(p.safe>0)p.spin+=dt*9*Math.max(0,p.safe-.7);else p.spin*=Math.exp(-dt*6);
      if(this.over)return;
      for(const w of this.walls){if(Math.abs(w.d-this.d)>this.look.thick/2+.25)continue;
        if(p.safe<=0&&this.solid(w,p.x,p.y,this.t)<RULES.size*.55){
          p.hearts--;p.safe=RULES.safe;p.spin=0;w.holes.push([p.x,p.y,i]);this.events.push({hit:i,x:p.x,y:p.y});
          if(p.hearts<=0){p.out=.001;this.over=.001;this.won=1-i;break}}}
    });
    const[a,b]=this.p;if(!a.out&&!b.out){const dx=b.x-a.x,dy=b.y-a.y,l=Math.hypot(dx,dy)||.01;if(l<2){const k=(2-l)*.5,nx=dx/l,ny=dy/l;
      a.x-=nx*k;a.y-=ny*k;b.x+=nx*k;b.y+=ny*k;const rv=(b.vx-a.vx)*nx+(b.vy-a.vy)*ny;if(rv<0){const j=rv*.95;a.vx+=nx*j;a.vy+=ny*j;b.vx-=nx*j;b.vy-=ny*j;if(rv<-6)this.events.push({bump:1})}}}
  }
}
