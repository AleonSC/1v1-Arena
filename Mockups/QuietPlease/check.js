// node check.js: bots play 60 matches; do they end, does nobody get stuck or walk through a shelf, is it fair, does she catch people?
require('./sim.js'); const { Rules, Hall, Game, Bot } = globalThis.Quiet; const N = +process.argv[2] || 60, sum = { wins: [0, 0, 0], out: 0, t: 0, shush: 0, books: 0, heard: 0, lunge: 0, stuck: 0, inside: 0 }, t0 = Date.now();
const bad = Hall.places.filter(p => Hall.far(p.sx, p.sz, Hall.desk.x, Hall.desk.z) > 1e3); if (bad.length) { console.log('unreachable shelves', bad.length); process.exitCode = 1; }
for (let k = 0; k < N; k++) {
  const g = new Game(k + 1), b = [new Bot(0, .6), new Bot(1, .6)], last = [0, 0], at = [[0, 0], [0, 0]];
  while (!g.over) { g.step(1 / 60, b.map(q => q.think(g, 1 / 60))); for (const m of g.men) { if (Math.hypot(m.x - at[m.i][0], m.z - at[m.i][1]) > .5 || m.out) { at[m.i] = [m.x, m.z]; last[m.i] = g.t; } if (g.t - last[m.i] > 20) { sum.stuck++; last[m.i] = g.t; console.log('stuck', k, m.i, m.x.toFixed(2), m.z.toFixed(2), m.mode, m.can, g.her.state); } if (Hall.rects.some(r => m.x > r.x0 + .02 && m.x < r.x1 - .02 && m.z > r.z0 + .02 && m.z < r.z1 - .02)) sum.inside++; } }
  sum.wins[g.over.winner < 0 ? 2 : g.over.winner]++; if (g.over.how === 'out') sum.out++; sum.t += g.t / N; for (const m of g.men) { sum.shush += m.shushes / N; sum.books += m.got.length / N; } for (const e of g.events) if (e.kind === 'heard') { sum.heard += 1 / N; if (e.lunge) sum.lunge += 1 / N; }
}
console.log(sum, ((Date.now() - t0) / 1000).toFixed(1) + ' s'); if (sum.stuck || sum.inside) process.exitCode = 1;
// standing still and holding your breath, she walks right past; breathing, she doesn't
for (const hold of [true, false]) { const g = new Game(5), m = g.men[0], h = g.her; m.x = -3.0; m.z = 6.6; m.breath = 1; h.x = -3.0; h.z = 2.2; h.state = 'seek'; h.tx = -3.0; h.tz = 7.4; h.score = 9; h.last = { t: 0 }; for (let i = 0; i < 300; i++) g.step(1 / 60, [{ hold }, {}]); console.log(hold ? 'holding' : 'breathing', m.shushes === (hold ? 0 : 1) ? 'ok' : 'WRONG'); if (m.shushes !== (hold ? 0 : 1)) process.exitCode = 1; }
