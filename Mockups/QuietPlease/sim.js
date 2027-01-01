// The rules of Quiet Please, with no drawing: two players, a librarian who only hears, and everything that makes a noise.
// Metres; x to the right, z towards the front door, y up. Angles: 0 looks along +z.
(function (root) {
const Rules = {
  Seconds: 180, Books: 4, Radius: .28,
  Sneak: 1.35, Walk: 2.7, Run: 4.7, HoldSlows: .6,      // metres a second
  StepWalk: 4.6, StepRun: 11, Creak: 8, CreakSneak: 4, // how far off she hears it
  Breath: 1.7, BreathEvery: 2.4, Lungs: 6, Gasp: 7, Rest: .55, // holding it lasts Lungs seconds; it comes back at Rest of that pace
  TakeTime: 1, Take: 5.5, CheckTime: .55, Stamp: 8,
  Her: { Walk: 1.5, Seek: 2.5, Lunge: 4.4, Reach: .95, Near: 4.2, Listen: 2.4, Faster: .3 }, // Faster: by midnight
  Out: 2.6, Restock: 11, Pockets: 3,
  Things: {
    bell:    { name: 'a bell', word: 'ding', loud: 12, times: 5, every: .32, far: 11 },
    alarm:   { name: 'an alarm clock', word: 'ring', loud: 13, times: 9, every: .36, wait: 2.2, far: 9 },
    stapler: { name: 'a stapler', word: 'clack', loud: 10, times: 1, every: 1, far: 12 },
    plane:   { name: 'a paper plane', word: 'fft', loud: 6, times: 1, every: 1, far: 17 },
  },
};
const Titles = ['Bees and You', 'Knots for Beginners', 'The Haunted Spoon', 'Poe', 'Moths, A to Z', 'How to Whisper', 'Dinosaurs I Have Met', 'The Big Book of Soup', 'Kites', 'Secrets of the Yo-Yo', 'Volcano!', 'A Short History of Naps'];

// ---- the building: the same on both sides of the carpet
const Hall = (() => {
  const W = 12, D = 9.6, CW = 1.66, CD = .41, rects = [], cases = [], props = [], creaks = [], spots = [], rows = [-5.6, -2.2, 1.2, 4.6];
  const solid = (x, z, w, d, h) => rects.push({ x0: x - w / 2, x1: x + w / 2, z0: z - d / 2, z1: z + d / 2, h });
  const shelf = (x, z, a, y = 0) => { cases.push({ x, z, a, y, k: (cases.length * 7 + 3) % 5 === 0 ? 'messy' : 'case' }); };
  for (const s of [-1, 1]) {
    for (const z of rows) { for (let i = 0; i < 4; i++) { const x = s * (3.9 + CW * (i + .5)); shelf(x, z - CD / 2, Math.PI); shelf(x, z + CD / 2, 0); } solid(s * (3.9 + CW * 2), z, CW * 4, CD * 2, 2.2); }
    for (let i = 0; i < 11; i++) for (const y of [0, 2.3]) shelf(s * (W - CD / 2), -D + .4 + CW * (i + .5), -s * Math.PI / 2, y);
    solid(s * (W - CD / 2), 0, CD, D * 2, 4.5);
    for (let i = 0; i < 4; i++) for (const y of [0, 2.3]) shelf(s * (4.6 + CW * (i + .5)), -D + CD / 2, 0, y);
    solid(s * (4.6 + CW * 2), -D + CD / 2, CW * 4, CD, 4.5);
    creaks.push({ x: s * 3.0, z: -3.9, r: .62 }, { x: s * 7.6, z: -.5, r: .62 }, { x: s * 10.9, z: 2.9, r: .62 }, { x: s * 3.0, z: 2.9, r: .62 }, { x: s * 10.9, z: -3.9, r: .62 });
    props.push({ k: 'cart', x: s * 9.2, z: -7.9, a: .15 * s, w: 1.3, d: .5, h: 1.3 }, { k: 'globe', x: s * 3.15, z: -7.9, a: 0, w: .7, d: .7, h: 1 }, { k: 'ladder', x: s * 5.6, z: 7.9, a: s * .6, w: .9, d: .9, h: 2.4 }, { k: 'bust', x: s * 10.6, z: 8.2, a: Math.PI - s * .5, w: .95, d: .95, h: 1.7 });
    spots.push({ x: s * 9.2, z: -7.2 }, { x: s * 1.0, z: 2.0 });
  }
  for (const z of [-4.3, .2]) { props.push({ k: 'table', x: 0, z, a: 0, w: 1.0, d: 1.9, h: .8 }); for (const s of [-1, 1]) props.push({ k: 'chair', x: s * .95, z: z + s * .35, a: -s * (Math.PI / 2 + .2), w: .42, d: .42, h: .5 }); }
  props.push({ k: 'desk', x: 0, z: 6.0, a: 0, w: 2.86, d: 1.15, h: 1.2 }, { k: 'clock', x: 0, z: -9.15, a: 0, w: .8, d: .55, h: 3.1 });
  for (const p of props) { const c = Math.abs(Math.cos(p.a)), s = Math.abs(Math.sin(p.a)); solid(p.x, p.z, p.w * c + p.d * s, p.w * s + p.d * c, p.h); }
  spots.push({ x: 0, z: -2.6 });
  // where a book can stand: a case you can walk up to
  const places = cases.filter(c => c.y === 0 && Math.abs(c.x) < 11 && Math.abs(c.z) < 9).map(c => ({ x: c.x, z: c.z, a: c.a, sx: c.x + Math.sin(c.a) * .62, sz: c.z + Math.cos(c.a) * .62 }));
  // a grid to find the way on
  const G = .4, NX = Math.round(W * 2 / G), NZ = Math.round(D * 2 / G), fat = .36, block = new Uint8Array(NX * NZ);
  const cx = i => -W + (i + .5) * G, cz = j => -D + (j + .5) * G;
  for (let j = 0; j < NZ; j++) for (let i = 0; i < NX; i++) { const x = cx(i), z = cz(j); if (Math.abs(x) > W - fat || Math.abs(z) > D - fat || rects.some(r => x > r.x0 - fat && x < r.x1 + fat && z > r.z0 - fat && z < r.z1 + fat)) block[j * NX + i] = 1; }
  const cell = (x, z) => { let i = Math.max(0, Math.min(NX - 1, Math.floor((x + W) / G))), j = Math.max(0, Math.min(NZ - 1, Math.floor((z + D) / G))); if (!block[j * NX + i]) return j * NX + i; let best = -1, bd = 1e9; for (let b = -5; b <= 5; b++) for (let a = -5; a <= 5; a++) { const p = i + a, q = j + b; if (p < 0 || q < 0 || p >= NX || q >= NZ || block[q * NX + p]) continue; const d = (cx(p) - x) ** 2 + (cz(q) - z) ** 2; if (d < bd) { bd = d; best = q * NX + p; } } return best; };
  const flows = new Map();
  /** How far every cell is from one of them. Kept, because people keep going to the same places. */
  const flow = goal => {
    let f = flows.get(goal); if (f) return f; f = new Float32Array(NX * NZ).fill(1e9); f[goal] = 0; const q = [goal];
    for (let h = 0; h < q.length; h++) { const c = q[h], i = c % NX, j = (c / NX) | 0; for (const [a, b, w] of [[1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1], [1, 1, 1.41], [1, -1, 1.41], [-1, 1, 1.41], [-1, -1, 1.41]]) { const p = i + a, r = j + b; if (p < 0 || r < 0 || p >= NX || r >= NZ) continue; const n = r * NX + p; if (block[n] || (a && b && (block[j * NX + p] || block[r * NX + i]))) continue; if (f[c] + w < f[n] - 1e-3) { f[n] = f[c] + w; q.push(n); } } }
    if (flows.size > 400) flows.clear(); flows.set(goal, f); return f;
  };
  /** Which way to go from here to there. */
  const way = (x, z, tx, tz) => {
    if (Math.hypot(tx - x, tz - z) < .5 || clear(x, z, tx, tz)) { const d = Math.hypot(tx - x, tz - z) || 1; return [(tx - x) / d, (tz - z) / d]; }
    const f = flow(cell(tx, tz)); let c = cell(x, z), bx = cx(c % NX), bz = cz((c / NX) | 0);
    for (let k = 0; k < 7; k++) { const i = c % NX, j = (c / NX) | 0; let n = c; for (let b = -1; b <= 1; b++) for (let a = -1; a <= 1; a++) { const p = i + a, q = j + b; if (p < 0 || q < 0 || p >= NX || q >= NZ) continue; const m = q * NX + p; if (a && b && (block[j * NX + p] || block[q * NX + i])) continue; if (f[m] < f[n]) n = m; } if (n === c) break; c = n; const nx = cx(c % NX), nz = cz((c / NX) | 0); if (k && !clear(x, z, nx, nz)) break; bx = nx; bz = nz; }
    const d = Math.hypot(bx - x, bz - z) || 1; return [(bx - x) / d, (bz - z) / d];
  };
  const clear = (x, z, tx, tz) => { const d = Math.hypot(tx - x, tz - z), n = Math.ceil(d / .2); for (let k = 1; k <= n; k++) { const i = Math.floor((x + (tx - x) * k / n + W) / G), j = Math.floor((z + (tz - z) * k / n + D) / G); if (block[j * NX + i]) return false; } return true; };
  const far = (x, z, tx, tz) => flow(cell(tx, tz))[cell(x, z)] * G;
  return { W, D, rects, cases, props, creaks, spots, places, way, clear, far, desk: { x: 0, z: 7.3 }, doors: [{ x: -2.4, z: 8.7 }, { x: 2.4, z: 8.7 }], clock: { x: 0, z: -9.1 }, free: (x, z) => !block[Math.floor((z + D) / G) * NX + Math.floor((x + W) / G)] };
})();

const wrap = a => Math.atan2(Math.sin(a), Math.cos(a));
const turn = (a, to, by) => a + Math.max(-by, Math.min(by, wrap(to - a)));

class Game {
  constructor(seed = Math.random() * 1e9) {
    let s = seed >>> 0 || 1; this.rnd = () => { s = (s + 0x6D2B79F5) >>> 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
    this.t = 0; this.over = null; this.noises = []; this.events = []; this.thrown = []; this.loose = []; this.queue = []; this.id = 0;
    this.men = [0, 1].map(i => ({ i, ...Hall.doors[i], a: Math.PI, face: Math.PI, step: 0, stride: 0, breath: 1, holding: false, gasping: 0, puff: 1 + i, out: 0, busy: 0, doing: null, mode: 'stand', speed: 0, heard: -9, got: [], shushes: 0, aim: 0, aiming: false, bag: ['bell', ['alarm', 'stapler'][i], 'plane'], pick: 0, threw: -9 }));
    this.her = { x: 0, z: -7.2, a: 0, state: 'wander', tx: 0, tz: -7, wait: 0, score: 0, pace: 0, glide: 0, hum: 2, reach: 0, lis: 0, last: null };
    const names = [...Titles]; const take = () => names.splice(Math.floor(this.rnd() * names.length), 1)[0]; this.books = [];
    // four each, as far from the door for the one as for the other
    const left = Hall.places.filter(p => p.x < 0); for (let k = 0; k < Rules.Books; k++) { let p; do p = left[Math.floor(this.rnd() * left.length)]; while (this.books.some(b => b.by === 0 && Math.hypot(Math.abs(b.at.x) - Math.abs(p.x), b.at.z - p.z) < 3)); const flip = this.rnd() < .5; for (const i of [0, 1]) { const other = (i === 1) !== flip; const at = Hall.places.find(q => q.z === p.z && Math.abs(q.x - (other ? -p.x : p.x)) < .01 && Math.abs(q.sz - p.sz) < .01) || p; this.books.push({ by: i, at, title: take(), here: true, call: 1.5 + k * 1.3 + i * .4 }); } }
    for (const s of Hall.spots) this.loose.push({ ...s, kind: this.any(), here: true, back: 0 });
  }
  any() { const k = Object.keys(Rules.Things); return k[Math.floor(this.rnd() * k.length)]; }
  say(kind, more = {}) { this.events.push({ kind, t: this.t, ...more }); }

  /** Something makes a sound, and everybody who can hear it does. by: whose it is, or -1. */
  noise(word, x, z, loud, by = -1, more = {}) {
    const n = { id: ++this.id, word, x, z, loud, by, t: this.t, ...more }; this.noises.push(n); if (this.noises.length > 60) this.noises.shift();
    if (by >= 0 && !more.thing) this.men[by].heard = this.t; if (more.quiet) return n;
    const h = this.her, d = Math.hypot(x - h.x, z - h.z);
    if (d < loud && h.state !== 'shush') {
      const score = loud / (d + 1.2) + (more.thing ? .4 : 0), now = h.score * Math.max(0, 1 - (this.t - (h.last ? h.last.t : -9)) * .16);
      if (score > now * .85) { const was = h.state; h.score = score; h.last = n; h.tx = x; h.tz = z; h.state = d < Rules.Her.Near && score > 1.05 ? 'lunge' : 'seek'; h.wait = 0; if (was !== h.state || more.thing) this.say('heard', { n, by, lunge: h.state === 'lunge' }); }
    }
    return n;
  }

  /** who: {x, z: where to, -1..1 in the world; run, sneak, hold, take, aim, throwAt: {x, z}, pick, a: which way they look} */
  step(dt, who) {
    if (this.over) { this.t += dt; return; }
    this.t += dt; for (let i = 0; i < 2; i++) this.man(this.men[i], who[i] || {}, dt); this.things(dt); this.librarian(dt);
    const second = Math.floor(this.t); if (second !== this.tick) { this.tick = second; if (second % 2 === 0) this.noise(second % 4 ? 'tock' : 'tick', Hall.clock.x, Hall.clock.z + .6, 4, -1, { quiet: true }); }
    for (const b of this.books) if (b.here && (b.call -= dt) < 0) { b.call = 5.2; this.noise('here', b.at.sx, b.at.sz, 2.6, b.by, { quiet: true, book: b, thing: true }); }
    if (this.t >= Rules.Seconds) { const [a, b] = this.men, s = m => m.got.length * 100 - m.shushes; this.end(s(a) === s(b) ? -1 : s(a) > s(b) ? 0 : 1, 'midnight'); }
  }
  end(winner, how) { this.over = { winner, how, t: this.t }; this.say('over', this.over); }

  man(m, w, dt) {
    const R = Rules; if (m.out > 0) { m.out -= dt; m.mode = 'hush'; m.speed = 0; if (m.out <= 0) { m.out = 0; Object.assign(m, Hall.doors[m.i]); m.a = Math.PI; m.breath = 1; this.say('back', { by: m.i }); } return; }
    // breath
    if (m.gasping > 0) m.gasping -= dt; m.holding = !!w.hold && m.gasping <= 0 && m.breath > 0;
    if (m.holding) { m.breath -= dt / R.Lungs; if (m.breath <= 0) { m.breath = 0; m.gasping = 1.3; m.holding = false; this.noise('gasp', m.x, m.z, R.Gasp, m.i); } }
    else { m.breath = Math.min(1, m.breath + dt / R.Lungs * R.Rest); if ((m.puff -= dt) < 0) { m.puff = R.BreathEvery * (m.speed > 3.5 ? .5 : 1); this.noise('hh', m.x, m.z, m.speed > 3.5 ? R.Breath * 1.6 : R.Breath, m.i, { breath: true }); } }
    // feet
    let l = Math.hypot(w.x || 0, w.z || 0), v = m.holding || w.sneak ? R.Sneak : w.run ? R.Run : R.Walk; if (m.holding) v *= R.HoldSlows / .6 * .75; if (l > 1) { w = { ...w, x: w.x / l, z: w.z / l }; l = 1; } if (w.aim) v = Math.min(v, R.Sneak);
    const book = this.books.find(b => b.by === m.i && b.here && Math.hypot(b.at.sx - m.x, b.at.sz - m.z) < .75), desk = m.got.length === R.Books && Math.hypot(m.x - Hall.desk.x, m.z - Hall.desk.z) < 1.5;
    m.can = book ? 'take' : desk ? 'check' : null; m.book = book;
    if (w.take && m.can) { l = 0; if (m.doing !== m.can) { m.doing = m.can; m.busy = 0; } m.busy += dt / (book ? R.TakeTime : R.CheckTime); if (book) m.face = turn(m.face, book.at.a + Math.PI, dt * 12); else m.face = turn(m.face, Math.PI, dt * 12); if (m.busy >= 1) { m.busy = 0; if (book) { book.here = false; m.got.push(book); this.noise('slip', m.x, m.z, R.Take, m.i); this.say('took', { by: m.i, title: book.title }); } else { m.stamps = (m.stamps || 0) + 1; this.noise('stamp', Hall.desk.x, 6.4, R.Stamp, m.i); if (m.stamps >= R.Books) return this.end(m.i, 'out'); } } } else { m.doing = null; m.busy = 0; }
    m.speed = l * v; const px = m.x, pz = m.z;
    if (l > .05) { m.x += w.x * v * dt; m.z += w.z * v * dt; this.keep(m, R.Radius); m.face = turn(m.face, Math.atan2(w.x, w.z), dt * 11); }
    if (w.aim && w.a !== undefined) m.face = turn(m.face, w.a, dt * 14); m.a = w.a === undefined ? m.face : w.a;
    const went = Math.hypot(m.x - px, m.z - pz), loud = m.speed > R.Walk + .3 ? 2 : m.speed > R.Sneak + .2 ? 1 : 0; m.stride += went / [1.0, 1.5, 2.5][loud]; m.mode = m.doing === 'take' ? 'take' : w.aim ? 'aim' : m.holding && went < 1e-4 ? 'hush' : went < 1e-4 ? (w.sneak ? 'low' : 'stand') : ['sneak', 'walk', 'run'][loud];
    if ((m.step += went / [1, .75, 1.25][loud]) > 1) { m.step -= 1; if (loud) this.noise(loud === 2 ? 'stomp' : 'tap', m.x, m.z, loud === 2 ? R.StepRun : R.StepWalk, m.i, { foot: true }); }
    const on = Hall.creaks.findIndex(c => Math.hypot(c.x - m.x, c.z - m.z) < c.r); if (on >= 0 && on !== m.on) this.noise('creak', Hall.creaks[on].x, Hall.creaks[on].z, loud ? R.Creak : R.CreakSneak, m.i); m.on = on;
    // pockets
    if (w.pick !== undefined && w.pick < m.bag.length) m.pick = w.pick; m.pick = Math.max(0, Math.min(m.pick, m.bag.length - 1)); m.aiming = !!w.aim && m.bag.length > 0;
    if (w.throwAt && m.bag.length) this.toss(m, w.throwAt);
    if (m.bag.length < R.Pockets) for (const s of this.loose) if (s.here && Math.hypot(s.x - m.x, s.z - m.z) < .8) { s.here = false; s.back = R.Restock; m.bag.push(s.kind); this.say('found', { by: m.i, what: s.kind }); break; }
  }
  toss(m, at) {
    const kind = m.bag.splice(m.pick, 1)[0], T = Rules.Things[kind]; let dx = at.x - m.x, dz = at.z - m.z, d = Math.hypot(dx, dz) || 1, k = Math.min(1, T.far / d), x = m.x + dx * k, z = m.z + dz * k; x = Math.max(-Hall.W + .8, Math.min(Hall.W - .8, x)); z = Math.max(-Hall.D + .8, Math.min(Hall.D - .8, z)); d = Math.hypot(x - m.x, z - m.z);
    m.threw = this.t; m.pick = Math.min(m.pick, Math.max(0, m.bag.length - 1)); this.thrown.push({ id: ++this.id, kind, by: m.i, x0: m.x, z0: m.z, x, z, t: 0, time: .35 + d / (kind === 'plane' ? 8.5 : 11), high: kind === 'plane' ? 2.9 : 2.6 + d * .12, left: T.times, next: T.wait || 0, landed: false }); this.say('threw', { by: m.i, what: kind });
  }
  things(dt) {
    for (const o of this.thrown) { o.t += dt; if (!o.landed) { if (o.t >= o.time) { o.landed = true; o.since = 0; if (Rules.Things[o.kind].wait) this.noise('tock', o.x, o.z, 2, o.by, { thing: true }); } else continue; } o.since += dt; if (o.left > 0 && (o.next -= dt) <= 0) { const T = Rules.Things[o.kind]; o.left--; o.next = T.every; o.rang = this.t; this.noise(T.word, o.x, o.z, T.loud, o.by, { thing: true, what: o.kind, first: o.left === T.times - 1 }); } }
    this.thrown = this.thrown.filter(o => !o.landed || o.left > 0 || o.since < 9); for (const s of this.loose) if (!s.here && (s.back -= dt) < 0) { s.here = true; s.kind = this.any(); }
  }
  /** Out of the walls and furniture. */
  keep(m, r) { for (let k = 0; k < 2; k++) for (const b of Hall.rects) { const x = Math.max(b.x0, Math.min(m.x, b.x1)), z = Math.max(b.z0, Math.min(m.z, b.z1)); let dx = m.x - x, dz = m.z - z, d = Math.hypot(dx, dz); if (d >= r) continue; if (d < 1e-6) { const e = [[m.x - b.x0, -1, 0], [b.x1 - m.x, 1, 0], [m.z - b.z0, 0, -1], [b.z1 - m.z, 0, 1]].sort((p, q) => p[0] - q[0])[0]; m.x += e[1] * (e[0] + r); m.z += e[2] * (e[0] + r); } else { m.x += dx / d * (r - d); m.z += dz / d * (r - d); } } m.x = Math.max(-Hall.W + r, Math.min(Hall.W - r, m.x)); m.z = Math.max(-Hall.D + r, Math.min(Hall.D - r, m.z)); }

  librarian(dt) {
    const h = this.her, H = Rules.Her, fast = 1 + H.Faster * this.t / Rules.Seconds, go = (v, near) => { const d = Math.hypot(h.tx - h.x, h.tz - h.z); if (d < near) return true; const [x, z] = Hall.way(h.x, h.z, h.tx, h.tz), face = Math.atan2(x, z); h.a = turn(h.a, face, dt * (h.state === 'lunge' ? 9 : 3.6)); const k = Math.max(.15, Math.cos(wrap(face - h.a))); h.x += x * v * k * dt; h.z += z * v * k * dt; this.keep(h, .34); h.pace = v * k; h.glide += v * k * dt; return false; };
    h.pace = 0; const to = (v, by) => { h.reach += Math.max(-by * dt, Math.min(by * dt, v - h.reach)); }, lis = v => { h.lis += Math.max(-3 * dt, Math.min(3 * dt, v - h.lis)); };
    if (h.state === 'wander') { to(0, 2); lis(0); if (h.wait > 0) { h.wait -= dt; lis(.6); } else if (go(H.Walk * fast, .5)) { h.wait = .8 + this.rnd() * 1.6; const lead = this.men[this.rnd() < .5 ? 0 : 1]; let n = 0; do { h.tx = (this.rnd() * 2 - 1) * 11; h.tz = (this.rnd() * 2 - 1) * 8.4; if (this.rnd() < .35) { h.tx = h.tx * .4 + lead.x * .6; h.tz = h.tz * .4 + lead.z * .6; } } while (!Hall.free(h.tx, h.tz) && ++n < 30); } }
    else if (h.state === 'seek') { to(0, 2); lis(.8); if (go(H.Seek * fast, .7) || (h.stuck = h.pace < .1 ? (h.stuck || 0) + dt : 0) > 1.5) { h.state = 'listen'; h.wait = H.Listen; h.stuck = 0; } }
    else if (h.state === 'lunge') { to(1, 5); lis(0); if (go(H.Lunge * fast, .55) || (h.stuck = h.pace < .1 ? (h.stuck || 0) + dt : 0) > .8) { h.state = 'listen'; h.wait = H.Listen * .8; h.stuck = 0; } }
    else if (h.state === 'listen') { to(.25, 2); lis(1); h.a += Math.sin(this.t * 1.7) * dt * .5; if ((h.wait -= dt) < 0) { h.state = 'wander'; h.score = 0; h.wait = .3; h.tx = h.x; h.tz = h.z; } }
    else if (h.state === 'shush') { to(0, 4); lis(1); if ((h.wait -= dt) < 0) { h.state = 'wander'; h.score = 0; h.wait = 0; h.tx = 0; h.tz = -7; } }
    if ((h.hum -= dt) < 0) { h.hum = h.state === 'lunge' ? .45 : h.pace > .2 ? 1.25 : 2.2; this.noise(h.pace > .2 ? 'jingle' : 'hmm', h.x, h.z, h.pace > .2 ? 3.4 : 2.2, -1, { quiet: true, her: true }); }
    // her hands: only on somebody she can hear
    if (h.state !== 'shush') for (const m of this.men) if (!m.out && Math.hypot(m.x - h.x, m.z - h.z) < (h.state === 'lunge' ? H.Reach * 1.15 : H.Reach) && this.t - m.heard < .5) {
      m.out = Rules.Out; m.shushes++; m.doing = null; m.stamps = 0; h.a = Math.atan2(m.x - h.x, m.z - h.z); h.state = 'shush'; h.wait = Rules.Out; const lost = m.got.pop();
      if (lost) { let p, n = 0; do p = Hall.places[Math.floor(this.rnd() * Hall.places.length)]; while (++n < 40 && (Math.hypot(p.sx - m.x, p.sz - m.z) < 6 || this.books.some(b => b.here && b.at === p))); lost.at = p; lost.here = true; lost.call = 3; }
      this.noise('shhh', h.x, h.z, 7, -1, { quiet: true, her: true, shush: true }); this.say('shush', { by: m.i, title: lost && lost.title }); break;
    }
  }
}

/** Plays one of the two. wit from 0 to 1. */
class Bot {
  constructor(i, wit = .6) { this.i = i; this.wit = wit; this.cool = 7 + Math.random() * 5; this.held = false; this.aim = 0; this.bold = 0; }
  think(g, dt) {
    const m = g.men[this.i], h = g.her, o = g.men[1 - this.i], w = {}; if (m.out || g.over) return w; const d = Math.hypot(h.x - m.x, h.z - m.z), after = h.state === 'seek' || h.state === 'lunge' || h.state === 'listen', on = after && Math.hypot(h.tx - m.x, h.tz - m.z) < 2.6;
    let goal = null; if (m.got.length === Rules.Books) goal = Hall.desk; else { let best = 1e9; for (const b of g.books) if (b.by === this.i && b.here) { const k = Hall.far(m.x, m.z, b.at.sx, b.at.sz) + (Math.hypot(b.at.sx - h.x, b.at.sz - h.z) < 3 ? 6 : 0); if (k < best) { best = k; goal = { x: b.at.sx, z: b.at.sz, b }; } }
      // it doesn't know at once: first it looks along a few other shelves
      const n = m.got.length + '.' + m.shushes; if (this.n !== n) { this.n = n; this.look = []; const many = Math.round(3.4 - this.wit * 2 + Math.random()); for (let i = 0; i < many; i++) this.look.push(Hall.places[Math.floor(Math.random() * Hall.places.length)]); this.read = 0; }
      if (this.look.length && goal) { const p = this.look[0]; if (Math.hypot(p.sx - m.x, p.sz - m.z) < .5) { if ((this.read += dt) > 1.1) { this.read = 0; this.look.shift(); } goal = { x: m.x, z: m.z }; } else goal = { x: p.sx, z: p.sz }; } }
    // too close: not a sound, until she's gone or it can't be held any longer
    const near = 2.0 + this.wit * 1.2; if (this.held ? d < near + 1 && m.breath > .06 : d < near && m.breath > .35) { this.held = true; w.hold = true; if (!on && d > 1.2) return w; const a = Math.atan2(m.x - h.x, m.z - h.z); w.x = Math.sin(a); w.z = Math.cos(a); if (!Hall.free(m.x + w.x * .6, m.z + w.z * .6)) { w.x = Math.cos(a); w.z = -Math.sin(a); } return w; } this.held = false;
    if (goal) { const r = Math.hypot(goal.x - m.x, goal.z - m.z); if (m.can && (m.can === 'check' || !this.look.length)) { w.take = d > 2.2 || this.wit < .3; if (w.take) return this.toss(g, w, m, o, h, dt); } if (r > .15) { const [x, z] = Hall.way(m.x, m.z, goal.x, goal.z); w.x = x; w.z = z; } }
    w.sneak = d < 4.6 + this.wit || on; w.run = !w.sneak && d > 11 && !after && this.wit > .35; const c = Hall.creaks.find(c => Math.hypot(c.x - m.x, c.z - m.z) < c.r + .5); if (c && this.wit > .5) w.sneak = true;
    return this.toss(g, w, m, o, h, dt);
  }
  toss(g, w, m, o, h, dt) {
    if ((this.cool -= dt) > 0 || !m.bag.length || o.out) return w; const d = Math.hypot(o.x - m.x, o.z - m.z), on = Math.hypot(h.tx - m.x, h.tz - m.z) < 3 && h.state !== 'wander';
    if (on && Math.hypot(h.x - m.x, h.z - m.z) < 7) { const a = Math.atan2(m.x - h.x, m.z - h.z) + 1.6; w.throwAt = { x: m.x + Math.sin(a) * 8, z: m.z + Math.cos(a) * 8 }; } // off her trail
    else if (d > 3.5 && d < 12 && Math.hypot(h.x - o.x, h.z - o.z) < 11) { const e = 2.6 - this.wit * 1.8; w.throwAt = { x: o.x + (Math.random() * 2 - 1) * e, z: o.z + (Math.random() * 2 - 1) * e }; } else return w;
    w.pick = Math.floor(Math.random() * m.bag.length); this.cool = 9 + Math.random() * 9 - this.wit * 3; return w;
  }
}
root.Quiet = { Rules, Hall, Game, Bot, wrap, turn };
})(typeof window === 'undefined' ? globalThis : window);
