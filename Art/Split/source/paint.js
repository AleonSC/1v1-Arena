// Unpacks models.js and paints it the way miniatures are painted: a base coat, a dark wash in the folds, a dry brush over the edges.
(()=>{
const hex=h=>new THREE.Color(h);
// base coat, colour of the wash, colour of the dry brush, how shiny
const PAINT={skin:['#c98a62','#5e2c22','#f3c79f',.25],skin2:['#8a5638','#35170f','#c88c62',.25],skin3:['#e0ab86','#7a3f33','#ffdcc0',.25],white:['#e4dcc8','#6f6552','#fffaf0',.2],ink:['#0c0b0d','#000000','#1c1a20',.6],
hair1:['#a5521f','#3a1508','#e29a4a',.2],hair2:['#e0b45c','#6b4215','#fff0b0',.2],beard:['#c9ccd0','#5d6470','#ffffff',.15],steel:['#8d98a5','#1f2530','#eef4fa',.72],blade:['#b9c4ce','#39424f','#ffffff',.8],iron:['#4a4d55','#121318','#9aa0aa',.6],rust:['#8a5a3c','#2a120c','#d59a6a',.5],
gold:['#d9a02c','#5b2c08','#fff0a0',.78],leather:['#7a4a2a','#26110a','#b98455',.3],dark:['#3a2a28','#0e0808','#7a5c50',.3],night:['#2f3350','#0a0a1a','#6f78a8',.15],sack:['#a08a5e','#40301a','#d8c698',.1],robe:['#5a3f86','#1c0f38','#a48bd0',.15],moss:['#5c6e36','#1a220e','#a3b56a',.15],
wood:['#7d5330','#2a150a','#bf8f5a',.2],ember:['#ff9a2e','#d8430c','#fff0a8',.3],string:['#d9cfb8','#8a7d60','#ffffff',.1],ferret:['#c48d54','#4f2a12','#f3d6a4',.2],goblin:['#6f9440','#23360f','#bcd878',.25],yellow:['#ffd23a','#b36a06','#fff6b0',.5],rag:['#7b4038','#260e0c','#b97a68',.1],
bone:['#d9ccA6'.toLowerCase(),'#5c4726','#fff8dc',.15],soul:['#59f2c8','#1a9a86','#d8fff2',.3],chest:['#86512a','#2b1207','#cf9358',.25],gum:['#a02f48','#3a0a18','#e2788a',.6],tongue:['#d4566e','#6a1530','#ffa9b4',.7],ruby:['#d2163a','#4d0214','#ff8f9f',.95],emerald:['#17a35c','#033a20','#8ff0bc',.95],
scale:['#a3271f','#2c0608','#f0884a',.4],scale2:['#7a1a18','#2c0608','#d0603a',.4],wing:['#c0562c','#45100c','#f6b06a',.25],horn:['#d8c08c','#4a2f18','#fff4d0',.35],eye:['#ffe14a','#f08a10','#ffffff',.7],cask:['#94602f','#30170a','#d4a064',.25],danger:['#e8dcc0','#8a3a20','#ffffff',.1],coal:['#ff6a1c','#6a1206','#ffd070',.1],
stone:['#8b8880','#2b2930','#d2cdbf',.12],wax:['#efe2bd','#a8834a','#fffbe8',.45],dice:['#f1ead8','#a89a7a','#ffffff',.7],team:['#ffffff','#000000','#ffffff',.18]};
const TEAM=[['#c4302b','#3f060c','#ec7350'],['#2f6fc4','#07183f','#9ad0ff'],['#6a6470','#1c1a22','#aaa4b0']];
const bytes=s=>{const b=atob(s),u=new Uint8Array(b.length);for(let i=0;i<b.length;i++)u[i]=b.charCodeAt(i);return u.buffer};
const cache={};
function geometry(name,team=2,tint){const key=name+team+(tint||'');if(cache[key])return cache[key];const m=MODELS[name],buf=m.buf||(m.buf=bytes(m.data));let o=0,V=0,I=0;for(const p of m.parts){V+=p[1];I+=p[2]}
  const pos=new Float32Array(V*3),nor=new Float32Array(V*3),col=new Float32Array(V*3),gl=new Float32Array(V),ix=new Uint32Array(I),pad=()=>o+=(4-o%4)%4;let v=0,i=0;const c=new THREE.Color;
  for(const[paint,n,k,big]of m.parts){const P=PAINT[paint]||PAINT.stone,[b,w,e]=(paint==='team'?TEAM[team]:paint==='stone'&&tint?tint:P).map(hex),gloss=P[3],lit=paint==='soul'||paint==='ember'||paint==='eye'||paint==='coal'?1:0;
    const a=new Int16Array(buf,o,n*3);o+=n*6;pad();const q=new Int8Array(buf,o,n*4),u=new Uint8Array(buf,o,n*4);o+=n*4;const ed=new Uint8Array(buf,o,n);o+=n;pad();const t=big?new Uint32Array(buf,o,k):new Uint16Array(buf,o,k);o+=k*(big?4:2);pad();
    for(let j=0;j<n;j++){const g=v+j,ao=u[j*4+3]/255,ny=q[j*4+1]/127;for(let d=0;d<3;d++){pos[g*3+d]=a[j*3+d]*m.size;nor[g*3+d]=q[j*4+d]/127}
      c.copy(w).lerp(b,Math.min(1,Math.max(0,(ao-.2)*1.42)));c.lerp(e,Math.min(1,Math.max(0,ed[j]/255-.13)*2.6)*(.3+.7*ao)*(.66+.34*ny)*.85);if(ny>0)c.lerp(e,ny*ny*.13*ao);
      col[g*3]=c.r;col[g*3+1]=c.g;col[g*3+2]=c.b;gl[g]=lit?2:gloss}
    for(let j=0;j<k;j++)ix[i+j]=t[j]+v;v+=n;i+=k}
  const G=new THREE.BufferGeometry;G.setAttribute('position',new THREE.BufferAttribute(pos,3));G.setAttribute('normal',new THREE.BufferAttribute(nor,3));G.setAttribute('color',new THREE.BufferAttribute(col,3));G.setAttribute('gloss',new THREE.BufferAttribute(gl,1));G.setIndex(new THREE.BufferAttribute(ix,1));G.computeBoundingSphere();return cache[key]=G}
// one material for everything painted: shine per point, and paint that glows by itself where it should
function painted(o={}){const m=new THREE.MeshStandardMaterial({vertexColors:true,roughness:.8,metalness:0,...o});m.userData.glow={value:1};m.onBeforeCompile=s=>{s.uniforms.glow=m.userData.glow;
  s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\nattribute float gloss;varying float vG;').replace('#include <begin_vertex>','#include <begin_vertex>\nvG=gloss;');
  s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\nvarying float vG;uniform float glow;').replace('#include <roughnessmap_fragment>','float roughnessFactor=vG>1.?.6:mix(.95,.24,vG);').replace('#include <metalnessmap_fragment>','float metalnessFactor=vG>.65&&vG<.9?.42:0.;').replace('#include <emissivemap_fragment>','#include <emissivemap_fragment>\nif(vG>1.)totalEmissiveRadiance+=vColor*glow*.9;')};return m}
const shared=painted();
window.Paint={PAINT,TEAM,geometry,painted,shared,mesh(name,team,tint,mat){const m=new THREE.Mesh(geometry(name,team,tint),mat||shared);m.castShadow=m.receiveShadow=true;return m}};
})();
