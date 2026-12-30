// The match. The course is laid out in beats: every target, gap and turn has a fixed place, and the song plays from where you are.
// Shooting well makes the song, and so your legs, faster. A miss costs a bar of speed, and a miss on your last bar puts you on the floor. Both players run the same course through the same code; the rival's fingers are dice.
'use strict';
const OK = .13, PACE = 8.4, SLOW = .72, FAST = 1.26, BAR = (FAST - SLOW) / 5, FALL = 1.1, SIGMA = { easy: [.062, .06], normal: [.045, .024], hard: [.03, .012] };
const DIRS = { left: [-1, 0], right: [1, 0], up: [0, -1], down: [0, 1] };
const swing = b => { const i = Math.floor(b), f = b - i; return i + (f < .5 ? f * 1.32 : .66 + (f - .5) * .68); };

class Course {
  constructor(S) {
    this.S = S; this.bars = S.half === 2 ? 10 : 8; this.N = this.bars * 4; this.mpb = S.bpm.map(b => PACE * 60 / b); this.from = [0]; for (const m of this.mpb) this.from.push(this.from.at(-1) + m * this.N); this.len = this.from[3];
    this.legs = [0, 1, 2].map(leg => { const n = [], o = []; for (let bar = 0; bar < this.bars; bar++) { for (const [s, m] of this.targets(leg, bar)) n.push({ b: this.at(bar * 4 + s / 4), beat: bar * 4 + s / 4, m, h: 80 + clamp((m - 62) / 26) * 122 }); if (bar % 2 && bar < this.bars - 1) o.push({ b: bar * 4 + 3.2, type: (bar + leg * 2 >> 1) % 2 ? 'slide' : 'jump' }); } return { n, o }; });
    this.blocks = this.legs.flatMap((l, i) => l.o.map(o => ({ type: o.type, z: this.from[i] + o.b * this.mpb[i], w: (o.type === 'jump' ? .8 : .62) * this.mpb[i] })));
    // turns and hills, one number per metre; straight and level where you have to stand and aim
    this.head = [0]; this.high = [0]; this.kick = S.bpm[0]; for (let s = 1; s < this.len + 140; s++) { let e = 1; for (const f of this.from) e = Math.min(e, clamp((Math.abs(s - f) - 9) / 16)); e = ease(e); const h = this.head[s - 1]; this.head.push(h + e * (.034 * Math.sin(s / 15 + this.kick) + .016 * Math.sin(s / 6.3) - h * .012)); this.high.push(e * (.95 * Math.sin(s / 11.5) + .5 * Math.sin(s / 27 + 2))); }
  }
  at(b) { return this.S.swing ? swing(b) : b; }
  targets(leg, bar) { return (this.S.chart ? this.S.chart[leg][bar] : this.S.tune[bar % 8]).filter(([s, , l]) => l <= leg + 1 && !(bar % 2 && s >= 10) && !(bar === 0 && s < 6) && !(bar === this.bars - 1 && s > 8)); }
  look(a, s) { s = clamp(s, 0, a.length - 2); const i = s | 0; return lerp(a[i], a[i + 1], s - i); }
  // off the ground over a gap, down low under a beam
  hop(s) { for (const b of this.blocks) { const u = Math.abs(s - b.z) / b.w; if (u < 1.25) return [b.type, b.type === 'jump' ? 1 - u * u : ease(clamp((1.25 - u) / .55)), b]; } return ['', 0]; }
}

class Game {
  constructor(look, o = {}) {
    this.L = LOOKS[look]; this.S = this.L.song; this.o = { level: 'normal', demo: false, seed: 1, ...o }; this.r = this.o.seed; this.on = o.on || (() => { });
    this.course = new Course(this.S); this.now = 0; this.fx = []; this.words = []; this.shake = 0; this.over = null; this.me = this.runner(true); this.foe = this.runner(false); this.sync();
  }
  rand() { this.r = (this.r * 16807 + 11) % 2147483647; return this.r / 2147483647; }
  gauss() { return Math.sqrt(-2 * Math.log(this.rand() + 1e-9)) * Math.cos(TAU * this.rand()); }
  // lb: the song's beat within the part you're in. lock: standing still until the song gets that far
  runner(me) { const r = { me, bot: !me || this.o.demo, leg: 0, phase: 'run', lb: -4, lock: 0, f: 1, ep: 0, pos: 0, vs: 0, ph: 0, shot: -9, slip: -9, kick: 0, fall: null, streak: 0, best: 0, shells: 6, cross: null, rings: [], ends: [], st: { perfect: 0, good: 0, late: 0, miss: 0 } }; r.notes = this.lay(r, 0); return r; }
  spbOf(r) { return 60 / this.S.bpm[r.leg] / r.f; }
  tier(r) { return clamp(Math.floor((r.f - SLOW) / BAR + .001), 0, 4); }
  dice(r, n) { if (r.bot) { const [s, m] = SIGMA[r.me ? 'hard' : this.o.level]; n.err = this.rand() < m * (r.me ? 2.5 : 1) ? 9 : clamp(this.gauss() * s, -.12, .12); } return n; }
  lay(r, leg) { return this.course.legs[leg].n.map(n => this.dice(r, { ...n, kind: 'shot' })); }
  len(r) { return r.phase === 'run' ? this.course.N : r.phase === 'aim' ? 9 * this.S.half : r.end; }
  next(r, over) { r.lb = over; r.ep++; r.lock = null; r.notes = []; }
  stand(r) { // the bullseye: pull the sights in on the beat, then fire
    const u = this.S.half, at = [[1, 2, 3, 4, 5], [1, 2, 3, 3.5, 4, 5], [1, 1.5, 2, 3, 3.5, 4, 5]][r.leg], n = at.length, h = Math.ceil(n / 2), sx = this.rand() < .5 ? -1 : 1, sy = this.rand() < .5 ? -1 : 1, z = 8.2 / Math.hypot(h, n - h);
    r.phase = 'aim'; r.hole = null; const ax = at.map((_, i) => i < h); for (let i = n - 1; i > 0; i--) { const j = this.rand() * (i + 1) | 0;[ax[i], ax[j]] = [ax[j], ax[i]]; }
    r.cross = [-sx * h * z, -sy * (n - h) * z]; r.show = [...r.cross]; r.z = z; const put = (b, kind, x) => { b = this.course.at((b + 1) * u); r.notes.push(this.dice(r, { b, kind, ...x })); };
    at.forEach((q, i) => put(q, 'aim', { d: ax[i] ? (sx > 0 ? 'right' : 'left') : sy > 0 ? 'down' : 'up', m: this.S.aim[i] })); put(6, 'fire', { m: this.S.aim[6] });
  }
  reload(r) { r.phase = 'reload'; r.shells = 0; r.end = 1e9; r.next = 1; }
  press(who, key, t = this.now) {
    const r = who ? this.foe : this.me; if (this.over || r.fall || r.phase === 'shut') return; let n = null; for (const q of r.notes) if (!q.done && Math.abs(q.t - t) < .17 && (!n || Math.abs(q.t - t) < Math.abs(n.t - t))) n = q;
    if (!n) { if (r.phase === 'run' && r.lb > 0) { r.f = Math.max(SLOW, r.f - .03); r.shot = this.now; r.kick = 1; r.last = null; if (r.me) { this.on('dry'); this.say(r, 'Too soon', 0); } } return; }
    const e = Math.abs(n.t - t), late = t > n.t; let q = e <= .045 ? 3 : e <= .085 ? 2 : e <= OK ? 1 : 0; if (n.kind === 'aim' && key !== n.d) q = 0; if (n.kind === 'fire' && key && key !== 'fire') return; this.judge(r, n, q, e, late);
  }
  judge(r, n, q, e = OK, late = true) {
    n.done = true; n.q = q; n.at = this.now; const w = q === 3 ? 'Perfect' : q === 2 ? 'Good' : q ? (late ? 'Late' : 'Early') : 'Miss'; r.st[['miss', 'late', 'good', 'perfect'][q]]++; r.streak = q > 1 ? r.streak + 1 : 0; r.best = Math.max(r.best, r.streak);
    if (n.kind === 'shot') {
      if (!q) return this.miss(r, n); r.shot = this.now; r.kick = 1; r.f = clamp(r.f + [0, -.03, .006, .022][q], SLOW, FAST); this.on('hit', r, n, q); this.burst?.(r, n, q); this.say(r, w, q); if (r.me) this.shake = Math.max(this.shake, q === 3 ? 5 : 2);
    } else if (n.kind === 'aim') {
      const d = DIRS[n.d], k = [0, .6, .86, 1][q]; r.cross = q ? [r.cross[0] + d[0] * r.z * k, r.cross[1] + d[1] * r.z * k] : [r.cross[0] + (this.rand() - .5) * 2, r.cross[1] + (this.rand() - .5) * 2]; if (r.me) { this.say(r, w, q); this.on(q ? 'aim' : 'slip', r, n, q); }
    } else if (n.kind === 'fire') {
      const a = this.rand() * TAU, o = q === 3 ? 0 : q ? e / OK * 1.7 : 2.6; r.hole = [r.cross[0] + Math.cos(a) * o, r.cross[1] + Math.sin(a) * o]; const d = Math.hypot(...r.hole), pts = d < 1 ? 10 : clamp(10 - Math.floor(d), 0, 10);
      r.shot = this.now; r.kick = 1; r.rings.push(pts); if (r.me) { this.shake = 16; this.say(r, pts === 10 ? 'Bullseye' : pts ? 'Ring ' + pts : 'Off the board', pts === 10 ? 3 : pts > 5 ? 2 : pts ? 1 : 0, pts > 5 ? 'Flying start' : 'Slow start'); } this.on('fire', r, n, pts);
    } else { // a shell
      if (q) r.shells = Math.min(6, r.shells + (q === 3 ? 2 : 1)); if (r.me) { this.say(r, q === 3 ? 'Two in' : q ? 'One in' : 'Dropped it', q); this.on(q ? 'shell' : 'slip', r, n, q); } r.shot = this.now;
      if (r.shells >= 6) { r.notes = []; r.phase = 'shut'; r.end = Math.ceil(r.lb + 1); if (r.me) this.on('shut'); }
    }
  }
  miss(r, n) { // you stumble on, slower
    if (!this.tier(r)) return this.trip(r, n); r.f = Math.max(SLOW, Math.min(r.f, FAST - .01) - BAR); r.slip = this.now; if (r.me) { this.shake = 9; this.say(r, 'Miss', 0); } this.on('stumble', r);
  }
  trip(r, n) { // flat on your face, right here. The song stops with you, and counts you back in when you're up
    const from = r.lb, next = r.notes.find(q => !q.done && q.b > n.b)?.b ?? this.course.N, wall = this.course.legs[r.leg].o.find(o => o.b > n.b)?.b ?? 1e9; let to = Math.max(from, Math.min(from + .4, next - .35, wall - .95)); r.f = .95;
    r.fall = { t: this.now, d: FALL + 1.6 * this.spbOf(r), from, to, up: false }; for (const q of r.notes) if (!q.done && q.b < to + .2) { q.done = true; q.q = -1; q.at = this.now; } if (r.me) { this.shake = 14; this.say(r, 'Miss', 0); } this.on('trip', r);
  }
  say(r, w, q, sub) { if (r.me) this.words = [{ w, q, sub, t: this.now }]; }
  // where the song's beat puts your feet: easing into a run and out of it
  place(r) {
    const c = this.course, z = b => c.from[r.leg] + b * c.mpb[r.leg]; if (r.phase !== 'run') { if (r.phase === 'aim' && r.lb < 1) { const b = c.N + r.lb; return z(b - (b - c.N + 1) ** 2 / 4); } return z(c.N); }
    if (r.fall && !r.fall.up) return z(lerp(r.fall.from, r.fall.to, 1 - (1 - clamp((this.now - r.fall.t) / .5)) ** 2)); let b = r.lb; if (r.lock !== null) { if (b < r.lock - 1) b = r.lock; else if (b < r.lock + 1) b = r.lock + (b - r.lock + 1) ** 2 / 4; } if (b > c.N - 1 && r.leg < 2) b -= (b - c.N + 1) ** 2 / 4; return z(b);
  }
  sync() { for (const r of [this.me, this.foe]) { const s = this.spbOf(r); for (const n of r.notes) if (!n.done) n.t = r.fall && !r.fall.up ? this.now + 9 : this.now + (n.b - r.lb) * s; r.pos = this.place(r); } }
  update(now) {
    const dt = clamp(now - this.now, 0, .1); this.now = now;
    for (const r of [this.me, this.foe]) {
      if (this.over) { r.lb += dt / this.spbOf(r); r.vs *= Math.exp(-dt * 3); r.pos += r.vs * dt; r.ph += dt * 1.1; continue; }
      if (r.fall && !r.fall.up) { if (now > r.fall.t + FALL) { r.fall.up = true; r.lb = r.fall.to - 2; r.lock = r.fall.to; r.ep++; this.on('up', r); } } else r.lb += dt / this.spbOf(r); if (r.fall && now > r.fall.t + r.fall.d) r.fall = null;
      const s = this.spbOf(r); for (const n of r.notes) if (!n.done) n.t = r.fall && !r.fall.up ? now + 9 : now + (n.b - r.lb) * s;
      if (r.phase === 'reload') while (r.next < r.lb + 8) { const b = r.next++, i = b - 1; for (const x of r.leg && i % 4 === 2 && this.S.half === 1 ? [b, b + .5] : [b]) { const n = this.dice(r, { b: this.course.at(x), kind: 'load' }); n.t = now + (n.b - r.lb) * s; r.notes.push(n); } }
      if (r.bot) for (const n of r.notes) if (!n.done && n.err < 1 && now >= n.t + n.err) this.press(r.me ? 0 : 1, n.d || 'fire', n.t + n.err);
      for (const n of r.notes) if (!n.done && now - (r.me ? this.off || 0 : 0) > n.t + OK) this.judge(r, n, 0); r.kick *= Math.exp(-dt * 13); r.notes = r.notes.filter(n => !n.done || now - n.at < 1.6 || r.phase === 'aim');
      const L = this.len(r); if (r.lb >= L) { const o = r.lb - L; if (r.phase === 'run') { if (r.leg === 2) { this.over = { win: r.me, t: now }; this.on('over', r); continue; } this.next(r, o); this.stand(r); } else if (r.phase === 'aim') { this.next(r, o); this.reload(r); r.ends.push(now); } else { this.next(r, o); r.leg++; r.phase = 'run'; r.lock = 0; r.f = .94 + r.rings.at(-1) * .02; r.notes = this.lay(r, r.leg); } }
      const p = this.place(r), v = dt ? (p - r.pos) / dt : 0; r.pos = Math.max(r.pos, p); r.vs += (Math.max(0, v) - r.vs) * (1 - Math.exp(-dt / .07)); r.ph += dt / s * .5 * (r.vs > .7 && !(r.fall && !r.fall.up) ? 1 : 0);
    }
    for (const f of this.fx) if (f.vx !== undefined) { f.X += f.vx * dt; f.Y += f.vy * dt; f.z += f.vz * dt; f.vy -= 9 * dt; f.a += f.w * dt; } this.fx = this.fx.filter(f => now - f.t < f.d); this.shake *= Math.exp(-dt * 9);
    const m = this.me; this.spb = this.spbOf(m); this.beat = m.lb; this.hush = !!(m.fall && !m.fall.up); this.mode = m.phase === 'aim' ? 'aim' : m.phase === 'run' ? (m.lock !== null && m.lb < m.lock ? 'count' : 'run') : 'reload';
  }
}
