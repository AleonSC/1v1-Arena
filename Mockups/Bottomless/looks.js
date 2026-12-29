// The five looks. Each has: words, which walls it uses, its colours, and how it paints
//   wall(...)  the tube itself      slab(...)  the walls in the way
// Colours in the shaders are linear light.
const NOISE=`
float h1(float n){return fract(sin(n*127.1)*43758.5453);}
float h2(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){return vn(p)*.5+vn(p*2.03+7.)*.27+vn(p*4.1+3.)*.15+vn(p*8.3)*.08;}
float aa(float d,float w){return clamp(.5-d/w,0.,1.);}
float line(float x,float half_,float w){return aa(abs(x)-half_,w);}
float tri(float x){return abs(fract(x)-.5)*2.;}
`;
// what every look gets:
//   wall: p (x,y, depth in metres), th (angle), n (normal, inwards), v (to the eye), far (metres to the eye), W (size of a pixel), occ (0..1 dark next to a wall in the way)
//   slab: q (place on it), d (distance to its edge, <0 solid), n, front (1 on its face, 0 on the thickness of its edge), z (0 front .. 1 back), id, sh (shadow of the players)
const LOOKS={

opart:{name:'Op art',by:'Black and white patterns that seem to move. Two dummies wrapped in the only colour.',
  kinds:['fan','cross','iris','half','morph','doors'],thick:1.5,sheet:[1,1,1],
  fog:[.012,.012,.014],fogK:.0085,bloom:.12,grain:0,bits:'dots',
  wall:`
    float k=floor(p.z/130.),u=fract(p.z/130.),b=mod(k,4.);
    float s=th/TAU;float f;
    if(b<1.)      f=sin(TAU*(s*8.+p.z*.045+.22*sin(p.z*.09)));
    else if(b<2.) f=sin(TAU*s*12.+1.2*sin(p.z*.12))*sin(p.z*.36);
    else if(b<3.) f=sin(p.z*.55+2.6*sin(TAU*s*3.+p.z*.03));
    else          f=sin(TAU*(s*16.+.35*sin(p.z*.16)))*.9;
    float w=fwidth(f)*1.1+.0001;float m=clamp(f/w+.5,0.,1.);
    m=mix(m,.42,smoothstep(1.2,3.,w));
    c=mix(vec3(.006),vec3(.86),m);
    c*=.35+.65*smoothstep(150.,8.,far);c*=1.-.75*occ;`,
  slab:`
    float e=-d;float w=fwidth(e)*1.2+.0001;
    float f=sin(e*3.1-t*2.2);float m=clamp(f/(fwidth(f)*1.1+.001)+.5,0.,1.);
    if(front>.5){c=mix(vec3(.008),vec3(.92),m);c=mix(c,vec3(.95),aa(e-.55,w));c=mix(c,vec3(.004),aa(e-.12,w));c*=1.-.6*sh;}
    else c=vec3(.006)+.05*step(.5,fract(z*3.));`,
  bit:`c=vec3(.9);`},

glass:{name:'Rose window',by:'A cathedral tower of stained glass, two glass angels, and rose windows that turn in their way.',
  hole:`d=min(d,cap(k,vec2(.3,.4),vec2(2.3,1.3),.5));d=min(d,cap(k,vec2(.3,.4),vec2(2.1,.2),.45));`,
  kinds:['iris','fan','morph','cross','half','hand'],thick:.9,sheet:[1,.86,.55],
  fog:[.80,.40,.10],fogK:.0060,bloom:.42,grain:.02,bits:'motes',
  wall:`
    float s=th/TAU*10.;float bay=floor(s);float x=(fract(s)-.5);float L=22.;float y=fract(p.z/L);float row=floor(p.z/L);
    // a pointed window in each bay
    float hx=abs(x)*6.28,hy=(y-.5)*L;float arch=max(hx-2.15,(length(vec2(hx+2.2,max(-hy-4.5,0.)*.82))-4.35));arch=max(arch,hy-8.6);
    vec2 g=vec2(x*6.28,p.z);vec2 gi=vec2(g.x+g.y,g.x-g.y)/1.9;vec2 ci=floor(gi),cf=fract(gi)-.5;
    float lead=.5-max(abs(cf.x),abs(cf.y));
    float med=length(vec2(hx,hy-1.))-1.55;
    float hsh=h2(ci+bay*7.3+row*3.1);float side=mod(bay+row,2.);
    vec3 g1=mix(vec3(.012,.05,.52),vec3(.05,.30,.75),hsh);vec3 g2=mix(vec3(.10,.02,.42),vec3(.02,.28,.36),hsh);
    vec3 gl=mix(g1,g2,side);if(hsh>.86)gl=vec3(.75,.07,.05);if(hsh<.06)gl=vec3(.95,.58,.12);
    float pet=star(vec2(x*6.28,hy-1.),6.,1.05,.28);
    if(med<0.)gl=pet<0.?vec3(.95,.55,.10):vec3(.62,.03,.05);
    float ink=min(lead*1.9,min(abs(med),med<0.?abs(pet):9.));
    float lw=fwidth(g.y)*.8+.02;
    float light=.55+.75*vn(g*.35+row*9.)+.25*sin(p.z*.05);
    vec3 win=gl*light*1.35;win*=mix(1.,.06,line(ink,.05,lw));
    float st=fbm(vec2(s*3.,p.z*.8));vec3 stone=mix(vec3(.030,.022,.040),vec3(.085,.062,.085),st);
    float rib=smoothstep(.36,.5,abs(x));float ring=smoothstep(.93,1.,y)+smoothstep(.07,0.,y);
    float up=max(0.,dot(n,normalize(vec3(p.xy*-.2,-1.))));
    stone*=.7+1.7*rib+1.2*ring;stone+=vec3(.32,.18,.06)*(rib*.35+ring*.5)*up;
    stone+=gl*.05;
    float em=aa(arch,.05+lw);
    c=mix(stone,win,em);c=mix(c,vec3(.42,.27,.09)*(.6+st),line(arch-.16,.13,.05+lw));
    c*=1.-.6*occ;`,
  slab:`
    float a=atan(q.y,q.x),r=length(q);float e=-d;float w=fwidth(e)+.01;
    if(front>.5){
      float ringi=floor(r/1.7);float nn=6.+ringi*6.;float seg=a/TAU*nn+.5*mod(ringi,2.);
      float cell=h2(vec2(floor(seg),ringi)+id*3.7);
      vec3 g1=cell<.42?vec3(.85,.045,.03):cell<.7?vec3(1.,.42,.05):cell<.88?vec3(.75,.05,.28):vec3(.05,.42,.30);
      float ld=min(abs(fract(r/1.7+.5)-.5)*1.7,abs(fract(seg+.5)-.5)*r*TAU/nn);
      float gr=vn(q*1.7+id*5.);c=g1*(.45+.8*gr)*.85;c*=.8+.6*smoothstep(1.2,0.,ld);
      c*=mix(1.,.03,line(ld,.075,.03+w*.8));
      vec3 gold=vec3(.80,.44,.09)*(.5+.6*max(0.,dot(n,normalize(vec3(.4,.6,.7)))));
      c=mix(c,vec3(.02),aa(e-.72,w));c=mix(c,gold,aa(e-.56,w));
      c*=1.-.55*sh;
    }else c=vec3(.95,.50,.12)*(.3+.8*z);`,
  bit:`c=vec3(1.,.78,.42)*1.5;`},

throat:{name:'Down the hatch',by:'Two gummy bears, swallowed whole. Teeth, tonsils and things that squeeze.',
  hole:`d=min(d,length(k-vec2(.62,1.75))-.36);d=min(d,length(p-vec2(0.,-.3))-1.);`,
  kinds:['teeth','iris','morph','half','teeth','hand'],thick:2.6,sheet:[1,.62,.58],round:1.5,
  fog:[.10,.17,.015],fogK:.0085,bloom:.22,grain:.015,bits:'spit',
  bump:`float s=th;float k=p.z*.42+.55*sin(s*2.+p.z*.04)+.25*sin(s*5.);h=1.15*pow(.5+.5*sin(k),1.6)+.55*sin(s*3.+p.z*.05)+.35*vn(vec2(s*3.,p.z*.5));h+=.5*sin(p.z*.045-t*2.4);`,
  wall:`
    float s=th;float ridge=clamp(h/2.,0.,1.);
    float ve=abs(vn(vec2(s*4.+.8*vn(vec2(s*3.,p.z*.2)),p.z*.16))-.5);float vein=smoothstep(.035,.0,ve);
    c=mix(vec3(.20,.012,.022),vec3(.72,.115,.10),ridge);c=mix(c,vec3(.20,.01,.09),vein*.55);
    c*=.72+.45*fbm(vec2(s*8.,p.z*1.4));
    float df=max(0.,dot(n,normalize(v+vec3(0.,.35,0.))));float rim=pow(1.-max(0.,dot(n,v)),2.5);
    float dn=max(0.,-n.z);
    c*=.22+1.05*df;c+=vec3(.40,.03,.03)*rim*.35;c+=vec3(.16,.30,.015)*dn*smoothstep(20.,90.,far)*.8;
    float gl=pow(max(0.,dot(n,normalize(v+vec3(.15,.4,.25)))),60.);float gb=vn(vec2(s*22.,p.z*3.));
    c+=vec3(1.,.85,.75)*gl*(.35+gb)*.9;c*=1.-.65*occ;`,
  slab:`
    float df=max(0.,dot(n,normalize(vec3(.25,.55,.8))));float rim=pow(1.-max(0.,dot(n,v)),2.);
    float gl=pow(max(0.,dot(n,normalize(v+vec3(.3,.7,.4)))),70.);
    if(kind==6){float r=length(q);float gum=smoothstep(8.4,8.9,r+.25*sin(atan(q.y,q.x)*9.));
      c=mix(vec3(.93,.80,.52),vec3(.80,.60,.28),smoothstep(5.,9.,r)*.8+.25*vn(q*2.));c=mix(c,vec3(.55,.05,.07),gum);
      c*=.25+.95*df;c+=vec3(.25,.08,.03)*rim*.5;c+=vec3(1.)*gl*.9;}
    else{float ve=abs(vn(q*.55+id*3.+.35*vn(q*1.3))-.5);float lo=fbm(q*.9+id);n=normalize(n+vec3(vn(q*.8+id)-.5,vn(q*.8+9.+id)-.5,0.)*.7*smoothstep(110.,15.,far));df=max(0.,dot(n,normalize(vec3(.25,.55,.8))));gl=pow(max(0.,dot(n,normalize(v+vec3(.3,.7,.4)))),24.)*.28;
      c=mix(vec3(.26,.018,.10),vec3(.50,.05,.15),lo);c=mix(c,vec3(.88,.24,.24),smoothstep(2.6,.2,-d));c=mix(c,vec3(.16,.01,.13),smoothstep(.035,0.,ve)*.45);
      c*=.85+.3*fbm(q*2.);c*=.22+1.*df;c+=vec3(.8,.10,.16)*rim*.35;c+=vec3(1.,.85,.8)*gl;}
    c*=1.-.5*sh;`,
  bit:`c=vec3(.85,.95,.6);`},

rabbit:{name:'Rabbit hole',by:'Alice and the White Rabbit, down a papered well of clocks and playing cards.',
  hole:`if(red)d=min(d,cap(k,vec2(.3,1.6),vec2(.55,3.),.24));else d=min(d,max(k.x-.45+(k.y+.5)*.75,abs(k.y+.75)-.62));`,
  kinds:['hand','keyhole','doors','fan','bars','keyhole'],thick:1.3,sheet:[1,.9,.72],
  fog:[.018,.030,.036],fogK:.0105,bloom:.4,grain:.02,bits:'cards',
  wall:`
    float L=36.;float row=floor(p.z/L),y=fract(p.z/L)*L;float s=th/TAU*12.;float x=(fract(s)-.5)*5.236;float col=floor(s);
    float lw=fwidth(p.z)*.7+.015;float lw2=fwidth(th)*R*.7+.015;if(lw2>1.)lw2=lw;
    float odd=mod(row,3.);
    vec3 base=odd<1.?vec3(.030,.135,.125):odd<2.?vec3(.27,.035,.045):vec3(.055,.065,.19);
    // damask
    vec2 g=vec2(x/5.236*2.,(p.z)/3.1);g.y+=.5*mod(floor(g.x+1.),2.);vec2 m=fract(g)-.5;m.x*=2.618;m.y*=3.1;
    float a1=abs(m.x);float leaf=min(length(vec2(a1-.42,m.y+.25))-.34,length(vec2(a1,m.y-.55))-.38);leaf=min(leaf,max(a1-.07,abs(m.y)-1.15));leaf=max(leaf,-(length(vec2(a1-.42,m.y+.05))-.22));
    c=mix(base,base*2.3+vec3(.02,.016,.0),aa(leaf,lw+lw2)*.8);
    c*=.9+.2*vn(vec2(s*30.,p.z*3.));
    vec3 wood=vec3(.17,.062,.022)*(.65+.6*fbm(vec2(th*30.,p.z*.5)));
    // two rows of books on a shelf
    float by=y-6.;
    if(by>0.&&by<9.){float sh2=floor(by/4.5),yy=mod(by,4.5);float bs=th/TAU*96.;float bi=floor(bs),bx=fract(bs)-.5;float hh=h2(vec2(bi,row*3.+sh2));
      float top=2.5+hh*1.35;vec3 bk=hh<.25?vec3(.35,.04,.035):hh<.5?vec3(.035,.13,.10):hh<.7?vec3(.45,.27,.07):hh<.86?vec3(.05,.07,.22):vec3(.55,.45,.30);
      float back=step(top,yy);bk*=.35+.9*sqrt(max(0.,1.-4.*bx*bx));float gold=line(abs(yy-top*.5)-top*.3,.07,lw+.03);bk=mix(bk,vec3(.8,.52,.14),gold);
      c=mix(bk,vec3(.012,.008,.007),back);c=mix(c,wood*1.6,line(yy-4.3,.2,lw));}
    // picture frames and mirrors
    float py=y-23.;float k=h2(vec2(col,row));
    if(k>.35){float hw=1.25+k*.6,hh=1.6+k*1.3;float ov=k>.7?(length(vec2(x/hw,py/hh))-1.)*hw:box(vec2(x,py),vec2(hw,hh));
      vec3 pic=mix(vec3(.10,.075,.045),vec3(.42,.34,.20),smoothstep(-hh,hh,py+vn(vec2(x,py)*2.+k*50.)*1.5));
      vec2 po=vec2(x,py)/hw;float sil=min(min(length(po*vec2(1.15,1.)+vec2(0.,.30))-.36,length((po-vec2(0.,1.05))*vec2(.85,1.))-.68),max(abs(po.x)-.14,abs(po.y-.2)-.3));if(k>.6&&k<.85)sil=min(sil,min(box(po+vec2(0.,.62),vec2(.52,.05)),box(po+vec2(0.,.86),vec2(.3,.26))));sil*=hw;pic=mix(pic,vec3(.035,.024,.02),aa(sil,.06+lw));
      c*=1.-.6*smoothstep(1.,0.,ov-.35);
      vec3 gold=mix(vec3(.30,.16,.035),vec3(.95,.66,.22),pow(.5+.5*sin(ov*13.),2.));
      c=mix(c,gold,aa(ov-.38,lw+lw2));c=mix(c,pic,aa(ov,lw+lw2));}
    // cornices and candles
    float co=min(y,L-y);c=mix(c,wood*(1.2+1.4*pow(.5+.5*sin(co*5.),3.)),aa(co-1.5,lw));c=mix(c,vec3(.8,.52,.15),line(co-1.55,.1,lw));
    float lx=(fract(th/TAU*4.+.125+.5*mod(row,2.)*.25)-.5)*15.7;vec2 lp=vec2(lx,y-18.);float ld=length(lp);
    c*=.50+1.15*exp(-ld*.2)*vec3(1.25,.95,.62);c+=vec3(1.,.55,.16)*(exp(-ld*3.)*3.+exp(-ld*.7)*.05);
    c*=1.-.65*occ;`,
  slab:`
    float a=atan(q.y,q.x),r=length(q);float e=-d;float w=fwidth(e)+.01;float lt=.4+.75*max(0.,dot(n,normalize(vec3(-.3,.6,.75))));
    vec3 brass=mix(vec3(.42,.22,.05),vec3(1.,.74,.30),pow(.5+.5*sin(e*9.),2.));
    if(front<.5){c=(kind==2||kind==4?vec3(.62,.52,.36):vec3(.55,.33,.10))*(1.-.6*z)*(.55+.6*lt);}
    else if(kind==5){ // clock hand
      c=vec3(.012,.012,.016)+vec3(.10,.09,.08)*pow(lt,3.);c=mix(c,brass,aa(e-.24,w));c=mix(c,brass,line(r-1.35,.12,w));c=mix(c,brass,aa(r-.5,w));}
    else if(kind==0){ // gilt clock wheel
      c=vec3(.50,.27,.06)*(.7+.5*vn(q*1.2+id))*(.75+.5*pow(.5+.5*sin(a*3.+r*.5),2.));c=mix(c,vec3(.95,.70,.28),aa(e-.22,w));c=mix(c,vec3(.10,.05,.01),line(e-.42,.07,w));c=mix(c,vec3(.12,.06,.015),line(r-5.4,.12,w));}
    else if(kind==8){ // chequered floor with a keyhole
      vec2 g=q/2.5;float ch=mod(floor(g.x)+floor(g.y),2.);vec2 gf=abs(fract(g)-.5);float gap=(.5-max(gf.x,gf.y))*2.5;
      c=mix(vec3(.035,.026,.030),vec3(.80,.70,.52),ch);c*=.75+.4*fbm(q*1.6);c*=mix(.4,1.,smoothstep(0.,.08,gap));c=mix(c,brass,aa(e-.75,w));c=mix(c,vec3(.05,.03,.01),line(e-.78,.06,w));}
    else{ // playing cards
      vec2 g=vec2(kind==4?q.x:q.y,0.);float su=mod(floor(id),4.);
      c=vec3(.88,.80,.64)*(.92+.12*fbm(q*2.));vec3 ink=su<2.?vec3(.62,.025,.03):vec3(.02,.018,.025);
      vec2 u=mod(q+vec2(0.,1.3),vec2(2.6))-1.3;u*=1.15;float pip;
      if(su<1.){vec2 k=vec2(abs(u.x),u.y);pip=min(length(k-vec2(.33,.22))-.36,(k.x*.80+abs(k.y+.18)*.62)-.52);}
      else if(su<2.)pip=(abs(u.x)*1.25+abs(u.y)*.9)-.66;
      else if(su<3.){vec2 k=vec2(abs(u.x),u.y);pip=min(min(length(k-vec2(.32,-.12))-.31,length(u-vec2(0.,.34))-.31),max(k.x-.09,abs(u.y+.38)-.35));}
      else{vec2 k=vec2(abs(u.x),-u.y);pip=min(min(length(k-vec2(.33,.14))-.34,(k.x*.80+abs(k.y+.2)*.62)-.52),max(k.x-.09,abs(u.y+.5)-.28));}
      c=mix(c,ink,aa(pip,w)*step(.95,e));c=mix(c,ink,line(e-.55,.07,w));}
    if(kind!=5&&kind!=0)c*=lt;else c*=.6+.5*lt;
    c*=1.-.6*sh;c*=vec3(1.12,1.,.86);`,
  bit:`c=vec3(.9,.82,.66);`},

shaft:{name:'Sublevel',by:'A shaft crew with no bottom floor below. Fans, blast doors and warning lights.',
  kinds:['fan','doors','bars','cross','iris','hand'],thick:2.2,sheet:[1,.95,.9],
  fog:[.115,.150,.165],fogK:.0088,bloom:.5,grain:.035,bits:'dust',
  wall:`
    float L=30.;float row=floor(p.z/L),y=fract(p.z/L)*L;float s=th/TAU*16.;float x=(fract(s)-.5)*3.927;float col=mod(floor(s),16.);
    float lw=fwidth(p.z)*.7+.012;
    float st=fbm(vec2(th*9.,p.z*.32))*.7+.3*vn(vec2(th*60.,p.z*4.));
    c=mix(vec3(.105,.110,.108),vec3(.27,.275,.262),st);
    float drip=smoothstep(.55,.9,vn(vec2(th*26.,p.z*.035)))*smoothstep(0.,14.,y);c*=1.-.55*drip;c=mix(c,vec3(.16,.062,.022),drip*vn(vec2(th*40.,p.z*.1))*.8);
    float py=mod(p.z,7.5);float seam=min(min(py,7.5-py),1.9635-abs(x));c*=mix(.22,1.,smoothstep(.02,.10+lw,seam));
    vec2 bolt=vec2(1.55-abs(x),min(py,7.5-py)-.5);c*=mix(1.,.35,aa(length(bolt)-.13,.04+lw));
    // ribs of steel, cables, ladder
    float co=min(y,L-y);if(co<1.3){float hz=step(.5,fract((th*R+p.z)*.32));c=mix(vec3(.012),vec3(.86,.50,.02),hz)*(.55+.5*st);c*=.6+.6*smoothstep(1.3,.9,co);}
    if(col==3.||col==11.){float cb=abs(fract(x*1.6)-.5);c=mix(c,vec3(.02,.022,.025)+vec3(.12)*smoothstep(.3,.0,cb),step(abs(x),1.25));}
    if(col==7.){float ru=min(abs(abs(x)-.8)-.09,max(abs(x)-.8,abs(mod(p.z,1.5)-.75)-.09));c=mix(c,vec3(.72,.40,.03)*(.5+.6*st),aa(ru,.03+lw));}
    // painted level bands
    float bn=line(y-15.,2.4,lw)*step(.28,vn(vec2(th*22.,p.z*2.)));vec3 pc=mod(row,2.)<1.?vec3(.62,.055,.03):vec3(.72,.70,.62);
    if(mod(col,8.)<4.)c=mix(c,pc*(.6+.5*st),bn*.85);
    float lp=length(vec2((fract(th/TAU*4.+.5*.25*mod(row,2.))-.5)*15.7,y-7.));vec2 lb=abs(vec2((fract(th/TAU*4.+.5*.25*mod(row,2.))-.5)*15.7,y-7.))-vec2(1.6,.22);
    float lamp=length(max(lb,0.))+min(max(lb.x,lb.y),0.);
    vec3 lc=mod(row,3.)<2.?vec3(1.,.93,.78):vec3(1.,.10,.04)*(.35+.65*step(.5,fract(t*1.3+row*.3)));
    c*=.32+lc*2.1*exp(-lp*.20);c+=lc*(aa(lamp,.05)*3.+exp(-max(lamp,0.)*1.5)*.22);
    c*=1.-.7*occ;`,
  slab:`
    float e=-d;float w=fwidth(e)+.01;float r=length(q);float lt=.35+.85*max(0.,dot(n,normalize(vec3(.35,.5,.8))));
    float st=fbm(q*1.1+id*4.);float sc=vn(vec2(q.x*9.,q.y*.7)+id);
    vec3 steel=mix(vec3(.12,.135,.145),vec3(.34,.36,.37),st*.7+sc*.3);steel=mix(steel,vec3(.24,.085,.025),smoothstep(.55,.8,fbm(q*.7+id*9.))*.7);
    float hz=clamp((abs(fract((q.x+q.y)*.42)-.5)-.25)/(fwidth(q.x+q.y)*.42+.001)+.5,0.,1.);vec3 haz=mix(vec3(.012),vec3(.95,.56,.02),hz)*(.7+.4*st);
    if(front>.5){c=steel;vec2 g=abs(fract(q/3.2)-.5)*3.2;float pl=1.6-max(g.x,g.y);c*=mix(.35,1.,smoothstep(.0,.07+w,pl));
      c*=mix(1.,.4,aa(length(g-vec2(1.3))-.12,.03+w));
      c=mix(c,haz,aa(e-1.05,w));c=mix(c,vec3(.02),line(e-1.08,.05,w));c*=lt;c*=1.-.65*sh;}
    else c=mix(vec3(.05,.055,.06),vec3(.75,.42,.02),step(z,.18))*(.5+.6*lt);`,
  bit:`c=vec3(.75,.78,.78);`}
};
