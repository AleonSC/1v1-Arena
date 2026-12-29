// Small Wheels: the rules, with no drawing. Riding, flying, landing and grinding are Big Air's (Assets/Scripts/Scenarios/Bmx/Sim),
// new are the flick tricks, manuals, and spots that wear somebody's colour. Metres, seconds, degrees. Forward is (sin yaw, cos yaw).
(function (root) {
const Rules = {
  Dt: 1 / 60, Seconds: 120, Grace: 6,
  Cruise: 9.5, Sprint: 12.5, Slow: 3, Push: 8, Brake: 15, Drag: .5, Hard: 14.5, HardPush: 14, Turn: 175, FastTurn: 105, Gravity: 11, Climb: .55,
  Hop: 4.9, Pop: 1.9, Charge: .4, PopLasts: .22, Glued: .3, Inward: .5, Lift: .94,
  Spin: 430, Flip: 400, Settle: 9, Lead: .13, FlipSlack: 52, SpinSlack: 58, Sloppy: 30,
  Kick: .42, Shove: .5, Slack: .84, Reach: .2, Waits: .3, Mix: .75, // Mix: this far into one trick the other still joins it
  Near: .8, Below: .45, Above: .55, GrindSpeed: 7.5, OffRail: 2.6, OffHop: 5.4,
  Manual: 1.8, ManualLink: 1,
  P: { Half: 100, Over: 500, Kick: 200, Shove: 180, Tre: 600, Grab: 100, GrabSec: 350, Grind: 100, GrindSec: 260, Air: 150, Manual: 80, ManualSec: 200 },
  AirFrom: 1.1, Link: 1.5, MostTimes: 8, Stale: .4, Stalest: .3, Steal: 2, // tricks off a spot in the rival's colour: times this
  Down: 1.7, Safe: 3, Slither: 3.4, Touch: 1.1, TouchHigh: 1.6, Faster: 1.2, Taken: .5,
};
const { sin, cos, abs, min, max, sqrt, atan2, round, sign, hypot, PI } = Math, D = PI / 180;
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * clamp(t, 0, 1), toward = (a, b, d) => abs(b - a) <= d ? b : a + sign(b - a) * d;
const V = (x = 0, y = 0, z = 0) => ({ x, y, z }), add = (a, b, k = 1) => V(a.x + b.x * k, a.y + b.y * k, a.z + b.z * k), mul = (a, k) => V(a.x * k, a.y * k, a.z * k);
const dot = (a, b) => a.x * b.x + a.y * b.y + a.z * b.z, len = a => sqrt(dot(a, a)), unit = a => { const l = len(a); return l > 1e-6 ? mul(a, 1 / l) : V(); };
const cross = (a, b) => V(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x), flat = a => V(a.x, 0, a.z);
const deltaAngle = (a, b) => { let d = (b - a) % 360; if (d > 180) d -= 360; if (d < -180) d += 360; return d; };
const yawOf = v => atan2(v.x, v.z) / D;

// ------------------------------------------------------------ the park: a floor whose height is known everywhere, and rails on top
class Curve {
  constructor(high, steep) { this.high = high; this.round = high / (1 - cos(steep * D)); this.long = this.round * sin(steep * D); }
  at(s) { return s <= 0 ? 0 : s >= this.long ? this.high : this.round - sqrt(max(0, this.round * this.round - s * s)); }
}
const Spots = ['Bed', 'Board', 'Towel', 'Pizza', 'Donut', 'Headphones', 'Rails', 'North', 'South', 'East', 'West'];
/** What each of them is, in a bedroom. */
const Names = ['air bed', 'skateboard', 'towel', 'pizza box', 'donut', 'headphones', 'rails', 'blanket', 'posters', 'records', 'toy track'];
const S = Object.fromEntries(Spots.map((n, i) => [n, i]));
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
const Park = {
  // A line through the room: down off the air bed on the left, over the middle, into the donut on the right
  HalfX: 34, HalfZ: 21, Corner: 11, Rim: 3, Deck: 3.6,
  Wall: new Curve(3, 72), BedRamp: new Curve(2, 58), TowelRamp: new Curve(1.1, 50), PizzaRamp: new Curve(.55, 48), DonutRamp: new Curve(1.9, 52),
  BedX: -17, BoardFoot: -5, BoardWide: 2.1, PizzaX: 1, PizzaZ: 10, PizzaHalf: 3.6, DonutX: 18, DonutR: 5.4, DonutHalf: .35, TowelHalf: .35,
  Towel: Array.from({ length: 25 }, (_, i) => [-4 + i / 2, -8 + 2.2 * sin(i / 24 * 2 * PI)]),
  Rails: [
    new Rail(S.Headphones, ...Array.from({ length: 15 }, (_, i) => V(18 - 5.7 * cos(PI * i / 14), 2.05 + 2.5 * sin(PI * i / 14), 0))),
    new Rail(S.Rails, V(-18.5, 2.65, 8), V(-16.5, 2.65, 8), V(-6, .65, 8)), // a broom, off the bed
    new Rail(S.Rails, V(11, .62, -14.2), V(24, .62, -14.2)),
    new Rail(S.Rails, V(-4.5, 1.15, 10), V(6.5, 1.15, 10)),
    new Rail(S.Rails, V(-29, 2.6, -9), V(-19.5, 2.6, -9)),
  ],
  inside(x, z) {
    const c = Park.Corner, qx = abs(x) - (Park.HalfX - c), qz = abs(z) - (Park.HalfZ - c);
    return c - hypot(max(qx, 0), max(qz, 0)) - min(max(qx, qz), 0);
  },
  in(x, z) { const e = .05; return unit(V(Park.inside(x + e, z) - Park.inside(x - e, z), 0, Park.inside(x, z + e) - Park.inside(x, z - e))); },
  height(x, z) {
    let h = Park.Wall.at(Park.Wall.long - Park.inside(x, z));
    const az = abs(z);
    h = max(h, Park.BedRamp.at(Park.BedX + Park.BedRamp.long - x));
    if (x < Park.BoardFoot && az < 4) h = max(h, min(2, 2 * (Park.BoardFoot - x) / (Park.BoardFoot - Park.BedX), max(0, Park.BoardWide + 1 - az) * 2));
    const px = max(abs(x - Park.PizzaX), abs(z - Park.PizzaZ));
    if (px < 6) h = max(h, Park.PizzaRamp.at(Park.PizzaHalf + Park.PizzaRamp.long - px));
    const dr = abs(hypot(x - Park.DonutX, z) - Park.DonutR);
    if (dr < 5) h = max(h, Park.DonutRamp.at(Park.DonutHalf + Park.DonutRamp.long - dr));
    if (x > -8 && x < 12 && z < -2 && z > -14) h = max(h, Park.TowelRamp.at(Park.TowelHalf + Park.TowelRamp.long - Park.towel(x, z)));
    return h;
  },
  /** How far it is to the middle of the rolled-up towel. */
  towel(x, z) {
    let best = 1e9; const T = Park.Towel;
    for (let i = 1; i < T.length; i++) { const [ax, az] = T[i - 1], dx = T[i][0] - ax, dz = T[i][1] - az, t = clamp(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz), 0, 1); best = min(best, (ax + dx * t - x) ** 2 + (az + dz * t - z) ** 2); }
    return sqrt(best);
  },
  normal(x, z) { const e = .05, h = Park.height; return unit(V(h(x - e, z) - h(x + e, z), 2 * e, h(x, z - e) - h(x, z + e))); },
  spot(p) {
    if (Park.inside(p.x, p.z) < Park.Wall.long) { const to = Park.in(p.x, p.z); return abs(to.x) > abs(to.z) ? to.x < 0 ? S.East : S.West : to.z < 0 ? S.North : S.South; }
    if (Park.height(p.x, p.z) < .15) return -1;
    if (p.x < Park.BoardFoot && abs(p.z) < Park.BoardWide + 1 && p.x > Park.BedX - 1) return S.Board;
    if (p.x < -10) return S.Bed;
    if (p.x > 8 && abs(p.z) < 11) return S.Donut;
    return p.z > 0 ? S.Pizza : S.Towel;
  },
};
const along = (yaw, up) => { const h = V(sin(yaw * D), 0, cos(yaw * D)); return unit(add(h, up, -dot(h, up))); };

// ------------------------------------------------------------ the game
// A hand: { x, y, jump, hop, push, kick, shove, grab, manual }
const None = { x: 0, y: 0 };
class Game {
  constructor() {
    this.events = []; this.tick = 0; this.left = Rules.Seconds; this.late = 0; this.winner = -1; this.over = this.sudden = false;
    this.owner = Spots.map(() => -1); // whose colour each spot wears
    this.r = [0, 1].map(p => { return {
      state: 'ride', pos: V(3, 0, p ? -1.5 : 1.5), vel: V(), yaw: p ? 90 : 270, speed: 0, held: None, crouch: 0, pop: 0, popLeft: 0, swing: 0,
      airTime: 0, airLong: 0, fromAhead: V(0, 0, 1), fromUp: V(0, 1, 0), toAhead: V(0, 0, 1), toUp: V(0, 1, 0), wall: false, free: true, turn: 1,
      spin: 0, spinV: 0, flip: 0, flipV: 0, kick: -1, shove: -1, kicks: 0, shoves: 0, mixes: 0, mixing: false, stretch: 0, grabbing: false, grabs: 0, askKick: 0, askShove: 0, from: -1,
      rail: 0, railAt: 0, railWay: 1, railTime: 0, noRail: 0, manual: 0, manualLeft: 0, onTwo: false,
      score: 0, best: 0, times: 0, pot: 0, linkLeft: 0, linking: false, kinds: new Set(), old: [], spots: new Set(), downFor: 0, safe: 0, falls: 0 }; });
  }
  worth(r) { return round(r.pot) * max(1, r.times); }
  get leader() { const [a, b] = this.r; return a.score === b.score ? -1 : a.score > b.score ? 0 : 1; }
  say(what, who, more) { this.events.push({ what, who, at: { ...this.r[who].pos }, ...more }); }

  step(a, b) {
    this.tick++;
    if (this.over) { for (let p = 0; p < 2; p++) this.one(p, { x: 0, y: this.r[p].state === 'ride' ? -1 : 0 }); return; }
    if (this.left > 0) { this.left -= Rules.Dt; if (this.left <= 0) { this.left = 0; this.say('time', 0); } } else this.late += Rules.Dt;
    this.one(0, a || None); this.one(1, b || None);
    this.touch(); this.judge();
  }
  judge() {
    if (this.left > 0) return;
    if (!this.sudden && this.late < Rules.Grace && this.r.some(r => r.state === 'air' || r.state === 'grind' || r.pot > 0)) return;
    if (this.leader >= 0) { this.winner = this.leader; this.over = true; } else this.sudden = true;
  }

  one(p, now) {
    const r = this.r[p], was = r.held, dt = Rules.Dt;
    r.held = now;
    for (const k of ['safe', 'noRail', 'popLeft', 'askKick', 'askShove']) r[k] = max(0, r[k] - dt);
    r.swing = toward(r.swing, 0, 560 * dt);
    if (now.kick && !was.kick) r.askKick = Rules.Waits;
    if (now.shove && !was.shove) r.askShove = Rules.Waits;
    if (r.state === 'down') { this.tumble(r, dt); if ((r.downFor -= dt) <= 0) this.getUp(r); return; }
    if (now.jump) r.crouch = min(1, r.crouch + dt / Rules.Charge);
    if (!now.jump && was.jump) { r.pop = max(.35, r.crouch); r.popLeft = Rules.PopLasts; }
    if (!now.jump) r.crouch = toward(r.crouch, 0, dt * 6);
    if (now.hop && !was.hop) { r.pop = max(.5, r.crouch); r.popLeft = Rules.PopLasts; }
    for (let k = 0; k < 2; k++) this[r.state === 'ride' ? 'roll' : r.state === 'air' ? 'fly' : r.state === 'grind' ? 'slide' : 'nothing'](p, dt / 2);
    if (r.state === 'air') this.hands(p);
    if (r.state === 'ride') this.twoWheels(p, dt);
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
    r.yaw += clamp(m.x, -1, 1) * lerp(Rules.Turn, Rules.FastTurn, r.speed / Rules.Sprint) * dt;
    let t = along(r.yaw, n);
    const hard = m.push, want = hard ? Rules.Hard : m.y > .35 ? Rules.Sprint : Rules.Cruise;
    if (m.y < -.35) { if (r.speed > Rules.Slow) r.speed = max(Rules.Slow, r.speed - Rules.Brake * dt); }
    else if (r.speed < want) r.speed += (hard ? Rules.HardPush : Rules.Push) * (1.15 - r.speed / want) * dt;
    else r.speed -= (r.speed - want) * Rules.Drag * dt;
    r.speed -= Rules.Gravity * Rules.Climb * t.y * dt;
    if (r.speed < 1.6 && t.y > .1) { r.yaw += clamp(deltaAngle(r.yaw, yawOf(n)), -420 * dt, 420 * dt); r.speed = 1.6; t = along(r.yaw, n); r.popLeft = 0; }
    if (t.y >= .2 && r.popLeft > 0 && r.popLeft < .05) { r.popLeft = .05; r.pop = min(r.pop, .5); }

    const last = r.vel;
    let to = add(r.pos, t, r.speed * dt);
    const inside = Park.inside(to.x, to.z);
    const settle = () => { to.y = Park.height(to.x, to.z); r.pos = to; r.vel = mul(along(r.yaw, Park.normal(to.x, to.z)), r.speed); };
    if (inside < .12) {
      const inward = Park.in(r.pos.x, r.pos.z), outward = -dot(last, inward);
      if (last.y > 2.6) return this.offWall(p, last, inward);
      if (outward > 0) r.yaw = yawOf(add(t, inward, 2 * -dot(t, inward) + .2));
      to = add(flat(to), inward, .16 - inside);
      return settle();
    }
    const soon = .2 / max(1, r.speed), ahead = add(r.pos, last, soon);
    if (ahead.y - .5 * Rules.Gravity * soon * soon - Park.height(ahead.x, ahead.z) > .03) {
      const up = { ...last }; up.y += this.popped(r);
      if (flight(r.pos, up).time > Rules.Glued) return this.leave(p, last, up, false);
    }
    settle();
    if (r.popLeft > 0 && t.y < .2) {
      const up = { ...r.vel }; up.y = max(up.y, 0) + Rules.Hop * lerp(.72, 1.18, r.pop);
      r.popLeft = r.crouch = 0; this.say('hop', p);
      this.leave(p, r.vel, up, false);
    }
  }
  popped(r) { return (r.popLeft > 0 ? r.pop : r.held.jump ? r.crouch * .6 : 0) * Rules.Pop; }
  offWall(p, v, inward) {
    const r = this.r[p];
    let side = flat(v); side = add(side, inward, -dot(side, inward));
    const all = len(v), up = add(mul(side, .9), inward, Rules.Inward);
    up.y = sqrt(max(6, all * all - dot(side, side))) * Rules.Lift + this.popped(r);
    r.pos = add(r.pos, inward, max(0, .3 - Park.inside(r.pos.x, r.pos.z)));
    r.pos.y = max(r.pos.y, Park.height(r.pos.x, r.pos.z));
    r.turn = dot(side, cross(V(0, 1, 0), mul(inward, -1))) + r.held.x * 2 < 0 ? -1 : 1;
    this.leave(p, v, up, true);
  }
  leave(p, was, v, wall, from) {
    const r = this.r[p];
    this.offTwo(p);
    r.state = 'air'; r.from = from ?? Park.spot(r.pos); r.wall = wall; r.airTime = 0;
    r.fromAhead = len(was) > .1 ? unit(was) : along(r.yaw, V(0, 1, 0));
    r.fromUp = unit(cross(r.fromAhead, unit(cross(V(0, 1, 0), r.fromAhead))));
    r.vel = v;
    const f = flight(r.pos, v);
    r.airLong = f.time; r.toUp = Park.normal(f.to.x, f.to.z);
    const down = add(f.how, r.toUp, -dot(f.how, r.toUp));
    r.toAhead = len(down) > .22 ? unit(down) : along(r.yaw, r.toUp);
    r.spin = r.spinV = r.flip = r.flipV = r.swing = 0;
    r.kick = r.shove = -1; r.kicks = r.shoves = r.mixes = r.stretch = r.grabs = 0; r.mixing = r.grabbing = false;
    r.free = abs(r.held.y) < .35;
    if (r.popLeft > 0) r.crouch = 0;
    r.popLeft = 0; r.linking = false;
    this.say('launch', p, { long: r.airLong, steal: this.stealing(p, r.from) });
  }
  stealing(p, spot) { return spot >= 0 && this.owner[spot] === 1 - p; }

  hands(p) {
    const r = this.r[p], m = r.held, dt = Rules.Dt, wide = abs(m.x), tall = abs(m.y);
    if (tall < .35) r.free = true;
    whirl(r, 'spin', (wide > .35 && wide > tall * .55 && r.airTime > .1 ? m.x : 0) * Rules.Spin, 180, Rules.Spin, dt);
    whirl(r, 'flip', (r.free && tall > .35 && tall > wide * .55 ? -m.y : 0) * Rules.Flip, 360, Rules.Flip, dt);
    // Kick and shove run side by side: both at once is a tre flip
    for (const [k, n, long] of [['kick', 'kicks', Rules.Kick], ['shove', 'shoves', Rules.Shove]])
      if (r[k] >= 0 && (r[k] += dt) >= long) { r[k] = -1; r[n]++; }
    if (r.kick < 0 && r.shove < 0) r.mixing = false;
    r.stretch = toward(r.stretch, r.grabbing && m.grab ? 1 : 0, dt / Rules.Reach);
    if (r.stretch > .99) r.grabs += dt;
    if (r.grabbing && !m.grab && r.stretch <= 0) r.grabbing = false;
    if (r.grabbing) return;
    const left = r.airLong - r.airTime, start = (k, ask, long, other, otherLong) => {
      if (r[ask] <= 0 || r[k] >= 0 || r[ask] < Rules.Waits - dt && left < long * Rules.Slack + .05) return;
      if (r[other] >= 0) { if (r.mixing || r[other] > otherLong * Rules.Mix) return; r.mixing = true; r.mixes++; }
      r[ask] = 0; r[k] = 0; this.say(k, p);
    };
    start('kick', 'askKick', Rules.Kick, 'shove', Rules.Shove);
    start('shove', 'askShove', Rules.Shove, 'kick', Rules.Kick);
    if (m.grab && r.kick < 0 && r.shove < 0 && left > Rules.Reach * 2) { r.grabbing = true; this.say('grab', p); }
  }
  fly(p, dt) {
    const r = this.r[p];
    r.airTime += dt;
    move(r.pos, r.vel, dt);
    if (r.noRail <= 0 && r.vel.y < 2.5 && this.catch(p)) return;
    const h = Park.height(r.pos.x, r.pos.z);
    if (r.pos.y > h || r.vel.y >= 4) return;
    r.pos.y = h;
    const l = lands(r);
    if (!l) return this.fall(p);
    this.tricks(p, l === 1);
    const halves = round(r.spin / 180), n = Park.normal(r.pos.x, r.pos.z), f = add(r.vel, n, -dot(r.vel, n));
    r.yaw = yawOf(len(f) > .55 ? unit(f) : r.toAhead);
    r.speed = clamp(max(len(f), len(r.vel) * .82), 4, 15) * (l === 1 ? .6 : 1);
    r.state = 'ride'; r.vel = mul(along(r.yaw, n), r.speed); r.swing = halves & 1 ? 180 : 0;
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
    const phones = rail.spot === S.Headphones;
    this.add(p, phones ? 'Headphones' : 'Grind', (phones ? 2 : 1) * (Rules.P.Grind + Rules.P.GrindSec * r.railTime), rail.spot);
    this.say('off', p);
    const v = { ...r.vel }; v.y = max(0, v.y * .5) + (hop || r.held.jump ? Rules.OffHop : Rules.OffRail);
    r.noRail = .45;
    this.leave(p, flat(r.vel), v, false, rail.spot);
  }

  // ---------------------------------------------------------- points
  tricks(p, sloppy) {
    const r = this.r[p], k = sloppy ? .5 : 1, P = Rules.P;
    if (r.kick >= Rules.Kick * Rules.Slack) r.kicks++;
    if (r.shove >= Rules.Shove * Rules.Slack) r.shoves++;
    const halves = abs(round(r.spin / 180)), flips = round(r.flip / 360), over = abs(flips), tre = min(r.mixes, r.kicks, r.shoves), kicks = r.kicks - tre, shoves = r.shoves - tre;
    const a = (kind, pts, n = 0) => this.add(p, kind, pts * k, r.from, n);
    if (over) a(over > 1 ? 'Double flip' : flips > 0 ? 'Backflip' : 'Frontflip', P.Over * over * (1 + .35 * (over - 1)));
    if (halves) a('Spin ' + min(halves, 6) * 180, P.Half * halves * (1 + .2 * (halves - 1)));
    if (tre) a('Tre flip', P.Tre * tre, tre);
    if (kicks) a('Kickflip', P.Kick * kicks * (1 + .25 * (kicks - 1)), kicks);
    if (shoves) a('Shove-it', P.Shove * shoves * (1 + .25 * (shoves - 1)), shoves);
    if (r.grabs > 0) a('Grab', P.Grab + P.GrabSec * r.grabs);
    if (r.airTime > Rules.AirFrom && (over || halves || r.kicks || r.shoves || r.grabs > 0)) a('Air', P.Air * r.airTime);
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
    for (const s of spots) { this.say('tag', p, { spot: s, stolen: this.owner[s] >= 0 }); this.owner[s] = p; }
    this.clear(r); this.say('bank', p, { much: got });
  }
  clear(r) { r.pot = r.times = r.linkLeft = 0; r.linking = false; r.kinds.clear(); r.spots.clear(); }

  // ---------------------------------------------------------- falling, and each other
  fall(p) {
    const r = this.r[p], lost = this.worth(r);
    r.state = 'down'; r.downFor = Rules.Down; r.falls++; r.vel = mul(flat(r.vel), .4); r.crouch = r.popLeft = 0; r.onTwo = false;
    this.clear(r); this.still(r); this.say('crash', p, { lost });
  }
  tumble(r, dt) {
    const inward = Park.in(r.pos.x, r.pos.z), need = Park.Wall.long + .5 - Park.inside(r.pos.x, r.pos.z);
    if (need > 0) { r.vel = add(r.vel, inward, max(0, -dot(r.vel, inward))); r.pos = add(r.pos, inward, min(need, Rules.Slither * dt)); }
    r.vel.y -= Rules.Gravity * dt; r.pos = add(r.pos, r.vel, dt);
    const g = Park.height(r.pos.x, r.pos.z);
    if (r.pos.y > g + .08) return;
    r.pos.y = g; r.vel = mul(flat(r.vel), Math.exp(-3.5 * dt));
  }
  getUp(r) {
    const inward = Park.in(r.pos.x, r.pos.z), need = Park.Wall.long + .5 - Park.inside(r.pos.x, r.pos.z);
    if (need > 0) { r.pos = add(r.pos, inward, need); r.yaw = yawOf(inward); }
    r.pos.y = Park.height(r.pos.x, r.pos.z);
    r.state = 'ride'; r.speed = 5; r.vel = mul(along(r.yaw, Park.normal(r.pos.x, r.pos.z)), 5); r.swing = r.spin = r.flip = 0; r.safe = Rules.Safe;
  }
  touch() {
    const [a, b] = this.r;
    if (a.state === 'down' || b.state === 'down' || a.safe > 0 || b.safe > 0) return;
    const dx = a.pos.x - b.pos.x, dz = a.pos.z - b.pos.z;
    if (dx * dx + dz * dz > Rules.Touch ** 2 || abs(a.pos.y - b.pos.y) > Rules.TouchHigh) return;
    const fa = len(a.vel), fb = len(b.vel);
    a.safe = b.safe = 1;
    if (abs(fa - fb) < Rules.Faster) {
      const apart = unit(V(dx, 0, dz));
      if (a.state === 'ride') a.yaw = yawOf(add(unit(a.vel), apart, .9));
      if (b.state === 'ride') b.yaw = yawOf(add(unit(b.vel), apart, -.9));
      return this.say('bounce', 0);
    }
    const win = fa > fb ? 0 : 1, got = round(this.worth(this.r[1 - win]) * Rules.Taken / 10) * 10;
    this.fall(1 - win); this.r[win].score += got; this.say('knock', win, { much: got });
  }
}
function move(at, v, dt) {
  at.x += v.x * dt; at.y += v.y * dt - .5 * Rules.Gravity * dt * dt; at.z += v.z * dt; v.y -= Rules.Gravity * dt;
  if (Park.inside(at.x, at.z) >= .3) return;
  const inward = Park.in(at.x, at.z), out = -dot(v, inward);
  if (out > -Rules.Inward) { v.x += inward.x * (out + Rules.Inward); v.z += inward.z * (out + Rules.Inward); }
}
function flight(from, how) {
  const at = { ...from }, v = { ...how }, d = Rules.Dt / 2;
  let t = 0;
  while (t < 6) { move(at, v, d); t += d; if (v.y < 4 && at.y <= Park.height(at.x, at.z)) break; }
  return { time: t, to: at, how: v };
}
function whirl(r, k, ask, each, most, dt) {
  const v = k + 'V';
  if (ask) r[v] = toward(r[v], ask, most * 9 * dt);
  else {
    const goal = round((r[k] + r[v] * Rules.Lead) / each) * each;
    r[v] = clamp((goal - r[k]) * Rules.Settle, -most, most);
    if (abs(goal - r[k]) < .5) { r[k] = goal; r[v] = 0; return; }
  }
  r[k] += r[v] * dt;
}
/** 0: down you go. 1: only just. 2: clean. */
function lands(r) {
  const off = (a, e) => abs(a - round(a / e) * e), f = off(r.flip, 360), s = off(r.spin, 180);
  if (f > Rules.FlipSlack || s > Rules.SpinSlack || r.stretch > .45) return 0;
  if (r.kick > .08 && r.kick < Rules.Kick * Rules.Slack || r.shove > .08 && r.shove < Rules.Shove * Rules.Slack) return 0;
  return f > Rules.Sloppy || s > Rules.Sloppy ? 1 : 2;
}

// ------------------------------------------------------------ the bot
const Lines = [
  [S.North, -10, 11, -10, 22], [S.North, 11, 10.5, 11, 22], [S.North, 24, 11, 24, 22], [S.South, 9, -8, 9, -22], [S.South, -11, -6, -11, -22], [S.South, 27, -11, 27, -22], [S.East, 27, 11, 35, 11], [S.East, 27, -11, 35, -11], [S.West, -24, 6, -35, 6], [S.West, -24, -6, -35, -6],
  [S.Bed, -7, -6, -16, -6], [S.Bed, -8, 13, -16, 13], [S.Board, 0, 0, -13, 0], [S.Board, -27, 0, -16, 0], [S.Towel, 0, 0, 0, -7], [S.Towel, 6, 1, 6, -10], [S.Pizza, 1, 2, 1, 9],
  [S.Donut, 18, 13.5, 18, 5.4], [S.Donut, 18, -13, 18, -5.4], [S.Headphones, 5, 0, 12.4, 0], [S.Rails, -25, 8, -18.5, 8, 1], [S.Rails, 5.5, -14.2, 11, -14.2, 1], [S.Rails, -10, 10.4, -4.5, 10, 1], [S.Rails, 12, 10, 6.5, 10, 1],
];
class Brain {
  constructor(skill, seed = 1) { this.skill = skill; this.seed = seed; this.line = this.last = -1; this.there = this.planned = false; this.patience = 0; }
  roll() { let t = this.seed += 0x6D2B79F5; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return ((t ^ t >>> 14) >>> 0) / 4294967296; }
  choose(g, me, p) {
    let best = -1e9; const ahead = along(me.yaw, V(0, 1, 0));
    Lines.forEach(([spot, fx, fz, tx, tz], i) => {
      const to = V(fx - me.pos.x, 0, fz - me.pos.z), far = len(to), u = unit(to);
      let v = -far * .09 + dot(u, ahead) * 1.1 + dot(unit(V(tx - fx, 0, tz - fz)), u) * .8 + this.roll() * 1.6;
      if (i === this.last) v -= 2.5;
      if (g.owner[spot] === 1 - p) v += .4 + 1.6 * this.skill; else if (g.owner[spot] < 0) v += .4;
      if (spot >= S.North) v += .8;
      if (v > best) { best = v; this.line = i; }
    });
    this.last = this.line; this.there = false; this.patience = 7;
  }
  think(g, p) {
    const me = g.r[p], s = { x: 0, y: 0 }, k = this.skill;
    if (me.state === 'down') { this.line = -1; this.planned = false; return s; }
    if (me.state === 'air') return this.inAir(g, me, s);
    this.planned = false;
    if (me.state === 'grind') { this.line = -1; return s; }
    if (this.line < 0 || (this.patience -= Rules.Dt) < 0) { this.choose(g, me, p); this.two = this.roll() < k * .6; }
    if (this.two && me.linking && me.pot > 0) s.manual = 1;
    const [spot, fx, fz, tx, tz, hop] = Lines[this.line], from = V(fx, 0, fz), to = V(tx, 0, tz), way = unit(add(to, from, -1)), at = flat(me.pos), rel = add(at, from, -1);
    if (len(rel) < 2.2) this.there = true;
    const past = dot(rel, way), wide = abs(dot(rel, cross(V(0, 1, 0), way)));
    if (past > -1 && past < 5 && wide < 1.2 && dot(along(me.yaw, V(0, 1, 0)), way) > .7) this.there = true;
    const aim = this.there ? add(from, way, past + 4.5) : add(from, way, -min(3, len(rel) * .3));
    if (this.there && past > len(add(to, from, -1)) + 6) { this.line = -1; return s; }
    const off = deltaAngle(me.yaw, yawOf(add(aim, at, -1)));
    s.x = clamp(off / 14, -1, 1);
    s.y = abs(off) < 30 ? lerp(0, 1, k * 2) : abs(off) > 95 && me.speed > 7 ? -1 : 0;
    if (abs(off) < 30 && k > (this.there ? .4 : .75) && spot !== S.Headphones) s.push = 1;
    if (this.there) {
      if (hop) { const left = len(add(to, at, -1)); if (left < 3.6 && left > 2.4 && abs(off) < 10) s.jump = 1; }
      else if (k > .25 && spot !== S.Headphones && Park.height(me.pos.x, me.pos.z) > .1) s.jump = 1;
    }
    return s;
  }
  plan(g, me) {
    const k = this.skill, R = () => this.roll();
    this.planned = true; this.line = -1; this.halves = this.flips = 0; this.kick = this.shove = this.grab = false;
    this.slip = R() < lerp(.24, .07, k); this.late = lerp(.28, .04, k) * (.5 + R()); this.side = R() < .5 ? -1 : 1;
    const time = me.airLong - this.late - lerp(.4, .16, k) + (this.slip ? .35 : 0);
    if (time < .45) return;
    const most = min(1 + round(4 * k), Math.floor((time - .12) / .45));
    if (most > 0 && R() < .7) this.halves = 1 + Math.floor(R() * most);
    if (time > 1.12 && R() < .15 + .35 * k) { this.flips = R() < .65 ? 1 : -1; if (time > 2.05 && R() < k * .6) this.flips *= 2; }
    if (this.flips && R() > k) this.halves = 0;
    if (R() < .5 + .4 * k) {
      if (time > 1 && R() < .25) this.grab = true;
      else if (time > .7 && R() < k * .6) this.kick = this.shove = true;
      else if (g.fresh(me, 'Kickflip') > g.fresh(me, 'Shove-it') || R() < .5) this.kick = true; else this.shove = true;
    }
  }
  inAir(g, me, s) {
    if (!this.planned) this.plan(g, me);
    if (me.airTime < this.late) return s;
    if (abs(me.spin) < this.halves * 180 - Rules.Spin * Rules.Lead - 20) s.x = this.side;
    if (abs(me.flip) < abs(this.flips) * 360 - Rules.Flip * Rules.Lead - 30) s.y = this.flips > 0 ? -1 : 1;
    if (this.kick && me.kick < 0 && !me.kicks) s.kick = 1;
    if (this.shove && me.shove < 0 && !me.shoves) s.shove = 1;
    if (this.grab && me.airTime < me.airLong - (this.slip ? .08 : .5)) s.grab = 1;
    return s;
  }
}

/** How a rider stands: which way is ahead, and which way is up, before spins and flips. */
function stand(r) {
  if (r.state === 'air') {
    const t = r.airLong > 0 ? clamp(r.airTime / r.airLong, 0, 1) : 1, s = t * t * (3 - 2 * t), mix = (a, b, k) => unit(add(mul(a, 1 - k), b, k + 1e-4));
    const up = mix(r.fromUp, r.toUp, s);
    let ahead;
    if (r.wall) {
      const a = PI * s * r.turn, side = cross(r.fromUp, r.fromAhead);
      ahead = add(mul(r.fromAhead, cos(a)), side, sin(a));
      ahead = mix(ahead, r.toAhead, clamp(t * 3 - 2, 0, 1));
    } else ahead = mix(r.fromAhead, r.toAhead, s);
    return { ahead: unit(add(ahead, up, -dot(ahead, up))), up };
  }
  if (r.state === 'grind') { const w = mul(Park.Rails[r.rail].at(clamp(r.railAt, 0, Park.Rails[r.rail].long)).way, r.railWay); return { ahead: w, up: unit(add(V(0, 1, 0), w, -w.y)) }; }
  const up = Park.normal(r.pos.x, r.pos.z);
  return { ahead: along(r.yaw, up), up };
}
const all = { Rules, Park, Spots, Names, S, Game, Brain, stand, along, V };
if (typeof module !== 'undefined') module.exports = all; else root.Sim = all;
})(this);
