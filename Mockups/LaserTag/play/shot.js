// node shot.js <folder>   pictures of the menu and of a match, and a run through the real buttons
const{chromium}=require('playwright'),path=require('path');
(async()=>{const out=process.argv[2]||'.',b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--ignore-gpu-blocklist']}),err=[];
const open=async(w,h,o={})=>{const c=await b.newContext({viewport:{width:w,height:h},...o}),p=await c.newPage();p.on('pageerror',e=>err.push(e.message));p.on('console',m=>/error|warn/i.test(m.type())&&!/ERR_|GPU stall/.test(m.text())&&err.push(m.text().slice(0,300)));await p.addInitScript(()=>{self.KEEP=1});await p.goto('file://'+path.join(__dirname,'index.html'));await p.waitForFunction(()=>self.app);return p};
const run=(p,s)=>p.evaluate(s=>{for(let i=0;i<s*60;i++){const m=app.step(1/60);if(i>s*60-12)app.draw(1/60,m)}},s),snap=(p,n)=>p.screenshot({path:path.join(out,n+'.png')});
const p=await open(1600,900);await run(p,6);await snap(p,'menu');
await p.click('#go');await run(p,3.4);await snap(p,'start');
// Stand face to face, as in the picture that was picked
await p.evaluate(()=>{const g=app.game,[a,q]=g.p;app.bots[1].control=()=>({x:0,z:0,yaw:Math.PI-.12,pitch:0,fire:false});Object.assign(a,{x:-.6,z:13.9});Object.assign(q,{x:-.3,z:10.6,yaw:Math.PI});app.me.yaw=-.18;app.me.pitch=-.05});await run(p,.2);await snap(p,'near');
await p.evaluate(()=>{app.me.tap=1e9;const g=app.game;app.me.yaw=Math.atan2(-(g.p[1].x-g.p[0].x),-(g.p[1].z-g.p[0].z));g.p[0].cool=0});await run(p,1/20);await snap(p,'tag');console.log('score after a shot',await p.evaluate(()=>app.game.p.map(p=>p.score)+' '+app.game.p[0].power));
await p.evaluate(()=>{const g=app.game;g.p[0].out=2.4});await run(p,.1);await snap(p,'out');
await p.evaluate(()=>{app.show('pause')});await run(p,.1);await snap(p,'pause');await p.click('#resume');await p.evaluate(()=>{const g=app.game;g.p[0].out=0;g.time=.05;g.p[0].score=9});await run(p,.3);await p.waitForTimeout(1600);await run(p,.1);await snap(p,'end');
const m=await open(844,390,{hasTouch:true,isMobile:true});await run(m,1);await snap(m,'phone-menu');await m.tap('#go');await run(m,4);await snap(m,'phone');const v=await open(390,844,{hasTouch:true,isMobile:true});await run(v,1);await snap(v,'tall');
console.log(err.length?err:'no errors');await b.close()})();
