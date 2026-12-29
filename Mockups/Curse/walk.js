// A small stand-in for the game, to walk through the look: you, a rival, and what walks. Its rules are simpler than
// the real ones in Sim/CurseSim.cs.
const Walk = (() => {
  const { sin, cos, atan2, hypot, min, max, abs, floor, PI, exp } = Math, deg = 180 / PI, clamp = (v, a = 0, b = 1) => min(b, max(a, v));
  const CELL = 0.4, WIDE = 70, DEEP = 50, open = Array(13).fill(0), away = { x: 0, z: -40, yaw: 0, there: false };
  const S = { look: 1, time: 0, started: false };
  let solids, grid;

  /// The three moments to look at. it and rival: [x, z, yaw].
  const moments = {
    cursed: { me: [-3.3, 0.2, -28, -9], it: [-4.85, 3.3, 158], rival: [4.6, -2.4, -60], holder: 0, clock: 74 },
    safe: { me: [-2.4, -2.7, -62, -6], it: [-12.5, 8.4, 130], rival: [-5.4, 0.7, 135], holder: 1, clock: 51 },
    caught: { me: [-2.9, -2.3, -24, 0], it: [-3.2, -1.6, 156], rival: [4.6, -2.4, -60], holder: 0, clock: 38, over: 0.3 },
  };

  function settle(p, r) {
    for (let pass = 0; pass < 4; pass++) for (const s of [...PARTS.walls, ...solids]) {
      const dx = p.x - s[0], dz = p.z - s[1];
      if (s[5]) { const f = hypot(dx, dz), q = r + s[2]; if (f < q) { p.x = s[0] + dx / (f || 1) * q; p.z = s[1] + dz / (f || 1) * q; } continue; }
      const nx = clamp(dx, -s[2], s[2]), nz = clamp(dz, -s[3], s[3]), ox = dx - nx, oz = dz - nz, f = hypot(ox, oz);
      if (f >= r) continue;
      if (f > 1e-4) { p.x = s[0] + nx + ox / f * r; p.z = s[1] + nz + oz / f * r; }
      else if (s[2] - abs(dx) < s[3] - abs(dz)) p.x = s[0] + (dx < 0 ? -1 : 1) * (s[2] + r); else p.z = s[1] + (dz < 0 ? -1 : 1) * (s[3] + r);
    }
    return p;
  }
  const cell = p => clamp(floor((p.x + 14) / CELL), 0, WIDE - 1) + clamp(floor((p.z + 10) / CELL), 0, DEEP - 1) * WIDE, spot = c => ({ x: (c % WIDE + 0.5) * CELL - 14, z: (floor(c / WIDE) + 0.5) * CELL - 10 });
  function furnish() {
    solids = PARTS[(S.look ? 'home' : 'house') + 'ShadeSolids'];
    grid = Array.from({ length: WIDE * DEEP }, (_, c) => { const p = spot(c), q = settle({ ...p }, 0.34); return hypot(p.x - q.x, p.z - q.z) < 0.02; });
  }
  /// How far it is to walk from everywhere to `to`.
  function distances(to) {
    const far = new Float32Array(WIDE * DEEP).fill(1e6); let c = cell(to);
    if (!grid[c]) { let best = 1e9; grid.forEach((o, i) => { if (!o) return; const p = spot(i), d = hypot(p.x - to.x, p.z - to.z); if (d < best) { best = d; c = i; } }); }
    far[c] = 0; const queue = [c];
    for (let i = 0; i < queue.length; i++) for (const d of [1, -1, WIDE, -WIDE]) { const n = queue[i] + d; if (n < 0 || n >= far.length || abs(d) === 1 && floor(n / WIDE) !== floor(queue[i] / WIDE) || !grid[n] || far[n] < 1e6) continue; far[n] = far[queue[i]] + 1; queue.push(n); }
    return far;
  }
  const clear = (a, b) => { const n = Math.ceil(hypot(a.x - b.x, a.z - b.z) / 0.2); for (let i = 1; i < n; i++) if (!grid[cell({ x: a.x + (b.x - a.x) * i / n, z: a.z + (b.z - a.z) * i / n })]) return false; return true; };
  /// One step along the way to something.
  function go(who, to, speed, dt, radius) {
    if (!who.map || (who.wait -= dt) <= 0) { who.map = distances(to); who.wait = 0.35; }
    let next = to;
    if (!clear(who, to)) {
      let c = cell(who), best = null;
      if (!grid[c]) { let near = 1e9; grid.forEach((o, i) => { if (!o || who.map[i] >= 1e6) return; const p = spot(i), d = hypot(p.x - who.x, p.z - who.z); if (d < near) { near = d; c = i; } }); best = spot(c); }
      for (let i = 0; i < 9; i++) { let n = c; for (const d of [1, -1, WIDE, -WIDE]) if (who.map[c + d] < who.map[n]) n = c + d; if (n === c) break; c = n; if (i > 0 && !clear(who, spot(c))) break; best = spot(c); }
      next = best || to;
    }
    const dx = next.x - who.x, dz = next.z - who.z, d = hypot(dx, dz) || 1, step = min(d, speed * dt), was = { x: who.x, z: who.z };
    who.x += dx / d * step; who.z += dz / d * step; if (radius) settle(who, radius);
    const turn = ((atan2(dx, dz) * deg - who.yaw) % 360 + 540) % 360 - 180; who.yaw += turn * (1 - exp(-7 * dt));
    return hypot(who.x - was.x, who.z - was.z) / max(dt, 1e-4);
  }

  function start(name) {
    const m = moments[name], put = ([x, z, yaw]) => ({ x, z, yaw, there: true, at: 0, speed: 0 });
    Object.assign(S, { name, me: { x: m.me[0], z: m.me[1] }, yaw: m.me[2], pitch: m.me[3], it: put(m.it), rival: put(m.rival), holder: m.holder, clock: m.clock, over: m.over || 0, held: 0, reach: 0, safe: 0, jolt: 0, step: 0, bob: 0, time: S.time || 3, started: name === 'caught', say: null, near: 0 });
    furnish();
  }
  function tell(text, then, seconds = 3.4) { S.say = { text, then, left: seconds }; }
  function pass(to) { S.holder = to; S.safe = 4; S.jolt = 1; S.held = 0; S.it.map = S.rival.map = null; to ? tell('It walks towards them now.', 'Run.') : tell('Something is walking towards you.', 'Only you can see it.'); }

  /// input: walk (ahead), side, reach (a click)
  function step(dt, input) {
    S.time += dt; S.jolt = max(0, S.jolt - dt * 1.6); S.reach = max(0, S.reach - dt * 3);
    if (S.over) { S.over += dt; if (S.over > 4.4) start(S.name === 'caught' ? 'caught' : 'cursed'); return; }
    if (!S.started && (input.walk || input.side)) S.started = true; // look around first, for as long as you like
    if (S.say && (S.say.left -= dt) < 0) S.say = null;
    if (!S.started) return;
    S.clock = max(0, S.clock - dt); S.safe = max(0, S.safe - dt);
    const cursed = S.holder === 0, a = S.yaw / deg, push = min(1, hypot(input.walk, input.side)), speed = (cursed ? 3.7 : 3.2) * push, k = push / (hypot(input.walk, input.side) || 1);
    const was = { ...S.me };
    S.me.x += (sin(a) * input.walk + cos(a) * input.side) * k * speed / max(push, 1e-3) * dt; S.me.z += (cos(a) * input.walk - sin(a) * input.side) * k * speed / max(push, 1e-3) * dt; settle(S.me, 0.36);
    const went = hypot(S.me.x - was.x, S.me.z - was.z); S.step += went; S.bob += (min(1, went / dt / 3) - S.bob) * (1 - exp(-8 * dt));

    const r = S.rival, gap = hypot(r.x - S.me.x, r.z - S.me.z);
    if (cursed) {
      // They keep away, but not very well.
      if (gap < 4.5 && !r.to) { const c = [[-9.6, 1.8], [8, -1.6], [-2, 4.6], [2.2, -5], [11.6, 8.2]].sort((p, q) => hypot(q[0] - S.me.x, q[1] - S.me.z) - hypot(p[0] - S.me.x, p[1] - S.me.z))[0]; r.to = { x: c[0], z: c[1] }; r.map = null; }
      r.speed = r.to ? go(r, r.to, 3.0, dt, 0.36) : 0; if (r.to && hypot(r.x - r.to.x, r.z - r.to.z) < 0.5) r.to = null;
      if (input.reach) { S.reach = 1; if (gap < 2.3 && S.safe <= 0) pass(1); else if (gap < 6) tell('Not close enough.', '', 1.4); }
    } else {
      r.to = null; r.speed = go(r, S.me, S.safe > 0 ? 0.6 : 3.0, dt, 0.36);
      if (gap < 1.05 && S.safe <= 0) { pass(0); if (hypot(S.it.x - S.me.x, S.it.z - S.me.z) < 5) { const c = [[-12.5, 8.4], [12.6, 8.4], [12.4, -9], [-9, -5]].sort((p, q) => hypot(q[0] - S.me.x, q[1] - S.me.z) - hypot(p[0] - S.me.x, p[1] - S.me.z))[0]; S.it.x = c[0]; S.it.z = c[1]; } }
    }
    r.at += dt * max(r.speed / 4.8, r.speed > 0.2 ? 0.3 : 0);
    const prey = S.holder === 0 ? S.me : r; S.it.speed = go(S.it, prey, 1.25, dt, 0.3); S.it.at += dt * S.it.speed / 2.4;
    const far = hypot(S.it.x - prey.x, S.it.z - prey.z);
    S.near += ((S.holder === 0 ? clamp((8 - far) / 6.5) : 0) - S.near) * (1 - exp(-4 * dt));
    S.held += ((S.holder === 0 && S.safe <= 0 ? clamp((4.5 - gap) / 2.5) : 0) - S.held) * (1 - exp(-5 * dt));
    if (far < 0.95) { S.over = 0.001; if (S.holder === 1) S.won = true; else S.won = false; }
  }

  /// What Mock.draw wants to know.
  function picture(words) {
    const { me, it, rival, over, time } = S, cursed = S.holder === 0, bob = abs(sin(S.step * PI / 1.75)) * 0.045 * S.bob;
    const base = { look: S.look, time, cursed, shut: open, clock: S.clock, arm: 1, words, fov: 74, roll: 0, held: S.held, jolt: S.jolt, near: S.near, hands: !over, over: 0 };
    if (over && !S.won) {
      // The last thing you see. The camera is put in front of its face, as in the game.
      const way = [me.x - it.x, me.z - it.z], l = hypot(...way) || 1, closer = 0.86 - 0.20 * clamp(over / 1.4), shake = 1.7 * exp(-over * 1.4), w = s => sin(time * 23 * s + s * 9) * shake;
      return { ...base, eye: [it.x + way[0] / l * closer, 1.63, it.z + way[1] / l * closer], yaw: atan2(-way[0], -way[1]) * deg + w(1), pitch: 3 + w(1.3), roll: w(0.7) * 2.5, fov: 66, near: 1, hands: false, over, black: clamp((over - 2.0) / 0.5), rival: away, it: { ...it, yaw: atan2(way[0], way[1]) * deg, clip: 'itScream', at: time }, itLift: 2.6 };
    }
    return { ...base, eye: [me.x, 1.62 + bob, me.z], yaw: S.yaw, pitch: S.pitch + S.jolt * 5, roll: S.jolt * sin(time * 40) * 3, black: over ? clamp((over - 2) / 0.5) : 0, rival: { ...rival, clip: rival.speed > 0.4 ? cursed ? 'rivalRun' : 'rivalCursed' : cursed ? 'rivalStand' : 'rivalCursed', at: rival.speed > 0.4 ? rival.at : cursed ? time : 0.35 },
      it: { ...it, there: cursed && !over, clip: S.started ? 'itWalk' : 'itStill', at: S.started ? it.at : time, to: 'itReach', mix: S.started ? S.near * S.near : 0 } };
  }
  return { S, start, step, picture, furnish };
})();
