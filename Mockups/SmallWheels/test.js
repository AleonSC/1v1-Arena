// node test.js: a few rules, then the bots against each other
const { Rules, Park, Spots, S, Game, Brain, V } = require('./sim.js'), assert = require('assert');
const fly = (from, vel, hold, spot = -1) => { // throw rider 0 up and see what comes of it
  const g = new Game(), r = g.r[0]; r.pos = { ...from }; r.yaw = Math.atan2(vel.x, vel.z) * 180 / Math.PI; g.left = 50;
  g.leave(0, V(vel.x, 0, vel.z), { ...vel }, false, spot);
  for (let i = 0; i < 400; i++) g.step(hold(r, i), null);
  return g;
};
const up = V(0, 7, 6), at = V(7, .1, -5), kinds = g => g.events.filter(e => e.what === 'trick').map(e => e.kind);
let g = fly(at, up, (r, i) => ({ x: 0, y: 0, kick: i === 5 }));
assert.deepEqual(kinds(g), ['Kickflip', 'Air']); assert(g.r[0].score > 0);
g = fly(at, up, (r, i) => ({ x: 0, y: 0, kick: i === 5, shove: i === 9 }));
assert(kinds(g).includes('Tre flip') && !kinds(g).includes('Kickflip'), 'both at once is a tre flip');
g = fly(at, up, r => ({ x: 0, y: 0, grab: r.state === 'air' }));
assert(g.r[0].falls === 1 && g.r[0].score === 0, 'still holding on at the ground is a fall');
const plain = fly(at, up, (r, i) => ({ x: 0, y: 0, kick: i === 5 }), S.Pizza);
assert(plain.owner[S.Pizza] === 0, 'a banked combo paints its spot');
g = new Game(); g.owner[S.Pizza] = 1; g.add(0, 'Kickflip', 200, S.Pizza); assert(g.r[0].pot === 400, "the rival's spot counts double");
g = fly(at, up, (r, i) => ({ x: 0, y: 0, kick: i === 5, manual: r.state === 'ride' }));
assert(kinds(g).includes('Manual') && g.r[0].pot * g.r[0].times > plain.r[0].best, 'a manual keeps the combo open');

const play = (a, b, seed) => { const g = new Game(), A = new Brain(a, seed), B = new Brain(b, seed + 5e5); for (let i = 0; i < 9000 && !g.over; i++) g.step(A.think(g, 0), B.think(g, 1)); return g; };
for (const [a, b, n] of [[.5, .5, 200], [.9, .9, 200], [.5, .2, 60], [.9, .5, 60]]) {
  let won = 0, score = 0, falls = 0, seen = {}, tags = 0, stolen = 0;
  for (let i = 0; i < n; i++) {
    const g = play(a, b, i + 1); assert(g.over); won += g.winner === 0; score += g.r[0].score; falls += g.r[0].falls;
    for (const e of g.events) { if (e.what === 'trick' && !e.who) seen[e.kind] = (seen[e.kind] || 0) + 1; if (e.what === 'tag') { tags++; stolen += e.stolen; } }
    for (const r of g.r) assert(isFinite(r.pos.x + r.pos.y + r.pos.z));
  }
  console.log(`${a} v ${b}: first wins ${Math.round(100 * won / n)}%, ${Math.round(score / n)} points, ${(falls / n).toFixed(1)} falls, ${(tags / n).toFixed(1)} spots painted (${(stolen / n).toFixed(1)} stolen)`);
  if (a === .9 && b === .9) console.log(Object.entries(seen).map(([k, v]) => `${k} ${(v / n).toFixed(1)}`).join(', '));
}
console.log('ok');
