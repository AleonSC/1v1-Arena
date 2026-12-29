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
    this.kids=[this.kid(0),this.kid(1)];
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
      float body(vec2 p){float x=abs(p.x);vec2 k=vec2(x,p.y);float d=length(p-vec2(0.,1.15))-.85;d=min(d,cap(p,vec2(0.,.3),vec2(0.,-.6),.75));d=min(d,cap(k,vec2(.5,.35),vec2(1.45,.75),.36));d=min(d,cap(k,vec2(1.45,.75),vec2(1.55,1.6),.36));d=min(d,cap(k,vec2(.35,-.8),vec2(1.05,-2.3),.42));return d-.12;}
      float flat_(vec2 q){float d=shape(kind,q,abc.x,abc.y,abc.z,t);for(int i=0;i<2;i++)if(holes[i].z>0.)d=max(d,-body(q-holes[i].xy));return d;}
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
  // ---- the kids from the living room, belly down, seen from above
  solidMat(col,extra={}){return new THREE.ShaderMaterial({glslVersion:THREE.GLSL3,uniforms:{...this.u,col:{value:new THREE.Color(...col)},flat_:this.flatU||(this.flatU={value:0}),tint:this.tintU||(this.tintU={value:new THREE.Color(1,1,1)}),glow:{value:0},rim:{value:extra.rim??.9}},
    vertexShader:`out vec3 n;out vec3 w;void main(){vec4 p=modelMatrix*vec4(position,1.);w=p.xyz;n=normalize(mat3(modelMatrix)*normal);gl_Position=projectionMatrix*viewMatrix*p;}`,
    fragmentShader:this.common+`uniform vec3 col,tint;uniform float flat_,glow,rim;in vec3 n;in vec3 w;out vec4 o;void main(){vec3 N=normalize(n);if(!gl_FrontFacing)N=-N;vec3 v=cam-w;float f=length(v);v/=f;
      float k=.5+.5*dot(N,normalize(vec3(-.35,.65,.7)));k=mix(k*k*1.15+.12,step(.42,k)*.45+.62,flat_);float r=pow(1.-max(dot(N,v),0.),3.);
      vec3 c=col*k*tint+(fog*.8+.12)*r*(1.-flat_)*rim;c=mix(c,vec3(1.),glow);o=vec4(mist(c,f),1.);}`})}
  kid(i){
    const T=THREE,m=c=>{const x=this.solidMat(c);mats.push(x);return x},mats=[],hood=i?[.80,.045,.035]:[.035,.17,.88],hoodD=hood.map(c=>c*.62),skin=[.92,.56,.38],jean=[.055,.085,.17],white=[.88,.88,.86],hair=i?[.13,.055,.025]:[.02,.02,.026];
    const M={hood:m(hood),hoodD:m(hoodD),skin:m(skin),jean:m(jean),white:m(white),hair:m(hair)};
    const root=new T.Group(),body=new T.Group();root.add(body);
    const add=(par,geo,mat,x=0,y=0,z=0)=>{const o=new T.Mesh(geo,M[mat]);o.position.set(x,y,z);par.add(o);return o};
    const limb=(par,mat,r,l,x,y,z)=>{const j=new T.Group();j.position.set(x,y,z);par.add(j);add(j,new T.CapsuleGeometry(r,l,6,14),mat,0,l/2,0);return j};
    const S=(r,sx=1,sy=1,sz=1)=>{const g=new T.SphereGeometry(r,28,20);g.scale(sx,sy,sz);return g};
    const chest=add(body,new T.CapsuleGeometry(.42,.5,8,20),'hood',0,-.05,0);chest.scale.set(1.12,1,.85);
    add(body,S(.43,1.08,.7,.86),'jean',0,-.52,0);add(body,new T.TorusGeometry(.40,.075,10,24),'hoodD',0,-.36,0).rotation.x=Math.PI/2;
    const hd=add(body,S(.36,1,.75,.55),'hoodD',0,.42,.28);hd.rotation.x=-.5; // the hood, down on their back
    const head=new T.Group();head.position.set(0,.98,-.02);body.add(head);add(head,S(.56,1,1.02,.98),'skin',0,0,-.05);
    for(const s of[-1,1])add(head,S(.13,.6,1,1),'skin',s*.56,-.05,-.04);
    if(i){add(head,S(.63,1,1.02,.98),'hair',0,.05,.07);add(head,S(.5,1.15,.6,.7),'hair',0,-.28,.2)}
    else{add(head,S(.59,1,1,.95),'hair',0,.07,.07);let k=0;for(let a=0;a<34;a++){const f=a/33,ph=a*2.4,r=Math.sqrt(f)*1.45;const d=new T.Vector3(Math.sin(r)*Math.cos(ph),Math.sin(r)*Math.sin(ph)+.25,Math.cos(r)*.95+.1).normalize();if(d.y<-.55)continue;
      const c=add(head,new T.ConeGeometry(.15,.42,7),'hair',d.x*.62,d.y*.62+.07,d.z*.6+.07);c.quaternion.setFromUnitVectors(new T.Vector3(0,1,0),d.clone().add(new T.Vector3(0,.35,.25)).normalize())}}
    const J={};
    for(const s of[-1,1]){const k=s<0?'l':'r';
      const ua=limb(body,'hood',.155,.42,s*.44,.27,0);const fa=limb(ua,'hood',.145,.36,0,.48,0);add(fa,S(.17,1,1.05,.8),'skin',0,.56,0);add(fa,new T.TorusGeometry(.15,.04,8,16),'hoodD',0,.42,0).rotation.x=Math.PI/2;
      const ul=limb(body,'jean',.205,.5,s*.24,-.66,0);const ll=limb(ul,'jean',.18,.48,0,.6,0);add(ll,new T.TorusGeometry(.17,.045,8,16),'white',0,.52,0).rotation.x=Math.PI/2;
      const sh=add(ll,S(.21,.95,.85,1.5),'white',0,.72,-.12);J[k]={ua,fa,ul,ll,s,sh}}
    root.scale.setScalar(1.12);this.put(root,0);
    // what flies behind: a long scarf in their own colour, so you find yourself at once
    const n=18,sg=new T.BufferGeometry(),ps=new Float32Array(n*2*3),id=[];for(let k=0;k<n-1;k++)id.push(k*2,k*2+1,k*2+2,k*2+1,k*2+3,k*2+2);
    sg.setAttribute('position',new T.BufferAttribute(ps,3));sg.setAttribute('normal',new T.BufferAttribute(new Float32Array(n*6),3));sg.setIndex(id);
    const sm=this.solidMat(hood.map(c=>c*1.1),{rim:0});sm.side=T.DoubleSide;mats.push(sm);const scarf=new T.Mesh(sg,sm);scarf.frustumCulled=false;root.userData.g.add(scarf);
    return{root,body,head,J,mats,scarf,n,lx:0,ly:0,ph:i*2}}
  poseKid(k,p,g,c,i){
    const t=this.time*1+k.ph,s=Math.sin,out=p.out,fl=out?2.4:p.safe>0?1.8:1;
    k.lx+=(p.vx-k.lx)*.12;k.ly+=(p.vy-k.ly)*.12;
    const o=View.mid(g.d,c.D0),off=out?Math.min(out,3)*0:0;
    k.root.position.set(p.x+o[0],p.y+o[1]+.06*s(t*3),out?out*9:0);
    k.root.rotation.set(k.ly*.032+.12*s(t*1.7)+(out?p.spin*.6:0),k.lx*.04+(out?p.spin*.3:0),-k.lx*.035+.07*s(t*2.1)+p.spin*1.1);
    k.head.rotation.set(-.32+.05*s(t*4)-k.ly*.01,-k.lx*.02,-k.lx*.02);
    for(const n of['l','r']){const j=k.J[n],q=j.s,w=s(t*9+q)*.13*fl,w2=s(t*11+q*2.)*.16*fl;
      j.ua.rotation.set(.45+w,0,-q*(1.28+w2*.6-k.ly*.012));j.fa.rotation.set(.30+w2,0,q*(1.15+w));
      j.ul.rotation.set(-.32+w*.8,0,Math.PI+q*(.42+w2*.4));j.ll.rotation.set(-.95-w2*.7,0,-q*.12)}
    const blink=p.safe>0&&Math.floor(p.safe*9)%2&&!out;for(const m of k.mats)m.uniforms.glow.value=blink?.7:0;
    // scarf
    const a=k.scarf.geometry.attributes,P=a.position.array,N=a.normal.array,b=k.root.position;for(let j=0;j<k.n;j++){const f=j/(k.n-1),len=f*4.6,wd=.17*(1-.25*f);
      const sx=b.x-k.lx*.05*len*f+s(t*8-f*7)*.34*f+.1*f*(i?1:-1),sy=b.y+.62-k.ly*.05*len*f+s(t*6.3-f*6+1)*.26*f+.75*f,sz=b.z+.42+len,an=s(t*5-f*4)*.9;
      for(const e of[0,1]){const v=(e*2-1)*wd,o=(j*2+e)*3;P[o]=sx+Math.cos(an)*v;P[o+1]=sy+Math.sin(an)*v;P[o+2]=sz;N[o]=-Math.sin(an);N[o+1]=Math.cos(an);N[o+2]=.5}}
    a.position.needsUpdate=a.normal.needsUpdate=true;
    k.root.userData.g.renderOrder=-(g.d-(out?out*9:0))+(i?.01:0);
    k.root.userData.g.visible=!(out&&out>1.0)}
  // ---- things that fall with you
  dressProps(key){
    for(const p of this.props)this.scene.remove(p.g);this.props=[];const T=THREE,m=c=>this.solidMat(c),add=(g,geo,mat,x=0,y=0,z=0,r)=>{const o=new T.Mesh(geo,mat);o.position.set(x,y,z);if(r)o.rotation.set(...r);g.add(o);return o};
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
    const rt=()=>new T.WebGLRenderTarget(4,4,{type:T.HalfFloatType,depthBuffer:false});this.rt=new T.WebGLRenderTarget(4,4,{type:T.HalfFloatType});this.b=[rt(),rt()];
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
    this.cam.up.set(-me.vx*.004+s(T*.31)*.10,1,0);this.cam.lookAt(this.cx*.68,this.cy*.68,-16);this.cam.updateMatrixWorld();
    u.t.value=g.t;u.D0.value=D0;u.cam.value.copy(this.cam.position);u.camD.value=D0-back;u.fog.value.setRGB(...L.fog);u.fogK.value=L.fogK;u.pix.value=this.pix;
    g.p.forEach((p,i)=>u.pl.value[i].set(p.x,p.y,D0,p.out?0:1));
    this.flatU.value=key==='opart'?1:0;this.tintU.value.setRGB(...({glass:[1.15,1,.85],throat:[1.05,.95,.9],rabbit:[1.15,.98,.8],shaft:[1,1,1]}[key]||[1,1,1]));
    this.tube.material=M.wall;M.wall.uniforms.base.value=Math.floor((D0-back-2)/this.step)*this.step;
    const ws=g.walls.filter(w=>w.d>D0-back-1).slice(0,this.slabs.length);
    this.slabs.forEach((m,i)=>{const w=ws[i];m.visible=!!w;if(i<8)u.S.value[i]=w?w.d:-1e4;if(!w)return;const x=m.material=M.slabs[i],U=x.uniforms;
      U.kind.value=w.kind;U.abc.value.set(w.a,w.b,w.c);U.id.value=w.id%97;U.sd.value=w.d;U.holes.value.forEach((h,j)=>{const q=w.holes[j];h.set(q?q[0]:0,q?q[1]:0,q?1:0)});m.userData.g.renderOrder=-w.d});
    this.bits.forEach((m,i)=>{m.material=M.bits[i];m.material.uniforms.spd.value=speedAt(D0)});
    this.kids.forEach((k,i)=>this.poseKid(k,g.p[i],g,{D0},i));
    for(const p of this.props){const len=230,d=D0-back+1+((p.i*(len/this.props.length)+31-T*(speedAt(D0)*.32))%len+len)%len,a=p.i*2.4+Math.floor((p.i*(len/this.props.length)+31-T*(speedAt(D0)*.32))/len)*1.9,o=View.mid(d,D0);
      p.o.position.set(Math.cos(a)*7.6+o[0],Math.sin(a)*7.6+o[1],-(d-D0));p.o.rotation.set(T*.7+p.i,T*.5+p.i*2,T*.3);p.g.renderOrder=-d}
    const G=this.gl;G.setRenderTarget(this.rt);G.setClearColor(new THREE.Color(...L.fog),1);G.clear();G.render(this.scene,this.cam);
    const pass=(m,to)=>{this.q.material=m;G.setRenderTarget(to);G.render(this.qs,this.qc)},B=this.mb.uniforms,C=this.mc.uniforms,bw=this.b[0].width,bh=this.b[0].height;
    for(let i=0;i<2;i++){const r=i?2.6:1;B.a.value=i?this.b[1].texture:this.rt.texture;B.cut.value=i?0:.62;B.d.value.set(r/bw,0);pass(this.mb,this.b[0]);B.a.value=this.b[0].texture;B.cut.value=0;B.d.value.set(0,r/bh);pass(this.mb,this.b[1])}
    const vp=new THREE.Vector3(0,0,-60).project(this.cam);C.v.value.set(vp.x*.5+.5,vp.y*.5+.5);C.a.value=this.rt.texture;C.b.value=this.b[1].texture;C.bl.value=L.bloom;C.sp.value=(this.still?.35:1)*(.022+.11*hard(D0));C.fl.value=this.flash;C.t.value=T;C.gn.value=L.grain;C.as.value=this.w/this.h;
    pass(this.mc,null)}
}
