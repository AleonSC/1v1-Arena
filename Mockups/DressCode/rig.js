'use strict';
// A mannequin in a robe: skeleton, chrome body, robe, and the loose cloth on it.
const T3=THREE,V=(x=0,y=0,z=0)=>new T3.Vector3(x,y,z),QN=()=>new T3.Quaternion(),D2R=Math.PI/180,AX=V(1,0,0),AY=V(0,1,0),AZ=V(0,0,1);
const cl01=x=>x<0?0:x>1?1:x,sm=(a,b,x)=>{x=cl01((x-a)/(b-a));return x*x*(3-2*x)},lerp=(a,b,k)=>a+(b-a)*k;
const euler=([p,y,r])=>new T3.Quaternion().setFromEuler(new T3.Euler(p*D2R,y*D2R,r*D2R,'YXZ'));
const hash=(x,y)=>{const s=Math.sin(x*127.1+y*311.7)*43758.5453;return s-Math.floor(s)};
const noise=(x,y)=>{const i=Math.floor(x),j=Math.floor(y),f=x-i,g=y-j,u=f*f*(3-2*f),v=g*g*(3-2*g);return lerp(lerp(hash(i,j),hash(i+1,j),u),lerp(hash(i,j+1),hash(i+1,j+1),u),v)};
// a smooth curve through [x,y] points
const curve=pts=>x=>{let i=0;while(i<pts.length-2&&x>pts[i+1][0])i++;const[a,b]=[pts[i],pts[i+1]],k=cl01((x-a[0])/(b[0]-a[0])),p=pts[Math.max(0,i-1)],n=pts[Math.min(pts.length-1,i+2)],h=b[0]-a[0],m0=(b[1]-p[1])/((b[0]-p[0])||1)*h,m1=(n[1]-a[1])/((n[0]-a[0])||1)*h,k2=k*k,k3=k2*k;return(2*k3-3*k2+1)*a[1]+(k3-2*k2+k)*m0+(-2*k3+3*k2)*b[1]+(k3-k2)*m1};
const B={pel:0,spi:1,che:2,nec:3,hea:4,uaL:5,faL:6,haL:7,uaR:8,faR:9,haR:10,thL:11,shL:12,foL:13,thR:14,shR:15,foR:16,swL:17,swR:18,
 // halfway in each joint, so that cloth keeps its width there; and the wide ends of trousers
 elL:19,elR:20,knL:21,knR:22,hpL:23,hpR:24,sdL:25,sdR:26,hmL:27,hmR:28},NB=29;
const UA=.285,FA=.265,TH=.42,SH=.42;
// half of the shortest turn from a to b
const halfway=(a,b)=>{const h=a.clone().add(b);if(h.lengthSq()<1e-6)return QN();return QN().setFromUnitVectors(a,h.normalize().add(a).normalize())};
// how much each side of a joint, and the bone in the middle of it, holds: x from 0 to 1 across it
const joint=(x,a,m,b)=>[[a,Math.max(0,1-2*x)],[m,1-Math.abs(2*x-1)],[b,Math.max(0,2*x-1)]];
// ---------- skeleton: a pose becomes a matrix per bone
class Skel{
 constructor(){this.m=Array.from({length:NB},()=>new T3.Matrix4());this.j={};this.sw=[V(0,-1,0),V(0,-1,0)];this.sv=[V(),V()]}
 set(i,p,q){this.m[i].compose(p,q,Skel.one)}
 frame(dir,front){const y=dir.clone().negate(),z=front.clone().addScaledVector(y,-front.dot(y));if(z.lengthSq()<1e-6)z.set(0,0,1).addScaledVector(y,-y.z);z.normalize();const x=y.clone().cross(z);return QN().setFromRotationMatrix(new T3.Matrix4().makeBasis(x,y,z))}
 ik(a,t,l1,l2,pole){const d=t.clone().sub(a);let L=d.length()||1e-5;const D=d.multiplyScalar(1/L);L=Math.min(L,(l1+l2)*.9985);L=Math.max(L,Math.abs(l1-l2)+.06);const c=(l1*l1+L*L-l2*l2)/(2*L),h=Math.sqrt(Math.max(0,l1*l1-c*c)),p=pole.clone().addScaledVector(D,-pole.dot(D));if(p.lengthSq()<1e-6)p.set(0,0,1).addScaledVector(D,-D.z);p.normalize();return{e:a.clone().addScaledVector(D,c).addScaledVector(p,h),t:a.clone().addScaledVector(D,L),p}}
 // P pose, at place (V), f facing, S size, feet: [{p,q}] in the world
 solve(P,at,f,S,feet,dt){const Q=QN().setFromAxisAngle(AY,f),J=this.j,w=a=>V(a[0],a[1],a[2]).multiplyScalar(S).applyQuaternion(Q).add(at),dirw=a=>V(a[0],a[1],a[2]).applyQuaternion(Q);
  const qp=Q.clone().multiply(euler(P.hr)),qc=Q.clone().multiply(euler(P.c)),qs=qp.clone().slerp(qc,.5);let qh=Q.clone().multiply(euler(P.d));const an=qh.angleTo(qc);if(an>1.25)qh=qc.clone().slerp(qh,1.25/an);
  const pel=w(P.h),hip=s=>V(s*.095,-.02,0).multiplyScalar(S).applyQuaternion(qp).add(pel);
  for(let n=0;n<3;n++)feet.forEach((F,i)=>{if(!F.down)return;const h=hip(i?-1:1),d=F.p.clone().sub(h),L=d.length(),m=(TH+SH)*S*.985;if(L>m)pel.addScaledVector(d,(L-m)/L*.8)});
  const up=(p,q,x,y,z)=>V(x,y,z).multiplyScalar(S).applyQuaternion(q).add(p),spi=up(pel,qp,0,.10,0),che=up(spi,qs,0,.17,0),nec=up(che,qc,0,.28,-.01),qn=qc.clone().slerp(qh,.5),hea=up(nec,qn,0,.07,.005);
  Skel.one.setScalar(S);this.set(B.pel,pel,qp);this.set(B.spi,spi,qs);this.set(B.che,che,qc);this.set(B.nec,nec,qn);this.set(B.hea,hea,qh);J.pel=pel;J.che=che;J.hea=hea;J.qp=qp;J.qc=qc;J.head=up(hea,qh,0,.12,.02);
  for(const i of[0,1]){const s=i?-1:1,k=i?'R':'L',H=w(P[k]),sh=up(che,qc,s*.185,.20,0),r=H.clone().sub(sh),L=r.length()/S;if(!P.straight)sh.addScaledVector(r,cl01((L-.42)/.16)*.055/L);
   const a=this.ik(sh,H,UA*S,FA*S,dirw(P[i?'re':'le'])),up1=a.e.clone().sub(sh).normalize(),fo=a.t.clone().sub(a.e).normalize(),fr=a.p.clone().negate(),q1=this.frame(up1,fr),q2=this.frame(fo,fr);
   this.set(B['ua'+k],sh,q1);this.set(B['fa'+k],a.e,q2);this.set(B['el'+k],a.e,q1.clone().slerp(q2,.5));this.set(B['sd'+k],sh,qc.clone().multiply(halfway(V(s*.7071,-.7071,0),up1.clone().applyQuaternion(qc.clone().invert()))));const[be,tw]=P[i?'rw':'lw'];const qw=q2.clone().multiply(QN().setFromAxisAngle(AY,tw*D2R)).multiply(QN().setFromAxisAngle(AX,be*D2R));this.set(B['ha'+k],a.t,qw);J['sh'+k]=sh;J['el'+k]=a.e;J['ha'+k]=up(a.t,qw,0,-.075,0);J['wr'+k]=a.t;
   // the hanging part of a wide sleeve swings on its own
   const sw=this.sw[i],sv=this.sv[i],mid=a.e.clone().lerp(a.t,.75);if(this.lm&&dt>0){const vel=mid.clone().sub(this.lm[i]).divideScalar(dt);sv.addScaledVector(V(0,-1,0).sub(sw),dt*95).addScaledVector(vel.clampLength(0,9),-dt*5.5).multiplyScalar(Math.exp(-7*dt));sw.addScaledVector(sv,dt);sw.normalize()}(this.nm=this.nm||[])[i]=mid;
   const dr=sw.clone().addScaledVector(fo,-sw.dot(fo));if(dr.lengthSq()<.02)dr.addScaledVector(fr,-.2);dr.normalize();this.set(B['sw'+k],a.e,this.frame(fo,dr.clone().negate()));
   const h=hip(s),F=feet[i],g=this.ik(h,F.p,TH*S,SH*S,dirw(P[i?'rk':'lk'])),q3=this.frame(g.e.clone().sub(h).normalize(),g.p),q4=this.frame(g.t.clone().sub(g.e).normalize(),g.p);this.set(B['th'+k],h,q3);this.set(B['sh'+k],g.e,q4);this.set(B['fo'+k],g.t,F.q);this.set(B['kn'+k],g.e,q3.clone().slerp(q4,.5));
   {const td=g.e.clone().sub(h).normalize(),sd=g.t.clone().sub(g.e).normalize(),dn=V(0,-1,0);this.set(B['hp'+k],h,qp.clone().multiply(halfway(V(0,-1,0),td.applyQuaternion(qp.clone().invert()))));this.set(B['hm'+k],g.e,this.frame(sd.clone().addScaledVector(dn.addScaledVector(sd,-dn.dot(sd)),.25).normalize(),g.p))}
   J['hi'+k]=h;J['kn'+k]=g.e;J['an'+k]=g.t;J['fo'+k]=V(0,-.03*S,.09*S).applyQuaternion(F.q).add(g.t)}
  this.lm=[this.nm[0].clone(),this.nm[1].clone()]}
}
Skel.one=V(1,1,1);
// the pose the shapes are made in: arms at 45 degrees, arms and legs straight (the shoulders where they are at rest: reaching pulls them out)
const BIND=(()=>{const s=new Skel(),p=full({}),a=.7071;Object.assign(p,{h:[0,.95,0],hr:[0,0,0],c:[0,0,0],d:[0,0,0],L:[.185+a*.56,1.42-a*.56,0],R:[-.185-a*.56,1.42-a*.56,0],le:[0,0,-1],re:[0,0,-1],lk:[0,0,1],rk:[0,0,1],lw:[0,0],rw:[0,0],straight:true});const feet=[1,-1].map(k=>({p:V(k*.095,.0915,0),q:QN(),down:false}));s.solve(p,V(),0,1,feet,0);
 // the sleeve bones hang toward the body in this pose
 for(const i of[0,1]){const k=i?-1:1,d=V(k*a,-a,0),e=s.j[i?'elR':'elL'],dr=V(-k*a,-a,0);s.set(i?B.swR:B.swL,e,s.frame(d,dr.negate()))}return s})();
const INV=BIND.m.map(m=>m.clone().invert());
// ---------- shapes
// a sheet: fn(u,v) gives {p:[x,y,z],w:[[bone,weight]..]}
function sheet(nu,nv,fn,o={}){const pos=[],uv=[],si=[],sw=[],ix=[];for(let j=0;j<=nv;j++)for(let i=0;i<=nu;i++){const u=i/nu,v=j/nv,r=fn(u,v);pos.push(...r.p);uv.push(...(r.t||[u,v]));const w=r.w.slice().sort((a,b)=>b[1]-a[1]).slice(0,4),s=w.reduce((a,b)=>a+b[1],0)||1;for(let k=0;k<4;k++){si.push(w[k]?w[k][0]:0);sw.push(w[k]?w[k][1]/s:0)}}
 const N=nu+1;for(let j=0;j<nv;j++)for(let i=0;i<nu;i++){const a=j*N+i,b=a+1,c=a+N,d=c+1;o.flip?ix.push(a,c,b,b,c,d):ix.push(a,b,c,b,d,c)}
 const g=new T3.BufferGeometry();g.setAttribute('position',new T3.Float32BufferAttribute(pos,3));g.setAttribute('uv',new T3.Float32BufferAttribute(uv,2));g.setAttribute('skinIndex',new T3.Uint16BufferAttribute(si,4));g.setAttribute('skinWeight',new T3.Float32BufferAttribute(sw,4));g.setIndex(ix);g.computeVertexNormals();
 if(o.closed){const n=g.attributes.normal;for(let j=0;j<=nv;j++){const a=j*N,b=a+nu,x=n.getX(a)+n.getX(b),y=n.getY(a)+n.getY(b),z=n.getZ(a)+n.getZ(b),l=Math.hypot(x,y,z)||1;n.setXYZ(a,x/l,y/l,z/l);n.setXYZ(b,x/l,y/l,z/l)}}return g}
function merge(gs){const g=new T3.BufferGeometry(),ix=[];let n=0;for(const k of['position','normal','uv','skinIndex','skinWeight']){const s=gs[0].attributes[k].itemSize,A=k==='skinIndex'?Uint16Array:Float32Array,a=new A(gs.reduce((q,h)=>q+h.attributes[k].array.length,0));let o=0;for(const h of gs){a.set(h.attributes[k].array,o);o+=h.attributes[k].array.length}g.setAttribute(k,new T3.BufferAttribute(a,s))}for(const h of gs){for(const i of h.index.array)ix.push(i+n);n+=h.attributes.position.count}g.setIndex(ix);return g}
const one=b=>()=>[[b,1]];
// noise that closes round a tube, and folds in cloth: soft puffs with sharp creases between them, slanting, some deep and some hardly there
const round=(u,q,fu,fq,s)=>{const a=u*2*Math.PI;return noise(40+s*7+fu*Math.cos(a),60+s*13+fu*Math.sin(a)+q*fq)};
const folds=(u,q,many,s)=>{const a=u*2*Math.PI,ph=q*many+1.5*Math.sin(a+s*2.1)+.6*Math.sin(2*a+s)+4.5*(round(u,q,1.1,many*.11,s)-.5),deep=round(u,q,.9,many*.17,s+3);return(Math.abs(Math.sin(ph))**.7-.62)*(.25+1.7*deep*deep)};
// tube along a line of [centre, half width, half depth], axes x and z
function tube(nu,rings,w,o={}){const n=rings.length-1;return sheet(nu,n*(o.sub||3),(u,v)=>{const q=k=>curve(rings.map((r,i)=>[i/n,r[k]]))(v),a=u*2*Math.PI,s=Math.sin(a),c=Math.cos(a),e=o.sq||1,S=Math.sign(s)*Math.abs(s)**e,C=Math.sign(c)*Math.abs(c)**e;return{p:[q(0)+S*q(3),q(1),q(2)+C*(C>0?q(4):(rings[0].length>5?q(5):q(4)))],w:w(v,[q(0),q(1),q(2)])}},{closed:true,flip:!!o.flip})}
const xf=(g,m)=>{g.applyMatrix4(m);return g};
const capsule=(a,b,r,r2,bone)=>{const d=V(...b).sub(V(...a)),L=d.length(),rs=[];for(let i=0;i<=4;i++){const t=i/4*Math.PI/2;rs.push([0,-r*Math.cos(t),0,Math.max(.0005,r*Math.sin(t)),Math.max(.0005,r*Math.sin(t))])}for(let i=0;i<=4;i++){const t=i/4*Math.PI/2;rs.push([0,L+r2*Math.sin(t),0,Math.max(.0005,r2*Math.cos(t)),Math.max(.0005,r2*Math.cos(t))])}return xf(tube(10,rs,one(bone),{sub:1,flip:false}),new T3.Matrix4().compose(V(...a),QN().setFromUnitVectors(AY,d.normalize()),V(1,1,1)))};
function chromeParts(lite){const g=[],a=.7071;
 // head: a face that is only hinted at: brow, eye hollows, nose, cheekbones, mouth, chin and jaw. rings [x,y,z,half width,front,back]
 const skull=tube(lite?14:72,[[0,1.555,.030,.002,.002,.002],[0,1.557,.030,.024,.030,.026],[0,1.575,.024,.042,.055,.048],[0,1.605,.017,.054,.068,.068],[0,1.645,.012,.063,.074,.086],[0,1.690,.008,.071,.079,.097],[0,1.735,.004,.0745,.080,.102],[0,1.780,0,.070,.073,.095],[0,1.815,-.004,.053,.054,.070],[0,1.834,-.006,.029,.030,.037],[0,1.838,-.006,.002,.002,.002]],one(B.hea),{sub:lite?1:9});
 if(!lite){const p=skull.attributes.position,bell=(x,w)=>Math.exp(-x*x/w/w);
  for(let i=0;i<p.count;i++){let x=p.getX(i),y=p.getY(i),z=p.getZ(i);const ax=Math.abs(x),f=sm(.0,.055,z);
   const nose=sm(1.722,1.672,y)*sm(1.648,1.664,y);
   z+=f*(.0045*bell(y-1.728,.013)*bell(ax-.024,.030)-.0105*bell(y-1.704,.0145)*bell(ax-.030,.0165)+(.004+.0165*nose)*bell(ax,.0085+.0065*nose)*sm(1.735,1.70,y)*sm(1.640,1.660,y)+.0055*bell(y-1.672,.017)*bell(ax-.043,.017)-.0045*bell(y-1.640,.010)*bell(ax-.034,.018)+.0035*bell(y-1.630,.009)*bell(ax,.020)-.0042*bell(y-1.6225,.0032)*bell(ax,.021)+.0032*bell(y-1.614,.007)*bell(ax,.015)-.0025*bell(y-1.601,.006)*bell(ax,.022)+.0070*bell(y-1.580,.014)*bell(ax,.019));
   x*=1-.055*bell(y-1.722,.022)*sm(.02,.06,z)+.05*bell(y-1.612,.020)*bell(z-.012,.030);
   // a flat round plate where an ear would be
   const e=Math.hypot(y-1.692,(z+.004)*.95);if(ax>.05)x+=Math.sign(x)*.0045*sm(.023,.019,e)*(1-.5*sm(.012,.008,e));
   p.setXYZ(i,x,y,z)}
  skull.computeVertexNormals();
  {const n=skull.attributes.normal,N=73;for(let j=0;j*N<n.count;j++){const a=j*N,b=a+72,v=V().fromBufferAttribute(n,a).add(V().fromBufferAttribute(n,b)).normalize();n.setXYZ(a,v.x,v.y,v.z);n.setXYZ(b,v.x,v.y,v.z)}}}
 g.push(skull);
 g.push(tube(lite?8:28,[[0,1.42,-.022,.092,.070],[0,1.465,-.018,.069,.060],[0,1.51,-.010,.057,.054],[0,1.55,-.002,.053,.052],[0,1.60,.003,.051,.052]],v=>[[B.che,1-sm(.15,.5,v)],[B.nec,sm(.15,.5,v)*(1-sm(.65,1,v))],[B.hea,sm(.65,1,v)]]));
 for(const s of[1,-1]){const k=s>0?'L':'R',fa=B['fa'+k],ha=B['ha'+k],fo=B['fo'+k],sh=B['sh'+k];
  // forearm and hand are made hanging straight down from the wrist, then turned to 45 degrees
  const wr=BIND.j['wr'+k],M=BIND.m[ha].clone();
  if(lite)g.push(xf(tube(7,[[0,.255,0,.040,.040],[0,.18,0,.041,.038],[0,.08,0,.030,.028],[0,0,0,.023,.027],[0,-.02,0,.024,.030]],one(fa),{sub:1}),BIND.m[fa].clone().setPosition(wr)));
  // the whole arm, so that nothing ends in the open where the sleeve is short or the elbow bends
  else g.push(xf(tube(20,[[0,.475,0,.002,.002],[0,.470,0,.026,.026],[0,.44,0,.037,.038],[0,.37,0,.037,.039],[0,.30,0,.033,.033],[0,.265,0,.033,.034],[0,.23,0,.036,.035],[0,.18,0,.040,.037],[0,.08,0,.030,.028],[0,0,0,.022,.027],[0,-.02,0,.0225,.029]],(v,c)=>joint(sm(.265+.05,.265-.05,c[1]),B['ua'+k],B['el'+k],fa),{sub:3}),BIND.m[fa].clone().setPosition(wr)));
  // foot
  const X=s*.095;g.push(tube(lite?7:18,lite?[[X,.42,-.004,.047,.048],[X,.34,-.012,.052,.056],[X,.24,-.008,.043,.046],[X,.14,0,.030,.034],[X,.09,.002,.031,.038],[X,.06,0,.033,.046],[X,.03,0,.034,.050],[X,.012,0,.030,.046]]:[[X,.375,-.008,.002,.002],[X,.37,-.008,.030,.032],[X,.34,-.012,.050,.054],[X,.24,-.008,.043,.046],[X,.14,0,.030,.034],[X,.09,.002,.031,.038],[X,.06,0,.033,.046],[X,.03,0,.034,.050],[X,.012,0,.030,.046]],v=>[[sh,1-sm(.55,.72,v)],[fo,sm(.55,.72,v)]],{sub:lite?1:2}));
  const toe=(z,w,h,y)=>[X,z,-y,w,h];const ft=tube(lite?8:20,[toe(-.062,.003,.003,.035),toe(-.055,.024,.024,.034),toe(-.02,.032,.040,.046),toe(.04,.036,.040,.044),toe(.10,.043,.026,.032),toe(.145,.045,.019,.024),toe(.178,.036,.014,.018),toe(.19,.004,.003,.016)],one(fo),{sub:lite?1:2,sq:.85});ft.applyMatrix4(new T3.Matrix4().makeRotationX(Math.PI/2));ft.computeVertexNormals();g.push(ft);
 }return g}
// a tube along points, with a round end. radii: at both ends. knots: where it is thicker, 0 to 1 along
function along(ps,r0,r1,knots,bone,nu=10){const n=ps.length-1,T=ps.map((p,i)=>ps[Math.min(n,i+1)].clone().sub(ps[Math.max(0,i-1)]).normalize());let L=[0];for(let i=1;i<=n;i++)L.push(L[i-1]+ps[i].distanceTo(ps[i-1]));
 return sheet(nu,n,(u,v)=>{const i=Math.round(v*n),t=L[i]/L[n],left=L[n]-L[i],a=u*2*Math.PI;let r=lerp(r0,r1,t);for(const k of knots)r*=1+.09*Math.exp(-(((t-k)/.07)**2));if(left<r)r=Math.max(.0004,Math.sqrt(Math.max(0,r*r-(r-left)**2)));const N=T[i].clone().cross(AZ).normalize(),Z=N.clone().cross(T[i]);return{p:ps[i].clone().addScaledVector(Z,Math.cos(a)*r).addScaledVector(N,Math.sin(a)*r).toArray(),w:[[bone,1]]}},{closed:true})}
// how far each finger is bent at its three joints: a fist, a claw, open. One shape for each, all with the same corners, so that a hand can go from one to the next
const CURL=[[76,176,246],[30,88,128],[3,11,19]];
function hand(k,open){const s=k==='L'?1:-1,x=-s,b=B['ha'+k],g=[],mix=t=>open<.5?t[0]+(t[1]-t[0])*open*2:t[1]+(t[2]-t[1])*(open*2-1);
 g.push(tube(20,[[0,.005,0,.0215,.026],[0,-.02,0,.0225,.032],[x*.001,-.045,.001,.0215,.040],[0,-.068,0,.0185,.0425],[0,-.086,0,.0155,.0415],[0,-.097,0,.0095,.036],[0,-.100,0,.001,.02]],one(b),{sub:3,sq:.8,flip:true}));
 for(let i=0;i<4;i++){const z=.0315-i*.0208,l=[.93,1,.95,.78][i],r=[.0101,.0104,.0099,.0088][i],Ls=[.043*l,.027*l,.0235*l],turn=[0,1,2].map(j=>mix(CURL.map(c=>c[j]))*(1+(i-1.5)*.03)*D2R),ps=[V(0,-.078,z)];
  // the way turns gently round each joint
  const all=Ls[0]+Ls[1]+Ls[2],N=22,way=q=>{let t=turn[0]*sm(-.010,.006,q);t+=(turn[1]-turn[0])*sm(Ls[0]-.008,Ls[0]+.008,q);return t+(turn[2]-turn[1])*sm(Ls[0]+Ls[1]-.007,Ls[0]+Ls[1]+.007,q)};
  let p=V(0,-.088,z);for(let j=0;j<=N;j++){ps.push(p.clone());const q=(j+.5)/N*all,t=way(q),d=all/N;p=p.clone().add(V(x*Math.sin(t)*d,-Math.cos(t)*d,(open*.16*z/.03-.012*(1-open)*Math.sign(z))*d))}
  g.push(along(ps,r*1.06,r*.80,[(.010+Ls[0])/(all+.010),(.010+Ls[0]+Ls[1])/(all+.010)],b))}
 {const q=[[[x*.002,-.022,.024],[x*.022,-.046,.044],[x*.042,-.069,.043],[x*.054,-.087,.013]],[[x*.002,-.020,.024],[x*.018,-.042,.048],[x*.032,-.066,.061],[x*.046,-.094,.055]],[[0,-.018,.024],[x*.008,-.038,.050],[x*.013,-.064,.069],[x*.015,-.098,.080]]],P=[0,1,2,3].map(i=>V(...[0,1,2].map(c=>mix(q.map(o=>o[i][c]))))),c=new T3.CatmullRomCurve3(P);g.push(along(c.getSpacedPoints(16),.0150,.0098,[.42,.72],b))}
 return xf(merge(g),BIND.m[b])}
// the robe's body, as a surface other pieces are laid on
const TW=curve([[.88,.178],[.98,.168],[1.08,.160],[1.2,.178],[1.32,.200],[1.40,.198],[1.45,.165],[1.49,.108],[1.52,.078]]),TD=curve([[.88,.142],[.98,.132],[1.08,.126],[1.2,.140],[1.32,.146],[1.40,.128],[1.45,.105],[1.49,.080],[1.52,.070]]);
const tors=(u,y,o=0)=>{const a=(u-.5)*2*Math.PI,s=Math.sin(a),c=Math.cos(a),e=.86,W=TW(y)+o,D=TD(y)+o;return[Math.sign(s)*Math.abs(s)**e*W,y,Math.sign(c)*Math.abs(c)**e*D-.008]};
const torsW=y=>[[B.pel,1-sm(.96,1.08,y)],[B.spi,sm(.96,1.08,y)*(1-sm(1.12,1.28,y))],[B.che,sm(1.12,1.28,y)*(1-.5*sm(1.47,1.52,y))],[B.nec,.5*sm(1.47,1.52,y)]];
// where the lapels run: across the front, from the neck to the other hip
const LAP=t=>({u:s=>.5+s*(.23*(1-sm(0,.28,t))+.115*(1-t)*sm(0,.2,t)-.13*sm(.35,1,t)),y:1.525-.02*t-.50*t**1.12});
const TY0=.90,TY1=1.52;
function robeParts(R){const P={};const wr=(y,u)=>.0075*folds(u,y*1.0+.16*Math.sin(u*2*Math.PI),34,2.3)*(1-.75*sm(1.3,1.46,y))*(1+.7*sm(1.24,1.10,y));
 P.torso=[sheet(88,56,(u,v)=>{const y=lerp(TY0,TY1,v);return{p:tors(u,y,wr(y,u)),w:torsW(y)}},{closed:true,flip:false})];
 const strip=(fn,hw,o,n=40,tu=1)=>sheet(4,n,(a,t)=>{const c=fn(t),e=fn(Math.min(1,t+.01)),e0=fn(Math.max(0,t-.01));const d=[(e.u-e0.u)*1.0,(e.y-e0.y)],l=Math.hypot(...d)||1,k=(a-.5)*2*hw(t),u=c.u-d[1]/l*k,y=Math.min(TY1+.004,c.y+d[0]/l*k),rim=1-Math.abs(a-.5)*2;return{p:tors(u,y,o+.007*Math.min(1,rim*2.4)),w:torsW(y),t:[a,t*tu]}},{});
 P.trim=[];for(const s of[-1,1]){const f=LAP;P.trim.push(strip(t=>{const q=f(t);return{u:q.u(s),y:q.y}},t=>.030+.006*t,s>0?.013:.009))}
 // a collar that stands round the neck, from one lapel to the other
 P.trim.push(sheet(6,56,(a,t)=>{const u=(.725+t*.55)%1,up=Math.sin(Math.PI*Math.min(1,Math.max(0,t*1.0))),y=1.488+a*(.030+.026*up**.6),o=.010+.012*(1-a)+.004*Math.sin(a*Math.PI)-.006*a;return{p:tors(u,Math.min(y,1.52),o).map((v,i)=>i===1?y+.004:v),w:[[B.che,1-.45*a],[B.nec,.45*a]],t:[a,t]}},{}));
 // sash: a broad band round the waist, a cord over it
 const band=(y0,y1,o,n)=>sheet(56,6,(u,v)=>{const y=lerp(y0,y1,v)+.004*Math.sin(u*40+v*9);return{p:tors(u,y,o+.010*Math.sin(v*Math.PI)**.5+.002*Math.sin(v*22+u*6)),w:torsW(y),t:[u*n,v]}},{closed:true});
 P.sash=[band(1.00,1.125,.012,4)];P.cord=[band(1.045,1.080,.024,6)];
 // shoulder pieces: from the front of the waist, over the shoulder, down the back, wider than the shoulders at the top
 const W=R.wing;for(const s of[1,-1])(P.vest=P.vest||[]).push(sheet(10,40,(a,t)=>{const h=Math.sin(Math.PI*t),fr=Math.cos(Math.PI*t),y=1.0+.475*Math.min(1,h*1.18)**.8*1.0,in_=lerp(.055,.082,h),out=lerp(.135,W,sm(.45,.98,h)),x=lerp(in_,out,a),q=Math.min(1,x/(TW(Math.min(y,1.44))+.015)),D=(TD(Math.min(1.44,y))+.026)*Math.sqrt(Math.max(.18,1-q*q*.72)),z=Math.sign(fr)*Math.min(1,Math.abs(fr)*1.75)**.8*D-.008,yy=y+(h>.8?(-.045*a*a+.012*Math.sin(a*Math.PI))*sm(.8,1,h)+.016:0)+.012*sm(.5,1,h);const k=.72*a*sm(.7,1,h);return{p:[s*x,yy,z],w:[...torsW(y).map(([b,w])=>[b,w*(1-k)]),[s>0?B.sdL:B.sdR,k]],t:[s>0?a:a,t]}},{flip:s<0}));
 for(const s of[1,-1]){const k=s>0?'L':'R',a=.7071,sh=BIND.j['sh'+k],d=V(s*a,-a,0),dn=V(-s*a,-a,0),ua=B['ua'+k],fa=B['fa'+k],sw=B['sw'+k],S=R.sleeve,rr=curve(S.r),dl=S.droop?curve(S.droop):()=>0,L0=-.05,L1=S.len,sx=V(0,0,1);
  // inside: how far in from the cloth itself, for the turned edge
  const sleeve=(u,q,inside)=>{const an=u*2*Math.PI,c=Math.cos(an),z=Math.sin(an),loose=q>.02&&!(S.hard&&q>S.hard)?1:0,at=Math.exp(-(((q-UA)/.07)**2)),r=rr(q)*(1+(S.droop?.065+.05*at:.095+.075*at)*folds(u,q,S.droop?25:44,s>0?1.2:4.4)*loose*sm(.02,.07,q)*(S.droop?1-.55*sm(.36,.46,q):1))-inside,D=dl(q)*sm(-.15,1,c);const p=sh.clone().addScaledVector(d,q).addScaledVector(dn,c*r+D).addScaledVector(sx,z*r*(1-.45*cl01(dl(q)*6)*sm(-.2,.8,c)));
   const e=joint(sm(UA-.075,UA+.075,q),ua,B['el'+k],fa),t=joint(sm(-.05,.095,q),B.che,B['sd'+k],ua),b=S.droop?cl01(D/.05):0;return{p:p.toArray(),w:q<.12?t:[e[0],[e[1][0],e[1][1]*(1-b)],[fa,e[2][1]*(1-b)],[sw,(e[1][1]+e[2][1])*b]]}};
  (P.sleeve=P.sleeve||[]).push(sheet(40,64,(u,v)=>({...sleeve(u,lerp(L0,L1,v),0),t:[u,v]}),{closed:true,flip:s>0}),sheet(40,3,(u,v)=>({...sleeve(u,L1-.035*v*v,.006*Math.min(1,v*3)),t:[u,1-.05*v]}),{closed:true,flip:s>0}));
  const G=R.leg,lr=curve(G.r),X=s*.095,th=B['th'+k],sn=B['sh'+k];
  const leg=(u,y,inside)=>{const an=u*2*Math.PI,pl=G.pleat?Math.cos(an*G.pleat+.5*Math.sin(y*9))*.07*sm(.95,.5,y):0,at=Math.exp(-(((y-.51)/.07)**2)),wk=(G.pleat?.045+.05*at:.085+.05*at)*folds(u,y,G.pleat?26:34,s>0?2.7:5.9)*(y>(G.wrap||0)?1:0)*sm(.955,.90,y)*(G.pleat?1:sm(G.wrap,G.wrap+.05,y)),r=lr(y)*(1+pl+wk)-inside,ox=X*(1+(G.out||0)*sm(.9,.1,y));
   const h=joint(sm(.955,.79,y),B.pel,B['hp'+k],th),n=joint(sm(.61,.41,y),th,B['kn'+k],sn),m=G.pleat?sm(.40,.22,y):0;return{p:[ox+Math.sin(an)*r,y,Math.cos(an)*r-.004],w:y>.7?h:[n[0],n[1],[sn,n[2][1]*(1-m)],[B['hm'+k],n[2][1]*m]]}};
  (P.leg=P.leg||[]).push(sheet(48,64,(u,v)=>({...leg(u,lerp(.95,G.end,v),0),t:[u,v]}),{closed:true,flip:true}),sheet(48,3,(u,v)=>({...leg(u,G.end+.04*v*v,.007*Math.min(1,v*3)),t:[u,1-.05*v]}),{closed:true,flip:true}))}
 const out={};for(const k in P)out[k]=merge(P[k]);return out}
// ---------- loose cloth: panels of points on strings, pinned along their top row
class Cloth{
 constructor(panels){this.panels=panels;let n=0;for(const p of panels){p.o=n;n+=(p.c+1)*(p.r+1)}this.n=n;this.x=new Float32Array(n*3);this.y=new Float32Array(n*3);this.rest=new Float32Array(n*3);this.im=new Float32Array(n);this.len=new Float32Array(n);this.cs=[];
  for(const p of panels){const N=p.c+1,id=(i,j)=>p.o+j*N+i;for(let j=0;j<=p.r;j++)for(let i=0;i<=p.c;i++){const q=id(i,j),v=p.at(i/p.c,j/p.r);this.rest.set(v,q*3);this.im[q]=j===0?0:1}
   for(let j=1;j<=p.r;j++)for(let i=0;i<=p.c;i++)this.len[id(i,j)]=this.len[id(i,j-1)]+this.rd(id(i,j),id(i,j-1));
   const add=(a,b,k)=>this.cs.push([a,b,this.rd(a,b),k]);for(let j=0;j<=p.r;j++)for(let i=0;i<=p.c;i++){if(j<p.r)add(id(i,j),id(i,j+1),1);if(i<p.c&&j)add(id(i,j),id(i+1,j),1);if(i<p.c&&j<p.r){add(id(i,j),id(i+1,j+1),.6);add(id(i+1,j),id(i,j+1),.6)}if(j<p.r-1)add(id(i,j),id(i,j+2),p.stiff||.25);if(i<p.c-1&&j)add(id(i,j),id(i+2,j),p.stiff||.25)}
   const g=new T3.BufferGeometry(),uv=[],ix=[];for(let j=0;j<=p.r;j++)for(let i=0;i<=p.c;i++)uv.push(i/p.c,1-j/p.r);for(let j=0;j<p.r;j++)for(let i=0;i<p.c;i++){const a=j*N+i;ix.push(a,a+N,a+1,a+1,a+N,a+N+1)}p.pos=new Float32Array(N*(p.r+1)*3);g.setAttribute('position',new T3.BufferAttribute(p.pos,3).setUsage(T3.DynamicDrawUsage));g.setAttribute('normal',new T3.BufferAttribute(new Float32Array(p.pos.length),3));g.setAttribute('uv',new T3.Float32BufferAttribute(uv,2));g.setIndex(ix);p.geo=g}
  this.fresh=true;this.acc=0}
 rd(a,b){const r=this.rest;return Math.hypot(r[a*3]-r[b*3],r[a*3+1]-r[b*3+1],r[a*3+2]-r[b*3+2])}
 // skin the resting shape with one bone, to pin and to reset
 place(sk,S){const v=V();this.want=this.want||new Float32Array(this.n*3);for(const p of this.panels){const m=new T3.Matrix4().multiplyMatrices(sk.m[p.bone],INV[p.bone]);for(let q=p.o,e=p.o+(p.c+1)*(p.r+1);q<e;q++){v.fromArray(this.rest,q*3).applyMatrix4(m);v.toArray(this.want,q*3)}}}
 step(sk,S,dt,time,wind){this.place(sk,S);const{x,y,want,im}=this;if(this.fresh){x.set(want);y.set(want);this.fresh=false}
  const J=sk.j,caps=[];for(const k of['L','R']){caps.push([J['hi'+k],J['kn'+k],.108*S,.088*S],[J['kn'+k],J['an'+k],.088*S,this.hem*S])}caps.push([J.pel,J.che,.150*S,.150*S]);
  const h=1/90;this.acc=Math.min(this.acc+dt,h*5);const N=Math.floor(this.acc/h);this.acc-=N*h;const from=this.was&&N?this.was:want;
  for(let s=0;s<N;s++){const k=(s+1)/N;for(const p of this.panels){const g=(p.grav??1)*9.8,dr=p.drag??.974;for(let q=p.o,e=p.o+(p.c+1)*(p.r+1);q<e;q++){const a=q*3;if(!im[q]){for(let c=0;c<3;c++){y[a+c]=x[a+c];x[a+c]=from[a+c]+(want[a+c]-from[a+c])*k}continue}
     const wx=wind*Math.sin(time*1.7+x[a+1]*5+q*.05)*1.1,wz=wind*Math.cos(time*1.3+x[a+1]*4+q*.07)*1.1;for(let c=0;c<3;c++){const vel=(x[a+c]-y[a+c])*dr;y[a+c]=x[a+c];x[a+c]+=vel+(c===1?-g:c?wz:wx)*h*h}
     if(p.shape)for(let c=0;c<3;c++)x[a+c]+=(want[a+c]+(c===1?.05*Math.sin(time*1.9+q*.35):.05*Math.sin(time*1.3+q*.3+c))-x[a+c])*p.shape}}
   for(let it=0;it<4;it++){for(const[a,b,l,k2]of this.cs){const A=a*3,C=b*3,dx=x[C]-x[A],dy=x[C+1]-x[A+1],dz=x[C+2]-x[A+2],d=Math.hypot(dx,dy,dz)||1e-6,w=im[a]+im[b];if(!w)continue;const f=(d-l*S)/d/w*k2;const fa=f*im[a],fb=f*im[b];x[A]+=dx*fa;x[A+1]+=dy*fa;x[A+2]+=dz*fa;x[C]-=dx*fb;x[C+1]-=dy*fb;x[C+2]-=dz*fb}
    if(it&1)for(const p of this.panels)for(let q=p.o+p.c+1,e=p.o+(p.c+1)*(p.r+1);q<e;q++){const a=q*3;if(!p.free)for(const[A,Bq,r1,r2]of caps){const ex=Bq.x-A.x,ey=Bq.y-A.y,ez=Bq.z-A.z,px=x[a]-A.x,py=x[a+1]-A.y,pz=x[a+2]-A.z,t=cl01((px*ex+py*ey+pz*ez)/(ex*ex+ey*ey+ez*ez||1)),dx=px-ex*t,dy=py-ey*t,dz=pz-ez*t,R=r1+(r2-r1)*t+(p.lift||.012),d2=dx*dx+dy*dy+dz*dz;if(d2<R*R&&d2>1e-9){const d=Math.sqrt(d2),f=(R-d)/d;x[a]+=dx*f;x[a+1]+=dy*f;x[a+2]+=dz*f;for(let c=0;c<3;c++)y[a+c]+=(x[a+c]-y[a+c])*.3}}
      if(x[a+1]<.015){x[a+1]=.015;y[a]=x[a];y[a+2]=x[a+2]}}
    }
   for(const p of this.panels){const Nn=p.c+1;for(let q=p.o+Nn,e=p.o+Nn*(p.r+1);q<e;q++){const a=q*3,r=(p.o+(q-p.o)%Nn)*3,L=this.len[q]*1.03*S,dx=x[a]-x[r],dy=x[a+1]-x[r+1],dz=x[a+2]-x[r+2],d=Math.hypot(dx,dy,dz);if(d>L){const f=L/d;x[a]=x[r]+dx*f;x[a+1]=x[r+1]+dy*f;x[a+2]=x[r+2]+dz*f}}}}
  if(N)this.was=want.slice();
  for(const p of this.panels){p.pos.set(x.subarray(p.o*3,p.o*3+p.pos.length));p.geo.attributes.position.needsUpdate=true;p.geo.computeVertexNormals()}}
}
// panels hung from the waist between two angles (0 front, 90 its left)
const skirt=(tex,a0,a1,len,c,r,o={})=>({tex,c,r,bone:B.pel,...o,at:(u,v)=>{const a=lerp(a0,a1,u)/360,t=tors(.5+a,1.0,.022+(o.off||0)),f=1+v*(o.flare??.55),pt=o.point?o.point*(1-Math.abs(u-.5)*2):0,L=(len+pt)*v;return[t[0]*(o.taper?1+(f-1)*.4:f),1.0-L*.985,t[2]*f+(o.pleat?.012*Math.cos(u*Math.PI*o.pleat*2)*v:0)]}});
const tail=(x,z,len,w,o={})=>({tex:'tail',c:2,r:14,bone:B.pel,grav:.8,drag:.99,stiff:.1,...o,at:(u,v)=>[x+(u-.5)*w*(1+.5*v)+(o.sx||0)*v*.1,1.055-len*v,z+.03+v*.05]});
