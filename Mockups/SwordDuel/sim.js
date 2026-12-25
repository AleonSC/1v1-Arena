'use strict';
/* Sword duel: the rules, without any drawing, so they can be tested alone and moved to C# later.
   Metres, seconds, kilograms, joules. x is along the floor, y is up. Everything happens in one flat plane.

   There is no attack button and there are no hit points:
   - The sword is a weight on the end of an arm. The arm can only pull so hard, so speed has to be built up.
   - Where the edge or point meets a body, its energy is spent going through skin, flesh and bone.
   - Whatever the steel really touches on the way in (tendon, artery, lung...) stops working. */
(function (root) {

const Rules = {
  step: 1 / 600,
  // The sword. Weight: how hard the hand is to move. Swing: how hard the blade is to turn.
  blade: 0.92, guardAt: 0.05, guardSize: 0.075, weight: 2.2, swing: 0.16,
  // The arm.
  push: 170, twist: 22, brace: 2.2, /* an arm being forced back holds this much more than it can pull */ reach: 0.57, fold: 0.14, upper: 0.3, lower: 0.27,
  // Getting about.
  walk: 1.5, back: 1.35, lungeSpeed: 3.3, lungeTime: 0.26, lungeWait: 0.9, room: 4, apart: 0.8,
  // Breath, in joules of swinging.
  breath: 900, rest: 100, lungeCost: 55,
  // What it takes to go one metre further in, by what's in the way (newtons).
  cut: { skin: 2500, flesh: 600, bone: 4200, slowest: 3.5 },
  thrust: { skin: 300, flesh: 140, bone: 6500, slowest: 0.5 },
  slice: 1.3, // drawing the edge along while it bites makes flesh this much easier to cut
  skin: 0.002, faint: 0.5, uselessArm: 0.22, uselessLeg: 0.3, swapTime: 0.9,
};

/* The body. r: half the thickness. side: which way round "front" is. bone: a rod along the part, `o` forward of its middle.
   shell: ribs or skull, between two depths. inside: what can be hit; t along the part, o forward of its middle.
   Effects: arm, grip, leg, breath take that share away; bleed is the share of all blood lost a second. */
const Kinds = {
  head: { name: 'head', r: 0.09, side: 1, shell: { from: 0.006, to: 0.014, force: 3300 }, inside: [
    { name: 'brain', t: 0.5, o: 0, r: 0.062, dead: true, say: 'brain pierced' }] },
  neck: { name: 'neck', r: 0.055, side: 1, bone: { o: -0.02, r: 0.017 }, inside: [
    { name: 'windpipe', t: 0.5, o: 0.036, r: 0.01, breath: 0.7, bleed: 0.02, say: 'windpipe cut, choking' },
    { name: 'throat artery', t: 0.5, o: 0.018, r: 0.011, bleed: 0.13, say: 'throat artery cut, seconds left' },
    { name: 'spine', t: 0.5, o: -0.02, r: 0.009, dead: true, say: 'spine cut' }] },
  chest: { name: 'chest', r: 0.13, side: 1, bone: { o: -0.095, r: 0.02 }, shell: { from: 0.01, to: 0.024, force: 850 }, inside: [
    { name: 'heart', t: 0.42, o: 0.03, r: 0.038, bleed: 0.4, say: 'heart pierced, one last second' },
    { name: 'lung', t: 0.62, o: 0.01, r: 0.085, breath: 0.45, bleed: 0.014, say: 'lung pierced, short of breath' }] },
  belly: { name: 'belly', r: 0.115, side: 1, bone: { o: -0.08, r: 0.02 }, inside: [
    { name: 'gut', t: 0.5, o: 0.03, r: 0.062, bleed: 0.018, breath: 0.15, say: 'gut pierced, bleeding inside' },
    { name: 'great artery', t: 0.5, o: -0.048, r: 0.012, bleed: 0.13, say: 'great artery cut, seconds left' }] },
  upper: { name: 'upper arm', r: 0.048, side: -1, bone: { o: 0, r: 0.013, breaks: 14 }, inside: [
    { name: 'shoulder joint', t: 0.06, o: 0, r: 0.022, arm: 0.6, say: 'shoulder joint hit' },
    { name: 'biceps', t: 0.55, o: 0.03, r: 0.013, arm: 0.45, say: 'biceps cut, weak arm' },
    { name: 'arm artery', t: 0.5, o: -0.017, r: 0.006, bleed: 0.028, say: 'arm artery cut' },
    { name: 'triceps', t: 0.6, o: -0.032, r: 0.012, arm: 0.35, say: 'triceps cut, weak arm' }] },
  fore: { name: 'forearm', r: 0.038, side: -1, bone: { o: 0, r: 0.012, breaks: 12 }, inside: [
    { name: 'top tendons', t: 0.62, o: 0.021, r: 0.011, grip: 0.4, say: 'tendons cut, loose grip' },
    { name: 'grip tendons', t: 0.7, o: -0.021, r: 0.011, grip: 0.7, say: 'grip tendons cut' },
    { name: 'wrist artery', t: 0.92, o: -0.022, r: 0.007, bleed: 0.016, say: 'wrist artery cut' }] },
  hand: { name: 'hand', r: 0.04, side: -1, bone: { o: 0, r: 0.012, breaks: 8 }, inside: [
    { name: 'fingers', t: 0.8, o: 0.012, r: 0.02, grip: 0.5, say: 'fingers cut, loose grip' }] },
  thigh: { name: 'thigh', r: 0.078, side: -1, bone: { o: 0, r: 0.017, breaks: 40 }, inside: [
    { name: 'thigh muscle', t: 0.55, o: 0.05, r: 0.018, leg: 0.4, say: 'thigh muscle cut, limping' },
    { name: 'thigh artery', t: 0.35, o: 0.03, r: 0.008, bleed: 0.05, say: 'thigh artery cut, bleeding fast' },
    { name: 'hamstring', t: 0.65, o: -0.05, r: 0.016, leg: 0.4, say: 'hamstring cut, limping' }] },
  shin: { name: 'shin', r: 0.05, side: -1, bone: { o: 0.016, r: 0.015, breaks: 26 }, inside: [
    { name: 'knee tendon', t: 0.03, o: 0.036, r: 0.013, leg: 0.75, say: 'knee tendon cut, leg gone' },
    { name: 'calf', t: 0.35, o: -0.028, r: 0.015, leg: 0.35, say: 'calf cut, limping' },
    { name: 'heel tendon', t: 0.9, o: -0.03, r: 0.01, leg: 0.75, say: 'heel tendon cut, leg gone' }] },
  foot: { name: 'foot', r: 0.034, side: 1, bone: { o: 0, r: 0.012, breaks: 14 }, inside: [
    { name: 'toes', t: 0.8, o: 0, r: 0.018, leg: 0.2, say: 'toes cut' }] },
};
const Body = [
  ['head'], ['neck'], ['chest'], ['belly'],
  ['upper', 'right', 0], ['fore', 'right', 0], ['hand', 'right', 0],
  ['upper', 'left', 1], ['fore', 'left', 1], ['hand', 'left', 1],
  ['thigh', 'front', 0], ['shin', 'front', 0], ['foot', 'front', 0],
  ['thigh', 'back', 1], ['shin', 'back', 1], ['foot', 'back', 1],
].map(([kind, which, limb]) => ({ ...Kinds[kind], kind, limb, label: (which ? which + ' ' : '') + Kinds[kind].name }));

const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
const lerp = (a, b, t) => a + (b - a) * t;
const turn = a => { a %= Math.PI * 2; return a > Math.PI ? a - Math.PI * 2 : a < -Math.PI ? a + Math.PI * 2 : a; };

/** Nearest points of two segments: how far along each (0 to 1) and how far apart. */
function nearest(ax, ay, bx, by, cx, cy, dx, dy) {
  const ux = bx - ax, uy = by - ay, vx = dx - cx, vy = dy - cy, wx = ax - cx, wy = ay - cy;
  const a = ux * ux + uy * uy || 1e-12, e = vx * vx + vy * vy || 1e-12, f = vx * wx + vy * wy, c = ux * wx + uy * wy, b = ux * vx + uy * vy;
  const den = a * e - b * b;
  let s = den > 1e-12 ? clamp((b * f - c * e) / den, 0, 1) : 0, t = (b * s + f) / e;
  if (t < 0) { t = 0; s = clamp(-c / a, 0, 1); } else if (t > 1) { t = 1; s = clamp((b - c) / a, 0, 1); }
  const x = ax + ux * s - cx - vx * t, y = ay + uy * s - cy - vy * t;
  return { s, t, x, y, d: Math.hypot(x, y) };
}
/** How far a point is from a segment. */
function apart(ax, ay, bx, by, x, y) {
  const ux = bx - ax, uy = by - ay, t = clamp(((x - ax) * ux + (y - ay) * uy) / (ux * ux + uy * uy || 1e-12), 0, 1);
  return Math.hypot(x - ax - ux * t, y - ay - uy * t);
}
/** Where two segments cross, or null. */
function cross(ax, ay, bx, by, cx, cy, dx, dy) {
  const rx = bx - ax, ry = by - ay, sx = dx - cx, sy = dy - cy, k = rx * sy - ry * sx;
  if (Math.abs(k) < 1e-9) return null;
  const t = ((cx - ax) * sy - (cy - ay) * sx) / k, u = ((cx - ax) * ry - (cy - ay) * rx) / k;
  return t >= 0 && t <= 1 && u >= 0 && u <= 1 ? { t, u } : null;
}
/** Elbow or knee: the bend of a two-bone limb. */
function bend(ax, ay, bx, by, l1, l2, way) {
  const dx = bx - ax, dy = by - ay, d = clamp(Math.hypot(dx, dy), 0.02, l1 + l2 - 1e-4);
  const a = (l1 * l1 - l2 * l2 + d * d) / (2 * d), h = Math.sqrt(Math.max(0, l1 * l1 - a * a)), n = Math.hypot(dx, dy) || 1;
  return [ax + dx / n * a - dy / n * h * way, ay + dy / n * a + dx / n * h * way];
}

const Idle = () => ({ x: 0, y: 1.3, move: 0, high: 0, lunge: false });

class Fighter {
  constructor(who, x, face) {
    Object.assign(this, { who, x, face, v: 0, height: 0, lean: 0.08, low: 0, lunge: 0, lungeWait: 0, lungeWay: 1,
      blood: 1, bleed: 0, breath: 1, lungs: 1, arms: [1, 1], grip: [1, 1], legs: [1, 1], arm: 0, swap: 0, daze: 0, holds: [1, 0], limp: [0, 0], build: 1,
      down: false, fall: 0, cause: '', time: 0, lostGrip: 0 });
    this.input = Idle(); this.input.x = x + face * 1.3;
    this.feet = [0.36, -0.34].map(o => ({ x: x + face * o, y: 0.035, from: 0, t: 1 }));
    this.parts = Body.map(() => ({ ax: 0, ay: 0, bx: 0, by: 0, vax: 0, vay: 0, vbx: 0, vby: 0 }));
    this.wounds = []; this.gone = new Set(); this.touch = new Map();
    this.sx = this.sy = 0;
    this.pose(0);
    this.hx = this.sx + face * 0.3; this.hy = this.sy - 0.2; this.hvx = this.hvy = 0;
    this.a = face > 0 ? 0.15 : Math.PI - 0.15; this.w = 0;
    this.pose(0);
  }
  get dx() { return Math.cos(this.a); }
  get dy() { return Math.sin(this.a); }
  tip(s = Rules.blade) { return [this.hx + this.dx * s, this.hy + this.dy * s]; }
  /** How fast the sword moves, `s` metres up the blade. */
  speed(s) { return [this.hvx - this.dy * s * this.w, this.hvy + this.dx * s * this.w]; }
  /** How easily a push along (nx, ny), `s` up the blade, moves it: one over the weight you'd feel there. */
  give(s, nx, ny) { const l = s * (this.dx * ny - this.dy * nx); return 1 / Rules.weight + l * l / Rules.swing; }
  hit(s, nx, ny, j) { this.hvx += nx * j / Rules.weight; this.hvy += ny * j / Rules.weight; this.w += s * (this.dx * ny - this.dy * nx) * j / Rules.swing; }
  shift(s, nx, ny, by) {
    const j = by / this.give(s, nx, ny);
    this.hx += nx * j / Rules.weight; this.hy += ny * j / Rules.weight; this.a += s * (this.dx * ny - this.dy * nx) * j / Rules.swing;
  }
  armPower(i) { return this.arms[i] * this.grip[i]; }
  get strength() {
    if (this.down) return 0;
    const tired = 0.45 + 0.55 * Math.min(1, this.breath / 0.35), pale = clamp((this.blood - 0.45) / 0.35, 0.35, 1);
    return this.build * this.armPower(this.arm) * (this.arm ? 0.8 : 1) * tired * pale * (this.daze > 0 ? 0.35 : 1) * (this.swap > 0 ? 0.12 : 1);
  }
  get kneeling() { return Math.min(...this.legs) < Rules.uselessLeg; }
  get pace() {
    const [a, b] = this.legs;
    return (Math.max(a, b) < Rules.uselessLeg ? 0.12 : this.kneeling ? 0.35 : 0.3 + 0.35 * (a + b)) * clamp((this.blood - 0.4) / 0.35, 0.4, 1) * (this.daze > 0 ? 0.5 : 1);
  }

  /** Legs and body: where the player walks, and the lunge. */
  walk(dt) {
    const i = this.input, k = this.face;
    this.time += dt; this.lungeWait -= dt; this.lunge -= dt; this.daze -= dt; this.swap -= dt;
    let want = this.down ? 0 : i.move * (i.move * k > 0 ? Rules.walk : Rules.back) * this.pace;
    if (i.lunge && !this.down && this.lungeWait <= 0 && !this.kneeling && this.breath > 0.1) {
      this.lunge = Rules.lungeTime; this.lungeWait = Rules.lungeWait; this.lungeWay = i.move * k < 0 ? -k : k; this.breath -= Rules.lungeCost / Rules.breath;
    }
    i.lunge = false;
    if (this.lunge > 0) want = this.lungeWay * Rules.lungeSpeed * this.pace;
    this.v += clamp(want - this.v, -dt * (this.lunge > 0 ? 40 : 14), dt * (this.lunge > 0 ? 40 : 14));
    this.x = clamp(this.x + this.v * dt, -Rules.room, Rules.room);
    const ease = 1 - Math.exp(-dt * 9);
    this.height += (clamp(i.high, -1, 1) - this.height) * (1 - Math.exp(-dt * 14));
    this.low += ((this.kneeling ? 1 : 0) - this.low) * ease;
    this.lean += ((this.lunge > 0 && this.lungeWay === k ? 0.42 : 0.08 + 0.05 * this.v * k) - this.lean) * ease;
    if (this.down) this.fall = Math.min(1, this.fall + dt / 0.75);
    for (let n = 0; n < 2; n++) {
      this.holds[n] = clamp(this.holds[n] + (n === this.arm ? dt : -dt) / 0.35, 0, 1);
      if (this.down || this.armPower(n) < Rules.uselessArm) this.limp[n] = Math.min(1, this.limp[n] + dt / 0.35);
    }
    for (let n = 0; n < 2; n++) {
      const f = this.feet[n], to = this.x + k * (n ? -0.34 : 0.36) + this.v * 0.1;
      if (f.t >= 1) { if (Math.abs(f.x - to) > 0.14 && this.feet[1 - n].t >= 0.6 && !this.down) { f.t = 0; f.from = f.x; } }
      else { f.t = Math.min(1, f.t + dt / (this.lunge > 0 ? 0.13 : 0.17)); f.x = lerp(f.from, to, f.t); f.y = 0.035 + Math.sin(f.t * Math.PI) * 0.05; }
      if (Math.abs(f.x - this.x) > 0.75) f.x = this.x + 0.75 * Math.sign(f.x - this.x);
    }
  }

  /** The arm: pulls the point of the sword to where the player aims, as hard as it can and no harder. */
  swing(dt) {
    const i = this.input, k = this.face, power = this.strength;
    if (this.down) {
      this.hvy -= 9.8 * dt; this.hvx *= 1 - dt * 3; this.w += clamp(turn((k > 0 ? 0 : Math.PI) - this.a) * 30 - this.w * 6, -30, 30) * dt;
      if (this.hy < 0.05 && this.hvy < 0) { this.hvy = 0; this.hy = 0.05; this.hvx *= 0.98; }
    } else {
      const h = this.height, up = Math.max(0, h), dn = Math.max(0, -h);
      const ax = this.sx + k * (0.28 - 0.08 * up - 0.02 * dn), ay = this.sy - 0.2 + 0.48 * up - 0.22 * dn;
      let dx = i.x - ax, dy = i.y - ay, d = Math.hypot(dx, dy) || 1e-6;
      const out = clamp(d - Rules.blade, -0.22, 0.5);
      let hx = ax + dx / d * out, hy = ay + dy / d * out;
      let ox = hx - this.sx, oy = hy - this.sy, o = Math.hypot(ox, oy) || 1e-6;
      const oo = clamp(o, Rules.fold, Rules.reach - 0.01); hx = this.sx + ox / o * oo; hy = this.sy + oy / o * oo;
      const hurt = 1 - this.armPower(this.arm), shake = (hurt * 0.1 + Math.max(0, 0.3 - this.breath) * 0.12) * Math.sin(this.time * 31 + 1.7 * Math.sin(this.time * 17));
      const aim = Math.hypot(i.x - hx, i.y - hy) > 0.12 ? Math.atan2(i.y - hy, i.x - hx) + shake : this.a;
      // Go as fast as still allows stopping there in time.
      const acc = Rules.push * power / Rules.weight + 1, ex = hx - this.hx, ey = hy - this.hy, e = Math.hypot(ex, ey) || 1e-9;
      const v = Math.min(e * 26, Math.sqrt(1.5 * acc * e));
      let fx = (this.v + ex / e * v - this.hvx) / 0.012, fy = (ey / e * v - this.hvy) / 0.012;
      const f = Math.hypot(fx, fy), most = acc * (fx * (this.hvx - this.v) + fy * this.hvy < -0.2 * f ? Rules.brace : 1); if (f > most) { fx *= most / f; fy *= most / f; }
      const spin = Rules.twist * power / Rules.swing + 1, ea = turn(aim - this.a);
      const w = Math.sign(ea) * Math.min(Math.abs(ea) * 30, Math.sqrt(1.5 * spin * Math.abs(ea)));
      let fw = (w - this.w) / 0.012; const can = spin * (fw * this.w < 0 ? Rules.brace : 1); fw = clamp(fw, -can, can);
      this.hvx += fx * dt; this.hvy += fy * dt; this.w += fw * dt;
      const work = (Math.abs(fx * (this.hvx - this.v) + fy * this.hvy) * Rules.weight + Math.abs(fw * this.w) * Rules.swing) * dt;
      this.breath = clamp(this.breath + (Rules.rest * this.lungs * dt - work) / Rules.breath, 0, 1);
    }
    this.hx += this.hvx * dt; this.hy += this.hvy * dt; this.a = turn(this.a + this.w * dt);
    this.hold();
  }
  /** The hand can't leave the arm. */
  hold() {
    const x = this.hx - this.sx, y = this.hy - this.sy, d = Math.hypot(x, y);
    if (d > Rules.reach) {
      const nx = x / d, ny = y / d, v = (this.hvx - this.v) * nx + this.hvy * ny;
      this.hx = this.sx + nx * Rules.reach; this.hy = this.sy + ny * Rules.reach;
      if (v > 0) { this.hvx -= nx * v; this.hvy -= ny * v; }
    }
  }

  /** Works out where every part of the body is. */
  pose(dt) {
    const k = this.face, fall = this.fall * this.fall * (3 - 2 * this.fall), p = this.parts;
    const lean = lerp(this.lean, -1.45, fall), ux = Math.sin(lean) * k, uy = Math.cos(lean);
    const hx = this.x - k * 0.25 * fall, hy = lerp(0.87 - 0.33 * this.low - Math.max(0, this.lean - 0.1) * 0.2, 0.13, fall);
    const set = (n, ax, ay, bx, by) => {
      const q = p[n];
      if (dt > 0) { const v = d => clamp(d / dt, -8, 8); q.vax = v(ax - q.ax); q.vay = v(ay - q.ay); q.vbx = v(bx - q.bx); q.vby = v(by - q.by); }
      q.ax = ax; q.ay = ay; q.bx = bx; q.by = by;
    };
    const at = d => [hx + ux * d, hy + uy * d];
    set(3, hx, hy, ...at(0.2)); set(2, ...at(0.24), ...at(0.45)); set(1, ...at(0.53), ...at(0.63)); set(0, ...at(0.7), ...at(0.755));
    [this.sx, this.sy] = at(0.46);
    for (let i = 0; i < 2; i++) {
      const n = 4 + i * 3;
      // Three poses: resting behind the back, hanging uselessly, holding the sword. It eases from one to the next.
      const x = this.sx, y = this.sy, m1 = this.limp[i], m2 = this.holds[i];
      const at3 = [x - k * 0.25, y - 0.15, x - k * 0.34, y + 0.1, x - k * 0.29, y + 0.14];
      const hang = [x - k * 0.06, y - 0.29, x - k * 0.02, y - 0.55, x - k * 0.02, y - 0.61];
      for (let j = 0; j < 6; j++) at3[j] = lerp(at3[j], hang[j], m1);
      if (m2 > 0) {
        const wx = this.hx - this.dx * 0.02, wy = this.hy - this.dy * 0.02, e = bend(x, y, wx, wy, Rules.upper, Rules.lower, -k);
        const grip = [e[0], e[1], wx, wy, this.hx + this.dx * 0.035, this.hy + this.dy * 0.035], u = m2 * m2 * (3 - 2 * m2);
        for (let j = 0; j < 6; j++) at3[j] = lerp(at3[j], grip[j], u);
      }
      for (let j = 1; j < 6; j += 2) at3[j] = Math.max(0.04, at3[j]);
      const [ex, ey, wx, wy, tx, ty] = at3;
      set(n, this.sx, this.sy, ex, ey); set(n + 1, ex, ey, wx, wy); set(n + 2, wx, wy, tx, ty);
      const f = this.feet[i], [kx, ky] = bend(hx, hy, f.x, f.y + 0.06, 0.44, 0.43, k);
      const m = 10 + i * 3;
      set(m, hx, hy, kx, Math.max(0.07, ky)); set(m + 1, kx, Math.max(0.07, ky), f.x, f.y + 0.06); set(m + 2, f.x - k * 0.03, f.y, f.x + k * 0.15, f.y);
    }
  }
  /** From a part's own measure (metres along it, metres forward of its middle) to the world, and back. */
  world(n, along, out) {
    const q = this.parts[n], l = Math.hypot(q.bx - q.ax, q.by - q.ay) || 1e-9, x = (q.bx - q.ax) / l, y = (q.by - q.ay) / l, s = Body[n].side * this.face;
    return [q.ax + x * along + y * s * out, q.ay + y * along - x * s * out];
  }
  local(n, wx, wy) {
    const q = this.parts[n], l = Math.hypot(q.bx - q.ax, q.by - q.ay) || 1e-9, x = (q.bx - q.ax) / l, y = (q.by - q.ay) / l, s = Body[n].side * this.face;
    return [(wx - q.ax) * x + (wy - q.ay) * y, ((wx - q.ax) * y - (wy - q.ay) * x) * s];
  }
  length(n) { const q = this.parts[n]; return Math.hypot(q.bx - q.ax, q.by - q.ay); }
}

class Duel {
  constructor(seed = 1) {
    this.fighters = [new Fighter(0, -1.25, 1), new Fighter(1, 1.25, -1)];
    this.time = 0; this.events = []; this.over = null; this.seed = seed; this.clash = 0;
  }
  tell(e) { this.events.push(e); }

  /** Moves everything on by one small step. */
  step(dt = Rules.step) {
    const [a, b] = this.fighters;
    this.time += dt; this.clash -= dt;
    a.walk(dt); b.walk(dt);
    const gap = Rules.apart - (b.x - a.x) * a.face;
    if (gap > 0) { a.x -= a.face * gap / 2; b.x += a.face * gap / 2; }
    a.swing(dt); b.swing(dt);
    if (!a.down && !b.down) for (let i = 0; i < 2; i++) this.steel(a, b);
    a.hold(); b.hold(); a.pose(dt); b.pose(dt);
    this.strike(a, b, dt); this.strike(b, a, dt);
    for (const f of this.fighters) this.suffer(f, dt);
    if (!this.over && (a.down || b.down)) {
      // Whoever is bleeding out in the next second or two falls as well: both can lose.
      const other = a.down ? b : a;
      if (other.down || this.time - (this.fell ??= this.time) > 1.6) this.over = { winner: a.down && b.down ? -1 : a.down ? 1 : 0 };
    }
  }

  /** Sword against sword: the two can't pass through each other. Whoever has more blade behind the contact gives way more. */
  steel(a, b) {
    const L = Rules.blade, g = Rules.guardAt, w = Rules.guardSize;
    const blade = f => [f.hx, f.hy, f.hx + f.dx * L, f.hy + f.dy * L];
    const guard = f => [f.hx + f.dx * g - f.dy * w, f.hy + f.dy * g + f.dx * w, f.hx + f.dx * g + f.dy * w, f.hy + f.dy * g - f.dx * w];
    this.part(a, blade(a), false, b, blade(b), false) || this.part(a, blade(a), false, b, guard(b), true) || this.part(b, blade(b), false, a, guard(a), true);
  }
  part(a, p, pg, b, q, qg) {
    const c = cross(...p, ...q);
    if (!c) return false;
    // Find the end that only just got through, and push it back out.
    let best = null;
    const look = (f, seg, isGuard, o, line) => {
      const lx = line[2] - line[0], ly = line[3] - line[1], l = Math.hypot(lx, ly), nx = -ly / l, ny = lx / l;
      for (const end of isGuard ? [0, 2] : [2]) {
        const d = (seg[end] - line[0]) * nx + (seg[end + 1] - line[1]) * ny;
        if (!best || Math.abs(d) < best.d) best = { d: Math.abs(d), nx: d > 0 ? -nx : nx, ny: d > 0 ? -ny : ny, f, o };
      }
    };
    look(a, p, pg, b, q); look(b, q, qg, a, p);
    const { nx, ny, f, o, d } = best, x = p[0] + (p[2] - p[0]) * c.t, y = p[1] + (p[3] - p[1]) * c.t;
    const s = h => clamp((x - h.hx) * h.dx + (y - h.hy) * h.dy, 0, Rules.blade), sf = s(f), so = s(o);
    const vf = f.speed(sf), vo = o.speed(so), into = -((vf[0] - vo[0]) * nx + (vf[1] - vo[1]) * ny);
    const kf = f.give(sf, nx, ny), ko = o.give(so, nx, ny), sum = kf + ko;
    if (into > 0) {
      const j = into * 1.25 / sum;
      f.hit(sf, nx, ny, j); o.hit(so, -nx, -ny, j);
      if (into > 2.5 && this.clash <= 0) {
        this.clash = 0.12;
        const fast = Math.hypot(...vf) > Math.hypot(...vo) ? f : o, held = fast === f ? o : f, at = held === f ? sf : so;
        this.tell({ type: 'clash', x, y, speed: into, by: fast.who, on: held.who, at: at / Rules.blade });
      }
    }
    const by = Math.min(d, 0.02) + 0.0005;
    f.shift(sf, nx, ny, by * kf / sum); o.shift(so, -nx, -ny, by * ko / sum);
    return true;
  }

  /** Sword a against body b. */
  strike(a, b, dt) {
    const L = Rules.blade;
    for (let n = 0; n < Body.length; n++) {
      const spec = Body[n], q = b.parts[n];
      let t = a.touch.get(n);
      const c = nearest(a.hx + a.dx * 0.07, a.hy + a.dy * 0.07, a.hx + a.dx * L, a.hy + a.dy * L, q.ax, q.ay, q.bx, q.by);
      if (c.d > spec.r + (t ? 0.003 : 0)) { if (t) { this.report(a, b, t); a.touch.delete(n); } continue; }
      const s = 0.07 + c.s * (L - 0.07);
      const bx = lerp(q.vax, q.vbx, c.t), by = lerp(q.vay, q.vby, c.t);
      if (!t) {
        if (a.down || b.down) continue;
        let nx = c.x, ny = c.y;
        if (c.d < 1e-6) { nx = -a.dx; ny = -a.dy; }
        const l = Math.hypot(nx, ny); nx /= l; ny /= l;
        const v = a.speed(s), rx = v[0] - bx, ry = v[1] - by, along = rx * a.dx + ry * a.dy, across = Math.abs(rx * a.dy - ry * a.dx);
        const square = -(a.dx * nx + a.dy * ny), point = s > L - 0.035 && along > 0.3 && along > across * 0.75 && square > 0.35;
        const speed = Math.hypot(rx, ry), into = -(rx * nx + ry * ny);
        t = { n, kind: point ? 'thrust' : 'cut', depth: 0, bone: 0, speed, energy: 0, angle: Math.asin(clamp(into / (speed || 1), 0, 1)) * 180 / Math.PI, at: s / L, found: [], trace: [], age: 0, still: 0 };
        if (point) {
          // Where the point went in: back along the blade to the skin.
          let back = 0; const tx = a.hx + a.dx * L, ty = a.hy + a.dy * L;
          while (back < 0.12 && this.deep(spec, q, tx - a.dx * back, ty - a.dy * back) > 0) back += 0.002;
          t.hole = b.local(n, tx - a.dx * back, ty - a.dy * back);
        }
        a.touch.set(n, t);
      }
      t.age += dt; t.still += dt;
      const was = t.depth;
      if (t.kind === 'thrust') this.pierce(a, b, t, spec, q, bx, by); else this.slash(a, b, t, spec, c, s, bx, by);
      if (t.depth > was + 1e-5) t.still = 0;
      if (t.depth > 0.003) this.find(a, b, t);
      if (!t.told && t.age > 0.05 && t.still > 0.05) this.report(a, b, t);
      if (t.kind === 'thrust' && t.age > 0.02 && t.out) { this.report(a, b, t); a.touch.delete(n); }
    }
  }
  /** How far under the skin a point is. Less than nothing: outside. */
  deep(spec, q, x, y) {
    const lx = q.bx - q.ax, ly = q.by - q.ay, u = clamp(((x - q.ax) * lx + (y - q.ay) * ly) / (lx * lx + ly * ly || 1e-9), 0, 1);
    return spec.r - Math.hypot(x - q.ax - lx * u, y - q.ay - ly * u);
  }
  /** Spends energy to go from t.depth towards `want`. Gives back what's left. `layer` says what's in the way at a depth. */
  dig(t, want, energy, ease, layer) {
    while (t.depth < want) {
      const d = Math.min(0.001, want - t.depth), [force, bone] = layer(t.depth), need = force * d / (bone ? 1 : ease);
      if (need > energy) { t.depth += force ? energy / need * d : 0; if (bone) t.bone += energy; t.energy += energy; return 0; }
      energy -= need; t.energy += need; if (bone) t.bone += need; t.depth += d;
    }
    return energy;
  }
  slash(a, b, t, spec, c, s, bx, by) {
    if (t.free || c.d < 1e-6) { t.free = true; return; }
    const nx = c.x / c.d, ny = c.y / c.d, depth = spec.r - c.d;
    const p = a.tip(s), last = t.trace[t.trace.length - 1], here = b.local(t.n, p[0] + nx * depth, p[1] + ny * depth);
    if (depth <= t.depth) { if (last && Math.hypot(here[0] - last[0], here[1] - last[1]) > 0.012 && depth > 0.001 && t.trace.length < 40) t.trace.push([...here, depth]); return; }
    const R = Rules.cut, v = a.speed(s), rx = v[0] - bx, ry = v[1] - by, into = -(rx * nx + ry * ny), k = a.give(s, nx, ny);
    let left = 0;
    if (into > R.slowest) {
      const [q0, q1] = [b.world(t.n, 0, 0), b.world(t.n, 0, 1)], front = nx * (q1[0] - q0[0]) + ny * (q1[1] - q0[1]);
      const boneAt = spec.bone ? spec.r - spec.bone.o * front - spec.bone.r : 9, sh = spec.shell;
      const ease = 1 + Rules.slice * Math.min(1, Math.abs(rx * a.dx + ry * a.dy) / (into + 1));
      left = this.dig(t, depth, into * into / (2 * k), ease, d => d < Rules.skin ? [R.skin] : d > boneAt ? [R.bone, true] : sh && d > sh.from && d < sh.to ? [sh.force, true] : [R.flesh]);
    }
    const after = left > 0 ? Math.sqrt(2 * left * k) : 0;
    if (into > after) { a.hit(s, nx, ny, (into - after) / k); b.v -= nx * (into - after) / k / 45; }
    if (depth > t.depth) a.shift(s, nx, ny, Math.min(0.03, depth - t.depth));
    if (t.depth > 0.001 && (!last || Math.hypot(here[0] - last[0], here[1] - last[1]) > 0.012) && t.trace.length < 40) t.trace.push([...here, t.depth]);
    else if (last) last[2] = Math.max(last[2], t.depth);
    if (spec.kind === 'head' && !t.rung && into > 3 && into * into / (2 * k) > 9) { t.rung = true; b.daze = Math.max(b.daze, 0.9); }
  }
  pierce(a, b, t, spec, q, bx, by) {
    const L = Rules.blade, e = b.world(t.n, ...t.hole), along = (e[0] - a.hx) * a.dx + (e[1] - a.hy) * a.dy, depth = L - along;
    if (depth < -0.002) { t.out = true; return; }
    // The blade stays in the hole it made.
    const off = -(e[0] - a.hx) * a.dy + (e[1] - a.hy) * a.dx, px = -a.dy, py = a.dx, s = clamp(along, 0.05, L);
    if (Math.abs(off) > 0.006) {
      const v = a.speed(s), slip = (v[0] - bx) * px + (v[1] - by) * py, k = a.give(s, px, py);
      if (slip * off < 0) a.hit(s, px, py, -slip / k);
      a.shift(s, px, py, clamp(off, -0.02, 0.02) * 0.6);
    }
    if (depth <= t.depth) return;
    const R = Rules.thrust, v = a.speed(L), into = (v[0] - bx) * a.dx + (v[1] - by) * a.dy, k = 1 / Rules.weight, sh = spec.shell;
    let left = 0;
    if (into > R.slowest) left = this.dig(t, depth, into * into / (2 * k), 1, d => {
      const x = e[0] + a.dx * d, y = e[1] + a.dy * d, u = this.deep(spec, q, x, y);
      if (u < 0) return d < 0.02 ? [R.skin] : [20];
      if (u < Rules.skin) return [R.skin];
      if (spec.bone) { const [, o] = b.local(t.n, x, y); if (Math.abs(o - spec.bone.o) < spec.bone.r) return [R.bone, true]; }
      return sh && u > sh.from && u < sh.to ? [sh.force, true] : [R.flesh];
    });
    const after = left > 0 ? Math.sqrt(2 * left * k) : 0;
    if (into > after) { a.hvx -= a.dx * (into - after) / k / Rules.weight; a.hvy -= a.dy * (into - after) / k / Rules.weight; b.v += a.dx * (into - after) / k / 45; }
    if (depth > t.depth) { const m = Math.min(0.03, depth - t.depth); a.hx -= a.dx * m; a.hy -= a.dy * m; }
  }
  /** Which nerves, tendons and vessels the steel is touching now. */
  find(a, b, t) {
    const spec = Body[t.n], [tx, ty] = a.tip(), back = t.kind === 'thrust' ? t.depth : Rules.blade - 0.07, len = b.length(t.n);
    for (const i of spec.inside) {
      if (t.found.includes(i)) continue;
      const [x, y] = b.world(t.n, i.t * len, i.o);
      if (apart(tx, ty, tx - a.dx * back, ty - a.dy * back, x, y) > i.r + 0.001) continue;
      t.found.push(i);
      const key = t.n + i.name;
      if (b.gone.has(key)) continue;
      b.gone.add(key);
      const l = spec.limb;
      if (i.arm) b.arms[l] *= 1 - i.arm;
      if (i.grip) b.grip[l] *= 1 - i.grip;
      if (i.leg) b.legs[l] *= 1 - i.leg;
      if (i.breath) b.lungs *= 1 - i.breath;
      if (i.bleed) { b.bleed += i.bleed; b.worst = !b.worst || i.bleed > b.worst.bleed ? i : b.worst; }
      if (i.dead) this.drop(b, i.say);
      t.told = false;
    }
    const breaks = spec.bone?.breaks;
    if (breaks && t.bone > breaks && !b.gone.has(t.n + 'bone')) {
      b.gone.add(t.n + 'bone'); t.broken = true; t.told = false;
      if (['upper', 'fore', 'hand'].includes(spec.kind)) b.arms[spec.limb] *= 0.1; else b.legs[spec.limb] *= 0.1;
    }
  }
  /** Writes the wound down, once the blade has stopped going deeper. It can be added to while the blade is still in. */
  report(a, b, t) {
    if (t.told && t.depth <= t.toldDepth + 0.004) return;
    const spec = Body[t.n], cm = t.depth * 100, first = !t.wound;
    if (t.depth < 0.0015) { if (first && t.speed > 2.5 && !t.told) this.tell({ type: 'tap', on: b.who, part: spec.label, speed: t.speed }); t.told = true; t.toldDepth = t.depth; return; }
    const w = t.wound ??= { n: t.n, kind: t.kind, hole: t.hole, trace: t.trace, part: spec.label, speed: t.speed, angle: t.angle, at: t.at, by: a.who, on: b.who, time: this.time, bled: 0, weak: 0 };
    w.depth = t.depth; w.energy = t.energy; w.broken = t.broken; w.found = t.found.map(i => i.say);
    if (t.kind === 'thrust') w.dir = (() => { const p = b.local(t.n, ...a.tip()); return [p[0] - t.hole[0], p[1] - t.hole[1]]; })();
    // Any cut bleeds and weakens a little, more the deeper it is.
    const bled = 0.0012 * Math.pow(cm, 1.3) * (t.kind === 'thrust' ? 0.35 : 1), weak = Math.min(0.5, 0.045 * cm * (t.kind === 'thrust' ? 0.4 : 1));
    b.bleed += Math.max(0, bled - w.bled); w.bled = Math.max(bled, w.bled);
    const more = (1 - weak) / (1 - w.weak);
    if (['upper', 'fore', 'hand'].includes(spec.kind)) b.arms[spec.limb] *= more; else if (['thigh', 'shin', 'foot'].includes(spec.kind)) b.legs[spec.limb] *= more;
    w.weak = weak; t.told = true; t.toldDepth = t.depth;
    if (first) b.wounds.push(w);
    this.tell({ type: 'wound', wound: w, first });
  }
  /** Bleeding, changing hands, falling over. */
  suffer(f, dt) {
    if (f.down) return;
    f.blood = Math.max(0, f.blood - f.bleed * dt);
    if (f.blood <= Rules.faint) return this.drop(f, f.worst ? f.worst.say.split(',')[0] : 'bled out');
    if (f.armPower(f.arm) < Rules.uselessArm) {
      const other = 1 - f.arm;
      if (f.armPower(other) < Rules.uselessArm) return this.drop(f, 'can’t hold a sword any more');
      f.arm = other; f.swap = Rules.swapTime;
      this.tell({ type: 'swap', on: f.who });
    }
  }
  drop(f, cause) { if (f.down) return; f.down = true; f.cause = cause; this.tell({ type: 'down', on: f.who, cause }); }
}

/* What makes a bot good. late: seconds behind what it sees. sloppy: metres off. eager: seconds between attacks. quick: how fast it moves its aim.
   cover: how often it moves its blade between itself and wherever theirs could come from.
   evade: how often it springs back from a strike. parry, riposte: how often it does.
   open: how much it prefers an uncovered target. wise: how much it prefers the attacks that work best. arm: how strong it is. */
const Levels = [
  { late: 0.34, sloppy: 0.16, eager: 2.1, quick: 13, cover: 0.1, evade: 0.05, parry: 0.4, riposte: 0.15, open: 0.3, wise: -2, arm: 0.6 },
  { late: 0.2, sloppy: 0.07, eager: 1.1, quick: 24, cover: 0.6, evade: 0.35, parry: 0.8, riposte: 0.5, open: 0.8, wise: 0.6, arm: 0.85 },
  { late: 0.03, sloppy: 0.02, eager: 1, quick: 34, cover: 1, evade: 0.3, parry: 0.95, riposte: 0.85, open: 0.4, wise: 7, arm: 1 },
];
/** Plays a fighter through the same inputs as a person: a point to aim at, steps, hand height and a lunge. */
class Bot {
  constructor(duel, who, level = 1, seed = 7) {
    Object.assign(this, { duel, me: duel.fighters[who], foe: duel.fighters[1 - who], level, state: 'wait', left: 0.8, seed, seen: [], ax: 0, ay: 1.3, hold: 0, plan: null });
    Object.assign(this, Levels[level]);
    this.me.build = this.arm; this.sway = this.rnd() * 6;
    this.ax = this.me.x + this.me.face * 1.3;
  }
  rnd() { this.seed = (this.seed * 48271) % 2147483647; return this.seed / 2147483647; }
  hand(h) { const m = this.me; return [m.sx + m.face * (0.34 - 0.08 * Math.max(0, h)), m.sy - 0.18 + 0.48 * Math.max(0, h) + 0.22 * Math.min(0, h)]; }
  think(dt) {
    const m = this.me, f = this.foe, k = m.face, i = m.input;
    this.seen.push({ t: this.duel.time, hx: f.hx, hy: f.hy, hvx: f.hvx, hvy: f.hvy, a: f.a, w: f.w, x: f.x, sx: f.sx, sy: f.sy });
    while (this.seen.length > 1 && this.seen[1].t <= this.duel.time - this.late) this.seen.shift();
    const o = this.seen[0], gap = (o.x - m.x) * k;
    this.left -= dt; this.hold -= dt; i.lunge = false;
    if (f.down || m.down) { i.move = f.down ? -k * 0.4 : 0; [i.x, i.y, i.high] = [m.x + k * 1.2, 0.6, 0]; return; }
    // Hurt? Get away first.
    if (m.wounds.length > (this.sore || 0)) { this.sore = m.wounds.length; if (this.state !== 'go') { this.state = 'back'; this.left = 0.45; } }
    const plain = { x: 1.34, y: 1.36 + 0.07 * Math.sin(this.duel.time * 2.1), high: 0 };
    this.look = (this.look || 0) - dt;
    if (this.look <= 0) {
      this.look = 0.12;
      // A point held in line keeps people away by itself. Only leave it when their blade is drawn back to swing.
      const drawn = Math.abs(turn(o.a - (k > 0 ? Math.PI : 0))) > 0.7;
      if (gap > 2.5 || !drawn) this.stance = null;
      else if (this.rnd() < this.cover * 0.6) { const c = this.block(o, this.swings(o), 0.15); this.stance = c && { x: (c.x - m.x) * k, y: c.y, high: c.high }; }
    }
    const guard = () => { const g = this.stance || plain; this.go(m.x + k * g.x, g.y, g.high, dt, !!this.stance); };

    // Is their blade about to be where I am?
    if (this.state !== 'go') {
      const danger = this.danger(o);
      if (danger && !this.alarm && gap > 1 && this.rnd() < this.evade) this.spring = 0.12;
      this.alarm = danger;
      if (danger && this.hold <= 0 && this.rnd() < this.parry) { const p = this.block(o, [0.05, 0.11, 0.17, 0.23].map(t => this.later(o, t + this.late * 0.6)), 0.45); this.hold = 0.16; if (p) { this.shield = p; this.state = 'parry'; this.left = 0.2; } }
      else if (danger && this.hold <= 0) this.hold = 0.16;
    }
    const tired = m.breath < 0.3;
    if (this.state === 'parry') {
      const p = this.shield; this.go(p.x, p.y, p.high, dt, true); i.move = gap < 1.9 ? -k : 0;
      if (this.left <= 0) {
        // They're open now: strike straight back, if there's the nerve for it.
        if (gap < 2 && !tired && this.rnd() < this.riposte) { this.plan = this.choose(o, true); this.state = 'go'; this.left = 0.3; i.lunge = gap > 1.5; }
        else { this.state = 'wait'; this.left = this.eager * 0.5; }
      }
    } else if (this.state === 'wait') {
      guard();
      const want = tired ? 2.5 : 2.05 + 0.2 * Math.sin(this.duel.time * 1.3 + this.sway);
      i.move = clamp((gap - want) * 4, -1, 1) * k;
      if (this.left <= 0 && !tired) { this.plan = this.choose(o); this.state = 'ready'; this.left = 0.75; }
    } else if (this.state === 'ready') {
      const p = this.plan, ahead = p.near ? Math.max(0, (o.x - o.hx) * k - 0.12) : 0, near = (p.thrust ? 2.05 : 1.95) + ahead;
      if (p.thrust) this.go(o.x - k * 0.5, lerp(1.3, p.y, 0.7), 0, dt); else if (p.up) this.go(m.x + k * 0.55, 0.12, 0, dt); else this.go(m.x + k * 0.12, 2.35, 1, dt);
      i.move = gap > near ? k : 0;
      if ((gap < near + 0.12 && this.left < 0.5) || this.left <= 0) {
        if (gap > near + 0.35) { this.state = 'wait'; this.left = 0.25; } else { this.state = 'go'; this.left = p.thrust ? 0.3 : 0.34; i.lunge = gap - ahead > 1.5; }
      }
    } else if (this.state === 'go') {
      const p = this.plan;
      if (p.thrust) this.go(o.x + k * 0.35, p.y + (p.y - m.hy) * 0.25, 0, dt, true);
      else this.go((p.near ? o.hx + k * 0.1 : o.x) - k * (p.up ? 0.15 : 0.05), p.up ? p.y + 0.95 : p.y - 0.95, p.up ? 0 : 0.2, dt, true);
      i.move = p.near ? 0 : gap > 1.35 ? k : gap < 1.1 ? -k : 0;
      if (this.left <= 0) { this.state = 'back'; this.left = 0.5; }
    } else {
      guard(); i.move = -k;
      if (this.left <= 0) { this.state = 'wait'; this.left = this.eager * (0.4 + this.rnd()); }
    }
    this.spring = (this.spring || 0) - dt;
    if (this.spring > 0 && this.state !== 'go') { i.move = -k; i.lunge = true; }
  }
  /** Moves the aim like a hand on a mouse: quick, not instant. */
  go(x, y, high, dt, fast) {
    const i = this.me.input, k = 1 - Math.exp(-dt * (fast ? this.quick : Math.min(13, this.quick * 0.7)));
    this.ax += (x - this.ax) * k; this.ay += (y - this.ay) * k;
    i.x = this.ax; i.y = this.ay; i.high = high;
  }
  later(o, t) { const x = o.hx + o.hvx * t, y = o.hy + o.hvy * t, a = o.a + o.w * t; return [x, y, x + Math.cos(a) * Rules.blade, y + Math.sin(a) * Rules.blade]; }
  danger(o) {
    const m = this.me, fast = Math.hypot(o.hvx, o.hvy) + Math.abs(o.w) * 0.8;
    if (fast < 2.6) return false;
    for (const t of [0.05, 0.11, 0.17, 0.23]) {
      const b = this.later(o, t + this.late * 0.6);
      if (nearest(...b, m.x, 0.5, m.sx, m.sy + 0.33).d < 0.2 || nearest(...b, m.sx, m.sy, m.hx, m.hy).d < 0.07) return true;
    }
    return false;
  }
  /** Where their blade would go if they struck at me right now, from where it is. */
  swings(o) {
    const m = this.me, to = Math.atan2(1.2 - o.hy, m.x - o.hx), by = turn(to - o.a);
    return [0.35, 0.6, 0.8, 1].map(u => { const a = o.a + by * u, x = o.hx - m.face * 0.7 * u, y = lerp(o.hy, 1.35, u * 0.6); return [x, y, x + Math.cos(a) * Rules.blade, y + Math.sin(a) * Rules.blade]; });
  }
  /** Tries a fan of blade positions and takes the one that meets theirs nearest my hilt, with the least turning. */
  block(o, theirs, effort) {
    const m = this.me, k = m.face, mine = k > 0 ? m.a : turn(Math.PI - m.a);
    let best = null;
    for (const high of [-1, 0, 1]) {
      const [x, y] = this.hand(high);
      for (let g = -75; g <= 120; g += 15) {
        const r = g * Math.PI / 180, tx = x + k * Math.cos(r) * Rules.blade, ty = y + Math.sin(r) * Rules.blade;
        let score = -effort * Math.abs(turn(r - mine)) - 0.2 * Math.abs(high - m.height) + (Math.abs(g) < 40 ? 0.15 : 0);
        for (const b of theirs) { const c = cross(x, y, tx, ty, ...b); if (c) { score += 2 - 1.2 * c.t; break; } }
        if (!best || score > best.score) best = { score, x: tx + (this.rnd() - 0.5) * this.sloppy * 2, y: ty + (this.rnd() - 0.5) * this.sloppy * 2, high };
      }
    }
    return best.score > 0.3 ? best : null;
  }
  /** Picks a target their blade isn't covering. */
  choose(o, back) {
    const m = this.me, foe = this.later(o, 0), miss = () => (this.rnd() - 0.5) * this.sloppy * 2, hand = o.hy;
    // good: wins less losses when a bot did nothing else, over 100 fights against the medium one.
    const all = [
      { y: 1.62, thrust: true, good: 0.39 }, { y: 1.28, thrust: true, good: 0.29 }, { y: 0.98, thrust: true, good: 0.28 }, { y: 0.72, thrust: true, good: -0.22 },
      { y: 1.6, good: 0.08 }, { y: hand, near: true, good: 0.24 }, { y: 0.7, good: -0.09 }, { y: 0.45, good: 0.06 }, { y: hand, up: true, near: true, good: -0.09 }, { y: 1.0, up: true, good: -0.17 },
    ];
    let best = null;
    for (const p of back ? all.slice(0, 4) : all) {
      const open = !cross(m.hx, m.hy, o.x, p.y, ...foe), score = this.rnd() + (open ? this.open : 0) + this.wise * p.good;
      if (!best || score > best.score) best = { ...p, y: p.y + miss(), score };
    }
    return best;
  }
}

root.Sword = { Rules, Body, Kinds, Fighter, Duel, Bot, Levels, clamp, lerp, nearest };
})(typeof module !== 'undefined' ? module.exports : window);
