// The rules, without any drawing: swing, kick, yank, dodge. Whoever touches the street loses.
const R={half:15,floor:2.2,ceil:58,g:24,run:25,line:3.4,kickRange:15,yankRange:34,kickT:.55,dodgeT:.5,cd:{kick:1.5,yank:4,dodge:1.25}};
const rnd=s=>{let a=s|0;return()=>{a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296}};
const len=v=>Math.hypot(v[0],v[1],v[2]),sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
class Game{
  constructor(seed=1){this.seed=seed;this.events=[];this.wins=[0,0];this.reset()}
  reset(){this.r=rnd(this.seed++*7919);this.t=0;this.slow=0;this.stop=0;this.over=0;this.lost=-1;
    this.p=[0,1].map(i=>({i,pos:[i?5:-5,40,i?3:0],vel:[0,2,R.run],side:i?1:-1,rope:null,want:false,steer:0,dive:false,state:'air',t:0,stun:0,hits:0,cd:{kick:1+i*.5,yank:2.5,dodge:0},line:1,shot:null,bot:true,skill:.6,think:.4+i*.3,flip:0,out:false}))}
  say(k,o){this.events.push({k,...o})}
  // a line goes to the front of a building ahead, on the side you steer to, else the other side than last time
  attach(p){const s=p.steer?Math.sign(p.steer):(Math.abs(p.pos[0])>5?-Math.sign(p.pos[0]):-p.side);p.side=s;const z=p.pos[2]+19+this.r()*6;
    const y=Math.min(p.pos[1]+21+this.r()*4,80);let a=[s*R.half,y,z];if(this.city){const h=this.city.hold(s,z,y);a=[s*R.half,Math.max(h.y,p.pos[1]+9),h.z]}p.rope={a,L:len(sub(p.pos,a))+.4,t:0};p.state='swing';p.t=0;this.say('fwip',{i:p.i,at:a})}
  letGo(p,why){if(!p.rope)return;p.last=p.rope.a;p.rope=null;p.lost=0;if(p.state==='swing'){p.state='air';p.t=0;if(!why&&p.vel[1]>2){p.vel[1]+=5.5+clamp((44-p.pos[1])*.26,0,7.5);p.flip=1}}this.say(why||'let',{i:p.i})}
  kick(p){const q=this.p[1-p.i],d=len(sub(q.pos,p.pos));if(p.stun>0||p.cd.kick>0||p.out||p.state==='kick'||p.state==='dodge')return;p.cd.kick=R.cd.kick;this.letGo(p,'let');p.state='kick';p.t=0;p.hit=false;p.far=d>R.kickRange;this.say('wind',{i:p.i})}
  yank(p){if(p.stun>0||p.cd.yank>0||p.out||p.shot||p.state==='kick'||p.state==='dodge')return;p.cd.yank=R.cd.yank;p.shot={t:0,hit:false,to:null};this.say('shoot',{i:p.i})}
  dodge(p){if(p.stun>0||p.cd.dodge>0||p.out||p.state==='kick')return;p.cd.dodge=R.cd.dodge;p.before=p.rope?'swing':'air';p.state='dodge';p.t=0;const s=p.steer||(p.pos[0]>0?-1:1);p.vel[0]+=s*9;p.vel[1]+=3;p.spin=s;this.say('dodge',{i:p.i})}
  hurt(q,by,v,stun){q.hits++;q.safe=1.15;this.letGo(q,'cut');q.shot=null;q.state='hurt';q.t=0;q.stun=stun+.085*Math.min(q.hits,14);q.vel=v;by.cd.kick=Math.min(by.cd.kick,.7)}
  read(q,p){this.slow=.55;q.cd.dodge=0;q.cd.kick=0;q.cd.yank=0;p.state='hurt';p.t=0;p.stun=.5;this.say('read',{i:q.i})} // dodged at the last moment
  think(p,dt){const q=this.p[1-p.i],r=this.r;p.think-=dt;const d=len(sub(q.pos,p.pos));
    if(p.stun<=0){if(!p.rope){p.want=p.vel[1]<(p.pos[1]>36?-11:p.pos[1]>25?-7:p.pos[1]>17?-1:4);p.steer=0}
      else{const past=p.pos[2]>p.rope.a[2]+11&&p.vel[1]>4;if(past||p.pos[1]>50||p.line<.12)p.want=false}}
    if((q.state==='kick'&&q.t>.06&&d<9||q.shot&&!q.shot.hit&&q.shot.t>.1)&&!p.saw){p.saw=1;if(r()<p.skill*.62)this.dodge(p)}if(q.state!=='kick'&&!q.shot)p.saw=0;
    if(p.think<0){p.think=.6+r()*1.5*(1.6-p.skill);if(p.pos[1]>16&&this.t>1.5){if(q.safe)p.think=.2;else if(d<R.kickRange-2&&r()<.5)this.kick(p);else if(d<R.yankRange-4&&q.pos[1]<p.pos[1]+14&&r()<.45)this.yank(p)}}}
  step(dt){ // dt is real time; a hit stops the clock for a moment, a good dodge slows it
    if(this.stop>0){this.stop-=dt;return}if(this.slow>0){this.slow-=dt;dt*=.3}this.t+=dt;if(this.over)this.over+=dt;
    const mid=(this.p[0].pos[2]+this.p[1].pos[2])/2;
    for(const p of this.p){const q=this.p[1-p.i],v=p.vel,x=p.pos;p.t+=dt;p.land=Math.max(0,(p.land||0)-dt);p.flip=Math.max(0,p.flip-dt*1.25);for(const k in p.cd)p.cd[k]=Math.max(0,p.cd[k]-dt);
      if(p.out){v[1]=0;v[0]*=.9;v[2]*=.9;continue}
      if(this.over){p.want=p.rope?!(x[2]>p.rope.a[2]+11&&v[1]>4):v[1]<0&&x[1]<44;p.steer=0}else if(p.bot)this.think(p,dt);
      if(p.stun>0){p.stun-=dt;if(p.stun<=0){p.state='air';p.t=0}}
      p.safe=Math.max(0,(p.safe||0)-dt);const free=p.state==='air'||p.state==='swing';
      if(free&&p.want&&!p.rope&&p.stun<=0&&(p.regrip=(p.regrip||0)-dt)<=0){this.attach(p);p.regrip=.18}
      if(p.rope&&!p.want&&p.state!=='dodge')this.letGo(p);
      if(p.state==='dodge'&&p.t>R.dodgeT){p.state=p.rope?'swing':'air';p.t=0}
      v[1]-=R.g*dt*(p.state==='hurt'?.92:1);if(p.dive&&!p.rope)v[1]-=20*dt;
      if(p.state!=='hurt')v[0]+=(p.steer*34-(x[0]*(p.steer?.6:2.2))-v[0]*1.6)*dt;
      const gap=mid-x[2],aim=R.run+clamp(gap*1.5,-9,14);v[2]+=(aim-v[2])*(p.state==='kick'?0:p.rope?1.1:.9)*dt; // the two never lose each other
      if(p.rope){const o=p.rope;o.t+=dt;p.line=1-o.t/(R.line*clamp(1.12-this.t/160,.5,1));if(p.line<=0){this.letGo(p,'snap');p.regrip=.35}
        else{const past=x[2]>o.a[2];if(!past||x[1]<11)o.L=Math.max(13,o.L-(o.t<.6?4:1)*(x[1]<20?1+(20-x[1])*.35:1)*dt);const e=sub(x,o.a),d=len(e);
          if(d>o.L){const n=e.map(c=>c/d),out=v[0]*n[0]+v[1]*n[1]+v[2]*n[2];for(let k=0;k<3;k++){x[k]-=n[k]*(d-o.L)*.5;if(out>0)v[k]-=n[k]*out*(k?1:.4)}
            const s=len(v);if(s<40){const f=1+dt*(v[1]<0?.5:.4);v[0]*=f;v[1]*=f;v[2]*=f}}}}
      else p.line=1;
      if(p.state==='kick'){const e=sub(q.pos,x),d=len(e),w=.13;if(p.t<w){v[1]=Math.max(v[1],0)}else if(!p.hit){
          if(p.t<w+.3&&!p.far){const sp=44;for(let k=0;k<3;k++){const to=q.vel[k]*.92+e[k]/Math.max(d,.1)*sp*.75;v[k]+=(to-v[k])*Math.min(1,dt*16)}}
          if(d<1.75&&!q.safe){if(q.state==='dodge'){p.hit=true;if(q.t<.3)this.read(q,p);else this.say('whiff',{i:p.i})}else{p.hit=true;const s=Math.sign(e[0]||1);this.hurt(q,p,[s*7+v[0]*.2,-5,R.run+3],.3);v[0]=-s*5;v[1]=14;v[2]=R.run-2;this.stop=.1;this.say('hit',{i:q.i,by:p.i,at:q.pos.slice()});p.state='air';p.t=0;p.flip=1;p.land=.2;p.to=e.slice()}}}
        if(p.state==='kick'&&p.t>w+R.kickT){p.state='air';p.t=0;if(!p.hit)this.say('whiff',{i:p.i})}}
      if(p.shot){const s=p.shot;s.t+=dt;if(!s.hit&&s.t>.2){const d=len(sub(q.pos,x));if(d>R.yankRange||q.out||q.safe)s.t=Math.max(s.t,.5);else if(q.state==='dodge'){this.read(q,p);p.shot=null;s.t=9}
            else{s.hit=true;const e=sub(x,q.pos),d=Math.max(1,len(e));this.hurt(q,p,[e[0]/d*13,-7,R.run+e[2]/d*9],.22);v[1]=Math.max(v[1],0)+11;this.stop=.05;this.say('yank',{i:q.i,by:p.i,at:q.pos.slice()})}}
        if(s.t>.62)p.shot=null}
      for(let k=0;k<3;k++)x[k]+=v[k]*dt;
      const w=R.half-1.1;if(Math.abs(x[0])>w){x[0]=Math.sign(x[0])*w;if(v[0]*x[0]>0){if(Math.abs(v[0])>5)this.say('wall',{i:p.i,at:x.slice()});v[0]*=-.7}}
      if(x[1]>R.ceil&&v[1]>0)v[1]*=1-4*dt;
      if(x[1]<R.floor){x[1]=R.floor;if(!this.over){p.out=true;p.state='out';p.t=0;this.letGo(p,'cut');this.lost=p.i;this.over=.001;this.wins[1-p.i]++;this.say('fall',{i:p.i,at:x.slice()})}else{v[1]=18}}
    }}
}
if(typeof module!=='undefined')module.exports={Game,R};
