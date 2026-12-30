// What press.js of ApexPress and ScrapPress have in common: runs the program, and draws in a browser what it wrote down.
// Needs dotnet 8, Playwright with Chromium, glslangValidator and spirv-cross (apt install glslang-tools spirv-cross).
'use strict';
const fs = require('fs'), path = require('path'), http = require('http'), { execFileSync } = require('child_process'), { shader } = require('./shaders.js');
const { chromium } = require('playwright');

/** here: the folder of the tool, name: its program, args: what it is started with after the folder, reach: how far there are shadows. */
exports.press = (here, name, args, reach) => {
  const flags = {};
  for (let i = 0; i < args.length;) if (args[i].startsWith('--')) { const k = args[i].slice(2); if (k === 'hud') { flags.hud = true; args.splice(i, 1); } else flags[k] = args.splice(i, 2)[1]; } else i++;
  const [first, ...more] = args, folder = path.resolve(flags.out || path.join(here, 'out', first)), nums = t => t && t.split(',').map(Number);
  const defaults = file => { const text = fs.readFileSync(path.join(here, '../../Assets/Resources', file + '.shader'), 'utf8'), o = {}; for (const m of text.matchAll(/(_\w+)\s*\("[^"]*",\s*(Vector|Float)\)\s*=\s*(\(([^)]*)\)|[-\d.]+)/g)) o[m[1]] = m[2] === 'Float' ? [Number(m[3])] : m[4].split(',').map(Number); return o; };

  return (async () => {
    if (!fs.existsSync(path.join(here, `bin/Release/net8.0/${name}.dll`)) || !flags.quick) execFileSync('dotnet', ['build', '-c', 'Release', '-v', 'q', '--nologo'], { cwd: here, stdio: ['ignore', 'ignore', 'inherit'] });
    console.log(execFileSync('dotnet', [path.join(here, `bin/Release/net8.0/${name}.dll`), first, folder, ...more]).toString().trim());
    const scene = JSON.parse(fs.readFileSync(path.join(folder, 'scene.json'))), names = new Set(['ArenaPost']); for (const s of scene.shots) { for (const m of s.materials) names.add(m.shader); for (const b of s.post) if (b.shader) names.add(b.shader); }
    const shaders = {}; for (const n of names) shaders[n] = { passes: shader(n, scene.keywords), defaults: defaults(n) };
    const server = http.createServer((q, r) => { const f = q.url === '/' ? null : path.join(folder, path.basename(q.url)); if (!f) { r.writeHead(200, { 'content-type': 'text/html' }); return r.end('<canvas id=c></canvas>'); } fs.createReadStream(f).on('error', () => { r.writeHead(404); r.end(); }).pipe(r); }).listen(0, '127.0.0.1');
    await new Promise(r => server.on('listening', r));
    const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.setDefaultTimeout(900000);
    page.on('console', m => console.log(m.text())); page.on('pageerror', e => console.log('PAGE', e.message));
    await page.goto(`http://127.0.0.1:${server.address().port}/`); await page.addScriptTag({ path: path.join(__dirname, 'page.js') });
    await page.evaluate(async shaders => {
      const get = async n => new Uint8Array(await (await fetch('/' + n)).arrayBuffer());
      window.scene = JSON.parse(new TextDecoder().decode(await get('scene.json'))); window.bytes = await get('meshes.bin'); window.shaders = shaders;
      window.press = new Press(document.getElementById('c')); for (const t of scene.textures) press.image(t, await get(t), Number(t.split('.')[1]), t.endsWith('.point'));
      if (scene.font) { const f = new FontFace('Theirs', await get('font.ttf')); await f.load(); document.fonts.add(f); }
      const more = await fetch('/font2.ttf'); if (more.ok) { const f = new FontFace('Second', new Uint8Array(await more.arrayBuffer())); await f.load(); document.fonts.add(f); }
    }, shaders);
    const how = { reach, shade: flags.shade && Number(flags.shade), eye: nums(flags.eye), to: nums(flags.to), fov: flags.fov && Number(flags.fov), globals: flags.set && JSON.parse(flags.set) }, all = await page.evaluate(() => scene.shots.map(s => s.name));
    for (let i = 0; i < all.length; i++) {
      const t0 = Date.now(), url = await page.evaluate(([i, how, showHud]) => {
        const shot = scene.shots[i]; press.shoot(scene, shot, bytes, shaders, how);
        const c = document.createElement('canvas'); c.width = shot.screenWidth; c.height = shot.screenHeight; const d = c.getContext('2d'); d.drawImage(press.canvas, 0, 0); if (showHud) hud(d, shot, shot.screenHeight / 1080);
        return c.toDataURL('image/png');
      }, [i, how, flags.hud]);
      const file = path.join(folder, all[i] + (flags.tag || '') + '.png'); fs.writeFileSync(file, Buffer.from(url.split(',')[1], 'base64')); console.log(file, scene.shots[i].about, ((Date.now() - t0) / 1000).toFixed(1) + ' s');
    }
    await browser.close(); server.close();
  })().catch(e => { console.error(e); process.exit(1); });
};
