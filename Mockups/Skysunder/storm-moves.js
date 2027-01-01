// More moves for storm.js: just hanging there with the bar filling up, blasts, fists and feet, a dash, two beams that meet, going up a form, and the finales.
// Each says where everybody is at a moment (scene), and draws it as the game does now (now: SunderView.cs, without stones) and in the
// storm look: what is behind the fighters (behind) and what is before them (before).
const StormMoves = ({ K, V, rnd, sat, ease }) => {
  // from SunderPose.cs. Back and Land: the blows of the combo, drawn back and landed
  const POSES = {
    Kiln: {
      Dash: [0, 0, 0, 0, 12, -14, 0, -52, 0, 0, -24, 24, 0, 40, 96, 6, 40, 104, -6, 7, 0, 14, 18, 8, 0, 50, 46],
      Draw: [-.04, 4, 0, 0, 10, 0, 0, -4, 0, 0, 38, 30, 52, 106, 38, 30, 52, 106, 4, 18, -8, 40, 26, 18, -8, 58, 26],
      PourDrawn: [-.05, 12, 0, 0, 20, 0, 0, -8, 0, 0, 50, 28, 58, 112, 50, 28, 58, 112, 12, 18, -8, 52, 34, 18, -8, 66, 26],
      Pour: [0, -4, 0, 0, -16, 0, 0, -4, 0, 0, -34, 52, -10, 44, -34, 52, -10, 44, 24, 20, -8, 46, -10, 16, -8, 36, 30],
      CastR: [0, 10, 0, 0, 6, -38, 0, -4, 34, 0, 90, 4, 0, 4, 8, 34, 30, 96, -6, 14, 0, 40, 36, 12, 0, 60, 28],
      CastL: [0, 10, 0, 0, 6, 38, 0, -4, -34, 0, 8, 34, 30, 96, 90, 4, 0, 4, 36, 12, 0, 60, -6, 14, 0, 40, 28],
      Curl: [-.06, 22, 0, 0, 30, 0, 0, 26, 0, 0, 68, 6, 40, 122, 68, 6, 40, 122, 64, 10, 0, 96, 48, 10, 0, 84, 34],
      Burst: [.12, -8, 0, 0, -22, 0, 0, -20, 0, 0, -8, 62, 10, 70, -8, 62, 10, 70, -6, 24, -10, 30, 10, 24, -10, 40, 36],
      Raise: [.1, -10, 0, 0, -18, 0, 0, -14, 0, 0, 166, 14, 20, 40, 166, 14, 20, 40, -10, 14, 0, 34, 16, 12, 0, 56, 34],
      Slam: [-.1, 34, 0, 0, 30, 0, 0, -14, 0, 0, 40, 8, 20, 14, 40, 8, 20, 14, 44, 18, -8, 82, 6, 18, -8, 60, 24],
      Hurt: [0, -14, -12, 0, -18, 22, 0, -22, 26, 8, -10, 40, 0, 30, 24, 44, 10, 40, 18, 10, 0, 30, 34, 12, 0, 56, 34],
      HurtLeft: [0, -10, 12, 0, -8, -30, 0, -10, -34, -8, 30, 44, 10, 50, -14, 40, 0, 30, 34, 12, 0, 50, 14, 10, 0, 30, 34],
      Thrown: [0, 0, 0, 0, 28, 0, 0, 24, 0, 0, 74, 34, 0, 20, 88, 26, 0, 26, 62, 14, 0, 30, 78, 10, 0, 44, 34],
      Wound: [-.02, 4, 34, 0, -4, 44, 0, -2, -60, 0, -46, 40, 20, 112, 74, 16, 30, 60, -14, 18, 0, 46, 40, 14, 0, 62, 28],
      Heavy: [0, 26, -16, 0, 16, -58, 0, -20, 58, 0, 92, 6, 0, 2, -34, 42, 20, 92, -28, 12, 0, 22, 48, 12, 0, 66, 34],
      Guard: [0, 10, 0, 0, 12, 0, 0, 10, 0, 0, 78, 2, 34, 112, 84, 0, 34, 104, 22, 12, 0, 48, 40, 12, 0, 72, 24],
      Gather: [-.03, 4, 0, 0, -4, 0, 0, 6, 0, 0, 4, 36, 40, 96, 4, 36, 40, 96, 14, 24, -14, 44, 14, 24, -14, 44, 26],
      Back0: [0, 6, 22, 0, 0, 40, 0, 0, -48, 0, -22, 54, 30, 104, 60, 18, 30, 84, -6, 16, 0, 40, 36, 12, 0, 62, 28],
      Back1: [0, 6, -22, 0, 0, -40, 0, 0, 48, 0, 60, 18, 30, 84, -22, 54, 30, 104, 36, 12, 0, 62, -6, 16, 0, 40, 28],
      Back2: [-.06, 18, 16, 0, 18, 34, 0, -14, -36, 0, -30, 24, 20, 86, 56, 20, 30, 90, 10, 16, 0, 60, 44, 12, 0, 78, 28],
      Back3: [-.04, 14, -20, 0, 14, -36, 0, -10, 42, 0, 56, 20, 30, 90, -26, 38, 30, 100, 40, 12, 0, 74, 4, 16, 0, 52, 28],
      Land0: [0, 14, -18, 0, 8, -52, 0, -8, 58, 0, 88, 22, 62, 40, 20, 30, 30, 100, -16, 14, 0, 26, 40, 12, 0, 60, 32],
      Land1: [0, 14, 18, 0, 8, 52, 0, -8, -58, 0, 20, 30, 30, 100, 88, 22, 62, 40, 40, 12, 0, 60, -16, 14, 0, 26, 32],
      Land2: [.06, -8, -20, 0, -12, -44, 0, -14, 44, 0, 128, 8, 10, 56, 16, 34, 30, 100, -14, 12, 0, 18, 50, 10, 0, 80, 38],
      Land3: [0, 22, 20, 0, 18, 50, 0, -22, -52, 0, 20, 32, 30, 104, 70, 6, 10, 16, 44, 12, 0, 66, -16, 14, 0, 30, 32],
    },
    Tarn: {
      Dash: [0, 0, 0, 0, -6, 0, 0, -58, 0, 0, -22, 18, 0, 8, -22, 18, 0, 8, -4, 3, 0, 8, 8, 3, 0, 26, 66],
      Draw: [0, -4, 46, 0, -4, 30, 0, 0, -72, 0, -54, 34, 10, 82, 86, 14, 0, 6, -14, 10, 0, 30, 40, 6, 0, 70, 54],
      PourDrawn: [0, -6, 52, 0, -6, 38, 0, 0, -84, 0, -66, 38, 10, 92, 88, 14, 0, 4, -16, 10, 0, 34, 44, 6, 0, 74, 54],
      Pour: [0, 12, -20, 0, 4, -40, 0, -8, 54, 0, 90, 4, 0, 2, 74, 0, 66, 72, -22, 6, 0, 10, 34, 6, 0, 62, 58],
      CastR: [0, 6, -10, 0, 2, -34, 0, -2, 40, 0, 90, 8, 0, 6, -20, 36, 10, 50, -18, 6, 0, 16, 36, 6, 0, 66, 56],
      CastL: [0, 6, 34, 0, 2, 24, 0, -2, -52, 0, -20, 36, 10, 50, 90, 8, 0, 6, -18, 6, 0, 16, 36, 6, 0, 66, 56],
      Curl: [-.02, 16, 0, 0, 26, 0, 0, 34, 0, 0, 78, 2, 74, 98, 70, 4, 74, 104, 76, 4, 0, 116, 66, 4, 0, 106, 56],
      Burst: [.2, -10, 0, 0, -20, 0, 0, -26, 0, 0, 8, 84, -30, 14, 8, 84, -30, 14, -10, 6, 0, 10, 4, 6, 0, 26, 66],
      Raise: [.14, -6, 40, 0, -12, 30, 0, -22, -40, 0, 172, 8, 0, 12, 20, 60, -20, 20, -14, 4, 0, 14, 30, 4, 0, 64, 60],
      Slam: [0, 14, -30, 0, 12, -46, 0, 6, 50, 0, 62, 30, 0, 6, -20, 58, 0, 20, -20, 8, 0, 18, 48, 6, 0, 84, 56],
      Hurt: [0, -18, -10, 0, -22, 20, 0, -26, 24, 10, -20, 46, 0, 24, 20, 52, 0, 30, 14, 6, 0, 30, 36, 8, 0, 60, 54],
      HurtLeft: [0, -12, 14, 0, -10, -34, 0, -12, -38, -10, 26, 50, 0, 40, -22, 44, 0, 22, 38, 8, 0, 56, 10, 6, 0, 26, 54],
      Thrown: [0, 0, 0, 0, 32, 0, 0, 28, 0, 0, 84, 30, 0, 12, 98, 22, 0, 18, 70, 8, 0, 22, 88, 6, 0, 40, 60],
      Wound: [0, -6, 60, 0, -4, 34, 0, 0, -84, 0, -40, 46, 0, 40, 58, 14, 40, 70, 24, 20, 0, 104, 6, 6, 0, 30, 52],
      Heavy: [0, -18, -34, 24, 10, -20, 0, -4, 46, -14, -30, 48, 0, 26, 40, 40, 20, 60, 98, 26, 0, 4, -14, 8, 0, 26, 40],
      Guard: [0, 0, 24, 0, 6, 0, 0, 6, -18, 0, 92, 6, 74, 78, 62, 4, 70, 84, 4, 8, 0, 34, 44, 6, 0, 80, 50],
      Gather: [.04, -4, 0, 0, -10, 0, 0, -14, 0, 0, 24, 46, -40, 40, 24, 46, -40, 40, -8, 5, 0, 14, 20, 4, 0, 50, 60],
      Back0: [0, 0, 50, 0, 0, 40, 0, 0, -82, 0, 20, 70, 0, 96, 64, 12, 10, 50, -14, 6, 0, 24, 38, 4, 0, 70, 54],
      Back1: [0, 4, -26, 0, 4, -44, 0, 0, 64, 0, 30, 24, 20, 60, 64, 6, 84, 110, -16, 6, 0, 20, 36, 4, 0, 66, 54],
      Back2: [0, -4, 64, 0, -4, 30, 0, 0, -84, 0, -26, 44, 0, 40, 50, 16, 40, 70, 30, 34, 0, 112, -6, 6, 0, 24, 50],
      Back3: [0, 6, -10, 0, 10, -10, 0, -4, 18, 0, 70, 26, 10, 40, 80, 22, 10, 40, -16, 6, 0, 20, -20, 6, 0, 80, 54],
      Land0: [0, 10, -20, 0, 6, -50, 0, -4, 64, 0, 78, -14, 0, 10, -10, 34, 10, 50, -22, 6, 0, 12, 38, 4, 0, 64, 56],
      Land1: [0, 6, 34, 0, 0, 44, 0, -2, -74, 0, -14, 34, 10, 50, 84, 46, 0, 8, -20, 6, 0, 14, 40, 4, 0, 68, 56],
      Land2: [0, -16, -30, 26, 8, -20, 0, -2, 48, -16, -30, 46, 0, 30, 36, 40, 20, 60, 94, 30, 0, 6, -14, 8, 0, 24, 40],
      Land3: [.05, -10, 6, 0, 18, 0, 0, -4, -6, 0, 30, 20, 30, 60, 36, 18, 30, 60, -18, 6, 0, 14, 104, 2, 0, 116, 60],
    },
  };
  const { add, sub, unit, cross, len, dot: along_ } = V, s = (v, k) => v.map(x => x * k), mix = (a, b, u) => a.map((v, i) => v + (b[i] - v) * u), Y = [0, 1, 0];
  const settle = (x, k = 13, w = 17) => x > 0 ? 1 - Math.exp(-x * k) * Math.cos(x * w) : 0;
  const WAY = 158 * Math.PI / 180, AHEAD = [Math.sin(WAY), 0, Math.cos(WAY)], HOME = [-4, 5.4, 9], BONE = [1, .93, .82], HOT = [1, .62, .25], DUST = [.42, .34, .36], SPRAY = [.72, .70, .78];
  const heartOf = at => add(at, [0, 1.05, 0]), ball = (z, r = 1) => s(unit([rnd(z) - .5, rnd(z + .3) - .5, rnd(z + .6) - .5]), r);
  /** A body that goes from pose to pose. keys: when, which, how fast it gets there and how much it swings past */
  const go = (name, T, keys) => { let p = K.POSE[name]; for (const [at, to, k = 16, w = 14] of keys) if (T > at) p = mix(p, to === 'Rest' ? K.POSE[name] : POSES[name][to], settle(T - at, k, w)); return p.slice(); };
  const shiver = (p, t, how) => { for (let k = 1; k < 26; k++) p[k] += how * Math.sin(t * (61 + k * 7.3) + k * 2.1); return p; };
  const at_ = (m, x, y, z) => [0, 1, 2].map(r => m[r] * x + m[4 + r] * y + m[8 + r] * z + m[12 + r]), hand = (q, S) => at_(q.J['Fore' + S], 0, -.36, 0), toe = (q, S) => at_(q.J['Foot' + S], 0, -.05, .1);
  // low behind one shoulder, tipped, as for the beam
  const over = (tall, more) => ({ at: heartOf(HOME), yaw: WAY + (tall ? 15 : 34) * Math.PI / 180, pitch: .10, far: tall ? 6.2 : 5.4, x: tall ? -.40 : -.44, y: tall ? .24 : .30, roll: tall ? -.09 : -.14, fov: tall ? 52 : 44, ...more });

  // ---- what the game does when something happens, worked out from how long ago it was
  function ripple(g, at, way, c, from, to, life, bright, age, kind = 2) {
    const u = age / life; if (u < 0 || u >= 1) return; const r = from + (to - from) * (1 - (1 - u) ** 2), b = bright * (1 - u) * (1 - u * .5);
    if (!way) return g.put(at, s(g.right, r), s(g.up, r), c, b, kind, 0, u); const x = unit(cross(way, Math.abs(way[1]) < .9 ? Y : [1, 0, 0])); g.put(at, s(x, r), s(cross(x, way), r), c, b, kind, 0, u);
  }
  function shower(g, at, way, n, speed, c, size, life, drop, age, seed) {
    if (age < 0 || age > life) return;
    for (let k = 0; k < n; k++) {
      const z = seed * 31 + k * 1.7, l = life * (.5 + .5 * rnd(z + 2)), u = age / l; if (u >= 1) continue;
      const v0 = add(way || [0, 0, 0], ball(z, speed * (.35 + .65 * rnd(z + 1)))), slow = (1 - Math.exp(-age * 1.8)) / 1.8, v = add(s(v0, Math.exp(-age * 1.8)), [0, -drop * age, 0]), p = add(add(at, v0, slow), [0, -drop * age * age / 2, 0]), fast = len(v), w = size * (.4 + .6 * (1 - u));
      if (p[1] < 0) continue; const a = add(p, v, -Math.min(.055, 1.2 / fast)), b = add(p, v, size / fast), d = sub(b, a), m = add(a, d, .5), x = unit(cross(d, sub(g.eye, m))); g.put(m, s(x, w), s(d, .5), c, (1 - u) * 2.2, 0);
    }
  }
  function smoke(g, at, n, speed, c, size, life, solid, grow, age, seed, up = 0) {
    for (let k = 0; k < n; k++) { const z = seed * 17 + k * 2.3, u = age / (life * (.8 + .4 * rnd(z + 5))); if (u < 0 || u >= 1) continue; const p = add(add(at, ball(z, speed * (.5 + .5 * rnd(z + 1))), (1 - Math.exp(-age * 3.7)) / 3.7), [0, up * age, 0]), r = size * (1 + grow * (1 - (1 - u) ** 2)); g.put(p, s(g.right, r), s(g.up, r), c, solid * sat(u * 9) * (1 - u) ** 2, 6, rnd(z), u); }
  }
  function fountain(g, at, how, age, seed) {
    at = [at[0], 0, at[2]]; if (age < 0 || age > .9) return; ripple(g, add(at, [0, .04, 0]), Y, SPRAY, .4 * how, 3.2 * how, .6, .5, age);
    for (let k = 0; k < Math.round(8 * how) + 3; k++) { const z = seed * 13 + k * 1.9, a = rnd(z) * 6.283, l = .4 + .5 * rnd(z + 1), u = age / l, v = (3 + 5 * rnd(z + 2)) * Math.sqrt(how), y = v * age - 7.5 * age * age, r = (.3 + (1 + 3 * rnd(z + 3)) * age) * how; if (u < 1 && y >= 0) g.dot([at[0] + Math.cos(a) * r, y, at[2] + Math.sin(a) * r], .1, SPRAY, .9 * (1 - u)); }
    smoke(g, add(at, [0, .2, 0]), Math.round(4 * how) + 1, 1.5 * how, SPRAY, .35 * how, .6, .32, 1.8, age, seed, 2.5 * how);
  }
  function blast(g, at, c, how, age, seed) {
    if (age < 0 || age > 1.5) return; const dusty = mix(DUST, c, .3);
    smoke(g, at, 16, 6 * how, dusty, .9 * how, .95, .4, 2, age, seed); ripple(g, at, null, g.pale(.6, c), how, 4 * how, .3, 1.9, age, 0); ripple(g, at, null, [1, 1, 1], how, 9 * how, .5, 1.4, age); ripple(g, at, Y, c, how, 12 * how, .8, 1, age); ripple(g, at, unit([1, 2, .6]), c, how, 9 * how, .7, .8, age);
    shower(g, at, null, Math.round(60 * how), 20 * how, c, .09, .9, 6, age, seed); if (at[1] < 7) fountain(g, at, Math.max(.5, 3.4 * how - at[1] * .3), age, seed);
  }
  function bigHit(g, at, c, age, seed, way) {
    ripple(g, at, null, BONE, .1, 1.9, .16, 2.4, age, 9); ripple(g, at, null, c, .2, 2.6, .3, 1.2, age); ripple(g, at, way || Y, BONE, .4, 3.8, .32, .7, age); smoke(g, at, 5, 3, mix(DUST, c, .3), .5, .5, .25, 1.6, age, seed); shower(g, at, null, 26, 13, mix(c, HOT, .35), .06, .4, 9, age, seed);
  }

  // ---- shapes of the storm that more than one move needs
  const across = (g, at, n, r, more) => { const x = unit(cross(n, Math.abs(n[1]) < .9 ? Y : [1, 0, 0])); g.put(at, s(x, r), s(cross(x, n), r), more); };
  /** Splashes all round a point, away from the eye's axis or from `n`; `back` pulls them against `n`. */
  function jets(g, at, n, count, r, long, wide, seed, col, { back = 0, full = 1, half = 0 } = {}) {
    const x = n ? unit(cross(n, Math.abs(n[1]) < .9 ? Y : [1, 0, 0])) : g.right, y = n ? cross(x, n) : g.up; g.kind('Jet', col);
    for (let k = 0; k < count; k++) { const z = k * 3.1 + seed * 17, a = (k + .7 * rnd(z)) / count * 6.283 + half, o = add(s(x, Math.cos(a)), y, Math.sin(a)), v = n ? unit(add(o, n, back * (.6 + .8 * rnd(z + 1)))) : o, l = long * (.45 + .9 * rnd(z + 2)), w = wide * (.6 + .6 * rnd(z + 3)), p = add(at, o, r); g.streak(p, add(p, v, l), w, { k: [l / w, 0, 0, 0], seed: rnd(z + 4) * 5, full }); }
  }
  /** A hit: a star of ink and white, a torn ring, and sparks. */
  function star(g, at, age, size, col, seed = 1, life = .26) {
    if (age < 0 || age >= life) return; const u = age / life, out = 1 - (1 - u) ** 3;
    jets(g, at, null, 8, size * (.3 + .5 * out), size * 1.25 * (1 - u), size * .24 * (1 - u) + .01, seed + 3, col);
    g.kind('Burst', col); g.facing(at, size * 1.5 * (1 - .5 * u) * (.9 + .2 * rnd(g.step12)), { k: [1 - u * .6, 0, 0, 0], seed });
    g.kind('Cut', col); g.facing(at, size * (.6 + 1.5 * out), { k: [.84, seed * 2 + u * 3, 2.4, .07 * (1 - u)], full: 1 - u * u });
    g.kind('Streak', { ...col, k: [1, 0, 0, 0] }); for (let k = 0; k < 12; k++) { const z = seed * 23 + k, a = rnd(z) * 6.283, o = add(s(g.right, Math.cos(a)), g.up, Math.sin(a)), p = add(at, o, size * (.5 + 2.4 * out * (.4 + .6 * rnd(z + 1)))); g.streak(p, add(p, o, size * (.3 + .7 * rnd(z + 2)) * (1 - u)), .03 * size, {}); }
  }
  /** An explosion, for a second or so. */
  function boom(g, at, age, size, col, seed = 1, life = 1.25) {
    if (age < 0 || age >= life) return; const u = age / life, open = 1 - Math.exp(-age * 8), thin = (1 - u) ** 2;
    g.kind('Ink', col); for (const [r, a, sp, sd] of [[1.5, .4, 2.2, 1], [1.9, 2.5, -1.5, 2], [1.65, 4.5, 1.8, 3]]) g.facing(at, size * r * (.4 + .8 * open), { k: [.66, a + age * sp, .9 * (1 - u) + .05, .25 * thin + .002], seed: sd + Math.floor(g.t * 6) }, .2, -.1);
    jets(g, at, null, 13, size * .55 * open, size * 1.5 * open * thin, size * .22 * thin + .01, seed + 8, col);
    g.kind('Boom', col); g.facing(at, size * 1.35 * (.25 + .75 * open + .12 * u), { k: [.72, u, 0, 0], seed });
    if (age < .22) { g.kind('Burst', col); g.facing(at, size * 1.9, { k: [1 - age * 3.4, 0, 0, 0], seed: seed + 2 }); }
    g.kind('Cut', col); g.facing(at, size * (.5 + 1.15 * open), { k: [.9, 0, 3.1, .045 * thin], full: 1 - u }); across(g, at, Y, size * (.5 + 1.5 * open), { k: [.9, 0, 3.1, .05 * thin], full: 1 - u });
    g.kind('Arc', col); g.facing(at, size * (.9 + .7 * open), { k: [.72, .28, .011, .7 * (1 - u)], seed, full: 1 - u });
    g.kind('Streak', { ...col, k: [1, 0, 0, 0] }); for (let k = 0; k < 26; k++) { const z = seed * 41 + k, o = ball(z), p = add(at, o, size * (.4 + 2.2 * open * (.35 + .65 * rnd(z + 1)))); g.streak(p, add(p, o, size * .5 * thin * (.3 + rnd(z + 2))), .022 * size, {}); }
  }
  /** Something thrown: a head of white light in a tail of ink. */
  function bolt(g, p, way, size, col, seed) {
    g.kind('Jet', col); g.streak(add(p, way, .45 * size), add(p, way, -4.2 * size), .44 * size, { k: [6, 0, 0, 0], seed }); g.kind('Core', col); g.facing(p, 1.25 * size, { k: [.17, 1, .7, g.t * 3] });
    g.kind('Cut', col); across(g, add(p, way, -.9 * size), way, .62 * size, { k: [.8, g.t * 20 + seed, 1.6, .06] });
  }
  const lights = (g, at, n, r, col, { up = 0, full = 1, in_ = false } = {}) => { g.kind('Streak', { ...col, k: [1, 0, 0, 0] }); for (let k = 0; k < n; k++) { const life = .25 + .3 * rnd(k + 3), c = g.t / life + rnd(k), m = Math.floor(c), u = c - m, z = k * 5.1 + m * 2.7, o = ball(z), d = in_ ? r * (1 - u) + .35 : .4 + r * u, p = add(add(at, o, d), Y, up * u); g.streak(p, add(p, o, (in_ ? 1 : .8) * (.25 + .5 * rnd(z + 2)) * (in_ ? 1 : -1) * r * .35), .010 + .024 * rnd(z + 3) ** 3, { full: Math.sin(Math.PI * u) * full }); } };

  const moves = {};

  // ================================================================ no move at all: what the bar alone does to whoever it belongs to. storm.js draws that
  moves.aura = { loop: 8, still: 6.4, ki: T => ease((T - .3) / 5.2) * (1 - ease((T - 7.3) / .6)),
    scene({ T, t, front, rival, tall, calm, ki }) {
      const at = add(HOME, Y, .05 * Math.sin(t * 1.6) + .12 * ki), pose = go(front, 1, []), open = POSES[front].Gather;
      return { figs: [{ name: front, at, face: 158, pose: shiver(mix(pose, open, .75 * ease((ki - .55) / .4)), t, calm ? 0 : .5 * sat((ki - .6) * 2.5)) }, { name: rival, at: add(HOME, AHEAD, 14), face: 338, pose: go(rival, 1, []) }],
        cam: { at: heartOf(at), yaw: WAY + 24 * Math.PI / 180, pitch: .06, far: (tall ? 5.4 : 4.5) + .5 * ki, x: tall ? 0 : -.08, y: .14, roll: -.05, fov: tall ? 52 : 44 }, blastAt: add(heartOf(at), [0, -1.1, 0]), power: .08 + .72 * ki, jolt: .010 * sat((ki - .7) * 3), glow: [.05, .05], rush: false, hit_: false, split: 0 };
    }, now() {}, behind() {}, before() {} };

  // ================================================================ blasts: seven in a row from both hands, then a big one
  { const SHOTS = [0, 1, 2, 3, 4, 5, 6].map(k => .5 + .16 * k), FLY = .28, WIND = 1.95, THROW = 3.45, HIT = THROW + FLY, GAP = 15, UP = .17, LINE = [AHEAD[0] * Math.cos(UP), Math.sin(UP), AHEAD[2] * Math.cos(UP)], FOE = add(HOME, LINE, GAP);
    moves.blasts = { loop: 6.4, still: 1.36,
      scene({ T, t, front, rival, tall }) {
        const wind = T > WIND && T < THROW ? ease((T - WIND - .2) / 1.1) : 0, last = SHOTS.filter(b => T >= b).pop() ?? -9, kick = Math.exp(-(T - last) * 14) * (T >= last ? 1 : 0), hit = T - HIT, back = hit > 0 ? 2.6 * (1 - Math.exp(-hit * 4)) * (1 - ease((T - 5.1) / .8)) : 0, flinch = Math.max(0, ...SHOTS.map(b => T > b + FLY ? Math.exp(-(T - b - FLY) * 9) : 0));
        const pose = shiver(go(front, T, [[.25, 'CastL', 14, 12], ...SHOTS.map((b, k) => [b - .05, k % 2 ? 'CastL' : 'CastR', 34, 22]), [1.75, 'Draw', 10, 8], [WIND + .2, 'PourDrawn', 4, 1], [THROW - .05, 'CastR', 34, 20], [4.5, 'Rest', 6, 3]]), t, wind * .7);
        const foes = go(rival, T, [...SHOTS.map((b, k) => [b + FLY, k % 2 ? 'HurtLeft' : 'Hurt', 30, 20]), [2.15, 'Rest', 7, 4], [HIT, 'Thrown', 22, 12], [5, 'Rest', 6, 4]]);
        return { figs: [{ name: front, at: add(add(HOME, LINE, -.05 * kick - (T > THROW ? .22 * Math.exp(-(T - THROW) * 5) : 0)), Y, .03 * wind), face: 158, pose }, { name: rival, at: add(add(FOE, LINE, back + .12 * flinch), Y, back * .25), face: 338, pose: foes, way: unit([-AHEAD[0] * back * .3, 1, -AHEAD[2] * back * .3]), lean: .8, white: flinch > .55 || hit > 0 && hit < .16 ? 1 : 0 }],
          cam: over(tall, { far: (tall ? 6.2 : 5.4) - .5 * wind + (T > THROW ? .5 * Math.exp(-(T - THROW) * 2) : 0) }), wind, hit, kick, last, lift: back * 1.25, jolt: .016 * kick + .012 * wind * wind + (hit > 0 ? .07 * Math.exp(-hit * 5) : 0), hit_: hit > 0 && hit < .085, split: hit > 0 ? Math.exp(-hit * 5) : 0, glow: [.05 + .55 * wind + .1 * kick, .05], rush: T > .5 && T < 1.7 || hit > 0 && hit < .6 };
      },
      ready(own, [q, r]) { // from the hands, to the heart of the other
        const { T, hit } = { T: own.T_, ...own }, kiln = q.name === 'Kiln'; own.to = r.heart; own.palm = kiln && !(T > THROW - .05) ? add(add(heartOf(q.at), AHEAD, .66), Y, .14) : hand(q, 'R');
        own.hands = [hand(q, 'R'), hand(q, 'L')]; const now = own.hands[SHOTS.indexOf(own.last) % 2] || own.palm; own.blastAt = own.kick > .03 ? now : own.palm; own.power = Math.max(.10, .9 * own.kick, own.wind, hit > 0 ? .8 * Math.exp(-hit * 2.6) : 0);
        own.lamp = hit > 0 && hit < 1.2 ? { at: own.to, far: 30, k: 3.5 * Math.exp(-hit * 3) } : { at: now, far: 9, k: 1.4 * own.kick };
        own.from = add(heartOf(HOME), Y, .25); own.fly = [];
        SHOTS.forEach((b, k) => { const u = (T - b) / FLY; if (u > 0 && u < 1) for (const side of kiln ? [0] : [-1, 1]) { const a = add(add(own.from, AHEAD, .9), q.side || [-AHEAD[2], 0, AHEAD[0]], (k % 2 ? -.34 : .34) + side * .16), z = add(add(heartOf(FOE), ball(k * 3 + side, .35)), [-AHEAD[2], 0, AHEAD[0]], side * .3); own.fly.push({ p: mix(a, z, u), way: unit(sub(z, a)), k: k + side * 9 }); } });
        const u = (T - THROW) / FLY; if (u > 0 && u < 1) { const a = add(own.from, AHEAD, 1), z = heartOf(FOE); own.big = { p: mix(a, z, u), way: unit(sub(z, a)) }; }
      },
      now(g) {
        const kiln = g.figures[0].name === 'Kiln', line = (a, b, w, c, k) => { const d = sub(b, a), m = add(a, d, .5); g.put(m, s(unit(cross(d, sub(g.eye, m))), w), s(d, .5), c, k, 0); };
        for (const b of g.fly) if (kiln) { line(add(b.p, b.way, -2.6), add(b.p, b.way, .4), .42, g.a, 1.1); g.dot(b.p, .85, g.a, .9); g.dot(b.p, .36, g.pale(.7), 2.4); } else { line(add(b.p, b.way, -1.9), add(b.p, b.way, .7), .17, g.a, 1.5); line(add(b.p, b.way, -.7), add(b.p, b.way, .8), .1, [1, 1, 1], 2); g.dot(b.p, .6, g.a, .7, 9, .05); }
        SHOTS.forEach((b, k) => { ripple(g, g.hands[k % 2], AHEAD, g.a, .15, .9, .18, 1.3, g.T - b); const age = g.T - b - FLY, at = add(heartOf(FOE), ball(k * 3, .35)); smoke(g, at, 3, 1.4, DUST, .4, .7, .3, 1.6, age, k, 1); ripple(g, at, null, g.a, .2, 1.5, .22, 1.6, age, 0); ripple(g, at, null, g.a, .2, 1.7, .28, .9, age); shower(g, at, null, 10, 7, g.a, .05, .5, 9, age, k); });
        if (g.wind > 0 || g.T > WIND && g.T < THROW) { const size = .16 + .42 * g.wind + .03 * Math.sin(g.t * 40); g.dot(g.palm, size * 2.6, g.a, .6); g.dot(g.palm, size, g.pale(.6), 2); g.dot(g.palm, size * 2.4, g.pale(.6), .9, 9, g.t * .2); if (g.wind >= .99) g.dot(g.palm, size * 3, g.a, .6, 2); }
        if (g.big) { const { p, way } = g.big, r = .8 * (1.9 + .12 * Math.sin(g.t * 40)); line(add(p, way, -2.5 - r * 3), add(p, way, r * .5), r, g.a, 1.1); g.dot(p, r * 1.7, g.a, .9); g.dot(p, r * .75, g.pale(.7), 2.4); g.dot(p, r * 1.9, g.a, .7, 9, g.t * .3); }
        ripple(g, g.hands[0], AHEAD, g.a, .15, .9, .18, 1.3, g.T - THROW); if (g.hit > 0) { const at = heartOf(FOE); ripple(g, at, null, g.a, .2, 1.5, .22, 1.6, g.hit, 0); ripple(g, at, null, g.a, .2, 1.7, .28, .9, g.hit); bigHit(g, at, g.a, g.hit, 50, LINE); }
      },
      behind(g) {
        const foe = heartOf(FOE);
        SHOTS.forEach((b, k) => { const age = g.T - b - FLY; star(g, add(add(foe, ball(k * 3, .5)), LINE, -.5), age, 1.25, {}, k, .30); });
        boom(g, add(foe, LINE, .2), g.hit, 3.5, {}, 4, 1.35);
        for (const b of g.fly) bolt(g, b.p, b.way, g.water ? .72 : 1, {}, b.k);
        if (g.big) { const { p, way } = g.big; g.kind('Ink'); g.facing(p, 2.2, { k: [.66, g.t * 9, 1.1, .26], seed: 2 }); g.facing(p, 2.0, { k: [.66, g.t * 9 + 3, 1.0, .22], seed: 5 }); bolt(g, p, way, 2.5, {}, 3); }
        if (g.T > THROW && g.T < THROW + .5) for (let k = 0; k < 4; k++) { const u = (g.T - THROW - .05 * k) / .4; if (u > 0 && u < 1) { g.kind('Cut'); across(g, add(add(g.from, AHEAD, 1), LINE, 2.6 * k), LINE, .6 + 1.7 * (1 - (1 - u) ** 2), { k: [.84, k * 2 + g.t * 6, 2.6, .07 * (1 - u)], full: 1 - u }); } }
        if (g.wind > 0) { g.kind('Ring'); g.facing(g.palm, 1.35 * (.5 + .5 * g.wind), { k: [.74, g.t * 1.3, 2.2, .09], seed: 3 + Math.floor(g.t * 8) * .37, full: g.wind }); lights(g, g.palm, 30, 1.9, {}, { in_: true, full: g.wind }); }
      },
      before(g) {
        SHOTS.forEach((b, k) => { const age = g.T - b; if (age < 0 || age > .2) return; const at = add(g.hands[k % 2], AHEAD, .15), u = age / .2; // the hand as it goes off
          jets(g, at, LINE, 7, .10, .75 * (1 - u), .13 * (1 - u) + .01, k + 20, {}, { back: .9 }); g.kind('Burst'); g.facing(at, .62 * (1 - u * .5), { k: [1 - u * .5, 0, 0, 0], seed: k }); g.kind('Cut'); across(g, add(at, LINE, .25 + u), LINE, .3 + .75 * (1 - (1 - u) ** 2), { k: [.82, k * 2, 2.2, .10 * (1 - u)], full: 1 - u }); });
        if (g.wind > 0) { const C = .07 + .30 * g.wind, at = g.palm; g.kind('Ink'); for (const [a, sp, sd] of [[0, 5, 1], [2.1, 5, 2], [4.2, 5, 3]]) g.facing(at, C * 4.6, { k: [.64, a + g.t * sp, .9, .17 * g.wind], seed: sd + Math.floor(g.t * 6) }); g.kind('Core'); g.facing(at, C / .17 * (1 + .04 * (g.step12 % 2)), { k: [.17, 1, sat(g.wind * 1.2), g.t * 1.6], full: sat(g.wind * 6) }); g.kind('Arc'); g.facing(at, .55 + .75 * g.wind, { k: [.70, .26, .011, .6], seed: 1, full: g.wind }); }
        if (g.T > THROW && g.T < THROW + .24) { const u = (g.T - THROW) / .24; star(g, add(g.hands[0], AHEAD, .3), u * .26, 1.15, {}, 9); }
      } };
  }

  // ================================================================ fists and feet: in, four quick ones, a heavy one
  { const IN = .30, NEAR = 1.22, HITS = [.66, .93, 1.20, 1.50], WIND = 1.75, SMASH = 2.62, END = 6, LINE = unit(add(AHEAD, Y, .22)), THERE = add(HOME, AHEAD, NEAR);
    const flown = T => T < SMASH ? 0 : 7.5 * (1 - Math.exp(-(T - SMASH) * 3.2)) * (1 - ease((T - 4.5) / .55)), near = T => T < IN ? 5.5 : 5.5 * (1 - ease((T - IN) / .26));
    moves.hits = { loop: END, still: 2.68,
      scene({ T, t, front, rival, tall }) {
        const d = T > 5.2 ? 5.5 * ease((T - 5.2) / .4) : near(T), wind = T > WIND && T < SMASH ? ease((T - WIND) / .7) : 0, hit = T - SMASH, all = [...HITS, SMASH], last = all.filter(b => T >= b).pop() ?? -9, tap = T >= last ? Math.exp(-(T - last) * 9) : 0, pushed = .10 * HITS.filter(b => T > b).length * (1 - ease((T - 4.5) / .5)), far = flown(T), dashing = d > .05 && d < 5.45;
        const pose = shiver(go(front, T, [[.12, 'Dash', 16, 8], [IN + .17, 'Back0', 26, 10], ...HITS.flatMap((b, k) => [[b - .05, 'Land' + k, 46, 24], ...(k < 3 ? [[b + .12, 'Back' + (k + 1), 26, 10]] : [])]), [WIND, 'Wound', 9, 6], [SMASH - .06, 'Heavy', 46, 22], [3.5, 'Rest', 5, 3], [5.2, 'Guard', 12, 8], [5.6, 'Rest', 9, 5]]), t, wind * .8);
        const foes = go(rival, T, [...HITS.map((b, k) => [b, k % 2 ? 'HurtLeft' : 'Hurt', 34, 22]), [WIND + .15, 'Hurt', 5, 3], [SMASH, 'Thrown', 26, 14], [4.0, 'Rest', 7, 5], [4.5, 'Dash', 14, 6], [5.0, 'Rest', 12, 8]]), spin = hit > .12 && T < 4.1 ? -360 * ease((hit - .12) / 1.1) : 0;
        const side = WAY - 72 * Math.PI / 180, wide = sat(far / 7);
        return { figs: [{ name: front, at: add(HOME, AHEAD, -d + .10 * tap), face: 158, pose, way: AHEAD, lean: dashing && T < 1 ? .62 * sat(d * 2) : 0 }, { name: rival, at: add(add(THERE, AHEAD, pushed), LINE, far), face: 338, pose: foes, spin, white: tap > .6 ? 1 : 0 }],
          cam: { at: add(add(heartOf(HOME), AHEAD, .55 + .5 * far - (T > 5.2 || T < .6 ? .35 * d : 0)), Y, .1 * far), yaw: side, pitch: -.02, far: (tall ? 6.6 : 4.5) + (tall ? 1.15 : .72) * far + (T > 5.2 || T < .6 ? .55 * d : 0) - .35 * wind, x: 0, y: -.02, roll: -.10 - .05 * wind, fov: tall ? 50 : 44 },
          T_: T, d, wind, hit, tap, last, far, wide, dashing, jolt: .035 * tap * (last === SMASH ? 2.2 : 1) + .012 * wind, hit_: hit > 0 && hit < .085, split: hit > 0 ? Math.exp(-hit * 5) : .3 * tap, glow: [.05 + (dashing ? .55 : 0) + .5 * wind, .05], rush: tap > .2 };
      },
      ready(own, [q, r]) { const T = own.T_, k = [...HITS, SMASH].indexOf(own.last), foot = q.name === 'Tarn'; own.at = add(mix(q.heart, r.heart, .66), Y, .22); own.spot = add(add(heartOf(HOME), AHEAD, NEAR * .66), Y, .24); own.limb = foot && T > HITS[2] - .15 && T < HITS[3] + .1 ? toe(q, T < HITS[2] + .12 ? 'R' : 'L') : foot && T > WIND ? toe(q, 'R') : hand(q, k % 2 === 0 && T > own.last + .1 && T < WIND ? 'L' : 'R'); own.blastAt = own.wind > .02 ? own.limb : own.spot; own.power = Math.max(.14, .75 * own.tap, .7 * own.wind); own.lamp = { at: own.tap > .05 ? own.spot : own.limb, far: own.last === SMASH ? 14 : 7, k: 4 * own.tap * (own.last === SMASH ? 1 : .4) }; },
      now(g) {
        const [q, r] = g.figures;
        HITS.forEach((b, k) => { const age = g.T - b; ripple(g, g.spot, null, BONE, .1, .8, .1, 1.6, age, 9); ripple(g, g.spot, null, g.a, .2, 1, .18, .7, age); shower(g, g.spot, null, 9, 7, mix(g.a, HOT, .35), .045, .4, 9, age, k); });
        bigHit(g, g.spot, g.a, g.hit, 7, LINE); ripple(g, g.limb, null, g.a, .5, 1.6, .2, .7, g.T - SMASH + .12);
        const strip = (a, b, w, c, k) => { const d = sub(b, a), m = add(a, d, .5); g.put(m, s(unit(cross(d, sub(g.eye, m))), w), s(d, .5), c, k, 0); };
        for (const b of [...HITS, SMASH]) { const u = (g.T - b + .07) / .2; if (u > 0 && u < 1) strip(add(g.limb, add(AHEAD, Y, .35), -.9), g.limb, .2, g.a, 2.2 * (1 - u)); }
        if (g.dashing) strip(add(q.heart, AHEAD, -3), q.heart, .5, g.a, 1); if (g.hit > 0 && g.hit < .8) { strip(add(r.heart, LINE, -Math.min(4, g.far)), r.heart, .4, BONE, .6 * (1 - g.hit / .8)); for (let k = 0; k < 9; k++) smoke(g, add(add(g.spot, LINE, flown(SMASH + k * .05) - 0), Y, 0), 1, 1, mix(DUST, SPRAY, .5), .45, .6, .28, 1.6, g.hit - k * .05, k); }
      },
      behind(g) {
        const [q, r] = g.figures, body = add(r.heart, LINE, -.2);
        if (g.dashing) { g.kind('Jet'); g.streak(add(q.heart, AHEAD, .9), add(q.heart, AHEAD, -Math.min(4.5, 1 + (5.5 - g.d) * 1.2)), .75, { k: [6, 0, 0, 0], seed: 2 }); }
        HITS.forEach((b, k) => { const age = g.T - b + .07, u = age / .30; if (u > 0 && u < 1) { const way = k % 2 ? -1 : 1; g.kind('Ink'); g.facing(add(add(g.spot, AHEAD, -.5), Y, .1), 1.3, { k: [.66, way * (-2.5 + 2.1 * ease(u * 2.4)), 1.15 * (1 - u * .6), .28 * (1 - u)], seed: k + 2 }, .2 * way, .2); } });
        if (g.hit > 0) { // thrown through the air: a tail of ink, and rings it has burst through
          const u = sat(g.hit / 1.1), long = Math.min(6.5, g.far); if (u < 1 && long > .2) { g.kind('Jet'); g.streak(add(body, LINE, .7), add(body, LINE, -long * (1 - u * .5)), .85 * (1 - u) + .02, { k: [long / .85, 0, 0, 0], seed: 4 }); }
          for (let k = 0; k < 4; k++) { const a = g.hit - .045 * k, v = a / .55; if (v > 0 && v < 1) { const p = add(g.spot, LINE, 1.5 * k + .3); g.kind('Cut'); across(g, p, LINE, (.8 + 1.5 * (1 - (1 - v) ** 3)) * (1 - .1 * k), { k: [.84, k + g.t * 3, 3.1, .07 * (1 - v)], full: 1 - v }); } }
          g.kind('Ink'); for (const [a, sp, sd] of [[.4, 2, 1], [2.5, -2, 2], [4.5, 2, 3]]) { const v = g.hit / .7; if (v < 1) g.facing(g.spot, 2.3 * (.6 + .5 * (1 - (1 - v) ** 3)), { k: [.66, a + g.hit * sp, 1 * (1 - v) + .02, .30 * (1 - v)], seed: sd }); }
        }
        if (g.wind > 0) { const C = .30 + .3 * g.wind; g.kind('Aura'); const root = add(add(q.heart, [0, -1.45, 0]), g.look, .5); g.put(add(root, Y, 1.75 * (.5 + .5 * g.wind)), s(g.right, 1.35), s(Y, 1.75 * (.5 + .5 * g.wind)), { k: [g.water ? 1 : 0, .8, 0, 0], seed: 3, full: g.wind * .85 }); lights(g, g.limb, 26, 1.7, {}, { in_: true, full: g.wind }); }
      },
      before(g) {
        HITS.forEach((b, k) => { const age = g.T - b, u = (age + .06) / .24, way = k % 2 ? -1 : 1; if (u > 0 && u < 1) { g.kind('Cut'); g.facing(add(add(g.spot, AHEAD, -.5), g.look, -.3), 1.15, { k: [.66, way * (-2.4 + 2.2 * ease(u * 2.2)), .95 * (1 - u * .5), .15 * (1 - u)], full: 1 }, .2 * way, .2); } star(g, add(g.spot, g.look, -.35), age, .62, {}, k + 1, .22); });
        if (g.wind > 0) { const C = .05 + .15 * g.wind; g.kind('Core'); g.facing(g.limb, C / .17 * (1 + .05 * (g.step12 % 2)), { k: [.17, 1, 1, g.t * 2], full: sat(g.wind * 5) }); g.kind('Arc'); g.facing(g.limb, .75, { k: [.66, .36, .014, .6], seed: 2, full: g.wind }); g.kind('Ink'); g.facing(g.limb, .8, { k: [.66, g.t * 6, 1, .16], seed: 1, full: g.wind }); }
        star(g, add(g.spot, g.look, -.2), g.hit, 1.45, {}, 5, .42);
      } };
  }

  // ================================================================ a dash, low over the water
  { const R = 18, ON = .75, OFF = 4.5, LOOP = 6, N = 600, speed = T => ease((T - ON) / .22) * (1 - ease((T - OFF) / .4)), dist = [0]; for (let k = 1; k <= N; k++) dist.push(dist[k - 1] + speed((k - .5) / N * LOOP));
    const turned = T => { const x = sat(T / LOOP) * N, i = Math.min(N - 1, Math.floor(x)); return (dist[i] + (dist[i + 1] - dist[i]) * (x - i)) / dist[N] * 2 * Math.PI; }, path = (T, y = 0) => { const a = turned(T) + 2.2; return [R * Math.sin(a), y, R * Math.cos(a)]; }, head = T => { const a = turned(T) + 2.2; return [Math.cos(a), 0, -Math.sin(a)]; };
    moves.dash = { loop: LOOP, still: 2.4,
      scene({ T, t, front, rival, tall }) {
        const v = speed(T), at = path(T, 1.15 + .12 * Math.sin(t * 2)), way = head(T), lag = head(Math.max(0, T - .10)), face = Math.atan2(way[0], way[2]) * 180 / Math.PI, go_ = T - ON, pose = go(front, T, [[ON - .3, 'Gather', 12, 8], [ON, 'Dash', 16, 9], [OFF, 'Burst', 14, 10], [OFF + .6, 'Rest', 6, 4]]);
        if (v > .5) { const k = Math.sin(t * 9) * 5; pose[18] += k; pose[22] -= k; }
        return { figs: [{ name: front, at, face, pose, way: unit(add(way, [-Math.sin(turned(T) + 2.2), 0, -Math.cos(turned(T) + 2.2)], .22)), lean: .80 * v, stream: unit(add(s(way, -1.6 * v), Y, 1 - .7 * v)) }, { name: rival, at: [0, 6, 0], face: face - 90, pose: go(rival, T, []) }],
          cam: { at: add(heartOf(at), way, .9 * v), yaw: Math.atan2(lag[0], lag[2]) + (tall ? .42 : .62), pitch: .05, far: (tall ? 6.4 : 5) + .5 * v, x: tall ? 0 : -.16, y: .12, roll: -.10 - .08 * v, fov: (tall ? 54 : 46) + 8 * v },
          T_: T, v, way, go_, stop: T - OFF, jolt: .018 * v + (go_ > 0 ? .05 * Math.exp(-go_ * 6) : 0), hit_: false, split: .55 * v, power: .2 + .6 * v, glow: [.05 + .55 * v, .05], rush: v > .3 };
      },
      ready(own, [q]) { own.blastAt = add(q.heart, own.way, .9); own.lamp = { at: add(q.heart, [0, -.6, 0]), far: 9, k: 1.6 * own.v }; },
      now(g) {
        const q = g.figures[0], [v, way] = [g.v, g.way], strip = (a, b, w, c, k) => { const d = sub(b, a), m = add(a, d, .5); g.put(m, s(unit(cross(d, sub(g.eye, m))), w), s(d, .5), c, k, 0); };
        for (let k = 0; k < 10; k++) { const a = path(g.T - .03 * k), b = path(g.T - .03 * (k + 1)); if (len(sub(a, b)) > .01) strip([b[0], q.heart[1], b[2]], [a[0], q.heart[1], a[2]], .42 * (1 - k / 10), g.a, .75 * (1 - k / 10) * v); }
        const from = heartOf(path(ON, 1.15)); ripple(g, from, way, g.a, .4, 2.8, .35, 1, g.go_); smoke(g, from, 4, 2, SPRAY, .4, .45, .2, 1.6, g.go_, 3); fountain(g, from, 1.2, g.go_, 2);
        for (let k = 0; k < 22; k++) { const life = .5 + .6 * rnd(k), c = g.t / life + rnd(k + 2), n = Math.floor(c), u = c - n, z = k * 3 + n * 1.7, p = path(Math.max(0, g.T - u * life), 1.5); if (v > .2) g.dot(add(p, [(rnd(z) - .5) * 1.2, rnd(z + 1) * 1.6 + 2 * u * life, (rnd(z + 2) - .5) * 1.2]), .03 + .03 * rnd(z + 3), g.pale(.3), 2 * (1 - u) * v); }
      },
      behind(g) {
        const q = g.figures[0], { v, way, T } = g, side = unit(cross(Y, way)), h = q.heart;
        // the wake: it cuts the water open on both sides
        g.kind('Jet'); for (let k = 0; k < 26; k++) for (const sd of [-1, 1]) { const c = Math.floor(g.t * 30) - k, age = g.t - c / 30 - .05, when = T - age; if (when < ON + .1 || when > OFF + .35 || age < -.06) continue; const u = (age + .06) / .85, z = c * 3.3 + sd, l = (.9 + 1.1 * rnd(z)) * Math.sin(Math.PI * Math.min(1, .12 + u * 1.1)) * (1 - u * .4); if (u >= 1 || l < .05) continue; const p = path(when, .02), o = s(unit(cross(Y, head(when))), sd), f = add(p, o, .35 + 1.3 * u); g.streak(f, add(add(f, o, l * .75), Y, l), .24 * (1 - u * .5), { k: [l / .24, 0, 0, 0], seed: rnd(z + 1) * 5 }); }
        if (g.go_ > 0 && g.go_ < .8) { const from = heartOf(path(ON, 1.15)), d0 = head(ON), u = g.go_ / .8, o = 1 - (1 - u) ** 3; star(g, from, g.go_, 1.7, {}, 3, .35); g.kind('Ring'); across(g, from, d0, 1 + 1.9 * o, { k: [.74, g.t, 3, .10 * (1 - u) + .01], seed: 2, full: 1 - u }); g.kind('Cut'); across(g, from, d0, .8 + 2.6 * o, { k: [.84, g.t * 4, 3.1, .08 * (1 - u)], full: 1 - u }); jets(g, [from[0], .05, from[2]], Y, 12, .5 + o, 1.7 * Math.sin(Math.PI * Math.min(1, u + .2)), .2, 4, {}, { back: 1.3 }); }
        if (v < .03) return;
        const back = unit(add(s(way, -1), Y, .07)), nose = add(h, way, 1.5), L = 2.7 * (.3 + .7 * v), m = add(nose, back, L), x = unit(cross(back, sub(g.eye, m)));
        g.kind('Jet'); for (const [a, r, l, w] of [[.5, .75, 3.9, .28], [2.5, .85, 3.3, .24], [4.2, .8, 4.3, .26], [5.6, .7, 3.0, .20]]) { const o = add(s(side, Math.cos(a + g.t * 1.5) * r), Y, Math.sin(a + g.t * 1.5) * r), p = add(add(h, o, .9), way, .5); g.streak(p, add(p, add(back, o, .10), l * v), w, { k: [l / w, 0, 0, 0], seed: a, full: v }); }
        g.kind('Aura'); g.put(add(m, g.look, .35), s(x, 1.25), s(back, L), { k: [g.water ? 1 : 0, 1, 0, 0], seed: 3, full: v * .95 });
        g.kind('Streak', { k: [1, 0, 0, 0] }); for (let k = 0; k < 54; k++) { const life = .16 + .16 * rnd(k), c = g.t / life + rnd(k + 4), n = Math.floor(c), u = c - n, z = k * 5.1 + n * 2.7, a = rnd(z) * 6.283, r = .9 + 1.5 * rnd(z + 1), p = add(add(add(h, way, 4.5 - 10 * u), side, Math.cos(a) * r), Y, Math.sin(a) * r); if (p[1] > .05) g.streak(p, add(p, way, -.8 - 2 * rnd(z + 2)), .010 + .026 * rnd(z + 3) ** 3, { full: Math.sin(Math.PI * u) * v * .85 }); }
      },
      before(g) {
        const q = g.figures[0], { v, way } = g, h = q.heart; if (v < .03) return;
        for (let k = 0; k < 4; k++) { const u = (g.t * 2.3 + k * .25) % 1, p = add(h, way, 1.7 - 4.4 * u), r = .35 + 1.35 * Math.sqrt(u); g.kind('Cut'); across(g, p, way, r, { k: [.82, k * 2.1 + g.t * 7, 1.5, .09 * (1 - u)], full: v * (1 - u) }); } // the air it pushes aside
        g.kind('Cut'); for (const [a, sp] of [[0, 9], [3.1, 9]]) across(g, add(h, way, 1.25), way, .95, { k: [.74, a + g.t * sp, .9, .10], full: v });
        g.kind('Arc'); g.facing(add(h, way, .3), 1.5, { k: [.70, .42, .010, .38], seed: 2, full: v });
      } };
  }

  // ================================================================ two beams that meet
  { const FIRE = .95, MEET = 1.10, WON = 4.5, HIT = 4.78, OUT = 5.05, GAP = 13, UP = .10, LINE = [AHEAD[0] * Math.cos(UP), Math.sin(UP), AHEAD[2] * Math.cos(UP)], FOE = add(HOME, LINE, GAP);
    moves.clash = { loop: 6.8, still: 2.6,
      scene({ T, t, front, rival, tall, calm }) {
        const hit = T - HIT, lock = T > MEET && T < HIT, wind = T < FIRE ? ease((T - .15) / .7) : 0, out = 1 - sat((T - OUT) / .2), on = T > FIRE && T < OUT + .2, give = .47 + .11 * Math.sin((T - MEET) * 2.3) * sat(T - MEET) + .025 * Math.sin(T * 9), part = T < WON ? give : give + (1 - give) * ease((T - WON) / (HIT - WON));
        const back = hit > 0 ? 4 * (1 - Math.exp(-hit * 3.5)) * (1 - ease((T - 5.9) / .8)) : 0, strain = lock ? 1 : 0;
        return { figs: [{ name: front, at: add(HOME, LINE, .05 * strain * Math.sin(t * 50) * (calm ? 0 : 1)), face: 158, pose: shiver(go(front, T, [[.1, 'PourDrawn', 7, 3], [FIRE - .04, 'Pour', 30, 16], [5.5, 'Rest', 5, 3]]), t, strain * .9) }, { name: rival, at: add(add(FOE, LINE, back + .05 * strain * Math.sin(t * 47) * (calm ? 0 : 1)), Y, back * .2), face: 338, pose: shiver(go(rival, T, [[.1, 'PourDrawn', 7, 3], [FIRE - .04, 'Pour', 30, 16], [HIT, 'Thrown', 24, 12], [5.8, 'Rest', 6, 4]]), t, strain * .9), spin: hit > 0 ? -360 * ease(hit / 1.1) : 0, white: hit > 0 && hit < .16 ? 1 : 0 }],
          cam: { at: add(heartOf(HOME), LINE, (tall ? 4.4 : 4.6) + (hit > 0 ? .9 * ease(hit / .5) * (1 - ease((T - 5.7) / .8)) : 0)), yaw: WAY + (tall ? 30 : 58) * Math.PI / 180, pitch: .07, far: (tall ? 12.5 : 9.2) + (hit > 0 ? 2.4 * ease(hit / .5) * (1 - ease((T - 5.7) / .8)) : 0), x: 0, y: .10, roll: -.13, fov: tall ? 54 : 46 },
          T_: T, wind, lock, on, out, part, hit, jolt: .03 * strain + (hit > 0 ? .10 * Math.exp(-hit * 4) : 0), hit_: hit > 0 && hit < .085 || T > MEET && T < MEET + .07, split: hit > 0 ? Math.exp(-hit * 4) : .35 * strain, power: .15 + .8 * Math.max(wind, on ? out : 0), glow: [.05 + .5 * (wind + (on ? out : 0)), .05 + (T < HIT ? .5 * (wind + (on ? 1 : 0)) : 0)], rush: on, struck: 0 };
      },
      ready(own, [q, r]) {
        const T = own.T_, a = add(add(heartOf(HOME), LINE, 1.15), Y, .2), b = add(add(heartOf(FOE), LINE, -1.15), Y, .2), span = len(sub(b, a)), way = unit(sub(b, a)); Object.assign(own, { a_: a, b_: b, way, span, reach: T < MEET ? Math.min(.47 * span, (T - FIRE) * 75) : own.part * span }); own.theirs = T < MEET ? Math.min(.53 * span, (T - FIRE) * 75) : span - own.reach; own.meet = add(a, way, own.reach);
        own.blastAt = a; own.lamp = { at: own.meet, far: 32, k: own.on ? 4 * own.out : 0, c: BONE };
      },
      now(g) {
        if (g.wind > 0) for (const [p, c] of [[g.a_, g.a], [g.b_, g.foe]]) { const size = .16 + .42 * g.wind; g.dot(p, size * 2.6, c, .6); g.dot(p, size, g.pale(.6, c), 2); g.dot(p, size * 2.4, g.pale(.6, c), .9, 9, g.t * .2); }
        if (!g.on) { blast(g, g.b_, g.a, 1.3, g.hit, 3); return; }
        const kiln = g.figures[0].name === 'Kiln'; g.ray(g.a_, g.way, g.reach, 1.3 * g.out, g.a, kiln); if (g.theirs > .5) g.ray(g.b_, s(g.way, -1), g.theirs, 1.3 * g.out, g.foe, !kiln);
        if (g.lock) { const at = g.meet, beat = 1 + .12 * Math.sin(g.t * 47) + .1 * Math.sin(g.t * 71); g.dot(at, 3.6 * beat, mix(g.a, g.foe, .5), .5); g.dot(at, 1.4 * beat, [1, 1, 1], 1.8); g.dot(at, 4.5 * beat, [1, 1, 1], 1, 9, g.t * .05); for (let k = 0; k < 4; k++) { const u = (g.t * 2.2 + k * .25) % 1, x = unit(cross(g.way, Y)); g.put(at, s(x, .8 + 5 * u), s(cross(x, g.way), .8 + 5 * u), k % 2 ? g.foe : g.a, 1 - u, 2, 0, u); } }
        ripple(g, g.meet, null, [1, 1, 1], .5, 8, .45, 1.5, g.T - MEET); ripple(g, g.meet, null, [1, 1, 1], .5, 5, .25, 2.4, g.T - MEET, 9); blast(g, g.b_, g.a, 1.3, g.hit, 3);
      },
      behind(g) {
        const theirs_ = { ...g.INK2 }, at = g.meet, n = g.way;
        if (g.lock || g.T > HIT && g.T < OUT) { // ink thrown round where they meet
          g.kind('Ring'); across(g, at, n, 2.5, { k: [.74, g.t, 1.5, .09], seed: 3 + Math.floor(g.t * 8) * .37 }); g.kind('Ring', theirs_); across(g, at, n, 2.5, { k: [.74, g.t + 3.1, 1.5, .09], seed: 5 + Math.floor(g.t * 8) * .37 });
          g.kind('Ink'); for (const [r, a, sp, sd] of [[2.3, .4, 2.2, 1], [2.9, 2.5, -1.6, 2], [2.6, 4.5, 1.9, 3]]) g.facing(at, r, { k: [.66, a + g.t * sp, 1, .24], seed: sd + Math.floor(g.t * 6) });
        }
        boom(g, add(g.b_, n, .8), g.hit, 3.5, {}, 7, 1.5);
      },
      before(g) {
        const theirs_ = { ...g.INK2 }, n = g.way, full = g.on ? g.out : 0, both = [[g.a_, n, g.reach, {}], [g.b_, s(n, -1), g.theirs, theirs_]];
        if (g.wind > 0) for (const [p, , , col] of both) { g.kind('Core', col); g.facing(p, (.10 + .30 * g.wind) / .17, { k: [.17, 1, g.wind, g.t * 1.4], full: sat(g.wind * 5) }); g.kind('Arc', col); g.facing(p, 1.3 * g.wind + .2, { k: [.7, .22, .010, .6], seed: 1, full: g.wind }); }
        if (!g.on) return; const push = 1 + .12 * Math.sin(g.t * 31);
        for (const [p, way, reach, col] of both) if (reach > .6) {
          const mid = add(p, way, reach / 2), x = unit(cross(way, sub(g.eye, mid))); g.kind('Beam', col); g.put(mid, s(x, 1.75 * push), s(way, reach / 2 + .15), { k: [reach / 1.25, 1, .76 * full, 0], seed: 4, full: Math.min(1, full * 1.4) });
          g.kind('Cut', col); for (let k = 0; k < 4; k++) { const u = (g.t * 2.2 + k * .25) % 1; if (u * 12 < reach) across(g, add(p, way, u * 12), way, .8 + .7 * u, { k: [.8, k * 2.4 + g.t * 9, 1.25, .05], full: (1 - u) * full }); }
          g.kind('Core', col); g.facing(p, 1.5 * full + .02, { k: [.17, 1, .35, g.t * 1.4] }); g.kind('Arc', col); g.facing(p, 1.35, { k: [.7, .25, .010, .5], seed: 2, full });
        }
        if (g.T < MEET - .02 || g.T > HIT) return; const at = g.meet, seed = Math.floor(g.step12 / 2), age = g.T - MEET, first = Math.exp(-age * 5);
        jets(g, at, n, 11, .5, 2.3, .46, seed, {}, { back: -.55, half: .2 }); jets(g, at, s(n, -1), 11, .5, 2.3, .46, seed + 5, theirs_, { back: -.55 }); // each is pushed back towards its own
        g.kind('Burst'); g.facing(at, (2.5 + 2 * first) * (.88 + .24 * rnd(g.step12)), { k: [1, 0, 0, 0], seed: 2 }); g.kind('Burst', theirs_); g.facing(at, (2.0 + 2 * first) * (.88 + .24 * rnd(g.step12 + 5)), { k: [1, 0, 0, 0], seed: 6 });
        for (let k = 0; k < 4; k++) { const u = (g.t * 1.9 + k * .25) % 1; g.kind('Cut', k % 2 ? theirs_ : {}); across(g, at, n, .8 + 2.3 * u, { k: [.84, k * 2 + g.t * 5, 2.2, .07 * (1 - u)], full: 1 - u }); }
        g.kind('Core', { mid: [1, 1, 1], halo: g.ink.halo, hot: [1, 1, 1] }); g.facing(at, 2.5 * push, { k: [.17, 1, .8, g.t * 2] }); g.kind('Arc'); g.facing(at, 2.4, { k: [.72, .30, .011, .7], seed: 3 }); g.kind('Arc', theirs_); g.facing(at, 1.9, { k: [.72, .34, .012, .6], seed: 4 });
        g.kind('Streak', { k: [1, 0, 0, 0] }); for (let k = 0; k < 26; k++) { const z = seed * 7 + k, a = rnd(z) * 6.283, x = unit(cross(n, Y)), o = add(s(x, Math.cos(a)), cross(x, n), Math.sin(a)), p = add(at, o, .8 + 1.9 * rnd(z + 1)); g.streak(p, add(add(p, o, .4 + .9 * rnd(z + 3)), n, rnd(z + 4) - .5), .028, { mid: rnd(z + 5) > .5 ? g.ink.mid : g.INK2.mid }); }
      } };
  }

  // ================================================================ going up into the last form
  { const OPEN = 2.35, BEAT = .97, LOOP = 7;
    moves.power = { loop: LOOP, still: 3.4,
      scene({ T, t, front, rival, tall, calm }) {
        const open = T - OPEN, up = open > 0, curl = ease((T - .15) / .6) * (up ? 0 : 1), press = up ? 0 : (sat(T / OPEN)) ** 2, rest = ease((T - 6.0) / .6), name = front, calmly = calm ? 0 : 1;
        const at = [-4, 1.15 + .25 * sat(T / OPEN) * (1 - rest), 9], a = T / OPEN, turned = up ? 14 + 12 * sat(open / 3) : -46 + 60 * ease(a);
        return { figs: [{ name, at, face: 158, form: up ? 4 : 3, white: T < .18 ? 1 - T / .18 : up && open < .22 ? 1 - open / .22 : T > LOOP - .3 ? ease((T - LOOP + .3) / .3) : 0, pose: shiver(go(name, T, [[.15, 'Curl', 7, 5], [OPEN, 'Burst', 18, 14], [6.0, 'Rest', 6, 4]]), t, (press * 3 + (up ? 3 * Math.exp(-open * 4) : 0)) * calmly) }, { name: rival, at: [0, -50, 0], face: 0, pose: K.POSE[rival], gone: true }],
          cam: { at: add(heartOf(at), Y, .15 + (up ? .15 : 0)), yaw: WAY + Math.PI + turned * Math.PI / 180, pitch: up ? -.02 + .10 * (1 - Math.exp(-open * 3)) : .05 - .03 * a, far: (tall ? 1.35 : 1) * (up ? 3.6 + 1.9 * (1 - Math.exp(-open * 5)) : 4.3 - 1.0 * ease(a)), x: 0, y: up ? .06 : .02, roll: -.05, fov: tall ? 54 : 46 },
          T_: T, open, up, curl, press, top: up, gather: (up ? 1 - rest : .42 * curl * (.4 + .6 * a)), beat: T > .5 ? ((T - .5) % BEAT) / BEAT : 1, full: up ? open : -1, jolt: .03 * press + (up ? .10 * Math.exp(-open * 4) : 0), hit_: open > 0 && open < .085, split: up ? Math.exp(-open * 4) : .2 * press, power: up ? .55 + .4 * Math.exp(-open * 2) : .15 + .55 * press, glow: [up ? 1.1 * (1 - rest) + .5 : .45 + 1.1 * a * curl, 0], rush: up && open < .8, lamp: { at: [-4, 2.4, 9], far: 32, k: up ? 7 * Math.exp(-open * 5) : 0 } };
      },
      ready(own, [q]) { own.blastAt = own.up ? add(q.heart, [0, -1.2, 0]) : q.heart; },
      now(g) {
        const h = g.figures[0].heart, c = g.a;
        if (!g.up) { for (let k = 0; k < 16; k++) { const life = .22, n = Math.floor(g.t / life + k / 16), u = (g.t / life + k / 16) % 1, z = k * 7 + n * 3, o = ball(z, 1.4 + 1.2 * rnd(z)); g.dot(add(h, o, 1 - u * .92), .05, c, 2 * (1 - u) * g.curl); } for (let k = 0; k < 2; k++) { const n = Math.floor(g.t / .15) - k; ripple(g, h, null, c, 3, .4, .28, .7 * g.curl, g.t - n * .15); } return; }
        const o = g.open; if (o < .15) g.dot(h, 1.3, [1, 1, 1], 1.6 * (1 - o / .15)); smoke(g, h, 14, 5, mix(c, SPRAY, .7), .7, .9, .3, 2.4, o, 2); ripple(g, h, null, [1, 1, 1], .5, 9, .5, 1.6, o); ripple(g, h, null, c, .5, 6, .7, 1.3, o); ripple(g, h, Y, c, .5, 12, .8, 1.1, o); ripple(g, h, null, g.pale(.5), .8, 3, .2, 1.5, o, 0); shower(g, h, [0, 2, 0], 70, 15, c, .07, 1, 2, o, 4); fountain(g, h, 2.4, o, 6);
        for (let k = 0; k < 26; k++) { const life = .5 + .6 * rnd(k), q = g.t / life + rnd(k + 2), n = Math.floor(q), u = q - n, z = k * 3 + n * 1.7; g.dot(add(h, [(rnd(z) - .5) * 1.2, rnd(z + 1) * 1.6 - 1 + 2.4 * u * life, (rnd(z + 2) - .5) * 1.2]), .03 + .03 * rnd(z + 3), g.pale(.3), 2 * (1 - u)); }
        if (g.figures[0].name === 'Kiln') for (let k = 0; k < 2; k++) { const a = g.t * 1.7 + k * 2.094; g.dot(add(h, [Math.cos(a) * .95, .24 * Math.sin(a * 1.3), Math.sin(a) * .95]), .17, c, 1.4, 9); } else g.dot(h, 1.35, c, .2, 7);
      },
      behind(g) {
        const h = g.figures[0].heart; g.chargeBehind();
        if (!g.up && g.curl > 0) { g.kind('Ink'); for (const [r, a, sp, sd] of [[2.7, .4, 1.6, 1], [3.0, 2.4, -1.3, 2], [2.6, 4.6, 1.5, 3]]) g.facing(h, r * (1 - .42 * g.press), { k: [.66, a + g.t * sp, .95 * g.curl, .12 + .16 * g.press], seed: sd + Math.floor(g.t * 5) * .13, full: g.curl }); lights(g, h, 46, 3, {}, { in_: true, full: g.curl }); }
        if (g.up) boom(g, add(h, g.look, 1), g.open, 2.6, {}, 2, 1.1);
      },
      before(g) {
        const h = g.figures[0].heart;
        if (!g.up) { const p = g.press; g.kind('Arc'); g.facing(add(h, g.look, -.4), 1.35, { k: [.70, .46, .012, .25 + .7 * p], seed: 2, full: g.curl }); g.facing(h, 2.1, { k: [.72, .24, .010, .5 * p], seed: 3, full: g.curl }); for (let k = 0; k < 2; k++) { const u = (g.t * 2.6 + k * .5) % 1; g.kind('Cut'); g.facing(h, 2.6 - 1.9 * u, { k: [.84, k * 2 + g.t * 3, 2.2, .05 * u + .004], full: u * g.curl }); } return; }
        g.chargeBefore(); const u = g.open / .7; if (u < 1) { g.kind('Cut'); const o = 1 - (1 - u) ** 3; g.facing(h, .8 + 3.6 * o, { k: [.86, 0, 3.1, .06 * (1 - u)], full: 1 - u }); across(g, h, unit([.5, 1, .2]), .8 + 3 * o, { k: [.86, 0, 3.1, .07 * (1 - u)], full: 1 - u }); }
      } };
  }

  // ================================================================ the finales: Eruption and Maelstrom
  { const CALL = .95, MARK = 1.15, LOOP = 7, GAP = 14, KILN = add(add(HOME, AHEAD, GAP), Y, -2.6), TARN = add(add(HOME, AHEAD, GAP), Y, .4), GO = 2.75, STOP = 4.5;
    const foot = [KILN[0], .05, KILN[2]], mid = heartOf(TARN);
    moves.finisher = { loop: LOOP, still: 3.1,
      scene({ T, t, front, rival, tall }) {
        const fire = front === 'Kiln', near = sat((T - MARK) / (GO - MARK)), off = T - GO, go_ = off > 0 && T < STOP, burst = T - STOP, home = 1 - ease((T - 5.6) / .8), fade = 1 - sat((T - STOP) / .35);
        let at, pose, spin = 0, gone = false;
        if (fire) { const y = off > 0 ? 5.2 * (1 - Math.exp(-off * 1.7)) * home : 0; at = add(KILN, Y, y); spin = off > 0 ? -540 * ease(off / 2.6) : 0; pose = go(rival, T, [[GO, 'Thrown', 20, 12], [5.5, 'Rest', 6, 4]]); }
        else { const in_ = T > MARK ? ease((T - MARK) / 1.0) * home : 0, r = burst > 0 ? 0 : 2.3 * in_, a = t * 4.5; at = add(TARN, [Math.cos(a) * r, .8 * Math.sin(a * .7) * in_, Math.sin(a) * r]); if (burst > 0) at = add(at, unit(add(AHEAD, Y, .5)), 3.5 * (1 - Math.exp(-burst * 4)) * home); spin = T > MARK && T < 5.6 ? -300 * (T - MARK) * in_ : 0; pose = go(rival, T, [[MARK + .2, 'Thrown', 9, 6], [5.5, 'Rest', 6, 4]]); }
        const swirl = fire ? 0 : T < MARK ? 0 : T < 1.6 ? .35 * ease((T - MARK) / .45) : Math.min(1, .35 + (T - 1.6) / .5), shut = fire ? 0 : ease((T - STOP + .3) / .3), size = 5.2 * swirl * (1 - .75 * shut) * (burst > 0 ? 0 : 1), call = ease((T - .2) / .5) * (1 - ease((T - CALL) / .3));
        return { figs: [{ name: front, at: HOME, face: 158, pose: shiver(go(front, T, [[.15, 'Raise', 8, 6], [CALL - .05, 'Slam', 24, 14], ...(fire ? [] : [[1.5, 'Gather', 5, 3]]), [5.2, 'Rest', 5, 3]]), t, .8 * call) }, { name: rival, at, face: 338, pose, spin, white: fire && off > 0 && off < .2 || !fire && burst > 0 && burst < .16 ? 1 : 0 }],
          cam: over(tall, { yaw: WAY + (tall ? 12 : 27) * Math.PI / 180, far: tall ? 8 : 6.6, pitch: .03, y: tall ? .18 : .22, fov: tall ? 58 : 52, roll: -.08, x: tall ? -.30 : -.46 }),
          T_: T, fire, near, off, go_, burst, fade, size, shut, call, swirl, jolt: .012 * call + (fire ? .02 * near * (off < 0 ? 1 : 0) + (go_ ? .05 + .09 * Math.exp(-off * 4) : 0) : .02 * swirl * (burst < 0 ? 1 : 0) + (burst > 0 ? .10 * Math.exp(-burst * 4) : 0)), hit_: fire ? off > 0 && off < .085 : burst > 0 && burst < .085, split: fire ? (off > 0 ? Math.exp(-off * 3) : 0) : burst > 0 ? Math.exp(-burst * 3) : .2 * swirl, glow: [.05 + .9 * sat((T - .1) * 3) * (1 - ease((T - 1.6) / .6)), .05], rush: go_ || burst > 0 && burst < .6,
          power: Math.max(.15, .9 * call, fire ? (off > 0 ? .8 * fade : .35 * near) : burst > 0 ? .8 * Math.exp(-burst * 2) : .6 * swirl) };
      },
      ready(own, [q]) { const T = own.T_; own.hand = mix(hand(q, 'R'), hand(q, 'L'), own.fire ? .5 : 0); own.blastAt = T < MARK + .2 ? own.hand : own.fire ? add(foot, Y, 3) : mid; own.lamp = { at: own.fire ? add(foot, Y, 2) : mid, far: own.fire && own.off > 0 ? 45 : 20, k: own.fire ? (own.off > 0 ? 6 * own.fade : 1.8 * own.near) : own.burst > 0 ? 7 * Math.exp(-own.burst * 5) : 1.8 * own.swirl }; },
      now(g) {
        const flat = (r, c, b, kind, seed = 0, y = .1) => g.put(add(foot, Y, y), [r, 0, 0], [0, 0, r], c, b, kind, seed, .5), T = g.T, pillar = (lo, hi, w, c, b, kind, seed) => { const a = add(foot, Y, lo), d = [0, hi - lo, 0], m = add(a, d, .5); g.put(m, s(unit(cross(d, sub(g.eye, m))), w), s(d, .5), c, b, kind, seed, 0, (hi - lo) / 2 / w); };
        if (T < CALL) for (let k = 0; k < 12; k++) { const u = (g.t / .22 + k / 12) % 1, z = k * 7 + Math.floor(g.t / .22 + k / 12) * 3; g.dot(add(g.figures[0].heart, ball(z, 2), 1 - u * .9), .05, g.a, 2 * (1 - u) * g.call); }
        if (g.fire) {
          const R = 5;
          if (T > MARK && g.off < 0) { const n = g.near; flat(R / .86, g.a, 1.2, 2); flat(R, g.a, .5 * n, 0); flat(R * n / .86, g.pale(.5), 1.1, 2); flat(R * .96, g.a, .7 * n, 8, .3); pillar(0, 4 + 16 * n, .5 + 1.3 * n, g.a, .28 * n, 0, 0); for (let k = 0; k < 30; k++) { const l = .8, c = g.t / l + rnd(k), m = Math.floor(c), u = c - m, z = k * 3 + m, a = rnd(z) * 6.283, r = R * Math.sqrt(rnd(z + 1)); g.dot(add(foot, [Math.cos(a) * r, (2 + 7 * rnd(z + 2)) * n * u * l, Math.sin(a) * r]), .07, mix(g.a, HOT, rnd(z + 3)), 2.6 * (1 - u) * n); } }
          if (g.off > 0) { const u = sat(g.off / (STOP - GO + .3)), w = R * Math.sqrt(sat(u * 5)) * (1 - u * u), H = 46 * sat(u * 8); if (u < 1) { pillar(-1, H, w * 1.25, g.a, .8 * (1 - u), 1, .2); pillar(-1, H, w * .7, g.pale(.2), 1 - u, 1, .6); pillar(-1, 16, w * 2.2, g.a, 1.2 * (1 - u), 4, .4); flat(w * 2, g.a, 1.3 * (1 - u), 0, 0, .2); } smoke(g, add(foot, Y, 1), 18, 7, [.21, .17, .18], 2.2, 1.5, .55, 2, g.off, 9, 5); blast(g, add(foot, Y, 1.5), g.a, 1.5, g.off, 5); }
          return;
        }
        if (g.size > .05) { for (let k = 0; k < 5; k++) { const l = k / 4 - .5, r = g.size * Math.sqrt(Math.max(.12, 1 - l * l * 2.6)), a = 9 * Math.PI / 180 * Math.sin(g.t * 1.3 + k); g.put(add(mid, Y, l * g.size * .75), [r, 0, 0], [0, Math.sin(a) * r, Math.cos(a) * r], k % 2 ? g.pale(.5) : g.a, .5 + .5 * g.shut, 8, k * .23); } g.dot(mid, g.size * 1.05, g.a, .34 + .5 * g.shut, 7); g.dot(mid, 1.7 * (.8 + .1 * Math.sin(g.t * 21)), g.pale(.5), .5 + 1.2 * g.shut); g.dot(mid, g.size * .9, g.a, .25 + g.shut);
          for (let k = 0; k < 60; k++) { const l = .55, c = g.t / l + rnd(k), m = Math.floor(c), u = c - m, z = k * 3 + m, a = rnd(z) * 6.283 + u * 1.2, r = g.size * (.5 + .5 * rnd(z + 1)) * (1 - .6 * u); g.dot(add(mid, [Math.cos(a) * r, (rnd(z + 2) - .5) * g.size * (1 - .4 * u), Math.sin(a) * r]), .05 + .05 * rnd(z + 3), g.pale(rnd(z + 4) * .5), 1.6 * (1 - u), k % 4 ? 0 : 7); } }
        smoke(g, mid, 24, 9, SPRAY, .8, .9, .4, 2.2, g.burst, 3); blast(g, mid, g.a, 1.5, g.burst, 6);
      },
      behind(g) { if (g.fire) fire(g, false); else water(g, false); },
      before(g) {
        if (g.fire) fire(g, true); else water(g, true);
        if (g.call > .02) { const at = g.hand, C = .08 + .26 * g.call; g.kind('Ink'); for (const a of [0, 2.1, 4.2]) g.facing(at, C * 4.4, { k: [.64, a + g.t * 5, .9, .17], seed: a + Math.floor(g.t * 6), full: g.call }); g.kind('Core'); g.facing(at, C / .17, { k: [.17, 1, g.call, g.t * 1.5], full: sat(g.call * 4) }); g.kind('Arc'); g.facing(at, 1.2 * g.call + .1, { k: [.7, .28, .011, .7], seed: 1, full: g.call }); lights(g, at, 24, 1.9, {}, { in_: true, full: g.call }); }
      } };
    // a ring on the water, and then all that is under it
    function fire(g, front) {
      const R = 4.6, { T, off, near, fade } = g, flat = (r, more, y = 0) => g.put(add(foot, Y, y), [r, 0, 0], [0, 0, r], more); if (T < MARK) return;
      if (!front) {
        const ring = off > 0 ? fade : sat((T - MARK) * 5), wide = off > 0 ? 1 + .5 * (1 - Math.exp(-off * 5)) : 1;
        if (ring > .01) {
          g.kind('Ring'); flat(R / .74 * wide, { k: [.74, g.t * .8, 3.1, .07], seed: 3 + Math.floor(g.t * 8) * .37, full: ring }); g.kind('Ink'); for (const [a, sd] of [[0, 1], [2.1, 2], [4.2, 3]]) flat(R * 1.45 * wide, { k: [.70, a + g.t * 1.4, .9, .16], seed: sd + Math.floor(g.t * 5) * .1, full: ring }, .02);
          g.kind('Arc'); flat(R * (.35 + .8 * near), { k: [.76, .2, .012, .8], seed: 4, full: ring }, .03); g.kind('Cut'); for (let k = 0; k < 3; k++) { const u = (g.t * (.8 + near) + k / 3) % 1; flat(R * 1.15 * (1 - u) + .3, { k: [.86, k * 2 + g.t * 2, 2.4, .05 * u], full: u * ring }, .04); }
          g.kind('Jet'); const n = 22, c0 = Math.floor(g.t * 5); for (let k = 0; k < n; k++) { const z = k * 3.1 + (c0 + k) * 7, u = (g.t * 5 + rnd(k)) % 1, a = (k + rnd(z)) / n * 6.283, r = R * (.55 + .45 * rnd(z + 1)) * wide, l = (.5 + 2.1 * near) * (.4 + rnd(z + 2)) * Math.sin(Math.PI * u) * ring, p = add(foot, [Math.cos(a) * r, 0, Math.sin(a) * r]); if (l > .08) g.streak(p, add(p, [Math.cos(a) * l * .25, l, Math.sin(a) * l * .25]), .14 + .10 * l, { k: [l / (.14 + .10 * l), 0, 0, 0], seed: rnd(z + 3) * 5 }); }
        }
        if (off > 0 && fade > 0) { // the pillar
          const open = (1 - Math.exp(-off * 9)) * fade, H = 30 * sat(off * 6), w = R * .95, m = add(foot, Y, H / 2), x = unit(cross(Y, sub(g.eye, m)));
          g.kind('Aura'); g.put(add(foot, Y, 7.5), s(x, 6.6 * open), [0, 8, 0], { k: [0, 1, 0, 0], seed: 7, full: fade }); g.put(add(add(foot, Y, 5.5), g.look, -.5), s(x, 8 * open), [0, 6, 0], { k: [0, 1, 0, 0], seed: 2, full: fade * .9 });
          g.kind('Beam'); g.put(add(m, g.look, -.8), s(x, w * 1.25), [0, H / 2, 0], { k: [H / w * 1.0, 1, .62 * open * (1 + .06 * Math.sin(g.t * 40)), 0], seed: 4, full: Math.min(1, fade * 1.5) });
          for (let k = 0; k < 6; k++) { const u = (g.t * .9 + k / 6) % 1, y = 13 * u, r = (3.6 + 1.4 * Math.sin(k * 2)) * open; g.kind('Ink'); g.put(add(foot, Y, y), [r, .25 * r * Math.sin(k), 0], [0, 0, r], { k: [.68, k * 2.3 + g.t * 7, 1.25, .17 * (1 - u)], seed: k, full: fade }); g.kind('Cut'); g.put(add(foot, Y, y + .3), [r, .25 * r * Math.sin(k), 0], [0, 0, r], { k: [.66, k * 2.3 + .3 + g.t * 7, 1.1, .05 * (1 - u)], full: fade }); }
        }
        return;
      }
      if (off > 0) {
        boom(g, add(foot, Y, 1.4), off, 4.4, {}, 5, 1.2); if (fade > 0) { jets(g, foot, Y, 20, R * .75, 3.4 * (.6 + .6 * Math.exp(-off * 3)) * fade, .5, Math.floor(g.step12 / 2), {}, { back: 1.1, full: 1 }); }
        g.kind('Chip'); for (let k = 0; k < 30; k++) { const z = k * 5.3, a = rnd(z) * 6.283, v = 9 + 12 * rnd(z + 1), age = off - .25 * rnd(z + 2); if (age < 0) continue; const y = v * age - 6 * age * age, r = 1.5 + (2 + 3 * rnd(z + 3)) * age, size = .14 + .34 * rnd(z + 4) ** 2, turn = g.t * (rnd(z + 5) - .5) * 8 + z, co = Math.cos(turn), si = Math.sin(turn); if (y > 0) g.put(add(foot, [Math.cos(a) * r, y, Math.sin(a) * r]), s(add(s(g.right, co), g.up, si), size), s(add(s(g.up, co), g.right, -si), size), { k: [-1.57 - turn, 0, 0, 0], seed: k }); }
      }
    }
    // a ball of water, turning: each stroke is cut in two, one half behind whoever is in it and one before
    function water(g, front) {
      const { size, shut, burst } = g, n = unit(sub(g.eye, mid)), R = size;
      if (R > .1) {
        const to = Math.atan2(n[2], n[0]), full = sat(size); // where on a level circle the eye is
        if (!front) { g.kind('Ring'); g.facing(mid, R * 1.42, { k: [.74, g.t * 1.4, 2.9, .075], seed: 3 + Math.floor(g.t * 8) * .37, full }); g.kind('Core'); g.facing(mid, (.25 + .35 * shut) * R / .17 * .55, { k: [.17, 1, .8, g.t * 3], full: full * .8 }); }
        for (let k = 0; k < 11; k++) {
          const l = (k + .5) / 11 - .5, r = R * Math.sqrt(Math.max(.1, 1 - l * l * 3.2)), tip = .30 * Math.sin(k * 1.9 + g.t * .6), x = [r * 1.42, tip * r, 0], z_ = [0, .22 * r * Math.cos(k * 2.7), r * 1.42], at = add(mid, Y, l * R * 1.65), sp = 5.5 + 2.2 * rnd(k) + 5 * shut;
          for (let j = 0; j < 2; j++) { const a = k * 2.4 + j * Math.PI + g.t * sp, near = Math.cos(a - to) > 0; if (near !== front) continue; const span = 1.05 + .5 * rnd(k + 3); g.kind('Ink'); g.put(at, x, z_, { k: [.71, a, span, .13], seed: k + j + Math.floor(g.t * 5) * .1, full }); g.kind('Cut'); g.put(at, x, z_, { k: [.67, a + .12, span * .95, .05 + .05 * rnd(k + 5)], full }); if (k % 2) g.put(add(at, Y, .18 * R * .3), x, z_, { k: [.62, a - .5, span * .7, .035], full: full * .9 }); }
        }
        if (front) { g.kind('Arc'); g.facing(mid, R * 1.35, { k: [.72, .22, .009, .65], seed: 2, full }); g.kind('Streak', { k: [1, 0, 0, 0] }); for (let k = 0; k < 60; k++) { const life = .35 + .3 * rnd(k), c = g.t / life + rnd(k + 4), m = Math.floor(c), u = c - m, z = k * 5.1 + m * 2.7, a = rnd(z) * 6.283 + u * 1.6, r = R * (1.45 - .7 * u) * (.7 + .4 * rnd(z + 1)), y = (rnd(z + 2) - .5) * 1.7 * R * (1 - .5 * u), p = add(mid, [Math.cos(a) * r, y, Math.sin(a) * r]); g.streak(p, add(p, [Math.sin(a) * .9 + Math.cos(a) * .4, 0, -Math.cos(a) * .9 + Math.sin(a) * .4], .5 + 1.1 * rnd(z + 3)), .012 + .03 * rnd(z + 4) ** 3, { full: Math.sin(Math.PI * u) * full }); } }
      }
      if (front && burst > 0) { boom(g, mid, burst, 4.6, {}, 6, 1.35); const u = burst / .9; if (u < 1) jets(g, mid, null, 16, 1 + 3.2 * (1 - (1 - u) ** 2), 3.4 * (1 - u), .55 * (1 - u) + .01, 3, {}, {}); }
    }
  }

  for (const k in moves) { const scene = moves[k].scene; moves[k].scene = q => { const o = scene(q); return { ...o, T_: q.T }; }; }
  return moves;
};
