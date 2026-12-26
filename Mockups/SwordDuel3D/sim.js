'use strict';
/* Sword duel in 3D: the rules, without any drawing, so they can be tested alone and moved to C# later.
   Metres, seconds, kilograms, joules. y is up. Vectors are [x, y, z] and are never changed in place.

   The ideas are the 2D mockup's (Mockups/SwordDuel): no attack button, no hit points. What 3D adds:
   - Steering. The player looks over their fighter's shoulder. The point of the sword goes under the cursor, on a dome as far out as
     the arm reaches (`aimPoint`). Reaching out makes the dome bigger, so the point travels straight at whatever is under the cursor.
   - The edge. The wrist turns the edge towards where the blade is headed, but only so fast. A swing that changes its line
     at the last moment lands with the flat, and that doesn't cut. */
(function (root) {

const Rules = {
  step: 1 / 600,
  blade: 0.92, weight: 2.2, swing: 0.16, thick: 0.022, // blade length, how hard the hand is to move, how hard the blade is to turn, how near two blades get
  // The arm. push: newtons. twist: newton-metres. brace: an arm being forced back holds this much more than it can pull. roll: radians a second of the wrist.
  push: 230, twist: 34, brace: 2.2, reach: 0.565, fold: 0.18, upper: 0.3, lower: 0.27, roll: 16,
  // How far out the point is held, bent and stretched, how quickly the arm goes out, and the furthest the cursor can take the blade back (from straight ahead, in radians).
  near: 1.2, far: 1.58, out: 0.07, wide: 2.0,
  lead: 0.45, // the blade follows the path the cursor drew, this far ahead of itself (radians)
  // Where the player looks from, against the fighter: behind, right, up, and how far down it tilts.
  eye: { back: 1.3, right: 0.36, up: 1.95, tilt: 0.27 },
  // The edge. Within `true` radians of its line it cuts fully, past `flat` not at all.
  edge: { true: 0.5, flat: 1.2 },
  whip: 5, // a cursor faster than this (screen slopes a second) is a swing, and the arm goes out by itself
  crouch: { low: 1.15, slow: 0.5, quick: 13 }, // how far down (1 is on one knee), how much slower the feet are, how fast it goes
  walk: 1.6, back: 1.35, side: 1.35, lungeSpeed: 3.3, lungeTime: 0.26, lungeWait: 0.9, room: 4.2, apart: 0.75, turn: 5,
  breath: 1500, rest: 190, lungeCost: 55, // joules of swinging
  // A player's stroke: how far to each side of the target it goes (screen slopes), how long the wind-up may take, the cut itself, its end, and the return to guard (seconds).
  // flick: how far the mouse has to go to call for one. brisk: the mouse speed that puts full strength in it. weak: what a slow one still has. step: walks in from this far, with this stride, and waits for up to `wait` to be within `reach`.
  stroke: { wide: 0.68, wind: 0.3, wait: 0.44, cut: 0.1, end: 0.2, back: 0.16, flick: 0.075, brisk: 1.6, weak: 0.7, step: 2.15, near: 1.15, reach: 1.4, stride: 1.8 },
  // What it takes to go one metre further in, by what's in the way (newtons).
  cut: { skin: 1500, flesh: 1500, limb: 580, bone: 4200, slowest: 3 }, // limb: the flesh of arms, legs and neck
  // A limb only comes off to a blow that lands this fast (m/s), with the edge this true (0 to 1), and either gets through the bone or goes this deep against half the limb's thickness.
  sever: { speed: 18, keen: 0.9, deep: 1.6 },
  thrust: { skin: 160, flesh: 130, bone: 6500, slowest: 0.5, creep: 0.4 }, // creep: how fast a point goes in when it's only leant on (m/s)
  slice: 1.3,
  // A wound holds on to the blade (newtons per metre of blade in it, plus a bitten bone). A flick of the mouse faster than `from` (m/s) wrenches it.
  grip: { thrust: 3000, cut: 1200, bone: 900, bite: 9, stuck: 90, arm: 260, pry: 0.45 },
  flick: { from: 4, per: 170, most: 1000, over: 0.06, loosen: 45, cost: 0.55, tear: 0.0011, away: 3 }, // away: metres from the eye to the point, to turn cursor speed into m/s
  shield: { r: 0.31, out: 0.4, weight: 3, hold: 330, raise: 0.16, cost: 150, slow: 0.45, block: 2, hinder: 0.4, winded: 0.12 },
  // The body as a weight on two legs. A blow, a shove, a stuck blade or your own swing tips the trunk, turns the shoulders and snaps the head;
  // the muscles pull it back, only so hard (radians a second squared), and less with hurt legs, little blood or a dazed head.
  // stagger: past this much tilt (radians) the feet chase the body. fall: past this much it goes down. floor, rise: seconds lying and getting up.
  balance: { quick: 9.5, damp: 0.8, most: 70, sway: 5.5, twist: 0.7, neck: 1.9, topple: 7, stagger: 0.14, chase: 24, fall: 0.62, recoil: 0.12, floor: 0.9, rise: 0.95 },
  thigh: 0.44, shin: 0.43, ground: 180, legs: 650, armRest: 130, knee: 55, elbow: 75, felt: 12, body: 45, stiff: 1500,
  skin: 0.002, faint: 0.5, uselessArm: 0.22, uselessLeg: 0.3, swapTime: 0.9,
};

// --- Vectors ---------------------------------------------------------------------------------------------------------
const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const mul = (a, k) => [a[0] * k, a[1] * k, a[2] * k], mad = (a, b, k) => [a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], len = a => Math.sqrt(dot(a, a));
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const unit = (a, or = [0, 1, 0]) => { const l = len(a); return l > 1e-9 ? mul(a, 1 / l) : or; };
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * t, mix = (a, b, t) => mad(mul(a, 1 - t), b, t);
const most = (a, m) => { const l = len(a); return l > m ? mul(a, m / l) : a; };
const off = (a, n) => mad(a, n, -dot(a, n)); // what's left of a, square to n
const rotate = (v, w) => { const t = len(w); if (t < 1e-9) return v; const k = mul(w, 1 / t), c = Math.cos(t), s = Math.sin(t); return add(mad(mul(v, c), cross(k, v), s), mul(k, dot(k, v) * (1 - c))); };
const between = (a, b) => Math.atan2(len(cross(a, b)), dot(a, b));
const turn = a => { a %= Math.PI * 2; return a > Math.PI ? a - Math.PI * 2 : a < -Math.PI ? a + Math.PI * 2 : a; };
const smooth = t => t * t * (3 - 2 * t), UP = [0, 1, 0], ZERO = [0, 0, 0];

/** Nearest points of two segments a-b and c-d: how far along each (0 to 1), from the second to the first, and how far apart. */
function nearest(a, b, c, d) {
  const u = sub(b, a), v = sub(d, c), w = sub(a, c), A = dot(u, u) || 1e-12, E = dot(v, v) || 1e-12, f = dot(v, w), C = dot(u, w), B = dot(u, v), den = A * E - B * B;
  let s = den > 1e-12 ? clamp((B * f - C * E) / den, 0, 1) : 0, t = (B * s + f) / E;
  if (t < 0) { t = 0; s = clamp(-C / A, 0, 1); } else if (t > 1) { t = 1; s = clamp((B - C) / A, 0, 1); }
  const x = sub(mad(w, u, s), mul(v, t)); return { s, t, x, d: len(x) };
}
/** Two blades as endless lines: where along each they pass, and how far apart, signed along n. */
function pass(a, da, b, db, like) {
  let n = cross(da, db); const l = len(n); if (l < 0.02) return null;
  n = mul(n, 1 / l); if (like && dot(n, like) < 0) n = mul(n, -1);
  const w = sub(b, a), k = dot(da, db), x = dot(w, da), y = dot(w, db), q = 1 - k * k;
  return { s: (x - k * y) / q, t: (k * x - y) / q, n, gap: -dot(w, n) };
}
/** Elbow or knee: a two-bone limb from a to b, its joint pushed out towards `pole`. Gives the joint and the hinge it bends on. */
function bend(a, b, l1, l2, pole) {
  const n = unit(sub(b, a), [0, -1, 0]), d = clamp(len(sub(b, a)), 0.02, l1 + l2 - 1e-4), x = (l1 * l1 - l2 * l2 + d * d) / (2 * d), h = Math.sqrt(Math.max(0, l1 * l1 - x * x)), q = unit(off(pole, n), unit(off([0.3, 0.1, 0.9], n)));
  return [mad(mad(a, n, x), q, h), cross(q, n)];
}

/* The body. r: half its depth. wide: how much wider than deep. bone: a rod along the part, `o` forward of its middle. shell: ribs or skull.
   inside: what can be hit, each a line along the part from t[0] to t[1], `o` forward and `s` to the right of its middle.
   Effects: arm, grip, leg, breath take that share away; bleed is the share of all blood lost a second. */
const Kinds = {
  head: { name: 'head', r: 0.09, wide: 1, shell: { from: 0.006, to: 0.014, force: 3300 }, inside: [{ name: 'brain', t: [0.2, 0.9], o: 0, s: 0, r: 0.058, dead: true, say: 'brain pierced' }] },
  neck: { name: 'neck', r: 0.055, wide: 1.05, bone: { o: -0.02, r: 0.017, breaks: 24 }, inside: [
    { name: 'windpipe', t: [0, 1], o: 0.036, s: 0, r: 0.01, breath: 0.7, bleed: 0.02, say: 'windpipe cut, choking' },
    { name: 'right throat artery', t: [0, 1], o: 0.018, s: 0.028, r: 0.008, bleed: 0.13, say: 'throat artery cut, seconds left' },
    { name: 'left throat artery', t: [0, 1], o: 0.018, s: -0.028, r: 0.008, bleed: 0.13, say: 'throat artery cut, seconds left' },
    { name: 'spine', t: [0, 1], o: -0.02, s: 0, r: 0.009, dead: true, say: 'spine cut' }] },
  chest: { name: 'chest', r: 0.115, wide: 1.4, bone: { o: -0.085, r: 0.02 }, shell: { from: 0.01, to: 0.024, force: 850 }, inside: [
    { name: 'heart', t: [0.3, 0.55], o: 0.03, s: -0.025, r: 0.034, bleed: 0.4, say: 'heart pierced, one last second' },
    { name: 'right lung', t: [0.2, 0.95], o: 0, s: 0.085, r: 0.05, breath: 0.4, bleed: 0.014, say: 'lung pierced, short of breath' },
    { name: 'left lung', t: [0.2, 0.95], o: 0, s: -0.095, r: 0.043, breath: 0.4, bleed: 0.014, say: 'lung pierced, short of breath' }] },
  belly: { name: 'belly', r: 0.105, wide: 1.35, bone: { o: -0.075, r: 0.02 }, inside: [
    { name: 'gut', t: [0.05, 0.75], o: 0.025, s: 0, r: 0.06, bleed: 0.018, breath: 0.15, say: 'gut pierced, bleeding inside' },
    { name: 'liver', t: [0.85, 1.1], o: 0.02, s: 0.07, r: 0.04, bleed: 0.035, say: 'liver pierced, bleeding inside' },
    { name: 'great artery', t: [0, 1], o: -0.045, s: 0, r: 0.011, bleed: 0.13, say: 'great artery cut, seconds left' }] },
  upper: { name: 'upper arm', r: 0.048, wide: 1, bone: { o: 0, r: 0.013, breaks: 16 }, inside: [
    { name: 'shoulder joint', t: [0, 0.1], o: 0, s: 0, r: 0.022, arm: 0.6, say: 'shoulder joint hit' },
    { name: 'biceps', t: [0.3, 0.9], o: 0.03, s: 0, r: 0.013, arm: 0.45, say: 'biceps cut, weak arm' },
    { name: 'arm artery', t: [0.1, 1], o: 0.004, s: -0.025, r: 0.005, bleed: 0.028, say: 'arm artery cut' },
    { name: 'triceps', t: [0.3, 0.95], o: -0.032, s: 0, r: 0.012, arm: 0.35, say: 'triceps cut, weak arm' }] },
  fore: { name: 'forearm', r: 0.038, wide: 1, bone: { o: 0, r: 0.012, breaks: 15 }, inside: [
    { name: 'grip tendons', t: [0.35, 1], o: 0.022, s: 0, r: 0.01, grip: 0.7, say: 'grip tendons cut' },
    { name: 'top tendons', t: [0.35, 1], o: -0.021, s: 0, r: 0.011, grip: 0.4, say: 'tendons cut, loose grip' },
    { name: 'wrist artery', t: [0.6, 1], o: 0.015, s: 0.02, r: 0.005, bleed: 0.016, say: 'wrist artery cut' }] },
  hand: { name: 'hand', r: 0.042, wide: 1, bone: { o: 0, r: 0.012, breaks: 14 }, inside: [{ name: 'fingers', t: [0.6, 1.3], o: 0, s: 0, r: 0.028, grip: 0.5, say: 'fingers cut, loose grip' }] },
  thigh: { name: 'thigh', r: 0.078, wide: 1, bone: { o: 0, r: 0.017, breaks: 34 }, inside: [
    { name: 'thigh muscle', t: [0.2, 0.95], o: 0.052, s: 0, r: 0.018, leg: 0.4, say: 'thigh muscle cut, limping' },
    { name: 'thigh artery', t: [0, 0.7], o: 0.025, s: 0, inner: 0.03, r: 0.007, bleed: 0.05, say: 'thigh artery cut, bleeding fast' },
    { name: 'hamstring', t: [0.2, 1], o: -0.05, s: 0, r: 0.016, leg: 0.4, say: 'hamstring cut, limping' }] },
  shin: { name: 'shin', r: 0.05, wide: 1, bone: { o: 0.016, r: 0.015, breaks: 28 }, inside: [
    { name: 'knee tendon', t: [-0.05, 0.1], o: 0.036, s: 0, r: 0.013, leg: 0.75, say: 'knee tendon cut, leg gone' },
    { name: 'calf', t: [0.1, 0.65], o: -0.028, s: 0, r: 0.015, leg: 0.35, say: 'calf cut, limping' },
    { name: 'heel tendon', t: [0.7, 1], o: -0.032, s: 0, r: 0.009, leg: 0.75, say: 'heel tendon cut, leg gone' }] },
  foot: { name: 'foot', r: 0.036, wide: 1.1, bone: { o: 0, r: 0.012, breaks: 14 }, inside: [{ name: 'toes', t: [0.7, 1], o: 0, s: 0, r: 0.02, leg: 0.2, say: 'toes cut' }] },
};

/* The skeleton. Standing, the trunk goes where the player walks and the sword arm goes where the sword is. The rest is pulled into place
   by muscles that are only so strong, so a blow or a stuck blade can move it. Fallen, nothing is held up any more. 0 is right, 1 is left. */
const Weights = [15, 15, 12.5, 12.5, 5, 2, 2, 1.2, 1.2, 4.5, 4.5, 3, 3];
const HIP = [0, 1], SHOULDER = [2, 3], HEAD = 4, ELBOW = [5, 6], WRIST = [7, 8], KNEE = [9, 10], ANKLE = [11, 12];
const Trunk = 0.5, Skull = 0.23, HalfHip = 0.09, HalfShoulder = 0.175;
const along = (a, b, t) => [...a.map(([j, w]) => [j, w * (1 - t)]), ...b.map(([j, w]) => [j, w * t])].filter(x => x[1]);
const Pelvis = [[0, 0.5], [1, 0.5]], Nape = [[2, 0.5], [3, 0.5]], Top = [[HEAD, 1]], at = j => [[j, 1]];
/* The parts: which joints carry each end, and how much. */
const Body = [
  ['head', '', 0, along(Nape, Top, 0.88), along(Nape, Top, 1.2)], ['neck', '', 0, along(Nape, Top, 0.08), along(Nape, Top, 0.6)],
  ['chest', '', 0, along(Pelvis, Nape, 0.5), along(Pelvis, Nape, 0.83)], ['belly', '', 0, along(Pelvis, Nape, 0.02), along(Pelvis, Nape, 0.4)],
  ...[0, 1].flatMap(i => [['upper', i, i, at(SHOULDER[i]), at(ELBOW[i])], ['fore', i, i, at(ELBOW[i]), at(WRIST[i])], ['hand', i, i, at(WRIST[i]), at(WRIST[i])]]),
  ...[0, 1].flatMap(i => [['thigh', i, i, at(HIP[i]), at(KNEE[i])], ['shin', i, i, at(KNEE[i]), at(ANKLE[i])], ['foot', i, i, at(ANKLE[i]), at(ANKLE[i])]]),
].map(([kind, side, limb, a, b]) => ({ ...Kinds[kind], kind, limb, ends: [a, b], label: (side === '' ? '' : ['right ', 'left '][side]) + Kinds[kind].name }));
/* What comes off along with each part when it's cut through. */
const Beyond = Body.map((b, n) => n === 1 ? [0] : n < 4 ? [] : [n + 1, n + 2].filter(x => x < 16 && Body[x].limb === b.limb && (x < 10) === (n < 10)));
const ArmParts = ['upper', 'fore', 'hand'], LegParts = ['thigh', 'shin', 'foot'];
/* Knees and elbows: hinges. Bent the natural way counts up from 0. They give `Give` further, or `Aside` sideways, like a stiff spring; if holding there takes more than
   they can bear they break, and then bend back as far as `Broken`. */
const Give = 0.08, Aside = 0.1, Broken = 2.1, Folds = 2.5;
const Hinges = [...[0, 1].map(i => ({ a: HIP[i], j: KNEE[i], c: ANKLE[i], breaks: 'knee', limb: i, part: 10 + i * 3, name: ['right', 'left'][i] + ' knee' })),
  ...[0, 1].map(i => ({ a: SHOULDER[i], j: ELBOW[i], c: WRIST[i], breaks: 'elbow', limb: i, part: 4 + i * 3, name: ['right', 'left'][i] + ' elbow' }))];
/* Where the first bone of each limb may point, against the trunk: least and most forwards from hanging, then inwards and outwards. */
const Sockets = { knee: [-0.5, 2.1, 0.35, 0.9], elbow: [-1.1, 3.1, 0.8, 1.5] };

/* What a player holds. aim: where the cursor is, as sideways and upwards slope from the middle of the view. reach: arm out.
   time: how fast this world runs for whoever holds the mouse, so that slow motion doesn't turn every move into a flick. */
const Idle = () => ({ aim: [0.05, 0.02], move: [0, 0], reach: false, lunge: false, shield: false, crouch: false, effort: 1, stride: 1, tuck: 0, time: 1 });

class Fighter {
  constructor(who, pos, yaw) {
    Object.assign(this, { who, pos, yaw, v: ZERO, spinning: 0, lean: 0.08, low: 0, lunge: 0, lungeWait: 0, lungeWay: ZERO, twist: 0, out: 0,
      blood: 1, bleed: 0, breath: 1, lungs: 1, arms: [1, 1], grip: [1, 1], legs: [1, 1], arm: 0, swap: 0, daze: 0, holds: 1, build: 1,
      down: false, cause: '', time: 0, broken: new Set(), handled: [0, 0, 0, 0], strain: 0, raised: 0, shieldLost: false, stuck: null, flick: [0, 0], burst: 0, burstWay: ZERO, last: null, way: [], aimSpeed: 0, whip: 0, floored: 0, rising: 0, tw: 0, twV: 0, up: UP, om: ZERO, hd: UP, hdom: ZERO, hipY: 0.9, hipV: 0, weightOver: ZERO, tilt: 0, vWas: ZERO, eyeLow: 0, cut: Body.map(() => 1) }); // cut: how much of each part is left, from its near end
    this.input = Idle(); this.eyeAt = pos; this.eyeYaw = yaw;
    this.frame();
    this.feet = [0, 1].map(i => ({ at: this.footing(i), from: ZERO, t: 1, y: 0 }));
    this.parts = Body.map(() => ({ a: ZERO, b: ZERO, u: UP, f: UP, s: UP, l: 1 }));
    this.wounds = []; this.gone = new Set(); this.touch = new Map();
    this.p = Weights.map(() => ZERO); this.pv = Weights.map(() => ZERO); this.old = this.p; this.to = Weights.map(() => ({ x: ZERO, v: ZERO, a: ZERO }));
    this.axis = Hinges.map(() => UP); this.facing = this.F; this.board = { c: ZERO, n: this.F };
    this.trunk(0); this.h = ZERO; this.d = this.F; this.e = UP; this.w = ZERO; this.hv = ZERO;
    const g = this.pose(); this.h = g.hand; this.d = g.dir; this.e = unit(off(UP, this.d));
    this.settle();
  }
  // --- Frames ---
  frame() { const s = Math.sin(this.yaw), c = Math.cos(this.yaw); this.F = [s, 0, c]; this.R = [-c, 0, s]; }
  footing(i) { return mad(mad(this.pos, this.F, i ? -0.25 : 0.27), this.R, i ? -0.17 : 0.13); }
  /** The player's eye: where it is, and which way right, up and ahead are on their screen. */
  view() {
    const E = Rules.eye, s = Math.sin(this.eyeYaw), c = Math.cos(this.eyeYaw), f = [s, 0, c], right = [-c, 0, s];
    const at = add(mad(mad(this.eyeAt, f, -E.back), right, E.right), [0, E.up - this.eyeLow, 0]), look = [s * Math.cos(E.tilt), -Math.sin(E.tilt), c * Math.cos(E.tilt)];
    return { at, look, right, up: cross(right, look) };
  }
  /** Which cursor position covers this place in the world. */
  cover(x) { const v = this.view(), d = sub(x, v.at), z = Math.max(0.2, dot(d, v.look)); return [dot(d, v.right) / z, dot(d, v.up) / z]; }
  /** Where the cursor puts the point of the sword: as far out as the arm goes, under the cursor. Past the edge of that dome the blade goes on round, further back. */
  aimPoint(aim = this.input.aim, out = this.out, short = 0) {
    const v = this.view(), ray = unit(add(mad(v.look, v.right, aim[0]), mul(v.up, aim[1]))), C = this.dome(), r = lerp(Rules.near, Rules.far, out) - short;
    const m = sub(v.at, C), b = dot(m, ray), q = dot(m, m) - r * r, k = b * b - q;
    let x = k >= 0 ? sub(mad(v.at, ray, -b + Math.sqrt(k)), C) : (() => { const c = mad(m, ray, -b), l = len(c); return mad(c, ray, -Math.min(1.2, (l - r) / r * 1.6) * l); })();
    x = unit(x, this.F);
    const a = between(this.F, x); if (a > Rules.wide) x = rotate(this.F, mul(unit(cross(this.F, x)), Rules.wide));
    return mad(C, x, r);
  }
  dome() { return add(mad(mad(this.pos, this.F, 0.08), this.R, this.arm ? -0.13 : 0.13), [0, 1.14 - (this.rising > 0 ? Math.max(0.3 * this.low, 0.8 * (0.9 - this.hipY)) : 0.3 * this.low), 0]); }
  /** Where the hand goes and how the blade lies, to put the point there. */
  pose(aim, out) {
    const S = this.p[SHOULDER[this.arm]], A = mad(add(S, [0, -0.17, 0]), this.F, 0.08); let P, hand, short = (0.15 * this.raised + 0.16 * this.input.tuck) * (1 - (out ?? this.out)); // behind a shield the sword arm is tucked in
    // If the arm is too short for the dome, a nearer place under the cursor will have to do.
    for (let i = 0; i < 3; i++) {
      P = this.aimPoint(aim, out, short); const d = sub(P, A), l = len(d); hand = mad(A, d, clamp(l - Rules.blade, 0.12, 0.6) / l);
      const o = sub(hand, S), ol = len(o); hand = mad(S, o, clamp(ol, Rules.fold, Rules.reach - 0.008) / ol);
      const more = len(sub(P, hand)) - Rules.blade; if (Math.abs(more) < 0.004) break; short += more;
    }
    return { P, hand, dir: unit(sub(P, hand)) };
  }

  /** The way the cursor went, so that the blade can go the same way round, and not by the shortest one. Gives the way to turn now, and how far it is in all. */
  follow(g) {
    const own = v => [dot(v, this.R), v[1], dot(v, this.F)], out = v => [this.R[0] * v[0] + this.F[0] * v[2], v[1], this.R[2] * v[0] + this.F[2] * v[2]], aim = this.input.aim, W = this.way;
    const last = this.wayAim || aim, far = Math.hypot(aim[0] - last[0], aim[1] - last[1]);
    if (far > 0.02 || !W.length) { const n = Math.min(24, Math.ceil(far / 0.05)) || 1; for (let i = 1; i <= n; i++) W.push(own(i === n ? g.dir : this.pose(last.map((x, k) => lerp(x, aim[k], i / n))).dir)); this.wayAim = aim; }
    W[W.length - 1] = own(g.dir);
    const d = own(this.d); let at = -1; for (let i = W.length - 1; i >= 0; i--) if (dot(W[i], d) > Math.cos(Rules.lead)) { at = i; break; }
    if (at > 0) W.splice(0, at);
    if (W.length > 60) W.splice(0, W.length - 60);
    let left = between(d, W[0]); for (let i = 1; i < W.length; i++) left += between(W[i - 1], W[i]);
    return { dir: out(at >= 0 && W.length > 1 ? W[1] : W[0]), left }; // the first one that's further off than that
  }

  // --- The sword ---
  tip(s = Rules.blade) { return mad(this.h, this.d, s); }
  /** How fast the sword moves, `s` metres up the blade. */
  speed(s) { return mad(this.hv, cross(this.w, this.d), s); }
  /** How easily a push along n, `s` up the blade, moves it: one over the weight you'd feel there. */
  give(s, n) { const c = cross(this.d, n); return 1 / Rules.weight + s * s * dot(c, c) / Rules.swing; }
  hit(s, n, j) { this.hv = mad(this.hv, n, j / Rules.weight); this.w = mad(this.w, cross(this.d, n), s * j / Rules.swing); }
  shift(s, n, by) { const j = by / this.give(s, n); this.h = mad(this.h, n, j / Rules.weight); this.spin(mul(cross(this.d, n), s * j / Rules.swing)); }
  spin(w) { this.d = unit(rotate(this.d, w)); this.e = unit(off(rotate(this.e, w), this.d), unit(off(UP, this.d))); }
  /** How true the edge is to a movement: 1 cuts cleanly, 0 is the flat. */
  keen(v) { const x = off(v, this.d), l = len(x); if (l < 0.01) return 1; const a = Math.acos(clamp(Math.abs(dot(x, this.e)) / l, 0, 1)), E = Rules.edge; return 1 - smooth(clamp((a - E.true) / (E.flat - E.true), 0, 1)); }

  armPower(i) { return this.arms[i] * this.grip[i]; }
  get strength() {
    if (this.limp) return 0;
    const tired = 0.45 + 0.55 * Math.min(1, this.breath / 0.35), pale = clamp((this.blood - 0.45) / 0.35, 0.35, 1);
    return this.build * this.input.effort * (1 - Rules.shield.hinder * this.raised) * this.armPower(this.arm) * (this.arm ? 0.8 : 1) * tired * pale * (this.daze > 0 ? 0.35 : 1) * (this.swap > 0 ? 0.12 : 1);
  }
  /** Lying there: dead, or knocked down for now. */
  get limp() { return this.down || this.floored > 0; }
  get kneeling() { return Math.min(...this.legs) < Rules.uselessLeg; }
  get pace() {
    const [a, b] = this.legs;
    return (Math.max(a, b) < Rules.uselessLeg ? 0.12 : this.kneeling ? 0.35 : 0.3 + 0.35 * (a + b)) * clamp((this.blood - 0.4) / 0.35, 0.4, 1) * (this.daze > 0 ? 0.5 : 1);
  }
  get canShield() { return !this.limp && !this.puffed && !this.shieldLost && this.arm === 0 && this.armPower(1) >= Rules.uselessArm; }

  /** Legs and body: where the player walks, the lunge, and always turning to face the other one. */
  walk(dt, foe) {
    const i = this.input;
    this.time += dt; this.lungeWait -= dt; this.lunge -= dt; this.daze -= dt; this.swap -= dt; for (let n = 0; n < 4; n++) this.handled[n] *= 1 - dt * 12;
    const ease = 1 - Math.exp(-dt * 9), slow = 1 - Math.exp(-dt * 11);
    this.eyeLow += ((this.limp || this.rising > 0 ? 0.6 * (0.9 - this.hipY) : 0.3 * this.low) - this.eyeLow) * (1 - Math.exp(-dt * 12));
    if (this.down) return;
    if (this.floored > 0) { this.lie(dt); this.eyeAt = mix(this.eyeAt, this.pos, 1 - Math.exp(-dt * 6)); return; }
    this.rising = Math.max(0, this.rising - dt / Rules.balance.rise);
    // Turning.
    const to = sub(foe, this.pos), want = turn(Math.atan2(to[0], to[2]) - this.yaw), can = Rules.turn * (0.3 + 0.7 * this.pace) * (this.stuck ? 0.3 : 1);
    this.spinning += (clamp(want * 9, -can, can) - this.spinning) * (1 - Math.exp(-dt * 20)); this.yaw = turn(this.yaw + this.spinning * dt); this.frame();
    // Walking.
    let [f, s] = i.move; const l = Math.hypot(f, s); if (l > 1) { f /= l; s /= l; }
    let go = mad(mul(this.F, f * (f > 0 ? Rules.walk : Rules.back)), this.R, s * Rules.side); go = mul(go, i.stride * this.pace * (1 - Rules.shield.slow * this.raised) * (this.kneeling ? 1 : 1 - Rules.crouch.slow * Math.min(1, this.low)) * (1 - 0.8 * Math.min(1, this.rising * 2)) * (1 - clamp((this.tilt - Rules.balance.stagger) * 2.5, 0, 0.8)));
    if (i.lunge && this.lungeWait <= 0 && !this.rising && this.tilt < 0.35 && !this.kneeling && this.breath > 0.1) {
      this.lunge = Rules.lungeTime; this.lungeWait = Rules.lungeWait; this.lungeWay = l > 0.2 ? unit(mad(mul(this.F, f), this.R, s)) : this.F; this.breath -= Rules.lungeCost / Rules.breath;
    }
    i.lunge = false;
    if (this.lunge > 0) go = mul(this.lungeWay, Rules.lungeSpeed * this.pace);
    const quick = this.stuck ? 5.5 : this.lunge > 0 ? 40 : 14; // with the blade stuck in somebody, stepping away only pulls as hard as feet can push
    const grip = 1 - clamp((this.tilt - 0.1) * 2.2, 0, 0.85); // feet that are catching you can't also hold you still
    this.v = add(this.v, most(sub(go, this.v), dt * quick * (this.lunge > 0 ? 1 : grip)));
    // Off balance, the feet have to go where the body is falling.
    if (this.tilt > Rules.balance.stagger && !this.rising) this.v = mad(this.v, unit([this.up[0] - this.upTo[0], 0, this.up[2] - this.upTo[2]], ZERO), (this.tilt - Rules.balance.stagger) * Rules.balance.chase * dt);
    this.v[1] = 0;
    this.pos = most(mad(this.pos, this.v, dt), Rules.room);
    this.eyeAt = mix(this.eyeAt, this.pos, 1 - Math.exp(-dt * 14)); this.eyeYaw = turn(this.eyeYaw + turn(this.yaw - this.eyeYaw) * slow);
    this.low += (Math.max(this.kneeling ? 1 : 0, i.crouch ? Rules.crouch.low : 0) - this.low) * (1 - Math.exp(-dt * Rules.crouch.quick));
    const ahead = dot(this.v, this.F);
    this.lean += ((this.lunge > 0 && dot(this.lungeWay, this.F) > 0.5 ? 0.4 : 0.07 + 0.05 * ahead + 0.06 * this.out) - this.lean) * ease;
    this.holds = Math.min(1, this.holds + dt / 0.35);
    const fast = this.aimWas ? Math.hypot(i.aim[0] - this.aimWas[0], i.aim[1] - this.aimWas[1]) / dt * i.time : 0; this.aimWas = i.aim;
    this.aimSpeed += (fast - this.aimSpeed) * (1 - Math.exp(-dt / 0.03)); this.whip = this.aimSpeed > Rules.whip ? 0.22 : this.whip - dt;
    this.out = clamp(this.out + (i.reach || (this.whip > 0 && !this.stuck) ? dt : -dt) / Rules.out, 0, 1);
    this.raised = clamp(this.raised + (i.shield && this.canShield ? dt : -dt) / Rules.shield.raise, 0, 1);
    this.puffed = this.breath < (this.puffed ? 0.35 : Rules.shield.winded);
    if (this.raised > 0.5) this.breath = Math.max(0, this.breath - Rules.shield.cost * dt / Rules.breath);
    // The shoulders go round with the sword, and the sword's side comes forward to reach.
    const a = sub(this.aimPoint(), this.pos), side = Math.atan2(dot(a, this.R), Math.max(0.2, dot(a, this.F))), k = this.arm ? -1 : 1;
    this.twist = clamp(side * 0.4 - k * (0.12 + 0.35 * this.out) + k * 0.35 * this.raised, -0.8, 0.8);
    for (let n = 0; n < 2; n++) {
      const g = this.feet[n], to = mad(this.footing(n), this.v, 0.1 + 0.08 * Math.min(1, this.tilt * 2));
      if (g.t >= 1) { if (len(sub(g.at, to)) > 0.14 && this.feet[1 - n].t >= 0.6) { g.t = 0; g.from = g.at; } }
      else { g.t = Math.min(1, g.t + dt / (this.lunge > 0 || this.tilt > 0.2 ? 0.13 : 0.18)); g.at = mix(g.from, to, g.t); g.y = Math.sin(g.t * Math.PI) * 0.05; }
      const o = sub(g.at, this.pos); if (len(o) > 0.7) g.at = add(this.pos, most(o, 0.7));
    }
  }
  /** The arm: pulls the point of the sword to where the player aims, as hard as it can and no harder. */
  swing(dt) {
    const power = this.strength;
    this.flicks(dt, power);
    if (this.floored > 0 && !this.down) {
      // Knocked down, but still holding on: the sword goes with the hand and lies along the ground.
      const w = this.p[WRIST[this.arm]], fore = unit(sub(w, this.p[ELBOW[this.arm]])), to = unit([fore[0], fore[1] * 0.2, fore[2]], this.F); this.h = w; this.hv = this.pv[WRIST[this.arm]];
      this.w = mul(cross(this.d, to), 9); this.spin(mul(this.w, dt)); return;
    }
    if (this.down) {
      this.hv = mad(mul(this.hv, 1 - dt * 3), UP, -9.8 * dt); this.w = mul(this.w, 1 - dt * 4);
      if (this.h[1] < 0.04 && this.hv[1] < 0) { this.hv = [this.hv[0] * 0.98, 0, this.hv[2] * 0.98]; this.h = [this.h[0], 0.04, this.h[2]]; }
      const t = this.tip()[1]; if (t > 0.03) this.w = mad(this.w, unit(cross(this.d, UP), [1, 0, 0]), -20 * dt); else { this.w = mul(this.w, 0.9); if (t < 0.02) this.spin(mul(unit(cross(this.d, UP), [1, 0, 0]), (0.02 - t) * 0.6)); }
    } else {
      const g = this.pose(), path = this.follow(g); this.P = g.P; let to = path.dir;
      // Stuck, with the arm drawn in: pull straight back out, wherever the cursor is.
      if (this.stuck?.t.wedged && !this.input.reach) { g.hand = mad(this.h, this.d, -0.25); to = this.d; path.left = 0; this.freed = 0.3; }
      else if (this.freed > 0) { this.freed -= dt; g.hand = mad(this.p[SHOULDER[this.arm]], unit(sub(g.hand, this.p[SHOULDER[this.arm]])), Rules.fold + 0.02); if (this.freed > 0.15) { to = this.d; path.left = 0; } } // and stay back a moment once it's out
      const hurt = 1 - this.armPower(this.arm), shake = hurt * 0.08 + Math.max(0, 0.3 - this.breath) * 0.12;
      if (shake > 0.001) to = unit(add(to, [shake * Math.sin(this.time * 31), shake * Math.sin(this.time * 27 + 2), shake * Math.sin(this.time * 23 + 4)]));
      // Go as fast as still allows stopping there in time.
      // Reaching out, it doesn't slow down for the end: a thrust lands with everything behind it.
      const going = this.input.reach && len(sub(this.h, this.p[SHOULDER[this.arm]])) < Rules.reach - 0.04 && dot(sub(g.hand, this.h), this.d) > 0.02;
      const acc = Rules.push * power / Rules.weight + 1, x = mad(sub(g.hand, this.h), this.d, going ? 0.15 : 0), l = len(x) || 1e-9, own = sub(this.hv, this.v);
      let f = mul(sub(mul(x, Math.min(26, Math.sqrt(1.5 * acc / l))), own), 1 / 0.012); const F = len(f);
      f = most(f, acc * (dot(f, own) < -0.2 * F ? Rules.brace : 1));
      const spin = Rules.twist * power / Rules.swing + 1, ax = unit(cross(this.d, to), unit(cross(this.d, UP), [1, 0, 0]));
      let tw = mul(sub(mul(ax, Math.min(path.left * 30, Math.sqrt(1.5 * spin * path.left))), this.w), 1 / 0.012);
      tw = most(tw, spin * (dot(tw, this.w) < 0 ? Rules.brace : 1));
      this.sway(SHOULDER[this.arm], mul(f, -Rules.weight * dt * Rules.balance.recoil)); this.hv = mad(this.hv, f, dt); this.w = off(mad(this.w, tw, dt), this.d);
      // The wrist: brings the edge round to where the blade is headed. Either edge will do.
      const head = off(to, this.d), far = len(head);
      if (far > 0.1 && !this.stuck) {
        let e = mul(head, 1 / far); if (dot(e, this.e) < 0) e = mul(e, -1);
        const r = Math.atan2(dot(cross(this.e, e), this.d), dot(this.e, e)), can = Rules.roll * (0.3 + 0.7 * power) * dt;
        this.e = unit(rotate(this.e, mul(this.d, clamp(r * dt * 30, -can, can))));
      }
      const work = (Math.abs(dot(f, own)) * Rules.weight + Math.abs(dot(tw, this.w)) * Rules.swing) * dt;
      this.breath = clamp(this.breath + (Rules.rest * this.lungs * dt - work) / Rules.breath, 0, 1);
    }
    this.h = mad(this.h, this.hv, dt); this.spin(mul(this.w, dt)); this.hold();
  }
  /** Once the blade is stuck, quick movements of the mouse are bursts of force on it. Arm out: the way the cursor goes, a lever on the limb.
      Arm drawn in: towards you pulls the blade back out. Away from you does nothing, so that the hand can go back for another pull. */
  flicks(dt, power) {
    const i = this.input, F = Rules.flick, l = this.last, fade = Math.exp(-dt / F.over / clamp(i.time, 0.05, 1)); this.last = i.aim;
    this.flick = this.flick.map((x, n) => (x + (l ? (i.aim[n] - l[n]) * F.away : 0)) * fade);
    const fx = this.flick[0], fy = i.reach ? this.flick[1] : Math.min(0, this.flick[1]), far = Math.hypot(fx, fy) || 1, speed = far / F.over * Math.max(1, i.time);
    const now = this.stuck?.t.wedged && !this.limp ? clamp((speed - F.from) * F.per, 0, F.most) * Math.sqrt(power) : 0, fading = this.stuck ? this.burst * Math.exp(-dt / F.over) : 0; this.burst = Math.max(now, fading > 20 ? fading : 0);
    if (now > 0 && now >= fading) {
      const v = this.view(); this.burstWay = unit(mad(mul(v.right, fx), i.reach ? v.up : this.d, fy)); }
    if (this.burst > 0) {
      this.breath = Math.max(0, this.breath - this.burst * dt * F.cost / Rules.breath);
    }
  }
  /** The hand can't leave the arm, nor fold right back into the shoulder, nor go through the body. */
  hold() {
    if (this.limp) return;
    const S = this.p[SHOULDER[this.arm]], o = sub(this.h, S), d = len(o) || 1e-6, to = clamp(d, Rules.fold, Rules.reach);
    if (d !== to) {
      const n = mul(o, 1 / d), v = dot(sub(this.hv, this.v), n);
      // A hand on a stuck sword stays put. It's the body that's held back.
      if (this.stuck && d > to) { const m = [n[0], 0, n[2]]; const by = clamp(d - to, 0, 0.02); this.pos = mad(this.pos, m, by); if (d > to + 0.015) this.h = mad(S, n, to + 0.015); for (let j = 0; j <= HEAD; j++) this.p[j] = mad(this.p[j], m, by); }
      else this.h = mad(S, n, to);
      if (v * (d - to) > 0) {
        const flat = [n[0], 0, n[2]], m = Rules.grip.arm * Rules.step; let j = v / (1 / Rules.weight + dot(flat, flat) / Rules.body); if (this.stuck) j = clamp(j, -m, m);
        this.hv = mad(this.hv, n, -j / Rules.weight); this.v = mad(this.v, flat, j / Rules.body);
      }
    }
    const a = sub(this.h, this.pos), flat = [a[0], 0, a[2]], r = len(flat); // round the trunk, not through it
    if (r < 0.2 && !this.stuck && this.h[1] < 1.45) { const n = unit(flat, this.F), v = dot(sub(this.hv, this.v), n); this.h = mad(this.h, n, 0.2 - r); if (v < 0) this.hv = mad(this.hv, n, -v); }
  }

  // --- The skeleton ---
  /** Does this joint simply go where it's put? */
  led(j) { return !this.limp && (j <= HEAD || (this.holds >= 1 && (j === ELBOW[this.arm] || j === WRIST[this.arm]))); }
  weight(j) { return Weights[j] + (j === WRIST[1] && !this.shieldLost ? Rules.shield.weight : 0); }
  /** Has this limb nothing left to pull with? */
  slack(j) { if (this.limp) return true; const i = (j - 1) % 2; return j < 9 ? this.armPower(i) < Rules.uselessArm : this.broken.has(['right', 'left'][i] + ' knee'); }
  aim(j, x, dt) {
    const t = this.to[j], v = dt ? most(mul(sub(x, t.x), 1 / dt), 14) : ZERO; this.to[j] = { x, v, a: dt ? most(mul(sub(v, t.v), 1 / dt), 900) : ZERO };
  }
  /** A push on the trunk or head, in newton-seconds: tips it, turns the shoulders, snaps the neck. */
  sway(j, J) {
    const B = Rules.balance;
    if (j === HEAD) { this.hdom = add(this.hdom, mul(cross(this.hd, J), 1 / B.neck)); J = mul(J, 0.6); }
    if (j < 2) { this.hipV += J[1] / 30; this.om = add(this.om, mul(cross(this.up, J), -0.25 / B.sway)); return; }
    this.om = add(this.om, mul(cross(this.up, J), 1 / B.sway));
    if (j !== HEAD) this.twV += dot(cross(sub(this.p[j], mix(this.p[2], this.p[3], 0.5)), J), this.up) / B.twist;
  }
  /** How well it can hold itself up. */
  get steady() { return (0.35 + 0.325 * (this.legs[0] + this.legs[1])) * clamp((this.blood - 0.35) / 0.4, 0.4, 1) * (this.daze > 0 ? 0.55 : 1); }
  /** Where the trunk is: held up by muscle, not nailed there. */
  trunk(dt) {
    const B = Rules.balance, t = this.time, turned = k => add(mul(this.R, Math.cos(k)), mul(this.F, -Math.sin(k))), rise = this.rising > 0;
    const breath = Math.sin(t * (2 + 2.5 * (1 - this.breath)) + this.who) * (0.008 + 0.014 * (1 - this.breath)), up = this.upTo = unit(add(add(mul(this.F, Math.sin(this.lean) + breath), [0, Math.cos(this.lean), 0]), mul(this.R, 0.014 * Math.sin(t * 0.9 + this.who * 2))));
    const lifted = this.feet ? this.feet.findIndex(g => g.t < 1) : -1, hipTo = 0.9 - 0.345 * this.low - Math.max(0, this.lean - 0.1) * 0.2 - (lifted >= 0 ? 0.018 : 0) - 0.12 * Math.min(1, Math.max(0, this.tilt - B.stagger) * 2) - 0.1 * (1 - this.steady);
    if (!dt) { this.up = up; this.hd = unit(add(up, UP)); this.hipY = hipTo; this.tw = this.twist; }
    else {
      const hold = this.steady, k = (rise ? 5.2 : B.quick) ** 2, c = 2 * (rise ? 0.95 : B.damp) * (rise ? 5.2 : B.quick);
      this.tilt = between(this.up, up);
      // Starting and stopping leaves the weight of the trunk behind.
      const jolt = mul(sub(this.v, this.vWas), 1); this.vWas = this.v; this.om = add(this.om, mul(cross(this.up, jolt), this.lunge > 0 ? -0.12 : -0.45));
      this.om = mad(this.om, most(sub(mul(unit(cross(this.up, up), ZERO), this.tilt * k), mul(this.om, c)), (rise ? 90 : B.most) * hold), dt);
      if (!rise) this.om = mad(this.om, unit(cross(up, this.up), ZERO), Math.sin(this.tilt) * B.topple * dt); // its own weight, once it leans
      this.om = most(off(this.om, this.up), 9); this.up = unit(rotate(this.up, mul(this.om, dt)));
      this.twV += ((this.twist - this.tw) * 230 - this.twV * 27) * dt; this.tw = clamp(this.tw + this.twV * dt, -1.3, 1.3);
      const hq = rise ? 6 : 15; this.hipV += ((hipTo - this.hipY) * hq * hq * (rise ? 1 : hold) - this.hipV * hq * 1.3) * dt; this.hipY = Math.max(0.2, this.hipY + this.hipV * dt);
      const face = unit(add(this.up, UP), this.up); this.hdom = mad(this.hdom, sub(mul(cross(this.hd, face), 260), mul(this.hdom, 26)), dt); this.hdom = most(off(this.hdom, this.hd), 16); this.hd = unit(rotate(this.hd, mul(this.hdom, dt)));
      const a = between(this.up, this.hd); if (a > 0.75) this.hd = rotate(this.up, mul(unit(cross(this.up, this.hd)), 0.75));
      const over = lifted >= 0 ? mul(sub(this.feet[1 - lifted].at, this.pos), 0.16) : ZERO; this.weightOver = mix(this.weightOver, over, 1 - Math.exp(-dt * 9)); // weight goes over the foot that's down
    }
    const u = this.up, hip = add(this.pos, [this.weightOver[0], this.hipY, this.weightOver[2]]); let hr = turned(this.tw * 0.3), sr = turned(this.tw);
    if (rise && this.lay) { const q = smooth(1 - this.rising); hr = unit(mix(this.lay, hr, q), hr); sr = unit(mix(this.lay, sr, q), sr); }
    hr = unit(off(hr, u), this.R); sr = unit(off(sr, u), hr); const nape = mad(hip, u, Trunk);
    this.aim(0, mad(hip, hr, HalfHip), dt); this.aim(1, mad(hip, hr, -HalfHip), dt); this.aim(2, mad(nape, sr, HalfShoulder), dt); this.aim(3, mad(nape, sr, -HalfShoulder), dt); this.aim(HEAD, mad(nape, this.hd, Skull), dt);
    for (let j = 0; j <= HEAD; j++) { this.p[j] = this.to[j].x; this.pv[j] = this.to[j].v; }
  }
  /** Goes down, alive: everything lets go for a moment. */
  floor() {
    if (this.limp) return false;
    this.floored = Rules.balance.floor; this.rising = 0; this.lying = 0; this.raised = 0; this.lunge = 0; this.touch.clear(); this.stuck = null; this.way = []; this.holds = 0; return true;
  }
  /** Lying there, then gathering itself: getting up starts from wherever the body ended. */
  lie(dt) {
    const p = this.p, hips = mix(p[0], p[1], 0.5), nape = mix(p[2], p[3], 0.5); this.pos = most([hips[0], 0, hips[2]], Rules.room); this.hipY = hips[1]; this.tilt = 0;
    const calm = Math.max(...this.pv.map(len)) < 2.2; this.floored -= calm || this.lying > 0.45 ? dt : dt * 0.3; if (this.floored > 0) return;
    this.floored = 0; this.rising = 1; this.up = unit(sub(nape, hips)); this.om = ZERO; this.hipV = 0; this.hd = unit(sub(p[HEAD], nape)); this.hdom = ZERO; this.lay = unit(sub(p[2], p[3])); this.weightOver = [hips[0] - this.pos[0], 0, hips[2] - this.pos[2]]; this.v = this.vWas = ZERO; this.tw = this.twist = this.twV = 0; this.holds = 0;
    this.h = p[WRIST[this.arm]]; this.hv = this.w = ZERO; for (let j = 0; j < p.length; j++) this.to[j] = { x: p[j], v: ZERO, a: ZERO };
    for (const i of [0, 1]) this.feet[i] = { at: [p[ANKLE[i]][0], 0, p[ANKLE[i]][2]], from: ZERO, t: 1, y: 0 };
  }
  /** Where every limb should be, standing. */
  stance(dt) {
    const P = this.p;
    for (let i = 0; i < 2; i++) {
      const out = mul(this.R, i ? -1 : 1), g = this.feet[i], H = P[HIP[i]], want = add(g.at, [0, 0.095 + g.y, 0]), leg = sub(want, H), A = mad(H, leg, clamp(len(leg), 0.3, 0.8655) / len(leg));
      const [k, kh] = bend(H, A, Rules.thigh, Rules.shin, mad(this.F, out, i ? 0.45 : 0.15)); this.aim(KNEE[i], k, dt); this.aim(ANKLE[i], A, dt); this.lead(i, kh, dt);
      const S = P[SHOULDER[i]]; let W;
      if (i === this.arm) W = mad(this.h, this.d, -0.02);
      else {
        // The shield hangs at the side, or comes up between its bearer and the point they aim at.
        const r = smooth(this.raised), chest = mix(P[2], P[3], 0.6), to = unit(sub(this.P || mad(chest, this.F, 1), chest)), a = between(this.F, to), n = a > 1.2 ? rotate(this.F, mul(unit(cross(this.F, to)), 1.2)) : to;
        const low = mad(mad(add(S, [0, -0.4, 0]), out, 0.12), this.F, 0.12);
        W = i === 1 && !this.shieldLost ? mix(low, mad(chest, n, Rules.shield.out), r) : low;
        const o = sub(W, S), l = len(o); W = mad(S, o, clamp(l, Rules.fold, 0.555) / l);
        if (i === 1) { const face = unit(mix(unit(mad(out, this.F, 0.5)), unit([n[0], n[1] * 0.35, n[2]]), r)); /* held upright, however high or low */ this.facing = dt ? unit(mix(this.facing, face, 1 - Math.exp(-dt * 22))) : face; }
      }
      const [e, eh] = bend(S, W, Rules.upper, Rules.lower, add(mul(out, 0.55), mad([0, -0.8, 0], this.F, -0.15))); this.aim(ELBOW[i], e, dt); this.aim(WRIST[i], W, dt); this.lead(2 + i, eh, dt);
    }
  }
  /** Turns a limb in its socket so that it bends the way it means to. A limb only turns so fast, so forcing it round isn't free. */
  lead(k, axis, dt) { const h = Hinges[k], u = unit(sub(this.p[h.j], this.p[h.a]), [0, -1, 0]); this.axis[k] = unit(off(dt ? mix(this.axis[k], axis, 1 - Math.exp(-dt * 14)) : axis, u), axis); }
  /** How a knee or an elbow is bent: the natural way, and sideways. */
  bent(k) {
    const h = Hinges[k], u = unit(sub(this.p[h.j], this.p[h.a])), c = unit(sub(this.p[h.c], this.p[h.j]), u), n = unit(off(this.axis[k], u)), q = cross(n, u);
    let a = Math.atan2(dot(c, q), dot(c, u)); if (a < -2.4) a += Math.PI * 2; return { a, side: Math.asin(clamp(dot(c, n), -1, 1)), u, c, n, q };
  }
  /** One step of every joint: where it's meant to be, what pulls it there, how far it may bend. */
  limbs(dt) {
    const p = this.p; this.old = p.slice();
    if (!this.limp) { this.trunk(dt); this.stance(dt); }
    Hinges.forEach((h, k) => this.bends(h, k, dt));
    for (let j = 0; j < p.length; j++) {
      const t = this.to[j];
      if (this.led(j)) { p[j] = t.x; this.pv[j] = t.v; continue; }
      if (this.slack(j)) this.pv[j] = mad(mul(this.pv[j], 1 - dt * 0.8), UP, -9.8 * dt);
      else {
        // Muscle: goes along with the movement by itself, and holds against anything else only as hard as it can.
        const shield = j === WRIST[1] && this.raised > 0, i = (j - 1) % 2;
        const can = (j >= 9 ? (j >= 11 ? Rules.ground : Rules.legs) * (0.4 + 0.6 * this.legs[i]) : shield ? Rules.shield.hold * Math.sqrt(this.armPower(1)) * (0.4 + 0.6 * Math.min(1, this.breath / 0.3)) : Rules.armRest) / this.weight(j);
        const easy = (j === ELBOW[1 - this.arm] || j === WRIST[1 - this.arm]) && this.raised < 0.05; // an arm with nothing to do swings along
        this.pv[j] = mad(this.pv[j], add(most(add(mul(sub(t.x, p[j]), easy ? 900 : 4900), mul(sub(t.v, this.pv[j]), easy ? 46 : 140)), can), mul(t.a, easy ? 0.4 : 1)), dt);
      }
      p[j] = mad(p[j], this.pv[j], dt);
    }
    const going = this.limp && this.drift();
    // Bones keep their length.
    for (let n = 0; n < 6; n++) {
      if (this.limp) {
        this.bone(0, 1, HalfHip * 2); this.bone(2, 3, HalfShoulder * 2); const d = Math.hypot(Trunk, HalfShoulder - HalfHip), x = Math.hypot(Trunk, HalfShoulder + HalfHip), s = Math.hypot(Skull, HalfShoulder);
        this.bone(0, 2, d); this.bone(1, 3, d); this.bone(0, 3, x); this.bone(1, 2, x); this.bone(2, HEAD, s); this.bone(3, HEAD, s);
        for (const i of HIP) if (len(sub(p[HEAD], p[i])) < 0.62) this.bone(i, HEAD, 0.62);
      }
      for (let i = 0; i < 2; i++) {
        this.bone(HIP[i], KNEE[i], Rules.thigh); this.bone(KNEE[i], ANKLE[i], Rules.shin);
        if (this.limp || i !== this.arm || this.holds < 1) { this.bone(SHOULDER[i], ELBOW[i], Rules.upper); this.bone(ELBOW[i], WRIST[i], Rules.lower); }
      }
      for (let j = 0; j < p.length; j++) if (!this.led(j)) { const low = j < 4 ? 0.11 : j === HEAD ? 0.09 : j >= 9 ? 0.075 : 0.045; if (p[j][1] < low) p[j] = [lerp(p[j][0], this.old[j][0], 0.25), low, lerp(p[j][2], this.old[j][2], 0.25)]; }
    }
    if (!this.limp && this.holds < 1) for (const j of [ELBOW[this.arm], WRIST[this.arm]]) p[j] = mix(p[j], this.to[j].x, smooth(this.holds));
    this.stops();
    for (let j = 0; j < p.length; j++) if (!this.led(j)) this.pv[j] = most(mul(sub(p[j], this.old[j]), 1 / dt), this.limp ? Math.max(0.4, 7 - 4 * (this.lying = (this.lying || 0) + dt / p.length)) : 14); // a body comes to rest
    if (going) {
      // A fallen body can't push itself along: bones and joints only pass movement on, and the floor only takes it away.
      const now = this.drift(), extra = [now[0] - going[0], Math.max(0, now[1] - Math.max(going[1], 0.05)), now[2] - going[2]], low = p[0][1] < 0.3 ? 1 - 4 * dt : 1;
      // Muscle doesn't let go all at once: at first the parts still move together, so it crumples like a weight and not like string.
      const tone = Math.max(0, 1 - (this.lying || 0) * 1.6) * 7 * dt;
      for (let j = 0; j < p.length; j++) this.pv[j] = mul(mix(sub(this.pv[j], extra), sub(now, extra), tone), low);
    }
    this.place();
  }
  /** How fast the body moves as a whole. */
  drift() { let v = ZERO, m = 0; for (let j = 0; j < this.p.length; j++) { v = mad(v, this.pv[j], this.weight(j)); m += this.weight(j); } return mul(v, 1 / m); }
  bone(i, j, length) {
    const d = sub(this.p[j], this.p[i]), l = len(d) || 1e-9, wa = this.led(i) ? 0 : 1 / this.weight(i), wb = this.led(j) ? 0 : 1 / this.weight(j), w = wa + wb; if (!w) return;
    const m = (l - length) / l / w; this.p[i] = mad(this.p[i], d, m * wa); this.p[j] = mad(this.p[j], d, -m * wb);
  }
  /** A knee or elbow at the end of its range pushes back like a stiff spring, and breaks if that takes too much. */
  bends(h, k, dt) {
    if (this.led(h.j)) return;
    const u = unit(sub(this.p[h.j], this.p[h.a]), [0, -1, 0]); this.axis[k] = unit(off(this.axis[k], u), unit(off(this.F, u)));
    const b = this.bent(k), broken = this.broken.has(h.name), back = b.a < (broken ? -Broken : 0) ? (broken ? -Broken : 0) - b.a : b.a > Folds ? Folds - b.a : 0, free = broken ? 1 : Aside * 0.4, aside = Math.abs(b.side) > free ? Math.abs(b.side) - free : 0;
    if (!back && !aside) return;
    const force = Math.max(back, aside) * Rules.stiff;
    if (!broken && force > Rules[h.breaks] && this.handled[(h.breaks === 'knee' ? 2 : 0) + h.limb] > Rules.felt) { this.snap(h, force); return; }
    const wrong = sub(mul(b.q, back), mul(b.n, aside * Math.sign(b.side))), L = h.breaks === 'knee' ? Rules.shin : Rules.lower, n = unit(wrong), rate = dot(sub(this.pv[h.c], this.pv[h.j]), n) / L;
    const j = Math.max(0, Rules.stiff * (len(wrong) - 0.02 * rate)) * dt / L;
    if (!this.led(h.c)) this.pv[h.c] = mad(this.pv[h.c], n, j / this.weight(h.c)); this.pv[h.j] = mad(this.pv[h.j], n, -j / this.weight(h.j));
  }
  /** The last word, from the body outward: every bone its length, and no joint further than it goes. */
  stops() {
    const p = this.p, up = unit(sub(mix(p[2], p[3], 0.5), mix(p[0], p[1], 0.5)));
    if (this.limp) { const n = mix(p[2], p[3], 0.5), h = unit(sub(p[HEAD], n)), a = between(up, h); if (a > 0.7) p[HEAD] = mad(n, rotate(up, mul(unit(cross(up, h)), 0.7)), Skull); }
    Hinges.forEach((h, k) => {
      if (this.led(h.j)) return;
      const knee = h.breaks === 'knee', l1 = knee ? Rules.thigh : Rules.upper, l2 = knee ? Rules.shin : Rules.lower, was = p[h.j];
      const right = unit(sub(p[knee ? 0 : 2], p[knee ? 1 : 3])), out = mul(right, h.limb ? -1 : 1), fwd = unit(cross(up, right)), [least, far, inw, outw] = Sockets[h.breaks];
      let u = unit(sub(was, p[h.a]), [0, -1, 0]); const s = Math.asin(clamp(dot(u, out), -1, 1)); let a = Math.atan2(dot(u, fwd), -dot(u, up)); if (a < -2) a += Math.PI * 2;
      const s2 = clamp(s, -inw, outw), a2 = Math.abs(s) > 1.4 ? a : clamp(a, least, far);
      if (s2 !== s || a2 !== a) u = add(mul(out, Math.sin(s2)), add(mul(fwd, Math.sin(a2) * Math.cos(s2)), mul(up, -Math.cos(a2) * Math.cos(s2))));
      p[h.j] = mad(p[h.a], u, l1); if (this.led(h.c)) return; p[h.c] = add(p[h.c], sub(p[h.j], was));
      if (this.limp && knee) this.axis[k] = mix(this.axis[k], mul(right, -1), 0.05); // fallen, a leg still only turns so far in its hip
      this.axis[k] = unit(off(this.axis[k], u), unit(off(fwd, u)));
      const b = this.bent(k), broken = this.broken.has(h.name), ba = clamp(b.a, -(broken ? Broken : 0) - Give, Folds + Give), w = broken ? 1 : Aside, bs = clamp(b.side, -w, w);
      const c = add(mul(b.n, Math.sin(bs)), add(mul(b.u, Math.cos(ba) * Math.cos(bs)), mul(b.q, Math.sin(ba) * Math.cos(bs))));
      p[h.c] = mad(p[h.j], c, l2);
    });
  }
  snap(h, force) {
    this.broken.add(h.name); this.snapped = { name: h.name, force, joint: h.j };
    if (h.breaks === 'knee') this.legs[h.limb] *= 0.05; else this.arms[h.limb] *= 0.05;
  }
  settle() { this.trunk(0); this.stance(0); this.p = this.to.map(t => t.x); this.pv = this.p.map(() => ZERO); this.place(); }
  /** Puts the body where its joints are, each part with its own forward and right. */
  place() {
    const p = this.p, sum = e => { let x = ZERO; for (const [j, w] of e) x = mad(x, p[j], w); return x; };
    const nape = mix(p[2], p[3], 0.5), hips = mix(p[0], p[1], 0.5), up = unit(sub(nape, hips)), chestF = unit(cross(up, sub(p[2], p[3]))), hipF = unit(cross(up, sub(p[0], p[1])));
    for (let n = 0; n < Body.length; n++) {
      const B = Body[n], q = this.parts[n], arm = ArmParts.includes(B.kind); q.a = sum(B.ends[0]); q.b = sum(B.ends[1]);
      let f = n === 3 ? hipF : chestF;
      if (n > 3) {
        const i = B.limb, h = this.axis[arm ? 2 + i : i];
        if (B.kind === 'hand') { const w = p[WRIST[i]]; q.b = mad(w, !this.limp && i === this.arm && this.holds >= 1 ? this.d : unit(sub(w, p[ELBOW[i]])), 0.055); if (q.b[1] < 0.04) q.b = [q.b[0], 0.04, q.b[2]]; }
        if (B.kind === 'foot') {
          // A foot on the floor lies flat. Off it, it hangs from the shin.
          const a = p[ANKLE[i]], s = unit(sub(a, p[KNEE[i]])), t = unit(off(cross(s, h), s)), loose = this.limp ? 1 : clamp(len(sub(a, this.to[ANKLE[i]].x)) / 0.12 - 0.3, 0, 1);
          const toe = unit(mix(unit(mad(this.F, this.R, i ? -0.6 : 0.1)), t, loose)), heel = mad(a, mix([0, -1, 0], s, loose), 0.06); q.a = mad(heel, toe, -0.03); q.b = mad(heel, toe, 0.15);
          for (const e of ['a', 'b']) if (q[e][1] < 0.036) q[e] = [q[e][0], 0.036, q[e][2]];
        }
        const u = unit(sub(q.b, q.a)); f = arm ? cross(h, u) : cross(u, h);
        if (B.kind === 'foot') f = UP;
      }
      const d = sub(q.b, q.a); q.l = len(d) || 1e-9; q.u = mul(d, 1 / q.l); q.f = unit(off(f, q.u), unit(off([0.2, 0.3, 0.9], q.u))); q.s = cross(q.f, q.u);
      q.full = q.l; if (this.cut[n] > 0 && this.cut[n] < 1) { q.b = mix(q.a, q.b, this.cut[n]); q.l *= this.cut[n]; }
    }
    this.board = { c: mad(p[WRIST[1]], this.facing, 0.075), n: this.facing };
  }

  /** How fast a place on the body moves, `t` along part n, how easily it's pushed, and pushing it. */
  moves(n, t) { let v = ZERO; const [a, b] = Body[n].ends; for (const [j, w] of a) v = mad(v, this.pv[j], w * (1 - t)); for (const [j, w] of b) v = mad(v, this.pv[j], w * t); return v; }
  carried(n, t) { const m = new Map(), [a, b] = Body[n].ends; for (const [e, k] of [[a, 1 - t], [b, t]]) for (const [j, w] of e) m.set(j, (m.get(j) || 0) + w * k); return m; }
  yields(j) { return !this.led(j) ? 1 / this.weight(j) : j <= HEAD ? 1 / Rules.body : j === WRIST[this.arm] ? 1 / Rules.weight : 0.24; }
  heft(n, t) { let k = 0; for (const [j, u] of this.carried(n, t)) k += u * u * this.yields(j); return k; }
  push(n, t, J) {
    if (n > 9 && !this.limp) this.hipV = Math.max(Math.min(this.hipV, -0.9), this.hipV - len(J) * 0.05); // a hit leg gives
    if (n >= 4 && !this.leaned) this.handled[Math.floor((n - 4) / 3)] += len(J);
    for (const [j, u] of this.carried(n, t)) {
      this.pv[j] = mad(this.pv[j], J, u * this.yields(j));
      if (!this.led(j)) continue;
      const flat = [J[0] * u, 0, J[2] * u];
      if (j <= HEAD) { this.v = mad(this.v, flat, 1 / Rules.body); this.sway(j, mul(J, u)); }
      else if (j === WRIST[this.arm]) this.hv = mad(this.hv, J, u / Rules.weight);
      else {
        this.v = mad(this.v, flat, 0.5 / Rules.body); this.hv = mad(this.hv, J, u / 2 / Rules.weight);
        // The sword arm, stretched out: is this pushing its elbow the wrong way?
        const o = sub(this.h, this.p[SHOULDER[this.arm]]), d = len(o);
        if (d > 0.52) { const away = cross(mul(o, 1 / d), this.axis[2 + this.arm]); this.strain += Math.max(0, -dot(J, away) * u) * 0.142 / 0.01; }
      }
    }
  }
  /** From a part's own measure (along it, forward of its middle, right of its middle) to the world, and back. Right is squeezed, so that a wide part is round. */
  world(n, [x, y, z]) { const q = this.parts[n]; return mad(mad(mad(q.a, q.u, x), q.f, y), q.s, z * Body[n].wide); }
  local(n, w) { const q = this.parts[n], d = sub(w, q.a); return [dot(d, q.u), dot(d, q.f), dot(d, q.s) / Body[n].wide]; }
  /** Out of the skin, in the world, from a direction in a part's own measure. `k`: metres in the world for each one there. */
  outward(n, x) { const q = this.parts[n], v = mad(mad(mul(q.u, x[0]), q.f, x[1]), q.s, x[2] / Body[n].wide), l = len(v) || 1e-9; return { n: mul(v, 1 / l), k: 1 / l }; }
}

class Duel {
  constructor(gap = 2.6) {
    this.fighters = [new Fighter(0, [0, 0, -gap / 2], 0), new Fighter(1, [0, 0, gap / 2], Math.PI)];
    this.time = 0; this.events = []; this.over = null; this.clash = 0; this.met = null;
  }
  tell(e) { this.events.push(e); }

  /** Moves everything on by one small step. */
  step(dt = Rules.step) {
    const [a, b] = this.fighters;
    this.time += dt; this.clash -= dt;
    const pa = a.pos, pb = b.pos; a.walk(dt, pb); b.walk(dt, pa);
    if (!a.down && !b.down) { const x = sub(b.pos, a.pos), l = len(x) || 1e-6; if (l < Rules.apart) { const m = mul(x, (Rules.apart - l) / l / 2); a.pos = sub(a.pos, m); b.pos = add(b.pos, m);
      // Running into each other is a shove, for both.
      const n = mul(x, 1 / l), hard = dot(sub(a.v, b.v), n); if (hard > 0.6 && !a.limp && !b.limp) { const J = mul(n, hard * 9); a.v = mad(a.v, n, -hard * 0.55); b.v = mad(b.v, n, hard * 0.55); b.sway(2, J); b.sway(3, J); a.sway(2, mul(J, -0.4)); a.sway(3, mul(J, -0.4)); if (hard > 1.5) this.tell({ type: 'shove', x: mix(a.p[2], b.p[2], 0.5), speed: hard }); } } }
    a.swing(dt); b.swing(dt);
    if (!a.limp && !b.limp) { this.steel(a, b); this.guard(a, b); this.guard(b, a); } else this.met = null;
    a.hold(); b.hold(); a.limbs(dt); b.limbs(dt);
    for (const f of this.fighters) { f.held = f.stuck; f.stuck = null; }
    this.strike(a, b, dt); this.strike(b, a, dt);
    for (const f of this.fighters) { this.crack(f, dt); this.suffer(f, dt); if (f.tilt > Rules.balance.fall && !f.rising) this.knock_down(f); }
    if (!this.over && (a.down || b.down)) {
      const other = a.down ? b : a; // whoever is bleeding out in the next second or two falls as well: both can lose
      if (other.down || this.time - (this.fell ??= this.time) > 1.6) this.over = { winner: a.down && b.down ? -1 : a.down ? 1 : 0 };
    }
  }

  knock_down(f) { if (f.floor()) { f.tilt = 0; this.tell({ type: 'floor', on: f.who, x: f.p[0] }); } }

  /** Sword against sword: the two can't pass through each other. Whoever has more blade behind the contact gives way more. */
  steel(a, b) {
    const L = Rules.blade, was = this.met, c = pass(a.h, a.d, b.h, b.d, was?.n);
    if (!c || c.s < -0.03 || c.t < -0.03 || c.s > L || c.t > L) { this.met = null; return; }
    const side = was ? was.side : Math.sign(c.gap) || 1; this.met = { n: c.n, side };
    const through = Rules.thick - c.gap * side; if (through <= 0) return;
    const s = Math.max(0, c.s), t = Math.max(0, c.t); let n = mul(c.n, side);
    // The cross-guard keeps their blade off your hand.
    if (t < 0.09) n = unit(mad(n, b.d, 0.8)); else if (s < 0.09) n = unit(mad(n, a.d, -0.8));
    this.knock(a, s, b, t, n, through);
  }
  /** Two hard things, meeting. n is the way the first one is pushed. */
  knock(a, s, b, t, n, through, board) {
    // A board driven back against its bearer has the whole body behind it.
    const w = b.p[WRIST[1]], back = board && Math.hypot(w[0] - b.pos[0], w[2] - b.pos[2]) < 0.26;
    const va = a.speed(s), vb = board ? b.pv[WRIST[1]] : b.speed(t), rel = sub(va, vb), into = -dot(rel, n), ka = a.give(s, n), kb = board ? 1 / (back ? Rules.body : b.weight(WRIST[1])) : b.give(t, n), sum = ka + kb;
    const shove = (m, j) => { a.hit(s, m, j); if (board) { b.pv[WRIST[1]] = mad(b.pv[WRIST[1]], m, -j * kb); b.handled[1] += j; if (back) b.v = mad(b.v, [m[0], 0, m[2]], -j * kb); } else b.hit(t, m, -j); };
    if (into > 0) {
      const j = into * 1.25 / sum; shove(n, j);
      const slide = off(rel, n), sl = len(slide); if (sl > 0.05) { const m = mul(slide, -1 / sl); shove(m, Math.min(j * (board && s === Rules.blade ? 1 : 0.2), sl / (a.give(s, m) + (board ? kb : b.give(t, m))))); } // they rub, and a point catches in a board
      if (board) b.breath = Math.max(0, b.breath - into * into / (2 * sum) * Rules.shield.block / Rules.breath);
      if (into > 2.5 && this.clash <= 0) {
        this.clash = 0.12; const fast = board || len(va) > len(vb) ? a : b, held = fast === a ? b : a;
        this.tell({ type: 'clash', x: a.tip(s), speed: into, by: fast.who, on: held.who, at: (held === a ? s : t) / Rules.blade, shield: !!board });
      }
    }
    const by = Math.min(through, 0.02) + 0.0003; a.shift(s, n, by * ka / sum);
    if (board) b.p[WRIST[1]] = mad(b.p[WRIST[1]], n, -by * kb / sum); else b.shift(t, n, -by * kb / sum);
  }
  /** Sword a against b's shield: a round board. */
  guard(a, b) {
    if (b.raised < 0.6 || b.shieldLost) return;
    const { c, n } = b.board, L = Rules.blade, tip = a.tip(), h0 = dot(sub(a.h, c), n), h1 = dot(sub(tip, c), n);
    if (h0 * h1 > 0) return;
    const s = h0 / (h0 - h1) * L, o = off(sub(a.tip(s), c), n), r = len(o); if (r > Rules.shield.r) return;
    // Only just past the rim: pushed out sideways. Otherwise: back out of the face.
    const rim = Rules.shield.r - r, deep = Math.abs(h1), out = mul(o, 1 / (r || 1));
    if (rim < deep && rim < 0.05) this.knock(a, s, b, 0, unit(off(out, a.d), out), rim, true); else this.knock(a, L, b, 0, mul(n, Math.sign(h0)), deep, true);
  }

  /** Sword a against body b. */
  strike(a, b, dt) {
    const L = Rules.blade, from = a.tip(0.07), tip = a.tip();
    for (let n = 0; n < Body.length; n++) {
      if (!b.cut[n] || (n === 9 && b.raised > 0.6)) continue; // gone, or strapped in behind the shield
      const spec = Body[n], q = b.parts[n]; let t = a.touch.get(n);
      if (!t) { const m = sub(mix(from, tip, 0.5), mix(q.a, q.b, 0.5)); if (dot(m, m) > (q.l / 2 + 0.65) ** 2) continue; }
      const c = nearest(b.local(n, from), b.local(n, tip), ZERO, [q.l, 0, 0]);
      if (c.d > spec.r + (t ? 0.003 : 0)) { if (t) { this.report(a, b, t); a.touch.delete(n); } continue; }
      c.t *= b.cut[n]; const s = 0.07 + c.s * (L - 0.07), bv = b.moves(n, c.t), o = b.outward(n, c.d < 1e-6 ? [0, 1, 0] : mul(c.x, 1 / c.d));
      const resting = t && t.kind === 'cut' && !t.wound && t.depth < 0.001 && s > L - 0.035; // a point laid on the skin can still be pushed in
      if (!t || resting) {
        if (a.limp || b.down) continue;
        const v = sub(a.speed(s), bv), al = dot(v, a.d), across = len(off(v, a.d)), square = -dot(a.d, o.n), point = s > L - 0.035 && al > 0.3 && al > across * (len(a.w) < 5 ? 0.4 : 0.75) && square > 0.35;
        const leant = resting && a.input.reach && square > 0.6;
        if (!t || point || leant) {
        const speed = len(v), into = -dot(v, o.n), keen = point || leant ? 1 : a.keen(v);
        t = { n, kind: point || leant ? 'thrust' : 'cut', depth: 0, bone: 0, speed, energy: 0, keen, angle: Math.asin(clamp(into / (speed || 1), 0, 1)) * 180 / Math.PI, at: s / L, found: [], trace: [], age: 0, still: 0, now: 0, loose: 0, wedged: false };
        if (point || leant) { let back = 0; while (back < 0.12 && this.deep(b, n, a.tip(L - back)) > 0) back += 0.002; t.hole = b.local(n, a.tip(L - back)); }
        a.touch.set(n, t);
        }
      }
      t.age += dt; t.still += dt; const was = t.depth;
      b.leaned = t.wedged && a.burst <= 0; // just leaning on a stuck sword breaks nothing. A blow or a wrench can.
      if (t.kind === 'thrust') this.pierce(a, b, t, spec, bv); else this.slash(a, b, t, spec, c, s, bv, o);
      if (t.depth > 0.008 && !t.out && !t.free) this.wedge(a, b, t, c, s, o, dt);
      b.leaned = false;
      if (t.depth > was + 1e-5) t.still = 0;
      if (t.depth > 0.003) this.find(a, b, t);
      if (t.told && t.depth > t.toldDepth + 0.008) t.told = false;
      if (!t.told && t.age > 0.05 && (t.still > 0.05 || (t.age > 0.15 && t.depth > (t.toldDepth || 0) + 0.02))) this.report(a, b, t);
      if (t.kind === 'thrust' && t.age > 0.02 && t.out) { this.report(a, b, t); a.touch.delete(n); }
    }
  }
  /** How far under the skin a place is. Less than nothing: outside. */
  deep(b, n, w) { const [x, y, z] = b.local(n, w), l = b.parts[n].l; return Body[n].r - Math.hypot(x - clamp(x, 0, l), y, z); }
  /** Spends energy to go from t.depth towards `want`. Gives back what's left. `layer` says what's in the way at a depth. */
  dig(t, want, energy, ease, layer) {
    while (t.depth < want) {
      const d = Math.min(0.001, want - t.depth), [force, bone] = layer(t.depth), need = force * d / (bone ? 1 : ease);
      if (need > energy) { t.depth += force ? energy / need * d : 0; if (bone) t.bone += energy; t.energy += energy; return 0; }
      energy -= need; t.energy += need; if (bone) t.bone += need; t.depth += d;
    }
    return energy;
  }
  slash(a, b, t, spec, c, s, bv, o) {
    if (t.free || c.d < 1e-6) { t.free = true; return; }
    const n = o.n, depth = (spec.r - c.d) * o.k; t.now = Math.max(0, depth);
    const here = b.local(t.n, mad(a.tip(s), n, depth)), last = t.trace[t.trace.length - 1], moved = last ? len(sub(here, last.x)) : 1;
    if (depth <= t.depth) { if (moved > 0.012 && depth > 0.001 && t.depth > 0.001 && t.trace.length < 40) t.trace.push({ x: here, depth }); return; }
    const R = Rules.cut, v = sub(a.speed(s), bv), into = -dot(v, n), k = a.give(s, n) + b.heft(t.n, c.t), keen = a.keen(v); let left = 0;
    if (into > (t.wedged && a.burst > 0 ? 0.2 : R.slowest)) {
      const nl = mul(c.x, 1 / c.d), boneAt = spec.bone ? (spec.r - spec.bone.o * nl[1]) * o.k - spec.bone.r : 9, sh = spec.shell, ease = 1 + Rules.slice * Math.min(1, Math.abs(dot(v, a.d)) / (into + 1));
      // Only as much of the blow as the edge carries goes into cutting. The rest is a knock.
      left = keen > 0.05 ? this.dig(t, depth, into * into / (2 * k) * keen * keen, ease, d => d < Rules.skin ? [R.skin] : d > boneAt ? [R.bone, true] : sh && d > sh.from && d < sh.to ? [sh.force, true] : [spec.bone?.breaks ? R.limb : R.flesh]) : 0;
      if (spec.bone?.breaks && t.speed > Rules.sever.speed && t.keen > Rules.sever.keen && (t.bone > spec.bone.breaks || t.depth > spec.r * Rules.sever.deep)) { this.sever(a, b, t, c.t); t.free = true; return; }
    }
    const after = left > 0 ? Math.sqrt(2 * left * k) : 0;
    if (into > after) { const j = (into - after) / k; a.hit(s, n, j); b.push(t.n, c.t, mul(n, -j)); }
    if (depth > t.depth) a.shift(s, n, Math.min(0.03, depth - t.depth));
    if (t.depth > 0.001 && moved > 0.012 && t.trace.length < 40) t.trace.push({ x: here, depth: t.depth }); else if (last) last.depth = Math.max(last.depth, t.depth);
    if (spec.kind === 'head' && !t.rung && into > 3 && into * into / (2 * k) > 9) { t.rung = true; b.daze = Math.max(b.daze, 0.9); }
  }
  /** Through the bone: the rest of the limb comes off, and the blade goes on through. */
  sever(a, b, t, u) {
    const n = t.n, spec = Body[n], leg = LegParts.includes(spec.kind); b.cut[n] = clamp(u, 0.06, 0.97) ; t.off = true;
    for (const x of Beyond[n]) { b.cut[x] = 0; a.touch.delete(x); }
    b.gone.add(n + 'bone'); t.told = false; this.report(a, b, t);
    this.tell({ type: 'sever', on: b.who, by: a.who, n, at: b.cut[n], part: spec.label, way: a.speed(0.8) });
    if (n === 1) { b.bleed += 0.5; return this.drop(b, 'beheaded'); }
    b.bleed += leg ? 0.055 : 0.035; b.worst = { bleed: 1, say: `lost the ${['right ', 'left '][spec.limb]}${leg ? 'leg' : 'arm'}` };
    if (leg) { b.legs[spec.limb] = 0; if (Math.max(...b.legs) < 0.05) this.drop(b, 'lost both legs'); else this.knock_down(b); }
    else { b.arms[spec.limb] = 0; if (spec.limb === 1) { b.shieldLost = true; b.raised = 0; } }
  }
  pierce(a, b, t, spec, bv) {
    const L = Rules.blade, e = b.world(t.n, t.hole), r = sub(e, a.h), al = dot(r, a.d), depth = L - al;
    if (depth < -0.002) { t.out = true; return; }
    // The blade stays in the hole it made.
    t.now = Math.max(0, depth); const u = clamp(t.hole[0] / b.parts[t.n].full, 0, 1), o = off(r, a.d), ol = len(o), s = clamp(al, 0.05, L);
    if (ol > 0.006) {
      const n = mul(o, 1 / ol), slip = dot(sub(a.speed(s), bv), n);
      if (slip < 0) { const j = -slip / (a.give(s, n) + b.heft(t.n, u)); a.hit(s, n, j); b.push(t.n, u, mul(n, -j)); }
      a.shift(s, n, Math.min(ol, 0.02) * 0.6);
    }
    if (depth <= t.depth) return;
    const R = Rules.thrust, into = dot(sub(a.speed(L), bv), a.d), k = 1 / Rules.weight + b.heft(t.n, u), sh = spec.shell; let left = 0;
    const layer = d => {
      const w = mad(e, a.d, d), under = this.deep(b, t.n, w);
      if (under < 0) return d < 0.02 ? [R.skin] : [20];
      if (under < Rules.skin) return [R.skin];
      if (spec.bone) { const [, y, z] = b.local(t.n, w); if (Math.hypot(y - spec.bone.o, z * spec.wide) < spec.bone.r) return [R.bone, true]; }
      return sh && under > sh.from && under < sh.to ? [sh.force, true] : [R.flesh];
    };
    if (into > (t.wedged && a.burst > 0 ? 0.1 : R.slowest)) left = this.dig(t, depth, into * into / (2 * k), 1, layer);
    else if (a.input.reach && Rules.push * a.strength > layer(t.depth)[0]) { t.depth = Math.min(depth, t.depth + R.creep * Rules.step); left = R.creep ** 2 / 2 / k; } // sharp enough to be leant in
    const after = left > 0 ? Math.sqrt(2 * left * k) : 0;
    if (into > after) { const j = (into - after) / k; a.hv = mad(a.hv, a.d, -j / Rules.weight); b.push(t.n, u, mul(a.d, j)); }
    if (depth > t.depth) a.h = mad(a.h, a.d, -Math.min(0.03, depth - t.depth));
  }
  /** A blade in a wound is held there: by the flesh round it, and hard by a bone it has bitten into. Pulling steadily isn't always enough. */
  wedge(a, b, t, c, s, o, dt) {
    const G = Rules.grip, F = Rules.flick, thrust = t.kind === 'thrust', q = b.parts[t.n], u = thrust ? clamp(t.hole[0] / q.full, 0, 1) : c.t;
    if (thrust) s = clamp(Rules.blade - t.now, 0.05, Rules.blade);
    const hold = ((thrust ? G.thrust : G.cut) * Math.min(t.now, 0.16) + G.bone * (thrust ? 1 : 0.4) * Math.min(1, t.bone / G.bite) * Math.min(1, t.now / t.depth)) / (1 + t.loose);
    // The wrench, by the hand on the hilt. It tears the wound and works the blade loose, along it most of all.
    if (a.burst > 0 && a.held?.t === t) {
      const j = a.burst * dt; a.hv = mad(a.hv, a.burstWay, j / Rules.weight);
      t.loose += j / F.loosen * lerp(0.2, 1, Math.abs(dot(a.burstWay, a.d))) * clamp(1 - len(b.moves(t.n, u)) / 1.5, 0, 1); b.bleed += j * F.tear * Math.min(1, t.now / 0.05); t.wrench = a.burst;
    } else t.wrench = 0;
    // Until something beats the hold, the blade stays exactly where it is in the wound. After that it slides, and is held again where it stops.
    const fixed = t.fix && t.depth <= t.fix.depth + 1e-4; if (!thrust && fixed) s = t.fix.s;
    let r = sub(a.speed(s), b.moves(t.n, u));
    if (thrust) r = mul(a.d, dot(r, a.d)); else { const out = dot(r, o.n); if (out < 0) r = mad(r, o.n, -out); }
    const slip = len(r), n = slip ? mul(r, 1 / slip) : ZERO, k = (thrust ? 1 / Rules.weight : a.give(s, n)) + b.heft(t.n, u), j = Math.min(slip / k, hold * dt), held = slip / k < hold * dt;
    if (thrust) a.hv = mad(a.hv, n, -j / Rules.weight); else a.hit(s, n, -j);
    b.push(t.n, u, mul(n, j));
    if (thrust) { if (held && t.fix && t.fix.now > t.now) { const m = Math.min(0.02, t.fix.now - t.now); a.h = mad(a.h, a.d, m); t.now += m; } else t.fix = { now: t.now, depth: 9 }; }
    else {
      const at = a.tip(s);
      if (held && fixed) { const x = sub(b.world(t.n, t.fix.x), at), l = len(x); if (l > 1e-6) a.shift(s, mul(x, 1 / l), Math.min(0.02, l)); }
      else t.fix = { x: b.local(t.n, at), s, depth: t.depth };
    }
    // The sword is a long lever, and a held blade turns the limb with it.
    const x = mul(q.u, q.full), l2 = q.full * q.full, spin = sub(a.w, mul(cross(x, sub(b.moves(t.n, 1), b.moves(t.n, 0))), 1 / l2)), ease = 1 / Rules.swing + (b.heft(t.n, 0) + b.heft(t.n, 1)) / l2;
    const tw = most(mul(spin, 1 / ease), hold * G.pry * dt), J = mul(cross(tw, x), 1 / l2); a.w = off(mad(a.w, tw, -1 / Rules.swing), a.d); b.push(t.n, 1, J); b.push(t.n, 0, mul(J, -1));
    t.rest = slip < 0.8 ? (t.rest || 0) + dt : 0; if (t.rest > 0.05) t.wedged = true;
    if (hold > G.stuck && (!a.stuck || hold > a.stuck.hold)) a.stuck = { t, on: b.who, hold, s };
  }
  /** Joints bent the wrong way, too hard. */
  crack(f, dt) {
    if (f.strain > Rules.elbow && !f.down) { const h = Hinges[2 + f.arm]; if (!f.broken.has(h.name)) f.snap(h, f.strain); }
    f.strain *= Math.exp(-dt / 0.01);
    if (!f.snapped) return;
    const { name, force, joint } = f.snapped; f.snapped = null; if (name.includes('knee')) this.knock_down(f); this.tell({ type: 'snap', on: f.who, name, force, joint, x: f.p[joint] });
  }
  /** Which nerves, tendons and vessels the steel is touching now. */
  find(a, b, t) {
    const spec = Body[t.n], l = b.parts[t.n].full, tip = a.tip(), from = a.tip(t.kind === 'thrust' ? Rules.blade - t.depth : 0.07);
    for (const i of spec.inside) {
      if (t.found.includes(i)) continue;
      const side = i.inner ? (spec.limb ? i.inner : -i.inner) : i.s, w = x => b.world(t.n, [x * l, i.o, side / spec.wide]);
      if (nearest(from, tip, w(i.t[0]), w(i.t[1])).d > i.r + 0.001) continue;
      t.found.push(i); const key = t.n + i.name; if (b.gone.has(key)) continue; b.gone.add(key);
      const m = spec.limb;
      if (i.arm) b.arms[m] *= 1 - i.arm; if (i.grip) b.grip[m] *= 1 - i.grip; if (i.leg) b.legs[m] *= 1 - i.leg; if (i.breath) b.lungs *= 1 - i.breath;
      if (i.bleed) { b.bleed += i.bleed; b.worst = !b.worst || i.bleed > b.worst.bleed ? i : b.worst; }
      if (i.dead) this.drop(b, i.say);
      t.told = false;
    }
    const breaks = spec.bone?.breaks;
    if (breaks && t.n > 3 && t.bone > breaks && !b.gone.has(t.n + 'bone')) { b.gone.add(t.n + 'bone'); t.broken = true; t.told = false; (ArmParts.includes(spec.kind) ? b.arms : b.legs)[spec.limb] *= 0.1; }
  }
  /** Writes the wound down, once the blade has stopped going deeper. It can be added to while the blade is still in. */
  report(a, b, t) {
    if (t.told && t.depth <= t.toldDepth + 0.004) return;
    const spec = Body[t.n], cm = t.depth * 100, first = !t.wound;
    if (t.depth < 0.0015) { if (first && t.speed > 2.5 && !t.told) this.tell({ type: 'tap', on: b.who, n: t.n, part: spec.label, speed: t.speed, flat: t.keen < 0.35, x: b.parts[t.n].a }); t.told = true; t.toldDepth = t.depth; return; }
    const w = t.wound ??= { n: t.n, kind: t.kind, hole: t.hole, trace: t.trace, part: spec.label, speed: t.speed, angle: t.angle, keen: t.keen, at: t.at, by: a.who, on: b.who, time: this.time, bled: 0, weak: 0 };
    w.depth = t.depth; w.energy = t.energy; w.broken = t.broken; w.off = t.off; w.found = t.found.map(i => i.say);
    if (t.kind === 'thrust') w.end = b.local(t.n, a.tip());
    // Any cut bleeds and weakens a little, more the deeper it is.
    const bled = 0.0012 * Math.pow(cm, 1.3) * (t.kind === 'thrust' ? 0.35 : 1), weak = Math.min(0.5, 0.045 * cm * (t.kind === 'thrust' ? 0.4 : 1)), more = (1 - weak) / (1 - w.weak);
    b.bleed += Math.max(0, bled - w.bled); w.bled = Math.max(bled, w.bled);
    if (ArmParts.includes(spec.kind)) b.arms[spec.limb] *= more; else if (LegParts.includes(spec.kind)) b.legs[spec.limb] *= more;
    w.weak = weak; t.told = true; t.toldDepth = t.depth; if (first) b.wounds.push(w);
    this.tell({ type: 'wound', wound: w, first });
  }
  /** Bleeding, changing hands, falling over. */
  suffer(f, dt) {
    if (f.down) return;
    f.blood = Math.max(0, f.blood - f.bleed * dt);
    if (f.blood <= Rules.faint) return this.drop(f, f.worst ? f.worst.say.split(',')[0] : 'bled out');
    if (f.armPower(f.arm) < Rules.uselessArm) {
      const other = 1 - f.arm; if (f.armPower(other) < Rules.uselessArm) return this.drop(f, 'can’t hold a sword any more');
      f.arm = other; f.swap = Rules.swapTime; f.holds = 0; f.shieldLost = true; f.raised = 0; f.h = f.p[WRIST[other]]; f.hv = f.pv[WRIST[other]]; f.touch.clear(); this.tell({ type: 'swap', on: f.who });
    }
  }
  drop(f, cause) {
    if (f.down) return; f.down = true; f.cause = cause; f.raised = 0; f.lying = 0; f.floored = 0; f.rising = 0;
    const way = dot(f.v, f.F) > 0.9 ? 1 : -1; for (const j of [2, 3, HEAD]) f.pv[j] = mad(f.pv[j], f.F, way * (j === HEAD ? 1.5 : 1.1)); this.tell({ type: 'down', on: f.who, cause });
  }
}

/** Turns a mouse into swordplay, through the same inputs a bot has. The mouse moves a mark to where you want to hit, and the sword waits in a guard.
    With the button held, a flick is one whole stroke through the mark, that way: wind-up, step in, cut, follow through. Letting go without a flick is a thrust at it. */
class Stroke {
  constructor(me, foe) { Object.assign(this, { me, foe, mark: [0, 0.02], at: me.input.aim, state: 'guard', t: 0, held: false, flick: [0, 0], since: 0, used: false, next: null, way: [1, 0], power: 1, pull: [0, 0], move: [0, 0], shield: false }); }
  /** The mouse moved by this much (screen slopes), at this moment (real seconds). */
  mouse(dx, dy, now) {
    if (this.stuck) { this.pull = [this.pull[0] + dx, this.pull[1] + dy]; return; }
    if (!this.held) { this.mark = [clamp(this.mark[0] + dx, -0.62, 0.62), clamp(this.mark[1] + dy, -0.55, 0.5)]; return; }
    if (now - this.last > 0.09 || this.last === undefined) { this.flick = [0, 0]; this.since = now - 0.016; } this.last = now;
    this.flick = [this.flick[0] + dx, this.flick[1] + dy]; const far = Math.hypot(...this.flick);
    if (far < Rules.stroke.flick) return;
    const S = Rules.stroke, stroke = { way: this.flick.map(x => x / far), power: clamp(far / Math.max(0.016, now - this.since) / S.brisk, S.weak, 1) }; this.used = true;
    if (this.state === 'guard' || this.state === 'back') this.begin(stroke);
    else if (this.state === 'wind' && this.t < 0.05 && stroke.way[0] * this.way[0] + stroke.way[1] * this.way[1] > 0.3) { this.way = stroke.way; this.power = Math.max(this.power, stroke.power); } // the flick is still going on
    else if (this.state === 'cut' && stroke.way[0] * this.way[0] + stroke.way[1] * this.way[1] < 0.6) this.next = stroke; // the next one, already asked for
    if (this.state === 'cut') this.flick = [0, 0];
  }
  press() { this.held = true; this.used = false; this.flick = [0, 0]; this.last = undefined; }
  release() { if (this.held && !this.used && !this.stuck && (this.state === 'guard' || this.state === 'back')) { this.state = 'draw'; this.t = 0; this.power = 1; } this.held = false; }
  get stuck() { return this.me.stuck?.t.wedged && this.state !== 'cut' && this.state !== 'thrust'; }
  begin(s) { this.way = s.way; this.power = s.power; this.state = 'wind'; this.t = 0; this.next = null; this.from = this.at; }
  side(k) { return [0, 1].map(n => this.mark[n] + this.way[n] * k * Rules.stroke.wide); }
  /** Where the sword waits: pointing at them, a little to the side the mark is on. */
  get rest() { return this.shield ? this.mark : [0.1 + 0.4 * this.mark[0], 0.1 + 0.4 * this.mark[1]]; }
  ease(to, dt, rate) { const k = 1 - Math.exp(-dt * rate); this.at = [0, 1].map(n => this.at[n] + (to[n] - this.at[n]) * k); }
  drive(dt) {
    const m = this.me, i = m.input, S = Rules.stroke, gap = len(sub(this.foe.pos, m.pos)); this.t += dt; i.effort = 1; i.reach = false; i.stride = 1; i.tuck = 0; i.move = [this.move[0], this.move[1]]; let step = 0;
    if (m.limp || m.rising > 0.2) { this.state = 'guard'; this.next = null; }
    if (this.stuck) {
      const p = this.pull; if (p[0] || p[1]) this.levering = this.held && !(p[1] < 0 && -p[1] > Math.abs(p[0]));
      this.at = [this.at[0] + p[0], this.at[1] + p[1]]; this.pull = [0, 0]; i.reach = !!this.levering; if (this.state !== 'guard') this.state = 'guard';
    } else if (this.state === 'guard') { this.levering = false; this.ease(this.rest, dt, this.shield ? 26 : 12); }
    else if (this.state === 'wind') {
      // Back over the top, or round the outside, never through them.
      const to = this.side(-1), a = this.from, dx = to[0] - a[0], dy = to[1] - a[1], u = Math.min(1, this.t / 0.13), b = Math.sin(u * Math.PI) * 0.45; step = 1; i.tuck = 1;
      this.at = [a[0] + dx * u + (dy < -0.2 ? b * Math.min(1, -dy) : 0), a[1] + dy * u + (dx < -0.2 ? b * Math.min(1, -dx * 1.3) : 0)];
      if (u === 1 && (this.t > S.wait || ((gap < S.reach || gap > S.step + 0.1 || this.move[0] < 0) && (this.t > S.wind || between(m.d, m.pose(to).dir) < 0.4)))) { this.state = 'cut'; this.t = 0; }
    } else if (this.state === 'cut') {
      this.at = this.side(-1 + 2 * smooth(Math.min(1, this.t / S.cut))); i.effort = this.power; step = 1;
      if (this.t > S.cut + S.end) { if (this.next) this.begin(this.next); else { this.state = 'back'; this.t = 0; } }
    } else if (this.state === 'draw') { this.ease(this.mark, dt, 30); i.tuck = 1.7; if (gap < 1.35 && this.move[0] <= 0) i.move[0] = -1; if (this.t > (gap < 1.35 ? 0.17 : 0.09)) { this.state = 'thrust'; this.t = 0; if (gap > 1.55 && gap < 2.5) i.lunge = true; } }
    else if (this.state === 'thrust') { this.ease(this.mark, dt, 40); i.reach = true; step = 1; if (this.t > 0.3) { this.state = 'back'; this.t = 0; } }
    else { this.ease(this.rest, dt, 9); if (this.t > S.back) this.state = 'guard'; }
    i.aim = this.at; if (this.state !== 'draw') i.move = [this.move[0], this.move[1]]; if (step && this.move[0] >= 0 && gap > S.near && gap < S.step) { i.move[0] = 1; i.stride = S.stride; } // a stroke is a step in as well
  }
}

/* What makes a bot good. late: seconds behind what it sees. sloppy: metres off. eager: seconds between attacks. quick: how fast it moves its aim.
   evade, duck, shields, parry, riposte: how often it does. wary: how often it puts its shield up when their blade is drawn back, before the blow comes. wise: how much it prefers the attacks that work best. arm: how strong it is. */
const Levels = [
  { late: 0.26, sloppy: 0.12, eager: 1.9, quick: 12, evade: 0.05, duck: 0.1, shields: 0.55, parry: 0.45, wary: 0.65, riposte: 0.2, wise: -1, arm: 0.6 },
  { late: 0.14, sloppy: 0.06, eager: 1.1, quick: 22, evade: 0.25, duck: 0.3, shields: 0.7, parry: 0.8, wary: 0.75, riposte: 0.55, wise: 1, arm: 0.85 },
  { late: 0.04, sloppy: 0.025, eager: 0.8, quick: 34, evade: 0.3, duck: 0.4, shields: 0.85, parry: 0.95, wary: 0.95, riposte: 0.85, wise: 4, arm: 1 },
];
/* Attacks: at which part, a thrust or a cut coming from (right, up) of it as the bot sees it. good: how well it does. */
const Attacks = [
  { n: 2, thrust: true, good: 0.2 }, { n: 3, thrust: true, good: 0.2 }, { n: 1, thrust: true, good: 0.15 }, { n: 10, thrust: true, good: 0 },
  { n: 1, from: [1, 0.35], good: 0.1 }, { n: 1, from: [-1, 0.35], good: 0.1 }, { n: 0, from: [0.1, 1], good: -0.1 }, { n: 5, from: [0.2, 1], hand: true, good: 0.3 }, { n: 5, from: [-1, 0.2], hand: true, good: 0.2 },
  { n: 3, from: [1, -0.1], good: 0 }, { n: 10, from: [1, 0.3], good: 0 }, { n: 13, from: [-1, 0.3], good: -0.1 }, { n: 5, from: [0.5, -1], hand: true, good: 0 },
];
/** Plays a fighter through the same inputs as a person: a cursor, steps, reaching, the shield and a lunge. */
class Bot {
  constructor(duel, who, level = 1, seed = 7) {
    Object.assign(this, { duel, me: duel.fighters[who], foe: duel.fighters[1 - who], level, state: 'wait', left: 0.8, seed, seen: [], hold: 0, up: 0, spring: 0, plan: null, round: 0, roundLeft: 0 }, Levels[level]);
    this.me.build = this.arm; this.sway = this.rnd() * 6; this.at = this.me.input.aim;
  }
  rnd() { this.seed = (this.seed * 48271) % 2147483647; return this.seed / 2147483647; }
  think(dt) {
    const m = this.me, f = this.foe, i = m.input, now = this.duel.time;
    this.seen.push({ t: now, h: f.h, hv: f.hv, d: f.d, w: f.w, pos: f.pos, mid: f.parts.map(q => mix(q.a, q.b, 0.5)) });
    while (this.seen.length > 1 && this.seen[1].t <= now - this.late) this.seen.shift();
    const o = this.seen[0], gap = len(sub(o.pos, m.pos));
    this.left -= dt; this.hold -= dt; this.up -= dt; this.spring -= dt; this.roundLeft -= dt; i.lunge = false; i.shield = this.up > 0; i.reach = false; this.down = (this.down || 0) - dt; i.crouch = this.down > 0;
    if (this.roundLeft <= 0) { this.roundLeft = 0.8 + this.rnd() * 1.5; this.round = [-0.6, 0, 0.6][Math.floor(this.rnd() * 3)]; }
    if (f.down || m.down) { i.move = [f.down ? -0.4 : 0, 0]; this.go(mad(mad(m.pos, m.F, 1), UP, 0.5), dt); return; }
    if (m.limp) { this.state = 'back'; this.left = 0.5; return; }
    if (f.limp || f.rising > 0.3) { if (this.state !== 'back') this.left = 0.3; this.state = 'back'; if (gap > 2.1) { this.go(mad(mad(m.pos, m.F, 1.1), UP, 1.35), dt); i.move = [0, 0]; return; } } // lets them get up
    if (m.wounds.length > (this.sore || 0)) { this.sore = m.wounds.length; if (this.state !== 'go') { this.state = 'back'; this.left = 0.45; } } // hurt? get away first
    const guard = () => { if (this.guarding) { this.go(this.ward(o, this.late * 0.6 + 0.05), dt, true); return; } const t = now * 1.9 + this.sway; this.go(add(mad(mad(m.pos, m.F, 1.1), m.R, 0.12 * Math.sin(t)), [0, 1.35 + 0.08 * Math.sin(t * 1.3), 0]), dt); };

    // Stuck in them? Work it loose: pull hard, ease off, pull again, stepping away.
    if (m.stuck?.t.wedged && this.state !== 'go') {
      const beat = (now * 4.5 % 1) < 0.55; this.at = beat ? [this.at[0], Math.max(-0.7, this.at[1] - dt * 4.5)] : [this.at[0], this.at[1] + (0.1 - this.at[1]) * Math.min(1, dt * 14)];
      i.aim = this.at; i.move = [-1, 0]; this.up = 0.1; this.state = 'back'; this.left = 0.3; return;
    }
    // Is their blade about to be where I am?
    if (this.state !== 'go' && this.hold <= 0) {
      const when = this.danger(o);
      if (when) {
        if (!this.alarm && gap > 1 && this.rnd() < this.evade) this.spring = 0.12;
        this.hold = 0.16;
        // Coming in high? Get under it.
        if (this.later(o, when + this.late * 0.6)[1][1] > 1.3 && this.rnd() < this.duck) this.down = 0.45;
        if (m.canShield && m.breath > 0.1 && this.rnd() < this.shields) { this.aside = { aim: m.cover(this.ward(o, Math.min(0.1, when * 0.5) + this.late * 0.6)) }; this.state = 'parry'; this.left = 0.24; this.up = 0.3; }
        else if (this.rnd() < this.parry) { const p = this.block(o, when); if (p) { this.aside = p; this.state = 'parry'; this.left = 0.2; } }
      }
      this.alarm = when;
    }
    // A blade drawn back or on the move, near enough to land: get the shield between it and me before it comes.
    this.watch = (this.watch || 0) - dt;
    if (this.watch <= 0) { this.watch = 0.22 + this.rnd() * 0.12; const armed = between(o.d, sub(m.pos, o.pos)) > 0.6 || len(add(o.hv, cross(o.w, o.d))) > 3; this.guarding = armed && gap < 2.4 && m.canShield && m.breath > 0.25 && this.rnd() < this.wary; }
    const tired = m.breath < 0.3, side = this.round, covered = this.guarding && (this.state === 'wait' || this.state === 'back');
    if (covered) this.up = 0.1;
    if (this.guarding && this.state === 'ready' && gap < 2.2 && this.seenGuard !== this.guarding && this.rnd() < this.wary * 0.7) { this.state = 'wait'; this.left = 0.25; } // they were quicker: guard first
    this.seenGuard = this.state === 'ready' && this.guarding;
    if (this.state === 'parry') {
      this.steer(this.aside.aim, dt, true); i.move = [gap < 1.8 ? -1 : 0, 0];
      if (this.left <= 0) {
        if (gap < 2 && !tired && this.rnd() < this.riposte) { this.plan = this.choose(true); this.state = 'go'; this.left = 0.34; i.lunge = gap > 1.5; }
        else { this.state = 'wait'; this.left = this.eager * 0.5; }
      }
    } else if (this.state === 'wait') {
      guard(); const want = tired ? 2.5 : 2.1 + 0.2 * Math.sin(now * 1.3 + this.sway); i.move = [clamp((gap - want) * 4, -1, 1), side];
      if (this.left <= 0 && !tired) { this.plan = this.choose(); this.state = 'ready'; this.left = 0.8; }
    } else if (this.state === 'ready') {
      const p = this.plan, x = add(o.mid[p.n], p.miss), v = m.view(), near = p.thrust ? 1.95 : p.hand ? 2.0 : 1.85;
      this.go(p.thrust ? x : mad(mad(x, v.right, p.from[0] * 0.95), v.up, p.from[1] * 0.95), dt); i.move = [gap > near ? 1 : 0, side * 0.5];
      if ((gap < near + 0.12 && this.left < 0.45) || this.left <= 0) {
        if (gap > near + 0.35) { this.state = 'wait'; this.left = 0.25; } else { this.state = 'go'; this.left = p.thrust ? 0.34 : 0.4; i.lunge = gap > (p.hand ? 1.8 : 1.45); }
      }
    } else if (this.state === 'go') {
      const p = this.plan; if (p.n > 9 && this.level) this.down = 0.1; // down for the legs
      const x = add(o.mid[p.n], p.miss), v = m.view(); i.reach = true;
      this.go(p.thrust ? x : mad(mad(x, v.right, -p.from[0] * 0.8), v.up, -p.from[1] * 0.8), dt, true); i.move = [p.hand ? 0 : gap > 1.3 ? 1 : gap < 1 ? -1 : 0, 0];
      if (this.left <= 0) { this.state = 'back'; this.left = 0.5; }
    } else { guard(); i.move = [-1, side]; if (this.left <= 0) { this.state = 'wait'; this.left = this.eager * (0.4 + this.rnd()); } }
    if (this.spring > 0 && this.state !== 'go') { i.move = [-1, side]; i.lunge = true; }
  }
  go(x, dt, fast) { this.steer(this.me.cover(x), dt, fast); }
  /** Moves the cursor like a hand on a mouse: quick, not instant. */
  steer(to, dt, fast) { const k = 1 - Math.exp(-dt * (fast ? this.quick : Math.min(12, this.quick * 0.7))); this.at = this.me.input.aim = [0, 1].map(n => this.at[n] + (clamp(to[n], -1.1, 1.1) - this.at[n]) * k); }
  /** Where to hold the shield: on the side their blade is on, about where it would come in. */
  ward(o, t) {
    const m = this.me, tip = this.later(o, t)[1], d = sub(tip, m.pos), x = clamp(dot(d, m.R), -0.4, 0.4), y = clamp(lerp(1.2, tip[1], 0.35), 0.75, 1.5) - 0.25 * m.low;
    return add(mad(m.pos, unit(mad(mul(m.F, 0.5), m.R, x)), 1.15), [0, y, 0]);
  }
  /** Where their blade is `t` seconds from what was seen. */
  later(o, t) { const h = mad(o.h, o.hv, t); return [h, mad(h, rotate(o.d, mul(o.w, t)), Rules.blade)]; }
  /** How many seconds until their blade reaches me, or nothing. */
  danger(o) {
    const m = this.me; if (len(o.hv) + len(o.w) * 0.8 < 2.6) return 0;
    for (let t = 0.04; t < 0.26; t += 0.03) { const [a, b] = this.later(o, t + this.late * 0.6); if (nearest(a, b, add(m.pos, [0, 0.4, 0]), m.p[HEAD]).d < 0.22 || nearest(a, b, m.p[SHOULDER[m.arm]], m.h).d < 0.08) return t; }
    return 0;
  }
  /** Tries a fan of cursor positions and takes the one whose blade theirs has to cross before it gets here, nearest my hilt, with the least turning. */
  block(o, when) {
    const m = this.me, theirs = []; for (let t = 0; t <= when + 0.05; t += 0.025) theirs.push(this.later(o, t + this.late * 0.6));
    let best = null;
    for (let x = -0.75; x <= 0.76; x += 0.25) for (let y = -0.5; y <= 0.76; y += 0.25) {
      const g = m.pose([x, y], 0); let was = null, score = -0.35 * between(m.d, g.dir);
      for (const [a, b] of theirs) {
        const c = pass(g.hand, g.dir, a, unit(sub(b, a)), was?.n), on = c && c.s > 0 && c.t > 0 && c.s < Rules.blade && c.t < Rules.blade;
        if (on && (Math.abs(c.gap) < 0.05 || (was && was.gap * c.gap < 0))) { score += 2 - 0.9 * c.s / Rules.blade; break; }
        was = on ? c : null;
      }
      if (!best || score > best.score) best = { score, aim: [x + (this.rnd() - 0.5) * this.sloppy, y + (this.rnd() - 0.5) * this.sloppy] };
    }
    return best.score > 0.3 ? best : null;
  }
  choose(back) {
    let best = null; const miss = () => (this.rnd() - 0.5) * this.sloppy * 2;
    for (const p of back ? Attacks.slice(0, 6) : Attacks) { if (!this.foe.cut[p.n]) continue; const score = this.rnd() + this.wise * p.good; if (!best || score > best.score) best = { ...p, n: p.hand && this.foe.arm ? 8 : p.n, miss: [miss(), miss(), miss()], score }; }
    return best;
  }
}

root.Sword3D = { Rules, Body, Beyond, Hinges, HIP, SHOULDER, HEAD, ELBOW, WRIST, KNEE, ANKLE, Fighter, Duel, Bot, Stroke, Levels, V: { add, sub, mul, mad, dot, cross, len, unit, mix, off, rotate, between, nearest }, clamp, lerp, pass };
})(typeof module !== 'undefined' ? module.exports : window);
