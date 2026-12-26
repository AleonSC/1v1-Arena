// node shot.js out.png 900 1100 '{"cut":0.5,"form":1}': a picture of the page's canvas, for checking. For several, give the four again and again.
const { chromium } = require('playwright'), path = require('path');
(async () => {
  const args = process.argv.slice(2), b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const jobs = []; for (let i = 0; i < args.length; i += 4) jobs.push(args.slice(i, i + 4));
  const p = await b.newPage({ deviceScaleFactor: 1 }); p.on('console', m => console.log(m.text())); p.on('pageerror', e => console.log('ERROR', e.message));
  await p.goto('file://' + path.join(__dirname, 'index.html') + '#still'); await p.waitForFunction('window.READY', null, { timeout: 60000 });
  for (const [out, w, h, st] of jobs) {
    const url = await p.evaluate(([w, h, st]) => { const c = document.querySelector('canvas'); c.width = w; c.height = h; View.draw({ front: 'Kiln', form: 0, cut: 0, yaw: 0, pitch: 0, zoom: 1, time: 3, aura: .75, ...st }); return c.toDataURL('image/png'); }, [+w, +h, JSON.parse(st || '{}')]);
    require('fs').writeFileSync(out, Buffer.from(url.split(',')[1], 'base64'));
  }
  await b.close();
})();
