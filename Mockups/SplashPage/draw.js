// How everything is drawn: ink, tones, the two fighters, smears, bursts, lettering, the place.
const D = Math.PI / 180, lerp = (a, b, t) => a + (b - a) * t, clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
const dir = a => [Math.cos(a * D), Math.sin(a * D)];
const add = (p, d, l) => [p[0] + d[0] * l, p[1] + d[1] * l];
function rng(s) { s = (s * 7919 + 13) >>> 0; return () => { s = (s + 0x6D2B79F5) >>> 0; let t = s; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }

// ---- looks -------------------------------------------------------------
function tile(n, bg, draw) { const c = document.createElement('canvas'); c.width = c.height = n; const x = c.getContext('2d'); x.fillStyle = bg; x.fillRect(0, 0, n, n); draw(x, n); return c; }
function tone(ctx, bg, dot, r, n = 14) {
  const p = ctx.createPattern(tile(n * 2, bg, (x, m) => { x.fillStyle = dot; for (const [a, b] of [[0, 0], [m, 0], [0, m], [m, m], [m / 2, m / 2]]) { x.beginPath(); x.arc(a, b, r * 2, 0, 7); x.fill(); } }), 'repeat');
  p.setTransform(new DOMMatrix().scale(.36)); TONES.push(p); return p;
}
const LOOKS = {}, TONES = [];
const dots = s => TONES.forEach(p => p.setTransform(new DOMMatrix().scale(.36 / s))); // keeps the dots one size on parts drawn scaled up
function makeLooks(ctx) {
  const P = '#f7f7f4', K = '#0e0d10';
  const t1 = tone(ctx, P, K, 1.9), t2 = tone(ctx, P, K, 3), t3 = tone(ctx, P, K, 4.1), dk = tone(ctx, K, P, 1.5);
  LOOKS.ink = {
    id: 'ink', ink: K, paper: P, lw: 2.6,
    hero: { skin: [P, t1], hair: [P, t1], jacket: [K, K], sheen: '#8d8d92', trim: [P, P], pants: [P, t1], scarf: ['#e3211b', '#8f0d10'], wrap: [P, t1], shoe: [K, K], iris: '#e3211b', white: '#fff' },
    foe: { skin: [t1, t3], hair: [K, K], sheen: '#77777d', mask: [P, t1], pants: [dk, K], beads: [P, t2], wrap: [P, t2], shoe: [K, K], iris: '#2f6bff', white: '#fff', horn: [P, t2], sash: ['#2f55e8', '#16247a'] },
    hot: ['#ffffff', '#ffffff', '#ff4a26', '#e3211b', '#e3211b', '#0e0d10'], cold: ['#ffffff', '#ffffff', '#4f8bff', '#2f55e8', '#2f55e8', '#0e0d10'],
    red: '#e3211b', blue: '#2f55e8'
  };
  LOOKS.colour = {
    id: 'colour', ink: '#190f1c', paper: '#fff8ea', lw: 2.4,
    hero: { skin: ['#f8cda2', '#cf8660'], hair: ['#f7f9ff', '#a7b9e2'], jacket: ['#2b3372', '#161a45'], sheen: '#6a7be0', trim: ['#ffc53d', '#c97d12'], pants: ['#f8f3e6', '#a9aed4'], scarf: ['#f0352b', '#9a1228'], wrap: ['#f4e9d2', '#bda37e'], shoe: ['#2b3372', '#161a45'], iris: '#18a0d8', white: '#fff' },
    foe: { skin: ['#7f9fd0', '#48589c'], hair: ['#2a1a3c', '#160c24'], sheen: '#7d55b8', mask: ['#f6e7c6', '#c39a68'], pants: ['#5c2f86', '#331654'], beads: ['#ffb52e', '#b8620c'], wrap: ['#d9c3a0', '#93765a'], shoe: ['#2a1a3c', '#160c24'], iris: '#ff3a2a', white: '#ffe96a', horn: ['#ffe9b8', '#c08a4a'], sash: ['#2fc6c9', '#127083'] },
    hot: ['#ffffff', '#fff3a0', '#ffd22e', '#ff9a16', '#ff5a12', '#c92412'], cold: ['#ffffff', '#c8fbff', '#62dcff', '#3b8bff', '#4a3bf0', '#2a1690'],
    red: '#f0352b', blue: '#3b6bff'
  };
  const flat = (a, ink, src) => Object.fromEntries(Object.keys(src).map(k => [k, Array.isArray(src[k]) ? [a, a] : ink]));
  for (const k of ['ink', 'colour']) {
    const L = LOOKS[k];
    L.flash = { ...L, ink: '#000', hero: { ...flat('#fff', '#000', L.hero), jacket: ['#000', '#000'], sheen: '#fff', scarf: L.hero.scarf }, foe: flat('#fff', '#000', L.foe) };
    L.flash.foe.pants = ['#000', '#000']; L.flash.foe.sheen = '#fff';
    L.ghost = c => ({ ...L, ink: c, hero: flat(c, c, L.hero), foe: flat(c, c, L.foe) });
  }
}

// ---- ink helpers ---------------------------------------------------------
function spline(pts, closed = true, k = .17) {
  const p = new Path2D(), n = pts.length, g = i => closed ? pts[(i + n) % n] : pts[clamp(i, 0, n - 1)];
  p.moveTo(...pts[0]);
  for (let i = 0; i < (closed ? n : n - 1); i++) { const a = g(i - 1), b = g(i), c = g(i + 1), d = g(i + 2); p.bezierCurveTo(b[0] + (c[0] - a[0]) * k, b[1] + (c[1] - a[1]) * k, c[0] - (d[0] - b[0]) * k, c[1] - (d[1] - b[1]) * k, c[0], c[1]); }
  if (closed) p.closePath(); return p;
}
function poly(pts) { const p = new Path2D(); pts.forEach((q, i) => i ? p.lineTo(...q) : p.moveTo(...q)); p.closePath(); return p; }
// a pen stroke: thin, thick, thin
function pen(ctx, pts, w, col, tipIn = .35) {
  const c = []; const n = 14, m = pts.length - 1;
  for (let i = 0; i <= n; i++) { const t = i / n * m, j = Math.min(m - 1, Math.floor(t)), f = t - j, a = pts[Math.max(0, j - 1)], b = pts[j], d = pts[j + 1], e = pts[Math.min(m, j + 2)]; const h = q => .5 * (2 * b[q] + (d[q] - a[q]) * f + (2 * a[q] - 5 * b[q] + 4 * d[q] - e[q]) * f * f + (3 * b[q] - a[q] - 3 * d[q] + e[q]) * f * f * f); c.push([h(0), h(1)]); }
  const L = [], R = [];
  c.forEach((q, i) => { const a = c[Math.max(0, i - 1)], b = c[Math.min(n, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, s = i / n, r = w * .5 * Math.min(1, s / tipIn) * Math.min(1, (1 - s) / .5); L.push([q[0] - dy / l * r, q[1] + dx / l * r]); R.push([q[0] + dy / l * r, q[1] - dx / l * r]); });
  ctx.fillStyle = col; ctx.fill(poly(L.concat(R.reverse())));
}
// a cel-shaded part: heavy outline, shade, and the lit area shifted toward the light
function part(ctx, S, path, pair, o = {}) {
  const lw = (o.lw ?? S.lw), f = S.flip || 1;
  ctx.lineJoin = 'round'; ctx.lineCap = 'round'; ctx.strokeStyle = S.ink;
  if (lw) { ctx.lineWidth = lw * 2; ctx.stroke(path); ctx.save(); ctx.translate(1.1 * f, 1.7); ctx.stroke(path); ctx.restore(); }
  ctx.fillStyle = pair[1]; ctx.fill(path);
  if (pair[0] !== pair[1] || o.in) { ctx.save(); ctx.clip(path); ctx.save(); ctx.translate(-(o.sx ?? 7) * f, -(o.sy ?? 7)); ctx.fillStyle = pair[0]; ctx.fill(path); ctx.restore(); if (o.in) o.in(); ctx.restore(); }
}
// a limb of two bones: pos(t, s) with t from 0 to 2 along it and s across it, -1 to 1
function limb(p0, p1, p2, prof, z = 1, round = .28) {
  const c = t => { if (Math.abs(t - 1) < round) { const a = 1 - round, u = (t - a) / (2 * round), A = [lerp(p0[0], p1[0], a), lerp(p0[1], p1[1], a)], B = [lerp(p1[0], p2[0], round), lerp(p1[1], p2[1], round)]; return [0, 1].map(i => (1 - u) * (1 - u) * A[i] + 2 * u * (1 - u) * p1[i] + u * u * B[i]); } return t < 1 ? [0, 1].map(i => lerp(p0[i], p1[i], t)) : [0, 1].map(i => lerp(p1[i], p2[i], t - 1)); };
  const w = (t, s) => { let i = 0; while (i < prof.length - 2 && prof[i + 1][0] < t) i++; const a = prof[i], b = prof[i + 1], u = clamp((t - a[0]) / (b[0] - a[0])), v = u * u * (3 - 2 * u); return lerp(s < 0 ? a[1] : a[2], s < 0 ? b[1] : b[2], v) * lerp(1, z, t / 2); };
  const at = (t, s) => { const q = c(t), a = c(t - .04), b = c(t + .04), dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, r = w(t, s) * s; return [q[0] - dy / l * r, q[1] + dx / l * r]; };
  const N = 13, L = [], R = []; const t0 = prof[0][0], t1 = prof[prof.length - 1][0];
  for (let i = 0; i <= N; i++) { const t = lerp(t0, t1, i / N); L.push(at(t, -1)); R.push(at(t, 1)); }
  return { at, path: spline(L.concat(R.reverse())), band: (a, b) => poly([0, .5, 1].map(u => at(lerp(a, b, u), -1.3)).concat([1, .5, 0].map(u => at(lerp(a, b, u), 1.3)))) };
}

// ---- the fighters ------------------------------------------------------------
const HERO = { id: 'hero', k: 1, torso: 122, th: 96, sh: 98, ua: 62, fa: 60, sw: 33, m: 1, name: 'Rai' };
const FOE = { id: 'foe', k: 1.16, torso: 140, th: 90, sh: 90, ua: 76, fa: 76, sw: 60, m: 1.95, name: 'Gozu' };

function solve(P, C) {
  const r = P.rot || 0, k = C.k, t = P.t + r, b = P.b ?? 8, J = {};
  J.hip = [0, 0]; const u1 = dir(-90 + t), u2 = dir(-90 + t + b); J.f1 = dir(t); J.f2 = dir(t + b); J.u2 = u2;
  J.mid = add(J.hip, u1, C.torso * .5 * k); J.chest = add(J.mid, u2, C.torso * .5 * k);
  const S = (s, o) => add(add(J.chest, u2, -17 * k), J.f2, s * C.sw * k * P.tw);
  J.sN = S(-1); J.sF = S(.9);
  J.hN = add(J.hip, J.f1, -11 * k * (P.hw ?? 1)); J.hF = add(J.hip, J.f1, 11 * k * (P.hw ?? 1));
  const ch = (p, a, l1, l2, f = 1) => { const q = add(p, dir(a[0] + r), l1 * k * f); return [q, add(q, dir(a[1] + r), l2 * k * f)]; };
  [J.eN, J.wN] = ch(J.sN, P.aN, C.ua, C.fa, P.lenN || 1); [J.eF, J.wF] = ch(J.sF, P.aF, C.ua, C.fa, P.lenF || 1);
  [J.kN, J.nN] = ch(J.hN, P.lN, C.th, C.sh, P.legN || 1); [J.kF, J.nF] = ch(J.hF, P.lF, C.th, C.sh, P.legF || 1);
  J.head = add(add(J.chest, u2, 10 * k), J.f2, 7 * k);
  const toe = (n, a) => Math.max(n[1] + 15 * k, n[1] + dir(a + r)[1] * 34 * k + 11 * k);
  J.low = Math.max(toe(J.nN, P.lN[2]), toe(J.nF, P.lF[2]), J.chest[1] + 30 * k, J.head[1] + 8 * k, J.hip[1] + 26 * k);
  return J;
}
const place = (J, x, y, d) => p => [x + p[0] * d, y - J.low + p[1]];

function fist(ctx, S, c, p, a, s) {
  ctx.save(); ctx.translate(...p); ctx.rotate(a * D); ctx.scale(s, s); dots(s);
  const q = spline([[-9, -11], [6, -14], [19, -11], [23, 0], [19, 11], [6, 13], [-9, 10]], true, .14), flat = S.id === 'ink' && S.ink !== '#000' && s > 1.3 && s < 4, hand = flat ? [S.paper, '#8f8f93'] : c.skin, skin = flat ? hand : c.wrap;
  part(ctx, S, q, hand, { sx: 3, sy: 4 });
  for (const y of [-5, 1, 6.5]) pen(ctx, [[23, y], [16, y + .3], [9, y + .5]], 2.2, S.ink);
  part(ctx, S, spline([[-3, 2], [6, 0], [14, 3], [13, 9], [4, 11], [-4, 9]], true, .16), hand, { lw: 1.5, sx: 2, sy: 3 });
  part(ctx, S, poly([[-12, -11], [5, -13.5], [5, -4], [-12, 1]]), skin, { lw: 1.3, sx: 2, sy: 3 });
  dots(1); ctx.restore();
}
function foot(ctx, S, c, p, a, s) {
  ctx.save(); ctx.translate(...p); ctx.rotate(a * D); ctx.scale(s, s);
  part(ctx, S, spline([[-13, -8], [6, -10], [20, -3], [36, 3], [40, 10], [34, 15], [8, 15], [-12, 15], [-16, 4]], true, .15), c.shoe, { sx: 3, sy: 4 });
  pen(ctx, [[-10, 9], [10, 10], [36, 10]], 2.4, c.sheen); pen(ctx, [[2, -5], [16, -1], [28, 4]], 2.4, c.sheen);
  ctx.restore();
}
function arm(ctx, S, C, c, a, e, w, z, far) {
  const m = C.m * C.k, L = limb(a, e, w, [[-.2, 3 * m, 3 * m], [-.1, 11 * m, 12 * m], [.18, 17 * m, 17 * m], [.62, 14 * m, 16 * m], [1, 11 * m, 11 * m], [1.28, 14 * m, 13 * m], [1.7, 10 * m, 9.5 * m], [2, 8.5 * m, 8.5 * m]], z);
  part(ctx, S, L.path, c.skin, {
    sx: 6, sy: 6, in: () => {
      ctx.save(); ctx.clip(L.band(1.3, 2.05)); part(ctx, S, L.path, c.wrap, { sx: 5, sy: 6 }); ctx.restore();
      for (let t = 1.3; t < 2; t += .15) pen(ctx, [L.at(t, -1), L.at(t + .05, 0), L.at(t + .13, 1)], 2.6 * C.k, S.ink);
      pen(ctx, [L.at(.42, -.95), L.at(.36, -.2), L.at(.12, .35)], 3.4 * C.k, S.ink);
      pen(ctx, [L.at(.45, .3), L.at(.75, .45), L.at(.98, .1)], 2.6 * C.k, S.ink);
      if (C.m > 1.2) { pen(ctx, [L.at(.5, -.5), L.at(.72, -.35), L.at(.92, -.5)], 3 * C.k, S.ink); pen(ctx, [L.at(1.05, .1), L.at(1.16, .5), L.at(1.27, .4)], 3 * C.k, S.ink); }
    }
  });
  const ang = Math.atan2(w[1] - e[1], w[0] - e[0]) / D; fist(ctx, S, c, w, ang, (C.m > 1.2 ? 1.85 : 1.04) * z);
}
function leg(ctx, S, C, c, a, kn, an, fa, z) {
  const m = C.k * (C.m > 1.2 ? 1.24 : 1), L = limb(a, kn, an, [[-.08, 27 * m, 27 * m], [.3, 31 * m, 30 * m], [.8, 25 * m, 25 * m], [1.05, 23 * m, 22 * m], [1.45, 25 * m, 30 * m], [1.78, 20 * m, 25 * m], [1.9, 11 * m, 11 * m]], z);
  foot(ctx, S, c, an, fa, C.k * (C.m > 1.2 ? 1.2 : 1) * z);
  part(ctx, S, L.path, c.pants, {
    sx: 9, sy: 8, in: () => {
      const q = (p, w) => pen(ctx, p.map(v => L.at(...v)), w * C.k, S.ink === '#000' || c.pants[1] !== S.ink ? S.ink : c.sheen);
      q([[1.0, -1], [.86, -.35], [.62, -.1]], 4); q([[1.02, .95], [.9, .45], [.66, .4]], 4); q([[1.08, -.9], [1.22, -.2], [1.4, .1]], 3.6);
      q([[1.1, .9], [1.3, .5], [1.6, .55]], 3.6); q([[1.86, -.7], [1.66, -.3], [1.45, -.45]], 3.4); q([[1.87, .6], [1.72, .25], [1.55, .1]], 3.2);
      q([[.05, -.3], [.22, -.05], [.45, -.2]], 3.2); q([[.02, .5], [.2, .4], [.36, .6]], 3);
    }
  });
  const b = limb(a, kn, an, [[1.82, 15 * m, 15 * m], [1.98, 13 * m, 13 * m]], z);
  part(ctx, S, poly([b.at(1.84, -1), b.at(2, -1), b.at(2, 1), b.at(1.84, 1)]), c.wrap, { sx: 4, sy: 4, lw: 2 });
}
function spikes(pts, v, base) { // hair: valley, tip, valley, tip...
  const p = new Path2D(); const mv = q => q[2] ? [q[0] - v[0] * q[2], q[1] - v[1] * q[2]] : q;
  let a = pts[0]; p.moveTo(a[0], a[1]);
  for (let i = 1; i <= pts.length; i++) { const b = mv(pts[i % pts.length]), mx = (a[0] + b[0]) / 2, my = (a[1] + b[1]) / 2, dx = b[0] - a[0], dy = b[1] - a[1], s = i % 2 ? .13 : -.1; p.quadraticCurveTo(mx + dy * s, my - dx * s, b[0], b[1]); a = b; }
  p.closePath(); return p;
}
function heroHead(ctx, S, c, face, v) {
  const I = S.ink, hurt = face === 'hurt', shout = face === 'shout';
  part(ctx, S, spikes([[4, -40], [-30, -8, .5], [-18, -34], [-66, -20, .9], [-42, -43], [-92, -60, 1.2], [-47, -68], [-84, -108, 1.3], [-34, -88], [-42, -136, 1.3], [-9, -98], [2, -136, 1.2], [18, -92], [42, -114, 1], [27, -60]], v), c.hair, { sx: 7, sy: 9 });
  const jaw = shout ? 5 : 0;
  part(ctx, S, spline([[-14, -56], [6, -66], [23, -56], [25.5, -43], [23.5, -36], [25.5, -27], [21, -11 + jaw * .5], [14, -1 + jaw], [7, 0 + jaw], [-6, -9 + jaw * .4], [-14, -22], [-17, -38]], true, .15), c.skin, {
    sx: 5, sy: 4, in: () => { ctx.fillStyle = c.skin[1]; ctx.fill(poly([[-20, -70], [30, -70], [27, -55], [20, -49], [10, -55], [2, -49], [-8, -52], [-12, -20], [-22, -20]])); }
  });
  part(ctx, S, spline([[-17, -38], [-11, -41], [-8, -34], [-11, -25], [-15, -26]], true, .16), c.skin, { lw: 1.6, sx: 2, sy: 2 });
  pen(ctx, [[-14, -36], [-11, -34], [-12, -29]], 1.6, I);
  // eyes
  const eye = (x, w, h) => {
    if (hurt) { pen(ctx, [[x - w * .5, -39], [x + w * .4, -34], [x - w * .4, -30]], 3, I, .1); return; }
    const e = poly([[x - w * .58, -41], [x + w * .55, -36], [x + w * .5, -31.5 + h], [x - w * .1, -29.5 + h], [x - w * .45, -31.5 + h]]);
    ctx.fillStyle = c.white; ctx.fill(e); ctx.save(); ctx.clip(e); ctx.fillStyle = c.iris; ctx.beginPath(); ctx.ellipse(x + w * .14, -34.4, w * .25, 5.2, 0, 0, 7); ctx.fill(); ctx.fillStyle = I; ctx.beginPath(); ctx.arc(x + w * .17, -34.6, w * .12, 0, 7); ctx.fill(); ctx.restore();
    pen(ctx, [[x - w * .8, -42.5], [x, -39.6], [x + w * .66, -35.2]], 4, I, .2); pen(ctx, [[x - w * .3, -29.4 + h], [x + w * .1, -28.8 + h], [x + w * .45, -31 + h]], 1.3, I);
  };
  eye(4.5, 15, 0); eye(20.5, 8, 0);
  pen(ctx, [[-7, -50], [4, -48], [14, -41.5]], 5.4, I, .3); pen(ctx, [[27, -47], [22, -45], [16.5, -41.5]], 4.4, I, .3);
  pen(ctx, [[20, -29], [24, -23.5], [19, -22]], 2, I); pen(ctx, [[-3, -23], [2, -20], [3, -15]], 1.5, I);
  // the strip across the nose
  part(ctx, S, poly([[13, -31], [24.5, -30.5], [24.3, -26.5], [13, -27]]), c.wrap, { lw: 1, sx: 0, sy: 1 });
  if (shout) { const m = poly([[7, -17], [20, -18], [20.5, -8], [15, -2], [9, -4]]); part(ctx, S, m, ['#5a0d14', '#5a0d14'], { lw: 1.5 }); ctx.fillStyle = '#fff'; ctx.fill(poly([[8, -17], [20, -18], [19.8, -14.5], [9, -13.8]])); }
  else if (hurt || face === 'grit') { const m = poly([[7, -15], [20, -16], [19, -9], [9, -8]]); part(ctx, S, m, ['#fff', '#fff'], { lw: 1.4 }); pen(ctx, [[8, -11.5], [14, -12], [20, -12.6]], 1.3, I); for (const x of [11, 14, 17]) pen(ctx, [[x, -16], [x, -12], [x + .2, -8]], 1.1, I); }
  else pen(ctx, [[8, -11], [14, -12.5], [20, -14]], 2.4, I, .2);
  // fringe
  part(ctx, S, spikes([[-15, -46], [-15, -68], [2, -77], [20, -72], [26, -62], [38, -50, .3], [23, -60], [23, -47, .3], [14, -60], [8, -46, .3], [3, -60], [-13, -26, .3]], v), c.hair, { sx: 4, sy: 6 });
  ctx.fillStyle = c.hair[0]; ctx.fill(spline([[-26, -56], [-20, -76], [-2, -86], [14, -82], [20, -68], [0, -60], [-14, -50]]));
  for (const l of [[[-20, -58], [-40, -66], [-62, -64]], [[-16, -68], [-34, -84], [-54, -92]], [[-4, -76], [-16, -96], [-26, -112]], [[8, -74], [8, -92], [6, -110]], [[18, -68], [24, -80], [31, -94]], [[-18, -48], [-32, -42], [-46, -34]]]) pen(ctx, l.map((p, i) => [p[0] - v[0] * i * .35, p[1] - v[1] * i * .35]), 2.4, I);
}
function foeHead(ctx, S, c, face, v) {
  const I = S.ink, open = face === 'shout' || face === 'hurt' ? 8 : 0;
  part(ctx, S, spikes([[10, -44], [-20, 30, .8], [-22, -4], [-58, 26, 1], [-34, -18], [-84, -6, 1.2], [-40, -38], [-96, -48, 1.3], [-36, -56], [-84, -92, 1.3], [-24, -70], [-48, -116, 1.2], [-2, -78], [-6, -112, 1], [16, -72]], v), c.hair, { lw: S.lw * 1.1, in: () => { for (const l of [[[-24, -30], [-46, -24], [-70, -12]], [[-26, -48], [-52, -52], [-80, -50]], [[-20, -62], [-44, -76], [-68, -84]], [[-16, -14], [-34, 0], [-48, 16]], [[-8, -72], [-22, -90], [-38, -104]]]) pen(ctx, l.map((p, i) => [p[0] - v[0] * i * .35, p[1] - v[1] * i * .35]), 3.4, c.sheen); } });
  const horn = (x, y, s, far) => part(ctx, S, spline([[x - 9 * s, y + 3], [x - 7 * s, y - 16 * s], [x + 6 * s, y - 36 * s], [x + 26 * s, y - 48 * s], [x + 15 * s, y - 28 * s], [x + 9 * s, y - 10 * s], [x + 9 * s, y + 4]], true, .15), c.horn, { sx: 4, sy: 5, in: () => { for (const q of [.2, .42, .62]) pen(ctx, [[x - 9 * s + q * 12, y - 36 * q * s], [x + 2 * s + q * 9, y - 38 * q * s + 2], [x + 11 * s + q * 6, y - 34 * q * s]], 2, I); } });
  horn(22, -58, .85);
  part(ctx, S, spline([[-15, -52], [4, -65], [22, -60], [31, -48], [29, -38], [37, -26], [31, -18], [30, -4 + open], [20, 5 + open], [4, 5 + open], [-10, -8], [-17, -28]], true, .15), c.mask, { sx: 6, sy: 6 });
  const k = '#0b070c';
  ctx.fillStyle = k; ctx.fill(poly([[-7, -44], [10, -36], [13, -28], [2, -26], [-7, -33]])); ctx.fill(poly([[29, -43], [20, -36], [18, -28], [25, -27], [30, -33]]));
  ctx.fillStyle = c.white; ctx.fill(poly([[-2, -36], [9, -32], [8, -29.5], [1, -30]])); ctx.fill(poly([[27, -36], [20.5, -32], [21, -29.5], [26, -31]]));
  ctx.fillStyle = c.iris; ctx.beginPath(); ctx.arc(5, -31.6, 2, 0, 7); ctx.arc(23, -31.6, 1.6, 0, 7); ctx.fill();
  pen(ctx, [[-12, -51], [2, -46], [14, -36]], 6.5, I, .25); pen(ctx, [[33, -49], [26, -44], [17, -36]], 5.5, I, .25);
  pen(ctx, [[2, -56], [12, -50], [16, -42]], 2.4, I); pen(ctx, [[24, -57], [20, -50], [18, -43]], 2.4, I);
  pen(ctx, [[14, -34], [17, -25], [25, -22]], 2.6, I); pen(ctx, [[30, -25], [34, -23], [31, -19]], 2.6, I); pen(ctx, [[-6, -22], [0, -17], [0, -6]], 2.6, I);
  const m = poly([[3, -14], [16, -18], [33, -15], [30, -2 + open], [18, 1 + open], [6, -1 + open]]); part(ctx, S, m, [k, k], { lw: 1.8 });
  ctx.fillStyle = '#fff';
  for (const [x, y, w] of [[7, -14.5, 4], [12, -16, 4], [18, -17, 4], [24, -16.4, 4]]) ctx.fill(poly([[x - w * .5, y], [x + w * .6, y - .6], [x + .4, y + 6]]));
  for (const x of [13, 18, 23]) ctx.fill(poly([[x - 2, 0 + open], [x + 2.4, 0 + open], [x, -5 + open]]));
  part(ctx, S, spline([[5, -1 + open], [5, -11 + open], [2, -20 + open], [10, -12 + open], [11, 0 + open]], true, .14), c.horn, { lw: 1.4, sx: 1, sy: 1 });
  part(ctx, S, spline([[26, -1 + open], [27, -10 + open], [32, -20 + open], [32, -8 + open], [30, 0 + open]], true, .14), c.horn, { lw: 1.4, sx: 1, sy: 1 });
  horn(-3, -56, 1);
}
function ribbon(ctx, S, pts, w, pair) {
  const L = [], R = [], n = pts.length - 1;
  pts.forEach((q, i) => { const a = pts[Math.max(0, i - 1)], b = pts[Math.min(n, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, r = w * (.55 + .6 * i / n); L.push([q[0] - dy / l * r, q[1] + dx / l * r]); R.push([q[0] + dy / l * r, q[1] - dx / l * r]); });
  R[n] = [lerp(R[n][0], R[n - 1][0], .9), lerp(R[n][1], R[n - 1][1], .9)];
  part(ctx, S, spline(L.concat(R.reverse()), true, .13), pair, { sx: 0, sy: 6, in: () => { for (const s of [.3, -.35]) pen(ctx, pts.slice(1).map((q, i) => [lerp(L[i + 1][0], q[0], 1 - s), lerp(L[i + 1][1], q[1], 1 - s)]).filter((_, i) => i % 2 === 0), 2.4, S.ink); } });
}

// P: pose, x y: where the lowest point of the body stands, d: which way it faces
function fighter(ctx, S0, C, P, x, y, d, o = {}) {
  const c = S0[C.id], J = solve(P, C), S = { ...S0, flip: d, lw: S0.lw * (C.k > 1 ? 1.12 : 1) }, k = C.k, r = P.rot || 0;
  if (o.tails) for (const t of o.tails) ribbon(ctx, { ...S0, flip: 1 }, t, C.id === 'hero' ? 8 : 7, C.id === 'hero' ? c.scarf : c.sash);
  ctx.save(); ctx.translate(x, y - J.low); ctx.scale(d, 1);
  const v = o.v || [0, 0], hv = [v[0] * d, v[1]];
  const nearLeg = () => leg(ctx, S, C, c, J.hN, J.kN, J.nN, P.lN[2] + r, P.zlN || 1), farLeg = () => leg(ctx, S, C, c, J.hF, J.kF, J.nF, P.lF[2] + r, P.zlF || 1);
  const nearArm = () => arm(ctx, S, C, c, J.sN, J.eN, J.wN, P.zN || 1), farArm = () => arm(ctx, S, C, c, J.sF, J.eF, J.wF, P.zF || 1);
  farArm(); farLeg(); if (!P.over) nearLeg();
  // torso
  const big = C.m > 1.2, W = big ? 1.72 : 1, T = limb(J.hip, J.mid, J.chest, [[-.12, 25 * W * k, 25 * W * k], [.35, 25 * W * k, 25 * W * k], [.8, 28 * W * k, 29 * W * k], [1.4, 39 * W * k, 41 * W * k], [1.72, 36 * W * k, 35 * W * k], [2, 17 * W * k, 16 * W * k]], 1, .4);
  const q = (p, w, col = S.ink) => pen(ctx, p.map(a => T.at(...a)), w * k, col);
  if (!big) {
    part(ctx, S, T.path, c.jacket, {
      sx: 9, sy: 4, in: () => {
        const V = poly([[1.98, .1], [1.98, .75], [1.6, .82], [1.2, .72], [.7, .66], [.2, .55], [.2, .35], [.8, .3], [1.3, .2], [1.7, .0]].map(a => T.at(...a)));
        part(ctx, S, V, c.skin, { lw: 2, sx: 6, sy: 2 }); q([[1.42, .12], [1.3, .45], [1.36, .78]], 3.4); q([[1.24, .5], [.9, .5], [.5, .48]], 2.4); q([[1.0, .34], [.98, .48], [1.02, .62]], 2); q([[.72, .34], [.7, .46], [.74, .6]], 2);
        q([[1.98, .04], [1.7, -.05], [1.3, .15], [.8, .25], [.2, .3]], 6, c.trim[0]); q([[1.98, .84], [1.6, .9], [1.2, .8], [.7, .73], [.2, .62]], 5, c.trim[0]);
        q([[1.5, -.9], [1.2, -.5], [.9, -.55]], 3, c.sheen); q([[1.1, -.95], [.85, -.5], [.6, -.35]], 3, c.sheen); q([[1.75, -.7], [1.55, -.4], [1.4, -.35]], 3, c.sheen);
      }
    });
  } else {
    part(ctx, S, T.path, c.skin, {
      sx: 12, sy: 6, in: () => {
        q([[1.72, .3], [1.5, .3], [1.24, .28]], 4); q([[1.28, -.75], [1.14, -.2], [1.26, .28]], 6.5); q([[1.26, .28], [1.12, .62], [1.26, .92]], 5.5); q([[1.1, .3], [.7, .32], [.2, .3]], 4);
        for (const t of [.92, .68, .44]) { q([[t, -.12], [t - .07, .1], [t, .28]], 3.6); q([[t, .33], [t - .07, .5], [t, .68]], 3.2); }
        q([[1.05, -.85], [.92, -.5], [.95, -.3]], 3.4); q([[.85, -.88], [.72, -.55], [.75, -.32]], 3.4); q([[.6, -.9], [.4, -.5], [.15, -.35]], 3.6); q([[1.2, .1], [1.17, .02], [1.21, -.04]], 3);
        // an old cross-shaped scar
        q([[1.62, -.5], [1.45, -.22], [1.3, .05]], 4.5, c.mask[0]); q([[1.36, -.52], [1.46, -.2], [1.6, .06]], 4.5, c.mask[0]);
      }
    });
  }
  // sash
  const sash = big ? c.sash : c.scarf;
  part(ctx, S, spline([[.0, -1.12], [.02, 0], [0, 1.12], [.27, 1.1], [.3, 0], [.27, -1.1]].map(a => T.at(...a)), true, .12), sash, { sx: 2, sy: 5, in: () => { q([[.18, -1], [.13, 0], [.19, 1]], 2.4); q([[.08, -1], [.07, -.3], [.12, .3]], 2); } });
  if (P.over) nearLeg();
  if (!big) for (const [a, l] of [[118, 48], [96, 40]]) { const p = T.at(.12, .7), e = add(p, dir(a + (hv[0] * 3)), l), n = dir(a + 90); part(ctx, S, spline([add(p, n, 5), add(e, n, 9), add(e, n, -4), add(p, n, -5)], true, .1), c.scarf, { lw: 2, sx: 3, sy: 3 }); }
  if (big) { // beads
    for (let i = 0; i < 9; i++) { const u = i / 8, p = T.at(lerp(1.86, 1.1, Math.sin(u * Math.PI) ** .8), lerp(-.62, .82, u)), g = new Path2D(); g.arc(p[0], p[1], 9.5 * k, 0, 7); part(ctx, S, g, c.beads, { lw: 2.2, sx: 3, sy: 4 }); }
  }
  // neck and head
  const hh = (P.ht || 0) + r, nk = limb(add(J.chest, J.u2, -14 * k), add(J.chest, J.u2, 0), add(J.head, dir(hh - 90), 14 * k), [[0, 13 * W * k, 13 * W * k], [2, 11 * W * k, 11 * W * k]]);
  part(ctx, S, nk.path, c.skin, { sx: 5, sy: 0 });
  ctx.save(); ctx.translate(...J.head); ctx.rotate(hh * D); const hs = k * (big ? 1.02 : 1.04); ctx.scale(hs, hs);
  const cr = Math.cos(-hh * D), sr = Math.sin(-hh * D), lv = [hv[0] * cr - hv[1] * sr, hv[0] * sr + hv[1] * cr];
  (big ? foeHead : heroHead)(ctx, { ...S, flip: d }, c, P.face, lv); ctx.restore();
  if (!big) { const n = J.chest, f = J.f2, u = J.u2, g = (a, b) => [n[0] + f[0] * a + u[0] * b, n[1] + f[1] * a + u[1] * b]; part(ctx, S, spline([g(-25, -6), g(-20, 9), g(-4, 12), g(16, 10), g(30, 2), g(27, -11), g(8, -18), g(-14, -16)], true, .16), c.scarf, { sx: 3, sy: 6, in: () => { pen(ctx, [g(-22, 2), g(0, -2), g(28, -2)], 3, S.ink); pen(ctx, [g(-16, -8), g(4, -11), g(22, -8)], 2.6, S.ink); } }); }
  if (!P.nearBehind) nearArm();
  ctx.restore(); return J;
}

// ---- smears ------------------------------------------------------------------
// f(s, off): a point along the swing, s 0 tail to 1 lead, off across it
function smear(ctx, f, w, cols, p, seed, o = {}) {
  const R = rng(seed), n = o.n || 30, hair = (off, s0, s1, th, col) => {
    const N = 20, L = [], Q = [];
    for (let i = 0; i <= N; i++) { const u = i / N, s = lerp(s0, s1, u), tp = o.even ? 1 : .2 + .8 * Math.pow(s, .75), h = th * Math.pow(Math.sin(Math.PI * Math.pow(u, o.lead || 1.9)), .6) * .5; L.push(f(s, off * tp - h)); Q.push(f(s, off * tp + h)); }
    ctx.fillStyle = col; ctx.fill(poly(L.concat(Q.reverse())));
  };
  const cut = p * p * .85, m = cols.length;
  if (p < .75) { hair(-.04 * w, clamp(cut + .12), 1.015, w * 1.1 * (1 - p), o.under || cols[m - 1]); hair(.06 * w, clamp(cut + .2), 1, w * .85 * (1 - p), cols[m - 3]); hair(.2 * w, clamp(cut + .34), .995, w * .5 * (1 - p), cols[1]); }
  const order = Array.from({ length: n }, (_, i) => i).sort((a, b) => R() - .5);
  for (const i of order) {
    const q = i / (n - 1), a = R(), b = R(), e = R(), g = R(); const s0 = clamp(cut + a * a * .62 * (1 - q * .4)), s1 = 1 - b * .1 - p * e * .35; if (s1 - s0 < .06) continue;
    hair((q - .5) * w, s0, s1, w / n * (1 + g * 2.1) * (1 - p * .55), cols[clamp(Math.floor((1 - q) * m + (g - .5) * 1.4), 0, m - 1)]);
  }
  for (let i = 0; i < (o.lines ?? 7); i++) { const a = R(), b = R(), s0 = clamp(cut + a * .45), s1 = clamp(s0 + .25 + b * .45, 0, 1); if (s1 - s0 > .1) hair((R() * 1.5 - .75) * w, s0, s1, 3 + R() * 4, o.ink || '#0e0d10'); }
}
const arcPath = o => { const c = Math.cos((o.rot || 0) * D), s = Math.sin((o.rot || 0) * D), f = o.d || 1; return (t, off) => { const a = lerp(o.a0, o.a1, t) * D, x = Math.cos(a) * (o.rx + off), y = Math.sin(a) * (o.ry + off * (o.ry / o.rx * .5 + .5)); return [o.x + (x * c - y * s) * f, o.y + x * s + y * c]; }; };
const linePath = (a, b, bow = 0) => { const dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, n = [-dy / l, dx / l]; return (t, off) => { const h = off + bow * Math.sin(t * Math.PI); return [a[0] + dx * t + n[0] * h, a[1] + dy * t + n[1] * h]; }; };

// ---- hits --------------------------------------------------------------------
function star(R, n, r0, r1) { const a = []; const o = R() * 6; for (let i = 0; i < n * 2; i++) { const t = o + i / n * Math.PI + (R() - .5) * .16, r = i % 2 ? r0 * (.8 + R() * .4) : r1 * (.5 + R() * .7); a.push([Math.cos(t) * r, Math.sin(t) * r]); } return a; }
function burst(ctx, x, y, r, cols, ink, p, seed) {
  const R = rng(seed), g = Math.min(1, .55 + p * 2.4), h = 1 - clamp((p - .35) / .65); if (h <= 0) return;
  ctx.save(); ctx.translate(x, y); ctx.scale(g, g);
  for (let i = 0; i < 26; i++) { const a = R() * 7, l = r * (1.1 + R() * 1.3), s = r * (.55 + p * .9); ctx.fillStyle = i % 3 ? cols[2] : ink; const u = [Math.cos(a), Math.sin(a)], n = [-u[1], u[0]], w = (3 + R() * 7) * h; ctx.fill(poly([add([0, 0], u, s), add(add([0, 0], u, s + (l - s) * .3), n, w), add([0, 0], u, l * (1 + p * .4)), add(add([0, 0], u, s + (l - s) * .3), n, -w)])); }
  const A = star(R, 13, r * .5, r * 1.15), sc = (k) => poly(A.map(q => [q[0] * k, q[1] * k]));
  ctx.lineJoin = 'miter'; ctx.fillStyle = ink; ctx.fill(sc(h * 1.12)); ctx.fillStyle = cols[3]; ctx.fill(sc(h)); ctx.fillStyle = cols[2]; ctx.fill(sc(h * .82)); ctx.fillStyle = cols[1]; ctx.fill(sc(h * .66)); ctx.fillStyle = '#fff'; ctx.fill(sc(h * .5));
  ctx.restore();
}
function ring(ctx, x, y, r, ry, ink, col, p, seed) { const e = 1 - (1 - p) ** 3, f = arcPath({ x, y, rx: r * e, ry: ry * e, a0: 0, a1: 360 }); const R = rng(seed); for (let i = 0; i < 9; i++) { const a = R() * 360, l = 30 + R() * 70, w = (1 - p) * (5 + R() * 13), L = [], Q = [], g = arcPath({ x, y, rx: r * e * (.92 + R() * .16), ry: ry * e * (.92 + R() * .16), a0: a, a1: a + l }); for (let j = 0; j <= 12; j++) { const h = Math.sin(j / 12 * Math.PI) * w * .5; L.push(g(j / 12, -h)); Q.push(g(j / 12, h)); } ctx.fillStyle = i % 3 ? col : ink; ctx.fill(poly(L.concat(Q.reverse()))); } }
function puffs(ctx, S, x, y, w, p, seed, d = 0) {
  const R = rng(seed), a = []; for (let i = 0; i < 11; i++) { const s = (R() - .5) * 2, g = R(); a.push([x + s * w * (.4 + p * .9) + d * p * w * .8, y - (8 + g * 34) * (.6 + p), (16 + R() * 24) * (1 - p) * (p < .15 ? p / .15 : 1)]); }
  ctx.fillStyle = S.ink; for (const q of a) { ctx.beginPath(); ctx.arc(q[0], q[1], Math.max(0, q[2] + 3), 0, 7); ctx.fill(); }
  ctx.fillStyle = S.id === 'ink' ? '#d9d9d6' : '#d5b795'; for (const q of a) { ctx.beginPath(); ctx.arc(q[0], q[1], Math.max(0, q[2]), 0, 7); ctx.fill(); }
  ctx.fillStyle = S.paper; for (const q of a) { ctx.beginPath(); ctx.arc(q[0] - q[2] * .16, q[1] - q[2] * .2, Math.max(0, q[2] * .8), 0, 7); ctx.fill(); }
}
function rocks(ctx, S, x, y, pw, age, seed, n = 14) {
  const R = rng(seed); for (let i = 0; i < n; i++) { const vx = (R() - .5) * 17 * pw, vy = -(5 + R() * 15) * pw, s = (5 + R() * 15) * Math.min(1.3, pw), px = x + vx * age, py = y + vy * age + .38 * age * age, a = age * (R() - .5) * .5, b = []; for (let j = 0; j < 6; j++) { const t = j / 6 * 6.28 + a, r = s * (.7 + R() * .5); b.push([px + Math.cos(t) * r, py + Math.sin(t) * r]); } if (py > y + 6) continue; part(ctx, { ...S, flip: 1 }, poly(b), S.id === 'ink' ? [S.paper, '#55555a'] : ['#c79a72', '#6f4a45'], { lw: 2, sx: s * .3, sy: s * .4 }); }
}
function focus(ctx, x, y, r, col, seed, n = 90, W = 1280, H = 720, sq = .62) {
  const R = rng(seed); ctx.fillStyle = col; const far = 1700;
  for (let i = 0; i < n; i++) { const a = (i + R() * .9) / n * Math.PI * 2, s = r * (1 + R() * .55), w = (.004 + R() * R() * .022); const u = [Math.cos(a), Math.sin(a) * sq]; ctx.beginPath(); ctx.moveTo(x + u[0] * s, y + u[1] * s); ctx.lineTo(x + Math.cos(a - w) * far, y + Math.sin(a - w) * far * sq); ctx.lineTo(x + Math.cos(a + w) * far, y + Math.sin(a + w) * far * sq); ctx.fill(); }
}
function dashLines(ctx, col, seed, n = 46, W = 1280, H = 720) { const R = rng(seed); ctx.fillStyle = col; for (let i = 0; i < n; i++) { const y = R() * H, l = 200 + R() * 800, x = R() * (W + 400) - 200 - l / 2, h = 1 + R() * R() * 9; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + l * .5, y - h / 2); ctx.lineTo(x + l, y); ctx.lineTo(x + l * .5, y + h / 2); ctx.fill(); } }
const JP = '"Dela Gothic One","Reggae One",sans-serif';
function letters(ctx, S, txt, x, y, size, rot, col, p, seed, step = [.86, .1]) {
  const R = rng(seed), pop = p < .1 ? 1.7 - p * 7 : 1, out = clamp((p - .8) / .2); if (out >= 1) return;
  ctx.save(); ctx.translate(x, y); ctx.rotate(rot * D); ctx.scale(pop, pop); ctx.globalAlpha = 1 - out; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.lineJoin = 'miter'; ctx.miterLimit = 3;
  const g = [...txt], pos = g.map((c, i) => [(i - (g.length - 1) / 2) * size * step[0], (i - (g.length - 1) / 2) * size * step[1] + (R() - .5) * size * .16, (R() - .5) * .22, .84 + R() * .3 + i * .05]);
  for (const pass of [0, 1, 2]) g.forEach((c, i) => { const q = pos[i]; ctx.save(); ctx.translate(q[0], q[1]); ctx.rotate(q[2]); ctx.transform(q[3], 0, -.2, q[3] * 1.12, 0, 0); ctx.font = `${size}px ${JP}`; if (pass === 0) { ctx.strokeStyle = S.ink; ctx.lineWidth = size * .24; ctx.strokeText(c, size * .03, size * .04); } else if (pass === 1) { ctx.strokeStyle = '#fff'; ctx.lineWidth = size * .12; ctx.strokeText(c, 0, 0); } else { ctx.fillStyle = col; ctx.fillText(c, 0, 0); } ctx.restore(); });
  ctx.restore();
}

// ---- the place: stone pillars over a sea of cloud ------------------------------
const TILE = 1800;
function makePlace(S) {
  const inkd = S.id === 'ink', mk = (h, f) => { const c = document.createElement('canvas'), q = 1.5; c.width = TILE * q; c.height = h * q; const x = c.getContext('2d'); x.scale(q, q); f(x); return c; };
  const wrap = (x, f) => { for (const o of [-TILE, 0, TILE]) { x.save(); x.translate(o, 0); f(); x.restore(); } };
  const sky = document.createElement('canvas'); sky.width = 1280; sky.height = 720; { const x = sky.getContext('2d');
    if (inkd) { x.fillStyle = S.paper; x.fillRect(0, 0, 1280, 720); x.fillStyle = '#0e0d10'; for (let j = 0; j < 62; j++) for (let i = 0; i < 135; i++) { const px = i * 9.6 + (j % 2) * 4.8, py = j * 6.6, r = 2.9 * (1 - py / 430); if (r > .3) { x.beginPath(); x.arc(px, py, r, 0, 7); x.fill(); } } x.fillStyle = S.paper; x.beginPath(); x.arc(820, 235, 128, 0, 7); x.fill(); }
    else { const g = x.createLinearGradient(0, 0, 0, 640); g.addColorStop(0, '#1f62c9'); g.addColorStop(.5, '#5fb6ee'); g.addColorStop(1, '#ffe6bd'); x.fillStyle = g; x.fillRect(0, 0, 1280, 720); x.fillStyle = '#fff6d8'; x.beginPath(); x.arc(820, 235, 112, 0, 7); x.fill(); }
    // long torn clouds
    const R = rng(4); for (let i = 0; i < 9; i++) { const y = 60 + i * 42 + R() * 20, a = R() * 1280, w = 260 + R() * 420; for (let j = 0; j < 6; j++) { const l = w * (.4 + R() * .6), px = a + (R() - .5) * w * .6, py = y + j * 6 - 15, h = 4 + R() * 12; x.fillStyle = '#fff'; x.beginPath(); x.moveTo(px - l / 2, py); x.quadraticCurveTo(px, py - h * 2, px + l / 2, py); x.quadraticCurveTo(px, py + h, px - l / 2, py); x.fill(); } }
  }
  const pillar = (x, R, px, top, w, H, c) => {
    const L = [], Q = [], n = 9; for (let i = 0; i <= n; i++) { const y = lerp(top, H, i / n), s = w * (.62 + .38 * i / n) * (.9 + R() * .22); L.push([px - s / 2 + (R() - .5) * w * .12, y]); Q.push([px + s / 2 + (R() - .5) * w * .12, y + (R() - .5) * 20]); }
    const out = poly(L.concat(Q.reverse())); Q.reverse();
    x.lineJoin = 'round'; x.strokeStyle = c.ink; x.lineWidth = c.lw * 2; x.stroke(out); x.fillStyle = c.base; x.fill(out); x.save(); x.clip(out);
    x.fillStyle = c.shade; x.fill(poly([...Q.map((q, i) => [q[0] - w * (.34 + .16 * ((i * 7) % 3 - 1)), q[1]]), [px + w, H], [px + w, top - 20]]));
    for (let i = 0; i < c.n; i++) { const a = px + (R() - .5) * w * .95, y = lerp(top, H, R()), l = 30 + R() * 110; pen(x, [[a, y], [a + (R() - .5) * 16, y + l * .5], [a + (R() - .5) * 14, y + l]], c.lw * (1 + R() * 1.6), a > px + w * .15 && c.deep ? c.deep : c.ink); }
    for (let i = 0; i < c.n * .3; i++) { const y = lerp(top + 20, H, R()), a = px + (R() - .5) * w * .7; pen(x, [[a - 26, y], [a, y + 7], [a + 24, y - 2]], c.lw * 1.4, c.ink); }
    x.restore();
    // scrub and a leaning pine on top
    if (c.tree) { const blob = (bx, by, s) => { const a = []; for (let i = 0; i < 12; i++) { const t = i / 12 * 6.28; a.push([bx + Math.cos(t) * s * (i % 2 ? 1 : .8), by + Math.sin(t) * s * .42 * (i % 2 ? 1 : .75)]); } const g = spline(a); x.lineWidth = c.lw * 2; x.strokeStyle = c.ink; x.stroke(g); x.fillStyle = c.leaf[1]; x.fill(g); x.save(); x.clip(g); x.translate(-s * .12, -s * .16); x.fillStyle = c.leaf[0]; x.fill(g); x.restore(); };
      const e = R() > .5 ? 1 : -1, tx = px + e * w * .1; pen(x, [[tx, top + 14], [tx + e * 14, top - 34], [tx + e * 44, top - 74]], 13, c.ink, .02); blob(tx + e * 14, top - 40, 34); blob(tx + e * 52, top - 70, 44); blob(tx + e * 24, top - 92, 32); blob(px - w * .2, top + 2, w * .24); blob(px + w * .2, top + 5, w * .2); }
  };
  // a bank of cloud: every lump inked first, then filled, so only its upper edge keeps a line
  const mist = (x, y, c, R, ink, lw, s = 1) => { const a = []; for (const row of [0, 1]) { for (let i = 0; i < 30; i++) a.push([i * TILE / 30 + R() * 40, y + row * 30 * s + (R() - .5) * 26, (24 + R() * 40) * s, row]); } for (const row of [0, 1]) { for (const [p, col] of [[lw, ink], [0, c]]) for (const q of a) if (q[3] === row) for (const o of [-TILE, 0, TILE]) { x.fillStyle = col; x.beginPath(); x.ellipse(q[0] + o, q[1], q[2] * 1.5 + p, q[2] + p, 0, 0, 7); x.fill(); } } x.fillStyle = c; x.fillRect(0, y + 34 * s, TILE, 400); for (let i = 0; i < 26; i++) { const px = R() * TILE, py = y + 8 + R() * 60 * s, w = 20 + R() * 46; pen(x, [[px, py], [px + w * .5, py - 9], [px + w, py - 2], [px + w * .9, py + 5]], lw * 1.5, ink); } };
  const far = mk(640, x => { const c = inkd ? { ink: '#8c8c90', base: '#e9e9e6', shade: '#c9c9c8', lw: 1, n: 9 } : { ink: '#7f9fd0', base: '#b9d3ee', shade: '#94b5e0', lw: 1, n: 8 }; const R0 = rng(11); const a = Array.from({ length: 13 }, (_, i) => [i * TILE / 13 + R0() * 60, 170 + R0() * 230, 50 + R0() * 80, R0() * 99]); wrap(x, () => a.forEach(q => pillar(x, rng(q[3]), q[0], q[1], q[2], 640, c))); mist(x, 520, inkd ? S.paper : '#fdeccb', rng(5), inkd ? '#9a9a9d' : '#c9b6b4', 2, .7); });
  const mid = mk(700, x => { const c = inkd ? { ink: '#0e0d10', base: S.paper, shade: '#77777b', deep: '#0e0d10', lw: 1.7, n: 34, tree: 1, leaf: ['#3a3a3e', '#0e0d10'] } : { ink: '#33233c', base: '#d79a6c', shade: '#8a5163', deep: '#33233c', lw: 1.7, n: 26, tree: 1, leaf: ['#4fa05a', '#22635a'] }; const a = [[70, 250, 170, 3], [330, 420, 130, 8], [640, 180, 210, 21], [900, 470, 120, 5], [1190, 300, 190, 31], [1480, 390, 150, 13], [1650, 210, 130, 44]]; wrap(x, () => a.forEach(q => pillar(x, rng(q[3]), q[0], q[1], q[2], 700, c))); mist(x, 560, inkd ? S.paper : '#fff3dc', rng(9), inkd ? '#0e0d10' : '#8a6a78', 3); });
  const floor = mk(420, x => {
    const c = inkd ? { b: S.paper, s: '#cfcfcc', k: '#0e0d10', f: '#0e0d10', l: '#fff' } : { b: '#e8c394', s: '#cc9870', k: '#2b1a2e', f: '#7c4658', l: '#ffe3b4' };
    const R = rng(17), e = []; for (let i = 0; i <= 45; i++) e.push([i * TILE / 45, 26 + (i % 45 ? R() * 9 : 0)]);
    x.fillStyle = c.b; x.fill(poly([...e, [TILE, 420], [0, 420]])); x.strokeStyle = c.k; x.lineWidth = 6; x.stroke(spline(e, false));
    x.fillStyle = c.s; for (let i = 0; i < 40; i++) { const a = R() * TILE, y = 48 + R() * 300, w = 60 + R() * 200; for (const o of [-TILE, 0, TILE]) x.fill(poly([[a + o - w, y], [a + o - w * .3, y - 5 - y * .02], [a + o + w, y + 2], [a + o + w * .2, y + 5 + y * .02]])); }
    // slabs in perspective rows
    for (const y of [70, 128, 214, 336]) { const a = []; for (let i = 0; i <= 30; i++) a.push([i * 60, y + (i % 30 ? (R() - .5) * 5 : 0)]); x.lineWidth = 1.5 + y / 90; x.strokeStyle = c.k; x.stroke(spline(a, false)); }
    [[34, 70, 150], [70, 128, 200], [128, 214, 300], [214, 336, 450], [336, 420, 600]].forEach(([a, b, g], j) => { for (let i = 0; i < TILE / g; i++) { const px = i * g + j * 67; pen(x, [[px, a], [px + 4, (a + b) / 2], [px - 2, b]], 3 + j, c.k, .1); if (R() > .4) { const q = px + R() * g * .7 + 20; pen(x, [[q, a + 6], [q + 18, a + (b - a) * .4], [q + 10, a + (b - a) * .7], [q + 34, b - 4]], 2.5 + j * .7, c.k); pen(x, [[q + 18, a + (b - a) * .4], [q + 44, a + (b - a) * .45], [q + 60, a + (b - a) * .3]], 2 + j * .6, c.k); } } });
  });
  return { sky, far, mid, floor };
}
