// The gods: soft bodies grown from blended shapes, then rigged so they can move their galaxy by hand.
(function (out) {
const V = (x, y, z) => new THREE.Vector3(x, y, z), clamp = (v, a, b) => v < a ? a : v > b ? b : v;

// --- shapes: round cones and eggs, blended into each other ---
const cone = (a, b, r1, r2, bone, k) => ({ a, b, r1, r2, bone, k: k == null ? .12 : k });
const egg = (c, r, bone, k, cut) => ({ c, r, bone, k: k == null ? .1 : k, cut });
function dist(p, x, y, z) {
  if (p.c) {
    const a = (x - p.c[0]) / p.r[0], b = (y - p.c[1]) / p.r[1], c = (z - p.c[2]) / p.r[2], l = Math.sqrt(a * a + b * b + c * c);
    const u = a / p.r[0], v = b / p.r[1], w = c / p.r[2], m = Math.sqrt(u * u + v * v + w * w);
    return m < 1e-5 ? -Math.min(...p.r) : l * (l - 1) / m;
  }
  const bx = p.b[0] - p.a[0], by = p.b[1] - p.a[1], bz = p.b[2] - p.a[2], px = x - p.a[0], py = y - p.a[1], pz = z - p.a[2];
  const h = clamp((px * bx + py * by + pz * bz) / (bx * bx + by * by + bz * bz + 1e-9), 0, 1), dx = px - bx * h, dy = py - by * h, dz = pz - bz * h;
  return Math.sqrt(dx * dx + dy * dy + dz * dz) - (p.r1 + (p.r2 - p.r1) * h);
}
function field(ps, x, y, z) {
  let d = 9;
  for (const p of ps) {
    const e = dist(p, x, y, z), k = p.k;
    if (p.cut) { const h = Math.max(k - Math.abs(-e - d), 0) / k; d = Math.max(d, -e) + h * h * k * .25; }
    else { const h = Math.max(k - Math.abs(e - d), 0) / k; d = Math.min(d, e) - h * h * k * .25; }
  }
  return d;
}
function grow(ps, cell) {
  const lo = [9, 9, 9], hi = [-9, -9, -9];
  for (const p of ps) if (!p.cut) for (const [c, r] of p.c ? [[p.c, p.r]] : [[p.a, [p.r1, p.r1, p.r1]], [p.b, [p.r2, p.r2, p.r2]]]) for (let i = 0; i < 3; i++) { lo[i] = Math.min(lo[i], c[i] - r[i] - .12); hi[i] = Math.max(hi[i], c[i] + r[i] + .12); }
  const B = 4, n = lo.map((l, i) => Math.ceil((hi[i] - l) / cell / B) * B + 1), [nx, ny, nz] = n, F = new Float32Array(nx * ny * nz).fill(1), at = (i, j, k) => i + nx * (j + ny * k);
  const half = cell * B / 2, far = half * 1.9 + .1;
  for (let k = 0; k < nz - 1; k += B) for (let j = 0; j < ny - 1; j += B) for (let i = 0; i < nx - 1; i += B) {
    const d = field(ps, lo[0] + i * cell + half, lo[1] + j * cell + half, lo[2] + k * cell + half);
    for (let c = 0; c <= B; c++) for (let b = 0; b <= B; b++) for (let a = 0; a <= B; a++) {
      const q = at(i + a, j + b, k + c);
      if (Math.abs(d) > far) { if (F[q] === 1) F[q] = d; } else F[q] = field(ps, lo[0] + (i + a) * cell, lo[1] + (j + b) * cell, lo[2] + (k + c) * cell);
    }
  }
  const id = new Int32Array(F.length).fill(-1), P = [], I = [];
  for (let k = 0; k < nz - 1; k++) for (let j = 0; j < ny - 1; j++) for (let i = 0; i < nx - 1; i++) {
    let m = 0, sx = 0, sy = 0, sz = 0, c = 0; const v = [];
    for (let q = 0; q < 8; q++) { const f = F[at(i + (q & 1), j + (q >> 1 & 1), k + (q >> 2))]; v.push(f); if (f < 0) m |= 1 << q; }
    if (!m || m === 255) continue;
    for (let q = 0; q < 8; q++) for (const b of [1, 2, 4]) if (!(q & b)) { const w = q | b; if ((v[q] < 0) !== (v[w] < 0)) { const t = v[q] / (v[q] - v[w]); sx += (q & 1) + (b === 1 ? t : 0); sy += (q >> 1 & 1) + (b === 2 ? t : 0); sz += (q >> 2) + (b === 4 ? t : 0); c++; } }
    id[at(i, j, k)] = P.length / 3; P.push(lo[0] + (i + sx / c) * cell, lo[1] + (j + sy / c) * cell, lo[2] + (k + sz / c) * cell);
  }
  const st = [1, nx, nx * ny];
  for (let k = 1; k < nz - 1; k++) for (let j = 1; j < ny - 1; j++) for (let i = 1; i < nx - 1; i++) {
    const q = at(i, j, k), f = F[q] < 0;
    for (let a = 0; a < 3; a++) if (f !== (F[q + st[a]] < 0)) {
      const u = st[(a + 1) % 3], w = st[(a + 2) % 3], A = id[q], b = id[q - u], c = id[q - u - w], d = id[q - w];
      if (f) I.push(A, b, c, A, c, d); else I.push(A, c, b, A, d, c);
    }
  }
  const cnt = P.length / 3, nor = new Float32Array(P.length), ao = new Float32Array(cnt), e = .004;
  const bones = [...new Set(ps.filter(p => !p.cut).map(p => p.bone))], si = new Uint16Array(cnt * 4), sw = new Float32Array(cnt * 4);
  for (let i = 0; i < cnt; i++) {
    let x = P[i * 3], y = P[i * 3 + 1], z = P[i * 3 + 2], gx, gy, gz, l;
    for (let s = 0; s < 2; s++) {
      const d = field(ps, x, y, z); gx = field(ps, x + e, y, z) - field(ps, x - e, y, z); gy = field(ps, x, y + e, z) - field(ps, x, y - e, z); gz = field(ps, x, y, z + e) - field(ps, x, y, z - e);
      l = Math.hypot(gx, gy, gz) + 1e-9; gx /= l; gy /= l; gz /= l; if (!s) { const m = clamp(d, -cell, cell); x -= gx * m; y -= gy * m; z -= gz * m; }
    }
    P[i * 3] = x; P[i * 3 + 1] = y; P[i * 3 + 2] = z; nor[i * 3] = gx; nor[i * 3 + 1] = gy; nor[i * 3 + 2] = gz;
    ao[i] = clamp(field(ps, x + gx * .22, y + gy * .22, z + gz * .22) / .22, 0, 1);
    const w = bones.map(b => { let d = 9; for (const p of ps) if (p.bone === b && !p.cut) d = Math.min(d, dist(p, x, y, z)); return [b, d]; }).sort((a, b) => a[1] - b[1]).slice(0, 4);
    const m0 = w[0][1]; let sum = 0; w.forEach(q => sum += q[2] = Math.exp(-(q[1] - m0) * 16));
    w.forEach((q, j) => { si[i * 4 + j] = q[0]; sw[i * 4 + j] = q[2] / sum; });
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.BufferAttribute(nor, 3)); g.setAttribute('ao', new THREE.BufferAttribute(ao, 1));
  g.setAttribute('skinIndex', new THREE.BufferAttribute(si, 4)); g.setAttribute('skinWeight', new THREE.BufferAttribute(sw, 4)); g.setIndex(I);
  return g;
}

// --- skeleton ---
const HIPS = 0, WAIST = 1, CHEST = 2, HEAD = 3, UL = 4, FL = 5, HL = 6, GL = 7, UR = 8, FR = 9, HR = 10, GR = 11;
function joints(b) {
  const s = b.arm, y = b.chest;
  const J = [[0, .35, 0], [0, .85, 0], [0, y - .45, 0], [0, y + .22, 0]];
  for (const m of [1, -1]) J.push([m * b.shoulder, y, 0], [m * (b.shoulder + .88 * s), y, 0], [m * (b.shoulder + 1.72 * s), y, 0], [m * (b.shoulder + 1.72 * s + .27 * b.hand), y, 0]);
  return J;
}
const UP = [-1, 0, 1, 2, 2, 4, 5, 6, 2, 8, 9, 10];

function torso(b, J) {
  const w = b.shoulder, y = b.chest, f = b.fat, S = [];
  S.push(egg([0, .36, -.02], [.44 * f + .06, .34, .36 * f + .02], HIPS), egg([0, .82, 0], [.35 * f * b.waist, .42, .27 * f], WAIST, .2), cone([-w * .5, y - .42, 0], [w * .5, y - .42, 0], .33 * f, .33 * f, CHEST, .24), cone([-w * .72, y - .06, -.03], [w * .72, y - .06, -.03], .2 * f, .2 * f, CHEST, .2));
  for (const m of [1, -1]) S.push(egg([m * w * .42, y - .27, .2 * f], [.27, .2 * b.pec + .02, .15 * b.pec + .02], CHEST, .08), cone([m * w * .75, y - .05, -.02], [m * .1, y + .24, -.03], .1, .1, CHEST, .16), egg([m * w * .55, y - .5, -.17], [.22, .4, .14], CHEST, .16));
  if (b.pec > .7) for (let i = 0; i < 3; i++) for (const m of [1, -1]) S.push(egg([m * .1, .98 - i * .17, .235 * f - i * .008], [.095, .085, .055], WAIST, .05));
  S.push(cone([0, y, -.02], [0, y + .3, .02], .155 * b.neck, .145 * b.neck, HEAD, .14));
  return S;
}
function arm(b, J, m) {
  const o = m > 0 ? 4 : 8, l = b.limb, S = [], a = J[o], e = J[o + 1], w = J[o + 2], h = b.hand;
  const mid = (p, q, t, dy, dz) => [p[0] + (q[0] - p[0]) * t, p[1] + (dy || 0), p[2] + (dz || 0)];
  S.push(egg([a[0] - m * .02, a[1] + .01, 0], [.235 * l, .225 * l, .225 * l], o, .16), cone(a, e, .165 * l, .118 * l, o, .1), egg(mid(a, e, .5, .05, .03), [.27, .135 * l, .14 * l], o, .08), egg(mid(a, e, .55, -.05, -.03), [.27, .12 * l, .13 * l], o, .08));
  S.push(cone(e, w, .12 * l, .078 * l, o + 1, .09), egg(mid(e, w, .3, .02, .02), [.24, .125 * l, .135 * l], o + 1, .08));
  const x = t => w[0] + m * t * h, y = w[1];
  S.push(egg([x(.17), y, .01], [.17 * h, .062 * h, .135 * h], o + 2, .07)); // palm, facing down
  for (let i = 0; i < 4; i++) { const z = (.105 - i * .07) * h, L = [.2, .24, .22, .16][i] * h, s = (1.5 - i) * .035 * h; S.push(cone([x(.28), y, z], [x(.28) + m * L * .5, y + .012, z + s * .6], .036 * h, .033 * h, o + 3, .025), cone([x(.28) + m * L * .5, y + .012, z + s * .6], [x(.28) + m * L, y - .01, z + s], .033 * h, .024 * h, o + 3, .012)); }
  S.push(cone([x(.09), y - .01, .1 * h], [x(.2), y - .02, .23 * h], .045 * h, .038 * h, o + 2, .04), cone([x(.2), y - .02, .23 * h], [x(.32), y - .02, .27 * h], .037 * h, .026 * h, o + 2, .012));
  return S;
}
// crossed legs, one shin in front of the other, bare feet sticking out under the knees
function legs(b, puff) {
  const S = [], l = b.limb * puff, L = b.leg;
  for (const m of [1, -1]) {
    const hip = [m * .24, .3, .06], knee = [m * 1.2 * L, .2, .62 * L], fz = m > 0 ? 1.02 * L : .74 * L, ank = [-m * .42 * L, .06, fz];
    S.push(cone(hip, knee, .27 * l, .185 * l, HIPS, .14), egg([knee[0], knee[1] + .02, knee[2]], [.2 * l, .185 * l, .2 * l], HIPS, .08), cone(knee, ank, .175 * l, .1 * l, HIPS, .07), egg([m * .62 * L, .12, (knee[2] + fz) / 2 - .02], [.3, .16 * l, .16 * l], HIPS, .08));
  }
  return S;
}
function feet(b) {
  const S = [], L = b.leg, h = b.hand;
  for (const m of [1, -1]) {
    const fz = m > 0 ? 1.02 * L : .74 * L, x = -m * .42 * L, d = -m;
    S.push(egg([x + d * .02, .05, fz], [.12 * h, .1 * h, .11 * h], HIPS, .05), cone([x + d * .04, .03, fz + .02], [x + d * .36 * h, .02, fz + .1], .085 * h, .075 * h, HIPS, .06));
    for (let i = 0; i < 5; i++) S.push(egg([x + d * (.46 - Math.abs(i - .6) * .022) * h, .075 * h - i * .032 * h, fz + .13 + i * .006], [.05 * h, (i ? .024 : .036) * h, (i ? .026 : .038) * h], HIPS, .022));
  }
  return S;
}
function head(b) {
  const y = b.chest + .22, s = b.head, S = [], p = (x, u, z) => [x * s, y + .5 * s * b.lift + u * s, z * s + .04];
  const e = (x, u, z, r, k, cut) => S.push(egg(p(x, u, z), r.map(q => q * s), HEAD, k * s, cut));
  if (b.baby) {
    e(0, .1, 0, [.42, .4, .4], .1); e(0, -.1, .08, [.37, .27, .31], .14);
    for (const m of [1, -1]) { e(m * .2, -.13, .27, [.13, .11, .1], .08); e(m * .43, -.03, -.02, [.06, .1, .07], .03); }
    e(0, -.045, .4, [.045, .035, .04], .03); e(0, -.19, .385, [.08, .028, .04], .02); e(0, -.15, .43, [.1, .02, .05], .02, true);
    return S;
  }
  e(0, .12, -.03, [.3, .33, .35], .1); e(0, -.1, .09, [.225, .27, .22], .13); e(0, -.31, .2, [.095, .07, .075], .09); // skull, face, chin
  for (const m of [1, -1]) {
    e(m * .155, -.05, .235, [.075, .055, .06], .06); e(m * .2, -.23, .07, [.06, .09, .12], .08); e(m * .11, .085, .285, [.1, .028, .05], .045); // cheek, jaw, brow
    e(m * .108, .02, .335, [.066, .042, .05], .05, true); e(m * .108, .018, .268, [.056, .04, .05], .012); // socket, lids
    e(m * .3, -.02, -.02, [.035, .09, .06], .03);
  }
  S.push(cone(p(0, .06, .31), p(0, -.07, .375), .028 * s, .04 * s, HEAD, .04 * s)); e(.032, -.085, .345, [.027, .023, .03], .02); e(-.032, -.085, .345, [.027, .023, .03], .02);
  e(0, -.163, .305, [.075, .019, .035], .02); e(0, -.198, .3, [.062, .022, .036], .02); e(0, -.18, .345, [.09, .006, .04], .012, true);
  return S;
}
const at = (b, x, u, z) => [x * b.head, b.chest + .22 + .5 * b.head * b.lift + u * b.head, z * b.head + .04];

const BROAD = { shoulder: .62, chest: 1.72, arm: 1, limb: 1.12, leg: 1, hand: 1.22, fat: 1, waist: 1, pec: 1, neck: 1.08, head: 1, lift: 1 };
const SLIM = { shoulder: .5, chest: 1.68, arm: .98, limb: .84, leg: .98, hand: 1.08, fat: .84, waist: .84, pec: .62, neck: .8, head: .95, lift: 1.04 };
const TOY = { shoulder: .42, chest: 1.2, arm: .62, limb: 1.15, leg: .72, hand: 1.0, fat: 1.12, waist: 1.15, pec: .2, neck: .8, head: 1.75, lift: .92, baby: true };

// hair and head-dresses are shapes too
const HAIR = {
  flame(b) { const S = [], c = at(b, 0, .2, -.1); S.push(egg(c, [.335 * b.head, .32 * b.head, .35 * b.head], HEAD, .1)); for (let i = 0; i < 11; i++) { const a = (i - 5) / 5, x = a * .3, o = at(b, x * .8, .36 - a * a * .2, -.08), t = at(b, x * 2.0, .92 - a * a * .62 + (i % 2) * .16, -.42 - (i % 3) * .12); S.push(cone(o, t, .14 * b.head, .012, HEAD, .08)); } return S; },
  long(b) { const S = [], c = at(b, 0, .19, -.09); S.push(egg(c, [.335 * b.head, .33 * b.head, .345 * b.head], HEAD, .1)); for (const m of [1, -1]) { let p = at(b, m * .28, .1, -.08); for (let i = 0; i < 4; i++) { const q = [p[0] + m * [.06, .1, .06, -.02][i], p[1] - .3, p[2] - [.02, .05, .08, .1][i]]; S.push(cone(p, q, [.15, .16, .14, .1][i], [.16, .14, .1, .02][i], i < 1 ? HEAD : CHEST, .08)); p = q; } } S.push(cone(at(b, 0, .1, -.25), [0, b.chest - .55, -.42], .25, .09, CHEST, .12)); return S; },
  bun(b) { const S = [], c = at(b, 0, .2, -.09); S.push(egg(c, [.33 * b.head, .31 * b.head, .345 * b.head], HEAD, .1), egg(at(b, 0, .6, -.16), [.16, .15, .16], HEAD, .05), cone(at(b, 0, .42, -.14), at(b, 0, .5, -.15), .1, .09, HEAD, .05)); return S; },
  cloud(b) { const S = []; for (let i = 0; i < 26; i++) { const a = i * 2.4, u = i / 25, h = .56 - u * .5, r = Math.sqrt(1 - (1 - u * .95) ** 2) * .4; const z = Math.sin(a) * r - .1 - u * .07; if (z > .13 && h < .42) continue; S.push(egg(at(b, Math.cos(a) * r * 1.05, h, z), [.15 * b.head, .15 * b.head, .15 * b.head], HEAD, .035)); } return S; },
  drip(b) { const S = [egg(at(b, 0, .22, -.07), [.45 * b.head, .36 * b.head, .42 * b.head], HEAD, .1)]; for (let i = 0; i < 9; i++) { const a = -2.6 + i * .52 + .52, x = Math.sin(a) * .4, z = -Math.cos(a) * .36 - .06; if (z > .2) continue; S.push(cone(at(b, x, .2, z), at(b, x * 1.12, -.14 - (i % 2) * .16, z), .13 * b.head, .075 * b.head, HEAD, .05)); } S.push(cone(at(b, 0, .5, 0), at(b, .1, .82, -.05), .1 * b.head, .03 * b.head, HEAD, .1), cone(at(b, .1, .82, -.05), at(b, .24, .84, -.05), .045 * b.head, .03 * b.head, HEAD, .05)); return S; },
};

class God {
  // spec: { build, hair, puff, skin, cloth, hairM, wear(god, mats) }, mat(kind) gives a material
  constructor(spec, mat, sash) {
    const b = this.b = Object.assign({}, spec.build), J = this.J = joints(b), root = this.root = new THREE.Group();
    this.bones = J.map(() => new THREE.Bone());
    J.forEach((p, i) => { const u = UP[i]; if (u < 0) { this.bones[i].position.set(...p); root.add(this.bones[i]); } else { this.bones[i].position.set(p[0] - J[u][0], p[1] - J[u][1], p[2] - J[u][2]); this.bones[u].add(this.bones[i]); } });
    this.rest = this.bones.map(q => q.position.clone());
    root.updateMatrixWorld(true); this.skel = new THREE.Skeleton(this.bones);
    const skin = (geo, m, extra) => { for (const q of [m].concat(extra || [])) { const k = new THREE.SkinnedMesh(geo, q); k.frustumCulled = false; k.bind(this.skel, root.matrixWorld); root.add(k); } };
    const add = (S, kind, cell) => { const m = mat(kind); skin(grow(S, cell), m, m.userData.ink); };
    add(torso(b, J), spec.torso || 'skin', .05); add(arm(b, J, 1).concat(), 'skin', .036); add(arm(b, J, -1), 'skin', .036);
    add(legs(b, spec.puff), 'cloth', .05); add(feet(b), 'skin', .034); add(head(b), 'skin', b.baby ? .036 : .021);
    if (spec.hair) add(HAIR[spec.hair](b), 'hair', .05);
    if (spec.more) for (const [S, kind, cell] of spec.more(b, J)) add(S, kind, cell || .05);
    this.face(mat, spec);
    if (spec.wear) spec.wear(this, mat);
    this.sash = sash ? new Sash(this, mat('sash')) : null;
    this.lean = V(0, 0, 0); this.L = V(1, 1, 1); this.R = V(-1, 1, 1); this.open = 1; this.nod = 0; this.seed = Math.random() * 9;
  }
  put(bone, geo, m, x, y, z, o) { geo.setAttribute('ao', new THREE.BufferAttribute(new Float32Array(geo.attributes.position.count).fill(1), 1)); for (const q of [m].concat(m.userData.ink || [])) { const k = new THREE.Mesh(geo, q); k.position.set(x, y, z); if (o) o(k); k.frustumCulled = false; this.bones[bone].add(k); } }
  onHead(x, u, z) { const p = at(this.b, x, u, z), j = this.J[HEAD]; return [p[0] - j[0], p[1] - j[1], p[2] - j[2]]; }
  face(mat, spec) {
    const s = this.b.head;
    if (this.b.baby) for (const m of [1, -1]) {
      this.put(HEAD, new THREE.SphereGeometry(.085 * s, 20, 16), mat('eye'), ...this.onHead(m * .165, .03, .345), k => k.scale.set(.85, 1.25, .5));
      this.put(HEAD, new THREE.SphereGeometry(.026 * s, 10, 8), mat('glint'), ...this.onHead(m * .165 + .028, .075, .39));
      this.put(HEAD, new THREE.SphereGeometry(.06 * s, 14, 10), mat('blush'), ...this.onHead(m * .27, -.1, .325), k => k.scale.set(1, .65, .3));
    } else for (const m of [1, -1]) this.put(HEAD, new THREE.SphereGeometry(.05 * s, 14, 10), mat('eye'), ...this.onHead(m * .108, .014, .283), k => k.scale.set(1.05, .42, .8));
  }
  // two-bone reach: puts the wrist of side m at p (in the god's own space)
  reach(o, m, p, twist) {
    const B = this.bones, l1 = .88 * this.b.arm, l2 = .84 * this.b.arm;
    B[CHEST].updateWorldMatrix(true, false); this.inv = this.inv || new THREE.Matrix4();
    this.inv.copy(this.root.matrixWorld).invert().multiply(B[CHEST].matrixWorld).invert();
    const t = p.clone().applyMatrix4(this.inv).sub(this.rest[o]), d = clamp(t.length(), .35, (l1 + l2) * .985); t.setLength(d);
    const pole = V(m * .55, -1, -.45).normalize(), dir = t.clone().normalize(), side = pole.sub(dir.clone().multiplyScalar(pole.dot(dir))).normalize();
    const ca = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), el = dir.clone().multiplyScalar(ca * l1).addScaledVector(side, Math.sqrt(Math.max(0, 1 - ca * ca)) * l1);
    const q1 = this.aim(m, el.clone().normalize(), side), fw = t.clone().sub(el).normalize(), q2 = this.aim(m, fw, side);
    B[o].quaternion.copy(q1); B[o + 1].quaternion.copy(q1.clone().invert().multiply(q2));
    B[o + 2].quaternion.setFromEuler(new THREE.Euler(twist[0] * 1, twist[1] * m, twist[2] * m));
  }
  aim(m, x, down) { // turns the arm's own axis (±x) onto x, with its underside towards "down"
    const X = x.clone().multiplyScalar(m), Y = down.clone().negate(); Y.sub(X.clone().multiplyScalar(Y.dot(X))).normalize();
    return new THREE.Quaternion().setFromRotationMatrix(new THREE.Matrix4().makeBasis(X, Y, new THREE.Vector3().crossVectors(X, Y)));
  }
  // s: { push:{x,z} in the god's own space, wind 0..1, threw 0..1, aim:{x,z}, cast 0..1, t, dt }
  pose(s) {
    const e = 1 - Math.exp(-s.dt * 9), e2 = 1 - Math.exp(-s.dt * 5), b = this.b, A = 1.7 * b.arm, y = b.chest, B = this.bones, br = Math.sin(s.t * 1.7 + this.seed);
    const pl = Math.min(1, Math.hypot(s.push.x, s.push.z)), px = s.push.x, pz = s.push.z;
    this.lean.lerp(V(px * .3 + (s.wind ? -s.aim.x * .18 * s.wind : 0) + s.aim.x * s.threw * .4, 0, pz * .34 + (s.wind ? -s.aim.z * .16 * s.wind : 0) + s.aim.z * s.threw * .4), e2);
    // at rest the palms float above the knees, as if resting on the galaxy
    const L = V(b.shoulder + .42 * A, y - .62 * b.arm + br * .05, .5 * A), R = V(-b.shoulder - .42 * A, y - .62 * b.arm - br * .05, .5 * A); let open = 1, tl = [0, 0, .15], tr = [0, 0, .15];
    if (pl > .05) { // both hands shove the galaxy that way
      const c = Math.sin(s.t * 5) * .06, P = V(px, 0, pz).multiplyScalar(A * .86), w = .3 + .25 * (1 - Math.abs(px));
      L.lerp(V(P.x + w * b.arm, y - .3 + c + (px > 0 ? 0 : .12), P.z + .42), pl); R.lerp(V(P.x - w * b.arm, y - .3 - c + (px < 0 ? 0 : .12), P.z + .42), pl); tl = tr = [0, 0, .15 + .95 * pl];
    }
    const right = s.aim.x <= 0; // the hand on that side throws
    if (s.wind > 0) { const w = Math.min(1, s.wind * 2.5), T = V(-s.aim.x * .75 * A, y + .75 * b.arm + Math.sin(s.t * 14) * .03 * s.wind, -s.aim.z * .6 * A - .1); (right ? R : L).lerp(T, w); (right ? L : R).lerp(V(s.aim.x * A * .85, y - .1, s.aim.z * A * .8 + .2), w * .8); open = 1 - w * .85; }
    if (s.threw > 0) { (right ? R : L).lerp(V(s.aim.x * A * 1.05, y + .06, s.aim.z * A * 1.05), Math.min(1, s.threw * 1.6)); }
    if (s.cast > 0) { const w = Math.min(1, s.cast * 1.8); L.lerp(V(b.shoulder + .5 * A, y + .98 * b.arm, .15), w); R.lerp(V(-b.shoulder - .5 * A, y + .98 * b.arm, .15), w); }
    if (s.dead) { L.lerp(V(b.shoulder + .7 * A, y + .2, -.3), s.dead); R.lerp(V(-b.shoulder - .7 * A, y + .2, -.3), s.dead); }
    const fast = s.threw > .5 ? 1 - Math.exp(-s.dt * 26) : e; this.L.lerp(L, fast); this.R.lerp(R, fast); this.open += (open - this.open) * (open > this.open ? 1 - Math.exp(-s.dt * 24) : e);
    const l = this.lean; B[HIPS].rotation.set(l.z * .4, 0, -l.x * .4); B[WAIST].rotation.set(l.z * .6, l.x * .25, -l.x * .6); B[CHEST].rotation.set(l.z * .5 + br * .015, l.x * .3, -l.x * .5);
    B[HEAD].rotation.set(-l.z * .9 + (s.cast > 0 ? -.35 * Math.min(1, s.cast * 2) : .08) + (s.dead || 0) * -.4, s.look || 0, l.x * .8);
    this.root.updateMatrixWorld(true);
    this.reach(UL, 1, this.L, tl); this.reach(UR, -1, this.R, tr);
    const f = (1 - this.open) * 1.9; B[GL].rotation.set(0, 0, -f + .05); B[GR].rotation.set(0, 0, f - .05);
    this.root.updateMatrixWorld(true); if (this.sash) this.sash.update(s);
  }
  drop() { this.root.traverse(o => o.geometry && o.geometry.dispose()); this.skel.dispose(); }
}

// The sash that floats around them: hangs from both forearms, arches over behind the head, ends drift.
class Sash {
  constructor(god, m) {
    this.n = 160; this.god = god; const g = this.geo = new THREE.BufferGeometry(), I = [], uv = [];
    this.p = new Float32Array(this.n * 6); g.setAttribute('position', new THREE.BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(this.n * 6), 3)); g.setAttribute('ao', new THREE.BufferAttribute(new Float32Array(this.n * 2).fill(1), 1));
    for (let i = 0; i < this.n; i++) uv.push(i / this.n, 0, i / this.n, 1);
    for (let i = 0; i < this.n - 1; i++) { const a = i * 2; I.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); }
    g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(I); this.drag = V(0, 0, 0);
    this.mesh = new THREE.Mesh(g, m); this.mesh.frustumCulled = false; god.root.add(this.mesh);
  }
  update(s) {
    const G = this.god, inv = G.root.matrixWorld.clone().invert(), b = G.b, k = b.arm, el = o => V(0, 0, 0).setFromMatrixPosition(G.bones[o].matrixWorld).applyMatrix4(inv);
    this.drag.lerp(V(-s.push.x, 0, -s.push.z), 1 - Math.exp(-s.dt * 3)); const d = this.drag, t = s.t, w = (a, f) => Math.sin(t * f + a) * .16 * k;
    const l = el(FL), r = el(FR), top = b.chest + (b.baby ? 2.0 : 1.75);
    const P = [V(l.x + .9 * k + d.x * 1.6 + w(1, 1.1), .1 + w(2, 1.4), l.z - 1.3 * k + d.z * 1.3), V(l.x + .75 * k + d.x * .9, l.y - .9 * k + w(3, 1.7), l.z - .5 * k + d.z * .8), V(l.x + .2 * k, l.y - .35 * k, l.z + .1), V(l.x + .16 * k, l.y + .16 * k, l.z - .05),
      V(b.shoulder + 1.15 * k + d.x * .4 + w(4, 1.3), (l.y + top) / 2 + .1, -.55 + d.z * .3), V(.75 * k + d.x * .7, top + w(5, .9), -.85 + d.z * .6), V(-.75 * k + d.x * .7, top + w(6, 1), -.85 + d.z * .6), V(-b.shoulder - 1.15 * k + d.x * .4 + w(7, 1.2), (r.y + top) / 2 + .1, -.55 + d.z * .3),
      V(r.x - .16 * k, r.y + .16 * k, r.z - .05), V(r.x - .2 * k, r.y - .35 * k, r.z + .1), V(r.x - .75 * k + d.x * .9, r.y - .9 * k + w(8, 1.6), r.z - .5 * k + d.z * .8), V(r.x - .9 * k + d.x * 1.6 + w(9, 1.2), .1 + w(10, 1.3), r.z - 1.3 * k + d.z * 1.3)];
    const c = new THREE.CatmullRomCurve3(P, false, 'centripetal'), q = V(0, 0, 0), T = V(0, 0, 0), S = V(0, 0, 0), n = this.geo.attributes.normal.array;
    for (let i = 0; i < this.n; i++) {
      const u = i / (this.n - 1); c.getPoint(u, q); c.getTangent(u, T); S.set(Math.sin(u * 9 + t) * .5, Math.cos(u * 11 - t * 1.2) * .5, 1).cross(T).cross(T).normalize();
      const h = .15 * k * (b.baby ? 1.3 : 1) * Math.min(1, Math.min(u, 1 - u) * 9 + .06); T.cross(S);
      for (let e = 0; e < 2; e++) { const a = (i * 2 + e) * 3, f = e ? h : -h; this.p[a] = q.x + S.x * f; this.p[a + 1] = q.y + S.y * f; this.p[a + 2] = q.z + S.z * f; n[a] = T.x; n[a + 1] = T.y; n[a + 2] = T.z; }
    }
    this.geo.attributes.position.needsUpdate = this.geo.attributes.normal.needsUpdate = true;
  }
}
out.Gods = { God, BROAD, SLIM, TOY, cone, egg, at, grow, B: { HIPS, WAIST, CHEST, HEAD, UL, FL, HL, GL, UR, FR, HR, GR } };
})(window);
