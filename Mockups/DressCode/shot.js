// node shot.js <out> <scene> ...   pictures of a moment. SCENES below; W H S for size, HUD=1 to keep what is on screen.
const{chromium}=require('playwright'),path=require('path'),fs=require('fs');
const out=process.argv[2]||'/tmp/dc',list=process.argv.slice(3);fs.mkdirSync(out,{recursive:true});
const seen=new Set(),say=t=>{for(const l of/Shader Error/.test(t)?t.split('\n').filter(l=>/ERROR:|^> /.test(l)):[t.slice(0,300)])if(!seen.has(l)&&seen.size<14){seen.add(l);console.log(l.slice(0,240))}};
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--ignore-gpu-blocklist']}),p=await b.newPage({viewport:{width:+(process.env.W||1280),height:+(process.env.H||720)},deviceScaleFactor:+(process.env.S||1)});
p.on('console',m=>/error|warn|LOG/i.test(m.type()+m.text())&&!/net::ERR|deprecated|GPU stall/.test(m.text())&&say(m.text()));p.on('pageerror',e=>{console.log('PAGE',e.message,e.stack?.slice(0,500));process.exit(1)});await p.addInitScript('window.hold=true');
await p.goto('file://'+path.join(__dirname,'index.html'),{waitUntil:'domcontentloaded'});await p.waitForFunction(()=>window.mock,null,{timeout:30000});
if(!process.env.HUD)await p.addStyleTag({content:'body .ui{display:none!important}'});
// a scene is a json: {cast:[a,b],a:{state..},b:{..},cam:{ang,dist,h},t:[start,end]} ; both fighters are set directly
for(const f of list){const S=JSON.parse(f);await p.evaluate(S=>{const{view:v,game:g}=mock;v.lite=false;g.reset();g.intro=0;v.cast(...(S.cast||['tiger','crane']));v.fixed=S.cam||null;v.fx=[];const D=S.d||1;g.p[0].x=-D/2;g.p[1].x=D/2;g.p[0].bot=g.p[1].bot=null;if(S.bots){g.p[0].bot={skill:.7};g.p[1].bot={skill:.7}}
 const run=(n,r)=>{for(let i=0;i<n;i++){g.step(1/60);if(r!==0){v.time+=0;}mock.tick0(1/60,i===n-1)}};run(S.warm||3);const set=(p,q)=>{if(!q)return;if(q.attack)g.attack(p,q.attack);else if(q.take!==undefined){g.take(p,g.p[1-p.i]);p.v=q.take;g.p[1-p.i].v=q.take}else g.set(p,q.st,q);if(q.focus)p.focus=q.focus;if(q.downs)p.downs=q.downs};set(g.p[0],S.a);set(g.p[1],S.b);if(S.do)new Function('g','v',S.do)(g,v);run(Math.round((S.t||0)*60)+1)},S);
 await p.screenshot({path:path.join(out,(S.name||'shot')+'.jpg'),type:'jpeg',quality:90,timeout:120000})}
await b.close()})();
