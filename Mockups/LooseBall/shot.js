// node shot.js             a picture of each look into pictures/
// LOOK=knit T=3,9 OUT=/tmp/x W=700 H=500 node shot.js    one look, at other moments and sizes
const{chromium}=require('playwright'),path=require('path'),fs=require('fs');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--ignore-gpu-blocklist']}),e=process.env,p=await b.newPage({viewport:{width:+(e.W||1280),height:+(e.H||790)},deviceScaleFactor:+(e.S||2)});
p.on('console',m=>/error/.test(m.type())&&console.log(m.text().slice(0,600)));p.on('pageerror',x=>console.log('PAGE',x.stack));
await p.goto('file://'+path.join(__dirname,'index.html'));await p.waitForFunction(()=>window.mock);await p.evaluate(()=>document.fonts.ready);await p.waitForTimeout(1500);
const out=e.OUT||path.join(__dirname,'pictures');fs.mkdirSync(out,{recursive:true});const T=(e.T||'kick').split(',');let n=0;
for(const k of await p.evaluate(()=>mock.keys)){n++;if(e.LOOK&&!e.LOOK.split(',').includes(k))continue;for(const t of T){
  await p.evaluate(([k,t,seed])=>{mock.stop=true;mock.pick(k);const g=mock.game;g.seed=seed;g.reset();const run=f=>{let i=0;while(!f()&&i++<9000)g.step(1/60)};
    if(t==='kick')run(()=>g.turn===2&&g.clock<14&&g.marks.some(m=>m.kind==='kick'&&m.age>.14&&m.age<.2)&&g.men.some(m=>m.state==='wind'||m.state==='down'));
    else if(t==='wind')run(()=>g.turn===2&&g.clock<13&&g.men.filter(m=>m.state==='wind'&&m.st>.38&&Math.hypot(m.x-g.ball.x,m.y-g.ball.y)<11&&m.y<g.ball.y+2).length>=2);
    else if(t==='wipe')run(()=>g.phase==='over'&&g.pt>1.5);else if(t==='ready')run(()=>g.turn===1&&g.phase==='ready'&&g.pt>.8);else if(t==='done')run(()=>g.phase==='done');else for(let i=0;i<t*60;i++)g.step(1/60);
    const v=mock.view;v.key='';for(const m of g.marks)m.done=0;v.draw(g,0);v.draw(g,1/60);mock.words()},[k,t,+(e.SEED||77)]);
  if(e.BARE)await p.addStyleTag({content:'footer{display:none!important}'});
  await p.screenshot({path:path.join(out,`${n}-${k}${T.length>1||e.OUT?'-'+t:''}.jpg`),type:'jpeg',quality:88})}}
await b.close()})();
