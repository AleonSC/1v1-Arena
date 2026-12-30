// Bones, poses, and everything that flaps. A pose says which way each limb points, seen from the body: x left, y up, z ahead.
const V3=(x=0,y=0,z=0)=>new THREE.Vector3(x,y,z),Qn=()=>new THREE.Quaternion(),BN='hips spine chest neck head armL foreL handL armR foreR handR thighL shinL footL thighR shinR footR'.split(' ');
const P=(bend,head,aL,fL,aR,fR,tL,sL,tR,sR,toe=55)=>({bend,head,d:[aL,fL,aR,fR,tL,sL,tR,sR],toe});
const POSES={ // bend: forward, turn, sideways (degrees)
  back:P([-14,0,0],[-14,0],[.75,.5,-.45],[.7,.7,-.1],[-.8,-.35,-.6],[-.6,-.6,-.5],[.1,-.9,-.42],[.06,-.62,-.78],[-.1,-.97,-.1],[-.02,-.55,-.84]),
  tuck:P([26,0,0],[-22,0],[.6,.7,.3],[.4,.9,.2],[-.75,-.55,.25],[-.3,-.2,.93],[.2,-.42,.9],[.06,-.86,-.5],[-.16,-.75,.62],[-.04,-.7,-.72]),
  swing:P([-6,0,0],[4,0],[.6,.7,.2],[.4,.9,.2],[-.9,.0,-.42],[-.8,.25,-.5],[.14,-.4,.92],[.05,-.22,.97],[-.18,-.68,.72],[-.05,-.62,.10+.68]),
  leap:P([-8,14,0],[-6,-8],[.72,.66,.2],[.35,.9,.25],[-.88,.1,-.45],[-.85,.45,-.2],[.2,-.28,.95],[.08,-.95,-.12],[-.12,-.9,-.42],[-.04,-.55,-.83]),
  spread:P([6,-10,0],[-8,6],[.95,.25,.1],[.8,.55,.2],[-.95,.2,.05],[-.75,.62,.15],[.45,-.55,.70],[.12,-.8,-.55],[-.42,-.72,-.25],[-.2,-.50,-.82]),
  dive:P([10,0,0],[-34,0],[.5,-.35,-.8],[.42,-.3,-.85],[-.5,-.35,-.8],[-.42,-.3,-.85],[.10,-.98,-.12],[.06,-.96,-.25],[-.12,-.96,.14],[-.05,-.90,-.42],70),
  ball:P([52,0,0],[34,0],[.45,-.55,.7],[-.25,-.5,.82],[-.45,-.55,.7],[.25,-.5,.82],[.14,-.1,.98],[.05,-.86,-.5],[-.14,-.1,.98],[-.05,-.86,-.5]),
  coil:P([24,-26,0],[-14,20],[.7,-.1,.65],[.1,.3,.95],[-.7,-.3,-.6],[-.5,.5,-.6],[.12,-.25,.95],[.02,-.7,-.7],[-.12,-.35,.92],[-.02,-.8,-.6]),
  kick:P([-20,34,0],[14,-30],[.62,.1,-.75],[.5,.6,-.5],[-.55,-.5,-.6],[-.2,-.1,.95],[.25,-.45,.85],[-.1,-.45,-.88],[-.05,-.12,.99],[-.02,-.10,.99],30),
  roll:P([12,20,14],[8,22],[.3,-.55,.75],[-.6,.25,.75],[-.3,-.6,.7],[.6,.1,.78],[.08,-.8,.58],[.03,-.72,-.68],[-.06,-.9,.42],[-.02,-.75,-.65]),
  hurt:P([-34,16,10],[-32,14],[.8,.45,.55],[.55,.5,.7],[-.85,.5,.35],[-.5,.75,.5],[.32,-.62,.72],[.2,-.5,.55],[-.22,-.85,.42],[-.16,-.9,-.1],40),
  pull:P([-10,30,0],[4,-14],[.4,.1,.92],[.1,.12,.98],[-.62,.0,-.5],[-.42,.35,.82],[.24,-.5,.82],[.08,-.8,-.55],[-.24,-.9,-.2],[-.1,-.6,-.78]),
  stand:P([-2,0,0],[0,0],[.42,-.88,.1],[.3,-.84,.42],[-.42,-.88,.1],[-.3,-.84,.42],[.16,-.98,.06],[.10,-.99,-.05],[-.14,-.98,.02],[-.08,-.99,-.05],0)};
const X_=V3(1,0,0),Y_=V3(0,1,0),Z_=V3(0,0,1),D2=Math.PI/180;
class Figure{
  constructor(data){this.j={};for(const k in data.j)this.j[k]=V3(...data.j[k]);this.B=BN.map(()=>new THREE.Matrix4());this.q={};this.w={};this.d=POSES.spread.d.map(a=>V3(...a).normalize());this.bend=V3();this.head=[0,0];this.toe=50;this.root=Qn();this.pos=V3();
    const g=this.geo=new THREE.BufferGeometry(),A=(n,a,z,nn)=>g.setAttribute(n,new THREE.BufferAttribute(a,z,nn));A('position',Float32Array.from(b64(data.p,Int16Array),v=>v/1e4),3);A('normal',b64(data.n,Int8Array),3);g.attributes.normal.normalized=true;A('col',b64(data.c,Uint8Array),4,true);A('bi',Float32Array.from(b64(data.b,Uint8Array)),4);A('bw',b64(data.w,Uint8Array),4,true);g.setIndex(new THREE.BufferAttribute(b64(data.i,Uint16Array),1));this.scale=1}
  to(list,k){ // list: [[pose,weight],...]; k: how far to go this frame
    const t=this._t||(this._t=V3());for(let i=0;i<8;i++){t.set(0,0,0);for(const[p,w]of list){const a=p.d[i];t.x+=a[0]*w;t.y+=a[1]*w;t.z+=a[2]*w}this.d[i].lerp(t.normalize(),k).normalize()}
    let b=[0,0,0],h=[0,0],o=0;for(const[p,w]of list){for(let i=0;i<3;i++)b[i]+=p.bend[i]*w;h[0]+=p.head[0]*w;h[1]+=p.head[1]*w;o+=p.toe*w}this.bend.lerp(t.set(...b),k);this.head[0]+=(h[0]-this.head[0])*k;this.head[1]+=(h[1]-this.head[1])*k;this.toe+=(o-this.toe)*k}
  // aim: {arm:'L'|'R', dir: where in the world, k: how much}
  solve(aims,look){const{j,q,w}=this,E=(p,y,r)=>Qn().setFromEuler(new THREE.Euler(p*D2,y*D2,r*D2,'YXZ')),b=this.bend,s=this.scale;
    q.hips=this.root.clone();q.spine=q.hips.clone().multiply(E(b.x*.5,b.y*.5,b.z*.5));q.chest=q.spine.clone().multiply(E(b.x*.5,b.y*.5,b.z*.5));q.neck=q.chest.clone().multiply(E(this.head[0]*.4,this.head[1]*.4,0));q.head=q.neck.clone().multiply(E(this.head[0]*.6,this.head[1]*.6,0));
    if(look){const l=look.clone().applyQuaternion(q.chest.clone().invert()).normalize();if(l.z>-.2){const yaw=clamp(Math.atan2(l.x,l.z),-1.1,1.1),pit=clamp(-Math.asin(clamp(l.y,-1,1)),-.9,.7);q.head.slerp(q.chest.clone().multiply(E(pit/D2,yaw/D2,0)),.75);q.neck.slerp(q.head,.3)}}
    const inv=q.chest.clone().invert(),L=(n,rest,dir,base)=>{q[n]=q[base].clone().multiply(Qn().setFromUnitVectors(rest,dir))},R=V3(-1,0,0),dn=V3(0,-1,0);
    [['L',X_,0],['R',R,2]].forEach(([k,r,o])=>{let u=this.d[o].clone(),f=this.d[o+1].clone();for(const a of aims||[])if(a.arm===k){const t=a.dir.clone().applyQuaternion(inv).normalize();u.lerp(t.clone().addScaledVector(V3(k==='L'?.22:-.22,-.12,-.1),1),a.k).normalize();f.lerp(t.clone().addScaledVector(V3(k==='L'?-.1:.1,.06,.05),1),a.k).normalize()}L('arm'+k,r,u,'chest');L('fore'+k,r,f,'chest');q['hand'+k]=q['fore'+k].clone()});
    [['L',4],['R',6]].forEach(([k,o])=>{L('thigh'+k,dn,this.d[o],'hips');L('shin'+k,dn,this.d[o+1],'hips');q['foot'+k]=q['shin'+k].clone().multiply(E(this.toe,0,0))});
    w.hips=this.pos.clone();const at=(n,p)=>{w[n]=j[n].clone().sub(j[p]).multiplyScalar(s).applyQuaternion(q[p]).add(w[p])};
    at('spine','hips');at('chest','spine');at('neck','chest');at('head','neck');for(const k of'LR'){at('arm'+k,'chest');at('fore'+k,'arm'+k);at('hand'+k,'fore'+k);at('thigh'+k,'hips');at('shin'+k,'thigh'+k);at('foot'+k,'shin'+k)}
    const S=V3(s,s,s),T=new THREE.Matrix4();BN.forEach((n,i)=>{this.B[i].compose(w[n],q[n],n==='head'?V3(s,s,s).multiplyScalar(this.big||1):S).multiply(T.makeTranslation(-j[n].x,-j[n].y,-j[n].z))})}
  point(bone,p){return p.clone().sub(this.j[bone]).multiplyScalar(this.scale*(bone==='head'?this.big||1:1)).applyQuaternion(this.q[bone]).add(this.w[bone])}
  grip(k){return this.point('hand'+k,this.j['hand'+k].clone().add(V3(k==='L'?.06:-.06,-.02,0)))}
}
class Cloth{ // cols x rows of points; the first row is sewn to a bone
  constructor(o){Object.assign(this,{wide:0,stiff:.0,drag:2.2,taper:1,kind:3,tag:0},o);const c=o.sew.length,r=this.rows,n=c*r;this.c=c;this.p=Array.from({length:n},()=>V3());this.o=this.p.map(p=>p.clone());this.fresh=true;
    const g=this.geo=new THREE.BufferGeometry(),A=(k,a,z,nn)=>{const b=new THREE.BufferAttribute(a,z,nn);g.setAttribute(k,b);return b};this.P=A('position',new Float32Array(n*3),3);this.N=A('normal',new Float32Array(n*3),3);const C=new Uint8Array(n*4),U=new Float32Array(n*2),I=[];
    for(let y=0;y<r;y++)for(let x=0;x<c;x++){const i=y*c+x,k=o.stripe&&Math.floor(y/o.stripe)%2?hex(o.col2):hex(o.col);C.set([...k,this.tag],i*4);U.set([x*(o.stitch||4),y*(o.stitchY||3)],i*2);if(x<c-1&&y<r-1)I.push(i,i+1,i+c,i+1,i+c+1,i+c)}
    A('col',C,4,true);A('uv',U,2);A('info',new Float32Array(n*4).fill(0),4);g.setIndex(I);g.boundingSphere=new THREE.Sphere(V3(),1e9)}
  step(fig,vel,dt,time){const{c,rows:r,p,o}=this,seg=this.len/(r-1),sew=this.sew.map(a=>fig.point(this.bone,V3(...a)));if(this.fresh||sew[0].distanceTo(p[0])>6){this.fresh=false;for(let y=0;y<r;y++)for(let x=0;x<c;x++){p[y*c+x].copy(sew[x]).add(V3(0,-.5,-.85).multiplyScalar(seg*y));o[y*c+x].copy(p[y*c+x])}}
    const n=3,h=dt/n,wind=V3().copy(vel).multiplyScalar(-1);if(h<=0)return;for(let k=0;k<n;k++){const f=(k+1)/n;for(let i=0;i<p.length;i++){if(i<c){p[i].lerp(sew[i],f);continue}const y=Math.floor(i/c),v=p[i].clone().sub(o[i]).divideScalar(h);o[i].copy(p[i]);const a=time*9+y*1.1+(i%c)*.4,ww=wind.clone().multiplyScalar(.0).sub(v).multiplyScalar(this.drag);ww.y-=9;const sp=vel.length();ww.x+=Math.sin(a)*sp*.75;ww.y+=Math.cos(a*.83)*sp*.65;v.addScaledVector(ww,h);v.clampLength(0,60);p[i].addScaledVector(v,h)}
      for(let it=0;it<5;it++){const link=(a,b,L)=>{const d=p[b].clone().sub(p[a]),l=d.length()||1e-4,m=(l-L)/l,fa=a<c?0:1,fb=b<c?0:1;if(!fa&&!fb)return;d.multiplyScalar(m/(fa+fb));if(fa)p[a].add(d);if(fb)p[b].sub(d)};
        for(let y=0;y<r;y++)for(let x=0;x<c;x++){const i=y*c+x;if(y)link(i-c,i,seg);if(x){const L=sew[x].distanceTo(sew[x-1])*(1+(this.taper-1)*y/(r-1));link(i-1,i,L)}}
        const hb=fig.w.spine,cb=fig.point('chest',fig.j.chest.clone().add(V3(0,.12,0)));for(let i=c;i<p.length;i++)for(const[q,R]of[[hb,this.fat||.15],[cb,this.fat||.17],[fig.w.hips,this.fat||.15]]){const d=p[i].clone().sub(q),l=d.length();if(l<R*fig.scale)p[i].addScaledVector(d,(R*fig.scale-l)/(l||1))}}}
    const P=this.P.array,N=this.N.array,a=V3(),b=V3();for(let y=0;y<r;y++)for(let x=0;x<c;x++){const i=y*c+x;p[i].toArray(P,i*3);a.copy(p[y*c+Math.min(x+1,c-1)]).sub(p[y*c+Math.max(x-1,0)]);b.copy(p[Math.max(y-1,0)*c+x]).sub(p[Math.min(y+1,r-1)*c+x]);a.cross(b).normalize().toArray(N,i*3)}this.P.needsUpdate=this.N.needsUpdate=true}
}
const arc=(n,a0,a1,rx,rz,y,z=0,dy=0)=>Array.from({length:n},(_,i)=>{const t=(i/(n-1)*2-1),a=a0+(a1-a0)*i/(n-1);return[Math.sin(a)*rx,y+dy*Math.abs(t),-Math.cos(a)*rz+z]});
const DRESS={ // cloth for each person; heights are those of the body at rest
  comic:[j=>[{bone:'chest',sew:[[-.06,j.neck.y+.02,-.07],[.02,j.neck.y+.0,-.085]],rows:12,len:1.5,col:'#ffd21f',taper:1.7},{bone:'chest',sew:[[.03,j.neck.y+.02,-.075],[.09,j.neck.y+.01,-.055]],rows:10,len:1.15,col:'#f4f1e4',taper:1.8}],j=>[{bone:'head',sew:[[-.03,j.head.y+.16,-.115],[.0,j.head.y+.12,-.115]],rows:9,len:.85,col:'#191421',taper:1.6},{bone:'head',sew:[[.0,j.head.y+.15,-.115],[.03,j.head.y+.11,-.115]],rows:8,len:.7,col:'#191421',taper:1.6}]],
  noir:[j=>[{bone:'hips',sew:arc(13,-2.55,2.55,.172,.16,j.hips.y-.10),rows:6,len:.62,col:'#a99a80',taper:1.55,drag:1.6},{bone:'chest',sew:[[-.1,j.neck.y+.0,-.085],[.03,j.neck.y+.01,-.10]],rows:13,len:1.7,col:'#2f7bff',tag:2,taper:1.35}],j=>[{bone:'chest',sew:arc(9,-1.45,1.45,.15,.105,j.neck.y-.01),rows:9,len:1.18,col:'#141318',col2:'#c9152c',back:2,taper:3.1,drag:1.9}]],
  summer:[j=>[{bone:'head',sew:arc(5,-1.6,1.6,.05,.03,j.head.y+.235,-.105),rows:10,len:.85,col:'#3a2440',taper:1.9,fat:.13},{bone:'chest',sew:[[-.09,j.hips.y+.2,-.24],[-.06,j.hips.y+.2,-.24]],rows:8,len:.6,col:'#ff8a3c'},{bone:'chest',sew:[[.06,j.hips.y+.2,-.24],[.09,j.hips.y+.2,-.24]],rows:8,len:.52,col:'#ff8a3c'}],j=>[{bone:'hips',sew:arc(9,-1.35,1.35,.155,.14,j.hips.y+.045),rows:6,len:.46,col:'#e8322b',taper:1.45},{bone:'head',sew:[[-.02,j.head.y+.18,-.115],[.02,j.head.y+.17,-.115]],rows:8,len:.5,col:'#2b2f45'}]],
  yarn:[j=>[{bone:'chest',sew:[[-.09,j.neck.y+.02,-.13],[0,j.neck.y+.02,-.14],[.06,j.neck.y+.02,-.135]],rows:14,len:1.35,col:'#f4ecd8',col2:'#2f6fd0',stripe:2,kind:8,stitch:2,stitchY:2.6,taper:1.15}],j=>[{bone:'chest',sew:[[-.06,j.neck.y+.02,-.13],[0,j.neck.y+.02,-.14],[.09,j.neck.y+.02,-.135]],rows:14,len:1.35,col:'#d8392f',col2:'#f6d9a0',stripe:2,kind:8,stitch:2,stitchY:2.6,taper:1.15}]]};
