// Draws Assets/Resources/HardShoulder/Icon-*.png, what the hotbar and the health of Hard Shoulder show, white on nothing.
//   node Art/HardShoulder/icons.js     Needs Chromium with Playwright. The shapes are those of Art/HardShoulder/source/hud.html.
'use strict';
const fs = require('fs'), path = require('path'), root = path.join(__dirname, '../..');
const html = fs.readFileSync(path.join(root, 'Art/HardShoulder/source/hud.html'), 'utf8'), I = {};
for (const m of html.matchAll(/^(pistol|quiet|shotgun|bat|aid|knife|gas|charge):'(.*)'/mg)) I[m[1]] = [100, 48, m[2]];
I.body = [76, 108, '<circle cx="38" cy="14" r="12"/><path d="M18 32q20-9 40 0l-5 38H23z"/><circle cx="8" cy="60" r="8"/><circle cx="68" cy="60" r="8"/><path d="M14 90h18v13H14zM44 90h18v13H44z"/>'];
(async () => {
  const b = await require('playwright').chromium.launch(), p = await b.newPage();
  for (const [name, [w, h, d]] of Object.entries(I)) {
    await p.setViewportSize({ width: w * 2, height: h * 2 });
    await p.setContent(`<style>*{margin:0}svg{display:block}</style><svg width="${w * 2}" height="${h * 2}" viewBox="0 0 ${w} ${h}" fill="#fff">${d}</svg>`);
    await p.screenshot({ path: path.join(root, `Assets/Resources/HardShoulder/Icon-${name}.png`), omitBackground: true });
  }
  await b.close(); console.log(Object.keys(I).length, 'icons');
})();
