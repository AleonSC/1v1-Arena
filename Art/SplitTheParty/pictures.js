// Takes from the mock-up of Split the Party what the HUD shows as pictures: the faces for the turn order and the icons on the buttons.
//   node Art/SplitTheParty/pictures.js        needs Playwright with Chromium
'use strict';
const fs = require('fs'), path = require('path'), { chromium } = require('playwright'), ROOT = path.join(__dirname, '../..'), OUT = path.join(ROOT, 'Assets/Resources/SplitTheParty');
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] }), page = await browser.newPage({ viewport: { width: 400, height: 300 } });
  await page.addInitScript(() => { window.hold = true; }); await page.goto('file://' + path.join(ROOT, 'Art/SplitTheParty/source/index.html')); await page.waitForFunction(() => window.mock && mock.view);
  const save = (name, url) => fs.writeFileSync(path.join(OUT, name + '.png'), Buffer.from(url.split(',')[1], 'base64')), jobs = [];
  for (const k of ['fighter', 'rogue', 'wizard', 'cleric', 'ranger']) jobs.push([k, 0], [k, 1]); for (const k of ['goblin', 'skeleton', 'archer', 'mimic', 'cube', 'dragon']) jobs.push([k, 2]);
  for (const [k, side] of jobs) save(`Faces/${k}${side}`, await page.evaluate(async ([k, side]) => { const i = new Image(); i.src = mock.view.portrait(k, side, 192); await i.decode(); const c = document.createElement('canvas'); c.width = 160; c.height = 184; c.getContext('2d').drawImage(i, 12.5, 0, 167, 192, 0, 0, 160, 184); return c.toDataURL('image/png'); }, [k, side]));
  const icons = [...fs.readFileSync(path.join(ROOT, 'Art/SplitTheParty/source/icons.js'), 'utf8').matchAll(/^(\w+):'/gm)].map(m => m[1]).filter(k => k !== 'coin' && k !== 'end');
  for (const k of icons) save('Icons/' + k, await page.evaluate(async k => { const i = new Image(); i.src = 'data:image/svg+xml,' + encodeURIComponent(Icon(k).replace('<svg', '<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" fill="#fff"')); await i.decode(); const c = document.createElement('canvas'); c.width = c.height = 128; c.getContext('2d').drawImage(i, 0, 0, 128, 128); return c.toDataURL('image/png'); }, k));
  await browser.close(); console.log(jobs.length, 'faces,', icons.length, 'icons');
})();
