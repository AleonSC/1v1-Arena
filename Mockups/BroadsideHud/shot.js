// node shot.js [look or look/moment ...]   draws them all, or only those, into pictures/, over what scene.py made
const fs = require('fs'), path = require('path'), { chromium } = require('playwright'), { LOOKS, MOMENTS, strip } = require('./hud.js');
const root = path.join(__dirname, '..', '..'), only = process.argv.slice(2);
const FONTS = { Fell: 'IMFellDoublePica-Regular', Bevan: 'Bevan-Regular', Rocker: 'NewRocker-Regular', Fed: 'Federant-Regular', Jersey: 'Jersey10-Regular', Press: 'PressStart2P-Regular' };
const head = `<style>${Object.entries(FONTS).map(([n, f]) => `@font-face{font-family:${n};src:url(data:font/ttf;base64,${fs.readFileSync(path.join(root, `Assets/Resources/Fonts/${f}.ttf`)).toString('base64')})}`).join('')}
body{margin:0;background:#000}div{position:relative;width:1600px;height:900px;overflow:hidden}img{position:absolute;width:1600px}svg{position:absolute;inset:0}</style>`;
const common = '<filter id="drop" x="-.2" y="-.2" width="1.4" height="1.5"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#000" flood-opacity=".5"/></filter><filter id="soft"><feGaussianBlur stdDeviation="5"/></filter>';
(async () => {
    const browser = await chromium.launch(), out = path.join(__dirname, 'pictures');
    fs.mkdirSync(out, { recursive: true });
    const jobs = Object.keys(LOOKS).flatMap(l => Object.keys(MOMENTS).map(m => [l, m])).filter(([l, m]) => !only.length || only.includes(l) || only.includes(l + '/' + m));
    await Promise.all(jobs.map(async ([look, name]) => {
        const page = await browser.newPage({ viewport: { width: 1600, height: 900 } }), { defs, draw } = LOOKS[look];
        await page.setContent(`${head}<div><img src="data:image/png;base64,${fs.readFileSync(path.join(__dirname, 'work', name + '.png')).toString('base64')}"><svg viewBox="0 0 1600 900" width="1600" height="900"><defs>${common}${defs}</defs>${draw(MOMENTS[name], name)}${strip()}</svg></div>`);
        await page.evaluate(() => document.fonts.ready);
        await page.screenshot({ path: path.join(out, `${look}-${name}.jpg`), type: 'jpeg', quality: 90 });
    }));
    await browser.close();
})();
