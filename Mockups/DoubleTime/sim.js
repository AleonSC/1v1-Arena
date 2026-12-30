// node sim.js: plays whole matches without a picture, to see how long they last and who wins.
const fs = require('fs'), vm = require('vm'), src = ['audio', 'rig', 'game'].map(f => fs.readFileSync(__dirname + '/' + f + '.js', 'utf8').replace("'use strict';", '')).join('\n');
vm.runInThisContext(src.replace('const POSE', 'var LOOKS={};for(const k in SONGS)LOOKS[k]={song:SONGS[k]};const POSE') + `
const HAND={ace:[.018,.0],good:[.04,.02],so:[.06,.05],bad:[.085,.12]};
for(const k in SONGS)for(const [lv,h] of [['easy','bad'],['easy','so'],['normal','so'],['normal','good'],['hard','good'],['hard','ace']]){let w=0,T=0,Tf=0,st=0,fa=0,ri=0,n=40;for(let s=1;s<=n;s++){
 let falls=0;const g=new Game(k,{seed:s*77,level:lv,on(w,r){if(w==='trip'&&r.me)falls++}});let t=0,E=new Map();while(!g.over&&t<200){t+=1/60;for(const q of [...g.me.notes])if(!q.done){if(!E.has(q)){const[a,b]=HAND[h];E.set(q,Math.random()<b?9:a*Math.sqrt(-2*Math.log(Math.random()+1e-9))*Math.cos(6.283*Math.random()))}const e=E.get(q);if(e<1&&t>=q.t+e)g.press(0,q.d||'fire',q.t+e)}g.update(t)}
 w+=g.over?.win?1:0;T+=t;st+=g.me.st.miss;fa+=falls;ri+=g.me.rings.reduce((a,b)=>a+b,0)/Math.max(1,g.me.rings.length)}
 if(!globalThis.quiet)console.log(k.padEnd(10),lv.padEnd(7),'you:'+h.padEnd(5),'win',(w/n*100).toFixed(0)+'%','secs',(T/n).toFixed(0),'misses',(st/n).toFixed(1),'falls',(fa/n).toFixed(1),'ring',(ri/n).toFixed(1))}`);
