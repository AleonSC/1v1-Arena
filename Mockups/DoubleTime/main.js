'use strict';
const $ = id => document.getElementById(id), view = $('view'), cx = view.getContext('2d');
const calm = matchMedia('(prefers-reduced-motion:reduce)').matches;
const kept = (() => { try { return JSON.parse(localStorage.doubletime2 || '{}'); } catch { return {}; } })();
const keep = () => { try { localStorage.doubletime2 = JSON.stringify({ look: cur, level: $('level').value, vol: $('vol').value, off: $('off').value }); } catch { } };
let tape = null, cur = LOOKS[kept.look] ? kept.look : 'sector', game, band, ac, playing = false, t0 = 0, est = 0, lastP = 0, step = 0, epoch = 0, lastLen = 0, ended = false, seed = 5;
for (const k of ['level', 'vol', 'off']) if (kept[k] != null) $(k).value = kept[k];

// a match that plays itself, stopped at a good moment
function still(look, what) {
  const g = new Game(look, { demo: true, seed: { jazz: 11, metal: 23, mariachi: 7, orchestra: 31, jungle: 5, sector: 9 }[look] }), me = g.me; g.still = true; let t = 0, held = 0, C = g.course;
  const up = () => me.notes.filter(n => !n.done), ok = () => {
    if (what === 'run') return me.lb > 9 && me.phase === 'run' && !me.fall && g.now - me.shot < .05 && me.vs > 7 && g.foe.pos - me.pos > 3 && g.foe.pos - me.pos < 24 && !C.hop(me.pos)[1];
    if (what === 'jump' || what === 'slide') { const h = C.hop(me.pos); return h[0] === what && h[1] > (what === 'jump' ? .02 : .55) && h[1] < (what === 'jump' ? .2 : .8) && me.pos < h[2].z && !me.fall; }
    if (what === 'trip') { if (!held && me.lb > 9.2 && up()[0]?.t < t + .02) { me.f = SLOW; g.judge(me, up()[0], 0); held = 1; } return held && t - me.fall.t > .52; }
    if (what === 'aim') return me.phase === 'aim' && me.notes.filter(n => n.done).length === 3 && up()[0]?.t - t < .2;
    return me.phase === 'reload' && me.shells >= 2 && me.shells < 6 && t - me.shot > .14 && up()[0]?.t - t > .1;
  };
  while (t < 120 && !(t > 1 && ok())) { if (g.over) break; if (what === 'run') for (const n of g.foe.notes) n.err = 0; g.update(t += 1 / 120); } g.shake = 0; if (me.show) me.show = [...me.cross]; return g;
}
function paint(v, look, what) { const r = v.getBoundingClientRect(), d = Math.min(2, devicePixelRatio || 1), w = Math.max(200, r.width * d), W = 1280; v.width = w; v.height = w * r.height / r.width; const c = v.getContext('2d'), k = v.height / H; c.setTransform(k, 0, 0, k, 0, 0); const vw = v.width / k; still(look, what).draw(c, vw); }

function demo() { game = new Game(cur, { demo: true, seed: seed += 13 }); game.bare = true; let t = 0; while (game.me.lb < 5) game.update(t += 1 / 60); game.base = performance.now() / 1000 - t; }
function dress() {
  const L = LOOKS[cur], s = document.documentElement.style; s.setProperty('--bg', L.page[0]); s.setProperty('--ink', L.page[1]); s.setProperty('--hot', L.page[2]); s.setProperty('--face', L.font.replace(/^.*?px /, ''));
  for (const b of $('looks').children) b.setAttribute('aria-pressed', b.dataset.k === cur);
  for (const v of document.querySelectorAll('#steps canvas')) paint(v, cur, v.dataset.w);
}
function choose(k) { cur = k; keep(); dress(); scrollTo({ top: 0, behavior: calm ? 'auto' : 'smooth' }); if (playing) stop(); $('end').hidden = true; $('menu').hidden = false; demo(); }

function sound(what, r, n, q) {
  if (!playing) return; const t = ac.currentTime + .002, S = game.S;
  if (!r?.me && what !== 'dry' && what !== 'shut') { if (what === 'hit') (S.shot ? S.shot(band, t, .04) : band.gun(t, .035, 120)); return; }
  if (what === 'hit') { if (S.shot) S.shot(band, t, q === 3 ? .34 : .24); else { band.gun(t, q === 3 ? .34 : .24); S.lead(band, t, n.m - (q === 1 ? 1 : 0)); } }
  if (what === 'aim') { S.lead(band, t, n.m); band.click(t, .2); } if (what === 'slip') { band.click(t, .3, 500); S.lead(band, t, 50); }
  if (what === 'fire') { S.shot ? S.shot(band, t, .7) : band.gun(t, .8, 70); band.crash(t, q > 7 ? .35 : .16); if (q > 4) for (const m of S.aim.slice(3)) S.lead(band, t + .02, m); }
  if (what === 'shell') { band.click(t, .4, 1700); band.click(t + .05, .3, 2600); if (q === 3) band.click(t + .1, .4, 3100); } if (what === 'shut') { band.click(t, .6, 900); band.click(t + .07, .5, 2200); }
  if (what === 'stumble') { band.thud(t, .7); band.thud(t + .13, .45); band.sag(t); } if (what === 'trip') { band.fall(t); fill4(game.now + .32); band.halt(t, .6); tape?.stop(t + .7); } if (what === 'up') { band.play(t + .05); step = Math.ceil(game.me.lb * 4); } if (what === 'dry') band.click(t, .3, 700); if (what === 'over') band.crash(t, .4);
}
// the recording comes as text after the page; a click in front of it says where it really starts, as every browser adds a little silence
let unpack; const unpacked = new Promise(r => unpack = r).then(async () => {
  const S = SONGS.sector, b = atob(S.tape), u = new Uint8Array(b.length); S.tape = null; for (let i = 0; i < b.length; i++) u[i] = b.charCodeAt(i);
  const x = await new OfflineAudioContext(2, 1, 48000).decodeAudioData(u.buffer), d = x.getChannelData(0); let k = 0; for (let i = 0; i < 48000 * .22; i++) if (Math.abs(d[i]) > Math.abs(d[k])) k = i; const late = k / 48000 - .1, sec = S.sec; S.sec = b => sec(b) + late; S.buf = x;
}).catch(e => console.warn(e));
async function play() {
  ac ??= new (window.AudioContext || window.webkitAudioContext)({ latencyHint: 'interactive' }); band ??= new Band(ac); volume(); await ac.resume(); const S = LOOKS[cur].song; if (S.part && !S.buf) { $('play').textContent = 'Loading the song'; await unpacked; $('play').textContent = 'Play with sound'; if (!S.buf) $('keys').textContent = 'This browser couldn\'t read the song, so you play without it'; }
  tape?.stop(ac.currentTime); tape = S.buf ? new Tape(band, S) : null;
  playing = true; $('menu').hidden = $('end').hidden = true; $('quit').hidden = false; game = new Game(cur, { level: $('level').value, seed: 1 + Math.random() * 1e6 | 0, on: sound }); 
  t0 = est = ac.currentTime + .25; lastP = performance.now() / 1000; est = ac.currentTime; step = -16; epoch = 0; ended = false; lastLen = game.course.N; band.play(ac.currentTime); document.activeElement?.blur();
}
function stop() { playing = false; $('quit').hidden = $('pad').hidden = true; if (ac) ac.suspend(); }
function volume() { if (band) band.out.gain.value = ($('vol').value / 100) ** 1.5 * .74; }
// the band plays whatever is written where you are on the course. g is a moment in the game, T the same moment for the loudspeaker
const beatTime = b => game.now + (game.course.at(b) - game.me.lb) * game.spbOf(game.me);
function playStep(k, T) {
  const S = game.S, me = game.me, N = game.course.N, bars = game.course.bars; let ph = me.phase, b = k / 4, leg = me.leg; if (ph === 'shut') ph = 'reload'; const L = game.len(me);
  if (b >= L) { b -= L; ph = { run: 'aim', aim: 'reload', reload: 'run' }[ph]; if (ph === 'run') leg++; if (me.phase === 'run' && leg === 2) return; } const s = ((Math.round(b * 4) % 16) + 16) % 16, bar = Math.floor(b / 4 + 1e-6);
  if (tape && !(ph === 'run' && me.lock > 0 && b < me.lock - .01)) tape.step(T, game.S.part(ph, Math.min(leg, 2), b), game.spbOf(me) / 4, clamp((me.f - SLOW) / .2, .25, 1));
  if (ph === 'run' && (b < 0 || me.lock !== null && me.phase === 'run' && b < me.lock - .01)) { if (s % 4 === 0) { band.click(T, .55, b < -3.5 ? 2300 : 1700); band.hat(T, .2, .05); } return; }
  const B = Math.max(0, bar) + (leg * bars); S.step(band, B - B % 8 + (Math.max(0, bar) % 8), s, T, ph, game.tier(me)); if (ph !== 'run' || S.part) return;
  const mine = game.course.targets(leg, bar); for (const [q, n] of S.tune[bar % 8]) if (q === s && !mine.some(x => x[0] === q && x[1] === n)) band.pluck(T, n, .15, .6, .3);
}
function fill4(until) { while (beatTime(step / 4) < until) { const t = beatTime(step / 4); if (t > game.now - .02) playStep(step, Math.max(ac.currentTime, t + t0)); step++; } }
function schedule() {
  const me = game.me; if (game.over) { if (!ended) { ended = true; const t = ac.currentTime; if (tape) return tape.grain(t + .03, game.S.sec(game.S.part('end', 2, 0)), .02); for (let i = 0; i < 4; i++) game.S.step(band, 0, 0, t + i * .02, 'aim', 0); } return; }
  if (me.ep !== epoch) { epoch = me.ep; if (me.lock === null || me.phase === 'run' && me.lock === 0 && !me.fall && me.lb >= 0) step = Math.max(Math.ceil(me.lb * 4 - .5), step - Math.round(lastLen * 4)); } lastLen = game.len(me); if (game.hush) return;
  const ahead = ac.currentTime + .12 - t0; while (beatTime(step / 4) < ahead) { const t = beatTime(step / 4) + t0; if (t > ac.currentTime - .03) playStep(step, Math.max(ac.currentTime, t)); step++; }
}
function clock() { const p = performance.now() / 1000, c = ac.currentTime; est += p - lastP; lastP = p; const d = c - est; est += Math.abs(d) > .06 ? d : d * .08; return est - t0 - Math.min(.25, ac.outputLatency || ac.baseLatency || 0); }
function hit(key) { if (playing && !game.over) { game.off = $('off').value / 1000; game.press(0, key, clock() - game.off); } }

let sharp = 1, pace = 16, seen = 0, lastF = 0;
function frame() {
  // too slow for this device? then fewer pixels
  const p = performance.now(); if (p - lastF < 200) { pace += (p - lastF - pace) * .05; if (++seen > 50 && pace > 23 && sharp > .7) { sharp *= .8; seen = 0; } } lastF = p;
  const r = view.getBoundingClientRect(), d = Math.min(2, devicePixelRatio || 1) * sharp, w = Math.round(r.width * d), h = Math.round(r.height * d); if (view.width !== w || view.height !== h) { view.width = w; view.height = h; }
  if (playing) { schedule(); const n = clock(); if (n > game.now) game.update(n); const me = game.me; $('pad').hidden = !(touch && me.phase === 'aim' && !me.hole); if (game.over && n > game.over.t + 1.7 && $('end').hidden) finish(); }
  else if (!calm) { const n = performance.now() / 1000 - game.base; if (n - game.now > .5) game.base += n - game.now; else game.update(n); if (game.over && n > game.over.t + 3) demo(); }
  const k = h / H; cx.setTransform(k, 0, 0, k, 0, 0); game.draw(cx, w / k); requestAnimationFrame(frame);
}
function finish() { const s = game.me.st, n = s.perfect + s.good + s.late + s.miss; $('sum').textContent = `${s.perfect} of ${n} perfect, ${s.miss} missed, best streak ${game.me.best}, rings ${game.me.rings.join(', ')}`; $('end').hidden = false; $('quit').hidden = true; }

let touch = false; if (matchMedia('(pointer:coarse)').matches) $('keys').textContent = 'Tap to shoot, arrow buttons to aim';
$('play').onclick = $('again').onclick = play; $('quit').onclick = () => choose(cur);
view.addEventListener('pointerdown', e => { touch = e.pointerType === 'touch'; if (!playing) return; e.preventDefault(); const n = game.me.notes.find(n => !n.done); if (game.me.phase === 'aim' && n?.kind === 'aim') return; hit('fire'); });
for (const b of $('pad').children) b.addEventListener('pointerdown', e => { e.preventDefault(); hit(b.dataset.d); });
$('menu').addEventListener('pointerdown', e => touch = e.pointerType === 'touch');
const KEYS = { Space: 'fire', Enter: 'fire', KeyJ: 'fire', KeyF: 'fire', ArrowLeft: 'left', ArrowRight: 'right', ArrowUp: 'up', ArrowDown: 'down', KeyA: 'left', KeyD: 'right', KeyW: 'up', KeyS: 'down' };
addEventListener('keydown', e => { if (!playing || game.over) return; if (e.code === 'Escape') return choose(cur); const k = KEYS[e.code]; if (!k) return; e.preventDefault(); if (!e.repeat) hit(k); });
document.addEventListener('visibilitychange', () => { if (playing) document.hidden ? ac.suspend() : ac.resume(); });
$('vol').oninput = () => { volume(); keep(); }; $('level').onchange = keep; const showOff = () => $('offv').textContent = $('off').value + ' ms'; $('off').oninput = () => { showOff(); keep(); }; showOff();

$('looks').innerHTML = Object.entries(LOOKS).map(([k, L]) => `<button data-k="${k}" style='--f:${L.font.replace(/^.*?px /, '')}'><canvas></canvas><span><b>${L.name}</b>${L.what}</span></button>`).join('');
for (const b of $('looks').children) b.onclick = () => choose(b.dataset.k);
demo(); requestAnimationFrame(frame);
const cards = () => { for (const b of $('looks').children) paint(b.firstChild, b.dataset.k, 'run'); dress(); }; cards();
const FONTS = ['400 40px "Archivo Black"', '400 40px "New Rocker"', '400 40px "Ranchers"', 'italic 900 40px "Playfair Display"', '400 40px "Dela Gothic One"', '800 40px "Tektur"'];
Promise.all([...FONTS.map(f => document.fonts.load(f, 'Aa¡+')), document.fonts.load('40px "Noto Music"', '\u{1D11E}\u{1D122}\u{1D191}\u{1D192}'), document.fonts.load('40px "Dela Gothic One"', LOOKS.sector.signs.join('') + '第七区')]).then(cards, () => { });
