// Felt: wool you can see the hairs of, thread, buttons, and a kit to sew shapes together out of both.
(()=>{
const V=THREE.Vector3,time={value:0},SHELLS=7;
const NOISE=`float h1(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}float h3(vec3 p){p=fract(p*.3183099+.1);p*=17.;return fract(p.x*p.y*p.z*(p.x+p.y+p.z));}
float n2(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x),f.y);}
float n3(vec3 p){vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z);}
float wool(vec2 p){vec2 w=vec2(n2(p*3.1),n2(p*3.1+19.))*1.6;float a=n2((p+w*.12)*vec2(9.,70.)),b=n2((p.yx+w.yx*.12+7.)*vec2(8.,64.)),c=n2((p+p.yx*vec2(.8,-.8)+w*.1)*vec2(58.,9.));return max(max(a,b),c)*.75+n2(p*42.)*.25;}`;
/* aFx: how high in the pile (0 is the cloth itself), hard or soft, whose colour, how much it swings; aGo: when it swings, and -1 for a wing */
const own=window.Look&&Look.skin;
const skin=(o={})=>{const m=new THREE.MeshStandardMaterial({vertexColors:true,roughness:.97,metalness:0,...(own?own.mat:{}),side:o.both?THREE.DoubleSide:THREE.FrontSide,...o.mat});
  m.onBeforeCompile=s=>{s.uniforms.t=time;
    s.vertexShader='attribute vec4 aFx;attribute float aGo;\n#ifdef USE_INSTANCING\nattribute vec3 aHow;\n#endif\nuniform float t;varying vec3 vO;varying vec2 vF;\n'+s.vertexShader
     .replace('#include <color_vertex>','vColor=color;\n#ifdef USE_INSTANCING_COLOR\nvColor=mix(color,instanceColor,aFx.z);\n#endif')
     .replace('#include <begin_vertex>',`vec3 transformed=position;vO=position;vF=vec2(aFx.x,aFx.y);
     #ifdef USE_INSTANCING
     if(aGo>-.5){float w=sin(aHow.x*9.+aGo);transformed.z+=w*aFx.w*.16;transformed.y+=max(0.,cos(aHow.x*9.+aGo))*aFx.w*.1;}else transformed.y+=sin(aHow.x*60.)*aFx.w*.5;
     #endif
     transformed+=normal*aFx.x*(1.-aFx.y)*${(o.pile||.03).toFixed(3)};transformed.y-=aFx.x*aFx.x*.012;`);
    s.fragmentShader='varying vec3 vO;varying vec2 vF;\n'+NOISE+'\n'+s.fragmentShader
     .replace('#include <color_fragment>',`#include <color_fragment>
      if(vF.y<.5){vec3 q=vO*${(o.hair||58).toFixed(1)};float hair=h3(floor(q));if(vF.x>.01&&(hair<vF.x*.97+.03||length(fract(q)-.5)>.68-.34*vF.x))discard;
       float g=n3(vO*7.)*.5+n3(vO*vec3(60.,18.,60.))*.3+n3(vO*vec3(20.,70.,24.))*.3;diffuseColor.rgb*=.7+.42*g+.16*vF.x;diffuseColor.rgb=mix(diffuseColor.rgb,vec3(dot(diffuseColor.rgb,vec3(.33))),-.06);}`)
     .replace('#include <roughnessmap_fragment>','float roughnessFactor=mix(roughness,.28,step(.5,vF.y));')
     .replace('#include <opaque_fragment>',`if(vF.y<.5){float rim=pow(1.-saturate(dot(normalize(vViewPosition),normal)),2.6);outgoingLight+=diffuseColor.rgb*rim*.42+rim*.035;}\n#include <opaque_fragment>`)};
  if(own){const felt=m.onBeforeCompile;m.onBeforeCompile=s=>{const f=s.fragmentShader;felt(s);s.fragmentShader='varying vec3 vO;varying vec2 vF;\n'+NOISE+'\n'+f.replace('#include <color_fragment>','#include <color_fragment>\n{'+(own.color||'')+'}').replace('#include <roughnessmap_fragment>','float roughnessFactor=mix(roughness,'+(own.hard||'.25')+',step(.5,vF.y));').replace('#include <normal_fragment_maps>','#include <normal_fragment_maps>\n'+(own.normal||'')).replace('#include <opaque_fragment>',(own.end||'')+'\n#include <opaque_fragment>')}}
  m.customProgramCacheKey=()=>'felt'+(o.pile||'')+(o.hair||'');return m};
const C=c=>new THREE.Color(c),M=new THREE.Matrix4,Q=new THREE.Quaternion,E=new THREE.Euler;
// one piece. o: at, rot, scale, hard (a button or a bead), team (takes the colour of whoever sent it), lump, bald, leg [when, from y, height] or wing
function piece(geo,color,o={}){let g=geo.index?geo.toNonIndexed():geo.clone();const s=o.scale===undefined?[1,1,1]:typeof o.scale==='number'?[o.scale,o.scale,o.scale]:o.scale;
  if(o.lump){const p=g.attributes.position,v=new V;const f=(x,y,z)=>Math.sin(x*7.1+y*3.3+1)*Math.sin(y*6.3-z*4.1)*Math.sin(z*7.7+x*2.9+2);for(let i=0;i<p.count;i++){v.fromBufferAttribute(p,i);const k=1+f(v.x,v.y,v.z)*o.lump;p.setXYZ(i,v.x*k,v.y*k,v.z*k)}}
  g.applyMatrix4(M.compose(new V(...(o.at||[0,0,0])),Q.setFromEuler(E.set(...(o.rot||[0,0,0]))),new V(...s)));
  return{g,color:C(color),hard:o.hard?1:0,team:o.team?1:0,bald:o.bald||o.hard,leg:o.leg,wing:o.wing,tint:o.tint}}
function sew(list,shells=SHELLS){if(own)shells=1;let n=0;const use=list.flat(9);for(const p of use)n+=p.g.attributes.position.count*(p.bald?1:shells);
  const P=new Float32Array(n*3),N=new Float32Array(n*3),K=new Float32Array(n*3),F=new Float32Array(n*4),G=new Float32Array(n);let i=0;
  for(const p of use){const a=p.g.attributes.position,b=p.g.attributes.normal;for(let k=0;k<(p.bald?1:shells);k++)for(let j=0;j<a.count;j++,i++){const y=a.getY(j);P.set([a.getX(j),y,a.getZ(j)],i*3);N.set([b.getX(j),b.getY(j),b.getZ(j)],i*3);let c=p.color;if(p.tint)c=p.tint(a.getX(j),y,a.getZ(j),c)||c;K.set([c.r,c.g,c.b],i*3);
    let w=0,go=0;if(p.leg){go=p.leg[0];w=Math.min(1,Math.max(0,(p.leg[1]-y)/p.leg[2]))}if(p.wing){go=-1;w=Math.abs(a.getZ(j))}F.set([k/(shells-1||1),p.hard,p.team,w],i*4);G[i]=go}}
  const g=new THREE.BufferGeometry;g.setAttribute('position',new THREE.BufferAttribute(P,3));g.setAttribute('normal',new THREE.BufferAttribute(N,3));g.setAttribute('color',new THREE.BufferAttribute(K,3));g.setAttribute('aFx',new THREE.BufferAttribute(F,4));g.setAttribute('aGo',new THREE.BufferAttribute(G,1));return g}
// ---- shapes
const ball=(r=1,d=18)=>new THREE.SphereGeometry(r,d,Math.round(d*.7)),ring=(R,r,a=30,arc=6.2832)=>new THREE.TorusGeometry(R,r,8,a,arc),pill=(r,l,d=10)=>new THREE.CapsuleGeometry(r,l,5,d),can=(a,b,h,d=24)=>new THREE.CylinderGeometry(a,b,h,d,1);
const turn=(pts,d=26)=>{const L=new THREE.LatheGeometry(pts.map(p=>new THREE.Vector2(...p)),d);L.computeVertexNormals();return L};
// a cushion: a box with everything rounded off
function box(w,h,d,r=.08,n=5){const g=new THREE.BoxGeometry(w,h,d,n+2,n+2,n+2),p=g.attributes.position,q=g.attributes.normal,v=new V,c=new V;for(let i=0;i<p.count;i++){v.fromBufferAttribute(p,i);
    // the outer rows of points go into the rounded edge
    const f=(x,s)=>{const k=x/(s/2),m=n+2,j=Math.round((k+1)/2*m);if(j===0||j===m)return x;const t=(j-1)/(m-2)*2-1;return t*(s/2-r*.3)};v.set(f(v.x,w),f(v.y,h),f(v.z,d));c.set(Math.max(-w/2+r,Math.min(w/2-r,v.x)),Math.max(-h/2+r,Math.min(h/2-r,v.y)),Math.max(-d/2+r,Math.min(d/2-r,v.z)));v.sub(c);if(v.lengthSq()>1e-9)v.normalize();else v.fromBufferAttribute(q,i);q.setXYZ(i,v.x,v.y,v.z);p.setXYZ(i,c.x+v.x*r,c.y+v.y*r,c.z+v.z*r)}return g}
// a flat shape cut out of thick felt
function cut(pts,h=.08,o={}){const s=new THREE.Shape(pts.map(p=>new THREE.Vector2(...p)));return new THREE.ExtrudeGeometry(s,{depth:h,bevelEnabled:true,bevelThickness:h*.3,bevelSize:h*.3,bevelSegments:2,curveSegments:10,...o}).translate(0,0,-h/2)}
const round=(n,f)=>[...Array(n)].map((_,i)=>{const a=i/n*6.28318;return f(a,i)});
// stitches: little bars of thread along a line of points [x,y,z], lying on top
const Y=new V(0,1,0);
function thread(pts,color,o={}){if(own&&color!=='#7a2c26')return[];/* only felt is sewn: the rest keep just the mouths */const step=o.step||.11,len=o.len||step*.6,r=o.r||.014,out=[];let left=step*.5;const a=new V,b=new V,d=new V;for(let i=0;i<pts.length-1;i++){a.set(...pts[i]);b.set(...pts[i+1]);d.subVectors(b,a);const L=d.length();if(!L)continue;d.divideScalar(L);let at=left;while(at<L){const g=new THREE.CapsuleGeometry(r,len,3,6),p=a.clone().addScaledVector(d,at);const q=new THREE.Quaternion().setFromUnitVectors(Y,o.across?new V().crossVectors(d,o.across).normalize():d);g.applyMatrix4(new THREE.Matrix4().compose(p,q,new V(1,1,1)));out.push(piece(g,color,{bald:1}));at+=step}left=at-L}return out}
const loop=(r,y,n=40,x=0,z=0)=>[...Array(n+1)].map((_,i)=>[x+Math.cos(i/n*6.28318)*r,y,z+Math.sin(i/n*6.28318)*r]);
// a button with two holes and its thread, looking along +x unless turned
function button(r,color,at,rot=[0,0,0],yarn='#fff6df'){const g=(geo,c,o)=>{const p=piece(geo,c,{hard:1,...o});p.g.applyMatrix4(new THREE.Matrix4().compose(new V(...at),new THREE.Quaternion().setFromEuler(new THREE.Euler(...rot)),new V(1,1,1)));return p};
  return[g(can(r,r,r*.36,20),color,{rot:[0,0,1.5708]}),g(ring(r*.86,r*.14,20),color,{at:[r*.2,0,0],rot:[0,1.5708,0]}),...(r>.05?[g(box(r*.2,r*.9,r*.2,.3*r*.2,1),yarn,{at:[r*.24,0,0]})]:[g(ball(r*.3,6),'#ffffff',{at:[r*.3,r*.4,-r*.3]})])]}
const mesh=(geo,o)=>{const m=new THREE.Mesh(geo,o||Felt.soft);m.castShadow=m.receiveShadow=true;return m};
window.Felt={skin,soft:skin(),piece,sew,ball,ring,pill,can,turn,box,cut,round,thread,loop,button,mesh,time,NOISE,C};
})();
