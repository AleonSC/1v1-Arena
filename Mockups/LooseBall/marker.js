// Look 1: dry-erase marker on a whiteboard. Everything that moves is redrawn as marker strokes several times a second.
class Marker{
  constructor(cv){this.cv=cv;this.c=cv.getContext('2d');this.ink=document.createElement('canvas');this.i=this.ink.getContext('2d');this.board=document.createElement('canvas');this.b=this.board.getContext('2d');this.smear=document.createElement('canvas');this.sm=this.smear.getContext('2d');
    this.col=['#1257c9','#d3202b'];this.team=['#1d2023','#0b8a47'];this.warn='#f07800';this.font='"Covered By Your Grace","Comic Sans MS",cursive'}
  resize(w,h,dpr){
    for(const c of[this.cv,this.ink,this.board,this.smear]){c.width=w*dpr;c.height=h*dpr}
    this.w=w;this.h=h;this.dpr=dpr;for(const c of[this.c,this.i,this.b,this.sm])c.setTransform(dpr,0,0,dpr,0,0);
    const f=this.f=Math.max(9,Math.min(w,h)*.022),top=Math.max(54,h*.135),bot=f*3;
    this.s=Math.min((w-f*2-16)/(RULES.w*2+3),(h-f-top-bot)/(RULES.h*2+2));
    this.cx=w/2;this.cy=f+top+(h-f-top-bot)/2;this.top=top;this.grain();this.paintBoard()}
  X(x){return this.cx+x*this.s}Y(y){return this.cy+y*this.s}
  ballAt(g){return[this.X(g.ball.x),this.Y(g.ball.y)]}
  // where a dry tip skips: bitten out of the ink afterwards
  grain(){
    const n=512,g=document.createElement('canvas');g.width=g.height=n;const c=g.getContext('2d'),r=rng(5);
    for(let i=0;i<5200;i++){const x=r()*n,y=r()*n,l=2+r()*13;c.strokeStyle=`rgba(0,0,0,${.12+r()*.5})`;c.lineWidth=.4+r()*1.1;c.beginPath();c.moveTo(x,y);c.lineTo(x+l,y-l*.45+r()*2);c.stroke()}
    this.dry=this.i.createPattern(g,'repeat')}
  bite(c,cv,a=.75){c.save();c.setTransform(1,0,0,1,0,0);c.globalCompositeOperation='destination-out';c.globalAlpha=a;c.fillStyle=this.dry;c.fillRect(0,0,cv.width,cv.height);c.restore()}
  // one stroke: a wet middle, a darker rim where ink pools, and a blot where the pen stops
  stroke(c,pts,col,w,seed=1,wob=.5){
    const r=rng(seed*7919+pts.length),q=pts.map(([x,y])=>[x+(r()-.5)*wob*w,y+(r()-.5)*wob*w]);
    const path=(o)=>{c.beginPath();q.forEach(([x,y],i)=>{const a=q[Math.max(0,i-1)],b=q[Math.min(q.length-1,i+1)],n=Math.hypot(b[0]-a[0],b[1]-a[1])||1,X=x-(b[1]-a[1])/n*o,Y=y+(b[0]-a[0])/n*o;
      if(!i)c.moveTo(X,Y);else if(i<q.length-1){const z=q[i+1];c.quadraticCurveTo(X,Y,(X+z[0])/2,(Y+z[1])/2)}else c.lineTo(X,Y)});c.stroke()};
    c.lineCap=c.lineJoin='round';c.strokeStyle=c.fillStyle=col;
    c.globalAlpha=.7;c.lineWidth=w;path(0);c.globalAlpha=.42;c.lineWidth=w*.28;path(w*.34);path(-w*.34);
    const e=q.at(-1);c.globalAlpha=.35;c.beginPath();c.arc(e[0],e[1],w*.52,0,7);c.fill();c.globalAlpha=1}
  line(c,x,y,X,Y,col,w,seed){const n=Math.max(2,Math.ceil(Math.hypot(X-x,Y-y)/60)),p=[];for(let i=0;i<=n;i++)p.push([x+(X-x)*i/n,y+(Y-y)*i/n]);this.stroke(c,p,col,w,seed,.55)}
  ring(c,x,y,r,col,w,seed,ry=r,a0=-1.2,len=6.6){const p=[];for(let i=0;i<=18;i++){const a=a0+i/18*len,k=1+(i/18-.5)*.05;p.push([x+Math.cos(a)*r*k,y+Math.sin(a)*ry*k])}this.stroke(c,p,col,w,seed,.35)}
  hatch(c,x,y,r,col,w,seed,gap=w*1.25){const p=[];let f=1;for(let o=-r;o<=r;o+=gap){const h=Math.sqrt(Math.max(0,r*r-o*o));p.push([x+o*.8+h*.6*f,y+o*.6-h*.8*f]);f=-f;p.push([x+o*.8+h*.6*f,y+o*.6-h*.8*f])}if(p.length>1)this.stroke(c,p,col,w,seed,.3)}
  text(c,s,x,y,size,col,align='left',rot=0,k=1){c.save();c.translate(x,y);c.rotate(rot);c.font=`${size}px ${this.font}`;c.textAlign=align;c.textBaseline='alphabetic';c.fillStyle=c.strokeStyle=col;c.lineJoin='round';c.lineWidth=size*.045;c.globalAlpha=.82*k;c.fillText(s,0,0);c.globalAlpha=.55*k;c.strokeText(s,0,0);c.restore()}
  wipe(c,x,y,X,Y,w,a){c.save();c.lineCap='butt';const r=rng(x*3+y);for(let i=0;i<26;i++){const o=(r()-.5)*w,n=Math.hypot(X-x,Y-y)||1,ox=-(Y-y)/n*o,oy=(X-x)/n*o;c.strokeStyle=`rgba(${['70,90,120','60,110,90','120,70,80'][i%3]},${a*(.3+r())})`;c.lineWidth=w/12*(.4+r());c.beginPath();c.moveTo(x+ox,y+oy);c.quadraticCurveTo((x+X)/2+ox,(y+Y)/2+oy-w*.25,X+ox,Y+oy);c.stroke()}c.restore()}
  paintBoard(){
    const c=this.b,{w,h,f,s}=this,g=c.createLinearGradient(0,0,w*.7,h);g.addColorStop(0,'#fdfefe');g.addColorStop(.55,'#f1f4f5');g.addColorStop(1,'#e2e7ea');c.fillStyle=g;c.fillRect(0,0,w,h);
    // years of bad wiping
    const r=rng(12);for(let i=0;i<9;i++){const x=r()*w,y=r()*h,l=w*(.14+r()*.22);this.wipe(c,x,y,x+l,y+(r()-.5)*h*.25,h*.09,.016)}
    this.text(c,'corners: Dave stays back',w*.63,h*.86,s*4,'#1257c9','left',-.03,.1);this.text(c,'bibs!!',w*.17,h*.56,s*6,'#d3202b','left',-.12,.09);
    const L=document.createElement('canvas');L.width=this.board.width;L.height=this.board.height;const l=L.getContext('2d');l.setTransform(this.dpr,0,0,this.dpr,0,0);
    const{w:W,h:H}=RULES,k='#0f7fb8',t=Math.max(1.6,s*.42),X=x=>this.X(x),Y=y=>this.Y(y);let n=1;
    this.line(l,X(-W),Y(-H-.4),X(W+.8),Y(-H),k,t,n++);this.line(l,X(W),Y(-H-.6),X(W),Y(H+.5),k,t,n++);this.line(l,X(W+.5),Y(H),X(-W-.7),Y(H),k,t,n++);this.line(l,X(-W),Y(H+.4),X(-W),Y(-H-.2),k,t,n++);
    this.line(l,X(0),Y(-H),X(.2),Y(H),k,t,n++);this.ring(l,X(0),Y(0),6.6*s,k,t,n++);this.hatch(l,X(0),Y(0),.55*s,k,t*.8,n++);
    for(const q of[-1,1]){for(const[d,e]of[[12,12.5],[4.8,6.4]]){this.stroke(l,[[X(q*W),Y(-e)],[X(q*(W-d)),Y(-e)]],k,t,n++);this.stroke(l,[[X(q*(W-d)),Y(-e)],[X(q*(W-d)),Y(0)],[X(q*(W-d)),Y(e)]],k,t,n++);this.stroke(l,[[X(q*(W-d)),Y(e)],[X(q*W),Y(e)]],k,t,n++)}
      this.ring(l,X(q*(W-12)),Y(0),4*s,k,t,n++,4*s,q>0?Math.PI/2:-Math.PI/2,Math.PI);this.hatch(l,X(q*(W-8.6)),Y(0),.4*s,k,t*.7,n++);
      for(const e of[-1,1])this.ring(l,X(q*W),Y(e*H),2*s,k,t,n++,2*s,q>0?(e>0?Math.PI:Math.PI/2):(e>0?-Math.PI/2:0),Math.PI/2)}
    this.bite(l,L,.8);c.save();c.setTransform(1,0,0,1,0,0);c.globalCompositeOperation='multiply';c.globalAlpha=.8;c.drawImage(L,0,0);c.restore();
    // window light on the gloss
    c.save();c.globalAlpha=.5;for(const[a,b]of[[.08,.17],[.185,.215]]){const q=c.createLinearGradient(0,0,0,h);q.addColorStop(0,'rgba(255,255,255,.95)');q.addColorStop(.7,'rgba(255,255,255,0)');c.fillStyle=q;c.beginPath();c.moveTo(w*a+h*.35,0);c.lineTo(w*b+h*.35,0);c.lineTo(w*b-h*.2,h);c.lineTo(w*a-h*.2,h);c.fill()}c.restore();
    this.frame(c)}
  frame(c){
    const{w,h,f}=this,al=(x,y,X,Y,v)=>{const g=v?c.createLinearGradient(x,0,X,0):c.createLinearGradient(0,y,0,Y);g.addColorStop(0,'#eef0f1');g.addColorStop(.18,'#b9bfc3');g.addColorStop(.6,'#d5d9db');g.addColorStop(1,'#858c91');c.fillStyle=g;c.fillRect(x,y,X-x,Y-y)};
    c.fillStyle='rgba(40,50,60,.16)';c.fillRect(f,f,w-2*f,f*.35);c.fillRect(f,f,f*.25,h);
    al(0,0,w,f);al(0,0,f,h,1);al(w-f,0,w,h,1);
    c.fillStyle='#4d555b';for(const x of[0,w-f*2.1]){c.beginPath();c.roundRect(x,0,f*2.1,f*2.1,x?[0,0,0,f]:[0,0,f,0]);c.fill()}
    const y=h-f*1.5;c.fillStyle='rgba(30,40,50,.22)';c.fillRect(f,y-f*.5,w-2*f,f*.5);al(0,y,w,h);
    // the tray's markers
    const m=(x,col)=>{const L=f*6.4,t=f*.86,Y=y-t*.62;c.fillStyle='rgba(20,30,40,.25)';c.beginPath();c.roundRect(x+3,Y+t*.6,L,t*.6,t/2);c.fill();
      let g=c.createLinearGradient(0,Y,0,Y+t);g.addColorStop(0,'#fff');g.addColorStop(.5,'#eceeef');g.addColorStop(1,'#a9b0b4');c.fillStyle=g;c.beginPath();c.roundRect(x,Y,L,t,t*.3);c.fill();c.fillStyle=col;c.beginPath();c.roundRect(x+L*.7,Y-t*.06,L*.3,t*1.12,t*.3);c.fill();c.fillRect(x+L*.12,Y+t*.2,L*.42,t*.5);c.fillStyle='rgba(255,255,255,.4)';c.fillRect(x+L*.72,Y+t*.12,L*.25,t*.16)};
    m(w*.07,this.col[0]);m(w*.07+f*7.4,this.col[1]);if(w>620){m(w*.07+f*15,this.team[1]);m(w*.93-f*7,this.warn)}
    this.tray=y}
  eraser(c,x,y,k=1){const f=Math.max(this.f,12)*k,w=f*7.5,h=f*3;c.save();c.translate(x,y);c.rotate(-.12);c.fillStyle='rgba(20,30,40,.22)';c.beginPath();c.roundRect(-w/2+f*.4,-h/2+f*.6,w,h,f*.4);c.fill();c.fillStyle='#8c9298';c.beginPath();c.roundRect(-w/2,-h/2+f*.35,w,h,f*.35);c.fill();const g=c.createLinearGradient(0,-h/2,0,h/2);g.addColorStop(0,'#3d4a63');g.addColorStop(1,'#222c40');c.fillStyle=g;c.beginPath();c.roundRect(-w/2,-h/2,w,h*.86,f*.4);c.fill();c.fillStyle='rgba(255,255,255,.14)';c.fillRect(-w/2+f*.5,-h/2+f*.3,w-f,f*.22);c.restore()}
  man(c,m,g,sd){
    const s=this.s,x=this.X(m.x),y=this.Y(m.y),col=this.team[m.team],w=Math.max(1.6,s*.5),u=s*1.36,dir=Math.cos(m.face)>=0?1:-1,X=m.team===0;
    let k1=Math.sin(m.step)*1.15,k2=-k1,l1=Math.max(0,Math.cos(m.step))*.7,l2=Math.max(0,-Math.cos(m.step))*.7,lean=0,run=Math.hypot(m.vx,m.vy);if(run<1.5){k1*=.3;k2*=.3;l1=l2=0}
    let F=[[-.75+k1,-l1],[.75+k2,-l2]],up=0;
    if(m.state==='wind'){const p=Math.min(1,m.st/m.wind*1.7);F=[[.3*dir,0],[-m.dx*2.7*p,-m.dy*1.9*p-1.3*p]];lean=-dir*.16*p}
    if(m.state==='kick'){F=[[-m.dx*1.4,-m.dy*1.1],[m.dx*2.6,m.dy*2.4-.5]];lean=-dir*.35}
    if(m.hit&&g.t-m.hit<.35&&m.state==='run'){F=[[-.3*dir,0],[2.3*dir,-2.2]];lean=-dir*.3}
    c.save();c.translate(x,y);
    if(m.state==='down'){c.rotate(dir*1.35);c.translate(0,u*1);F=[[-1.2,.1],[1.1,-.6]];for(let i=0;i<3;i++){const a=g.t*5+i*2.1;c.save();c.rotate(-dir*1.35);this.ring(c,Math.cos(a)*1.4*u-dir*-5*u,Math.sin(a)*.5*u-1.9*u,.3*u,this.warn,w*.6,i+sd);c.restore()}}
    c.rotate(lean);
    const q=(p,cc,ww,n)=>this.stroke(c,p.map(([a,b])=>[a*u,b*u]),cc,ww,m.id*31+n+sd*3,.45);
    const boot=([a,b],n)=>{q([[a-.1*dir,b-.42],[a+.05*dir,b-.02],[a+1.05*dir,b+.02],[a+.75*dir,b-.42],[a,b-.3]],col,w*.95,n)};
    if(X){const hx=0,hy=-3.1;q([[-1.65,-5.1+Math.sin(m.step)*.2],[hx,hy],F[1]],col,w*1.25,1);q([[1.65,-5.1-Math.sin(m.step)*.2],[hx,hy],F[0]],col,w*1.25,2);
      for(const e of[-.52,.52]){c.fillStyle='#fff';c.strokeStyle=col;c.lineWidth=w*.55;c.beginPath();c.arc((e+.12*dir)*u,-4.35*u,.5*u,0,7);c.fill();c.stroke();c.fillStyle=col;c.beginPath();c.arc((e+.32*dir)*u,-4.28*u,.2*u,0,7);c.fill()}
      q([[-1.1,-5.15],[-.12,-4.72]],col,w*.8,4);q([[1.2,-5.15],[.3,-4.72]],col,w*.8,5)}
    else{q([[-.5,-2.6],[(F[0][0]-.5)/2,-1.4],F[0]],col,w*1.1,1);q([[.5,-2.6],[(F[1][0]+.5)/2,-1.4],F[1]],col,w*1.1,2);
      c.fillStyle='rgba(247,249,249,.85)';c.beginPath();c.arc(0,-4*u,1.6*u,0,7);c.fill();this.ring(c,0,-4*u,1.6*u,col,w*1.25,m.id+sd);
      q([[-1.55,-3.9],[-2.35,-3.2+Math.sin(m.step)*.4]],col,w*.8,8);q([[1.55,-3.9],[2.35,-3.2-Math.sin(m.step)*.4]],col,w*.8,9);
      q([[-.85+.25*dir,-4.75],[-.1+.25*dir,-4.4]],col,w*.7,4);q([[.95+.25*dir,-4.75],[.3+.25*dir,-4.4]],col,w*.7,5);
      c.fillStyle=col;for(const e of[-.4,.55]){c.beginPath();c.arc((e+.25*dir)*u,-4.05*u,.2*u,0,7);c.fill()}
      q([[-.45+.2*dir,-3.15],[.1+.2*dir,-3.35],[.65+.2*dir,-3.15]],col,w*.6,6)}
    boot(F[0],11);boot(F[1],12);c.restore()}
  ball(c,g,sd){
    const b=g.ball,s=this.s,col=this.col[g.who],w=Math.max(1.5,s*.42),r=RULES.ball*s*1.45,x=this.X(b.x),y=this.Y(b.y)-r*.25,v=Math.hypot(b.vx,b.vy),st=Math.min(.3,v/190),a=Math.atan2(b.vy,b.vx);
    c.save();c.translate(x,y);c.rotate(a);c.scale(1+st,1-st*.7);c.rotate(-a);if(b.grace>0&&b.stun<=0&&Math.floor(g.t*9)%2)c.globalAlpha=.35;
    c.fillStyle='rgba(251,253,253,.93)';c.beginPath();c.arc(0,0,r,0,7);c.fill();
    c.save();c.beginPath();c.arc(0,0,r*.98,0,7);c.clip();for(let i=0;i<4;i++){const q=b.roll*.55*(b.vx<0?-1:1)+i*Math.PI/2;this.hatch(c,Math.cos(q)*r*.98,Math.sin(q)*r*.98,r*.4,col,w*.8,i+sd)}c.restore();
    this.ring(c,0,0,r,col,w*1.2,sd+3);
    const lx=b.lx*r*.12,ly=b.ly*r*.1,big=b.fear||b.stun>0?1.18:1;
    for(const e of[-.36,.36]){c.fillStyle='#fff';c.strokeStyle=col;c.lineWidth=w*.55;c.beginPath();c.ellipse(e*r+lx,-r*.2+ly,r*.27*big,r*.33*big,0,0,7);c.fill();c.stroke();
      if(b.stun>0){this.stroke(c,[[e*r-r*.15,-r*.35],[e*r+r*.15,-r*.05]],col,w*.6,2);this.stroke(c,[[e*r+r*.15,-r*.35],[e*r-r*.15,-r*.05]],col,w*.6,3)}
      else{c.fillStyle='#14181c';c.beginPath();c.arc(e*r+lx*2,-r*.18+ly*2,r*.13,0,7);c.fill()}}
    c.strokeStyle=c.fillStyle=col;c.lineWidth=w*.7;c.beginPath();if(b.fear||b.stun>0){c.ellipse(lx,r*.42,r*.2,r*.24,0,0,7);c.fill()}else{c.arc(lx,r*.3,r*.24,.2,2.9);c.stroke()}
    c.restore();
    if(b.fear&&b.stun<=0)for(const e of[-1,0,1])this.stroke(c,[[x+e*r*.75,y-r*1.35],[x+e*r*1.05,y-r*1.8]],col,w*.7,e+5)}
  arrow(c,m,sd){
    const s=this.s,p=Math.min(1,m.st/(m.wind*.6)),L=10.5*p+2,x=this.X(m.x+m.dx*1.8),y=this.Y(m.y+m.dy*1.8),X=this.X(m.x+m.dx*L),Y=this.Y(m.y+m.dy*L),n=Math.max(1,Math.floor(L/2)),w=Math.max(1.8,s*.5);
    for(let i=0;i<n;i++)this.stroke(c,[[x+(X-x)*(i+.05)/n,y+(Y-y)*(i+.05)/n],[x+(X-x)*(i+.62)/n,y+(Y-y)*(i+.62)/n]],this.warn,w,m.id+i+sd,.3);
    const a=Math.atan2(m.dy,m.dx);for(const e of[2.55,-2.55])this.stroke(c,[[X,Y],[X+Math.cos(a+e)*s*2,Y+Math.sin(a+e)*s*2]],this.warn,w*1.1,m.id+sd,.3)}
  tally(c,n,x,y,h,col,dir){let X=x;for(let i=0;i<n&&i<30;i++){if(i%5===4){this.line(c,X-dir*h*1.45,y-h*.15,X-dir*h*.02,y-h*.85,col,h*.12,i+1);X+=dir*h*.3}else{this.line(c,X,y-h,X+h*.05,y,col,h*.12,i+4);X+=dir*h*.34}}}
  hud(c,g){
    const q=g.words(),{f,top,w}=this,h=Math.min(top*.62,w*.075),y=f+top*.72,m=f*2.6;
    for(const i of[0,1]){const d=i?-1:1,x=i?w-m:m;c.font=`${h}px ${this.font}`;const n=c.measureText(q.names[i]).width;this.text(c,q.names[i],x,y,h,this.col[i],i?'right':'left');if(g.who===i&&g.phase!=='done')this.stroke(c,[[x,y+h*.18],[x+d*n*.35,y+h*.1],[x+d*n*.7,y+h*.2],[x+d*n*1.02,y+h*.1]],this.col[i],h*.09,i+3);
      if(w<560)this.text(c,''+g.kicks[i],x+d*(n+h*.35),y,h,this.col[i],i?'right':'left');else this.tally(c,g.kicks[i],x+d*(n+h*.45),y,h*.68,this.col[i],d)}
    const low=g.phase==='live'&&g.clock<5;this.text(c,''+q.clock,w/2,y+h*.05,h*1.25,low?this.warn:'#1d2023','center');
    if(w>760){this.text(c,q.turn,w/2-h*1.1,y-h*.02,h*.46,'#1d2023','right');this.text(c,q.run,w/2+h*1.1,y-h*.02,h*.46,'#1d2023')}}
  draw(g,dt,calm){
    const{c,i,s,dpr}=this,sd=calm?1:Math.floor(g.t*7)%4+1;
    i.save();i.setTransform(1,0,0,1,0,0);i.clearRect(0,0,this.ink.width,this.ink.height);i.restore();
    if(this.last!==g.turn||this.lastT>g.t){this.last=g.turn;this.sm.save();this.sm.setTransform(1,0,0,1,0,0);this.sm.globalCompositeOperation='destination-out';this.sm.globalAlpha=.45;this.sm.fillRect(0,0,this.smear.width,this.smear.height);this.sm.restore()}this.lastT=g.t;
    for(const m of g.marks)if(m.age<.05&&!m.done){m.done=1;if(m.kind!=='dash')this.wipe(this.sm,this.X(m.x),this.Y(m.y),this.X(m.x+m.dx*(m.kind==='kick'?13:5)),this.Y(m.y+m.dy*(m.kind==='kick'?13:5)),s*(m.kind==='kick'?3.4:2.2),.07)}
    const col=this.col[g.who],w=Math.max(1.5,s*.42),done=g.phase==='done',ready=g.phase==='ready';
    if(!done){
      const T=g.trail;for(let k=1;k<T.length;k++){const p=T[k-1],q=T[k],a=1-(g.t-q.t)/1.5;if(a<=0)continue;if(q.hot||k%2){i.save();i.lineCap='round';i.globalAlpha=a*.65;i.strokeStyle=col;i.lineWidth=w*(q.hot?1.9:.95);i.beginPath();i.moveTo(this.X(p.x),this.Y(p.y));i.lineTo(this.X(q.x),this.Y(q.y));i.stroke();i.restore()}}
      for(const m of g.men)if(m.state==='wind')this.arrow(i,m,sd);
      for(const m of g.marks){
        if(m.kind==='miss'&&m.age<1)for(const e of[-1,0,1])this.stroke(i,[[this.X(m.x-m.dx*7-m.dy*e),this.Y(m.y-m.dy*7+m.dx*e)],[this.X(m.x-m.dx*(2.5+e*e)-m.dy*e),this.Y(m.y-m.dy*(2.5+e*e)+m.dx*e)]],this.team[0],w*.6,e+3);
        if(m.kind==='dash'&&m.age<.3)for(const e of[-1,0,1])this.stroke(i,[[this.X(m.x-m.dx*3-m.dy*e*1.1),this.Y(m.y-m.dy*3+m.dx*e*1.1)],[this.X(m.x+m.dx*1.5-m.dy*e*1.1),this.Y(m.y+m.dy*1.5+m.dx*e*1.1)]],col,w*.7,e+3)}
      const all=[...g.men,{ball:1,y:g.ball.y}].sort((a,b)=>a.y-b.y);let n=0;
      for(const m of all){if(m.ball)this.ball(i,g,sd);else if(!ready||calm||g.pt*9>n+1)this.man(i,m,g,sd);n++}
      for(const m of g.marks)if(m.kind==='kick'&&m.age<.75){const x=this.X(m.x),y=this.Y(m.y),k=Math.min(1,m.age*9),p=[];for(let q=0;q<=20;q++){const a=q/20*Math.PI*2,r=(q%2?2.6:4.8)*s*k;p.push([x+Math.cos(a)*r*1.1,y+Math.sin(a)*r])}i.save();i.lineJoin='round';i.fillStyle='rgba(255,196,0,.55)';i.beginPath();p.forEach(([a,b],q)=>q?i.lineTo(a,b):i.moveTo(a,b));i.fill();for(let q=1;q<p.length;q++)this.stroke(i,[p[q-1],p[q]],this.warn,w*1.1,q);i.restore();
        const tx=Math.max(this.X(-32),Math.min(this.X(32),x)),ty=Math.max(this.Y(-15),y-s*6.4);this.text(i,['BOOT!','OOF!','THUMP!','OW!'][m.n],tx,ty,s*6.2*k,col,'center',-.1)}}
    this.bite(i,this.ink,.62);
    // the coach wipes the board between turns
    let hand=null;if(g.phase==='over'&&g.pt>.9){const p=Math.min(1,(g.pt-.9)/1.2),rows=4,R=[];const at=q=>{const r=Math.min(rows-1,Math.floor(q*rows)),k=q*rows-r;return[this.X((r%2?1-2*k:2*k-1)*(RULES.w+2)),this.Y(-RULES.h-1+(r+k*.6+.3)*(RULES.h*2+2)/rows)]};for(let q=0;q<=p;q+=.01)R.push(at(q));
      const cut=o=>{o.save();o.globalCompositeOperation='destination-out';o.lineCap=o.lineJoin='round';o.lineWidth=RULES.h*2*s/rows*1.75;o.beginPath();R.forEach(([x,y],k)=>k?o.lineTo(x,y):o.moveTo(x,y));o.stroke();o.restore()};cut(i);hand=R.at(-1);
      if(R.length>2){const a=R.at(-2),b=R.at(-1);if(Math.random()<.35)this.wipe(this.sm,a[0],a[1],a[0]+(b[0]-a[0])*9,b[1],s*7,.018)}}
    this.hud(i,g);const say=g.words().say;if(say&&!(g.phase==='over'&&g.pt>.9)){const z=Math.min(s*10,this.w*.12);this.text(i,say,this.cx,this.cy+(done?0:-s*7),z,done&&g.winner()<0?'#1d2023':this.col[done?g.winner():g.who],'center',-.04);if(done)this.text(i,`kicked ${g.kicks[0]} times against ${g.kicks[1]}`,this.cx,this.cy+z*.6,z*.42,'#1d2023','center',-.04)}
    c.save();c.setTransform(1,0,0,1,0,0);c.drawImage(this.board,0,0);c.globalCompositeOperation='multiply';c.drawImage(this.smear,0,0);c.drawImage(this.ink,0,0);c.restore();
    if(hand)this.eraser(c,hand[0],hand[1],1.5);else this.eraser(c,this.w*.6,this.tray-this.f*.8)}
}
function rng(a){return()=>{a|=0;a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t^=t+Math.imul(t^t>>>7,61|t);return((t^t>>>14)>>>0)/4294967296}}
