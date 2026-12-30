// node shot.js [page]    checks the cutscene and takes one picture of every shot, into pictures/. Needs Playwright. OUT, W and H change where and how big.
// page is index.html here unless you name another, such as the built file.
const {chromium}=require('playwright'),path=require('path'),out=process.env.OUT||path.join(__dirname,'pictures'),page=path.resolve(process.argv[2]||path.join(__dirname,'index.html'));
const AT=[['1-street',1.62],['2-fallen',4.25],['3-you',6.2],['4-rival',9.02],['5-shot',10.45],['6-cover',11.28],['7-title',14.6],['8-round',18]];
(async()=>{const b=await chromium.launch(),p=await b.newPage({viewport:{width:+(process.env.W||1280),height:+(process.env.H||720)}}),bad=[];
p.on('pageerror',e=>bad.push(e.stack));p.on('console',m=>m.type()==='error'&&bad.push(m.text()));
await p.goto('file://'+page);await p.waitForFunction('self.app&&app.ready',null,{timeout:60000});await p.evaluate("app.freeze=true;document.getElementById('gate').hidden=true");
for(const[n,t]of AT){await p.evaluate(t=>app.seek(t),t);await p.locator('#stage').screenshot({path:path.join(out,n+'.jpg'),type:'jpeg',quality:80})}
console.log(bad.length?'WRONG: '+bad.join('\n'):'all fine');await b.close();process.exitCode=bad.length?1:0})();
