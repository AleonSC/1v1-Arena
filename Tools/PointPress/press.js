// Draws pictures of Pointed Out as it looks in the game, without Unity: its own rules, view, HUD and shader, played by two bots.
//   node Tools/PointPress/press.js <folder> <width> <height> <whose screen: seeker or hider> <seed> <skill> <moments...> [--bare]
// A moment is a time in seconds, or the name of something that happens ("Miss", "Stab+0.4", "Ticket:3" the third time, "Over+2").
// --bare leaves the HUD out. With PAD=1 in front the hints are the gamepad's, with ZOOM=1 the seeker looks closely. With MIDDLE=1 the pointer stays in the middle.
//   node Tools/PointPress/press.js <folder> sounds       writes the sounds down instead, as .wav files.
// PLACE, CLICK and WEAR put up a scene instead of what the bots do: see Press.cs.
// Needs dotnet 8, Playwright with Chromium, glslangValidator and spirv-cross (apt install glslang-tools spirv-cross).
'use strict';
const fs = require('fs'), path = require('path'), http = require('http'), { execFileSync } = require('child_process'), { shader } = require('../ApexPress/shaders.js');
(async () => {
  const args = process.argv.slice(2).filter(a => !a.startsWith('--')), bare = process.argv.includes('--bare'), quick = process.argv.includes('--quick'), folder = path.join(__dirname, 'out', args[0]);
  if (!quick) execFileSync('dotnet', ['build', '-c', 'Release', '-v', 'q', '--nologo'], { cwd: __dirname, stdio: ['ignore', 'ignore', 'inherit'] });
  console.log(execFileSync('dotnet', [path.join(__dirname, 'bin/Release/net8.0/PointPress.dll'), args[0], folder, ...args.slice(1)], { cwd: path.join(__dirname, '../..') }).toString().trim());
  if (args[1] === 'sounds') return;
  const ink = 'PointedOut/PointInk', shaders = { [ink]: { passes: shader(ink, []) } }, server = http.createServer((q, r) => {
    if (q.url === '/') { r.writeHead(200, { 'content-type': 'text/html' }); return r.end('<canvas id=c></canvas>'); }
    fs.createReadStream(path.join(folder, path.basename(q.url))).on('error', () => { r.writeHead(404); r.end(); }).pipe(r);
  }).listen(0, '127.0.0.1');
  await new Promise(r => server.on('listening', r));
  const browser = await require('playwright').chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage(); page.setDefaultTimeout(600000);
  page.on('console', m => /GPU stall/.test(m.text()) || console.log(m.text())); page.on('pageerror', e => console.log('PAGE', e.message));
  await page.goto(`http://127.0.0.1:${server.address().port}/`);
  for (const f of ['../ApexPress/page.js', 'page.js']) await page.addScriptTag({ path: path.join(__dirname, f) });
  const all = await page.evaluate(async shaders => {
    const get = async n => new Uint8Array(await (await fetch('/' + n)).arrayBuffer());
    window.scene = JSON.parse(new TextDecoder().decode(await get('scene.json'))); window.bytes = await get('meshes.bin'); window.shaders = shaders; window.press = new PointPress(document.getElementById('c'));
    for (const t of scene.textures) press.still(t, await get(t));
    const f = new FontFace('Theirs', await get('font.ttf')); await f.load(); document.fonts.add(f);
    return scene.shots.map(s => [s.name, s.about]);
  }, shaders);
  for (let i = 0; i < all.length; i++) {
    const url = await page.evaluate(([i, bare]) => {
      const shot = scene.shots[i]; press.run(scene, shot, bytes, shaders);
      const c = document.createElement('canvas'); c.width = shot.width; c.height = shot.height; const d = c.getContext('2d'); d.imageSmoothingEnabled = false; d.drawImage(press.canvas, 0, 0); if (!bare) hud(d, shot, shot.height / 1080);
      return c.toDataURL('image/png');
    }, [i, bare]);
    const file = path.join(folder, all[i][0] + '.png'); fs.writeFileSync(file, Buffer.from(url.split(',')[1], 'base64')); console.log(file, all[i][1]);
  }
  await browser.close(); server.close();
})().catch(e => { console.error(e); process.exit(1); });
