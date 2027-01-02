// No Picnic's models and card pictures, out of the mockup that they were made in.
//
//     node Art/NoPicnic/bake.js      into Assets/Resources/NoPicnic/Models.bytes and Cards/
//
// Needs Playwright with its Chromium. Mockups/NoPicnic/models.js has the models: change them there, look at them in the mockup, then run this.
const { chromium } = require('playwright'), path = require('path'), fs = require('fs');
const root = path.join(__dirname, '..', '..'), from = path.join(root, 'Mockups', 'NoPicnic'), out = path.join(root, 'Assets', 'Resources', 'NoPicnic');
const CARD = 256; // pixels a side

(async () => {
    const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--ignore-gpu-blocklist'] });
    const page = await browser.newPage({ viewport: { width: 640, height: 360 } });
    page.on('pageerror', e => { console.error(e.stack); process.exitCode = 1; });
    // The mockup makes its cards 176 pixels wide.
    await page.route('**/view.js', r => r.fulfill({ contentType: 'text/javascript', body: fs.readFileSync(path.join(from, 'view.js'), 'utf8').replaceAll('176', String(CARD)) }));
    await page.addInitScript('window.hold=true');
    await page.goto('file://' + path.join(from, 'index.html'));
    await page.waitForFunction('window.mock');
    const made = await page.evaluate(async CARD => {
        const { piece, sew, button, ball, pill } = Felt, list = {}, W = Models.wild;
        for (const k in Models.bug) list['bug ' + k] = Models.bug[k]();
        for (const k in Models.tower) {
            const t = Models.tower[k];
            list['base ' + k] = sew([Models.patch(), t.base()]);
            if (t.head) list['head ' + k] = sew(t.head());
        }
        for (const k of Rules.KINDS) list['food ' + k] = sew(Models.food[k]());
        for (const s of [0, 1]) { const kid = Models.kid(s); for (const k of ['body', 'head', 'arm']) list[k + ' ' + s] = kid[k]; list['hand ' + s] = Models.hand(s); }
        ['#f4a3b8', '#fbf4e6', '#e9843c', '#a78bd0'].forEach((c, i) => list['flower ' + i] = sew(W.flower(c, i === 1 ? '#f2b92c' : '#fbf4e6')));
        for (const i of [0, 1, 2]) list['bush ' + i] = sew(W.bush(i));
        for (const k of ['mushroom', 'tree', 'hill', 'basket']) list[k] = sew(W[k]());
        list.star = sew(button(.1, '#f2b92c', [0, 0, 0], [0, 0, Math.PI / 2], '#6a3b12'));
        list.puff = sew([piece(ball(1, 9), '#ffffff', { team: 1 })]);
        list.thread = sew([piece(pill(.045, .17, 6), '#ffffff', { team: 1 })]);

        const bytes = [], view = new DataView(new ArrayBuffer(4)), sizes = [];
        const int = v => { view.setInt32(0, v, true); for (let i = 0; i < 4; i++) bytes.push(view.getUint8(i)); };
        const short = v => { view.setInt16(0, v, true); bytes.push(view.getUint8(0), view.getUint8(1)); };
        const color = new THREE.Color(), names = Object.keys(list);
        int(names.length);
        for (const name of names) {
            const g = list[name], a = g.attributes, seen = new Map, vertices = [], at = [];
            for (let i = 0; i < a.position.count; i++) {
                color.setRGB(a.color.getX(i), a.color.getY(i), a.color.getZ(i)).convertLinearToSRGB();
                const go = a.aGo.getX(i), b = x => Math.round(Math.max(0, Math.min(1, x)) * 255);
                // Unity's z looks the other way. Half a millimeter to the step.
                const v = [a.position.getX(i) * 2000, a.position.getY(i) * 2000, -a.position.getZ(i) * 2000].map(Math.round)
                    .concat([a.normal.getX(i) * 127, a.normal.getY(i) * 127, -a.normal.getZ(i) * 127].map(Math.round))
                    .concat([b(color.r), b(color.g), b(color.b), b(a.aFx.getZ(i)), b(a.aFx.getW(i)), go < 0 ? 255 : Math.round(go / 16 * 254)]);
                const key = v.join();
                if (!seen.has(key)) { seen.set(key, vertices.length); vertices.push(v); }
                at.push(seen.get(key));
            }
            const corners = [];
            for (let i = 0; i < at.length; i += 3) { const [p, q, r] = [at[i], at[i + 2], at[i + 1]]; if (p !== q && q !== r && p !== r) corners.push(p, q, r); }
            if (vertices.length > 65535) throw new Error(name + ' is too big');
            bytes.push(name.length, ...[...name].map(c => c.charCodeAt(0)));
            int(vertices.length); int(corners.length);
            for (const v of vertices) { for (let i = 0; i < 3; i++) short(v[i]); for (let i = 3; i < 6; i++) bytes.push(v[i] & 255); for (let i = 6; i < 12; i++) bytes.push(v[i]); }
            for (const c of corners) bytes.push(c & 255, c >> 8);
            sizes.push(name + ': ' + vertices.length + ' corners, ' + corners.length / 3 + ' triangles');
        }

        const cards = {};
        for (const k of [...Object.keys(Models.tower), ...Object.keys(Models.bug), 'sandwich']) cards[k] = mock.view.pic[k].split(',')[1];
        let all = '';
        for (let i = 0; i < bytes.length; i += 30000) all += String.fromCharCode(...bytes.slice(i, i + 30000));
        return { models: btoa(all), cards, sizes };
    }, CARD);
    fs.mkdirSync(path.join(out, 'Cards'), { recursive: true });
    fs.writeFileSync(path.join(out, 'Models.bytes'), Buffer.from(made.models, 'base64'));
    for (const k in made.cards) fs.writeFileSync(path.join(out, 'Cards', k[0].toUpperCase() + k.slice(1) + '.png'), Buffer.from(made.cards[k], 'base64'));
    console.log(made.sizes.join('\n'));
    await browser.close();
})();
