// What the two 3D looks share: the renderer, small shape helpers, the ball with its stuck-on face.
const COL=['#2468d8','#d8262f'];
class Solid{
  constructor(cv){this.cv=cv;const r=Solid.r||(Solid.r=new THREE.WebGLRenderer({canvas:cv,antialias:true,preserveDrawingBuffer:true}));this.r=r;r.shadowMap.enabled=true;r.shadowMap.type=THREE.PCFSoftShadowMap;this.scene=new THREE.Scene();this.cam=new THREE.PerspectiveCamera(30,1,.5,600);this.v=new THREE.Vector3();this.build()}
  resize(w,h,dpr){this.w=w;this.h=h;this.r.setPixelRatio(dpr);this.r.setSize(w,h,false);this.cam.aspect=w/h;this.frame();this.cam.updateProjectionMatrix()}
  ballAt(g){this.v.set(g.ball.x,1.5,g.ball.y).project(this.cam);return[(this.v.x+1)/2*this.w,(1-this.v.y)/2*this.h]}
  mat(color,rough=.5,o={}){return new THREE.MeshStandardMaterial({color,roughness:rough,...o})}
  add(p,geo,mat,x=0,y=0,z=0,cast=true){const m=new THREE.Mesh(geo,mat);m.position.set(x,y,z);m.castShadow=cast;m.receiveShadow=true;p.add(m);return m}
  canvas(w,h,f){const c=document.createElement('canvas');c.width=w;c.height=h;const x=c.getContext('2d');f(x,w,h);const t=new THREE.CanvasTexture(c);t.colorSpace=THREE.SRGBColorSpace;t.anisotropy=8;t.ctx=x;return t}
  // stretch a unit-high mesh between two points
  bone(m,a,b){m.position.addVectors(a,b).multiplyScalar(.5);this.v.subVectors(b,a);const l=this.v.length()||.01;m.scale.y=l;m.quaternion.setFromUnitVectors(Solid.up,this.v.divideScalar(l))}
  makeBall(r,rough){
    const g=new THREE.Group(),tex=COL.map(c=>this.canvas(1024,512,(x,w,h)=>{x.fillStyle='#f6f3ea';x.fillRect(0,0,w,h);
      const V=[],ph=(1+Math.sqrt(5))/2;for(const a of[-1,1])for(const b of[-ph,ph])V.push([0,a,b],[a,b,0],[b,0,a]);const N=V.map(v=>{const l=Math.hypot(...v);return v.map(q=>q/l)}),d=x.getImageData(0,0,w,h),cc=new THREE.Color(c).getRGB({},THREE.SRGBColorSpace);
      for(let j=0;j<h;j++){const p=(j+.5)/h*Math.PI;for(let i=0;i<w;i++){const a=i/w*Math.PI*2,q=[-Math.cos(a)*Math.sin(p),Math.cos(p),Math.sin(a)*Math.sin(p)];let m=-1,m2=-1;for(const n of N){const k=n[0]*q[0]+n[1]*q[1]+n[2]*q[2];if(k>m){m2=m;m=k}else if(k>m2)m2=k}const o=(j*w+i)*4;if(m>.932){d.data[o]=cc.r*255;d.data[o+1]=cc.g*255;d.data[o+2]=cc.b*255}else if(m-m2<.022||m>.925){d.data[o]=d.data[o+1]=d.data[o+2]=120}}}x.putImageData(d,0,0)}));
    const s=this.add(g,new THREE.SphereGeometry(r,48,32),this.mat('#fff',rough));const face=new THREE.Group();g.add(face);
    const white=this.mat('#ffffff',.25),dark=this.mat('#111318',.2),eyes=[];for(const e of[-1,1]){const o=new THREE.Group();o.position.set(e*r*.36,r*.36,r*.84);this.add(o,new THREE.SphereGeometry(r*.34,24,16),white).scale.z=.55;const p=this.add(o,new THREE.SphereGeometry(r*.16,16,12),dark,0,0,r*.14);p.scale.z=.5;face.add(o);eyes.push([o,p])}
    const mouth=this.add(face,new THREE.SphereGeometry(r*.2,16,12),this.mat('#3a0d14',.6),0,-r*.22,r*.92);mouth.scale.set(1,.3,.3);
    const lid=[-1,1].map(e=>{const l=this.add(face,new THREE.BoxGeometry(r*.55,r*.1,r*.12),dark,e*r*.38,r*.8,r*.78);return l});
    g.pose=(b,who,pitch,dt)=>{if(g.who!==who){g.who=who;s.material.map=tex[who];s.material.needsUpdate=true}
      const v=Math.hypot(b.vx,b.vy);if(v>.1){this.v.set(b.vy/v,0,-b.vx/v);const q=new THREE.Quaternion().setFromAxisAngle(this.v,v*dt/r);s.quaternion.premultiply(q)}
      face.rotation.set(-pitch,Math.max(-.7,Math.min(.7,b.lx*.6)),b.stun>0?Math.sin(b.stun*30)*.5:0);const sc=b.fear||b.stun>0;for(const[i,[o,p]]of eyes.entries()){o.scale.setScalar(sc?1.2:1);p.position.x=b.stun>0?(i?-1:1)*r*.12:b.lx*r*.12;p.position.y=-b.ly*r*.12;lid[i].rotation.z=(i?-1:1)*(sc?.45:-.05)*(1);lid[i].position.y=r*(sc?.92:.8)}mouth.scale.y=sc?1.3:.3;
      g.visible=!(b.grace>0&&b.stun<=0&&Math.floor(b.grace*9)%2)};
    return g}
  star(c1,c2,r){const sh=k=>{const s=new THREE.Shape();for(let i=0;i<=22;i++){const a=i/22*Math.PI*2,q=(i%2?.55:i%4?1:.82)*k;s[i?'lineTo':'moveTo'](Math.cos(a)*q,Math.sin(a)*q)}return new THREE.ShapeGeometry(s)};const g=new THREE.Group();const a=new THREE.Mesh(sh(r),new THREE.MeshBasicMaterial({color:c1,toneMapped:false,fog:false,side:2})),b=new THREE.Mesh(sh(r*.62),new THREE.MeshBasicMaterial({color:c2,toneMapped:false,fog:false,side:2}));b.position.z=.05;g.add(a,b);g.visible=false;this.scene.add(g);return g}
}
Solid.up=new THREE.Vector3(0,1,0);
