// Run It Back: the rules, with no drawing. Metres, seconds, 60 steps a second. Yaw 0 looks at +z.
const Sim = (() => {
const Dt = 1 / 60;

// Every number to tune.
const Rules = {
  Word: 'VHS',              // spell it and you've lost
  TapeLength: 14,           // longest recording
  FewestMoves: 3,           // a tape with less on it doesn't count
  Pass: 60,                 // % of the tape you have to match to stay clean
  Lead: 0.6,                // how far the ghost is ahead of you
  Run: 7.2, Accel: 42, Brake: 34, AirAccel: 13,
  Gravity: 20, Jump: 7.2, CutShort: 2.4, Coyote: 0.12, Buffer: 0.14,
  WallTime: 1.15, WallSpeed: 7.4, WallFall: 4.6, KickOut: 5.6, KickUp: 6.6,
  UpSpeed: 7.3, UpFall: 12.5, UpTime: 0.56, Reach: 1.95,
  VaultHigh: 1.2, VaultDeep: 1.8,
  Slide: 9, SlideTime: 0.75, SlideHeight: 0.8,
  FlipTime: 0.58, FlipDone: 0.78,      // land with less of the flip done than this and you bail
  RollFor: 0.5, RollEarly: 0.4,
  HardFall: 12.2,           // land faster than this without a roll and you bail
  BailTime: 1.1,
  NearPerfect: 1.3, NearGood: 2.2, NearAny: 3.4,        // metres from where the move was
  TimePerfect: 0.55, TimeGood: 1.2,                     // seconds off
  Half: 0.3, Tall: 1.7,
};

const box = (name, x0, x1, z0, z1, y0, y1, o) => ({ name, x0, x1, z0, z1, y0, y1, ...o });
// The schoolyard. `look` is only for view.js. `soft`: no running on it.
const Yard = [
  box('school', -30, 30, 18, 26, 0, 9, { look: 'brick' }),
  box('annex', -24, -12, 10, 18, 0, 3.4, { look: 'annex' }),
  box('canopy', -6, 4, 14.6, 18, 2.75, 3, { look: 'canopy' }),
  box('machines', 7.4, 9.8, 15.4, 18, 0, 2.2, { look: 'machines' }),
  box('terrace', 13, 24, 2, 18, 0, 1.4, { look: 'terrace' }),
  ...[0, 1, 2].map(i => box('step' + i, 10.9 + i * 0.7, 13, 6, 10, 0, 0.35 * (i + 1), { look: 'step' })),
  box('muralA', -5.2, -4.8, -6, 3.5, 0, 3.6, { look: 'mural' }),
  box('muralB', -1.5, -1.1, 0.5, 9.5, 0, 3.6, { look: 'mural2' }),
  box('planter1', 3, 7.4, -8.4, -7.4, 0, 0.9, { look: 'planter' }),
  box('planter2', 3, 7.4, -3.4, -2.4, 0, 0.9, { look: 'planter' }),
  box('trailer', 2.4, 11.4, 1.4, 4, 1.05, 3.5, { look: 'trailer' }),
  box('wheelsL', 2.6, 3.5, 1.5, 3.9, 0, 1.05, { look: 'wheels' }),
  box('wheelsR', 9.8, 11.2, 1.5, 3.9, 0, 1.05, { look: 'wheels' }),
  box('container', -14.6, -12.2, -0.4, 6, 0, 2.6, { look: 'container' }),
  box('dumpster', -14.4, -12.4, -4.2, -2.6, 0, 1.3, { look: 'dumpster' }),
  box('shed', 18.6, 24, -14, -6.4, 0, 4.2, { look: 'shed' }),
  box('van', 18.8, 21.4, -3.6, -0.2, 0, 2.3, { look: 'van' }),
  box('barrier1', -20.5, -17.5, -3, -2.4, 0, 0.95, { look: 'barrier' }),
  box('barrier2', -20.5, -17.5, 2.6, 3.2, 0, 0.95, { look: 'barrier' }),
  box('table', 14, 16.6, 11.6, 13, 1.4, 2.2, { look: 'table' }),
  // The fence.
  box('west', -25, -24, -19, 27, 0, 12, { soft: true }),
  box('east', 24, 25, -19, 27, 0, 12, { soft: true }),
  box('south', -25, 25, -19, -18, 0, 12, { soft: true }),
];
const Rails = [
  { name: 'flat bar', a: [-11.6, 0.75, -9.6], b: [-4.6, 0.75, -9.6] },
  { name: 'handrail', a: [13.4, 2.25, 5.6], b: [9.4, 0.7, 5.6] },
];
const Start = { x: 0, z: -14.5, yaw: 0 };

const hyp = Math.hypot, clamp = (v, a, b) => v < a ? a : v > b ? b : v;
const turn = a => { a %= Math.PI * 2; return a > Math.PI ? a - Math.PI * 2 : a < -Math.PI ? a + Math.PI * 2 : a; };
const hits = (b, x, y, z, h, tall) => x + h > b.x0 && x - h < b.x1 && z + h > b.z0 && z - h < b.z1 && y + tall > b.y0 + 0.001 && y < b.y1 - 0.001;

class Runner {
  constructor() { this.events = []; this.reset(); }
  reset(at = Start) {
    Object.assign(this, {
      x: at.x, y: at.y || 0, z: at.z, vx: at.vx || 0, vy: 0, vz: at.vz || 0, yaw: at.yaw || 0,
      mode: 'run', mt: 0, stride: 0, side: 0, flip: -1, flipKind: '', flips: 0,
      coyote: 0, jumpBuf: 0, rollBuf: 0, air: 0, wall: null, wallOff: 0, last: null, lift: null, walled: false,
      ground: null, path: null, rail: null, t: 0, cut: false,
    });
    this.events.length = 0;
  }
  get speed() { return hyp(this.vx, this.vz); }
  say(kind, at = this, t = this.t) { this.events.push({ kind, t, x: at.x, y: at.y, z: at.z }); }
  go(mode) { this.mode = mode; this.mt = 0; }
  free(x, y, z, tall = Rules.Tall) { return !Yard.some(b => hits(b, x, y, z, Rules.Half - 0.02, tall)); }
  floor(x, z, y) { let top = 0; for (const b of Yard) if (b.y1 <= y + 0.05 && b.y1 > top && hits(b, x, b.y1 - 0.01, z, Rules.Half - 0.001, 0.01)) top = b.y1; return top; }

  // pad: mx, mz (where to, in the yard, length ≤ 1), hold (jump is down), jump, slide, flip (pressed this step)
  step(pad) {
    const R = Rules;
    this.t += Dt; this.mt += Dt;
    this.jumpBuf = pad.jump ? R.Buffer : this.jumpBuf - Dt;
    this.rollBuf = pad.slide ? R.RollEarly : this.rollBuf - Dt;
    this.wallOff -= Dt;
    if (this.flip >= 0) { this.flip += Dt / R.FlipTime; if (this.flip >= 1) this.flip = -1; }
    this['do_' + this.mode](pad);
    this.x = clamp(this.x, -23.7, 23.7); this.z = clamp(this.z, -17.7, 17.7);
  }

  face(vx, vz, rate) { if (hyp(vx, vz) > 0.6) this.yaw += clamp(turn(Math.atan2(vx, vz) - this.yaw), -rate * Dt, rate * Dt); }
  steer(pad, accel, top) {
    const tx = pad.mx * top - this.vx, tz = pad.mz * top - this.vz, d = hyp(tx, tz), a = accel * Dt;
    if (d <= a) { this.vx += tx; this.vz += tz; } else { this.vx += tx / d * a; this.vz += tz / d * a; }
  }
  slip(tall, up) { // sideways, bumping into things; `up`: steps that high are walked up
    for (const axis of ['x', 'z']) {
      const v = 'v' + axis, old = this[axis];
      this[axis] += this[v] * Dt;
      const b = Yard.find(b => hits(b, this.x, this.y, this.z, Rules.Half, tall));
      if (!b) continue;
      if (up && b.y1 - this.y <= up && this.free(this.x, b.y1, this.z, tall)) { this.y = b.y1; continue; }
      this.bump = { x: this.vx, z: this.vz };
      this[axis] = old; this[v] = 0;
    }
  }

  do_run(pad) {
    const R = Rules, moving = hyp(pad.mx, pad.mz) > 0.1;
    this.steer(pad, moving ? R.Accel : R.Brake, R.Run);
    this.face(this.vx, this.vz, 14);
    this.slip(R.Tall, 0.4);
    this.stride += this.speed * Dt * 1.55;
    this.onFloor();
    if (this.mode !== 'run') return;
    if (this.jumpBuf > 0) { this.jumpBuf = 0; if (!this.vault(pad)) this.jump(); }
    else if (pad.slide && this.speed > 3) this.slide();
  }
  onFloor() {
    const f = this.floor(this.x, this.z, this.y);
    if (this.y - f > 0.4) { this.takeOff(); this.coyote = Rules.Coyote; this.go('air'); this.air = 0; this.vy = 0; }
    else { this.y = f; this.vy = 0; this.ground = this.on(); this.flips = 0; this.last = null; }
  }
  on() { return Yard.find(b => Math.abs(b.y1 - this.y) < 0.03 && hits(b, this.x, b.y1 - 0.02, this.z, Rules.Half, 0.01)) || null; }
  takeOff() { this.lift = { x: this.x, y: this.y, z: this.z, t: this.t, on: this.on(), stand: this.y }; this.walled = false; }
  jump() { this.takeOff(); this.vy = Rules.Jump; this.y += 0.02; this.coyote = 0; this.go('air'); this.air = 0; this.cut = false; this.rollBuf = 0; }
  slide() {
    const s = Math.max(this.speed, 0.1), to = Math.max(s, Rules.Slide);
    this.vx *= to / s; this.vz *= to / s; this.rollBuf = 0; this.go('slide'); this.say('Slide');
  }
  do_slide(pad) {
    const R = Rules, covered = !this.free(this.x, this.y, this.z);
    if (covered && this.speed < 1.5) { this.vx = 0; this.vz = this.z > 2.7 ? 2 : -2; }    // stopped under the trailer: out the nearest side
    const s = this.speed || 0.1;
    const to = Math.max(covered ? 4.5 : 0, s - (covered ? 4 : 5) * Dt);
    this.vx *= to / s; this.vz *= to / s;
    this.slip(R.SlideHeight, 0.2);
    const f = this.floor(this.x, this.z, this.y);
    if (this.y - f > 0.4) { this.takeOff(); this.go('air'); this.air = 0; this.vy = 0; return; }
    this.y = f;
    if (covered) return;
    if (this.jumpBuf > 0) { this.jumpBuf = 0; this.jump(); }
    else if (this.mt > R.SlideTime || this.speed < 2) this.go('run');
  }

  // Straight ahead: the first thing in the way, where it starts and where it ends.
  ahead(dx, dz, far, y) {
    let best = null;
    for (const b of Yard) {
      if (b.y1 <= y + 0.05 || b.y0 > y + 0.6) continue;
      let t0 = 0, t1 = 99;
      for (const [p, d, lo, hi] of [[this.x, dx, b.x0, b.x1], [this.z, dz, b.z0, b.z1]]) {
        if (Math.abs(d) < 1e-6) { if (p < lo || p > hi) t1 = -1; continue; }
        const a = (lo - p) / d, c = (hi - p) / d;
        t0 = Math.max(t0, Math.min(a, c)); t1 = Math.min(t1, Math.max(a, c));
      }
      if (t0 < t1 && t0 <= far && (!best || t0 < best.t0)) best = { b, t0, t1 };
    }
    return best;
  }
  vault(pad) {
    const R = Rules, w = hyp(pad.mx, pad.mz);
    if (w < 0.3) return false;
    const dx = pad.mx / w, dz = pad.mz / w, a = this.ahead(dx, dz, 1.7, this.y);
    if (!a || a.b.soft) return false;
    const high = a.b.y1 - this.y, out = a.t1 + 0.55;
    if (high < 0.42 || high > R.VaultHigh || a.t1 - a.t0 > R.VaultDeep) return false;
    const ex = this.x + dx * out, ez = this.z + dz * out;
    if (!this.free(ex, a.b.y1 + 0.02, ez)) return false;
    const sp = Math.max(this.speed, 6.4);
    this.takeOff();
    this.path = { x: this.x, y: this.y, z: this.z, ex, ez, top: a.b.y1 + 0.12, dur: out / sp, vx: dx * sp, vz: dz * sp, in: a.t0 / out };
    this.yaw = Math.atan2(dx, dz);
    this.go('vault'); this.say('Vault');
    return true;
  }
  do_vault() {
    const p = this.path, k = Math.min(1, this.mt / p.dur), up = Math.min(1, k / Math.max(0.25, p.in));
    this.x = p.x + (p.ex - p.x) * k; this.z = p.z + (p.ez - p.z) * k;
    this.y = p.y + (p.top - p.y) * (1 - (1 - up) ** 2);
    if (k >= 1) { this.vx = p.vx; this.vz = p.vz; this.vy = 0; this.walled = true; this.go('air'); this.air = 0.2; }
  }

  // The wall within reach, and which way it faces.
  near() {
    const h = Rules.Half, far = 0.32;
    let best = null;
    for (const b of Yard) {
      if (b.soft || b.y1 < this.y + 1 || b.y0 > this.y + 0.5) continue;
      for (const [nx, nz, gap, inside] of [
        [1, 0, this.x - h - b.x1, this.z > b.z0 && this.z < b.z1], [-1, 0, b.x0 - this.x - h, this.z > b.z0 && this.z < b.z1],
        [0, 1, this.z - h - b.z1, this.x > b.x0 && this.x < b.x1], [0, -1, b.z0 - this.z - h, this.x > b.x0 && this.x < b.x1]])
        if (inside && gap > -0.05 && gap < far && (!best || gap < best.gap)) best = { b, nx, nz, gap, id: b.name + nx + ',' + nz };
    }
    return best;
  }
  do_air(pad) {
    const R = Rules;
    this.air += Dt; this.coyote -= Dt;
    if (this.jumpBuf > 0 && this.coyote > 0) { this.jumpBuf = 0; if (!this.vault(pad)) this.jump(); return; }
    if (this.jumpBuf > 0 && this.wallOff > 0 && this.wall) { this.jumpBuf = 0; this.kick(false); return; }
    if (!pad.hold && this.vy > R.CutShort && !this.cut && !this.walled && this.lift && this.lift.y < this.y) { this.vy = R.CutShort; this.cut = true; }
    this.steer(pad, R.AirAccel * (hyp(pad.mx, pad.mz) > 0.1 ? 1 : 0.2), R.Run);
    this.face(this.vx, this.vz, 5);
    this.vy = Math.max(this.vy - R.Gravity * Dt, -24);
    if (pad.flip && this.flip < 0) this.spin(pad);

    this.bump = null;
    const px = this.vx, pz = this.vz;
    this.slip(R.Tall, 0);
    const w = this.near(), wish = hyp(pad.mx, pad.mz);
    if (w && wish > 0.3) {
      const into = -(pad.mx * w.nx + pad.mz * w.nz) / wish, vInto = -(px * w.nx + pz * w.nz) / Math.max(hyp(px, pz), 0.1);
      const high = w.b.y1 - this.y;
      if (into > 0.62 && high > 0.3 && high <= R.Reach && this.vy < 4.5 && this.flip < 0 && this.pullUp(w)) return;
      if (pad.hold && this.air > 0.06 && this.flip < 0 && this.last !== w.id && this.vy > -7) {
        const m = Math.max(into, vInto);
        if (m > 0.8 && into > 0.6) { this.catchWall(w, 'up', px, pz); return; }
        if (into > -0.35 && hyp(px, pz) > 3) { this.catchWall(w, 'wall', px, pz); return; }
      }
    }
    if (this.onRail()) return;

    const was = this.y;
    this.y += this.vy * Dt;
    if (this.vy > 0) {
      const b = Yard.find(b => hits(b, this.x, this.y, this.z, R.Half - 0.02, R.Tall));
      if (b) { this.y = was; this.vy = 0; }
      return;
    }
    const f = this.floor(this.x, this.z, was);
    if (this.y <= f) this.land(f, pad);
  }
  spin(pad) {
    const f = pad.mx * Math.sin(this.yaw) + pad.mz * Math.cos(this.yaw), s = pad.mx * Math.cos(this.yaw) - pad.mz * Math.sin(this.yaw);
    this.flipKind = pad.kind || (f < -0.5 ? 'Back flip' : Math.abs(s) > 0.65 ? 'Side flip' : 'Front flip');
    this.flip = 0; this.flips++; this.side = s < 0 ? 1 : -1;
    this.say(this.flipKind);
  }
  land(f, pad) {
    const R = Rules, hard = -this.vy, l = this.lift;
    this.y = f; this.vy = 0;
    const on = this.on();
    if (this.flip >= 0 && this.flip < R.FlipDone) return this.bail();
    this.flip = -1;
    if (this.rollBuf > 0 && hard > 8) {
      this.gap(on, l);
      const s = Math.max(this.speed, 0.1), to = Math.max(6.4, s);
      if (this.speed < 0.6) { this.vx = Math.sin(this.yaw) * to; this.vz = Math.cos(this.yaw) * to; } else { this.vx *= to / s; this.vz *= to / s; }
      this.rollBuf = 0; this.go('roll'); this.say('Roll');
      return;
    }
    if (hard > R.HardFall) return this.bail();
    this.gap(on, l);
    if (hard > 9.4) { this.vx *= 0.45; this.vz *= 0.45; }
    this.thud = hard; this.go('run');
    if (this.rollBuf > 0 && this.speed > 3) this.slide();   // asked for just before landing
  }
  gap(on, l) { if (on && l && l.on && !this.walled && l.on !== on && l.stand >= 1 && this.y >= 1 && hyp(this.x - l.x, this.z - l.z) > 2) this.say('Gap', l, l.t); }
  bail() { this.flip = -1; this.vx *= 0.35; this.vz *= 0.35; this.go('bail'); this.say('Bail'); }
  do_bail() {
    this.vx *= 0.93; this.vz *= 0.93; this.slip(0.6, 0.2);
    const f = this.floor(this.x, this.z, this.y); this.vy -= Rules.Gravity * Dt; this.y = Math.max(f, this.y + this.vy * Dt); if (this.y === f) this.vy = 0;
    if (this.mt > Rules.BailTime) { this.jumpBuf = this.rollBuf = 0; this.go(this.free(this.x, this.y, this.z) ? 'run' : 'slide'); }
  }
  do_roll(pad) {
    this.slip(0.8, 0.4);
    const f = this.floor(this.x, this.z, this.y);
    if (this.y - f > 0.4) { this.takeOff(); this.go('air'); this.air = 0; return; }
    this.y = f; this.last = null;
    if (this.mt > Rules.RollFor) this.go(this.free(this.x, this.y, this.z) ? 'run' : 'slide');
  }

  catchWall(w, how, px, pz) {
    const R = Rules;
    this.wall = w; this.last = w.id; this.walled = true;
    const h = R.Half + 0.02;
    if (w.nx > 0) this.x = w.b.x1 + h; else if (w.nx < 0) this.x = w.b.x0 - h; else if (w.nz > 0) this.z = w.b.z1 + h; else this.z = w.b.z0 - h;
    if (how === 'up') {
      this.vx = this.vz = 0; this.vy = Math.max(this.vy, R.UpSpeed); this.yaw = Math.atan2(-w.nx, -w.nz);
      this.go('up'); this.upSaid = false;
    } else {
      const ax = Math.abs(w.nz), az = Math.abs(w.nx), s = Math.sign(px * ax + pz * az) || 1;
      this.vx = ax * s * R.WallSpeed; this.vz = az * s * R.WallSpeed;
      this.vy = clamp(this.vy * 0.4 + 1.3, 0.8, 3);
      this.yaw = Math.atan2(this.vx, this.vz);
      // Which side the wall is on: 1 is their left.
      this.side = Math.sign(-w.nx * Math.cos(this.yaw) + w.nz * Math.sin(this.yaw)) || 1;
      this.go('wall'); this.say('Wall run');
    }
  }
  stillThere() { const w = this.near(); return w && w.id === this.wall.id; }
  do_wall(pad) {
    const R = Rules;
    if (this.jumpBuf > 0 && this.mt > 0.08) { this.jumpBuf = 0; return this.kick(true); }
    this.vy -= R.WallFall * Dt;
    this.slip(R.Tall, 0); this.y += this.vy * Dt; this.stride += R.WallSpeed * Dt * 1.55;
    const f = this.floor(this.x, this.z, this.y + 0.3);
    if (this.y <= f) { this.y = f; return this.go('run'); }
    if (!pad.hold || this.mt > R.WallTime || !this.stillThere() || this.speed < 2) {
      this.vx += this.wall.nx * 1.2; this.vz += this.wall.nz * 1.2; this.vy = Math.max(this.vy, 1.5); this.wallOff = 0.16; this.air = 0; this.coyote = 0; this.go('air');
    }
  }
  do_up(pad) {
    const R = Rules, w = this.wall;
    if (pad.flip) { this.kick(true); this.events.pop(); this.flip = 0; this.flips++; this.flipKind = 'Back flip'; this.yaw += Math.PI; this.say('Wall flip'); return; }
    if (this.jumpBuf > 0 && this.mt > 0.1) { this.jumpBuf = 0; return this.kick(true); }
    this.vy -= R.UpFall * Dt; this.stride += 7 * Dt * 1.55;
    if (this.free(this.x, this.y + this.vy * Dt, this.z)) this.y += this.vy * Dt; else this.vy = 0;
    const high = w.b.y1 - this.y, want = -(pad.mx * w.nx + pad.mz * w.nz) > 0.4;
    if (high <= R.Reach && this.mt > 0.1 && want && this.pullUp(w)) return;
    if (this.mt > R.UpTime || !pad.hold) { this.wallOff = 0.2; this.air = 0; this.coyote = 0; this.go('air'); }
  }
  kick() {
    const R = Rules, w = this.wall, keep = this.mode === 'wall' || this.speed > 3 ? 0.92 : 0;
    this.vx = this.vx * keep + w.nx * R.KickOut; this.vz = this.vz * keep + w.nz * R.KickOut; this.vy = R.KickUp;
    this.last = w.id; this.wallOff = 0; this.walled = true; this.yaw = Math.atan2(this.vx, this.vz); this.air = 0; this.coyote = 0; this.cut = true;
    this.go('air'); this.say('Wall kick');
  }
  pullUp(w) {
    const top = w.b.y1, ex = this.x - w.nx * 0.75, ez = this.z - w.nz * 0.75;
    if (!this.free(ex, top + 0.02, ez)) return false;
    const high = top - this.y, l = this.lift, from = l ? l.stand : 0;
    this.path = { x: this.x, y: this.y, z: this.z, ex, ez, top, dur: 0.16 + 0.15 * high, dx: -w.nx, dz: -w.nz, high };
    this.yaw = Math.atan2(-w.nx, -w.nz); this.flip = -1; this.go('mantle');
    if (top - from >= 1.2) this.say('Climb'); else if (l && l.on && l.on !== w.b && !this.walled && l.stand >= 1) this.gapLater = l; 
    return true;
  }
  do_mantle() {
    const p = this.path, k = Math.min(1, this.mt / p.dur), up = Math.min(1, k / 0.75), on = clamp((k - 0.55) / 0.45, 0, 1);
    this.y = p.y + (p.top + 0.01 - p.y) * up; this.x = p.x + (p.ex - p.x) * on; this.z = p.z + (p.ez - p.z) * on;
    if (k >= 1) {
      this.vx = p.dx * 4.5; this.vz = p.dz * 4.5; this.vy = 0; this.y = p.top; this.go('run');
      if (this.gapLater) { this.gap(this.on(), this.gapLater); this.gapLater = null; }
    }
  }

  onRail() {
    if (this.vy > 1.5 || this.flip >= 0 && this.flip < Rules.FlipDone || this.mt < 0.1) return false;
    for (const r of Rails) {
      const dx = r.b[0] - r.a[0], dy = r.b[1] - r.a[1], dz = r.b[2] - r.a[2], len = hyp(dx, dz);
      const k = ((this.x - r.a[0]) * dx + (this.z - r.a[2]) * dz) / (len * len);
      if (k < -0.03 || k > 0.97) continue;
      const off = hyp(this.x - r.a[0] - dx * k, this.z - r.a[2] - dz * k), y = r.a[1] + dy * k;
      const along = (this.vx * dx + this.vz * dz) / len;
      if (off > 0.45 || this.y - y > 0.2 || this.y - y < -0.45 || Math.abs(along) < 2) continue;
      this.rail = { r, k: clamp(k, 0, 1), dir: Math.sign(along), len, dx, dy, dz, sp: Math.max(6.2, Math.abs(along)) };
      this.flip = -1; this.walled = true; this.last = null; this.go('rail'); this.yaw = Math.atan2(dx * this.rail.dir, dz * this.rail.dir); this.say('Rail');
      return true;
    }
    return false;
  }
  do_rail() {
    const q = this.rail;
    q.sp = clamp(q.sp - q.dir * q.dy / q.len * 6 * Dt, 3, 9.5);
    q.k += q.dir * q.sp * Dt / q.len;
    const k = clamp(q.k, 0, 1);
    this.x = q.r.a[0] + q.dx * k; this.y = q.r.a[1] + q.dy * k; this.z = q.r.a[2] + q.dz * k;
    this.vx = q.dx / q.len * q.dir * q.sp; this.vz = q.dz / q.len * q.dir * q.sp;
    const off = this.jumpBuf > 0;
    if (off || q.k <= 0 || q.k >= 1) {
      this.takeOff(); this.walled = true; this.lift.stand = 0; this.jumpBuf = 0; this.vy = off ? 6.4 : 1.5; this.y += 0.05; this.air = 0; this.coyote = 0; this.cut = true; this.go('air');
    }
  }

  frame() { return { x: this.x, y: this.y, z: this.z, yaw: this.yaw, mode: this.mode, mt: this.mt, flip: this.flip, flipKind: this.flipKind, stride: this.stride, side: this.side, speed: this.speed, vx: this.vx, vz: this.vz, vy: this.vy, high: this.path ? this.path.high || 1 : 1, dur: this.path ? this.path.dur : 1 }; }
}

// A recording: one frame a step, and the moves in it.
class Tape {
  constructor(by) { this.by = by; this.frames = []; this.moves = []; this.bailed = false; }
  get length() { return this.frames.length * Dt; }
  add(runner) {
    for (const e of runner.events) {
      if (e.kind === 'Bail') { this.bailed = true; continue; }
      // Tapping the same move over and over on one spot is one move.
      if (this.moves.some(m => m.kind === e.kind && e.t - m.t < 1.6 && hyp(m.x - e.x, m.z - e.z) < 3)) continue;
      this.moves.push({ kind: e.kind, t: e.t, x: e.x, y: e.y, z: e.z, filmed: false });
      this.moves.sort((a, b) => a.t - b.t);
    }
    this.frames.push(runner.frame());
  }
  at(t) { return this.frames[clamp(Math.round(t / Dt), 0, this.frames.length - 1)]; }
  get good() { return !this.bailed && this.moves.length >= Rules.FewestMoves; }
  // Where to join in again: on their feet, after move i. Comes with the first move that can still be done.
  after(i) {
    for (let n = i + 1; n <= this.moves.length; n++) {
      const from = Math.ceil(this.moves[n - 1].t / Dt) + 1, to = n < this.moves.length ? Math.floor(this.moves[n].t / Dt) - 12 : this.frames.length - 1;
      for (let f = from; f <= to; f++) if (this.frames[f] && this.frames[f].mode === 'run' && this.frames[f].mt > 0.05) return { next: n, frame: this.frames[f], t: f * Dt };
    }
    return { next: this.moves.length, frame: this.frames[this.frames.length - 1], t: this.length };
  }
}

// How close somebody comes to a tape.
const Points = { Perfect: 100, Good: 75, Sloppy: 45, Missed: 0 };
class Copy {
  constructor(tape) { this.tape = tape; this.grades = tape.moves.map(() => null); this.behind = 0; this.line = 0; this.steps = 0; this.t = 0; this.news = []; }
  get next() { const i = this.grades.findIndex(g => g === null); return i < 0 ? this.grades.length : i; }
  get tapeTime() { return this.t - this.behind; }           // where on the tape you should be
  give(i, g) { this.grades[i] = g; this.news.push({ i, grade: g, kind: this.tape.moves[i].kind }); }
  hit(e) {
    const R = Rules, m = this.tape.moves;
    let best = -1, near = R.NearAny;
    for (let i = this.next; i < m.length && i < this.next + 4; i++) {
      const d = hyp(m[i].x - e.x, m[i].z - e.z) + Math.abs(m[i].y - e.y) * 0.6;
      if (this.grades[i] === null && m[i].kind === e.kind && d < near && Math.abs(this.tapeTime - R.Lead - m[i].t) < 5) { near = d; best = i; }
    }
    if (best < 0) return null;
    // A gap only counts once they've landed, so what they do over it comes in first.
    for (let i = this.next; i < best; i++) if (this.grades[i] === null && !(m[i].kind === 'Gap' && m[best].t - m[i].t < 1.2)) this.give(i, 'Missed');
    const late = e.t - this.behind - R.Lead * 0.5 - m[best].t, off = Math.abs(late);
    const g = near <= R.NearPerfect && off <= R.TimePerfect ? 'Perfect' : near <= R.NearGood && off <= R.TimeGood ? 'Good' : 'Sloppy';
    this.give(best, g);
    if (late > 0.25) this.behind += late;                   // late is paid for once
    return g;
  }
  step(runner) {
    this.t = runner.t; this.steps++;
    for (const e of runner.events) if (e.kind !== 'Bail') this.hit(e);
    let d = 9;
    const mid = Math.round((this.tapeTime - Rules.Lead * 0.5) / Dt);
    for (let k = -60; k <= 60; k += 6) { const f = this.tape.frames[mid + k]; if (f) d = Math.min(d, hyp(f.x - runner.x, f.z - runner.z) + Math.abs(f.y - runner.y) * 0.4); }
    this.line += clamp(1 - (d - 1) / 3.5, 0, 1);
    // Long gone: missed.
    const m = this.tape.moves, n = this.next;
    if (n < m.length && this.tapeTime - m[n].t > 3.6) {
      this.give(n, 'Missed');
      if (n + 1 < m.length) this.behind += Math.max(0, this.tapeTime - (m[n + 1].t - 0.8));   // and the tape waits for them
    }
  }
  skip(runner) { // give up on the next move and join in after it
    const j = this.tape.after(this.next < this.grades.length ? this.next : this.grades.length - 1);
    for (let i = this.next; i < j.next; i++) if (this.grades[i] === null) this.give(i, 'Missed');
    const t = runner.t; runner.reset({ ...j.frame }); runner.t = t; this.t = t; this.behind = t - j.t - Rules.Lead * 0.5;
  }
  get done() { return this.tapeTime > this.tape.length + 1.2 || this.next >= this.grades.length && this.tapeTime > this.tape.length - 0.2; }
  get score() {
    const g = this.grades.reduce((s, x) => s + Points[x || 'Missed'], 0) / Math.max(1, this.grades.length);
    return Math.round(g * 0.8 + (this.steps ? this.line / this.steps : 0) * 20);
  }
}

// The computer's own lines. A point is x, z and what to do there: j jump and hold, k jump again, h let go, s slide, r roll when landing,
// f/b/d front, back, side flip; a number in front waits that long first. c: only pressing on.
const Lines = [
  { name: 'Lunch break', hard: 0, way: [[5, -9.6, 'j'], [5, -4.6, 'j'], [5.6, 0.2, 's'], [5.8, 7.5, 'j .1f'], [5.8, 12.6]] },
  { name: 'Detention', hard: 0, way: [[-13.4, -11, ''], [-13.4, -5.4, 'j'], [-13.4, -3.2, 'j'], [-13.4, 1, ''], [-13.4, 5.5, 'j .12f .7r'], [-13, 9]] },
  { name: 'Art class', hard: 1, way: [[-3.9, -8.6, ''], [-4.35, -6.4, 'j'], [-4.4, -0.6, 'k'], [-2, 3, 'c'], [-1.95, 9.2, 'h'], [-1.9, 10.4, ''], [-1.9, 12, 'j .1b'], [-1.9, 13.6]] },
  { name: 'Flat bar', hard: 0, way: [[-1.5, -11.2, ''], [-3.2, -9.6, 'j'], [-11.2, -9.6, ''], [-16, -8.6, ''], [-19, -4.4, 'j'], [-19, 0.9, 'j'], [-19, 5, 's'], [-19, 8.6]] },
  { name: 'Hall pass', hard: 2, way: [[-13.4, -11, ''], [-13.4, -5.4, 'j'], [-13.4, -3.2, 'j'], [-13.4, 5.6, 'j'], [-13.4, 12, 'h'], [-13.4, 15.4, ''], [-12.4, 17.2, 'j'], [-6, 17.6, 'h'], [2, 16.4, ''], [3.7, 16.4, 'j .1f .7r'], [9, 12.6]] },
  { name: 'Skip day', hard: 2, way: [[14, -11, ''], [17.4, -10.2, 'j'], [20, -10.2, 'h'], [20.1, -6.8, 'j .5h'], [20.1, -0.6, 'j'], [20.1, 5.6, 'h'], [16.9, 5.6, 'j'], [9, 5.6, 'h'], [6.9, 6.6, ''], [6.7, 4.9, 's'], [6.6, 0], [6.4, -1.6]] },
  { name: 'Fire drill', hard: 1, way: [[6, -12, ''], [5.2, -9.6, 'j'], [4.6, -4.6, 'j'], [0.6, -0.6, ''], [-0.55, 0.9, 'j'], [-0.6, 7, 'k'], [2.6, 10, 'h'], [6, 11, ''], [8.6, 13.8, 'j'], [8.6, 16.6, 'h'], [9.5, 16.6, 'j .1f'], [15.2, 16.4, ''], [18, 13]] },
];
// Turns a line into a pad, one step at a time.
class Driver {
  constructor(line) { this.way = line.way; this.i = 0; this.queue = []; this.hold = false; this.roll = 0; this.over = 0; this.from = null; }
  pad(r) {
    const p = { mx: 0, mz: 0, jump: false, hold: false, slide: false, flip: false };
    if (!this.from) this.from = { x: r.x, z: r.z };
    let at = this.way[this.i];
    while (at) {
      const lx = at[0] - this.from.x, lz = at[1] - this.from.z, len = hyp(lx, lz) || 1;
      if (((at[0] - r.x) * lx + (at[1] - r.z) * lz) / len > 0.12) break;
      let wait = 0;
      for (const [, d, a] of (at[2] || '').matchAll(/([\d.]*)([a-z])/g)) { wait = +d || 0; this.queue.push([r.t + wait, a]); }
      this.from = { x: at[0], z: at[1] }; at = this.way[++this.i];
    }
    if (at) { const dx = at[0] - r.x, dz = at[1] - r.z, d = hyp(dx, dz) || 1; p.mx = dx / d; p.mz = dz / d; }
    else this.over += Dt;
    this.queue = this.queue.filter(([t, a]) => {
      if (t > r.t) return true;
      if (a === 'j' || a === 'k') { p.jump = true; this.hold = true; }
      if (a === 'h') this.hold = false;
      if (a === 's') p.slide = true;
      if (a === 'r') this.roll = 1.4;
      if ('fbd'.includes(a)) { p.flip = true; p.kind = { f: 'Front flip', b: 'Back flip', d: 'Side flip' }[a]; }
      return false;
    });
    this.roll -= Dt;
    if (this.roll > 0 && r.mode === 'air' && r.vy < 0 && r.y - r.floor(r.x, r.z, r.y) < 1) p.slide = true;
    p.hold = this.hold;
    return p;
  }
  get done() { return this.i >= this.way.length && this.over > 0.7; }
}
function shoot(line, who = 1) { // a whole tape at once
  const r = new Runner(), d = new Driver(line), tape = new Tape(who);
  while (!(d.done && r.mode === 'run') && tape.length < Rules.TapeLength + 2) { r.events.length = 0; r.step(d.pad(r)); tape.add(r); }
  tape.name = line.name;
  return tape;
}

// The computer copying your tape: it plays your frames, a little late and a little off, and falls where it gets one wrong.
const Trouble = { 'Slide': 0.5, 'Vault': 0.6, 'Climb': 0.7, 'Roll': 0.8, 'Gap': 0.9, 'Rail': 1.1, 'Wall run': 1, 'Front flip': 1, 'Back flip': 1.2, 'Side flip': 1.3, 'Wall kick': 1.3, 'Wall flip': 1.5 };
class Mimic {
  constructor(tape, wear, rnd = Math.random) {
    this.tape = tape; this.copy = new Copy(tape); this.rnd = rnd; this.t = 0; this.clock = -0.35; this.fall = null; this.off = [rnd() * 9, rnd() * 9];
    const miss = [0.13, 0.22, 0.32][wear];
    this.plan = tape.moves.map(m => { const q = rnd(); return q < miss * Trouble[m.kind] ? 'Missed' : q < miss * 2 ? 'Sloppy' : q < miss * 2 + 0.33 ? 'Good' : 'Perfect'; });
    this.cut = false; this.now = this.show(0);
  }
  show(t) {
    const f = { ...this.tape.at(Math.max(0, t)) }, loose = f.mode === 'run' || f.mode === 'slide' ? 1 : 0;
    this.sway = (this.sway || 0) + (loose - (this.sway || 0)) * 0.08;
    f.x += Math.sin(this.t * 0.9 + this.off[0]) * 0.35 * this.sway; f.z += Math.sin(this.t * 0.7 + this.off[1]) * 0.35 * this.sway;
    if (t < 0) { f.mode = 'run'; f.speed = 0; }
    return f;
  }
  step() {
    this.t += Dt; this.cut = false;
    const c = this.copy; c.t = this.t; c.steps++; c.line += 0.85;
    if (this.fall) {
      const f = this.fall; f.mt += Dt; f.vy -= Rules.Gravity * Dt; f.y = Math.max(f.floor, f.y + f.vy * Dt); f.x += f.vx * Dt; f.z += f.vz * Dt; f.vx *= 0.94; f.vz *= 0.94;
      if (f.mt > 1.1) { const j = this.tape.after(f.i); for (let i = f.i + 1; i < j.next; i++) c.give(i, 'Missed'); this.clock = j.t; this.fall = null; this.cut = true; }
      else { this.now = f; return; }
    }
    this.clock += Dt;
    const n = c.next, m = this.tape.moves[n];
    if (m && this.clock >= m.t) {
      c.give(n, this.plan[n]);
      if (this.plan[n] === 'Missed') {
        const s = this.show(this.clock), r = new Runner();
        this.fall = { ...s, mode: 'bail', mt: 0, flip: -1, vy: Math.min(s.vy || 0, 1), vx: s.vx * 0.4, vz: s.vz * 0.4, floor: r.floor(s.x, s.z, s.y + 0.2), i: n };
        this.now = this.fall; return;
      }
    }
    this.now = this.show(this.clock);
  }
  get done() { return !this.fall && this.clock > this.tape.length + 0.3; }
}

return { Dt, Rules, Yard, Rails, Start, Runner, Tape, Copy, Lines, Driver, shoot, Mimic, Points, clamp, turn };
})();
if (typeof module !== 'undefined') module.exports = Sim;
