// The convention hall: everything that stands still. In metres, y up; the seeker looks in from +x +z.
const GLOW = 100; // a colour with this added gives off its own light

class Mesh3 {
  constructor() { this.pos = []; this.nor = []; this.col = []; }
  tri(a, b2, c2, n, col) { this.pos.push(...a, ...b2, ...c2); this.nor.push(...n, ...n, ...n); this.col.push(col, col, col); }
  quad(a, b2, c2, d, n, col) { this.tri(a, b2, c2, n, col); this.tri(a, c2, d, n, col); }
  /** x, z the middle; y the bottom. o.ry turns it; o.top another colour on top. */
  box(x, y, z, w, h, d, col, o = {}) {
    const s = Math.sin(o.ry || 0), k = Math.cos(o.ry || 0);
    boxFaces(0, 0, 0, w, h, d, (a, n) => {
      this.pos.push(x + a[0] * k + a[2] * s, y + h / 2 + a[1], z - a[0] * s + a[2] * k);
      this.nor.push(n[0] * k + n[2] * s, n[1], -n[0] * s + n[2] * k);
      this.col.push(n[1] > .5 && o.top !== undefined ? o.top : col);
    });
  }
  /** Round, from radius r0 at y0 to r1 at y1; col may be a list, taken in turn round it. */
  drum(x, z, y0, r0, y1, r1, col, n = 16, cap) {
    const C = Array.isArray(col) ? col : [col], ny = (r0 - r1) / Math.hypot(r0 - r1, y1 - y0) || 0, nh = Math.sqrt(1 - ny * ny);
    for (let i = 0; i < n; i++) {
      const a = i / n * 2 * Math.PI, b2 = (i + 1) / n * 2 * Math.PI, m = (a + b2) / 2, p = (r, t, y) => [x + Math.cos(t) * r, y, z + Math.sin(t) * r];
      this.quad(p(r0, a, y0), p(r1, a, y1), p(r1, b2, y1), p(r0, b2, y0), [Math.cos(m) * nh, ny, Math.sin(m) * nh], C[i % C.length]);
      if (r1 > .02) this.tri([x, y1, z], p(r1, b2, y1), p(r1, a, y1), [0, 1, 0], cap ?? C[i % C.length]);
    }
  }
  /** A sculpture out of cubes v wide. f(x, y, z) gives [how far outside, colour]. */
  sculpt(f, [x0, y0, z0, x1, y1, z1], v, ox = 0, oy = 0, oz = 0) {
    const nx = Math.ceil((x1 - x0) / v), ny = Math.ceil((y1 - y0) / v), nz = Math.ceil((z1 - z0) / v), D = new Float32Array(nx * ny * nz), C = new Uint8Array(nx * ny * nz);
    const at = (i, j, k) => (i < 0 || j < 0 || k < 0 || i >= nx || j >= ny || k >= nz) ? 9 : D[i + nx * (j + ny * k)];
    for (let k = 0, q = 0; k < nz; k++) for (let j = 0; j < ny; j++) for (let i = 0; i < nx; i++, q++) { const [d, c2] = f(x0 + (i + .5) * v, y0 + (j + .5) * v, z0 + (k + .5) * v); D[q] = d; C[q] = c2; }
    for (let k = 0, q = 0; k < nz; k++) for (let j = 0; j < ny; j++) for (let i = 0; i < nx; i++, q++) {
      if (D[q] > 0) continue;
      let g = null;
      boxFaces(ox + x0 + (i + .5) * v, oy + y0 + (j + .5) * v, oz + z0 + (k + .5) * v, v, v, v, (a, n) => {
        if (!g) { const c2 = (m, l) => Math.min(m, l); g = [c2(at(i + 1, j, k), 1) - c2(at(i - 1, j, k), 1), c2(at(i, j + 1, k), 1) - c2(at(i, j - 1, k), 1), c2(at(i, j, k + 1), 1) - c2(at(i, j, k - 1), 1)]; const l = Math.hypot(...g) || 1; g = g.map(t => t / l); }
        const m = [0, 1, 2].map(t => g[t] * .75 + n[t] * .35), l = Math.hypot(...m) || 1;
        this.pos.push(...a); this.nor.push(m[0] / l, m[1] / l, m[2] / l); this.col.push(C[q]);
      }, n => at(i + n[0], j + n[1], k + n[2]) <= 0);
    }
  }
}

const ell = (x, y, z, cx, cy, cz, a, b2, c2) => { const q = Math.hypot((x - cx) / a, (y - cy) / b2, (z - cz) / c2); return (q - 1) * Math.min(a, b2, c2); };
const cap = (x, y, z, A, B, r0, r1 = r0) => { const d = B.map((v, i) => v - A[i]), p = [x - A[0], y - A[1], z - A[2]], t = Math.max(0, Math.min(1, (p[0] * d[0] + p[1] * d[1] + p[2] * d[2]) / (d[0] ** 2 + d[1] ** 2 + d[2] ** 2))); return Math.hypot(p[0] - d[0] * t, p[1] - d[1] * t, p[2] - d[2] * t) - (r0 + (r1 - r0) * t); };
const closest = list => list.reduce((m, q) => q[0] < m[0] ? q : m);

const blocks = []; // where nobody can stand: {x, z, w, d} or {x, z, r}
const CROWD = 43;  // how far the crowd reaches from the middle

function buildHall() {
  const m = new Mesh3(), block = (x, z, w, d) => blocks.push({ x, z, w, d }), round = (x, z, r) => blocks.push({ x, z, r });
  const flat = (x, z, w, d, y, col) => m.quad([x - w / 2, y, z - d / 2], [x - w / 2, y, z + d / 2], [x + w / 2, y, z + d / 2], [x + w / 2, y, z - d / 2], [0, 1, 0], col);
  // The floor, and the carpets along the aisles.
  flat(0, 0, 200, 200, 0, P.floor);
  for (const [x, z, w, d] of [[17.5, 0, 6, 180], [0, 15.5, 180, 6], [-24, 0, 5, 180], [0, -22, 180, 5]]) flat(x, z, w, d, .02, P.red);

  // ---- The stage: a stormy sea with a ship and a serpent.
  const X0 = -15, X1 = 9, Z0 = -13, Z1 = 7, H = 9;
  m.box((X0 + X1) / 2, 0, (Z0 + Z1) / 2, X1 - X0, .5, Z1 - Z0, P.ink); block((X0 + X1) / 2, (Z0 + Z1) / 2, X1 - X0 + .8, Z1 - Z0 + .8);
  m.box(X0 - .2, 0, (Z0 + Z1) / 2, .4, H, Z1 - Z0 + .4, P.violet0); m.box((X0 + X1) / 2, 0, Z0 - .2, X1 - X0 + .4, H, .4, P.violet0);
  const painted = (u, h, far) => { // u along the wall, h up it
    const wave = h - 2.3 - Math.sin(u * .9) * .5 - Math.sin(u * 2.3 + 1) * .22;
    if (wave < 0) return wave > -.28 ? P.ice : wave > -1.1 ? P.teal1 : P.teal0;
    if (!far && Math.hypot(u - 6.5, h - 6.1) < 1.55) return Math.hypot(u - 7.1, h - 6.5) < 1.35 ? P.butter : P.gold;
    const cl = Math.sin(u * .55 + h * 1.4) + Math.sin(u * 1.3 - h * 2.1) * .5;
    if (h > 6.9 + Math.sin(u) * .4) return P.night;
    return cl > .75 ? P.coral : cl > .25 ? P.pink0 : cl > -.35 ? P.plum : P.violet0;
  };
  const q = .25;
  for (let u = 0; u < Z1 - Z0; u += q) for (let h = .5; h < H; h += q) { const z = Z0 + u; m.quad([X0 + .02, h, z + q], [X0 + .02, h, z], [X0 + .02, h + q, z], [X0 + .02, h + q, z + q], [1, 0, 0], painted(u, h)); }
  for (let u = 0; u < X1 - X0; u += q) for (let h = .5; h < H; h += q) { const x = X0 + u; m.quad([x, h, Z0 + .02], [x + q, h, Z0 + .02], [x + q, h + q, Z0 + .02], [x, h + q, Z0 + .02], [0, 0, 1], painted(-u - 3, h, 1)); }
  // The ship, its nose towards +z.
  m.sculpt((x, y, z) => {
    const t = z / 6.2, wide = 2.1 * Math.sqrt(Math.max(0, 1 - Math.max(0, t) ** 2.4)) * (t < 0 ? 1 - t * t * .18 : 1), top = 2.5 + Math.abs(t) ** 2 * 1.5 + (z < -3.4 ? 1.1 : 0), w2 = wide * Math.min(1, .35 + y / 2.4);
    let d = Math.max(Math.abs(x) - w2, y - top, Math.abs(z) - 6.2, -y);
    if (y > 2 && z > -3.2) d = Math.max(d, -(Math.max(Math.abs(x) - w2 + .3, 2 - y)));
    const port = Math.abs(y - 1.6) < .22 && Math.abs((z + 20) % 1.8 - .9) < .3;
    return [d, port ? P.black : y > top - .3 ? P.gold : Math.floor(y / .45) % 2 ? P.leather : P.rust];
  }, [-2.4, 0, -6.4, 2.4, 5.4, 6.4], .16, -6.5, .5, -3);
  for (const [z, h] of [[-5.8, 7.6], [-1.6, 8.6]]) {
    m.box(-6.5, 2, z, .3, h, .3, P.umber); m.box(-6.5, 2 + h - 1.1, z, 5.2, .2, .2, P.umber); m.box(-6.5, 2 + h - 5, z, 5.4, .2, .2, P.umber);
    m.sculpt((x, y, zz) => { const belly = Math.cos(x / 2.7 * 1.4) * Math.sin(Math.PI * y / 4) * 1.1; return [Math.max(Math.abs(zz - belly) - .24, Math.abs(x) - 2.5, Math.abs(y - 2) - 1.95), Math.floor((x + 10) / .85) % 2 ? P.white : P.scarlet]; }, [-2.7, 0, -.4, 2.7, 4, 1.5], .14, -6.5, 2 + h - 5, z + .1);
  }
  m.box(-6.5, 10, -1.6, .1, 1.3, 1.6, P.black); m.box(-6.5, 3.9, 4.3, .2, .2, 3.4, P.umber);
  // The serpent, in and out of the floor.
  const coil = [[-1.5, 0, 3.2], [-.5, 2.5, 2.2], [1.2, 3.2, .8], [2.7, 1.8, -.4], [3.3, -.6, -1]], neck = [[4, -.4, 3.4], [3.4, 2.2, 3.8], [4.1, 4.4, 2.6], [5.4, 5.3, 3.2], [6.5, 4.9, 4.2]];
  m.sculpt((x, y, z) => {
    const s = [];
    const run = (pts, r0, r1) => { for (let i = 0; i + 1 < pts.length; i++) { const f = i / pts.length, d = cap(x, y, z, pts[i], pts[i + 1], r0 + (r1 - r0) * f, r0 + (r1 - r0) * (i + 1) / pts.length); s.push([d, Math.floor((x + z + y * 2 + 40) / .7) % 3 ? P.green1 : P.green0]); } };
    run(coil, 1, .75); run(neck, 1, .7);
    s.push([ell(x, y, z, 6.6, 5, 4.3, 1.15, .75, 1.15), P.green1], [ell(x, y, z, 7.4, 4.55, 5, .7, .28, .7), P.scarlet], [ell(x, y, z, 6.9, 5.7, 3.7, .3, .3, .3), P.yellow], [ell(x, y, z, 6.1, 5.7, 4.6, .3, .3, .3), P.yellow]);
    for (const [i, h] of [[1, 1.7], [2, 1.7], [3, 1.2]]) s.push([cap(x, y, z, coil[i], [coil[i][0], coil[i][1] + h, coil[i][2]], .45, .08), P.amber]);
    for (const [i, h] of [[1, 0], [2, 1.7], [3, 1.6]]) if (h) s.push([cap(x, y, z, neck[i], [neck[i][0] - .7, neck[i][1] + h, neck[i][2] - .5], .4, .06), P.amber]);
    return closest(s);
  }, [-3, 0, -3, 8.4, 7.4, 6], .15, 0, .5, 0);
  // Its ropes and torches.
  for (const [x, z] of [[X1 + .2, Z1 + .2], [X1 + .2, -3], [-3, Z1 + .2], [X0, Z1 + .2], [X1 + .2, Z0]]) { m.drum(x, z, 0, .7, .3, .6, P.slate2, 8); m.drum(x, z, .3, .16, 1.7, .16, P.slate3, 6); m.drum(x, z, 1.7, .35, 2.1, .75, P.steel, 8); m.drum(x, z, 2.1, .55, 3, .02, GLOW + P.amber, 6); m.drum(x, z, 2.1, .3, 3.3, .02, GLOW + P.yellow, 5); round(x, z, .9); }

  // ---- The giant duck.
  m.sculpt((x, y, z) => closest([
    [ell(x, y, z, 0, 1.9, 0, 3, 2, 2.4), P.yellow], [ell(x, y, z, -2.7, 3, 0, 1, .9, 1), P.yellow], [ell(x, y, z, 1.4, 5, 0, 1.75, 1.7, 1.65), P.yellow],
    [ell(x, y, z, 3.1, 4.7, 0, 1.1, .38, .9), P.orange], [ell(x, y, z, 2.5, 5.6, .95, .38, .45, .4), P.ink], [ell(x, y, z, 2.5, 5.6, -.95, .38, .45, .4), P.ink], [ell(x, y, z, -.4, 2.4, 2.1, 1.5, .9, .5), P.amber]]),
    [-3.9, 0, -2.6, 4.4, 6.9, 2.9], .17, -8, 0, 24); round(-9.2, 24, 2.6); round(-6.6, 24, 2.6);

  // ---- The robot.
  { const x = 25, z = -3, r = (dx, y, dz, w, h, d, col) => m.box(x + dx, y, z + dz, w, h, d, col);
    for (const s of [-1, 1]) { r(.2, 0, 1.1 * s, 2.2, .8, 1.4, P.blue0); r(0, .8, 1.1 * s, .8, 1.2, .8, P.grey2); r(0, 1.8, 1.1 * s, 1.3, 1.5, 1.2, P.blue1); r(0, 5.2, 2.5 * s, 1.9, 1.5, 1.6, P.blue2); r(0, 4.2, 2.6 * s, .8, 1.2, .8, P.grey2); r(0, 2.7, 2.6 * s, 1.3, 1.7, 1.2, P.blue1); r(0, 2.1, 2.6 * s, 1, .7, .9, P.grey1); }
    r(0, 3.2, 0, 1.4, .6, 2, P.grey1); r(0, 3.8, 0, 2.2, 2.6, 3.3, P.blue1); r(1.12, 4.7, 0, .1, .9, 1.5, GLOW + P.amber); r(.1, 6.4, 0, 1.4, 1.3, 1.5, P.blue2); r(.82, 6.8, 0, .1, .35, 1.1, GLOW + P.sky); r(-.2, 7.7, .5, .1, 1.1, .1, P.silver); block(x, z, 2.6, 6.6); }

  // ---- The merry-go-round.
  { const x = 27, z = 24; m.drum(x, z, 0, 5, .5, 5, P.wine, 24, P.sand); m.drum(x, z, .5, 1.2, 5, 1.2, [P.gold, P.white], 12); m.drum(x, z, 4.3, 5.2, 5, 5.3, [P.white, P.scarlet], 24); m.drum(x, z, 5, 5.3, 8, .3, [P.scarlet, P.white], 24); m.drum(x, z, 8, .4, 9, .05, P.yellow, 6);
    for (let i = 0; i < 10; i++) { const a = i * Math.PI / 5 + .2, r = i % 2 ? 3 : 4.3, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r, y = 1.1 + (i % 3) * .35, ry = -a - Math.PI / 2, col = [P.white, P.tan, P.ink, P.silver, P.pink1][i % 5];
      m.box(px, .5, pz, .1, 4, .1, P.gold); m.box(px, y, pz, 1.3, .55, .45, col, { ry }); const f = [Math.cos(ry), -Math.sin(ry)]; m.box(px + f[0] * .7, y + .35, pz + f[1] * .7, .35, .8, .3, col, { ry }); m.box(px + f[0] * .95, y + .85, pz + f[1] * .95, .6, .3, .3, col, { ry }); for (const l of [-.45, .45]) m.box(px + f[0] * l, y - .55, pz + f[1] * l, .16, .6, .3, col, { ry }); }
    round(x, z, 5.5); }

  // ---- Stalls: a counter, goods, and a striped roof. face: which way they sell.
  const stall = (x, z, face, c1, sign) => {
    const along = face === 'x', w = along ? 2.4 : 4.4, d = along ? 4.4 : 2.4, sx = along ? 1 : 0, sz = along ? 0 : 1;
    m.box(x - sx * 1, 0, z - sz * 1, along ? .2 : 4.4, 3.2, along ? 4.4 : .2, P.night); m.box(x + sx * .7, 0, z + sz * .7, along ? .8 : 4.2, 1, along ? 4.2 : .8, sign, { top: P.sand });
    for (let i = -2; i <= 2; i++) { const t = i * .8; m.box(x + sx * .7 + sz * t, 1, z + sz * .7 + sx * t, .4, .25 + Math.abs(i * 7 % 3) * .16, .4, [P.scarlet, P.amber, P.lime, P.pink1, P.sky][i + 2]); m.box(x - sx * .85 + sz * t, 1.5, z - sz * .85 + sx * t, along ? .1 : .6, .8, along ? .6 : .1, [P.butter, P.coral, P.ice, P.violet2, P.white][i + 2]); }
    for (let i = 0; i < 8; i++) { const t = -2.2 + (i + .5) * .55, col = i % 2 ? P.white : c1; const A = [x - sx * 1.2 + sz * (t - .275), 3.7, z - sz * 1.2 + sx * (t - .275)], B2 = [x - sx * 1.2 + sz * (t + .275), 3.7, z - sz * 1.2 + sx * (t + .275)], C2 = [x + sx * 1.6 + sz * (t + .275), 2.7, z + sz * 1.6 + sx * (t + .275)], D2 = [x + sx * 1.6 + sz * (t - .275), 2.7, z + sz * 1.6 + sx * (t - .275)]; m.quad(A, B2, C2, D2, [sx * .35, .93, sz * .35], col); m.quad(D2, C2, [C2[0], 2.35, C2[2]], [D2[0], 2.35, D2[2]], [sx, 0, sz], col); }
    for (const t of [-2.1, 2.1]) m.box(x + sx * 1.5 + sz * t, 0, z + sz * 1.5 + sx * t, .12, 2.7, .12, P.grey1);
    block(x, z, w + .5, d + .5);
  };
  [[-5, P.green1, P.violet1], [0, P.violet1, P.wine], [5, P.scarlet, P.teal1], [10, P.teal2, P.rust]].forEach(([x, a, s]) => stall(x, -29, 'z', a, s));
  [[-7, P.pink0, P.blue0], [-2, P.orange, P.pine], [3, P.blue1, P.wine]].forEach(([z, a, s]) => stall(-31, z, 'x', a, s));
  [[22, P.scarlet, P.teal1], [27, P.green1, P.rust], [32, P.violet1, P.blue0]].forEach(([x, a, s]) => stall(x, -16, 'z', a, s));

  // ---- Curtains that part the hall.
  const drapes = (x, z, n, along, cols = [P.tan, P.red, P.rust, P.slate3]) => { for (let i = 0; i < n; i++) { const t = (i - (n - 1) / 2) * 1.7, col = cols[i % cols.length]; m.box(x + (along ? t : 0), 0, z + (along ? 0 : t), along ? 1.7 : .2, 3, along ? .2 : 1.7, col); m.box(x + (along ? t : 0), 2.5, z + (along ? 0 : t), along ? 1.7 : .24, .5, along ? .24 : 1.7, col === P.slate3 ? P.silver : col === P.red ? P.wine : col === P.rust ? P.tan : P.gold); } block(x, z, along ? n * 1.7 + .5 : .9, along ? .9 : n * 1.7 + .5); };
  drapes(-19, 11, 5, true); drapes(12.6, -20, 5, false); drapes(13, 24, 6, false); drapes(29.5, 10.5, 7, true); drapes(3, 32, 7, true); drapes(-29, 25, 5, false); drapes(-12, -33, 6, true);

  // ---- Round tables with a candle and somebody's drink.
  for (const [x, z] of [[-18.5, 27], [-22, 31], [-17, 33], [-20.5, 22.5], [36, 3], [33, 6], [37, -6]]) { m.drum(x, z, 0, 1.25, 1.05, 1.1, P.silver, 14, P.white); m.drum(x, z, 1.05, .1, 1.4, .1, P.scarlet, 5); m.box(x + .5, 1.05, z - .4, .25, .3, .25, P.sky); round(x, z, 1.4); }

  // ---- The ice cream van.
  { const x = 7, z = 25; m.box(x, .5, z, 5.4, 2.4, 2.3, P.pink2, { top: P.white }); m.box(x + 2.9, .5, z, 1, 1.3, 2.1, P.pink2); m.box(x + 2.75, 1.8, z, .3, .9, 1.9, P.teal0); m.box(x, .5, z, 5.5, .45, 2.4, P.pink0); m.box(x - .4, 1.6, z + 1.17, 2.6, 1, .06, P.night); m.box(x - .4, 1.45, z + 1.4, 2.8, .12, .5, P.white);
    for (const s of [-1.7, 1.9]) m.box(x + s, 0, z, 1, 1, 2.45, P.ink);
    m.drum(x - 1, z, 2.9, .2, 4.2, .75, P.tan, 10); m.sculpt((a, y, c2) => [ell(a, y, c2, 0, 0, 0, .95, .8, .95), y > .1 ? P.pink1 : P.white], [-1, -.5, -1, 1, 1, 1], .15, x - 1, 4.5, z); m.drum(x - 1, z, 5.2, .25, 5.6, .05, P.scarlet, 6); block(x + .3, z, 7, 3.4); }

  // ---- The flying saucer.
  { const x = -31, z = -21; m.drum(x, z, 3.2, 1, 3.8, 4, P.slate3, 20); m.drum(x, z, 3.8, 4, 4.5, 1.8, P.steel, 20); m.sculpt((a, y, c2) => [Math.max(ell(a, y, c2, 0, 0, 0, 1.7, 1.5, 1.7), -y), P.ice], [-1.8, 0, -1.8, 1.8, 1.6, 1.8], .15, x, 4.5, z); for (let i = 0; i < 10; i++) { const a = i / 10 * 6.283; m.box(x + Math.cos(a) * 3.5, 3.85, z + Math.sin(a) * 3.5, .4, .35, .4, GLOW + [P.yellow, P.lime2, P.coral][i % 3]); } for (let i = 0; i < 3; i++) { const a = i * 2.094; m.box(x + Math.cos(a) * 2.2, 0, z + Math.sin(a) * 2.2, .25, 3.5, .25, P.grey2); round(x + Math.cos(a) * 2.2, z + Math.sin(a) * 2.2, .5); } }

  // ---- Arcade machines and signs.
  for (let i = 0; i < 6; i++) { const x = 32 + (i % 2) * 1.1, z = -29 + i * 1.7, col = [P.scarlet, P.blue1, P.violet1, P.green0, P.amber, P.ink][i]; m.box(32, 0, z, 1.1, 2.6, 1.3, col); m.box(32.58, 1.4, z, .06, .8, 1, GLOW + [P.sky, P.lime2, P.pink1, P.yellow, P.ice, P.coral][i]); m.box(32.7, 1, z, .6, .2, 1.2, P.ink); m.box(32.58, 2.25, z, .08, .3, 1.2, P.white); if (!i) block(32.2, -24.7, 1.9, 11); }
  for (const [x, z, col, lines] of [[14, 10.6, P.violet1, P.lime], [21.4, 12, P.teal1, P.ice], [-13, 19.4, P.green0, P.sand], [21, -9, P.ink, P.amber], [-20.6, -9, P.violet1, P.pink2]]) { m.box(x, 0, z, .12, 1.4, .12, P.ink); m.box(x, 1.3, z, .16, 2.4, 1.8, col); for (let i = 0; i < 4; i++) m.box(x + .09, 3.2 - i * .5, z + (i % 2) * .15, .06, .22, 1.2 - (i % 2) * .4, lines); round(x, z, .6); }
  return m;
}

// ---- The pointer: the old mouse arrow, a cube to every pixel. X black, o white.
const ARROW = ['X', 'XX', 'XoX', 'XooX', 'XoooX', 'XooooX', 'XoooooX', 'XooooooX', 'XoooooooX', 'XooooooooX', 'XoooooXXXXX', 'XooXooX', 'XoXXooX', 'XX  XooX', 'X   XooX', '     XooX', '     XooX', '      XX'];
const ARROW_W = 11, ARROW_H = ARROW.length;
/** Its tip is at 0; it stands on it, its face towards +z. One cube is 1. */
function buildArrow() {
  const m = new Mesh3(), at = (i, j) => (ARROW[j] || '')[i], full = (i, j) => at(i, j) === 'X' || at(i, j) === 'o';
  for (let j = 0; j < ARROW_H; j++) for (let i = 0; i < ARROW_W; i++) if (full(i, j)) boxFaces(i + .5, j + .5, 0, 1, 1, 2, (a, n) => { m.pos.push(...a); m.nor.push(...n); m.col.push(at(i, j) === 'o' ? GLOW + P.white : P.black); }, n => full(i + n[0], j + n[1]) && !n[2]);
  return m;
}
/** The hourglass it turns into after a wrong click. */
function buildHourglass() {
  const m = new Mesh3();
  m.box(0, 0, 0, 9, 1, 9, P.black); m.box(0, 1, 0, 8, .7, 8, GLOW + P.white); m.box(0, 15, 0, 9, 1, 9, P.black); m.box(0, 14.3, 0, 8, .7, 8, GLOW + P.white);
  m.sculpt((x, y, z) => { const r = .6 + Math.abs(y - 8) * .5, d = Math.hypot(x, z) - r; return [Math.max(d, Math.abs(y - 8) - 6.2), y < 4.6 || (y > 8 && y < 11) ? P.amber : P.ice]; }, [-4.5, 1.7, -4.5, 4.5, 14.3, 4.5], .5);
  for (const [x, z] of [[-3.7, -3.7], [3.7, -3.7], [-3.7, 3.7], [3.7, 3.7]]) m.box(x, 1, z, .5, 14, .5, P.black);
  return m;
}
function buildTicket() { const m = new Mesh3(); m.box(0, -.22, 0, .8, .44, .08, GLOW + P.yellow); m.box(0, -.12, 0, .5, .24, .1, GLOW + P.butter); m.box(.4, -.08, 0, .1, .16, .12, GLOW + P.orange); m.box(-.4, -.08, 0, .1, .16, .12, GLOW + P.orange); return m; }
