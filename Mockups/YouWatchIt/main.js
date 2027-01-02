// Puts the rules (sim.js), the pictures (view.js) and the sounds together, with what's written on the screen.
(() => {
  const { R, Game, Bot } = WATCH, $ = i => document.getElementById(i), hud = $('hud'), BLUE = '#1f5cae', RED = '#b3281f', INK = '#2a1d12', still = location.search.includes('still');
  const ease = t => t * t * (3 - 2 * t), ramp = (a, b, x) => ease(Math.max(0, Math.min(1, (x - a) / (b - a)))), mixn = (a, b, t) => a + (b - a) * t, D = Math.PI / 180;
  const view = new View($('c')), snd = new Sound(), won = [0, 0]; let g, bot, mode = 'load', hold = false, mouse = [0, 0], aim = [0, 0], T = 0, shown = null, lid = 0, zap = 0, kick = 0, end = null, work = 0, beat = 0, tick = 0;
  // ------------------------------------------------------------------ what's written
  const eye = (open, c, w = 52) => `<svg width=${w} height=${w * .66} viewBox="-32 -21 64 42" fill=none stroke="${c}" stroke-width=5 stroke-linecap=round>${open ? `<path d="M-28 0Q0 -32 28 0Q0 32 -28 0Z"/><circle r=9 fill="${c}" stroke=none />` : '<path d="M-28 -3Q0 23 28 -3M-19 7L-25 15M0 11V20M19 7L25 15"/>'}</svg>`;
  const set = (el, h) => { if (el._h !== h) el.innerHTML = el._h = h; }, pins = (k, part = 0) => `<div class=pins>${[0, 1, 2, 3, 4].map(i => `<i><b style="height:${i < k ? 100 : i === k ? Math.round(part * 20) * 5 : 0}%"></b></i>`).join('')}</div>`;
  const TW = 740, TX = v => v / 4 * TW; $('tape').innerHTML = (() => { let t = ''; for (let i = 0; i <= 40; i++) { const x = TX(i / 10), b = i % 10 === 0, h = i % 5 === 0; t += `<path d="M${x} 0V${b ? 32 : h ? 24 : 14}" stroke="#241a08" stroke-width=${b ? 4 : 2} />`; if (b && i < 40) t += `<text x="${x + 10}" y=60 font-family=Elite font-size=32 fill="#241a08">${i / 10}${i ? ' m' : ''}</text>`; } return `<svg width=${TW} height=76 viewBox="0 0 ${TW} 76" style="display:block;background:linear-gradient(#f4d45a,#e2b83a);overflow:visible"><rect x=-28 width=28 height=76 fill="${BLUE}"/><rect x=${TW} width=28 height=76 fill="${RED}"/>${t}<g id=mark><path id=tri d="M0 4L-24 -38H24Z" stroke="#fff6dc" stroke-width=5 stroke-linejoin=round /></g></svg>`; })();
  const SL = [0, 1, 2, 3, 4].map(i => 52 + i * 84); $('lock').innerHTML = `<svg width=448 height=190 viewBox="0 0 448 190" style="display:block;overflow:visible"><defs><linearGradient id=br x2=0 y2=1><stop stop-color="#d9a945"/><stop offset=1 stop-color="#8f6420"/></linearGradient></defs><rect width=448 height=190 rx=12 fill="url(#br)"/><rect x=18 y=112 width=412 height=60 rx=6 fill="#b98a33"/><path d="M18 112H430" stroke="#4a3211" stroke-width=4 />${SL.map((x, i) => `<rect x=${x - 24 + 0} y=16 width=48 height=146 rx=6 fill="#2b1c0c"/><path id=sp${i} stroke="#cfd6da" stroke-width=4 fill=none /><g id=pn${i}><rect x=${x - 18} y=0 width=36 height=50 rx=4 fill="#cfd6da"/><path id=pc${i} d="M${x - 18} 52H${x + 18}V88L${x} 104L${x - 18} 88Z" /></g>`).join('')}</svg>`;
  function gauge(k, part) { for (let i = 0; i < 5; i++) { const y = i < k ? 58 : i === k ? 82 - 24 * part : 82 + (i > k ? 0 : 0), top = 20, x = SL[i]; $('pn' + i).setAttribute('transform', `translate(0 ${y - 0})`); $('pc' + i).setAttribute('fill', i < k ? '#3f86e0' : i === k ? '#f2e2bd' : '#9a7a3c'); let d = `M${x - 14} ${top}`; for (let j = 1; j <= 6; j++) d += `L${x + (j % 2 ? 14 : -14)} ${top + (y - top) * j / 6}`; $('sp' + i).setAttribute('d', d); } }
  const bulbIcon = `<svg width=34 height=48 viewBox="0 0 34 48" fill=none stroke="${INK}" stroke-width=4 stroke-linecap=round stroke-linejoin=round><path d="M11 34C11 27 4 25 4 16A13 13 0 0 1 30 16C30 25 23 27 23 34Z"/><path d="M12 40H22M14 46H20"/></svg>`;
  function write() {
    const up = g.p[0].head < .5, me = g.p[0], it = g.after; const quiet = mode === 'card' && !end; $('you').style.visibility = '';
    set($('you'), `${eye(up, BLUE)}<span class=n>You</span>${pins(me.pins, me.pin)}`); set($('rival'), `${eye(g.p[1].head < .5, RED)}<span class=n>Rival</span>${pins(g.p[1].pins)}`);
    for (const i of ['rival', 'tape', 'bulb']) $(i).classList.toggle('away', !up || !!end || quiet); $('lock').classList.toggle('away', up || !!end); $('you').style.visibility = quiet || end && end.card ? 'hidden' : ''; gauge(me.pins, me.pin);
    $('mark').style.transform = `translateX(${TX(g.at / 5)}px)`; $('tri').setAttribute('fill', it === 0 ? BLUE : it === 1 ? RED : INK);
    const left = Math.max(0, g.bulb / R.BULB); set($('bulb'), `${bulbIcon}<div style="width:150px;height:22px;border-radius:4px;box-shadow:inset 0 0 0 4px #2a1d1240;overflow:hidden"><div style="height:100%;width:${Math.round(left * 50) * 2}%;background:${left < .35 ? RED : '#c8871c'}"></div></div>`);
    $('say').style.visibility = end || quiet ? 'hidden' : ''; set($('say'), !up ? 'Let go: look up' : it === 0 ? 'It’s after you. Stare it down!' : it === 1 ? '<span>It’s after your rival. <kbd>Space</kbd> pick</span>' : '<span>Hold <kbd>Space</kbd> to pick</span>');
    const e = $('eye'), on = !end && it === 0 && g.sees(0); e.hidden = !on; if (on) { const p = view.spot(...way(g.at), 1.93); e.style.left = p[0] * hud.clientWidth + 120 + 1100 / (3 + 2 * Math.hypot(...way(g.at))) + 'px'; e.style.top = Math.max(215, p[1] * hud.clientHeight + 10) + 'px'; const k = Math.min(1, me.stare / R.STARE), c = 2 * Math.PI * 58; set(e, `<svg width=150 height=150 viewBox="-75 -75 150 150" fill=none><circle r=58 fill="#120c07b0" stroke="#dcc79c50" stroke-width=9 /><circle r=58 stroke="#fff6dc" stroke-width=9 stroke-linecap=round stroke-dasharray="${(c * k).toFixed(1)} 999" transform="rotate(-90)"/><g stroke="#fff6dc" stroke-width=6 stroke-linecap=round><path d="M-34 0Q0 -38 34 0Q0 38 -34 0Z"/><circle r=11 fill="#fff6dc" stroke=none /></g></svg>`); }
  }
  function way(i) { const P = PICTURES.way, a = Math.max(0, Math.min(20, i)), k = Math.min(19, Math.floor(a)); return [mixn(P[k][0], P[k + 1][0], a - k), mixn(P[k][1], P[k + 1][1], a - k)]; }
  const pan = () => { const [x, y] = way(g.at); return Math.atan2(x, y) * 2.4 - .05; }, loud = () => .10 + .95 * Math.pow(1 - g.at / 21, 1.7);
  function card(h) { const c = $('card'); c.innerHTML = `<div class=paper>${h}</div>`; c.classList.add('on'); mode = 'card'; if (end) end.card = true; }
  const key = (t, c = INK) => `<svg width=66 height=46><rect x=2 y=2 width=62 height=42 rx=7 fill="${c}"/><path d="M18 20v8h30v-8" stroke="#dcc79c" stroke-width=5 fill=none stroke-linecap=round stroke-linejoin=round /></svg>`;
  function title() { begin(); end = null; g.p[0].head = 0; card(`<h1>You Watch It</h1><ul><li>${key()}<span>Hold Space to look down and pick your lock. Five pins and you’re out.</span><li>${eye(false, INK, 62)}<span>It only moves while nobody’s looking. Listen for its steps.</span><li>${eye(true, INK, 62)}<span>If it’s after you, look up and stare until it turns on your rival.</span></ul><button id=go>Play</button>`); }
  function finish() {
    const { winner: w, how } = g.over, last = Math.max(...won) >= 2, t = w < 0 ? 'The bulb died' : w ? (how === 'out' ? 'Your rival got out' : 'It got you') : how === 'out' ? 'You’re out!' : 'It got your rival', s = w < 0 ? 'Nobody touched their lock.' : w ? (how === 'out' ? 'You’re still in here with it.' : how === 'bulb' ? 'The bulb died, and it was after you.' : 'You should have looked up.') : how === 'out' ? 'Best not to look back.' : how === 'bulb' ? 'The bulb died, and it was after them.' : 'They should have looked up.';
    card(`<h1>${last ? (won[0] >= 2 ? 'You win!' : 'You lose') : t}</h1><p>${last ? t + '. ' : ''}${s}</p><div id=tally><span>You ${won[0]}</span><span>Rival ${won[1]}</span></div><button id=go>${last ? 'Play again' : 'Next round'}</button>`); if (last) won[0] = won[1] = 0;
  }
  // ------------------------------------------------------------------ a round
  function begin(seed = Math.floor(Math.random() * 1e9), rival) { g = new Game(seed); bot = rival || new Bot(1, seed, { slow: .25 }); end = null; shown = null; lid = zap = 0; hold = false; $('card').classList.remove('on'); mode = 'play'; }
  function press(on) { if (on && mode === 'card') { const b = $('go'); if (b && T > lock) b.click(); return; } hold = on && mode === 'play'; }
  let lock = 0; const go = () => { snd.start(); begin(); };
  addEventListener('keydown', e => { if (e.code === 'Space' || e.code === 'Enter') { e.preventDefault(); if (!e.repeat) press(true); } }); addEventListener('keyup', e => { if (e.code === 'Space') { e.preventDefault(); hold = false; } });
  addEventListener('pointerdown', e => { if (!e.target.closest('button') && mode === 'play') press(true); }); addEventListener('pointerup', () => hold = false); addEventListener('blur', () => hold = false); addEventListener('contextmenu', e => e.preventDefault()); addEventListener('click', e => { if (e.target.id === 'go') go(); }); addEventListener('pointermove', e => mouse = [e.clientX / innerWidth * 2 - 1, e.clientY / innerHeight * 2 - 1]);
  function hear(e) {
    const me = e.by === 0, far = .16, left = -.75;
    switch (e.kind) {
      case 'step': snd.play('step', loud(), pan(), 700 + 9000 * Math.pow(1 - g.at / 21, 2)); break;
      case 'down': case 'up': if (me) snd.play('cloth', .6); break;
      case 'pin': snd.play('pin', me ? .8 : far, me ? 0 : left, me ? 20000 : 3000); if (me) kick = 1; break;
      case 'slip': snd.play('slip', me ? .7 : far * .6, me ? 0 : left); break;
      case 'turn': if (e.by >= 0) snd.play('creak', .35 + loud() * .5, pan(), 4000); break;
      case 'dark': case 'light': snd.play('zap', .4, .3); break;
      case 'over': over(e); break;
    }
  }
  function over({ winner: w, how }) {
    if (w >= 0) won[w]++; end = { t: 0, kind: how === 'out' ? (w ? 'left' : 'out') : w === 1 ? 'grab' : w === 0 ? 'caught' : 'dark', from: g.p[0].head, lit: how === 'bulb' ? 0 : 1 }; hold = false;
    if (end.kind === 'grab') snd.play('grab', .8); if (end.kind === 'caught') snd.play('caught', .5, -.7, 5000); if (end.kind === 'out') snd.play('open', .8); if (end.kind === 'left') snd.play('open', .3, -.7, 4000);
  }
  function step(dt) {
    T += dt; if (mode === 'play' && !g.over) { g.p[0].hold = hold; g.p[1].hold = bot.think(g, dt); const n = g.events.length; g.step(dt); for (let i = n; i < g.events.length; i++) hear(g.events[i]); }
    if (end) { const a = end.t; end.t += dt; const at = s => a < s && end.t >= s; if (at({ out: .9, left: .8, grab: 1.7, caught: 1.0, dark: .5 }[end.kind])) snd.play(g.over.winner === 0 ? 'win' : 'lose', .7); if (at({ out: 1.7, left: 3.9, grab: 2.1, caught: 2.2, dark: 1.2 }[end.kind])) { finish(); lock = T + .35; } if (end.kind === 'left') for (const s of [1.5, 2.3, 3.1]) if (at(s)) { snd.play('zap', .4, .3); snd.play('step', .3 + s * .2, .2); } }
    lid = Math.max(0, lid - dt / .3); zap = Math.max(0, zap - dt); kick = Math.max(0, kick - dt * 5); const near = g.after === 0 && !g.over ? Math.max(0, 1 - g.at / 11) : 0;
    if (g.p[0].head === 1 && hold && !g.over) { work += dt; if ((tick -= dt) < 0) { tick = .07 + Math.random() * .16; snd.play('work', .10 + .10 * g.p[0].pin, .15); } }
    if (near > .35 && (beat -= dt) < 0) { beat = 1.0 - near * .45; snd.play('heart', near * .8); } snd.feel(mode === 'play' && !end && g.after === 0 && g.sees(0) ? .15 + g.p[0].stare / R.STARE * .85 : 0, near, !g.dark && !(end && end.kind === 'dark'));
    const s = 1 - Math.exp(-dt * 7); aim[0] += (mouse[0] - aim[0]) * s; aim[1] += (mouse[1] - aim[1]) * s;
  }
  // ------------------------------------------------------------------ what it looks like
  function draw() {
    let h = g.p[0].head, want = { at: g.after < 0 ? 'start' : Math.max(1, Math.min(19, g.at)), to: g.after < 0 ? 0 : g.after, rival: g.p[1].head < .5 ? 'watch' : 'pick' }, lit = g.dark ? .012 : 1, plane = '', o = {}, fade = 1, shake = 0;
    if (!g.dark && !end && g.t > R.BLINKS - 6) { const k = (g.t - R.BLINKS + 6) / (R.BULB - R.BLINKS); lit *= 1 - .22 * k * Math.max(0, Math.sin(T * 41) * Math.sin(T * 17.3) + Math.sin(T * 6.1) * .4); }
    if (end) {
      const t = end.t;
      if (end.kind === 'out') { h = mixn(end.from, 1, Math.min(1, t / .25)); plane = t > .12 ? 'down-o' : ''; fade = 1 - .72 * ramp(.9, 1.8, t); }
      if (end.kind === 'left') { h = end.from * (1 - ramp(0, .45, t)); const i = [0, 1.5, 2.3, 3.1].filter(s => t >= s).length; want = { at: [10, 6, 3, 1][i - 1], to: 0, rival: 'out' }; for (const s of [1.5, 2.3, 3.1]) if (Math.abs(t - s) < .16) lit = .01; fade = 1 - .55 * ramp(3.5, 4.1, t); }
      if (end.kind === 'caught') { h = end.from * (1 - ramp(.1, .55, t)); want = t > .2 || end.lit === 0 ? { at: 14, to: 0, rival: 'gone' } : want; if (t < .75 && (t > .2 || !end.lit)) lit = .01; if (t > .75 && t < 1.1) lit = Math.sin(t * 90) > 0 ? 1 : .2; fade = 1 - .5 * ramp(1.9, 2.5, t); }
      if (end.kind === 'grab') { const k = Math.min(5, Math.floor(Math.max(0, t - .1) / .075)); h = t < .1 ? mixn(end.from, 1, t / .1) : 1; if (t >= .1) plane = 'grab-' + k; o.zoom = 1 + Math.max(0, t - .5) * .5; shake = Math.max(0, .02 * (1.2 - t)); fade = t < 1.0 ? 1 : 1 - ramp(1.0, 1.5, t); if (!end.lit && t < .1) lit = .01; }
      if (end.kind === 'dark') { fade = 1 - ramp(0, .3, t); }
    }
    // it only changes places while you can't see it: with your head down, in the dark, or in the blink of an eye
    const k = JSON.stringify([want.at, want.to]), blind = h > .42 || g.dark || lit < .05 || !shown || lid > .35 && lid < .75 || zap > 0 && zap < .12; if (!shown || k !== shown.k) { if (blind || end) shown = { k, ...want }; else if (!lid && !zap) { const e = [...g.events].reverse().find(e => e.kind === 'turn'); if (e && e.by === 0) lid = 1; else zap = .2; } } if (zap > 0) lit = .012; shown.rival = want.rival; if (h < .6 || !view.tex.room) view.room(shown.at, shown.to, shown.rival);
    const e = ease(h), breathe = Math.sin(T * 1.1) * .0022, near = g.after === 0 && !end ? g.at <= 1 ? 1 : g.at <= 2 ? 2 : g.at <= 3 ? 3 : g.at <= 5 ? 5 : 0 : 0, w = work * 9, i = Math.floor(w) % 6, sx = (Math.random() - .5) * shake, sy = (Math.random() - .5) * shake;
    const a = plane || `down-w${i}`, mix = plane ? 1 : ramp(.33, .5, h); 
    view.draw({ yaw: 1 * D + aim[0] * 15 * D * (1 - e) + Math.sin(T * .53) * .002, pitch: mixn(-6.5 * D - aim[1] * 6 * D, -27 * D, e) + breathe, roll: -1.2 * D, fov: mixn(43, 36, e) * D, mix, a, b: plane ? a : `down-w${(i + 1) % 6}`, ab: 0, near: near && !plane ? 'down-n' + near : '', zoom: (o.zoom || 1) * (plane ? 1 : mixn(1.2, 1.0, ramp(.5, 1, h)) + kick * .012) + Math.abs(sx), shift: plane ? sy : (1 - h) * -.28 + breathe * 1.5, blur: plane ? 0 : Math.sin(Math.PI * h) * .34, lit, fade, fear: g.after === 0 && !end ? Math.max(0, 1 - g.at / 9) * .9 : 0, lid: lid ? Math.sin(Math.PI * lid) : 0, t: T * 7.77 }); write();
  }
  const size = () => { const k = Math.min(innerWidth / 1920, innerHeight / 1080); hud.style.width = innerWidth / k + 'px'; hud.style.height = innerHeight / k + 'px'; hud.style.transform = `scale(${k})`; view.fit(); }; addEventListener('resize', size);
  let was = 0; const loop = n => { const dt = Math.min(.05, (n - was) / 1000 || 0); was = n; const s = Math.ceil(dt / (1 / 60) - .01) || 1; for (let i = 0; i < s; i++) step(dt / s); draw(); requestAnimationFrame(loop); };
  view.load(p => $('load').textContent = `Turning the lights on: ${Math.round(p * 100)}%`).then(() => { size(); hud.hidden = false; title(); draw(); $('load').remove(); if (!still) requestAnimationFrame(loop); window.PLAY = { get g() { return g; }, get bot() { return bot; }, get end() { return end; }, get mode() { return mode; }, view, begin, title, step, draw, won, hold: v => hold = v, aim: (x, y) => aim = mouse = [x, y], run(s) { for (let i = 0; i < s * 60; i++) step(1 / 60); draw(); } }; });
})();
