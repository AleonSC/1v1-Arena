// Look 2: a football scarf. The picture is a small grid of coloured stitches; a shader turns every one into a V of wool.
class Knit{
  constructor(cv){this.cv=cv;const gl=this.gl=cv.getContext('webgl',{preserveDrawingBuffer:true});if(!gl)throw Error('no webgl');this.lo=document.createElement('canvas');this.c=this.lo.getContext('2d',{willReadFrequently:true});
    const sh=(t,s)=>{const o=gl.createShader(t);gl.shaderSource(o,s);gl.compileShader(o);if(!gl.getShaderParameter(o,gl.COMPILE_STATUS))console.error(gl.getShaderInfoLog(o));gl.attachShader(P,o)},P=gl.createProgram();
    sh(gl.VERTEX_SHADER,'attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}');
    sh(gl.FRAGMENT_SHADER,`precision highp float;uniform sampler2D t;uniform vec2 res,cell,grid;
float h(vec2 p){p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
void main(){vec2 f=vec2(gl_FragCoord.x,res.y-gl_FragCoord.y)/cell;f.x+=.035*sin(f.y*.9);
float cx=floor(f.x),x=fract(f.x)*2.-1.,a=abs(x),y=f.y+a*.62;float cy=floor(y),v=fract(y);
vec3 c=texture2D(t,(vec2(cx,cy)+.5)/grid).rgb;
float leg=1.-pow(abs(a-.5)*2.,2.6),len=smoothstep(0.,.2,v)*smoothstep(1.,.74,v);
float tw=.5+.5*sin((v*2.6+(a-.5)*1.7)*6.283),s=mix(.36,1.08,leg*(.35+.65*len));s*=.9+.14*tw;
s*=.94+.12*h(vec2(cx,cy));float n=h(floor(gl_FragCoord.xy*.7)+cx);s+=(n-.5)*.09;
s*=1.+.05*sin(f.x*.11+f.y*.05)+.04*sin(f.y*.19);
vec2 q=gl_FragCoord.xy/res-.5;s*=1.06-.42*dot(q,q);gl_FragColor=vec4(c*s*1.1,1.);}`);
    gl.linkProgram(P);gl.useProgram(P);const b=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,b);gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,3,-1,-1,3]),gl.STATIC_DRAW);gl.enableVertexAttribArray(0);gl.bindAttribLocation(P,0,'p');const l=gl.getAttribLocation(P,'p');gl.enableVertexAttribArray(l);gl.vertexAttribPointer(l,2,gl.FLOAT,false,0,0);
    gl.bindTexture(gl.TEXTURE_2D,gl.createTexture());for(const[k,v]of[[gl.TEXTURE_MIN_FILTER,gl.NEAREST],[gl.TEXTURE_MAG_FILTER,gl.NEAREST],[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE]])gl.texParameteri(gl.TEXTURE_2D,k,v);
    this.u=n=>gl.getUniformLocation(P,n);this.p={cream:'#f3e7cf',navy:'#1c2747',grass:'#2f8a4a',grass2:'#287a41',dark:'#1d5a33',gold:'#f0ae26',plum:'#6b2a5b',orange:'#f2682a',skin:'#e9b48c',skin2:'#8a5637',black:'#22201f',wood:'#c98d4b',grey:'#b9b3a7'};this.col=['#2a6fd6','#d42c35'];this.cache={}}
  resize(w,h,dpr){w*=dpr;h*=dpr;this.cv.width=w;this.cv.height=h;this.dpr=dpr;const cell=this.cell=Math.max(2,Math.min(w/206,h/(135*.86)));this.W=Math.ceil(w/cell);this.H=Math.ceil(h/(cell*.86))+1;this.lo.width=this.W;this.lo.height=this.H;this.k=2.3;this.ky=1.94;this.cx=Math.round(this.W/2);{const x=Math.max(0,this.H-137);this.head=Math.max(28,Math.round(this.H-109-x*.45))};this.cy=Math.round(this.head+3+RULES.h*this.ky);
    const g=this.gl;g.viewport(0,0,w,h);g.uniform2f(this.u('res'),w,h);g.uniform2f(this.u('cell'),cell,cell*.86);g.uniform2f(this.u('grid'),this.W,this.H)}
  ballAt(g){return[this.X(g.ball.x)*this.cell/this.dpr,this.Y(g.ball.y)*this.cell*.86/this.dpr]}
  X(x){return Math.round(this.cx+x*this.k)}Y(y){return Math.round(this.cy+y*this.ky)}
  r(x,y,w,h,c){this.c.fillStyle=this.p[c]||c;this.c.fillRect(Math.round(x),Math.round(y),w,h)}
  disc(x,y,rx,ry,c){for(let j=-Math.floor(ry);j<=ry;j++){const w=Math.floor(rx*Math.sqrt(Math.max(0,1-j*j/((ry+.4)*(ry+.4)))));this.r(x-w,y+j,w*2+1,1,c)}}
  line(x,y,X,Y,c,w=1,gap=0){const n=Math.max(1,Math.round(Math.max(Math.abs(X-x),Math.abs(Y-y))));for(let i=0;i<=n;i++)if(!gap||i%(gap*2)<gap)this.r(x+(X-x)*i/n,y+(Y-y)*i/n,w,w,c)}
  text(s,x,y,c,big=1,align=.5,edge){s=(''+s).toUpperCase();const key=s;let b=this.cache[key];if(!b){const o=document.createElement('canvas'),q=o.getContext('2d',{willReadFrequently:true});q.font='8px Silkscreen';const w=Math.ceil(q.measureText(s).width)+2;o.width=w;o.height=10;q.font='8px Silkscreen';q.fillText(s,0,8);const d=q.getImageData(0,0,w,10).data;b={w:0,p:[]};for(let i=0;i<w*10;i++)if(d[i*4+3]>120){b.p.push([i%w,Math.floor(i/w)]);b.w=Math.max(b.w,i%w+1)}if(document.fonts.check('8px Silkscreen'))this.cache[key]=b}
    x=Math.round(x-b.w*big*align);if(edge)for(const[a,q]of b.p)this.r(x+a*big-1,y+q*big-1,big+2,big+2,edge);for(const[a,q]of b.p)this.r(x+a*big,y+q*big,big,big,c);return b.w*big}
  fair(y,t){// fair isle band: little balls and diamonds
    const s=['..###...','.#.#.#..','##.#.##.','#.###.#.','##.#.##.','.#.#.#..','..###...'];for(let x=0;x<this.W;x++)for(let j=0;j<7;j++){const q=(x-this.cx%16+160)%16;if(q<8?s[j][q]==='#':Math.abs(q-11)+Math.abs(j-3)<=3&&(q+j)%2===0)this.r(x,y+j,1,1,t)}}
  ground(g){
    const{W,H}=this,p=this.p,b=this.col[g.who];this.r(0,0,W,H,'navy');
    // the terrace: bobble hats and scarves, one jumps now and then
    const rows=Math.max(2,Math.ceil((this.head-13)/6)),row=this.head-1-rows*6;for(let j=0;j<rows;j++)for(let i=-1;i<W/9+1;i++){const x=i*9+j%2*4,h=(i*7+j*13+99)%5,up=((g.t*2.2+h*.7)%3<.35||g.marks.some(m=>m.kind==='kick'&&m.age<.8&&(h+Math.floor(m.age*6))%2))?1:0,y=row+j*6-up*2;const hat=[this.col[0],'gold',this.col[1],'cream','plum'][h];this.r(x+1,y+5,7,9,j%2?['plum','navy','dark','plum','black'][h]:'black');this.r(x+2,y+1,5,5,h%2?'skin':'skin2');this.r(x+2,y,5,2,hat);this.r(x+4,y-1,1,1,'cream');this.r(x+3,y+3,1,1,'black');this.r(x+5,y+3,1,1,'black');this.r(x+1,y+6,7,1,hat)}
    this.r(0,this.head,W,3,'cream');for(let x=0;x<W;x+=4)this.r(x,this.head+1,2,1,b);
    const y0=this.head+3;for(let x=0;x<W;x++){const q=Math.floor((x-this.cx+600)/14)%2;this.r(x,y0,1,H-y0,q?'grass':'grass2')}
    const L=(x,y,X,Y)=>{const a=this.X(x),e=this.X(X),c=this.Y(y),d=this.Y(Y);this.r(a,c,Math.max(1,e-a+1),Math.max(1,d-c+1),'cream')},{w,h}=RULES;L(-w,-h,w,-h);L(-w,h,w,h);L(-w,-h,-w,h);L(w,-h,w,h);L(0,-h,0,h);
    let px,py;for(let i=0;i<=60;i++){const a=i/60*6.2832,x=this.X(Math.cos(a)*6.6),y=this.Y(Math.sin(a)*6.6);if(i)this.line(px,py,x,y,'cream');px=x;py=y}
    for(const s of[-1,1])for(const[d,e]of[[12,12.5],[4.8,6.4]]){const a=Math.min(s*w,s*(w-d)),z=Math.max(s*w,s*(w-d));L(a,-e,z,-e);L(a,e,z,e);L(s*(w-d),-e,s*(w-d),e)}
    const yb=this.Y(h)+3;if(H-yb>10){this.r(0,yb,W,H-yb,'navy');this.r(0,yb,W,1,'cream');this.r(0,yb+1,W,1,b);for(let y=yb+3,n=0;y<H-5;y+=11,n++)this.fair(y,n%2?'gold':'cream')}}
  man(m,g){
    const x=this.X(m.x),y=this.Y(m.y),A=m.team===0,sh=A?'gold':'cream',st=A?'black':'plum',sk=m.id%3?'skin':'skin2',d=Math.cos(m.face)>=0?1:-1,run=Math.hypot(m.vx,m.vy)>1.5;
    this.disc(x,y,5,1,'dark');
    if(m.state==='down'){const e=d;this.r(x-5,y-5,10,5,sh);for(let i=-5;i<5;i+=4)this.r(x+i,y-5,2,5,st);this.r(e>0?x+5:x-9,y-6,5,6,sk);this.r(e>0?x+9:x-10,y-6,2,5,'black');this.line(x-e*5,y-4,x-e*11,y-7,st,2);this.line(x-e*5,y-1,x-e*11,y-1,st,2);this.r(x-e*12-1,y-9,3,3,'black');this.r(x-e*12-1,y-2,3,2,'black');const a=g.t*6;this.r(x+e*7+Math.cos(a)*4,y-10+Math.sin(a)*1.5,2,1,'gold');this.r(x+e*7-Math.cos(a)*4,y-10-Math.sin(a)*1.5,2,1,'cream');return}
    let s=run?Math.sin(m.step):0,l=run?Math.cos(m.step):0,f1=[-2+s*4,-Math.max(0,l)*3],f2=[2-s*4,-Math.max(0,-l)*3],lean=0;
    if(m.state==='wind'){const p=Math.min(1,m.st/m.wind*1.8);f1=[0,0];f2=[-m.dx*8*p-d,-m.dy*4*p-4*p];lean=-d}
    if(m.state==='kick'||m.hit&&g.t-m.hit<.3){f1=[-d*3,0];const k=m.state==='kick';f2=[(k?m.dx:d)*9,(k?m.dy*5:0)-4];lean=-d*2}
    const hy=y-8-(run?Math.round(Math.abs(l)):0);
    for(const[i,f]of[f1,f2].entries()){const hx=x+(i?1:-2);this.line(hx,hy,(hx+x+f[0])/2,(hy+y+f[1])/2-1,sk,2);this.line((hx+x+f[0])/2,(hy+y+f[1])/2-1,x+f[0],y+f[1]-1,st,2);this.r(x+f[0]-(d<0?2:0),y+f[1]-1,4,2,'black')}
    this.r(x-4,hy-2,8,4,A?'black':'plum');const t=x+Math.round(lean/2);this.r(t-4,hy-10,8,8,sh);if(A)for(let i=1;i<8;i+=3)this.r(t-4,hy-10+i,8,1,st);else this.r(t,hy-10,4,8,st);
    this.line(t-5,hy-9,t-6-s*2,hy-4,sh,2);this.line(t+4,hy-9,t+5-s*2,hy-4,sh,2);this.r(t-7-s*2,hy-4,2,2,sk);this.r(t+5-s*2,hy-4,2,2,sk);
    const e=x+lean;this.r(e-3,hy-17,7,7,sk);const hair=['black','wood','orange','grey','black'][m.id%5];this.r(e-3,hy-18,7,3,hair);this.r(d>0?e-3:e+3,hy-17,1,4,hair);if(m.id%4===1)this.r(e-3+(d>0?1:0),hy-12,6,2,hair);
    this.r(e+(d>0?0:-1)-(d<0?1:0),hy-14,1,2,'black');this.r(e+(d>0?3:1),hy-14,1,2,'black')}
  ball(g){const b=g.ball,x=this.X(b.x),y=this.Y(b.y)-4,c=this.col[g.who];this.disc(x,y+6,5,1,'dark');if(b.grace>0&&b.stun<=0&&Math.floor(g.t*8)%2){this.disc(x,y,4,4,'grass');}else{this.disc(x,y,6,6,'black');this.disc(x,y,5,5,'cream');for(let i=0;i<4;i++){const a=b.roll*.6*(b.vx<0?-1:1)+i*1.571;const X=Math.round(Math.cos(a)*4),Y=Math.round(Math.sin(a)*4);for(const[p,q]of[[0,0],[1,0],[0,1],[-1,0],[0,-1],[1,1],[-1,-1],[1,-1],[-1,1]])if((X+p)**2+(Y+q)**2<=28)this.r(x+X+p,y+Y+q,1,1,c)}}
    const l=Math.round(b.lx),v=Math.round(b.ly);for(const e of[-2,2]){this.r(x+e-1,y-3,3,4,'cream');this.r(x+e+(b.stun>0?0:l),y-1+Math.min(0,v),1,b.fear?2:2,'black')}if(b.fear||b.stun>0){this.r(x-1,y+2,3,2,'black')}else this.r(x-1,y+2,3,1,'black');
    if(b.fear&&b.stun<=0)for(const e of[-1,0,1])this.line(x+e*4,y-8,x+e*6,y-10,c)}
  draw(g){
    const{W,H}=this,b=this.col[g.who],q=g.words();this.ground(g);
    if(g.phase!=='done'){
      const T=g.trail;for(let i=1;i<T.length;i++)if(T[i].hot||i%2)if(g.t-T[i].t<(T[i].hot?1:.7))this.line(this.X(T[i-1].x),this.Y(T[i-1].y),this.X(T[i].x),this.Y(T[i].y),T[i].hot?'gold':b,T[i].hot?2:1);
      for(const m of g.men)if(m.state==='wind'){const L=11*Math.min(1,m.st/(m.wind*.6))+2,x=this.X(m.x+m.dx*2.4),y=this.Y(m.y+m.dy*2.4),X=this.X(m.x+m.dx*L),Y=this.Y(m.y+m.dy*L),a=Math.atan2(Y-y,X-x);this.line(x,y,X,Y,'orange',2,3);for(const e of[2.5,-2.5])this.line(X,Y,X+Math.cos(a+e)*5,Y+Math.sin(a+e)*5,'orange',2)}
      for(const m of g.marks)if(m.kind==='miss'&&m.age<.8)for(const e of[-1,1])this.line(this.X(m.x-m.dx*7-m.dy*e),this.Y(m.y-m.dy*7+m.dx*e),this.X(m.x-m.dx*3-m.dy*e),this.Y(m.y-m.dy*3+m.dx*e),'dark',1);
      for(const m of[...g.men,{b:1,y:g.ball.y}].sort((a,b)=>a.y-b.y))m.b?this.ball(g):this.man(m,g);
      for(const m of g.marks)if(m.kind==='kick'&&m.age<.7){const x=this.X(m.x),y=this.Y(m.y)-3,k=Math.min(1,m.age*8);for(let i=0;i<10;i++){const a=i*.628+.2;this.line(x+Math.cos(a)*7*k,y+Math.sin(a)*6*k,x+Math.cos(a)*(i%2?11:15)*k,y+Math.sin(a)*(i%2?9:13)*k,i%2?'gold':'cream',2)}this.text(['BOOT!','OOF!','THUMP!','OW!'][m.n],Math.max(40,Math.min(W-40,x)),Math.max(this.head+4,y-32),b,2,.5,'cream')}}
    // the score is knitted in along the top
    this.r(0,0,W,13,'navy');this.r(0,12,W,1,b);const tag=(i,s)=>{this.r(i?W-37:0,0,i?37:24,12,this.col[i]);this.text(s,i?W-3:3,1,'cream',1,i);if(g.who===i&&g.phase!=='done')this.r(i?W-37:0,10,i?37:24,1,'gold')};tag(0,q.names[0]);tag(1,q.names[1]);this.text(g.kicks[0],28,2,'cream',1,0);this.text(g.kicks[1],W-41,2,'cream',1,1);
    const big=this.head>=26;this.r(this.cx-13,0,27,big?17:13,b);this.r(this.cx-13,big?17:12,27,1,'cream');this.text(q.clock,this.cx+1,big?-4:2,'cream',big?2:1);this.text('Turn '+(g.turn+1),this.cx-17,2,'gold',1,1);this.text('of '+RULES.turns,this.cx+18,2,'gold',1,0);
    if(q.say&&g.phase!=='ready')this.say(q.say,g.phase==='done'?(g.winner()<0?'navy':this.col[g.winner()]):b,this.cy-8,g);
    if(g.phase==='ready'){// row by row off the needles
      const y=Math.round(Math.min(1,g.pt/1.25)*(H+4));if(y<H){this.r(0,y,W,H-y,b);for(let j=y+3;j<H;j+=16)this.r(0,j,W,5,'cream');for(let x=0;x<W;x+=3)this.r(x,y-1,2,3,'cream');this.r(0,y,W,1,'wood');this.r(0,y-1,W,1,'wood')}this.say(q.say,b,this.cy-8,g)}
    const t=this.gl;t.texImage2D(t.TEXTURE_2D,0,t.RGBA,t.RGBA,t.UNSIGNED_BYTE,this.lo);t.drawArrays(t.TRIANGLES,0,3)}
  say(s,c,y,g){this.r(0,y-7,this.W,31,c);this.r(0,y-9,this.W,1,'cream');this.r(0,y+25,this.W,1,'cream');this.text(s,this.cx,y-2,'cream',2);}
}
