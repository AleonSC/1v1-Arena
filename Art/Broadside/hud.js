// The torn black flags and the bones of the HUD, for ShipHud.cs: node hud.js [Flag Skull ...], into Assets/Resources/Broadside/Hud/. Needs Playwright.
// Every measure is in the units of Mockups/BroadsideHud (a screen of 1600 x 900), where the look comes from. ShipHud.cs has the same numbers: change both.
// What the game gives a colour is white here. Sizes are multiples of 8, so that the pictures come out as graphics cards want them.
const path = require('path'), fs = require('fs'), { chromium } = require('playwright');
const CLOTH = '#14110f', BONE = '#efe5cb', DIM = '#a3977d', BLOOD = '#e5301f', W = '#fff';

const P = (pts, c, e = '') => `<polygon points="${pts.map(v => v.toFixed(2)).join(' ')}" fill="${c}" ${e}/>`;
const D = (d, c, e = '') => `<path d="${d}" fill="${c}" ${e}/>`;
const L = (d, c, w, e = '') => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${e}/>`;
const O = (x, y, r, c, e = '') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" ${e}/>`;
const G = (t, s) => `<g transform="${t}">${s}</g>`;
const mix = (a, b, t) => a + (b - a) * t, dice = seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const on = (cx, cy, r, deg) => [cx + r * Math.sin(deg * Math.PI / 180), cy - r * Math.cos(deg * Math.PI / 180)];
const arc = (cx, cy, r, a, b) => `M${on(cx, cy, r, a).join(' ')} A${r} ${r} 0 0 1 ${on(cx, cy, r, b).join(' ')}`;

/** The outline of torn sailcloth. rag: how deep its lower edge is torn. straight: sides without a tear, for what has to end exactly there. */
const torn = (x, y, w, h, seed, rag, straight) => {
    const r = dice(seed), pts = [], j = straight ? 0 : 4, lean = straight ? 0 : 4;
    const run = (x0, y0, x1, y1, jag, step) => { const k = Math.max(2, Math.round(Math.hypot(x1 - x0, y1 - y0) / step)); for (let i = 0; i < k; i++) pts.push(mix(x0, x1, i / k) + (r() - .5) * jag, mix(y0, y1, i / k) + (r() - .5) * jag); };
    run(x, y, x + w, y, straight ? 0 : 2, 40); run(x + w, y, x + w - lean, y + h, j, 16);
    for (let q = x + w - lean; q > x + 14;) { const s = 8 + r() * 26; pts.push(q, y + h - r() * rag, q - s * .4, y + h + r() * rag * .9); q -= s; }
    run(x + lean, y + h, x, y, j, 16);
    return pts;
};
const cloth = pts => `<g filter="url(#drop)">${P(pts, CLOTH, 'opacity=".95"')}</g><clipPath id="c">${P(pts, W)}</clipPath><g clip-path="url(#c)"><rect width="1200" height="500" filter="url(#weave)"/></g>`;
const defs = `<defs><filter id="drop" x="-.1" y="-.1" width="1.2" height="1.3"><feDropShadow dx="0" dy="3" stdDeviation="3" flood-color="#000" flood-opacity=".5"/></filter>
<filter id="weave" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".5 .06" numOctaves="2" seed="4"/><feColorMatrix values="0 0 0 0 1  0 0 0 0 .93  0 0 0 0 .8  .26 0 0 0 -.09"/></filter>
<radialGradient id="hot"><stop offset="0" stop-color="#ffb13a" stop-opacity=".95"/><stop offset="1" stop-color="#ff6a1e" stop-opacity="0"/></radialGradient></defs>`;

const wave = (y, h) => `M-64 ${y}` + ` q16 ${-h} 32 0 t32 0`.repeat(3);
const flag = torn(12, 0, 512, 146, 5, 12, true);

// A ship from the side, bow to the right, as Hull.cs has it but taller. Its waterline amidships is at 160, 88.
const p = (z, y) => `${(160 + z * 15.5).toFixed(1)} ${(88 - y * 13.5).toFixed(1)}`;
const hull = `M${p(-7.3, 2.1)} L${p(-3.4, 1.85)} L${p(-3.4, 1.2)} L${p(-1.37, 1.2)} L${p(-1.37, .55)} L${p(-.13, .55)} L${p(-.13, 1.2)} L${p(1.73, 1.2)} L${p(1.73, .55)} L${p(2.97, .55)} L${p(2.97, 1.2)} L${p(3.6, 1.2)} L${p(3.6, 1.5)} L${p(7.7, 1.95)} Q${p(7.0, -.4)} ${p(4.9, -1.25)} L${p(-6.3, -1.25)} Q${p(-7.1, -.6)} ${p(-7.3, 2.1)}Z`;
const mainsail = `M${p(.75, 5.35)} L${p(-1.6, 5.0)} Q${p(-.7, 3.5)} ${p(-2.5, 2.0)} L${p(.6, 2.3)} Q${p(1.5, 3.8)} ${p(.75, 5.35)}Z`;
const jib = `M${p(1.5, 5.2)} Q${p(4.9, 3.4)} ${p(9.2, 2.85)} Q${p(5, 2.1)} ${p(1.7, 2.3)} Q${p(2.3, 3.7)} ${p(1.5, 5.2)}Z`;
const stays = `M${p(.85, 5.6)} L${p(9.8, 2.85)} M${p(.85, 5.6)} L${p(-6.9, 2.1)} M${p(.85, 5.3)} L${p(-1.6, 1.2)} M${p(.85, 5.3)} L${p(-.6, 1.2)}`;

const head = 'M0 -1 C.62 -1 .95 -.6 .93 -.12 C.92 .16 .8 .26 .66 .36 L.62 .56 C.5 .62 .46 .6 .44 .74 L.42 .98 Q0 1.12 -.42 .98 L-.44 .74 C-.46 .6 -.5 .62 -.62 .56 L-.66 .36 C-.8 .26 -.92 .16 -.93 -.12 C-.95 -.6 -.62 -1 0 -1Z';
const gaps = c => D('M-.62 -.14 C-.6 -.36 -.2 -.36 -.14 -.1 C-.14 .14 -.3 .24 -.46 .2 C-.6 .16 -.64 .04 -.62 -.14Z M.62 -.14 C.6 -.36 .2 -.36 .14 -.1 C.14 .14 .3 .24 .46 .2 C.6 .16 .64 .04 .62 -.14Z M0 .18 L.12 .44 L0 .38 L-.12 .44Z', c) + L('M-.22 .66 V1 M0 .66 V1.02 M.22 .66 V1 M-.36 .68 H.36', c, .07);
const skull = c => `<mask id="m"><rect x="-2" y="-2" width="4" height="4" fill="#fff"/>${gaps('#000')}</mask>` + D(head, c, 'mask="url(#m)"');
const cutlass = D('M-1 .92 C-.3 .5 .5 -.2 .98 -1 C.98 -.3 .1 .72 -.86 1.08Z', BONE) + D('M-1.16 .74 C-.98 .7 -.72 1 -.74 1.22 C-.86 1.3 -1.22 1.02 -1.16 .74Z', BLOOD) + L('M-.96 1.02 L-1.26 1.26', BONE, .13);
const four = (c, w) => [0, 1, 2, 3].map(i => L(arc(40, 40, 30, i * 90 + 18, i * 90 + 72), c, w)).join('');

// name: how wide, how high, what is on it, how many dots a unit
const PICTURES = {
    Flag: [536, 176, cloth(flag)],
    FlagShape: [536, 176, P(flag, W)],
    Ship: [320, 112, L(stays, BONE, 1.4) + D(mainsail, BONE) + D(jib, BONE) + L(`M${p(.85, 1)} L${p(.85, 5.7)}`, BONE, 4) + L(`M${p(6.9, 1.7)} L${p(9.9, 2.9)}`, BONE, 3) + D(hull, BONE) + D(mainsail, 'none', `stroke="${CLOTH}" stroke-width="1.5"`)],
    Pennant: [320, 112, D(`M${p(-7.2, 2)} L${p(-7.35, 4.1)} L${p(-8.0, 3.95)} Q${p(-8.6, 4.25)} ${p(-9.3, 3.9)} L${p(-9.25, 3.1)} Q${p(-8.5, 3.4)} ${p(-7.28, 3.1)}Z`, W)],
    // The top of the water, which goes round and round.
    Wave: [64, 16, D(wave(8, 5) + ' V40 H-64Z', W)],
    Foam: [64, 16, L(wave(8, 5), W, 2.6)],
    Hole: [40, 40, P(Array.from({ length: 14 }, (_, j) => on(20, 20, j % 2 ? 9.6 : 18.4, j * 360 / 14)).flat(), W, 'stroke="#fff" stroke-width="1.6" stroke-linejoin="round"')],
    Rag: [1024, 88, cloth(torn(12, 8, 1000, 56, 31, 8)), 2],
    // With the rope that the skull slides along.
    Helm: [608, 144, cloth(torn(12, 8, 584, 112, 47, 10)) + L('M200 54 H408', DIM, 4, 'stroke-dasharray="10 6" style="stroke-linecap:butt"') + L('M304 41 v26 M200 45 v18 M408 45 v18', DIM, 3.4)],
    Board: [968, 360, cloth(torn(14, 8, 940, 300, 91, 34)), 2],
    Skull: [48, 48, G('translate(24 23) scale(20)', skull(W)), 7],
    Emblem: [288, 288, G('translate(144 156) scale(92)', cutlass + G('scale(-1 1)', cutlass)) + G('translate(144 104)', O(0, -6, 70, CLOTH) + `<rect x="-38" y="20" width="76" height="54" rx="12" fill="${CLOTH}"/>` + G('scale(62)', skull(BONE)))],
    Cutlass: [48, 48, G('translate(25.500 22) scale(17)', cutlass), 4],
    Sail: [48, 64, D('M3 0 h42 v56 q-6 6 -10.500 0 t-10.500 0 t-10.500 0 t-10.500 0Z', W), 4],
    Aim: [80, 80, four(CLOTH, 10) + four(W, 5.5) + O(40, 40, 5, W, `stroke="${CLOTH}" stroke-width="2.4"`)],
    Fuse: [80, 80, O(40, 40, 30, 'none', `stroke="${CLOTH}" stroke-width="12" opacity=".9"`) + O(40, 40, 30, 'none', `stroke="${DIM}" stroke-width="5" stroke-dasharray="5 4"`) + O(40, 40, 4, BONE, `stroke="${CLOTH}" stroke-width="2.4"`)],
    Spark: [48, 48, O(24, 24, 21, 'url(#hot)') + P(Array.from({ length: 16 }, (_, i) => on(24, 24, i % 2 ? 4.5 : i % 4 ? 10 : 15, i * 22.5)).flat(), '#ffe27a')],
    Rung: [48, 24, [[CLOTH, 8], [BONE, 3.6]].map(([c, w]) => L('M8 7.500 L24 16.500 L40 7.500', c, w)).join('')],
    Mouse: [32, 40, D('M7 17 a9 9 0 0 1 9 -13 a13 13 0 0 1 13 13 v7 a13 13 0 0 1 -26 0 v-7 a13 13 0 0 1 13 -13', CLOTH) + D('M4.500 17 a11.500 11.500 0 0 1 11.500 -11.500 v13 h-11.500Z', BLOOD) + L('M3 17 a13 13 0 0 1 26 0 v7 a13 13 0 0 1 -26 0Z', BONE, 2.6) + L('M16 4.500 v14 M3 19 h26', BONE, 2), 4],
};

(async () => {
    const out = path.join(__dirname, '..', '..', 'Assets', 'Resources', 'Broadside', 'Hud'), only = process.argv.slice(2), browser = await chromium.launch();
    fs.mkdirSync(out, { recursive: true });
    await Promise.all(Object.entries(PICTURES).filter(([n]) => !only.length || only.includes(n)).map(async ([name, [w, h, s, dots = 2.5]]) => {
        const page = await browser.newPage({ viewport: { width: w * dots, height: h * dots } });
        await page.setContent(`<style>body{margin:0;overflow:hidden}svg{display:block}</style><svg width="${w * dots}" height="${h * dots}" viewBox="0 0 ${w} ${h}">${defs}${s}</svg>`);
        await page.screenshot({ path: path.join(out, name + '.png'), omitBackground: true });
    }));
    await browser.close();
})();
