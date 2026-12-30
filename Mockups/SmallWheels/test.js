// node test.js: a few rules, then the bots against each other
const { Rules, Park, Spots, Game, Brain, Flick, V } = require('./sim.js'), assert = require('assert');
const spot = n => Spots.findIndex(s => s.name === n), kinds = g => g.events.filter(e => e.what === 'trick').map(e => e.kind);
const fly = (hold, from = -1, steps = 300) => { // throw rider 0 up over the bed and see what comes of it
  const g = new Game(), r = g.r[0]; r.pos = V(14, 8.1, 20); r.yaw = 90; r.back = Park.Tops.find(t => t.id === 'bed'); r.far = 100;
  r.held = hold(r, 0);
  g.leave(0, V(6, 0, 0), V(6, 7, 0), false, from);
  for (let i = 0; i < steps; i++) g.step(hold(r, i), null);
  return g;
}, idle = { x: 0, y: -1 };
let g = fly((r, i) => ({ ...idle, y: 0, kick: i === 5 }), -1, 180);
assert.deepEqual(kinds(g), ['Kickflip', 'Air']);
g = fly((r, i) => ({ x: 0, y: 0, kick: i === 5, shove: i === 9 }), -1, 180);
assert(kinds(g).includes('Tre flip') && !kinds(g).includes('Kickflip'), 'both at once is a tre flip');
// Steering in the air shifts the landing a little and never turns the hand round
const land = x => { const at = fly(() => ({ x, y: 0 }), -1, 70).r[0]; assert(at.falls === 0); return at; };
assert(Math.abs(land(0).pos.z - 20) < .01 && land(1).pos.z < 18.5 && land(1).pos.z > 14, 'steering in the air');
// Flicks, as a list of where the stick goes, a sixtieth of a second each
const flick = (...way) => { const f = new Flick(), got = []; for (const [x, y] of way) { const o = f.step(x, y, 1 / 60); if (o.jump) got.push('ollie'); if (o.kick) got.push(o.kick > 0 ? 'kick' : 'heel'); if (o.shove) got.push('shove'); if (o.manual) got.push('manual'); } return got.join(); }, set = Array(12).fill([0, -1]), rest = Array(9).fill([0, 0]);
assert.equal(flick(...set, [0, -.2], [0, .6], [0, 1], [0, 1], ...rest), 'ollie');
assert.equal(flick(...set, [-.3, -.2], [-.6, .6], [-.7, .7], ...rest), 'kick'); assert.equal(flick(...set, [.6, .6], [.7, .7], ...rest), 'heel');
assert.equal(flick(...set, [.6, -.7], [.95, -.2], [1, 0], ...rest), 'shove'); assert.equal(flick(...set, [-.7, -.7], [-1, 0], [-.8, .6], [-.2, 1], ...rest), 'shove,kick');
assert.equal(flick(...set, ...rest), '', 'letting go is no trick'); assert.equal(flick([0, .5], [0, 1], [0, 1], ...rest), 'ollie'); assert(flick(...Array(12).fill([0, -.35])).startsWith('manual'));
// It rolls on its pushes
{ const g = new Game(), r = g.r[0]; for (let i = 0; i < 60; i++) g.step({ x: 0, y: 0 }, null); assert(r.speed === 0); for (let i = 0; i < 90; i++) g.step({ x: 0, y: 1 }, null); assert(r.speed > 8); }
// Rotating: a tap is a half turn, holding is a full one if there's room, never more, and it always squares up
let most = 0; const turn = hold => { most = 0; return fly((r, i) => { most = Math.max(most, Math.abs(r.spin)); return { x: 0, y: 0, turn: hold(i) }; }, -1, 180); };
g = turn(i => i > 4 && i < 8 ? 1 : 0); assert(kinds(g).includes('180') && g.r[0].fakie && most === 180);
g = turn(() => -1); assert(kinds(g).includes('360') && !g.r[0].fakie && most === 360 && g.r[0].falls === 0);
// One button on flat ground is an ollie and a kickflip, and it goes at once
const flat = hold => { const g = new Game(), r = g.r[0]; Object.assign(r, { pos: V(14, 8, 20), yaw: 90, speed: 8, back: Park.Tops.find(t => t.id === 'bed'), far: 100 }); for (let i = 0; i < 90; i++) { g.step(hold(i), null); if (i === 11) assert(r.state === 'air'); } return g; };
g = flat(i => ({ x: 0, y: 0, kick: i === 10 })); assert(kinds(g).includes('Kickflip') && g.r[0].falls === 0);
flat(i => ({ x: 0, y: 0, jump: i >= 10 }));
g = flat(i => ({ x: 0, y: 0, turn: i === 10 ? 1 : 0 })); assert(kinds(g).includes('180') && g.r[0].falls === 0, 'a tap on the ground');
// An ollie just after the edge still counts
g = new Game(); Object.assign(g.r[0], { pos: V(-47, 18.8, 15.4), yaw: 0, speed: 9 }); let up = 0; for (let i = 0; i < 40; i++) { g.step({ x: 0, y: 0, jump: g.r[0].state === 'air' }, null); up = Math.max(up, g.r[0].hopped); } assert(up);
g = fly(r => ({ x: 0, y: 0, grab: r.state === 'air' }), -1, 120);
assert(g.r[0].falls === 1 && g.r[0].score === 0, 'still holding on at the ground is a fall');
g = new Game(); g.owner[spot('pillow')] = 1; g.add(0, 'Kickflip', 200, spot('pillow')); assert(g.r[0].pot === 400, "the rival's things count double");
// The floor sends you back to where you were
g = new Game(); Object.assign(g.r[0], { pos: V(-49, 24, -20), yaw: 270, speed: 8, back: Park.Tops[0] });
let off = false; for (let i = 0; i < 400; i++) { g.step({ x: 0, y: 0 }, null); if (g.r[0].state === 'off') off = true; else if (off) break; }
assert(off && g.r[0].state === 'ride' && Park.top(g.r[0].pos.x, g.r[0].pos.z).id === 'case');
// Only somebody who gets there can win
g = new Game(); g.r[1].score = 99999; g.finish(0); assert(g.left === Rules.After); g.left = Rules.Dt / 2; g.step(null, null); assert(g.over && g.winner === 0);
for (let s = 0; s < Park.Long; s += 3) assert(Math.abs(Park.along(Park.way(s), s) - s) < .5);

const play = (a, b, seed) => { const g = new Game(), A = new Brain(a, seed), B = new Brain(b, seed + 5e5); for (let i = 0; i < 9000 && !g.over; i++) g.step(A.think(g, 0), B.think(g, 1)); return g; };
for (const [a, b, n] of [[.5, .5, 160], [.9, .9, 200], [.5, .2, 60], [.9, .5, 60]]) {
  let won = 0, sum = { score: 0, extra: 0, falls: 0, took: 0, done: 0 }, seen = {};
  for (let i = 0; i < n; i++) {
    const g = play(a, b, i + 1); assert(g.over); won += g.winner === 0; for (const k in sum) sum[k] += +g.r[0][k];
    for (const e of g.events) if (e.what === 'trick') seen[e.kind] = (seen[e.kind] || 0) + 1 / n / 2;
  }
  for (const k in sum) sum[k] /= n;
  console.log(`${a} v ${b}: first wins ${Math.round(100 * won / n)}%, home ${Math.round(sum.done * 100)}% in ${Math.round(sum.took)} s, ${Math.round(sum.score)} points (${Math.round(sum.extra)} for time), ${sum.falls.toFixed(1)} falls`);
  if (a === .9 && b === .9) console.log(Object.entries(seen).map(([k, v]) => `${k} ${v.toFixed(1)}`).join(', '));
}
console.log('ok');
