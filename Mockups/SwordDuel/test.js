'use strict';
// node test.js: checks the rules without a screen.
const { Rules, Body, Bends, KNEE, Duel, Bot, Fighter } = require('./sim.js').Sword;
const assert = require('assert');
let failed = 0;
const test = (name, f) => { try { const r = f(); console.log('ok   ' + name + (r ? '  (' + r + ')' : '')); } catch (e) { failed++; console.log('FAIL ' + name + '\n     ' + e.message); } };

/** One strike at a body that stands still with its sword out of the way. `aim(t, a, b)` steers the attacker. */
function strike(gap, aim, time = 0.7, foe = {}) {
  const d = new Duel(), [a, b] = d.fighters;
  a.x = -gap / 2; b.x = gap / 2;
  for (const f of [a, b]) { f.feet[0].x = f.x + f.face * 0.36; f.feet[1].x = f.x - f.face * 0.34; f.settle(); }
  Object.assign(b.input, { x: b.x + 0.4, y: 0.1 }, foe);
  a.input.x = a.x + 0.25; a.input.y = 2.4;
  const run = (secs, steer) => { for (let t = 0; t < secs; t += Rules.step) { if (steer) steer(t, a, b); d.step(); } };
  run(0.5, aim.ready); d.events.length = 0;
  run(time, aim.go);
  return { d, a, b, wounds: b.wounds, events: d.events };
}
const cutDown = (y, pull = 0.95) => ({ ready: (t, a) => { a.input.high = 1; a.input.x = a.x + 0.1; a.input.y = 2.4; }, go: (t, a, b) => { a.input.high = 0; a.input.x = b.x - 0.05; a.input.y = y - pull; } });
const thrust = (y, into = 0.35) => ({ ready: (t, a, b) => { a.input.x = a.x + 0.72; a.input.y = y; }, go: (t, a, b) => { a.input.x = b.x + into; a.input.y = y; } });
const say = w => w ? `${w.kind} ${w.part} ${w.speed.toFixed(1)} m/s ${(w.depth * 100).toFixed(1)} cm ${w.energy.toFixed(0)} J${w.found.length ? ': ' + w.found.join('; ') : ''}${w.broken ? ' + bone' : ''}` : 'nothing';
module.exports = { strike, cutDown, thrust, say, test };

if (require.main === module) {
  test('a full cut wounds, a resting blade does not', () => {
    const hard = strike(1.3, cutDown(1.4)), soft = strike(1.3, { ready: cutDown(1.4).ready, go: (t, a, b) => { a.input.high = 0; const k = Math.min(1, t / 2.4); a.input.x = a.x + 0.1 + k * 1.1; a.input.y = 2.4 - k * 1.4; } }, 2.4);
    assert(hard.wounds.length > 0, 'the hard cut left nothing');
    const deep = r => Math.max(0, ...r.wounds.map(w => w.depth));
    assert(deep(soft) < 0.002, 'laying the blade on cut ' + deep(soft));
    return say(hard.wounds[0]);
  });
  test('faster goes deeper', () => {
    const depth = [0.3, 0.6, 1].map(p => { const A = cutDown(1.4); return Math.max(0, ...strike(1.3, { ready: (t, a) => { A.ready(t, a); a.arms[0] = p; }, go: A.go }).wounds.map(w => w.depth)); });
    assert(depth[0] < depth[1] && depth[1] < depth[2], depth.join(' '));
    return depth.map(d => (d * 100).toFixed(1) + ' cm').join(' < ');
  });
  test('a thrust goes deeper than a cut, for less speed', () => {
    const c = strike(1.3, cutDown(1.4)).wounds[0], t = strike(1.3, thrust(1.0)).wounds[0];
    assert(t && t.kind === 'thrust', 'got ' + say(t)); assert(t.depth > c.depth && t.speed < c.speed, say(t) + ' / ' + say(c));
    return say(t);
  });
  test('height decides what is hit', () => {
    const got = [1.62, 1.28, 1.0, 0.7].map(y => strike(1.3, thrust(y)).wounds.map(w => w.part));
    const want = ['head', 'chest', 'belly', 'thigh'];
    got.forEach((g, n) => assert(g.some(p => p.includes(want[n])), want[n] + ' expected, got ' + (g.join(', ') || 'nothing')));
    return got.map(g => g.join('+')).join(' | ');
  });
  test('a blade held across stops the cut, held elsewhere it does not', () => {
    const open = strike(1.3, cutDown(1.5)), held = strike(1.3, cutDown(1.5), 0.7, { x: 0.65 - 1.0, y: 2.05, high: 1 });
    assert(held.events.some(e => e.type === 'clash'), 'the swords never met');
    const sum = r => r.wounds.reduce((s, w) => s + w.depth, 0);
    assert(sum(held) < sum(open) * 0.35, `${sum(held)} against ${sum(open)}`);
    return `open ${(sum(open) * 100).toFixed(1)} cm, blocked ${(sum(held) * 100).toFixed(1)} cm`;
  });
  test('a shield stops what it faces, and only that', () => {
    const facing = { x: 0.65 - 1, y: 1 }, low = { x: 0.65 - 1, y: 0.6 }, deep = r => r.wounds.reduce((s, w) => s + w.depth, 0);
    const open = strike(1.3, cutDown(1.4), 0.7, facing), up = strike(1.3, cutDown(1.4), 0.7, { ...facing, shield: true }), wrong = strike(1.3, cutDown(1.4), 0.7, { ...low, shield: true });
    assert(deep(open) > 0.008, 'the cut missed anyway'); assert(up.events.some(e => e.type === 'clash' && e.shield), 'it never met the shield');
    assert(deep(up) === 0, 'it got through'); assert(deep(wrong) > 0.008, 'a shield held low stopped a cut to the head');
    return `open ${(deep(open) * 100).toFixed(1)} cm, shield 0 cm, shield too low ${(deep(wrong) * 100).toFixed(1)} cm`;
  });
  /** Runs a sword into a thigh, then moves the mouse `far` metres one way over and over, `speed` metres a second. */
  const lodge = (dx, dy, speed, secs, far = 1.1) => {
    const { d, a, b } = strike(1.3, thrust(0.74), 0.5, { x: 0.65 - 0.3, y: 2.3 }), x = a.input.x, y = a.input.y, up = far / speed, held = a.stuck?.hold;
    let free = 0, most = 0; d.events.length = 0;
    for (let t = 0; t < secs && !free; t += Rules.step) {
      const u = t % (up + 0.3), p = u < up ? u / up : Math.max(0, 1 - (u - up) / 0.3);
      a.input.x = x + dx * far * p; a.input.y = y + dy * far * p; d.step(); most = Math.max(most, a.burst);
      if (!a.stuck) free = t;
    }
    return { a, b, held, free, most, flicks: Math.ceil(free / (up + 0.3)) };
  };
  test('a stuck blade stays put when pulled, and comes out when wrenched', () => {
    const pull = lodge(-1, 0, 1.2, 1), flick = lodge(-1, 0, 14, 3);
    assert(pull.held > Rules.grip.arm, 'it never stuck: ' + pull.held); assert(!pull.free && pull.most === 0, `a steady pull freed it after ${pull.free} s`);
    assert(flick.free, 'flicking never freed it');
    return `held with ${flick.held.toFixed(0)} N, out after ${flick.flicks} flicks of up to ${flick.most.toFixed(0)} N`;
  });
  test('a knee bends one way, and breaks if forced the other way hard enough', () => {
    const shove = force => { // newtons on the shin for a seventh of a second, forwards being the wrong way
      const d = new Duel(), b = d.fighters[1]; let least = 9, most = -9;
      for (let i = 0; i < 160; i++) { if (i < 85) b.push(11, 0.8, b.face * force * Rules.step, 0); d.step(); const a = b.angle(Bends[0]); least = Math.min(least, a); most = Math.max(most, a); }
      return { broken: b.broken.has('front knee'), least, most, leg: b.legs[0] };
    };
    const weak = shove(150), hard = shove(700), back = shove(-700), deg = v => (v * 180 / Math.PI).toFixed(0) + '°';
    assert(!weak.broken, 'a light push broke it'); assert(hard.broken && hard.leg < 0.1, 'a hard one did not'); assert(!back.broken && back.most > 0.4, 'it did not simply fold the right way');
    assert(hard.least < -0.3, 'broken, but it still will not bend the wrong way');
    return `150 N: ${deg(weak.least)}, 700 N: broken, to ${deg(hard.least)}, 700 N the right way: folds to ${deg(back.most)}`;
  });
  test('no joint goes past its end unless it is broken', () => {
    let worst = 0;
    for (let s = 1; s <= 5; s++) {
      const d = new Duel(), bots = [0, 1].map(i => new Bot(d, i, 1, s * 99 + i)); let after = 0;
      while (after < 1.5 && d.time < 25) {
        if (d.over) after += 1 / 60; bots.forEach(q => q.think(1 / 60));
        for (let i = 0; i < 10; i++) { d.step(); for (const f of d.fighters) for (const b of Bends) if (!f.broken.has(b.name)) { const a = f.angle(b); worst = Math.max(worst, b.least - a, a - b.most); } }
      }
    }
    assert(worst < 0.12, `one went ${(worst * 180 / Math.PI).toFixed(0)}° too far`);
    return `at most ${(worst * 180 / Math.PI).toFixed(0)}° of give`;
  });
  test('the edge finds what it touches, not just the point', () => {
    const d = new Duel(), [a, b] = d.fighters, n = 2, heart = Body[n].inside[0], [x, y] = b.world(n, heart.t * b.length(n), heart.o);
    a.a = 0.4; a.hx = x - a.dx * 0.5; a.hy = y - a.dy * 0.5; // the middle of the blade, not its end
    const t = { n, kind: 'cut', depth: 0.1, bone: 0, found: [] };
    d.find(a, b, t); assert(t.found.includes(heart));
  });
  test('blades never end up through each other', () => {
    for (let s = 1; s <= 6; s++) {
      const d = new Duel(), bots = [new Bot(d, 0, 2, s * 31), new Bot(d, 1, 2, s * 77)];
      let bad = 0, n = 0;
      while (!d.over && d.time < 40) {
        bots.forEach(b => b.think(1 / 60)); for (let i = 0; i < 10; i++) d.step();
        const [a, b] = d.fighters, L = Rules.blade, [ax, ay] = a.tip(), [bx, by] = b.tip(); n++;
        const k = (ax - a.hx) * (by - b.hy) - (ay - a.hy) * (bx - b.hx), t = ((b.hx - a.hx) * (by - b.hy) - (b.hy - a.hy) * (bx - b.hx)) / k, u = ((b.hx - a.hx) * (ay - a.hy) - (b.hy - a.hy) * (ax - a.hx)) / k;
        if (!a.down && !b.down && t > 0.05 && t < 0.95 && u > 0.05 && u < 0.95) bad++;
        for (const f of d.fighters) assert([f.x, f.hx, f.hy, f.a, f.w, f.blood].every(Number.isFinite), 'not a number');
      }
      assert(bad / n < 0.01, `${bad} of ${n} frames`);
    }
  });
  test('the same inputs give the same fight', () => {
    const play = () => { const d = new Duel(), b = [new Bot(d, 0, 1, 5), new Bot(d, 1, 1, 9)]; for (let i = 0; i < 900; i++) { b.forEach(x => x.think(1 / 60)); for (let j = 0; j < 10; j++) d.step(); } return JSON.stringify(d.fighters.map(f => [f.x, f.hx, f.a, f.blood])); };
    assert.strictEqual(play(), play());
  });
  test('losing the sword arm moves the sword to the other hand', () => {
    const d = new Duel(), a = d.fighters[0]; a.arms[0] = 0.05; for (let i = 0; i < 60; i++) d.step();
    assert(a.arm === 1 && !a.down); a.arms[1] = 0.05; for (let i = 0; i < 60; i++) d.step(); assert(a.down);
  });

  test('the hard bot beats the easy one, and fights end', () => {
    let hard = 0, easy = 0, secs = 0;
    for (let s = 1; s <= 40; s++) {
      const d = new Duel(), side = s % 2, b = [0, 1].map(i => new Bot(d, i, i === side ? 2 : 0, s * [101, 7919][i]));
      while (!d.over && d.time < 60) { b.forEach(x => x.think(1 / 60)); for (let i = 0; i < 10; i++) d.step(); }
      assert(d.over, 'a fight went on for a minute'); secs += d.time;
      if (d.over.winner >= 0) d.over.winner === side ? hard++ : easy++;
    }
    assert(hard > easy * 1.5, `${hard} to ${easy}`); return `${hard} to ${easy}, ${(secs / 40).toFixed(1)} s each`;
  });
  process.exit(failed ? 1 : 0);
}
