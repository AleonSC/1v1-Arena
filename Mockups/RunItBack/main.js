// Turns, buttons, the camera's lettering and the cards between tapes.
(() => {
const { Rules, Dt, clamp } = Sim, $ = id => document.getElementById(id), You = 0, Rival = 1;
const Wear = ['New tape', 'Worn tape', 'Wrecked tape'];
const WearSays = ['The ghost runs the whole line with you.', 'No ghost. Only the stickers of the moves you filmed.', 'Nothing left on it. You go from memory.'];
let stage, deck, phase = null, time = 0, paused = false, last = 0, bank = 0, via = 'keys', match = null, runner, shown = [null, null], pops = [], firstWear = 0;

// ---- Buttons ----
const down = {}, hit = {}, stick = { x: 0, y: 0 }, look = { x: 0, y: 0 };
const Keys = { KeyW: 'up', KeyS: 'back', KeyA: 'left', KeyD: 'right', Space: 'jump', ShiftLeft: 'slide', ShiftRight: 'slide', KeyC: 'slide', KeyF: 'flip', KeyR: 'skip', Enter: 'ok', ArrowLeft: 'lookL', ArrowRight: 'lookR', ArrowUp: 'lookU', ArrowDown: 'lookD', KeyM: 'mute', KeyP: 'pause', Escape: 'pause' };
const press = n => { if (!down[n]) hit[n] = true; down[n] = true; }, lift = n => { down[n] = false; };
addEventListener('keydown', e => { const n = Keys[e.code]; if (!n || e.ctrlKey || e.metaKey) return; if (e.target.closest?.('button') && (e.code === 'Enter' || e.code === 'Space')) return; e.preventDefault(); if (!e.repeat) { via = 'keys'; press(n); if (n === 'pause') pause(!paused); if (n === 'mute') mute(); } });
addEventListener('keyup', e => { const n = Keys[e.code]; if (n) lift(n); });
addEventListener('blur', () => { for (const k in down) down[k] = false; });
const locked = () => document.pointerLockElement === $('screen');
const lock = () => { if (via === 'touch' || !matchMedia('(pointer:fine)').matches) return; try { const p = $('screen').requestPointerLock?.(); p?.catch?.(() => {}); } catch {} };
let drag = null, wasLocked = false;
document.addEventListener('pointerlockchange', () => { if (locked()) wasLocked = true; else if (wasLocked) { wasLocked = false; if (phase && phase.plays && !paused) pause(true); } });
$('screen').addEventListener('pointerdown', e => {
  if (e.pointerType === 'touch') { via = 'touch'; document.body.classList.add('touch'); drag = { id: e.pointerId, x: e.clientX, y: e.clientY }; return; }
  via = 'keys'; if (!phase?.plays) return;
  if (!locked()) lock(); else if (e.button === 0) press('flip'); else if (e.button === 2) press('slide');
  drag = { id: e.pointerId, x: e.clientX, y: e.clientY };
});
addEventListener('pointerup', e => { if (drag?.id === e.pointerId) drag = null; if (e.pointerType !== 'touch') { lift('flip'); if (e.button === 2) lift('slide'); } });
addEventListener('contextmenu', e => e.preventDefault());
addEventListener('pointermove', e => {
  if (locked()) { look.x += e.movementX * 0.0024; look.y += e.movementY * 0.0021; }
  else if (drag && drag.id === e.pointerId) { look.x += (e.clientX - drag.x) * 0.006; look.y += (e.clientY - drag.y) * 0.004; drag.x = e.clientX; drag.y = e.clientY; }
});
addEventListener('wheel', e => { if (phase?.films) stage.zoom = clamp(stage.zoom * (e.deltaY < 0 ? 1.1 : 0.91), 0.8, 2.4); }, { passive: true });
for (const b of document.querySelectorAll('#pads [data-k]')) { b.addEventListener('pointerdown', e => { e.preventDefault(); b.setPointerCapture(e.pointerId); via = 'touch'; press(b.dataset.k); }); for (const n of ['pointerup', 'pointercancel']) b.addEventListener(n, () => lift(b.dataset.k)); }
{ const s = $('stick'), k = s.firstElementChild; const move = e => { const r = s.getBoundingClientRect(); let x = (e.clientX - r.left) / r.width * 2 - 1, y = (e.clientY - r.top) / r.height * 2 - 1; const l = Math.max(1, Math.hypot(x, y)); x /= l; y /= l; stick.x = x; stick.y = -y; k.style.transform = `translate(${x * 36}px,${y * 36}px)`; };
  s.addEventListener('pointerdown', e => { e.preventDefault(); via = 'touch'; s.setPointerCapture(e.pointerId); move(e); }); s.addEventListener('pointermove', e => { if (s.hasPointerCapture(e.pointerId)) move(e); }); for (const n of ['pointerup', 'pointercancel']) s.addEventListener(n, () => { stick.x = stick.y = 0; k.style.transform = ''; }); }
const padWas = {}, padStick = { x: 0, y: 0 };
function gamepad(dt) {
  const g = [...(navigator.getGamepads?.() || [])].find(Boolean); padStick.x = padStick.y = 0; if (!g) return;
  const dead = v => Math.abs(v) < 0.18 ? 0 : v; padStick.x = dead(g.axes[0] || 0); padStick.y = -dead(g.axes[1] || 0);
  const lx = dead(g.axes[2] || 0), ly = dead(g.axes[3] || 0); look.x += lx * 2.8 * dt; look.y += ly * 1.8 * dt;
  if (padStick.x || padStick.y || lx || ly) via = 'pad';
  [[0, 'jump'], [1, 'slide'], [2, 'flip'], [3, 'skip'], [9, 'ok'], [8, 'pause']].forEach(([i, n]) => { const p = g.buttons[i]?.pressed; if (p && !padWas[i]) { via = 'pad'; press(n); if (n === 'pause') pause(!paused); if (n === 'jump' && !phase?.plays) hit.ok = true; } if (!p && padWas[i]) lift(n); padWas[i] = p; });
}
function wish() {
  let x = stick.x + padStick.x + (down.right ? 1 : 0) - (down.left ? 1 : 0), y = stick.y + padStick.y + (down.up ? 1 : 0) - (down.back ? 1 : 0); const l = Math.max(1, Math.hypot(x, y)); x /= l; y /= l;
  const s = Math.sin(stage.yaw), c = Math.cos(stage.yaw);
  return { mx: s * y - c * x, mz: c * y + s * x };
}
const pad = () => ({ ...wish(), hold: !!down.jump, jump: !!hit.jump, slide: !!hit.slide, flip: !!hit.flip });
const Hints = {
  run: { keys: 'WASD run · mouse look · Space jump, hold it at a wall · Shift slide, or roll as you land · F flip', pad: 'Left stick run · A jump, hold it at a wall · B slide, or roll as you land · X flip', touch: 'Hold Jump at a wall to run on it. Slide as you land to roll.' },
  rec: { keys: ' · Enter stop the tape', pad: ' · Start stop the tape', touch: '' }, copy: { keys: ' · R skip a move', pad: ' · Y skip a move', touch: '' },
  film: { keys: 'Mouse or arrow keys: keep them between the corners · wheel zoom', pad: 'Right stick: keep them between the corners', touch: 'Drag to keep them between the corners' },
  watch: { keys: 'Hold Space to fast-forward', pad: 'Hold A to fast-forward', touch: 'Hold Jump to fast-forward' },
};
const hint = (...names) => { const t = names.map(n => Hints[n][via]).join(''); if ($('hint').textContent !== t) $('hint').textContent = t; };
function mute() { $('mute').textContent = Sound.flip() ? 'Sound on' : 'Sound off'; }
function pause(on) { if (!phase?.plays || on === paused) return; paused = on; $('paused').hidden = !on; if (on) document.exitPointerLock?.(); else lock(); }

// ---- What a runner does, heard and seen ----
const was = [{}, {}];
function noises(f, who, quiet) {
  const w = was[who], v = quiet ? 0.5 : 1;
  if ((f.mode === 'run' || f.mode === 'wall') && f.speed > 2) { const n = Math.floor(f.stride / Math.PI); if (n !== w.step) { w.step = n; Sound.play('step', v * (f.mode === 'wall' ? 1.6 : 1)); if (f.speed > 6 && f.mode === 'run') stage.puff(f, 1, 0.5); } }
  if (f.mode !== w.mode) {
    if (w.mode === 'air' && f.mode === 'run') { Sound.play('land', v); stage.puff(f, 5); }
    if (f.mode === 'air' && f.vy > 5 && w.mode === 'run') Sound.play('jump');
    if (f.mode === 'slide' || f.mode === 'roll') stage.puff(f, 8, 1.2);
    if (f.mode === 'bail') { Sound.play('Bail'); stage.puff(f, 12, 1.6); stage.shake = 1; }
    w.mode = f.mode;
  }
  if (f.mode === 'slide' && Math.random() < 0.3) stage.puff(f, 1, 0.8);
}
const heard = kind => Sound.play(/flip/.test(kind) ? 'flip' : kind);
const pop = (text, color = '#fff', sub = '', big = 1) => pops.push({ text, color, sub, big, t: 0 });
const show = (who, f, dt) => { const k = stage.kids[who]; k.show = f ? 1 : 0; if (f) k.pose(f, dt); };
const ghost = (who, f, a, dt) => { const k = stage.ghosts[who]; k.show = f ? a : 0; if (f) k.pose(f, dt); };
const still = (x = Sim.Start.x, z = Sim.Start.z, yaw = 0) => { const r = new Sim.Runner(); r.reset({ x, z, yaw }); return r.frame(); };

// ---- The turns ----
const go = (p, ...a) => { phase = Phases[p]; phase.name = p; time = 0; pops = []; stage.zoom = 1; for (const k in hit) delete hit[k]; $('title').hidden = p !== 'title'; $('card').hidden = true; $('hint').textContent = ''; document.body.dataset.phase = p; stage.tapeOff(); for (const k of [...stage.kids, ...stage.ghosts]) k.show = 0; deck.cut(1); phase.start?.(...a); };
const wear = () => Math.min(2, firstWear + (match.turn >> 1));
const nextTurn = () => { match.turn++; match.turn % 2 ? go('rec') : go('film'); };
const beeps = (t, dt) => { for (const s of [0.5, 1.1, 1.7]) if (t - dt < s && t >= s) Sound.play('beep'); if (t - dt < 2.3 && t >= 2.3) Sound.play('beep', true); };
const count = t => t < 0.5 ? '' : String(3 - Math.min(2, Math.floor((t - 0.5) / 0.6)));
const Ready = 2.3;

const Phases = {
  title: {
    start() { this.next(); deck.u.uWear.value = 0.12; Sound.music(0.2); },
    next() { this.i = ((this.i ?? 3) + 1) % Sim.Lines.length; this.tape = Sim.shoot(Sim.Lines[this.i], this.i % 2); this.t = -0.5; this.snap = true; deck.cut(1); },
    step(dt) { this.t += dt; if (this.t > this.tape.length + 0.6) this.next(); const w = this.tape.by, f = this.tape.at(Math.max(0, this.t)); show(w, f, dt); show(1 - w, null); const m = this.tape.moves.find(m => m.t > this.t - dt && m.t <= this.t); stage.film(f, dt, this.snap, 5); this.snap = false; },
    osd() { osd('▶ PLAY', 40, 40, 44); osd('SP', dw() - 56, 40, 44, 'right'); },
  },
  film: { plays: true, films: true,
    start() {
      const hard = Math.min(2, match.turn >> 1), left = Sim.Lines.filter(l => !match.used.includes(l.name)), pool = left.filter(l => l.hard === hard);
      const line = pick(pool.length ? pool : left.length ? left : Sim.Lines); match.used.push(line.name);
      this.tape = match.tape = Sim.shoot(match.force || line, Rival); this.t = -Ready; this.snap = true; this.end = 0; deck.u.uWear.value = 0; Sound.wear(0); Sound.music(0.3);
    },
    step(dt) {
      this.t += dt; beeps(this.t + Ready, dt); if (this.t < -0.3 && hit.ok) this.t = -0.01;
      const f = this.t < 0 ? still() : this.tape.at(this.t); show(Rival, f, dt); noises(f, 0);
      stage.aim(look.x, look.y); stage.film(f, dt, this.snap, this.t < 0 ? 4 : 0.35); this.snap = false; this.box = stage.seen(f);
      for (const m of this.tape.moves) if (m.t > this.t - dt && m.t <= this.t) { m.filmed = this.box.on; heard(m.kind); pop(m.kind.toUpperCase(), m.filmed ? '#fff' : '#ff8d7a', m.filmed ? '' : 'out of frame'); }
      hint('film');
      if (this.t > this.tape.length + 0.5) go('copy');
    },
    osd() {
      rec(this.t); const w = dw(), c = this.box?.on ? '#fff' : '#ff6a55', x = w * 0.27, y = 720 * 0.22, X = w - x, Y = 720 - y, L = 46; G.strokeStyle = c; G.lineWidth = 5; G.beginPath();
      for (const [a, b, p, q] of [[x, y, 1, 1], [X, y, -1, 1], [x, Y, 1, -1], [X, Y, -1, -1]]) { G.moveTo(a + p * L, b); G.lineTo(a, b); G.lineTo(a, b + q * L); } G.stroke();
      if (this.t < 0) { osd('RIVAL RECORDS, YOU FILM', w / 2, 92 + low(), 56, 'center'); osd(count(this.t + Ready), w / 2, 300, 150, 'center'); }
      if (this.t < 0.6) osd(WearSays[wear()].toUpperCase(), w / 2, 596, 36, 'center', '#ffe27a');
      date();
    } },
  copy: { plays: true,
    start(tape = match.tape) {
      this.tape = tape; this.wear = wear(); this.copy = new Sim.Copy(tape); runner = new Sim.Runner(); this.t = -Ready - 0.7; this.ghostAt = 0; this.end = 0; this.snap = true;
      deck.u.uWear.value = [0.1, 0.5, 1][this.wear]; Sound.wear(this.wear); Sound.play('rewind'); stage.tapeOn(tape, this.wear);
    },
    step(dt) {
      this.t += dt; beeps(this.t + Ready, dt); deck.u.uFast.value = this.t < -Ready ? 1 : 0;
      const c = this.copy, on = this.t >= 0;
      runner.events.length = 0;
      if (on && !this.end) {
        runner.step(pad()); if (hit.skip) { c.skip(runner); deck.cut(0.8); Sound.play('rewind'); this.snap = true; }
        c.step(runner);
        for (const e of runner.events) if (e.kind !== 'Bail') heard(e.kind);
        for (const n of c.news) { stage.graded(n.i, n.grade); Sound.play(n.grade); pop(n.grade.toUpperCase(), { Perfect: '#8dffb0', Good: '#bfe3ff', Sloppy: '#ffe27a', Missed: '#ff7a66' }[n.grade], n.kind.toLowerCase()); } c.news.length = 0;
        if (c.done) { this.end = 0.01; }
      }
      const f = runner.frame(); show(You, f, dt); noises(f, 0);
      const to = on ? c.tapeTime + Rules.Lead * 0.5 : 0; this.ghostAt += clamp(to - this.ghostAt, -dt * 2, dt * 1.8);
      if (this.snap) this.ghostAt = Math.max(0, to);
      stage.tapeStep(on ? Math.max(this.ghostAt - 0.4, 0) : 0, c.next, dt);
      const g = this.tape.at(this.ghostAt); ghost(Rival, this.wear === 0 && !this.end ? g : null, clamp((Math.hypot(g.x - f.x, g.z - f.z, g.y - f.y) - 0.5) * 0.9 + 0.15, 0.15, 1), dt);
      stage.aim(look.x, look.y); stage.follow(f, dt, this.snap); this.snap = false;
      hint('run', 'copy');
      if (this.end && (this.end += dt) > 1) go('verdict', You, this.tape, c);
    },
    osd() {
      const w = dw(), c = this.copy; osd(this.t < -Ready ? '◀◀ REW' : '▶ PLAY', 40, 40, 44); if (this.t >= -Ready) osd(clock(Math.max(0, this.t)), 40, 84, 44);
      letters();
      if (this.t < 0 && this.t > -Ready) { osd('YOUR TURN. COPY IT', w / 2, 92 + low(), 56, 'center'); osd(count(this.t + Ready), w / 2, 300, 150, 'center'); osd(Wear[this.wear].toUpperCase(), w / 2, 596, 36, 'center', '#ffe27a'); }
      else if (this.t >= 0) { const n = c.grades.length; c.grades.forEach((g, i) => { const s = Math.min(34, 420 / n), x = w / 2 + (i - (n - 1) / 2) * s; G.fillStyle = g ? { Perfect: '#8dffb0', Good: '#bfe3ff', Sloppy: '#ffe27a', Missed: '#ff5a45' }[g] : i === c.next ? '#fff' : '#ffffff55'; G.fillRect(x - s * 0.38, low() + (i === c.next ? 40 : 46), s * 0.76, i === c.next ? 26 : 14); });
        const m = this.tape.moves[c.next]; if (m && !this.end) osd(this.wear === 0 || this.wear === 1 && m.filmed ? 'NEXT: ' + m.kind.toUpperCase() : 'NEXT: ???', w / 2, 82 + low(), 36, 'center'); }
      date();
    } },
  rec: { plays: true,
    start() { runner = new Sim.Runner(); this.tape = match.tape = new Sim.Tape(You); this.t = -Ready; this.snap = true; this.end = 0; deck.u.uWear.value = 0; Sound.wear(0); this.stop = false; },
    step(dt) {
      this.t += dt; beeps(this.t + Ready, dt); runner.events.length = 0;
      if (this.t >= 0 && !this.end) {
        runner.step(pad()); const had = this.tape.moves.length; this.tape.add(runner);
        for (const e of runner.events) if (e.kind !== 'Bail') heard(e.kind);
        if (this.tape.moves.length > had) pop(this.tape.moves.find(m => runner.events.some(e => e.t === m.t))?.kind.toUpperCase() || '');
        if (hit.ok) this.stop = true;
        if (this.tape.bailed) { this.end = 0.01; pop('YOU ATE IT', '#ff7a66', 'the tape is ruined', 1.2); }
        else if ((this.stop || this.tape.length >= Rules.TapeLength) && runner.mode === 'run') { this.end = 0.01; deck.cut(0.6); Sound.play('clunk'); }
      } else if (this.end) runner.step({ mx: 0, mz: 0 });
      const f = runner.frame(); show(You, f, dt); noises(f, 0);
      stage.aim(look.x, look.y); stage.follow(f, dt, this.snap); this.snap = false;
      hint('run', 'rec');
      if (this.end && (this.end += dt) > 1.6) this.tape.good ? go('watch') : go('ruined', this.tape);
    },
    osd() {
      const w = dw(), n = this.tape.moves.length, left = clamp(1 - this.t / Rules.TapeLength, 0, 1); rec(this.t); letters();
      if (this.t < 0) { osd('YOU RECORD, RIVAL COPIES', w / 2, 92 + low(), 56, 'center'); osd(count(this.t + Ready), w / 2, 300, 150, 'center'); osd(`${Rules.FewestMoves} MOVES OR MORE, AND LAND THEM ALL`, w / 2, 596, 36, 'center', '#ffe27a'); }
      else { G.fillStyle = '#0006'; G.fillRect(w / 2 - 180, 46 + low(), 360, 12); G.fillStyle = left < 0.22 ? '#ff5a45' : '#fff'; G.fillRect(w / 2 - 180, 46 + low(), 360 * left, 12); osd(n < Rules.FewestMoves ? `MOVES ${n}/${Rules.FewestMoves}` : `MOVES ${n}`, w / 2, 66 + low(), 40, 'center', n < Rules.FewestMoves ? '#ffe27a' : '#8dffb0'); }
      date();
    } },
  watch: { plays: true, films: true,
    start() { this.mimic = new Sim.Mimic(this.tape = match.tape, wear()); this.t = -1; this.snap = true; this.end = 0; deck.u.uWear.value = 0.1; Sound.play('rewind'); },
    step(dt) {
      this.t += dt; const m = this.mimic, fast = down.jump && !this.end; deck.u.uFast.value = fast ? 0.6 : 0;
      if (this.t >= 0 && !this.end) for (let i = 0; i < (fast ? 3 : 1); i++) { m.step(); if (m.cut) deck.cut(1); for (const n of m.copy.news) { if (n.grade !== 'Missed') heard(n.kind); Sound.play(n.grade); pop(n.grade.toUpperCase(), { Perfect: '#8dffb0', Good: '#bfe3ff', Sloppy: '#ffe27a', Missed: '#ff7a66' }[n.grade], n.kind.toLowerCase()); } m.copy.news.length = 0; if (m.done) { this.end = 0.01; break; } }
      const f = m.now; show(Rival, f, dt); noises(f, 1, true); const g = this.tape.at(Math.max(0, m.clock + 0.5)); ghost(You, this.end || m.fall ? null : g, 0.7, dt);
      stage.aim(look.x, look.y); stage.film(f, dt, this.snap || m.cut, 2.6); this.snap = false;
      hint('watch');
      if (this.end && (this.end += dt) > 0.8) go('verdict', Rival, this.tape, m.copy);
    },
    osd() { osd(down.jump && !this.end ? '▶▶ FF' : '▶ PLAY', 40, 40, 44); osd('RIVAL COPIES YOU', dw() / 2, 40 + low(), 44, 'center'); letters(); date(); } },
  ruined: { start(tape) { shut(); $('card').hidden = false; $('cardTitle').textContent = tape.bailed ? 'Ruined tape' : 'Blank tape'; $('score').textContent = ''; $('list').replaceChildren(); $('says').textContent = tape.bailed ? 'You have to land what you record. Your turn is gone.' : `Only ${tape.moves.length} ${tape.moves.length === 1 ? 'move' : 'moves'} on it. It takes ${Rules.FewestMoves}. Your turn is gone.`; $('next').textContent = 'Next tape'; word(); this.then = nextTurn; }, step(dt) { idle(dt); }, osd() { osd('■ STOP', 40, 40, 44); } },
  verdict: {
    start(who, tape, copy) {
      shut(); const s = copy.score, clean = s >= Rules.Pass, me = who === You; Sound.play(clean ? 'win' : 'letter'); if (!clean) { match.letters[who]++; stage.shake = 1; }
      const lost = match.letters[who] >= Rules.Word.length;
      $('card').hidden = false; $('cardTitle').textContent = me ? 'Your copy' : "Rival's copy"; $('score').textContent = s + '%'; $('score').className = clean ? 'good' : 'bad';
      $('list').replaceChildren(...tape.moves.map((m, i) => { const li = document.createElement('li'), g = copy.grades[i] || 'Missed'; li.className = g; li.append(m.kind, Object.assign(document.createElement('b'), { textContent: g })); return li; }));
      const letter = Rules.Word[match.letters[who] - 1];
      $('says').textContent = clean ? `${Rules.Pass}% keeps ${me ? 'you' : 'them'} clean. No letter.` : lost ? `Under ${Rules.Pass}%. That spells ${Rules.Word}.` : `Under ${Rules.Pass}%. ${me ? 'You get' : 'They get'} ${/[H]/.test(letter) ? 'an' : 'a'} ${letter}.`;
      word(clean ? -1 : who); $('next').textContent = lost ? 'See who won' : match.turn % 2 ? 'Next tape' : 'Your turn to record';
      this.then = lost ? () => go('over', 1 - who) : nextTurn;
    }, step(dt) { idle(dt); }, osd() { osd('❚❚ PAUSE', 40, 40, 44); } },
  over: { start(won) { shut(); this.won = won; Sound.play('win'); this.tape = match.tape; this.snap = true; $('card').hidden = false; $('cardTitle').textContent = won === You ? 'You win' : 'Rival wins'; $('score').textContent = ''; $('list').replaceChildren(); $('says').textContent = won === You ? `Your rival spelled ${Rules.Word}.` : `You spelled ${Rules.Word}.`; word(); $('next').textContent = 'Rewind, play again'; this.then = () => begin(firstWear); }, step(dt) { idle(dt, this.won); }, osd() { osd('■ STOP', 40, 40, 44); } },
  free: { plays: true, start() { runner = new Sim.Runner(); this.snap = true; deck.u.uWear.value = 0.05; },
    step(dt) { runner.events.length = 0; runner.step(pad()); for (const e of runner.events) if (e.kind !== 'Bail') { heard(e.kind); pop(e.kind.toUpperCase()); } const f = runner.frame(); show(You, f, dt); noises(f, 0); stage.aim(look.x, look.y); stage.follow(f, dt, this.snap); this.snap = false; if (hit.skip) { runner.reset(); this.snap = true; deck.cut(0.7); } hint('run'); if (hit.ok) home(); },
    osd() { osd('STBY', 40, 40, 44); osd('WARM-UP', dw() / 2, 40 + low(), 44, 'center'); osd(via === 'touch' ? 'STOP: MENU' : 'ENTER: MENU   R: BACK TO START', dw() / 2, 82 + low(), 32, 'center', '#ffe27a'); date(); } },
};
const pick = a => a[Math.floor(Math.random() * a.length)];
const shut = () => { document.exitPointerLock?.(); setTimeout(() => $('next').focus({ preventScroll: true }), 50); };
let lap = 0;
function idle(dt, who) { // the two of them waiting at the start, the camera going round
  lap += dt * 0.16; const a = 0.2 + Math.sin(lap) * 0.5; show(0, { ...still(-0.75, -14.2, Math.PI + 0.25), mode: 'run' }, dt); show(1, still(0.75, -14.2, Math.PI - 0.25), dt);
  if (who !== undefined) { const h = Math.max(0, Math.sin(lap * 34)) * 0.3; const f = still(who ? 0.75 : -0.75, -14.2, Math.PI); f.y = h; show(who, f, dt); }
  stage.eye.set(Math.sin(a) * 3.1, 1.15, -14.2 - Math.cos(a) * 3.1); const wide = stage.cam.aspect > 1; stage.look.set(wide ? -1.15 : 0, wide ? 1.05 : -0.1, -14.2); stage.place(stage.eye, stage.look, 66, dt); deck.u.uFast.value = 0; deck.u.uWear.value = 0.15;
}
function word(fresh = -1) { for (const [i, id] of [[0, 'wordYou'], [1, 'wordRival']]) $(id).replaceChildren(...[...Rules.Word].map((c, k) => { const s = document.createElement('span'); s.textContent = c; if (k < match.letters[i]) s.className = i === fresh && k === match.letters[i] - 1 ? 'on fresh' : 'on'; return s; })); }

// ---- The camera's lettering ----
let G; const dw = () => deck.w, low = () => deck.w < 900 ? 108 : 0;
function osd(t, x, y, size, align = 'left', color = '#fff', a = 1) { G.globalAlpha = a; G.font = `${size}px VT323,monospace`; G.textAlign = align; G.textBaseline = 'top'; G.fillStyle = color; if (align === 'center') { const w = G.measureText(t).width, room = dw() - 70; if (w > room) { G.font = `${size * room / w}px VT323,monospace`; y += size * (1 - room / w) / 2; } } G.fillText(t, x, y); G.globalAlpha = 1; }
const two = n => String(Math.floor(n)).padStart(2, '0'), clock = t => deck.w < 900 ? `0:${two(t)}` : `0:00:${two(t)}:${two(t % 1 * 30)}`;
function rec(t) { if (t < 0 || t % 1 < 0.6) { G.fillStyle = t < 0 ? '#fff' : '#ff3b2e'; G.beginPath(); G.arc(54, 62, 13, 0, 7); G.fill(); } osd(t < 0 ? 'STBY' : 'REC', 78, 40, 44); osd(clock(Math.max(0, t)), 40, 84, 44); }
const date = () => { if (deck.w < 700) return; osd('PM 4:32', 40, 610, 40); osd('OCT 14 1996', 40, 648, 40); };
function letters() { const w = dw(); ['YOU', 'RIVAL'].forEach((n, i) => { osd(n, w - 152, 40 + i * 44, 44, 'right', Show.Tint[i]); [...Rules.Word].forEach((c, k) => osd(k < match.letters[i] ? c : '-', w - 132 + k * 28, 40 + i * 44, 44, 'left', k < match.letters[i] ? '#ff5a45' : '#ffffff88')); }); }
function lettering(dt) {
  G = deck.g; G.clearRect(0, 0, deck.w, 720); phase.osd?.();
  pops = pops.filter(p => (p.t += dt) < 1.15); const p = pops[pops.length - 1];
  if (p) { const k = Math.min(1, p.t * 9), a = Math.min(1, (1.15 - p.t) * 4), s = 84 * p.big * (1.35 - 0.35 * k); osd(p.text, dw() / 2, 470 - s / 2, s, 'center', p.color, a); if (p.sub) osd(p.sub.toUpperCase(), dw() / 2, 512, 38, 'center', '#fff', a); }
}

// ---- Running it ----
function begin(w) { firstWear = w; match = { turn: 0, letters: [0, 0], used: [] }; Sound.start(); go('film'); lock(); $('screen').focus(); }
function home() { match = null; paused = false; $('paused').hidden = true; document.exitPointerLock?.(); go('title'); }
function tick(now) {
  requestAnimationFrame(tick); const real = Math.min(0.1, (now - last) / 1000 || 0); last = now; step(real);
}
function step(real) {
  gamepad(real); look.x += ((down.lookR ? 1 : 0) - (down.lookL ? 1 : 0)) * 2.3 * real; look.y += ((down.lookD ? 1 : 0) - (down.lookU ? 1 : 0)) * 1.4 * real;
  if (!phase.plays && hit.ok && phase.then) { hit.ok = false; $('next').click(); }
  if (!paused) { bank += real; let n = 0; while (bank >= Dt && n++ < 5) { bank -= Dt; time += Dt; phase.step(Dt); look.x = look.y = 0; for (const k in hit) delete hit[k]; } if (n > 5) bank = 0; } else { for (const k in hit) delete hit[k]; look.x = look.y = 0; }
  lettering(real); stage.draw(paused ? 0 : real);
}
async function boot() {
  try { await Promise.race([Promise.all(['40px VT323', '40px "Permanent Marker"', '40px "Rubik Mono One"'].map(f => document.fonts.load(f, 'ABC▶'))), new Promise(r => setTimeout(r, 3000))]); } catch {}
  deck = new Vhs.Deck($('screen')); stage = new Show.Stage(deck);
  const fit = () => stage.size(innerWidth, innerHeight); addEventListener('resize', fit); fit();
  $('next').onclick = () => { const f = phase.then; phase.then = null; f?.(); lock(); };
  $('play').onclick = () => begin(+document.querySelector('[name=wear]:checked').value);
  $('warm').onclick = () => { Sound.start(); go('free'); lock(); }; $('resume').onclick = () => pause(false); $('quit').onclick = home; $('mute').onclick = mute;
  if (matchMedia('(pointer:coarse)').matches) { via = 'touch'; document.body.classList.add('touch'); }
  go('title'); $('loading').hidden = true;
  window.RunItBack = { go, begin, step, get phase() { return phase; }, get match() { return match; }, get runner() { return runner; }, stage, deck, down, hit, stop() { last = -1; window.requestAnimationFrame = () => 0; } };
  requestAnimationFrame(tick);
}
boot().catch(e => { $('loading').textContent = 'This needs WebGL, and it would not start: ' + e.message; console.error(e); });
})();
