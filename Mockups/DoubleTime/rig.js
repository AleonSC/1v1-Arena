// People: a pose is a handful of points, the joints between them are worked out, and each look dresses them.
'use strict';
const TAU = Math.PI * 2, clamp = (x, a = 0, b = 1) => x < a ? a : x > b ? b : x, lerp = (a, b, t) => a + (b - a) * t;
const ease = t => t * t * (3 - 2 * t), fr = x => x - Math.floor(x), rnd = (i, k = 0) => fr(Math.sin(i * 127.1 + k * 311.7) * 43758.5453);

const mk = (hip, lean, look, fF, fB, hF, hB, gun) => ({ hip, lean, look, fF, fB, hF, hB, gun });
const sho = p => [p.hip[0] + 47 * Math.sin(p.lean), p.hip[1] - 47 * Math.cos(p.lean)];

const POSE = {
  win(b) { const j = Math.abs(Math.sin(b * Math.PI)), p = mk([0, -74 - j * 26], 0, -.2, [18, -j * 34], [-18, -j * 16], [0, 0], [0, 0], -1.35), h = sho(p); p.hF = [h[0] + 14, h[1] - 48]; p.hB = [h[0] - 24, h[1] - 42 + j * 12]; return p; },
};
function solve(a, b, l1, l2, dir) {
  let dx = b[0] - a[0], dy = b[1] - a[1], d = Math.hypot(dx, dy) || .01; const m = (l1 + l2) * .998; if (d > m) { dx *= m / d; dy *= m / d; d = m; }
  const e = [a[0] + dx, a[1] + dy], t = Math.acos(clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1)), g = Math.atan2(dy, dx) + t * dir;
  return [[a[0] + Math.cos(g) * l1, a[1] + Math.sin(g) * l1], e];
}
function joints(p) {
  const s = sho(p), h = p.hip, J = { hip: h, sh: s, lean: p.lean, look: p.look, gun: p.gun };
  J.head = [s[0] + Math.sin(p.lean * .7) * 25, s[1] - Math.cos(p.lean * .7) * 25]; J.hrot = p.lean * .55 + p.look;
  [J.kF, J.fF] = solve(h, p.fF, 40, 41, -1); [J.kB, J.fB] = solve(h, p.fB, 40, 41, -1);
  [J.eF, J.hF] = solve(s, p.hF, 26, 27, 1); [J.eB, J.hB] = solve(s, p.hB, 26, 27, 1); return J;
}

// shapes
const poly = (pts, close = true) => { const p = new Path2D(); pts.forEach((q, i) => i ? p.lineTo(q[0], q[1]) : p.moveTo(q[0], q[1])); if (close) p.closePath(); return p; };
const disc = (x, y, r, ry = r, a = 0) => { const p = new Path2D(); p.ellipse(x, y, r, ry, a, 0, TAU); return p; };
const box = (x, y, w, h, r = 0) => { const p = new Path2D(); r ? p.roundRect(x, y, w, h, r) : p.rect(x, y, w, h); return p; };
const svg = d => new Path2D(d);
function limb(a, k, b, w1, w2, w3) {
  const p = new Path2D(), q = (u, v, r, s) => { const g = Math.atan2(v[1] - u[1], v[0] - u[0]) + Math.PI / 2, c = Math.cos(g), n = Math.sin(g); p.moveTo(u[0] + c * r, u[1] + n * r); p.lineTo(u[0] - c * r, u[1] - n * r); p.lineTo(v[0] - c * s, v[1] - n * s); p.lineTo(v[0] + c * s, v[1] + n * s); p.closePath(); };
  q(a, k, w1, w2); q(k, b, w2, w3); for (const [u, r] of [[a, w1], [k, w2], [b, w3]]) { p.moveTo(u[0] + r, u[1]); p.arc(u[0], u[1], r, 0, TAU); } return p;
}
// one part of a body: halo pass (sticker edge) or outline and fill
function part(c, S, path, fill, line = S.line, lw = S.lw) {
  if (S.pass === 1) { c.strokeStyle = S.halo; c.lineWidth = S.haloW * 2; c.lineJoin = 'round'; c.stroke(path); return; }
  if (S.flat) { c.fillStyle = S.flat; c.fill(path); return; }
  if (lw) { c.strokeStyle = line; c.lineWidth = lw * 2; c.lineJoin = 'round'; c.stroke(path); }
  if (fill) { c.fillStyle = fill; c.fill(path); }
}
const at = (c, p, a, f) => { c.save(); c.translate(p[0], p[1]); c.rotate(a); f(); c.restore(); };
function ribbon(a, n, len, w0, w1, t, wind, droop, amp) {
  const L = [], R = []; let x = a[0], y = a[1];
  for (let i = 0; i <= n; i++) { const u = i / n, w = lerp(w0, w1, u), g = Math.PI - .15 + lerp(-droop, 0, wind) - Math.sin(t * 9 - i * .9) * amp * u; L.push([x - Math.sin(g) * w, y + Math.cos(g) * w]); R.unshift([x + Math.sin(g) * w, y - Math.cos(g) * w]); x += Math.cos(g) * len / n; y += Math.sin(g) * len / n; }
  return [...L, ...R];
}
// S: the clothes. i: { t, wind 0..1, hat: 0..1 how far through its flight the hat is, who }
function person(c, x, y, k, J, S, i) {
  c.save(); c.translate(x, y); c.scale(k, k);
  const go = pass => {
    S.pass = pass; const w = S.w;
    S.behind?.(c, J, S, i);
    part(c, S, limb(J.sh, J.eB, J.hB, w.a[0], w.a[1], w.a[2]), S.sleeve2 || S.sleeve); part(c, S, disc(J.hB[0], J.hB[1], w.hand), S.skin);
    for (const [kn, f, col] of [[J.kB, J.fB, S.leg2 || S.leg], [J.kF, J.fF, S.leg]]) {
      const an = Math.atan2(f[1] - kn[1], f[0] - kn[0]);
      part(c, S, limb(J.hip, kn, f, w.l[0], w.l[1], w.l[2]), col); S.shin?.(c, S, kn, f, an);
      at(c, f, clamp(an - Math.PI / 2, -.2, 1.5), () => S.shoe(c, S));
    }
    S.torso(c, J, S, i);
    at(c, J.head, J.hrot, () => { S.head(c, S, i); const u = i.hat; if (u > 0 && u < 1) { c.translate(-40 * u * (1 - u) * 4, -150 * 4 * u * (1 - u)); c.rotate(-u * TAU * 2); } S.hat?.(c, S, i); });
    at(c, J.hF, J.gun, () => S.gun(c, S, i));
    part(c, S, limb(J.sh, J.eF, J.hF, w.a[0], w.a[1], w.a[2]), S.sleeve); S.cuff?.(c, S, J); part(c, S, disc(J.hF[0], J.hF[1], w.hand), S.skin);
  };
  if (S.halo) go(1); go(0); c.restore();
}
