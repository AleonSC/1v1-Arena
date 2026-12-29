// Pictures of the looks, for checking: node shot.js <folder> <scene>:<look> ... [w=1280] [h=720] [scale=1]
const path = require('path'), { chromium } = require('playwright');
(async () => {
  const args = process.argv.slice(3), set = Object.fromEntries(args.filter(a => a.includes('=')).map(a => a.split('='))), W = +set.w || 1280, H = +set.h || 720;
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage({ viewport: { width: W, height: H }, deviceScaleFactor: +set.dpr || 1 });
  page.on('console', m => console.log(m.text())); page.on('pageerror', e => console.log('error: ' + e.message));
  await page.goto('file://' + path.join(__dirname, 'index.html') + '?still');
  await page.waitForFunction(() => window.ready || window.broken, null, { timeout: 60000 });
  for (const a of args.filter(a => !a.includes('='))) {
    const [scene, look, t] = a.split(':'), began = Date.now();
    await page.evaluate(([scene, look, t, scale]) => window.still(scene, +look, t, scale), [scene, look, t ? +t : undefined, +set.scale || 1]);
    await page.screenshot({ path: path.join(process.argv[2], `${scene}-${look}${set.tag || ''}.png`) });
    console.log(a, Date.now() - began, 'ms');
  }
  await browser.close();
})();
