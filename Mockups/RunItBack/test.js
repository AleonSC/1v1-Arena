// node test.js
const S = require('./sim.js'), assert = require('assert');
let n = 0; const ok = (what, x) => { assert(x, what); n++; };
const none = { mx: 0, mz: 0, jump: false, hold: false, slide: false, flip: false };
const run = (r, secs, pad) => { const ev = []; for (let i = 0; i < secs * 60; i++) { r.events.length = 0; r.step({ ...none, ...pad(i, r) }); ev.push(...r.events); } return ev.map(e => e.kind); };
const once = (i, at) => i === at;

// Every line of the computer's lands, on time, and could be copied without a fault.
for (const l of S.Lines) {
  const t = S.shoot(l);
  ok(l.name + ' lands: ' + t.moves.map(m => m.kind), t.good);
  ok(l.name + ' is short enough', t.length <= S.Rules.TapeLength);
  const r = new S.Runner(), d = new S.Driver(l), c = new S.Copy(t);
  const wait = Math.round(S.Rules.Lead * 0.5 * 60);
  for (let i = 0; i < 60 * 20 && !c.done; i++) { r.events.length = 0; r.step(i < wait ? none : d.pad(r)); c.step(r); }
  ok(l.name + ' copied by the same line scores ' + c.score, c.score >= 95);
  const s = new S.Copy(t), q = new S.Runner();
  for (let i = 0; i < 60 * 70 && !s.done; i++) { q.events.length = 0; q.step(none); s.step(q); }
  ok(l.name + ': standing still scores ' + s.score, s.done && s.score < 25);
  const k = new S.Copy(t), p = new S.Runner(); k.step(p);
  for (let i = 0; i < 20 && k.next < k.grades.length; i++) k.skip(p);
  ok(l.name + ': skipping never sticks', k.next === k.grades.length);
}
// Falls.
let r = new S.Runner(); r.reset({ x: 20, y: 4.2, z: -10, yaw: 0 });
ok('off the shed without a roll is a bail', run(r, 2, i => ({ mx: -1, jump: once(i, 5), hold: true })).includes('Bail'));
r = new S.Runner(); r.reset({ x: 20, y: 4.2, z: -10, yaw: 0 });
ok('with one it is not', (e => e.includes('Roll') && !e.includes('Bail'))(run(r, 2, (i, r) => ({ mx: -1, jump: once(i, 5), hold: true, slide: r.mode === 'air' && r.vy < -8 }))));
r = new S.Runner(); ok('a flip started too late is a bail', run(r, 1.5, i => ({ jump: once(i, 2), hold: true, flip: once(i, 28) })).includes('Bail'));
r = new S.Runner(); ok('a flip in time is not', !run(r, 1.5, i => ({ jump: once(i, 2), hold: true, flip: once(i, 6) })).includes('Bail'));
// Nobody gets stuck in anything or out of the yard, whatever they press.
let seed = 7; const rnd = () => (seed = seed * 16807 % 2147483647) / 2147483647;
for (let g = 0; g < 40; g++) {
  const r = new S.Runner(); let a = 0, hold = false;
  for (let i = 0; i < 60 * 40; i++) {
    if (i % 25 === 0) { a = rnd() * 6.3; hold = rnd() < 0.6; }
    r.events.length = 0; r.step({ mx: Math.sin(a), mz: Math.cos(a), hold, jump: hold && rnd() < 0.05, slide: rnd() < 0.02, flip: rnd() < 0.02 });
    if (!(isFinite(r.x + r.y + r.z) && Math.abs(r.x) < 24 && Math.abs(r.z) < 18 && r.y > -0.01 && r.y < 9)) assert(0, 'lost at ' + JSON.stringify(r.frame()));
    if (r.mode === 'run' && !r.free(r.x, r.y + 0.01, r.z)) assert(0, 'inside something ' + JSON.stringify(r.frame()));
  }
}
n++;
// The computer's copies: worse on a worn tape, and never stuck.
const mean = w => { let s = 0, k = 0; for (const l of S.Lines) { const t = S.shoot(l); for (let i = 0; i < 40; i++) { const m = new S.Mimic(t, w, rnd); for (let j = 0; j < 60 * 40 && !m.done; j++) m.step(); assert(m.done); s += m.copy.score; k++; } } return s / k; };
const [a, b, c] = [mean(0), mean(1), mean(2)];
ok('mimic ' + [a, b, c].map(Math.round), a > b && b > c && a > S.Rules.Pass);
console.log(n + ' checks passed; the computer scores ' + [a, b, c].map(Math.round).join(', ') + ' on a new, worn and wrecked tape');
