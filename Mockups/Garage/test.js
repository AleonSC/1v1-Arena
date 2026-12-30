// node test.js: is it still pool? Rolls, bounces, the rules, and forty whole games of the bot against itself.
const assert = require('assert'), { Pool, TABLE: T } = require('./pool.js'), { HL, HW, R } = T;
const only = (...keep) => { const p = new Pool(1); for (const b of p.balls) if (b.n && !keep.includes(b.n)) b.gone = true; p.opening = false; p.hand = false; return p }, at = (p, n, x, y) => Object.assign(p.balls[n], { x, y }), go = p => { let t = 0; while (p.moving && t < 40) { p.run(.05); t += .05 } assert(t < 40, 'never stops'); return t };
{ const p = only(); at(p, 0, -.6, 0); p.strike(0, .3); const v0 = p.balls[0].vx; let t = 0; while (t < .5) { p.run(.01); t += .01 } const c = p.balls[0]; assert(Math.abs(c.wy * R - c.vx) < 1e-6, 'should roll by now'); assert(Math.abs(c.vx / v0 - 5 / 7) < .06, 'sliding turns into rolling at 5/7: ' + c.vx / v0) }
{ const p = only(1); at(p, 0, -.3, 0); at(p, 1, 0, 0); p.strike(0, .35, 0, -1); go(p); const back = p.balls[0].x; const q = only(1); at(q, 0, -.3, 0); at(q, 1, 0, 0); q.strike(0, .35, 0, 1); go(q); assert(back < -.36, 'backspin comes back: ' + back); assert(q.balls[0].gone || q.balls[0].x > .04, 'topspin follows') }
{ const end = sx => { const p = only(); at(p, 0, 0, 0); p.strike(-Math.PI / 2 + .35, .4, sx, 0); let t = 0, y = 0; while (p.balls[0].vy <= 0) p.run(.005); return p.balls[0].vx }; assert(Math.abs(end(1) - end(-1)) > .3, 'side spin bends it off the cushion') }
{ const p = only(1, 9); at(p, 0, .5, .1); at(p, 1, .8, .32); at(p, 9, -.9, 0); const q = T.HOLES[2], d = Math.hypot(q.x - .8, q.y - .32), gx = .8 - (q.x - .8) / d * 2 * R, gy = .32 - (q.y - .32) / d * 2 * R; p.strike(Math.atan2(gy - .1, gx - .5), .3); go(p); assert(p.balls[1].gone, 'into the corner'); assert.equal(p.group[0], 0); assert.equal(p.turn, 0) }
{ const p = only(1, 9); p.group = [0, 1]; at(p, 0, 0, 0); at(p, 9, .3, 0); at(p, 1, -.5, .3); p.strike(0, .3); go(p); assert(p.said.foul && p.turn === 1 && p.hand, 'wrong ball first') }
{ const p = only(8, 9); p.group = [0, 1]; at(p, 8, 0, .3); at(p, 0, 0, .16); at(p, 9, -.9, 0); p.strike(Math.PI / 2, .3, 0, -.45); go(p); assert.equal(p.winner, 0, 'the eight, last') }
{ const p = only(1, 8, 9); p.group = [0, 1]; at(p, 8, 0, .3); at(p, 0, 0, .16); at(p, 9, -.9, 0); at(p, 1, .5, 0); p.strike(Math.PI / 2, .3, 0, -.45); go(p); assert.equal(p.winner, 1, 'the eight, too early') }
const SKILL = +process.argv[4] || .3, from = +process.argv[2] || 0, many = +process.argv[3] || 40; let shots = 0, wins = [0, 0], fouls = 0, slow = 0, potted = 0, long = 0;
for (let s = from; s < from + many; s++) {
  const p = new Pool(s + 1); let n = 0; p.turn = s % 2;
  while (p.winner === null) {
    const t = Date.now(), a = p.think(SKILL); slow = Math.max(slow, Date.now() - t); p.strike(a.way, a.power, a.sx, a.sy); const before = p.balls.filter(b => b.gone).length; long = Math.max(long, go(p)); potted += p.balls.filter(b => b.gone).length > before; if (p.said.foul) fouls++;
    for (const b of p.balls) assert(b.gone || Math.abs(b.x) < HL + .04 && Math.abs(b.y) < HW + .04, `ball ${b.n} lies outside: ${b.x} ${b.y}`); assert(++n < 250, 'never ends');
  }
  shots += n; wins[p.winner]++;
}
console.log(`ok. ${many} games, ${(shots / many).toFixed(0)} shots each, ${(100 * potted / shots).toFixed(0)}% of them pot something, ${(100 * fouls / shots).toFixed(0)}% are fouls, wins ${wins}; longest shot ${long.toFixed(1)} s, slowest thought ${slow} ms`);
