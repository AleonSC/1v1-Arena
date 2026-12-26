'use strict';
// node test.js [words]: checks the rules without a screen. Every strike goes through the cursor, like a player's.
const { Rules, Body, Hinges, KNEE, WRIST, SHOULDER, HEAD, Duel, Bot, Stroke, V, clamp, pass } = require('./sim.js').Sword3D;
const assert = require('assert'), only = process.argv.slice(2).join(' ');
let failed = 0;
const test = (name, f) => { if (only && !name.includes(only)) return; try { const r = f(); console.log('ok   ' + name + (r ? '  (' + r + ')' : '')); } catch (e) { failed++; console.log('FAIL ' + name + '\n     ' + e.message); } };
const deg = v => (v * 180 / Math.PI).toFixed(0) + '°', part = name => Body.findIndex(b => b.label === name);
const mid = (f, n) => V.mix(f.parts[n].a, f.parts[n].b, 0.5), deep = r => r.wounds.reduce((s, w) => s + w.depth, 0);

/** One strike at somebody who holds still, `gap` away. ready and go give the cursor, over time. */
function strike(gap, ready, go, { time = 0.6, foe = () => {}, reach = true, lunge = false, setup } = {}) {
  const d = new Duel(gap), [a, b] = d.fighters; setup?.(a, b);
  const run = (secs, f, out) => { for (let t = 0; t < secs; t += Rules.step) { a.input.aim = f(a, b, t); a.input.reach = out; if (lunge && out && t === 0) a.input.lunge = true; b.input.aim = [1.2, 0.1]; foe(b, a); d.step(); } };
  run(0.6, ready, false); d.events.length = 0; run(time, go, reach);
  return { d, a, b, wounds: b.wounds, events: d.events };
}
const thrust = name => [(a, b) => a.cover(mid(b, part(name))), (a, b) => a.cover(mid(b, part(name)))];
/** A cut through a part, coming from (x, y) of it on the screen, `quick` seconds from one side to the other. */
const cut = (name, x, y, quick = 0.06) => { const at = (a, b, k) => { const c = a.cover(mid(b, part(name))); return [c[0] + x * k, c[1] + y * k]; };
  return [(a, b) => at(a, b, 0.6), (a, b, t) => at(a, b, 0.6 - 1.2 * Math.min(1, t / quick))]; };
const best = r => r.wounds.slice().sort((p, q) => q.depth - p.depth)[0];
const say = w => w ? `${w.kind} ${w.part} ${w.speed.toFixed(1)} m/s ${(w.depth * 100).toFixed(1)} cm${w.found.length ? ': ' + w.found.join('; ') : ''}` : 'nothing';
module.exports = { strike, thrust, cut, say, mid, part, best };

if (require.main === module) {
  test('steering: the point of the sword goes under the cursor', () => {
    let worst = 0;
    for (const aim of [[0, 0], [0.3, 0.15], [-0.4, 0.3], [0.1, 0.35], [0.3, -0.25], [-0.5, -0.1]]) for (const reach of [false, true]) {
      const d = new Duel(8), a = d.fighters[0]; for (let i = 0; i < 700; i++) { a.input.aim = aim; a.input.reach = reach; d.step(); }
      const c = a.cover(a.tip()); worst = Math.max(worst, Math.hypot(c[0] - aim[0], c[1] - aim[1]) * 540 / Math.tan(0.506));
    }
    assert(worst < 45, `${worst.toFixed(0)} pixels off`); return `within ${worst.toFixed(0)} pixels on a 1080 screen`;
  });
  test('steering: a thrust hits the part under the cursor', () => {
    const want = ['head', 'neck', 'chest', 'belly', 'right thigh', 'left thigh', 'right upper arm', 'left upper arm'];
    const got = want.map(n => strike(1.4, ...thrust(n)).wounds.map(w => w.part));
    got.forEach((g, i) => assert(g.includes(want[i]), `${want[i]} expected, got ${g.join(', ') || 'nothing'}`)); return got.map(g => g.join('+')).join(' | ');
  });
  test('a full cut wounds, a resting blade does not', () => {
    const hard = strike(1.15, ...cut('chest', 1, 0.3)), [ready] = cut('chest', 1, 0.3), soft = strike(1.15, ready, cut('chest', 1, 0.3, 4)[1], { time: 3.5 });
    assert(deep(hard) > 0.008, 'the hard cut did ' + say(best(hard))); assert(deep(soft) < 0.003, 'laying it on cut ' + deep(soft)); return say(best(hard));
  });
  test('faster goes deeper', () => {
    const ds = [0.35, 0.6, 1].map(p => Math.max(0, ...strike(1.15, ...cut('chest', 1, 0.3), { setup: (a, b) => { a.build = p; for (const n of [7, 8, 9]) b.cut[n] = 0; } }).wounds.filter(w => w.part === 'chest').map(w => w.depth)));
    assert(ds[0] < ds[1] && ds[1] < ds[2], ds.join(' ')); return ds.map(d => (d * 100).toFixed(1) + ' cm').join(' < ');
  });
  test('the edge cuts, the flat does not', () => {
    // The same swing, with the wrist held so that the blade lands edge on, half turned, and flat.
    const r = [0, 0.6, 1.5].map(off => strike(1.15, ...cut('chest', 1, 0.3), { setup: a => { const swing = a.swing.bind(a); a.swing = dt => { swing(dt); const v = V.off(a.speed(0.8), a.d); if (V.len(v) > 2) a.e = V.rotate(V.unit(v), V.mul(a.d, off)); }; } }));
    const ds = r.map(deep); assert(ds[0] > ds[1] && ds[1] > ds[2], ds.join(' ')); assert(ds[2] < 0.001, 'the flat cut ' + ds[2]);
    return ds.map(d => (d * 100).toFixed(1) + ' cm').join(' > ');
  });
  test('a straight line brings its own edge, a late change of line does not', () => {
    // Cursor drops from above, and is then thrown sideways only just before it lands.
    const keen = f => { let k = 1, d = new Duel(8), a = d.fighters[0]; for (let i = 0; i < 700; i++) { a.input.aim = f(i / 600); d.step(); const v = a.speed(0.8); if (i > 306 && V.len(v) > 6) k = Math.min(k, a.keen(v)); } return k; };
    const straight = keen(t => t < 0.5 ? [0.7, 0.2] : [-0.7, 0.2]), late = keen(t => t < 0.5 ? [0, 0.8] : t < 0.62 ? [0, -0.4] : [-0.9, -0.1]);
    assert(straight > 0.7, 'a straight swing had ' + straight); assert(late < 0.4, 'a late turn had ' + late); return `${straight.toFixed(2)} against ${late.toFixed(2)}`;
  });
  test('a blade held across stops the cut, held elsewhere it does not', () => {
    const go = cut('head', 0.1, 1, 0.08), open = strike(1.15, ...go), held = strike(1.15, ...go, { foe: b => { b.input.aim = [-0.35, 0.4]; } });
    assert(held.events.some(e => e.type === 'clash' && !e.shield), 'the swords never met'); assert(deep(open) > 0.005, 'the open cut did ' + deep(open)); assert(deep(held) < deep(open) * 0.35, `${deep(held)} against ${deep(open)}`);
    return `open ${(deep(open) * 100).toFixed(1)} cm, blocked ${(deep(held) * 100).toFixed(1)} cm`;
  });
  test('a shield stops what it faces, and only that', () => {
    const go = thrust('chest'), up = aim => ({ lunge: true, foe: (b, a) => { b.input.shield = true; b.input.aim = aim(b, a); } });
    const open = strike(1.9, ...go, { lunge: true }), on = strike(1.9, ...go, up((b, a) => b.cover(a.tip(0.5)))), away = strike(1.9, ...go, up(() => [-0.9, 0.9]));
    assert(deep(open) > 0.02, 'the thrust did ' + deep(open)); assert(deep(on) < 0.008 && !on.wounds.some(w => w.part === 'chest'), 'it got through: ' + say(best(on))); assert(on.events.some(e => e.type === 'clash' && e.shield), 'it never met the shield'); assert(deep(away) > 0.01, 'a shield held elsewhere stopped it');
    return `open ${(deep(open) * 100).toFixed(1)} cm, shield ${(deep(on) * 100).toFixed(1)} cm, shield elsewhere ${(deep(away) * 100).toFixed(1)} cm`;
  });
  test('a stuck blade stays put when pulled, and comes out when wrenched', () => {
    const work = (speed, secs) => {
      const { d, a, b } = strike(1.35, ...thrust('right thigh'), { time: 0.4 }), from = a.input.aim, held = a.stuck?.hold, far = 0.6, up = far * Rules.flick.away / speed; let free = 0, most = 0;
      a.input.reach = false;
      for (let t = 0; t < secs && !free; t += Rules.step) { const u = t % (up + 0.3), p = u < up ? u / up : Math.max(0, 1 - (u - up) / 0.3); a.input.aim = [from[0], from[1] - far * p]; d.step(); most = Math.max(most, a.burst); if (!a.stuck) free = t; }
      return { held, free, most, flicks: Math.ceil(free / (up + 0.3)) };
    };
    const pull = work(1.2, 1), flick = work(14, 4);
    assert(pull.held > Rules.grip.arm, 'it never stuck: ' + pull.held); assert(!pull.free && pull.most === 0, `a steady pull freed it after ${pull.free} s`); assert(flick.free, 'flicking never freed it');
    return `held with ${flick.held.toFixed(0)} N, out after ${flick.flicks} flicks of up to ${flick.most.toFixed(0)} N`;
  });
  test('a knee bends one way, and breaks if forced any other way hard enough', () => {
    const shove = way => { const d = new Duel(4), b = d.fighters[1]; let least = 9, most = -9, side = 0;
      for (let i = 0; i < 170; i++) { if (i < 85) b.push(11, 0.8, V.mul(V.add(V.mul(b.F, way[0]), V.mul(b.R, way[1])), Rules.step)); d.step(); const q = b.bent(0); least = Math.min(least, q.a); most = Math.max(most, q.a); side = Math.max(side, Math.abs(q.side)); }
      return { broken: b.broken.has('right knee'), least, most, side, leg: b.legs[0] }; };
    const weak = shove([150, 0]), hard = shove([800, 0]), back = shove([-700, 0]), side = shove([0, 800]);
    assert(!weak.broken, 'a light push broke it'); assert(hard.broken && hard.leg < 0.1, `a hard one did not, ${deg(hard.least)}`); assert(!back.broken && back.most > 0.4, 'it did not simply fold the right way'); assert(hard.least < -0.3, 'broken, but it still will not bend the wrong way'); assert(side.broken, `sideways did not, ${deg(side.side)}`);
    return `150 N: ${deg(weak.least)}, 800 N: broken, to ${deg(hard.least)}, 700 N the right way: folds to ${deg(back.most)}, 800 N sideways: broken`;
  });
  test('no joint goes past its end unless it is broken', () => {
    let worst = 0, long = 0;
    for (let s = 1; s <= 4; s++) {
      const d = new Duel(), bots = [0, 1].map(i => new Bot(d, i, 1, s * 99 + i)); let after = 0;
      while (after < 1.5 && d.time < 25) { if (d.over) after += 1 / 60; bots.forEach(q => q.think(1 / 60));
        for (let i = 0; i < 10; i++) { d.step(); for (const f of d.fighters) if (f.was === f.limp + '' + f.arm || ((f.was = f.limp + '' + f.arm), false)) Hinges.forEach((h, k) => { long = Math.max(long, Math.abs(V.len(V.sub(f.p[h.c], f.p[h.j])) - (k < 2 ? Rules.shin : Rules.lower))); if (f.broken.has(h.name) || f.led(h.j)) return; const b = f.bent(k); worst = Math.max(worst, -b.a, b.a - 2.5, Math.abs(b.side) - 0.05); }); } }
    }
    assert(worst < 0.12, `one went ${deg(worst)} too far`); assert(long < 0.03, `a bone was ${long} m out`); return `at most ${deg(worst)} of give`;
  });
  test('blades never end up through each other', () => {
    let bad = 0, met = 0;
    for (let s = 1; s <= 5; s++) { const d = new Duel(), bots = [new Bot(d, 0, 2, s * 31), new Bot(d, 1, 2, s * 77)];
      while (!d.over && d.time < 20) { bots.forEach(b => b.think(1 / 60)); for (let i = 0; i < 10; i++) { const was = d.met, h = d.fighters.map(f => [f.h, f.d]); d.step(); const [a, b] = d.fighters; if (a.down || b.down) continue;
        const p = was && pass(a.h, a.d, b.h, b.d, was.n); if (!p || p.s < 0.05 || p.t < 0.05 || p.s > 0.88 || p.t > 0.88) continue; met++; if (p.gap * was.side < -0.005) bad++; }
        for (const f of d.fighters) assert([...f.pos, ...f.h, ...f.d, ...f.w, f.blood].every(Number.isFinite), 'not a number'); } }
    assert(met > 100, 'they hardly met'); assert(bad / met < 0.01, `${bad} of ${met} steps`); return `${bad} of ${met} steps`;
  });
  test('the same inputs give the same fight', () => {
    const play = () => { const d = new Duel(), b = [new Bot(d, 0, 1, 5), new Bot(d, 1, 1, 9)]; for (let i = 0; i < 600; i++) { b.forEach(x => x.think(1 / 60)); for (let j = 0; j < 10; j++) d.step(); } return JSON.stringify(d.fighters.map(f => [f.pos, f.h, f.d, f.blood])); };
    assert.strictEqual(play(), play());
  });
  test('limbs come off, but only to a full clean swing in the right place', () => {
    const all = power => { let off = 0, hit = 0; for (const n of ['neck', 'left upper arm', 'left forearm', 'right thigh', 'left thigh', 'left shin']) for (const [x, y] of [[1, 0.3], [-1, 0.3], [0.2, 1]]) for (const g of [1, 1.2]) {
      const z = strike(g, ...cut(n, x, y, 0.1), { reach: false, setup: a => { a.build = power; } }), e = z.events.filter(e => e.type === 'sever'); if (z.wounds.length) hit++; if (e.length) off++;
      for (const { n } of e) { assert(z.b.cut[n] < 1); for (const m of require('./sim.js').Sword3D.Beyond[n]) assert(z.b.cut[m] === 0, 'the rest of the limb is still there'); } } return [off, hit]; };
    const [off, hit] = all(1), [weak] = all(0.5); assert(off >= 2 && off <= hit * 0.25, `${off} of ${hit}`); assert(weak === 0, `${weak} came off to half strength`); return `${off} of ${hit} full swings that landed, none at half strength`;
  });
  test('a flick is a whole stroke through the mark, a click a thrust at it', () => {
    const go = (gap, name, way, brisk = 1) => { const d = new Duel(gap), [a, b] = d.fighters, c = new Stroke(a, b); b.input.aim = [1.2, 0.1];
      for (let i = 0; i < 800; i++) { if (i < 300) c.mark = a.cover(mid(b, part(name))); if (i === 300) c.press(); if (way && i >= 300 && i < 300 + 32 / brisk && i % 8 === 0) c.mouse(way[0] * 0.06 * brisk, way[1] * 0.06 * brisk, i / 600); if (i === 325 && !way) c.release(); c.drive(Rules.step); d.step(); }
      return { wounds: b.wounds, power: c.power, state: c.state }; };
    let hit = 0, all = 0; const ways = [[-1, -0.15], [1, -0.15], [-0.1, -1], [-0.8, -0.6], [0.8, -0.6]];
    for (const gap of [1.2, 1.5, 1.9]) for (const n of ['chest', 'neck', 'left upper arm', 'right thigh']) for (const w of ways) { all++; if (go(gap, n, w).wounds.some(w => w.kind === 'cut' && w.depth > 0.01)) hit++; }
    assert(hit > all * 0.85, `only ${hit} of ${all} strokes landed`);
    const slow = go(1.3, 'chest', [-1, -0.15], 0.25), fast = go(1.3, 'chest', [-1, -0.15], 2); assert(slow.power < 0.8 && fast.power === 1, `power ${slow.power}, ${fast.power}`); assert(fast.state === 'guard');
    const got = ['chest', 'belly', 'right thigh'].map(n => go(1.5, n).wounds.find(w => w.kind === 'thrust')); assert(got.every(w => w && w.depth > 0.02), 'a thrust missed'); assert.strictEqual(go(1.5, 'chest', [-0.02, 0]).wounds.length, 0, 'a twitch was a stroke');
    return `${hit} of ${all} strokes land from up to a step away; thrusts at ${got.map(w => w.part).join(', ')}`;
  });
  test('a push makes a body sway, a hard one floors it, and it gets back up', () => {
    const shove = (newtons, from = [0, 0, 1]) => { const d = new Duel(6), f = d.fighters[1]; let tilt = 0, low = 9, moved = 0; const at = f.pos;
      for (let i = 0; i < 3000; i++) { if (i > 60 && i < 120) for (const n of [2]) f.push(n, 0.8, V.mul(from, newtons * Rules.step)); d.step(); tilt = Math.max(tilt, f.tilt); low = Math.min(low, f.p[HEAD][1]); for (const j of [0, 2, HEAD]) assert(f.p[j].every(Number.isFinite)); moved = Math.max(moved, V.len(V.sub(f.pos, at))); }
      return { tilt, low, moved, fell: d.events.some(e => e.type === 'floor'), up: f.p[HEAD][1], still: f.tilt, limp: f.limp }; };
    const soft = shove(60), hard = shove(1100), side = shove(1100, [1, 0, 0]);
    assert(soft.tilt > 0.02 && !soft.fell, 'a nudge: ' + JSON.stringify(soft)); assert(hard.fell && hard.low < 0.6 && side.fell, 'a shove did not floor it: ' + JSON.stringify(hard));
    for (const s of [soft, hard, side]) assert(!s.limp && s.up > 1.5 && s.still < 0.08, 'it is not standing again: ' + JSON.stringify(s));
    return `60 N tips it ${deg(soft.tilt)}, 1100 N floors it (head at ${hard.low.toFixed(2)} m), standing again after`;
  });
  test('crouching goes under a high swing, and slows the feet', () => {
    const go = cut('head', 1, 0.05, 0.1), at = { reach: false }, up = strike(1.15, ...go, at);
    const lowAim = f => (a, b, t) => { const x = [b.pos[0], 1.6, b.pos[2]], c = a.cover(x), k = f(t); return [c[0] + k, c[1] + 0.05 * k]; }, swing = [lowAim(() => 0.6), lowAim(t => 0.6 - 1.2 * Math.min(1, t / 0.1))];
    const stood = strike(1.15, ...swing, at), down = strike(1.15, ...swing, { ...at, foe: b => { b.input.crouch = true; } });
    assert(deep(stood) > 0.005, 'the swing misses anyway'); assert(deep(down) === 0, 'it still hit: ' + say(best(down)));
    const far = crouch => { const d = new Duel(6), a = d.fighters[0]; for (let i = 0; i < 600; i++) { a.input.move = [1, 0]; a.input.crouch = crouch; d.step(); } return a.pos[2] + 3; };
    assert(far(true) < far(false) * 0.7); return `head from ${up.a.p[HEAD][1].toFixed(2)} to ${down.b.p[HEAD][1].toFixed(2)} m, ${far(false).toFixed(1)} against ${far(true).toFixed(1)} m a second`;
  });
  test('a bot gets its guard up against a swing', () => {
    // The first swing at a bot that has seen it drawn back, from either side.
    const land = (level, off) => { let hits = 0; for (let k = 0; k < 40; k++) { const d = new Duel(1.4), a = d.fighters[0], b = new Bot(d, 1, level, 99 + k * 31), f = d.fighters[1]; if (off) Object.assign(b, { shields: 0, parry: 0, wary: 0, evade: 0 }); b.left = 99;
      for (let i = 0; i < 510; i++) { const t = i / 600, c = a.cover(mid(f, 2)), s = k % 2 ? 1 : -1, w = t < 0.6 ? 0.7 : Math.max(-0.7, 0.7 - (t - 0.6) * 12); a.input.aim = [c[0] + s * w, c[1] + 0.3 * w]; if (i % 10 === 0) b.think(1 / 60); f.input.move = [0, 0]; f.input.lunge = false; d.step(); }
      if (f.wounds.some(w => w.depth > 0.01)) hits++; } return hits; };
    const open = land(1, true), all = [0, 1, 2].map(l => land(l)); assert(open >= 30 && all[2] <= 8 && all[1] <= 14 && all[0] >= all[2], `open ${open}, bots ${all}`);
    return `of 40 swings, ${open} land with no guard; easy ${all[0]}, medium ${all[1]}, hard ${all[2]}`;
  });
  test('losing the sword arm moves the sword to the other hand', () => {
    const d = new Duel(), a = d.fighters[0]; a.arms[0] = 0.05; for (let i = 0; i < 600; i++) d.step();
    assert(a.arm === 1 && !a.down); assert(V.len(V.sub(a.h, a.p[WRIST[1]])) < 0.06, 'the hand is not on the sword'); a.arms[1] = 0.05; for (let i = 0; i < 60; i++) d.step(); assert(a.down);
  });
  test('the hard bot beats the easy one, and fights end', () => {
    let hard = 0, easy = 0, secs = 0; const N = 40;
    for (let s = 1; s <= N; s++) { const d = new Duel(), side = s % 2, b = [0, 1].map(i => new Bot(d, i, i === side ? 2 : 0, s * [101, 7919][i]));
      while (!d.over && d.time < 60) { b.forEach(x => x.think(1 / 60)); for (let i = 0; i < 10; i++) d.step(); }
      assert(d.over, 'a fight went on for a minute'); secs += d.time; if (d.over.winner >= 0) d.over.winner === side ? hard++ : easy++; }
    assert(hard > easy * 1.5, `${hard} to ${easy}`); return `${hard} to ${easy}, ${(secs / N).toFixed(1)} s each`;
  });
  process.exit(failed ? 1 : 0);
}
