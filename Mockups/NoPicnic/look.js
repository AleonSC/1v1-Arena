// What the game looks like. The picnic, the bugs and the rules stay the same. Felt is what's in felt.js and view.js themselves, the others only say
// what's different: skin (what everything is made of), high and color (the lawn), cloth (the blankets), and post (what's drawn over the finished picture).
(()=>{
const CEL=`float lit=dot(outgoingLight,vec3(.3,.59,.11))/max(.02,dot(diffuseColor.rgb,vec3(.3,.59,.11)));`;
// the lawn's squares, the strip of earth and the hems, for looks that don't sew
const lawn=(a,b,lines,out1,out2,earth1,earth2,more='')=>`if(in_){vec2 i=floor(q),f=fract(q);float k=h1(i+side*31.),e=seamAt(f),odd=mod(i.x+i.y,2.);c=mix(${a},${b},odd);c*=.95+.1*k;${lines}}
 else{float b=max(max(-q.x,q.x-U),max(-q.y,q.y-R)),o=earth(p);c=mix(${out1},${out2},smoothstep(.48,.52,n2(p*.28+4.)+n2(p*1.7)*.12));if(o<0.){c=o>-.12?${earth1}:${earth2};}else if(b<.16&&b>0.)c=mix(vec3(.66,.07,.035),vec3(.05,.18,.58),side);}${more}`;
const gingham=(cream,end='')=>`vec3 cream=${cream};vec3 q=mix(cream,c,(k.x+k.y)*.5);diffuseColor.rgb=q;${end}`;
// pencil or ink where something ends, found in the depth of the picture
const EDGE=`float far(vec2 u){float z=texture2D(depth,u).x*2.-1.;return 2.*near*away/(away+near-z*(away-near));}
float edge(vec2 u,float w){vec2 d=w/size;float m=far(u),a=far(u+vec2(d.x,0)),b=far(u-vec2(d.x,0)),e=far(u+vec2(0,d.y)),f=far(u-vec2(0,d.y));return smoothstep(.07,.2,abs(a+b-2.*m)+abs(e+f-2.*m));}
float hue(vec2 u,float w){vec2 d=w/size;vec3 a=texture2D(map,u+d).rgb-texture2D(map,u-d).rgb,b=texture2D(map,u+vec2(d.x,-d.y)).rgb-texture2D(map,u-vec2(d.x,-d.y)).rgb;return length(a)+length(b);}`;
window.Looks={
felt:{name:'Felt'},
clay:{name:'Clay',css:{cloth:'#f3e3cf',hem:'#dcbfa0',ink:'#40291f'},sky:'#e9a77c',fog:'#e9a77c',hemi:['#ffe9d6','#a5623f',.55],sun:['#ffdcb0',3.3],fill:['#bcd0ff',.7],room:['#8a6a58','#fff2e0',5],thread:'#fbeedb',
  skin:{mat:{roughness:.5,envMapIntensity:.6},hard:'.16',color:`float a=n3(vO*5.),b=n3(vO*23.);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(dot(diffuseColor.rgb,vec3(.33))),-.3)*(.8+.28*a+.1*b);`,
   normal:`{vec3 q=vO*6.5;float d=.07;
#define PRINT(z) (n3(z)*.85+.05*sin(length(fract((z)*.42)-.5)*62.)*smoothstep(.55,.2,length(fract((z)*.42)-.5))+n3((z)*4.)*.16)
   float a=PRINT(q);vec3 w=vec3(PRINT(q+vec3(d,0,0))-a,PRINT(q+vec3(0,d,0))-a,PRINT(q+vec3(0,0,d))-a)/d;if(vF.y<.5)normal=normalize(normal-(viewMatrix*vec4(w,0.)).xyz*.27);}`},
  high:`float high(vec2 p){vec2 q=vec2(abs(p.x)-1.,p.y+R*.5);vec2 g=p*1.3;float h=n2(p*2.1)*.07+n2(p*7.)*.018;vec2 z=fract(g)-.5;h+=.003*sin(length(z)*58.)*smoothstep(.46,.2,length(z))*step(.55,h1(floor(g)));if(q.x>0.&&q.y>0.&&q.x<U&&q.y<R){float e=seamAt(fract(q));h+=.13*(1.-pow(1.-clamp(e*3.6,0.,1.),3.));}else h+=earth(p)<0.?.1*smoothstep(0.,-.2,earth(p)):n2(p*.8)*.12;return h;}`,
  color:`rr=.5;`+lawn('vec3(.14,.36,.06)','vec3(.24,.48,.08)','c*=mix(.42,1.,smoothstep(0.,.07,e));','vec3(.27,.43,.08)','vec3(.20,.35,.06)','vec3(.33,.13,.05)','vec3(.44,.20,.08)','c*=.88+.2*n2(p*3.);'),
  clothRough:.5,cloth:gingham('vec3(.95,.86,.72)','diffuseColor.rgb*=.86+.22*n2(vU*5.);')},
paper:{name:'Paper',css:{cloth:'#fffdf6',hem:'#d8d3c4',ink:'#33302d'},sky:'#5fb59a',fog:'#5fb59a',hemi:['#eef4ff','#8a9a78',.95],sun:['#fff1d6',2.9],fill:['#d5e4ff',.35],thread:'#ffffff',hard:1,
  skin:{mat:{roughness:1,flatShading:true},hard:'.8',color:`float a=n3(vO*vec3(90.,30.,90.)),b=n3(vO*46.);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(dot(diffuseColor.rgb,vec3(.33))),-.12)*(.9+.12*a+.06*b);`,end:`if(vF.y<.5)outgoingLight=mix(outgoingLight,outgoingLight*1.12+.03,smoothstep(.6,1.,1.-abs(dot(normalize(vViewPosition),normal))));`},
  high:`float high(vec2 p){vec2 q=vec2(abs(p.x)-1.,p.y+R*.5);float h=n2(p*34.)*.004;if(q.x>0.&&q.y>0.&&q.x<U&&q.y<R){vec2 f=fract(q)-.5;float o=mod(floor(q.x)+floor(q.y),2.);h+=o>.5?.085*(1.-abs(f.x+f.y)):.085*(1.-abs(f.x-f.y));}else if(earth(p)<0.)h+=.05*abs(fract(p.y*1.5)-.5);return h;}`,
  color:`rr=1.;`+lawn('vec3(.16,.47,.15)','vec3(.30,.60,.18)','c=mix(vec3(.80,.90,.62),c,smoothstep(.012,.03,e));','vec3(.20,.55,.42)','vec3(.14,.46,.36)','vec3(.95,.86,.70)','vec3(.55,.30,.14)','{float b=max(max(-q.x,q.x-U),max(-q.y,q.y-R));if(b>.13&&b<.16&&earth(p)>0.)c=vec3(.97);}c*=.94+.1*n2(p*vec2(60.,22.));'),
  cloth:gingham('vec3(.98,.96,.9)','diffuseColor.rgb*=.95+.08*n2(vU*60.);')},
cartoon:{name:'Cartoon',css:{cloth:'#ffe36b',hem:'#ffe36b',ink:'#17131f'},sky:'#58c04a',fog:'#58c04a',hemi:['#ffffff','#a5c98a',1.5],sun:['#fff6dc',2.6],fill:['#ffffff',.1],thread:'#fffbe8',
  skin:{mat:{roughness:1},hard:'1.',color:`diffuseColor.rgb=mix(diffuseColor.rgb,vec3(dot(diffuseColor.rgb,vec3(.33))),-.42);`,end:CEL+`float shine=step(.965,dot(normal,normalize((viewMatrix*vec4(-.5,1.15,.75,0.)).xyz)));outgoingLight=diffuseColor.rgb*(lit>.62?1.06:lit>.36?.68:.42)+shine*.3;`},
  high:`float high(vec2 p){return 0.;}`,end:CEL+`outgoingLight=diffuseColor.rgb*(lit>.62?1.03:.55);`,
  color:`rr=1.;`+lawn('vec3(.17,.52,.07)','vec3(.27,.66,.09)','if(k>.72){vec2 w=f-vec2(.5,.42);float t=min(min(length(vec2(w.x-w.y*.35,max(0.,abs(w.y)-.1))),length(vec2(w.x+.1+w.y*.4,max(0.,abs(w.y)-.07)))),length(vec2(w.x-.11-w.y*.9,max(0.,abs(w.y)-.06))));c=mix(c*.72,c,step(.022,t));}','vec3(.20,.56,.09)','vec3(.15,.48,.07)','vec3(.36,.17,.07)','vec3(.66,.36,.14)'),
  cloth:gingham('vec3(1.,.97,.86)'),
  post:EDGE+`void main(){vec3 c=texture2D(map,vU).rgb;float w=size.y/900.;float e=edge(vU,1.6*w);gl_FragColor=vec4(mix(c,vec3(.006,.004,.012),e*smoothstep(.0,.02,vU.y+.02)),1.);`},
story:{name:'Storybook',css:{cloth:'#fbf3e0',hem:'#cdb893',ink:'#54443b',red:'#c8604e',blue:'#5f86b5',gold:'#e8bb62'},sky:'#dfe6c0',fog:'#e9ebd0',hemi:['#ffffff','#d9d0b0',1.3],sun:['#fff0d8',1.7],fill:['#e7ecff',.2],thread:'#fff9e9',
  skin:{mat:{roughness:1},hard:'1.',color:`float a=n3(vO*4.),b=n3(vO*11.);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.93,.84,.66),.02+.2*a*b);`,end:CEL+`outgoingLight=diffuseColor.rgb*mix(vec3(.62,.58,.72),vec3(.98),smoothstep(.3,.95,lit));`},
  high:`float high(vec2 p){return 0.;}`,end:CEL+`outgoingLight=diffuseColor.rgb*mix(vec3(.62,.64,.78),vec3(.9),smoothstep(.3,.9,lit));`,
  color:`rr=1.;`+lawn('vec3(.22,.42,.13)','vec3(.36,.53,.17)','c=mix(c*.72,c,smoothstep(.0,.07,e+.03*n2(p*9.)));','vec3(.36,.52,.17)','vec3(.47,.61,.25)','vec3(.40,.22,.10)','vec3(.58,.36,.18)','c=mix(c,vec3(.86,.84,.58),.55*n2(p*1.3)*n2(p*3.7+5.)+.1*n2(p*14.));'),
  cloth:gingham('vec3(.97,.94,.85)','diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.95,.9,.8),.4*n2(vU*3.));'),
  post:EDGE+NOISE2()+`void main(){float w=size.y/900.;vec2 px=vU*size/w;vec2 j=(vec2(n(px*.035),n(px*.035+40.))-.5)*2.6*w/size+(vec2(n(px*.2),n(px*.2+9.))-.5)*1.3*w/size;vec2 u=vU+j;vec3 c=texture2D(map,u).rgb;
   float pool=clamp(hue(u,2.6*w),0.,1.);c*=1.-.22*pool;float pen=max(edge(u,1.1*w),smoothstep(.5,1.3,hue(u,.8*w))*.7)*(.55+.45*n(px*.09));c=pow(c,vec3(1.16))*1.02;c=mix(c,vec3(.05,.03,.025),pen*.85);
   float grain=n(px*.75)*.6+n(px*.31)*.4;c*=.9+.17*grain;vec2 v=abs(vU-.5)*2.;float out_=smoothstep(.985,1.05,max(v.x*.985,v.y)+.1*(n(px*.016)-.5)+.05*(n(px*.07)-.5));c=mix(c,vec3(.93,.87,.73)*(.95+.08*grain),out_);gl_FragColor=vec4(c,1.);`},
pixel:{name:'Pixel',css:{cloth:'#f6d9a0',hem:'#f6d9a0',ink:'#2a1a33',red:'#c83a3a',blue:'#3a62c8'},sky:'#3f8a46',fog:'#3f8a46',hemi:['#e8f0ff','#7a9a6a',1.5],sun:['#ffe9b8',2.8],fill:['#ffffff',.1],thread:'#fff2c8',low:360,
  skin:{mat:{roughness:1},hard:'1.',color:`diffuseColor.rgb=mix(diffuseColor.rgb,vec3(dot(diffuseColor.rgb,vec3(.33))),-.2);`,end:CEL+`outgoingLight=diffuseColor.rgb*(lit>.72?1.:lit>.45?.74:.45);`},
  high:`float high(vec2 p){return 0.;}`,end:CEL+`outgoingLight=diffuseColor.rgb*(lit>.6?1.:.56);`,
  color:`rr=1.;`+lawn('vec3(.15,.42,.10)','vec3(.20,.50,.12)','{vec2 t=floor(f*16.);float z=h1(t+i*16.+side*9.);if(z>.93)c*=1.3;else if(z<.06)c*=.72;}','vec3(.13,.40,.12)','vec3(.11,.35,.11)','vec3(.25,.12,.07)','vec3(.42,.24,.12)','if(!in_){float z=h1(floor(p*16.));if(z>.95)c*=1.3;else if(z<.05)c*=.75;}'),
  cloth:gingham('vec3(.95,.90,.76)'),
  post:EDGE+`void main(){vec2 u=(floor(vU*size)+.5)/size;vec3 c=texture2D(map,u).rgb;float e=edge(u,1.);c=mix(c,c*vec3(.2,.14,.3),step(.5,e));gl_FragColor=vec4(c,1.);`,after:`{vec2 a=floor(vU*size);float b=mod(a.x+a.y,2.)*.5-.25;gl_FragColor.rgb=floor(gl_FragColor.rgb*10.+.5+b*.55)/10.;}`}};
function NOISE2(){return`float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}float n(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}\n`}
let last='';try{last=sessionStorage.look}catch{}
const k=new URLSearchParams(location.search).get('look')||location.hash.slice(1)||last,key=Object.hasOwn(Looks,k)?k:'felt';window.Look={key,...Looks[key]};
})();
