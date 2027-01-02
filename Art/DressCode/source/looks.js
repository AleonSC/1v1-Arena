'use strict';
// The four robes: cut, colours, and the light woven into them (painted here, moved by the shader).
const ROBES={
 tiger:{name:'Tiger',base:'#0d1311',base2:'#1a2620',trim:'#0c2a18',glow:'#2dff7e',glow2:'#8dffd8',irid:.35,size:.99,wing:.262,hem:.075,pat:'slash',
  sleeve:{len:.53,hard:.30,r:[[-.05,.050],[0,.082],[.1,.086],[.24,.082],[.30,.064],[.36,.050],[.48,.041],[.53,.040]]},leg:{end:.10,wrap:.36,r:[[.10,.052],[.20,.056],[.33,.062],[.37,.082],[.45,.112],[.62,.122],[.80,.118],[.95,.105]]},wraps:[.62,.30],
  panels:()=>[skirt('front',-24,24,.56,6,11,{off:.012,flare:.22,point:.10,taper:1}),skirt('back',140,220,.50,8,10,{flare:.5,point:.05}),skirt('side',34,118,.50,8,10,{flare:.65,point:.08}),skirt('side',-118,-34,.50,8,10,{flare:.65,point:.08}),tail(.12,.13,.50,.05,{sx:.6}),tail(.155,.10,.40,.05,{sx:1.6})]},
 crane:{name:'Crane',base:'#cfd9ea',base2:'#f3f6ff',trim:'#8fd4f2',glow:'#3fd0ff',glow2:'#d9b4ff',irid:1,size:1,wing:.250,hem:.16,pat:'circuit',
  sleeve:{len:.50,r:[[-.05,.050],[0,.082],[.12,.090],[.28,.092],[.40,.098],[.50,.102]],droop:[[-.05,0],[.24,0],[.34,.05],[.50,.15]]},leg:{end:.13,out:.35,pleat:7,r:[[.13,.150],[.3,.140],[.5,.130],[.7,.122],[.95,.108]]},
  panels:()=>[skirt('front',-20,20,.62,6,12,{off:.02,flare:.12,point:.09,taper:1}),skirt('back',130,230,.74,10,12,{flare:.75}),skirt('side',28,122,.72,9,12,{flare:.85}),skirt('side',-122,-28,.72,9,12,{flare:.85}),tail(-.13,.12,.56,.05,{sx:-1.2}),tail(-.09,.14,.42,.05,{sx:-.4})]},
 serpent:{name:'Serpent',base:'#1b0d2e',base2:'#3a1a5c',trim:'#3d1a70',glow:'#b94dff',glow2:'#48c8ff',irid:.75,size:1,wing:.262,hem:.075,pat:'wave',
  sleeve:{len:.47,r:[[-.05,.050],[0,.082],[.12,.090],[.28,.094],[.40,.104],[.47,.112]],droop:[[-.05,0],[.22,0],[.32,.05],[.47,.17]]},leg:{end:.10,wrap:.28,r:[[.10,.050],[.18,.055],[.26,.060],[.30,.092],[.40,.122],[.62,.126],[.80,.118],[.95,.105]]},wraps:[9,.24],
  panels:()=>[skirt('front',-23,23,.60,6,11,{off:.012,flare:.2,point:.06,taper:1}),skirt('back',136,224,.60,9,11,{flare:.6,point:.05}),skirt('side',32,126,.62,9,11,{flare:.8,point:.12}),skirt('side',-126,-32,.62,9,11,{flare:.8,point:.12}),tail(.12,.13,.66,.055,{sx:1.5}),tail(-.12,.13,.60,.055,{sx:-1.6}),
   ...[1,-1].map(s=>({tex:'ribbon',c:2,r:26,bone:B.che,grav:.06,drag:.982,stiff:.12,shape:.012,free:1,at:(u,v)=>{const a=v*5.2,w=(u-.5)*.085;return[s*(.13+.30*Math.sin(a*.62)**2+.25*v),1.47+.20*Math.sin(a*.75)-.62*v*v,-.10-.30*Math.sin(a*.5)+w*.5].map((q,i)=>i===1?q+w:q)}}))]},
 dragon:{name:'Dragon',base:'#0c0a09',base2:'#1d1710',trim:'#2b1e08',glow:'#ffab24',glow2:'#ffe6a0',irid:.3,size:1.06,wing:.300,hem:.155,pat:'maze',
  sleeve:{len:.53,hard:.36,r:[[-.05,.050],[0,.088],[.10,.104],[.17,.108],[.185,.092],[.28,.102],[.345,.080],[.37,.052],[.40,.056],[.53,.042]]},leg:{end:.12,out:.3,pleat:11,r:[[.12,.142],[.3,.134],[.5,.126],[.7,.120],[.95,.108]]},wraps:[.70,-1],
  panels:()=>[skirt('front',-22,22,.64,6,12,{off:.022,flare:.12,point:.12,taper:1}),skirt('back',128,232,.82,12,13,{flare:.55,pleat:5}),skirt('side',26,124,.82,11,13,{flare:.62,pleat:4}),skirt('side',-124,-26,.82,11,13,{flare:.62,pleat:4}),tail(.09,.15,.72,.07,{sx:1.2}),tail(.05,.155,.58,.07,{sx:.3})]},
};
const hex=h=>{const n=parseInt(h.slice(1),16);return[n>>16,n>>8&255,n&255]},rgba=(h,a)=>`rgba(${hex(h)},${a})`;
const rng=s=>()=>{s=(s*1664525+1013904223)>>>0;return s/4294967296};
// what is woven: colour goes on c, light on e
class Paint{
 constructor(w,h,R,seed){this.w=w;this.h=h;this.R=R;this.r=rng(seed);const k=()=>{const c=document.createElement('canvas');c.width=w;c.height=h;return c.getContext('2d')};this.c=k();this.e=k();this.c.fillStyle=R.base;this.c.fillRect(0,0,w,h);this.e.fillStyle='#000';this.e.fillRect(0,0,w,h);for(const x of[this.c,this.e]){x.lineCap='butt';x.lineJoin='miter'}
  // a fine weave, and slow blotches
  const g=this.c.createLinearGradient(0,0,0,h);g.addColorStop(0,rgba(R.base2,.8));g.addColorStop(.5,rgba(R.base2,0));g.addColorStop(1,rgba(R.base2,.6));this.c.fillStyle=g;this.c.fillRect(0,0,w,h);this.c.globalAlpha=.045;for(let i=0;i<h;i+=4){this.c.fillStyle=i&4?'#000':'#fff';this.c.fillRect(0,i,w,2)}for(let i=0;i<w;i+=4){this.c.fillStyle=i&4?'#000':'#fff';this.c.fillRect(i,0,2,h)}this.c.globalAlpha=1}
 col(x,y,a=1){const k=cl01((x/this.w+y/this.h)/2+.25*Math.sin(y/this.h*7+x/this.w*3)),p=hex(this.R.glow),q=hex(this.R.glow2);return`rgba(${p.map((v,i)=>Math.round(lerp(v,q[i],k*k)))},${a})`}
 line(pts,w,a=1,close){for(const x of[this.c,this.e]){x.beginPath();pts.forEach((p,i)=>i?x.lineTo(...p):x.moveTo(...p));if(close)x.closePath();x.strokeStyle=this.col(...pts[pts.length>>1],x===this.c?a*.75:a);x.lineWidth=w;x.stroke()}}
 poly(pts,a=1){for(const x of[this.c,this.e]){x.beginPath();pts.forEach((p,i)=>i?x.lineTo(...p):x.moveTo(...p));x.closePath();x.fillStyle=this.col(...pts[0],x===this.c?a*.8:a);x.fill()}}
 dot(x,y,r,a=1){for(const c of[this.c,this.e]){c.beginPath();c.arc(x,y,r,0,7);c.fillStyle=this.col(x,y,a);c.fill()}}
 clip(x,y,w,h){for(const c of[this.c,this.e]){c.save();c.beginPath();c.rect(x,y,w,h);c.clip()}}
 end(){this.c.restore();this.e.restore()}
 // dens 0..1, u = size of one unit
 pat(x,y,w,h,dens=1,u=1){const r=this.r,k=this.R.pat;this.clip(x,y,w,h);
  if(k==='slash'){const n=Math.round(w*h/9000*dens/(u*u));for(let i=0;i<n;i++){const X=x+r()*w,Y=y+r()*h,L=(50+r()*120)*u,a=-.95+r()*.4,m=2+Math.floor(r()*3);for(let j=0;j<m;j++){const ox=X+j*16*u,oy=Y+j*9*u,l=L*(1-.18*Math.abs(j-1)),t=(4+r()*7)*u,dx=Math.cos(a),dy=Math.sin(a),P=[],Q=[];for(let s=0;s<=8;s++){const q=s/8,b=Math.sin(q*3.1)*14*u,ww=t*Math.sin(Math.PI*q)**.8*(.75+r()*.5);P.push([ox+dx*l*q-dy*(b+ww),oy+dy*l*q+dx*(b+ww)]);Q.unshift([ox+dx*l*q-dy*(b-ww),oy+dy*l*q+dx*(b-ww)])}this.poly([...P,...Q],.35+r()*.65)}if(r()<.6){let q=X,z=Y;for(let s=0;s<6;s++){const b=(2+r()*4)*u;q+=r()*16*u;z-=r()*26*u;this.poly([[q,z],[q+b,z],[q+b,z+b],[q,z+b]],.6)}}}}
  if(k==='circuit'){const g=22*u,n=Math.round(w*h/(g*g)*.05*dens);for(let i=0;i<n;i++){let X=x+Math.round(r()*w/g)*g,Y=y+Math.round(r()*h/g)*g;const P=[[X,Y]];let d=Math.floor(r()*4)*2;for(let s=0;s<3+r()*4;s++){d+=[-1,0,1][Math.floor(r()*3)];const l=(1+Math.floor(r()*4))*g,A=d*Math.PI/4;X+=Math.round(Math.cos(A))*l;Y+=Math.round(Math.sin(A))*l;P.push([X,Y])}this.line(P,(1.6+r()*2)*u,.35+r()*.6);this.dot(...P[0],4*u,.9);if(r()<.6)this.dot(X,Y,5*u,1)}}
  if(k==='wave'){const n=Math.ceil(w/(46*u))+1;for(let i=-1;i<n;i++){const ph=r()*6,am=(16+r()*20)*u,f=(.008+r()*.006)/u,P=[],Q=[];for(let s=y-20;s<=y+h+20;s+=8){const b=x+i*46*u+Math.sin(s*f+ph)*am;P.push([b,s]);Q.push([b+Math.sin(s*f*1.9+ph)*13*u,s])}this.line(P,2.2*u,.75);this.line(Q,1.3*u,.5);for(let s=0;s<P.length;s+=4)this.line([P[s],Q[s]],1.2*u,.5)}const m=Math.round(w*h/60000*dens/(u*u));for(let i=0;i<m;i++){const X=x+r()*w,Y=y+r()*h,R=(24+r()*40)*u;for(let q=0;q<4;q++){const P=[];for(let a=0;a<=20;a++){const A=Math.PI+a/20*Math.PI*1.5;P.push([X+Math.cos(A)*R*(1-q*.2)*(1-a*.012),Y+Math.sin(A)*R*(1-q*.2)*(1-a*.012)])}this.line(P,(2.4-q*.4)*u,.9)}}}
  if(k==='maze'){const g=74*u;for(let j=-1;j<h/g+1;j++)for(let i=-1;i<w/g+1;i++){if(r()>.72*dens+.15)continue;const X=x+i*g+(j&1?g/2:0),Y=y+j*g*.86;for(let q=0;q<3;q++){const R=g*(.52-q*.14),P=[];for(let a=0;a<6;a++){if(q===1&&a===Math.floor(r()*6))continue;const A=a*Math.PI/3+Math.PI/6;P.push([X+Math.cos(A)*R,Y+Math.sin(A)*R])}this.line(P,(3-q*.6)*u,q?.55:.9,q!==1)}if(r()<.35)this.line([[X,Y],[X,Y+g*.9],[X+g*.4,Y+g*1.3],[X+g*.4,Y+g*2.2]],2.6*u,.9);if(r()<.3)this.dot(X,Y,5*u,1)}for(let i=0;i<w*h/2600;i++)this.dot(x+Math.floor(r()*w/9)*9,y+Math.floor(r()*h/9)*9,1.3,.4)}
  this.end()}
 trim(x,y,w,h,b,sides='lrb'){const c=this.c;c.fillStyle=this.R.trim;if(sides.includes('l'))c.fillRect(x,y,b,h);if(sides.includes('r'))c.fillRect(x+w-b,y,b,h);if(sides.includes('b'))c.fillRect(x,y+h-b,w,b);const L=sides.includes('l'),Rr=sides.includes('r');for(const[k,t,a]of[[.12,b*.13,1],[.88,b*.16,1],[.5,b*.05,.6]]){const o=b*k,P=[];if(L)P.push([x+o,y]);P.push([L?x+o:x,y+h-o],[Rr?x+w-o:x+w,y+h-o]);if(Rr)P.push([x+w-o,y]);this.line(P,t,a)}
  for(let s=y;s<y+h-b;s+=b*.9){if(L)this.line([[x+b*.3,s],[x+b*.7,s+b*.4]],b*.07,.8);if(Rr)this.line([[x+w-b*.3,s],[x+w-b*.7,s+b*.4]],b*.07,.8)}}
 tex(srgbE=true){const mk=(x,s)=>{const t=new T3.CanvasTexture(x.canvas);t.colorSpace=T3.SRGBColorSpace;t.wrapS=t.wrapT=T3.RepeatWrapping;t.anisotropy=4;return t};return{map:mk(this.c),em:mk(this.e)}}
}
function weave(R,seed){const o={},P=(w,h,k)=>new Paint(w,h,R,seed+k);let p,X;
 // the body: an inner layer in the V between the lapels, light on the breast and round the hem
 p=P(1024,1024,1);X=u=>u*1024;p.pat(0,150,1024,640,.55,.8);{const c=p.c,e=p.e,Y=y=>1024*(1-(y-TY0)/(TY1-TY0)),V=[];for(let t=0;t<=.42;t+=.03){const q=LAP(t);V.push([X(q.u(1)),Y(q.y)])}for(let t=.42;t>=0;t-=.03){const q=LAP(t);V.push([X(q.u(-1)),Y(q.y)])}for(const x of[c,e]){x.beginPath();V.forEach((a,i)=>i?x.lineTo(...a):x.moveTo(...a));x.lineTo(X(.27),-10);x.lineTo(X(.73),-10);x.closePath();x.fillStyle=x===c?(R.pat==='circuit'?'#27405e':'#050608'):'#000';x.fill()}}o.torso=p.tex();
 // sleeves: v runs from the shoulder to the wrist (down the canvas after the flip)
 p=P(1024,512,2);p.c.save();const yv=v=>512*(1-v),wr=R.wraps;p.pat(0,0,1024,512,.6,.8);if(!R.sleeve.hard){p.c.fillStyle=R.trim;p.c.fillRect(0,0,1024,64);p.line([[0,8],[1024,8]],7,1);p.line([[0,58],[1024,58]],6,1);p.pat(0,12,1024,42,2,.35)}else{const y=yv((R.sleeve.hard+.05)/(R.sleeve.len+.05));p.c.fillStyle=R.trim;p.c.fillRect(0,0,1024,y);p.e.fillStyle='#000';p.e.fillRect(0,0,1024,y);if(R.pat==='slash')for(let i=-3;i<9;i++)for(const s of[1]){const a=i*42;p.poly([[0,a],[1024,a+52],[1024,a+66],[0,a+15]].map(([x,q])=>[x,Math.min(q,y)]),.95);p.line([[0,a+26],[1024,a+78]].map(([x,q])=>[x,Math.min(q,y)]),2.5,.5)}else{p.pat(0,4,1024,y-8,1.2,.45);for(const q of[5,y-6,y-22])p.line([[0,q],[1024,q]],5,1)}const z=yv(.235/(R.sleeve.len+.05));if(R.pat==='maze'){p.c.fillStyle=R.trim;p.c.fillRect(0,z-4,1024,26);p.line([[0,z],[1024,z]],6,1);p.line([[0,z+20],[1024,z+20]],4,.9);p.c.globalAlpha=.55;p.c.fillStyle='#4a3a1c';p.c.fillRect(0,y,1024,z-y);p.c.globalAlpha=1}else{p.line([[0,y+4],[1024,y+4]],6,1)}}p.c.restore();o.sleeve=p.tex();
 // trousers: v 0 at the hip
 p=P(1024,512,3);{const G=R.leg,yy=y=>512*(1-(.95-y)/(.95-G.end));p.pat(0,0,1024,512,R.pat==='circuit'?.35:.22,.7);if(G.wrap){const y=yy(G.wrap-.02);p.c.fillStyle=R.pat==='slash'?R.trim:'#160a26';p.c.fillRect(0,0,1024,y);p.e.fillStyle='#000';p.e.fillRect(0,0,1024,y);const a=R.pat==='slash'?.95:.4;for(let i=-3;i<8;i++){const q=i*34;p.poly([[0,q],[1024,q+68],[1024,q+79],[0,q+11]].map(([x,b])=>[x,Math.min(b,y)]),a)}p.line([[0,y],[1024,y]],5,1)}else{p.c.fillStyle=R.trim;p.c.fillRect(0,0,1024,26);p.line([[0,5],[1024,5]],6,1);p.line([[0,24],[1024,24]],3,.8)}}o.leg=p.tex();
 // the shoulder pieces: a across, v from the front over the top to the back
 p=P(512,1024,4);p.pat(0,0,512,1024,1,.8);p.trim(0,0,512,1024,74,'r');p.line([[6,0],[6,1024]],8,1);for(const y of[250,774]){p.line([[0,y],[430,y]],3,.5)}o.vest=p.tex();
 p=P(128,1024,5);p.c.fillStyle=R.trim;p.c.fillRect(0,0,128,1024);p.pat(26,0,76,1024,1.6,.32);for(const x of[14,114])p.line([[x,0],[x,1024]],9,1);o.trim=p.tex();
 p=P(512,128,6);p.c.fillStyle=R.trim;p.c.fillRect(0,0,512,128);p.pat(0,26,512,76,1.6,.4);for(const y of[10,118])p.line([[0,y],[512,y]],8,1);o.sash=p.tex();
 p=P(256,32,7);p.c.fillStyle=R.trim;p.c.fillRect(0,0,256,32);for(let i=-1;i<16;i++)p.line([[i*16,32],[i*16+16,0]],4,.9);p.line([[0,2],[256,2]],3,1);p.line([[0,30],[256,30]],3,1);o.cord=p.tex();
 // panels
 p=P(512,1024,8);p.c.fillStyle=R.trim;p.c.fillRect(0,0,512,1024);p.pat(60,0,392,960,1.5,1);p.trim(0,0,512,1024,60);{const x=256;p.line([[x-70,1024],[x-70,820],[x,750],[x+70,820],[x+70,1024]],6,1);p.line([[x-40,1024],[x-40,840],[x,800],[x+40,840],[x+40,1024]],4,.8);p.line([[x,740],[x,560]],5,.9);p.dot(x,556,10)}o.front=p.tex();
 p=P(1024,1024,9);p.pat(0,430,1024,560,.55,1);p.trim(0,0,1024,1024,54);o.side=p.tex();
 p=P(1024,1024,10);p.pat(0,240,1024,740,.6,1.1);p.trim(0,0,1024,1024,54);o.back=p.tex();
 p=P(128,1024,11);p.c.fillStyle=R.trim;p.c.fillRect(0,0,128,1024);p.pat(20,0,88,1024,1.4,.4);p.trim(0,0,128,1024,16);for(let y=780;y<1024;y+=26)p.line([[14,y],[114,y]],4,.9);o.tail=p.tex();
 p=P(128,2048,12);p.c.fillStyle='#39106a';p.c.fillRect(0,0,128,2048);p.e.fillStyle=rgba(R.glow,.16);p.e.fillRect(0,0,128,2048);p.pat(14,0,100,2048,1,.5);for(const x of[6,122])p.line([[x,0],[x,2048]],8,1);o.ribbon=p.tex();return o}
// ---------- one shader over three's own metal and cloth: moving light, pearl sheen, scan lines, slices that slip when hit, and pixels
const NOISE=`float h21(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
`;
function digital(mat,U,o={}){mat.onBeforeCompile=s=>{Object.assign(s.uniforms,U,{uIrid:{value:o.irid||0},uKind:{value:o.kind||0}});
 s.vertexShader='varying vec3 vW;uniform float uGlitch,uT;\n'+NOISE+s.vertexShader.replace('#include <project_vertex>',`
  {float sl=floor(transformed.y*22.+floor(uT*24.)*3.);float g=h21(vec2(sl,floor(uT*24.)));transformed.x+=(g-.5)*step(.62,g)*uGlitch*.5;transformed.z+=(fract(g*7.)-.5)*step(.7,g)*uGlitch*.35;}
  #include <project_vertex>
  vW=(modelMatrix*vec4(transformed,1.)).xyz;`);
 s.fragmentShader='varying vec3 vW;uniform float uT,uGlow,uIrid,uKind,uForm,uFlash,uWorn;uniform vec3 uCol,uCol2;\n'+NOISE+s.fragmentShader.replace('#include <map_fragment>',`#include <map_fragment>
  vec3 cell=floor(vW*vec3(46.,46.,46.));float hc=h21(cell.xy+cell.z*7.13);
  float form=uForm*2.35-vW.y-hc*.35;if(form<0.)discard;float edge=smoothstep(.12,0.,form)*step(uForm,.999);
  float frayed=0.;
  #ifdef PANEL
  {vec2 pc=floor(vUv*PANEL);float n=h21(pc+floor(uT*3.+h21(pc)*9.)*.13);float lim=.045+uWorn*.42;float k=vUv.y/lim;if(k<1.&&n>k*.9+.12)discard;frayed=smoothstep(1.25,.3,k)*.9;}
  #endif`).replace('#include <emissivemap_fragment>',`#include <emissivemap_fragment>
  float nv=abs(dot(normalize(vNormal),normalize(vViewPosition)));float fr=pow(1.-nv,3.);
  float run=.62+.55*smoothstep(.72,1.,sin(vW.y*5.+vUv.x*4.-uT*2.6)*.5+.5)+.12*sin(uT*3.+vW.x*4.);
  totalEmissiveRadiance*=uGlow*run*(1.+uWorn*.5);
  vec3 pearl=.5+.5*cos(6.283*(nv*1.15+vW.y*.35+vec3(0.,.33,.67))+uT*.25);
  totalEmissiveRadiance+=mix(uCol,pearl,.35+.4*uIrid)*fr*(uKind>.5?.55:.30+.5*uIrid);
  if(uKind<.5)diffuseColor.rgb=mix(diffuseColor.rgb,diffuseColor.rgb*(.55+pearl*.9),uIrid*.55);
  if(uKind>.5){float sc=smoothstep(.86,1.,sin(vW.y*260.-uT*5.)*.5+.5);totalEmissiveRadiance+=uCol*sc*.05;float ln=smoothstep(.985,1.,sin(vW.y*9.-uT*1.7)*.5+.5);totalEmissiveRadiance+=uCol*ln*.35;}
  totalEmissiveRadiance+=(uCol*2.6+.5)*edge+mix(uCol,uCol2,hc)*frayed*(.5+hc);
  totalEmissiveRadiance+=mix(uCol,vec3(1.),.35)*uFlash*(.16+fr*1.9);`)};
 mat.customProgramCacheKey=()=>'dig'+(o.panel||'');if(o.panel)mat.defines={...mat.defines,PANEL:o.panel,USE_UV:''};else mat.defines={...mat.defines,USE_UV:''};return mat}
const GHOST=(col)=>new T3.ShaderMaterial({transparent:true,depthWrite:false,blending:T3.AdditiveBlending,uniforms:{uA:{value:0},uC:{value:new T3.Color(col)},uT:{value:0}},vertexShader:`varying vec3 vN,vV;varying float vy;
#include <common>
#include <skinning_pars_vertex>
void main(){
#include <skinbase_vertex>
#include <beginnormal_vertex>
#include <skinnormal_vertex>
#include <begin_vertex>
#include <skinning_vertex>
vec4 m=viewMatrix*vec4(transformed,1.);vN=normalize(mat3(viewMatrix)*objectNormal);vV=-m.xyz;vy=transformed.y;gl_Position=projectionMatrix*m;}`,fragmentShader:`varying vec3 vN,vV;varying float vy;uniform float uA,uT;uniform vec3 uC;void main(){float f=pow(1.-abs(dot(normalize(vN),normalize(vV))),1.6);float s=.55+.45*step(.5,fract(vy*38.-uT*3.));gl_FragColor=vec4(uC*(f*1.5+.10)*s*uA,1.);}`});
// ---------- a whole fighter
class Man{
 constructor(key,scene){const R=this.R=ROBES[key];this.key=key;this.S=R.size;this.sk=new Skel();this.group=new T3.Group();scene.add(this.group);
  const U=this.U={uT:{value:0},uGlow:{value:1.5},uGlitch:{value:0},uForm:{value:1},uFlash:{value:0},uWorn:{value:0},uCol:{value:new T3.Color(R.glow)},uCol2:{value:new T3.Color(R.glow2)}};
  this.bones=BIND.m.map(()=>{const b=new T3.Bone();b.matrixAutoUpdate=false;b.matrixWorldAutoUpdate=false;return b});this.skel=new T3.Skeleton(this.bones,INV);
  const W=Man.cloth[key]=Man.cloth[key]||weave(R,key.length*991+key.charCodeAt(0));const parts=Man.parts[key]=Man.parts[key]||robeParts(R);
  const add=(g,m)=>{const s=new T3.SkinnedMesh(g,m);s.bind(this.skel,new T3.Matrix4());s.frustumCulled=false;s.castShadow=true;s.receiveShadow=true;this.group.add(s);return s};
  const chrome=this.chrome=digital(new T3.MeshStandardMaterial({color:R.pat==='maze'?'#8f8a90':'#a9adbd',metalness:1,roughness:.16,envMapIntensity:1.25}),U,{kind:1});
  if(!Man.body){Man.body=merge(chromeParts());Man.hands={};for(const k of['L','R'])for(const o of[0,1])Man.hands[k+o]=hand(k,o)}
  this.body=add(Man.body,chrome);this.hands={};for(const k in Man.hands)this.hands[k]=add(Man.hands[k],chrome);
  const cloth=(t,x={})=>digital(new T3.MeshStandardMaterial({map:t.map,emissiveMap:t.em,emissive:'#ffffff',roughness:R.irid>.9?.38:.58,metalness:R.irid>.9?.15:.08,envMapIntensity:R.irid>.9?.55:.7,side:T3.DoubleSide,...x}),U,{irid:R.irid,panel:x.pn});
  this.robe=[];for(const k in parts)this.robe.push(add(parts[k],cloth(W[k])));
  const ps=R.panels();this.cloth=new Cloth(ps);this.cloth.hem=R.hem;for(const p of ps){const rib=p.tex==='ribbon',m=cloth(W[p.tex],{});if(rib){m.transparent=true;m.opacity=.72;m.depthWrite=true}m.defines.PANEL=p.tex==='tail'||rib?'vec2(6.,'+(rib?'120.':'64.')+')':p.tex==='front'?'vec2(20.,56.)':'vec2(36.,60.)';m.customProgramCacheKey=()=>'pan'+m.defines.PANEL;const s=new T3.Mesh(p.geo,m);s.frustumCulled=false;s.castShadow=!rib;s.receiveShadow=true;this.group.add(s)}
  this.ghosts=[0,1,2,3].map(()=>{const bones=BIND.m.map(()=>{const b=new T3.Bone();b.matrixAutoUpdate=false;b.matrixWorldAutoUpdate=false;return b}),sk=new T3.Skeleton(bones,INV),m=GHOST(R.glow),g=new T3.Group();g.visible=false;for(const q of[Man.body,parts.torso,parts.sleeve,parts.leg,parts.vest]){const s=new T3.SkinnedMesh(q,m);s.bind(sk,new T3.Matrix4());s.frustumCulled=false;g.add(s)}scene.add(g);return{bones,m,g,t:9}});
  this.feet=[1,-1].map(s=>({p:V(),q:QN(),yaw:0,pitch:0,down:true,from:V(),fy:0,fp:0,t:1,dur:0,lift:0}));this.fresh=true;this.pose=copy(REST[key]);this.at=V();this.trail=[]}
 ghost(){const g=this.ghosts.reduce((a,b)=>a.t>b.t?a:b);g.bones.forEach((b,i)=>b.matrixWorld.copy(this.sk.m[i]));g.t=0;g.g.visible=true}
 clip(p){const s=p.st;if(s==='attack')return p.k;if(s==='avoid')return p.av==='duck'&&p.alt?'lean':p.av;if(s==='parry')return p.side>0?'parryR':'parryL';if(s==='dodge'){const a=near(p.da-p.f),q=Math.round(a/(Math.PI/2));return q===0?'dashF':Math.abs(q)===2?'dashB':q>0?'dashL':'dashR'}
  if(s==='hurt')return p.re==='mid'?'mid':p.re==='low'?'lowhit':p.re==='blind'?'blind':p.side>0?'highL':'highR';if(s==='take'||s==='taken')return s+p.v;return FULL[s]?s:null}
 // p the fighter in the rules
 update(p,dt,time){const S=this.S,snap=this.fresh;if(p.n!==this.n||snap){this.n=p.n;this.from=copy(this.pose);this.seg=-1;this.t0=time}
  const k=this.clip(p);let P;const spd=Math.hypot(p.mx,p.mz),lf=(p.mx*Math.sin(p.f)+p.mz*Math.cos(p.f)),ls=(p.mx*Math.cos(p.f)-p.mz*Math.sin(p.f));let seg=-1,K=null,e=0,key=null;
  if(k){K=FULL[k];let i=0;while(i<K.length-1&&p.t>K[i][0])i++;seg=i;const t0=i?K[i-1][0]:0,q=cl01((p.t-t0)/(K[i][0]-t0));e=EASE[K[i][1]](q);key=K[i][2];const last=i===K.length-1&&['attack','avoid','dodge','parry','down','rise','hurt','parried','take'].includes(p.st);if(last)key=this.rest(p,key);if(i===0)wrap(this.from,key);P=mix(i?K[i-1][2]:this.from,key,e)}
  else{key=this.rest(p);wrap(this.from,key);P=mix(this.from,key,sm(0,.2,p.t+(snap?1:0)));const b=Math.sin(time*2.1+p.i*2);P.h[1]+=.007*b;P.c[0]+=1.2*b;P.L[1]+=.008*Math.sin(time*2.1+p.i*2-.6);P.R[1]+=.008*Math.sin(time*2.1+p.i*2-.9);const r=cl01((spd-2.6)/2.4);P.c[0]+=lf*2.2+r*14;P.c[2]-=ls*2.4;P.hr[2]-=ls*1.2;P.h[1]-=.02*spd*.4;P.d[0]-=lf*1;if(r>0){const w=Math.sin(time*13);P.L[2]+=(w*.26-.12)*r;P.R[2]-=(w*.26-.05)*r;P.L[1]-=.14*r;P.R[1]-=.05*r;P.h[1]+=Math.abs(Math.cos(time*13))*.05*r}}
  this.pose=P;this.at.set(p.x,0,p.z);const at=this.at;
  // feet: they stay where they stand until the pose, or the walk, needs them elsewhere
  const Q=QN().setFromAxisAngle(AY,p.f),big=['down','taken','dead','rise'].includes(p.st);
  this.feet.forEach((F,i)=>{const kf=i?'rf':'lf',loc=a=>V(a[0],a[1],a[2]).multiplyScalar(S).applyQuaternion(Q).add(at),g=k?key[kf]:P[kf],tgt=loc(g),yaw=p.f+g[3]*D2R;
   if(snap){F.p.copy(tgt);F.yaw=yaw;F.pitch=g[4];F.t=1}
   if(k){if(this.seg!==seg){F.from.copy(F.p);F.fy=F.yaw;F.fp=F.pitch;while(F.fy-yaw>Math.PI&&Math.abs(g[3])<=180)F.fy-=2*Math.PI;while(F.fy-yaw<-Math.PI&&Math.abs(g[3])<=180)F.fy+=2*Math.PI;F.stay=!big&&g[1]<.12&&F.p.y<.125*S&&Math.hypot(tgt.x-F.p.x,tgt.z-F.p.z)<.09;F.gr=g[1]<.17;F.lift=F.p.y<.14&&g[1]<.14&&!F.stay&&!big?.05:0}
    if(F.stay&&Math.hypot(tgt.x-F.p.x,tgt.z-F.p.z)>.24){F.stay=false;F.from.copy(F.p)}if(F.stay){F.p.y=lerp(F.from.y,tgt.y,e)}else{F.p.lerpVectors(F.from,tgt,e);F.p.y+=Math.sin(Math.PI*e)*F.lift}F.yaw=lerp(F.fy,yaw,e);F.pitch=lerp(F.fp,g[4],e);F.down=F.gr&&F.p.y<.2;F.t=1}
   else{const lead=.13+spd*.012,wx=tgt.x+p.mx*lead,wz=tgt.z+p.mz*lead;if(F.t>=1){const er=Math.hypot(wx-F.p.x,wz-F.p.z),o=this.feet[1-i];F.er=er;if((er>.13+spd*.05||F.p.y>.13||Math.abs(near(yaw-F.yaw))>.7)&&(o.t>=1||o.t>.72&&spd>3)&&er>=(o.t>=1?(o.er||0)*.8:0)){F.t=0;F.from.copy(F.p);F.fy=F.yaw;F.fp=F.pitch;F.dur=lerp(.24,.15,cl01(spd/5))}else{F.p.y=lerp(F.p.y,tgt.y,1-Math.exp(-20*dt));F.pitch=lerp(F.pitch,g[4],1-Math.exp(-12*dt))}}
    if(F.t<1){F.t=Math.min(1,F.t+dt/F.dur);const q=sm(0,1,F.t);F.p.set(lerp(F.from.x,wx,q),lerp(F.from.y,tgt.y,q)+Math.sin(Math.PI*F.t)*(.045+spd*.025),lerp(F.from.z,wz,q));F.yaw=F.fy+near(yaw-F.fy)*q;F.pitch=lerp(F.fp,g[4],q)+Math.sin(Math.PI*F.t)*spd*8}F.down=true}
   F.q.setFromEuler(new T3.Euler(F.pitch*D2R,F.yaw,0,'YXZ'))});this.seg=seg;
  this.sk.solve(P,at,p.f,S,this.feet,snap?0:dt);this.bones.forEach((b,i)=>b.matrixWorld.copy(this.sk.m[i]));
  for(const s of['L','R']){const o=P.g[s==='L'?0:1]>.5;this.hands[s+0].visible=!o;this.hands[s+1].visible=o}
  if(snap)this.cloth.fresh=true;this.fresh=false;const n=snap?70:1;for(let i=0;i<n;i++)this.cloth.step(this.sk,S,snap?1/45:dt,time,.7);
  for(const g of this.ghosts){g.t+=dt;const a=1-g.t/.5;g.g.visible=a>0;g.m.uniforms.uA.value=Math.max(0,a)*.5;g.m.uniforms.uT.value=time}
  this.U.uT.value=time}
 // each robe rests its own way; the middle of a move is shared
 rest(p){return REST[this.key]}
 limb(l){const J=this.sk.j;return{L:J.haL,R:J.haR,EL:J.elL,FR:J.foR,FL:J.foL,LR:J.haR}[l]}
 show(on){this.group.visible=on;if(!on)for(const g of this.ghosts)g.g.visible=false}
}
Man.cloth={};Man.parts={};
