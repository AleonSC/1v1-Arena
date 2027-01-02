// Draws the hall without Unity. Needs Playwright with its Chromium.
//   node see.mjs preview out.png '{"yaw":20,"tall":10}' [people.json]    what a player sees; see scene() in see.html
//   node see.mjs pictures                                                all the pictures in Resources/SayCheese, after build.py
//   node see.mjs moment out.png found [seed] [scale]                     the game's own screen, played by Tools/ConPress. Moments: start focus found wrong called
//   node see.mjs film out.mp4 '{"yaw":20,"tall":10}' [seed] [seconds]     the crowd as it moves. Needs ffmpeg
import { execFileSync } from 'child_process'; import os from 'os'; import { createRequire } from 'module'; import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
const { chromium } = createRequire(import.meta.url)('playwright');
const here = path.dirname(fileURLToPath(import.meta.url)), res = path.join(here, '../../Assets/Resources/SayCheese');
export async function open() {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage();
  page.on('pageerror', e => { console.error(e); process.exit(1); });
  await page.route('http://con/**', r => { const n = path.basename(new URL(r.request().url()).pathname), f = n === 'Outfit.ttf' ? path.join(res, '../Fonts/Outfit-SemiBold.ttf') : n ? path.join(res, n) : path.join(here, 'see.html'); r.fulfill({ body: fs.readFileSync(f), contentType: n ? 'application/octet-stream' : 'text/html' }); });
  await page.goto('http://con/'); await page.waitForFunction('window.ready', null, { timeout: 60000 });
  return { browser, page };
}
export const save = (file, url) => fs.writeFileSync(file, Buffer.from(url.split(',')[1], 'base64'));
const [what, out, more, folk] = process.argv.slice(2);
if (what === 'preview') {
  const { browser, page } = await open(), all = [].concat(JSON.parse(more || '{}')), people = folk ? JSON.parse(fs.readFileSync(folk)) : undefined;
  for (const [i, o] of all.entries()) save(all.length > 1 ? out.replace('.', i + '.') : out, await page.evaluate(o => scene(o), { people, ...o }));
  console.log(JSON.stringify(await page.evaluate(() => info()))); await browser.close();
}
if (what === 'film') {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'con-')), file = path.join(dir, 'film.json'), at = Math.max(1, Math.min(3, os.cpus().length - 1));
  process.stdout.write(execFileSync('dotnet', ['run', '--project', path.join(here, '../../Tools/ConPress'), '-v', 'q', '--', 'film', process.argv[6] || '4', folk || '3', file]));
  const all = JSON.parse(fs.readFileSync(file)); // so many browsers at a time
  await Promise.all([...Array(at).keys()].map(async k => {
    const { browser, page } = await open();
    for (let i = k; i < all.length; i += at) save(path.join(dir, String(i).padStart(4, '0') + '.png'), await page.evaluate(o => scene(o), { w: 1280, h: 720, ...JSON.parse(more || '{}'), people: all[i], time: i / 15 }));
    await browser.close();
  }));
  execFileSync('ffmpeg', ['-y', '-v', 'error', '-framerate', '15', '-i', path.join(dir, '%04d.png'), '-pix_fmt', 'yuv420p', '-crf', '20', '-movflags', '+faststart', out]); fs.rmSync(dir, { recursive: true });
}
if (what === 'pictures') {
  const { browser, page } = await open();
  save(path.join(res, 'Icons.png'), await page.evaluate(() => icons())); save(path.join(res, 'Phone.png'), await page.evaluate(() => phone())); save(path.join(res, 'Parts.png'), await page.evaluate(() => parts()));
  for (const i of [0, 1, 2]) save(path.join(res, `Menu${i}.png`), await page.evaluate(i => menu(i), i));
  await browser.close();
}
if (what === 'moment') {
  const { browser, page } = await open(), dir = fs.mkdtempSync(path.join(os.tmpdir(), 'con-')), widths = path.join(dir, 'widths.json'), file = path.join(dir, 'moment.json'), root = path.join(here, '../..');
  fs.writeFileSync(widths, JSON.stringify(await page.evaluate(async () => { const f = new FontFace('note', 'url(Outfit.ttf)'); await f.load(); document.fonts.add(f); const x = document.createElement('canvas').getContext('2d'); x.font = '100px note'; return Object.fromEntries([...Array(95)].map((_, i) => { const c = String.fromCharCode(32 + i); return [c, x.measureText(c).width / 100]; })); })));
  for (const m of (more || 'found').split(',')) {
    process.stdout.write(execFileSync('dotnet', ['run', '--project', path.join(root, 'Tools/ConPress'), '-v', 'q', '--', widths, m, folk || '3', file]));
    save(more && more.includes(',') ? out.replace('.', '-' + m + '.') : out, await page.evaluate(([m, s]) => moment(m, s), [JSON.parse(fs.readFileSync(file)), +(process.argv[6] || 1)]));
  }
  await browser.close();
}
