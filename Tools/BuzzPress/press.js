// Pictures of Buzz Off without Unity: the game's own race, view, maps, shaders and post effects, and roughly its HUD.
//   node press.js <house|garden|arcade|garage> <width> <height> <who looks: 0 or 1> <moments ...> [--out folder] [--hud] [--quick] [--eye x,y,z --to x,y,z --fov 60]
// Moments: 12.5 (seconds after the start), @240 (put down 240 along the course), @240+7 (the same with 7 seconds on the clock: things that move are elsewhere).
// First once: python models.py (see there). Needs dotnet 8, Playwright with Chromium, glslangValidator and spirv-cross (apt install glslang-tools spirv-cross).
'use strict';
const fs = require('fs'), path = require('path'), http = require('http'), { execFileSync } = require('child_process'), { shader } = require('../ApexPress/shaders.js'), { chromium } = require('playwright');
const args = process.argv.slice(2), flags = {};
for (let i = 0; i < args.length;) if (args[i].startsWith('--')) { const k = args[i].slice(2); if (k === 'hud' || k === 'quick') { flags[k] = true; args.splice(i, 1); } else flags[k] = args.splice(i, 2)[1]; } else i++;
const here = __dirname, folder = path.resolve(flags.out || path.join(here, 'out', args[0])), nums = t => t && t.split(',').map(Number), root = path.join(here, '../../Assets/Resources');
const defaults = file => { const text = fs.readFileSync(path.join(root, file + '.shader'), 'utf8'), o = {}; for (const m of text.matchAll(/(_\w+)\s*\("[^"]*",\s*(Vector|Color|Float)\)\s*=\s*(\(([^)]*)\)|[-\d.]+)/g)) o[m[1]] = m[2] === 'Float' ? [Number(m[3])] : m[4].split(',').map(Number); return o; };
(async () => {
  if (!flags.quick || !fs.existsSync(path.join(here, 'bin/Release/net8.0/BuzzPress.dll'))) execFileSync('dotnet', ['build', '-c', 'Release', '-v', 'q', '--nologo'], { cwd: here, stdio: ['ignore', 'inherit', 'inherit'] });
  console.log(execFileSync('dotnet', [path.join(here, 'bin/Release/net8.0/BuzzPress.dll'), folder, ...args], { maxBuffer: 1e8 }).toString().trim());
  const read = f => JSON.parse(fs.readFileSync(path.join(folder, f))), scene = read('scene.json'), pictures = Object.values(read('pictures.json')), names = new Set(['ArenaPost']);
  for (const s of scene.shots) for (const m of s.materials) names.add(m.shader);
  const shaders = {}; for (const n of names) shaders[n] = { passes: shader(n, []), defaults: defaults(n) };
  const server = http.createServer((q, r) => {
    const [, kind, ...rest] = decodeURIComponent(q.url).split('/'), what = rest.join('/'); if (!kind) { r.writeHead(200, { 'content-type': 'text/html' }); return r.end('<canvas id=c></canvas>'); }
    const f = kind === 'picture' ? pictures[what] : kind === 'model' && what !== 'meshes.bin' ? path.join(here, 'out/models', what) : path.join(folder, what || kind);
    fs.createReadStream(f).on('error', () => { r.writeHead(404); r.end(); }).pipe(r);
  }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.setDefaultTimeout(900000);
  page.on('console', m => console.log(m.text())); page.on('pageerror', e => console.log('PAGE', e.message));
  await page.goto(`http://127.0.0.1:${server.address().port}/`);
  await page.addScriptTag({ content: fs.readFileSync(path.join(here, '../ApexPress/page.js'), 'utf8') + fs.readFileSync(path.join(here, '../SkatePress/page.js'), 'utf8').replace("'use strict';", '').replace('(Fields|Town|Air|Sky)$', '(Light\\d|Air|Shine|Print|Rug)$') + '\nwindow.SkatePress = SkatePress; window.hud = hud;' });
  await page.evaluate(async shaders => {
    window.scene = await (await fetch('/scene.json')).json(); window.shaders = shaders; window.files = {};
    for (const f of new Set(scene.meshes.map(m => m.file))) files[f] = new Uint8Array(await (await fetch('/model/' + f)).arrayBuffer());
    window.press = new SkatePress(document.getElementById('c')); await press.load(scene.pictures);
  }, shaders);
  const how = { without: flags.without, eye: nums(flags.eye), to: nums(flags.to), fov: flags.fov && Number(flags.fov), globals: flags.set && JSON.parse(flags.set) };
  for (let i = 0; i < scene.shots.length; i++) {
    const t0 = Date.now(), [url, much] = await page.evaluate(([i, how, showHud]) => {
      const shot = scene.shots[i], much = press.paint(scene, shot, files, shaders, how), c = document.createElement('canvas'); c.width = shot.width; c.height = shot.height; const d = c.getContext('2d'); d.drawImage(press.canvas, 0, 0); if (showHud) hud(d, shot, shot.height / 1080);
      return [c.toDataURL('image/png'), much];
    }, [i, how, flags.hud]);
    const file = path.join(folder, scene.shots[i].name + (flags.tag || '') + '.png'); fs.writeFileSync(file, Buffer.from(url.split(',')[1], 'base64')); console.log(file, scene.shots[i].about, much + ' triangles', ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  }
  await browser.close(); server.close();
})().catch(e => { console.error(e); process.exit(1); });
