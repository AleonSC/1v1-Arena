'use strict';
/* The fighters as you see them: people in fighting clothes, skinned over the skeleton the rules move. Nothing here decides anything.
   Limbs and trunk are `Tube`s: rings of points round a path, bent smoothly at the joints and moved every frame. */
(function (root) {
const { Rules, Body, Beyond, V, clamp, lerp, SHOULDER, ELBOW, WRIST, HIP, KNEE, ANKLE } = Sword3D, T = THREE;
const { add, sub, mul, mad, dot, cross, len, unit, mix, off } = V, smooth = t => t * t * (3 - 2 * t);

// --- Materials -------------------------------------------------------------------------------------------------------
const ramp = new T.DataTexture(new Uint8Array([118, 176, 226, 255].flatMap(v => [v, v, v, 255])), 4, 1); ramp.needsUpdate = true;
const toon = (color, more) => new T.MeshToonMaterial({ color, gradientMap: ramp, ...more }), flat = (color, more) => new T.MeshBasicMaterial({ color, ...more });
const INK = 0x1d130c, RED = 0x8e0a14;
const line = flat(INK, { side: T.BackSide }); line.onBeforeCompile = s => { s.vertexShader = s.vertexShader.replace('#include <begin_vertex>', 'vec3 transformed = position + normal * 0.0042;'); };
const ghost = flat(INK, { transparent: true, opacity: 0.17, depthWrite: false, depthTest: false, stencilWrite: true, stencilRef: 1, stencilFunc: T.NotEqualStencilFunc, stencilZPass: T.ReplaceStencilOp, side: T.DoubleSide });
const clear = flat(0, { colorWrite: false, depthWrite: false });
const Looks = [
  { skin: 0xe0a77c, hair: 0x2a1a12, cloth: '#2b2f3a', edge: '#c23a22', legs: 0x23252e, trim: 0xc23a22, leather: 0x5a3018, plate: 0x7c1f16, wood: '#7a4524', mark: '#e8dcc0' },
  { skin: 0xf0c39c, hair: 0x5b2c14, cloth: '#2c5fc4', edge: '#f4ead2', legs: 0xe9dfc8, trim: 0xf4ead2, leather: 0x3b2a22, plate: 0x1d3a80, wood: '#1f4bb0', mark: '#f4ead2' },
];
function canvas(w, h, draw) { const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h); const t = new T.CanvasTexture(c); t.colorSpace = T.SRGBColorSpace; t.anisotropy = 4; return t; }

// --- Tubes -----------------------------------------------------------------------------------------------------------
const col = c => new T.Color(c);
/** rings: [s along the path, half width sideways, half depth, colour, how far forward]. */
class Tube {
  constructor(rings, seg = 18, floor) {
    this.rings = rings.map(([s, x, z = x, c = 0xffffff, o = 0]) => ({ s, x, z, c: col(c), o })); this.seg = seg; this.floor = floor;
    // Spare rings at both ends, to close it wherever it's cut.
    const first = this.rings[0], last = this.rings[this.rings.length - 1], spare = r => ({ ...r, x: 0, z: 0 });
    this.rings = [spare(first), spare(first), spare(first), ...this.rings, spare(last), spare(last), spare(last)];
    const n = this.rings.length, w = seg + 1, idx = [], uv = [], s0 = first.s, s1 = last.s;
    for (let i = 0; i < n; i++) for (let j = 0; j < w; j++) { uv.push(j / seg, (this.rings[i].s - s0) / (s1 - s0)); if (i < n - 1 && j < seg) { const a = i * w + j; idx.push(a, a + 1, a + w, a + 1, a + w + 1, a + w); } }
    const g = this.geometry = new T.BufferGeometry(); g.setIndex(idx); g.setAttribute('uv', new T.Float32BufferAttribute(uv, 2));
    for (const k of ['position', 'normal', 'color']) g.setAttribute(k, new T.BufferAttribute(new Float32Array(n * w * 3), 3)); this.key = '';
  }
  /** at(s): the path there, as { x, side, front }. Only what lies between lo and hi is there, closed off with `cap`. */
  update(at, lo = -9, hi = 9, cap = RED) {
    const { rings: R, seg, geometry: g } = this, P = g.attributes.position, C = g.attributes.color, key = lo + '|' + hi, n = R.length, w = seg + 1;
    const size = s => { for (let i = 1; i < n; i++) if (R[i].s >= s && R[i].s > R[i - 1].s) { const k = (s - R[i - 1].s) / (R[i].s - R[i - 1].s), q = R[i - 1], r = R[i]; return { s, x: lerp(q.x, r.x, k), z: lerp(q.z, r.z, k), o: lerp(q.o, r.o, k), c: r.c }; } return R[n - 1]; };
    let rings = R; const red = col(cap);
    if (lo > -9 || hi < 9) {
      const under = lo > R[0].s ? size(lo) : null, over = hi < R[n - 1].s ? size(hi) : null; rings = R.slice();
      if (under) { let k = 0; while (k < n && R[k].s <= lo) k++; k = clamp(k, 3, n - 3); for (let i = 0; i < k; i++) rings[i] = { ...under, c: red, ...(i < k - 2 ? { x: 0, z: 0 } : {}) }; rings[k - 1] = under; }
      if (over) { let k = n - 1; while (k >= 0 && R[k].s >= hi) k--; k = clamp(k, 2, n - 4); for (let i = n - 1; i > k; i--) rings[i] = { ...over, c: red, ...(i > k + 2 ? { x: 0, z: 0 } : {}) }; rings[k + 1] = over; }
    }
    for (let i = 0; i < n; i++) {
      const r = rings[i], f = at(r.s);
      for (let j = 0; j < w; j++) { const t = j / seg * Math.PI * 2, a = Math.cos(t) * r.x; let b = Math.sin(t) * r.z + r.o; if (this.floor !== undefined) b = Math.max(b, this.floor);
        P.setXYZ(i * w + j, f.x[0] + f.side[0] * a + f.front[0] * b, f.x[1] + f.side[1] * a + f.front[1] * b, f.x[2] + f.side[2] * a + f.front[2] * b); }
    }
    if (this.key !== key) { this.key = key; for (let i = 0; i < n; i++) for (let j = 0; j < w; j++) C.setXYZ(i * w + j, rings[i].c.r, rings[i].c.g, rings[i].c.b); C.needsUpdate = true; }
    P.needsUpdate = true; g.computeVertexNormals();
    const N = g.attributes.normal; for (let i = 0; i < n; i++) { const a = i * w, b = a + seg, x = N.getX(a) + N.getX(b), y = N.getY(a) + N.getY(b), z = N.getZ(a) + N.getZ(b), l = Math.hypot(x, y, z) || 1; N.setXYZ(a, x / l, y / l, z / l); N.setXYZ(b, x / l, y / l, z / l); }
    return g;
  }
}
/** A tube that never bends: along y, with its front towards -z, as every part's own space has it. */
const still = (rings, seg, floor) => new Tube(rings, seg, floor).update(s => ({ x: [0, s, 0], side: [1, 0, 0], front: [0, 0, -1] }));
/** The path of an arm or a leg: 0 to 1 down the first bone, 1 to 2 down the second, rounded where they meet. */
function limbPath(f, a, j, c, n) {
  const A = f.p[a], J = f.p[j], C = f.p[c], s0 = f.parts[n].s, s1 = f.parts[n + 1].s, W = 0.2;
  return s => {
    let x, t, side;
    if (s <= 1 - W) { t = sub(J, A); x = mad(A, t, s); side = s0; } else if (s >= 1 + W) { t = sub(C, J); x = mad(J, t, s - 1); side = s1; }
    else { const k = (s - 1 + W) / (2 * W), p = mix(A, J, 1 - W), q = mix(J, C, W); x = add(add(mul(p, (1 - k) ** 2), mul(J, 2 * k * (1 - k))), mul(q, k * k)); t = add(mul(sub(J, p), 1 - k), mul(sub(q, J), k)); side = mix(s0, s1, k); }
    t = unit(t); side = unit(off(side, t), s0); return { x, side, front: cross(t, side) };
  };
}
function trunkPath(f) {
  const p = f.p, hips = mix(p[0], p[1], 0.5), nape = mix(p[2], p[3], 0.5), up = sub(nape, hips), u = unit(up), h = unit(sub(p[0], p[1])), r = unit(sub(p[2], p[3]));
  return s => { const side = unit(off(mix(h, r, smooth(clamp(s, 0, 1))), u)); return { x: mad(hips, up, s), side, front: cross(u, side) }; };
}
const Arm = L => [[-0.17, 0.02, 0.02, L.cloth], [-0.14, 0.042, 0.042, L.cloth], [-0.05, 0.06, 0.06, L.cloth], [0.1, 0.066, 0.064, L.cloth], [0.3, 0.061, 0.063, L.cloth], [0.5, 0.057, 0.062, L.cloth], [0.7, 0.06, 0.064, L.cloth], [0.71, 0.061, 0.066, L.edge], [0.78, 0.061, 0.066, L.edge], [0.785, 0.041, 0.043, L.skin],
  [0.9, 0.039, 0.041, L.skin], [1, 0.041, 0.04, L.skin], [1.1, 0.044, 0.043, L.skin], [1.24, 0.043, 0.042, L.skin], [1.25, 0.048, 0.047, L.leather], [1.29, 0.049, 0.048, L.leather], [1.3, 0.046, 0.045, L.plate], [1.55, 0.041, 0.039, L.plate], [1.76, 0.034, 0.032, L.plate], [1.77, 0.037, 0.035, L.leather], [1.82, 0.036, 0.034, L.leather], [1.83, 0.026, 0.024, L.skin], [1.95, 0.025, 0.022, L.skin], [2.06, 0.02, 0.02, L.skin]];
const Leg = L => [[-0.14, 0.04, 0.04, L.legs], [-0.08, 0.08, 0.08, L.legs], [0, 0.094, 0.094, L.legs], [0.2, 0.093, 0.095, L.legs], [0.45, 0.084, 0.087, L.legs], [0.7, 0.076, 0.079, L.legs], [0.9, 0.07, 0.072, L.legs], [1, 0.068, 0.07, L.legs], [1.1, 0.069, 0.068, L.legs], [1.25, 0.072, 0.072, L.legs], [1.36, 0.066, 0.068, L.legs], [1.37, 0.06, 0.063, L.leather], [1.42, 0.06, 0.063, L.leather], [1.425, 0.055, 0.059, L.plate], [1.6, 0.05, 0.053, L.plate], [1.76, 0.043, 0.045, L.plate], [1.77, 0.046, 0.048, L.leather], [1.95, 0.042, 0.046, L.leather], [2.1, 0.038, 0.042, L.leather]];
const Trunk = [[-0.24, 0.02, 0.02, 0x555555], [-0.25, 0.13, 0.095, 0x777777], [-0.33, 0.172, 0.135], [-0.32, 0.177, 0.14], [-0.15, 0.162, 0.125], [0.02, 0.147, 0.112], [0.12, 0.137, 0.105], [0.25, 0.135, 0.104], [0.4, 0.145, 0.11], [0.55, 0.16, 0.12, 0xffffff, 0.004], [0.7, 0.172, 0.124, 0xffffff, 0.006], [0.84, 0.174, 0.115], [0.94, 0.16, 0.1], [1.01, 0.12, 0.083], [1.06, 0.078, 0.07], [1.1, 0.064, 0.066], [1.12, 0.062, 0.064], [1.09, 0.052, 0.054]];
const Belt = c => [[0.02, 0.146, 0.111, c], [0.025, 0.155, 0.12, c], [0.09, 0.154, 0.12, c], [0.17, 0.149, 0.117, c], [0.175, 0.138, 0.107, c]];

/** The jacket: crossed over at the chest, with edging, a little weave and folds. */
const jacket = L => canvas(1024, 512, (g, w, h) => {
  g.fillStyle = L.cloth; g.fillRect(0, 0, w, h); const X = u => u * w, Y = s => h * (1 - (s + 0.24) / (1.09 + 0.24));
  g.globalAlpha = 0.13; for (let i = 0; i < 46; i++) { g.strokeStyle = i % 2 ? '#000' : '#fff'; g.lineWidth = 2 + i % 4 * 2; g.beginPath(); const x = i / 46 * w, d = Math.sin(i * 7) * 24; g.moveTo(x, h); g.quadraticCurveTo(x + d, h * 0.8, x + d * 0.3, h * 0.62); g.stroke(); }
  g.globalAlpha = 1; const skin = '#' + col(L.skin).getHexString(), band = (from, to, c, t) => { g.strokeStyle = c; g.lineWidth = t; g.lineCap = 'butt'; g.beginPath(); g.moveTo(...from); g.quadraticCurveTo((from[0] + to[0]) / 2 + (to[0] - from[0]) * 0.1, (from[1] + to[1]) / 2 - 12, ...to); g.stroke(); };
  g.fillStyle = skin; g.beginPath(); g.moveTo(X(0.13), 0); g.lineTo(X(0.37), 0); g.lineTo(X(0.325), Y(0.98)); g.lineTo(X(0.255), Y(0.62)); g.lineTo(X(0.175), Y(0.98)); g.fill();
  g.strokeStyle = '#0003'; g.lineWidth = 5; g.beginPath(); g.moveTo(X(0.25), Y(0.97)); g.lineTo(X(0.252), Y(0.7)); g.stroke();
  band([X(0.34), -10], [X(0.215), Y(0.45)], INKS, 36); band([X(0.34), -10], [X(0.215), Y(0.45)], L.edge, 28);
  band([X(0.16), -10], [X(0.36), Y(0.1)], INKS, 38); band([X(0.16), -10], [X(0.36), Y(0.1)], L.edge, 30);
  g.fillStyle = L.edge; g.fillRect(0, h - 4 - (h - Y(-0.2)), w, 10);
  g.fillStyle = L.mark; g.globalAlpha = 0.95; g.beginPath(); g.arc(X(0.75), Y(0.66), 40, 0, 7); g.fill(); g.fillStyle = L.cloth; g.beginPath(); g.arc(X(0.75), Y(0.66), 29, 0, 7); g.fill(); g.fillStyle = L.mark; g.fillRect(X(0.75) - 6, Y(0.66) - 40, 12, 80);
});
const INKS = '#1d130c';
const board = L => canvas(512, 512, (g, w) => {
  const c = w / 2; g.fillStyle = L.wood; g.fillRect(0, 0, w, w); for (let i = 0; i < 9; i++) { g.fillStyle = i % 2 ? '#0000' : '#00000022'; g.fillRect(i * w / 9, 0, w / 9, w); g.fillStyle = '#0006'; g.fillRect(i * w / 9, 0, 3, w); for (let k = 0; k < 5; k++) { g.fillStyle = '#00000018'; g.fillRect(i * w / 9 + 8 + k * 9, (k * 97 + i * 61) % 300, 2, 200); } }
  g.strokeStyle = L.mark; g.lineWidth = 20; g.beginPath(); g.arc(c, c, 168, 0, 7); g.stroke(); g.fillStyle = L.mark; for (let i = 0; i < 4; i++) { g.save(); g.translate(c, c); g.rotate(i * Math.PI / 2 + Math.PI / 4); g.beginPath(); g.moveTo(-26, -70); g.lineTo(0, -156); g.lineTo(26, -70); g.fill(); g.restore(); }
  g.strokeStyle = '#4a4742'; g.lineWidth = 34; g.beginPath(); g.arc(c, c, 240, 0, 7); g.stroke(); g.fillStyle = '#c9c2b4'; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2; g.beginPath(); g.arc(c + Math.cos(a) * 238, c + Math.sin(a) * 238, 7, 0, 7); g.fill(); }
});

// --- Solid pieces ----------------------------------------------------------------------------------------------------
const put = (on, geo, mat, x = 0, y = 0, z = 0, sx = 1, sy = 1, sz = 1) => { const m = new T.Mesh(geo, mat); m.position.set(x, y, z); m.scale.set(sx, sy, sz); m.castShadow = true; on.add(m); return m; };
const ball = new T.SphereGeometry(1, 20, 14), box = new T.BoxGeometry(1, 1, 1);
/** A sphere pushed into the shape of a skull, or of the hair on it. The face looks towards -z. */
function skull(grow, keep) {
  const g = new T.SphereGeometry(1, 40, 28), p = g.attributes.position;
  for (let i = 0; i < p.count; i++) { let x = p.getX(i), y = p.getY(i), z = p.getZ(i); const low = Math.max(0, -y), front = Math.max(0, -z);
    const w = 1 - 0.36 * low ** 1.6 + 0.04 * Math.max(0, y), chin = low * front * 0.16, d = z > 0 ? 1 - 0.42 * low ** 1.3 : 0.93 + chin; p.setXYZ(i, x * 0.079 * w * grow, y * 0.116 * grow, z * 0.098 * d * grow); }
  if (keep) { const s = new T.SphereGeometry(1, 40, 28).attributes.position, I = g.index.array, out = []; for (let i = 0; i < I.length; i += 3) if ([0, 1, 2].every(k => keep(s.getX(I[i + k]), s.getY(I[i + k]), s.getZ(I[i + k])))) out.push(I[i], I[i + 1], I[i + 2]); g.setIndex(out); }
  g.computeVertexNormals(); return g;
}
function head(who, L) {
  const g = new T.Group(), skin = toon(L.skin), hair = toon(L.hair, { side: T.DoubleSide }), trim = toon(L.trim), ink = flat(INK);
  const face = put(g, skull(1), skin); outline(face);
  outline(put(g, skull(1.09, (x, y, z) => (z > -0.05 || y > 0.52 - 0.25 * Math.abs(x)) && y > (z > 0.35 ? -0.62 : -0.1)), hair));
  for (const s of [-1, 1]) {
    put(g, ball, flat(0xfffaf0), s * 0.031, 0.008, -0.0815, 0.0155, 0.0085, 0.008); put(g, ball, flat(who ? 0x1c4fa0 : 0x3a2010), s * 0.03, 0.008, -0.0885, 0.0068, 0.0076, 0.003); put(g, ball, ink, s * 0.03, 0.008, -0.0912, 0.0034, 0.0038, 0.0015);
    put(g, box, hair, s * 0.032, 0.0265, -0.0875, 0.034, 0.0075, 0.01).rotation.set(0, s * -0.32, s * 0.2); // brows, drawn down
    put(g, box, ink, s * 0.0315, 0.0175, -0.0878, 0.031, 0.0026, 0.006).rotation.set(0, s * -0.32, s * 0.08);
    put(g, ball, skin, s * 0.079, 0.0, 0.006, 0.009, 0.021, 0.014); put(g, ball, skin, s * 0.043, -0.024, -0.066, 0.022, 0.016, 0.018); // ears, cheekbones
    put(g, ball, skin, s * 0.0085, -0.0225, -0.0975, 0.0062, 0.005, 0.007); // nostrils
  }
  const nose = put(g, new T.ConeGeometry(0.0125, 0.045, 10), skin, 0, -0.003, -0.0955, 1, 1, 1.05); nose.rotation.x = -0.22; put(g, ball, skin, 0, -0.021, -0.103, 0.0085, 0.0075, 0.0085);
  put(g, box, flat(0x6e2a1e), 0, -0.05, -0.0865, 0.036, 0.0036, 0.01); put(g, ball, toon(0xc77e62), 0, -0.057, -0.0845, 0.0155, 0.0052, 0.008);
  if (who) outline(put(g, skull(1.06, (x, y, z) => y < -0.42 && z < 0.12), hair)); // a short beard
  const band = put(g, new T.TorusGeometry(1, 0.13, 8, 36), trim, 0, 0.046, 0.001, 0.0845, 0.099, 0.085); band.rotation.x = Math.PI / 2;
  for (const [x, r] of [[0.012, 0.5], [-0.016, 0.8]]) { const t = put(g, box, trim, x, -0.0, 0.112, 0.02, 0.1, 0.004); t.rotation.set(r * -0.5, 0, x * 9); }
  if (who) { put(g, ball, hair, 0, 0.1, 0.045, 0.03, 0.026, 0.034); const t = put(g, new T.ConeGeometry(0.024, 0.13, 10), hair, 0, 0.045, 0.104); t.rotation.x = Math.PI - 0.35; }
  else { put(g, ball, hair, 0, 0.128, 0.022, 0.026, 0.03, 0.026); put(g, new T.TorusGeometry(0.017, 0.006, 6, 14), trim, 0, 0.112, 0.022).rotation.x = Math.PI / 2; }
  return g;
}
/** A closed hand round something along y. The forearm comes in from +z. */
function fist(L, right) {
  const g = new T.Group(), skin = toon(L.skin), k = right ? 1 : -1;
  outline(put(g, ball, skin, 0, 0, 0.014, 0.026, 0.044, 0.026)); put(g, ball, toon(L.leather), 0, 0, 0.026, 0.0245, 0.04, 0.021);
  for (let i = 0; i < 4; i++) { const t = put(g, new T.TorusGeometry(0.0235, 0.0108, 8, 16, 4.6), skin, 0, 0.031 - i * 0.0205, -0.002); t.rotation.set(Math.PI / 2, 0, k > 0 ? 2.4 : 2.4 + 1.7); outline(t); }
  const t = put(g, new T.CapsuleGeometry(0.0105, 0.03, 4, 10), skin, -k * 0.021, 0.046, -0.008); t.rotation.set(1.1, 0, k * 0.5); outline(t); return g;
}
const boot = L => { const g = new T.Group(), a = new T.Mesh(still([[-0.06, 0.005, 0.005, L.leather, 0], [-0.055, 0.026, 0.03, L.leather, 0.01], [-0.02, 0.037, 0.045, L.leather, 0.014], [0.04, 0.038, 0.045, L.leather, 0.014], [0.09, 0.042, 0.034, L.leather, 0.003], [0.14, 0.047, 0.027, L.leather, -0.005], [0.18, 0.043, 0.021, L.leather, -0.011], [0.21, 0.025, 0.014, L.leather, -0.016], [0.216, 0.004, 0.004, L.leather, -0.018]], 18, -0.033), toon(0xffffff, { vertexColors: true })); a.position.y = -0.09; a.castShadow = true; g.add(a); outline(a);
  put(g, box, toon(L.trim), 0, -0.03, -0.028, 0.084, 0.016, 0.012); return g; };
/** Plates on the shoulder, hanging down the outside of the arm. */
function plates(L, right) {
  const g = new T.Group(), steel = toon(L.plate, { side: T.DoubleSide }), edge = toon(L.trim, { side: T.DoubleSide }), k = right ? 1 : -1;
  for (let i = 0; i < 3; i++) { const r = 0.078 + i * 0.004, c = new T.CylinderGeometry(r + 0.007, r, 0.05, 20, 1, true, k * Math.PI / 2 - 1.15, 2.3); c.rotateX(Math.PI); const m = put(g, c, steel, 0, -0.13 + i * 0.04, 0); outline(m); const e = new T.TorusGeometry(r + 0.007, 0.0035, 6, 20, 2.3); const t = put(g, e, edge, 0, -0.106 + i * 0.04, 0); t.rotation.set(Math.PI / 2, 0, (k > 0 ? 0 : Math.PI) - 1.15); }
  const top = put(g, new T.SphereGeometry(0.081, 20, 8, 0, Math.PI * 2, 0, 1.25), steel, 0, -0.118, 0); top.rotation.set(Math.PI, 0, k * -0.3); outline(top); return g;
}
function outline(m) { const o = new T.Mesh(m.geometry, line); o.isLine2D = true; m.add(o); return m; }

function bladeShape() {
  const w = 0.026, t = 0.0062, L = Rules.blade, at = [], c = [], tri = (...v) => { for (const [x, y, z, k] of v) { at.push(x, y, z); c.push(k, k, k * 1.03); } }, quad = (a, b, d, e) => { tri(a, b, d); tri(d, b, e); };
  // From the edge inwards: bright bevel, flat, and a dark groove down the middle for two thirds of its length.
  const steps = 14; for (const s of [1, -1]) for (const z of [1, -1]) for (let i = 0; i < steps; i++) {
    const at0 = i / steps, at1 = (i + 1) / steps, Y = u => 0.03 + u * (L - 0.03), wide = u => u < 0.88 ? w * (1 - 0.22 * u) : w * 0.806 * Math.sqrt(Math.max(0, (1 - u) / 0.12)), P = (u, k) => { const x = wide(u); return k === 0 ? [s * x, Y(u), 0, 1.05] : k === 1 ? [s * x * 0.55, Y(u), z * t * 0.8 * Math.min(1, x / w * 1.2), 0.78] : [0, Y(u), z * t * (u < 0.66 ? 0.45 : 1) * Math.min(1, x / w * 1.2), u < 0.66 ? 0.36 : 0.62]; };
    for (const k of [0, 1]) { const a = P(at0, k), b = P(at0, k + 1), d = P(at1, k), e = P(at1, k + 1); if (s * z > 0) quad(a, d, b, e); else quad(a, b, d, e); }
  }
  const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(at, 3)); g.setAttribute('color', new T.Float32BufferAttribute(c, 3)); g.computeVertexNormals(); return g;
}
function sword(L) {
  const g = new T.Group(), steel = new T.MeshToonMaterial({ vertexColors: true, gradientMap: ramp, side: T.DoubleSide }), brass = toon(0xc99b3a), wrap = toon(L.leather);
  put(g, bladeShape(), steel); const bar = still([[-0.088, 0.003, 0.003], [-0.086, 0.012, 0.011], [-0.07, 0.013, 0.012], [-0.05, 0.0085, 0.008], [0, 0.0125, 0.012], [0.05, 0.0085, 0.008], [0.07, 0.013, 0.012], [0.086, 0.012, 0.011], [0.088, 0.003, 0.003]], 12); bar.rotateZ(Math.PI / 2); outline(put(g, bar, brass, 0, 0.034, 0));
  outline(put(g, new T.CylinderGeometry(0.0125, 0.0145, 0.145, 14), wrap, 0, -0.045, 0)); for (let i = 0; i < 7; i++) put(g, new T.TorusGeometry(0.0142, 0.0022, 5, 14), toon(0x1d130c), 0, -0.105 + i * 0.02, 0).rotation.set(Math.PI / 2 + 0.25, 0, 0);
  outline(put(g, ball, brass, 0, -0.128, 0, 0.021, 0.019, 0.015)); g.userData.steel = steel; return g;
}
function shield(L, see) {
  const g = new T.Group(), r = Rules.shield.r, dish = new T.LatheGeometry([[0, 0.035], [0.08, 0.034], [0.16, 0.026], [0.24, 0.011], [r, -0.012], [r, -0.026], [0.2, -0.004], [0, 0.014]].map(p => new T.Vector2(...p)), 44), p = dish.attributes.position, uv = dish.attributes.uv;
  for (let i = 0; i < p.count; i++) uv.setXY(i, 0.5 + p.getX(i) / r / 2, 0.5 + p.getZ(i) / r / 2); const face = put(g, dish, toon(0xffffff, { map: board(L), side: T.DoubleSide, ...see })); if (!see) outline(face);
  const rim = put(g, new T.TorusGeometry(r, 0.0115, 8, 48), toon(0x5a5650, see), 0, -0.019, 0); rim.rotation.x = Math.PI / 2; if (!see) outline(rim);
  put(g, new T.SphereGeometry(0.066, 24, 10, 0, Math.PI * 2, 0, 1.35), toon(0xb9b3a6, see), 0, 0.012, 0, 1, 0.75, 1); return g;
}

// --- A whole fighter -------------------------------------------------------------------------------------------------
const M = new T.Matrix4(), X = new T.Vector3(), Y = new T.Vector3(), Z = new T.Vector3(), O = new T.Vector3();
const place = (o, c, x, y, z) => { M.makeBasis(X.set(...x), Y.set(...y), Z.set(...z)); M.setPosition(O.set(...c)); o.matrix.copy(M); o.matrixWorldNeedsUpdate = true; };
class Figure {
  constructor(scene, who) {
    const L = this.L = Looks[who], g = this.g = new T.Group(); scene.add(g); Object.assign(this, { scene, who, loose: [], ghostly: null });
    const paint = new T.MeshToonMaterial({ vertexColors: true, gradientMap: ramp }), own = o => { o.matrixAutoUpdate = false; g.add(o); return o; };
    const tube = (rings, seg, mat = paint) => { const t = new Tube(rings, seg); t.mesh = new T.Mesh(t.geometry, mat); t.mesh.castShadow = true; t.mesh.frustumCulled = false; g.add(t.mesh); outline(t.mesh).children[0].frustumCulled = false; return t; };
    this.arms = [0, 1].map(() => tube(Arm(L))); this.legs = [0, 1].map(() => tube(Leg(L), 20)); this.trunk = tube(Trunk, 36, new T.MeshToonMaterial({ vertexColors: true, map: jacket(L), gradientMap: ramp })); this.belt = tube(Belt(L.trim), 32);
    this.neck = tube([[-0.6, 0.05, 0.05, L.skin], [-0.1, 0.05, 0.052, L.skin], [0.4, 0.046, 0.05, L.skin], [1, 0.047, 0.052, L.skin], [1.5, 0.045, 0.05, L.skin]], 16);
    this.sleeve = who ? null : tube(Arm(L)); // the upper part of your sword arm, when only the forearm is to be seen
    this.rig = Body.map(() => own(new T.Group())); this.rig[0].add(head(who, L)); for (const i of [0, 1]) { this.rig[4 + i * 3].add(plates(L, !i)); this.rig[12 + i * 3].add(boot(L)); }
    this.fists = [0, 1].map(i => own(fist(L, !i))); this.sword = own(sword(L)); this.steel = this.sword.userData.steel;
    this.board = own(shield(L)); this.glass = who ? null : own(shield(L, { transparent: true, opacity: 0.36, depthWrite: false }));
    const knot = new T.Group(), trim = toon(L.trim); outline(put(knot, ball, trim, 0, 0, 0, 0.024, 0.02, 0.014)); for (const s of [-1, 1]) { const t = put(knot, box, trim, s * 0.02, -0.055, 0.002, 0.026, 0.1, 0.007); t.rotation.z = s * 0.22; outline(t); } this.knot = own(knot);
    this.soft = [this.trunk.mesh, this.belt.mesh, this.neck.mesh, ...this.legs.map(t => t.mesh), this.arms[1].mesh, this.arms[0].mesh, ...(this.sleeve ? [this.sleeve.mesh] : []), ...this.rig, ...this.fists, this.knot];
    this.trail = this.ribbon(); this.path = [];
  }
  ribbon() {
    const n = this.n = 18, r = new T.BufferGeometry(), idx = []; r.setAttribute('position', new T.BufferAttribute(new Float32Array(n * 6), 3)); r.setAttribute('color', new T.BufferAttribute(new Float32Array(n * 8), 4)); for (let i = 0; i < n - 1; i++) { const a = i * 2; idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); } r.setIndex(idx);
    const t = new T.Mesh(r, new T.MeshBasicMaterial({ vertexColors: true, transparent: true, side: T.DoubleSide, depthWrite: false })); t.frustumCulled = false; this.g.add(t); return t;
  }
  /** Your own body is only a shadow on the picture while you play, so that it never hides them. The sword arm from the elbow down stays. */
  see(f, on) {
    const key = on ? 'arm' + f.arm : ''; if (this.ghostly === key) return; this.ghostly = key; const keep = on ? [this.arms[f.arm].mesh, this.fists[f.arm]] : [];
    for (const o of this.soft) { const thin = on && !keep.includes(o); o.traverse(m => { if (!m.isMesh || m.isTwin) return; if (m.isLine2D) { m.visible = !thin; return; } m.userData.mat ??= m.material; m.material = thin ? clear : m.userData.mat;
      if (thin && !m.twin) { m.twin = new T.Mesh(m.geometry, ghost); m.twin.isTwin = true; m.twin.renderOrder = 5; m.twin.frustumCulled = false; m.add(m.twin); } if (m.twin) m.twin.visible = thin; }); }
  }
  draw(f, { play, bloody, frozen }) {
    const mine = !this.who && play && !f.limp; if (!this.who) this.see(f, mine);
    const cut = f.cut, q = f.parts, limit = n => cut[n] < 1 ? cut[n] : cut[n + 1] < 1 ? 1 + cut[n + 1] : cut[n + 2] < 1 ? 1.97 : 9;
    for (const i of [0, 1]) {
      const at = limbPath(f, SHOULDER[i], ELBOW[i], WRIST[i], 4 + i * 3), hi = limit(4 + i * 3), split = mine && i === f.arm && hi > 1.2;
      this.arms[i].update(at, split ? 1.16 : -9, hi, split && hi > 2 ? this.L.skin : RED); if (split) this.sleeve.update(at, -9, 1.16, this.L.skin);
      this.legs[i].update(limbPath(f, HIP[i], KNEE[i], ANKLE[i], 10 + i * 3), -9, limit(10 + i * 3));
      const F = this.fists[i], w = f.p[WRIST[i]], held = !f.limp && i === f.arm && f.holds >= 1, down = unit(sub(w, f.p[ELBOW[i]])); F.visible = cut[6 + i * 3] > 0.5;
      const y = held ? f.d : i === 1 && !f.shieldLost ? unit(off([0, 1, 0], f.board.n), f.F) : mul(f.axis[2 + i], i ? 1 : -1), z = unit(off(mul(down, -1), y), unit(off(f.F, y))); place(F, held ? mad(f.h, f.d, -0.03) : mad(w, down, 0.02), cross(y, z), y, z);
    }
    if (this.sleeve) this.sleeve.mesh.visible = mine && limit(4 + f.arm * 3) > 1.2;
    const at = trunkPath(f); this.trunk.update(at); this.belt.update(at); { const k = at(0.09), y = cross(k.front, k.side); place(this.knot, mad(mad(k.x, k.front, 0.124), k.side, -0.03), k.side, y[1] < 0 && !f.limp ? mul(y, -1) : cross(mul(k.front, -1), k.side), mul(k.front, -1)); }
    const n = q[1]; this.neck.update(s => ({ x: mad(n.a, n.u, s * n.full), side: n.s, front: n.f }), -9, cut[1] < 1 ? cut[1] : 9);
    for (let k = 0; k < Body.length; k++) { const p = q[k]; this.rig[k].visible = cut[k] > 0; place(this.rig[k], mad(p.a, p.u, p.full / 2), p.s, p.u, mul(p.f, -1)); }
    place(this.sword, f.h, f.e, f.d, cross(f.e, f.d)); this.steel.color.setRGB(1, 1 - 0.6 * bloody, 1 - 0.6 * bloody);
    const bn = f.board.n, by = unit(off([0, 1, 0], bn), f.F); for (const b of [this.board, this.glass]) if (b) { b.visible = !f.shieldLost && (b === this.glass) === !!mine; place(b, f.board.c, by, bn, cross(by, bn)); }
    const v = f.speed(0.8); if (!frozen) { this.path.unshift({ a: f.tip(0.35), b: f.tip(), k: clamp((len(v) - 5) / 12, 0, 1), true: f.keen(v) }); this.path.length = Math.min(this.path.length, this.n); }
    const P = this.trail.geometry.attributes.position, C = this.trail.geometry.attributes.color;
    for (let j = 0; j < this.n; j++) { const s = this.path[Math.min(j, this.path.length - 1)], fade = s.k * 0.65 * (1 - j / this.n); P.setXYZ(j * 2, ...s.a); P.setXYZ(j * 2 + 1, ...s.b); for (const e of [0, 1]) C.setXYZW(j * 2 + e, lerp(0.25, 1, s.true), lerp(0.12, 1, s.true), lerp(0.08, 1, s.true), e ? fade : 0); }
    P.needsUpdate = C.needsUpdate = true;
  }

  // --- What comes off ---
  /** Part n was cut through: everything past it falls, as it was at that moment. */
  sever(f, e) {
    const n = e.n, g = new T.Group(), gone = Beyond[n], i = Body[n].limb, arm = n > 3 && n < 10, leg = n > 9, base = arm ? 4 + i * 3 : 10 + i * 3; let c, axis;
    const copy = o => { const m = o.clone(true); m.traverse(x => { if (x.userData.mat) x.material = x.userData.mat; if (x.isTwin) x.visible = false; if (x.isLine2D) x.visible = true; }); m.visible = true; m.matrix.premultiply(M.makeTranslation(-c[0], -c[1], -c[2])); g.add(m); };
    const piece = (tube, at, lo) => { const t = new Tube([[0, 0]], 3); t.rings = tube.rings; t.seg = tube.seg; t.geometry = tube.geometry.clone(); t.key = ''; const m = new T.Mesh(t.update(at, lo), (tube.mesh.userData.mat || tube.mesh.material)); m.geometry.translate(-c[0], -c[1], -c[2]); m.castShadow = true; m.frustumCulled = false; outline(m); g.add(m); };
    if (n === 1) { const q = f.parts[1], h = f.parts[0]; c = mix(h.a, h.b, 0.4); axis = null; piece(this.neck, s => ({ x: mad(q.a, q.u, s * q.full), side: q.s, front: q.f }), e.at); copy(this.rig[0]); }
    else {
      const ids = arm ? [SHOULDER[i], ELBOW[i], WRIST[i]] : [HIP[i], KNEE[i], ANKLE[i]], at = limbPath(f, ...ids, base), lo = n === base ? e.at : n === base + 1 ? 1 + e.at : 1.96; c = at(Math.min(1.9, (lo + 2) / 2)).x; axis = unit(sub(at(2).x, at(lo).x), [1, 0, 0]);
      piece((arm ? this.arms : this.legs)[i], at, lo); if (arm) copy(this.fists[i]); else copy(this.rig[12 + i * 3]);
    }
    for (const x of gone) this.rig[x].visible = false;
    this.toss(g, c, axis, add(mul(most(e.way, 9), 0.28), [0, 1.6, 0]));
    if (arm && i === 1 && this.lostBoard !== true) { this.lostBoard = true; const b = this.board.clone(true); b.visible = true; b.matrix.setPosition(0, 0, 0); const h = new T.Group(); h.add(b); this.toss(h, f.board.c, null, [f.F[0] * 0.8, 1, f.F[2] * 0.8], f.board.n); }
  }
  toss(g, at, axis, v, face) { g.position.set(...at); this.scene.add(g); this.loose.push({ g, v, axis, face, spin: new T.Vector3(Math.random() - 0.5, Math.random() - 0.5, Math.random() - 0.5).multiplyScalar(face ? 5 : 13), low: face ? 0.035 : axis ? 0.055 : 0.1, bled: 0 }); }
  fly(dt, drip) {
    const Q = new T.Quaternion();
    for (const o of this.loose) {
      const p = o.g.position; o.v = [o.v[0], o.v[1] - 9.8 * dt, o.v[2]]; p.x += o.v[0] * dt; p.y += o.v[1] * dt; p.z += o.v[2] * dt; const w = o.spin.length(); if (w > 0.01) o.g.quaternion.premultiply(Q.setFromAxisAngle(X.copy(o.spin).divideScalar(w), w * dt));
      if (p.y < o.low) { // lands, bounces once or twice, and lies down flat
        p.y = o.low; if (o.v[1] < 0) o.v = [o.v[0] * 0.6, -o.v[1] * 0.28, o.v[2] * 0.6]; o.spin.multiplyScalar(0.72); o.down = true;
      }
      if (o.down) { const k = Math.min(1, dt * 9); o.v = [o.v[0] * (1 - k * 0.5), o.v[1], o.v[2] * (1 - k * 0.5)]; o.spin.multiplyScalar(1 - k * 0.6); const n = o.axis || o.face; if (n) { Y.set(...n).applyQuaternion(o.g.quaternion); Z.copy(Y); if (o.axis) Z.y = 0; else Z.set(0, Y.y < 0 ? -1 : 1, 0); if (Z.lengthSq() > 1e-4) o.g.quaternion.premultiply(new T.Quaternion().slerp(Q.setFromUnitVectors(Y.normalize(), Z.normalize()), k)); } }
      if (!o.face && (o.bled += dt) < 1.4) drip([p.x, p.y, p.z]);
    }
  }
  /** Where a limb ended, for blood to come from. */
  stumps(f) { return f.cut.map((c, n) => c > 0 && c < 1 ? { x: f.parts[n].b, way: f.parts[n].u } : null).filter(Boolean); }
  reset() { for (const o of this.loose) o.g.removeFromParent(); this.loose = []; this.path = []; this.lostBoard = false; }
}
const most = (a, m) => { const l = len(a); return l > m ? mul(a, m / l) : a; };
root.Figure = Figure; Object.assign(Figure, { toon, flat, INK });
})(window);
