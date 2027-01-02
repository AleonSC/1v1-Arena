// Turns what Program.cs wrote into pictures: node see.js <folder of things> <pictures> <width> <height> <a.frame> [b.frame...]
'use strict';
const fs = require('fs'), path = require('path'), { chromium } = require('playwright'), { shader } = require('../ApexPress/shaders.js'), [things, out, w, h, ...frames] = process.argv.slice(2);
(async () => {
  const shaders = {}; for (const name of ['FilmSolid', 'FilmAir', 'FilmCard', 'FilmLens', 'FilmTitle']) shaders[name] = shader('ZombieSurvival/' + name, []);
  // Unity's Blit draws a square: here it's one large corner of it, made from nothing.
  shaders.FilmLens[5].vert = '#version 300 es\nout vec2 between0; void main() { vec2 p = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0; between0 = p; gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0); }'; shaders.FilmLens[5].attributes = [];
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.on('console', m => m.text().includes('ReadPixels') || console.log(m.text()));
  await page.route('**/*', r => { const name = new URL(r.request().url()).pathname.slice(1); if (name === '') return r.fulfill({ contentType: 'text/html', body: '<!doctype html><body><script src="page.js"></script>' }); const file = name === 'page.js' ? path.join(__dirname, name) : name.endsWith('.frame') ? frames.find(f => path.basename(f) === name) : path.join(things, name); fs.existsSync(file) ? r.fulfill({ body: fs.readFileSync(file), contentType: name.endsWith('.js') ? 'text/javascript' : 'application/octet-stream' }) : r.fulfill({ status: 404 }); });
  await page.goto('http://film.test/'); await page.evaluate(([w, h, s]) => film.start(w, h, s), [+w, +h, shaders]);
  for (const f of frames) fs.writeFileSync(path.join(out, path.basename(f, '.frame') + '.jpg'), Buffer.from(await page.evaluate(f => film.frame(f), path.basename(f)), 'base64'));
  await browser.close();
})().catch(e => { console.error(String(e)); process.exit(1); });
