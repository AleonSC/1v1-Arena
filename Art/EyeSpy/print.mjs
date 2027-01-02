// Prints without Unity. Needs Playwright with its Chromium.
//   node print.mjs icons                                    Resources/EyeSpy/Icons.png, after build.py
//   node print.mjs menu                                     Resources/EyeSpy/Menu0.png to Menu2.png
//   node print.mjs preview out.png '{"yaw":20,"zoom":1}'    what a player sees; see scene() in print.html
import { createRequire } from 'module'; import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
const { chromium } = createRequire(import.meta.url)('playwright');
const here = path.dirname(fileURLToPath(import.meta.url)), res = path.join(here, '../../Assets/Resources/EyeSpy');
export async function open() {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), page = await browser.newPage();
  page.on('pageerror', e => { console.error(e); process.exit(1); });
  await page.route('http://spy/**', r => { const f = r.request().url().endsWith('World.bytes') ? path.join(res, 'World.bytes') : path.join(here, 'print.html'); r.fulfill({ body: fs.readFileSync(f), contentType: f.endsWith('html') ? 'text/html' : 'application/octet-stream' }); });
  await page.goto('http://spy/'); await page.waitForFunction('window.ready', null, { timeout: 60000 });
  const save = async (file) => fs.writeFileSync(file, Buffer.from((await page.evaluate(() => canvas.toDataURL('image/png'))).split(',')[1], 'base64'));
  return { browser, page, save };
}
const [what, out, more] = process.argv.slice(2);
if (what === 'preview') {
  const { browser, page, save } = await open(), all = [].concat(JSON.parse(more || '{}'));
  for (const [i, o] of all.entries()) { await page.evaluate(o => scene(o), o); await save(all.length > 1 ? out.replace('.', i + '.') : out); }
  await browser.close();
}
if (what === 'icons') { // every thing as it is on the list, 12 to a row
  const { browser, page } = await open();
  const png = await page.evaluate(() => icons(12, 160)); fs.writeFileSync(out || path.join(res, 'Icons.png'), Buffer.from(png.split(',')[1], 'base64'));
  await browser.close();
}
if (what === 'menu') { // the three layers of the picture in the menu
  const { browser, page } = await open();
  for (const i of [0, 1, 2]) fs.writeFileSync(path.join(out || res, `Menu${i}.png`), Buffer.from((await page.evaluate(i => menu(i), i)).split(',')[1], 'base64'));
  await browser.close();
}
