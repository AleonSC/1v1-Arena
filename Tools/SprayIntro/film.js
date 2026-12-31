// Pictures of Spray Rush's intro: node film.js <width> <height> <frames a second> <first frame> <end> <folder>, or node film.js <width> <height> <frames a second> at <seconds,seconds...> <folder>
// Needs what ../ApexPress/press.js needs. Several can run at once, each on its own part of the film. film.sh makes all of it, with sound.
'use strict';
const fs = require('fs'), path = require('path'), http = require('http'), { execFileSync } = require('child_process'), { chromium } = require('playwright'), { shader } = require('../ApexPress/shaders.js');
const [w, h, fps, first, end, out] = process.argv.slice(2), work = path.join(out, `work${first}${first === 'at' ? process.pid : ''}`);

/** One picture. Then forgets what no later one needs: every picture has its own bodies and mist, and every sprayed block a new light. */
function take(i, later) {
  const g = press.g, shot = scene.shots[i]; press.shoot(scene, shot, bytes, shaders, { reach: 60 });
  const c = document.createElement('canvas'); c.width = shot.screenWidth; c.height = shot.screenHeight; c.getContext('2d').drawImage(press.canvas, 0, 0);
  for (const k in press.targets) { g.deleteTexture(press.targets[k].tex); g.deleteFramebuffer(press.targets[k].fb); } press.targets = {};
  const next = new Set((scene.shots[i + 1] || { things: [] }).things.map(t => t.mesh));
  for (const k in press.uploaded) if (!next.has(k)) { const m = press.uploaded[k]; g.deleteBuffer(m.buffer); g.deleteBuffer(m.ib); for (const v in m.vaos) g.deleteVertexArray(m.vaos[v]); delete press.uploaded[k]; }
  for (const m of shot.materials) m.own = null;
  return c.toDataURL('image/jpeg', 0.97);
}
/** The pictures (paint, light) that a shot needs, and none that it doesn't. */
async function ready(i) {
  const shot = scene.shots[i], need = new Set(Object.values(shot.images)); for (const m of shot.materials) for (const k in m.images) need.add(m.images[k]); for (const t of shot.things) for (const k in t.pictures || {}) need.add(t.pictures[k]);
  for (const k in press.pictures) if (/^texture/.test(k) && !need.has(k)) { press.g.deleteTexture(press.pictures[k]); delete press.pictures[k]; if (press.raw) delete press.raw[k]; }
  for (const t of need) if (/^texture/.test(t) && !press.pictures[t]) press.image(t, new Uint8Array(await (await fetch('/' + t)).arrayBuffer()), Number(t.split('.')[1]), t.endsWith('.point'));
}

(async () => {
  fs.mkdirSync(work, { recursive: true });
  execFileSync('dotnet', [path.join(__dirname, 'bin/Release/net8.0/SprayIntro.dll'), work, w, h, fps, first, ...end.split(',')], { stdio: 'inherit' });
  const scene = JSON.parse(fs.readFileSync(path.join(work, 'scene.json'))), names = new Set(['ArenaPost']); for (const s of scene.shots) for (const m of s.materials) names.add(m.shader);
  const shaders = {}; for (const n of names) shaders[n] = { passes: shader(n, scene.keywords), defaults: {} };
  const server = http.createServer((q, r) => { if (q.url === '/') { r.writeHead(200, { 'content-type': 'text/html' }); return r.end('<canvas id=c></canvas>'); } fs.createReadStream(path.join(work, path.basename(q.url))).on('error', () => { r.writeHead(404); r.end(); }).pipe(r); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.setDefaultTimeout(900000);
  page.on('console', m => /GPU stall|nothing says/.test(m.text()) || console.log(m.text())); page.on('pageerror', e => console.log('PAGE', e.message));
  await page.goto(`http://127.0.0.1:${server.address().port}/`);
  await page.addScriptTag({ content: [fs.readFileSync(path.join(__dirname, '../ApexPress/page.js'), 'utf8'), take, ready].join('\n') });
  await page.evaluate(async shaders => { const get = async n => new Uint8Array(await (await fetch('/' + n)).arrayBuffer()); window.scene = JSON.parse(new TextDecoder().decode(await get('scene.json'))); window.bytes = await get('meshes.bin'); window.shaders = shaders; window.press = new Press(document.getElementById('c')); }, shaders);
  const t0 = Date.now();
  for (let i = 0; i < scene.shots.length; i++) fs.writeFileSync(path.join(out, scene.shots[i].name + '.jpg'), Buffer.from((await page.evaluate(async i => { await ready(i); return take(i); }, i)).split(',')[1], 'base64'));
  console.log(`${scene.shots.length} pictures, ${((Date.now() - t0) / 1000 / scene.shots.length).toFixed(2)} s each`);
  await browser.close(); server.close(); fs.rmSync(work, { recursive: true });
})().catch(e => { console.error(e); process.exit(1); });
