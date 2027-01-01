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
  push: 170, twist: 22, brace: 2.2, /* an arm being forced back holds this much more than it can pull */ reach: 0.565, fold: 0.18, upper: 0.3, lower: 0.27,
  // Getting about.
  walk: 1.5, back: 1.35, lungeSpeed: 3.3, lungeTime: 0.26, lungeWait: 0.9, room: 4, apart: 0.8,
  // Breath, in joules of swinging.
  breath: 900, rest: 100, lungeCost: 55,
  // What it takes to go one metre further in, by what's in the way (newtons).
  cut: { skin: 2500, flesh: 600, bone: 4200, slowest: 3.5 },
  thrust: { skin: 300, flesh: 140, bone: 6500, slowest: 0.5 },
  slice: 1.3, // drawing the edge along while it bites makes flesh this much easier to cut
  // pry: how well a stuck blade works as a lever, as metres times the hold (newton-metres before it turns in the wound).
  // A wound holds on to the blade: newtons per metre of blade in it, and what a bitten bone adds (all of it after `bite` joules).
  grip: { thrust: 3000, cut: 2500, bone: 1300, bite: 9, stuck: 90, arm: 260, pry: 0.45 },
  // A flick of the mouse, once the blade is stuck: faster than `from` (m/s) it wrenches, `per` newtons for each m/s more, at most `most`.
  // Every `loosen` newton-seconds of it halves the hold, then thirds it, and so on.
  flick: { from: 4, per: 170, most: 1000, over: 0.06, loosen: 45, cost: 0.55, tear: 0.0011 },
  // The shield, on the other arm: half its height, how far out it's held, its weight, how hard the arm holds it there, how long it takes to raise,
  // the breath it costs to hold (a second) and to block (times the blow's energy), how much slower it makes your feet and weaker your sword arm,
  // since you can't turn your shoulders into a blow behind it. Below `winded` breath the arm drops, until you've got some back.
  shield: { half: 0.27, out: 0.36, weight: 3, hold: 330, raise: 0.16, cost: 150, slow: 0.45, block: 2, hinder: 0.4, winded: 0.12 },
  // Legs and arms. ground: how hard a planted foot resists. knee, elbow: newton-metres the wrong way before it breaks,
  // if a blow or a blade is behind it (at least `felt` newton-seconds of late): nobody breaks a knee by stepping back.
  thigh: 0.44, shin: 0.43, ground: 180, legs: 650, armRest: 130, knee: 55, elbow: 75, felt: 12, body: 45,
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

/* The skeleton: hip, neck, head, then elbow and wrist (right, left), knee and ankle (front, back). What each weighs, in kilograms.
   Standing, the hip, neck and head go where the player walks and the sword arm goes where the sword is. The rest are pulled into place
   by muscles that are only so strong, so a blow or a stuck blade can move them. Fallen, nothing is held up any more. */
const Joints = [30, 25, 5, 2, 1.2, 2, 1.2, 4.5, 3, 4.5, 3];
const HIP = 0, NECK = 1, HEAD = 2, ELBOW = [3, 5], WRIST = [4, 6], KNEE = [7, 9], ANKLE = [8, 10];
const Trunk = 0.53, Skull = 0.2, Shoulder = 0.46 / Trunk;
/* Where each body part starts and ends: a share of the way from one joint to another. */
const Ends = [
  [[NECK, HEAD, 0.85], [NECK, HEAD, 1.125]], [[NECK, HEAD, 0], [NECK, HEAD, 0.5]], [[HIP, NECK, 0.453], [HIP, NECK, 0.849]], [[HIP, NECK, 0], [HIP, NECK, 0.377]],
  ...[0, 1].flatMap(i => [[[HIP, NECK, Shoulder], [ELBOW[i], ELBOW[i], 0]], [[ELBOW[i], ELBOW[i], 0], [WRIST[i], WRIST[i], 0]], [[WRIST[i], WRIST[i], 0], [WRIST[i], WRIST[i], 0]]]),
  ...[0, 1].flatMap(i => [[[HIP, HIP, 0], [KNEE[i], KNEE[i], 0]], [[KNEE[i], KNEE[i], 0], [ANKLE[i], ANKLE[i], 0]], [[ANKLE[i], ANKLE[i], 0], [ANKLE[i], ANKLE[i], 0]]]),
];
/* How far joints bend, in radians from straight, the natural way being positive. `way`: which way round that is, facing right.
   Pushed past the end they resist like a stiff spring for `Give` more, then not at all: that's as far as they go.
   A knee or an elbow breaks if holding it there takes more than it can bear, and then it bends the wrong way too, down to `Broken`. */
const Give = 0.08, Broken = -2.1;
const Bends = [
  ...[0, 1].map(i => ({ from: [HIP, KNEE[i]], to: [KNEE[i], ANKLE[i]], way: -1, least: 0, most: 2.5, stiff: 1500, breaks: 'knee', limb: i, name: ['front', 'back'][i] + ' knee' })),
  ...[0, 1].map(i => ({ from: ['shoulder', ELBOW[i]], to: [ELBOW[i], WRIST[i]], way: 1, least: 0, most: 2.5, stiff: 1500, breaks: 'elbow', limb: i, name: ['right', 'left'][i] + ' elbow' })),
  ...[0, 1].map(i => ({ from: [NECK, HIP], to: [HIP, KNEE[i]], way: 1, least: -0.45, most: 2.1, stiff: 900 })),
  ...[0, 1].map(i => ({ from: [NECK, HIP], to: ['shoulder', ELBOW[i]], way: 1, least: -1.1, most: 3.1, stiff: 500 })),
  { from: [HIP, NECK], to: [NECK, HEAD], way: 1, least: -0.6, most: 0.6, stiff: 400 },
];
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

const Idle = () => ({ x: 0, y: 1.3, move: 0, high: 0, lunge: false, shield: false, time: 1 }); // time: how fast this world runs for whoever holds the mouse, so that slow motion doesn't turn every move into a flick

class Fighter {
  constructor(who, x, face) {
    Object.assign(this, { who, x, face, v: 0, height: 0, lean: 0.08, low: 0, lunge: 0, lungeWait: 0, lungeWay: 1,
      blood: 1, bleed: 0, breath: 1, lungs: 1, arms: [1, 1], grip: [1, 1], legs: [1, 1], arm: 0, swap: 0, daze: 0, holds: 1, build: 1,
      down: false, cause: '', time: 0, broken: new Set(), handled: [0, 0, 0, 0], strain: 0, raised: 0, shieldTurn: face > 0 ? 0 : Math.PI, shieldLost: false,
      stuck: null, flickX: 0, flickY: 0, burst: 0, burstX: 0, burstY: 0 });
    this.input = Idle(); this.input.x = x + face * 1.3;
    this.feet = [0.36, -0.34].map(o => ({ x: x + face * o, y: 0.035, from: 0, t: 1 }));
    this.parts = Body.map(() => ({ ax: 0, ay: 0, bx: 0, by: 0 }));
    this.wounds = []; this.gone = new Set(); this.touch = new Map();
    this.joints = Joints.map(() => ({ x: 0, y: 0, vx: 0, vy: 0, ox: 0, oy: 0, to: { x: 0, y: 0, vx: 0, vy: 0, ax: 0, ay: 0 } }));
    this.sx = x + face * 0.037; this.sy = 1.343;
    this.hx = this.sx + face * 0.3; this.hy = this.sy - 0.2; this.hvx = this.hvy = 0;
    this.a = face > 0 ? 0.15 : Math.PI - 0.15; this.w = 0;
    this.last = null; this.settle();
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
    return this.build * (1 - Rules.shield.hinder * this.raised) * this.armPower(this.arm) * (this.arm ? 0.8 : 1) * tired * pale * (this.daze > 0 ? 0.35 : 1) * (this.swap > 0 ? 0.12 : 1);
  }
  get kneeling() { return Math.min(...this.legs) < Rules.uselessLeg; }
  get pace() {
    const [a, b] = this.legs;
    return (Math.max(a, b) < Rules.uselessLeg ? 0.12 : this.kneeling ? 0.35 : 0.3 + 0.35 * (a + b)) * clamp((this.blood - 0.4) / 0.35, 0.4, 1) * (this.daze > 0 ? 0.5 : 1);
  }

  get canShield() { return !this.down && !this.puffed && !this.shieldLost && this.arm === 0 && this.armPower(1) >= Rules.uselessArm; }
  /** Legs and body: where the player walks, and the lunge. */
  walk(dt) {
    const i = this.input, k = this.face;
    this.time += dt; this.lungeWait -= dt; this.lunge -= dt; this.daze -= dt; this.swap -= dt; for (let n = 0; n < 4; n++) this.handled[n] *= 1 - dt * 12;
    if (this.down) { this.x = this.joints[HIP].x; return; }
    let want = this.down ? 0 : i.move * (i.move * k > 0 ? Rules.walk : Rules.back) * this.pace * (1 - Rules.shield.slow * this.raised);
    if (i.lunge && !this.down && this.lungeWait <= 0 && !this.kneeling && this.breath > 0.1) {
      this.lunge = Rules.lungeTime; this.lungeWait = Rules.lungeWait; this.lungeWay = i.move * k < 0 ? -k : k; this.breath -= Rules.lungeCost / Rules.breath;
    }
    i.lunge = false;
    if (this.lunge > 0) want = this.lungeWay * Rules.lungeSpeed * this.pace;
    // With the blade stuck in somebody, stepping away only pulls as hard as feet can push.
    const quick = this.stuck ? 5.5 : this.lunge > 0 ? 40 : 14;
    this.v += clamp(want - this.v, -dt * quick, dt * quick);
    this.x = clamp(this.x + this.v * dt, -Rules.room, Rules.room);
    const ease = 1 - Math.exp(-dt * 9);
    this.height += (clamp(i.high, -1, 1) - this.height) * (1 - Math.exp(-dt * 14));
    this.low += ((this.kneeling ? 1 : 0) - this.low) * ease;
    this.lean += ((this.lunge > 0 && this.lungeWay === k ? 0.42 : 0.08 + 0.05 * this.v * k) - this.lean) * ease;
    this.holds = Math.min(1, this.holds + dt / 0.35);
    this.raised = clamp(this.raised + (i.shield && this.canShield ? dt : -dt) / Rules.shield.raise, 0, 1);
    this.puffed = this.breath < (this.puffed ? 0.35 : Rules.shield.winded);
    if (this.raised > 0.5) this.breath = Math.max(0, this.breath - Rules.shield.cost * dt / Rules.breath);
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
    this.flicks(dt, power);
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
      const oo = clamp(o, Rules.fold, Rules.reach - 0.01); [hx, hy] = this.within(this.sx + ox / o * oo, this.sy + oy / o * oo);
      const hurt = 1 - this.armPower(this.arm), shake = (hurt * 0.1 + Math.max(0, 0.3 - this.breath) * 0.12) * Math.sin(this.time * 31 + 1.7 * Math.sin(this.time * 17));
      const aim = Math.hypot(i.x - hx, i.y - hy) > 0.12 ? Math.atan2(i.y - hy, i.x - hx) + shake * k : this.a;
      // Go as fast as still allows stopping there in time.
      const acc = Rules.push * power / Rules.weight + 1, ex = hx - this.hx, ey = hy - this.hy, e = Math.hypot(ex, ey) || 1e-9;
      const v = Math.min(e * 26, Math.sqrt(1.5 * acc * e));
      let fx = (this.v + ex / e * v - this.hvx) / 0.012, fy = (ey / e * v - this.hvy) / 0.012;
      const f = Math.hypot(fx, fy), most = acc * (fx * (this.hvx - this.v) + fy * this.hvy < -0.2 * f ? Rules.brace : 1); if (f > most) { fx *= most / f; fy *= most / f; }
      // Angles are measured so that the join is down behind the back: the blade always comes round the front.
      const round = a => { const b = turn(k > 0 ? a : Math.PI - a); return (b < -2.3 ? b + Math.PI * 2 : b) * k; };
      const spin = Rules.twist * power / Rules.swing + 1, ea = round(aim) - round(this.a);
      const w = Math.sign(ea) * Math.min(Math.abs(ea) * 30, Math.sqrt(1.5 * spin * Math.abs(ea)));
      let fw = (w - this.w) / 0.012; const can = spin * (fw * this.w < 0 ? Rules.brace : 1); fw = clamp(fw, -can, can);
      this.hvx += fx * dt; this.hvy += fy * dt; this.w += fw * dt;
      const work = (Math.abs(fx * (this.hvx - this.v) + fy * this.hvy) * Rules.weight + Math.abs(fw * this.w) * Rules.swing) * dt;
      this.breath = clamp(this.breath + (Rules.rest * this.lungs * dt - work) / Rules.breath, 0, 1);
    }
    this.hx += this.hvx * dt; this.hy += this.hvy * dt; this.a = turn(this.a + this.w * dt);
    this.hold();
  }
  /** Once the blade is stuck, quick movements of the mouse turn into bursts of force on it. */
  flicks(dt, power) {
    const i = this.input, F = Rules.flick, l = this.last;
    this.flickX += l ? i.x - l[0] - this.v * dt : 0; this.flickY += l ? i.y - l[1] : 0; this.last = [i.x, i.y];
    const fade = Math.exp(-dt / F.over); this.flickX *= fade; this.flickY *= fade;
    const far = Math.hypot(this.flickX, this.flickY) || 1, speed = far / F.over * i.time;
    this.burst = this.stuck?.t.wedged && !this.down ? clamp((speed - F.from) * F.per, 0, F.most) * Math.sqrt(power) : 0;
    if (this.burst > 0) {
      this.burstX = this.flickX / far; this.burstY = this.flickY / far;
      this.breath = Math.max(0, this.breath - this.burst * dt * F.cost / Rules.breath);
    }
  }
  /** The hand can't leave the arm, nor fold right back into the shoulder. */
  hold() {
    if (this.down) return;
    if (!this.stuck) {
      const [x, y] = this.within(this.hx, this.hy), dx = x - this.hx, dy = y - this.hy, l = Math.hypot(dx, dy), far = Math.hypot(this.hx - this.sx, this.hy - this.sy);
      if (l > 1e-6 && far > Rules.fold && far < Rules.reach) { const nx = dx / l, ny = dy / l, v = (this.hvx - this.v) * nx + this.hvy * ny; this.hx = x; this.hy = y; if (v < 0) { this.hvx -= nx * v; this.hvy -= ny * v; } }
    }
    const x = this.hx - this.sx, y = this.hy - this.sy, d = Math.hypot(x, y) || 1e-6, to = clamp(d, Rules.fold, Rules.reach);
    if (d !== to) {
      const nx = x / d, ny = y / d, v = (this.hvx - this.v) * nx + this.hvy * ny;
      // A hand on a stuck sword stays put. It's the body that's held back.
      if (this.stuck && d > to) { const m = clamp((d - to) * nx, -0.02, 0.02); this.x += m; this.sx += m; } else { this.hx = this.sx + nx * to; this.hy = this.sy + ny * to; }
      if (v * (d - to) > 0) {
        // Arm at full stretch: the hand and the body pull on each other.
        // Through a blade that's stuck, only as hard as an arm can.
        const j = clamp(v / (1 / Rules.weight + nx * nx / Rules.body), this.stuck ? -Rules.grip.arm * Rules.step : -Infinity, this.stuck ? Rules.grip.arm * Rules.step : Infinity);
        this.hvx -= nx * j / Rules.weight; this.hvy -= ny * j / Rules.weight; this.v += nx * j / Rules.body;
      }
    }
  }

  // --- The skeleton ---
  spot(j) { if (j !== 'shoulder') return this.joints[j]; const a = this.joints[HIP], b = this.joints[NECK]; return { x: lerp(a.x, b.x, Shoulder), y: lerp(a.y, b.y, Shoulder), vx: lerp(a.vx, b.vx, Shoulder), vy: lerp(a.vy, b.vy, Shoulder) }; }
  /** Does this joint simply go where it's put? */
  led(j) { return !this.down && (j <= HEAD || (this.holds >= 1 && (j === ELBOW[this.arm] || j === WRIST[this.arm]))); }
  weight(j) { return Joints[j] + (j === WRIST[1] && !this.shieldLost ? Rules.shield.weight : 0); }
  /** Has this limb nothing left to pull with? */
  slack(j) {
    if (this.down) return true;
    const arm = ELBOW.indexOf(j) + WRIST.indexOf(j) + 1, leg = KNEE.indexOf(j) + ANKLE.indexOf(j) + 1;
    return j < 7 ? this.armPower(arm) < Rules.uselessArm : this.broken.has(['front', 'back'][leg] + ' knee');
  }
  /** One step of every joint: where it's meant to be, what pulls it there, how far it may bend. */
  limbs(dt) {
    const k = this.face, P = this.joints;
    if (!this.down) this.stance(dt);
    for (const p of P) { p.ox = p.x; p.oy = p.y; }
    for (const b of Bends) this.bends(b, dt);
    for (let j = 0; j < P.length; j++) {
      const p = P[j], t = p.to;
      if (this.led(j)) { p.x = t.x; p.y = t.y; continue; }
      if (this.slack(j)) { p.vy -= 9.8 * dt; p.vx *= 1 - dt * 0.8; p.vy *= 1 - dt * 0.8; }
      else {
        // Muscle: goes along with the movement by itself, and holds against anything else only as hard as it can.
        const m = this.weight(j), shield = j === WRIST[1] && this.raised > 0;
        const most = (j >= 7 ? (j === ANKLE[0] || j === ANKLE[1] ? Rules.ground : Rules.legs) * (0.4 + 0.6 * this.legs[j >= 9 ? 1 : 0]) : shield ? Rules.shield.hold * Math.sqrt(this.armPower(1)) * (0.4 + 0.6 * Math.min(1, this.breath / 0.3)) : Rules.armRest) / m;
        let ax = 4900 * (t.x - p.x) + 140 * (t.vx - p.vx), ay = 4900 * (t.y - p.y) + 140 * (t.vy - p.vy); const a = Math.hypot(ax, ay);
        if (a > most) { ax *= most / a; ay *= most / a; }
        p.vx += (ax + t.ax) * dt; p.vy += (ay + t.ay) * dt;
      }
      p.x += p.vx * dt; p.y += p.vy * dt;
    }
    // Bones keep their length.
    for (let n = 0; n < 6; n++) {
      if (this.down) { this.bone(HIP, NECK, Trunk); this.bone(NECK, HEAD, Skull); }
      for (let i = 0; i < 2; i++) {
        this.bone(HIP, KNEE[i], Rules.thigh); this.bone(KNEE[i], ANKLE[i], Rules.shin);
        if (this.down || i !== this.arm || this.holds < 1) { this.bone('shoulder', ELBOW[i], Rules.upper); this.bone(ELBOW[i], WRIST[i], Rules.lower); }
      }
      for (let j = 0; j < P.length; j++) if (!this.led(j)) { const p = P[j], low = j === HIP || j === NECK ? 0.12 : j === HEAD ? 0.09 : j >= 7 ? 0.075 : 0.045; if (p.y < low) { p.y = low; p.x += (p.ox - p.x) * 0.25; } }
    }
    if (!this.down && this.holds < 1) for (const j of [ELBOW[this.arm], WRIST[this.arm]]) { const u = this.holds * this.holds * (3 - 2 * this.holds); P[j].x = lerp(P[j].x, P[j].to.x, u); P[j].y = lerp(P[j].y, P[j].to.y, u); }
    this.stops();
    for (const p of P) { p.vx = clamp((p.x - p.ox) / dt, -14, 14); p.vy = clamp((p.y - p.oy) / dt, -14, 14); }
    this.place();
  }
  /** The last word, from the body outward: every bone its length, and no joint further than it goes. */
  stops() {
    const P = this.joints, turned = (b, length) => {
      const c = b.to[1]; if (this.led(c)) return;
      const least = (b.breaks && this.broken.has(b.name) ? Broken : b.least) - Give, angle = this.angle(b), past = clamp(angle, least, b.most + Give) - angle;
      const o = this.spot(b.to[0]), p = P[c], t = Math.atan2(p.y - o.y, p.x - o.x) + past * b.way * this.face, x = o.x + Math.cos(t) * length, y = o.y + Math.sin(t) * length;
      const dx = x - p.x, dy = y - p.y; p.x = x; p.y = y;
      const next = c === KNEE[0] || c === KNEE[1] || c === ELBOW[0] || c === ELBOW[1] ? P[c + 1] : null; if (next && !this.led(c + 1)) { next.x += dx; next.y += dy; }
    };
    turned(Bends[8], Skull);
    for (let i = 0; i < 2; i++) { turned(Bends[4 + i], Rules.thigh); turned(Bends[i], Rules.shin); turned(Bends[6 + i], Rules.upper); turned(Bends[2 + i], Rules.lower); }
  }
  /** Where a hand can really be: no further than the arm, no nearer than it folds, and not behind the back. */
  within(x, y) {
    const S = Bends[6], dx = x - this.sx, dy = y - this.sy, d = Math.hypot(dx, dy) || 1e-6, to = clamp(d, Rules.fold, Rules.reach), k = this.face;
    // From straight down along the body, forwards. The upper arm lies `fold` behind the hand.
    const at = Math.atan2(dx * k, -dy) + this.lean, fold = Math.acos(clamp((Rules.upper ** 2 + to ** 2 - Rules.lower ** 2) / (2 * Rules.upper * to), -1, 1));
    const low = S.least + fold + 0.02, high = S.most + fold - 0.02, mid = (low + high) / 2, a = clamp(mid + turn(at - mid), low, high) - this.lean;
    return [this.sx + Math.sin(a) * k * to, this.sy - Math.cos(a) * to];
  }
  bone(i, j, length) {
    const a = this.spot(i), b = this.spot(j), dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || 1e-9;
    const wa = i === 'shoulder' ? (this.down ? 1 / 27 : 0) : this.led(i) ? 0 : 1 / this.weight(i), wb = this.led(j) ? 0 : 1 / this.weight(j), w = wa + wb;
    if (!w) return;
    const m = (d - length) / d / w, mx = dx * m, my = dy * m;
    if (wa) for (const [q, u] of i === 'shoulder' ? [[HIP, 1 - Shoulder], [NECK, Shoulder]] : [[i, 1]]) { this.joints[q].x += mx * wa * u; this.joints[q].y += my * wa * u; }
    this.joints[j].x -= mx * wb; this.joints[j].y -= my * wb;
  }
  /** How far a joint is bent, the natural way being positive. */
  angle(b) {
    const [a1, a2] = b.from.map(j => this.spot(j)), [c1, c2] = b.to.map(j => this.spot(j)), mid = (b.least + b.most) / 2;
    return mid + turn(b.way * this.face * (Math.atan2(c2.y - c1.y, c2.x - c1.x) - Math.atan2(a2.y - a1.y, a2.x - a1.x)) - mid);
  }
  bends(b, dt) {
    const c = b.to[1], broken = b.breaks && this.broken.has(b.name);
    if (this.led(c)) return;
    const angle = this.angle(b), least = broken ? Broken : b.least, past = angle < least ? least - angle : angle > b.most ? b.most - angle : 0;
    if (!past) return;
    const [a1, a2] = b.from.map(j => this.spot(j)), [c1, c2] = b.to.map(j => this.spot(j)), stiff = b.stiff;
    const ax = a2.x - a1.x, ay = a2.y - a1.y, cx = c2.x - c1.x, cy = c2.y - c1.y, la = ax * ax + ay * ay || 1e-6, lc = cx * cx + cy * cy || 1e-6;
    const turning = b.way * this.face * ((cx * (c2.vy - c1.vy) - cy * (c2.vx - c1.vx)) / lc - (ax * (a2.vy - a1.vy) - ay * (a2.vx - a1.vx)) / la);
    if (b.breaks && !broken && past > 0 && past * stiff > Rules[b.breaks] && this.handled[(b.breaks === 'knee' ? 2 : 0) + b.limb] > Rules.felt) { this.snap(b, past * stiff); return; }
    let force = stiff * past - 0.02 * stiff * turning;
    if (force * past < 0) force = 0;
    force *= b.way * this.face * dt;
    // The same twist on both bones, the opposite way round.
    const push = (j, x, y) => { if (j === 'shoulder') j = NECK; if (this.led(j)) return; const p = this.joints[j], m = this.weight(j); p.vx += x / m; p.vy += y / m; };
    const fx = -cy / lc * force, fy = cx / lc * force, gx = -ay / la * force, gy = ax / la * force;
    push(c, fx, fy); push(b.from[0], gx, gy); push(b.to[0], -fx - gx, -fy - gy);
  }
  snap(b, force) {
    this.broken.add(b.name); this.snapped = { name: b.name, force, joint: b.to[0] };
    if (b.breaks === 'knee') this.legs[b.limb] *= 0.05; else this.arms[b.limb] *= 0.05;
  }
  /** Where every joint should be, standing. */
  stance(dt) {
    const k = this.face, P = this.joints, ux = Math.sin(this.lean) * k, uy = Math.cos(this.lean), hx = this.x, hy = 0.885 - 0.345 * this.low - Math.max(0, this.lean - 0.1) * 0.2;
    const aim = (j, x, y) => {
      const t = P[j].to, vx = dt ? clamp((x - t.x) / dt, -14, 14) : 0, vy = dt ? clamp((y - t.y) / dt, -14, 14) : 0;
      t.ax = dt ? clamp((vx - t.vx) / dt, -900, 900) : 0; t.ay = dt ? clamp((vy - t.vy) / dt, -900, 900) : 0; t.vx = vx; t.vy = vy; t.x = x; t.y = y;
    };
    aim(HIP, hx, hy); aim(NECK, hx + ux * Trunk, hy + uy * Trunk); aim(HEAD, hx + ux * (Trunk + Skull), hy + uy * (Trunk + Skull));
    const x = this.sx = hx + ux * 0.46, y = this.sy = hy + uy * 0.46;
    for (let i = 0; i < 2; i++) {
      const f = this.feet[i], far = Math.hypot(f.x - hx, f.y + 0.06 - hy), u = clamp(far, 0.3, 0.8655) / far, ax = lerp(hx, f.x, u), ay = lerp(hy, f.y + 0.06, u);
      const [kx, ky] = bend(hx, hy, ax, ay, Rules.thigh, Rules.shin, k); aim(KNEE[i], kx, ky); aim(ANKLE[i], ax, ay);
      let wx, wy;
      if (i === this.arm) { wx = this.hx - this.dx * 0.02; wy = this.hy - this.dy * 0.02; }
      else {
        // The shield hangs at the back leg, or comes up between its bearer and the point they aim at.
        const a = clamp(turn(k > 0 ? Math.atan2(this.input.y - y, this.input.x - x) : Math.PI - Math.atan2(this.input.y - y, this.input.x - x)), -1.05, 1.25), r = this.raised * this.raised * (3 - 2 * this.raised);
        const to = k > 0 ? a : Math.PI - a; if (i === 1) this.shieldTurn = turn(this.shieldTurn + turn((this.raised > 0 ? to : k > 0 ? 0 : Math.PI) - this.shieldTurn) * (1 - Math.exp(-dt * 22)));
        wx = x + k * lerp(-0.13, Rules.shield.out * Math.cos(a), r); wy = y + lerp(-0.47, Rules.shield.out * Math.sin(a), r);
      }
      [wx, wy] = this.within(wx, wy);
      const [ex, ey] = bend(x, y, wx, wy, Rules.upper, Rules.lower, -k); aim(ELBOW[i], ex, ey); aim(WRIST[i], wx, wy);
    }
  }
  /** Puts the body where its joints are. */
  place() {
    const k = this.face, P = this.joints;
    for (let n = 0; n < Ends.length; n++) {
      const [[a, b, u], [c, d, v]] = Ends[n], q = this.parts[n];
      q.ax = lerp(P[a].x, P[b].x, u); q.ay = lerp(P[a].y, P[b].y, u); q.bx = lerp(P[c].x, P[d].x, v); q.by = lerp(P[c].y, P[d].y, v);
    }
    for (let i = 0; i < 2; i++) {
      const w = P[WRIST[i]], e = P[ELBOW[i]], q = this.parts[6 + i * 3]; let dx = w.x - e.x, dy = w.y - e.y; const l = Math.hypot(dx, dy) || 1e-9; dx /= l; dy /= l;
      if (!this.down && i === this.arm && this.holds >= 1) { dx = this.dx; dy = this.dy; }
      else if (i === 1 && this.raised > 0.5) { dx = -Math.sin(this.shieldTurn) * k; dy = Math.cos(this.shieldTurn) * k; } // a fist round the shield's grip
      q.bx = w.x + dx * 0.055; q.by = Math.max(0.04, w.y + dy * 0.055);
      // A foot on the floor lies flat. Off it, it hangs from the shin.
      const a = P[ANKLE[i]], n = P[KNEE[i]], f = this.parts[12 + i * 3], off = this.down ? 1 : clamp(Math.hypot(a.x - a.to.x, a.y - a.to.y) / 0.12 - 0.3, 0, 1);
      let sx = (a.x - n.x) / Rules.shin * off, sy = (a.y - n.y) / Rules.shin * off - (1 - off); const s = Math.hypot(sx, sy) || 1e-9; sx /= s; sy /= s;
      const hx = a.x + sx * 0.06, hy = a.y + sy * 0.06;
      f.ax = hx + k * sy * 0.03; f.ay = Math.max(0.034, hy - k * sx * 0.03); f.bx = hx - k * sy * 0.15; f.by = Math.max(0.034, hy + k * sx * 0.15);
    }
  }
  settle() { this.stance(0); for (const p of this.joints) { p.x = p.to.x; p.y = p.to.y; p.vx = p.vy = 0; } this.place(); }

  /** A place on the body, `t` along part n, is carried by up to four joints. Calls f(joint, share) for each. */
  carried(n, t, f) { const [[a, b, u], [c, d, v]] = Ends[n]; f(a, (1 - t) * (1 - u)); if (u) f(b, (1 - t) * u); f(c, t * (1 - v)); if (v) f(d, t * v); }
  /** How fast that place moves, how easily it's pushed, and pushing it. */
  moves(n, t) { let x = 0, y = 0; this.carried(n, t, (j, u) => { x += this.joints[j].vx * u; y += this.joints[j].vy * u; }); return [x, y]; }
  yields(j) { return !this.led(j) ? 1 / this.weight(j) : j <= HEAD ? 1 / Rules.body : j === WRIST[this.arm] ? 1 / Rules.weight : 0.24; }
  heft(n, t) { let k = 0; this.carried(n, t, (j, u) => { k += u * u * this.yields(j); }); return k; }
  push(n, t, jx, jy) {
    if (n >= 4 && !this.leaned) this.handled[Math.floor((n - 4) / 3)] += Math.hypot(jx, jy);
    this.carried(n, t, (j, u) => {
      const p = this.joints[j], x = jx * u, y = jy * u, m = this.yields(j);
      p.vx += x * m; p.vy += y * m;
      if (!this.led(j)) return;
      if (j <= HEAD) this.v += x / Rules.body;
      else if (j === WRIST[this.arm]) { this.hvx += x / Rules.weight; this.hvy += y / Rules.weight; }
      else {
        this.v += x / 2 / Rules.body; this.hvx += x / 2 / Rules.weight; this.hvy += y / 2 / Rules.weight;
        // The sword arm, stretched out: is this pushing its elbow the wrong way?
        const dx = this.hx - this.sx, dy = this.hy - this.sy, d = Math.hypot(dx, dy);
        if (d > 0.52) this.strain += Math.max(0, (dx * y - dy * x) / d * this.face) * 0.142 / 0.01;
      }
    });
  }
  /** The shield's edge-on line, from its lower to its upper rim. */
  shieldLine() {
    const w = this.joints[WRIST[1]], x = Math.cos(this.shieldTurn), y = Math.sin(this.shieldTurn), h = Rules.shield.half, k = this.face, cx = w.x + x * 0.05, cy = w.y + y * 0.05;
    return [cx + y * h * k, cy - x * h * k, cx - y * h * k, cy + x * h * k];
  }
  /** The shield, for the same sums as a sword: something that gives way when pushed. */
  get board() {
    const f = this, l = this.shieldLine(), n = Math.hypot(l[2] - l[0], l[3] - l[1]), w = this.joints[WRIST[1]], m = this.weight(WRIST[1]);
    return { who: this.who, shield: this, hx: l[0], hy: l[1], dx: (l[2] - l[0]) / n, dy: (l[3] - l[1]) / n, speed: () => [w.vx, w.vy], give: () => 1 / m,
      hit(s, nx, ny, j) { w.vx += nx * j / m; w.vy += ny * j / m; f.handled[1] += j; }, shift(s, nx, ny, by) { w.x += nx * by; w.y += ny * by; } };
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
    if (gap > 0 && !a.down && !b.down) { a.x -= a.face * gap / 2; b.x += a.face * gap / 2; }
    a.swing(dt); b.swing(dt);
    if (!a.down && !b.down) for (let i = 0; i < 2; i++) this.steel(a, b);
    a.hold(); b.hold(); a.limbs(dt); b.limbs(dt);
    for (const f of this.fighters) { f.held = f.stuck; f.stuck = null; }
    this.strike(a, b, dt); this.strike(b, a, dt);
    for (const f of this.fighters) { this.crack(f, dt); this.suffer(f, dt); }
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
    if (b.raised > 0.6) this.part(a, blade(a), false, b.board, b.shieldLine(), true);
    if (a.raised > 0.6) this.part(b, blade(b), false, a.board, a.shieldLine(), true);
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
      const board = f.shield || o.shield;
      if (board) board.breath = Math.max(0, board.breath - into * into / (2 * sum) * Rules.shield.block / Rules.breath);
      if (into > 2.5 && this.clash <= 0) {
        this.clash = 0.12;
        const fast = board ? (f.shield ? o : f) : Math.hypot(...vf) > Math.hypot(...vo) ? f : o, held = fast === f ? o : f, at = held === f ? sf : so;
        this.tell({ type: 'clash', x, y, speed: into, by: fast.who, on: held.who, at: at / Rules.blade, shield: !!board });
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
      const [bx, by] = b.moves(n, c.t);
      if (!t) {
        if (a.down || b.down) continue;
        let nx = c.x, ny = c.y;
        if (c.d < 1e-6) { nx = -a.dx; ny = -a.dy; }
        const l = Math.hypot(nx, ny); nx /= l; ny /= l;
        const v = a.speed(s), rx = v[0] - bx, ry = v[1] - by, along = rx * a.dx + ry * a.dy, across = Math.abs(rx * a.dy - ry * a.dx);
        const square = -(a.dx * nx + a.dy * ny), point = s > L - 0.035 && along > 0.3 && along > across * (Math.abs(a.w) < 5 ? 0.4 : 0.75) && square > 0.35;
        const speed = Math.hypot(rx, ry), into = -(rx * nx + ry * ny);
        t = { n, kind: point ? 'thrust' : 'cut', depth: 0, bone: 0, speed, energy: 0, angle: Math.asin(clamp(into / (speed || 1), 0, 1)) * 180 / Math.PI, at: s / L, found: [], trace: [], age: 0, still: 0, now: 0, loose: 0, wedged: false };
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
      b.leaned = t.wedged && a.burst <= 0; // just leaning on a stuck sword breaks nothing. A blow or a wrench can.
      if (t.kind === 'thrust') this.pierce(a, b, t, spec, q, bx, by); else this.slash(a, b, t, spec, c, s, bx, by);
      if (t.depth > 0.008 && !t.out && !t.free) this.wedge(a, b, t, c, s, dt);
      b.leaned = false;
      if (t.depth > was + 1e-5) t.still = 0;
      if (t.depth > 0.003) this.find(a, b, t);
      if (t.told && t.depth > t.toldDepth + 0.008) t.told = false;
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
    t.now = Math.max(0, depth);
    const p = a.tip(s), last = t.trace[t.trace.length - 1], here = b.local(t.n, p[0] + nx * depth, p[1] + ny * depth);
    if (depth <= t.depth) { if (last && Math.hypot(here[0] - last[0], here[1] - last[1]) > 0.012 && depth > 0.001 && t.trace.length < 40) t.trace.push([...here, depth]); return; }
    const R = Rules.cut, v = a.speed(s), rx = v[0] - bx, ry = v[1] - by, into = -(rx * nx + ry * ny), k = a.give(s, nx, ny) + b.heft(t.n, c.t);
    let left = 0;
    if (into > (t.wedged && a.burst > 0 ? 0.2 : R.slowest)) {
      const [q0, q1] = [b.world(t.n, 0, 0), b.world(t.n, 0, 1)], front = nx * (q1[0] - q0[0]) + ny * (q1[1] - q0[1]);
      const boneAt = spec.bone ? spec.r - spec.bone.o * front - spec.bone.r : 9, sh = spec.shell;
      const ease = 1 + Rules.slice * Math.min(1, Math.abs(rx * a.dx + ry * a.dy) / (into + 1));
      left = this.dig(t, depth, into * into / (2 * k), ease, d => d < Rules.skin ? [R.skin] : d > boneAt ? [R.bone, true] : sh && d > sh.from && d < sh.to ? [sh.force, true] : [R.flesh]);
    }
    const after = left > 0 ? Math.sqrt(2 * left * k) : 0;
    if (into > after) { const j = (into - after) / k; a.hit(s, nx, ny, j); b.push(t.n, c.t, -nx * j, -ny * j); }
    if (depth > t.depth) a.shift(s, nx, ny, Math.min(0.03, depth - t.depth));
    if (t.depth > 0.001 && (!last || Math.hypot(here[0] - last[0], here[1] - last[1]) > 0.012) && t.trace.length < 40) t.trace.push([...here, t.depth]);
    else if (last) last[2] = Math.max(last[2], t.depth);
    if (spec.kind === 'head' && !t.rung && into > 3 && into * into / (2 * k) > 9) { t.rung = true; b.daze = Math.max(b.daze, 0.9); }
  }
  pierce(a, b, t, spec, q, bx, by) {
    const L = Rules.blade, e = b.world(t.n, ...t.hole), along = (e[0] - a.hx) * a.dx + (e[1] - a.hy) * a.dy, depth = L - along;
    if (depth < -0.002) { t.out = true; return; }
    // The blade stays in the hole it made.
    t.now = Math.max(0, depth); const u0 = clamp(t.hole[0] / b.length(t.n), 0, 1);
    const off = -(e[0] - a.hx) * a.dy + (e[1] - a.hy) * a.dx, px = -a.dy, py = a.dx, s = clamp(along, 0.05, L);
    if (Math.abs(off) > 0.006) {
      const v = a.speed(s), slip = (v[0] - bx) * px + (v[1] - by) * py, k = a.give(s, px, py) + b.heft(t.n, u0);
      if (slip * off < 0) { a.hit(s, px, py, -slip / k); b.push(t.n, u0, px * slip / k, py * slip / k); }
      a.shift(s, px, py, clamp(off, -0.02, 0.02) * 0.6);
    }
    if (depth <= t.depth) return;
    const R = Rules.thrust, v = a.speed(L), into = (v[0] - bx) * a.dx + (v[1] - by) * a.dy, k = 1 / Rules.weight + b.heft(t.n, u0), sh = spec.shell;
    let left = 0;
    if (into > (t.wedged && a.burst > 0 ? 0.1 : R.slowest)) left = this.dig(t, depth, into * into / (2 * k), 1, d => {
      const x = e[0] + a.dx * d, y = e[1] + a.dy * d, u = this.deep(spec, q, x, y);
      if (u < 0) return d < 0.02 ? [R.skin] : [20];
      if (u < Rules.skin) return [R.skin];
      if (spec.bone) { const [, o] = b.local(t.n, x, y); if (Math.abs(o - spec.bone.o) < spec.bone.r) return [R.bone, true]; }
      return sh && u > sh.from && u < sh.to ? [sh.force, true] : [R.flesh];
    });
    const after = left > 0 ? Math.sqrt(2 * left * k) : 0;
    if (into > after) { const j = (into - after) / k; a.hvx -= a.dx * j / Rules.weight; a.hvy -= a.dy * j / Rules.weight; b.push(t.n, u0, a.dx * j, a.dy * j); }
    if (depth > t.depth) { const m = Math.min(0.03, depth - t.depth); a.hx -= a.dx * m; a.hy -= a.dy * m; }
  }
  /** A blade in a wound is held there: by the flesh round it, and hard by a bone it has bitten into. Pulling steadily isn't always enough.
      Only what the limb resists works the blade loose: a limb that gives way goes along with it, however far that bends it. */
  wedge(a, b, t, c, s, dt) {
    const G = Rules.grip, F = Rules.flick, thrust = t.kind === 'thrust', u = thrust ? clamp(t.hole[0] / b.length(t.n), 0, 1) : c.t;
    if (thrust) s = clamp(Rules.blade - t.now, 0.05, Rules.blade);
    const hold = ((thrust ? G.thrust : G.cut) * Math.min(t.now, 0.16) + G.bone * Math.min(1, t.bone / G.bite) * Math.min(1, t.now / t.depth)) / (1 + t.loose);
    // The wrench, by the hand on the hilt. It tears the wound and works the blade loose, along it most of all.
    if (a.burst > 0 && a.held?.t === t) {
      const j = a.burst * dt; a.hvx += a.burstX * j / Rules.weight; a.hvy += a.burstY * j / Rules.weight; t.loose += j / F.loosen * lerp(0.2, 1, Math.abs(a.burstX * a.dx + a.burstY * a.dy)) * clamp(1 - Math.hypot(...b.moves(t.n, u)) / 1.5, 0, 1); b.bleed += j * F.tear * Math.min(1, t.now / 0.05);
      t.wrench = a.burst;
    } else t.wrench = 0;
    // Until something beats the hold, the blade stays exactly where it is in the wound. After that it slides, and is held again where it stops.
    if (!thrust) s = t.fix && t.depth <= t.fix[3] + 1e-4 ? t.fix[2] : s;
    const v = a.speed(s), w = b.moves(t.n, u); let rx = v[0] - w[0], ry = v[1] - w[1];
    if (thrust) { const along = rx * a.dx + ry * a.dy; rx = a.dx * along; ry = a.dy * along; }
    else if (c.d > 1e-6) { const nx = c.x / c.d, ny = c.y / c.d, out = rx * nx + ry * ny; if (out < 0) { rx -= nx * out; ry -= ny * out; } }
    const slip = Math.hypot(rx, ry), nx = slip ? rx / slip : 0, ny = slip ? ry / slip : 0;
    const k = (thrust ? 1 / Rules.weight : a.give(s, nx, ny)) + b.heft(t.n, u), j = Math.min(slip / k, hold * dt), held = slip / k < hold * dt;
    if (thrust) { a.hvx -= nx * j / Rules.weight; a.hvy -= ny * j / Rules.weight; } else a.hit(s, -nx, -ny, j);
    b.push(t.n, u, nx * j, ny * j);
    if (thrust) {
      if (held && t.fix > t.now) { const m = Math.min(0.02, t.fix - t.now); a.hx += a.dx * m; a.hy += a.dy * m; t.now += m; } else t.fix = t.now;
    } else {
      const at = a.tip(s);
      if (held && t.fix && t.depth <= t.fix[3] + 1e-4) { const to = b.world(t.n, t.fix[0], t.fix[1]), x = to[0] - at[0], y = to[1] - at[1], l = Math.hypot(x, y); if (l > 1e-6) a.shift(s, x / l, y / l, Math.min(0.02, l)); }
      else t.fix = [...b.local(t.n, at[0], at[1]), s, t.depth];
    }
    // The sword is a long lever, and a held blade turns the limb with it.
    const q = b.parts[t.n], x = q.bx - q.ax, y = q.by - q.ay, l = Math.hypot(x, y) || 1e-6, p0 = b.moves(t.n, 0), p1 = b.moves(t.n, 1);
    const spin = a.w - (x * (p1[1] - p0[1]) - y * (p1[0] - p0[0])) / (l * l), ease = 1 / Rules.swing + (b.heft(t.n, 0) + b.heft(t.n, 1)) / (l * l);
    const twist = clamp(spin / ease, -hold * G.pry * dt, hold * G.pry * dt);
    a.w -= twist / Rules.swing;
    b.push(t.n, 1, -y / l * twist / l, x / l * twist / l); b.push(t.n, 0, y / l * twist / l, -x / l * twist / l);
    t.rest = slip < 0.8 ? (t.rest || 0) + dt : 0;
    if (t.rest > 0.05) t.wedged = true;
    if (hold > G.stuck && (!a.stuck || hold > a.stuck.hold)) a.stuck = { t, on: b.who, hold, s };
  }
  /** Joints bent the wrong way, too hard. */
  crack(f, dt) {
    if (f.strain > Rules.elbow && !f.down) {
      const b = Bends[2 + f.arm]; if (!f.broken.has(b.name)) f.snap(b, f.strain);
    }
    f.strain *= Math.exp(-dt / 0.01);
    if (!f.snapped) return;
    const { name, force, joint } = f.snapped, p = f.joints[joint]; f.snapped = null;
    this.tell({ type: 'snap', on: f.who, name, force, joint, x: p.x, y: p.y });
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
      f.arm = other; f.swap = Rules.swapTime; f.holds = 0; f.shieldLost = true; f.raised = 0;
      this.tell({ type: 'swap', on: f.who });
    }
  }
  drop(f, cause) {
    if (f.down) return; f.down = true; f.cause = cause; f.raised = 0;
    // Falls the way it was going, or else backwards.
    const way = f.v * f.face > 0.9 ? 1 : -1; f.joints[NECK].vx += way * f.face * 1.1; f.joints[HEAD].vx += way * f.face * 1.5; this.tell({ type: 'down', on: f.who, cause });
  }
}

/* What makes a bot good. late: seconds behind what it sees. sloppy: metres off. eager: seconds between attacks. quick: how fast it moves its aim.
   cover: how often it moves its blade between itself and wherever theirs could come from.
   evade: how often it springs back from a strike. shields: how often it puts its shield in the way. parry, riposte: how often it does.
   open: how much it prefers an uncovered target. wise: how much it prefers the attacks that work best. arm: how strong it is. */
const Levels = [
  { late: 0.34, sloppy: 0.16, eager: 2.1, quick: 13, cover: 0.1, evade: 0.05, shields: 0.2, parry: 0.4, riposte: 0.15, open: 0.3, wise: -2, arm: 0.6 },
  { late: 0.2, sloppy: 0.07, eager: 1.1, quick: 24, cover: 0.6, evade: 0.35, shields: 0.5, parry: 0.8, riposte: 0.5, open: 0.8, wise: 0.6, arm: 0.85 },
  { late: 0.03, sloppy: 0.02, eager: 1, quick: 34, cover: 1, evade: 0.3, shields: 0.7, parry: 0.95, riposte: 0.85, open: 0.4, wise: 7, arm: 1 },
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
    this.seen.push({ t: this.duel.time, hx: f.hx, hy: f.hy, hvx: f.hvx, hvy: f.hvy, a: f.a, w: f.w, x: f.x, sx: f.sx, sy: f.sy, board: f.raised > 0.5 ? f.shieldLine() : null });
    while (this.seen.length > 1 && this.seen[1].t <= this.duel.time - this.late) this.seen.shift();
    const o = this.seen[0], gap = (o.x - m.x) * k;
    this.left -= dt; this.hold -= dt; i.lunge = false; this.up = (this.up || 0) - dt; i.shield = this.up > 0;
    if (f.down || m.down) { i.move = f.down ? -k * 0.4 : 0; [i.x, i.y, i.high] = [m.x + k * 1.2, 0.6, 0]; return; }
    // Hurt? Get away first.
    if (m.wounds.length > (this.sore || 0)) { this.sore = m.wounds.length; if (this.state !== 'go') { this.state = 'back'; this.left = 0.45; } }
    const plain = { x: 1.34, y: 1.36 + 0.09 * Math.sin(this.duel.time * 2.1 + this.sway * 1.7), high: 0 };
    this.look = (this.look || 0) - dt;
    if (this.look <= 0) {
      this.look = 0.12;
      // A point held in line keeps people away by itself. Only leave it when their blade is drawn back to swing.
      const drawn = Math.abs(turn(o.a - (k > 0 ? Math.PI : 0))) > 0.7;
      if (gap > 2.5 || !drawn) this.stance = null;
      else if (this.rnd() < this.cover * 0.6) { const c = this.block(o, this.swings(o), 0.15); this.stance = c && { x: (c.x - m.x) * k, y: c.y, high: c.high }; }
    }
    const guard = () => { const g = this.stance || plain; this.go(m.x + k * g.x, g.y, g.high, dt, !!this.stance); };

    // Stuck in them? Work it loose: pull hard, ease off, pull again, stepping away.
    if (m.stuck && m.stuck.t.wedged && this.state !== 'go') {
      const beat = (this.duel.time * 4.5 % 1) < 0.6 ? 1 : -0.3, [x, y] = m.tip(0.5);
      this.go(x - m.dx * beat * 0.9, y - m.dy * beat * 0.9 + 0.25 * beat, 0, dt, true); i.move = -k; this.up = 0.1; this.state = 'back'; this.left = 0.3; return;
    }
    // Is their blade about to be where I am?
    if (this.state !== 'go') {
      const danger = this.danger(o);
      if (danger && !this.alarm && gap > 1 && this.rnd() < this.evade) this.spring = 0.12;
      this.alarm = danger;
      const board = danger && this.hold <= 0 && m.canShield && m.breath > 0.1 && this.rnd() < this.shields && this.coverUp(o);
      if (board) { this.aside = board; this.hold = 0.16; this.state = 'parry'; this.left = 0.24; this.up = 0.3; }
      else if (danger && this.hold <= 0 && this.rnd() < this.parry) { const p = this.block(o, [0.05, 0.11, 0.17, 0.23].map(t => this.later(o, t + this.late * 0.6)), 0.45); this.hold = 0.16; if (p) { this.aside = p; this.state = 'parry'; this.left = 0.2; } }
      else if (danger && this.hold <= 0) this.hold = 0.16;
    }
    const tired = m.breath < 0.3;
    if (this.state === 'parry') {
      const p = this.aside; this.go(p.x, p.y, p.high, dt, true); i.move = gap < 1.9 ? -k : 0;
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
  /** Where to aim the shield so that it meets most of the ways their blade could come. */
  coverUp(o) {
    const m = this.me, k = m.face, h = Rules.shield.half, theirs = [...[0.05, 0.11, 0.17, 0.23].map(t => this.later(o, t + this.late * 0.6)), ...this.swings(o)];
    let best = null;
    for (let g = -55; g <= 70; g += 12.5) {
      const x = Math.cos(g * Math.PI / 180) * k, y = Math.sin(g * Math.PI / 180), cx = m.sx + x * (Rules.shield.out + 0.05), cy = m.sy + y * (Rules.shield.out + 0.05);
      let score = this.rnd() * 0.2; for (const b of theirs) if (cross(cx + y * h, cy - x * h, cx - y * h, cy + x * h, ...b)) score++;
      if (!best || score > best.score) best = { score, x: m.sx + x * 1.3, y: m.sy + y * 1.3, high: 0 };
    }
    return best.score > 0.5 ? best : null;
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
  /** Picks a target that neither their blade nor their shield is covering. */
  choose(o, back) {
    const m = this.me, foe = this.later(o, 0), miss = () => (this.rnd() - 0.5) * this.sloppy * 2, hand = o.hy;
    // good: wins less losses when a bot did nothing else, over 60 fights against the medium one.
    const all = [
      { y: 1.62, thrust: true, good: 0.2 }, { y: 1.28, thrust: true, good: 0.2 }, { y: 0.98, thrust: true, good: 0.28 }, { y: 0.72, thrust: true, good: 0.02 },
      { y: 1.6, good: -0.23 }, { y: hand, near: true, good: 0.38 }, { y: 0.7, good: -0.13 }, { y: 0.45, good: -0.33 }, { y: hand, up: true, near: true, good: -0.32 }, { y: 1.0, up: true, good: -0.37 },
    ];
    let best = null;
    for (const p of back ? all.slice(0, 4) : all) {
      const open = !cross(m.hx, m.hy, o.x, p.y, ...foe) && !(o.board && !p.near && cross(m.sx, p.thrust ? m.sy - 0.1 : p.y + 0.5, o.x, p.y, ...o.board)), score = this.rnd() + (open ? this.open * (o.board ? 2 : 1) : 0) + this.wise * p.good;
      if (!best || score > best.score) best = { ...p, y: p.y + miss(), score };
    }
    return best;
  }
}

root.Sword = { Rules, Bends, ELBOW, WRIST, KNEE, ANKLE, Body, Kinds, Fighter, Duel, Bot, Levels, clamp, lerp, nearest };
})(typeof module !== 'undefined' ? module.exports : window);
