// Draws like a vector monitor: black solids that hide what is behind them, and glowing lines on their edges.
const VS_LINE=`#version 300 es
layout(location=0) in vec3 a;layout(location=1) in vec3 b;layout(location=2) in vec4 c;
uniform mat4 V,P;uniform vec2 size;uniform float px,flat2d,fade;out vec4 col;out vec2 q;out float len;out float wide;out float knot;
void main(){vec2 k=vec2[4](vec2(0,-1),vec2(0,1),vec2(1,-1),vec2(1,1))[gl_VertexID];vec4 A,B;float dim=1.;knot=flat2d>.5?.12:.7;
 if(flat2d>.5){A=vec4(a.xy/size*2.-1.,0,1);B=vec4(b.xy/size*2.-1.,0,1);A.y=-A.y;B.y=-B.y;}
 else{vec3 u=(V*vec4(a,1)).xyz,v=(V*vec4(b,1)).xyz;float n=-.06;if(u.z>n&&v.z>n){gl_Position=vec4(2,2,2,1);return;}
  if(u.z>n)u=mix(v,u,(n-v.z)/(u.z-v.z));if(v.z>n)v=mix(u,v,(n-u.z)/(v.z-u.z));dim=mix(1.,exp(-length(k.x<.5?u:v)/46.),fade);u*=.9965;v*=.9965;u.z+=.004;v.z+=.004;A=P*vec4(u,1);B=P*vec4(v,1);}
 vec2 s=A.xy/A.w*size*.5,t=B.xy/B.w*size*.5,d=t-s;len=length(d);d=len>1e-4?d/len:vec2(1,0);wide=c.a*px;float r=wide*2.6+1.;
 vec4 o=k.x<.5?A:B;vec2 e=(d*(k.x*2.-1.)+vec2(-d.y,d.x)*k.y)*r;q=vec2(k.x<.5?-r:len+r,k.y*r);o.xy+=e/size*2.*o.w;gl_Position=o;col=vec4(c.rgb*dim,1);}`;
const FS_LINE=`#version 300 es
precision highp float;in vec4 col;in vec2 q;in float len,wide,knot;out vec4 o;
void main(){float x=q.x-clamp(q.x,0.,len),w=max(wide,.75),g=exp(-(x*x+q.y*q.y)/(w*w)*1.15);float e=min(abs(q.x),abs(q.x-len));float dot_=exp(-(e*e+q.y*q.y)/(w*w*1.7))*knot;o=vec4(col.rgb*(g+dot_)*min(1.,wide/.75),0);}`;
const VS_FILL=`#version 300 es
layout(location=0) in vec3 a;layout(location=1) in vec3 c;uniform mat4 V,P;out vec3 col;void main(){col=c;gl_Position=P*V*vec4(a,1);}`;
const FS_FILL=`#version 300 es
precision highp float;in vec3 col;out vec4 o;void main(){o=vec4(col,1);}`;
const VS_FULL=`#version 300 es
out vec2 u;void main(){u=vec2(gl_VertexID&1,gl_VertexID>>1)*2.;gl_Position=vec4(u*2.-1.,0,1);}`;
const FS_BLUR=`#version 300 es
precision highp float;in vec2 u;uniform sampler2D t;uniform vec2 d;out vec4 o;
void main(){vec3 c=texture(t,u).rgb*.227;c+=(texture(t,u+d*1.385).rgb+texture(t,u-d*1.385).rgb)*.316;c+=(texture(t,u+d*3.23).rgb+texture(t,u-d*3.23).rgb)*.07;o=vec4(c,1);}`;
const FS_KEEP=`#version 300 es
precision highp float;in vec2 u;uniform sampler2D t,old;uniform float keep;out vec4 o;void main(){vec3 a=texture(t,u).rgb,b=texture(old,u).rgb*keep;o=vec4(max(a,b-.002),1);}`;
const FS_OUT=`#version 300 es
precision highp float;in vec2 u;uniform sampler2D t,b1,b2,b3;uniform float dim,hurt,bulge;out vec4 o;
void main(){vec2 p=u*2.-1.;p*=1.+bulge*vec2(.016,.028)*p.yx*p.yx;vec2 q=p*.5+.5;vec2 e=smoothstep(vec2(0),vec2(.004),q)*smoothstep(vec2(0),vec2(.004),1.-q);
 vec3 c=texture(t,q).rgb*1.25+texture(b1,q).rgb*.75+texture(b2,q).rgb*.75+texture(b3,q).rgb*.8;c+=vec3(.005,.007,.014);
 c=mix(c,vec3(dot(c,vec3(.35)))*vec3(1.,.3,.35),dim*.75);c+=vec3(1.,.08,.12)*hurt*pow(length(p)*.72,3.);
 o=vec4((1.-exp(-c*1.9))*e.x*e.y,1);}`;

class Screen{
  constructor(canvas){const gl=this.gl=canvas.getContext('webgl2',{antialias:false,alpha:false,powerPreference:'high-performance',preserveDrawingBuffer:!!self.KEEP});if(!gl)throw Error('This needs WebGL 2');this.canvas=canvas;
    this.half=!!gl.getExtension('EXT_color_buffer_float')||!!gl.getExtension('EXT_color_buffer_half_float');gl.getExtension('OES_texture_float_linear');
    const make=(v,f)=>{const p=gl.createProgram();for(const[t,s]of[[gl.VERTEX_SHADER,v],[gl.FRAGMENT_SHADER,f]]){const h=gl.createShader(t);gl.shaderSource(h,s);gl.compileShader(h);if(!gl.getShaderParameter(h,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(h));gl.attachShader(p,h)}gl.linkProgram(p);const u={};for(let i=0;i<gl.getProgramParameter(p,gl.ACTIVE_UNIFORMS);i++){const n=gl.getActiveUniform(p,i).name;u[n]=gl.getUniformLocation(p,n)}return{p,u}};
    this.line=make(VS_LINE,FS_LINE);this.fill=make(VS_FILL,FS_FILL);this.blur=make(VS_FULL,FS_BLUR);this.keep=make(VS_FULL,FS_KEEP);this.out=make(VS_FULL,FS_OUT);this.none=gl.createVertexArray();this.w=0;this.scale=1}
  batch(kind,still){const gl=this.gl,v=gl.createVertexArray(),b=gl.createBuffer(),L=kind==='line';gl.bindVertexArray(v);gl.bindBuffer(gl.ARRAY_BUFFER,b);
    (L?[[0,3,0],[1,3,12],[2,4,24]]:[[0,3,0],[1,3,12]]).forEach(([i,n,o])=>{gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,gl.FLOAT,false,L?40:24,o);if(L)gl.vertexAttribDivisor(i,1)});
    return{v,b,L,still,n:0,a:new Float32Array(4096),dirty:true,room:0}}
  resize(){const d=Math.min(devicePixelRatio||1,2)*this.scale,w=Math.max(2,Math.round(this.canvas.clientWidth*d)),h=Math.max(2,Math.round(this.canvas.clientHeight*d));if(w===this.w&&h===this.h)return;const gl=this.gl;this.w=this.canvas.width=w;this.h=this.canvas.height=h;
    for(const t of Object.values(this.t||{})){gl.deleteTexture(t.t);gl.deleteFramebuffer(t.f);t.d&&gl.deleteRenderbuffer(t.d)}
    const tex=(w,h,depth)=>{const t=gl.createTexture(),f=gl.createFramebuffer();w=Math.max(1,w|0);h=Math.max(1,h|0);gl.bindTexture(gl.TEXTURE_2D,t);gl.texImage2D(gl.TEXTURE_2D,0,this.half?gl.RGBA16F:gl.RGBA8,w,h,0,gl.RGBA,this.half?gl.HALF_FLOAT:gl.UNSIGNED_BYTE,null);
      for(const[k,v]of[[gl.TEXTURE_MIN_FILTER,gl.LINEAR],[gl.TEXTURE_MAG_FILTER,gl.LINEAR],[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE]])gl.texParameteri(gl.TEXTURE_2D,k,v);
      gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,t,0);let d=null;if(depth){d=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,d);gl.renderbufferStorage(gl.RENDERBUFFER,gl.DEPTH_COMPONENT24,w,h);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,gl.RENDERBUFFER,d)}
      gl.clearColor(0,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT);return{t,f,d,w,h}};
    this.t={main:tex(w,h,true),k0:tex(w,h),k1:tex(w,h)};[4,10,26].forEach((s,i)=>{this.t['a'+i]=tex(w/s,h/s);this.t['b'+i]=tex(w/s,h/s)})}
  send(b){const gl=this.gl;gl.bindVertexArray(b.v);if(b.still&&!b.dirty)return;gl.bindBuffer(gl.ARRAY_BUFFER,b.b);if(b.room<b.a.length){gl.bufferData(gl.ARRAY_BUFFER,b.a,b.still?gl.STATIC_DRAW:gl.DYNAMIC_DRAW);b.room=b.a.length}else gl.bufferSubData(gl.ARRAY_BUFFER,0,b.a,0,b.n);b.dirty=false}
  begin(cam){const gl=this.gl;this.resize();this.cam=cam;gl.bindFramebuffer(gl.FRAMEBUFFER,this.t.main.f);gl.viewport(0,0,this.w,this.h);gl.depthMask(true);gl.clearColor(0,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);gl.depthFunc(gl.LEQUAL);gl.disable(gl.CULL_FACE);
    const f=1/Math.tan(cam.fov/2),n=.02,F=900;this.P=new Float32Array([f*this.h/this.w,0,0,0,0,f,0,0,0,0,(F+n)/(n-F),-1,0,0,2*F*n/(n-F),0]);
    const c=Math.cos(cam.yaw),s=Math.sin(cam.yaw),C=Math.cos(cam.pitch),S=Math.sin(cam.pitch),R=[[c,0,-s],[s*S,C,c*S],[s*C,-S,c*C]],[x,y,z]=cam.at;this.R=R;
    this.V=new Float32Array([R[0][0],R[1][0],R[2][0],0,R[0][1],R[1][1],R[2][1],0,R[0][2],R[1][2],R[2][2],0,...R.map(r=>-(r[0]*x+r[1]*y+r[2]*z)),1])}
  fills(b,near){const gl=this.gl;if(!b.n)return;gl.useProgram(this.fill.p);gl.uniformMatrix4fv(this.fill.u.V,false,this.V);gl.uniformMatrix4fv(this.fill.u.P,false,this.P);this.send(b);gl.enable(gl.DEPTH_TEST);gl.depthMask(true);gl.disable(gl.BLEND);near?gl.depthRange(0,.03):gl.depthRange(.03,1);gl.drawArrays(gl.TRIANGLES,0,b.n/6)}
  lines(b,o={}){const gl=this.gl,u=this.line.u;if(!b.n)return;gl.useProgram(this.line.p);gl.uniformMatrix4fv(u.V,false,this.V);gl.uniformMatrix4fv(u.P,false,this.P);gl.uniform2f(u.size,o.hud?o.hud[0]:this.w,o.hud?o.hud[1]:this.h);gl.uniform1f(u.px,(o.hud?1:Math.max(.62,this.h/1080)));gl.uniform1f(u.flat2d,o.hud?1:0);gl.uniform1f(u.fade,o.fade||0);
    this.send(b);o.hud?gl.disable(gl.DEPTH_TEST):gl.enable(gl.DEPTH_TEST);gl.depthMask(false);gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE);o.near?gl.depthRange(0,.03):gl.depthRange(.03,1);gl.drawArraysInstanced(gl.TRIANGLE_STRIP,0,4,b.n/10)}
  end(o){const gl=this.gl,T=this.t;gl.disable(gl.DEPTH_TEST);gl.disable(gl.BLEND);gl.depthRange(0,1);gl.bindVertexArray(this.none);
    const pass=(pr,to,tx,set)=>{gl.useProgram(pr.p);gl.bindFramebuffer(gl.FRAMEBUFFER,to?to.f:null);gl.viewport(0,0,to?to.w:this.w,to?to.h:this.h);let i=0;for(const k in tx){gl.activeTexture(gl.TEXTURE0+i);gl.bindTexture(gl.TEXTURE_2D,tx[k].t);gl.uniform1i(pr.u[k],i++)}set&&set(pr.u);gl.drawArrays(gl.TRIANGLES,0,3)};
    pass(this.keep,T.k1,{t:T.main,old:T.k0},u=>gl.uniform1f(u.keep,o.keep));[T.k0,T.k1]=[T.k1,T.k0];
    let from=T.k0;for(let i=0;i<3;i++){const a=T['a'+i],b=T['b'+i];pass(this.blur,a,{t:from},u=>gl.uniform2f(u.d,.9/a.w,0));pass(this.blur,b,{t:a},u=>gl.uniform2f(u.d,0,1/a.h));pass(this.blur,a,{t:b},u=>gl.uniform2f(u.d,1/a.w,0));pass(this.blur,b,{t:a},u=>gl.uniform2f(u.d,0,1/a.h));from=b}
    pass(this.out,null,{t:T.k0,b1:T.b0,b2:T.b1,b3:T.b2},u=>{gl.uniform1f(u.dim,o.dim||0);gl.uniform1f(u.hurt,o.hurt||0);gl.uniform1f(u.bulge,o.bulge??1)})}
}
const add=(b,...v)=>{if(b.n+v.length>b.a.length){const a=new Float32Array(b.a.length*2);a.set(b.a);b.a=a}for(let i=0;i<v.length;i++)b.a[b.n++]=v[i]};
const line=(b,p,q,c,i=1,w=1.35)=>add(b,p[0],p[1],p[2]||0,q[0],q[1],q[2]||0,c[0]*i,c[1]*i,c[2]*i,w);
const face=(b,f,c,k=.012)=>{for(let i=1;i<f.length-1;i++)for(const p of[f[0],f[i],f[i+1]])add(b,p[0],p[1],p[2],c[0]*k,c[1]*k,c[2]*k)};

// ---- small sums with points
const mix=(a,b,t)=>[a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t],sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],unit=a=>{const l=Math.hypot(...a)||1;return a.map(x=>x/l)};
// A place: maps [right, up, back] to the world
const place=(at,yaw,pitch=0,roll=0)=>{const c=Math.cos(yaw),s=Math.sin(yaw),C=Math.cos(pitch),S=Math.sin(pitch),k=Math.cos(roll),m=Math.sin(roll);return p=>{let x=p[0]*k-p[1]*m,y=p[0]*m+p[1]*k,z=p[2];[y,z]=[y*C-z*S,y*S+z*C];return[at[0]+x*c+z*s,at[1]+y,at[2]-x*s+z*c]}};

class Pen{ // draws solid bits with edges, through a place
  constructor(F,L){this.F=F;this.L=L;this.m=p=>p;this.w=1.25;this.k=1}
  tube(rings,c,o={}){const R=rings.map(r=>r.map(this.m)),n=R[0].length;for(let j=0;j<R.length-1;j++)for(let i=0;i<n;i++){const k=(i+1)%n;face(this.F,[R[j][i],R[j][k],R[j+1][k],R[j+1][i]],c)}
    face(this.F,R[0],c);face(this.F,R[R.length-1],c);R.forEach((r,j)=>{const e=j===0||j===R.length-1?1:(o.mid??.45);for(let i=0;i<n;i++)line(this.L,r[i],r[(i+1)%n],c,e*this.k,this.w)});
    for(let j=0;j<R.length-1;j++)for(let i=0;i<n;i++)line(this.L,R[j][i],R[j+1][i],c,(o.side??.8)*this.k,this.w)}
  limb(a,b,ra,rb,c,o={}){const d=unit(sub(b,a)),h=Math.abs(d[1])>.9?[0,0,1]:[0,1,0],u=unit(cross(d,h)),v=cross(u,d),n=o.n||5,ring=(p,r)=>[...Array(n)].map((_,i)=>{const t=(i+.5)/n*2*Math.PI;return[0,1,2].map(k=>p[k]+(u[k]*Math.cos(t)+v[k]*Math.sin(t)*(o.flat||1))*r)});this.tube(o.mid?[ring(a,ra),ring(mix(a,b,.45),o.mid),ring(b,rb)]:[ring(a,ra),ring(b,rb)],c,{side:.62,mid:.4})}
  box(x,y,z,w,h,d,c,o={}){const t=o.top??1,q=[[-1,-1],[1,-1],[1,1],[-1,1]];this.tube([q.map(([a,b])=>[x+a*w/2,y-h/2,z+b*d/2]),q.map(([a,b])=>[x+a*w/2*t,y+h/2,z+b*d/2*(o.topd??t)])],c,{side:1})}
  round(x,y,z,r,l,c,n=8,r2=r){const g=(r,z)=>[...Array(n)].map((_,i)=>[x+Math.cos((i+.5)/n*2*Math.PI)*r,y+Math.sin((i+.5)/n*2*Math.PI)*r,z]);this.tube([g(r,z),g(r2,z-l)],c,{side:.7})} // along the barrel, forwards
  path(p,c,i=1,w){const q=p.map(this.m);for(let j=1;j<q.length;j++)line(this.L,q[j-1],q[j],c,i*this.k,w||this.w)}
}
function phaser(P,c,tip,charge,kick){ // the grip is at the origin, the barrel looks along -z
  P.box(0,.045,.03+kick,.07,.085,.25,c);P.box(0,.108,.05+kick,.034,.035,.15,c);P.box(0,-.06,.085+kick,.042,.13,.055,c);P.round(0,.05,-.095+kick,.024,.2,c,6);
  for(let i=0;i<3;i++)P.round(0,.05,-.13-i*.055+kick,.047-i*.004,.012,tip,8);
  for(let i=0;i<5;i++){const z=.115-i*.03+kick;P.path([[-.036,.03,z],[-.036,.062,z]],tip,i<charge*5?1:.12);P.path([[.036,.03,z],[.036,.062,z]],tip,i<charge*5?1:.12)}}
const MUZZLE=[0,.05,-.3];

// Two bones from a to b; bend says which way the joint goes.
function joint(a,b,l1,l2,bend){const d=sub(b,a),D=Math.min(Math.hypot(...d),l1+l2-.001),u=unit(d),x=(l1*l1-l2*l2+D*D)/(2*D),h=Math.sqrt(Math.max(0,l1*l1-x*x)),k=u[0]*bend[0]+u[1]*bend[1]+u[2]*bend[2],w=unit(bend.map((v,i)=>v-u[i]*k));return[a[0]+u[0]*x+w[0]*h,a[1]+u[1]*x+w[1]*h,a[2]+u[2]*x+w[2]*h]}

function fighter(P,p,o,t){ // o: suit, skin, hair, white
  const out=p.out>0,flick=out?(.32+.12*Math.sin(t*30)):p.safe>0?.55+.45*Math.sign(Math.sin(t*28)):1;P.k=flick;P.w=1.2;
  const go=Math.hypot(p.vx,p.vz),k=Math.min(1,go/4),M=place([p.x,p.y,p.z],p.yaw),s=Math.sin(p.yaw),c=Math.cos(p.yaw),side=(p.vx*c-p.vz*s)/6,ahead=(-p.vx*s-p.vz*c)/6;P.m=M;
  const low=1.75-p.tall,ph=p.step/1.55*Math.PI,air=!p.ground,hip=.92-low*.72+Math.abs(Math.sin(ph))*.035*k,H=[0,hip,.02],lean=-.10-ahead*.12-low*.18,ch=[side*.05,hip+.40,.0+lean],nk=[side*.06,hip+.57,lean*1.15];
  for(const q of[-1,1]){const w=Math.sin(ph+(q>0?Math.PI:0)),l=Math.max(0,Math.cos(ph+(q>0?Math.PI:0))),st=(1-k)*.12+.10,f=air?[q*.17,.28,q>0?-.12:.22]:[q*st+side*w*.34,.075+l*.2*k,-w*.36*ahead*1.2+(q>0?-.16:.2)*(1-k*.8)];
    const a=[q*.095,hip,.02],n=joint(a,f,.45,.44,[q*.25,0,-1]);P.limb(a,n,.088,.062,o.suit);P.limb(n,f,.062,.045,o.suit);
    P.tube([[[-.045,0,.075],[.045,0,.075],[.05,0,-.15],[-.05,0,-.15]],[[-.04,.07,.07],[.04,.07,.07],[.036,.045,-.13],[-.036,.045,-.13]]].map(r=>r.map(v=>[f[0]+v[0],f[1]-.075+v[1],f[2]+v[2]])),o.white,{side:1})}
  const oct=(y,z,w,d)=>[[-w,-d*.5],[-w*.55,-d],[w*.55,-d],[w,-d*.5],[w,d*.5],[w*.55,d],[-w*.55,d],[-w,d*.5]].map(([a,b])=>[ch[0]*(y-hip)*2+a,y,z+b]);
  P.tube([oct(hip-.05,.02,.135,.10),oct(hip+.13,.01+lean*.3,.125,.095),oct(hip+.40,lean,.19,.125),oct(hip+.52,lean*1.1,.13,.08)],o.suit,{mid:.6,side:.6});
  P.limb([ch[0],hip+.51,lean*1.1],[nk[0],nk[1]+.05,nk[2]-.01],.062,.05,o.skin);
  // the target on the vest, front and back
  for(const z of[-1,1]){const r=[...Array(9)].map((_,i)=>[ch[0]+Math.cos(i/4*Math.PI)*.062,hip+.33+Math.sin(i/4*Math.PI)*.062,lean*.85+z*.13]);P.path(r,o.white,out?.3:1.1,1.5);if(!out)P.path(r.map(v=>[ch[0]+(v[0]-ch[0])*.4,hip+.33+(v[1]-hip-.33)*.4,v[2]]),o.white,1.3,1.5)}
  // gun and arms: both hands on it, or hanging while it is off
  const sh=[[.2,hip+.47,lean],[-.2,hip+.47,lean]],pt=out?-.9:p.pitch,g=[.07,(out?hip+.12:hip+.42)+Math.sin(pt)*.35,lean-.42*Math.cos(pt)+(out?.1:0)],gm=place(g,0,pt),hand=[gm([0,-.05,.085]),gm([0,.0,-.1])];
  for(const i of[0,1]){const e=joint(sh[i],hand[i],.27,.25,[i?-.8:.8,-1,.2]);P.limb(sh[i],e,.06,.045,o.suit);P.limb(e,hand[i],.043,.03,o.skin);P.box(sh[i][0]+(i?-.02:.02),sh[i][1]+.055,sh[i][2],.13,.05,.13,o.suit,{top:.6})}
  P.m=v=>M(gm(v));phaser(P,o.white,o.white,out?0:p.power/10,p.kick*.05);
  // head
  const hd=place([nk[0],nk[1]+.13,nk[2]-.03],0,pt*.5+(out?-.35:0));P.m=v=>M(hd(v));
  const hx=(y,w,f,b)=>[[-w*.55,f],[w*.55,f],[w,f*.35],[w*.85,b*.8],[w*.4,b],[-w*.4,b],[-w*.85,b*.8],[-w,f*.35]].map(([a,z])=>[a,y,z]);
  P.tube([hx(-.115,.045,-.085,.04),hx(-.05,.074,-.098,.085),hx(.06,.086,-.10,.10)],o.skin,{mid:.18,side:.3});
  P.tube([hx(.055,.092,-.112,.108),hx(.12,.078,-.085,.09),hx(.15,.035,-.04,.045)],o.hair,{mid:.5,side:.5});
  for(const q of[-1,1]){P.path([[q*.012,.035,-.108],[q*.05,.045,-.106]],o.hair,1.1);P.path([[q*.014,.012,-.108],[q*.03,.022,-.108],[q*.046,.012,-.106],[q*.03,.004,-.108],[q*.014,.012,-.108]],o.white,1);const e=[...Array(7)].map((_,i)=>[q*.1,Math.sin(i/3*Math.PI)*.036,Math.cos(i/3*Math.PI)*.036+.01]);P.path(e,o.suit,1.2);P.path(e.map(v=>[q*.125,v[1],v[2]]),o.suit,1.2)}
  P.path([[0,.02,-.108],[-.006,-.022,-.125],[.012,-.026,-.11]],o.skin,.9);P.path([[-.026,-.062,-.102],[.026,-.062,-.102]],o.white,.9);
  P.path([...Array(9)].map((_,i)=>[Math.cos(i/8*Math.PI)*.115,Math.sin(i/8*Math.PI)*.15,.01]),o.suit,1.2);P.k=1;P.m=v=>v}
