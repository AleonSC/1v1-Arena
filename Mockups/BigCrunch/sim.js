// The rules. Every little ball is real: it orbits, flies, and only goes away inside a black hole.
(function (out) {
const N = 36000, EACH = 14000, STRAYS = 5, STRAY = 1600;
const ORBIT = 0, FLY = 1, HELD = 2, GONE = 3;
const W = 44, H = 25, FULL = 100, STEP = 1 / 60;
const POWERS = [
  { id: 'halo', key: 'Q', name: 'Halo', good: true, secs: 3.5, cd: 16, what: 'Thrown planets bounce off you' },
  { id: 'swift', key: 'E', name: 'Swift hands', good: true, secs: 6, cd: 15, what: 'Grab twice as fast, throw harder' },
  { id: 'white', key: 'R', name: 'White hole', good: true, secs: .8, cd: 22, what: 'Your hole spits planets out and shrinks' },
  { id: 'famine', key: 'F', name: 'Famine', good: false, secs: 5, cd: 20, what: 'Their hole eats their planets faster' },
  { id: 'lead', key: 'C', name: 'Dead weight', good: false, secs: 4, cd: 18, what: 'Their galaxy can hardly move' },
  { id: 'quake', key: 'V', name: 'Quake', good: false, secs: .8, cd: 20, what: 'Shakes planets loose from them' },
];
const TAU = 6.2831853, SIN = new Float32Array(1024).map((_, i) => Math.sin(i / 1024 * TAU));
const grip = g => (g.m + 14) * (g.god ? 3 : 1); // how hard a galaxy holds on to its planets
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;

class Sim {
  constructor(seed) {
    this.s = (seed || 1) >>> 0;
    this.pos = new Float32Array(N * 3); this.vel = new Float32Array(N * 3);
    this.rr = new Float32Array(N); this.hh = new Float32Array(N);
    this.size = new Float32Array(N); this.own = new Int8Array(N); this.mode = new Uint8Array(N);
    this.by = new Int8Array(N).fill(-1); this.age = new Float32Array(N); this.fall = new Uint8Array(N);
    this.tick = 0; this.t = 0; this.over = null; this.events = [];
    this.G = [];
    this.add(-23, 5, EACH, 20, true); this.add(23, -5, EACH, 20, true);
    const at = [[-3, -17], [4, 17], [-37, -17], [37, 17], [0, 0]];
    for (let i = 0; i < STRAYS; i++) this.add(at[i][0], at[i][1], STRAY, 7, false);
    let i = 0;
    this.G.forEach((g, k) => { for (let j = 0; j < g.n; j++, i++) this.birth(i, k); });
  }
  rnd() { let t = this.s += 0x6D2B79F5; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return ((t ^ t >>> 14) >>> 0) / 4294967296; }
  add(x, z, n, m, god) {
    const id = this.G.length;
    this.G.push({ id, x, z, vx: 0, vz: 0, m, n, god, R: 1, out: 8, scale: 1, spin: id % 2 ? -1 : 1, alive: true, quota: 0, held: 0, wind: 0, pulse: 0,
      in: { mx: 0, mz: 0, ax: id ? 0 : 1, az: 0, hold: false, cast: -1 }, cd: POWERS.map((p, i) => god ? 3 + i * 1.5 : 0), on: POWERS.map(() => 0), cast: 0, threw: 0, aimx: id ? -1 : 1, aimz: 0, stole: 0, fed: 0, driftA: id * 1.7 });
  }
  birth(i, k) {
    const g = this.G[k], r = Math.pow(this.rnd(), .72) * 10, a = this.rnd() * 6.283;
    this.own[i] = k; this.mode[i] = ORBIT; this.rr[i] = r;
    this.hh[i] = (this.rnd() + this.rnd() + this.rnd() - 1.5) * (1.5 * Math.exp(-r / 4) + .5);
    const u = this.rnd(); this.size[i] = .075 + .09 * u * u + (this.rnd() < .02 ? .16 + .16 * this.rnd() : 0);
    this.shape(g);
    const d = g.R + .7 + r * g.scale;
    this.pos[i * 3] = g.x + Math.cos(a) * d; this.pos[i * 3 + 1] = this.hh[i]; this.pos[i * 3 + 2] = g.z + Math.sin(a) * d;
  }
  shape(g) { g.scale = Math.max(.16, Math.sqrt(g.n / EACH)); g.R = .8 + g.m * .021; g.out = g.R + .7 + 10 * g.scale; }
  say(e) { this.events.push(e); }
  eat(i, g, hot) {
    this.mode[i] = GONE; this.pos[i * 3 + 1] = -999;
    if (this.crunch) return;
    g.m += this.size[i] * .061 * (hot ? 1.8 : 1); g.pulse = Math.min(1, g.pulse + (hot ? .02 : .003));
    if (hot) g.fed++;
  }
  cast(g, k) {
    if (g.cd[k] > 0 || !g.alive || this.over) return false;
    const p = POWERS[k], foe = this.G[1 - g.id];
    g.cd[k] = p.cd; g.cast = 1;
    (p.good ? g : foe).on[k] = p.secs;
    if (p.id === 'white') {
      const d = Math.min(16, g.m - 4); g.m -= Math.max(0, d); let made = 0;
      for (let i = 0; i < N && made < 700; i++) if (this.mode[i] === GONE) {
        const a = this.rnd() * 6.283, v = 13 + 9 * this.rnd(); made++;
        this.mode[i] = FLY; this.by[i] = g.id; this.own[i] = g.id; this.age[i] = 0; this.fall[i] = 0;
        this.pos[i * 3] = g.x + Math.cos(a) * g.R * 1.4; this.pos[i * 3 + 1] = 0; this.pos[i * 3 + 2] = g.z + Math.sin(a) * g.R * 1.4;
        this.vel[i * 3] = Math.cos(a) * v; this.vel[i * 3 + 1] = 5 * this.rnd(); this.vel[i * 3 + 2] = Math.sin(a) * v;
      }
    }
    if (p.id === 'quake') for (let i = 0; i < N; i++) if (this.own[i] === foe.id && this.mode[i] === ORBIT && this.rnd() < .13) {
      const x = this.pos[i * 3] - foe.x, z = this.pos[i * 3 + 2] - foe.z, r = Math.hypot(x, z) + .01, v = 9 + 8 * this.rnd();
      this.mode[i] = FLY; this.by[i] = -1; this.age[i] = 0;
      this.vel[i * 3] += x / r * v; this.vel[i * 3 + 1] = 3 * this.rnd(); this.vel[i * 3 + 2] += z / r * v;
    }
    this.say({ t: 'cast', who: g.id, k });
    return true;
  }
  move(g, dt) {
    if (!g.alive) return;
    let ax = 0, az = 0, top = 5, acc = 6;
    if (g.god && !this.over) {
      const l = Math.hypot(g.in.mx, g.in.mz), q = l > 1 ? 1 / l : 1, lead = g.on[4] > 0 ? .28 : 1;
      top = (14 - g.m * .045) * lead; acc = 34 * lead; ax = g.in.mx * q; az = g.in.mz * q;
    } else if (!g.god) { g.driftA += dt * .13; ax = Math.cos(g.driftA) * .32; az = Math.sin(g.driftA * 1.3) * .32; }
    g.gx = ax; g.gz = az;
    const f = 1 - Math.exp(-dt * acc / top);
    g.vx += (ax * top - g.vx) * f; g.vz += (az * top - g.vz) * f;
    for (const o of this.G) if (o !== g && o.alive) { // the holes keep a distance unless you force it
      const x = g.x - o.x, z = g.z - o.z, d = Math.hypot(x, z) + .01, near = g.R + o.R + (g.god && o.god ? 5 : 2.5);
      if (d < near) { const p = (near - d) * (g.god ? 9 : 14) * dt / d * 4; g.vx += x * p; g.vz += z * p; }
      if (!this.crunch && g.god && !o.god && d < g.R + o.R + .2) this.merge(g, o);
    }
    g.x += g.vx * dt; g.z += g.vz * dt;
    const bx = W - 6, bz = H - 4;
    if (Math.abs(g.x) > bx) { g.x = Math.sign(g.x) * bx; g.vx *= -.3; }
    if (Math.abs(g.z) > bz) { g.z = Math.sign(g.z) * bz; g.vz *= -.3; }
  }
  merge(g, o) {
    o.alive = false; g.m += o.m; g.pulse = 1; this.say({ t: 'merge', who: g.id, x: o.x, z: o.z });
    for (let i = 0; i < N; i++) if (this.own[i] === o.id && this.mode[i] === ORBIT) { this.own[i] = g.id; this.rr[i] = 10; }
  }
  wind(g, dt) {
    const l = Math.hypot(g.in.ax, g.in.az); if (l > .01) { g.aimx = g.in.ax / l; g.aimz = g.in.az / l; }
    const swift = g.on[1] > 0;
    if (g.in.hold && g.alive && !this.over) {
      g.wind = Math.min(1, g.wind + dt * (swift ? 1.7 : .85));
      const want = Math.min(120 + 1100 * g.wind, g.n * .16 + 10);
      for (let c = 0; c < 1400 && g.held < want; c++) {
        const i = this.rnd() * N | 0;
        if (this.own[i] !== g.id || this.mode[i] !== ORBIT) continue;
        const x = this.pos[i * 3] - g.x, z = this.pos[i * 3 + 2] - g.z;
        if (x * g.aimx + z * g.aimz < 0 && this.rnd() < .7) continue;
        this.mode[i] = HELD; this.age[i] = 0; g.held++;
      }
    } else if (g.wind > 0) {
      const v = (30 + 14 * g.wind) * (swift ? 1.35 : 1); let n = 0;
      for (let i = 0; i < N; i++) if (this.mode[i] === HELD && this.own[i] === g.id) {
        const a = (this.rnd() - .5) * .13, c = Math.cos(a), s = Math.sin(a), q = v * (.86 + .22 * this.rnd()); n++;
        this.mode[i] = FLY; this.by[i] = g.id; this.age[i] = 0;
        this.vel[i * 3] = (g.aimx * c - g.aimz * s) * q; this.vel[i * 3 + 1] = (this.rnd() - .4) * 1.4; this.vel[i * 3 + 2] = (g.aimx * s + g.aimz * c) * q;
      }
      g.held = 0; g.wind = 0; g.threw = 1; this.say({ t: 'throw', who: g.id, n });
    }
  }
  step() {
    const dt = STEP, G = this.G, { pos, vel, rr, hh, own, mode, by, age, fall } = this;
    this.tick++; this.t += dt;
    for (const g of G) {
      if (g.god) {
        for (let k = 0; k < 6; k++) { g.cd[k] = Math.max(0, g.cd[k] - dt); g.on[k] = Math.max(0, g.on[k] - dt); }
        if (g.in.cast >= 0) { this.cast(g, g.in.cast); g.in.cast = -1; }
        g.cast = Math.max(0, g.cast - dt * 1.3); g.threw = Math.max(0, g.threw - dt * 2.2);
        this.wind(g, dt);
      }
      this.move(g, dt); g.pulse *= .96; g.n = 0;
      if (!this.crunch && g.alive) g.m = Math.max(3, g.m - (g.god ? .3 + g.m * .006 : .05) * dt);
    }
    for (let i = 0; i < N; i++) if (mode[i] === ORBIT || mode[i] === HELD) G[own[i]].n++;
    for (const g of G) {
      if (!this.crunch) this.shape(g);
      if (!g.alive || this.over) continue;
      g.quota += g.n * (.0022 + g.m * .00006 + (g.on[3] > 0 ? .02 : 0)) * dt * (g.god ? 1 : .35);
      for (let c = 0; c < 400 && g.quota >= 1; c++) { const i = this.rnd() * N | 0; if (own[i] === g.id && mode[i] === ORBIT && !fall[i] && rr[i] < 1 + 9 * this.rnd()) { fall[i] = 1; g.quota--; } }
    }
    const k4 = 1 - Math.exp(-dt * 4), kf = 1 - Math.exp(-dt * 9), nG = G.length, cr = this.crunch, grips = G.map(g => grip(g) * (g.on[4] > 0 ? .7 : 1));
    for (let i = 0; i < N; i++) {
      const m = mode[i]; if (m === GONE) continue;
      const a = i * 3, b = a + 1, c = a + 2; let x = pos[a], z = pos[c];
      if (m === ORBIT) {
        let g = G[own[i]], dx = x - g.x, dz = z - g.z, r = Math.sqrt(dx * dx + dz * dz) + 1e-4;
        if (r < g.R * .92) { this.eat(i, g, false); continue; }
        if (((i + this.tick) & 3) === 0) { // whoever pulls harder keeps it
          const mine = g.alive ? grips[own[i]] / (r * r) : 0;
          for (let o = 0; o < nG; o++) if (o !== own[i] && G[o].alive) {
            const h = G[o], ex = x - h.x, ez = z - h.z, d2 = ex * ex + ez * ez;
            if (grips[o] / d2 > mine * 1.12 && d2 < (h.out + 1.5) * (h.out + 1.5)) {
              if (h.god) h.stole++;
              own[i] = o; fall[i] = 0; const d = Math.sqrt(d2);
              rr[i] = Math.min(10.5, Math.max(0, (d - h.R - .7) / h.scale)); g = h; dx = ex; dz = ez; r = d + 1e-4; break;
            }
          }
        }
        if (fall[i]) rr[i] -= dt * 2.4; else if (rr[i] > 10) rr[i] -= dt * .5;
        const want = g.R + .7 + rr[i] * g.scale, ux = dx / r, uz = dz / r;
        const q = ((r / (g.scale + .15) * .55 - this.t * .7) * 162.97466 | 0) & 1023; // two arms, bunched up by going slower in them
        const arm = (ux * ux - uz * uz) * SIN[(q + 256) & 1023] - 2 * ux * uz * g.spin * SIN[q];
        const v = g.spin * 13.5 / Math.sqrt(r + 1.6) * (1 - .42 * arm) * (g.on[1] > 0 ? 1.7 : 1);
        const p = (want - r) * 2.4, k = r > want + 3 ? k4 * .5 : k4;
        vel[a] += (g.vx - uz * v + ux * p - vel[a]) * k; vel[c] += (g.vz + ux * v + uz * p - vel[c]) * k;
        vel[b] += ((hh[i] * (.4 + .6 * g.scale) - pos[b]) * 14 - vel[b] * 5) * dt;
      } else if (m === HELD) {
        const g = G[own[i]]; age[i] += dt;
        const w = i * 2.399 + this.t * (5 + (i % 7)), q = .5 + 1.5 * ((i * .618) % 1) * (.6 + g.wind), h = g.out + 2.4;
        const tx = g.x + g.aimx * h + Math.cos(w) * q * (1 - .3 * Math.abs(g.aimx)), ty = 1.5 + Math.sin(w * .7 + i) * q * .8, tz = g.z + g.aimz * h + Math.sin(w) * q;
        vel[a] += ((tx - x) * 7 + g.vx - vel[a]) * kf; vel[b] += ((ty - pos[b]) * 7 - vel[b]) * kf; vel[c] += ((tz - z) * 7 + g.vz - vel[c]) * kf;
      } else {
        age[i] += dt; let done = false;
        for (let o = 0; o < nG; o++) {
          const g = G[o]; if (!g.alive) continue;
          const dx = x - g.x, dz = z - g.z, d2 = dx * dx + dz * dz, d = Math.sqrt(d2) + 1e-4, mine = by[i] === o;
          if (mine && age[i] < .5) continue;
          if (d < (mine ? g.R : g.R * 1.45 + .35)) { this.eat(i, g, !mine); done = true; break; }
          const f = 13 * (g.m + 12) / (d2 + 6) * dt / d; vel[a] -= dx * f; vel[c] -= dz * f;
          if (d < g.out + 1.2) {
            if (g.on[0] > 0 && !mine) {
              const rv = (vel[a] * dx + vel[c] * dz) / d;
              if (rv < 0) { vel[a] -= 1.9 * rv * dx / d; vel[c] -= 1.9 * rv * dz / d; by[i] = o; age[i] = 0; g.block = 1; }
              continue;
            }
            const s = 1 - dt * 1.15; vel[a] *= s; vel[c] *= s;
            const rx = vel[a] - g.vx, rz = vel[c] - g.vz;
            if (rx * rx + rz * rz < 130 || age[i] > 5) { mode[i] = ORBIT; own[i] = o; fall[i] = 0; rr[i] = Math.min(10.5, Math.max(0, (d - g.R - .7) / g.scale)); done = true; if (g.god && !mine) g.stole++; break; }
          }
        }
        if (mode[i] === GONE) continue;
        if (!done) {
          if (Math.abs(x) > W + 2) vel[a] -= Math.sign(x) * 60 * dt; if (Math.abs(z) > H + 3) vel[c] -= Math.sign(z) * 60 * dt;
          const s = 1 - dt * (age[i] > 1.6 ? .7 : .05); vel[a] *= s; vel[c] *= s;
          vel[b] += (-pos[b] * 5 - vel[b] * 1.5) * dt;
        }
      }
      if (cr) { const dx = cr.x - x, dz = cr.z - z, d = Math.sqrt(dx * dx + dz * dz) + .1; if (d < cr.R) { mode[i] = GONE; pos[b] = -999; continue; } const f = cr.pull * dt / d; vel[a] += (dx - dz * .5) * f; vel[c] += (dz + dx * .5) * f; }
      pos[a] = x + vel[a] * dt; pos[b] += vel[b] * dt; pos[c] = z + vel[c] * dt;
    }
    this.judge(dt);
  }
  judge(dt) {
    const G = this.G;
    if (!this.over) for (const g of [G[0], G[1]]) {
      if (g.m >= FULL) { this.over = { loser: g.id, how: 'crunch', t: 0 }; this.crunch = Object.assign(g, { pull: 0 }); }
      else if (g.n < 100) this.over = { loser: g.id, how: 'rogue', t: 0 };
      if (this.over) { this.say({ t: 'over', ...this.over }); break; }
    }
    if (!this.over) return;
    this.over.t += dt;
    const g = this.crunch; if (!g) return;
    const t = this.over.t; g.pull = 30 + t * 60; g.R += dt * (1.2 + t * t * 1.6); g.pulse = 1; g.vx *= .95; g.vz *= .95;
    for (const o of G) if (o !== g && o.alive) { // the chain: hole after hole goes in
      const dx = g.x - o.x, dz = g.z - o.z, d = Math.hypot(dx, dz) + .01, v = (o.god ? 3 : 9) * t * dt / d;
      o.x += dx * v; o.z += dz * v;
      if (d < g.R + o.R) { o.alive = false; g.R += 1.5; this.say({ t: 'merge', who: g.id, x: o.x, z: o.z }); }
    }
  }
}

// A simple opponent: collects at the edges, throws with some lead, steps out of the way.
class Bot {
  constructor(id, skill) { this.id = id; this.skill = skill == null ? .7 : skill; this.t = 0; this.hold = 0; this.wait = 1.5; this.goal = null; this.side = 1; }
  think(sim, dt) {
    const g = sim.G[this.id], f = sim.G[1 - this.id], I = g.in; this.t -= dt; this.wait -= dt;
    const dx = f.x - g.x, dz = f.z - g.z, d = Math.hypot(dx, dz) + .01;
    if (this.t <= 0) {
      this.t = .5 + sim.rnd() * .7; this.side = sim.rnd() < .5 ? -1 : 1;
      const heavy = g.m > 62, s = sim.G.slice(2).filter(o => o.alive && o.n > 200).sort((a, b) => Math.hypot(a.x - g.x, a.z - g.z) - Math.hypot(b.x - g.x, b.z - g.z))[0];
      if (s && !heavy && g.n < 17000) this.goal = { o: s, r: s.out + g.out * .55 };
      else this.goal = { o: f, r: heavy ? 30 : (g.n < f.n * .8 && f.m < g.m ? f.out + g.out * .8 : 25) };
    }
    const o = this.goal.o, ex = o.x - g.x, ez = o.z - g.z, e = Math.hypot(ex, ez) + .01, q = clamp((e - this.goal.r) / 5, -1, 1);
    let mx = ex / e * q - ez / e * this.side * .55, mz = ez / e * q + ex / e * this.side * .55;
    let cx = 0, cz = 0, n = 0;
    for (let i = (sim.tick % 6); i < N; i += 6) if (sim.mode[i] === FLY && sim.by[i] === f.id && sim.age[i] < 1.5) { cx += sim.pos[i * 3]; cz += sim.pos[i * 3 + 2]; n++; }
    if (n > 12) {
      cx = g.x - cx / n; cz = g.z - cz / n; const l = Math.hypot(cx, cz) + .01, s = cx * -dz + cz * dx > 0 ? 1 : -1;
      if (l < 26) { mx = mx * (1 - this.skill) + -dz / d * s * this.skill * 1.3; mz = mz * (1 - this.skill) + dx / d * s * this.skill * 1.3; if (n > 60 && l < 17 && sim.rnd() < .04 * this.skill) I.cast = 0; }
    }
    if (d < 17) { mx -= dx / d * .8; mz -= dz / d * .8; }
    I.mx = mx; I.mz = mz;
    const fly = d / 38, err = Math.sin(sim.t * 1.3 + this.id * 2) * (1 - this.skill) * 7;
    I.ax = dx + f.vx * fly * .8 - dz / d * err; I.az = dz + f.vz * fly * .8 + dx / d * err;
    if (I.hold) { this.hold -= dt; if (this.hold <= 0) { I.hold = false; this.wait = 1.4 + sim.rnd() * 2.2; } }
    else if (this.wait <= 0 && g.n > 1300 && d < 44) { I.hold = true; this.hold = .5 + sim.rnd() * .8; }
    if (sim.rnd() < dt * .3) {
      if (g.m > 55) I.cast = 2; else { const k = [1, 3, 4, 5][sim.rnd() * 4 | 0]; if (g.cd[k] <= 0) I.cast = k; }
    }
  }
}
out.BC = { Sim, Bot, N, POWERS, ORBIT, FLY, HELD, GONE, W, H, FULL, STEP };
})(typeof module === 'undefined' ? window : module.exports);
