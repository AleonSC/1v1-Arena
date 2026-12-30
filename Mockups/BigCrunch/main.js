// Input, words on screen, and the loop.
(function () {
const $ = s => document.querySelector(s), { Sim, Bot, POWERS, STEP } = BC, IDS = Object.keys(LOOKS), body = document.body;
const ICON = { halo: '<circle cx="12" cy="12" r="8.5"/><circle cx="12" cy="12" r="3"/>', swift: '<path d="M4 7h9M2 12h14M4 17h9M15 6l6 6-6 6"/>', white: '<circle cx="12" cy="12" r="3.4"/><path d="M12 2v4M12 18v4M2 12h4M18 12h4M5 5l2.6 2.6M16.4 16.4 19 19M19 5l-2.6 2.6M7.6 16.4 5 19"/>', famine: '<path d="M3 11a9 9 0 0 1 18 0zM3 11l3 4 3-4 3 4 3-4 3 4 3-4M5 18a9 7 0 0 0 14 0"/>', lead: '<path d="M7 9h10l3 11H4zM9 9a3 3 0 1 1 6 0"/>', quake: '<path d="M2 13h4l2-7 4 13 3-9 2 5h5"/>' };
let sim, bots, view, look = 0, demo = true, held = false, acc = 0, last = 0, keys = {}, mouse = { x: 0, y: 0, has: false }, stick = null, rounds = [0, 0], overT = 0, slow = 0, seed = Date.now() % 99999;

$('#looks').innerHTML = IDS.map((id, i) => `<button id="look-${id}" data-i="${i}"><b>${i + 1}</b>${LOOKS[id].name}</button>`).join('');
$('#powers').innerHTML = POWERS.map((p, i) => `<button id="pw-${p.id}" class="${p.good ? 'good' : 'bad'}" data-i="${i}" title="${p.name}: ${p.what}"><kbd>${p.key}</kbd><svg viewBox="0 0 24 24">${ICON[p.id]}</svg><span>${p.name}</span><i></i></button>`).join('');
const pw = [...document.querySelectorAll('#powers button')], side = [$('#p1'), $('#p2')].map(e => ({ n: e.querySelector('strong'), hole: e.querySelector('.hole'), pct: e.querySelector('.pct'), on: e.querySelector('.on'), e }));

function start(play) { demo = !play; sim = new Sim(seed++); bots = [demo ? new Bot(0, .7) : null, new Bot(1, demo ? .7 : .5)]; overT = 0; view.fresh = true; view.rings = []; body.classList.toggle('demo', demo); body.classList.remove('over'); say(''); }
function setLook(i) { look = i; body.dataset.look = IDS[i]; view.look(IDS[i]); document.querySelectorAll('#looks button').forEach((b, k) => b.setAttribute('aria-pressed', k === i)); try { localStorage.setItem('bigcrunch-look', IDS[i]); } catch (e) { } }
let sayT = 0; function say(t, sub, secs) { $('#say').innerHTML = t ? `<b>${t}</b>${sub ? `<span>${sub}</span>` : ''}` : ''; sayT = secs || 1.6; }

function input() {
  const I = sim.G[0].in; let x = (keys.KeyD || keys.ArrowRight ? 1 : 0) - (keys.KeyA || keys.ArrowLeft ? 1 : 0), z = (keys.KeyS || keys.ArrowDown ? 1 : 0) - (keys.KeyW || keys.ArrowUp ? 1 : 0);
  if (stick) { x = stick.dx; z = stick.dy; }
  I.mx = x; I.mz = z; I.hold = !!(mouse.down || keys.Space);
  const p = mouse.has && view.aimAt(mouse.x, mouse.y), g = sim.G[0], f = sim.G[1]; if (p) { I.ax = p.x - g.x; I.az = p.z - g.z; } else { I.ax = f.x - g.x; I.az = f.z - g.z; }
}
function events() {
  for (const e of sim.events) {
    Sound.event(e, sim); const g = sim.G[e.who], c = g && LOOKS[IDS[look]].team[Math.min(1, e.who)];
    if (e.t === 'throw') view.wave(g.x, g.z, c, 9);
    if (e.t === 'merge') { view.wave(e.x, e.z, '#ffffff', 18); view.shake = 1.4; }
    if (e.t === 'cast') { const p = POWERS[e.k], t = sim.G[p.good ? e.who : 1 - e.who]; view.wave(t.x, t.z, p.good ? c : '#ff3050', 20); view.wave(g.x, g.z, c, 12); if (p.id === 'quake') view.shake = 1; if (!demo) say(p.name, (e.who ? 'Rival: ' : '') + (e.who ? { halo: 'your throws bounce off them', swift: 'they grab twice as fast', white: 'their hole shrinks', famine: 'your hole eats faster', lead: 'you can hardly move', quake: 'your planets shake loose' }[p.id] : p.what), 1.5); }
    if (e.t === 'over') { view.shake = 1; const you = e.loser === 0; if (!demo) rounds[1 - e.loser]++; body.classList.add('over');
      const who = demo ? (you ? 'Left' : 'Right') : you ? 'You' : 'Rival'; say(demo ? (you ? 'Right god wins' : 'Left god wins') : you ? 'You lose' : 'You win', e.how === 'crunch' ? `${who === 'You' ? 'Your' : who === 'Rival' ? "The rival's" : `The ${who.toLowerCase()}`} hole got too big and swallowed the universe` : `${who === 'You' ? 'You ran' : who === 'Rival' ? 'The rival ran' : `The ${who.toLowerCase()} one ran`} out of planets: a rogue black hole`, 99); }
  }
  sim.events.length = 0;
}
function hud() {
  side.forEach((s, i) => { const g = sim.G[i], m = Math.min(100, g.m); s.n.textContent = g.n.toLocaleString('en-US'); s.hole.style.left = m + '%'; s.hole.style.setProperty('--r', .55 + m / 70); s.pct.textContent = Math.round(m) + '%'; s.e.classList.toggle('hot', m > 72 && !sim.over); s.e.classList.toggle('low', g.n < 1400 && !sim.over); s.on.textContent = POWERS.filter((p, k) => g.on[k] > 0).map(p => p.name).join(', '); });
  pw.forEach((b, k) => { const g = sim.G[0]; b.style.setProperty('--cd', g.cd[k] / POWERS[k].cd); b.classList.toggle('ready', g.cd[k] <= 0); });
}
function frame(now) {
  requestAnimationFrame(frame); if (held) return; let dt = Math.min(.05, (now - last) / 1000 || 0); last = now; acc += dt; let n = 0;
  if (!demo) input();
  while (acc >= STEP && n++ < 3) { acc -= STEP; bots.forEach(b => b && b.think(sim, STEP)); sim.step(); events(); } if (n >= 3) acc = 0;
  if (sayT > 0 && (sayT -= dt) <= 0) say('');
  if (sim.over && (overT += dt) > (demo ? 7 : 1e9)) start(false);
  view.draw(sim, dt); hud(); Sound.tick(sim);
  slow = slow * .97 + (dt > .03 ? .03 : 0); if (slow > .75 && dprMax > .8) { dprMax = Math.max(.75, dprMax * .75); slow = 0; size(); } // fewer pixels if it stutters
}
let dprMax = 1.75; function size() { const s = $('#stage'); view.size(s.clientWidth, s.clientHeight, Math.min(devicePixelRatio || 1, dprMax)); }

const c = $('#c'), xy = e => { const r = c.getBoundingClientRect(); mouse.x = e.clientX - r.left; mouse.y = e.clientY - r.top; mouse.has = true; };
c.addEventListener('pointerdown', e => { Sound.start(); if (demo || sim.over && sim.over.t > 1.5) { start(true); return; } c.setPointerCapture(e.pointerId); if (e.pointerType === 'touch' && e.clientX < innerWidth * .42) { stick = { id: e.pointerId, x: e.clientX, y: e.clientY, dx: 0, dy: 0 }; return; } if (e.button) return; xy(e); mouse.down = true; mouse.id = e.pointerId; });
c.addEventListener('pointermove', e => { if (stick && e.pointerId === stick.id) { stick.dx = Math.max(-1, Math.min(1, (e.clientX - stick.x) / 50)); stick.dy = Math.max(-1, Math.min(1, (e.clientY - stick.y) / 50)); } else xy(e); });
const up = e => { if (stick && e.pointerId === stick.id) stick = null; else mouse.down = false; }; c.addEventListener('pointerup', up); c.addEventListener('pointercancel', up); c.addEventListener('contextmenu', e => e.preventDefault());
addEventListener('keydown', e => { if (e.ctrlKey || e.metaKey || e.altKey) return; const d = e.code.match(/^Digit([1-4])$/); if (d) return setLook(d[1] - 1); if (e.code === 'KeyM') return void ($('#mute').textContent = Sound.mute() ? 'Sound on' : 'Sound off'); if (/^(Arrow|Space)/.test(e.code) && !e.target.closest('button')) e.preventDefault(); if (e.repeat) return; if (e.code === 'Enter' && !e.target.closest('button')) { Sound.start(); return start(true); } keys[e.code] = true; if (!demo) { const k = POWERS.findIndex(p => 'Key' + p.key === e.code); if (k >= 0) sim.G[0].in.cast = k; } });
addEventListener('keyup', e => keys[e.code] = false); addEventListener('blur', () => { keys = {}; mouse.down = false; }); addEventListener('resize', size);
$('#looks').addEventListener('click', e => { const b = e.target.closest('button'); if (b) { setLook(+b.dataset.i); b.blur(); } });
$('#powers').addEventListener('click', e => { const b = e.target.closest('button'); if (b && !demo) { sim.G[0].in.cast = +b.dataset.i; b.blur(); } });
$('#play').addEventListener('click', e => { Sound.start(); e.target.blur(); start(true); }); $('#mute').addEventListener('click', e => { e.target.textContent = Sound.mute() ? 'Sound on' : 'Sound off'; e.target.blur(); });

view = new View(c); size(); let first = 0; try { first = Math.max(0, IDS.indexOf(localStorage.getItem('bigcrunch-look'))); } catch (e) { } setLook(first); start(false);
for (let i = 0; i < 200 && !window.SHOT; i++) { bots.forEach(b => b.think(sim, STEP)); sim.step(); } sim.events.length = 0; requestAnimationFrame(frame);

// set scenes for the pictures
window.mock = { get sim() { return sim; }, get demo() { return demo; }, view, start, setLook, hold(v) { held = v; },
  still(id, kind) {
    held = true; setLook(IDS.indexOf(id)); demo = false; body.classList.remove('demo', 'over'); say(''); sim = new Sim(4); bots = []; const [a, b] = sim.G; view.close = 0; view.rings = []; view.shake = 0;
    if (!mock.base) { a.m = 34; b.m = 58; for (let i = 0; i < 260; i++) { a.in.ax = b.x - a.x; a.in.az = b.z - a.z; b.in.ax = -1; b.in.az = 0; a.in.mz = b.in.mz = 0; a.in.mx = i < 70 ? .5 : -.05; b.in.mx = i < 90 ? -.3 : 0; if (i === 60) a.in.hold = true; if (i === 125) a.in.hold = false; if (i === 150) { a.in.hold = false; } if (kind === 'fight' && i === 128) break; sim.step(); } }
    if (kind === 'fight') { a.in.hold = false; for (let i = 0; i < 15; i++) { b.in.hold = true; sim.step(); } a.threw = .8; b.on[3] = 3; a.cd = [0, 9, 0, 18, 0, 5]; b.cast = 0; }
    if (kind === 'gods' || kind === 'gods2') { const who = kind === 'gods' ? 0 : 1; view.close = who + 1; sim.G[who].gx = who ? -.7 : .8; sim.G[who].gz = .15; sim.G[1 - who].gx = 0; a.wind = b.wind = 0; }
    view.fresh = true; view.time.value = 7; for (let i = 0; i < 3; i++) view.draw(sim, i ? .016 : 0, true); sim.events.length = 0; hud();
  } };
})();
