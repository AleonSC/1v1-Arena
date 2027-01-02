// The track: a centre line, a half pipe round it that sometimes closes into a tunnel, and what stands in it.
// Everything on it has a place (s = how far along, a = angle round the pipe, 0 is the bottom).
const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);
const D2R = Math.PI / 180;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const ease = t => { t = clamp(t, 0, 1); return t * t * (3 - 2 * t); };
const wrap = d => ((d + 180) % 360 + 360) % 360 - 180;
const dice = seed => () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };

const Track = (() => {
  const R = 16, L = 15600, STEP = 5, HALF = 92, CURL = 240;   // CURL: how long the walls take to close over you
  const MPH = .3;                                             // one mph in units a second
  const tunnels = [[1500, 2400], [3700, 4900], [6500, 7300], [9300, 11000], [12400, 13500]];
  // Turns, in degrees: [from, length, yaw, pitch]. The 360 is a loop. It leans to the side on its way up, so that it comes down beside itself.
  const turns = [
    [250, 700, 38, 0], [900, 600, -30, -14], [1500, 800, -40, 10], [2300, 500, 0, 16], [2700, 800, 62, -14], [3500, 700, -30, -12],
    [4100, 800, -55, 20], [5000, 1500, 0, 360], [5000, 700, 30, 0], [5800, 700, -16, 0], [6500, 700, 60, -8], [7200, 600, -45, 14], [7800, 700, 50, -20], [8500, 800, -70, 6],
    [9400, 800, 50, 16], [10200, 800, -30, -24], [11000, 700, 56, 10], [11700, 700, -60, 8], [12500, 900, 40, -16], [13500, 800, -30, 12], [14300, 700, 25, -4],
  ];
  const n = Math.ceil(L / STEP) + 260, P = [], T = [], U = [], N = [];
  const p = V(0, 0, 0);
  for (let i = 0; i < n; i++) {
    let yaw = 0, pitch = 0;
    for (const [at, len, y, q] of turns) { const e = ease((i * STEP - at) / len); yaw += y * e; pitch += q * e; }
    yaw *= D2R; pitch *= D2R;
    const t = V(Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), -Math.cos(yaw) * Math.cos(pitch));
    const r = V(Math.cos(yaw), 0, Math.sin(yaw));
    P.push(p.clone()); T.push(t); N.push(r); U.push(V().crossVectors(r, t));
    p.addScaledVector(t, STEP);
  }
  const lerp = (A, s, out) => { const f = clamp(s / STEP, 0, n - 2), i = f | 0; return out.copy(A[i]).lerp(A[i + 1], f - i); };
  const at = (s, o = { p: V(), t: V(), u: V(), n: V() }) => { lerp(P, s, o.p); if (s < 0) o.p.addScaledVector(T[0], s); lerp(T, s, o.t).normalize(); lerp(U, s, o.u).normalize(); lerp(N, s, o.n).normalize(); return o; };
  // How far up the walls reach on each side: 92 degrees in the open, 180 in a tunnel.
  const reach = s => { let c = 0; for (const [a, b] of tunnels) c = Math.max(c, Math.min(ease((s - a + CURL) / CURL), ease((b + CURL - s) / CURL))); return HALF + (180 - HALF) * c; };
  const inTunnel = s => (reach(s) - HALF) / (180 - HALF);
  const tmp = { p: V(), t: V(), u: V(), n: V() };
  // A point in the world for a place in the pipe.
  const point = (s, a, r, out = V()) => { at(s, tmp); a *= D2R; return out.copy(tmp.p).addScaledVector(tmp.u, -Math.cos(a) * r).addScaledVector(tmp.n, Math.sin(a) * r); };
  const bend = s => { const i = clamp(s / STEP | 0, 1, n - 3), d = V().subVectors(T[i + 2], T[i - 1]); return d.dot(N[i]) / (3 * STEP); };

  // What is in the way, and what speeds you up.
  const gates = [], pads = [], rnd = dice(41);
  let s = 620, last = 0;
  while (s < L - 260) {
    const mph = clamp(330 + s * .11, 0, 1000), gap = mph * MPH * (1.35 + rnd() * .35), tun = inTunnel(s) > .99, open = inTunnel(s) < .01;
    if (tun || open) {
      const k = rnd(); let g;
      if (tun) g = k < .34 ? { c: rnd() * 360 - 180, h: [88], spin: 0 } : k < .7 ? { c: rnd() * 360, h: [34, 34], spin: (rnd() < .5 ? -1 : 1) * (45 + rnd() * 35) } : { c: rnd() * 360, h: [22, 22, 22], spin: (rnd() < .5 ? -1 : 1) * 32 };
      else g = k < .55 ? { c: clamp(last + rnd() * 70 - 35, -50, 50), h: [24 + rnd() * 12], spin: 0 } : k < .8 ? { c: rnd() < .5 ? -52 : 52, h: [40], spin: 0 } : { c: 0, h: [40], spin: 0 };
      g.s = s; gates.push(g); last = -g.c;
      const pa = tun ? wrap(g.c + 180 + rnd() * 60 - 30) : clamp(g.c > 0 ? g.c - 62 : g.c + 62, -70, 70);
      if (rnd() < .72) pads.push({ s: s + gap * .5, a: pa });
    }
    s += gap;
  }
  pads.unshift({ s: 260, a: 0 }, { s: 430, a: -30 });
  // The blocks of a gate at a moment: [middle, half width] in degrees.
  const blocks = (g, t) => g.h.map((h, i) => [g.c + g.spin * t + i * 360 / g.h.length, h]);
  return { R, L, MPH, HALF, STEP, CURL, tunnels, at, reach, inTunnel, point, bend, gates, pads, blocks, P };
})();
