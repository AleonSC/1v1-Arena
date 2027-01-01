// The rules. Two bikes, first over the line. Speeds are in mph, angles in degrees round the pipe.
const TOP = 1000, SOUND = 767;
const trailLen = v => 160 + v * .32;

class Bike {
  constructor(i) { this.i = i; this.path = new Float32Array(Math.ceil(Track.L / 4) + 400).fill(NaN); this.put(0, i ? 16 : -16, 0); }
  put(s, a, v) { Object.assign(this, { s, a, v, w: 0, steer: 0, gas: 1, safe: 1.2, draft: 0, pad: 0, hurt: 0, boomed: v > SOUND, best: v, skill: 0, near: null, done: 0 }); this.path.fill(NaN); this.mark(s - trailLen(v), s); }
  mark(from, to) { for (let k = Math.max(0, Math.ceil(from / 4)); k <= to / 4; k++) this.path[k] = this.a; }
  // Where its wall of light stands at a place, or NaN where there is none.
  wall(s) { return s > this.s - 3 || s < this.s - trailLen(this.v) || s < 0 ? NaN : this.path[s / 4 | 0]; }
}

class Game {
  constructor() { this.bikes = [new Bike(0), new Bike(1)]; this.demo(); }
  demo() { this.reset(); this.auto = true; this.count = 0; this.bikes[0].put(3150, -10, 560); this.bikes[1].put(3205, 25, 560); }
  reset() { this.t = 0; this.count = 3.2; this.auto = false; this.over = 0; this.winner = -1; this.broken = new Set(); this.events = []; this.bikes.forEach((b, i) => b.put(4, i ? 16 : -16, 0)); }
  skip(v = 930) { this.count = 0; this.over = 0; this.winner = -1; this.broken.clear(); this.bikes.forEach((b, i) => b.put(8700 + i * 34, i ? 20 : -20, v)); this.auto = false; }

  // A simple driver: go where the next gate is open, over a pad if there is one on the way.
  drive(b, dt) {
    const look = 40 + b.v * Track.MPH * 1.5, g = Track.gates.find(g => g.s > b.s && !this.broken.has(g)), p = Track.pads.find(p => p.s > b.s + 6);
    let want = b.a * (Track.inTunnel(b.s) > .5 ? 1 : .985);
    const free = (a, margin) => { if (!g || g.s > b.s + look) return true; const t = this.t + (g.s - b.s) / Math.max(60, b.v * Track.MPH); return Track.blocks(g, t).every(([c, h]) => Math.abs(wrap(a - c)) > h + margin); };
    if (p && p.s < b.s + look && (!g || p.s < g.s) && Math.abs(wrap(p.a - b.a)) < 95) want = p.a;
    else if (!free(b.a, 9)) { const lim = Track.reach(g.s) - 6; for (let d = 4; d < 180; d += 4) { const k = [b.a + d, b.a - d].find(a => (lim > 170 || Math.abs(a) < lim) && free(a, 11)); if (k !== undefined) { want = k; break; } } }
    const o = this.bikes[1 - b.i], wall = o.wall(b.s);
    if (!isNaN(wall)) { const d = wrap(want - wall), now = wrap(b.a - wall); if (Math.abs(now) < 60 && (Math.abs(d) < 8 || d * now < 0)) want = wall + Math.sign(now || 1) * 9; }
    // Beside the other bike: take the line next to it, not the same one.
    if (b.i && Math.abs(o.s - b.s) < 40 && Math.abs(wrap(want - o.a)) < 24) { const e = Math.sign(wrap(b.a - o.a) || 1), k = [o.a + e * 26, o.a - e * 26].find(a => (Track.reach(b.s) > 170 || Math.abs(a) < Track.reach(b.s) - 8) && free(a, 9)); if (k !== undefined) want = k; }
    b.steer += (clamp(wrap(want - b.a) / 16, -1, 1) - b.steer) * Math.min(1, dt * 12);
    b.gas = 1;
  }

  step(dt, input) {
    if (this.count > 0) { const was = Math.ceil(this.count); this.count -= dt; if (Math.ceil(this.count) !== was) this.events.push({ kind: 'count', n: Math.ceil(this.count) }); return; }
    this.t += dt; if (this.over) this.over += dt;
    for (const b of this.bikes) {
      const o = this.bikes[1 - b.i], me = b.i === 0 && !this.auto && !this.over;
      if (me) { b.steer += (input.steer - b.steer) * Math.min(1, dt * 14); b.gas = input.gas; } else this.drive(b, dt);
      // Speed: strong off the line, slower and slower to a thousand. The rival eases off or presses on to stay close.
      const tie = b.i ? clamp((o.s - b.s) / 260, -.75, .8) : 0;
      const pull = (b.v < 300 ? 62 : b.v < 650 ? 34 : 17) * (1 + tie);
      b.v += (b.gas > 0 ? pull * b.gas : -26) * dt; if (b.gas < 0) b.v += b.gas * 150 * dt;
      if (b.draft) b.v += 32 * dt;
      b.v = clamp(b.v, 0, b.i ? (o.s > b.s + 90 ? TOP : Math.max(300, Math.min(TOP, (o.v + 25) * (1 - clamp((b.s - o.s - 70) / 900, 0, .25))))) : TOP);
      if (this.over && b.done) b.v = Math.max(240, b.v - 260 * dt);
      const s0 = b.s, a0 = b.a; b.s += b.v * Track.MPH * dt * (b.i ? 1 + clamp((o.s - b.s - 60) / 1200, 0, .16) : 1);   // a rival far behind may cheat a little
      // Steering, the pull of the ground (only where the pipe is open) and being thrown out in bends.
      const grip = clamp(b.v / 160, .15, 1), open = 1 - Track.inTunnel(b.s);
      b.w += (b.steer * (120 + b.v * .07) * grip - b.w) * Math.min(1, dt * 9);
      b.a += b.w * dt - Math.sin(b.a * D2R) * 26 * open * dt - Track.bend(b.s) * b.v * Track.MPH * .42 * Math.cos(b.a * D2R) * 57 * dt * .6;
      const lim = Track.reach(b.s) - 4;
      if (lim < 175 && Math.abs(b.a) > lim) { b.a = Math.sign(b.a) * lim; b.w *= .5; b.v -= 24 * dt; b.lip = 1; } else b.lip = 0;
      if (Math.abs(b.a) > 180) { const d = b.a > 0 ? -360 : 360; b.a += d; b.wrapped = (b.wrapped || 0) + d; }
      b.mark(s0, b.s);
      b.safe -= dt; b.pad -= dt; b.hurt -= dt;

      for (const p of Track.pads) if (p.s > s0 - 6 && p.s - 6 <= b.s && b.pad <= 0 && Math.abs(wrap(b.a - p.a)) < 14) { b.v = Math.min(TOP, b.v + 32); b.pad = .7; this.events.push({ kind: 'pad', b }); }
      for (const g of Track.gates) if (g.s > s0 && g.s <= b.s && !this.broken.has(g) && Track.blocks(g, this.t).some(([c, h]) => Math.abs(wrap(b.a - c)) < h + 2)) {
        this.broken.add(g); if (b.safe <= 0) { b.v *= .58; b.safe = 1; b.hurt = .6; } this.events.push({ kind: 'smash', b, g });
      }
      // The other one's wall of light: ride close along it and it pulls you, touch it and it costs you.
      const wall = o.wall(b.s), d = isNaN(wall) ? null : wrap(b.a - wall);
      b.draft = 0;
      if (d !== null && b.safe <= 0) {
        if (Math.abs(d) < 2 || (b.near !== null && b.near * d < 0 && Math.abs(d - b.near) < 60)) { b.v *= .9; b.safe = 1.6; b.hurt = .5; this.events.push({ kind: 'wall', b }); }
        else if (Math.abs(d) < 15) b.draft = 1;
      }
      b.near = d;
      if (b.v < SOUND - 90) b.boomed = false;
      if (!b.boomed && b.v >= SOUND) { b.boomed = true; this.events.push({ kind: 'boom', b }); }
      if (b.v >= TOP && b.best < TOP) this.events.push({ kind: 'top', b });
      b.best = b.v < TOP - 60 ? Math.min(b.best, b.v) : Math.max(b.best, b.v);
      if (!b.done && b.s >= Track.L) { b.done = 1; if (this.winner < 0) { this.winner = b.i; this.over = .01; this.events.push({ kind: 'win', b }); } }
      b.s = Math.min(b.s, Track.L + 700);
    }
    // Shoulder to shoulder: two bikes push each other aside.
    const [A, B] = this.bikes, side = wrap(A.a - B.a); if (Math.abs(A.s - B.s) < 8 && Math.abs(side) < 13) { const e = (side < 0 ? -1 : 1) * (13 - Math.abs(side)); A.a += e * dt * 9; B.a -= e * dt * 9; A.w += e * dt * 40; B.w -= e * dt * 40; }
    if (this.over > 5 && this.auto) this.demo();
  }
}
