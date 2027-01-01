// Builds the track in pieces of 200 units, only the ones near you. "fine" makes it rounder for the other looks.
const CHUNK = 200, GO = [.36, 1, .62];

function buildChunk(k, fine = 1, bare = false) {
  const pipe = Mould(), bits = Mould(), towers = Mould(), { R, point, reach, inTunnel } = Track;
  const N = 24 * fine, dz = 10 / fine, rnd = dice(k * 77 + 5), s0 = k * CHUNK, white = [1, 1, 1];
  const uvq = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
  let ring = null;
  for (let i = 0; i <= CHUNK / dz; i++) {
    const s = s0 + i * dz, A = reach(s), row = [], o = Track.at(s);
    for (let j = 0; j <= N; j++) { const a = clamp(-180 + j * 360 / N, -A, A); row.push([a, o.p.clone().addScaledVector(o.u, -Math.cos(a * D2R) * R).addScaledVector(o.n, Math.sin(a * D2R) * R)]); }
    if (ring) for (let j = 0; j < N; j++) {
      if (row[j + 1][0] - row[j][0] < .01 && ring[j + 1][0] - ring[j][0] < .01) continue;
      const J = j / fine | 0, I = Math.floor((s - dz / 2) / 20), h = dice(J * 91 + I * 17 + (I >> 3) * 5)(), long = J % 2 === 0;
      const tile = long ? (h < .8 ? 0 : 3) : h < .72 ? 1 : 2, a = row[j][0] + 7, sh = (.62 + .38 * Math.cos((a + 25) * D2R)) * (.82 + .3 * h);
      const f = (s - dz) % 20 / 20, x0 = (tile & 1) * .5 + (j % fine) / fine * .5, y0 = (tile >> 1) * .5 + f * .5;
      const warm = h > .93 ? [1.25, 1, .9] : white;
      pipe.quad(ring[j][1], ring[j + 1][1], row[j + 1][1], row[j][1], warm.map(c => c * sh), [1, 0, 0, 1], uvq(x0 + .001, y0 + .001, .5 / fine - .002, dz / 40 - .002), false, [s - dz, s - dz, s, s]);
    }
    // the rails along the open edges
    if (ring && A < 179) for (const e of [-1, 1]) {
      const A0 = reach(s - dz), q = (s, a, r) => point(s, a, r);
      bits.quad(q(s - dz, e * A0, R - .05), q(s, e * A, R - .05), q(s, e * (A + 3), R + .9), q(s - dz, e * (A0 + 3), R + .9), [.3, .32, .4], [1.25, 0, 0, 1], undefined, false, [s - dz, s, s, s - dz]);
      bits.quad(q(s - dz, e * (A0 + 3), R + .9), q(s, e * (A + 3), R + .9), q(s, e * (A - 5), R + 1.5), q(s - dz, e * (A0 - 5), R + 1.5), [.2, .21, .28], [0, 0, 0, 0], undefined, false);
    }
    ring = row;
  }
  const hoop = (s, from, to, r, w, thick, light) => { const n = Math.ceil((to - from) / 15) * fine; for (let i = 0; i < n; i++) { const a = from + (to - from) * i / n, b = from + (to - from) * (i + 1) / n, q = (z, a, r) => point(z, a, r);
    bits.quad(q(s, a, r), q(s, b, r), q(s + w, b, r), q(s + w, a, r), white.map(c => c * .5), light, undefined, false);
    if (thick) { bits.quad(q(s, a, r), q(s, b, r), q(s, b, r + thick), q(s, a, r + thick), [.17, .18, .25], [0, 0, 0, 0], undefined, false); bits.quad(q(s, a, r + thick), q(s, b, r + thick), q(s + w, b, r + thick), q(s + w, a, r + thick), [.1, .1, .15], [0, 0, 0, 0], undefined, false); } } };
  for (let s = s0; s < s0 + CHUNK; s += 50) {
    const t = inTunnel(s + 25);
    if (t > .9) hoop(s, -180, 180, R - .12, 1.4, 0, [1.1, 0, 0, 1]);
    else if (t < .01 && s % 400 === 200) hoop(s, 88, 272, R + 2.4, 3, 1.8, [1.3, 0, 0, 1]);
  }
  for (const [a, b] of Track.tunnels) for (const s of [a, b]) if (s >= s0 && s < s0 + CHUNK) hoop(s, -180, 180, R + .3, 5, 5, [1.6, 0, 0, 1]);
  if (Track.L >= s0 && Track.L < s0 + CHUNK) { hoop(Track.L, 60, 300, R + 1, 6, 4, [2, 2, 2, 0]); for (let i = 0; i < 12; i++) for (let j = 0; j < 3; j++) if ((i + j) % 2) bits.quad(...[[0, 0], [1, 0], [1, 1], [0, 1]].map(([x, y]) => point(Track.L + (j + y) * 5, -90 + (i + x) * 15, R - .08)), white, [.9, .9, .9, 0], undefined, false); }
  // boost pads: three arrows on the floor
  for (const p of Track.pads) if (p.s >= s0 && p.s < s0 + CHUNK) for (let i = 0; i < 4; i++) for (const e of [-1, 1]) {
    const z = p.s - 8 + i * 6; bits.quad(point(z + 4, p.a, R - .1), point(z, p.a + e * 13, R - .1), point(z + 2.6, p.a + e * 13, R - .1), point(z + 7, p.a, R - .1), GO, [...GO.map(c => c * 1.3), 0], undefined, false);
  }
  // Towers rise out of the dark on both sides. None may stand on the track further on.
  if (!bare) for (let i = 0; i < 9; i++) {
    const o = Track.at(s0 + rnd() * CHUNK), side = rnd() < .5 ? -1 : 1, d = 34 + rnd() * rnd() * 210, w = 7 + rnd() * 15, c = o.p.clone().addScaledVector(V(o.n.x, 0, o.n.z).normalize(), side * d), top = c.y - 30 + rnd() * 110, bot = c.y - 330;
    if (Track.P.some((q, i) => i % 3 === 0 && Math.hypot(q.x - c.x, q.z - c.z) < w * .8 + R + 5 && q.y < top + R + 6)) continue;
    const yaw = Math.atan2(o.t.x, o.t.z), C = (k, y) => { const a = yaw + Math.PI / 4 + k * Math.PI / 2; return V(c.x + Math.sin(a) * w * .7, y, c.z + Math.cos(a) * w * .7); }, off = rnd() * 8 | 0;
    for (let f = 0; f < 4; f++) towers.quad(C(f, bot), C(f + 1, bot), C(f + 1, top), C(f, top), [.9, .95, 1.1].map(q => q * (f % 2 ? .75 : 1)), [.55, .75, 1, 0], uvq(off / 8, 0, Math.max(1, Math.round(w / 8)), Math.round((top - bot) / 34)), false);
    towers.quad(C(0, top), C(1, top), C(2, top), C(3, top), [.2, .22, .3], [0, 0, 0, 0], [[0, 0], [0, 0], [0, 0], [0, 0]], false);
    if (rnd() < .4) bits.beam(V(c.x, top, c.z), V(c.x + .01, top + 14 + rnd() * 20, c.z), .8, .8, .2, .2, [.2, .2, .28], [1, .2, .25, 0]);
  }
  return { pipe: pipe.geometry(), bits: bits.geometry(), towers: towers.geometry() };
}

// One block of a gate: a thick slab across the pipe, from the wall almost to the middle.
function buildSlab(h, fine = 1) {
  const m = Mould(), R = Track.R, n = Math.max(2, Math.round(h * 2 / 11)) * fine, P = (a, r, z) => V(Math.sin(a * D2R) * r, -Math.cos(a * D2R) * r, z), red = [1, .13, .16];
  for (let i = 0; i < n; i++) {
    const a = -h + 2 * h * i / n, b = -h + 2 * h * (i + 1) / n, r = R * .34, u = Math.floor(i / fine);
    for (const z of [.8, -.8]) m.quad(P(a, R, z), P(b, R, z), P(b, r, z), P(a, r, z), z > 0 ? [1, 1, 1] : [.5, .5, .5], [...red, 0], [[u / 2, 0], [u / 2 + .5 / fine, 0], [u / 2 + .5 / fine, 1], [u / 2, 1]], false);
    m.quad(P(a, r, .8), P(b, r, .8), P(b, r, -.8), P(a, r, -.8), [1, .8, .8], [1.4, .3, .3, 0], [[.02, .02], [.02, .02], [.02, .02], [.02, .02]], false);
  }
  for (const a of [-h, h]) m.quad(P(a, R, .8), P(a, R, -.8), P(a, R * .34, -.8), P(a, R * .34, .8), [1, .8, .8], [1.4, .3, .3, 0], [[.02, .02], [.02, .02], [.02, .02], [.02, .02]], false);
  return m.geometry();
}
