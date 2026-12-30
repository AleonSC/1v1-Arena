// Draws a Game in one of the LOOKS: city, people, lines, cloth, camera, and the pass that turns it into ink, film, sky or wool.
const VERT=`
precision highp float;
in vec4 col;in vec4 info;
#ifdef SKIN
uniform mat4 B[17];in vec4 bi;in vec4 bw;
#endif
#ifdef TINT
in vec3 tint;
#endif
uniform mat4 uSM;uniform float uK;
out vec3 vW,vN,vR,vC;out vec2 vU;flat out vec4 vI;out float vT;
void main(){vec4 p=vec4(position,1.);vec3 n=normal;
#ifdef SKIN
mat4 m=B[int(bi.x)]*bw.x+B[int(bi.y)]*bw.y+B[int(bi.z)]*bw.z+B[int(bi.w)]*bw.w;p=m*p;p/=p.w;n=mat3(m)*n;
#elif defined(USE_INSTANCING)
p=instanceMatrix*p;n=mat3(instanceMatrix)*n;
#else
p=modelMatrix*p;n=mat3(modelMatrix)*n;
#endif
vR=position;vC=col.rgb;vT=floor(col.a*255.+.5);vI=info;if(uK>=0.)vI.x=uK;
#ifdef TINT
vC=tint;
#endif
vW=p.xyz;vN=normalize(n);vU=uv;
#ifdef DEPTH
gl_Position=uSM*p;
#else
gl_Position=projectionMatrix*viewMatrix*p;
#endif
}`;
const FRAG=L=>COMMON+`
layout(location=0) out vec4 o0;layout(location=1) out vec4 o1;
in vec3 vW,vN,vR,vC;in vec2 vU;flat in vec4 vI;in float vT;
uniform vec3 uSun,uCam;uniform float uTime,uDot,uWho,uFlash;uniform mat4 uSM;uniform sampler2D tSh,tSky;uniform vec3 uBack;
vec3 skyT(vec3 d){return texture(tSky,vec2(atan(d.x,d.z)/(2.*PI)+.5,asin(clamp(d.y,-1.,1.))/PI+.5)).rgb;}
`+FACADE+L.shade+`
float shadow(vec3 w,vec3 n){vec4 q=uSM*vec4(w+n*.16+uSun*.12,1.);vec3 p=q.xyz*.5+.5;if(p.x<.0||p.x>1.||p.y<0.||p.y>1.)return 1.;float s=0.;for(int i=0;i<4;i++){vec2 o=(vec2(float(i&1),float(i>>1))-.5)*1.3/2048.;s+=step(p.z-.0009,texture(tSh,p.xy+o).r);}return s*.25;}
void main(){S s;s.w=vW;s.r=vR;s.n=normalize(vN);s.v=normalize(uCam-vW);if(!gl_FrontFacing&&(vI.x>2.5&&vI.x<3.5||vI.x>7.5)){s.n=-s.n;}s.c=vC;s.tag=vT;if(!gl_FrontFacing&&uBack.x>=0.){s.c=uBack;s.tag=2.;}s.u=vU;s.info=vI;s.kind=vI.x;s.dist=length(uCam-vW);s.sh=(s.kind==3.||s.kind==8.)?1.:shadow(vW,s.n);
vec4 c=shade(s);o0=vec4(c.rgb,(s.kind==3.||s.kind==8.)?.5:1.);o1=vec4(s.n*.5+.5,c.a);}`;
const POST=L=>COMMON+`
out vec4 o0;in vec2 vUv;uniform sampler2D tC,tD,tZ,tSky;uniform vec2 uRes;uniform vec4 uSunP;uniform float uTime,uPx,uFast,uHit,uTilt,uFocus,uNear,uFar;uniform mat4 uInv;uniform vec3 uCam;
float dep(vec2 u){float z=texture(tZ,u).r;return z>=1.?1e4:2.*uNear*uFar/(uFar+uNear-(z*2.-1.)*(uFar-uNear));}
vec3 ray(vec2 u){vec4 a=uInv*vec4(u*2.-1.,1.,1.);return normalize(a.xyz/a.w-uCam);}
vec3 skyT(vec3 d){return textureLod(tSky,vec2(atan(d.x,d.z)/(2.*PI)+.5,asin(clamp(d.y,-1.,1.))/PI+.5),0.).rgb;}
// is one of the two within r pixels of here, but not here?
float halo(vec2 u,float r){if(texture(tC,u).a<.75&&texture(tZ,u).r<1.)return 0.;float m=0.;for(int i=0;i<16;i++){float a=float(i)*.3927;for(int k=1;k<3;k++){vec2 q=u+vec2(cos(a),sin(a))*r*float(k)*.5/uRes;m=max(m,texture(tZ,q).r<1.?step(texture(tC,q).a,.75)*(k==1?1.:.8):0.);}}return m;}
vec3 scene(vec2 u){u=clamp(u,.001,.999);return texture(tZ,u).r>=1.?skyT(ray(u)):texture(tC,u).rgb;}
// where something ends: a jump in depth, a fold, or a different thing
float edge(vec2 u,float t,float kz,float kn,float ki){vec2 p=t/uRes;vec4 c=texture(tD,u);float z=dep(u),e=0.;vec2 o[4]=vec2[4](vec2(1,0),vec2(-1,0),vec2(0,1),vec2(0,-1));float za=dep(u+o[0]*p),zb=dep(u+o[1]*p),zc=dep(u+o[2]*p),zd=dep(u+o[3]*p);
 float zz=max(abs(za+zb-2.*z),abs(zc+zd-2.*z))/(min(z,min(min(za,zb),min(zc,zd)))+.5);e=smoothstep(kz*.5,kz,zz);if(z>5e3&&min(min(za,zb),min(zc,zd))>5e3)return 0.;
 for(int i=0;i<4;i++){vec4 d=texture(tD,u+o[i]*p);e=max(e,smoothstep(kn*.7,kn,length(d.xyz-c.xyz)));e=max(e,step(ki,abs(d.a-c.a)));}return e;}
`+L.post+`void main(){o0=post(vUv);}`;
const FXAA=COMMON+`out vec4 o0;in vec2 vUv;uniform sampler2D tC;uniform vec2 uRes;void main(){vec2 p=1./uRes;vec3 m=texture(tC,vUv).rgb;float a=lum(texture(tC,vUv+vec2(-1,-1)*p).rgb),b=lum(texture(tC,vUv+vec2(1,-1)*p).rgb),c=lum(texture(tC,vUv+vec2(-1,1)*p).rgb),d=lum(texture(tC,vUv+vec2(1,1)*p).rgb),l=lum(m);float lo=min(l,min(min(a,b),min(c,d))),hi=max(l,max(max(a,b),max(c,d)));if(hi-lo<.06){o0=vec4(m,1.);return;}vec2 r=vec2(-((a+b)-(c+d)),(a+c)-(b+d));float k=max((a+b+c+d)*.03,.008),q=1./(min(abs(r.x),abs(r.y))+k);r=clamp(r*q,-6.,6.)*p;vec3 A=.5*(texture(tC,vUv+r*(1./3.-.5)).rgb+texture(tC,vUv+r*(2./3.-.5)).rgb),B=A*.5+.25*(texture(tC,vUv-r*.5).rgb+texture(tC,vUv+r*.5).rgb);float L=lum(B);o0=vec4(L<lo||L>hi?A:B,1.);}`;
const QV='out vec2 vUv;void main(){vUv=uv;gl_Position=vec4(position.xy,0.,1.);}';
const damp=(a,b,k,dt)=>a+(b-a)*(1-Math.exp(-k*dt)),ease=t=>t*t*(3-2*t),v3=a=>V3(a[0],a[1],a[2]);
class View{
  constructor(cv){const T=THREE,g=this.gl=new T.WebGLRenderer({canvas:cv,antialias:false,powerPreference:'high-performance'});g.autoClear=false;g.outputColorSpace=T.LinearSRGBColorSpace;this.cam=new T.PerspectiveCamera(62,1,.25,1400);this.time=0;this.scale=1;this.quad=new T.Mesh(new T.PlaneGeometry(2,2));this.qs=new T.Scene();this.qs.add(this.quad);this.quad.frustumCulled=false;this.qc=new T.Camera();
    this.sh=new T.WebGLRenderTarget(2048,2048,{depthTexture:new T.DepthTexture(2048,2048,T.UnsignedIntType),minFilter:T.NearestFilter,magFilter:T.NearestFilter});this.sm=new T.Matrix4();this.looks={};this.off=V3(0,2,-8);this.at=V3(0,40,0);this.eye=V3();this.mode='chase';this.modeT=0;this.shake=0;this.hit=0;this.words=[];this.fx=[]}
  size(w,h,r){this.w=w;this.h=h;r*=this.scale;this.r=r;this.gl.setPixelRatio(r);this.gl.setSize(w,h,false);const W=Math.max(2,Math.floor(w*r)),H=Math.max(2,Math.floor(h*r)),T=THREE;this.rt?.dispose();this.rt2?.dispose();const o={minFilter:T.LinearFilter,magFilter:T.LinearFilter};this.rt=new T.WebGLMultipleRenderTargets(W,H,2,o);this.rt.texture[1].minFilter=this.rt.texture[1].magFilter=T.NearestFilter;this.rt.depthTexture=new T.DepthTexture(W,H,T.UnsignedIntType);this.rt2=new T.WebGLRenderTarget(W,H,o);this.W=W;this.H=H;this.cam.aspect=w/h;this.cam.updateProjectionMatrix()}
  mat(L,def,o={}){const T=THREE,U=this.U,u={...U,uK:{value:-1},uWho:{value:0},uFlash:{value:0},uBack:{value:V3(-1)},...(o.u||{})},side=o.side||T.FrontSide,m=new T.ShaderMaterial({glslVersion:T.GLSL3,vertexShader:VERT,fragmentShader:FRAG(L),uniforms:u,side,defines:def});
    m.dep=new T.ShaderMaterial({glslVersion:T.GLSL3,vertexShader:VERT,fragmentShader:'precision highp float;out vec4 o;void main(){o=vec4(1.);}',uniforms:u,side:T.DoubleSide,defines:{...def,DEPTH:1}});return m}
  build(k){const T=THREE,L=LOOKS[k];if(this.looks[k])return this.looks[k];const q=this.looks[k]={k,L,scene:new T.Scene(),chunks:new Map(),inst:{}};
    this.U={uSun:{value:V3(...L.sun).normalize()},uCam:{value:V3()},uTime:{value:0},uDot:{value:6},uSM:{value:this.sm},tSh:{value:this.sh.depthTexture},tSky:{value:null}};q.U=this.U;
    // sky, painted once
    const sky=new T.WebGLRenderTarget(4096,2048,{generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter,wrapS:T.RepeatWrapping});this.pass(new T.ShaderMaterial({glslVersion:T.GLSL3,vertexShader:QV,fragmentShader:COMMON+'in vec2 vUv;out vec4 o0;'+L.sky+'void main(){float a=(vUv.x-.5)*2.*PI,b=(vUv.y-.5)*PI;o0=vec4(sky(vec3(sin(a)*cos(b),sin(b),abs(cos(a))*cos(b))),1.);}'}),sky);this.U.tSky.value=sky.texture;
    q.wall=this.mat(L,{});q.prop=this.mat(L,{},{u:{uK:{value:0}}});q.city=new City(7,L.city);
    q.post=new T.ShaderMaterial({glslVersion:T.GLSL3,vertexShader:QV,fragmentShader:POST(L),uniforms:{tC:{value:null},tD:{value:null},tZ:{value:null},tSky:this.U.tSky,uRes:{value:new T.Vector2()},uSunP:{value:new T.Vector4()},uTime:this.U.uTime,uPx:{value:1},uFast:{value:0},uHit:{value:0},uTilt:{value:0},uFocus:{value:10},uNear:{value:this.cam.near},uFar:{value:this.cam.far},uInv:{value:new T.Matrix4()},uCam:this.U.uCam}});
    q.geo=n=>n==='tree'?treeGeo(L.city.tree===2):propGeo(n);q.instance=(n,max)=>{const m=new T.InstancedMesh(q.geo(n),q.prop,max);m.frustumCulled=false;m.count=0;q.scene.add(m);return q.inst[n]=m};
    // traffic
    const r=rnd(5);q.cars=L.cars.map((n,i)=>{const m=q.instance(n+(q.inst[n]?'#'+i:'')&&n,14);m.cars=Array.from({length:14},()=>{const d=r()<.5?1:-1;return{x:-d*(r()<.5?2.8:8),z:r()*520,v:d*(11+r()*4)}});return m});
    // people
    q.men=[0,1].map(i=>{const f=new Figure(PEOPLE_DATA[k][i]),u={B:{value:f.B},uK:{value:3},uWho:{value:i},uFlash:{value:0}},m=new T.Mesh(f.geo,this.mat(L,{SKIN:1},{u}));m.frustumCulled=false;q.scene.add(m);f.u=u;f.mesh=m;f.scale=k==='yarn'?1.45:1.3;f.big={summer:1.2,comic:1.06,noir:1.04}[k]||1;
      f.cloth=DRESS[k][i](f.j).map(o=>{const c=new Cloth(o),b=o.back?hex(o.col2).map(x=>x/255):null;c.mesh=new T.Mesh(c.geo,this.mat(L,{},{side:T.DoubleSide,u:{uK:{value:c.kind},uWho:{value:i},uFlash:u.uFlash,...(b?{uBack:{value:V3(...b)}}:{})}}));c.mesh.frustumCulled=false;q.scene.add(c.mesh);return c});
      f.rope=this.tube(q,L,i);f.shot=this.tube(q,L,i);f.loose=this.tube(q,L,i);f.pad=new T.Mesh(this.paint(k==='yarn'?new T.CylinderGeometry(.42,.42,.16,20).rotateZ(Math.PI/2):new T.IcosahedronGeometry(.2,1),hex(L.line[i])),q.prop);f.pad.visible=false;q.scene.add(f.pad);return f});
    // bits that fly off
    const bg=this.paint(k==='yarn'?new T.IcosahedronGeometry(1,2):new T.IcosahedronGeometry(1,2),[255,255,255]);q.bits=new T.InstancedMesh(bg,this.mat(L,{TINT:1},{u:{uK:{value:7}}}),220);q.bits.frustumCulled=false;q.tint=new T.InstancedBufferAttribute(new Float32Array(660),3);bg.setAttribute('tint',q.tint);q.scene.add(q.bits);
    const star=(a,b,n,c)=>{const s=new T.Shape();for(let i=0;i<n*2;i++){const t=i/n*Math.PI,R=i%2?a:b*(.72+.28*h01(i*1.7));s[i?'lineTo':'moveTo'](Math.cos(t)*R,Math.sin(t)*R)}const m=new T.Mesh(this.paint(new T.ShapeGeometry(s),c),new T.ShaderMaterial(q.star||(q.star=this.mat(L,{},{side:T.DoubleSide,u:{uK:{value:7}}}))));m.material=q.star;m.visible=false;m.frustumCulled=false;q.scene.add(m);return m},h01=x=>{const s=Math.sin(x*43.7)*999;return s-Math.floor(s)};
    const C={comic:['#1a0d28','#ffd21f','#ffffff'],noir:['#000000','#ffffff','#ffffff'],summer:['#ffd27a','#ffffff','#ffffff'],yarn:['#e8463b','#ffe2a0','#fff8ea']}[k].map(hex);q.stars=[star(1.0,2.5,13,C[0]),star(.8,2.05,13,C[1]),star(.42,1.05,11,C[2])];
    return q}
  paint(g,c){const n=g.attributes.position.count,a=new Uint8Array(n*4);for(let i=0;i<n;i++)a.set([...c,0],i*4);g.setAttribute('col',new THREE.BufferAttribute(a,4,true));return g}
  tube(q,L,i){const T=THREE,n=30,s=7,g=new T.BufferGeometry(),I=[];for(let a=0;a<n-1;a++)for(let b=0;b<s;b++){const c=(b+1)%s;I.push(a*s+b,a*s+c,(a+1)*s+b,a*s+c,(a+1)*s+c,(a+1)*s+b)}for(const[k,z]of[['position',3],['normal',3],['uv',2]])g.setAttribute(k,new T.BufferAttribute(new Float32Array(n*s*z),z));this.paint(g,hex(L.line[i]));g.setIndex(I);const m=new T.Mesh(g,this.mat(L,{},{side:T.DoubleSide,u:{uK:{value:4}}}));m.frustumCulled=false;m.visible=false;m.n=n;m.s=s;m.base=hex(L.line[i]);q.scene.add(m);return m}
  lay(m,a,b,r,o={}){ // a line from a to b; sag, wiggle
    m.visible=true;const{n,s}=m,P=m.geometry.attributes.position.array,N=m.geometry.attributes.normal.array,U=m.geometry.attributes.uv.array,d=b.clone().sub(a),l=d.length();d.normalize();const x=d.clone().cross(Math.abs(d.y)>.9?X_:Y_).normalize(),y=x.clone().cross(d),p=V3(),k=V3();for(let i=0;i<n;i++){const t=i/(n-1),e=Math.sin(t*Math.PI),w=(o.wig||0)*e;p.lerpVectors(a,b,t);p.y-=(o.sag||0)*4*t*(1-t);p.addScaledVector(x,w*Math.sin(t*22+this.time*50)).addScaledVector(y,w*Math.cos(t*17+this.time*43));for(let j=0;j<s;j++){const h=j/s*6.2832,c=Math.cos(h),z=Math.sin(h),q=(i*s+j);k.copy(x).multiplyScalar(c).addScaledVector(y,z);k.toArray(N,q*3);P[q*3]=p.x+k.x*r;P[q*3+1]=p.y+k.y*r;P[q*3+2]=p.z+k.z*r;U[q*2]=j/s;U[q*2+1]=t*l/(r*6)}}for(const q of['position','normal','uv'])m.geometry.attributes[q].needsUpdate=true;
    if(o.col){const C=m.geometry.attributes.col;for(let i=0;i<C.count;i++)C.setXYZ(i,...o.col.map(c=>c/255));C.needsUpdate=true}}
  pass(m,rt){this.quad.material=m;this.gl.setRenderTarget(rt);this.gl.render(this.qs,this.qc)}
  stream(q,z){const n=Math.floor(z/CITY.pitch);if(q.at===n)return;q.at=n;for(const[k,c]of q.chunks)if(k<n-2||k>n+7){q.scene.remove(c.m);c.g.dispose();q.chunks.delete(k)}for(let k=n-2;k<=n+7;k++)if(!q.chunks.has(k)){const c=q.city.build(k);c.m=new THREE.Mesh(c.g,q.wall);q.scene.add(c.m);q.chunks.set(k,c)}
    const by={};for(const c of q.chunks.values())for(const p of c.props)(by[p[0]]=by[p[0]]||[]).push(p);const M=new THREE.Matrix4(),Q=Qn();for(const k in q.statics||{})q.statics[k].count=0;q.statics=q.statics||{};for(const k in by){let m=q.statics[k];if(!m||m.instanceMatrix.count<by[k].length){if(m)q.scene.remove(m);m=q.statics[k]=new THREE.InstancedMesh(m?m.geometry:q.geo(k),q.prop,by[k].length+40);m.frustumCulled=false;q.scene.add(m)}by[k].forEach((p,i)=>m.setMatrixAt(i,M.compose(V3(p[1],p[2],p[3]),Q.setFromAxisAngle(Y_,p[4]),V3(p[5],p[5],p[5]))));m.count=by[k].length;m.instanceMatrix.needsUpdate=true}}
  burst(k,at,n,o={}){const r=Math.random;for(let i=0;i<n;i++){const v=V3(r()-.5,r()-.5,r()-.5).normalize().multiplyScalar((o.v||9)*(.4+r()));if(o.up)v.y=Math.abs(v.y)*o.up;v.z+=o.z??26;this.fx.push({p:at.clone(),v,t:0,life:(o.life||.7)*(.6+r()*.7),s:(o.s||.12)*(.5+r()),c:pickc(o.c||[[1,1,1]],r()),g:o.g??14,drag:o.drag??2})}if(this.fx.length>220)this.fx.splice(0,this.fx.length-220)}
  event(e,g,k){const L=LOOKS[k],at=e.at?v3(e.at):v3(g.p[e.i].pos),w=t=>this.words.push({t:pickc(L.words[t],Math.random()),p:at.clone(),i:e.i,kind:t}),C={comic:pal('#ffd21f','#ffffff','#e2203f'),noir:pal('#ffffff','#bbbbbb'),summer:pal('#ffffff','#ffe08a'),yarn:pal('#fff8ea','#ffe2a0',e.i?'#e8463b':'#3f86ea')}[k].map(c=>c.map(x=>x/255));
    if(e.k==='hit'){w('hit');this.hit=1;this.shake=1;this.star={p:at,t:0};this.burst(k,at,k==='yarn'?34:20,k==='yarn'?{c:C,v:6,s:.2,g:3,drag:3.5,life:1.2}:{c:C,v:13})}
    if(e.k==='yank'){w('yank');this.shake=.6;this.burst(k,at,12,{c:C})}if(e.k==='read')w('read');if(e.k==='snap')w('snap');
    if(e.k==='wall')this.burst(k,at,7,{c:C,v:4,s:.08});if(e.k==='let'||e.k==='snap'||e.k==='cut'){const p=g.p[e.i];if(p.last)this.looks[k].men[e.i].lost={a:v3(p.last),t:0,cut:e.k!=='let'}}
    if(e.k==='fall'){w('fall');this.shake=1;const c=k==='yarn'?C:k==='noir'?pal('#999999','#dddddd').map(c=>c.map(x=>x/255)):k==='comic'?pal('#ffffff','#f3e3c3','#ffd21f').map(c=>c.map(x=>x/255)):pal('#ffffff','#dff1ff').map(c=>c.map(x=>x/255));this.burst(k,at,90,{c,v:11,up:1.1,s:k==='yarn'?.5:.6,z:0,g:5,drag:2.6,life:1.7})}}
  person(f,p,o,dt,k,run){const L=LOOKS[k],vel=v3(p.vel),pos=v3(p.pos),st=p.state,sat=x=>clamp(x,0,1);let U=V3(0,1,0),F=V3(vel.x*.5,0,Math.max(6,vel.z)).normalize(),list,speed=11,spin=0,roll=0,aims=[],look=v3(o.pos).sub(pos);
    if(p.rope){const a=v3(p.rope.a),r=a.clone().sub(pos).normalize(),ph=(pos.z-a.z)/p.rope.L;U.lerp(r,.72).normalize();const b=sat(-ph*2-.15),s=sat(ph*2.1-.1);list=[[POSES.back,b],[POSES.swing,s],[POSES.tuck,Math.max(0,1-b-s)]];const arm=p.rope.a[0]>0?'L':'R';f.arm=arm;aims.push({arm,dir:a.clone().sub(f.w['arm'+arm]||pos),k:1});if(arm==='R')list=list.map(([q,w])=>[mirror(q),w])}
    else{const u=sat(vel.y/9),d=sat((-vel.y-3)/12);list=[[POSES.leap,u],[POSES.dive,d],[POSES.spread,1-Math.max(u,d)]];const pitch=-.15*u+1.0*d+.15;U.set(0,Math.cos(pitch),Math.sin(pitch)).applyQuaternion(Qn().setFromUnitVectors(Z_,F));if(p.side>0)list=list.map(([q,w])=>[mirror(q),w]);if(p.flip>.12&&p.flip<.98&&st==='air'){spin=-ease(1-(p.flip-.12)/.86)*Math.PI*2;list=[[POSES.ball,.85],[POSES.spread,.15]];U.set(0,1,0);speed=16}}
    if(st==='dodge'){const t=sat(p.t/R.dodgeT);roll=-ease(t)*Math.PI*2*(p.spin||1);list=[[POSES.roll,1]];speed=20}
    if(st==='kick'||p.land>0&&st==='air'){spin=0;F=p.land>0?v3(p.to):v3(o.pos).sub(pos);F.y*=.6;F.normalize();const fly=p.t>.12||p.land>0;U.set(0,1,0).addScaledVector(F,fly?-.75:.15).normalize();list=[[fly?POSES.kick:POSES.coil,1]];speed=fly?26:30}
    if(st==='hurt'){list=[[POSES.hurt,1]];spin=Math.min(p.t*2.6,2.3)*(f.i?1:-1)*.8;speed=24}
    if(p.shot){const s=p.shot;list=[...list.map(([q,w])=>[q,w*.45]),[POSES.pull,.55]];const arm=f.arm==='L'&&p.rope?'R':'L';f.arm2=arm;aims.push({arm,dir:v3(o.pos).sub(f.w['arm'+arm]||pos),k:1})}
    if(st==='out'||f.pose){list=[[f.pose||POSES.hurt,1]];if(f.pose){U.set(0,1,0);F.set(f.face||0,0,1).normalize();aims=[];look=null;roll=spin=0}}
    U.addScaledVector(F,-U.dot(F)*(p.rope?1:0));const z=F.clone(),y=U.normalize(),x=y.clone().cross(z).normalize();z.crossVectors(x,y);const Q=Qn().setFromRotationMatrix(new THREE.Matrix4().makeBasis(x,y,z));
    f.qs=f.qs||Q.clone();if(run<0)f.qs.copy(Q);f.acc=(f.acc||0)+dt;const step=L.fps?1/L.fps:0;let kdt=dt;if(step&&run>=0){if(f.acc<step)kdt=0;else{kdt=f.acc;f.acc=0;f.held=[spin,roll]}[spin,roll]=f.held||[spin,roll]}
    if(kdt||run<0){f.to(list,run<0?1:1-Math.exp(-speed*kdt));f.qs.slerp(Q,run<0?1:1-Math.exp(-9*kdt))}
    f.root.copy(f.qs).multiply(Qn().setFromAxisAngle(X_,-spin)).multiply(Qn().setFromAxisAngle(Z_,roll));f.pos.copy(pos);f.solve(aims,look&&look.length()<40&&st!=='hurt'&&!spin&&!roll?look:null);
    if(p.rope){const h=f.grip(f.arm).sub(f.w['arm'+f.arm]);} f.u.uFlash.value=p.stun>0&&p.t<.05?1:0;f.mesh.visible=st!=='out';for(const c of f.cloth){c.mesh.visible=f.mesh.visible;const n=run<0?50:1;for(let i=0;i<n;i++)c.step(f,f.pose?V3(3,0,16):vel,run<0?1/60:Math.min(dt,.033),this.time+i/60)}
    // lines
    const thick=(L.thick||1)*.028,red=k==='noir'?[255,255,255]:[255,60,40];
    if(p.rope){const h=f.grip(f.arm),a=v3(p.rope.a),t=sat(p.rope.t/.11),e=h.clone().lerp(a,t),weak=p.line<.28;this.lay(f.rope,h,e,thick,{wig:(1-sat(p.rope.t/.35))*.5+(weak?.05:0),col:weak&&Math.sin(this.time*38)>0?red:f.rope.base});f.pad.visible=t>=1;f.pad.position.copy(a)}else{f.rope.visible=false;f.pad.visible=false}
    if(p.shot){const s=p.shot,h=f.grip(f.arm2),t=s.hit?1:sat(s.t/.2),e=h.clone().lerp(v3(o.pos).add(V3(0,.3,0)),s.hit?1:t);this.lay(f.shot,h,e,thick*1.15,{wig:s.hit?0:.35*(1-t)+.05})}else f.shot.visible=false;
    const l=f.lost;if(l){l.t+=dt;if(l.t>.55)f.lost=null;const s=1-l.t/.55,e=l.a.clone().add(V3(0,-13*Math.sqrt(Math.max(s,0)),-6*s+l.t*6));this.lay(f.loose,l.a,e,thick*Math.max(s,.1),{wig:.7,sag:-.6})}else f.loose.visible=false}
  shot(g,dt,play){ // where the camera is
    const a=v3(g.p[0].pos),b=v3(g.p[1].pos),mid=a.clone().lerp(b,.5),d=a.distanceTo(b);this.modeT-=dt;
    if(!this.fixed){if(g.over&&g.lost>=0)this.mode='fall';else if(play)this.mode='chase';else if(this.modeT<0){const n=['chase','side','front','chase','low','side','high'];this.ci=((this.ci??-1)+1)%n.length;this.mode=n[this.ci];this.modeT=this.mode==='chase'?6:3.4;this.flipc=-(this.flipc||1);this.cut=true}}
    const m=this.fixed||this.mode,need=Math.max(Math.abs(a.y-b.y)*1.5,Math.hypot(a.x-b.x,a.z-b.z)*.8*Math.min(1,1.78/this.cam.aspect));let off,at,F,fov=62;const c=this.flipc||1;
    if(m==='chase'){F=a;const back=clamp((a.z-b.z+2)/12,0,1);off=V3(-a.x*.3-clamp(b.x-a.x,-5,5)*.2,1.5+back*2.4,-4.9-back*7-clamp(d-10,0,8)*.15);at=a.clone().addScaledVector(b.clone().sub(a).clampLength(0,9),.26).add(V3(-a.x*.12,.7,3.2));fov=60}
    else if(m==='side'){F=mid;const D=clamp(3.6+need*1.0,4.8,26),X=Math.min(D,11);off=V3((mid.x>2?-1:mid.x<-2?1:c)*X,.4,-1.8-Math.sqrt(D*D-X*X));at=mid.clone().add(V3(0,.2,.5));fov=50+clamp((need-14)*.9,0,24)}
    else if(m==='front'){F=mid;off=V3(c*2.4,-1.2,3.6+need*1.05+Math.abs(a.z-b.z)*.4);at=mid.clone().add(V3(0,.3,0));fov=50+clamp((need-14)*.8,0,20)}
    else if(m==='low'){F=mid;off=V3(c*2,-3.2-d*.2,-4-d*.4);at=mid.clone().add(V3(0,1.2,2));fov=66}
    else if(m==='high'){F=mid;off=V3(c*3,6+d*.4,-4.5-d*.3);at=mid.clone().add(V3(0,-1,2.5));fov=62}
    else{const p=v3(g.p[Math.max(0,g.lost)].pos);F=p;off=V3(4,5.2,-9);at=p.clone().add(V3(0,1.2,0));fov=58}
    if(this.cut||this.fresh){this.off.copy(off);this.lk=at.clone().sub(F);this.cut=false;this.F=F.clone()}const k=m==='fall'?2.5:4.5;this.off.set(damp(this.off.x,off.x,k,dt),damp(this.off.y,off.y,k,dt),damp(this.off.z,off.z,k,dt));this.F.lerp(F,m==='fall'?1-Math.exp(-6*dt):1);if(m!=='fall')this.F.copy(F);this.lk.lerp(at.clone().sub(F),1-Math.exp(-7*dt));
    const e=this.eye.copy(this.F).add(this.off);e.x=clamp(e.x,-13.6,13.6);e.y=Math.max(1.6,e.y);this.shake=Math.max(0,this.shake-dt*2.6);const s=this.still?0:this.shake*this.shake*.35;e.x+=s*Math.sin(this.time*71);e.y+=s*Math.cos(this.time*83);
    const C=this.cam;C.position.copy(e);C.up.set(0,1,0);C.lookAt(this.F.clone().add(this.lk));const sp=len(g.p[0].vel);C.fov=damp(C.fov,fov+(m==='chase'?clamp(sp-30,0,14)*.7:0)+(this.w<this.h?14:0),this.fresh?99:4,this.fresh?1:dt);if(m==='chase'){const roll=clamp(g.p[0].vel[0]*.012,-.16,.16);this.roll=damp(this.roll||0,roll,4,dt);C.rotateZ(this.roll)}C.updateProjectionMatrix();C.updateMatrixWorld();this.fast=m==='chase'||m==='low'?clamp((sp-33)/12,0,1):0;this.mid=mid}
  draw(g,k,dt,play){const q=this.build(k),L=q.L,U=q.U,T=THREE,gl=this.gl,still=dt<0;if(still)dt=0;this.time+=dt;const slow=g.stop>0?0:g.slow>0?.3:1,sdt=dt*slow;g.city=q.city;this.fresh=still||this.last!==k;if(this.last!==k){this.last=k;this.words=[];for(const f of q.men)for(const c of f.cloth)c.fresh=true}
    if(!this.lineup)this.shot(g,dt,play);else this.portrait(g,q);
    q.men.forEach((f,i)=>{f.i=i;this.person(f,g.p[i],g.p[1-i],sdt,k,still?-1:1)});this.stream(q,this.lineup?-90:this.cam.position.z+20);
    const M=new T.Matrix4(),Qt=Qn(),z0=this.cam.position.z;q.cars.forEach(m=>{m.cars.forEach((c,i)=>{const z=z0-60+(((c.z+c.v*this.time-z0+60)%520)+520)%520;m.setMatrixAt(i,M.compose(V3(c.x,.05,z),Qt.setFromAxisAngle(Y_,c.v>0?0:Math.PI),V3(1.15,1.15,1.15)))});m.count=14;m.instanceMatrix.needsUpdate=true});
    this.fx=this.fx.filter(f=>(f.t+=sdt)<f.life);let n=0;for(const f of this.fx){f.v.y-=f.g*sdt;f.v.multiplyScalar(1-Math.min(.9,f.drag*sdt*.4));f.p.addScaledVector(f.v,sdt);const s=f.s*(1-f.t/f.life)*(k==='yarn'?1.2:1);q.bits.setMatrixAt(n,M.compose(f.p,Qt.setFromEuler(new T.Euler(f.t*9,f.t*7,0)),V3(s,s,s)));q.tint.setXYZ(n,...f.c);n++}q.bits.count=n;q.bits.instanceMatrix.needsUpdate=true;q.tint.needsUpdate=true;
    const s=this.star;q.stars.forEach((m,i)=>{m.visible=!!s;if(s){const t=s.t/.26,z=(k==='comic'?1:.62)*(.35+ease(Math.min(1,t*2.2))*.75)*(t>.6?1-(t-.6)/.4:1);m.position.copy(s.p).addScaledVector(this.cam.position.clone().sub(s.p).normalize(),-.8+i*.05);m.quaternion.copy(this.cam.quaternion);m.rotateZ(.3+i*.2);m.scale.setScalar(Math.max(.01,z))}});if(s){s.p.addScaledVector(V3(0,0,1),27*sdt);s.t+=dt;if(s.t>.26)this.star=null}
    this.hit=Math.max(0,this.hit-dt*(k==='comic'||k==='noir'?9:4));
    // sun shadow
    const cz=this.lineup?this.at.z-50:z0+55,sun=U.uSun.value,o=new T.OrthographicCamera(-105,105,105,-105,1,420);o.position.set(0,45,Math.round(cz/4)*4).addScaledVector(sun,210);o.up.set(0,1,0);o.lookAt(0,45,Math.round(cz/4)*4);o.updateMatrixWorld();this.sm.multiplyMatrices(o.projectionMatrix,o.matrixWorldInverse);
    U.tSh.value=null;const all=[];q.scene.traverse(m=>{if(m.isMesh){m.main=m.material;m.material=m.material.dep;all.push(m)}});gl.setRenderTarget(this.sh);gl.clear();gl.render(q.scene,o);for(const m of all)m.material=m.main;U.tSh.value=this.sh.depthTexture;
    U.uCam.value.copy(this.cam.position);U.uTime.value=this.time;U.uDot.value=Math.max(3.2,this.H/170);
    gl.setRenderTarget(this.rt);gl.clear();gl.render(q.scene,this.cam);
    const u=q.post.uniforms;u.tC.value=this.rt.texture[0];u.tD.value=this.rt.texture[1];u.tZ.value=this.rt.depthTexture;u.uRes.value.set(this.W,this.H);u.uPx.value=Math.max(.8,this.H/760);u.uFast.value=this.still||this.lineup?0:this.fast;u.uHit.value=this.still?0:this.hit;u.uFocus.value=this.lineup?this.cam.position.distanceTo(this.at):Math.min(...g.p.map(p=>this.cam.position.distanceTo(v3(p.pos))));u.uInv.value.multiplyMatrices(this.cam.matrixWorld,this.cam.projectionMatrixInverse);
    this.pass(q.post,this.rt2);this.fin=this.fin||new T.ShaderMaterial({glslVersion:T.GLSL3,vertexShader:QV,fragmentShader:FXAA,uniforms:{tC:{value:null},uRes:{value:new T.Vector2()}}});this.fin.uniforms.tC.value=this.rt2.texture;this.fin.uniforms.uRes.value.set(this.W,this.H);this.pass(this.fin,null)}
  portrait(g,q){ // the two of them, close up, in the air above the avenue
    const z=g.p[0].pos[2]=g.p[1].pos[2]=300;g.p.forEach((p,i)=>{p.pos=[i?1.1:-1.1,30,z];p.vel=[0,0,0];p.rope=p.shot=null;p.state='air';p.flip=0;p.stun=0;const f=q.men[i];f.pose=i?mirror(POSES.heroB):mirror(POSES.heroA);f.face=i?-.45:.45});this.at=V3(0,30.05,z);const C=this.cam,e=V3(0,30.35,z+5.2*Math.max(1,1.45/C.aspect));C.position.copy(e);C.up.set(0,1,0);C.lookAt(this.at);C.fov=42;C.updateProjectionMatrix();C.updateMatrixWorld();this.fast=0;this.mid=this.at}
  unpose(){for(const k in this.looks)for(const f of this.looks[k].men)f.pose=null}
  project(p){const v=p.clone().project(this.cam);return[(v.x*.5+.5)*this.w,(-v.y*.5+.5)*this.h,v.z<1]}
}
const mirrors=new Map(),mirror=p=>{if(!mirrors.has(p)){const m=a=>[-a[0],a[1],a[2]],[a,b,c,d,e,f,g,h]=p.d;mirrors.set(p,{bend:[p.bend[0],-p.bend[1],-p.bend[2]],head:[p.head[0],-p.head[1]],d:[c,d,a,b,g,h,e,f].map(m),toe:p.toe})}return mirrors.get(p)};
POSES.heroA=P([-4,8,0],[0,-6],[.55,.78,.1],[-.1,.98,.1],[-.72,-.6,.2],[-.2,-.35,.9],[.2,-.62,.75],[.05,-.95,-.32],[-.14,-.97,-.1],[-.06,-.93,-.36],40);
POSES.heroB=P([-2,-8,0],[2,6],[.78,-.42,.35],[-.35,.35,.86],[-.8,-.42,.3],[.15,.45,.88],[.28,-.93,.18],[.12,-.93,-.34],[-.26,-.8,.52],[-.06,-.92,-.38],35);
