// node check.js: plays whole matches without a picture and checks that the rules hold and that dodging pays.
const{Game,RULES}=require('./game.js'),assert=require('assert');
const play=(seed,move)=>{const g=new Game(seed);let n=0;g.bot=move?move.bind(g):g.bot;while(g.phase!=='done'&&n++<60*240){g.step(1/60);assert(Math.abs(g.ball.x)<=RULES.w&&Math.abs(g.ball.y)<=RULES.h)}assert.equal(g.phase,'done');const v=g.winner();if(g.kicks[0]!==g.kicks[1])assert.equal(v,g.kicks[0]<g.kicks[1]?0:1);return(g.kicks[0]+g.kicks[1])/RULES.turns};
const mean=m=>{let s=0;for(let i=0;i<30;i++)s+=play(i*77+1,m);return s/30};
const still=mean(()=>[0,0,false]),run=mean(function(){const a=this.t*.7;return[Math.cos(a),Math.sin(a),false]}),bot=mean();
console.log('kicks a turn: standing still',still.toFixed(1),' running in circles',run.toFixed(1),' dodging bot',bot.toFixed(1));
assert(still>run&&run>bot&&bot>.5);
