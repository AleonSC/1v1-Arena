// The finished pictures:  node sheets.js [scale]     pictures/1-breakwater.jpg ... and pictures/0-plans.jpg
const { chromium } = require('playwright'), { spawn } = require('child_process'), fs = require('fs'), path = require('path');
const scale = +(process.argv[2] || 1), W = Math.round(2560 * scale), H = W * 9 / 16, w = Math.round(848 * scale), h = Math.round(w * 9 / 16), here = f => path.join(__dirname, f);
const FONT = 'Jersey10-Regular.ttf';
const TRACKS = [
  { key: 'harbour', file: '1-breakwater', time: 'Midnight, in a storm', left: '#ff3b2e', right: '#1fe07c', facts: ['4.4 km', '3 jumps', 'square corners, wet road'],
    hero: { lane: 0, s: 280, flash: 0.75, rush: 0.2, lift: -0.4, tilt: 1.2 },
    small: [['A ship in port', { eye: [-150, 70, 60], to: [120, 12, 430], fov: 62, shadow: 400, flash: 0.4 }], ['Over the harbour mouth', { lane: 0, s: 2320, tilt: 1 }], ['STACKS, the narrow lane', { lane: 3, s: 3560 }]] },
  { key: 'pass', file: '2-switchback', time: 'Sunrise', left: '#4fb4ff', right: '#ff8a2a', facts: ['5.4 km', '3 jumps', 'hairpins up, flat out down'],
    hero: { lane: 0, s: 2590, rush: 0.2, tilt: 0.8 },
    small: [['Under the cable cars', { lane: 0, s: 1840, rush: 0.15, tilt: 1.4 }], ['RIDGE, the high lane', { lane: 2, s: 3698, tilt: 0.8 }], ['PINES, the narrow lane', { lane: 3, s: 4669 }]] },
  { key: 'mesa', file: '3-red-mesa', time: 'Hot afternoon', left: '#12e6d8', right: '#ff3f9a', facts: ['5.2 km', '4 jumps', 'long straights, top speed'],
    hero: { lane: 0, s: 3040, rush: 0.2, tilt: 1 },
    small: [['The strip', { lane: 0, s: 190, rush: 0.15, tilt: 0.8 }], ['THE ARCH, the high lane', { lane: 2, s: 2560, tilt: 1.2 }], ['CULVERT, the tunnel', { lane: 1, s: 1000 }]] },
  { key: 'orbit', file: '4-high-orbit', time: 'First light at the edge of the Earth', left: '#8a6bff', right: '#25f0cf', facts: ['4.0 km', '2 jumps', 'crosses over itself'],
    hero: { lane: 0, s: 250, rush: 0.2, tilt: 0.8 },
    small: [['The whole ring', { eye: [-640, 190, -360], to: [-160, 70, 140], fov: 62, shadow: 400 }], ['SOLAR SAIL, the high lane', { lane: 2, s: 1310, tilt: 1 }], ['CARGO BAY, the narrow lane', { lane: 3, s: 3179 }]] },
];

function plan(t, j, size, words) {
  const all = [...j.road, ...j.lanes.flatMap(l => l.points)], xs = all.map(p => p[0]), zs = all.map(p => p[2]), x0 = Math.min(...xs), x1 = Math.max(...xs), z0 = Math.min(...zs), z1 = Math.max(...zs), pad = words ? 0.13 : 0.06;
  const k = Math.min(size[0] * (1 - 2 * pad) / (x1 - x0), size[1] * (1 - 2 * pad) / (z1 - z0)), X = x => size[0] / 2 + (x - (x0 + x1) / 2) * k, Z = z => size[1] / 2 - (z - (z0 + z1) / 2) * k;
  const line = (p, shut) => 'M' + p.map(q => `${X(q[0]).toFixed(1)} ${Z(q[2]).toFixed(1)}`).join('L') + (shut ? 'Z' : ''), u = size[1] / 100;
  const [a, b] = [j.road[0], j.road[3]], l = Math.hypot(b[0] - a[0], b[2] - a[2]), d = [(b[0] - a[0]) / l, -(b[2] - a[2]) / l], s = [X(a[0]), Z(a[2])];
  const mid = [(x0 + x1) / 2, (z0 + z1) / 2];
  return `<svg width="${size[0]}" height="${size[1]}" viewBox="0 0 ${size[0]} ${size[1]}"><defs><filter id="g${t.key}${words ? 1 : 0}" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="${u * 1.3}"/></filter></defs>
  <g fill="none" stroke-linejoin="round" stroke-linecap="round"><g filter="url(#g${t.key}${words ? 1 : 0})"><path d="${line(j.road, true)}" stroke="${t.left}" stroke-width="${u * 2.6}"/>${j.lanes.map(l => `<path d="${line(l.points)}" stroke="${t.right}" stroke-width="${u * 2}"/>`).join('')}</g>
  ${j.lanes.map(l => `<path d="${line(l.points)}" stroke="${t.right}" stroke-width="${u * 1.1}"/>`).join('')}<path d="${line(j.road, true)}" stroke="#fff" stroke-width="${u * 1.5}"/></g>
  <path d="M${s[0] - d[1] * u * 3} ${s[1] + d[0] * u * 3}L${s[0] + d[1] * u * 3} ${s[1] - d[0] * u * 3}" stroke="#ffd23a" stroke-width="${u}"/><path d="M${s[0] + d[0] * u * 6} ${s[1] + d[1] * u * 6}l${(-d[0] * 4 - d[1] * 2) * u} ${(-d[1] * 4 + d[0] * 2) * u}l${d[1] * 4 * u} ${-d[0] * 4 * u}Z" fill="#ffd23a"/>
  ${words ? j.crests.map(c => `<path d="M${X(c[0])} ${Z(c[2]) - u * 2}l${u * 1.9} ${u * 3.2}h${-u * 3.8}Z" fill="#ffd23a" stroke="#07070d" stroke-width="${u * 0.5}"/>`).join('') : ''}
  ${words ? j.lanes.map(l => { const p = l.points[l.points.length >> 1], v = [p[0] - mid[0], p[2] - mid[1]], n = Math.hypot(...v) || 1, near = j.road.reduce((m, q) => Math.hypot(q[0] - p[0], q[2] - p[2]) < m[0] ? [Math.hypot(q[0] - p[0], q[2] - p[2]), q] : m, [1e9])[1], o = [p[0] - near[0], p[2] - near[2]], m = Math.hypot(...o) || 1, x = X(p[0]) + o[0] / m * u * 3.5, y = Z(p[2]) - o[1] / m * u * 5; return `<text x="${x}" y="${y}" fill="${t.right}" font-size="${u * 4.6}" text-anchor="${o[0] / m > 0.45 ? 'start' : o[0] / m < -0.45 ? 'end' : 'middle'}" dominant-baseline="middle" stroke="#07070d" stroke-width="${u}" paint-order="stroke">${l.name}</text>`; }).join('') : ''}</svg>`;
}

const run = f => new Promise((ok, no) => { const p = spawn('node', [here('shots.js'), f], { stdio: ['ignore', 'pipe', 'inherit'] }); let out = ''; p.stdout.on('data', d => out += d); p.on('exit', c => { if (/GL error|PAGE/.test(out)) console.log(out); c ? no(new Error('shots.js failed: ' + out)) : ok(); }); });

(async () => {
  fs.mkdirSync(here('pictures'), { recursive: true }); fs.mkdirSync(here('work/shots'), { recursive: true });
  await Promise.all(TRACKS.map(t => {
    const list = [{ key: t.key, out: `work/shots/${t.key}-0.png`, w: W, h: H, ...t.hero }, ...t.small.map(([, s], i) => ({ key: t.key, out: `work/shots/${t.key}-${i + 1}.png`, w: w * 2, h: h * 2, ...s }))];
    fs.writeFileSync(here(`work/shots/${t.key}.json`), JSON.stringify(list)); return run(here(`work/shots/${t.key}.json`));
  }));
  const browser = await chromium.launch(), page = await browser.newPage();
  const font = fs.readFileSync(here('../../Assets/Resources/Fonts/' + FONT)).toString('base64'), png = f => 'data:image/png;base64,' + fs.readFileSync(here(f)).toString('base64');
  const css = `<style>@font-face{font-family:F;src:url(data:font/ttf;base64,${font})}*{box-sizing:border-box;margin:0}body{background:#07070d;color:#f4f1ff;font-family:F;width:${W}px}img{display:block;width:100%}text{font-family:F}
    .hero{position:relative}.shade{position:absolute;inset:auto 0 0 0;height:32%;background:linear-gradient(transparent,#07070dd0)}.name{position:absolute;left:2.4%;bottom:3%}h1{font-weight:400;font-size:${W * 0.066}px;line-height:.9;text-shadow:0 0 ${W * 0.012}px var(--l),0 0 ${W * 0.003}px var(--l)}h2{font-weight:400;font-size:${W * 0.026}px;color:#fff;margin-top:.25em}
    .map{position:absolute;right:1.6%;bottom:3%}.row{display:grid;grid-template-columns:repeat(3,1fr);gap:${8 * scale}px;margin-top:${8 * scale}px}.row div{position:relative}.row p{position:absolute;left:0;bottom:0;padding:.18em .6em .22em;background:#07070dcc;font-size:${W * 0.0145}px}
    .four{display:grid;grid-template-columns:1fr 1fr;gap:${8 * scale}px;background:#2a2740}.four div{background:#07070d;padding:${W * 0.012}px}.four h1{font-size:${W * 0.036}px}.four p{font-size:${W * 0.0155}px;color:#c9c4e4;margin-top:.2em}</style>`;
  const js = {}; for (const t of TRACKS) js[t.key] = JSON.parse(fs.readFileSync(here(`work/${t.key}.json`)));
  for (const [i, t] of TRACKS.entries()) {
    await page.setViewportSize({ width: W, height: H + h + Math.round(8 * scale) });
    await page.setContent(`${css}<body style="--l:${t.left}"><div class="hero"><img src="${png(`work/shots/${t.key}-0.png`)}"><div class="shade"></div><div class="name"><h1>${i + 1}  ${js[t.key].name}</h1><h2>${t.time}</h2></div><div class="map">${plan(t, js[t.key], [W * 0.17, W * 0.135], false)}</div></div>
      <div class="row">${t.small.map(([n], k) => `<div><img src="${png(`work/shots/${t.key}-${k + 1}.png`)}"><p>${n}</p></div>`).join('')}</div>`);
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({ path: here(`pictures/${t.file}.jpg`), type: 'jpeg', quality: 88, fullPage: true });
  }
  await page.setContent(`${css}<div class="four">${TRACKS.map((t, i) => `<div style="--l:${t.left}"><h1>${i + 1}  ${js[t.key].name}</h1><p>${t.time} &nbsp;·&nbsp; ${t.facts.join(' &nbsp;·&nbsp; ')}</p>${plan(t, js[t.key], [W * 0.47, W * 0.30], true)}</div>`).join('')}</div>`);
  await page.evaluate(() => document.fonts.ready);
  await page.screenshot({ path: here('pictures/0-plans.jpg'), type: 'jpeg', quality: 88, fullPage: true });
  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });
