'use strict';
// A mannequin in a robe: skeleton, chrome body, robe, and the loose cloth on it.
const T3=THREE,V=(x=0,y=0,z=0)=>new T3.Vector3(x,y,z),QN=()=>new T3.Quaternion(),D2R=Math.PI/180,AX=V(1,0,0),AY=V(0,1,0),AZ=V(0,0,1);
const cl01=x=>x<0?0:x>1?1:x,sm=(a,b,x)=>{x=cl01((x-a)/(b-a));return x*x*(3-2*x)},lerp=(a,b,k)=>a+(b-a)*k;
const euler=([p,y,r])=>new T3.Quaternion().setFromEuler(new T3.Euler(p*D2R,y*D2R,r*D2R,'YXZ'));
const hash=(x,y)=>{const s=Math.sin(x*127.1+y*311.7)*43758.5453;return s-Math.floor(s)};
const noise=(x,y)=>{const i=Math.floor(x),j=Math.floor(y),f=x-i,g=y-j,u=f*f*(3-2*f),v=g*g*(3-2*g);return lerp(lerp(hash(i,j),hash(i+1,j),u),lerp(hash(i,j+1),hash(i+1,j+1),u),v)};
// a smooth curve through [x,y] points
const curve=pts=>x=>{let i=0;while(i<pts.length-2&&x>pts[i+1][0])i++;const[a,b]=[pts[i],pts[i+1]],k=cl01((x-a[0])/(b[0]-a[0])),p=pts[Math.max(0,i-1)],n=pts[Math.min(pts.length-1,i+2)],h=b[0]-a[0],m0=(b[1]-p[1])/((b[0]-p[0])||1)*h,m1=(n[1]-a[1])/((n[0]-a[0])||1)*h,k2=k*k,k3=k2*k;return(2*k3-3*k2+1)*a[1]+(k3-2*k2+k)*m0+(-2*k3+3*k2)*b[1]+(k3-k2)*m1};
const B={pel:0,spi:1,che:2,nec:3,hea:4,uaL:5,faL:6,haL:7,uaR:8,faR:9,haR:10,thL:11,shL:12,foL:13,thR:14,shR:15,foR:16,swL:17,swR:18},NB=19;
const UA=.285,FA=.265,TH=.42,SH=.42;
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
  for(const i of[0,1]){const s=i?-1:1,k=i?'R':'L',H=w(P[k]),sh=up(che,qc,s*.185,.20,0),r=H.clone().sub(sh),L=r.length()/S;sh.addScaledVector(r,cl01((L-.42)/.16)*.055/L);
   const a=this.ik(sh,H,UA*S,FA*S,dirw(P[i?'re':'le'])),up1=a.e.clone().sub(sh).normalize(),fo=a.t.clone().sub(a.e).normalize(),fr=a.p.clone().negate(),q1=this.frame(up1,fr),q2=this.frame(fo,fr);
   this.set(B['ua'+k],sh,q1);this.set(B['fa'+k],a.e,q2);const[be,tw]=P[i?'rw':'lw'];const qw=q2.clone().multiply(QN().setFromAxisAngle(AY,tw*D2R)).multiply(QN().setFromAxisAngle(AX,be*D2R));this.set(B['ha'+k],a.t,qw);J['sh'+k]=sh;J['el'+k]=a.e;J['ha'+k]=up(a.t,qw,0,-.075,0);J['wr'+k]=a.t;
   // the hanging part of a wide sleeve swings on its own
   const sw=this.sw[i],sv=this.sv[i],mid=a.e.clone().lerp(a.t,.75);if(this.lm&&dt>0){const vel=mid.clone().sub(this.lm[i]).divideScalar(dt);sv.addScaledVector(V(0,-1,0).sub(sw),dt*95).addScaledVector(vel.clampLength(0,9),-dt*5.5).multiplyScalar(Math.exp(-7*dt));sw.addScaledVector(sv,dt);sw.normalize()}(this.nm=this.nm||[])[i]=mid;
   const dr=sw.clone().addScaledVector(fo,-sw.dot(fo));if(dr.lengthSq()<.02)dr.addScaledVector(fr,-.2);dr.normalize();this.set(B['sw'+k],a.e,this.frame(fo,dr.clone().negate()));
   const h=hip(s),F=feet[i],g=this.ik(h,F.p,TH*S,SH*S,dirw(P[i?'rk':'lk'])),q3=this.frame(g.e.clone().sub(h).normalize(),g.p),q4=this.frame(g.t.clone().sub(g.e).normalize(),g.p);this.set(B['th'+k],h,q3);this.set(B['sh'+k],g.e,q4);this.set(B['fo'+k],g.t,F.q);J['hi'+k]=h;J['kn'+k]=g.e;J['an'+k]=g.t;J['fo'+k]=V(0,-.03*S,.09*S).applyQuaternion(F.q).add(g.t)}
  this.lm=[this.nm[0].clone(),this.nm[1].clone()]}
}
Skel.one=V(1,1,1);
// the pose the shapes are made in: arms at 45 degrees, legs straight
const BIND=(()=>{const s=new Skel(),p=full({}),a=.7071;Object.assign(p,{h:[0,.95,0],hr:[0,0,0],c:[0,0,0],d:[0,0,0],L:[.185+a*.548,1.42-a*.548,0],R:[-.185-a*.548,1.42-a*.548,0],le:[0,0,-1],re:[0,0,-1],lk:[0,0,1],rk:[0,0,1],lw:[0,0],rw:[0,0]});const feet=[1,-1].map(k=>({p:V(k*.095,.0915,0),q:QN(),down:false}));s.solve(p,V(),0,1,feet,0);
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
// tube along a line of [centre, half width, half depth], axes x and z
function tube(nu,rings,w,o={}){const n=rings.length-1;return sheet(nu,n*(o.sub||3),(u,v)=>{const q=k=>curve(rings.map((r,i)=>[i/n,r[k]]))(v),a=u*2*Math.PI,s=Math.sin(a),c=Math.cos(a),e=o.sq||1,S=Math.sign(s)*Math.abs(s)**e,C=Math.sign(c)*Math.abs(c)**e;return{p:[q(0)+S*q(3),q(1),q(2)+C*(C>0?q(4):(rings[0].length>5?q(5):q(4)))],w:w(v,[q(0),q(1),q(2)])}},{closed:true,flip:!!o.flip})}
const xf=(g,m)=>{g.applyMatrix4(m);return g};
const capsule=(a,b,r,r2,bone)=>{const d=V(...b).sub(V(...a)),L=d.length(),rs=[];for(let i=0;i<=4;i++){const t=i/4*Math.PI/2;rs.push([0,-r*Math.cos(t),0,Math.max(.0005,r*Math.sin(t)),Math.max(.0005,r*Math.sin(t))])}for(let i=0;i<=4;i++){const t=i/4*Math.PI/2;rs.push([0,L+r2*Math.sin(t),0,Math.max(.0005,r2*Math.cos(t)),Math.max(.0005,r2*Math.cos(t))])}return xf(tube(10,rs,one(bone),{sub:1,flip:false}),new T3.Matrix4().compose(V(...a),QN().setFromUnitVectors(AY,d.normalize()),V(1,1,1)))};
function chromeParts(lite){const g=[],a=.7071;
 // head: an egg with a chin and no face. rings [x,y,z,half width,front,back]
 g.push(tube(lite?14:32,[[0,1.555,.030,.002,.002,.002],[0,1.558,.030,.026,.030,.028],[0,1.575,.026,.043,.050,.046],[0,1.605,.020,.057,.069,.066],[0,1.645,.014,.067,.081,.085],[0,1.690,.008,.074,.086,.098],[0,1.735,.004,.076,.084,.102],[0,1.780,0,.070,.074,.094],[0,1.815,-.004,.052,.054,.068],[0,1.834,-.006,.028,.030,.036],[0,1.838,-.006,.002,.002,.002]],one(B.hea),{sub:lite?1:3}));
 g.push(tube(lite?8:20,[[0,1.44,-.02,.066,.052],[0,1.50,-.012,.052,.050],[0,1.55,-.002,.047,.048],[0,1.60,.004,.046,.046]],v=>[[B.che,1-sm(.1,.45,v)],[B.nec,sm(.1,.45,v)*(1-sm(.6,1,v))],[B.hea,sm(.6,1,v)]]));
 for(const s of[1,-1]){const k=s>0?'L':'R',fa=B['fa'+k],ha=B['ha'+k],fo=B['fo'+k],sh=B['sh'+k];
  // forearm and hand are made hanging straight down from the wrist, then turned to 45 degrees
  const wr=BIND.j['wr'+k],M=BIND.m[ha].clone();
  g.push(xf(tube(lite?7:16,[[0,.255,0,.040,.040],[0,.18,0,.041,.038],[0,.08,0,.030,.028],[0,0,0,.023,.027],[0,-.02,0,.024,.030]],one(fa),{sub:lite?1:2}),BIND.m[fa].clone().setPosition(wr)));
  // foot
  const X=s*.095;g.push(tube(lite?7:18,[[X,.42,-.004,.047,.048],[X,.34,-.012,.052,.056],[X,.24,-.008,.043,.046],[X,.14,0,.030,.034],[X,.09,.002,.031,.038],[X,.06,0,.033,.046],[X,.03,0,.034,.050],[X,.012,0,.030,.046]],v=>[[sh,1-sm(.55,.72,v)],[fo,sm(.55,.72,v)]],{sub:lite?1:2}));
  const toe=(z,w,h,y)=>[X,z,-y,w,h];const ft=tube(lite?8:20,[toe(-.062,.003,.003,.035),toe(-.055,.024,.024,.034),toe(-.02,.032,.040,.046),toe(.04,.036,.040,.044),toe(.10,.043,.026,.032),toe(.145,.045,.019,.024),toe(.178,.036,.014,.018),toe(.19,.004,.003,.016)],one(fo),{sub:lite?1:2,sq:.85});ft.applyMatrix4(new T3.Matrix4().makeRotationX(Math.PI/2));ft.computeVertexNormals();g.push(ft);
 }return g}
// two hands per side, a fist and an open one; the one that is not in use has no size
function hand(k,open){const s=k==='L'?1:-1,b=B['ha'+k],g=[],pal=tube(16,[[0,.005,0,.022,.026],[0,-.02,0,.024,.034],[0,-.055,0,.021,.042],[0,-.085,0,.018,.041],[0,-.097,0,.006,.030]],one(b),{sub:2,sq:.75,flip:true});g.push(pal);
 for(let i=0;i<4;i++){const z=.032-i*.0205,r=.0098-(i===3?.0015:0),L=[.036,.041,.038,.030][i];if(open){const p0=[0,-.088,z],p1=[s*-.004,-.088-L,z*1.12],p2=[s*-.012,-.088-L*1.65,z*1.14],p3=[s*-.024,-.088-L*2.2,z*1.12];g.push(capsule(p0,p1,r,r,b),capsule(p1,p2,r,r*.92,b),capsule(p2,p3,r*.92,r*.8,b))}else{const x=-s,p0=[0,-.085,z],p1=[x*.012,-.112,z],p2=[x*.042,-.100,z],p3=[x*.038,-.068,z];g.push(capsule(p0,p1,r,r*1.12,b),capsule(p1,p2,r*1.12,r,b),capsule(p2,p3,r,r*.9,b))}}
 const x=-s;if(open)g.push(capsule([0,-.03,.036],[x*.012,-.064,.064],.013,.011,b),capsule([x*.012,-.064,.064],[x*.016,-.094,.076],.011,.009,b));else g.push(capsule([x*.004,-.034,.036],[x*.040,-.066,.044],.013,.011,b),capsule([x*.040,-.066,.044],[x*.054,-.088,.018],.011,.0095,b));
 return xf(merge(g),BIND.m[b])}
// the robe's body, as a surface other pieces are laid on
const TW=curve([[.88,.178],[.98,.168],[1.08,.160],[1.2,.178],[1.32,.200],[1.40,.198],[1.45,.165],[1.49,.108],[1.52,.078]]),TD=curve([[.88,.142],[.98,.132],[1.08,.126],[1.2,.140],[1.32,.146],[1.40,.128],[1.45,.105],[1.49,.080],[1.52,.070]]);
const tors=(u,y,o=0)=>{const a=(u-.5)*2*Math.PI,s=Math.sin(a),c=Math.cos(a),e=.86,W=TW(y)+o,D=TD(y)+o;return[Math.sign(s)*Math.abs(s)**e*W,y,Math.sign(c)*Math.abs(c)**e*D-.008]};
const torsW=y=>[[B.pel,1-sm(.96,1.08,y)],[B.spi,sm(.96,1.08,y)*(1-sm(1.12,1.28,y))],[B.che,sm(1.12,1.28,y)*(1-.5*sm(1.47,1.52,y))],[B.nec,.5*sm(1.47,1.52,y)]];
// where the lapels run: across the front, from the neck to the other hip
const LAP=t=>({u:s=>.5+s*(.23*(1-sm(0,.28,t))+.115*(1-t)*sm(0,.2,t)-.13*sm(.35,1,t)),y:1.525-.02*t-.50*t**1.12});
const TY0=.90,TY1=1.52;
function robeParts(R){const P={};const wr=(y,u)=>.0045*Math.sin(u*31+y*37+3*noise(u*9,y*8))*(1-sm(1.3,1.45,y))*(1+sm(1.2,1.05,y));
 P.torso=[sheet(64,40,(u,v)=>{const y=lerp(TY0,TY1,v);return{p:tors(u,y,wr(y,u)),w:torsW(y)}},{closed:true,flip:false})];
 const strip=(fn,hw,o,n=40,tu=1)=>sheet(4,n,(a,t)=>{const c=fn(t),e=fn(Math.min(1,t+.01)),e0=fn(Math.max(0,t-.01));const d=[(e.u-e0.u)*1.0,(e.y-e0.y)],l=Math.hypot(...d)||1,k=(a-.5)*2*hw(t),u=c.u-d[1]/l*k,y=Math.min(TY1+.004,c.y+d[0]/l*k),rim=1-Math.abs(a-.5)*2;return{p:tors(u,y,o+.007*Math.min(1,rim*2.4)),w:torsW(y),t:[a,t*tu]}},{});
 P.trim=[];for(const s of[-1,1]){const f=LAP;P.trim.push(strip(t=>{const q=f(t);return{u:q.u(s),y:q.y}},t=>.030+.006*t,s>0?.013:.009))}
 // sash: a broad band round the waist, a cord over it
 const band=(y0,y1,o,n)=>sheet(56,6,(u,v)=>{const y=lerp(y0,y1,v)+.004*Math.sin(u*40+v*9);return{p:tors(u,y,o+.010*Math.sin(v*Math.PI)**.5+.002*Math.sin(v*22+u*6)),w:torsW(y),t:[u*n,v]}},{closed:true});
 P.sash=[band(1.00,1.125,.012,4)];P.cord=[band(1.045,1.080,.024,6)];
 // shoulder pieces: from the front of the waist, over the shoulder, down the back, wider than the shoulders at the top
 const W=R.wing;for(const s of[1,-1])(P.vest=P.vest||[]).push(sheet(10,40,(a,t)=>{const h=Math.sin(Math.PI*t),fr=Math.cos(Math.PI*t),y=1.0+.475*Math.min(1,h*1.18)**.8*1.0,in_=lerp(.055,.082,h),out=lerp(.135,W,sm(.45,.98,h)),x=lerp(in_,out,a),q=Math.min(1,x/(TW(Math.min(y,1.44))+.015)),D=(TD(Math.min(1.44,y))+.026)*Math.sqrt(Math.max(.18,1-q*q*.72)),z=Math.sign(fr)*Math.min(1,Math.abs(fr)*1.75)**.8*D-.008,yy=y+(h>.8?(-.045*a*a+.012*Math.sin(a*Math.PI))*sm(.8,1,h)+.016:0)+.012*sm(.5,1,h);const k=.34*a*sm(.7,1,h);return{p:[s*x,yy,z],w:[...torsW(y).map(([b,w])=>[b,w*(1-k)]),[s>0?B.uaL:B.uaR,k]],t:[s>0?a:a,t]}},{flip:s<0}));
 for(const s of[1,-1]){const k=s>0?'L':'R',a=.7071,sh=BIND.j['sh'+k],d=V(s*a,-a,0),dn=V(-s*a,-a,0),ua=B['ua'+k],fa=B['fa'+k],sw=B['sw'+k],S=R.sleeve,rr=curve(S.r),dl=S.droop?curve(S.droop):()=>0,L0=-.05,L1=S.len,sx=V(0,0,1);
  (P.sleeve=P.sleeve||[]).push(sheet(28,44,(u,v)=>{const q=lerp(L0,L1,v),an=u*2*Math.PI,c=Math.cos(an),z=Math.sin(an),r=rr(q)*(1+.045*Math.sin(q*95+3*noise(u*6,q*16)+u*6)*(q>.02&&!(S.hard&&q>S.hard)?1:0)*(1+1.2*Math.exp(-(((q-UA)/.07)**2)))),D=dl(q)*sm(-.15,1,c);const p=sh.clone().addScaledVector(d,q).addScaledVector(dn,c*r+D).addScaledVector(sx,z*r*(1-.45*cl01(dl(q)*6)*sm(-.2,.8,c)));
   const e=sm(UA-.05,UA+.05,q),t=sm(-.045,.075,q),b=S.droop?cl01(D/.05)*e:0;return{p:p.toArray(),w:[[B.che,1-t],[ua,t*(1-e)],[fa,t*e*(1-b)],[sw,t*e*b]],t:[u,v]}},{closed:true,flip:s>0}));
  const G=R.leg,lr=curve(G.r),X=s*.095,th=B['th'+k],sn=B['sh'+k];
  (P.leg=P.leg||[]).push(sheet(36,40,(u,v)=>{const y=lerp(.95,G.end,v),an=u*2*Math.PI,pl=G.pleat?Math.cos(an*G.pleat)*.07*sm(.95,.5,y):0,wk=G.pleat?0:.05*Math.sin(y*60+4*noise(u*7,y*10)+u*6)*(y>(G.wrap||0)?1:0),r=lr(y)*(1+pl+wk),ox=X*(1+(G.out||0)*sm(.9,.1,y));return{p:[ox+Math.sin(an)*r,y,Math.cos(an)*r-.004],w:[[B.pel,1-sm(.95,.84,y)],[th,sm(.95,.84,y)*(1-sm(.56,.46,y))],[sn,sm(.56,.46,y)]],t:[u,v]}},{closed:true,flip:true}))}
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
