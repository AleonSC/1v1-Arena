// What Broadside writes over its picture, without Unity: the game's own HUD code at a few moments.
//   node frames.js                 all of them, to Art/Broadside/work/hud
//   node frames.js wheel gun       only those (the names are in Frames.cs)
//   ... --size 1440x1080           on another screen
// Needs the .NET 8 SDK and Playwright. What stands behind it is only a stand-in: the scenes of the mock-ups if Mockups/BroadsideHud/scene.py has made them, or else just a sky.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process'), { chromium } = require('playwright');
const root = path.join(__dirname, '..', '..'), args = process.argv.slice(2), at = args.indexOf('--size'), [W, H] = (at < 0 ? '1920x1080' : args.splice(at, 2)[1]).split('x').map(Number);
const out = path.join(root, 'Art', 'Broadside', 'work', 'hud'), res = path.join(root, 'Assets', 'Resources'), uri = (f, kind) => `data:${kind};base64,${fs.readFileSync(f).toString('base64')}`;
fs.mkdirSync(out, { recursive: true });
execFileSync('dotnet', ['run', '--project', __dirname, '--', out, String(W), String(H), ...args], { stdio: 'inherit' });
const made = JSON.parse(fs.readFileSync(path.join(out, 'pictures.json')));
const pictures = made.pictures.map(p => p.px ? p : { ...p, src: uri(path.join(res, p.name + '.png'), 'image/png') });
const fonts = ['NewRocker-Regular', 'Jersey10-Regular', 'PressStart2P-Regular'].map(f => [f, uri(path.join(res, 'Fonts', f + '.ttf'), 'font/ttf')]);

/** In the browser: everything that was written down, in order. */
const draw = async ({ W, H, calls, pictures, fonts, back }) => {
    const load = src => new Promise((ok, no) => { const i = new Image(); i.onload = () => ok(i); i.onerror = no; i.src = src; });
    for (const [name, src] of fonts) document.fonts.add(await new FontFace(name, `url(${src})`).load());
    const c = document.createElement('canvas'); c.width = W; c.height = H; document.body.append(c); const g = c.getContext('2d'); g.imageSmoothingQuality = 'high';
    if (back) { const i = await load(back), k = Math.max(W / i.width, H / i.height); g.drawImage(i, (W - i.width * k) / 2, (H - i.height * k) / 2, i.width * k, i.height * k); } else { g.fillStyle = '#7d8ea6'; g.fillRect(0, 0, W, H); }
    const all = await Promise.all(pictures.map(async p => {
        if (p.src) return load(p.src);
        const t = document.createElement('canvas'); t.width = p.w; t.height = p.h; const raw = Uint8ClampedArray.from(atob(p.px), x => x.charCodeAt(0)), d = new Uint8ClampedArray(raw.length), row = p.w * 4;
        for (let y = 0; y < p.h; y++) d.set(raw.subarray((p.h - 1 - y) * row, (p.h - y) * row), y * row); // Unity's start at the bottom
        t.getContext('2d').putImageData(new ImageData(d, p.w, p.h), 0, 0); return t;
    }));
    const tints = new Map(), tinted = (n, c) => {
        const key = n + ':' + c.slice(0, 3).map(v => Math.round(v * 24)).join(); if (tints.has(key)) return tints.get(key);
        const i = all[n]; if (c[0] + c[1] + c[2] > 2.999) return i;
        const t = document.createElement('canvas'); t.width = i.width; t.height = i.height; const q = t.getContext('2d', { willReadFrequently: true });
        q.drawImage(i, 0, 0); const d = q.getImageData(0, 0, t.width, t.height); for (let k = 0; k < d.data.length; k++) if (k % 4 < 3) d.data[k] *= c[k % 4]; q.putImageData(d, 0, 0);
        tints.set(key, t); return t;
    };
    for (const q of calls) {
        const [x, y, w, h] = q.r, a = q.c[3]; g.setTransform(...q.m); g.globalAlpha = a;
        if (q.text !== undefined) {
            g.font = `${q.size}px "${q.font}"`; g.fillStyle = `rgb(${q.c.slice(0, 3).map(v => v * 255)})`; g.textBaseline = 'alphabetic'; const col = q.align % 3, row = Math.floor(q.align / 3), tall = (q.up + q.down) * q.size;
            g.textAlign = ['left', 'center', 'right'][col]; g.fillText(q.text, x + w * col / 2, y + (h - tall) * row / 2 + q.up * q.size); continue;
        }
        if (w <= 0 || h <= 0) continue;
        const t = tinted(q.t, q.c); let [px, py, pw, ph] = q.p; g.save(); g.beginPath(); g.rect(x, y, w, h); g.clip();
        if (t.width === 1) { g.fillStyle = `rgb(${q.c.slice(0, 3).map(v => v * 255)})`; g.fillRect(x, y, w, h); g.restore(); continue; }
        // The whole picture, or as many of them side by side as it takes, laid so that the part comes to be in the rect.
        const kx = w / pw, ky = h / ph; g.translate(x - px * kx, y + h + py * ky); g.scale(kx, ky);
        for (let n = Math.floor(Math.min(px, px + pw)); n < Math.max(px, px + pw) - 1e-6; n++) g.drawImage(t, n, -1, 1, 1);
        g.restore();
    }
};

(async () => {
    const browser = await chromium.launch();
    await Promise.all(made.scenes.map(async s => {
        const page = await browser.newPage({ viewport: { width: W, height: H } }), behind = path.join(root, 'Mockups', 'BroadsideHud', 'work', s.behind + '.png');
        await page.setContent('<style>body{margin:0;background:#000}canvas{display:block}</style>');
        await page.evaluate(draw, { W, H, calls: JSON.parse(fs.readFileSync(path.join(out, s.name + '.json'))), pictures, fonts, back: fs.existsSync(behind) ? uri(behind, 'image/png') : '' });
        await page.screenshot({ path: path.join(out, s.name + '.png') });
        console.log(s.name, s.calls + ' things drawn');
    }));
    await browser.close();
})();
