// node shot.js [name ...]   takes the pictures in pictures/ again. OUT=folder  S=1 for small ones
const{chromium}=require('playwright'),path=require('path'),fs=require('fs'),out=process.env.OUT||path.join(__dirname,'pictures');fs.mkdirSync(out,{recursive:true});
const A=['fighter','rogue','cleric'],B=['wizard','ranger','fighter'];
// bots play until something happens; the picture is taken a moment into it
const until=(seed,t,into,more,picks=[A,B])=>({bots:1,picks,seed,t,into,more});
const SHOTS={'1-pick':{pick:['rogue','wizard']},'2-your-turn':{hover:1},
'3-the-gap':until(3,'push',.42,'e.pit'),'4-fireball':until(8,'blast',.9,"e.with==='fireball'&&game.n===0",[['wizard','rogue','ranger'],['wizard','cleric','fighter']]),'5-six-chests':until(4,'mimic',.3),
'6-it-wakes':until(6,'wake',.75),'7-breath':until(6,'blast',.72,"e.with==='breath'"),'8-loot':{end:1,bots:1,picks:[A,B],seed:21}};
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--ignore-gpu-blocklist']});
const one=async name=>{const s=SHOTS[name],p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:+(process.env.S||2)});p.on('pageerror',e=>console.log(name,e.stack));await p.addInitScript('window.hold=true');await p.goto('file://'+path.join(__dirname,'index.html')+'?clock=0&still'+(s.bots?'&bots':''));await p.waitForFunction(()=>window.mock);
  const r=await p.evaluate(async([s,A,B])=>{const go=async(dt,n)=>{for(let i=0;i<n;i++){mock.step(dt);for(let k=0;k<8;k++)await 0}};
    if(s.pick){s.pick.forEach(mock.toggle);await go(1/30,40);return'pick'}
    if(s.hover){mock.start([['fighter','rogue','cleric'],['wizard','ranger','fighter']],true,14);for(let i=0;i<400&&!mock.mine;i++)await go(1/30,1);const g=mock.game,u=g.now,f=g.foes(u).filter(f=>f.side===2).sort((a,b)=>Rules.dist(a,u)-Rules.dist(b,u))[0],q=mock.view.at(f.x-11,.8,f.y-7);document.querySelector('#card').classList.remove('on');Object.assign(mock.mouse,{x:q.x,y:q.y,over:true,moved:true});await go(1/30,12);document.querySelector('#hint').hidden=true;return u.name+' at '+f.name}
    mock.start(s.picks,false,s.seed);const v=mock.view,test=s.more?new Function('e','game','return '+s.more):()=>true;
    for(let n=0;n<60000;n++){v.speed=mock.playing&&mock.playing.t===s.t?1:6;const was=mock.playing;await go(1/30,1);const e=mock.playing;if(s.end){if(mock.state==='done'){v.speed=1;await go(1/30,60);return'done'}continue}
      if(e&&e!==was&&e.t===s.t&&test(e,mock.game)){v.speed=1;await go(1/60,Math.round(s.into*60));return e.t}}return'never happened'},[s,A,B]);
  await p.evaluate(()=>document.querySelector('#card').classList.remove('on'));await p.waitForTimeout(450);await p.evaluate(()=>mock.state==='pick'?mock.step(0):mock.draw());await p.screenshot({path:path.join(out,name+'.jpg'),type:'jpeg',quality:86});console.log(name,r);await p.close()};
const L=process.argv.slice(2).length?process.argv.slice(2):Object.keys(SHOTS);for(let i=0;i<L.length;i+=4)await Promise.all(L.slice(i,i+4).map(one));await b.close()})();
