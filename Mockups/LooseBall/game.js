// The rules, with nothing drawn. Pitch in units, x to the right, y towards the viewer, 0,0 on the centre spot.
const RULES={w:42,h:23.5,ball:1.5,boot:1.5,man:1.7,turn:20,turns:6,speed:17,dash:42,dashFor:.17,dashEvery:1.1,range:9.5,wind:.66,lunge:36,lungeFor:.3,down:.95,punt:62,stun:.6,grace:1.25};
class Game{
  constructor(seed=7){this.seed=seed;this.t=0;this.reset()}
  rnd(){let t=this.seed=this.seed+0x6D2B79F5|0;t=Math.imul(t^t>>>15,1|t);t^=t+Math.imul(t^t>>>7,61|t);return((t^t>>>14)>>>0)/4294967296}
  reset(human=false){this.human=human;this.turn=0;this.kicks=[0,0];this.best=[0,0];this.setup()}
  get who(){return this.turn%2}
  get mine(){return this.human&&this.who===0}
  setup(){
    this.phase='ready';this.pt=0;this.clock=RULES.turn;this.streak=0;this.marks=[];this.trail=[];
    this.ball={x:0,y:0,vx:0,vy:0,dash:0,cool:0,grace:0,stun:0,roll:0,fear:0,lx:1,ly:0};
    this.think={t:0,x:0,y:0,lazy:0};
    const spots=[[-31,0],[-19,-13],[-19,13],[-9,-5],[-11,17]];
    this.men=[];
    for(let k=0;k<2;k++)for(const[i,[x,y]]of spots.entries()){
      const s=k?-1:1,m={team:k,id:k*5+i,hx:x*s,hy:y*s,x:x*s,y:y*s,vx:0,vy:0,face:k?Math.PI:0,state:'run',st:0,cool:.8+this.rnd()*1.6,step:this.rnd()*6,dx:s,dy:0,foot:1,want:0};this.men.push(m)}
  }
  // ix, iy: where the player pushes, -1 to 1; dash: pressed this step
  step(dt,ix=0,iy=0,dash=false){
    this.t+=dt;this.pt+=dt;
    for(const m of this.marks)m.age+=dt;this.marks=this.marks.filter(m=>m.age<4);
    if(this.phase==='ready'){if(this.pt>2.1){this.phase='live';this.pt=0}this.idle(dt);return}
    if(this.phase==='over'){if(this.pt>2.2){if(++this.turn>=RULES.turns){this.turn=RULES.turns-1;this.phase='done';this.pt=0}else this.setup()}return}
    if(this.phase==='done'){if(!this.human&&this.pt>6)this.reset();return}
    if(!this.mine)[ix,iy,dash]=this.bot(dt);
    this.moveBall(dt,ix,iy,dash);this.moveMen(dt);
    this.clock-=dt;this.streak+=dt;this.best[this.who]=Math.max(this.best[this.who],this.streak);
    if(this.clock<=0){this.clock=0;this.phase='over';this.pt=0}
  }
  idle(dt){for(const m of this.men)m.step+=dt*2}
  moveBall(dt,ix,iy,dash){
    const b=this.ball,R=RULES;let l=Math.hypot(ix,iy);if(l>1){ix/=l;iy/=l}
    if(l>.2){b.lx=ix;b.ly=iy}
    b.cool=Math.max(0,b.cool-dt);b.grace=Math.max(0,b.grace-dt);
    if(b.stun>0){b.stun-=dt;const k=Math.exp(-2.4*dt);b.vx*=k;b.vy*=k}
    else if(b.dash>0){b.dash-=dt}
    else{
      const k=1-Math.exp(-(l>.1?9:5)*dt);b.vx+=(ix*R.speed-b.vx)*k;b.vy+=(iy*R.speed-b.vy)*k;
      if(dash&&b.cool<=0){const n=Math.hypot(b.lx,b.ly)||1;b.vx=b.lx/n*R.dash;b.vy=b.ly/n*R.dash;b.dash=R.dashFor;b.cool=R.dashEvery;this.marks.push({kind:'dash',x:b.x,y:b.y,dx:b.lx/n,dy:b.ly/n,age:0})}}
    b.x+=b.vx*dt;b.y+=b.vy*dt;b.roll+=Math.hypot(b.vx,b.vy)*dt/R.ball;
    const X=R.w-R.ball,Y=R.h-R.ball;
    if(Math.abs(b.x)>X){b.x=Math.sign(b.x)*X;b.vx*=-.65}if(Math.abs(b.y)>Y){b.y=Math.sign(b.y)*Y;b.vy*=-.65}
    const last=this.trail.at(-1);if(!last||Math.hypot(last.x-b.x,last.y-b.y)>1.1)this.trail.push({x:b.x,y:b.y,hot:b.stun>0,t:this.t});
    this.trail=this.trail.filter(p=>this.t-p.t<1.5);
    b.fear=Math.max(0,b.fear-dt*2);for(const m of this.men)if((m.state==='wind'||m.state==='kick')&&Math.hypot(m.x-b.x,m.y-b.y)<13)b.fear=1;
  }
  moveMen(dt){
    const b=this.ball,R=RULES,{w,h,ball}=R,late=1-this.clock/R.turn;
    const near=[...this.men].sort((p,q)=>Math.hypot(p.x-b.x,p.y-b.y)-Math.hypot(q.x-b.x,q.y-b.y)),chase=2+Math.round(late*3);
    let busy=this.men.filter(m=>m.state==='wind'||m.state==='kick').length;
    for(const m of this.men){
      m.st+=dt;m.cool-=dt;const dx=b.x-m.x,dy=b.y-m.y,d=Math.hypot(dx,dy)||1;
      if(m.state==='run'){
        let tx,ty,v;
        if(near.indexOf(m)<chase){const a=m.id*2.4;tx=b.x+b.vx*.35+Math.cos(a)*3;ty=b.y+b.vy*.35+Math.sin(a)*3;v=9.5+late*3}
        else{tx=m.hx*.8+b.x*.35;ty=m.hy*.8+b.y*.3;v=6.5}
        let ax=tx-m.x,ay=ty-m.y;const n=Math.hypot(ax,ay)||1;v*=Math.min(1,n/2);ax=ax/n*v;ay=ay/n*v;
        for(const o of this.men)if(o!==m){const ox=m.x-o.x,oy=m.y-o.y,q=Math.hypot(ox,oy)||1;if(q<6){ax+=ox/q*(6-q)*3;ay+=oy/q*(6-q)*3}}
        const k=1-Math.exp(-6*dt);m.vx+=(ax-m.vx)*k;m.vy+=(ay-m.vy)*k;
        if(d<16)m.face=turnTo(m.face,Math.atan2(dy,dx),dt*8);else if(Math.hypot(m.vx,m.vy)>1)m.face=turnTo(m.face,Math.atan2(m.vy,m.vx),dt*8);
        if(d<R.range&&m.cool<=0&&b.grace<=0&&busy<3){m.state='wind';m.st=0;m.wind=R.wind-late*.14;m.foot=this.rnd()<.5?1:-1;busy++}
      }else if(m.state==='wind'){
        m.vx*=Math.exp(-9*dt);m.vy*=Math.exp(-9*dt);
        if(m.st<m.wind*.55){const q=.22,ex=b.x+b.vx*q-m.x,ey=b.y+b.vy*q-m.y,n=Math.hypot(ex,ey)||1;m.dx=ex/n;m.dy=ey/n;m.face=turnTo(m.face,Math.atan2(ey,ex),dt*14)}
        else m.face=Math.atan2(m.dy,m.dx);
        if(m.st>=m.wind){m.state='kick';m.st=0;m.vx=m.dx*R.lunge;m.vy=m.dy*R.lunge}
      }else if(m.state==='kick'){
        const fx=m.x+m.dx*1.6,fy=m.y+m.dy*1.6;
        if(b.grace<=0&&Math.hypot(fx-b.x,fy-b.y)<R.ball+R.boot){
          this.kicks[this.who]++;this.streak=0;b.grace=R.grace;b.stun=R.stun;b.dash=0;b.vx=m.dx*R.punt;b.vy=m.dy*R.punt;
          this.marks.push({kind:'kick',x:b.x,y:b.y,dx:m.dx,dy:m.dy,n:Math.floor(this.rnd()*4),age:0});
          m.state='run';m.cool=1.6;m.st=0;m.hit=this.t;m.vx*=.2;m.vy*=.2;
        }else if(m.st>=R.lungeFor){m.state='down';m.st=0;this.marks.push({kind:'miss',x:m.x,y:m.y,dx:m.dx,dy:m.dy,age:0})}
      }else{m.vx*=Math.exp(-7*dt);m.vy*=Math.exp(-7*dt);if(m.st>R.down){m.state='run';m.st=0;m.cool=.7+this.rnd()*1.1}}
      m.x+=m.vx*dt;m.y+=m.vy*dt;m.step+=Math.hypot(m.vx,m.vy)*dt*.62;
      m.x=Math.max(-R.w+1,Math.min(R.w-1,m.x));m.y=Math.max(-R.h+1,Math.min(R.h-1,m.y));
      if(m.state==='run'||m.state==='wind'){const q=R.ball+R.man*.7;if(d<q&&b.stun<=0){b.x+=dx/d*(q-d);b.y+=dy/d*(q-d)}}
    }
    b.x=Math.max(ball-w,Math.min(w-ball,b.x));b.y=Math.max(ball-h,Math.min(h-ball,b.y));
  }
  // plays the ball for the rival, and for both before anyone presses Play. Its attention lapses now and then.
  bot(dt){
    const T=this.think,b=this.ball;T.t-=dt;T.lazy-=dt;if(T.lazy<-2.6)T.lazy=.5+this.rnd()*.5;
    let dash=false;
    if(T.t<=0){T.t=.1;
      let best=-1e9;
      for(let i=0;i<17;i++){
        const a=i/16*Math.PI*2,x=i<16?Math.cos(a):0,y=i<16?Math.sin(a):0,px=b.x+x*6,py=b.y+y*6;let s=x*T.x*.8+y*T.y*.8;
        s-=Math.max(0,Math.abs(px)-32)*.8+Math.max(0,Math.abs(py)-15)*.9+Math.hypot(px,py)*.03;
        for(const m of this.men){
          const d=Math.hypot(px-m.x-m.vx*.3,py-m.y-m.vy*.3);s-=Math.max(0,11-d)*.55;
          if(T.lazy<0&&(m.state==='wind'||m.state==='kick')){const rx=px-m.x,ry=py-m.y,al=rx*m.dx+ry*m.dy,off=Math.abs(rx*m.dy-ry*m.dx);if(al>-2&&al<15)s-=Math.max(0,5.5-off)*2.4}}
        if(s>best){best=s;T.nx=x;T.ny=y}}
      T.x=T.nx;T.y=T.ny;
      if(T.lazy<0)for(const m of this.men)if(m.state==='wind'&&m.st>m.wind*.6){const rx=b.x-m.x,ry=b.y-m.y,al=rx*m.dx+ry*m.dy,off=Math.abs(rx*m.dy-ry*m.dx);if(al>0&&al<12&&off<3)dash=true}}
    return[T.x,T.y,dash]
  }
  skip(){const p=this.turn;for(let i=0;i<9000&&this.turn===p&&this.phase!=='done';i++)this.step(1/60)}
  winner(){const[a,b]=this.kicks;return a!==b?(a<b?0:1):this.best[0]===this.best[1]?-1:this.best[0]>this.best[1]?0:1}
  // the words every look writes in its own hand
  words(){
    const n=['You','Rival'],w=this.who;let say='';
    if(this.phase==='ready')say=w?"Rival's the ball":"You're the ball";
    if(this.phase==='over')say='Time!';
    if(this.phase==='done'){const v=this.winner();say=v<0?'Dead level':v?'Rival wins':'You win'}
    return{names:n,say,clock:Math.ceil(this.clock),turn:`Turn ${this.turn+1} of ${RULES.turns}`,run:`Untouched ${this.streak.toFixed(1)} s`}
  }
}
function turnTo(a,b,k){let d=(b-a)%(Math.PI*2);if(d>Math.PI)d-=Math.PI*2;if(d<-Math.PI)d+=Math.PI*2;return a+Math.max(-k,Math.min(k,d))}
if(typeof module!=='undefined')module.exports={Game,RULES};
