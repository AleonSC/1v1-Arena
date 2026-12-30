{
  const LOOKS = [
    ['anime', '1988 anime', 'Painted cels: hard shadows, ink lines, long tail lights over a night city.'],
    ['ice', 'Ice run', 'The pipe is a bobsled run cut in a glacier. The light travels inside the ice.'],
    ['day', 'Daylight', 'White porcelain, clear sky. Colour comes only from the bikes and their light.'],
    ['neon', 'Neon signs', 'Everything is a bent glass tube on brackets, like a sign shop at night.'],
    ['photo', 'Long exposure', 'One photo with the shutter left open. Whatever moves becomes light.'],
  ];
  document.getElementById('looks').innerHTML = LOOKS.map(([k, n, d]) => `<figure><div><img src="pictures/${k}-pipe.jpg" alt="${n}: the half pipe" loading="lazy"><img src="pictures/${k}-tunnel.jpg" alt="${n}: a tunnel" loading="lazy"></div><figcaption><h3>${n}</h3><span>${d}</span></figcaption></figure>`).join('');

  const $ = i => document.getElementById(i), stage = $('stage'), cv = $('c'), game = new Game(), view = new View(cv), keys = {}, touch = {}, calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
  window.mock = { game, view };
  const fit = () => view.size(stage.clientWidth, stage.clientHeight, Math.min(window.devicePixelRatio || 1, 1600 / stage.clientWidth, 2)); fit(); new ResizeObserver(fit).observe(stage);
  const race = () => { Sound.start(); game.reset(); view.msg = null; view.camA = null; cv.focus({ preventScroll: true }); };
  const tell = e => {
    view.tell(e); if (e.kind === 'count') { Sound.hit('count'); return; } if (e.b.i) return; Sound.hit(e.kind);
    const m = { smash: ['CRASH', '#ff5a5a'], wall: ['HIT THE LIGHT', css(RIVAL)], boom: ['SOUND BARRIER', '#ffffff'], top: ['1000 MPH', '#ffffff'], pad: ['+32 MPH', css(GO)] }[e.kind]; if (m) view.msg = { text: m[0], color: m[1], t: e.kind === 'top' ? 2.4 : e.kind === 'pad' ? .5 : 1.1, k: e.kind === 'pad' ? 1 : 0 };
  };
  addEventListener('keydown', e => {
    if (e.target.tagName === 'BUTTON' && /Enter|Space/.test(e.code)) return; if (e.ctrlKey || e.metaKey || e.altKey) return;
    const mine = document.activeElement === cv || document.fullscreenElement; if (e.code === 'KeyR' || (e.code === 'Enter' && (game.auto || game.over))) { e.preventDefault(); race(); return; }
    if (/Arrow|Space/.test(e.code) && (mine || !game.auto) && !(document.activeElement.tagName === 'BUTTON' && e.code === 'Space')) e.preventDefault(); keys[e.code] = 1;
  });
  addEventListener('keyup', e => delete keys[e.code]); addEventListener('blur', () => { for (const k in keys) delete keys[k]; });
  cv.addEventListener('pointerdown', e => { view.touch = e.pointerType !== 'mouse'; if (game.auto || game.over > 1) return race(); const r = cv.getBoundingClientRect(); touch[e.pointerId] = e.clientX - r.left < r.width / 2 ? -1 : 1; try { cv.setPointerCapture(e.pointerId); } catch { } });
  for (const n of ['pointerup', 'pointercancel']) cv.addEventListener(n, e => delete touch[e.pointerId]);
  view.touch = matchMedia('(pointer: coarse)').matches;
  $('race').onclick = race; $('skip').onclick = () => { race(); game.skip(); };
  $('glow').onclick = e => { view.show = [1, 2, 0][[1, 2, 0].indexOf(view.show) + 1] ?? 1; e.target.textContent = 'Glow: ' + ['off', 'on', 'only'][view.show]; };
  $('snd').onclick = e => { Sound.on = !Sound.on; e.target.textContent = 'Sound: ' + (Sound.on ? 'on' : 'off'); };
  if (stage.requestFullscreen) $('full').onclick = () => { stage.requestFullscreen().catch(() => { }); cv.focus(); }; else $('full').remove();
  const pad = () => { const p = [...(navigator.getGamepads?.() || [])].find(Boolean); return p ? { x: Math.abs(p.axes[0]) > .15 ? p.axes[0] : 0, b: p.buttons[6]?.value || 0 } : { x: 0, b: 0 }; };
  let last = 0, seen = true, bank = 0; new IntersectionObserver(([e]) => seen = e.isIntersecting).observe(stage);
  view.step = (dt, input) => { bank += dt; while (bank >= 1 / 120) { game.step(1 / 120, input); bank -= 1 / 120; } game.events.splice(0).forEach(tell); if (view.msg) view.msg.t -= dt; };
  const frame = now => {
    requestAnimationFrame(frame); const dt = Math.min(.05, (now - last) / 1000 || 0); last = now; if (view.held) return; const live = seen && !document.hidden; Sound.drive(game.bikes[0], live && !game.auto); if (!live) return;
    if (calm && game.auto) { if (view.once) return; view.once = 1; view.still = 1; view.draw(game, .016); view.still = 0; return; } view.once = 0;
    const p = pad(), t = Object.values(touch).pop() || 0;
    view.step(dt, { steer: clamp((keys.KeyD || keys.ArrowRight || 0) - (keys.KeyA || keys.ArrowLeft || 0) + t + p.x, -1, 1), gas: keys.KeyS || keys.ArrowDown || p.b > .3 ? -1 : 1 });
    view.draw(game, dt);
  };
  requestAnimationFrame(frame);
}
