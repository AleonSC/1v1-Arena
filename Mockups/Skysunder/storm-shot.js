// node storm-shot.js out.png 1280 760 '{"cut":0,"time":3.1}': as shot.js, for storm.html. For several, give the four again and again.
const { chromium } = require('playwright'), path = require('path');
(async () => {
  const args = process.argv.slice(2), b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const p = await b.newPage({ deviceScaleFactor: 1 }); p.on('console', m => console.log(m.text())); p.on('pageerror', e => console.log('ERROR', e.message));
  await p.goto('file://' + path.join(__dirname, 'storm.html') + '#still'); await p.waitForFunction('window.READY', null, { timeout: 60000 });
  for (let i = 0; i < args.length; i += 4) {
    const url = await p.evaluate(([w, h, st]) => { const c = document.querySelector('canvas'); c.width = w; c.height = h; Storm.draw({ move: 'beam', front: 'Kiln', cut: 0, yaw: 0, pitch: 0, time: 3.1, ...st }); return c.toDataURL('image/png'); }, [+args[i + 1], +args[i + 2], JSON.parse(args[i + 3] || '{}')]);
    require('fs').writeFileSync(args[i], Buffer.from(url.split(',')[1], 'base64'));
  }
  await b.close();
})();
