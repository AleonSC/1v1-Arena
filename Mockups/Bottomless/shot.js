// node shot.js pictures   one picture of each look, without words on it
// node shot.js people     the players of each look, close up
// node shot.js check      do the drawn walls and the rules agree, and can every wall be passed?
const {chromium}=require('playwright'),path=require('path'),fs=require('fs');
(async()=>{const mode=process.argv[2]||'pictures',only=process.argv[3]?.split(','),b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--ignore-gpu-blocklist']});
const w=+(process.env.W||1280),h=+(process.env.H||720),p=await b.newPage({viewport:{width:w,height:h},deviceScaleFactor:+(process.env.S||1),reducedMotion:'reduce'});
p.on('console',m=>/error|ERROR|warn/i.test(m.type()+m.text())&&console.log(m.text().slice(0,900)));p.on('pageerror',e=>console.log('PAGE',e.message));
await p.goto('file://'+path.join(__dirname,'index.html'));await p.waitForFunction(()=>window.mock,null,{timeout:8000});
if(mode==='check'){console.log(await p.evaluate(()=>{const o={};for(const k in LOOKS){const g=new Game(LOOKS[k],0,11);let hits=0,n=0,by={};g.p[0].sloppy=0;g.p[1].sloppy=0;for(let i=0;i<120*240;i++){g.step(1/120);for(const e of g.events.splice(0))if(e.hit!==undefined){hits++;const w=g.walls.find(w=>w.holes.length&&!w.seen);if(w){w.seen=1;by[w.name]=(by[w.name]||0)+1}g.p[e.hit].hearts=3;g.p[e.hit].out=0;g.over=0}}o[k]={walls:g.count,depth:Math.round(g.d),hits,by}}
  // the picture's shape() against the rules' shape()
  const gl=mock.view.gl,T=THREE,rt=new T.WebGLRenderTarget(64,64,{type:T.FloatType}),m=new T.ShaderMaterial({glslVersion:T.GLSL3,uniforms:{k:{value:0},s:{value:new T.Vector4()}},vertexShader:'out vec2 u;void main(){u=position.xy*10.;gl_Position=vec4(position.xy,0.,1.);}',fragmentShader:'precision highp float;in vec2 u;out vec4 o;uniform int k;uniform vec4 s;'+SHAPES_GLSL+'void main(){o=vec4(shape(k,u,s.x,s.y,s.z,s.w));}'});
  const q=new T.Mesh(new T.PlaneGeometry(2,2),m),sc=new T.Scene();sc.add(q);const buf=new Float32Array(64*64*4);o.differ={};
  for(const k in KINDS){let bad=0;for(const s of[[3,.7,1,2.3],[5,-1.1,4,17.7],[8,.4,.2,55]]){m.uniforms.k.value=KINDS[k];m.uniforms.s.value.set(...s);gl.setRenderTarget(rt);gl.render(sc,new T.Camera());gl.readRenderTargetPixels(rt,0,0,64,64,buf);
    for(let y=0;y<64;y++)for(let x=0;x<64;x++){const a=shape(KINDS[k],(x+.5)/3.2-10,(y+.5)/3.2-10,...s);if(Math.abs(a-buf[(y*64+x)*4])>.02)bad++}}o.differ[k]=bad}
  return JSON.stringify(o,null,1)}))}
else{const dir=path.join(__dirname,'pictures');fs.mkdirSync(dir,{recursive:true});const T=(process.env.T||'9').split(',').map(Number),D=+(process.env.D||0),hud=process.env.HUD;
  if(!hud)await p.addStyleTag({content:'.dock,#say,.hud{display:none!important}'});
  let i=0;const close=mode==='people';for(const k of await p.evaluate(()=>Object.keys(LOOKS))){i++;if(only&&!only.includes(k))continue;for(const t of T){
    await p.evaluate(([k,t,D,near,close])=>{mock.pick(k);mock.view.lineup=close;const g=mock.game;g.seed=77;g.count=0;g.reset(D);g.p[0].sloppy=g.p[1].sloppy=0;mock.view.cx=undefined;for(let i=0;i<120*t;i++){g.step(1/120);if(i%4==0){mock.view.time+=1/30}}for(let i=0;i<20;i++){const v=mock.view;v.people(k).forEach((q,i)=>{q.lx+=(g.p[i].vx-q.lx)*.12;q.ly+=(g.p[i].vy-q.ly)*.12})}g.events=[];for(let i=0;i<600;i++){const w=g.walls.find(w=>w.d>g.d);if(w.d-g.d<near&&w.d-g.d>near-2)break;g.step(1/120)}mock.view.cx=undefined;if(close){mock.view.time=+t;g.d=60}mock.view.draw(g,k,0)},[k,t,D,+(process.env.NEAR||17),close]);
    await p.screenshot({path:path.join(process.env.OUT||dir,`${i}-${k}${close?'-people':''}${T.length>1?'-'+t:''}.jpg`),type:'jpeg',quality:90})}}}
await b.close()})();
