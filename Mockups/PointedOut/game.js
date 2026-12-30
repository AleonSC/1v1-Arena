// The rules, the crowd, and somebody to play against. Every number to tune is up here.
const R = {
  seconds: 180, tickets: 15, needed: 10, ticketTime: 1, hintTime: 5, hintWide: 5,
  walk: 3.1, run: 4.9, crowdWalk: 1.25,
  copyReach: 2.4, wearTime: 8, wearWait: 20,
  stab: .42, hit: .95, hourglass: 4,
};
const G = { mode: 'both', people: [], time: 0 };
const len = (a, b2) => Math.hypot(a.x - b2.x, a.z - b2.z), mixAngle = (a, b2, t) => a + (((b2 - a + Math.PI) % 6.2832 + 6.2832) % 6.2832 - Math.PI) * t;

function blocked(x, z, m) { for (const k of blocks) if (k.r ? Math.hypot(x - k.x, z - k.z) < k.r + m : Math.abs(x - k.x) < k.w / 2 + m && Math.abs(z - k.z) < k.d / 2 + m) return true; return false; }
function pushOut(p, m) {
  for (const k of blocks) {
    const dx = p.x - k.x, dz = p.z - k.z;
    if (k.r) { const d = Math.hypot(dx, dz) || .01, o = k.r + m - d; if (o > 0) { p.x += dx / d * o; p.z += dz / d * o; } }
    else { const ox = k.w / 2 + m - Math.abs(dx), oz = k.d / 2 + m - Math.abs(dz); if (ox > 0 && oz > 0) { if (ox < oz) p.x += Math.sign(dx) * ox; else p.z += Math.sign(dz) * oz; } }
  }
}
const SIZE = 1.3, WIDE = 80, spots = Array.from({ length: WIDE * WIDE }, () => []), spot = p => Math.max(0, Math.min(WIDE - 1, Math.floor(p.x / SIZE) + WIDE / 2)) + WIDE * Math.max(0, Math.min(WIDE - 1, Math.floor(p.z / SIZE) + WIDE / 2));
function sortOut() { for (const s of spots) s.length = 0; for (const p of G.people) spots[p.spot = spot(p)].push(p); }
function near(p, f) { const s = spot(p); for (const dz of [-WIDE, 0, WIDE]) for (let i = -1; i < 2; i++) { const l = spots[s + dz + i]; if (l) for (const q of l) if (q !== p) f(q); } }

function start(seed = Math.floor(Math.random() * 1e6)) {
  const rnd = G.rnd = dice(seed); G.people = []; for (const s of spots) s.length = 0;
  const inHall = (x, z) => (Math.abs(x) / CROWD) ** 2.6 + (Math.abs(z) / CROWD) ** 2.6 < 1;
  const place = (m = .4) => { for (;;) { const x = (rnd() * 2 - 1) * CROWD, z = (rnd() * 2 - 1) * CROWD; if (inHall(x, z) && !blocked(x, z, m)) return { x, z }; } };
  const aisle = p => Math.abs(p.x - 17.5) < 2.6 || Math.abs(p.z - 15.5) < 2.6 || Math.abs(p.x + 24) < 2.2 || Math.abs(p.z + 22) < 2.2; // people keep the carpets half free
  const looks = [[-3, -3, 13, 11], [27, 24, 9, 9], [-8, 24, 6, 6], [25, -3, 7, 7], [-31, -21, 8, 8]]; // what's worth a look
  for (let i = 0; i < 9000 && G.people.length < 3150; i++) {
    const p = place(); let ok = !(aisle(p) && rnd() < .72); near(p, q => { if (len(p, q) < .72) ok = false; }); if (!ok) continue;
    const strolls = rnd() < .2, sight = looks.find(l => Math.abs(p.x - l[0]) < l[2] + 6 && Math.abs(p.z - l[1]) < l[3] + 6);
    p.rot = sight && rnd() < .75 ? Math.atan2(sight[0] - p.x, sight[1] - p.z) + (rnd() - .5) * .8 : rnd() * 6.283;
    Object.assign(p, { home: { x: p.x, z: p.z }, face: p.rot, strolls, look: dressUp(rnd), phase: rnd() * 6, amp: 0, arm: !strolls && rnd() < .07 ? -2.5 : 0, y: 0, hop: 0, scale: .84 + rnd() * .14, speed: .8 + rnd() * .5, mood: rnd() * 9 });
    G.people.push(p); spots[spot(p)].push(p);
  }
  TRAPS.forEach(look => { G.people[Math.floor(rnd() * G.people.length)].look = look; });
  G.tickets = []; while (G.tickets.length < R.tickets) { const t = place(1); if (G.tickets.every(o => len(o, t) > 9)) G.tickets.push({ ...t, gone: false }); }
  const h = place(1); G.h = { ...h, rot: 0, own: WANTED, look: WANTED, copy: null, wear: 0, wait: 0, phase: 0, amp: 0, arm: 0, y: 0, scale: .92, hider: true, yaw: rnd() * 6, pitch: .06, got: 0, work: 0, stuck: 0 };
  G.people.push(G.h);
  G.cur = { x: 0, z: 0, tx: 0, tz: 0, lift: 2.6, stab: 0, wait: 0, turn: 0 }; G.at = { x: 0, z: 0 }; G.zoom = 11;
  G.hint = null; G.left = R.seconds; G.over = null; G.fear = 0; G.found = null; G.bot = { wait: 0, sure: 0, x: 0, z: 0 }; G.marks = [];
  sortOut();
}

const keys = {}, input = { hider: 0, seeker: 0 }; // when somebody last touched either side
const playsHider = () => G.mode === 'hider' || G.mode === 'both' && G.time - input.hider < 6 && input.hider > 0;
const playsSeeker = () => G.mode === 'seeker' || G.mode === 'both' && G.time - input.seeker < 4 && input.seeker > 0;

function copyNearest() { const h = G.h; let best = null, bd = R.copyReach; near(h, q => { const d = len(q, h) - .8 * Math.cos(Math.atan2(q.x - h.x, q.z - h.z) - h.yaw); if (d < bd) { bd = d; best = q; } }); return best; }
function copy() { const q = copyNearest(); if (q && !G.over) { G.h.copy = q.look; ui.looks(); } }
function wear() { const h = G.h; if (h.copy && !h.wear && !h.wait && !G.over) { h.wear = R.wearTime; h.look = h.copy; ui.looks(); } }

/** The seeker points somebody out. */
function click(who) { const k = G.cur; if (k.stab || k.wait || G.over || !who) return; k.stab = R.stab; k.who = who; k.tx = who.x; k.tz = who.z; }
function under(px, py) { // whoever is under the cursor
  let best = null, bd = 14; for (const p of G.people) { const s = onScreen(V.seekerVP, p.x, 0, p.z), dx = Math.max(0, Math.abs(s.x - px) - 2), up = s.y - py; if (dx > 12 || up < -4 || up > 1.75 * G.zoom) continue; const d = dx * 2 + Math.abs(up - G.zoom * .9) * .5; if (d < bd) { bd = d; best = p; } } return best;
}
function landed() {
  const k = G.cur, h = G.h, hit = playsSeeker() ? k.who === h : Math.hypot(k.x - h.x, k.z - h.z) < R.hit;
  if (hit) { G.over = 'found'; G.found = { x: h.x, z: h.z }; ui.end(); return; }
  k.wait = R.hourglass; near({ x: k.x, z: k.z }, q => { if (!q.hider && Math.hypot(q.x - k.x, q.z - k.z) < 1.3) q.hop = .5; });
}

function moveCrowd(dt) {
  const h = G.h;
  for (const p of G.people) {
    if (p.hider) continue;
    if (p.hop > 0) { p.hop -= dt; p.y = Math.max(0, Math.sin(p.hop / .5 * Math.PI) * .7); if (p.hop <= 0) p.y = 0; }
    if (p.strolls) {
      if (!p.to || len(p, p.to) < 1 || (p.tired -= dt) < 0) { const a = p.rot + (G.rnd() - .5) * 2.4, d = 4 + G.rnd() * 9; p.to = { x: Math.max(-36, Math.min(36, p.x + Math.sin(a) * d)), z: Math.max(-36, Math.min(36, p.z + Math.cos(a) * d)) }; p.tired = 9; }
      p.rot = mixAngle(p.rot, Math.atan2(p.to.x - p.x, p.to.z - p.z), dt * 3); const s = R.crowdWalk * p.speed * dt; p.x += Math.sin(p.rot) * s; p.z += Math.cos(p.rot) * s; p.phase += s * 4.6; p.amp += (.55 - p.amp) * dt * 5; pushOut(p, .3);
    } else {
      const dx = p.home.x - p.x, dz = p.home.z - p.z, d = Math.hypot(dx, dz);
      if (d > .12) { const s = Math.min(d, dt * .9); p.x += dx / d * s; p.z += dz / d * s; p.phase += s * 5; p.amp += (.4 - p.amp) * dt * 6; }
      else { p.amp *= 1 - dt * 6; p.phase += dt * .4; }
      if (p.arm) p.arm = -2.5 + Math.sin(G.time * 5 + p.mood) * .3;
      p.rot = p.face + Math.sin(G.time * .4 + p.mood) * .25;
    }
  }
  const shove = p => near(p, q => { const dx = q.x - p.x, dz = q.z - p.z, d = Math.hypot(dx, dz) || .01, o = (p.hider ? .66 : .6) - d; if (o > 0 && !q.hider) { const s = p.hider ? o : o * .5; q.x += dx / d * s; q.z += dz / d * s; if (!p.hider) { p.x -= dx / d * s; p.z -= dz / d * s; } } });
  sortOut(); for (const p of G.people) if (p.strolls) shove(p); shove(h); sortOut();
}

function moveHider(dt) {
  const h = G.h; let mx = 0, mz = 0, fast = false;
  if (playsHider()) {
    if (G.mode === 'both') h.yaw += ((keys.a ? 1 : 0) - (keys.d ? 1 : 0)) * dt * 2.3;
    const f = (keys.w ? 1 : 0) - (keys.s ? 1 : 0), s = G.mode === 'both' ? 0 : (keys.a ? 1 : 0) - (keys.d ? 1 : 0);
    mx = Math.sin(h.yaw) * f + Math.cos(h.yaw) * s; mz = Math.cos(h.yaw) * f - Math.sin(h.yaw) * s; fast = keys.shift;
  } else if (!G.still) { // the bot
    const danger = len(h, G.cur);
    if (danger < 5 && h.copy) wear(); if (!h.copy || !h.wear && G.rnd() < dt * .15) copy();
    const open = G.tickets.filter(t => !t.gone && t !== h.skip).sort((a, b2) => len(a, h) - len(b2, h))[0];
    if (open && (danger > 2 || h.wear || G.cur.wait)) { const a = Math.atan2(open.x - h.x, open.z - h.z) + (h.dodge || 0); mx = Math.sin(a); mz = Math.cos(a); if (len(open, h) < .7) mx = mz = 0; }
    const look = danger < 16 ? Math.atan2(G.cur.x - h.x, G.cur.z - h.z) : Math.atan2(mx, mz) || h.yaw; h.yaw = mixAngle(h.yaw, look, dt * 1.1); h.pitch += ((danger < 16 ? .12 : .02) - h.pitch) * dt;
  }
  const l = Math.hypot(mx, mz), was = { x: h.x, z: h.z };
  if (l > .01) { const v = (fast ? R.run : R.walk) * dt; h.x += mx / l * v; h.z += mz / l * v; h.rot = mixAngle(h.rot, Math.atan2(mx, mz), Math.min(1, dt * 11)); h.phase += v * 3.2; h.amp += ((fast ? .95 : .7) - h.amp) * dt * 9; } else h.amp *= 1 - Math.min(1, dt * 9);
  pushOut(h, .32); const r = Math.hypot(h.x, h.z); if (r > 50) { h.x *= 50 / r; h.z *= 50 / r; }
  if (!playsHider() && l > .01) { if (len(h, was) < R.walk * dt * .45) h.stuck += dt; else h.stuck = Math.max(0, h.stuck - dt * .3); if (h.stuck > .35) { h.stuck = 0; h.tries = (h.tries || 0) + 1; h.side = h.tries % 4 ? h.side || 1 : -(h.side || 1); if (h.tries % 6 === 0) h.skip = G.tickets.filter(t => !t.gone).sort((a, b2) => len(a, h) - len(b2, h))[0]; h.dodge = 1.5 * h.side; h.dodgeFor = 1 + (h.tries % 4) * .7; } if (h.dodge && (h.dodgeFor -= dt) < 0) h.dodge = 0; }
  // What they're after.
  const t = G.tickets.find(o => !o.gone && len(o, h) < 1.1); h.work = t ? h.work + dt : 0;
  if (t && h.work > R.ticketTime) { t.gone = true; h.got++; h.work = 0; const a = G.rnd() * 6.283, d = G.rnd() * R.hintWide * .8; G.hint = { x: t.x + Math.cos(a) * d, z: t.z + Math.sin(a) * d, left: R.hintTime }; if (h.got >= R.needed) { G.over = 'away'; ui.end(); } }
  // The borrowed look.
  if (h.wear && (h.wear -= dt) <= 0) { h.wear = 0; h.wait = R.wearWait; h.look = h.own; ui.looks(); }
  if (h.wait && (h.wait -= dt) <= 0) { h.wait = 0; ui.looks(); }
}

function movePointer(dt) {
  const k = G.cur, h = G.h, bot = G.bot, d = Math.hypot(k.x - h.x, k.z - h.z);
  if (!playsSeeker() && !G.still && !k.stab && !k.wait) {
    if ((bot.wait -= dt) < 0) {
      bot.wait = .7 + G.rnd() * 2; const a = G.rnd() * 6.283, about = G.hint && G.rnd() < .7 ? G.hint : G.rnd() < .6 ? h : { x: G.rnd() * 50 - 25, z: G.rnd() * 50 - 25 }, wide = about === h ? 4 + G.rnd() * 12 : 3; bot.x = about.x + Math.cos(a) * wide; bot.z = about.z + Math.sin(a) * wide;
    }
    if (d < 4 && !h.wear) { bot.sure += dt * (h.amp > .3 ? .55 : .22); if (bot.sure > .5) { bot.x = h.x; bot.z = h.z; } if (bot.sure > 1.7 && d < 1.2) { bot.sure = 0; click(h); } } else bot.sure = Math.max(0, bot.sure - dt * .2);
    if (G.rnd() < dt * .035) { let q = null; near({ x: k.x, z: k.z }, o => { if (!o.hider) q = o; }); click(q); }
    k.tx = bot.x; k.tz = bot.z;
  }
  const s = 1 - Math.exp(-dt * (playsSeeker() ? 14 : k.stab ? 9 : 2.6)); if (!k.wait) { k.x += (k.tx - k.x) * s; k.z += (k.tz - k.z) * s; }
  if (k.stab) { k.stab -= dt; const t = 1 - Math.max(0, k.stab) / R.stab; k.lift = t < .45 ? 2.6 + t * 6 : Math.max(0, 5.3 * (1 - (t - .45) / .55)); if (k.stab <= 0) { k.stab = 0; k.lift = 0; landed(); } }
  else if (!G.over) k.lift += (2.7 + Math.sin(G.time * 1.7) * .18 - k.lift) * Math.min(1, dt * 5);
  if (k.wait) k.wait = Math.max(0, k.wait - dt);
  if (d > 1.5) k.turn = mixAngle(k.turn, Math.atan2(h.x - k.x, h.z - k.z), Math.min(1, dt * 2.2));
  G.fear += (Math.max(0, 1 - d / 13) * (G.over ? .6 : 1) - G.fear) * Math.min(1, dt * 4);
}
function pointer() {
  const k = G.cur, f = new THREE.Vector3(Math.sin(k.turn), 0, Math.cos(k.turn)), Y = new THREE.Vector3(0, 1, 0), lean = G.lean ?? .3, ay = Y.clone().addScaledVector(f, lean).normalize(), an = f.clone().addScaledVector(Y, -lean).normalize(), ax = ay.clone().cross(an), B = 1.05;
  if (k.wait) { ay.copy(Y); an.set(Math.sin(G.time * 1.5), 0, Math.cos(G.time * 1.5)); ax.copy(ay).cross(an); }
  return { tip: new THREE.Vector3(k.x, k.lift, k.z), ax: ax.multiplyScalar(B), ay: ay.multiplyScalar(B), an, glass: k.wait > 0, light: Y.clone().addScaledVector(f, -.34).normalize() };
}
function hiderEye() {
  const h = G.h, back = G.first ? -.15 : 3.5, side = G.first ? 0 : .55;
  return new THREE.Vector3(h.x - Math.sin(h.yaw) * back - Math.cos(h.yaw) * side, G.first ? 1.62 : 2.95 - h.pitch * 1.7, h.z - Math.cos(h.yaw) * back + Math.sin(h.yaw) * side);
}
function step(dt) {
  G.time += dt; if (!G.over) { G.left -= dt; if (G.left <= 0) { G.left = 0; G.over = 'time'; ui.end(); } moveHider(dt); }
  moveCrowd(dt); movePointer(dt); if (G.hint && (G.hint.left -= dt) < 0) G.hint = null;
}
