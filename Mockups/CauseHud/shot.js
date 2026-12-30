// node shot.js [look/moment ...]   draws them all, or only those, into pictures/, over the two halves of Mockups/Cause/pictures/3-noir.jpg
const fs = require('fs'), path = require('path'), { chromium } = require('playwright'), { LOOKS, BEHIND } = require('./hud.js');
const root = path.join(__dirname, '..', '..'), b64 = f => fs.readFileSync(path.join(root, f)).toString('base64'), only = process.argv.slice(2);
const FONTS = { Dela: 'DelaGothicOne-Regular', Bevan: 'Bevan-Regular', Gochi: 'GochiHand-Regular', Outfit: 'Outfit-SemiBold', Swanky: 'FontdinerSwanky-Regular' };
const head = `<style>${Object.entries(FONTS).map(([n, f]) => `@font-face{font-family:${n};src:url(data:font/ttf;base64,${b64(`Assets/Resources/Fonts/${f}.ttf`)})}`).join('')}
body{margin:0;background:#000}div{position:relative;width:1600px;height:900px;overflow:hidden}img{position:absolute;width:1600px}svg{position:absolute;inset:0}</style>`;
const noir = b64('Mockups/Cause/pictures/3-noir.jpg'), top = { driver: 0, officer: -822 * 1600 / 1440 };
// Edges as rough as the poster's own.
const rough = '<filter id="r" x="0" y="0" width="1600" height="900" filterUnits="userSpaceOnUse"><feTurbulence baseFrequency=".55" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="2.6" xChannelSelector="R" yChannelSelector="G"/></filter>';
(async () => {
    const browser = await chromium.launch();
    fs.mkdirSync(path.join(__dirname, 'pictures'), { recursive: true });
    await Promise.all(Object.entries(LOOKS).flatMap(([look, set]) => Object.entries(set).map(async ([moment, svg]) => {
        if (only.length && !only.includes(look + '/' + moment)) return;
        const page = await browser.newPage({ viewport: { width: 1600, height: 900 } });
        await page.setContent(`${head}<div><img style="top:${top[BEHIND[moment]]}px" src="data:image/jpeg;base64,${noir}"><svg viewBox="0 0 1600 900" width="1600" height="900">${rough}<g filter="url(#r)">${svg}</g></svg></div>`);
        await page.evaluate(() => document.fonts.ready);
        await page.screenshot({ path: path.join(__dirname, 'pictures', `${look}-${moment}.jpg`), type: 'jpeg', quality: 90 });
    })));
    await browser.close();
})();
