// Puts the rules (sim.js), the pictures (view.js) and the sounds together, with what's written on the screen.
(() => {
  const { R, ROOMS, THINGS, HOME, AT, TO, Game, Sleeper, Reaper } = PRONE, $ = i => document.getElementById(i), hud = $('hud'), still = location.search.includes('still');
  const ramp = (a, b, x) => { const t = Math.max(0, Math.min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }, mixn = (a, b, t) => a + (b - a) * t, clamp = (x, a, b) => Math.max(a, Math.min(b, x));
  const ORDER = ['bath', 'bed', 'kitchen', 'hall'], CHORE = { bath: 'Brush teeth', bed: 'Get dressed', kitchen: 'Make toast', hall: 'Find keys' }, VERB = { bath: 'brush your teeth', bed: 'get dressed', kitchen: 'make toast', hall: 'find your keys' }, ROOM = { bath: 'Bathroom', bed: 'Bedroom', kitchen: 'Kitchen', hall: 'Hall' };
  const NAME = { soap: 'Soap', dryer: 'Hair dryer', cabinet: 'Medicine cabinet', case: 'Suitcase', fan: 'Ceiling fan', lamp: 'Bedside lamp', stove: 'Tea towel', ball: 'Bowling ball', knives: 'Knives', skate: 'Roller skate', sword: 'Sword', clock: 'Grandfather clock' };
  const END = { soap: ['You slipped', 'on the soap. Of all things.'], dryer: ['You were electrocuted', 'by a hair dryer in the sink.'], cabinet: ['You were flattened', 'by the medicine cabinet. Ironic.'], case: ['You were flattened', 'by your own suitcase. Bon voyage.'], fan: ['You were sliced', 'by your biggest fan.'], lamp: ['You were toasted', 'by a lamp that fell asleep on the pillow.'], stove: ['You were toasted', 'by a tea towel. The bread was fine.'], ball: ['You were bowled over', 'by a ball off the shelf. Strike!'], knives: ['You were skewered', 'by the whole knife block.'], skate: ['You rolled away', 'on one roller skate, down the stairs.'], sword: ['You were skewered', 'by a sword that was only for show.'], clock: ['Your time was up', 'and the grandfather clock agreed.'] };
  // where your hands are in each chore's picture, and how they move: middle, how far round it, how much, how often
  const HANDS = { bath: [-.72, -.16, .55, .035, .004, 15], bed: [-.25, -.6, .5, .010, .016, 5], kitchen: [.36, .62, .5, .022, .020, 7], hall: [-.3, .02, .3, .008, .024, 9] };
  const view = new View($('c')), snd = new Sound(); let g, bot, role = 'you', mode = 'load', T = 0, mouse = [0, 0], held = false, space = false, over = null, end = null, results = [], lock = 0, glass = 0, pose = {}, off = {}, hover = null, beat = 0, tick = 0, scared = 0, taught = false, chosen = null, work = 0;
  const set = (el, h) => { if (el._h !== h) el.innerHTML = el._h = h; }, kbd = k => `<kbd>${k}</kbd>`, clock = t => { const m = 52 + Math.floor(t / R.DAY * 8 + 1e-6); return m > 59 ? '8:00' : '7:' + m; };
  const EYE = '<svg width=56 height=40 viewBox="-28 -20 56 40" fill=none stroke="#8fc4ff" stroke-width=4.5><path d="M-25 0Q0 -30 25 0Q0 30 -25 0Z" fill="#06080a90"/><circle r=8 fill="#8fc4ff" stroke=none /></svg>', BONE = on => `<svg width=30 height=92 viewBox="0 0 30 92" fill="${on ? '#f4efe2' : 'none'}" stroke="#f4efe2" stroke-width=3 opacity="${on ? 1 : .35}"><path d="M8 22C3 16 4 6 15 4C26 6 27 16 22 22C20 30 20 34 22 40C26 46 26 48 22 52C20 60 20 66 23 72C29 80 24 88 15 88C6 88 1 80 7 72C10 66 10 60 8 52C4 48 4 46 8 40C10 34 10 30 8 22Z"/></svg>`;
  // ------------------------------------------------------------------ where things are on the screen
  const W = () => hud.clientWidth, H = () => hud.clientHeight, S = PICTURES, deg = (x, y) => [x / S.size[0] * 2 * S.lon - S.lon, S.lat[1] - y / S.size[1] * (S.lat[1] - S.lat[0])];
  const box = t => { const r = HOME[t], k = role === 'you' ? 'room' : 'death', [a, b] = S.spots[r][k][t], q = g.things[t].off ? b : a, f = role === 'you' ? (x, y) => view.spot(...deg(x, y)) : (x, y) => view.flat(x, y), c = f((q[0] + q[2]) / 2, (q[1] + q[3]) / 2); if (!c) return null; const p = [[q[0], q[1]], [q[2], q[1]], [q[0], q[3]], [q[2], q[3]]].map(z => f(...z)).filter(Boolean), xs = p.map(z => z[0] * W()), ys = p.map(z => z[1] * H()); return { x: c[0] * W(), y: c[1] * H(), b: [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)] }; };
  const at = () => [(mouse[0] + 1) / 2 * W(), (mouse[1] + 1) / 2 * H()];
  function point() { // what your hand's on
    if (chosen && (held || still)) return chosen; const room = role === 'you' ? g.you.room : g.death.room; if (role === 'you' ? g.you.to || g.you.head > .3 : g.death.to) return null; const [mx, my] = at(); let best = null, far = 1;
    for (const t of THINGS[room]) { const q = box(t); if (!q) continue; const e = role === 'you' ? 60 : 40, dx = (mx - (q.b[0] + q.b[2]) / 2) / ((q.b[2] - q.b[0]) / 2 + e), dy = (my - (q.b[1] + q.b[3]) / 2) / ((q.b[3] - q.b[1]) / 2 + e); if (Math.hypot(dx, dy) > 1) continue; const d = Math.hypot(mx - q.x, my - q.y) / 2000; if (d < far) { far = d; best = t; } } return best;
  }
  // ------------------------------------------------------------------ what's written
  function write() {
    const on = mode === 'play' && !end, you = role === 'you'; for (const i of ['dots', 'list', 'say', 'bones', 'where', 'ring', 'aim', 'hand']) $(i).style.visibility = on ? '' : 'hidden'; document.body.classList.toggle('play', on); if (!on) return;
    const y = g.you, d = g.death, [mx, my] = at(), here = you ? y.to || y.room : d.to || d.room, left = R.DAY - g.t; set($('clock'), clock(g.t)); $('clock').style.color = left < R.DAY / 8 && Math.sin(T * 9) > 0 ? '#ff7a5c' : '';
    set($('jobs'), ORDER.map((r, i) => { const p = Math.min(1, g.done[r] / R.CHORE), did = p >= 1; return `<button data-room=${r} class="${r === here ? 'here ' : ''}${did ? 'did' : ''}">${!you && !y.to && y.room === r ? '<span class=p></span>' : ''}<span class=t>${you ? CHORE[r] : ROOM[r]}<i style="width:${Math.round(p * 50) * 2}%${did ? '' : ';top:94%'}"></i></span><kbd>${i + 1}</kbd></button>`; }).join(''));
    set($('bones'), you ? '' : Array.from({ length: R.NUDGES }, (_, i) => BONE(i < d.left)).join('')); set($('where'), ''); hover = point(); let dots = '';
    if (you) { if (hover) { const q = box(hover); if (q) dots = `<div class="dot near${q.b[3] > H() - 190 ? ' low' : ''}" style="left:${mx.toFixed(0)}px;top:${(my + 26).toFixed(0)}px;border:0;box-shadow:none"><span>${NAME[hover]}</span></div>`; } }
    else if (!d.to) for (const t of THINGS[d.room]) { const q = box(t); if (!q || g.things[t].off) continue; const see = g.sees(t), x = clamp(q.x, 40, W() - 40), yy = clamp(q.y, 40, H() - 60); dots += `<div class="dot${hover === t ? ' near' : ''}${see ? ' eye' : ''}${x > 420 ? ' side' : ''}" style="left:${x.toFixed(0)}px;top:${yy.toFixed(0)}px">${see ? EYE : ''}${hover === t ? `<span>${NAME[t]}</span>` : ''}</div>`; }
    set($('dots'), dots); const k = you ? y.fixing : d.pushing, c = 2 * Math.PI * 46; $('ring').style.left = mx + 'px'; $('ring').style.top = my + 'px'; set($('ring'), k > 0 ? `<svg width=110 height=110 viewBox="-55 -55 110 110" fill=none stroke-width=9><circle r=46 stroke="#06080a80"/><circle r=46 stroke="${you ? '#8fc4ff' : '#f4efe2'}" stroke-linecap=round stroke-dasharray="${(c * Math.min(1, k)).toFixed(0)} 999" transform="rotate(-90)"/></svg>` : '');
    $('aim').style.left = mx + 'px'; $('aim').style.top = my + 'px'; $('aim').hidden = !you || y.head > .5; const h = $('hand'); h.hidden = you; if (!you) { const n = held ? 'hand1' : 'hand0', p = S.all[n].at, s = .62; if (h._n !== n) { h._n = n; h.src = view.im[n].src; } h.style.transform = `translate(${mx - p[0] * s}px,${my - p[1] * s}px) scale(${s})`; }
    set($('say'), you ? y.to ? '' : y.head > .5 ? glass > .6 && !taught ? 'It’s behind you. Let go and look!' : '' : g.done[y.room] < R.CHORE ? `Hold ${kbd('Space')} to ${VERB[y.room]}` : 'Done here. Pick another room' : d.left ? hover && !g.things[hover].off && g.sees(hover) ? 'They’re looking at it' : '' : 'No nudges left. Haunt them');
  }
  function card(h, top) { const c = $('card'); c.classList.toggle('top', !!top); c.innerHTML = h; c.classList.add('on'); mode = 'card'; lock = T + .35; }
  function title() { results = []; role = 'you'; fresh(); card(`<h1>Accident Prone</h1><p>Get ready and get out by 8:00. Death has other plans.</p><nav><button id=go data-go=brief>Play</button></nav>`, true); scene = 'title'; }
  function brief() { const you = !results.length; scene = you ? 'bed' : 'death'; card(you ? `<h1>You’re running late</h1><p>Hold ${kbdp('Space')} to do a chore, ${kbdp('1–4')} to change rooms. Something out of place will kill you while you work. Click and hold it to put it back.</p><nav><button id=go data-go=play>Get up</button></nav>` : `<h1>Now you’re Death</h1><p>Click and hold a thing to nudge it, but only where they aren’t looking. ${kbdp('1–4')} to change rooms. Anything shiny shows them you’re there.</p><nav><button id=go data-go=play>Haunt them</button></nav>`); }
  const kbdp = k => `<b style="font-weight:400;border:3px solid;border-radius:9px;padding:0 14px">${k}</b>`; let scene = 'title';
  const how = o => o.how === 'out' ? `Out at ${clock(o.t)}` : `${o.how === 'dead' ? 'Dead' : 'Late'}, ${ORDER.filter(r => o.done[r] >= R.CHORE).length} of 4 chores`;
  function finish() {
    const o = { ...g.over, done: { ...g.done } }, you = role === 'you', [a, b] = o.thing ? END[o.thing] : [], them = s => s.replace(/^You were/, 'They were').replace(/^You /, 'They ').replace(/^Your/, 'Their').replace('by your own', 'by their own').replace('by your', 'by their'); results.push(o); scene = 'over';
    const h = o.how === 'out' ? (you ? 'You made it out!' : 'They made it out') : o.how === 'late' ? (you ? 'You’re late' : 'They’re late') : you ? a : them(a), p = o.how === 'out' ? `At ${clock(o.t)}, in one piece.` : o.how === 'late' ? 'Still alive, though.' : you ? b : them(b);
    if (results.length < 2) return card(`<h1>${h}</h1><p>${p}</p><nav><button id=go data-go=brief>Your turn to haunt</button></nav>`);
    const [m, r] = results.map(Game.score), d = m - r; snd.play(d > .005 ? 'win' : 'lose', .7); card(`<p>${h}${o.thing || h.endsWith('!') ? '' : '.'} ${p}</p><h1>${d > .005 ? 'You win!' : d < -.005 ? 'You lose' : 'A draw'}</h1><div id=tally><span><b>You</b>${how(results[0])}</span><span><b>Rival</b>${how(results[1])}</span></div><nav><button id=go data-go=again>Play again</button></nav>`);
  }
  // ------------------------------------------------------------------ a round
  function fresh(seed = Math.floor(Math.random() * 1e9), other) { g = new Game(seed); bot = other || (role === 'you' ? new Reaper(seed, { slow: .5 }) : new Sleeper(seed)); end = null; held = space = false; chosen = null; glass = 0; pose = {}; off = {}; scared = 0; }
  function begin(as, seed, other) { role = as; fresh(seed, other); $('card').classList.remove('on'); mode = 'play'; }
  const go = to => { snd.start(); if (to === 'again') { results = []; to = 'brief'; } if (to === 'brief') { role = results.length ? 'death' : 'you'; fresh(); brief(); } else begin(results.length ? 'death' : 'you'); };
  const walk = r => { if (mode !== 'play' || end) return; (role === 'you' ? g.go(r) : g.drift(r)); chosen = null; };
  addEventListener('keydown', e => { if (e.repeat) { if (e.code === 'Space') e.preventDefault(); return; } const n = '1234'.indexOf(e.key); if (n >= 0 && e.key) walk(ORDER[n]); if (e.code === 'Space' || e.code === 'Enter') { e.preventDefault(); if (mode === 'card') { const b = $('go'); if (b && T > lock) go(b.dataset.go); } else if (e.code === 'Space') space = true; } });
  addEventListener('keyup', e => { if (e.code === 'Space') { e.preventDefault(); space = false; } }); addEventListener('blur', () => { held = space = false; chosen = null; }); addEventListener('contextmenu', e => e.preventDefault());
  addEventListener('pointermove', e => mouse = [e.clientX / innerWidth * 2 - 1, e.clientY / innerHeight * 2 - 1]); addEventListener('pointerup', () => { held = false; chosen = null; });
  addEventListener('pointerdown', e => { mouse = [e.clientX / innerWidth * 2 - 1, e.clientY / innerHeight * 2 - 1]; const b = e.target.closest('button'); if (mode !== 'play' || end) return; if (b && b.dataset.room) return walk(b.dataset.room); chosen = null; held = true; chosen = pick(); });
  addEventListener('click', e => { if (e.target.id === 'go' && T > lock - .2) go(e.target.dataset.go); });
  const stop = e => { end = { t: 0, how: e.how, thing: e.thing, yaw: g.you.yaw, pitch: g.you.pitch, head: g.you.head, room: g.you.room }; if (e.how === 'dead') snd.play('sting', .5); if (e.how === 'out') snd.play('door', .8); if (e.how === 'late') snd.play('dong', .5); };
  const pick = () => { held = false; const t = point(); held = true; return t; }, pan = t => role === 'you' ? clamp((AT[t][0] - g.you.yaw) / 70, -1, 1) : clamp(AT[t][0] / 90, -1, 1);
  function hear(e) {
    const you = role === 'you', near = g.you.room === g.death.room && !g.death.to;
    switch (e.kind) {
      case 'walk': if (you) for (let i = 0; i < 4; i++) setTimeout(() => snd.play('step', .4, i % 2 ? .15 : -.15), i * 430 + 120); break;
      case 'arrive': if (!you && near) snd.play('step', .3); break;
      case 'drift': if (!you) snd.play('drift', .5); break;
      case 'down': case 'up': if (you) snd.play('cloth', .5); if (e.kind === 'up' && glass > .6) taught = true; break;
      case 'chore': snd.play('done', you || near ? .6 : .15); break;
      case 'nudge': snd.play('scrape', you ? e.near ? .22 : 0 : .7, pan(e.thing), you ? 2600 : undefined); break;
      case 'fixed': if (you || near) snd.play('set', .7, pan(e.thing)); chosen = null; break;
      case 'creak': if (you || near) snd.play('creak', .55, pan(e.thing), 5000); if (you) scared = 1; break;
      case 'seen': if (!you) snd.play('no', .5); break;
      case 'over': stop(e); break;
    }
  }
  function step(dt) {
    T += dt; const you = role === 'you', y = g.you, d = g.death;
    if (mode === 'play' && !end) {
      if (you) { const s = 260 * dt, lim = (a, b) => a + clamp(b - a, -s, s), ease = 1 - Math.exp(-dt * 12), wy = mouse[0] * R.YAW, wp = -6 + (mouse[1] < 0 ? -mouse[1] * (R.PITCH[1] + 6) : mouse[1] * (R.PITCH[0] + 6)); if (y.head < .5 && !chosen) { y.yaw = lim(y.yaw, y.yaw + (wy - y.yaw) * ease); y.pitch = lim(y.pitch, y.pitch + (wp - y.pitch) * ease); } y.work = space; y.fix = held && chosen && !space ? chosen : null; }
      else d.push = held && chosen ? chosen : null;
      bot.think(g, dt); const n = g.events.length; g.step(dt); for (let i = n; i < g.events.length; i++) hear(g.events[i]);
      if (you && y.head === 1 && space && g.done[y.room] < R.CHORE) { work += dt; if ((tick -= dt) < 0) { tick = { bath: .26, bed: .7, kitchen: .32, hall: .3 }[y.room]; snd.play(y.room, .35); } }
    }
    if (end) { const a = end.t; end.t += dt; const hit = s => a < s && end.t >= s; if (end.how === 'dead' && hit(.72)) snd.play(end.thing, .9); if (hit({ dead: 2.0, out: 1.9, late: 1.6 }[end.how])) { finish(); if (results.length < 2) snd.play(end.how === 'out' === (role === 'you') ? 'win' : 'lose', .6); } }
    glass = clamp(glass + (g.behind() ? dt : -dt) / .45, 0, 1); scared = Math.max(0, scared - dt / 3); const fear = end ? 0 : Math.max(scared, you && y.head > .5 ? glass * .6 : 0); if (fear > .25 && (beat -= dt) < 0) { beat = 1 - fear * .4; snd.play('heart', fear * .7); }
    snd.feel(mode === 'play' ? fear : 0, mode === 'play' && !end && you && y.room === 'kitchen' && y.head > .5 ? 1 : 0, mode === 'play' && !you && !end ? 1 : 0);
    const now = y.to || y.room !== d.room ? null : y.head > .5 ? 'work' : y.yaw < -20 ? '-1' : y.yaw > 20 ? '1' : '0'; for (const p of ['-1', '0', '1', 'work']) pose[p] = clamp((pose[p] || 0) + (p === now ? dt : -dt) / .14, 0, 1); for (const t of THINGS[d.room]) off[t] = clamp((off[t] || 0) + (g.things[t].off ? dt : -dt) / .12, 0, 1);
  }
  // ------------------------------------------------------------------ what it looks like
  const FOV = 74, bob = () => [Math.sin(T * .7) * .25, Math.sin(T * 1.13) * .18];
  function close(r, ab, o = {}) { const h = HANDS[r], p = work * h[5]; return { a: r + '0', b: r + '1', ab, mix: 1, warp: [h[0], h[1], h[2], h[3] * Math.sin(p), h[4] * Math.sin(p * (r === 'bath' ? 2 : 1) + 1)], ...o }; }
  function draw() {
    const y = g.you, d = g.death, [bx, by] = bob(), base = { yaw: bx, pitch: -8 + by, fov: FOV, mix: 0, a: 'kitchen0', t: T * 7.77, zoom: 1 }, off1 = r => THINGS[r].filter(t => g.things[t].off);
    if (mode === 'card') {
      if (scene === 'title') view.draw({ ...base, ...close('kitchen', .5 + .5 * ramp(-.2, .5, Math.sin(T * .6))), zoom: 1.03 + .02 * Math.sin(T * .2), shift: -.03, fade: .85 });
      else if (scene === 'bed') { view.room('bed', []); view.draw({ ...base, yaw: Math.sin(T * .2) * 9, fade: .34 }); }
      else if (scene === 'death') { view.above('kitchen', [], []); view.draw({ ...base, a: 'above', mix: 1, cold: .3, fade: .3 }); }
      else if (end.how === 'dead') { view.room(end.room, [end.thing]); view.draw({ ...base, yaw: TO[end.thing][0] + bx, pitch: clamp(TO[end.thing][1], -36, 14) + by, fov: 60, cold: .55, fade: .26 * ramp(0, .8, end.t - 2) }); } else { view.room(end.room, []); view.draw({ ...base, fade: .28, cold: end.how === 'late' ? .5 : 0 }); }
    } else if (end) {
      const t = end.t, q = end.thing && TO[end.thing];
      if (end.how === 'dead') { const k = ramp(.02, .3, t), r = Math.max(0, t - .34) / .38; view.room(end.room, off1(end.room)); view.draw({ ...base, ...(t < .1 && role === 'you' ? close(end.room, glass) : {}), mix: role === 'you' ? 1 - ramp(0, .1, t) : 0, yaw: mixn(end.yaw * .3, q[0], k), pitch: mixn(-26, clamp(q[1], -50, 30), k), fov: FOV - 52 * r * r, roll: Math.sin(t * 60) * .8 * ramp(.3, .7, t), rush: r * .5, blur: .2 * Math.sin(Math.PI * k), lit: 1 + .5 * ramp(.3, .7, t), fade: t > .72 ? 0 : 1 }); }
      else { view.room(end.room, off1(end.room)); const w = end.how === 'out' ? ramp(.1, .9, t) * (1 - ramp(1.1, 1.9, t)) : 0; view.draw({ ...base, yaw: mixn(end.yaw, 0, ramp(0, .6, t)), mix: 0, white: w * .95, cold: end.how === 'late' ? ramp(0, 1, t) * .5 : 0, fade: 1 - .72 * ramp(.9, 1.9, t) }); }
    } else if (role === 'you') {
      const k = y.to ? y.walk : 1, r = y.to && k > .5 ? y.to : y.room, h = y.head, fade = y.to ? 1 - ramp(.06, .36, k) + ramp(.8, 1, k) : 1, [sx, sy] = [Math.sin(T * 13) * (y.to ? .6 : 0), Math.abs(Math.sin(T * 6.5)) * (y.to ? 1.2 : 0)]; if (h < .9) view.room(r, off1(r)); const e = h * h * (3 - 2 * h);
      view.draw({ ...base, ...close(r, glass), yaw: y.yaw * (1 - e) + bx + sx, pitch: mixn(y.pitch, -30, e) + by + sy, fov: mixn(FOV, 58, e) - (y.to ? 10 * ramp(0, .4, k) * (k < .5 ? 1 : 0) : 0), mix: ramp(.38, .62, h), zoom: 1.02 + .16 * (1 - ramp(.4, 1, h)) + by * .006, shift: (1 - h) * .1, blur: Math.sin(Math.PI * h) * .3, fade, fear: scared * .7 + (h > .5 ? glass * .35 : 0) });
    } else { const k = d.to ? d.drift : 1, r = d.to && k > .5 ? d.to : d.room, q = v => Math.round(v * 8) / 8; view.above(r, THINGS[r].map(t => [t, r === d.room ? q(off[t] ?? 0) : +g.things[t].off]), r === d.room ? Object.entries(pose).map(([p, a]) => [p, q(a)]) : []); view.draw({ ...base, a: 'above', b: 'above', mix: 1, cold: .28, zoom: d.to ? 1 + .25 * ramp(0, .4, k) * (k < .5) : 1, blur: 0, rush: d.to ? .3 * Math.sin(Math.PI * k) : 0, fade: d.to ? 1 - ramp(.15, .42, k) + ramp(.62, 1, k) : 1 }); }
    write();
  }
  const size = () => { const k = Math.min(innerWidth / 1920, innerHeight / 1080); hud.style.width = innerWidth / k + 'px'; hud.style.height = innerHeight / k + 'px'; hud.style.transform = `scale(${k})`; view.fit(); }; addEventListener('resize', size);
  let was = 0; const loop = n => { const dt = Math.min(.05, (n - was) / 1000 || 0); was = n; const s = Math.ceil(dt * 60 - .01) || 1; for (let i = 0; i < s; i++) step(dt / s); draw(); requestAnimationFrame(loop); };
  view.load(p => $('load').textContent = `Waking up: ${Math.round(p * 100)}%`).then(() => { size(); hud.hidden = false; title(); draw(); $('load').remove(); if (!still) requestAnimationFrame(loop); window.PLAY = { get g() { return g; }, get bot() { return bot; }, get end() { return end; }, get mode() { return mode; }, get role() { return role; }, get results() { return results; }, set results(v) { results = v; }, view, title, brief, begin, step, draw, box, walk, work: v => space = v, hold: t => { held = !!t; chosen = t; }, glass: v => glass = v, over: () => stop(g.over), aim: (x, y) => mouse = [x, y], run(s) { for (let i = 0; i < s * 60; i++) step(1 / 60); draw(); } }; });
})();
