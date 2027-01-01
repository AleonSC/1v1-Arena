// node shot.js [folder] [part of a name]: takes the pictures of the playable mockup, then plays it with a real key. Needs playwright and its chromium.
const { chromium } = require('playwright'), path = require('path'), out = process.argv[2] || path.join(__dirname, 'pictures'), only = process.argv[3] || '';
const S = (rival, f) => `(() => { let still = ${rival}; PLAY.begin(7, { think: () => still }); const g = PLAY.g, me = g.p[0], r = g.p[1]; PLAY.aim(0, 0); ${f} })()`;
const SCENES = {
  'play-after-you': S(true, `me.pins = 3; r.pins = 2; r.head = 1; g.after = 0; g.at = 4; PLAY.run(.8);`),
  'play-lock': S(true, `me.pins = 2; r.head = 1; g.after = 0; g.at = 3; me.head = 1; me.pin = .55; g.wait = 9; PLAY.hold(true); PLAY.run(.3);`),
  'play-after-them': S(false, `me.pins = 2; r.pins = 3; g.after = 1; g.at = 16; PLAY.run(.3);`),
  'play-grab': S(true, `r.head = 1; me.head = 1; g.after = 0; g.at = 1; PLAY.hold(true); for (let i = 0; i < 90 && !PLAY.end; i++) PLAY.step(1 / 60); PLAY.run(.56);`),
  'play-caught': S(true, `me.pins = 3; r.pins = 4; r.head = 1; me.head = 1; g.after = 1; g.at = 19; PLAY.hold(true); for (let i = 0; i < 90 && !PLAY.end; i++) PLAY.step(1 / 60); PLAY.run(2.8);`),
  'play-title': `PLAY.title(); PLAY.run(.2)`,
};
(async () => {
  const b = await chromium.launch({ args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), open = async (q, vp) => { const p = await b.newPage({ viewport: vp }); p.on('pageerror', e => { bad++; console.log('ERR', e.message, (e.stack || '').split('\n')[1]); }); p.on('console', m => { if (m.type() === 'error') { bad++; console.log(m.text().slice(0, 900)); } }); await p.goto('file://' + path.join(__dirname, 'index.html') + q); await p.waitForFunction(() => window.PLAY, null, { timeout: 60000 }); await p.evaluate(() => document.fonts.ready); return p; }; let bad = 0;
  const p = await open('?still', { width: 1920, height: 1080 }); await p.addStyleTag({ content: '*{transition:none!important}' });
  for (const [n, f] of Object.entries(SCENES)) { if (!n.includes(only)) continue; await p.evaluate(f); await p.screenshot({ path: path.join(out, n + '.jpg'), quality: 88, type: 'jpeg' }); console.log(n); } await p.close();
  if (!only || only === 'real') { // somebody who listens, with a real space bar
    const q = await open('', { width: 640, height: 360 }); await q.click('#go'); let down = false, rounds = 0, t = Date.now(); const log = [];
    while (Date.now() - t < 75000 && rounds < 3) {
      const s = await q.evaluate(() => { const g = PLAY.g; return { mode: PLAY.mode, over: g.over, at: g.at, after: g.after, rival: g.p[1].head, t: g.t, pins: g.p.map(x => x.pins) }; });
      if (s.mode === 'card') { log.push(`${s.over.winner ? 'lost' : 'won'} by ${s.over.how} after ${s.t.toFixed(0)} s, pins ${s.pins}`); rounds++; if (down) await q.keyboard.up('Space'); down = false; await q.waitForTimeout(600); await q.keyboard.press('Space'); await q.waitForTimeout(300); continue; }
      const want = !s.over && (s.after !== 0 || down && s.at > 4); if (want !== down) { await q.keyboard[want ? 'down' : 'up']('Space'); down = want; } await q.waitForTimeout(60);
    } console.log(log.join('\n')); if (rounds < 2) { bad++; console.log('only', rounds, 'rounds'); }
  }
  await b.close(); process.exitCode = bad ? 1 : 0;
})();
