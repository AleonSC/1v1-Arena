// node test.js
const P = require('./sim.js'), assert = require('assert'), R = P.Rules;
const dt = 1 / 120, idle = { x: 0, y: 0, rub: false }, up = { x: 900, y: 320, down: false };
const line = (a, b) => Array.from({ length: 21 }, (_, i) => [a[0] + (b[0] - a[0]) * i / 20, a[1] + (b[1] - a[1]) * i / 20]);
const ring = (x, y, r) => Array.from({ length: 25 }, (_, i) => [x + r * Math.cos(i / 24 * 6.28), y + r * Math.sin(i / 24 * 6.28)]);
const play = (g, s, run, pen = up) => { for (let t = 0; t < s; t += dt) P.step(g, dt, run, pen); };
const put = (g, kind, pts, age = 1) => g.strokes.push({ kind, pts, age });
const on = i => { const g = P.start(1); while (g.order[g.page] !== i) { g.phase = 'flip'; g.wait = 0; P.step(g, dt, idle, up); } g.pen.x = 900; g.pen.y = 320; return g; };
const tests = {
  'strokes are read as wall, hole or tangle'() {
    assert.equal(P.kindOf(line([0, 0], [150, 40])), 'wall'); assert.equal(P.kindOf(ring(100, 100, 30)), 'hole');
    assert.equal(P.kindOf(Array.from({ length: 10 }, (_, i) => [i % 2 * 50, i * 6])), 'mud');
    assert.equal(P.kindOf([[0, 0], [60, 0], [60, 60], [0, 60], [0, 4]]), 'hole');
  },
  'every sheet can be finished'() { P.Sheets.forEach((s, i) => { const g = on(i); assert(g.whole < 2500, 'sheet ' + i); }); },
  'a dry wall stops the runner, the eraser gets through'() {
    const g = on(1); put(g, 'wall', line([110, 240], [110, 400])); play(g, 1, { x: 1, y: 0 }); assert(g.run.x < 101);
    play(g, 2.5, { x: 1, y: 0, rub: true }); assert(g.run.x > 125); assert(g.rubber < 100);
  },
  'a fresh wall lets you slip past'() { const g = on(1); put(g, 'wall', line([95, 240], [95, 400]), 0); play(g, .3, { x: 1, y: 0 }); assert(g.run.x > 100); },
  'printed lines cannot be rubbed out'() { const g = on(0); play(g, 3, { x: 1, y: 0, rub: true }); assert(g.run.x < 240); },
  'a hole sends you back to the start'() {
    const g = on(1); put(g, 'hole', ring(150, 320, 30)); play(g, .5, { x: 1, y: 0 }); assert(g.run.fall > 0); play(g, 1.1, idle); assert.equal(g.run.x, 70);
  },
  'a tangle slows you down'() { const g = on(1); put(g, 'mud', line([70, 320], [200, 320])); play(g, .5, { x: 1, y: 0 }); assert(g.run.x < 110); },
  'touching the pencil snaps the lead'() {
    const g = on(1), r = g.run; r.x = 300; r.y = 330; g.pen.x = 420; g.pen.y = 330; play(g, .1, idle, { x: 420, y: 330, down: true }); assert(g.draft);
    play(g, .3, idle, { x: 300, y: 330, down: true }); assert(g.pen.snapped > 0); assert(!g.draft); assert.equal(g.strokes.length, 0);
  },
  'drawings smudge away'() { const g = on(1); put(g, 'wall', line([200, 0], [200, 90])); play(g, R.wallLife, idle); assert.equal(g.strokes.length, 0); },
  'nothing can be drawn on the start or the corner'() { const g = on(1); g.pen.x = 965; g.pen.y = 35; play(g, .2, idle, { x: 965, y: 35, down: true }); assert(!g.draft); }
};
// Bots against each other, spread over a few processes.
function bots(from, to) {
  const all = { free: 0, hard: 0, lo: 99, hi: 0, stuck: 0, count: {} };
  for (let s = from; s <= to; s++) for (const pencil of [0, 1]) {
    const g = P.start(s), a = P.runBot(), b = P.penBot(s); let held = 0, seen = 0;
    while (g.phase !== 'over') {
      P.step(g, dt, a(g), pencil ? b(g) : up); assert(isFinite(g.run.x + g.run.y));
      for (const e of g.events) all.count[e] = (all.count[e] || 0) + 1; g.events = [];
      const v = P.score(g); held = v > seen + .001 ? 0 : held + dt; seen = v; all.stuck = Math.max(all.stuck, held);
    }
    const v = P.score(g); all[pencil ? 'hard' : 'free'] += v; if (pencil) { all.lo = Math.min(all.lo, v); all.hi = Math.max(all.hi, v); }
  }
  return all;
}
if (process.argv[2] === 'bots') { console.log(JSON.stringify(bots(+process.argv[3], +process.argv[4]))); process.exit(); }
let bad = 0;
for (const [name, f] of Object.entries(tests)) try { f(); console.log('ok ', name); } catch (e) { bad++; console.log('BAD', name, '\n   ', e.message); }
const { execFile } = require('child_process'), n = 40;
Promise.all([0, 1, 2, 3].map(i => new Promise((yes, no) => execFile(process.execPath, [__filename, 'bots', i * n / 4 + 1, (i + 1) * n / 4], (e, out) => e ? no(e) : yes(JSON.parse(out)))))).then(parts => {
  const sum = k => parts.reduce((s, p) => s + p[k], 0), free = sum('free') / n, hard = sum('hard') / n, stuck = Math.max(...parts.map(p => p.stuck)), count = {};
  for (const p of parts) for (const k in p.count) count[k] = (count[k] || 0) + p.count[k];
  console.log(`    sheets in ${R.turn} s: ${free.toFixed(1)} alone, ${hard.toFixed(1)} against the pencil (${Math.min(...parts.map(p => p.lo)).toFixed(1)} to ${Math.max(...parts.map(p => p.hi)).toFixed(1)}), longest without progress ${stuck.toFixed(0)} s`, count);
  assert(stuck < 40, 'a bot got stuck'); assert(hard < free * .8 && hard > 1, 'the pencil matters too little or too much');
  console.log('ok  bots get round, with and without a pencil in the way');
}).catch(e => { bad++; console.log('BAD bots\n   ', e.message); }).then(() => process.exit(bad ? 1 : 0));
