// node shot.js /tmp/floormodel [look ...]   puts the words on top and saves into pictures/
const { chromium } = require('playwright'), path = require('path');
const [work, ...some] = process.argv.slice(2), names = { manual: '1-manual', inlay: '2-inlay', catalogue: '3-catalogue', glass: '4-glass' };
(async () => {
  const b = await chromium.launch({ args: ['--allow-file-access-from-files'] }), p = await b.newPage({ viewport: { width: 1920, height: 1080 } });
  for (const l of some.length ? some : Object.keys(names)) {
    await p.goto('file://' + path.join(__dirname, 'hud.html') + `?look=${l}&work=${path.resolve(work)}`); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(200);
    await p.screenshot({ path: path.join(__dirname, 'pictures', names[l] + '.jpg'), type: 'jpeg', quality: 92 });
  }
  await b.close();
})();
