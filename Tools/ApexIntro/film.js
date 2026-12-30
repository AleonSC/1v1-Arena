// The mocked-up start of an Apex Rush race, as pictures: node film.js <circuit 0-4> <width> <height> <frames a second> <first frame> <end> <every how many> <folder>
// Needs what ../ApexPress/press.js needs. Several can run at once, each on its own part of the film. film.sh makes all of it, with sound.
'use strict';
const fs = require('fs'), path = require('path'), http = require('http'), { execFileSync } = require('child_process'), { chromium } = require('playwright');
const [circuit, w, h, fps, first, end, every, out] = process.argv.slice(2), press = path.join(__dirname, '../ApexPress'), assets = path.join(__dirname, '../../Assets/Resources'), work = path.join(out, `work${first}`);
fs.mkdirSync(work, { recursive: true });
// The game's shaders, with haze that comes with the world, and one more for the portals.
const mine = path.join(work, 'shaders'); fs.mkdirSync(mine, { recursive: true });
for (const f of fs.readdirSync(assets)) if (/^(Apex|ArenaPost).*\.(shader|cginc)$/.test(f)) { let t = fs.readFileSync(path.join(assets, f), 'utf8'); if (f === 'ApexArt.cginc') t = t.replace('float _ApexTime; ', 'float _IntroAir; float _ApexTime; ').replace('d /= max(far, 0.001);', 'd /= max(far, 0.001); far *= _IntroAir;'); fs.writeFileSync(path.join(mine, f), t); }
fs.copyFileSync(path.join(__dirname, 'IntroPortal.shader'), path.join(mine, 'IntroPortal.shader'));
process.env.APEX_SHADERS = mine; const { shader } = require('../ApexPress/shaders.js');
const defaults = file => { const o = {}; for (const m of fs.readFileSync(path.join(mine, file + '.shader'), 'utf8').matchAll(/(_\w+)\s*\("[^"]*",\s*(Vector|Float)\)\s*=\s*(\(([^)]*)\)|[-\d.]+)/g)) o[m[1]] = m[2] === 'Float' ? [Number(m[3])] : m[4].split(',').map(Number); return o; };

(async () => {
  console.log(execFileSync('dotnet', [path.join(__dirname, 'bin/Release/net8.0/ApexIntro.dll'), circuit, work, w, h, fps, first, end, every], { maxBuffer: 1e8 }).toString().trim());
  if (fs.existsSync(path.join(work, 'heard.json'))) fs.copyFileSync(path.join(work, 'heard.json'), path.join(out, 'heard.json'));
  const scene = JSON.parse(fs.readFileSync(path.join(work, 'scene.json'))), names = new Set(['ArenaPost']); for (const s of scene.shots) for (const m of s.materials) names.add(m.shader);
  const shaders = {}; for (const n of names) shaders[n] = { passes: shader(n, scene.keywords), defaults: defaults(n) };
  const server = http.createServer((q, r) => { if (q.url === '/') { r.writeHead(200, { 'content-type': 'text/html' }); return r.end('<canvas id=c></canvas>'); } const f = q.url === '/blocks' ? path.join(assets, 'Fonts/PressStart2P-Regular.ttf') : path.join(work, path.basename(q.url)); fs.createReadStream(f).on('error', () => { r.writeHead(404); r.end(); }).pipe(r); }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.setDefaultTimeout(900000);
  page.on('console', m => /GPU stall/.test(m.text()) || console.log(m.text())); page.on('pageerror', e => console.log('PAGE', e.message));
  await page.goto(`http://127.0.0.1:${server.address().port}/`);
  await page.addScriptTag({ content: fs.readFileSync(path.join(press, 'page.js'), 'utf8') + '\n' + fs.readFileSync(path.join(__dirname, 'emerge.js'), 'utf8').replace("'use strict';", '') + '\nwindow.Emerge = Emerge; window.letters = letters; window.hud = hud;' });
  await page.evaluate(async shaders => {
    const get = async n => new Uint8Array(await (await fetch('/' + n)).arrayBuffer()), json = async n => JSON.parse(new TextDecoder().decode(await get(n)));
    window.scene = await json('scene.json'); window.film = await json('film.json'); window.bytes = await get('meshes.bin'); window.shaders = shaders;
    window.press = new Emerge(document.getElementById('c'), film); for (const t of scene.textures) press.image(t, await get(t), Number(t.split('.')[1]), t.endsWith('.point'));
    const f = new FontFace('Blocks', await get('blocks')); await f.load(); document.fonts.add(f);
  }, shaders);
  const t0 = Date.now();
  for (let i = 0; i < scene.shots.length; i++) {
    const url = await page.evaluate(i => {
      const shot = scene.shots[i], f = film.frames[i]; press.take(scene, i, bytes, shaders);
      const c = document.createElement('canvas'), W = c.width = shot.screenWidth, H = c.height = shot.screenHeight, d = c.getContext('2d'); d.drawImage(press.canvas, 0, 0);
      if (f.hud > 0) { const o = document.createElement('canvas'); o.width = W; o.height = H; hud(o.getContext('2d'), shot, H / 1080); d.globalAlpha = f.hud; d.drawImage(o, 0, 0); d.globalAlpha = 1; }
      letters(d, f, W, H); return c.toDataURL('image/jpeg', 0.96);
    }, i);
    fs.writeFileSync(path.join(out, scene.shots[i].name + '.jpg'), Buffer.from(url.split(',')[1], 'base64'));
  }
  console.log(`${scene.shots.length} pictures, ${((Date.now() - t0) / 1000 / scene.shots.length).toFixed(2)} s each`);
  await browser.close(); server.close(); fs.rmSync(work, { recursive: true });
})().catch(e => { console.error(e); process.exit(1); });
