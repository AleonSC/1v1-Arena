// The page: what is on top of the two pictures, the mouse and the keys.
{
  const $ = s => document.querySelector(s), all = s => [...document.querySelectorAll(s)];
  const seek = $('#seek'), hide = $('#hide'), sx = $('#seek .pic').getContext('2d'), hx = $('#hide .pic').getContext('2d'), tag = $('.tag'), slot = $('.slot'), bar = $('.slot i'), work = $('.work');
  const css = i => '#' + HEX[NAMES[i]], mouse = { x: W / 2, y: H / 2, drag: null };
  window.ui = {
    looks() {
      const h = G.h, c = $('#copied').getContext('2d'); slot.className = 'slot' + (h.wear ? ' on' : h.copy && !h.wait ? ' set' : '');
      if (h.copy) portrait($('#copied'), h.copy, P.navy); else { c.fillStyle = css(P.navy); c.fillRect(0, 0, 99, 120); }
    },
    end() { document.body.classList.toggle('over', !!G.over); const t = G.over === 'found' ? 'Found you' : G.over === 'away' ? 'Got away' : 'Time is up'; for (const e2 of all('.end strong')) e2.textContent = t; $('#seek .end strong').textContent = G.over === 'found' ? 'There you are!' : t; },
  };
  const fresh = seed => { start(seed); ui.looks(); ui.end(); };
  function setMode(m) { G.mode = m; input.hider = input.seeker = 0; document.body.className = m === 'both' ? '' : 'solo ' + m; for (const b2 of all('nav button')) b2.setAttribute('aria-pressed', b2.dataset.mode === m); fresh(); (m === 'hider' ? hide : seek).focus({ preventScroll: true }); }
  window.setMode = setMode;

  // ---- The seeker's cursor and what the page draws on their picture.
  const dots = (ctx, x, y) => { ARROW.forEach((row, j) => [...row].forEach((ch, i) => { if (ch !== ' ') { ctx.fillStyle = css(ch === 'X' ? P.black : P.white); ctx.fillRect(x + i, y + j, 1, 1); } })); };
  function ring(ctx, p, r, col, dash) { const s = onScreen(V.seekerVP, p.x, 0, p.z), n = Math.round(r * G.zoom * 5); ctx.fillStyle = css(col); for (let i = 0; i < n; i++) { if (dash && (i + Math.floor(G.time * 14)) % 12 > 6) continue; const a = i / n * 6.2832; ctx.fillRect(Math.round(s.x + Math.cos(a) * r * G.zoom), Math.round(s.y + Math.sin(a) * r * G.zoom / 2), 2, 2); } }
  function overSeeker() {
    if (G.hint) ring(sx, G.hint, R.hintWide, P.yellow, true);
    if (G.found) { const s = onScreen(V.seekerVP, G.found.x, .9, G.found.z); sx.strokeStyle = css(P.yellow); sx.lineWidth = 3; sx.beginPath(); sx.ellipse(s.x, s.y, 1.1 * G.zoom, 1.35 * G.zoom, 0, 0, 7); sx.stroke(); }
    const k = G.cur; let { x, y } = mouse; if (!playsSeeker() || G.still) { const s = onScreen(V.seekerVP, k.x, .9, k.z); x = s.x; y = s.y; } x = Math.round(x); y = Math.round(y);
    if (k.wait) { const f = k.wait / R.hourglass; sx.fillStyle = css(P.black); sx.fillRect(x - 1, y - 1, 13, 19); sx.fillStyle = css(P.white); for (let j = 0; j < 15; j++) { const w = 1 + Math.abs(j - 7) * 1.1; sx.fillRect(Math.round(x + 5.5 - w / 2), y + 1 + j, Math.round(w), 1); } sx.fillStyle = css(P.amber); for (let j = 0; j < 7; j++) { if (j > 7 - f * 7) sx.fillRect(Math.round(x + 5.5 - (7 - j) / 2), y + 1 + j, 7 - j, 1); if (j < (1 - f) * 7) sx.fillRect(Math.round(x + 5.5 - (7 - j) / 2), y + 15 - j, 7 - j, 1); } }
    else dots(sx, x, y + (k.stab ? 2 : 0));
  }
  function hud() {
    const h = G.h, s = Math.ceil(G.left), t = `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`; for (const c of all('.clock')) if (c.textContent !== t) c.textContent = t;
    $('#seek .got').textContent = `${h.got} of ${R.needed} gone`; $('#hide .got').textContent = `${h.got} / ${R.needed}`;
    bar.style.height = h.wear ? (1 - h.wear / R.wearTime) * 100 + '%' : h.wait ? h.wait / R.wearWait * 100 + '%' : '0';
    $('#lookline').textContent = h.wear ? `Wearing it: ${Math.ceil(h.wear)}` : h.wait ? `Ready in ${Math.ceil(h.wait)}` : h.copy ? 'Ready to wear' : 'No look yet';
    work.style.width = h.work / R.ticketTime * 12 + '%';
    const q = G.over || h.wear ? null : G.tag ?? copyNearest(); tag.hidden = true;
    if (q && V.hiderVP) { const p = onScreen(V.hiderVP, q.x, 2 * q.scale + .22, q.z); if (p.ahead && p.x > 40 && p.x < 600 && p.y > 40 && p.y < 300) { tag.hidden = false; if (!tag.innerHTML) tag.innerHTML = '<kbd>E</kbd>Copy'; tag.style.left = p.x / 6.4 + '%'; tag.style.top = p.y / 3.6 + '%'; } }
  }
  function draw() {
    const both = G.mode === 'both', h = G.h, eye = hiderEye(), dir = { x: Math.sin(h.yaw), z: Math.cos(h.yaw) };
    const inWay = p => { if (p === h) return !!G.first; const dx = p.x - eye.x, dz = p.z - eye.z, f = dx * dir.x + dz * dir.z, s = Math.abs(dx * dir.z - dz * dir.x); return f < (G.first ? .5 : 3.6) && f > -1 && s < .62 + (G.first ? 0 : .12); };
    handOver(G.people, G.mode === 'seeker' ? null : eye, inWay); drawShadows();
    if (G.mode !== 'hider') { drawSeeker(sx, G.at, G.zoom); overSeeker(); }
    if (G.mode !== 'seeker') drawHider(hx, eye, h.yaw, h.pitch, pointer(), G.tickets, G.fear, G.time);
    hud();
  }
  window.drawAll = draw;

  // ---- Mouse and keys.
  const spotOf = (ev, el) => { const r = el.getBoundingClientRect(); return { x: (ev.clientX - r.left) / r.width * W, y: (ev.clientY - r.top) / r.height * H }; };
  const pan = (dx, dy) => { const k = Math.SQRT1_2 / G.zoom; G.at.x += (dx + dy * 2) * k; G.at.z += (-dx + dy * 2) * k; G.at.x = Math.max(-34, Math.min(34, G.at.x)); G.at.z = Math.max(-34, Math.min(34, G.at.z)); };
  seek.addEventListener('pointermove', ev => { const p = spotOf(ev, seek); if (mouse.drag) { pan(mouse.drag.x - p.x, mouse.drag.y - p.y); mouse.drag = p; } mouse.x = p.x; mouse.y = p.y; input.seeker = G.time; });
  seek.addEventListener('pointerdown', ev => { if (G.over) return fresh(); const p = spotOf(ev, seek); mouse.x = p.x; mouse.y = p.y; input.seeker = G.time; if (ev.button) mouse.drag = p; else click(under(p.x, p.y)); });
  addEventListener('pointerup', () => { mouse.drag = null; }); seek.addEventListener('contextmenu', ev => ev.preventDefault());
  seek.addEventListener('wheel', ev => { ev.preventDefault(); const z = ev.deltaY < 0 ? 22 : 11; if (z === G.zoom) return; const a = onFloor(V.seekerVP, mouse.x, mouse.y); G.zoom = z; const b2 = onFloor(seekerCamera(G.at, z), mouse.x, mouse.y); G.at.x += a.x - b2.x; G.at.z += a.z - b2.z; }, { passive: false });
  hide.addEventListener('pointerdown', () => { if (G.over) return fresh(); input.hider = G.time || .01; hide.focus(); if (G.mode === 'hider') { try { hide.requestPointerLock()?.catch?.(() => {}); } catch { /* then by dragging */ } hide.drag = true; } });
  addEventListener('pointerup', () => { hide.drag = false; });
  addEventListener('pointermove', ev => { if (G.mode === 'hider' && (document.pointerLockElement === hide || hide.drag)) { G.h.yaw -= ev.movementX * .003; G.h.pitch = Math.max(-.5, Math.min(1.1, G.h.pitch - ev.movementY * .003)); } });
  const name = k => ({ ArrowUp: 'w', ArrowDown: 's', ArrowLeft: 'a', ArrowRight: 'd' })[k] || k.toLowerCase();
  addEventListener('keydown', ev => {
    const k = name(ev.key); if (ev.ctrlKey || ev.metaKey || !['w', 'a', 's', 'd', 'e', 'q', 'v', 'shift'].includes(k)) return; if (ev.target.tagName !== 'BUTTON') ev.preventDefault();
    keys[k] = true; if (G.mode === 'seeker') return; input.hider = G.time || .01; if (k === 'e') copy(); if (k === 'q') wear(); if (k === 'v') G.first = !G.first;
  });
  addEventListener('keyup', ev => { keys[name(ev.key)] = false; }); addEventListener('blur', () => { for (const k in keys) keys[k] = false; });
  for (const b2 of all('nav button')) b2.onclick = () => setMode(b2.dataset.mode);

  let last = 0;
  function frame(t) {
    const dt = Math.min(.05, (t - last) / 1000 || 0); last = t;
    if (G.mode === 'seeker') pan(((keys.d ? 1 : 0) - (keys.a ? 1 : 0)) * dt * 320, ((keys.s ? 1 : 0) - (keys.w ? 1 : 0)) * dt * 220);
    if (playsHider() && Object.values(keys).some(Boolean)) input.hider = G.time;
    if (playsSeeker() && V.seekerVP && !G.cur.stab) { const p = onFloor(V.seekerVP, mouse.x, mouse.y, .9); G.cur.tx = p.x; G.cur.tz = p.z; }
    step(dt); draw(); if (!window.HOLD) requestAnimationFrame(frame);
  }
  setUp(); for (const k of KIND) { room(V.crowd[k].far.geometry, 900); room(V.crowd[k].near.geometry, MAXNEAR); }
  start(7); G.cur.x = G.cur.tx = G.h.x + 9; G.cur.z = G.cur.tz = G.h.z - 5; portrait($('#wanted'), WANTED, P.sand, true); ui.looks();
  window.READY = true; if (!window.HOLD) requestAnimationFrame(frame);
}
