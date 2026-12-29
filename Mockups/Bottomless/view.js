// Draws one moment of a Game in one of the LOOKS. Needs three.min.js, shapes.js, looks.js.
class View{
  constructor(canvas){
    const T=THREE,g=this.gl=new T.WebGLRenderer({canvas,antialias:false,powerPreference:'high-performance'});
    g.autoClear=false;g.outputColorSpace=T.LinearSRGBColorSpace;T.ColorManagement.enabled=false;
    this.cam=new T.PerspectiveCamera(76,1,.1,400);this.scene=new T.Scene();this.time=0;this.shake=0;this.flash=0;this.mats={};this.scale=1;
    this.u={t:{value:0},D0:{value:0},cam:{value:new T.Vector3()},camD:{value:0},fog:{value:new T.Color()},fogK:{value:.01},pix:{value:.001},
      S:{value:new Array(8).fill(-1e4)},pl:{value:[new T.Vector4(),new T.Vector4()]}};
    // the tube: a grid that moves down in whole steps, so what is on it stays put
    this.step=.75;const na=144,nk=290,pos=[],ix=[];for(let k=0;k<=nk;k++)for(let a=0;a<=na;a++)pos.push(a/na*Math.PI*2,k,0);
    for(let k=0;k<nk;k++)for(let a=0;a<na;a++){const i=k*(na+1)+a;ix.push(i,i+1,i+na+1,i+1,i+na+2,i+na+1)}
    const tg=new T.BufferGeometry();tg.setAttribute('position',new T.Float32BufferAttribute(pos,3));tg.setIndex(ix);
    this.tube=new T.Mesh(tg);this.tube.frustumCulled=false;this.put(this.tube,-1e6);
    this.slabs=[];const cg=new T.CircleGeometry(12.2,72);
    for(let i=0;i<9;i++){const m=new T.Mesh(cg);m.frustumCulled=false;m.visible=false;this.slabs.push(m);this.put(m,0)}
    this.crowd={};this.lineup=false;this.tintU={value:new THREE.Color(1,1,1)};
    // things in the air
    const bg=new T.InstancedBufferGeometry();bg.index=new T.BoxGeometry(1,1,1).index;const b=new T.BoxGeometry(1,1,1);bg.setAttribute('position',b.attributes.position);
    const N=170,s=new Float32Array(N*4);let q=3;const rn=()=>(q=q*16807%2147483647)/2147483647;for(let i=0;i<N*4;i++)s[i]=rn();
    bg.setAttribute('seed',new T.InstancedBufferAttribute(s,4));bg.instanceCount=N;
    this.bits=[0,1].map(i=>{const m=new T.Mesh(bg);m.frustumCulled=false;this.put(m,i?1e6:-9e5);return m});
    this.props=[];this.post();
  }
  put(m,order){const g=new THREE.Group();g.add(m);g.renderOrder=order;this.scene.add(g);m.userData.g=g;return g}
  get common(){return `precision highp float;precision highp int;
    uniform float t,D0,camD,fogK,pix;uniform vec3 cam,fog;uniform float S[8];uniform vec4 pl[2];
    ${SHAPES_GLSL}${NOISE}
    vec2 path(float d){return vec2(sin(d/71.)*13.+sin(d/173.)*16.,cos(d/93.)*11.+sin(d/211.)*14.);}
    vec2 dpath(float d){return vec2(cos(d/71.)*13./71.+cos(d/173.)*16./173.,-sin(d/93.)*11./93.+cos(d/211.)*14./211.);}
    vec2 mid(float d){return path(d)-path(D0)-dpath(D0)*(d-D0);}
    vec3 mist(vec3 c,float f){return mix(fog,c,exp(-pow(max(f-6.,0.)*fogK,1.7)));}`}
  static mid(d,D0){const p=d=>[Math.sin(d/71)*13+Math.sin(d/173)*16,Math.cos(d/93)*11+Math.sin(d/211)*14],e=[Math.cos(D0/71)*13/71+Math.cos(D0/173)*16/173,-Math.sin(D0/93)*11/93+Math.cos(D0/211)*14/211],a=p(d),b=p(D0);
    return[a[0]-b[0]-e[0]*(d-D0),a[1]-b[1]-e[1]*(d-D0)]}
  make(key){
    if(this.mats[key])return this.mats[key];const T=THREE,L=LOOKS[key],u=this.u,mk=(o)=>new T.ShaderMaterial({glslVersion:T.GLSL3,...o,uniforms:{...u,...(o.uniforms||{})}});
    const out='out vec4 o;';
    const bump=L.bump?`float hgt(float th,vec3 p){float h;${L.bump}return h;}`:'float hgt(float th,vec3 p){return 0.;}';
    const wall=mk({side:T.DoubleSide,uniforms:{base:{value:0}},
      vertexShader:this.common+`uniform float base;out float th;out vec3 wp;out vec3 nn;out float h;out float dd;${bump}
      vec3 at(float a,float d){float H=hgt(a,vec3(0.,0.,d));float r=${L.bump?'R+1.9':'R'}-H;return vec3(cos(a)*r,sin(a)*r,-d);}
      void main(){th=position.x;dd=base+position.y*${this.step.toFixed(3)};h=hgt(th,vec3(0.,0.,dd));vec3 P=at(th,dd);
        ${L.bump?'vec3 A=at(th+.02,dd)-P,B=at(th,dd+.15)-P;nn=normalize(cross(A,B));if(dot(nn,vec3(cos(th),sin(th),0.))>0.)nn=-nn;':'nn=vec3(-cos(th),-sin(th),0.);'}
        wp=vec3(P.xy+mid(dd),-(dd-D0));gl_Position=projectionMatrix*viewMatrix*vec4(wp,1.);}`,
      fragmentShader:this.common+out+`in float th;in vec3 wp;in vec3 nn;in float h;in float dd;
      void main(){vec3 n=normalize(nn),v=cam-wp;float far=length(v);v/=far;vec3 p=vec3(cos(th)*R,sin(th)*R,dd),c=vec3(0.);
        float occ=0.;for(int i=0;i<8;i++){float x=abs(dd-S[i]);occ+=exp(-x*.45);}occ=min(occ,1.);
        {${L.wall}}
        o=vec4(mist(max(c,0.),far),1.);}`});
    const T2=L.thick;
    const slab=()=>mk({transparent:true,depthWrite:false,uniforms:{kind:{value:0},abc:{value:new T.Vector3()},id:{value:0},sd:{value:0},holes:{value:[new T.Vector3(),new T.Vector3()]}},
      vertexShader:this.common+`uniform float sd;out vec3 wp;out vec2 q0;void main(){q0=position.xy;float f=sd-${(T2/2).toFixed(3)};wp=vec3(position.xy+mid(sd),-(f-D0));gl_Position=projectionMatrix*viewMatrix*vec4(wp,1.);}`,
      fragmentShader:this.common+out+`uniform int kind;uniform vec3 abc;uniform float id,sd;uniform vec3 holes[2];in vec3 wp;in vec2 q0;
      float cap(vec2 p,vec2 a,vec2 b,float r){p-=a;b-=a;return length(p-b*clamp(dot(p,b)/dot(b,b),0.,1.))-r;}
      float body(vec2 p,bool red){float x=abs(p.x);vec2 k=vec2(x,p.y);float d=length(p-vec2(0.,1.15))-.85;d=min(d,cap(p,vec2(0.,.3),vec2(0.,-.6),.75));d=min(d,cap(k,vec2(.5,.35),vec2(1.45,.75),.36));d=min(d,cap(k,vec2(1.45,.75),vec2(1.55,1.6),.36));d=min(d,cap(k,vec2(.35,-.8),vec2(1.05,-2.3),.42));${L.hole||''}return d-.12;}
      float flat_(vec2 q){float d=shape(kind,q,abc.x,abc.y,abc.z,t);for(int i=0;i<2;i++)if(holes[i].z>0.)d=max(d,-body(q-holes[i].xy,holes[i].z>1.5));return d;}
      ${L.round?`const float RD=${L.round.toFixed(2)},HT=${(T2/2).toFixed(2)};float solid(vec3 p){vec2 w=vec2(flat_(p.xy)+RD*.85,abs(p.z)-HT+RD*.85);return min(max(w.x,w.y),0.)+length(max(w,0.))-RD*.85;}`:''}
      void main(){vec3 rd=normalize(wp-cam);float T0=${T2.toFixed(3)},far0=length(wp-cam);vec2 q=q0;float tr=0.,tm=T0/max(-rd.z,.02),best=1e3,bt=0.;bool hit=false;float lx=max(length(rd.xy),.001);
        ${L.round?`for(int i=0;i<44;i++){vec3 P=vec3(q0+rd.xy*tr,HT+rd.z*tr);float d=solid(P);float w=d/((far0+tr)*pix);if(w<best){best=w;bt=tr;}if(d<.012){hit=true;break;}tr+=max(d*.85,.02);if(tr>tm)break;}`
        :`for(int i=0;i<30;i++){float d=flat_(q0+rd.xy*tr);float w=d/((far0+tr)*pix);if(w<best){best=w;bt=tr;}if(d<.008){hit=true;break;}tr+=max(d*.9,.02)/lx;if(tr>tm)break;}`}
        float al=1.;if(!hit){tr=bt;al=clamp(1.-best*.7,0.,1.);if(al<.02)discard;}
        q=q0+rd.xy*tr;float d=flat_(q);float z=clamp(tr*-rd.z/T0,0.,1.);float front=tr<.02?1.:0.;vec2 e=vec2(.03,0.);
        vec2 gr=vec2(flat_(q+e.xy)-flat_(q-e.xy),flat_(q+e.yx)-flat_(q-e.yx));gr/=max(length(gr),1e-4);
        ${L.round?`vec3 P=vec3(q,HT+rd.z*tr);vec3 n=normalize(vec3(solid(P+e.xyy)-solid(P-e.xyy),solid(P+e.yxy)-solid(P-e.yxy),solid(P+e.yyx)-solid(P-e.yyx))+1e-5);front=1.;`:`vec3 n=front>.5?vec3(0.,0.,1.):vec3(gr,0.);if(front>.5&&d>-.14)n=normalize(vec3(gr*(1.+d/.14),.8));`}
        float far=far0+tr;vec3 v=-rd,c=vec3(0.);float sh=0.;
        for(int i=0;i<2;i++){float ah=sd-pl[i].z;if(ah>0.&&pl[i].w>0.)sh+=smoothstep(1.5+ah*.02,.4,length((q-pl[i].xy)*vec2(1.,.8)))*exp(-ah/38.);}sh=min(sh,1.);
        {${L.slab}}
        c*=1.-.35*(1.-front)*z;
        o=vec4(mist(max(c,0.),far),al);}`});
    const cards=L.bits==='cards';
    const bits=[0,1].map(near=>mk({transparent:true,depthWrite:false,uniforms:{spd:{value:0}},side:T.DoubleSide,
      vertexShader:this.common+`in vec4 seed;uniform float spd;out float al;out float far;void main(){
        float len=${near?'9.':'150.'};float d=camD+${near?'.5':'8.'}+mod(seed.x*len*7.-camD*${cards&&!near?'.55':'1.'}+${cards?'0.':'t*2.'},len);
        float a=seed.y*TAU+t*.1*(seed.z-.5),r=${near?'3.5+6.':'9.4*'}${near?'*':''}sqrt(seed.z);
        vec3 s=${cards?(near?'vec3(.012,.012,.3+spd*.012)':'vec3(.34,.48,.015)'):`vec3(${near?.012:.035})*(.6+seed.w)*vec3(1.,1.,${near?'20.+spd*.5':'6.+spd*.35'})`};
        vec3 q=position*s;${cards&&!near?'float g=t*(1.+seed.w*2.)+seed.x*9.;q.yz*=rot(g);q.xy*=rot(g*.7+seed.y*6.);':''}
        vec3 w=vec3(q.xy+vec2(cos(a),sin(a))*r+mid(d),q.z-(d-D0));far=length(w-cam);al=smoothstep(len,len*.7,d-camD)*smoothstep(0.,${near?'1.5':'4.'},d-camD)*${near?'.35':'.85'};${cards&&!near?'if(seed.w>.42)w=vec3(1e4);':''}gl_Position=projectionMatrix*viewMatrix*vec4(w,1.);}`,
      fragmentShader:this.common+out+`in float al;in float far;void main(){vec3 c;${L.bit}o=vec4(mist(c,far),al);}`}));
    return this.mats[key]={wall,slabs:this.slabs.map(slab),bits}
  }
  // ---- the players: models in people.js
  // mode 0 painted, 1 flat with a hard shadow, 2 cut glass, 3 gummy. pat 1 rings, 2 bands, 3 checks, 4 spiral, 5 bands along a ribbon
  solidMat(col,o={}){const x=new THREE.ShaderMaterial({glslVersion:THREE.GLSL3,defines:{...(o.mode===2?{GLASS:1}:{}),...(o.ribbon?{RIBBON:1}:{})},uniforms:{...this.u,col:{value:new THREE.Color(...col)},col2:{value:new THREE.Color(...(o.col2||[1,1,1]))},mode:{value:o.mode||0},pat:{value:o.pat||0},k:{value:o.k||0},emit:{value:o.emit||0},tint:this.tintU,glow:{value:0},rim:{value:o.rim??.9}},
    vertexShader:`out vec3 n;out vec3 w;out vec3 lp;
      #ifdef GLASS
      in vec3 bary;in vec3 cen;out vec3 bc;flat out vec3 fc;
      #endif
      #ifdef RIBBON
      in vec3 along;
      #endif
      void main(){vec4 p=modelMatrix*vec4(position,1.);w=p.xyz;lp=position;
      #ifdef GLASS
      bc=bary;fc=cen;
      #endif
      #ifdef RIBBON
      lp=along;
      #endif
      n=normalize(mat3(modelMatrix)*(normal/vec3(dot(modelMatrix[0],modelMatrix[0]),dot(modelMatrix[1],modelMatrix[1]),dot(modelMatrix[2],modelMatrix[2]))));gl_Position=projectionMatrix*viewMatrix*p;}`,
    fragmentShader:this.common+`uniform vec3 col,col2,tint;uniform int mode,pat;uniform float glow,rim,k,emit;in vec3 n;in vec3 w;in vec3 lp;
      #ifdef GLASS
      in vec3 bc;flat in vec3 fc;
      #endif
      out vec4 o;void main(){vec3 N=normalize(n);if(!gl_FrontFacing)N=-N;vec3 v=cam-w;float f=length(v);v/=f;vec3 L=normalize(vec3(-.35,.65,.7)),b=col;
      if(pat>0){float a=atan(lp.y,lp.x),r=length(lp.xy),g=pat==1?sin(r*k*TAU):pat==2||pat==5?sin(lp.y*k*TAU):pat==3?sin(lp.y*k*TAU)*sin(atan(lp.z,lp.x)*4.):sin(a*3.+r*k*7.);
        b=mix(col,col2,clamp((g-.12)/(fwidth(g)*1.2+.001)+.5,0.,1.));}
      float d=.5+.5*dot(N,L),r=pow(1.-max(dot(N,v),0.),3.);vec3 H=normalize(L+v),c;float nh=max(dot(N,H),0.);
      if(mode==1)c=b*(.42+.58*step(.40,d));
      else if(mode==3){float e=1.-max(dot(N,v),0.);float bub=smoothstep(.62,.8,vn(w.xy*0.+lp.xy*9.+lp.z*5.));
        c=b*(.30+.55*d+1.1*e*e)+(b*.6+.16)*pow(e,1.6)*.75+b*bub*.32;float under=max(dot(N,normalize(vec3(.3,-.8,.4))),0.);c+=(b+.05)*under*under*.55;c+=vec3(1.)*(pow(nh,90.)*1.5+pow(nh,14.)*.13);}
      #ifdef GLASS
      else if(mode==2){float h=h2(fc.xy*7.3+fc.z*3.1);vec3 wd=max(fwidth(bc),vec3(1e-4));vec3 e3=bc/wd;float ed=min(min(e3.x,e3.y),e3.z);float ed2=min(min(bc.x,bc.y),bc.z);
        c=b*(.50+.95*h)*(.65+.6*d)+b*b*.5;c+=vec3(1.,.9,.7)*pow(nh,24.)*.30;c*=mix(.05,1.,smoothstep(.0,1.,min(ed*.55,ed2*22.)));c*=.86;}
      #endif
      else{c=b*(d*d*1.15+.12)*tint+(fog*.8+.12)*r*rim*.9;c+=vec3(1.,.92,.8)*k*(pat==0?1.:0.)*pow(nh,30.)*.8;}
      c+=b*emit;c=mix(c,vec3(1.),glow);o=vec4(mist(c,f),1.);}`});return x}
  inkMat(){return this.ink||(this.ink=new THREE.ShaderMaterial({glslVersion:THREE.GLSL3,side:THREE.BackSide,uniforms:{...this.u},
    vertexShader:`uniform vec3 cam;out vec3 w;void main(){vec4 p=modelMatrix*vec4(position,1.);vec3 n=normalize(mat3(modelMatrix)*(normal/vec3(dot(modelMatrix[0],modelMatrix[0]),dot(modelMatrix[1],modelMatrix[1]),dot(modelMatrix[2],modelMatrix[2]))));p.xyz+=n*.0032*length(cam-p.xyz)*projectionMatrix[1][1]*.0+n*(.012+.0014*length(cam-p.xyz));w=p.xyz;gl_Position=projectionMatrix*viewMatrix*p;}`,
    fragmentShader:this.common+`in vec3 w;out vec4 o;void main(){o=vec4(mist(vec3(.012,.008,.010),length(cam-w)),1.);}`}))}
  people(key){if(!this.crowd[key])this.crowd[key]=[person(this,key,0),person(this,key,1)];for(const k in this.crowd)for(const p of this.crowd[k])p.root.userData.g.visible=k===key;return this.crowd[key]}
  poseKid(k,p,g,c,i){
    const t=this.time*1+k.ph,s=Math.sin,out=p.out,fl=out?2.4:p.safe>0?1.8:1,L=this.lineup;
    k.lx+=(p.vx-k.lx)*.12;k.ly+=(p.vy-k.ly)*.12;if(L)k.lx=k.ly=0;
    const o=View.mid(g.d,c.D0);
    if(L){k.root.position.set((i?1:-1)*(this.w<this.h?1.25:1.75),.12+.05*s(t*2),0);k.root.rotation.set(.04*s(t*1.3),Math.PI+this.time*.7+(i?.5:-.5),0)}
    else{k.root.position.set(p.x+o[0],p.y+o[1]+.06*s(t*3),out?out*9:0);
      k.root.rotation.set(k.ly*.032+.12*s(t*1.7)+(out?p.spin*.6:0),k.lx*.04+(out?p.spin*.3:0),-k.lx*.035+.07*s(t*2.1)+p.spin*1.1)}
    k.head.rotation.set(L?.04*s(t*2):-.32+.05*s(t*4)-k.ly*.01,-k.lx*.02,-k.lx*.02);
    for(const n of['l','r']){const j=k.J[n],q=j.s,w=s(t*9+q)*.13*fl,w2=s(t*11+q*2.)*.16*fl;
      if(L){j.ua.rotation.set(.1*s(t*2),0,-q*(2.25+.05*s(t*2+q)));j.fa.rotation.set(-.25,0,-q*.2);j.ul.rotation.set(0,0,Math.PI+q*.13);j.ll.rotation.set(.06,0,-q*.08);continue}
      j.ua.rotation.set(.45+w,0,-q*(1.28+w2*.6-k.ly*.012));j.fa.rotation.set(.30+w2,0,q*(1.15+w));
      j.ul.rotation.set(-.32+w*.8,0,Math.PI+q*(.42+w2*.4));j.ll.rotation.set(-.95-w2*.7,0,-q*.12)}
    for(const e of k.extra)if(e.ear)e.o.rotation.set((L?.12:.75)+.14*s(t*7+e.s)*(L?.3:1),0,-e.s*(.16+.05*s(t*5)));else e.o.rotation.set(.25,-e.s*((L?.35:.75)+.16*s(t*(L?2.5:6))),0);
    const blink=!L&&p.safe>0&&Math.floor(p.safe*9)%2&&!out;for(const m of k.mats)m.uniforms.glow.value=blink?.7:0;
    // what flies behind, in their own colour, so you find yourself at once
    k.scarf.visible=!L;const a=k.scarf.geometry.attributes,P=a.position.array,N=a.normal.array,b=k.root.position;for(let j=0;j<k.n;j++){const f=j/(k.n-1),len=f*k.trail[1],wd=k.trail[0]*(1-.25*f);
      const sx=b.x-k.lx*.05*len*f+s(t*8-f*7)*.34*f+.1*f*(i?1:-1),sy=b.y+.55-k.ly*.05*len*f+s(t*6.3-f*6+1)*.26*f+.75*f,sz=b.z+.42+len,an=s(t*5-f*4)*.9;
      for(const e of[0,1]){const v=(e*2-1)*wd,o=(j*2+e)*3;P[o]=sx+Math.cos(an)*v;P[o+1]=sy+Math.sin(an)*v;P[o+2]=sz;N[o]=-Math.sin(an);N[o+1]=Math.cos(an);N[o+2]=.5}}
    a.position.needsUpdate=a.normal.needsUpdate=true;
    k.root.userData.g.renderOrder=-(g.d-(out?out*9:0))+(i?.01:0);
    k.root.userData.g.visible=L||!(out&&out>1.0)}
  // ---- things that fall with you
  dressProps(key){
    for(const p of this.props)this.scene.remove(p.g);this.props=[];const T=THREE,m=c=>this.solidMat(c,{rim:.9}),add=(g,geo,mat,x=0,y=0,z=0,r)=>{const o=new T.Mesh(geo,mat);o.position.set(x,y,z);if(r)o.rotation.set(...r);g.add(o);return o};
    const V=(x,y)=>new T.Vector2(x,y),make={
      cup(){const g=new T.Group(),w=m([.88,.86,.8]),b=m([.05,.16,.42]),q=m([.23,.09,.02]);w.side=T.DoubleSide;add(g,new T.LatheGeometry([V(0,-.5),V(.3,-.5),V(.34,-.42),V(.62,-.1),V(.74,.35),V(.8,.5),V(.72,.35),V(.58,-.05),V(0,-.3)],28),w);add(g,new T.TorusGeometry(.785,.03,8,32),b,0,.48,0,[Math.PI/2,0,0]);add(g,new T.TorusGeometry(.26,.07,8,18),w,.86,.1,0);add(g,new T.CircleGeometry(.68,24),q,0,.25,0,[-Math.PI/2,0,0]);add(g,new T.LatheGeometry([V(0,-.8),V(.5,-.78),V(1.15,-.6),V(1.17,-.56),V(.5,-.72),V(0,-.74)],32),w,0,-.25,0);return g},
      chair(){const g=new T.Group(),w=m([.20,.07,.022]),r=m([.42,.03,.045]);for(const x of[-.6,.6])for(const z of[-.6,.6])add(g,new T.CylinderGeometry(.08,.05,1.1,8),w,x,-.6,z);add(g,new T.BoxGeometry(1.5,.18,1.5),w);add(g,new T.SphereGeometry(.7,20,12),r,0,.1,0).scale.set(1,.3,1);for(const x of[-.65,.65])add(g,new T.CylinderGeometry(.07,.08,1.9,8),w,x,.95,-.65);add(g,new T.CapsuleGeometry(.42,.6,6,16),r,0,1.15,-.65).scale.set(1.1,1,.3);add(g,new T.TorusGeometry(.62,.09,8,20,Math.PI),w,0,1.75,-.65);return g},
      clock(){const g=new T.Group(),b=m([.95,.62,.16]),f=m([.88,.82,.66]),k=m([.02,.02,.025]);add(g,new T.CylinderGeometry(.85,.85,.35,32),b,0,0,0,[Math.PI/2,0,0]);add(g,new T.TorusGeometry(.85,.1,10,36),b,0,0,.18);add(g,new T.CircleGeometry(.77,32),f,0,0,.19);for(let i=0;i<12;i++){const a=i*Math.PI/6;add(g,new T.BoxGeometry(.05,.16,.02),k,Math.sin(a)*.62,Math.cos(a)*.62,.2,[0,0,-a])}add(g,new T.BoxGeometry(.07,.5,.02),k,.1,.17,.22,[0,0,-.6]);add(g,new T.BoxGeometry(.05,.62,.02),k,-.2,.18,.22,[0,0,.8]);add(g,new T.TorusGeometry(.2,.06,8,18),b,0,1.1,0);return g},
      key(){const g=new T.Group(),b=m([.95,.62,.16]);add(g,new T.TorusGeometry(.4,.1,10,24),b,0,1,0);add(g,new T.CylinderGeometry(.09,.09,1.7,10),b,0,-.25,0);add(g,new T.BoxGeometry(.4,.14,.12),b,.22,-.95,0);add(g,new T.BoxGeometry(.3,.14,.12),b,.18,-.65,0);return g},
      duck(){const g=new T.Group(),y=m([1,.68,.03]),r=m([.95,.25,.02]),k=m([.01,.01,.01]);add(g,new T.SphereGeometry(.7,24,16),y).scale.set(1,.75,1.25);add(g,new T.SphereGeometry(.45,24,16),y,0,.75,.45);add(g,new T.SphereGeometry(.2,14,10),r,0,.7,.92).scale.set(1.2,.45,1);add(g,new T.ConeGeometry(.3,.6,12),y,0,.25,-.95,[-.9,0,0]);for(const x of[-.2,.2])add(g,new T.SphereGeometry(.07,10,8),k,x,.88,.82);return g},
      bone(){const g=new T.Group(),w=m([.86,.80,.62]),k=m([.03,.01,.01]);add(g,new T.CylinderGeometry(.06,.05,2.2,8),w);for(let i=0;i<5;i++){const a=.62-.09*i;for(const s of[-1,1])add(g,new T.CylinderGeometry(.05,.03,a*1.4,6),w,s*a*.55,.55-i*.36,0,[0,0,s*1.15])}const h=add(g,new T.ConeGeometry(.5,.9,4),w,0,1.45,0);h.scale.z=.45;add(g,new T.SphereGeometry(.09,8,6),k,.16,1.4,.18);for(const s of[-1,1])add(g,new T.ConeGeometry(.22,.7,3),w,s*.24,-1.2,0,[0,0,-s*2.5]).scale.z=.3;return g},
      boot(){const g=new T.Group(),b=m([.17,.075,.025]),s=m([.02,.015,.012]);b.side=T.DoubleSide;add(g,new T.CylinderGeometry(.46,.4,1.3,20,1,true),b,0,.45,0);add(g,new T.SphereGeometry(.45,20,14),b,0,-.25,.0);add(g,new T.CapsuleGeometry(.4,.7,8,16),b,0,-.35,.45,[Math.PI/2,0,0]).scale.set(1,1,.85);add(g,new T.BoxGeometry(.8,.16,1.75),s,0,-.75,.3);return g},
      hat(){const g=new T.Group(),y=m([.95,.58,.02]);add(g,new T.SphereGeometry(.75,28,14,0,Math.PI*2,0,Math.PI/2),y);add(g,new T.CylinderGeometry(.98,1.0,.07,30),y,0,0,.1);add(g,new T.CapsuleGeometry(.1,1.0,4,10),y,0,.62,0,[Math.PI/2,0,0]);return g},
      barrel(){const g=new T.Group(),r=m([.55,.06,.03]),k=m([.12,.13,.14]);add(g,new T.CylinderGeometry(.62,.62,1.7,28),r);for(const y of[-.82,-.28,.28,.82])add(g,new T.TorusGeometry(.63,.045,8,28),k,0,y,0,[Math.PI/2,0,0]);return g}},
      list={rabbit:['cup','chair','clock','key','cup'],throat:['duck','bone','boot','duck'],shaft:['hat','barrel','hat']}[key]||[];
    list.forEach((n,i)=>{const o=make[n]();o.scale.setScalar(1.15);const g=this.put(o,0);this.props.push({o,g,n,i})})}
  post(){
    const T=THREE;this.q=new T.Mesh(new T.PlaneGeometry(2,2));this.q.frustumCulled=false;this.qs=new T.Scene();this.qs.add(this.q);this.qc=new T.Camera();
    const rt=()=>new T.WebGLRenderTarget(4,4,{type:T.HalfFloatType,depthBuffer:false});this.rt=new T.WebGLRenderTarget(4,4,{type:T.HalfFloatType,samples:4});this.b=[rt(),rt()];
    const vs='out vec2 u;void main(){u=position.xy*.5+.5;gl_Position=vec4(position.xy,0.,1.);}',f=(u,s)=>new T.ShaderMaterial({glslVersion:T.GLSL3,depthTest:false,depthWrite:false,uniforms:u,vertexShader:vs,fragmentShader:'precision highp float;in vec2 u;out vec4 o;'+s});
    this.mb=f({a:{value:null},d:{value:new T.Vector2()},cut:{value:0}},`uniform sampler2D a;uniform vec2 d;uniform float cut;void main(){vec3 c=vec3(0.);float w=0.;for(int i=-6;i<=6;i++){float g=exp(-float(i*i)/14.);vec3 s=min(texture(a,u+d*float(i)).rgb,vec3(4.));c+=g*(cut>0.?max(s-cut,0.):s);w+=g;}o=vec4(c/w,1.);}`);
    this.mc=f({a:{value:null},b:{value:null},bl:{value:0},v:{value:new T.Vector2(.5,.5)},sp:{value:0},fl:{value:0},t:{value:0},gn:{value:0},as:{value:1},tn:{value:new T.Color(1,1,1)}},
      `uniform sampler2D a,b;uniform vec2 v;uniform float bl,sp,fl,t,gn,as;uniform vec3 tn;void main(){vec2 k=u-v;float r=length(k*vec2(as,1.))/max(1.,as*.8);float s=sp*smoothstep(.28,1.,r);vec3 c=vec3(0.);
      float j=fract(sin(dot(gl_FragCoord.xy,vec2(12.98,78.2)))*43758.5);for(int i=0;i<8;i++){float f=1.-s*(float(i)+j)/8.;c+=vec3(texture(a,v+k*(f+s*.05)).r,texture(a,v+k*f).g,texture(a,v+k*(f-s*.05)).b);}c/=8.;
      c+=texture(b,u).rgb*bl;c*=tn;c*=1.-.42*smoothstep(.45,1.15,r);c=c*(2.51*c+.03)/(c*(2.43*c+.59)+.14);c=pow(clamp(c,0.,1.),vec3(1./2.2));
      c=mix(c,vec3(.95,.12,.06),fl*smoothstep(.2,.9,r)*.8);c+=(fract(sin(dot(gl_FragCoord.xy+fract(t)*91.,vec2(39.34,11.13)))*4358.5)-.5)*(gn+.008);o=vec4(c,1.);}`)}
  size(w,h,dpr){this.w=w;this.h=h;const k=dpr*this.scale;this.gl.setPixelRatio(k);this.gl.setSize(w,h,false);const W=Math.max(2,Math.round(w*k)),H=Math.max(2,Math.round(h*k));this.rt.setSize(W,H);for(const b of this.b)b.setSize(W>>2||1,H>>2||1);
    this.cam.aspect=w/h;this.cam.fov=w<h?92:76;this.cam.updateProjectionMatrix();this.pix=2*Math.tan(this.cam.fov*Math.PI/360)/H}
  draw(g,key,dt){
    const L=LOOKS[key],M=this.make(key),u=this.u;if(this.key!==key){this.key=key;this.dressProps(key)}
    this.time+=dt;this.shake*=Math.exp(-dt*6);this.flash*=Math.exp(-dt*3.5);
    const me=g.p[0].out?g.p[1]:g.p[0],D0=g.d,back=9.4;
    if(this.cx===undefined){this.cx=me.x;this.cy=me.y}const ot=g.p[1].out||g.p[0].out?me:g.p[1],mx=me.x*.78+ot.x*.22,my=me.y*.78+ot.y*.22,e=1-Math.exp(-dt*7);this.cx+=(mx-this.cx)*e;this.cy+=(my-this.cy)*e;
    const sk=this.shake,s=Math.sin,T=this.time,cm=View.mid(D0-back,D0);
    this.cam.position.set(this.cx*.76+cm[0]+s(T*71)*sk*.5,this.cy*.76+.5+cm[1]+s(T*83)*sk*.5,back);
    this.cam.up.set(-me.vx*.004+s(T*.31)*.10,1,0);this.cam.lookAt(this.cx*.68,this.cy*.68,-16);
    // the close-up of the two of them
    const fov=this.lineup?(this.w<this.h?52:34):this.w<this.h?92:76;if(this.cam.fov!==fov){this.cam.fov=fov;this.cam.updateProjectionMatrix();this.pix=2*Math.tan(fov*Math.PI/360)/this.rt.height}
    if(this.lineup){this.cam.position.set(0,.35,back+2.8);this.cam.up.set(0,1,0);this.cam.lookAt(0,this.w<this.h?-1.1:-.5,0)}
    this.cam.updateMatrixWorld();
    u.t.value=g.t;u.D0.value=D0;u.cam.value.copy(this.cam.position);u.camD.value=D0-back;u.fog.value.setRGB(...L.fog);u.fogK.value=L.fogK;u.pix.value=this.pix;
    g.p.forEach((p,i)=>u.pl.value[i].set(p.x,p.y,D0,p.out?0:1));
    this.tintU.value.setRGB(...({glass:[1.15,1,.85],throat:[1.05,.95,.9],rabbit:[1.15,.98,.8],shaft:[1,1,1]}[key]||[1,1,1]));
    this.tube.material=M.wall;M.wall.uniforms.base.value=Math.floor((D0-back-2)/this.step)*this.step;
    const ws=g.walls.filter(w=>w.d>D0-back-1).slice(0,this.slabs.length);
    this.slabs.forEach((m,i)=>{const w=ws[i];m.visible=!!w&&!this.lineup;if(i<8)u.S.value[i]=w&&!this.lineup?w.d:-1e4;if(!w)return;const x=m.material=M.slabs[i],U=x.uniforms;
      U.kind.value=w.kind;U.abc.value.set(w.a,w.b,w.c);U.id.value=w.id%97;U.sd.value=w.d;U.holes.value.forEach((h,j)=>{const q=w.holes[j];h.set(q?q[0]:0,q?q[1]:0,q?1+q[2]:0)});m.userData.g.renderOrder=-w.d});
    this.bits.forEach((m,i)=>{m.material=M.bits[i];m.material.uniforms.spd.value=speedAt(D0)});
    this.kids=this.people(key);this.kids.forEach((k,i)=>this.poseKid(k,g.p[i],g,{D0},i));
    for(const p of this.props){p.g.visible=!this.lineup;const len=230,d=D0-back+1+((p.i*(len/this.props.length)+31-T*(speedAt(D0)*.32))%len+len)%len,a=p.i*2.4+Math.floor((p.i*(len/this.props.length)+31-T*(speedAt(D0)*.32))/len)*1.9,o=View.mid(d,D0);
      p.o.position.set(Math.cos(a)*7.6+o[0],Math.sin(a)*7.6+o[1],-(d-D0));p.o.rotation.set(T*.7+p.i,T*.5+p.i*2,T*.3);p.g.renderOrder=-d;if(d<D0-1)p.g.visible=false}
    const G=this.gl;G.setRenderTarget(this.rt);G.setClearColor(new THREE.Color(...L.fog),1);G.clear();G.render(this.scene,this.cam);
    const pass=(m,to)=>{this.q.material=m;G.setRenderTarget(to);G.render(this.qs,this.qc)},B=this.mb.uniforms,C=this.mc.uniforms,bw=this.b[0].width,bh=this.b[0].height;
    for(let i=0;i<2;i++){const r=i?2.6:1;B.a.value=i?this.b[1].texture:this.rt.texture;B.cut.value=i?0:.62;B.d.value.set(r/bw,0);pass(this.mb,this.b[0]);B.a.value=this.b[0].texture;B.cut.value=0;B.d.value.set(0,r/bh);pass(this.mb,this.b[1])}
    const vp=new THREE.Vector3(0,0,-60).project(this.cam);C.v.value.set(vp.x*.5+.5,vp.y*.5+.5);C.a.value=this.rt.texture;C.b.value=this.b[1].texture;C.bl.value=L.bloom;C.sp.value=(this.still||this.lineup?.35:1)*(.022+.11*hard(D0));C.fl.value=this.flash;C.t.value=T;C.gn.value=L.grain;C.as.value=this.w/this.h;
    pass(this.mc,null)}
}
