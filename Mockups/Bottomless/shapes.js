// The walls you have to fall through. One shape = one flat cut-out that changes with time.
// Written twice on purpose: once for the picture (GLSL) and once for the rules (JS). shot.js "check" compares the two.
// Below zero is solid. R is the tube's radius. a,b,c are the numbers that make one wall differ from the next.
const R=10;
const KINDS={fan:0,iris:1,doors:2,morph:3,bars:4,hand:5,teeth:6,half:7,keyhole:8,cross:9};
const SHAPES_GLSL=`
const float R=10.;const float TAU=6.2831853;
mat2 rot(float a){float c=cos(a),s=sin(a);return mat2(c,s,-s,c);}
float box(vec2 p,vec2 b){vec2 d=abs(p)-b;return length(max(d,0.))+min(max(d.x,d.y),0.);}
float ngon(vec2 p,float n,float r){float s=TAU/n;float a=atan(p.y,p.x);a=mod(a+s*.5,s)-s*.5;return length(p)*cos(a)-r;}
float star(vec2 p,float n,float r,float k){float a=atan(p.y,p.x);return (length(p)-r*(1.+k*cos(n*a)))*.72;}
float smin(float a,float b,float k){float h=max(k-abs(a-b),0.)/k;return min(a,b)-h*h*k*.25;}
float shape(int kind,vec2 p,float a,float b,float c,float t){
  float r=length(p);
  if(kind==0){ // fan: a blades, half as wide as their gaps, spinning at b
    p=rot(-t*b-c)*p;float s=TAU/a;float w=atan(p.y,p.x);w=mod(w+s*.5,s)-s*.5;
    float d=(abs(w)-s*.23)*r*.9;return min(d,r-1.6);}
  if(kind==1){ // iris: a hole that opens, closes and wanders
    vec2 o=vec2(cos(t*b*.7+c),sin(t*b*.9+c*2.))*4.6;float h=3.3+.9*sin(t*b*1.6+c);
    return -ngon(rot(-t*b*.8)*(p-o),a,h);}
  if(kind==2){ // doors: a slot that slides from side to side while it turns
    p=rot(-c-t*b*.25)*p;return 2.35-abs(p.x-sin(t*b)*a);}
  if(kind==3){ // morph: circle, square, star and back, off centre
    vec2 o=vec2(cos(c+t*b*.5),sin(c+t*b*.5))*3.6;vec2 q=rot(-t*b*.6)*(p-o);
    float m=.5+.5*sin(t*b*1.3+c);return -mix(star(q,a,4.,.3),box(q,vec2(3.2))-.3,m);}
  if(kind==4){ // bars: a row of bars going past
    p=rot(-c)*p;float x=mod(p.x+t*b*2.+a*.5,a)-a*.5;return abs(x)-a*.23;}
  if(kind==5){ // hand: one arm sweeping round, and a hub
    p=rot(-t*b-c)*p;float d=box(p-vec2(a*.5,0.),vec2(a*.5+.2,1.25));d=min(d,box(p-vec2(-1.8,0.),vec2(2.2,.9)));return min(d,r-2.2);}
  if(kind==6){ // teeth: they close in from the wall and draw back
    float s=TAU/a;float w=atan(p.y,p.x)-c-t*b*.2;float i=floor(w/s);w=mod(w,s)-s*.5;
    float l=5.1+2.1*sin(t*b*1.5+mod(i+a,a)*2.4);vec2 q=vec2(cos(w),sin(w))*r;
    float d=(abs(q.y)-(q.x-l)*.52)*.86;return smin(d,9.4-r,.6);}
  if(kind==7){ // half: half the tube, turning, with a wavy edge
    p=rot(-t*b-c)*p;return (p.y+1.2+a*sin(p.x*.7+t*b*2.))*.75;}
  if(kind==8){ // keyhole, swinging round
    vec2 o=vec2(cos(c+t*b*.6),sin(c+t*b*.6))*3.4;vec2 q=rot(-sin(t*b)*a)*(p-o);
    float d=length(q-vec2(0.,1.5))-2.7;vec2 k=vec2(abs(q.x),q.y+1.9);d=min(d,max(k.x-1.55+k.y*.25,abs(k.y)-2.6));return -d;}
  // cross: a plus sign, growing and shrinking arms
  p=rot(-t*b-c)*p;float w=1.25+.55*sin(t*b*2.);return min(box(p,vec2(12.,w)),box(p,vec2(w,12.)));
}`;
const _m=(x,n)=>x-n*Math.floor(x/n),_box=(x,y,w,h)=>{const a=Math.abs(x)-w,b=Math.abs(y)-h;return Math.hypot(Math.max(a,0),Math.max(b,0))+Math.min(Math.max(a,b),0)};
function shape(kind,x,y,a,b,c,t){
  const T=Math.PI*2,r=Math.hypot(x,y),{sin,cos,abs,atan2,min,max,hypot}=Math;
  const rot=(g,x,y)=>{const C=cos(g),S=sin(g);return[C*x+S*y,-S*x+C*y]}; // turns by -g, as rot(-g)*p does above
  let p,s,w,d,q,o,m;
  switch(kind){
    case 0:p=rot(t*b+c,x,y);s=T/a;w=_m(atan2(p[1],p[0])+s*.5,s)-s*.5;return min((abs(w)-s*.23)*r*.9,r-1.6);
    case 1:{o=[cos(t*b*.7+c)*4.6,sin(t*b*.9+c*2)*4.6];const h=3.3+.9*sin(t*b*1.6+c);q=rot(t*b*.8,x-o[0],y-o[1]);s=T/a;w=_m(atan2(q[1],q[0])+s*.5,s)-s*.5;return-(hypot(...q)*cos(w)-h)}
    case 2:p=rot(c+t*b*.25,x,y);return 2.35-abs(p[0]-sin(t*b)*a);
    case 3:{o=[cos(c+t*b*.5)*3.6,sin(c+t*b*.5)*3.6];q=rot(t*b*.6,x-o[0],y-o[1]);m=.5+.5*sin(t*b*1.3+c);const st=(hypot(...q)-4*(1+.3*cos(a*atan2(q[1],q[0]))))*.72;return-(st*(1-m)+(_box(q[0],q[1],3.2,3.2)-.3)*m)}
    case 4:p=rot(c,x,y);return abs(_m(p[0]+t*b*2+a*.5,a)-a*.5)-a*.23;
    case 5:p=rot(t*b+c,x,y);d=_box(p[0]-a*.5,p[1],a*.5+.2,1.25);d=min(d,_box(p[0]+1.8,p[1],2.2,.9));return min(d,r-2.2);
    case 6:{s=T/a;w=atan2(y,x)-c-t*b*.2;const i=Math.floor(w/s);w=_m(w,s)-s*.5;const l=5.1+2.1*sin(t*b*1.5+_m(i+a,a)*2.4);d=(abs(sin(w)*r)-(cos(w)*r-l)*.52)*.86;const e=9.4-r,h=max(.6-abs(d-e),0)/.6;return min(d,e)-h*h*.15}
    case 7:p=rot(t*b+c,x,y);return(p[1]+1.2+a*sin(p[0]*.7+t*b*2))*.75;
    case 8:{o=[cos(c+t*b*.6)*3.4,sin(c+t*b*.6)*3.4];q=rot(sin(t*b)*a,x-o[0],y-o[1]);const ky=q[1]+1.9;return-min(hypot(q[0],q[1]-1.5)-2.7,max(abs(q[0])-1.55+ky*.25,abs(ky)-2.6))}
    default:p=rot(t*b+c,x,y);w=1.25+.55*sin(t*b*2);return min(_box(p[0],p[1],12,w),_box(p[0],p[1],w,12));
  }
}
