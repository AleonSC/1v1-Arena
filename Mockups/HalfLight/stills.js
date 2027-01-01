// Still pictures of the same race in other styles, drawn at full size. node shot.js looks [names] takes them.
// Every surface carries a kind and a place (angle and distance on the pipe); a look is what it does with those.
const NOISE = `
float h1(float x){return fract(sin(x*127.1)*43758.545);}float h2(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.545);}
float n2(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
float fb(vec2 p){float a=.5,r=0.;for(int i=0;i<6;i++){r+=a*n2(p);p=p*2.03+17.1;a*=.5;}return r;}
float n3(vec3 p){vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);float a=dot(i.xy,vec2(1.,57.))+i.z*113.;
return mix(mix(mix(h1(a),h1(a+1.),f.x),mix(h1(a+57.),h1(a+58.),f.x),f.y),mix(mix(h1(a+113.),h1(a+114.),f.x),mix(h1(a+170.),h1(a+171.),f.x),f.y),f.z);}
float fb3(vec3 p){float a=.5,r=0.;for(int i=0;i<5;i++){r+=a*n3(p);p=p*2.03+7.7;a*=.5;}return r;}`;
const COMMON = `precision highp float;varying vec3 vP,vN,vC;varying vec4 vG,vK;uniform vec3 uEye,uSun,uRight,uUp,uFwd,C0,C1;uniform vec4 uB0,uB1;uniform float uPass,uTun;uniform vec2 uTan;
${NOISE}
float wr(float d){return mod(d+180.,360.)-180.;}
float path(vec4 b,float s){return b.y+b.z*(1.-cos(max(b.x-s,0.)/70.));}
// Distance on the pipe from the light wall of a bike, and how much of that wall there is here.
vec2 nearWall(vec4 b,vec2 as){float d=wr(as.x-path(b,as.y))*.0174533,q=2.*sin(min(abs(d),3.1416)*.5)*${Track.R.toFixed(1)},back=b.x-as.y;return vec2(length(vec2(q,max(-back,0.))),smoothstep(b.w,b.w*.85,back));}
vec3 wallLight(vec2 as,float k){vec2 a=nearWall(uB0,as),b=nearWall(uB1,as);return C0*a.y*exp(-a.x/k)+C1*b.y*exp(-b.x/k);}
float line(float x,float w){return smoothstep(w,w*.4,abs(x));}`;
const STILL_VERT = `attribute vec3 aCol;attribute vec4 aGlow,aK;varying vec3 vP,vN,vC;varying vec4 vG,vK;void main(){vP=position;vN=normal;vC=aCol;vG=aGlow;vK=aK;gl_Position=aK.w>8.5?vec4(position.xy,.99999,1.):projectionMatrix*viewMatrix*vec4(position,1.);}`;
const STILL_MAIN = `void main(){vec3 e=vec3(0.),c;float al=1.,k=vK.w;vec3 V=normalize(vP-uEye),N=normalize(vN);if(k<8.5&&dot(N,V)>0.)N=-N;
if(k>8.5){V=normalize(uFwd+uRight*vP.x*uTan.x+uUp*vP.y*uTan.y);c=sky(V,e);}
else if(k>4.5&&k<5.5){vec4 t=wall(vK.xyz,V,e);c=t.rgb;al=t.a;}
else{float d=length(vP-uEye);c=shade(k,vK.xyz,N,V,d,e);haze(c,e,V,d);}
if(uPass<.5)gl_FragColor=vec4(c,al);else if(uPass<1.5)gl_FragColor=vec4(e,al);else gl_FragColor=k>4.5&&k<5.5?vec4(0.):vec4(N*.5+.5,k>8.5?1.:min(length(vP-uEye)/1200.,.99));}`;

const STYLES = {
  // Painted cels: three flat tones, ink lines, everything back-lit.
  anime: { you: [.1, .95, 1], rival: [1, .27, .1], ink: 1, sun: [.34, .3], bloom: [.5, .55], paint: { you: [.06, .62, .74], rival: [.86, .1, .08] }, glsl: `
vec3 sky(vec3 d,out vec3 e){e=vec3(0.);float y=d.y;vec3 c=mix(vec3(.08,.30,.36),vec3(.015,.05,.13),smoothstep(-.02,.55,y));vec3 q=d*vec3(3.,9.,3.);float f=fb3(q+3.);
 float cl=smoothstep(.5,.53,f+.12*(1.-y));c=mix(c,mix(vec3(.05,.2,.27),vec3(.12,.36,.4),step(.56,f)),cl*.75);
 float a=acos(clamp(dot(d,uSun),-1.,1.));if(a<.16){float m=step(.56,fb3(d*17.+2.));c=mix(vec3(1.,.93,.76),vec3(.93,.8,.6),m);e=c*.45;}else c+=vec3(.95,.75,.45)*.12*step(a,.235);
 float st=h2(floor(d.xy*230.)+floor(d.z*230.));if(st>.9983&&y>.1&&cl<.4&&a>.2)c=vec3(.9,1.,.95);
 for(int i=0;i<3;i++){float fi=float(i),az=atan(d.x,-d.z)*(26.-fi*6.),id=floor(az),w=.03+.16*h1(id+fi*37.)*(1.-fi*.2)-fi*.05;if(y<w){vec2 u=vec2(fract(az)*7.,y*210.);vec2 g=floor(u);float l=step(.62,h2(g+id*13.))*step(.22,fract(u.x))*step(.35,fract(u.y));c=mix(vec3(.07,.24,.3),vec3(.03,.1,.17),fi*.5);vec3 L=mix(vec3(1.,.72,.3),vec3(.95,.93,.7),h2(g+3.));c=mix(c,L,l*.85);e=L*l*.18;}}
 if(y<0.)c=mix(c,vec3(.1,.16,.2),smoothstep(0.,-.2,y));return c;}
void haze(inout vec3 c,inout vec3 e,vec3 V,float d){float f=smoothstep(180.,800.,d);c=mix(c,mix(vec3(.08,.26,.32),vec3(.05,.1,.14),uTun),f);e*=1.-f*.8;}
vec3 shade(float k,vec3 K,vec3 N,vec3 V,float d,out vec3 e){e=vec3(0.);vec3 L=normalize(uSun+vec3(0.,.5,0.));float l=dot(N,L);
 if(k<.5){vec2 p=vec2(K.x/15.,K.y/24.),g=floor(p),f=fract(p);float lit=step(.05,l+uTun*.3)+step(.55,l);vec3 c=lit<.5?vec3(.07,.13,.2):lit<1.5?vec3(.13,.24,.31):vec3(.24,.4,.45);if(uTun>.5)c=mix(vec3(.13,.11,.17),vec3(.27,.17,.2),step(.62,.5+.5*cos(K.x*.0174533*1.+2.)));
  float r=h2(g);c*=r>.8?1.16:r<.2?.84:1.;float aw=fwidth(p.x)*1.4,bw=fwidth(p.y)*1.4;float ink=max(step(f.x,.03+aw*.3)*step(aw,.7),step(f.y,.012+bw*.3)*step(bw,.7));if(r>.7&&f.x>.3&&f.x<.7&&f.y>.3&&f.y<.8)ink=max(ink,step(.6,fract(f.y*12.))*.7);c=mix(c,vec3(.02,.03,.07),ink*.85);
  float sc=step(.8,n2(vec2(K.x*1.3,K.y*.035)))*.12;c+=sc;
  vec2 wa=nearWall(uB0,K.xy),wb=nearWall(uB1,K.xy);float ja=(n2(vec2(K.y*.06,2.))-.5)*.9,qa=step(wa.x+ja,1.5)*.5+step(wa.x+ja,4.)*.26,qb=step(wb.x+ja,1.5)*.5+step(wb.x+ja,4.)*.26;c=mix(c,C0*.85,qa*step(.1,wa.y));c=mix(c,C1*.95,qb*step(.1,wb.y));if(mod(g.x,4.)<.5&&f.x>.44&&f.x<.56&&fract(p.y*2.)<.5){c=vec3(1.,.8,.4);e=c*.5;}return c;}
 if(k<1.5){vec3 c=vG.r>.1?vec3(1.,.42,.2):vec3(.1,.13,.2)*(l>0.?1.7:1.);if(vG.r>.1)e=c*.9;return c;}
 if(k<2.5){vec2 u=vec2(K.x*.9,K.y*.45),g=floor(u);vec3 c=l>.1?vec3(.12,.27,.33):vec3(.045,.11,.18);if(h2(g+K.z)>.55&&fract(u.x)>.25&&fract(u.y)>.4){c=mix(vec3(1.,.7,.28),vec3(.95,.95,.75),h2(g));e=c*.25;}return c;}
 if(k<3.5){float s=step(.5,fract((K.x+K.y*2.)*.5));vec3 c=mix(vec3(.12,.05,.08),vec3(.98,.75,.1),s);return c*(l>0.?1.:.7);}
 vec3 c=vC*(l>.35?1.35:l>-.15?.85:.42);vec3 H=normalize(L-V);if(dot(N,H)>.93)c=vec3(1.);if(vG.r+vG.g+vG.b>.1){c=vG.rgb*.4+.6;e=vG.rgb*.9;}return c;}
vec4 wall(vec3 K,vec3 V,out vec3 e){vec3 C=K.z<.5?C0:C1;float t=K.y/340.;float ed=n2(vec2(K.y*.05,K.z*9.))*.2,y=K.x;float top=1.-t*.55-ed*t*2.;float a=step(y,top)*step(ed*t,y);float core=step(abs(y-.55*top),.16*(1.-t));vec3 c=mix(C,mix(C,vec3(1.),.88),core);if(y>top*.86||y<.09)c=C*.72;e=C*a*.62;return vec4(c,a*.96*step(t,1.));}
vec3 post(vec2 u,vec3 c,vec3 g){c=c+g;c=mix(c,c*vec3(1.03,1.,.94),.6);c+=(h2(u*900.)-.5)*.035;return c;}` },

  // A bobsled run cut in a glacier at first light. The trails shine through the ice.
  ice: { you: [.05, .8, 1], rival: [1, .36, .12], sun: [.25, .16], bloom: [.5, .5], paint: { you: [.82, .9, .95], rival: [.95, .93, .9] }, glsl: `
vec3 sky(vec3 d,out vec3 e){e=vec3(0.);float y=max(d.y,0.),a=acos(clamp(dot(d,uSun),-1.,1.));vec3 c=mix(vec3(1.,.72,.55),vec3(.55,.62,.82),smoothstep(0.,.3,y));c=mix(c,vec3(.12,.24,.5),smoothstep(.2,.95,y));c+=vec3(1.,.55,.25)*exp(-a*3.5)*.5+vec3(1.,.9,.7)*smoothstep(.055,.045,a);e=vec3(1.,.8,.5)*smoothstep(.06,.04,a)*1.2;
 float cl=smoothstep(.45,.8,fb(vec2(atan(d.x,-d.z)*3.,y*16.)));c=mix(c,vec3(1.,.8,.72),cl*.45*smoothstep(.6,.05,y));
 float az=atan(d.x,-d.z);for(int i=0;i<3;i++){float f=float(i);float m=(.2-.055*f)*(.45+fb(vec2(az*(3.+f*2.)+f*9.,1.)))+.03*abs(fract(az*(7.+f*5.))-.5)*(1.+f);if(d.y<m){float s=fb(vec2(az*40.,d.y*50.+az*30.)),r=fb(vec2(az*(9.+f*4.)+2.,d.y*13.));vec3 sn=mix(vec3(.38,.5,.72),vec3(1.,.84,.77),smoothstep(.42,.6,r)),rk=vec3(.24,.32,.48);vec3 q=mix(sn,rk,smoothstep(.56,.68,s)*.7);c=mix(q,vec3(.86,.72,.72),.62-.27*f);e*=0.;}}return c;}
void haze(inout vec3 c,inout vec3 e,vec3 V,float d){float f=1.-exp(-d/520.);f*=mix(1.,.55,uTun);c=mix(c,mix(vec3(.93,.76,.72),vec3(.12,.42,.62),uTun),f*.9);e*=1.-f*.6;}
vec3 shade(float k,vec3 K,vec3 N,vec3 V,float d,out vec3 e){e=vec3(0.);float l=dot(N,uSun),fr=pow(1.-abs(dot(N,V)),4.);
 if(k<.5){vec2 p=vec2(K.x*${(Track.R*D2R).toFixed(4)},K.y);vec3 T=refract(V,N,.76);vec2 q=p+vec2(dot(T,vec3(1.,.5,.3)),dot(T,vec3(.2,.6,-1.)))*1.6;
  float deep=fb(q*vec2(.35,.07)+3.),vein=1.-abs(fb(q*vec2(.5,.16))*2.-1.),cr=smoothstep(.972,.999,1.-abs(fb(q*vec2(.3,.06)+9.)*2.-1.)),bub=smoothstep(.8,.9,n2(q*vec2(9.,3.)))*smoothstep(.55,.7,deep);
  float frost=smoothstep(.5,.75,fb(p*vec2(1.4,.28)))*.4+smoothstep(56.,92.,abs(K.x))*(1.-uTun)*.55;
  vec3 c=mix(vec3(.015,.13,.3),vec3(.1,.5,.68),deep*1.25);c=mix(c,vec3(.35,.82,.9),pow(vein,7.)*.35);c+=cr*vec3(.6,.85,.95)*.16+bub*.16;
  c*=.62+.5*max(l,0.)+uTun*.1;c=mix(c,vec3(.8,.89,.96)*(.62+.45*max(l,0.)),clamp(frost,0.,1.));
  float gr=n2(vec2(p.x*22.,p.y*.05));c+=smoothstep(.72,.85,gr)*.11*(1.-frost);
  vec3 near=wallLight(K.xy,.55),mid=wallLight(K.xy,2.),far=wallLight(K.xy,5.5);float sc=.5+.8*pow(vein,3.)+cr*.5;c+=(mid*.72+far*.3)*sc+near*.6;e=mid*.2*sc+near*.35;
  vec3 rf=reflect(V,N);vec3 dd;vec3 s=uTun>.5?vec3(.25,.6,.75):sky(normalize(rf+vec3(0.,.02,0.)),dd);c=mix(c,s,clamp(.05+fr*.65,0.,1.)*(1.-frost*.8));c+=pow(max(dot(rf,uSun),0.),90.)*vec3(1.,.8,.6)*(1.-uTun);return c;}
 if(k<1.5){vec3 c=mix(vec3(.5,.62,.82),vec3(1.,.95,.92),smoothstep(-.3,.6,l))*(.85+.2*fb(vP.xz*3.));if(uTun>.5){c=vec3(.5,.9,1.);e=c*.5;}return c;}
 if(k<2.5){float n=fb(vec2(K.x*.4,K.y*.09)+K.z);vec3 c=mix(vec3(.2,.45,.68),vec3(.95,.87,.86),smoothstep(-.2,.7,l+n*.5-.2));return c;}
 if(k<3.5){float n=fb(K.xy*1.7);vec3 c=mix(vec3(.55,.05,.1),vec3(1.,.32,.25),n*fr+n*.7);c+=smoothstep(.95,1.,1.-abs(n*2.-1.))*.4;e=vec3(.5,.05,.06)*.4;return c;}
 vec3 rf=reflect(V,N),dd;vec3 c=vC*(.35+.75*max(l,0.)+.25*(N.y*.5+.5));c=mix(c,sky(normalize(vec3(rf.x,abs(rf.y),rf.z)),dd)*.9,.12+fr*.5);if(vG.r+vG.g+vG.b>.1){c=vG.rgb*.5+.5;e=vG.rgb*.9;}return c;}
vec4 wall(vec3 K,vec3 V,out vec3 e){vec3 C=K.z<.5?C0:C1;float t=K.y/330.,y=K.x;float n=fb(vec2(K.y*.12,y*4.+K.z*7.));float a=smoothstep(1.,.75,y+n*.5*(.3+t))*(1.-t);vec3 c=mix(C,vec3(1.),pow(1.-y,3.)*.8+.12);c+=smoothstep(.95,1.,1.-abs(n*2.-1.))*.5;e=C*a*.6;return vec4(c,a*.82);}
vec3 post(vec2 u,vec3 c,vec3 g){c+=g;vec2 q=u*vec2(150.,84.),i=floor(q);float r=h2(i);vec2 o=fract(q)-.5-(vec2(h2(i+3.),h2(i+7.))-.5)*.7;c+=smoothstep(.12*r,0.,length(o*vec2(1.,.5)))*step(.965,r)*.6*(1.-uTun);c=c*c*(3.-2.*clamp(c,0.,1.))*.35+c*.65;return c;}` },

  // White porcelain in the sun. Only the bikes and their light have colour.
  day: { you: [0, .52, .95], rival: [1, .25, .08], sun: [-.42, .62], bloom: [.18, .15], solid: 1, paint: { you: [.96, .97, .98], rival: [.96, .97, .98] }, glsl: `
vec3 sky(vec3 d,out vec3 e){e=vec3(0.);float y=max(d.y,0.),a=acos(clamp(dot(d,uSun),-1.,1.));vec3 c=mix(vec3(.86,.95,.99),vec3(.2,.56,.9),pow(smoothstep(0.,.9,y),.7));vec2 p=d.xz/(d.y+.12);float n=fb(p*1.1+vec2(4.,1.)),m=fb(p*1.1+vec2(4.,1.)+uSun.xz*.12);float k=smoothstep(.5,.66,n);c=mix(c,mix(vec3(1.),vec3(.78,.86,.94),clamp((m-.5)*4.,0.,1.)),k*smoothstep(.02,.14,d.y));c+=vec3(1.,.97,.88)*(exp(-a*8.)*.4+smoothstep(.05,.04,a));if(d.y<0.)c=mix(c,vec3(.75,.88,.95),smoothstep(0.,-.4,d.y));return c;}
void haze(inout vec3 c,inout vec3 e,vec3 V,float d){c=mix(c,mix(vec3(.86,.94,.985),vec3(.97),uTun),(1.-exp(-d/620.))*.92);}
float blob(vec4 b,vec2 as){vec2 q=vec2(wr(as.x-b.y)*${(Track.R*D2R).toFixed(4)},(as.y-b.x+.3)*.42);return smoothstep(1.5,.2,length(q));}
vec3 shade(float k,vec3 K,vec3 N,vec3 V,float d,out vec3 e){e=vec3(0.);float l=dot(N,uSun),amb=.5+.5*N.y,fr=pow(1.-abs(dot(N,V)),5.);vec3 dd;
 if(k<.5){vec2 p=vec2(K.x/20.,K.y/40.),f=abs(fract(p+.5)-.5);float w=max(fwidth(p.x),.0016),v=max(fwidth(p.y),.0005);
  // the far wall's own shadow falls across the pipe
  float sh=uTun>.5?0.:smoothstep(-.02,.03,l-.22);vec3 c=mix(vec3(.66,.76,.88),vec3(1.,.985,.96),sh);if(uTun>.5){float r=abs(fract(K.y/50.)-.5)*2.;c=mix(vec3(.72,.79,.87),vec3(1.),pow(r,2.)*.8+.12);}
  c*=mix(1.,.72,smoothstep(w*1.6,w*.4,f.x)*.6);c*=mix(1.,.72,smoothstep(v*1.6,v*.4,f.y)*.6);
  float st=K.x-mod(K.x,1.);if(abs(abs(K.x)-60.)<1.5)c*=vec3(.2,.24,.3)+.0;if(abs(abs(K.x)-64.)<.5)c*=vec3(.35,.4,.46);
  c*=1.-.55*max(blob(uB0,K.xy),blob(uB1,K.xy));
  vec2 a=nearWall(uB0,K.xy),b=nearWall(uB1,K.xy);c=mix(c,C0,a.y*(exp(-a.x/1.5)*.62+exp(-a.x/5.)*.16));c=mix(c,C1,b.y*(exp(-b.x/1.5)*.62+exp(-b.x/5.)*.16));
  vec3 rf=reflect(V,N);c=mix(c,uTun>.5?vec3(1.):sky(normalize(vec3(rf.x,abs(rf.y),rf.z)),dd),.05+fr*.5);return c;}
 if(k<1.5)return uTun>.5?vec3(1.):mix(vec3(.55,.64,.75),vec3(1.),smoothstep(-.1,.4,l));
 if(k<2.5){vec2 u=vec2(K.x*.5,K.y*.16);vec3 c=mix(vec3(.63,.74,.87),vec3(1.,.99,.97),smoothstep(-.05,.1,l));float g=step(.3,fract(u.y));return mix(c,c*vec3(.72,.85,.95),g*.55);}
 if(k<3.5){vec3 c=vec3(1.,.8,.05)*(.65+.4*max(l,0.));return c;}
 vec3 rf=reflect(V,N);vec3 c=vC*(.42+.35*amb+.45*max(l,0.));c=mix(c,sky(normalize(vec3(rf.x,abs(rf.y),rf.z)),dd),.1+fr*.6);c+=pow(max(dot(rf,uSun),0.),60.)*.7;if(vG.r+vG.g+vG.b>.1){c=vG.rgb*1.05;e=vG.rgb*.4;}return c;}
vec4 wall(vec3 K,vec3 V,out vec3 e){vec3 C=K.z<.5?C0:C1;float t=K.y/330.,y=K.x;vec3 c=mix(C,vec3(1.),smoothstep(.9,.95,y)*.75+.1*y);e=vec3(0.);return vec4(c,(.72+.25*smoothstep(.88,.94,y))*smoothstep(1.,.85,t));}
vec3 post(vec2 u,vec3 c,vec3 g){c+=g*.6;return pow(clamp(c,0.,1.),vec3(1.06));}` },

  // A sign shop: every edge is a glass tube on brackets, in front of dark brick.
  neon: { you: [.1, .9, 1], rival: [1, .5, .06], tubes: 1, sun: [.3, .34], bloom: [.95, 1.25], paint: { you: [.03, .03, .04], rival: [.03, .03, .04] }, glsl: `
vec3 brick(vec2 p){p.y*=1.;float r=floor(p.y);p.x+=mod(r,2.)*.5;vec2 g=floor(p),f=fract(p);float m=step(.05,f.x)*step(.12,f.y);float n=h2(g);return mix(vec3(.05,.045,.05),mix(vec3(.17,.075,.065),vec3(.26,.11,.08),n)*(.75+.4*n2(p*9.)),m);}
vec3 sky(vec3 d,out vec3 e){e=vec3(0.);vec2 q=vec2(dot(d,uRight),dot(d,uUp))/max(dot(d,uFwd),.01);vec3 c=brick(q*vec2(11.,26.))*(.55+1.1*exp(-dot(q-vec2(.42,.4),q-vec2(.42,.4))*5.))*vec3(.95,.85,1.25);
 float r=length(q-vec2(.42,.4)),r2=length(q-vec2(.5,.45));float o=line(r-.17,.007)*step(.155,r2)+line(r2-.15,.007)*step(r,.17);for(int i=0;i<5;i++){float f=float(i);vec2 s=q-vec2(-.75+f*.36+.1*h1(f),.36+.24*h1(f+3.));s*=1.+h1(f+8.);o+=line(abs(s.x)+abs(s.y)*.0+0.,.006)*step(abs(s.y),.045)+line(s.y,.006)*step(abs(s.x),.045);}if(r<.165)o=min(o,line(r2-.15,.007));vec3 L=mix(vec3(1.,.85,.35),vec3(1.),.5);c+=L*o;e=vec3(1.,.75,.25)*o*1.1;return c;}
void haze(inout vec3 c,inout vec3 e,vec3 V,float d){float f=smoothstep(160.,620.,d);if(vK.w<5.5)c=mix(c,vec3(.02,.012,.025),f);e*=1.-f*.7;}
vec3 shade(float k,vec3 K,vec3 N,vec3 V,float d,out vec3 e){e=vec3(0.);
 if(k>5.5){float f=abs(dot(N,V));vec3 c=mix(vC,vec3(1.),smoothstep(.35,.95,f)*.82);c*=.75+.4*f;e=vC*1.05;return c;}
 if(k<.5){vec2 p=vec2(K.x*${(Track.R*D2R).toFixed(4)},K.y);float a=wr(K.x)/30.,s=K.y/40.;float da=abs(fract(a+.5)-.5)*5.2,ds=abs(fract(s+.5)-.5)*40.;vec3 b=vec3(.055,.05,.065)*(.7+.5*n2(p*vec2(3.,.5)));
  vec3 cl=mod(floor(a+.5)+12.,2.)<.5?vec3(.95,.12,.5):vec3(.3,.18,1.);vec3 L=cl*exp(-da*1.1)*.34+vec3(.55,.25,1.)*exp(-ds*.34)*.4+wallLight(K.xy,1.8)*.8;vec2 u=fract(p*vec2(1.,.25)*1.2)-.5;float hole=smoothstep(.1,.07,length(u*vec2(1.,3.)));b*=1.-hole*.6;return b+L*(.35+.65*n2(p*7.))*.8;}
 if(k<1.5)return vec3(.03,.03,.04);if(k<2.5)return vec3(.02,.018,.03);if(k<3.5)return vec3(.05,.02,.025);
 return vC*.8+.02;}
vec4 wall(vec3 K,vec3 V,out vec3 e){vec3 C=K.z<.5?C0:C1;float t=K.y/330.;e=C*.1*(1.-t);return vec4(C*.5,.16*(1.-t)*(1.-K.x*.5));}
vec3 post(vec2 u,vec3 c,vec3 g){c=c*.9+g*1.15;c=c/(1.+c*.12);return pow(c,vec3(.95));}` },

  // One frame of film with the shutter open: star trails, light ribbons, a ghost of the bikes.
  photo: { you: [.35, .8, 1], rival: [1, .3, .07], sun: [.12, .72], bloom: [.55, .5], ribbons: 1, paint: { you: [.1, .11, .13], rival: [.1, .11, .13] }, glsl: `
vec3 sky(vec3 d,out vec3 e){e=vec3(0.);float y=d.y;vec3 c=mix(vec3(.23,.13,.085),vec3(.018,.028,.055),pow(smoothstep(-.03,.5,y),.5));
 // stars turn round the pole while the shutter is open
 float a=acos(clamp(dot(d,uSun),-1.,1.));vec3 X=normalize(cross(uSun,vec3(.3,.2,1.))),Y=cross(uSun,X);float ph=atan(dot(d,X),dot(d,Y));for(int i=0;i<2;i++){float R=a*(150.+90.*float(i)),r=floor(R),m=h1(r+float(i)*400.);for(int j=0;j<3;j++){float st=h1(r*3.7+float(j)*7.1)*6.2832,le=.42,q=mod(ph-st,6.2832);float on=smoothstep(0.,.01,q)*smoothstep(le,le-.01,q)*step(.45,m);float w=smoothstep(.42,.1,abs(fract(R)-.5));vec3 T=mix(vec3(1.,.72,.5),vec3(.62,.78,1.),h1(r+float(j)));c+=T*on*w*pow(m,4.)*.75*smoothstep(.0,.25,y);}}
 float az=atan(d.x,-d.z),m=.025+.06*fb(vec2(az*4.,3.))+.015*n2(vec2(az*60.,1.));if(y<m){c=vec3(.012,.012,.016)+vec3(.25,.12,.05)*.12*smoothstep(m-.05,m,y);float s=step(.9,h2(floor(vec2(az*190.,y*230.))));if(y<m*.65){c+=vec3(1.,.6,.25)*s*.55;e+=vec3(1.,.55,.2)*s*.3;}}return c;}
void haze(inout vec3 c,inout vec3 e,vec3 V,float d){float f=1.-exp(-d/700.);c=mix(c,mix(vec3(.13,.08,.055),vec3(.3,.15,.05),uTun),f*.85);e*=1.-f*.4;}
vec3 shade(float k,vec3 K,vec3 N,vec3 V,float d,out vec3 e){e=vec3(0.);float fr=pow(1.-abs(dot(N,V)),4.);
 if(k<.5){vec2 p=vec2(K.x*${(Track.R*D2R).toFixed(4)},K.y);float n=fb(p*vec2(1.1,.5)),fine=fb(p*vec2(6.,5.)),st=smoothstep(.45,.75,fb(vec2(p.x*2.6,p.y*.05)));float al=.17+.13*n+.06*fine-.08*st;vec2 q=vec2(K.x/22.5,K.y/18.),f=abs(fract(q+.5)-.5);al*=1.-.6*smoothstep(.012,.004,f.x)-.6*smoothstep(.005,.0015,f.y);vec2 hq=vec2(fract(q.x*2.)-.5,fract(q.y*2.)-.5);al*=1.-.7*smoothstep(.05,.03,length(hq*vec2(1.47,4.5)));
  vec3 L=wallLight(K.xy,1.4)*3.2+wallLight(K.xy,5.)*1.5+vec3(.05,.045,.05);float lamp=uTun*exp(-pow(wr(K.x-180.)*.012,2.))*.0;L+=vec3(1.,.52,.18)*uTun*(.16+.3*exp(-abs(fract(K.y/50.)-.5)*5.));L+=vec3(.05,.07,.12)*(1.-uTun)*max(N.y,0.);
  vec3 c=al*L;float wet=smoothstep(.45,.62,fb(p*vec2(.35,.09)+5.));vec3 g=wallLight(K.xy,.5)*1.2+wallLight(K.xy,2.2)*.35;c+=wet*g*(.35+fr);return c;}
 if(k<1.5){if(uTun>.5){vec3 c=vec3(1.,.6,.26);float a=abs(wr(vK.x));float on=step(120.,a)*step(a,150.);e=c*on*1.3;return c*on*1.4+vec3(.05,.03,.02);}return vec3(.035,.032,.034);}
 if(k<2.5){vec2 u=vec2(K.x*.7,K.y*.3),g=floor(u);vec3 c=vec3(.02,.018,.02);float w=step(.8,h2(g+K.z))*step(.25,fract(u.x))*step(.4,fract(u.y));c+=vec3(1.,.66,.33)*w*.6;e=vec3(1.,.6,.3)*w*.18;return c;}
 if(k<3.5){float s=step(.5,fract((K.x+K.y*2.)*.5));return mix(vec3(.1),vec3(.5,.06,.04),s)*.7;}
 vec3 c=vC*.7+pow(max(N.y,0.),2.)*vec3(.07,.05,.04)+fr*.12;if(vG.r+vG.g+vG.b>.1){c=vG.rgb*.8+.3;e=vG.rgb*.9;}return c;}
vec4 wall(vec3 K,vec3 V,out vec3 e){int i=int(K.z+.5);vec3 C=i<1?C0:i<2?C1:i<3?vec3(1.,.04,.03):vec3(1.,.9,.7);float t=K.y/420.,y=abs(K.x-.5)*2.;float a=smoothstep(1.,.25,y)*smoothstep(1.,.35,t)*(.6+.55*n2(vec2(K.y*.02,K.z*31.+floor(K.x*3.))));vec3 c=mix(C,vec3(1.),smoothstep(.5,0.,y)*.72);e=C*a*.62;return vec4(c*1.9,a);}
vec3 post(vec2 u,vec3 c,vec3 g){c=c*1.45+g*1.7;vec2 q=u-.5;c*=1.-dot(q,q)*.95;float gr=(h2(floor(u*vec2(1300.,730.)))+h2(floor(u*vec2(900.,500.))+9.)-1.);c+=gr*.045*(.5+c);c=1.-exp(-c*1.55);c=mix(vec3(dot(c,vec3(.3,.6,.1))),c,1.08);return c*vec3(1.02,1.,.95)+vec3(.012,.01,.016);}` },
};

// ---- the scene, with smooth corners ----
class Heap {
  constructor() { this.p = []; this.n = []; this.c = []; this.g = []; this.k = []; }
  v(p, n, c, g, k) { this.p.push(p.x, p.y, p.z); this.n.push(n.x, n.y, n.z); this.c.push(...c); this.g.push(...g); this.k.push(...k); }
  quad(P, N, K, c = [1, 1, 1], g = [0, 0, 0, 0]) { for (const i of [0, 1, 2, 0, 2, 3]) this.v(P[i], Array.isArray(N) ? N[i] : N, c, g, K[i]); }
  flat(P, K, c, g) { this.quad(P, V().subVectors(P[1], P[0]).cross(V().subVectors(P[3], P[0])).normalize(), K, c, g); }
  tube(path, r, c, closed) {
    const n = path.length, S = 8, rings = []; for (let i = 0; i < n; i++) { const d = V().subVectors(path[closed ? (i + 1) % n : Math.min(n - 1, i + 1)], path[closed ? (i + n - 1) % n : Math.max(0, i - 1)]).normalize(), s = V().crossVectors(d, Math.abs(d.y) > .9 ? V(1, 0, 0) : V(0, 1, 0)).normalize(), u = V().crossVectors(s, d); rings.push(Array.from({ length: S }, (_, j) => { const a = j / S * 6.2832, N = V().addScaledVector(s, Math.cos(a)).addScaledVector(u, Math.sin(a)); return [path[i].clone().addScaledVector(N, r), N]; })); }
    for (let i = 0; i + 1 < n + (closed ? 1 : 0); i++) { const A = rings[i], B = rings[(i + 1) % n]; for (let j = 0; j < S; j++) { const q = [A[j], A[(j + 1) % S], B[(j + 1) % S], B[j]], K = [0, 0, 0, 6]; this.quad(q.map(e => e[0]), q.map(e => e[1]), [K, K, K, K], c); } }
  }
  geometry() { const o = new THREE.BufferGeometry(); for (const [n, a, k] of [['position', this.p, 3], ['normal', this.n, 3], ['aCol', this.c, 3], ['aGlow', this.g, 4], ['aK', this.k, 4]]) o.setAttribute(n, new THREE.Float32BufferAttribute(a, k)); return o; }
}

function still(name, shot, W, H) {
  const L = STYLES[name], { R, point, reach } = Track, solid = new Heap(), glass = new Heap(), s0 = shot.s, B = [{ s: s0, a: shot.a, sway: shot.sway }, { s: s0 + shot.ahead, a: shot.ra, sway: shot.rsway }], C = [L.you, L.rival], len = L.ribbons ? 420 : 330;
  const way = (b, s) => b.a + b.sway * (1 - Math.cos(Math.max(0, b.s - s) / 70)), inward = (s, a) => { const o = Track.at(s); return V().addScaledVector(o.u, Math.cos(a * D2R)).addScaledVector(o.n, -Math.sin(a * D2R)); };
  const from = s0 - 40, to = s0 + 900, tun = Track.inTunnel(s0) > .5 ? 1 : 0;
  // the pipe
  { const N = 120; let last = null; for (let s = from; s <= to; s += 4) { const A = reach(s), row = Array.from({ length: N + 1 }, (_, j) => { const a = clamp(-180 + j * 360 / N, -A, A); return [point(s, a, R), inward(s, a), [a, s, 0, 0]]; }); if (last) for (let j = 0; j < N; j++) { if (row[j + 1][2][0] - row[j][2][0] < .01) continue; const q = [last[j], last[j + 1], row[j + 1], row[j]]; solid.quad(q.map(e => e[0]), q.map(e => e[1]), q.map(e => e[2])); } last = row; } }
  // rails, arches, tunnel rings: square bars along a path of [s, angle, radius]
  const bar = (pts, w, h, lit) => { let last = null; for (const [s, a, r, ds] of pts) { const q = ds ? [[0, 0], [0, h], [w, h], [w, 0]].map(([z, y]) => point(s + z, a, r + y)) : [[-w, 0], [w, 0], [w, h], [-w, h]].map(([x, y]) => point(s, a + x / R / D2R, r + y - h / 2)); if (last) for (let i = 0; i < 4; i++) { const K = [a, s, 0, 1]; solid.flat([last[i], last[(i + 1) % 4], q[(i + 1) % 4], q[i]], [K, K, K, K], [1, 1, 1], [lit && i === (ds ? 3 : 0) ? 1 : 0, 0, 0, 0]); } last = q; } };
  if (!L.tubes) {
    for (const e of [-1, 1]) { const p = []; for (let s = from; s <= to; s += 6) if (reach(s) < 178) p.push([s, e * (reach(s) + 1.5), R - .1]); if (p.length > 2) bar(p, name === 'ice' ? .8 : .35, name === 'ice' ? 1.3 : .8, 1); }
    for (let s = Math.ceil(from / 50) * 50; s < to; s += 50) { const t = Track.inTunnel(s + 5), ring = (a, b, r, w, h) => bar(Array.from({ length: 61 }, (_, i) => [s, a + (b - a) * i / 60, r, 1]), w, h, 1); if (t > .95) ring(-180, 180, R - .3, 1, .28); else if (t < .01 && s % 200 === 0 && s > s0 + 30) ring(84, 276, R + 1.5, 2.6, 1.6); }
  }
  // gates
  for (const g of Track.gates) if (g.s > s0 + 60 && g.s < to) for (const [c, h] of Track.blocks(g, shot.t || 0)) { const n = 24, P = (i, r, z) => point(g.s + z, c - h + 2 * h * i / n, r), k = (i, r) => [(c - h + 2 * h * i / n) * r * D2R, r, 0, 3]; const rim = []; for (let i = 0; i < n; i++) { solid.flat([P(i, R, 0), P(i + 1, R, 0), P(i + 1, R * .34, 0), P(i, R * .34, 0)], [k(i, R), k(i + 1, R), k(i + 1, R * .34), k(i, R * .34)]); solid.flat([P(i, R * .34, 0), P(i + 1, R * .34, 0), P(i + 1, R * .34, 1.6), P(i, R * .34, 1.6)], [k(i, 1), k(i, 1), k(i, 1), k(i, 1)]); rim.push(P(i, R * .34, -.2)); } if (L.tubes) { rim.push(P(n, R * .34, -.2), P(n, R - .2, -.2)); rim.unshift(P(0, R - .2, -.2)); solid.tube(rim, .16, [1, .1, .12]); solid.tube([P(n * .35, 7.6, -.2), P(n * .65, 5, -.2)], .13, [1, .1, .12]); solid.tube([P(n * .65, 7.6, -.2), P(n * .35, 5, -.2)], .13, [1, .1, .12]); } }
  // towers
  if (!tun) for (let k = Math.floor(from / CHUNK); k <= to / CHUNK; k++) { const rnd = dice(k * 77 + 5); for (let i = 0; i < 9; i++) { const o = Track.at(k * CHUNK + rnd() * CHUNK), side = rnd() < .5 ? -1 : 1, d = 40 + rnd() * rnd() * 210, w = 7 + rnd() * 15, c = o.p.clone().addScaledVector(V(o.n.x, 0, o.n.z).normalize(), side * d), top = c.y - 30 + rnd() * (name === 'photo' ? 40 : 105), bot = c.y - 330;
    if (Track.P.some((q, i) => i % 3 === 0 && Math.hypot(q.x - c.x, q.z - c.z) < w * .8 + R + 8 && q.y < top + R + 8)) continue; const yaw = Math.atan2(o.t.x, o.t.z), taper = name === 'ice' ? .25 : name === 'day' ? .8 : 1, Q = (k, y) => { const a = yaw + Math.PI / 4 + k * Math.PI / 2, W = w * .7 * (y === top ? taper : 1); return V(c.x + Math.sin(a) * W, y, c.z + Math.cos(a) * W); };
    for (let f = 0; f < 4; f++) solid.flat([Q(f, bot), Q(f + 1, bot), Q(f + 1, top), Q(f, top)], [[0, bot, i, 2], [w, bot, i, 2], [w, top, i, 2], [0, top, i, 2]].map(e => [e[0] + f * 31, e[1], e[2] * 7 + k, 2])); solid.flat([Q(0, top), Q(1, top), Q(2, top), Q(3, top)], [0, 1, 2, 3].map(() => [.1, .1, 0, 2]));
    if (L.tubes) { const col = [[.3, .5, 1], [1, .2, .6], [.6, .25, 1], [.2, 1, .7]][i % 4]; solid.tube([Q(0, bot), Q(0, top), Q(1, top), Q(1, bot)], .3, col); solid.tube([Q(2, bot), Q(2, top), Q(3, top), Q(3, bot)], .3, col); } } }
  if (L.tubes) {
    // the pipe's own lines: long tubes every 30 degrees with gaps where they are joined, and rings
    for (let j = -6; j < 6; j++) for (let s = Math.floor(from / 40) * 40; s < to; s += 40) { const a = j * 30; if (Math.abs(a) > reach(s) - 3 || Math.abs(a) > reach(s + 40) - 3) continue; const p = []; for (let i = 0; i <= 6; i++) p.push(point(s + 1.4 + i * 37.2 / 6, a, R - .3)); solid.tube(p, .13, j & 1 ? [.35, .2, 1] : [1, .12, .5]); }
    for (let s = Math.floor(from / 40) * 40; s < to; s += 40) { const A = reach(s), p = []; for (let i = 0; i <= 60; i++) p.push(point(s, -A + 2 * A * i / 60, R - .32)); solid.tube(p, .15, s % 120 === 0 ? [.95, .9, 1] : [.6, .22, 1]); }
    for (const e of [-1, 1]) for (let s = Math.floor(from / 40) * 40; s < to; s += 40) if (reach(s + 40) < 178) { const p = []; for (let i = 0; i <= 6; i++) p.push(point(s + 1 + i * 38 / 6, e * (reach(s + 1 + i * 38 / 6) + 1), R)); solid.tube(p, .2, [1, .12, .5]); }
  }
  // bikes
  const place = B.map((b, i) => { const o = Track.at(b.s), up0 = inward(b.s, b.a), rt0 = V().crossVectors(o.t, up0).normalize(), l = shot.lean[i] * D2R, up = up0.clone().multiplyScalar(Math.cos(l)).addScaledVector(rt0, Math.sin(l)), rt = V().crossVectors(o.t, up), m = new THREE.Matrix4().makeBasis(rt, up, o.t.clone().negate()).setPosition(o.p.clone().addScaledVector(up0, -R + .05)); return m.scale(V(1.5, 1.3, 1.25)); });
  if (!window.roadOnly) B.forEach((b, i) => { // match.js of HalfPress looks at the road alone
    const m = place[i];
    if (L.tubes) { // outlines of wheels, body and rider
      const T = (pts, c, closed, r = .055) => { const curve = new THREE.CatmullRomCurve3(pts.map(p => V(...p)), closed, 'catmullrom', .5); solid.tube(curve.getPoints(pts.length * 5).slice(0, closed ? -1 : undefined).map(p => p.applyMatrix4(m)), r, c, closed); }, col = C[i], w = [.95, .95, 1];
      const wheel = (z, r, x, q) => Array.from({ length: 14 }, (_, i) => [x, r + Math.cos(i / 14 * 6.2832) * q, z + Math.sin(i / 14 * 6.2832) * q]);
      for (const x of [-.24, .24]) { T(wheel(1.5, .74, x, .7), col, 1); T(wheel(-1.72, .66, x * .7, .62), col, 1); T([[x * .2, 1, -2.5], [x * 1.1, 1.32, -1.8], [x * 1.4, 1.15, -.9], [x * 1.4, .6, -.2], [x * 1.4, .62, .5], [x * 1.4, 1.2, 1.1], [x * 2, 1.6, 2.5], [x * 1.2, 1.75, 2.45], [x, 1.5, 1.2], [x * 1.2, 1.2, .5], [x * 1.4, 1.4, -.4], [x, 1.5, -1.7]], col, 1); T([[x * 1.3, 1.5, 1], [x * 1.4, 2, .2], [x * 1.2, 2.1, -.45]], w); T([[x * 1.2, 1.9, -.4], [x * 1.9, 1.55, -.8], [x * 1.2, 1.36, -1.25]], w); T([[x, 1.5, .9], [x * 1.9, 1.12, .1], [x * 1.5, .6, .9]], w); }
      T([[-.4, 1.66, 2.55], [.4, 1.66, 2.55]], [1, .1, .15], 0, .09); T(Array.from({ length: 10 }, (_, i) => [Math.cos(i * .6283) * .26, 2.2 + Math.sin(i * .6283) * .27, -.7]), w, 1); T(Array.from({ length: 10 }, (_, i) => [0, 2.2 + Math.cos(i * .6283) * .27, -.76 + Math.sin(i * .6283) * .33]), w, 1);
    }
    const g = makeBike(C[i], 5), p = g.attributes.position, n = p.count, F = [], by = new Map(), P = []; for (let j = 0; j < n; j++) P.push(V().fromBufferAttribute(p, j).applyMatrix4(m));
    for (let j = 0; j < n; j += 3) { const f = V().subVectors(P[j + 1], P[j]).cross(V().subVectors(P[j + 2], P[j])); if (f.lengthSq() < 1e-12) f.set(0, 1, 0); f.normalize(); for (let q = 0; q < 3; q++) { F.push(f); const key = [p.getX(j + q), p.getY(j + q), p.getZ(j + q)].map(e => e.toFixed(3)).join(); (by.get(key) || by.set(key, []).get(key)).push(j + q); } }
    const nrm = P.map(() => null); for (const l of by.values()) for (const a of l) { const s = V(); for (const q of l) if (F[q].dot(F[a]) > .7) s.add(F[q]); nrm[a] = s.normalize(); }
    const base = C[i].map(c => .34 + c * .3), col = g.attributes.aCol, gl = g.attributes.aGlow, A = L.paint[i ? 'rival' : 'you'];
    for (let j = 0; j < n; j++) { let c = [col.getX(j), col.getY(j), col.getZ(j)]; const raw = c[0] / c[2], isBody = Math.abs(raw - base[0] / base[2]) < .02, lum = Math.max(...c); if (isBody) c = A; else c = name === 'day' ? [.13, .15, .19] : name === 'anime' ? (lum > .13 ? [.2, .17, .22] : [.09, .09, .13]) : [.1, .11, .14]; solid.v(P[j], nrm[j], L.tubes ? [.03, .03, .04] : c, L.tubes ? [0, 0, 0, 0] : [gl.getX(j), gl.getY(j), gl.getZ(j), 0], [0, 0, 0, 4]); }
  });
  // walls of light, or for the photo a bundle of thin ribbons
  if (!window.roadOnly) B.forEach((b, i) => {
    const strip = (da, lo, hi, id, start = 3) => { let last = null; for (let d = start; d < len; d += 2.5) { const s = b.s - d; if (s < 0) break; const a = way(b, s) + da, now = [[point(s, a, R - lo), [0, d, id, 5]], [point(s, a, R - hi), [1, d, id, 5]]]; if (last) { const q = [last[0], now[0], now[1], last[1]]; glass.quad(q.map(e => e[0]), V(0, 1, 0), q.map(e => e[1])); } last = now; } };
    if (L.ribbons) { for (const [da, y, w, id] of [[0, .5, .6, i], [-5, 1.95, .34, i], [5, 1.95, .34, i], [0, 2.3, .42, 2], [-3.6, .8, .16, i], [3.8, .95, .18, i], [-2.4, 1.3, .1, 3], [2.6, 1.42, .1, 3], [-1, 1, .14, i], [1.3, 1.62, .1, i], [0, 2.9, .07, 3]]) strip(da, y - w / 2, y + w / 2, id, -1.5); }
    else if (L.tubes) { strip(0, .1, 2.2, i); for (const [r, y] of [[.13, .35], [.13, 2.2], [.09, 1.28]]) { let p = []; for (let d = 3.4; d < len; d += 3) { p.push(point(b.s - d, way(b, b.s - d), R - y)); if (p.length > 16) { solid.tube(p, r, C[i]); p = []; } } } for (let d = 24; d < len; d += 48) { const s = b.s - d - 27.2; solid.tube([point(s, way(b, s), R - .35), point(s, way(b, s), R - 2.2)], .1, C[i]); } }
    else strip(0, 0, 2.3, i);
  });
  // backdrop
  { const q = [V(-1, -1), V(1, -1), V(1, 1), V(-1, 1)], K = [0, 0, 0, 9]; solid.quad(q, V(0, 0, 1), [K, K, K, K]); }

  // camera: a little lower and closer than in the game
  const cam = new THREE.PerspectiveCamera(shot.fov, W / H, .3, 2000), rollA = shot.a * (tun ? .9 : .62) + (shot.turn || 0), cs = s0 - shot.back, u = inward(cs, rollA), rt = V().crossVectors(Track.at(cs).t, u).normalize(), eye = Track.at(cs).p.clone().addScaledVector(u, -R + shot.high).addScaledVector(rt, shot.side || 0), aim = point(s0 + 22, rollA + (shot.a - rollA) * .3, R - (shot.look || 3.6));
  cam.up.copy(u); cam.position.copy(eye); cam.lookAt(aim); cam.updateMatrixWorld(true); const X = V(), Y = V(), Z = V(); cam.matrixWorld.extractBasis(X, Y, Z); Z.negate(); const tan = Math.tan(shot.fov * D2R / 2), at = shot.sun?.[name] || L.sun, sun = Z.clone().addScaledVector(X, at[0] * 1.6).addScaledVector(Y, at[1]).normalize(); if (sun.y < .06) sun.y = .06; sun.normalize();
  const sunny = name === 'day' ? V().copy(Y).multiplyScalar(.8).addScaledVector(X, -.62).addScaledVector(Z, .25).normalize() : sun;
  const uni = { uEye: { value: eye }, uSun: { value: sunny }, uRight: { value: X }, uUp: { value: Y }, uFwd: { value: Z }, C0: { value: V(...C[0]) }, C1: { value: V(...C[1]) }, uB0: { value: new THREE.Vector4(B[0].s, B[0].a, B[0].sway, len) }, uB1: { value: new THREE.Vector4(B[1].s, B[1].a, B[1].sway, len) }, uPass: { value: 0 }, uTun: { value: tun }, uTan: { value: new THREE.Vector2(tan * W / H, tan) } };
  const mk = o => new THREE.ShaderMaterial({ vertexShader: STILL_VERT, fragmentShader: COMMON + L.glsl + STILL_MAIN, uniforms: uni, side: THREE.DoubleSide, ...o }), sc = new THREE.Scene(), add = !L.solid && !L.ink && name !== 'ice';
  const a = new THREE.Mesh(solid.geometry(), mk({})), b = new THREE.Mesh(glass.geometry(), mk({ transparent: true, depthWrite: false, blending: add ? THREE.CustomBlending : THREE.NormalBlending, blendSrc: THREE.SrcAlphaFactor, blendDst: THREE.OneFactor })); a.frustumCulled = b.frustumCulled = false; b.renderOrder = 2; sc.add(a, b);

  const SS = 2, gl = new THREE.WebGLRenderer({ preserveDrawingBuffer: true, antialias: false }); gl.setSize(W, H); gl.setClearColor(0, 1);
  const rt2 = (w, h, f = THREE.LinearFilter) => new THREE.WebGLRenderTarget(w, h, { type: THREE.HalfFloatType, minFilter: f, magFilter: f }), T = [0, 1, 2].map(i => rt2(W * SS, H * SS, i === 2 ? THREE.NearestFilter : THREE.LinearFilter));
  T.forEach((t, i) => { uni.uPass.value = i; b.visible = i < 2; gl.setRenderTarget(t); gl.clear(); gl.render(sc, cam); });
  const flat = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)); flat.frustumCulled = false; const one = new THREE.Scene(); one.add(flat); const eye2 = new THREE.Camera(), pass = (m, t) => { flat.material = m; gl.setRenderTarget(t); gl.render(one, eye2); };
  const blur = new THREE.ShaderMaterial({ vertexShader: QUAD, fragmentShader: BLUR, depthTest: false, uniforms: { map: { value: null }, d: { value: new THREE.Vector2() } } });
  let src = T[1]; const soft = [2, 4, 8, 16, 32].map(k => { const x = rt2(W / k | 0, H / k | 0), y = rt2(W / k | 0, H / k | 0); for (let i = 0; i < 2; i++) { blur.uniforms.map.value = src.texture; blur.uniforms.d.value.set(1 / x.width, 0); pass(blur, x); blur.uniforms.map.value = x.texture; blur.uniforms.d.value.set(0, 1 / x.height); pass(blur, y); src = y; } return y; });
  const end = new THREE.ShaderMaterial({ vertexShader: 'varying vec3 vP,vN,vC;varying vec4 vG,vK;void main(){vP=vN=vC=vec3(0.);vG=vK=vec4(0.);gl_Position=vec4(position.xy,0.,1.);}', depthTest: false, uniforms: { ...uni, t0: { value: T[0].texture }, t2: { value: T[2].texture }, uPx: { value: new THREE.Vector2(1 / W, 1 / H) }, uBl: { value: new THREE.Vector2(...L.bloom) }, uInk: { value: L.ink || 0 }, ...Object.fromEntries(soft.map((s, i) => ['b' + i, { value: s.texture }])) }, fragmentShader: COMMON + L.glsl + `uniform sampler2D t0,t2,b0,b1,b2,b3,b4;uniform vec2 uPx,uBl;uniform float uInk;
float ink(vec2 u,float w){vec4 c=texture2D(t2,u);float e=0.;for(int i=0;i<4;i++){vec2 o=(i<1?vec2(1.,0.):i<2?vec2(0.,1.):i<3?vec2(.7,.7):vec2(.7,-.7))*uPx*w;vec4 a=texture2D(t2,u+o),b=texture2D(t2,u-o);float lim=.0015+c.a*.06;e=max(e,step(lim,abs(a.a+b.a-2.*c.a)));if(c.a<.05)e=max(e,step(.62,length(a.rgb-b.rgb)));}return e;}
void main(){vec2 u=gl_FragCoord.xy*uPx;vec3 c=vec3(0.);for(int i=0;i<4;i++){vec2 o=vec2(mod(float(i),2.)-.5,float(i/2)-.5)*.5*uPx;vec3 q=texture2D(t0,u+o).rgb;if(uInk>.5)q=mix(q,vec3(.015,.02,.05),ink(u+o,1.1)*.92);c+=min(q,vec3(3.));}c/=4.;
vec3 g=(texture2D(b0,u).rgb*.5+texture2D(b1,u).rgb*.45)*uBl.x+(texture2D(b2,u).rgb*.5+texture2D(b3,u).rgb*.5+texture2D(b4,u).rgb*.5)*uBl.y;gl_FragColor=vec4(post(u,c,g),1.);}` });
  pass(end, null); return gl.domElement.toDataURL('image/png');
}
const SHOTS = {
  pipe: { s: 11300, a: 24, sway: 16, ahead: 13, ra: -20, rsway: -14, lean: [16, -14], back: 11.5, high: 4.6, look: 3.4, fov: 72, side: 0, t: 0 },
  tunnel: { s: 10050, a: 62, sway: -26, ahead: 12, ra: 178, rsway: 20, lean: [-10, 10], back: 12, high: 6.2, look: 5.6, fov: 84, turn: -40, t: 2 },
};
