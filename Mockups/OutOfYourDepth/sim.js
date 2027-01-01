// The rules of Out of Your Depth, with no drawing: two submarines, one chest, a fish that listens, and everything that makes a noise.
// Metres, y up, the surface is y = 0. Angles: yaw 0 looks along +z, pitch up is positive.
(function (root) {
const Rules = {
  Seconds: 240, Deep: 70, Size: 62, Radius: 1.5,
  Lever: ['astern', 'stop', 'slow', 'half', 'full'], Speed: [-2.2, 0, 2.4, 4.8, 7.4], Engine: [14, 0, 9, 24, 42], // how far off each can be heard
  Turn: 1.25, Tilt: 1.0, Heavy: .55,                       // Heavy: how fast you go with the chest
  Clank: 34, ClankEvery: 2.3, Reach: 3.8, Surface: 2.6, Sink: 3.4,
  Ping: { speed: 48, far: 80, every: 3, loud: 95 }, Body: 32, // Body: how near the fish has to be to show as more than its bait
  Torpedoes: 3, Torpedo: { speed: 17, life: 2.7, hit: 2.1, loud: 46, boom: 80, every: 1.2 }, Stun: 3.2, Crates: 5,
  Ducks: 3, Duck: { speed: 3.4, life: 15, loud: 58, every: .62, wait: 1.5 }, Hiccups: 14,
  Light: 34, Lives: 2,                                     // how far off it can see your light; how many bites it takes
  Fish: { size: 1.3, drift: 2.6, hunt: 5.5, lunge: 14.5, lungeTime: 1.4, sense: 14, glare: 20, near: 5, bite: 4.8, rest: 6, listen: 4.2, faster: .3, mouth: 8, bait: 16.6, baitUp: 1.3, turn: .8, waking: 3.4, bored: 15 }, Eaten: 4.6,
};
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, wrap = a => { a = (a + Math.PI) % (2 * Math.PI); return a < 0 ? a + Math.PI : a - Math.PI; }, toward = (a, b, d) => Math.abs(b - a) <= d ? b : a + Math.sign(b - a) * d;
const ahead = (a, p = 0) => ({ x: Math.sin(a) * Math.cos(p), y: Math.sin(p), z: Math.cos(a) * Math.cos(p) }), apart = (a, b) => Math.hypot(a.x - b.x, a.y - b.y, a.z - b.z), yawTo = (a, b) => Math.atan2(b.x - a.x, b.z - a.z), tiltTo = (a, b) => Math.atan2(b.y - a.y, Math.hypot(b.x - a.x, b.z - a.z));
function dice(seed) { let s = seed * 2654435761 >>> 0 || 1; return () => { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }

/** The bottom: the same on both sides, with walls of rock round it and spires to hide behind. */
class Sea {
  constructor(seed) {
    const r = dice(seed + 77); this.w = Array.from({ length: 5 }, (_, i) => ({ a: r() * 6.28, b: r() * 6.28, f: .045 * 1.75 ** i, k: 3.2 * .56 ** i })); this.spires = []; this.wrecks = [];
    for (let tries = 0; this.spires.length < 22 && tries < 500; tries++) { const x = 9 + r() * 42, z = (r() - .5) * 104, q = 2.6 + r() * 3.6; if (Math.hypot(x, z) > Rules.Size - 8 || Math.hypot(x - 46, z) < 13 || this.spires.some(s => Math.hypot(s.x - x, s.z - z) < s.r + q + 8)) continue; const tall = 12 + r() * 26, n = Math.floor(r() * 99); for (const k of [1, -1]) this.spires.push({ x: x * k, z: z * k, r: q, top: this.ground(x * k, z * k) + tall, n }); }
    for (let tries = 0; this.wrecks.length < 4 && tries < 300; tries++) { const x = 12 + r() * 34, z = (r() - .5) * 88; if (Math.hypot(x, z) > Rules.Size - 12 || this.spires.some(s => Math.hypot(s.x - x, s.z - z) < s.r + 7) || this.wrecks.some(s => Math.hypot(s.x - x, s.z - z) < 20)) continue; const a = r() * 6.28; for (const k of [1, -1]) this.wrecks.push({ x: x * k, z: z * k, a: a + (k < 0 ? Math.PI : 0) }); }
  }
  ground(x, z) { let h = 0; for (const w of this.w) { const c = Math.cos(w.a), s = Math.sin(w.a); h += w.k * Math.cos((x * c + z * s) * w.f * 2.2) * Math.cos((z * c - x * s) * w.f * 2.2 + Math.PI * 0); } const d = Math.hypot(x, z) - (Rules.Size - 7); return -Rules.Deep + h + (d > 0 ? d * d * .55 : 0); }
  wide(s, y) { return y > s.top ? 0 : s.r * (.42 + .58 * clamp((s.top - y) / (s.top + Rules.Deep), 0, 1)); }
  clear(a, b) { const d = apart(a, b), n = Math.ceil(d / 1.5); for (let i = 1; i < n; i++) { const t = i / n, x = a.x + (b.x - a.x) * t, y = a.y + (b.y - a.y) * t, z = a.z + (b.z - a.z) * t; if (y < this.ground(x, z)) return false; for (const s of this.spires) if (y < s.top && Math.hypot(x - s.x, z - s.z) < this.wide(s, y)) return false; } return true; }
  /** Pushes something round out of the rock. */
  out(o, r) { let hit = 0; for (const s of this.spires) { const w = this.wide(s, o.y - r * .5); if (!w) continue; const d = Math.hypot(o.x - s.x, o.z - s.z), q = w + r; if (d < q && d > 1e-6) { hit = Math.max(hit, q - d); o.x = s.x + (o.x - s.x) / d * q; o.z = s.z + (o.z - s.z) / d * q; } } const d = Math.hypot(o.x, o.z), R = Rules.Size - r; if (d > R) { o.x *= R / d; o.z *= R / d; } const g = this.ground(o.x, o.z) + r; if (o.y < g) { hit = Math.max(hit, g - o.y); o.y = g; } return hit; }
}

class Game {
  constructor(seed = 1) {
    this.seed = seed; this.r = dice(seed); this.sea = new Sea(seed); this.t = 0; this.over = null; this.events = []; this.noises = []; this.ids = 0; this.pings = []; this.torpedoes = []; this.ducks = []; this.bubbles = [];
    this.subs = [-1, 1].map((k, i) => ({ i, x: -46 * k * -1, y: 0, z: 0, yaw: k < 0 ? Math.PI / 2 : -Math.PI / 2, pitch: -.12, v: 0, notch: 1, torpedoes: Rules.Torpedoes, ducks: Rules.Ducks, chest: false, light: true, stun: 0, eaten: 0, pingIn: 0, fireIn: 0, duckIn: 0, clank: 0, hum: 0, echoes: [], hits: 0, bites: 0, letGo: -9, px: 0, py: 0, pz: 0 }));
    this.subs.forEach((s, i) => { s.x = i ? 46 : -46; s.yaw = i ? -Math.PI / 2 : Math.PI / 2; s.y = this.sea.ground(s.x, 0) + 16; });
    let z = 0; for (let i = 0; i < 60; i++) { z = (this.r() < .5 ? -1 : 1) * (14 + this.r() * 26); const q = { x: 0, y: this.sea.ground(0, z) + 1, z }; if (!this.sea.spires.some(s => Math.abs(s.x) < s.r + 9 && Math.abs(s.z - z) < s.r + 27)) break; } this.chest = { x: 0, y: this.sea.ground(0, z) + .7, z, by: -1, down: true, last: -1 };
    this.crates = this.sea.wrecks.slice(0, Rules.Crates - Rules.Crates % 2).map(w => { const a = w.a + 1.2, x = w.x + Math.sin(a) * 5, z = w.z + Math.cos(a) * 5; return { x, z, y: this.sea.ground(x, z) + .6, here: true }; });
    const q = this.r() < .5 ? 0 : Math.PI, c = this.chest; this.fish = { yaw: q, pitch: 0, v: 0, state: 'sleep', wait: 0, wake: 0, go: null, score: 0, jaw: .12, hiccup: 0, quack: 0, groan: 3, since: 0, heard: 0, x: c.x, y: 0, z: c.z - Math.cos(q) * Rules.Fish.bait }; this.fish.y = this.sea.ground(this.fish.x, this.fish.z) + 7; // it sleeps with its nose to the chest
  }
  say(kind, o = {}) { this.events.push({ kind, t: this.t, ...o }); }
  noise(kind, at, loud, by = -1) { const n = { id: ++this.ids, kind, x: at.x, y: at.y, z: at.z, loud, by, t: this.t }; this.noises.push(n); if (this.noises.length > 90) this.noises.shift(); if (by !== 'fish') this.hear(n); return n; }
  /** Awake, the fish goes for what is loudest where it is. Asleep, it only wakes up if there's enough of it. */
  hear(n) {
    const f = this.fish, e = ahead(f.yaw), d = f.state === 'sleep' ? apart({ x: f.x + e.x * 9, y: f.y, z: f.z + e.z * 9 }, n) : apart(f, n); if (d > n.loud || f.state === 'lunge' || f.state === 'rest' || f.state === 'waking') return;
    if (f.state === 'sleep') { const was = f.wake; f.wake += n.kind === 'ping' ? (d < 34 ? 1 : .15) : n.kind === 'boom' ? 1.2 * (1 - d / n.loud) : (1 - d / n.loud) * ({ engine: .42, launch: .9, bump: 1.1, quack: .3, thud: .2, clank: .6 }[n.kind] || .2); if (was < .5 && f.wake >= .5 && f.wake < 1) this.say('stir', { by: n.by }); if (f.wake >= 1) this.rouse(n, n.by); return; }
    const s = n.loud - d; f.heard = this.t; if (f.state === 'hunt' && s < f.score * .8 && f.go && apart(f.go, n) > 8) return; if (f.state !== 'hunt') this.say('hunt', { by: n.by, what: n.kind }); f.state = 'hunt'; f.go = { x: n.x, y: n.y, z: n.z }; f.score = s; f.since = this.t; f.by = n.by;
  }
  rouse(at, by) { const f = this.fish; if (f.state !== 'sleep') return; Object.assign(f, { state: 'waking', wait: Rules.Fish.waking, wake: 0, go: { x: at.x, y: at.y, z: at.z }, by }); this.say('woke', { by }); }
  aimless() { const a = this.r() * 6.28, d = this.r() * 38, x = Math.sin(a) * d, z = Math.cos(a) * d; this.fish.go = { x, z, y: this.sea.ground(x, z) + 12 + this.r() * 22 }; }
  bait() { const f = this.fish, a = ahead(f.yaw, f.pitch); return { x: f.x + a.x * Rules.Fish.bait, y: f.y + a.y * Rules.Fish.bait + Rules.Fish.baitUp, z: f.z + a.z * Rules.Fish.bait }; }
  drop(s, why) { if (!s.chest) return; s.chest = false; s.letGo = this.t; Object.assign(this.chest, { by: -1, down: false, last: s.i, x: s.x, y: s.y - 1.6, z: s.z }); this.say('dropped', { by: s.i, why }); }

  step(dt, want) {
    if (this.over) return; this.t += dt; const R = Rules, sea = this.sea;
    for (const s of this.subs) {
      const w = want[s.i] || {}; s.px = s.x; s.py = s.y; s.pz = s.z; s.pingIn -= dt; s.fireIn -= dt; s.duckIn -= dt;
      if (s.eaten > 0) { s.eaten -= dt; if (s.eaten <= 0) this.spat(s); continue; }
      const out = s.stun > 0; if (out) { s.stun -= dt; if (s.stun <= 0) this.say('back', { by: s.i }); }
      if (w.light) { s.light = !s.light; this.say('light', { by: s.i }); } if (!out) { if (w.notch !== undefined) s.notch = clamp(Math.round(w.notch), 0, 4); if (w.yaw !== undefined) s.yaw += clamp(wrap(w.yaw - s.yaw) * 5, -R.Turn, R.Turn) * dt; if (w.pitch !== undefined) s.pitch += clamp((clamp(w.pitch, -1, 1) - s.pitch) * 5, -R.Tilt, R.Tilt) * dt; }
      const top = out ? 0 : R.Speed[s.notch] * (s.chest ? R.Heavy : 1); s.v = toward(s.v, top, (Math.abs(top) > Math.abs(s.v) ? 3.2 : 2.4) * dt); const a = ahead(s.yaw, s.pitch); s.x += a.x * s.v * dt; s.y += a.y * s.v * dt; s.z += a.z * s.v * dt; if (out) s.y -= .9 * dt; s.y = Math.min(s.y, -1.3);
      const hard = sea.out(s, R.Radius); if (hard > .03 && Math.abs(s.v) > 2.6) { s.v *= -.25; this.noise('bump', s, 26, s.i); this.say('bump', { by: s.i }); } else if (hard > 0) s.v *= 1 - 1.2 * dt;
      s.hum -= dt; if (!out && s.notch !== 1 && s.hum <= 0) { s.hum = .5; this.noise('engine', s, R.Engine[s.notch], s.i); }
      if (s.chest) { if (Math.abs(s.v) > .6) { s.clank -= dt * (.6 + Math.abs(s.v) / 5); if (s.clank <= 0) { s.clank = R.ClankEvery; this.noise('clank', s, R.Clank, s.i); } } if (-s.y < R.Surface) { this.over = { winner: s.i, how: 'up' }; this.say('over', this.over); return; } }
      if (out) continue;
      if (!s.chest && this.chest.by < 0 && this.t - s.letGo > 2.5 && Math.hypot(s.x - this.chest.x, (s.y - this.chest.y) * .8, s.z - this.chest.z) < R.Reach) { s.chest = true; s.clank = .5; this.chest.by = s.i; this.say('took', { by: s.i }); this.rouse(s, s.i); }
      for (const c of this.crates) if (c.here && s.torpedoes < R.Torpedoes && apart(s, c) < R.Reach + .6) { c.here = false; s.torpedoes++; this.say('crate', { by: s.i }); this.noise('load', s, 12, s.i); }
      if (w.ping && s.pingIn <= 0) { s.pingIn = R.Ping.every; this.ping(s); }
      if (w.fire && s.fireIn <= 0) { s.fireIn = R.Torpedo.every; if (s.torpedoes > 0) { s.torpedoes--; this.torpedoes.push({ x: s.x + a.x * 2.4, y: s.y + a.y * 2.4 - .5, z: s.z + a.z * 2.4, yaw: s.yaw, pitch: s.pitch, by: s.i, left: R.Torpedo.life }); this.noise('launch', s, R.Torpedo.loud, s.i); this.say('fired', { by: s.i }); } else this.say('empty', { by: s.i, what: 'torpedo' }); }
      if (w.duck && s.duckIn <= 0) { s.duckIn = R.Duck.wait; if (s.ducks > 0) { s.ducks--; this.ducks.push({ id: ++this.ids, x: s.x + a.x * 2.6, y: s.y + a.y * 2.6, z: s.z + a.z * 2.6, yaw: s.yaw, pitch: clamp(s.pitch, -.3, .3), by: s.i, left: R.Duck.life, quack: .5 }); this.say('duck', { by: s.i }); } else this.say('empty', { by: s.i, what: 'duck' }); }
    }
    const c = this.chest; if (c.by >= 0) { const s = this.subs[c.by]; c.x = s.x; c.y = s.y - 1.5; c.z = s.z; } else if (!c.down) { c.y -= R.Sink * dt; sea.out(c, .7); if (c.y <= sea.ground(c.x, c.z) + .75) { c.down = true; this.noise('thud', c, 46, -1); this.say('thud'); } }
    for (const q of this.pings) { q.r += R.Ping.speed * dt; for (const e of q.todo) if (!e.done && e.d < q.r) { e.done = true; this.subs[q.by].echoes.push({ ...e, t: this.t }); } for (const s of this.subs) if (s.i !== q.by && !q.heard && apart(s, q) < q.r) { q.heard = true; s.echoes.push({ kind: 'ping', x: q.x, y: q.y, z: q.z, t: this.t }); this.say('pinged', { by: q.by }); } } this.pings = this.pings.filter(q => q.r < R.Ping.far + 20);
    for (const s of this.subs) s.echoes = s.echoes.filter(e => this.t - e.t < 9);
    for (const q of this.ducks) { q.left -= dt; q.quack -= dt; const a = ahead(q.yaw, q.pitch); q.x += a.x * R.Duck.speed * dt; q.y += a.y * R.Duck.speed * dt; q.z += a.z * R.Duck.speed * dt; if (sea.out(q, .8) > .01) q.yaw += 1.4 * dt; q.y = Math.min(q.y, -1); if (q.quack <= 0) { q.quack = R.Duck.every; this.noise('quack', q, R.Duck.loud, 'duck'); } } this.ducks = this.ducks.filter(q => q.left > 0);
    this.fly(dt); this.swim(dt);
    if (this.t >= R.Seconds) { const s = this.subs.find(q => q.chest); this.over = { winner: s ? s.i : -1, how: 'air' }; this.say('over', this.over); }
  }
  ping(s) {
    const todo = [], add = (kind, o, x = {}) => { const d = apart(s, o); if (d < Rules.Ping.far && this.sea.clear(s, o)) todo.push({ kind, x: o.x, y: o.y, z: o.z, d, ...x }); }, r = this.subs[1 - s.i], b = this.bait(), f = this.fish;
    if (r.eaten <= 0) add('sub', r, { is: 'rival' }); add('sub', b, { is: 'bait' }); for (const q of this.ducks) add('sub', q, { is: 'duck' }); if (apart(s, f) < Rules.Body) add('mass', f, { yaw: f.yaw }); if (this.chest.by < 0) add('chest', this.chest); for (const c of this.crates) if (c.here) add('crate', c);
    for (const k of this.sea.spires) { const o = { x: k.x, y: Math.min(s.y, k.top - 1), z: k.z }, d = Math.hypot(o.x - s.x, o.z - s.z); if (d < 50) todo.push({ kind: 'rock', ...o, d: Math.max(0, d - k.r), r: k.r }); }
    this.pings.push({ by: s.i, x: s.x, y: s.y, z: s.z, r: 1, todo, t: this.t }); this.noise('ping', s, Rules.Ping.loud, s.i); this.say('ping', { by: s.i });
  }
  fly(dt) {
    const R = Rules.Torpedo; for (const q of this.torpedoes) {
      q.left -= dt; const foe = this.subs[1 - q.by], e = { x: foe.x, y: foe.y, z: foe.z }, d = apart(q, e); if (foe.eaten <= 0 && d < 26) { const a = wrap(yawTo(q, e) - q.yaw), p = tiltTo(q, e) - q.pitch; if (Math.abs(a) < .3 && Math.abs(p) < .3) { q.yaw += clamp(a, -.55 * dt, .55 * dt); q.pitch += clamp(p, -.55 * dt, .55 * dt); } }
      const a = ahead(q.yaw, q.pitch), was = { x: q.x, y: q.y, z: q.z }; q.x += a.x * R.speed * dt; q.y += a.y * R.speed * dt; q.z += a.z * R.speed * dt; const f = this.fish, m = ahead(f.yaw, f.pitch), me = this.subs[q.by]; let boom = q.left <= 0;
      if (foe.eaten <= 0 && apart(q, foe) < R.hit) { boom = true; foe.stun = Rules.Stun; foe.hits++; foe.v *= .2; foe.x += a.x * 1.2; foe.z += a.z * 1.2; this.sea.out(foe, Rules.Radius); this.say('hit', { by: q.by }); this.drop(foe, 'hit'); }
      else if (apart(q, this.bait()) < R.hit + .3) { boom = true; this.say('baited', { by: q.by }); this.hurt(me, q.by); }
      else for (const k of [-6, 1, 8]) if (!boom && Math.hypot(q.x - f.x - m.x * k, q.y - f.y - m.y * k, q.z - f.z - m.z * k) < 6.5) { boom = true; this.say('fishhit', { by: q.by }); this.hurt(me, q.by); }
      for (const u of this.ducks) if (!boom && apart(q, u) < 1.8) { boom = true; u.left = 0; this.say('duckhit', { by: q.by }); }
      if (!boom && (q.y < this.sea.ground(q.x, q.z) || q.y > 0 || Math.hypot(q.x, q.z) > Rules.Size || !this.sea.clear(was, q) || this.sea.spires.some(s => q.y < s.top && Math.hypot(q.x - s.x, q.z - s.z) < this.sea.wide(s, q.y)))) boom = true;
      if (boom) { q.left = 0; const keep = f.state === 'rest' && f.sore; if (!keep) this.noise('boom', q, R.boom, 'boom'); else this.noises.push({ id: ++this.ids, kind: 'boom', x: q.x, y: q.y, z: q.z, loud: R.boom, by: 'boom', t: this.t }); this.bubbles.push({ x: q.x, y: q.y, z: q.z, t: this.t }); }
    } this.torpedoes = this.torpedoes.filter(q => q.left > 0); this.bubbles = this.bubbles.filter(b => this.t - b.t < 4);
  }
  /** A torpedo only makes it flinch. Then it comes for whoever fired. */
  hurt(me, by) { const f = this.fish; Object.assign(f, { state: 'rest', wait: 2.4, sore: { x: me.x, y: me.y, z: me.z }, by, wake: 0, heard: this.t, jaw: .2 }); this.noises.push({ id: ++this.ids, kind: 'roar', x: f.x, y: f.y, z: f.z, loud: 80, by: 'fish', t: this.t }); }
  swim(dt) {
    const f = this.fish, R = Rules.Fish, late = 1 + R.faster * this.t / Rules.Seconds, a = ahead(f.yaw, f.pitch), mouth = { x: f.x + a.x * R.mouth, y: f.y + a.y * R.mouth - .6, z: f.z + a.z * R.mouth }; f.px = f.x; f.py = f.y; f.pz = f.z;
    if (f.hiccup > 0) { f.hiccup -= dt; f.quack -= dt; if (f.quack <= 0) { f.quack = .8 + this.r() * .7; this.noise('hiccup', mouth, 40, 'fish'); } } f.groan -= dt; if (f.groan <= 0) { if (f.state === 'sleep') { f.groan = 4.6; this.noise('snore', f, 48, 'fish'); } else if (f.state === 'drift' || f.state === 'home') { f.groan = 7 + this.r() * 5; this.noise('groan', f, 46, 'fish'); } else f.groan = 2; } // when it's after somebody it makes no sound at all
    for (const s of this.subs) if (s.light && s.eaten <= 0) { const d = apart(f, s), a = ahead(s.yaw, s.pitch), at = ((f.x - s.x) * a.x + (f.y - s.y) * a.y + (f.z - s.z) * a.z) / (d || 1); if (f.state === 'sleep') { if (d < 27 && at > .9) { const was = f.wake; f.wake += dt * .28; if (was < .5 && f.wake >= .5) this.say('stir', { by: s.i }); if (f.wake >= 1) this.rouse(s, s.i); } } else { s.seen = (s.seen || 0) - dt; if (s.seen <= 0 && d < Rules.Light * (at > .8 ? 1.5 : 1) && this.sea.clear(s, f)) { s.seen = .5; this.hear({ kind: 'light', x: s.x, y: s.y, z: s.z, loud: Rules.Light * (at > .8 ? 1.5 : 1), by: s.i }); } } } if (f.state === 'sleep') f.wake = Math.max(0, f.wake - dt * .035);
    const prey = [...this.subs.filter(s => s.eaten <= 0).map(s => ({ o: s, d: apart(mouth, s), lit: s.light, loud: this.noises.some(n => n.by === s.i && this.t - n.t < 1.6 && apart(n, s) < 14 && n.loud > 8) })), ...this.ducks.map(q => ({ o: q, duck: true, d: apart(mouth, q) - 4, loud: true }))].sort((p, q) => p.d - q.d);
    let top = 0, aim = f.go;
    if (f.state === 'lunge') {
      f.wait -= dt; top = R.lunge; f.jaw = toward(f.jaw, 1, dt * 4); if (f.at && f.at.eaten === undefined ? f.at.left > 0 : f.at && f.at.eaten <= 0) aim = f.at;
      for (const p of prey) if (p.d + (p.duck ? 4 : 0) < R.bite) { if (p.duck) { p.o.left = 0; f.hiccup = Rules.Hiccups; f.quack = 1.5; this.say('ateduck', { by: p.o.by }); } else { const s = p.o; this.drop(s, 'bite'); s.eaten = Rules.Eaten; s.bites++; s.v = 0; s.notch = 1; s.stun = 0; this.say('bite', { by: s.i, last: s.bites >= Rules.Lives }); if (s.bites >= Rules.Lives) { this.noise('bite', mouth, 60, 'fish'); f.jaw = 0; this.over = { winner: 1 - s.i, how: 'eaten' }; this.say('over', this.over); return; } } this.noise('bite', mouth, 60, 'fish'); f.state = 'rest'; f.wait = R.rest; f.jaw = 0; break; }
      if (f.state === 'lunge' && f.wait <= 0) { f.state = 'rest'; f.wait = R.rest * .8; this.noise('snap', mouth, 40, 'fish'); f.jaw = .05; }
    } else if (f.state === 'sleep') { f.jaw = toward(f.jaw, .12 + .05 * Math.sin(this.t * 1.3), dt); aim = null; f.y = toward(f.y, this.sea.ground(f.x, f.z) + 7, dt * 1.5); f.v = 0; }
    else if (f.state === 'waking') { f.wait -= dt; aim = null; f.jaw = toward(f.jaw, f.wait < 1.2 ? 1 : .1, dt * 1.6); if (f.wait < 1.2 && !f.cried) { f.cried = true; this.noise('roar', mouth, 90, 'fish'); } f.y += dt * .8; if (f.wait <= 0) { f.cried = false; f.state = 'hunt'; f.score = 20; f.since = f.heard = this.t; this.say('hunt', { by: f.by, what: 'woke' }); } }
    else if (f.state === 'rest') { f.wait -= dt; top = .8; if (f.wait <= 0) { if (f.sore) { Object.assign(f, { state: 'hunt', go: f.sore, score: 60, since: this.t, sore: null }); this.say('hunt', { by: f.by, what: 'sore' }); } else { f.state = 'drift'; this.aimless(); } } }
    else {
      for (const p of prey) { const r = wrap(yawTo(f, p.o) - f.yaw); if ((p.d < (p.lit ? R.glare : p.loud ? R.sense : R.near)) && Math.abs(r) < 1.0 && this.sea.clear(mouth, p.o)) { f.state = 'lunge'; f.wait = R.lungeTime; f.at = p.o; this.say('lunge', { by: p.duck ? 'duck' : p.o.i }); this.noise('roar', mouth, 60, 'fish'); break; } }
      if (f.state === 'hunt') { top = R.hunt * late; f.score = Math.max(0, f.score - dt * 1.5); f.jaw = toward(f.jaw, .6, dt); const q = typeof f.by === 'number' && this.subs[f.by]; if (q && apart(f, f.go) > 24) { const b = ahead(q.yaw); aim = { x: f.go.x - b.x * 15, y: f.go.y, z: f.go.z - b.z * 15 }; } /* it comes from behind */ if (apart(mouth, f.go) < 7 || this.t - f.since > 16) { f.state = 'listen'; f.wait = R.listen; f.score = 0; } }
      else if (f.state === 'listen') { top = .5; f.wait -= dt; f.jaw = toward(f.jaw, .3, dt * .5); if (f.wait <= 0) { f.state = 'drift'; this.aimless(); } }
      else if (f.state === 'home') { const c = this.chest; top = R.drift * 1.3; f.jaw = toward(f.jaw, .2, dt * .3); aim = f.go = { x: c.x, y: c.y + 7, z: c.z }; if (c.by >= 0 || !c.down) { f.state = 'drift'; this.aimless(); } else if (apart(f, f.go) < R.bait + 1) { f.state = 'sleep'; f.wake = 0; f.groan = 2; this.say('slept'); } }
      else if (f.state === 'drift') { if (this.chest.by < 0 && this.chest.down && this.t - f.heard > R.bored) f.state = 'home'; top = R.drift * late; f.jaw = toward(f.jaw, .35 + .1 * Math.sin(this.t), dt * .5); if (apart(f, f.go) < 9) this.aimless(); }
    }
    if (aim && f.state !== 'rest' && f.state !== 'sleep') { const q = f.state === 'lunge' ? 2.1 : f.state === 'hunt' ? 1.25 : 1, y = yawTo(f, aim), p = clamp(tiltTo(f, aim), -.6, .6); f.yaw += clamp(wrap(y - f.yaw) * 2, -R.turn * q, R.turn * q) * dt; f.pitch += clamp((p - f.pitch) * 2, -.5 * q, .5 * q) * dt; if (f.state === 'hunt' && Math.abs(wrap(y - f.yaw)) > 1.1) top *= .45; } else f.pitch = toward(f.pitch, 0, dt * .3);
    f.v = toward(f.v, top, (f.state === 'lunge' ? 26 : 4) * dt); f.x += a.x * f.v * dt; f.y += a.y * f.v * dt; f.z += a.z * f.v * dt; f.y = clamp(f.y, this.sea.ground(f.x, f.z) + 6.8, -5); const d = Math.hypot(f.x, f.z); if (d > Rules.Size - 6) { f.x *= (Rules.Size - 6) / d; f.z *= (Rules.Size - 6) / d; }
    for (const s of this.sea.spires) { const w = this.sea.wide(s, f.y); if (!w) continue; const d = Math.hypot(f.x - s.x, f.z - s.z), q = w + 4; if (d < q && f.state !== 'sleep') { f.x = s.x + (f.x - s.x) / d * q; f.z = s.z + (f.z - s.z) / d * q; } }
  }
  /** It didn't like the taste: you're let out on the other side. */
  spat(s) { const f = this.fish, a = Math.atan2(-f.x, -f.z) + (this.r() - .5); s.x = Math.sin(a) * 44; s.z = Math.cos(a) * 44; s.y = this.sea.ground(s.x, s.z) + 14; s.yaw = a + Math.PI; s.pitch = 0; s.eaten = 0; s.stun = .01; s.echoes = []; this.sea.out(s, Rules.Radius + 1); s.px = s.x; s.py = s.y; s.pz = s.z; this.say('spat', { by: s.i }); }
}

/** Plays like somebody who knows only what the instruments say. wit: 0 to 1. */
class Bot {
  constructor(i, wit = .5, seed = 5) { this.i = i; this.wit = wit; this.r = dice(seed + i * 31 + 9); this.chest = null; this.foe = null; this.fish = null; this.seen = 0; this.doze = (1 - wit) * (5 + this.r() * 5); this.dozeAt = 12 + this.r() * 8; this.pingAt = this.doze + 2 + this.r() * 4; this.err = [0, 0]; this.errAt = 0; this.go = null; this.calm = 0; this.echo = 0; this.looked = []; }
  think(g, dt) {
    const s = g.subs[this.i], R = Rules, o = g.subs[1 - this.i], f = g.fish, w = {}, t = g.t, wit = this.wit; if (s.eaten > 0) { this.chest = this.chest && g.chest.by < 0 ? this.chest : null; this.fish = null; this.go = null; return w; }
    for (const n of g.noises) { if (n.id <= this.seen) continue; this.seen = n.id; const d = apart(n, s); if (d > n.loud || n.by === this.i) continue; const k = d * .12 * (1.3 - wit), at = { x: n.x + (this.r() - .5) * k, y: n.y + (this.r() - .5) * k * .5, z: n.z + (this.r() - .5) * k, t };
      if (n.by === 'fish') this.fish = { ...at, mad: !/groan|snore/.test(n.kind), asleep: n.kind === 'snore' }; else if (n.kind === 'clank') { this.foe = { ...at, has: true }; this.chest = null; } else if (n.by === 1 - this.i) { if (n.kind !== 'engine' || d < n.loud * .8) this.foe = { ...at, has: !!(this.foe && this.foe.has && t - this.foe.t < 8) }; } else if (n.kind === 'thud') { this.chest = at; if (this.foe) this.foe.has = false; } }
    for (const e of s.echoes) { if (e.t <= this.echo) continue; if (e.kind === 'chest') { this.chest = { ...e }; if (this.foe) this.foe.has = false; } if (e.kind === 'mass') this.fish = { x: e.x, y: e.y, z: e.z, t, mad: false, asleep: f.state === 'sleep' }; if (e.kind === 'sub' && (e.is === 'rival' || this.r() > .3 + wit * .6)) this.foe = { x: e.x, y: e.y, z: e.z, t, sure: true, has: !!(this.foe && this.foe.has) }; if (e.kind === 'ping') this.foe = { x: e.x, y: e.y, z: e.z, t, has: !!(this.foe && this.foe.has) }; } if (s.echoes.length) this.echo = s.echoes[s.echoes.length - 1].t;
    if (t > this.dozeAt) { this.doze = t + (1 - wit) ** 2 * (2 + this.r() * 5); this.dozeAt = this.doze + 7 + this.r() * 9; } const idle = t < this.doze;
    const sees = q => apart(s, q) < 17 && Math.abs(wrap(yawTo(s, q) - s.yaw)) < .7 && g.sea.clear(s, q); if (o.eaten <= 0 && sees(o)) this.foe = { x: o.x, y: o.y, z: o.z, t, sure: true, seen: true, has: o.chest }; if (apart(s, f) < 24 && Math.abs(wrap(yawTo(s, f) - s.yaw)) < .9) this.fish = { x: f.x, y: f.y, z: f.z, t, mad: /hunt|lunge|waking/.test(f.state), asleep: f.state === 'sleep' }; if (g.chest.by < 0 && sees(g.chest)) this.chest = { ...g.chest, t };
    if (this.chest && apart(s, this.chest) < 5 && !(g.chest.by < 0 && apart(s, g.chest) < 9)) this.chest = null; if (g.chest.by === this.i) this.chest = null; if (this.foe && t - this.foe.t > 14) this.foe = null; if (this.fish && t - this.fish.t > 7) this.fish = null;
    if (t > this.errAt) { this.errAt = t + .8 + this.r(); const k = .16 * (1.15 - wit); this.err = [(this.r() - .5) * k, (this.r() - .5) * k]; }
    let goal = null, notch = 3, why = ''; const foe = this.foe, k0 = this.fish;
    if (s.chest) { const from = foe || { x: 0, z: 0 }, a = Math.atan2(s.x - from.x, s.z - from.z); goal = { x: s.x + Math.sin(a) * 9, y: s.y + 20, z: s.z + Math.cos(a) * 9 }; if (Math.hypot(s.x, s.z) > R.Size - 9) goal = { x: s.x * .8, y: s.y + 24, z: s.z * .8 }; notch = 4; why = 'up'; }
    else if (foe && (foe.has || (foe.sure && apart(s, foe) < 24 && !this.chest))) { goal = foe; notch = apart(s, foe) > 9 ? 4 : 2; why = 'chase'; }
    else if (this.chest) { goal = { x: this.chest.x, y: this.chest.y + 1.4, z: this.chest.z }; const d = apart(s, goal); notch = d > 50 ? 4 : d > 34 ? 3 : 2; if (!(k0 && k0.asleep) && d > 12) notch = Math.max(notch, 3); why = 'chest'; }
    else { if (!this.go || apart(s, this.go) < 7 || t > this.goBy) { const a = this.r() * 6.28, d = 10 + this.r() * 34, x = Math.sin(a) * d * .7, z = Math.cos(a) * d; this.go = { x, z, y: g.sea.ground(x, z) + 9 + this.r() * 9 }; this.goBy = t + 16; } goal = this.go; why = 'look'; if (t > this.pingAt) { w.ping = true; this.pingAt = t + 8 + this.r() * 6; } }
    if (why === 'chase' && !foe.seen && t - foe.t > 3 && t > this.pingAt) { w.ping = true; this.pingAt = t + 6; }
    let yaw = yawTo(s, goal), pitch = clamp(tiltTo(s, goal), -.95, .95);
    // the fish
    const k = this.fish; if (k && !k.asleep) { const d = apart(s, k); if (d < 34 && (k.mad || d < 22)) { const away = yawTo(k, s); if (s.ducks > 0 && s.duckIn <= 0 && k.mad && !g.ducks.some(q => apart(q, s) < 30) && this.r() < dt * (1 + wit * .8)) w.duck = true; if (!s.chest && d > 9 && this.calm < t - 9 && this.r() < dt * (.3 + 4 * wit)) this.calm = t; if (t - this.calm < 6 && !s.chest) notch = 1; else if (d < 24) { yaw = away + (s.chest ? .2 : .5); notch = 4; if (!s.chest) pitch = clamp(pitch, -.2, .3); } } }
    const shy = k && apart(s, k) < 42 && (k.mad || k.asleep || apart(s, k) < 30); if (s.light === !!shy && t > (this.lightAt || 0)) { this.lightAt = t + 1.5 + (1 - wit) * 3; w.light = true; }
    for (const q of g.ducks) if (apart(s, q) < 13 && q.by === this.i && !s.chest) { yaw = yawTo(q, s); notch = Math.max(notch, 3); }
    // the rock
    const a = ahead(s.yaw, 0); for (const q of g.sea.spires) { if (s.y - 2 > q.top) continue; const dx = q.x - s.x, dz = q.z - s.z, al = dx * a.x + dz * a.z; if (al < -2 || al > 15 + q.r) continue; const side = dx * a.z - dz * a.x, m = q.r + 3.4; if (Math.abs(side) < m) yaw = s.yaw - (side >= 0 ? 1 : -1) * .9 * (1 - Math.abs(side) / (m * 1.6)); }
    const low = Math.max(g.sea.ground(s.x + a.x * 7, s.z + a.z * 7), g.sea.ground(s.x + a.x * 3, s.z + a.z * 3)) + (why === 'chest' && apart(s, goal) < 11 ? 1.7 : 3.4); if (s.y < low) pitch = Math.max(pitch, .45);
    if (foe && s.torpedoes > 0 && s.fireIn <= 0 && !s.chest && (foe.has || (foe.seen && s.torpedoes > 1)) && t - foe.t < 1.6) { const e = { x: foe.x, y: foe.y, z: foe.z }, d = apart(s, e), lead = d / R.Torpedo.speed; if (o.chest || foe.seen) { e.x += (o.x - o.px) / dt * lead * wit; e.y += (o.y - o.py) / dt * lead * wit; e.z += (o.z - o.pz) / dt * lead * wit; } yaw = yawTo(s, e) + this.err[0]; pitch = tiltTo(s, e) + this.err[1]; if (d < 30 && Math.abs(wrap(yaw - s.yaw)) < .09 && Math.abs(pitch - s.pitch) < .1 && this.r() < dt * (1 + wit * 3)) w.fire = true; }
    if (Math.abs(wrap(yaw - s.yaw)) > 1.5 && notch > 2) notch = 2; if (wit < .35) notch = Math.min(notch, 3); if (idle && !(this.fish && this.fish.mad)) { notch = 1; w.ping = false; } w.yaw = yaw; w.pitch = pitch; w.notch = notch; w.why = why; return w;
  }
}
root.Depth = { Rules, Sea, Game, Bot, ahead, apart, yawTo, tiltTo, wrap, clamp, toward, dice };
})(typeof window !== 'undefined' ? window : globalThis);
