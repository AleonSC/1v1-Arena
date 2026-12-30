// Look 3: flick football. Painted plastic men on weighted bases, a felt pitch, a table lamp.
class Table extends Solid{
  build(){
    const S=this.scene,{w:W,h:H}=RULES;S.background=new THREE.Color('#1a0f0a');
    // a little room to reflect in the plastic
    const P=new THREE.PMREMGenerator(this.r),R=new THREE.Scene();R.background=new THREE.Color('#2b2019');for(const[c,x,y,z,a,b]of[['#ffe2b0',-20,30,-10,22,14],['#6f8fc0',40,14,10,14,26],['#ffb871',0,16,-44,40,6]]){const q=new THREE.Mesh(new THREE.PlaneGeometry(a,b),new THREE.MeshBasicMaterial({color:new THREE.Color(c).multiplyScalar(5),side:2}));q.position.set(x,y,z);q.lookAt(0,0,0);R.add(q)}S.environment=P.fromScene(R,.03).texture;
    S.add(new THREE.HemisphereLight('#ffe9cf','#3a2414',.6));const fill=new THREE.DirectionalLight('#ffd9ae',1.5);fill.position.set(12,26,70);S.add(fill);
    const L=this.lamp=new THREE.SpotLight('#ffdfae',21000,0,.62,.75,2);L.position.set(-34,74,-30);L.target.position.set(4,0,3);L.castShadow=true;L.shadow.mapSize.set(2048,2048);L.shadow.radius=5;L.shadow.bias=-.0004;L.shadow.normalBias=.05;L.shadow.camera.near=20;L.shadow.camera.far=170;S.add(L,L.target);
    const wood=this.canvas(1024,1024,(x,w,h)=>{x.fillStyle='#6d3f20';x.fillRect(0,0,w,h);const r=rng(3);for(let p=0;p<5;p++){const y=p*h/5;x.fillStyle=`rgba(${r()>.5?'30,12,2':'190,120,60'},${.08+r()*.16})`;x.fillRect(0,y,w,h/5);for(let i=0;i<150;i++){x.strokeStyle=`rgba(${r()>.6?'210,150,90':'35,14,4'},${.05+r()*.16})`;x.lineWidth=.6+r()*2;const q=y+r()*h/5;x.beginPath();x.moveTo(0,q);x.bezierCurveTo(w*.3,q+r()*16-8,w*.7,q+r()*16-8,w,q);x.stroke()}x.fillStyle='rgba(15,5,0,.75)';x.fillRect(0,y,w,3)}});wood.wrapS=wood.wrapT=THREE.RepeatWrapping;wood.repeat.set(2.4,2.4);
    this.add(S,new THREE.PlaneGeometry(260,260),this.mat('#fff',.42,{map:wood}),0,-.6,0,false).rotation.x=-Math.PI/2;
    // the cloth, with creases from the box
    const fw=W*2+14,fh=H*2+12,felt=this.canvas(2048,Math.round(2048*fh/fw),(x,w,h)=>{x.fillStyle='#4f9256';x.fillRect(0,0,w,h);const r=rng(9),k=w/fw,X=a=>(a+fw/2)*k,Y=a=>(a+fh/2)*k;for(let i=0;i<6;i++){x.fillStyle='rgba(20,60,34,.2)';x.fillRect(X(-W+i*14),0,7*k,h)}
      for(let i=0;i<90000;i++){x.fillStyle=r()>.5?'rgba(140,215,130,.12)':'rgba(5,45,15,.14)';x.fillRect(r()*w,r()*h,1+r()*3,1)}
      x.strokeStyle=x.fillStyle='#f4f6e8';x.lineWidth=.42*k;x.globalAlpha=.94;x.strokeRect(X(-W),Y(-H),W*2*k,H*2*k);x.beginPath();x.moveTo(X(0),Y(-H));x.lineTo(X(0),Y(H));x.stroke();x.beginPath();x.arc(X(0),Y(0),6.6*k,0,7);x.stroke();x.beginPath();x.arc(X(0),Y(0),.5*k,0,7);x.fill();
      for(const s of[-1,1]){for(const[d,e]of[[12,12.5],[4.8,6.4]])x.strokeRect(X(s>0?W-d:-W),Y(-e),d*k,e*2*k);x.beginPath();x.arc(X(s*(W-8.6)),Y(0),.4*k,0,7);x.fill();x.beginPath();x.arc(X(s*(W-12)),Y(0),4*k,s>0?Math.PI/2:-Math.PI/2,s>0?Math.PI*1.5:Math.PI/2);x.stroke()}});
    const fg=new THREE.PlaneGeometry(fw,fh,120,70);{const p=fg.attributes.position;for(let i=0;i<p.count;i++){const x=p.getX(i),y=p.getY(i),c=(a,s)=>Math.exp(-((a/s)**2));p.setZ(i,.32*(c(x-21,.7)+c(x+21,.7)+c(x,.6)*.6)+.3*c(y-1,.6)+Math.sin(x*.21+y*.13)*.06+(Math.abs(x)>W+5.5||Math.abs(y)>H+4.5?Math.abs(Math.sin(x*.5+y*.4))*.35:0))}fg.computeVertexNormals()}
    const f=this.add(S,fg,this.mat('#fff',.98,{map:felt,envMapIntensity:.25}),0,-.35,0,false);f.rotation.x=-Math.PI/2;
    // the plastic fence with its adverts
    const ads=['KNOCKERS SOUP','BIFF & SONS','PORK PIES','THE WET SOCK','OOMPH TONIC','LEFT BOOT LTD'],inks=[['#f3c22b','#1c1a18'],['#f5f0e2','#b3202a'],['#1f4fa0','#fff'],['#c8242c','#fff'],['#f5f0e2','#17612f'],['#1c1a18','#f3c22b']];
    for(let i=0;i<6;i++){const t=this.canvas(512,96,(x,w,h)=>{x.fillStyle=inks[i][0];x.fillRect(0,0,w,h);x.fillStyle=inks[i][1];x.font='60px "Alfa Slab One",serif';x.textAlign='center';x.textBaseline='middle';x.fillText(ads[i],w/2,h/2+4,w-30)});this.add(S,new THREE.BoxGeometry(15,2.6,.35),[0,0,0,0,1,0].map(q=>q?this.mat('#fff',.35,{map:t}):this.mat('#f2efe6',.4)),-38.5+i*15.4,1.3,-H-4.2)}
    // goals
    for(const s of[-1,1]){const g=new THREE.Group(),m=this.mat('#f7f5ee',.25),b=(a,c,r=.28)=>{const q=this.add(g,new THREE.CylinderGeometry(r,r,1,10),m);this.bone(q,new THREE.Vector3(...a),new THREE.Vector3(...c))},n=[],A=5.4,T=6,D=4;b([0,0,-A],[0,T,-A]);b([0,0,A],[0,T,A]);b([0,T,-A],[0,T,A]);for(const e of[-A,A]){b([0,T,e],[D*.45,T,e],.14);b([D*.45,T,e],[D,0,e],.14)}b([D,0,-A],[D,0,A],.14);
      const back=(u,v)=>v<.3?[v/.3*D*.45,T,-A+u*2*A]:[D*.45+(v-.3)/.7*D*.55,T*(1-(v-.3)/.7),-A+u*2*A];for(let i=0;i<=16;i++)for(let j=0;j<12;j++){n.push(...back(i/16,j/12),...back(i/16,(j+1)/12));if(i<16)n.push(...back(i/16,(j+1)/12),...back((i+1)/16,(j+1)/12))}
      const lg=new THREE.BufferGeometry();lg.setAttribute('position',new THREE.Float32BufferAttribute(n,3));g.add(new THREE.LineSegments(lg,new THREE.LineBasicMaterial({color:'#fff',transparent:true,opacity:.55})));g.position.x=s*(W+.2);if(s<0)g.rotation.y=Math.PI;S.add(g)}
    // what else is on the table: a mug of tea, the box lid, spare men
    const mug=new THREE.Group(),mm=this.mat('#e8e2d2',.2);this.add(mug,new THREE.LatheGeometry([[0,0],[4.2,0],[4.8,.5],[5,9.5],[4.6,9.7],[4.5,8],[0,8]].map(q=>new THREE.Vector2(...q)),48),mm);this.add(mug,new THREE.CylinderGeometry(4.5,4.5,.1,40),this.mat('#8a4a1f',.12),0,8.1,0);this.add(mug,new THREE.TorusGeometry(2.7,.65,12,28),mm,5.8,5,0);for(const y of[2.6,3.6])this.add(mug,new THREE.CylinderGeometry(4.93,4.9,.45,48,1,true),this.mat(COL[1],.25),0,y,0);mug.position.set(W+16,-.6,-H-6);mug.rotation.y=.6;S.add(mug);
    // the score: a card in a stand, numbers on it
    this.card=this.canvas(1536,384,()=>{});this.board=new THREE.Group();this.add(this.board,new THREE.BoxGeometry(46,11.5,.5),[0,0,0,0,1,0].map(q=>q?this.mat('#fff',.6,{map:this.card}):this.mat('#d9cfb6',.7)),0,6.6,0);for(const x of[-15,15])this.add(this.board,new THREE.BoxGeometry(3,1.6,4),this.mat('#22262b',.35),x,.4,0);this.board.position.set(0,-.4,-H-10);this.board.rotation.x=-.16;S.add(this.board);
    this.men=[];for(let i=0;i<10;i++)this.men.push(this.figure(i));
    this.ball=this.makeBall(RULES.ball*1.15,.22);S.add(this.ball);
    this.arrows=[0,1,2,3].map(()=>{const s=new THREE.Shape([[-.55,0],[-.55,.76],[-1.3,.76],[0,1],[1.3,.76],[.55,.76],[.55,0]].map(q=>new THREE.Vector2(...q))),m=new THREE.Mesh(new THREE.ShapeGeometry(s),new THREE.MeshStandardMaterial({color:'#ff7a1a',emissive:'#c24400',emissiveIntensity:.55,roughness:.8,side:2}));m.rotation.order='YXZ';m.receiveShadow=true;S.add(m);return m});
    this.pow=this.star('#ffc21f','#fff6d6',6);this.time=0}
  figure(i){
    const g=new THREE.Group(),T=i<5?{shirt:'#f0b323',trim:'#1b1b1d',short:'#1b1b1d',sock:'#f0b323',base:'#1b1b1d',rim:'#f0b323'}:{shirt:'#f4f1e8',trim:'#6b2360',short:'#6b2360',sock:'#f4f1e8',base:'#6b2360',rim:'#f4f1e8'},pl=(c)=>this.mat(c,.28),skin=pl(['#eab38b','#8b5636','#d99a6c','#eab38b','#6d4029'][i%5]),hair=pl(['#23160f','#17110e','#a4511e','#d8b25a','#17110e'][i%5]);
    const body=new THREE.Group();g.body=body;g.add(body);
    this.add(body,new THREE.LatheGeometry([[0,-.05],[.9,0],[1.75,.35],[2.05,.85],[2,1.15],[1.5,1.4],[0,1.5]].map(q=>new THREE.Vector2(...q)),36),pl(T.base));const rim=this.add(body,new THREE.TorusGeometry(1.8,.16,10,36),pl(T.rim),0,1.24,0);rim.rotation.x=Math.PI/2;
    const man=new THREE.Group();man.position.y=1.45;man.scale.setScalar(1.2);body.add(man);const V=(x,y,z)=>new THREE.Vector3(x,y,z),cap=(a,b,r,m,r2=r)=>{const l=a.distanceTo(b),q=this.add(man,new THREE.CylinderGeometry(r2,r,1,14),m);this.bone(q,a,b);this.add(man,new THREE.SphereGeometry(r2,14,10),m,b.x,b.y,b.z);this.add(man,new THREE.SphereGeometry(r,14,10),m,a.x,a.y,a.z);return q};
    const black=pl('#151517');cap(V(-.42,.3,-.1),V(-.38,1.15,0),.24,pl(T.sock),.28);cap(V(-.38,1.2,0),V(-.34,2,.05),.28,skin,.32);
    // the kicking leg swings from the hip
    const leg=g.leg=new THREE.Group();leg.position.set(.36,2.05,.05);man.add(leg);const lg=(y,Y,r,R,m)=>this.add(leg,new THREE.CylinderGeometry(R,r,Y-y,14),m,0,(y+Y)/2,0);lg(-1.8,-.85,.24,.28,pl(T.sock));lg(-.9,0,.28,.33,skin);
    for(const[p,x,y]of[[man,-.42,.16],[leg,0,-1.9]]){const b=this.add(p,new THREE.SphereGeometry(.34,16,10),black,x,y,.2);b.scale.set(.85,.62,1.6)}
    const sh=this.add(man,new THREE.CylinderGeometry(.72,.84,.95,18),pl(T.short),0,2.2,0);sh.scale.z=.72;
    const to=this.add(man,new THREE.CylinderGeometry(.98,.72,1.75,20),pl(T.shirt),0,3.45,0);to.scale.z=.66;const shd=this.add(man,new THREE.SphereGeometry(.98,20,12,0,7,0,1.57),pl(T.shirt),0,4.3,0);shd.scale.set(1,.42,.66);
    if(i<5)for(const y of[2.95,3.5,4.05]){const q=this.add(man,new THREE.CylinderGeometry(.75+(y-2.6)*.155,.72+(y-2.6)*.155,.24,20),pl(T.trim),0,y,0);q.scale.z=.67}else{const q=this.add(man,new THREE.BoxGeometry(.42,1.85,1.32),pl(T.trim),0,3.5,0)}
    cap(V(1.02,4.25,0),V(1.5,3.5,-.15),.26,pl(T.shirt));cap(V(1.5,3.45,-.15),V(1.35,2.8,.35),.2,skin,.18);cap(V(-1.02,4.25,0),V(-1.5,3.55,.1),.26,pl(T.shirt));cap(V(-1.5,3.5,.1),V(-1.25,2.95,.6),.2,skin,.18);
    cap(V(0,4.5,0),V(0,4.95,0),.26,skin);const hd=this.add(man,new THREE.SphereGeometry(.64,24,18),skin,0,5.45,.04);hd.scale.set(.92,1.06,.98);const hr=this.add(man,new THREE.SphereGeometry(.7,24,16,0,7,0,i%5===1?1.15:1.5),hair,0,5.52,-.07);hr.rotation.x=-.35;if(i%5===4)hr.scale.setScalar(1.22);if(i%5===2)this.add(man,new THREE.BoxGeometry(.62,.16,.2),hair,0,5.22,.62);
    for(const e of[-.23,.23]){this.add(man,new THREE.SphereGeometry(.09,8,8),black,e,5.5,.63);const b=this.add(man,new THREE.BoxGeometry(.3,.07,.08),hair,e,5.68,.64);b.rotation.z=e>0?.35:-.35}
    g.scale.setScalar(1.22);this.scene.add(g);return g}
  frame(){// stand back until the whole table fits
    const c=this.cam,a=c.aspect,{w:W,h:H}=RULES;c.fov=27;const d=Math.max(112,(W+9)/Math.tan(c.fov*Math.PI/360)/a*.92+18);c.position.set(0,d*.80,d*.66);c.lookAt(0,0,-3.2)}
  score(g){
    const q=g.words(),k=[q.clock,g.turn,...g.kicks,q.say].join();if(k===this.key)return;this.key=k;const x=this.card.ctx,w=1536,h=384;x.fillStyle='#f1e7cd';x.fillRect(0,0,w,h);x.lineWidth=10;x.strokeStyle='#22262b';x.strokeRect(14,14,w-28,h-28);x.textBaseline='middle';
    for(const i of[0,1]){x.fillStyle=COL[i];x.fillRect(i?w-560:28,28,532,h-56);x.fillStyle='#fff8e6';x.font='92px "Alfa Slab One",serif';x.textAlign='center';const X=i?w-190:190;x.fillText(q.names[i],X,h*.38,300);if(g.who===i&&g.phase!=='done'){x.font='54px "Alfa Slab One",serif';x.fillText('the ball',X,h*.7,300)}
      const N=i?w-460:460;x.fillStyle='#fff8e6';x.beginPath();x.roundRect(N-88,56,176,h-112,14);x.fill();x.fillStyle='#1d1d1f';x.font=`${g.kicks[i]>9?140:200}px "Alfa Slab One",serif`;x.fillText(g.kicks[i],N,h/2+14);x.fillStyle='rgba(0,0,0,.35)';x.fillRect(N-88,h/2-2,176,4)}
    x.fillStyle='#1d1d1f';x.textAlign='center';x.font='190px "Alfa Slab One",serif';x.fillText(q.clock,w/2,h*.43);x.font='46px "Alfa Slab One",serif';x.fillText(q.turn,w/2,h*.8);this.card.needsUpdate=true}
  draw(g,dt){
    this.time+=dt;this.score(g);const ready=g.phase==='ready';
    g.men.forEach((m,i)=>{const o=this.men[i],b=o.body;let y=0,spin=0,lx=0,lz=0,leg=0;if(ready){const t=g.pt-i*.09;y=t<.5?(1-(Math.max(0,t)/.5)**2)*40:Math.abs(Math.sin((t-.5)*9))*Math.exp(-(t-.5)*5)*2.4}
      const wob=Math.sin(g.t*8+i*2)*.05;lx=m.vy*.014+wob;lz=-m.vx*.014+Math.cos(g.t*7+i)*.04;
      if(m.state==='wind'){const p=Math.min(1,m.st/m.wind*1.5);lx-=m.dy*.34*p;lz+=m.dx*.34*p;leg=1.5*p}
      if(m.state==='kick'){lx+=m.dy*.45;lz-=m.dx*.45;leg=-1.75}
      if(m.hit&&g.t-m.hit<.4&&m.state==='run')leg=-1.7*(1-(g.t-m.hit)/.4);
      if(m.state==='down'){const p=m.st/RULES.down,a=p<.25?p/.25*1.45:p<.6?1.45-Math.sin((p-.25)*9)*.08:1.45*(1-(p-.6)/.4)*Math.cos((p-.6)*14);lx+=m.dy*a;lz-=m.dx*a;y+=Math.abs(a)*.8}
      o.position.set(m.x,y,m.y);b.rotation.set(lx,0,lz);b.children.forEach(c=>{if(c.type==='Group')c.rotation.y=Math.PI/2-m.face+spin});o.leg.rotation.x=leg});
    this.ball.position.set(g.ball.x,RULES.ball*1.15-.15+(g.ball.stun>0?Math.sin(Math.max(0,g.ball.stun)/RULES.stun*Math.PI)*4:0),g.ball.y);this.ball.pose(g.ball,g.who,.75,dt);
    let n=0;for(const a of this.arrows)a.visible=false;for(const m of g.men)if(m.state==='wind'&&n<4){const a=this.arrows[n++],L=11*Math.min(1,m.st/(m.wind*.6));a.visible=true;a.position.set(m.x+m.dx*2.2,.12,m.y+m.dy*2.2);a.rotation.set(-Math.PI/2,Math.atan2(-m.dx,-m.dy),0);a.scale.set(1,Math.max(.1,L),1)}
    this.pow.visible=false;for(const m of g.marks)if(m.kind==='kick'&&m.age<.45){const k=Math.min(1,m.age*12);this.pow.visible=true;this.pow.position.set(m.x-m.dx,3,m.y-m.dy);this.pow.quaternion.copy(this.cam.quaternion);this.pow.scale.setScalar(k*(1-m.age*.8));this.pow.rotateZ(m.n)}
    this.r.toneMapping=THREE.ACESFilmicToneMapping;this.r.toneMappingExposure=1.05;this.r.render(this.scene,this.cam)}
}
