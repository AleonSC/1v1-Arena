// The rules, and a bot for each side. No drawing in here: view.js and hud.js look at a Game and at what it leaves in `ev`.
(function (root) {
  const H = typeof module !== 'undefined' ? require('./house.js') : root.HOUSE;
  const { ROOMS, DOORS, EXIT, THINGS, SPOTS, KEYROOMS, CAMS } = H;
  // ---- the numbers to play with
  const RULE = { time: 270, hp: 100, ammo: 8, box: 4, boxes: 4, tonics: 2, tonic: 45, walk: 1.7, run: 3.1, search: 1.7, door: 1.5, shot: .62, dread: 4, max: 10, every: 3.6, perKey: .14, candle: 30, perRoom: 3, lock: 12, dark: 16, angle: 7, hop: .45, exit: 2.6 };
  // what the house can play: price in dread, seconds until that one is back
  const CARDS = [
    { id: 'butler', n: 'Butler', cost: 2, cd: 7, t: 'foe', d: 'Slow. Grabs.' },
    { id: 'hound', n: 'Hound', cost: 3, cd: 12, t: 'foe', d: 'Fast, frail. Lunges.' },
    { id: 'cook', n: 'Cook', cost: 7, cd: 45, t: 'foe', d: 'Follows through doors.' },
    { id: 'snare', n: 'Snare', cost: 2, cd: 9, t: 'trap', d: 'Holds them in place.' },
    { id: 'gift', n: 'Gift', cost: 2, cd: 15, t: 'trap', d: 'Glints like a key. Bites.' },
    { id: 'lock', n: 'Lock', cost: 2, cd: 13, t: 'door', d: 'Bolts a door, 12 s.' },
    { id: 'dark', n: 'Lights out', cost: 3, cd: 24, t: 'now', d: 'This room, 16 s.' },
    { id: 'angle', n: 'New angle', cost: 1, cd: 9, t: 'now', d: 'They see your shot, 7 s.' },
  ];
  const FOES = {
    butler: { hp: 3, v: 1.15, dmg: 20, reach: 1, wind: .55, rest: 1.5, rise: 1.7 },
    hound: { hp: 2, v: 3.5, dmg: 16, reach: 1.5, wind: .42, rest: 1.7, rise: 1.5 },
    cook: { hp: 10, v: 1.45, dmg: 34, reach: 1.35, wind: .8, rest: 2, rise: 2.8 },
  };
  const R = .28, CELL = .25, dist = (a, b) => Math.hypot(a.x - b.x, a.z - b.z), turnTo = (a, b, m) => { let d = Math.atan2(Math.sin(b - a), Math.cos(b - a)); return a + Math.max(-m, Math.min(m, d)); }, angOff = (a, b) => Math.abs(Math.atan2(Math.sin(a - b), Math.cos(a - b)));
  const rnd = s => () => { s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const other = (d, r) => d.a === r ? d.b : d.a;
  const doorsOf = {}; for (const r in ROOMS) doorsOf[r] = DOORS.filter(d => d.a === r || d.b === r);
  // where you stand at a door, inside room r, and which way you then look (into the room)
  const at = (d, r, far = .55) => { const s = d.a === r ? -1 : 1; return d.v ? { x: d.x + s * far, z: d.z, a: s * Math.PI / 2 } : { x: d.x, z: d.z + s * far, a: s > 0 ? 0 : Math.PI }; };
  const solid = {}; for (const r in ROOMS) solid[r] = THINGS[r].filter(f => !f.soft).map(f => ({ x0: f.x - f.w / 2, x1: f.x + f.w / 2, z0: f.z - f.d / 2, z1: f.z + f.d / 2, h: f.h }));
  const free = (r, x, z, m = R) => { const q = ROOMS[r]; return x > q.x + m && x < q.x + q.w - m && z > q.z + m && z < q.z + q.d - m && !solid[r].some(b => x > b.x0 - m && x < b.x1 + m && z > b.z0 - m && z < b.z1 + m); };
  function push(r, p, m = R) {
    for (const b of solid[r]) { const cx = Math.max(b.x0, Math.min(b.x1, p.x)), cz = Math.max(b.z0, Math.min(b.z1, p.z)), dx = p.x - cx, dz = p.z - cz, l = Math.hypot(dx, dz);
      if (l >= m) continue;
      if (l > 1e-6) { p.x = cx + dx / l * m; p.z = cz + dz / l * m; } else { const e = [[p.x - b.x0, -1, 0], [b.x1 - p.x, 1, 0], [p.z - b.z0, 0, -1], [b.z1 - p.z, 0, 1]].sort((a, b) => a[0] - b[0])[0]; p.x += e[1] * (e[0] + m); p.z += e[2] * (e[0] + m); } }
    const q = ROOMS[r]; p.x = Math.max(q.x + m, Math.min(q.x + q.w - m, p.x)); p.z = Math.max(q.z + m, Math.min(q.z + q.d - m, p.z));
  }
  // is anything taller than h in between?
  const clear = (r, a, b, m = 0, h = 0) => { const n = Math.ceil(dist(a, b) / .15); for (let i = 1; i < n; i++) { const x = a.x + (b.x - a.x) * i / n, z = a.z + (b.z - a.z) * i / n; if (solid[r].some(s => s.h > h && x > s.x0 - m && x < s.x1 + m && z > s.z0 - m && z < s.z1 + m)) return false; } return true; };
  // the way there: the next point to walk to
  const grids = {}; for (const r in ROOMS) { const q = ROOMS[r], w = Math.round(q.w / CELL), d = Math.round(q.d / CELL), g = new Uint8Array(w * d); for (let j = 0; j < d; j++) for (let i = 0; i < w; i++) g[j * w + i] = free(r, q.x + (i + .5) * CELL, q.z + (j + .5) * CELL, R - .03) ? 1 : 0; grids[r] = { w, d, g }; }
  function way(r, a, b) {
    if (clear(r, a, b, R - .02)) return b;
    const q = ROOMS[r], { w, d, g } = grids[r], cell = p => { let i = Math.max(0, Math.min(w - 1, (p.x - q.x) / CELL | 0)), j = Math.max(0, Math.min(d - 1, (p.z - q.z) / CELL | 0)); if (!g[j * w + i]) { let best = 1e9, k = 0; for (let y = 0; y < d; y++) for (let x = 0; x < w; x++) if (g[y * w + x]) { const l = (x - i) ** 2 + (y - j) ** 2; if (l < best) { best = l; k = y * w + x; } } return k; } return j * w + i; };
    const s = cell(a), e = cell(b), D = new Int16Array(w * d).fill(-1), Q = [e]; D[e] = 0;
    for (let h = 0; h < Q.length; h++) { const c = Q[h]; if (c === s) break; const i = c % w, j = c / w | 0; for (const [x, y] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = i + x, Y = j + y; if (X < 0 || Y < 0 || X >= w || Y >= d) continue; const n = Y * w + X; if (g[n] && D[n] < 0) { D[n] = D[c] + 1; Q.push(n); } } }
    if (D[s] < 0) return b;
    let c = s, far = b; const mid = c => ({ x: q.x + (c % w + .5) * CELL, z: q.z + ((c / w | 0) + .5) * CELL });
    for (let k = 0; k < 14 && c !== e; k++) { const i = c % w, j = c / w | 0; let n = -1; for (const [x, y] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = i + x, Y = j + y; if (X >= 0 && Y >= 0 && X < w && Y < d && D[Y * w + X] === D[c] - 1) { n = Y * w + X; break; } } if (n < 0) break; c = n; const m = mid(c); if (k < 2 || clear(r, a, m, R - .03)) far = m; else break; }
    return far;
  }
  // first door from room a on the way to room b
  function route(a, b, ok = () => true) { const from = { [a]: null }, Q = [a]; for (const r of Q) { if (r === b) break; for (const d of doorsOf[r]) { const n = other(d, r); if (!(n in from) && ok(d, n)) { from[n] = [r, d]; Q.push(n); } } } if (!(b in from)) return null; let n = b, d = null, l = 0; while (from[n]) { [n, d] = from[n]; l++; } return { door: d, l }; }
  // the cameras: does camera c show the point (x, y, z)? Worked out for a 4:3 picture, and a little beyond it
  function inShot(c, x, z, y = .9, wide = 1.34) {
    const f = [c.a[0] - c.p[0], c.a[1] - c.p[1], c.a[2] - c.p[2]], l = Math.hypot(...f).valueOf(); f.forEach((v, i) => f[i] = v / l); const s = Math.hypot(f[0], f[2]), r = [-f[2] / s, 0, f[0] / s], u = [r[1] * f[2] - r[2] * f[1], r[2] * f[0] - r[0] * f[2], r[0] * f[1] - r[1] * f[0]];
    const p = [x - c.p[0], y - c.p[1], z - c.p[2]], k = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], w = k(p, f), t = Math.tan(c.fov * Math.PI / 360); return w > .2 && Math.abs(k(p, u)) < w * t && Math.abs(k(p, r)) < w * t * wide;
  }
  const shotFor = (r, p, now) => { const cs = CAMS[r], inn = (z, m) => p.x > z[0] - m && p.x < z[2] + m && p.z > z[1] - m && p.z < z[3] + m; if (now != null && cs[now] && cs[now].zone && inn(cs[now].zone, .3)) return now; if (now != null && cs[now] && !cs[now].zone && !cs.some(c => c.zone && inn(c.zone, -.3))) return now; const i = cs.findIndex(c => !c.zone || inn(c.zone, 0)); return i < 0 ? cs.length - 1 : i; };

  class Game {
    constructor(seed = 1) {
      this.rnd = rnd(seed); this.t = 0; this.left = RULE.time; this.over = null; this.ev = []; this.n = 1;
      this.locks = DOORS.map(() => 0); this.dark = {}; this.foes = []; this.traps = []; this.candle = RULE.candle; this.seen = { hall: 1 };
      this.guest = { x: 14, z: 19.2, a: Math.PI, room: 'hall', cam: 0, hp: RULE.hp, ammo: RULE.ammo, tonics: 0, keys: [], go: null, aim: 0, cd: 0, act: null, hurt: 0, held: 0, v: 0, step: 0, force: null, out: 0, dead: 0 };
      this.house = { room: 'hall', cam: 0, hop: 0, dread: RULE.dread, cd: {}, bell: { room: 'hall', t: 0 }, dot: { x: 14, z: 19.2, t: 0 } };
      const mix = a => { a = a.slice(); for (let i = a.length - 1; i > 0; i--) { const j = this.rnd() * (i + 1) | 0;[a[i], a[j]] = [a[j], a[i]]; } return a; };
      const all = mix(Object.keys(SPOTS).flatMap(r => SPOTS[r].map(p => ({ room: r, x: p[0], y: p[2], z: p[1] })))), take = ok => all.splice(all.findIndex(ok), 1)[0];
      // every spot glints the same: three keys, some rounds and tonics, and the rest is dust
      this.items = mix(KEYROOMS).slice(0, 3).map((r, i) => ({ k: 'key', i, ...take(s => s.room === r) }));
      for (let i = 0; i < RULE.boxes; i++) this.items.push({ k: 'ammo', ...take(s => s.room !== 'hall') }); for (let i = 0; i < RULE.tonics; i++) this.items.push({ k: 'tonic', ...take(s => s.room !== 'hall') });
      for (const s of all) this.items.push({ k: 'dust', ...s });
      this.items.forEach(i => i.id = this.n++);
    }
    say(k, o = {}) { this.ev.push({ k, t: this.t, ...o }); }
    get watched() { const g = this.guest, h = this.house; return !g.go && h.room === g.room && h.hop <= 0; }
    lit(r) { return !(this.dark[r] > 0); }
    get rate() { return (1 + RULE.perKey * this.guest.keys.length) / RULE.every; }
    // ---- the house
    look(room, cam = 0) { const h = this.house; if (this.over) return; if (room !== h.room) { h.hop = RULE.hop; this.say('hop', { room }); } h.room = room; h.cam = (cam % CAMS[room].length + CAMS[room].length) % CAMS[room].length; }
    // why not? '' when it's fine
    why(id, x, z) {
      const c = CARDS.find(c => c.id === id), h = this.house, r = h.room, g = this.guest, here = g.room === r && !g.go;
      if (h.hop > 0) return 'On the way'; if (h.cd[id] > 0) return 'Not back yet'; if (h.dread < c.cost) return 'Not enough dread';
      if (ROOMS[r].safe && this.candle > 0) return 'The candle still burns';
      if (id === 'dark') return this.lit(r) ? '' : 'Already dark'; if (id === 'angle') return !here ? 'They aren\'t in here' : CAMS[r].length < 2 ? 'Only one angle here' : g.cam === h.cam ? 'They see this one already' : '';
      if (x == null) return 'Point at the floor'; if (id === 'lock') { const d = this.doorNear(r, x, z); return !d ? 'Point at a door' : this.locks[d.id] > 0 ? 'Already bolted' : ''; }
      if (!free(r, x, z, c.t === 'trap' ? .2 : R)) return 'No room there'; if (here && inShot(CAMS[r][g.cam], x, z, c.t === 'trap' ? .05 : .9)) return 'They\'d see it'; if (here && dist(g, { x, z }) < 1.6) return 'Too close to them';
      if (c.t === 'foe' && this.foes.filter(f => f.room === r).length >= RULE.perRoom) return 'Full house'; if (id === 'cook' && this.foes.some(f => f.k === 'cook')) return 'There\'s only one';
      if (c.t === 'trap' && (this.traps.some(t => t.room === r && dist(t, { x, z }) < .9) || doorsOf[r].some(d => dist(at(d, r), { x, z }) < .7))) return 'Too tight'; return '';
    }
    doorNear(r, x, z) { let best = null, l = 1.3; for (const d of doorsOf[r]) { const q = dist(d, { x, z }); if (q < l) { l = q; best = d; } } return best; }
    play(id, x, z) {
      if (this.over || this.why(id, x, z)) return false; const c = CARDS.find(c => c.id === id), h = this.house, room = h.room, g = this.guest; h.dread -= c.cost; h.cd[id] = c.cd;
      if (c.t === 'foe') { const f = FOES[id]; this.foes.push({ id: this.n++, k: id, room, x, z, a: this.rnd() * 6.28, hp: f.hp, s: 'rise', t: f.rise, v: 0, step: 0, hurt: 0 }); }
      if (c.t === 'trap') this.traps.push({ id: this.n++, k: id, room, x, z, fool: this.rnd() < .55 });
      if (id === 'lock') this.locks[this.doorNear(room, x, z).id] = RULE.lock; if (id === 'dark') this.dark[room] = RULE.dark; if (id === 'angle') { g.force = { i: h.cam, t: RULE.angle }; g.cam = h.cam; }
      this.say('play', { id, room, x, z }); return true;
    }
    // ---- the guest
    near() { // what the use key would do
      const g = this.guest; if (g.go || g.act || this.over) return null; const it = this.items.filter(i => i.room === g.room && dist(i, g) < 1.05).sort((a, b) => dist(a, g) - dist(b, g))[0]; if (it) return { k: 'item', it };
      const gift = this.traps.find(t => t.k === 'gift' && t.room === g.room && dist(t, g) < 1.05); if (gift) return { k: 'gift', it: gift }; const sn = this.traps.find(t => t.k === 'snare' && t.room === g.room && dist(t, g) < 1.3); if (sn) return { k: 'snare', it: sn };
      if (g.room === EXIT.room && dist(g, EXIT) < 1.15) return { k: 'exit' }; for (const d of doorsOf[g.room]) if (dist(g, at(d, g.room, .3)) < .85) return { k: 'door', d, to: other(d, g.room) }; return null;
    }
    use() {
      const g = this.guest; if (g.held > 0) { g.held -= .32; this.say('tug'); return; } const n = this.near(); if (!n || g.cd > .4) return;
      if (n.k === 'item' || n.k === 'gift') { g.act = { k: 'search', t: n.k === 'gift' ? .5 : RULE.search, it: n.it }; g.a = Math.atan2(n.it.x - g.x, n.it.z - g.z); this.say('search'); }
      if (n.k === 'snare') g.act = { k: 'disarm', t: 1.1, it: n.it };
      if (n.k === 'door') { if (this.locks[n.d.id] > 0) { this.say('rattle', { d: n.d }); g.cd = .45; } else { g.go = { d: n.d, to: n.to, t: RULE.door }; g.v = 0; this.say('door', { d: n.d, from: g.room, to: n.to }); } }
      if (n.k === 'exit') { if (g.keys.length < 3) { this.say('shut', { n: 3 - g.keys.length }); g.cd = .45; } else { g.act = { k: 'exit', t: RULE.exit }; this.say('exit'); } }
    }
    found(it) {
      const g = this.guest; if (it.k === 'gift') { this.traps.splice(this.traps.indexOf(it), 1); this.say('bite', { x: it.x, z: it.z }); this.harm(22, it); return; }
      this.items.splice(this.items.indexOf(it), 1); if (it.k === 'key') g.keys.push(it.i); if (it.k === 'ammo') g.ammo += RULE.box; if (it.k === 'tonic') g.tonics++; this.say('take', { it });
    }
    drink() { const g = this.guest; if (g.tonics && g.hp < RULE.hp && !g.act && !g.go) { g.tonics--; g.hp = Math.min(RULE.hp, g.hp + RULE.tonic); g.act = { k: 'drink', t: .9 }; this.say('drink'); } }
    harm(n, from) { const g = this.guest; if (this.over || g.hurt > 0) return; g.hp -= n; g.hurt = 1.3; g.act = { k: 'hurt', t: .5 }; const l = dist(g, from) || 1; g.x += (g.x - from.x) / l * .35; g.z += (g.z - from.z) / l * .35; push(g.room, g); this.say('hurt', { n }); if (g.hp <= 0) { g.hp = 0; g.act = { k: 'dead', t: 99 }; this.end('house', 'dead'); } }
    fire() {
      const g = this.guest; if (g.aim < .9 || g.cd > 0 || g.act) return; const inn = (o, w, l) => o.room === g.room && dist(o, g) < l && (dist(o, g) < .7 || angOff(Math.atan2(o.x - g.x, o.z - g.z), g.a) < w);
      if (!g.ammo) { g.cd = .8; this.say('shove'); for (const f of this.foes) if (f.s !== 'dead' && inn(f, .9, 1.35)) this.hit(f, .5, 1); return; }
      g.ammo--; g.cd = RULE.shot; this.heard(1); this.say('shot', { x: g.x, z: g.z }); const all = [...this.foes.filter(f => f.s !== 'dead' && f.s !== 'rise'), ...this.traps.filter(t => t.k === 'gift')].filter(o => inn(o, .2 + .3 / Math.max(.6, dist(o, g)), 11) && clear(g.room, g, o, 0, 1.1)).sort((a, b) => dist(a, g) - dist(b, g)), o = all[0];
      if (o && o.hp) this.hit(o, 1, .35); else if (o) { this.traps.splice(this.traps.indexOf(o), 1); this.say('pop', { x: o.x, z: o.z }); }
    }
    hit(f, n, back) { f.hp -= n; f.hurt = .3; const g = this.guest, l = dist(f, g) || 1; if (f.k === 'cook') back *= .3; f.x += (f.x - g.x) / l * back; f.z += (f.z - g.z) / l * back; push(f.room, f); if (f.k !== 'cook' || back > .2) { f.s = 'rest'; f.t = back > .2 ? 1 : .35; } this.say('hit', { id: f.id, x: f.x, z: f.z }); if (f.hp <= 0) { f.s = 'dead'; f.t = 2.2; this.say('fall', { f: f.k, x: f.x, z: f.z }); } }
    heard(loud) { const g = this.guest; if (!g.go) this.house.dot = { x: g.x, z: g.z, t: this.t }; }
    end(who, how) { if (!this.over) { this.over = { who, how, t: this.t }; this.say('over', { who, how }); } }
    // ---- a thirtieth of a second. inp: turn, go (by your own heading) or mx, mz (across the floor), run, aim; and once: fire, use, drink
    step(dt, inp = {}) {
      this.t += dt; const g = this.guest, h = this.house; if (this.over) { for (const f of this.foes) if (f.s !== 'dead') f.v = 0; return; }
      this.left -= dt; if (this.left <= 0) { this.left = 0; g.act = { k: 'dead', t: 99 }; this.end('house', 'midnight'); return; }
      h.dread = Math.min(RULE.max, h.dread + dt * this.rate); h.hop = Math.max(0, h.hop - dt); for (const k in h.cd) h.cd[k] = Math.max(0, h.cd[k] - dt); this.locks = this.locks.map(l => Math.max(0, l - dt)); for (const r in this.dark) this.dark[r] -= dt;
      for (const k of ['cd', 'hurt', 'held']) g[k] = Math.max(0, g[k] - dt); if (g.force && (g.force.t -= dt) <= 0) g.force = null;
      if (g.go) { g.go.t -= dt; if (g.go.t <= 0) { const p = at(g.go.d, g.go.to); g.room = g.go.to; g.x = p.x; g.z = p.z; g.a = p.a; g.go = null; g.cam = shotFor(g.room, g); g.force = null; g.hurt = Math.max(g.hurt, .5); this.seen[g.room] = 1; h.bell = { room: g.room, t: this.t }; this.say('enter', { room: g.room }); } }
      else if (g.act) { g.v = 0; g.act.t -= dt; if (g.act.t <= 0) { const a = g.act; g.act = null; if (a.k === 'disarm') { const i = this.traps.indexOf(a.it); if (i >= 0) this.traps.splice(i, 1); this.say('click', { x: a.it.x, z: a.it.z }); } if (a.k === 'search') this.found(a.it); if (a.k === 'exit') this.end('guest', 'out'); } }
      else {
        g.aim = inp.aim && g.held <= 0 ? Math.min(1, g.aim + dt * 5) : Math.max(0, g.aim - dt * 6); let v = 0;
        if (inp.aim) { const f = this.foes.filter(f => f.room === g.room && f.s !== 'dead' && dist(f, g) < 9 && clear(g.room, g, f, 0, 1.1)).sort((a, b) => dist(a, g) - dist(b, g))[0]; if (inp.turn) g.a += inp.turn * dt * 2.6; else if (f) g.a = turnTo(g.a, Math.atan2(f.x - g.x, f.z - g.z), dt * 7); }
        else if (g.held <= 0) {
          const m = Math.hypot(inp.mx || 0, inp.mz || 0), sp = inp.run ? RULE.run : RULE.walk;
          if (m > .2) { const to = Math.atan2(inp.mx, inp.mz); g.a = turnTo(g.a, to, dt * 11); v = sp * Math.max(0, Math.cos(angOff(to, g.a))); } else { g.a += (inp.turn || 0) * dt * (inp.run ? 3 : 2.7); v = inp.go > 0 ? sp : inp.go < 0 ? -1.05 : 0; }
          g.x += Math.sin(g.a) * v * dt; g.z += Math.cos(g.a) * v * dt; push(g.room, g); if (v > 2.5) { h.dot = { x: g.x, z: g.z, t: this.t }; }
        }
        g.v = v; const s0 = g.step; g.step += Math.abs(v) * dt * (v > 2.5 ? 1.05 : 1.35); if ((s0 | 0) !== (g.step | 0)) this.say('foot', { run: v > 2.5 });
        if (inp.turnabout && !g.act) g.a += Math.PI; if (inp.fire) this.fire(); if (inp.use) this.use(); if (inp.drink) this.drink();
        if (!g.held && !g.freed) for (const t of this.traps) if (t.k === 'snare' && t.room === g.room && dist(t, g) < .36) { g.held = 2.6; this.traps.splice(this.traps.indexOf(t), 1); this.say('snap', { x: t.x, z: t.z }); g.hurt = 0; this.harm(10, { x: g.x - Math.sin(g.a) * .01, z: g.z - Math.cos(g.a) * .01 }); g.hurt = .3; break; }
      }
      if (!g.go) { g.cam = g.force ? g.force.i : shotFor(g.room, g, g.cam); if (ROOMS[g.room].safe && this.candle > 0) { this.candle -= dt; if (g.hp < 50) g.hp = Math.min(50, g.hp + dt * 2.5); if (this.candle <= 0) this.say('candle'); } }
      for (const f of this.foes) this.foe(f, dt); this.foes = this.foes.filter(f => f.s !== 'dead' || f.t > 0);
    }
    foe(f, dt) {
      const K = FOES[f.k], g = this.guest; f.hurt = Math.max(0, f.hurt - dt); f.t -= dt; f.v = 0; if (f.s === 'dead') return; if (f.s === 'rise') { if (f.t <= 0) { f.s = 'wait'; f.t = .4; } return; } if (f.s === 'door') { if (f.t <= 0) { const p = at(f.d, f.to); f.room = f.to; f.x = p.x; f.z = p.z; f.a = p.a; f.s = 'walk'; f.t = 0; this.say('follow', { room: f.room }); } return; }
      const here = f.room === g.room && !g.go; let to = null;
      if (f.s === 'rest') { if (f.t > 0) return; f.s = 'walk'; }
      if (f.s === 'wind') { if (here) f.a = turnTo(f.a, Math.atan2(g.x - f.x, g.z - f.z), dt * 2); if (f.k === 'hound' && f.t < .2) { f.v = 6; f.x += Math.sin(f.a) * 6 * dt; f.z += Math.cos(f.a) * 6 * dt; push(f.room, f); } if (f.t <= 0) { if (here && dist(f, g) < K.reach + .12 && angOff(Math.atan2(g.x - f.x, g.z - f.z), f.a) < 1) { this.say('strike', { f: f.k }); this.harm(K.dmg, f); } f.s = 'rest'; f.t = K.rest; } return; }
      if (here) { if (f.s === 'wait') { if (f.t > 0) return; f.s = 'walk'; f.t = .6 * (f.k !== 'cook'); this.say('wake', { f: f.k }); } if (f.s === 'walk' && f.t > 0 && !f.v) { f.a = turnTo(f.a, Math.atan2(g.x - f.x, g.z - f.z), dt * 5); return; } to = g; }
      else if (f.k === 'cook') { const goal = g.go ? g.go.to : g.room, safe = n => !(ROOMS[n].safe && this.candle > 0), r = f.room === goal ? null : route(f.room, goal, (d, n) => safe(n)); if (!r || !r.door) return; to = at(r.door, f.room, .4); if (dist(f, to) < .35) { f.s = 'door'; f.t = 1.5; f.d = r.door; f.to = other(r.door, f.room); return; } } else return;
      if (here && dist(f, g) < K.reach * (f.k === 'hound' ? 1.35 : .95) && clear(f.room, f, g, 0, .9)) { f.s = 'wind'; f.t = K.wind; this.say('windup', { f: f.k }); return; }
      const w = way(f.room, f, to); f.a = turnTo(f.a, Math.atan2(w.x - f.x, w.z - f.z), dt * (f.k === 'hound' ? 7 : 4)); const v = K.v * (1 - f.hurt * 2) * Math.max(.15, Math.cos(Math.min(1.5, angOff(Math.atan2(w.x - f.x, w.z - f.z), f.a)))); f.v = v; f.step += v * dt * 1.3; f.x += Math.sin(f.a) * v * dt; f.z += Math.cos(f.a) * v * dt;
      for (const o of this.foes) if (o !== f && o.room === f.room && o.s !== 'dead') { const l = dist(o, f); if (l < .6 && l > 1e-4) { f.x += (f.x - o.x) / l * dt; f.z += (f.z - o.z) / l * dt; } } push(f.room, f);
    }
  }

  // ---- bots
  class GuestBot {
    constructor(seed = 5) { this.r = rnd(seed); this.wait = 0; this.pull = 0; this.still = 0; this.went = { hall: 1 }; }
    think(G, dt) {
      const g = G.guest, o = {}; this.wait -= dt; this.pull -= dt; if (g.go || G.over) return o; if (g.held > 0) { if (this.pull <= 0) { this.pull = .2; o.use = 1; } return o; } if (g.act) return o;
      const near = G.foes.filter(f => f.room === g.room && f.s !== 'dead' && f.s !== 'rise').sort((a, b) => dist(a, g) - dist(b, g)), f = near[0], can = G.left > 0;
      if (g.hp < 48 && g.tonics && (!f || dist(f, g) > 2.5)) { o.drink = 1; return o; }
      if (f && clear(g.room, g, f, 0, 1.1)) { const d = dist(f, g); if (g.ammo && f.k !== 'cook' && d < 6.5 && (d > .9 || f.k === 'hound') || g.ammo > 9 && d > 2.4 && f.k === 'cook' || !g.ammo && d < 1.25 && f.s !== 'rest') { o.aim = 1; if (g.aim > .95 && this.pull <= 0 && g.cd <= 0) { this.pull = .12 + this.r() * .25; o.fire = 1; } return o; } }
      // where to?
      let goal = null, use = false; const hide = g.hp < 32 && !g.tonics && G.candle > 4;
      if (g.keys.length === 3) { if (g.room === 'hall') { goal = { x: EXIT.x, z: EXIT.z - .6 }; use = 1; } }
      else { const it = [...G.items, ...G.traps.filter(t => t.k === 'gift' && t.fool)].filter(i => i.room === g.room).sort((a, b) => dist(a, g) - dist(b, g))[0]; if (it) { goal = it; use = 1; } else this.went[g.room] = 1; }
      if (hide && g.room === 'sewing') { if (!f) return o; goal = null; }
      if (!goal) {
        const open = d => G.locks[d.id] <= 0 || g.room !== d.a && g.room !== d.b, left = [...new Set(G.items.map(i => i.room))].filter(r => r !== g.room); let want = g.keys.length === 3 ? ['hall'] : Object.keys(ROOMS).filter(r => !this.went[r] && r !== 'sewing'); if (!want.length) want = left; if (hide) want = ['sewing'];
        const best = want.filter(r => r !== g.room).map(r => [r, route(g.room, r, open)]).filter(q => q[1]).sort((a, b) => a[1].l - b[1].l || (a[0] < b[0] ? -1 : 1))[0]; let d = best && best[1].door; if (!d) d = doorsOf[g.room].find(d => G.locks[d.id] <= 0) || doorsOf[g.room][0]; goal = at(d, g.room, .45); use = 1;
      }
      if (dist(g, goal) < (goal.id ? .8 : .4)) { if (use && this.pull <= 0) { this.pull = .35; o.use = 1; } return o; }
      const w = way(g.room, g, goal); let mx = w.x - g.x, mz = w.z - g.z; const l = Math.hypot(mx, mz) || 1; mx /= l; mz /= l;
      for (const f of near) { const d = dist(f, g); if (d < 2.3 && this.still < 3) { const k = (2.3 - d) * .9; mx += (g.x - f.x) / d * k; mz += (g.z - f.z) / d * k; } } if (Math.hypot(g.x - (this.px || 0), g.z - (this.pz || 0)) > .5) { this.px = g.x; this.pz = g.z; this.still = 0; } else this.still += dt; if (this.still < 2) for (const t of G.traps) if (t.room === g.room && (t.k === 'snare' && !t.fool)) { const d = dist(t, g); if (d < 1) { const s = Math.sign((t.x - g.x) * mz - (t.z - g.z) * mx) || 1; mx += -s * mz * (1.1 - d) * 2; mz += s * mx * (1.1 - d) * 2; } }
      o.mx = mx; o.mz = mz; o.run = !!f || g.keys.length === 3 || G.left < 110 || (G.t / 5 | 0) % 3 > 0; return o;
    }
  }
  class HouseBot {
    constructor(seed = 9) { this.r = rnd(seed); this.wait = 1.5; }
    spot(G, r, near, m) { for (let i = 0; i < 24; i++) { const q = ROOMS[r], a = this.r() * 6.28, l = m * (.4 + this.r()), x = near ? near.x + Math.sin(a) * l : q.x + this.r() * q.w, z = near ? near.z + Math.cos(a) * l : q.z + this.r() * q.d; if (free(r, x, z, .32)) return { x, z }; } return null; }
    think(G, dt) {
      if (G.over || (this.wait -= dt) > 0) return; const g = G.guest, h = G.house, r = this.r, keys = g.keys.length === 3, next = id => this.wait = id; const room = g.go ? g.go.to : g.room;
      if (!this.plan) { // whereto: the rooms next to them, rather those with something worth having
        const opts = [[room, g.go ? 0 : 2.2], ...doorsOf[room].map(d => { const n = other(d, room); return [n, (G.items.some(i => i.room === n && i.k === 'key') ? 2.6 : G.items.some(i => i.room === n) ? 1 : .35) * (ROOMS[n].safe ? .1 : 1) * (G.foes.filter(f => f.room === n).length > 1 ? .3 : 1) + (keys && n === 'hall' ? 4 : 0)]; })]; if (keys) opts.push(['hall', 3]);
        let t = r() * opts.reduce((a, o) => a + o[1], 0), to = opts[0][0]; for (const [n, w] of opts) if ((t -= w) <= 0) { to = n; break; } this.plan = to; if (to !== h.room) { G.look(to, r() * CAMS[to].length | 0); return next(.8 + r() * .7); } return next(.3);
      }
      if (this.save == null && !(h.cd.cook > 0) && G.t > 20 && r() < .12) this.save = 1; if (this.save && h.dread < 7) { if (r() < .4) this.plan = null; return next(1); } this.save = null;
      const here = h.room === g.room && !g.go; if (here && CAMS[h.room].length > 1 && h.cam === g.cam && r() < .5) { G.look(h.room, h.cam + 1); return next(.35); }
      const it = G.items.find(i => i.room === h.room && i.k === 'key') || G.items.find(i => i.room === h.room), ent = doorsOf[h.room].find(d => other(d, h.room) === room), pts = ent && at(ent, h.room, 1.3);
      const deck = [['butler', 3], ['hound', 2.6], ['cook', h.dread >= 7 ? 30 : 0], ['snare', here ? .8 : 2.2], ['gift', here ? .5 : 1.4], ['lock', here && G.foes.some(f => f.room === h.room && f.s !== 'dead') ? 3 : 0], ['dark', here && G.foes.some(f => f.room === h.room) ? 1.5 : .2], ['angle', here && G.foes.some(f => f.room === h.room && f.s === 'walk') ? 1.5 : 0]].filter(([id, w]) => w && !(h.cd[id] > 0) && h.dread >= CARDS.find(c => c.id === id).cost);
      let t = r() * deck.reduce((a, o) => a + o[1], 0), id = null; for (const [n, w] of deck) if ((t -= w) <= 0) { id = n; break; } this.plan = null; if (!id) return next(1 + r());
      let p = id === 'lock' ? doorsOf[h.room].slice().sort((a, b) => dist(a, g) - dist(b, g))[0] : id === 'snare' ? this.spot(G, h.room, r() < .6 && pts || it, .6) : id === 'gift' ? this.spot(G, h.room, null) : id === 'cook' ? this.spot(G, h.room, null) : this.spot(G, h.room, r() < .6 && it || null, 1.6);
      if (p && G.play(id, p.x, p.z)) return next(1.6 + r() * 2.6); for (let i = 0; i < 4; i++) { p = this.spot(G, h.room, null); if (p && id !== 'lock' && G.play(id, p.x, p.z)) return next(1.6 + r() * 2.6); } next(.6);
    }
  }
  const api = { Game, GuestBot, HouseBot, RULE, CARDS, FOES, inShot, shotFor, free, doorsOf, at, other, dist, solid, way };
  if (typeof module !== 'undefined') module.exports = api; else root.SIM = api;
})(this);
