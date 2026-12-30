// The start of an Apex Rush race, as pictures: node film.js <circuit 0-4> <width> <height> <who looks: 0 or 1> <frames a second> <first frame> <end> <every how many> <folder> [skipped at]
// Needs what ../ApexPress/press.js needs. Several can run at once, each on its own part of the film. film.sh makes all of it, with sound.
'use strict';
const fs = require('fs'), path = require('path'), http = require('http'), { execFileSync } = require('child_process'), { chromium } = require('playwright'), { shader } = require('../ApexPress/shaders.js');
const [circuit, w, h, who, fps, first, end, every, out, ...skip] = process.argv.slice(2), press = path.join(__dirname, '../ApexPress'), assets = path.join(__dirname, '../../Assets/Resources'), work = path.join(out, `work${first}`);
const defaults = file => { const o = {}; for (const m of fs.readFileSync(path.join(assets, file + '.shader'), 'utf8').matchAll(/(_\w+)\s*\("[^"]*",\s*(Vector|Float)\)\s*=\s*(\(([^)]*)\)|[-\d.]+)/g)) o[m[1]] = m[2] === 'Float' ? [Number(m[3])] : m[4].split(',').map(Number); return o; };

/** The game's countdown: see DrawCountdown and Pixel.Title. */
function letters(c, count, name, w, h) {
  const k = h / 1080; c.save(); c.scale(k, k); w /= k;
  const title = (text, y, size, face, drop) => { c.font = `${size}px Blocks`; c.textAlign = 'center'; c.textBaseline = 'middle'; const dot = size / 8, put = (x, dy, color) => { c.fillStyle = color; c.fillText(text, w / 2 + x, y + dy); }; for (let x = -1; x <= 1; x++) for (let dy = -1; dy <= 2; dy++) put(x * dot, dy * dot, '#0b0a24'); put(0, dot, drop); put(0, 0, face); };
  c.fillStyle = 'rgba(11,10,36,.3)'; c.fillRect(0, 0, w, 1080); const beat = count - Math.floor(count); title(String(Math.max(1, Math.ceil(count))), 540, 190 + 24 * Math.round(3 * beat * beat), '#ffd84a', '#e8542f'); title(name, 305, 64, '#fff', '#2b3fb8');
  c.restore();
}

/** One picture, and forgets what only that one needed. */
function take(i) {
  const shot = scene.shots[i], f = film.frames[i], g = press.g; press.shoot(scene, shot, bytes, shaders[shot.keywords.join()], {});
  const c = document.createElement('canvas'), W = c.width = shot.screenWidth, H = c.height = shot.screenHeight, d = c.getContext('2d'); d.drawImage(press.canvas, 0, 0); hud(d, shot, H / 1080);
  if (f.count > 0) letters(d, f.count, film.title, W, H);
  // Every picture names its own steps of the light, and in a long film the names of two would come out the same.
  for (const k in press.targets) { g.deleteTexture(press.targets[k].tex); g.deleteFramebuffer(press.targets[k].fb); } press.targets = {};
  const later = new Set(); for (const s of scene.shots.slice(i + 1, i + 2)) for (const t of s.things) later.add(t.mesh);
  for (const k in press.uploaded) if (!later.has(k)) { const m = press.uploaded[k]; g.deleteBuffer(m.buffer); g.deleteBuffer(m.ib); for (const v in m.vaos) g.deleteVertexArray(m.vaos[v]); delete press.uploaded[k]; }
  for (const m of shot.materials) m.own = null;
  return c.toDataURL('image/jpeg', 0.96);
}

(async () => {
  fs.mkdirSync(work, { recursive: true });
  console.log(execFileSync('dotnet', [path.join(__dirname, 'bin/Release/net8.0/ApexIntro.dll'), circuit, work, w, h, who, fps, first, end, every, ...skip], { maxBuffer: 1e8 }).toString().trim());
  const scene = JSON.parse(fs.readFileSync(path.join(work, 'scene.json'))), names = new Set(['ArenaPost']); for (const s of scene.shots) for (const m of s.materials) names.add(m.shader);
  const shaders = {}; for (const s of scene.shots) { const k = s.keywords.join(); if (!shaders[k]) { shaders[k] = {}; for (const n of names) shaders[k][n] = { passes: shader(n, s.keywords), defaults: defaults(n) }; } } // with the intro's keyword and without
  const server = http.createServer((q, r) => { if (q.url === '/') { r.writeHead(200, { 'content-type': 'text/html' }); return r.end('<canvas id=c></canvas>'); } const f = q.url === '/blocks' ? path.join(assets, 'Fonts/PressStart2P-Regular.ttf') : path.join(work, path.basename(q.url)); fs.createReadStream(f).on('error', () => { r.writeHead(404); r.end(); }).pipe(r); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.setDefaultTimeout(900000);
  page.on('console', m => /GPU stall/.test(m.text()) || console.log(m.text())); page.on('pageerror', e => console.log('PAGE', e.message));
  await page.goto(`http://127.0.0.1:${server.address().port}/`);
  await page.addScriptTag({ content: [fs.readFileSync(path.join(press, 'page.js'), 'utf8'), letters, take].join('\n') });
  await page.evaluate(async shaders => {
    const get = async n => new Uint8Array(await (await fetch('/' + n)).arrayBuffer()), json = async n => JSON.parse(new TextDecoder().decode(await get(n)));
    window.scene = await json('scene.json'); window.film = await json('film.json'); window.bytes = await get('meshes.bin'); window.shaders = shaders;
    window.press = new Press(document.getElementById('c')); for (const t of scene.textures) press.image(t, await get(t), Number(t.split('.')[1]), t.endsWith('.point'));
    const f = new FontFace('Blocks', await get('blocks')); await f.load(); document.fonts.add(f);
  }, shaders);
  const t0 = Date.now();
  for (let i = 0; i < scene.shots.length; i++) fs.writeFileSync(path.join(out, scene.shots[i].name + '.jpg'), Buffer.from((await page.evaluate(i => take(i), i)).split(',')[1], 'base64'));
  console.log(`${scene.shots.length} pictures, ${((Date.now() - t0) / 1000 / scene.shots.length).toFixed(2)} s each`);
  await browser.close(); server.close(); fs.rmSync(work, { recursive: true });
})().catch(e => { console.error(e); process.exit(1); });
