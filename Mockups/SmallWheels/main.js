// Small Wheels: hands, sound, points on the screen, and what starts when
{
const $ = id => document.getElementById(id), { Game, Brain, Rules, Spots, Park } = Sim, still = matchMedia('(prefers-reduced-motion:reduce)').matches;
const Moves = [ // what, key, another one, gamepad button
  ['left', 'KeyA', 'ArrowLeft'], ['right', 'KeyD', 'ArrowRight'], ['up', 'KeyW', 'ArrowUp'], ['down', 'KeyS', 'ArrowDown'],
  ['jump', 'Space', 'Enter', 0], ['kick', 'KeyJ', 'KeyF', 2], ['shove', 'KeyK', 'KeyG', 3], ['grab', 'KeyL', 'KeyH', 1], ['manual', 'ShiftLeft', 'ShiftRight', 7], ['spinL', 'KeyQ', '', 4], ['spinR', 'KeyE', '', 5], ['reset', 'KeyR', '', 8]];
document.querySelector('#keys tbody').innerHTML = [['Steer, in the air: lean', 'A D', 'Left stick'], ['Faster, in the air: lean forward', 'W', 'Stick up'], ['Brake, in the air: lean back', 'S', 'Stick down'], ['Rotate, hold for a 360', 'Q E', 'LB RB'], ['Ollie', 'Space', 'A'], ['Kickflip', 'J or F', 'X'], ['Shove-it', 'K or G', 'Y'], ['Grab', 'Hold L or H', 'Hold B'], ['Manual', 'Hold Shift', 'Hold RT'], ['Back to the checkpoint', 'R', 'Back'], ['Pause', 'Esc', '']]
  .map(r => `<tr>${r.map(c => `<td>${c}</td>`).join('')}</tr>`).join('');

// ------------------------------------------------------------ hands
const down = new Set(), hit = new Set(), touch = { x: 0, y: 0 };
addEventListener('keydown', e => { if (e.repeat) { if (mode && /Space|Arrow|Enter/.test(e.code)) e.preventDefault(); return; } if (e.code === 'Escape' || e.code === 'KeyP') return pause(); if (!mode || held) return; if (/Space|Arrow|Enter/.test(e.code)) e.preventDefault(); down.add(e.code); hit.add(e.code); });
addEventListener('keyup', e => down.delete(e.code)); addEventListener('blur', () => { down.clear(); if (mode === 'solo') pause(true); });
function read() {
  const pad = [...(navigator.getGamepads?.() || [])].find(Boolean), s = {};
  for (const [k, a, b, n] of Moves) s[k] = [a, b].some(c => down.has(c) || hit.has(c)) || n !== undefined && pad?.buttons[n]?.pressed || touch[k] || 0;
  const X = pad && Math.abs(pad.axes[0]) > .2 ? pad.axes[0] : 0, Y = pad && Math.abs(pad.axes[1]) > .3 ? -pad.axes[1] : 0;
  s.x = Math.max(-1, Math.min(1, s.right - s.left + X + touch.x)); s.y = Math.max(-1, Math.min(1, s.up - s.down + Y + touch.y));
  s.turn = s.spinR - s.spinL || (touch.spin ? s.x < 0 ? -1 : 1 : 0);
  return s;
}
const stick = document.querySelector('.stick'), knob = stick.firstChild;
const drag = e => { const b = stick.getBoundingClientRect(), x = (e.clientX - b.x) / b.width * 2 - 1, y = 1 - (e.clientY - b.y) / b.height * 2, l = Math.max(1, Math.hypot(x, y)); touch.x = x / l; touch.y = Math.abs(y / l) > .5 ? y / l : 0; knob.style.transform = `translate(${x / l * 40}px,${-y / l * 40}px)`; };
stick.onpointerdown = e => { stick.setPointerCapture(e.pointerId); drag(e); }; stick.onpointermove = e => { if (stick.hasPointerCapture(e.pointerId)) drag(e); }; stick.onpointerup = stick.onpointercancel = () => { touch.x = touch.y = 0; knob.style.transform = ''; };
document.querySelectorAll('#pad button').forEach(b => { b.onpointerdown = () => touch[b.dataset.k] = 1; b.onpointerup = b.onpointercancel = b.onpointerleave = () => touch[b.dataset.k] = 0; });

// ------------------------------------------------------------ sound
let ac, noise, rolls = [];
function wake() {
  if (ac) return ac.resume();
  try { ac = new AudioContext(); } catch { return; }
  noise = ac.createBuffer(1, ac.sampleRate * 2, ac.sampleRate); const d = noise.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
  rolls = [0, 1].map(() => { const s = ac.createBufferSource(), f = ac.createBiquadFilter(), g = ac.createGain(); s.buffer = noise; s.loop = true; f.type = 'bandpass'; f.Q.value = 1.4; g.gain.value = 0; s.connect(f).connect(g).connect(ac.destination); s.start(); return { f, g }; });
}
function hiss(freq, long, vol, to = freq, q = 1, late = 0) { if (!ac) return; const t = ac.currentTime + late, s = ac.createBufferSource(), f = ac.createBiquadFilter(), g = ac.createGain(); s.buffer = noise; f.type = 'bandpass'; f.Q.value = q; f.frequency.setValueAtTime(freq, t); f.frequency.exponentialRampToValueAtTime(to, t + long); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + long); s.connect(f).connect(g).connect(ac.destination); s.start(t, Math.random()); s.stop(t + long); }
function tone(freq, long, vol, to = freq, type = 'triangle', late = 0) { if (!ac) return; const t = ac.currentTime + late, o = ac.createOscillator(), g = ac.createGain(); o.type = type; o.frequency.setValueAtTime(freq, t); o.frequency.exponentialRampToValueAtTime(to, t + long); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + long); o.connect(g).connect(ac.destination); o.start(t); o.stop(t + long); }
const click = v => { hiss(2600, .05, v, 1200, 2); tone(320, .06, v * .5, 140); };
const sounds = { hop: () => click(.6), launch: () => click(.25), land: () => { click(.7); hiss(500, .12, .4, 200); }, sloppy: () => { click(.5); hiss(300, .3, .3); }, kick: () => hiss(900, .3, .12, 2600, 3), spin: () => hiss(500, .4, .1, 1100, 2), shove: () => hiss(2200, .35, .12, 700, 3), grind: () => { click(.5); hiss(3200, .5, .15, 2400, 4); },
  tag: () => { hiss(5200, .55, .3, 7000, .8); }, bank: () => [523, 659, 784].forEach((f, i) => tone(f, .16, .12, f, 'square', i * .06)), crash: () => { for (let i = 0; i < 5; i++) hiss(1800 - i * 200, .06, .5, 700, 2, i * .11 + i * i * .012); tone(160, .3, .4, 60); }, knock: () => tone(110, .25, .6, 50), finish: () => [523, 659, 784, 1047, 1319].forEach((f, i) => tone(f, .3, .15, f, 'square', i * .09)), 'off course': () => tone(700, .8, .2, 90, 'sine'), time: () => tone(440, .7, .2, 220, 'sawtooth') };

// ------------------------------------------------------------ points on the screen
const halves = [...document.querySelectorAll('.half')].map((el, p) => { el.innerHTML = `<div class="me"><div class="name"></div><div class="score fat"></div></div><div class="say fat"></div><div class="combo"><div class="tricks"></div><div class="pot fat"></div><div class="link"><i></i></div></div><div class="prey fat"></div>`; const q = c => el.querySelector(c); return { el, name: q('.name'), score: q('.score'), say: q('.say'), combo: q('.combo'), tricks: q('.tricks'), pot: q('.pot'), link: q('.link'), bar: q('.link i'), prey: q('.prey'), list: [], shown: 0 }; });
const marks = document.querySelectorAll('#way i');
const text = (el, t) => { if (el.textContent !== t) el.textContent = t; };
function shout(p, t, colour = '#fff') { if (!mode || !views.includes(p)) return; const s = halves[p].say; s.textContent = t; s.style.color = colour; s.classList.remove('go'); void s.offsetWidth; s.classList.add('go'); }
function hud(dt) {
  halves.forEach((H, p) => {
    const r = game.r[p], mine = views.includes(p);
    H.shown += (r.score - H.shown) * Math.min(1, dt * 10); if (Math.abs(r.score - H.shown) < 6) H.shown = r.score;
    text(H.score, Math.round(H.shown).toLocaleString('en-US')); const far = r.done ? 1 : Math.min(1, r.far / (Park.Long - 2)); marks[p].style.left = far * 100 + '%';
    H.combo.style.visibility = mine && r.pot > 0 ? '' : 'hidden';
    if (r.pot > 0) { text(H.tricks, H.list.slice(-4).join(' + ')); text(H.pot, `${Math.round(r.pot).toLocaleString('en-US')} ×${Math.max(1, r.times)}`); H.link.style.visibility = r.linking || r.onTwo ? 'inherit' : 'hidden'; H.bar.style.width = 100 * (r.onTwo ? r.manualLeft / Rules.Manual : r.linkLeft / Rules.Link) + '%'; }
    const o = game.r[1 - p], at = mine && o.pot > 0 && !o.done && world.on(p, world.riders[1 - p].at.clone().setY(world.riders[1 - p].at.y + 2.9));
    H.prey.style.display = at ? '' : 'none'; if (at) { H.prey.style.left = at[0] * 100 + '%'; H.prey.style.top = at[1] * 100 + '%'; H.prey.style.color = Art.Light[1 - p]; text(H.prey, game.worth(o).toLocaleString('en-US')); }
  });
  const s = Math.ceil(game.left); text($('clock'), ready > 0 ? String(Math.ceil(ready)) : `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`);
}
function happen(e) {
  world.happen(e);
  if (!mode) return;
  if (e.what !== 'launch' || e.long > .8) sounds[e.what]?.();
  const H = halves[e.who];
  if (e.what === 'trick' && e.kind !== 'Air') { if (game.r[e.who].pot <= e.much + 1) H.list.length = 0; H.list.push((e.n > 1 ? e.n + '× ' : '') + e.kind + (e.steal ? ' (double)' : '')); }
  else if (e.what === 'finish') { shout(e.who, `${e.first ? 'Home first!' : 'Home!'} +${e.much.toLocaleString('en-US')}`, '#c6ff4d'); if (e.first && game.left > 1) shout(1 - e.who, `${Rules.After} seconds left!`, '#ff9ab8'); }
  else if (e.what === 'off course') { shout(e.who, 'Off the course!', '#ff9ab8'); H.list.length = 0; }
  else if (e.what === 'used') shout(e.who, `${Spots[e.spot].name}: used up`, '#fff');
  else if (e.what === 'crash') { shout(e.who, 'Slam!', '#ff9ab8'); H.list.length = 0; }
  else if (e.what === 'bank') { if (!H.stole) shout(e.who, '+' + e.much.toLocaleString('en-US'), '#c6ff4d'); H.stole = false; H.list.length = 0; }
  else if (e.what === 'tag' && e.stolen) { H.stole = true; shout(e.who, `Took the ${Spots[e.spot].name}`, '#ffe14a'); shout(1 - e.who, `Lost the ${Spots[e.spot].name}`, '#fff'); }
  else if (e.what === 'knock') { shout(e.who, e.much ? `Stole ${e.much.toLocaleString('en-US')}` : 'Shoved!', '#ffe14a'); H.list.length = 0; }
  else if (e.what === 'time') views.forEach(p => shout(p, 'Time!'));
}

// ------------------------------------------------------------ what starts when
const views = [0]; // whose eyes: one player at a machine
let world, game, brains, mode = '', held = false, ready = 0, acc = 0, before = 0, ending = 0, level = .5;
const show = id => { for (const k of ['menu', 'keys', 'end', 'pause', 'load']) $(k).hidden = k !== id; };
function start(m) {
  mode = m; held = false; ending = 0; acc = 0; ready = m ? 3 : 0; down.clear(); hit.clear();
  game = new Game(); const s = () => Math.floor(Math.random() * 1e6);
  brains = [m === 'watch' || !m ? new Brain(Math.max(level, m ? 0 : .8), s()) : null, new Brain(m ? level : .8, s())];
  world.clean(); world.eyes.forEach(e => { e.set = e.lost = false; e.lap = 0; });
  halves.forEach((H, p) => { H.list.length = 0; H.shown = 0; H.name.textContent = brains[p] ? (p ? 'bot blue' : 'bot red') : 'you'; });
  $('hud').hidden = !m; $('pad').classList.toggle('on', m === 'solo'); show(m ? '' : 'menu');
}
function pause(only) { if (!mode || game.over) return; if (only && held) return; held = !held; show(held ? 'pause' : ''); down.clear(); if (held) $('go').focus(); }
// The rules run 60 times a second and screens don't: what's drawn lies between the last two steps
let last = [];
const keep = r => ({ of: r, state: r.state, pos: { ...r.pos }, vel: { ...r.vel }, yaw: r.yaw, airTime: r.airTime, kick: r.kick, shove: r.shove, spin: r.spin, railAt: r.railAt });
function between(t) {
  const r = game.r.map((now, p) => {
    const a = last[p]; if (!a || a.of !== now || a.state !== now.state || Math.hypot(a.pos.x - now.pos.x, a.pos.z - now.pos.z) > 1.5) return now;
    const o = Object.create(now), mix = (x, y) => x + (y - x) * t, v = (x, y) => ({ x: mix(x.x, y.x), y: mix(x.y, y.y), z: mix(x.z, y.z) });
    o.pos = v(a.pos, now.pos); o.vel = v(a.vel, now.vel); o.yaw = a.yaw + ((now.yaw - a.yaw) % 360 + 540) % 360 * t - 180 * t; o.spin = mix(a.spin, now.spin); o.railAt = mix(a.railAt, now.railAt);
    for (const k of ['airTime', 'kick', 'shove']) if (now[k] >= a[k] && a[k] >= 0) o[k] = mix(a[k], now[k]);
    return o;
  });
  return Object.create(game, { r: { value: r } });
}
function frame(now) {
  requestAnimationFrame(frame);
  const dt = Math.min(.1, (now - before) / 1000 || 0); before = now;
  const run = !held && (mode || !still);
  if (run) {
    if (ready > 0) ready -= dt; else acc += dt;
    for (let n = 0; acc >= Rules.Dt && n < 7; n++) { acc -= Rules.Dt; last = game.r.map(keep); game.step(...[0, 1].map(p => brains[p] ? brains[p].think(game, p) : read())); hit.clear(); game.events.forEach(happen); game.events.length = 0; }
    if (!mode && game.over) start('');
    if (game.over && mode && (ending += dt) > 2.6 && $('end').hidden) {
      const w = game.winner, [a, b] = game.r.map(r => r.score.toLocaleString('en-US'));
      $('won').textContent = mode === 'solo' ? w ? 'Bot wins' : 'You win' : w ? 'Blue wins' : 'Red wins'; $('won').style.color = Art.Light[w];
      $('sum').textContent = `${a} to ${b}. ${game.r.map((r, p) => `${p ? 'Blue' : 'Red'} ${r.done ? `got home in ${Math.round(r.took)} seconds` : 'never got home'}`).join(', ')}.`; show('end'); $('again').focus();
    }
  }
  rolls.forEach((o, p) => { const r = game.r[p], on = mode && !held && views.includes(p) && (r.state === 'ride' || r.state === 'grind'); o.g.gain.setTargetAtTime(on ? .035 + r.speed * .004 : 0, ac.currentTime, .03); o.f.frequency.setTargetAtTime(r.state === 'grind' ? 3000 : 300 + r.speed * 60, ac.currentTime, .05); });
  world.draw(between(held ? 1 : acc / Rules.Dt), run ? dt : 0, { eyes: views, orbit: !mode, won: game.over ? game.winner : -1 });
  if (mode) hud(dt);
}
async function boot() {
  await Promise.race([Promise.all(['40px Chango', '40px "Sedgwick Ave Display"', '40px "Permanent Marker"'].map(f => document.fonts.load(f))), new Promise(r => setTimeout(r, 4000))]).catch(() => {});
  const g = $('logo').getContext('2d'); Art.piece(g, 'SMALL', 560, 150, 210, ['#ff5c7a', '#ff2d4a', Art.Ink, '#fff'], -.05, 0); Art.piece(g, 'WHEELS', 700, 345, 220, ['#5fe0ff', '#1f7bff', Art.Ink, '#fff'], -.03, 6); Art.mark(g, 'crown', 200, 60, 48, '#ffe14a', -.25); Art.mark(g, 'bolt', 1180, 130, 62, '#ffe14a', .2);
  await new Promise(r => setTimeout(r, 30));
  world = new View.World($('gl')); start(''); requestAnimationFrame(frame);
}
for (const m of ['solo', 'watch']) $(m).onclick = () => { wake(); start(m); };
$('how').onclick = () => { show('keys'); $('back').focus(); }; $('back').onclick = () => show('menu');
$('again').onclick = () => start(mode); $('quit').onclick = $('leave').onclick = () => start(''); $('go').onclick = () => pause();
const levels = () => document.querySelectorAll('#level button').forEach(b => b.setAttribute('aria-pressed', +b.dataset.l === level)); document.querySelectorAll('#level button').forEach(b => b.onclick = () => { level = +b.dataset.l; levels(); }); levels();
boot().catch(e => { show('load'); $('load').textContent = 'This needs WebGL, and the browser would not start it.'; console.error(e); });
window.Wheels = { get game() { return game; }, get world() { return world; }, start, step(n, blind) { for (let i = 0; i < n; i++) { game.step(...[0, 1].map(p => (brains[p] ||= new Brain(.9, 5)).think(game, p))); game.events.forEach(happen); game.events.length = 0; world.draw(game, Rules.Dt, { eyes: views, orbit: !mode, blind }); } hud(1); }, skip() { ready = 0; }, hold(v) { held = v; } };
}
