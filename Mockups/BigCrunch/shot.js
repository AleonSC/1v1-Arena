// node shot.js pictures   takes the pictures again
const { chromium } = require('playwright'), path = require('path'), url = 'file://' + path.join(__dirname, 'index.html');
(async () => {
  const mode = process.argv[2] || 'pictures', only = process.env.ONLY && process.env.ONLY.split(','), b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const p = await b.newPage({ viewport: { width: +process.env.W || 1440, height: +process.env.H || 810 } }), bad = [];
  p.on('pageerror', e => bad.push(e.message)); p.on('console', m => { if (m.type() === 'error' && !/ERR_|Failed to load/.test(m.text())) bad.push(m.text().slice(0, 1500)); });
  await p.addInitScript(() => { window.SHOT = 1; }); await p.goto(url); await p.waitForFunction(() => window.mock);
  if (mode === 'pictures') for (const id of (only || ['deep', 'gilded', 'gumball', 'comic'])) for (const k of (process.env.KIND || 'fight,gods').split(',')) {
    await p.evaluate(([id, k]) => mock.still(id, k), [id, k]); await p.waitForTimeout(300);
    await p.screenshot({ path: path.join(__dirname, process.env.OUT || 'pictures', `${id}-${k}.jpg`), quality: 90, type: 'jpeg' });
  }
  await b.close(); if (bad.length) { console.log([...new Set(bad)].join('\n')); process.exit(1); }
})();
