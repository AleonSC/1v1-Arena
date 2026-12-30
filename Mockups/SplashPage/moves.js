// The fight: what each move does, frame by frame, and the camera that follows it.
const W = 1280, H_ = 720, GY = 592;
const MOVES = [
  { id: 'rush', key: 'J', name: 'Hail' },
  { id: 'kick', key: 'K', name: 'Crescent' },
  { id: 'rise', key: 'L', name: 'Riser' },
  { id: 'vanish', key: 'I', name: 'Vanish' },
  { id: 'splash', key: 'O', name: 'Splash' },
];
const LEN = { rush: 86, kick: 62, rise: 96, vanish: 116, splash: 190 };
class Fight {
  constructor(seed = 1) {
    this.hero = { C: HERO, set: H, x: -190, y: 0, d: 1, from: H.idle, to: H.idle, f0: 0, b: 1, vx: 0, tails: null, hp: 1, lag: 1 };
    this.foe = { C: FOE, set: G, x: 190, y: 0, d: -1, from: G.idle, to: G.idle, f0: 0, b: 1, vx: 0, tails: null, hp: 1, lag: 1 };
    this.fr = 0; this.stop = 0; this.fx = []; this.move = null; this.mf = 0; this.combo = 0; this.comboAt = -999; this.shake = 0; this.flash = 0; this.bg = null; this.cam = { x: 0, y: -250, z: 1, r: 0 }; this.push = { z: 0, r: 0, x: 0, y: 0 }; this.seed = seed; this.meter = 3; this.time = 87; this.cut = 0; this.idleFor = 0; this.pressed = null;
  }
  set(who, name, b = 2, y) { const a = this[who]; a.from = a.pose || a.to; a.to = a.set[name]; a.f0 = this.fr; a.b = b; if (y !== undefined) a.y = y; }
  go(who, x, frames, y, arc = 0) { const a = this[who]; a.path = { x0: a.x, y0: a.y, x1: x, y1: y ?? a.y, f0: this.fr, n: Math.max(1, frames), arc }; }
  add(life, draw, layer = 'front') { this.fx.push({ born: this.fr, life, draw, layer, seed: ++this.seed }); }
  start(id) {
    if (this.move) { this.next = id; return; }
    const a = this.hero, b = this.foe; this.fx = this.fx.filter(f => f.life > 900); this.move = id; this.mf = 0; this.o = { d: Math.sign(b.x - a.x) || 1, hx: a.x, fx: b.x }; this.idleFor = 0; b.y = a.y = 0;
    a.d = this.o.d; b.d = -this.o.d; this.pressed = id;
  }
  // ---- things moves are made of
  hit(x, y, r, dmg, stop, sfx, o = {}) {
    const S = () => this.S, seed = ++this.seed, cold = o.cold; this.stop = stop; this.shake = o.shake ?? stop * 1.1; if (o.flash) this.flash = o.flash; this.spot = [x, y];
    this.add(o.life || 20, (c, p) => burst(c, x, y, r, S()[cold ? 'cold' : 'hot'], S().ink, p, seed), 'mid');
    if (r > 60) this.add(24, (c, p) => ring(c, x, y, r * 2.4, r * (o.ry || 1.5), S().ink, S()[cold ? 'cold' : 'hot'][2], p, seed), 'back');
    if (sfx) this.add(o.sl || 46, (c, p) => letters(c, S(), sfx, x + (o.lx || 0), y + (o.ly ?? -190), o.size || 120, o.rot ?? -10, S()[cold ? 'blue' : 'red'], p, seed), o.over ? 'top' : 'back');
    if (!cold) { this.combo = this.fr - this.comboAt < 150 ? this.combo + 1 : 1; this.comboAt = this.fr; this.foe.hp -= dmg; if (this.foe.hp < .06) this.refill = true; this.meter = Math.min(3, this.meter + dmg * 1.4); }
  }
  arc(o, w, life = 16, cold, opt) { const seed = ++this.seed, f = arcPath(o); this.add(life, (c, p) => smear(c, f, w, this.S[cold ? 'cold' : 'hot'], p, seed, { ink: this.S.ink, ...opt }), opt?.layer || 'front'); }
  line(a, b, w, life = 12, opt = {}) { const seed = ++this.seed, f = linePath(a, b, opt.bow || 0); this.add(life, (c, p) => smear(c, f, w, opt.cols ? opt.cols(this.S) : this.S.hot, p, seed, { ink: this.S.ink, ...opt }), opt.layer || 'front'); }
  dust(x, w, life = 26, d = 0) { const s = ++this.seed; this.add(life, (c, p) => puffs(c, this.S, x, 0, w, p, s, d), 'back'); }
  rock(x, pw, n) { const s = ++this.seed; this.add(60, (c, p, age) => rocks(c, this.S, x, 0, pw, age, s, n)); }
  zoom(z, r = 0, x = 0, y = 0) { this.push = { z, r, x, y }; }
  ghost(who, life = 16) { const a = this[who], P = a.pose, x = a.x, y = a.y, d = a.d, C = a.C; const s = ++this.seed; this.add(life, (c, p) => { // the drawing left behind breaks into strips
      const R = rng(s), S = this.S; for (let i = 0; i < 16; i++) { if (R() < p * 1.15) continue; const y0 = -470 + i * 30, sh = (R() - .5) * 260 * p; c.save(); c.beginPath(); c.rect(x - 400, y0, 800, 30 * (1 - p * .6)); c.clip(); c.translate(sh, 0); fighter(c, p < .3 ? S : S.ghost(S.ink), C, P, x, y, d); c.restore(); } }, 'back'); }

  script() {
    const f = this.mf, { d, fx, hx } = this.o, a = this.hero, b = this.foe, at = n => f === n, X = v => fx + v * d;
    const dash = (to, n) => { if (Math.abs(to - a.x) < 40) return; this.set('hero', 'dash', 1); this.line([a.x - 60 * d, -170], [to - 60 * d, -170], 170, 14, { cols: S => S.id === 'ink' ? ['#fff', '#0e0d10', '#fff', '#0e0d10'] : ['#fff', '#f0352b', '#fff', '#2b3372'], layer: 'back', lines: 10, even: 1 }); this.dust(a.x, 70, 24, -d); this.go('hero', to, n); };
    switch (this.move) {
      case 'kick': {
        if (at(0)) dash(X(-262), 6);
        if (at(5)) { this.set('hero', 'kickWind', 2); this.zoom(.16, -2); }
        if (at(14)) { this.set('hero', 'kick', 1); this.go('hero', X(-232), 2); this.zoom(.34, -5, 0, 14);
          this.arc({ x: X(-214), y: -186, rx: 262, ry: 176, rot: -16, a0: 205, a1: 8, d }, 128, 22, 0);
          this.arc({ x: X(-214), y: -196, rx: 196, ry: 128, rot: -16, a0: 170, a1: 14, d }, 74, 18, 0, { n: 18, lines: 10 }); }
        if (at(15)) { this.set('foe', 'head', 1); this.hit(X(28), -262, 112, .09, 15, 'ドガッ', { lx: -60 * d, ly: -150, size: 136, flash: 3, rot: -9 }); this.go('foe', X(150), 14); this.dust(X(10), 60, 26, d); }
        if (at(24)) { this.set('hero', 'kickEnd', 3); this.zoom(.12); }
        if (at(38)) this.set('hero', 'idle', 6);
        if (at(36)) this.set('foe', 'idle', 9);
        break;
      }
      case 'rush': {
        if (at(0)) { dash(X(-290), 6); }
        if (at(5)) { this.set('hero', 'jabWind', 2); this.zoom(.26, 2, 30 * d, -20); }
        if (f >= 10 && f < 50 && f % 5 === 0) {
          const i = (f - 10) / 5, R = rng(f), y = -286 + R() * 110; this.set('hero', i % 2 ? 'jabF' : 'jabN', 1);
          for (let k = 0; k < 3; k++) { const y0 = -300 + R() * 170, l = 150 + R() * 110; this.line([X(-250), lerp(y0, -238, .6)], [X(-230 + l), y0], 26 + R() * 18, 10, { n: 11, lines: 3, lead: 3 }); const s = 1 + R() * .5, an = Math.atan2(y0 + 238, l) / D * .4; this.add(5, (c) => { c.save(); c.translate(X(-230 + l), y0); c.scale(d, 1); fist(c, { ...this.S, flip: d }, this.S.hero, [0, 0], an, s * 1.2); c.restore(); }); }
          this.set('foe', i % 3 === 2 ? 'gut' : 'head', 2); this.go('foe', b.x + 5 * d, 3); this.go('hero', a.x + 5 * d, 3);
          this.hit(X(-10 + R() * 40), y, 34 + R() * 20, .012, 2, null, { shake: 5, life: 12 });
          if (i === 1) this.add(62, (c, p) => letters(c, this.S, 'ダダダダダ', X(-20), -470, 92, -7, this.S.ink === '#0e0d10' ? '#0e0d10' : this.S.ink, p, 5, [.8, .06]), 'back');
        }
        if (at(52)) { this.set('hero', 'jabWind', 2); this.zoom(.34, 0, 0, -20); }
        if (at(60)) { this.set('hero', 'jabN', 1); this.go('hero', a.x + 46 * d, 2); this.line([a.x - 120 * d, -226], [a.x + 300 * d, -244], 92, 16, { lead: 3 }); }
        if (at(61)) { this.set('foe', 'gut', 1); this.hit(a.x + 262 * d, -240, 98, .05, 12, 'バキッ', { size: 140, ly: -200, lx: 40 * d, flash: 2 }); this.go('foe', b.x + 150 * d, 14); this.dust(b.x, 60, 26, d); }
        if (at(72)) { this.set('hero', 'idle', 7); this.zoom(0); } if (at(76)) this.set('foe', 'idle', 8);
        break;
      }
      case 'rise': {
        if (at(0)) dash(X(-120), 6);
        if (at(5)) { this.set('hero', 'upWind', 2); this.zoom(.24, 3, 0, 40); this.dust(X(-120), 80, 24); }
        if (at(15)) { this.set('hero', 'up', 1); a.y = -30; this.go('hero', X(-96), 20, -170); this.zoom(.3, 6, 0, -60);
          this.arc({ x: X(-150), y: -300, rx: 176, ry: 262, rot: 8, a0: 118, a1: -62, d }, 116, 24, 0, {}); this.arc({ x: X(-160), y: -320, rx: 128, ry: 200, rot: 8, a0: 100, a1: -70, d }, 56, 20, 0, { n: 14 }); this.rock(X(-110), .8, 12); }
        if (at(16)) { this.set('foe', 'air', 1); this.hit(X(-22), -372, 100, .1, 14, 'ズドォン', { size: 132, lx: 150 * d, ly: 96, rot: -14, flash: 3 }); this.go('foe', X(110), 44, 0, 330); }
        if (at(36)) { this.set('hero', 'fall', 5); this.go('hero', X(-120), 14, 0); this.zoom(.0); }
        if (at(50)) { this.set('hero', 'land', 2); this.dust(X(-120), 60, 22); }
        if (at(60)) { this.set('foe', 'down', 2); this.dust(X(110), 120, 30); this.rock(X(110), .5, 9); this.shake = 12; }
        if (at(62)) this.set('hero', 'idle', 8); if (at(80)) this.set('foe', 'idle', 12);
        break;
      }
      case 'vanish': {
        if (at(0)) { this.set('foe', 'slamWind', 4); this.go('foe', hx + 210 * d, 10); this.zoom(.14, 3); this.set('hero', 'idle', 2); }
        if (at(18)) { this.ghost('hero', 24); a.hide = true; this.add(34, (c, p) => letters(c, this.S, 'シュン', hx - 120 * d, -430, 74, -6, '#fff', p, 3), 'back'); }
        if (at(20)) { this.set('foe', 'slam', 1); this.arc({ x: hx + 170 * d, y: -210, rx: 236, ry: 236, a0: 255, a1: 128, rot: 0, d }, 150, 20, 1); }
        if (at(21)) { this.hit(hx + 24 * d, -14, 86, 0, 7, 'ズン', { cold: 1, sl: 26, size: 96, ly: -130, lx: -120 * d, ry: .5 }); this.dust(hx, 130, 28); this.rock(hx, .8, 12); }
        if (at(36)) { a.hide = false; a.d = -d; a.x = hx + 356 * d; a.y = -140; this.set('hero', 'axeWind', 0); this.zoom(.02, -4, 40 * d, -6); this.ghost('hero', 1); const x = a.x; this.add(12, (c, p) => { c.globalAlpha = 1 - p; focus(c, x, -400, 190, this.S.ink, 8, 40); c.globalAlpha = 1; }, 'back'); }
        if (at(46)) { this.set('hero', 'axe', 1); this.go('hero', hx + 330 * d, 3, -84); this.arc({ x: hx + 370 * d, y: -294, rx: 236, ry: 262, rot: 0, a0: -118, a1: 48, d: -d }, 138, 24, 0, {}); }
        if (at(47)) { this.set('foe', 'down', 1); b.d = d; this.go('foe', hx + 214 * d, 2); this.hit(hx + 214 * d, -110, 124, .13, 17, 'ドゴォン', { size: 128, lx: -150 * d, ly: -300, flash: 3, ry: .6, rot: -8 }); this.rock(hx + 214 * d, 1.25, 24); this.dust(hx + 214 * d, 190, 34); this.crack(hx + 214 * d); }
        if (at(58)) { this.set('hero', 'fall', 4); this.go('hero', hx + 470 * d, 16, 0, 40); this.zoom(0); }
        if (at(74)) this.set('hero', 'land', 2); if (at(84)) this.set('hero', 'idle', 8); if (at(98)) this.set('foe', 'idle', 12);
        break;
      }
      case 'splash': {
        if (at(0)) { this.set('hero', 'charge', 3); this.meter = Math.max(0, this.meter - 3); this.dust(a.x, 120, 30); this.zoom(.3, 0, 0, -10); this.aura = this.fr; const x = a.x; for (let k = 0; k < 7; k++) this.add(22 + k * 6, (c, p, age) => { const g = (age % 14) / 14; smear(c, linePath([x + (k - 3) * 44, 10], [x + (k - 3) * 62, -300 - (k % 3) * 110], (k - 3) * 12), 58, this.S.hot, g, k * 9 + Math.floor(age / 14), { n: 12, lines: 4, ink: this.S.ink }); }, 'back'); }
        if (at(8)) this.add(50, (c, p) => letters(c, this.S, 'ゴゴゴ', a.x - 70 * d, -470, 104, 12, this.S.ink, p, 9, [.9, .3]), 'back');
        if (at(34)) this.cut = 1;
        if (at(98)) { this.cut = 0; this.set('hero', 'bigPunch', 1); a.x = X(-400); this.zoom(.06, -4, 90 * d, -10); this.beam(X(-90), -236, d); }
        if (at(99)) { this.set('foe', 'fly', 1); b.y = -96; b.x = X(150); this.hit(X(-10), -240, 200, .3, 22, 'ドッゴォォン', { size: 124, lx: -70 * d, ly: -205, rot: -7, flash: 4, sl: 74, life: 34, shake: 30 }); this.go('foe', X(560), 26, -90); this.rock(X(0), 1.3, 26); this.dust(X(-200), 200, 40, -d); }
        if (at(128)) { this.set('foe', 'down', 3); this.go('foe', X(600), 8, 0); } if (at(136)) { this.dust(X(600), 130, 30); this.rock(X(600), .6, 10); }
        if (at(134)) { this.set('hero', 'proud', 9); this.zoom(0); } if (at(172)) this.set('hero', 'idle', 9); if (at(168)) this.set('foe', 'idle', 14);
        break;
      }
    }
  }
  beam(x, y, d) { const s = ++this.seed, f = linePath([x - 40 * d, y], [x + 1500 * d, y - 30]); this.add(40, (c, p) => { const S = this.S, g = 1 - Math.max(0, (p - .55) / .45) ** 2;
      if (g <= 0) return; const h = 250 * g, R = rng(s + Math.floor(p * 12)), edge = (k, z) => { const T = [], B = []; for (let i = 0; i <= 26; i++) { const u = i / 26, q = h * k * Math.min(1, .28 + Math.sqrt(u) * 1.5) * .5; T.push(f(u, -(q + R() * 26 * z))); B.push(f(u, q + R() * 26 * z)); } return poly(T.concat(B.reverse())); };
      c.fillStyle = S.ink; c.fill(edge(1.22, 1.7)); c.fillStyle = S.hot[4]; c.fill(edge(1.08, 1.2)); c.fillStyle = S.hot[3]; c.fill(edge(.9, 1)); c.fillStyle = S.hot[2]; c.fill(edge(.74, .8)); c.fillStyle = S.hot[1]; c.fill(edge(.56, .6)); c.fillStyle = '#fff'; c.fill(edge(.42, .4));
      smear(c, (t, o) => f(1 - t, o * .9), h * 1.25, [S.hot[2], '#fff', S.ink, S.hot[3]], p * .6, s + Math.floor(p * 14), { n: 24, lines: 14, ink: S.ink, even: 1, layer: 'front' }); }, 'back'); }
  crack(x) { const s = ++this.seed; this.add(150, (c, p) => { const R = rng(s), g = p < .04 ? p / .04 : 1; c.globalAlpha = 1 - clamp((p - .7) / .3); for (let i = 0; i < 13; i++) { const a = R() * 6.28, l = (70 + R() * 170) * g, e = [x + Math.cos(a) * l, 8 + Math.sin(a) * l * .24 + 14]; pen(c, [[x, 14], [lerp(x, e[0], .5) + (R() - .5) * 26, lerp(14, e[1], .5) + (R() - .5) * 10], e], 9, this.S.ink, .05); } c.globalAlpha = 1; }, 'floor'); }

  step() {
    if (this.stop > 0) { this.stop--; this.shake *= .9; if (this.flash > 0) this.flash--; return; }
    this.fr++; if (this.flash > 0) this.flash--; this.shake *= .84; if (this.shake < .4) this.shake = 0;
    if (this.move) { this.script(); if (++this.mf > LEN[this.move]) { this.move = null; this.pressed = null; this.zoom(0); if (this.next) { const n = this.next; this.next = null; this.start(n); } } }
    else { this.idleFor++; const g = this.foe.x - this.hero.x, s = Math.sign(g) || 1; this.hero.d = s; this.foe.d = -s; const w = 390, e = (Math.abs(g) - w) * .05; if (Math.abs(e) > .3) { this.hero.x += clamp(e, -6, 6) * s; this.foe.x -= clamp(e, -5, 5) * s; } for (const a of [this.hero, this.foe]) if (a.to !== a.set.idle && a.to !== a.set.idle2) this.set(a === this.hero ? 'hero' : 'foe', 'idle', 6); if (this.fr % 34 === 0) { this.set('hero', this.hero.to === H.idle ? 'idle2' : 'idle', 26); } if (this.fr % 34 === 12) this.set('foe', this.foe.to === G.idle ? 'idle2' : 'idle', 28); if (this.refill) { this.foe.hp = 1; this.refill = false; } }
    this.time = Math.max(1, 87 - Math.floor(this.fr / 60) % 86);
    for (const a of [this.hero, this.foe]) {
      const x = a.x, y = a.y; if (a.path) { const p = a.path, u = clamp((this.fr - p.f0) / p.n), e = p.arc ? u : 1 - (1 - u) ** 2.4; a.x = lerp(p.x0, p.x1, e); a.y = lerp(p.y0, p.y1, e) - p.arc * 4 * u * (1 - u); if (u >= 1) a.path = null; }
      a.vx = lerp(a.vx, a.x - x, .5); a.vy = lerp(a.vy || 0, a.y - y, .5);
      const f = Math.floor((this.fr - a.f0) / 2) * 2, u = clamp((f + 1) / (a.b || .5)); a.pose = mix(a.from, a.to, 1 - (1 - u) ** 2); a.lag = Math.max(a.hp, a.lag - .006); if (a.hp > a.lag) a.lag = a.hp; this.sway(a);
    }
    this.fx = this.fx.filter(f => this.fr - f.born < f.life);
    const c = this.cam, g = Math.abs(this.foe.x - this.hero.x), m = (this.hero.x + this.foe.x) / 2, base = clamp(900 / (g + 560), .74, 1.0), q = this.push, k = this.move ? .22 : .08;
    c.x = lerp(c.x, m + q.x, k); c.z = lerp(c.z, base * (1 + q.z), k); c.r = lerp(c.r, q.r, k); c.y = lerp(c.y, -250 + q.y + Math.min(0, (this.hero.y + 60) * .2), k);
  }
  sway(a) { // scarf and sash ends
    const J = solve(a.pose, a.C), at = place(J, a.x, a.y, a.d), hero = a.C.id === 'hero', root = hero ? at(add(J.chest, J.f2, -20)) : at(add(J.hip, J.f1, -30)), n = hero ? 9 : 6, l = hero ? 25 : 19;
    if (!a.tails || Math.abs(a.tails[0][0][0] - root[0]) > 260) a.tails = [0, 1].map(j => Array.from({ length: n - j * 2 }, (_, i) => [root[0] - a.d * i * l, root[1] + i * 6 * (j + 1), 0, 0]));
    a.tails.forEach((t, j) => { t[0][0] = root[0]; t[0][1] = root[1] + j * 7; for (let i = 1; i < t.length; i++) { const p = t[i]; p[2] = p[2] * .8 - a.d * (hero ? 1.3 : .5) + Math.sin(this.fr * .11 + i * .8 + j * 2) * .5; p[3] = p[3] * .8 + (hero ? .5 : 1.4) + Math.cos(this.fr * .13 + i * .9 + j) * .9; const x = p[0], y = p[1]; p[0] += p[2]; p[1] += p[3]; const o = t[i - 1], dx = p[0] - o[0], dy = p[1] - o[1], r = Math.hypot(dx, dy) || 1; p[0] = o[0] + dx / r * l; p[1] = Math.min(-6 + a.y * 0, o[1] + dy / r * l); p[2] = clamp(p[0] - x, -30, 30) * .8; p[3] = clamp(p[1] - y, -30, 30) * .8; } });
  }

  draw(ctx, look, o = {}) {
    const L = LOOKS[look], c = this.cam, fl = this.flash > 0 && !o.calm; this.S = fl ? L.flash : L; const S = this.S, R = rng(Math.floor((this.fr + this.stop) / 2) + 3), sh = o.calm ? 0 : this.shake, sx = (R() - .5) * sh * 1.6, sy = (R() - .5) * sh * 1.6;
    const P = PLACES[look] || (PLACES[look] = makePlace(L));
    ctx.save(); ctx.beginPath(); ctx.rect(0, 0, W, H_); ctx.clip();
    const view = (k, f) => { const z = 1 + (c.z - 1) * k; ctx.save(); ctx.translate(W / 2 + sx * k, H_ * .5 + sy * k); ctx.rotate(c.r * D * k); ctx.scale(z, z); ctx.translate(-c.x * k, -(c.y + 0) * k - (GY - 360 - 250) * k); f(z); ctx.restore(); };
    const strip = (im, k, y, h) => view(k, () => { const x0 = c.x * k - 1300; for (let i = Math.floor(x0 / TILE); i * TILE < x0 + 2700; i++) ctx.drawImage(im, i * TILE, y, TILE + 1, h); });
    if (fl) { ctx.fillStyle = '#000'; ctx.fillRect(0, 0, W, H_); }
    else { ctx.drawImage(P.sky, 0, 0); strip(P.far, .18, -520, 640); strip(P.mid, .42, -590, 700); }
    // the lines a hit pulls in from the edges of the page
    const s2 = p => { const z = c.z, a = c.r * D, x = (p[0] - c.x) * z, y = (p[1] - c.y - (GY - 610)) * z; return [W / 2 + x * Math.cos(a) - y * Math.sin(a) + sx, H_ / 2 + x * Math.sin(a) + y * Math.cos(a) + sy]; };
    if (!fl) strip(P.floor, 1, -26, 420);
    if (this.spot && (this.stop > 3 || fl) && this.shake > 6) { const q = s2(this.spot); focus(ctx, q[0], q[1], 330, fl ? '#fff' : S.ink, this.fr + (this.stop >> 2), fl ? 110 : 84); }
    const layer = n => this.fx.forEach(f => { if (f.layer === n) { ctx.save(); f.draw(ctx, (this.fr - f.born) / f.life, this.fr - f.born); ctx.restore(); } });
    view(1, () => {
      if (!fl) for (const a of [this.foe, this.hero]) if (!a.hide) { ctx.fillStyle = L.id === 'ink' ? '#0e0d10' : '#5a2f4a'; ctx.beginPath(); ctx.ellipse(a.x, 6, (a === this.foe ? 150 : 118) * clamp(1 + a.y / 600, .4, 1), 13 * clamp(1 + a.y / 600, .4, 1), 0, 0, 7); ctx.fill(); }
      layer('floor'); layer('back');
      const m = this.move, order = [this.foe, this.hero];
      for (const a of order) { if (a === this.hero) layer('mid'); if (!a.hide && a.pose) fighter(ctx, S, a.C, a.pose, a.x, a.y, a.d, { v: [clamp(a.vx * .9, -26, 26), clamp((a.vy || 0) * .9, -20, 20)], tails: a.tails && a.tails.map(t => t.map(p => [p[0], p[1]])) }); }
      layer('front'); layer('top');
    });
    if (this.cut) this.panels(ctx, L, (this.mf - 34));
    if (!o.bare && !this.cut) hud(ctx, L, this);
    ctx.restore();
  }
  // the page splits into panels just before the splash page
  panels(ctx, S, f) {
    const K = S.ink, q = (a, n = 7) => 1 - (1 - clamp((f - a) / n)) ** 3, out = f > 56 ? (f - 56) / 8 : 0; ctx.save(); ctx.globalAlpha = 1; ctx.fillStyle = K; ctx.globalAlpha = .82 * q(0); ctx.fillRect(0, 0, W, H_); ctx.globalAlpha = 1;
    const box = (pts, dx, dy, u, fn) => { if (u <= 0) return; ctx.save(); ctx.translate(dx * (1 - u), dy * (1 - u)); const p = poly(pts); ctx.fillStyle = S.paper; ctx.lineJoin = 'miter'; ctx.strokeStyle = S.paper; ctx.lineWidth = 22; ctx.stroke(p); ctx.strokeStyle = K; ctx.lineWidth = 9; ctx.stroke(p); ctx.save(); ctx.clip(p); fn(); ctx.restore(); ctx.restore(); };
    const sp = Math.floor(f / 3);
    box([[24, 24], [1256, 24], [1256, 214], [24, 300]], -1300, 0, q(0), () => { ctx.fillStyle = S.id === 'ink' ? '#fff' : '#ff9a16'; ctx.fillRect(0, 0, W, 320); dashLines(ctx, K, sp, 40, W, 320); eyes(ctx, S, 690 + f * .8, 152, 3.3); });
    box([[24, 334], [640, 291], [560, 696], [24, 696]], -200, 760, q(14), () => { ctx.fillStyle = S.red; ctx.fillRect(0, 280, 700, 440); focus(ctx, 320, 520, 170, K, sp, 70); const s = 9.2 + f * .03; ctx.save(); ctx.translate(250 + (sp % 2) * 4, 508); fist(ctx, { ...S, lw: 1.1, flip: 1 }, S.hero, [0, 0], -9, s); ctx.restore(); smear(ctx, linePath([330, 760], [600, 250], 60), 120, S.hot, (f % 12) / 14, sp, { n: 16, ink: K }); });
    box([[676, 288], [1256, 247], [1256, 696], [596, 696]], 900, 300, q(27), () => { ctx.fillStyle = S.id === 'ink' ? K : '#2a1690'; ctx.fillRect(560, 230, 720, 480); focus(ctx, 930, 480, 210, S.id === 'ink' ? '#fff' : '#62dcff', sp, 80); ctx.save(); ctx.translate(900 + (R2(sp) - .5) * 9, 650); ctx.scale(-4.4, 4.4); dots(4.4); foeHead(ctx, { ...S, lw: 1.1, flip: -1 }, S.foe, 'shout', [0, 0]); dots(1); ctx.restore(); });
    if (out > 0) { ctx.globalAlpha = clamp(out); ctx.fillStyle = '#fff'; ctx.fillRect(0, 0, W, H_); }
    ctx.restore();
  }
}
const R2 = s => rng(s)();
const PLACES = {};
function eyes(ctx, S, x, y, s) { // the hero, close
  const c = S.hero, K = S.ink; ctx.save(); ctx.translate(x, y); ctx.scale(s, s); dots(s);
  part(ctx, { ...S, lw: 1.4, flip: 1 }, poly([[-190, -70], [118, -70], [122, -14], [112, 10], [124, 40], [110, 90], [-190, 90]]), c.skin, { sx: 26, sy: 0 });
  const eye = (x, w) => { const e = poly([[x - w * .52, -13], [x - w * .1, -9], [x + w * .5, 3], [x + w * .42, 12], [x - w * .05, 16], [x - w * .42, 9]]); ctx.fillStyle = '#fff'; ctx.fill(e); ctx.save(); ctx.clip(e); ctx.fillStyle = K; ctx.beginPath(); ctx.ellipse(x + w * .08, 1, w * .24, 14.5, 0, 0, 7); ctx.fill(); ctx.fillStyle = c.iris; ctx.beginPath(); ctx.ellipse(x + w * .08, 1, w * .205, 12.5, 0, 0, 7); ctx.fill(); ctx.fillStyle = K; ctx.beginPath(); ctx.arc(x + w * .08, 0, w * .08, 0, 7); ctx.fill(); ctx.fillStyle = '#fff'; ctx.beginPath(); ctx.arc(x + w * .17, -4, w * .06, 0, 7); ctx.fill(); ctx.restore();
    pen(ctx, [[x - w * .72, -17], [x - w * .1, -11], [x + w * .6, 4]], 9, K, .2); pen(ctx, [[x - w * .4, 12], [x, 18], [x + w * .4, 14]], 2.6, K); pen(ctx, [[x - w * .4, 22], [x, 26], [x + w * .3, 24]], 1.6, K); };
  eye(-22, 70); eye(74, 48);
  pen(ctx, [[-92, -44], [-30, -34], [22, -7]], 14, K, .25); pen(ctx, [[116, -34], [84, -24], [42, -5]], 12, K, .3); pen(ctx, [[28, -20], [32, -6], [27, 6]], 2.6, K); pen(ctx, [[37, -18], [36, -6], [40, 4]], 2.2, K);
  part(ctx, { ...S, lw: 1.4, flip: 1 }, poly([[4, 24], [112, 18], [114, 36], [6, 44]]), c.wrap, { sx: 0, sy: 4 }); for (const q of [18, 34, 50, 66, 82, 98]) pen(ctx, [[q, 25], [q + 2, 33], [q, 41]], 1.4, K);
  part(ctx, { ...S, lw: 1.4, flip: 1 }, spikes([[-210, -90], [-210, 80], [-150, 60], [-122, 96], [-112, -10], [-74, 20], [-70, -40], [-24, -8], [-14, -50], [34, -20], [40, -56], [84, -30], [92, -60], [140, 6], [130, -90]], [0, 0]), c.hair, { sx: 9, sy: 12, in: () => { for (const l of [[[-150, -60], [-140, 0], [-124, 60]], [[-100, -60], [-92, -30], [-78, 4]], [[-40, -70], [-34, -44], [-26, -18]], [[20, -70], [24, -50], [32, -30]]]) pen(ctx, l, 2.6, K); } });
  dots(1); ctx.restore();
}

// ---- what is on screen ---------------------------------------------------------
const F1 = '"Reggae One","Dela Gothic One",sans-serif';
function hud(ctx, S, g) {
  const K = S.ink, P = S.paper, txt = (s, x, y, z, o = {}) => { ctx.font = `${z}px ${o.f || F1}`; ctx.textAlign = o.a || 'left'; ctx.textBaseline = 'alphabetic'; ctx.lineJoin = 'round'; if (o.w !== 0) { ctx.strokeStyle = o.sc || K; ctx.lineWidth = o.w || 8; ctx.strokeText(s, x, y); } ctx.fillStyle = o.c || '#fff'; ctx.fillText(s, x, y); };
  const side = (m, a, col, name, wins) => {
    ctx.save(); if (m) { ctx.translate(W, 0); ctx.scale(-1, 1); }
    const bar = (x0, x1, y, h) => poly([[x0 + h * .5, y], [x1 + h * .5, y], [x1, y + h], [x0, y + h]]), x0 = 128, x1 = 540, y = 40, h = 30;
    ctx.fillStyle = K; ctx.fill(bar(x0 - 10, x1 + 10, y - 8, h + 16)); ctx.fillStyle = P; ctx.fill(bar(x0, x1, y, h));
    const at = v => lerp(x1, x0, clamp(v)); // drains toward the portrait
    ctx.save(); ctx.clip(bar(x0, x1, y, h)); ctx.fillStyle = S.id === 'ink' ? '#a9a9a9' : '#ffd22e'; ctx.fill(bar(x0, lerp(x0, x1, clamp(a.lag)), y, h)); const e = lerp(x0, x1, clamp(a.hp)), R = rng(5), t = [[x0, y - 2]]; for (let i = 0; i <= 8; i++) t.push([e + 14 - i * 1.8 + (i % 2 ? 11 : -5) * (a.hp > .99 ? 0 : 1) + (a.hp > .99 ? 20 : 0), y - 2 + i * 4.4]); t.push([x0 - 20, y + h + 3], [x0 - 20, y - 2]); ctx.fillStyle = col; ctx.fill(poly(t)); ctx.fillStyle = 'rgba(255,255,255,.85)'; for (let i = 0; i < 5; i++) { const l = 60 + R() * 120, q = x0 + R() * 300; if (q + l < e) ctx.fill(poly([[q, y + 6 + i * 1.6], [q + l * .6, y + 4 + i * 1.6], [q + l, y + 6 + i * 1.6], [q + l * .5, y + 7 + i * 1.6]])); } ctx.restore();
    // portrait panel
    const f = poly([[22, 18], [128, 18], [104, 122], [22, 122]]); ctx.lineJoin = 'miter'; ctx.strokeStyle = P; ctx.lineWidth = 14; ctx.stroke(f); ctx.strokeStyle = K; ctx.lineWidth = 7; ctx.stroke(f); ctx.fillStyle = col; ctx.fill(f); ctx.save(); ctx.clip(f); focus(ctx, 70, 72, 34, K, 3, 34); ctx.translate(m ? 58 : 62, m ? 124 : 128); const s = m ? 1.08 : 1.2; ctx.scale(s, s); (m ? foeHead : heroHead)(ctx, { ...S, lw: 2, flip: m ? -1 : 1 }, S[m ? 'foe' : 'hero'], a.pose?.face === 'hurt' ? 'hurt' : 'set', [0, 0]); ctx.restore();
    for (let i = 0; i < 2; i++) { const c = poly([[486 - i * 40, 88], [502 - i * 40, 80], [518 - i * 40, 88], [502 - i * 40, 108]].map(q => [q[0], q[1] + 2])); ctx.lineWidth = 8; ctx.strokeStyle = K; ctx.stroke(c); ctx.fillStyle = i < wins ? col : P; ctx.fill(c); }
    ctx.restore(); txt(name, m ? W - 132 : 132, 110, 30, { a: m ? 'right' : 'left' });
  };
  side(0, g.hero, S.red, 'Rai', 1); side(1, g.foe, S.blue, 'Gozu', 1);
  // the clock sits in a shout balloon
  ctx.save(); ctx.translate(W / 2, 64); const R = rng(12), b = []; for (let i = 0; i < 32; i++) { const a = i / 32 * 6.283, r = i % 2 ? 1 : 1.32 + R() * .2; b.push([Math.cos(a) * 58 * r, Math.sin(a) * 36 * r]); } ctx.fillStyle = '#fff'; ctx.strokeStyle = K; ctx.lineWidth = 7; ctx.lineJoin = 'miter'; ctx.stroke(poly(b)); ctx.fill(poly(b)); ctx.restore(); txt(g.time, W / 2, 84, 54, { a: 'center', c: K, w: 0, f: JP });
  // hits
  if (g.combo > 1 && g.fr - g.comboAt < 90 && !g.cut) { const u = g.fr - g.comboAt, k = u < 6 ? 1.35 - u * .058 : 1; ctx.save(); ctx.translate(64, 270); ctx.rotate(-.1); ctx.transform(1, 0, -.16, 1, 0, 0); ctx.scale(k, k); txt(g.combo, 0, 0, 120, { c: S.red, w: 22, f: JP }); txt(g.combo, 0, 0, 120, { c: S.red, w: 9, sc: '#fff', f: JP }); txt('hits', g.combo > 9 ? 176 : 92, 0, 44, { w: 11 }); ctx.restore(); }
  // meter
  if (!g.cut) { txt(Math.floor(g.meter + .001), 34, 688, 76, { c: S.red, w: 18, f: JP }); txt(Math.floor(g.meter + .001), 34, 688, 76, { c: S.red, w: 7, sc: '#fff', f: JP }); for (let i = 0; i < 3; i++) { const x = 104 + i * 92, p = u => poly([[x + 10, 662], [x + 10 + 82 * u, 662], [x + 82 * u, 684], [x, 684]]); ctx.lineJoin = 'miter'; ctx.strokeStyle = K; ctx.lineWidth = 11; ctx.stroke(p(1)); ctx.fillStyle = P; ctx.fill(p(1)); const u = clamp(g.meter - i); if (u > 0) { ctx.fillStyle = u >= 1 ? S.red : (S.id === 'ink' ? '#8d8d92' : '#ff9a16'); ctx.fill(p(u)); } }
    // moves, bottom right
    const n = MOVES.length, w = 104, gap = 8; MOVES.forEach((m, i) => { const x = W - 24 - (n - i) * (w + gap) + gap, y = 636, on = g.pressed === m.id, q = poly([[x + 8, y], [x + w, y], [x + w - 8, y + 58], [x, y + 58]]); ctx.lineJoin = 'miter'; ctx.strokeStyle = K; ctx.lineWidth = 8; ctx.stroke(q); ctx.fillStyle = on ? S.red : P; ctx.fill(q); txt(m.key, x + w / 2, y + 30, 28, { a: 'center', c: on ? '#fff' : K, w: 0, f: JP }); txt(m.name, x + w / 2, y + 50, 16, { a: 'center', c: on ? '#fff' : K, w: 0 }); }); }
}
