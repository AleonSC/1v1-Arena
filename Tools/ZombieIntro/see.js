// Turns what Program.cs wrote into pictures: node see.js <folder of things> <pictures> <width> <height> <a.frame> [b.frame...]
'use strict';
const fs = require('fs'), path = require('path'), { chromium } = require('playwright'), [things, out, w, h, ...frames] = process.argv.slice(2), fonts = path.join(__dirname, '../../Assets/Resources/Fonts');
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.on('console', m => m.text().includes('ReadPixels') || console.log(m.text()));
  const known = { 'zombie.ttf': path.join(fonts, 'Anton-Regular.ttf'), 'survival.ttf': path.join(fonts, 'SairaStencilOne-Regular.ttf'), 'shaders.js': path.join(__dirname, 'shaders.js'), 'page.js': path.join(__dirname, 'page.js') };
  await page.route('**/*', r => { const name = new URL(r.request().url()).pathname.slice(1); if (name === '') return r.fulfill({ contentType: 'text/html', body: '<!doctype html><body><script src="shaders.js"></script><script src="page.js"></script>' }); const file = known[name] || (name.endsWith('.frame') ? frames.find(f => path.basename(f) === name) : path.join(things, name)); fs.existsSync(file) ? r.fulfill({ body: fs.readFileSync(file), contentType: name.endsWith('.js') ? 'text/javascript' : 'application/octet-stream' }) : r.fulfill({ status: 404 }); });
  await page.goto('http://film.test/'); await page.evaluate(([w, h]) => film.start(w, h), [+w, +h]);
  for (const f of frames) fs.writeFileSync(path.join(out, path.basename(f, '.frame') + '.jpg'), Buffer.from(await page.evaluate(f => film.frame(f), path.basename(f)), 'base64'));
  await browser.close();
})().catch(e => { console.error(String(e)); process.exit(1); });
