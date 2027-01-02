// Small Wheels: the rules, with no drawing. Riding, flying, landing and grinding are Big Air's (Assets/Scripts/Scenarios/BigAir/Sim).
// New: flick tricks, manuals, and a course from one end of a bedroom to the other. Finish it with more points than your rival.
// Metres, seconds, degrees. Forward is (sin yaw, cos yaw).
(function (root) {
const Rules = {
  Dt: 1 / 60, Seconds: 120, After: 30, // the most a run may take, and how long the second one gets once the first is home
  SecondLeft: 250, Uses: 2, // points for every second of the full time not needed; so many jumps off the same thing pay
  Off: .6, Step: .45, Ledge: 1.1, // off the course: how long until the checkpoint; how high a step a wheel climbs, and a jump that's just short
  Sprint: 13, Push: 24, Stroke: .5, Kicking: .3, Coast: .05, Brake: 20, Drag: .5, Turn: 190, FastTurn: 125, Steer: .13, // it rolls on what the pushes give it: a stroke takes so long and drives for the first part of it. // Steer: how long the wheels take to come round
  Gravity: 11, Climb: .55,
  Hop: 5.5, Pop: 1.7, PopLasts: .18, Late: .13, Glued: .3, // an ollie asked for this long before it can be done, or this long after the edge, still counts
  Drift: 3.6, DriftPush: 16, Reaching: 7, // steering in the air: sideways, and on or back
  Spin: 430, SpinPush: 2400, First: .6, Next: .42, MostHalves: 2, SpinSlack: 70, Sloppy: 35, // a half turn has weight: how long the first takes, and another; no more than a full one a jump
  Kick: .42, Shove: .5, Slack: .84, Reach: .2, Waits: .3, Mix: .75, // Mix: this far into one trick the other still joins it
  Near: .8, Below: .45, Above: .55, GrindSpeed: 7.5, OffRail: 2.6, OffHop: 5.4,
  Manual: 1.8, ManualLink: 1,
  P: { Half: 150, Kick: 200, Shove: 180, Tre: 600, Grab: 100, GrabSec: 350, Grind: 100, GrindSec: 260, Air: 150, Manual: 80, ManualSec: 200 },
  AirFrom: 1.1, Link: 1.5, MostTimes: 8, Stale: .4, Stalest: .3, Steal: 2, // tricks off a spot in the rival's colour: times this
  Down: 1, Safe: 3, Touch: 1.1, TouchHigh: 1.6, Faster: 1.2, Taken: .5,
};
const { sin, cos, abs, min, max, sqrt, atan2, round, sign, hypot, PI } = Math, D = PI / 180;
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * clamp(t, 0, 1), toward = (a, b, d) => abs(b - a) <= d ? b : a + sign(b - a) * d;
const V = (x = 0, y = 0, z = 0) => ({ x, y, z }), add = (a, b, k = 1) => V(a.x + b.x * k, a.y + b.y * k, a.z + b.z * k), mul = (a, k) => V(a.x * k, a.y * k, a.z * k);
const dot = (a, b) => a.x * b.x + a.y * b.y + a.z * b.z, len = a => sqrt(dot(a, a)), unit = a => { const l = len(a); return l > 1e-6 ? mul(a, 1 / l) : V(); };
const cross = (a, b) => V(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x), flat = a => V(a.x, 0, a.z);
const deltaAngle = (a, b) => { let d = (b - a) % 360; if (d > 180) d -= 360; if (d < -180) d += 360; return d; };
const yawOf = v => atan2(v.x, v.z) / D;

// ------------------------------------------------------------ the course: tops of things with gaps in between, and rails
class Curve {
  constructor(high, steep) { this.high = high; this.round = high / (1 - cos(steep * D)); this.long = this.round * sin(steep * D); }
  at(s) { return s <= 0 ? 0 : s >= this.long ? this.high : this.round - sqrt(max(0, this.round * this.round - s * s)); }
}
class Rail {
  constructor(spot, ...p) { this.spot = spot; this.p = p; this.long = 0; for (let i = 1; i < p.length; i++) this.long += len(add(p[i], p[i - 1], -1)); }
  at(s) {
    for (let i = 1; i < this.p.length; i++) {
      const d = add(this.p[i], this.p[i - 1], -1), l = len(d);
      if (s <= l || i === this.p.length - 1) { const way = mul(d, 1 / l); return { pos: add(this.p[i - 1], way, clamp(s, 0, l)), way }; }
      s -= l;
    }
  }
  closest(q) {
    let best = 1e9, at = 0, before = 0;
    for (let i = 1; i < this.p.length; i++) {
      const a = this.p[i - 1], d = add(this.p[i], a, -1), t = clamp(((q.x - a.x) * d.x + (q.z - a.z) * d.z) / max(1e-5, d.x * d.x + d.z * d.z), 0, 1);
      const far = (a.x + d.x * t - q.x) ** 2 + (a.z + d.z * t - q.z) ** 2, l = len(d);
      if (far < best) { best = far; at = before + l * t; }
      before += l;
    }
    return { s: at, apart: sqrt(best) };
  }
}
/** Things that lie on a top: how much higher they make it. */
const roll = (x, z, half, wide, c, turn) => (px, pz) => { const a = abs(turn ? pz - z : px - x), b = abs(turn ? px - x : pz - z); return min(c.at(half + c.long - a), max(0, (wide + c.high - b))); };
/** Goes up towards (dx, dz) and ends there. */
const kick = (x, z, dx, dz, wide, c) => (px, pz) => { const a = (x - px) * dx + (z - pz) * dz, b = abs((px - x) * dz) + abs((pz - z) * dx); return a < 0 ? 0 : min(c.at(c.long - a), max(0, (wide + c.high * .7 - b) / .7)); };
const Kick = new Curve(1.15, 36), Roll = new Curve(.9, 34), Pillow = new Curve(2.1, 46), Dough = new Curve(1.9, 52), Towel = new Curve(1, 46);
const TowelLine = Array.from({ length: 25 }, (_, i) => [-19.5 + .5 * sin(i / 24 * 2 * PI), 2 + i * .5]);
const toLine = (T, x, z) => { let best = 1e9; for (let i = 1; i < T.length; i++) { const [ax, az] = T[i - 1], dx = T[i][0] - ax, dz = T[i][1] - az, t = clamp(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz), 0, 1); best = min(best, (ax + dx * t - x) ** 2 + (az + dz * t - z) ** 2); } return sqrt(best); };
const slope = (a, b, ya, yb, k) => (x, z) => lerp(ya, yb, ((k ? z : x) - a) / (b - a));
// id, name, x from and to, z from and to, how high, what lies on it, where to start again: x, z, yaw. In the order they are ridden
const Tops = [
  { id: 'case', name: 'bookcase', at: [-52, -42, -38, -8], y: 24, on: [{ name: 'comic', h: roll(-47, -28, .5, 2.4, Roll, 1), c: [-47, -28] }, { name: 'dictionary', h: kick(-47, -8, 0, 1, 3, Kick), c: [-47, -9.5] }], back: [-47, -35, 0] },
  { id: 'book1', name: 'books', at: [-51, -43, -3, 4], y: 22, back: [-47, -2, 0] },
  { id: 'book2', name: 'books', at: [-51, -43, 4, 10], y: 20.4 },
  { id: 'book3', name: 'books', at: [-51, -43, 10, 16], y: 18.8 },
  { id: 'dresser', name: 'dresser', at: [-54, -34, 19, 40], y: 16, back: [-46, 20.5, 15] },
  { id: 'ruler', name: 'ruler', at: [-34, -20, 28, 31.6], y: slope(-34, -20, 16, 13.4) },
  { id: 'shelf', name: 'shelf', at: [-20, 6, 25, 38], y: 13.2, on: [{ name: 'comic', h: roll(-10, 31, .5, 3, Roll), c: [-10, 31] }, { name: 'dictionary', h: kick(6, 31, 1, 0, 3.4, Kick), c: [4.4, 31] }], back: [-18.5, 30, 90] },
  { id: 'bed', name: 'bed', at: [10, 54, 16, 41], y: 8, on: [{ name: 'pillow', h: (x, z) => Pillow.at(1.4 + Pillow.long - (abs(x - 35) ** 5 + abs(z - 30) ** 5) ** .2), c: [35, 30] }], back: [13, 30, 90] },
  { id: 'board', name: 'skateboard', at: [43, 48, 8, 16], y: slope(8, 16, 7, 8, 1) },
  { id: 'desk', name: 'desk', at: [33, 54, -40, 8], y: 7, on: [{ name: 'donut', h: (x, z) => Dough.at(.35 + Dough.long - abs(hypot(x - 43.5, z + 5) - 5.1)), c: [43.5, -9.5] }, { name: 'laptop', h: kick(33, -31, -1, 0, 4.4, Kick), c: [35, -31] }], back: [45.5, 7, 185] },
  { id: 'cereal', name: 'cereal box', at: [8, 27, -37, -25], y: 5.5, back: [25.5, -31, 270] },
  { id: 'track', name: 'toy track', at: [-20, 6, -33.2, -28.8], y: (x, z) => 4.75 + (x - 6) * .035 + .5 * cos((x - 6) / 8.67 * 2 * PI) },
  { id: 'shoebox', name: 'shoebox', at: [-38, -23, -40, -15], y: 3.6, on: [{ name: 'game case', h: kick(-30.5, -15, 0, 1, 3.4, Kick), c: [-30.5, -16.6] }], back: [-24.5, -31, 270] },
  { id: 'airbed', name: 'air bed', at: [-38, -14, -11, 18], y: 2, on: [{ name: 'towel', h: (x, z) => Towel.at(.35 + Towel.long - toLine(TowelLine, x, z)), c: [-19.5, 8] }], back: [-30.5, -9.5, 0] },
  { id: 'atlas', name: 'atlas', at: [-14, -4, 3.5, 13.5], y: slope(-14, -4, 2, .4) },
  { id: 'rug', name: 'rug', at: [-4, 31, -14, 14], y: .4, on: [{ name: 'pizza box', h: kick(8, 8.5, 1, 0, 4, new Curve(1.4, 38)), c: [6, 8.5] }], back: [-3, 8.5, 90] },
];
const Rails = [ // along: the board lies along it, not across
  Object.assign(new Rail(-1, V(-38, 16.75, 35), V(-34, 16.65, 35), V(-18.5, 13.95, 35)), { name: 'broom' }),
  Object.assign(new Rail(-1, ...Array.from({ length: 15 }, (_, i) => V(43.5, 9 + 2.3 * sin(PI * i / 14), .2 - 5.2 + 5.3 * cos(PI * i / 14)))), { name: 'headphones', along: true }),
  Object.assign(new Rail(-1, V(23, 6.15, -27), V(6, 6.15, -27)), { name: 'toothbrush' }),
  Object.assign(new Rail(-1, V(3, 5.6, -36), V(3, 5.6, -35.9)), { name: '' }),
  Object.assign(new Rail(-1, V(-35, 2.62, -5), V(-35, 2.62, 8)), { name: 'recorder' }),
].filter(r => r.name);
// Everything that can be painted, and pays: the tops, what's on them, the rails
const Spots = [], put = (name, c) => Spots.push({ name, c }) - 1;
for (const t of Tops) { t.spot = put(t.name, null); for (const f of t.on ||= []) f.spot = put(f.name, f.c); }
for (const r of Rails) { r.spot = put(r.name, null); }
/** The way through, for the bot and for how far along somebody is. */
const Way = [[-47, -37], [-47, 17], [-46, 24], [-41, 29.2], [-34, 29.8], [-20, 30], [6, 31], [35, 30], [43, 26.5], [45.5, 16], [45.5, 8], [43.8, 0], [43.5, -20], [41.5, -28], [36, -31], [8, -31], [-20, -31], [-26.5, -30], [-30.5, -24], [-30.5, 1], [-26.5, 7.6], [-14, 8.5], [24, 8.5]].map(([x, z]) => V(x, 0, z));
const Lengths = [0]; for (let i = 1; i < Way.length; i++) Lengths.push(Lengths[i - 1] + len(add(Way[i], Way[i - 1], -1)));
const Park = {
  Tops, Rails, Way, Long: Lengths[Lengths.length - 1], FinishX: 22, TowelLine, Kick, Pillow, Dough, Towel, Roll,
  /** What is under a spot: nothing at all but the floor, if there's no top. */
  top(x, z) { for (const t of Tops) if (x >= t.at[0] && x <= t.at[1] && z >= t.at[2] && z <= t.at[3]) return t; return null; },
  of(t, x, z) { let h = 0; for (const f of t.on) h = max(h, f.h(x, z)); return (typeof t.y === 'number' ? t.y : t.y(x, z)) + h; },
  height(x, z) { const t = Park.top(x, z); return t ? Park.of(t, x, z) : 0; },
  /** The slope of the top itself, up to its very edge. */
  normal(x, z) { const e = .05, t = Park.top(x, z); if (!t) return V(0, 1, 0); const [a, b, c, d] = t.at, X = clamp(x, a + e, b - e), Z = clamp(z, c + e, d - e); return unit(V(Park.of(t, X - e, Z) - Park.of(t, X + e, Z), 2 * e, Park.of(t, X, Z - e) - Park.of(t, X, Z + e))); },
  spot(p) { const t = Park.top(p.x, p.z); if (!t) return -1; for (const f of t.on) if (f.h(p.x, p.z) > .1) return f.spot; return t.spot; },
  /** How far along the way this is, not too far from where it was. */
  along(p, was) {
    let best = 1e9, at = was;
    for (let i = 1; i < Way.length; i++) { const l = Lengths[i] - Lengths[i - 1]; if (Lengths[i] < was - 25 || Lengths[i - 1] > was + 40) continue; const a = Way[i - 1], d = mul(add(Way[i], a, -1), 1 / l), t = clamp((p.x - a.x) * d.x + (p.z - a.z) * d.z, 0, l), far = (a.x + d.x * t - p.x) ** 2 + (a.z + d.z * t - p.z) ** 2; if (far < best) { best = far; at = Lengths[i - 1] + t; } }
    return at;
  },
  way(s) { s = clamp(s, 0, Lengths[Lengths.length - 1]); let i = 1; while (i < Way.length - 1 && s > Lengths[i]) i++; const l = Lengths[i] - Lengths[i - 1]; return add(Way[i - 1], add(Way[i], Way[i - 1], -1), (s - Lengths[i - 1]) / l); },
};
const along = (yaw, up) => { const h = V(sin(yaw * D), 0, cos(yaw * D)); return unit(add(h, up, -dot(h, up))); };

// ------------------------------------------------------------ the game
// A hand: { x, y, jump, hop, push, kick, shove, grab, manual }
const None = { x: 0, y: 0 };
class Game {
  constructor() {
    this.events = []; this.tick = 0; this.left = Rules.Seconds; this.late = 0; this.winner = -1; this.over = false; this.home = [];
    this.owner = Spots.map(() => -1); // whose colour each spot wears
    this.r = [0, 1].map(p => { return {
      state: 'ride', pos: V(p ? -44.8 : -49.2, 24, -35), vel: V(), yaw: 0, speed: 0, far: 0, back: Tops[0], done: false, took: 0, extra: 0, uses: {}, places: {}, held: None, crouch: 0, popLeft: 0, swing: 0,
      airTime: 0, airLong: 0, fromAhead: V(0, 0, 1), fromUp: V(0, 1, 0), toAhead: V(0, 0, 1), toUp: V(0, 1, 0), wall: false, stroke: 0, popAs: 1, kickWay: 1, shoveWay: 1, heel: false, spin: 0, spinV: 0, goal: 0, askTurn: 0, turnWay: 1, fakie: false, hopped: false, steer: 0, drift: 0, pace: 0,
      spin: 0, kick: -1, shove: -1, kicks: 0, shoves: 0, mixes: 0, mixing: false, stretch: 0, grabbing: false, grabs: 0, askKick: 0, askShove: 0, from: -1,
      rail: 0, railAt: 0, railWay: 1, railTime: 0, noRail: 0, manual: 0, manualLeft: 0, onTwo: false,
      score: 0, best: 0, times: 0, pot: 0, linkLeft: 0, linking: false, kinds: new Set(), old: [], spots: new Set(), downFor: 0, safe: 9, falls: 0 }; });
  }
  worth(r) { return round(r.pot) * max(1, r.times); }
  get leader() { const [a, b] = this.r; return a.score === b.score ? -1 : a.score > b.score ? 0 : 1; }
  say(what, who, more) { this.events.push({ what, who, at: { ...this.r[who].pos }, ...more }); }

  step(a, b) {
    this.tick++;
    if (this.over) { for (let p = 0; p < 2; p++) this.one(p, { x: 0, y: this.r[p].state === 'ride' ? -1 : 0 }); return; }
    if (this.left > 0) { this.left -= Rules.Dt; if (this.left <= 0) { this.left = 0; this.say('time', 0); } }
    this.one(0, a || None); this.one(1, b || None);
    this.touch(); this.judge();
  }
  /** Only who gets there can win; if both do, or nobody, it's points. Level: whoever was quicker. */
  judge() {
    const [a, b] = this.r;
    if (this.left > 0 && !(a.done && b.done)) return;
    for (const r of this.r) this.clear(r);
    this.winner = a.done !== b.done ? a.done ? 0 : 1 : a.score !== b.score ? a.score > b.score ? 0 : 1 : a.done ? this.home[0] : a.far >= b.far ? 0 : 1;
    this.over = true;
  }
  finish(p) {
    const r = this.r[p];
    this.offTwo(p); if (r.pot > 0) this.bank(p);
    r.done = true; r.took = this.tick * Rules.Dt; r.extra = round(max(0, Rules.Seconds - r.took) * Rules.SecondLeft / 10) * 10; r.score += r.extra; this.home.push(p);
    this.say('finish', p, { much: r.extra, first: this.home.length === 1 });
    if (this.home.length === 1) this.left = min(this.left, Rules.After);
  }

  one(p, now) {
    const r = this.r[p], was = r.held, dt = Rules.Dt;
    if (r.done) now = { x: 0, y: -1 };
    r.held = now;
    for (const k of ['safe', 'noRail', 'popLeft', 'askKick', 'askShove', 'askTurn']) r[k] = max(0, r[k] - dt);
    if (now.kick && !was.kick || now.shove && !was.shove || now.jump && !was.jump) r.popAs = now.pop || 1;
    if (now.kick && !was.kick) { r.askKick = Rules.Waits; if (r.kick < 0) r.kickWay = now.kick < 0 ? -1 : 1; }
    if (now.shove && !was.shove) { r.askShove = Rules.Waits; if (r.shove < 0) r.shoveWay = now.shove < 0 ? -1 : 1; }
    if (now.turn && !was.turn) { r.askTurn = Rules.Waits; r.turnWay = sign(now.turn); }
    if (r.state === 'down') { this.tumble(r, dt); if ((r.downFor -= dt) <= 0) this.getUp(r); return; }
    if (r.state === 'off') { r.pos = add(r.pos, r.vel, dt); r.vel.y -= Rules.Gravity * 1.6 * dt; if (r.pos.y < .3) { r.pos.y = .3; r.vel = V(); } if ((r.downFor -= dt) <= 0) this.again(r); return; }
    if (now.reset && !was.reset && !r.done) return this.lose(p);
    // An ollie goes the moment it's asked for. A trick asked for on the ground pops the board as well
    if (now.jump && !was.jump || r.state === 'ride' && now.grab && !was.grab) r.popLeft = Rules.PopLasts;
    if (r.state === 'ride' && (r.askKick > 0 || r.askShove > 0 || r.askTurn > 0)) { r.popLeft = max(r.popLeft, .05); for (const k of ['askKick', 'askShove', 'askTurn']) if (r[k] > 0) r[k] = max(r[k], .12); }
    r.crouch = toward(r.crouch, r.state === 'ride' && (r.popLeft > 0 || now.crouch) ? 1 : 0, dt * 7);
    for (let k = 0; k < 2; k++) this[r.state === 'ride' ? 'roll' : r.state === 'air' ? 'fly' : r.state === 'grind' ? 'slide' : 'nothing'](p, dt / 2);
    if (r.state === 'air') this.hands(p);
    if (r.state === 'ride') this.twoWheels(p, dt);
    if (r.state === 'ride') { const t = Park.top(r.pos.x, r.pos.z); r.far = Park.along(r.pos, r.far); if (t?.back && Tops.indexOf(t) > Tops.indexOf(r.back) && Tops.indexOf(t) < Tops.indexOf(r.back) + 6) r.back = t; if (!r.done && t?.id === 'rug' && r.pos.x > Park.FinishX) this.finish(p); }
    if (r.linking && !r.onTwo && r.state === 'ride' && r.pot > 0 && ((r.linkLeft -= dt) <= 0 || this.left <= 0)) this.bank(p);
  }
  nothing() {}

  /** A manual: on two wheels the combo stays open, for so long. */
  twoWheels(p, dt) {
    const r = this.r[p], can = r.held.manual && r.manualLeft > 0 && r.speed > 3 && Park.normal(r.pos.x, r.pos.z).y > .99;
    if (can) { if (!r.onTwo) { r.onTwo = true; r.manual = 0; this.say('manual', p); } r.manual += dt; r.manualLeft -= dt; }
    else if (r.onTwo) this.offTwo(p);
  }
  offTwo(p) {
    const r = this.r[p];
    if (!r.onTwo) return;
    r.onTwo = false;
    if (r.manual > .25) { this.add(p, 'Manual', Rules.P.Manual + Rules.P.ManualSec * r.manual, -1); r.linking = true; r.linkLeft = Rules.ManualLink; }
  }

  roll(p, dt) {
    const r = this.r[p], n = Park.normal(r.pos.x, r.pos.z), m = r.held;
    if (r.done) { r.speed = toward(r.speed, 0, 30 * dt); r.pos = add(r.pos, r.vel, dt); r.pos.x = min(r.pos.x, 30.4); r.pos.y = Park.height(r.pos.x, r.pos.z); r.vel = mul(along(r.yaw, V(0, 1, 0)), r.speed); return; }
    r.hopped = false; r.steer = toward(r.steer, clamp(m.x, -1, 1), dt / Rules.Steer);
    r.yaw += r.steer * lerp(Rules.Turn, Rules.FastTurn, r.speed / Rules.Sprint) * dt;
    let t = along(r.yaw, n);
    if (m.y < -.35) { r.speed = max(0, r.speed - Rules.Brake * dt); r.stroke = 0; }
    else if (m.y > .35 && !m.crouch && !r.onTwo && r.stroke <= 0 && r.speed < Rules.Sprint * .96) { r.stroke = Rules.Stroke; this.say('push', p); }
    if (r.stroke > 0) { if (r.stroke > Rules.Stroke - Rules.Kicking) r.speed += Rules.Push * max(0, 1.12 - r.speed / Rules.Sprint) * dt; r.stroke -= dt; }
    r.speed -= (r.speed * Rules.Coast + max(0, r.speed - Rules.Sprint) * Rules.Drag) * dt;
    r.speed -= Rules.Gravity * Rules.Climb * t.y * dt;
    if (r.speed < 1.6 && t.y > .1) { r.yaw += clamp(deltaAngle(r.yaw, yawOf(n)), -420 * dt, 420 * dt); r.speed = 1.6; t = along(r.yaw, n); r.popLeft = 0; }
    if (t.y >= .2 && r.popLeft > 0 && r.popLeft < .05) r.popLeft = .05; // on the way up a ramp it waits for the top

    const last = r.vel;
    let to = add(r.pos, t, r.speed * dt);
    const settle = () => { to.y = Park.height(to.x, to.z); r.pos = to; r.vel = mul(along(r.yaw, Park.normal(to.x, to.z)), r.speed); }, step = Park.height(to.x, to.z) - r.pos.y;
    if (step > Rules.Step) return this.fall(p); // into the side of something
    const soon = .2 / max(1, r.speed), ahead = add(r.pos, last, soon);
    if (ahead.y - .5 * Rules.Gravity * soon * soon - Park.height(ahead.x, ahead.z) > .03) {
      const up = { ...last }; up.y += this.popped(r);
      if (flight(r.pos, up).time > Rules.Glued) return this.leave(p, last, up, false);
    }
    if (step < -.5) return this.leave(p, last, { ...last, y: max(last.y, 0) + this.popped(r) }, false);
    settle();
    if (r.popLeft > 0 && t.y < .2) {
      const up = { ...r.vel }; up.y = max(up.y, 0) + Rules.Hop * r.popAs;
      r.popLeft = 0; r.hopped = true; this.say('hop', p);
      this.leave(p, r.vel, up, false);
    }
  }
  popped(r) { return r.popLeft > 0 ? Rules.Pop * r.popAs : 0; }
  leave(p, was, v, wall, from) {
    const r = this.r[p];
    this.offTwo(p);
    r.state = 'air'; r.from = from ?? Park.spot(add(r.pos, was, -.02)); r.places[r.from] = [r.pos.x, r.pos.z]; r.wall = wall; r.airTime = 0;
    r.fromAhead = len(was) > .1 ? unit(was) : along(r.yaw, V(0, 1, 0));
    r.fromUp = unit(cross(r.fromAhead, unit(cross(V(0, 1, 0), r.fromAhead))));
    r.vel = v; r.drift = 0; r.pace = len(flat(v)); this.foresee(r);
    r.spin = r.spinV = r.goal = 0; r.stroke = 0; r.heel = false;
    r.kick = r.shove = -1; r.kicks = r.shoves = r.mixes = r.stretch = r.grabs = 0; r.mixing = r.grabbing = false;
    if (r.popLeft > 0) r.hopped = true;
    r.popLeft = 0; r.linking = false;
    this.say('launch', p, { long: r.airLong, steal: this.stealing(p, r.from) });
  }
  /** Where this flight ends, and how to stand there. */
  foresee(r) {
    const f = flight(r.pos, r.vel);
    r.airLong = r.airTime + f.time; r.toUp = Park.normal(f.to.x, f.to.z);
    const down = add(f.how, r.toUp, -dot(f.how, r.toUp));
    r.toAhead = len(down) > .22 ? unit(down) : along(r.yaw, r.toUp);
  }
  /** Steering in the air moves the hand across, on or back a little; it leans, it doesn't turn. */
  waft(r, dt) {
    const m = r.held, go = flat(r.vel), fast = len(go);
    if (!r.hopped && r.popLeft > 0 && r.airTime < Rules.Late) { r.vel.y = max(r.vel.y, 0) + (r.vel.y > 1 ? Rules.Pop : Rules.Hop); r.hopped = true; r.popLeft = 0; this.foresee(r); }
    if (fast < 1 || abs(m.x) < .2 && abs(m.y) < .35) return;
    const on = mul(go, 1 / fast), side = V(on.z, 0, -on.x), was = r.drift;
    r.drift = clamp(was + clamp(m.x, -1, 1) * Rules.DriftPush * dt, -Rules.Drift, Rules.Drift);
    const push = abs(m.y) < .35 ? 0 : clamp(fast + sign(m.y) * Rules.Reaching * dt, r.pace * .65, max(fast, r.pace * 1.15)) - fast;
    r.vel = add(add(r.vel, side, r.drift - was), on, push);
    this.foresee(r);
  }
  stealing(p, spot) { return spot >= 0 && this.owner[spot] === 1 - p; }

  /** Half turns, one after the other for as long as the button is held and the jump has room; they always square up by themselves. */
  rotate(r, dt) {
    const m = r.held, left = r.airLong - r.airTime, rest = abs(r.goal - r.spin), way = m.turn ? sign(m.turn) : r.turnWay;
    if (!r.goal) { if ((m.turn || r.askTurn > 0) && left > Rules.First) { r.goal = way * 180; r.askTurn = 0; this.say('spin', this.r.indexOf(r)); } }
    else if (m.turn && way === sign(r.goal) && rest < 70 && abs(r.goal) < Rules.MostHalves * 180 && left > Rules.Next + rest / Rules.Spin) r.goal += way * 180;
    if (r.spin === r.goal) return;
    const to = r.goal - r.spin;
    r.spinV = toward(r.spinV, sign(to) * min(Rules.Spin, sqrt(2 * Rules.SpinPush * abs(to)) + 12), Rules.SpinPush * dt * 1.2);
    r.spin = toward(r.spin, r.goal, abs(r.spinV) * dt);
    if (r.spin === r.goal) r.spinV = 0;
  }
  /** The tricks in the fingers. */
  hands(p) {
    const r = this.r[p], m = r.held, dt = Rules.Dt;
    this.rotate(r, dt);
    // Kick and shove run side by side: both at once is a tre flip
    for (const [k, n, long] of [['kick', 'kicks', Rules.Kick], ['shove', 'shoves', Rules.Shove]])
      if (r[k] >= 0 && (r[k] += dt) >= long) { r[k] = -1; r[n]++; }
    if (r.kick < 0 && r.shove < 0) r.mixing = false;
    r.stretch = toward(r.stretch, r.grabbing && m.grab ? 1 : 0, dt / Rules.Reach);
    if (r.stretch > .99) r.grabs += dt;
    if (r.grabbing && !m.grab && r.stretch <= 0) r.grabbing = false;
    if (r.grabbing) return;
    const left = r.airLong - r.airTime, start = (k, ask, long, other, otherLong) => {
      if (r[ask] <= 0 || r[k] >= 0 || left < long * Rules.Slack + .05) return;
      if (r[other] >= 0) { if (r.mixing || r[other] > otherLong * Rules.Mix) return; r.mixing = true; r.mixes++; }
      r[ask] = 0; r[k] = 0; if (k === 'kick') r.heel = r.kickWay < 0; this.say(k, p);
    };
    start('kick', 'askKick', Rules.Kick, 'shove', Rules.Shove);
    start('shove', 'askShove', Rules.Shove, 'kick', Rules.Kick);
    if (m.grab && r.kick < 0 && r.shove < 0 && left > Rules.Reach * 2) { r.grabbing = true; this.say('grab', p); }
  }
  fly(p, dt) {
    const r = this.r[p];
    r.airTime += dt; this.waft(r, dt);
    move(r.pos, r.vel, dt);
    if (r.noRail <= 0 && r.vel.y < 2.5 && this.catch(p)) return;
    const h = Park.height(r.pos.x, r.pos.z);
    if (r.pos.y > h || r.vel.y >= 4 && r.pos.y > h - .3) return;
    if (h <= 0 || r.pos.y < h - Rules.Ledge) return this.lose(p);
    r.pos.y = h;
    const l = lands(r);
    if (!l) return this.fall(p);
    this.tricks(p, l === 1);
    if (round(r.spin / 180) & 1) r.fakie = !r.fakie; // and rides on backwards
    const n = Park.normal(r.pos.x, r.pos.z), f = add(r.vel, n, -dot(r.vel, n));
    r.yaw = yawOf(len(f) > .55 ? unit(f) : r.toAhead);
    r.speed = clamp(max(len(f), len(r.vel) * .82), 4, 15) * (l === 1 ? .8 : 1);
    r.state = 'ride'; r.vel = mul(along(r.yaw, n), r.speed);
    this.still(r); r.linking = true; r.linkLeft = Rules.Link; r.manualLeft = Rules.Manual;
    this.say(l === 1 ? 'sloppy' : 'land', p, { air: r.airTime });
  }
  still(r) { r.kick = r.shove = -1; r.stretch = 0; r.grabbing = false; r.askKick = r.askShove = 0; }

  catch(p) {
    const r = this.r[p];
    for (let i = 0; i < Park.Rails.length; i++) {
      const rail = Park.Rails[i], { s, apart } = rail.closest(r.pos);
      if (apart > Rules.Near || s < .05 || s > rail.long - .05) continue;
      const { pos, way } = rail.at(s), high = r.pos.y - pos.y, go = flat(r.vel), a = dot(go, way), speed = len(go);
      if (high > Rules.Above || high < -Rules.Below || speed < 1 || abs(a) < .6 * speed) continue;
      const l = lands(r);
      if (!l) return false;
      this.tricks(p, l === 1);
      if (round(r.spin / 180) & 1) r.fakie = !r.fakie;
      Object.assign(r, { state: 'grind', rail: i, railAt: s, railWay: sign(a), railTime: 0, speed: max(6, speed), pos, linking: false, crouch: 0, popLeft: 0 });
      r.yaw = yawOf(mul(way, r.railWay)); r.vel = mul(way, r.railWay * r.speed); this.still(r);
      this.say('grind', p, { rail: i });
      return true;
    }
    return false;
  }
  slide(p, dt) {
    const r = this.r[p], rail = Park.Rails[r.rail];
    r.railTime += dt; r.speed = toward(r.speed, Rules.GrindSpeed, 3 * dt); r.railAt += r.railWay * r.speed * dt;
    const end = r.railAt <= 0 || r.railAt >= rail.long, hop = r.popLeft > 0, at = rail.at(clamp(r.railAt, 0, rail.long)), way = mul(at.way, r.railWay);
    r.pos = at.pos; r.vel = mul(way, r.speed); r.yaw = yawOf(way);
    if (!end && !hop) return;
    const phones = rail.name === 'headphones'; r.places[rail.spot] = [r.pos.x, r.pos.z];
    this.add(p, phones ? 'Headphones' : 'Grind', (phones ? 2 : 1) * (Rules.P.Grind + Rules.P.GrindSec * r.railTime), rail.spot);
    this.say('off', p);
    const v = { ...r.vel }; v.y = max(0, v.y * .5) + (hop ? Rules.OffHop : Rules.OffRail);
    r.noRail = .45; r.hopped = true;
    this.leave(p, flat(r.vel), v, false, rail.spot);
  }

  // ---------------------------------------------------------- points
  tricks(p, sloppy) {
    const r = this.r[p], k = sloppy ? .5 : 1, P = Rules.P;
    if (r.kick >= Rules.Kick * Rules.Slack) r.kicks++;
    if (r.shove >= Rules.Shove * Rules.Slack) r.shoves++;
    const halves = abs(round(r.spin / 180)), tre = min(r.mixes, r.kicks, r.shoves), kicks = r.kicks - tre, shoves = r.shoves - tre;
    if (halves || r.kicks || r.shoves || r.grabs > 0) { r.uses[r.from] = (r.uses[r.from] || 0) + 1; if (r.uses[r.from] > Rules.Uses) return this.say('used', p, { spot: r.from }); }
    const a = (kind, pts, n = 0) => this.add(p, kind, pts * k, r.from, n);
    if (halves) a(String(halves * 180), P.Half * halves * (1 + .5 * (halves - 1)));
    if (tre) a(r.heel ? 'Laser flip' : 'Tre flip', P.Tre * tre, tre);
    if (kicks) a(r.heel ? 'Heelflip' : 'Kickflip', P.Kick * kicks * (1 + .25 * (kicks - 1)), kicks);
    if (shoves) a('Shove-it', P.Shove * shoves * (1 + .25 * (shoves - 1)), shoves);
    if (r.grabs > 0) a('Grab', P.Grab + P.GrabSec * r.grabs);
    if (r.airTime > Rules.AirFrom && (halves || r.kicks || r.shoves || r.grabs > 0)) a('Air', P.Air * r.airTime);
  }
  fresh(r, kind) { return max(Rules.Stalest, 1 / (1 + Rules.Stale * r.old.filter(o => o === kind).length)); }
  add(p, kind, points, spot, n = 0) {
    if (this.over) return;
    const r = this.r[p], steal = this.stealing(p, spot);
    if (spot >= 0) r.spots.add(spot);
    if (steal) points *= Rules.Steal;
    if (kind !== 'Air') {
      points *= this.fresh(r, kind);
      r.old = [kind, ...r.old].slice(0, 8);
      if (!r.kinds.has(kind)) { r.kinds.add(kind); r.times = min(Rules.MostTimes, r.times + 1); }
    }
    const whole = max(10, round(points / 10) * 10);
    r.pot += whole;
    this.say('trick', p, { much: whole, kind, steal, n });
  }
  bank(p) {
    if (this.over) return;
    const r = this.r[p], got = this.worth(r), spots = [...r.spots].filter(s => this.owner[s] !== p);
    r.score += got; r.best = max(r.best, got);
    for (const s of spots) { this.say('tag', p, { spot: s, place: r.places[s], stolen: this.owner[s] >= 0 }); this.owner[s] = p; }
    this.clear(r); this.say('bank', p, { much: got });
  }
  clear(r) { r.pot = r.times = r.linkLeft = 0; r.linking = false; r.kinds.clear(); r.spots.clear(); }

  // ---------------------------------------------------------- falling, and each other
  fall(p) {
    const r = this.r[p], lost = this.worth(r);
    r.state = 'down'; r.downFor = Rules.Down; r.falls++; r.vel = mul(flat(r.vel), .4); r.crouch = r.popLeft = 0; r.onTwo = false;
    this.clear(r); this.still(r); this.say('crash', p, { lost });
  }
  /** Off the course, or stuck: back to the last thing they got to. */
  lose(p) {
    const r = this.r[p], lost = this.worth(r);
    r.state = 'off'; r.downFor = Rules.Off; r.falls++; r.vel = V(r.vel.x * .3, min(0, r.vel.y), r.vel.z * .3); r.crouch = r.popLeft = 0; r.onTwo = false;
    this.clear(r); this.still(r); this.say('off course', p, { lost });
  }
  again(r) {
    const [x, z, yaw] = r.back.back;
    Object.assign(r, { state: 'ride', pos: V(x, Park.height(x, z), z), yaw, speed: 8, fakie: false, safe: Rules.Safe }); r.vel = mul(along(yaw, V(0, 1, 0)), 8); r.far = Park.along(r.pos, r.far);
  }
  tumble(r, dt) {
    r.vel.y -= Rules.Gravity * dt;
    const to = add(r.pos, r.vel, dt), t = Park.top(to.x, to.z), g = t ? Park.of(t, to.x, to.z) : -1;
    if (!t || g > r.pos.y + .6) { r.vel.x = r.vel.z = 0; to.x = r.pos.x; to.z = r.pos.z; } // they lie where the edge is
    r.pos = to;
    const h = Park.height(r.pos.x, r.pos.z);
    if (r.pos.y > h + .08) return;
    r.pos.y = h; r.vel = mul(flat(r.vel), Math.exp(-3.5 * dt));
  }
  getUp(r) {
    if (Park.height(r.pos.x, r.pos.z) < .3) return this.again(r);
    const to = Park.way(Park.along(r.pos, r.far) + 6); // facing the way on
    r.yaw = yawOf(add(to, r.pos, -1)); r.pos.y = Park.height(r.pos.x, r.pos.z);
    r.state = 'ride'; r.speed = 7; r.fakie = false; r.vel = mul(along(r.yaw, Park.normal(r.pos.x, r.pos.z)), 7); r.safe = Rules.Safe;
  }
  touch() {
    const [a, b] = this.r;
    if ([a, b].some(r => r.state === 'down' || r.state === 'off' || r.done) || a.safe > 0 || b.safe > 0) return;
    const dx = a.pos.x - b.pos.x, dz = a.pos.z - b.pos.z;
    if (dx * dx + dz * dz > Rules.Touch ** 2 || abs(a.pos.y - b.pos.y) > Rules.TouchHigh) return;
    const fa = len(a.vel), fb = len(b.vel);
    a.safe = b.safe = 1;
    if (abs(fa - fb) < Rules.Faster) {
      const apart = unit(V(dx, 0, dz));
      if (a.state === 'ride') a.yaw = yawOf(add(unit(a.vel), apart, .25));
      if (b.state === 'ride') b.yaw = yawOf(add(unit(b.vel), apart, -.25));
      return this.say('bounce', 0);
    }
    const win = fa > fb ? 0 : 1, got = round(this.worth(this.r[1 - win]) * Rules.Taken / 10) * 10;
    this.fall(1 - win); this.r[win].score += got; this.say('knock', win, { much: got });
  }
}
function move(at, v, dt) {
  at.x += v.x * dt; at.y += v.y * dt - .5 * Rules.Gravity * dt * dt; at.z += v.z * dt; v.y -= Rules.Gravity * dt;
}
function flight(from, how) {
  const at = { ...from }, v = { ...how }, d = Rules.Dt / 2;
  let t = 0;
  while (t < 6) { move(at, v, d); t += d; if (v.y < 4 && at.y <= Park.height(at.x, at.z)) break; }
  return { time: t, to: at, how: v };
}
/** 0: down you go. 1: only just. 2: clean. */
/** 0: a fall, for holding on to the board right to the ground. 1: caught late. 2: clean. */
function lands(r) {
  const s = abs(r.spin - round(r.spin / 180) * 180);
  if (r.stretch > .45 || s > Rules.SpinSlack) return 0;
  return s > Rules.Sloppy || r.kick > .08 && r.kick < Rules.Kick * Rules.Slack || r.shove > .08 && r.shove < Rules.Shove * Rules.Slack ? 1 : 2;
}

// ------------------------------------------------------------ the bot
class Brain {
  constructor(skill, seed = 1) { this.skill = skill; this.seed = seed; this.planned = false; this.broom = null; }
  roll() { let t = this.seed += 0x6D2B79F5; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return ((t ^ t >>> 14) >>> 0) / 4294967296; }
  think(g, p) {
    const me = g.r[p], s = { x: 0, y: 0 }, k = this.skill;
    if (me.state === 'down' || me.state === 'off') { this.planned = false; return s; }
    if (me.state === 'air') return this.inAir(g, me, s);
    this.planned = false;
    if (me.state === 'grind') return s;
    if (this.broom === null) { this.broom = this.roll() < k * .6; this.two = this.roll() < k; this.pace = lerp(.7, 1, this.roll()); this.lane = lerp(-.8, .8, this.roll()); } // no two rides alike
    const x = me.pos.x, z = me.pos.z;
    const far = Park.along(me.pos, me.far), on = unit(add(Park.way(far + 5), Park.way(far + 4), -1));
    let aim = add(Park.way(far + 4.5), V(on.z, 0, -on.x), this.lane);
    const now = yawOf(add(Park.way(me.far + 3), Park.way(me.far + 2), -1)), bend = max(...[7, 11, 15].map(a => abs(deltaAngle(now, yawOf(add(Park.way(me.far + a), Park.way(me.far + a - 1), -1))))));
    if (this.broom && x < -33.5 && z > 24) { const near = abs(z - 35) < .7 && abs(deltaAngle(me.yaw, 90)) < 6; if (x < -40 || near) aim = V(x + 3.5, 0, 35); if (x > -40.5 && x < -36 && near) s.jump = 1; }
    const off = deltaAngle(me.yaw, yawOf(add(aim, me.pos, -1))), h = Park.height(x, z), t = Park.top(x, z), lift = t ? h - (typeof t.y === 'number' ? t.y : t.y(x, z)) : 0;
    s.x = clamp(off / 14, -1, 1);
    const fast = bend > 40 ? 8 : lerp(8, 13, k * 1.4) * lerp(.85, 1, this.pace);
    s.y = (abs(off) > 40 || bend > 40) && me.speed > 8.5 ? -1 : me.speed < fast ? 1 : 0;
    if (lift > .1 && k > .25) s.jump = 1;
    if (this.two && me.linking && me.pot > 0) s.manual = 1;
    return s;
  }
  plan(g, me) {
    const k = this.skill, R = () => this.roll();
    this.planned = true; this.grab = false; this.turn = 0; this.heels = R() < .4; this.kicks = this.shoves = 0;
    this.slip = R() < lerp(.24, .07, k); this.late = max(.05, lerp(.28, .04, k) * (.5 + R()));
    const time = me.airLong - this.late - lerp(.4, .16, k) + (this.slip ? .35 : 0);
    if (time < .45) return;
    if (R() < .25 + .3 * k) this.turn = (R() < .5 ? -1 : 1) * (R() < k ? 2 : 1);
    if (R() < .55 + .4 * k) {
      const n = time > 1.05 && R() < k * .7 ? 2 : 1;
      if (time > 1 && R() < .25) this.grab = true;
      else if (time > .7 && R() < k * .6) this.kicks = this.shoves = 1;
      else if (g.fresh(me, 'Kickflip') > g.fresh(me, 'Shove-it') || R() < .5) this.kicks = n; else this.shoves = n;
    }
  }
  inAir(g, me, s) {
    if (!this.planned) this.plan(g, me);
    if (me.airTime < this.late) return s;
    if (this.turn && abs(me.goal) < abs(this.turn) * 180) s.turn = sign(this.turn);
    if (me.kick < 0 && me.kicks < this.kicks) s.kick = this.heels ? -1 : 1;
    if (me.shove < 0 && me.shoves < this.shoves) s.shove = 1;
    if (this.grab && me.airTime < me.airLong - (this.slip ? .08 : .5)) s.grab = 1;
    return s;
  }
}

/**
 * Tricks from a stick, x and y from -1 to 1: pull it down to set, then flick. Up is an ollie, up and to the left a kickflip,
 * to the right a heelflip, out to a side a shove-it, and round from the side to the top both at once. The quicker, the higher.
 * Held a little way down it's a manual.
 */
class Flick {
  constructor() { this.armed = this.up = false; this.since = this.swept = this.tilt = 0; this.rise = 0; }
  step(x, y, dt) {
    const out = { crouch: false, jump: 0, kick: 0, shove: 0, manual: false, pop: 1 }, wide = abs(x), kick = x => x < 0 ? 1 : -1;
    if (y < -.55 && wide < .75) { this.armed = out.crouch = true; this.since = this.swept = 0; }
    else if (this.armed && (this.since += dt) > .45) this.armed = false;
    if (y < .3) { this.up = false; this.rise = 0; } else this.rise += dt;
    if (this.armed && !this.swept && wide > .75 && y > -.55 && y < .5) { this.swept = sign(x); out.shove = this.swept; out.pop = lerp(1.12, .85, this.since / .25); this.since = .05; }
    if (this.armed && y > .5) {
      if (this.swept) out.kick = kick(this.swept); else if (wide < .38) out.jump = 1; else out.kick = kick(x);
      out.pop = lerp(1.12, .85, this.since / .25); this.armed = false; this.up = true;
    } else if (!this.up && !this.armed && y > .7) { this.up = true; if (this.rise < .12) { if (wide < .38) out.jump = 1; else out.kick = kick(x); out.pop = .85; } } // without setting: lower
    this.tilt = !this.armed && y < -.18 && y > -.55 && wide < .45 ? this.tilt + dt : 0; out.manual = this.tilt > .1;
    return out;
  }
}
/** How a rider stands: which way is ahead, and which way is up. */
function stand(r) {
  if (r.state === 'air') {
    const t = r.airLong > 0 ? clamp(r.airTime / r.airLong, 0, 1) : 1, s = t * t * (3 - 2 * t), mix = (a, b, k) => unit(add(mul(a, 1 - k), b, k + 1e-4));
    const up = mix(r.fromUp, r.toUp, s);
    let ahead;
    ahead = mix(r.fromAhead, r.toAhead, s);
    return { ahead: unit(add(ahead, up, -dot(ahead, up))), up };
  }
  if (r.state === 'grind') { const w = mul(Park.Rails[r.rail].at(clamp(r.railAt, 0, Park.Rails[r.rail].long)).way, r.railWay); return { ahead: w, up: unit(add(V(0, 1, 0), w, -w.y)) }; }
  const up = Park.normal(r.pos.x, r.pos.z);
  return { ahead: along(r.yaw, up), up };
}
const all = { Rules, Park, Spots, Game, Brain, Flick, stand, along, V };
if (typeof module !== 'undefined') module.exports = all; else root.Sim = all;
})(this);
