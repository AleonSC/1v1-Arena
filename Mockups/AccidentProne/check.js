// node check.js [mornings]: the computer against itself, and against people with one habit each.
require('./sim.js'); const { Game, Sleeper, Reaper, R, ROOMS } = PRONE, N = +process.argv[2] || 1500, D = 1 / 60;
const rows = { 'the same': [{}, {}], 'you never look round': [{ sharp: 0, check: 0 }, {}], 'you only trust your eyes': [{ sharp: 0, check: 1 }, {}], 'you only watch the shiny thing': [{ sharp: .9, check: 0 }, {}], 'you do everything right': [{ sharp: 1, check: 1 }, {}], 'Death does nothing': [{}, 0], 'Death is slow': [{}, { slow: 1 }], 'Death never nudges behind you': [{}, { bold: 0 }], 'Death always does': [{}, { bold: 3 }] };
for (const [name, [a, b]] of Object.entries(rows)) {
  const how = { out: 0, dead: 0, late: 0 }; let T = 0, ch = 0, used = 0, by = {};
  for (let s = 1; s <= N; s++) { const g = new Game(s), y = new Sleeper(s, a), d = b && new Reaper(s, b); while (!g.over) { y.think(g, D); if (d) d.think(g, D); g.step(D); } how[g.over.how]++; if (g.over.how === 'out') T += g.t; ch += g.over.chores; used += R.NUDGES - g.death.left; if (g.over.thing) by[g.over.thing] = (by[g.over.thing] || 0) + 1; }
  console.log(name.padEnd(32), Object.entries(how).map(([k, v]) => `${k} ${(v / N * 100).toFixed(0)}%`.padEnd(10)).join(' '), `| out after ${(T / (how.out || 1)).toFixed(0)} of ${R.DAY} s, chores ${(ch / N).toFixed(1)}, nudges ${(used / N).toFixed(1)}`, name === 'the same' ? Object.entries(by).map(([k, v]) => k + ' ' + Math.round(v / how.dead * 100)).join(' ') : '');
}
