// The four looks: what the city is made of, and how light, paper, film, sky or wool are drawn.
const pickc=(a,x)=>a[Math.floor(x*a.length)%a.length],mixc=(a,b,t)=>a.map((v,i)=>v+(b[i]-v)*t),pal=(...a)=>a.map(hex);
const COMMON=`
precision highp float;precision highp int;
#define sat(x) clamp(x,0.,1.)
float h1(float n){return fract(sin(n)*43758.5453);}
float h2(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float ns(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float a=.5,s=0.;for(int i=0;i<5;i++){s+=a*ns(p);p=p*2.03+17.1;a*=.5;}return s;}
mat2 rot(float a){float c=cos(a),s=sin(a);return mat2(c,-s,s,c);}
float lum(vec3 c){return dot(c,vec3(.3,.59,.11));}
float bx(vec2 p,vec2 b){vec2 d=abs(p)-b;return length(max(d,0.))+min(max(d.x,d.y),0.);}
#define PI 3.14159265
`;
const FACADE=`
struct S{vec3 w,n,v,c,r;vec2 u;vec4 info;float tag,dist,sh,kind;};
struct F{vec2 cell,f,sz;float win,lit,h,rim;};
// a grid of windows; u in metres along the wall and up it
F facade(vec2 u,vec2 sz,vec2 lo,vec2 hi,float seed){F o;vec2 q=u/sz;o.cell=floor(q);o.f=fract(q);o.sz=sz;vec2 aa=max(fwidth(q)*.7,.002);vec2 a=smoothstep(lo-aa,lo+aa,o.f)*(1.-smoothstep(hi-aa,hi+aa,o.f));o.win=a.x*a.y;o.h=h2(o.cell+seed*7.7);o.lit=step(.62,h2(o.cell*1.7+seed));vec2 r=.10/sz;vec2 b=smoothstep(lo-r-aa,lo-r+aa,o.f)*(1.-smoothstep(hi+r-aa,hi+r+aa,o.f));o.rim=b.x*b.y-o.win;return o;}
float up(vec2 fw){return max(fw.x,fw.y);}
`;
const KNIT=`
// stocking stitch: two rows of slanted loops make each V. x = height, yz = slope
float loop1(vec2 p){float b=9.;for(int s=0;s<2;s++)for(int k=-1;k<2;k++){vec2 a=vec2(.5,.0+float(k)),c=vec2(s==0?.10:.90,.80+float(k)),d=c-a,q=p-a;float t=sat(dot(q,d)/dot(d,d));b=min(b,length((q-d*t)*vec2(1.,.8)));}return sqrt(max(0.,1.-b*b/(.27*.27)));}
vec3 knit(vec2 p){vec2 f=fract(p);f.x=fract(p.x);float e=.04,h=loop1(f);return vec3(h,(loop1(f+vec2(e,0))-h)/e,(loop1(f+vec2(0,e))-h)/e);}
`;
const LOOKS={
comic:{name:'Comic book',by:'Printed ink and dots, a low sun, and the fighters move on twos like a drawn film.',names:['Kite','Brick'],
  words:{hit:['KRAK!','WHAM!','THOK!'],yank:['YOINK!'],read:['WHIFF!'],fall:['SPLAT!'],snap:['TWANG!']},fps:14,sun:[.52,.80,.34],line:['#f4f1e4','#ffd21f'],ink:1,
  city:{low:58,high:116,kinds:3,back:[70,190],lamp:'street_lamp_modern',tree:1,
    pal:pal('#f2c14e','#ee6c4d','#f3e3c3','#3aaea3','#e2506d','#3d6fc4','#f08a4b','#8ad0c0'),wall(l){return pickc(this.pal,l.seed)},trim(l,c){return mixc(c,[255,246,220],.55)},
    steps:l=>l.set<.4&&l.h>70?[[0,l.h*.72],[4,l.h]]:[[0,l.h]],
    ledge(b,l,q,t,i){b(q[0]-.9,24,q[1]-1.6,q[1]+.7,l.z0+q[0]*.6-.3,l.z1-q[0]*.6+.3,t,i,1);if(!q[0]){b(-.45,3,7.4,8.4,l.z0,l.z1,t,i,1);b(-.3,3,q[1]-11,q[1]-10.3,l.z0,l.z1,t,i,1)}},
    dress({l,f,s,bx,st,r,quad}){if(l.r<.5){const z=l.z0+2+r()*3,y=16+r()*14,h=12+r()*9,c=pickc(pal('#e2203f','#ffd21f','#1c3f9e','#14b0a6'),r());bx(-2.6,-.5,y,y+h,z,z+.7,c,[6,r()*9,0,0],1);bx(-.6,0,y+1,y+1.3,z+.2,z+.5,[40,30,50],st,1);bx(-.6,0,y+h-1.3,y+h-1,z+.2,z+.5,[40,30,50],st,1)}
      for(let z=l.z0+1.2;z<l.z1-5;z+=6.6){const c=pickc(pal('#e2203f','#1c3f9e','#14b0a6','#ffd21f'),r()),y=4.6,a=f,b=f-s*2.2,q=[[a,y,z],[a,y,z+5],[b,y-1.3,z+5],[b,y-1.3,z]];quad(...(s>0?q.reverse():q),[-s*.5,.86,0],c,[[0,0],[5,0],[5,2],[0,2]],[6,.5,3,0])}},
    roof(p,l,x,y,z,s,r){const k=r();if(k<.55)p.push(['street_water_tower',x+s*1,y,z+(r()-.5)*8,r()*6,1.25]);else if(k<.7)p.push(['construction_crane',x+s*6,y,z,s>0?1.2:-1.4,1.3]);p.push(['street_ac_unit',x-s*2.5,y,z+4,s*1.57,2.2])},
    back2(p,x,h,z,r){if(r()<.4)p.push(['street_water_tower',x,h,z,r()*6,1.6])},
    street(p,Z,r,n){if(((n%5)+5)%5===2)p.push(['aircraft_blimp',r()<.5?26:-30,96+r()*20,Z+30,2.4,2.4])}},
  cars:['car_taxi','car_sedan','bus_city','car_suv','truck_van','car_taxi'],
  sky:`vec3 sky(vec3 d){float y=d.y;vec3 c=mix(vec3(1.,.50,.33),vec3(1.,.83,.36),smoothstep(-.02,.2,y));c=mix(c,vec3(.55,.83,.72),smoothstep(.2,.5,y));c=mix(c,vec3(.13,.55,.72),smoothstep(.42,.95,y));
    vec3 s=normalize(vec3(.27,.17,1.));float a=acos(clamp(dot(d,s),-1.,1.));c=mix(c,vec3(1.,.93,.62),(1.-smoothstep(.2,.205,a))*.55);c=mix(c,vec3(1.,.98,.86),1.-smoothstep(.125,.128,a));
    vec2 p=vec2(atan(d.x,d.z)*2.2,y*5.2);for(int i=0;i<3;i++){float k=float(i),b=.55+k*.95;vec2 q=p*vec2(1.,1.)+vec2(k*7.3,0.);float base=(q.y-b);float w=ns(vec2(q.x*1.1,k*9.))*1.-.42;float puff=0.;for(int j=0;j<3;j++){float f=2.2+float(j)*2.3;vec2 g=vec2(q.x*f,0.);float id=floor(g.x);puff=max(puff,(sqrt(max(0.,.30-pow(fract(g.x)-.5,2.)))*1.9)*(w*.9)*(1.-float(j)*.2)*(.7+.5*h1(id+k*31.+float(j)*7.)));}
      float m=step(0.,base)*step(base,puff);vec3 cc=mix(vec3(1.,.95,.80),vec3(1.,.70,.52),step(base,puff*.42));c=mix(c,cc,m);float ln=1.-smoothstep(.0,.035,abs(base-puff));c=mix(c,vec3(.16,.09,.22),ln*step(.02,puff)*step(0.,base));c=mix(c,vec3(.16,.09,.22),(1.-smoothstep(.0,.02,abs(base)))*step(.02,puff));}
    return c;}`,
  shade:`
  vec3 dots(vec3 a,vec3 b,float t){vec2 p=rot(.6)*gl_FragCoord.xy/uDot;float d=length(fract(p)-.5);float w=.9/uDot;return mix(a,b,smoothstep(-w,w,sqrt(sat(t))*.74-d));}
  vec4 shade(S s){vec3 c=s.c;float id=.1+.8*h1(s.info.y+s.kind*3.1);float l=dot(s.n,uSun),lit=s.sh*step(.02,l);float glow=0.;
    if(s.kind==1.){vec2 sz=s.info.z<.5?vec2(3.1,3.9):s.info.z<1.5?vec2(4.6,3.7):vec2(2.3,4.4);vec2 lo=s.info.z<.5?vec2(.26,.2):s.info.z<1.5?vec2(.08,.30):vec2(.2,.12),hi=s.info.z<.5?vec2(.74,.78):s.info.z<1.5?vec2(.92,.80):vec2(.8,.9);
      F f=facade(s.u+vec2(.4,.0),sz,lo,hi,s.info.y);float top=smoothstep(hi.y-.16,hi.y-.15,f.f.y);vec3 g=mix(vec3(.13,.17,.46),vec3(.22,.38,.70),step(.5,fract((f.f.x+f.f.y*.7)*1.1+f.h)));if(lit>.5)g=mix(g,vec3(1.,.90,.62),step(.45,f.h)*step(.35,fract((f.f.x*.8+f.f.y)*.9+f.h*3.)));else if(f.lit>.5){g=vec3(1.,.82,.32);glow=f.win;}
      if(s.u.y<7.4&&s.w.y<8.){vec2 q=fract(s.u/vec2(6.6,7.4));f.win=step(.06,q.x)*step(q.x,.94)*step(.04,q.y)*step(q.y,.62);g=mix(vec3(.16,.2,.5),vec3(1.,.86,.45),step(.5,fract(q.x*1.7+q.y+f.h)));}
      vec3 brick=c*mix(1.,.9,step(.5,h2(floor(s.u/vec2(1.1,.42)+vec2(.5*mod(floor(s.u.y/.42),2.),0.))))*step(s.dist,70.));c=mix(brick,g*mix(1.,.55,top),f.win);if(s.dist<125.)id=fract(id+f.win*(.2+.5*f.h));}
    else if(s.kind==2.){float x=abs(s.w.x),z=mod(s.w.z,82.);bool cross_=z>64.;c=x<11.||cross_?vec3(.42,.40,.62):vec3(.95,.86,.70);id=x<11.||cross_?.2:.5;if(!cross_&&x<.3||(!cross_&&abs(x-5.4)<.16&&fract(s.w.z/6.)<.5))c=vec3(1.,.95,.8);if((z>60.&&z<63.5||z>64.5+16.&&z<82.)&&x<10.6&&fract(s.w.x/1.5)<.55)c=vec3(1.,.95,.8);}
    else if(s.kind==3.){if(s.tag>.5)return vec4(c,.97);id=.05+.05*uWho+fract(lum(s.c)*7.7+.13)*.8;}
    else if(s.kind==4.)return vec4(c,.93);
    else if(s.kind==6.){if(s.info.z>2.5)c=mix(c,vec3(1.,.96,.84),step(.5,fract(s.u.x)));else{vec2 q=s.u;float k=step(length(fract(vec2(q.x/2.1,q.y/2.6))-.5),.28);c=mix(c,vec3(1.,.96,.84),k);}}
    else if(s.kind==7.)return vec4(c,.99);
    float shade=1.-lit;vec3 dark=s.kind==3.?c*vec3(.72,.60,.90)+vec3(.05,.03,.07):mix(c*vec3(.60,.50,.88)+vec3(.04,.02,.09),c,glow);
    float tone=shade;if(s.kind==3.||s.kind==0.){float r=l*.5+.5;tone=s.sh>.5?smoothstep(.72,.42,r):1.;}
    else if(s.kind==1.)tone=max(shade,(1.-smoothstep(0.,16.,s.w.y))*.25);
    float half_=s.kind==1.&&shade>.5?.70+.3*smoothstep(46.,4.,s.w.y):tone;c=half_>.985?dark:dots(c,dark,half_);
    if(s.kind==3.){float rim=pow(1.-sat(dot(s.n,s.v)),3.);c=mix(c,vec3(1.,.95,.7),step(.42,rim)*step(0.,dot(s.n,normalize(vec3(uSun.x,.6,uSun.z)))));if(uFlash>.01)c=mix(c,vec3(1.),step(.5,uFlash));}
    float fog=1.-exp(-max(0.,s.dist-50.)/330.);vec3 fc=mix(vec3(1.,.58,.40),vec3(1.,.83,.45),sat(s.w.y/90.));c=dots(mix(c,fc,fog*.85),fc,fog*.55);return vec4(c,id);}`,
  post:`vec4 post(vec2 uv){vec2 px=1./uRes;float z=dep(uv);vec3 c=scene(uv);
    float e=sat((z-25.)/160.);vec2 off=px*(1.2+2.*e+uFast*2.5)*uPx;c.r=mix(c.r,scene(uv+off).r,.85);c.b=mix(c.b,scene(uv-off*.7).b,.7);
    float t=uPx*mix(1.55,.75,sat(z/120.));float k=edge(uv,t,.055,.55,.09);float far=1.-smoothstep(140.,330.,z);c=mix(c,vec3(.10,.05,.16),sat(k)*max(far,.0));float ho=halo(uv,5.5*uPx);c=mix(c,vec3(1.,.97,.86),step(.7,ho)*(1.-smoothstep(30.,60.,uFocus)));
    vec2 q=uv-.5;q.x*=uRes.x/uRes.y;float a=atan(q.y,q.x),r=length(q);float ray=step(.88,h1(floor(a*46.)+floor(uTime*12.)*3.))*smoothstep(.60+.25*h1(floor(a*46.)*1.7),1.0,r+uFast*.12);c=mix(c,vec3(1.,.97,.86),ray*uFast*.85);
    float g=ns(gl_FragCoord.xy*.7/uPx)*.05+ns(gl_FragCoord.xy*.09/uPx)*.035;c=c*(.97+g*.6)+vec3(.012,.008,-.01);if(uHit>.0){float s=step(.5,uHit);c=mix(c,mix(vec3(1.,.96,.82),vec3(.10,.05,.16),step(.45,lum(c))),s*.92);}return vec4(c,1.);}`},

noir:{name:'Film noir, 1933',by:'Black and white, rain and searchlights. The only colour in town is what the two of them wear.',names:['The Gumshoe','The Magpie'],
  words:{hit:['POW'],yank:['GOTCHA'],read:['MISSED ME'],fall:['CURTAINS'],snap:['SNAP']},fps:0,sun:[-.55,.62,-.56],line:['#5fa0ff','#ff4a4a'],ink:0,
  city:{low:62,high:150,kinds:2,back:[90,260],lamp:'street_lamp_classic',tree:0,pal:pal('#6a6a6c','#8a898a','#565659','#a09e9c'),wall(l){return pickc(this.pal,l.seed)},trim(l,c){return mixc(c,[205,203,198],.5)},
    steps:l=>l.h>78?[[0,l.h*.55],[2.6,l.h*.78],[5.4,l.h*.93],[8,l.h]]:[[0,l.h*.8],[3,l.h]],
    ledge(b,l,q,t,i){const a=l.z0+q[0]*.6,z=l.z1-q[0]*.6,n=Math.max(2,Math.round((z-a)/4.2)),y0=q[0]?q[1]*.6:9;b(q[0]-.35,24-q[0],q[1]-.9,q[1]+.6,a-.2,z+.2,t,i,1);for(let k=0;k<=n;k++){const c=a+(z-a)*k/n;b(q[0]-.75,q[0]+.2,y0,q[1]+(k%2?1.6:2.8),Math.max(a,c-.45),Math.min(z,c+.45),t,i,1)}if(!q[0])b(-.9,2,7.6,9,l.z0,l.z1,t,i,1)},
    dress({l,bx,tr,st,r,top}){const m=(l.z0+l.z1)/2;if(l.h>95){bx(top[0]+6,top[0]+8,l.h,l.h+16+r()*14,m-1,m+1,tr,st);bx(top[0]+4.5,top[0]+9.5,l.h,l.h+6,m-2.5,m+2.5,tr,st)}
      if(l.r<.6){const z=l.z0+3+r()*4,y=14+r()*10,h=12+r()*12;bx(-2.5,-.8,y,y+h,z,z+.5,[235,232,224],[6,l.seed*9,1,0],1)}if(l.r>.55)bx(-3.6,0,5.2,6.1,m-4.5,m+4.5,[235,232,224],[6,2,2,0],1)},
    roof(p,l,x,y,z,s,r){if(l.h<80)p.push(['street_water_tower',x+s*2,y,z,r()*6,1.3])},back2:null,street(p,Z,r,n){if(((n%6)+6)%6===3)p.push(['aircraft_blimp',-24,104,Z+40,2.7,4])}},
  cars:['racer_hotrod','car_sedan','racer_hotrod','car_sedan'],
  sky:`vec3 sky(vec3 d){float y=max(d.y,-.05);float v=mix(.52,.10,pow(sat(y*1.35),.55));vec2 p=d.xz/(y+.22);float c=fbm(p*1.3+3.);v+=(c-.42)*.36*smoothstep(-.02,.25,y);
    vec3 m=normalize(vec3(-.42,.40,.8));float a=acos(clamp(dot(d,m),-1.,1.));v+=.42*exp(-a*7.)+.18*exp(-a*2.2);v=mix(v,.93-.12*fbm(d.xy*22.),1.-smoothstep(.062,.066,a));v=mix(v,v*.55,(1.-smoothstep(.0,.08,a))*smoothstep(.5,.62,fbm(p*3.)));return vec3(v);}`,
  shade:`
  float glowWin(vec2 u,float seed){vec2 q=u/vec2(2.1,3.9);vec2 c=floor(q),f=fract(q);return step(.68,h2(c*1.7+seed))*step(.24,f.x)*step(f.x,.76)*step(.2,f.y)*step(f.y,.8)*(.45+.55*h2(c+3.1));}
  vec4 shade(S s){float v=lum(s.c);float id=.1+.7*h1(s.info.y+s.kind);float l=sat(dot(s.n,uSun))*s.sh;vec3 col=vec3(0.);float keep=0.;float street=exp(-s.w.y/13.);
    float li;
    if(s.kind==1.){F f=facade(s.u,vec2(2.1,3.9),vec2(.24,.2),vec2(.76,.8),s.info.y);float g=.05+.14*pow(1.-abs(dot(s.v,s.n)),3.);float lamp=f.lit*step(.18,f.h)*(.42+.58*f.h);float blind=mix(1.,.72+.28*step(.4,fract(f.f.y*9.)),step(f.h,.55)*step(s.dist,60.));g+=lamp*blind*(1.-.35*smoothstep(.2,.8,abs(f.f.x-.5)*2.));
      li=v*(.50+l*1.05+street*.40);li*=.86+.2*fbm(s.u*vec2(.7,.16));li=mix(li,g,f.win);if(s.u.y<7.6&&s.w.y<8.){vec2 q=fract(s.u/vec2(7.,7.6));li=mix(li,.80-.35*abs(q.x-.5),step(.08,q.x)*step(q.x,.92)*step(.05,q.y)*step(q.y,.55)*step(.35,h2(floor(s.u/vec2(7.,99.))+s.info.y)));}}
    else if(s.kind==2.){vec3 r=reflect(-s.v,normalize(vec3((ns(s.w.xz*3.)-.5)*.10,1.,(ns(s.w.xz*3.+9.)-.5)*.34)));float x=abs(s.w.x);li=x<11.?.045:.13;float side=sign(r.x),t=(side*15.-s.w.x)/(abs(r.x)<.001?.001*side:r.x);vec3 h=s.w+r*t;float n=floor(h.z/21.);float w=0.;for(int i=-1;i<2;i++)w+=glowWin(vec2(h.z,max(h.y+float(i)*1.6,0.)),h1(n+side*7.)*99.)/3.;w+=.7*step(h.y,4.5)*step(.3,h1(n*3.+side));li+=w*.62*exp(-t*.006)*(x<11.?1.:.55);li+=.22*pow(sat(r.y),2.)*.5;if(x<11.&&(abs(x-.0)<.12&&fract(s.w.z/8.)<.5))li+=.25;float rip=h2(floor(s.w.xz*2.2)+floor(uTime*9.));li+=step(.975,rip)*.25*step(s.dist,60.);}
    else if(s.kind==3.){float r=pow(1.-sat(dot(s.n,s.v)),2.6)*(length(s.r)>3.?.2:1.);li=pow(v,1.25)*(.50+l*.75+.30*sat(s.n.y))+r*(.20+.22*sat(s.n.y+.2));if(s.tag>.5&&s.tag<1.5)li=1.;id=.9;if(s.tag>1.5){vec3 b=uWho<.5?vec3(.16,.42,1.):vec3(.93,.07,.13);return vec4(b*(.62+l*.6+.3*sat(s.n.y)+r*.15),.98);}if(uFlash>.01)li=mix(li,1.,uFlash);}
    else if(s.kind==4.){return vec4(s.c*1.1,.98);}
    else if(s.kind==6.){if(s.info.z>1.5)li=.95-.5*step(.5,fract(s.u.x*1.2))*step(.0,s.u.y);else{vec2 q=vec2(s.u.x,s.u.y);float b=max(step(abs(abs(q.x-.85)-.62),.07),0.);float n=step(length(vec2(q.x-.85,(fract(q.y/2.2)-.5)*2.2))-.42,0.);li=.06+max(b,n)*(.95);}}
    else if(s.kind==7.)return vec4(s.c,.98);
    else{li=v*(.25+l*.95+street*.45)+.10*pow(1.-sat(dot(s.n,s.v)),3.);if(s.tag>.5)li=1.;}
    float fog=1.-exp(-s.dist/170.);float fv=mix(.54,.24,sat(s.w.y/120.));fv+=.16*exp(-abs(s.w.y-6.)/14.);li=mix(li,fv,fog*fog*.96);return vec4(vec3(li),id);}`,
  post:`float beam(vec3 d,float az,float w){float a=atan(d.x,d.z)-az;float c=a*cos(d.y*2.)-(d.y)*w;return exp(-abs(c)*(26.-d.y*14.))*smoothstep(-.02,.1,d.y)*smoothstep(1.1,.2,d.y);}
   vec4 post(vec2 uv){vec2 j=vec2(ns(vec2(uTime*7.,1.))-.5,ns(vec2(uTime*7.,5.))-.5)*.0016;uv+=j;vec2 px=uPx/uRes;float z=dep(uv);vec3 c=scene(uv);vec3 d=ray(uv);
    if(z>900.){float b=beam(d,.55,.7*sin(uTime*.23)+.1)+beam(d,-.5,.7*sin(uTime*.19+2.)-.1)+beam(d,.1,.9*sin(uTime*.15+4.));c+=b*.34;}
    vec3 g=vec3(0.);for(int i=0;i<12;i++){float a=float(i)*2.4,r=2.+float(i)*2.4;vec3 q=scene(uv+vec2(cos(a),sin(a))*r*px);g+=max(q-.55,0.);}c+=g*.13;
    {float ho=halo(uv,3.2*uPx);c=mix(c,vec3(.92),ho*.75);float h2_=halo(uv,16.*uPx);c+=h2_*.05;}float id=texture(tD,uv).a;float sa=max(c.r,max(c.g,c.b))-min(c.r,min(c.g,c.b));
    vec2 q=uv*vec2(uRes.x/uRes.y,1.);for(int i=0;i<3;i++){float k=float(i),s=16.+k*13.;vec2 r=rot(.09+uTilt*.2)*q*vec2(s,s*.10);r.y+=uTime*(3.3-k*.5);r.x+=k*3.7;vec2 cc=floor(r),f=fract(r);float on=step(.72,h2(cc+k*9.));c+=on*(1.-smoothstep(.0,.05,abs(f.x-.3-.4*h2(cc+1.))))*smoothstep(0.,.35,f.y)*smoothstep(1.,.65,f.y)*(.15-.03*k);}
    float L=lum(c);if(sa<.12){L=mix(L,smoothstep(.0,.95,L),.55)*1.05;c=vec3(L)*vec3(1.,.985,.95);}
    float gr=h2(gl_FragCoord.xy+floor(uTime*24.)*17.)-.5;c+=gr*.085*(1.-.5*L);vec2 v=uv-.5;c*=1.-dot(v,v)*1.15;c*=.97+.03*h1(floor(uTime*18.));float sx=h1(floor(uTime*6.));c+=.10*(1.-smoothstep(0.,1.2,abs(uv.x-sx)*uRes.x/uPx))*step(.72,h1(floor(uTime*6.)+4.));
    if(uHit>0.)c=mix(c,vec3(1.)-c,step(.6,uHit));return vec4(c,1.);}`},

summer:{name:'Summer anime',by:'High noon, huge clouds, washing on the balconies and the whole sky in the windows.',names:['Aoi','Ren'],
  words:{hit:['BAM!'],yank:['GOT YOU!'],read:['TOO SLOW!'],fall:['…!'],snap:['SNAP!']},fps:0,sun:[.50,.74,-.45],line:['#ffffff','#ffd9a0'],ink:.5,
  city:{low:50,high:104,kinds:3,back:[60,170],lamp:'street_lamp_modern',tree:1,pal:pal('#f6f1e6','#e9dfcf','#f3e3d3','#dfe6e6','#e7cfbd','#cfdcdc','#f1ead2','#d9b7a0'),wall(l){return l.kind===2?[150,196,214]:pickc(this.pal,l.seed)},trim(l,c){return l.kind===2?[236,242,244]:mixc(c,[255,255,255],.5)},
    steps:l=>l.set<.35?[[0,l.h*.8],[5,l.h]]:[[0,l.h]],
    ledge(b,l,q,t,i){b(q[0]-.35,24,q[1]-.5,q[1]+1.1,l.z0+q[0]*.6-.1,l.z1-q[0]*.6+.1,t,i,1);if(!q[0])b(-1.6,2,5.2,5.8,l.z0,l.z1,t,i,1)},
    dress({l,f,s,bx,tr,st,r,top}){const H=l.set<.35?l.h*.8:l.h;if(l.kind===0){const n=Math.max(1,Math.floor((l.z1-l.z0)/8)),w=(l.z1-l.z0)/n;for(let k=0;k<n;k++){const a=l.z0+k*w+1.1,b=a+w-2.4;for(let y=8;y<H-3;y+=3.6){bx(-1.35,0,y-.2,y,a,b,tr,st,1);bx(-1.35,-1.25,y,y+1,a,b,mixc(tr,[190,205,210],.4),st);const q=r();if(q<.30){let z=a+.4;while(z<b-1){const ww=.5+r()*.6;bx(-1.42,-1.36,y+1.15-(.5+r()*.6),y+1.25,z,z+ww,pickc(pal('#ffffff','#6fb7ee','#ff8d7a','#ffe08a','#ffffff','#a8d8c0'),r()),st);z+=ww+.15}}else if(q<.45)bx(-1,-.4,y,y+.8,b-1.3,b-.3,[235,235,230],st);else if(q<.62)bx(-1.6,-1.3,y+.7,y+1.35,a+.5,a+1.7+r()*2,[88,158,82],st)}}}
      else if(l.kind===1)for(let y=9;y<H-3;y+=3.6)bx(-.35,0,y-.5,y,l.z0+.4,l.z1-.4,tr,st,1);
      if(l.r<.66){const z=l.z0+1.5+r()*2,y=12+r()*12,h=9+r()*12;bx(-2.7,-.5-(l.kind?0:1),y,y+h,z,z+.6,pickc(pal('#e8322b','#ffffff','#2f7bf0','#ffb52e','#18a58c'),r()),[6,r()*9,1,0],1)}},
    roof(p,l,x,y,z,s,r){for(let k=0;k<3;k++)p.push(['tree',x-s*(2-r()*2),y-1.2,z-7+k*6+r()*2,r()*6,.55+r()*.35]);p.push(['street_ac_unit',x+s*2,y,z+5,s*1.57,2]);if(r()<.4)p.push(['street_water_tower',x+s*3,y,z,r()*6,1])},back2:null,street(p,Z,r,n){if(((n%5)+5)%5===2)p.push(['aircraft_balloon',30,92+r()*20,Z+50,0,2.6]);if(((n%5)+5)%5===4)p.push(['aircraft_balloon',-34,110,Z+20,1,2.2])}},
  cars:['car_sedan_white','car_taxi','car_sedan','bus_city','truck_van'],
  sky:`float puff(vec2 p,float k){float s=0.,a=1.;for(int i=0;i<4;i++){vec2 g=floor(p),f=fract(p);float m=1.;for(int y=-1;y<2;y++)for(int x=-1;x<2;x++){vec2 o=vec2(float(x),float(y));vec2 r=o+vec2(h2(g+o+k),h2(g+o+k+7.))-f;m=min(m,dot(r,r));}s+=a*(1.-sqrt(m));p=p*2.07+3.3;a*=.48;}return s/1.9;}
   vec3 sky(vec3 d){float y=d.y;vec3 c=mix(vec3(.72,.90,.97),vec3(.30,.66,.95),smoothstep(-.02,.32,y));c=mix(c,vec3(.07,.33,.80),smoothstep(.22,.95,y));float az=atan(d.x,d.z);
    for(int i=0;i<3;i++){float k=float(i);vec2 p=vec2(az*(1.55-.25*k)+k*3.7,y*(1.75-.2*k));float hgt=.16+(.62-.12*k)*pow(ns(vec2(p.x*1.05+k*4.,k*5.)),1.7);float top=hgt*(1.+.0*k)-p.y+.04;float n=puff(p*vec2(4.6,5.6)+k*9.,k*13.);float den=top*2.6+(n-.52)*.95;float m=smoothstep(.0,.035,den);
      vec2 e=vec2(.055,.07);float n2=puff((p+e)*vec2(4.6,5.6)+k*9.,k*13.);float li=sat(.55+(n-n2)*2.6+ (p.y/hgt-.45)*.55);vec3 cl=mix(vec3(.60,.74,.90),vec3(1.,.995,.97),smoothstep(.25,.72,li));cl=mix(cl,vec3(.80,.90,.97),(1.-smoothstep(.0,.16,y))*.75);cl=mix(cl,vec3(1.),(1.-smoothstep(.0,.10,den))*.35);c=mix(c,cl,m*step(-.05,y));}
    float w=fbm(vec2(az*2.,y*9.)*1.5+20.);c=mix(c,vec3(1.),smoothstep(.55,.8,w)*.35*smoothstep(.45,.8,y));return c;}`,
  shade:`
  vec4 shade(S s){vec3 c=s.c;float id=.1+.7*h1(s.info.y+s.kind);float l=dot(s.n,uSun),lit=s.sh*smoothstep(-.02,.10,l);vec3 R=reflect(-s.v,s.n);float amb=.5+.5*s.n.y;
    vec3 cool=vec3(.56,.68,.93),warm=vec3(1.05,1.02,.95);float paint=.95+.10*fbm(s.kind==1.?s.u*vec2(.9,.25)+s.info.y:s.w.xz*.4);
    if(s.kind==1.){bool g=s.info.z>1.5;vec2 sz=g?vec2(2.4,3.6):s.info.z<.5?vec2(4.,3.6):vec2(2.7,3.6);vec2 lo=g?vec2(.03,.10):s.info.z<.5?vec2(.12,.02):vec2(.14,.26),hi=g?vec2(.97,.98):s.info.z<.5?vec2(.88,.68):vec2(.86,.84);F f=facade(s.u+vec2(0.,g?0.:.2*0.),sz,lo,hi,s.info.y);
      vec3 rr=R;rr.x+=(f.h-.5)*.05;rr.y=abs(rr.y)*.9+.05;vec3 k=skyT(normalize(rr));float fr=.42+.5*pow(1.-sat(dot(s.n,s.v)),2.);vec3 win=mix(vec3(.10,.25,.40),k,g?max(.62,fr):fr);if(!g&&f.h<.35)win=mix(win,vec3(.96,.94,.88),.6*step(.5+.3*f.h,f.f.x));if(lit>.3)win+=.05;float sh=smoothstep(hi.y-.10,hi.y-.08,f.f.y);win*=1.-.35*sh;
      vec3 w=c*paint;w*=1.-.06*step(.97,fract(s.u.y/3.6));w=w*mix(cool,warm,lit)*mix(.92+.14*amb,1.,lit);w+=vec3(.10,.09,.05)*(1.-lit)*exp(-s.w.y/22.);w*=1.-.25*f.rim*step(s.dist,120.);c=mix(w,win,f.win);if(s.dist<70.)id=fract(id+f.win*.2);
      if(s.u.y<5.2&&s.w.y<5.6){vec2 q=fract(s.u/vec2(6.,5.2));c=mix(c,mix(vec3(.2,.34,.46),vec3(1.,.93,.75),step(.45,h2(floor(s.u/vec2(6.,99.))+s.info.y))),step(.06,q.x)*step(q.x,.94)*step(q.y,.72));}}
    else{if(s.kind==2.){float x=abs(s.w.x),z=mod(s.w.z,82.);bool cr=z>64.;c=x<11.||cr?vec3(.50,.55,.62):vec3(.86,.84,.79);c*=.96+.08*ns(s.w.xz*.8);if(!cr&&(abs(x-.35)<.09||(abs(x-5.4)<.12&&fract(s.w.z/7.)<.5)))c=vec3(.96);if((z>60.&&z<63.5||z>80.5)&&x<10.6&&fract(s.w.x/1.5)<.55)c=vec3(.96);}
      if(s.kind==4.)return vec4(c,.93);if(s.kind==7.)return vec4(c,.99);
      if(s.kind==6.&&s.info.y>.0){vec2 q=s.u;float a=step(.5,fract(q.y/2.2))*step(abs(fract(q.x/2.2)-.5),.34)*step(.18,fract(q.y/1.1));vec3 on=lum(c)>.8?vec3(.85,.2,.18):vec3(1.);c=mix(c,on,a*.95);}
      float cel=s.kind==3.?smoothstep(.02,.07,l)*s.sh:lit;if(s.kind==3.&&s.tag==1.)return vec4(vec3(1.),.95);c=c*mix(s.kind==3.?vec3(.74,.72,.94):cool,warm,cel)*(.94+.12*amb);
      if(s.kind==3.){float rim=pow(1.-sat(dot(s.n,s.v)),3.);c+=vec3(.5,.65,.8)*smoothstep(.3,.55,rim)*.55;id=.05+.05*uWho+fract(lum(s.c)*9.7+.13)*.8;if(uFlash>.01)c=mix(c,vec3(1.),uFlash*.8);}else if(s.kind==0.)c+=vec3(.05,.06,.07)*amb;}
    float fog=1.-exp(-max(0.,s.dist-30.)/430.);vec3 fc=mix(vec3(.70,.87,.97),vec3(.45,.74,.96),sat(s.w.y/160.));c=mix(c,fc,fog*.93);return vec4(c,id);}`,
  post:`vec4 post(vec2 uv){vec2 px=uPx/uRes;float z=dep(uv);vec3 c=scene(uv);float k=edge(uv,uPx*mix(1.3,.7,sat(z/60.)),.05,.75,.07);vec3 ink=c*c*vec3(.36,.30,.46);c=mix(c,ink,sat(k)*mix(.85,.22,sat((z-14.)/50.))*(1.-smoothstep(120.,260.,z)));
    c=mix(c,vec3(1.),step(.7,halo(uv,3.2*uPx))*.9);vec3 g=vec3(0.);for(int i=0;i<14;i++){float a=float(i)*2.4,r=3.+float(i)*3.2;vec3 q=scene(uv+vec2(cos(a),sin(a))*r*px);g+=max(q-.80,0.);}c+=g*.075*vec3(1.,.96,.88);
    vec4 sp=uSunP;vec2 as=vec2(uRes.x/uRes.y,1.);float sd=length((uv-vec2(.95,1.05))*as);c+=vec3(1.,.90,.70)*.26*exp(-sd*2.1);vec2 q=(uv-.5)*as;float a=atan(q.y,q.x),r=length(q);float ray=step(.86,h1(floor(a*60.)+floor(uTime*14.)))*smoothstep(.5,.95,r+.1*uFast);c=mix(c,vec3(1.),ray*uFast*.55);
    c=mix(vec3(lum(c)),c,1.12);c=c*1.03-.012;if(uHit>0.)c=mix(c,vec3(1.),uHit*.3);return vec4(c,1.);}`},

yarn:{name:'Knitted',by:'A city in wool, two dolls, and the line you hang from is a strand of yarn that comes undone.',names:['Bobble','Purl'],
  words:{hit:['boff!'],yank:['tug!'],read:['nope!'],fall:['flump!'],snap:['ping!']},fps:0,sun:[.52,.70,.18],line:['#3f86ea','#e8463b'],ink:0,thick:3,
  city:{low:56,high:100,kinds:3,back:[60,140],lamp:null,tree:2,pal:pal('#e2a33b','#3f8f8b','#c4566b','#efe2c6','#7f9c6a','#d9744a','#5f7fb8','#b98bb0'),wall(l){return pickc(this.pal,l.seed)},trim(l,c){return l.r<.5?[244,234,212]:mixc(c,[60,30,40],.35)},
    steps:l=>l.set<.45?[[0,l.h*.7],[4,l.h]]:[[0,l.h]],
    ledge(b,l,q,t,i){b(q[0]-.9,24,q[1]-2,q[1]+.8,l.z0+q[0]*.6-.3,l.z1-q[0]*.6+.3,t,i,1);if(!q[0])b(-.7,2,6.4,7.8,l.z0,l.z1,t,i,1)},
    dress({l,f,s,bx,tr,st,r,quad}){const Z=l.z0+4+r()*(l.z1-l.z0-9);if(l.r<.6)bx(-.5,0,l.h*.35,l.h*.35+16,Z,Z+5,pickc(pal('#f4ead4','#d8392f','#2f6fd0','#e2a33b'),r()),[6,r()*9,1,0],1)},
    roof(p,l,x,y,z,s,r){p.push(['tree',x-s*1,y-3,z+3,r()*6,1.2]);if(r()<.6)p.push(['street_water_tower',x+s*2,y,z-3,r()*6,1.3])},back2:null,
    street(p,Z,r,n){if(((n%3)+3)%3===1)p.push(['aircraft_balloon',r()<.5?25:-25,88+r()*16,Z+40,0,2.8]);if(((n%4)+4)%4===2)p.push(['aircraft_blimp',18,100,Z+66,2.7,2.2])},
    bunting:1},
  cars:['bus_city','car_taxi','car_sedan','car_suv'],
  sky:`vec3 sky(vec3 d){float y=d.y,az=atan(d.x,d.z);vec3 c=mix(vec3(.98,.87,.70),vec3(.62,.82,.86),smoothstep(-.02,.42,y));c=mix(c,vec3(.36,.62,.76),smoothstep(.35,1.,y));vec2 p=vec2(az*7.,y*8.);
    vec2 f=vec2(az*38.,y*44.);c*=.965+.05*step(.5,fract(f.x*.5+step(.5,fract(f.y))*.5));
    for(int i=0;i<9;i++){float k=float(i);vec2 q=vec2(az,y)-vec2(-1.25+k*.33+.1*sin(k*5.),.30+.26*fract(k*.618)+.04);q.x*=cos(y);float a=9.;for(int j=0;j<5;j++){float t=float(j)-2.;a=min(a,length((q-vec2(t*.036,.012*sin(t*1.7+k)+.008))/vec2(1.,.9))-(.034-.006*abs(t)));}float w=ns(q*170.)*.007;float m=1.-smoothstep(-.004,.004,a+w);vec3 cc=mix(vec3(.84,.82,.82),vec3(1.,.985,.95),smoothstep(-.03,.035,q.y));cc*=.94+.08*ns(q*90.);c*=1.-.14*(1.-smoothstep(-.01,.03,a+.012));c=mix(c,cc,m);float st=(1.-smoothstep(.0006,.0016,abs(q.x)))*step(.02,q.y);c=mix(c,vec3(.93,.88,.78),st*.8*(1.-m));}
    return c;}`,
  shade:KNIT+`
  vec4 shade(S s){vec3 c=s.c;float id=.1+.7*h1(s.info.y+s.kind);vec3 n=s.n;vec2 u;float sc=1.,know=1.,felt=0.;vec3 tx,ty;
    if(s.kind==1.||s.kind==5.||s.kind==6.){sc=.62;u=s.u/sc;tx=normalize(cross(vec3(0,1,.0001),n));ty=cross(n,tx);
      if(s.kind==1.){float row=floor(u.y),st=mod(floor(s.info.y),4.);float band=mod(row,26.);vec2 cc=floor(u);if(st<1.){if(band<3.)c=mix(c,vec3(.97,.92,.82),.9);}else if(st<2.){float m=abs(mod(cc.x,8.)-4.);if(band>=2.&&band<7.&&abs(m-(band-2.))<.5)c=vec3(.97,.92,.82);}else if(st<3.){if(mod(row,8.)<4.)c=mix(c,vec3(.97,.92,.82),.35);}else if(band<6.&&mod(cc.x+floor(band/1.),4.)<1.)c=vec3(.97,.92,.82);
        vec2 sz=vec2(6.2,6.2);vec2 q=s.u/sz;vec2 ce=floor(q);vec2 f=(fract(q)-.5)*sz;float h=h2(ce+s.info.y);float ty_=mod(floor(s.info.y*1.7),3.);float d=ty_<1.?length(f)-1.75:bx(f,vec2(1.35,1.75))-.25;float aa=fwidth(s.u.y)*.8+.02;float m=1.-smoothstep(-aa,aa,d);
        if(s.u.y>9.&&s.u.y<s.info.w-3.){vec3 g=h>.45?vec3(1.,.83,.45):vec3(.24,.33,.46);if(ty_<1.){g=mix(vec3(.96,.93,.86),vec3(.88,.30,.28),step(.5,h));float hole=min(length(abs(f)-.45)-.24,9.);g*=mix(1.,.35,1.-smoothstep(-aa,aa,hole));g*=1.-.22*(1.-smoothstep(.0,.12+aa,abs(length(f)-1.25)));}else{float cr=min(abs(f.x),abs(f.y+.1));g=mix(vec3(.98,.94,.86),g,smoothstep(.10,.10+aa*2.,cr));}
          float stitch=(1.-smoothstep(.05,.05+aa,abs(d+.28)))*step(.45,fract((abs(f.x)>abs(f.y)*.8?f.y:f.x)*1.6))*step(.5,ty_);c*=1.-.34*(1.-smoothstep(0.,.5,d));c=mix(c,mix(g,vec3(.35,.18,.2),stitch),m);know=1.-m;felt=m;if(s.dist<90.)id=fract(id+.3*m);}}
      if(s.kind==6.){vec2 q=s.u-vec2(2.5,8.);q.y=mod(s.u.y,5.)-2.5;float d=min(length(q-vec2(.75,.45)),length(q-vec2(-.75,.45)))-.85;d=min(d,abs(q.x)+abs(q.y+.35)-1.25);c=mix(c,vec3(.98,.93,.84),step(d,0.));}}
    else if(s.kind==2.){sc=.8;u=s.w.xz/sc;tx=vec3(1,0,0);ty=vec3(0,0,1);float x=abs(s.w.x),z=mod(s.w.z,82.);bool cr=z>64.;c=x<11.||cr?vec3(.40,.42,.50):vec3(.66,.74,.50);if(!cr&&x<.5&&fract(s.w.z/5.)<.55)c=vec3(.97,.92,.80);if((z>60.&&z<63.5||z>80.)&&x<10.6&&fract(s.w.x/1.6)<.5)c=vec3(.97,.92,.80);}
    else if(s.kind==3.||s.kind==8.){sc=s.kind==8.?1.:.034;if(s.kind==8.)u=s.u;else{vec3 a=abs(s.r);float an=atan(s.r.x-sign(s.r.x)*(s.tag==3.&&s.r.y<.68?.085:0.),s.r.z);if(s.tag==3.&&abs(s.r.x)>.19&&s.r.y>.8&&s.r.y<1.3){u=vec2(atan(s.r.z,s.r.y-1.16)*1.75,abs(s.r.x)/.034);}else u=vec2(an*(s.r.y>1.25?5.4:s.r.y<.6?2.4:4.6),s.r.y/.034);}
      vec3 p=vec3(1.,.0,.0);tx=normalize(cross(vec3(0,1,.001),n));ty=cross(n,tx);know=s.kind==8.||(s.tag>2.5&&s.tag<3.5)?1.:0.;if(s.tag>4.5){vec2 q=vec2(atan(s.r.x,s.r.z)*14.+sin(s.r.y*40.)*.6,s.r.y*26.);float w=ns(q*vec2(1.,.5))*.6+.4*ns(q*vec2(3.,1.));c*=.72+.5*w;n=normalize(n+(w-.5)*.9*tx);}id=.05+.05*uWho+fract(lum(s.c)*9.7+.13)*.7;}
    else if(s.kind==4.){float t=sin((s.u.x+s.u.y*3.2)*6.283);c*=.80+.24*t;n=normalize(n+.0);know=0.;}
    else if(s.kind==7.){return vec4(c,.99);}
    else{sc=.24;vec3 a=abs(n);u=(a.x>a.y&&a.x>a.z?s.r.zy:a.y>a.z?s.r.xz:s.r.xy)/sc;tx=normalize(cross(vec3(0,1,.001),n));ty=cross(n,tx);c=mix(c,vec3(lum(c)),.12)*.98+.03;}
    float fw=up(fwidth(u));float fine=know*(1.-smoothstep(.22,.62,fw));float ao=1.;if(fine>.01){vec3 k=knit(u);n=normalize(n-(k.y*tx+k.z*ty)*.16*fine);ao=mix(1.,.66+.44*k.x,fine);float fz=ns(u*vec2(9.,5.));ao*=1.+(fz-.5)*.12*fine;}else ao=mix(1.,.93,know);
    float l=dot(n,uSun);float dif=sat(l*.75+.25)*mix(.45,1.,s.sh);vec3 light=vec3(1.10,1.0,.86)*dif+vec3(.60,.62,.70)*(.55+.45*n.y)*.95;c=pow(c,vec3(1.25))*light*ao*(s.kind==3.||s.kind==8.?1.16:1.02);float rim=pow(1.-sat(dot(s.n,s.v)),2.2);c+=rim*(s.kind==3.||s.kind==0.?.22:.06)*(c*.6+.3);if(s.kind==3.&&s.tag==4.){vec3 h=normalize(uSun+s.v);c+=pow(sat(dot(s.n,h)),60.)*.8;}if(uFlash>.01&&s.kind==3.)c=mix(c,vec3(1.,.97,.9),uFlash*.7);
    float fog=1.-exp(-max(0.,s.dist-40.)/420.);c=mix(c,mix(vec3(.96,.84,.70),vec3(.70,.83,.84),sat(s.w.y/120.)),fog*.85);return vec4(c,id);}`,
  post:`vec4 post(vec2 uv){vec2 px=uPx/uRes;float z=dep(uv);float f=uFocus;float coc=sat(abs(z-f)/(z+2.)-.30)*1.5;if(z<f)coc*=1.3;vec3 c=vec3(0.);float w=0.;for(int i=0;i<30;i++){float a=float(i)*2.39996,r=sqrt(float(i)/30.);vec2 o=vec2(cos(a),sin(a))*r*11.*coc*px;float zz=dep(uv+o);float k=zz<z-2.&&coc>.05&&abs(zz-f)/(zz+2.)<.3?.05:1.;c+=scene(uv+o)*k;w+=k;}c/=w;
    float e=edge(uv,uPx*1.4,.05,9.,2.);c*=1.-.25*sat(e)*(1.-smoothstep(20.,60.,z));vec3 g=vec3(0.);for(int i=0;i<10;i++){float a=float(i)*2.4,r=5.+float(i)*4.;g+=max(scene(uv+vec2(cos(a),sin(a))*r*px)-.78,0.);}c+=g*.05*vec3(1.,.9,.75);
    vec2 v=uv-.5;c*=1.-dot(v,v)*.62;c=mix(vec3(lum(c)),c,1.10);c=c*1.06-.02;c+=(h2(gl_FragCoord.xy)-.5)*.018;if(uHit>0.)c=mix(c,vec3(1.,.95,.85),uHit*.35);return vec4(c,1.);}`}
};
