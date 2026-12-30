// node shot.js [three.min.js] [folder]: plays through the mockup by itself and takes pictures. Needs Playwright.
const { chromium } = require('playwright'), path = require('path'), fs = require('fs');
const lib = process.argv[2], out = process.argv[3] || path.join(__dirname, 'pictures'), only = process.argv[4];
(async () => {
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const errors = [];
  const open = async (w, h, o = {}) => {
    const p = await b.newPage({ viewport: { width: w, height: h }, ...o });
    p.on('pageerror', e => errors.push(e.message)); p.on('console', m => { if (m.type() === 'error' || /THREE/.test(m.text())) errors.push(m.text()); });
    if (lib) await p.route('**/three.min.js', r => r.fulfill({ path: lib, contentType: 'text/javascript' }));
    await p.goto('file://' + path.join(__dirname, 'index.html'));
    await p.waitForFunction(() => window.RunItBack, null, { timeout: 60000 }); await p.evaluate(() => RunItBack.stop()); return p;
  };
  // Steps the game itself, so that a slow machine doesn't matter. Only the last step is drawn.
  const play = (p, secs, line) => p.evaluate(([secs, line]) => {
    const R = RunItBack, draw = R.stage.draw; R.stage.draw = function (dt) { Figure.time.value += dt; R.deck.glitch = Math.max(0, R.deck.glitch - dt * 2.6); R.deck.u.uT.value += dt; };
    window.driver = line !== null && line !== undefined ? new Sim.Driver(Sim.Lines[line]) : window.driver;
    for (let i = 0; i < secs * 60; i++) {
      if (window.driver && R.runner && R.phase.t >= 0) { const d = window.driver.pad(R.runner), s = Math.sin(R.stage.yaw), c = Math.cos(R.stage.yaw), f = d.mx * s + d.mz * c, r = -d.mx * c + d.mz * s; R.down.jump = d.hold; for (const k of ['jump', 'slide', 'flip']) if (d[k]) R.hit[k] = true; window.steer = [r, f]; const g = navigator; Object.defineProperty(g, 'getGamepads', { configurable: true, value: () => [{ axes: [r * 1, -f, 0, 0], buttons: [] }] }); }
      if (i > secs * 60 - 2) R.stage.draw = draw; R.step(1 / 60 + 1e-6);
    }
    R.stage.draw = draw; return { phase: R.phase.name, t: R.phase.t };
  }, [secs, line]);
  const shot = (p, n) => p.screenshot({ path: path.join(out, n + '.jpg'), type: 'jpeg', quality: 88 });
  const jobs = {
    async title() { const p = await open(1280, 720); await p.evaluate(() => { RunItBack.phase.i = 1; RunItBack.phase.next(); }); await play(p, 2.7); await shot(p, '1-title'); },
    async film() { const p = await open(1280, 720); await p.evaluate(() => { RunItBack.begin(0); RunItBack.match.force = Sim.Lines[4]; RunItBack.go('film'); }); await play(p, 2.3 + 5.8); await p.evaluate(() => { const S = RunItBack.stage, f = S.film; S.film = function (a, dt, s) { f.call(this, a, dt, s, 9); }; }); await play(p, 0.35); await shot(p, '2-film'); },
    async ghost() { const p = await open(1280, 720); await p.evaluate(() => { RunItBack.begin(0); RunItBack.match.tape = Sim.shoot(Sim.Lines[2]); RunItBack.go('copy'); }); await play(p, 3 + 1.75, 2); await shot(p, '3-new-tape'); await play(p, 6); console.log(await play(p, 0.1)); await shot(p, '6-verdict'); },
    async worn() { const p = await open(1280, 720); await p.evaluate(() => { RunItBack.begin(1); const t = RunItBack.match.tape = Sim.shoot(Sim.Lines[6]); t.moves.forEach((m, i) => m.filmed = i !== 1); RunItBack.go('copy'); }); await play(p, 3 + 2.1, 6); await shot(p, '4-worn-tape'); },
    async wrecked() { const p = await open(1280, 720); await p.evaluate(() => { RunItBack.begin(2); RunItBack.match.tape = Sim.shoot(Sim.Lines[5]); RunItBack.go('copy'); }); await play(p, 3 + 4.55, 5); await shot(p, '5-wrecked-tape'); },
    async rec() { const p = await open(1280, 720); await p.evaluate(() => { RunItBack.begin(0); RunItBack.match.turn = 1; RunItBack.go('rec'); }); await play(p, 2.3 + 2.75, 0); await shot(p, '7-record'); await play(p, 6); await p.evaluate(() => { RunItBack.hit.ok = true; window.driver = null; RunItBack.down.jump = false; }); await play(p, 3.4); await shot(p, '8-rival-copies'); console.log(await play(p, 0.1)); },
    async phone() { const p = await open(390, 780, { hasTouch: true, isMobile: true }); await play(p, 1); await shot(p, 'phone-title'); await p.evaluate(() => { RunItBack.begin(0); RunItBack.match.tape = Sim.shoot(Sim.Lines[0]); RunItBack.go('copy'); }); await play(p, 1.5); await shot(p, 'phone-ready'); await play(p, 1.5 + 2.4, 0); await shot(p, 'phone-copy'); },
  };
  await Promise.all(Object.entries(jobs).filter(([k]) => !only || only.split(',').includes(k)).map(async ([k, f]) => { try { await f(); } catch (e) { errors.push(k + ': ' + e.message.slice(0, 400)); } }));
  await b.close(); console.log(errors.length ? [...new Set(errors)].join('\n') : 'no errors');
})();
