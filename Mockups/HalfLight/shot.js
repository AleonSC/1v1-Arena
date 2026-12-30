// node shot.js game [folder]    pictures of the PS1 version
// node shot.js looks [folder]   the other styles, all or ONLY=anime,ice (needs only a browser, no server)
// node shot.js play [folder]    a race by the bot, every few seconds
// node shot.js check            does a whole race work, and how fast do they get?
const { chromium } = require('playwright'), path = require('path');
(async () => {
  const mode = process.argv[2] || 'game', dir = process.argv[3] || path.join(__dirname, 'pictures'), b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--ignore-gpu-blocklist', '--allow-file-access-from-files'] });
  const p = await b.newPage({ viewport: { width: +(process.env.W || 1280), height: +(process.env.H || 878) } });
  p.on('console', m => /error|warn/i.test(m.type()) && !/ERR_|deprecated|GPU stall/.test(m.text()) && console.log(m.text().slice(0, 1500))); p.on('pageerror', e => console.log('PAGE', e.stack));
  await p.goto('file://' + path.join(__dirname, 'index.html')); await p.waitForFunction(() => window.mock);
  if (mode === 'check') console.log(await p.evaluate(() => {
    const out = [], { view } = mock; view.held = 1;
    for (const dull of [0, .5]) { const g = new Game(), n = {}, m = {}; g.reset(); g.auto = true; let i = 0; const drive = g.drive.bind(g); g.drive = (b, dt) => { drive(b, dt); if (b.i === 0 && dull && Math.sin(g.t * 1.7) > 1 - dull) b.steer = Math.sin(g.t * 5); };
      for (; i < 120 * 200 && !g.over; i++) { g.step(1 / 120); const q = g.bikes[0]; for (const k of [300, 500, 767, 900, 1000]) if (q.v >= k && !m[k]) m[k] = +g.t.toFixed(1); g.events.splice(0).forEach(e => e.b && (n[e.kind + e.b.i] = (n[e.kind + e.b.i] || 0) + 1)); }
      out.push({ dull, time: +g.t.toFixed(1), winner: g.winner, reached: m, ...n, gapFt: Math.round((g.bikes[0].s - g.bikes[1].s) * 4.9) }); }
    return JSON.stringify(out, null, 1);
  }));
  else if (mode === 'looks') {
    await p.addScriptTag({ path: path.join(__dirname, 'stills.js') }); await p.evaluate(() => { mock.view.held = 1; });
    for (const n of process.env.ONLY ? process.env.ONLY.split(',') : ['anime', 'ice', 'day', 'neon', 'photo']) for (const [k, w, h] of [['pipe', 1600, 900], ['tunnel', 988, 900]]) {
      const png = await p.evaluate(([n, k, w, h]) => still(n, SHOTS[k], w, h), [n, k, w, h]); const q = await b.newPage({ viewport: { width: w, height: h } }); await q.setContent(`<body style="margin:0"><img src="${png}">`); await q.locator('img').screenshot({ path: path.join(dir, `${n}-${k}.jpg`), type: 'jpeg', quality: 88 }); await q.close();
    }
  }
  else if (mode === 'play') { // the first race, a picture every few seconds, driven by the bot
    for (const sec of (process.env.T || '0.5,5,12,20,28,40,52,64').split(',').map(Number)) { await p.evaluate(sec => { const { game: g, view: q } = mock; if (!q.held) { q.held = 1; g.reset(); g.auto = true; g.count = 0; q.camA = null; window.at = 0; } while (window.at < sec) { q.step(1 / 60, { steer: 0, gas: 1 }); window.at += 1 / 60; if (sec - window.at < 1.5 && Math.round(window.at * 60) % 3 === 0) q.draw(g, 1 / 20); } q.draw(g, 1 / 60); }, sec); await p.locator('#c').screenshot({ path: path.join(dir, `play-${sec}.png`) }); }
  }
  else {
    // [name, where, angle, mph, rival ahead by, rival angle, words]
    const S = [['ps1-pipe', 2620, 34, 420, 26, -8], ['ps1-tunnel', 4150, 150, 690, 30, 95], ['ps1-loop', 5480, -30, 640, 34, 12], ['ps1-1000', 11300, 20, 1000, 40, -22], ['ps1-tunnel-1000', 10050, -120, 1000, 40, -70]];
    for (const [n, s, a, v, ds, da] of S.filter(x => !process.env.ONLY || process.env.ONLY.split(',').includes(x[0]))) {
      await p.evaluate(([s, a, v, ds, da]) => { const { game: g, view: q } = mock; q.held = 1; g.reset(); g.auto = false; g.count = 0; g.t = 3; g.bikes[0].put(s, a, v); g.bikes[1].put(s + ds, da, v); for (const [b, k] of [[g.bikes[0], a], [g.bikes[1], da]]) for (let i = b.s / 4 - 130 | 0; i <= b.s / 4; i++) if (i > 0) { const d = i - b.s / 4; b.path[i] = k + (b.i ? -1 : 1) * (1 - Math.cos(d / 26)) * 22; } g.bikes[0].draft = 0; q.msg = null; q.camA = null; q.still = 1; q.flash = 0; q.fov = 62 + 46 * (v / 1000) ** 2; q.sparks = []; q.rings = []; q.draw(g, .016); q.draw(g, .016); q.still = 0; }, [s, a, v, ds, da]);
      await p.locator('#c').screenshot({ path: path.join(dir, n + '.png') });
    }
  }
  await b.close();
})();
