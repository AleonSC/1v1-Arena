// node shot.js [look...]: plays each look by itself without sound and takes its pictures.
const { chromium } = require('playwright'), path = require('path');
(async () => {
  const b = await chromium.launch(), only = process.argv.slice(2), dir = process.env.OUT || path.join(__dirname, 'pictures'), S = +process.env.SCALE || 1;
  const p = await b.newPage({ viewport: { width: 1280, height: 720 }, deviceScaleFactor: S }); p.on('pageerror', e => console.log('ERR', e.stack)); p.on('console', m => m.type() === 'error' && console.log('LOG', m.text()));
  await p.goto('file://' + path.join(__dirname, 'index.html')); await p.waitForTimeout(2500);
  const looks = only.length ? only : await p.evaluate(() => Object.keys(LOOKS));
  for (const k of looks) for (const w of ['run', 'jump', 'slide', 'trip', 'aim', 'reload']) {
    const d = await p.evaluate(([k, w, S]) => { const g = still(k, w); const v = document.createElement('canvas'); v.width = 1280 * S; v.height = 720 * S; const c = v.getContext('2d'); c.scale(S, S); g.draw(c, 1280); return v.toDataURL('image/jpeg', .9); }, [k, w, S]);
    require('fs').writeFileSync(path.join(dir, `${k}-${w}.jpg`), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close();
})();
